namespace RestoFlow
{
    partial class ucDashMiniTable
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
            this.pnlMiniCard = new Guna.UI2.WinForms.Guna2Panel();
            this.lblMiniTableNum = new System.Windows.Forms.Label();
            this.lblMiniTableSeats = new System.Windows.Forms.Label();
            this.pnlMiniCard.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlMiniCard
            // 
            this.pnlMiniCard.BackColor = System.Drawing.Color.Transparent;
            this.pnlMiniCard.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(187)))), ((int)(((byte)(247)))), ((int)(((byte)(208)))));
            this.pnlMiniCard.BorderRadius = 10;
            this.pnlMiniCard.BorderThickness = 1;
            this.pnlMiniCard.Controls.Add(this.lblMiniTableSeats);
            this.pnlMiniCard.Controls.Add(this.lblMiniTableNum);
            this.pnlMiniCard.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlMiniCard.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(253)))), ((int)(((byte)(244)))));
            this.pnlMiniCard.Location = new System.Drawing.Point(0, 0);
            this.pnlMiniCard.Name = "pnlMiniCard";
            this.pnlMiniCard.Size = new System.Drawing.Size(98, 56);
            this.pnlMiniCard.TabIndex = 0;
            // 
            // lblMiniTableNum
            // 
            this.lblMiniTableNum.AutoSize = true;
            this.lblMiniTableNum.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblMiniTableNum.ForeColor = System.Drawing.Color.ForestGreen;
            this.lblMiniTableNum.Location = new System.Drawing.Point(33, 10);
            this.lblMiniTableNum.Name = "lblMiniTableNum";
            this.lblMiniTableNum.Size = new System.Drawing.Size(28, 21);
            this.lblMiniTableNum.TabIndex = 0;
            this.lblMiniTableNum.Text = "T1";
            this.lblMiniTableNum.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // lblMiniTableSeats
            // 
            this.lblMiniTableSeats.AutoSize = true;
            this.lblMiniTableSeats.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblMiniTableSeats.ForeColor = System.Drawing.Color.Gray;
            this.lblMiniTableSeats.Location = new System.Drawing.Point(22, 31);
            this.lblMiniTableSeats.Name = "lblMiniTableSeats";
            this.lblMiniTableSeats.Size = new System.Drawing.Size(54, 19);
            this.lblMiniTableSeats.TabIndex = 1;
            this.lblMiniTableSeats.Text = "0 seats";
            this.lblMiniTableSeats.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // ucDashMiniTable
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.pnlMiniCard);
            this.Name = "ucDashMiniTable";
            this.Size = new System.Drawing.Size(98, 56);
            this.pnlMiniCard.ResumeLayout(false);
            this.pnlMiniCard.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private Guna.UI2.WinForms.Guna2Panel pnlMiniCard;
        private System.Windows.Forms.Label lblMiniTableNum;
        private System.Windows.Forms.Label lblMiniTableSeats;
    }
}
