using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Core.Colorimetry;
using Core.Geometry;

namespace App.Views;

public partial class MainWindow : Window
{
    private static readonly IBrush InGamutBg = new SolidColorBrush(Color.Parse("#E8F5E9"));
    private static readonly IBrush InGamutBorder = new SolidColorBrush(Color.Parse("#A5D6A7"));
    private static readonly IBrush InGamutFg = new SolidColorBrush(Color.Parse("#2E7D32"));

    private static readonly IBrush OutGamutBg = new SolidColorBrush(Color.Parse("#FFEBEE"));
    private static readonly IBrush OutGamutBorder = new SolidColorBrush(Color.Parse("#EF9A9A"));
    private static readonly IBrush OutGamutFg = new SolidColorBrush(Color.Parse("#C62828"));
    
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
    
    // -

    private void RecalculateChromaticity()
    {
        BezierInfoText.Text = $"Bézier degree: {SpectrumEditor.Degree}";

        double[] intensities = BezierCurve.SampleSpectrum(SpectrumEditor.ControlPoints, _observer.Wavelengths);
        var xyz = _observer.ComputeXyz(intensities);
        var chroma = xyz.ToChromaticity();

        var conversion = SrgbColorSpace.Instance.ConvertMaxBrightness(chroma);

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