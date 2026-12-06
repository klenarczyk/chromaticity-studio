using Core.Colorimetry.Models;
using Core.Geometry;

namespace Core.Colorimetry;

public abstract class RgbColorSpace
{
    public abstract string Name { get; }
    
    public abstract Point2D RedPrimary { get; }
    public abstract Point2D GreenPrimary { get; }
    public abstract Point2D BluePrimary { get; }
    public abstract Point2D WhitePoint { get; }
    
    public abstract LinearRgb ToLinearRgb(CieXyz xyz);
    public abstract CieXyz ToCieXyz(LinearRgb rgb);
    public abstract Rgb EncodeGamma(LinearRgb linear);
    
    public RgbConversionResult ConvertMaxBrightness(ChromaticityPoint chroma)
    {
        var unitY = (chroma with { Luminance = 1.0 }).ToCieXyz();
        var linear = ToLinearRgb(unitY);

        bool inGamut = linear.IsInGamut();
        var clamped = linear.ClampAndNormalize();
        var approxChroma = inGamut
            ? chroma
            : ToCieXyz(clamped).ToChromaticity();

        return new RgbConversionResult(
            EncodeGamma(clamped), inGamut,
            approxChroma
        );
    }
}