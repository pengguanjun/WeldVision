using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using WeldVision.Application.Abstractions;
using WeldVision.Domain.Models;

namespace WeldVision.Infrastructure.Services;

public sealed class PythonVideoGenerationService : IVideoGenerationService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<VideoGenerationResult> GenerateAsync(WorkpieceDataSet dataSet, string workingDirectory, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dataSet);
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);

        var pipelinePath = ResolvePipelinePath();
        var outputDirectory = Path.Combine(workingDirectory, "exports", "video");
        var manifestPath = Path.Combine(outputDirectory, "video-manifest.json");
        Directory.CreateDirectory(outputDirectory);

        var launcher = await ResolvePythonLauncherAsync(cancellationToken)
            ?? throw new InvalidOperationException("Python runtime not found. Install Python or ensure `py`/`python` is available in PATH.");

        var arguments = BuildArguments(launcher.ArgumentsPrefix, pipelinePath, dataSet.DataDirectory, outputDirectory, manifestPath);
        var startInfo = new ProcessStartInfo
        {
            FileName = launcher.FileName,
            Arguments = arguments,
            WorkingDirectory = dataSet.DataDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var process = new Process { StartInfo = startInfo };
        var stdOut = new StringBuilder();
        var stdErr = new StringBuilder();

        process.OutputDataReceived += (_, eventArgs) =>
        {
            if (eventArgs.Data is not null)
            {
                stdOut.AppendLine(eventArgs.Data);
            }
        };
        process.ErrorDataReceived += (_, eventArgs) =>
        {
            if (eventArgs.Data is not null)
            {
                stdErr.AppendLine(eventArgs.Data);
            }
        };

        if (!process.Start())
        {
            throw new InvalidOperationException("Failed to start video generation process.");
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            var error = stdErr.Length > 0 ? stdErr.ToString().Trim() : stdOut.ToString().Trim();
            throw new InvalidOperationException($"Video generation failed with exit code {process.ExitCode}: {error}");
        }

        if (!File.Exists(manifestPath))
        {
            throw new FileNotFoundException("Video generation completed but manifest file was not produced.", manifestPath);
        }

        await using var stream = File.OpenRead(manifestPath);
        var manifest = await JsonSerializer.DeserializeAsync<VideoManifest>(stream, JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("Video generation manifest is empty or invalid.");

        return new VideoGenerationResult(
            manifest.InputDir,
            manifest.OutputDir,
            manifest.PreviewImagePath,
            manifest.ComparisonImagePath,
            manifest.JsonPath,
            manifest.VideoPath,
            manifest.SeamCount,
            manifest.FramesPerSeam,
            manifest.Fps);
    }

    private static string ResolvePipelinePath()
    {
        var appBaseDirectory = AppContext.BaseDirectory;
        var localPath = Directory
            .EnumerateFiles(appBaseDirectory, "weld_pipeline.py", SearchOption.AllDirectories)
            .OrderBy(static candidate => candidate, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        if (localPath is not null)
        {
            return localPath;
        }

        var solutionRoot = Path.GetFullPath(Path.Combine(appBaseDirectory, "..", "..", "..", ".."));
        var path = Directory
            .EnumerateFiles(solutionRoot, "weld_pipeline.py", SearchOption.AllDirectories)
            .OrderBy(static candidate => candidate, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        if (path is null)
        {
            throw new FileNotFoundException("Video generation pipeline script was not found under the solution root.", solutionRoot);
        }

        return path;
    }

    private static async Task<PythonLauncher?> ResolvePythonLauncherAsync(CancellationToken cancellationToken)
    {
        var bundledCandidates = new[]
        {
            Path.Combine(AppContext.BaseDirectory, "python", "python.exe"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "python", "python.exe"))
        };

        foreach (var bundledPython in bundledCandidates)
        {
            if (!File.Exists(bundledPython))
            {
                continue;
            }

            var bundled = await ProbePythonAsync(bundledPython, string.Empty, cancellationToken);
            if (bundled is not null)
            {
                return bundled;
            }
        }

        foreach (var candidate in new[] { ("py", "-3"), ("python", string.Empty) })
        {
            var launcher = await ProbePythonAsync(candidate.Item1, candidate.Item2, cancellationToken);
            if (launcher is not null)
            {
                return launcher;
            }
        }

        return null;
    }

    private static async Task<PythonLauncher?> ProbePythonAsync(string fileName, string argumentsPrefix, CancellationToken cancellationToken)
    {
        var versionInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = $"{argumentsPrefix} --version".Trim(),
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        try
        {
            using var process = Process.Start(versionInfo);
            if (process is null)
            {
                return null;
            }

            await process.WaitForExitAsync(cancellationToken);
            return process.ExitCode == 0 ? new PythonLauncher(fileName, argumentsPrefix) : null;
        }
        catch
        {
            return null;
        }
    }

    private static string BuildArguments(string prefix, string scriptPath, string inputDirectory, string outputDirectory, string manifestPath)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(prefix))
        {
            parts.Add(prefix);
        }

        parts.Add(Quote(scriptPath));
        parts.Add("--input-dir");
        parts.Add(Quote(inputDirectory));
        parts.Add("--output-dir");
        parts.Add(Quote(outputDirectory));
        parts.Add("--manifest-path");
        parts.Add(Quote(manifestPath));
        return string.Join(" ", parts);
    }

    private static string Quote(string value) => $"\"{value}\"";

    private sealed record PythonLauncher(string FileName, string ArgumentsPrefix);

    private sealed record VideoManifest(
        [property: JsonPropertyName("input_dir")] string InputDir,
        [property: JsonPropertyName("output_dir")] string OutputDir,
        [property: JsonPropertyName("preview_image_path")] string PreviewImagePath,
        [property: JsonPropertyName("comparison_image_path")] string ComparisonImagePath,
        [property: JsonPropertyName("json_path")] string JsonPath,
        [property: JsonPropertyName("video_path")] string VideoPath,
        [property: JsonPropertyName("seam_count")] int SeamCount,
        [property: JsonPropertyName("frames_per_seam")] int FramesPerSeam,
        [property: JsonPropertyName("fps")] int Fps);
}
