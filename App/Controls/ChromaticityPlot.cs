using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Core.Colorimetry;
using Core.Colorimetry.Models;
using Core.Geometry;

namespace App.Controls;

public class ChromaticityPlot : Control
{
    private const double MaxX = 0.8;
    private const double MaxY = 0.9;
    
    private static readonly Pen GridPen = new(Brushes.Gainsboro, 0.5);
    private static readonly Pen AxisPen = new(Brushes.DarkGray, 1.5);
    private static readonly Pen PurplePen = new(Brushes.Violet, 2.0, DashStyle.Dash);
    
    private readonly List<(double Wavelength, Point2D XY, Pen SegmentPen)> _locus = [];

    public void SetObserver(CieObserver observer)
    {
        _locus.Clear();

        foreach ((double wavelength, var xy) in observer.GetSpectralLocus())
        {
            var res = SrgbColorSpace.Instance.ConvertMaxBrightness(
                new ChromaticityPoint(xy.X, xy.Y, 1.0)
            );
            
            var brush = new SolidColorBrush(Color.FromRgb(res.Color.R, res.Color.G, res.Color.B));
            var pen = new Pen(brush, 2, lineCap: PenLineCap.Round);
            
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
        var plotArea = new Rect(marginLeft, marginTop, MaxX * scale, MaxY * scale);

        DrawGridAndAxes(context, plotArea);
        DrawSpectralLocus(context, plotArea);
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
        var dotPen = new Pen(Brushes.SlateGray);
        foreach ((double wavelength, var xy, _) in _locus)
        {
            if (Math.Abs(wavelength % 20) >= 0.01 || wavelength is < 460 or > 640) continue;

            var pt = ToScreen(xy, plotArea);
            context.DrawEllipse(Brushes.White, dotPen, pt, 2.5, 2.5);

            var wlText = CreateLabel($"{wavelength:0}", Brushes.DimGray, 10);
            context.DrawText(wlText, pt + new Point(5, -12));
        }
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