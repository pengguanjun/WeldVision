using WeldVision.Domain.Models;

namespace WeldVision.Application.Abstractions;

public interface IWorkpieceDataService
{
    WorkpieceDataSet DiscoverDefaultDataSet(string workingDirectory);
}
