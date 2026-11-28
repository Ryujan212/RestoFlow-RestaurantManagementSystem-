using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using System.Linq;

namespace RestoFlow
{
    public partial class salesReport : UserControl
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";
        private int _daysRange = 7;

        public salesReport()
        {
            InitializeComponent();
            this.Load += SalesReport_Load;
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible) LoadSalesReport();
            };
        }

        private void SalesReport_Load(object sender, EventArgs e)
        {
            UpdateFilterPills(btn7Days);
            LoadSalesReport();
            CardHoverHelper.AttachKpiCard(pnlGrossSales, Color.FromArgb(251, 146, 60));     // Soft Orange
            CardHoverHelper.AttachKpiCard(pnlCogs, Color.FromArgb(251, 113, 133));          // Soft Rose
            CardHoverHelper.AttachKpiCard(pnlNetProfit, Color.FromArgb(52, 211, 153));      // Soft Mint Green

            CardHoverHelper.AttachKpiCard(pnlNetSales, Color.FromArgb(96, 165, 250));       // Soft Sky Blue
            CardHoverHelper.AttachKpiCard(pnlOrdersCount, Color.FromArgb(251, 146, 60));    // Soft Orange
            CardHoverHelper.AttachKpiCard(pnlAvgOrder, Color.FromArgb(96, 165, 250));       // Soft Sky Blue

        }

        public void LoadSalesReport()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    string kpiSql = @"
                        SELECT 
                            ISNULL(SUM(total_amount), 0) AS gross_sales,
                            ISNULL(SUM(subtotal - discount_amount), 0) AS net_sales,
                            COUNT(id) AS total_orders
                        FROM orders
                        WHERE created_at >= DATEADD(DAY, -@days, CAST(GETDATE() AS DATE))
                          AND status IN ('paid', 'completed', 'served', 'new', 'preparing', 'ready')";

                    decimal gross = 0m, net = 0m;
                    int orders = 0;

                    using (SqlCommand cmd = new SqlCommand(kpiSql, conn))
                    {
                        cmd.Parameters.AddWithValue("@days", _daysRange);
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

                    decimal cogs = Math.Round(net * 0.35m, 2);
                    decimal profit = net - cogs;
                    decimal avgOrder = orders > 0 ? Math.Round(gross / orders, 2) : 0m;

                    AnimateNumber(lblGrossSales, gross, true);
                    AnimateNumber(lblCogs, cogs, true);
                    AnimateNumber(lblNetProfit, profit, true);
                    AnimateNumber(lblNetSales, net, true);
                    AnimateNumber(lblTotalOrders, orders, false);
                    AnimateNumber(lblAvgOrderValue, avgOrder, true);

                    LoadRevenueChart(conn);
                    LoadCategoryBars(conn, gross);
                    LoadBestSellingTable(conn);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading sales report: " + ex.Message, "Report Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadRevenueChart(SqlConnection conn)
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


            var labels = new System.Collections.Generic.List<string>();
            var values = new System.Collections.Generic.List<decimal>();

            string sql = @"
                SELECT CAST(created_at AS DATE) AS dt, SUM(total_amount) AS rev
                FROM orders
                WHERE created_at >= DATEADD(DAY, -@days, CAST(GETDATE() AS DATE))
                  AND status IN ('paid', 'completed', 'served', 'new', 'preparing', 'ready')
                GROUP BY CAST(created_at AS DATE)
                ORDER BY dt ASC";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@days", _daysRange);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        labels.Add(Convert.ToDateTime(r["dt"]).ToString("MMM dd"));
                        values.Add(Convert.ToDecimal(r["rev"]));
                    }
                }
            }

            Base44GridStyler.AnimateBarChart(chartRevenueByDay, labels, values);
        }
        private void LoadCategoryBars(SqlConnection conn, decimal totalGross)
        {
            flpCategoryBars.Controls.Clear();

            string sql = @"
                SELECT ISNULL(c.name, 'Uncategorized') AS cat_name, SUM(oi.quantity * oi.unit_price) AS cat_rev
                FROM order_items oi
                JOIN orders o ON oi.order_id = o.id
                JOIN menu_items m ON oi.menu_item_id = m.id
                LEFT JOIN menu_categories c ON m.category_id = c.id
                WHERE o.created_at >= DATEADD(DAY, -@days, CAST(GETDATE() AS DATE))
                  AND o.status IN ('paid', 'completed', 'served', 'new', 'preparing', 'ready')
                GROUP BY c.name
                ORDER BY cat_rev DESC";

            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@days", _daysRange);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        decimal rev = Convert.ToDecimal(r["cat_rev"]);
                        int pct = totalGross > 0 ? (int)Math.Round((rev / totalGross) * 100m) : 0;

                        ucCategoryProgressBar bar = new ucCategoryProgressBar();
                        bar.SetCategoryData(r["cat_name"].ToString(), rev, pct);
                        bar.Width = flpCategoryBars.Width - 20;
                        bar.Margin = new Padding(0, 0, 0, 8);
                        flpCategoryBars.Controls.Add(bar);
                    }
                }
            }
        }

        private void LoadBestSellingTable(SqlConnection conn)
        {
            dgvBestSelling.AllowUserToAddRows = false;
            dgvBestSelling.AllowUserToDeleteRows = false;
            dgvBestSelling.ReadOnly = true;
            dgvBestSelling.RowHeadersVisible = false;
            Base44GridStyler.Apply(dgvBestSelling);

            if (dgvBestSelling.Columns.Count == 0)
            {
                dgvBestSelling.Columns.Add("colRank", "#");
                dgvBestSelling.Columns.Add("colDish", "ITEM");
                dgvBestSelling.Columns.Add("colCat", "CATEGORY");
                dgvBestSelling.Columns.Add("colSold", "QTY SOLD");
                dgvBestSelling.Columns.Add("colRev", "REVENUE");
            }

            dgvBestSelling.Rows.Clear();

            string sql = @"
                SELECT TOP 10 
                    m.name, ISNULL(c.name, 'General') AS cat, SUM(oi.quantity) AS sold, SUM(oi.quantity * oi.unit_price) AS rev
                FROM order_items oi
                JOIN orders o ON oi.order_id = o.id
                JOIN menu_items m ON oi.menu_item_id = m.id
                LEFT JOIN menu_categories c ON m.category_id = c.id
                WHERE o.created_at >= DATEADD(DAY, -@days, CAST(GETDATE() AS DATE))
                  AND o.status IN ('paid', 'completed', 'served', 'new', 'preparing', 'ready')
                GROUP BY m.name, c.name
                ORDER BY sold DESC";

            int rank = 1;
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@days", _daysRange);
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        dgvBestSelling.Rows.Add(
                            rank++,
                            r["name"].ToString(),
                            r["cat"].ToString(),
                            r["sold"].ToString(),
                            $"₱{Convert.ToDecimal(r["rev"]):N2}"
                        );
                    }
                }
            }
        }

        private void btnExportReport_Click(object sender, EventArgs e)
        {
            using (SaveFileDialog sfd = new SaveFileDialog { Filter = "CSV Report|*.csv", FileName = $"SalesReport_{_daysRange}Days_{DateTime.Now:yyyyMMdd}.csv" })
            {
                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine($"RestoFlow Sales Report (Last {_daysRange} Days)");
                    sb.AppendLine($"Gross Sales,{lblGrossSales.Text}");
                    sb.AppendLine($"Net Sales,{lblNetSales.Text}");
                    sb.AppendLine($"Net Profit,{lblNetProfit.Text}");
                    sb.AppendLine($"Total Orders,{lblTotalOrders.Text}");
                    File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                    ToastNotification.Show(this, "Sales report exported to CSV.");
                }
            }
        }

        private void AnimateNumber(Label lbl, decimal targetValue, bool isCurrency)
        {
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
        private void btn7Days_Click(object sender, EventArgs e)
        {
            _daysRange = 7;
            label3.Text = "Last 7 days";
            UpdateFilterPills(btn7Days);
            LoadSalesReport();
        }
        private void btn14Days_Click(object sender, EventArgs e)
        {
            _daysRange = 14;
            label3.Text = "Last 14 days";
            UpdateFilterPills(btn14Days);
            LoadSalesReport();
        }
        private void btn30Days_Click(object sender, EventArgs e)
        {
            _daysRange = 30;
            label3.Text = "Last 30 days";
            UpdateFilterPills(btn30Days);
            LoadSalesReport();
        }
        private void btnExportPdf_Click(object sender, EventArgs e)
        {
            btnExportReport_Click(sender, e);
        }
        private void UpdateFilterPills(Guna.UI2.WinForms.Guna2Button activeBtn)
        {
            Guna.UI2.WinForms.Guna2Button[] btns = { btn7Days, btn14Days, btn30Days };
            foreach (var b in btns)
            {
                if (b == null) continue;
                b.FillColor = (b == activeBtn) ? Color.FromArgb(30, 21, 14) : Color.White;
                b.ForeColor = (b == activeBtn) ? Color.White : Color.Black;
            }
        }
    }
}