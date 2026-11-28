using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RestoFlow
{
    public partial class frmChooseSize : Form
    {
        public string ItemName { get; set; }

        public string CategoryName { get; set; }

        public decimal BasePrice { get; set; }

        public decimal SelectedPrice { get; set; }

        public Image FoodImage { get; set; }
        public frmChooseSize()
        {
            InitializeComponent();
            this.Load += FrmChooseSize_Load;
            this.SizeChanged += FrmChooseSize_SizeChanged;
            button1.Click += Size_Click;
            button2.Click += Size_Click;
            button3.Click += Size_Click;
            button4.Click += Size_Click;
            button5.Click += Size_Click;
            button6.Click += Size_Click;
        }
        private void Size_Click(
    object sender,
    EventArgs e)
        {
            Button btn =
         (Button)sender;

            switch (btn.Name)
            {
                case "button1":
                    SelectedPrice = BasePrice;
                    break;

                case "button2":
                    SelectedPrice = BasePrice + 20;
                    break;

                case "button3":
                    SelectedPrice = BasePrice + 40;
                    break;

                case "button4":
                    SelectedPrice = BasePrice + 60;
                    break;

                case "button5":
                    SelectedPrice = BasePrice + 80;
                    break;

                case "button6":
                    SelectedPrice = BasePrice + 120;
                    break;
            }

            lbBasePrice.Text =
                "₱" + SelectedPrice.ToString("F2");
        }

        private void FrmChooseSize_Load(object sender, EventArgs e)
        {
            ApplyFormRounding();

            lbfrmFoodName.Text =
           ItemName;

            pcbFrmChooseFood.Image =
                FoodImage;

            pcbFrmChooseFood.SizeMode =
                PictureBoxSizeMode.StretchImage;

            lbBasePrice.Text =
                "₱" + BasePrice.ToString("F2");

            // =====================
            // BEVERAGES
            // =====================

            if (CategoryName == "Beverage" ||
                CategoryName == "Milk Tea" ||
                CategoryName == "Coffee" ||
                CategoryName == "Juice" ||
                CategoryName == "Ice Cream")
            {
                button1.Text =
                    "250ml\n₱" +
                    BasePrice.ToString("F2");

                button2.Text =
                    "500ml\n₱" +
                    (BasePrice + 20).ToString("F2");

                button3.Text =
                    "750ml\n₱" +
                    (BasePrice + 40).ToString("F2");

                button4.Text =
                    "1 Liter\n₱" +
                    (BasePrice + 60).ToString("F2");

                button5.Text =
                    "1.5 Liter\n₱" +
                    (BasePrice + 80).ToString("F2");

                button6.Text =
                    "2 Liter\n₱" +
                    (BasePrice + 100).ToString("F2");
            }

            // =====================
            // FOODS
            // =====================

            else
            {
                button1.Text =
                    "Solo\n₱" +
                    BasePrice.ToString("F2");

                button2.Text =
                    "Regular\n₱" +
                    (BasePrice + 20).ToString("F2");

                button3.Text =
                    "Large\n₱" +
                    (BasePrice + 40).ToString("F2");

                button4.Text =
                    "XL\n₱" +
                    (BasePrice + 60).ToString("F2");

                button5.Text =
                    "Family\n₱" +
                    (BasePrice + 80).ToString("F2");

                button6.Text =
                    "Party Tray\n₱" +
                    (BasePrice + 120).ToString("F2");
            }
        

        }

        private void FrmChooseSize_SizeChanged(object sender, EventArgs e)
        {
            ApplyFormRounding();
        }

        private void ApplyFormRounding()
        {
            if (this.Width <= 0 || this.Height <= 0) return;

            int radius = 25; 
            GraphicsPath path = new GraphicsPath();
            path.AddArc(0, 0, radius, radius, 180, 90);
            path.AddArc(this.Width - radius, 0, radius, radius, 270, 90);
            path.AddArc(this.Width - radius, this.Height - radius, radius, radius, 0, 90);
            path.AddArc(0, this.Height - radius, radius, radius, 90, 90);
            path.CloseFigure();

            this.Region = new Region(path);
        }

      
        private void btnSelectSize_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

    
        private void btnCancelSize_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void btnCancelCart_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void btnAddtoCart_Click(object sender, EventArgs e)
        {

        }
    }
}
