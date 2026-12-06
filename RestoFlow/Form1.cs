using Guna.UI2.WinForms;
using System;
using System.Collections.Generic;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class Form1 : Form
    {
        private Button currentActiveButton;

        private int _currentUserId;
        private string _currentUserName = "Admin";
        private string _currentUserRole = "Admin";
        private Timer _liveTimer;
        private int _notifTickCount = 0;

        // Sidebar bottom user profile footer controls
        private Panel _pnlSidebarFooter;
        private Label _lblFooterAvatar;
        private Label _lblFooterName;
        private Label _lblFooterRole;

        // Cache views so switching tabs is 100% instant (0ms delay)
        private readonly Dictionary<string, Control> _viewCache = new Dictionary<string, Control>();

        private delegate Control ViewFactory();
        private delegate void ViewRefresh(Control view);

        private Color sidebarDark = Color.FromArgb(30, 21, 14);
        private Color activeOrange = Color.FromArgb(245, 138, 40);
        private Color defaultText = Color.FromArgb(190, 190, 190);

        public Form1()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            this.WindowState = FormWindowState.Maximized;
            btnAcc.Visible = false;
            pnlNotifDropdown.Visible = false;

            BuildSidebarFooter();
            SetupSidebarTheme();
            SetupHeaderAndNotifications();

            panel1.Resize += (s, e) => PositionSidebarBottom();
        }

        public Form1(int userId, string fullName, string role) : this()
        {
            _currentUserId = userId;
            _currentUserName = fullName;
            _currentUserRole = role;

            ApplyRolePermissions(fullName, role);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SetupSidebarTheme();
            currentActiveButton = null;
            btnDashboard.PerformClick();
        }

        private Bitmap CreateLogoutIcon(Color iconColor)
        {
            Bitmap bmp = new Bitmap(18, 18);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(iconColor, 1.7F))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;

                    g.DrawLines(p, new PointF[]
                    {
                        new PointF(8.5f, 3.0f),
                        new PointF(3.5f, 3.0f),
                        new PointF(3.5f, 15.0f),
                        new PointF(8.5f, 15.0f)
                    });

                    g.DrawLine(p, 7.5f, 9.0f, 15.0f, 9.0f);
                    g.DrawLines(p, new PointF[]
                    {
                        new PointF(12.0f, 6.0f),
                        new PointF(15.0f, 9.0f),
                        new PointF(12.0f, 12.0f)
                    });
                }
            }
            return bmp;
        }

        private void BuildSidebarFooter()
        {
            if (_pnlSidebarFooter != null) return;

            _pnlSidebarFooter = new Panel
            {
                Height = 66,
                Width = 152,
                Left = 6,
                BackColor = sidebarDark
            };

            Panel topLine = new Panel
            {
                Height = 1,
                Width = 144,
                Location = new Point(4, 0),
                BackColor = Color.FromArgb(52, 40, 30)
            };

            _lblFooterAvatar = new Label
            {
                Text = "A",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(56, 44, 34),
                Size = new Size(34, 34),
                Location = new Point(6, 16),
                TextAlign = ContentAlignment.MiddleCenter
            };
            ApplyRoundedCorners(_lblFooterAvatar, 17);

            _lblFooterName = new Label
            {
                Text = "Admin",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = sidebarDark,
                Location = new Point(46, 12),
                Size = new Size(102, 20),
                AutoEllipsis = true
            };

            _lblFooterRole = new Label
            {
                Text = "Admin",
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(165, 155, 145),
                BackColor = sidebarDark,
                Location = new Point(46, 33),
                Size = new Size(102, 18),
                AutoEllipsis = true
            };

            _pnlSidebarFooter.Controls.Add(topLine);
            _pnlSidebarFooter.Controls.Add(_lblFooterAvatar);
            _pnlSidebarFooter.Controls.Add(_lblFooterName);
            _pnlSidebarFooter.Controls.Add(_lblFooterRole);
            panel1.Controls.Add(_pnlSidebarFooter);
        }

        private void PositionSidebarBottom()
        {
            if (btnLogout == null || _pnlSidebarFooter == null) return;

            int bottomMargin = 16;
            btnLogout.Left = 6;
            btnLogout.Width = 152;
            btnLogout.Height = 38;
            btnLogout.Top = Math.Max(320, panel1.ClientSize.Height - btnLogout.Height - bottomMargin);
            ApplyRoundedCorners(btnLogout, 18);

            _pnlSidebarFooter.Left = 6;
            _pnlSidebarFooter.Width = 152;
            _pnlSidebarFooter.Top = btnLogout.Top - _pnlSidebarFooter.Height - 4;

            bool isAdmin = _currentUserRole.Trim().Equals("Admin", StringComparison.OrdinalIgnoreCase);
            string displayName = isAdmin ? "Admin" : (string.IsNullOrWhiteSpace(_currentUserName) ? "Staff" : _currentUserName);
            string trimmedRole = _currentUserRole?.Trim() ?? "";
            string displayRole = string.IsNullOrWhiteSpace(trimmedRole)
                ? "Staff"
                : trimmedRole.Substring(0, 1).ToUpper() + trimmedRole.Substring(1).ToLower();

            _lblFooterAvatar.Text = isAdmin ? "A" : displayName.Substring(0, 1).ToUpper();
            _lblFooterName.Text = displayName;
            _lblFooterRole.Text = displayRole;
        }

        private void SetupSidebarTheme()
        {
            panel1.SuspendLayout();
            panel1.BackColor = sidebarDark;

            if (btnTH != null) btnTH.Text = "Transaction History";
            if (btnReports != null) btnReports.Text = "Sales Report";

            Button[] navBtns = { btnDashboard, btnMenu, btnTables, btnPOS, btnKitchen, btnTH, btnStaff, btnInventory, btnReports, btnSettings };
            int nextY = btnDashboard.Top;
            int spacing = 46;

            foreach (Button btn in navBtns)
            {
                if (btn == null || !btn.Visible) continue;

                btn.Top = nextY;
                nextY += spacing;
                btn.Width = 152;
                btn.Height = 38;
                btn.Font = new Font("Segoe UI", 9.5F, btn == currentActiveButton ? FontStyle.Bold : FontStyle.Regular);

                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.BorderColor = sidebarDark;
                btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 32, 22);
                btn.BackColor = (btn == currentActiveButton) ? activeOrange : sidebarDark;
                btn.ForeColor = (btn == currentActiveButton) ? Color.White : defaultText;
                btn.TextAlign = ContentAlignment.MiddleLeft;
                btn.Padding = new Padding(10, 0, 0, 0);
                btn.Cursor = Cursors.Hand;

                ApplyRoundedCorners(btn, 18);
            }

            if (btnLogout != null)
            {
                btnLogout.Text = "  Log out";
                btnLogout.FlatStyle = FlatStyle.Flat;
                btnLogout.FlatAppearance.BorderSize = 0;
                btnLogout.FlatAppearance.BorderColor = sidebarDark;
                btnLogout.FlatAppearance.MouseOverBackColor = Color.FromArgb(65, 28, 24);
                btnLogout.BackColor = sidebarDark;
                btnLogout.ForeColor = defaultText;
                btnLogout.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
                btnLogout.Image = CreateLogoutIcon(defaultText);
                btnLogout.ImageAlign = ContentAlignment.MiddleLeft;
                btnLogout.TextImageRelation = TextImageRelation.ImageBeforeText;
                btnLogout.TextAlign = ContentAlignment.MiddleLeft;
                btnLogout.Padding = new Padding(12, 0, 0, 0);
                btnLogout.Cursor = Cursors.Hand;

                btnLogout.MouseEnter -= BtnLogout_MouseEnter;
                btnLogout.MouseLeave -= BtnLogout_MouseLeave;
                btnLogout.MouseEnter += BtnLogout_MouseEnter;
                btnLogout.MouseLeave += BtnLogout_MouseLeave;
            }

            PositionSidebarBottom();
            panel1.ResumeLayout();
        }

        private void BtnLogout_MouseEnter(object sender, EventArgs e)
        {
            btnLogout.ForeColor = Color.White;
            btnLogout.Image?.Dispose();
            btnLogout.Image = CreateLogoutIcon(Color.White);
        }

        private void BtnLogout_MouseLeave(object sender, EventArgs e)
        {
            btnLogout.ForeColor = defaultText;
            btnLogout.Image?.Dispose();
            btnLogout.Image = CreateLogoutIcon(defaultText);
        }

        private void SetupHeaderAndNotifications()
        {
            if (pnlNotifDropdown.Parent != this)
            {
                this.Controls.Add(pnlNotifDropdown);
            }
            pnlNotifDropdown.BorderThickness = 1;
            pnlNotifDropdown.BorderColor = Color.FromArgb(220, 216, 212);
            pnlNotifDropdown.BorderRadius = 16;
            pnlNotifDropdown.FillColor = Color.White;
            pnlNotifDropdown.Size = new Size(320, 210);
            pnlNotifDropdown.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            ApplyRoundedCorners(pnlNotifDropdown, 16);

            if (!pnlNotifDropdown.Controls.ContainsKey("pnlNotifScrollBox"))
            {
                Panel pnlScroll = new Panel
                {
                    Name = "pnlNotifScrollBox",
                    Location = new Point(16, 62),
                    Size = new Size(288, 102),
                    AutoScroll = true,
                    BackColor = Color.White
                };

                lblNotifBody.Parent = pnlScroll;
                lblNotifBody.Location = new Point(2, 2);
                lblNotifBody.AutoSize = true;
                lblNotifBody.MaximumSize = new Size(262, 0);

                pnlNotifDropdown.Controls.Add(pnlScroll);

                lblOpenInventory.Location = new Point(18, 174);
                lblOpenInventory.BringToFront();
            }

            pnlNotifDot.Size = new Size(18, 18);
            pnlNotifDot.BorderRadius = 9;
            pnlNotifDot.FillColor = Color.FromArgb(220, 38, 38);
            pnlNotifDot.Location = new Point(btnNotifications.Right - 13, btnNotifications.Top - 4);
            pnlNotifDot.Paint -= PnlNotifDot_Paint;
            pnlNotifDot.Paint += PnlNotifDot_Paint;
            UpdateLiveHeader();
            CheckSystemNotifications();
            _liveTimer = new Timer { Interval = 1000 };
            _liveTimer.Tick += (s, e) =>
            {
                UpdateLiveHeader();
                _notifTickCount++;
                if (_notifTickCount >= 15)
                {
                    _notifTickCount = 0;
                    CheckSystemNotifications();
                }
            };
            _liveTimer.Start();
            lblOpenInventory.Cursor = Cursors.Hand;
            lblOpenInventory.MouseEnter += (s, e) => lblOpenInventory.Font = new Font(lblOpenInventory.Font, FontStyle.Bold | FontStyle.Underline);
            lblOpenInventory.MouseLeave += (s, e) => lblOpenInventory.Font = new Font(lblOpenInventory.Font, FontStyle.Bold);
            lblOpenInventory.Click += (s, e) =>
            {
                pnlNotifDropdown.Visible = false;
                btnInventory.PerformClick();
            };
        }

        private void ApplyRolePermissions(string fullName, string role)
        {
            string r = role.Trim().ToLower();
            bool isAdmin = (r == "admin" || r == "manager");
            bool isCashier = (r == "cashier");
            bool isChef = (r == "chef");
            bool isWaiter = (r == "waiter");

            lblUserInitial.Text = isAdmin ? "A" : (!string.IsNullOrWhiteSpace(fullName) ? fullName.Substring(0, 1).ToUpper() : "S");
            lblHeaderUserName.AutoSize = true;
            lblHeaderUserName.Text = isAdmin ? "Admin" : fullName;

            // Auto-expand top-right user pill & shift date/bell left so long names never clip
            Control userPill = lblHeaderUserName.Parent;
            if (userPill != null && userPill != this)
            {
                int rightEdge = userPill.Right;
                int neededW = lblHeaderUserName.Left + lblHeaderUserName.PreferredWidth + 18;
                if (neededW > userPill.Width)
                {
                    int delta = neededW - userPill.Width;
                    userPill.Width = neededW;
                    userPill.Left = rightEdge - neededW;

                    Control datePill = lblLiveDate?.Parent;
                    if (datePill != null && datePill != userPill && datePill != this)
                    {
                        datePill.Left -= delta;
                    }
                    if (btnNotifications != null)
                    {
                        btnNotifications.Left -= delta;
                    }
                    if (pnlNotifDot != null)
                    {
                        pnlNotifDot.Left -= delta;
                    }
                }
            }

            // Admin-only modules
            btnMenu.Visible = isAdmin;
            btnTH.Visible = isAdmin;
            btnAcc.Visible = false;
            btnStaff.Visible = isAdmin;
            btnInventory.Visible = isAdmin;
            btnReports.Visible = isAdmin;
            btnSettings.Visible = isAdmin;
            lblOpenInventory.Visible = isAdmin;

            // Role-specific operational modules
            btnDashboard.Visible = true;
            btnTables.Visible = isAdmin || isCashier || isWaiter || (!isChef);
            btnPOS.Visible = isAdmin || isCashier || (!isChef && !isWaiter);
            btnKitchen.Visible = isAdmin || isChef || isWaiter || (!isCashier);

            SetupSidebarTheme();
        }

        private void UpdateLiveHeader()
        {
            lblLiveDate.Text = DateTime.Now.ToString("ddd, MMM dd, yyyy · hh:mm:ss tt");
        }
        public async void CheckSystemNotifications()
        {
            var result = await Task.Run(() =>
            {
                StringBuilder sb = new StringBuilder();
                int alertCount = 0;
                try
                {
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        string sqlIng = @"
SELECT name, stock_qty, reorder_level, unit
FROM ingredients
WHERE stock_qty <= reorder_level
ORDER BY stock_qty ASC";
                        using (SqlCommand cmd = new SqlCommand(sqlIng, conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                alertCount++;
                                decimal qty = Convert.ToDecimal(r["stock_qty"]);
                                string tag = qty <= 0 ? "Out Of Stock" : "Low Stock";
                                sb.AppendLine($"• [Inventory] {r["name"]} — {qty:0.##} {r["unit"]} left ({tag})");
                            }
                        }
                        string menuStockCol = Convert.ToString(new SqlCommand(@"
SELECT TOP 1 name FROM sys.columns
WHERE object_id = OBJECT_ID('dbo.menu_items')
AND name IN ('stock', 'stock_qty', 'quantity', 'available_stock')", conn).ExecuteScalar());
                        if (!string.IsNullOrEmpty(menuStockCol))
                        {
                            string sqlMenu = $@"
SELECT name, ISNULL([{menuStockCol}], 0) AS stk
FROM menu_items
WHERE ISNULL([{menuStockCol}], 0) <= 5
ORDER BY stk ASC";
                            using (SqlCommand cmdM = new SqlCommand(sqlMenu, conn))
                            using (SqlDataReader rm = cmdM.ExecuteReader())
                            {
                                while (rm.Read())
                                {
                                    alertCount++;
                                    int stk = Convert.ToInt32(rm["stk"]);
                                    string tag = stk <= 0 ? "Sold Out" : "Low Stock";
                                    sb.AppendLine($"• [Menu] {rm["name"]} — {stk} left ({tag})");
                                }
                            }
                        }
                    }
                }
                catch { }
                return (alertCount, sb.ToString());
            });
            if (this.IsDisposed) return;
            pnlNotifDot.Tag = result.alertCount;
            pnlNotifDot.Invalidate();
            if (result.alertCount == 0)
            {
                pnlNotifDot.Visible = false;
                lblNotifBody.Text = "All stocks are healthy.";
                lblNotifBody.ForeColor = Color.Gray;
            }
            else
            {
                pnlNotifDot.Visible = true;
                pnlNotifDot.BringToFront();
                lblNotifBody.Text = result.Item2;
                lblNotifBody.ForeColor = Color.FromArgb(185, 28, 28);
            }
        }
        private void PnlNotifDot_Paint(object sender, PaintEventArgs e)
        {
            if (pnlNotifDot.Tag is int count && count > 0)
            {
                string txt = count > 9 ? "9+" : count.ToString();
                using (Font f = new Font("Segoe UI", 7.5F, FontStyle.Bold))
                {
                    TextRenderer.DrawText(e.Graphics, txt, f, pnlNotifDot.ClientRectangle, Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            }
        }
        private void ActivateButton(object btnSender)
        {
            if (!(btnSender is Button btnToActivate)) return;
            if (currentActiveButton != btnToActivate)
            {
                panel1.SuspendLayout();
                if (currentActiveButton != null)
                {
                    currentActiveButton.BackColor = sidebarDark;
                    currentActiveButton.ForeColor = defaultText;
                    currentActiveButton.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
                }
                currentActiveButton = btnToActivate;
                currentActiveButton.BackColor = activeOrange;
                currentActiveButton.ForeColor = Color.White;
                currentActiveButton.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
                panel1.ResumeLayout();
            }
        }
        private void ApplyRoundedCorners(Control ctrl, int radius)
        {
            if (ctrl == null || ctrl.Width <= 4 || ctrl.Height <= 4) return;
            int r = Math.Min(radius, Math.Min(ctrl.Width / 2, ctrl.Height / 2));
            if (r < 2) return;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(0, 0, r, r, 180, 90);
                path.AddArc(ctrl.Width - r, 0, r, r, 270, 90);
                path.AddArc(ctrl.Width - r, ctrl.Height - r, r, r, 0, 90);
                path.AddArc(0, ctrl.Height - r, r, r, 90, 90);
                path.CloseAllFigures();
                ctrl.Region?.Dispose();
                ctrl.Region = new Region(path);
            }
        }
        private void MakeEverythingRounded(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (Equals(c.Tag, "KpiAttached")) continue;
                if (c is Guna2Panel gp && gp.Dock != DockStyle.Fill)
                {
                    gp.BorderRadius = 16;
                }
                else if (c is FlowLayoutPanel || c is DataGridView)
                {
                    ApplyRoundedCorners(c, 16);
                }
                if (c.HasChildren) MakeEverythingRounded(c);
            }
        }
        private void ShowCachedView(string key, ViewFactory factory, ViewRefresh onShow = null)
        {
            pnlNotifDropdown.Visible = false;
            contentPanel.SuspendLayout();
            foreach (Control c in contentPanel.Controls)
            {
                if (c != pnlNotifDropdown) c.Visible = false;
            }
            if (!_viewCache.TryGetValue(key, out Control view) || view.IsDisposed)
            {
                view = factory();
                view.SuspendLayout();
                if (view is Form frm)
                {
                    frm.TopLevel = false;
                    frm.FormBorderStyle = FormBorderStyle.None;
                }
                int maxRight = 0;
                int maxBottom = 0;
                foreach (Control child in view.Controls)
                {
                    if (child.Visible)
                    {
                        if (child.Right > maxRight) maxRight = child.Right;
                        if (child.Bottom > maxBottom) maxBottom = child.Bottom;
                    }
                }
                int targetWidth = contentPanel.ClientSize.Width;
                int targetHeight = contentPanel.ClientSize.Height;
                if (maxRight > 100 && targetWidth > 100)
                {
                    float ratioX = (float)targetWidth / (maxRight + 24);
                    if (Math.Abs(ratioX - 1.0f) > 0.01f)
                    {
                        view.Scale(new SizeF(ratioX, 1.0f));
                    }
                }
                view.Dock = DockStyle.None;
                view.Location = new Point(0, 0);
                view.Width = targetWidth;
                view.Height = Math.Max(targetHeight, maxBottom + 24);
                foreach (Control c in view.Controls)
                {
                    if (c is FlowLayoutPanel flp && flp.Top > 120 && flp.Name != "flpTableContainer")
                    {
                        flp.Width = view.ClientSize.Width - flp.Left - 24;
                        flp.Height = Math.Max(flp.Height, view.ClientSize.Height - flp.Top - 16);
                    }
                }
                MakeEverythingRounded(view);
                view.ResumeLayout(false);
                _viewCache[key] = view;
                contentPanel.Controls.Add(view);
                if (view is Form f) f.Show();
            }
            else
            {
                onShow?.Invoke(view);
            }
            contentPanel.BackColor = view.BackColor;
            contentPanel.AutoScroll = true;
            view.Visible = true;
            view.BringToFront();
            btnNotifications.Parent?.BringToFront();
            pnlNotifDropdown.BringToFront();
            contentPanel.ResumeLayout(true);
        }
        public void ShowView(Control view)
        {
            ShowCachedView(view.GetType().FullName, () => view);
        }
        private void btnDashboard_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            bool isAdmin = _currentUserRole.Trim().Equals("Admin", StringComparison.OrdinalIgnoreCase);
            if (isAdmin)
            {
                ShowCachedView("AdminDashboard", () => new Dashboard());
                lblHeaderTitle.Text = "Dashboard";
                lblHeaderDesc.Text = "Monitor sales, analytics, and overall restaurant performance today.";
            }
            else
            {
                ShowCachedView("StaffDashboard", () => new StaffDashboard(_currentUserName),
                v => (v as StaffDashboard)?.LoadStaffStationData());
                lblHeaderTitle.Text = "Dashboard";
                lblHeaderDesc.Text = "Live floor operations, tickets, and quick order entry.";
            }
        }
        private void btnMenu_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            ShowCachedView("Menu", () => new Menu());
            lblHeaderTitle.Text = "Main Menu";
            lblHeaderDesc.Text = "Manage your food items, prices, and configure restaurant menus.";
        }
        private void btnTables_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            bool isAdmin = _currentUserRole.Trim().Equals("Admin", StringComparison.OrdinalIgnoreCase);
            ShowCachedView("Tables", () => new TableManagement(isAdmin), v =>
            {
                if (v is TableManagement tm) { tm.LoadTables(); tm.LoadReservations(); }
            });
            lblHeaderTitle.Text = "Tables";
            lblHeaderDesc.Text = "Monitor dining areas, table seating capacity, and current occupancy status.";
        }
        private void btnPOS_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            ShowCachedView("POS", () => new PointofSale());
            lblHeaderTitle.Text = "Point of Sale";
            lblHeaderDesc.Text = "Process customer orders, billings, and take transactions efficiently.";
        }
        private void btnKitchen_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            ShowCachedView("Kitchen", () => new Kitchen());
            lblHeaderTitle.Text = "Kitchen";
            lblHeaderDesc.Text = "Track ongoing food preparation, orders queue, and ticket status.";
        }
        private void btnTH_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            ShowCachedView("TransactionHistory", () => new ucTransaction());
            lblHeaderTitle.Text = "Transaction History";
            lblHeaderDesc.Text = "Review all restaurant payment activity";
        }
        private void btnStaff_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            ShowCachedView("Staff", () => new Staff(), v =>
            {
                if (v is Staff st) { st.LoadStaffKPIs(); st.LoadStaffList(); }
            });
            lblHeaderTitle.Text = "Staff";
            lblHeaderDesc.Text = "Manage system access, active employees, roles, and user accounts.";
        }
        private void btnInventory_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            ShowCachedView("Inventory", () => new ucInventory());
            lblHeaderTitle.Text = "Inventory";
            lblHeaderDesc.Text = "Track ingredients and restocking needs";
        }
        private void btnSettings_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            ShowCachedView("Settings", () =>
            {
                Settings settingsView = new Settings();
                settingsView.SetLoggedInUser(_currentUserName, _currentUserRole);
                return settingsView;
            });
            lblHeaderTitle.Text = "Settings";
            lblHeaderDesc.Text = "Configure system preferences, themes, store details, and printer links.";
        }
        private void btnLogout_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Are you sure you want to log out?", "Confirm Logout", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                _liveTimer?.Stop();
                LoginPage login = new LoginPage();
                login.FormClosed += (s, args) => this.Close();
                this.Hide();
                login.Show();
            }
        }
        private void btnReports_Click(object sender, EventArgs e)
        {
            ActivateButton(sender);
            ShowCachedView("Reports", () => new salesReport());
            lblHeaderTitle.Text = "Reports";
            lblHeaderDesc.Text = "Generate comprehensive business statements, profit summaries, and audit logs.";
        }
        private void btnNotifications_Click(object sender, EventArgs e)
        {
            pnlNotifDropdown.Visible = !pnlNotifDropdown.Visible;
            if (pnlNotifDropdown.Visible)
            {
                Point bellScreenPos = btnNotifications.PointToScreen(Point.Empty);
                Point bellFormPos = this.PointToClient(bellScreenPos);
                pnlNotifDropdown.Location = new Point(bellFormPos.X + btnNotifications.Width - pnlNotifDropdown.Width + 20, bellFormPos.Y + btnNotifications.Height + 8);
                CheckSystemNotifications();
                pnlNotifDropdown.BringToFront();
            }
        }
        private void Form1_Load(object sender, EventArgs e)
        {
        }
    }
}