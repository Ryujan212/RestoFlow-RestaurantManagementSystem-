using Guna.UI2.WinForms;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmManageTable : Form
    {
        private int _tableId;
        private string _tableNumber;
        private string _initialStatus;
        private string _selectedStatus = "available";

        private Label _lblHeaderTitle;
        private Label _lblCloseX;
        private Label _lblGuestHint;

        // Table Transfer controls (shown only when table is currently occupied)
        private Label _lblTransferTitle;
        private Guna2ComboBox _cmbTransferTarget;
        private Guna2Button _btnTransferNow;

        private readonly Dictionary<Guna2Button, Color> _origFillColors = new Dictionary<Guna2Button, Color>();
        private readonly Dictionary<Guna2Button, Color> _origForeColors = new Dictionary<Guna2Button, Color>();

        public frmManageTable(int tableId, string tableNumber, int seats, string currentStatus, string guestName)
        {
            InitializeComponent();
            _tableId = tableId;
            _tableNumber = tableNumber;
            _initialStatus = string.IsNullOrWhiteSpace(currentStatus) ? "available" : currentStatus.ToLower().Trim();
            _selectedStatus = _initialStatus;

            // Enforce numbers-only input on Seats (1 to 30)
            txtSeats.MaxLength = 2;
            txtSeats.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                    e.Handled = true;
            };

            CaptureOriginalColors();
            SetupModalGUI(seats, guestName);
            WireUpEvents();
            ApplyQuickActionStyles();
        }

        public frmManageTable() : this(1, "1", 4, "available", "")
        {
        }

        private void CaptureOriginalColors()
        {
            Guna2Button[] btns = { btnAvailable, btnOccupied, btnReserved, btnCleaning };
            foreach (var b in btns)
            {
                if (b == null) continue;
                _origFillColors[b] = b.FillColor;
                _origForeColors[b] = b.ForeColor;
            }
        }

        private void SetupModalGUI(int seats, string guestName)
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;

            if (guna2BorderlessForm1 != null)
            {
                guna2BorderlessForm1.BorderRadius = 18;
                guna2BorderlessForm1.ContainerControl = this;
            }

            int shiftY = 46;
            foreach (Control c in this.Controls)
            {
                c.Top += shiftY;
            }
            this.Height += shiftY + 10;

            string cleanNum = _tableNumber.Replace("Table", "").Trim();
            _lblHeaderTitle = new Label
            {
                Text = $"Manage Table {cleanNum}",
                Font = new Font("Segoe UI", 13.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 24, 18),
                BackColor = Color.Transparent,
                Location = new Point(label1.Left, 18),
                AutoSize = true
            };

            _lblCloseX = new Label
            {
                Text = "✕",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(90, 95, 90),
                BackColor = Color.Transparent,
                Location = new Point(this.ClientSize.Width - 40, 18),
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            _lblCloseX.MouseEnter += (s, e) => _lblCloseX.ForeColor = Color.Black;
            _lblCloseX.MouseLeave += (s, e) => _lblCloseX.ForeColor = Color.FromArgb(90, 95, 90);
            _lblCloseX.Click += (s, e) => this.Close();

            this.Controls.Add(_lblHeaderTitle);
            this.Controls.Add(_lblCloseX);

            txtSeats.Text = seats.ToString();
            txtGuestname.Text = guestName ?? "";
            txtGuestname.PlaceholderText = "e.g. Santos party";

            btnCancel.Cursor = Cursors.Hand;
            btnSaveTable.Cursor = Cursors.Hand;

            _lblGuestHint = new Label
            {
                Text = "Left empty, shows Walk-in",
                Font = new Font("Segoe UI", 7.8F),
                ForeColor = Color.FromArgb(95, 105, 95),
                BackColor = Color.Transparent,
                Location = new Point(txtGuestname.Left, txtGuestname.Bottom + 3),
                AutoSize = true
            };
            this.Controls.Add(_lblGuestHint);

            // Add Table Transfer section if this table is currently occupied
            if (_initialStatus == "occupied")
            {
                SetupTransferSection();
            }
        }

        private void SetupTransferSection()
        {
            try
            {
                DataTable dtAvail = new DataTable();
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT id, 
                               'Table ' + REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') + ' (' + CAST(seats AS VARCHAR) + ' seats)' AS label
                        FROM dbo.dining_tables
                        WHERE LOWER(status) = 'available' AND id <> @id
                        ORDER BY TRY_CAST(REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') AS INT) ASC, number ASC";
                    using (SqlDataAdapter da = new SqlDataAdapter(sql, conn))
                    {
                        da.SelectCommand.Parameters.AddWithValue("@id", _tableId);
                        da.Fill(dtAvail);
                    }
                }

                if (dtAvail.Rows.Count == 0) return;

                int insertY = btnCancel.Top;
                btnCancel.Top += 72;
                btnSaveTable.Top += 72;
                this.Height += 72;

                _lblTransferTitle = new Label
                {
                    Text = "⇄ TRANSFER GUEST & ORDER TO",
                    Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(85, 90, 85),
                    BackColor = Color.Transparent,
                    Location = new Point(label1.Left, insertY - 4),
                    AutoSize = true
                };

                _cmbTransferTarget = new Guna2ComboBox
                {
                    Location = new Point(label1.Left, insertY + 16),
                    Size = new Size(this.ClientSize.Width - (label1.Left * 2) - 102, 34),
                    BorderRadius = 8,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 9F),
                    DisplayMember = "label",
                    ValueMember = "id",
                    DataSource = dtAvail,
                    Cursor = Cursors.Hand
                };

                _btnTransferNow = new Guna2Button
                {
                    Text = "Transfer",
                    Location = new Point(_cmbTransferTarget.Right + 8, insertY + 16),
                    Size = new Size(94, 34),
                    BorderRadius = 8,
                    FillColor = Color.FromArgb(37, 99, 235),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                _btnTransferNow.Click += BtnTransferNow_Click;

                this.Controls.Add(_lblTransferTitle);
                this.Controls.Add(_cmbTransferTarget);
                this.Controls.Add(_btnTransferNow);
            }
            catch { }
        }

        private void BtnTransferNow_Click(object sender, EventArgs e)
        {
            if (_cmbTransferTarget?.SelectedValue == null) return;
            int targetTableId = Convert.ToInt32(_cmbTransferTarget.SelectedValue);
            string targetLabel = _cmbTransferTarget.Text;

            if (MessageBox.Show($"Transfer guests and active orders to {targetLabel}?", "Confirm Table Transfer", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            string moveTblSql = @"
                                UPDATE tgt
                                SET tgt.status = 'occupied',
                                    tgt.guest_name = src.guest_name,
                                    tgt.waiter_id = src.waiter_id
                                FROM dbo.dining_tables tgt
                                CROSS JOIN dbo.dining_tables src
                                WHERE tgt.id = @tgtId AND src.id = @srcId;

                                UPDATE dbo.orders
                                SET table_id = @tgtId
                                WHERE table_id = @srcId AND LOWER(status) IN ('new', 'preparing', 'ready');

                                UPDATE dbo.dining_tables
                                SET status = 'cleaning', guest_name = NULL, waiter_id = NULL
                                WHERE id = @srcId;";

                            using (SqlCommand cmd = new SqlCommand(moveTblSql, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@tgtId", targetTableId);
                                cmd.Parameters.AddWithValue("@srcId", _tableId);
                                cmd.ExecuteNonQuery();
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
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error transferring table: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void WireUpEvents()
        {
            btnAvailable.Click += (s, e) => { _selectedStatus = "available"; ApplyQuickActionStyles(); };
            btnOccupied.Click += (s, e) => { _selectedStatus = "occupied"; ApplyQuickActionStyles(); };
            btnReserved.Click += (s, e) => { _selectedStatus = "reserved"; ApplyQuickActionStyles(); };
            btnCleaning.Click += (s, e) => { _selectedStatus = "cleaning"; ApplyQuickActionStyles(); };
            btnCancel.Click += (s, e) => this.Close();
            btnSaveTable.Click += BtnSaveTable_Click;
        }
        private void ApplyQuickActionStyles()
        {
            StyleStatusPill(btnAvailable, "available", "Available");
            StyleStatusPill(btnOccupied, "occupied", "Occupied");
            StyleStatusPill(btnReserved, "reserved", "Reserved");
            StyleStatusPill(btnCleaning, "cleaning", "Cleaning");
            bool needsGuest = (_selectedStatus == "occupied" || _selectedStatus == "reserved");
            txtGuestname.ReadOnly = !needsGuest;
            txtGuestname.FillColor = needsGuest ? Color.White : Color.FromArgb(238, 240, 238);
            txtGuestname.Cursor = needsGuest ? Cursors.IBeam : Cursors.No;
            foreach (Control child in txtGuestname.Controls)
            {
                child.Cursor = needsGuest ? Cursors.IBeam : Cursors.No;
            }
            _lblGuestHint.Visible = needsGuest;
            _lblGuestHint.Text = _selectedStatus == "reserved"
            ? "Required for reserved tables"
            : "Left empty, shows Walk-in";
            if (!needsGuest) txtGuestname.Clear();
        }
        private void StyleStatusPill(Guna2Button btn, string statusKey, string label)
        {
            if (btn == null) return;
            bool isActive = (_selectedStatus == statusKey);
            if (_origFillColors.TryGetValue(btn, out Color origBg)) btn.FillColor = origBg;
            if (_origForeColors.TryGetValue(btn, out Color origFg)) btn.ForeColor = origFg;
            btn.Text = label;
            btn.Font = new Font("Segoe UI", 9F, isActive ? FontStyle.Bold : FontStyle.Regular);
            btn.BorderThickness = isActive ? 2 : 0;
            btn.BorderColor = isActive ? Color.FromArgb(30, 24, 18) : Color.Transparent;
            btn.ImageSize = new Size(15, 15);
            btn.ImageOffset = new Point(-2, 0);
            btn.Cursor = Cursors.Hand;
            Color iconColor = btn.ForeColor;
            btn.Image?.Dispose();
            btn.Image = isActive
            ? CreateCheckIcon(iconColor)
            : CreateMiniTagIcon(statusKey, iconColor);
        }
        private Bitmap CreateCheckIcon(Color c)
        {
            Bitmap bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(c, 2.2F))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;
                    g.DrawLines(p, new PointF[]
                    {
new PointF(3f, 8.5f),
new PointF(6.5f, 12f),
new PointF(13f, 4.5f)
                    });
                }
            }
            return bmp;
        }
        private Bitmap CreateMiniTagIcon(string key, Color c)
        {
            Bitmap bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(c, 1.6F))
                {
                    if (key == "available")
                    {
                        g.DrawEllipse(p, 2.5f, 2.5f, 11f, 11f);
                        g.DrawLines(p, new PointF[] { new PointF(5.5f, 8f), new PointF(7.3f, 10f), new PointF(10.8f, 6f) });
                    }
                    else if (key == "occupied")
                    {
                        g.DrawEllipse(p, 5.5f, 2.5f, 5f, 5f);
                        g.DrawArc(p, 3f, 8.5f, 10f, 6f, 180, 180);
                    }
                    else if (key == "reserved")
                    {
                        g.DrawRectangle(p, 3f, 4f, 10f, 9f);
                        g.DrawLine(p, 3f, 7f, 13f, 7f);
                        g.DrawLine(p, 5.5f, 2.5f, 5.5f, 5f);
                        g.DrawLine(p, 10.5f, 2.5f, 10.5f, 5f);
                    }
                    else
                    {
                        g.DrawLine(p, 4f, 12f, 11f, 4f);
                        g.DrawLine(p, 9f, 3f, 13f, 7f);
                    }
                }
            }
            return bmp;
        }
        private void BtnSaveTable_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtSeats.Text.Trim(), out int seats) || seats <= 0 || seats > 30)
            {
                MessageBox.Show("Please enter a valid number of seats (1 to 30).", "Invalid Seat Count", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtSeats.Focus();
                return;
            }
            string guest = txtGuestname.Text.Trim();
            if (_selectedStatus == "reserved" && string.IsNullOrWhiteSpace(guest))
            {
                MessageBox.Show("Please enter the guest or party name for a reserved table.", "Guest Name Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtGuestname.Focus();
                return;
            }
            if (_selectedStatus == "occupied" && string.IsNullOrEmpty(guest))
            {
                guest = "Walk-in";
            }
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    // Real-world check: warn if marking an occupied table directly as Available while active kitchen orders exist
                    if (_initialStatus == "occupied" && _selectedStatus == "available")
                    {
                        using (SqlCommand chkOrd = new SqlCommand(
                        "SELECT COUNT(*) FROM dbo.orders WHERE table_id = @id AND LOWER(status) IN ('new', 'preparing', 'ready')", conn))
                        {
                            chkOrd.Parameters.AddWithValue("@id", _tableId);
                            int activeOrders = Convert.ToInt32(chkOrd.ExecuteScalar());
                            if (activeOrders > 0)
                            {
                                MessageBox.Show(
                                "This table still has active orders in the kitchen.\nPlease mark it as 'Cleaning' after guests leave, or transfer the table first.",
                                "Active Orders Found",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                                return;
                            }
                        }
                    }
                    string sql = (_selectedStatus == "available" || _selectedStatus == "cleaning")
                    ? "UPDATE dbo.dining_tables SET seats = @seats, status = @st, guest_name = NULL, waiter_id = NULL WHERE id = @id"
                    : "UPDATE dbo.dining_tables SET seats = @seats, status = @st, guest_name = @guest WHERE id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@seats", seats);
                        cmd.Parameters.AddWithValue("@st", _selectedStatus);
                        cmd.Parameters.AddWithValue("@id", _tableId);
                        if (_selectedStatus == "occupied" || _selectedStatus == "reserved")
                            cmd.Parameters.AddWithValue("@guest", guest);
                        cmd.ExecuteNonQuery();
                    }
                }
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating table: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}