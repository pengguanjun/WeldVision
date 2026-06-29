using System.Text.Json;
using WeldVision.Application.Abstractions;
using WeldVision.Domain.Models;

namespace WeldVision.Infrastructure.Services;

public sealed class JsonWorkbenchExporter : IWorkbenchExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public async Task<string> ExportAsync(ExportedWorkbenchRecord record, string workingDirectory, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var exportDirectory = Path.Combine(workingDirectory, "exports");
        Directory.CreateDirectory(exportDirectory);

        var exportPath = Path.Combine(exportDirectory, $"workbench-{record.ExportedAt:yyyyMMdd-HHmmss}-{record.SessionId:N}.json");
        await using var stream = File.Create(exportPath);
        await JsonSerializer.SerializeAsync(stream, record, JsonOptions, cancellationToken);
        return exportPath;
    }
}
