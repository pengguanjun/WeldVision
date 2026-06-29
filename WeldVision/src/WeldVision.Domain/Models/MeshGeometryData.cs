using WeldVision.Domain.Geometry;

namespace WeldVision.Domain.Models;

public sealed record MeshGeometryData(
    string Name,
    IReadOnlyList<Vector3D> Vertices,
    IReadOnlyList<MeshTriangle> Triangles);
