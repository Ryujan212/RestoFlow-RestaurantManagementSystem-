using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Speech.Synthesis;
using System.Text;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public static class ModalBackdropHelper
    {
        private static Timer _watchTimer;
        private static SaveDelayMessageFilter _clickFilter;
        private static FullscreenCoverTaskbarHook _fullscreenHook;
        private static Form _activeToastForm;
        private static SpeechSynthesizer _sharedVoice;
        private static int _lastOpenFormCount = -1;

        private static readonly Color ModalMintGreen = Color.FromArgb(192, 255, 192);
        private static readonly Color SolidBlackText = Color.Black;
        private static readonly Color PlaceholderGray = Color.FromArgb(130, 130, 130);
        private static readonly Font _toastFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);

        public static string HashPassword(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return "";
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(plainText));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in bytes)
                {
                    sb.Append(b.ToString("X2"));
                }
                return sb.ToString();
            }
        }

        public static void MaskPasswordBox(Control tb)
        {
            if (tb is Guna2TextBox gtb)
            {
                gtb.PasswordChar = '●';
                gtb.UseSystemPasswordChar = true;
            }
            else if (tb is TextBox stdTb)
            {
                stdTb.PasswordChar = '●';
                stdTb.UseSystemPasswordChar = true;
            }
        }

        public static void SpeakFemaleAi(string message, bool interruptPrevious = true)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(message)) return;

                if (_sharedVoice == null)
                {
                    _sharedVoice = new SpeechSynthesizer();
                    _sharedVoice.SetOutputToDefaultAudioDevice();
                    _sharedVoice.SelectVoiceByHints(VoiceGender.Female);
                    _sharedVoice.Rate = 1;
                    _sharedVoice.Volume = 100;
                }

                if (interruptPrevious)
                {
                    _sharedVoice.SpeakAsyncCancelAll();
                }
                _sharedVoice.SpeakAsync(message);
            }
            catch { }
        }

        public static void StopFemaleAi()
        {
            try
            {
                _sharedVoice?.SpeakAsyncCancelAll();
            }
            catch { }
        }

        private static void EnableDoubleBufferedRecursive(Control ctrl)
        {
            if (ctrl == null) return;
            try
            {
                typeof(Control).GetProperty("DoubleBuffered", BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.SetValue(ctrl, true, null);
            }
            catch { }

            foreach (Control child in ctrl.Controls)
            {
                if (child is Panel || child is Guna2Panel || child is FlowLayoutPanel)
                {
                    EnableDoubleBufferedRecursive(child);
                }
            }
        }

        public static void EnableGlobalModalBackdrop()
        {
            if (_clickFilter == null)
            {
                _clickFilter = new SaveDelayMessageFilter();
                Application.AddMessageFilter(_clickFilter);
            }

            if (_watchTimer != null) return;

            // Fast 35ms detection with O(1) count check (0% CPU idle overhead, instant zero-flicker modal styling)
            _watchTimer = new Timer { Interval = 35 };
            _watchTimer.Tick += (s, e) =>
            {
                int count = Application.OpenForms.Count;
                if (count == 0) return;

                if (count == _lastOpenFormCount && count <= 1)
                    return;

                _lastOpenFormCount = count;

                Form mainForm = null;
                for (int i = 0; i < count; i++)
                {
                    Form f = Application.OpenForms[i];
                    if (f == null || f.IsDisposed || !f.Visible) continue;
                    if (f is Form1)
                    {
                        mainForm = f;
                        if (_fullscreenHook == null || _fullscreenHook.Handle != mainForm.Handle)
                        {
                            AttachFullscreenTaskbarCover(mainForm);
                        }
                        break;
                    }
                }

                for (int i = 0; i < Application.OpenForms.Count; i++)
                {
                    Form f = Application.OpenForms[i];
                    if (f == null || f.IsDisposed || !f.Visible) continue;
                    if (f is Form1 || Equals(f.Tag, "GlobalToastWindow") || Equals(f.Tag, "BackdropAttached") || Equals(f.Tag, "FormControlsNormalized"))
                        continue;

                    f.SuspendLayout();
                    EnableDoubleBufferedRecursive(f);

                    if (f.Modal)
                    {
                        f.Tag = "BackdropAttached";
                        FixAllAmpersands(f);
                        FixAllNumericBoxes(f);
                        FixAllContactBoxes(f);
                        FixAllComboBoxes(f);
                        ApplyMintGreenTheme(f, mainForm);
                    }
                    else
                    {
                        f.Tag = "FormControlsNormalized";
                        FixAllAmpersands(f);
                        FixAllNumericBoxes(f);
                        FixAllContactBoxes(f);
                        FixAllComboBoxes(f);
                    }
                    f.ResumeLayout(true);
                }
            };
            _watchTimer.Start();
        }

        private static void AttachFullscreenTaskbarCover(Form mainForm)
        {
            try
            {
                if (mainForm == null || mainForm.IsDisposed || !mainForm.IsHandleCreated) return;
                if (_fullscreenHook != null && _fullscreenHook.Handle == mainForm.Handle) return;
                _fullscreenHook?.ReleaseHandle();
                _fullscreenHook = new FullscreenCoverTaskbarHook(mainForm);
            }
            catch { }
        }

        private class FullscreenCoverTaskbarHook : NativeWindow
        {
            [StructLayout(LayoutKind.Sequential)]
            private struct POINT
            {
                public int x;
                public int y;
            }
            [StructLayout(LayoutKind.Sequential)]
            private struct MINMAXINFO
            {
                public POINT ptReserved;
                public POINT ptMaxSize;
                public POINT ptMaxPosition;
                public POINT ptMinTrackSize;
                public POINT ptMaxTrackSize;
            }
            public FullscreenCoverTaskbarHook(Form form)
            {
                AssignHandle(form.Handle);
                form.HandleDestroyed += (s, e) => ReleaseHandle();
            }
            protected override void WndProc(ref Message m)
            {
                const int WM_GETMINMAXINFO = 0x0024;
                if (m.Msg == WM_GETMINMAXINFO)
                {
                    base.WndProc(ref m);
                    try
                    {
                        Screen scr = Screen.FromHandle(this.Handle);
                        MINMAXINFO mmi = (MINMAXINFO)Marshal.PtrToStructure(m.LParam, typeof(MINMAXINFO));
                        int extraW = scr.Bounds.Width - scr.WorkingArea.Width;
                        int extraH = scr.Bounds.Height - scr.WorkingArea.Height;
                        mmi.ptMaxPosition.x += (scr.Bounds.Left - scr.WorkingArea.Left);
                        mmi.ptMaxPosition.y += (scr.Bounds.Top - scr.WorkingArea.Top);
                        mmi.ptMaxSize.x += extraW;
                        mmi.ptMaxSize.y += extraH;
                        Marshal.StructureToPtr(mmi, m.LParam, true);
                    }
                    catch { }
                    return;
                }
                base.WndProc(ref m);
            }
        }

        private static void FixAllComboBoxes(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if ((c is Guna2ComboBox || c is ComboBox) && !Equals(c.Tag, "ComboScrollFixed"))
                {
                    c.Tag = "ComboScrollFixed";
                    c.Cursor = Cursors.Hand;
                    if (c is Guna2ComboBox gcmb)
                    {
                        gcmb.MaxDropDownItems = 5;
                        gcmb.DropDown += (s, e) =>
                        {
                            int visibleRows = Math.Min(5, Math.Max(1, gcmb.Items.Count));
                            int itemH = gcmb.ItemHeight > 0 ? gcmb.ItemHeight : 28;
                            gcmb.MaxDropDownItems = 5;
                            gcmb.IntegralHeight = false;
                            gcmb.DropDownHeight = (itemH * visibleRows) + 4;
                            gcmb.DropDownWidth = Math.Max(gcmb.Width, 295);
                        };
                    }
                    else if (c is ComboBox cmb)
                    {
                        cmb.MaxDropDownItems = 5;
                        cmb.DropDown += (s, e) =>
                        {
                        int visibleRows = Math.Min(5, Math.Max(1, cmb.Items.Count));
                            int itemH = cmb.ItemHeight > 0 ? cmb.ItemHeight : 22;
                            cmb.MaxDropDownItems = 5;
                            cmb.IntegralHeight = false;
                            cmb.DropDownHeight = (itemH * visibleRows) + 4;
                            cmb.DropDownWidth = Math.Max(cmb.Width, 295);
                        };
                    }
                }
                if (c.HasChildren)
                {
                    FixAllComboBoxes(c);
                }
            }
        }
        private static void FixAllContactBoxes(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if ((c is Guna2TextBox || c is TextBox) && !Equals(c.Tag, "Contact11Fixed"))
                {
                    string name = (c.Name ?? "").ToLower();
                    string ph = (c is Guna2TextBox g ? (g.PlaceholderText ?? "") : "").ToLower();
                    if (name.Contains("contact") || name.Contains("phone") || name.Contains("mobile") ||
                    ph.Contains("09") || ph.Contains("contact") || ph.Contains("phone") || ph.Contains("mobile"))
                    {
                        c.Tag = "Contact11Fixed";
                        AttachStrict11DigitPhone(c);
                    }
                }
                if (c.HasChildren)
                {
                    FixAllContactBoxes(c);
                }
            }
        }
        private static void AttachStrict11DigitPhone(Control ctrl)
        {
            if (ctrl is Guna2TextBox gtb)
            {
                gtb.MaxLength = 11;
                gtb.KeyPress += (s, e) =>
                {
                    if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                        e.Handled = true;
                };
                gtb.TextChanged += (s, e) =>
                {
                    string digitsOnly = ExtractDigitsMax11(gtb.Text);
                    if (gtb.Text != digitsOnly)
                    {
                        gtb.Text = digitsOnly;
                        gtb.SelectionStart = digitsOnly.Length;
                    }
                };
            }
            else if (ctrl is TextBox tb)
            {
                tb.MaxLength = 11;
                tb.KeyPress += (s, e) =>
                {
                    if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                        e.Handled = true;
                };
                tb.TextChanged += (s, e) =>
                {
                    string digitsOnly = ExtractDigitsMax11(tb.Text);
                    if (tb.Text != digitsOnly)
                    {
                        tb.Text = digitsOnly;
                        tb.SelectionStart = digitsOnly.Length;
                    }
                };
            }
        }
        private static string ExtractDigitsMax11(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            StringBuilder sb = new StringBuilder();
            foreach (char ch in raw)
            {
                if (char.IsDigit(ch))
                {
                    sb.Append(ch);
                    if (sb.Length == 11) break;
                }
            }
            return sb.ToString();
        }
        private static void FixAllNumericBoxes(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if ((c is NumericUpDown || c is Guna2NumericUpDown) && !Equals(c.Tag, "NumericZeroFixed"))
                {
                    c.Tag = "NumericZeroFixed";
                    AttachSmartNumericInput(c);
                }
                if (c.HasChildren)
                {
                    FixAllNumericBoxes(c);
                }
            }
        }
        private static void AttachSmartNumericInput(Control numCtrl)
        {
            void HookInnerTextBox(Control container)
            {
                foreach (Control child in container.Controls)
                {
                    if (child is TextBox innerTb)
                    {
                        innerTb.Enter += (s, e) =>
                        {
                            string cur = innerTb.Text.Trim();
                            if (cur == "0" || cur == "0.00" || cur == "0.0")
                            {
                                innerTb.SelectAll();
                            }
                        };
                        innerTb.MouseUp += (s, e) =>
                        {
                            string cur = innerTb.Text.Trim();
                            if ((cur == "0" || cur == "0.00" || cur == "0.0") && innerTb.SelectionLength == 0)
                            {
                                innerTb.SelectAll();
                            }
                        };
                        innerTb.KeyPress += (s, e) =>
                        {
                            if (char.IsDigit(e.KeyChar) && e.KeyChar != '0')
                            {
                                string cur = innerTb.Text.Trim();
                                if (cur == "0" || cur == "0.00" || cur == "0.0" || innerTb.SelectionLength == innerTb.Text.Length)
                                {
                                    e.Handled = true;
                                    int digit = e.KeyChar - '0';
                                    if (numCtrl is Guna2NumericUpDown gnud)
                                        gnud.Value = Math.Min(gnud.Maximum, Math.Max(gnud.Minimum, digit));
                                    else if (numCtrl is NumericUpDown nud)
                                        nud.Value = Math.Min(nud.Maximum, Math.Max(nud.Minimum, digit));
                                    innerTb.SelectionStart = innerTb.Text.Length;
                                    innerTb.SelectionLength = 0;
                                }
                            }
                        };
                    }
                    if (child.HasChildren) HookInnerTextBox(child);
                }
            }
            HookInnerTextBox(numCtrl);
        }
        private static void FixAllAmpersands(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is Label lbl)
                {
                    if (lbl.UseMnemonic) lbl.UseMnemonic = false;
                }
                else if (c is ButtonBase btn)
                {
                    if (btn.UseMnemonic) btn.UseMnemonic = false;
                }
                else if (!string.IsNullOrEmpty(c.Text) && c.Text.Contains("&"))
                {
                    if (c.GetType().Name.StartsWith("Guna2") && !c.Text.Contains("&&"))
                    {
                        c.Text = c.Text.Replace("&", "&&");
                    }
                }
                if (c.HasChildren)
                {
                    FixAllAmpersands(c);
                }
            }
        }
        public static void ShowToast(string message, bool isWarning = false)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(message)) return;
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
                string fullDisplayText = (isWarning ? "⚠  " : "✔  ") + message;
                int maxAllowedW = Math.Min(480, Math.Max(260, mainForm.ClientSize.Width - 60));
                int maxTextW = maxAllowedW - 36;
                Size measured = TextRenderer.MeasureText(fullDisplayText, _toastFont, new Size(maxTextW, 200), TextFormatFlags.WordBreak);
                int toastW = Math.Max(240, Math.Min(maxAllowedW, measured.Width + 38));
                int toastH = Math.Max(46, measured.Height + 22);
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
                    BorderRadius = 12,
                    BorderThickness = 1,
                    BorderColor = border,
                    FillColor = bg
                };
                Label lbl = new Label
                {
                    Text = fullDisplayText,
                    Font = _toastFont,
                    ForeColor = textCol,
                    BackColor = bg,
                    AutoSize = false,
                    Dock = DockStyle.Fill,
                    UseMnemonic = false,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(16, 4, 16, 4)
                };
                card.Controls.Add(lbl);
                toastWin.Controls.Add(card);
                Point bottomRight = mainForm.PointToScreen(new Point(mainForm.ClientSize.Width, mainForm.ClientSize.Height));
                toastWin.Location = new Point(
                bottomRight.X - toastW - 24,
                bottomRight.Y - toastH - 22
                );
                ApplyRoundedCorners(toastWin, 12);
                _activeToastForm = toastWin;
                toastWin.Show(mainForm);
                Timer dismissTimer = new Timer { Interval = 2600 };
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
            protected override CreateParams CreateParams
            {
                get
                {
                    CreateParams cp = base.CreateParams;
                    cp.ExStyle |= 0x00000020;
                    return cp;
                }
            }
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
                if (Application.OpenForms.Count <= 1)
                    return false;
                Control ctrl = Control.FromHandle(m.HWnd);
                if (ctrl == null || !ctrl.Enabled)
                    return false;
                Form hostForm = ctrl.FindForm();
                if (hostForm == null || hostForm is Form1 || Equals(hostForm.Tag, "GlobalToastWindow"))
                    return false;
                if (m.Msg == WM_LBUTTONUP)
                {
                    Control deleteTarget = FindDeleteControl(ctrl);
                    if (deleteTarget != null)
                    {
                        Control cardOrRow = FindItemContainer(deleteTarget);
                        Control listContainer = cardOrRow?.Parent;
                        int initialCount = listContainer != null ? listContainer.Controls.Count : -1;
                        string extractedName = ExtractCardTitle(cardOrRow);
                        Timer postDeleteCheck = new Timer { Interval = 120 };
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
                Control btn = FindClickableActionControl(ctrl);
                if (btn == null || !btn.Enabled)
                    return false;
                if (ReferenceEquals(btn, _bypassBtn))
                    return false;
                if (!IsSaveOrUpdateAction(btn, hostForm))
                    return false;
                if (_isProcessing)
                    return true;
                if (m.Msg == WM_LBUTTONDOWN)
                    return true;
                if (m.Msg == WM_LBUTTONUP)
                {
                    _isProcessing = true;
                    RunFastSaveThenClick(btn, hostForm);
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
            private bool IsSaveOrUpdateAction(Control btn, Form hostForm)
            {
                if (hostForm == null || hostForm is Form1)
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
                            if (txt.StartsWith("₱") || txt.StartsWith("Stock ") || lower == "sold out")
                                continue;
                            int parenIdx = txt.IndexOf("  (");
                            if (parenIdx > 0) txt = txt.Substring(0, parenIdx).Trim();
                            if (name.Contains("name") || name.Contains("title") || name.Contains("cat"))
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
                return isEdit
                ? (itemName != "" ? $"{itemName} updated." : "Changes updated.")
                : (itemName != "" ? $"{itemName} saved." : "Saved successfully.");
            }
            private string ExtractModalPrimaryInput(Form modalForm)
            {
                if (modalForm == null) return "";
                string firstText = "";
                void ScanInputs(Control parent)
                {
                    foreach (Control c in parent.Controls)
                    {
                        if (!c.Visible || !string.IsNullOrEmpty(firstText)) continue;
                        if (c is Guna2TextBox gtb && !string.IsNullOrWhiteSpace(gtb.Text))
                        {
                            string t = CleanSingleLineText(gtb.Text);
                            if (!decimal.TryParse(t, out _)) firstText = t;
                        }
                        else if (c is TextBox tb && !string.IsNullOrWhiteSpace(tb.Text))
                        {
                            string t = CleanSingleLineText(tb.Text);
                            if (!decimal.TryParse(t, out _)) firstText = t;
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
            private void RunFastSaveThenClick(Control btn, Form hostForm)
            {
                string modalName = hostForm?.Name ?? "";
                string modalTitle = hostForm?.Text ?? "";
                string enteredName = ExtractModalPrimaryInput(hostForm);
                string originalText = CleanSingleLineText(btn.Text);
                Guna2Button gBtn = btn as Guna2Button;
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
                if (!(hostForm is LoginPage) && !(hostForm is RegisterPage) &&
                (hostForm == null || hostForm.IsDisposed || !hostForm.Visible || hostForm.DialogResult == DialogResult.OK))
                {
                    string toastMsg = BuildSuccessToastMessage(modalName, modalTitle, originalText, enteredName);
                    ShowToast(toastMsg);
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
                if (ownerForm != null && !ownerForm.IsDisposed)
                {
                    modalForm.Location = new Point(
                    ownerForm.Left + (ownerForm.Width - modalForm.Width) / 2,
                    ownerForm.Top + (ownerForm.Height - modalForm.Height) / 2
                    );
                }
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
    }
}