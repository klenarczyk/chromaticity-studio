namespace Core.Colorimetry.Models;

public readonly record struct CieXyz(double X, double Y, double Z)
{
    public ChromaticityPoint ToChromaticity()
    {
        double sum = X + Y + Z;

        return sum <= 1e-12 
            ? new ChromaticityPoint(0.31272, 0.32903, 0.0) // D65 white fallback
            : new ChromaticityPoint(X / sum, Y / sum, Y);
    }
}