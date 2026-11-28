using System;
using System.Data.SqlClient; // Kon nag-error ni, ilisdi og: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmAddStaff : Form
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";
        private int _editUserId = 0;

        public frmAddStaff(int userId = 0)
        {
            InitializeComponent();
            _editUserId = userId;
            this.Load += FrmAddStaff_Load;

            btnCancel.Click += (s, e) => this.Close();
            btnSaveStaff.Click += btnSaveStaff_Click;
        }

        private void FrmAddStaff_Load(object sender, EventArgs e)
        {
            if (cmbRole.Items.Count == 0)
                if (cmbRole.Items.Count == 0)
                    cmbRole.Items.AddRange(new object[] { "Cashier", "Waiter", "Chef" });

            if (cmbRole.SelectedIndex < 0) cmbRole.SelectedIndex = 0;

            if (cmbStatus.Items.Count == 0)
                cmbStatus.Items.AddRange(new object[] { "On duty", "Off today", "On leave" });
            if (cmbStatus.SelectedIndex < 0) cmbStatus.SelectedIndex = 0;

            if (_editUserId > 0)
            {
                label1.Text = "Edit staff";
                LoadStaffDetails(_editUserId);
            }
        }

        private void LoadStaffDetails(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string sql = "SELECT full_name, role, shift, contact_number, status, email FROM users WHERE id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                txtFullName.Text = r["full_name"].ToString();
                                cmbRole.Text = r["role"].ToString();
                                txtShift.Text = r["shift"] != DBNull.Value ? r["shift"].ToString() : "";
                                txtContact.Text = r["contact_number"] != DBNull.Value ? r["contact_number"].ToString() : "";
                                cmbStatus.Text = r["status"] != DBNull.Value ? r["status"].ToString() : "On duty";
                                txtEmail.Text = r["email"] != DBNull.Value ? r["email"].ToString() : "";
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void btnSaveStaff_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Please enter the staff member's full name.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    object emailVal = string.IsNullOrWhiteSpace(txtEmail.Text) ? (object)DBNull.Value : txtEmail.Text.Trim();

                    if (_editUserId == 0)
                    {
                        // Add random 3-digit suffix to avoid duplicate username errors if two staff have the same name
                        string autoUser = txtFullName.Text.Trim().ToLower().Replace(" ", "") + new Random().Next(100, 999);
                        string sql = @"INSERT INTO users (full_name, username, password_hash, role, shift, contact_number, status, email)
                               VALUES (@name, @user, '123', @role, @shift, @contact, @status, @email)";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@name", txtFullName.Text.Trim());
                            cmd.Parameters.AddWithValue("@user", autoUser);
                            cmd.Parameters.AddWithValue("@role", cmbRole.Text);
                            cmd.Parameters.AddWithValue("@shift", txtShift.Text.Trim());
                            cmd.Parameters.AddWithValue("@contact", txtContact.Text.Trim());
                            cmd.Parameters.AddWithValue("@status", cmbStatus.Text);
                            cmd.Parameters.AddWithValue("@email", emailVal);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        string sql = @"UPDATE users SET full_name = @name, role = @role, shift = @shift, 
                               contact_number = @contact, status = @status, email = @email WHERE id = @id";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@name", txtFullName.Text.Trim());
                            cmd.Parameters.AddWithValue("@role", cmbRole.Text);
                            cmd.Parameters.AddWithValue("@shift", txtShift.Text.Trim());
                            cmd.Parameters.AddWithValue("@contact", txtContact.Text.Trim());
                            cmd.Parameters.AddWithValue("@status", cmbStatus.Text);
                            cmd.Parameters.AddWithValue("@email", emailVal);
                            cmd.Parameters.AddWithValue("@id", _editUserId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                MessageBox.Show("Staff details saved successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving staff: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
