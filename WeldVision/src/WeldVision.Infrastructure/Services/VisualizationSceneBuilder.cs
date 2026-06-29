using System.Text;
using WeldVision.Application.Abstractions;
using WeldVision.Domain.Geometry;
using WeldVision.Domain.Models;

namespace WeldVision.Infrastructure.Services;

public sealed class VisualizationSceneBuilder : IVisualizationSceneBuilder
{
    public VisualizationScene BuildScene(WorkpieceDataSet dataSet, SeamDetectionResult detectionResult, PathPlanningResult? plannedPath)
    {
        var pointCloud = LoadPointCloud(dataSet.PointCloudPath);
        var gunModel = LoadAndPlaceGunMesh(dataSet.GunModelPath, detectionResult.SeamsWorld);

        return new VisualizationScene(
            pointCloud,
            gunModel,
            detectionResult.SeamsWorld,
            plannedPath);
    }

    private static IReadOnlyList<PointCloudPoint> LoadPointCloud(string path)
    {
        using var stream = File.OpenRead(path);
        using var reader = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);

        var headerLines = new List<string>();
        while (true)
        {
            var line = ReadAsciiLine(reader);
            headerLines.Add(line);
            if (line == "end_header")
            {
                break;
            }
        }

        var vertexCount = headerLines
            .Select(static line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(static parts => parts.Length == 3 && parts[0] == "element" && parts[1] == "vertex")
            .Select(static parts => int.Parse(parts[2]))
            .First();

        var points = new List<PointCloudPoint>(Math.Min(vertexCount, 20000));
        var sampleStep = Math.Max(1, vertexCount / 12000);

        for (var index = 0; index < vertexCount; index++)
        {
            var x = reader.ReadSingle();
            var y = reader.ReadSingle();
            var z = reader.ReadSingle();
            _ = reader.ReadSingle();
            _ = reader.ReadSingle();
            _ = reader.ReadSingle();
            var red = reader.ReadByte();
            var green = reader.ReadByte();
            var blue = reader.ReadByte();
            _ = reader.ReadDouble();

            if (index % sampleStep == 0)
            {
                points.Add(new PointCloudPoint(new Vector3D(x, y, z), red, green, blue));
            }
        }

        return points;
    }

    private static MeshGeometryData LoadAndPlaceGunMesh(string path, IReadOnlyList<SeamSegment> seams)
    {
        var vertices = new List<Vector3D>();
        var triangles = new List<MeshTriangle>();

        foreach (var line in File.ReadLines(path))
        {
            if (line.StartsWith("v ", StringComparison.Ordinal))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 4 &&
                    double.TryParse(parts[1], out var x) &&
                    double.TryParse(parts[2], out var y) &&
                    double.TryParse(parts[3], out var z))
                {
                    vertices.Add(new Vector3D(x, y, z));
                }
            }

            if (line.StartsWith("f ", StringComparison.Ordinal))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 4)
                {
                    continue;
                }

                var indices = parts
                    .Skip(1)
                    .Select(static token => token.Split('/')[0])
                    .Select(static token => int.TryParse(token, out var value) ? value - 1 : -1)
                    .Where(static value => value >= 0)
                    .ToArray();

                for (var i = 1; i < indices.Length - 1; i++)
                {
                    triangles.Add(new MeshTriangle(indices[0], indices[i], indices[i + 1]));
                }
            }
        }

        var placedVertices = PlaceGunVertices(vertices, seams);
        return new MeshGeometryData(Path.GetFileNameWithoutExtension(path), placedVertices, triangles);
    }

    private static IReadOnlyList<Vector3D> PlaceGunVertices(IReadOnlyList<Vector3D> vertices, IReadOnlyList<SeamSegment> seams)
    {
        if (vertices.Count == 0)
        {
            return vertices;
        }

        var selectedSeam = seams.FirstOrDefault();
        if (selectedSeam is null)
        {
            return vertices;
        }

        var zValues = vertices.Select(static vertex => vertex.Z).OrderBy(static value => value).ToArray();
        var tipThresholdIndex = Math.Clamp((int)(zValues.Length * 0.04), 0, zValues.Length - 1);
        var tipThreshold = zValues[tipThresholdIndex];
        var tipVertices = vertices.Where(vertex => vertex.Z <= tipThreshold).ToArray();
        var tipCenter = tipVertices.Length == 0
            ? ComputeCenter(vertices)
            : ComputeCenter(tipVertices);

        var centered = vertices
            .Select(vertex => new Vector3D(
                vertex.X - tipCenter.X,
                vertex.Y - tipCenter.Y,
                vertex.Z - tipCenter.Z))
            .ToArray();

        var start = selectedSeam.Start;
        var end = selectedSeam.End;
        var anchor = new Vector3D(
            (start.X + end.X) * 0.5,
            (start.Y + end.Y) * 0.5,
            (start.Z + end.Z) * 0.5);

        var tangent = Normalize(new Vector3D(end.X - start.X, end.Y - start.Y, end.Z - start.Z));
        var zAxis = Normalize(selectedSeam.Approach);
        var xAxis = Normalize(Cross(tangent, zAxis));
        if (Length(xAxis) < 1e-6)
        {
            xAxis = new Vector3D(1, 0, 0);
        }

        var yAxis = Normalize(Cross(zAxis, xAxis));
        const double scale = 0.43;
        var toolTip = Add(anchor, Scale(zAxis, 0.0045));

        return centered
            .Select(vertex => Add(
                toolTip,
                new Vector3D(
                    ((vertex.X * scale) * xAxis.X) + ((vertex.Y * scale) * yAxis.X) + ((vertex.Z * scale) * zAxis.X),
                    ((vertex.X * scale) * xAxis.Y) + ((vertex.Y * scale) * yAxis.Y) + ((vertex.Z * scale) * zAxis.Y),
                    ((vertex.X * scale) * xAxis.Z) + ((vertex.Y * scale) * yAxis.Z) + ((vertex.Z * scale) * zAxis.Z))))
            .ToArray();
    }

    private static Vector3D ComputeCenter(IReadOnlyList<Vector3D> points)
    {
        var sumX = 0.0;
        var sumY = 0.0;
        var sumZ = 0.0;
        foreach (var point in points)
        {
            sumX += point.X;
            sumY += point.Y;
            sumZ += point.Z;
        }

        var count = Math.Max(points.Count, 1);
        return new Vector3D(sumX / count, sumY / count, sumZ / count);
    }

    private static string ReadAsciiLine(BinaryReader reader)
    {
        var buffer = new List<byte>();
        while (reader.BaseStream.Position < reader.BaseStream.Length)
        {
            var value = reader.ReadByte();
            if (value == '\n')
            {
                break;
            }

            if (value != '\r')
            {
                buffer.Add(value);
            }
        }

        return Encoding.ASCII.GetString(buffer.ToArray());
    }

    private static Vector3D Add(Vector3D left, Vector3D right)
        => new(left.X + right.X, left.Y + right.Y, left.Z + right.Z);

    private static Vector3D Scale(Vector3D value, double scale)
        => new(value.X * scale, value.Y * scale, value.Z * scale);

    private static Vector3D Cross(Vector3D left, Vector3D right)
        => new(
            (left.Y * right.Z) - (left.Z * right.Y),
            (left.Z * right.X) - (left.X * right.Z),
            (left.X * right.Y) - (left.Y * right.X));

    private static double Length(Vector3D value)
        => Math.Sqrt((value.X * value.X) + (value.Y * value.Y) + (value.Z * value.Z));

    private static Vector3D Normalize(Vector3D value)
    {
        var length = Length(value);
        return length < 1e-8
            ? new Vector3D(0, 0, 0)
            : new Vector3D(value.X / length, value.Y / length, value.Z / length);
    }
}
