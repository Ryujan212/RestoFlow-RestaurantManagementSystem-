using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class salesReport : UserControl
    {
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        private DateTime _startDate = DateTime.Today.AddDays(-7);
        private DateTime _endDate = DateTime.Today;
        private string _periodTitle = "Last 7 days";
        private bool _isLoading = false;
        private bool _bestGridStyled = false;

        public salesReport()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            ThemeHelper.ApplyGlobalGlassTheme(this);
            ThemeHelper.EnableDoubleBuffer(this);
            ThemeHelper.EnableDoubleBuffer(flpCategoryBars);
            ThemeHelper.EnableDoubleBuffer(dgvBestSelling);

            WireDesignerControls();

            this.Load += SalesReport_Load;
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible) LoadSalesReport();
            };
        }

        private void HideCalendarTodayFooter(Guna2DateTimePicker dtp)
        {
            if (dtp == null) return;
            foreach (Control c in dtp.Controls)
            {
                if (c is DateTimePicker inner)
                {
                    inner.DropDown -= InnerDatePicker_DropDown;
                    inner.DropDown += InnerDatePicker_DropDown;
                }
            }
        }

        private void InnerDatePicker_DropDown(object sender, EventArgs e)
        {
            if (!(sender is DateTimePicker inner)) return;
            try
            {
                const int DTM_GETMONTHCAL = 0x1008;
                const int GWL_STYLE = -16;
                const int MCS_NOTODAY = 0x0010;
                const int MCS_NOTODAYCIRCLE = 0x0008;

                IntPtr hMonthCal = SendMessage(inner.Handle, DTM_GETMONTHCAL, IntPtr.Zero, IntPtr.Zero);
                if (hMonthCal != IntPtr.Zero)
                {
                    int style = GetWindowLong(hMonthCal, GWL_STYLE);
                    SetWindowLong(hMonthCal, GWL_STYLE, style | MCS_NOTODAY | MCS_NOTODAYCIRCLE);
                }
            }
            catch { }
        }

        private void WireDesignerControls()
        {
            if (dtpStartDate != null)
            {
                dtpStartDate.Format = DateTimePickerFormat.Long;
                dtpStartDate.Value = _startDate;
                HideCalendarTodayFooter(dtpStartDate);
            }
            if (dtpEndDate != null)
            {
                dtpEndDate.Format = DateTimePickerFormat.Long;
                dtpEndDate.Value = _endDate;
                HideCalendarTodayFooter(dtpEndDate);
            }

            if (btnApply != null)
            {
                btnApply.Cursor = Cursors.Hand;
                btnApply.Click -= BtnApply_Click;
                btnApply.Click += BtnApply_Click;
            }

            if (btnExportPdf != null)
            {
                btnExportPdf.Cursor = Cursors.Hand;
            }
        }

        private void BtnApply_Click(object sender, EventArgs e)
        {
            DateTime sDt = dtpStartDate != null ? dtpStartDate.Value.Date : DateTime.Today.AddDays(-7);
            DateTime eDt = dtpEndDate != null ? dtpEndDate.Value.Date : DateTime.Today;

            if (sDt > eDt)
            {
                MessageBox.Show("Start Date cannot be later than End Date.", "Invalid Date Range", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _startDate = sDt;
            _endDate = eDt;
            _periodTitle = _startDate.ToString("MMM dd, yyyy") + " - " + _endDate.ToString("MMM dd, yyyy");
            if (label3 != null) label3.Text = _periodTitle;
            UpdateFilterPills(null);
            LoadSalesReport();
        }

        private void SalesReport_Load(object sender, EventArgs e)
        {
            _startDate = DateTime.Today.AddDays(-7);
            _endDate = DateTime.Today;
            if (dtpStartDate != null) dtpStartDate.Value = _startDate;
            if (dtpEndDate != null) dtpEndDate.Value = _endDate;

            UpdateFilterPills(btn7Days);
            InitBestSellingGrid();
            LoadSalesReport();

            CardHoverHelper.AttachKpiCard(pnlGrossSales, Color.FromArgb(251, 146, 60));
            CardHoverHelper.AttachKpiCard(pnlCogs, Color.FromArgb(251, 113, 133));
            CardHoverHelper.AttachKpiCard(pnlNetProfit, Color.FromArgb(52, 211, 153));

            CardHoverHelper.AttachKpiCard(pnlNetSales, Color.FromArgb(96, 165, 250));
            CardHoverHelper.AttachKpiCard(pnlOrdersCount, Color.FromArgb(251, 146, 60));
            CardHoverHelper.AttachKpiCard(pnlAvgOrder, Color.FromArgb(96, 165, 250));
        }

        public async void LoadSalesReport()
        {
            if (_isLoading || this.IsDisposed) return;
            _isLoading = true;
            DateTime startDt = _startDate.Date;
            DateTime endDtExclusive = _endDate.Date.AddDays(1);

            try
            {
                var data = await Task.Run(() =>
                {
                    decimal gross = 0m, net = 0m;
                    int orders = 0;
                    var labels = new List<string>();
                    var values = new List<decimal>();
                    var categories = new List<(string name, decimal rev)>();
                    var bestSelling = new List<(int rank, string name, string cat, int sold, decimal rev)>();

                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();

                        string kpiSql = @"
                            SELECT 
                                ISNULL(SUM(ISNULL(subtotal, total_amount)), 0) AS gross_sales,
                                ISNULL(SUM(total_amount), 0) AS net_sales,
                                COUNT(id) AS total_orders
                            FROM orders
                            WHERE created_at >= @startDt AND created_at < @endDt
                              AND LOWER(status) NOT IN ('refunded', 'cancelled')";

                        using (SqlCommand cmd = new SqlCommand(kpiSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@startDt", startDt);
                            cmd.Parameters.AddWithValue("@endDt", endDtExclusive);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                if (r.Read())
                                {
                                    gross = Convert.ToDecimal(r["gross_sales"]);
                                    net = Convert.ToDecimal(r["net_sales"]);
                                    orders = Convert.ToInt32(r["total_orders"]);
                                }
                            }
                        }

                        string revSql = @"
                            SELECT CAST(created_at AS DATE) AS dt, SUM(total_amount) AS rev
                            FROM orders
                            WHERE created_at >= @startDt AND created_at < @endDt
                              AND LOWER(status) NOT IN ('refunded', 'cancelled')
                            GROUP BY CAST(created_at AS DATE)
                            ORDER BY dt ASC";

                        using (SqlCommand cmd = new SqlCommand(revSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@startDt", startDt);
                            cmd.Parameters.AddWithValue("@endDt", endDtExclusive);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    labels.Add(Convert.ToDateTime(r["dt"]).ToString("MMM dd"));
                                    values.Add(Convert.ToDecimal(r["rev"]));
                                }
                            }
                        }

                        string catSql = @"
                            SELECT ISNULL(c.name, 'Uncategorized') AS cat_name, SUM(oi.quantity * oi.unit_price) AS cat_rev
                            FROM order_items oi
                            JOIN orders o ON oi.order_id = o.id
                            JOIN menu_items m ON oi.menu_item_id = m.id
                            LEFT JOIN menu_categories c ON m.category_id = c.id
                            WHERE o.created_at >= @startDt AND o.created_at < @endDt
                              AND LOWER(o.status) NOT IN ('refunded', 'cancelled')
                            GROUP BY c.name
                            ORDER BY cat_rev DESC";

                        using (SqlCommand cmd = new SqlCommand(catSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@startDt", startDt);
                            cmd.Parameters.AddWithValue("@endDt", endDtExclusive);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    categories.Add((r["cat_name"].ToString(), Convert.ToDecimal(r["cat_rev"])));
                                }
                            }
                        }

                        string topSql = @"
                            SELECT TOP 15 
                                m.name, ISNULL(c.name, 'General') AS cat, SUM(oi.quantity) AS sold, SUM(oi.quantity * oi.unit_price) AS rev
                            FROM order_items oi
                            JOIN orders o ON oi.order_id = o.id
                            JOIN menu_items m ON oi.menu_item_id = m.id
                            LEFT JOIN menu_categories c ON m.category_id = c.id
                            WHERE o.created_at >= @startDt AND o.created_at < @endDt
                              AND LOWER(o.status) NOT IN ('refunded', 'cancelled')
                            GROUP BY m.name, c.name
                            ORDER BY sold DESC";

                        int rank = 1;
                        using (SqlCommand cmd = new SqlCommand(topSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@startDt", startDt);
                            cmd.Parameters.AddWithValue("@endDt", endDtExclusive);
                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    bestSelling.Add((
                                        rank++,
                                        r["name"].ToString(),
                                        r["cat"].ToString(),
                                        Convert.ToInt32(r["sold"]),
                                        Convert.ToDecimal(r["rev"])
                                    ));
                                }
                            }
                        }
                    }

                    return (gross, net, orders, labels, values, categories, bestSelling);
                });

                if (this.IsDisposed) return;

                decimal cogs = Math.Round(data.net * 0.35m, 2);
                decimal profit = data.net - cogs;
                decimal avgOrder = data.orders > 0 ? Math.Round(data.net / data.orders, 2) : 0m;

                AnimateNumber(lblGrossSales, data.gross, true);
                AnimateNumber(lblCogs, cogs, true);
                AnimateNumber(lblNetProfit, profit, true);
                AnimateNumber(lblNetSales, data.net, true);
                AnimateNumber(lblTotalOrders, data.orders, false);
                AnimateNumber(lblAvgOrderValue, avgOrder, true);

                RenderRevenueChart(data.labels, data.values);
                RenderCategoryBars(data.categories, data.gross);
                RenderBestSellingTable(data.bestSelling);
            }
            catch (Exception ex)
            {
                if (!this.IsDisposed)
                {
                    MessageBox.Show("Error loading sales report: " + ex.Message, "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void RenderRevenueChart(List<string> labels, List<decimal> values)
        {
            chartRevenueByDay.Series.Clear();
            chartRevenueByDay.Legends.Clear();

            Series s = new Series("Revenue")
            {
                ChartType = SeriesChartType.Column,
                Color = Color.FromArgb(249, 115, 22),
                BorderWidth = 0
            };
            chartRevenueByDay.Series.Add(s);
            chartRevenueByDay.ChartAreas.First().AxisX.MajorGrid.Enabled = false;
            chartRevenueByDay.ChartAreas.First().AxisY.MajorGrid.LineColor = Color.WhiteSmoke;

            Base44GridStyler.AnimateBarChart(chartRevenueByDay, labels, values);
        }

        private void RenderCategoryBars(List<(string name, decimal rev)> categories, decimal totalGross)
        {
            flpCategoryBars.SuspendLayout();
            while (flpCategoryBars.Controls.Count > 0)
            {
                Control oldBar = flpCategoryBars.Controls[0];
                flpCategoryBars.Controls.RemoveAt(0);
                oldBar.Dispose();
            }

            var newBars = new Control[categories.Count];
            for (int i = 0; i < categories.Count; i++)
            {
                var c = categories[i];
                int pct = totalGross > 0 ? (int)Math.Round((c.rev / totalGross) * 100m) : 0;
                ucCategoryProgressBar bar = new ucCategoryProgressBar();
                bar.SetCategoryData(c.name, c.rev, pct);
                bar.Width = flpCategoryBars.Width - 20;
                bar.Margin = new Padding(0, 0, 0, 8);
                newBars[i] = bar;
            }
            flpCategoryBars.Controls.AddRange(newBars);
            flpCategoryBars.ResumeLayout(true);
        }

        private void InitBestSellingGrid()
        {
            if (_bestGridStyled || dgvBestSelling == null) return;
            _bestGridStyled = true;

            dgvBestSelling.AllowUserToAddRows = false;
            dgvBestSelling.AllowUserToDeleteRows = false;
            dgvBestSelling.ReadOnly = true;
            dgvBestSelling.RowHeadersVisible = false;
            Base44GridStyler.Apply(dgvBestSelling);

            dgvBestSelling.Columns.Clear();
            dgvBestSelling.Columns.Add("colRank", "#");
            dgvBestSelling.Columns.Add("colDish", "ITEM");
            dgvBestSelling.Columns.Add("colCat", "CATEGORY");
            dgvBestSelling.Columns.Add("colSold", "QTY SOLD");
            dgvBestSelling.Columns.Add("colRev", "REVENUE");
        }

        private void RenderBestSellingTable(List<(int rank, string name, string cat, int sold, decimal rev)> bestSelling)
        {
            InitBestSellingGrid();
            dgvBestSelling.SuspendLayout();
            dgvBestSelling.Rows.Clear();
            foreach (var item in bestSelling)
            {
                dgvBestSelling.Rows.Add(item.rank, item.name, item.cat, item.sold, "₱" + item.rev.ToString("N2"));
            }
            dgvBestSelling.ResumeLayout();
        }

        private List<(DateTime date, int orders, decimal discounts, decimal netSales, List<(string dishName, int qty, decimal rev)> dishes)> FetchDetailedDayByDayBreakdown()
        {
            var result = new List<(DateTime date, int orders, decimal discounts, decimal netSales, List<(string dishName, int qty, decimal rev)> dishes)>();
            DateTime startDt = _startDate.Date;
            DateTime endDtExclusive = _endDate.Date.AddDays(1);

            using (SqlConnection conn = AppSession.Instance.CreateConnection())
            {
                conn.Open();

                var dailyMap = new SortedDictionary<DateTime, (int orders, decimal discounts, decimal netSales, List<(string dishName, int qty, decimal rev)> dishes)>();

                string daySql = @"
                    SELECT 
                        CAST(created_at AS DATE) AS sale_date,
                        COUNT(id) AS ord_cnt,
                        ISNULL(SUM(ISNULL(discount_amount, 0)), 0) AS disc_sum,
                        ISNULL(SUM(total_amount), 0) AS net_sum
                    FROM orders
                    WHERE created_at >= @startDt AND created_at < @endDt
                      AND LOWER(status) NOT IN ('refunded', 'cancelled')
                    GROUP BY CAST(created_at AS DATE)
                    ORDER BY sale_date ASC";

                using (SqlCommand cmd = new SqlCommand(daySql, conn))
                {
                    cmd.Parameters.AddWithValue("@startDt", startDt);
                    cmd.Parameters.AddWithValue("@endDt", endDtExclusive);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            DateTime dt = Convert.ToDateTime(r["sale_date"]).Date;
                            dailyMap[dt] = (
                                Convert.ToInt32(r["ord_cnt"]),
                                Convert.ToDecimal(r["disc_sum"]),
                                Convert.ToDecimal(r["net_sum"]),
                                new List<(string dishName, int qty, decimal rev)>()
                            );
                        }
                    }
                }

                string itemDaySql = @"
                    SELECT 
                        CAST(o.created_at AS DATE) AS sale_date,
                        oi.name AS dish_name,
                        SUM(oi.quantity) AS qty_sold,
                        SUM(oi.quantity * oi.unit_price) AS item_rev
                    FROM order_items oi
                    JOIN orders o ON oi.order_id = o.id
                    WHERE o.created_at >= @startDt AND o.created_at < @endDt
                      AND LOWER(o.status) NOT IN ('refunded', 'cancelled')
                    GROUP BY CAST(o.created_at AS DATE), oi.name
                    ORDER BY sale_date ASC, qty_sold DESC";

                using (SqlCommand cmd = new SqlCommand(itemDaySql, conn))
                {
                    cmd.Parameters.AddWithValue("@startDt", startDt);
                    cmd.Parameters.AddWithValue("@endDt", endDtExclusive);
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            DateTime dt = Convert.ToDateTime(r["sale_date"]).Date;
                            if (dailyMap.TryGetValue(dt, out var entry))
                            {
                                entry.dishes.Add((
                                    r["dish_name"].ToString(),
                                    Convert.ToInt32(r["qty_sold"]),
                                    Convert.ToDecimal(r["item_rev"])
                                ));
                            }
                        }
                    }
                }

                foreach (var kv in dailyMap)
                {
                    result.Add((kv.Key, kv.Value.orders, kv.Value.discounts, kv.Value.netSales, kv.Value.dishes));
                }
            }

            return result;
        }

        private sealed class PdfLineItem
        {
            public bool IsSectionHeader;
            public string Col1;
            public string Col2;
            public string Col3;
            public string Col4;
            public bool IsBold;
        }

        private void ExportOfficialSalesPdf()
        {
            using (SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "Official PDF Sales Report (*.pdf)|*.pdf",
                DefaultExt = "pdf",
                FileName = "RestoFlow_SalesReport_" + _startDate.ToString("yyyyMMdd") + "_to_" + _endDate.ToString("yyyyMMdd") + ".pdf"
            })
            {
                if (sfd.ShowDialog() != DialogResult.OK) return;

                try
                {
                    var dailyBreakdown = FetchDetailedDayByDayBreakdown();
                    string storeName = string.IsNullOrWhiteSpace(AppSession.Instance.RestaurantName)
                        ? "RESTOFLOW RESTAURANT"
                        : AppSession.Instance.RestaurantName.ToUpper();

                    string storeAddress = "Davao City, Philippines";
                    try
                    {
                        using (SqlConnection conn = AppSession.Instance.CreateConnection())
                        {
                            conn.Open();
                            object addrVal = new SqlCommand("SELECT TOP 1 ISNULL(address, '') FROM dbo.restaurant_settings WHERE id = 1", conn).ExecuteScalar();
                            if (addrVal != null && !string.IsNullOrWhiteSpace(addrVal.ToString()))
                                storeAddress = addrVal.ToString().Trim();
                        }
                    }
                    catch { }

                    var lines = new List<PdfLineItem>();

                    lines.Add(new PdfLineItem { IsSectionHeader = true, Col1 = "1. OVERALL FINANCIAL SUMMARY (NON-VAT)" });
                    lines.Add(new PdfLineItem { Col1 = "Gross Sales", Col4 = lblGrossSales.Text, IsBold = true });
                    lines.Add(new PdfLineItem { Col1 = "Estimated COGS (35%)", Col4 = lblCogs.Text });
                    lines.Add(new PdfLineItem { Col1 = "Net Sales", Col4 = lblNetSales.Text, IsBold = true });
                    lines.Add(new PdfLineItem { Col1 = "Net Profit", Col4 = lblNetProfit.Text, IsBold = true });
                    lines.Add(new PdfLineItem { Col1 = "Total Orders Completed", Col4 = lblTotalOrders.Text });
                    lines.Add(new PdfLineItem { Col1 = "Average Order Value", Col4 = lblAvgOrderValue.Text });

                    lines.Add(new PdfLineItem { IsSectionHeader = true, Col1 = "2. DAY-BY-DAY SALES & DISHES BREAKDOWN" });
                    lines.Add(new PdfLineItem { Col1 = "Date / Dish Item", Col2 = "Orders / Qty", Col3 = "Discounts", Col4 = "Revenue", IsBold = true });

                    if (dailyBreakdown.Count == 0)
                    {
                        lines.Add(new PdfLineItem { Col1 = "No completed sales recorded in this period." });
                    }
                    else
                    {
                        foreach (var day in dailyBreakdown)
                        {
                            lines.Add(new PdfLineItem
                            {
                                Col1 = day.date.ToString("MMM dd, yyyy (ddd)"),
                                Col2 = day.orders + " order(s)",
                                Col3 = "Disc: ₱" + day.discounts.ToString("N2"),
                                Col4 = "₱" + day.netSales.ToString("N2"),
                                IsBold = true
                            });

                            foreach (var d in day.dishes)
                            {
                                lines.Add(new PdfLineItem
                                {
                                    Col1 = "   • " + d.dishName,
                                    Col2 = d.qty + "x",
                                    Col3 = "",
                                    Col4 = "₱" + d.rev.ToString("N2"),
                                    IsBold = false
                                });
                            }
                        }
                    }

                    lines.Add(new PdfLineItem { IsSectionHeader = true, Col1 = "3. TOP SELLING DISHES RANKING" });
                    lines.Add(new PdfLineItem { Col1 = "Rank & Dish Name", Col2 = "Category", Col3 = "Qty Sold", Col4 = "Total Revenue", IsBold = true });

                    foreach (DataGridViewRow row in dgvBestSelling.Rows)
                    {
                        if (row.IsNewRow) continue;
                        lines.Add(new PdfLineItem
                        {
                            Col1 = "#" + Convert.ToString(row.Cells[0].Value) + "  " + Convert.ToString(row.Cells[1].Value),
                            Col2 = Convert.ToString(row.Cells[2].Value),
                            Col3 = Convert.ToString(row.Cells[3].Value) + " sold",
                            Col4 = Convert.ToString(row.Cells[4].Value),
                            IsBold = false
                        });
                    }

                    int lineCursor = 0;
                    int pageNum = 1;

                    using (PrintDocument pd = new PrintDocument())
                    {
                        pd.PrinterSettings.PrinterName = "Microsoft Print to PDF";
                        pd.PrinterSettings.PrintToFile = true;
                        pd.PrinterSettings.PrintFileName = sfd.FileName;
                        pd.DocumentName = "RestoFlow Official Sales Report";

                        pd.PrintPage += (sender2, e2) =>
                        {
                            Graphics g = e2.Graphics;
                            float left = e2.MarginBounds.Left;
                            float right = e2.MarginBounds.Right;
                            float width = e2.MarginBounds.Width;
                            float y = e2.MarginBounds.Top;

                            using (Font fStore = new Font("Segoe UI", 16F, FontStyle.Bold))
                            using (Font fSub = new Font("Segoe UI", 9F, FontStyle.Regular))
                            using (Font fSec = new Font("Segoe UI", 10F, FontStyle.Bold))
                            using (Font fRowBold = new Font("Segoe UI", 9F, FontStyle.Bold))
                            using (Font fRow = new Font("Segoe UI", 9F, FontStyle.Regular))
                            using (SolidBrush brOrange = new SolidBrush(Color.FromArgb(245, 138, 40)))
                            using (SolidBrush brDark = new SolidBrush(Color.FromArgb(30, 28, 26)))
                            using (SolidBrush brGray = new SolidBrush(Color.DimGray))
                            using (SolidBrush brSecBg = new SolidBrush(Color.FromArgb(255, 247, 237)))
                            using (Pen penLine = new Pen(Color.FromArgb(225, 220, 215), 1f))
                            {
                                g.FillRectangle(brOrange, left, y, 6, 48);
                                g.DrawString(storeName, fStore, brDark, left + 14, y - 2);
                                g.DrawString(storeAddress + "   |   NON-VAT REGISTERED STORE", fSub, brGray, left + 14, y + 25);

                                string periodLabel = "Period: " + _startDate.ToString("MMM dd, yyyy") + " – " + _endDate.ToString("MMM dd, yyyy");
                                SizeF pSz = g.MeasureString(periodLabel, fRowBold);
                                g.DrawString(periodLabel, fRowBold, brDark, right - pSz.Width, y + 4);

                                string genLabel = "Generated: " + DateTime.Now.ToString("MMM dd, yyyy hh:mm tt") + "  (Page " + pageNum + ")";
                                SizeF gSz = g.MeasureString(genLabel, fSub);
                                g.DrawString(genLabel, fSub, brGray, right - gSz.Width, y + 25);

                                y += 58;
                                g.DrawLine(penLine, left, y, right, y);
                                y += 12;

                                StringFormat rightAlign = new StringFormat { Alignment = StringAlignment.Far };

                                while (lineCursor < lines.Count)
                                {
                                    var item = lines[lineCursor];
                                    float neededH = item.IsSectionHeader ? 32f : 20f;

                                    if (y + neededH > e2.MarginBounds.Bottom - 55)
                                    {
                                        pageNum++;
                                        e2.HasMorePages = true;
                                        return;
                                    }

                                    if (item.IsSectionHeader)
                                    {
                                        y += 4;
                                        g.FillRectangle(brSecBg, left, y, width, 24);
                                        g.DrawString(item.Col1, fSec, brDark, left + 8, y + 4);
                                        y += 28;
                                    }
                                    else
                                    {
                                        Font fUse = item.IsBold ? fRowBold : fRow;
                                        g.DrawString(item.Col1 ?? "", fUse, brDark, new RectangleF(left + 6, y, width * 0.48f, 18));
                                        g.DrawString(item.Col2 ?? "", fUse, brGray, new RectangleF(left + width * 0.50f, y, width * 0.18f, 18));
                                        g.DrawString(item.Col3 ?? "", fUse, brGray, new RectangleF(left + width * 0.68f, y, width * 0.15f, 18));
                                        g.DrawString(item.Col4 ?? "", fUse, brDark, new RectangleF(left + width * 0.83f, y, width * 0.17f - 6, 18), rightAlign);
                                        y += 20;
                                    }

                                    lineCursor++;
                                }

                                y += 18;
                                g.DrawLine(penLine, left, y, right, y);
                                y += 10;
                                g.DrawString("Prepared & Verified By: Store Owner   |   Signature: ___________________________", fSub, brGray, left, y);
                                e2.HasMorePages = false;
                            }
                        };

                        pd.Print();
                    }

                    ToastNotification.Show(this, "Official PDF Sales Report exported!");

                    if (File.Exists(sfd.FileName))
                    {
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = sfd.FileName,
                            UseShellExecute = true
                        });
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error exporting PDF report: " + ex.Message, "PDF Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnExportPdf_Click(object sender, EventArgs e)
        {
            ExportOfficialSalesPdf();
        }

        private void btnExportReport_Click(object sender, EventArgs e)
        {
            ExportOfficialSalesPdf();
        }

        private void AnimateNumber(Label lbl, decimal targetValue, bool isCurrency)
        {
            if (targetValue == 0) { lbl.Text = isCurrency ? "₱0.00" : "0"; return; }
            int steps = 20, currentStep = 0;
            Timer t = new Timer { Interval = 18 };
            t.Tick += (s, e) =>
            {
                if (this.IsDisposed || lbl.IsDisposed)
                {
                    t.Stop();
                    t.Dispose();
                    return;
                }
                currentStep++;
                double progress = 1.0 - Math.Pow(1.0 - ((double)currentStep / steps), 3);
                decimal val = targetValue * (decimal)progress;
                if (currentStep >= steps) { val = targetValue; t.Stop(); t.Dispose(); }
                lbl.Text = isCurrency ? "₱" + val.ToString("N2") : Math.Round(val).ToString("N0");
            };
            t.Start();
        }

        private void btn7Days_Click(object sender, EventArgs e)
        {
            _startDate = DateTime.Today.AddDays(-7);
            _endDate = DateTime.Today;
            if (dtpStartDate != null) dtpStartDate.Value = _startDate;
            if (dtpEndDate != null) dtpEndDate.Value = _endDate;
            _periodTitle = "Last 7 days";
            if (label3 != null) label3.Text = _periodTitle;
            UpdateFilterPills(btn7Days);
            LoadSalesReport();
        }

        private void btn14Days_Click(object sender, EventArgs e)
        {
            _startDate = DateTime.Today.AddDays(-14);
            _endDate = DateTime.Today;
            if (dtpStartDate != null) dtpStartDate.Value = _startDate;
            if (dtpEndDate != null) dtpEndDate.Value = _endDate;
            _periodTitle = "Last 14 days";
            if (label3 != null) label3.Text = _periodTitle;
            UpdateFilterPills(btn14Days);
            LoadSalesReport();
        }

        private void btn30Days_Click(object sender, EventArgs e)
        {
            _startDate = DateTime.Today.AddDays(-30);
            _endDate = DateTime.Today;
            if (dtpStartDate != null) dtpStartDate.Value = _startDate;
            if (dtpEndDate != null) dtpEndDate.Value = _endDate;
            _periodTitle = "Last 30 days";
            if (label3 != null) label3.Text = _periodTitle;
            UpdateFilterPills(btn30Days);
            LoadSalesReport();
        }

        private void UpdateFilterPills(Guna2Button activeBtn)
        {
            Guna2Button[] btns = { btn7Days, btn14Days, btn30Days };
            foreach (var b in btns)
            {
                if (b == null) continue;
                b.FillColor = (b == activeBtn) ? Color.FromArgb(30, 21, 14) : Color.White;
                b.ForeColor = (b == activeBtn) ? Color.White : Color.Black;
            }
        }
    }
}
