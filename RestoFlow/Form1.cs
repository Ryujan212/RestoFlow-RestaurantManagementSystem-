using Guna.UI2.WinForms;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Speech.Synthesis;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class Form1 : Form
    {
        private Button currentActiveButton;
        private Button hoveredSidebarButton;
        private int _currentUserId;
        private string _currentUserName = "Store Owner";
        private System.Windows.Forms.Timer _liveTimer;
        private System.Windows.Forms.Timer _notifRefreshTimer;
        private float _dateMarqueeX = 0f;
        private string _dateMarqueeText = "";
        private int _cachedMarqueeWidth = 360;
        private int _lastMarqueeSecond = -1;
        private bool _skipFirstHeaderSpeech = true;
        private bool _isClosing = false;

        private System.Windows.Forms.Timer _smoothScrollTimer;
        private int _targetScrollY = 0;

        private SpeechSynthesizer _headerVoice;

        private readonly HashSet<string> _spokenModules = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private readonly Font _navRegularFont = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        private readonly Font _navBoldFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        private Bitmap _logoutIconDefault;
        private Bitmap _logoutIconHover;
        private Bitmap _bellIconOriginal;
        private Bitmap _bellIconDark;

        private Panel _pnlSidebarFooter;
        private Label _lblFooterAvatar;
        private Label _lblFooterName;
        private Label _lblFooterRole;

        private readonly Dictionary<string, Control> _viewCache = new Dictionary<string, Control>();

        private delegate Control ViewFactory();
        private delegate void ViewRefresh(Control view);

        private readonly Color sidebarDark = Color.FromArgb(30, 21, 14);
        private readonly Color sidebarHover = Color.FromArgb(46, 33, 22);
        private readonly Color activeOrange = Color.FromArgb(245, 138, 40);
        private readonly Color defaultText = Color.FromArgb(190, 190, 190);

        public Form1()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            this.WindowState = FormWindowState.Maximized;
            this.Text = "RestoFlow — Store Owner Portal";

            AppSession.Instance.RefreshSettings();

            SetControlDoubleBuffered(panel1);
            SetControlDoubleBuffered(contentPanel);
            EnableSmoothContentScroll();

            _logoutIconDefault = CreateLogoutIcon(defaultText);
            _logoutIconHover = CreateLogoutIcon(Color.White);

            if (btnAcc != null) btnAcc.Visible = false;
            if (btnTables != null) btnTables.Visible = false;
            if (btnKitchen != null) btnKitchen.Visible = false;
            if (btnStaff != null) btnStaff.Visible = false;
            if (btnInventory != null) btnInventory.Visible = false;

            if (btnNotifications != null)
            {
                btnNotifications.Visible = true;
                btnNotifications.Cursor = Cursors.Hand;
                btnNotifications.BringToFront();
            }
            if (pnlNotifDot != null)
            {
                pnlNotifDot.Visible = false;
                pnlNotifDot.BringToFront();
            }
            if (pnlNotifDropdown != null)
            {
                pnlNotifDropdown.Visible = false;
                SetControlDoubleBuffered(pnlNotifDropdown);
            }

            BuildSidebarFooter();
            InitHeaderVoice();
            ApplyStoreOwnerIdentity();
            SetupSidebarTheme();
            SetupHeader();

            _notifRefreshTimer = new System.Windows.Forms.Timer { Interval = 20000 };
            _notifRefreshTimer.Tick += (s, e) => CheckSystemNotifications();
            _notifRefreshTimer.Start();

            panel1.Resize += (s, e) => PositionSidebarBottom();
        }

        public Form1(int userId, string fullName, string role) : this()
        {
            _currentUserId = userId;
            _currentUserName = string.IsNullOrWhiteSpace(fullName) ? "Store Owner" : fullName.Trim();
            ApplyStoreOwnerIdentity();
        }

        private void EnableSmoothContentScroll()
        {
            if (contentPanel == null) return;

            _smoothScrollTimer = new System.Windows.Forms.Timer { Interval = 15 };
            _smoothScrollTimer.Tick += (s, e) =>
            {
                if (_isClosing || contentPanel == null || contentPanel.IsDisposed || !contentPanel.VerticalScroll.Visible)
                {
                    _smoothScrollTimer.Stop();
                    return;
                }

                int currentY = -contentPanel.AutoScrollPosition.Y;
                int diff = _targetScrollY - currentY;
                if (Math.Abs(diff) <= 1)
                {
                    contentPanel.AutoScrollPosition = new Point(0, _targetScrollY);
                    _smoothScrollTimer.Stop();
                    return;
                }

                int step = (int)Math.Round(diff * 0.28);
                if (step == 0) step = diff > 0 ? 1 : -1;
                contentPanel.AutoScrollPosition = new Point(0, currentY + step);
            };

            contentPanel.MouseWheel += ContentPanel_MouseWheel;
        }

        private void ContentPanel_MouseWheel(object sender, MouseEventArgs e)
        {
            if (contentPanel == null || !contentPanel.VerticalScroll.Visible) return;

            if (!_smoothScrollTimer.Enabled)
            {
                _targetScrollY = -contentPanel.AutoScrollPosition.Y;
            }

            int maxScroll = Math.Max(0, contentPanel.VerticalScroll.Maximum - contentPanel.VerticalScroll.LargeChange + 1);
            _targetScrollY = Math.Max(0, Math.Min(maxScroll, _targetScrollY - (e.Delta * 2 / 3)));

            if (!_smoothScrollTimer.Enabled)
            {
                _smoothScrollTimer.Start();
            }

            if (e is HandledMouseEventArgs hme) hme.Handled = true;
        }

        private void AttachSmoothWheelRecursive(Control target)
        {
            if (target == null || target is DataGridView || target is RichTextBox || target is ComboBox) return;

            target.MouseWheel -= ContentPanel_MouseWheel;
            target.MouseWheel += ContentPanel_MouseWheel;
            foreach (Control child in target.Controls)
            {
                AttachSmoothWheelRecursive(child);
            }
        }

        public void SetAutomatedVoiceEnabled(bool enabled)
        {
            AppSession.Instance.IsVoiceEnabled = enabled;
            if (!enabled)
            {
                try { _headerVoice?.SpeakAsyncCancelAll(); } catch { }
                try { ModalBackdropHelper.StopFemaleAi(); } catch { }
            }
            else
            {
                _spokenModules.Clear();
                if (lblHeaderTitle != null && lblHeaderDesc != null)
                {
                    _spokenModules.Add(lblHeaderTitle.Text);
                    SpeakModuleVoice("Automated voice enabled. " + lblHeaderTitle.Text + ". " + lblHeaderDesc.Text, cancelPrevious: true);
                }
            }
        }

        private void ApplyHeaderTheme(bool dark)
        {
            Color darkPillBg = Color.FromArgb(40, 44, 54);
            Color darkPillBorder = Color.FromArgb(72, 78, 96);
            Color lightPillBg = Color.White;
            Color lightPillBorder = Color.FromArgb(230, 226, 222);

            if (btnNotifications != null)
            {
                if (_bellIconOriginal == null && btnNotifications.Image != null)
                {
                    _bellIconOriginal = new Bitmap(btnNotifications.Image);
                    Bitmap inv = new Bitmap(_bellIconOriginal.Width, _bellIconOriginal.Height);
                    for (int y = 0; y < inv.Height; y++)
                    {
                        for (int x = 0; x < inv.Width; x++)
                        {
                            Color px = _bellIconOriginal.GetPixel(x, y);
                            inv.SetPixel(x, y, px.A > 0 ? Color.FromArgb(px.A, 248, 250, 252) : Color.Transparent);
                        }
                    }
                    _bellIconDark = inv;
                }

                btnNotifications.FillColor = dark ? darkPillBg : lightPillBg;
                btnNotifications.BorderColor = dark ? darkPillBorder : lightPillBorder;
                btnNotifications.BorderThickness = 1;
                if (dark && _bellIconDark != null) btnNotifications.Image = _bellIconDark;
                else if (!dark && _bellIconOriginal != null) btnNotifications.Image = _bellIconOriginal;
            }

            if (pnlDatePill != null)
            {
                pnlDatePill.FillColor = dark ? darkPillBg : lightPillBg;
                pnlDatePill.BorderColor = dark ? darkPillBorder : lightPillBorder;
                pnlDatePill.BorderThickness = 1;
                if (lblLiveDate != null)
                {
                    lblLiveDate.ForeColor = dark ? Color.FromArgb(248, 250, 252) : Color.FromArgb(75, 70, 65);
                }
                pnlDatePill.Invalidate();
            }

            if (pnlUserBadge != null)
            {
                pnlUserBadge.FillColor = dark ? darkPillBg : lightPillBg;
                pnlUserBadge.BorderColor = dark ? darkPillBorder : lightPillBorder;
                pnlUserBadge.BorderThickness = 1;
            }

            if (pnlUserCircle != null)
            {
                pnlUserCircle.FillColor = dark ? Color.FromArgb(245, 138, 40) : Color.FromArgb(255, 247, 237);
            }

            if (lblHeaderUserName != null)
            {
                lblHeaderUserName.BackColor = Color.Transparent;
                lblHeaderUserName.ForeColor = dark ? Color.FromArgb(248, 250, 252) : Color.FromArgb(30, 28, 26);
            }

            if (lblUserInitial != null)
            {
                lblUserInitial.BackColor = Color.Transparent;
                lblUserInitial.ForeColor = dark ? Color.White : Color.FromArgb(194, 65, 12);
            }
        }

        public void ApplyGlobalThemeToAllViews(bool dark)
        {
            ApplyHeaderTheme(dark);
        }

        private static void SetControlDoubleBuffered(Control ctrl)
        {
            if (ctrl == null) return;
            try
            {
                typeof(Control).GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.SetValue(ctrl, true, null);
            }
            catch { }
        }

        private void InitHeaderVoice()
        {
            try
            {
                _headerVoice = new SpeechSynthesizer();
                _headerVoice.SetOutputToDefaultAudioDevice();
                _headerVoice.SelectVoiceByHints(VoiceGender.Female);
                _headerVoice.Rate = 1;
                _headerVoice.Volume = 100;
            }
            catch { }
        }

        private void SpeakModuleVoice(string text, bool cancelPrevious = true)
        {
            if (_isClosing || this.IsDisposed || !AppSession.Instance.IsVoiceEnabled || !Settings.IsVoiceEnabled || string.IsNullOrWhiteSpace(text))
                return;

            try
            {
                if (_headerVoice != null)
                {
                    if (cancelPrevious)
                        _headerVoice.SpeakAsyncCancelAll();
                    _headerVoice.SpeakAsync(text);
                }
            }
            catch { }
        }

        private void ApplyStoreOwnerIdentity()
        {
            this.Text = "RestoFlow — Store Owner Portal";
            lblUserInitial.Text = "O";
            lblHeaderUserName.AutoSize = true;
            lblHeaderUserName.Text = "Store Owner";

            if (pnlUserBadge != null)
            {
                int rightEdge = pnlUserBadge.Right;
                int neededW = lblHeaderUserName.Left + lblHeaderUserName.PreferredWidth + 18;
                if (neededW > pnlUserBadge.Width)
                {
                    int delta = neededW - pnlUserBadge.Width;
                    pnlUserBadge.Width = neededW;
                    pnlUserBadge.Left = rightEdge - neededW;
                    if (pnlDatePill != null) pnlDatePill.Left -= delta;
                    if (btnNotifications != null) btnNotifications.Left -= delta;
                    if (pnlNotifDot != null) pnlNotifDot.Left -= delta;
                }
            }
            PositionSidebarBottom();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            SetupSidebarTheme();
            currentActiveButton = null;
            _skipFirstHeaderSpeech = true;
            btnDashboard.PerformClick();
            _skipFirstHeaderSpeech = false;

            ApplyHeaderTheme(false);
            CheckSystemNotifications();

            if (_spokenModules.Add(lblHeaderTitle.Text))
            {
                SpeakModuleVoice("Login successful. Welcome back, Store Owner.", cancelPrevious: true);
                SpeakModuleVoice(lblHeaderTitle.Text + ". " + lblHeaderDesc.Text, cancelPrevious: false);
            }

            PrewarmAllViewsAsync();
        }

        private async void PrewarmAllViewsAsync()
        {
            try
            {
                await Task.Delay(1400);
                if (_isClosing || this.IsDisposed) return;

                PrewarmSingleView("Menu", () => new Menu());
                await Task.Delay(180);
                if (_isClosing || this.IsDisposed) return;

                PrewarmSingleView("POS", () => new PointofSale());
                await Task.Delay(180);
                if (_isClosing || this.IsDisposed) return;

                PrewarmSingleView("TransactionHistory", () => new ucTransaction());
                await Task.Delay(180);
                if (_isClosing || this.IsDisposed) return;

                PrewarmSingleView("Reports", () => new salesReport());
                await Task.Delay(180);
                if (_isClosing || this.IsDisposed) return;

                PrewarmSingleView("Settings", () =>
                {
                    Settings settingsView = new Settings();
                    settingsView.SetLoggedInUser(_currentUserName, "Store Owner");
                    return settingsView;
                });
            }
            catch { }
        }

        private void PrewarmSingleView(string key, ViewFactory factory)
        {
            if (_isClosing || this.IsDisposed || _viewCache.ContainsKey(key)) return;
            try
            {
                Control view = factory();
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
                    if (c is FlowLayoutPanel flp && flp.Top > 120)
                    {
                        flp.Width = view.ClientSize.Width - flp.Left - 24;
                        flp.Height = Math.Max(flp.Height, view.ClientSize.Height - flp.Top - 16);
                    }
                }
                MakeEverythingRounded(view);
                AttachSmoothWheelRecursive(view);
                view.Visible = false;
                view.ResumeLayout(false);

                _viewCache[key] = view;
                contentPanel.Controls.Add(view);
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _isClosing = true;
            _smoothScrollTimer?.Stop();
            _smoothScrollTimer?.Dispose();
            _smoothScrollTimer = null;

            _liveTimer?.Stop();
            _liveTimer?.Dispose();
            _liveTimer = null;

            _notifRefreshTimer?.Stop();
            _notifRefreshTimer?.Dispose();
            _notifRefreshTimer = null;

            _logoutIconDefault?.Dispose();
            _logoutIconHover?.Dispose();
            _bellIconOriginal?.Dispose();
            _bellIconDark?.Dispose();
            _navRegularFont?.Dispose();
            _navBoldFont?.Dispose();

            try
            {
                _headerVoice?.SpeakAsyncCancelAll();
                _headerVoice?.Dispose();
                _headerVoice = null;
            }
            catch { }

            ModalBackdropHelper.StopFemaleAi();
            base.OnFormClosing(e);
        }

        private void SpeakCurrentHeader()
        {
            if (_skipFirstHeaderSpeech || _isClosing) return;

            if (_spokenModules.Add(lblHeaderTitle.Text))
            {
                SpeakModuleVoice(lblHeaderTitle.Text + ". " + lblHeaderDesc.Text, cancelPrevious: true);
            }
        }

        public async void CheckSystemNotifications()
        {
            if (_isClosing || this.IsDisposed) return;

            try
            {
                var alerts = await Task.Run(() =>
                {
                    var list = new List<(string itemName, int stock)>();
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        string sql = @"
                            SELECT TOP 15 name, ISNULL(stock, 0) AS stock
                            FROM dbo.menu_items
                            WHERE ISNULL(stock, 0) <= 5
                            ORDER BY ISNULL(stock, 0) ASC, name ASC";
                        using (SqlCommand cmd = new SqlCommand(sql, conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                list.Add((r["name"].ToString(), Convert.ToInt32(r["stock"])));
                            }
                        }
                    }
                    return list;
                });

                if (this.IsDisposed || _isClosing) return;

                if (pnlNotifDot != null)
                {
                    pnlNotifDot.Visible = (alerts.Count > 0);
                    if (alerts.Count > 0) pnlNotifDot.BringToFront();
                }

                PopulateNotificationDropdown(alerts);
            }
            catch { }
        }

        private void PopulateNotificationDropdown(List<(string itemName, int stock)> alerts)
        {
            if (pnlNotifDropdown == null || pnlNotifDropdown.IsDisposed) return;

            pnlNotifDropdown.SuspendLayout();
            pnlNotifDropdown.Controls.Clear();
            pnlNotifDropdown.BackColor = Color.White;
            pnlNotifDropdown.Padding = new Padding(0);
            pnlNotifDropdown.Width = 330;

            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = Color.FromArgb(255, 247, 237)
            };

            Label lblTitle = new Label
            {
                Text = "Stock Alerts (" + alerts.Count + ")",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(194, 65, 12),
                AutoSize = true
            };
            lblTitle.Location = new Point(14, (header.Height - lblTitle.PreferredHeight) / 2);

            Label lblClose = new Label
            {
                Text = "✕",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.Gray,
                AutoSize = true,
                Cursor = Cursors.Hand
            };
            lblClose.Location = new Point(pnlNotifDropdown.Width - 28, (header.Height - lblClose.PreferredHeight) / 2);
            lblClose.Click += (s, e) => pnlNotifDropdown.Visible = false;

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblClose);

            Panel listContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                AutoScroll = true
            };

            int contentHeight = 0;

            if (alerts.Count == 0)
            {
                Label lblEmpty = new Label
                {
                    Text = "All menu items are well stocked!",
                    Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                    ForeColor = Color.ForestGreen,
                    Location = new Point(10, 14),
                    Size = new Size(pnlNotifDropdown.Width - 20, 32),
                    TextAlign = ContentAlignment.MiddleCenter
                };
                listContainer.Controls.Add(lblEmpty);
                contentHeight = 60;
            }
            else
            {
                int y = 10;
                int sbWidth = alerts.Count > 3 ? SystemInformation.VerticalScrollBarWidth : 0;
                int rowW = pnlNotifDropdown.Width - 20 - sbWidth;

                foreach (var item in alerts)
                {
                    bool isOut = (item.stock <= 0);

                    Label lblName = new Label
                    {
                        Text = item.itemName,
                        Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                        ForeColor = Color.FromArgb(30, 28, 26),
                        Location = new Point(12, 8),
                        AutoSize = true,
                        MaximumSize = new Size(rowW - 24, 0),
                        Cursor = Cursors.Hand
                    };

                    Label lblSub = new Label
                    {
                        Text = isOut ? "OUT OF STOCK — Click to restock" : ("Low Stock: Only " + item.stock + " left — Click to restock"),
                        Font = new Font("Segoe UI", 8.2F, FontStyle.Regular),
                        ForeColor = isOut ? Color.Firebrick : Color.FromArgb(180, 83, 9),
                        Location = new Point(12, 8 + lblName.PreferredHeight + 3),
                        AutoSize = true,
                        MaximumSize = new Size(rowW - 24, 0),
                        Cursor = Cursors.Hand
                    };

                    int dynamicRowH = lblSub.Top + lblSub.PreferredHeight + 10;

                    Panel row = new Panel
                    {
                        Location = new Point(10, y),
                        Size = new Size(rowW, dynamicRowH),
                        BackColor = isOut ? Color.FromArgb(254, 242, 242) : Color.FromArgb(255, 251, 235),
                        Cursor = Cursors.Hand
                    };

                    EventHandler openMenuHandler = (s, e) =>
                    {
                        pnlNotifDropdown.Visible = false;
                        btnMenu?.PerformClick();
                    };

                    row.Click += openMenuHandler;
                    lblName.Click += openMenuHandler;
                    lblSub.Click += openMenuHandler;

                    row.Controls.Add(lblName);
                    row.Controls.Add(lblSub);
                    listContainer.Controls.Add(row);

                    y += dynamicRowH + 8;
                }

                contentHeight = y + 4;
                listContainer.AutoScrollMinSize = new Size(0, contentHeight);
            }

            pnlNotifDropdown.Controls.Add(listContainer);
            pnlNotifDropdown.Controls.Add(header);

            pnlNotifDropdown.Height = Math.Min(260, header.Height + contentHeight);
            pnlNotifDropdown.ResumeLayout(true);
        }

        private void btnNotifications_Click(object sender, EventArgs e)
        {
            if (pnlNotifDropdown == null) return;

            bool willShow = !pnlNotifDropdown.Visible;
            if (willShow)
            {
                CheckSystemNotifications();
                if (btnNotifications != null && pnlNotifDropdown.Parent != null)
                {
                    Point bellScreenBottomRight = btnNotifications.PointToScreen(new Point(btnNotifications.Width, btnNotifications.Height));
                    Point localPos = pnlNotifDropdown.Parent.PointToClient(bellScreenBottomRight);
                    pnlNotifDropdown.Location = new Point(
                        Math.Max(10, localPos.X - pnlNotifDropdown.Width),
                        localPos.Y + 6
                    );
                }
                pnlNotifDropdown.Visible = true;
                pnlNotifDropdown.BringToFront();
            }
            else
            {
                pnlNotifDropdown.Visible = false;
            }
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
                Text = "O",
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
                Text = "Store Owner",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = sidebarDark,
                Location = new Point(46, 12),
                Size = new Size(102, 20),
                AutoEllipsis = true
            };

            _lblFooterRole = new Label
            {
                Text = "Owner",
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

            _pnlSidebarFooter.Left = 6;
            _pnlSidebarFooter.Width = 152;
            _pnlSidebarFooter.Top = btnLogout.Top - _pnlSidebarFooter.Height - 4;

            _lblFooterAvatar.Text = "O";
            _lblFooterName.Text = "Store Owner";
            _lblFooterRole.Text = "Owner";
        }

        private GraphicsPath CreatePillPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = Math.Min(radius * 2, Math.Min(rect.Width, rect.Height));
            if (d <= 2)
            {
                path.AddRectangle(rect);
                return path;
            }
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseAllFigures();
            return path;
        }

        private void SidebarButton_Paint(object sender, PaintEventArgs e)
        {
            if (!(sender is Button btn)) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (SolidBrush bgClear = new SolidBrush(sidebarDark))
            {
                e.Graphics.FillRectangle(bgClear, btn.ClientRectangle);
            }

            bool isActive = (btn == currentActiveButton);
            bool isHovered = (btn == hoveredSidebarButton);
            bool isLogout = (btn == btnLogout);

            Color pillColor = isActive
                ? activeOrange
                : (isHovered ? (isLogout ? Color.FromArgb(65, 28, 24) : sidebarHover) : sidebarDark);

            Rectangle pillRect = new Rectangle(1, 1, btn.Width - 3, btn.Height - 3);
            using (GraphicsPath path = CreatePillPath(pillRect, 18))
            using (SolidBrush pillBrush = new SolidBrush(pillColor))
            {
                e.Graphics.FillPath(pillBrush, path);
            }

            Color textColor = (isActive || isHovered) ? Color.White : defaultText;
            int textLeft = 14;

            if (isLogout)
            {
                Bitmap icon = isHovered ? _logoutIconHover : _logoutIconDefault;
                if (icon != null)
                {
                    int imgY = (btn.Height - icon.Height) / 2;
                    e.Graphics.DrawImage(icon, 14, imgY, icon.Width, icon.Height);
                    textLeft = 36;
                }
            }

            Rectangle textRect = new Rectangle(textLeft, 0, btn.Width - textLeft - 8, btn.Height);
            TextRenderer.DrawText(
                e.Graphics,
                btn.Text.Trim(),
                btn.Font,
                textRect,
                textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
            );
        }

        private void SetupSidebarTheme()
        {
            panel1.SuspendLayout();
            panel1.BackColor = sidebarDark;

            if (btnTH != null) btnTH.Text = "Transaction History";
            if (btnReports != null) btnReports.Text = "Sales Report";

            Button[] navBtns = { btnDashboard, btnMenu, btnPOS, btnTH, btnReports, btnSettings };
            int nextY = btnDashboard.Top;
            int spacing = 48;

            foreach (Button btn in navBtns)
            {
                if (btn == null) continue;
                btn.Visible = true;
                btn.Region = null;
                btn.Top = nextY;
                nextY += spacing;
                btn.Left = 6;
                btn.Width = 152;
                btn.Height = 38;
                btn.Font = (btn == currentActiveButton) ? _navBoldFont : _navRegularFont;

                btn.FlatStyle = FlatStyle.Flat;
                btn.FlatAppearance.BorderSize = 0;
                btn.FlatAppearance.BorderColor = sidebarDark;
                btn.FlatAppearance.MouseOverBackColor = sidebarDark;
                btn.FlatAppearance.MouseDownBackColor = sidebarDark;
                btn.BackColor = sidebarDark;
                btn.ForeColor = (btn == currentActiveButton) ? Color.White : defaultText;
                btn.Cursor = Cursors.Hand;

                SetControlDoubleBuffered(btn);

                btn.Paint -= SidebarButton_Paint;
                btn.Paint += SidebarButton_Paint;

                btn.MouseEnter -= SidebarNav_MouseEnter;
                btn.MouseLeave -= SidebarNav_MouseLeave;
                btn.MouseEnter += SidebarNav_MouseEnter;
                btn.MouseLeave += SidebarNav_MouseLeave;
            }

            if (btnLogout != null)
            {
                btnLogout.Region = null;
                btnLogout.Text = "Log out";
                btnLogout.FlatStyle = FlatStyle.Flat;
                btnLogout.FlatAppearance.BorderSize = 0;
                btnLogout.FlatAppearance.BorderColor = sidebarDark;
                btnLogout.FlatAppearance.MouseOverBackColor = sidebarDark;
                btnLogout.FlatAppearance.MouseDownBackColor = sidebarDark;
                btnLogout.BackColor = sidebarDark;
                btnLogout.ForeColor = defaultText;
                btnLogout.Font = _navRegularFont;
                btnLogout.Cursor = Cursors.Hand;

                SetControlDoubleBuffered(btnLogout);

                btnLogout.Paint -= SidebarButton_Paint;
                btnLogout.Paint += SidebarButton_Paint;
                btnLogout.MouseEnter -= BtnLogout_MouseEnter;
                btnLogout.MouseLeave -= BtnLogout_MouseLeave;
                btnLogout.MouseEnter += BtnLogout_MouseEnter;
                btnLogout.MouseLeave += BtnLogout_MouseLeave;
            }
            PositionSidebarBottom();
            panel1.ResumeLayout();
        }

        private void SidebarNav_MouseEnter(object sender, EventArgs e)
        {
            if (sender is Button btn && hoveredSidebarButton != btn)
            {
                Button prev = hoveredSidebarButton;
                hoveredSidebarButton = btn;
                prev?.Invalidate();
                btn.Invalidate();
            }
        }

        private void SidebarNav_MouseLeave(object sender, EventArgs e)
        {
            if (sender is Button btn && hoveredSidebarButton == btn)
            {
                hoveredSidebarButton = null;
                btn.Invalidate();
            }
        }

        private void BtnLogout_MouseEnter(object sender, EventArgs e)
        {
            hoveredSidebarButton = btnLogout;
            btnLogout.Invalidate();
        }

        private void BtnLogout_MouseLeave(object sender, EventArgs e)
        {
            if (hoveredSidebarButton == btnLogout) hoveredSidebarButton = null;
            btnLogout.Invalidate();
        }

        private string GetSeasonalDateBanner(DateTime now, out string basePart, out string greetingPart, out int seasonalMode)
        {
            string storeName = string.IsNullOrWhiteSpace(AppSession.Instance.RestaurantName)
                ? "RestoFlow Restaurant"
                : AppSession.Instance.RestaurantName;
            basePart = storeName + "   •   " + now.ToString("ddd, MMM dd, yyyy · hh:mm:ss tt") + "   •   ";

            if (now.Month == 12 && now.Day >= 8 && now.Day <= 25)
            {
                seasonalMode = 1;
                greetingPart = "Merry Christmas!";
                return basePart + greetingPart;
            }

            if ((now.Month == 12 && now.Day == 31) || (now.Month == 1 && now.Day <= 7))
            {
                seasonalMode = 2;
                greetingPart = "Happy New Year!";
                return basePart + greetingPart;
            }

            seasonalMode = 0;
            greetingPart = "";
            return storeName + "   •   " + now.ToString("ddd, MMM dd, yyyy · hh:mm:ss tt");
        }

        private void DrawChristmasTreeIcon(Graphics g, float x, float y)
        {
            using (SolidBrush trunk = new SolidBrush(Color.FromArgb(120, 66, 18)))
            {
                g.FillRectangle(trunk, x + 6.5f, y + 13.5f, 3f, 3.5f);
            }

            using (SolidBrush pine = new SolidBrush(Color.FromArgb(22, 163, 74)))
            {
                g.FillPolygon(pine, new PointF[] { new PointF(x + 8f, y + 2f), new PointF(x + 3.5f, y + 7.5f), new PointF(x + 12.5f, y + 7.5f) });
                g.FillPolygon(pine, new PointF[] { new PointF(x + 8f, y + 5.5f), new PointF(x + 2f, y + 11f), new PointF(x + 14f, y + 11f) });
                g.FillPolygon(pine, new PointF[] { new PointF(x + 8f, y + 8.5f), new PointF(x + 1f, y + 14f), new PointF(x + 15f, y + 14f) });
            }

            using (SolidBrush gold = new SolidBrush(Color.FromArgb(250, 204, 21)))
            {
                g.FillEllipse(gold, x + 6.2f, y + 0.2f, 3.6f, 3.6f);
            }

            using (SolidBrush redOrn = new SolidBrush(Color.FromArgb(239, 68, 68)))
            {
                g.FillEllipse(redOrn, x + 6f, y + 6f, 2f, 2f);
                g.FillEllipse(redOrn, x + 9f, y + 9.5f, 2f, 2f);
                g.FillEllipse(redOrn, x + 4.5f, y + 12f, 2f, 2f);
            }
        }

        private void DrawNewYearSparkleIcon(Graphics g, float x, float y)
        {
            using (Pen goldPen = new Pen(Color.FromArgb(245, 158, 11), 1.6f))
            {
                g.DrawLine(goldPen, x + 8f, y + 1f, x + 8f, y + 15f);
                g.DrawLine(goldPen, x + 1f, y + 8f, x + 15f, y + 8f);
                g.DrawLine(goldPen, x + 3f, y + 3f, x + 13f, y + 13f);
                g.DrawLine(goldPen, x + 13f, y + 3f, x + 3f, y + 13f);
            }
            using (SolidBrush center = new SolidBrush(Color.FromArgb(250, 204, 21)))
            {
                g.FillEllipse(center, x + 6f, y + 6f, 4f, 4f);
            }
        }

        private void SetupHeader()
        {
            if (lblLiveDate != null && pnlDatePill != null)
            {
                lblLiveDate.Visible = false;
                SetControlDoubleBuffered(pnlDatePill);

                _dateMarqueeText = GetSeasonalDateBanner(DateTime.Now, out _, out _, out _);
                _dateMarqueeX = pnlDatePill.ClientSize.Width;

                pnlDatePill.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                    string fullText = GetSeasonalDateBanner(DateTime.Now, out string basePart, out string greetingPart, out int seasonalMode);
                    Size baseSz = TextRenderer.MeasureText(basePart, lblLiveDate.Font);
                    float y = (pnlDatePill.ClientSize.Height - baseSz.Height) / 2f;

                    using (SolidBrush br = new SolidBrush(lblLiveDate.ForeColor))
                    {
                        if (seasonalMode == 0)
                        {
                            e.Graphics.DrawString(fullText, lblLiveDate.Font, br, _dateMarqueeX, y);
                        }
                        else
                        {
                            e.Graphics.DrawString(basePart, lblLiveDate.Font, br, _dateMarqueeX, y);

                            float iconX = _dateMarqueeX + baseSz.Width - 2f;
                            float iconY = (pnlDatePill.ClientSize.Height - 17f) / 2f;
                            if (seasonalMode == 1)
                                DrawChristmasTreeIcon(e.Graphics, iconX, iconY);
                            else
                                DrawNewYearSparkleIcon(e.Graphics, iconX, iconY);

                            e.Graphics.DrawString(greetingPart, lblLiveDate.Font, br, iconX + 24f, y);
                        }
                    }
                };
            }

            _liveTimer = new System.Windows.Forms.Timer { Interval = 45 };
            _liveTimer.Tick += (s, e) =>
            {
                if (_isClosing || this.IsDisposed || pnlDatePill == null || lblLiveDate == null) return;

                DateTime now = DateTime.Now;
                if (now.Second != _lastMarqueeSecond)
                {
                    _lastMarqueeSecond = now.Second;
                    _dateMarqueeText = GetSeasonalDateBanner(now, out _, out _, out int seasonalMode);
                    int iconExtra = seasonalMode > 0 ? 28 : 0;
                    _cachedMarqueeWidth = TextRenderer.MeasureText(_dateMarqueeText, lblLiveDate.Font).Width + iconExtra;
                }

                _dateMarqueeX -= 3.0f;
                if (_dateMarqueeX < -_cachedMarqueeWidth)
                {
                    _dateMarqueeX = pnlDatePill.ClientSize.Width;
                }

                pnlDatePill.Invalidate();
            };
            _liveTimer.Start();
        }

        private bool ActivateButton(object btnSender)
        {
            if (!(btnSender is Button btnToActivate)) return false;
            if (currentActiveButton == btnToActivate) return false;

            if (pnlNotifDropdown != null) pnlNotifDropdown.Visible = false;

            Button prev = currentActiveButton;
            currentActiveButton = btnToActivate;

            if (prev != null)
            {
                prev.Font = _navRegularFont;
                prev.Invalidate();
            }
            currentActiveButton.Font = _navBoldFont;
            currentActiveButton.Invalidate();
            return true;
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
            if (_isClosing || this.IsDisposed) return;
            try
            {
                _smoothScrollTimer?.Stop();
                _targetScrollY = 0;

                contentPanel.SuspendLayout();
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
                        if (c is FlowLayoutPanel flp && flp.Top > 120)
                        {
                            flp.Width = view.ClientSize.Width - flp.Left - 24;
                            flp.Height = Math.Max(flp.Height, view.ClientSize.Height - flp.Top - 16);
                        }
                    }
                    MakeEverythingRounded(view);
                    AttachSmoothWheelRecursive(view);
                    view.ResumeLayout(false);
                    _viewCache[key] = view;
                    contentPanel.Controls.Add(view);
                    if (view is Form f) f.Show();
                }
                else
                {
                    onShow?.Invoke(view);
                }

                contentPanel.AutoScrollPosition = new Point(0, 0);
                contentPanel.BackColor = view.BackColor;
                contentPanel.AutoScroll = (view.Height > contentPanel.ClientSize.Height + 10);

                view.Visible = true;
                view.BringToFront();

                foreach (Control c in contentPanel.Controls)
                {
                    if (c != view && c.Visible)
                        c.Visible = false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("View load warning: " + ex.Message);
            }
            finally
            {
                contentPanel.ResumeLayout(true);
            }
        }

        public void ShowView(Control view)
        {
            ShowCachedView(view.GetType().FullName, () => view);
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            if (!ActivateButton(sender)) return;
            ShowCachedView("OwnerDashboard", () => new Dashboard());
            lblHeaderTitle.Text = "Dashboard";
            lblHeaderDesc.Text = "Monitor daily sales, orders, and overall store performance.";
            SpeakCurrentHeader();
            CheckSystemNotifications();
        }

        private void btnMenu_Click(object sender, EventArgs e)
        {
            if (!ActivateButton(sender)) return;
            ShowCachedView("Menu", () => new Menu());
            lblHeaderTitle.Text = "Main Menu";
            lblHeaderDesc.Text = "Manage food items, prices, and store menu offerings.";
            SpeakCurrentHeader();
        }

        private void btnTables_Click(object sender, EventArgs e) { }

        private void btnPOS_Click(object sender, EventArgs e)
        {
            if (!ActivateButton(sender)) return;
            ShowCachedView("POS", () => new PointofSale());
            lblHeaderTitle.Text = "Point of Sale";
            lblHeaderDesc.Text = "Process customer orders, billings, and accountable transactions.";
            SpeakCurrentHeader();
        }

        private void btnKitchen_Click(object sender, EventArgs e) { }

        private void btnTH_Click(object sender, EventArgs e)
        {
            if (!ActivateButton(sender)) return;
            ShowCachedView("TransactionHistory", () => new ucTransaction());
            lblHeaderTitle.Text = "Transaction History";
            lblHeaderDesc.Text = "Review all accountable payment and order transactions.";
            SpeakCurrentHeader();
            CheckSystemNotifications();
        }

        private void btnStaff_Click(object sender, EventArgs e) { }

        private void btnInventory_Click(object sender, EventArgs e) { }

        private void btnSettings_Click(object sender, EventArgs e)
        {
            if (!ActivateButton(sender)) return;
            ShowCachedView("Settings", () =>
            {
                Settings settingsView = new Settings();
                settingsView.SetLoggedInUser(_currentUserName, "Store Owner");
                return settingsView;
            });
            lblHeaderTitle.Text = "Settings";
            lblHeaderDesc.Text = "Configure store preferences, themes, and receipt details.";
            SpeakCurrentHeader();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            SpeakModuleVoice("Are you sure you want to log out?", cancelPrevious: true);

            DialogResult result = MessageBox.Show("Are you sure you want to log out?", "Confirm Logout", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                _isClosing = true;
                _liveTimer?.Stop();
                _notifRefreshTimer?.Stop();

                if (AppSession.Instance.IsVoiceEnabled && Settings.IsVoiceEnabled)
                {
                    ModalBackdropHelper.SpeakFemaleAi("You have been logged out. Goodbye.", interruptPrevious: true);
                }

                LoginPage login = new LoginPage();
                login.FormClosed += (s, args) =>
                {
                    if (!this.IsDisposed) this.Close();
                };
                this.Hide();
                login.Show();
            }
            else
            {
                try { _headerVoice?.SpeakAsyncCancelAll(); } catch { }
            }
        }

        private void btnReports_Click(object sender, EventArgs e)
        {
            if (!ActivateButton(sender)) return;
            ShowCachedView("Reports", () => new salesReport());
            lblHeaderTitle.Text = "Sales Report";
            lblHeaderDesc.Text = "Generate comprehensive sales summaries and transaction logs.";
            SpeakCurrentHeader();
        }

        private void Form1_Load(object sender, EventArgs e) { }
    }
}
