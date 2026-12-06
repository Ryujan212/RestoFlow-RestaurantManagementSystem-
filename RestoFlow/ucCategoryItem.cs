using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ucCategoryItem : UserControl
    {
        public int CategoryId { get; private set; }
        public string CategoryName { get; private set; }

        public event EventHandler OnEditClicked;
        public event EventHandler OnDeleteClicked;

        public ucCategoryItem()
        {
            InitializeComponent();
            btnEdit.Cursor = Cursors.Hand;
            btnDelete.Cursor = Cursors.Hand;

            lblCategoryName.AutoSize = false;
            lblCategoryName.AutoEllipsis = true;
            lblCategoryName.TextAlign = ContentAlignment.MiddleLeft;

            btnEdit.Padding = new Padding(0);
            btnDelete.Padding = new Padding(0);

            ApplyEditAndDeleteIcons();

            btnEdit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnDelete.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            btnEdit.Click += (s, e) => OnEditClicked?.Invoke(this, EventArgs.Empty);
            btnDelete.Click += (s, e) => OnDeleteClicked?.Invoke(this, EventArgs.Empty);

            this.Layout += (s, e) => LockRowButtonBounds();
        }

        private void ApplyEditAndDeleteIcons()
        {
            btnEdit.Text = "Edit";
            btnEdit.ImageSize = new Size(14, 14);
            btnEdit.ImageOffset = new Point(-3, 0);
            btnEdit.TextOffset = new Point(2, 0);
            btnEdit.Image?.Dispose();
            btnEdit.Image = CreatePencilIcon(btnEdit.ForeColor);

            btnDelete.Text = "Delete";
            btnDelete.ImageSize = new Size(14, 14);
            btnDelete.ImageOffset = new Point(-3, 0);
            btnDelete.TextOffset = new Point(2, 0);
            btnDelete.Image?.Dispose();
            btnDelete.Image = CreateTrashIcon(btnDelete.ForeColor);
        }

        private Bitmap CreatePencilIcon(Color c)
        {
            Bitmap bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(c, 1.8F))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    p.LineJoin = LineJoin.Round;

                    g.DrawPolygon(p, new PointF[]
                    {
                        new PointF(11.5f, 2.5f),
                        new PointF(13.5f, 4.5f),
                        new PointF(5.5f, 12.5f),
                        new PointF(2.5f, 13.5f),
                        new PointF(3.5f, 10.5f)
                    });
                    g.DrawLine(p, 9.8f, 4.2f, 11.8f, 6.2f);
                }
            }
            return bmp;
        }

        private Bitmap CreateTrashIcon(Color c)
        {
            Bitmap bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(c, 1.7F))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;

                    g.DrawLine(p, 3f, 4.5f, 13f, 4.5f);
                    g.DrawLine(p, 6.2f, 2.5f, 9.8f, 2.5f);
                    g.DrawRectangle(p, 4.5f, 4.5f, 7f, 9f);
                    g.DrawLine(p, 6.8f, 7f, 6.8f, 11.2f);
                    g.DrawLine(p, 9.2f, 7f, 9.2f, 11.2f);
                }
            }
            return bmp;
        }

        private void LockRowButtonBounds()
        {
            if (btnEdit == null || btnDelete == null || lblCategoryName == null) return;

            btnDelete.Size = new Size(106, 34);
            btnDelete.Location = new Point(this.Width - btnDelete.Width - 14, (this.Height - btnDelete.Height) / 2);

            btnEdit.Size = new Size(92, 34);
            btnEdit.Location = new Point(btnDelete.Left - btnEdit.Width - 10, (this.Height - btnEdit.Height) / 2);

            lblCategoryName.Location = new Point(16, (this.Height - 32) / 2);
            lblCategoryName.Size = new Size(Math.Max(120, btnEdit.Left - 24), 32);
        }

        public void BindCategory(int id, string name, int dishCount)
        {
            CategoryId = id;
            CategoryName = name;
            lblCategoryName.Text = $"{name}  ({dishCount} {(dishCount == 1 ? "dish" : "dishes")})";
            LockRowButtonBounds();
            ApplyRoundedCard();
        }

        private void ApplyRoundedCard()
        {
            if (this.Width <= 20 || this.Height <= 20) return;
            using (GraphicsPath path = new GraphicsPath())
            {
                int r = 10;
                path.AddArc(0, 0, r, r, 180, 90);
                path.AddArc(this.Width - r, 0, r, r, 270, 90);
                path.AddArc(this.Width - r, this.Height - r, r, r, 0, 90);
                path.AddArc(0, this.Height - r, r, r, 90, 90);
                path.CloseAllFigures();
                this.Region?.Dispose();
                this.Region = new Region(path);
            }
        }
    }
}
