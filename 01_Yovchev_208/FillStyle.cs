using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace _01_Yovchev_208
{
    public partial class FillStyle : Form
    {
        private readonly HatchStyle hatchStyle = HatchStyle.LightVertical;
        public Color firstcolor => button3.CenterColor;

        // The caller owns the accepted brush. Previews are short-lived and independent.
        public Brush brush;

        public FillStyle(Brush current) : this(current, allowHatching: true) { }

        protected FillStyle(Brush current, bool allowHatching)
        {
            InitializeComponent();
            hatchbrushradio.Visible = allowHatching;
            button4.CenterColor = Color.White;
            switch (current)
            {
                case LinearGradientBrush gradient:
                    Color[] colors = gradient.LinearColors;
                    button3.CenterColor = colors[0];
                    button4.CenterColor = colors[1];
                    linearGradient.Checked = true;
                    break;
                case HatchBrush hatch when allowHatching:
                    hatchStyle = hatch.HatchStyle;
                    button3.CenterColor = hatch.ForegroundColor;
                    button4.CenterColor = hatch.BackgroundColor;
                    hatchbrushradio.Checked = true;
                    break;
                default:
                    button3.CenterColor = (current as SolidBrush)?.Color ?? Color.White;
                    solidbrushradio.Checked = true;
                    break;
            }
        }

        private Brush CreateBrush(Point end)
        {
            if (linearGradient.Checked)
                return new LinearGradientBrush(Point.Empty, end, firstcolor, button4.CenterColor);
            if (hatchbrushradio.Checked)
                return new HatchBrush(hatchStyle, firstcolor, button4.CenterColor);
            return new SolidBrush(firstcolor);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (!e.Cancel && DialogResult == DialogResult.OK)
                brush = CreateBrush(new Point(300, 300));
        }

        private void Preview_Paint(object sender, PaintEventArgs e)
        {
            using var preview = CreateBrush(new Point(panel1.ClientSize));
            e.Graphics.FillRectangle(preview, panel1.ClientRectangle);
        }

        private void Style_CheckedChanged(object sender, EventArgs e)
        {
            button4.Visible = !solidbrushradio.Checked;
            panel1.Invalidate();
        }

        private void Color_Click(object sender, EventArgs e)
        {
            ((ColorButton)sender).ChooseColor();
            panel1.Invalidate();
        }
    }
}
