using WeldVision.Domain.Models;

namespace WeldVision.Domain.Modules;

public interface IParameterOptimizationModule
{
    string Name { get; }

    Task OptimizeAsync(SeamDetectionResult detectionResult, CancellationToken cancellationToken);
}
