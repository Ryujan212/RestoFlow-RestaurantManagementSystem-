using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public static class ThemeHelper
    {
        public static readonly Color OriginalPageBg = Color.FromArgb(255, 224, 192);
        public static readonly Color OriginalSectionBg = Color.FromArgb(255, 192, 128);

        // Kept for compatibility with Program.cs — no longer hooks Application.Idle tree-walk!
        public static void InstallGlobalNumericFix()
        {
        }

        public static void FixNumericInputs(Control parent)
        {
            if (parent == null || parent.IsDisposed) return;

            if (parent is Guna2NumericUpDown gnudSelf)
            {
                ApplyCleanNumeric(gnudSelf);
            }
            else if (parent is NumericUpDown nudSelf)
            {
                ApplyCleanNumeric(nudSelf);
            }

            foreach (Control ctrl in parent.Controls)
            {
                if (ctrl is Guna2NumericUpDown gnud)
                {
                    ApplyCleanNumeric(gnud);
                }
                else if (ctrl is NumericUpDown nud)
                {
                    ApplyCleanNumeric(nud);
                }

                if (ctrl.HasChildren)
                {
                    FixNumericInputs(ctrl);
                }
            }
        }

        private static void ApplyCleanNumeric(Guna2NumericUpDown gnud)
        {
            if (gnud.Minimum != 0) gnud.Minimum = 0;
            if (gnud.Maximum < 100000) gnud.Maximum = 100000;
            if (gnud.DecimalPlaces != 0) gnud.DecimalPlaces = 0;
        }

        private static void ApplyCleanNumeric(NumericUpDown nud)
        {
            if (nud.Minimum != 0) nud.Minimum = 0;
            if (nud.Maximum < 100000) nud.Maximum = 100000;
            if (nud.DecimalPlaces != 0) nud.DecimalPlaces = 0;
        }

        public static void ApplyGlobalGlassTheme(Control rootContainer)
        {
            if (rootContainer == null) return;

            if (rootContainer is UserControl uc)
            {
                if (uc.BackColor == Color.FromArgb(253, 243, 232) ||
                    uc.BackColor == Color.FromArgb(253, 244, 234) ||
                    uc.BackColor == Color.White)
                {
                    uc.BackColor = OriginalPageBg;
                }
            }

            FixNumericInputs(rootContainer);
        }

        public static void ShowPageLoading(Control pageContainer, Action loadAction, string loadingText = "Loading...")
        {
            loadAction?.Invoke();
        }

        public static void StyleGlassCard(Control card)
        {
            if (card == null) return;

            Color cardWhite = Color.FromArgb(255, 253, 250);
            card.BackColor = cardWhite;

            bool hasGunaPanel = false;
            foreach (Control ctrl in card.Controls)
            {
                if (ctrl is Guna2Panel pnl)
                {
                    hasGunaPanel = true;
                    pnl.FillColor = cardWhite;
                    pnl.BorderRadius = 16;
                    pnl.BorderThickness = 1;
                    pnl.BorderColor = Color.FromArgb(238, 215, 192);
                }
                else if (ctrl is Panel stdPnl)
                {
                    stdPnl.BackColor = cardWhite;
                }
            }

            if (!hasGunaPanel)
            {
                ApplyRoundedRegion(card, 16);
                card.Resize -= Card_RoundResize;
                card.Resize += Card_RoundResize;
                card.Paint -= Card_CleanBorderPaint;
                card.Paint += Card_CleanBorderPaint;
            }
        }

        private static void Card_RoundResize(object sender, EventArgs e)
        {
            if (sender is Control c) ApplyRoundedRegion(c, 16);
        }

        private static void Card_CleanBorderPaint(object sender, PaintEventArgs e)
        {
            if (sender is Control c && c.Width > 2 && c.Height > 2)
            {
                using (var path = GetRoundedPath(new Rectangle(0, 0, c.Width - 1, c.Height - 1), 16))
                using (var pen = new Pen(Color.FromArgb(238, 226, 214), 1.2f))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }

        private static void ApplyRoundedRegion(Control ctrl, int radius)
        {
            if (ctrl.Width <= 0 || ctrl.Height <= 0) return;
            using (var path = GetRoundedPath(new Rectangle(0, 0, ctrl.Width, ctrl.Height), radius))
            {
                ctrl.Region?.Dispose();
                ctrl.Region = new Region(path);
            }
        }

        private static GraphicsPath GetRoundedPath(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void StyleGlassGrid(DataGridView dgv)
        {
            if (dgv == null || dgv.IsDisposed) return;

            Color glassSurface = Color.FromArgb(255, 253, 250);
            Color glassAltRow = Color.FromArgb(253, 248, 243);
            Color glassHeader = Color.FromArgb(255, 244, 233);
            Color glassHover = Color.FromArgb(255, 236, 217);
            Color glassGridLine = Color.FromArgb(242, 228, 214);

            dgv.BackgroundColor = glassSurface;
            dgv.GridColor = glassGridLine;
            dgv.BorderStyle = BorderStyle.None;
            dgv.EnableHeadersVisualStyles = false;

            dgv.ColumnHeadersDefaultCellStyle.BackColor = glassHeader;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(100, 62, 34);
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = glassHeader;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);

            dgv.DefaultCellStyle.BackColor = glassSurface;
            dgv.DefaultCellStyle.ForeColor = Color.FromArgb(40, 35, 30);
            dgv.DefaultCellStyle.SelectionBackColor = glassHover;
            dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 21, 14);

            dgv.AlternatingRowsDefaultCellStyle.BackColor = glassAltRow;
            dgv.AlternatingRowsDefaultCellStyle.SelectionBackColor = glassHover;
            dgv.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 21, 14);

            if (!Equals(dgv.Tag, "GlassGridStyled"))
            {
                dgv.Tag = "GlassGridStyled";
                EnableDoubleBuffer(dgv);
                ApplyRoundedRegion(dgv, 14);
                dgv.Resize += (s, e) => ApplyRoundedRegion(dgv, 14);
            }
        }

        public static void EnableDoubleBuffer(Control ctrl)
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
    }
}
