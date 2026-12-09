using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Core.Colorimetry;
using Core.Colorimetry.Models;
using Core.Geometry;

namespace App.Controls;

public class SpectrumEditor : Control
{
    private const double MinLambda = 380.0;
    private const double MaxLambda = 780.0;
    private const double MinIntensity = 0.0;
    private const double MaxIntensity = 1.0;
    private const double HitRadius = 9.0;

    private static readonly Pen GridPen = new(Brushes.Gainsboro, 0.75);
    private static readonly Pen AxisPen = new(Brushes.DarkGray, 1.5);
    private static readonly Pen PolygonPen = new(Brushes.Silver, 1.2, DashStyle.Dash);
    private static readonly Pen CurvePen = new(Brushes.RoyalBlue, 2.5);
    private static readonly Pen HandleBorderPen = new(Brushes.RoyalBlue, 2.0);
    private static readonly Pen ActiveHandleBorderPen = new(Brushes.LightCoral, 2.5);
    private static readonly Pen ReferenceCurvePen = new(new SolidColorBrush(Color.FromArgb(115, 110, 115, 130)));
    private static readonly IBrush ReferenceFillBrush = new SolidColorBrush(Color.FromArgb(24, 110, 115, 130));

    private readonly List<Point2D> _controlPoints =
    [
        new(380, 0.2), new(480, 0.8), new(600, 0.3), new(780, 0.1)
    ];

    private readonly List<(double Wavelength, Brush Brush)> _spectrumStrip = [];
    private int _draggedIndex = -1;
    private int _hoveredIndex = -1;

    public IReadOnlyList<Point2D> ControlPoints => _controlPoints;
    public int Degree => Math.Max(1, _controlPoints.Count - 1);

    private List<Point2D> _referenceSpectrum = [];
    public bool HasReferenceSpectrum => _referenceSpectrum.Count >= 2;
    
    public event Action? SpectrumChanged;

    public void SetObserver(CieObserver observer)
    {
        _spectrumStrip.Clear();
        
        foreach ((double wl, var xy) in observer.GetSpectralLocus())
        {
            var res = SrgbColorSpace.Instance.ConvertMaxBrightness(
                new ChromaticityPoint(xy.X, xy.Y, 1.0)
            );
            
            _spectrumStrip.Add((
                wl, new SolidColorBrush(Color.FromRgb(res.Color.R, res.Color.G, res.Color.B))
            ));
        }
        
        InvalidateVisual();
    }

    public void ResetDefault()
    {
        _referenceSpectrum.Clear();
        
        _controlPoints.Clear();
        _controlPoints.AddRange(
        [
            new Point2D(380, 0.5), new Point2D(510, 0.5),
            new Point2D(650, 0.5), new Point2D(780, 0.5)
        ]);
        
        InvalidateVisual();
        SpectrumChanged?.Invoke();
    }

    // -
    
    private Rect GetPlotArea()
    {
        const double marginLeft = 44;
        const double marginRight = 18;
        const double marginTop = 20;
        const double marginBottom = 42;

        return new Rect(
            marginLeft, marginTop,
            Math.Max(50, Bounds.Width - marginLeft - marginRight),
            Math.Max(50, Bounds.Height - marginTop - marginBottom)
        );
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.FillRectangle(Brushes.White, new Rect(Bounds.Size));

        var plotArea = GetPlotArea();
        DrawGridAndAxes(context, plotArea);
        DrawWavelengthSpectrumBar(context, plotArea);
        DrawReferenceSpectrum(context, plotArea);
        DrawControlPolygon(context, plotArea);
        DrawBezierCurve(context, plotArea);
        DrawControlHandles(context, plotArea);
    }

    // -
    
    public void LoadReferenceSpectrum(IReadOnlyList<Point2D> referencePoints, IReadOnlyList<Point2D> initialControlPoints)
    {
        _referenceSpectrum = [.. referencePoints];

        if (initialControlPoints.Count >= 2)
        {
            _controlPoints.Clear();
            _controlPoints.AddRange(initialControlPoints);
        }

        _draggedIndex = -1;
        _hoveredIndex = -1;
        InvalidateVisual();
        SpectrumChanged?.Invoke();
    }
    
    private static void DrawGridAndAxes(DrawingContext context, Rect plotArea)
    {
        for (double wl = 400; wl <= 750; wl += 50)
        {
            var pBottom = ToScreen(new Point2D(wl, MinIntensity), plotArea);
            var pTop = ToScreen(new Point2D(wl, MaxIntensity), plotArea);
            context.DrawLine(GridPen, pBottom, pTop);

            var label = CreateLabel($"{wl:0}", Brushes.DimGray, 10.0);
            context.DrawText(label, new Point(pBottom.X - label.Width / 2, pBottom.Y + 12));
        }

        for (var val = 0.0; val <= MaxIntensity + 1e-4; val += 0.2)
        {
            var pLeft = ToScreen(new Point2D(MinLambda, val), plotArea);
            var pRight = ToScreen(new Point2D(MaxLambda, val), plotArea);
            context.DrawLine(val < 1e-9 ? AxisPen : GridPen, pLeft, pRight);

            var label = CreateLabel(
                val.ToString("0.0", CultureInfo.InvariantCulture), 
                Brushes.DimGray, 10.0
            );
            context.DrawText(label, new Point(pLeft.X - label.Width - 6, pLeft.Y - label.Height / 2));
        }

        var leftAxisTop = ToScreen(new Point2D(MinLambda, MaxIntensity), plotArea);
        var leftAxisBottom = ToScreen(new Point2D(MinLambda, MinIntensity), plotArea);
        context.DrawLine(AxisPen, leftAxisBottom, leftAxisTop);
    }

    private void DrawWavelengthSpectrumBar(DrawingContext context, Rect plotArea)
    {
        if (_spectrumStrip.Count < 2) return;

        double barTop = plotArea.Bottom + 2;
        const double barHeight = 6;

        for (var i = 0; i < _spectrumStrip.Count - 1; i++)
        {
            double x1 = ToScreen(new Point2D(_spectrumStrip[i].Wavelength, 0), plotArea).X;
            double x2 = ToScreen(new Point2D(_spectrumStrip[i + 1].Wavelength, 0), plotArea).X;
            context.FillRectangle(
                _spectrumStrip[i].Brush, new Rect(x1, barTop, Math.Max(1, x2 - x1 + 0.5), barHeight)
            );
        }
    }

    private void DrawReferenceSpectrum(DrawingContext context, Rect plotArea)
    {
        if (_referenceSpectrum.Count < 2) return;

        var areaGeometry = new StreamGeometry();
        using (var ctx = areaGeometry.Open())
        {
            var firstPt = ToScreen(_referenceSpectrum[0], plotArea);
            ctx.BeginFigure(new Point(firstPt.X, plotArea.Bottom));
            ctx.LineTo(firstPt);

            for (var i = 1; i < _referenceSpectrum.Count; i++)
                ctx.LineTo(ToScreen(_referenceSpectrum[i], plotArea));

            var lastPt = ToScreen(_referenceSpectrum[^1], plotArea);
            ctx.LineTo(new Point(lastPt.X, plotArea.Bottom));
            ctx.EndFigure(true);
        }

        context.DrawGeometry(ReferenceFillBrush, null, areaGeometry);

        for (var i = 0; i < _referenceSpectrum.Count - 1; i++)
        {
            var p1 = ToScreen(_referenceSpectrum[i], plotArea);
            var p2 = ToScreen(_referenceSpectrum[i + 1], plotArea);
            context.DrawLine(ReferenceCurvePen, p1, p2);
        }
    }
    
    private void DrawControlPolygon(DrawingContext context, Rect plotArea)
    {
        for (var i = 0; i < _controlPoints.Count - 1; i++)
        {
            var p1 = ToScreen(_controlPoints[i], plotArea);
            var p2 = ToScreen(_controlPoints[i + 1], plotArea);
            context.DrawLine(PolygonPen, p1, p2);
        }
    }

    private void DrawBezierCurve(DrawingContext context, Rect plotArea)
    {
        if (_controlPoints.Count < 2) return;

        // Zero baseline
        var domainStart = ToScreen(new Point2D(MinLambda, 0.0), plotArea);
        var curveStart = ToScreen(_controlPoints[0], plotArea);
        if (_controlPoints[0].X > MinLambda)
        {
            context.DrawLine(CurvePen, domainStart, new Point(curveStart.X, domainStart.Y));
            context.DrawLine(PolygonPen, new Point(curveStart.X, domainStart.Y), curveStart);
        }

        // Active curve
        const int steps = 250;
        var prev = curveStart;
        for (var i = 1; i <= steps; i++)
        {
            var t = (double)i / steps;
            var curr = ToScreen(BezierCurve.Evaluate(_controlPoints, t), plotArea);
            context.DrawLine(CurvePen, prev, curr);
            prev = curr;
        }

        // Zero baseline
        var curveEnd = ToScreen(_controlPoints[^1], plotArea);
        var domainEnd = ToScreen(new Point2D(MaxLambda, 0.0), plotArea);
        if (_controlPoints[^1].X < MaxLambda)
        {
            context.DrawLine(PolygonPen, curveEnd, new Point(curveEnd.X, domainEnd.Y));
            context.DrawLine(CurvePen, new Point(curveEnd.X, domainEnd.Y), domainEnd);
        }
    }

    private void DrawControlHandles(DrawingContext context, Rect plotArea)
    {
        for (var i = 0; i < _controlPoints.Count; i++)
        {
            var pt = ToScreen(_controlPoints[i], plotArea);
            var active = i == _draggedIndex || i == _hoveredIndex;
            const double radius = 4.8;

            context.DrawEllipse(
                Brushes.White,
                active ? ActiveHandleBorderPen : HandleBorderPen,
                pt, radius, radius
            );
        }
    }

    // -
    
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var pos = e.GetPosition(this);
        var plotArea = GetPlotArea();
        var props = e.GetCurrentPoint(this).Properties;

        var hit = FindHandleAt(pos, plotArea);

        if (props.IsRightButtonPressed)
        {
            if (hit < 0 || _controlPoints.Count <= 2) return;
            
            _controlPoints.RemoveAt(hit);
            _hoveredIndex = -1;
            
            Cursor = new Cursor(StandardCursorType.Arrow);
            
            InvalidateVisual();
            SpectrumChanged?.Invoke();
            return;
        }

        if (props.IsLeftButtonPressed)
        {
            if (hit >= 0)
            {
                _draggedIndex = hit;
                
                e.Pointer.Capture(this);
                InvalidateVisual();
                return;
            }
            
            // Add new control point
            if (e.ClickCount == 2 && plotArea.Contains(pos))
            {
                var dataPt = FromScreen(pos, plotArea);
                var insertIdx = _controlPoints.FindIndex(p => p.X > dataPt.X);
                if (insertIdx < 0) insertIdx = _controlPoints.Count;

                _controlPoints.Insert(insertIdx, dataPt);
                _draggedIndex = insertIdx;
                
                e.Pointer.Capture(this);
                InvalidateVisual();
                SpectrumChanged?.Invoke();
            }
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var pos = e.GetPosition(this);
        var plotArea = GetPlotArea();

        if (_draggedIndex >= 0)
        {
            var dataPt = FromScreen(pos, plotArea);
            const double minGap = 1.0;
            
            var minAllowedX = _draggedIndex == 0
                ? MinLambda
                : _controlPoints[_draggedIndex - 1].X + minGap;

            var maxAllowedX = _draggedIndex == _controlPoints.Count - 1
                ? MaxLambda
                : _controlPoints[_draggedIndex + 1].X - minGap;

            var clampedX = Math.Clamp(dataPt.X, minAllowedX, maxAllowedX);
            var clampedY = Math.Clamp(dataPt.Y, MinIntensity, MaxIntensity);
            _controlPoints[_draggedIndex] = new Point2D(clampedX, clampedY);

            InvalidateVisual();
            SpectrumChanged?.Invoke();
            return;
        }

        var hovered = FindHandleAt(pos, plotArea);
        if (hovered != _hoveredIndex)
        {
            _hoveredIndex = hovered;
            Cursor = new Cursor(hovered >= 0 ? StandardCursorType.Hand : StandardCursorType.Arrow);
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_draggedIndex < 0) return;
        
        _draggedIndex = -1;
        
        e.Pointer.Capture(null);
        InvalidateVisual();
    }

    // -
    
    private int FindHandleAt(Point screenPos, Rect plotArea)
    {
        for (var i = 0; i < _controlPoints.Count; i++)
        {
            var p = ToScreen(_controlPoints[i], plotArea);
            
            var dx = screenPos.X - p.X;
            var dy = screenPos.Y - p.Y;
            
            if (dx * dx + dy * dy <= HitRadius * HitRadius)
                return i;
        }
        
        return -1;
    }
    
    private static Point ToScreen(Point2D data, Rect plotArea)
    {
        var px = plotArea.Left + (data.X - MinLambda) / (MaxLambda - MinLambda) * plotArea.Width;
        var py = plotArea.Bottom - (data.Y - MinIntensity) / (MaxIntensity - MinIntensity) * plotArea.Height;
        
        return new Point(px, py);
    }

    private static Point2D FromScreen(Point screen, Rect plotArea)
    {
        var wl = MinLambda + (screen.X - plotArea.Left) / plotArea.Width * (MaxLambda - MinLambda);
        var intensity = MinIntensity + (plotArea.Bottom - screen.Y) / plotArea.Height * (MaxIntensity - MinIntensity);
        
        return new Point2D(
            Math.Clamp(wl, MinLambda, MaxLambda),
            Math.Clamp(intensity, MinIntensity, MaxIntensity)
        );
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
}