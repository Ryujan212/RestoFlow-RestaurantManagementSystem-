using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmAddMenu : Form
    {
        private int _editMenuId = 0;
        private string _selectedImagePath = "";

        public frmAddMenu(int editMenuId = 0)
        {
            InitializeComponent();
            _editMenuId = editMenuId;

            txtPrice.Minimum = 0;
            txtPrice.Maximum = 100000;
            txtPrice.DecimalPlaces = 0;

            numStock.Minimum = 0;
            numStock.Maximum = 100000;
            numStock.DecimalPlaces = 0;

            HideInventoryRecipeSection();

            btnCancel.Cursor = Cursors.Hand;
            btnBrowseImage.Cursor = Cursors.Hand;
            btnSaveMenu.Cursor = Cursors.Hand;

            this.Load += FrmAddMenu_Load;

            btnCancel.Click += (s, e) => this.Close();
            btnBrowseImage.Click += btnBrowseImage_Click;
            btnSaveMenu.Click += btnSaveMenu_Click;
        }

        private void HideInventoryRecipeSection()
        {
            if (cmbIngredient != null) cmbIngredient.Visible = false;
            if (numIngredientQty != null) numIngredientQty.Visible = false;
            if (btnClearRecipe != null) btnClearRecipe.Visible = false;

            foreach (Control c in this.Controls)
            {
                if (c == btnCancel || c == btnSaveMenu || c == btnBrowseImage || c == picPreview) continue;

                if (c is Label lbl && !string.IsNullOrWhiteSpace(lbl.Text))
                {
                    string t = lbl.Text.Trim();
                    if (t.StartsWith("Recipe", StringComparison.OrdinalIgnoreCase) ||
                        t.IndexOf("ingredient", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        t.IndexOf("inventory", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        lbl.Visible = false;
                    }
                }
            }

            if (btnSaveMenu != null && btnCancel != null)
            {
                int minBtnTop = Math.Max(
                    numStock.Bottom + 24,
                    btnBrowseImage != null ? btnBrowseImage.Bottom + 18 : 0
                );

                btnCancel.Top = minBtnTop;
                btnSaveMenu.Top = minBtnTop;
                this.ClientSize = new Size(this.ClientSize.Width, btnSaveMenu.Bottom + 22);
            }
        }


        private void FrmAddMenu_Load(object sender, EventArgs e)
        {
            LoadDropdowns();
            if (_editMenuId > 0)
            {
                label1.Text = "Edit Menu Item";
                btnSaveMenu.Text = "Update dish";
                LoadExistingDish(_editMenuId);
            }
        }

        private void LoadDropdowns()
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    SqlDataAdapter daCat = new SqlDataAdapter("SELECT id, name FROM menu_categories ORDER BY sort_order ASC, name ASC", conn);
                    DataTable dtCat = new DataTable();
                    daCat.Fill(dtCat);
                    cmbCategory.DisplayMember = "name";
                    cmbCategory.ValueMember = "id";
                    cmbCategory.DataSource = dtCat;
                    cmbCategory.SelectedIndex = -1;
                }
            }
            catch { }
        }

        private void LoadExistingDish(int id)
        {
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();
                    string sql = "SELECT name, category_id, price, stock, description, image_url FROM menu_items WHERE id = @id";
                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                txtFoodName.Text = r["name"].ToString();
                                if (r["category_id"] != DBNull.Value)
                                    cmbCategory.SelectedValue = Convert.ToInt32(r["category_id"]);

                                decimal dbPrice = Convert.ToDecimal(r["price"]);
                                txtPrice.Value = Math.Min(txtPrice.Maximum, Math.Max(txtPrice.Minimum, dbPrice));

                                decimal dbStock = Convert.ToDecimal(r["stock"]);
                                numStock.Value = Math.Min(numStock.Maximum, Math.Max(numStock.Minimum, dbStock));

                                txtDescription.Text = r["description"] != DBNull.Value ? r["description"].ToString() : "";
                                _selectedImagePath = r["image_url"] != DBNull.Value ? r["image_url"].ToString() : "";

                                if (!string.IsNullOrEmpty(_selectedImagePath) && File.Exists(_selectedImagePath))
                                {
                                    picPreview.Image = Image.FromFile(_selectedImagePath);
                                }
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void btnBrowseImage_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog { Filter = "Image Files|*.jpg;*.jpeg;*.png;*.webp" })
            {
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _selectedImagePath = ofd.FileName;
                    picPreview.Image = Image.FromFile(_selectedImagePath);
                }
            }
        }

        private void btnSaveMenu_Click(object sender, EventArgs e)
        {
            string name = txtFoodName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Please enter the dish name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtFoodName.Focus();
                return;
            }

            if (cmbCategory.SelectedValue == null)
            {
                MessageBox.Show("Please select a category for this dish.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbCategory.Focus();
                return;
            }

            if (txtPrice.Value <= 0)
            {
                MessageBox.Show("Please enter a valid selling price greater than ₱0.", "Invalid Price", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPrice.Focus();
                return;
            }

            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    using (SqlCommand chk = new SqlCommand(
                        "SELECT COUNT(*) FROM menu_items WHERE LOWER(LTRIM(RTRIM(name))) = LOWER(@name) AND id <> @id", conn))
                    {
                        chk.Parameters.AddWithValue("@name", name);
                        chk.Parameters.AddWithValue("@id", _editMenuId);
                        if (Convert.ToInt32(chk.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show("A menu item named '" + name + "' already exists.", "Duplicate Dish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            txtFoodName.Focus();
                            txtFoodName.SelectAll();
                            return;
                        }
                    }

                    if (_editMenuId == 0)
                    {
                        string insertSql = @"
                            INSERT INTO menu_items (name, category_id, price, stock, description, image_url)
                            VALUES (@name, @catId, @price, @stock, @desc, @img);";
                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@name", name);
                            cmd.Parameters.AddWithValue("@catId", Convert.ToInt32(cmbCategory.SelectedValue));
                            cmd.Parameters.AddWithValue("@price", txtPrice.Value);
                            cmd.Parameters.AddWithValue("@stock", (int)numStock.Value);
                            cmd.Parameters.AddWithValue("@desc", txtDescription.Text.Trim());
                            cmd.Parameters.AddWithValue("@img", _selectedImagePath);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        string updateSql = @"
                            UPDATE menu_items 
                            SET name = @name, category_id = @catId, price = @price, stock = @stock, description = @desc, image_url = @img
                            WHERE id = @id";
                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@name", name);
                            cmd.Parameters.AddWithValue("@catId", Convert.ToInt32(cmbCategory.SelectedValue));
                            cmd.Parameters.AddWithValue("@price", txtPrice.Value);
                            cmd.Parameters.AddWithValue("@stock", (int)numStock.Value);
                            cmd.Parameters.AddWithValue("@desc", txtDescription.Text.Trim());
                            cmd.Parameters.AddWithValue("@img", _selectedImagePath);
                            cmd.Parameters.AddWithValue("@id", _editMenuId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving dish: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
