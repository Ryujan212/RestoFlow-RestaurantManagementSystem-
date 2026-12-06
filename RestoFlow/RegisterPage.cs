using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class RegisterPage : Form
    {
        public RegisterPage()
        {
            InitializeComponent();

            btnCreateAccount.Click += btnCreateAccount_Click;
            lbLogin.Cursor = Cursors.Hand;
            lbLogin.Click += (s, e) => this.Close();
        }

        private void EnsureAccountsTable(SqlConnection conn)
        {
            string createSql = @"
                IF OBJECT_ID('dbo.registered_accounts', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.registered_accounts (
                        id INT IDENTITY(1,1) PRIMARY KEY,
                        full_name NVARCHAR(100) NOT NULL,
                        username NVARCHAR(50) NOT NULL UNIQUE,
                        password_hash NVARCHAR(255) NOT NULL,
                        role NVARCHAR(30) NOT NULL DEFAULT 'Staff',
                        created_at DATETIME NOT NULL DEFAULT GETDATE()
                    );
                END";
            using (SqlCommand cmd = new SqlCommand(createSql, conn))
            {
                cmd.ExecuteNonQuery();
            }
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
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    EnsureAccountsTable(conn);

                    string chkSql = @"
                        SELECT (SELECT COUNT(*) FROM dbo.registered_accounts WHERE username = @u)
                             + (SELECT COUNT(*) FROM dbo.users WHERE username = @u)";
                    using (SqlCommand chk = new SqlCommand(chkSql, conn))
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

                    string sql = @"INSERT INTO dbo.registered_accounts (full_name, username, password_hash, role)
                                   VALUES (@name, @user, @pass, 'Staff')";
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
