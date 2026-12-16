namespace RestoFlow
{
    partial class frmOwnerPinModal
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
            this.lblPinTitle = new System.Windows.Forms.Label();
            this.txtOwnerPin = new Guna.UI2.WinForms.Guna2TextBox();
            this.lblPinSubtitle = new System.Windows.Forms.Label();
            this.btnConfirmPin = new Guna.UI2.WinForms.Guna2Button();
            this.btnCancel = new Guna.UI2.WinForms.Guna2Button();
            this.SuspendLayout();
            // 
            // guna2BorderlessForm1
            // 
            this.guna2BorderlessForm1.BorderRadius = 20;
            this.guna2BorderlessForm1.ContainerControl = this;
            this.guna2BorderlessForm1.DockIndicatorTransparencyValue = 0.6D;
            this.guna2BorderlessForm1.TransparentWhileDrag = true;
            // 
            // lblPinTitle
            // 
            this.lblPinTitle.AutoSize = true;
            this.lblPinTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblPinTitle.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblPinTitle.Location = new System.Drawing.Point(38, 36);
            this.lblPinTitle.Name = "lblPinTitle";
            this.lblPinTitle.Size = new System.Drawing.Size(290, 30);
            this.lblPinTitle.TabIndex = 0;
            this.lblPinTitle.Text = "Store Owner Authorization";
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
            this.txtOwnerPin.Location = new System.Drawing.Point(43, 146);
            this.txtOwnerPin.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtOwnerPin.Name = "txtOwnerPin";
            this.txtOwnerPin.PlaceholderForeColor = System.Drawing.Color.DimGray;
            this.txtOwnerPin.PlaceholderText = "";
            this.txtOwnerPin.SelectedText = "";
            this.txtOwnerPin.Size = new System.Drawing.Size(418, 36);
            this.txtOwnerPin.TabIndex = 37;
            // 
            // lblPinSubtitle
            // 
            this.lblPinSubtitle.AutoSize = true;
            this.lblPinSubtitle.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblPinSubtitle.Location = new System.Drawing.Point(38, 99);
            this.lblPinSubtitle.Name = "lblPinSubtitle";
            this.lblPinSubtitle.Size = new System.Drawing.Size(423, 25);
            this.lblPinSubtitle.TabIndex = 36;
            this.lblPinSubtitle.Text = "Enter 4-digit Owner PIN to delete selected items:";
            // 
            // btnConfirmPin
            // 
            this.btnConfirmPin.BackColor = System.Drawing.Color.Transparent;
            this.btnConfirmPin.BorderRadius = 10;
            this.btnConfirmPin.BorderThickness = 1;
            this.btnConfirmPin.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnConfirmPin.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnConfirmPin.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnConfirmPin.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnConfirmPin.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(64)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.btnConfirmPin.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnConfirmPin.ForeColor = System.Drawing.Color.White;
            this.btnConfirmPin.Location = new System.Drawing.Point(293, 216);
            this.btnConfirmPin.Name = "btnConfirmPin";
            this.btnConfirmPin.Size = new System.Drawing.Size(168, 45);
            this.btnConfirmPin.TabIndex = 42;
            this.btnConfirmPin.Text = "Confirm Delete";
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
            this.btnCancel.Location = new System.Drawing.Point(138, 216);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(123, 45);
            this.btnCancel.TabIndex = 41;
            this.btnCancel.Text = "Cancel";
            // 
            // frmOwnerPinModal
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(255)))), ((int)(((byte)(192)))));
            this.ClientSize = new System.Drawing.Size(511, 328);
            this.Controls.Add(this.btnConfirmPin);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.txtOwnerPin);
            this.Controls.Add(this.lblPinSubtitle);
            this.Controls.Add(this.lblPinTitle);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "frmOwnerPinModal";
            this.Text = "frmOwnerPinModal";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Guna.UI2.WinForms.Guna2BorderlessForm guna2BorderlessForm1;
        private System.Windows.Forms.Label lblPinTitle;
        private Guna.UI2.WinForms.Guna2TextBox txtOwnerPin;
        private System.Windows.Forms.Label lblPinSubtitle;
        private Guna.UI2.WinForms.Guna2Button btnConfirmPin;
        private Guna.UI2.WinForms.Guna2Button btnCancel;
    }
}