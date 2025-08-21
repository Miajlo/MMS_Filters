namespace _18623_Mihajlo_Dimitrijevic_Grupa4 {
    partial class Form1 {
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
            button1 = new Button();
            ((System.ComponentModel.ISupportInitialize)pbxWorkArea).BeginInit();
            SuspendLayout();
            // 
            // pbxWorkArea
            // 
            pbxWorkArea.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            pbxWorkArea.BorderStyle = BorderStyle.FixedSingle;
            pbxWorkArea.Location = new Point(12, 104);
            pbxWorkArea.Name = "pbxWorkArea";
            pbxWorkArea.Size = new Size(776, 334);
            pbxWorkArea.SizeMode = PictureBoxSizeMode.Zoom;
            pbxWorkArea.TabIndex = 0;
            pbxWorkArea.TabStop = false;
            pbxWorkArea.MouseClick += pbxWorkArea_Click;
            pbxWorkArea.Paint += EmptyWorkspaceHandler;
            // 
            // btnSharpen
            // 
            btnSharpen.Location = new Point(191, 41);
            btnSharpen.Name = "btnSharpen";
            btnSharpen.Size = new Size(94, 29);
            btnSharpen.TabIndex = 1;
            btnSharpen.Text = "Sharpen";
            btnSharpen.UseVisualStyleBackColor = true;
            btnSharpen.Click += btnSharpen_Click;
            // 
            // btnPixelate
            // 
            btnPixelate.Location = new Point(65, 41);
            btnPixelate.Name = "btnPixelate";
            btnPixelate.Size = new Size(94, 29);
            btnPixelate.TabIndex = 2;
            btnPixelate.Text = "Pixelate";
            btnPixelate.UseVisualStyleBackColor = true;
            btnPixelate.Click += btnPixelate_Click;
            // 
            // btnKuwahara
            // 
            btnKuwahara.Location = new Point(344, 41);
            btnKuwahara.Name = "btnKuwahara";
            btnKuwahara.Size = new Size(94, 29);
            btnKuwahara.TabIndex = 3;
            btnKuwahara.Text = "Kuwahara";
            btnKuwahara.UseVisualStyleBackColor = true;
            btnKuwahara.Click += btnKuwahara_Click;
            // 
            // btnUndo
            // 
            btnUndo.Location = new Point(505, 41);
            btnUndo.Name = "btnUndo";
            btnUndo.Size = new Size(94, 29);
            btnUndo.TabIndex = 4;
            btnUndo.Text = "Undo";
            btnUndo.UseVisualStyleBackColor = true;
            btnUndo.Click += btnUndo_Click;
            // 
            // btnRedo
            // 
            btnRedo.Location = new Point(605, 41);
            btnRedo.Name = "btnRedo";
            btnRedo.Size = new Size(94, 29);
            btnRedo.TabIndex = 5;
            btnRedo.Text = "Redo";
            btnRedo.UseVisualStyleBackColor = true;
            btnRedo.Click += btnRedo_Click;
            // 
            // button1
            // 
            button1.Location = new Point(12, 6);
            button1.Name = "button1";
            button1.Size = new Size(94, 29);
            button1.TabIndex = 6;
            button1.Text = "button1";
            button1.UseVisualStyleBackColor = true;
            button1.Click += button1_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(button1);
            Controls.Add(btnRedo);
            Controls.Add(btnUndo);
            Controls.Add(btnKuwahara);
            Controls.Add(btnPixelate);
            Controls.Add(btnSharpen);
            Controls.Add(pbxWorkArea);
            Name = "Form1";
            Text = "Form1";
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
        private Button button1;
    }
}
