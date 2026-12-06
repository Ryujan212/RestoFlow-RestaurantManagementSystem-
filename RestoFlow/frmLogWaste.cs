using System;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmLogWaste : Form
    {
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
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    SqlDataAdapter da = new SqlDataAdapter(
                        @"SELECT id, name, ISNULL(stock_qty, 0) AS stock_qty, ISNULL(unit, 'pcs') AS unit,
                                 name + ' (' + CAST(ISNULL(stock_qty, 0) AS VARCHAR) + ' ' + ISNULL(unit, 'pcs') + ')' AS label 
                          FROM ingredients 
                          ORDER BY name ASC", conn);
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
            if (cmbInventoryItem.SelectedValue == null || cmbInventoryItem.SelectedIndex < 0)
            {
                MessageBox.Show("Please select the inventory item to log as waste.", "Inventory Item Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbInventoryItem.Focus();
                return;
            }

            if (numWasteQty.Value <= 0)
            {
                MessageBox.Show("Please enter a valid waste quantity greater than 0.", "Quantity Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                numWasteQty.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(cmbReason.Text))
            {
                MessageBox.Show("Please select a reason for the wastage/spoilage.", "Reason Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbReason.Focus();
                return;
            }

            decimal qty = numWasteQty.Value;
            if (cmbInventoryItem.SelectedItem is DataRowView selectedRow)
            {
                decimal currentStock = Convert.ToDecimal(selectedRow["stock_qty"]);
                string unit = selectedRow["unit"].ToString();
                if (qty > currentStock)
                {
                    MessageBox.Show(
                        $"Waste quantity ({qty:0.##} {unit}) cannot exceed the current available stock ({currentStock:0.##} {unit}).",
                        "Exceeds Current Stock",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    numWasteQty.Focus();
                    return;
                }
            }

            try
            {
                int ingId = Convert.ToInt32(cmbInventoryItem.SelectedValue);
                string itemName = (cmbInventoryItem.SelectedItem is DataRowView row)
                    ? row["name"].ToString()
                    : cmbInventoryItem.Text;

                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    decimal unitCost = 0m;
                    using (SqlCommand costCmd = new SqlCommand("SELECT ISNULL(unit_cost, 0) FROM ingredients WHERE id = @id", conn))
                    {
                        costCmd.Parameters.AddWithValue("@id", ingId);
                        unitCost = Convert.ToDecimal(costCmd.ExecuteScalar());
                    }
                    decimal totalCost = qty * unitCost;

                    // Look up the actual logged-in user ID from dbo.users using AppSession.Instance.LoggedInUser
                    object loggedByParam = DBNull.Value;
                    using (SqlCommand userCmd = new SqlCommand(
                        "SELECT TOP 1 id FROM dbo.users WHERE full_name = @uname OR username = @uname ORDER BY id ASC", conn))
                    {
                        userCmd.Parameters.AddWithValue("@uname", AppSession.Instance.LoggedInUser ?? "");
                        object foundId = userCmd.ExecuteScalar();
                        if (foundId == null || foundId == DBNull.Value)
                        {
                            foundId = new SqlCommand("SELECT TOP 1 id FROM dbo.users ORDER BY id ASC", conn).ExecuteScalar();
                        }
                        if (foundId != null && foundId != DBNull.Value)
                        {
                            loggedByParam = foundId;
                        }
                    }

                    // 1. Insert into waste_logs
                    string insSql = @"INSERT INTO waste_logs (ingredient_id, item_name, quantity, reason, cost, notes, logged_by, logged_at)
                                      VALUES (@ingId, @itemName, @qty, @reason, @cost, @notes, @loggedBy, GETDATE())";
                    using (SqlCommand cmd = new SqlCommand(insSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@ingId", ingId);
                        cmd.Parameters.AddWithValue("@itemName", itemName);
                        cmd.Parameters.AddWithValue("@qty", qty);
                        cmd.Parameters.AddWithValue("@reason", cmbReason.Text.Trim());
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
