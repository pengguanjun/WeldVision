using WeldVision.Domain.Models;

namespace WeldVision.App.ViewModels;

public sealed class ModelBindingViewModel(ModelBinding binding)
{
    public string DisplayName { get; } = binding.DisplayName;

    public string Runtime { get; } = binding.Runtime;

    public string DefaultEntry { get; } = binding.DefaultEntry;

    public string Notes { get; } = binding.Notes;

    public string Artifacts { get; } = string.Join(" | ", binding.Artifacts.Select(static artifact => $"{artifact.Name}: {artifact.RelativePath}"));
}
