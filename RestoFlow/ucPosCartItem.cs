using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ucPosCartItem : UserControl
    {
        public int MenuItemId { get; private set; }
        public string ItemName { get; private set; }
        public decimal UnitPrice { get; private set; }
        public int Quantity { get; private set; }
        public int MaxStock { get; private set; }
        public decimal LineSubtotal => UnitPrice * Quantity;

        public event EventHandler OnCartUpdated;
        public event EventHandler OnItemRemoved;

        public ucPosCartItem()
        {
            InitializeComponent();

            this.Load += (s, e) => { AdjustInnerLayout(); ApplyRoundedCorners(this, 12); };
            this.Resize += (s, e) => { AdjustInnerLayout(); ApplyRoundedCorners(this, 12); };

            btnPlus.Click += (s, e) =>
            {
                if (Quantity < MaxStock)
                {
                    Quantity++;
                    RefreshLabels();
                    OnCartUpdated?.Invoke(this, EventArgs.Empty);
                }
                else
                {
                    MessageBox.Show($"Only {MaxStock} left in stock.", "Stock Limit", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            btnMinus.Click += (s, e) =>
            {
                if (Quantity > 1)
                {
                    Quantity--;
                    RefreshLabels();
                    OnCartUpdated?.Invoke(this, EventArgs.Empty);
                }
                else
                {
                    OnItemRemoved?.Invoke(this, EventArgs.Empty);
                }
            };

            btnRemoveItem.Click += (s, e) => OnItemRemoved?.Invoke(this, EventArgs.Empty);
        }

        private void AdjustInnerLayout()
        {
            int w = this.ClientSize.Width;
            if (w <= 80) return;

            int rightPad = 8;

            // 1. Pin red trash button at the far right
            if (btnRemoveItem != null)
            {
                btnRemoveItem.Left = w - btnRemoveItem.Width - rightPad;
            }

            // 2. Wide subtotal label (84px) so ₱4,950.00 / ₱99,999.00 NEVER clips the .00
            int priceRightEdge = btnRemoveItem != null ? btnRemoveItem.Left - 4 : (w - rightPad);
            if (lblCartSubtota != null)
            {
                lblCartSubtota.AutoSize = false;
                lblCartSubtota.Width = 84;
                lblCartSubtota.TextAlign = ContentAlignment.MiddleRight;
                lblCartSubtota.Left = priceRightEdge - lblCartSubtota.Width;
            }

            // 3. Place +, qty (34px wide for 100+ digits), and - buttons to the left of subtotal
            int subtotalLeft = lblCartSubtota != null ? lblCartSubtota.Left : priceRightEdge;
            if (btnPlus != null && lblCartQty != null && btnMinus != null)
            {
                btnPlus.Left = subtotalLeft - btnPlus.Width - 4;
                lblCartQty.AutoSize = false;
                lblCartQty.Width = 34;
                lblCartQty.TextAlign = ContentAlignment.MiddleCenter;
                lblCartQty.Left = btnPlus.Left - lblCartQty.Width - 1;
                btnMinus.Left = lblCartQty.Left - btnMinus.Width - 1;
            }

            // 4. Trim item name cleanly before the minus button
            int controlsLeft = btnMinus != null ? btnMinus.Left : subtotalLeft;
            if (lblCartItemName != null)
            {
                lblCartItemName.AutoSize = false;
                lblCartItemName.Width = Math.Max(55, controlsLeft - lblCartItemName.Left - 6);
                lblCartItemName.AutoEllipsis = true;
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

        public void SetCartItem(int id, string name, decimal unitPrice, int qty, int maxStock)
        {
            MenuItemId = id;
            ItemName = name;
            UnitPrice = unitPrice;
            Quantity = qty;
            MaxStock = maxStock;

            lblCartItemName.Text = name;
            lblCartUnitPrice.Text = $"₱{unitPrice:N2} each";
            RefreshLabels();
            AdjustInnerLayout();
        }

        public void IncrementQty()
        {
            if (Quantity < MaxStock)
            {
                Quantity++;
                RefreshLabels();
            }
        }

        private void RefreshLabels()
        {
            lblCartQty.Text = Quantity.ToString();
            lblCartSubtota.Text = $"₱{LineSubtotal:N2}";
        }
    }
}
