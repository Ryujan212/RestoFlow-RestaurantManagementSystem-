using System;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmLogWaste : Form
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";

        public frmLogWaste()
        {
            InitializeComponent();
            this.Load += FrmLogWaste_Load;

            numWasteQty.Maximum = 100000;
            numWasteQty.DecimalPlaces = 2;

            btnCancel.Click += (s, e) => this.Close();
            btnLogWaste.Click -= btnLogWaste_Click;
            btnLogWaste.Click += btnLogWaste_Click;
        }

        private void FrmLogWaste_Load(object sender, EventArgs e)
        {
            if (cmbReason.Items.Count == 0)
                cmbReason.Items.AddRange(new object[] { "Spoiled", "Expired", "Damaged", "Spilled" });
            cmbReason.SelectedIndex = 0;

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(
                        "SELECT id, name, name + ' (' + CAST(stock_qty AS VARCHAR) + ' ' + unit + ')' AS label FROM ingredients ORDER BY name ASC", conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    cmbInventoryItem.DisplayMember = "label";
                    cmbInventoryItem.ValueMember = "id";
                    cmbInventoryItem.DataSource = dt;
                    cmbInventoryItem.SelectedIndex = -1;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading ingredients: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnLogWaste_Click(object sender, EventArgs e)
        {
            if (cmbInventoryItem.SelectedValue == null || numWasteQty.Value <= 0)
            {
                MessageBox.Show("Please select an item and enter a valid quantity.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int ingId = Convert.ToInt32(cmbInventoryItem.SelectedValue);
                string itemName = (cmbInventoryItem.SelectedItem is DataRowView row)
                    ? row["name"].ToString()
                    : cmbInventoryItem.Text;
                decimal qty = numWasteQty.Value;

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    decimal unitCost = Convert.ToDecimal(new SqlCommand($"SELECT ISNULL(unit_cost, 0) FROM ingredients WHERE id = {ingId}", conn).ExecuteScalar());
                    decimal totalCost = qty * unitCost;

                    // Get a valid INT user ID for logged_by (or NULL if none exists)
                    object loggedByObj = new SqlCommand("SELECT TOP 1 id FROM dbo.users ORDER BY id ASC", conn).ExecuteScalar();
                    object loggedByParam = (loggedByObj != null && loggedByObj != DBNull.Value) ? loggedByObj : (object)DBNull.Value;

                    // 1. Insert into waste_logs
                    string insSql = @"INSERT INTO waste_logs (ingredient_id, item_name, quantity, reason, cost, notes, logged_by, logged_at)
                                      VALUES (@ingId, @itemName, @qty, @reason, @cost, @notes, @loggedBy, GETDATE())";
                    using (SqlCommand cmd = new SqlCommand(insSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ingId", ingId);
                        cmd.Parameters.AddWithValue("@itemName", itemName);
                        cmd.Parameters.AddWithValue("@qty", qty);
                        cmd.Parameters.AddWithValue("@reason", cmbReason.Text);
                        cmd.Parameters.AddWithValue("@cost", totalCost);
                        cmd.Parameters.AddWithValue("@notes", txtNotes.Text.Trim());
                        cmd.Parameters.AddWithValue("@loggedBy", loggedByParam);
                        cmd.ExecuteNonQuery();
                    }

                    // 2. Deduct stock from ingredients
                    string updSql = "UPDATE ingredients SET stock_qty = CASE WHEN stock_qty >= @qty THEN stock_qty - @qty ELSE 0 END WHERE id = @ingId";
                    using (SqlCommand cmdUpd = new SqlCommand(updSql, conn))
                    {
                        cmdUpd.Parameters.AddWithValue("@qty", qty);
                        cmdUpd.Parameters.AddWithValue("@ingId", ingId);
                        cmdUpd.ExecuteNonQuery();
                    }
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error logging waste: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
