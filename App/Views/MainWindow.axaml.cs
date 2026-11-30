using Avalonia.Controls;
using Core.Colorimetry;

namespace App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var observer = CieObserver.LoadEmbedded();
        ChromaticityPlot.SetObserver(observer);
    }
}