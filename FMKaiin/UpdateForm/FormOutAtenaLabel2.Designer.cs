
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
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormOutAtenaLabel2));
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
			this.pnlKbn = new System.Windows.Forms.Panel();
			this.lblZaiseki = new ComponentSUI.SLabel();
			this.chkZaiseki = new ComponentSUI.SCheckBox();
			this.chkIdo = new ComponentSUI.SCheckBox();
			this.lblSofu = new ComponentSUI.SLabel();
			this.chkAllShisetsu = new ComponentSUI.SCheckBox();
			this.pnlIryo = new System.Windows.Forms.Panel();
			this.lblIryoCd = new ComponentSUI.SLabel();
			this.iIryoFrom = new ComponentSUI.STableComboBox();
			this.lblIryoRange = new ComponentSUI.SLabel();
			this.iIryoTo = new ComponentSUI.STableComboBox();
			this.lblIryoTaikai = new ComponentSUI.SLabel();
			this.chkTaikaiNozoku = new ComponentSUI.SCheckBox();
			this.lblIkai = new ComponentSUI.SLabel();
			this.pnlIkaiMode = new System.Windows.Forms.Panel();
			this.rdoIkaiAny = new ComponentSUI.SRadioButton();
			this.rdoIkaiAll = new ComponentSUI.SRadioButton();
			this.pnlIkaiList = new System.Windows.Forms.Panel();
			this.btnIkaiAll = new ComponentSUI.SButton();
			this.btnIkaiClear = new ComponentSUI.SButton();
			this.lblIkaiInfo = new ComponentSUI.SLabel();
			this.lblPrint = new ComponentSUI.SLabel();
			this.lblPos = new ComponentSUI.SLabel();
			this.lblPaper = new ComponentSUI.SLabel();
			this.cmbPaper = new ComponentSUI.SComboBox();
			this.numRow = new ComponentSUI.SNumberBox();
			this.lblRow = new ComponentSUI.SLabel();
			this.numCol = new ComponentSUI.SNumberBox();
			this.lblCol = new ComponentSUI.SLabel();
			this.lblCopy = new ComponentSUI.SLabel();
			this.numCopy = new ComponentSUI.SNumberBox();
			this.lblMai = new ComponentSUI.SLabel();
			this.iSearch = new ComponentSUI.STextBox();
			this.chkFDup = new ComponentSUI.SCheckBox();
			this.chkFJitaku = new ComponentSUI.SCheckBox();
			this.chkFOff = new ComponentSUI.SCheckBox();
			this.btnSearchClear = new ComponentSUI.SButton();
			this.lblOut = new ComponentSUI.SLabel();
			this.btnOutOn = new ComponentSUI.SButton();
			this.btnOutOff = new ComponentSUI.SButton();
			this.btnDupOff = new ComponentSUI.SButton();
			this.lblIkaiHead = new ComponentSUI.SLabel();
			this.grid = new C1.Win.C1TrueDBGrid.C1TrueDBGrid();
			this.lblCount = new ComponentSUI.SLabel();
			this.secBody.SuspendLayout();
			this.secDest.SuspendLayout();
			this.pnlKaiin.SuspendLayout();
			this.pnlIryo.SuspendLayout();
			this.pnlIkaiMode.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
			this.SuspendLayout();
			// 
			// funckey
			// 
			this.funckey.Location = new System.Drawing.Point(0, 904);
			this.funckey.Name = "funckey";
			this.funckey.Size = new System.Drawing.Size(1362, 66);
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
			this.secBody.Controls.Add(this.pnlIkaiMode);
			this.secBody.Controls.Add(this.pnlIkaiList);
			this.secBody.Controls.Add(this.btnIkaiAll);
			this.secBody.Controls.Add(this.btnIkaiClear);
			this.secBody.Controls.Add(this.lblIkaiInfo);
			this.secBody.Controls.Add(this.lblPrint);
			this.secBody.Controls.Add(this.lblPos);
			this.secBody.Controls.Add(this.lblPaper);
			this.secBody.Controls.Add(this.cmbPaper);
			this.secBody.Controls.Add(this.numRow);
			this.secBody.Controls.Add(this.lblRow);
			this.secBody.Controls.Add(this.numCol);
			this.secBody.Controls.Add(this.lblCol);
			this.secBody.Controls.Add(this.lblCopy);
			this.secBody.Controls.Add(this.numCopy);
			this.secBody.Controls.Add(this.lblMai);
			this.secBody.Controls.Add(this.iSearch);
			this.secBody.Controls.Add(this.chkFDup);
			this.secBody.Controls.Add(this.chkFJitaku);
			this.secBody.Controls.Add(this.chkFOff);
			this.secBody.Controls.Add(this.btnSearchClear);
			this.secBody.Controls.Add(this.lblOut);
			this.secBody.Controls.Add(this.btnOutOn);
			this.secBody.Controls.Add(this.btnOutOff);
			this.secBody.Controls.Add(this.btnDupOff);
			this.secBody.Controls.Add(this.lblIkaiHead);
			this.secBody.Controls.Add(this.grid);
			this.secBody.Controls.Add(this.lblCount);
			this.secBody.CornerRadius = 8;
			this.secBody.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(108)))), ((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(255)))));
			this.secBody.HeaderHeight = 0;
			this.secBody.Location = new System.Drawing.Point(10, 46);
			this.secBody.Name = "secBody";
			this.secBody.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
			this.secBody.ShadowSize = 6;
			this.secBody.Size = new System.Drawing.Size(1342, 838);
			this.secBody.TabIndex = 0;
			// 
			// lblDest
			// 
			this.lblDest.BackColor = System.Drawing.Color.Transparent;
			this.lblDest.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblDest.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblDest.Location = new System.Drawing.Point(16, 21);
			this.lblDest.Name = "lblDest";
			this.lblDest.Size = new System.Drawing.Size(100, 24);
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
			this.secDest.Location = new System.Drawing.Point(120, 16);
			this.secDest.Name = "secDest";
			this.secDest.Size = new System.Drawing.Size(286, 34);
			this.secDest.TabIndex = 0;
			// 
			// rdoKaiin
			// 
			this.rdoKaiin.Location = new System.Drawing.Point(210, 5);
			this.rdoKaiin.Name = "rdoKaiin";
			this.rdoKaiin.Size = new System.Drawing.Size(66, 24);
			this.rdoKaiin.TabIndex = 2;
			this.rdoKaiin.TabStop = true;
			this.rdoKaiin.Text = "会員";
			this.rdoKaiin.UseVisualStyleBackColor = false;
			// 
			// rdoIkai
			// 
			this.rdoIkai.Location = new System.Drawing.Point(10, 5);
			this.rdoIkai.Name = "rdoIkai";
			this.rdoIkai.Size = new System.Drawing.Size(94, 24);
			this.rdoIkai.TabIndex = 0;
			this.rdoIkai.TabStop = true;
			this.rdoIkai.Text = "参加医会";
			this.rdoIkai.UseVisualStyleBackColor = false;
			// 
			// rdoIryo
			// 
			this.rdoIryo.Location = new System.Drawing.Point(110, 5);
			this.rdoIryo.Name = "rdoIryo";
			this.rdoIryo.Size = new System.Drawing.Size(94, 24);
			this.rdoIryo.TabIndex = 1;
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
			this.pnlKaiin.Controls.Add(this.pnlKbn);
			this.pnlKaiin.Controls.Add(this.lblZaiseki);
			this.pnlKaiin.Controls.Add(this.chkZaiseki);
			this.pnlKaiin.Controls.Add(this.chkIdo);
			this.pnlKaiin.Controls.Add(this.lblSofu);
			this.pnlKaiin.Controls.Add(this.chkAllShisetsu);
			this.pnlKaiin.Location = new System.Drawing.Point(0, 58);
			this.pnlKaiin.Name = "pnlKaiin";
			this.pnlKaiin.Size = new System.Drawing.Size(414, 200);
			this.pnlKaiin.TabIndex = 1;
			// 
			// lblKaiinCd
			// 
			this.lblKaiinCd.BackColor = System.Drawing.Color.Transparent;
			this.lblKaiinCd.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblKaiinCd.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblKaiinCd.Location = new System.Drawing.Point(16, 0);
			this.lblKaiinCd.Name = "lblKaiinCd";
			this.lblKaiinCd.Size = new System.Drawing.Size(100, 24);
			this.lblKaiinCd.TabIndex = 102;
			this.lblKaiinCd.TabStop = false;
			this.lblKaiinCd.Text = "会員コード";
			// 
			// iKaiinFrom
			// 
			this.iKaiinFrom.Location = new System.Drawing.Point(120, 0);
			this.iKaiinFrom.Name = "iKaiinFrom";
			this.iKaiinFrom.Size = new System.Drawing.Size(130, 24);
			this.iKaiinFrom.TabIndex = 0;
			// 
			// lblKaiinRange
			// 
			this.lblKaiinRange.BackColor = System.Drawing.Color.Transparent;
			this.lblKaiinRange.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblKaiinRange.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
			this.lblKaiinRange.Location = new System.Drawing.Point(250, 0);
			this.lblKaiinRange.Name = "lblKaiinRange";
			this.lblKaiinRange.Size = new System.Drawing.Size(20, 24);
			this.lblKaiinRange.TabIndex = 103;
			this.lblKaiinRange.TabStop = false;
			this.lblKaiinRange.Text = "～";
			this.lblKaiinRange.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
			// 
			// iKaiinTo
			// 
			this.iKaiinTo.Location = new System.Drawing.Point(270, 0);
			this.iKaiinTo.Name = "iKaiinTo";
			this.iKaiinTo.Size = new System.Drawing.Size(130, 24);
			this.iKaiinTo.TabIndex = 1;
			// 
			// lblKaiinKbn
			// 
			this.lblKaiinKbn.BackColor = System.Drawing.Color.Transparent;
			this.lblKaiinKbn.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblKaiinKbn.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblKaiinKbn.Location = new System.Drawing.Point(16, 31);
			this.lblKaiinKbn.Name = "lblKaiinKbn";
			this.lblKaiinKbn.Size = new System.Drawing.Size(100, 24);
			this.lblKaiinKbn.TabIndex = 104;
			this.lblKaiinKbn.TabStop = false;
			this.lblKaiinKbn.Text = "会員区分";
			// 
			// pnlKbn
			// 
			this.pnlKbn.AutoScroll = true;
			this.pnlKbn.BackColor = System.Drawing.Color.Transparent;
			this.pnlKbn.Location = new System.Drawing.Point(120, 31);
			this.pnlKbn.Name = "pnlKbn";
			this.pnlKbn.Size = new System.Drawing.Size(290, 104);
			this.pnlKbn.TabIndex = 2;
			// 
			// lblZaiseki
			// 
			this.lblZaiseki.BackColor = System.Drawing.Color.Transparent;
			this.lblZaiseki.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblZaiseki.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblZaiseki.Location = new System.Drawing.Point(16, 141);
			this.lblZaiseki.Name = "lblZaiseki";
			this.lblZaiseki.Size = new System.Drawing.Size(100, 24);
			this.lblZaiseki.TabIndex = 105;
			this.lblZaiseki.TabStop = false;
			this.lblZaiseki.Text = "在籍区分";
			// 
			// chkZaiseki
			// 
			this.chkZaiseki.Location = new System.Drawing.Point(120, 141);
			this.chkZaiseki.Name = "chkZaiseki";
			this.chkZaiseki.Size = new System.Drawing.Size(66, 24);
			this.chkZaiseki.TabIndex = 3;
			this.chkZaiseki.Text = "在籍";
			this.chkZaiseki.UseVisualStyleBackColor = false;
			// 
			// chkIdo
			// 
			this.chkIdo.Location = new System.Drawing.Point(192, 141);
			this.chkIdo.Name = "chkIdo";
			this.chkIdo.Size = new System.Drawing.Size(66, 24);
			this.chkIdo.TabIndex = 4;
			this.chkIdo.Text = "異動";
			this.chkIdo.UseVisualStyleBackColor = false;
			// 
			// lblSofu
			// 
			this.lblSofu.BackColor = System.Drawing.Color.Transparent;
			this.lblSofu.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblSofu.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblSofu.Location = new System.Drawing.Point(16, 172);
			this.lblSofu.Name = "lblSofu";
			this.lblSofu.Size = new System.Drawing.Size(100, 24);
			this.lblSofu.TabIndex = 106;
			this.lblSofu.TabStop = false;
			this.lblSofu.Text = "送付先";
			// 
			// chkAllShisetsu
			// 
			this.chkAllShisetsu.Location = new System.Drawing.Point(120, 172);
			this.chkAllShisetsu.Name = "chkAllShisetsu";
			this.chkAllShisetsu.Size = new System.Drawing.Size(240, 24);
			this.chkAllShisetsu.TabIndex = 5;
			this.chkAllShisetsu.Text = "全て医療機関宛てにする";
			this.chkAllShisetsu.UseVisualStyleBackColor = false;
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
			this.pnlIryo.Location = new System.Drawing.Point(0, 58);
			this.pnlIryo.Name = "pnlIryo";
			this.pnlIryo.Size = new System.Drawing.Size(414, 200);
			this.pnlIryo.TabIndex = 2;
			// 
			// lblIryoCd
			// 
			this.lblIryoCd.BackColor = System.Drawing.Color.Transparent;
			this.lblIryoCd.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblIryoCd.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblIryoCd.Location = new System.Drawing.Point(16, 0);
			this.lblIryoCd.Name = "lblIryoCd";
			this.lblIryoCd.Size = new System.Drawing.Size(100, 24);
			this.lblIryoCd.TabIndex = 107;
			this.lblIryoCd.TabStop = false;
			this.lblIryoCd.Text = "医療機関コード";
			// 
			// iIryoFrom
			// 
			this.iIryoFrom.Location = new System.Drawing.Point(120, 0);
			this.iIryoFrom.Name = "iIryoFrom";
			this.iIryoFrom.Size = new System.Drawing.Size(130, 24);
			this.iIryoFrom.TabIndex = 0;
			// 
			// lblIryoRange
			// 
			this.lblIryoRange.BackColor = System.Drawing.Color.Transparent;
			this.lblIryoRange.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblIryoRange.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
			this.lblIryoRange.Location = new System.Drawing.Point(250, 0);
			this.lblIryoRange.Name = "lblIryoRange";
			this.lblIryoRange.Size = new System.Drawing.Size(20, 24);
			this.lblIryoRange.TabIndex = 108;
			this.lblIryoRange.TabStop = false;
			this.lblIryoRange.Text = "～";
			this.lblIryoRange.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
			// 
			// iIryoTo
			// 
			this.iIryoTo.Location = new System.Drawing.Point(270, 0);
			this.iIryoTo.Name = "iIryoTo";
			this.iIryoTo.Size = new System.Drawing.Size(130, 24);
			this.iIryoTo.TabIndex = 1;
			// 
			// lblIryoTaikai
			// 
			this.lblIryoTaikai.BackColor = System.Drawing.Color.Transparent;
			this.lblIryoTaikai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblIryoTaikai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblIryoTaikai.Location = new System.Drawing.Point(16, 31);
			this.lblIryoTaikai.Name = "lblIryoTaikai";
			this.lblIryoTaikai.Size = new System.Drawing.Size(100, 24);
			this.lblIryoTaikai.TabIndex = 109;
			this.lblIryoTaikai.TabStop = false;
			this.lblIryoTaikai.Text = "退会区分";
			// 
			// chkTaikaiNozoku
			// 
			this.chkTaikaiNozoku.Location = new System.Drawing.Point(120, 31);
			this.chkTaikaiNozoku.Name = "chkTaikaiNozoku";
			this.chkTaikaiNozoku.Size = new System.Drawing.Size(220, 24);
			this.chkTaikaiNozoku.TabIndex = 2;
			this.chkTaikaiNozoku.Text = "退会した医療機関を除く";
			this.chkTaikaiNozoku.UseVisualStyleBackColor = false;
			// 
			// lblIkai
			// 
			this.lblIkai.BackColor = System.Drawing.Color.Transparent;
			this.lblIkai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblIkai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(17)))), ((int)(((byte)(42)))), ((int)(((byte)(74)))));
			this.lblIkai.Location = new System.Drawing.Point(16, 268);
			this.lblIkai.Name = "lblIkai";
			this.lblIkai.Size = new System.Drawing.Size(100, 24);
			this.lblIkai.TabIndex = 110;
			this.lblIkai.TabStop = false;
			this.lblIkai.Text = "参加医会";
			// 
			// pnlIkaiMode
			// 
			this.pnlIkaiMode.BackColor = System.Drawing.Color.Transparent;
			this.pnlIkaiMode.Controls.Add(this.rdoIkaiAny);
			this.pnlIkaiMode.Controls.Add(this.rdoIkaiAll);
			this.pnlIkaiMode.Location = new System.Drawing.Point(120, 266);
			this.pnlIkaiMode.Name = "pnlIkaiMode";
			this.pnlIkaiMode.Size = new System.Drawing.Size(288, 28);
			this.pnlIkaiMode.TabIndex = 3;
			// 
			// rdoIkaiAny
			// 
			this.rdoIkaiAny.Location = new System.Drawing.Point(0, 2);
			this.rdoIkaiAny.Name = "rdoIkaiAny";
			this.rdoIkaiAny.Size = new System.Drawing.Size(140, 24);
			this.rdoIkaiAny.TabIndex = 0;
			this.rdoIkaiAny.TabStop = true;
			this.rdoIkaiAny.Text = "いずれかに所属";
			this.rdoIkaiAny.UseVisualStyleBackColor = false;
			// 
			// rdoIkaiAll
			// 
			this.rdoIkaiAll.Location = new System.Drawing.Point(144, 2);
			this.rdoIkaiAll.Name = "rdoIkaiAll";
			this.rdoIkaiAll.Size = new System.Drawing.Size(140, 24);
			this.rdoIkaiAll.TabIndex = 1;
			this.rdoIkaiAll.TabStop = true;
			this.rdoIkaiAll.Text = "すべてに所属";
			this.rdoIkaiAll.UseVisualStyleBackColor = false;
			// 
			// pnlIkaiList
			// 
			this.pnlIkaiList.AutoScroll = true;
			this.pnlIkaiList.BackColor = System.Drawing.Color.White;
			this.pnlIkaiList.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.pnlIkaiList.Location = new System.Drawing.Point(16, 322);
			this.pnlIkaiList.Name = "pnlIkaiList";
			this.pnlIkaiList.Size = new System.Drawing.Size(392, 308);
			this.pnlIkaiList.TabIndex = 4;
			// 
			// btnIkaiAll
			// 
			this.btnIkaiAll.Location = new System.Drawing.Point(16, 638);
			this.btnIkaiAll.Name = "btnIkaiAll";
			this.btnIkaiAll.Size = new System.Drawing.Size(130, 24);
			this.btnIkaiAll.TabIndex = 5;
			this.btnIkaiAll.Text = "医会を全て選択";
			this.btnIkaiAll.UseVisualStyleBackColor = false;
			// 
			// btnIkaiClear
			// 
			this.btnIkaiClear.Location = new System.Drawing.Point(152, 638);
			this.btnIkaiClear.Name = "btnIkaiClear";
			this.btnIkaiClear.Size = new System.Drawing.Size(130, 24);
			this.btnIkaiClear.TabIndex = 6;
			this.btnIkaiClear.Text = "医会を全て解除";
			this.btnIkaiClear.UseVisualStyleBackColor = false;
			// 
			// lblIkaiInfo
			// 
			this.lblIkaiInfo.BackColor = System.Drawing.Color.Transparent;
			this.lblIkaiInfo.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblIkaiInfo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
			this.lblIkaiInfo.Location = new System.Drawing.Point(288, 638);
			this.lblIkaiInfo.Name = "lblIkaiInfo";
			this.lblIkaiInfo.Size = new System.Drawing.Size(120, 24);
			this.lblIkaiInfo.TabIndex = 111;
			this.lblIkaiInfo.TabStop = false;
			// 
			// lblPrint
			// 
			this.lblPrint.BackColor = System.Drawing.Color.Transparent;
			this.lblPrint.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblPrint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(17)))), ((int)(((byte)(42)))), ((int)(((byte)(74)))));
			this.lblPrint.Location = new System.Drawing.Point(16, 676);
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
			this.lblPos.Location = new System.Drawing.Point(16, 735);
			this.lblPos.Name = "lblPos";
			this.lblPos.Size = new System.Drawing.Size(100, 24);
			this.lblPos.TabIndex = 113;
			this.lblPos.TabStop = false;
			this.lblPos.Text = "印字開始位置";
			// 
			// lblPaper
			// 
			this.lblPaper.BackColor = System.Drawing.Color.Transparent;
			this.lblPaper.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblPaper.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblPaper.Location = new System.Drawing.Point(16, 704);
			this.lblPaper.Name = "lblPaper";
			this.lblPaper.Size = new System.Drawing.Size(100, 24);
			this.lblPaper.TabIndex = 120;
			this.lblPaper.TabStop = false;
			this.lblPaper.Text = "用紙";
			// 
			// cmbPaper
			// 
			this.cmbPaper.BorderStyle = System.Windows.Forms.BorderStyle.None;
			this.cmbPaper.ItemHeight = 18;
			this.cmbPaper.Location = new System.Drawing.Point(120, 704);
			this.cmbPaper.Name = "cmbPaper";
			this.cmbPaper.Size = new System.Drawing.Size(288, 24);
			this.cmbPaper.TabIndex = 7;
			// 
			// numRow
			// 
			this.numRow.ContentAlignment = System.Drawing.ContentAlignment.MiddleRight;
			this.numRow.Location = new System.Drawing.Point(120, 735);
			this.numRow.Name = "numRow";
			this.numRow.Size = new System.Drawing.Size(50, 24);
			this.numRow.TabIndex = 8;
			this.numRow.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
			// 
			// lblRow
			// 
			this.lblRow.BackColor = System.Drawing.Color.Transparent;
			this.lblRow.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblRow.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
			this.lblRow.Location = new System.Drawing.Point(173, 735);
			this.lblRow.Name = "lblRow";
			this.lblRow.Size = new System.Drawing.Size(24, 24);
			this.lblRow.TabIndex = 114;
			this.lblRow.TabStop = false;
			this.lblRow.Text = "行";
			// 
			// numCol
			// 
			this.numCol.ContentAlignment = System.Drawing.ContentAlignment.MiddleRight;
			this.numCol.Location = new System.Drawing.Point(203, 735);
			this.numCol.Name = "numCol";
			this.numCol.Size = new System.Drawing.Size(50, 24);
			this.numCol.TabIndex = 9;
			this.numCol.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
			// 
			// lblCol
			// 
			this.lblCol.BackColor = System.Drawing.Color.Transparent;
			this.lblCol.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblCol.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
			this.lblCol.Location = new System.Drawing.Point(256, 735);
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
			this.lblCopy.Location = new System.Drawing.Point(16, 766);
			this.lblCopy.Name = "lblCopy";
			this.lblCopy.Size = new System.Drawing.Size(100, 24);
			this.lblCopy.TabIndex = 116;
			this.lblCopy.TabStop = false;
			this.lblCopy.Text = "繰返し枚数";
			// 
			// numCopy
			// 
			this.numCopy.ContentAlignment = System.Drawing.ContentAlignment.MiddleRight;
			this.numCopy.Location = new System.Drawing.Point(120, 766);
			this.numCopy.Name = "numCopy";
			this.numCopy.Size = new System.Drawing.Size(50, 24);
			this.numCopy.TabIndex = 10;
			this.numCopy.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
			// 
			// lblMai
			// 
			this.lblMai.BackColor = System.Drawing.Color.Transparent;
			this.lblMai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblMai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
			this.lblMai.Location = new System.Drawing.Point(173, 766);
			this.lblMai.Name = "lblMai";
			this.lblMai.Size = new System.Drawing.Size(24, 24);
			this.lblMai.TabIndex = 117;
			this.lblMai.TabStop = false;
			this.lblMai.Text = "枚";
			// 
			// iSearch
			// 
			this.iSearch.Location = new System.Drawing.Point(424, 16);
			this.iSearch.Name = "iSearch";
			this.iSearch.PlaceholderText = "コード・氏名・医療機関で検索";
			this.iSearch.Size = new System.Drawing.Size(230, 24);
			this.iSearch.TabIndex = 11;
			// 
			// chkFDup
			// 
			this.chkFDup.Location = new System.Drawing.Point(664, 16);
			this.chkFDup.Name = "chkFDup";
			this.chkFDup.Size = new System.Drawing.Size(100, 24);
			this.chkFDup.TabIndex = 12;
			this.chkFDup.Text = "重複のみ";
			this.chkFDup.UseVisualStyleBackColor = false;
			// 
			// chkFJitaku
			// 
			this.chkFJitaku.Location = new System.Drawing.Point(768, 16);
			this.chkFJitaku.Name = "chkFJitaku";
			this.chkFJitaku.Size = new System.Drawing.Size(130, 24);
			this.chkFJitaku.TabIndex = 13;
			this.chkFJitaku.Text = "自宅宛てのみ";
			this.chkFJitaku.UseVisualStyleBackColor = false;
			// 
			// chkFOff
			// 
			this.chkFOff.Location = new System.Drawing.Point(902, 16);
			this.chkFOff.Name = "chkFOff";
			this.chkFOff.Size = new System.Drawing.Size(160, 24);
			this.chkFOff.TabIndex = 14;
			this.chkFOff.Text = "出力しない行のみ";
			this.chkFOff.UseVisualStyleBackColor = false;
			// 
			// btnSearchClear
			// 
			this.btnSearchClear.Location = new System.Drawing.Point(1068, 16);
			this.btnSearchClear.Name = "btnSearchClear";
			this.btnSearchClear.Size = new System.Drawing.Size(100, 24);
			this.btnSearchClear.TabIndex = 15;
			this.btnSearchClear.Text = "検索クリア";
			this.btnSearchClear.UseVisualStyleBackColor = false;
			// 
			// lblOut
			// 
			this.lblOut.BackColor = System.Drawing.Color.Transparent;
			this.lblOut.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblOut.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
			this.lblOut.Location = new System.Drawing.Point(424, 46);
			this.lblOut.Name = "lblOut";
			this.lblOut.Size = new System.Drawing.Size(200, 24);
			this.lblOut.TabIndex = 119;
			this.lblOut.TabStop = false;
			this.lblOut.Text = "表示中の行の出力チェック";
			// 
			// btnOutOn
			// 
			this.btnOutOn.Location = new System.Drawing.Point(628, 46);
			this.btnOutOn.Name = "btnOutOn";
			this.btnOutOn.Size = new System.Drawing.Size(100, 24);
			this.btnOutOn.TabIndex = 16;
			this.btnOutOn.Text = "全て付ける";
			this.btnOutOn.UseVisualStyleBackColor = false;
			// 
			// btnOutOff
			// 
			this.btnOutOff.Location = new System.Drawing.Point(734, 46);
			this.btnOutOff.Name = "btnOutOff";
			this.btnOutOff.Size = new System.Drawing.Size(100, 24);
			this.btnOutOff.TabIndex = 17;
			this.btnOutOff.Text = "全て外す";
			this.btnOutOff.UseVisualStyleBackColor = false;
			// 
			// btnDupOff
			// 
			this.btnDupOff.Location = new System.Drawing.Point(840, 46);
			this.btnDupOff.Name = "btnDupOff";
			this.btnDupOff.Size = new System.Drawing.Size(190, 24);
			this.btnDupOff.TabIndex = 18;
			this.btnDupOff.Text = "重複の2行目以降を外す";
			this.btnDupOff.UseVisualStyleBackColor = false;
			// 
			// lblIkaiHead
			// 
			this.lblIkaiHead.BackColor = System.Drawing.Color.Transparent;
			this.lblIkaiHead.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblIkaiHead.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
			this.lblIkaiHead.Location = new System.Drawing.Point(16, 296);
			this.lblIkaiHead.Name = "lblIkaiHead";
			this.lblIkaiHead.Size = new System.Drawing.Size(392, 24);
			this.lblIkaiHead.TabIndex = 112;
			this.lblIkaiHead.TabStop = false;
			// 
			// grid
			// 
			this.grid.CaptionHeight = 16;
			this.grid.GroupByCaption = "列でグループ化するには、ここに列ヘッダをドラッグします。";
			this.grid.Images.Add(((System.Drawing.Image)(resources.GetObject("grid.Images"))));
			this.grid.Location = new System.Drawing.Point(424, 78);
			this.grid.Name = "grid";
			this.grid.PreviewInfo.Caption = "印刷プレビューウィンドウ";
			this.grid.PreviewInfo.Location = new System.Drawing.Point(0, 0);
			this.grid.PreviewInfo.Size = new System.Drawing.Size(0, 0);
			this.grid.PreviewInfo.ZoomFactor = 75D;
			this.grid.PrintInfo.MeasurementDevice = C1.Win.C1TrueDBGrid.PrintInfo.MeasurementDeviceEnum.Screen;
			this.grid.PrintInfo.MeasurementPrinterName = null;
			this.grid.PrintInfo.PageSettings = ((System.Drawing.Printing.PageSettings)(resources.GetObject("grid.PrintInfo.PageSettings")));
			this.grid.PropBag = resources.GetString("grid.PropBag");
			this.grid.RowHeight = 14;
			this.grid.Size = new System.Drawing.Size(902, 712);
			this.grid.TabIndex = 19;
			this.grid.UseCompatibleTextRendering = false;
			// 
			// lblCount
			// 
			this.lblCount.BackColor = System.Drawing.Color.Transparent;
			this.lblCount.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblCount.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
			this.lblCount.Location = new System.Drawing.Point(424, 798);
			this.lblCount.Name = "lblCount";
			this.lblCount.Size = new System.Drawing.Size(902, 24);
			this.lblCount.TabIndex = 118;
			this.lblCount.TabStop = false;
			// 
			// FormOutAtenaLabel2
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 20F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackgroundImage = global::App.Properties.Resources.BackgroundWave;
			this.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
			this.ClientSize = new System.Drawing.Size(1362, 970);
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
			this.pnlIkaiMode.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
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
        private System.Windows.Forms.Panel pnlKbn;
        private ComponentSUI.SLabel lblZaiseki;
        private ComponentSUI.SCheckBox chkZaiseki;
        private ComponentSUI.SCheckBox chkIdo;
        private ComponentSUI.SLabel lblSofu;
        private ComponentSUI.SCheckBox chkAllShisetsu;
        private System.Windows.Forms.Panel pnlIryo;
        private ComponentSUI.SLabel lblIryoCd;
        private ComponentSUI.STableComboBox iIryoFrom;
        private ComponentSUI.SLabel lblIryoRange;
        private ComponentSUI.STableComboBox iIryoTo;
        private ComponentSUI.SLabel lblIryoTaikai;
        private ComponentSUI.SCheckBox chkTaikaiNozoku;
        private ComponentSUI.SLabel lblIkai;
        private System.Windows.Forms.Panel pnlIkaiMode;
        private ComponentSUI.SRadioButton rdoIkaiAny;
        private ComponentSUI.SRadioButton rdoIkaiAll;
        private System.Windows.Forms.Panel pnlIkaiList;
        private ComponentSUI.SButton btnIkaiAll;
        private ComponentSUI.SButton btnIkaiClear;
        private ComponentSUI.SLabel lblIkaiInfo;
        private ComponentSUI.SLabel lblPrint;
        private ComponentSUI.SLabel lblPos;
        private ComponentSUI.SLabel lblPaper;
        private ComponentSUI.SComboBox cmbPaper;
        private ComponentSUI.SNumberBox numRow;
        private ComponentSUI.SLabel lblRow;
        private ComponentSUI.SNumberBox numCol;
        private ComponentSUI.SLabel lblCol;
        private ComponentSUI.SLabel lblCopy;
        private ComponentSUI.SNumberBox numCopy;
        private ComponentSUI.SLabel lblMai;
        private ComponentSUI.STextBox iSearch;
        private ComponentSUI.SCheckBox chkFDup;
        private ComponentSUI.SCheckBox chkFJitaku;
        private ComponentSUI.SCheckBox chkFOff;
        private ComponentSUI.SButton btnSearchClear;
        private ComponentSUI.SLabel lblOut;
        private ComponentSUI.SButton btnOutOn;
        private ComponentSUI.SButton btnOutOff;
        private ComponentSUI.SButton btnDupOff;
        private ComponentSUI.SLabel lblIkaiHead;
        private C1.Win.C1TrueDBGrid.C1TrueDBGrid grid;
        private ComponentSUI.SLabel lblCount;
    }
}
