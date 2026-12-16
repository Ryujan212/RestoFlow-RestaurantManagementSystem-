using System;
using System.Collections.Generic;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class frmManageCategories : Form
    {
        private class CategoryEntry
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public int SortOrder { get; set; }
            public int DishCount { get; set; }
        }

        public frmManageCategories()
        {
            InitializeComponent();
            btnAddMenu.Cursor = Cursors.Hand; // Done button
            btnAddMenu.Click += (s, e) => this.Close();

            this.Load += (s, e) => LoadCategoryItems();
        }

        private void EnsureAndNormalizeSortOrder(SqlConnection conn)
        {
            string colSql = @"
IF COL_LENGTH('dbo.menu_categories', 'sort_order') IS NULL
    ALTER TABLE dbo.menu_categories ADD sort_order INT NOT NULL DEFAULT 50;";
            using (SqlCommand cmdCol = new SqlCommand(colSql, conn))
            {
                cmdCol.ExecuteNonQuery();
            }

            var orderedIds = new List<int>();
            string selSql = "SELECT id FROM menu_categories ORDER BY ISNULL(sort_order, 50) ASC, id ASC";
            using (SqlCommand cmdSel = new SqlCommand(selSql, conn))
            using (SqlDataReader r = cmdSel.ExecuteReader())
            {
                while (r.Read())
                {
                    orderedIds.Add(Convert.ToInt32(r["id"]));
                }
            }

            for (int i = 0; i < orderedIds.Count; i++)
            {
                using (SqlCommand cmdUpd = new SqlCommand("UPDATE menu_categories SET sort_order = @ord WHERE id = @id", conn))
                {
                    cmdUpd.Parameters.AddWithValue("@ord", i + 1);
                    cmdUpd.Parameters.AddWithValue("@id", orderedIds[i]);
                    cmdUpd.ExecuteNonQuery();
                }
            }
        }

        private void LoadCategoryItems()
        {
            flpCategories.SuspendLayout();
            while (flpCategories.Controls.Count > 0)
            {
                Control oldRow = flpCategories.Controls[0];
                flpCategories.Controls.RemoveAt(0);
                oldRow.Dispose();
            }

            flpCategories.AutoScroll = true;
            flpCategories.FlowDirection = FlowDirection.TopDown;
            flpCategories.WrapContents = false;

            try
            {
                var list = new List<CategoryEntry>();

                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    EnsureAndNormalizeSortOrder(conn);

                    string sql = @"
                        SELECT c.id, c.name, ISNULL(c.sort_order, 50) AS sort_order, COUNT(m.id) AS dish_count
                        FROM menu_categories c
                        LEFT JOIN menu_items m ON m.category_id = c.id
                        GROUP BY c.id, c.name, c.sort_order
                        ORDER BY ISNULL(c.sort_order, 50) ASC, c.id ASC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            list.Add(new CategoryEntry
                            {
                                Id = Convert.ToInt32(r["id"]),
                                Name = r["name"].ToString(),
                                SortOrder = Convert.ToInt32(r["sort_order"]),
                                DishCount = Convert.ToInt32(r["dish_count"])
                            });
                        }
                    }
                }

                for (int i = 0; i < list.Count; i++)
                {
                    var item = list[i];
                    int currentIndex = i;

                    ucCategoryItem row = new ucCategoryItem();
                    row.Margin = new Padding(0, 0, 0, 8);
                    row.BindCategory(item.Id, item.Name, item.DishCount);

                    AttachReorderButtons(
                        row,
                        canMoveUp: currentIndex > 0,
                        canMoveDown: currentIndex < list.Count - 1,
                        onMoveUp: () => SwapCategoryOrder(list[currentIndex], list[currentIndex - 1]),
                        onMoveDown: () => SwapCategoryOrder(list[currentIndex], list[currentIndex + 1])
                    );

                    row.OnEditClicked += (s, e) =>
                    {
                        using (frmRenameCategory renameModal = new frmRenameCategory(item.Id, item.Name))
                        {
                            if (renameModal.ShowDialog(this) == DialogResult.OK)
                            {
                                LoadCategoryItems();
                            }
                        }
                    };

                    row.OnDeleteClicked += (s, e) => DeleteCategory(item.Id, item.Name);

                    flpCategories.Controls.Add(row);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading categories: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                flpCategories.ResumeLayout(true);
            }
        }

        private void AttachReorderButtons(ucCategoryItem row, bool canMoveUp, bool canMoveDown, Action onMoveUp, Action onMoveDown)
        {
            Control container = row;
            foreach (Control c in row.Controls)
            {
                if (c is Guna2Panel gp && gp.Width > row.Width - 20)
                {
                    container = gp;
                    break;
                }
            }

            // Find the leftmost action button (Edit) inside the row so we can place ▲ and ▼ right beside it
            int leftmostActionX = container.ClientSize.Width - 150;
            int refTop = (container.ClientSize.Height - 30) / 2;
            int refHeight = 30;

            foreach (Control c in container.Controls)
            {
                if ((c is Guna2Button || c is Button) && c.Visible)
                {
                    if (c.Left < leftmostActionX)
                    {
                        leftmostActionX = c.Left;
                        refTop = c.Top;
                        refHeight = c.Height;
                    }
                }
            }

            int btnSize = Math.Min(32, Math.Max(28, refHeight));
            int gap = 6;
            int downLeft = leftmostActionX - btnSize - 10;
            int upLeft = downLeft - btnSize - gap;

            // Shrink category label width slightly if needed so text never overlaps the ▲ ▼ buttons
            foreach (Control c in container.Controls)
            {
                if (c is Label lbl && lbl.Left < upLeft)
                {
                    int maxLabelW = Math.Max(90, upLeft - lbl.Left - 8);
                    if (lbl.Width > maxLabelW || lbl.AutoSize)
                    {
                        lbl.AutoSize = false;
                        lbl.Width = maxLabelW;
                        lbl.AutoEllipsis = true;
                    }
                }
            }

            Guna2Button btnUp = CreateOrderButton("▲", upLeft, refTop, btnSize, canMoveUp);
            btnUp.Click += (s, e) => onMoveUp?.Invoke();

            Guna2Button btnDown = CreateOrderButton("▼", downLeft, refTop, btnSize, canMoveDown);
            btnDown.Click += (s, e) => onMoveDown?.Invoke();

            container.Controls.Add(btnUp);
            container.Controls.Add(btnDown);
            btnUp.BringToFront();
            btnDown.BringToFront();
        }

        private Guna2Button CreateOrderButton(string arrow, int left, int top, int size, bool enabled)
        {
            Guna2Button btn = new Guna2Button
            {
                Text = arrow,
                Location = new Point(left, top),
                Size = new Size(size, size),
                BorderRadius = 8,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                FillColor = enabled ? Color.FromArgb(255, 247, 237) : Color.FromArgb(245, 245, 245),
                ForeColor = enabled ? Color.FromArgb(234, 88, 12) : Color.Silver,
                BorderThickness = 1,
                BorderColor = enabled ? Color.FromArgb(253, 186, 116) : Color.Gainsboro,
                Enabled = enabled,
                Cursor = enabled ? Cursors.Hand : Cursors.Default
            };
            btn.DisabledState.FillColor = Color.FromArgb(245, 245, 245);
            btn.DisabledState.ForeColor = Color.Silver;
            btn.DisabledState.BorderColor = Color.Gainsboro;
            return btn;
        }

        private void SwapCategoryOrder(CategoryEntry first, CategoryEntry second)
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            using (SqlCommand cmd1 = new SqlCommand("UPDATE menu_categories SET sort_order = @ord WHERE id = @id", conn, trans))
                            {
                                cmd1.Parameters.AddWithValue("@ord", second.SortOrder);
                                cmd1.Parameters.AddWithValue("@id", first.Id);
                                cmd1.ExecuteNonQuery();
                            }

                            using (SqlCommand cmd2 = new SqlCommand("UPDATE menu_categories SET sort_order = @ord WHERE id = @id", conn, trans))
                            {
                                cmd2.Parameters.AddWithValue("@ord", first.SortOrder);
                                cmd2.Parameters.AddWithValue("@id", second.Id);
                                cmd2.ExecuteNonQuery();
                            }

                            trans.Commit();
                        }
                        catch
                        {
                            trans.Rollback();
                            throw;
                        }
                    }
                }
                LoadCategoryItems();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error reordering category: " + ex.Message, "Reorder Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteCategory(int catId, string catName)
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    using (SqlCommand chk = new SqlCommand("SELECT COUNT(*) FROM menu_items WHERE category_id = @id", conn))
                    {
                        chk.Parameters.AddWithValue("@id", catId);
                        int itemCount = Convert.ToInt32(chk.ExecuteScalar());
                        if (itemCount > 0)
                        {
                            MessageBox.Show(
                                $"Cannot delete '{catName}' because {itemCount} menu {(itemCount == 1 ? "dish is" : "dishes are")} currently assigned to it.\nPlease reassign or delete those dishes first.",
                                "Category In Use",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    if (MessageBox.Show($"Are you sure you want to delete the category '{catName}'?", "Delete Category", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    {
                        using (SqlCommand del = new SqlCommand("DELETE FROM menu_categories WHERE id = @id", conn))
                        {
                            del.Parameters.AddWithValue("@id", catId);
                            del.ExecuteNonQuery();
                        }
                        LoadCategoryItems();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting category: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
