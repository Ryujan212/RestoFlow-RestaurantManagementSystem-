namespace RestoFlow
{
    partial class Staff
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
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle2 = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle3 = new System.Windows.Forms.DataGridViewCellStyle();
            this.guna2Panel1 = new Guna.UI2.WinForms.Guna2Panel();
            this.dgvStaff = new Guna.UI2.WinForms.Guna2DataGridView();
            this.cmbRoleFilter = new Guna.UI2.WinForms.Guna2ComboBox();
            this.txtSearchStaff = new Guna.UI2.WinForms.Guna2TextBox();
            this.btnAddStaff = new Guna.UI2.WinForms.Guna2Button();
            this.pnlOnLeave = new Guna.UI2.WinForms.Guna2Panel();
            this.label11 = new System.Windows.Forms.Label();
            this.lblOnLeaveCount = new System.Windows.Forms.Label();
            this.label13 = new System.Windows.Forms.Label();
            this.pnlOffToday = new Guna.UI2.WinForms.Guna2Panel();
            this.label8 = new System.Windows.Forms.Label();
            this.lblOffTodayCount = new System.Windows.Forms.Label();
            this.label10 = new System.Windows.Forms.Label();
            this.pnlOnDuty = new Guna.UI2.WinForms.Guna2Panel();
            this.label5 = new System.Windows.Forms.Label();
            this.lblOnDutyCount = new System.Windows.Forms.Label();
            this.label7 = new System.Windows.Forms.Label();
            this.pnlTotalStaff = new Guna.UI2.WinForms.Guna2Panel();
            this.label4 = new System.Windows.Forms.Label();
            this.label3 = new System.Windows.Forms.Label();
            this.lblTotalStaff = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.guna2Panel1.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dgvStaff)).BeginInit();
            this.pnlOnLeave.SuspendLayout();
            this.pnlOffToday.SuspendLayout();
            this.pnlOnDuty.SuspendLayout();
            this.pnlTotalStaff.SuspendLayout();
            this.SuspendLayout();
            // 
            // guna2Panel1
            // 
            this.guna2Panel1.BackColor = System.Drawing.Color.Transparent;
            this.guna2Panel1.Controls.Add(this.dgvStaff);
            this.guna2Panel1.Controls.Add(this.cmbRoleFilter);
            this.guna2Panel1.Controls.Add(this.txtSearchStaff);
            this.guna2Panel1.Controls.Add(this.btnAddStaff);
            this.guna2Panel1.Controls.Add(this.pnlOnLeave);
            this.guna2Panel1.Controls.Add(this.pnlOffToday);
            this.guna2Panel1.Controls.Add(this.pnlOnDuty);
            this.guna2Panel1.Controls.Add(this.pnlTotalStaff);
            this.guna2Panel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.guna2Panel1.Location = new System.Drawing.Point(0, 0);
            this.guna2Panel1.Name = "guna2Panel1";
            this.guna2Panel1.Size = new System.Drawing.Size(1440, 990);
            this.guna2Panel1.TabIndex = 0;
            // 
            // dgvStaff
            // 
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.White;
            this.dgvStaff.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle1;
            dataGridViewCellStyle2.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(100)))), ((int)(((byte)(88)))), ((int)(((byte)(255)))));
            dataGridViewCellStyle2.Font = new System.Drawing.Font("Microsoft Sans Serif", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle2.ForeColor = System.Drawing.Color.White;
            dataGridViewCellStyle2.SelectionBackColor = System.Drawing.SystemColors.Highlight;
            dataGridViewCellStyle2.SelectionForeColor = System.Drawing.SystemColors.HighlightText;
            dataGridViewCellStyle2.WrapMode = System.Windows.Forms.DataGridViewTriState.True;
            this.dgvStaff.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle2;
            this.dgvStaff.ColumnHeadersHeight = 4;
            this.dgvStaff.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
            dataGridViewCellStyle3.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle3.BackColor = System.Drawing.Color.White;
            dataGridViewCellStyle3.Font = new System.Drawing.Font("Microsoft Sans Serif", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle3.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(71)))), ((int)(((byte)(69)))), ((int)(((byte)(94)))));
            dataGridViewCellStyle3.SelectionBackColor = System.Drawing.Color.FromArgb(((int)(((byte)(231)))), ((int)(((byte)(229)))), ((int)(((byte)(255)))));
            dataGridViewCellStyle3.SelectionForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(71)))), ((int)(((byte)(69)))), ((int)(((byte)(94)))));
            dataGridViewCellStyle3.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.dgvStaff.DefaultCellStyle = dataGridViewCellStyle3;
            this.dgvStaff.GridColor = System.Drawing.Color.FromArgb(((int)(((byte)(231)))), ((int)(((byte)(229)))), ((int)(((byte)(255)))));
            this.dgvStaff.Location = new System.Drawing.Point(11, 237);
            this.dgvStaff.Name = "dgvStaff";
            this.dgvStaff.RowHeadersVisible = false;
            this.dgvStaff.RowHeadersWidth = 62;
            this.dgvStaff.RowTemplate.Height = 28;
            this.dgvStaff.Size = new System.Drawing.Size(1416, 729);
            this.dgvStaff.TabIndex = 5;
            this.dgvStaff.ThemeStyle.AlternatingRowsStyle.BackColor = System.Drawing.Color.White;
            this.dgvStaff.ThemeStyle.HeaderStyle.Font = new System.Drawing.Font("Microsoft Sans Serif", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.dgvStaff.ThemeStyle.HeaderStyle.Height = 4;
            this.dgvStaff.ThemeStyle.RowsStyle.Font = new System.Drawing.Font("Microsoft Sans Serif", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.dgvStaff.ThemeStyle.RowsStyle.Height = 28;
            // 
            // cmbRoleFilter
            // 
            this.cmbRoleFilter.BackColor = System.Drawing.Color.Transparent;
            this.cmbRoleFilter.BorderRadius = 10;
            this.cmbRoleFilter.Cursor = System.Windows.Forms.Cursors.Hand;
            this.cmbRoleFilter.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.cmbRoleFilter.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cmbRoleFilter.FocusedColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbRoleFilter.FocusedState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.cmbRoleFilter.Font = new System.Drawing.Font("Segoe UI", 10F);
            this.cmbRoleFilter.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(68)))), ((int)(((byte)(88)))), ((int)(((byte)(112)))));
            this.cmbRoleFilter.ItemHeight = 30;
            this.cmbRoleFilter.Location = new System.Drawing.Point(991, 180);
            this.cmbRoleFilter.Name = "cmbRoleFilter";
            this.cmbRoleFilter.Size = new System.Drawing.Size(240, 36);
            this.cmbRoleFilter.TabIndex = 4;
            // 
            // txtSearchStaff
            // 
            this.txtSearchStaff.BorderRadius = 10;
            this.txtSearchStaff.Cursor = System.Windows.Forms.Cursors.IBeam;
            this.txtSearchStaff.DefaultText = "";
            this.txtSearchStaff.DisabledState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(208)))), ((int)(((byte)(208)))), ((int)(((byte)(208)))));
            this.txtSearchStaff.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(226)))), ((int)(((byte)(226)))), ((int)(((byte)(226)))));
            this.txtSearchStaff.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(138)))), ((int)(((byte)(138)))), ((int)(((byte)(138)))));
            this.txtSearchStaff.DisabledState.PlaceholderForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(138)))), ((int)(((byte)(138)))), ((int)(((byte)(138)))));
            this.txtSearchStaff.FocusedState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.txtSearchStaff.Font = new System.Drawing.Font("Segoe UI", 9F);
            this.txtSearchStaff.ForeColor = System.Drawing.Color.Black;
            this.txtSearchStaff.HoverState.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(94)))), ((int)(((byte)(148)))), ((int)(((byte)(255)))));
            this.txtSearchStaff.Location = new System.Drawing.Point(11, 180);
            this.txtSearchStaff.Margin = new System.Windows.Forms.Padding(4, 5, 4, 5);
            this.txtSearchStaff.Name = "txtSearchStaff";
            this.txtSearchStaff.PlaceholderForeColor = System.Drawing.Color.DimGray;
            this.txtSearchStaff.PlaceholderText = "🔍 Search staff by name or role...";
            this.txtSearchStaff.SelectedText = "";
            this.txtSearchStaff.Size = new System.Drawing.Size(960, 36);
            this.txtSearchStaff.TabIndex = 3;
            // 
            // btnAddStaff
            // 
            this.btnAddStaff.BackColor = System.Drawing.Color.Transparent;
            this.btnAddStaff.BorderRadius = 10;
            this.btnAddStaff.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAddStaff.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnAddStaff.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnAddStaff.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnAddStaff.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnAddStaff.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(115)))), ((int)(((byte)(22)))));
            this.btnAddStaff.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddStaff.ForeColor = System.Drawing.Color.White;
            this.btnAddStaff.Location = new System.Drawing.Point(1247, 180);
            this.btnAddStaff.Name = "btnAddStaff";
            this.btnAddStaff.Size = new System.Drawing.Size(180, 36);
            this.btnAddStaff.TabIndex = 2;
            this.btnAddStaff.Text = "+ Add Staff";
            // 
            // pnlOnLeave
            // 
            this.pnlOnLeave.BackColor = System.Drawing.Color.Transparent;
            this.pnlOnLeave.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(64)))), ((int)(((byte)(0)))));
            this.pnlOnLeave.BorderRadius = 16;
            this.pnlOnLeave.BorderThickness = 1;
            this.pnlOnLeave.Controls.Add(this.label11);
            this.pnlOnLeave.Controls.Add(this.lblOnLeaveCount);
            this.pnlOnLeave.Controls.Add(this.label13);
            this.pnlOnLeave.FillColor = System.Drawing.Color.WhiteSmoke;
            this.pnlOnLeave.Location = new System.Drawing.Point(1080, 18);
            this.pnlOnLeave.Name = "pnlOnLeave";
            this.pnlOnLeave.Size = new System.Drawing.Size(347, 140);
            this.pnlOnLeave.TabIndex = 1;
            // 
            // label11
            // 
            this.label11.AutoSize = true;
            this.label11.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label11.ForeColor = System.Drawing.Color.DimGray;
            this.label11.Location = new System.Drawing.Point(45, 96);
            this.label11.Name = "label11";
            this.label11.Size = new System.Drawing.Size(125, 21);
            this.label11.TabIndex = 5;
            this.label11.Text = "Approved leaves";
            // 
            // lblOnLeaveCount
            // 
            this.lblOnLeaveCount.AutoSize = true;
            this.lblOnLeaveCount.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblOnLeaveCount.Location = new System.Drawing.Point(43, 58);
            this.lblOnLeaveCount.Name = "lblOnLeaveCount";
            this.lblOnLeaveCount.Size = new System.Drawing.Size(28, 32);
            this.lblOnLeaveCount.TabIndex = 4;
            this.lblOnLeaveCount.Text = "0";
            // 
            // label13
            // 
            this.label13.AutoSize = true;
            this.label13.Font = new System.Drawing.Font("Segoe UI Semibold", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label13.Location = new System.Drawing.Point(45, 24);
            this.label13.Name = "label13";
            this.label13.Size = new System.Drawing.Size(73, 21);
            this.label13.TabIndex = 3;
            this.label13.Text = "On leave";
            // 
            // pnlOffToday
            // 
            this.pnlOffToday.BackColor = System.Drawing.Color.Transparent;
            this.pnlOffToday.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(0)))), ((int)(((byte)(192)))));
            this.pnlOffToday.BorderRadius = 16;
            this.pnlOffToday.BorderThickness = 1;
            this.pnlOffToday.Controls.Add(this.label8);
            this.pnlOffToday.Controls.Add(this.lblOffTodayCount);
            this.pnlOffToday.Controls.Add(this.label10);
            this.pnlOffToday.FillColor = System.Drawing.Color.WhiteSmoke;
            this.pnlOffToday.Location = new System.Drawing.Point(724, 18);
            this.pnlOffToday.Name = "pnlOffToday";
            this.pnlOffToday.Size = new System.Drawing.Size(347, 140);
            this.pnlOffToday.TabIndex = 1;
            // 
            // label8
            // 
            this.label8.AutoSize = true;
            this.label8.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label8.ForeColor = System.Drawing.Color.DimGray;
            this.label8.Location = new System.Drawing.Point(41, 96);
            this.label8.Name = "label8";
            this.label8.Size = new System.Drawing.Size(134, 21);
            this.label8.TabIndex = 5;
            this.label8.Text = "Scheduled day off";
            // 
            // lblOffTodayCount
            // 
            this.lblOffTodayCount.AutoSize = true;
            this.lblOffTodayCount.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblOffTodayCount.Location = new System.Drawing.Point(39, 58);
            this.lblOffTodayCount.Name = "lblOffTodayCount";
            this.lblOffTodayCount.Size = new System.Drawing.Size(28, 32);
            this.lblOffTodayCount.TabIndex = 4;
            this.lblOffTodayCount.Text = "0";
            // 
            // label10
            // 
            this.label10.AutoSize = true;
            this.label10.Font = new System.Drawing.Font("Segoe UI Semibold", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label10.Location = new System.Drawing.Point(41, 24);
            this.label10.Name = "label10";
            this.label10.Size = new System.Drawing.Size(80, 21);
            this.label10.TabIndex = 3;
            this.label10.Text = "Off today";
            // 
            // pnlOnDuty
            // 
            this.pnlOnDuty.BackColor = System.Drawing.Color.Transparent;
            this.pnlOnDuty.BorderColor = System.Drawing.Color.Green;
            this.pnlOnDuty.BorderRadius = 16;
            this.pnlOnDuty.BorderThickness = 1;
            this.pnlOnDuty.Controls.Add(this.label5);
            this.pnlOnDuty.Controls.Add(this.lblOnDutyCount);
            this.pnlOnDuty.Controls.Add(this.label7);
            this.pnlOnDuty.FillColor = System.Drawing.Color.WhiteSmoke;
            this.pnlOnDuty.Location = new System.Drawing.Point(367, 18);
            this.pnlOnDuty.Name = "pnlOnDuty";
            this.pnlOnDuty.Size = new System.Drawing.Size(347, 140);
            this.pnlOnDuty.TabIndex = 1;
            // 
            // label5
            // 
            this.label5.AutoSize = true;
            this.label5.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label5.ForeColor = System.Drawing.Color.DimGray;
            this.label5.Location = new System.Drawing.Point(39, 96);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(200, 21);
            this.label5.TabIndex = 5;
            this.label5.Text = "Morning and evening shifts";
            // 
            // lblOnDutyCount
            // 
            this.lblOnDutyCount.AutoSize = true;
            this.lblOnDutyCount.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblOnDutyCount.Location = new System.Drawing.Point(37, 58);
            this.lblOnDutyCount.Name = "lblOnDutyCount";
            this.lblOnDutyCount.Size = new System.Drawing.Size(28, 32);
            this.lblOnDutyCount.TabIndex = 4;
            this.lblOnDutyCount.Text = "0";
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Font = new System.Drawing.Font("Segoe UI Semibold", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label7.Location = new System.Drawing.Point(39, 24);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(103, 21);
            this.label7.TabIndex = 3;
            this.label7.Text = "On duty now";
            // 
            // pnlTotalStaff
            // 
            this.pnlTotalStaff.BackColor = System.Drawing.Color.Transparent;
            this.pnlTotalStaff.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(192)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.pnlTotalStaff.BorderRadius = 16;
            this.pnlTotalStaff.BorderThickness = 1;
            this.pnlTotalStaff.Controls.Add(this.label4);
            this.pnlTotalStaff.Controls.Add(this.label3);
            this.pnlTotalStaff.Controls.Add(this.lblTotalStaff);
            this.pnlTotalStaff.Controls.Add(this.label1);
            this.pnlTotalStaff.FillColor = System.Drawing.Color.WhiteSmoke;
            this.pnlTotalStaff.Location = new System.Drawing.Point(11, 18);
            this.pnlTotalStaff.Name = "pnlTotalStaff";
            this.pnlTotalStaff.Size = new System.Drawing.Size(347, 140);
            this.pnlTotalStaff.TabIndex = 0;
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = new System.Drawing.Font("Segoe UI", 20F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label4.ForeColor = System.Drawing.Color.Firebrick;
            this.label4.Location = new System.Drawing.Point(254, 36);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(78, 54);
            this.label4.TabIndex = 3;
            this.label4.Text = "👥";
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label3.ForeColor = System.Drawing.Color.DimGray;
            this.label3.Location = new System.Drawing.Point(24, 91);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(117, 21);
            this.label3.TabIndex = 2;
            this.label3.Text = "Across all shifts";
            // 
            // lblTotalStaff
            // 
            this.lblTotalStaff.AutoSize = true;
            this.lblTotalStaff.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTotalStaff.Location = new System.Drawing.Point(22, 53);
            this.lblTotalStaff.Name = "lblTotalStaff";
            this.lblTotalStaff.Size = new System.Drawing.Size(28, 32);
            this.lblTotalStaff.TabIndex = 1;
            this.lblTotalStaff.Text = "0";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Segoe UI Semibold", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(24, 19);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(82, 21);
            this.label1.TabIndex = 0;
            this.label1.Text = "Total staff";
            // 
            // Staff
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(224)))), ((int)(((byte)(192)))));
            this.Controls.Add(this.guna2Panel1);
            this.Name = "Staff";
            this.Size = new System.Drawing.Size(1440, 990);
            this.Load += new System.EventHandler(this.Staff_Load);
            this.guna2Panel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dgvStaff)).EndInit();
            this.pnlOnLeave.ResumeLayout(false);
            this.pnlOnLeave.PerformLayout();
            this.pnlOffToday.ResumeLayout(false);
            this.pnlOffToday.PerformLayout();
            this.pnlOnDuty.ResumeLayout(false);
            this.pnlOnDuty.PerformLayout();
            this.pnlTotalStaff.ResumeLayout(false);
            this.pnlTotalStaff.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private Guna.UI2.WinForms.Guna2Panel guna2Panel1;
        private Guna.UI2.WinForms.Guna2Panel pnlOnLeave;
        private Guna.UI2.WinForms.Guna2Panel pnlOffToday;
        private Guna.UI2.WinForms.Guna2Panel pnlOnDuty;
        private Guna.UI2.WinForms.Guna2Panel pnlTotalStaff;
        private System.Windows.Forms.Label label11;
        private System.Windows.Forms.Label lblOnLeaveCount;
        private System.Windows.Forms.Label label13;
        private System.Windows.Forms.Label label8;
        private System.Windows.Forms.Label lblOffTodayCount;
        private System.Windows.Forms.Label label10;
        private System.Windows.Forms.Label label5;
        private System.Windows.Forms.Label lblOnDutyCount;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label lblTotalStaff;
        private System.Windows.Forms.Label label1;
        private Guna.UI2.WinForms.Guna2Button btnAddStaff;
        private Guna.UI2.WinForms.Guna2ComboBox cmbRoleFilter;
        private Guna.UI2.WinForms.Guna2TextBox txtSearchStaff;
        private Guna.UI2.WinForms.Guna2DataGridView dgvStaff;
    }
}
