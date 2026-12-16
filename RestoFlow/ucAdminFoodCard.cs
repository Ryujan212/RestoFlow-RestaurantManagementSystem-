using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ucAdminFoodCard : UserControl
    {
        public int MenuItemId { get; private set; }
        public string ItemName { get; private set; }
        public decimal Price { get; private set; }
        public int Stock { get; private set; }
        public int OriginalStock { get; private set; }

        public event EventHandler OnFoodClicked;

        private bool _isArranging = false;
        private int _lastArrangedWidth = -1;
        private Size _lastRegionSize = Size.Empty;

        private static readonly Font _nameFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        private static readonly Font _priceFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        private static readonly Font _stockFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        private static readonly Dictionary<string, Image> _posThumbCache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private static readonly object _posCacheLock = new object();

        public ucAdminFoodCard()
        {
            InitializeComponent();
            this.DoubleBuffered = true;
            this.BackColor = Color.White;
            this.MinimumSize = Size.Empty;
            this.MaximumSize = Size.Empty;

            this.Cursor = Cursors.Hand;
            this.Click += TriggerClick;
            pcbFoodImage.Click += TriggerClick;
            lblFoodName.Click += TriggerClick;
            lblFoodPrice.Click += TriggerClick;
            lblFoodStock.Click += TriggerClick;

            lblFoodName.Font = _nameFont;
            lblFoodName.ForeColor = Color.FromArgb(30, 28, 26);
            lblFoodName.UseCompatibleTextRendering = true;

            lblFoodPrice.Font = _priceFont;
            lblFoodPrice.ForeColor = Color.FromArgb(22, 101, 52);

            lblFoodStock.Font = _stockFont;

            this.Load += (s, e) =>
            {
                CardHoverHelper.Attach(this);
                ArrangeLayoutIfNeeded(force: true);
            };
            this.Resize += (s, e) =>
            {
                ArrangeLayoutIfNeeded(force: false);
            };
        }

        public static Image PreloadPosThumbnail(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath)) return null;

            lock (_posCacheLock)
            {
                if (_posThumbCache.TryGetValue(imagePath, out Image cached))
                    return cached;
            }

            if (!File.Exists(imagePath)) return null;

            try
            {
                using (var fs = new FileStream(imagePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var rawImg = Image.FromStream(fs))
                {
                    Bitmap thumb = new Bitmap(240, 196);
                    using (Graphics g = Graphics.FromImage(thumb))
                    {
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.DrawImage(rawImg, 0, 0, 240, 196);
                    }
                    lock (_posCacheLock)
                    {
                        if (!_posThumbCache.ContainsKey(imagePath))
                            _posThumbCache[imagePath] = thumb;
                        else
                            thumb.Dispose();

                        return _posThumbCache[imagePath];
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        public static void ClearThumbnailCache()
        {
            lock (_posCacheLock)
            {
                foreach (var img in _posThumbCache.Values)
                {
                    try { img?.Dispose(); } catch { }
                }
                _posThumbCache.Clear();
            }
        }

        private void ApplyRoundedCornersOnce(int radius)
        {
            if (this.Width <= radius * 2 || this.Height <= radius * 2) return;
            if (_lastRegionSize == this.Size && this.Region != null) return;

            _lastRegionSize = this.Size;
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

        private void ArrangeLayoutIfNeeded(bool force)
        {
            if (_isArranging || lblFoodName == null || lblFoodPrice == null || lblFoodStock == null) return;

            int w = this.ClientSize.Width;
            if (!force && w == _lastArrangedWidth && this.Height == 315) return;

            _isArranging = true;
            try
            {
                _lastArrangedWidth = w;
                int pad = 12;
                int innerW = Math.Max(80, w - (pad * 2));

                if (this.Height != 315)
                {
                    this.Height = 315;
                }

                if (pcbFoodImage != null)
                {
                    pcbFoodImage.Left = 0;
                    pcbFoodImage.Top = 0;
                    pcbFoodImage.Width = w;
                    pcbFoodImage.Height = 196;
                    pcbFoodImage.SizeMode = PictureBoxSizeMode.StretchImage;
                }

                lblFoodName.AutoSize = false;
                lblFoodName.AutoEllipsis = false;
                lblFoodName.TextAlign = ContentAlignment.TopLeft;
                lblFoodName.Location = new Point(pad, 208);
                lblFoodName.Size = new Size(innerW, 50);

                int bottomRowTop = 276;

                lblFoodPrice.AutoSize = false;
                lblFoodPrice.TextAlign = ContentAlignment.MiddleLeft;
                lblFoodPrice.Size = new Size(Math.Max(70, (w / 2) - pad), 24);
                lblFoodPrice.Location = new Point(pad, bottomRowTop);

                lblFoodStock.AutoSize = false;
                lblFoodStock.TextAlign = ContentAlignment.MiddleRight;
                lblFoodStock.Size = new Size(Math.Max(85, (w / 2) - pad), 24);
                lblFoodStock.Location = new Point(w - pad - lblFoodStock.Width, bottomRowTop);

                ApplyRoundedCornersOnce(16);
            }
            finally
            {
                _isArranging = false;
            }
        }

        private void TriggerClick(object sender, EventArgs e)
        {
            if (Stock <= 0)
            {
                ModalBackdropHelper.ShowToast($"{ItemName} is currently sold out!", isWarning: true);
                return;
            }
            OnFoodClicked?.Invoke(this, EventArgs.Empty);
        }

        public void BindPosFood(int id, string name, decimal price, int stock, string imagePath)
        {
            MenuItemId = id;
            ItemName = name;
            Price = price;
            OriginalStock = stock;
            Stock = stock;

            lblFoodName.Text = name;
            lblFoodPrice.Text = $"₱{price:N2}";
            UpdateLiveStock(stock);
            ArrangeLayoutIfNeeded(force: true);

            Image thumb = PreloadPosThumbnail(imagePath);
            if (thumb != null)
            {
                pcbFoodImage.Image = thumb;
            }
        }

        public void UpdateLiveStock(int remaining)
        {
            if (Stock == remaining && lblFoodStock.Text != "") return;
            Stock = remaining;
            if (remaining <= 0)
            {
                lblFoodStock.Text = "Sold out";
                lblFoodStock.ForeColor = Color.Firebrick;
                this.BackColor = Color.WhiteSmoke;
            }
            else
            {
                lblFoodStock.Text = $"Stock {remaining}";
                lblFoodStock.ForeColor = Color.FromArgb(107, 114, 128);
                this.BackColor = Color.White;
            }
        }
    }
}
