using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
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
        public bool IsVatExempt { get; private set; } = true;

        private decimal _subtotal;
        private string _mode = "None";
        private string _validOwnerPin = "1234";

        private int _baseSummaryTop;
        private int _baseCancelTop;
        private int _baseApplyTop;
        private int _baseFormHeight;

        public frmApplyDiscount(decimal subtotal)
        {
            InitializeComponent();
            _subtotal = subtotal;
            _validOwnerPin = LoadOwnerPinFromDb();

            if (pnlVatBox != null) pnlVatBox.Visible = false;
            if (lblModalVat != null) lblModalVat.Visible = false;
            HideVatLabelsInSummary();

            ModalBackdropHelper.MaskPasswordBox(txtManagerPin);

            cmbCustomType.Items.Clear();
            cmbCustomType.Items.AddRange(new object[]
            {
                "Promo / Voucher (%)",
                "VIP / Loyalty Card (%)",
                "Gift Voucher / Fixed Off (₱)",
                "Store Owner Discount (%) [PIN]",
                "Service Recovery / Comp (₱) [PIN]"
            });

            int vatShift = (pnlVatBox != null && pnlSummaryBox != null)
                ? Math.Max(0, pnlSummaryBox.Top - pnlVatBox.Top)
                : 0;

            _baseSummaryTop = pnlSummaryBox.Top - vatShift;
            _baseCancelTop = btnCancel.Top - vatShift;
            _baseApplyTop = guna2Button1.Top - vatShift;
            _baseFormHeight = this.Height - vatShift;

            cmbCustomType.SelectedIndex = 0;

            SetMode("None");

            btnNoDiscount.Click += (s, e) => SetMode("None");
            btnSenior.Click += (s, e) => SetMode("Senior Citizen 20%");
            btnPwd.Click += (s, e) => SetMode("PWD 20%");
            btnCustom.Click += (s, e) =>
            {
                txtManagerPin.Clear();
                SetMode("Custom");
            };

            cmbCustomType.SelectedIndexChanged += (s, e) =>
            {
                bool isPercent = IsSelectedCustomPercent();
                lblCustomInputTitle.Text = isPercent ? "Percent (%)" : "Amount (₱)";
                numCustomValue.Maximum = isPercent ? 100 : Math.Max(100000, _subtotal);
                if (isPercent && numCustomValue.Value > 100) numCustomValue.Value = 100;
                txtManagerPin.Clear();
                Recalculate();
            };

            numCustomValue.ValueChanged += (s, e) => Recalculate();
            txtManagerPin.TextChanged += (s, e) => Recalculate();

            btnCancel.Click += (s, e) => this.Close();
            guna2Button1.Click += (s, e) => { this.DialogResult = DialogResult.OK; this.Close(); };
        }

        private string LoadOwnerPinFromDb()
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    object val = new SqlCommand("SELECT TOP 1 manager_pin FROM dbo.restaurant_settings WHERE id = 1", conn).ExecuteScalar();
                    string pin = val?.ToString().Trim();
                    if (!string.IsNullOrEmpty(pin)) return pin;
                }
            }
            catch { }
            return "1234";
        }

        private void HideVatLabelsInSummary()
        {
            if (pnlSummaryBox == null) return;
            foreach (Control c in pnlSummaryBox.Controls)
            {
                if (c is Label lbl && !string.IsNullOrWhiteSpace(lbl.Text) &&
                    lbl.Text.IndexOf("VAT", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    lbl.Visible = false;
                }
            }
        }

        private bool IsSelectedCustomPercent()
        {
            string sel = cmbCustomType.SelectedItem?.ToString() ?? "";
            return sel.Contains("(%)");
        }

        private bool RequiresManagerPin()
        {
            string sel = cmbCustomType.SelectedItem?.ToString() ?? "";
            return sel.Contains("[PIN]") || sel.Contains("Owner") || sel.Contains("Comp");
        }

        private string GetShortCustomCategory()
        {
            string sel = cmbCustomType.SelectedItem?.ToString() ?? "Custom";
            int idx = sel.IndexOf('(');
            return idx > 0 ? sel.Substring(0, idx).Trim() : sel;
        }

        private void SetMode(string mode)
        {
            _mode = mode;

            StyleOptionCard(btnNoDiscount, mode == "None");
            StyleOptionCard(btnSenior, mode == "Senior Citizen 20%");
            StyleOptionCard(btnPwd, mode == "PWD 20%");
            StyleOptionCard(btnCustom, mode == "Custom");

            bool showCustom = (mode == "Custom");
            pnlCustomRow.Visible = showCustom;

            int customHeight = showCustom ? 0 : Math.Max(0, (pnlVatBox != null ? pnlVatBox.Top : _baseSummaryTop) - pnlCustomRow.Top);

            pnlSummaryBox.Top = _baseSummaryTop - customHeight;
            btnCancel.Top = _baseCancelTop - customHeight;
            guna2Button1.Top = _baseApplyTop - customHeight;
            this.Height = _baseFormHeight - customHeight;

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
            if (_mode == "Senior Citizen 20%" || _mode == "PWD 20%")
            {
                DiscountAmount = Math.Round(_subtotal * 0.20m, 2);
                SelectedDiscountLabel = _mode;
                guna2Button1.Enabled = true;
            }
            else if (_mode == "Custom")
            {
                bool pinRequired = RequiresManagerPin();
                txtManagerPin.Enabled = pinRequired;
                txtManagerPin.PlaceholderText = pinRequired ? "Required PIN" : "No PIN needed";

                bool isAuthorized = !pinRequired || (txtManagerPin.Text.Trim() == _validOwnerPin);
                guna2Button1.Enabled = isAuthorized;

                if (isAuthorized)
                {
                    string catName = GetShortCustomCategory();
                    if (IsSelectedCustomPercent())
                    {
                        decimal pct = Math.Min(100m, numCustomValue.Value);
                        DiscountAmount = Math.Round(_subtotal * (pct / 100m), 2);
                        SelectedDiscountLabel = $"{catName} ({pct:0.##}%)";
                    }
                    else
                    {
                        DiscountAmount = Math.Min(_subtotal, numCustomValue.Value);
                        SelectedDiscountLabel = $"{catName} (-₱{DiscountAmount:N2})";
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

            IsVatExempt = true;
            VatAmount = 0m;
            FinalTotal = Math.Max(0m, _subtotal - DiscountAmount);

            lblModalSubtotal.Text = $"₱{_subtotal:N2}";
            lblModalDiscount.Text = $"-₱{DiscountAmount:N2}";
            lblModalDiscount.ForeColor = DiscountAmount > 0 ? Color.Firebrick : Color.DimGray;
            lblModalTotal.Text = $"₱{FinalTotal:N2}";
        }
    }
}
