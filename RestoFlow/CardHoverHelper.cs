using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public static class CardHoverHelper
    {
        public static void Attach(Control card)
        {
            if (card == null || Equals(card.Tag, "HoverAttached") || Equals(card.Tag, "KpiAttached")) return;
            card.Tag = "HoverAttached";

            Guna2Panel innerPanel = card as Guna2Panel;
            if (innerPanel == null)
            {
                foreach (Control c in card.Controls)
                {
                    if (c is Guna2Panel gp && gp.Dock == DockStyle.Fill)
                    {
                        innerPanel = gp;
                        break;
                    }
                }
            }

            Color normalBorder = innerPanel != null ? innerPanel.BorderColor : Color.FromArgb(230, 226, 222);
            Padding baseMargin = card.Margin;
            bool isHovered = false;

            void ApplyHover(bool hover)
            {
                if (card.IsDisposed || isHovered == hover) return;
                isHovered = hover;

                if (hover)
                {
                    card.Margin = new Padding(
                        baseMargin.Left,
                        Math.Max(0, baseMargin.Top - 4),
                        baseMargin.Right,
                        baseMargin.Bottom + 4
                    );

                    if (innerPanel != null)
                    {
                        normalBorder = innerPanel.BorderColor;
                        innerPanel.BorderColor = Color.FromArgb(249, 115, 22);
                        innerPanel.BorderThickness = 2;
                        innerPanel.ShadowDecoration.Enabled = true;
                        innerPanel.ShadowDecoration.Depth = 18;
                        innerPanel.ShadowDecoration.Color = Color.FromArgb(70, 0, 0, 0);
                        innerPanel.ShadowDecoration.Shadow = new Padding(0, 2, 0, 6);
                        innerPanel.ShadowDecoration.BorderRadius = innerPanel.BorderRadius;
                        innerPanel.Invalidate();
                    }
                }
                else
                {
                    card.Margin = baseMargin;

                    if (innerPanel != null)
                    {
                        innerPanel.BorderColor = normalBorder;
                        innerPanel.BorderThickness = 1;
                        innerPanel.ShadowDecoration.Enabled = false;
                        innerPanel.Invalidate();
                    }
                }
            }

            void WireRecursive(Control ctrl)
            {
                ctrl.Cursor = Cursors.Hand;
                ctrl.MouseEnter += (s, e) => ApplyHover(true);
                ctrl.MouseLeave += (s, e) =>
                {
                    if (!card.ClientRectangle.Contains(card.PointToClient(Cursor.Position)))
                    {
                        ApplyHover(false);
                    }
                };

                foreach (Control child in ctrl.Controls)
                {
                    WireRecursive(child);
                }
            }

            WireRecursive(card);
        }

        public static void AttachKpiCard(Guna2Panel pnl, Color topTintColor)
        {
            if (pnl == null || Equals(pnl.Tag, "KpiAttached")) return;
            pnl.Tag = "KpiAttached";

            pnl.Region = null;
            pnl.BorderRadius = 14;
            pnl.BorderThickness = 1;
            pnl.BorderColor = Color.FromArgb(232, 228, 224);
            pnl.FillColor = Color.White;
            pnl.UseTransparentBackground = true;

            int baseTop = pnl.Top;
            bool isLifted = false;

            pnl.Paint += (s, e) =>
            {
                if (pnl.Width <= 4 || pnl.Height <= 4) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle topBand = new Rectangle(1, 1, pnl.Width - 2, Math.Min(58, pnl.Height / 2));
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    topBand,
                    Color.FromArgb(55, topTintColor),
                    Color.FromArgb(0, Color.White),
                    LinearGradientMode.Vertical))
                {
                    e.Graphics.FillRectangle(brush, topBand);
                }
            };

            void SetLift(bool lift)
            {
                if (pnl.IsDisposed || isLifted == lift) return;
                isLifted = lift;

                if (lift)
                {
                    pnl.Region = null;
                    pnl.Top = baseTop - 3;
                    pnl.BorderColor = Color.FromArgb(220, 215, 210);
                    pnl.ShadowDecoration.Enabled = true;
                    pnl.ShadowDecoration.Depth = 20;
                    pnl.ShadowDecoration.Color = Color.FromArgb(75, 0, 0, 0);
                    pnl.ShadowDecoration.Shadow = new Padding(0, 2, 0, 6);
                    pnl.ShadowDecoration.BorderRadius = pnl.BorderRadius;
                    pnl.BringToFront();
                }
                else
                {
                    pnl.Top = baseTop;
                    pnl.BorderColor = Color.FromArgb(232, 228, 224);
                    pnl.ShadowDecoration.Enabled = false;
                }
                pnl.Invalidate();
            }

            void Wire(Control ctrl)
            {
                ctrl.Cursor = Cursors.Hand;
                ctrl.MouseEnter += (s, e) => SetLift(true);
                ctrl.MouseLeave += (s, e) =>
                {
                    if (!pnl.ClientRectangle.Contains(pnl.PointToClient(Cursor.Position)))
                    {
                        SetLift(false);
                    }
                };
                foreach (Control child in ctrl.Controls) Wire(child);
            }

            Wire(pnl);
        }
    }
}
