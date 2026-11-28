namespace RestoFlow
{
    partial class ucCategoryProgressBar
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
            this.lblCatName = new System.Windows.Forms.Label();
            this.lblCatPercent = new System.Windows.Forms.Label();
            this.pbCatProgress = new Guna.UI2.WinForms.Guna2ProgressBar();
            this.SuspendLayout();
            // 
            // lblCatName
            // 
            this.lblCatName.AutoSize = true;
            this.lblCatName.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCatName.Location = new System.Drawing.Point(0, 2);
            this.lblCatName.Name = "lblCatName";
            this.lblCatName.Size = new System.Drawing.Size(72, 19);
            this.lblCatName.TabIndex = 0;
            this.lblCatName.Text = "Breakfast";
            // 
            // lblCatPercent
            // 
            this.lblCatPercent.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblCatPercent.AutoSize = true;
            this.lblCatPercent.Font = new System.Drawing.Font("Segoe UI Semibold", 7F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCatPercent.ForeColor = System.Drawing.Color.DimGray;
            this.lblCatPercent.Location = new System.Drawing.Point(341, 3);
            this.lblCatPercent.Name = "lblCatPercent";
            this.lblCatPercent.Size = new System.Drawing.Size(29, 19);
            this.lblCatPercent.TabIndex = 1;
            this.lblCatPercent.Text = "0%";
            // 
            // pbCatProgress
            // 
            this.pbCatProgress.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.pbCatProgress.BackColor = System.Drawing.Color.Transparent;
            this.pbCatProgress.BorderRadius = 4;
            this.pbCatProgress.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(243)))), ((int)(((byte)(244)))), ((int)(((byte)(246)))));
            this.pbCatProgress.Location = new System.Drawing.Point(0, 24);
            this.pbCatProgress.Name = "pbCatProgress";
            this.pbCatProgress.ProgressColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(115)))), ((int)(((byte)(22)))));
            this.pbCatProgress.ProgressColor2 = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(115)))), ((int)(((byte)(22)))));
            this.pbCatProgress.Size = new System.Drawing.Size(370, 8);
            this.pbCatProgress.TabIndex = 2;
            this.pbCatProgress.Text = "guna2ProgressBar1";
            this.pbCatProgress.TextRenderingHint = System.Drawing.Text.TextRenderingHint.SystemDefault;
            // 
            // ucCategoryProgressBar
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.pbCatProgress);
            this.Controls.Add(this.lblCatPercent);
            this.Controls.Add(this.lblCatName);
            this.Name = "ucCategoryProgressBar";
            this.Size = new System.Drawing.Size(375, 42);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Label lblCatName;
        private System.Windows.Forms.Label lblCatPercent;
        private Guna.UI2.WinForms.Guna2ProgressBar pbCatProgress;
    }
}
