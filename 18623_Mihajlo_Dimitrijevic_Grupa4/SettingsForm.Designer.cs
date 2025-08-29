namespace _18623_Mihajlo_Dimitrijevic_Grupa4 {
    partial class SettingsForm {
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
            gbxPixelate = new GroupBox();
            nudPixelSizeModifier = new NumericUpDown();
            cbxPixelSizeMode = new ComboBox();
            gbxSharpenOptions = new GroupBox();
            groupBox1 = new GroupBox();
            lblPixelSizeMode = new Label();
            lblPixelSizeGrowModifier = new Label();
            gbxPixelate.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudPixelSizeModifier).BeginInit();
            SuspendLayout();
            // 
            // gbxPixelate
            // 
            gbxPixelate.Controls.Add(lblPixelSizeGrowModifier);
            gbxPixelate.Controls.Add(lblPixelSizeMode);
            gbxPixelate.Controls.Add(nudPixelSizeModifier);
            gbxPixelate.Controls.Add(cbxPixelSizeMode);
            gbxPixelate.Location = new Point(12, 12);
            gbxPixelate.Name = "gbxPixelate";
            gbxPixelate.Size = new Size(371, 221);
            gbxPixelate.TabIndex = 0;
            gbxPixelate.TabStop = false;
            gbxPixelate.Text = "Pixelate Settings";
            // 
            // nudPixelSizeModifier
            // 
            nudPixelSizeModifier.Location = new Point(192, 126);
            nudPixelSizeModifier.Name = "nudPixelSizeModifier";
            nudPixelSizeModifier.Size = new Size(150, 27);
            nudPixelSizeModifier.TabIndex = 1;
            // 
            // cbxPixelSizeMode
            // 
            cbxPixelSizeMode.FormattingEnabled = true;
            cbxPixelSizeMode.Location = new Point(192, 56);
            cbxPixelSizeMode.Name = "cbxPixelSizeMode";
            cbxPixelSizeMode.Size = new Size(151, 28);
            cbxPixelSizeMode.TabIndex = 0;
            // 
            // gbxSharpenOptions
            // 
            gbxSharpenOptions.Location = new Point(17, 284);
            gbxSharpenOptions.Name = "gbxSharpenOptions";
            gbxSharpenOptions.Size = new Size(250, 125);
            gbxSharpenOptions.TabIndex = 1;
            gbxSharpenOptions.TabStop = false;
            gbxSharpenOptions.Text = "Sharpen Settings";
            // 
            // groupBox1
            // 
            groupBox1.Location = new Point(472, 25);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(250, 208);
            groupBox1.TabIndex = 2;
            groupBox1.TabStop = false;
            groupBox1.Text = "groupBox1";
            // 
            // lblPixelSizeMode
            // 
            lblPixelSizeMode.AutoSize = true;
            lblPixelSizeMode.Location = new Point(13, 59);
            lblPixelSizeMode.Name = "lblPixelSizeMode";
            lblPixelSizeMode.Size = new Size(153, 20);
            lblPixelSizeMode.TabIndex = 2;
            lblPixelSizeMode.Text = "Pixel Size Grow Mode";
            // 
            // lblPixelSizeGrowModifier
            // 
            lblPixelSizeGrowModifier.AutoSize = true;
            lblPixelSizeGrowModifier.Location = new Point(15, 128);
            lblPixelSizeGrowModifier.Name = "lblPixelSizeGrowModifier";
            lblPixelSizeGrowModifier.Size = new Size(171, 20);
            lblPixelSizeGrowModifier.TabIndex = 3;
            lblPixelSizeGrowModifier.Text = "Pixel size grow modifier:";
            // 
            // SettingsForm
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(groupBox1);
            Controls.Add(gbxSharpenOptions);
            Controls.Add(gbxPixelate);
            Name = "SettingsForm";
            Text = "SettingsForm";
            gbxPixelate.ResumeLayout(false);
            gbxPixelate.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudPixelSizeModifier).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private GroupBox gbxPixelate;
        private GroupBox gbxSharpenOptions;
        private GroupBox groupBox1;
        private ComboBox cbxPixelSizeMode;
        private NumericUpDown nudPixelSizeModifier;
        private Label lblPixelSizeGrowModifier;
        private Label lblPixelSizeMode;
    }
}