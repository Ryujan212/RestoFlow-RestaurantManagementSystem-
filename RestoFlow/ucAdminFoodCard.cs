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
            this.MinimumSize = Size.Empty;
            this.MaximumSize = Size.Empty;

            this.Cursor = Cursors.Hand;
            this.Click += TriggerClick;
            pcbFoodImage.Click += TriggerClick;
            lblFoodName.Click += TriggerClick;
            lblFoodPrice.Click += TriggerClick;
            lblFoodStock.Click += TriggerClick;

            this.Load += (s, e) =>
            {
                CardHoverHelper.Attach(this);
                ArrangeTextOnly();
                ApplyRoundedCorners(this, 16);
            };
            this.Resize += (s, e) =>
            {
                ArrangeTextOnly();
                ApplyRoundedCorners(this, 16);
            };
        }

        private void ArrangeTextOnly()
        {
            if (lblFoodName == null || lblFoodPrice == null || lblFoodStock == null) return;

            int pad = 12;
            int w = this.ClientSize.Width;
            int innerW = Math.Max(80, w - (pad * 2));

            this.MinimumSize = Size.Empty;
            this.MaximumSize = Size.Empty;
            if (this.Height != 315)
            {
                this.Height = 315;
            }

            if (pcbFoodImage != null)
            {
                pcbFoodImage.Left = pad;
                pcbFoodImage.Top = pad;
                pcbFoodImage.Width = innerW;
                pcbFoodImage.Height = 186;
                pcbFoodImage.SizeMode = PictureBoxSizeMode.StretchImage;
                ApplyRoundedCorners(pcbFoodImage, 12);
            }

            lblFoodName.MaximumSize = Size.Empty;
            lblFoodName.MinimumSize = Size.Empty;
            lblFoodName.AutoSize = false;
            lblFoodName.AutoEllipsis = false;
            lblFoodName.UseCompatibleTextRendering = true;
            lblFoodName.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblFoodName.ForeColor = Color.FromArgb(30, 28, 26);
            lblFoodName.TextAlign = ContentAlignment.TopLeft;
            lblFoodName.Location = new Point(pad, 208);
            lblFoodName.Size = new Size(innerW, 50);
            lblFoodName.BringToFront();

            int bottomRowTop = 276;

            lblFoodPrice.MaximumSize = Size.Empty;
            lblFoodPrice.MinimumSize = Size.Empty;
            lblFoodPrice.AutoSize = false;
            lblFoodPrice.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblFoodPrice.ForeColor = Color.FromArgb(22, 101, 52);
            lblFoodPrice.TextAlign = ContentAlignment.MiddleLeft;
            lblFoodPrice.Size = new Size(Math.Max(70, (w / 2) - pad), 24);
            lblFoodPrice.Location = new Point(pad, bottomRowTop);
            lblFoodPrice.BringToFront();

            lblFoodStock.MaximumSize = Size.Empty;
            lblFoodStock.MinimumSize = Size.Empty;
            lblFoodStock.AutoSize = false;
            lblFoodStock.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblFoodStock.TextAlign = ContentAlignment.MiddleRight;
            lblFoodStock.Size = new Size(Math.Max(85, (w / 2) - pad), 24);
            lblFoodStock.Location = new Point(w - pad - lblFoodStock.Width, bottomRowTop);
            lblFoodStock.BringToFront();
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
