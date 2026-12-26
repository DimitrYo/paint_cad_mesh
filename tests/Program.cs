using System.Drawing.Drawing2D;
using System.Reflection;
using _01_Yovchev_208;

internal static class Program
{
    [STAThread]
    private static int Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();
        Action[] tests = [Projection, Resizing, Polyline, Snap, Confirm, RoundTrip, Legacy, Example, BadInput, LockedFile, Dialogs, Editor];
        int failed = 0;
        foreach (var test in tests)
        {
            try { test(); Console.WriteLine($"PASS {test.Method.Name}"); }
            catch (Exception ex) { Console.Error.WriteLine($"FAIL {test.Method.Name} {ex}"); failed++; }
        }
        return failed;
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void Projection()
    {
        foreach (Plane plane in Enum.GetValues<Plane>())
        {
            var p = new Point(40, 80);
            Check(Point3D.From(plane, p).Project(plane) == p, $"round trip {plane}");
            foreach (var tool in new[] { Tool.Cylinder, Tool.Sphere })
            {
                var solid = Solid.Create(tool, plane, new Point(100, 100), new Point(40, 40));
                Check(solid.Valid && solid.Hit(plane, new Point(70, 70), 1), "reverse drag");
                Check(!solid.Hit(plane, new Point(10, 10), 1), "outside");
                Check(!Solid.Create(tool, plane, p, p).Valid, "zero-size solid");
            }
        }
    }

    private static Cylinder Sample() => new() { center = new(60, 120, 160), radius = 25, height = 80 };

    private static void Resizing()
    {
        var c = Sample();
        var resized = (Cylinder)c.Resize(Plane.YZ, c.Bounds(Plane.YZ), new Point(175, 190));
        Check(resized.center == new Point3D(60, 135, 190) && resized.height == 110, "YZ dimensions");
        var xy = (Cylinder)c.Resize(Plane.XY, c.Bounds(Plane.XY), new Point(115, 175));
        Check(xy.center.Z == 160 && xy.height == 80 && xy.radius == 40, "XY must keep height and Z");
        Check(c.center == new Point3D(60, 120, 160), "preview mutated source");
    }

    private static void Polyline()
    {
        var line = new Polygon { Points = [new(40, 80, 50), new(70, 90, 50)] };
        Check(line.Hit(Plane.XZ, new Point(55, 50), 1), "segment hit");
        var moved = (Polygon)line.Move(Plane.YZ, new Size(10, -5), 1);
        Check(moved.Points[1] == new Point3D(70, 100, 45) && moved.Points[0] == line.Points[0], "move one vertex");
        var resized = (Polygon)line.Resize(Plane.XZ, line.Bounds(Plane.XZ), new Point(100, 80));
        Check(resized.Points[1] == new Point3D(100, 90, 50), "scale relative to anchor on flat line");
    }

    private static void Snap()
    {
        Check(MainWindow.ModelPoint(new Point(20, 59), 2, 20) == new Point(20, 20), "zoom then snap");
        Check(MainWindow.ModelPoint(new Point(-5, 10), 0.25f, 10) == new Point(-20, 40), "negative coordinate");
    }

    private static void Confirm()
    {
        static bool Skip() => throw new Exception("unexpected save");
        Check(MainWindow.MayContinue(false, () => throw new Exception("unexpected prompt"), Skip), "clean");
        Check(!MainWindow.MayContinue(true, () => DialogResult.Cancel, Skip), "cancel");
        Check(MainWindow.MayContinue(true, () => DialogResult.No, Skip), "discard");
        Check(!MainWindow.MayContinue(true, () => DialogResult.Yes, () => false), "failed or canceled save");
        Check(MainWindow.MayContinue(true, () => DialogResult.Yes, () => true), "saved");
    }

    private static void RoundTrip()
    {
        var doc = new Drawing { Background = new Fill(Color.Red.ToArgb(), FillKind.Gradient, Color.Yellow.ToArgb()) };
        var c = Sample();
        c.Line = new Stroke(Color.Blue.ToArgb(), 4, DashStyle.Dot);
        c.Paint = new Fill(Color.Red.ToArgb(), FillKind.Hatch, Color.Black.ToArgb(), HatchStyle.Cross);
        doc.Shapes.AddRange([c, new Sphere { center = new(-5, 20, 40), radius = 15 },
            new Polygon { Points = [new(1, 2, 3), new(4, 5, 6)] }]);
        string path = Path.GetTempFileName();
        try
        {
            doc.Save(path);
            var restored = Drawing.Load(path, out bool old);
            Check(!old && restored.Shapes.Count == 3 && restored.Background == doc.Background, "document");
            Check(restored.Shapes[0] is Cylinder loaded && loaded.center == c.center &&
                loaded.Paint == c.Paint && loaded.Line == c.Line && loaded.height == c.height, "styles");
            Check(restored.Shapes[1] is Sphere && restored.Shapes[2] is Polygon { Points.Count: 2 }, "types");
            c.radius = 0;
            try { doc.Save(path); throw new Exception("invalid save succeeded"); }
            catch (InvalidDataException) { }
            Check(Drawing.Load(path, out _).Shapes.Count == 3, "failed save destroyed previous file");
        }
        finally { File.Delete(path); }
    }

    private static void Legacy()
    {
        // Written by the .NET Framework 4 model from b1e94c1, with three different shapes.
        var doc = Drawing.Load(Path.Combine(AppContext.BaseDirectory, "legacy.my3d"), out bool imported);
        Check(imported && doc.Shapes.Count == 3, "legacy format");
        Check(doc.Shapes[0] is Cylinder { radius: 40, height: 120 } && doc.Shapes[1] is Sphere { radius: 30 }
            && doc.Shapes[2] is Polygon p && p.Points[1] == new Point3D(25, 80, 44), "legacy geometry");
        Check(doc.Shapes[0].Paint == new Fill(Color.FromArgb(255, 10, 20, 30).ToArgb(), FillKind.Hatch,
            Color.White.ToArgb(), HatchStyle.LightVertical), "legacy hatch");
        Check(doc.Shapes[1].Line == new Stroke(Color.LawnGreen.ToArgb(), 3, DashStyle.DashDot), "legacy line");
    }

    private static void Example()
    {
        var doc = Drawing.Load(Path.Combine(AppContext.BaseDirectory, "examples", "stand.my3d"), out bool imported);
        Check(!imported && doc.Shapes.Count == 4, "sample file");
        using var bitmap = new Bitmap(300, 300);
        using var graphics = Graphics.FromImage(bitmap);
        foreach (var shape in doc.Shapes) shape.Draw(graphics, Plane.XZ, false);
        Check(bitmap.GetPixel(130, 76).ToArgb() == doc.Shapes[2].Paint.Argb, "sample sphere");
    }

    private static void BadInput()
    {
        string path = Path.GetTempFileName();
        try
        {
            foreach (string input in new[] { "", "{}", "null", "{", """{"version":2,"shapes":[]}""",
                """{"version":1,"shapes":[null]}""", """{"version":1,"shapes":[{"$type":"unknown"}]}""",
                """{"version":1,"shapes":[{"$type":"sphere","center":{"x":0,"y":0,"z":0},"radius":-5}]}""",
                """{"version":1,"shapes":[{"$type":"sphere","center":{"x":0,"y":0,"z":0},"radius":1,"line":{"argb":-1,"width":2,"dash":5}}]}""" })
            {
                File.WriteAllText(path, input);
                try { Drawing.Load(path, out _); throw new Exception($"accepted {input}"); }
                catch (InvalidDataException) { }
            }
            var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "legacy.my3d"));
            File.WriteAllBytes(path, bytes[..^10]);
            try { Drawing.Load(path, out _); throw new Exception("accepted truncated legacy data"); }
            catch (Exception ex) when (ex is IOException or InvalidDataException) { }
        }
        finally { File.Delete(path); }
    }

    private static void LockedFile()
    {
        var folder = Directory.CreateTempSubdirectory();
        string path = Path.Combine(folder.FullName, "locked.my3d");
        try
        {
            File.WriteAllText(path, "original");
            using (File.OpenRead(path))
            {
                try { new Drawing().Save(path); throw new Exception("replaced locked file"); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
            Check(File.ReadAllText(path) == "original" && folder.GetFiles().Length == 1, "failed save left files");
        }
        finally { File.Delete(path); folder.Delete(); }
    }

    private static T Field<T>(object owner, string name) =>
        (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(owner);

    private static void Finish(Form form, DialogResult result)
    {
        form.DialogResult = result;
        form.GetType().GetMethod("OnFormClosing", BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(form, [new FormClosingEventArgs(CloseReason.UserClosing, false)]);
    }

    private static void Dialogs()
    {
        var solid = Sample();
        using var size = new ShapesOptions(solid);
        Field<NumericUpDown>(size, "ycoor").Value = -30;
        Field<NumericUpDown>(size, "zcoor").Value = 5000;
        Finish(size, DialogResult.Cancel);
        Check(solid.center.Y == 120, "cancel changed shape");
        Finish(size, DialogResult.OK);
        Check(solid.center == new Point3D(60, -30, 5000), "coordinate edit");
        using var pen = new Pen(Color.Red, 2) { DashStyle = DashStyle.Dash };
        using var line = new LineStyle(pen);
        Finish(line, DialogResult.OK);
        using var accepted = line.pen;
        Check(accepted.DashStyle == pen.DashStyle && accepted != pen, "line style");
        using var brush = new HatchBrush(HatchStyle.DiagonalCross, Color.Pink, Color.Purple);
        using var fill = new FillStyle(brush);
        Finish(fill, DialogResult.OK);
        using var newBrush = fill.brush;
        Check(Fill.From(newBrush) == Fill.From(brush), "hatch style");
        using var background = new BackgroudStyle(Brushes.White);
        using var palette = new ColorPaletteDialog(0, 0);
        using var grid = new ShowHideGrid(false, true, 20);
        Check(!grid.lock_grid, "hidden grid still snaps");
    }

    private static void Mouse(Panel panel, string action, int x, int y, int clicks = 1) =>
        typeof(Control).GetMethod("OnMouse" + action, BindingFlags.NonPublic | BindingFlags.Instance)
            .Invoke(panel, [new MouseEventArgs(MouseButtons.Left, clicks, x, y, 0)]);

    private static void Editor()
    {
        using var window = new MainWindow { Opacity = 0, ShowInTaskbar = false };
        window.Show();
        var doc = Field<Drawing>(window, "drawing");
        var panel = Field<Panel>(window, "panelyz");
        Mouse(panel, "Down", 25, 30);
        Mouse(panel, "Down", 55, 70);
        Mouse(panel, "Down", 55, 70, 2);
        Check(doc.Shapes.Count == 1 && doc.Shapes[0] is Polygon { Points.Count: 2 }, "double click");
        Field<ToolStripButton>(window, "cylindertoolStripButton").PerformClick();
        foreach (string name in new[] { "panelxz", "panelxy", "panelyz" })
        {
            panel = Field<Panel>(window, name);
            Mouse(panel, "Down", 40, 60);
            Mouse(panel, "Move", 85, 95);
            Mouse(panel, "Up", 100, 130);
        }
        Check(doc.Shapes.Count == 4 && doc.Shapes[^1] is Cylinder { radius: 30, height: 70 }, "release coordinates");
        Field<ToolStripButton>(window, "selectStripButton2").PerformClick();
        Mouse(panel, "Down", 80, 90);
        Mouse(panel, "Up", 110, 100);
        Check(((Cylinder)doc.Shapes[^1]).center == new Point3D(70, 100, 140), "YZ movement changed X");
        using var bitmap = new Bitmap(panel.Width, panel.Height);
        panel.DrawToBitmap(bitmap, panel.ClientRectangle);
        Check(bitmap.GetPixel(100, 105).ToArgb() == Color.LightBlue.ToArgb(), "YZ fill absent after repaint");
        Mouse(panel, "Down", 136, 146);
        Mouse(panel, "Up", 156, 176);
        Check(doc.Shapes[^1] is Cylinder { radius: 40, height: 100, center.X: 70 }, "resize grip");
        Field<ToolStripMenuItem>(window, "selectallToolStripMenuItem").PerformClick();
        Field<ToolStripButton>(window, "deleteselected").PerformClick();
        Check(doc.Shapes.Count == 0 && !Field<ToolStripMenuItem>(window, "sizeOptions").Enabled, "stale selection");
    }
}
