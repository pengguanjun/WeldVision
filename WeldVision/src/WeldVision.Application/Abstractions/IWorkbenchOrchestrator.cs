using WeldVision.Application.Models;
using WeldVision.Domain.Models;

namespace WeldVision.Application.Abstractions;

public interface IWorkbenchOrchestrator
{
    Task<WorkbenchSnapshot> AnalyzeAsync(string workingDirectory, CancellationToken cancellationToken);

    Task<IReadOnlyList<WorkbenchSessionRecord>> GetHistoryAsync(CancellationToken cancellationToken);

    Task<string> ExportLatestAsync(CancellationToken cancellationToken);

    Task<VideoGenerationResult> GenerateVideoAsync(CancellationToken cancellationToken);
}
