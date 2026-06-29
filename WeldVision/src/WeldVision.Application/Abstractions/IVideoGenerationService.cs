using WeldVision.Domain.Models;

namespace WeldVision.Application.Abstractions;

public interface IVideoGenerationService
{
    Task<VideoGenerationResult> GenerateAsync(WorkpieceDataSet dataSet, string workingDirectory, CancellationToken cancellationToken);
}
