namespace RestoFlow
{
    partial class ucKitchenOrderCard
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
            this.lblOrderNumber = new System.Windows.Forms.Label();
            this.lblTableInfo = new System.Windows.Forms.Label();
            this.lblWaiterName = new System.Windows.Forms.Label();
            this.label4 = new System.Windows.Forms.Label();
            this.cmbChef = new Guna.UI2.WinForms.Guna2ComboBox();
            this.btnKitchenAction = new Guna.UI2.WinForms.Guna2Button();
            this.pnlTimerBadge = new Guna.UI2.WinForms.Guna2Panel();
            this.lblElapsedTime = new System.Windows.Forms.Label();
            this.lblOrderItems = new System.Windows.Forms.Label();
            this.pnlTimerBadge.SuspendLayout();
            this.SuspendLayout();
            // 
            // lblOrderNumber
            // 
            this.lblOrderNumber.AutoSize = true;
            this.lblOrderNumber.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblOrderNumber.ForeColor = System.Drawing.Color.Black;
            this.lblOrderNumber.Location = new System.Drawing.Point(18, 13);
            this.lblOrderNumber.Name = "lblOrderNumber";
            this.lblOrderNumber.Size = new System.Drawing.Size(63, 25);
            this.lblOrderNumber.TabIndex = 0;
            this.lblOrderNumber.Text = "#1055";
            // 
            // lblTableInfo
            // 
            this.lblTableInfo.AutoSize = true;
            this.lblTableInfo.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTableInfo.ForeColor = System.Drawing.Color.Black;
            this.lblTableInfo.Location = new System.Drawing.Point(22, 43);
            this.lblTableInfo.Name = "lblTableInfo";
            this.lblTableInfo.Size = new System.Drawing.Size(51, 19);
            this.lblTableInfo.TabIndex = 1;
            this.lblTableInfo.Text = "Table 0";
            // 
            // lblWaiterName
            // 
            this.lblWaiterName.AutoSize = true;
            this.lblWaiterName.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblWaiterName.ForeColor = System.Drawing.Color.Black;
            this.lblWaiterName.Location = new System.Drawing.Point(21, 67);
            this.lblWaiterName.Name = "lblWaiterName";
            this.lblWaiterName.Size = new System.Drawing.Size(48, 19);
            this.lblWaiterName.TabIndex = 2;
            this.lblWaiterName.Text = "Waiter";
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label4.ForeColor = System.Drawing.Color.Black;
            this.label4.Location = new System.Drawing.Point(29, 203);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(42, 21);
            this.label4.TabIndex = 3;
            this.label4.Text = "Chef";
            // 
            // cmbChef
            // 
            this.cmbChef.BackColor = System.Drawing.Color.Transparent;
            this.cmbChef.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.cmbChef.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbChef.FocusedColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbChef.FocusedState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbChef.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.cmbChef.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(68)))), ((int)(((byte)(88)))), ((int)(((byte)(112)))));
            this.cmbChef.ItemHeight = 30;
            this.cmbChef.Location = new System.Drawing.Point(182, 192);
            this.cmbChef.Name = "cmbChef";
            this.cmbChef.Size = new System.Drawing.Size(174, 36);
            this.cmbChef.TabIndex = 4;
            // 
            // btnKitchenAction
            // 
            this.btnKitchenAction.BackColor = System.Drawing.Color.Transparent;
            this.btnKitchenAction.BorderRadius = 10;
            this.btnKitchenAction.BorderThickness = 1;
            this.btnKitchenAction.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnKitchenAction.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnKitchenAction.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnKitchenAction.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnKitchenAction.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(128)))), ((int)(((byte)(0)))));
            this.btnKitchenAction.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnKitchenAction.ForeColor = System.Drawing.Color.White;
            this.btnKitchenAction.Location = new System.Drawing.Point(23, 247);
            this.btnKitchenAction.Name = "btnKitchenAction";
            this.btnKitchenAction.Size = new System.Drawing.Size(333, 33);
            this.btnKitchenAction.TabIndex = 5;
            this.btnKitchenAction.Text = "Start cooking";
            this.btnKitchenAction.Click += new System.EventHandler(this.btnKitchenAction_Click);
            // 
            // pnlTimerBadge
            // 
            this.pnlTimerBadge.BackColor = System.Drawing.Color.Transparent;
            this.pnlTimerBadge.BorderRadius = 10;
            this.pnlTimerBadge.Controls.Add(this.lblElapsedTime);
            this.pnlTimerBadge.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(254)))), ((int)(((byte)(226)))), ((int)(((byte)(226)))));
            this.pnlTimerBadge.Location = new System.Drawing.Point(246, 13);
            this.pnlTimerBadge.Name = "pnlTimerBadge";
            this.pnlTimerBadge.Size = new System.Drawing.Size(110, 34);
            this.pnlTimerBadge.TabIndex = 6;
            // 
            // lblElapsedTime
            // 
            this.lblElapsedTime.AutoSize = true;
            this.lblElapsedTime.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblElapsedTime.ForeColor = System.Drawing.Color.Firebrick;
            this.lblElapsedTime.Location = new System.Drawing.Point(15, 7);
            this.lblElapsedTime.Name = "lblElapsedTime";
            this.lblElapsedTime.Size = new System.Drawing.Size(78, 19);
            this.lblElapsedTime.TabIndex = 7;
            this.lblElapsedTime.Text = "🕒 15 min";
            // 
            // lblOrderItems
            // 
            this.lblOrderItems.AutoSize = true;
            this.lblOrderItems.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblOrderItems.ForeColor = System.Drawing.Color.Black;
            this.lblOrderItems.Location = new System.Drawing.Point(28, 106);
            this.lblOrderItems.MaximumSize = new System.Drawing.Size(260, 0);
            this.lblOrderItems.Name = "lblOrderItems";
            this.lblOrderItems.Size = new System.Drawing.Size(106, 21);
            this.lblOrderItems.TabIndex = 7;
            this.lblOrderItems.Text = "lblOrderItems";
            // 
            // ucKitchenOrderCard
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.Gainsboro;
            this.Controls.Add(this.lblOrderItems);
            this.Controls.Add(this.pnlTimerBadge);
            this.Controls.Add(this.btnKitchenAction);
            this.Controls.Add(this.cmbChef);
            this.Controls.Add(this.label4);
            this.Controls.Add(this.lblWaiterName);
            this.Controls.Add(this.lblTableInfo);
            this.Controls.Add(this.lblOrderNumber);
            this.ForeColor = System.Drawing.Color.White;
            this.Name = "ucKitchenOrderCard";
            this.Size = new System.Drawing.Size(393, 293);
            this.pnlTimerBadge.ResumeLayout(false);
            this.pnlTimerBadge.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblOrderNumber;
        private System.Windows.Forms.Label lblTableInfo;
        private System.Windows.Forms.Label lblWaiterName;
        private System.Windows.Forms.Label label4;
        private Guna.UI2.WinForms.Guna2ComboBox cmbChef;
        private Guna.UI2.WinForms.Guna2Button btnKitchenAction;
        private Guna.UI2.WinForms.Guna2Panel pnlTimerBadge;
        private System.Windows.Forms.Label lblElapsedTime;
        private System.Windows.Forms.Label lblOrderItems;
    }
}
