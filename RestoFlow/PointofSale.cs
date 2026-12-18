using System;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class PointofSale : UserControl
    {
        private int _selectedCategoryId = 0;
        private string _orderType = "Dine-in";
        private string _paymentMethod = "Cash";
        private Guna2HScrollBar _posCatHScroll;
        private Panel _posCatTrack;
        private Panel _posCatViewport;
        private decimal _subtotal = 0m;
        private decimal _discountAmount = 0m;
        private decimal _grandTotal = 0m;
        private string _discountLabel = "None";
        private bool _layoutAdjusted = false;
        private bool _isLoadingGrid = false;
        private bool _posLoadedOnce = false;
        private readonly Timer _searchDebounceTimer;
        private Timer _posGridScrollTimer;
        private int _posGridTargetY = 0;
        private readonly Font _cartRowFont = new Font("Segoe UI", 8.5F, FontStyle.Regular);

        private readonly Hashtable _posCardLookup = new Hashtable();
        private readonly Hashtable _cardVariants = new Hashtable();

        private string _restaurantName = "RESTOFLOW STORE";
        private string _restaurantAddress = "";
        private string _restaurantContact = "";
        private string _receiptFooter = "Thank you for your purchase!";

        private class PosFoodDto
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public decimal Price { get; set; }
            public int Stock { get; set; }
            public string ImageUrl { get; set; }
        }

        private class CategoryDto
        {
            public int Id { get; set; }
            public string Name { get; set; }
        }

        private class FoodGroupHolder
        {
            public string BaseName { get; set; }
            public string ImageUrl { get; set; }
            public ArrayList Variants { get; set; } = new ArrayList();
        }

        public PointofSale()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            ThemeHelper.EnableDoubleBuffer(this);
            ThemeHelper.EnableDoubleBuffer(flpPosMenuGrid);
            ThemeHelper.EnableDoubleBuffer(flpPosCartItem);

            ConfigurePosCategoryBar();
            ApplyNonVatAndAccountabilityLayout();
            EnableSmoothPosGridScroll();

            _searchDebounceTimer = new Timer { Interval = 250 };
            _searchDebounceTimer.Tick += (s, e) =>
            {
                _searchDebounceTimer.Stop();
                LoadMenuGridAsync();
            };

            this.Load += PointofSale_Load;
            this.SizeChanged += (s, e) => FitPosBoundsToViewport();
            flpPosMenuGrid.Resize += (s, e) => ResizePosMenuCards();
            WireUpEvents();
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible && _posLoadedOnce)
                {
                    FitPosBoundsToViewport();
                    LoadRestaurantSettingsAsync();
                    LoadNextOrderNumberAsync();
                    LoadMenuGridAsync();
                }
            };
        }

        private void EnableSmoothPosGridScroll()
        {
            if (flpPosMenuGrid == null) return;

            _posGridScrollTimer = new Timer { Interval = 15 };
            _posGridScrollTimer.Tick += (s, e) =>
            {
                if (this.IsDisposed || flpPosMenuGrid == null || !flpPosMenuGrid.VerticalScroll.Visible)
                {
                    _posGridScrollTimer.Stop();
                    return;
                }

                int currentY = -flpPosMenuGrid.AutoScrollPosition.Y;
                int diff = _posGridTargetY - currentY;
                if (Math.Abs(diff) <= 1)
                {
                    flpPosMenuGrid.AutoScrollPosition = new Point(0, _posGridTargetY);
                    _posGridScrollTimer.Stop();
                    return;
                }

                int step = (int)Math.Round(diff * 0.28);
                if (step == 0) step = diff > 0 ? 1 : -1;
                flpPosMenuGrid.AutoScrollPosition = new Point(0, currentY + step);
            };

            flpPosMenuGrid.MouseWheel += PosGrid_MouseWheel;
        }

        private void PosGrid_MouseWheel(object sender, MouseEventArgs e)
        {
            if (flpPosMenuGrid == null || !flpPosMenuGrid.VerticalScroll.Visible) return;

            if (!_posGridScrollTimer.Enabled)
            {
                _posGridTargetY = -flpPosMenuGrid.AutoScrollPosition.Y;
            }

            int maxScroll = Math.Max(0, flpPosMenuGrid.VerticalScroll.Maximum - flpPosMenuGrid.VerticalScroll.LargeChange + 1);
            _posGridTargetY = Math.Max(0, Math.Min(maxScroll, _posGridTargetY - (e.Delta * 2 / 3)));

            if (!_posGridScrollTimer.Enabled)
            {
                _posGridScrollTimer.Start();
            }

            if (e is HandledMouseEventArgs hme) hme.Handled = true;
        }

        private void AttachPosGridWheelRecursive(Control target)
        {
            if (target == null) return;
            target.MouseWheel -= PosGrid_MouseWheel;
            target.MouseWheel += PosGrid_MouseWheel;
            foreach (Control child in target.Controls)
            {
                AttachPosGridWheelRecursive(child);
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

        private void FitPosBoundsToViewport()
        {
            if (this.Parent == null) return;
            int visibleH = this.Parent.ClientSize.Height;
            if (visibleH <= 200) return;

            if (this.Height != visibleH)
                this.Height = visibleH;

            if (flpPosMenuGrid != null)
            {
                int gridBottomMargin = 16;
                flpPosMenuGrid.Height = Math.Max(220, visibleH - flpPosMenuGrid.Top - gridBottomMargin);
            }

            Control rightPanel = flpPosCartItem?.Parent;
            if (rightPanel != null && rightPanel != this)
            {
                int targetRightH = visibleH - rightPanel.Top - 14;
                int diff = rightPanel.Height - targetRightH;
                if (diff > 4 && flpPosCartItem != null)
                {
                    rightPanel.Height = targetRightH;
                    foreach (Control c in rightPanel.Controls)
                    {
                        if (c.Top > flpPosCartItem.Bottom - diff)
                        {
                            c.Top -= diff;
                        }
                    }
                    flpPosCartItem.Height = Math.Max(90, flpPosCartItem.Height - diff);
                }
            }
        }

        private void ApplyNonVatAndAccountabilityLayout()
        {
            FitPosBoundsToViewport();

            if (lblVatpercentage != null) lblVatpercentage.Visible = false;
            if (lblVat != null) lblVat.Visible = false;

            if (flpPosCartItem != null)
            {
                flpPosCartItem.BackColor = Color.White;
                ThemeHelper.EnableDoubleBuffer(flpPosCartItem);
            }

            Control rightPanel = flpPosCartItem?.Parent;
            if (rightPanel != null)
            {
                foreach (Control c in rightPanel.Controls)
                {
                    if (c is Label lbl && !string.IsNullOrWhiteSpace(lbl.Text))
                    {
                        string t = lbl.Text.Trim().ToLower();
                        if (t.Contains("table") || t.Contains("waiter") || t.Contains("vat") || t.Contains("cashier"))
                        {
                            lbl.Visible = false;
                        }
                    }
                }

                if (!_layoutAdjusted && txtCustomerName != null && flpPosCartItem != null)
                {
                    int targetCartTop = txtCustomerName.Bottom + 10;
                    int delta = flpPosCartItem.Top - targetCartTop;
                    if (delta > 6)
                    {
                        _layoutAdjusted = true;
                        flpPosCartItem.Top = targetCartTop;
                        flpPosCartItem.Height += delta;
                    }
                }

                if (label2 != null && flpPosCartItem != null)
                {
                    label2.BackColor = Color.White;
                    label2.Top = flpPosCartItem.Top + (flpPosCartItem.Height / 2) - (label2.Height / 2);
                    label2.Left = flpPosCartItem.Left + (flpPosCartItem.Width / 2) - (label2.Width / 2);
                    label2.BringToFront();
                }
            }
        }
        private void ShowPosToast(string message)
        {
            ToastNotification.Show(this, message);
        }
        private void ConfigurePosCategoryBar()
        {
            flpPosCategories.WrapContents = false;
            flpPosCategories.AutoScroll = false;
            flpPosCategories.Height = 42;
            flpPosCategories.Padding = new Padding(0);
            flpPosCategories.MouseWheel -= PosCategoryBar_MouseWheel;
            flpPosCategories.MouseWheel += PosCategoryBar_MouseWheel;
            if (_posCatViewport == null || _posCatViewport.IsDisposed)
            {
                _posCatViewport = new Panel
                {
                    Width = flpPosCategories.ClientSize.Width,
                    Height = 42,
                    Margin = new Padding(0),
                    BackColor = Color.Transparent
                };
                EnableDoubleBuffer(_posCatViewport);
                flpPosCategories.Controls.Clear();
                flpPosCategories.Controls.Add(_posCatViewport);
                _posCatViewport.MouseWheel += PosCategoryBar_MouseWheel;
            }
            else
            {
                _posCatViewport.Width = flpPosCategories.ClientSize.Width;
            }
            if (_posCatTrack == null || _posCatTrack.IsDisposed)
            {
                _posCatTrack = new Panel
                {
                    Location = new Point(4, 0),
                    Height = 42,
                    BackColor = Color.Transparent
                };
                EnableDoubleBuffer(_posCatTrack);
                _posCatViewport.Controls.Add(_posCatTrack);
                _posCatTrack.MouseWheel += PosCategoryBar_MouseWheel;
            }
            else if (!_posCatViewport.Controls.Contains(_posCatTrack))
            {
                _posCatViewport.Controls.Add(_posCatTrack);
            }
            if (_posCatHScroll == null && flpPosCategories.Parent != null)
            {
                _posCatHScroll = new Guna2HScrollBar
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
                flpPosCategories.Parent.Controls.Add(_posCatHScroll);
                _posCatHScroll.Scroll += (s, e) => SyncPosPillsToScrollBar();
                _posCatHScroll.ValueChanged += (s, e) => SyncPosPillsToScrollBar();
            }
            if (_posCatHScroll != null)
            {
                _posCatHScroll.Location = new Point(flpPosCategories.Left, flpPosCategories.Bottom + 3);
                _posCatHScroll.Width = flpPosCategories.Width;
                _posCatHScroll.BringToFront();
                UpdatePosCategoryScrollRange();
            }
            int desiredGridTop = flpPosCategories.Bottom + 10;
            int diffY = flpPosMenuGrid.Top - desiredGridTop;
            if (diffY != 0)
            {
                flpPosMenuGrid.Top = desiredGridTop;
            }
            FitPosBoundsToViewport();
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
        private void SyncPosPillsToScrollBar()
        {
            if (_posCatTrack == null) return;
            int offset = (_posCatHScroll != null && _posCatHScroll.Visible) ? _posCatHScroll.Value : 0;
            _posCatTrack.Left = 4 - offset;
        }
        private void PosCategoryBar_MouseWheel(object sender, MouseEventArgs e)
        {
            if (e is HandledMouseEventArgs he) he.Handled = true;
            if (_posCatHScroll == null || !_posCatHScroll.Visible) return;
            int maxScroll = Math.Max(0, _posCatHScroll.Maximum - _posCatHScroll.LargeChange);
            int nextVal = _posCatHScroll.Value - (e.Delta / 2);
            _posCatHScroll.Value = Math.Max(0, Math.Min(maxScroll, nextVal));
            SyncPosPillsToScrollBar();
        }
        private void UpdatePosCategoryScrollRange()
        {
            if (_posCatTrack == null || _posCatViewport == null) return;
            int x = 4;
            foreach (Control pill in _posCatTrack.Controls)
            {
                int textW = TextRenderer.MeasureText(pill.Text.Replace("&&", "&"), pill.Font).Width + 28;
                int w = Math.Max(46, Math.Max(pill.PreferredSize.Width, textW));
                pill.AutoSize = false;
                pill.Size = new Size(w, 32);
                pill.Location = new Point(x, (_posCatViewport.Height - pill.Height) / 2);
                x += w + 8;
            }
            _posCatTrack.Width = Math.Max(_posCatViewport.ClientSize.Width, x + 6);
            if (_posCatHScroll == null) return;
            int overflow = Math.Max(0, _posCatTrack.Width - _posCatViewport.ClientSize.Width);
            _posCatHScroll.Visible = (overflow > 0);
            if (overflow > 0)
            {
                _posCatHScroll.Minimum = 0;
                _posCatHScroll.Maximum = overflow + _posCatHScroll.LargeChange;
                _posCatHScroll.Value = Math.Min(_posCatHScroll.Value, overflow);
                _posCatHScroll.BringToFront();
            }
            else
            {
                _posCatHScroll.Value = 0;
            }
            SyncPosPillsToScrollBar();
        }
        private void PointofSale_Load(object sender, EventArgs e)
        {
            FitPosBoundsToViewport();
            ConfigurePosCategoryBar();
            ApplyNonVatAndAccountabilityLayout();
            LoadRestaurantSettingsAsync();
            LoadNextOrderNumberAsync();
            LoadCategoriesAsync();
            LoadMenuGridAsync();
            SelectOrderType("Dine-in");
            SwitchPaymentMethod("Cash");
            UpdateDiscountButtonUI();
            RecalculateTotals();
            _posLoadedOnce = true;
        }
        private int GetFourColumnPosCardWidth()
        {
            int availW = flpPosMenuGrid.ClientSize.Width;
            if (availW <= 200) return 150;
            int cardW = (availW - 16 - 18 - 48) / 4;
            return Math.Max(135, cardW);
        }
        private void ResizePosMenuCards()
        {
            int targetW = GetFourColumnPosCardWidth();
            flpPosMenuGrid.SuspendLayout();
            foreach (Control c in flpPosMenuGrid.Controls)
            {
                if (c is ucAdminFoodCard card && card.Width != targetW)
                {
                    card.Width = targetW;
                }
            }
            flpPosMenuGrid.ResumeLayout(false);
            ConfigurePosCategoryBar();
        }
        private async void LoadRestaurantSettingsAsync()
        {
            try
            {
                var info = await Task.Run(() =>
                {
                    AppSession.Instance.RefreshSettings();
                    string name = string.IsNullOrWhiteSpace(AppSession.Instance.RestaurantName) ? "RESTOFLOW STORE" : AppSession.Instance.RestaurantName;
                    string footer = string.IsNullOrWhiteSpace(AppSession.Instance.ReceiptFooter) ? "Thank you for your purchase!" : AppSession.Instance.ReceiptFooter;
                    string addr = "";
                    string contact = "";
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 ISNULL(address, '') AS address, ISNULL(contact_number, '') AS contact_number FROM dbo.restaurant_settings WHERE id = 1", conn))
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                addr = r["address"].ToString().Trim();
                                contact = r["contact_number"].ToString().Trim();
                            }
                        }
                    }
                    return (name, addr, contact, footer);
                });
                if (!this.IsDisposed)
                {
                    _restaurantName = info.name;
                    _restaurantAddress = info.addr;
                    _restaurantContact = info.contact;
                    _receiptFooter = info.footer;
                }
            }
            catch { }
        }
        private void WireUpEvents()
        {
            txtSearchItems.TextChanged += (s, e) =>
            {
                _searchDebounceTimer.Stop();
                _searchDebounceTimer.Start();
            };
            lblDiscountBadge.Click += (s, e) => OpenDiscountModal();
            txtRefNumber.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true;
                }
            };
            flpPosCartItem.SizeChanged += (s, e) => FitCartItemsWidth();
            flpPosCartItem.Layout += (s, e) => FitCartItemsWidth();
            numAmountReceived.Maximum = 99999999m;
            numAmountReceived.DecimalPlaces = 0;
            numAmountReceived.ValueChanged += (s, e) => ValidateCashPayment();
            numAmountReceived.KeyUp += (s, e) =>
            {
                if (decimal.TryParse(numAmountReceived.Text, out decimal typedVal))
                {
                    ValidateCashPaymentWithAmount(Math.Min(numAmountReceived.Maximum, Math.Max(0, typedVal)));
                }
            };
            numAmountReceived.Leave += (s, e) =>
            {
                if (decimal.TryParse(numAmountReceived.Text, out decimal typedVal))
                {
                    numAmountReceived.Value = Math.Min(numAmountReceived.Maximum, Math.Max(0, typedVal));
                }
                ValidateCashPayment();
            };
            btnClear.Click += (s, e) => ClearOrder();
            btnCheckout.Click += btnCheckout_Click;
            btnCash.ButtonMode = Guna.UI2.WinForms.Enums.ButtonMode.DefaultButton;
            btnCard.ButtonMode = Guna.UI2.WinForms.Enums.ButtonMode.DefaultButton;
            btnGCash.ButtonMode = Guna.UI2.WinForms.Enums.ButtonMode.DefaultButton;
            btnCash.Click -= btnCash_Click;
            btnCash.Click += btnCash_Click;
            btnCard.Click -= btnCard_Click;
            btnCard.Click += btnCard_Click;
            btnGCash.Click -= btnGCash_Click;
            btnGCash.Click += btnGCash_Click;
            if (btnCheckout.Parent is ScrollableControl sc1)
            {
                sc1.AutoScroll = false;
                if (sc1.Parent is ScrollableControl sc2 && sc2 != this)
                    sc2.AutoScroll = false;
            }
        }
        private void FitCartItemsWidth()
        {
            if (flpPosCartItem == null) return;
            int sbSpace = flpPosCartItem.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 2;
            int targetW = Math.Max(160, flpPosCartItem.ClientSize.Width - sbSpace - 8);
            foreach (Control c in flpPosCartItem.Controls)
            {
                if (c is ucPosCartItem row)
                {
                    if (row.Width != targetW)
                        row.Width = targetW;
                    AdjustCartRowTextLayout(row);
                }
            }
        }
        private void AdjustCartRowTextLayout(Control row)
        {
            if (row == null || row.IsDisposed) return;
            int firstRightControlX = row.Width - 110;
            void FindControls(Control parent)
            {
                foreach (Control child in parent.Controls)
                {
                    string txt = (child.Text ?? "").Trim();
                    if (txt == "-" || txt == "+" || child is PictureBox)
                    {
                        int relX = row.PointToClient(child.PointToScreen(Point.Empty)).X;
                        if (relX > 40 && relX < firstRightControlX)
                            firstRightControlX = relX;
                    }
                    if (child.HasChildren) FindControls(child);
                }
            }
            FindControls(row);
            void FixLabels(Control parent)
            {
                foreach (Control child in parent.Controls)
                {
                    if (child is Label lbl && !lbl.Text.StartsWith("₱") && !int.TryParse(lbl.Text.Trim(), out _))
                    {
                        int relX = row.PointToClient(lbl.PointToScreen(Point.Empty)).X;
                        if (relX < firstRightControlX)
                        {
                            int maxTextW = Math.Max(55, firstRightControlX - relX - 8);
                            if (Math.Abs(lbl.Font.Size - 8.5F) > 0.1f)
                            {
                                lbl.Font = _cartRowFont;
                            }
                            lbl.AutoEllipsis = true;
                            lbl.AutoSize = false;
                            lbl.Width = maxTextW;
                        }
                    }
                    if (child.HasChildren) FixLabels(child);
                }
            }
            FixLabels(row);
        }
        private async void LoadNextOrderNumberAsync()
        {
            try
            {
                int nextId = await Task.Run(() =>
                {
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        return Convert.ToInt32(new SqlCommand("SELECT ISNULL(MAX(id), 1000) + 1 FROM orders", conn).ExecuteScalar());
                    }
                });
                if (!this.IsDisposed)
                {
                    foreach (Control c in this.Controls)
                    {
                        UpdateOrderNumberLabelRecursive(c, "#" + nextId);
                    }
                }
            }
            catch { }
        }
        private void UpdateOrderNumberLabelRecursive(Control parent, string formattedId)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Label lbl && string.Equals(lbl.Name, "lblOrderNumber", StringComparison.OrdinalIgnoreCase))
                {
                    lbl.Text = formattedId;
                    return;
                }
                if (c.HasChildren)
                {
                    UpdateOrderNumberLabelRecursive(c, formattedId);
                }
            }
        }
        private async void LoadCategoriesAsync()
        {
            if (this.IsDisposed) return;
            ConfigurePosCategoryBar();
            try
            {
                CategoryDto[] cats = await Task.Run(() =>
                {
                    ArrayList list = new ArrayList();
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
                                list.Add(new CategoryDto
                                {
                                    Id = Convert.ToInt32(r["id"]),
                                    Name = r["name"].ToString()
                                });
                            }
                        }
                    }
                    return (CategoryDto[])list.ToArray(typeof(CategoryDto));
                });
                if (this.IsDisposed) return;
                _posCatTrack.SuspendLayout();
                while (_posCatTrack.Controls.Count > 0)
                {
                    Control oldPill = _posCatTrack.Controls[0];
                    _posCatTrack.Controls.RemoveAt(0);
                    oldPill.Dispose();
                }
                _posCatTrack.Controls.Add(CreateCategoryPill(0, "All"));
                foreach (CategoryDto c in cats)
                {
                    _posCatTrack.Controls.Add(CreateCategoryPill(c.Id, c.Name));
                }
                _posCatTrack.ResumeLayout(true);
                UpdatePosCategoryScrollRange();
            }
            catch { }
        }
        private Guna2Button CreateCategoryPill(int catId, string name)
        {
            Guna2Button btn = new Guna2Button
            {
                Text = (name ?? "").Replace("&", "&&"),
                AutoSize = true,
                Height = 32,
                BorderRadius = 16,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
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
            btn.MouseWheel += PosCategoryBar_MouseWheel;
            btn.Click += (s, e) =>
            {
                if (_selectedCategoryId != catId)
                {
                    _selectedCategoryId = catId;
                    LoadMenuGridAsync();
                }
            };
            return btn;
        }
        private static (string baseName, string sizeLabel) ParseFoodVariant(string fullName)
        {
            string raw = (fullName ?? "").Trim();
            int openParen = raw.LastIndexOf('(');
            int closeParen = raw.LastIndexOf(')');
            if (openParen > 0 && closeParen > openParen)
            {
                string basePart = raw.Substring(0, openParen).Trim();
                string inside = raw.Substring(openParen + 1, closeParen - openParen - 1).Trim();
                return (basePart, inside);
            }
            return (raw, "Regular");
        }
        private async void LoadMenuGridAsync()
        {
            if (_isLoadingGrid || this.IsDisposed) return;
            _isLoadingGrid = true;
            int catId = _selectedCategoryId;
            string search = txtSearchItems.Text.Trim();
            int cardW = GetFourColumnPosCardWidth();
            try
            {
                PosFoodDto[] foods = await Task.Run(() =>
                {
                    ArrayList list = new ArrayList();
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        string query = @"
SELECT m.id, m.name, m.price, ISNULL(m.stock, 0) AS stock, m.image_url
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
                                    string imgUrl = r["image_url"] != DBNull.Value ? r["image_url"].ToString() : "";
                                    ucAdminFoodCard.PreloadPosThumbnail(imgUrl);
                                    list.Add(new PosFoodDto
                                    {
                                        Id = Convert.ToInt32(r["id"]),
                                        Name = r["name"].ToString(),
                                        Price = Convert.ToDecimal(r["price"]),
                                        Stock = Convert.ToInt32(r["stock"]),
                                        ImageUrl = imgUrl
                                    });
                                }
                            }
                        }
                    }
                    return (PosFoodDto[])list.ToArray(typeof(PosFoodDto));
                });
                if (this.IsDisposed) return;
                _posGridScrollTimer?.Stop();
                _posGridTargetY = 0;
                flpPosMenuGrid.SuspendLayout();
                while (flpPosMenuGrid.Controls.Count > 0)
                {
                    Control oldCard = flpPosMenuGrid.Controls[0];
                    flpPosMenuGrid.Controls.RemoveAt(0);
                    oldCard.Dispose();
                }
                _posCardLookup.Clear();
                _cardVariants.Clear();
                flpPosMenuGrid.AutoScrollPosition = new Point(0, 0);
                flpPosMenuGrid.Padding = new Padding(8, 8, 8, 32);
                flpPosMenuGrid.AutoScroll = true;
                ArrayList grouped = new ArrayList();
                Hashtable groupLookup = new Hashtable(StringComparer.OrdinalIgnoreCase);
                foreach (PosFoodDto dto in foods)
                {
                    var parsed = ParseFoodVariant(dto.Name);
                    PosSizeOption opt = new PosSizeOption
                    {
                        MenuItemId = dto.Id,
                        FullName = dto.Name,
                        SizeLabel = parsed.sizeLabel,
                        Price = dto.Price,
                        Stock = dto.Stock
                    };
                    if (groupLookup.ContainsKey(parsed.baseName))
                    {
                        FoodGroupHolder existingGrp = (FoodGroupHolder)groupLookup[parsed.baseName];
                        existingGrp.Variants.Add(opt);
                    }
                    else
                    {
                        FoodGroupHolder newGrp = new FoodGroupHolder
                        {
                            BaseName = parsed.baseName,
                            ImageUrl = dto.ImageUrl
                        };
                        newGrp.Variants.Add(opt);
                        groupLookup[parsed.baseName] = newGrp;
                        grouped.Add(newGrp);
                    }
                }
                Control[] newCards = new Control[grouped.Count];
                for (int i = 0; i < grouped.Count; i++)
                {
                    FoodGroupHolder grp = (FoodGroupHolder)grouped[i];
                    PosSizeOption[] sortedVariants = ((PosSizeOption[])grp.Variants.ToArray(typeof(PosSizeOption)))
                    .OrderBy(v => v.Price)
                    .ToArray();
                    PosSizeOption primary = sortedVariants[0];
                    int totalStock = sortedVariants.Sum(v => v.Stock);
                    string cardTitle = sortedVariants.Length > 1 ? grp.BaseName : primary.FullName;
                    ucAdminFoodCard card = new ucAdminFoodCard
                    {
                        Width = cardW,
                        Height = 315,
                        Margin = new Padding(6)
                    };
                    card.BindPosFood(primary.MenuItemId, cardTitle, primary.Price, totalStock, grp.ImageUrl);
                    string capturedBaseName = grp.BaseName;
                    card.OnFoodClicked += (s, e) => OnPosFoodCardClicked(card, capturedBaseName);
                    AttachPosGridWheelRecursive(card);
                    newCards[i] = card;
                    _cardVariants[card] = sortedVariants;
                    foreach (PosSizeOption v in sortedVariants)
                    {
                        _posCardLookup[v.MenuItemId] = card;
                    }
                }
                flpPosMenuGrid.Controls.AddRange(newCards);
                flpPosMenuGrid.ResumeLayout(true);
                RecalculateTotals();
            }
            catch { }
            finally
            {
                _isLoadingGrid = false;
            }
        }
        private void OnPosFoodCardClicked(ucAdminFoodCard card, string baseName)
        {
            if (!_cardVariants.ContainsKey(card))
            {
                AddVariantToCart(card.MenuItemId, card.ItemName, card.Price, card.OriginalStock, 1);
                return;
            }
            PosSizeOption[] variants = (PosSizeOption[])_cardVariants[card];
            if (variants == null || variants.Length == 0)
            {
                AddVariantToCart(card.MenuItemId, card.ItemName, card.Price, card.OriginalStock, 1);
                return;
            }
            if (variants.Length == 1)
            {
                PosSizeOption single = variants[0];
                AddVariantToCart(single.MenuItemId, single.FullName, single.Price, single.Stock, 1);
                return;
            }
            Hashtable cartQuantities = new Hashtable();
            foreach (Control ctrl in flpPosCartItem.Controls)
            {
                if (ctrl is ucPosCartItem ci)
                    cartQuantities[ci.MenuItemId] = ci.Quantity;
            }
            ArrayList liveOptions = new ArrayList();
            foreach (PosSizeOption v in variants)
            {
                int inCart = cartQuantities.ContainsKey(v.MenuItemId) ? (int)cartQuantities[v.MenuItemId] : 0;
                liveOptions.Add(new PosSizeOption
                {
                    MenuItemId = v.MenuItemId,
                    FullName = v.FullName,
                    SizeLabel = v.SizeLabel,
                    Price = v.Price,
                    Stock = Math.Max(0, v.Stock - inCart)
                });
            }
            using (frmSelectSizeModal modal = new frmSelectSizeModal(baseName, liveOptions))
            {
                if (modal.ShowDialog(this) == DialogResult.OK && modal.SelectedOption != null)
                {
                    PosSizeOption chosen = modal.SelectedOption;
                    PosSizeOption originalVariant = variants.FirstOrDefault(x => x.MenuItemId == chosen.MenuItemId);
                    int maxActualStock = originalVariant != null ? originalVariant.Stock : chosen.Stock;
                    AddVariantToCart(chosen.MenuItemId, chosen.FullName, chosen.Price, maxActualStock, modal.SelectedQuantity);
                }
            }
        }
        private void AddVariantToCart(int menuItemId, string fullName, decimal price, int maxAvailable, int addQty)
        {
            if (maxAvailable <= 0)
            {
                ModalBackdropHelper.ShowToast(fullName + " is out of stock.", isWarning: true);
                return;
            }
            foreach (Control ctrl in flpPosCartItem.Controls)
            {
                if (ctrl is ucPosCartItem existing && existing.MenuItemId == menuItemId)
                {
                    if (existing.Quantity >= maxAvailable)
                    {
                        ModalBackdropHelper.ShowToast($"Only {maxAvailable} left in stock for {fullName}.", isWarning: true);
                        return;
                    }
                    int allowedToAdd = Math.Min(addQty, maxAvailable - existing.Quantity);
                    for (int k = 0; k < allowedToAdd; k++)
                    {
                        existing.IncrementQty();
                    }
                    RecalculateTotals(menuItemId);
                    return;
                }
            }
            int initialQty = Math.Min(Math.Max(1, addQty), maxAvailable);
            int sbSpace = flpPosCartItem.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 2;
            ucPosCartItem cartRow = new ucPosCartItem
            {
                Width = Math.Max(160, flpPosCartItem.ClientSize.Width - sbSpace - 8),
                Margin = new Padding(2, 2, 2, 5)
            };
            cartRow.SetCartItem(menuItemId, fullName, price, initialQty, maxAvailable);
            cartRow.OnCartUpdated += (s, e) => RecalculateTotals(menuItemId);
            cartRow.OnItemRemoved += (s, e) =>
            {
                if (!ConfirmVoidCartItem(cartRow.ItemName, cartRow.Quantity)) return;
                flpPosCartItem.Controls.Remove(cartRow);
                cartRow.Dispose();
                FitCartItemsWidth();
                RecalculateTotals(menuItemId);
                ShowPosToast(cartRow.ItemName + " was voided from the order.");
            };
            flpPosCartItem.Controls.Add(cartRow);
            FitCartItemsWidth();
            RecalculateTotals(menuItemId);
        }
        private bool ConfirmVoidCartItem(string itemName, int qty)
        {
            using (frmVoidItemModal modal = new frmVoidItemModal(itemName, qty))
            {
                return modal.ShowDialog(this) == DialogResult.OK;
            }
        }
        private void UpdateDiscountButtonUI()
        {
            if (btnAddDiscount == null || lblDiscountBadge == null) return;
            if (_discountAmount > 0)
            {
                string cleanTitle = _discountLabel ?? "Discount";
                int parenIdx = cleanTitle.IndexOf("(-₱", StringComparison.OrdinalIgnoreCase);
                if (parenIdx > 0) cleanTitle = cleanTitle.Substring(0, parenIdx).Trim();
                if (cleanTitle.Contains("Senior")) cleanTitle = "Senior Citizen (20%)";
                else if (cleanTitle.Contains("PWD")) cleanTitle = "PWD (20%)";
                else if (cleanTitle.StartsWith("Gift Voucher", StringComparison.OrdinalIgnoreCase)) cleanTitle = "Gift Voucher";
                else if (cleanTitle.StartsWith("Service Recovery", StringComparison.OrdinalIgnoreCase)) cleanTitle = "Service Comp";
                lblDiscountBadge.Visible = false;
                btnAddDiscount.Text = cleanTitle + " (-₱" + _discountAmount.ToString("N2") + ")";
                btnAddDiscount.TextAlign = HorizontalAlignment.Center;
                btnAddDiscount.TextOffset = new Point(0, 0);
                btnAddDiscount.ForeColor = Color.FromArgb(194, 65, 12);
                btnAddDiscount.FillColor = Color.FromArgb(255, 247, 237);
                btnAddDiscount.BorderColor = Color.FromArgb(249, 115, 22);
            }
            else
            {
                btnAddDiscount.Text = "Add discount";
                btnAddDiscount.TextAlign = HorizontalAlignment.Left;
                btnAddDiscount.TextOffset = new Point(6, 0);
                btnAddDiscount.ForeColor = Color.FromArgb(30, 28, 26);
                btnAddDiscount.FillColor = Color.White;
                btnAddDiscount.BorderColor = Color.FromArgb(55, 50, 46);
                lblDiscountBadge.Text = "None";
                lblDiscountBadge.ForeColor = Color.DimGray;
                lblDiscountBadge.BackColor = Color.White;
                lblDiscountBadge.AutoSize = true;
                lblDiscountBadge.Left = btnAddDiscount.Right - lblDiscountBadge.Width - 14;
                lblDiscountBadge.Top = btnAddDiscount.Top + (btnAddDiscount.Height - lblDiscountBadge.Height) / 2;
                lblDiscountBadge.Visible = true;
                lblDiscountBadge.BringToFront();
            }
        }
        private void RecalculateTotals(int changedMenuItemId = 0)
        {
            _subtotal = 0m;
            int itemCount = 0;
            Hashtable cartQuantities = new Hashtable();
            foreach (Control ctrl in flpPosCartItem.Controls)
            {
                if (ctrl is ucPosCartItem row)
                {
                    _subtotal += row.LineSubtotal;
                    itemCount++;
                    cartQuantities[row.MenuItemId] = row.Quantity;
                }
            }
            if (label2 != null)
            {
                label2.Visible = (itemCount == 0);
                if (itemCount == 0) label2.BringToFront();
            }
            if (itemCount == 0)
            {
                _discountAmount = 0m;
                _discountLabel = "None";
            }
            if (_discountAmount > _subtotal)
                _discountAmount = _subtotal;
            UpdateDiscountButtonUI();
            _grandTotal = Math.Max(0m, _subtotal - _discountAmount);
            lblSubtotal.Text = "₱" + _subtotal.ToString("N2");
            if (lblVatpercentage != null) lblVatpercentage.Visible = false;
            if (lblVat != null) lblVat.Visible = false;
            lblGrandTotal.Text = "₱" + _grandTotal.ToString("N2");
            ValidateCashPayment();
            void RefreshCardStock(ucAdminFoodCard card)
            {
                if (_cardVariants.ContainsKey(card))
                {
                    PosSizeOption[] variants = (PosSizeOption[])_cardVariants[card];
                    int totalRemaining = 0;
                    foreach (PosSizeOption v in variants)
                    {
                        int inCart = cartQuantities.ContainsKey(v.MenuItemId) ? (int)cartQuantities[v.MenuItemId] : 0;
                        totalRemaining += Math.Max(0, v.Stock - inCart);
                    }
                    card.UpdateLiveStock(totalRemaining);
                }
            }
            if (changedMenuItemId > 0 && _posCardLookup.ContainsKey(changedMenuItemId))
            {
                ucAdminFoodCard targetCard = (ucAdminFoodCard)_posCardLookup[changedMenuItemId];
                RefreshCardStock(targetCard);
            }
            else
            {
                foreach (ucAdminFoodCard card in _cardVariants.Keys)
                {
                    RefreshCardStock(card);
                }
            }
        }
        private void OpenDiscountModal()
        {
            if (_subtotal <= 0)
            {
                MessageBox.Show("Please add items to the order before applying a discount.", "Empty Order", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using (frmApplyDiscount modal = new frmApplyDiscount(_subtotal))
            {
                if (modal.ShowDialog(this) == DialogResult.OK)
                {
                    _discountAmount = modal.DiscountAmount;
                    _discountLabel = modal.SelectedDiscountLabel;
                    RecalculateTotals();
                }
            }
        }
        private void SwitchPaymentMethod(string method)
        {
            _paymentMethod = method;
            btnCash.Checked = false;
            btnCard.Checked = false;
            btnGCash.Checked = false;
            btnCash.FillColor = (method == "Cash") ? Color.FromArgb(30, 21, 14) : Color.White;
            btnCash.ForeColor = (method == "Cash") ? Color.White : Color.Black;
            btnCard.FillColor = (method == "Card") ? Color.FromArgb(30, 21, 14) : Color.White;
            btnCard.ForeColor = (method == "Card") ? Color.White : Color.Black;
            btnGCash.FillColor = (method == "GCash") ? Color.FromArgb(30, 21, 14) : Color.White;
            btnGCash.ForeColor = (method == "GCash") ? Color.White : Color.Black;
            if (method == "Cash")
            {
                txtRefNumber.Visible = false;
                numAmountReceived.Visible = true;
                numAmountReceived.BringToFront();
                label3.Visible = true;
                lblChange.Visible = true;
                ValidateCashPayment();
            }
            else
            {
                numAmountReceived.Visible = false;
                label3.Visible = false;
                lblChange.Visible = false;
                lblInsufficient.Visible = false;
                txtRefNumber.Location = numAmountReceived.Location;
                txtRefNumber.Size = numAmountReceived.Size;
                txtRefNumber.Clear();
                if (method == "GCash")
                {
                    txtRefNumber.MaxLength = 13;
                    txtRefNumber.PlaceholderText = "GCash 13-digit Ref No. (e.g. 0012345678901)";
                }
                else
                {
                    txtRefNumber.MaxLength = 6;
                    txtRefNumber.PlaceholderText = "Card 6-digit Approval Code (e.g. 482910)";
                }
                txtRefNumber.Visible = true;
                txtRefNumber.BringToFront();
                txtRefNumber.Focus();
                btnCheckout.Enabled = (_grandTotal > 0);
            }
        }
        private void SelectOrderType(string type)
        {
            _orderType = type;
            if (btnCheckout != null) btnCheckout.Text = "Complete Checkout";
            if (type == "Dine-in")
            {
                btnDineIn.FillColor = Color.FromArgb(255, 247, 237);
                btnDineIn.BorderColor = Color.FromArgb(249, 115, 22);
                btnDineIn.ForeColor = Color.FromArgb(194, 65, 12);
                btnTakeout.FillColor = Color.White;
                btnTakeout.BorderColor = Color.Gainsboro;
                btnTakeout.ForeColor = Color.DimGray;
            }
            else
            {
                btnTakeout.FillColor = Color.FromArgb(255, 247, 237);
                btnTakeout.BorderColor = Color.FromArgb(249, 115, 22);
                btnTakeout.ForeColor = Color.FromArgb(194, 65, 12);
                btnDineIn.FillColor = Color.White;
                btnDineIn.BorderColor = Color.Gainsboro;
                btnDineIn.ForeColor = Color.DimGray;
            }
        }
        private void ValidateCashPayment()
        {
            decimal received = decimal.TryParse(numAmountReceived.Text, out decimal parsed) ? parsed : numAmountReceived.Value;
            ValidateCashPaymentWithAmount(received);
        }
        private void ValidateCashPaymentWithAmount(decimal received)
        {
            if (_grandTotal <= 0 || _paymentMethod != "Cash")
            {
                lblInsufficient.Visible = false;
                lblChange.Text = "₱0.00";
                lblChange.ForeColor = Color.Black;
                btnCheckout.Enabled = (_grandTotal > 0);
                return;
            }
            if (received < _grandTotal)
            {
                decimal shortAmt = _grandTotal - received;
                lblChange.Text = "₱" + shortAmt.ToString("N2") + " short";
                lblChange.ForeColor = Color.Firebrick;
                lblInsufficient.Visible = true;
                btnCheckout.Enabled = false;
            }
            else
            {
                decimal change = received - _grandTotal;
                lblChange.Text = "₱" + change.ToString("N2");
                lblChange.ForeColor = Color.ForestGreen;
                lblInsufficient.Visible = false;
                btnCheckout.Enabled = true;
            }
        }
        private void ClearOrder()
        {
            flpPosCartItem.SuspendLayout();
            for (int i = flpPosCartItem.Controls.Count - 1; i >= 0; i--)
            {
                if (flpPosCartItem.Controls[i] is ucPosCartItem row)
                {
                    flpPosCartItem.Controls.Remove(row);
                    row.Dispose();
                }
            }
            flpPosCartItem.ResumeLayout(false);
            txtCustomerName.Clear();
            numAmountReceived.Value = 0;
            txtRefNumber.Clear();
            _discountAmount = 0m;
            _discountLabel = "None";
            RecalculateTotals();
        }
        private void btnCheckout_Click(object sender, EventArgs e)
        {
            this.Focus();
            if (decimal.TryParse(numAmountReceived.Text, out decimal finalTyped))
            {
                numAmountReceived.Value = Math.Min(numAmountReceived.Maximum, Math.Max(0, finalTyped));
            }
            if (_grandTotal <= 0) return;
            string enteredRef = txtRefNumber.Text.Trim();
            if (_paymentMethod == "GCash" && enteredRef.Length != 13)
            {
                MessageBox.Show("Please enter the 13-digit GCash Reference Number from the customer's GCash receipt (e.g., 0012345678901).", "Invalid GCash Reference", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRefNumber.Focus();
                return;
            }
            if (_paymentMethod == "Card" && enteredRef.Length != 6)
            {
                MessageBox.Show("Please enter the 6-digit Approval / Trace Code from the POS card terminal slip (e.g., 482910).", "Invalid Card Approval Code", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRefNumber.Focus();
                return;
            }
            StringBuilder itemsBuilder = new StringBuilder();
            string processedBy = "Store Owner";
            string custName = txtCustomerName.Text.Trim();
            decimal cashReceived = numAmountReceived.Value;
            string refNo = _paymentMethod == "Cash" ? "CASH-" + DateTime.Now.ToString("HHmmss") : enteredRef;
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string schemaSql = @"
IF COL_LENGTH('dbo.orders', 'discount_type') IS NULL
ALTER TABLE dbo.orders ADD discount_type NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.orders', 'processed_by') IS NULL
ALTER TABLE dbo.orders ADD processed_by NVARCHAR(120) NULL;";
                    using (SqlCommand cmdCol = new SqlCommand(schemaSql, conn))
                    {
                        cmdCol.ExecuteNonQuery();
                    }
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            foreach (Control ctrl in flpPosCartItem.Controls)
                            {
                                if (ctrl is ucPosCartItem checkItem)
                                {
                                    using (SqlCommand cmdChk = new SqlCommand("SELECT ISNULL(stock, 0) FROM menu_items WHERE id = @mid", conn, trans))
                                    {
                                        cmdChk.Parameters.AddWithValue("@mid", checkItem.MenuItemId);
                                        int dbStock = Convert.ToInt32(cmdChk.ExecuteScalar() ?? 0);
                                        if (checkItem.Quantity > dbStock)
                                        {
                                            trans.Rollback();
                                            MessageBox.Show(
                                            $"Cannot complete checkout: '{checkItem.ItemName}' only has {dbStock} left in stock (requested: {checkItem.Quantity}).",
                                            "Insufficient Stock",
                                            MessageBoxButtons.OK,
                                            MessageBoxIcon.Warning);
                                            LoadMenuGridAsync();
                                            return;
                                        }
                                    }
                                }
                            }
                            string appliedDiscountType = _discountAmount > 0 ? _discountLabel : "None";
                            string orderSql = @"
INSERT INTO orders (customer_name, order_type, subtotal, discount_type, discount_amount, total_amount, processed_by, status, created_at)
VALUES (@cust, @type, @sub, @discType, @disc, @total, @procBy, 'completed', GETDATE());
SELECT SCOPE_IDENTITY();";
                            int orderId = 0;
                            using (SqlCommand cmd = new SqlCommand(orderSql, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@cust", custName);
                                cmd.Parameters.AddWithValue("@type", _orderType);
                                cmd.Parameters.AddWithValue("@sub", _subtotal);
                                cmd.Parameters.AddWithValue("@discType", appliedDiscountType);
                                cmd.Parameters.AddWithValue("@disc", _discountAmount);
                                cmd.Parameters.AddWithValue("@total", _grandTotal);
                                cmd.Parameters.AddWithValue("@procBy", processedBy);
                                orderId = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                            foreach (Control ctrl in flpPosCartItem.Controls)
                            {
                                if (ctrl is ucPosCartItem item)
                                {
                                    string safeReceiptName = item.ItemName.Length > 18 ? item.ItemName.Substring(0, 16) + ".." : item.ItemName;
                                    itemsBuilder.AppendLine(string.Format("{0}x {1,-18} ₱{2:N2}", item.Quantity, safeReceiptName, item.LineSubtotal));
                                    string itemSql = "INSERT INTO order_items (order_id, menu_item_id, name, quantity, unit_price) VALUES (@oid, @mid, @name, @qty, @price)";
                                    using (SqlCommand cmdItem = new SqlCommand(itemSql, conn, trans))
                                    {
                                        cmdItem.Parameters.AddWithValue("@oid", orderId);
                                        cmdItem.Parameters.AddWithValue("@mid", item.MenuItemId);
                                        cmdItem.Parameters.AddWithValue("@name", item.ItemName);
                                        cmdItem.Parameters.AddWithValue("@qty", item.Quantity);
                                        cmdItem.Parameters.AddWithValue("@price", item.UnitPrice);
                                        cmdItem.ExecuteNonQuery();
                                    }
                                    string stockSql = "UPDATE menu_items SET stock = CASE WHEN stock >= @qty THEN stock - @qty ELSE 0 END WHERE id = @mid";
                                    using (SqlCommand cmdStock = new SqlCommand(stockSql, conn, trans))
                                    {
                                        cmdStock.Parameters.AddWithValue("@qty", item.Quantity);
                                        cmdStock.Parameters.AddWithValue("@mid", item.MenuItemId);
                                        cmdStock.ExecuteNonQuery();
                                    }
                                }
                            }
                            string paySql = @"
INSERT INTO payments (order_id, payment_method, amount_paid, reference_number, paid_at)
VALUES (@oid, @method, @paid, @ref, GETDATE())";
                            using (SqlCommand cmdPay = new SqlCommand(paySql, conn, trans))
                            {
                                cmdPay.Parameters.AddWithValue("@oid", orderId);
                                cmdPay.Parameters.AddWithValue("@method", _paymentMethod);
                                cmdPay.Parameters.AddWithValue("@paid", _paymentMethod == "Cash" ? cashReceived : _grandTotal);
                                cmdPay.Parameters.AddWithValue("@ref", refNo);
                                cmdPay.ExecuteNonQuery();
                            }
                            trans.Commit();
                            ShowPosToast("Order #" + orderId + " completed by Store Owner.");
                            ShowReceiptModal(orderId, _orderType, processedBy, custName, itemsBuilder.ToString(), _subtotal, _discountAmount, _grandTotal, _paymentMethod, cashReceived, refNo);
                        }
                        catch
                        {
                            trans.Rollback();
                            throw;
                        }
                    }
                }
                ClearOrder();
                LoadNextOrderNumberAsync();
                LoadMenuGridAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Checkout error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void ShowReceiptModal(int orderId, string typeLabel, string processedBy, string customer, string formattedItems, decimal sub, decimal disc, decimal total, string method, decimal received, string refNo)
        {
            using (Form rcp = new Form())
            {
                rcp.AutoScaleMode = AutoScaleMode.None;
                rcp.FormBorderStyle = FormBorderStyle.None;
                rcp.StartPosition = FormStartPosition.CenterParent;
                rcp.ClientSize = new Size(510, 650);
                rcp.BackColor = Color.FromArgb(192, 255, 192);
                Guna2Panel pnlOuter = new Guna2Panel
                {
                    Dock = DockStyle.Fill,
                    BorderRadius = 18,
                    BorderThickness = 2,
                    BorderColor = Color.FromArgb(34, 139, 34),
                    FillColor = Color.FromArgb(192, 255, 192),
                    Padding = new Padding(24)
                };
                rcp.Controls.Add(pnlOuter);
                Label lblHead = new Label
                {
                    Text = "Order Receipt — #" + orderId,
                    Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(20, 45, 25),
                    BackColor = Color.Transparent,
                    Location = new Point(24, 20),
                    AutoSize = true
                };
                Label lblCloseX = new Label
                {
                    Text = "✕",
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(35, 70, 40),
                    BackColor = Color.Transparent,
                    Location = new Point(462, 20),
                    AutoSize = true,
                    Cursor = Cursors.Hand
                };
                lblCloseX.Click += (s, e) => rcp.Close();
                pnlOuter.Controls.Add(lblHead);
                pnlOuter.Controls.Add(lblCloseX);
                Guna2Panel pnlReceiptBox = new Guna2Panel
                {
                    Location = new Point(24, 60),
                    Size = new Size(462, 500),
                    BorderRadius = 12,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(140, 180, 140),
                    FillColor = Color.White
                };
                pnlOuter.Controls.Add(pnlReceiptBox);
                RichTextBox rtb = new RichTextBox
                {
                    Location = new Point(20, 16),
                    Size = new Size(422, 468),
                    Font = new Font("Consolas", 9F),
                    ForeColor = Color.FromArgb(30, 28, 26),
                    BackColor = Color.White,
                    BorderStyle = BorderStyle.None,
                    WordWrap = false,
                    ScrollBars = RichTextBoxScrollBars.Vertical,
                    ReadOnly = true
                };
                string FormatLine(string left, string right)
                {
                    int width = 38;
                    int spaces = Math.Max(1, width - left.Length - right.Length);
                    return left + new string(' ', spaces) + right;
                }
                string CenterText(string text)
                {
                    int width = 38;
                    if (text.Length >= width) return text;
                    int pad = (width - text.Length) / 2;
                    return new string(' ', pad) + text;
                }
                decimal change = method == "Cash" ? Math.Max(0, received - total) : 0m;
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(CenterText(_restaurantName));
                if (!string.IsNullOrWhiteSpace(_restaurantAddress))
                    sb.AppendLine(CenterText(_restaurantAddress));
                if (!string.IsNullOrWhiteSpace(_restaurantContact))
                    sb.AppendLine(CenterText("Tel: " + _restaurantContact));
                sb.AppendLine(CenterText("ACKNOWLEDGEMENT RECEIPT"));
                sb.AppendLine("--------------------------------------");
                sb.AppendLine(FormatLine("Order No.", "#" + orderId));
                sb.AppendLine(FormatLine(method == "Card" ? "Approval Code" : "Ref No.", refNo));
                sb.AppendLine(FormatLine("Date/Time", DateTime.Now.ToString("MMM dd, yyyy · hh:mm tt")));
                sb.AppendLine(FormatLine("Order Type", typeLabel));
                sb.AppendLine(FormatLine("Processed By", processedBy));
                if (!string.IsNullOrWhiteSpace(customer))
                    sb.AppendLine(FormatLine("Customer", customer));
                sb.AppendLine("--------------------------------------");
                foreach (string rawLine in formattedItems.Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int pesoIdx = rawLine.LastIndexOf('₱');
                    if (pesoIdx > 0)
                    {
                        string itemPart = rawLine.Substring(0, pesoIdx).Trim();
                        string pricePart = rawLine.Substring(pesoIdx).Trim();
                        sb.AppendLine(FormatLine(itemPart, pricePart));
                    }
                    else
                    {
                        sb.AppendLine(rawLine);
                    }
                }
                sb.AppendLine("--------------------------------------");
                sb.AppendLine(FormatLine("Subtotal", "₱" + sub.ToString("N2")));
                if (disc > 0)
                {
                    string shortDisc = (_discountLabel == "None" || string.IsNullOrWhiteSpace(_discountLabel))
                    ? "Discount"
                    : (_discountLabel.Length > 20 ? _discountLabel.Substring(0, 18) + ".." : _discountLabel);
                    sb.AppendLine(FormatLine(shortDisc, "-₱" + disc.ToString("N2")));
                }
                sb.AppendLine(FormatLine("TOTAL AMOUNT", "₱" + total.ToString("N2")));
                sb.AppendLine(FormatLine("Payment Mode", method.ToUpper()));
                if (method == "Cash")
                {
                    sb.AppendLine(FormatLine("Cash Received", "₱" + received.ToString("N2")));
                    sb.AppendLine(FormatLine("Change", "₱" + change.ToString("N2")));
                }
                sb.AppendLine("--------------------------------------");
                sb.AppendLine(CenterText("Accountable: " + processedBy));
                sb.AppendLine(CenterText(this._receiptFooter));
                rtb.Text = sb.ToString();
                pnlReceiptBox.Controls.Add(rtb);
                Guna2Button btnClose = new Guna2Button
                {
                    Text = "Close",
                    Location = new Point(24, 580),
                    Size = new Size(205, 42),
                    BorderRadius = 10,
                    FillColor = Color.White,
                    ForeColor = Color.FromArgb(40, 35, 30),
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(140, 180, 140),
                    Cursor = Cursors.Hand
                };
                Bitmap printBmp = new Bitmap(18, 18);
                using (Graphics g = Graphics.FromImage(printBmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    using (Pen p = new Pen(Color.White, 1.5f))
                    {
                        g.DrawRectangle(p, 4, 2, 10, 4);
                        g.DrawRectangle(p, 2, 6, 14, 7);
                        g.FillRectangle(Brushes.Teal, 4, 10, 10, 6);
                        g.DrawRectangle(p, 4, 10, 10, 6);
                    }
                }
                Guna2Button btnPrint = new Guna2Button
                {
                    Text = "Print receipt",
                    Image = printBmp,
                    ImageSize = new Size(18, 18),
                    ImageOffset = new Point(-4, 0),
                    Location = new Point(241, 580),
                    Size = new Size(245, 42),
                    BorderRadius = 10,
                    FillColor = Color.FromArgb(13, 128, 122),
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnClose.Click += (s, e) => rcp.Close();
                btnPrint.Click += (s, e) =>
                {
                    System.Drawing.Printing.PrintDocument pd = new System.Drawing.Printing.PrintDocument();
                    pd.DocumentName = "RestoFlow_Order" + orderId;
                    int lineCount = rtb.Lines.Length;
                    int paperHeight = Math.Max(520, (lineCount * 19) + 60);
                    pd.DefaultPageSettings.PaperSize = new System.Drawing.Printing.PaperSize("Thermal80mm", 345, paperHeight);
                    pd.DefaultPageSettings.Margins = new System.Drawing.Printing.Margins(12, 12, 16, 16);
                    pd.PrintPage += (ps, pe) =>
                    {
                        using (Font printFont = new Font("Consolas", 9.5F, FontStyle.Regular))
                        {
                            pe.Graphics.DrawString(rtb.Text, printFont, Brushes.Black, new PointF(12, 16));
                        }
                    };
                    using (PrintPreviewDialog preview = new PrintPreviewDialog())
                    {
                        preview.Document = pd;
                        preview.Text = "Order #" + orderId + " - Print Preview";
                        preview.StartPosition = FormStartPosition.CenterParent;
                        preview.Size = new Size(460, 720);
                        preview.PrintPreviewControl.Zoom = 1.0;
                        preview.ShowDialog(rcp);
                    }
                };
                pnlOuter.Controls.Add(btnClose);
                pnlOuter.Controls.Add(btnPrint);
                rcp.ShowDialog(this);
            }
        }
        private void btnAddDiscount_Click(object sender, EventArgs e) => OpenDiscountModal();
        private void btnCash_Click(object sender, EventArgs e) => SwitchPaymentMethod("Cash");
        private void btnCard_Click(object sender, EventArgs e) => SwitchPaymentMethod("Card");
        private void btnGCash_Click(object sender, EventArgs e) => SwitchPaymentMethod("GCash");
        private void btnDineIn_Click(object sender, EventArgs e) => SelectOrderType("Dine-in");
        private void btnTakeout_Click(object sender, EventArgs e) => SelectOrderType("Takeout");
        private void flpPosCartItem_Paint(object sender, PaintEventArgs e)
        {
        }
    }
}