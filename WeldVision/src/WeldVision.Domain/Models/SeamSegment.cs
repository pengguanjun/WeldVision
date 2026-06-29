using WeldVision.Domain.Geometry;

namespace WeldVision.Domain.Models;

public sealed record SeamSegment(
    int Id,
    string Name,
    Vector3D Start,
    Vector3D End,
    Vector3D Approach);
