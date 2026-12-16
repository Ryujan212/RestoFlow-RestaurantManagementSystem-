namespace RestoFlow
{
    partial class frmRefundModal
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
            this.lblRefundTitle = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.cmbRefundReason = new Guna.UI2.WinForms.Guna2ComboBox();
            this.lblExplanation = new System.Windows.Forms.Label();
            this.txtExplanation = new Guna.UI2.WinForms.Guna2TextBox();
            this.guna2Separator4 = new Guna.UI2.WinForms.Guna2Separator();
            this.txtOwnerPin = new Guna.UI2.WinForms.Guna2TextBox();
            this.lblOwnerPin = new System.Windows.Forms.Label();
            this.btnConfirmRefund = new Guna.UI2.WinForms.Guna2Button();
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
            // lblRefundTitle
            // 
            this.lblRefundTitle.AutoSize = true;
            this.lblRefundTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblRefundTitle.Font = new System.Drawing.Font("Segoe UI", 11F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblRefundTitle.Location = new System.Drawing.Point(99, 28);
            this.lblRefundTitle.Name = "lblRefundTitle";
            this.lblRefundTitle.Size = new System.Drawing.Size(76, 30);
            this.lblRefundTitle.TabIndex = 0;
            this.lblRefundTitle.Text = "label1";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(54, 122);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(205, 20);
            this.label1.TabIndex = 1;
            this.label1.Text = "Refund Reason (Required):";
            // 
            // cmbRefundReason
            // 
            this.cmbRefundReason.BackColor = System.Drawing.Color.Transparent;
            this.cmbRefundReason.BorderRadius = 10;
            this.cmbRefundReason.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.cmbRefundReason.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbRefundReason.FocusedColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbRefundReason.FocusedState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbRefundReason.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.cmbRefundReason.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(68)))), ((int)(((byte)(88)))), ((int)(((byte)(112)))));
            this.cmbRefundReason.ItemHeight = 30;
            this.cmbRefundReason.Location = new System.Drawing.Point(58, 154);
            this.cmbRefundReason.Name = "cmbRefundReason";
            this.cmbRefundReason.Size = new System.Drawing.Size(447, 36);
            this.cmbRefundReason.TabIndex = 34;
            // 
            // lblExplanation
            // 
            this.lblExplanation.AutoSize = true;
            this.lblExplanation.Location = new System.Drawing.Point(54, 206);
            this.lblExplanation.Name = "lblExplanation";
            this.lblExplanation.Size = new System.Drawing.Size(236, 20);
            this.lblExplanation.TabIndex = 35;
            this.lblExplanation.Text = "Explanation / Details (Required):";
            // 
            // txtExplanation
            // 
            this.txtExplanation.BorderRadius = 10;
            this.txtExplanation.Cursor = System.Windows.Forms.Cursors.IBeam;
            this.txtExplanation.DefaultText = "";
            this.txtExplanation.DisabledState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(208)))), ((int)(((byte)(208)))), ((int)(((byte)(208)))));
            this.txtExplanation.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(226)))), ((int)(((byte)(226)))), ((int)(((byte)(226)))));
            this.txtExplanation.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(138)))), ((int)(((byte)(138)))), ((int)(((byte)(138)))));
            this.txtExplanation.DisabledState.PlaceholderForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(138)))), ((int)(((byte)(138)))), ((int)(((byte)(138)))));
            this.txtExplanation.FocusedState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.txtExplanation.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.txtExplanation.HoverState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.txtExplanation.Location = new System.Drawing.Point(58, 240);
            this.txtExplanation.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtExplanation.Multiline = true;
            this.txtExplanation.Name = "txtExplanation";
            this.txtExplanation.PlaceholderForeColor = System.Drawing.Color.DimGray;
            this.txtExplanation.PlaceholderText = "";
            this.txtExplanation.SelectedText = "";
            this.txtExplanation.Size = new System.Drawing.Size(447, 211);
            this.txtExplanation.TabIndex = 36;
            // 
            // guna2Separator4
            // 
            this.guna2Separator4.FillColor = System.Drawing.Color.DimGray;
            this.guna2Separator4.FillThickness = 2;
            this.guna2Separator4.Location = new System.Drawing.Point(0, 74);
            this.guna2Separator4.Name = "guna2Separator4";
            this.guna2Separator4.Size = new System.Drawing.Size(568, 26);
            this.guna2Separator4.TabIndex = 62;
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
            this.txtOwnerPin.Location = new System.Drawing.Point(57, 497);
            this.txtOwnerPin.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtOwnerPin.Name = "txtOwnerPin";
            this.txtOwnerPin.PlaceholderForeColor = System.Drawing.Color.DimGray;
            this.txtOwnerPin.PlaceholderText = "";
            this.txtOwnerPin.SelectedText = "";
            this.txtOwnerPin.Size = new System.Drawing.Size(448, 36);
            this.txtOwnerPin.TabIndex = 64;
            // 
            // lblOwnerPin
            // 
            this.lblOwnerPin.AutoSize = true;
            this.lblOwnerPin.Font = new System.Drawing.Font("Segoe UI Semibold", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblOwnerPin.Location = new System.Drawing.Point(53, 466);
            this.lblOwnerPin.Name = "lblOwnerPin";
            this.lblOwnerPin.Size = new System.Drawing.Size(156, 25);
            this.lblOwnerPin.TabIndex = 63;
            this.lblOwnerPin.Text = "Store Owner PIN:";
            // 
            // btnConfirmRefund
            // 
            this.btnConfirmRefund.BackColor = System.Drawing.Color.Transparent;
            this.btnConfirmRefund.BorderRadius = 10;
            this.btnConfirmRefund.BorderThickness = 1;
            this.btnConfirmRefund.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnConfirmRefund.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnConfirmRefund.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnConfirmRefund.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnConfirmRefund.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(64)))), ((int)(((byte)(0)))));
            this.btnConfirmRefund.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnConfirmRefund.ForeColor = System.Drawing.Color.White;
            this.btnConfirmRefund.Location = new System.Drawing.Point(325, 560);
            this.btnConfirmRefund.Name = "btnConfirmRefund";
            this.btnConfirmRefund.Size = new System.Drawing.Size(180, 45);
            this.btnConfirmRefund.TabIndex = 66;
            this.btnConfirmRefund.Text = "Confirm Refund";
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
            this.btnCancel.Location = new System.Drawing.Point(182, 560);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(123, 45);
            this.btnCancel.TabIndex = 65;
            this.btnCancel.Text = "Cancel";
            // 
            // frmRefundModal
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(255)))), ((int)(((byte)(192)))));
            this.ClientSize = new System.Drawing.Size(569, 648);
            this.Controls.Add(this.btnConfirmRefund);
            this.Controls.Add(this.btnCancel);
            this.Controls.Add(this.txtOwnerPin);
            this.Controls.Add(this.lblOwnerPin);
            this.Controls.Add(this.guna2Separator4);
            this.Controls.Add(this.txtExplanation);
            this.Controls.Add(this.lblExplanation);
            this.Controls.Add(this.cmbRefundReason);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.lblRefundTitle);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Name = "frmRefundModal";
            this.Text = "frmRefundModal";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private Guna.UI2.WinForms.Guna2BorderlessForm guna2BorderlessForm1;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label lblRefundTitle;
        private System.Windows.Forms.Label lblExplanation;
        private Guna.UI2.WinForms.Guna2ComboBox cmbRefundReason;
        private Guna.UI2.WinForms.Guna2Separator guna2Separator4;
        private Guna.UI2.WinForms.Guna2TextBox txtExplanation;
        private Guna.UI2.WinForms.Guna2TextBox txtOwnerPin;
        private System.Windows.Forms.Label lblOwnerPin;
        private Guna.UI2.WinForms.Guna2Button btnConfirmRefund;
        private Guna.UI2.WinForms.Guna2Button btnCancel;
    }
}