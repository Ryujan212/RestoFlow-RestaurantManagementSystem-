using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class frmApplyDiscount : Form
    {
        public string SelectedDiscountLabel { get; private set; } = "Add discount";
        public decimal DiscountAmount { get; private set; } = 0m;
        public decimal VatAmount { get; private set; } = 0m;
        public decimal FinalTotal { get; private set; } = 0m;
        public bool IsVatExempt { get; private set; } = false;

        private decimal _subtotal;
        private string _mode = "None";

        // Store original positions from Designer (when pnlCustomRow is visible)
        private int _origVatTop;
        private int _origSummaryTop;
        private int _origCancelTop;
        private int _origApplyTop;
        private int _origFormHeight;

        public frmApplyDiscount(decimal subtotal)
        {
            InitializeComponent();
            _subtotal = subtotal;

            // Capture the Designer Y positions before collapsing pnlCustomRow
            _origVatTop = pnlVatBox.Top;
            _origSummaryTop = pnlSummaryBox.Top;
            _origCancelTop = btnCancel.Top;
            _origApplyTop = guna2Button1.Top;
            _origFormHeight = this.Height;

            if (cmbCustomType.Items.Count > 0) cmbCustomType.SelectedIndex = 0;

            SetMode("None", false);

            btnNoDiscount.Click += (s, e) => SetMode("None", false);
            btnSenior.Click += (s, e) => SetMode("Senior Citizen 20%", true);
            btnPwd.Click += (s, e) => SetMode("PWD 20%", true);
            btnCustom.Click += (s, e) =>
            {
                txtManagerPin.Clear();
                SetMode("Custom", tglVatExempt.Checked);
            };

            cmbCustomType.SelectedIndexChanged += (s, e) =>
            {
                lblCustomInputTitle.Text = cmbCustomType.SelectedIndex == 0 ? "Percent (%)" : "Amount (₱)";
                Recalculate();
            };

            numCustomValue.ValueChanged += (s, e) => Recalculate();
            txtManagerPin.TextChanged += (s, e) => Recalculate();
            tglVatExempt.CheckedChanged += (s, e) => Recalculate();

            btnCancel.Click += (s, e) => this.Close();
            guna2Button1.Click += (s, e) => { this.DialogResult = DialogResult.OK; this.Close(); };
        }

        private void SetMode(string mode, bool vatExempt)
        {
            _mode = mode;
            tglVatExempt.Checked = vatExempt;

            // Highlight only the active option card (Base44 style)
            StyleOptionCard(btnNoDiscount, mode == "None");
            StyleOptionCard(btnSenior, mode == "Senior Citizen 20%");
            StyleOptionCard(btnPwd, mode == "PWD 20%");
            StyleOptionCard(btnCustom, mode == "Custom");

            bool showCustom = (mode == "Custom");
            pnlCustomRow.Visible = showCustom;

            // Calculate how much vertical space to collapse when Custom row is hidden
            int offset = showCustom ? 0 : (_origVatTop - pnlCustomRow.Top);

            pnlVatBox.Top = _origVatTop - offset;
            pnlSummaryBox.Top = _origSummaryTop - offset;
            btnCancel.Top = _origCancelTop - offset;
            guna2Button1.Top = _origApplyTop - offset;
            this.Height = _origFormHeight - offset;

            Recalculate();
        }

        private void StyleOptionCard(Guna2Button btn, bool isActive)
        {
            btn.FillColor = isActive ? Color.FromArgb(255, 245, 236) : Color.White;
            btn.BorderColor = isActive ? Color.FromArgb(249, 115, 22) : Color.FromArgb(228, 224, 220);
            btn.BorderThickness = isActive ? 2 : 1;
            btn.ForeColor = Color.FromArgb(35, 32, 30);
        }

        private void Recalculate()
        {
            IsVatExempt = tglVatExempt.Checked;

            if (_mode == "Senior Citizen 20%" || _mode == "PWD 20%")
            {
                DiscountAmount = Math.Round(_subtotal * 0.20m, 2);
                SelectedDiscountLabel = _mode;
                guna2Button1.Enabled = true;
            }
            else if (_mode == "Custom")
            {
                bool isPinValid = (txtManagerPin.Text.Trim() == "1234");
                guna2Button1.Enabled = isPinValid;

                if (isPinValid)
                {
                    if (cmbCustomType.SelectedIndex == 0)
                    {
                        decimal pct = Math.Min(100m, numCustomValue.Value);
                        DiscountAmount = Math.Round(_subtotal * (pct / 100m), 2);
                        SelectedDiscountLabel = $"Custom ({pct:0.##}%)";
                    }
                    else
                    {
                        DiscountAmount = Math.Min(_subtotal, numCustomValue.Value);
                        SelectedDiscountLabel = $"Custom (-₱{DiscountAmount:N2})";
                    }
                }
                else
                {
                    DiscountAmount = 0m;
                    SelectedDiscountLabel = "Add discount";
                }
            }
            else
            {
                DiscountAmount = 0m;
                SelectedDiscountLabel = "Add discount";
                guna2Button1.Enabled = true;
            }

            decimal netAmount = Math.Max(0m, _subtotal - DiscountAmount);
            VatAmount = IsVatExempt ? 0m : Math.Round(netAmount * 0.12m, 2);
            FinalTotal = netAmount + VatAmount;

            lblModalSubtotal.Text = $"₱{_subtotal:N2}";
            lblModalDiscount.Text = $"-₱{DiscountAmount:N2}";
            lblModalDiscount.ForeColor = DiscountAmount > 0 ? Color.Firebrick : Color.DimGray;
            lblModalVat.Text = IsVatExempt ? "Exempt" : $"₱{VatAmount:N2}";
            lblModalTotal.Text = $"₱{FinalTotal:N2}";
        }
    }
}
