namespace WeldVision.Domain.Geometry;

public readonly record struct Bounds2D(double X, double Y)
{
    public override string ToString() => $"{X:F4}, {Y:F4}";
}
