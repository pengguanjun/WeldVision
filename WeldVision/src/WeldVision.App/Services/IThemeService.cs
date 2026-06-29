using System.ComponentModel;

namespace WeldVision.App.Services;

public interface IThemeService : INotifyPropertyChanged
{
    ApplicationTheme CurrentTheme { get; }

    void ApplyTheme(ApplicationTheme theme);
}
