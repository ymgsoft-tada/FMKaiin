
namespace App
{
    partial class FormOutKaiinList2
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
            this.funckey = new ComponentSUI.FunctionKeyBar();
            this.icoHeading = new ComponentSUI.IconBox();
            this.lblHeading = new ComponentSUI.SLabel();
            this.secBody = new ComponentSUI.SectionPanel();
            this.lblRep = new ComponentSUI.SLabel();
            this.secRep = new ComponentSUI.SectionPanel();
            this.rdoBank = new ComponentSUI.SRadioButton();
            this.rdoIkai = new ComponentSUI.SRadioButton();
            this.lblKaiinCd = new ComponentSUI.SLabel();
            this.iKaiinFrom = new ComponentSUI.STableComboBox();
            this.lblKaiinRange = new ComponentSUI.SLabel();
            this.iKaiinTo = new ComponentSUI.STableComboBox();
            this.lblZaiseki = new ComponentSUI.SLabel();
            this.chkZaiseki = new ComponentSUI.SCheckBox();
            this.chkIdo = new ComponentSUI.SCheckBox();
            this.chkTaikai = new ComponentSUI.SCheckBox();
            this.secBody.SuspendLayout();
            this.secRep.SuspendLayout();
            this.SuspendLayout();
            // 
            // funckey
            // 
            this.funckey.Location = new System.Drawing.Point(0, 249);
            this.funckey.Name = "funckey";
            this.funckey.Size = new System.Drawing.Size(580, 66);
            this.funckey.TabIndex = 1;
            // 
            // icoHeading
            // 
            this.icoHeading.BackColor = System.Drawing.Color.Transparent;
            this.icoHeading.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(32)))), ((int)(((byte)(100)))), ((int)(((byte)(161)))));
            this.icoHeading.IconKind = ComponentSUI.MenuIconKind.DoubleSlash;
            this.icoHeading.LineWeight = 0.9F;
            this.icoHeading.Location = new System.Drawing.Point(16, 13);
            this.icoHeading.Name = "icoHeading";
            this.icoHeading.Size = new System.Drawing.Size(24, 24);
            this.icoHeading.TabIndex = 2;
            this.icoHeading.TabStop = false;
            // 
            // lblHeading
            // 
            this.lblHeading.BackColor = System.Drawing.Color.Transparent;
            this.lblHeading.Font = new System.Drawing.Font("BIZ UDPゴシック", 15F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblHeading.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(17)))), ((int)(((byte)(42)))), ((int)(((byte)(74)))));
            this.lblHeading.Location = new System.Drawing.Point(46, 10);
            this.lblHeading.Name = "lblHeading";
            this.lblHeading.Size = new System.Drawing.Size(300, 30);
            this.lblHeading.TabIndex = 3;
            this.lblHeading.TabStop = false;
            this.lblHeading.Text = "会員一覧表";
            // 
            // secBody
            // 
            this.secBody.BackColor = System.Drawing.Color.Transparent;
            this.secBody.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secBody.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secBody.Controls.Add(this.lblRep);
            this.secBody.Controls.Add(this.secRep);
            this.secBody.Controls.Add(this.lblKaiinCd);
            this.secBody.Controls.Add(this.iKaiinFrom);
            this.secBody.Controls.Add(this.lblKaiinRange);
            this.secBody.Controls.Add(this.iKaiinTo);
            this.secBody.Controls.Add(this.lblZaiseki);
            this.secBody.Controls.Add(this.chkZaiseki);
            this.secBody.Controls.Add(this.chkIdo);
            this.secBody.Controls.Add(this.chkTaikai);
            this.secBody.CornerRadius = 8;
            this.secBody.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(108)))), ((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(255)))));
            this.secBody.HeaderHeight = 0;
            this.secBody.Location = new System.Drawing.Point(10, 46);
            this.secBody.Name = "secBody";
            this.secBody.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secBody.ShadowSize = 6;
            this.secBody.Size = new System.Drawing.Size(560, 183);
            this.secBody.TabIndex = 0;
            // 
            // lblRep
            // 
            this.lblRep.BackColor = System.Drawing.Color.Transparent;
            this.lblRep.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblRep.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblRep.Location = new System.Drawing.Point(26, 29);
            this.lblRep.Name = "lblRep";
            this.lblRep.Size = new System.Drawing.Size(118, 24);
            this.lblRep.TabIndex = 101;
            this.lblRep.TabStop = false;
            this.lblRep.Text = "帳票";
            // 
            // secRep
            // 
            this.secRep.BackColor = System.Drawing.Color.Transparent;
            this.secRep.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(205)))), ((int)(((byte)(214)))), ((int)(((byte)(226)))));
            this.secRep.Controls.Add(this.rdoBank);
            this.secRep.Controls.Add(this.rdoIkai);
            this.secRep.CornerRadius = 6;
            this.secRep.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(120)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secRep.HeaderHeight = 0;
            this.secRep.Location = new System.Drawing.Point(150, 24);
            this.secRep.Name = "secRep";
            this.secRep.Size = new System.Drawing.Size(240, 65);
            this.secRep.TabIndex = 0;
            // 
            // rdoBank
            // 
            this.rdoBank.Location = new System.Drawing.Point(10, 5);
            this.rdoBank.Name = "rdoBank";
            this.rdoBank.Size = new System.Drawing.Size(220, 24);
            this.rdoBank.TabIndex = 0;
            this.rdoBank.TabStop = true;
            this.rdoBank.Text = "会員一覧表（銀行名）";
            this.rdoBank.UseVisualStyleBackColor = false;
            // 
            // rdoIkai
            // 
            this.rdoIkai.Location = new System.Drawing.Point(10, 36);
            this.rdoIkai.Name = "rdoIkai";
            this.rdoIkai.Size = new System.Drawing.Size(220, 24);
            this.rdoIkai.TabIndex = 1;
            this.rdoIkai.TabStop = true;
            this.rdoIkai.Text = "会員一覧表（参加医会）";
            this.rdoIkai.UseVisualStyleBackColor = false;
            // 
            // lblKaiinCd
            // 
            this.lblKaiinCd.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinCd.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinCd.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKaiinCd.Location = new System.Drawing.Point(26, 96);
            this.lblKaiinCd.Name = "lblKaiinCd";
            this.lblKaiinCd.Size = new System.Drawing.Size(118, 24);
            this.lblKaiinCd.TabIndex = 102;
            this.lblKaiinCd.TabStop = false;
            this.lblKaiinCd.Text = "会員コード";
            // 
            // iKaiinFrom
            // 
            this.iKaiinFrom.Location = new System.Drawing.Point(150, 96);
            this.iKaiinFrom.Name = "iKaiinFrom";
            this.iKaiinFrom.Size = new System.Drawing.Size(160, 24);
            this.iKaiinFrom.TabIndex = 1;
            // 
            // lblKaiinRange
            // 
            this.lblKaiinRange.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinRange.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinRange.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblKaiinRange.Location = new System.Drawing.Point(310, 96);
            this.lblKaiinRange.Name = "lblKaiinRange";
            this.lblKaiinRange.Size = new System.Drawing.Size(20, 24);
            this.lblKaiinRange.TabIndex = 103;
            this.lblKaiinRange.TabStop = false;
            this.lblKaiinRange.Text = "～";
            this.lblKaiinRange.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // iKaiinTo
            // 
            this.iKaiinTo.Location = new System.Drawing.Point(330, 96);
            this.iKaiinTo.Name = "iKaiinTo";
            this.iKaiinTo.Size = new System.Drawing.Size(160, 24);
            this.iKaiinTo.TabIndex = 2;
            // 
            // lblZaiseki
            // 
            this.lblZaiseki.BackColor = System.Drawing.Color.Transparent;
            this.lblZaiseki.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblZaiseki.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblZaiseki.Location = new System.Drawing.Point(26, 127);
            this.lblZaiseki.Name = "lblZaiseki";
            this.lblZaiseki.Size = new System.Drawing.Size(118, 24);
            this.lblZaiseki.TabIndex = 104;
            this.lblZaiseki.TabStop = false;
            this.lblZaiseki.Text = "在籍区分";
            // 
            // chkZaiseki
            // 
            this.chkZaiseki.Location = new System.Drawing.Point(150, 127);
            this.chkZaiseki.Name = "chkZaiseki";
            this.chkZaiseki.Size = new System.Drawing.Size(66, 24);
            this.chkZaiseki.TabIndex = 3;
            this.chkZaiseki.Text = "在籍";
            this.chkZaiseki.UseVisualStyleBackColor = false;
            // 
            // chkIdo
            // 
            this.chkIdo.Location = new System.Drawing.Point(222, 127);
            this.chkIdo.Name = "chkIdo";
            this.chkIdo.Size = new System.Drawing.Size(66, 24);
            this.chkIdo.TabIndex = 4;
            this.chkIdo.Text = "異動";
            this.chkIdo.UseVisualStyleBackColor = false;
            // 
            // chkTaikai
            // 
            this.chkTaikai.Location = new System.Drawing.Point(294, 127);
            this.chkTaikai.Name = "chkTaikai";
            this.chkTaikai.Size = new System.Drawing.Size(66, 24);
            this.chkTaikai.TabIndex = 5;
            this.chkTaikai.Text = "退会";
            this.chkTaikai.UseVisualStyleBackColor = false;
            // 
            // FormOutKaiinList2
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 24F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackgroundImage = global::App.Properties.Resources.BackgroundWave;
            this.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.ClientSize = new System.Drawing.Size(580, 315);
            this.Controls.Add(this.secBody);
            this.Controls.Add(this.lblHeading);
            this.Controls.Add(this.icoHeading);
            this.Controls.Add(this.funckey);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.KeyPreview = true;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormOutKaiinList2";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "会員一覧表";
            this.Controls.SetChildIndex(this.funckey, 0);
            this.Controls.SetChildIndex(this.icoHeading, 0);
            this.Controls.SetChildIndex(this.lblHeading, 0);
            this.Controls.SetChildIndex(this.secBody, 0);
            this.secBody.ResumeLayout(false);
            this.secRep.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentSUI.FunctionKeyBar funckey;
        private ComponentSUI.IconBox icoHeading;
        private ComponentSUI.SLabel lblHeading;
        private ComponentSUI.SectionPanel secBody;
        private ComponentSUI.SLabel lblRep;
        private ComponentSUI.SectionPanel secRep;
        private ComponentSUI.SRadioButton rdoBank;
        private ComponentSUI.SRadioButton rdoIkai;
        private ComponentSUI.SLabel lblKaiinCd;
        private ComponentSUI.STableComboBox iKaiinFrom;
        private ComponentSUI.SLabel lblKaiinRange;
        private ComponentSUI.STableComboBox iKaiinTo;
        private ComponentSUI.SLabel lblZaiseki;
        private ComponentSUI.SCheckBox chkZaiseki;
        private ComponentSUI.SCheckBox chkIdo;
        private ComponentSUI.SCheckBox chkTaikai;
    }
}
