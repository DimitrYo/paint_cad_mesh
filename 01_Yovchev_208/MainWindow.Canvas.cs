using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace _01_Yovchev_208;

public partial class MainWindow
{
    private readonly List<Point3D> vertices = [];
    private Panel active;
    private Point start;
    private MyShapes original, preview;
    private int vertex = -1;
    private bool resizing;

    private Plane View(object panel) => panel == panelxz ? Plane.XZ : panel == panelyz ? Plane.YZ : Plane.XY;

    private void Redraw()
    {
        panelxz.Invalidate();
        panelyz.Invalidate();
        panelxy.Invalidate();
    }

    private void CancelGesture()
    {
        active = null;
        original = preview = null;
        vertex = -1;
        resizing = false;
        vertices.Clear();
        Redraw();
    }

    internal static Point ModelPoint(Point pixel, float scale, int spacing)
    {
        int Map(int position) => (int)Math.Round(position / scale / spacing, MidpointRounding.AwayFromZero) * spacing;
        return new Point(Map(pixel.X), Map(pixel.Y));
    }

    private Point Position(Point pixel) => ModelPoint(pixel, zoom, snap ? gridSize : 1);

    private Rectangle Grip(MyShapes shape, Plane view)
    {
        var bounds = shape.Bounds(view);
        return new Rectangle((int)Math.Round(bounds.Right * zoom) + 3, (int)Math.Round(bounds.Bottom * zoom) + 3, 8, 8);
    }

    private void Canvas_Paint(object sender, PaintEventArgs e)
    {
        var canvas = (Panel)sender;
        Plane view = View(canvas);
        var g = e.Graphics;
        using var background = drawing.Background.CreateBrush();
        g.FillRectangle(background, canvas.ClientRectangle);
        if (showGrid)
        {
            float step = gridSize * zoom;
            for (float x = 0; x < canvas.Width; x += step) g.DrawLine(Pens.LightGray, x, 0, x, canvas.Height);
            for (float y = 0; y < canvas.Height; y += step) g.DrawLine(Pens.LightGray, 0, y, canvas.Width, y);
        }

        var state = g.Save();
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.ScaleTransform(zoom, zoom);
        foreach (var shape in drawing.Shapes)
        {
            var visible = shape == original && preview != null ? preview : shape;
            visible.Draw(g, view, selected.Contains(shape));
        }
        if (original == null) preview?.Draw(g, view, false);
        g.Restore(state);

        if (selected.Count == 1)
            g.FillRectangle(Brushes.Blue, Grip(preview ?? selected.First(), view));
        TextRenderer.DrawText(g, view.ToString(), Font, new Point(4, 4), Color.DimGray, Color.White);
    }

    private void Canvas_MouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button is not (MouseButtons.Left or MouseButtons.Right)) return;
        if (e.Button == MouseButtons.Right && tool != Tool.Select) { CancelGesture(); return; }

        var canvas = (Panel)sender;
        Plane view = View(canvas);
        start = Position(e.Location);
        if (tool == Tool.Polyline)
        {
            if (e.Clicks == 2)
            {
                if (vertices.Count >= 2) Add(new Polygon { Points = [.. vertices] });
                CancelGesture();
                return;
            }
            var point = Point3D.From(view, start);
            if (vertices.Count >= Drawing.MaxPoints || !point.Valid) return;
            if (vertices.Count == 0 || vertices[^1] != point) vertices.Add(point);
            PreviewLine(point);
            return;
        }

        CancelGesture();
        if (tool == Tool.Select)
        {
            Point hit = ModelPoint(e.Location, zoom, 1);
            resizing = e.Button == MouseButtons.Left && selected.Count == 1 && Grip(selected.First(), view).Contains(e.Location);
            var target = resizing ? selected.First() : drawing.Shapes.FindLast(s => s.Hit(view, hit, zoom));
            selected.Clear();
            if (target != null) selected.Add(target);
            RefreshEditor();
            if (target == null || e.Button != MouseButtons.Left) return;
            original = target;
            if (!resizing && target is Polygon poly) vertex = poly.VertexAt(view, hit, zoom);
        }
        active = canvas;
    }

    private void PreviewLine(Point3D next)
    {
        preview = new Polygon { Points = [.. vertices, next], Line = line, Paint = fill };
        Redraw();
    }

    private void Canvas_MouseMove(object sender, MouseEventArgs e)
    {
        if (tool == Tool.Polyline && vertices.Count > 0)
        {
            PreviewLine(Point3D.From(View(sender), Position(e.Location)));
            return;
        }
        if (active != sender || e.Button != MouseButtons.Left) return;
        UpdatePreview(Position(e.Location));
    }

    private void UpdatePreview(Point end)
    {
        var view = View(active);
        Size delta = new(end.X - start.X, end.Y - start.Y);
        if (delta.IsEmpty) preview = null;
        else if (original == null)
        {
            preview = Solid.Create(tool, view, start, end);
            preview.Line = line;
            preview.Paint = fill;
        }
        else if (resizing)
        {
            var bounds = original.Bounds(view);
            preview = original.Resize(view, bounds, new Point(bounds.Right, bounds.Bottom) + delta);
        }
        else
        {
            if (snap && original is Polygon poly && vertex >= 0)
            {
                Point anchor = poly.Points[vertex].Project(view);
                delta = new Size(end.X - anchor.X, end.Y - anchor.Y);
            }
            preview = original.Move(view, delta, vertex);
        }
        if (preview?.Valid == false) preview = null;
        Redraw();
    }

    private void Canvas_MouseUp(object sender, MouseEventArgs e)
    {
        if (active != sender || e.Button != MouseButtons.Left) return;
        UpdatePreview(Position(e.Location));
        if (preview != null)
        {
            if (original == null) Add(preview);
            else
            {
                drawing.Shapes[drawing.Shapes.IndexOf(original)] = preview;
                selected.Clear();
                selected.Add(preview);
                RefreshEditor(true);
            }
        }
        CancelGesture();
    }

    private void Add(MyShapes shape)
    {
        if (drawing.Shapes.Count >= Drawing.MaxShapes || (shape is Polygon poly &&
            drawing.Shapes.OfType<Polygon>().Sum(p => p.Points.Count) + poly.Points.Count > Drawing.MaxPoints))
        {
            toolStripStatusLabel4.Text = "Drawing limit reached. Save and start a new drawing.";
            return;
        }
        shape.Line = line;
        shape.Paint = fill;
        drawing.Shapes.Add(shape);
        RefreshEditor(true);
    }
}

internal sealed class DrawingPanel : Panel
{
    public DrawingPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
    }
}
