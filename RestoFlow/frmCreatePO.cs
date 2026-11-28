using System;
using System.Data;
using System.Data.SqlClient; // If this shows an error, change to: using Microsoft.Data.SqlClient;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmCreatePO : Form
    {
        private string connString = @"Data Source=localhost;Initial Catalog=restoflow_db;Integrated Security=True;";
        private DataTable _dtIngredients = new DataTable();

        public frmCreatePO()
        {
            InitializeComponent();
            this.Load += FrmCreatePO_Load;

            btnCancel.Click += (s, e) => this.Close();
            btnAddLine.Click += (s, e) => AddOrderLine();
            btnCreateOrder.Click += btnCreateOrder_Click;
        }

        private void FrmCreatePO_Load(object sender, EventArgs e)
        {
            dtpExpectedDelivery.Value = DateTime.Now.AddDays(3);
            LoadNextPONumber();
            LoadSuppliersAndIngredients();
            AddOrderLine();
        }

        private void LoadNextPONumber()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    int nextId = Convert.ToInt32(new SqlCommand("SELECT ISNULL(MAX(id), 999) + 1 FROM purchase_orders", conn).ExecuteScalar());
                    label1.Text = $"New purchase order #{nextId}";
                }
            }
            catch { }
        }

        private void LoadSuppliersAndIngredients()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();

                    SqlDataAdapter daSup = new SqlDataAdapter("SELECT id, name FROM suppliers ORDER BY name ASC", conn);
                    DataTable dtSup = new DataTable();
                    daSup.Fill(dtSup);
                    cmbSupplier.DisplayMember = "name";
                    cmbSupplier.ValueMember = "id";
                    cmbSupplier.DataSource = dtSup;

                    _dtIngredients.Clear();
                    SqlDataAdapter daIng = new SqlDataAdapter("SELECT id, name + ' (' + unit + ')' AS display_name, ISNULL(unit_cost, 0) AS unit_cost FROM ingredients ORDER BY name ASC", conn);
                    daIng.Fill(_dtIngredients);
                }
            }
            catch { }
        }

        private void AddOrderLine()
        {
            ucPoLineItem line = new ucPoLineItem();
            line.BindIngredients(_dtIngredients);
            line.Width = flpPoLines.Width - 22;
            line.Margin = new Padding(0, 0, 0, 6);

            line.OnLineChanged += (s, e) => RecalculateTotal();
            line.OnRemoveLine += (s, e) =>
            {
                if (flpPoLines.Controls.Count > 1)
                {
                    flpPoLines.Controls.Remove(line);
                    line.Dispose();
                    RecalculateTotal();
                }
            };

            flpPoLines.Controls.Add(line);
            RecalculateTotal();
        }

        private void RecalculateTotal()
        {
            decimal total = 0m;
            foreach (Control c in flpPoLines.Controls)
            {
                if (c is ucPoLineItem line) total += line.LineTotal;
            }
            lblOrderTotal.Text = $"₱{total:N2}";
        }

        private void btnCreateOrder_Click(object sender, EventArgs e)
        {
            if (cmbSupplier.SelectedValue == null)
            {
                MessageBox.Show("Please select a supplier.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal total = 0m;
            foreach (Control c in flpPoLines.Controls)
            {
                if (c is ucPoLineItem line && line.SelectedIngredientId > 0) total += line.LineTotal;
            }

            if (total <= 0)
            {
                MessageBox.Show("Please add at least one valid item to order.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connString))
                {
                    conn.Open();
                    using (SqlTransaction trans = conn.BeginTransaction())
                    {
                        try
                        {
                            string poSql = @"INSERT INTO purchase_orders (supplier_id, expected_date, total_amount, notes, status, created_at)
                                             VALUES (@supId, @expDate, @total, @notes, 'ordered', GETDATE());
                                             SELECT SCOPE_IDENTITY();";
                            int poId = 0;
                            using (SqlCommand cmd = new SqlCommand(poSql, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@supId", Convert.ToInt32(cmbSupplier.SelectedValue));
                                cmd.Parameters.AddWithValue("@expDate", dtpExpectedDelivery.Value.Date);
                                cmd.Parameters.AddWithValue("@total", total);
                                cmd.Parameters.AddWithValue("@notes", txtPoNote.Text.Trim());
                                poId = Convert.ToInt32(cmd.ExecuteScalar());
                            }

                            foreach (Control c in flpPoLines.Controls)
                            {
                                if (c is ucPoLineItem line && line.SelectedIngredientId > 0 && line.Quantity > 0)
                                {
                                    string itemSql = @"INSERT INTO purchase_order_items (purchase_order_id, ingredient_id, name, quantity, unit_cost, line_total)
                                                       SELECT @poId, @ingId, name, @qty, @cost, @lineTotal
                                                       FROM ingredients WHERE id = @ingId";
                                    using (SqlCommand cmdItem = new SqlCommand(itemSql, conn, trans))
                                    {
                                        cmdItem.Parameters.AddWithValue("@poId", poId);
                                        cmdItem.Parameters.AddWithValue("@ingId", line.SelectedIngredientId);
                                        cmdItem.Parameters.AddWithValue("@qty", line.Quantity);
                                        cmdItem.Parameters.AddWithValue("@cost", line.UnitCost);
                                        cmdItem.Parameters.AddWithValue("@lineTotal", line.LineTotal);
                                        cmdItem.ExecuteNonQuery();
                                    }
                                }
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

                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error creating purchase order: " + ex.Message, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
