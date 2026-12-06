using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class ucTransaction : UserControl
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";
        private bool _isInitialized = false;

        private int _currentPage = 1;
        private int _pageSize = 15;
        private int _totalRecords = 0;

        private Panel pnlPaginationFooter;
        private Label lblPageInfo;
        private FlowLayoutPanel flpPageButtons;

        public ucTransaction()
        {
            InitializeComponent();
            this.Load += UcTransaction_Load;
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible && _isInitialized)
                {
                    _currentPage = 1;
                    LoadTransactions();
                }
            };
        }

        private void UcTransaction_Load(object sender, EventArgs e)
        {
            if (this.DesignMode || _isInitialized) return;
            _isInitialized = true;

            if (txtSearchOrder != null)
            {
                txtSearchOrder.PlaceholderText = "Search by order ID, cashier or waiter...";
                txtSearchOrder.TextChanged += (s, ev) => { _currentPage = 1; LoadTransactions(); };
            }

            if (cmbStatusFilter != null)
            {
                if (cmbStatusFilter.Items.Count == 0)
                {
                    cmbStatusFilter.Items.AddRange(new object[] { "All statuses", "Paid", "Served", "Preparing", "New", "Refunded", "Cancelled" });
                }
                cmbStatusFilter.SelectedIndex = 0;
                cmbStatusFilter.SelectedIndexChanged += (s, ev) => { _currentPage = 1; LoadTransactions(); };
            }

            if (btnExportCsv != null)
            {
                btnExportCsv.Click -= btnExportCsv_Click;
                btnExportCsv.Click += btnExportCsv_Click;
            }

            SetupColumnsIfNeeded();
            BuildPaginationFooter();

            dgvTransactions.CellClick -= DgvTransactions_CellClick;
            dgvTransactions.CellClick += DgvTransactions_CellClick;

            LoadTransactions();
        }

        private void SetupColumnsIfNeeded()
        {
            if (dgvTransactions == null) return;

            Base44GridStyler.Apply(dgvTransactions);
            dgvTransactions.Columns.Clear();

            dgvTransactions.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvTransactions.ColumnHeadersHeight = 40;
            dgvTransactions.RowTemplate.Height = 38;
            dgvTransactions.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvTransactions.DefaultCellStyle.Padding = new Padding(6, 2, 6, 2);

            dgvTransactions.Columns.Add("colOrder", "ORDER");
            dgvTransactions.Columns.Add("colDateTime", "DATE & TIME");
            dgvTransactions.Columns.Add("colType", "TYPE");
            dgvTransactions.Columns.Add("colCashier", "CASHIER");
            dgvTransactions.Columns.Add("colWaiter", "WAITER");
            dgvTransactions.Columns.Add("colChef", "CHEF");
            dgvTransactions.Columns.Add("colItems", "ITEMS");
            dgvTransactions.Columns.Add("colPayment", "PAYMENT");
            dgvTransactions.Columns.Add("colDiscount", "DISCOUNT");
            dgvTransactions.Columns.Add("colAmount", "AMOUNT");
            dgvTransactions.Columns.Add("colStatus", "STATUS");
            dgvTransactions.Columns.Add("colReceipt", "RECEIPT");

            dgvTransactions.Columns["colOrder"].FillWeight = 58;
            dgvTransactions.Columns["colDateTime"].FillWeight = 112;
            dgvTransactions.Columns["colType"].FillWeight = 70;
            dgvTransactions.Columns["colCashier"].FillWeight = 76;
            dgvTransactions.Columns["colWaiter"].FillWeight = 74;
            dgvTransactions.Columns["colChef"].FillWeight = 72;
            dgvTransactions.Columns["colItems"].FillWeight = 215;
            dgvTransactions.Columns["colPayment"].FillWeight = 72;
            dgvTransactions.Columns["colDiscount"].FillWeight = 72;
            dgvTransactions.Columns["colAmount"].FillWeight = 78;
            dgvTransactions.Columns["colStatus"].FillWeight = 72;
            dgvTransactions.Columns["colReceipt"].FillWeight = 56;
        }

        private void RecalculateDynamicPageSize()
        {
            if (dgvTransactions == null) return;
            Control container = dgvTransactions.Parent;
            int headerH = 40;
            int rowH = 38;
            int footerH = 42;
            int maxAvailH = Math.Max(rowH * 5, container.ClientSize.Height - dgvTransactions.Top - footerH - 14);
            int maxRowsThatFit = Math.Min(15, Math.Max(5, (maxAvailH - headerH - 2) / rowH));

            _pageSize = maxRowsThatFit;
            dgvTransactions.Height = headerH + (maxRowsThatFit * rowH) + 2;
            if (pnlPaginationFooter != null)
                pnlPaginationFooter.Top = dgvTransactions.Bottom + 6;
        }

        private void BuildPaginationFooter()
        {
            if (dgvTransactions == null || pnlPaginationFooter != null) return;

            Control container = dgvTransactions.Parent;
            int rightEdge = (btnExportCsv != null && btnExportCsv.Parent == container)
                ? btnExportCsv.Right
                : (container.ClientSize.Width - dgvTransactions.Left);

            int fitW = Math.Max(500, rightEdge - dgvTransactions.Left);
            dgvTransactions.Width = fitW;

            pnlPaginationFooter = new Panel
            {
                Location = new Point(dgvTransactions.Left, dgvTransactions.Bottom + 6),
                Size = new Size(fitW, 42),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };

            lblPageInfo = new Label
            {
                Text = "Showing 0 of 0 transactions",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.DimGray,
                Dock = DockStyle.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4, 0, 0, 0),
                AutoSize = true
            };

            flpPageButtons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Right,
                Padding = new Padding(0, 2, 4, 0),
                BackColor = Color.Transparent
            };

            pnlPaginationFooter.Controls.Add(lblPageInfo);
            pnlPaginationFooter.Controls.Add(flpPageButtons);
            container.Controls.Add(pnlPaginationFooter);
            pnlPaginationFooter.BringToFront();

            RecalculateDynamicPageSize();

            container.Resize += (s, e) =>
            {
                int newRight = (btnExportCsv != null && btnExportCsv.Parent == container)
                    ? btnExportCsv.Right
                    : (container.ClientSize.Width - dgvTransactions.Left);
                int newW = Math.Max(500, newRight - dgvTransactions.Left);
                dgvTransactions.Width = newW;
                pnlPaginationFooter.Width = newW;
                RecalculateDynamicPageSize();
            };
        }

        public void LoadTransactions()
        {
            if (dgvTransactions == null) return;
            if (dgvTransactions.Columns.Count == 0) SetupColumnsIfNeeded();

            RecalculateDynamicPageSize();
            dgvTransactions.Rows.Clear();

            string search = txtSearchOrder != null ? txtSearchOrder.Text.Trim() : "";
            string statusFilter = cmbStatusFilter?.SelectedItem?.ToString() ?? "All statuses";

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    bool hasChefCol = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'chef_id'", conn).ExecuteScalar()) > 0;
                    bool hasDiscCol = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'discount_amount'", conn).ExecuteScalar()) > 0;

                    string chefJoin = hasChefCol ? "LEFT JOIN users ch ON o.chef_id = ch.id" : "";
                    string chefSelect = hasChefCol ? "ISNULL(ch.full_name, '—') AS chef_name," : "'—' AS chef_name,";
                    string discSelect = hasDiscCol ? "ISNULL(o.discount_amount, 0) AS discount_amount," : "CAST(0 AS DECIMAL(10,2)) AS discount_amount,";

                    string whereClause = @"
                        WHERE (@search = '' 
                               OR CAST(o.id AS VARCHAR) LIKE '%' + @search + '%'
                               OR ISNULL(c.full_name, '') LIKE '%' + @search + '%'
                               OR ISNULL(w.full_name, '') LIKE '%' + @search + '%'
                               OR ISNULL(o.customer_name, '') LIKE '%' + @search + '%')
                          AND (@status = 'All statuses' OR LOWER(o.status) = LOWER(@status))";

                    string countSql = $@"
                        SELECT COUNT(1)
                        FROM orders o
                        LEFT JOIN users c ON o.cashier_id = c.id
                        LEFT JOIN users w ON o.waiter_id = w.id
                        {whereClause}";

                    using (SqlCommand cntCmd = new SqlCommand(countSql, conn))
                    {
                        cntCmd.Parameters.AddWithValue("@search", search);
                        cntCmd.Parameters.AddWithValue("@status", statusFilter);
                        _totalRecords = Convert.ToInt32(cntCmd.ExecuteScalar());
                    }
                    int offset = (_currentPage - 1) * _pageSize;
                    string query = $@"
SELECT
o.id,
o.created_at,
CASE
WHEN t.number IS NULL THEN 'Takeout'
WHEN CAST(t.number AS VARCHAR(20)) LIKE 'Table%' THEN CAST(t.number AS VARCHAR(20))
ELSE 'Table ' + CAST(t.number AS VARCHAR(20))
END AS order_type,
ISNULL(c.full_name, 'Admin') AS cashier_name,
ISNULL(w.full_name, '—') AS waiter_name,
{chefSelect}
ISNULL((
SELECT STRING_AGG(CAST(oi.quantity AS VARCHAR) + '× ' + m.name, ', ')
FROM order_items oi
JOIN menu_items m ON oi.menu_item_id = m.id
WHERE oi.order_id = o.id
), '—') AS items_summary,
UPPER(ISNULL(p.payment_method, 'CASH')) AS payment_method,
{discSelect}
o.total_amount,
o.status
FROM orders o
LEFT JOIN dining_tables t ON o.table_id = t.id
LEFT JOIN users c ON o.cashier_id = c.id
LEFT JOIN users w ON o.waiter_id = w.id
{chefJoin}
LEFT JOIN payments p ON p.order_id = o.id
{whereClause}
ORDER BY o.id DESC
OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@search", search);
                        cmd.Parameters.AddWithValue("@status", statusFilter);
                        cmd.Parameters.AddWithValue("@offset", offset);
                        cmd.Parameters.AddWithValue("@pageSize", _pageSize);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                int orderId = Convert.ToInt32(r["id"]);
                                decimal disc = Convert.ToDecimal(r["discount_amount"]);
                                string discText = disc > 0 ? $"-₱{disc:N2}" : "—";
                                string rawStatus = r["status"].ToString().Trim().ToLower();
                                string displayStatus = (rawStatus == "served" || rawStatus == "completed" || rawStatus == "paid")
                                ? "Paid"
                                : (rawStatus.Length > 0 ? rawStatus.Substring(0, 1).ToUpper() + rawStatus.Substring(1) : "Paid");
                                int rowIdx = dgvTransactions.Rows.Add(
                                $"#{orderId}",
                                Convert.ToDateTime(r["created_at"]).ToString("MMM dd · h:mm tt"),
                                r["order_type"].ToString(),
                                r["cashier_name"].ToString(),
                                r["waiter_name"].ToString(),
                                r["chef_name"].ToString(),
                                r["items_summary"].ToString(),
                                r["payment_method"].ToString(),
                                discText,
                                $"₱{Convert.ToDecimal(r["total_amount"]):N2}",
                                displayStatus,
                                "View"
                                );
                                dgvTransactions.Rows[rowIdx].Tag = orderId;
                            }
                        }
                    }
                }
                UpdatePaginationControls();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading transactions: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void UpdatePaginationControls()
        {
            if (lblPageInfo == null || flpPageButtons == null) return;
            int totalPages = Math.Max(1, (int)Math.Ceiling((double)_totalRecords / _pageSize));
            if (_currentPage > totalPages) _currentPage = totalPages;
            int startNum = _totalRecords == 0 ? 0 : ((_currentPage - 1) * _pageSize) + 1;
            int endNum = Math.Min(_currentPage * _pageSize, _totalRecords);
            lblPageInfo.Text = $"Showing {startNum}–{endNum} of {_totalRecords} transactions";
            flpPageButtons.Controls.Clear();
            Guna2Button btnPrev = CreatePageButton("<", false, _currentPage > 1);
            btnPrev.Click += (s, e) => { if (_currentPage > 1) { _currentPage--; LoadTransactions(); } };
            flpPageButtons.Controls.Add(btnPrev);
            for (int p = 1; p <= totalPages; p++)
            {
                int pageNum = p;
                Guna2Button btnNum = CreatePageButton(pageNum.ToString(), pageNum == _currentPage, true);
                btnNum.Click += (s, e) => { _currentPage = pageNum; LoadTransactions(); };
                flpPageButtons.Controls.Add(btnNum);
            }
            Guna2Button btnNext = CreatePageButton(">", false, _currentPage < totalPages);
            btnNext.Click += (s, e) => { if (_currentPage < totalPages) { _currentPage++; LoadTransactions(); } };
            flpPageButtons.Controls.Add(btnNext);
        }
        private Guna2Button CreatePageButton(string text, bool isActive, bool enabled)
        {
            Guna2Button btn = new Guna2Button
            {
                Text = text,
                Size = new Size(32, 32),
                BorderRadius = 16,
                FillColor = isActive ? Color.FromArgb(245, 158, 11) : Color.White,
                ForeColor = isActive ? Color.White : (enabled ? Color.FromArgb(55, 50, 46) : Color.LightGray),
                BorderThickness = isActive ? 0 : 1,
                BorderColor = Color.FromArgb(225, 221, 217),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Center,
                TextOffset = new Point(0, 0),
                Enabled = enabled,
                Cursor = enabled ? Cursors.Hand : Cursors.Default,
                Margin = new Padding(3)
            };
            btn.DisabledState.FillColor = Color.FromArgb(245, 243, 240);
            btn.DisabledState.ForeColor = Color.LightGray;
            btn.DisabledState.BorderColor = Color.FromArgb(230, 226, 222);
            return btn;
        }
        private void DgvTransactions_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (dgvTransactions.CurrentCell != null && dgvTransactions.CurrentCell.OwningColumn.Name == "colReceipt")
            {
                if (dgvTransactions.CurrentRow != null && dgvTransactions.CurrentRow.Tag is int orderId)
                {
                    ShowReceiptModal(orderId);
                }
            }
        }
        private void VoidOrRefundOrder(int orderId, Form parentModal)
        {
            using (Form reasonDlg = new Form())
            {
                reasonDlg.Text = $"Void / Refund Order #{orderId}";
                reasonDlg.Size = new Size(400, 230);
                reasonDlg.StartPosition = FormStartPosition.CenterParent;
                reasonDlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                reasonDlg.MaximizeBox = false;
                reasonDlg.MinimizeBox = false;
                reasonDlg.BackColor = Color.White;
                Label lbl = new Label
                {
                    Text = "Select or enter reason for void/refund:",
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Location = new Point(20, 18),
                    AutoSize = true
                };
                Guna2ComboBox cmbReason = new Guna2ComboBox
                {
                    Location = new Point(20, 48),
                    Size = new Size(344, 36),
                    BorderRadius = 8,
                    DropDownStyle = ComboBoxStyle.DropDown,
                    Font = new Font("Segoe UI", 9.5F)
                };
                cmbReason.Items.AddRange(new object[]
                {
"Wrong order punched",
"Customer cancelled order",
"Food quality / preparation issue",
"Duplicate transaction"
                });
                cmbReason.SelectedIndex = 0;
                Label lblNote = new Label
                {
                    Text = "This will mark the order as Refunded and restore item stocks.",
                    Font = new Font("Segoe UI", 8F),
                    ForeColor = Color.Firebrick,
                    Location = new Point(20, 94),
                    AutoSize = true
                };
                Guna2Button btnAbort = new Guna2Button
                {
                    Text = "Cancel",
                    Location = new Point(20, 134),
                    Size = new Size(165, 38),
                    BorderRadius = 8,
                    FillColor = Color.White,
                    ForeColor = Color.Black,
                    BorderThickness = 1,
                    BorderColor = Color.Gainsboro,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnAbort.Click += (s, e) => reasonDlg.Close();
                Guna2Button btnConfirmVoid = new Guna2Button
                {
                    Text = "Confirm Refund",
                    Location = new Point(199, 134),
                    Size = new Size(165, 38),
                    BorderRadius = 8,
                    FillColor = Color.FromArgb(220, 38, 38),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnConfirmVoid.Click += (s, e) =>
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
                                    using (SqlCommand cmdOrd = new SqlCommand("UPDATE orders SET status = 'refunded' WHERE id = @id", conn, trans))
                                    {
                                        cmdOrd.Parameters.AddWithValue("@id", orderId);
                                        cmdOrd.ExecuteNonQuery();
                                    }
                                    string restoreSql = @"
UPDATE m
SET m.stock = ISNULL(m.stock, 0) + oi.quantity
FROM dbo.menu_items m
JOIN dbo.order_items oi ON oi.menu_item_id = m.id
WHERE oi.order_id = @id;
IF OBJECT_ID('dbo.recipes', 'U') IS NOT NULL
BEGIN
UPDATE ing
SET ing.stock_qty = ing.stock_qty + (rec.quantity_required * oi.quantity)
FROM dbo.ingredients ing
JOIN dbo.recipes rec ON rec.ingredient_id = ing.id
JOIN dbo.order_items oi ON oi.menu_item_id = rec.menu_item_id
WHERE oi.order_id = @id;
END";
                                    using (SqlCommand cmdRest = new SqlCommand(restoreSql, conn, trans))
                                    {
                                        cmdRest.Parameters.AddWithValue("@id", orderId);
                                        cmdRest.ExecuteNonQuery();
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
                        reasonDlg.Close();
                        parentModal.Close();
                        LoadTransactions();
                        ToastNotification.Show(this, $"Order #{orderId} refunded & stock restored.");
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error processing refund: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                reasonDlg.Controls.AddRange(new Control[] { lbl, cmbReason, lblNote, btnAbort, btnConfirmVoid });
                reasonDlg.ShowDialog(parentModal);
            }
        }
        private void ShowReceiptModal(int orderId)
        {
            string restoName = "RESTOFLOW KITCHEN";
            string restoFooter = "Thank you!";
            string dateStr = "", typeStr = "", cashierStr = "", customerStr = "Walk-in", payStr = "CASH", orderStatus = "paid";
            decimal subtotal = 0m, vat = 0m, discount = 0m, total = 0m, received = 0m, change = 0m;
            StringBuilder itemsSb = new StringBuilder();
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    try
                    {
                        using (SqlCommand sCmd = new SqlCommand("SELECT TOP 1 restaurant_name, ISNULL(receipt_footer, 'Thank you!') AS footer FROM dbo.restaurant_settings WHERE id = 1", conn))
                        using (SqlDataReader sr = sCmd.ExecuteReader())
                        {
                            if (sr.Read())
                            {
                                restoName = sr["restaurant_name"].ToString().ToUpper();
                                restoFooter = sr["footer"].ToString();
                            }
                        }
                    }
                    catch { }
                    bool hasSubCol = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'subtotal'", conn).ExecuteScalar()) > 0;
                    bool hasVatCol = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'vat_amount'", conn).ExecuteScalar()) > 0;
                    bool hasTaxCol = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'tax_amount'", conn).ExecuteScalar()) > 0;
                    bool hasDiscCol = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'discount_amount'", conn).ExecuteScalar()) > 0;
                    string subExpr = hasSubCol ? "ISNULL(o.subtotal, o.total_amount)" : "o.total_amount";
                    string taxExpr = hasVatCol ? "ISNULL(o.vat_amount, 0)" : (hasTaxCol ? "ISNULL(o.tax_amount, 0)" : "CAST(0 AS DECIMAL(10,2))");
                    string discExpr = hasDiscCol ? "ISNULL(o.discount_amount, 0)" : "CAST(0 AS DECIMAL(10,2))";
                    string ordSql = $@"
SELECT o.created_at,
o.status,
CASE WHEN t.number IS NULL THEN 'Takeout'
WHEN CAST(t.number AS VARCHAR(20)) LIKE 'Table%' THEN CAST(t.number AS VARCHAR(20))
ELSE 'Table ' + CAST(t.number AS VARCHAR(20)) END AS order_type,
ISNULL(c.full_name, 'Admin') AS cashier_name,
ISNULL(NULLIF(o.customer_name, ''), 'Walk-in') AS customer_name,
{subExpr} AS subtotal,
{taxExpr} AS tax_amount,
{discExpr} AS discount_amount,
o.total_amount,
UPPER(ISNULL(p.payment_method, 'CASH')) AS payment_method,
ISNULL(p.amount_paid, o.total_amount) AS amount_tendered
FROM orders o
LEFT JOIN dining_tables t ON o.table_id = t.id
LEFT JOIN users c ON o.cashier_id = c.id
LEFT JOIN payments p ON p.order_id = o.id
WHERE o.id = @id";
                    using (SqlCommand cmd = new SqlCommand(ordSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", orderId);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                dateStr = Convert.ToDateTime(r["created_at"]).ToString("MMM dd · h:mm tt");
                                orderStatus = r["status"].ToString().Trim().ToLower();
                                typeStr = r["order_type"].ToString();
                                cashierStr = r["cashier_name"].ToString();
                                customerStr = r["customer_name"].ToString();
                                subtotal = Convert.ToDecimal(r["subtotal"]);
                                vat = Convert.ToDecimal(r["tax_amount"]);
                                discount = Convert.ToDecimal(r["discount_amount"]);
                                total = Convert.ToDecimal(r["total_amount"]);
                                payStr = r["payment_method"].ToString();
                                received = Convert.ToDecimal(r["amount_tendered"]);
                                change = Math.Max(0m, received - total);
                            }
                        }
                    }
                    string itemsSql = @"
SELECT oi.quantity, m.name, (oi.quantity * oi.unit_price) AS line_total
FROM order_items oi
JOIN menu_items m ON oi.menu_item_id = m.id
WHERE oi.order_id = @id";
                    using (SqlCommand iCmd = new SqlCommand(itemsSql, conn))
                    {
                        iCmd.Parameters.AddWithValue("@id", orderId);
                        using (SqlDataReader ir = iCmd.ExecuteReader())
                        {
                            while (ir.Read())
                            {
                                string left = $"{ir["quantity"]}× {ir["name"]}";
                                string right = $"₱{Convert.ToDecimal(ir["line_total"]):N2}";
                                itemsSb.AppendLine($"{left,-28}{right,14}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading receipt: " + ex.Message, "Receipt Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            StringBuilder receiptText = new StringBuilder();
            receiptText.AppendLine(restoName.PadLeft((42 + restoName.Length) / 2));
            if (orderStatus == "refunded" || orderStatus == "cancelled")
                receiptText.AppendLine("*** VOIDED / REFUNDED ***".PadLeft((42 + 25) / 2));
            receiptText.AppendLine("------------------------------------------");
            receiptText.AppendLine($"{"Order",-16}{"#" + orderId,26}");
            receiptText.AppendLine($"{"Date",-16}{dateStr,26}");
            receiptText.AppendLine($"{"Type",-16}{typeStr,26}");
            receiptText.AppendLine($"{"Cashier",-16}{cashierStr,26}");
            receiptText.AppendLine($"{"Customer",-16}{customerStr,26}");
            receiptText.AppendLine("------------------------------------------");
            receiptText.Append(itemsSb.ToString());
            receiptText.AppendLine("------------------------------------------");
            receiptText.AppendLine($"{"Subtotal",-22}{"₱" + subtotal.ToString("N2"),20}");
            if (discount > 0)
                receiptText.AppendLine($"{"Discount",-22}{"-₱" + discount.ToString("N2"),20}");
            receiptText.AppendLine($"{"VAT",-22}{"₱" + vat.ToString("N2"),20}");
            receiptText.AppendLine($"{"TOTAL",-22}{"₱" + total.ToString("N2"),20}");
            receiptText.AppendLine($"{"Payment",-22}{payStr,20}");
            receiptText.AppendLine($"{"Received",-22}{"₱" + received.ToString("N2"),20}");
            receiptText.AppendLine($"{"Change",-22}{"₱" + change.ToString("N2"),20}");
            receiptText.AppendLine("------------------------------------------");
            receiptText.AppendLine(restoFooter.PadLeft((42 + restoFooter.Length) / 2));
            using (Form modal = new Form())
            {
                modal.Text = $"Order #{orderId}";
                modal.Size = new Size(510, 670);
                modal.StartPosition = FormStartPosition.CenterParent;
                modal.FormBorderStyle = FormBorderStyle.FixedDialog;
                modal.MaximizeBox = false;
                modal.MinimizeBox = false;
                modal.BackColor = Color.White;
                Label lblHeader = new Label
                {
                    Text = $"Order #{orderId}",
                    Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 28, 26),
                    Location = new Point(24, 16),
                    AutoSize = true
                };
                Guna2Panel pnlBox = new Guna2Panel
                {
                    Location = new Point(24, 52),
                    Size = new Size(446, 510),
                    BorderRadius = 10,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(230, 226, 222),
                    FillColor = Color.FromArgb(252, 251, 249),
                    AutoScroll = true
                };
                Label lblReceiptBody = new Label
                {
                    Text = receiptText.ToString(),
                    Font = new Font("Consolas", 10F),
                    ForeColor = Color.FromArgb(45, 42, 40),
                    Location = new Point(20, 16),
                    AutoSize = true
                };
                pnlBox.Controls.Add(lblReceiptBody);
                bool canRefund = (orderStatus != "refunded" && orderStatus != "cancelled");
                Guna2Button btnClose = new Guna2Button
                {
                    Text = "Close",
                    Location = new Point(24, 576),
                    Size = new Size(canRefund ? 120 : 215, 38),
                    BorderRadius = 8,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(220, 216, 212),
                    FillColor = Color.White,
                    ForeColor = Color.FromArgb(40, 36, 32),
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnClose.Click += (s, e) => modal.Close();
                if (canRefund)
                {
                    Guna2Button btnRefund = new Guna2Button
                    {
                        Text = "Void / Refund",
                        Location = new Point(152, 576),
                        Size = new Size(142, 38),
                        BorderRadius = 8,
                        FillColor = Color.FromArgb(254, 226, 226),
                        ForeColor = Color.FromArgb(185, 28, 28),
                        BorderThickness = 1,
                        BorderColor = Color.FromArgb(252, 165, 165),
                        Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                        Cursor = Cursors.Hand
                    };
                    btnRefund.Click += (s, e) => VoidOrRefundOrder(orderId, modal);
                    modal.Controls.Add(btnRefund);
                }
                Guna2Button btnPrint = new Guna2Button
                {
                    Text = "🖨  Print receipt",
                    Location = new Point(canRefund ? 302 : 255, 576),
                    Size = new Size(canRefund ? 168 : 215, 38),
                    BorderRadius = 8,
                    FillColor = Color.FromArgb(13, 148, 136),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnPrint.Click += (s, e) =>
                {
                    PrintDocument pd = new PrintDocument();
                    pd.DocumentName = $"RestoFlow_Order_{orderId}";
                    int lineCount = receiptText.ToString().Split(new[] { '\r', '\n' }, StringSplitOptions.None).Length;
                    int paperHeight = Math.Max(520, (lineCount * 19) + 60);
                    pd.DefaultPageSettings.PaperSize = new PaperSize("Thermal80mm", 345, paperHeight);
                    pd.DefaultPageSettings.Margins = new Margins(12, 12, 16, 16);
                    pd.PrintPage += (ps, pe) =>
                    {
                        using (Font printFont = new Font("Consolas", 9.5F, FontStyle.Regular))
                        {
                            pe.Graphics.DrawString(receiptText.ToString(), printFont, Brushes.Black, new PointF(12, 16));
                        }
                    };
                    using (PrintPreviewDialog preview = new PrintPreviewDialog())
                    {
                        preview.Document = pd;
                        preview.Text = $"Order #{orderId} - Print Preview";
                        preview.StartPosition = FormStartPosition.CenterParent;
                        preview.Size = new Size(460, 720);
                        preview.PrintPreviewControl.Zoom = 1.0;
                        preview.ShowDialog(modal);
                    }
                };
                modal.Controls.AddRange(new Control[] { lblHeader, pnlBox, btnClose, btnPrint });
                modal.ShowDialog(this);
            }
        }
        private void btnExportCsv_Click(object sender, EventArgs e)
        {
            if (dgvTransactions == null) return;
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV File|*.csv", FileName = $"Transactions_{DateTime.Now:yyyyMMdd}.csv" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("Order,Date & Time,Type,Cashier,Waiter,Chef,Items,Payment,Discount,Amount,Status");
                    char q = (char)34;
                    foreach (DataGridViewRow row in dgvTransactions.Rows)
                    {
                        if (!row.IsNewRow)
                        {
                            string line = "";
                            int count = 0;
                            foreach (DataGridViewCell cell in row.Cells)
                            {
                                if (count >= 11) break;
                                if (count > 0) line += ",";
                                line += q + Convert.ToString(cell.Value) + q;
                                count++;
                            }
                            sb.AppendLine(line);
                        }
                    }
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    ToastNotification.Show(this, "Transactions exported to CSV.");
                }
            }
        }
    }
}