namespace WeldVision.Domain.Models;

public sealed record ModelBinding(
    string Key,
    string DisplayName,
    string Runtime,
    string DefaultEntry,
    IReadOnlyList<ModelArtifact> Artifacts,
    string Notes);
