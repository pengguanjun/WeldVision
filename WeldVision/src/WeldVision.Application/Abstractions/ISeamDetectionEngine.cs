using WeldVision.Domain.Models;

namespace WeldVision.Application.Abstractions;

public interface ISeamDetectionEngine
{
    Task<SeamDetectionResult> DetectAsync(WorkpieceDataSet dataSet, CancellationToken cancellationToken);
}
