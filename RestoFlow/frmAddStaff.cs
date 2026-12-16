using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmAddStaff : Form
    {
        private int _editUserId = 0;

        public frmAddStaff(int userId = 0)
        {
            InitializeComponent();
            _editUserId = userId;
            this.Load += FrmAddStaff_Load;

            // Enforce 11-digit numbers-only input on Contact Number
            txtContact.MaxLength = 11;
            txtContact.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                    e.Handled = true;
            };

            btnCancel.Click += (s, e) => this.Close();
            btnSaveStaff.Click += btnSaveStaff_Click;
            cmbShift.SelectedIndexChanged += (s, e) => UpdatePartTimeState();
        }

        private void FrmAddStaff_Load(object sender, EventArgs e)
        {
            cmbRole.Items.Clear();
            cmbRole.Items.AddRange(new object[] { "Cashier", "Waiter", "Chef" });
            if (cmbRole.SelectedIndex < 0) cmbRole.SelectedIndex = 0;

            cmbStatus.Items.Clear();
            cmbStatus.Items.AddRange(new object[] { "On duty", "Off today", "On leave" });
            if (cmbStatus.SelectedIndex < 0) cmbStatus.SelectedIndex = 0;

            cmbShift.Items.Clear();
            cmbShift.Items.AddRange(new object[]
            {
                "9:00 AM - 6:00 PM (Full-Time)",
                "6:00 AM - 2:00 PM (Morning)",
                "10:00 AM - 6:00 PM (Mid Shift)",
                "2:00 PM - 10:00 PM (Evening)",
                "Part-Time (Custom Hours)"
            });

            if (cmbShift.SelectedIndex < 0) cmbShift.SelectedIndex = 0;
            UpdatePartTimeState();

            if (_editUserId > 0)
            {
                label1.Text = "Edit staff";
                LoadStaffDetails(_editUserId);
            }
        }

        private void UpdatePartTimeState()
        {
            bool isPartTime = cmbShift.SelectedItem != null &&
                              cmbShift.SelectedItem.ToString().StartsWith("Part-Time", StringComparison.OrdinalIgnoreCase);

            txtParttime.Enabled = true;
            txtParttime.ReadOnly = !isPartTime;
            txtParttime.FillColor = isPartTime ? Color.White : Color.FromArgb(243, 244, 246);
            txtParttime.PlaceholderText = isPartTime ? "e.g. 1:00 PM - 5:00 PM" : "Select Part-Time in Shift";
            txtParttime.Cursor = isPartTime ? Cursors.IBeam : Cursors.No;

            foreach (Control child in txtParttime.Controls)
            {
                child.Cursor = isPartTime ? Cursors.IBeam : Cursors.No;
            }

            if (!isPartTime)
                txtParttime.Clear();
        }

        private void LoadStaffDetails(int id)
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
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

                                string shiftVal = r["shift"] != DBNull.Value ? r["shift"].ToString() : "";
                                if (cmbShift.Items.Contains(shiftVal))
                                {
                                    cmbShift.SelectedItem = shiftVal;
                                }
                                else if (!string.IsNullOrWhiteSpace(shiftVal))
                                {
                                    cmbShift.SelectedItem = "Part-Time (Custom Hours)";
                                    UpdatePartTimeState();
                                    txtParttime.Text = shiftVal.Replace("Part-Time:", "").Trim();
                                }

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
                txtFullName.Focus();
                return;
            }

            string contact = txtContact.Text.Trim();
            if (string.IsNullOrWhiteSpace(contact))
            {
                MessageBox.Show("Please enter the staff member's contact number.", "Contact Number Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtContact.Focus();
                return;
            }

            if (!Regex.IsMatch(contact, @"^09\d{9}$"))
            {
                MessageBox.Show("Please enter a valid 11-digit Philippine mobile number starting with 09 (e.g. 09171234567).", "Invalid Contact Number", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtContact.Focus();
                return;
            }

            string selectedShift = cmbShift.SelectedItem?.ToString() ?? "9:00 AM - 6:00 PM (Full-Time)";
            string finalShiftValue = selectedShift;

            if (selectedShift.StartsWith("Part-Time", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(txtParttime.Text))
                {
                    MessageBox.Show("Please enter the custom part-time hours (e.g. 1:00 PM - 5:00 PM).", "Part-Time Shift Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtParttime.Focus();
                    return;
                }
                finalShiftValue = $"Part-Time: {txtParttime.Text.Trim()}";
            }

            try
            {
                string generatedUser = "";

                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    object emailVal = string.IsNullOrWhiteSpace(txtEmail.Text) ? (object)DBNull.Value : txtEmail.Text.Trim();

                    if (_editUserId == 0)
                    {
                        string baseName = txtFullName.Text.Trim().Split(' ')[0].ToLower();
                        generatedUser = baseName + new Random().Next(100, 999);
                        string hashedDefaultPass = ModalBackdropHelper.HashPassword("123");

                        string sql = @"INSERT INTO users (full_name, username, password_hash, role, shift, contact_number, status, email)
                                       VALUES (@name, @user, @pass, @role, @shift, @contact, @status, @email)";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@name", txtFullName.Text.Trim());
                            cmd.Parameters.AddWithValue("@user", generatedUser);
                            cmd.Parameters.AddWithValue("@pass", hashedDefaultPass);
                            cmd.Parameters.AddWithValue("@role", cmbRole.Text);
                            cmd.Parameters.AddWithValue("@shift", finalShiftValue);
                            cmd.Parameters.AddWithValue("@contact", contact);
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
                            cmd.Parameters.AddWithValue("@shift", finalShiftValue);
                            cmd.Parameters.AddWithValue("@contact", contact);
                            cmd.Parameters.AddWithValue("@status", cmbStatus.Text);
                            cmd.Parameters.AddWithValue("@email", emailVal);
                            cmd.Parameters.AddWithValue("@id", _editUserId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }

                if (_editUserId == 0)
                {
                    MessageBox.Show(
                        $"Staff member added successfully!\n\n" +
                        $"Login Username: {generatedUser}\n" +
                        $"Default Password: 123",
                        "Staff Account Created",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show("Staff details updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving staff: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void txtEmail_TextChanged(object sender, EventArgs e)
        {
        }
    }
}