using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace _01_Yovchev_208;

public partial class MainWindow : Form
{
    private Drawing drawing = new();
    private readonly HashSet<MyShapes> selected = [];
    private string filename;
    private bool changed;
    private Tool tool;
    private Stroke line = Stroke.Default;
    private Fill fill = Fill.Default;
    private bool showGrid, snap;
    private int gridSize = 20;
    private float zoom = 1;

    public MainWindow()
    {
        InitializeComponent();
        createToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.N;
        openToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.O;
        saveasToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.Shift | Keys.S;
        selectallToolStripMenuItem.ShortcutKeys = Keys.Control | Keys.A;
        toolStrip1.Items.Add(new ToolStripControlHost(linecolocrbutton) { ToolTipText = "Line color" });
        toolStrip1.Items.Add(new ToolStripControlHost(fillcolorbutton) { ToolTipText = "Fill color" });
        linecolocrbutton.AccessibleName = "Line color";
        fillcolorbutton.AccessibleName = "Fill color";

        contextmenu.Opening += (_, e) => e.Cancel = tool != Tool.Select;
        foreach (var panel in new[] { panelxz, panelyz, panelxy })
        {
            panel.AccessibleName = View(panel).ToString();
            panel.MouseCaptureChanged += (_, _) =>
            {
                if (active == panel && !panel.Capture) CancelGesture();
            };
        }
        ChooseTool(Tool.Polyline);
    }

    private void RefreshEditor(bool edited = false)
    {
        changed |= edited;
        Text = $"{(changed ? "*" : "")}{Path.GetFileName(filename) ?? "Untitled"} — Paint CAD Mesh";
        var current = selected.FirstOrDefault();
        linecolocrbutton.BackColor = Color.FromArgb((current?.Line ?? line).Argb);
        fillcolorbutton.BackColor = Color.FromArgb((current?.Paint ?? fill).Argb);
        deleteselected.Enabled = contextmenudeleteselected.Visible = current != null;
        contextmenulinestyle.Visible = contextmenufillstyle.Visible = current != null;
        contextmenubaskstyle.Visible = current == null;
        sizeOptions.Enabled = contextmenusizeoptions.Visible = selected.Count == 1 && current is Solid;
        string hint = tool switch
        {
            Tool.Polyline => "Click vertices, double-click to finish, Esc to cancel",
            Tool.Select => $"{selected.Count} selected · Drag to move or resize",
            _ => $"Drag to draw a {tool.ToString().ToLowerInvariant()}"
        };
        toolStripStatusLabel4.Text = $"{hint}  ·  {zoom:P0}";
        Redraw();
    }

    private void ReplaceDrawing(Drawing next, string path, bool imported = false)
    {
        drawing = next;
        filename = path;
        changed = imported;
        zoom = 1;
        ChooseTool(tool);
        if (imported) toolStripStatusLabel4.Text = "Imported legacy drawing. Save to a new file.";
    }

    internal static bool MayContinue(bool dirty, Func<DialogResult> prompt, Func<bool> save) =>
        !dirty || prompt() switch
        {
            DialogResult.Yes => save(),
            DialogResult.No => true,
            _ => false
        };

    private bool ConfirmChanges() => MayContinue(changed,
        () => MessageBox.Show(this, "Save changes to the current drawing?", "Paint CAD Mesh",
            MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question), () => Save(false));

    private void MainWindow_FormClosing(object sender, FormClosingEventArgs e) => e.Cancel = !ConfirmChanges();
    private void exitToolStripMenuItem_Click(object sender, EventArgs e) => Close();

    private void createToolStripMenuItem_Click(object sender, EventArgs e)
    {
        if (ConfirmChanges()) ReplaceDrawing(new Drawing(), null);
    }

    private void openToolStripMenuItem_Click(object sender, EventArgs e)
    {
        if (!ConfirmChanges()) return;
        openFileDialog1.FileName = "";
        if (openFileDialog1.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            string path = openFileDialog1.FileName;
            var next = Drawing.Load(path, out bool imported);
            ReplaceDrawing(next, imported ? null : path, imported);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show(this, error.Message, "Cannot open drawing", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void saveToolStripMenuItem_Click(object sender, EventArgs e) => Save(sender == saveasToolStripMenuItem);

    private bool Save(bool saveAs)
    {
        string path = filename;
        if (saveAs || path == null)
        {
            saveFileDialog1.FileName = path ?? "Untitled.my3d";
            if (saveFileDialog1.ShowDialog(this) != DialogResult.OK) return false;
            path = saveFileDialog1.FileName;
        }

        try
        {
            drawing.Save(path);
            filename = path;
            changed = false;
            RefreshEditor();
            return true;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            MessageBox.Show(this, error.Message, "Cannot save drawing", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private void ChooseTool(Tool next)
    {
        CancelGesture();
        selected.Clear();
        tool = next;
        polygonStripButton1.Checked = polygonToolStripMenuItem.Checked = tool == Tool.Polyline;
        cylindertoolStripButton.Checked = cylinderToolStripMenuItem.Checked = tool == Tool.Cylinder;
        spheretoolStripButton.Checked = sphereToolStripMenuItem.Checked = tool == Tool.Sphere;
        selectStripButton2.Checked = tool == Tool.Select;
        RefreshEditor();
    }

    private void polygonStripButton1_Click(object sender, EventArgs e) => ChooseTool(Tool.Polyline);
    private void cylindertoolStripButton_Click(object sender, EventArgs e) => ChooseTool(Tool.Cylinder);
    private void spheretoolStripButton_Click(object sender, EventArgs e) => ChooseTool(Tool.Sphere);
    private void selectStripButton2_Click(object sender, EventArgs e) => ChooseTool(Tool.Select);

    private void selectallToolStripMenuItem_Click(object sender, EventArgs e)
    {
        ChooseTool(Tool.Select);
        selected.UnionWith(drawing.Shapes);
        RefreshEditor();
    }

    private void deleteselected_Click(object sender, EventArgs e)
    {
        CancelGesture();
        int deleted = drawing.Shapes.RemoveAll(selected.Contains);
        selected.Clear();
        RefreshEditor(deleted > 0);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Escape) { CancelGesture(); return true; }
        if (keyData == Keys.Delete && selected.Count > 0) { deleteselected.PerformClick(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void zoonInToolStripMenuItem_Click(object sender, EventArgs e) => ChangeZoom(zoom * 2);
    private void zoomOutToolStripMenuItem_Click(object sender, EventArgs e) => ChangeZoom(zoom / 2);

    private void ChangeZoom(float next)
    {
        zoom = Math.Clamp(next, 0.25f, 4f);
        RefreshEditor();
    }

    private void sizeOptions_Click(object sender, EventArgs e)
    {
        if (selected.Count != 1 || selected.First() is not Solid solid) return;
        using var dialog = new ShapesOptions(solid);
        if (dialog.ShowDialog(this) == DialogResult.OK) RefreshEditor(true);
    }

    private void ApplyStyle(Func<Stroke, Stroke> changeLine = null, Func<Fill, Fill> changeFill = null)
    {
        if (selected.Count == 0)
        {
            line = changeLine?.Invoke(line) ?? line;
            fill = changeFill?.Invoke(fill) ?? fill;
        }
        foreach (var shape in selected)
        {
            shape.Line = changeLine?.Invoke(shape.Line) ?? shape.Line;
            shape.Paint = changeFill?.Invoke(shape.Paint) ?? shape.Paint;
        }
        RefreshEditor(selected.Count > 0);
    }

    private void fillStyleToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var current = (selected.FirstOrDefault()?.Paint ?? fill).CreateBrush();
        using var dialog = new FillStyle(current);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        using var chosen = dialog.brush;
        var style = Fill.From(chosen);
        ApplyStyle(changeFill: _ => style);
    }

    private void lineToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var current = (selected.FirstOrDefault()?.Line ?? line).CreatePen();
        using var dialog = new LineStyle(current);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        using var chosen = dialog.pen;
        var style = new Stroke(chosen.Color.ToArgb(), chosen.Width, chosen.DashStyle);
        ApplyStyle(changeLine: _ => style);
    }

    private void backgroundStyleToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var current = drawing.Background.CreateBrush();
        using var dialog = new BackgroudStyle(current);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        using var chosen = dialog.brush;
        drawing.Background = Fill.From(chosen);
        RefreshEditor(true);
    }

    private void showhideToolStripMenuItem_Click(object sender, EventArgs e)
    {
        using var dialog = new ShowHideGrid(showGrid, snap, gridSize);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        showGrid = dialog.showhide_grid;
        snap = dialog.lock_grid;
        gridSize = dialog.grid_size;
        Redraw();
    }

    private void colorbutton_Click(object sender, EventArgs e)
    {
        var button = (Button)sender;
        var p = button.PointToScreen(new Point(0, button.Height));
        using var dialog = new ColorPaletteDialog(p.X, p.Y, button.BackColor);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        int argb = dialog.Color.ToArgb();
        if (button == linecolocrbutton) ApplyStyle(changeLine: style => style with { Argb = argb });
        else ApplyStyle(changeFill: style => style with { Argb = argb });
    }

    private void helpToolStripMenuItem_Click(object sender, EventArgs e) =>
        MessageBox.Show(this, "Paint CAD Mesh\nDymytr Yovchev\n\nDraw in XZ, YZ or XY. Double-click to finish a polyline.\n" +
            "Use Select to move shapes and edit vertices. Esc cancels a gesture.", "About Paint CAD Mesh");
}
