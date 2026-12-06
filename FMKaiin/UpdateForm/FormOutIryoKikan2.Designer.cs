
namespace App
{
    partial class FormOutIryoKikan2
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
            this.pnlList = new System.Windows.Forms.Panel();
            this.lblIryoCd = new ComponentSUI.SLabel();
            this.iIryoFrom = new ComponentSUI.STableComboBox();
            this.lblIryoRange = new ComponentSUI.SLabel();
            this.iIryoTo = new ComponentSUI.STableComboBox();
            this.lblKumiCode = new ComponentSUI.SLabel();
            this.iKumiCode = new ComponentSUI.STableComboBox();
            this.lblTaikai = new ComponentSUI.SLabel();
            this.chkTaikaiNozoku = new ComponentSUI.SCheckBox();
            this.pnlJoho = new System.Windows.Forms.Panel();
            this.lblIryo = new ComponentSUI.SLabel();
            this.iIryo = new ComponentSUI.STableComboBox();
            this.secBody.SuspendLayout();
            this.pnlList.SuspendLayout();
            this.pnlJoho.SuspendLayout();
            this.SuspendLayout();
            // 
            // funckey
            // 
            this.funckey.Location = new System.Drawing.Point(0, 208);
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
            this.lblHeading.Text = "医療機関一覧表";
            // 
            // secBody
            // 
            this.secBody.BackColor = System.Drawing.Color.Transparent;
            this.secBody.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secBody.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secBody.Controls.Add(this.pnlList);
            this.secBody.Controls.Add(this.pnlJoho);
            this.secBody.CornerRadius = 8;
            this.secBody.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(108)))), ((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(255)))));
            this.secBody.HeaderHeight = 0;
            this.secBody.Location = new System.Drawing.Point(10, 46);
            this.secBody.Name = "secBody";
            this.secBody.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secBody.ShadowSize = 6;
            this.secBody.Size = new System.Drawing.Size(560, 142);
            this.secBody.TabIndex = 0;
            // 
            // pnlList
            // 
            this.pnlList.BackColor = System.Drawing.Color.Transparent;
            this.pnlList.Controls.Add(this.lblIryoCd);
            this.pnlList.Controls.Add(this.iIryoFrom);
            this.pnlList.Controls.Add(this.lblIryoRange);
            this.pnlList.Controls.Add(this.iIryoTo);
            this.pnlList.Controls.Add(this.lblKumiCode);
            this.pnlList.Controls.Add(this.iKumiCode);
            this.pnlList.Controls.Add(this.lblTaikai);
            this.pnlList.Controls.Add(this.chkTaikaiNozoku);
            this.pnlList.Location = new System.Drawing.Point(0, 24);
            this.pnlList.Name = "pnlList";
            this.pnlList.Size = new System.Drawing.Size(560, 86);
            this.pnlList.TabIndex = 0;
            // 
            // lblIryoCd
            // 
            this.lblIryoCd.BackColor = System.Drawing.Color.Transparent;
            this.lblIryoCd.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIryoCd.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblIryoCd.Location = new System.Drawing.Point(26, 0);
            this.lblIryoCd.Name = "lblIryoCd";
            this.lblIryoCd.Size = new System.Drawing.Size(118, 24);
            this.lblIryoCd.TabIndex = 101;
            this.lblIryoCd.TabStop = false;
            this.lblIryoCd.Text = "医療機関コード";
            // 
            // iIryoFrom
            // 
            this.iIryoFrom.Location = new System.Drawing.Point(150, 0);
            this.iIryoFrom.Name = "iIryoFrom";
            this.iIryoFrom.Size = new System.Drawing.Size(160, 24);
            this.iIryoFrom.TabIndex = 0;
            // 
            // lblIryoRange
            // 
            this.lblIryoRange.BackColor = System.Drawing.Color.Transparent;
            this.lblIryoRange.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIryoRange.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblIryoRange.Location = new System.Drawing.Point(310, 0);
            this.lblIryoRange.Name = "lblIryoRange";
            this.lblIryoRange.Size = new System.Drawing.Size(20, 24);
            this.lblIryoRange.TabIndex = 102;
            this.lblIryoRange.TabStop = false;
            this.lblIryoRange.Text = "～";
            this.lblIryoRange.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // iIryoTo
            // 
            this.iIryoTo.Location = new System.Drawing.Point(330, 0);
            this.iIryoTo.Name = "iIryoTo";
            this.iIryoTo.Size = new System.Drawing.Size(160, 24);
            this.iIryoTo.TabIndex = 1;
            // 
            // lblKumiCode
            // 
            this.lblKumiCode.BackColor = System.Drawing.Color.Transparent;
            this.lblKumiCode.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKumiCode.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKumiCode.Location = new System.Drawing.Point(26, 31);
            this.lblKumiCode.Name = "lblKumiCode";
            this.lblKumiCode.Size = new System.Drawing.Size(118, 24);
            this.lblKumiCode.TabIndex = 103;
            this.lblKumiCode.TabStop = false;
            this.lblKumiCode.Text = "組コード";
            // 
            // iKumiCode
            // 
            this.iKumiCode.Location = new System.Drawing.Point(150, 31);
            this.iKumiCode.Name = "iKumiCode";
            this.iKumiCode.Size = new System.Drawing.Size(160, 24);
            this.iKumiCode.TabIndex = 2;
            // 
            // lblTaikai
            // 
            this.lblTaikai.BackColor = System.Drawing.Color.Transparent;
            this.lblTaikai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblTaikai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblTaikai.Location = new System.Drawing.Point(26, 62);
            this.lblTaikai.Name = "lblTaikai";
            this.lblTaikai.Size = new System.Drawing.Size(118, 24);
            this.lblTaikai.TabIndex = 104;
            this.lblTaikai.TabStop = false;
            this.lblTaikai.Text = "退会区分";
            // 
            // chkTaikaiNozoku
            // 
            this.chkTaikaiNozoku.Location = new System.Drawing.Point(150, 62);
            this.chkTaikaiNozoku.Name = "chkTaikaiNozoku";
            this.chkTaikaiNozoku.Size = new System.Drawing.Size(200, 24);
            this.chkTaikaiNozoku.TabIndex = 3;
            this.chkTaikaiNozoku.Text = "退会した医療機関を除く";
            this.chkTaikaiNozoku.UseVisualStyleBackColor = false;
            // 
            // pnlJoho
            // 
            this.pnlJoho.BackColor = System.Drawing.Color.Transparent;
            this.pnlJoho.Controls.Add(this.lblIryo);
            this.pnlJoho.Controls.Add(this.iIryo);
            this.pnlJoho.Location = new System.Drawing.Point(0, 24);
            this.pnlJoho.Name = "pnlJoho";
            this.pnlJoho.Size = new System.Drawing.Size(560, 24);
            this.pnlJoho.TabIndex = 1;
            // 
            // lblIryo
            // 
            this.lblIryo.BackColor = System.Drawing.Color.Transparent;
            this.lblIryo.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIryo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblIryo.Location = new System.Drawing.Point(26, 0);
            this.lblIryo.Name = "lblIryo";
            this.lblIryo.Required = true;
            this.lblIryo.Size = new System.Drawing.Size(118, 24);
            this.lblIryo.TabIndex = 105;
            this.lblIryo.TabStop = false;
            this.lblIryo.Text = "医療機関";
            // 
            // iIryo
            // 
            this.iIryo.Location = new System.Drawing.Point(150, 0);
            this.iIryo.Name = "iIryo";
            this.iIryo.PlaceholderText = "選択必須";
            this.iIryo.Size = new System.Drawing.Size(160, 24);
            this.iIryo.TabIndex = 0;
            // 
            // FormOutIryoKikan2
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 24F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackgroundImage = global::App.Properties.Resources.BackgroundWave;
            this.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.ClientSize = new System.Drawing.Size(580, 274);
            this.Controls.Add(this.secBody);
            this.Controls.Add(this.lblHeading);
            this.Controls.Add(this.icoHeading);
            this.Controls.Add(this.funckey);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.KeyPreview = true;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormOutIryoKikan2";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "医療機関一覧表";
            this.Controls.SetChildIndex(this.funckey, 0);
            this.Controls.SetChildIndex(this.icoHeading, 0);
            this.Controls.SetChildIndex(this.lblHeading, 0);
            this.Controls.SetChildIndex(this.secBody, 0);
            this.secBody.ResumeLayout(false);
            this.pnlList.ResumeLayout(false);
            this.pnlJoho.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentSUI.FunctionKeyBar funckey;
        private ComponentSUI.IconBox icoHeading;
        private ComponentSUI.SLabel lblHeading;
        private ComponentSUI.SectionPanel secBody;
        private System.Windows.Forms.Panel pnlList;
        private ComponentSUI.SLabel lblIryoCd;
        private ComponentSUI.STableComboBox iIryoFrom;
        private ComponentSUI.SLabel lblIryoRange;
        private ComponentSUI.STableComboBox iIryoTo;
        private ComponentSUI.SLabel lblKumiCode;
        private ComponentSUI.STableComboBox iKumiCode;
        private ComponentSUI.SLabel lblTaikai;
        private ComponentSUI.SCheckBox chkTaikaiNozoku;
        private System.Windows.Forms.Panel pnlJoho;
        private ComponentSUI.SLabel lblIryo;
        private ComponentSUI.STableComboBox iIryo;
    }
}
