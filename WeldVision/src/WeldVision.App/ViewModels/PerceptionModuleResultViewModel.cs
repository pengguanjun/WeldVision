using WeldVision.Domain.Models;

namespace WeldVision.App.ViewModels;

public sealed class PerceptionModuleResultViewModel(PerceptionModuleResult result)
{
    public string ModuleName { get; } = result.ModuleName;

    public string Summary { get; } = result.Summary;

    public string ProducedArtifacts { get; } = string.Join(" | ", result.ProducedArtifacts);
}
