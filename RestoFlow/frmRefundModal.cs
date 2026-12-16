using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmRefundModal : Form
    {
        public string SelectedRefundReason { get; private set; } = "";
        public string RefundExplanation { get; private set; } = "";

        public frmRefundModal()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.None;

            cmbRefundReason.Items.Clear();
            cmbRefundReason.Items.AddRange(new object[]
            {
                "Customer Returned / Dissatisfied with Food",
                "Wrong Item / Order Served",
                "Delayed Order / Kitchen Issue",
                "Duplicate Payment / Overcharged",
                "Other Reason"
            });
            cmbRefundReason.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            cmbRefundReason.SelectedIndexChanged += CmbRefundReason_SelectedIndexChanged;
            cmbRefundReason.SelectedIndex = 0;

            txtOwnerPin.MaxLength = 4;
            txtOwnerPin.PasswordChar = '●';

            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            btnConfirmRefund.Click += BtnConfirmRefund_Click;
        }

        private void CmbRefundReason_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool isOther = string.Equals(cmbRefundReason.SelectedItem?.ToString(), "Other Reason", StringComparison.OrdinalIgnoreCase);
            if (isOther)
            {
                lblExplanation.Text = "Specify Other Reason & Details (Required):";
                txtExplanation.PlaceholderText = "Please specify the exact reason for this refund...";
                txtExplanation.Focus();
            }
            else
            {
                lblExplanation.Text = "Explanation / Details (Required):";
                txtExplanation.PlaceholderText = "Explain why this paid order is being refunded...";
            }
        }

        public frmRefundModal(int orderId) : this()
        {
            lblRefundTitle.AutoSize = false;
            lblRefundTitle.AutoEllipsis = false;
            lblRefundTitle.TextAlign = ContentAlignment.MiddleCenter;
            lblRefundTitle.Left = 16;
            lblRefundTitle.Top = 10;
            lblRefundTitle.Width = this.ClientSize.Width - 32;
            lblRefundTitle.Height = 42;
            lblRefundTitle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblRefundTitle.Text = "Refund Transaction — Order #" + orderId;
        }

        private void BtnConfirmRefund_Click(object sender, EventArgs e)
        {
            bool isOther = string.Equals(cmbRefundReason.SelectedItem?.ToString(), "Other Reason", StringComparison.OrdinalIgnoreCase);

            if (string.IsNullOrWhiteSpace(txtExplanation.Text))
            {
                MessageBox.Show(
                    isOther ? "Please specify the other reason in the details box." : "Please enter an explanation for this refund.",
                    "Details Required",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                txtExplanation.Focus();
                return;
            }

            string validPin = "1234";
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    object val = new SqlCommand("SELECT TOP 1 manager_pin FROM dbo.restaurant_settings WHERE id = 1", conn).ExecuteScalar();
                    string dbPin = val?.ToString().Trim();
                    if (!string.IsNullOrEmpty(dbPin)) validPin = dbPin;
                }
            }
            catch { }

            if (txtOwnerPin.Text.Trim() != validPin)
            {
                MessageBox.Show("Invalid Store Owner PIN.", "Authorization Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtOwnerPin.Clear();
                txtOwnerPin.Focus();
                return;
            }

            SelectedRefundReason = isOther
                ? "Other: " + txtExplanation.Text.Trim()
                : (cmbRefundReason.SelectedItem?.ToString() ?? "Customer Refund");
            RefundExplanation = txtExplanation.Text.Trim();
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
