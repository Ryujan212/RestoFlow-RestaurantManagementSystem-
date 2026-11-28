using System;
using System.Data;
using System.Data.SqlClient; // Kon nag-error ni, ilisdi og: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmNewReservation : Form
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";

        public frmNewReservation()
        {
            InitializeComponent();
            this.Load += FrmNewReservation_Load;

            btnCancel.Click += (s, e) => this.Close();
            guna2Button1.Click += btnSaveReservation_Click;
        }

        private void FrmNewReservation_Load(object sender, EventArgs e)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string sql = "SELECT id, 'Table ' + number + ' (' + CAST(seats AS VARCHAR) + ' seats)' AS label FROM dining_tables WHERE status = 'available' ORDER BY CAST(number AS INT) ASC";
                    SqlDataAdapter da = new SqlDataAdapter(sql, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    cmbTable.DisplayMember = "label";
                    cmbTable.ValueMember = "id";
                    cmbTable.DataSource = dt;
                }
            }
            catch { }
        }

        private void btnSaveReservation_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtGuestName.Text) || cmbTable.SelectedValue == null)
            {
                MessageBox.Show("Please enter the guest name and select an available table.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    int tableId = Convert.ToInt32(cmbTable.SelectedValue);
                    string guest = txtGuestName.Text.Trim();
                    string time = string.IsNullOrWhiteSpace(txtReservationTime.Text) ? "7:00 PM" : txtReservationTime.Text.Trim();

                    // 1. Insert Reservation
                    string resSql = @"INSERT INTO reservations (table_id, guest_name, contact_number, party_size, reservation_time, status, reservation_date)
                                      VALUES (@tid, @guest, @contact, @party, @time, 'Confirmed', CAST(GETDATE() AS DATE))";
                    using (SqlCommand cmd = new SqlCommand(resSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@tid", tableId);
                        cmd.Parameters.AddWithValue("@guest", guest);
                        cmd.Parameters.AddWithValue("@contact", txtContactNumber.Text.Trim());
                        cmd.Parameters.AddWithValue("@party", (int)numPartySize.Value);
                        cmd.Parameters.AddWithValue("@time", time);
                        cmd.ExecuteNonQuery();
                    }

                    // 2. Mark Table as Reserved
                    string updSql = "UPDATE dining_tables SET status = 'reserved', guest_name = @guest WHERE id = @tid";
                    using (SqlCommand cmdUpd = new SqlCommand(updSql, conn))
                    {
                        cmdUpd.Parameters.AddWithValue("@guest", guest);
                        cmdUpd.Parameters.AddWithValue("@tid", tableId);
                        cmdUpd.ExecuteNonQuery();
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
