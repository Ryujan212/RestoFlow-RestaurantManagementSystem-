using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;

namespace RestoFlow
{
    public partial class ucKitchenOrderCard : UserControl
    {
        public int OrderId { get; private set; }
        public string CurrentStatus { get; private set; }
        public event EventHandler<(int orderId, string nextStatus, int chefId)> OnStatusAdvance;
        public int SelectedChefId => cmbChef.SelectedValue != null ? Convert.ToInt32(cmbChef.SelectedValue) : 0;

        public event EventHandler OnActionClicked;

        public ucKitchenOrderCard()
        {
            InitializeComponent();
            this.BackColor = Color.White;
            this.Load += (s, e) => ApplyRoundedCorners(this, 16);
            this.Resize += (s, e) => ApplyRoundedCorners(this, 16);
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

        public void BindTicket(int orderId, string tableInfo, string waiterName, DateTime createdAt, string itemsText, string status, DataTable dtChefs, int assignedChefId, string assignedChefName)
        {
            OrderId = orderId;
            CurrentStatus = status.Trim().ToLower();

            lblOrderNumber.Text = $"#{orderId}";
            lblTableInfo.Text = tableInfo;
            lblWaiterName.Text = string.IsNullOrWhiteSpace(waiterName) ? "Walk-in" : waiterName;
            lblOrderItems.Text = itemsText;

            // Real-world KDS elapsed timer formatting & SLA color coding
            TimeSpan elapsed = DateTime.Now - createdAt;
            int mins = Math.Max(0, (int)elapsed.TotalMinutes);

            if (createdAt.Date < DateTime.Today || mins >= 180)
            {
                lblElapsedTime.Text = "Delayed";
                pnlTimerBadge.FillColor = Color.FromArgb(254, 226, 226);
                lblElapsedTime.ForeColor = Color.Firebrick;
            }
            else if (mins >= 60)
            {
                int hrs = mins / 60;
                int remMins = mins % 60;
                lblElapsedTime.Text = remMins > 0 ? $"{hrs}h {remMins}m" : $"{hrs}h";
                pnlTimerBadge.FillColor = Color.FromArgb(254, 226, 226);
                lblElapsedTime.ForeColor = Color.Firebrick;
            }
            else if (mins >= 15)
            {
                lblElapsedTime.Text = $"{mins} min";
                pnlTimerBadge.FillColor = Color.FromArgb(254, 226, 226);
                lblElapsedTime.ForeColor = Color.Firebrick;
            }
            else if (mins >= 10)
            {
                lblElapsedTime.Text = $"{mins} min";
                pnlTimerBadge.FillColor = Color.FromArgb(254, 243, 199);
                lblElapsedTime.ForeColor = Color.FromArgb(180, 83, 9);
            }
            else if (mins == 0)
            {
                lblElapsedTime.Text = "Just now";
                pnlTimerBadge.FillColor = Color.FromArgb(220, 252, 231);
                lblElapsedTime.ForeColor = Color.FromArgb(21, 128, 61);
            }
            else
            {
                lblElapsedTime.Text = $"{mins} min";
                pnlTimerBadge.FillColor = Color.FromArgb(243, 244, 246);
                lblElapsedTime.ForeColor = Color.DimGray;
            }

            cmbChef.DisplayMember = "full_name";
            cmbChef.ValueMember = "id";
            cmbChef.DataSource = dtChefs.Copy();

            if (assignedChefId > 0)
                cmbChef.SelectedValue = assignedChefId;
            else
                cmbChef.SelectedIndex = -1;

            if (CurrentStatus == "new")
            {
                cmbChef.Enabled = true;
                btnKitchenAction.Text = "Start cooking";
                btnKitchenAction.FillColor = Color.FromArgb(249, 115, 22);
            }
            else if (CurrentStatus == "preparing")
            {
                cmbChef.Enabled = false;
                btnKitchenAction.Text = "Mark ready";
                btnKitchenAction.FillColor = Color.FromArgb(37, 99, 235);
            }
            else
            {
                cmbChef.Enabled = false;
                btnKitchenAction.Text = "Mark served";
                btnKitchenAction.FillColor = Color.FromArgb(22, 163, 74);
            }

            int extraItemsHeight = Math.Max(0, lblOrderItems.Bottom - 165);
            label4.Top = 185 + extraItemsHeight;
            cmbChef.Top = 180 + extraItemsHeight;
            btnKitchenAction.Top = 232 + extraItemsHeight;
            this.Height = btnKitchenAction.Bottom + 16;
            this.MinimumSize = new Size(340, this.Height);
        }

        private void btnKitchenAction_Click(object sender, EventArgs e)
        {
            if (CurrentStatus == "new" && SelectedChefId == 0)
            {
                MessageBox.Show("Please select a Chef before starting the order.", "Chef Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            OnActionClicked?.Invoke(this, EventArgs.Empty);

            string nextStatus = CurrentStatus == "new" ? "preparing" : (CurrentStatus == "preparing" ? "ready" : "served");
            OnStatusAdvance?.Invoke(this, (OrderId, nextStatus, SelectedChefId));
        }
    }
}
