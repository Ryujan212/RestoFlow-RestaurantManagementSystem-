using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public class GlobalHandCursor : IMessageFilter
    {
        private const int WM_MOUSEMOVE = 0x0200;
        private IntPtr _lastHwnd = IntPtr.Zero;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg == WM_MOUSEMOVE && m.HWnd != _lastHwnd)
            {
                _lastHwnd = m.HWnd;
                Control ctrl = Control.FromHandle(m.HWnd);
                if (ctrl != null)
                {
                    if (!ctrl.Enabled || (ctrl is TextBoxBase tb && tb.ReadOnly) || (ctrl is Guna2TextBox gtb && gtb.ReadOnly))
                    {
                        ctrl.Cursor = Cursors.No;
                        return false;
                    }

                    if (ctrl.Parent is Guna2TextBox parentGtb && (parentGtb.ReadOnly || !parentGtb.Enabled))
                    {
                        ctrl.Cursor = Cursors.No;
                        parentGtb.Cursor = Cursors.No;
                        return false;
                    }

                    Guna2ComboBox parentCmb = ctrl as Guna2ComboBox ?? ctrl.Parent as Guna2ComboBox;
                    if (parentCmb != null)
                    {
                        ctrl.Cursor = parentCmb.Enabled ? Cursors.Hand : Cursors.No;
                        parentCmb.Cursor = ctrl.Cursor;
                        return false;
                    }

                    if (IsClickableControl(ctrl))
                    {
                        ctrl.Cursor = Cursors.Hand;
                    }
                }
            }
            return false;
        }

        private bool IsClickableControl(Control c)
        {
            if (c is Button
                || c is Guna2Button
                || c is Guna2CircleButton
                || c is Guna2TileButton
                || c is Guna2ImageButton
                || c is Guna2ComboBox
                || c is ComboBox
                || c is CheckBox
                || c is Guna2CheckBox
                || c is RadioButton
                || c is LinkLabel)
            {
                return true;
            }

            // Re-attach smooth card hover on POS cards, Table cards, Menu cards, and Mini tables (0% lag)
            Control parent = c;
            while (parent != null)
            {
                if (parent is TableCard || parent is ucAdminFoodCard || parent is ucMenuFoodCard || parent is ucDashMiniTable)
                {
                    CardHoverHelper.Attach(parent);
                    return true;
                }
                parent = parent.Parent;
            }

            return false;
        }
    }
}
