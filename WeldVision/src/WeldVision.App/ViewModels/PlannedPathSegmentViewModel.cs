using WeldVision.App.Services;
using WeldVision.Domain.Models;

namespace WeldVision.App.ViewModels;

public sealed class PlannedPathSegmentViewModel
{
    public PlannedPathSegmentViewModel(PlannedPathSegment segment, ILocalizationService localizationService)
    {
        SeamId = segment.SeamId;
        SeamName = LocalizeName(segment.SeamName, segment.SeamId, localizationService);
        Start = segment.Start.ToString();
        End = segment.End.ToString();
        Approach = segment.Approach.ToString();
        EstimatedLength = $"{segment.EstimatedLength:F4}";
        Model = segment;
    }

    public int SeamId { get; }

    public string SeamName { get; }

    public string Start { get; }

    public string End { get; }

    public string Approach { get; }

    public string EstimatedLength { get; }

    public PlannedPathSegment Model { get; }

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
