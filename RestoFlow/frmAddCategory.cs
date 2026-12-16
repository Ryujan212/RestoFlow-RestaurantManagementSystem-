using System;
using System.Data.SqlClient; // Kon nag-error ni, ilisdi og: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmAddCategory : Form
    {
        private bool _isSaving = false;

        public frmAddCategory()
        {
            InitializeComponent();
            btnCancel.Click += (s, e) => this.Close();
            btnSaveCategory.Click -= btnSaveCategory_Click;
            btnSaveCategory.Click += btnSaveCategory_Click;
        }

        private void btnSaveCategory_Click(object sender, EventArgs e)
        {
            if (_isSaving) return;

            string catName = txtCategoryName.Text.Trim();

            if (string.IsNullOrWhiteSpace(catName))
            {
                MessageBox.Show("Please enter a category name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCategoryName.Focus();
                return;
            }

            _isSaving = true;
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    string colSql = @"
IF COL_LENGTH('dbo.menu_categories', 'sort_order') IS NULL
    ALTER TABLE dbo.menu_categories ADD sort_order INT NOT NULL DEFAULT 50;";
                    using (SqlCommand cmdCol = new SqlCommand(colSql, conn))
                    {
                        cmdCol.ExecuteNonQuery();
                    }

                    // 1. Check if category already exists
                    string checkQuery = "SELECT COUNT(*) FROM menu_categories WHERE LOWER(LTRIM(RTRIM(name))) = LOWER(@name)";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@name", catName);
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count > 0)
                        {
                            MessageBox.Show($"The category '{catName}' already exists.", "Duplicate Category", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            txtCategoryName.Focus();
                            txtCategoryName.SelectAll();
                            _isSaving = false;
                            return;
                        }
                    }

                    // 2. Keep Beverages / Drinks at the very end (sort_order = 99); place all other food categories right before Beverages
                    bool isBeverage = catName.IndexOf("beverage", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                      catName.IndexOf("drink", StringComparison.OrdinalIgnoreCase) >= 0;

                    string insertQuery = isBeverage
                        ? @"INSERT INTO menu_categories (name, sort_order) VALUES (@name, 99)"
                        : @"INSERT INTO menu_categories (name, sort_order) 
                            VALUES (@name, (SELECT ISNULL(MAX(sort_order), 0) + 1 FROM menu_categories WHERE ISNULL(sort_order, 50) < 90))";

                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@name", catName);
                        insertCmd.ExecuteNonQuery();
                    }
                }

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                _isSaving = false;
                MessageBox.Show("Error saving category: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
