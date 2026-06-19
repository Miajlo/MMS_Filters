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
            btnCloseLogForm = new Button();
            SuspendLayout();
            // 
            // btnCloseLogForm
            // 
            btnCloseLogForm.Image = MMS_Filters_UI.Properties.Resources.closeLogForm;
            btnCloseLogForm.Location = new Point(755, 5);
            btnCloseLogForm.Name = "btnCloseLogForm";
            btnCloseLogForm.Size = new Size(33, 34);
            btnCloseLogForm.TabIndex = 1;
            btnCloseLogForm.UseVisualStyleBackColor = true;
            btnCloseLogForm.Click += btnCloseLogForm_Click;
            // 
            // LogForm
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = SystemColors.Window;
            ClientSize = new Size(800, 450);
            Controls.Add(btnCloseLogForm);
            FormBorderStyle = FormBorderStyle.None;
            Name = "LogForm";
            Text = "LogForm";
            ResumeLayout(false);
        }

        #endregion
        private Button btnCloseLogForm;
    }
}