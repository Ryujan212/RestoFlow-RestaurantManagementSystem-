using System;
using System.Drawing;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmOwnerPinModal : Form
    {
        public string EnteredPin => txtOwnerPin.Text.Trim();

        public frmOwnerPinModal()
        {
            InitializeComponent();
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.None;

            lblPinTitle.AutoSize = false;
            lblPinTitle.AutoEllipsis = false;
            lblPinTitle.TextAlign = ContentAlignment.MiddleCenter;
            lblPinTitle.Left = 16;
            lblPinTitle.Width = this.ClientSize.Width - 32;
            lblPinTitle.Height = 32;
            lblPinTitle.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);

            lblPinSubtitle.AutoSize = false;
            lblPinSubtitle.AutoEllipsis = false;
            lblPinSubtitle.TextAlign = ContentAlignment.MiddleCenter;
            lblPinSubtitle.Left = 16;
            lblPinSubtitle.Width = this.ClientSize.Width - 32;
            lblPinSubtitle.Height = 36;
            lblPinSubtitle.Font = new Font("Segoe UI", 8.8F, FontStyle.Regular);

            txtOwnerPin.MaxLength = 4;
            txtOwnerPin.PasswordChar = '●';

            btnCancel.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };

            btnConfirmPin.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtOwnerPin.Text))
                {
                    MessageBox.Show("Please enter the 4-digit Store Owner PIN.", "PIN Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtOwnerPin.Focus();
                    return;
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            };
        }
    }
}
