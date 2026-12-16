using System;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class ucPurchaseOrders : UserControl
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";

        public ucPurchaseOrders()
        {
            InitializeComponent();
            ThemeHelper.ApplyGlobalGlassTheme(this);

            this.Load += UcPurchaseOrders_Load;
        }

        private void UcPurchaseOrders_Load(object sender, EventArgs e)
        {
            CardHoverHelper.AttachKpiCard(pnlInventoryValue, Color.FromArgb(251, 146, 60)); // Soft Orange
            CardHoverHelper.AttachKpiCard(pnlItemsInStock, Color.FromArgb(52, 211, 153));   // Soft Mint Green
            CardHoverHelper.AttachKpiCard(pnlLowStock, Color.FromArgb(251, 113, 133));      // Soft Rose
            CardHoverHelper.AttachKpiCard(pnlWasteMonth, Color.FromArgb(96, 165, 250));     // Soft Sky Blue

            CardHoverHelper.AttachKpiCard(pnlOpenOrders, Color.FromArgb(251, 146, 60));     // Soft Orange
            CardHoverHelper.AttachKpiCard(pnlCommittedSpend, Color.FromArgb(96, 165, 250)); // Soft Sky Blue
            CardHoverHelper.AttachKpiCard(pnlReceivedMonth, Color.FromArgb(52, 211, 153));  // Soft Mint Green

            if (this.DesignMode) return;
            SetInventoryTabState(true);

            pnlSuppliersSection.Visible = false;
            btnToggleSuppliers.Text = "🚚 Suppliers";

            btnTabStockOnHand.Click -= btnTabStockOnHand_Click;
            btnTabStockOnHand.Click += btnTabStockOnHand_Click;

            dgvPurchaseOrders.CellFormatting -= dgvPurchaseOrders_CellFormatting;
            dgvPurchaseOrders.CellFormatting += dgvPurchaseOrders_CellFormatting;
            dgvPurchaseOrders.CellClick -= dgvPurchaseOrders_CellClick;
            dgvPurchaseOrders.CellClick += dgvPurchaseOrders_CellClick;

            SetupSuppliersToolbar();
            LoadAllData();
        }

        private void SetupSuppliersToolbar()
        {
            if (pnlSuppliersSection == null) return;
            if (pnlSuppliersSection.Controls["btnAddNewSupplier"] != null) return;

            Guna2Button btnAddSup = new Guna2Button
            {
                Name = "btnAddNewSupplier",
                Text = "+ Add supplier",
                Size = new Size(135, 32),
                Location = new Point(pnlSuppliersSection.Width - 155, 10),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BorderRadius = 8,
                FillColor = Color.FromArgb(245, 138, 40),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAddSup.Click += (s, e) =>
            {
                if (ShowSupplierModal(this, connString, 0) > 0)
                {
                    LoadSuppliers();
                    ToastNotification.Show(this, "Supplier added.");
                }
            };
            pnlSuppliersSection.Controls.Add(btnAddSup);
            btnAddSup.BringToFront();

            if (dgvSuppliers != null)
            {
                if (dgvSuppliers.Top < 48)
                {
                    int diff = 48 - dgvSuppliers.Top;
                    dgvSuppliers.Top = 48;
                    dgvSuppliers.Height = Math.Max(120, dgvSuppliers.Height - diff);
                }
                dgvSuppliers.CellClick -= DgvSuppliers_CellClick;
                dgvSuppliers.CellClick += DgvSuppliers_CellClick;
                dgvSuppliers.CellFormatting -= DgvSuppliers_CellFormatting;
                dgvSuppliers.CellFormatting += DgvSuppliers_CellFormatting;
            }
        }

        public static int ShowSupplierModal(IWin32Window owner, string connectionString, int editSupplierId,
            string existingName = "", string existingContact = "", string existingPhone = "", string existingAddress = "", string existingSupplied = "")
        {
            int resultId = 0;
            bool isEdit = editSupplierId > 0;

            using (Form modal = new Form())
            {
                modal.Text = isEdit ? "Edit supplier" : "Add supplier";
                modal.Size = new Size(410, 445);
                modal.StartPosition = FormStartPosition.CenterParent;
                modal.FormBorderStyle = FormBorderStyle.FixedDialog;
                modal.MaximizeBox = false;
                modal.MinimizeBox = false;
                modal.BackColor = Color.White;

                Label lblTitle = new Label
                {
                    Text = isEdit ? "Edit supplier" : "Add new supplier",
                    Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 28, 26),
                    Location = new Point(22, 16),
                    AutoSize = true
                };

                Label lblName = new Label { Text = "Supplier name *", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(22, 54), AutoSize = true };
                Guna2TextBox txtName = new Guna2TextBox { Location = new Point(22, 74), Size = new Size(350, 34), BorderRadius = 8, PlaceholderText = "e.g. Fresh Market Trading", Text = existingName };

                Label lblContact = new Label { Text = "Contact person", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(22, 116), AutoSize = true };
                Guna2TextBox txtContact = new Guna2TextBox { Location = new Point(22, 136), Size = new Size(169, 34), BorderRadius = 8, PlaceholderText = "e.g. Jan Marco Barebe", Text = existingContact == "—" ? "" : existingContact };

                Label lblPhone = new Label { Text = "Phone number", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(203, 116), AutoSize = true };
                Guna2TextBox txtPhone = new Guna2TextBox { Location = new Point(203, 136), Size = new Size(169, 34), BorderRadius = 8, PlaceholderText = "09XX...", Text = existingPhone == "—" ? "" : existingPhone };

                Label lblAddress = new Label { Text = "Address", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(22, 178), AutoSize = true };
                Guna2TextBox txtAddress = new Guna2TextBox { Location = new Point(22, 198), Size = new Size(350, 34), BorderRadius = 8, PlaceholderText = "e.g. Davao City", Text = existingAddress == "—" ? "" : existingAddress };

                Label lblSupplied = new Label { Text = "Supplied items", Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), Location = new Point(22, 240), AutoSize = true };
                Guna2TextBox txtSupplied = new Guna2TextBox { Location = new Point(22, 260), Size = new Size(350, 34), BorderRadius = 8, PlaceholderText = "e.g. Meat, Vegetables", Text = existingSupplied == "—" ? "" : existingSupplied };

                Guna2Button btnCancel = new Guna2Button
                {
                    Text = "Cancel",
                    Location = new Point(22, 325),
                    Size = new Size(169, 38),
                    BorderRadius = 8,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(220, 216, 212),
                    FillColor = Color.White,
                    ForeColor = Color.FromArgb(40, 36, 32),
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnCancel.Click += (s, e) => modal.Close();

                Guna2Button btnSave = new Guna2Button
                {
                    Text = isEdit ? "Update supplier" : "Save supplier",
                    Location = new Point(203, 325),
                    Size = new Size(169, 38),
                    BorderRadius = 8,
                    FillColor = Color.FromArgb(245, 138, 40),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnSave.Click += (s, e) =>
                {
                if (string.IsNullOrWhiteSpace(txtName.Text))
                {
                    MessageBox.Show("Please enter the supplier name.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        if (isEdit)
                        {
                            string sql = @"UPDATE suppliers 
                                               SET name = @name, contact_person = @contact, phone = @phone, address = @address, supplied_items = @supplied
                                               WHERE id = @id";
                            using (SqlCommand cmd = new SqlCommand(sql, conn))
                            {
                                cmd.Parameters.AddWithValue("@id", editSupplierId);
                                cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
                                cmd.Parameters.AddWithValue("@contact", string.IsNullOrWhiteSpace(txtContact.Text) ? (object)DBNull.Value : txtContact.Text.Trim());
                                cmd.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(txtPhone.Text) ? (object)DBNull.Value : txtPhone.Text.Trim());
                                cmd.Parameters.AddWithValue("@address", string.IsNullOrWhiteSpace(txtAddress.Text) ? (object)DBNull.Value : txtAddress.Text.Trim());
                                    cmd.Parameters.AddWithValue("@supplied", string.IsNullOrWhiteSpace(txtSupplied.Text) ? (object)DBNull.Value : txtSupplied.Text.Trim());
                                    cmd.ExecuteNonQuery();
                                }
                                resultId = editSupplierId;
                            }
                            else
                            {
                                string sql = @"INSERT INTO suppliers (name, contact_person, phone, address, supplied_items)
VALUES (@name, @contact, @phone, @address, @supplied);
SELECT SCOPE_IDENTITY();";
                                using (SqlCommand cmd = new SqlCommand(sql, conn))
                                {
                                    cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
                                    cmd.Parameters.AddWithValue("@contact", string.IsNullOrWhiteSpace(txtContact.Text) ? (object)DBNull.Value : txtContact.Text.Trim());
                                    cmd.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(txtPhone.Text) ? (object)DBNull.Value : txtPhone.Text.Trim());
                                    cmd.Parameters.AddWithValue("@address", string.IsNullOrWhiteSpace(txtAddress.Text) ? (object)DBNull.Value : txtAddress.Text.Trim());
                                    cmd.Parameters.AddWithValue("@supplied", string.IsNullOrWhiteSpace(txtSupplied.Text) ? (object)DBNull.Value : txtSupplied.Text.Trim());
                                    resultId = Convert.ToInt32(cmd.ExecuteScalar());
                                }
                            }
                        }
                        modal.DialogResult = DialogResult.OK;
                        modal.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error saving supplier: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                modal.Controls.AddRange(new Control[] { lblTitle, lblName, txtName, lblContact, txtContact, lblPhone, txtPhone, lblAddress, txtAddress, lblSupplied, txtSupplied, btnCancel, btnSave });
                modal.ShowDialog(owner);
            }
            return resultId;
        }
        public void LoadAllData()
        {
            LoadKPIs();
            LoadPurchaseOrders();
            LoadSuppliers();
        }
        private void LoadKPIs()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string invSql = @"
SELECT
ISNULL(SUM(stock_qty * ISNULL(unit_cost, 0)), 0) AS inv_val,
COUNT(1) AS total_items,
SUM(CASE WHEN stock_qty <= reorder_level THEN 1 ELSE 0 END) AS low_count
FROM ingredients";
                    using (SqlCommand cmd = new SqlCommand(invSql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            if (lblInventoryValue != null) lblInventoryValue.Text = $"₱{Convert.ToDecimal(r["inv_val"]):N2}";
                            if (lblItemsInStock != null) lblItemsInStock.Text = Convert.ToInt32(r["total_items"]).ToString("N0");
                            if (lblLowStockCount != null) lblLowStockCount.Text = (r["low_count"] != DBNull.Value ? Convert.ToInt32(r["low_count"]) : 0).ToString("N0");
                        }
                    }
                    decimal wasteMonth = Convert.ToDecimal(new SqlCommand("SELECT ISNULL(SUM(cost), 0) FROM waste_logs WHERE MONTH(logged_at) = MONTH(GETDATE()) AND YEAR(logged_at) = YEAR(GETDATE())", conn).ExecuteScalar());
                    if (lblWasteThisMonth != null) lblWasteThisMonth.Text = $"₱{wasteMonth:N2}";
                    string poKpiSql = @"
SELECT
SUM(CASE WHEN status IN ('draft', 'ordered') THEN 1 ELSE 0 END) AS open_cnt,
ISNULL(SUM(CASE WHEN status IN ('draft', 'ordered') THEN total_amount ELSE 0 END), 0) AS committed_amt,
SUM(CASE WHEN status = 'received' AND MONTH(created_at) = MONTH(GETDATE()) THEN 1 ELSE 0 END) AS rec_month
FROM purchase_orders";
                    using (SqlCommand cmdPo = new SqlCommand(poKpiSql, conn))
                    using (SqlDataReader r = cmdPo.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            int openCnt = r["open_cnt"] != DBNull.Value ? Convert.ToInt32(r["open_cnt"]) : 0;
                            decimal committed = Convert.ToDecimal(r["committed_amt"]);
                            int recMonth = r["rec_month"] != DBNull.Value ? Convert.ToInt32(r["rec_month"]) : 0;
                            if (lblOpenOrders != null) lblOpenOrders.Text = openCnt.ToString();
                            if (lblCommittedSpend != null) lblCommittedSpend.Text = $"₱{committed:N2}";
                            if (lblReceivedMonth != null) lblReceivedMonth.Text = recMonth.ToString();
                            if (btnTabPurchaseOrders != null)
                                btnTabPurchaseOrders.Text = openCnt > 0 ? $"Purchase orders ({openCnt})" : "Purchase orders";
                        }
                    }
                }
            }
            catch { }
        }
        public void LoadPurchaseOrders()
        {
            if (dgvPurchaseOrders == null) return;
            dgvPurchaseOrders.AllowUserToAddRows = false;
            dgvPurchaseOrders.AllowUserToDeleteRows = false;
            dgvPurchaseOrders.ReadOnly = true;
            dgvPurchaseOrders.RowHeadersVisible = false;
            Base44GridStyler.Apply(dgvPurchaseOrders);
            Base44GridStyler.Apply(dgvSuppliers);
            if (dgvPurchaseOrders.Columns.Count == 0)
            {
                dgvPurchaseOrders.Columns.Add("colPoNum", "PO #");
                dgvPurchaseOrders.Columns.Add("colSupplier", "SUPPLIER");
                dgvPurchaseOrders.Columns.Add("colItems", "ITEMS");
                dgvPurchaseOrders.Columns.Add("colExpected", "EXPECTED");
                dgvPurchaseOrders.Columns.Add("colTotal", "TOTAL");
                dgvPurchaseOrders.Columns.Add("colStatus", "STATUS");
                dgvPurchaseOrders.Columns.Add("colAction", "RECEIVE");
                dgvPurchaseOrders.Columns.Add("colViewOrder", "VIEW");
                dgvPurchaseOrders.Columns.Add("colDeletePo", "DELETE");
                dgvPurchaseOrders.Columns["colPoNum"].FillWeight = 65;
                dgvPurchaseOrders.Columns["colSupplier"].FillWeight = 135;
                dgvPurchaseOrders.Columns["colItems"].FillWeight = 145;
                dgvPurchaseOrders.Columns["colExpected"].FillWeight = 95;
                dgvPurchaseOrders.Columns["colTotal"].FillWeight = 85;
                dgvPurchaseOrders.Columns["colStatus"].FillWeight = 75;
                dgvPurchaseOrders.Columns["colAction"].FillWeight = 95;
                dgvPurchaseOrders.Columns["colViewOrder"].FillWeight = 75;
                dgvPurchaseOrders.Columns["colDeletePo"].FillWeight = 55;
            }
            dgvPurchaseOrders.Rows.Clear();
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = @"
SELECT po.id,
ISNULL(s.name, 'Unknown Supplier') AS supplier_name,
ISNULL((
SELECT STRING_AGG(CAST(CAST(poi.quantity AS INT) AS VARCHAR) + '× ' + i.name, ', ')
FROM purchase_order_items poi
JOIN ingredients i ON poi.ingredient_id = i.id
WHERE poi.purchase_order_id = po.id
), '—') AS items_summary,
po.expected_date,
po.total_amount,
po.status
FROM purchase_orders po
LEFT JOIN suppliers s ON po.supplier_id = s.id
ORDER BY po.id DESC";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int poId = Convert.ToInt32(r["id"]);
                            string status = r["status"].ToString().Trim().ToLower();
                            string displayStatus = status.Length > 0 ? status.Substring(0, 1).ToUpper() + status.Substring(1) : "";
                            string actionText = (status == "ordered" || status == "draft") ? "Mark Received" : "Completed";
                            int rowIdx = dgvPurchaseOrders.Rows.Add(
                            $"#{poId}",
                            r["supplier_name"].ToString(),
                            r["items_summary"].ToString(),
                            r["expected_date"] != DBNull.Value ? Convert.ToDateTime(r["expected_date"]).ToString("MMM dd, yyyy") : "—",
                            $"₱{Convert.ToDecimal(r["total_amount"]):N2}",
                            displayStatus,
                            actionText,
                            "View order",
                            "Delete"
                            );
                            dgvPurchaseOrders.Rows[rowIdx].Tag = poId;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading purchase orders: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadSuppliers()
        {
            if (dgvSuppliers == null) return;
            dgvSuppliers.AllowUserToAddRows = false;
            dgvSuppliers.AllowUserToDeleteRows = false;
            dgvSuppliers.ReadOnly = true;
            dgvSuppliers.RowHeadersVisible = false;
            if (dgvSuppliers.Columns.Count == 0)
            {
                dgvSuppliers.Columns.Add("colSupName", "SUPPLIER");
                dgvSuppliers.Columns.Add("colContact", "CONTACT PERSON");
                dgvSuppliers.Columns.Add("colPhone", "PHONE");
                dgvSuppliers.Columns.Add("colAddress", "ADDRESS");
                dgvSuppliers.Columns.Add("colSupplied", "SUPPLIED ITEMS");
                dgvSuppliers.Columns.Add("colSupEdit", "EDIT");
                dgvSuppliers.Columns.Add("colSupDelete", "DELETE");
                dgvSuppliers.Columns["colSupName"].FillWeight = 130;
                dgvSuppliers.Columns["colContact"].FillWeight = 115;
                dgvSuppliers.Columns["colPhone"].FillWeight = 95;
                dgvSuppliers.Columns["colAddress"].FillWeight = 115;
                dgvSuppliers.Columns["colSupplied"].FillWeight = 120;
                dgvSuppliers.Columns["colSupEdit"].FillWeight = 50;
                dgvSuppliers.Columns["colSupDelete"].FillWeight = 55;
            }
            dgvSuppliers.Rows.Clear();
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = "SELECT id, name, ISNULL(contact_person, '—') AS contact_person, ISNULL(phone, '—') AS phone, ISNULL(address, '—') AS address, ISNULL(supplied_items, '—') AS supplied_items FROM suppliers ORDER BY name ASC";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int rowIdx = dgvSuppliers.Rows.Add(
                            r["name"].ToString(),
                            r["contact_person"].ToString(),
                            r["phone"].ToString(),
                            r["address"].ToString(),
                            r["supplied_items"].ToString(),
                            "Edit",
                            "Delete"
                            );
                            dgvSuppliers.Rows[rowIdx].Tag = Convert.ToInt32(r["id"]);
                        }
                    }
                }
            }
            catch { }
        }
        private void DgvSuppliers_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null) return;
            string colName = dgvSuppliers.Columns[e.ColumnIndex].Name;
            if (colName == "colSupEdit")
            {
                e.CellStyle.ForeColor = Color.FromArgb(13, 148, 136);
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }
            else if (colName == "colSupDelete")
            {
                e.CellStyle.ForeColor = Color.FromArgb(220, 38, 38);
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            }
        }
        private void DgvSuppliers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvSuppliers.CurrentCell == null || dgvSuppliers.CurrentRow == null) return;
            if (!(dgvSuppliers.CurrentRow.Tag is int supId)) return;
            string colName = dgvSuppliers.CurrentCell.OwningColumn.Name;
            if (colName == "colSupEdit")
            {
                string curName = Convert.ToString(dgvSuppliers.CurrentRow.Cells["colSupName"].Value);
                string curContact = Convert.ToString(dgvSuppliers.CurrentRow.Cells["colContact"].Value);
                string curPhone = Convert.ToString(dgvSuppliers.CurrentRow.Cells["colPhone"].Value);
                string curAddress = Convert.ToString(dgvSuppliers.CurrentRow.Cells["colAddress"].Value);
                string curSupplied = Convert.ToString(dgvSuppliers.CurrentRow.Cells["colSupplied"].Value);
                if (ShowSupplierModal(this, connString, supId, curName, curContact, curPhone, curAddress, curSupplied) > 0)
                {
                    LoadSuppliers();
                    ToastNotification.Show(this, "Supplier updated.");
                }
            }
            else if (colName == "colSupDelete")
            {
                if (MessageBox.Show("Delete this supplier?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connString))
                        {
                            conn.Open();
                            using (SqlCommand cmd = new SqlCommand("DELETE FROM suppliers WHERE id = @id", conn))
                            {
                                cmd.Parameters.AddWithValue("@id", supId);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        LoadSuppliers();
                        ToastNotification.Show(this, "Supplier removed.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Cannot delete supplier (may be linked to existing purchase orders): " + ex.Message, "Delete Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
        }
        private void dgvPurchaseOrders_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null) return;
            string colName = dgvPurchaseOrders.Columns[e.ColumnIndex].Name;
            if (colName == "colStatus")
            {
                string st = e.Value.ToString();
                if (st.Equals("Received", StringComparison.OrdinalIgnoreCase)) e.CellStyle.ForeColor = Color.ForestGreen;
                else if (st.Equals("Ordered", StringComparison.OrdinalIgnoreCase)) e.CellStyle.ForeColor = Color.DarkOrange;
                else e.CellStyle.ForeColor = Color.DimGray;
            }
            else if (colName == "colAction")
            {
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                e.CellStyle.ForeColor = e.Value.ToString() == "Mark Received"
                ? Color.FromArgb(249, 115, 22)
                : Color.Gray;
            }
            else if (colName == "colViewOrder")
            {
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                e.CellStyle.ForeColor = Color.FromArgb(13, 148, 136);
            }
            else if (colName == "colDeletePo")
            {
                e.CellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                e.CellStyle.ForeColor = Color.FromArgb(220, 38, 38);
            }
        }
        private void dgvPurchaseOrders_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvPurchaseOrders.CurrentCell == null || dgvPurchaseOrders.CurrentRow == null) return;
            if (!(dgvPurchaseOrders.CurrentRow.Tag is int poId)) return;
            string colName = dgvPurchaseOrders.CurrentCell.OwningColumn.Name;
            if (colName == "colViewOrder")
            {
                ShowViewOrderModal(poId);
                return;
            }
            if (colName == "colDeletePo")
            {
                if (MessageBox.Show($"Delete Purchase Order #{poId}?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connString))
                        {
                            conn.Open();
                            using (SqlCommand cmdItems = new SqlCommand("DELETE FROM purchase_order_items WHERE purchase_order_id = @poId", conn))
                            {
                                cmdItems.Parameters.AddWithValue("@poId", poId);
                                cmdItems.ExecuteNonQuery();
                            }
                            using (SqlCommand cmdPo = new SqlCommand("DELETE FROM purchase_orders WHERE id = @poId", conn))
                            {
                                cmdPo.Parameters.AddWithValue("@poId", poId);
                                cmdPo.ExecuteNonQuery();
                            }
                        }
                        LoadAllData();
                        ToastNotification.Show(this, $"PO #{poId} deleted.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error deleting purchase order: " + ex.Message, "Delete Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                return;
            }
            if (colName != "colAction") return;
            string action = dgvPurchaseOrders.CurrentCell.Value?.ToString() ?? "";
            if (action != "Mark Received") return;
            if (MessageBox.Show($"Mark Purchase Order #{poId} as received and add items to inventory stock?", "Receive Order", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(connString))
                    {
                        conn.Open();
                        using (SqlTransaction trans = conn.BeginTransaction())
                        {
                            try
                            {
                                string stockSql = @"
UPDATE i
SET i.stock_qty = i.stock_qty + poi.quantity
FROM ingredients i
JOIN purchase_order_items poi ON i.id = poi.ingredient_id
WHERE poi.purchase_order_id = @poId";
                                using (SqlCommand cmdStock = new SqlCommand(stockSql, conn, trans))
                                {
                                    cmdStock.Parameters.AddWithValue("@poId", poId);
                                    cmdStock.ExecuteNonQuery();
                                }
                                using (SqlCommand cmdPo = new SqlCommand("UPDATE purchase_orders SET status = 'received' WHERE id = @poId", conn, trans))
                                {
                                    cmdPo.Parameters.AddWithValue("@poId", poId);
                                    cmdPo.ExecuteNonQuery();
                                }
                                trans.Commit();
                            }
                            catch
                            {
                                trans.Rollback();
                                throw;
                            }
                        }
                    }
                    LoadAllData();
                    (this.FindForm() as Form1)?.CheckSystemNotifications();
                    ToastNotification.Show(this, $"PO #{poId} received & stock updated.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error receiving purchase order: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        private void ShowViewOrderModal(int poId)
        {
            string supplier = "", expected = "—", status = "", notes = "—";
            decimal total = 0m;
            StringBuilder itemsSb = new StringBuilder();
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string sql = @"SELECT po.expected_date, po.total_amount, po.status, ISNULL(NULLIF(po.notes, ''), '—') AS notes, ISNULL(s.name, 'Unknown') AS sup_name
FROM purchase_orders po LEFT JOIN suppliers s ON po.supplier_id = s.id WHERE po.id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", poId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                supplier = r["sup_name"].ToString();
                                expected = r["expected_date"] != DBNull.Value ? Convert.ToDateTime(r["expected_date"]).ToString("MMM dd, yyyy") : "—";
                                total = Convert.ToDecimal(r["total_amount"]);
                                status = r["status"].ToString().ToUpper();
                                notes = r["notes"].ToString();
                            }
                        }
                    }
                    string itemSql = @"SELECT i.name, poi.quantity, i.unit, poi.unit_cost, (poi.quantity * poi.unit_cost) AS line_total
FROM purchase_order_items poi JOIN ingredients i ON poi.ingredient_id = i.id WHERE poi.purchase_order_id = @id";
                    using (SqlCommand icmd = new SqlCommand(itemSql, conn))
                    {
                        icmd.Parameters.AddWithValue("@id", poId);
                        using (SqlDataReader ir = icmd.ExecuteReader())
                        {
                            while (ir.Read())
                            {
                                string left = $"{Convert.ToDecimal(ir["quantity"]):0.##} {ir["unit"]} {ir["name"]}";
                                string right = $"₱{Convert.ToDecimal(ir["line_total"]):N2}";
                                itemsSb.AppendLine($"{left,-26}{right,14}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading purchase order: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            StringBuilder body = new StringBuilder();
            body.AppendLine($"{"Supplier:",-16}{supplier,24}");
            body.AppendLine($"{"Expected:",-16}{expected,24}");
            body.AppendLine($"{"Status:",-16}{status,24}");
            body.AppendLine("----------------------------------------");
            body.Append(itemsSb.ToString());
            body.AppendLine("----------------------------------------");
            body.AppendLine($"{"ORDER TOTAL:",-20}{"₱" + total.ToString("N2"),20}");
            body.AppendLine();
            body.AppendLine($"Notes: {notes}");
            using (Form modal = new Form())
            {
                modal.Text = $"Purchase Order #{poId}";
                modal.Size = new Size(440, 440);
                modal.StartPosition = FormStartPosition.CenterParent;
                modal.FormBorderStyle = FormBorderStyle.FixedDialog;
                modal.MaximizeBox = false;
                modal.MinimizeBox = false;
                modal.BackColor = Color.White;
                Label lblTitle = new Label { Text = $"Purchase Order #{poId}", Font = new Font("Segoe UI", 12F, FontStyle.Bold), Location = new Point(22, 16), AutoSize = true };
                Guna2Panel pnlBox = new Guna2Panel
                {
                    Location = new Point(22, 50),
                    Size = new Size(380, 285),
                    BorderRadius = 10,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(230, 226, 222),
                    FillColor = Color.FromArgb(252, 251, 249),
                    AutoScroll = true
                };
                Label lblBody = new Label { Text = body.ToString(), Font = new Font("Consolas", 9.5F), ForeColor = Color.FromArgb(45, 42, 40), Location = new Point(16, 14), AutoSize = true };
                pnlBox.Controls.Add(lblBody);
                Guna2Button btnClose = new Guna2Button
                {
                    Text = "Close",
                    Location = new Point(22, 348),
                    Size = new Size(380, 38),
                    BorderRadius = 8,
                    FillColor = Color.FromArgb(245, 138, 40),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnClose.Click += (s, e) => modal.Close();
                modal.Controls.AddRange(new Control[] { lblTitle, pnlBox, btnClose });
                modal.ShowDialog(this);
            }
        }
        private void btnToggleSuppliers_Click(object sender, EventArgs e)
        {
            pnlSuppliersSection.Visible = !pnlSuppliersSection.Visible;
            if (pnlSuppliersSection.Visible)
            {
                pnlSuppliersSection.BringToFront();
                LoadSuppliers();
            }
            btnToggleSuppliers.Text = pnlSuppliersSection.Visible ? "🚚 Hide suppliers" : "🚚 Suppliers";
        }
        private void btnCreatePO_Click(object sender, EventArgs e)
        {
            using (frmCreatePO modal = new frmCreatePO())
            {
                if (modal.ShowDialog() == DialogResult.OK)
                {
                    LoadAllData();
                    ToastNotification.Show(this, "Purchase order created.");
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
        private void btnTabStockOnHand_Click(object sender, EventArgs e)
        {
            if (this.FindForm() is Form1 mainForm)
            {
                mainForm.ShowView(new ucInventory());
            }
        }
        private void btnTabPurchaseOrders_Click(object sender, EventArgs e)
        {
            LoadAllData();
        }
        private void btnTabStockOnHand_Click_1(object sender, EventArgs e)
        {
        }
    }
}