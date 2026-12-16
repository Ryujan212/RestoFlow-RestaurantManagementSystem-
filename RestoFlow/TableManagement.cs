using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class TableManagement : UserControl
    {
        private string _statusFilter = "all";
        private bool _isEditingFloorPlan = false;
        private bool _isAdmin = true;
        private Timer _reservationSyncTimer;

        public TableManagement(bool isAdmin = true)
        {
            InitializeComponent();
            _isAdmin = isAdmin;
            this.Load += TableManagement_Load;
            flpTableContainer.Resize += (s, e) => ResizeTableCards();
            WireUpEvents();
            ThemeHelper.ApplyGlobalGlassTheme(this);

            // Auto-check every 30 seconds if a reservation is within 45 mins to lock the table
            _reservationSyncTimer = new Timer { Interval = 30000 };
            _reservationSyncTimer.Tick += (s, e) =>
            {
                if (this.Visible && !this.IsDisposed)
                {
                    LoadTables();
                    LoadReservations();
                }
            };
            _reservationSyncTimer.Start();
        }

        private void TableManagement_Load(object sender, EventArgs e)
        {
            SetEditMode(false);
            UpdateFilterPills(btnAllTables);
            ThemeHelper.ShowPageLoading(this, () =>
            {
                LoadTables();
                LoadReservations();
            }, "Loading tables...");
        }


        private int GetFiveColumnTableWidth()
        {
            int availW = flpTableContainer.ClientSize.Width;
            if (availW <= 200) return 150;

            int cardW = (availW - 22 - 80) / 5;
            return Math.Max(130, cardW);
        }

        private void ResizeTableCards()
        {
            int targetW = GetFiveColumnTableWidth();
            foreach (Control c in flpTableContainer.Controls)
            {
                if (c is TableCard card && card.Width != targetW)
                {
                    card.Width = targetW;
                }
            }
        }

        private void WireUpEvents()
        {
            btnEditFloorPlan.Click += (s, e) => { SetEditMode(true); LoadTables(); };
            btnDoneEditing.Click += (s, e) => { SetEditMode(false); LoadTables(); };

            btnAddTable.Click -= btnAddTable_Click;
            btnAddTable.Click += btnAddTable_Click;

            btnAllTables.Click += (s, e) => { _statusFilter = "all"; UpdateFilterPills(btnAllTables); LoadTables(); };
            btnAvailable.Click += (s, e) => { _statusFilter = "available"; UpdateFilterPills(btnAvailable); LoadTables(); };
            btnOccupied.Click += (s, e) => { _statusFilter = "occupied"; UpdateFilterPills(btnOccupied); LoadTables(); };
            btnReserved.Click += (s, e) => { _statusFilter = "reserved"; UpdateFilterPills(btnReserved); LoadTables(); };
            btnCleaning.Click += (s, e) => { _statusFilter = "cleaning"; UpdateFilterPills(btnCleaning); LoadTables(); };

            if (btnReservation != null)
            {
                btnReservation.Click += (s, e) => ShowNewReservationModal();
            }
        }

        private void btnAddTable_Click(object sender, EventArgs e)
        {
            if (!_isAdmin) return;
            try
            {
                int nextTableNum = 1;

                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    HashSet<int> usedNumbers = new HashSet<int>();
                    string numQuery = "SELECT TRY_CAST(REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') AS INT) FROM dbo.dining_tables";
                    using (SqlCommand numCmd = new SqlCommand(numQuery, conn))
                    using (SqlDataReader r = numCmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            if (r[0] != DBNull.Value)
                            {
                                usedNumbers.Add(Convert.ToInt32(r[0]));
                            }
                        }
                    }

                    while (usedNumbers.Contains(nextTableNum))
                    {
                        nextTableNum++;
                    }

                    string insertQuery = @"
                        INSERT INTO dbo.dining_tables (number, seats, status) 
                        VALUES (@number, @seats, 'available')";

                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@number", nextTableNum);
                        insertCmd.Parameters.AddWithValue("@seats", 4);
                        insertCmd.ExecuteNonQuery();
                    }
                }

                LoadTables();
                ModalBackdropHelper.ShowToast($"Table {nextTableNum} added to the floor plan.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding table: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SetEditMode(bool editing)
        {
            _isEditingFloorPlan = _isAdmin && editing;
            btnEditFloorPlan.Visible = _isAdmin && !editing;
            btnAddTable.Visible = _isAdmin && editing;
            btnDoneEditing.Visible = _isAdmin && editing;
        }

        private void UpdateFilterPills(Guna2Button activeBtn)
        {
            Guna2Button[] pills = { btnAllTables, btnAvailable, btnOccupied, btnReserved, btnCleaning };
            foreach (var p in pills)
            {
                if (p == null) continue;
                p.FillColor = (p == activeBtn) ? Color.FromArgb(249, 115, 22) : Color.White;
                p.ForeColor = (p == activeBtn) ? Color.White : Color.DimGray;
            }
        }

        private void SyncTimeBasedReservations(SqlConnection conn)
        {
            string syncSql = @"
                UPDATE t
                SET t.status = 'reserved',
                    t.guest_name = r.guest_name
                FROM dbo.dining_tables t
                JOIN dbo.reservations r ON r.table_id = t.id
                WHERE LOWER(t.status) = 'available'
                  AND CAST(r.reservation_date AS DATE) = CAST(GETDATE() AS DATE)
                  AND LOWER(r.status) = 'confirmed'
                  AND DATEDIFF(MINUTE, GETDATE(), r.reserved_for) <= 45
                  AND DATEDIFF(MINUTE, GETDATE(), r.reserved_for) >= -30;

                UPDATE t
                SET t.status = 'available',
                    t.guest_name = NULL
                FROM dbo.dining_tables t
                JOIN dbo.reservations r ON r.table_id = t.id
                WHERE LOWER(t.status) = 'reserved'
                  AND CAST(r.reservation_date AS DATE) = CAST(GETDATE() AS DATE)
                  AND LOWER(r.status) = 'confirmed'
                  AND DATEDIFF(MINUTE, r.reserved_for, GETDATE()) > 30;";

            using (SqlCommand cmd = new SqlCommand(syncSql, conn))
            {
                cmd.ExecuteNonQuery();
            }
        }

        public void LoadTables()
        {
            flpTableContainer.SuspendLayout();
            flpTableContainer.Controls.Clear();
            int cntAll = 0, cntAvail = 0, cntOcc = 0, cntRes = 0, cntClean = 0;
            int cardW = GetFiveColumnTableWidth();

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    SyncTimeBasedReservations(conn);

                    string query = @"
                        SELECT t.id, t.number, t.seats, t.status, ISNULL(t.guest_name, '') AS guest_name,
                               ISNULL(u.full_name, '') AS waiter_name,
                               (SELECT TOP 1 CAST(o.id AS VARCHAR) FROM orders o WHERE o.table_id = t.id AND o.status <> 'cancelled' ORDER BY o.id DESC) AS last_order
                        FROM dining_tables t
                        LEFT JOIN users u ON t.waiter_id = u.id
                        ORDER BY TRY_CAST(REPLACE(CAST(t.number AS VARCHAR(20)), 'Table ', '') AS INT) ASC, t.number ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int id = Convert.ToInt32(r["id"]);
                            string num = r["number"].ToString();
                            int seats = Convert.ToInt32(r["seats"]);
                            string st = r["status"].ToString().ToLower().Trim();
                            string waiter = r["waiter_name"].ToString();
                            string guest = r["guest_name"].ToString();
                            string orderNo = r["last_order"] != DBNull.Value ? r["last_order"].ToString() : "";

                            cntAll++;
                            if (st == "available") cntAvail++;
                            else if (st == "occupied") cntOcc++;
                            else if (st == "reserved") cntRes++;
                            else if (st == "cleaning") cntClean++;

                            if (_statusFilter != "all" && st != _statusFilter) continue;

                            TableCard card = new TableCard();
                            card.Width = cardW;
                            card.Margin = new Padding(8);
                            card.BindData(id, num, seats, st, waiter, guest, orderNo, _isEditingFloorPlan);
                            ThemeHelper.StyleGlassCard(card);

                            card.OnRemoveClicked += (s, tblId) => RemoveTable(tblId, num);
                            card.OnStatusChangeClicked += (s, args) => UpdateTableStatus(args.tableId, args.nextStatus);
                            card.OnCardClicked += (s, e) => OpenManageTableModal(id, num, seats, st, guest);
                            flpTableContainer.Controls.Add(card);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading tables: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                flpTableContainer.ResumeLayout();
            }
            btnAllTables.Text = $"All tables · {cntAll}";
            btnAvailable.Text = $"Available · {cntAvail}";
            btnOccupied.Text = $"Occupied · {cntOcc}";
            btnReserved.Text = $"Reserved · {cntRes}";
            btnCleaning.Text = $"Cleaning · {cntClean}";
            if (lblDiningSummary != null)
            {
                lblDiningSummary.Text = $"{cntAvail} of {cntAll} tables available";
            }
        }

        private void OpenManageTableModal(int tableId, string tableNumber, int seats, string status, string guestName)
        {
            using (frmManageTable dlg = new frmManageTable(tableId, tableNumber, seats, status, guestName))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    LoadTables();
                    LoadReservations();
                }
            }
        }

        private void RemoveTable(int tableId, string tableNumber)
        {
            if (!_isAdmin) return;
            if (MessageBox.Show($"Remove Table {tableNumber} from the floor plan?", "Remove Table", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM dining_tables WHERE id = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", tableId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadTables();
                    ModalBackdropHelper.ShowToast($"Table {tableNumber} removed from floor plan.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Cannot remove table: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void UpdateTableStatus(int tableId, string nextStatus)
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string sql = nextStatus == "available"
                        ? "UPDATE dining_tables SET status = 'available', waiter_id = NULL, guest_name = NULL WHERE id = @id"
                        : "UPDATE dining_tables SET status = @st WHERE id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@st", nextStatus);
                        cmd.Parameters.AddWithValue("@id", tableId);
                        cmd.ExecuteNonQuery();
                    }
                    if (nextStatus == "occupied")
                    {
                        string resSql = @"DELETE FROM reservations
WHERE table_id = @id
AND CAST(reservation_date AS DATE) = CAST(GETDATE() AS DATE)
AND LOWER(status) = 'confirmed'";
                        using (SqlCommand cmdRes = new SqlCommand(resSql, conn))
                        {
                            cmdRes.Parameters.AddWithValue("@id", tableId);
                            cmdRes.ExecuteNonQuery();
                        }
                    }
                }
                LoadTables();
                LoadReservations();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating table status: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowNewReservationModal()
        {
            using (frmNewReservation dlg = new frmNewReservation())
            {
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ShowDialog(this);
                LoadTables();
                LoadReservations();
            }
        }

        private void DeleteReservation(int resId, int? tableId, string guestName)
        {
            if (MessageBox.Show($"Cancel and remove reservation for {guestName}?", "Remove Reservation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM reservations WHERE id = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", resId);
                        cmd.ExecuteNonQuery();
                    }
                    if (tableId.HasValue)
                    {
                        using (SqlCommand cmdTbl = new SqlCommand("UPDATE dining_tables SET status = 'available', guest_name = NULL WHERE id = @tid AND status = 'reserved'", conn))
                        {
                            cmdTbl.Parameters.AddWithValue("@tid", tableId.Value);
                            cmdTbl.ExecuteNonQuery();
                        }
                    }
                }
                LoadTables();
                LoadReservations();
                ModalBackdropHelper.ShowToast($"Reservation for {guestName} removed.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error removing reservation: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public void LoadReservations()
        {
            if (flpReservations == null) return;
            flpReservations.Controls.Clear();
            flpReservations.Padding = new Padding(8, 8, 8, 8);
            int sbSpace = flpReservations.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 4;
            int cardWidth = Math.Max(160, flpReservations.ClientSize.Width - 16 - sbSpace);
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string query = @"
SELECT r.id, r.table_id, r.guest_name, r.party_size, r.reservation_time, r.status, t.number AS table_num
FROM reservations r
LEFT JOIN dining_tables t ON r.table_id = t.id
WHERE CAST(r.reservation_date AS DATE) = CAST(GETDATE() AS DATE)
AND LOWER(r.status) = 'confirmed'
ORDER BY r.reserved_for ASC, r.reservation_time ASC";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int resId = Convert.ToInt32(r["id"]);
                            int? tblId = r["table_id"] != DBNull.Value ? (int?)Convert.ToInt32(r["table_id"]) : null;
                            string guestName = r["guest_name"].ToString();
                            Color cardBg = Color.FromArgb(242, 255, 253, 250);
                            Guna2Panel rowCard = new Guna2Panel
                            {
                                Size = new Size(cardWidth, 62),
                                BorderRadius = 12,
                                BorderThickness = 1,
                                BorderColor = Color.FromArgb(255, 245, 235),
                                FillColor = cardBg,
                                Margin = new Padding(0, 0, 0, 8)
                            };
                            rowCard.ShadowDecoration.Enabled = true;
                            rowCard.ShadowDecoration.Depth = 5;
                            rowCard.ShadowDecoration.Color = Color.FromArgb(190, 140, 95);
                            rowCard.ShadowDecoration.BorderRadius = 12;

                            Label lblGuest = new Label
                            {
                                Text = $"{guestName} ({r["party_size"]} pax)",
                                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                                BackColor = Color.Transparent,
                                Location = new Point(12, 9),
                                Size = new Size(cardWidth - 54, 22),
                                AutoEllipsis = true
                            };
                            Label lblSub = new Label
                            {
                                Text = $"{(r["table_num"] != DBNull.Value ? "Table " + r["table_num"] : "Unassigned")} · {r["reservation_time"]}",
                                Font = new Font("Segoe UI", 8),
                                ForeColor = Color.DimGray,
                                BackColor = Color.Transparent,
                                Location = new Point(12, 33),
                                Size = new Size(cardWidth - 54, 18),
                                AutoEllipsis = true
                            };
                            Label lblDeleteX = new Label
                            {
                                Text = "✕",
                                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                                ForeColor = Color.Gray,
                                BackColor = Color.Transparent,
                                Size = new Size(22, 22),
                                TextAlign = ContentAlignment.MiddleCenter,
                                Location = new Point(rowCard.Width - 36, 19),
                                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                                Cursor = Cursors.Hand
                            };
                            lblDeleteX.MouseEnter += (s, e) => lblDeleteX.ForeColor = Color.Firebrick;
                            lblDeleteX.MouseLeave += (s, e) => lblDeleteX.ForeColor = Color.Gray;
                            lblDeleteX.Click += (s, e) => DeleteReservation(resId, tblId, guestName);
                            rowCard.Controls.Add(lblGuest);
                            rowCard.Controls.Add(lblSub);
                            rowCard.Controls.Add(lblDeleteX);
                            flpReservations.Controls.Add(rowCard);
                        }
                    }
                }
            }
            catch { }
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
