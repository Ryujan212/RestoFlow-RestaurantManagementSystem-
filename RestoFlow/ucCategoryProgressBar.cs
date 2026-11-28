using System;
using System.Drawing;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ucCategoryProgressBar : UserControl
    {
        public ucCategoryProgressBar()
        {
            InitializeComponent();
            this.Resize += (s, e) => AdjustLayout();
        }

        private void AdjustLayout()
        {
            if (lblCatPercent != null)
            {
                lblCatPercent.AutoSize = false;
                lblCatPercent.Width = 140;
                lblCatPercent.TextAlign = ContentAlignment.MiddleRight;
                lblCatPercent.Left = this.ClientSize.Width - lblCatPercent.Width - 4;
            }
            if (pbCatProgress != null)
            {
                pbCatProgress.Left = 4;
                pbCatProgress.Width = Math.Max(60, this.ClientSize.Width - 8);
            }
        }

        public void SetCategoryData(string categoryName, decimal revenue, int percentage)
        {
            AdjustLayout();
            lblCatName.Text = categoryName;
            int targetPct = Math.Min(100, Math.Max(0, percentage));

            if (targetPct == 0)
            {
                pbCatProgress.Value = 0;
                lblCatPercent.Text = $"₱{revenue:N2} (0%)";
                return;
            }

            pbCatProgress.Value = 0;
            lblCatPercent.Text = "₱0.00 (0%)";

            int steps = 24;
            int currentStep = 0;
            Timer animTimer = new Timer { Interval = 16 };
            animTimer.Tick += (s, e) =>
            {
                currentStep++;
                double progress = 1.0 - Math.Pow(1.0 - ((double)currentStep / steps), 3);

                if (currentStep >= steps)
                {
                    progress = 1.0;
                    animTimer.Stop();
                    animTimer.Dispose();
                }

                if (!this.IsDisposed)
                {
                    int curPct = (int)Math.Round(targetPct * progress);
                    decimal curRev = revenue * (decimal)progress;
                    pbCatProgress.Value = Math.Min(100, Math.Max(0, curPct));
                    lblCatPercent.Text = $"₱{curRev:N2} ({curPct}%)";
                }
            };
            animTimer.Start();
        }
    }
}
