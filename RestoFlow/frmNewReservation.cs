using System;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmNewReservation : Form
    {
        public frmNewReservation()
        {
            InitializeComponent();
            this.Load += FrmNewReservation_Load;

            // Enforce 11-digit numbers-only input on Contact Number
            txtContactNumber.MaxLength = 11;
            txtContactNumber.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                    e.Handled = true;
            };

            numPartySize.Minimum = 1;
            numPartySize.Maximum = 50;

            btnCancel.Cursor = Cursors.Hand;
            btnSaveReservation.Cursor = Cursors.Hand;
            cmbTable.Cursor = Cursors.Hand;

            btnCancel.Click += (s, e) => this.Close();
            btnSaveReservation.Click -= btnSaveReservation_Click;
            btnSaveReservation.Click += btnSaveReservation_Click;
        }

        private void FrmNewReservation_Load(object sender, EventArgs e)
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    // Show all tables on the floor plan so future time slots can still be booked
                    string sql = @"
                        SELECT id, 
                               seats,
                               'Table ' + REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') + ' (' + CAST(seats AS VARCHAR(10)) + ' seats)' AS label 
                        FROM dining_tables 
                        ORDER BY TRY_CAST(REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') AS INT) ASC, number ASC";

                    SqlDataAdapter da = new SqlDataAdapter(sql, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    cmbTable.DisplayMember = "label";
                    cmbTable.ValueMember = "id";
                    cmbTable.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading tables: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSaveReservation_Click(object sender, EventArgs e)
        {
            string guest = txtGuestName.Text.Trim();
            if (string.IsNullOrWhiteSpace(guest))
            {
                MessageBox.Show("Please enter the guest's name.", "Guest Name Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtGuestName.Focus();
                return;
            }

            string contact = txtContactNumber.Text.Trim();
            if (string.IsNullOrWhiteSpace(contact))
            {
                MessageBox.Show("Please enter the guest's contact number for reservation confirmation.", "Contact Number Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtContactNumber.Focus();
                return;
            }

            if (!Regex.IsMatch(contact, @"^09\d{9}$"))
            {
                MessageBox.Show("Please enter a valid 11-digit Philippine mobile number starting with 09 (e.g. 09171234567).", "Invalid Contact Number", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtContactNumber.Focus();
                return;
            }

            if (cmbTable.SelectedValue == null)
            {
                MessageBox.Show("Please select a table for the reservation.", "Table Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbTable.Focus();
                return;
            }

            int partySize = (int)numPartySize.Value;
            if (partySize <= 0)
            {
                MessageBox.Show("Party size must be at least 1 guest.", "Invalid Party Size", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                numPartySize.Focus();
                return;
            }

            if (cmbTable.SelectedItem is DataRowView row && row["seats"] != DBNull.Value)
            {
                int tableSeats = Convert.ToInt32(row["seats"]);
                if (partySize > tableSeats)
                {
                    MessageBox.Show(
                        $"Party size ({partySize} pax) exceeds the selected table's capacity ({tableSeats} seats).\nPlease select a larger table or adjust the party size.",
                        "Table Capacity Exceeded",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
            }

            string timeInput = txtReservationTime.Text.Trim();
            if (string.IsNullOrWhiteSpace(timeInput))
            {
                MessageBox.Show("Please enter the reservation time (e.g. 07:30 PM).", "Reservation Time Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtReservationTime.Focus();
                return;
            }

            if (!DateTime.TryParse($"{DateTime.Today:yyyy-MM-dd} {timeInput}", out DateTime resFor))
            {
                MessageBox.Show("Please enter a valid time format (e.g. 07:30 PM or 19:30).", "Invalid Time Format", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtReservationTime.Focus();
                return;
            }

            // Real-world check: cannot book a reservation slot that already passed earlier today
            if (resFor < DateTime.Now.AddMinutes(-15))
            {
                MessageBox.Show("Cannot book a reservation for a time that has already passed today. Please choose an upcoming time.", "Past Time Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtReservationTime.Focus();
                return;
            }

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    int tableId = Convert.ToInt32(cmbTable.SelectedValue);

                    // 1. Check for overlapping reservation on the same table within +-90 minutes
                    string conflictSql = @"
                        SELECT TOP 1 guest_name, reservation_time
                        FROM reservations
                        WHERE table_id = @tid
                          AND CAST(reservation_date AS DATE) = CAST(GETDATE() AS DATE)
                          AND LOWER(status) = 'confirmed'
                          AND ABS(DATEDIFF(MINUTE, reserved_for, @resFor)) < 90";

                    using (SqlCommand chkCmd = new SqlCommand(conflictSql, conn))
                    {
                        chkCmd.Parameters.AddWithValue("@tid", tableId);
                        chkCmd.Parameters.AddWithValue("@resFor", resFor);
                        using (SqlDataReader cr = chkCmd.ExecuteReader())
                        {
                            if (cr.Read())
                            {
                                MessageBox.Show(
                                    $"This table already has a reservation for {cr["guest_name"]} at {cr["reservation_time"]}.\nPlease choose a different table or a time at least 1.5 hours apart.",
                                    "Schedule Conflict",
                                    MessageBoxButtons.OK,
                                    MessageBoxIcon.Warning);
                                return;
                            }
                        }
                    }

                    // 2. Insert Reservation
                    string resSql = @"INSERT INTO reservations (table_id, guest_name, contact_number, party_size, reservation_time, reserved_for, status, reservation_date)
                                      VALUES (@tid, @guest, @contact, @party, @time, @resFor, 'Confirmed', CAST(GETDATE() AS DATE))";
                    using (SqlCommand cmd = new SqlCommand(resSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@tid", tableId);
                        cmd.Parameters.AddWithValue("@guest", guest);
                        cmd.Parameters.AddWithValue("@contact", contact);
                        cmd.Parameters.AddWithValue("@party", partySize);
                        cmd.Parameters.AddWithValue("@time", resFor.ToString("hh:mm tt"));
                        cmd.Parameters.AddWithValue("@resFor", resFor);
                        cmd.ExecuteNonQuery();
                    }

                    // 3. Only mark table as 'reserved' NOW if reservation is within 45 minutes from current time;
                    // otherwise keep it 'available' so walk-in customers can still use it!
                    double minsUntilRes = (resFor - DateTime.Now).TotalMinutes;
                    if (minsUntilRes <= 45 && minsUntilRes >= -30)
                    {
                        string updSql = "UPDATE dining_tables SET status = 'reserved', guest_name = @guest WHERE id = @tid AND LOWER(status) = 'available'";
                        using (SqlCommand cmdUpd = new SqlCommand(updSql, conn))
                        {
                            cmdUpd.Parameters.AddWithValue("@guest", guest);
                            cmdUpd.Parameters.AddWithValue("@tid", tableId);
                            cmdUpd.ExecuteNonQuery();
                        }
                    }
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving reservation: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
