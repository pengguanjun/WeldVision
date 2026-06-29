using WeldVision.Domain.Geometry;

namespace WeldVision.Domain.Models;

public sealed record PointCloudPoint(
    Vector3D Position,
    byte Red,
    byte Green,
    byte Blue);
