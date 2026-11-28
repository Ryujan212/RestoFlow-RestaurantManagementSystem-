using System;
using System.Data;
using System.Data.SqlClient; // Kon nag-error ni, ilisdi og: using Microsoft.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmAddMenu : Form
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";
        private int _editMenuId = 0;
        private string _selectedImagePath = "";

        public frmAddMenu(int editMenuId = 0)
        {
            InitializeComponent();
            _editMenuId = editMenuId;
            this.Load += FrmAddMenu_Load;

            btnCancel.Click += (s, e) => this.Close();
            btnBrowseImage.Click += btnBrowseImage_Click;
            btnClearRecipe.Click += (s, e) => { cmbIngredient.SelectedIndex = -1; numIngredientQty.Value = 0; };
            btnSaveMenu.Click += btnSaveMenu_Click;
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
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    // Categories
                    SqlDataAdapter daCat = new SqlDataAdapter("SELECT id, name FROM menu_categories ORDER BY name ASC", conn);
                    DataTable dtCat = new DataTable();
                    daCat.Fill(dtCat);
                    cmbCategory.DisplayMember = "name";
                    cmbCategory.ValueMember = "id";
                    cmbCategory.DataSource = dtCat;
                    cmbCategory.SelectedIndex = -1;

                    // Ingredients for Recipe
                    SqlDataAdapter daIng = new SqlDataAdapter("SELECT id, name + ' (' + unit + ')' AS display_name FROM ingredients ORDER BY name ASC", conn);
                    DataTable dtIng = new DataTable();
                    daIng.Fill(dtIng);
                    cmbIngredient.DisplayMember = "display_name";
                    cmbIngredient.ValueMember = "id";
                    cmbIngredient.DataSource = dtIng;
                    cmbIngredient.SelectedIndex = -1;
                }
            }
            catch { }
        }

        private void LoadExistingDish(int id)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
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
                                if (r["category_id"] != DBNull.Value) cmbCategory.SelectedValue = Convert.ToInt32(r["category_id"]);
                                txtPrice.Value = Convert.ToDecimal(r["price"]);
                                numStock.Value = Convert.ToDecimal(r["stock"]);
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
            if (string.IsNullOrEmpty(name) || cmbCategory.SelectedValue == null)
            {
                MessageBox.Show("Please enter the dish name and select a category.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    int savedMenuId = _editMenuId;

                    if (_editMenuId == 0)
                    {
                        string insertSql = @"
                            INSERT INTO menu_items (name, category_id, price, stock, description, image_url)
                            VALUES (@name, @catId, @price, @stock, @desc, @img);
                            SELECT SCOPE_IDENTITY();";
                        using (SqlCommand cmd = new SqlCommand(insertSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@name", name);
                            cmd.Parameters.AddWithValue("@catId", Convert.ToInt32(cmbCategory.SelectedValue));
                            cmd.Parameters.AddWithValue("@price", txtPrice.Value);
                            cmd.Parameters.AddWithValue("@stock", (int)numStock.Value);
                            cmd.Parameters.AddWithValue("@desc", txtDescription.Text.Trim());
                            cmd.Parameters.AddWithValue("@img", _selectedImagePath);
                            savedMenuId = Convert.ToInt32(cmd.ExecuteScalar());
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

                    // Save Recipe link kon naay gipili sa cmbIngredient
                    if (cmbIngredient.SelectedValue != null && numIngredientQty.Value > 0)
                    {
                        new SqlCommand($"DELETE FROM recipes WHERE menu_item_id = {savedMenuId}", conn).ExecuteNonQuery();
                        string recSql = "INSERT INTO recipes (menu_item_id, ingredient_id, qty_per_order) VALUES (@mid, @ingId, @qty)";
                        using (SqlCommand cmdRec = new SqlCommand(recSql, conn))
                        {
                            cmdRec.Parameters.AddWithValue("@mid", savedMenuId);
                            cmdRec.Parameters.AddWithValue("@ingId", Convert.ToInt32(cmbIngredient.SelectedValue));
                            cmdRec.Parameters.AddWithValue("@qty", numIngredientQty.Value);
                            cmdRec.ExecuteNonQuery();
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
