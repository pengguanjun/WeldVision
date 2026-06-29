using System.Text.Json;
using WeldVision.Application.Abstractions;
using WeldVision.Domain.Models;

namespace WeldVision.Infrastructure.Services;

public sealed class JsonWorkbenchHistoryStore(string rootDirectory) : IWorkbenchHistoryStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly string _historyPath = Path.Combine(rootDirectory, "history", "workbench-history.json");

    public async Task<IReadOnlyList<WorkbenchSessionRecord>> ListAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!File.Exists(_historyPath))
        {
            return [];
        }

        await using var stream = File.OpenRead(_historyPath);
        var records = await JsonSerializer.DeserializeAsync<List<WorkbenchSessionRecord>>(stream, JsonOptions, cancellationToken);
        return records?
            .OrderByDescending(static record => record.CreatedAt)
            .ToArray() ?? [];
    }

    public async Task AppendAsync(WorkbenchSessionRecord record, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var directory = Path.GetDirectoryName(_historyPath) ?? throw new InvalidOperationException("History path directory is unavailable.");
        Directory.CreateDirectory(directory);

        var records = (await ListAsync(cancellationToken)).ToList();
        records.RemoveAll(existing => existing.Id == record.Id);
        records.Insert(0, record);

        await using var stream = File.Create(_historyPath);
        await JsonSerializer.SerializeAsync(stream, records, JsonOptions, cancellationToken);
    }
}
