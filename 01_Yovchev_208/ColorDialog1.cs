// created on 06.09.2002 at 09:16
using System;
using System.Drawing;
using System.Windows.Forms;

namespace _01_Yovchev_208
{
    public class ColorPaletteDialog : Form
    {
        private static readonly Color[] Colors =
        {
            Color.FromArgb(0,0,0), Color.FromArgb(153,51,0), Color.FromArgb(51,51,0), Color.FromArgb(0,51,0),
            Color.FromArgb(0,51,102), Color.FromArgb(0,0,128), Color.FromArgb(51,51,153), Color.FromArgb(51,51,51),

            Color.FromArgb(128,0,0), Color.FromArgb(255,102,0), Color.FromArgb(128,128,0), Color.FromArgb(0,128,0),
            Color.FromArgb(0,128,128), Color.FromArgb(0,0,255), Color.FromArgb(102,102,153), Color.FromArgb(128,128,128),

            Color.FromArgb(255,0,0), Color.FromArgb(255,153,0), Color.FromArgb(153,204,0), Color.FromArgb(51,153,102),
            Color.FromArgb(51,204,204), Color.FromArgb(51,102,255), Color.FromArgb(128,0,128), Color.FromArgb(153,153,153),

            Color.FromArgb(255,0,255), Color.FromArgb(255,204,0), Color.FromArgb(255,255,0), Color.FromArgb(0,255,0),
            Color.FromArgb(0,255,255), Color.FromArgb(0,204,255), Color.FromArgb(153,51,102), Color.FromArgb(192,192,192),

            Color.FromArgb(255,153,204), Color.FromArgb(255,204,153), Color.FromArgb(255,255,153), Color.FromArgb(204,255,204),
            Color.FromArgb(204,255,255), Color.FromArgb(153,204,255), Color.FromArgb(204,153,255), Color.FromArgb(255,255,255)
        };

        private static readonly string[] ColorNames =
        {
            "Black", "Brown", "Olive Green", "Dark Green", "Dark Teal", "Dark Blue", "Indigo", "Gray-80%",
            "Dark Red", "Orange", "Dark Yellow", "Green", "Teal", "Blue", "Blue-Gray", "Gray-50%",
            "Red", "Light Orange", "Lime", "Sea Green", "Aqua", "Light Blue", "Violet", "Gray-40%",
            "Pink", "Gold", "Yellow", "Bright Green", "Turquoise", "Sky Blue", "Plum", "Gray-25%",
            "Rose", "Tan", "Light Yellow", "Light Green", "Light Turquoise", "Pale Blue", "Lavender", "White"
        };

        private readonly ToolTip toolTip = new ToolTip();
        private readonly Point anchor;
        private Color selectedColor;

        public Color Color => selectedColor;

        public ColorPaletteDialog(int x, int y, Color initialColor = default)
        {
            selectedColor = initialColor;
            anchor = new Point(x, y);
            StartPosition = FormStartPosition.Manual;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false;
            Text = "Choose color";
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(184, 152);

            for (int i = 0; i < Colors.Length; i++)
            {
                var swatch = new Button
                {
                    BackColor = Colors[i],
                    UseVisualStyleBackColor = false,
                    Location = new Point(5 + i % 8 * 22, 5 + i / 8 * 22),
                    Size = new Size(20, 20),
                    FlatStyle = FlatStyle.Flat,
                    AccessibleName = ColorNames[i],
                    TabIndex = i
                };
                swatch.FlatAppearance.BorderColor = SystemColors.ControlDark;
                swatch.FlatAppearance.MouseOverBackColor = Colors[i];
                swatch.Click += SelectColor;
                toolTip.SetToolTip(swatch, ColorNames[i]);
                Controls.Add(swatch);
            }

            var moreColors = new Button
            {
                Text = "More colors...",
                Size = new Size(106, 28),
                Location = new Point(5, 118),
                TabIndex = Colors.Length
            };
            moreColors.Click += MoreColors_Click;
            Controls.Add(moreColors);

            var cancel = new Button
            {
                Text = "Cancel",
                Size = new Size(63, 28),
                Location = new Point(116, 118),
                TabIndex = Colors.Length + 1,
                DialogResult = DialogResult.Cancel
            };
            Controls.Add(cancel);
            CancelButton = cancel;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            Rectangle area = Screen.FromPoint(anchor).WorkingArea;
            Location = new Point(
                Math.Clamp(anchor.X, area.Left, Math.Max(area.Left, area.Right - Width)),
                Math.Clamp(anchor.Y, area.Top, Math.Max(area.Top, area.Bottom - Height)));
        }

        private void SelectColor(object sender, EventArgs e)
        {
            selectedColor = ((Button)sender).BackColor;
            DialogResult = DialogResult.OK;
        }

        private void MoreColors_Click(object sender, EventArgs e)
        {
            using var dialog = new ColorDialog { FullOpen = true, Color = selectedColor };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                selectedColor = dialog.Color;
                DialogResult = DialogResult.OK;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                toolTip.Dispose();
            base.Dispose(disposing);
        }
    }
}
