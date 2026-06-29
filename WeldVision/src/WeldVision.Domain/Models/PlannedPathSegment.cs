using WeldVision.Domain.Geometry;

namespace WeldVision.Domain.Models;

public sealed record PlannedPathSegment(
    int SeamId,
    string SeamName,
    Vector3D Start,
    Vector3D End,
    Vector3D Approach,
    double EstimatedLength);
