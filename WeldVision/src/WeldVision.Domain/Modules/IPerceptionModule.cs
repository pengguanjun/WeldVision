using WeldVision.Domain.Models;

namespace WeldVision.Domain.Modules;

public interface IPerceptionModule
{
    string Name { get; }

    string Category { get; }

    string Runtime { get; }

    ModelBinding Binding { get; }

    Task<PerceptionModuleResult> RunAsync(PerceptionRequest request, CancellationToken cancellationToken);
}
