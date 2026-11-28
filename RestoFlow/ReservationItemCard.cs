using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ReservationItemCard : UserControl
    {
        public int ReservationId { get; private set; }
        public int TableId { get; private set; }
        public event EventHandler OnCancelClicked;

        public ReservationItemCard()
        {
            InitializeComponent();
            btnCancelRes.Click += (s, e) => OnCancelClicked?.Invoke(this, EventArgs.Empty);
            this.Load += (s, e) => ApplyRoundedCorners(this, 16);
            this.Resize += (s, e) => ApplyRoundedCorners(this, 16);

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


        public void BindReservation(int resId, int tableId, string time, string tableNum, string guestName, int partySize, string status)
        {
            ReservationId = resId;
            TableId = tableId;

            lblResTime.Text = time;
            lblResTable.Text = $"Table {tableNum}";
            lblResGuest.Text = guestName;
            lblResGuestsCount.Text = $"{partySize} guests";
            lblStatusBadge.Text = status;
        }
    }
}
