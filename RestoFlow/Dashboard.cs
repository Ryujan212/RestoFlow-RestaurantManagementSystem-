using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class Dashboard : UserControl
    {
        private bool _isInitialLoaded = false;
        private bool _isLoading = false;
        private bool _recentGridStyled = false;

        // Cached fonts & 56x56 thumbnails so returning to Dashboard has zero GDI/Disk lag
        private readonly Font _badgeFont = new Font("Segoe UI", 6.8F, FontStyle.Bold);
        private readonly Font _dishNameFont = new Font("Segoe UI", 9.2F, FontStyle.Bold);
        private readonly Font _dishSoldFont = new Font("Segoe UI", 7.8F, FontStyle.Regular);
        private readonly Font _dishRevFont = new Font("Segoe UI", 9.2F, FontStyle.Bold);
        private readonly Dictionary<string, Image> _thumbCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        public Dashboard()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            ThemeHelper.EnableDoubleBuffer(this);
            ThemeHelper.EnableDoubleBuffer(flpTopDishes);
            ThemeHelper.EnableDoubleBuffer(dgvRecentorders);

            this.Load += Dashboard_Load;
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible && _isInitialLoaded)
                {
                    LoadDashboardData();
                }
            };
        }

        private void Dashboard_Load(object sender, EventArgs e)
        {
            ApplyStreamlinedStoreOwnerLayout();

            CardHoverHelper.AttachKpiCard(pnlTodaySales, Color.FromArgb(251, 146, 60)); // Soft Orange
            CardHoverHelper.AttachKpiCard(pnlOrder, Color.FromArgb(52, 211, 153));      // Soft Mint Green

            AddViewAllOrdersLink();
            InitRecentOrdersGrid();
            _isInitialLoaded = true;
            LoadDashboardData();
        }

        private void ApplyStreamlinedStoreOwnerLayout()
        {
            if (pnlTablesOccupied != null) pnlTablesOccupied.Visible = false;
            if (pnlLowStockItems != null) pnlLowStockItems.Visible = false;

            if (pnlTodaySales != null && pnlOrder != null)
            {
                int totalW = (pnlLowStockItems != null ? pnlLowStockItems.Right : (this.ClientSize.Width - 24)) - pnlTodaySales.Left;
                int gap = 16;
                int halfW = Math.Max(260, (totalW - gap) / 2);

                pnlTodaySales.Width = halfW;
                pnlOrder.Left = pnlTodaySales.Right + gap;
                pnlOrder.Width = halfW;
            }

            if (flpDashTableStatus?.Parent != null && flpDashTableStatus.Parent != this)
            {
                Control tableCard = flpDashTableStatus.Parent;
                int rightBound = tableCard.Right;
                tableCard.Visible = false;

                if (dgvRecentorders?.Parent != null && dgvRecentorders.Parent != this)
                {
                    Control recentCard = dgvRecentorders.Parent;
                    recentCard.Width = Math.Max(recentCard.Width, rightBound - recentCard.Left);
                    dgvRecentorders.Width = recentCard.ClientSize.Width - (dgvRecentorders.Left * 2);
                }
            }
        }

        private void AddViewAllOrdersLink()
        {
            if (dgvRecentorders == null || dgvRecentorders.Parent == null) return;

            Control cardParent = dgvRecentorders.Parent;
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

            lblViewAll.Location = new Point(dgvRecentorders.Right - lblViewAll.PreferredWidth - 4, 20);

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

            string[] possibleNames = { "btnTH", "btnTransaction", "btnTransactions", "guna2Button6" };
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

        public async void LoadDashboardData()
        {
            if (_isLoading || this.IsDisposed) return;
            _isLoading = true;

            try
            {
                var data = await Task.Run(() =>
                {
                    decimal todaySales = 0m;
                    int todayOrders = 0;
                    var chartLabels = new List<string>();
                    var chartValues = new List<decimal>();
                    var topDishes = new List<(string name, string imgUrl, int sold, decimal rev)>();
                    var recentOrders = new List<(string id, string orderType, string processedBy, string items, string total, string status)>();

                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();

                        // 1. Today's Sales & Orders
                        string salesSql = @"
                            SELECT 
                                ISNULL(SUM(total_amount), 0) AS today_sales,
                                COUNT(1) AS today_orders
                            FROM orders
                            WHERE CAST(created_at AS DATE) = CAST(GETDATE() AS DATE)
                              AND LOWER(status) NOT IN ('refunded', 'cancelled')";

                        using (SqlCommand cmd = new SqlCommand(salesSql, conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                todaySales = Convert.ToDecimal(r["today_sales"]);
                                todayOrders = Convert.ToInt32(r["today_orders"]);
                            }
                        }

                        // 2. Sales Overview Chart (Last 7 days)
                        string chartQuery = @"
                            SELECT CAST(created_at AS DATE) AS sale_date, SUM(total_amount) AS daily_total
                            FROM orders
                            WHERE created_at >= DATEADD(DAY, -7, CAST(GETDATE() AS DATE))
                              AND LOWER(status) NOT IN ('refunded', 'cancelled')
                            GROUP BY CAST(created_at AS DATE)
                            ORDER BY sale_date ASC";

                        using (SqlCommand cmd = new SqlCommand(chartQuery, conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                DateTime dt = Convert.ToDateTime(r["sale_date"]);
                                chartLabels.Add(dt.ToString("ddd"));
                                chartValues.Add(Convert.ToDecimal(r["daily_total"]));
                            }
                        }

                        // 3. Top Selling Dishes
                        string dishQuery = @"
                            SELECT TOP 10
                                m.name AS dish_name,
                                ISNULL(MAX(m.image_url), '') AS image_url,
                                SUM(oi.quantity) AS total_sold,
                                SUM(oi.quantity * oi.unit_price) AS total_rev
                            FROM order_items oi
                            JOIN orders o ON oi.order_id = o.id
                            JOIN menu_items m ON oi.menu_item_id = m.id
                            WHERE LOWER(o.status) NOT IN ('refunded', 'cancelled')
                            GROUP BY m.name
                            ORDER BY total_sold DESC";

                        using (SqlCommand cmd = new SqlCommand(dishQuery, conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                topDishes.Add((
                                    r["dish_name"].ToString(),
                                    r["image_url"].ToString(),
                                    Convert.ToInt32(r["total_sold"]),
                                    Convert.ToDecimal(r["total_rev"])
                                ));
                            }
                        }

                        // 4. Recent Orders (TOP 25 so Recent Orders table is scrollable)
                        bool hasProcCol = Convert.ToInt32(new SqlCommand(
                            "SELECT COUNT(1) FROM sys.columns WHERE object_id = OBJECT_ID('dbo.orders') AND name = 'processed_by'", conn).ExecuteScalar()) > 0;
                        string procExpr = hasProcCol
                            ? "ISNULL(NULLIF(o.processed_by, ''), 'Store Owner')"
                            : "'Store Owner'";

                        string recentQuery = $@"
                            SELECT TOP 25
                                o.id,
                                ISNULL(NULLIF(o.order_type, ''), 'Counter') AS order_type,
                                {procExpr} AS processed_by,
                                (SELECT COUNT(1) FROM order_items oi WHERE oi.order_id = o.id) AS item_cnt,
                                o.total_amount,
                                CASE WHEN LOWER(o.status) IN ('refunded', 'cancelled') THEN 'Refunded' ELSE 'Paid' END AS status
                            FROM orders o
                            ORDER BY o.id DESC";

                        using (SqlCommand cmd = new SqlCommand(recentQuery, conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                recentOrders.Add((
                                    "#" + r["id"],
                                    r["order_type"].ToString(),
                                    r["processed_by"].ToString(),
                                    $"{r["item_cnt"]} items",
                                    $"₱{Convert.ToDecimal(r["total_amount"]):N2}",
                                    r["status"].ToString()
                                ));
                            }
                        }
                    }

                    return (todaySales, todayOrders, chartLabels, chartValues, topDishes, recentOrders);
                });

                if (this.IsDisposed) return;

                AnimateNumber(lblTodaysSales, data.todaySales, isCurrency: true);
                AnimateNumber(lblOrdersToday, data.todayOrders, isCurrency: false);

                RenderSalesOverviewChart(data.chartLabels, data.chartValues);
                RenderTopSellingDishes(data.topDishes);
                RenderRecentOrders(data.recentOrders);
            }
            catch (Exception ex)
            {
                if (!this.IsDisposed)
                {
                    MessageBox.Show("Error loading dashboard: " + ex.Message, "Dashboard Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void RenderSalesOverviewChart(List<string> labels, List<decimal> values)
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

        private Image GetCachedDishThumb(string imageUrl, Color picBg, Color badgeFore)
        {
            string cacheKey = !string.IsNullOrWhiteSpace(imageUrl) ? imageUrl : $"fallback_{picBg.ToArgb()}";
            if (_thumbCache.TryGetValue(cacheKey, out Image cached))
            {
                return cached;
            }

            Image result = null;
            if (!string.IsNullOrWhiteSpace(imageUrl) && File.Exists(imageUrl))
            {
                try
                {
                    using (var fs = new FileStream(imageUrl, FileMode.Open, FileAccess.Read))
                    using (var img = Image.FromStream(fs))
                    {
                        result = new Bitmap(img, new Size(56, 56));
                    }
                }
                catch { }
            }

            if (result == null)
            {
                Bitmap fallback = new Bitmap(56, 56);
                using (Graphics g = Graphics.FromImage(fallback))
                {
                    g.Clear(picBg);
                    using (Font f = new Font("Segoe UI Emoji", 17F))
                    using (SolidBrush br = new SolidBrush(badgeFore))
                    {
                        g.DrawString("🍽️", f, br, new PointF(11, 12));
                    }
                }
                result = fallback;
            }

            _thumbCache[cacheKey] = result;
            return result;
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
                BackColor = picBg,
                Image = GetCachedDishThumb(imageUrl, picBg, badgeFore)
            };
            ApplyRoundedCorners(pic, 10);

            Label lblBadge = new Label
            {
                Text = badgeText,
                Font = _badgeFont,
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
                Font = _dishNameFont,
                ForeColor = Color.FromArgb(30, 28, 26),
                BackColor = bgFill,
                Location = new Point(74, 28),
                Size = new Size(Math.Max(90, cardWidth - 74 - revBoxWidth - 14), 24),
                AutoEllipsis = true
            };

            Label lblSold = new Label
            {
                Text = $"{totalSold:N0} sold",
                Font = _dishSoldFont,
                ForeColor = Color.FromArgb(113, 113, 122),
                BackColor = bgFill,
                Location = new Point(74, 53),
                Size = new Size(120, 18)
            };

            Label lblRev = new Label
            {
                Text = $"₱{totalRev:N2}",
                Font = _dishRevFont,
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

        private void RenderTopSellingDishes(List<(string name, string imgUrl, int sold, decimal rev)> topDishes)
        {
            flpTopDishes.SuspendLayout();
            while (flpTopDishes.Controls.Count > 0)
            {
                Control oldCard = flpTopDishes.Controls[0];
                flpTopDishes.Controls.RemoveAt(0);
                oldCard.Dispose();
            }

            flpTopDishes.AutoScroll = true;
            flpTopDishes.WrapContents = false;
            flpTopDishes.FlowDirection = FlowDirection.TopDown;

            int cardWidth = Math.Max(220, flpTopDishes.ClientSize.Width - 22);
            var cards = new Control[topDishes.Count];
            for (int i = 0; i < topDishes.Count; i++)
            {
                var d = topDishes[i];
                cards[i] = CreateTopDishCard(i + 1, d.name, d.sold, d.rev, d.imgUrl, cardWidth);
            }
            flpTopDishes.Controls.AddRange(cards);
            flpTopDishes.ResumeLayout(true);
        }

        private void InitRecentOrdersGrid()
        {
            if (_recentGridStyled || dgvRecentorders == null) return;
            _recentGridStyled = true;

            Base44GridStyler.Apply(dgvRecentorders);

            // Enable vertical scrolling & mouse wheel scrolling on Recent Orders
            dgvRecentorders.AllowUserToAddRows = false;
            dgvRecentorders.AllowUserToDeleteRows = false;
            dgvRecentorders.ReadOnly = true;
            dgvRecentorders.RowHeadersVisible = false;
            dgvRecentorders.ScrollBars = ScrollBars.Vertical;
            dgvRecentorders.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            dgvRecentorders.RowTemplate.Height = 36;
            dgvRecentorders.MouseWheel += (s, ev) =>
            {
                if (dgvRecentorders.RowCount <= 0) return;
                int current = dgvRecentorders.FirstDisplayedScrollingRowIndex;
                if (current < 0) current = 0;
                int next = ev.Delta < 0
                    ? Math.Min(dgvRecentorders.RowCount - 1, current + 2)
                    : Math.Max(0, current - 2);
                dgvRecentorders.FirstDisplayedScrollingRowIndex = next;
            };

            dgvRecentorders.Columns.Clear();
            dgvRecentorders.Columns.Add("colOrder", "ORDER");
            dgvRecentorders.Columns.Add("colType", "TYPE");
            dgvRecentorders.Columns.Add("colProcessedBy", "PROCESSED BY");
            dgvRecentorders.Columns.Add("colItems", "ITEMS");
            dgvRecentorders.Columns.Add("colTotal", "TOTAL");
            dgvRecentorders.Columns.Add("colStatus", "STATUS");
        }

        private void RenderRecentOrders(List<(string id, string orderType, string processedBy, string items, string total, string status)> recentOrders)
        {
            InitRecentOrdersGrid();
            dgvRecentorders.SuspendLayout();
            dgvRecentorders.Rows.Clear();
            foreach (var o in recentOrders)
            {
                int idx = dgvRecentorders.Rows.Add(o.id, o.orderType, o.processedBy, o.items, o.total, o.status);
                dgvRecentorders.Rows[idx].Height = 36;
            }
            dgvRecentorders.ResumeLayout();
        }

        private void AnimateNumber(Label lbl, decimal targetValue, bool isCurrency)
        {
            if (targetValue == 0)
            {
                lbl.Text = isCurrency ? "₱0.00" : "0";
                return;
            }
            int steps = 20;
            int currentStep = 0;
            Timer animTimer = new Timer { Interval = 18 };
            animTimer.Tick += (s, e) =>
            {
                if (this.IsDisposed || lbl.IsDisposed)
                {
                    animTimer.Stop();
                    animTimer.Dispose();
                    return;
                }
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
