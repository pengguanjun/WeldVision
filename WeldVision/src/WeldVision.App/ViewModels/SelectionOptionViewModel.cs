namespace WeldVision.App.ViewModels;

public sealed class SelectionOptionViewModel<T>(T value, string displayName)
{
    public T Value { get; } = value;

    public string DisplayName { get; } = displayName;

    public override string ToString() => DisplayName;
}
