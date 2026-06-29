namespace WeldVision.Domain.Models;

public sealed record PathPlanningRequest(
    WorkpieceDataSet DataSet,
    SeamDetectionResult DetectionResult,
    string WorkingDirectory);
