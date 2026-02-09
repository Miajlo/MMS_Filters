namespace _18623_Mihajlo_Dimitrijevic_Grupa4 {
    partial class MainForm {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent() {
            pbxWorkArea = new PictureBox();
            btnSharpen = new Button();
            btnPixelate = new Button();
            btnKuwahara = new Button();
            btnUndo = new Button();
            btnRedo = new Button();
            btnSave = new Button();
            btnSaveAs = new Button();
            btnOpenFile = new Button();
            btnContrast = new Button();
            btnOptions = new Button();
            btnSettings = new Button();
            ((System.ComponentModel.ISupportInitialize)pbxWorkArea).BeginInit();
            SuspendLayout();
            // 
            // pbxWorkArea
            // 
            pbxWorkArea.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            pbxWorkArea.BorderStyle = BorderStyle.FixedSingle;
            pbxWorkArea.Location = new Point(12, 66);
            pbxWorkArea.Name = "pbxWorkArea";
            pbxWorkArea.Size = new Size(859, 326);
            pbxWorkArea.SizeMode = PictureBoxSizeMode.Zoom;
            pbxWorkArea.TabIndex = 0;
            pbxWorkArea.TabStop = false;
            pbxWorkArea.Paint += EmptyWorkspaceHandler;
            pbxWorkArea.MouseClick += pbxWorkArea_Click;
            // 
            // btnSharpen
            // 
            btnSharpen.Location = new Point(261, 10);
            btnSharpen.Name = "btnSharpen";
            btnSharpen.Size = new Size(71, 29);
            btnSharpen.TabIndex = 1;
            btnSharpen.Text = "Sharpen";
            btnSharpen.UseVisualStyleBackColor = true;
            btnSharpen.Click += btnSharpen_Click;
            // 
            // btnPixelate
            // 
            btnPixelate.Location = new Point(338, 10);
            btnPixelate.Name = "btnPixelate";
            btnPixelate.Size = new Size(71, 29);
            btnPixelate.TabIndex = 2;
            btnPixelate.Text = "Pixelate";
            btnPixelate.UseVisualStyleBackColor = true;
            btnPixelate.Click += btnPixelate_Click;
            // 
            // btnKuwahara
            // 
            btnKuwahara.Location = new Point(503, 10);
            btnKuwahara.Name = "btnKuwahara";
            btnKuwahara.Size = new Size(82, 29);
            btnKuwahara.TabIndex = 3;
            btnKuwahara.Text = "Kuwahara";
            btnKuwahara.UseVisualStyleBackColor = true;
            btnKuwahara.Click += btnKuwahara_Click;
            // 
            // btnUndo
            // 
            btnUndo.BackgroundImageLayout = ImageLayout.Stretch;
            btnUndo.Image = Properties.Resources.undoIcon;
            btnUndo.Location = new Point(159, 10);
            btnUndo.Name = "btnUndo";
            btnUndo.Size = new Size(34, 33);
            btnUndo.TabIndex = 4;
            btnUndo.UseVisualStyleBackColor = true;
            btnUndo.Click += btnUndo_Click;
            // 
            // btnRedo
            // 
            btnRedo.BackgroundImageLayout = ImageLayout.Stretch;
            btnRedo.Image = Properties.Resources.redoIcon;
            btnRedo.Location = new Point(199, 10);
            btnRedo.Name = "btnRedo";
            btnRedo.Size = new Size(39, 33);
            btnRedo.TabIndex = 5;
            btnRedo.UseVisualStyleBackColor = true;
            btnRedo.Click += btnRedo_Click;
            // 
            // btnSave
            // 
            btnSave.BackgroundImageLayout = ImageLayout.Stretch;
            btnSave.Image = Properties.Resources.saveIcon;
            btnSave.Location = new Point(12, 12);
            btnSave.Name = "btnSave";
            btnSave.Size = new Size(39, 33);
            btnSave.TabIndex = 6;
            btnSave.UseVisualStyleBackColor = true;
            btnSave.Click += btnSave_Click;
            // 
            // btnSaveAs
            // 
            btnSaveAs.BackgroundImageLayout = ImageLayout.Stretch;
            btnSaveAs.Image = Properties.Resources.saveAsIcon;
            btnSaveAs.Location = new Point(57, 12);
            btnSaveAs.Name = "btnSaveAs";
            btnSaveAs.Size = new Size(39, 33);
            btnSaveAs.TabIndex = 7;
            btnSaveAs.UseVisualStyleBackColor = true;
            btnSaveAs.Click += btnSaveAs_Click;
            // 
            // btnOpenFile
            // 
            btnOpenFile.BackgroundImageLayout = ImageLayout.Stretch;
            btnOpenFile.Image = Properties.Resources.openFileIcon;
            btnOpenFile.Location = new Point(102, 12);
            btnOpenFile.Name = "btnOpenFile";
            btnOpenFile.Size = new Size(39, 33);
            btnOpenFile.TabIndex = 8;
            btnOpenFile.UseVisualStyleBackColor = true;
            btnOpenFile.Click += btnOpenFile_Click;
            // 
            // btnContrast
            // 
            btnContrast.Location = new Point(415, 10);
            btnContrast.Name = "btnContrast";
            btnContrast.Size = new Size(82, 29);
            btnContrast.TabIndex = 9;
            btnContrast.Text = "Contrast";
            btnContrast.UseVisualStyleBackColor = true;
            btnContrast.Click += btnContrast_Click;
            // 
            // btnOptions
            // 
            btnOptions.Location = new Point(591, 10);
            btnOptions.Name = "btnOptions";
            btnOptions.Size = new Size(122, 29);
            btnOptions.TabIndex = 10;
            btnOptions.Text = "Filter Options....";
            btnOptions.UseVisualStyleBackColor = true;
            btnOptions.Click += btnOptions_Click;
            // 
            // btnSettings
            // 
            btnSettings.Location = new Point(719, 10);
            btnSettings.Name = "btnSettings";
            btnSettings.Size = new Size(122, 29);
            btnSettings.TabIndex = 11;
            btnSettings.Text = "Settings";
            btnSettings.UseVisualStyleBackColor = true;
            btnSettings.Click += btnSettings_Click;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(883, 438);
            Controls.Add(btnSettings);
            Controls.Add(btnOptions);
            Controls.Add(btnContrast);
            Controls.Add(btnOpenFile);
            Controls.Add(btnSaveAs);
            Controls.Add(btnSave);
            Controls.Add(btnRedo);
            Controls.Add(btnUndo);
            Controls.Add(btnKuwahara);
            Controls.Add(btnPixelate);
            Controls.Add(btnSharpen);
            Controls.Add(pbxWorkArea);
            Name = "MainForm";
            Text = "MainForm";
            ((System.ComponentModel.ISupportInitialize)pbxWorkArea).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private PictureBox pbxWorkArea;
        private Button btnSharpen;
        private Button btnPixelate;
        private Button btnKuwahara;
        private Button btnUndo;
        private Button btnRedo;
        private Button btnSave;
        private Button btnSaveAs;
        private Button btnOpenFile;
        private Button btnContrast;
        private Button btnOptions;
        private Button btnSettings;
    }
}
