using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace CodexStartup
{
    /// <summary>
    /// A time-driven drawing, shared by the splash window and offline previews.
    /// TimeSeconds is absolute elapsed time, with no wall-clock or random state.
    /// </summary>
    public sealed class SplashVisual : FrameworkElement
    {
        private double timeSeconds;
        private bool reducedMotion;
        private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
        private static readonly CultureInfo Chinese = CultureInfo.GetCultureInfo("zh-CN");
        private static readonly Typeface WordmarkFace = new Typeface(
            new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private static readonly Typeface ChineseFace = new Typeface(
            new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        private static readonly Point[] Chevron = new Point[]
        {
            new Point(279.5, 107.5), new Point(301.5, 127.5), new Point(279.5, 147.5)
        };
        private static readonly Point[] CursorStroke = new Point[]
        {
            new Point(316.5, 147.5), new Point(342.5, 147.5)
        };

        public SplashVisual()
        {
            Width = 620;
            Height = 380;
            SnapsToDevicePixels = false;
            Focusable = false;
            IsHitTestVisible = false;
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        }

        public double TimeSeconds
        {
            get { return timeSeconds; }
            set
            {
                timeSeconds = Double.IsNaN(value) || Double.IsInfinity(value) ? 0 : Math.Max(0, value);
                InvalidateVisual();
            }
        }

        public bool ReducedMotion
        {
            get { return reducedMotion; }
            set { reducedMotion = value; InvalidateVisual(); }
        }

        protected override void OnRender(DrawingContext dc)
        {
            base.OnRender(dc);
            double t = TimeSeconds;
            double exitOpacity = 1 - SmoothBetween(2.22, 2.40, t);
            if (exitOpacity <= 0) return;

            Rect panel = new Rect(0.5, 0.5, 619, 379);
            dc.PushOpacity(exitOpacity);
            dc.PushClip(new RectangleGeometry(panel, 24, 24));

            // Deep ink has a little blue in its upper half, kept clear of the type.
            LinearGradientBrush background = new LinearGradientBrush();
            background.StartPoint = new Point(0.1, 0);
            background.EndPoint = new Point(0.85, 1);
            background.GradientStops.Add(new GradientStop(Color.FromRgb(24, 32, 44), 0));
            background.GradientStops.Add(new GradientStop(Color.FromRgb(16, 21, 30), 0.56));
            background.GradientStops.Add(new GradientStop(Color.FromRgb(12, 17, 24), 1));
            dc.DrawRectangle(background, null, panel);

            double arrival = ReducedMotion ? 1 : SmoothBetween(0.1, 1.2, t);
            RadialGradientBrush ambient = Radial(Color.FromArgb(39, 83, 134, 182));
            dc.DrawEllipse(ambient, null, new Point(310, 111), 270, 205);
            dc.PushOpacity(0.55 + 0.45 * arrival);
            dc.DrawEllipse(Radial(Color.FromArgb(29, 116, 163, 209)), null,
                new Point(310, 126), 115, 86);
            dc.Pop();

            if (!ReducedMotion && t < 1.05) DrawConvergingPoints(dc, t);

            double chevronProgress = ReducedMotion ? 1 : SmoothBetween(0.24, 0.96, t);
            double cursorProgress = ReducedMotion ? 1 : SmoothBetween(0.65, 1.13, t);
            double iconOpacity = ReducedMotion ? 1 : SmoothBetween(0.18, 0.57, t);
            dc.PushOpacity(iconOpacity);
            DrawTrace(dc, Chevron, chevronProgress);
            DrawTrace(dc, CursorStroke, cursorProgress);
            dc.Pop();

            double nameReveal = ReducedMotion ? 1 : SmoothBetween(0.63, 1.15, t);
            dc.PushOpacity(nameReveal);
            DrawCenteredText(dc, "Codex", WordmarkFace, English, 54,
                Color.FromRgb(239, 245, 252), 179 + 7 * (1 - nameReveal));
            dc.Pop();

            double subtitleReveal = ReducedMotion ? 1 : SmoothBetween(0.96, 1.40, t);
            dc.PushOpacity(subtitleReveal);
            DrawCenteredText(dc, "让想法开始运行", ChineseFace, Chinese, 15,
                Color.FromRgb(168, 181, 199), 260);
            dc.Pop();

            FormattedText skip = new FormattedText("Esc  跳过", Chinese, FlowDirection.LeftToRight,
                ChineseFace, 11, Solid(Color.FromRgb(155, 167, 185)), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.PushOpacity(ReducedMotion ? 1 : 0.75 + 0.25 * SmoothBetween(0, 0.25, t));
            dc.DrawText(skip, new Point(590 - skip.WidthIncludingTrailingWhitespace, 340));
            dc.Pop();

            dc.Pop(); // Rounded panel clip.

            LinearGradientBrush border = new LinearGradientBrush();
            border.StartPoint = new Point(0.2, 0);
            border.EndPoint = new Point(0.8, 1);
            border.GradientStops.Add(new GradientStop(Color.FromArgb(175, 65, 80, 101), 0));
            border.GradientStops.Add(new GradientStop(Color.FromArgb(100, 45, 57, 75), 0.5));
            border.GradientStops.Add(new GradientStop(Color.FromArgb(135, 52, 65, 82), 1));
            dc.DrawRoundedRectangle(null, new Pen(border, 1), panel, 24, 24);
            dc.Pop(); // End fade.
        }

        private static void DrawConvergingPoints(DrawingContext dc, double t)
        {
            // A fixed sequence makes preview frames identical to the live animation.
            // Each point ends on the terminal strokes, giving the motion a destination.
            for (int i = 0; i < 24; i++)
            {
                double angle = i * 2.399963229728653;
                double radius = 125 + (i % 5) * 20;
                Point from = new Point(310 + Math.Cos(angle) * radius,
                    132 + Math.Sin(angle) * radius * 0.45);
                Point to;
                if (i % 4 == 0)
                    to = Lerp(CursorStroke[0], CursorStroke[1], (i / 4) / 5.0);
                else if (i % 2 == 0)
                    to = Lerp(Chevron[0], Chevron[1], (i % 11) / 10.0);
                else
                    to = Lerp(Chevron[1], Chevron[2], (i % 11) / 10.0);

                double delay = (i % 6) * 0.024;
                double progress = SmoothBetween(delay, 0.76 + delay, t);
                double alpha = (0.33 + (i % 3) * 0.1) *
                    (1 - SmoothBetween(0.58 + delay, 0.88 + delay, t));
                if (alpha <= 0) continue;

                Point at = Lerp(from, to, progress);
                // A slight curved approach avoids straight-line starfield motion.
                double curve = Math.Sin(progress * Math.PI) * 10;
                at.X += Math.Sin(angle) * curve;
                at.Y -= Math.Cos(angle) * curve;
                Vector trail = to - from;
                if (trail.Length > 0) trail.Normalize();
                trail *= 3.5 * (1 - progress);

                dc.PushOpacity(alpha);
                dc.DrawLine(new Pen(Solid(Color.FromRgb(129, 159, 192)), 1), at - trail, at);
                double dotRadius = i % 5 == 0 ? 1.5 : 1;
                dc.DrawEllipse(Solid(Color.FromRgb(177, 201, 226)), null, at, dotRadius, dotRadius);
                dc.Pop();
            }
        }

        private static void DrawTrace(DrawingContext dc, Point[] points, double progress)
        {
            if (progress <= 0) return;
            StreamGeometry path = PartialPolyline(points, progress);
            dc.PushOpacity(0.035);
            dc.DrawGeometry(null, RoundPen(Color.FromRgb(151, 198, 240), 17), path);
            dc.Pop();
            dc.PushOpacity(0.10);
            dc.DrawGeometry(null, RoundPen(Color.FromRgb(153, 194, 231), 9), path);
            dc.Pop();
            dc.DrawGeometry(null, RoundPen(Color.FromRgb(224, 237, 250), 4.5), path);
        }

        private static StreamGeometry PartialPolyline(Point[] points, double progress)
        {
            double length = 0;
            for (int i = 1; i < points.Length; i++) length += (points[i] - points[i - 1]).Length;
            double remaining = length * Clamp(progress);
            StreamGeometry geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(points[0], false, false);
                for (int i = 1; i < points.Length && remaining > 0; i++)
                {
                    double segment = (points[i] - points[i - 1]).Length;
                    context.LineTo(Lerp(points[i - 1], points[i], Math.Min(1, remaining / segment)), true, false);
                    remaining -= segment;
                }
            }
            geometry.Freeze();
            return geometry;
        }

        private static void DrawCenteredText(DrawingContext dc, string value, Typeface typeface,
            CultureInfo culture, double size, Color color, double top)
        {
            FormattedText text = new FormattedText(value, culture, FlowDirection.LeftToRight,
                typeface, size, Solid(color), 1.0);
            dc.DrawText(text, new Point((620 - text.WidthIncludingTrailingWhitespace) / 2, top));
        }

        private static Pen RoundPen(Color color, double width)
        {
            Pen pen = new Pen(Solid(color), width);
            pen.StartLineCap = PenLineCap.Round;
            pen.EndLineCap = PenLineCap.Round;
            pen.LineJoin = PenLineJoin.Round;
            pen.Freeze();
            return pen;
        }

        private static SolidColorBrush Solid(Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static RadialGradientBrush Radial(Color color)
        {
            RadialGradientBrush brush = new RadialGradientBrush();
            brush.GradientStops.Add(new GradientStop(color, 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(color.A * 0.35), color.R, color.G, color.B), 0.55));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1));
            brush.Freeze();
            return brush;
        }

        private static Point Lerp(Point a, Point b, double amount)
        {
            return new Point(a.X + (b.X - a.X) * amount, a.Y + (b.Y - a.Y) * amount);
        }

        private static double SmoothBetween(double start, double end, double value)
        {
            double x = Clamp((value - start) / (end - start));
            return x * x * (3 - 2 * x);
        }

        private static double Clamp(double value)
        {
            return Math.Max(0, Math.Min(1, value));
        }
    }
}
