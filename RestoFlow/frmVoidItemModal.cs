using System;
using System.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmVoidItemModal : Form
    {
        public string SelectedVoidReason { get; private set; } = "";

        public frmVoidItemModal()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.None;

            cmbVoidReason.Items.Clear();
            cmbVoidReason.Items.AddRange(new object[]
            {
                "Customer Changed Mind / Cancelled",
                "Wrong Item / Quantity Encoded",
                "Duplicate Item Added"
            });
            cmbVoidReason.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            cmbVoidReason.SelectedIndex = 0;

            txtOwnerPin.MaxLength = 4;
            txtOwnerPin.PasswordChar = '●';

            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            btnConfirmVoid.Click += BtnConfirmVoid_Click;
        }

        public frmVoidItemModal(string itemName, int qty) : this()
        {
            string fullTitle = "Void Item — " + qty + "x " + itemName;
            lblVoidTitle.AutoSize = false;
            lblVoidTitle.AutoEllipsis = false;
            lblVoidTitle.TextAlign = ContentAlignment.MiddleCenter;
            lblVoidTitle.Left = 16;
            lblVoidTitle.Top = 10;
            lblVoidTitle.Width = this.ClientSize.Width - 32;
            lblVoidTitle.Height = 44;
            lblVoidTitle.Font = new Font("Segoe UI", fullTitle.Length > 34 ? 9.8F : 11F, FontStyle.Bold);
            lblVoidTitle.Text = fullTitle;
        }

        private void BtnConfirmVoid_Click(object sender, EventArgs e)
        {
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

            SelectedVoidReason = cmbVoidReason.SelectedItem?.ToString() ?? "Voided Item";
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
