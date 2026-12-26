using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace _01_Yovchev_208
{
    public partial class LineStyle : Form
    {
        // An accepted pen belongs to the caller. Editing and canceling leave the source intact.
        public Pen pen;

        public LineStyle(Pen current)
        {
            InitializeComponent();
            button3.CenterColor = current.Color;
            line_width.Value = Math.Clamp((decimal)current.Width, line_width.Minimum, line_width.Maximum);
            RadioButton selected = current.DashStyle switch
            {
                DashStyle.Dash => dashradio,
                DashStyle.DashDot => dashdotradio,
                DashStyle.Dot => dotradio,
                _ => solidradio
            };
            selected.Checked = true;
        }

        private Pen CreatePen()
        {
            return new Pen(button3.CenterColor, (float)line_width.Value)
            {
                DashStyle = dashradio.Checked ? DashStyle.Dash :
                            dashdotradio.Checked ? DashStyle.DashDot :
                            dotradio.Checked ? DashStyle.Dot : DashStyle.Solid
            };
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (!e.Cancel && DialogResult == DialogResult.OK)
                pen = CreatePen();
        }

        private void Preview_Paint(object sender, PaintEventArgs e)
        {
            using var preview = CreatePen();
            e.Graphics.DrawLine(preview, 0, 0, panel1.ClientSize.Width, panel1.ClientSize.Height);
        }

        private void Style_Changed(object sender, EventArgs e)
        {
            panel1.Invalidate();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            button3.ChooseColor();
            panel1.Invalidate();
        }
    }
}
