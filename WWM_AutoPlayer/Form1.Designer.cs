namespace WWM_AutoPlayer
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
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

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            txt_script = new TextBox();
            btn_start = new Button();
            btn_stop = new Button();
            nud_bpm = new NumericUpDown();
            txt_bpm = new Label();
            ((System.ComponentModel.ISupportInitialize)nud_bpm).BeginInit();
            SuspendLayout();
            // 
            // txt_script
            // 
            txt_script.Location = new Point(29, 30);
            txt_script.Multiline = true;
            txt_script.Name = "txt_script";
            txt_script.ScrollBars = ScrollBars.Both;
            txt_script.Size = new Size(719, 504);
            txt_script.TabIndex = 0;
            txt_script.TextChanged += textBox1_TextChanged;
            // 
            // btn_start
            // 
            btn_start.BackColor = Color.Lime;
            btn_start.Location = new Point(579, 556);
            btn_start.Name = "btn_start";
            btn_start.Size = new Size(75, 23);
            btn_start.TabIndex = 1;
            btn_start.Text = "시작";
            btn_start.UseVisualStyleBackColor = false;
            btn_start.Click += btn_start_Click;
            // 
            // btn_stop
            // 
            btn_stop.Location = new Point(673, 556);
            btn_stop.Name = "btn_stop";
            btn_stop.Size = new Size(75, 23);
            btn_stop.TabIndex = 1;
            btn_stop.Text = "정지";
            btn_stop.UseVisualStyleBackColor = true;
            btn_stop.Click += btn_stop_Click;
            // 
            // nud_bpm
            // 
            nud_bpm.Location = new Point(500, 556);
            nud_bpm.Maximum = new decimal(new int[] { 300, 0, 0, 0 });
            nud_bpm.Minimum = new decimal(new int[] { 30, 0, 0, 0 });
            nud_bpm.Name = "nud_bpm";
            nud_bpm.Size = new Size(55, 23);
            nud_bpm.TabIndex = 2;
            nud_bpm.Value = new decimal(new int[] { 80, 0, 0, 0 });
            // 
            // txt_bpm
            // 
            txt_bpm.AutoSize = true;
            txt_bpm.Location = new Point(462, 560);
            txt_bpm.Name = "txt_bpm";
            txt_bpm.Size = new Size(32, 15);
            txt_bpm.TabIndex = 3;
            txt_bpm.Text = "BPM";
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(776, 607);
            Controls.Add(txt_bpm);
            Controls.Add(nud_bpm);
            Controls.Add(btn_stop);
            Controls.Add(btn_start);
            Controls.Add(txt_script);
            Name = "Form1";
            Text = "Form1";
            ((System.ComponentModel.ISupportInitialize)nud_bpm).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private TextBox txt_script;
        private Button btn_start;
        private Button btn_stop;
        private NumericUpDown nud_bpm;
        private Label txt_bpm;
    }
}
