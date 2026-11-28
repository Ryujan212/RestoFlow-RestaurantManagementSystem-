namespace RestoFlow
{
    partial class ucDashTopDish
    {
        /// <summary> 
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary> 
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary> 
        /// Required method for Designer support - do not modify 
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.pnlRankCircle = new Guna.UI2.WinForms.Guna2Panel();
            this.lblRank = new System.Windows.Forms.Label();
            this.lblDishName = new System.Windows.Forms.Label();
            this.lblDishSold = new System.Windows.Forms.Label();
            this.lblDishRevenue = new System.Windows.Forms.Label();
            this.pnlRankCircle.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlRankCircle
            // 
            this.pnlRankCircle.BackColor = System.Drawing.Color.Transparent;
            this.pnlRankCircle.BorderRadius = 14;
            this.pnlRankCircle.Controls.Add(this.lblRank);
            this.pnlRankCircle.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(237)))), ((int)(((byte)(213)))));
            this.pnlRankCircle.Location = new System.Drawing.Point(4, 11);
            this.pnlRankCircle.Name = "pnlRankCircle";
            this.pnlRankCircle.Size = new System.Drawing.Size(28, 28);
            this.pnlRankCircle.TabIndex = 0;
            // 
            // lblRank
            // 
            this.lblRank.AutoSize = true;
            this.lblRank.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblRank.ForeColor = System.Drawing.Color.DarkOrange;
            this.lblRank.Location = new System.Drawing.Point(5, 2);
            this.lblRank.Name = "lblRank";
            this.lblRank.Size = new System.Drawing.Size(17, 19);
            this.lblRank.TabIndex = 1;
            this.lblRank.Text = "1";
            // 
            // lblDishName
            // 
            this.lblDishName.AutoSize = true;
            this.lblDishName.Font = new System.Drawing.Font("Segoe UI Semibold", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDishName.Location = new System.Drawing.Point(44, 6);
            this.lblDishName.Name = "lblDishName";
            this.lblDishName.Size = new System.Drawing.Size(117, 21);
            this.lblDishName.TabIndex = 1;
            this.lblDishName.Text = "Cheese Burger";
            // 
            // lblDishSold
            // 
            this.lblDishSold.AutoSize = true;
            this.lblDishSold.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDishSold.Location = new System.Drawing.Point(44, 26);
            this.lblDishSold.Name = "lblDishSold";
            this.lblDishSold.Size = new System.Drawing.Size(46, 19);
            this.lblDishSold.TabIndex = 2;
            this.lblDishSold.Text = "0 sold";
            // 
            // lblDishRevenue
            // 
            this.lblDishRevenue.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblDishRevenue.AutoSize = true;
            this.lblDishRevenue.Font = new System.Drawing.Font("Segoe UI Semibold", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDishRevenue.Location = new System.Drawing.Point(330, 14);
            this.lblDishRevenue.Name = "lblDishRevenue";
            this.lblDishRevenue.Size = new System.Drawing.Size(60, 21);
            this.lblDishRevenue.TabIndex = 3;
            this.lblDishRevenue.Text = "₱00.00";
            // 
            // ucDashTopDish
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.lblDishRevenue);
            this.Controls.Add(this.lblDishSold);
            this.Controls.Add(this.lblDishName);
            this.Controls.Add(this.pnlRankCircle);
            this.Name = "ucDashTopDish";
            this.Size = new System.Drawing.Size(430, 50);
            this.pnlRankCircle.ResumeLayout(false);
            this.pnlRankCircle.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Guna.UI2.WinForms.Guna2Panel pnlRankCircle;
        private System.Windows.Forms.Label lblRank;
        private System.Windows.Forms.Label lblDishName;
        private System.Windows.Forms.Label lblDishSold;
        private System.Windows.Forms.Label lblDishRevenue;
    }
}
