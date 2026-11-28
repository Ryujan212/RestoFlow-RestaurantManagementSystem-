using System;
using System.Drawing;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ucDashMiniTable : UserControl
    {
        public ucDashMiniTable()
        {
            InitializeComponent();
        }

        public void SetMiniTable(string tableNum, int seats, string status)
        {
            lblMiniTableNum.Text = $"T{tableNum}";
            lblMiniTableSeats.Text = $"{seats} seats";

            string st = status.Trim().ToLower();
            if (st == "available")
            {
                pnlMiniCard.FillColor = Color.FromArgb(240, 253, 244);
                pnlMiniCard.BorderColor = Color.FromArgb(187, 247, 208);
                lblMiniTableNum.ForeColor = Color.ForestGreen;
            }
            else if (st == "occupied")
            {
                pnlMiniCard.FillColor = Color.FromArgb(255, 247, 237);
                pnlMiniCard.BorderColor = Color.FromArgb(254, 215, 170);
                lblMiniTableNum.ForeColor = Color.DarkOrange;
            }
            else if (st == "reserved")
            {
                pnlMiniCard.FillColor = Color.FromArgb(239, 246, 255);
                pnlMiniCard.BorderColor = Color.FromArgb(191, 219, 254);
                lblMiniTableNum.ForeColor = Color.DodgerBlue;
            }
            else
            {
                pnlMiniCard.FillColor = Color.WhiteSmoke;
                pnlMiniCard.BorderColor = Color.Gainsboro;
                lblMiniTableNum.ForeColor = Color.DimGray;
            }
        }
    }
}
