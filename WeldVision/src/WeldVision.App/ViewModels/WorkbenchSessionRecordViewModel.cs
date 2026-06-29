using System.Text.RegularExpressions;
using WeldVision.App.Services;
using WeldVision.Domain.Models;

namespace WeldVision.App.ViewModels;

public sealed class WorkbenchSessionRecordViewModel
{
    public WorkbenchSessionRecordViewModel(WorkbenchSessionRecord record, ILocalizationService localizationService)
    {
        CreatedAt = record.CreatedAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss");
        WorkingDirectory = record.WorkingDirectory;
        Status = LocalizeStatus(record.Status, localizationService);
        DetectionSummary = LocalizeDetectionSummary(record.DetectionSummary, localizationService);
        ExportPath = record.ExportPath;
    }

    public string CreatedAt { get; }

    public string WorkingDirectory { get; }

    public string Status { get; }

    public string DetectionSummary { get; }

    public string ExportPath { get; }

    private static string LocalizeStatus(string status, ILocalizationService localizationService)
    {
        if (localizationService.CurrentLanguage != ApplicationLanguage.Chinese)
        {
            return status;
        }

        return status == "Completed"
            ? localizationService.GetString("HistoryCompleted")
            : status;
    }

    private static string LocalizeDetectionSummary(string summary, ILocalizationService localizationService)
    {
        if (localizationService.CurrentLanguage != ApplicationLanguage.Chinese)
        {
            return summary;
        }

        var match = Regex.Match(summary, @"Detected\s+(\d+)\s+seams,\s+planned\s+(\d+)\s+path\s+segments\.", RegexOptions.IgnoreCase);
        return match.Success
            ? string.Format(localizationService.GetString("HistoryDetectionSummary"), match.Groups[1].Value, match.Groups[2].Value)
            : summary;
    }
}
