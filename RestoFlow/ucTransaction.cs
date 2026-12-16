using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class ucTransaction : UserControl
    {
        [DllImport("user32.dll")]
        private static extern bool HideCaret(IntPtr hWnd);

        private int _currentPage = 1;
        private int _pageSize = 15;
        private const int _rowHeight = 38;
        private int _totalRecords = 0;
        private bool _isLoading = false;
        private readonly Timer _searchDebounceTimer;

        private Panel _pnlPaginationBar;
        private Label _lblPageSummary;
        private FlowLayoutPanel _flpPageButtons;

        private string _restaurantName = "RESTOFLOW STORE";
        private string _restaurantAddress = "";
        private string _restaurantContact = "";
        private string _receiptFooter = "Thank you for your purchase!";

        private class TransactionExportRow
        {
            public int Id { get; set; }
            public DateTime CreatedAt { get; set; }
            public string CustomerName { get; set; }
            public string OrderType { get; set; }
            public string ProcessedBy { get; set; }
            public string PaymentMethod { get; set; }
            public string ReferenceNumber { get; set; }
            public decimal Subtotal { get; set; }
            public string DiscountType { get; set; }
            public decimal DiscountAmount { get; set; }
            public decimal TotalAmount { get; set; }
            public string Status { get; set; }
            public string RefundReason { get; set; }
            public string RefundNotes { get; set; }
            public int TotalQty { get; set; }
            public string ItemsSummary { get; set; }
        }

        public ucTransaction()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            ThemeHelper.EnableDoubleBuffer(this);

            if (txtSearchOrder != null)
            {
                txtSearchOrder.PlaceholderText = "Search Order #, Dish, Customer, Ref No., or Owner...";
            }

            if (btnExportCSV != null)
            {
                btnExportCSV.Text = "Export CSV";
                btnExportCSV.Click -= btnExportCSV_Click;
                btnExportCSV.Click += btnExportCSV_Click;
            }

            if (cmbStatusFilter != null)
            {
                cmbStatusFilter.SelectedIndexChanged += (s, e) =>
                {
                    _currentPage = 1;
                    LoadTransactionsAsync();
                };
            }

            _searchDebounceTimer = new Timer { Interval = 280 };
            _searchDebounceTimer.Tick += (s, e) =>
            {
                _searchDebounceTimer.Stop();
                _currentPage = 1;
                LoadTransactionsAsync();
            };

            if (txtSearchOrder != null)
            {
                txtSearchOrder.TextChanged += (s, e) =>
                {
                    _searchDebounceTimer.Stop();
                    _searchDebounceTimer.Start();
                };
            }

            BuildPaginationBar();

            this.Load += UcTransaction_Load;
            this.SizeChanged += (s, e) =>
            {
                int prevSize = _pageSize;
                RecalculateExactPageFit();
                if (_pageSize != prevSize && this.Visible)
                {
                    _currentPage = 1;
                    LoadTransactionsAsync();
                }
            };
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible)
                {
                    RecalculateExactPageFit();
                    LoadRestaurantSettingsAsync();
                    LoadTransactionsAsync();
                }
            };

            dgvTransactions.CellContentClick += DgvTransactions_CellContentClick;
            dgvTransactions.CellDoubleClick += DgvTransactions_CellDoubleClick;
        }

        private void EnsureRefundAuditColumns(SqlConnection conn)
        {
            try
            {
                string sql = @"
IF COL_LENGTH('dbo.orders', 'refund_reason') IS NULL
    ALTER TABLE dbo.orders ADD refund_reason NVARCHAR(150) NULL;
IF COL_LENGTH('dbo.orders', 'refund_notes') IS NULL
    ALTER TABLE dbo.orders ADD refund_notes NVARCHAR(500) NULL;";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }
        }

        private void BuildPaginationBar()
        {
            if (_pnlPaginationBar != null || dgvTransactions == null || dgvTransactions.Parent == null) return;

            _pnlPaginationBar = new Panel
            {
                Height = 44,
                BackColor = Color.Transparent
            };

            _lblPageSummary = new Label
            {
                Text = "Showing 0-0 of 0 transactions",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(95, 85, 75),
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(4, 12)
            };

            _flpPageButtons = new FlowLayoutPanel
            {
                Height = 38,
                Width = 520,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                BackColor = Color.Transparent,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            _pnlPaginationBar.Controls.Add(_lblPageSummary);
            _pnlPaginationBar.Controls.Add(_flpPageButtons);
            dgvTransactions.Parent.Controls.Add(_pnlPaginationBar);
            RecalculateExactPageFit();
        }

        private void RecalculateExactPageFit()
        {
            if (_pnlPaginationBar == null || dgvTransactions == null || dgvTransactions.Parent == null) return;

            int parentW = dgvTransactions.Parent.ClientSize.Width;
            int parentH = dgvTransactions.Parent.ClientSize.Height;
            if (parentH <= 240 || parentW <= 300) return;

            int sideMargin = dgvTransactions.Left;
            int rightEdge = parentW - sideMargin;
            dgvTransactions.Width = Math.Max(400, rightEdge - sideMargin);

            int toolbarTop = txtSearchOrder != null ? txtSearchOrder.Top : 16;
            int toolbarH = txtSearchOrder != null ? txtSearchOrder.Height : 36;

            if (btnExportCSV != null)
            {
                btnExportCSV.Top = toolbarTop;
                btnExportCSV.Height = toolbarH;
                btnExportCSV.Left = rightEdge - btnExportCSV.Width;
            }

            int rightToolbarLimit = btnExportCSV != null ? btnExportCSV.Left - 10 : rightEdge;

            if (cmbStatusFilter != null)
            {
                cmbStatusFilter.Top = toolbarTop;
                cmbStatusFilter.Height = toolbarH;
                cmbStatusFilter.Left = rightToolbarLimit - cmbStatusFilter.Width;
                rightToolbarLimit = cmbStatusFilter.Left - 10;
            }

            if (txtSearchOrder != null)
            {
                txtSearchOrder.Left = sideMargin;
                txtSearchOrder.Width = Math.Max(220, rightToolbarLimit - sideMargin);
            }

            int bottomMargin = 14;
            int barHeight = 44;
            int maxAvailableGridH = parentH - dgvTransactions.Top - barHeight - bottomMargin - 8;

            int headerH = dgvTransactions.ColumnHeadersVisible ? Math.Max(34, dgvTransactions.ColumnHeadersHeight) : 0;
            int exactRows = Math.Max(6, (maxAvailableGridH - headerH) / _rowHeight);

            _pageSize = exactRows;
            dgvTransactions.Height = headerH + (_pageSize * _rowHeight) + 2;

            _pnlPaginationBar.Location = new Point(dgvTransactions.Left, dgvTransactions.Bottom + 8);
            _pnlPaginationBar.Width = dgvTransactions.Width;
            _pnlPaginationBar.Height = barHeight;

            _flpPageButtons.Location = new Point(_pnlPaginationBar.Width - _flpPageButtons.Width, 3);
            _pnlPaginationBar.BringToFront();
        }

        private void RenderPaginationButtons()
        {
            if (_flpPageButtons == null || _lblPageSummary == null) return;

            int totalPages = Math.Max(1, (int)Math.Ceiling((double)_totalRecords / _pageSize));
            if (_currentPage > totalPages) _currentPage = totalPages;

            int startRow = _totalRecords == 0 ? 0 : ((_currentPage - 1) * _pageSize) + 1;
            int endRow = Math.Min(_totalRecords, _currentPage * _pageSize);
            _lblPageSummary.Text = "Showing " + startRow + "-" + endRow + " of " + _totalRecords + " transactions (Page " + _currentPage + " of " + totalPages + ")";

            _flpPageButtons.SuspendLayout();
            while (_flpPageButtons.Controls.Count > 0)
            {
                Control oldBtn = _flpPageButtons.Controls[0];
                _flpPageButtons.Controls.RemoveAt(0);
                oldBtn.Dispose();
            }

            Guna2Button btnNext = CreatePagePill("Next >", false, _currentPage < totalPages);
            btnNext.Width = 74;
            btnNext.Click += (s, e) =>
            {
                if (_currentPage < totalPages)
                {
                    _currentPage++;
                    LoadTransactionsAsync();
                }
            };
            _flpPageButtons.Controls.Add(btnNext);

            int windowSize = 5;
            int startPage = Math.Max(1, _currentPage - (windowSize / 2));
            int endPage = Math.Min(totalPages, startPage + windowSize - 1);
            if (endPage - startPage + 1 < windowSize)
            {
                startPage = Math.Max(1, endPage - windowSize + 1);
            }

            for (int p = endPage; p >= startPage; p--)
            {
                int targetPage = p;
                bool isActive = (p == _currentPage);
                Guna2Button btnNum = CreatePagePill(p.ToString(), isActive, true);
                btnNum.Click += (s, e) =>
                {
                    if (_currentPage != targetPage)
                    {
                        _currentPage = targetPage;
                        LoadTransactionsAsync();
                    }
                };
                _flpPageButtons.Controls.Add(btnNum);
            }

            Guna2Button btnPrev = CreatePagePill("< Prev", false, _currentPage > 1);
            btnPrev.Width = 74;
            btnPrev.Click += (s, e) =>
            {
                if (_currentPage > 1)
                {
                    _currentPage--;
                    LoadTransactionsAsync();
                }
            };
            _flpPageButtons.Controls.Add(btnPrev);

            _flpPageButtons.ResumeLayout(true);
        }

        private Guna2Button CreatePagePill(string text, bool isActive, bool isEnabled)
        {
            Guna2Button btn = new Guna2Button
            {
                Text = text,
                Size = new Size(38, 34),
                BorderRadius = 8,
                Font = new Font("Segoe UI", 9F, isActive ? FontStyle.Bold : FontStyle.Regular),
                FillColor = isActive ? Color.FromArgb(245, 138, 40) : Color.White,
                ForeColor = isActive ? Color.White : (isEnabled ? Color.FromArgb(40, 35, 30) : Color.Silver),
                BorderThickness = 1,
                BorderColor = isActive ? Color.FromArgb(245, 138, 40) : Color.FromArgb(222, 218, 214),
                Enabled = isEnabled,
                Margin = new Padding(4, 2, 0, 0),
                Cursor = isEnabled ? Cursors.Hand : Cursors.Default
            };
            btn.DisabledState.FillColor = Color.FromArgb(248, 246, 244);
            btn.DisabledState.ForeColor = Color.Silver;
            btn.DisabledState.BorderColor = Color.FromArgb(232, 228, 224);
            return btn;
        }

        private void UcTransaction_Load(object sender, EventArgs e)
        {
            LoadRestaurantSettingsAsync();
            StyleGrid();
            RecalculateExactPageFit();
            if (cmbStatusFilter != null && cmbStatusFilter.Items.Count > 0 && cmbStatusFilter.SelectedIndex < 0)
            {
                cmbStatusFilter.SelectedIndex = 0;
            }
            LoadTransactionsAsync();
        }

        private async void LoadRestaurantSettingsAsync()
        {
            try
            {
                var info = await Task.Run(() =>
                {
                    AppSession.Instance.RefreshSettings();
                    string name = string.IsNullOrWhiteSpace(AppSession.Instance.RestaurantName) ? "RESTOFLOW STORE" : AppSession.Instance.RestaurantName;
                    string footer = string.IsNullOrWhiteSpace(AppSession.Instance.ReceiptFooter) ? "Thank you for your purchase!" : AppSession.Instance.ReceiptFooter;
                    string addr = "";
                    string contact = "";

                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 ISNULL(address, '') AS address, ISNULL(contact_number, '') AS contact_number FROM dbo.restaurant_settings WHERE id = 1", conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                addr = r["address"].ToString().Trim();
                                contact = r["contact_number"].ToString().Trim();
                            }
                        }
                    }
                    return (name, addr, contact, footer);
                });

                if (!this.IsDisposed)
                {
                    _restaurantName = info.name;
                    _restaurantAddress = info.addr;
                    _restaurantContact = info.contact;
                    _receiptFooter = info.footer;
                }
            }
            catch { }
        }

        private void StyleGrid()
        {
            ThemeHelper.EnableDoubleBuffer(dgvTransactions);
            Base44GridStyler.Apply(dgvTransactions);

            dgvTransactions.AllowUserToAddRows = false;
            dgvTransactions.AllowUserToDeleteRows = false;
            dgvTransactions.ReadOnly = true;
            dgvTransactions.RowHeadersVisible = false;
            dgvTransactions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTransactions.ScrollBars = ScrollBars.None;
            dgvTransactions.RowTemplate.Height = _rowHeight;

            dgvTransactions.Columns.Clear();
            dgvTransactions.Columns.Add("colOrderId", "ORDER #");
            dgvTransactions.Columns.Add("colDateTime", "DATE & TIME");
            dgvTransactions.Columns.Add("colCustomer", "CUSTOMER");
            dgvTransactions.Columns.Add("colType", "TYPE");
            dgvTransactions.Columns.Add("colItems", "ITEMS ORDERED");
            dgvTransactions.Columns.Add("colMethod", "PAYMENT");
            dgvTransactions.Columns.Add("colRefNo", "REF / APPROVAL #");
            dgvTransactions.Columns.Add("colTotal", "TOTAL");
            dgvTransactions.Columns.Add("colStatus", "STATUS");

            DataGridViewButtonColumn btnViewCol = new DataGridViewButtonColumn
            {
                Name = "colAction",
                HeaderText = "RECEIPT",
                Text = "View",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat
            };
            dgvTransactions.Columns.Add(btnViewCol);

            dgvTransactions.Columns["colOrderId"].FillWeight = 68;
            dgvTransactions.Columns["colDateTime"].FillWeight = 128;
            dgvTransactions.Columns["colCustomer"].FillWeight = 95;
            dgvTransactions.Columns["colType"].FillWeight = 68;
            dgvTransactions.Columns["colItems"].FillWeight = 175;
            dgvTransactions.Columns["colMethod"].FillWeight = 70;
            dgvTransactions.Columns["colRefNo"].FillWeight = 110;
            dgvTransactions.Columns["colTotal"].FillWeight = 85;
            dgvTransactions.Columns["colStatus"].FillWeight = 75;
            dgvTransactions.Columns["colAction"].FillWeight = 66;
        }

        private static Dictionary<int, (string summary, int totalQty)> LoadItemsBreakdownMap(SqlConnection conn, List<int> orderIds)
        {
            var map = new Dictionary<int, (string summary, int totalQty)>();
            if (orderIds == null || orderIds.Count == 0) return map;

            string idList = string.Join(",", orderIds);
            string sql = @"
                SELECT 
                    oi.order_id,
                    oi.quantity,
                    oi.unit_price,
                    ISNULL(NULLIF(oi.name, ''), ISNULL(m.name, 'Item')) AS dish_name
                FROM dbo.order_items oi
                LEFT JOIN dbo.menu_items m ON m.id = oi.menu_item_id
                WHERE oi.order_id IN (" + idList + @")
                ORDER BY oi.order_id ASC, oi.id ASC";

            var temp = new Dictionary<int, List<string>>();
            var qtyTemp = new Dictionary<int, int>();

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    int oid = Convert.ToInt32(r["order_id"]);
                    int qty = Convert.ToInt32(r["quantity"]);
                    decimal price = Convert.ToDecimal(r["unit_price"]);
                    string name = r["dish_name"].ToString();

                    if (!temp.ContainsKey(oid))
                    {
                        temp[oid] = new List<string>();
                        qtyTemp[oid] = 0;
                    }
                    temp[oid].Add(qty + "x " + name + " (@" + price.ToString("F2") + ")");
                    qtyTemp[oid] += qty;
                }
            }

            foreach (var kv in temp)
            {
                map[kv.Key] = (string.Join(" | ", kv.Value), qtyTemp[kv.Key]);
            }
            return map;
        }

        public async void LoadTransactionsAsync()
        {
            if (_isLoading || this.IsDisposed) return;
            _isLoading = true;

            RecalculateExactPageFit();

            string search = txtSearchOrder?.Text.Trim() ?? "";
            string selectedStatus = cmbStatusFilter?.SelectedItem?.ToString() ?? "All statuses";
            int page = _currentPage;
            int pageSize = _pageSize;
            int offset = (page - 1) * pageSize;

            try
            {
                var result = await Task.Run(() =>
                {
                    var rawEntries = new List<(int id, DateTime dt, string cust, string type, string payMethod, string refNo, decimal total, string status)>();
                    int totalCount = 0;

                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        EnsureRefundAuditColumns(conn);

                        bool hasProcCol = Convert.ToInt32(new SqlCommand(
                            "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'processed_by'", conn).ExecuteScalar()) > 0;
                        string procExpr = hasProcCol
                            ? "ISNULL(NULLIF(o.processed_by, ''), 'Store Owner')"
                            : "'Store Owner'";

                        string statusCondition = "";
                        if (selectedStatus.Equals("Paid", StringComparison.OrdinalIgnoreCase))
                            statusCondition = "AND LOWER(ISNULL(o.status, 'completed')) NOT IN ('refunded', 'cancelled', 'pending')";
                        else if (selectedStatus.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                            statusCondition = "AND LOWER(ISNULL(o.status, '')) = 'pending'";
                        else if (selectedStatus.Equals("Refunded", StringComparison.OrdinalIgnoreCase))
                            statusCondition = "AND LOWER(ISNULL(o.status, '')) IN ('refunded', 'cancelled')";

                        string sql = @"
                            SELECT 
                                COUNT(1) OVER() AS TotalRecords,
                                o.id,
                                o.created_at,
                                ISNULL(NULLIF(o.customer_name, ''), 'Walk-in') AS customer_name,
                                ISNULL(NULLIF(o.order_type, ''), 'Dine-in') AS order_type,
                                ISNULL(p.payment_method, 'Cash') AS payment_method,
                                ISNULL(NULLIF(p.reference_number, ''), '-') AS reference_number,
                                o.total_amount,
                                CASE 
                                    WHEN LOWER(o.status) IN ('refunded', 'cancelled') THEN 'Refunded'
                                    WHEN LOWER(o.status) = 'pending' THEN 'Pending'
                                    ELSE 'Paid'
                                END AS status
                            FROM dbo.orders o
                            LEFT JOIN dbo.payments p ON p.order_id = o.id
                            WHERE 1 = 1
                              " + statusCondition + @"
                              AND (
                                  @search = '' 
                                  OR CAST(o.id AS VARCHAR(20)) LIKE '%' + @search + '%'
                                  OR ISNULL(o.customer_name, '') LIKE '%' + @search + '%'
                                  OR ISNULL(p.reference_number, '') LIKE '%' + @search + '%'
                                  OR " + procExpr + @" LIKE '%' + @search + '%'
                                  OR EXISTS (
                                      SELECT 1 FROM dbo.order_items oi2
                                      WHERE oi2.order_id = o.id AND ISNULL(oi2.name, '') LIKE '%' + @search + '%'
                                  )
                              )
                            ORDER BY o.id DESC
                            OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY;";

                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@search", search);
                            cmd.Parameters.AddWithValue("@offset", offset);
                            cmd.Parameters.AddWithValue("@pageSize", pageSize);

                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    if (totalCount == 0)
                                        totalCount = Convert.ToInt32(r["TotalRecords"]);

                                    rawEntries.Add((
                                        Convert.ToInt32(r["id"]),
                                        Convert.ToDateTime(r["created_at"]),
                                        r["customer_name"].ToString(),
                                        r["order_type"].ToString(),
                                        r["payment_method"].ToString(),
                                        r["reference_number"].ToString(),
                                        Convert.ToDecimal(r["total_amount"]),
                                        r["status"].ToString()
                                    ));
                                }
                            }
                        }

                        var itemsMap = LoadItemsBreakdownMap(conn, rawEntries.Select(x => x.id).ToList());

                        var rows = new List<object[]>();
                        foreach (var e in rawEntries)
                        {
                            string itemsText = itemsMap.TryGetValue(e.id, out var info) ? info.summary : "-";
                            rows.Add(new object[]
                            {
                                "#" + e.id,
                                e.dt.ToString("MMM dd, yyyy · hh:mm tt"),
                                e.cust,
                                e.type,
                                itemsText,
                                e.payMethod,
                                e.refNo,
                                "₱" + e.total.ToString("N2"),
                                e.status,
                                "View"
                            });
                        }

                        return (rows, totalCount);
                    }
                });

                if (this.IsDisposed) return;

                _totalRecords = result.totalCount;

                dgvTransactions.SuspendLayout();
                dgvTransactions.Rows.Clear();
                foreach (var row in result.rows)
                {
                    int idx = dgvTransactions.Rows.Add(row);
                    dgvTransactions.Rows[idx].Height = _rowHeight;
                    string st = row[8]?.ToString() ?? "";
                    if (st.Equals("Refunded", StringComparison.OrdinalIgnoreCase))
                        dgvTransactions.Rows[idx].Cells["colStatus"].Style.ForeColor = Color.Firebrick;
                    else if (st.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                        dgvTransactions.Rows[idx].Cells["colStatus"].Style.ForeColor = Color.DarkOrange;
                    else
                        dgvTransactions.Rows[idx].Cells["colStatus"].Style.ForeColor = Color.ForestGreen;
                }
                dgvTransactions.ResumeLayout();

                RecalculateExactPageFit();
                RenderPaginationButtons();
            }
            catch (Exception ex)
            {
                if (!this.IsDisposed)
                {
                    MessageBox.Show("Error loading transactions: " + ex.Message, "Transaction History", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void DgvTransactions_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dgvTransactions.Columns[e.ColumnIndex].Name == "colAction")
            {
                OpenOrderReceiptByRow(e.RowIndex);
            }
        }

        private void DgvTransactions_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            OpenOrderReceiptByRow(e.RowIndex);
        }

        private async void OpenOrderReceiptByRow(int rowIndex)
        {
            string rawId = dgvTransactions.Rows[rowIndex].Cells["colOrderId"].Value?.ToString() ?? "";
            rawId = rawId.Replace("#", "").Trim();
            if (!int.TryParse(rawId, out int orderId)) return;

            this.Cursor = Cursors.WaitCursor;
            try
            {
                var data = await Task.Run(() =>
                {
                    string typeLabel = "Dine-in";
                    string processedBy = "Store Owner";
                    string customer = "";
                    decimal sub = 0m, disc = 0m, total = 0m;
                    string discountType = "None";
                    string method = "Cash";
                    decimal received = 0m;
                    string refNo = "-";
                    string status = "Paid";
                    string refundReason = "";
                    string refundNotes = "";
                    DateTime createdAt = DateTime.Now;
                    StringBuilder itemsBuilder = new StringBuilder();

                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        EnsureRefundAuditColumns(conn);

                        bool hasProcCol = Convert.ToInt32(new SqlCommand(
                            "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'processed_by'", conn).ExecuteScalar()) > 0;
                        string procExpr = hasProcCol
                            ? "ISNULL(NULLIF(o.processed_by, ''), 'Store Owner')"
                            : "'Store Owner'";

                        bool hasDiscTypeCol = Convert.ToInt32(new SqlCommand(
                            "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'discount_type'", conn).ExecuteScalar()) > 0;
                        string discTypeExpr = hasDiscTypeCol
                            ? "ISNULL(NULLIF(o.discount_type, ''), 'None')"
                            : "'None'";

                        string orderSql = @"
                            SELECT TOP 1
                                o.order_type,
                                " + procExpr + @" AS processed_by,
                                ISNULL(o.customer_name, '') AS customer_name,
                                ISNULL(o.subtotal, o.total_amount) AS subtotal,
                                " + discTypeExpr + @" AS discount_type,
                                ISNULL(o.discount_amount, 0) AS discount_amount,
                                o.total_amount,
                                o.status,
                                ISNULL(o.refund_reason, '') AS refund_reason,
                                ISNULL(o.refund_notes, '') AS refund_notes,
                                o.created_at,
                                ISNULL(p.payment_method, 'Cash') AS payment_method,
                                ISNULL(p.amount_paid, o.total_amount) AS amount_paid,
                                ISNULL(NULLIF(p.reference_number, ''), '-') AS reference_number
                            FROM dbo.orders o
                            LEFT JOIN dbo.payments p ON p.order_id = o.id
                            WHERE o.id = @oid";

                        using (SqlCommand cmd = new SqlCommand(orderSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@oid", orderId);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (!r.Read()) return (found: false, typeLabel, processedBy, customer, items: "", sub, discountType, disc, total, method, received, refNo, status, refundReason, refundNotes, createdAt);

                                typeLabel = r["order_type"].ToString();
                                processedBy = r["processed_by"].ToString();
                                customer = r["customer_name"].ToString();
                                sub = Convert.ToDecimal(r["subtotal"]);
                                discountType = r["discount_type"].ToString();
                                disc = Convert.ToDecimal(r["discount_amount"]);
                                total = Convert.ToDecimal(r["total_amount"]);
                                status = r["status"].ToString();
                                refundReason = r["refund_reason"].ToString();
                                refundNotes = r["refund_notes"].ToString();
                                createdAt = Convert.ToDateTime(r["created_at"]);
                                method = r["payment_method"].ToString();
                                received = Convert.ToDecimal(r["amount_paid"]);
                                refNo = r["reference_number"].ToString();
                            }
                        }

                        string itemSql = @"
                            SELECT 
                                ISNULL(NULLIF(oi.name, ''), ISNULL(m.name, 'Item')) AS item_name,
                                oi.quantity,
                                oi.unit_price
                            FROM dbo.order_items oi
                            LEFT JOIN dbo.menu_items m ON m.id = oi.menu_item_id
                            WHERE oi.order_id = @oid";

                        using (SqlCommand cmdItems = new SqlCommand(itemSql, conn))
                        {
                            cmdItems.Parameters.AddWithValue("@oid", orderId);
                            using (SqlDataReader r = cmdItems.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    string itemName = r["item_name"].ToString();
                                    int qty = Convert.ToInt32(r["quantity"]);
                                    decimal price = Convert.ToDecimal(r["unit_price"]);
                                    decimal lineTotal = qty * price;
                                    itemsBuilder.AppendLine(qty + "x " + itemName + " ₱" + lineTotal.ToString("N2"));
                                }
                            }
                        }
                    }

                    return (found: true, typeLabel, processedBy, customer, items: itemsBuilder.ToString(), sub, discountType, disc, total, method, received, refNo, status, refundReason, refundNotes, createdAt);
                });

                this.Cursor = Cursors.Default;
                if (!this.IsDisposed && data.found)
                {
                    ShowReceiptModal(orderId, data.typeLabel, data.processedBy, data.customer, data.items, data.sub, data.discountType, data.disc, data.total, data.method, data.received, data.refNo, data.status, data.refundReason, data.refundNotes, data.createdAt);
                }
            }
            catch (Exception ex)
            {
                this.Cursor = Cursors.Default;
                MessageBox.Show("Error opening receipt: " + ex.Message, "Receipt Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void RefundOrder(int orderId)
        {
            string selectedReason = "";
            string explanationText = "";

            using (frmRefundModal modal = new frmRefundModal(orderId))
            {
                if (modal.ShowDialog(this) != DialogResult.OK) return;
                selectedReason = modal.SelectedRefundReason;
                explanationText = modal.RefundExplanation;
            }

            this.Cursor = Cursors.WaitCursor;
            try
            {
                await Task.Run(() =>
                {
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        EnsureRefundAuditColumns(conn);
                        using (SqlTransaction trans = conn.BeginTransaction())
                        {
                            try
                            {
                                string restoreSql = @"
                                    UPDATE m
                                    SET m.stock = ISNULL(m.stock, 0) + oi.quantity
                                    FROM dbo.menu_items m
                                    JOIN dbo.order_items oi ON oi.menu_item_id = m.id
                                    WHERE oi.order_id = @oid";
                                using (SqlCommand cmdRestore = new SqlCommand(restoreSql, conn, trans))
                                {
                                    cmdRestore.Parameters.AddWithValue("@oid", orderId);
                                    cmdRestore.ExecuteNonQuery();
                                }

                                string refundSql = @"
                                    UPDATE dbo.orders
                                    SET status = 'refunded',
                                        refund_reason = @reason,
                                        refund_notes = @notes
                                    WHERE id = @oid";
                                using (SqlCommand cmdRefund = new SqlCommand(refundSql, conn, trans))
                                {
                                    cmdRefund.Parameters.AddWithValue("@oid", orderId);
                                    cmdRefund.Parameters.AddWithValue("@reason", selectedReason);
                                    cmdRefund.Parameters.AddWithValue("@notes", explanationText);
                                    cmdRefund.ExecuteNonQuery();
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
                });

                this.Cursor = Cursors.Default;
                ToastNotification.Show(this, "Order #" + orderId + " refunded & stock restored.");
                LoadTransactionsAsync();
            }
            catch (Exception ex)
            {
                this.Cursor = Cursors.Default;
                MessageBox.Show("Error processing refund: " + ex.Message, "Refund Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowReceiptModal(
            int orderId, string typeLabel, string processedBy, string customer,
            string formattedItems, decimal sub, string discountType, decimal disc, decimal total,
            string method, decimal received, string refNo, string status,
            string refundReason, string refundNotes, DateTime createdAt)
        {
            using (Form rcp = new Form())
            {
                rcp.AutoScaleMode = AutoScaleMode.None;
                rcp.FormBorderStyle = FormBorderStyle.None;
                rcp.StartPosition = FormStartPosition.CenterParent;
                rcp.ClientSize = new Size(640, 680);
                rcp.BackColor = Color.FromArgb(192, 255, 192);

                Guna2Panel pnlOuter = new Guna2Panel
                {
                    Dock = DockStyle.Fill,
                    BorderRadius = 18,
                    BorderThickness = 2,
                    BorderColor = Color.FromArgb(34, 139, 34),
                    FillColor = Color.FromArgb(192, 255, 192),
                    Padding = new Padding(24)
                };
                rcp.Controls.Add(pnlOuter);

                Label lblHead = new Label
                {
                    Text = "Order Receipt — #" + orderId,
                    Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(20, 45, 25),
                    BackColor = Color.Transparent,
                    Location = new Point(24, 20),
                    AutoSize = true
                };
                Label lblCloseX = new Label
                {
                    Text = "✕",
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(35, 70, 40),
                    BackColor = Color.Transparent,
                    Location = new Point(594, 20),
                    AutoSize = true,
                    Cursor = Cursors.Hand
                };
                lblCloseX.Click += (s, e) => rcp.Close();
                pnlOuter.Controls.Add(lblHead);
                pnlOuter.Controls.Add(lblCloseX);

                Guna2Panel pnlReceiptBox = new Guna2Panel
                {
                    Location = new Point(24, 58),
                    Size = new Size(592, 526),
                    BorderRadius = 12,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(140, 180, 140),
                    FillColor = Color.White
                };
                pnlOuter.Controls.Add(pnlReceiptBox);

                int rtbWidth = 480;
                RichTextBox rtb = new RichTextBox
                {
                    Location = new Point((pnlReceiptBox.Width - rtbWidth) / 2, 14),
                    Size = new Size(rtbWidth, 500),
                    Font = new Font("Consolas", 8.5F),
                    ForeColor = Color.FromArgb(30, 28, 26),
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.None,
                    WordWrap = false,
                    ScrollBars = RichTextBoxScrollBars.None,
                    ReadOnly = true,
                    TabStop = false,
                    Cursor = Cursors.Arrow
                };
                rtb.GotFocus += (s, e) => { try { HideCaret(rtb.Handle); } catch { } };
                rtb.MouseDown += (s, e) => { try { HideCaret(rtb.Handle); } catch { } };

                int lineW = 48;
                string FormatLine(string left, string right)
                {
                    left = left ?? "";
                    right = right ?? "";
                    int maxLeft = Math.Max(10, lineW - right.Length - 2);
                    if (left.Length > maxLeft) left = left.Substring(0, maxLeft - 2) + "..";
                    int spaces = Math.Max(2, lineW - left.Length - right.Length);
                    return left + new string(' ', spaces) + right;
                }
                string CenterText(string text)
                {
                    text = text ?? "";
                    if (text.Length >= lineW) return text;
                    int pad = (lineW - text.Length) / 2;
                    return new string(' ', pad) + text;
                }

                bool isRefunded = status.Equals("Refunded", StringComparison.OrdinalIgnoreCase) ||
                                  status.Equals("Cancelled", StringComparison.OrdinalIgnoreCase);

                decimal change = method.Equals("Cash", StringComparison.OrdinalIgnoreCase) ? Math.Max(0, received - total) : 0m;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(CenterText(_restaurantName));
                if (!string.IsNullOrWhiteSpace(_restaurantAddress))
                    sb.AppendLine(CenterText(_restaurantAddress));
                if (!string.IsNullOrWhiteSpace(_restaurantContact))
                    sb.AppendLine(CenterText("Tel: " + _restaurantContact));
                sb.AppendLine(CenterText("ACKNOWLEDGEMENT RECEIPT"));
                if (isRefunded)
                {
                    sb.AppendLine(CenterText("*** REFUNDED TRANSACTION ***"));
                }
                sb.AppendLine(new string('-', lineW));
                sb.AppendLine(FormatLine("Order No.", "#" + orderId));
                sb.AppendLine(FormatLine(method.Equals("Card", StringComparison.OrdinalIgnoreCase) ? "Approval Code" : "Ref No.", refNo));
                sb.AppendLine(FormatLine("Date/Time", createdAt.ToString("MMM dd, yyyy · hh:mm tt")));
                sb.AppendLine(FormatLine("Order Type", typeLabel));
                sb.AppendLine(FormatLine("Processed By", processedBy));
                if (!string.IsNullOrWhiteSpace(customer))
                    sb.AppendLine(FormatLine("Customer", customer));
                sb.AppendLine(new string('-', lineW));

                char[] lineSplitChars = new char[] { '\r', '\n' };
                foreach (string rawLine in formattedItems.Split(lineSplitChars, StringSplitOptions.RemoveEmptyEntries))
                {
                    int pesoIdx = rawLine.LastIndexOf('₱');
                    if (pesoIdx > 0)
                    {
                        string itemPart = rawLine.Substring(0, pesoIdx).Trim();
                        string pricePart = rawLine.Substring(pesoIdx).Trim();
                        sb.AppendLine(FormatLine(itemPart, pricePart));
                    }
                    else
                    {
                        sb.AppendLine(rawLine);
                    }
                }

                sb.AppendLine(new string('-', lineW));
                sb.AppendLine(FormatLine("Subtotal", "₱" + sub.ToString("N2")));
                if (disc > 0)
                {
                    string discLabel = string.IsNullOrWhiteSpace(discountType) || discountType == "None" ? "Discount" : discountType;
                    sb.AppendLine(FormatLine(discLabel, "-₱" + disc.ToString("N2")));
                }
                sb.AppendLine(FormatLine("TOTAL AMOUNT", "₱" + total.ToString("N2")));
                sb.AppendLine(FormatLine("Payment Mode", method.ToUpper()));
                if (method.Equals("Cash", StringComparison.OrdinalIgnoreCase))
                {
                    sb.AppendLine(FormatLine("Amount Paid", "₱" + received.ToString("N2")));
                    sb.AppendLine(FormatLine("Change", "₱" + change.ToString("N2")));
                }

                if (isRefunded && (!string.IsNullOrWhiteSpace(refundReason) || !string.IsNullOrWhiteSpace(refundNotes)))
                {
                    sb.AppendLine(new string('-', lineW));
                    if (!string.IsNullOrWhiteSpace(refundReason))
                        sb.AppendLine("Refund Reason: " + refundReason);
                    if (!string.IsNullOrWhiteSpace(refundNotes))
                        sb.AppendLine("Explanation: " + refundNotes);
                }

                sb.AppendLine(new string('-', lineW));
                sb.AppendLine(CenterText("Accountable: " + processedBy));
                sb.AppendLine(CenterText(_receiptFooter));
                rtb.Text = sb.ToString();
                pnlReceiptBox.Controls.Add(rtb);

                bool canRefund = !isRefunded;

                Guna2Button btnClose = new Guna2Button
                {
                    Text = "Close",
                    Location = new Point(24, 604),
                    Size = new Size(170, 46),
                    BorderRadius = 10,
                    FillColor = Color.White,
                    ForeColor = Color.FromArgb(40, 35, 30),
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(140, 180, 140),
                    Cursor = Cursors.Hand
                };

                Guna2Button btnRefund = new Guna2Button
                {
                    Text = canRefund ? "Refund Transaction" : "Refunded",
                    Location = new Point(206, 604),
                    Size = new Size(210, 46),
                    BorderRadius = 10,
                    FillColor = canRefund ? Color.FromArgb(254, 226, 226) : Color.FromArgb(244, 244, 245),
                    ForeColor = canRefund ? Color.FromArgb(185, 28, 28) : Color.Gray,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    BorderThickness = 1,
                    BorderColor = canRefund ? Color.FromArgb(252, 165, 165) : Color.Gainsboro,
                    Enabled = canRefund,
                    Cursor = canRefund ? Cursors.Hand : Cursors.No
                };

                Guna2Button btnPrint = new Guna2Button
                {
                    Text = "Print receipt",
                    Location = new Point(428, 604),
                    Size = new Size(188, 46),
                    BorderRadius = 10,
                    FillColor = Color.FromArgb(13, 128, 122),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };

                btnClose.Click += (s, e) => rcp.Close();
                btnRefund.Click += (s, e) =>
                {
                    rcp.Close();
                    RefundOrder(orderId);
                };
                btnPrint.Click += (s, e) =>
                {
                    System.Drawing.Printing.PrintDocument pd = new System.Drawing.Printing.PrintDocument();
                    pd.DocumentName = "RestoFlow_Order" + orderId;
                    int lineCount = rtb.Lines.Length;
                    int paperHeight = Math.Max(520, (lineCount * 19) + 60);
                    pd.DefaultPageSettings.PaperSize = new System.Drawing.Printing.PaperSize("Thermal80mm", 345, paperHeight);
                    pd.DefaultPageSettings.Margins = new System.Drawing.Printing.Margins(12, 12, 16, 16);
                    pd.PrintPage += (ps, pe) =>
                    {
                        using (Font printFont = new Font("Consolas", 9.5F, FontStyle.Regular))
                        {
                            pe.Graphics.DrawString(rtb.Text, printFont, Brushes.Black, new PointF(12, 16));
                        }
                    };
                    using (PrintPreviewDialog preview = new PrintPreviewDialog())
                    {
                        preview.Document = pd;
                        preview.Text = "Order #" + orderId + " - Print Preview";
                        preview.StartPosition = FormStartPosition.CenterParent;
                        preview.Size = new Size(460, 720);
                        preview.PrintPreviewControl.Zoom = 1.0;
                        preview.ShowDialog(rcp);
                    }
                };

                pnlOuter.Controls.Add(btnClose);
                pnlOuter.Controls.Add(btnRefund);
                pnlOuter.Controls.Add(btnPrint);
                rcp.ShowDialog(this);
            }
        }

        private List<TransactionExportRow> FetchDetailedFilteredTransactions()
        {
            var rows = new List<TransactionExportRow>();
            string search = txtSearchOrder?.Text.Trim() ?? "";
            string selectedStatus = cmbStatusFilter?.SelectedItem?.ToString() ?? "All statuses";

            using (SqlConnection conn = AppSession.Instance.CreateConnection())
            {
                conn.Open();
                EnsureRefundAuditColumns(conn);

                bool hasProcCol = Convert.ToInt32(new SqlCommand(
                    "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'processed_by'", conn).ExecuteScalar()) > 0;
                string procExpr = hasProcCol
                    ? "ISNULL(NULLIF(o.processed_by, ''), 'Store Owner')"
                    : "'Store Owner'";

                bool hasDiscTypeCol = Convert.ToInt32(new SqlCommand(
                    "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'discount_type'", conn).ExecuteScalar()) > 0;
                string discTypeExpr = hasDiscTypeCol
                    ? "ISNULL(NULLIF(o.discount_type, ''), 'None')"
                    : "'None'";

                string statusCondition = "";
                if (selectedStatus.Equals("Paid", StringComparison.OrdinalIgnoreCase))
                    statusCondition = "AND LOWER(ISNULL(o.status, 'completed')) NOT IN ('refunded', 'cancelled', 'pending')";
                else if (selectedStatus.Equals("Pending", StringComparison.OrdinalIgnoreCase))
                    statusCondition = "AND LOWER(ISNULL(o.status, '')) = 'pending'";
                else if (selectedStatus.Equals("Refunded", StringComparison.OrdinalIgnoreCase))
                    statusCondition = "AND LOWER(ISNULL(o.status, '')) IN ('refunded', 'cancelled')";

                string sql = @"
                    SELECT 
                        o.id,
                        o.created_at,
                        ISNULL(NULLIF(o.customer_name, ''), 'Walk-in') AS customer_name,
                        ISNULL(NULLIF(o.order_type, ''), 'Dine-in') AS order_type,
                        " + procExpr + @" AS processed_by,
                        ISNULL(p.payment_method, 'Cash') AS payment_method,
                        ISNULL(NULLIF(p.reference_number, ''), '-') AS reference_number,
                        ISNULL(o.subtotal, o.total_amount) AS subtotal,
                        " + discTypeExpr + @" AS discount_type,
                        ISNULL(o.discount_amount, 0) AS discount_amount,
                        o.total_amount,
                        ISNULL(o.refund_reason, '') AS refund_reason,
                        ISNULL(o.refund_notes, '') AS refund_notes,
                        CASE 
                            WHEN LOWER(o.status) IN ('refunded', 'cancelled') THEN 'Refunded'
                            WHEN LOWER(o.status) = 'pending' THEN 'Pending'
                            ELSE 'Paid'
                        END AS status
                    FROM dbo.orders o
                    LEFT JOIN dbo.payments p ON p.order_id = o.id
                    WHERE 1 = 1
                      " + statusCondition + @"
                      AND (
                          @search = '' 
                          OR CAST(o.id AS VARCHAR(20)) LIKE '%' + @search + '%'
                          OR ISNULL(o.customer_name, '') LIKE '%' + @search + '%'
                          OR ISNULL(p.reference_number, '') LIKE '%' + @search + '%'
                          OR " + procExpr + @" LIKE '%' + @search + '%'
                          OR EXISTS (
                              SELECT 1 FROM dbo.order_items oi2
                              WHERE oi2.order_id = o.id AND ISNULL(oi2.name, '') LIKE '%' + @search + '%'
                          )
                      )
                    ORDER BY o.id DESC;";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@search", search);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            rows.Add(new TransactionExportRow
                            {
                                Id = Convert.ToInt32(r["id"]),
                                CreatedAt = Convert.ToDateTime(r["created_at"]),
                                CustomerName = r["customer_name"].ToString(),
                                OrderType = r["order_type"].ToString(),
                                ProcessedBy = r["processed_by"].ToString(),
                                PaymentMethod = r["payment_method"].ToString(),
                                ReferenceNumber = r["reference_number"].ToString(),
                                Subtotal = Convert.ToDecimal(r["subtotal"]),
                                DiscountType = r["discount_type"].ToString(),
                                DiscountAmount = Convert.ToDecimal(r["discount_amount"]),
                                TotalAmount = Convert.ToDecimal(r["total_amount"]),
                                RefundReason = r["refund_reason"].ToString(),
                                RefundNotes = r["refund_notes"].ToString(),
                                Status = r["status"].ToString()
                            });
                        }
                    }
                }

                var itemsMap = LoadItemsBreakdownMap(conn, rows.Select(x => x.Id).ToList());
                foreach (var row in rows)
                {
                    if (itemsMap.TryGetValue(row.Id, out var info))
                    {
                        row.ItemsSummary = info.summary;
                        row.TotalQty = info.totalQty;
                    }
                    else
                    {
                        row.ItemsSummary = "-";
                        row.TotalQty = 0;
                    }
                }
            }
            return rows;
        }

        private void btnExportCSV_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "Excel CSV Audit File (*.csv)|*.csv",
                DefaultExt = "csv",
                FileName = "RestoFlow_DetailedAudit_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv"
            })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        var allRows = FetchDetailedFilteredTransactions();
                        if (allRows.Count == 0)
                        {
                            MessageBox.Show("No matching transactions found to export.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }

                        var paidRows = allRows.Where(x => x.Status == "Paid").ToList();
                        var voidRows = allRows.Where(x => x.Status == "Refunded").ToList();

                        int totalPaidQty = paidRows.Sum(x => x.TotalQty);
                        decimal grossTotal = paidRows.Sum(x => x.Subtotal);
                        decimal discTotal = paidRows.Sum(x => x.DiscountAmount);
                        decimal netCollected = paidRows.Sum(x => x.TotalAmount);
                        decimal cashTotal = paidRows.Where(x => x.PaymentMethod.Equals("Cash", StringComparison.OrdinalIgnoreCase)).Sum(x => x.TotalAmount);
                        decimal gcashTotal = paidRows.Where(x => x.PaymentMethod.Equals("GCash", StringComparison.OrdinalIgnoreCase)).Sum(x => x.TotalAmount);
                        decimal cardTotal = paidRows.Where(x => x.PaymentMethod.Equals("Card", StringComparison.OrdinalIgnoreCase)).Sum(x => x.TotalAmount);
                        decimal voidTotal = voidRows.Sum(x => x.TotalAmount);

                        string filterStatus = cmbStatusFilter?.SelectedItem?.ToString() ?? "All statuses";
                        string searchFilter = string.IsNullOrWhiteSpace(txtSearchOrder?.Text) ? "None" : txtSearchOrder.Text.Trim();

                        StringBuilder csv = new StringBuilder();
                        csv.AppendLine(EscapeCsv(_restaurantName.ToUpper() + " - DETAILED TRANSACTION AUDIT & Z-READING LOG"));
                        csv.AppendLine(EscapeCsv("Generated: " + DateTime.Now.ToString("MMM dd, yyyy hh:mm:ss tt") + " | Accountable Owner: Store Owner"));
                        csv.AppendLine(EscapeCsv("Active Filter: " + filterStatus + " | Search Query: " + searchFilter));
                        csv.AppendLine();

                        csv.AppendLine("SECTION 1: END-OF-DAY PAYMENT & CASH DRAWER RECONCILIATION (PHP)");
                        csv.AppendLine("Metric,Value");
                        csv.AppendLine("Total Records Exported," + allRows.Count);
                        csv.AppendLine("Valid Paid Orders," + paidRows.Count);
                        csv.AppendLine("Refunded Orders," + voidRows.Count);
                        csv.AppendLine("Total Dishes Sold (Paid)," + totalPaidQty);
                        csv.AppendLine("Gross Sales Before Discounts (PHP)," + grossTotal.ToString("F2"));
                        csv.AppendLine("Total Discounts Applied (PHP)," + discTotal.ToString("F2"));
                        csv.AppendLine("Net Collected Sales (PHP)," + netCollected.ToString("F2"));
                        csv.AppendLine("  - Cash Drawer Collections (PHP)," + cashTotal.ToString("F2"));
                        csv.AppendLine("  - GCash Wallet Collections (PHP)," + gcashTotal.ToString("F2"));
                        csv.AppendLine("  - Card Terminal Collections (PHP)," + cardTotal.ToString("F2"));
                        csv.AppendLine("Total Refunded Amount (PHP)," + voidTotal.ToString("F2"));
                        csv.AppendLine();

                        csv.AppendLine("SECTION 2: ITEMIZED TRANSACTION AUDIT TRAIL");
                        csv.AppendLine("Order #,Date,Time,Customer,Order Type,Items Ordered,Total Qty,Subtotal (PHP),Discount Type,Discount (PHP),Net Total (PHP),Payment Mode,Ref / Approval #,Status,Refund Reason,Refund Explanation,Processed By");

                        foreach (var r in allRows)
                        {
                            csv.AppendLine(string.Join(",",
                                EscapeCsv("#" + r.Id),
                                "\"=\"\"" + r.CreatedAt.ToString("MM/dd/yyyy") + "\"\"\"",
                                "\"=\"\"" + r.CreatedAt.ToString("hh:mm tt") + "\"\"\"",
                                EscapeCsv(r.CustomerName),
                                EscapeCsv(r.OrderType),
                                EscapeCsv(r.ItemsSummary),
                                r.TotalQty.ToString(),
                                r.Subtotal.ToString("F2"),
                                EscapeCsv(r.DiscountType),
                                r.DiscountAmount.ToString("F2"),
                                r.TotalAmount.ToString("F2"),
                                EscapeCsv(r.PaymentMethod),
                                EscapeCsv(r.ReferenceNumber),
                                EscapeCsv(r.Status),
                                EscapeCsv(string.IsNullOrWhiteSpace(r.RefundReason) ? "-" : r.RefundReason),
                                EscapeCsv(string.IsNullOrWhiteSpace(r.RefundNotes) ? "-" : r.RefundNotes),
                                EscapeCsv(r.ProcessedBy)
                            ));
                        }

                        csv.AppendLine(string.Join(",",
                            EscapeCsv("PAID TOTALS"),
                            "",
                            "",
                            "",
                            "",
                            EscapeCsv(paidRows.Count + " Paid Order(s)"),
                            totalPaidQty.ToString(),
                            grossTotal.ToString("F2"),
                            "",
                            discTotal.ToString("F2"),
                            netCollected.ToString("F2"),
                            "",
                            "",
                            "",
                            "",
                            "",
                            ""
                        ));

                        File.WriteAllText(sfd.FileName, csv.ToString(), new UTF8Encoding(true));
                        ToastNotification.Show(this, "Detailed Excel CSV audit exported!");

                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = sfd.FileName,
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error exporting CSV: " + ex.Message, "CSV Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private static string EscapeCsv(string val)
        {
            val = val ?? "";
            if (val.Contains(",") || val.Contains("\"") || val.Contains("\n"))
            {
                return "\"" + val.Replace("\"", "\"\"") + "\"";
            }
            return val;
        }
    }
}
