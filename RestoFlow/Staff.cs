using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class Staff : UserControl
    {
        public Staff()
        {
            InitializeComponent();
            this.Load += Staff_Load;
            ThemeHelper.ApplyGlobalGlassTheme(this);

            txtSearchStaff.TextChanged += (s, e) => LoadStaffList();
            cmbRoleFilter.SelectedIndexChanged += (s, e) => LoadStaffList();

            btnAddStaff.Click += (s, e) =>
            {
                using (frmAddStaff modal = new frmAddStaff())
                {
                    if (modal.ShowDialog() == DialogResult.OK)
                    {
                        LoadStaffKPIs();
                        LoadStaffList();
                    }
                }
            };

            StyleStaffGrid();
            dgvStaff.CellPainting += dgvStaff_CellPainting;
            dgvStaff.CellContentClick += dgvStaff_CellContentClick;
        }

        private void StyleStaffGrid()
        {
            dgvStaff.AllowUserToAddRows = false;
            dgvStaff.AllowUserToDeleteRows = false;
            dgvStaff.ReadOnly = true;
            dgvStaff.RowHeadersVisible = false;
            dgvStaff.BorderStyle = BorderStyle.None;
            dgvStaff.BackgroundColor = Color.White;
            dgvStaff.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgvStaff.GridColor = Color.FromArgb(240, 238, 235);
            dgvStaff.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvStaff.MultiSelect = false;
            dgvStaff.RowTemplate.Height = 52;
            dgvStaff.EnableHeadersVisualStyles = false;
            dgvStaff.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dgvStaff.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgvStaff.ColumnHeadersHeight = 40;
            dgvStaff.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(250, 248, 246);
            dgvStaff.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(115, 110, 105);
            dgvStaff.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            dgvStaff.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(250, 248, 246);

            dgvStaff.DefaultCellStyle.BackColor = Color.White;
            dgvStaff.DefaultCellStyle.ForeColor = Color.FromArgb(40, 38, 36);
            dgvStaff.DefaultCellStyle.Font = new Font("Segoe UI", 9.5F);
            dgvStaff.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 247, 237);
            dgvStaff.DefaultCellStyle.SelectionForeColor = Color.FromArgb(40, 38, 36);
        }

        private void Staff_Load(object sender, EventArgs e)
        {
            cmbRoleFilter.Items.Clear();
            cmbRoleFilter.Items.AddRange(new object[] { "All roles", "Cashier", "Waiter", "Chef" });
            cmbRoleFilter.SelectedIndex = 0;

            SetupColumnsIfNeeded();
            LoadStaffKPIs();
            LoadStaffList();
            CardHoverHelper.AttachKpiCard(pnlTotalStaff, Color.FromArgb(251, 146, 60));     // Soft Orange
            CardHoverHelper.AttachKpiCard(pnlOnDuty, Color.FromArgb(251, 113, 133));          // Soft Rose
            CardHoverHelper.AttachKpiCard(pnlOnLeave, Color.FromArgb(52, 211, 153));          // Soft Mint Green
            CardHoverHelper.AttachKpiCard(pnlOffToday, Color.FromArgb(96, 165, 250));
        }

        private void SetupColumnsIfNeeded()
        {
            if (dgvStaff.Columns.Count == 0)
            {
                dgvStaff.Columns.Add("colName", "STAFF");
                dgvStaff.Columns.Add("colUsername", "USERNAME");
                dgvStaff.Columns.Add("colRole", "ROLE");
                dgvStaff.Columns.Add("colShift", "SHIFT");
                dgvStaff.Columns.Add("colContact", "CONTACT");
                dgvStaff.Columns.Add("colStatus", "STATUS");

                dgvStaff.Columns["colName"].FillWeight = 115;
                dgvStaff.Columns["colUsername"].FillWeight = 85;
                dgvStaff.Columns["colRole"].FillWeight = 65;
                dgvStaff.Columns["colShift"].FillWeight = 85;
                dgvStaff.Columns["colContact"].FillWeight = 85;
                dgvStaff.Columns["colStatus"].FillWeight = 75;

                DataGridViewLinkColumn btnEdit = new DataGridViewLinkColumn
                {
                    Name = "colEdit",
                    HeaderText = "ACTIONS",
                    Text = "Edit",
                    UseColumnTextForLinkValue = true,
                    LinkBehavior = LinkBehavior.NeverUnderline,
                    LinkColor = Color.FromArgb(234, 88, 12),
                    ActiveLinkColor = Color.FromArgb(194, 65, 12),
                    FillWeight = 40
                };
                DataGridViewLinkColumn btnDel = new DataGridViewLinkColumn
                {
                    Name = "colDelete",
                    HeaderText = "",
                    Text = "Remove",
                    UseColumnTextForLinkValue = true,
                    LinkBehavior = LinkBehavior.NeverUnderline,
                    LinkColor = Color.FromArgb(220, 38, 38),
                    ActiveLinkColor = Color.FromArgb(185, 28, 28),
                    FillWeight = 50
                };
                dgvStaff.Columns.Add(btnEdit);
                dgvStaff.Columns.Add(btnDel);
            }
        }

        public void LoadStaffKPIs()
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT 
                            COUNT(id) AS total_staff,
                            SUM(CASE WHEN status = 'On duty' THEN 1 ELSE 0 END) AS on_duty,
                            SUM(CASE WHEN status = 'Off today' THEN 1 ELSE 0 END) AS off_duty,
                            SUM(CASE WHEN status = 'On leave' THEN 1 ELSE 0 END) AS on_leave
                        FROM users
                        WHERE LOWER(role) IN ('cashier', 'waiter', 'chef')";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            AnimateNumber(lblTotalStaff, r["total_staff"] != DBNull.Value ? Convert.ToInt32(r["total_staff"]) : 0);
                            AnimateNumber(lblOnDutyCount, r["on_duty"] != DBNull.Value ? Convert.ToInt32(r["on_duty"]) : 0);
                            AnimateNumber(lblOffTodayCount, r["off_duty"] != DBNull.Value ? Convert.ToInt32(r["off_duty"]) : 0);
                            AnimateNumber(lblOnLeaveCount, r["on_leave"] != DBNull.Value ? Convert.ToInt32(r["on_leave"]) : 0);
                        }
                    }
                }
            }
            catch { }
        }

        public void LoadStaffList()
        {
            SetupColumnsIfNeeded();
            dgvStaff.Rows.Clear();

            string search = txtSearchStaff.Text.Trim();
            string roleFilter = cmbRoleFilter.SelectedItem?.ToString() ?? "All roles";

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT id, full_name, ISNULL(NULLIF(username, ''), '—') AS username, role, 
                               ISNULL(NULLIF(shift, ''), '—') AS shift, 
                               ISNULL(NULLIF(contact_number, ''), '—') AS contact, 
                               ISNULL(status, 'On duty') AS status
                        FROM users
                        WHERE LOWER(role) IN ('cashier', 'waiter', 'chef')
                          AND (@search = '' OR full_name LIKE '%' + @search + '%' OR role LIKE '%' + @search + '%' OR ISNULL(username, '') LIKE '%' + @search + '%')
                          AND (@role = 'All roles' OR LOWER(role) = LOWER(@role))
                        ORDER BY full_name ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@search", search);
                        cmd.Parameters.AddWithValue("@role", roleFilter);

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                int rowIdx = dgvStaff.Rows.Add(
                                    r["full_name"].ToString(),
                                    r["username"].ToString(),
                                    r["role"].ToString(),
                                    r["shift"].ToString(),
                                    r["contact"].ToString(),
                                    r["status"].ToString()
                                );
                                dgvStaff.Rows[rowIdx].Tag = Convert.ToInt32(r["id"]);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading staff: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvStaff_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            string colName = dgvStaff.Columns[e.ColumnIndex].Name;

            if (colName == "colName" && e.Value != null)
            {
                e.PaintBackground(e.CellBounds, true);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                string name = e.Value.ToString();
                string initial = !string.IsNullOrWhiteSpace(name) ? name.Substring(0, 1).ToUpper() : "?";
                int circleSize = 30;
                int cx = e.CellBounds.X + 12;
                int cy = e.CellBounds.Y + (e.CellBounds.Height - circleSize) / 2;
                Rectangle circleRect = new Rectangle(cx, cy, circleSize, circleSize);
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(255, 237, 213)))
                using (SolidBrush txtBrush = new SolidBrush(Color.FromArgb(194, 65, 12)))
                using (Font initFont = new Font("Segoe UI", 9F, FontStyle.Bold))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    e.Graphics.FillEllipse(bgBrush, circleRect);
                    e.Graphics.DrawString(initial, initFont, txtBrush, circleRect, sf);
                }
                Rectangle textRect = new Rectangle(cx + circleSize + 10, e.CellBounds.Y, e.CellBounds.Width - (circleSize + 26), e.CellBounds.Height);
                TextRenderer.DrawText(e.Graphics, name, new Font("Segoe UI", 9.5F, FontStyle.Bold), textRect, Color.FromArgb(30, 28, 26),
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                e.Handled = true;
            }
            else if (colName == "colStatus" && e.Value != null)
            {
                e.PaintBackground(e.CellBounds, true);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                string status = e.Value.ToString();
                Color pillBg = Color.FromArgb(220, 252, 231);
                Color pillFg = Color.FromArgb(22, 101, 52);
                if (status.Equals("On leave", StringComparison.OrdinalIgnoreCase))
                {
                    pillBg = Color.FromArgb(254, 243, 199);
                    pillFg = Color.FromArgb(146, 64, 14);
                }
                else if (status.Equals("Off today", StringComparison.OrdinalIgnoreCase))
                {
                    pillBg = Color.FromArgb(241, 245, 249);
                    pillFg = Color.FromArgb(71, 85, 105);
                }
                int pillW = 74;
                int pillH = 24;
                int px = e.CellBounds.X + 8;
                int py = e.CellBounds.Y + (e.CellBounds.Height - pillH) / 2;
                Rectangle pillRect = new Rectangle(px, py, pillW, pillH);
                using (GraphicsPath path = new GraphicsPath())
                {
                    int r = 12;
                    path.AddArc(pillRect.X, pillRect.Y, r, r, 180, 90);
                    path.AddArc(pillRect.Right - r, pillRect.Y, r, r, 270, 90);
                    path.AddArc(pillRect.Right - r, pillRect.Bottom - r, r, r, 0, 90);
                    path.AddArc(pillRect.X, pillRect.Bottom - r, r, r, 90, 90);
                    path.CloseAllFigures();
                    using (SolidBrush b = new SolidBrush(pillBg))
                        e.Graphics.FillPath(b, path);
                }
                TextRenderer.DrawText(e.Graphics, status, new Font("Segoe UI", 8F, FontStyle.Bold), pillRect, pillFg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                e.Handled = true;
            }
        }

        private void dgvStaff_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            int userId = Convert.ToInt32(dgvStaff.Rows[e.RowIndex].Tag);
            string colName = dgvStaff.Columns[e.ColumnIndex].Name;
            if (colName == "colEdit")
            {
                using (frmAddStaff modal = new frmAddStaff(userId))
                {
                    if (modal.ShowDialog() == DialogResult.OK)
                    {
                        LoadStaffKPIs();
                        LoadStaffList();
                    }
                }
            }
            else if (colName == "colDelete")
            {
                string staffName = dgvStaff.Rows[e.RowIndex].Cells[0].Value.ToString();
                if (MessageBox.Show($"Remove '{staffName}' from staff?", "Confirm Remove", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = AppSession.Instance.CreateConnection())
                        {
                            conn.Open();
                            new SqlCommand($"UPDATE orders SET waiter_id = NULL WHERE waiter_id = {userId}", conn).ExecuteNonQuery();
                            new SqlCommand($"UPDATE orders SET cashier_id = NULL WHERE cashier_id = {userId}", conn).ExecuteNonQuery();
                            new SqlCommand($"UPDATE dining_tables SET waiter_id = NULL WHERE waiter_id = {userId}", conn).ExecuteNonQuery();
                            new SqlCommand($"DELETE FROM users WHERE id = {userId}", conn).ExecuteNonQuery();
                        }
                        LoadStaffKPIs();
                        LoadStaffList();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Cannot remove staff member: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void AnimateNumber(Label lbl, int targetValue)
        {
            if (targetValue == 0) { lbl.Text = "0"; return; }
            int steps = 20, currentStep = 0;
            Timer t = new Timer { Interval = 16 };
            t.Tick += (s, e) =>
            {
                currentStep++;
                double progress = 1.0 - Math.Pow(1.0 - ((double)currentStep / steps), 3);
                if (currentStep >= steps) { lbl.Text = targetValue.ToString(); t.Stop(); t.Dispose(); }
                else lbl.Text = Math.Round(targetValue * progress).ToString();
            };
            t.Start();
        }
    }
}
