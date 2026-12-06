using System;
using System.Collections.Generic;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class StaffDashboard : UserControl
    {
        private string _staffName = "Staff";
        private string _staffRole = "Staff";
        private Timer _liveTimer;

        private Label lblEyebrow;
        private Label lblGreeting;
        private Label lblSub;
        private Label lblOpenTicketsVal;
        private Label lblReadyServeVal;
        private Label lblTablesOccVal;
        private Label lblServedTodayVal;
        private Label lblTotalTablesCount;
        private FlowLayoutPanel flpLiveTickets;
        private FlowLayoutPanel flpStaffTables;
        private FlowLayoutPanel pnlLegendRow;

        public StaffDashboard()
        {
            InitializeComponent();
            _staffName = string.IsNullOrWhiteSpace(AppSession.Instance.LoggedInUser) ? "Staff" : AppSession.Instance.LoggedInUser;
            _staffRole = string.IsNullOrWhiteSpace(AppSession.Instance.LoggedInRole) ? "Staff" : AppSession.Instance.LoggedInRole;

            BuildStaffStationUI();

            if (!this.DesignMode)
            {
                this.Load += (s, e) =>
                {
                    LoadStaffStationData();
                    _liveTimer = new Timer { Interval = 10000 };
                    _liveTimer.Tick += (s2, e2) =>
                    {
                        if (this.Visible && !this.IsDisposed) LoadStaffStationData();
                    };
                    _liveTimer.Start();
                };
                this.VisibleChanged += (s, e) =>
                {
                    if (this.Visible) LoadStaffStationData();
                };
            }
        }

        public StaffDashboard(string staffName) : this()
        {
            if (!string.IsNullOrWhiteSpace(staffName))
            {
                _staffName = staffName.Trim();
                if (lblGreeting != null)
                    lblGreeting.Text = $"Kumusta, {_staffName}!";
            }
        }

        private void BuildStaffStationUI()
        {
            this.Controls.Clear();
            this.BackColor = Color.FromArgb(248, 246, 243);
            this.Size = new Size(1060, 740);

            int contentW = this.Width - 48;
            Color heroDark = Color.FromArgb(30, 21, 14);

            string r = _staffRole.Trim().ToLower();
            bool isChef = (r == "chef");
            bool isCashier = (r == "cashier");
            bool isWaiter = (r == "waiter");

            string stationEyebrow = isChef ? "CHEF STATION"
                                  : isCashier ? "CASHIER STATION"
                                  : isWaiter ? "WAITER STATION"
                                  : "STAFF STATION";

            string stationSub = isChef
                ? "Here's your kitchen shift at a glance. Track incoming orders, manage cooking tickets and mark dishes ready."
                : isCashier
                ? "Here's your counter shift at a glance. Take customer orders, process payments and monitor table occupancy."
                : isWaiter
                ? "Here's your floor shift at a glance. Monitor table status, seat guests and serve ready dishes from the kitchen."
                : "Here's your shift at a glance. Take orders at the counter, watch the kitchen tickets and keep tables moving.";

            // 1. DARK ESPRESSO HERO BANNER
            Guna2Panel pnlHero = new Guna2Panel
            {
                Location = new Point(24, 16),
                Size = new Size(contentW, 184),
                BorderRadius = 18,
                FillColor = heroDark,
                BackColor = Color.FromArgb(248, 246, 243)
            };
            this.Controls.Add(pnlHero);

            lblEyebrow = new Label
            {
                Text = stationEyebrow,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.FromArgb(245, 138, 40),
                BackColor = heroDark,
                Location = new Point(26, 20),
                AutoSize = true
            };

            lblGreeting = new Label
            {
                Text = $"Kumusta, {_staffName}!",
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = heroDark,
                Location = new Point(24, 42),
                AutoSize = true
            };

            lblSub = new Label
            {
                Text = stationSub,
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(205, 198, 192),
                BackColor = heroDark,
                Location = new Point(26, 82),
                AutoSize = true
            };

            pnlHero.Controls.Add(lblEyebrow);
            pnlHero.Controls.Add(lblGreeting);
            pnlHero.Controls.Add(lblSub);

            // Role-based Quick Action Buttons
            var actionSpecs = new List<(string Label, string NavBtn)>();
            if (isChef)
            {
                actionSpecs.Add(("🍳  Kitchen tickets", "btnKitchen"));
            }
            else if (isCashier)
            {
                actionSpecs.Add(("🛒  Take an order", "btnPOS"));
                actionSpecs.Add(("▦  Table status", "btnTables"));
            }
            else if (isWaiter)
            {
                actionSpecs.Add(("▦  Table status", "btnTables"));
                actionSpecs.Add(("🍳  Kitchen tickets", "btnKitchen"));
            }
            else
            {
                actionSpecs.Add(("🛒  Take an order", "btnPOS"));
                actionSpecs.Add(("🍳  Kitchen tickets", "btnKitchen"));
                actionSpecs.Add(("▦  Table status", "btnTables"));
            }

            int btnGap = 14;
            int count = actionSpecs.Count;
            int btnW = (contentW - 52 - (btnGap * (count - 1))) / count;
            int btnY = 120;

            for (int i = 0; i < count; i++)
            {
                string navTarget = actionSpecs[i].NavBtn;
                Guna2Button btn = CreateHeroActionBtn(actionSpecs[i].Label, 26 + (btnW + btnGap) * i, btnY, btnW, heroDark);
                btn.Click += (s, e) => NavigateSidebar(navTarget);
                pnlHero.Controls.Add(btn);
            }

            // 2. FOUR KPI CARDS ROW
            int kpiY = pnlHero.Bottom + 18;
            int kpiGap = 14;
            int kpiW = (contentW - (kpiGap * 3)) / 4;
            int kpiH = 120;

            Guna2Panel pnlOpen = CreateKpiCard("Open tickets", "0", "New and preparing", 24, kpiY, kpiW, kpiH, Color.FromArgb(251, 146, 60), out lblOpenTicketsVal);
            Guna2Panel pnlReady = CreateKpiCard("Ready to serve", "0", "Plated and waiting", 24 + (kpiW + kpiGap), kpiY, kpiW, kpiH, Color.FromArgb(52, 211, 153), out lblReadyServeVal);
            Guna2Panel pnlOcc = CreateKpiCard("Tables occupied", "0/0", "Live floor status", 24 + (kpiW + kpiGap) * 2, kpiY, kpiW, kpiH, Color.FromArgb(96, 165, 250), out lblTablesOccVal);
            Guna2Panel pnlServed = CreateKpiCard("Served today", "0", "Completed tickets", 24 + (kpiW + kpiGap) * 3, kpiY, kpiW, kpiH, Color.FromArgb(251, 113, 133), out lblServedTodayVal);

            this.Controls.AddRange(new Control[] { pnlOpen, pnlReady, pnlOcc, pnlServed });

            // 3. BOTTOM SECTION: LIVE TICKETS (LEFT) & TABLE STATUS (RIGHT)
            int bottomY = kpiY + kpiH + 18;
            int bottomH = 380;
            int rightW = 310;
            int leftW = contentW - rightW - 16;

            Guna2Panel pnlTicketsCard = new Guna2Panel
            {
                Location = new Point(24, bottomY),
                Size = new Size(leftW, bottomH),
                BorderRadius = 16,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(232, 228, 224),
                FillColor = Color.White,
                BackColor = Color.FromArgb(248, 246, 243)
            };

            Label lblLiveTitle = new Label
            {
                Text = "Live tickets",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 28, 26),
                BackColor = Color.White,
                Location = new Point(20, 16),
                AutoSize = true
            };

            Label lblOpenKitchen = new Label
            {
                Text = "Open kitchen",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(245, 138, 40),
                BackColor = Color.White,
                Location = new Point(leftW - 105, 18),
                AutoSize = true,
                Cursor = Cursors.Hand,
                Visible = !isCashier
            };
            lblOpenKitchen.MouseEnter += (s, e) => lblOpenKitchen.Font = new Font(lblOpenKitchen.Font, FontStyle.Bold | FontStyle.Underline);
            lblOpenKitchen.MouseLeave += (s, e) => lblOpenKitchen.Font = new Font(lblOpenKitchen.Font, FontStyle.Bold);
            lblOpenKitchen.Click += (s, e) => NavigateSidebar("btnKitchen");

            flpLiveTickets = new FlowLayoutPanel
            {
                Location = new Point(16, 48),
                Size = new Size(leftW - 32, bottomH - 60),
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.White
            };

            pnlTicketsCard.Controls.Add(lblLiveTitle);
            pnlTicketsCard.Controls.Add(lblOpenKitchen);
            pnlTicketsCard.Controls.Add(flpLiveTickets);

            Guna2Panel pnlTableCard = new Guna2Panel
            {
                Location = new Point(24 + leftW + 16, bottomY),
                Size = new Size(rightW, bottomH),
                BorderRadius = 16,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(232, 228, 224),
                FillColor = Color.White,
                BackColor = Color.FromArgb(248, 246, 243)
            };
            Label lblTableTitle = new Label
            {
                Text = "Table status",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 28, 26),
                BackColor = Color.White,
                Location = new Point(20, 16),
                AutoSize = true
            };
            lblTotalTablesCount = new Label
            {
                Text = "0 tables",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.Gray,
                BackColor = Color.White,
                Location = new Point(rightW - 72, 19),
                AutoSize = true
            };
            flpStaffTables = new FlowLayoutPanel
            {
                Location = new Point(16, 48),
                Size = new Size(rightW - 32, 175),
                AutoScroll = true,
                BackColor = Color.White
            };
            pnlLegendRow = new FlowLayoutPanel
            {
                Location = new Point(18, 232),
                Size = new Size(rightW - 36, 28),
                BackColor = Color.White,
                WrapContents = false
            };
            AddLegendDot(pnlLegendRow, Color.FromArgb(34, 197, 94), "Available");
            AddLegendDot(pnlLegendRow, Color.FromArgb(245, 158, 11), "Occupied");
            AddLegendDot(pnlLegendRow, Color.FromArgb(59, 130, 246), "Reserved");
            pnlTableCard.Controls.Add(lblTableTitle);
            pnlTableCard.Controls.Add(lblTotalTablesCount);
            pnlTableCard.Controls.Add(flpStaffTables);
            pnlTableCard.Controls.Add(pnlLegendRow);
            this.Controls.Add(pnlTicketsCard);
            this.Controls.Add(pnlTableCard);
        }
        private void AddLegendDot(FlowLayoutPanel parent, Color dotColor, string text)
        {
            Label dot = new Label
            {
                Text = "●",
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = dotColor,
                BackColor = Color.White,
                AutoSize = true,
                Margin = new Padding(0, 2, 2, 0)
            };
            Label lbl = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.DimGray,
                BackColor = Color.White,
                AutoSize = true,
                Margin = new Padding(0, 3, 10, 0)
            };
            parent.Controls.Add(dot);
            parent.Controls.Add(lbl);
        }
        private Guna2Button CreateHeroActionBtn(string labelText, int x, int y, int w, Color parentDark)
        {
            Guna2Button btn = new Guna2Button
            {
                Text = $"{labelText}          →",
                Location = new Point(x, y),
                Size = new Size(w, 42),
                BorderRadius = 12,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(65, 52, 42),
                FillColor = Color.FromArgb(46, 35, 26),
                BackColor = parentDark,
                UseTransparentBackground = false,
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Left,
                TextOffset = new Point(12, 0),
                Cursor = Cursors.Hand
            };
            btn.HoverState.FillColor = Color.FromArgb(245, 138, 40);
            btn.HoverState.BorderColor = Color.FromArgb(245, 138, 40);
            btn.HoverState.ForeColor = Color.White;
            return btn;
        }
        private Guna2Panel CreateKpiCard(string title, string initialVal, string sub, int x, int y, int w, int h, Color tintColor, out Label valLabel)
        {
            Guna2Panel card = new Guna2Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h)
            };
            Label lblTitle = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 95, 90),
                Location = new Point(18, 16),
                AutoSize = true,
                BackColor = Color.White
            };
            valLabel = new Label
            {
                Text = initialVal,
                Font = new Font("Segoe UI", 19F, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 23, 21),
                Location = new Point(16, 42),
                AutoSize = true,
                BackColor = Color.White
            };
            Label lblSub = new Label
            {
                Text = sub,
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.Gray,
                Location = new Point(18, 88),
                AutoSize = true,
                BackColor = Color.White
            };
            card.Controls.Add(lblTitle);
            card.Controls.Add(valLabel);
            card.Controls.Add(lblSub);
            CardHoverHelper.AttachKpiCard(card, tintColor);
            return card;
        }
        private void NavigateSidebar(string buttonName)
        {
            Form mainForm = this.FindForm();
            if (mainForm == null) return;
            Control[] found = mainForm.Controls.Find(buttonName, true);
            if (found.Length > 0 && found[0] is Button btn && btn.Visible)
            {
                btn.PerformClick();
            }
        }
        private void MarkOrderAsServed(int orderId)
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("UPDATE orders SET status = 'served' WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", orderId);
                        cmd.ExecuteNonQuery();
                    }
                }
                LoadStaffStationData();
                ToastNotification.Show(this, $"Order #{orderId} marked as served!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error marking order served: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        public void LoadStaffStationData()
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string syncSql = @"
UPDATE t
SET t.status = 'reserved', t.guest_name = r.guest_name
FROM dbo.dining_tables t
JOIN dbo.reservations r ON r.table_id = t.id
WHERE LOWER(t.status) = 'available'
AND CAST(r.reservation_date AS DATE) = CAST(GETDATE() AS DATE)
AND LOWER(r.status) = 'confirmed'
AND DATEDIFF(MINUTE, GETDATE(), r.reserved_for) <= 45
AND DATEDIFF(MINUTE, GETDATE(), r.reserved_for) >= -30;";
                    new SqlCommand(syncSql, conn).ExecuteNonQuery();
                    string kpiSql = @"
SELECT
SUM(CASE WHEN LOWER(status) IN ('new', 'preparing') THEN 1 ELSE 0 END) AS open_cnt,
SUM(CASE WHEN LOWER(status) = 'ready' THEN 1 ELSE 0 END) AS ready_cnt,
SUM(CASE WHEN LOWER(status) IN ('served', 'completed') AND CAST(created_at AS DATE) = CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS served_cnt
FROM orders";
                    using (SqlCommand cmd = new SqlCommand(kpiSql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            lblOpenTicketsVal.Text = (r["open_cnt"] != DBNull.Value ? Convert.ToInt32(r["open_cnt"]) : 0).ToString();
                            lblReadyServeVal.Text = (r["ready_cnt"] != DBNull.Value ? Convert.ToInt32(r["ready_cnt"]) : 0).ToString();
                            lblServedTodayVal.Text = (r["served_cnt"] != DBNull.Value ? Convert.ToInt32(r["served_cnt"]) : 0).ToString();
                        }
                    }
                    string tblKpiSql = @"
SELECT
COUNT(1) AS total_tbl,
SUM(CASE WHEN LOWER(status) = 'occupied' THEN 1 ELSE 0 END) AS occ_tbl
FROM dining_tables";
                    using (SqlCommand cmdT = new SqlCommand(tblKpiSql, conn))
                    using (SqlDataReader r = cmdT.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            int tot = r["total_tbl"] != DBNull.Value ? Convert.ToInt32(r["total_tbl"]) : 0;
                            int occ = r["occ_tbl"] != DBNull.Value ? Convert.ToInt32(r["occ_tbl"]) : 0;
                            lblTablesOccVal.Text = $"{occ}/{tot}";
                        }
                    }
                    flpLiveTickets.Controls.Clear();
                    string ticketSql = @"
SELECT TOP 15
o.id,
LOWER(o.status) AS order_status,
CASE
WHEN t.number IS NULL THEN 'Takeout'
WHEN CAST(t.number AS VARCHAR(20)) LIKE 'Table%' THEN CAST(t.number AS VARCHAR(20))
ELSE 'Table ' + CAST(t.number AS VARCHAR(20))
END AS tbl_name,
ISNULL((
SELECT STRING_AGG(CAST(oi.quantity AS VARCHAR) + '× ' + oi.name, ', ')
FROM order_items oi
WHERE oi.order_id = o.id
), 'No items') AS items_summary,
DATEDIFF(MINUTE, o.created_at, GETDATE()) AS mins_ago,
CASE WHEN EXISTS (SELECT 1 FROM payments p WHERE p.order_id = o.id) THEN 1 ELSE 0 END AS is_paid
FROM orders o
LEFT JOIN dining_tables t ON o.table_id = t.id
WHERE LOWER(o.status) IN ('new', 'preparing', 'ready')
ORDER BY CASE WHEN LOWER(o.status) = 'ready' THEN 0 ELSE 1 END, o.id DESC";
                    int ticketCount = 0;
                    using (SqlCommand cmdTk = new SqlCommand(ticketSql, conn))
                    using (SqlDataReader r = cmdTk.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            ticketCount++;
                            int oid = Convert.ToInt32(r["id"]);
                            string ordStatus = r["order_status"].ToString();
                            string tbl = r["tbl_name"].ToString();
                            string summary = r["items_summary"].ToString();
                            int mins = r["mins_ago"] != DBNull.Value ? Math.Max(0, Convert.ToInt32(r["mins_ago"])) : 0;
                            bool isPaid = Convert.ToInt32(r["is_paid"]) == 1;
                            bool isReady = (ordStatus == "ready");
                            Panel row = new Panel
                            {
                                Size = new Size(flpLiveTickets.ClientSize.Width - 10, 56),
                                BackColor = isReady ? Color.FromArgb(240, 253, 244) : Color.White,
                                Margin = new Padding(0, 0, 0, 2)
                            };
                            Label lblHead = new Label
                            {
                                Text = $"#{oid} · {tbl}",
                                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                                ForeColor = Color.FromArgb(30, 28, 26),
                                BackColor = row.BackColor,
                                Location = new Point(6, 6),
                                AutoSize = true
                            };
                            Label lblItems = new Label
                            {
                                Text = summary,
                                Font = new Font("Segoe UI", 8.5F),
                                ForeColor = Color.DimGray,
                                BackColor = row.BackColor,
                                Location = new Point(6, 28),
                                Size = new Size(row.Width - (isReady ? 225 : 156), 20),
                                AutoEllipsis = true
                            };
                            Label lblTime = new Label
                            {
                                Text = $"{mins} min",
                                Font = new Font("Segoe UI", 8.5F),
                                ForeColor = Color.Gray,
                                BackColor = row.BackColor,
                                Location = new Point(row.Width - (isReady ? 215 : 140), 16),
                                Size = new Size(58, 20),
                                TextAlign = ContentAlignment.MiddleRight
                            };
                            if (isReady)
                            {
                                Guna2Button btnServeNow = new Guna2Button
                                {
                                    Text = "Serve ✓",
                                    Location = new Point(row.Width - 150, 14),
                                    Size = new Size(76, 26),
                                    BorderRadius = 8,
                                    FillColor = Color.FromArgb(22, 163, 74),
                                    ForeColor = Color.White,
                                    Font = new Font("Segoe UI", 7.8F, FontStyle.Bold),
                                    Cursor = Cursors.Hand
                                };
                                btnServeNow.Click += (s, e) => MarkOrderAsServed(oid);
                                row.Controls.Add(btnServeNow);
                            }
                            Guna2Button badgePaid = new Guna2Button
                            {
                                Text = isPaid ? "Paid" : "Unpaid",
                                Location = new Point(row.Width - 68, 14),
                                Size = new Size(62, 26),
                                BorderRadius = 8,
                                FillColor = isPaid ? Color.FromArgb(220, 252, 231) : Color.FromArgb(254, 243, 199),
                                ForeColor = isPaid ? Color.FromArgb(22, 101, 52) : Color.FromArgb(146, 64, 14),
                                Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                                TextOffset = new Point(0, 0),
                                Enabled = false
                            };
                            badgePaid.DisabledState.FillColor = badgePaid.FillColor;
                            badgePaid.DisabledState.ForeColor = badgePaid.ForeColor;
                            Panel divider = new Panel
                            {
                                BackColor = Color.FromArgb(242, 240, 238),
                                Size = new Size(row.Width - 8, 1),
                                Location = new Point(4, 54)
                            };
                            row.Controls.AddRange(new Control[] { lblHead, lblItems, lblTime, badgePaid, divider });
                            flpLiveTickets.Controls.Add(row);
                        }
                    }
                    if (ticketCount == 0)
                    {
                        Label lblEmpty = new Label
                        {
                            Text = "No active kitchen tickets right now.",
                            Font = new Font("Segoe UI", 9.5F),
                            ForeColor = Color.Gray,
                            Padding = new Padding(8, 20, 0, 0),
                            AutoSize = true
                        };
                        flpLiveTickets.Controls.Add(lblEmpty);
                    }
                    flpStaffTables.Controls.Clear();
                    int tblCount = 0;
                    string tblSql = @"
SELECT
REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') AS clean_num,
seats,
status
FROM dining_tables
ORDER BY TRY_CAST(REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') AS INT) ASC, number ASC";
                    using (SqlCommand cmdTs = new SqlCommand(tblSql, conn))
                    using (SqlDataReader r = cmdTs.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            tblCount++;
                            ucDashMiniTable tile = new ucDashMiniTable();
                            tile.SetMiniTable(r["clean_num"].ToString(), Convert.ToInt32(r["seats"]), r["status"].ToString());
                            tile.Margin = new Padding(4);
                            flpStaffTables.Controls.Add(tile);
                        }
                    }
                    lblTotalTablesCount.Text = $"{tblCount} {(tblCount == 1 ? "table" : "tables")}";
                    int rowsNeeded = Math.Max(1, (int)Math.Ceiling(tblCount / 3.0));
                    int tilesH = Math.Min(240, rowsNeeded * 64 + 10);
                    flpStaffTables.Height = tilesH;
                    pnlLegendRow.Top = flpStaffTables.Bottom + 6;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading Staff Station: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}