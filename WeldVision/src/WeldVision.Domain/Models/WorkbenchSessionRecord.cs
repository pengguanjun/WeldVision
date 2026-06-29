namespace WeldVision.Domain.Models;

public sealed record WorkbenchSessionRecord(
    Guid Id,
    DateTimeOffset CreatedAt,
    string WorkingDirectory,
    string Status,
    string DetectionSummary,
    string ExportPath);
