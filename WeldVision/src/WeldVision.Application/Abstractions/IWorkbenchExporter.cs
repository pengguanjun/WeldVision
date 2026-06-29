using WeldVision.Domain.Models;

namespace WeldVision.Application.Abstractions;

public interface IWorkbenchExporter
{
    Task<string> ExportAsync(ExportedWorkbenchRecord record, string workingDirectory, CancellationToken cancellationToken);
}
