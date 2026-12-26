using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text.Json.Serialization;

namespace _01_Yovchev_208;

internal enum Plane { XZ, YZ, XY }
internal enum Tool { Select, Polyline, Cylinder, Sphere }

public sealed record Point3D
{
    public const int Limit = 100_000;
    public int X { get; set; }
    public int Y { get; set; }
    public int Z { get; set; }

    public Point3D(int x, int y, int z) => (X, Y, Z) = (x, y, z);

    internal bool Valid => X is >= -Limit and <= Limit && Y is >= -Limit and <= Limit && Z is >= -Limit and <= Limit;

    internal Point Project(Plane view) => view switch
    {
        Plane.XZ => new(X, Z),
        Plane.YZ => new(Y, Z),
        _ => new(X, Y)
    };

    // Initially mirror the horizontal coordinate onto the hidden axis, as in the original editor.
    internal static Point3D From(Plane view, Point p) => new Point3D(p.X, p.X, p.X).With(view, p);

    internal Point3D With(Plane view, Point p) => view switch
    {
        Plane.XZ => this with { X = p.X, Z = p.Y },
        Plane.YZ => this with { Y = p.X, Z = p.Y },
        _ => this with { X = p.X, Y = p.Y }
    };
}

public sealed record Stroke(int Argb, float Width, DashStyle Dash)
{
    internal static Stroke Default { get; } = new(Color.LawnGreen.ToArgb(), 2, DashStyle.Solid);
    internal bool Valid => Width is >= 1 and <= 7 && Dash is >= DashStyle.Solid and <= DashStyle.DashDot
        && Color.FromArgb(Argb).A == 255;
    internal Pen CreatePen() => new(Color.FromArgb(Argb), Width) { DashStyle = Dash };
}

public enum FillKind { Solid, Gradient, Hatch }

public sealed record Fill(int Argb, FillKind Kind = FillKind.Solid, int SecondArgb = 0, HatchStyle Hatch = default)
{
    internal static Fill Default { get; } = new(Color.LightBlue.ToArgb());
    internal bool Valid => Enum.IsDefined(Kind) && Enum.IsDefined(Hatch) && Color.FromArgb(Argb).A == 255;

    internal static Fill From(Brush brush) => brush switch
    {
        SolidBrush solid => new(solid.Color.ToArgb()),
        LinearGradientBrush gradient => new(gradient.LinearColors[0].ToArgb(), FillKind.Gradient, gradient.LinearColors[1].ToArgb()),
        HatchBrush hatch => new(hatch.ForegroundColor.ToArgb(), FillKind.Hatch, hatch.BackgroundColor.ToArgb(), hatch.HatchStyle),
        _ => throw new ArgumentException("Unsupported brush.")
    };

    internal Brush CreateBrush() => Kind switch
    {
        FillKind.Gradient => new LinearGradientBrush(Point.Empty, new Point(300, 300), Color.FromArgb(Argb), Color.FromArgb(SecondArgb)),
        FillKind.Hatch => new HatchBrush(Hatch, Color.FromArgb(Argb), Color.FromArgb(SecondArgb)),
        _ => new SolidBrush(Color.FromArgb(Argb))
    };
}

[JsonDerivedType(typeof(Polygon), "polyline")]
[JsonDerivedType(typeof(Cylinder), "cylinder")]
[JsonDerivedType(typeof(Sphere), "sphere")]
public abstract class MyShapes
{
    public Stroke Line { get; set; } = Stroke.Default;
    public Fill Paint { get; set; } = Fill.Default;
    internal abstract bool Valid { get; }
    internal abstract GraphicsPath Path(Plane view);
    internal abstract MyShapes Move(Plane view, Size delta, int vertex);
    internal abstract MyShapes Resize(Plane view, Rectangle bounds, Point end);

    internal Rectangle Bounds(Plane view)
    {
        using var path = Path(view);
        return Rectangle.Round(path.GetBounds());
    }

    internal bool Hit(Plane view, Point point, float zoom)
    {
        using var path = Path(view);
        using var outline = new Pen(Color.Black, Math.Max(Line.Width, 8 / zoom));
        return (this is Solid && path.IsVisible(point)) || path.IsOutlineVisible(point, outline)
            || (this is Polygon poly && poly.VertexAt(view, point, zoom) >= 0);
    }

    internal void Draw(Graphics graphics, Plane view, bool selected)
    {
        using var pen = Line.CreatePen();
        using var brush = Paint.CreateBrush();
        using var path = Path(view);
        if (selected) pen.Color = Color.Blue;
        if (this is Solid) graphics.FillPath(brush, path);
        graphics.DrawPath(pen, path);
        if (this is Polygon poly)
        {
            foreach (var vertex in poly.Points)
            {
                Point p = vertex.Project(view);
                graphics.FillEllipse(brush, p.X - 3, p.Y - 3, 6, 6);
                graphics.DrawEllipse(pen, p.X - 3, p.Y - 3, 6, 6);
            }
        }
    }
}

// The original editor called an open polyline a Polygon.
public sealed class Polygon : MyShapes
{
    public required List<Point3D> Points { get; set; }
    internal override bool Valid => Points is { Count: >= 1 and <= Drawing.MaxPoints } && Points.All(p => p?.Valid == true);

    internal override GraphicsPath Path(Plane view)
    {
        var path = new GraphicsPath();
        // Legacy drawings can contain single-vertex polylines.
        if (Points.Count == 1) path.AddLine(Points[0].Project(view), Points[0].Project(view));
        else path.AddLines(Points.Select(p => p.Project(view)).ToArray());
        return path;
    }

    internal int VertexAt(Plane view, Point point, float zoom) => Points.FindLastIndex(p =>
    {
        var pos = p.Project(view);
        float tolerance = Math.Max(3, 5 / zoom);
        return Math.Abs(pos.X - point.X) <= tolerance && Math.Abs(pos.Y - point.Y) <= tolerance;
    });

    internal override MyShapes Move(Plane view, Size delta, int vertex)
    {
        var copy = (Polygon)MemberwiseClone();
        copy.Points = Points.Select((p, i) => vertex < 0 || i == vertex ? p.With(view, p.Project(view) + delta) : p).ToList();
        return copy;
    }

    internal override MyShapes Resize(Plane view, Rectangle bounds, Point end)
    {
        static int Scale(int value, int origin, int length, int target) =>
            length == 0 ? value : origin + (int)Math.Round((value - origin) * (double)(target - origin) / length);

        var copy = (Polygon)MemberwiseClone();
        copy.Points = Points.Select(p =>
        {
            Point v = p.Project(view);
            return p.With(view, new Point(Scale(v.X, bounds.Left, bounds.Width, end.X),
                                          Scale(v.Y, bounds.Top, bounds.Height, end.Y)));
        }).ToList();
        return copy;
    }
}

public abstract class Solid : MyShapes
{
    public required Point3D center { get; set; }
    public required int radius { get; set; }
    internal override bool Valid => center?.Valid == true && radius is > 0 and <= Point3D.Limit;

    internal static Solid Create(Tool tool, Plane view, Point start, Point end)
    {
        int width = Math.Abs(end.X - start.X);
        int height = Math.Abs(end.Y - start.Y);
        int radius = width / 2;
        if (tool == Tool.Cylinder && view != Plane.XY)
        {
            var bottom = new Point(Math.Min(start.X, end.X) + radius, Math.Max(start.Y, end.Y));
            return new Cylinder { center = Point3D.From(view, bottom), radius = radius, height = height };
        }

        radius = Math.Max(width, height) / 2;
        Point mid = new(start.X + Math.Sign(end.X - start.X) * radius, start.Y + Math.Sign(end.Y - start.Y) * radius);
        var center = Point3D.From(view, mid);
        return tool == Tool.Sphere ? new Sphere { center = center, radius = radius }
            : new Cylinder { center = center with { Z = Math.Max(center.X, 2 * radius) }, radius = radius, height = 2 * radius };
    }

    internal override GraphicsPath Path(Plane view)
    {
        var path = new GraphicsPath();
        Point p = center.Project(view);
        if (this is Cylinder cylinder && view != Plane.XY)
            path.AddRectangle(new Rectangle(p.X - radius, p.Y - cylinder.height, 2 * radius, cylinder.height));
        else
            path.AddEllipse(p.X - radius, p.Y - radius, 2 * radius, 2 * radius);
        return path;
    }

    internal override MyShapes Move(Plane view, Size delta, int vertex)
    {
        var copy = (Solid)MemberwiseClone();
        copy.center = center.With(view, center.Project(view) + delta);
        return copy;
    }

    internal override MyShapes Resize(Plane view, Rectangle bounds, Point end)
    {
        var copy = Create(this is Cylinder ? Tool.Cylinder : Tool.Sphere, view, bounds.Location, end);
        copy.center = center.With(view, copy.center.Project(view));
        if (copy is Cylinder cylinder && view == Plane.XY) cylinder.height = ((Cylinder)this).height;
        copy.Line = Line;
        copy.Paint = Paint;
        return copy;
    }
}

public sealed class Cylinder : Solid
{
    public required int height { get; set; }
    internal override bool Valid => base.Valid && height is > 0 and <= Point3D.Limit;
}

public sealed class Sphere : Solid { }
