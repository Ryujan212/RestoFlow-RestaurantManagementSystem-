using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class Kitchen : UserControl
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";
        private Timer _refreshTimer;
        private DataTable _dtChefs = new DataTable();

        public Kitchen()
        {
            InitializeComponent();
            this.Load += Kitchen_Load;
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible)
                {
                    LoadOnDutyChefs();
                    LoadKitchenBoard();
                }
            };
        }

        private void Kitchen_Load(object sender, EventArgs e)
        {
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
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    // Load all On duty staff so the dropdown is never empty
                    string query = "SELECT id, full_name FROM users WHERE LOWER(role) = 'chef' AND status = 'On duty' ORDER BY full_name ASC";

                    SqlDataAdapter da = new SqlDataAdapter(query, conn);
                    da.Fill(_dtChefs);

                    List<string> names = new List<string>();
                    foreach (DataRow r in _dtChefs.Rows) names.Add(r["full_name"].ToString());

                    lblOnDutyChefs.Text = names.Count > 0
                        ? "On duty: " + string.Join(", ", names)
                        : "On duty: No staff on duty";
                }
            }
            catch { }
        }

        public void LoadKitchenBoard()
        {
            flpNewOrders.Controls.Clear();
            flpPreparingOrders.Controls.Clear();
            flpReadyOrders.Controls.Clear();

            int newCount = 0, prepCount = 0, readyCount = 0;

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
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
                        WHERE o.status IN ('new', 'preparing', 'ready')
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

                            ucKitchenOrderCard card = new ucKitchenOrderCard();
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
                                r["chef_name"].ToString()
                            );
                            card.Margin = new Padding(6, 6, 6, 10);
                            card.OnActionClicked += (s, e) => AdvanceOrderStatus(card);

                            if (status == "new") { flpNewOrders.Controls.Add(card); newCount++; }
                            else if (status == "preparing") { flpPreparingOrders.Controls.Add(card); prepCount++; }
                            else if (status == "ready") { flpReadyOrders.Controls.Add(card); readyCount++; }
                        }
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
        }

        private void AdvanceOrderStatus(ucKitchenOrderCard card)
        {
            string nextStatus = card.CurrentStatus == "new" ? "preparing"
                       : card.CurrentStatus == "preparing" ? "ready"
                       : "served";

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    if (card.CurrentStatus == "new")
                    {
                        string sql = "UPDATE orders SET status = 'preparing', chef_id = @chefId WHERE id = @id";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@chefId", card.SelectedChefId > 0 ? (object)card.SelectedChefId : DBNull.Value);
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

                // Show Base44 floating toast notification at bottom-right
                string toastMsg = nextStatus == "preparing" ? $"Order #{card.OrderId} started cooking."
                                : nextStatus == "ready" ? $"Order #{card.OrderId} is ready."
                                : $"Order #{card.OrderId} served.";
                ToastNotification.Show(this, toastMsg);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating ticket status: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
