using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RestoFlow
{
    public static class ToastNotification
    {
        public static void Show(Control parentContext, string message)
        {
            Form hostForm = parentContext?.FindForm() ?? Application.OpenForms[0];
            if (hostForm == null) return;

            Panel toast = new Panel
            {
                Height = 46,
                Width = Math.Max(240, TextRenderer.MeasureText(message, new Font("Segoe UI", 9.5F, FontStyle.Bold)).Width + 75),
                BackColor = Color.White,
                Padding = new Padding(12, 8, 16, 8)
            };

            // Position at bottom-right of the main window
            toast.Location = new Point(
                hostForm.ClientSize.Width - toast.Width - 28,
                hostForm.ClientSize.Height - toast.Height - 24
            );
            toast.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            // Draw rounded card border + dark circle check icon
            toast.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle rect = new Rectangle(0, 0, toast.Width - 1, toast.Height - 1);
                int r = 14;

                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddArc(rect.X, rect.Y, r, r, 180, 90);
                    path.AddArc(rect.Right - r, rect.Y, r, r, 270, 90);
                    path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - r, r, r, 90, 90);
                    path.CloseFigure();

                    toast.Region = new Region(path);
                    using (Pen borderPen = new Pen(Color.FromArgb(228, 224, 220), 1.5f))
                        e.Graphics.DrawPath(borderPen, path);
                }

                // Dark circle check badge on the left
                int circleSize = 20;
                int cx = 14;
                int cy = (toast.Height - circleSize) / 2;
                using (SolidBrush darkBrush = new SolidBrush(Color.FromArgb(28, 25, 23)))
                    e.Graphics.FillEllipse(darkBrush, cx, cy, circleSize, circleSize);

                using (Pen checkPen = new Pen(Color.White, 2f))
                {
                    e.Graphics.DrawLine(checkPen, cx + 5, cy + 10, cx + 9, cy + 14);
                    e.Graphics.DrawLine(checkPen, cx + 9, cy + 14, cx + 15, cy + 6);
                }

                // Message text
                using (SolidBrush txtBrush = new SolidBrush(Color.FromArgb(30, 28, 26)))
                using (Font f = new Font("Segoe UI", 9.5F, FontStyle.Bold))
                using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center })
                {
                    Rectangle textRect = new Rectangle(cx + circleSize + 10, 0, toast.Width - (cx + circleSize + 20), toast.Height);
                    e.Graphics.DrawString(message, f, txtBrush, textRect, sf);
                }
            };

            hostForm.Controls.Add(toast);
            toast.BringToFront();

            // Auto-dismiss after 3 seconds
            Timer closeTimer = new Timer { Interval = 3000 };
            closeTimer.Tick += (s, e) =>
            {
                closeTimer.Stop();
                closeTimer.Dispose();
                if (!toast.IsDisposed)
                {
                    hostForm.Controls.Remove(toast);
                    toast.Dispose();
                }
            };
            closeTimer.Start();
        }
    }
}
