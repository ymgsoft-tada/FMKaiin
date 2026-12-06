
namespace App
{
    partial class FormOutAtenaLabel2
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
            this.lblDest = new ComponentSUI.SLabel();
            this.secDest = new ComponentSUI.SectionPanel();
            this.rdoKaiin = new ComponentSUI.SRadioButton();
            this.rdoIkai = new ComponentSUI.SRadioButton();
            this.rdoIryo = new ComponentSUI.SRadioButton();
            this.pnlKaiin = new System.Windows.Forms.Panel();
            this.lblKaiinCd = new ComponentSUI.SLabel();
            this.iKaiinFrom = new ComponentSUI.STableComboBox();
            this.lblKaiinRange = new ComponentSUI.SLabel();
            this.iKaiinTo = new ComponentSUI.STableComboBox();
            this.lblKaiinKbn = new ComponentSUI.SLabel();
            this.iKaiinKbn = new ComponentSUI.SComboBox();
            this.lblZaiseki = new ComponentSUI.SLabel();
            this.chkZaiseki = new ComponentSUI.SCheckBox();
            this.chkIdo = new ComponentSUI.SCheckBox();
            this.chkTaikai = new ComponentSUI.SCheckBox();
            this.pnlIryo = new System.Windows.Forms.Panel();
            this.lblIryoCd = new ComponentSUI.SLabel();
            this.iIryoFrom = new ComponentSUI.STableComboBox();
            this.lblIryoRange = new ComponentSUI.SLabel();
            this.iIryoTo = new ComponentSUI.STableComboBox();
            this.lblIryoTaikai = new ComponentSUI.SLabel();
            this.chkTaikaiNozoku = new ComponentSUI.SCheckBox();
            this.lblIkai = new ComponentSUI.SLabel();
            this.btnIkaiSelect = new ComponentSUI.SButton();
            this.lblIkaiInfo = new ComponentSUI.SLabel();
            this.lblIkaiOff = new ComponentSUI.SLabel();
            this.lblPrint = new ComponentSUI.SLabel();
            this.lblPos = new ComponentSUI.SLabel();
            this.numRow = new ComponentSUI.SNumberBox();
            this.lblRow = new ComponentSUI.SLabel();
            this.numCol = new ComponentSUI.SNumberBox();
            this.lblCol = new ComponentSUI.SLabel();
            this.lblCopy = new ComponentSUI.SLabel();
            this.numCopy = new ComponentSUI.SNumberBox();
            this.lblMai = new ComponentSUI.SLabel();
            this.secBody.SuspendLayout();
            this.secDest.SuspendLayout();
            this.pnlKaiin.SuspendLayout();
            this.pnlIryo.SuspendLayout();
            this.SuspendLayout();
            // 
            // funckey
            // 
            this.funckey.Location = new System.Drawing.Point(0, 407);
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
            this.lblHeading.Text = "宛名ラベル";
            // 
            // secBody
            // 
            this.secBody.BackColor = System.Drawing.Color.Transparent;
            this.secBody.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secBody.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secBody.Controls.Add(this.lblDest);
            this.secBody.Controls.Add(this.secDest);
            this.secBody.Controls.Add(this.pnlKaiin);
            this.secBody.Controls.Add(this.pnlIryo);
            this.secBody.Controls.Add(this.lblIkai);
            this.secBody.Controls.Add(this.btnIkaiSelect);
            this.secBody.Controls.Add(this.lblIkaiInfo);
            this.secBody.Controls.Add(this.lblIkaiOff);
            this.secBody.Controls.Add(this.lblPrint);
            this.secBody.Controls.Add(this.lblPos);
            this.secBody.Controls.Add(this.numRow);
            this.secBody.Controls.Add(this.lblRow);
            this.secBody.Controls.Add(this.numCol);
            this.secBody.Controls.Add(this.lblCol);
            this.secBody.Controls.Add(this.lblCopy);
            this.secBody.Controls.Add(this.numCopy);
            this.secBody.Controls.Add(this.lblMai);
            this.secBody.CornerRadius = 8;
            this.secBody.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(108)))), ((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(255)))));
            this.secBody.HeaderHeight = 0;
            this.secBody.Location = new System.Drawing.Point(10, 46);
            this.secBody.Name = "secBody";
            this.secBody.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secBody.ShadowSize = 6;
            this.secBody.Size = new System.Drawing.Size(560, 341);
            this.secBody.TabIndex = 0;
            // 
            // lblDest
            // 
            this.lblDest.BackColor = System.Drawing.Color.Transparent;
            this.lblDest.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblDest.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblDest.Location = new System.Drawing.Point(26, 29);
            this.lblDest.Name = "lblDest";
            this.lblDest.Size = new System.Drawing.Size(118, 24);
            this.lblDest.TabIndex = 101;
            this.lblDest.TabStop = false;
            this.lblDest.Text = "宛先";
            // 
            // secDest
            // 
            this.secDest.BackColor = System.Drawing.Color.Transparent;
            this.secDest.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(205)))), ((int)(((byte)(214)))), ((int)(((byte)(226)))));
            this.secDest.Controls.Add(this.rdoKaiin);
            this.secDest.Controls.Add(this.rdoIkai);
            this.secDest.Controls.Add(this.rdoIryo);
            this.secDest.CornerRadius = 6;
            this.secDest.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(120)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secDest.HeaderHeight = 0;
            this.secDest.Location = new System.Drawing.Point(150, 24);
            this.secDest.Name = "secDest";
            this.secDest.Size = new System.Drawing.Size(286, 34);
            this.secDest.TabIndex = 0;
            // 
            // rdoKaiin
            // 
            this.rdoKaiin.Location = new System.Drawing.Point(10, 5);
            this.rdoKaiin.Name = "rdoKaiin";
            this.rdoKaiin.Size = new System.Drawing.Size(66, 24);
            this.rdoKaiin.TabIndex = 0;
            this.rdoKaiin.TabStop = true;
            this.rdoKaiin.Text = "会員";
            this.rdoKaiin.UseVisualStyleBackColor = false;
            // 
            // rdoIkai
            // 
            this.rdoIkai.Location = new System.Drawing.Point(82, 5);
            this.rdoIkai.Name = "rdoIkai";
            this.rdoIkai.Size = new System.Drawing.Size(94, 24);
            this.rdoIkai.TabIndex = 1;
            this.rdoIkai.TabStop = true;
            this.rdoIkai.Text = "参加医会";
            this.rdoIkai.UseVisualStyleBackColor = false;
            // 
            // rdoIryo
            // 
            this.rdoIryo.Location = new System.Drawing.Point(182, 5);
            this.rdoIryo.Name = "rdoIryo";
            this.rdoIryo.Size = new System.Drawing.Size(94, 24);
            this.rdoIryo.TabIndex = 2;
            this.rdoIryo.TabStop = true;
            this.rdoIryo.Text = "医療機関";
            this.rdoIryo.UseVisualStyleBackColor = false;
            // 
            // pnlKaiin
            // 
            this.pnlKaiin.BackColor = System.Drawing.Color.Transparent;
            this.pnlKaiin.Controls.Add(this.lblKaiinCd);
            this.pnlKaiin.Controls.Add(this.iKaiinFrom);
            this.pnlKaiin.Controls.Add(this.lblKaiinRange);
            this.pnlKaiin.Controls.Add(this.iKaiinTo);
            this.pnlKaiin.Controls.Add(this.lblKaiinKbn);
            this.pnlKaiin.Controls.Add(this.iKaiinKbn);
            this.pnlKaiin.Controls.Add(this.lblZaiseki);
            this.pnlKaiin.Controls.Add(this.chkZaiseki);
            this.pnlKaiin.Controls.Add(this.chkIdo);
            this.pnlKaiin.Controls.Add(this.chkTaikai);
            this.pnlKaiin.Location = new System.Drawing.Point(0, 65);
            this.pnlKaiin.Name = "pnlKaiin";
            this.pnlKaiin.Size = new System.Drawing.Size(560, 86);
            this.pnlKaiin.TabIndex = 1;
            // 
            // lblKaiinCd
            // 
            this.lblKaiinCd.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinCd.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinCd.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKaiinCd.Location = new System.Drawing.Point(26, 0);
            this.lblKaiinCd.Name = "lblKaiinCd";
            this.lblKaiinCd.Size = new System.Drawing.Size(118, 24);
            this.lblKaiinCd.TabIndex = 102;
            this.lblKaiinCd.TabStop = false;
            this.lblKaiinCd.Text = "会員コード";
            // 
            // iKaiinFrom
            // 
            this.iKaiinFrom.Location = new System.Drawing.Point(150, 0);
            this.iKaiinFrom.Name = "iKaiinFrom";
            this.iKaiinFrom.Size = new System.Drawing.Size(160, 24);
            this.iKaiinFrom.TabIndex = 0;
            // 
            // lblKaiinRange
            // 
            this.lblKaiinRange.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinRange.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinRange.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblKaiinRange.Location = new System.Drawing.Point(310, 0);
            this.lblKaiinRange.Name = "lblKaiinRange";
            this.lblKaiinRange.Size = new System.Drawing.Size(20, 24);
            this.lblKaiinRange.TabIndex = 103;
            this.lblKaiinRange.TabStop = false;
            this.lblKaiinRange.Text = "～";
            this.lblKaiinRange.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // iKaiinTo
            // 
            this.iKaiinTo.Location = new System.Drawing.Point(330, 0);
            this.iKaiinTo.Name = "iKaiinTo";
            this.iKaiinTo.Size = new System.Drawing.Size(160, 24);
            this.iKaiinTo.TabIndex = 1;
            // 
            // lblKaiinKbn
            // 
            this.lblKaiinKbn.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinKbn.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinKbn.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKaiinKbn.Location = new System.Drawing.Point(26, 31);
            this.lblKaiinKbn.Name = "lblKaiinKbn";
            this.lblKaiinKbn.Size = new System.Drawing.Size(118, 24);
            this.lblKaiinKbn.TabIndex = 104;
            this.lblKaiinKbn.TabStop = false;
            this.lblKaiinKbn.Text = "会員区分";
            // 
            // iKaiinKbn
            // 
            this.iKaiinKbn.ItemHeight = 18;
            this.iKaiinKbn.Location = new System.Drawing.Point(150, 31);
            this.iKaiinKbn.Name = "iKaiinKbn";
            this.iKaiinKbn.Size = new System.Drawing.Size(160, 24);
            this.iKaiinKbn.TabIndex = 2;
            // 
            // lblZaiseki
            // 
            this.lblZaiseki.BackColor = System.Drawing.Color.Transparent;
            this.lblZaiseki.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblZaiseki.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblZaiseki.Location = new System.Drawing.Point(26, 62);
            this.lblZaiseki.Name = "lblZaiseki";
            this.lblZaiseki.Size = new System.Drawing.Size(118, 24);
            this.lblZaiseki.TabIndex = 105;
            this.lblZaiseki.TabStop = false;
            this.lblZaiseki.Text = "在籍区分";
            // 
            // chkZaiseki
            // 
            this.chkZaiseki.Location = new System.Drawing.Point(150, 62);
            this.chkZaiseki.Name = "chkZaiseki";
            this.chkZaiseki.Size = new System.Drawing.Size(66, 24);
            this.chkZaiseki.TabIndex = 3;
            this.chkZaiseki.Text = "在籍";
            this.chkZaiseki.UseVisualStyleBackColor = false;
            // 
            // chkIdo
            // 
            this.chkIdo.Location = new System.Drawing.Point(222, 62);
            this.chkIdo.Name = "chkIdo";
            this.chkIdo.Size = new System.Drawing.Size(66, 24);
            this.chkIdo.TabIndex = 4;
            this.chkIdo.Text = "異動";
            this.chkIdo.UseVisualStyleBackColor = false;
            // 
            // chkTaikai
            // 
            this.chkTaikai.Location = new System.Drawing.Point(294, 62);
            this.chkTaikai.Name = "chkTaikai";
            this.chkTaikai.Size = new System.Drawing.Size(66, 24);
            this.chkTaikai.TabIndex = 5;
            this.chkTaikai.Text = "退会";
            this.chkTaikai.UseVisualStyleBackColor = false;
            // 
            // pnlIryo
            // 
            this.pnlIryo.BackColor = System.Drawing.Color.Transparent;
            this.pnlIryo.Controls.Add(this.lblIryoCd);
            this.pnlIryo.Controls.Add(this.iIryoFrom);
            this.pnlIryo.Controls.Add(this.lblIryoRange);
            this.pnlIryo.Controls.Add(this.iIryoTo);
            this.pnlIryo.Controls.Add(this.lblIryoTaikai);
            this.pnlIryo.Controls.Add(this.chkTaikaiNozoku);
            this.pnlIryo.Location = new System.Drawing.Point(0, 65);
            this.pnlIryo.Name = "pnlIryo";
            this.pnlIryo.Size = new System.Drawing.Size(560, 86);
            this.pnlIryo.TabIndex = 2;
            // 
            // lblIryoCd
            // 
            this.lblIryoCd.BackColor = System.Drawing.Color.Transparent;
            this.lblIryoCd.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIryoCd.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblIryoCd.Location = new System.Drawing.Point(26, 0);
            this.lblIryoCd.Name = "lblIryoCd";
            this.lblIryoCd.Size = new System.Drawing.Size(118, 24);
            this.lblIryoCd.TabIndex = 106;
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
            this.lblIryoRange.TabIndex = 107;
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
            // lblIryoTaikai
            // 
            this.lblIryoTaikai.BackColor = System.Drawing.Color.Transparent;
            this.lblIryoTaikai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIryoTaikai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblIryoTaikai.Location = new System.Drawing.Point(26, 31);
            this.lblIryoTaikai.Name = "lblIryoTaikai";
            this.lblIryoTaikai.Size = new System.Drawing.Size(118, 24);
            this.lblIryoTaikai.TabIndex = 108;
            this.lblIryoTaikai.TabStop = false;
            this.lblIryoTaikai.Text = "退会区分";
            // 
            // chkTaikaiNozoku
            // 
            this.chkTaikaiNozoku.Location = new System.Drawing.Point(150, 31);
            this.chkTaikaiNozoku.Name = "chkTaikaiNozoku";
            this.chkTaikaiNozoku.Size = new System.Drawing.Size(200, 24);
            this.chkTaikaiNozoku.TabIndex = 2;
            this.chkTaikaiNozoku.Text = "退会した医療機関を除く";
            this.chkTaikaiNozoku.UseVisualStyleBackColor = false;
            // 
            // lblIkai
            // 
            this.lblIkai.BackColor = System.Drawing.Color.Transparent;
            this.lblIkai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIkai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblIkai.Location = new System.Drawing.Point(26, 158);
            this.lblIkai.Name = "lblIkai";
            this.lblIkai.Size = new System.Drawing.Size(118, 24);
            this.lblIkai.TabIndex = 109;
            this.lblIkai.TabStop = false;
            this.lblIkai.Text = "参加医会";
            // 
            // btnIkaiSelect
            // 
            this.btnIkaiSelect.Location = new System.Drawing.Point(150, 158);
            this.btnIkaiSelect.Name = "btnIkaiSelect";
            this.btnIkaiSelect.Size = new System.Drawing.Size(80, 24);
            this.btnIkaiSelect.TabIndex = 3;
            this.btnIkaiSelect.Text = "選択…";
            this.btnIkaiSelect.UseVisualStyleBackColor = false;
            // 
            // lblIkaiInfo
            // 
            this.lblIkaiInfo.BackColor = System.Drawing.Color.Transparent;
            this.lblIkaiInfo.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIkaiInfo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblIkaiInfo.Location = new System.Drawing.Point(236, 158);
            this.lblIkaiInfo.Name = "lblIkaiInfo";
            this.lblIkaiInfo.Size = new System.Drawing.Size(298, 24);
            this.lblIkaiInfo.TabIndex = 110;
            this.lblIkaiInfo.TabStop = false;
            this.lblIkaiInfo.Text = "";
            // 
            // lblIkaiOff
            // 
            this.lblIkaiOff.BackColor = System.Drawing.Color.Transparent;
            this.lblIkaiOff.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIkaiOff.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblIkaiOff.Location = new System.Drawing.Point(150, 182);
            this.lblIkaiOff.Name = "lblIkaiOff";
            this.lblIkaiOff.Size = new System.Drawing.Size(384, 24);
            this.lblIkaiOff.TabIndex = 111;
            this.lblIkaiOff.TabStop = false;
            this.lblIkaiOff.Text = "";
            // 
            // lblPrint
            // 
            this.lblPrint.BackColor = System.Drawing.Color.Transparent;
            this.lblPrint.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblPrint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(17)))), ((int)(((byte)(42)))), ((int)(((byte)(74)))));
            this.lblPrint.Location = new System.Drawing.Point(26, 223);
            this.lblPrint.Name = "lblPrint";
            this.lblPrint.Size = new System.Drawing.Size(200, 24);
            this.lblPrint.TabIndex = 112;
            this.lblPrint.TabStop = false;
            this.lblPrint.Text = "印刷設定";
            // 
            // lblPos
            // 
            this.lblPos.BackColor = System.Drawing.Color.Transparent;
            this.lblPos.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblPos.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblPos.Location = new System.Drawing.Point(42, 254);
            this.lblPos.Name = "lblPos";
            this.lblPos.Size = new System.Drawing.Size(102, 24);
            this.lblPos.TabIndex = 113;
            this.lblPos.TabStop = false;
            this.lblPos.Text = "印字開始位置";
            // 
            // numRow
            // 
            this.numRow.Location = new System.Drawing.Point(150, 254);
            this.numRow.Name = "numRow";
            this.numRow.Size = new System.Drawing.Size(50, 24);
            this.numRow.TabIndex = 4;
            // 
            // lblRow
            // 
            this.lblRow.BackColor = System.Drawing.Color.Transparent;
            this.lblRow.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblRow.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblRow.Location = new System.Drawing.Point(203, 254);
            this.lblRow.Name = "lblRow";
            this.lblRow.Size = new System.Drawing.Size(24, 24);
            this.lblRow.TabIndex = 114;
            this.lblRow.TabStop = false;
            this.lblRow.Text = "行";
            // 
            // numCol
            // 
            this.numCol.Location = new System.Drawing.Point(233, 254);
            this.numCol.Name = "numCol";
            this.numCol.Size = new System.Drawing.Size(50, 24);
            this.numCol.TabIndex = 5;
            // 
            // lblCol
            // 
            this.lblCol.BackColor = System.Drawing.Color.Transparent;
            this.lblCol.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblCol.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblCol.Location = new System.Drawing.Point(286, 254);
            this.lblCol.Name = "lblCol";
            this.lblCol.Size = new System.Drawing.Size(24, 24);
            this.lblCol.TabIndex = 115;
            this.lblCol.TabStop = false;
            this.lblCol.Text = "列";
            // 
            // lblCopy
            // 
            this.lblCopy.BackColor = System.Drawing.Color.Transparent;
            this.lblCopy.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblCopy.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblCopy.Location = new System.Drawing.Point(42, 285);
            this.lblCopy.Name = "lblCopy";
            this.lblCopy.Size = new System.Drawing.Size(102, 24);
            this.lblCopy.TabIndex = 116;
            this.lblCopy.TabStop = false;
            this.lblCopy.Text = "繰返し枚数";
            // 
            // numCopy
            // 
            this.numCopy.Location = new System.Drawing.Point(150, 285);
            this.numCopy.Name = "numCopy";
            this.numCopy.Size = new System.Drawing.Size(50, 24);
            this.numCopy.TabIndex = 6;
            // 
            // lblMai
            // 
            this.lblMai.BackColor = System.Drawing.Color.Transparent;
            this.lblMai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblMai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblMai.Location = new System.Drawing.Point(203, 285);
            this.lblMai.Name = "lblMai";
            this.lblMai.Size = new System.Drawing.Size(24, 24);
            this.lblMai.TabIndex = 117;
            this.lblMai.TabStop = false;
            this.lblMai.Text = "枚";
            // 
            // FormOutAtenaLabel2
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 24F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackgroundImage = global::App.Properties.Resources.BackgroundWave;
            this.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.ClientSize = new System.Drawing.Size(580, 473);
            this.Controls.Add(this.secBody);
            this.Controls.Add(this.lblHeading);
            this.Controls.Add(this.icoHeading);
            this.Controls.Add(this.funckey);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.KeyPreview = true;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormOutAtenaLabel2";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "宛名ラベル";
            this.Controls.SetChildIndex(this.funckey, 0);
            this.Controls.SetChildIndex(this.icoHeading, 0);
            this.Controls.SetChildIndex(this.lblHeading, 0);
            this.Controls.SetChildIndex(this.secBody, 0);
            this.secBody.ResumeLayout(false);
            this.secDest.ResumeLayout(false);
            this.pnlKaiin.ResumeLayout(false);
            this.pnlIryo.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentSUI.FunctionKeyBar funckey;
        private ComponentSUI.IconBox icoHeading;
        private ComponentSUI.SLabel lblHeading;
        private ComponentSUI.SectionPanel secBody;
        private ComponentSUI.SLabel lblDest;
        private ComponentSUI.SectionPanel secDest;
        private ComponentSUI.SRadioButton rdoKaiin;
        private ComponentSUI.SRadioButton rdoIkai;
        private ComponentSUI.SRadioButton rdoIryo;
        private System.Windows.Forms.Panel pnlKaiin;
        private ComponentSUI.SLabel lblKaiinCd;
        private ComponentSUI.STableComboBox iKaiinFrom;
        private ComponentSUI.SLabel lblKaiinRange;
        private ComponentSUI.STableComboBox iKaiinTo;
        private ComponentSUI.SLabel lblKaiinKbn;
        private ComponentSUI.SComboBox iKaiinKbn;
        private ComponentSUI.SLabel lblZaiseki;
        private ComponentSUI.SCheckBox chkZaiseki;
        private ComponentSUI.SCheckBox chkIdo;
        private ComponentSUI.SCheckBox chkTaikai;
        private System.Windows.Forms.Panel pnlIryo;
        private ComponentSUI.SLabel lblIryoCd;
        private ComponentSUI.STableComboBox iIryoFrom;
        private ComponentSUI.SLabel lblIryoRange;
        private ComponentSUI.STableComboBox iIryoTo;
        private ComponentSUI.SLabel lblIryoTaikai;
        private ComponentSUI.SCheckBox chkTaikaiNozoku;
        private ComponentSUI.SLabel lblIkai;
        private ComponentSUI.SButton btnIkaiSelect;
        private ComponentSUI.SLabel lblIkaiInfo;
        private ComponentSUI.SLabel lblIkaiOff;
        private ComponentSUI.SLabel lblPrint;
        private ComponentSUI.SLabel lblPos;
        private ComponentSUI.SNumberBox numRow;
        private ComponentSUI.SLabel lblRow;
        private ComponentSUI.SNumberBox numCol;
        private ComponentSUI.SLabel lblCol;
        private ComponentSUI.SLabel lblCopy;
        private ComponentSUI.SNumberBox numCopy;
        private ComponentSUI.SLabel lblMai;
    }
}
