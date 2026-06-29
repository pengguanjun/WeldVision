namespace WeldVision.Domain.Models;

public sealed record WorkpieceDataSet(
    string DataDirectory,
    string PointCloudPath,
    string GunModelPath,
    string ReferenceImagePath);
