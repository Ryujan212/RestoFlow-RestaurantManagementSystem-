using System;
using System.Collections.Generic;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class Dashboard : UserControl
    {
        public Dashboard()
        {
            InitializeComponent();
            this.Load += Dashboard_Load;
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible) LoadDashboardData();
            };
        }

        private void Dashboard_Load(object sender, EventArgs e)
        {
            CardHoverHelper.AttachKpiCard(pnlTodaySales, Color.FromArgb(251, 146, 60));     // Soft Orange
            CardHoverHelper.AttachKpiCard(pnlOrder, Color.FromArgb(52, 211, 153));          // Soft Mint Green
            CardHoverHelper.AttachKpiCard(pnlTablesOccupied, Color.FromArgb(96, 165, 250)); // Soft Sky Blue
            CardHoverHelper.AttachKpiCard(pnlLowStockItems, Color.FromArgb(251, 113, 133)); // Soft Rose

            AddViewAllOrdersLink();
            LoadDashboardData();
        }

        private void AddViewAllOrdersLink()
        {
            if (guna2DataGridView1 == null || guna2DataGridView1.Parent == null) return;

            Control cardParent = guna2DataGridView1.Parent;
            if (cardParent.Controls.ContainsKey("lblViewAllRecentOrders")) return;

            Label lblViewAll = new Label
            {
                Name = "lblViewAllRecentOrders",
                Text = "View all",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(245, 138, 40),
                BackColor = Color.Transparent,
                AutoSize = true,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            lblViewAll.Location = new Point(guna2DataGridView1.Right - lblViewAll.PreferredWidth - 4, 20);

            lblViewAll.MouseEnter += (s, e) => lblViewAll.Font = new Font(lblViewAll.Font, FontStyle.Bold | FontStyle.Underline);
            lblViewAll.MouseLeave += (s, e) => lblViewAll.Font = new Font(lblViewAll.Font, FontStyle.Bold);
            lblViewAll.Click += (s, e) => NavigateToTransactions();

            cardParent.Controls.Add(lblViewAll);
            lblViewAll.BringToFront();
        }

        private void NavigateToTransactions()
        {
            Form mainForm = this.FindForm();
            if (mainForm == null) return;

            string[] possibleNames = { "btnTransaction", "btnTransactions", "guna2Button6" };
            foreach (string name in possibleNames)
            {
                Control[] found = mainForm.Controls.Find(name, true);
                if (found.Length > 0)
                {
                    if (found[0] is Button b) { b.PerformClick(); return; }
                    if (found[0] is Guna2Button gb) { gb.PerformClick(); return; }
                }
            }

            foreach (Control c in GetAllControls(mainForm))
            {
                if ((c is Button || c is Guna2Button) && c.Text.Trim().StartsWith("Transaction", StringComparison.OrdinalIgnoreCase))
                {
                    if (c is Button b) { b.PerformClick(); return; }
                    if (c is Guna2Button gb) { gb.PerformClick(); return; }
                }
            }
        }

        private IEnumerable<Control> GetAllControls(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                yield return c;
                foreach (Control child in GetAllControls(c))
                    yield return child;
            }
        }

        public void LoadDashboardData()
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    string salesSql = @"
                        SELECT 
                            ISNULL(SUM(total_amount), 0) AS today_sales,
                            COUNT(1) AS today_orders
                        FROM orders
                        WHERE CAST(created_at AS DATE) = CAST(GETDATE() AS DATE)
                          AND status IN ('paid', 'completed', 'served', 'new', 'preparing', 'ready')";

                    decimal todaySales = 0m;
                    int todayOrders = 0;

                    using (SqlCommand cmd = new SqlCommand(salesSql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            todaySales = Convert.ToDecimal(r["today_sales"]);
                            todayOrders = Convert.ToInt32(r["today_orders"]);
                        }
                    }

                    AnimateNumber(lblTodaysSales, todaySales, isCurrency: true);
                    AnimateNumber(lblOrdersToday, todayOrders, isCurrency: false);

                    string tblSql = @"
                        SELECT 
                            COUNT(1) AS total_tbl,
                            SUM(CASE WHEN LOWER(status) = 'occupied' THEN 1 ELSE 0 END) AS occ_tbl
                        FROM dining_tables";
                    using (SqlCommand cmdTbl = new SqlCommand(tblSql, conn))
                    using (SqlDataReader r = cmdTbl.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            int totalTbl = r["total_tbl"] != DBNull.Value ? Convert.ToInt32(r["total_tbl"]) : 0;
                            int occTbl = r["occ_tbl"] != DBNull.Value ? Convert.ToInt32(r["occ_tbl"]) : 0;
                            lblTablesOccupied.Text = $"{occTbl}/{totalTbl}";
                        }
                    }

                    int lowIng = Convert.ToInt32(new SqlCommand("SELECT COUNT(1) FROM ingredients WHERE stock_qty <= reorder_level", conn).ExecuteScalar());
                    int lowMenu = 0;
                    string menuStockCol = Convert.ToString(new SqlCommand(@"
                        SELECT TOP 1 name FROM sys.columns 
                        WHERE object_id = OBJECT_ID('dbo.menu_items') 
                          AND name IN ('stock', 'stock_qty', 'quantity', 'available_stock')", conn).ExecuteScalar());

                    if (!string.IsNullOrEmpty(menuStockCol))
                    {
                        lowMenu = Convert.ToInt32(new SqlCommand($"SELECT COUNT(1) FROM menu_items WHERE ISNULL([{menuStockCol}], 0) <= 5", conn).ExecuteScalar());
                    }

                    AnimateNumber(lblLowStockItems, lowIng + lowMenu, isCurrency: false);

                    LoadSalesOverviewChart(conn);
                    LoadTopSellingDishes(conn);
                    LoadRecentOrders(conn);
                    LoadDashboardTables(conn);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading dashboard: " + ex.Message, "Dashboard Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadSalesOverviewChart(SqlConnection conn)
        {
            chartSalesOverview.Series.Clear();
            chartSalesOverview.Legends.Clear();

            Series series = new Series("Sales")
            {
                ChartType = SeriesChartType.Column,
                Color = Color.FromArgb(249, 115, 22),
                BorderWidth = 0
            };
            chartSalesOverview.Series.Add(series);
            chartSalesOverview.ChartAreas.First().AxisX.MajorGrid.Enabled = false;
            chartSalesOverview.ChartAreas.First().AxisY.MajorGrid.LineColor = Color.WhiteSmoke;

            var labels = new List<string>();
            var values = new List<decimal>();

            string query = @"
                SELECT CAST(created_at AS DATE) AS sale_date, SUM(total_amount) AS daily_total
                FROM orders
                WHERE created_at >= DATEADD(DAY, -7, CAST(GETDATE() AS DATE))
                  AND status IN ('paid', 'completed', 'served', 'new', 'preparing', 'ready')
                GROUP BY CAST(created_at AS DATE)
                ORDER BY sale_date ASC";

            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    DateTime dt = Convert.ToDateTime(r["sale_date"]);
                    labels.Add(dt.ToString("ddd"));
                    values.Add(Convert.ToDecimal(r["daily_total"]));
                }
            }

            Base44GridStyler.AnimateBarChart(chartSalesOverview, labels, values);
        }

        private void ApplyRoundedCorners(Control ctrl, int radius)
        {
            if (ctrl == null || ctrl.Width <= radius * 2 || ctrl.Height <= radius * 2) return;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(0, 0, radius, radius, 180, 90);
                path.AddArc(ctrl.Width - radius, 0, radius, radius, 270, 90);
                path.AddArc(ctrl.Width - radius, ctrl.Height - radius, radius, radius, 0, 90);
                path.AddArc(0, ctrl.Height - radius, radius, radius, 90, 90);
                path.CloseAllFigures();
                ctrl.Region?.Dispose();
                ctrl.Region = new Region(path);
            }
        }

        private Guna2Panel CreateTopDishCard(int rank, string dishName, int totalSold, decimal totalRev, string imageUrl, int cardWidth)
        {
            Color bgFill, borderCol, badgeBg, badgeFore, picBg;
            string badgeText;

            if (rank == 1)
            {
                bgFill = Color.FromArgb(255, 251, 235);
                borderCol = Color.FromArgb(250, 204, 21);
                badgeBg = Color.FromArgb(254, 240, 138);
                badgeFore = Color.FromArgb(146, 64, 14);
                picBg = Color.FromArgb(254, 243, 199);
                badgeText = "★ #1 GOLD · BEST SELLER";
            }
            else if (rank == 2)
            {
                bgFill = Color.FromArgb(248, 250, 252);
                borderCol = Color.FromArgb(203, 213, 225);
                badgeBg = Color.FromArgb(226, 232, 240);
                badgeFore = Color.FromArgb(51, 65, 85);
                picBg = Color.FromArgb(241, 245, 249);
                badgeText = "★ #2 SILVER · POPULAR";
            }
            else if (rank == 3)
            {
                bgFill = Color.FromArgb(255, 247, 237);
                borderCol = Color.FromArgb(251, 146, 60);
                badgeBg = Color.FromArgb(254, 215, 170);
                badgeFore = Color.FromArgb(154, 52, 18);
                picBg = Color.FromArgb(255, 237, 213);
                badgeText = "★ #3 BRONZE · MUST TRY";
            }
            else
            {
                bgFill = Color.White;
                borderCol = Color.FromArgb(232, 228, 224);
                badgeBg = Color.FromArgb(244, 244, 245);
                badgeFore = Color.FromArgb(82, 82, 91);
                picBg = Color.FromArgb(244, 244, 245);
                badgeText = $"#{rank}";
            }
            Guna2Panel card = new Guna2Panel
            {
                Size = new Size(cardWidth, 80),
                BorderRadius = 11,
                BorderThickness = 1,
                BorderColor = borderCol,
                FillColor = bgFill,
                Margin = new Padding(0, 0, 0, 6)
            };
            PictureBox pic = new PictureBox
            {
                Location = new Point(10, 12),
                Size = new Size(56, 56),
                SizeMode = PictureBoxSizeMode.StretchImage,
                BackColor = picBg
            };
            if (!string.IsNullOrWhiteSpace(imageUrl) && File.Exists(imageUrl))
            {
                pic.Image = Image.FromFile(imageUrl);
            }
            else
            {
                Bitmap fallback = new Bitmap(56, 56);
                using (Graphics g = Graphics.FromImage(fallback))
                {
                    g.Clear(picBg);
                    using (Font f = new Font("Segoe UI Emoji", 17F))
                    {
                        g.DrawString("🍽️", f, new SolidBrush(badgeFore), new PointF(11, 12));
                    }
                }
                pic.Image = fallback;
            }
            ApplyRoundedCorners(pic, 10);
            Label lblBadge = new Label
            {
                Text = badgeText,
                Font = new Font("Segoe UI", 6.8F, FontStyle.Bold),
                ForeColor = badgeFore,
                BackColor = badgeBg,
                Location = new Point(74, 7),
                AutoSize = true,
                Padding = new Padding(5, 1, 5, 1)
            };
            int revBoxWidth = 116;
            Label lblName = new Label
            {
                Text = dishName,
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 28, 26),
                BackColor = bgFill,
                Location = new Point(74, 28),
                Size = new Size(Math.Max(90, cardWidth - 74 - revBoxWidth - 14), 24),
                AutoEllipsis = true
            };
            Label lblSold = new Label
            {
                Text = $"{totalSold:N0} sold",
                Font = new Font("Segoe UI", 7.8F),
                ForeColor = Color.FromArgb(113, 113, 122),
                BackColor = bgFill,
                Location = new Point(74, 53),
                Size = new Size(120, 18)
            };
            Label lblRev = new Label
            {
                Text = $"₱{totalRev:N2}",
                Font = new Font("Segoe UI", 9.2F, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 101, 52),
                BackColor = bgFill,
                AutoSize = false,
                Size = new Size(revBoxWidth, 24),
                TextAlign = ContentAlignment.MiddleRight,
                Padding = new Padding(0, 0, 2, 0),
                Location = new Point(cardWidth - revBoxWidth - 10, 28)
            };
            card.Controls.Add(pic);
            card.Controls.Add(lblBadge);
            card.Controls.Add(lblName);
            card.Controls.Add(lblSold);
            card.Controls.Add(lblRev);
            return card;
        }
        private void LoadTopSellingDishes(SqlConnection conn)
        {
            flpTopDishes.SuspendLayout();
            flpTopDishes.Controls.Clear();
            flpTopDishes.AutoScroll = true;
            flpTopDishes.WrapContents = false;
            flpTopDishes.FlowDirection = FlowDirection.TopDown;
            int cardWidth = Math.Max(220, flpTopDishes.ClientSize.Width - 22);
            string query = @"
SELECT TOP 10
m.name AS dish_name,
ISNULL(MAX(m.image_url), '') AS image_url,
SUM(oi.quantity) AS total_sold,
SUM(oi.quantity * oi.unit_price) AS total_rev
FROM order_items oi
JOIN orders o ON oi.order_id = o.id
JOIN menu_items m ON oi.menu_item_id = m.id
WHERE o.status IN ('paid', 'completed', 'served', 'new', 'preparing', 'ready')
GROUP BY m.name
ORDER BY total_sold DESC";
            int rank = 1;
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string dishName = r["dish_name"].ToString();
                    string imgUrl = r["image_url"].ToString();
                    int totalSold = Convert.ToInt32(r["total_sold"]);
                    decimal totalRev = Convert.ToDecimal(r["total_rev"]);
                    Guna2Panel dishCard = CreateTopDishCard(rank, dishName, totalSold, totalRev, imgUrl, cardWidth);
                    flpTopDishes.Controls.Add(dishCard);
                    rank++;
                }
            }
            flpTopDishes.ResumeLayout();
        }
        private void LoadRecentOrders(SqlConnection conn)
        {
            Base44GridStyler.Apply(guna2DataGridView1);
            if (guna2DataGridView1.Columns.Count == 0)
            {
                guna2DataGridView1.Columns.Add("colOrder", "ORDER");
                guna2DataGridView1.Columns.Add("colTable", "TABLE");
                guna2DataGridView1.Columns.Add("colItems", "ITEMS");
                guna2DataGridView1.Columns.Add("colTotal", "TOTAL");
                guna2DataGridView1.Columns.Add("colStatus", "STATUS");
            }
            guna2DataGridView1.Rows.Clear();
            string query = @"
SELECT TOP 6
o.id,
CASE
WHEN t.number IS NULL THEN 'Takeout'
WHEN CAST(t.number AS VARCHAR(20)) LIKE 'Table%' THEN CAST(t.number AS VARCHAR(20))
ELSE 'Table ' + CAST(t.number AS VARCHAR(20))
END AS tbl_name,
(SELECT COUNT(1) FROM order_items oi WHERE oi.order_id = o.id) AS item_cnt,
o.total_amount,
UPPER(LEFT(o.status, 1)) + LOWER(SUBSTRING(o.status, 2, LEN(o.status))) AS status
FROM orders o
LEFT JOIN dining_tables t ON o.table_id = t.id
ORDER BY o.id DESC";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    guna2DataGridView1.Rows.Add(
                    "#" + r["id"],
                    r["tbl_name"].ToString(),
                    $"{r["item_cnt"]} items",
                    $"₱{Convert.ToDecimal(r["total_amount"]):N2}",
                    r["status"].ToString()
                    );
                }
            }
        }
        private void LoadDashboardTables(SqlConnection conn)
        {
            flpDashTableStatus.Controls.Clear();
            int count = 0;
            string query = @"
SELECT
REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') AS clean_num,
seats,
status
FROM dining_tables
ORDER BY TRY_CAST(REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') AS INT) ASC, number ASC";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    count++;
                    ucDashMiniTable tile = new ucDashMiniTable();
                    tile.SetMiniTable(r["clean_num"].ToString(), Convert.ToInt32(r["seats"]), r["status"].ToString());
                    tile.Margin = new Padding(4);
                    flpDashTableStatus.Controls.Add(tile);
                }
            }
            lblDashTotalTables.Text = $"{count} {(count == 1 ? "table" : "tables")}";
        }
        private void AnimateNumber(Label lbl, decimal targetValue, bool isCurrency)
        {
            if (targetValue == 0)
            {
                lbl.Text = isCurrency ? "₱0.00" : "0";
                return;
            }
            int steps = 25;
            int currentStep = 0;
            Timer animTimer = new Timer { Interval = 16 };
            animTimer.Tick += (s, e) =>
            {
                currentStep++;
                double progress = 1.0 - Math.Pow(1.0 - ((double)currentStep / steps), 3);
                decimal currentVal = targetValue * (decimal)progress;
                if (currentStep >= steps)
                {
                    currentVal = targetValue;
                    animTimer.Stop();
                    animTimer.Dispose();
                }
                lbl.Text = isCurrency ? $"₱{currentVal:N2}" : Math.Round(currentVal).ToString("N0");
            };
            animTimer.Start();
        }
    }
}