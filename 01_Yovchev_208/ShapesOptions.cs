using System;
using System.Windows.Forms;

namespace _01_Yovchev_208
{
    public partial class ShapesOptions : Form
    {
        public readonly Solid shape;

        public ShapesOptions(MyShapes current)
        {
            shape = current as Solid ?? throw new ArgumentException("Select a sphere or a cylinder.", nameof(current));
            InitializeComponent();

            xcoor.Value = shape.center.X;
            ycoor.Value = shape.center.Y;
            zcoor.Value = shape.center.Z;
            radius.Value = shape.radius;
            if (shape is Cylinder cylinder)
            {
                height.Value = cylinder.height;
            }
            else
            {
                height.Visible = label3.Visible = false;
                int rowHeight = height.Top - radius.Top;
                button1.Top -= rowHeight;
                button2.Top -= rowHeight;
                Height -= rowHeight;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel || DialogResult != DialogResult.OK)
                return;

            shape.center.X = (int)xcoor.Value;
            shape.center.Y = (int)ycoor.Value;
            shape.center.Z = (int)zcoor.Value;
            shape.radius = (int)radius.Value;
            if (shape is Cylinder cylinder)
                cylinder.height = (int)height.Value;
        }
    }
}
