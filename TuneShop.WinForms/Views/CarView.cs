using System.Drawing.Drawing2D;
using TuneShop.Core.Enums;
using TuneShop.Core.Models;
using TuneShop.Core.Parts;

namespace TuneShop.WinForms.Views;

// The car, drawn in code from its side: it takes its paint colour and finish, its wheels, spoiler, body kit
// and ride height from the build, so every cosmetic part can be seen. When something changes the colour
// fades, a shine sweeps over the body and the wheels spin up and slow down again. Nothing is calculated
// here and no picture is needed; it only draws what the build says.
public class CarView : Control
{
    // What the car looks like, taken from the build. Two looks are equal when nothing visible changed.
    private sealed record Look(
        VehicleType Body, Color Paint, PaintFinish Finish, WheelMaterial Rim, double RimRatio,
        SpoilerType Spoiler, BodyKitType Kit, double DropMm);

    private const float WheelRadius = 31f;
    private const float RearWheelX = 92f;
    private const float FrontWheelX = 302f;
    private const float WheelY = 119f;

    private Look? _look;
    private Color _paint = Color.Silver;
    private Color _paintFrom = Color.Silver;
    private Color _paintTo = Color.Silver;
    private double _paintT = 1;
    private double _shine = -1;          // 0..1 while the shine moves across, -1 when it is not running
    private double _spin;                // wheel speed in degrees per second
    private double _angle;
    private DateTime _last;
    private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 16 };

    public CarView()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint |
                 ControlStyles.ResizeRedraw, true);
        _timer.Tick += (_, _) => Step();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _timer.Dispose();
        base.Dispose(disposing);
    }

    // Shows the build; null shows an empty stage.
    public void Show(Build? build)
    {
        if (build == null)
        {
            _look = null;
            Invalidate();
            return;
        }

        Look look = LookOf(build);
        bool first = _look == null;
        bool changed = !first && !look.Equals(_look);
        _look = look;

        if (first)
        {
            _paint = _paintFrom = _paintTo = look.Paint;
            _paintT = 1;
        }
        else if (look.Paint != _paintTo)
        {
            _paintFrom = _paint;
            _paintTo = look.Paint;
            _paintT = 0;
        }

        if (changed)
        {
            _shine = 0;
            _spin = 540;
        }

        Invalidate();
        if (_paintT < 1 || _shine >= 0 || _spin > 0)
        {
            _last = DateTime.Now;
            _timer.Start();
        }
    }

    private static Look LookOf(Build build)
    {
        var paint = build.GetInstalledPart(PartCategory.Paint) as Paint;
        var wheel = build.GetInstalledPart(PartCategory.Wheel) as Wheel;
        var tire = build.GetInstalledPart(PartCategory.Tire) as Tire;
        var spoiler = build.GetInstalledPart(PartCategory.Spoiler) as Spoiler;
        var kit = build.GetInstalledPart(PartCategory.BodyKit) as BodyKit;
        var suspension = build.GetInstalledPart(PartCategory.Suspension) as Suspension;

        // The tire's outside diameter in millimetres tells how big the rim looks inside it.
        double outer = tire != null ? tire.Diameter * 25.4 + 2.0 * tire.Width * tire.AspectRatio / 100 : 630;
        double rimInches = wheel?.Diameter ?? tire?.Diameter ?? 16;
        double ratio = Math.Clamp(rimInches * 25.4 / outer, 0.5, 0.78);

        return new Look(
            build.Vehicle.Type,
            paint != null ? CarColors.Of(paint.Color) : Color.FromArgb(176, 182, 190),
            paint?.Finish ?? PaintFinish.Solid,
            wheel?.Material ?? WheelMaterial.Steel,
            ratio,
            spoiler?.SpoilerType ?? SpoilerType.None,
            kit?.BodyKitType ?? BodyKitType.Stock,
            Convert.ToDouble(suspension?.DropMm ?? 0));
    }

    // One animation step: the colour fade, the shine and the wheel spin. The timer stops when all are done.
    private void Step()
    {
        DateTime now = DateTime.Now;
        double dt = Math.Clamp((now - _last).TotalSeconds, 0, 0.05);
        _last = now;
        bool running = false;

        if (_paintT < 1)
        {
            _paintT = Math.Min(1, _paintT + dt / 0.5);
            double e = _paintT * _paintT * (3 - 2 * _paintT);
            _paint = Mix(_paintFrom, _paintTo, e);
            running |= _paintT < 1;
        }

        if (_shine >= 0)
        {
            _shine += dt / 0.9;
            if (_shine > 1)
                _shine = -1;
            else
                running = true;
        }

        if (_spin > 2)
        {
            _angle += _spin * dt;
            _spin *= Math.Pow(0.1, dt);
            running = true;
        }
        else
        {
            _spin = 0;
        }

        Invalidate();
        if (!running)
            _timer.Stop();
    }

    // ---------------------------------------------------------------- drawing

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        DrawStage(g);
        if (_look == null)
            return;

        // The picture is drawn on a 400 x 200 canvas, scaled to fit and centred.
        float scale = Math.Min(Width / 400f, Height / 200f) * 0.96f;
        g.TranslateTransform((Width - 400 * scale) / 2, (Height - 200 * scale) / 2 + 4 * scale);
        g.ScaleTransform(scale, scale);

        DrawCar(g, _look);
    }

    // A dark stage with a soft light behind the car, like a garage showroom.
    private void DrawStage(Graphics g)
    {
        var bounds = new Rectangle(0, 0, Width, Height);
        if (bounds.Width < 4 || bounds.Height < 4)
            return;

        using (var back = new LinearGradientBrush(bounds, Color.FromArgb(46, 46, 50), Color.FromArgb(28, 28, 31), 90f))
            g.FillRectangle(back, bounds);

        using var glow = new GraphicsPath();
        glow.AddEllipse(Width * 0.1f, Height * 0.15f, Width * 0.8f, Height * 0.9f);
        using var light = new PathGradientBrush(glow)
        {
            CenterColor = Color.FromArgb(90, 255, 140, 0),
            SurroundColors = new[] { Color.FromArgb(0, 255, 140, 0) },
            CenterPoint = new PointF(Width * 0.5f, Height * 0.78f)
        };
        g.FillPath(light, glow);
    }

    private void DrawCar(Graphics g, Look look)
    {
        // Floor ring and shadow.
        using (var ring = new Pen(Color.FromArgb(120, 255, 140, 0), 1.5f))
            g.DrawEllipse(ring, 22, 138, 356, 26);
        using (var shadow = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
        {
            g.FillEllipse(shadow, 48, 143, 304, 14);
            g.FillEllipse(shadow, 70, 145, 260, 10);
        }

        float drop = (float)(look.DropMm * 0.1);
        Color body = _paint;
        Color trim = look.Kit is BodyKitType.Aero or BodyKitType.LowDrag or BodyKitType.WideBody
            ? Color.FromArgb(26, 26, 30)
            : Darker(body, 0.55);

        GraphicsState carState = g.Save();
        g.TranslateTransform(0, drop);

        using GraphicsPath shape = BodyPath(look.Body);
        FillBody(g, shape, body, look.Finish);

        // The wheel wells: dark holes cut into the side.
        GraphicsState clip = g.Save();
        g.SetClip(shape, CombineMode.Intersect);
        using (var well = new SolidBrush(Color.FromArgb(14, 14, 16)))
        {
            g.TranslateTransform(0, -drop);
            g.FillEllipse(well, RearWheelX - WheelRadius - 5, WheelY - WheelRadius - 5, 2 * (WheelRadius + 5), 2 * (WheelRadius + 5));
            g.FillEllipse(well, FrontWheelX - WheelRadius - 5, WheelY - WheelRadius - 5, 2 * (WheelRadius + 5), 2 * (WheelRadius + 5));
        }
        g.Restore(clip);

        DrawGlass(g, look.Body, body);
        DrawKit(g, look, body, trim);
        DrawSpoiler(g, look, body, trim);
        DrawLights(g, look.Body);
        DrawShine(g, shape);
        g.Restore(carState);

        DrawWheel(g, RearWheelX, look);
        DrawWheel(g, FrontWheelX, look);
    }

    // The side of the car, facing right. Street cars are taller with a short tail, race cars are lowest.
    private static GraphicsPath BodyPath(VehicleType type)
    {
        float roofY = type switch { VehicleType.Street => 30, VehicleType.Sport => 40, _ => 46 };
        float roofRear = type switch { VehicleType.Street => 112, VehicleType.Sport => 150, _ => 160 };
        float roofFront = type switch { VehicleType.Street => 238, VehicleType.Sport => 232, _ => 226 };
        float rearTop = type == VehicleType.Street ? 58 : 70;
        float windX = 294;
        float hoodY = type switch { VehicleType.Street => 78, VehicleType.Sport => 76, _ => 80 };

        var p = new GraphicsPath();
        p.AddBezier(30, 114, 22, 110, 20, 98, 23, 90);
        p.AddBezier(23, 90, 27, 82, 38, 78, rearTop, 76);
        p.AddBezier(rearTop, 76, rearTop + 30, 75, roofRear - 26, roofY + 8, roofRear, roofY + 2);
        p.AddBezier(roofRear, roofY + 2, roofRear + 20, roofY - 1, roofFront - 20, roofY - 1, roofFront, roofY + 4);
        p.AddBezier(roofFront, roofY + 4, roofFront + 22, roofY + 10, windX - 26, hoodY - 6, windX, hoodY);
        p.AddBezier(windX, hoodY, 330, hoodY + 4, 366, hoodY + 8, 380, hoodY + 22);
        p.AddBezier(380, hoodY + 22, 384, hoodY + 28, 384, hoodY + 34, 380, 114);
        p.CloseFigure();
        return p;
    }

    private static void FillBody(Graphics g, GraphicsPath shape, Color body, PaintFinish finish)
    {
        RectangleF b = shape.GetBounds();

        // The base: light on top, dark underneath. A matte car has a much flatter gradient.
        bool matte = finish == PaintFinish.Matte;
        using (var brush = new LinearGradientBrush(b, matte ? Lighter(body, 0.06) : Lighter(body, 0.32),
                   matte ? Darker(body, 0.12) : Darker(body, 0.38), 90f))
        {
            var blend = new ColorBlend
            {
                Colors = matte
                    ? new[] { Lighter(body, 0.06), body, Darker(body, 0.12) }
                    : new[] { Lighter(body, 0.32), body, body, Darker(body, 0.38) },
                Positions = matte ? new[] { 0f, 0.5f, 1f } : new[] { 0f, 0.35f, 0.65f, 1f }
            };
            brush.InterpolationColors = blend;
            g.FillPath(brush, shape);
        }

        GraphicsState state = g.Save();
        g.SetClip(shape, CombineMode.Intersect);

        if (finish == PaintFinish.Metallic)
        {
            // Fine flakes, always the same ones so the paint does not flicker.
            var random = new Random(11);
            using var flake = new SolidBrush(Color.FromArgb(85, 255, 255, 255));
            for (int i = 0; i < 140; i++)
            {
                float x = b.X + (float)random.NextDouble() * b.Width;
                float y = b.Y + (float)random.NextDouble() * b.Height;
                float s = 0.6f + (float)random.NextDouble() * 0.9f;
                g.FillEllipse(flake, x, y, s, s);
            }
        }
        else if (finish == PaintFinish.Pearl)
        {
            using var sheen = new LinearGradientBrush(b, Color.FromArgb(70, 255, 255, 255), Color.FromArgb(70, 170, 215, 255), 0f);
            g.FillPath(sheen, shape);
        }

        if (!matte)
        {
            // A soft highlight along the shoulder of the car.
            using var line = new LinearGradientBrush(new RectangleF(b.X, b.Y + 40, b.Width, 26),
                Color.FromArgb(0, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 90f);
            line.InterpolationColors = new ColorBlend
            {
                Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) },
                Positions = new[] { 0f, 0.4f, 1f }
            };
            g.FillRectangle(line, b.X, b.Y + 40, b.Width, 26);
        }

        // A thin dark crease along the side and the door seams.
        using (var crease = new Pen(Color.FromArgb(55, 0, 0, 0), 1f))
        {
            g.DrawBezier(crease, 34, 96, 130, 93, 270, 95, 376, 101);
            g.DrawLine(crease, 150, 74, 150, 108);
            g.DrawLine(crease, 226, 74, 230, 108);
        }

        g.Restore(state);

        using var outline = new Pen(Darker(body, 0.5), 1.2f);
        g.DrawPath(outline, shape);
    }

    private static void DrawGlass(Graphics g, VehicleType type, Color body)
    {
        float roofY = type switch { VehicleType.Street => 30, VehicleType.Sport => 40, _ => 46 };
        float roofRear = type switch { VehicleType.Street => 112, VehicleType.Sport => 150, _ => 160 };
        float roofFront = type switch { VehicleType.Street => 238, VehicleType.Sport => 232, _ => 226 };
        float windX = 294;
        float hoodY = type switch { VehicleType.Street => 78, VehicleType.Sport => 76, _ => 80 };

        using var glass = new GraphicsPath();
        glass.AddBezier(roofRear - 14, 73, roofRear + 2, roofY + 12, roofRear + 8, roofY + 8, roofRear + 20, roofY + 7);
        glass.AddLine(roofRear + 20, roofY + 7, roofFront - 14, roofY + 7);
        glass.AddBezier(roofFront - 14, roofY + 7, roofFront + 4, roofY + 10, windX - 30, hoodY - 9, windX - 22, 73);
        glass.CloseFigure();

        RectangleF b = glass.GetBounds();
        using (var brush = new LinearGradientBrush(b, Color.FromArgb(120, 150, 175), Color.FromArgb(24, 32, 44), 70f))
            g.FillPath(brush, glass);

        GraphicsState state = g.Save();
        g.SetClip(glass, CombineMode.Intersect);
        using (var streak = new SolidBrush(Color.FromArgb(55, 255, 255, 255)))
            g.FillPolygon(streak, new[] { new PointF(b.X + b.Width * 0.18f, b.Bottom), new PointF(b.X + b.Width * 0.3f, b.Y), new PointF(b.X + b.Width * 0.42f, b.Y), new PointF(b.X + b.Width * 0.3f, b.Bottom) });
        g.Restore(state);

        // The pillar between the two side windows, in the colour of the car.
        using var pillar = new Pen(Darker(body, 0.15), 4f);
        float x = (roofRear + roofFront) / 2 + 4;
        g.DrawLine(pillar, x, roofY + 6, x - 2, 74);
        using var frame = new Pen(Color.FromArgb(150, 10, 10, 14), 1f);
        g.DrawPath(frame, glass);
    }

    // Skirts, splitter, diffuser and fender flares: what each body kit adds to the car.
    private static void DrawKit(Graphics g, Look look, Color body, Color trim)
    {
        if (look.Kit == BodyKitType.Stock)
            return;

        using var brush = new SolidBrush(trim);
        float skirt = look.Kit switch { BodyKitType.Street => 3, BodyKitType.LowDrag => 2, BodyKitType.Show => 5, BodyKitType.Aero => 5, _ => 6 };
        g.FillPolygon(brush, new[] { new PointF(112, 109), new PointF(284, 109), new PointF(282, 114 + skirt), new PointF(116, 114 + skirt) });

        if (look.Kit is BodyKitType.Street or BodyKitType.Show)
            g.FillPolygon(brush, new[] { new PointF(362, 112), new PointF(386, 114), new PointF(386, 118), new PointF(364, 117) });

        if (look.Kit is BodyKitType.Aero or BodyKitType.WideBody)
        {
            // A splitter that sticks out in front.
            g.FillPolygon(brush, new[] { new PointF(344, 113), new PointF(394, 116), new PointF(394, 120), new PointF(344, 120) });
        }

        if (look.Kit is BodyKitType.Show or BodyKitType.Aero or BodyKitType.WideBody or BodyKitType.LowDrag)
        {
            // A diffuser under the tail with its fins.
            g.FillPolygon(brush, new[] { new PointF(26, 113), new PointF(66, 113), new PointF(58, 122), new PointF(22, 122) });
            using var fin = new Pen(Color.FromArgb(140, 255, 255, 255), 1f);
            for (int i = 0; i < 4; i++)
                g.DrawLine(fin, 32 + i * 9, 114, 30 + i * 9, 121);
        }

        if (look.Kit == BodyKitType.WideBody)
        {
            // Wide arches over both wheels.
            using var flare = new Pen(Darker(body, 0.25), 6f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var edge = new Pen(trim, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            foreach (float x in new[] { RearWheelX, FrontWheelX })
            {
                g.DrawArc(flare, x - WheelRadius - 9, WheelY - WheelRadius - 9, 2 * (WheelRadius + 9), 2 * (WheelRadius + 9), 192, 156);
                g.DrawArc(edge, x - WheelRadius - 12, WheelY - WheelRadius - 12, 2 * (WheelRadius + 12), 2 * (WheelRadius + 12), 196, 148);
            }
        }
    }

    private static void DrawSpoiler(Graphics g, Look look, Color body, Color trim)
    {
        if (look.Spoiler == SpoilerType.None)
            return;

        Color color = look.Kit is BodyKitType.Aero or BodyKitType.WideBody ? trim : Darker(body, 0.35);
        using var brush = new SolidBrush(color);

        if (look.Spoiler == SpoilerType.Lip)
        {
            g.FillPolygon(brush, new[] { new PointF(23, 87), new PointF(29, 79), new PointF(56, 75), new PointF(57, 78), new PointF(36, 82), new PointF(29, 90) });
            return;
        }

        // A GT wing: two stands and a big blade with an end plate.
        using var stand = new Pen(Color.FromArgb(150, 150, 158), 3.5f);
        g.DrawLine(stand, 40, 79, 40, 56);
        g.DrawLine(stand, 58, 76, 58, 55);
        g.FillPolygon(brush, new[] { new PointF(14, 52), new PointF(76, 47), new PointF(79, 53), new PointF(17, 59) });
        using var plate = new SolidBrush(Color.FromArgb(30, 30, 34));
        g.FillPolygon(plate, new[] { new PointF(68, 42), new PointF(80, 41), new PointF(80, 58), new PointF(70, 58) });
    }

    private static void DrawLights(Graphics g, VehicleType type)
    {
        float hoodY = type switch { VehicleType.Street => 78, VehicleType.Sport => 76, _ => 80 };
        using (var head = new LinearGradientBrush(new RectangleF(362, hoodY + 12, 20, 12), Color.FromArgb(255, 252, 225), Color.FromArgb(200, 215, 235), 0f))
            g.FillPolygon(head, new[] { new PointF(362, hoodY + 15), new PointF(381, hoodY + 18), new PointF(380, hoodY + 25), new PointF(364, hoodY + 23) });
        using (var tail = new SolidBrush(Color.FromArgb(225, 30, 40)))
            g.FillPolygon(tail, new[] { new PointF(24, 88), new PointF(33, 87), new PointF(33, 97), new PointF(23, 96) });
    }

    // A diagonal band of light that sweeps over the body once, after a change.
    private void DrawShine(Graphics g, GraphicsPath shape)
    {
        if (_shine < 0)
            return;

        float x = (float)(-80 + _shine * 520);
        GraphicsState state = g.Save();
        g.SetClip(shape, CombineMode.Intersect);
        var band = new RectangleF(x, 20, 70, 110);
        using (var brush = new LinearGradientBrush(band, Color.Transparent, Color.Transparent, 0f))
        {
            brush.InterpolationColors = new ColorBlend
            {
                Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(150, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) },
                Positions = new[] { 0f, 0.5f, 1f }
            };
            g.TranslateTransform(x + 35, 75);
            g.RotateTransform(-18);
            g.TranslateTransform(-(x + 35), -75);
            g.FillRectangle(brush, band);
        }
        g.Restore(state);
    }

    private void DrawWheel(Graphics g, float cx, Look look)
    {
        float cy = WheelY;
        float rim = WheelRadius * (float)look.RimRatio;

        // Tire.
        using (var tire = new SolidBrush(Color.FromArgb(20, 20, 22)))
            g.FillEllipse(tire, cx - WheelRadius, cy - WheelRadius, 2 * WheelRadius, 2 * WheelRadius);
        using (var wall = new Pen(Color.FromArgb(58, 58, 64), 1f))
        {
            float r = (WheelRadius + rim) / 2 + 1;
            g.DrawEllipse(wall, cx - r, cy - r, 2 * r, 2 * r);
        }

        GraphicsState state = g.Save();
        g.TranslateTransform(cx, cy);
        g.RotateTransform((float)_angle);

        switch (look.Rim)
        {
            case WheelMaterial.Steel:
                using (var disc = new SolidBrush(Color.FromArgb(150, 154, 160)))
                    g.FillEllipse(disc, -rim, -rim, 2 * rim, 2 * rim);
                using (var hole = new SolidBrush(Color.FromArgb(70, 72, 78)))
                {
                    for (int i = 0; i < 6; i++)
                    {
                        double a = i * Math.PI / 3;
                        float x = (float)Math.Cos(a) * rim * 0.62f, y = (float)Math.Sin(a) * rim * 0.62f;
                        g.FillEllipse(hole, x - 1.8f, y - 1.8f, 3.6f, 3.6f);
                    }
                }
                using (var cap = new SolidBrush(Color.FromArgb(110, 114, 120)))
                    g.FillEllipse(cap, -rim * 0.3f, -rim * 0.3f, rim * 0.6f, rim * 0.6f);
                break;

            case WheelMaterial.Alloy:
                DrawSpokes(g, rim, 5, Color.FromArgb(210, 214, 220), Color.FromArgb(205, 208, 214), 4.2f, Color.FromArgb(38, 40, 44));
                break;

            default: // Forged: dark rim with a gold lip and many thin spokes
                DrawSpokes(g, rim, 10, Color.FromArgb(96, 98, 106), Color.FromArgb(205, 168, 84), 1.9f, Color.FromArgb(28, 28, 32));
                break;
        }

        g.Restore(state);
    }

    private static void DrawSpokes(Graphics g, float rim, int count, Color spoke, Color lip, float width, Color gap)
    {
        // Brake disc behind the spokes, then the rim ring and the spokes in front.
        using (var inner = new SolidBrush(gap))
            g.FillEllipse(inner, -rim, -rim, 2 * rim, 2 * rim);
        using (var disc = new SolidBrush(Color.FromArgb(120, 122, 128)))
            g.FillEllipse(disc, -rim * 0.82f, -rim * 0.82f, rim * 1.64f, rim * 1.64f);
        using (var lipPen = new Pen(lip, Math.Max(1.6f, rim * 0.12f)))
            g.DrawEllipse(lipPen, -rim * 0.94f, -rim * 0.94f, rim * 1.88f, rim * 1.88f);
        using (var pen = new Pen(spoke, width) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            for (int i = 0; i < count; i++)
            {
                double a = i * 2 * Math.PI / count;
                g.DrawLine(pen, (float)Math.Cos(a) * rim * 0.18f, (float)Math.Sin(a) * rim * 0.18f,
                    (float)Math.Cos(a) * rim * 0.9f, (float)Math.Sin(a) * rim * 0.9f);
            }
        }
        using (var cap = new SolidBrush(lip))
            g.FillEllipse(cap, -rim * 0.2f, -rim * 0.2f, rim * 0.4f, rim * 0.4f);
    }

    // ---------------------------------------------------------------- colours

    private static Color Mix(Color a, Color b, double t) => Color.FromArgb(
        (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));

    private static Color Lighter(Color c, double amount) => Mix(c, Color.White, amount);

    private static Color Darker(Color c, double amount) => Mix(c, Color.Black, amount);
}

// Turns the colour name of a paint ("Signal Red", "Gece Mavisi") into a colour to draw. The catalog stores
// only the name, so known colour words (English and Turkish) are looked for; any other name gets its own
// stable colour made from the name, so every paint still looks different.
public static class CarColors
{
    private static readonly (string[] Words, Color Color)[] Known =
    {
        (new[] { "red", "kırmızı", "kirmizi", "bordo" }, Color.FromArgb(200, 28, 40)),
        (new[] { "blue", "mavi", "lacivert" }, Color.FromArgb(32, 92, 190)),
        (new[] { "white", "beyaz" }, Color.FromArgb(238, 240, 244)),
        (new[] { "black", "siyah" }, Color.FromArgb(30, 30, 34)),
        (new[] { "silver", "gümüş", "gumus" }, Color.FromArgb(188, 194, 200)),
        (new[] { "grey", "gray", "gri", "slate" }, Color.FromArgb(104, 112, 122)),
        (new[] { "green", "yeşil", "yesil" }, Color.FromArgb(30, 138, 84)),
        (new[] { "yellow", "sarı", "sari" }, Color.FromArgb(240, 200, 30)),
        (new[] { "orange", "turuncu" }, Color.FromArgb(245, 124, 22)),
        (new[] { "purple", "mor" }, Color.FromArgb(112, 62, 162)),
        (new[] { "brown", "kahve" }, Color.FromArgb(112, 72, 46)),
        (new[] { "pink", "pembe" }, Color.FromArgb(232, 110, 160)),
        (new[] { "gold", "altın", "altin" }, Color.FromArgb(202, 162, 52)),
    };

    public static Color Of(string name)
    {
        string lower = name.ToLowerInvariant();
        foreach ((string[] words, Color color) in Known)
        {
            if (words.Any(lower.Contains))
                return color;
        }

        // No known word: a stable colour from the name.
        int hash = 17;
        foreach (char c in lower)
            hash = hash * 31 + c;
        double hue = Math.Abs(hash % 360);
        return FromHsl(hue, 0.62, 0.45);
    }

    private static Color FromHsl(double h, double s, double l)
    {
        double c = (1 - Math.Abs(2 * l - 1)) * s;
        double x = c * (1 - Math.Abs(h / 60 % 2 - 1));
        double m = l - c / 2;
        (double r, double g, double b) = h switch
        {
            < 60 => (c, x, 0.0),
            < 120 => (x, c, 0.0),
            < 180 => (0.0, c, x),
            < 240 => (0.0, x, c),
            < 300 => (x, 0.0, c),
            _ => (c, 0.0, x)
        };
        return Color.FromArgb((int)((r + m) * 255), (int)((g + m) * 255), (int)((b + m) * 255));
    }
}
