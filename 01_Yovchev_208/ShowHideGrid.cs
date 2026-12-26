using System;
using System.Windows.Forms;

namespace _01_Yovchev_208
{
    public partial class ShowHideGrid : Form
    {
        public bool showhide_grid => showhidecheck.Checked;
        public bool lock_grid => showhide_grid && lock_gridcheck.Checked;
        public int grid_size => (int)sizecheck.Value;

        public ShowHideGrid(bool visible, bool snap, int spacing)
        {
            InitializeComponent();
            sizecheck.Value = Math.Clamp(spacing, sizecheck.Minimum, sizecheck.Maximum);
            showhidecheck.Checked = visible;
            lock_gridcheck.Enabled = visible;
            lock_gridcheck.Checked = visible && snap;
        }

        private void showhidecheck_CheckedChanged(object sender, EventArgs e)
        {
            lock_gridcheck.Enabled = showhide_grid;
            if (!showhide_grid)
                lock_gridcheck.Checked = false;
        }
    }
}
