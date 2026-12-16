using Guna.UI2.WinForms;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class Kitchen : UserControl
    {
        private Timer _refreshTimer;
        private DataTable _dtChefs = new DataTable();

        private Guna2Button _btnUnservedBadge;
        private Guna2Button _btnViewServed;

        public Kitchen()
        {
            InitializeComponent();
            ThemeHelper.ApplyGlobalGlassTheme(this);
            BuildDishStatusBar();
            this.Load += Kitchen_Load;
            this.SizeChanged += (s, e) => RepositionHeaderBadges();
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible)
                {
                    RepositionHeaderBadges();
                    LoadOnDutyChefs();
                    LoadKitchenBoard();
                }
            };
        }

        private void BuildDishStatusBar()
        {
            if (lblOnDutyChefs == null || lblOnDutyChefs.Parent == null) return;

            Control headerParent = lblOnDutyChefs.Parent;
            if (headerParent is ScrollableControl sc)
            {
                sc.AutoScroll = false;
            }

            _btnViewServed = new Guna2Button
            {
                Text = "✓ Served Today (0)",
                Size = new Size(165, 30),
                BorderRadius = 15,
                FillColor = Color.FromArgb(220, 252, 231),
                ForeColor = Color.FromArgb(21, 128, 61),
                BorderThickness = 1,
                BorderColor = Color.FromArgb(134, 239, 172),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnViewServed.Click += (s, e) => ShowServedDishesModal();

            _btnUnservedBadge = new Guna2Button
            {
                Text = "Unserved dishes: 0",
                Size = new Size(155, 30),
                BorderRadius = 15,
                FillColor = Color.FromArgb(255, 247, 237),
                ForeColor = Color.FromArgb(194, 65, 12),
                BorderThickness = 1,
                BorderColor = Color.FromArgb(253, 186, 116),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Enabled = false
            };
            _btnUnservedBadge.DisabledState.FillColor = Color.FromArgb(255, 247, 237);
            _btnUnservedBadge.DisabledState.ForeColor = Color.FromArgb(194, 65, 12);
            _btnUnservedBadge.DisabledState.BorderColor = Color.FromArgb(253, 186, 116);

            headerParent.Controls.Add(_btnViewServed);
            headerParent.Controls.Add(_btnUnservedBadge);
            _btnViewServed.BringToFront();
            _btnUnservedBadge.BringToFront();

            headerParent.SizeChanged += (s, e) => RepositionHeaderBadges();
            RepositionHeaderBadges();
        }

        private void RepositionHeaderBadges()
        {
            if (lblOnDutyChefs == null || lblOnDutyChefs.Parent == null) return;
            if (_btnViewServed == null || _btnUnservedBadge == null) return;

            Control headerParent = lblOnDutyChefs.Parent;
            int y = Math.Max(4, (headerParent.ClientSize.Height - _btnViewServed.Height) / 2);

            _btnViewServed.Location = new Point(headerParent.ClientSize.Width - _btnViewServed.Width - 14, y);
            _btnUnservedBadge.Location = new Point(_btnViewServed.Left - _btnUnservedBadge.Width - 10, y);

            _btnViewServed.BringToFront();
            _btnUnservedBadge.BringToFront();
        }

        private void Kitchen_Load(object sender, EventArgs e)
        {
            RepositionHeaderBadges();
            LoadOnDutyChefs();
            LoadKitchenBoard();

            _refreshTimer = new Timer { Interval = 8000 };
            _refreshTimer.Tick += (s, e2) =>
            {
                if (this.Visible && !IsAnyDropdownOpen()) LoadKitchenBoard();
            };
            _refreshTimer.Start();
        }

        private bool IsAnyDropdownOpen()
        {
            foreach (Control c in flpNewOrders.Controls)
            {
                if (c is ucKitchenOrderCard card && card.ContainsFocus) return true;
            }
            return false;
        }

        private void LoadOnDutyChefs()
        {
            _dtChefs.Clear();
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string query = "SELECT id, full_name FROM users WHERE LOWER(role) = 'chef' AND status = 'On duty' ORDER BY full_name ASC";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    da.Fill(_dtChefs);

                    List<string> names = new List<string>();
                    foreach (DataRow r in _dtChefs.Rows) names.Add(r["full_name"].ToString());

                    lblOnDutyChefs.Text = names.Count > 0
                        ? "👨‍🍳  On duty: " + string.Join(", ", names)
                        : "👨‍🍳  On duty: No chef on duty";
                }
            }
            catch { }
        }

        private int GetLoggedInChefId()
        {
            string loggedUser = AppSession.Instance.LoggedInUser;
            foreach (DataRow cr in _dtChefs.Rows)
            {
                if (cr["full_name"].ToString().Trim().Equals(loggedUser, StringComparison.OrdinalIgnoreCase))
                {
                    return Convert.ToInt32(cr["id"]);
                }
            }
            return 0;
        }

        public void LoadKitchenBoard()
        {
            flpNewOrders.SuspendLayout();
            flpPreparingOrders.SuspendLayout();
            flpReadyOrders.SuspendLayout();

            flpNewOrders.Controls.Clear();
            flpPreparingOrders.Controls.Clear();
            flpReadyOrders.Controls.Clear();

            int newCount = 0, prepCount = 0, readyCount = 0;
            int loggedInChefId = GetLoggedInChefId();

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            o.id,
                            o.status,
                            o.created_at,
                            o.chef_id,
                            CASE 
                                WHEN t.number IS NULL THEN 'Takeout'
                                WHEN CAST(t.number AS VARCHAR(20)) LIKE 'Table%' THEN CAST(t.number AS VARCHAR(20))
                                ELSE 'Table ' + CAST(t.number AS VARCHAR(20))
                            END AS table_info,
                            ISNULL(w.full_name, '') AS waiter_name,
                            ISNULL(ch.full_name, '') AS chef_name,
                            ISNULL((
                                SELECT STRING_AGG(CAST(oi.quantity AS VARCHAR) + 'x ' + m.name, CHAR(10))
                                FROM order_items oi
                                JOIN menu_items m ON oi.menu_item_id = m.id
                                WHERE oi.order_id = o.id
                            ), 'No items') AS items_list
                        FROM orders o
                        LEFT JOIN dining_tables t ON o.table_id = t.id
                        LEFT JOIN users w ON o.waiter_id = w.id
                        LEFT JOIN users ch ON o.chef_id = ch.id
                        WHERE LOWER(o.status) IN ('new', 'preparing', 'ready')
                        ORDER BY o.id ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int orderId = Convert.ToInt32(r["id"]);
                            string status = r["status"].ToString().Trim().ToLower();
                            DateTime createdAt = Convert.ToDateTime(r["created_at"]);
                            int chefId = r["chef_id"] != DBNull.Value ? Convert.ToInt32(r["chef_id"]) : 0;
                            string chefName = r["chef_name"].ToString();

                            if (chefId == 0 && loggedInChefId > 0)
                            {
                                chefId = loggedInChefId;
                                chefName = AppSession.Instance.LoggedInUser;
                            }

                            ucKitchenOrderCard card = new ucKitchenOrderCard();
                            card.BackColor = Color.White;
                            card.Width = Math.Max(340, flpNewOrders.ClientSize.Width - 18);
                            card.BindTicket(
                                orderId,
                                r["table_info"].ToString(),
                                r["waiter_name"].ToString(),
                                createdAt,
                                r["items_list"].ToString(),
                                status,
                                _dtChefs,
                                chefId,
                                chefName
                            );

                            if (loggedInChefId > 0 && !AppSession.Instance.IsAdmin)
                            {
                                foreach (Control inner in card.Controls)
                                {
                                    if (inner is ComboBox || inner is Guna2ComboBox)
                                        inner.Enabled = false;
                                }
                            }

                            card.Margin = new Padding(6, 6, 6, 10);
                            card.OnActionClicked += (s, e) => AdvanceOrderStatus(card);

                            if (status == "new") { flpNewOrders.Controls.Add(card); newCount++; }
                            else if (status == "preparing") { flpPreparingOrders.Controls.Add(card); prepCount++; }
                            else if (status == "ready") { flpReadyOrders.Controls.Add(card); readyCount++; }
                        }
                    }

                    int unservedDishQty = Convert.ToInt32(new SqlCommand(@"
                        SELECT ISNULL(SUM(oi.quantity), 0)
                        FROM order_items oi
                        JOIN orders o ON oi.order_id = o.id
                        WHERE LOWER(o.status) IN ('new', 'preparing', 'ready')", conn).ExecuteScalar());

                    int servedDishQty = Convert.ToInt32(new SqlCommand(@"
                        SELECT ISNULL(SUM(oi.quantity), 0)
                        FROM order_items oi
                        JOIN orders o ON oi.order_id = o.id
                        WHERE LOWER(o.status) IN ('served', 'completed')
                        AND CAST(o.created_at AS DATE) = CAST(GETDATE() AS DATE)", conn).ExecuteScalar());

                    if (_btnUnservedBadge != null && _btnViewServed != null)
                    {
                        _btnUnservedBadge.Text = $"Unserved dishes: {unservedDishQty}";
                        _btnViewServed.Text = $"✓ Served Today ({servedDishQty})";
                        RepositionHeaderBadges();
                    }
                }
                label1.Text = $"New ({newCount})";
                label2.Text = $"Preparing ({prepCount})";
                label3.Text = $"Ready ({readyCount})";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading kitchen tickets: " + ex.Message, "Kitchen Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                flpNewOrders.ResumeLayout();
                flpPreparingOrders.ResumeLayout();
                flpReadyOrders.ResumeLayout();
            }
        }

        private void ShowServedDishesModal()
        {
            using (Form dlg = new Form())
            {
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.FormBorderStyle = FormBorderStyle.None;
                dlg.ClientSize = new Size(860, 560);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.White;

                Guna2Panel pnlOuter = new Guna2Panel
                {
                    Dock = DockStyle.Fill,
                    BorderRadius = 16,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(228, 224, 220),
                    FillColor = Color.White
                };
                dlg.Controls.Add(pnlOuter);

                Label lblTitle = new Label
                {
                    Text = "Served Dishes Today",
                    Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 28, 26),
                    BackColor = Color.Transparent,
                    Location = new Point(24, 20),
                    AutoSize = true
                };

                Label lblCloseX = new Label
                {
                    Text = "✕",
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    ForeColor = Color.Gray,
                    BackColor = Color.Transparent,
                    Location = new Point(818, 22),
                    AutoSize = true,
                    Cursor = Cursors.Hand
                };
                lblCloseX.Click += (s, e) => dlg.Close();

                Label lblSub = new Label
                {
                    Text = "Completed orders and dishes already served to customers today.",
                    Font = new Font("Segoe UI", 9.5F),
                    ForeColor = Color.DimGray,
                    BackColor = Color.Transparent,
                    Location = new Point(24, 52),
                    AutoSize = true
                };

                DataGridView dgv = new DataGridView
                {
                    Location = new Point(24, 90),
                    Size = new Size(812, 396),
                    ReadOnly = true,
                    AllowUserToAddRows = false,
                    AllowUserToDeleteRows = false,
                    RowHeadersVisible = false,
                    SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                    AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                    AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,
                    BackgroundColor = Color.White,
                    BorderStyle = BorderStyle.FixedSingle
                };

                Base44GridStyler.Apply(dgv);
                dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
                dgv.ColumnHeadersHeight = 44;
                dgv.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
                dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 6, 8, 6);
                dgv.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                dgv.DefaultCellStyle.Padding = new Padding(8, 8, 8, 8);

                dgv.Columns.Add("colOrder", "ORDER");
                dgv.Columns.Add("colTable", "TABLE / TYPE");
                dgv.Columns.Add("colDishes", "SERVED DISHES");
                dgv.Columns.Add("colChef", "CHEF");
                dgv.Columns.Add("colTime", "TIME");

                dgv.Columns["colOrder"].FillWeight = 65;
                dgv.Columns["colTable"].FillWeight = 95;
                dgv.Columns["colDishes"].FillWeight = 260;
                dgv.Columns["colChef"].FillWeight = 95;
                dgv.Columns["colTime"].FillWeight = 85;

                try
                {
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        string sql = @"
                            SELECT
                                o.id,
                                CASE
                                    WHEN t.number IS NULL THEN 'Takeout'
                                    WHEN CAST(t.number AS VARCHAR(20)) LIKE 'Table%' THEN CAST(t.number AS VARCHAR(20))
                                    ELSE 'Table ' + CAST(t.number AS VARCHAR(20))
                                END AS table_info,
                                ISNULL((
                                    SELECT STRING_AGG(CAST(oi.quantity AS VARCHAR) + '× ' + m.name, ', ')
                                    FROM order_items oi
                                    JOIN menu_items m ON oi.menu_item_id = m.id
                                    WHERE oi.order_id = o.id
                                ), '—') AS dishes,
                                ISNULL(ch.full_name, '—') AS chef_name,
                                o.created_at
                            FROM orders o
                            LEFT JOIN dining_tables t ON o.table_id = t.id
                            LEFT JOIN users ch ON o.chef_id = ch.id
                            WHERE LOWER(o.status) IN ('served', 'completed')
                              AND CAST(o.created_at AS DATE) = CAST(GETDATE() AS DATE)
                            ORDER BY o.id DESC";

                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                dgv.Rows.Add(
                                    $"#{r["id"]}",
                                    r["table_info"].ToString(),
                                    r["dishes"].ToString(),
                                    r["chef_name"].ToString(),
                                    Convert.ToDateTime(r["created_at"]).ToString("hh:mm tt")
                                );
                            }
                        }
                    }
                }
                catch { }

                Guna2Button btnClose = new Guna2Button
                {
                    Text = "Close",
                    Location = new Point(706, 502),
                    Size = new Size(130, 40),
                    BorderRadius = 10,
                    FillColor = Color.FromArgb(30, 21, 14),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnClose.Click += (s, e) => dlg.Close();

                pnlOuter.Controls.AddRange(new Control[] { lblTitle, lblCloseX, lblSub, dgv, btnClose });
                dlg.ShowDialog(this);
            }
        }

        private void AdvanceOrderStatus(ucKitchenOrderCard card)
        {
            string nextStatus = card.CurrentStatus == "new" ? "preparing"
                : card.CurrentStatus == "preparing" ? "ready"
                : "served";
            int chefToAssign = card.SelectedChefId > 0 ? card.SelectedChefId : GetLoggedInChefId();
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    if (card.CurrentStatus == "new")
                    {
                        string sql = "UPDATE orders SET status = 'preparing', chef_id = @chefId WHERE id = @id";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@chefId", chefToAssign > 0 ? (object)chefToAssign : DBNull.Value);
                            cmd.Parameters.AddWithValue("@id", card.OrderId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        string sql = "UPDATE orders SET status = @status WHERE id = @id";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@status", nextStatus);
                            cmd.Parameters.AddWithValue("@id", card.OrderId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                LoadKitchenBoard();
                string toastMsg = nextStatus == "preparing" ? $"Order #{card.OrderId} started cooking."
                    : nextStatus == "ready" ? $"Order #{card.OrderId} is ready."
                    : $"Order #{card.OrderId} served.";
                ToastNotification.Show(this, toastMsg);
                ModalBackdropHelper.SpeakFemaleAi(toastMsg);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating ticket status: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
