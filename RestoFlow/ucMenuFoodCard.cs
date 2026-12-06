using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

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

            this.Load += (s, e) =>
            {
                CardHoverHelper.Attach(this);
                LayoutCardElements();
            };
            this.Resize += (s, e) => LayoutCardElements();
        }

        private void LayoutCardElements()
        {
            ApplyRoundedCorners(this, 16);

            if (picFood != null)
            {
                picFood.Left = 14;
                picFood.Width = this.Width - 28;
                picFood.SizeMode = PictureBoxSizeMode.StretchImage;
                ApplyRoundedCorners(picFood, 12);
            }

            if (btnEdit != null && btnDelete != null)
            {
                int gap = 10;
                int btnW = (this.Width - 28 - gap) / 2;
                btnEdit.Left = 14;
                btnEdit.Width = btnW;
                btnDelete.Left = btnEdit.Right + gap;
                btnDelete.Width = btnW;
            }
        }

        private void ApplyRoundedCorners(Control ctrl, int radius)
        {
            if (ctrl == null || ctrl.Width <= radius * 2 || ctrl.Height <= radius * 2) return;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(0, 0, radius, radius, 180, 90);
                path.AddArc(ctrl.Width - radius, 0, radius, radius, 270, 90);
                path.AddArc(ctrl.Width - radius, ctrl.Height - radius, radius, radius, 0, 90);
                path.AddArc(0, ctrl.Height - radius, radius, radius, 90, 90);
                path.CloseAllFigures();
                ctrl.Region?.Dispose();
                ctrl.Region = new Region(path);
            }
        }

        public void BindMenuItem(int id, string name, string category, decimal price, int stock, string imagePath, bool isAdmin)
        {
            MenuItemId = id;
            lblFoodName.Text = name;
            lblCategory.Text = category;
            lblPrice.Text = $"₱{price:N2}";
            lblStock.Text = stock.ToString();

            // Red when 0 stock, Amber when low (1-5), Blue when healthy (6+)
            lblStock.ForeColor = stock <= 0
                ? Color.FromArgb(220, 38, 38)
                : (stock <= 5
                    ? Color.FromArgb(217, 119, 6)
                    : Color.FromArgb(37, 99, 235));

            btnEdit.Visible = isAdmin;
            btnDelete.Visible = isAdmin;

            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
            {
                picFood.Image = Image.FromFile(imagePath);
            }

            LayoutCardElements();
        }
    }
}
