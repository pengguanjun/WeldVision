namespace WeldVision.Domain.Models;

public sealed record VideoGenerationResult(
    string InputDirectory,
    string OutputDirectory,
    string PreviewImagePath,
    string ComparisonImagePath,
    string JsonPath,
    string VideoPath,
    int SeamCount,
    int FramesPerSeam,
    int FramesPerSecond);
