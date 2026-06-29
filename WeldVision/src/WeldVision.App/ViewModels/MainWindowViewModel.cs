using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using WeldVision.App.Infrastructure;
using WeldVision.App.Services;
using WeldVision.Application.Abstractions;
using WeldVision.Application.Models;
using WeldVision.Domain.Models;
using DomainVector3D = WeldVision.Domain.Geometry.Vector3D;

namespace WeldVision.App.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private readonly IWorkbenchOrchestrator _workbenchOrchestrator;
    private readonly ILocalizationService _localizationService;
    private readonly IThemeService _themeService;
    private readonly string _searchRootDirectory;
    private VisualizationScene? _currentScene;
    private WorkbenchSnapshot? _lastAppliedSnapshot;
    private string _workingDirectory;
    private string _statusText;
    private string _dataSetSummary;
    private string _detectionSummary;
    private string _metaSummary;
    private string _planningSummary;
    private string _exportSummary;
    private string _videoSummary;
    private string _videoStatus;
    private string _errorText = string.Empty;
    private int _pointCloudCount;
    private int _meshTriangleCount;
    private SeamSegmentViewModel? _selectedSeam;
    private PlannedPathSegmentViewModel? _selectedPlannedPath;
    private Point3D _sceneCenter;
    private double _sceneRadius = 1;
    private Point3D? _focusPoint;
    private double _focusRadius = 1;
    private string _selectedObjectTitle;
    private string _selectedObjectKind;
    private string _selectedObjectPrimary;
    private string _selectedObjectSecondary;
    private string _selectedObjectCoordinates;
    private string _focusPointSummary;
    private SelectionOptionViewModel<ApplicationLanguage>? _selectedLanguageOption;
    private SelectionOptionViewModel<ApplicationTheme>? _selectedThemeOption;

    public MainWindowViewModel(
        IWorkbenchOrchestrator workbenchOrchestrator,
        ILocalizationService localizationService,
        IThemeService themeService,
        string workingDirectory)
    {
        _workbenchOrchestrator = workbenchOrchestrator;
        _localizationService = localizationService;
        _themeService = themeService;
        _searchRootDirectory = workingDirectory;
        _workingDirectory = workingDirectory;
        _statusText = T("Idle");
        _dataSetSummary = T("NotLoaded");
        _detectionSummary = T("NotExecuted");
        _metaSummary = T("NotExecuted");
        _planningSummary = T("NotExecuted");
        _exportSummary = T("NotExported");
        _videoSummary = T("NotExecuted");
        _videoStatus = T("PythonPipelineIdle");
        _selectedObjectTitle = T("NoSelection");
        _selectedObjectKind = T("SelectionKindNone");
        _selectedObjectPrimary = T("SelectionHintPrimary");
        _selectedObjectSecondary = T("SelectionHintSecondary");
        _selectedObjectCoordinates = T("FocusUnavailable");
        _focusPointSummary = T("NotFocused");
        AnalyzeCommand = new AsyncRelayCommand(AnalyzeAsync);
        ExportCommand = new AsyncRelayCommand(ExportAsync, () => LastSnapshot is not null);
        GenerateVideoCommand = new AsyncRelayCommand(GenerateVideoAsync, () => LastSnapshot is not null);
        RefreshOptions();
        _localizationService.PropertyChanged += OnLocalizationPropertyChanged;
    }

    private WorkbenchSnapshot? LastSnapshot { get; set; }

    public AsyncRelayCommand AnalyzeCommand { get; }

    public AsyncRelayCommand ExportCommand { get; }

    public AsyncRelayCommand GenerateVideoCommand { get; }

    public ObservableCollection<SelectionOptionViewModel<ApplicationLanguage>> SupportedLanguages { get; } = [];

    public ObservableCollection<SelectionOptionViewModel<ApplicationTheme>> SupportedThemes { get; } = [];

    public ObservableCollection<SeamSegmentViewModel> Seams { get; } = [];

    public ObservableCollection<CapabilityStatusViewModel> Capabilities { get; } = [];

    public ObservableCollection<PlannedPathSegmentViewModel> PlannedPaths { get; } = [];

    public ObservableCollection<ModelBindingViewModel> ModelBindings { get; } = [];

    public ObservableCollection<PerceptionModuleResultViewModel> PerceptionResults { get; } = [];

    public ObservableCollection<WorkbenchSessionRecordViewModel> History { get; } = [];

    public Model3DGroup SceneContent { get; } = new();

    public string WorkingDirectory
    {
        get => _workingDirectory;
        private set => SetProperty(ref _workingDirectory, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string DataSetSummary
    {
        get => _dataSetSummary;
        private set => SetProperty(ref _dataSetSummary, value);
    }

    public string DetectionSummary
    {
        get => _detectionSummary;
        private set => SetProperty(ref _detectionSummary, value);
    }

    public string MetaSummary
    {
        get => _metaSummary;
        private set => SetProperty(ref _metaSummary, value);
    }

    public string PlanningSummary
    {
        get => _planningSummary;
        private set => SetProperty(ref _planningSummary, value);
    }

    public string ExportSummary
    {
        get => _exportSummary;
        private set => SetProperty(ref _exportSummary, value);
    }

    public string VideoSummary
    {
        get => _videoSummary;
        private set => SetProperty(ref _videoSummary, value);
    }

    public string VideoStatus
    {
        get => _videoStatus;
        private set => SetProperty(ref _videoStatus, value);
    }

    public string ErrorText
    {
        get => _errorText;
        private set => SetProperty(ref _errorText, value);
    }

    public int PointCloudCount
    {
        get => _pointCloudCount;
        private set => SetProperty(ref _pointCloudCount, value);
    }

    public int MeshTriangleCount
    {
        get => _meshTriangleCount;
        private set => SetProperty(ref _meshTriangleCount, value);
    }

    public SeamSegmentViewModel? SelectedSeam
    {
        get => _selectedSeam;
        set
        {
            if (!SetProperty(ref _selectedSeam, value))
            {
                return;
            }

            if (value is not null && SelectedPlannedPath?.SeamId != value.Id)
            {
                SetSelectedPlannedPathFromSync(PlannedPaths.FirstOrDefault(path => path.SeamId == value.Id));
            }

            RebuildSceneFromCurrent();
        }
    }

    public PlannedPathSegmentViewModel? SelectedPlannedPath
    {
        get => _selectedPlannedPath;
        set
        {
            if (!SetProperty(ref _selectedPlannedPath, value))
            {
                return;
            }

            if (value is not null && SelectedSeam?.Id != value.SeamId)
            {
                SetSelectedSeamFromSync(Seams.FirstOrDefault(seam => seam.Id == value.SeamId));
            }

            RebuildSceneFromCurrent();
        }
    }

    public Point3D SceneCenter
    {
        get => _sceneCenter;
        private set => SetProperty(ref _sceneCenter, value);
    }

    public double SceneRadius
    {
        get => _sceneRadius;
        private set => SetProperty(ref _sceneRadius, value);
    }

    public Point3D? FocusPoint
    {
        get => _focusPoint;
        private set => SetProperty(ref _focusPoint, value);
    }

    public double FocusRadius
    {
        get => _focusRadius;
        private set => SetProperty(ref _focusRadius, value);
    }

    public string SelectedObjectTitle
    {
        get => _selectedObjectTitle;
        private set => SetProperty(ref _selectedObjectTitle, value);
    }

    public string SelectedObjectKind
    {
        get => _selectedObjectKind;
        private set => SetProperty(ref _selectedObjectKind, value);
    }

    public string SelectedObjectPrimary
    {
        get => _selectedObjectPrimary;
        private set => SetProperty(ref _selectedObjectPrimary, value);
    }

    public string SelectedObjectSecondary
    {
        get => _selectedObjectSecondary;
        private set => SetProperty(ref _selectedObjectSecondary, value);
    }

    public string SelectedObjectCoordinates
    {
        get => _selectedObjectCoordinates;
        private set => SetProperty(ref _selectedObjectCoordinates, value);
    }

    public string FocusPointSummary
    {
        get => _focusPointSummary;
        private set => SetProperty(ref _focusPointSummary, value);
    }

    public SelectionOptionViewModel<ApplicationLanguage>? SelectedLanguageOption
    {
        get => _selectedLanguageOption;
        set
        {
            if (!SetProperty(ref _selectedLanguageOption, value))
            {
                return;
            }

            if (value is not null)
            {
                _localizationService.ApplyLanguage(value.Value);
            }
        }
    }

    public SelectionOptionViewModel<ApplicationTheme>? SelectedThemeOption
    {
        get => _selectedThemeOption;
        set
        {
            if (!SetProperty(ref _selectedThemeOption, value))
            {
                return;
            }

            if (value is not null)
            {
                _themeService.ApplyTheme(value.Value);
            }
        }
    }

    public string AppTitle => T("AppTitle");
    public string AppSubtitle => T("AppSubtitle");
    public string AnalyzeButtonText => T("Analyze");
    public string ExportButtonText => T("ExportJson");
    public string GenerateVideoButtonText => T("GenerateVideo");
    public string WorkingDirectoryLabel => T("WorkingDirectory");
    public string DatasetLabel => T("Dataset");
    public string DetectionSummaryLabel => T("DetectionSummary");
    public string PlanningLabel => T("Planning");
    public string VideoLabel => T("Video");
    public string OverviewTabText => T("OverviewTab");
    public string View3DTabText => T("View3DTab");
    public string SeamsTabText => T("SeamsTab");
    public string PlanningTabText => T("PlanningTab");
    public string HistoryExportTabText => T("HistoryExportTab");
    public string InferenceTabText => T("InferenceTab");
    public string VideoTabText => T("VideoTab");
    public string SettingsTabText => T("SettingsTab");
    public string WorkspaceSummaryTitle => T("WorkspaceSummary");
    public string CurrentErrorsTitle => T("CurrentErrors");
    public string CapabilityRoadmapTitle => T("CapabilityRoadmap");
    public string View3DTitle => T("View3DTitle");
    public string CurrentSelectionTitle => T("CurrentSelection");
    public string ValidationGuideTitle => T("ValidationGuide");
    public string LegendTitle => T("Legend");
    public string ResetViewButtonText => T("ResetView");
    public string DetectedSeamsTitle => T("DetectedSeams");
    public string PathPlanningSkeletonTitle => T("PathPlanningSkeleton");
    public string JsonExportTitle => T("JsonExport");
    public string TaskHistoryTitle => T("TaskHistory");
    public string ModelBindingsTitle => T("ModelBindings");
    public string InferenceResultsTitle => T("InferenceResults");
    public string VideoPipelineTitle => T("VideoPipeline");
    public string RunVideoPipelineButtonText => T("RunVideoPipeline");
    public string ProducedArtifactsTitle => T("ProducedArtifacts");
    public string SettingsTitle => T("SettingsTitle");
    public string LanguageLabel => T("Language");
    public string LanguageHelpText => T("LanguageHelp");
    public string ThemeLabel => T("Theme");
    public string ThemeHelpText => T("ThemeHelp");
    public string SettingsSummaryText => T("SettingsSummary");
    public string MouseControlsTitle => T("MouseControls");
    public string MouseOrbitText => T("MouseOrbit");
    public string MousePanText => T("MousePan");
    public string MouseZoomText => T("MouseZoom");
    public string MouseResetText => T("MouseReset");
    public string OrientationAxesTitle => T("OrientationAxes");
    public string StartLabelText => T("Start");
    public string EndLabelText => T("End");
    public string PointSamplesText => string.Format(T("PointSamples"), PointCloudCount);
    public string GunTrianglesText => string.Format(T("GunTriangles"), MeshTriangleCount);
    public string VideoPipelineHelpText =>
        _localizationService.CurrentLanguage == ApplicationLanguage.English
            ? "This tab invokes `焊接测试/weld_pipeline.py` to render preview images, comparison image, seam JSON and MP4 output."
            : "该页面会调用 `焊接测试/weld_pipeline.py` 生成预览图、对比图、焊缝 JSON 和 MP4 输出。";
    public string ProducedArtifactsHelpText =>
        _localizationService.CurrentLanguage == ApplicationLanguage.English
            ? "Preview / comparison / JSON / MP4 paths are written under the dataset `exports/video` directory."
            : "预览图、对比图、JSON 和 MP4 路径会写入数据集目录下的 `exports/video`。";
    public string ValidationGuideBodyText => T("ValidationGuideBody");
    public string LegendPointCloudText => T("LegendPointCloud");
    public string LegendGunMeshText => T("LegendGunMesh");
    public string LegendSeamLineText => T("LegendSeamLine");
    public string LegendSeamMarkersText => T("LegendSeamMarkers");
    public string LegendPlanLineText => T("LegendPlanLine");
    public string LegendPlanMarkersText => T("LegendPlanMarkers");
    public string ColumnIdText => T("ColumnId");
    public string ColumnNameText => T("ColumnName");
    public string ColumnStartText => T("ColumnStart");
    public string ColumnEndText => T("ColumnEnd");
    public string ColumnApproachText => T("ColumnApproach");
    public string ColumnSeamText => T("ColumnSeam");
    public string ColumnLengthText => T("ColumnLength");
    public string ColumnTimeText => T("ColumnTime");
    public string ColumnStatusText => T("ColumnStatus");
    public string ColumnSummaryText => T("ColumnSummary");
    public string ColumnExportText => T("ColumnExport");

    public async Task InitializeAsync() => await AnalyzeAsync();

    private async Task AnalyzeAsync()
    {
        try
        {
            StatusText = T("StatusAnalyzing");
            ErrorText = string.Empty;
            var snapshot = await _workbenchOrchestrator.AnalyzeAsync(_searchRootDirectory, CancellationToken.None);
            Apply(snapshot);
            LastSnapshot = snapshot;
            ExportCommand.RaiseCanExecuteChanged();
            GenerateVideoCommand.RaiseCanExecuteChanged();
            StatusText = T("StatusAnalyzeCompleted");
        }
        catch (Exception ex)
        {
            StatusText = T("StatusAnalyzeFailed");
            WorkingDirectory = _searchRootDirectory;
            ErrorText = ex.Message;
        }
    }

    private async Task ExportAsync()
    {
        try
        {
            var exportPath = await _workbenchOrchestrator.ExportLatestAsync(CancellationToken.None);
            ExportSummary = exportPath;
            StatusText = T("StatusExportCompleted");
        }
        catch (Exception ex)
        {
            StatusText = T("StatusExportFailed");
            ErrorText = ex.Message;
        }
    }

    private async Task GenerateVideoAsync()
    {
        try
        {
            StatusText = T("StatusGeneratingVideo");
            VideoStatus = T("StatusRunningVideoPipeline");
            ErrorText = string.Empty;
            var videoResult = await _workbenchOrchestrator.GenerateVideoAsync(CancellationToken.None);
            VideoSummary = string.Format(T("SummaryVideo"), Path.GetFileName(videoResult.VideoPath), videoResult.SeamCount, videoResult.FramesPerSecond);
            VideoStatus = videoResult.VideoPath;
            StatusText = T("StatusVideoCompleted");
        }
        catch (Exception ex)
        {
            StatusText = T("StatusVideoFailed");
            VideoStatus = T("StatusGenerationFailed");
            ErrorText = ex.Message;
        }
    }

    private void Apply(WorkbenchSnapshot snapshot)
    {
        WorkingDirectory = snapshot.DataSet.DataDirectory;
        DataSetSummary = string.Format(T("SummaryDataSet"),
            Path.GetFileName(snapshot.DataSet.PointCloudPath),
            Path.GetFileName(snapshot.DataSet.GunModelPath),
            Path.GetFileName(snapshot.DataSet.ReferenceImagePath));
        DetectionSummary = string.Format(T("SummaryDetection"),
            snapshot.DetectionResult.SeamsWorld.Count,
            snapshot.DetectionResult.PointCount,
            snapshot.DetectionResult.GunVertexCount);
        PlanningSummary = string.Format(T("SummaryPlanning"), LocalizePlannerName(snapshot.PlannedPath.PlannerName), LocalizePlanningSummary(snapshot.PlannedPath.Summary));
        ExportSummary = snapshot.ExportPath;
        VideoSummary = snapshot.VideoResult is null
            ? T("NotExecuted")
            : string.Format(T("SummaryVideo"),
                Path.GetFileName(snapshot.VideoResult.VideoPath),
                snapshot.VideoResult.SeamCount,
                snapshot.VideoResult.FramesPerSecond);
        VideoStatus = snapshot.VideoResult?.VideoPath ?? T("PythonPipelineIdle");

        var meta = snapshot.DetectionResult.DetectionMeta;
        MetaSummary = string.Format(T("SummaryMeta"),
            meta.BackPlaneZ,
            meta.FrontPlaneZ,
            meta.InnerBoundsMin,
            meta.InnerBoundsMax);

        PointCloudCount = snapshot.Scene.PointCloud.Count;
        MeshTriangleCount = snapshot.Scene.GunModel.Triangles.Count;
        OnPropertyChanged(nameof(PointSamplesText));
        OnPropertyChanged(nameof(GunTrianglesText));

        _lastAppliedSnapshot = snapshot;

        RebuildLocalizedCollections(snapshot);
        ReplaceCollection(Capabilities, snapshot.CapabilityRoadmap.Select(capability => new CapabilityStatusViewModel(capability, _localizationService)));
        ReplaceCollection(ModelBindings, snapshot.ModelBindings.Select(static binding => new ModelBindingViewModel(binding)));
        ReplaceCollection(PerceptionResults, snapshot.PerceptionResults.Select(static result => new PerceptionModuleResultViewModel(result)));

        SelectedSeam = Seams.FirstOrDefault();
        SelectedPlannedPath = PlannedPaths.FirstOrDefault();
        _currentScene = snapshot.Scene;
        UpdateSceneMetrics(snapshot.Scene);
        RebuildScene(snapshot.Scene);
    }

    private void RebuildScene(VisualizationScene scene)
    {
        _currentScene = scene;
        SceneContent.Children.Clear();
        SceneContent.Children.Add(new AmbientLight(System.Windows.Media.Color.FromRgb(120, 120, 120)));
        SceneContent.Children.Add(new DirectionalLight(System.Windows.Media.Color.FromRgb(255, 244, 235), new Vector3D(-1, -1, -2)));
        SceneContent.Children.Add(BuildPointCloudModel(scene.PointCloud));
        SceneContent.Children.Add(BuildMeshModel(scene.GunModel));

        foreach (var seam in scene.Seams)
        {
            var isSelected = SelectedSeam?.Id == seam.Id;
            SceneContent.Children.Add(BuildLineModel(seam.Start, seam.End, isSelected ? 0.0034 : 0.0010, isSelected ? Brushes.Lime : Brushes.DarkOrange));
            SceneContent.Children.Add(BuildMarkerModel(seam.Start, isSelected ? 0.0066 : 0.0033, isSelected ? Brushes.LawnGreen : Brushes.Gold));
            SceneContent.Children.Add(BuildMarkerModel(seam.End, isSelected ? 0.0066 : 0.0033, isSelected ? Brushes.HotPink : Brushes.OrangeRed));
        }

        if (scene.PlannedPath is not null)
        {
            foreach (var segment in scene.PlannedPath.Segments)
            {
                var isSelected = SelectedPlannedPath?.SeamId == segment.SeamId;
                SceneContent.Children.Add(BuildLineModel(segment.Start, segment.End, isSelected ? 0.0038 : 0.0014, isSelected ? Brushes.Aqua : Brushes.DeepSkyBlue));
                SceneContent.Children.Add(BuildMarkerModel(segment.Start, isSelected ? 0.0070 : 0.0040, isSelected ? Brushes.Yellow : Brushes.LimeGreen));
                SceneContent.Children.Add(BuildMarkerModel(segment.End, isSelected ? 0.0070 : 0.0040, isSelected ? Brushes.Fuchsia : Brushes.MediumPurple));
            }
        }
    }

    private void RebuildSceneFromCurrent()
    {
        if (_currentScene is not null)
        {
            UpdateSceneMetrics(_currentScene);
            RebuildScene(_currentScene);
        }
    }

    private void SetSelectedSeamFromSync(SeamSegmentViewModel? value)
    {
        if (SetProperty(ref _selectedSeam, value, nameof(SelectedSeam)))
        {
            RebuildSceneFromCurrent();
        }
    }

    private void SetSelectedPlannedPathFromSync(PlannedPathSegmentViewModel? value)
    {
        if (SetProperty(ref _selectedPlannedPath, value, nameof(SelectedPlannedPath)))
        {
            RebuildSceneFromCurrent();
        }
    }

    private void UpdateSceneMetrics(VisualizationScene scene)
    {
        var points = new List<DomainVector3D>(scene.PointCloud.Count + scene.GunModel.Vertices.Count);
        points.AddRange(scene.PointCloud.Select(static point => point.Position));
        points.AddRange(scene.GunModel.Vertices);

        if (points.Count == 0)
        {
            SceneCenter = new Point3D(0, 0, 0);
            SceneRadius = 1;
        }
        else
        {
            var minX = points.Min(static point => point.X);
            var minY = points.Min(static point => point.Y);
            var minZ = points.Min(static point => point.Z);
            var maxX = points.Max(static point => point.X);
            var maxY = points.Max(static point => point.Y);
            var maxZ = points.Max(static point => point.Z);
            var center = new Point3D((minX + maxX) * 0.5, (minY + maxY) * 0.5, (minZ + maxZ) * 0.5);
            var radius = Math.Sqrt(Math.Pow(maxX - minX, 2) + Math.Pow(maxY - minY, 2) + Math.Pow(maxZ - minZ, 2)) * 0.5;
            SceneCenter = center;
            SceneRadius = Math.Max(radius, 0.05);
        }

        if (SelectedPlannedPath is not null)
        {
            var segment = SelectedPlannedPath.Model;
            FocusPoint = Midpoint(segment.Start, segment.End);
            FocusRadius = Math.Max(segment.EstimatedLength * 1.5, 0.035);
            UpdateSelectionInfo();
            return;
        }

        if (SelectedSeam is not null)
        {
            var seam = SelectedSeam.Model;
            FocusPoint = Midpoint(seam.Start, seam.End);
            FocusRadius = Math.Max(Distance(seam.Start, seam.End) * 1.5, 0.035);
            UpdateSelectionInfo();
            return;
        }

        FocusPoint = null;
        FocusRadius = SceneRadius;
        UpdateSelectionInfo();
    }

    private static GeometryModel3D BuildPointCloudModel(IReadOnlyList<PointCloudPoint> points)
    {
        var mesh = new MeshGeometry3D();
        foreach (var point in points)
        {
            AddCube(mesh, point.Position.X, point.Position.Y, point.Position.Z, 0.0015);
        }

        return new GeometryModel3D
        {
            Geometry = mesh,
            Material = new DiffuseMaterial(System.Windows.Media.Brushes.SteelBlue),
            BackMaterial = new DiffuseMaterial(System.Windows.Media.Brushes.SteelBlue)
        };
    }

    private static GeometryModel3D BuildMeshModel(MeshGeometryData meshData)
    {
        var mesh = new MeshGeometry3D();
        foreach (var vertex in meshData.Vertices)
        {
            mesh.Positions.Add(new Point3D(vertex.X, vertex.Y, vertex.Z));
        }

        foreach (var triangle in meshData.Triangles)
        {
            mesh.TriangleIndices.Add(triangle.A);
            mesh.TriangleIndices.Add(triangle.B);
            mesh.TriangleIndices.Add(triangle.C);
        }

        return new GeometryModel3D
        {
            Geometry = mesh,
            Material = new DiffuseMaterial(System.Windows.Media.Brushes.SandyBrown),
            BackMaterial = new DiffuseMaterial(System.Windows.Media.Brushes.Peru)
        };
    }

    private static GeometryModel3D BuildMarkerModel(DomainVector3D point, double size, Brush brush)
    {
        var mesh = new MeshGeometry3D();
        AddCube(mesh, point.X, point.Y, point.Z, size);

        return new GeometryModel3D
        {
            Geometry = mesh,
            Material = new DiffuseMaterial(brush),
            BackMaterial = new DiffuseMaterial(brush)
        };
    }

    private static GeometryModel3D BuildLineModel(DomainVector3D start, DomainVector3D end, double thickness, Brush brush)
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

    private static void AddPrism(MeshGeometry3D mesh, DomainVector3D start, DomainVector3D end, double thickness)
    {
        var direction = new DomainVector3D(end.X - start.X, end.Y - start.Y, end.Z - start.Z);
        var length = Math.Sqrt((direction.X * direction.X) + (direction.Y * direction.Y) + (direction.Z * direction.Z));
        if (length < 1e-8)
        {
            AddCube(mesh, start.X, start.Y, start.Z, thickness * 3);
            return;
        }

        var forward = Normalize(direction);
        var upSeed = Math.Abs(forward.Y) > 0.9 ? new DomainVector3D(1, 0, 0) : new DomainVector3D(0, 1, 0);
        var right = Normalize(Cross(forward, upSeed));
        var up = Normalize(Cross(right, forward));
        var half = thickness / 2;

        var r = Scale(right, half);
        var u = Scale(up, half);

        var p0 = ToPoint3D(Add(start, Add(r, u)));
        var p1 = ToPoint3D(Add(start, Add(r, Scale(u, -1))));
        var p2 = ToPoint3D(Add(start, Add(Scale(r, -1), Scale(u, -1))));
        var p3 = ToPoint3D(Add(start, Add(Scale(r, -1), u)));
        var p4 = ToPoint3D(Add(end, Add(r, u)));
        var p5 = ToPoint3D(Add(end, Add(r, Scale(u, -1))));
        var p6 = ToPoint3D(Add(end, Add(Scale(r, -1), Scale(u, -1))));
        var p7 = ToPoint3D(Add(end, Add(Scale(r, -1), u)));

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

    private static DomainVector3D Add(DomainVector3D left, DomainVector3D right) => new(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
    private static DomainVector3D Scale(DomainVector3D value, double scale) => new(value.X * scale, value.Y * scale, value.Z * scale);
    private static DomainVector3D Cross(DomainVector3D left, DomainVector3D right) => new((left.Y * right.Z) - (left.Z * right.Y), (left.Z * right.X) - (left.X * right.Z), (left.X * right.Y) - (left.Y * right.X));

    private static DomainVector3D Normalize(DomainVector3D value)
    {
        var length = Math.Sqrt((value.X * value.X) + (value.Y * value.Y) + (value.Z * value.Z));
        return length < 1e-8 ? new DomainVector3D(0, 0, 0) : new DomainVector3D(value.X / length, value.Y / length, value.Z / length);
    }

    private static Point3D Midpoint(DomainVector3D start, DomainVector3D end) => new((start.X + end.X) * 0.5, (start.Y + end.Y) * 0.5, (start.Z + end.Z) * 0.5);

    private static double Distance(DomainVector3D start, DomainVector3D end)
        => Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2) + Math.Pow(end.Z - start.Z, 2));

    private void UpdateSelectionInfo()
    {
        FocusPointSummary = FocusPoint is { } focus
            ? string.Format(T("FocusSummary"), focus.X, focus.Y, focus.Z, FocusRadius)
            : T("NotFocused");

        if (SelectedPlannedPath is not null)
        {
            var segment = SelectedPlannedPath.Model;
            SelectedObjectTitle = string.Format(T("PlanningSelectionTitle"), SelectedPlannedPath.SeamName);
            SelectedObjectKind = T("PlanningSelectionKind");
            SelectedObjectPrimary = string.Format(T("PlanningSelectionPrimary"), segment.SeamId, segment.EstimatedLength);
            SelectedObjectSecondary = string.Format(T("PlanningSelectionSecondary"), segment.Start, segment.End);
            SelectedObjectCoordinates = string.Format(T("SelectionCoordinates"), segment.Approach, FocusPointSummary);
            return;
        }

        if (SelectedSeam is not null)
        {
            var seam = SelectedSeam.Model;
            SelectedObjectTitle = string.Format(T("SeamSelectionTitle"), SelectedSeam.Name);
            SelectedObjectKind = T("SeamSelectionKind");
            SelectedObjectPrimary = string.Format(T("SeamSelectionPrimary"), seam.Id);
            SelectedObjectSecondary = string.Format(T("PlanningSelectionSecondary"), seam.Start, seam.End);
            SelectedObjectCoordinates = string.Format(T("SelectionCoordinates"), seam.Approach, FocusPointSummary);
            return;
        }

        SelectedObjectTitle = T("NoSelection");
        SelectedObjectKind = T("SelectionKindNone");
        SelectedObjectPrimary = T("SelectionHintPrimary");
        SelectedObjectSecondary = T("SelectionHintSecondary");
        SelectedObjectCoordinates = string.Format(T("SceneSummary"), SceneCenter.X, SceneCenter.Y, SceneCenter.Z, SceneRadius);
    }

    private static Point3D ToPoint3D(DomainVector3D value) => new(value.X, value.Y, value.Z);
    private string T(string key) => _localizationService.GetString(key);

    private void RefreshOptions()
    {
        SupportedLanguages.Clear();
        var chinese = new SelectionOptionViewModel<ApplicationLanguage>(ApplicationLanguage.Chinese, T("Chinese"));
        var english = new SelectionOptionViewModel<ApplicationLanguage>(ApplicationLanguage.English, T("English"));
        SupportedLanguages.Add(chinese);
        SupportedLanguages.Add(english);
        _selectedLanguageOption = _localizationService.CurrentLanguage == ApplicationLanguage.English ? english : chinese;

        SupportedThemes.Clear();
        var light = new SelectionOptionViewModel<ApplicationTheme>(ApplicationTheme.Light, T("LightTheme"));
        var dark = new SelectionOptionViewModel<ApplicationTheme>(ApplicationTheme.Dark, T("DarkTheme"));
        SupportedThemes.Add(light);
        SupportedThemes.Add(dark);
        _selectedThemeOption = _themeService.CurrentTheme == ApplicationTheme.Dark ? dark : light;
    }

    private void OnLocalizationPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not nameof(ILocalizationService.CurrentLanguage) and not "Item[]")
        {
            return;
        }

        RefreshOptions();
        UpdateSelectionInfo();
        StatusText = TranslateCurrentStatus(_statusText);
        VideoStatus = TranslateCurrentStatus(_videoStatus);

        if (_lastAppliedSnapshot is not null)
        {
            ReapplyLocalizedSnapshotSummaries(_lastAppliedSnapshot);
            RebuildLocalizedCollections(_lastAppliedSnapshot);
            ReplaceCollection(Capabilities, _lastAppliedSnapshot.CapabilityRoadmap.Select(capability => new CapabilityStatusViewModel(capability, _localizationService)));
        }

        var propertyNames = new[]
        {
            nameof(SelectedLanguageOption), nameof(SelectedThemeOption), nameof(AppTitle), nameof(AppSubtitle),
            nameof(AnalyzeButtonText), nameof(ExportButtonText), nameof(GenerateVideoButtonText), nameof(WorkingDirectoryLabel),
            nameof(DatasetLabel), nameof(DetectionSummaryLabel), nameof(PlanningLabel), nameof(VideoLabel),
            nameof(OverviewTabText), nameof(View3DTabText), nameof(SeamsTabText), nameof(PlanningTabText),
            nameof(HistoryExportTabText), nameof(InferenceTabText), nameof(VideoTabText), nameof(SettingsTabText),
            nameof(WorkspaceSummaryTitle), nameof(CurrentErrorsTitle), nameof(CapabilityRoadmapTitle), nameof(View3DTitle),
            nameof(CurrentSelectionTitle), nameof(ValidationGuideTitle), nameof(LegendTitle), nameof(ResetViewButtonText),
            nameof(DetectedSeamsTitle), nameof(PathPlanningSkeletonTitle), nameof(JsonExportTitle), nameof(TaskHistoryTitle),
            nameof(ModelBindingsTitle), nameof(InferenceResultsTitle), nameof(VideoPipelineTitle), nameof(RunVideoPipelineButtonText),
            nameof(ProducedArtifactsTitle), nameof(SettingsTitle), nameof(LanguageLabel), nameof(LanguageHelpText),
            nameof(ThemeLabel), nameof(ThemeHelpText), nameof(SettingsSummaryText), nameof(MouseControlsTitle),
            nameof(MouseOrbitText), nameof(MousePanText), nameof(MouseZoomText), nameof(MouseResetText),
            nameof(OrientationAxesTitle), nameof(StartLabelText), nameof(EndLabelText), nameof(PointSamplesText),
            nameof(GunTrianglesText), nameof(VideoPipelineHelpText), nameof(ProducedArtifactsHelpText),
            nameof(ValidationGuideBodyText), nameof(LegendPointCloudText), nameof(LegendGunMeshText),
            nameof(LegendSeamLineText), nameof(LegendSeamMarkersText), nameof(LegendPlanLineText),
            nameof(LegendPlanMarkersText), nameof(ColumnIdText), nameof(ColumnNameText), nameof(ColumnStartText),
            nameof(ColumnEndText), nameof(ColumnApproachText), nameof(ColumnSeamText), nameof(ColumnLengthText),
            nameof(ColumnTimeText), nameof(ColumnStatusText), nameof(ColumnSummaryText), nameof(ColumnExportText)
        };

        foreach (var propertyName in propertyNames)
        {
            OnPropertyChanged(propertyName);
        }
    }

    private string TranslateCurrentStatus(string current) => current switch
    {
        "Idle" or "空闲" => T("Idle"),
        "Analyzing seam detection workspace" or "正在分析焊缝工作区" => T("StatusAnalyzing"),
        "Analysis completed" or "分析完成" => T("StatusAnalyzeCompleted"),
        "Analysis failed" or "分析失败" => T("StatusAnalyzeFailed"),
        "JSON export completed" or "JSON 导出完成" => T("StatusExportCompleted"),
        "Export failed" or "导出失败" => T("StatusExportFailed"),
        "Generating weld video" or "正在生成焊接视频" => T("StatusGeneratingVideo"),
        "Running weld_pipeline.py" or "正在运行 weld_pipeline.py" => T("StatusRunningVideoPipeline"),
        "Video generation completed" or "视频生成完成" => T("StatusVideoCompleted"),
        "Video generation failed" or "视频生成失败" => T("StatusVideoFailed"),
        "Generation failed" or "生成失败" => T("StatusGenerationFailed"),
        "Python pipeline idle" or "Python 流程空闲" => T("PythonPipelineIdle"),
        _ => current
    };

    private void ReapplyLocalizedSnapshotSummaries(WorkbenchSnapshot snapshot)
    {
        DataSetSummary = string.Format(T("SummaryDataSet"),
            Path.GetFileName(snapshot.DataSet.PointCloudPath),
            Path.GetFileName(snapshot.DataSet.GunModelPath),
            Path.GetFileName(snapshot.DataSet.ReferenceImagePath));
        DetectionSummary = string.Format(T("SummaryDetection"),
            snapshot.DetectionResult.SeamsWorld.Count,
            snapshot.DetectionResult.PointCount,
            snapshot.DetectionResult.GunVertexCount);
        PlanningSummary = string.Format(T("SummaryPlanning"), LocalizePlannerName(snapshot.PlannedPath.PlannerName), LocalizePlanningSummary(snapshot.PlannedPath.Summary));
        VideoSummary = snapshot.VideoResult is null
            ? T("NotExecuted")
            : string.Format(T("SummaryVideo"),
                Path.GetFileName(snapshot.VideoResult.VideoPath),
                snapshot.VideoResult.SeamCount,
                snapshot.VideoResult.FramesPerSecond);

        var meta = snapshot.DetectionResult.DetectionMeta;
        MetaSummary = string.Format(T("SummaryMeta"),
            meta.BackPlaneZ,
            meta.FrontPlaneZ,
            meta.InnerBoundsMin,
            meta.InnerBoundsMax);
    }

    private void RebuildLocalizedCollections(WorkbenchSnapshot snapshot)
    {
        var selectedSeamId = SelectedSeam?.Id;
        var selectedPlannedPathSeamId = SelectedPlannedPath?.SeamId;

        ReplaceCollection(Seams, snapshot.DetectionResult.SeamsWorld.Select(seam => new SeamSegmentViewModel(seam, _localizationService)));
        ReplaceCollection(PlannedPaths, snapshot.PlannedPath.Segments.Select(segment => new PlannedPathSegmentViewModel(segment, _localizationService)));
        ReplaceCollection(History, snapshot.History.Select(entry => new WorkbenchSessionRecordViewModel(entry, _localizationService)));

        if (selectedSeamId is not null)
        {
            SetSelectedSeamFromSync(Seams.FirstOrDefault(seam => seam.Id == selectedSeamId.Value));
        }

        if (selectedPlannedPathSeamId is not null)
        {
            SetSelectedPlannedPathFromSync(PlannedPaths.FirstOrDefault(path => path.SeamId == selectedPlannedPathSeamId.Value));
        }
    }

    private static void ReplaceCollection<T>(ObservableCollection<T> collection, IEnumerable<T> values)
    {
        collection.Clear();
        foreach (var value in values)
        {
            collection.Add(value);
        }
    }

    private string LocalizePlanningSummary(string summary)
    {
        if (_localizationService.CurrentLanguage != ApplicationLanguage.Chinese)
        {
            return summary;
        }

        if (string.Equals(summary, "No seam segments are available for integrated robot planning yet.", StringComparison.Ordinal))
        {
            return T("NoSeamsForPlanning");
        }

        var match = System.Text.RegularExpressions.Regex.Match(
            summary,
            @"Generated\s+(\d+)\s+robot-oriented path segments with pose alignment, inverse-kinematics feasibility scoring, and coarse collision clearance checks\.",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        return match.Success
            ? string.Format(T("IntegratedPlannerSummary"), match.Groups[1].Value)
            : summary;
    }

    private string LocalizePlannerName(string plannerName)
    {
        if (_localizationService.CurrentLanguage != ApplicationLanguage.Chinese)
        {
            return plannerName;
        }

        return plannerName switch
        {
            "IntegratedRobotPlanner" => T("IntegratedRobotPlanner"),
            _ => plannerName
        };
    }
}
