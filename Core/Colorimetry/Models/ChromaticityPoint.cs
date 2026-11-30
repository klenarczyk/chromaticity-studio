namespace Core.Colorimetry.Models;

public readonly record struct ChromaticityPoint(double X, double Y, double Luminance)
{
    public CieXyz ToCieXyz()
    {
        if (Y <= 1e-12) return new CieXyz(0, 0, 0);

        double x = X / Y * Luminance;
        double z = (1.0 - X - Y) / Y * Luminance;
        
        return new CieXyz(x, Luminance, z);
    }
}