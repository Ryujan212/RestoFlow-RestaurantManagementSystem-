using System;
using System.Data.SqlClient; // Kon nag-error ni, ilisdi og: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class RegisterPage : Form
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";

        public RegisterPage()
        {
            InitializeComponent();

            btnCreateAccount.Click += btnCreateAccount_Click;
            lbLogin.Cursor = Cursors.Hand;
            lbLogin.Click += (s, e) => this.Close();
        }

        private void btnCreateAccount_Click(object sender, EventArgs e)
        {
            string user = txtRegisteruser.Text.Trim();
            string pass = txtRegisterPassword.Text.Trim();
            string confirm = txtConfirmedpass.Text.Trim();

            if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
            {
                MessageBox.Show("Please fill in all fields.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (pass != confirm)
            {
                MessageBox.Show("Passwords do not match.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    using (SqlCommand chk = new SqlCommand("SELECT COUNT(*) FROM users WHERE username = @u", conn))
                    {
                        chk.Parameters.AddWithValue("@u", user);
                        if (Convert.ToInt32(chk.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("Username is already taken. Please choose another.", "Duplicate Username", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    string displayName = user.Length > 1
                        ? char.ToUpper(user[0]) + user.Substring(1)
                        : user.ToUpper();

                    string sql = @"INSERT INTO users (full_name, username, password_hash, role, status)
                                   VALUES (@name, @user, @pass, 'Staff', 'On duty')";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", displayName);
                        cmd.Parameters.AddWithValue("@user", user);
                        cmd.Parameters.AddWithValue("@pass", pass);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Account created successfully! You can now log in.", "Registration Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error creating account: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
