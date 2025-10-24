namespace CaroGameClient.Forms
{
    partial class GameRoomForm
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

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(GameRoomForm));
            this.panel2 = new System.Windows.Forms.Panel();
            this.lblHintsLeft = new System.Windows.Forms.Label();
            this.txtChatMessage = new System.Windows.Forms.TextBox();
            this.rtbChatHistory = new System.Windows.Forms.RichTextBox();
            this.btnExit = new System.Windows.Forms.Button();
            this.btnSendChat = new System.Windows.Forms.Button();
            this.btnSuggestMove = new System.Windows.Forms.Button();
            this.btnHint = new System.Windows.Forms.Button();
            this.btnSurrender = new System.Windows.Forms.Button();
            this.pnlChessBoard = new System.Windows.Forms.Panel();
            this.panel3 = new System.Windows.Forms.Panel();
            this.pictureBox6 = new System.Windows.Forms.PictureBox();
            this.pictureBox4 = new System.Windows.Forms.PictureBox();
            this.pictureBox3 = new System.Windows.Forms.PictureBox();
            this.panel4 = new System.Windows.Forms.Panel();
            this.panel5 = new System.Windows.Forms.Panel();
            this.panel1 = new System.Windows.Forms.Panel();
            this.lblStatus = new System.Windows.Forms.Label();
            this.pctbMark = new System.Windows.Forms.PictureBox();
            this.pctbXO = new System.Windows.Forms.PictureBox();
            this.txtPlayerName = new System.Windows.Forms.TextBox();
            this.progressBar1 = new System.Windows.Forms.ProgressBar();
            this.textNamePlayer = new System.Windows.Forms.TextBox();
            this.tmCownDown = new System.Windows.Forms.Timer(this.components);
            this.tmHint = new System.Windows.Forms.Timer(this.components);
            this.panel2.SuspendLayout();
            this.panel3.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox6)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox4)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox3)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pctbMark)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.pctbXO)).BeginInit();
            this.SuspendLayout();
            // 
            // panel2
            // 
            this.panel2.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panel2.BackColor = System.Drawing.SystemColors.Info;
            this.panel2.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.panel2.Controls.Add(this.lblHintsLeft);
            this.panel2.Controls.Add(this.txtChatMessage);
            this.panel2.Controls.Add(this.rtbChatHistory);
            this.panel2.Controls.Add(this.btnExit);
            this.panel2.Controls.Add(this.btnSendChat);
            this.panel2.Controls.Add(this.btnSuggestMove);
            this.panel2.Controls.Add(this.btnHint);
            this.panel2.Controls.Add(this.btnSurrender);
            this.panel2.Location = new System.Drawing.Point(829, 238);
            this.panel2.Margin = new System.Windows.Forms.Padding(4);
            this.panel2.Name = "panel2";
            this.panel2.Size = new System.Drawing.Size(400, 517);
            this.panel2.TabIndex = 4;
            // 
            // lblHintsLeft
            // 
            this.lblHintsLeft.AutoSize = true;
            this.lblHintsLeft.BackColor = System.Drawing.Color.Transparent;
            this.lblHintsLeft.Font = new System.Drawing.Font("Bahnschrift", 18F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblHintsLeft.ForeColor = System.Drawing.Color.Black;
            this.lblHintsLeft.ImageAlign = System.Drawing.ContentAlignment.TopCenter;
            this.lblHintsLeft.Location = new System.Drawing.Point(118, 364);
            this.lblHintsLeft.Name = "lblHintsLeft";
            this.lblHintsLeft.Size = new System.Drawing.Size(67, 36);
            this.lblHintsLeft.TabIndex = 6;
            this.lblHintsLeft.Text = "hint";
            // 
            // txtChatMessage
            // 
            this.txtChatMessage.Font = new System.Drawing.Font("Bahnschrift", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.txtChatMessage.Location = new System.Drawing.Point(12, 283);
            this.txtChatMessage.Margin = new System.Windows.Forms.Padding(4);
            this.txtChatMessage.Name = "txtChatMessage";
            this.txtChatMessage.Size = new System.Drawing.Size(334, 32);
            this.txtChatMessage.TabIndex = 34;
            this.txtChatMessage.KeyPress += new System.Windows.Forms.KeyPressEventHandler(this.txtChatMessage_KeyPress);
            // 
            // rtbChatHistory
            // 
            this.rtbChatHistory.Font = new System.Drawing.Font("Bahnschrift", 12F, System.Drawing.FontStyle.Bold);
            this.rtbChatHistory.Location = new System.Drawing.Point(12, 10);
            this.rtbChatHistory.Name = "rtbChatHistory";
            this.rtbChatHistory.ReadOnly = true;
            this.rtbChatHistory.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
            this.rtbChatHistory.Size = new System.Drawing.Size(369, 266);
            this.rtbChatHistory.TabIndex = 0;
            this.rtbChatHistory.Text = "";
            // 
            // btnExit
            // 
            this.btnExit.BackColor = System.Drawing.Color.Transparent;
            this.btnExit.BackgroundImage = global::CaroGameClient.Properties.Resources.log_out;
            this.btnExit.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnExit.FlatAppearance.BorderSize = 0;
            this.btnExit.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnExit.Font = new System.Drawing.Font("Bahnschrift", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnExit.ForeColor = System.Drawing.Color.Transparent;
            this.btnExit.Location = new System.Drawing.Point(318, 440);
            this.btnExit.Name = "btnExit";
            this.btnExit.Size = new System.Drawing.Size(63, 61);
            this.btnExit.TabIndex = 25;
            this.btnExit.UseVisualStyleBackColor = false;
            this.btnExit.Click += new System.EventHandler(this.btnExit_Click);
            // 
            // btnSendChat
            // 
            this.btnSendChat.BackColor = System.Drawing.SystemColors.Info;
            this.btnSendChat.BackgroundImage = global::CaroGameClient.Properties.Resources.paper_plane;
            this.btnSendChat.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnSendChat.FlatAppearance.BorderSize = 0;
            this.btnSendChat.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSendChat.Font = new System.Drawing.Font("Bahnschrift", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSendChat.ForeColor = System.Drawing.Color.White;
            this.btnSendChat.Location = new System.Drawing.Point(345, 282);
            this.btnSendChat.Name = "btnSendChat";
            this.btnSendChat.Size = new System.Drawing.Size(43, 32);
            this.btnSendChat.TabIndex = 25;
            this.btnSendChat.UseVisualStyleBackColor = false;
            this.btnSendChat.Click += new System.EventHandler(this.btnSendChat_Click);
            // 
            // btnSuggestMove
            // 
            this.btnSuggestMove.Location = new System.Drawing.Point(0, 0);
            this.btnSuggestMove.Name = "btnSuggestMove";
            this.btnSuggestMove.Size = new System.Drawing.Size(75, 23);
            this.btnSuggestMove.TabIndex = 35;
            // 
            // btnHint
            // 
            this.btnHint.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(255)))), ((int)(((byte)(187)))), ((int)(((byte)(52)))));
            this.btnHint.BackgroundImage = global::CaroGameClient.Properties.Resources.hint;
            this.btnHint.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnHint.FlatAppearance.BorderSize = 0;
            this.btnHint.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnHint.Font = new System.Drawing.Font("Bahnschrift", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnHint.ForeColor = System.Drawing.Color.White;
            this.btnHint.Location = new System.Drawing.Point(12, 337);
            this.btnHint.Name = "btnHint";
            this.btnHint.Size = new System.Drawing.Size(89, 87);
            this.btnHint.TabIndex = 25;
            this.btnHint.UseVisualStyleBackColor = false;
            this.btnHint.Click += new System.EventHandler(this.btnHint_Click);
            // 
            // btnSurrender
            // 
            this.btnSurrender.BackColor = System.Drawing.Color.Transparent;
            this.btnSurrender.BackgroundImage = global::CaroGameClient.Properties.Resources.tag__2_;
            this.btnSurrender.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Zoom;
            this.btnSurrender.FlatAppearance.BorderSize = 0;
            this.btnSurrender.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSurrender.Font = new System.Drawing.Font("Bahnschrift", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSurrender.ForeColor = System.Drawing.Color.White;
            this.btnSurrender.Location = new System.Drawing.Point(12, 440);
            this.btnSurrender.Name = "btnSurrender";
            this.btnSurrender.Size = new System.Drawing.Size(65, 61);
            this.btnSurrender.TabIndex = 25;
            this.btnSurrender.Text = "Surrender";
            this.btnSurrender.UseVisualStyleBackColor = false;
            this.btnSurrender.Click += new System.EventHandler(this.btnSurrender_Click);
            // 
            // pnlChessBoard
            // 
            this.pnlChessBoard.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Left)));
            this.pnlChessBoard.BackColor = System.Drawing.Color.White;
            this.pnlChessBoard.Location = new System.Drawing.Point(17, 15);
            this.pnlChessBoard.Margin = new System.Windows.Forms.Padding(4);
            this.pnlChessBoard.Name = "pnlChessBoard";
            this.pnlChessBoard.Size = new System.Drawing.Size(800, 738);
            this.pnlChessBoard.TabIndex = 3;
            // 
            // panel3
            // 
            this.panel3.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) 
            | System.Windows.Forms.AnchorStyles.Right)));
            this.panel3.BackColor = System.Drawing.SystemColors.Info;
            this.panel3.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.panel3.Controls.Add(this.pictureBox6);
            this.panel3.Controls.Add(this.pictureBox4);
            this.panel3.Controls.Add(this.pictureBox3);
            this.panel3.Controls.Add(this.panel4);
            this.panel3.Controls.Add(this.panel5);
            this.panel3.Controls.Add(this.panel1);
            this.panel3.Controls.Add(this.lblStatus);
            this.panel3.Controls.Add(this.pctbMark);
            this.panel3.Controls.Add(this.pctbXO);
            this.panel3.Controls.Add(this.txtPlayerName);
            this.panel3.Controls.Add(this.progressBar1);
            this.panel3.Controls.Add(this.textNamePlayer);
            this.panel3.Location = new System.Drawing.Point(829, 15);
            this.panel3.Margin = new System.Windows.Forms.Padding(4);
            this.panel3.Name = "panel3";
            this.panel3.Size = new System.Drawing.Size(400, 228);
            this.panel3.TabIndex = 5;
            // 
            // pictureBox6
            // 
            this.pictureBox6.Image = global::CaroGameClient.Properties.Resources.marketing;
            this.pictureBox6.Location = new System.Drawing.Point(12, 31);
            this.pictureBox6.Name = "pictureBox6";
            this.pictureBox6.Size = new System.Drawing.Size(49, 42);
            this.pictureBox6.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictureBox6.TabIndex = 33;
            this.pictureBox6.TabStop = false;
            // 
            // pictureBox4
            // 
            this.pictureBox4.Image = global::CaroGameClient.Properties.Resources.user;
            this.pictureBox4.Location = new System.Drawing.Point(12, 164);
            this.pictureBox4.Name = "pictureBox4";
            this.pictureBox4.Size = new System.Drawing.Size(49, 42);
            this.pictureBox4.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictureBox4.TabIndex = 32;
            this.pictureBox4.TabStop = false;
            // 
            // pictureBox3
            // 
            this.pictureBox3.Image = global::CaroGameClient.Properties.Resources.time;
            this.pictureBox3.Location = new System.Drawing.Point(12, 96);
            this.pictureBox3.Name = "pictureBox3";
            this.pictureBox3.Size = new System.Drawing.Size(49, 42);
            this.pictureBox3.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictureBox3.TabIndex = 0;
            this.pictureBox3.TabStop = false;
            // 
            // panel4
            // 
            this.panel4.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(117)))), ((int)(((byte)(214)))));
            this.panel4.Location = new System.Drawing.Point(12, 76);
            this.panel4.Name = "panel4";
            this.panel4.Size = new System.Drawing.Size(369, 3);
            this.panel4.TabIndex = 31;
            // 
            // panel5
            // 
            this.panel5.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(117)))), ((int)(((byte)(214)))));
            this.panel5.Location = new System.Drawing.Point(12, 143);
            this.panel5.Name = "panel5";
            this.panel5.Size = new System.Drawing.Size(369, 1);
            this.panel5.TabIndex = 30;
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(117)))), ((int)(((byte)(214)))));
            this.panel1.Location = new System.Drawing.Point(12, 143);
            this.panel1.Name = "panel1";
            this.panel1.Size = new System.Drawing.Size(369, 3);
            this.panel1.TabIndex = 30;
            // 
            // lblStatus
            // 
            this.lblStatus.AllowDrop = true;
            this.lblStatus.AutoSize = true;
            this.lblStatus.Font = new System.Drawing.Font("Bahnschrift", 13.8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStatus.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(117)))), ((int)(((byte)(214)))));
            this.lblStatus.Location = new System.Drawing.Point(62, 39);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.RightToLeft = System.Windows.Forms.RightToLeft.No;
            this.lblStatus.Size = new System.Drawing.Size(0, 28);
            this.lblStatus.TabIndex = 1;
            // 
            // pctbMark
            // 
            this.pctbMark.BackColor = System.Drawing.Color.White;
            this.pctbMark.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
            this.pctbMark.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.pctbMark.Location = new System.Drawing.Point(324, 156);
            this.pctbMark.Margin = new System.Windows.Forms.Padding(4);
            this.pctbMark.Name = "pctbMark";
            this.pctbMark.Size = new System.Drawing.Size(57, 57);
            this.pctbMark.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
            this.pctbMark.TabIndex = 2;
            this.pctbMark.TabStop = false;
            // 
            // pctbXO
            // 
            this.pctbXO.BackColor = System.Drawing.Color.White;
            this.pctbXO.BackgroundImageLayout = System.Windows.Forms.ImageLayout.None;
            this.pctbXO.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.pctbXO.Location = new System.Drawing.Point(324, 156);
            this.pctbXO.Margin = new System.Windows.Forms.Padding(4);
            this.pctbXO.Name = "pctbXO";
            this.pctbXO.Size = new System.Drawing.Size(57, 57);
            this.pctbXO.SizeMode = System.Windows.Forms.PictureBoxSizeMode.StretchImage;
            this.pctbXO.TabIndex = 2;
            this.pctbXO.TabStop = false;
            // 
            // txtPlayerName
            // 
            this.txtPlayerName.Font = new System.Drawing.Font("Bahnschrift", 16.2F, System.Drawing.FontStyle.Bold);
            this.txtPlayerName.Location = new System.Drawing.Point(69, 164);
            this.txtPlayerName.Margin = new System.Windows.Forms.Padding(4);
            this.txtPlayerName.Multiline = true;
            this.txtPlayerName.Name = "txtPlayerName";
            this.txtPlayerName.ReadOnly = true;
            this.txtPlayerName.Size = new System.Drawing.Size(243, 41);
            this.txtPlayerName.TabIndex = 0;
            this.txtPlayerName.Text = "Name";
            // 
            // progressBar1
            // 
            this.progressBar1.Location = new System.Drawing.Point(68, 96);
            this.progressBar1.Margin = new System.Windows.Forms.Padding(4);
            this.progressBar1.Name = "progressBar1";
            this.progressBar1.Size = new System.Drawing.Size(313, 38);
            this.progressBar1.TabIndex = 1;
            // 
            // textNamePlayer
            // 
            this.textNamePlayer.Font = new System.Drawing.Font("Bahnschrift", 16.2F, System.Drawing.FontStyle.Bold);
            this.textNamePlayer.Location = new System.Drawing.Point(69, 165);
            this.textNamePlayer.Margin = new System.Windows.Forms.Padding(4);
            this.textNamePlayer.Multiline = true;
            this.textNamePlayer.Name = "textNamePlayer";
            this.textNamePlayer.Size = new System.Drawing.Size(243, 41);
            this.textNamePlayer.TabIndex = 0;
            this.textNamePlayer.Text = "Name";
            // 
            // tmCownDown
            // 
            this.tmCownDown.Tick += new System.EventHandler(this.tmCownDown_Tick);
            // 
            // GameRoomForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.BackgroundImage = global::CaroGameClient.Properties.Resources._034_Lemon_Gate;
            this.ClientSize = new System.Drawing.Size(1242, 768);
            this.Controls.Add(this.panel3);
            this.Controls.Add(this.panel2);
            this.Controls.Add(this.pnlChessBoard);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedToolWindow;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "GameRoomForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Caro Game";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.GameRoomForm_FormClosing);
            this.Load += new System.EventHandler(this.GameRoomForm_Load);
            this.panel2.ResumeLayout(false);
            this.panel2.PerformLayout();
            this.panel3.ResumeLayout(false);
            this.panel3.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox6)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox4)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox3)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pctbMark)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.pctbXO)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel panel2;
        private System.Windows.Forms.Panel pnlChessBoard;
        private System.Windows.Forms.Panel panel3;
        private System.Windows.Forms.PictureBox pctbXO;
        private System.Windows.Forms.ProgressBar progressBar1;
        private System.Windows.Forms.TextBox textNamePlayer;
        private System.Windows.Forms.Timer tmCownDown;
        private System.Windows.Forms.Panel panel4;
        private System.Windows.Forms.Button btnSurrender;
        private System.Windows.Forms.Button btnExit;
        private System.Windows.Forms.Panel panel5;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.PictureBox pctbMark;
        private System.Windows.Forms.TextBox txtPlayerName;
        private System.Windows.Forms.PictureBox pictureBox3;
        private System.Windows.Forms.PictureBox pictureBox4;
        private System.Windows.Forms.Panel panel1;
        private System.Windows.Forms.PictureBox pictureBox6;
        private System.Windows.Forms.RichTextBox rtbChatHistory;
        private System.Windows.Forms.TextBox txtChatMessage;
        public System.Windows.Forms.Button btnSendChat;
        private System.Windows.Forms.Button btnSuggestMove;
        private System.Windows.Forms.Button btnHint;
        private System.Windows.Forms.Label lblHintsLeft;
        private System.Windows.Forms.Timer tmHint;
    }
}