using WeldVision.Domain.Geometry;

namespace WeldVision.Domain.Models;

public sealed record SeamDetectionResult(
    string PointCloudPath,
    string GunModelPath,
    string ReferenceImagePath,
    long PointCount,
    long GunVertexCount,
    Vector3D CenterWorld,
    IReadOnlyList<IReadOnlyList<double>> BasisWorldColumns,
    DetectionMeta DetectionMeta,
    IReadOnlyList<SeamSegment> SeamsLocal,
    IReadOnlyList<SeamSegment> SeamsWorld);
