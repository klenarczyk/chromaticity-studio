namespace Core.Colorimetry.Models;

public readonly record struct RgbConversionResult(
    Rgb Color, bool IsInGamut, 
    ChromaticityPoint ApproximatedChromaticity
);