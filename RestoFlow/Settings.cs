using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class Settings : UserControl
    {
        public Settings()
        {
            InitializeComponent();
            this.Load += (s, e) => LoadSettingsData();
            this.VisibleChanged += (s, e) => { if (this.Visible) LoadSettingsData(); };

            btnSaveChanges.Click += BtnSaveChanges_Click;
            btnUpdatePin.Click += BtnUpdatePin_Click;
            btnSettingsLogout.Click += BtnSettingsLogout_Click;
        }

        public void SetLoggedInUser(string fullName, string role)
        {
            AppSession.Instance.SetCurrentUser(fullName, role);
            if (lblAccountName != null) lblAccountName.Text = AppSession.Instance.LoggedInUser;
            if (lblAccountRole != null) lblAccountRole.Text = AppSession.Instance.LoggedInRole.ToLower();
        }

        public void LoadSettingsData()
        {
            if (lblAccountName != null && !string.IsNullOrEmpty(AppSession.Instance.LoggedInUser))
                lblAccountName.Text = AppSession.Instance.LoggedInUser;
            if (lblAccountRole != null && !string.IsNullOrEmpty(AppSession.Instance.LoggedInRole))
                lblAccountRole.Text = AppSession.Instance.LoggedInRole.ToLower();

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT TOP 1 
                            restaurant_name, 
                            ISNULL(address, '') AS address, 
                            ISNULL(contact_number, '') AS contact_number, 
                            vat_rate, 
                            ISNULL(receipt_footer, '') AS receipt_footer, 
                            manager_pin 
                        FROM dbo.restaurant_settings 
                        WHERE id = 1";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            txtRestoName.Text = r["restaurant_name"].ToString();
                            txtAddress.Text = r["address"].ToString();
                            txtContact.Text = r["contact_number"].ToString();
                            numVatRate.Value = Convert.ToDecimal(r["vat_rate"]);
                            txtFooter.Text = r["receipt_footer"].ToString();

                            string pin = r["manager_pin"].ToString();
                            lblCurrentPin.Text = "Current PIN:  " + string.Join(" ", pin.ToCharArray());
                        }
                    }
                }
            }
            catch { }
        }

        private void BtnSaveChanges_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtRestoName.Text))
            {
                MessageBox.Show("Restaurant name is required.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string sql = @"
                        UPDATE dbo.restaurant_settings
                        SET restaurant_name = @name,
                            address = @addr,
                            contact_number = @contact,
                            vat_rate = @vat,
                            receipt_footer = @footer
                        WHERE id = 1";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", txtRestoName.Text.Trim());
                        cmd.Parameters.AddWithValue("@addr", txtAddress.Text.Trim());
                        cmd.Parameters.AddWithValue("@contact", txtContact.Text.Trim());
                        cmd.Parameters.AddWithValue("@vat", numVatRate.Value);
                        cmd.Parameters.AddWithValue("@footer", txtFooter.Text.Trim());
                        cmd.ExecuteNonQuery();
                    }
                }

                // Sync the updated settings across the Singleton instance
                AppSession.Instance.RefreshSettings();
                ToastNotification.Show(this, "Settings saved.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving settings: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnUpdatePin_Click(object sender, EventArgs e)
        {
            string newPin = txtManagerPin.Text.Trim();
            if (newPin.Length != 4 || !int.TryParse(newPin, out _))
            {
                MessageBox.Show("Please enter a valid 4-digit numeric PIN.", "Invalid PIN", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("UPDATE dbo.restaurant_settings SET manager_pin = @pin WHERE id = 1", conn))
                    {
                        cmd.Parameters.AddWithValue("@pin", newPin);
                        cmd.ExecuteNonQuery();
                    }
                }

                lblCurrentPin.Text = "Current PIN:  " + string.Join(" ", newPin.ToCharArray());
                txtManagerPin.Clear();
                ToastNotification.Show(this, "Manager PIN updated.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating PIN: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnSettingsLogout_Click(object sender, EventArgs e)
        {
            Form mainForm = this.FindForm();
            if (mainForm != null)
            {
                LoginPage login = new LoginPage();
                login.Show();
                mainForm.Hide();
            }
        }

        private void Settings_Load(object sender, EventArgs e) { }
        private void guna2Button3_Click(object sender, EventArgs e) { }
        private void label16_Click(object sender, EventArgs e) { }
    }
}
