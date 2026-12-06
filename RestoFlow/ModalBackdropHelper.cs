using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public static class ModalBackdropHelper
    {
        private static Timer _watchTimer;
        private static readonly Color ModalMintGreen = Color.FromArgb(192, 255, 192);
        private static readonly Color SolidBlackText = Color.Black;
        private static readonly Color PlaceholderGray = Color.FromArgb(130, 130, 130);

        public static void EnableGlobalModalBackdrop()
        {
            if (_watchTimer != null) return;

            _watchTimer = new Timer { Interval = 120 };
            _watchTimer.Tick += (s, e) =>
            {
                if (Application.OpenForms.Count <= 1) return;

                Form mainForm = null;
                Form pendingModal = null;

                foreach (Form f in Application.OpenForms)
                {
                    if (f.IsDisposed || !f.Visible) continue;
                    if (f is Form1) mainForm = f;
                    else if (f.Modal && !Equals(f.Tag, "BackdropAttached")) pendingModal = f;
                }

                if (mainForm != null && pendingModal != null)
                {
                    pendingModal.Tag = "BackdropAttached";
                    ApplyMintGreenTheme(pendingModal, mainForm);
                    AttachFastBlur(mainForm, pendingModal);
                }
            };
            _watchTimer.Start();
        }

        private static string CleanSingleLineText(string raw)
        {
            return (raw ?? "").Replace("\r", "").Replace("\n", "").Trim();
        }

        private static void ApplyMintGreenTheme(Form modalForm, Form ownerForm)
        {
            try
            {
                modalForm.FormBorderStyle = FormBorderStyle.None;
                modalForm.BackColor = ModalMintGreen;
                StyleChildControls(modalForm);
                AlignAllFooterButtons(modalForm);

                modalForm.Location = new Point(
                    ownerForm.Left + (ownerForm.Width - modalForm.Width) / 2,
                    ownerForm.Top + (ownerForm.Height - modalForm.Height) / 2
                );
                ApplyRoundedCorners(modalForm, 16);
                modalForm.Resize += (s, e) => ApplyRoundedCorners(modalForm, 16);
            }
            catch { }
        }

        private static void AlignAllFooterButtons(Form modalForm)
        {
            List<Guna2Button> bottomBtns = new List<Guna2Button>();

            void CollectBottomButtons(Control parent)
            {
                foreach (Control c in parent.Controls)
                {
                    if (c is Guna2Button btn && btn.Visible)
                    {
                        Point screenPt = btn.PointToScreen(Point.Empty);
                        Point formPt = modalForm.PointToClient(screenPt);
                        if (formPt.Y >= modalForm.ClientSize.Height - 95)
                        {
                            bottomBtns.Add(btn);
                        }
                    }
                    if (c.HasChildren && !(c is Guna2Button))
                    {
                        CollectBottomButtons(c);
                    }
                }
            }

            CollectBottomButtons(modalForm);

            if (bottomBtns.Count >= 2)
            {
                Guna2Button cancelBtn = null;
                foreach (var b in bottomBtns)
                {
                    if (CleanSingleLineText(b.Text).Equals("Cancel", StringComparison.OrdinalIgnoreCase))
                    {
                        cancelBtn = b;
                        break;
                    }
                }

                Guna2Button refBtn = cancelBtn ?? bottomBtns[0];
                int targetScreenY = refBtn.PointToScreen(Point.Empty).Y;
                int targetHeight = refBtn.Height;

                foreach (var b in bottomBtns)
                {
                    b.Height = targetHeight;
                    int currentScreenY = b.PointToScreen(Point.Empty).Y;
                    int deltaY = targetScreenY - currentScreenY;
                    if (deltaY != 0)
                    {
                        b.Top += deltaY;
                    }
                }
            }
        }

        private static void ApplyRoundedCorners(Control ctrl, int radius)
        {
            if (ctrl == null || ctrl.Width <= radius * 2 || ctrl.Height <= radius * 2) return;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(0, 0, radius, radius, 180, 90);
                path.AddArc(ctrl.Width - radius, 0, radius, radius, 270, 90);
                path.AddArc(ctrl.Width - radius, ctrl.Height - radius, radius, radius, 0, 90);
                path.AddArc(0, ctrl.Height - radius, radius, radius, 90, 90);
                path.CloseAllFigures();
                ctrl.Region?.Dispose();
                ctrl.Region = new Region(path);
            }
        }

        private static void StyleChildControls(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Label lbl)
                {
                    lbl.BackColor = Color.Transparent;
                    lbl.ForeColor = SolidBlackText;
                }
                else if (c is Guna2TextBox gtb)
                {
                    gtb.ForeColor = SolidBlackText;
                    gtb.PlaceholderForeColor = PlaceholderGray;
                    gtb.FocusedState.ForeColor = SolidBlackText;
                    gtb.HoverState.ForeColor = SolidBlackText;
                    gtb.DisabledState.ForeColor = Color.FromArgb(90, 90, 90);
                }
                else if (c is TextBox tb)
                {
                    tb.ForeColor = SolidBlackText;
                }
                else if (c is Guna2ComboBox gcmb)
                {
                    gcmb.ForeColor = SolidBlackText;
                    gcmb.ItemsAppearance.ForeColor = SolidBlackText;
                    gcmb.FocusedState.ForeColor = SolidBlackText;
                    gcmb.HoverState.ForeColor = SolidBlackText;
                }
                else if (c is ComboBox cmb)
                {
                    cmb.ForeColor = SolidBlackText;
                }
                else if (c is NumericUpDown nud)
                {
                    nud.ForeColor = SolidBlackText;
                }
                else if (c is Guna2NumericUpDown gnud)
                {
                    gnud.ForeColor = SolidBlackText;
                }
                else if (c is CheckBox chk)
                {
                    chk.BackColor = Color.Transparent;
                    chk.ForeColor = SolidBlackText;
                }
                else if (c is PictureBox pb && pb.Width >= 80 && pb.Height >= 80)
                {
                    pb.SizeMode = PictureBoxSizeMode.StretchImage;
                    ApplyRoundedCorners(pb, 12);
                }
                else if (c is Guna2Button gbtn)
                {
                    AttachSavingState(gbtn);
                }
                else if (c is Panel pnl && !(c is FlowLayoutPanel))
                {
                    if (pnl.BackColor == Color.White || pnl.BackColor == SystemColors.Control || pnl.BackColor == Color.FromArgb(248, 246, 243))
                    {
                        pnl.BackColor = ModalMintGreen;
                    }
                }
                else if (c is Guna2Panel gp)
                {
                    if (gp.FillColor == Color.White || gp.FillColor == Color.FromArgb(248, 246, 243))
                    {
                        gp.FillColor = ModalMintGreen;
                    }
                }

                if (c.HasChildren)
                {
                    StyleChildControls(c);
                }
            }
        }

        private static void AttachSavingState(Guna2Button btn)
        {
            if (btn == null || Equals(btn.Tag, "SavingHooked")) return;

            string txt = CleanSingleLineText(btn.Text).ToLower();
            string name = (btn.Name ?? "").Trim().ToLower();

            // Skip Cancel / Upload / Browse / Delete buttons; hook all Save / Update / Submit / Log / Create buttons
            if (txt == "cancel" || txt.Contains("upload") || txt.Contains("browse") || txt.Contains("delete") || txt.Contains("remove"))
                return;

            bool isPrimarySave = txt.Contains("save") || txt.Contains("update") || txt.Contains("create")
                              || txt.Contains("submit") || txt.Contains("confirm") || txt.Contains("record")
                              || txt.Contains("log") || txt.StartsWith("add")
                              || name.Contains("save") || name.Contains("update") || name.Contains("submit") || name.Contains("log");

            if (!isPrimarySave) return;

            btn.Tag = "SavingHooked";
            bool isBusy = false;

            btn.MouseDown += (s, e) =>
            {
            if (e.Button != MouseButtons.Left || isBusy || !btn.Enabled) return;
            isBusy = true;

            string currentText = CleanSingleLineText(btn.Text);
            Color currentFill = btn.FillColor;

            btn.Text = currentText.StartsWith("Update", StringComparison.OrdinalIgnoreCase)
                ? "Updating..."
                : "Saving...";
            btn.FillColor = Color.FromArgb(251, 189, 130);
            btn.Cursor = Cursors.WaitCursor;
            btn.Update();

            // Hold for 3 full seconds so user clearly sees "Saving..." before Click executes
            Stopwatch sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < 3000 && !btn.IsDisposed)
            {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(15);
                }
                if (!btn.IsDisposed)
                {
                    btn.Text = currentText;
                    btn.FillColor = currentFill;
                    btn.Cursor = Cursors.Hand;
                }
                isBusy = false;
            };
        }
        private static void AttachFastBlur(Form ownerForm, Form modalDialog)
        {
            try
            {
                int w = ownerForm.ClientSize.Width;
                int h = ownerForm.ClientSize.Height;
                if (w <= 20 || h <= 20) return;
                Point screenTopLeft = ownerForm.PointToScreen(Point.Empty);
                int smallW = Math.Max(1, w / 14);
                int smallH = Math.Max(1, h / 14);
                Bitmap finalBlur = new Bitmap(w, h);
                using (Bitmap raw = new Bitmap(w, h))
                using (Graphics gRaw = Graphics.FromImage(raw))
                {
                    gRaw.CopyFromScreen(screenTopLeft, Point.Empty, new Size(w, h));
                    using (Bitmap small = new Bitmap(smallW, smallH))
                    using (Graphics gSmall = Graphics.FromImage(small))
                    {
                        gSmall.InterpolationMode = InterpolationMode.Bilinear;
                        gSmall.DrawImage(raw, 0, 0, smallW, smallH);
                        using (Graphics gFinal = Graphics.FromImage(finalBlur))
                        {
                            gFinal.InterpolationMode = InterpolationMode.Bilinear;
                            gFinal.DrawImage(small, 0, 0, w, h);
                            using (SolidBrush tint = new SolidBrush(Color.FromArgb(110, 18, 14, 10)))
                            {
                                gFinal.FillRectangle(tint, 0, 0, w, h);
                            }
                        }
                    }
                }
                PictureBox pbOverlay = new PictureBox
                {
                    Image = finalBlur,
                    SizeMode = PictureBoxSizeMode.Normal,
                    Location = Point.Empty,
                    Size = new Size(w, h)
                };
                ownerForm.Controls.Add(pbOverlay);
                pbOverlay.BringToFront();
                modalDialog.FormClosed += (s, e) =>
                {
                    try
                    {
                        if (!ownerForm.IsDisposed && ownerForm.Controls.Contains(pbOverlay))
                            ownerForm.Controls.Remove(pbOverlay);
                        pbOverlay.Image?.Dispose();
                        pbOverlay.Dispose();
                    }
                    catch { }
                };
            }
            catch { }
        }
    }
}