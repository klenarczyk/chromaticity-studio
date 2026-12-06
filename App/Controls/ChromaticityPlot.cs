using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Core.Colorimetry;
using Core.Colorimetry.Models;
using Core.Geometry;

namespace App.Controls;

public class ChromaticityPlot : Control
{
    private const double MaxX = 0.8;
    private const double MaxY = 0.9;
    
    // Calibrated bounds for cie1931_bg.png
    private const double BgMinX = -0.009;
    private const double BgMaxX = 0.771;
    private const double BgMinY = -0.018;
    private const double BgMaxY = 0.847;
    
    private static readonly Pen CrosshairPen = new(Brushes.Black, 1.5);
    private static readonly Pen WavelengthMarkerPen = new(Brushes.DimGray, 1.2);
    private static readonly IBrush MarkerTextBrush = Brushes.Black;
    
    private static readonly Pen GridPen = new(Brushes.Gainsboro, 0.5);
    private static readonly Pen AxisPen = new(Brushes.DarkGray, 1.5);
    private static readonly Pen PurplePen = new(Brushes.Violet, 2.0, DashStyle.Dash);
    
    private static readonly Pen GamutTrianglePen = new(Brushes.DimGray, 1.0, DashStyle.Dash);
    private static readonly Pen GamutVertexBorderPen = new(Brushes.White);
    private static readonly Brush RedVertexBrush = new SolidColorBrush(Colors.Red);
    private static readonly Brush GreenVertexBrush = new SolidColorBrush(Colors.LimeGreen);
    private static readonly Brush BlueVertexBrush = new SolidColorBrush(Colors.DodgerBlue);
    
    private static readonly Pen ApproxConnectorPen = new(Brushes.DimGray, 1, DashStyle.Dash);
    private static readonly Pen ApproxMarkerBorderPen = new(Brushes.Black);
    
    private readonly List<(double Wavelength, Point2D XY, Pen SegmentPen)> _locus = [];
    public ChromaticityPoint? CurrentChromaticity { get; set; }
    public RgbConversionResult? CurrentConversion { get; set; }
    
    private readonly Bitmap _backgroundBitmap;
    public bool ShowBackground { get; set; } = true;
    public bool ShowSrgbGamut { get; set; } = true;
    
    public ChromaticityPlot()
    {
        var uri = new Uri("avares://App/Assets/cie1931_bg.png");
        using var stream = AssetLoader.Open(uri);
        _backgroundBitmap = new Bitmap(stream);
    }
    
    public void SetObserver(CieObserver observer)
    {
        _locus.Clear();

        foreach ((double wavelength, var xy) in observer.GetSpectralLocus())
        {
            var res = SrgbColorSpace.Instance.ConvertMaxBrightness(
                new ChromaticityPoint(xy.X, xy.Y, 1.0)
            );
            
            var brush = new SolidColorBrush(Color.FromRgb(res.Color.R, res.Color.G, res.Color.B));
            var pen = new Pen(brush, 2, null, PenLineCap.Round);
            
            _locus.Add((wavelength, xy, pen));
        }
        
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(Brushes.White, new Rect(Bounds.Size));
        
        const double marginLeft = 55;
        const double marginBottom = 45;
        const double marginTop = 25;
        const double marginRight = 25;

        double availWidth = Math.Max(50, Bounds.Width - marginLeft - marginRight);
        double availHeight = Math.Max(50, Bounds.Height - marginTop - marginBottom);
        
        double scale = Math.Min(availWidth / MaxX, availHeight / MaxY);
        double plotWidth = MaxX * scale;
        double plotHeight = MaxY * scale;

        double offsetX = marginLeft + (availWidth - plotWidth) / 2.0;
        double offsetY = marginTop + (availHeight - plotHeight) / 2.0;

        var plotArea = new Rect(offsetX, offsetY, plotWidth, plotHeight);
        
        DrawGridAndAxes(context, plotArea);
        DrawBackgroundImage(context, plotArea);
        DrawSrgbGamut(context, plotArea);
        DrawSpectralLocus(context, plotArea);
        DrawCurrentChromaticity(context, plotArea);
    }
    
    // -
    
    private static void DrawGridAndAxes(DrawingContext context, Rect plotArea)
    {
        var textBrush = Brushes.DimGray;
        
        for (var x = 0.0; x <= MaxX + 1e-9; x += 0.1)
        {
            var pBottom = ToScreen(new Point2D(x, 0), plotArea);
            var pTop = ToScreen(new Point2D(x, MaxY), plotArea);

            context.DrawLine(x == 0 ? AxisPen : GridPen, pBottom, pTop);
            context.DrawLine(AxisPen, pBottom, pBottom + new Point(0, 5));

            var label = CreateLabel(x.ToString("0.0", CultureInfo.InvariantCulture), textBrush);
            context.DrawText(label, new Point(pBottom.X - label.Width / 2, pBottom.Y + 8));
        }
        
        for (var y = 0.0; y <= MaxY + 1e-9; y += 0.1)
        {
            var pLeft = ToScreen(new Point2D(0, y), plotArea);
            var pRight = ToScreen(new Point2D(MaxX, y), plotArea);

            context.DrawLine(y == 0 ? AxisPen : GridPen, pLeft, pRight);
            context.DrawLine(AxisPen, pLeft - new Point(5, 0), pLeft);

            var label = CreateLabel(y.ToString("0.0", CultureInfo.InvariantCulture), textBrush);
            context.DrawText(label, new Point(pLeft.X - label.Width - 8, pLeft.Y - label.Height / 2));
        }
        
        var xTitle = CreateLabel("x", Brushes.DarkGray, 13);
        context.DrawText(xTitle, new Point(plotArea.Right + 8, plotArea.Bottom - xTitle.Height / 2));

        var yTitle = CreateLabel("y", Brushes.DarkGray, 13);
        context.DrawText(yTitle, new Point(plotArea.Left - yTitle.Width / 2, plotArea.Top - yTitle.Height - 4));
    }
    
    private void DrawBackgroundImage(DrawingContext context, Rect plotArea)
    {
        if (!ShowBackground) return;
        
        var topLeft = ToScreen(new Point2D(BgMinX, BgMaxY), plotArea);
        var bottomRight = ToScreen(new Point2D(BgMaxX, BgMinY), plotArea);
        var destRect = new Rect(topLeft, bottomRight);

        context.DrawImage(_backgroundBitmap, destRect);
    }

    private void DrawSpectralLocus(DrawingContext context, Rect plotArea)
    {
        if (_locus.Count < 2) return;

        // Locus
        for (var i = 0; i < _locus.Count - 1; i++)
        {
            var p1 = ToScreen(_locus[i].XY, plotArea);
            var p2 = ToScreen(_locus[i + 1].XY, plotArea);
            context.DrawLine(_locus[i].SegmentPen, p1, p2);
        }

        // Line of purples
        var first = ToScreen(_locus[0].XY, plotArea);
        var last = ToScreen(_locus[^1].XY, plotArea);
        context.DrawLine(PurplePen, last, first);

        // Wavelength markers
        var centerScreen = ToScreen(SrgbColorSpace.Instance.WhitePoint, plotArea);
        
        foreach ((double wavelength, var xy, _) in _locus)
        {
            if (Math.Abs(wavelength % 20) >= 0.01 || wavelength is < 460 or > 640) continue;

            var pt = ToScreen(xy, plotArea);
            context.DrawEllipse(Brushes.White, WavelengthMarkerPen, pt, 2.5, 2.5);

            var dir = pt - centerScreen;
            double len = Math.Sqrt(dir.X * dir.X + dir.Y * dir.Y);
            if (len < 1e-6) continue;
            
            var wlText = CreateLabel($"{wavelength:0}", MarkerTextBrush, 10.5);
            
            var unit = new Point(dir.X / len, dir.Y / len);
            var textCenter = pt + unit * 18.0;

            var textOrigin = new Point(
                textCenter.X - wlText.Width / 2.0,
                textCenter.Y - wlText.Height / 2.0
            );
            
            context.DrawText(wlText, textOrigin);
        }
    }

    private void DrawCurrentChromaticity(DrawingContext context, Rect plotArea)
    {
        if (CurrentChromaticity is not { } pt) return;

        var screenPt = ToScreen(new Point2D(pt.X, pt.Y), plotArea);
        bool outOfGamut = CurrentConversion is { IsInGamut: false };

        // Connector + approximated sRGB point
        if (outOfGamut && CurrentConversion is var (color, _, approx))
        {
            var approxScreen = ToScreen(new Point2D(approx.X, approx.Y), plotArea);
            context.DrawLine(ApproxConnectorPen, screenPt, approxScreen);
            
            var approxBrush = new SolidColorBrush(Color.FromRgb(color.R, color.G, color.B));
            context.DrawEllipse(approxBrush, ApproxMarkerBorderPen, approxScreen, 5.0, 5.0);
        }

        // Actual chromaticity marker
        context.DrawEllipse(Brushes.White, CrosshairPen, screenPt, 5.0, 5.0);
        context.DrawEllipse(Brushes.Black, null, screenPt, 2.0, 2.0);
    }

    private void DrawSrgbGamut(DrawingContext context, Rect plotArea)
    {
        if (!ShowSrgbGamut) return;

        var cs = SrgbColorSpace.Instance;
        var r = ToScreen(cs.RedPrimary, plotArea);
        var g = ToScreen(cs.GreenPrimary, plotArea);
        var b = ToScreen(cs.BluePrimary, plotArea);

        // Triangle edges
        context.DrawLine(GamutTrianglePen, r, g);
        context.DrawLine(GamutTrianglePen, g, b);
        context.DrawLine(GamutTrianglePen, b, r);

        // Primary vertices
        context.DrawEllipse(RedVertexBrush, GamutVertexBorderPen, r, 3.0, 3.0);
        context.DrawEllipse(GreenVertexBrush, GamutVertexBorderPen, g, 3.0, 3.0);
        context.DrawEllipse(BlueVertexBrush, GamutVertexBorderPen, b, 3.0, 3.0);
    }
    
    private static FormattedText CreateLabel(string text, IBrush brush, double fontSize = 11)
    {
        return new FormattedText(
            text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            Typeface.Default,
            fontSize,
            brush
        );
    }

    private static Point ToScreen(Point2D xy, Rect plotArea)
    {
        double px = plotArea.Left + xy.X / MaxX * plotArea.Width;
        double py = plotArea.Bottom - xy.Y / MaxY * plotArea.Height;
        
        return new Point(px, py);
    }
}