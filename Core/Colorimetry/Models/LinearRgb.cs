namespace Core.Colorimetry.Models;

public readonly record struct LinearRgb(double R, double G, double B)
{
    public bool IsInGamut(double epsilon = -1e-6) => 
        R >= epsilon && G >= epsilon && B >= epsilon;

    public LinearRgb ClampAndNormalize()
    {
        double r = Math.Max(0.0, R);
        double g = Math.Max(0.0, G);
        double b = Math.Max(0.0, B);

        double max = Math.Max(r, Math.Max(g, b));
        return max > 1e-12
            ? new LinearRgb(r / max, g / max, b / max)
            : new LinearRgb(0, 0, 0);
    }
}