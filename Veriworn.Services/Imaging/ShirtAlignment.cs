namespace Veriworn.Services.Imaging;

/// <summary>
/// Lines the reference shirt up with the shirt in a match photo, using the fixed printed elements both photos share
/// (manufacturer logo, crest, sponsor), so each fingerprint feature's spot on the match photo can be predicted and
/// cropped: the model then compares the same small area on both shirts instead of hunting for it.
///
/// The fit is an affine transform (shift, scale, rotation and some stretch), solved by least squares from the
/// landmarks' centres plus the sponsor's two ends. It is done in "square" units (thousandths of each photo's height
/// on both axes) so the checks below mean the same on portrait and landscape photos. A fit is refused rather than
/// trusted when it can't be right: too few or collinear points, a mirror image, extreme stretch, or landmarks that
/// disagree with each other (one of them was probably placed wrongly). No alignment beats a wrong one.
/// </summary>
public sealed class ShirtAlignment
{
    private readonly double[] _m;          // u = m0 x + m1 y + m2 ; v = m3 x + m4 y + m5 (square units)
    private readonly double _refAspect, _matchAspect;

    private ShirtAlignment(double[] m, double refAspect, double matchAspect)
    {
        _m = m; _refAspect = refAspect; _matchAspect = matchAspect;
    }

    /// <summary>How the match shirt is stretched relative to the reference: the two singular values' ratio (1 = none).</summary>
    public double Stretch { get; private init; }

    /// <param name="refAspect">Width / height of the reference photo the landmarks were found on.</param>
    /// <param name="matchAspect">Width / height of the match photo.</param>
    public static ShirtAlignment? Fit(LandmarkSet? reference, LandmarkSet? match, double refAspect, double matchAspect)
    {
        if (reference is null || match is null || refAspect <= 0 || matchAspect <= 0) return null;
        var src = new List<(double X, double Y)>();
        var dst = new List<(double X, double Y)>();
        void Pair(string? a, string? b, bool ends)
        {
            if (Boxes.Parse(a) is not { } r || Boxes.Parse(b) is not { } m) return;
            src.Add(Centre(r, refAspect)); dst.Add(Centre(m, matchAspect));
            if (!ends) return;
            // A sponsor wordmark is wide, so its two ends pin down scale and rotation well.
            src.Add(Point(r[0], r[1] + r[3] / 2.0, refAspect)); dst.Add(Point(m[0], m[1] + m[3] / 2.0, matchAspect));
            src.Add(Point(r[0] + r[2], r[1] + r[3] / 2.0, refAspect)); dst.Add(Point(m[0] + m[2], m[1] + m[3] / 2.0, matchAspect));
        }
        // A logo or crest far wider or narrower against the sponsor than on the reference was boxed wrongly: leave it out.
        if (InProportion(reference.Logo, match.Logo, reference.Sponsor, match.Sponsor)) Pair(reference.Logo, match.Logo, false);
        if (InProportion(reference.Crest, match.Crest, reference.Sponsor, match.Sponsor)) Pair(reference.Crest, match.Crest, false);
        Pair(reference.Sponsor, match.Sponsor, true);
        if (src.Count < 3 || !Spread(src) || !Spread(dst)) return null;

        var m = Solve(src, dst);
        if (m is null) return null;

        // The linear part must keep the shirt the right way round and not be stretched beyond what an angled,
        // moving body can do.
        double a = m[0], b = m[1], c = m[3], d = m[4];
        var det = a * d - b * c;
        if (det <= 0) return null;
        var (s1, s2) = SingularValues(a, b, c, d);
        if (s2 <= 1e-6 || s1 / s2 > 3.0) return null;

        // With more points than the fit needs, they must agree: a landmark far from where the others put it was
        // probably boxed wrongly by the scan.
        if (src.Count > 3)
        {
            var size = Diameter(dst);
            var rms = Math.Sqrt(src.Select((p, i) => Sq(Apply(m, p).X - dst[i].X) + Sq(Apply(m, p).Y - dst[i].Y)).Average());
            if (size <= 0 || rms / size > 0.12) return null;
        }
        return new ShirtAlignment(m, refAspect, matchAspect) { Stretch = s1 / s2 };
    }

    /// <summary>
    /// Where a feature box on the reference photo should be on the match photo, widened by a margin because the
    /// prediction is approximate (fabric stretches over a moving body). Thousandths in, thousandths out.
    /// Null when the spot falls off the photo or outside the player's shirt (the feature is hidden, or the fit is off).
    /// </summary>
    public int[]? Predict(int[] refBox, int[]? matchShirtBox = null, double margin = 0.35, int minMargin = 20)
    {
        var corners = new[]
        {
            Point(refBox[0], refBox[1], _refAspect), Point(refBox[0] + refBox[2], refBox[1], _refAspect),
            Point(refBox[0], refBox[1] + refBox[3], _refAspect), Point(refBox[0] + refBox[2], refBox[1] + refBox[3], _refAspect),
        }.Select(p => Apply(_m, p)).Select(p => (X: p.X / _matchAspect, p.Y)).ToList();   // back to thousandths of width

        double x0 = corners.Min(p => p.X), x1 = corners.Max(p => p.X), y0 = corners.Min(p => p.Y), y1 = corners.Max(p => p.Y);
        double cx = (x0 + x1) / 2, cy = (y0 + y1) / 2;
        if (cx < 0 || cx > 1000 || cy < 0 || cy > 1000) return null;
        if (matchShirtBox is { Length: 4 } s)
        {
            double mx = s[2] * 0.1, my = s[3] * 0.1;
            if (cx < s[0] - mx || cx > s[0] + s[2] + mx || cy < s[1] - my || cy > s[1] + s[3] + my) return null;
        }

        double w = x1 - x0, h = y1 - y0;
        double padX = Math.Max(w * margin, minMargin), padY = Math.Max(h * margin, minMargin);
        var bx0 = Math.Clamp(x0 - padX, 0, 1000); var by0 = Math.Clamp(y0 - padY, 0, 1000);
        var bx1 = Math.Clamp(x1 + padX, 0, 1000); var by1 = Math.Clamp(y1 + padY, 0, 1000);
        if (bx1 - bx0 < 5 || by1 - by0 < 5 || (bx1 - bx0 > 700 && by1 - by0 > 700)) return null;   // nothing, or most of the photo
        return [(int)Math.Round(bx0), (int)Math.Round(by0), (int)Math.Round(bx1 - bx0), (int)Math.Round(by1 - by0)];
    }

    /// <summary>A box grown by a share of its size on every side (at least <paramref name="minMargin"/>), inside the photo.</summary>
    public static int[] Grow(int[] b, double margin = 0.35, int minMargin = 20)
    {
        var px = Math.Max(b[2] * margin, minMargin); var py = Math.Max(b[3] * margin, minMargin);
        var x0 = Math.Clamp(b[0] - px, 0, 1000); var y0 = Math.Clamp(b[1] - py, 0, 1000);
        var x1 = Math.Clamp(b[0] + b[2] + px, 0, 1000); var y1 = Math.Clamp(b[1] + b[3] + py, 0, 1000);
        return [(int)Math.Round(x0), (int)Math.Round(y0), (int)Math.Round(x1 - x0), (int)Math.Round(y1 - y0)];
    }

    /// <summary>True when the element's width against the sponsor's is about the same on both photos (or can't be checked).</summary>
    private static bool InProportion(string? refElement, string? matchElement, string? refSponsor, string? matchSponsor)
    {
        if (Boxes.Parse(refElement) is not { } a || Boxes.Parse(matchElement) is not { } b
            || Boxes.Parse(refSponsor) is not { } rs || Boxes.Parse(matchSponsor) is not { } ms) return true;
        var change = ((double)b[2] / ms[2]) / ((double)a[2] / rs[2]);
        return change is > 1 / 1.8 and < 1.8;
    }

    // ---- maths -----------------------------------------------------------------------------------------

    private static (double X, double Y) Point(double x, double y, double aspect) => (x * aspect, y);
    private static (double X, double Y) Centre(int[] b, double aspect) => Point(b[0] + b[2] / 2.0, b[1] + b[3] / 2.0, aspect);
    private static (double X, double Y) Apply(double[] m, (double X, double Y) p) => (m[0] * p.X + m[1] * p.Y + m[2], m[3] * p.X + m[4] * p.Y + m[5]);
    private static double Sq(double v) => v * v;

    private static double Diameter(List<(double X, double Y)> pts)
    {
        double best = 0;
        for (var i = 0; i < pts.Count; i++)
            for (var j = i + 1; j < pts.Count; j++)
                best = Math.Max(best, Math.Sqrt(Sq(pts[i].X - pts[j].X) + Sq(pts[i].Y - pts[j].Y)));
        return best;
    }

    /// <summary>True when the points span an area, not just a line (a line can't fix rotation and stretch).</summary>
    private static bool Spread(List<(double X, double Y)> pts)
    {
        var d = Diameter(pts);
        if (d <= 1) return false;
        double best = 0;
        for (var i = 0; i < pts.Count; i++)
            for (var j = i + 1; j < pts.Count; j++)
                for (var k = j + 1; k < pts.Count; k++)
                {
                    var area = Math.Abs((pts[j].X - pts[i].X) * (pts[k].Y - pts[i].Y) - (pts[k].X - pts[i].X) * (pts[j].Y - pts[i].Y)) / 2;
                    best = Math.Max(best, area);
                }
        return best / (d * d) > 0.03;
    }

    /// <summary>Least-squares affine fit: two 3x3 normal-equation solves (one per output axis).</summary>
    private static double[]? Solve(List<(double X, double Y)> src, List<(double X, double Y)> dst)
    {
        var n = new double[3, 3];
        double[] bu = new double[3], bv = new double[3];
        for (var i = 0; i < src.Count; i++)
        {
            double[] r = [src[i].X, src[i].Y, 1];
            for (var a = 0; a < 3; a++)
            {
                for (var b = 0; b < 3; b++) n[a, b] += r[a] * r[b];
                bu[a] += r[a] * dst[i].X;
                bv[a] += r[a] * dst[i].Y;
            }
        }
        var u = Solve3(n, bu); var v = Solve3(n, bv);
        return u is null || v is null ? null : [u[0], u[1], u[2], v[0], v[1], v[2]];
    }

    private static double[]? Solve3(double[,] a, double[] b)
    {
        double Det(double[,] m) =>
            m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0]) + m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);
        var det = Det(a);
        if (Math.Abs(det) < 1e-9) return null;
        var x = new double[3];
        for (var col = 0; col < 3; col++)
        {
            var m = (double[,])a.Clone();
            for (var row = 0; row < 3; row++) m[row, col] = b[row];
            x[col] = Det(m) / det;
        }
        return x;
    }

    private static (double Max, double Min) SingularValues(double a, double b, double c, double d)
    {
        // Singular values of [[a, b], [c, d]] from the eigenvalues of its Gram matrix.
        double p = a * a + b * b + c * c + d * d;
        double q = Math.Abs(a * d - b * c);
        var root = Math.Sqrt(Math.Max(0, p * p - 4 * q * q));
        return (Math.Sqrt((p + root) / 2), Math.Sqrt(Math.Max(0, (p - root) / 2)));
    }
}
