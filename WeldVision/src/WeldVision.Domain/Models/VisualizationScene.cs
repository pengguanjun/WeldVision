namespace WeldVision.Domain.Models;

public sealed record VisualizationScene(
    IReadOnlyList<PointCloudPoint> PointCloud,
    MeshGeometryData GunModel,
    IReadOnlyList<SeamSegment> Seams,
    PathPlanningResult? PlannedPath);
