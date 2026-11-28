using System;
using System.Data.SqlClient; // Kon nag-error ni, ilisdi og: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmTableAdd : Form
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";

        public frmTableAdd()
        {
            InitializeComponent();
            btnCancelTable.Click += (s, e) => this.Close();
            btnAddTable.Click += btnAddTable_Click;
        }

        private void btnAddTable_Click(object sender, EventArgs e)
        {
            int tblNum = (int)numTableNumber.Value;
            int seats = (int)numTableCapacity.Value;

            if (tblNum <= 0 || seats <= 0)
            {
                MessageBox.Show("Please enter a valid table number and seating capacity.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    // Check duplicate table number
                    string checkSql = "SELECT COUNT(*) FROM dining_tables WHERE number = @num";
                    using (SqlCommand cmdChk = new SqlCommand(checkSql, conn))
                    {
                        cmdChk.Parameters.AddWithValue("@num", tblNum.ToString());
                        if (Convert.ToInt32(cmdChk.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show($"Table {tblNum} already exists!", "Duplicate", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    string insertSql = "INSERT INTO dining_tables (number, seats, status) VALUES (@num, @seats, 'available')";
                    using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@num", tblNum.ToString());
                        cmd.Parameters.AddWithValue("@seats", seats);
                        cmd.ExecuteNonQuery();
                    }
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding table: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
            private void btnCancelTable_Click(object sender, EventArgs e)
        {
            this.Close();
        }

    }
}

