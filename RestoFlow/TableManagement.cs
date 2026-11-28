using System;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class TableManagement : UserControl
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";
        private string _statusFilter = "all";
        private bool _isEditingFloorPlan = false;
        private bool _isAdmin = true;

        public TableManagement(bool isAdmin = true)
        {
            InitializeComponent();
            _isAdmin = isAdmin;
            this.Load += TableManagement_Load;
            WireUpEvents();
        }

        private void TableManagement_Load(object sender, EventArgs e)
        {
            SetEditMode(false);
            UpdateFilterPills(btnAllTables);
            LoadTables();
            LoadReservations();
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

                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    string maxQuery = "SELECT ISNULL(MAX(CAST(number AS INT)), 0) + 1 FROM dbo.dining_tables";
                    using (SqlCommand maxCmd = new SqlCommand(maxQuery, conn))
                    {
                        nextTableNum = Convert.ToInt32(maxCmd.ExecuteScalar());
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

        public void LoadTables()
        {
            flpTableContainer.Controls.Clear();
            int cntAll = 0, cntAvail = 0, cntOcc = 0, cntRes = 0, cntClean = 0;

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = @"
                        SELECT t.id, t.number, t.seats, t.status, ISNULL(t.guest_name, '') AS guest_name,
                               ISNULL(u.full_name, '') AS waiter_name,
                               (SELECT TOP 1 CAST(o.id AS VARCHAR) FROM orders o WHERE o.table_id = t.id AND o.status <> 'cancelled' ORDER BY o.id DESC) AS last_order
                        FROM dining_tables t
                        LEFT JOIN users u ON t.waiter_id = u.id
                        ORDER BY CAST(t.number AS INT) ASC";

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
                            card.BindData(id, num, seats, st, waiter, guest, orderNo, _isEditingFloorPlan);
                            card.Margin = new Padding(8);

                            card.OnRemoveClicked += (s, tblId) => RemoveTable(tblId, num);
                            card.OnStatusChangeClicked += (s, args) => UpdateTableStatus(args.tableId, args.nextStatus);

                            flpTableContainer.Controls.Add(card);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading tables: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

        private void RemoveTable(int tableId, string tableNumber)
        {
            if (!_isAdmin) return;
            if (MessageBox.Show($"Remove Table {tableNumber} from the floor plan?", "Remove Table", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    using (SqlConnection conn = new SqlConnection(connString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM dining_tables WHERE id = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", tableId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadTables();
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
                using (SqlConnection conn = new SqlConnection(connString))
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
            using (Form dlg = new Form())
            {
                dlg.Text = "New Reservation";
                dlg.Size = new Size(380, 360);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.White;
                Label lblTitle = new Label { Text = "New Reservation", Font = new Font("Segoe UI", 12, FontStyle.Bold), Location = new Point(20, 15), AutoSize = true };
                Guna2TextBox txtGuest = new Guna2TextBox { PlaceholderText = "Guest Name", Location = new Point(20, 55), Size = new Size(325, 36), BorderRadius = 8 };
                Guna2ComboBox cmbTbl = new Guna2ComboBox { Location = new Point(20, 102), Size = new Size(325, 36), BorderRadius = 8 };
                Guna2NumericUpDown numPax = new Guna2NumericUpDown { Location = new Point(20, 149), Size = new Size(155, 36), BorderRadius = 8, Minimum = 1, Maximum = 20, Value = 2 };
                Guna2TextBox txtTime = new Guna2TextBox { PlaceholderText = "Time (e.g. 7:00 PM)", Text = "7:00 PM", Location = new Point(190, 149), Size = new Size(155, 36), BorderRadius = 8 };
                try
                {
                    using (SqlConnection conn = new SqlConnection(connString))
                    {
                        conn.Open();
                        SqlDataAdapter da = new SqlDataAdapter("SELECT id, 'Table ' + CAST(number AS VARCHAR) + ' (' + CAST(seats AS VARCHAR) + ' seats)' AS lbl FROM dining_tables WHERE status = 'available' ORDER BY CAST(number AS INT)", conn);
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        cmbTbl.DisplayMember = "lbl";
                        cmbTbl.ValueMember = "id";
                        cmbTbl.DataSource = dt;
                    }
                }
                catch { }
                Guna2Button btnCancel = new Guna2Button { Text = "Cancel", Location = new Point(160, 265), Size = new Size(85, 36), BorderRadius = 8, FillColor = Color.White, ForeColor = Color.Black, BorderThickness = 1, BorderColor = Color.Gainsboro };
                Guna2Button btnSave = new Guna2Button { Text = "Book", Location = new Point(255, 265), Size = new Size(90, 36), BorderRadius = 8, FillColor = Color.FromArgb(249, 115, 22), ForeColor = Color.White, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
                btnCancel.Click += (s, e) => dlg.Close();
                btnSave.Click += (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(txtGuest.Text))
                    {
                        MessageBox.Show("Please enter guest name.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    DateTime resFor = DateTime.TryParse($"{DateTime.Today:yyyy-MM-dd} {txtTime.Text.Trim()}", out DateTime parsedDt)
                    ? parsedDt
                    : DateTime.Now;
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connString))
                        {
                            conn.Open();
                            string sql = @"INSERT INTO reservations (table_id, guest_name, party_size, reservation_date, reservation_time, reserved_for, status)
VALUES (@tid, @guest, @pax, CAST(GETDATE() AS DATE), @time, @resFor, 'confirmed')";
                            using (SqlCommand cmd = new SqlCommand(sql, conn))
                            {
                                cmd.Parameters.AddWithValue("@tid", cmbTbl.SelectedValue ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@guest", txtGuest.Text.Trim());
                                cmd.Parameters.AddWithValue("@pax", (int)numPax.Value);
                                cmd.Parameters.AddWithValue("@time", txtTime.Text.Trim());
                                cmd.Parameters.AddWithValue("@resFor", resFor);
                                cmd.ExecuteNonQuery();
                            }
                            if (cmbTbl.SelectedValue != null)
                            {
                                using (SqlCommand cmdUpd = new SqlCommand("UPDATE dining_tables SET status = 'reserved', guest_name = @guest WHERE id = @tid", conn))
                                {
                                    cmdUpd.Parameters.AddWithValue("@guest", txtGuest.Text.Trim());
                                    cmdUpd.Parameters.AddWithValue("@tid", Convert.ToInt32(cmbTbl.SelectedValue));
                                    cmdUpd.ExecuteNonQuery();
                                }
                            }
                        }
                        dlg.DialogResult = DialogResult.OK;
                        dlg.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error saving reservation: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };
                dlg.Controls.AddRange(new Control[] { lblTitle, txtGuest, cmbTbl, numPax, txtTime, btnCancel, btnSave });
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    LoadTables();
                    LoadReservations();
                }
            }
        }
        private void DeleteReservation(int resId, int? tableId, string guestName)
        {
            if (MessageBox.Show($"Cancel and remove reservation for {guestName}?", "Remove Reservation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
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
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    string query = @"
SELECT r.id, r.table_id, r.guest_name, r.party_size, r.reservation_time, r.status, t.number AS table_num
FROM reservations r
LEFT JOIN dining_tables t ON r.table_id = t.id
WHERE CAST(r.reservation_date AS DATE) = CAST(GETDATE() AS DATE)
AND LOWER(r.status) = 'confirmed'
ORDER BY r.reservation_time ASC";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int resId = Convert.ToInt32(r["id"]);
                            int? tblId = r["table_id"] != DBNull.Value ? (int?)Convert.ToInt32(r["table_id"]) : null;
                            string guestName = r["guest_name"].ToString();
                            Color cardBg = Color.FromArgb(250, 248, 246);
                            Guna2Panel rowCard = new Guna2Panel
                            {
                                Size = new Size(cardWidth, 62),
                                BorderRadius = 10,
                                BorderThickness = 1,
                                BorderColor = Color.Gainsboro,
                                FillColor = cardBg,
                                Margin = new Padding(0, 0, 0, 8)
                            };
                            Label lblGuest = new Label
                            {
                                Text = $"{guestName} ({r["party_size"]} pax)",
                                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                                BackColor = cardBg,
                                Location = new Point(12, 9),
                                Size = new Size(cardWidth - 54, 22),
                                AutoEllipsis = true
                            };
                            Label lblSub = new Label
                            {
                                Text = $"{(r["table_num"] != DBNull.Value ? "Table " + r["table_num"] : "Unassigned")} · {r["reservation_time"]}",
                                Font = new Font("Segoe UI", 8),
                                ForeColor = Color.DimGray,
                                BackColor = cardBg,
                                Location = new Point(12, 33),
                                Size = new Size(cardWidth - 54, 18),
                                AutoEllipsis = true
                            };
                            Label lblDeleteX = new Label
                            {
                                Text = "✕",
                                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                                ForeColor = Color.Gray,
                                BackColor = cardBg,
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
    }
}