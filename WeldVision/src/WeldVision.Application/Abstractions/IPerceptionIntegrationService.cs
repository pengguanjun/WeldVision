using WeldVision.Domain.Models;

namespace WeldVision.Application.Abstractions;

public interface IPerceptionIntegrationService
{
    IReadOnlyList<ModelBinding> GetBindings();

    Task<IReadOnlyList<PerceptionModuleResult>> RunAsync(PerceptionRequest request, CancellationToken cancellationToken);
}
