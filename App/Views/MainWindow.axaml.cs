using Avalonia.Controls;
using Avalonia.Interactivity;
using Core.Colorimetry;
using Core.Geometry;

namespace App.Views;

public partial class MainWindow : Window
{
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

        ChromaticityPlot.CurrentChromaticity = chroma;
        ChromaticityPlot.InvalidateVisual();
    }
}