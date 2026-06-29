using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using WeldVision.App.Services;
using WeldVision.Domain.Models;
using WeldVision.App.ViewModels;
using DomainVector3D = WeldVision.Domain.Geometry.Vector3D;

namespace WeldVision.App;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private readonly ILocalizationService _localizationService;
    private readonly Model3DGroup _orientationAxes = new();
    private OverlaySegmentInfo? _activeOverlaySegment;
    private Point _lastMousePosition;
    private MouseButton? _activeMouseButton;
    private bool _isApplyingCameraPreset;

    public MainWindow(MainWindowViewModel viewModel, ILocalizationService localizationService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _localizationService = localizationService;
        DataContext = _viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _localizationService.PropertyChanged += OnLocalizationChanged;
        OrientationAxesVisual.Content = _orientationAxes;
        BuildOrientationAxes();
        UpdateOverlayLabelText();

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.InitializeAsync();
        ResetCamera();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainWindowViewModel.SceneCenter) or
            nameof(MainWindowViewModel.SceneRadius))
        {
            if (_viewModel.FocusPoint is null)
            {
                ResetCamera();
            }
        }

        if (e.PropertyName is nameof(MainWindowViewModel.FocusPoint) or
            nameof(MainWindowViewModel.FocusRadius) or
            nameof(MainWindowViewModel.SelectedSeam) or
            nameof(MainWindowViewModel.SelectedPlannedPath))
        {
            RefreshSelectedSegmentOverlay();
            FocusOnSelectionOrScene();
        }
    }

    private void OnLocalizationChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdateOverlayLabelText();
    }

    private void SceneViewport_OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        SceneViewport.Focus();
        _lastMousePosition = e.GetPosition(SceneViewport);
        _activeMouseButton = e.ChangedButton;
        Mouse.Capture(SceneViewport);

        if (e.ChangedButton == MouseButton.Middle)
        {
            ResetCamera();
        }
    }

    private void SceneViewport_OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_activeMouseButton is null || Mouse.Captured != SceneViewport)
        {
            return;
        }

        var currentPosition = e.GetPosition(SceneViewport);
        var delta = currentPosition - _lastMousePosition;
        _lastMousePosition = currentPosition;

        switch (_activeMouseButton)
        {
            case MouseButton.Left:
                OrbitCamera(delta.X, delta.Y);
                break;
            case MouseButton.Right:
                PanCamera(delta.X, delta.Y);
                break;
        }
    }

    private void SceneViewport_OnMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_activeMouseButton != e.ChangedButton)
        {
            return;
        }

        _activeMouseButton = null;
        if (Mouse.Captured == SceneViewport)
        {
            Mouse.Capture(null);
        }
    }

    private void SceneViewport_OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        ZoomCamera(e.Delta);
    }

    private void SceneViewport_OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateSelectionOverlayPositions();
    }

    private void ResetSceneCamera_OnClick(object sender, RoutedEventArgs e)
    {
        ResetCamera();
    }

    private void ResetCamera()
    {
        ApplyCameraPreset(_viewModel.SceneCenter, _viewModel.SceneRadius);
    }

    private void OrbitCamera(double deltaX, double deltaY)
    {
        if (_isApplyingCameraPreset)
        {
            return;
        }

        var target = SceneCamera.Position + SceneCamera.LookDirection;
        var offset = SceneCamera.Position - target;
        var radius = offset.Length;
        if (radius < 1e-6)
        {
            return;
        }

        var yaw = Math.Atan2(offset.Z, offset.X);
        var pitch = Math.Asin(Math.Clamp(offset.Y / radius, -0.999, 0.999));

        yaw -= deltaX * 0.01;
        pitch = Math.Clamp(pitch + (deltaY * 0.01), -1.45, 1.45);

        var newOffset = new Vector3D(
            radius * Math.Cos(pitch) * Math.Cos(yaw),
            radius * Math.Sin(pitch),
            radius * Math.Cos(pitch) * Math.Sin(yaw));

        SceneCamera.Position = target + newOffset;
        SceneCamera.LookDirection = target - SceneCamera.Position;
        SceneCamera.UpDirection = new Vector3D(0, 1, 0);
        UpdateOrientationCamera();
    }

    private void PanCamera(double deltaX, double deltaY)
    {
        if (_isApplyingCameraPreset)
        {
            return;
        }

        var look = SceneCamera.LookDirection;
        if (look.Length < 1e-6)
        {
            return;
        }

        look.Normalize();
        var up = SceneCamera.UpDirection;
        up.Normalize();
        var right = Vector3D.CrossProduct(look, up);
        if (right.Length < 1e-6)
        {
            return;
        }

        right.Normalize();
        up = Vector3D.CrossProduct(right, look);
        up.Normalize();

        var distance = SceneCamera.LookDirection.Length;
        var scale = Math.Max(distance, 0.1) * 0.0015;
        var translation = (-right * deltaX * scale) + (up * deltaY * scale);

        SceneCamera.Position += translation;
        UpdateOrientationCamera();
    }

    private void ZoomCamera(int wheelDelta)
    {
        if (_isApplyingCameraPreset)
        {
            return;
        }

        var factor = wheelDelta > 0 ? 0.88 : 1.12;
        var target = SceneCamera.Position + SceneCamera.LookDirection;
        var offset = SceneCamera.Position - target;
        var newOffset = offset * factor;

        if (newOffset.Length < 0.05 || newOffset.Length > 20)
        {
            return;
        }

        SceneCamera.Position = target + newOffset;
        SceneCamera.LookDirection = target - SceneCamera.Position;
        UpdateOrientationCamera();
    }

    private void FocusOnSelectionOrScene()
    {
        if (_viewModel.FocusPoint is { } focusPoint)
        {
            ApplyCameraPreset(focusPoint, _viewModel.FocusRadius);
            return;
        }

        ResetCamera();
    }

    private void ApplyCameraPreset(Point3D center, double radius)
    {
        var safeRadius = Math.Max(radius, 0.05);
        var distance = Math.Max(safeRadius * 3.2, 0.18);
        var direction = new Vector3D(1.2, 0.85, 1.8);
        direction.Normalize();
        var offset = direction * distance;

        _isApplyingCameraPreset = true;
        try
        {
            SceneCamera.Position = center + offset;
            SceneCamera.LookDirection = center - SceneCamera.Position;
            SceneCamera.UpDirection = new Vector3D(0, 1, 0);
            SceneCamera.FieldOfView = safeRadius < _viewModel.SceneRadius * 0.75 ? 32 : 45;
            UpdateOrientationCamera();
        }
        finally
        {
            _isApplyingCameraPreset = false;
        }
    }

    private void BuildOrientationAxes()
    {
        _orientationAxes.Children.Clear();
        _orientationAxes.Children.Add(new AmbientLight(System.Windows.Media.Color.FromRgb(150, 150, 150)));
        _orientationAxes.Children.Add(new DirectionalLight(System.Windows.Media.Color.FromRgb(255, 250, 240), new Vector3D(-1, -1, -2)));
        _orientationAxes.Children.Add(BuildAxisLine(new Point3D(0, 0, 0), new Point3D(0.55, 0, 0), 0.05, System.Windows.Media.Brushes.IndianRed));
        _orientationAxes.Children.Add(BuildAxisLine(new Point3D(0, 0, 0), new Point3D(0, 0.55, 0), 0.05, System.Windows.Media.Brushes.SeaGreen));
        _orientationAxes.Children.Add(BuildAxisLine(new Point3D(0, 0, 0), new Point3D(0, 0, 0.55), 0.05, System.Windows.Media.Brushes.DodgerBlue));
        _orientationAxes.Children.Add(BuildCubeModel(new Point3D(0.62, 0, 0), 0.09, System.Windows.Media.Brushes.Firebrick));
        _orientationAxes.Children.Add(BuildCubeModel(new Point3D(0, 0.62, 0), 0.09, System.Windows.Media.Brushes.ForestGreen));
        _orientationAxes.Children.Add(BuildCubeModel(new Point3D(0, 0, 0.62), 0.09, System.Windows.Media.Brushes.RoyalBlue));
        UpdateOrientationCamera();
    }

    private void UpdateOrientationCamera()
    {
        if (OrientationCamera is null || SceneCamera.LookDirection.Length < 1e-6)
        {
            return;
        }

        var direction = SceneCamera.LookDirection;
        direction.Normalize();
        var up = SceneCamera.UpDirection;
        if (up.Length < 1e-6)
        {
            up = new Vector3D(0, 1, 0);
        }
        else
        {
            up.Normalize();
        }

        var distance = 2.6;
        OrientationCamera.Position = new Point3D(
            -direction.X * distance,
            -direction.Y * distance,
            -direction.Z * distance);
        OrientationCamera.LookDirection = new Vector3D(
            direction.X * distance,
            direction.Y * distance,
            direction.Z * distance);
        OrientationCamera.UpDirection = up;
        UpdateSelectionOverlayPositions();
    }

    private void RefreshSelectedSegmentOverlay()
    {
        if (_viewModel.SelectedPlannedPath is not null)
        {
            var segment = _viewModel.SelectedPlannedPath.Model;
            _activeOverlaySegment = new OverlaySegmentInfo(segment.Start, segment.End);
            UpdateSelectionOverlayPositions();
            return;
        }

        if (_viewModel.SelectedSeam is not null)
        {
            var seam = _viewModel.SelectedSeam.Model;
            _activeOverlaySegment = new OverlaySegmentInfo(seam.Start, seam.End);
            UpdateSelectionOverlayPositions();
            return;
        }

        _activeOverlaySegment = null;
        StartPointLabel.Visibility = Visibility.Collapsed;
        EndPointLabel.Visibility = Visibility.Collapsed;
    }

    private void UpdateOverlayLabelText()
    {
        if (StartPointLabel.Child is TextBlock startText)
        {
            startText.Text = _viewModel.StartLabelText;
        }

        if (EndPointLabel.Child is TextBlock endText)
        {
            endText.Text = _viewModel.EndLabelText;
        }
    }

    private void UpdateSelectionOverlayPositions()
    {
        if (_activeOverlaySegment is null || SceneViewport.ActualWidth < 1 || SceneViewport.ActualHeight < 1)
        {
            StartPointLabel.Visibility = Visibility.Collapsed;
            EndPointLabel.Visibility = Visibility.Collapsed;
            return;
        }

        var startProjected = ProjectToViewport(_activeOverlaySegment.Start);
        var endProjected = ProjectToViewport(_activeOverlaySegment.End);
        var (startOffset, endOffset) = ComputeOuterLabelOffsets(startProjected, endProjected);

        PositionOverlayLabel(StartPointLabel, startProjected, startOffset);
        PositionOverlayLabel(EndPointLabel, endProjected, endOffset);
    }

    private Point? ProjectToViewport(DomainVector3D point)
    {
        if (SceneCamera.LookDirection.Length < 1e-8)
        {
            return null;
        }

        var look = SceneCamera.LookDirection;
        look.Normalize();

        var up = SceneCamera.UpDirection;
        if (up.Length < 1e-8)
        {
            up = new Vector3D(0, 1, 0);
        }
        else
        {
            up.Normalize();
        }

        var right = Vector3D.CrossProduct(look, up);
        if (right.Length < 1e-8)
        {
            return null;
        }

        right.Normalize();
        up = Vector3D.CrossProduct(right, look);
        up.Normalize();

        var worldPoint = new Point3D(point.X, point.Y, point.Z);
        var fromCamera = worldPoint - SceneCamera.Position;
        var cameraX = Vector3D.DotProduct(fromCamera, right);
        var cameraY = Vector3D.DotProduct(fromCamera, up);
        var cameraZ = Vector3D.DotProduct(fromCamera, look);

        if (cameraZ <= 1e-6)
        {
            return null;
        }

        var aspect = SceneViewport.ActualWidth / SceneViewport.ActualHeight;
        var fovRadians = SceneCamera.FieldOfView * Math.PI / 180.0;
        var halfHeight = Math.Tan(fovRadians / 2.0) * cameraZ;
        var halfWidth = halfHeight * aspect;
        if (halfWidth <= 1e-8 || halfHeight <= 1e-8)
        {
            return null;
        }

        var normalizedX = cameraX / halfWidth;
        var normalizedY = cameraY / halfHeight;

        var viewportX = (normalizedX + 1) * 0.5 * SceneViewport.ActualWidth;
        var viewportY = (1 - ((normalizedY + 1) * 0.5)) * SceneViewport.ActualHeight;

        return new Point(viewportX, viewportY);
    }

    private void PositionOverlayLabel(FrameworkElement label, Point? projectedPoint, Vector offset)
    {
        if (projectedPoint is not { } point)
        {
            label.Visibility = Visibility.Collapsed;
            return;
        }

        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var desired = label.DesiredSize;
        var left = Clamp(point.X + offset.X, 0, Math.Max(SceneViewport.ActualWidth - desired.Width, 0));
        var top = Clamp(point.Y + offset.Y, 0, Math.Max(SceneViewport.ActualHeight - desired.Height, 0));

        Canvas.SetLeft(label, left);
        Canvas.SetTop(label, top);
        label.Visibility = Visibility.Visible;
    }

    private static (Vector StartOffset, Vector EndOffset) ComputeOuterLabelOffsets(Point? startProjected, Point? endProjected)
    {
        const double radialDistance = 30;
        const double lift = 14;

        if (startProjected is not { } start || endProjected is not { } end)
        {
            return (new Vector(16, -18), new Vector(16, -18));
        }

        var axis = end - start;
        var length = axis.Length;
        Vector direction;

        if (length < 1e-4)
        {
            direction = new Vector(0, -1);
        }
        else
        {
            direction = axis;
            direction.Normalize();
        }

        var outwardStart = -direction * radialDistance;
        var outwardEnd = direction * radialDistance;

        outwardStart.Y -= lift;
        outwardEnd.Y -= lift;

        return (outwardStart, outwardEnd);
    }

    private static double Clamp(double value, double min, double max)
        => value < min ? min : value > max ? max : value;

    private static GeometryModel3D BuildAxisLine(Point3D start, Point3D end, double thickness, System.Windows.Media.Brush brush)
    {
        var mesh = new MeshGeometry3D();
        AddPrism(mesh, start, end, thickness);
        return new GeometryModel3D
        {
            Geometry = mesh,
            Material = new DiffuseMaterial(brush),
            BackMaterial = new DiffuseMaterial(brush)
        };
    }

    private static GeometryModel3D BuildCubeModel(Point3D center, double size, System.Windows.Media.Brush brush)
    {
        var mesh = new MeshGeometry3D();
        AddCube(mesh, center.X, center.Y, center.Z, size);
        return new GeometryModel3D
        {
            Geometry = mesh,
            Material = new DiffuseMaterial(brush),
            BackMaterial = new DiffuseMaterial(brush)
        };
    }

    private static void AddCube(MeshGeometry3D mesh, double x, double y, double z, double size)
    {
        var startIndex = mesh.Positions.Count;
        var half = size / 2;

        var vertices = new[]
        {
            new Point3D(x - half, y - half, z - half),
            new Point3D(x + half, y - half, z - half),
            new Point3D(x + half, y + half, z - half),
            new Point3D(x - half, y + half, z - half),
            new Point3D(x - half, y - half, z + half),
            new Point3D(x + half, y - half, z + half),
            new Point3D(x + half, y + half, z + half),
            new Point3D(x - half, y + half, z + half)
        };

        foreach (var vertex in vertices)
        {
            mesh.Positions.Add(vertex);
        }

        var triangles = new[]
        {
            0, 1, 2, 0, 2, 3,
            4, 6, 5, 4, 7, 6,
            0, 4, 5, 0, 5, 1,
            1, 5, 6, 1, 6, 2,
            2, 6, 7, 2, 7, 3,
            3, 7, 4, 3, 4, 0
        };

        foreach (var triangle in triangles)
        {
            mesh.TriangleIndices.Add(startIndex + triangle);
        }
    }

    private static void AddPrism(MeshGeometry3D mesh, Point3D start, Point3D end, double thickness)
    {
        var direction = end - start;
        var length = direction.Length;
        if (length < 1e-8)
        {
            AddCube(mesh, start.X, start.Y, start.Z, thickness * 2.5);
            return;
        }

        direction.Normalize();
        var upSeed = Math.Abs(direction.Y) > 0.9
            ? new Vector3D(1, 0, 0)
            : new Vector3D(0, 1, 0);
        var right = Vector3D.CrossProduct(direction, upSeed);
        if (right.Length < 1e-8)
        {
            right = new Vector3D(1, 0, 0);
        }

        right.Normalize();
        var up = Vector3D.CrossProduct(right, direction);
        up.Normalize();
        var half = thickness / 2;

        var r = right * half;
        var u = up * half;

        var p0 = start + r + u;
        var p1 = start + r - u;
        var p2 = start - r - u;
        var p3 = start - r + u;
        var p4 = end + r + u;
        var p5 = end + r - u;
        var p6 = end - r - u;
        var p7 = end - r + u;

        var startIndex = mesh.Positions.Count;
        foreach (var point in new[] { p0, p1, p2, p3, p4, p5, p6, p7 })
        {
            mesh.Positions.Add(point);
        }

        var triangles = new[]
        {
            0, 1, 2, 0, 2, 3,
            4, 6, 5, 4, 7, 6,
            0, 4, 5, 0, 5, 1,
            1, 5, 6, 1, 6, 2,
            2, 6, 7, 2, 7, 3,
            3, 7, 4, 3, 4, 0
        };

        foreach (var triangle in triangles)
        {
            mesh.TriangleIndices.Add(startIndex + triangle);
        }
    }

    private sealed record OverlaySegmentInfo(DomainVector3D Start, DomainVector3D End);

    internal static string ResolveWorkingDirectory()
    {
        static bool HasDataSet(string directory)
        {
            if (!Directory.Exists(directory))
            {
                return false;
            }

            var hasPly = Directory.EnumerateFiles(directory, "*.ply", SearchOption.TopDirectoryOnly).Any();
            var hasObj = Directory.EnumerateFiles(directory, "*.obj", SearchOption.TopDirectoryOnly).Any();
            var hasPng = Directory.EnumerateFiles(directory, "*.png", SearchOption.TopDirectoryOnly).Any();
            return hasPly && hasObj && hasPng;
        }

        static string? FindFirstDataSetDirectory(string rootDirectory, SearchOption searchOption)
        {
            if (!Directory.Exists(rootDirectory))
            {
                return null;
            }

            var root = new DirectoryInfo(rootDirectory);
            var candidates = root
                .EnumerateDirectories("*", searchOption)
                .Prepend(root)
                .OrderBy(static candidate => candidate.FullName.Length)
                .ThenBy(static candidate => candidate.FullName, StringComparer.OrdinalIgnoreCase);

            foreach (var candidate in candidates)
            {
                if (HasDataSet(candidate.FullName))
                {
                    return candidate.FullName;
                }
            }

            return null;
        }

        var appBaseDirectory = AppContext.BaseDirectory;
        var solutionRoot = Path.GetFullPath(Path.Combine(appBaseDirectory, "..", "..", "..", ".."));
        var candidates = new[]
        {
            FindFirstDataSetDirectory(appBaseDirectory, SearchOption.TopDirectoryOnly),
            FindFirstDataSetDirectory(Path.Combine(appBaseDirectory, "data"), SearchOption.TopDirectoryOnly),
            FindFirstDataSetDirectory(solutionRoot, SearchOption.AllDirectories)
        };

        foreach (var candidate in candidates)
        {
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                return candidate;
            }
        }

        return solutionRoot;
    }
}
