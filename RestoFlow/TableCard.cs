using System;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;

namespace RestoFlow
{
    public partial class TableCard : UserControl
    {
        public int TableId { get; private set; }
        public string TableNumber { get; private set; }
        public int Capacity { get; private set; }
        public string Status { get; private set; }
        public string GuestName { get; private set; }

        private Color _baseBorderColor = Color.FromArgb(187, 247, 208);
        private Color _baseFillColor = Color.FromArgb(240, 253, 244);
        private Padding _baseMargin = new Padding(8);
        private bool _isHovered = false;

        public event EventHandler<int> OnRemoveClicked;
        public event EventHandler<(int tableId, string nextStatus)> OnStatusChangeClicked;
        public event EventHandler OnCardClicked;

        public TableCard()
        {
            InitializeComponent();
            this.Load += (s, e) =>
            {
                _baseMargin = this.Margin;
                ApplyRoundedCorners(this, 16);
            };
            this.Resize += (s, e) =>
            {
                ApplyRoundedCorners(this, 16);
                if (btnCardAction != null)
                {
                    btnCardAction.Left = 12;
                    btnCardAction.Width = this.Width - 24;
                }
            };

            AttachCardInteractions(this);
        }

        private void AttachCardInteractions(Control parent)
        {
            if (parent != btnCardAction)
            {
                parent.Cursor = Cursors.Hand;
                parent.Click += (s, e) => OnCardClicked?.Invoke(this, EventArgs.Empty);
            }

            parent.MouseEnter += (s, e) => SetHoverState(true);
            parent.MouseLeave += (s, e) =>
            {
                if (!this.ClientRectangle.Contains(this.PointToClient(Cursor.Position)))
                {
                    SetHoverState(false);
                }
            };

            foreach (Control child in parent.Controls)
            {
                AttachCardInteractions(child);
            }
        }

        private void SetHoverState(bool hovered)
        {
            if (pnlCard == null || this.IsDisposed || _isHovered == hovered) return;
            _isHovered = hovered;

            if (hovered)
            {
                this.Margin = new Padding(
                    _baseMargin.Left,
                    Math.Max(0, _baseMargin.Top - 4),
                    _baseMargin.Right,
                    _baseMargin.Bottom + 4
                );
                pnlCard.BorderThickness = 2;
                pnlCard.BorderColor = Color.FromArgb(249, 115, 22);
                pnlCard.FillColor = ControlPaint.Light(_baseFillColor, 0.15f);
            }
            else
            {
                this.Margin = _baseMargin;
                pnlCard.BorderThickness = 1;
                pnlCard.BorderColor = _baseBorderColor;
                pnlCard.FillColor = _baseFillColor;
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

        public void BindData(int id, string number, int capacity, string status, string waiterName, string guestName, string orderNo, bool isEditingFloorPlan)
        {
            TableId = id;
            TableNumber = number;
            Capacity = capacity;
            Status = status.ToLower().Trim();
            GuestName = guestName ?? "";

            lblTableNumber.Text = $"Table {number}";
            lblSeats.Text = $"{capacity} seats";

            lblWaiterName.Visible = false;
            lblGuestName.Visible = false;
            lblOrderNumber.Visible = false;
            btnCardAction.Visible = false;

            if (Status == "available")
            {
                _baseFillColor = Color.FromArgb(240, 253, 244);
                _baseBorderColor = Color.FromArgb(187, 247, 208);
                pnlStatusColor.BackColor = Color.FromArgb(34, 197, 94);
                lblStatusText.Text = "Available";
                lblStatusText.ForeColor = Color.FromArgb(21, 128, 61);

                lblWaiterName.Text = "Ready for guests";
                lblWaiterName.ForeColor = Color.Gray;
                lblWaiterName.Visible = true;
            }
            else if (Status == "occupied")
            {
                _baseFillColor = Color.FromArgb(255, 247, 237);
                _baseBorderColor = Color.FromArgb(254, 215, 170);
                pnlStatusColor.BackColor = Color.FromArgb(249, 115, 22);
                lblStatusText.Text = "Occupied";
                lblStatusText.ForeColor = Color.FromArgb(194, 65, 12);

                if (!string.IsNullOrWhiteSpace(waiterName))
                {
                    lblWaiterName.Text = waiterName;
                    lblWaiterName.ForeColor = Color.DimGray;
                    lblWaiterName.Visible = true;
                }
                if (!string.IsNullOrWhiteSpace(guestName))
                {
                    lblGuestName.Text = guestName;
                    lblGuestName.ForeColor = Color.Black;
                    lblGuestName.Visible = true;
                }
                if (!string.IsNullOrWhiteSpace(orderNo))
                {
                    lblOrderNumber.Text = $"Order #{orderNo}";
                    lblOrderNumber.ForeColor = Color.Gray;
                    lblOrderNumber.Visible = true;
                }
            }
            else if (Status == "reserved")
            {
                _baseFillColor = Color.FromArgb(239, 246, 255);
                _baseBorderColor = Color.FromArgb(191, 219, 254);
                pnlStatusColor.BackColor = Color.FromArgb(59, 130, 246);
                lblStatusText.Text = "Reserved";
                lblStatusText.ForeColor = Color.FromArgb(29, 78, 216);

                if (!string.IsNullOrWhiteSpace(guestName))
                {
                    lblWaiterName.Text = guestName;
                    lblWaiterName.ForeColor = Color.DimGray;
                    lblWaiterName.Visible = true;
                }
            }
            else
            {
                _baseFillColor = Color.FromArgb(248, 250, 252);
                _baseBorderColor = Color.FromArgb(226, 232, 240);
                pnlStatusColor.BackColor = Color.FromArgb(100, 116, 139);
                lblStatusText.Text = "Cleaning";
                lblStatusText.ForeColor = Color.FromArgb(71, 85, 105);

                lblWaiterName.Text = "Needs table reset";
                lblWaiterName.ForeColor = Color.Gray;
                lblWaiterName.Visible = true;
            }

            pnlCard.FillColor = _baseFillColor;
            pnlCard.BorderColor = _baseBorderColor;
            pnlCard.BorderThickness = 1;

            if (isEditingFloorPlan)
            {
                btnCardAction.Visible = true;
                btnCardAction.Text = "Remove";
                btnCardAction.FillColor = Color.FromArgb(254, 242, 242);
                btnCardAction.ForeColor = Color.Firebrick;
                btnCardAction.BorderThickness = 1;
                btnCardAction.BorderColor = Color.FromArgb(254, 202, 202);
            }
            else if (Status == "occupied")
            {
                btnCardAction.Visible = true;
                btnCardAction.Text = "Guests left · Clean";
                btnCardAction.FillColor = Color.White;
                btnCardAction.ForeColor = Color.Black;
                btnCardAction.BorderThickness = 1;
                btnCardAction.BorderColor = Color.Gainsboro;
            }
            else if (Status == "cleaning")
            {
                btnCardAction.Visible = true;
                btnCardAction.Text = "Mark available";
                btnCardAction.FillColor = Color.FromArgb(240, 253, 244);
                btnCardAction.ForeColor = Color.FromArgb(21, 128, 61);
                btnCardAction.BorderThickness = 1;
                btnCardAction.BorderColor = Color.FromArgb(187, 247, 208);
            }
            else if (Status == "reserved")
            {
                btnCardAction.Visible = true;
                btnCardAction.Text = "Seat guests";
                btnCardAction.FillColor = Color.FromArgb(239, 246, 255);
                btnCardAction.ForeColor = Color.FromArgb(29, 78, 216);
                btnCardAction.BorderThickness = 1;
                btnCardAction.BorderColor = Color.FromArgb(191, 219, 254);
            }

            if (btnCardAction != null)
            {
                btnCardAction.Left = 12;
                btnCardAction.Width = this.Width - 24;
            }

            btnCardAction.Click -= BtnCardAction_Click;
            btnCardAction.Click += BtnCardAction_Click;
        }

        private void BtnCardAction_Click(object sender, EventArgs e)
        {
            if (btnCardAction.Text == "Remove")
            {
                if (Status == "occupied")
                {
                    MessageBox.Show("Cannot remove an occupied table.", "Table Occupied", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                OnRemoveClicked?.Invoke(this, TableId);
            }
            else if (btnCardAction.Text == "Guests left · Clean")
            {
                OnStatusChangeClicked?.Invoke(this, (TableId, "cleaning"));
            }
            else if (btnCardAction.Text == "Mark available")
            {
                OnStatusChangeClicked?.Invoke(this, (TableId, "available"));
            }
            else if (btnCardAction.Text == "Seat guests")
            {
                OnStatusChangeClicked?.Invoke(this, (TableId, "occupied"));
            }
        }
    }
}