using WeldVision.Application.Abstractions;
using WeldVision.Domain.Models;

namespace WeldVision.Infrastructure.Services;

public sealed class WorkpieceDataService : IWorkpieceDataService
{
    public WorkpieceDataSet DiscoverDefaultDataSet(string workingDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);

        var directory = new DirectoryInfo(workingDirectory);
        if (!directory.Exists)
        {
            throw new DirectoryNotFoundException($"Working directory does not exist: {workingDirectory}");
        }

        static FileInfo? FindFirst(DirectoryInfo candidateDirectory, string pattern)
        {
            return candidateDirectory
                .GetFiles(pattern, SearchOption.TopDirectoryOnly)
                .OrderBy(static f => f.Name, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }

        var candidateDirectories = directory
            .EnumerateDirectories("*", SearchOption.AllDirectories)
            .Prepend(directory)
            .OrderBy(static candidate => candidate.FullName.Count(static ch => ch == Path.DirectorySeparatorChar || ch == Path.AltDirectorySeparatorChar))
            .ThenBy(static candidate => candidate.FullName, StringComparer.OrdinalIgnoreCase);

        foreach (var candidateDirectory in candidateDirectories)
        {
            var pointCloud = FindFirst(candidateDirectory, "*.ply");
            var gunModel = FindFirst(candidateDirectory, "*.obj");
            var referenceImage = FindFirst(candidateDirectory, "*.png");
            if (pointCloud is null || gunModel is null || referenceImage is null)
            {
                continue;
            }

            return new WorkpieceDataSet(
                candidateDirectory.FullName,
                pointCloud.FullName,
                gunModel.FullName,
                referenceImage.FullName);
        }

        throw new FileNotFoundException(
            $"No dataset directory containing *.ply, *.obj and *.png was found under {workingDirectory}.");
    }
}
