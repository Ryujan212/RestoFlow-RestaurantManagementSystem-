using System;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class ucDashTopDish : UserControl
    {
        public ucDashTopDish()
        {
            InitializeComponent();
        }

        public void SetTopDish(int rank, string dishName, int soldCount, decimal revenue)
        {
            lblRank.Text = rank.ToString();
            lblDishName.Text = dishName;
            lblDishSold.Text = $"{soldCount} sold";
            lblDishRevenue.Text = $"₱{revenue:N2}";
        }
    }
}
