using WeldVision.Domain.Geometry;

namespace WeldVision.Domain.Models;

public sealed record DetectionMeta(
    double BackPlaneZ,
    double FrontPlaneZ,
    Bounds2D InnerBoundsMin,
    Bounds2D InnerBoundsMax,
    Bounds2D OuterBoundsMin,
    Bounds2D OuterBoundsMax);
