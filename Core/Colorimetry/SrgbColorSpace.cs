using Core.Colorimetry.Models;
using Core.Geometry;

namespace Core.Colorimetry;

public class SrgbColorSpace : RgbColorSpace
{
    public static SrgbColorSpace Instance { get; } = new();
    
    public override string Name => "sRGB";
    
    public override Point2D RedPrimary => new(0.6400, 0.3300);
    public override Point2D GreenPrimary => new(0.3000, 0.6000);
    public override Point2D BluePrimary => new(0.1500, 0.0600);
    public override Point2D WhitePoint => new(0.3127, 0.3290); // D65

    public override LinearRgb ToLinearRgb(CieXyz xyz)
    {
        double r =  3.2404542 * xyz.X - 1.5371385 * xyz.Y - 0.4985314 * xyz.Z;
        double g = -0.9692660 * xyz.X + 1.8760108 * xyz.Y + 0.0415560 * xyz.Z;
        double b =  0.0556434 * xyz.X - 0.2040259 * xyz.Y + 1.0572252 * xyz.Z;

        return new LinearRgb(r, g, b);
    }

    public override CieXyz ToCieXyz(LinearRgb rgb)
    {
        double x = 0.4124564 * rgb.R + 0.3575761 * rgb.G + 0.1804375 * rgb.B;
        double y = 0.2126729 * rgb.R + 0.7151522 * rgb.G + 0.0721750 * rgb.B;
        double z = 0.0193339 * rgb.R + 0.1191920 * rgb.G + 0.9503041 * rgb.B;

        return new CieXyz(x, y, z);
    }

    public override Rgb EncodeGamma(LinearRgb linear) => new(
        EncodeChannel(linear.R), EncodeChannel(linear.G), EncodeChannel(linear.B)
    );

    // -
    
    private static byte EncodeChannel(double c)
    {
        c = Math.Clamp(c, 0.0, 1.0);
        
        double srgb = c <= 0.0031308
            ? 12.92 * c
            : 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;

        return (byte)Math.Round(srgb * 255.0);
    }
}