using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Drawing.Drawing2D;


namespace RestoFlow
{
    public partial class ucMenuFoodCard : UserControl
    {
        public int MenuItemId { get; private set; }
        public event EventHandler OnEditClicked;
        public event EventHandler OnDeleteClicked;

        public ucMenuFoodCard()
        {
            InitializeComponent();
            btnEdit.Click += (s, e) => OnEditClicked?.Invoke(this, EventArgs.Empty);
            btnDelete.Click += (s, e) => OnDeleteClicked?.Invoke(this, EventArgs.Empty);
            this.Load += (s, e) => ApplyRoundedCorners(this, 16);
            this.Resize += (s, e) => ApplyRoundedCorners(this, 16);
            this.Load += (s, e) => CardHoverHelper.Attach(this);


        }
        private void ApplyRoundedCorners(Control ctrl, int radius)
        {
            if (ctrl == null || ctrl.Width <= radius * 2 || ctrl.Height <= radius * 2) return;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(0, 0, radius, radius, 180, 90);
            path.AddArc(ctrl.Width - radius, 0, radius, radius, 270, 90);
            path.AddArc(ctrl.Width - radius, ctrl.Height - radius, radius, radius, 0, 90);
            path.AddArc(0, ctrl.Height - radius, radius, radius, 90, 90);
            path.CloseAllFigures();
            ctrl.Region = new Region(path);
        }


        public void BindMenuItem(int id, string name, string category, decimal price, int stock, string imagePath, bool isAdmin)
        {
            MenuItemId = id;
            lblFoodName.Text = name;
            lblCategory.Text = category;
            lblPrice.Text = $"₱{price:N2}";
            lblStock.Text = stock.ToString();

            // Kon Staff ang naka-login, view-only lang (itago ang Edit ug Delete)
            btnEdit.Visible = isAdmin;
            btnDelete.Visible = isAdmin;

            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
            {
                picFood.Image = Image.FromFile(imagePath);
            }
        }
    }
}
