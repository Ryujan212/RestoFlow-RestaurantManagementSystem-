using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;

namespace RestoFlow
{
    public static class Base44GridStyler
    {
        public static void Apply(DataGridView dgv, string statusColumnHeader = "STATUS", params string[] actionColumnHeaders)
        {
            if (dgv == null) return;

            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.ReadOnly = true;
            dgv.RowHeadersVisible = false;
            dgv.EnableHeadersVisualStyles = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Clean borderless horizontal-only lines (Base44 look)
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.None;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv.GridColor = Color.FromArgb(241, 238, 234);

            // Header styling
            dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 40;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(250, 248, 245);
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(120, 113, 108);
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 10, 0);
            dgv.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(250, 248, 245);
            dgv.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(120, 113, 108);

            // Row styling
            dgv.RowTemplate.Height = 46;
            dgv.DefaultCellStyle.BackColor = Color.White;
            dgv.DefaultCellStyle.ForeColor = Color.FromArgb(41, 37, 36);
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            dgv.DefaultCellStyle.Padding = new Padding(10, 4, 10, 4);
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(253, 248, 243);
            dgv.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 28, 26);

            // Custom paint pill badges for STATUS and teal/orange links for ACTIONS
            dgv.CellPainting -= Dgv_CellPainting;
            dgv.CellPainting += Dgv_CellPainting;
        }

        private static void Dgv_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            DataGridView dgv = (DataGridView)sender;
            string header = dgv.Columns[e.ColumnIndex].HeaderText.Trim().ToUpper();
            string val = e.FormattedValue?.ToString() ?? "";

            // 1. Pill Badge Rendering for STATUS column
            if (header == "STATUS" && !string.IsNullOrWhiteSpace(val))
            {
                e.PaintBackground(e.CellBounds, true);

                Color pillBg = Color.FromArgb(243, 244, 246);
                Color pillFg = Color.FromArgb(75, 85, 99);

                string lower = val.ToLower();
                if (lower.Contains("paid") || lower.Contains("in stock") || lower.Contains("received") || lower.Contains("served") || lower.Contains("completed"))
                {
                    pillBg = Color.FromArgb(220, 252, 231); // Soft mint green
                    pillFg = Color.FromArgb(21, 128, 61);   // Rich green text
                }
                else if (lower.Contains("out of stock") || lower.Contains("refund") || lower.Contains("cancel"))
                {
                    pillBg = Color.FromArgb(254, 226, 226); // Soft rose red
                    pillFg = Color.FromArgb(185, 28, 28);   // Deep red text
                }
                else if (lower.Contains("low stock") || lower.Contains("prepar") || lower.Contains("order") || lower.Contains("pending"))
                {
                    pillBg = Color.FromArgb(254, 243, 199); // Soft amber
                    pillFg = Color.FromArgb(180, 83, 9);    // Warm amber text
                }

                using (Font badgeFont = new Font("Segoe UI", 8F, FontStyle.Bold))
                {
                    Size textSize = TextRenderer.MeasureText(val, badgeFont);
                    int pillW = textSize.Width + 14;
                    int pillH = 22;
                    int px = e.CellBounds.X + 10;
                    int py = e.CellBounds.Y + (e.CellBounds.Height - pillH) / 2;
                    Rectangle pillRect = new Rectangle(px, py, pillW, pillH);

                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath path = GetRoundedRect(pillRect, 11))
                    using (SolidBrush bgBrush = new SolidBrush(pillBg))
                    {
                        e.Graphics.FillPath(bgBrush, path);
                    }

                    TextRenderer.DrawText(e.Graphics, val, badgeFont, pillRect, pillFg,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }

                e.Handled = true;
            }
            // 2. Clean Action Link Rendering for RECEIPT / ACTION / ACTIONS columns
            else if ((header == "RECEIPT" || header == "ACTION" || header == "ACTIONS") && !string.IsNullOrWhiteSpace(val))
            {
                e.PaintBackground(e.CellBounds, true);
                Color linkColor = val.Contains("Restock") || val.Contains("Mark")
                    ? Color.FromArgb(217, 119, 6)   // Warm amber/orange
                    : Color.FromArgb(13, 148, 136); // Teal ("View" / "View order")

                using (Font linkFont = new Font("Segoe UI", 8.5F, FontStyle.Bold))
                {
                    TextRenderer.DrawText(e.Graphics, val, linkFont, e.CellBounds, linkColor,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                }
                e.Handled = true;
            }
        }
        public static void AnimateBarChart(System.Windows.Forms.DataVisualization.Charting.Chart chart, System.Collections.Generic.List<string> labels, System.Collections.Generic.List<decimal> targetValues)
        {
            if (chart == null || chart.Series.Count == 0) return;

            var series = chart.Series.First();
            var area = chart.ChartAreas.First();
            series.Points.Clear();

            if (labels.Count == 0) return;

            decimal maxVal = 0m;
            foreach (decimal v in targetValues) if (v > maxVal) maxVal = v;
            if (maxVal > 0)
            {
                area.AxisY.Maximum = (double)(maxVal * 1.15m);
            }
            area.AxisY.Minimum = 0;

            series.SetCustomProperty("PointWidth", "0.55");

            for (int i = 0; i < labels.Count; i++)
            {
                series.Points.AddXY(labels.ElementAt(i), 0);
            }

            int steps = 24;
            int currentStep = 0;
            Timer animTimer = new Timer { Interval = 16 };
            animTimer.Tick += (s, e) =>
            {
                currentStep++;
                double progress = 1.0 - Math.Pow(1.0 - ((double)currentStep / steps), 3);

                if (currentStep >= steps)
                {
                    progress = 1.0;
                    animTimer.Stop();
                    animTimer.Dispose();
                }

                if (!chart.IsDisposed && series.Points.Count == targetValues.Count)
                {
                    for (int i = 0; i < targetValues.Count; i++)
                    {
                        series.Points.ElementAt(i).SetValueY((double)targetValues.ElementAt(i) * progress);
                    }
                    chart.Invalidate();
                }
            };
            animTimer.Start();
        }



        private static GraphicsPath GetRoundedRect(Rectangle bounds, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
