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

        private TextBox _txtQty;
        private bool _updatingQtyText = false;

        public ucPosCartItem()
        {
            InitializeComponent();
            this.DoubleBuffered = true;

            BuildTypeableQuantityBox();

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
                    ModalBackdropHelper.ShowToast($"Max available stock is {MaxStock}.", isWarning: true);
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

            btnVoidItem.Click += (s, e) => OnItemRemoved?.Invoke(this, EventArgs.Empty);
        }

        private void BuildTypeableQuantityBox()
        {
            if (lblCartQty == null) return;

            lblCartQty.Visible = false;

            _txtQty = new TextBox
            {
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 28, 26),
                BackColor = Color.FromArgb(245, 243, 240),
                BorderStyle = BorderStyle.None,
                TextAlign = HorizontalAlignment.Center,
                MaxLength = 4,
                Size = new Size(42, 18),
                Text = "1",
                Cursor = Cursors.IBeam
            };

            _txtQty.Enter += (s, e) => _txtQty.SelectAll();
            _txtQty.MouseUp += (s, e) =>
            {
                if (_txtQty.SelectionLength == 0) _txtQty.SelectAll();
            };

            _txtQty.KeyPress += (s, e) =>
            {
                if (e.KeyChar == (char)Keys.Enter)
                {
                    e.Handled = true;
                    CommitTypedQuantity(finalCommit: true);
                    this.Parent?.Focus();
                    return;
                }
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true;
                }
            };

            _txtQty.TextChanged += (s, e) =>
            {
                if (_updatingQtyText) return;
                CommitTypedQuantity(finalCommit: false);
            };

            _txtQty.Leave += (s, e) =>
            {
                CommitTypedQuantity(finalCommit: true);
            };

            this.Controls.Add(_txtQty);
            _txtQty.BringToFront();
        }

        private void CommitTypedQuantity(bool finalCommit)
        {
            if (_txtQty == null) return;
            string raw = _txtQty.Text.Trim();

            if (string.IsNullOrEmpty(raw))
            {
                if (finalCommit)
                {
                    Quantity = Math.Min(1, MaxStock);
                    RefreshLabels();
                    OnCartUpdated?.Invoke(this, EventArgs.Empty);
                }
                return;
            }

            if (int.TryParse(raw, out int typedQty))
            {
                if (typedQty <= 0)
                {
                    if (finalCommit)
                    {
                        Quantity = Math.Min(1, MaxStock);
                        RefreshLabels();
                        OnCartUpdated?.Invoke(this, EventArgs.Empty);
                    }
                    return;
                }

                if (typedQty > MaxStock)
                {
                    int clamped = Math.Max(1, MaxStock);
                    Quantity = clamped;
                    lblCartSubtota.Text = $"₱{LineSubtotal:N2}";
                    OnCartUpdated?.Invoke(this, EventArgs.Empty);
                    ModalBackdropHelper.ShowToast($"Only {MaxStock} left in stock for {ItemName}.", isWarning: true);

                    if (_txtQty.IsHandleCreated)
                    {
                        _txtQty.BeginInvoke((Action)(() =>
                        {
                            if (_txtQty.IsDisposed) return;
                            _updatingQtyText = true;
                            _txtQty.Text = clamped.ToString();
                            _txtQty.SelectionStart = _txtQty.Text.Length;
                            _updatingQtyText = false;
                        }));
                    }
                    return;
                }

                if (Quantity != typedQty)
                {
                    Quantity = typedQty;
                    lblCartSubtota.Text = $"₱{LineSubtotal:N2}";
                    OnCartUpdated?.Invoke(this, EventArgs.Empty);
                }
                else if (finalCommit)
                {
                    RefreshLabels();
                }
            }
        }

        private void AdjustInnerLayout()
        {
            int w = this.ClientSize.Width;
            if (w <= 80) return;

            int rightPad = 8;

            if (btnVoidItem != null)
            {
                btnVoidItem.Left = w - btnVoidItem.Width - rightPad;
            }

            int priceRightEdge = btnVoidItem != null ? btnVoidItem.Left - 4 : (w - rightPad);
            if (lblCartSubtota != null)
            {
                lblCartSubtota.AutoSize = false;
                lblCartSubtota.Width = 84;
                lblCartSubtota.TextAlign = ContentAlignment.MiddleRight;
                lblCartSubtota.Left = priceRightEdge - lblCartSubtota.Width;
            }

            int subtotalLeft = lblCartSubtota != null ? lblCartSubtota.Left : priceRightEdge;
            if (btnPlus != null && btnMinus != null)
            {
                btnPlus.Left = subtotalLeft - btnPlus.Width - 4;

                int qtyW = 42;
                int qtyLeft = btnPlus.Left - qtyW - 2;
                int qtyTop = btnPlus.Top + Math.Max(0, (btnPlus.Height - 18) / 2);

                if (lblCartQty != null)
                {
                    lblCartQty.AutoSize = false;
                    lblCartQty.Width = qtyW;
                    lblCartQty.Left = qtyLeft;
                }

                if (_txtQty != null)
                {
                    _txtQty.Size = new Size(qtyW, 18);
                    _txtQty.Location = new Point(qtyLeft, qtyTop);
                }

                btnMinus.Left = qtyLeft - btnMinus.Width - 2;
            }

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
            MaxStock = Math.Max(0, maxStock);
            Quantity = Math.Min(Math.Max(1, qty), Math.Max(1, MaxStock));

            string displayTitle = name;
            string sizeTag = "";
            int openParen = name.LastIndexOf('(');
            int closeParen = name.LastIndexOf(')');
            if (openParen > 0 && closeParen > openParen)
            {
                displayTitle = name.Substring(0, openParen).Trim();
                sizeTag = name.Substring(openParen + 1, closeParen - openParen - 1).Trim();
            }

            lblCartItemName.Text = displayTitle;
            lblCartUnitPrice.Text = string.IsNullOrEmpty(sizeTag)
                ? $"₱{unitPrice:N2} each"
                : $"₱{unitPrice:N2}  •  {sizeTag}";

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
            else
            {
                ModalBackdropHelper.ShowToast($"Only {MaxStock} left in stock for {ItemName}.", isWarning: true);
            }
        }

        private void RefreshLabels()
        {
            _updatingQtyText = true;
            if (lblCartQty != null) lblCartQty.Text = Quantity.ToString();
            if (_txtQty != null) _txtQty.Text = Quantity.ToString();
            _updatingQtyText = false;
            lblCartSubtota.Text = $"₱{LineSubtotal:N2}";
        }
    }
}