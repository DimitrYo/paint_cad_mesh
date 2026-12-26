using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace _01_Yovchev_208
{
    public class ColorButton : Button
    {
        private Color centerColor;

        [DefaultValue(typeof(Color), "")]
        public Color CenterColor
        {
            get => centerColor;
            set
            {
                centerColor = value;
                Invalidate();
            }
        }

        internal void ChooseColor()
        {
            Point location = PointToScreen(new Point(0, Height));
            using var palette = new ColorPaletteDialog(location.X, location.Y, CenterColor);
            if (palette.ShowDialog(this) == DialogResult.OK)
                CenterColor = palette.Color;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Rectangle swatch = new Rectangle(4, 4, ClientSize.Width - 20, ClientSize.Height - 9);
            if (swatch.Width <= 0 || swatch.Height <= 0)
                return;

            using var brush = new SolidBrush(CenterColor);
            Graphics g = e.Graphics;
            g.FillRectangle(brush, swatch);
            g.DrawRectangle(Pens.Black, swatch);

            int right = ClientSize.Width;
            int middle = ClientSize.Height / 2;
            g.DrawLine(Pens.Black, right - 9, middle - 1, right - 5, middle - 1);
            g.DrawLine(Pens.Black, right - 8, middle, right - 6, middle);
            g.DrawLine(Pens.Black, right - 7, middle, right - 7, middle + 1);
            g.DrawLine(SystemPens.ControlDark, right - 12, 4, right - 12, ClientSize.Height - 5);
            g.DrawLine(SystemPens.ControlLightLight, right - 11, 4, right - 11, ClientSize.Height - 5);
        }
    }
}
