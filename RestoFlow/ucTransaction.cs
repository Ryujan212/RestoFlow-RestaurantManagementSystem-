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
        private int _pageSize = 10;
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

            dgvTransactions.Columns["colOrder"].FillWeight = 65;
            dgvTransactions.Columns["colDateTime"].FillWeight = 115;
            dgvTransactions.Columns["colType"].FillWeight = 75;
            dgvTransactions.Columns["colCashier"].FillWeight = 80;
            dgvTransactions.Columns["colWaiter"].FillWeight = 80;
            dgvTransactions.Columns["colChef"].FillWeight = 75;
            dgvTransactions.Columns["colItems"].FillWeight = 185;
            dgvTransactions.Columns["colPayment"].FillWeight = 75;
            dgvTransactions.Columns["colDiscount"].FillWeight = 75;
            dgvTransactions.Columns["colAmount"].FillWeight = 80;
            dgvTransactions.Columns["colStatus"].FillWeight = 75;
            dgvTransactions.Columns["colReceipt"].FillWeight = 60;
        }

        private void BuildPaginationFooter()
        {
            if (dgvTransactions == null || pnlPaginationFooter != null) return;

            dgvTransactions.Height = Math.Max(300, dgvTransactions.Height - 44);

            pnlPaginationFooter = new Panel
            {
                Location = new Point(dgvTransactions.Left, dgvTransactions.Bottom + 6),
                Size = new Size(dgvTransactions.Width, 38),
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };

            lblPageInfo = new Label
            {
                Text = "Showing 0 of 0 transactions",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.DimGray,
                Location = new Point(4, 10),
                AutoSize = true
            };

            flpPageButtons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                Location = new Point(pnlPaginationFooter.Width - 220, 4),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                BackColor = Color.Transparent
            };

            pnlPaginationFooter.Controls.Add(lblPageInfo);
            pnlPaginationFooter.Controls.Add(flpPageButtons);
            dgvTransactions.Parent.Controls.Add(pnlPaginationFooter);
            pnlPaginationFooter.BringToFront();
        }

        public void LoadTransactions()
        {
            if (dgvTransactions == null) return;
            if (dgvTransactions.Columns.Count == 0) SetupColumnsIfNeeded();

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
            Guna2CircleButton btnPrev = CreatePageButton("<", false, _currentPage > 1);
            btnPrev.Click += (s, e) => { if (_currentPage > 1) { _currentPage--; LoadTransactions(); } };
            flpPageButtons.Controls.Add(btnPrev);
            for (int p = 1; p <= totalPages; p++)
            {
                int pageNum = p;
                Guna2CircleButton btnNum = CreatePageButton(pageNum.ToString(), pageNum == _currentPage, true);
                btnNum.Click += (s, e) => { _currentPage = pageNum; LoadTransactions(); };
                flpPageButtons.Controls.Add(btnNum);
            }
            Guna2CircleButton btnNext = CreatePageButton(">", false, _currentPage < totalPages);
            btnNext.Click += (s, e) => { if (_currentPage < totalPages) { _currentPage++; LoadTransactions(); } };
            flpPageButtons.Controls.Add(btnNext);
        }
        private Guna2CircleButton CreatePageButton(string text, bool isActive, bool enabled)
        {
            return new Guna2CircleButton
            {
                Text = text,
                Size = new Size(28, 28),
                FillColor = isActive ? Color.FromArgb(245, 158, 11) : Color.White,
                ForeColor = isActive ? Color.White : (enabled ? Color.DimGray : Color.LightGray),
                BorderThickness = isActive ? 0 : 1,
                BorderColor = Color.FromArgb(230, 226, 222),
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                Enabled = enabled,
                Cursor = enabled ? Cursors.Hand : Cursors.Default,
                Margin = new Padding(2)
            };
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
        private void ShowReceiptModal(int orderId)
        {
            string restoName = "RESTOFLOW KITCHEN";
            string restoFooter = "Thank you!";
            string dateStr = "", typeStr = "", cashierStr = "", customerStr = "Walk-in", payStr = "CASH";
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
                    bool hasTaxCol = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'tax_amount'", conn).ExecuteScalar()) > 0;
                    bool hasDiscCol = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'discount_amount'", conn).ExecuteScalar()) > 0;
                    string subExpr = hasSubCol ? "ISNULL(o.subtotal, o.total_amount)" : "o.total_amount";
                    string taxExpr = hasTaxCol ? "ISNULL(o.tax_amount, 0)" : "CAST(0 AS DECIMAL(10,2))";
                    string discExpr = hasDiscCol ? "ISNULL(o.discount_amount, 0)" : "CAST(0 AS DECIMAL(10,2))";
                    string ordSql = $@"
SELECT o.created_at,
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
o.total_amount AS amount_tendered,
CAST(0 AS DECIMAL(10,2)) AS change_due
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
                                typeStr = r["order_type"].ToString();
                                cashierStr = r["cashier_name"].ToString();
                                customerStr = r["customer_name"].ToString();
                                subtotal = Convert.ToDecimal(r["subtotal"]);
                                vat = Convert.ToDecimal(r["tax_amount"]);
                                discount = Convert.ToDecimal(r["discount_amount"]);
                                total = Convert.ToDecimal(r["total_amount"]);
                                payStr = r["payment_method"].ToString();
                                received = Convert.ToDecimal(r["amount_tendered"]);
                                change = Convert.ToDecimal(r["change_due"]);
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
                Guna2Button btnClose = new Guna2Button
                {
                    Text = "Close",
                    Location = new Point(24, 576),
                    Size = new Size(215, 38),
                    BorderRadius = 8,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(220, 216, 212),
                    FillColor = Color.White,
                    ForeColor = Color.FromArgb(40, 36, 32),
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnClose.Click += (s, e) => modal.Close();
                Guna2Button btnPrint = new Guna2Button
                {
                    Text = "🖨  Print receipt",
                    Location = new Point(255, 576),
                    Size = new Size(215, 38),
                    BorderRadius = 8,
                    FillColor = Color.FromArgb(13, 148, 136),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnPrint.Click += (s, e) =>
                {
                    PrintDocument pd = new PrintDocument();
                    pd.PrintPage += (ps, pe) =>
                    {
                        pe.Graphics.DrawString(receiptText.ToString(), new Font("Consolas", 10F), Brushes.Black, 20, 20);
                    };
                    using (PrintPreviewDialog preview = new PrintPreviewDialog { Document = pd })
                    {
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