namespace WeldVision.Domain.Models;

public sealed record PathPlanningResult(
    string PlannerName,
    string Summary,
    IReadOnlyList<PlannedPathSegment> Segments);
