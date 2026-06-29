using WeldVision.Application.Abstractions;
using WeldVision.Application.Models;
using WeldVision.Domain.Models;

namespace WeldVision.Application.Services;

public sealed class WorkbenchOrchestrator(
    IWorkpieceDataService workpieceDataService,
    ISeamDetectionEngine seamDetectionEngine,
    IVisualizationSceneBuilder visualizationSceneBuilder,
    IPathPlanningService pathPlanningService,
    IPerceptionIntegrationService perceptionIntegrationService,
    IWorkbenchHistoryStore historyStore,
    IWorkbenchExporter exporter,
    IVideoGenerationService videoGenerationService) : IWorkbenchOrchestrator
{
    private WorkbenchSnapshot? _latestSnapshot;

    public async Task<WorkbenchSnapshot> AnalyzeAsync(string workingDirectory, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);

        var createdAt = DateTimeOffset.Now;
        var sessionId = Guid.NewGuid();
        var dataSet = workpieceDataService.DiscoverDefaultDataSet(workingDirectory);
        var detectionResult = await seamDetectionEngine.DetectAsync(dataSet, cancellationToken);

        var planningRequest = new PathPlanningRequest(dataSet, detectionResult, workingDirectory);
        var plannedPath = await pathPlanningService.PlanAsync(planningRequest, cancellationToken);

        var perceptionRequest = new PerceptionRequest(dataSet, detectionResult, workingDirectory);
        var perceptionResults = await perceptionIntegrationService.RunAsync(perceptionRequest, cancellationToken);

        var scene = visualizationSceneBuilder.BuildScene(dataSet, detectionResult, plannedPath);
        var bindings = perceptionIntegrationService.GetBindings();
        var exportPath = BuildDefaultExportPath(workingDirectory, createdAt, sessionId);

        var record = new WorkbenchSessionRecord(
            sessionId,
            createdAt,
            dataSet.DataDirectory,
            "Completed",
            $"Detected {detectionResult.SeamsWorld.Count} seams, planned {plannedPath.Segments.Count} path segments.",
            exportPath);

        await historyStore.AppendAsync(record, cancellationToken);
        var history = await historyStore.ListAsync(cancellationToken);

        var snapshot = new WorkbenchSnapshot(
            sessionId,
            createdAt,
            dataSet,
            detectionResult,
            scene,
            plannedPath,
            perceptionResults,
            bindings,
            history,
            exportPath,
            BuildRoadmap(bindings, plannedPath, perceptionResults),
            null);

        _latestSnapshot = snapshot;
        return snapshot;
    }

    public Task<IReadOnlyList<WorkbenchSessionRecord>> GetHistoryAsync(CancellationToken cancellationToken)
        => historyStore.ListAsync(cancellationToken);

    public async Task<string> ExportLatestAsync(CancellationToken cancellationToken)
    {
        var snapshot = _latestSnapshot ?? throw new InvalidOperationException("No workbench snapshot is available to export.");
        var record = new ExportedWorkbenchRecord(
            snapshot.SessionId,
            DateTimeOffset.Now,
            snapshot.DataSet,
            snapshot.DetectionResult,
            snapshot.PlannedPath,
            snapshot.PerceptionResults);

        return await exporter.ExportAsync(record, snapshot.DataSet.DataDirectory, cancellationToken);
    }

    public async Task<VideoGenerationResult> GenerateVideoAsync(CancellationToken cancellationToken)
    {
        var snapshot = _latestSnapshot ?? throw new InvalidOperationException("No workbench snapshot is available to generate video.");
        var videoResult = await videoGenerationService.GenerateAsync(snapshot.DataSet, snapshot.DataSet.DataDirectory, cancellationToken);
        _latestSnapshot = snapshot with { VideoResult = videoResult };
        return videoResult;
    }

    private static string BuildDefaultExportPath(string workingDirectory, DateTimeOffset createdAt, Guid sessionId)
    {
        var exportDirectory = Path.Combine(workingDirectory, "exports");
        var fileName = $"workbench-{createdAt:yyyyMMdd-HHmmss}-{sessionId:N}.json";
        return Path.Combine(exportDirectory, fileName);
    }

    private static IReadOnlyList<CapabilityStatus> BuildRoadmap(
        IReadOnlyList<ModelBinding> bindings,
        PathPlanningResult plannedPath,
        IReadOnlyList<PerceptionModuleResult> perceptionResults)
    {
        var bindingSummary = bindings.Count == 0
            ? "No deep learning or SLAM bindings have been registered yet."
            : string.Join(" | ", bindings.Select(static binding => $"{binding.DisplayName} [{binding.Runtime}] -> {binding.DefaultEntry}"));

        var perceptionSummary = perceptionResults.Count == 0
            ? "Perception integration interfaces are ready; no module execution has been bound yet."
            : string.Join(" | ", perceptionResults.Select(static result => result.Summary));

        return
        [
            new CapabilityStatus(
                "Seam Detection",
                "Integrated",
                "Native C++ seam detection remains the current production module for point cloud and weld seam analysis."),
            new CapabilityStatus(
                "Path Planning",
                plannedPath.Segments.Count > 0 ? "Skeleton Ready" : "Pending",
                $"{plannedPath.Summary} The planning module can now be swapped for robot-specific inverse kinematics and collision avoidance."),
            new CapabilityStatus(
                "SLAM and Deep Learning",
                bindings.Count > 0 ? "Interface Ready" : "Pending",
                $"{bindingSummary} {perceptionSummary}"),
            new CapabilityStatus(
                "Parameter Optimization",
                "Pending",
                "The domain contract remains open for process parameter optimization based on seam geometry and material context."),
            new CapabilityStatus(
                "Quality Monitoring",
                "Pending",
                "The architecture still reserves a quality monitoring extension point for melt pool inspection and closed-loop feedback.")
        ];
    }
}
