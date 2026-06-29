using WeldVision.Domain.Models;

namespace WeldVision.Application.Models;

public sealed record WorkbenchSnapshot(
    Guid SessionId,
    DateTimeOffset CreatedAt,
    WorkpieceDataSet DataSet,
    SeamDetectionResult DetectionResult,
    VisualizationScene Scene,
    PathPlanningResult PlannedPath,
    IReadOnlyList<PerceptionModuleResult> PerceptionResults,
    IReadOnlyList<ModelBinding> ModelBindings,
    IReadOnlyList<WorkbenchSessionRecord> History,
    string ExportPath,
    IReadOnlyList<CapabilityStatus> CapabilityRoadmap,
    VideoGenerationResult? VideoResult);
