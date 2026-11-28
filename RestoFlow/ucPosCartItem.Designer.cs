namespace RestoFlow
{
    partial class ucPosCartItem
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
            this.lblCartItemName = new System.Windows.Forms.Label();
            this.lblCartUnitPrice = new System.Windows.Forms.Label();
            this.btnMinus = new Guna.UI2.WinForms.Guna2Button();
            this.btnPlus = new Guna.UI2.WinForms.Guna2Button();
            this.lblCartQty = new System.Windows.Forms.Label();
            this.lblCartSubtota = new System.Windows.Forms.Label();
            this.btnRemoveItem = new Guna.UI2.WinForms.Guna2Button();
            this.SuspendLayout();
            // 
            // lblCartItemName
            // 
            this.lblCartItemName.AutoSize = true;
            this.lblCartItemName.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCartItemName.ForeColor = System.Drawing.Color.Black;
            this.lblCartItemName.Location = new System.Drawing.Point(4, 5);
            this.lblCartItemName.Name = "lblCartItemName";
            this.lblCartItemName.Size = new System.Drawing.Size(82, 21);
            this.lblCartItemName.TabIndex = 0;
            this.lblCartItemName.Text = "Cat name";
            // 
            // lblCartUnitPrice
            // 
            this.lblCartUnitPrice.AutoSize = true;
            this.lblCartUnitPrice.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCartUnitPrice.ForeColor = System.Drawing.Color.DimGray;
            this.lblCartUnitPrice.Location = new System.Drawing.Point(4, 24);
            this.lblCartUnitPrice.Name = "lblCartUnitPrice";
            this.lblCartUnitPrice.Size = new System.Drawing.Size(84, 19);
            this.lblCartUnitPrice.TabIndex = 1;
            this.lblCartUnitPrice.Text = "₱00.00 each";
            // 
            // btnMinus
            // 
            this.btnMinus.BackColor = System.Drawing.Color.Transparent;
            this.btnMinus.BorderColor = System.Drawing.Color.DimGray;
            this.btnMinus.BorderRadius = 10;
            this.btnMinus.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnMinus.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnMinus.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnMinus.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnMinus.FillColor = System.Drawing.Color.Gainsboro;
            this.btnMinus.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnMinus.ForeColor = System.Drawing.Color.Black;
            this.btnMinus.Location = new System.Drawing.Point(132, 11);
            this.btnMinus.Name = "btnMinus";
            this.btnMinus.Size = new System.Drawing.Size(31, 31);
            this.btnMinus.TabIndex = 2;
            this.btnMinus.Text = "-";
            // 
            // btnPlus
            // 
            this.btnPlus.BackColor = System.Drawing.Color.Transparent;
            this.btnPlus.BorderColor = System.Drawing.Color.DimGray;
            this.btnPlus.BorderRadius = 10;
            this.btnPlus.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnPlus.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnPlus.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnPlus.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnPlus.FillColor = System.Drawing.Color.Gainsboro;
            this.btnPlus.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPlus.ForeColor = System.Drawing.Color.Black;
            this.btnPlus.Location = new System.Drawing.Point(203, 12);
            this.btnPlus.Name = "btnPlus";
            this.btnPlus.Size = new System.Drawing.Size(31, 31);
            this.btnPlus.TabIndex = 3;
            this.btnPlus.Text = "+";
            // 
            // lblCartQty
            // 
            this.lblCartQty.AutoSize = true;
            this.lblCartQty.BackColor = System.Drawing.Color.Transparent;
            this.lblCartQty.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCartQty.Location = new System.Drawing.Point(173, 15);
            this.lblCartQty.Name = "lblCartQty";
            this.lblCartQty.Size = new System.Drawing.Size(19, 21);
            this.lblCartQty.TabIndex = 4;
            this.lblCartQty.Text = "1";
            // 
            // lblCartSubtota
            // 
            this.lblCartSubtota.AutoSize = true;
            this.lblCartSubtota.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCartSubtota.Location = new System.Drawing.Point(243, 15);
            this.lblCartSubtota.Name = "lblCartSubtota";
            this.lblCartSubtota.Size = new System.Drawing.Size(67, 21);
            this.lblCartSubtota.TabIndex = 5;
            this.lblCartSubtota.Text = "₱145.00";
            // 
            // btnRemoveItem
            // 
            this.btnRemoveItem.BackColor = System.Drawing.Color.Transparent;
            this.btnRemoveItem.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnRemoveItem.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnRemoveItem.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnRemoveItem.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnRemoveItem.FillColor = System.Drawing.Color.White;
            this.btnRemoveItem.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnRemoveItem.ForeColor = System.Drawing.Color.Firebrick;
            this.btnRemoveItem.Location = new System.Drawing.Point(312, 13);
            this.btnRemoveItem.Name = "btnRemoveItem";
            this.btnRemoveItem.Size = new System.Drawing.Size(34, 26);
            this.btnRemoveItem.TabIndex = 6;
            this.btnRemoveItem.Text = "🗑";
            // 
            // ucPosCartItem
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.Controls.Add(this.btnRemoveItem);
            this.Controls.Add(this.lblCartSubtota);
            this.Controls.Add(this.lblCartQty);
            this.Controls.Add(this.btnPlus);
            this.Controls.Add(this.btnMinus);
            this.Controls.Add(this.lblCartUnitPrice);
            this.Controls.Add(this.lblCartItemName);
            this.Name = "ucPosCartItem";
            this.Size = new System.Drawing.Size(352, 48);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblCartItemName;
        private System.Windows.Forms.Label lblCartUnitPrice;
        private Guna.UI2.WinForms.Guna2Button btnMinus;
        private Guna.UI2.WinForms.Guna2Button btnPlus;
        private System.Windows.Forms.Label lblCartQty;
        private System.Windows.Forms.Label lblCartSubtota;
        private Guna.UI2.WinForms.Guna2Button btnRemoveItem;
    }
}
