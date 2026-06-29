using WeldVision.Domain.Models;

namespace WeldVision.Domain.Modules;

public interface IPathPlanningModule
{
    string Name { get; }

    Task<PathPlanningResult> PlanAsync(PathPlanningRequest request, CancellationToken cancellationToken);
}
