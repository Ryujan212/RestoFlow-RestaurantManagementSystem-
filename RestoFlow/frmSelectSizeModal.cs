using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public class PosSizeOption
    {
        public int MenuItemId { get; set; }
        public string FullName { get; set; }
        public string SizeLabel { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
    }

    public class frmSelectSizeModal : Form
    {
        public PosSizeOption SelectedOption { get; private set; }
        public int SelectedQuantity { get; private set; } = 1;

        private readonly string _baseName;
        private readonly ArrayList _options;
        private readonly ArrayList _optionCards = new ArrayList();
        private TextBox _txtQty;
        private bool _updatingQtyText = false;
        private Label _lblTotal;
        private Guna2Button _btnAdd;

        public frmSelectSizeModal(string baseName, ArrayList options)
        {
            _baseName = baseName;
            _options = options ?? new ArrayList();

            this.AutoScaleMode = AutoScaleMode.None;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterParent;
            this.BackColor = Color.FromArgb(192, 255, 192);
            this.DoubleBuffered = true;

            int listH = Math.Min(270, Math.Max(118, _options.Count * 60));
            this.ClientSize = new Size(500, 245 + listH);

            ApplyFormRoundedCorners(18);
            this.SizeChanged += (s, e) => ApplyFormRoundedCorners(18);

            BuildUI(listH);
        }

        private void ApplyFormRoundedCorners(int radius)
        {
            if (this.Width <= radius * 2 || this.Height <= radius * 2) return;
            using (GraphicsPath path = new GraphicsPath())
            {
                int d = radius * 2;
                path.AddArc(0, 0, d, d, 180, 90);
                path.AddArc(this.Width - d, 0, d, d, 270, 90);
                path.AddArc(this.Width - d, this.Height - d, d, d, 0, 90);
                path.AddArc(0, this.Height - d, d, d, 90, 90);
                path.CloseAllFigures();
                this.Region?.Dispose();
                this.Region = new Region(path);
            }
        }

        private void BuildUI(int listH)
        {
            Guna2Panel pnlOuter = new Guna2Panel
            {
                Dock = DockStyle.Fill,
                BorderRadius = 18,
                BorderThickness = 2,
                BorderColor = Color.FromArgb(34, 139, 34),
                FillColor = Color.FromArgb(192, 255, 192)
            };
            this.Controls.Add(pnlOuter);

            Label lblTitle = new Label
            {
                Text = _baseName,
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.Transparent,
                Location = new Point(24, 16),
                Size = new Size(415, 36),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                UseMnemonic = false
            };

            Label lblSub = new Label
            {
                Text = "Select serving size or option:",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(45, 65, 45),
                BackColor = Color.Transparent,
                Location = new Point(24, 52),
                AutoSize = true
            };

            Label lblClose = new Label
            {
                Text = "✕",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.Transparent,
                Location = new Point(460, 18),
                Size = new Size(24, 24),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            lblClose.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };

            pnlOuter.Controls.Add(lblTitle);
            pnlOuter.Controls.Add(lblSub);
            pnlOuter.Controls.Add(lblClose);

            Panel pnlList = new Panel
            {
                Location = new Point(24, 84),
                Size = new Size(452, listH),
                AutoScroll = (_options.Count * 60 > listH),
                BackColor = Color.Transparent
            };
            pnlOuter.Controls.Add(pnlList);

            int cardW = pnlList.AutoScroll ? 432 : 452;
            int y = 0;
            PosSizeOption firstAvailable = null;

            foreach (PosSizeOption opt in _options)
            {
                bool soldOut = opt.Stock <= 0;
                if (!soldOut && firstAvailable == null) firstAvailable = opt;

                Guna2Panel card = new Guna2Panel
                {
                    Tag = opt,
                    Location = new Point(0, y),
                    Size = new Size(cardW, 52),
                    BorderRadius = 12,
                    BorderThickness = 1,
                    BorderColor = soldOut ? Color.LightGray : Color.FromArgb(180, 200, 180),
                    FillColor = soldOut ? Color.WhiteSmoke : Color.White,
                    Enabled = !soldOut,
                    Cursor = soldOut ? Cursors.No : Cursors.Hand
                };

                Label lblSize = new Label
                {
                    Name = "lblSize",
                    Text = opt.SizeLabel ?? "Regular",
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = soldOut ? Color.Gray : Color.Black,
                    BackColor = Color.Transparent,
                    Location = new Point(16, 0),
                    Size = new Size(cardW - 235, 52),
                    TextAlign = ContentAlignment.MiddleLeft,
                    AutoEllipsis = true,
                    UseMnemonic = false
                };

                Label lblPriceStock = new Label
                {
                    Name = "lblPriceStock",
                    Text = soldOut ? $"₱{opt.Price:N2}  •  Sold out" : $"₱{opt.Price:N2}  •  Stock: {opt.Stock}",
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                    ForeColor = soldOut ? Color.Firebrick : Color.FromArgb(22, 101, 52),
                    BackColor = Color.Transparent,
                    Location = new Point(cardW - 216, 0),
                    Size = new Size(202, 52),
                    TextAlign = ContentAlignment.MiddleRight,
                    UseMnemonic = false
                };

                PosSizeOption capturedOpt = opt;
                EventHandler clickHandler = (s, e) => SelectOption(capturedOpt);
                card.Click += clickHandler;
                lblSize.Click += clickHandler;
                lblPriceStock.Click += clickHandler;

                card.Controls.Add(lblSize);
                card.Controls.Add(lblPriceStock);
                pnlList.Controls.Add(card);
                _optionCards.Add(card);
                y += 60;
            }

            int footerTop = 84 + listH + 14;

            Label lblQtyTitle = new Label
            {
                Text = "Quantity:",
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.Transparent,
                Location = new Point(24, footerTop + 9),
                AutoSize = true
            };

            Guna2Button btnMinus = new Guna2Button
            {
                Text = "−",
                Location = new Point(116, footerTop),
                Size = new Size(36, 36),
                BorderRadius = 10,
                FillColor = Color.White,
                ForeColor = Color.Black,
                BorderThickness = 1,
                BorderColor = Color.Gray,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            Panel pnlQtyBox = new Panel
            {
                Location = new Point(158, footerTop + 2),
                Size = new Size(52, 32),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _txtQty = new TextBox
            {
                Text = "1",
                Location = new Point(2, 6),
                Size = new Size(46, 20),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.Black,
                BackColor = Color.White,
                BorderStyle = BorderStyle.None,
                TextAlign = HorizontalAlignment.Center,
                MaxLength = 4
            };
            pnlQtyBox.Controls.Add(_txtQty);

            Guna2Button btnPlus = new Guna2Button
            {
                Text = "+",
                Location = new Point(216, footerTop),
                Size = new Size(36, 36),
                BorderRadius = 10,
                FillColor = Color.White,
                ForeColor = Color.Black,
                BorderThickness = 1,
                BorderColor = Color.Gray,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };

            _lblTotal = new Label
            {
                Text = "₱0.00",
                Location = new Point(270, footerTop),
                Size = new Size(206, 36),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 101, 52),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight
            };

            _txtQty.Enter += (s, e) => _txtQty.SelectAll();
            _txtQty.MouseUp += (s, e) => { if (_txtQty.SelectionLength == 0) _txtQty.SelectAll(); };
            _txtQty.KeyPress += (s, e) =>
            {
                if (e.KeyChar == (char)Keys.Enter)
                {
                    e.Handled = true;
                    CommitTypedQuantity(finalCommit: true);
                    if (_btnAdd.Enabled) _btnAdd.PerformClick();
                    return;
                }
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true;
                }
            };
            _txtQty.TextChanged += (s, e) =>
            {
                if (_updatingQtyText) return;
                CommitTypedQuantity(finalCommit: false);
            };
            _txtQty.Leave += (s, e) => CommitTypedQuantity(finalCommit: true);
            btnMinus.Click += (s, e) =>
            {
                if (SelectedQuantity > 1)
                {
                    SelectedQuantity--;
                    RefreshSummary();
                }
            };
            btnPlus.Click += (s, e) =>
            {
                if (SelectedOption != null && SelectedQuantity < SelectedOption.Stock)
                {
                    SelectedQuantity++;
                    RefreshSummary();
                }
                else if (SelectedOption != null)
                {
                    ModalBackdropHelper.ShowToast($"Only {SelectedOption.Stock} left in stock.", isWarning: true);
                }
            };
            pnlOuter.Controls.Add(lblQtyTitle);
            pnlOuter.Controls.Add(btnMinus);
            pnlOuter.Controls.Add(pnlQtyBox);
            pnlOuter.Controls.Add(btnPlus);
            pnlOuter.Controls.Add(_lblTotal);
            int btnTop = footerTop + 52;
            Guna2Button btnCancel = new Guna2Button
            {
                Text = "Cancel",
                Location = new Point(24, btnTop),
                Size = new Size(160, 42),
                BorderRadius = 10,
                FillColor = Color.White,
                ForeColor = Color.Black,
                BorderThickness = 1,
                BorderColor = Color.FromArgb(140, 180, 140),
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancel.Click += (s, e) => { this.DialogResult = DialogResult.Cancel; this.Close(); };
            _btnAdd = new Guna2Button
            {
                Text = "Add to Order",
                Location = new Point(196, btnTop),
                Size = new Size(280, 42),
                BorderRadius = 10,
                FillColor = Color.FromArgb(249, 115, 22),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _btnAdd.Click += (s, e) =>
            {
                if (SelectedOption == null) return;
                CommitTypedQuantity(finalCommit: true);
                this.DialogResult = DialogResult.OK;
                this.Close();
            };
            pnlOuter.Controls.Add(btnCancel);
            pnlOuter.Controls.Add(_btnAdd);
            if (firstAvailable != null)
            {
                SelectOption(firstAvailable);
            }
            else
            {
                _btnAdd.Enabled = false;
                _btnAdd.Text = "Sold Out";
            }
        }
        private void CommitTypedQuantity(bool finalCommit)
        {
            if (_txtQty == null || SelectedOption == null) return;
            string raw = _txtQty.Text.Trim();
            if (string.IsNullOrEmpty(raw))
            {
                if (finalCommit)
                {
                    SelectedQuantity = Math.Min(1, SelectedOption.Stock);
                    RefreshSummary();
                }
                return;
            }
            if (int.TryParse(raw, out int typed))
            {
                if (typed <= 0)
                {
                    if (finalCommit)
                    {
                        SelectedQuantity = Math.Min(1, SelectedOption.Stock);
                        RefreshSummary();
                    }
                    return;
                }
                if (typed > SelectedOption.Stock)
                {
                    int clamped = Math.Max(1, SelectedOption.Stock);
                    SelectedQuantity = clamped;
                    decimal total = SelectedOption.Price * SelectedQuantity;
                    _lblTotal.Text = $"₱{total:N2}";
                    ModalBackdropHelper.ShowToast($"Only {SelectedOption.Stock} left in stock.", isWarning: true);
                    if (_txtQty.IsHandleCreated)
                    {
                        _txtQty.BeginInvoke((Action)(() =>
                        {
                            if (_txtQty.IsDisposed) return;
                            _updatingQtyText = true;
                            _txtQty.Text = clamped.ToString();
                            _txtQty.SelectionStart = _txtQty.Text.Length;
                            _updatingQtyText = false;
                        }));
                    }
                    return;
                }
                SelectedQuantity = typed;
                decimal liveTotal = SelectedOption.Price * SelectedQuantity;
                _lblTotal.Text = $"₱{liveTotal:N2}";
            }
        }
        private void SelectOption(PosSizeOption opt)
        {
            SelectedOption = opt;
            if (SelectedQuantity > opt.Stock) SelectedQuantity = Math.Max(1, opt.Stock);
            foreach (Guna2Panel card in _optionCards)
            {
                if (card.Tag is PosSizeOption item)
                {
                    bool isSelected = (item.MenuItemId == opt.MenuItemId);
                    card.FillColor = isSelected ? Color.FromArgb(255, 237, 213) : (item.Stock <= 0 ? Color.WhiteSmoke : Color.White);
                    card.BorderColor = isSelected ? Color.FromArgb(249, 115, 22) : Color.FromArgb(180, 200, 180);
                    card.BorderThickness = isSelected ? 2 : 1;
                    foreach (Control c in card.Controls)
                    {
                        if (c.Name == "lblSize")
                            c.ForeColor = isSelected ? Color.FromArgb(194, 65, 12) : (item.Stock <= 0 ? Color.Gray : Color.Black);
                    }
                }
            }
            RefreshSummary();
        }
        private void RefreshSummary()
        {
            _updatingQtyText = true;
            if (_txtQty != null) _txtQty.Text = SelectedQuantity.ToString();
            _updatingQtyText = false;
            decimal total = SelectedOption != null ? (SelectedOption.Price * SelectedQuantity) : 0m;
            _lblTotal.Text = $"₱{total:N2}";
        }
    }
}