using System;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public class GlobalHandCursor : IMessageFilter
    {
        private const int WM_MOUSEMOVE = 0x0200;

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg == WM_MOUSEMOVE)
            {
                Control ctrl = Control.FromHandle(m.HWnd);
                if (ctrl != null)
                {
                    // Check if hovering directly on Guna2ComboBox or its inner child control
                    Guna2ComboBox parentCmb = ctrl as Guna2ComboBox ?? ctrl.Parent as Guna2ComboBox;
                    if (parentCmb != null)
                    {
                        ctrl.Cursor = Cursors.Hand;
                        parentCmb.Cursor = Cursors.Hand;
                        AttachInteractiveHover(parentCmb);
                        return false;
                    }

                    if (IsClickableControl(ctrl))
                    {
                        ctrl.Cursor = Cursors.Hand;
                        AttachInteractiveHover(ctrl);
                    }
                    else if (ctrl is DataGridView dgv)
                    {
                        Point pt = dgv.PointToClient(Cursor.Position);
                        var hit = dgv.HitTest(pt.X, pt.Y);
                        if (hit.RowIndex >= 0 && hit.ColumnIndex >= 0)
                        {
                            string header = dgv.Columns[hit.ColumnIndex].HeaderText.Trim().ToUpper();
                            bool isActionCol = header == "ACTION" || header == "ACTIONS" || header == "RECEIPT"
                                            || header == "DELETE" || header == "EDIT" || header == "RESTOCK"
                                            || header == "RECEIVE" || header == "VIEW";
                            dgv.Cursor = isActionCol ? Cursors.Hand : Cursors.Default;
                        }
                        else
                        {
                            dgv.Cursor = Cursors.Default;
                        }
                    }
                }
            }
            return false;
        }

        private void AttachInteractiveHover(Control ctrl)
        {
            if (ctrl == null || Equals(ctrl.Tag, "BtnHoverAttached")) return;

            if (ctrl is Guna2Button gbtn)
            {
                ctrl.Tag = "BtnHoverAttached";
                gbtn.Cursor = Cursors.Hand;
                gbtn.Animated = true;

                if (gbtn.HoverState.FillColor == Color.Empty || gbtn.HoverState.FillColor == gbtn.FillColor)
                {
                    if (gbtn.FillColor == Color.White || gbtn.FillColor == Color.Transparent)
                    {
                        gbtn.HoverState.FillColor = Color.FromArgb(255, 247, 237);
                        gbtn.HoverState.BorderColor = Color.FromArgb(249, 115, 22);
                    }
                    else
                    {
                        gbtn.HoverState.FillColor = ControlPaint.Dark(gbtn.FillColor, 0.06f);
                    }
                }
            }
            else if (ctrl is Guna2ComboBox gcmb)
            {
                ctrl.Tag = "BtnHoverAttached";
                gcmb.Cursor = Cursors.Hand;
                gcmb.Animated = true;
                gcmb.HoverState.BorderColor = Color.FromArgb(249, 115, 22);
                gcmb.HoverState.FillColor = Color.FromArgb(255, 251, 247);

                foreach (Control child in gcmb.Controls)
                {
                    child.Cursor = Cursors.Hand;
                }
            }
            else if (ctrl is Button btn && btn.FlatStyle == FlatStyle.Flat)
            {
                ctrl.Tag = "BtnHoverAttached";
                btn.Cursor = Cursors.Hand;
            }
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

            Control parent = c;
            while (parent != null)
            {
                if (parent is TableCard || parent is ucAdminFoodCard || parent is ucDashMiniTable)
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
