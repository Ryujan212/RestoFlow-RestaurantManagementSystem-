using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class ucInventory : UserControl
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";
        private bool _isInitialized = false;

        public ucInventory()
        {
            InitializeComponent();
            this.BackColor = Color.FromArgb(255, 224, 192);
            ThemeHelper.ApplyGlobalGlassTheme(this);

            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible && _isInitialized)
                {
                    LoadDynamicCategories();
                    LoadTopKPIs();
                    LoadStockOnHand();
                    LoadWasteLog();
                }
            };
        }

        private void ShowInventoryNotification(string message)
        {
            ToastNotification.Show(this, message);
            ModalBackdropHelper.SpeakFemaleAi(message, interruptPrevious: true);
        }

        private void ucInventory_Load(object sender, EventArgs e)
        {
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (this.DesignMode || _isInitialized) return;
            _isInitialized = true;

            CardHoverHelper.AttachKpiCard(pnlInventoryValue, Color.FromArgb(251, 146, 60)); // Soft Orange
            CardHoverHelper.AttachKpiCard(pnlItemsInStock, Color.FromArgb(52, 211, 153));   // Soft Mint Green
            CardHoverHelper.AttachKpiCard(pnlLowStock, Color.FromArgb(251, 113, 133));      // Soft Rose
            CardHoverHelper.AttachKpiCard(pnlWasteMonth, Color.FromArgb(96, 165, 250));     // Soft Sky Blue

            SetInventoryTabState(false);

            if (txtSearchInventory != null) txtSearchInventory.TextChanged += (s, ev) => LoadStockOnHand();
            if (cmbFilterCategory != null) cmbFilterCategory.SelectedIndexChanged += (s, ev) => LoadStockOnHand();
            if (cmbFilterStatus != null) cmbFilterStatus.SelectedIndexChanged += (s, ev) => LoadStockOnHand();

            if (btnExportCsv != null)
            {
                btnExportCsv.Click -= btnExportCsv_Click;
                btnExportCsv.Click += btnExportCsv_Click;
            }
            if (dgvStockOnHand != null)
            {
                dgvStockOnHand.CellFormatting -= dgvStockOnHand_CellFormatting;
                dgvStockOnHand.CellFormatting += dgvStockOnHand_CellFormatting;
                dgvStockOnHand.CellClick -= dgvStockOnHand_CellClick;
                dgvStockOnHand.CellClick += dgvStockOnHand_CellClick;
            }

            LoadDynamicCategories();

            if (cmbFilterStatus != null)
            {
                if (cmbFilterStatus.Items.Count == 0)
                    cmbFilterStatus.Items.AddRange(new object[] { "All statuses", "In stock", "Low stock", "Out of stock" });
                cmbFilterStatus.SelectedIndex = 0;
            }

            LoadTopKPIs();
            LoadStockOnHand();
            LoadWasteLog();
        }

        private void LoadDynamicCategories()
        {
            if (cmbFilterCategory == null) return;
            string currentSelection = cmbFilterCategory.SelectedItem?.ToString() ?? "All categories";

            cmbFilterCategory.Items.Clear();
            cmbFilterCategory.Items.Add("All categories");

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string sql = "SELECT DISTINCT category FROM ingredients WHERE category IS NOT NULL AND LTRIM(RTRIM(category)) <> '' ORDER BY category ASC";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            cmbFilterCategory.Items.Add(r["category"].ToString());
                        }
                    }
                }
            }
            catch { }

            int idx = cmbFilterCategory.Items.IndexOf(currentSelection);
            cmbFilterCategory.SelectedIndex = idx >= 0 ? idx : 0;
        }

        public void LoadTopKPIs()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            ISNULL(SUM(stock_qty * ISNULL(unit_cost, 0)), 0) AS inv_val,
                            COUNT(1) AS total_items,
                            SUM(CASE WHEN stock_qty <= reorder_level THEN 1 ELSE 0 END) AS low_count
                        FROM ingredients";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            AnimateNumber(lblInventoryValue, Convert.ToDecimal(r["inv_val"]), true);
                            AnimateNumber(lblItemsInStock, Convert.ToInt32(r["total_items"]), false);
                            AnimateNumber(lblLowStockCount, r["low_count"] != DBNull.Value ? Convert.ToInt32(r["low_count"]) : 0, false);
                        }
                    }

                    decimal wasteMonth = Convert.ToDecimal(new SqlCommand("SELECT ISNULL(SUM(cost), 0) FROM waste_logs WHERE MONTH(logged_at) = MONTH(GETDATE()) AND YEAR(logged_at) = YEAR(GETDATE())", conn).ExecuteScalar());
                    AnimateNumber(lblWasteThisMonth, wasteMonth, true);

                    int openPo = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM purchase_orders WHERE status IN ('draft', 'ordered')", conn).ExecuteScalar());
                    if (btnTabPurchaseOrders != null)
                        btnTabPurchaseOrders.Text = openPo > 0 ? $"Purchase orders ({openPo})" : "Purchase orders";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading inventory KPIs: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void LoadStockOnHand()
        {
            if (dgvStockOnHand == null) return;

            Base44GridStyler.Apply(dgvStockOnHand);

            if (dgvStockOnHand.Columns.Count == 0)
            {
                dgvStockOnHand.Columns.Add("colItem", "ITEM");
                dgvStockOnHand.Columns.Add("colSku", "SKU");
                dgvStockOnHand.Columns.Add("colCat", "CATEGORY");
                dgvStockOnHand.Columns.Add("colStock", "IN STOCK");
                dgvStockOnHand.Columns.Add("colUnit", "UNIT");
                dgvStockOnHand.Columns.Add("colReorder", "REORDER AT");
                dgvStockOnHand.Columns.Add("colStatus", "STATUS");
                dgvStockOnHand.Columns.Add("colRestock", "RESTOCK");
                dgvStockOnHand.Columns.Add("colEdit", "EDIT");
                dgvStockOnHand.Columns.Add("colDelete", "DELETE");

                dgvStockOnHand.Columns["colItem"].FillWeight = 135;
                dgvStockOnHand.Columns["colSku"].FillWeight = 85;
                dgvStockOnHand.Columns["colCat"].FillWeight = 95;
                dgvStockOnHand.Columns["colStock"].FillWeight = 75;
                dgvStockOnHand.Columns["colUnit"].FillWeight = 60;
                dgvStockOnHand.Columns["colReorder"].FillWeight = 85;
                dgvStockOnHand.Columns["colStatus"].FillWeight = 95;
                dgvStockOnHand.Columns["colRestock"].FillWeight = 70;
                dgvStockOnHand.Columns["colEdit"].FillWeight = 50;
                dgvStockOnHand.Columns["colDelete"].FillWeight = 55;
            }

            dgvStockOnHand.Rows.Clear();
            string search = txtSearchInventory != null ? txtSearchInventory.Text.Trim() : "";
            string cat = cmbFilterCategory?.SelectedItem?.ToString() ?? "All categories";
            string statusFilter = cmbFilterStatus?.SelectedItem?.ToString() ?? "All statuses";

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = @"
                        SELECT id, name, ISNULL(sku, '—') AS sku, ISNULL(category, 'General') AS category, 
                               stock_qty, unit, reorder_level
                        FROM ingredients
                        WHERE (@search = '' OR name LIKE '%' + @search + '%' OR sku LIKE '%' + @search + '%')
                          AND (@cat = 'All categories' OR category = @cat)
                        ORDER BY name ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@search", search);
                        cmd.Parameters.AddWithValue("@cat", cat);

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                int ingId = Convert.ToInt32(r["id"]);
                                decimal qty = Convert.ToDecimal(r["stock_qty"]);
                                decimal reorder = Convert.ToDecimal(r["reorder_level"]);
                                string status = qty <= 0 ? "Out of stock" : (qty <= reorder ? "Low stock" : "In stock");

                                if (statusFilter != "All statuses" && !status.Equals(statusFilter, StringComparison.OrdinalIgnoreCase))
                                    continue;

                                int rowIdx = dgvStockOnHand.Rows.Add(
                                    r["name"].ToString(),
                                    r["sku"].ToString(),
                                    r["category"].ToString(),
                                    qty.ToString("0.##"),
                                    r["unit"].ToString(),
                                    reorder.ToString("0.##"),
                                    status,
                                    "Restock",
                                    "Edit",
                                    "Delete"
                                );
                                dgvStockOnHand.Rows[rowIdx].Tag = ingId;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading stock items: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvStockOnHand_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvStockOnHand.CurrentCell == null || dgvStockOnHand.CurrentRow == null) return;
            if (!(dgvStockOnHand.CurrentRow.Tag is int ingId)) return;
            string colName = dgvStockOnHand.CurrentCell.OwningColumn.Name;
            string itemName = Convert.ToString(dgvStockOnHand.CurrentRow.Cells["colItem"].Value);
            string unit = Convert.ToString(dgvStockOnHand.CurrentRow.Cells["colUnit"].Value);
            decimal curQty = 0m, reorderLvl = 0m;
            decimal.TryParse(Convert.ToString(dgvStockOnHand.CurrentRow.Cells["colStock"].Value), out curQty);
            decimal.TryParse(Convert.ToString(dgvStockOnHand.CurrentRow.Cells["colReorder"].Value), out reorderLvl);
            if (colName == "colRestock")
            {
                ShowRestockModal(ingId, itemName, unit, curQty, reorderLvl);
            }
            else if (colName == "colEdit")
            {
                ShowEditStockModal(ingId);
            }
            else if (colName == "colDelete")
            {
                if (MessageBox.Show($"Delete '{itemName}' from inventory?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connString))
                        {
                            conn.Open();
                            using (SqlCommand cmd = new SqlCommand("DELETE FROM ingredients WHERE id = @id", conn))
                            {
                                cmd.Parameters.AddWithValue("@id", ingId);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        LoadDynamicCategories();
                        LoadTopKPIs();
                        LoadStockOnHand();
                        (this.FindForm() as Form1)?.CheckSystemNotifications();
                        ShowInventoryNotification("Stock item deleted.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Cannot delete item (may be linked to recipes or purchase orders): " + ex.Message, "Delete Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }

        private void ShowRestockModal(int ingId, string itemName, string unit, decimal curQty, decimal reorderLvl)
        {
            using (Form modal = new Form())
            {
                modal.Text = $"Restock {itemName}";
                modal.Size = new Size(380, 250);
                modal.StartPosition = FormStartPosition.CenterParent;
                modal.FormBorderStyle = FormBorderStyle.FixedDialog;
                modal.MaximizeBox = false;
                modal.MinimizeBox = false;
                modal.BackColor = Color.White;
                Label lblTitle = new Label
                {
                    Text = $"Restock {itemName}",
                    Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 28, 26),
                    Location = new Point(22, 16),
                    AutoSize = true
                };
                Label lblSub = new Label
                {
                    Text = $"Currently {curQty:0.##} {unit}. Reorder level is {reorderLvl:0.##}.",
                    Font = new Font("Segoe UI", 8.5F),
                    ForeColor = Color.DimGray,
                    Location = new Point(22, 42),
                    AutoSize = true
                };
                Label lblInput = new Label
                {
                    Text = $"Units received ({unit})",
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    Location = new Point(22, 74),
                    AutoSize = true
                };
                Guna2TextBox txtQty = new Guna2TextBox
                {
                    Location = new Point(22, 95),
                    Size = new Size(320, 36),
                    BorderRadius = 8,
                    PlaceholderText = "e.g. 25"
                };
                Guna2Button btnCancel = new Guna2Button
                {
                    Text = "Cancel",
                    Location = new Point(22, 150),
                    Size = new Size(154, 36),
                    BorderRadius = 8,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(220, 216, 212),
                    FillColor = Color.White,
                    ForeColor = Color.FromArgb(40, 36, 32),
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnCancel.Click += (s, e) => modal.Close();
                Guna2Button btnAdd = new Guna2Button
                {
                    Text = "Add stock",
                    Location = new Point(188, 150),
                    Size = new Size(154, 36),
                    BorderRadius = 8,
                    FillColor = Color.FromArgb(245, 138, 40),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnAdd.Click += (s, e) =>
                {
                    if (!decimal.TryParse(txtQty.Text.Trim(), out decimal addQty) || addQty <= 0)
                    {
                        MessageBox.Show("Please enter a valid quantity greater than 0.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connString))
                        {
                            conn.Open();
                            using (SqlCommand cmd = new SqlCommand("UPDATE ingredients SET stock_qty = stock_qty + @qty WHERE id = @id", conn))
                            {
                                cmd.Parameters.AddWithValue("@qty", addQty);
                                cmd.Parameters.AddWithValue("@id", ingId);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        modal.Close();
                        LoadTopKPIs();
                        LoadStockOnHand();
                        (this.FindForm() as Form1)?.CheckSystemNotifications();
                        ShowInventoryNotification($"Added {addQty:0.##} {unit} to {itemName}.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error restocking item: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                modal.Controls.AddRange(new Control[] { lblTitle, lblSub, lblInput, txtQty, btnCancel, btnAdd });
                modal.ShowDialog(this);
            }
        }

        private void ShowEditStockModal(int ingId)
        {
            string name = "", sku = "", cat = "", unit = "kg";
            decimal qty = 0m, reorder = 0m, unitCost = 0m;
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT name, ISNULL(sku,'') AS sku, ISNULL(category,'') AS category, stock_qty, unit, reorder_level, ISNULL(unit_cost,0) AS unit_cost FROM ingredients WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", ingId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                name = r["name"].ToString();
                                sku = r["sku"].ToString();
                                cat = r["category"].ToString();
                                qty = Convert.ToDecimal(r["stock_qty"]);
                                unit = r["unit"].ToString();
                                reorder = Convert.ToDecimal(r["reorder_level"]);
                                unitCost = Convert.ToDecimal(r["unit_cost"]);
                            }
                        }
                    }
                }
            }
            catch { return; }
            using (Form modal = new Form())
            {
                modal.Text = "Edit stock item";
                modal.Size = new Size(410, 440);
                modal.StartPosition = FormStartPosition.CenterParent;
                modal.FormBorderStyle = FormBorderStyle.FixedDialog;
                modal.MaximizeBox = false;
                modal.MinimizeBox = false;
                modal.BackColor = Color.White;
                Label lblTitle = new Label { Text = "Edit stock item", Font = new Font("Segoe UI", 12F, FontStyle.Bold), Location = new Point(22, 16), AutoSize = true };
                Label l1 = new Label { Text = "Item name *", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(22, 52), AutoSize = true };
                Guna2TextBox tName = new Guna2TextBox { Location = new Point(22, 72), Size = new Size(350, 34), BorderRadius = 8, Text = name };
                Label l2 = new Label { Text = "SKU", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(22, 114), AutoSize = true };
                Guna2TextBox tSku = new Guna2TextBox { Location = new Point(22, 134), Size = new Size(169, 34), BorderRadius = 8, Text = sku };
                Label l3 = new Label { Text = "Category", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(203, 114), AutoSize = true };
                Guna2TextBox tCat = new Guna2TextBox { Location = new Point(203, 134), Size = new Size(169, 34), BorderRadius = 8, Text = cat };
                Label l4 = new Label { Text = "In stock", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(22, 176), AutoSize = true };
                Guna2TextBox tQty = new Guna2TextBox { Location = new Point(22, 196), Size = new Size(110, 34), BorderRadius = 8, Text = qty.ToString("0.##") };
                Label l5 = new Label { Text = "Unit", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(142, 176), AutoSize = true };
                Guna2TextBox tUnit = new Guna2TextBox { Location = new Point(142, 196), Size = new Size(110, 34), BorderRadius = 8, Text = unit };
                Label l6 = new Label { Text = "Reorder at", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(262, 176), AutoSize = true };
                Guna2TextBox tReorder = new Guna2TextBox { Location = new Point(262, 196), Size = new Size(110, 34), BorderRadius = 8, Text = reorder.ToString("0.##") };
                Label l7 = new Label { Text = "Unit cost (₱)", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(22, 238), AutoSize = true };
                Guna2TextBox tCost = new Guna2TextBox { Location = new Point(22, 258), Size = new Size(350, 34), BorderRadius = 8, Text = unitCost.ToString("0.##") };
                Guna2Button btnCancel = new Guna2Button { Text = "Cancel", Location = new Point(22, 325), Size = new Size(169, 38), BorderRadius = 8, BorderThickness = 1, BorderColor = Color.FromArgb(220, 216, 212), FillColor = Color.White, ForeColor = Color.FromArgb(40, 36, 32), Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand };
                btnCancel.Click += (s, e) => modal.Close();
                Guna2Button btnSave = new Guna2Button { Text = "Update item", Location = new Point(203, 325), Size = new Size(169, 38), BorderRadius = 8, FillColor = Color.FromArgb(245, 138, 40), ForeColor = Color.White, Font = new Font("Segoe UI", 9F, FontStyle.Bold), Cursor = Cursors.Hand };
                btnSave.Click += (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(tName.Text)) return;
                    decimal.TryParse(tQty.Text, out decimal nQty);
                    decimal.TryParse(tReorder.Text, out decimal nReorder);
                    decimal.TryParse(tCost.Text, out decimal nCost);
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connString))
                        {
                            conn.Open();
                            string sql = "UPDATE ingredients SET name=@name, sku=@sku, category=@cat, stock_qty=@qty, unit=@unit, reorder_level=@reorder, unit_cost=@cost WHERE id=@id";
                            using (SqlCommand cmd = new SqlCommand(sql, conn))
                            {
                                cmd.Parameters.AddWithValue("@id", ingId);
                                cmd.Parameters.AddWithValue("@name", tName.Text.Trim());
                                cmd.Parameters.AddWithValue("@sku", tSku.Text.Trim());
                                cmd.Parameters.AddWithValue("@cat", tCat.Text.Trim());
                                cmd.Parameters.AddWithValue("@qty", nQty);
                                cmd.Parameters.AddWithValue("@unit", string.IsNullOrWhiteSpace(tUnit.Text) ? "kg" : tUnit.Text.Trim());
                                cmd.Parameters.AddWithValue("@reorder", nReorder);
                                cmd.Parameters.AddWithValue("@cost", nCost);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        modal.Close();
                        LoadDynamicCategories();
                        LoadTopKPIs();
                        LoadStockOnHand();
                        (this.FindForm() as Form1)?.CheckSystemNotifications();
                        ShowInventoryNotification("Stock item updated.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error updating item: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                modal.Controls.AddRange(new Control[] { lblTitle, l1, tName, l2, tSku, l3, tCat, l4, tQty, l5, tUnit, l6, tReorder, l7, tCost, btnCancel, btnSave });
                modal.ShowDialog(this);
            }
        }

        public void LoadWasteLog()
        {
            if (dgvWasteLog == null) return;
            Base44GridStyler.Apply(dgvWasteLog);

            // Himuong clean white card ang Waste log panel parehas sa Stock on hand panel (dili ma-usab ang warm peach background)
            if (dgvWasteLog.Parent != null && dgvWasteLog.Parent != this)
            {
                if (dgvWasteLog.Parent is Guna2Panel gp)
                {
                    gp.FillColor = Color.FromArgb(255, 253, 250);
                    gp.BorderColor = Color.FromArgb(238, 215, 192);
                    gp.BorderThickness = 1;
                    gp.BorderRadius = 16;
                }
                else
                {
                    dgvWasteLog.Parent.BackColor = Color.FromArgb(255, 253, 250);
                }
            }

            if (dgvWasteLog.Columns.Count == 0)
            {
                dgvWasteLog.Columns.Add("colDate", "DATE");
                dgvWasteLog.Columns.Add("colItem", "ITEM");
                dgvWasteLog.Columns.Add("colQty", "QTY");
                dgvWasteLog.Columns.Add("colReason", "REASON");
                dgvWasteLog.Columns.Add("colCost", "COST");
                dgvWasteLog.Columns.Add("colNotes", "NOTES");
                dgvWasteLog.Columns.Add("colBy", "LOGGED BY");
            }
            dgvWasteLog.Rows.Clear();
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = @"
SELECT TOP 20 w.logged_at, i.name AS item_name, w.quantity, i.unit, w.reason, w.cost, ISNULL(w.notes, '—') AS notes, ISNULL(u.full_name, 'Admin') AS logged_by
FROM waste_logs w
JOIN ingredients i ON w.ingredient_id = i.id
LEFT JOIN users u ON w.logged_by = u.id
ORDER BY w.logged_at DESC";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            dgvWasteLog.Rows.Add(
                            Convert.ToDateTime(r["logged_at"]).ToString("MMM dd, yyyy"),
                            r["item_name"].ToString(),
                            $"{r["quantity"]} {r["unit"]}",
                            r["reason"].ToString(),
                            $"₱{Convert.ToDecimal(r["cost"]):N2}",
                            r["notes"].ToString(),
                            r["logged_by"].ToString()
                            );
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading waste logs: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvStockOnHand_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null) return;
            string colName = dgvStockOnHand.Columns[e.ColumnIndex].Name;
            if (colName == "colStatus")
            {
                string st = e.Value.ToString();
                if (st == "In stock") e.CellStyle.ForeColor = Color.ForestGreen;
                else if (st == "Low stock") e.CellStyle.ForeColor = Color.DarkOrange;
                else e.CellStyle.ForeColor = Color.Firebrick;
            }
            else if (colName == "colRestock")
            {
                e.CellStyle.ForeColor = Color.FromArgb(245, 138, 40);
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }
            else if (colName == "colEdit")
            {
                e.CellStyle.ForeColor = Color.FromArgb(13, 148, 136);
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }
            else if (colName == "colDelete")
            {
                e.CellStyle.ForeColor = Color.FromArgb(220, 38, 38);
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }
        }

        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (dgvStockOnHand == null) return;
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV File|*.csv", FileName = $"Inventory_{DateTime.Now:yyyyMMdd}.csv" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("Item,SKU,Category,In Stock,Unit,Reorder At,Status");
                    char q = (char)34;
                    foreach (DataGridViewRow row in dgvStockOnHand.Rows)
                    {
                        if (!row.IsNewRow)
                        {
                            string line = "";
                            int cnt = 0;
                            foreach (DataGridViewCell cell in row.Cells)
                            {
                                if (cnt >= 7) break;
                                if (cnt > 0) line += ",";
                                line += q + Convert.ToString(cell.Value) + q;
                                cnt++;
                            }
                            sb.AppendLine(line);
                        }
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    ShowInventoryNotification("Inventory exported to CSV.");
                }
            }
        }

        private void AnimateNumber(Label lbl, decimal targetValue, bool isCurrency)
        {
            if (lbl == null) return;
            if (targetValue == 0) { lbl.Text = isCurrency ? "₱0.00" : "0"; return; }
            int steps = 20, currentStep = 0;
            Timer t = new Timer { Interval = 16 };
            t.Tick += (s, e) =>
            {
                currentStep++;
                double progress = 1.0 - Math.Pow(1.0 - ((double)currentStep / steps), 3);
                decimal val = targetValue * (decimal)progress;
                if (currentStep >= steps) { val = targetValue; t.Stop(); t.Dispose(); }
                lbl.Text = isCurrency ? $"₱{val:N2}" : Math.Round(val).ToString("N0");
            };
            t.Start();
        }

        private void btnTabStockOnHand_Click(object sender, EventArgs e)
        {
            btnTabStockOnHand.FillColor = Color.White;
            btnTabStockOnHand.ForeColor = Color.Black;
            if (btnTabPurchaseOrders != null)
            {
                btnTabPurchaseOrders.FillColor = Color.Transparent;
                btnTabPurchaseOrders.ForeColor = Color.DimGray;
            }
            LoadDynamicCategories();
            LoadTopKPIs();
            LoadStockOnHand();
            LoadWasteLog();
        }

        private void btnTabPurchaseOrders_Click(object sender, EventArgs e)
        {
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.ShowView(new ucPurchaseOrders());
            }
        }

        private void btnLogWaste_Click(object sender, EventArgs e)
        {
            using (frmLogWaste modal = new frmLogWaste())
            {
                if (modal.ShowDialog() == DialogResult.OK)
                {
                    LoadTopKPIs();
                    LoadStockOnHand();
                    LoadWasteLog();
                    (this.FindForm() as Form1)?.CheckSystemNotifications();
                    ShowInventoryNotification("Waste logged.");
                }
            }
        }

        private void btnAddStockItem_Click(object sender, EventArgs e)
        {
            using (frmAddInventoryItem modal = new frmAddInventoryItem())
            {
                if (modal.ShowDialog() == DialogResult.OK)
                {
                    LoadDynamicCategories();
                    LoadTopKPIs();
                    LoadStockOnHand();
                    (this.FindForm() as Form1)?.CheckSystemNotifications();
                    ShowInventoryNotification("Stock item saved.");
                }
            }
        }

        private void SetInventoryTabState(bool isPurchaseOrdersActive)
        {
            Color orange = Color.FromArgb(249, 115, 22);
            if (btnTabStockOnHand != null)
            {
                btnTabStockOnHand.BorderRadius = 18;
                btnTabStockOnHand.BorderThickness = 1;
                btnTabStockOnHand.FillColor = !isPurchaseOrdersActive ? orange : Color.White;
                btnTabStockOnHand.ForeColor = !isPurchaseOrdersActive ? Color.White : Color.DimGray;
                btnTabStockOnHand.BorderColor = !isPurchaseOrdersActive ? orange : Color.Gainsboro;
                btnTabStockOnHand.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                btnTabStockOnHand.Cursor = Cursors.Hand;
            }
            if (btnTabPurchaseOrders != null)
            {
                btnTabPurchaseOrders.BorderRadius = 18;
                btnTabPurchaseOrders.BorderThickness = 1;
                btnTabPurchaseOrders.FillColor = isPurchaseOrdersActive ? orange : Color.White;
                btnTabPurchaseOrders.ForeColor = isPurchaseOrdersActive ? Color.White : Color.DimGray;
                btnTabPurchaseOrders.BorderColor = isPurchaseOrdersActive ? orange : Color.Gainsboro;
                btnTabPurchaseOrders.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
                btnTabPurchaseOrders.Cursor = Cursors.Hand;
            }
        }
    }
}
