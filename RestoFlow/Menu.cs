using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.Windows.Forms;
using Guna.UI2.WinForms;

namespace RestoFlow
{
    public partial class Menu : UserControl
    {
        private int _selectedCategoryId = 0;
        private bool _isAdmin = true;

        public Menu(bool isAdmin = true)
        {
            InitializeComponent();
            _isAdmin = isAdmin;

            btnManageCategory.Visible = _isAdmin;
            btnAddCategory.Visible = _isAdmin;
            btnAddMenu.Visible = _isAdmin;

            btnManageCategory.Cursor = Cursors.Hand;
            btnAddCategory.Cursor = Cursors.Hand;
            btnAddMenu.Cursor = Cursors.Hand;

            this.Load += Menu_Load;
            flpMenuItemSection.Resize += (s, e) => ResizeMenuCards();
            txtSearchMenu.TextChanged += (s, e) => LoadMenuItems();

            btnManageCategory.Click += (s, e) =>
            {
                using (frmManageCategories manageModal = new frmManageCategories())
                {
                    manageModal.ShowDialog();
                    LoadCategories();
                    LoadMenuItems();
                }
            };

            btnAddCategory.Click += (s, e) =>
            {
                using (frmAddCategory catModal = new frmAddCategory())
                {
                    if (catModal.ShowDialog() == DialogResult.OK)
                    {
                        LoadCategories();
                    }
                }
            };

            btnAddMenu.Click += (s, e) =>
            {
                using (frmAddMenu menuModal = new frmAddMenu())
                {
                    if (menuModal.ShowDialog() == DialogResult.OK)
                    {
                        LoadMenuItems();
                    }
                }
            };
        }

        private void Menu_Load(object sender, EventArgs e)
        {
            LoadCategories();
            LoadMenuItems();
        }

        private int GetFourColumnCardWidth()
        {
            int availW = flpMenuItemSection.ClientSize.Width;
            if (availW <= 200) return 240;

            int cardW = (availW - 22 - 64) / 4;
            return Math.Max(200, cardW);
        }

        private void ResizeMenuCards()
        {
            int targetW = GetFourColumnCardWidth();
            foreach (Control c in flpMenuItemSection.Controls)
            {
                if (c is ucMenuFoodCard card && card.Width != targetW)
                {
                    card.Width = targetW;
                }
            }
        }

        public void LoadCategories()
        {
            flpMenuCatSection.Controls.Clear();
            flpMenuCatSection.Controls.Add(CreateCategoryTab(0, "All"));

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string query = "SELECT id, name FROM menu_categories ORDER BY sort_order ASC, name ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            flpMenuCatSection.Controls.Add(CreateCategoryTab(
                                Convert.ToInt32(r["id"]),
                                r["name"].ToString()
                            ));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading categories: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Guna2Button CreateCategoryTab(int catId, string name)
        {
            Guna2Button btn = new Guna2Button
            {
                Text = (name ?? "").Replace("&", "&&"),
                AutoSize = true,
                Height = 34,
                BorderRadius = 17,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ButtonMode = Guna.UI2.WinForms.Enums.ButtonMode.RadioButton,
                Checked = (_selectedCategoryId == catId),
                FillColor = Color.White,
                ForeColor = Color.DimGray,
                BorderThickness = 1,
                BorderColor = Color.Gainsboro,
                Margin = new Padding(0, 4, 8, 4),
                Cursor = Cursors.Hand
            };

            btn.CheckedState.FillColor = Color.FromArgb(249, 115, 22);
            btn.CheckedState.ForeColor = Color.White;
            btn.CheckedState.BorderColor = Color.FromArgb(249, 115, 22);

            btn.Click += (s, e) =>
            {
                _selectedCategoryId = catId;
                LoadMenuItems();
            };

            return btn;
        }

        public void LoadMenuItems()
        {
            flpMenuItemSection.SuspendLayout();
            flpMenuItemSection.Controls.Clear();
            string search = txtSearchMenu.Text.Trim();
            int cardW = GetFourColumnCardWidth();

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string query = @"
                        SELECT 
                            m.id, 
                            m.name, 
                            m.price, 
                            ISNULL(m.stock, 0) AS stock, 
                            ISNULL(m.image_url, '') AS image_url,
                            ISNULL(c.name, 'Uncategorized') AS category_name
                        FROM menu_items m
                        LEFT JOIN menu_categories c ON m.category_id = c.id
                        WHERE (@catId = 0 OR m.category_id = @catId)
                          AND (@search = '' OR m.name LIKE '%' + @search + '%')
                        ORDER BY m.name ASC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@catId", _selectedCategoryId);
                        cmd.Parameters.AddWithValue("@search", search);

                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                int itemId = Convert.ToInt32(r["id"]);
                                string itemName = r["name"].ToString();
                                string catName = r["category_name"].ToString();
                                decimal price = Convert.ToDecimal(r["price"]);
                                int stock = Convert.ToInt32(r["stock"]);
                                string imgUrl = r["image_url"].ToString();

                                ucMenuFoodCard card = new ucMenuFoodCard();
                                card.Width = cardW;
                                card.Margin = new Padding(8);
                                card.BindMenuItem(itemId, itemName, catName, price, stock, imgUrl, _isAdmin);

                                card.OnDeleteClicked += (s, e) => DeleteMenuItem(itemId, itemName);
                                card.OnEditClicked += (s, e) =>
                                {
                                    using (frmAddMenu editModal = new frmAddMenu(itemId))
                                    {
                                        if (editModal.ShowDialog() == DialogResult.OK) LoadMenuItems();
                                    }
                                };

                                flpMenuItemSection.Controls.Add(card);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading menu items: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                flpMenuItemSection.ResumeLayout();
            }
        }

        private void DeleteMenuItem(int id, string itemName)
        {
            if (MessageBox.Show($"Are you sure you want to delete '{itemName}'?", "Delete Dish", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    using (SqlConnection conn = AppSession.Instance.CreateConnection())
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("DELETE FROM menu_items WHERE id = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    LoadMenuItems();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Cannot delete item (it may be linked to past orders): " + ex.Message, "Delete Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
