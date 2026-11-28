using System;
using System.Data;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ucPoLineItem : UserControl
    {
        public int SelectedIngredientId => cmbItem.SelectedValue != null ? Convert.ToInt32(cmbItem.SelectedValue) : 0;
        public decimal Quantity => numQty.Value;
        public decimal UnitCost => numCost.Value;
        public decimal LineTotal => Quantity * UnitCost;

        public event EventHandler OnLineChanged;
        public event EventHandler OnRemoveLine;

        public ucPoLineItem()
        {
            InitializeComponent();

            cmbItem.SelectedIndexChanged += (s, e) =>
            {
                if (cmbItem.SelectedItem is DataRowView drv && drv["unit_cost"] != DBNull.Value)
                {
                    numCost.Value = Convert.ToDecimal(drv["unit_cost"]);
                }
                OnLineChanged?.Invoke(this, EventArgs.Empty);
            };

            numQty.ValueChanged += (s, e) => OnLineChanged?.Invoke(this, EventArgs.Empty);
            numCost.ValueChanged += (s, e) => OnLineChanged?.Invoke(this, EventArgs.Empty);
            btnRemoveLine.Click += (s, e) => OnRemoveLine?.Invoke(this, EventArgs.Empty);
        }

        public void BindIngredients(DataTable dt)
        {
            cmbItem.DisplayMember = "display_name";
            cmbItem.ValueMember = "id";
            cmbItem.DataSource = dt.Copy();
            cmbItem.SelectedIndex = -1;
            OnLineChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
