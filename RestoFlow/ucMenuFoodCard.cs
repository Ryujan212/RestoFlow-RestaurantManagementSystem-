using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class ucMenuFoodCard : UserControl
    {
        public int MenuItemId { get; private set; }
        public event EventHandler OnEditClicked;
        public event EventHandler OnDeleteClicked;
        public event EventHandler OnSelectionToggled;

        private bool _multiSelectMode = false;
        private bool _isSelected = false;
        private Label _customCheckBadge;
        private int _lastWidth = -1;
        private Size _lastRegionSize = Size.Empty;

        private static readonly Dictionary<string, Image> _menuThumbCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private static readonly object _cacheLock = new object();

        public ucMenuFoodCard()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            this.BackColor = Color.White;

            if (lblCategory != null) lblCategory.UseMnemonic = false;
            if (lblFoodName != null) lblFoodName.UseMnemonic = false;

            HideDesignerCheckBoxes(this);

            btnEdit.Click += (s, e) =>
            {
                if (_multiSelectMode)
                {
                    OnSelectionToggled?.Invoke(this, EventArgs.Empty);
                    return;
                }
                OnEditClicked?.Invoke(this, EventArgs.Empty);
            };

            btnDelete.Click += (s, e) =>
            {
                if (_multiSelectMode)
                {
                    OnSelectionToggled?.Invoke(this, EventArgs.Empty);
                    return;
                }
                OnDeleteClicked?.Invoke(this, EventArgs.Empty);
            };

            WireCardSelectionClicks(this);

            this.Load += (s, e) =>
            {
                CardHoverHelper.Attach(this);
                LayoutCardElements();
                SyncCheckBoxVisuals();
            };
            this.Resize += (s, e) =>
            {
                if (this.Width != _lastWidth)
                {
                    _lastWidth = this.Width;
                    LayoutCardElements();
                }
            };
        }

        public static Image PreloadMenuThumbnail(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath)) return null;

            lock (_cacheLock)
            {
                if (_menuThumbCache.TryGetValue(imagePath, out Image cached))
                    return cached;
            }

            if (!File.Exists(imagePath)) return null;

            try
            {
                using (var fs = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var rawImg = Image.FromStream(fs))
                {
                    Bitmap thumb = new Bitmap(240, 140);
                    using (Graphics g = Graphics.FromImage(thumb))
                    {
                        g.SmoothingMode = SmoothingMode.AntiAlias;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.Clear(Color.White);
                        using (GraphicsPath gp = CreateRoundRectPath(new Rectangle(0, 0, 240, 140), 12))
                        {
                            g.SetClip(gp);
                            g.DrawImage(rawImg, 0, 0, 240, 140);
                        }
                    }
                    lock (_cacheLock)
                    {
                        if (!_menuThumbCache.ContainsKey(imagePath))
                            _menuThumbCache[imagePath] = thumb;
                        else
                            thumb.Dispose();

                        return _menuThumbCache[imagePath];
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private static GraphicsPath CreateRoundRectPath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseAllFigures();
            return path;
        }

        private void ApplyRoundedCornersOnce(int radius)
        {
            if (this.Width <= radius * 2 || this.Height <= radius * 2) return;
            if (_lastRegionSize == this.Size && this.Region != null) return;

            _lastRegionSize = this.Size;
            using (GraphicsPath path = CreateRoundRectPath(new Rectangle(0, 0, this.Width, this.Height), radius))
            {
                this.Region?.Dispose();
                this.Region = new Region(path);
            }
        }

        private void HideDesignerCheckBoxes(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Guna2CheckBox || c is CheckBox) c.Visible = false;
                if (c.HasChildren) HideDesignerCheckBoxes(c);
            }
        }

        private void WireCardSelectionClicks(Control parent)
        {
            if (parent == this)
            {
                this.MouseDown += (s, e) =>
                {
                    if (_multiSelectMode && e.Button == MouseButtons.Left)
                        OnSelectionToggled?.Invoke(this, EventArgs.Empty);
                };
            }

            foreach (Control child in parent.Controls)
            {
                if (child == btnEdit || child == btnDelete) continue;

                child.MouseDown += (s, e) =>
                {
                    if (_multiSelectMode && e.Button == MouseButtons.Left)
                        OnSelectionToggled?.Invoke(this, EventArgs.Empty);
                };

                if (child.HasChildren) WireCardSelectionClicks(child);
            }
        }

        private void SyncCheckBoxVisuals()
        {
            HideDesignerCheckBoxes(this);

            Control cardSurface = this;
            foreach (Control c in this.Controls)
            {
                if (c is Guna2Panel gp && gp.Width >= this.Width - 10)
                {
                    cardSurface = gp;
                    break;
                }
            }

            if (_customCheckBadge == null || _customCheckBadge.IsDisposed)
            {
                _customCheckBadge = new Label
                {
                    AutoSize = false,
                    Size = new Size(24, 24),
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Cursor = Cursors.Hand
                };
                _customCheckBadge.Paint += CustomCheckBadge_Paint;
                _customCheckBadge.MouseDown += (s, e) =>
                {
                    if (_multiSelectMode && e.Button == MouseButtons.Left)
                        OnSelectionToggled?.Invoke(this, EventArgs.Empty);
                };
                cardSurface.Controls.Add(_customCheckBadge);
            }
            else if (_customCheckBadge.Parent != cardSurface)
            {
                _customCheckBadge.Parent = cardSurface;
            }

            _customCheckBadge.Location = new Point(cardSurface.ClientSize.Width - 36, 9);
            _customCheckBadge.Text = _isSelected ? "✓" : "";
            _customCheckBadge.ForeColor = Color.White;
            _customCheckBadge.BackColor = _isSelected ? Color.FromArgb(249, 115, 22) : Color.White;
            _customCheckBadge.Visible = _multiSelectMode;

            if (_multiSelectMode)
            {
                _customCheckBadge.BringToFront();
                _customCheckBadge.Invalidate();
            }
        }

        private void CustomCheckBadge_Paint(object sender, PaintEventArgs e)
        {
            if (!(sender is Label lbl)) return;
            using (Pen borderPen = new Pen(_isSelected ? Color.FromArgb(234, 88, 12) : Color.FromArgb(170, 165, 160), 2f))
            {
                e.Graphics.DrawRectangle(borderPen, 1, 1, lbl.Width - 3, lbl.Height - 3);
            }
        }

        public void SetMultiSelectState(bool multiSelectMode, bool isSelected)
        {
            _multiSelectMode = multiSelectMode;
            _isSelected = multiSelectMode && isSelected;

            this.BackColor = _isSelected ? Color.FromArgb(255, 237, 213) : Color.White;

            foreach (Control c in this.Controls)
            {
                if (c is Guna2Panel gp)
                {
                    gp.FillColor = _isSelected ? Color.FromArgb(255, 237, 213) : Color.White;
                    gp.BorderColor = _isSelected ? Color.FromArgb(249, 115, 22) : Color.FromArgb(230, 226, 222);
                    gp.BorderThickness = _isSelected ? 2 : 1;
                }
            }

            SyncCheckBoxVisuals();
            this.Cursor = _multiSelectMode ? Cursors.Hand : Cursors.Default;
            this.Invalidate(true);
        }

        private void LayoutCardElements()
        {
            int contentWidth = Math.Max(120, this.Width - 28);
            this.BackColor = _isSelected ? Color.FromArgb(255, 237, 213) : Color.White;

            if (lblCategory != null)
            {
                lblCategory.UseMnemonic = false;
                lblCategory.AutoSize = false;
                lblCategory.Left = 14;
                lblCategory.Width = Math.Max(80, contentWidth - 30);
                lblCategory.Height = 20;
                lblCategory.AutoEllipsis = true;
            }

            if (picFood != null)
            {
                picFood.Left = 14;
                picFood.Width = contentWidth;
                picFood.SizeMode = PictureBoxSizeMode.StretchImage;
            }

            if (lblFoodName != null)
            {
                lblFoodName.UseMnemonic = false;
                lblFoodName.AutoSize = false;
                lblFoodName.Left = 14;
                lblFoodName.Width = contentWidth;
                lblFoodName.Height = Math.Max(36, (lblPrice != null ? lblPrice.Top - lblFoodName.Top - 6 : 38));
                lblFoodName.AutoEllipsis = true;
                lblFoodName.TextAlign = ContentAlignment.TopLeft;
            }

            if (btnEdit != null && btnDelete != null)
            {
                int gap = 10;
                int btnW = (contentWidth - gap) / 2;
                btnEdit.Left = 14;
                btnEdit.Width = btnW;

                btnDelete.Left = btnEdit.Right + gap;
                btnDelete.Width = btnW;
            }

            ApplyRoundedCornersOnce(16);
            SyncCheckBoxVisuals();
        }

        public void BindMenuItem(int id, string name, string category, decimal price, int stock, string imagePath, bool isAdmin)
        {
            MenuItemId = id;
            this.BackColor = Color.White;
            lblFoodName.UseMnemonic = false;
            lblCategory.UseMnemonic = false;

            lblFoodName.Text = name;
            lblCategory.Text = category;
            lblPrice.Text = $"₱{price:N2}";
            lblStock.Text = stock.ToString();

            lblStock.ForeColor = stock <= 0
                ? Color.FromArgb(220, 38, 38)
                : (stock <= 5
                    ? Color.FromArgb(217, 119, 6)
                    : Color.FromArgb(37, 99, 235));

            btnEdit.Visible = isAdmin;
            btnDelete.Visible = isAdmin;

            Image thumb = PreloadMenuThumbnail(imagePath);
            if (thumb != null)
            {
                picFood.Image = thumb;
            }

            LayoutCardElements();
        }
    }
}
