namespace WeldVision.Domain.Geometry;

public readonly record struct Vector2D(double X, double Y)
{
    public override string ToString() => $"{X:F4}, {Y:F4}";
}
