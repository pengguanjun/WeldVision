namespace WeldVision.Domain.Models;

public sealed record ExportedWorkbenchRecord(
    Guid SessionId,
    DateTimeOffset ExportedAt,
    WorkpieceDataSet DataSet,
    SeamDetectionResult DetectionResult,
    PathPlanningResult? PlannedPath,
    IReadOnlyList<PerceptionModuleResult> PerceptionResults);
