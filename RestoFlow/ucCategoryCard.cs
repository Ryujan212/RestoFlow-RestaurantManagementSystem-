using System;
using System.Drawing;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ucCategoryCard : UserControl
    {
        public Category CurrentCategory { get; private set; }
        public ucCategoryCard()
        {
            InitializeComponent();
            this.Load += (s, e) => CardHoverHelper.Attach(this);



        }



        public void SetData(Category cat)
        {
            CurrentCategory = cat;
            lblCatName.Text = cat.Name;
        }


 

        private void MakeRounded(Control control, int radius)
        {
            if (control.Width <= 0 || control.Height <= 0) return;

            System.Drawing.Drawing2D.GraphicsPath path = new System.Drawing.Drawing2D.GraphicsPath();
            path.AddArc(0, 0, radius, radius, 180, 90);
            path.AddArc(control.Width - radius, 0, radius, radius, 270, 90);
            path.AddArc(control.Width - radius, control.Height - radius, radius, radius, 0, 90);
            path.AddArc(0, control.Height - radius, radius, radius, 90, 90);
            path.CloseFigure();
            control.Region = new Region(path);
        }
    }
}
