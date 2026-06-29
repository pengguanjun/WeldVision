using WeldVision.Domain.Models;

namespace WeldVision.Application.Abstractions;

public interface IWorkbenchHistoryStore
{
    Task<IReadOnlyList<WorkbenchSessionRecord>> ListAsync(CancellationToken cancellationToken);

    Task AppendAsync(WorkbenchSessionRecord record, CancellationToken cancellationToken);
}
