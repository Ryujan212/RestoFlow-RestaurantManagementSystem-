namespace RestoFlow
{
    partial class frmVoidItemModal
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

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.guna2BorderlessForm1 = new Guna.UI2.WinForms.Guna2BorderlessForm(this.components);
            this.lblVoidTitle = new System.Windows.Forms.Label();
            this.lblVoidReason = new System.Windows.Forms.Label();
            this.cmbVoidReason = new Guna.UI2.WinForms.Guna2ComboBox();
            this.lblOwnerPin = new System.Windows.Forms.Label();
            this.txtOwnerPin = new Guna.UI2.WinForms.Guna2TextBox();
            this.btnConfirmVoid = new Guna.UI2.WinForms.Guna2Button();
            this.btnCancel = new Guna.UI2.WinForms.Guna2Button();
            this.guna2Separator4 = new Guna.UI2.WinForms.Guna2Separator();
            this.SuspendLayout();
            // 
            // guna2BorderlessForm1
            // 
            this.guna2BorderlessForm1.BorderRadius = 20;
            this.guna2BorderlessForm1.ContainerControl = this;
            this.guna2BorderlessForm1.DockIndicatorTransparencyValue = 0.6D;
            this.guna2BorderlessForm1.TransparentWhileDrag = true;
            // 
            // lblVoidTitle
            // 
            this.lblVoidTitle.AutoSize = true;
            this.lblVoidTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblVoidTitle.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblVoidTitle.Location = new System.Drawing.Point(110, 24);
            this.lblVoidTitle.Name = "lblVoidTitle";
            this.lblVoidTitle.Size = new System.Drawing.Size(76, 30);
            this.lblVoidTitle.TabIndex = 0;
            this.lblVoidTitle.Text = "label1";
            // 
            // lblVoidReason
            // 
            this.lblVoidReason.AutoSize = true;
            this.lblVoidReason.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblVoidReason.Location = new System.Drawing.Point(56, 113);
            this.lblVoidReason.Name = "lblVoidReason";
            this.lblVoidReason.Size = new System.Drawing.Size(119, 25);
            this.lblVoidReason.TabIndex = 1;
            this.lblVoidReason.Text = "Void Reason:";
            // 
            // cmbVoidReason
            // 
            this.cmbVoidReason.BackColor = System.Drawing.Color.Transparent;
            this.cmbVoidReason.BorderRadius = 10;
            this.cmbVoidReason.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.cmbVoidReason.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbVoidReason.FocusedColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbVoidReason.FocusedState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbVoidReason.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.cmbVoidReason.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(68)))), ((int)(((byte)(88)))), ((int)(((byte)(112)))));
            this.cmbVoidReason.ItemHeight = 30;
            this.cmbVoidReason.Location = new System.Drawing.Point(60, 147);
            this.cmbVoidReason.Name = "cmbVoidReason";
            this.cmbVoidReason.Size = new System.Drawing.Size(378, 36);
            this.cmbVoidReason.TabIndex = 33;
            // 
            // lblOwnerPin
            // 
            this.lblOwnerPin.AutoSize = true;
            this.lblOwnerPin.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblOwnerPin.Location = new System.Drawing.Point(56, 203);
            this.lblOwnerPin.Name = "lblOwnerPin";
            this.lblOwnerPin.Size = new System.Drawing.Size(156, 25);
            this.lblOwnerPin.TabIndex = 34;
            this.lblOwnerPin.Text = "Store Owner PIN:";
            // 
            // txtOwnerPin
            // 
            this.txtOwnerPin.BorderRadius = 10;
            this.txtOwnerPin.Cursor = System.Windows.Forms.Cursors.IBeam;
            this.txtOwnerPin.DefaultText = "";
            this.txtOwnerPin.DisabledState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(208)))), ((int)(((byte)(208)))), ((int)(((byte)(208)))));
            this.txtOwnerPin.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(226)))), ((int)(((byte)(226)))), ((int)(((byte)(226)))));
            this.txtOwnerPin.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(138)))), ((int)(((byte)(138)))), ((int)(((byte)(138)))));
            this.txtOwnerPin.DisabledState.PlaceholderForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(138)))), ((int)(((byte)(138)))), ((int)(((byte)(138)))));
            this.txtOwnerPin.FocusedState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.txtOwnerPin.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.txtOwnerPin.HoverState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.txtOwnerPin.Location = new System.Drawing.Point(60, 234);
            this.txtOwnerPin.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtOwnerPin.Name = "txtOwnerPin";
            this.txtOwnerPin.PlaceholderForeColor = System.Drawing.Color.DimGray;
            this.txtOwnerPin.PlaceholderText = "";
            this.txtOwnerPin.SelectedText = "";
            this.txtOwnerPin.Size = new System.Drawing.Size(378, 36);
            this.txtOwnerPin.TabIndex = 35;
            // 
            // btnConfirmVoid
            // 
            this.btnConfirmVoid.BackColor = System.Drawing.Color.Transparent;
            this.btnConfirmVoid.BorderRadius = 10;
            this.btnConfirmVoid.BorderThickness = 1;
            this.btnConfirmVoid.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnConfirmVoid.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnConfirmVoid.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnConfirmVoid.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnConfirmVoid.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.btnConfirmVoid.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnConfirmVoid.ForeColor = System.Drawing.Color.White;
            this.btnConfirmVoid.Location = new System.Drawing.Point(270, 311);
            this.btnConfirmVoid.Name = "btnConfirmVoid";
            this.btnConfirmVoid.Size = new System.Drawing.Size(168, 45);
            this.btnConfirmVoid.TabIndex = 40;
            this.btnConfirmVoid.Text = "Void Item";
            // 
            // btnCancel
            // 
            this.btnCancel.BackColor = System.Drawing.Color.Transparent;
            this.btnCancel.BorderRadius = 10;
            this.btnCancel.BorderThickness = 1;
            this.btnCancel.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnCancel.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnCancel.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnCancel.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnCancel.FillColor = System.Drawing.Color.White;
            this.btnCancel.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.btnCancel.ForeColor = System.Drawing.Color.Black;
            this.btnCancel.Location = new System.Drawing.Point(115, 311);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(123, 45);
            this.btnCancel.TabIndex = 39;
            this.btnCancel.Text = "Cancel";
            // 
            // guna2Separator4
            // 
            this.guna2Separator4.FillColor = System.Drawing.Color.DimGray;
            this.guna2Separator4.FillThickness = 2;
            this.guna2Separator4.Location = new System.Drawing.Point(-1, 69);
            this.guna2Separator4.Name = "guna2Separator4";
            this.guna2Separator4.Size = new System.Drawing.Size(499, 26);
            this.guna2Separator4.TabIndex = 63;
            // 
            // frmVoidItemModal
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(255)))), ((int)(((byte)(192)))));
            this.ClientSize = new System.Drawing.Size(497, 398);
            this.Controls.Add(this.guna2Separator4);
            this.Controls.Add(this.btnConfirmVoid);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.txtOwnerPin);
            this.Controls.Add(this.lblOwnerPin);
            this.Controls.Add(this.cmbVoidReason);
            this.Controls.Add(this.lblVoidReason);
            this.Controls.Add(this.lblVoidTitle);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "frmVoidItemModal";
            this.Text = "frmVoidItemModal";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Guna.UI2.WinForms.Guna2BorderlessForm guna2BorderlessForm1;
        private System.Windows.Forms.Label lblVoidReason;
        private System.Windows.Forms.Label lblVoidTitle;
        private Guna.UI2.WinForms.Guna2ComboBox cmbVoidReason;
        private System.Windows.Forms.Label lblOwnerPin;
        private Guna.UI2.WinForms.Guna2TextBox txtOwnerPin;
        private Guna.UI2.WinForms.Guna2Button btnConfirmVoid;
        private Guna.UI2.WinForms.Guna2Button btnCancel;
        private Guna.UI2.WinForms.Guna2Separator guna2Separator4;
    }
}