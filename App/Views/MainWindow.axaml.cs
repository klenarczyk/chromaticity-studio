using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Core.Colorimetry;

namespace App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var observer = CieObserver.LoadEmbedded();
        ChromaticityPlot.SetObserver(observer);

        UpdateBackgroundSettings();
    }
    
    private void ShowBgCheck_OnIsCheckedChanged(object? sender, RoutedEventArgs e) => 
        UpdateBackgroundSettings();

    private void OpacitySlider_OnValueChanged(object? sender, RangeBaseValueChangedEventArgs e) =>
        UpdateBackgroundSettings();
    
    // -
    
    private void UpdateBackgroundSettings()
    {
        ChromaticityPlot.ShowBackground = ShowBgCheck.IsChecked == true;
        ChromaticityPlot.BgOpacity = OpacitySlider.Value;
        OpacityValueText.Text = $"{OpacitySlider.Value * 100:0}%";

        ChromaticityPlot.InvalidateVisual();
    }
}