using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmManageCategories : Form
    {
        public frmManageCategories()
        {
            InitializeComponent();
            btnAddMenu.Cursor = Cursors.Hand; // ✓ Done button
            btnAddMenu.Click += (s, e) => this.Close();

            this.Load += (s, e) => LoadCategoryItems();
        }

        private void LoadCategoryItems()
        {
            flpCategories.SuspendLayout();
            flpCategories.Controls.Clear();
            flpCategories.AutoScroll = true;
            flpCategories.FlowDirection = FlowDirection.TopDown;
            flpCategories.WrapContents = false;

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string sql = @"
                        SELECT c.id, c.name, COUNT(m.id) AS dish_count
                        FROM menu_categories c
                        LEFT JOIN menu_items m ON m.category_id = c.id
                        GROUP BY c.id, c.name, c.sort_order
                        ORDER BY c.sort_order ASC, c.name ASC";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            int catId = Convert.ToInt32(r["id"]);
                            string catName = r["name"].ToString();
                            int dishCount = Convert.ToInt32(r["dish_count"]);

                            ucCategoryItem row = new ucCategoryItem();
                            row.Margin = new Padding(0, 0, 0, 8);
                            row.BindCategory(catId, catName, dishCount);

                            row.OnEditClicked += (s, e) =>
                            {
                                using (frmRenameCategory renameModal = new frmRenameCategory(catId, catName))
                                {
                                    if (renameModal.ShowDialog(this) == DialogResult.OK)
                                    {
                                        LoadCategoryItems();
                                    }
                                }
                            };

                            row.OnDeleteClicked += (s, e) => DeleteCategory(catId, catName);

                            flpCategories.Controls.Add(row);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading categories: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                flpCategories.ResumeLayout();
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
