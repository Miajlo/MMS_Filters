namespace _18623_Mihajlo_Dimitrijevic_Grupa4 {
    partial class LogForm {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing) {
            if (disposing && (components != null)) {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent() {
            dgvLogInfo = new DataGridView();
            btnCloseLogForm = new Button();
            ((System.ComponentModel.ISupportInitialize)dgvLogInfo).BeginInit();
            SuspendLayout();
            // 
            // dgvLogInfo
            // 
            dgvLogInfo.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgvLogInfo.Location = new Point(12, 45);
            dgvLogInfo.Name = "dgvLogInfo";
            dgvLogInfo.RowHeadersWidth = 51;
            dgvLogInfo.Size = new Size(776, 393);
            dgvLogInfo.TabIndex = 0;
            // 
            // btnCloseLogForm
            // 
            btnCloseLogForm.Image = Properties.Resources.closeLogForm;
            btnCloseLogForm.Location = new Point(755, 12);
            btnCloseLogForm.Name = "btnCloseLogForm";
            btnCloseLogForm.Size = new Size(33, 27);
            btnCloseLogForm.TabIndex = 1;
            btnCloseLogForm.UseVisualStyleBackColor = true;
            // 
            // LogForm
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(btnCloseLogForm);
            Controls.Add(dgvLogInfo);
            FormBorderStyle = FormBorderStyle.None;
            Name = "LogForm";
            Text = "LogForm";
            ((System.ComponentModel.ISupportInitialize)dgvLogInfo).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private DataGridView dgvLogInfo;
        private Button btnCloseLogForm;
    }
}