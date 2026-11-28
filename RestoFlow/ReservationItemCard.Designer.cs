namespace RestoFlow
{
    partial class ReservationItemCard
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
            this.guna2Panel1 = new Guna.UI2.WinForms.Guna2Panel();
            this.btnCancelRes = new Guna.UI2.WinForms.Guna2Button();
            this.pnlStatusBadg = new Guna.UI2.WinForms.Guna2Panel();
            this.lblStatusBadge = new System.Windows.Forms.Label();
            this.lblResGuestsCount = new System.Windows.Forms.Label();
            this.lblResGuest = new System.Windows.Forms.Label();
            this.lblResTable = new System.Windows.Forms.Label();
            this.lblResTime = new System.Windows.Forms.Label();
            this.guna2Panel1.SuspendLayout();
            this.pnlStatusBadg.SuspendLayout();
            this.SuspendLayout();
            // 
            // guna2Panel1
            // 
            this.guna2Panel1.BackColor = System.Drawing.Color.WhiteSmoke;
            this.guna2Panel1.Controls.Add(this.btnCancelRes);
            this.guna2Panel1.Controls.Add(this.pnlStatusBadg);
            this.guna2Panel1.Controls.Add(this.lblResGuestsCount);
            this.guna2Panel1.Controls.Add(this.lblResGuest);
            this.guna2Panel1.Controls.Add(this.lblResTable);
            this.guna2Panel1.Controls.Add(this.lblResTime);
            this.guna2Panel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.guna2Panel1.Location = new System.Drawing.Point(0, 0);
            this.guna2Panel1.Name = "guna2Panel1";
            this.guna2Panel1.Size = new System.Drawing.Size(384, 71);
            this.guna2Panel1.TabIndex = 0;
            // 
            // btnCancelRes
            // 
            this.btnCancelRes.BackColor = System.Drawing.Color.Transparent;
            this.btnCancelRes.BorderRadius = 8;
            this.btnCancelRes.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnCancelRes.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnCancelRes.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnCancelRes.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnCancelRes.FillColor = System.Drawing.Color.Gainsboro;
            this.btnCancelRes.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.btnCancelRes.ForeColor = System.Drawing.Color.Black;
            this.btnCancelRes.Location = new System.Drawing.Point(324, 21);
            this.btnCancelRes.Name = "btnCancelRes";
            this.btnCancelRes.Size = new System.Drawing.Size(37, 35);
            this.btnCancelRes.TabIndex = 5;
            this.btnCancelRes.Text = "X";
            // 
            // pnlStatusBadg
            // 
            this.pnlStatusBadg.BackColor = System.Drawing.Color.Transparent;
            this.pnlStatusBadg.BorderRadius = 11;
            this.pnlStatusBadg.Controls.Add(this.lblStatusBadge);
            this.pnlStatusBadg.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(240)))), ((int)(((byte)(253)))), ((int)(((byte)(244)))));
            this.pnlStatusBadg.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(163)))), ((int)(((byte)(74)))));
            this.pnlStatusBadg.Location = new System.Drawing.Point(210, 21);
            this.pnlStatusBadg.Name = "pnlStatusBadg";
            this.pnlStatusBadg.Size = new System.Drawing.Size(105, 37);
            this.pnlStatusBadg.TabIndex = 4;
            // 
            // lblStatusBadge
            // 
            this.lblStatusBadge.AutoSize = true;
            this.lblStatusBadge.BackColor = System.Drawing.Color.Transparent;
            this.lblStatusBadge.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStatusBadge.Location = new System.Drawing.Point(12, 8);
            this.lblStatusBadge.Name = "lblStatusBadge";
            this.lblStatusBadge.Size = new System.Drawing.Size(80, 19);
            this.lblStatusBadge.TabIndex = 0;
            this.lblStatusBadge.Text = "Confirmed";
            // 
            // lblResGuestsCount
            // 
            this.lblResGuestsCount.AutoSize = true;
            this.lblResGuestsCount.BackColor = System.Drawing.Color.Transparent;
            this.lblResGuestsCount.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblResGuestsCount.ForeColor = System.Drawing.Color.DimGray;
            this.lblResGuestsCount.Location = new System.Drawing.Point(116, 39);
            this.lblResGuestsCount.Name = "lblResGuestsCount";
            this.lblResGuestsCount.Size = new System.Drawing.Size(61, 19);
            this.lblResGuestsCount.TabIndex = 3;
            this.lblResGuestsCount.Text = "0 guests";
            // 
            // lblResGuest
            // 
            this.lblResGuest.AutoSize = true;
            this.lblResGuest.BackColor = System.Drawing.Color.Transparent;
            this.lblResGuest.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblResGuest.Location = new System.Drawing.Point(116, 12);
            this.lblResGuest.Name = "lblResGuest";
            this.lblResGuest.Size = new System.Drawing.Size(53, 21);
            this.lblResGuest.TabIndex = 2;
            this.lblResGuest.Text = "Guest";
            // 
            // lblResTable
            // 
            this.lblResTable.AutoSize = true;
            this.lblResTable.BackColor = System.Drawing.Color.Transparent;
            this.lblResTable.Font = new System.Drawing.Font("Segoe UI", 7F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblResTable.ForeColor = System.Drawing.Color.DimGray;
            this.lblResTable.Location = new System.Drawing.Point(11, 39);
            this.lblResTable.Name = "lblResTable";
            this.lblResTable.Size = new System.Drawing.Size(51, 19);
            this.lblResTable.TabIndex = 1;
            this.lblResTable.Text = "Table 1";
            // 
            // lblResTime
            // 
            this.lblResTime.AutoSize = true;
            this.lblResTime.BackColor = System.Drawing.Color.Transparent;
            this.lblResTime.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblResTime.Location = new System.Drawing.Point(11, 12);
            this.lblResTime.Name = "lblResTime";
            this.lblResTime.Size = new System.Drawing.Size(70, 21);
            this.lblResTime.TabIndex = 0;
            this.lblResTime.Text = "7:30 PM";
            // 
            // ReservationItemCard
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.Controls.Add(this.guna2Panel1);
            this.Name = "ReservationItemCard";
            this.Size = new System.Drawing.Size(384, 71);
            this.guna2Panel1.ResumeLayout(false);
            this.guna2Panel1.PerformLayout();
            this.pnlStatusBadg.ResumeLayout(false);
            this.pnlStatusBadg.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private Guna.UI2.WinForms.Guna2Panel guna2Panel1;
        private System.Windows.Forms.Label lblResGuestsCount;
        private System.Windows.Forms.Label lblResGuest;
        private System.Windows.Forms.Label lblResTable;
        private System.Windows.Forms.Label lblResTime;
        private Guna.UI2.WinForms.Guna2Panel pnlStatusBadg;
        private System.Windows.Forms.Label lblStatusBadge;
        private Guna.UI2.WinForms.Guna2Button btnCancelRes;
    }
}
