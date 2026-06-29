namespace WeldVision.Domain.Geometry;

public readonly record struct Vector3D(double X, double Y, double Z)
{
    public override string ToString() => $"{X:F4}, {Y:F4}, {Z:F4}";
}
