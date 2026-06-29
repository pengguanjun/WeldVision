namespace WeldVision.Domain.Models;

public sealed record PerceptionModuleResult(
    string ModuleName,
    string Summary,
    IReadOnlyList<string> ProducedArtifacts);
