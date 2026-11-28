using System.Drawing;

namespace RestoFlow
{
    public class MenuItem
    {
        public int Id { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string ImageUrl { get; set; }
        public bool Available { get; set; } = true;

        // Compatibility properties para sa imong daan nga frmAddMenu, ucMenuFoodCard, ug ucAdminFoodCard
        public string Category
        {
            get => CategoryName;
            set => CategoryName = value;
        }

        public Image ItemImage { get; set; }

        public bool IsUnavailable
        {
            get => !Available;
            set => Available = !value;
        }
    }
}
