using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class Menu : UserControl
    {
        private int _selectedCategoryId = 0;
        private bool _isAdmin = true;
        private bool _isLoadingItems = false;
        private readonly Timer _searchDebounceTimer;

        private Timer _menuGridScrollTimer;
        private int _menuGridTargetY = 0;

        private Guna2HScrollBar _catHScroll;
        private Panel _menuCatTrack;
        private Panel _menuCatViewport;
        private Guna2Panel _menuGridWrapper;

        // Multi-Select Bulk Delete state using your Designer btnSelectMultiple
        private bool _isMultiSelectMode = false;
        private readonly HashSet<int> _selectedMenuIds = new HashSet<int>();
        private Guna2Button _btnSelectAll;
        private Guna2Button _btnDeleteBulk;
        private Guna2Button _btnCancelBulk;

        private readonly Color _designerPageBg = Color.FromArgb(255, 224, 192);
        private readonly Color _designerSectionBg = Color.FromArgb(255, 192, 128);

        private class MenuItemDto
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public string CategoryName { get; set; }
            public decimal Price { get; set; }
            public int Stock { get; set; }
            public string ImageUrl { get; set; }
        }

        public Menu(bool isAdmin = true)
        {
            InitializeComponent();
            _isAdmin = isAdmin;
            this.DoubleBuffered = true;

            this.BackColor = _designerPageBg;
            panel13.BackColor = Color.Transparent;

            btnManageCategory.Visible = _isAdmin;
            btnAddCategory.Visible = _isAdmin;
            btnAddMenu.Visible = _isAdmin;

            btnManageCategory.Cursor = Cursors.Hand;
            btnAddCategory.Cursor = Cursors.Hand;
            btnAddMenu.Cursor = Cursors.Hand;

            WireDesignerSelectMultipleButton();
            ConfigureRoundedMenuGrid();
            EnableSmoothMenuGridScroll();
            ConfigureHorizontalCategoryBar();

            _searchDebounceTimer = new Timer { Interval = 250 };
            _searchDebounceTimer.Tick += (s, e) =>
            {
                _searchDebounceTimer.Stop();
                LoadMenuItemsAsync();
            };

            this.Load += Menu_Load;
            flpMenuItemSection.Resize += (s, e) => ResizeMenuCards();
            txtSearchMenu.TextChanged += (s, e) =>
            {
                _searchDebounceTimer.Stop();
                _searchDebounceTimer.Start();
            };

            btnManageCategory.Click += (s, e) =>
            {
                using (frmManageCategories manageModal = new frmManageCategories())
                {
                    manageModal.ShowDialog();
                    LoadCategoriesAsync();
                    LoadMenuItemsAsync();
                }
            };

            btnAddCategory.Click += (s, e) =>
            {
                using (frmAddCategory catModal = new frmAddCategory())
                {
                    if (catModal.ShowDialog() == DialogResult.OK)
                    {
                        LoadCategoriesAsync();
                        LoadMenuItemsAsync();
                        ShowMenuToast("New menu category saved successfully.");
                    }
                }
            };

            btnAddMenu.Click += (s, e) =>
            {
                using (frmAddMenu menuModal = new frmAddMenu())
                {
                    if (menuModal.ShowDialog() == DialogResult.OK)
                    {
                        LoadMenuItemsAsync();
                        ShowMenuToast("New dish has been added to the menu.");
                    }
                }
            };
        }

        private void EnableSmoothMenuGridScroll()
        {
            if (flpMenuItemSection == null) return;

            _menuGridScrollTimer = new Timer { Interval = 15 };
            _menuGridScrollTimer.Tick += (s, e) =>
            {
                if (this.IsDisposed || flpMenuItemSection == null || !flpMenuItemSection.VerticalScroll.Visible)
                {
                    _menuGridScrollTimer.Stop();
                    return;
                }

                int currentY = -flpMenuItemSection.AutoScrollPosition.Y;
                int diff = _menuGridTargetY - currentY;
                if (Math.Abs(diff) <= 1)
                {
                    flpMenuItemSection.AutoScrollPosition = new Point(0, _menuGridTargetY);
                    _menuGridScrollTimer.Stop();
                    return;
                }

                int step = (int)Math.Round(diff * 0.28);
                if (step == 0) step = diff > 0 ? 1 : -1;
                flpMenuItemSection.AutoScrollPosition = new Point(0, currentY + step);
            };

            flpMenuItemSection.MouseWheel += MenuGrid_MouseWheel;
        }

        private Control FindControlByNameRecursive(Control parent, string name)
        {
            foreach (Control c in parent.Controls)
            {
                if (string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase))
                    return c;
                if (c.HasChildren)
                {
                    var found = FindControlByNameRecursive(c, name);
                    if (found != null) return found;
                }
            }
            return null;
        }

        private void WireDesignerSelectMultipleButton()
        {
            if (!_isAdmin) return;

            Control designerBtn = FindControlByNameRecursive(this, "btnSelectMultiple");
            if (designerBtn == null) return;

            designerBtn.Visible = true;
            designerBtn.Cursor = Cursors.Hand;
            designerBtn.BringToFront();
            designerBtn.Click -= DesignerBtnSelectMultiple_Click;
            designerBtn.Click += DesignerBtnSelectMultiple_Click;

            Control barParent = btnAddMenu.Parent;
            int barTop = btnAddMenu.Top;
            int barH = btnAddMenu.Height;
            int rightEdge = btnAddMenu.Right;

            _btnCancelBulk = new Guna2Button
            {
                Text = "Cancel",
                Size = new Size(92, barH),
                Location = new Point(rightEdge - 92, barTop),
                BorderRadius = 10,
                FillColor = Color.FromArgb(30, 21, 14),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.8F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false
            };
            _btnCancelBulk.Click += (s, e) => SetMultiSelectMode(false);

            _btnDeleteBulk = new Guna2Button
            {
                Text = "Delete Selected (0)",
                Size = new Size(165, barH),
                Location = new Point(_btnCancelBulk.Left - 173, barTop),
                BorderRadius = 10,
                FillColor = Color.FromArgb(185, 28, 28),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 8.8F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false,
                Enabled = false
            };
            _btnDeleteBulk.Click += (s, e) => DeleteSelectedMenuItems();

            _btnSelectAll = new Guna2Button
            {
                Text = "Select All",
                Size = new Size(108, barH),
                Location = new Point(_btnDeleteBulk.Left - 116, barTop),
                BorderRadius = 10,
                FillColor = Color.White,
                ForeColor = Color.FromArgb(194, 65, 12),
                BorderThickness = 1,
                BorderColor = Color.FromArgb(249, 115, 22),
                Font = new Font("Segoe UI", 8.8F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Visible = false
            };
            _btnSelectAll.Click += (s, e) => ToggleSelectAllCards();

            barParent.Controls.Add(_btnSelectAll);
            barParent.Controls.Add(_btnDeleteBulk);
            barParent.Controls.Add(_btnCancelBulk);
        }

        private void DesignerBtnSelectMultiple_Click(object sender, EventArgs e)
        {
            SetMultiSelectMode(!_isMultiSelectMode);
        }

        // INSTANT 0ms toggle without reloading the entire menu grid from SQL
        private void SetMultiSelectMode(bool active)
        {
            _isMultiSelectMode = active;
            _selectedMenuIds.Clear();

            btnManageCategory.Visible = !active && _isAdmin;
            btnAddCategory.Visible = !active && _isAdmin;
            btnAddMenu.Visible = !active && _isAdmin;

            if (_btnSelectAll != null)
            {
                _btnSelectAll.Visible = active;
                _btnSelectAll.BringToFront();
            }
            if (_btnDeleteBulk != null)
            {
                _btnDeleteBulk.Visible = active;
                _btnDeleteBulk.BringToFront();
            }
            if (_btnCancelBulk != null)
            {
                _btnCancelBulk.Visible = active;
                _btnCancelBulk.BringToFront();
            }

            flpMenuItemSection.SuspendLayout();
            foreach (Control c in flpMenuItemSection.Controls)
            {
                if (c is ucMenuFoodCard card)
                {
                    SyncCardSelectionOverlay(card);
                }
            }
            flpMenuItemSection.ResumeLayout(false);

            UpdateMultiSelectCounterUI();
        }

        private void ToggleSelectAllCards()
        {
            var allCards = new List<ucMenuFoodCard>();
            foreach (Control c in flpMenuItemSection.Controls)
            {
                if (c is ucMenuFoodCard card && card.MenuItemId > 0)
                {
                    allCards.Add(card);
                }
            }

            bool allCurrentlySelected = (allCards.Count > 0 && _selectedMenuIds.Count == allCards.Count);
            _selectedMenuIds.Clear();

            if (!allCurrentlySelected)
            {
                foreach (var card in allCards)
                {
                    _selectedMenuIds.Add(card.MenuItemId);
                }
            }

            UpdateMultiSelectCounterUI();
            foreach (var card in allCards)
            {
                SyncCardSelectionOverlay(card);
            }
        }

        private void UpdateMultiSelectCounterUI()
        {
            int count = _selectedMenuIds.Count;
            if (_btnDeleteBulk != null)
            {
                _btnDeleteBulk.Text = "Delete Selected (" + count + ")";
                _btnDeleteBulk.Enabled = (count > 0);
            }
            if (_btnSelectAll != null)
            {
                int totalCards = flpMenuItemSection.Controls.Count;
                _btnSelectAll.Text = (totalCards > 0 && count == totalCards) ? "Deselect All" : "Select All";
            }
        }

        private void AttachCardMultiSelectSupport(ucMenuFoodCard card, int menuId)
        {
            card.OnSelectionToggled += (s, e) =>
            {
                if (!_isMultiSelectMode) return;
                if (_selectedMenuIds.Contains(menuId))
                    _selectedMenuIds.Remove(menuId);
                else
                    _selectedMenuIds.Add(menuId);

                UpdateMultiSelectCounterUI();
                SyncCardSelectionOverlay(card);
            };
            SyncCardSelectionOverlay(card);
        }

        private void SyncCardSelectionOverlay(ucMenuFoodCard card)
        {
            if (card == null || card.IsDisposed) return;
            bool isSelected = _isMultiSelectMode && _selectedMenuIds.Contains(card.MenuItemId);
            card.SetMultiSelectState(_isMultiSelectMode, isSelected);
        }

        private void DeleteSelectedMenuItems()
        {
            if (_selectedMenuIds.Count == 0) return;

            int count = _selectedMenuIds.Count;
            if (MessageBox.Show(
                "Are you sure you want to permanently delete " + count + " selected menu item(s)?",
                "Confirm Bulk Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                return;
            }

            string enteredPin = PromptOwnerPin();
            if (enteredPin == null) return;

            string validPin = "1234";
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    object val = new SqlCommand("SELECT TOP 1 manager_pin FROM dbo.restaurant_settings WHERE id = 1", conn).ExecuteScalar();
                    string dbPin = val?.ToString().Trim();
                    if (!string.IsNullOrEmpty(dbPin)) validPin = dbPin;
                }
            }
            catch { }

            if (enteredPin != validPin)
            {
                MessageBox.Show("Invalid Store Owner PIN.", "Authorization Failed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int deletedCount = 0;
            int skippedLinkedCount = 0;

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    foreach (int id in _selectedMenuIds)
                    {
                        try
                        {
                            using (SqlCommand cmd = new SqlCommand("DELETE FROM menu_items WHERE id = @id", conn))
                            {
                                cmd.Parameters.AddWithValue("@id", id);
                                deletedCount += cmd.ExecuteNonQuery();
                            }
                        }
                        catch
                        {
                            skippedLinkedCount++;
                        }
                    }
                }

                SetMultiSelectMode(false);
                LoadMenuItemsAsync();

                if (skippedLinkedCount > 0)
                {
                    MessageBox.Show(
                        deletedCount + " item(s) deleted.\n" +
                        skippedLinkedCount + " item(s) could not be deleted because they are linked to past order receipts.",
                        "Bulk Delete Summary",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    ShowMenuToast(deletedCount + " menu item(s) removed.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error during bulk delete: " + ex.Message, "Delete Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string PromptOwnerPin()
        {
            using (frmOwnerPinModal modal = new frmOwnerPinModal())
            {
                return modal.ShowDialog(this) == DialogResult.OK ? modal.EnteredPin : null;
            }
        }

        private void EnsureRestaurantMenuOrder(SqlConnection conn)
        {
            try
            {
                string sql = @"
IF COL_LENGTH('dbo.menu_categories', 'sort_order') IS NULL
    ALTER TABLE dbo.menu_categories ADD sort_order INT NOT NULL DEFAULT 50;

UPDATE dbo.menu_categories SET sort_order = 1 WHERE sort_order = 50 AND (name LIKE '%Appetizer%' OR name LIKE '%Starter%');
UPDATE dbo.menu_categories SET sort_order = 2 WHERE sort_order = 50 AND (name LIKE '%Main%');
UPDATE dbo.menu_categories SET sort_order = 3 WHERE sort_order = 50 AND (name LIKE '%Platter%' OR name LIKE '%Boodle%');
UPDATE dbo.menu_categories SET sort_order = 4 WHERE sort_order = 50 AND (name LIKE '%Pasta%' OR name LIKE '%Noodle%');
UPDATE dbo.menu_categories SET sort_order = 5 WHERE sort_order = 50 AND (name LIKE '%Rice%' OR name LIKE '%Breakfast%');
UPDATE dbo.menu_categories SET sort_order = 6 WHERE sort_order = 50 AND (name LIKE '%Dessert%');
UPDATE dbo.menu_categories SET sort_order = 7 WHERE sort_order = 50 AND (name LIKE '%Coffee%' OR name LIKE '%Frappe%');
UPDATE dbo.menu_categories SET sort_order = 99 WHERE (name LIKE '%Beverage%' OR name LIKE '%Drink%');";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }
        }

        private void ShowMenuToast(string message)
        {
            ToastNotification.Show(this, message);
        }

        private void EnableDoubleBuffer(Control ctrl)
        {
            if (ctrl == null) return;
            try
            {
                typeof(Control).InvokeMember("DoubleBuffered",
                    System.Reflection.BindingFlags.SetProperty |
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.NonPublic,
                    null, ctrl, new object[] { true });
            }
            catch { }
        }

        private void ConfigureRoundedMenuGrid()
        {
            if (flpMenuItemSection == null || flpMenuItemSection.Parent == null) return;

            if (_menuGridWrapper == null || _menuGridWrapper.IsDisposed)
            {
                _menuGridWrapper = new Guna2Panel
                {
                    Location = flpMenuItemSection.Location,
                    Size = flpMenuItemSection.Size,
                    Anchor = flpMenuItemSection.Anchor,
                    BorderRadius = 18,
                    BorderThickness = 0,
                    FillColor = _designerSectionBg,
                    Padding = new Padding(4)
                };

                Control originalParent = flpMenuItemSection.Parent;
                originalParent.Controls.Add(_menuGridWrapper);
                _menuGridWrapper.BringToFront();

                flpMenuItemSection.Parent = _menuGridWrapper;
                flpMenuItemSection.Dock = DockStyle.Fill;
                flpMenuItemSection.BackColor = _designerSectionBg;
                flpMenuItemSection.Padding = new Padding(4);
                flpMenuItemSection.AutoScroll = true;
                EnableDoubleBuffer(flpMenuItemSection);
            }
        }

        private void MenuGrid_MouseWheel(object sender, MouseEventArgs e)
        {
            if (flpMenuItemSection == null || !flpMenuItemSection.VerticalScroll.Visible) return;

            if (!_menuGridScrollTimer.Enabled)
            {
                _menuGridTargetY = -flpMenuItemSection.AutoScrollPosition.Y;
            }

            int maxScroll = Math.Max(0, flpMenuItemSection.VerticalScroll.Maximum - flpMenuItemSection.VerticalScroll.LargeChange + 1);
            _menuGridTargetY = Math.Max(0, Math.Min(maxScroll, _menuGridTargetY - (e.Delta * 2 / 3)));

            if (!_menuGridScrollTimer.Enabled)
            {
                _menuGridScrollTimer.Start();
            }

            if (e is HandledMouseEventArgs hme) hme.Handled = true;
        }

        private void AttachGridWheelRecursive(Control target)
        {
            if (target == null) return;
            target.MouseWheel -= MenuGrid_MouseWheel;
            target.MouseWheel += MenuGrid_MouseWheel;
            foreach (Control child in target.Controls)
            {
                AttachGridWheelRecursive(child);
            }
        }

        private void ConfigureHorizontalCategoryBar()
        {
            if (flpMenuCatSection.Parent == null) return;

            if (_menuCatViewport == null || _menuCatViewport.IsDisposed)
            {
                _menuCatViewport = new Panel
                {
                    Location = flpMenuCatSection.Location,
                    Size = new Size(flpMenuCatSection.Width, 46),
                    BackColor = _designerSectionBg,
                    Anchor = flpMenuCatSection.Anchor
                };
                EnableDoubleBuffer(_menuCatViewport);
                flpMenuCatSection.Parent.Controls.Add(_menuCatViewport);
                _menuCatViewport.BringToFront();
                _menuCatViewport.MouseWheel += CategoryBar_MouseWheel;
                flpMenuCatSection.Visible = false;
            }
            else
            {
                _menuCatViewport.Location = flpMenuCatSection.Location;
                _menuCatViewport.Width = flpMenuCatSection.Width;
            }

            if (_menuCatTrack == null || _menuCatTrack.IsDisposed)
            {
                _menuCatTrack = new Panel
                {
                    Location = new Point(4, 0),
                    Height = 46,
                    BackColor = Color.Transparent
                };
                EnableDoubleBuffer(_menuCatTrack);
                _menuCatViewport.Controls.Add(_menuCatTrack);
                _menuCatTrack.MouseWheel += CategoryBar_MouseWheel;
            }

            if (_catHScroll == null || _catHScroll.IsDisposed)
            {
                _catHScroll = new Guna2HScrollBar
                {
                    Height = 8,
                    FillColor = Color.FromArgb(245, 224, 200),
                    ThumbColor = Color.FromArgb(249, 115, 22),
                    BorderRadius = 4,
                    RightToLeft = RightToLeft.No,
                    Minimum = 0,
                    Maximum = 100,
                    SmallChange = 25,
                    LargeChange = 70,
                    Cursor = Cursors.Hand
                };
                flpMenuCatSection.Parent.Controls.Add(_catHScroll);
                _catHScroll.Scroll += (s, e) => SyncMenuPillsToScrollBar();
                _catHScroll.ValueChanged += (s, e) => SyncMenuPillsToScrollBar();
            }

            _catHScroll.Location = new Point(_menuCatViewport.Left, _menuCatViewport.Bottom + 3);
            _catHScroll.Width = _menuCatViewport.Width;
            _catHScroll.BringToFront();
            UpdateMenuCategoryScrollRange();

            Control designerBtn = FindControlByNameRecursive(this, "btnSelectMultiple");
            if (designerBtn != null) designerBtn.BringToFront();

            Control gridTarget = (Control)_menuGridWrapper ?? flpMenuItemSection;
            int minTopFromCat = _menuCatViewport.Bottom + 15;
            int minTopFromSelectBtn = (designerBtn != null && designerBtn.Top > _menuCatViewport.Bottom)
                ? designerBtn.Bottom + 10
                : minTopFromCat;
            int desiredGridTop = Math.Max(minTopFromCat, minTopFromSelectBtn);

            if (gridTarget.Top < desiredGridTop)
            {
                int diff = desiredGridTop - gridTarget.Top;
                gridTarget.Top = desiredGridTop;
                gridTarget.Height = Math.Max(200, gridTarget.Height - diff);
            }
        }

        private void UpdateMenuCategoryScrollRange()
        {
            if (_menuCatTrack == null || _menuCatViewport == null) return;

            int x = 4;
            foreach (Control pill in _menuCatTrack.Controls)
            {
                int textW = TextRenderer.MeasureText(pill.Text.Replace("&&", "&"), pill.Font).Width + 30;
                int w = Math.Max(50, Math.Max(pill.PreferredSize.Width, textW));
                pill.AutoSize = false;
                pill.Size = new Size(w, 34);
                pill.Location = new Point(x, (_menuCatViewport.Height - pill.Height) / 2);
                x += w + 10;
            }
            _menuCatTrack.Width = Math.Max(_menuCatViewport.Width, x + 6);

            if (_catHScroll == null) return;

            int overflow = Math.Max(0, _menuCatTrack.Width - _menuCatViewport.ClientSize.Width);
            _catHScroll.Visible = (overflow > 0);
            if (overflow > 0)
            {
                _catHScroll.Minimum = 0;
                _catHScroll.Maximum = overflow + _catHScroll.LargeChange;
                _catHScroll.Value = Math.Min(_catHScroll.Value, overflow);
                _catHScroll.BringToFront();
            }
            else
            {
                _catHScroll.Value = 0;
            }
            SyncMenuPillsToScrollBar();
        }

        private void SyncMenuPillsToScrollBar()
        {
            if (_menuCatTrack == null) return;
            int offset = (_catHScroll != null && _catHScroll.Visible) ? _catHScroll.Value : 0;
            _menuCatTrack.Left = 4 - offset;
        }

        private void CategoryBar_MouseWheel(object sender, MouseEventArgs e)
        {
            if (_catHScroll == null || !_catHScroll.Visible) return;
            int maxScroll = Math.Max(0, _catHScroll.Maximum - _catHScroll.LargeChange);
            int nextVal = _catHScroll.Value - (e.Delta / 2);
            _catHScroll.Value = Math.Max(0, Math.Min(maxScroll, nextVal));
            SyncMenuPillsToScrollBar();
        }

        private void Menu_Load(object sender, EventArgs e)
        {
            ConfigureRoundedMenuGrid();
            ConfigureHorizontalCategoryBar();
            LoadCategoriesAsync();
            LoadMenuItemsAsync();
        }

        private int GetFourColumnCardWidth()
        {
            int availW = flpMenuItemSection.ClientSize.Width;
            if (availW <= 200) return 210;

            int usableW = availW - 8 - 48 - 8;
            return Math.Max(150, usableW / 4);
        }

        private void ResizeMenuCards()
        {
            int targetW = GetFourColumnCardWidth();
            flpMenuItemSection.SuspendLayout();
            foreach (Control c in flpMenuItemSection.Controls)
            {
                if (c is ucMenuFoodCard card && card.Width != targetW)
                {
                    card.MinimumSize = new Size(150, 0);
                    card.Width = targetW;
                }
            }
            flpMenuItemSection.ResumeLayout(false);
            ConfigureHorizontalCategoryBar();
        }

        public void LoadCategories()
        {
            LoadCategoriesAsync();
        }

        public async void LoadCategoriesAsync()
        {
            if (this.IsDisposed) return;
            ConfigureHorizontalCategoryBar();

            try
            {
                var cats = await Task.Run(() =>
                {
                    var list = new List<(int id, string name)>();
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        EnsureRestaurantMenuOrder(conn);

                        string query = "SELECT id, name FROM menu_categories ORDER BY ISNULL(sort_order, 50) ASC, id ASC";
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                list.Add((Convert.ToInt32(r["id"]), r["name"].ToString()));
                            }
                        }
                    }
                    return list;
                });

                if (this.IsDisposed) return;

                _menuCatTrack.SuspendLayout();
                while (_menuCatTrack.Controls.Count > 0)
                {
                    Control oldTab = _menuCatTrack.Controls[0];
                    _menuCatTrack.Controls.RemoveAt(0);
                    oldTab.Dispose();
                }
                _menuCatTrack.Controls.Add(CreateCategoryTab(0, "All"));
                foreach (var c in cats)
                {
                    _menuCatTrack.Controls.Add(CreateCategoryTab(c.id, c.name));
                }
                _menuCatTrack.ResumeLayout(true);
                UpdateMenuCategoryScrollRange();
            }
            catch { }
        }

        private Guna2Button CreateCategoryTab(int catId, string name)
        {
            Guna2Button btn = new Guna2Button
            {
                Text = (name ?? "").Replace("&", "&&"),
                AutoSize = true,
                Height = 34,
                BorderRadius = 17,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ButtonMode = Guna.UI2.WinForms.Enums.ButtonMode.RadioButton,
                Checked = (_selectedCategoryId == catId),
                FillColor = Color.White,
                ForeColor = Color.DimGray,
                BorderThickness = 1,
                BorderColor = Color.Gainsboro,
                Margin = new Padding(0),
                Cursor = Cursors.Hand
            };

            btn.CheckedState.FillColor = Color.FromArgb(249, 115, 22);
            btn.CheckedState.ForeColor = Color.White;
            btn.CheckedState.BorderColor = Color.FromArgb(249, 115, 22);

            btn.MouseWheel += CategoryBar_MouseWheel;

            btn.Click += (s, e) =>
            {
                if (_selectedCategoryId != catId)
                {
                    _selectedCategoryId = catId;
                    LoadMenuItemsAsync();
                }
            };

            return btn;
        }

        public void LoadMenuItems()
        {
            LoadMenuItemsAsync();
        }

        public async void LoadMenuItemsAsync()
        {
            if (_isLoadingItems || this.IsDisposed) return;
            _isLoadingItems = true;

            int catId = _selectedCategoryId;
            string search = txtSearchMenu.Text.Trim();
            int cardW = GetFourColumnCardWidth();

            try
            {
                var items = await Task.Run(() =>
                {
                    var list = new List<MenuItemDto>();
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        string query = @"
                            SELECT 
                                m.id, 
                                m.name, 
                                m.price, 
                                ISNULL(m.stock, 0) AS stock, 
                                ISNULL(m.image_url, '') AS image_url,
                                ISNULL(c.name, 'Uncategorized') AS category_name
                            FROM menu_items m
                            LEFT JOIN menu_categories c ON m.category_id = c.id
                            WHERE (@catId = 0 OR m.category_id = @catId)
                              AND (@search = '' OR m.name LIKE '%' + @search + '%')
                            ORDER BY ISNULL(c.sort_order, 50) ASC, m.id ASC";

                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@catId", catId);
                            cmd.Parameters.AddWithValue("@search", search);

                            using (SqlDataReader r = cmd.ExecuteReader())
                            {
                                while (r.Read())
                                {
                                    string imgUrl = r["image_url"].ToString();
                                    // Pre-decode thumbnail in background thread so UI thread is 0ms instant!
                                    ucMenuFoodCard.PreloadMenuThumbnail(imgUrl);

                                    list.Add(new MenuItemDto
                                    {
                                        Id = Convert.ToInt32(r["id"]),
                                        Name = r["name"].ToString(),
                                        CategoryName = r["category_name"].ToString(),
                                        Price = Convert.ToDecimal(r["price"]),
                                        Stock = Convert.ToInt32(r["stock"]),
                                        ImageUrl = imgUrl
                                    });
                                }
                            }
                        }
                    }
                    return list;
                });

                if (this.IsDisposed) return;

                _menuGridScrollTimer?.Stop();
                _menuGridTargetY = 0;

                flpMenuItemSection.SuspendLayout();

                while (flpMenuItemSection.Controls.Count > 0)
                {
                    Control oldCard = flpMenuItemSection.Controls[0];
                    flpMenuItemSection.Controls.RemoveAt(0);
                    oldCard.Dispose();
                }

                flpMenuItemSection.AutoScrollPosition = new Point(0, 0);

                var newCards = new Control[items.Count];
                for (int i = 0; i < items.Count; i++)
                {
                    var dto = items[i];
                    ucMenuFoodCard card = new ucMenuFoodCard
                    {
                        MinimumSize = new Size(150, 0),
                        Width = cardW,
                        Margin = new Padding(6)
                    };
                    card.BindMenuItem(dto.Id, dto.Name, dto.CategoryName, dto.Price, dto.Stock, dto.ImageUrl, _isAdmin);

                    int capturedId = dto.Id;
                    string capturedName = dto.Name;

                    card.OnDeleteClicked += (s, e) => DeleteMenuItem(capturedId, capturedName);
                    card.OnEditClicked += (s, e) =>
                    {
                        using (frmAddMenu editModal = new frmAddMenu(capturedId))
                        {
                            if (editModal.ShowDialog() == DialogResult.OK)
                            {
                                LoadMenuItemsAsync();
                                ShowMenuToast("'" + capturedName + "' has been updated.");
                            }
                        }
                    };

                    AttachCardMultiSelectSupport(card, capturedId);
                    AttachGridWheelRecursive(card);
                    newCards[i] = card;
                }

                flpMenuItemSection.Controls.AddRange(newCards);
                UpdateMultiSelectCounterUI();
                flpMenuItemSection.ResumeLayout(true);
            }
            catch (Exception ex)
            {
                if (!this.IsDisposed)
                {
                    MessageBox.Show("Error loading menu items: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            finally
            {
                _isLoadingItems = false;
            }
        }

        private void DeleteMenuItem(int id, string itemName)
        {
            if (MessageBox.Show("Are you sure you want to delete '" + itemName + "'?", "Delete Dish", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM menu_items WHERE id = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadMenuItemsAsync();
                    ShowMenuToast("'" + itemName + "' was removed from the menu.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Cannot delete item (it may be linked to past orders): " + ex.Message, "Delete Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
