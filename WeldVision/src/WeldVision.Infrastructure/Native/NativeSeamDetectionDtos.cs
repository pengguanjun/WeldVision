using System.Text.Json.Serialization;

namespace WeldVision.Infrastructure.Native;

internal sealed class NativeSeamDetectionResultDto
{
    [JsonPropertyName("error")]
    public string? Error { get; init; }

    [JsonPropertyName("pointCloudPath")]
    public string PointCloudPath { get; init; } = string.Empty;

    [JsonPropertyName("gunModelPath")]
    public string GunModelPath { get; init; } = string.Empty;

    [JsonPropertyName("referenceImagePath")]
    public string ReferenceImagePath { get; init; } = string.Empty;

    [JsonPropertyName("pointCount")]
    public long PointCount { get; init; }

    [JsonPropertyName("gunVertexCount")]
    public long GunVertexCount { get; init; }

    [JsonPropertyName("centerWorld")]
    public double[] CenterWorld { get; init; } = [];

    [JsonPropertyName("basisWorldColumns")]
    public double[][] BasisWorldColumns { get; init; } = [];

    [JsonPropertyName("detectionMeta")]
    public NativeDetectionMetaDto DetectionMeta { get; init; } = new();

    [JsonPropertyName("seamsLocal")]
    public NativeSeamDto[] SeamsLocal { get; init; } = [];

    [JsonPropertyName("seamsWorld")]
    public NativeSeamDto[] SeamsWorld { get; init; } = [];
}

internal sealed class NativeDetectionMetaDto
{
    [JsonPropertyName("backPlaneZ")]
    public double BackPlaneZ { get; init; }

    [JsonPropertyName("frontPlaneZ")]
    public double FrontPlaneZ { get; init; }

    [JsonPropertyName("innerBoundsMin")]
    public double[] InnerBoundsMin { get; init; } = [];

    [JsonPropertyName("innerBoundsMax")]
    public double[] InnerBoundsMax { get; init; } = [];

    [JsonPropertyName("outerBoundsMin")]
    public double[] OuterBoundsMin { get; init; } = [];

    [JsonPropertyName("outerBoundsMax")]
    public double[] OuterBoundsMax { get; init; } = [];
}

internal sealed class NativeSeamDto
{
    [JsonPropertyName("id")]
    public int Id { get; init; }

    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("points")]
    public double[][] Points { get; init; } = [];

    [JsonPropertyName("approach")]
    public double[] Approach { get; init; } = [];
}
