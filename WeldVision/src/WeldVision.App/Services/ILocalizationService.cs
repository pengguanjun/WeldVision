using System.ComponentModel;

namespace WeldVision.App.Services;

public interface ILocalizationService : INotifyPropertyChanged
{
    ApplicationLanguage CurrentLanguage { get; }

    void ApplyLanguage(ApplicationLanguage language);

    string GetString(string key);
}
