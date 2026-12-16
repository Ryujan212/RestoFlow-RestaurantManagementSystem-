using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class Settings : UserControl
    {
        public static bool IsVoiceEnabled { get; private set; } = true;
        public static bool IsDarkTheme { get; private set; } = false;

        private bool _isLoadingPrefs = false;

        public Settings()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            HideVatAndSetOwnerLabels();
            WireDesignerToggles();
            AttachSettingsCardsHover();

            this.Load += (s, e) => LoadSettingsData();
            this.VisibleChanged += (s, e) => { if (this.Visible) LoadSettingsData(); };

            btnSaveChanges.Click += BtnSaveChanges_Click;
            btnUpdatePin.Click += BtnUpdatePin_Click;
            btnSettingsLogout.Click += BtnSettingsLogout_Click;
        }

        private void AttachSettingsCardsHover()
        {
            if (pnlProfile != null) CardHoverHelper.AttachKpiCard(pnlProfile, Color.FromArgb(251, 146, 60));
            if (pnlSecurity != null) CardHoverHelper.AttachKpiCard(pnlSecurity, Color.FromArgb(251, 113, 133));
            if (pnlSystemAppearance != null) CardHoverHelper.AttachKpiCard(pnlSystemAppearance, Color.FromArgb(96, 165, 250));
            if (pnlAccount != null) CardHoverHelper.AttachKpiCard(pnlAccount, Color.FromArgb(52, 211, 153));

            if (guna2Panel7 != null)
            {
                guna2Panel7.FillColor = Color.FromArgb(30, 21, 14);
                guna2Panel7.BorderColor = Color.FromArgb(56, 42, 30);
                guna2Panel7.BorderThickness = 1;
            }
            if (label22 != null)
            {
                label22.Text = "Store Owner Security Tip";
                label22.ForeColor = Color.White;
                label22.BackColor = Color.Transparent;
            }
            if (label23 != null && guna2Panel7 != null)
            {
                label23.AutoSize = true;
                label23.MaximumSize = new Size(guna2Panel7.ClientSize.Width - (label23.Left * 2), 0);
                label23.Text = "Keep your 4-digit Owner PIN confidential to protect POS voids, customer refunds, and menu deletions.";
                label23.ForeColor = Color.FromArgb(215, 205, 195);
                label23.BackColor = Color.Transparent;
            }
        }

        public static void CaptureTreeOriginalColors(Control root) { }
        public static void ApplyThemeRecursive(Control root, bool dark) { }

        private void WireDesignerToggles()
        {
            if (tsVoiceAppearance != null)
            {
                tsVoiceAppearance.Cursor = Cursors.Hand;
                tsVoiceAppearance.Checked = IsVoiceEnabled;
                tsVoiceAppearance.CheckedChanged -= TsVoiceAppearance_CheckedChanged;
                tsVoiceAppearance.CheckedChanged += TsVoiceAppearance_CheckedChanged;
            }
        }

        private void PreserveParentScroll(Action action)
        {
            ScrollableControl scroller = this.Parent as ScrollableControl;
            Point savedPos = scroller != null
                ? new Point(-scroller.AutoScrollPosition.X, -scroller.AutoScrollPosition.Y)
                : Point.Empty;

            action();

            if (scroller != null)
            {
                scroller.AutoScrollPosition = savedPos;
                this.BeginInvoke((MethodInvoker)(() =>
                {
                    if (!scroller.IsDisposed)
                        scroller.AutoScrollPosition = savedPos;
                }));
            }
        }

        private void TsVoiceAppearance_CheckedChanged(object sender, EventArgs e)
        {
            if (_isLoadingPrefs || tsVoiceAppearance == null) return;
            PreserveParentScroll(() => SetVoicePreference(tsVoiceAppearance.Checked, saveToDb: true));
        }

        private void EnsurePreferenceColumns(SqlConnection conn)
        {
            try
            {
                string sql = @"
IF COL_LENGTH('dbo.restaurant_settings', 'voice_enabled') IS NULL
    ALTER TABLE dbo.restaurant_settings ADD voice_enabled BIT NOT NULL DEFAULT 1;
IF COL_LENGTH('dbo.restaurant_settings', 'dark_theme') IS NULL
    ALTER TABLE dbo.restaurant_settings ADD dark_theme BIT NOT NULL DEFAULT 0;";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }
        }

        private void SetVoicePreference(bool enabled, bool saveToDb)
        {
            IsVoiceEnabled = enabled;
            AppSession.Instance.IsVoiceEnabled = enabled;

            if (!enabled)
            {
                try { ModalBackdropHelper.StopFemaleAi(); } catch { }
                if (this.FindForm() is Form1 mainForm)
                {
                    mainForm.SetAutomatedVoiceEnabled(false);
                }
            }
            else
            {
                if (this.FindForm() is Form1 mainForm)
                {
                    mainForm.SetAutomatedVoiceEnabled(true);
                }
            }

            if (saveToDb)
            {
                SavePreferencesToDbAsync();
                ToastNotification.Show(this, enabled ? "Automated voice turned ON." : "Automated voice turned OFF.");
            }
        }

        private void SavePreferencesToDbAsync()
        {
            bool voiceVal = IsVoiceEnabled;
            Task.Run(() =>
            {
                try
                {
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        EnsurePreferenceColumns(conn);
                        string sql = @"
                            UPDATE dbo.restaurant_settings
                            SET voice_enabled = @voice,
                                dark_theme = 0
                            WHERE id = 1";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@voice", voiceVal ? 1 : 0);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                catch { }
            });
        }

        private void HideVatAndSetOwnerLabels()
        {
            if (numVatRate != null)
            {
                numVatRate.Value = 0;
                numVatRate.Visible = false;
            }
            HideVatLabelsRecursive(this);

            if (lblAccountName != null) lblAccountName.Text = "Store Owner";
            if (lblAccountRole != null) lblAccountRole.Text = "Owner";

            UpdateOwnerAccountCardText(this);
        }

        private void UpdateOwnerAccountCardText(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Label lbl && !string.IsNullOrWhiteSpace(lbl.Text))
                {
                    string t = lbl.Text.Trim();
                    if (t == "A")
                    {
                        lbl.Text = "O";
                    }
                    else if (t.StartsWith("Admins manage", StringComparison.OrdinalIgnoreCase))
                    {
                        lbl.Text = "Store Owner has full access to Menu, Point of Sale, Refunds, and Sales Reports.";
                    }
                    else if (t.Contains("voids, cancellations and custom discounts"))
                    {
                        lbl.Text = "A 4-digit PIN required to authorize POS voids, refunds, and bulk menu deletions.";
                    }
                }
                if (c.HasChildren) UpdateOwnerAccountCardText(c);
            }
        }

        private void HideVatLabelsRecursive(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Label lbl && !string.IsNullOrWhiteSpace(lbl.Text) &&
                    lbl.Text.IndexOf("VAT", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    lbl.Visible = false;
                }
                if (c.HasChildren) HideVatLabelsRecursive(c);
            }
        }

        public void SetLoggedInUser(string fullName, string role)
        {
            string ownerName = string.IsNullOrWhiteSpace(fullName) ? "Store Owner" : fullName;
            AppSession.Instance.SetCurrentUser(ownerName, "Store Owner");
            if (lblAccountName != null) lblAccountName.Text = ownerName;
            if (lblAccountRole != null) lblAccountRole.Text = "Owner";
        }

        public void LoadSettingsData()
        {
            if (lblAccountName != null)
                lblAccountName.Text = string.IsNullOrWhiteSpace(AppSession.Instance.LoggedInUser) ? "Store Owner" : AppSession.Instance.LoggedInUser;
            if (lblAccountRole != null)
                lblAccountRole.Text = "Owner";

            UpdateOwnerAccountCardText(this);

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    EnsurePreferenceColumns(conn);

                    string sql = @"
                        SELECT TOP 1 
                            restaurant_name, 
                            ISNULL(address, '') AS address, 
                            ISNULL(contact_number, '') AS contact_number, 
                            ISNULL(receipt_footer, '') AS receipt_footer, 
                            manager_pin,
                            ISNULL(voice_enabled, 1) AS voice_enabled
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
                            txtFooter.Text = r["receipt_footer"].ToString();

                            string pin = r["manager_pin"].ToString();
                            lblCurrentPin.Text = string.Join(" ", pin.ToCharArray());

                            bool voiceOn = Convert.ToBoolean(r["voice_enabled"]);

                            _isLoadingPrefs = true;
                            IsVoiceEnabled = voiceOn;
                            IsDarkTheme = false;
                            AppSession.Instance.IsVoiceEnabled = voiceOn;
                            AppSession.Instance.IsDarkTheme = false;

                            if (tsVoiceAppearance != null) tsVoiceAppearance.Checked = voiceOn;
                            _isLoadingPrefs = false;
                        }
                    }
                }
            }
            catch
            {
                _isLoadingPrefs = false;
            }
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
                    EnsurePreferenceColumns(conn);

                    string sql = @"
                        UPDATE dbo.restaurant_settings
                        SET restaurant_name = @name,
                            address = @addr,
                            contact_number = @contact,
                            vat_rate = 0,
                            receipt_footer = @footer,
                            voice_enabled = @voice,
                            dark_theme = 0
                        WHERE id = 1";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", txtRestoName.Text.Trim());
                        cmd.Parameters.AddWithValue("@addr", txtAddress.Text.Trim());
                        cmd.Parameters.AddWithValue("@contact", txtContact.Text.Trim());
                        cmd.Parameters.AddWithValue("@footer", txtFooter.Text.Trim());
                        cmd.Parameters.AddWithValue("@voice", IsVoiceEnabled ? 1 : 0);
                        cmd.ExecuteNonQuery();
                    }
                }

                AppSession.Instance.RefreshSettings();
                ToastNotification.Show(this, "Store settings saved.");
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

                lblCurrentPin.Text = string.Join(" ", newPin.ToCharArray());
                txtManagerPin.Clear();
                ToastNotification.Show(this, "Owner PIN updated.");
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
                login.FormClosed += (s, args) =>
                {
                    if (!mainForm.IsDisposed) mainForm.Close();
                };
                mainForm.Hide();
                login.Show();
            }
        }

        private void Settings_Load(object sender, EventArgs e) { }
        private void guna2Button3_Click(object sender, EventArgs e) { }
        private void label16_Click(object sender, EventArgs e) { }
        private void panel1_Paint(object sender, PaintEventArgs e) { }
    }
}
