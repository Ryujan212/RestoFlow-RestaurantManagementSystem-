using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class LoginPage : Form
    {
        private bool _isLoggingIn = false;

        public LoginPage()
        {
            InitializeComponent();
            HideRegistrationControls();

            ModalBackdropHelper.MaskPasswordBox(txtPassword);

            txtUsername.TabIndex = 0;
            txtUsername.TabStop = true;
            txtPassword.TabIndex = 1;
            txtPassword.TabStop = true;
            btnLogin.TabIndex = 2;
            btnLogin.TabStop = true;

            txtUsername.KeyDown += Input_KeyDown;
            txtPassword.KeyDown += Input_KeyDown;

            this.Shown += (s, e) =>
            {
                _isLoggingIn = false;
                btnLogin.Enabled = true;
                this.Cursor = Cursors.Default;

                this.WindowState = FormWindowState.Normal;
                this.TopMost = true;
                this.Activate();
                this.BringToFront();
                this.TopMost = false;

                txtUsername.Focus();
            };
        }

        private void HideRegistrationControls()
        {
            if (lbCreateOne != null)
            {
                lbCreateOne.Visible = false;
                lbCreateOne.Enabled = false;
            }
            HideRegisterLabelsRecursive(this);
        }

        private void HideRegisterLabelsRecursive(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Label lbl && !string.IsNullOrWhiteSpace(lbl.Text))
                {
                    string t = lbl.Text.ToLower();
                    if (t.Contains("don't have an account") || t.Contains("dont have an account") || t.Contains("register") || t.Contains("create one"))
                    {
                        lbl.Visible = false;
                    }
                }
                if (c.HasChildren) HideRegisterLabelsRecursive(c);
            }
        }

        private void Input_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                btnLogin_Click(btnLogin, EventArgs.Empty);
            }
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            if (_isLoggingIn) return;

            string user = txtUsername.Text.Trim();
            string pass = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Please enter both username and password.", "Login Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (string.IsNullOrEmpty(user)) txtUsername.Focus();
                else txtPassword.Focus();
                return;
            }

            _isLoggingIn = true;
            string origText = btnLogin.Text;
            btnLogin.Text = "Logging in...";
            btnLogin.Enabled = false;
            this.Cursor = Cursors.WaitCursor;

            try
            {
                await Task.Delay(400);
                if (this.IsDisposed) return;

                string hashedPass = ModalBackdropHelper.HashPassword(pass);

                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT TOP 1 id, full_name FROM (
                            SELECT id, full_name, role FROM dbo.registered_accounts WHERE username = @user AND (password_hash = @hashedPass OR password_hash = @pass)
                            UNION ALL
                            SELECT id, full_name, role FROM dbo.users WHERE username = @user AND (password_hash = @hashedPass OR password_hash = @pass)
                        ) AS owner_account
                        WHERE LOWER(ISNULL(role, 'admin')) IN ('admin', 'owner', 'store owner', 'manager')";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@user", user);
                        cmd.Parameters.AddWithValue("@hashedPass", hashedPass);
                        cmd.Parameters.AddWithValue("@pass", pass);

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                int uid = Convert.ToInt32(r["id"]);
                                string fullName = string.IsNullOrWhiteSpace(r["full_name"]?.ToString())
                                    ? "Store Owner"
                                    : r["full_name"].ToString();

                                OpenMainApp(uid, fullName, "Store Owner");
                                return;
                            }
                        }
                    }
                }

                ResetLoginButton(origText);
                MessageBox.Show("Invalid Store Owner credentials.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPassword.SelectAll();
                txtPassword.Focus();
            }
            catch (Exception ex)
            {
                ResetLoginButton(origText);
                MessageBox.Show("Database connection error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ResetLoginButton(string origText)
        {
            if (this.IsDisposed) return;
            _isLoggingIn = false;
            btnLogin.Text = origText;
            btnLogin.Enabled = true;
            this.Cursor = Cursors.Default;
        }

        private void OpenMainApp(int userId, string fullName, string role)
        {
            _isLoggingIn = true;

            AppSession.Instance.SetCurrentUser(fullName, "Store Owner", userId);
            AppSession.Instance.RefreshSettings();

            Form1 mainForm = new Form1(userId, fullName, "Store Owner");
            mainForm.FormClosed += (s, e) =>
            {
                if (!this.IsDisposed) this.Close();
            };

            mainForm.Shown += (s, e) =>
            {
                mainForm.WindowState = FormWindowState.Normal;
                mainForm.FormBorderStyle = FormBorderStyle.None;
                mainForm.Bounds = Screen.FromControl(mainForm).Bounds;
                mainForm.TopMost = true;
                mainForm.Activate();
                mainForm.TopMost = false;
            };

            this.Hide();
            mainForm.Show();
        }

        private void lbCreateOne_Click(object sender, EventArgs e)
        {
            // Registration disabled: 1 Store Owner user only
        }
    }
}
