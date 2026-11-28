namespace RestoFlow
{
    partial class ucPoLineItem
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
            this.cmbItem = new Guna.UI2.WinForms.Guna2ComboBox();
            this.numQty = new Guna.UI2.WinForms.Guna2NumericUpDown();
            this.numCost = new Guna.UI2.WinForms.Guna2NumericUpDown();
            this.btnRemoveLine = new Guna.UI2.WinForms.Guna2Button();
            ((System.ComponentModel.ISupportInitialize)(this.numQty)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numCost)).BeginInit();
            this.SuspendLayout();
            // 
            // cmbItem
            // 
            this.cmbItem.BackColor = System.Drawing.Color.Transparent;
            this.cmbItem.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.cmbItem.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbItem.FocusedColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbItem.FocusedState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbItem.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.cmbItem.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(68)))), ((int)(((byte)(88)))), ((int)(((byte)(112)))));
            this.cmbItem.ItemHeight = 30;
            this.cmbItem.Location = new System.Drawing.Point(3, 3);
            this.cmbItem.Name = "cmbItem";
            this.cmbItem.Size = new System.Drawing.Size(219, 36);
            this.cmbItem.TabIndex = 0;
            // 
            // numQty
            // 
            this.numQty.BackColor = System.Drawing.Color.Transparent;
            this.numQty.Cursor = System.Windows.Forms.Cursors.IBeam;
            this.numQty.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.numQty.Location = new System.Drawing.Point(242, 5);
            this.numQty.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.numQty.Name = "numQty";
            this.numQty.Size = new System.Drawing.Size(87, 32);
            this.numQty.TabIndex = 1;
            // 
            // numCost
            // 
            this.numCost.BackColor = System.Drawing.Color.Transparent;
            this.numCost.Cursor = System.Windows.Forms.Cursors.IBeam;
            this.numCost.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.numCost.Location = new System.Drawing.Point(337, 5);
            this.numCost.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.numCost.Name = "numCost";
            this.numCost.Size = new System.Drawing.Size(87, 32);
            this.numCost.TabIndex = 2;
            // 
            // btnRemoveLine
            // 
            this.btnRemoveLine.BackColor = System.Drawing.Color.Transparent;
            this.btnRemoveLine.BorderRadius = 8;
            this.btnRemoveLine.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnRemoveLine.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnRemoveLine.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnRemoveLine.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnRemoveLine.FillColor = System.Drawing.Color.Transparent;
            this.btnRemoveLine.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.btnRemoveLine.ForeColor = System.Drawing.Color.Firebrick;
            this.btnRemoveLine.Location = new System.Drawing.Point(431, 3);
            this.btnRemoveLine.Name = "btnRemoveLine";
            this.btnRemoveLine.Size = new System.Drawing.Size(36, 34);
            this.btnRemoveLine.TabIndex = 3;
            this.btnRemoveLine.Text = "🗑️";
            // 
            // ucPoLineItem
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.Controls.Add(this.btnRemoveLine);
            this.Controls.Add(this.numCost);
            this.Controls.Add(this.numQty);
            this.Controls.Add(this.cmbItem);
            this.Name = "ucPoLineItem";
            this.Size = new System.Drawing.Size(480, 42);
            ((System.ComponentModel.ISupportInitialize)(this.numQty)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numCost)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private Guna.UI2.WinForms.Guna2ComboBox cmbItem;
        private Guna.UI2.WinForms.Guna2NumericUpDown numQty;
        private Guna.UI2.WinForms.Guna2NumericUpDown numCost;
        private Guna.UI2.WinForms.Guna2Button btnRemoveLine;
    }
}
