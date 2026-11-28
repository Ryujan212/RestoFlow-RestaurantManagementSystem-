using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmAddInventoryItem : Form
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";
        private int _editId = 0;

        public frmAddInventoryItem(int editId = 0)
        {
            InitializeComponent();
            _editId = editId;

            // Allow stock quantities and costs above 100
            numInStock.Maximum = 100000;
            numReorderAt.Maximum = 100000;
            numUnitCost.Maximum = 1000000;
            numUnitCost.DecimalPlaces = 2;

            btnCancel.Click += (s, e) => this.Close();
            btnSaveItem.Click -= btnSaveItem_Click;
            btnSaveItem.Click += btnSaveItem_Click;
        }

        private void btnSaveItem_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtItemName.Text))
            {
                MessageBox.Show("Please enter the item name.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string sql = @"INSERT INTO ingredients (name, sku, category, stock_qty, unit, reorder_level, unit_cost)
                                   VALUES (@name, @sku, @cat, @qty, @unit, @reorder, @cost)";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", txtItemName.Text.Trim());
                        cmd.Parameters.AddWithValue("@sku", string.IsNullOrWhiteSpace(txtSku.Text) ? (object)DBNull.Value : txtSku.Text.Trim());
                        cmd.Parameters.AddWithValue("@cat", string.IsNullOrWhiteSpace(txtCategory.Text) ? "General" : txtCategory.Text.Trim());
                        cmd.Parameters.AddWithValue("@qty", numInStock.Value);
                        cmd.Parameters.AddWithValue("@unit", string.IsNullOrWhiteSpace(txtUnit.Text) ? "pcs" : txtUnit.Text.Trim());
                        cmd.Parameters.AddWithValue("@reorder", numReorderAt.Value);
                        cmd.Parameters.AddWithValue("@cost", numUnitCost.Value);
                        cmd.ExecuteNonQuery();
                    }
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving inventory item: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
