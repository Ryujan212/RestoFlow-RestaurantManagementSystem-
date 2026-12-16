namespace RestoFlow
{
    partial class TableManagement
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
            this.panel1 = new System.Windows.Forms.Panel();
            this.btnEditFloorPlan = new Guna.UI2.WinForms.Guna2Button();
            this.btnDoneEditing = new Guna.UI2.WinForms.Guna2Button();
            this.btnCleaning = new Guna.UI2.WinForms.Guna2Button();
            this.btnAvailable = new Guna.UI2.WinForms.Guna2Button();
            this.btnOccupied = new Guna.UI2.WinForms.Guna2Button();
            this.btnReserved = new Guna.UI2.WinForms.Guna2Button();
            this.btnAddTable = new Guna.UI2.WinForms.Guna2Button();
            this.btnAllTables = new Guna.UI2.WinForms.Guna2Button();
            this.label2 = new System.Windows.Forms.Label();
            this.flpReservations = new System.Windows.Forms.FlowLayoutPanel();
            this.btnReservation = new Guna.UI2.WinForms.Guna2Button();
            this.lblDiningSummary = new System.Windows.Forms.Label();
            this.label1 = new System.Windows.Forms.Label();
            this.flpTableContainer = new System.Windows.Forms.FlowLayoutPanel();
            this.panel1.SuspendLayout();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.AutoScroll = true;
            this.panel1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(224)))), ((int)(((byte)(192)))));
            this.panel1.Controls.Add(this.btnEditFloorPlan);
            this.panel1.Controls.Add(this.btnDoneEditing);
            this.panel1.Controls.Add(this.btnCleaning);
            this.panel1.Controls.Add(this.btnAvailable);
            this.panel1.Controls.Add(this.btnOccupied);
            this.panel1.Controls.Add(this.btnReserved);
            this.panel1.Controls.Add(this.btnAddTable);
            this.panel1.Controls.Add(this.btnAllTables);
            this.panel1.Controls.Add(this.label2);
            this.panel1.Controls.Add(this.flpReservations);
            this.panel1.Controls.Add(this.btnReservation);
            this.panel1.Controls.Add(this.lblDiningSummary);
            this.panel1.Controls.Add(this.label1);
            this.panel1.Controls.Add(this.flpTableContainer);
            this.panel1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panel1.Location = new System.Drawing.Point(0, 0);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(1440, 990);
            this.panel1.TabIndex = 0;
            this.panel1.Paint += new System.Windows.Forms.PaintEventHandler(this.panel1_Paint);
            // 
            // btnEditFloorPlan
            // 
            this.btnEditFloorPlan.BorderColor = System.Drawing.Color.LightGray;
            this.btnEditFloorPlan.BorderRadius = 10;
            this.btnEditFloorPlan.BorderThickness = 1;
            this.btnEditFloorPlan.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnEditFloorPlan.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnEditFloorPlan.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnEditFloorPlan.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnEditFloorPlan.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnEditFloorPlan.FillColor = System.Drawing.Color.White;
            this.btnEditFloorPlan.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnEditFloorPlan.ForeColor = System.Drawing.Color.Black;
            this.btnEditFloorPlan.Location = new System.Drawing.Point(802, 146);
            this.btnEditFloorPlan.Name = "btnEditFloorPlan";
            this.btnEditFloorPlan.Size = new System.Drawing.Size(190, 45);
            this.btnEditFloorPlan.TabIndex = 25;
            this.btnEditFloorPlan.Text = "✎ Edit floor plan";
            // 
            // btnDoneEditing
            // 
            this.btnDoneEditing.BorderRadius = 10;
            this.btnDoneEditing.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnDoneEditing.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnDoneEditing.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnDoneEditing.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnDoneEditing.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnDoneEditing.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(249)))), ((int)(((byte)(115)))), ((int)(((byte)(22)))));
            this.btnDoneEditing.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDoneEditing.ForeColor = System.Drawing.Color.White;
            this.btnDoneEditing.Location = new System.Drawing.Point(802, 146);
            this.btnDoneEditing.Name = "btnDoneEditing";
            this.btnDoneEditing.Size = new System.Drawing.Size(190, 45);
            this.btnDoneEditing.TabIndex = 24;
            this.btnDoneEditing.Text = "✓ Done editing";
            this.btnDoneEditing.Visible = false;
            // 
            // btnCleaning
            // 
            this.btnCleaning.BackColor = System.Drawing.Color.Transparent;
            this.btnCleaning.BorderColor = System.Drawing.Color.Gainsboro;
            this.btnCleaning.BorderRadius = 16;
            this.btnCleaning.BorderThickness = 1;
            this.btnCleaning.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnCleaning.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnCleaning.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnCleaning.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnCleaning.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnCleaning.FillColor = System.Drawing.Color.White;
            this.btnCleaning.Font = new System.Drawing.Font("Segoe UI", 6F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCleaning.ForeColor = System.Drawing.Color.DimGray;
            this.btnCleaning.Location = new System.Drawing.Point(524, 26);
            this.btnCleaning.Name = "btnCleaning";
            this.btnCleaning.Size = new System.Drawing.Size(121, 35);
            this.btnCleaning.TabIndex = 23;
            this.btnCleaning.Text = "Cleaning . 0";
            // 
            // btnAvailable
            // 
            this.btnAvailable.BackColor = System.Drawing.Color.Transparent;
            this.btnAvailable.BorderColor = System.Drawing.Color.Gainsboro;
            this.btnAvailable.BorderRadius = 16;
            this.btnAvailable.BorderThickness = 1;
            this.btnAvailable.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAvailable.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnAvailable.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnAvailable.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnAvailable.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnAvailable.FillColor = System.Drawing.Color.White;
            this.btnAvailable.Font = new System.Drawing.Font("Segoe UI", 6F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAvailable.ForeColor = System.Drawing.Color.DimGray;
            this.btnAvailable.Location = new System.Drawing.Point(141, 26);
            this.btnAvailable.Name = "btnAvailable";
            this.btnAvailable.Size = new System.Drawing.Size(121, 35);
            this.btnAvailable.TabIndex = 8;
            this.btnAvailable.Text = "Available . 0";
            // 
            // btnOccupied
            // 
            this.btnOccupied.BackColor = System.Drawing.Color.Transparent;
            this.btnOccupied.BorderColor = System.Drawing.Color.Gainsboro;
            this.btnOccupied.BorderRadius = 16;
            this.btnOccupied.BorderThickness = 1;
            this.btnOccupied.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnOccupied.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnOccupied.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnOccupied.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnOccupied.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnOccupied.FillColor = System.Drawing.Color.White;
            this.btnOccupied.Font = new System.Drawing.Font("Segoe UI", 6F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnOccupied.ForeColor = System.Drawing.Color.DimGray;
            this.btnOccupied.Location = new System.Drawing.Point(270, 26);
            this.btnOccupied.Name = "btnOccupied";
            this.btnOccupied.Size = new System.Drawing.Size(121, 35);
            this.btnOccupied.TabIndex = 9;
            this.btnOccupied.Text = "Occupied . 0";
            // 
            // btnReserved
            // 
            this.btnReserved.BackColor = System.Drawing.Color.Transparent;
            this.btnReserved.BorderColor = System.Drawing.Color.Gainsboro;
            this.btnReserved.BorderRadius = 16;
            this.btnReserved.BorderThickness = 1;
            this.btnReserved.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReserved.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnReserved.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnReserved.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnReserved.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnReserved.FillColor = System.Drawing.Color.White;
            this.btnReserved.Font = new System.Drawing.Font("Segoe UI", 6F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnReserved.ForeColor = System.Drawing.Color.DimGray;
            this.btnReserved.Location = new System.Drawing.Point(397, 26);
            this.btnReserved.Name = "btnReserved";
            this.btnReserved.Size = new System.Drawing.Size(121, 35);
            this.btnReserved.TabIndex = 10;
            this.btnReserved.Text = "Reserved . 0";
            // 
            // btnAddTable
            // 
            this.btnAddTable.BorderRadius = 10;
            this.btnAddTable.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAddTable.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnAddTable.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnAddTable.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnAddTable.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnAddTable.FillColor = System.Drawing.Color.White;
            this.btnAddTable.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddTable.ForeColor = System.Drawing.Color.Black;
            this.btnAddTable.Location = new System.Drawing.Point(628, 146);
            this.btnAddTable.Name = "btnAddTable";
            this.btnAddTable.Size = new System.Drawing.Size(154, 45);
            this.btnAddTable.TabIndex = 22;
            this.btnAddTable.Text = "+ Add Table";
            this.btnAddTable.Visible = false;
            this.btnAddTable.Click += new System.EventHandler(this.btnAddTable_Click);
            // 
            // btnAllTables
            // 
            this.btnAllTables.BackColor = System.Drawing.Color.Transparent;
            this.btnAllTables.BorderColor = System.Drawing.Color.Gainsboro;
            this.btnAllTables.BorderRadius = 16;
            this.btnAllTables.BorderThickness = 1;
            this.btnAllTables.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAllTables.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnAllTables.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnAllTables.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnAllTables.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnAllTables.FillColor = System.Drawing.Color.White;
            this.btnAllTables.Font = new System.Drawing.Font("Segoe UI", 6F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAllTables.ForeColor = System.Drawing.Color.DimGray;
            this.btnAllTables.Location = new System.Drawing.Point(14, 26);
            this.btnAllTables.Name = "btnAllTables";
            this.btnAllTables.Size = new System.Drawing.Size(121, 35);
            this.btnAllTables.TabIndex = 7;
            this.btnAllTables.Text = "All Tables . 0";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.Location = new System.Drawing.Point(1023, 110);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(173, 20);
            this.label2.TabIndex = 22;
            this.label2.Text = "Today\'s reservations";
            // 
            // flpReservations
            // 
            this.flpReservations.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(192)))), ((int)(((byte)(128)))));
            this.flpReservations.Location = new System.Drawing.Point(1027, 146);
            this.flpReservations.Name = "flpReservations";
            this.flpReservations.Size = new System.Drawing.Size(396, 825);
            this.flpReservations.TabIndex = 21;
            // 
            // btnReservation
            // 
            this.btnReservation.BorderColor = System.Drawing.Color.LightGray;
            this.btnReservation.BorderRadius = 10;
            this.btnReservation.BorderThickness = 1;
            this.btnReservation.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReservation.DisabledState.BorderColor = System.Drawing.Color.DarkGray;
            this.btnReservation.DisabledState.CustomBorderColor = System.Drawing.Color.DarkGray;
            this.btnReservation.DisabledState.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(169)))), ((int)(((byte)(169)))), ((int)(((byte)(169)))));
            this.btnReservation.DisabledState.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(141)))), ((int)(((byte)(141)))), ((int)(((byte)(141)))));
            this.btnReservation.FillColor = System.Drawing.Color.White;
            this.btnReservation.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnReservation.ForeColor = System.Drawing.Color.Teal;
            this.btnReservation.Location = new System.Drawing.Point(1219, 26);
            this.btnReservation.Name = "btnReservation";
            this.btnReservation.Size = new System.Drawing.Size(195, 45);
            this.btnReservation.TabIndex = 21;
            this.btnReservation.Text = "+ New Reservation";
            // 
            // lblDiningSummary
            // 
            this.lblDiningSummary.AutoSize = true;
            this.lblDiningSummary.Font = new System.Drawing.Font("Yu Gothic UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDiningSummary.Location = new System.Drawing.Point(19, 171);
            this.lblDiningSummary.Name = "lblDiningSummary";
            this.lblDiningSummary.Size = new System.Drawing.Size(184, 25);
            this.lblDiningSummary.TabIndex = 19;
            this.lblDiningSummary.Text = "0 tables · 0 total seats";
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Font = new System.Drawing.Font("Yu Gothic UI", 11F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label1.Location = new System.Drawing.Point(19, 138);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(113, 30);
            this.label1.TabIndex = 18;
            this.label1.Text = "Floor Plan";
            // 
            // flpTableContainer
            // 
            this.flpTableContainer.AutoScroll = true;
            this.flpTableContainer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(192)))), ((int)(((byte)(128)))));
            this.flpTableContainer.Location = new System.Drawing.Point(11, 210);
            this.flpTableContainer.Name = "flpTableContainer";
            this.flpTableContainer.Size = new System.Drawing.Size(1001, 761);
            this.flpTableContainer.TabIndex = 20;
            // 
            // TableManagement
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.Controls.Add(this.panel1);
            this.Name = "TableManagement";
            this.Size = new System.Drawing.Size(1440, 990);
            this.panel1.ResumeLayout(false);
            this.panel1.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.Label lblDiningSummary;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.FlowLayoutPanel flpTableContainer;
        private Guna.UI2.WinForms.Guna2Button btnAddTable;
        private Guna.UI2.WinForms.Guna2Button btnReservation;
        private Guna.UI2.WinForms.Guna2Button btnReserved;
        private Guna.UI2.WinForms.Guna2Button btnOccupied;
        private Guna.UI2.WinForms.Guna2Button btnAvailable;
        private Guna.UI2.WinForms.Guna2Button btnAllTables;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.FlowLayoutPanel flpReservations;
        private Guna.UI2.WinForms.Guna2Button btnCleaning;
        private Guna.UI2.WinForms.Guna2Button btnEditFloorPlan;
        private Guna.UI2.WinForms.Guna2Button btnDoneEditing;
    }
}
