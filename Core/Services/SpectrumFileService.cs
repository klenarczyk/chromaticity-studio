using System.Globalization;
using System.Text;

namespace Core.Services;

public static class SpectrumFileService
{
    public static string SerializeCsv(IReadOnlyList<double> wavelengths, IReadOnlyList<double> intensities)
    {
        var sb = new StringBuilder();
        sb.AppendLine("wavelength_nm,intensity");

        int count = Math.Min(wavelengths.Count, intensities.Count);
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
}