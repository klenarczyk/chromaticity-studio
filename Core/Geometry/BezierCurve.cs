namespace Core.Geometry;

public static class BezierCurve
{
    /// <summary>
    /// Evaluates a Bézier curve using De Casteljau's algorithm.
    /// </summary>
    public static Point2D Evaluate(IReadOnlyList<Point2D> controlPoints, double t)
    {
        int n = controlPoints.Count;
        if (n == 0) return new Point2D(0, 0);
        if (n == 1) return controlPoints[0];

        var xs = new double[n];
        var ys = new double[n];

        for (var i = 0; i < n; i++)
        {
            xs[i] = controlPoints[i].X;
            ys[i] = controlPoints[i].Y;
        }

        double oneMinusT = 1.0 - t;
        for (var r = 1; r < n; r++)
        for (var i = 0; i < n - r; i++)
        {
            xs[i] = oneMinusT * xs[i] + t * xs[i + 1];
            ys[i] = oneMinusT * ys[i] + t * ys[i + 1];
        }

        return new Point2D(xs[0], ys[0]);
    }

    public static double[] SampleSpectrum(
        IReadOnlyList<Point2D> controlPoints,
        IReadOnlyList<double> targetWavelengths,
        int sampleCount = 1000)
    {
        var intensities = new double[targetWavelengths.Count];
        if (controlPoints.Count < 2) return intensities;

        var samples = new Point2D[sampleCount + 1];
        for (var i = 0; i <= sampleCount; i++)
        {
            double t = (double)i / sampleCount;
            samples[i] = Evaluate(controlPoints, t);
        }

        var idx = 0;
        for (var w = 0; w < targetWavelengths.Count; w++)
        {
            double lambda = targetWavelengths[w];

            if (lambda <= samples[0].X || lambda >= samples[^1].X)
            {
                intensities[w] = 0.0;
                continue;
            }

            while (idx < samples.Length - 2 && samples[idx + 1].X < lambda)
                idx++;

            double x0 = samples[idx].X, x1 = samples[idx + 1].X;
            double y0 = samples[idx].Y, y1 = samples[idx + 1].Y;
            double alpha = (x1 - x0) > 1e-9 ? (lambda - x0) / (x1 - x0) : 0.0;

            intensities[w] = Math.Max(0.0, y0 + alpha * (y1 - y0));
        }

        return intensities;
    }
}