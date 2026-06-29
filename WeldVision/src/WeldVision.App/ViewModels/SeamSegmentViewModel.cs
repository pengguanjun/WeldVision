using WeldVision.App.Services;
using WeldVision.Domain.Models;

namespace WeldVision.App.ViewModels;

public sealed class SeamSegmentViewModel
{
    public SeamSegmentViewModel(SeamSegment seam, ILocalizationService localizationService)
    {
        Id = seam.Id;
        Name = LocalizeName(seam.Name, seam.Id, localizationService);
        Start = seam.Start.ToString();
        End = seam.End.ToString();
        Approach = seam.Approach.ToString();
        Model = seam;
    }

    public int Id { get; }

    public string Name { get; }

    public string Start { get; }

    public string End { get; }

    public string Approach { get; }

    public SeamSegment Model { get; }

    private static string LocalizeName(string rawName, int seamId, ILocalizationService localizationService)
    {
        if (localizationService.CurrentLanguage != ApplicationLanguage.Chinese)
        {
            return rawName;
        }

        return rawName.StartsWith("Seam ", StringComparison.OrdinalIgnoreCase)
            ? string.Format(localizationService.GetString("SeamNamePrefix"), seamId)
            : rawName;
    }
}
