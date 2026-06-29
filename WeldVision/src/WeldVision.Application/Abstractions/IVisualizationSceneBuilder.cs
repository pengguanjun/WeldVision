using WeldVision.Domain.Models;

namespace WeldVision.Application.Abstractions;

public interface IVisualizationSceneBuilder
{
    VisualizationScene BuildScene(WorkpieceDataSet dataSet, SeamDetectionResult detectionResult, PathPlanningResult? plannedPath);
}
