using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ucAdminFoodCard : UserControl
    {
        public int MenuItemId { get; private set; }
        public string ItemName { get; private set; }
        public decimal Price { get; private set; }
        public int Stock { get; private set; }
        public int OriginalStock { get; private set; }

        public event EventHandler OnFoodClicked;

        public ucAdminFoodCard()
        {
            InitializeComponent();

            this.Cursor = Cursors.Hand;
            this.Click += TriggerClick;
            pcbFoodImage.Click += TriggerClick;
            lblFoodName.Click += TriggerClick;
            lblFoodPrice.Click += TriggerClick;
            lblFoodStock.Click += TriggerClick;

            this.Load += (s, e) =>
            {
                CardHoverHelper.Attach(this);
                ApplyRoundedCorners(this, 16);
                ArrangeTextOnly();
            };
            this.Resize += (s, e) =>
            {
                ApplyRoundedCorners(this, 16);
                ArrangeTextOnly();
            };
        }

        private void ArrangeTextOnly()
        {
            if (lblFoodName == null || lblFoodPrice == null || lblFoodStock == null) return;

            int pad = 12;
            int w = this.ClientSize.Width;

            // Stretch & round food picture cleanly inside card
            if (pcbFoodImage != null)
            {
                pcbFoodImage.Left = pad;
                pcbFoodImage.Width = w - (pad * 2);
                pcbFoodImage.SizeMode = PictureBoxSizeMode.StretchImage;
                ApplyRoundedCorners(pcbFoodImage, 12);
            }

            // Clear any Designer MaximumSize height limit and use AutoSize so p/y/g never clip
            lblFoodName.MaximumSize = new Size(w - (pad * 2), 0);
            lblFoodName.MinimumSize = Size.Empty;
            lblFoodName.AutoSize = true;
            lblFoodName.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblFoodName.ForeColor = Color.FromArgb(30, 28, 26);
            lblFoodName.Left = pad;
            lblFoodName.Top = pcbFoodImage.Bottom + 6;
            lblFoodName.BringToFront();

            // Price (Deep Emerald Green so it stands out cleanly from Red "Sold out")
            lblFoodPrice.MaximumSize = Size.Empty;
            lblFoodPrice.AutoSize = true;
            lblFoodPrice.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblFoodPrice.ForeColor = Color.FromArgb(22, 101, 52);
            lblFoodPrice.Left = pad;
            lblFoodPrice.Top = this.ClientSize.Height - lblFoodPrice.Height - 10;

            // Stock
            lblFoodStock.MaximumSize = Size.Empty;
            lblFoodStock.AutoSize = true;
            lblFoodStock.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblFoodStock.Left = w - pad - lblFoodStock.Width;
            lblFoodStock.Top = this.ClientSize.Height - lblFoodStock.Height - 11;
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

        private void TriggerClick(object sender, EventArgs e)
        {
            if (Stock <= 0)
            {
                MessageBox.Show($"{ItemName} is currently sold out!", "Out of Stock", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            OnFoodClicked?.Invoke(this, EventArgs.Empty);
        }

        public void BindPosFood(int id, string name, decimal price, int stock, string imagePath)
        {
            MenuItemId = id;
            ItemName = name;
            Price = price;
            OriginalStock = stock;
            Stock = stock;

            lblFoodName.Text = name;
            lblFoodPrice.Text = $"₱{price:N2}";
            UpdateLiveStock(stock);
            ArrangeTextOnly();

            if (!string.IsNullOrEmpty(imagePath) && File.Exists(imagePath))
            {
                pcbFoodImage.Image = Image.FromFile(imagePath);
            }
        }

        public void UpdateLiveStock(int remaining)
        {
            Stock = remaining;
            if (remaining <= 0)
            {
                lblFoodStock.Text = "Sold out";
                lblFoodStock.ForeColor = Color.Firebrick;
                this.BackColor = Color.WhiteSmoke;
            }
            else
            {
                lblFoodStock.Text = $"Stock {remaining}";
                lblFoodStock.ForeColor = Color.FromArgb(107, 114, 128);
                this.BackColor = Color.White;
            }
            ArrangeTextOnly();
        }
    }
}
