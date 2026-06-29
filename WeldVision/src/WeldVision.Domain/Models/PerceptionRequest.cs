namespace WeldVision.Domain.Models;

public sealed record PerceptionRequest(
    WorkpieceDataSet DataSet,
    SeamDetectionResult DetectionResult,
    string WorkingDirectory);
