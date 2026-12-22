using System.Drawing.Drawing2D;
using TuneShop.Core.Enums;

namespace TuneShop.WinForms;

public enum IconKind
{
    // The same names as PartCategory, so a part type finds its icon by name.
    Engine, Turbo, Intercooler, Intake, Exhaust, EcuSoftware, Transmission, Suspension, Brake, Wheel, Tire,
    WeightReduction, Spoiler, BodyKit, Paint,
    // The menu.
    Customers, Vehicles, Catalog, Workshop, Orders, Dashboard, Calendar
}

// Simple line icons drawn in code on a 24x24 grid, so they stay sharp at any size and take any colour
// (grey normally, orange when a part is modified). No image files are needed.
public static class Icons
{
    public static IconKind Of(PartCategory category) => Enum.Parse<IconKind>(category.ToString());

    private static readonly Dictionary<(IconKind, int, int), Bitmap> Cache = new Dictionary<(IconKind, int, int), Bitmap>();

    // The same icon is asked for many times (every repaint of a list), so each is drawn once.
    public static Bitmap Get(IconKind kind, int size, Color color)
    {
        var key = (kind, size, color.ToArgb());
        if (!Cache.TryGetValue(key, out Bitmap? bitmap))
        {
            bitmap = Render(kind, size, color);
            Cache[key] = bitmap;
        }
        return bitmap;
    }

    public static Bitmap Render(IconKind kind, int size, Color color)
    {
        var bitmap = new Bitmap(size, size);
        using Graphics g = Graphics.FromImage(bitmap);
        Draw(g, kind, new Rectangle(0, 0, size, size), color);
        return bitmap;
    }

    public static void Draw(Graphics g, IconKind kind, Rectangle bounds, Color color)
    {
        GraphicsState saved = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TranslateTransform(bounds.X, bounds.Y);
        g.ScaleTransform(bounds.Width / 24f, bounds.Height / 24f);

        using var pen = new Pen(color, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var fill = new SolidBrush(color);

        switch (kind)
        {
            case IconKind.Engine:
                Rect(g, pen, 5, 10, 14, 8);
                Poly(g, pen, false, 8, 10, 8, 7, 14, 7, 14, 10);
                Line(g, pen, 5, 14, 2, 14);
                Line(g, pen, 19, 14, 22, 14);
                Line(g, pen, 9, 14, 15, 14);
                break;

            case IconKind.Turbo:
                Circle(g, pen, 11, 13, 7);
                Circle(g, pen, 11, 13, 3);
                Line(g, pen, 11, 6, 11, 2.5f);
                Line(g, pen, 18, 13, 22, 13);
                break;

            case IconKind.Intercooler:
                Rect(g, pen, 5, 5, 14, 14);
                Line(g, pen, 9, 8, 9, 16);
                Line(g, pen, 12, 8, 12, 16);
                Line(g, pen, 15, 8, 15, 16);
                Line(g, pen, 2, 9, 5, 9);
                Line(g, pen, 19, 15, 22, 15);
                break;

            case IconKind.Intake:
                g.DrawEllipse(pen, 5, 5, 14, 6);
                Line(g, pen, 5, 8, 5, 16);
                Line(g, pen, 19, 8, 19, 16);
                g.DrawArc(pen, 5, 13, 14, 6, 0, 180);
                Line(g, pen, 12, 19, 12, 22);
                break;

            case IconKind.Exhaust:
                g.DrawEllipse(pen, 8, 8, 11, 8);
                Line(g, pen, 2, 12, 8, 12);
                Line(g, pen, 19, 12, 21.5f, 12);
                fill.Color = Color.FromArgb(160, color);
                g.FillEllipse(fill, 20, 6, 3, 3);
                g.FillEllipse(fill, 17.5f, 3.5f, 2.2f, 2.2f);
                break;

            case IconKind.EcuSoftware:
                Rect(g, pen, 6, 6, 12, 12);
                Rect(g, pen, 9.5f, 9.5f, 5, 5);
                foreach (float p in new[] { 9f, 12f, 15f })
                {
                    Line(g, pen, p, 6, p, 3);
                    Line(g, pen, p, 18, p, 21);
                    Line(g, pen, 6, p, 3, p);
                    Line(g, pen, 18, p, 21, p);
                }
                break;

            case IconKind.Transmission:
                Circle(g, pen, 12, 12, 3);
                Circle(g, pen, 12, 12, 6.5f);
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    Line(g, pen, 12 + (float)Math.Cos(a) * 6.5f, 12 + (float)Math.Sin(a) * 6.5f,
                        12 + (float)Math.Cos(a) * 9f, 12 + (float)Math.Sin(a) * 9f);
                }
                break;

            case IconKind.Suspension:
                Line(g, pen, 12, 2.5f, 12, 5);
                Poly(g, pen, false, 12, 5, 7.5f, 7, 16.5f, 9.5f, 7.5f, 12, 16.5f, 14.5f, 7.5f, 17, 12, 19);
                Line(g, pen, 12, 19, 12, 21.5f);
                break;

            case IconKind.Brake:
                Circle(g, pen, 11, 12, 8);
                Circle(g, pen, 11, 12, 2.5f);
                foreach ((float x, float y) in new[] { (11f, 6.5f), (16.5f, 12f), (11f, 17.5f), (5.5f, 12f) })
                    g.FillEllipse(fill, x - 0.9f, y - 0.9f, 1.8f, 1.8f);
                Rect(g, pen, 18, 8, 4, 8);
                break;

            case IconKind.Wheel:
                Circle(g, pen, 12, 12, 9);
                Circle(g, pen, 12, 12, 2);
                for (int i = 0; i < 5; i++)
                {
                    double a = -Math.PI / 2 + i * 2 * Math.PI / 5;
                    Line(g, pen, 12 + (float)Math.Cos(a) * 2, 12 + (float)Math.Sin(a) * 2,
                        12 + (float)Math.Cos(a) * 9, 12 + (float)Math.Sin(a) * 9);
                }
                break;

            case IconKind.Tire:
                Circle(g, pen, 12, 12, 9.5f);
                Circle(g, pen, 12, 12, 5);
                for (int i = 0; i < 12; i++)
                {
                    double a = i * Math.PI / 6;
                    Line(g, pen, 12 + (float)Math.Cos(a) * 7.2f, 12 + (float)Math.Sin(a) * 7.2f,
                        12 + (float)Math.Cos(a) * 9.5f, 12 + (float)Math.Sin(a) * 9.5f);
                }
                break;

            case IconKind.WeightReduction:
                Circle(g, pen, 12, 6.5f, 2.6f);
                Poly(g, pen, true, 8.5f, 9.5f, 15.5f, 9.5f, 20, 20, 4, 20);
                Line(g, pen, 9.5f, 15, 14.5f, 15);
                break;

            case IconKind.Spoiler:
                Poly(g, pen, true, 2.5f, 8.5f, 21.5f, 6, 21.5f, 9.5f, 2.5f, 12);
                Line(g, pen, 7, 11.5f, 7, 19);
                Line(g, pen, 17, 9.5f, 17, 19);
                Line(g, pen, 4, 19, 20, 19);
                break;

            case IconKind.BodyKit:
            case IconKind.Vehicles:
                Poly(g, pen, true, 2.5f, 16.5f, 2.5f, 13, 6.5f, 11.5f, 9.5f, 7.5f, 15.5f, 7.5f, 18.5f, 11.5f, 21.5f, 13, 21.5f, 16.5f);
                Circle(g, pen, 7.5f, 16.5f, 2.3f);
                Circle(g, pen, 16.5f, 16.5f, 2.3f);
                break;

            case IconKind.Paint:
                using (var drop = new GraphicsPath())
                {
                    drop.AddBezier(12, 2.5f, 12, 2.5f, 5, 10.5f, 5, 15);
                    drop.AddArc(5, 8, 14, 14, 180, -180);
                    drop.AddBezier(19, 15, 19, 10.5f, 12, 2.5f, 12, 2.5f);
                    g.DrawPath(pen, drop);
                }
                g.DrawArc(pen, 8.2f, 12.5f, 6, 6, 110, 90);
                break;

            case IconKind.Customers:
                Circle(g, pen, 12, 8, 3.6f);
                g.DrawArc(pen, 5, 14, 14, 14, 200, 140);
                break;

            case IconKind.Catalog:
                Poly(g, pen, true, 12, 2.5f, 20, 7, 20, 17, 12, 21.5f, 4, 17, 4, 7);
                Poly(g, pen, false, 4, 7, 12, 11.5f, 20, 7);
                Line(g, pen, 12, 11.5f, 12, 21.5f);
                break;

            case IconKind.Workshop:
                g.DrawArc(pen, 11, 2.5f, 9, 9, 150, 280);
                Line(g, pen, 13, 10, 4.5f, 18.5f);
                Line(g, pen, 6, 20, 3.5f, 20.5f);
                break;

            // A clipboard with a few lines of text.
            case IconKind.Orders:
                Rect(g, pen, 5, 4.5f, 14, 17);
                Rect(g, pen, 9, 2.5f, 6, 4);
                Line(g, pen, 8.5f, 11, 15.5f, 11);
                Line(g, pen, 8.5f, 14.5f, 15.5f, 14.5f);
                Line(g, pen, 8.5f, 18, 12.5f, 18);
                break;

            // A wall calendar with two rings and a few days.
            case IconKind.Calendar:
                Rect(g, pen, 3.5f, 5, 17, 16);
                Line(g, pen, 3.5f, 10, 20.5f, 10);
                Line(g, pen, 8, 3, 8, 7);
                Line(g, pen, 16, 3, 16, 7);
                foreach (float x in new[] { 8f, 12f, 16f })
                    foreach (float y in new[] { 13.5f, 17.5f })
                        g.FillEllipse(fill, x - 1, y - 1, 2, 2);
                break;

            // Three bars standing on a line.
            case IconKind.Dashboard:
                Line(g, pen, 3, 21, 21, 21);
                Rect(g, pen, 5, 12, 3.5f, 9);
                Rect(g, pen, 10.25f, 4, 3.5f, 17);
                Rect(g, pen, 15.5f, 8.5f, 3.5f, 12.5f);
                break;
        }

        g.Restore(saved);
    }

    private static void Line(Graphics g, Pen pen, float x1, float y1, float x2, float y2) => g.DrawLine(pen, x1, y1, x2, y2);

    private static void Rect(Graphics g, Pen pen, float x, float y, float w, float h)
    {
        using var path = new GraphicsPath();
        float r = Math.Min(1.6f, Math.Min(w, h) / 3);
        path.AddArc(x, y, 2 * r, 2 * r, 180, 90);
        path.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
        path.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90);
        path.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
        path.CloseFigure();
        g.DrawPath(pen, path);
    }

    private static void Circle(Graphics g, Pen pen, float cx, float cy, float r) => g.DrawEllipse(pen, cx - r, cy - r, 2 * r, 2 * r);

    private static void Poly(Graphics g, Pen pen, bool close, params float[] points)
    {
        var p = new PointF[points.Length / 2];
        for (int i = 0; i < p.Length; i++)
            p[i] = new PointF(points[2 * i], points[2 * i + 1]);
        if (close)
            g.DrawPolygon(pen, p);
        else
            g.DrawLines(pen, p);
    }
}
