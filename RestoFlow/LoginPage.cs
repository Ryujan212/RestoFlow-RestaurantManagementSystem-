using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class LoginPage : Form
    {
        private bool _isLoggingIn = false;

        public LoginPage()
        {
            InitializeComponent();
            lbCreateOne.Cursor = Cursors.Hand;
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (_isLoggingIn) return;

            string user = txtUsername.Text.Trim();
            string pass = txtPassword.Text.Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Please enter both username and password.", "Login Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 1. Built-in demo accounts (admin / 123 and staff / 123)
            if (user.Equals("admin", StringComparison.OrdinalIgnoreCase) && pass == "123")
            {
                OpenMainApp(1, "Admin", "Admin");
                return;
            }
            if (user.Equals("staff", StringComparison.OrdinalIgnoreCase) && pass == "123")
            {
                OpenMainApp(2, "Staff", "Staff");
                return;
            }

            // 2. Check Database using Singleton Connection
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT TOP 1 id, full_name, role FROM (
                            SELECT id, full_name, role FROM dbo.registered_accounts WHERE username = @user AND password_hash = @pass
                            UNION ALL
                            SELECT id, full_name, role FROM dbo.users WHERE username = @user AND password_hash = @pass
                        ) AS combined_accounts";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@user", user);
                        cmd.Parameters.AddWithValue("@pass", pass);

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                int uid = Convert.ToInt32(r["id"]);
                                string fullName = r["full_name"].ToString();
                                string role = r["role"].ToString();

                                OpenMainApp(uid, fullName, role);
                                return;
                            }
                        }
                    }
                }

                MessageBox.Show("Invalid username or password.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database connection error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenMainApp(int userId, string fullName, string role)
        {
            _isLoggingIn = true;

            // Store logged-in user and refresh restaurant settings in the Singleton instance
            AppSession.Instance.SetCurrentUser(fullName, role, userId);
            AppSession.Instance.RefreshSettings();

            Form1 mainForm = new Form1(userId, fullName, role);
            mainForm.FormClosed += (s, e) => this.Close();
            this.Hide();
            mainForm.Show();
        }

        private void lbCreateOne_Click(object sender, EventArgs e)
        {
            RegisterPage reg = new RegisterPage();
            reg.FormClosed += (snd, args) => this.Show();
            this.Hide();
            reg.Show();
        }
    }
}
