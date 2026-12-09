using System.Globalization;
using System.Text;
using Core.Geometry;

namespace Core.Services;

public static class SpectrumFileService
{
    public static string SerializeCsv(IReadOnlyList<double> wavelengths, IReadOnlyList<double> intensities)
    {
        var sb = new StringBuilder();
        sb.AppendLine("wavelength_nm,intensity");

        var count = Math.Min(wavelengths.Count, intensities.Count);
        for (var i = 0; i < count; i++)
        {
            sb.AppendLine(string.Format(
                CultureInfo.InvariantCulture,
                "{0:0.##},{1:0.######}",
                wavelengths[i], intensities[i]
            ));
        }
        
        return sb.ToString();
    }
    
    public static List<Point2D> ParseSpectrum(string content)
    {
        var points = new List<Point2D>();
        char[] separators = [',', ';', '\t', ' '];

        foreach (var rawLine in content.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#')) continue;

            var parts = line.Split(separators, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;
            
            if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var wl) ||
                !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var intensity))
            {
                continue;
            }

            points.Add(new Point2D(wl, Math.Max(0.0, intensity)));
        }

        points.Sort((a, b) => a.X.CompareTo(b.X));

        // Normalize to [0, 1]
        var maxIntensity = points.Count > 0 ? points.Max(p => p.Y) : 0.0;
        if (maxIntensity <= 1.0) return points;
        
        for (var i = 0; i < points.Count; i++)
            points[i] = new Point2D(points[i].X, points[i].Y / maxIntensity);

        return points;
    }

    public static List<Point2D> SampleInitialControlPoints(IReadOnlyList<Point2D> spectrum, int count = 10)
    {
        if (spectrum.Count == 0) return [];
        if (spectrum.Count <= count) return [.. spectrum];

        var minWl = spectrum[0].X;
        var maxWl = spectrum[^1].X;
        var controlPoints = new List<Point2D>(count);

        for (var i = 0; i < count; i++)
        {
            var targetWl = minWl + (maxWl - minWl) * i / (count - 1);
            var intensity = InterpolateAt(spectrum, targetWl);
            controlPoints.Add(new Point2D(targetWl, intensity));
        }

        return controlPoints;
    }

    private static double InterpolateAt(IReadOnlyList<Point2D> sortedPoints, double wavelength)
    {
        if (wavelength <= sortedPoints[0].X) return sortedPoints[0].Y;
        if (wavelength >= sortedPoints[^1].X) return sortedPoints[^1].Y;

        int lo = 0, hi = sortedPoints.Count - 1;
        while (hi - lo > 1)
        {
            var mid = (lo + hi) / 2;
            
            if (sortedPoints[mid].X <= wavelength) lo = mid;
            else hi = mid;
        }

        double x0 = sortedPoints[lo].X, x1 = sortedPoints[hi].X;
        double y0 = sortedPoints[lo].Y, y1 = sortedPoints[hi].Y;
        var t = (x1 - x0) > 1e-9 ? (wavelength - x0) / (x1 - x0) : 0.0;

        return y0 + t * (y1 - y0);
    }
}