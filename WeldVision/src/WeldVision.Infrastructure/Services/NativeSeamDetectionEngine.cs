using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using WeldVision.Application.Abstractions;
using WeldVision.Domain.Geometry;
using WeldVision.Domain.Models;
using WeldVision.Infrastructure.Native;

namespace WeldVision.Infrastructure.Services;

public sealed class NativeSeamDetectionEngine : ISeamDetectionEngine
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public Task<SeamDetectionResult> DetectAsync(WorkpieceDataSet dataSet, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        NativeLibraryResolver.EnsureInitialized();

        var payload = NativeMethods.RunSeamDetection(dataSet.PointCloudPath, dataSet.GunModelPath, dataSet.ReferenceImagePath);
        if (payload == IntPtr.Zero)
        {
            throw new InvalidOperationException("Native seam detection returned a null payload.");
        }

        try
        {
            var json = PtrToUtf8(payload);
            var dto = JsonSerializer.Deserialize<NativeSeamDetectionResultDto>(json, JsonOptions)
                      ?? throw new InvalidOperationException("Failed to deserialize native detection result.");

            if (!string.IsNullOrWhiteSpace(dto.Error))
            {
                throw new InvalidOperationException(dto.Error);
            }

            return Task.FromResult(Map(dto));
        }
        finally
        {
            NativeMethods.FreeString(payload);
        }
    }

    private static string PtrToUtf8(IntPtr payload)
    {
        var length = 0;
        while (Marshal.ReadByte(payload, length) != 0)
        {
            length++;
        }

        var buffer = new byte[length];
        Marshal.Copy(payload, buffer, 0, length);
        return Encoding.UTF8.GetString(buffer);
    }

    private static SeamDetectionResult Map(NativeSeamDetectionResultDto dto)
    {
        static Vector3D ToVector(double[] values) => new(values.ElementAtOrDefault(0), values.ElementAtOrDefault(1), values.ElementAtOrDefault(2));
        static Bounds2D ToBounds(double[] values) => new(values.ElementAtOrDefault(0), values.ElementAtOrDefault(1));

        static SeamSegment ToSeam(NativeSeamDto seam)
        {
            var start = seam.Points.ElementAtOrDefault(0) ?? [];
            var end = seam.Points.ElementAtOrDefault(1) ?? [];
            return new SeamSegment(seam.Id, seam.Name, ToVector(start), ToVector(end), ToVector(seam.Approach));
        }

        return new SeamDetectionResult(
            dto.PointCloudPath,
            dto.GunModelPath,
            dto.ReferenceImagePath,
            dto.PointCount,
            dto.GunVertexCount,
            ToVector(dto.CenterWorld),
            dto.BasisWorldColumns.Select(static row => (IReadOnlyList<double>)row).ToArray(),
            new DetectionMeta(
                dto.DetectionMeta.BackPlaneZ,
                dto.DetectionMeta.FrontPlaneZ,
                ToBounds(dto.DetectionMeta.InnerBoundsMin),
                ToBounds(dto.DetectionMeta.InnerBoundsMax),
                ToBounds(dto.DetectionMeta.OuterBoundsMin),
                ToBounds(dto.DetectionMeta.OuterBoundsMax)),
            dto.SeamsLocal.Select(ToSeam).ToArray(),
            dto.SeamsWorld.Select(ToSeam).ToArray());
    }
}
