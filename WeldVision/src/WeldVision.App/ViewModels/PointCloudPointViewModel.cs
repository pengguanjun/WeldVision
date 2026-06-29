using System.Windows.Media;
using WeldVision.Domain.Models;

namespace WeldVision.App.ViewModels;

public sealed class PointCloudPointViewModel(PointCloudPoint point)
{
    public double X { get; } = point.Position.X;

    public double Y { get; } = point.Position.Y;

    public double Z { get; } = point.Position.Z;

    public Color Color { get; } = Color.FromRgb(point.Red, point.Green, point.Blue);
}
