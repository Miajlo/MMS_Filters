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
            lblPixelSizeGrowModifier = new Label();
            lblPixelSizeMode = new Label();
            nudPixelSizeModifier = new NumericUpDown();
            cbxPixelSizeMode = new ComboBox();
            gbxSharpenOptions = new GroupBox();
            lblMiddleFactor = new Label();
            lblKernelSize = new Label();
            nudSharpenMiddleFactor = new NumericUpDown();
            nudSharpenKernelSize = new NumericUpDown();
            gbxKuwaharaSettings = new GroupBox();
            lblKuwaharaWidowSize = new Label();
            nudKuwaharaWindowSize = new NumericUpDown();
            gbxContrastSettings = new GroupBox();
            lblContrastFactor = new Label();
            nudContrastFactor = new NumericUpDown();
            btnOK = new Button();
            btnCencel = new Button();
            gbxPixelate.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudPixelSizeModifier).BeginInit();
            gbxSharpenOptions.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudSharpenMiddleFactor).BeginInit();
            ((System.ComponentModel.ISupportInitialize)nudSharpenKernelSize).BeginInit();
            gbxKuwaharaSettings.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudKuwaharaWindowSize).BeginInit();
            gbxContrastSettings.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)nudContrastFactor).BeginInit();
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
            // lblPixelSizeGrowModifier
            // 
            lblPixelSizeGrowModifier.AutoSize = true;
            lblPixelSizeGrowModifier.Location = new Point(15, 128);
            lblPixelSizeGrowModifier.Name = "lblPixelSizeGrowModifier";
            lblPixelSizeGrowModifier.Size = new Size(171, 20);
            lblPixelSizeGrowModifier.TabIndex = 3;
            lblPixelSizeGrowModifier.Text = "Pixel size grow modifier:";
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
            gbxSharpenOptions.Controls.Add(lblMiddleFactor);
            gbxSharpenOptions.Controls.Add(lblKernelSize);
            gbxSharpenOptions.Controls.Add(nudSharpenMiddleFactor);
            gbxSharpenOptions.Controls.Add(nudSharpenKernelSize);
            gbxSharpenOptions.Location = new Point(400, 12);
            gbxSharpenOptions.Name = "gbxSharpenOptions";
            gbxSharpenOptions.Size = new Size(366, 221);
            gbxSharpenOptions.TabIndex = 1;
            gbxSharpenOptions.TabStop = false;
            gbxSharpenOptions.Text = "Sharpen Settings";
            // 
            // lblMiddleFactor
            // 
            lblMiddleFactor.AutoSize = true;
            lblMiddleFactor.Location = new Point(20, 108);
            lblMiddleFactor.Name = "lblMiddleFactor";
            lblMiddleFactor.Size = new Size(102, 20);
            lblMiddleFactor.TabIndex = 3;
            lblMiddleFactor.Text = "Middle factor:";
            // 
            // lblKernelSize
            // 
            lblKernelSize.AutoSize = true;
            lblKernelSize.Location = new Point(18, 44);
            lblKernelSize.Name = "lblKernelSize";
            lblKernelSize.Size = new Size(83, 20);
            lblKernelSize.TabIndex = 2;
            lblKernelSize.Text = "Kernel size:";
            // 
            // nudSharpenMiddleFactor
            // 
            nudSharpenMiddleFactor.Location = new Point(194, 109);
            nudSharpenMiddleFactor.Maximum = new decimal(new int[] { 16, 0, 0, 0 });
            nudSharpenMiddleFactor.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            nudSharpenMiddleFactor.Name = "nudSharpenMiddleFactor";
            nudSharpenMiddleFactor.Size = new Size(150, 27);
            nudSharpenMiddleFactor.TabIndex = 1;
            nudSharpenMiddleFactor.Value = new decimal(new int[] { 1, 0, 0, 0 });
            // 
            // nudSharpenKernelSize
            // 
            nudSharpenKernelSize.Location = new Point(194, 44);
            nudSharpenKernelSize.Minimum = new decimal(new int[] { 3, 0, 0, 0 });
            nudSharpenKernelSize.Name = "nudSharpenKernelSize";
            nudSharpenKernelSize.Size = new Size(150, 27);
            nudSharpenKernelSize.TabIndex = 0;
            nudSharpenKernelSize.Value = new decimal(new int[] { 3, 0, 0, 0 });
            // 
            // gbxKuwaharaSettings
            // 
            gbxKuwaharaSettings.Controls.Add(lblKuwaharaWidowSize);
            gbxKuwaharaSettings.Controls.Add(nudKuwaharaWindowSize);
            gbxKuwaharaSettings.Location = new Point(12, 263);
            gbxKuwaharaSettings.Name = "gbxKuwaharaSettings";
            gbxKuwaharaSettings.Size = new Size(371, 114);
            gbxKuwaharaSettings.TabIndex = 2;
            gbxKuwaharaSettings.TabStop = false;
            gbxKuwaharaSettings.Text = "Kuwahara Settings";
            // 
            // lblKuwaharaWidowSize
            // 
            lblKuwaharaWidowSize.AutoSize = true;
            lblKuwaharaWidowSize.Location = new Point(17, 49);
            lblKuwaharaWidowSize.Name = "lblKuwaharaWidowSize";
            lblKuwaharaWidowSize.Size = new Size(96, 20);
            lblKuwaharaWidowSize.TabIndex = 1;
            lblKuwaharaWidowSize.Text = "Window size:";
            // 
            // nudKuwaharaWindowSize
            // 
            nudKuwaharaWindowSize.Location = new Point(192, 49);
            nudKuwaharaWindowSize.Name = "nudKuwaharaWindowSize";
            nudKuwaharaWindowSize.Size = new Size(150, 27);
            nudKuwaharaWindowSize.TabIndex = 0;
            // 
            // gbxContrastSettings
            // 
            gbxContrastSettings.Controls.Add(lblContrastFactor);
            gbxContrastSettings.Controls.Add(nudContrastFactor);
            gbxContrastSettings.Location = new Point(400, 252);
            gbxContrastSettings.Name = "gbxContrastSettings";
            gbxContrastSettings.Size = new Size(366, 125);
            gbxContrastSettings.TabIndex = 3;
            gbxContrastSettings.TabStop = false;
            gbxContrastSettings.Text = "Contrast Settings";
            // 
            // lblContrastFactor
            // 
            lblContrastFactor.AutoSize = true;
            lblContrastFactor.Location = new Point(17, 60);
            lblContrastFactor.Name = "lblContrastFactor";
            lblContrastFactor.Size = new Size(110, 20);
            lblContrastFactor.TabIndex = 4;
            lblContrastFactor.Text = "Contrast factor:";
            // 
            // nudContrastFactor
            // 
            nudContrastFactor.DecimalPlaces = 4;
            nudContrastFactor.Increment = new decimal(new int[] { 25, 0, 0, 131072 });
            nudContrastFactor.Location = new Point(183, 58);
            nudContrastFactor.Name = "nudContrastFactor";
            nudContrastFactor.Size = new Size(150, 27);
            nudContrastFactor.TabIndex = 0;
            // 
            // btnOK
            // 
            btnOK.DialogResult = DialogResult.OK;
            btnOK.Location = new Point(558, 399);
            btnOK.Name = "btnOK";
            btnOK.Size = new Size(94, 29);
            btnOK.TabIndex = 4;
            btnOK.Text = "OK";
            btnOK.UseVisualStyleBackColor = true;
            btnOK.Click += btnOK_Click;
            // 
            // btnCencel
            // 
            btnCencel.Location = new Point(667, 398);
            btnCencel.Name = "btnCencel";
            btnCencel.Size = new Size(94, 29);
            btnCencel.TabIndex = 5;
            btnCencel.Text = "Cencel";
            btnCencel.UseVisualStyleBackColor = true;
            // 
            // SettingsForm
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 440);
            Controls.Add(btnCencel);
            Controls.Add(btnOK);
            Controls.Add(gbxContrastSettings);
            Controls.Add(gbxKuwaharaSettings);
            Controls.Add(gbxSharpenOptions);
            Controls.Add(gbxPixelate);
            Name = "SettingsForm";
            Text = "SettingsForm";
            gbxPixelate.ResumeLayout(false);
            gbxPixelate.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudPixelSizeModifier).EndInit();
            gbxSharpenOptions.ResumeLayout(false);
            gbxSharpenOptions.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudSharpenMiddleFactor).EndInit();
            ((System.ComponentModel.ISupportInitialize)nudSharpenKernelSize).EndInit();
            gbxKuwaharaSettings.ResumeLayout(false);
            gbxKuwaharaSettings.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudKuwaharaWindowSize).EndInit();
            gbxContrastSettings.ResumeLayout(false);
            gbxContrastSettings.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)nudContrastFactor).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private GroupBox gbxPixelate;
        private GroupBox gbxSharpenOptions;
        private GroupBox gbxKuwaharaSettings;
        private ComboBox cbxPixelSizeMode;
        private NumericUpDown nudPixelSizeModifier;
        private Label lblPixelSizeGrowModifier;
        private Label lblPixelSizeMode;
        private GroupBox gbxContrastSettings;
        private NumericUpDown nudKuwaharaWindowSize;
        private NumericUpDown nudContrastFactor;
        private Label lblKuwaharaWidowSize;
        private Label lblContrastFactor;
        private NumericUpDown nudSharpenMiddleFactor;
        private NumericUpDown nudSharpenKernelSize;
        private Label lblMiddleFactor;
        private Label lblKernelSize;
        private Button btnOK;
        private Button btnCencel;
    }
}