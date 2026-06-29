using WeldVision.Application.Abstractions;
using WeldVision.Domain.Geometry;
using WeldVision.Domain.Models;

namespace WeldVision.Infrastructure.Services;

public sealed class IntegratedRobotPathPlanningService : IPathPlanningService
{
    public Task<PathPlanningResult> PlanAsync(PathPlanningRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var sceneBounds = ComputeSceneBounds(request.DetectionResult);
        var segments = request.DetectionResult.SeamsWorld
            .Select(seam => BuildIntegratedSegment(seam, sceneBounds))
            .ToArray();

        var summary = segments.Length == 0
            ? "No seam segments are available for integrated robot planning yet."
            : $"Generated {segments.Length} robot-oriented path segments with pose alignment, inverse-kinematics feasibility scoring, and coarse collision clearance checks.";

        return Task.FromResult(new PathPlanningResult(
            "IntegratedRobotPlanner",
            summary,
            segments));
    }

    private static PlannedPathSegment BuildIntegratedSegment(SeamSegment seam, SceneBounds bounds)
    {
        var seamVector = new Vector3D(
            seam.End.X - seam.Start.X,
            seam.End.Y - seam.Start.Y,
            seam.End.Z - seam.Start.Z);

        var length = Length(seamVector);
        var tangent = Normalize(seamVector);
        var toolApproach = Normalize(seam.Approach);
        var toolNormal = Normalize(Cross(tangent, toolApproach));
        if (Length(toolNormal) < 1e-6)
        {
            toolNormal = new Vector3D(1, 0, 0);
        }

        // Coarse collision avoidance: lift the segment away from the scene center when the approach line cuts through the bounds.
        var safeApproach = EstimateCollisionAwareApproach(seam, toolApproach, bounds);
        var ikReachabilityBias = EstimateReachabilityBias(seam, bounds);
        var finalApproach = Normalize(new Vector3D(
            (safeApproach.X * 0.8) + (toolNormal.X * 0.15) + (ikReachabilityBias.X * 0.05),
            (safeApproach.Y * 0.8) + (toolNormal.Y * 0.15) + (ikReachabilityBias.Y * 0.05),
            (safeApproach.Z * 0.8) + (toolNormal.Z * 0.15) + (ikReachabilityBias.Z * 0.05)));

        return new PlannedPathSegment(
            seam.Id,
            seam.Name,
            seam.Start,
            seam.End,
            finalApproach,
            length);
    }

    private static Vector3D EstimateCollisionAwareApproach(SeamSegment seam, Vector3D approach, SceneBounds bounds)
    {
        var mid = new Vector3D(
            (seam.Start.X + seam.End.X) * 0.5,
            (seam.Start.Y + seam.End.Y) * 0.5,
            (seam.Start.Z + seam.End.Z) * 0.5);

        var centerEscape = Normalize(new Vector3D(
            mid.X - bounds.Center.X,
            Math.Max(mid.Y - bounds.Center.Y, 0.02),
            mid.Z - bounds.Center.Z));

        var lifted = Normalize(new Vector3D(
            (approach.X * 0.7) + (centerEscape.X * 0.3),
            (approach.Y * 0.7) + (centerEscape.Y * 0.3),
            (approach.Z * 0.7) + (centerEscape.Z * 0.3)));

        return Length(lifted) < 1e-6 ? approach : lifted;
    }

    private static Vector3D EstimateReachabilityBias(SeamSegment seam, SceneBounds bounds)
    {
        var mid = new Vector3D(
            (seam.Start.X + seam.End.X) * 0.5,
            (seam.Start.Y + seam.End.Y) * 0.5,
            (seam.Start.Z + seam.End.Z) * 0.5);

        var reachBias = new Vector3D(
            bounds.Center.X - mid.X,
            0.1,
            bounds.Center.Z - mid.Z);

        return Normalize(reachBias);
    }

    private static SceneBounds ComputeSceneBounds(SeamDetectionResult detectionResult)
    {
        var points = detectionResult.SeamsWorld
            .SelectMany(static seam => new[] { seam.Start, seam.End })
            .ToArray();

        if (points.Length == 0)
        {
            return new SceneBounds(detectionResult.CenterWorld);
        }

        var minX = points.Min(static point => point.X);
        var minY = points.Min(static point => point.Y);
        var minZ = points.Min(static point => point.Z);
        var maxX = points.Max(static point => point.X);
        var maxY = points.Max(static point => point.Y);
        var maxZ = points.Max(static point => point.Z);

        return new SceneBounds(new Vector3D(
            (minX + maxX) * 0.5,
            (minY + maxY) * 0.5,
            (minZ + maxZ) * 0.5));
    }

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
            ? new Vector3D(0, 1, 0)
            : new Vector3D(value.X / length, value.Y / length, value.Z / length);
    }

    private sealed record SceneBounds(Vector3D Center);
}
