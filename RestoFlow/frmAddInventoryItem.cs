using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmAddInventoryItem : Form
    {
        private int _editId = 0;

        public frmAddInventoryItem(int editId = 0)
        {
            InitializeComponent();
            _editId = editId;

            // Allow stock quantities and costs above 100
            numInStock.Maximum = 100000;
            numInStock.DecimalPlaces = 2;
            numReorderAt.Maximum = 100000;
            numReorderAt.DecimalPlaces = 2;
            numUnitCost.Maximum = 1000000;
            numUnitCost.DecimalPlaces = 2;

            // Auto-format SKU to uppercase like real POS/Inventory systems
            txtSku.CharacterCasing = CharacterCasing.Upper;

            btnCancel.Click += (s, e) => this.Close();
            btnSaveItem.Click -= btnSaveItem_Click;
            btnSaveItem.Click += btnSaveItem_Click;
        }

        private void btnSaveItem_Click(object sender, EventArgs e)
        {
            string itemName = txtItemName.Text.Trim();
            string sku = txtSku.Text.Trim().ToUpper();
            string category = txtCategory.Text.Trim();
            string unit = txtUnit.Text.Trim();

            if (string.IsNullOrWhiteSpace(itemName))
            {
                MessageBox.Show("Please enter the inventory item name.", "Item Name Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtItemName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(sku))
            {
                MessageBox.Show("Please enter a unique SKU code (e.g. ING-001).", "SKU Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSku.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(category))
            {
                MessageBox.Show("Please enter the item category (e.g. Meat, Produce, Beverage).", "Category Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCategory.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(unit))
            {
                MessageBox.Show("Please specify the unit of measurement (e.g. kg, pcs, liters, packs).", "Unit Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUnit.Focus();
                return;
            }

            if (numUnitCost.Value <= 0)
            {
                MessageBox.Show("Unit cost must be greater than ₱0.00 for accurate food costing.", "Unit Cost Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                numUnitCost.Focus();
                return;
            }

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    // Real-world check: prevent duplicate SKU codes
                    string dupSql = "SELECT COUNT(*) FROM ingredients WHERE UPPER(sku) = @sku AND id <> @id";
                    using (SqlCommand dupCmd = new SqlCommand(dupSql, conn))
                    {
                        dupCmd.Parameters.AddWithValue("@sku", sku);
                        dupCmd.Parameters.AddWithValue("@id", _editId);
                        int existingCount = Convert.ToInt32(dupCmd.ExecuteScalar());
                        if (existingCount > 0)
                        {
                            MessageBox.Show($"SKU '{sku}' already exists. Please use a unique SKU code.", "Duplicate SKU", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            txtSku.Focus();
                            txtSku.SelectAll();
                            return;
                        }
                    }

                    string sql = @"INSERT INTO ingredients (name, sku, category, stock_qty, unit, reorder_level, unit_cost)
                                   VALUES (@name, @sku, @cat, @qty, @unit, @reorder, @cost)";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@name", itemName);
                        cmd.Parameters.AddWithValue("@sku", sku);
                        cmd.Parameters.AddWithValue("@cat", category);
                        cmd.Parameters.AddWithValue("@qty", numInStock.Value);
                        cmd.Parameters.AddWithValue("@unit", unit);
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
