using System;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class PointofSale : UserControl
    {
        private int _selectedCategoryId = 0;
        private string _orderType = "Dine-in";
        private string _paymentMethod = "Cash";

        private decimal _subtotal = 0m;
        private decimal _discountAmount = 0m;
        private decimal _vatAmount = 0m;
        private decimal _grandTotal = 0m;
        private bool _isVatExempt = false;
        private string _discountLabel = "None";

        // Dynamic settings loaded from dbo.restaurant_settings via AppSession Singleton
        private decimal _vatRatePercent = 12m;
        private string _restaurantName = "RESTOFLOW KITCHEN";
        private string _receiptFooter = "Thank you!";

        public PointofSale()
        {
            InitializeComponent();
            this.Load += PointofSale_Load;
            flpPosMenuGrid.Resize += (s, e) => ResizePosMenuCards();
            WireUpEvents();
            this.VisibleChanged += (s, e) =>
            {
                if (this.Visible)
                {
                    LoadRestaurantSettings();
                    LoadDropdowns();
                    LoadCategories();
                    LoadMenuGrid();
                    SyncCustomerLockWithSelectedTable();
                    RecalculateTotals();
                }
            };
        }

        private void PointofSale_Load(object sender, EventArgs e)
        {
            LoadRestaurantSettings();
            LoadNextOrderNumber();
            LoadDropdowns();
            LoadCategories();
            LoadMenuGrid();
            SelectOrderType("Dine-in");
            SwitchPaymentMethod("Cash");
            RecalculateTotals();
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
            foreach (Control c in flpPosMenuGrid.Controls)
            {
                if (c is ucAdminFoodCard card && card.Width != targetW)
                {
                    card.Width = targetW;
                }
            }
        }

        private void LoadRestaurantSettings()
        {
            AppSession.Instance.RefreshSettings();
            _restaurantName = AppSession.Instance.RestaurantName;
            _vatRatePercent = AppSession.Instance.VatRatePercent;
            _receiptFooter = AppSession.Instance.ReceiptFooter;
        }

        private void WireUpEvents()
        {
            txtSearchItems.TextChanged += (s, e) => LoadMenuGrid();
            lblDiscountBadge.Click += (s, e) => OpenDiscountModal();

            flpPosCartItem.SizeChanged += (s, e) => FitCartItemsWidth();
            flpPosCartItem.Layout += (s, e) => FitCartItemsWidth();

            numAmountReceived.Maximum = 100000;
            numAmountReceived.DecimalPlaces = 0;
            numAmountReceived.ValueChanged += (s, e) => ValidateCashPayment();

            numAmountReceived.KeyUp += (s, e) =>
            {
                if (decimal.TryParse(numAmountReceived.Text, out decimal typedVal))
                {
                    numAmountReceived.Value = Math.Min(numAmountReceived.Maximum, Math.Max(0, typedVal));
                }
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

            cmbSelectTable.SelectedIndexChanged += (s, e) => SyncCustomerLockWithSelectedTable();
        }

        private void SyncCustomerLockWithSelectedTable()
        {
            if (_orderType != "Dine-in")
            {
                SetCustomerFieldLocked(false);
                if (btnCheckout != null) btnCheckout.Text = "Checkout && Send to Kitchen";
                return;
            }

            if (cmbSelectTable.SelectedItem is DataRowView row)
            {
                string st = row["status"].ToString().Trim();
                string guest = row["guest_name"].ToString().Trim();

                if ((st.Equals("occupied", StringComparison.OrdinalIgnoreCase) ||
                     st.Equals("reserved", StringComparison.OrdinalIgnoreCase)) &&
                    !string.IsNullOrEmpty(guest))
                {
                    SetCustomerFieldLocked(true, guest);
                    if (row["waiter_id"] != DBNull.Value)
                        cmbAssignWaiter.SelectedValue = Convert.ToInt32(row["waiter_id"]);

                    if (btnCheckout != null)
                        btnCheckout.Text = st.Equals("occupied", StringComparison.OrdinalIgnoreCase)
                            ? "Send Add-On Order"
                            : "Seat && Checkout";
                }
                else
                {
                    SetCustomerFieldLocked(false);
                    txtCustomerName.Clear();
                    cmbAssignWaiter.SelectedIndex = -1;
                    if (btnCheckout != null) btnCheckout.Text = "Checkout && Send to Kitchen";
                }
            }
            else
            {
                SetCustomerFieldLocked(false);
                if (btnCheckout != null) btnCheckout.Text = "Checkout && Send to Kitchen";
            }
        }

        private void SetCustomerFieldLocked(bool isLocked, string prefillName = "")
        {
            if (txtCustomerName == null) return;

            if (isLocked)
            {
                txtCustomerName.Text = prefillName;
                txtCustomerName.ReadOnly = true;
                txtCustomerName.Cursor = Cursors.No;
                txtCustomerName.FillColor = Color.FromArgb(243, 244, 246);
                txtCustomerName.ForeColor = Color.FromArgb(75, 85, 99);
                foreach (Control child in txtCustomerName.Controls)
                {
                    child.Cursor = Cursors.No;
                }
            }
            else
            {
                txtCustomerName.ReadOnly = false;
                txtCustomerName.Cursor = Cursors.IBeam;
                txtCustomerName.FillColor = Color.White;
                txtCustomerName.ForeColor = Color.Black;
                foreach (Control child in txtCustomerName.Controls)
                {
                    child.Cursor = Cursors.IBeam;
                }
            }
        }

        private void FitCartItemsWidth()
        {
            if (flpPosCartItem == null) return;
            int sbSpace = flpPosCartItem.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 2;
            int targetW = Math.Max(160, flpPosCartItem.ClientSize.Width - sbSpace - 8);
            foreach (Control c in flpPosCartItem.Controls)
            {
                if (c is ucPosCartItem && c.Width != targetW)
                {
                    c.Width = targetW;
                }
            }
        }

        private void LoadNextOrderNumber()
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    int nextId = Convert.ToInt32(new SqlCommand("SELECT ISNULL(MAX(id), 1000) + 1 FROM orders", conn).ExecuteScalar());
                    lblOrderNumber.Text = $"#{nextId}";
                }
            }
            catch { }
        }

        private void LoadDropdowns()
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    SqlDataAdapter daCashier = new SqlDataAdapter(
                        "SELECT id, full_name FROM dbo.users WHERE LOWER(role) = 'cashier' AND status = 'On duty' ORDER BY full_name ASC", conn);
                    DataTable dtCashier = new DataTable();
                    daCashier.Fill(dtCashier);
                    cmbCashier.DisplayMember = "full_name";
                    cmbCashier.ValueMember = "id";
                    cmbCashier.DataSource = dtCashier;

                    string loggedUser = AppSession.Instance.LoggedInUser;
                    bool matchedCashier = false;
                    foreach (DataRow r in dtCashier.Rows)
                    {
                        if (r["full_name"].ToString().Trim().Equals(loggedUser, StringComparison.OrdinalIgnoreCase))
                        {
                            cmbCashier.SelectedValue = Convert.ToInt32(r["id"]);
                            matchedCashier = true;
                            break;
                        }
                    }
                    bool lockCashier = matchedCashier && !AppSession.Instance.IsAdmin;
                    cmbCashier.Enabled = !lockCashier;
                    cmbCashier.Cursor = lockCashier ? Cursors.No : Cursors.Hand;

                    SqlDataAdapter daWaiter = new SqlDataAdapter(
                    "SELECT id, full_name FROM dbo.users WHERE LOWER(role) = 'waiter' AND status = 'On duty' ORDER BY full_name ASC", conn);
                    DataTable dtWaiter = new DataTable();
                    daWaiter.Fill(dtWaiter);
                    cmbAssignWaiter.DisplayMember = "full_name";
                    cmbAssignWaiter.ValueMember = "id";
                    cmbAssignWaiter.DataSource = dtWaiter;
                    SqlDataAdapter daTables = new SqlDataAdapter(
                    @"SELECT id,
'Table ' + REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') + ' (' + CAST(seats AS VARCHAR) + ' seats) - ' + status AS table_label,
status,
ISNULL(guest_name, '') AS guest_name,
waiter_id
FROM dbo.dining_tables
WHERE LOWER(status) IN ('available', 'occupied', 'reserved')
ORDER BY TRY_CAST(REPLACE(CAST(number AS VARCHAR(20)), 'Table ', '') AS INT) ASC, number ASC", conn);
                    DataTable dtTables = new DataTable();
                    daTables.Fill(dtTables);
                    cmbSelectTable.DisplayMember = "table_label";
                    cmbSelectTable.ValueMember = "id";
                    cmbSelectTable.DataSource = dtTables;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading POS dropdowns: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void LoadCategories()
        {
            flpPosCategories.Controls.Clear();
            flpPosCategories.Controls.Add(CreateCategoryPill(0, "All"));
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT id, name FROM menu_categories ORDER BY name ASC", conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            flpPosCategories.Controls.Add(CreateCategoryPill(Convert.ToInt32(r["id"]), r["name"].ToString()));
                        }
                    }
                }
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
                Margin = new Padding(0, 3, 6, 3),
                Cursor = Cursors.Hand
            };
            btn.CheckedState.FillColor = Color.FromArgb(249, 115, 22);
            btn.CheckedState.ForeColor = Color.White;
            btn.CheckedState.BorderColor = Color.FromArgb(249, 115, 22);
            btn.Click += (s, e) =>
            {
                _selectedCategoryId = catId;
                LoadMenuGrid();
            };
            return btn;
        }
        private void LoadMenuGrid()
        {
            flpPosMenuGrid.SuspendLayout();
            flpPosMenuGrid.Controls.Clear();
            flpPosMenuGrid.Padding = new Padding(8, 8, 8, 8);
            string search = txtSearchItems.Text.Trim();
            int cardW = GetFourColumnPosCardWidth();
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string query = @"
SELECT id, name, price, ISNULL(stock, 0) AS stock, image_url
FROM menu_items
WHERE (@catId = 0 OR category_id = @catId)
AND (@search = '' OR name LIKE '%' + @search + '%')
ORDER BY name ASC";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@catId", _selectedCategoryId);
                        cmd.Parameters.AddWithValue("@search", search);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                ucAdminFoodCard card = new ucAdminFoodCard();
                                card.Width = cardW;
                                card.Height = 315;
                                card.Margin = new Padding(6);
                                card.BindPosFood(
                                Convert.ToInt32(r["id"]),
                                r["name"].ToString(),
                                Convert.ToDecimal(r["price"]),
                                Convert.ToInt32(r["stock"]),
                                r["image_url"] != DBNull.Value ? r["image_url"].ToString() : ""
                                );
                                card.OnFoodClicked += (s, e) => AddItemToCart(card);
                                flpPosMenuGrid.Controls.Add(card);
                            }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                flpPosMenuGrid.ResumeLayout();
            }
        }
        private void AddItemToCart(ucAdminFoodCard food)
        {
            foreach (Control ctrl in flpPosCartItem.Controls)
            {
                if (ctrl is ucPosCartItem existing && existing.MenuItemId == food.MenuItemId)
                {
                    existing.IncrementQty();
                    RecalculateTotals();
                    return;
                }
            }
            ucPosCartItem cartRow = new ucPosCartItem();
            int sbSpace = flpPosCartItem.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 2;
            cartRow.Width = Math.Max(160, flpPosCartItem.ClientSize.Width - sbSpace - 8);
            cartRow.Margin = new Padding(2, 2, 2, 5);
            cartRow.SetCartItem(food.MenuItemId, food.ItemName, food.Price, 1, food.Stock);
            cartRow.OnCartUpdated += (s, e) => RecalculateTotals();
            cartRow.OnItemRemoved += (s, e) =>
            {
                flpPosCartItem.Controls.Remove(cartRow);
                cartRow.Dispose();
                FitCartItemsWidth();
                RecalculateTotals();
            };
            flpPosCartItem.Controls.Add(cartRow);
            FitCartItemsWidth();
            RecalculateTotals();
        }
        private void RecalculateTotals()
        {
            _subtotal = 0m;
            int itemCount = 0;
            foreach (Control ctrl in flpPosCartItem.Controls)
            {
                if (ctrl is ucPosCartItem row)
                {
                    _subtotal += row.LineSubtotal;
                    itemCount++;
                }
            }
            if (label2 != null) label2.Visible = (itemCount == 0);
            if (itemCount == 0)
            {
                _discountAmount = 0m;
                _isVatExempt = false;
                _discountLabel = "None";
                btnAddDiscount.Text = "Add discount";
                lblDiscountBadge.Text = "None";
                lblDiscountBadge.ForeColor = Color.DimGray;
                lblDiscountBadge.Left = btnAddDiscount.Right - lblDiscountBadge.Width - 14;
            }
            decimal netAmount = Math.Max(0m, _subtotal - _discountAmount);
            _vatAmount = _isVatExempt ? 0m : Math.Round(netAmount * (_vatRatePercent / 100m), 2);
            _grandTotal = netAmount + _vatAmount;
            lblSubtotal.Text = $"₱{_subtotal:N2}";
            if (lblVatpercentage != null)
                lblVatpercentage.Text = $"VAT({_vatRatePercent:0.##}%)";
            lblVat.Text = _isVatExempt ? "Exempt" : $"₱{_vatAmount:N2}";
            lblGrandTotal.Text = $"₱{_grandTotal:N2}";
            ValidateCashPayment();
            foreach (Control cardCtrl in flpPosMenuGrid.Controls)
            {
                if (cardCtrl is ucAdminFoodCard foodCard)
                {
                    int inCartQty = 0;
                    foreach (Control cartCtrl in flpPosCartItem.Controls)
                    {
                        if (cartCtrl is ucPosCartItem ci && ci.MenuItemId == foodCard.MenuItemId)
                        {
                            inCartQty = ci.Quantity;
                            break;
                        }
                    }
                    int remaining = Math.Max(0, foodCard.OriginalStock - inCartQty);
                    foodCard.UpdateLiveStock(remaining);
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
                    _vatAmount = modal.VatAmount;
                    _isVatExempt = modal.IsVatExempt;
                    _discountLabel = modal.SelectedDiscountLabel;
                    string shortLabel = _discountLabel.Contains("Senior") ? "Senior (20%)" :
                    _discountLabel.Contains("PWD") ? "PWD (20%)" :
                    _discountLabel;
                    lblDiscountBadge.Text = _discountAmount > 0
                    ? $"{shortLabel} (-₱{_discountAmount:N0})"
                    : (_isVatExempt ? "VAT Exempt" : "None");
                    lblDiscountBadge.ForeColor = (_discountAmount > 0 || _isVatExempt)
                    ? Color.FromArgb(249, 115, 22)
                    : Color.DimGray;
                    lblDiscountBadge.AutoSize = true;
                    lblDiscountBadge.Left = btnAddDiscount.Right - lblDiscountBadge.Width - 14;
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
                txtRefNumber.PlaceholderText = "Enter last 4-6 digits of ref no.";
                txtRefNumber.Clear();
                txtRefNumber.Visible = true;
                txtRefNumber.BringToFront();
                btnCheckout.Enabled = (_grandTotal > 0);
            }
        }
        private void SelectOrderType(string type)
        {
            _orderType = type;
            if (type == "Dine-in")
            {
                btnDineIn.FillColor = Color.FromArgb(255, 247, 237);
                btnDineIn.BorderColor = Color.FromArgb(249, 115, 22);
                btnDineIn.ForeColor = Color.FromArgb(194, 65, 12);
                btnTakeout.FillColor = Color.White;
                btnTakeout.BorderColor = Color.Gainsboro;
                btnTakeout.ForeColor = Color.DimGray;
                cmbSelectTable.Visible = true;
                cmbAssignWaiter.Visible = true;
                SyncCustomerLockWithSelectedTable();
            }
            else
            {
                btnTakeout.FillColor = Color.FromArgb(255, 247, 237);
                btnTakeout.BorderColor = Color.FromArgb(249, 115, 22);
                btnTakeout.ForeColor = Color.FromArgb(194, 65, 12);
                btnDineIn.FillColor = Color.White;
                btnDineIn.BorderColor = Color.Gainsboro;
                btnDineIn.ForeColor = Color.DimGray;
                cmbSelectTable.SelectedIndex = -1;
                cmbSelectTable.Visible = false;
                cmbAssignWaiter.Visible = false;
                SetCustomerFieldLocked(false);
                txtCustomerName.Clear();
                if (btnCheckout != null) btnCheckout.Text = "Checkout && Send to Kitchen";
            }
        }
        private void ValidateCashPayment()
        {
            if (_grandTotal <= 0 || _paymentMethod != "Cash")
            {
                lblInsufficient.Visible = false;
                lblChange.Text = "₱0.00";
                lblChange.ForeColor = Color.Black;
                btnCheckout.Enabled = (_grandTotal > 0);
                return;
            }
            decimal received = numAmountReceived.Value;
            if (received < _grandTotal)
            {
                decimal shortAmt = _grandTotal - received;
                lblChange.Text = $"₱{shortAmt:N2} short";
                lblChange.ForeColor = Color.Firebrick;
                lblInsufficient.Visible = true;
                btnCheckout.Enabled = false;
            }
            else
            {
                decimal change = received - _grandTotal;
                lblChange.Text = $"₱{change:N2}";
                lblChange.ForeColor = Color.ForestGreen;
                lblInsufficient.Visible = false;
                btnCheckout.Enabled = true;
            }
        }
        private void ClearOrder()
        {
            for (int i = flpPosCartItem.Controls.Count - 1; i >= 0; i--)
            {
                if (flpPosCartItem.Controls[i] is ucPosCartItem row)
                {
                    flpPosCartItem.Controls.Remove(row);
                    row.Dispose();
                }
            }
            if (!txtCustomerName.ReadOnly)
            {
                txtCustomerName.Clear();
            }
            numAmountReceived.Value = 0;
            txtRefNumber.Clear();
            RecalculateTotals();
        }
        private void btnCheckout_Click(object sender, EventArgs e)
        {
            if (_grandTotal <= 0) return;
            if (cmbCashier.SelectedValue == null)
            {
                MessageBox.Show("Please assign a Cashier before completing checkout.", "Cashier Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbCashier.Focus();
                return;
            }
            if (_orderType == "Dine-in" && cmbSelectTable.SelectedValue == null)
            {
                MessageBox.Show("Please select a table for Dine-in orders.", "Table Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_orderType == "Dine-in" && cmbAssignWaiter.SelectedValue == null)
            {
                MessageBox.Show("Please assign a Waiter for Dine-in orders before completing checkout.", "Waiter Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbAssignWaiter.Focus();
                return;
            }
            if (_paymentMethod != "Cash" && string.IsNullOrWhiteSpace(txtRefNumber.Text))
            {
                MessageBox.Show($"Please enter the {_paymentMethod} reference number.", "Reference Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            StringBuilder itemsBuilder = new StringBuilder();
            string[] tableParts = cmbSelectTable.Text.Split('-');
            string tableLabel = (_orderType == "Dine-in" && tableParts.Length > 0) ? tableParts[0].Trim() : "Takeout";
            string cashierName = cmbCashier.Text;
            string custName = txtCustomerName.Text.Trim();
            decimal cashReceived = numAmountReceived.Value;
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string recipeQtyCol = "";
                    if (new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.recipes', 'U') IS NOT NULL THEN 1 ELSE 0 END", conn).ExecuteScalar().ToString() == "1")
                    {
                        string[] candidates = { "quantity_required", "qty_required", "quantity", "qty", "amount" };
                        foreach (string col in candidates)
                        {
                            object exists = new SqlCommand($"SELECT COL_LENGTH('dbo.recipes', '{col}')", conn).ExecuteScalar();
                            if (exists != null && exists != DBNull.Value)
                            {
                                recipeQtyCol = col;
                                break;
                            }
                        }
                    }
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            string orderSql = @"
INSERT INTO orders (table_id, cashier_id, waiter_id, customer_name, order_type, subtotal, discount_amount, vat_amount, total_amount, status, created_at)
VALUES (@tblId, @cashierId, @waiterId, @cust, @type, @sub, @disc, @vat, @total, 'new', GETDATE());
SELECT SCOPE_IDENTITY();";
                            int orderId = 0;
                            using (SqlCommand cmd = new SqlCommand(orderSql, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@tblId", cmbSelectTable.SelectedValue ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@cashierId", cmbCashier.SelectedValue ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@waiterId", cmbAssignWaiter.SelectedValue ?? (object)DBNull.Value);
                                cmd.Parameters.AddWithValue("@cust", custName);
                                cmd.Parameters.AddWithValue("@type", _orderType);
                                cmd.Parameters.AddWithValue("@sub", _subtotal);
                                cmd.Parameters.AddWithValue("@disc", _discountAmount);
                                cmd.Parameters.AddWithValue("@vat", _vatAmount);
                                cmd.Parameters.AddWithValue("@total", _grandTotal);
                                orderId = Convert.ToInt32(cmd.ExecuteScalar());
                            }
                            foreach (Control ctrl in flpPosCartItem.Controls)
                            {
                                if (ctrl is ucPosCartItem item)
                                {
                                    itemsBuilder.AppendLine($"{item.Quantity}x {item.ItemName,-18} ₱{item.LineSubtotal:N2}");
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
                                    if (!string.IsNullOrEmpty(recipeQtyCol))
                                    {
                                        string ingDeductSql = $@"
UPDATE ing
SET ing.stock_qty = CASE
WHEN ing.stock_qty >= (rec.[{recipeQtyCol}] * @qty)
THEN ing.stock_qty - (rec.[{recipeQtyCol}] * @qty)
ELSE 0
END
FROM dbo.ingredients ing
JOIN dbo.recipes rec ON rec.ingredient_id = ing.id
WHERE rec.menu_item_id = @mid;";
                                        using (SqlCommand cmdIng = new SqlCommand(ingDeductSql, conn, trans))
                                        {
                                            cmdIng.Parameters.AddWithValue("@qty", item.Quantity);
                                            cmdIng.Parameters.AddWithValue("@mid", item.MenuItemId);
                                            cmdIng.ExecuteNonQuery();
                                        }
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
                                cmdPay.Parameters.AddWithValue("@ref", _paymentMethod == "Cash" ? (object)DBNull.Value : txtRefNumber.Text.Trim());
                                cmdPay.ExecuteNonQuery();
                            }
                            if (_orderType == "Dine-in" && cmbSelectTable.SelectedValue != null)
                            {
                                string tblSql = @"
UPDATE dining_tables
SET status = 'occupied',
waiter_id = COALESCE(@wid, waiter_id),
guest_name = CASE WHEN @guest = '' THEN guest_name ELSE @guest END
WHERE id = @tid";
                                using (SqlCommand cmdTbl = new SqlCommand(tblSql, conn, trans))
                                {
                                    cmdTbl.Parameters.AddWithValue("@wid", cmbAssignWaiter.SelectedValue ?? (object)DBNull.Value);
                                    cmdTbl.Parameters.AddWithValue("@guest", custName);
                                    cmdTbl.Parameters.AddWithValue("@tid", Convert.ToInt32(cmbSelectTable.SelectedValue));
                                    cmdTbl.ExecuteNonQuery();
                                }
                            }
                            trans.Commit();
                            ShowReceiptModal(orderId, tableLabel, cashierName, custName, itemsBuilder.ToString(), _subtotal, _discountAmount, _vatAmount, _grandTotal, _paymentMethod, cashReceived);
                        }
                        catch
                        {
                            trans.Rollback();
                            throw;
                        }
                    }
                }
                ClearOrder();
                LoadNextOrderNumber();
                LoadDropdowns();
                LoadMenuGrid();
                SyncCustomerLockWithSelectedTable();
                (this.FindForm() as Form1)?.CheckSystemNotifications();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Checkout error: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void ShowReceiptModal(int orderId, string typeLabel, string cashier, string customer, string formattedItems, decimal sub, decimal disc, decimal vat, decimal total, string method, decimal received)
        {
            using (Form rcp = new Form())
            {
                rcp.AutoScaleMode = AutoScaleMode.None;
                rcp.FormBorderStyle = FormBorderStyle.None;
                rcp.StartPosition = FormStartPosition.CenterParent;
                rcp.ClientSize = new Size(510, 640);
                rcp.BackColor = Color.White;
                Guna2Panel pnlOuter = new Guna2Panel
                {
                    Dock = DockStyle.Fill,
                    BorderRadius = 18,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(230, 226, 222),
                    FillColor = Color.White,
                    Padding = new Padding(24)
                };
                rcp.Controls.Add(pnlOuter);
                Label lblHead = new Label
                {
                    Text = $"Order #{orderId}",
                    Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(30, 28, 26),
                    Location = new Point(24, 20),
                    AutoSize = true
                };
                Label lblCloseX = new Label
                {
                    Text = "✕",
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    ForeColor = Color.Gray,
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
                    Size = new Size(462, 490),
                    BorderRadius = 12,
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(242, 238, 234),
                    FillColor = Color.FromArgb(252, 250, 248)
                };
                pnlOuter.Controls.Add(pnlReceiptBox);
                RichTextBox rtb = new RichTextBox
                {
                    Location = new Point(20, 16),
                    Size = new Size(422, 458),
                    Font = new Font("Consolas", 9F),
                    ForeColor = Color.FromArgb(45, 42, 40),
                    BackColor = Color.FromArgb(252, 250, 248),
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
                sb.AppendLine("--------------------------------------");
                sb.AppendLine(FormatLine("Order", $"#{orderId}"));
                sb.AppendLine(FormatLine("Date", DateTime.Now.ToString("MMM dd · hh:mm tt")));
                sb.AppendLine(FormatLine("Type", typeLabel));
                sb.AppendLine(FormatLine("Cashier", cashier));
                if (!string.IsNullOrWhiteSpace(customer))
                    sb.AppendLine(FormatLine("Customer", customer));
                sb.AppendLine("--------------------------------------");
                foreach (string rawLine in formattedItems.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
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
                sb.AppendLine(FormatLine("Subtotal", $"₱{sub:N2}"));
                if (disc > 0) sb.AppendLine(FormatLine("Discount", $"-₱{disc:N2}"));
                sb.AppendLine(FormatLine($"VAT ({_vatRatePercent:0.##}%)", _isVatExempt ? "Exempt" : $"₱{vat:N2}"));
                sb.AppendLine(FormatLine("TOTAL", $"₱{total:N2}"));
                sb.AppendLine(FormatLine("Payment", method.ToUpper()));
                if (method == "Cash")
                {
                    sb.AppendLine(FormatLine("Received", $"₱{received:N2}"));
                    sb.AppendLine(FormatLine("Change", $"₱{change:N2}"));
                }
                sb.AppendLine("--------------------------------------");
                sb.AppendLine(CenterText(this._receiptFooter));
                rtb.Text = sb.ToString();
                pnlReceiptBox.Controls.Add(rtb);
                Guna2Button btnClose = new Guna2Button
                {
                    Text = "Close",
                    Location = new Point(24, 570),
                    Size = new Size(205, 42),
                    BorderRadius = 10,
                    FillColor = Color.White,
                    ForeColor = Color.FromArgb(40, 35, 30),
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    BorderThickness = 1,
                    BorderColor = Color.FromArgb(225, 221, 217),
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
                    Location = new Point(241, 570),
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
                    pd.DocumentName = $"RestoFlow_Order{orderId}";
                    int lineCount = rtb.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.None).Length;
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
                        preview.Text = $"Order #{orderId} - Print Preview";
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
        private void btnHold_Click(object sender, EventArgs e)
        {
            if (flpPosCartItem.Controls.Count == 0) return;
            MessageBox.Show("Current order placed on hold.", "Order Held", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        private void flpPosCartItem_Paint(object sender, PaintEventArgs e)
        {
        }
    }
}