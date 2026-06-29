using WeldVision.Domain.Models;

namespace WeldVision.Application.Abstractions;

public interface IPathPlanningService
{
    Task<PathPlanningResult> PlanAsync(PathPlanningRequest request, CancellationToken cancellationToken);
}
