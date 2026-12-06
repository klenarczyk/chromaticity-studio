using System.Globalization;
using System.Reflection;
using Core.Colorimetry.Models;
using Core.Geometry;

namespace Core.Colorimetry;

public class CieObserver(double[] wavelengths, double[] xBar, double[] yBar, double[] zBar)
{
    public double[] Wavelengths { get; } = wavelengths;
    public double[] XBar { get; } = xBar;
    public double[] YBar { get; } = yBar;
    public double[] ZBar { get; } = zBar;

    public static CieObserver LoadEmbedded()
    {
        var asm = Assembly.GetExecutingAssembly();
        string resourceName = asm.GetManifestResourceNames()
            .First(n => n.EndsWith("cie1931.csv", StringComparison.OrdinalIgnoreCase));
        
        using var stream = asm.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Could not find embedded resource {resourceName}");
        
        using var reader = new StreamReader(stream);

        var lambdas = new List<double>();
        var xs = new List<double>();
        var ys = new List<double>();
        var zs = new List<double>();

        char[] separators = [',', ';', '\t', ' '];
        
        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line) || char.IsLetter(line.TrimStart()[0])) continue;
            
            string[] parts = line.Split(separators, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4) continue;
            
            lambdas.Add(double.Parse(parts[0], CultureInfo.InvariantCulture));
            xs.Add(double.Parse(parts[1], CultureInfo.InvariantCulture));
            ys.Add(double.Parse(parts[2], CultureInfo.InvariantCulture));
            zs.Add(double.Parse(parts[3], CultureInfo.InvariantCulture));
        }
        
        return new CieObserver([.. lambdas], [.. xs], [.. ys], [.. zs] );
    }
    
    public List<(double Wavelength, Point2D Chromaticity)> GetSpectralLocus()
    {
        var locus = new List<(double, Point2D)>(Wavelengths.Length);
        
        for (var i = 0; i < Wavelengths.Length; i++)
        {
            double sum = XBar[i] + YBar[i] + ZBar[i];
            if (sum <= 1e-12) continue;
            
            locus.Add((Wavelengths[i], new Point2D(XBar[i] / sum, YBar[i] / sum)));
        }

        return locus;
    }
    
    public CieXyz ComputeXyz(IReadOnlyList<double> intensities)
    {
        double x = 0, y = 0, z = 0, yNorm = 0;
        int count = Math.Min(Wavelengths.Length, intensities.Count);

        for (var i = 0; i < count; i++)
        {
            double dLambda = i < count - 1 ? Wavelengths[i + 1] - Wavelengths[i] : 1.0;
            double intensity = Math.Max(0.0, intensities[i]);

            x += intensity * XBar[i] * dLambda;
            y += intensity * YBar[i] * dLambda;
            z += intensity * ZBar[i] * dLambda;
            yNorm += YBar[i] * dLambda;
        }

        if (yNorm > 1e-12)
        {
            x /= yNorm;
            y /= yNorm;
            z /= yNorm;
        }

        return new CieXyz(x, y, z);
    }
}