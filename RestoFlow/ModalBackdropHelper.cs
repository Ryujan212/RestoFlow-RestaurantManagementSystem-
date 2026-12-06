using System;
using System.Collections;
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
        private static SaveDelayMessageFilter _clickFilter;
        private static Form _activeToastForm;
        private static readonly Color ModalMintGreen = Color.FromArgb(192, 255, 192);
        private static readonly Color SolidBlackText = Color.Black;
        private static readonly Color PlaceholderGray = Color.FromArgb(130, 130, 130);

        public static void EnableGlobalModalBackdrop()
        {
            if (_clickFilter == null)
            {
                _clickFilter = new SaveDelayMessageFilter();
                Application.AddMessageFilter(_clickFilter);
            }

            if (_watchTimer != null) return;

            _watchTimer = new Timer { Interval = 50 };
            _watchTimer.Tick += (s, e) =>
            {
                if (Application.OpenForms.Count == 0) return;

                Form mainForm = null;
                ArrayList pendingModals = new ArrayList();

                foreach (Form f in Application.OpenForms)
                {
                    if (f.IsDisposed || !f.Visible) continue;
                    if (Equals(f.Tag, "GlobalToastWindow")) continue;

                    if (f is Form1) mainForm = f;
                    else if (f.Modal && !Equals(f.Tag, "BackdropAttached"))
                    {
                        pendingModals.Add(f);
                    }

                    HookAllGridActions(f);
                }

                if (mainForm != null && pendingModals.Count > 0)
                {
                    foreach (Form modal in pendingModals)
                    {
                        modal.Tag = "BackdropAttached";
                        ApplyMintGreenTheme(modal, mainForm);
                        AttachFastBlur(mainForm, modal);
                    }
                }
            };
            _watchTimer.Start();
        }

        private static void HookAllGridActions(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is DataGridView dgv && !Equals(dgv.Tag, "GlobalGridHooked"))
                {
                    dgv.Tag = "GlobalGridHooked";
                    string pendingMessage = "";
                    DateTime clickTime = DateTime.MinValue;

                    dgv.CellMouseDown += (s, e) =>
                    {
                        if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
                        string colHeader = (dgv.Columns[e.ColumnIndex].HeaderText ?? "").ToLower();
                        string colName = (dgv.Columns[e.ColumnIndex].Name ?? "").ToLower();
                        string cellVal = Convert.ToString(dgv.Rows[e.RowIndex].Cells[e.ColumnIndex].Value ?? "").ToLower();

                        string rowLabel = ExtractGridRowName(dgv, e.RowIndex);

                        if (colHeader.Contains("delete") || colHeader.Contains("remove") ||
                            colName.Contains("delete") || colName.Contains("remove") ||
                            cellVal == "delete" || cellVal == "remove")
                        {
                            pendingMessage = !string.IsNullOrEmpty(rowLabel)
                                ? $"{rowLabel} removed."
                                : "Item removed.";
                            clickTime = DateTime.Now;
                        }
                        else if (cellVal == "mark received" || colHeader.Contains("receive"))
                        {
                            pendingMessage = !string.IsNullOrEmpty(rowLabel)
                                ? $"PO {rowLabel} received & stock updated."
                                : "Order received & stock updated.";
                            clickTime = DateTime.Now;
                        }
                        else
                        {
                            pendingMessage = "";
                        }
                    };

                    dgv.RowsRemoved += (s, e) =>
                    {
                        if (!string.IsNullOrEmpty(pendingMessage) && (DateTime.Now - clickTime).TotalSeconds < 15)
                        {
                            string msg = pendingMessage;
                            pendingMessage = "";
                            ShowToast(msg);
                        }
                    };
                }

                if (c.HasChildren)
                {
                    HookAllGridActions(c);
                }
            }
        }

        private static string ExtractGridRowName(DataGridView dgv, int rowIndex)
        {
            try
            {
                if (rowIndex < 0 || rowIndex >= dgv.Rows.Count) return "";
                DataGridViewRow row = dgv.Rows[rowIndex];

                foreach (DataGridViewCell cell in row.Cells)
                {
                    if (!cell.Visible || cell.Value == null) continue;
                    string txt = CleanSingleLineText(cell.Value.ToString());
                    if (string.IsNullOrEmpty(txt) || txt == "—") continue;

                    string lower = txt.ToLower();
                    if (lower == "edit" || lower == "delete" || lower == "remove" || lower == "restock" ||
                        lower == "view order" || lower == "mark received" || lower == "completed")
                        continue;

                    return txt.Length > 28 ? txt.Substring(0, 25) + "..." : txt;
                }
            }
            catch { }
            return "";
        }

        public static void ShowToast(string message, bool isWarning = false)
        {
            try
            {
                Form mainForm = null;
                foreach (Form f in Application.OpenForms)
                {
                    if (f.IsDisposed || !f.Visible) continue;
                    if (f is Form1) { mainForm = f; break; }
                }

                if (mainForm == null && Application.OpenForms.Count > 0)
                    mainForm = Application.OpenForms[0];
                if (mainForm == null) return;

                if (_activeToastForm != null && !_activeToastForm.IsDisposed)
                {
                    _activeToastForm.Close();
                    _activeToastForm.Dispose();
                }

                Color bg = isWarning ? Color.FromArgb(254, 242, 242) : Color.White;
                Color border = isWarning ? Color.FromArgb(248, 113, 113) : Color.FromArgb(214, 211, 209);
                Color textCol = isWarning ? Color.FromArgb(185, 28, 28) : Color.FromArgb(24, 24, 27);

                int toastW = 350;
                int toastH = 48;

                ToastPopupForm toastWin = new ToastPopupForm
                {
                    Tag = "GlobalToastWindow",
                    FormBorderStyle = FormBorderStyle.None,
                    StartPosition = FormStartPosition.Manual,
                    ShowInTaskbar = false,
                    TopMost = true,
                    Size = new Size(toastW, toastH),
                    BackColor = bg
                };

                Guna2Panel card = new Guna2Panel
                {
                    Dock = DockStyle.Fill,
                    BorderRadius = 10,
                    BorderThickness = 1,
                    BorderColor = border,
                    FillColor = bg
                };

                Label lbl = new Label
                {
                    Text = (isWarning ? "⚠  " : "✔  ") + message,
                    Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                    ForeColor = textCol,
                    BackColor = bg,
                    AutoSize = false,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(16, 0, 14, 0)
                };

                card.Controls.Add(lbl);
                toastWin.Controls.Add(card);

                Point bottomRight = mainForm.PointToScreen(new Point(mainForm.ClientSize.Width, mainForm.ClientSize.Height));
                toastWin.Location = new Point(
                    bottomRight.X - toastW - 24,
                    bottomRight.Y - toastH - 22
                );

                ApplyRoundedCorners(toastWin, 10);
                _activeToastForm = toastWin;
                toastWin.Show(mainForm);

                Timer dismissTimer = new Timer { Interval = 3200 };
                dismissTimer.Tick += (s, e) =>
                {
                    dismissTimer.Stop();
                    dismissTimer.Dispose();
                    if (!toastWin.IsDisposed)
                    {
                        toastWin.Close();
                        toastWin.Dispose();
                    }
                };
                dismissTimer.Start();
            }
            catch { }
        }

        private class ToastPopupForm : Form
        {
            protected override bool ShowWithoutActivation => true;
        }

        private class SaveDelayMessageFilter : IMessageFilter
        {
            private bool _isProcessing = false;
            private Control _bypassBtn = null;

            public bool PreFilterMessage(ref Message m)
            {
                const int WM_LBUTTONDOWN = 0x0201;
                const int WM_LBUTTONUP = 0x0202;

                if (m.Msg != WM_LBUTTONDOWN && m.Msg != WM_LBUTTONUP)
                    return false;

                Control ctrl = Control.FromHandle(m.HWnd);
                if (ctrl == null || !ctrl.Enabled)
                    return false;

                // 1. Universal Delete / Remove detector
                if (m.Msg == WM_LBUTTONUP)
                {
                    Control deleteTarget = FindDeleteControl(ctrl);
                    if (deleteTarget != null)
                    {
                        Control cardOrRow = FindItemContainer(deleteTarget);
                        Control listContainer = cardOrRow?.Parent;
                        int initialCount = listContainer != null ? listContainer.Controls.Count : -1;
                        string extractedName = ExtractCardTitle(cardOrRow);
                        Timer postDeleteCheck = new Timer { Interval = 180 };
                        int ticks = 0;
                        postDeleteCheck.Tick += (s, e) =>
                        {
                            ticks++;
                            foreach (Form openF in Application.OpenForms)
                            {
                                if (openF.Modal && openF.GetType().Name == "MessageBoxForm")
                                    return;
                            }
                            bool wasRemoved = deleteTarget.IsDisposed
                            || deleteTarget.Parent == null
                            || (cardOrRow != null && (cardOrRow.IsDisposed || cardOrRow.Parent == null))
                            || (listContainer != null && !listContainer.IsDisposed && listContainer.Controls.Count != initialCount);
                            if (wasRemoved)
                            {
                                postDeleteCheck.Stop();
                                postDeleteCheck.Dispose();
                                string toastMsg = !string.IsNullOrEmpty(extractedName)
                                ? $"{extractedName} removed."
                                : "Removed successfully.";
                                ShowToast(toastMsg);
                            }
                            else if (ticks >= 12)
                            {
                                postDeleteCheck.Stop();
                                postDeleteCheck.Dispose();
                            }
                        };
                        postDeleteCheck.Start();
                        return false;
                    }
                }
                // 2. Universal Save / Update / Add detector for ANY button inside ANY popup form
                Control btn = FindClickableActionControl(ctrl);
                if (btn == null || !btn.Enabled)
                    return false;
                if (ReferenceEquals(btn, _bypassBtn))
                    return false;
                if (!IsSaveOrUpdateAction(btn))
                    return false;
                if (_isProcessing)
                    return true;
                if (m.Msg == WM_LBUTTONDOWN)
                    return true;
                if (m.Msg == WM_LBUTTONUP)
                {
                    _isProcessing = true;
                    RunThreeSecondSaveThenClick(btn);
                    return true;
                }
                return false;
            }
            private Control FindClickableActionControl(Control c)
            {
                Control cur = c;
                int depth = 0;
                while (cur != null && depth < 4)
                {
                    if (cur is ButtonBase || cur.GetType().Name.Contains("Button"))
                        return cur;
                    cur = cur.Parent;
                    depth++;
                }
                return null;
            }
            private bool IsSaveOrUpdateAction(Control btn)
            {
                Form hostForm = btn.FindForm();
                if (hostForm == null || hostForm is Form1 || Equals(hostForm.Tag, "GlobalToastWindow"))
                    return false;
                string txt = CleanSingleLineText(btn.Text).ToLower();
                string name = (btn.Name ?? "").Trim().ToLower();
                if (txt.StartsWith("+"))
                    return false;
                if (txt == "cancel" || txt == "done" || txt == "close" || txt == "edit" || txt == "delete"
                || txt.Contains("upload") || txt.Contains("browse") || txt.Contains("remove") || txt.Contains("clear"))
                    return false;
                return txt.Contains("save") || txt.Contains("update") || txt.Contains("create")
                || txt.Contains("submit") || txt.Contains("confirm") || txt.Contains("record")
                || txt.Contains("log") || txt.StartsWith("add")
                || name.Contains("save") || name.Contains("update") || name.Contains("submit") || name.Contains("log") || name.Contains("add");
            }
            private string ExtractCardTitle(Control container)
            {
                if (container == null) return "";
                string bestCandidate = "";
                int highestTop = int.MaxValue;
                void ScanLabels(Control parent)
                {
                    foreach (Control c in parent.Controls)
                    {
                        if (c is Label lbl && lbl.Visible)
                        {
                            string txt = CleanSingleLineText(lbl.Text);
                            string lower = txt.ToLower();
                            string name = (lbl.Name ?? "").ToLower();
                            if (string.IsNullOrEmpty(txt) || txt.Length <= 1) continue;
                            if (txt.StartsWith("₱") || txt.StartsWith("Stock ") || lower == "sold out"
                            || lower.EndsWith("seats") || lower.EndsWith("seat")
                            || lower == "available" || lower == "occupied" || lower == "reserved" || lower == "cleaning"
                            || lower == "ready for guests" || lower == "on duty" || lower == "off duty")
                                continue;
                            int parenIdx = txt.IndexOf("  (");
                            if (parenIdx > 0) txt = txt.Substring(0, parenIdx).Trim();
                            if (name.Contains("name") || name.Contains("title") || name.Contains("table") || name.Contains("cat"))
                            {
                                bestCandidate = txt;
                                highestTop = -1;
                            }
                            else if (lbl.Top < highestTop)
                            {
                                highestTop = lbl.Top;
                                bestCandidate = txt;
                            }
                        }
                        if (c.HasChildren)
                        {
                            ScanLabels(c);
                        }
                    }
                }
                ScanLabels(container);
                return bestCandidate.Length > 28 ? bestCandidate.Substring(0, 25) + "..." : bestCandidate;
            }
            private Control FindDeleteControl(Control c)
            {
                Control cur = c;
                int depth = 0;
                while (cur != null && depth < 5)
                {
                    string txt = CleanSingleLineText(cur.Text).ToLower();
                    string name = (cur.Name ?? "").Trim().ToLower();
                    bool isBtnOrIcon = cur is ButtonBase || cur.GetType().Name.Contains("Button") || cur is PictureBox || cur is Label;
                    if (isBtnOrIcon && (
                    txt == "delete" || txt == "remove" || txt == "🗑" || txt == "✕" || txt == "x" ||
                    name.Contains("delete") || name.Contains("del") || name.Contains("remove") || name.Contains("trash")))
                    {
                        return cur;
                    }
                    cur = cur.Parent;
                    depth++;
                }
                return null;
            }
            private Control FindItemContainer(Control delCtrl)
            {
                Control cur = delCtrl.Parent;
                while (cur != null && !(cur is Form))
                {
                    if (cur is UserControl || (cur.Parent is FlowLayoutPanel))
                        return cur;
                    cur = cur.Parent;
                }
                return delCtrl.Parent;
            }
            private string BuildSuccessToastMessage(string modalName, string modalTitle, string btnText, string itemName)
            {
                string combined = (modalName + " " + modalTitle + " " + btnText).ToLower();
                bool isEdit = combined.Contains("edit") || btnText.StartsWith("Update", StringComparison.OrdinalIgnoreCase);
                if (combined.Contains("menu") || combined.Contains("dish") || combined.Contains("food"))
                    return isEdit
                    ? (itemName != "" ? $"{itemName} updated." : "Dish updated.")
                    : (itemName != "" ? $"{itemName} added to menu." : "Dish added to menu.");
                if (combined.Contains("category") || combined.Contains("rename"))
                    return isEdit
                    ? (itemName != "" ? $"Category {itemName} updated." : "Category updated.")
                    : (itemName != "" ? $"Category {itemName} added." : "Category added.");
                if (combined.Contains("table"))
                    return isEdit
                    ? (itemName != "" ? $"{itemName} updated." : "Table updated.")
                    : (itemName != "" ? $"{itemName} added to the floor plan." : "Table added to the floor plan.");
                if (combined.Contains("reservation"))
                    return itemName != "" ? $"Reservation for {itemName} saved." : "Reservation saved.";
                if (combined.Contains("supplier"))
                    return isEdit
                    ? (itemName != "" ? $"{itemName} updated." : "Supplier updated.")
                    : (itemName != "" ? $"{itemName} added." : "Supplier added.");
                if (combined.Contains("purchase") || combined.Contains("po"))
                    return "Purchase order created.";
                if (combined.Contains("wastage") || combined.Contains("waste"))
                    return "Wastage logged.";
                if (combined.Contains("restock"))
                    return "Stock restocked.";
                if (combined.Contains("inventory") || combined.Contains("ingredient") || combined.Contains("stock"))
                    return isEdit
                    ? (itemName != "" ? $"{itemName} updated." : "Inventory item updated.")
                    : (itemName != "" ? $"{itemName} added to inventory." : "Inventory item saved.");
                if (combined.Contains("staff") || combined.Contains("employee") || combined.Contains("user"))
                    return isEdit
                    ? (itemName != "" ? $"{itemName} updated." : "Staff member updated.")
                    : (itemName != "" ? $"{itemName} added." : "Staff member added.");
                return isEdit
                ? (itemName != "" ? $"{itemName} updated." : "Changes updated.")
                : (itemName != "" ? $"{itemName} saved." : "Saved successfully.");
            }
            private string ExtractModalPrimaryInput(Form modalForm)
            {
                if (modalForm == null) return "";
                string firstText = "";
                string modalHint = (modalForm.Name + " " + modalForm.Text).ToLower();
                bool isTableModal = modalHint.Contains("table");
                void ScanInputs(Control parent)
                {
                    foreach (Control c in parent.Controls)
                    {
                        if (!c.Visible || !string.IsNullOrEmpty(firstText)) continue;
                        if (c is Guna2TextBox gtb && !string.IsNullOrWhiteSpace(gtb.Text))
                        {
                            string t = CleanSingleLineText(gtb.Text);
                            if (isTableModal && int.TryParse(t, out int tblNum))
                                firstText = $"Table {tblNum}";
                            else if (!decimal.TryParse(t, out _))
                                firstText = t;
                        }
                        else if (c is TextBox tb && !string.IsNullOrWhiteSpace(tb.Text))
                        {
                            string t = CleanSingleLineText(tb.Text);
                            if (isTableModal && int.TryParse(t, out int tblNum))
                                firstText = $"Table {tblNum}";
                            else if (!decimal.TryParse(t, out _))
                                firstText = t;
                        }
                        else if (c is Guna2NumericUpDown gnud && isTableModal)
                        {
                            firstText = $"Table {(int)gnud.Value}";
                        }
                        else if (c is NumericUpDown nud && isTableModal)
                        {
                            firstText = $"Table {(int)nud.Value}";
                        }
                        if (c.HasChildren && string.IsNullOrEmpty(firstText))
                        {
                            ScanInputs(c);
                        }
                    }
                }
                ScanInputs(modalForm);
                return firstText.Length > 26 ? firstText.Substring(0, 23) + "..." : firstText;
            }
            private void RunThreeSecondSaveThenClick(Control btn)
            {
                Form hostForm = btn.FindForm();
                string modalName = hostForm?.Name ?? "";
                string modalTitle = hostForm?.Text ?? "";
                string enteredName = ExtractModalPrimaryInput(hostForm);
                string originalText = CleanSingleLineText(btn.Text);
                Guna2Button gBtn = btn as Guna2Button;
                Color originalFill = gBtn != null ? gBtn.FillColor : btn.BackColor;
                bool isUpdateLabel = (modalName + " " + modalTitle + " " + originalText).ToLower().Contains("edit")
                || originalText.StartsWith("Update", StringComparison.OrdinalIgnoreCase);
                btn.Text = isUpdateLabel ? "Updating..." : "Saving...";
                if (gBtn != null) gBtn.FillColor = Color.FromArgb(251, 189, 130);
                btn.Cursor = Cursors.WaitCursor;
                btn.Refresh();
                Stopwatch sw = Stopwatch.StartNew();
                while (sw.ElapsedMilliseconds < 3000 && !btn.IsDisposed)
                {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(15);
                }
                if (!btn.IsDisposed)
                {
                    btn.Text = originalText;
                    if (gBtn != null) gBtn.FillColor = originalFill;
                    btn.Cursor = Cursors.Hand;
                    btn.Refresh();
                    _bypassBtn = btn;
                    try
                    {
                        if (gBtn != null) gBtn.PerformClick();
                        else if (btn is Button stdBtn) stdBtn.PerformClick();
                    }
                    finally
                    {
                        _bypassBtn = null;
                    }
                    if (hostForm == null || hostForm.IsDisposed || !hostForm.Visible || hostForm.DialogResult == DialogResult.OK)
                    {
                        string toastMsg = BuildSuccessToastMessage(modalName, modalTitle, originalText, enteredName);
                        ShowToast(toastMsg);
                    }
                }
                _isProcessing = false;
            }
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
            ArrayList bottomBtns = new ArrayList();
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
                    if (c.HasChildren && !(c is Guna2Button) && !(c is UserControl))
                    {
                        CollectBottomButtons(c);
                    }
                }
            }
            CollectBottomButtons(modalForm);
            if (bottomBtns.Count >= 2)
            {
                Guna2Button cancelBtn = null;
                Guna2Button firstBtn = null;
                foreach (Guna2Button b in bottomBtns)
                {
                    if (firstBtn == null) firstBtn = b;
                    if (CleanSingleLineText(b.Text).Equals("Cancel", StringComparison.OrdinalIgnoreCase))
                    {
                        cancelBtn = b;
                    }
                }
                Guna2Button refBtn = cancelBtn ?? firstBtn;
                int targetScreenY = refBtn.PointToScreen(Point.Empty).Y;
                int targetHeight = refBtn.Height;
                foreach (Guna2Button b in bottomBtns)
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