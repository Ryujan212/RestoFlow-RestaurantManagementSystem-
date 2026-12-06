using System;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmRenameCategory : Form
    {
        private readonly int _categoryId;
        private readonly string _currentName;
        private bool _isSaving = false;

        public frmRenameCategory(int categoryId, string currentName)
        {
            InitializeComponent();
            _categoryId = categoryId;
            _currentName = currentName ?? "";

            txtCategoryName.Text = _currentName;
            btnCancel.Cursor = Cursors.Hand;
            btnUpdate.Cursor = Cursors.Hand;

            btnCancel.Click += (s, e) => this.Close();
            btnUpdate.Click -= btnUpdate_Click;
            btnUpdate.Click += btnUpdate_Click;
        }

        public frmRenameCategory() : this(0, "")
        {
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (_isSaving) return;

            string newName = txtCategoryName.Text.Trim();
            if (string.IsNullOrWhiteSpace(newName))
            {
                MessageBox.Show("Please enter a category name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCategoryName.Focus();
                return;
            }

            if (newName.Equals(_currentName, StringComparison.OrdinalIgnoreCase))
            {
                this.DialogResult = DialogResult.OK;
                this.Close();
                return;
            }

            _isSaving = true;
            try
            {
                using (SqlConnection conn = AppSession.Instance.CreateConnection())
                {
                    conn.Open();

                    using (SqlCommand chk = new SqlCommand(
                        "SELECT COUNT(*) FROM menu_categories WHERE LOWER(LTRIM(RTRIM(name))) = LOWER(@name) AND id <> @id", conn))
                    {
                        chk.Parameters.AddWithValue("@name", newName);
                        chk.Parameters.AddWithValue("@id", _categoryId);
                        if (Convert.ToInt32(chk.ExecuteScalar()) > 0)
                        {
                            MessageBox.Show($"The category '{newName}' already exists.", "Duplicate Category", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            txtCategoryName.Focus();
                            txtCategoryName.SelectAll();
                            _isSaving = false;
                            return;
                        }
                    }

                    using (SqlCommand upd = new SqlCommand("UPDATE menu_categories SET name = @name WHERE id = @id", conn))
                    {
                        upd.Parameters.AddWithValue("@name", newName);
                        upd.Parameters.AddWithValue("@id", _categoryId);
                        upd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Category updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                _isSaving = false;
                MessageBox.Show("Error updating category: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
