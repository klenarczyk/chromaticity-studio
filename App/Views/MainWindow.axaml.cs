using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Core.Colorimetry;
using Core.Geometry;
using Core.Services;

namespace App.Views;

public partial class MainWindow : Window
{
    private static readonly IBrush InGamutBg = new SolidColorBrush(Color.Parse("#DFF3E3"));
    private static readonly IBrush InGamutBorder = new SolidColorBrush(Color.Parse("#BBE2C3"));
    private static readonly IBrush InGamutFg = new SolidColorBrush(Color.Parse("#1F6B28"));

    private static readonly IBrush OutGamutBg = new SolidColorBrush(Color.Parse("#FBE2E5"));
    private static readonly IBrush OutGamutBorder = new SolidColorBrush(Color.Parse("#F2C0C6"));
    private static readonly IBrush OutGamutFg = new SolidColorBrush(Color.Parse("#A1262D"));
    
    private static readonly FilePickerFileType SpectrumFileType = new("Spectrum Data")
    {
        Patterns = ["*.csv", "*.txt"]
    };
    
    private readonly CieObserver _observer;
    
    public MainWindow()
    {
        InitializeComponent();

        _observer = CieObserver.LoadEmbedded();
        SpectrumEditor.SetObserver(_observer);
        ChromaticityPlot.SetObserver(_observer);
        
        RecalculateChromaticity();
    }
    
    private void ResetSpectrumButton_OnClick(object? sender, RoutedEventArgs e)
    {
        SpectrumEditor.ResetDefault();
    }

    private void ShowGamutCheck_OnIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        ChromaticityPlot.ShowSrgbGamut = ShowGamutCheck.IsChecked == true;
        ChromaticityPlot.InvalidateVisual();
    }
    
    private void ShowBgCheck_OnIsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        ChromaticityPlot.ShowBackground = ShowBgCheck.IsChecked == true;
        ChromaticityPlot.InvalidateVisual();
    }
    
    private async void ImportSpectrumMenuItem_OnClick(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import Spectral Power Distribution",
            AllowMultiple = false,
            FileTypeFilter = [SpectrumFileType]
        });

        if (files.Count == 0) return;

        await using var stream = await files[0].OpenReadAsync();
        using var reader = new StreamReader(stream);
        var content = await reader.ReadToEndAsync();

        var rawSpectrum = SpectrumFileService.ParseSpectrum(content);
        if (rawSpectrum.Count < 2) return;

        // Clamp reference points to domain [380, 780] nm
        var clampedSpectrum = rawSpectrum
            .Where(p => p.X is >= 380.0 and <= 780.0)
            .ToList();

        if (clampedSpectrum.Count < 2) return;

        var initialControlPoints = SpectrumFileService.SampleInitialControlPoints(clampedSpectrum);
        SpectrumEditor.LoadReferenceSpectrum(clampedSpectrum, initialControlPoints);
    }

    private async void ExportSpectrumMenuItem_OnClick(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export Spectral Power Distribution",
            SuggestedFileName = "spectrum.csv",
            DefaultExtension = "csv",
            FileTypeChoices = [SpectrumFileType]
        });

        if (file is null) return;

        var intensities = BezierCurve.SampleSpectrum(SpectrumEditor.ControlPoints, _observer.Wavelengths);
        var csv = SpectrumFileService.SerializeCsv(_observer.Wavelengths, intensities);

        await using var stream = await file.OpenWriteAsync();
        stream.SetLength(0);
        
        await using var writer = new StreamWriter(stream);
        await writer.WriteAsync(csv);
    }
    
    // -

    private void RecalculateChromaticity()
    {
        BezierInfoText.Text = $"Bézier degree: {SpectrumEditor.Degree}";

        var intensities = BezierCurve.SampleSpectrum(SpectrumEditor.ControlPoints, _observer.Wavelengths);
        var xyz = _observer.ComputeXyz(intensities);
        var chroma = xyz.ToChromaticity();

        var conversion = SrgbColorSpace.Instance.ConvertMaxBrightness(chroma);

        ReferenceLegend.IsVisible = SpectrumEditor.HasReferenceSpectrum;
        
        ChromaticityPlot.CurrentChromaticity = chroma;
        ChromaticityPlot.CurrentConversion = conversion;
        ChromaticityInfoText.Text = $"xyY  {chroma.X:0.000}, {chroma.Y:0.000}, {chroma.Luminance:0.000}";
        
        if (conversion.IsInGamut)
        {
            GamutStatusBadge.Background = InGamutBg;
            GamutStatusBadge.BorderBrush = InGamutBorder;
            GamutStatusText.Foreground = InGamutFg;
            GamutStatusText.Text = "In sRGB gamut";
            ApproxInfoText.IsVisible = false;
        }
        else
        {
            var approx = conversion.ApproximatedChromaticity;
            GamutStatusBadge.Background = OutGamutBg;
            GamutStatusBadge.BorderBrush = OutGamutBorder;
            GamutStatusText.Foreground = OutGamutFg;
            GamutStatusText.Text = "Out of sRGB";
            ApproxInfoText.Text = $"→ sRGB {approx.X:0.000}, {approx.Y:0.000}";
            ApproxInfoText.IsVisible = true;
        }
        
        ChromaticityPlot.InvalidateVisual();
    }
}