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

                    // 2. Insert new category with automatic next sort_order
                    string insertQuery = @"
                        INSERT INTO menu_categories (name, sort_order) 
                        VALUES (@name, (SELECT ISNULL(MAX(sort_order), 0) + 1 FROM menu_categories))";

                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@name", catName);
                        insertCmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Category added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
