using Core.Geometry;

namespace Core.Colorimetry.Models;

public readonly record struct RgbConversionResult(
    Rgb Color, 
    bool IsInGamut, 
    Point2D ClampedChromaticity
);