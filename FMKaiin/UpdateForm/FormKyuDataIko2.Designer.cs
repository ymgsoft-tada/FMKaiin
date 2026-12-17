
namespace App
{
    partial class FormKyuDataIko2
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
            this.icoHeading = new ComponentSUI.IconBox();
            this.lblHeading = new ComponentSUI.SLabel();
            this.secBody = new ComponentSUI.SectionPanel();
            this.tabMain = new ComponentSUI.STabControl();
            this.tabKaihi = new System.Windows.Forms.TabPage();
            this.lblKaihi1 = new ComponentSUI.SLabel();
            this.iFileKaihi1 = new ComponentSUI.SFileSelect();
            this.lblKaihi1Ex = new ComponentSUI.SLabel();
            this.lblKaihi2 = new ComponentSUI.SLabel();
            this.iFileKaihi2 = new ComponentSUI.SFileSelect();
            this.lblKaihi2Ex = new ComponentSUI.SLabel();
            this.lblGunKoza = new ComponentSUI.SLabel();
            this.iFileGunKoza = new ComponentSUI.SFileSelect();
            this.lblGunKozaEx = new ComponentSUI.SLabel();
            this.lblGunIkai = new ComponentSUI.SLabel();
            this.iFileGunIkai = new ComponentSUI.SFileSelect();
            this.lblGunIkaiEx = new ComponentSUI.SLabel();
            this.lblZokusei = new ComponentSUI.SLabel();
            this.iFileZokusei = new ComponentSUI.SFileSelect();
            this.lblZokuseiEx = new ComponentSUI.SLabel();
            this.lblKaihiNote = new ComponentSUI.SLabel();
            this.chkClearKaihi = new ComponentSUI.SCheckBox();
            this.btnKaihiCheck = new ComponentSUI.SButton();
            this.btnKaihiExec = new ComponentSUI.SButton();
            this.tabIryoKikan = new System.Windows.Forms.TabPage();
            this.lblIryoKikan = new ComponentSUI.SLabel();
            this.iFileIryoKikan = new ComponentSUI.SFileSelect();
            this.lblIryoKikanEx = new ComponentSUI.SLabel();
            this.lblYomikae = new ComponentSUI.SLabel();
            this.iFileYomikae = new ComponentSUI.SFileSelect();
            this.lblYomikaeEx = new ComponentSUI.SLabel();
            this.chkClearIryoKikan = new ComponentSUI.SCheckBox();
            this.btnIryoKikanCheck = new ComponentSUI.SButton();
            this.btnIryoKikanExec = new ComponentSUI.SButton();
            this.tabKaiin = new System.Windows.Forms.TabPage();
            this.lblKaiinExcel = new ComponentSUI.SLabel();
            this.iFileKaiinExcel = new ComponentSUI.SFileSelect();
            this.lblKaiinExcelEx = new ComponentSUI.SLabel();
            this.lblKaiinText = new ComponentSUI.SLabel();
            this.iFileKaiinText = new ComponentSUI.SFileSelect();
            this.lblKaiinTextEx = new ComponentSUI.SLabel();
            this.lblKaiinYomikae = new ComponentSUI.SLabel();
            this.iFileKaiinYomikae = new ComponentSUI.SFileSelect();
            this.lblKaiinYomikaeEx = new ComponentSUI.SLabel();
            this.chkClearKaiin = new ComponentSUI.SCheckBox();
            this.btnKaiinCheck = new ComponentSUI.SButton();
            this.btnKaiinExec = new ComponentSUI.SButton();
            this.tabSankaIkai = new System.Windows.Forms.TabPage();
            this.lblSankaIkai = new ComponentSUI.SLabel();
            this.iFileSankaIkai = new ComponentSUI.SFileSelect();
            this.lblSankaIkaiEx = new ComponentSUI.SLabel();
            this.lblShiharai = new ComponentSUI.SLabel();
            this.iFileShiharai = new ComponentSUI.SFileSelect();
            this.lblShiharaiEx = new ComponentSUI.SLabel();
            this.lblSankaIkaiNote = new ComponentSUI.SLabel();
            this.btnSankaIkaiCheck = new ComponentSUI.SButton();
            this.btnSankaIkaiExec = new ComponentSUI.SButton();
            this.btnClose = new ComponentSUI.SButton();
            this.secBody.SuspendLayout();
            this.tabMain.SuspendLayout();
            this.tabKaihi.SuspendLayout();
            this.tabIryoKikan.SuspendLayout();
            this.tabKaiin.SuspendLayout();
            this.tabSankaIkai.SuspendLayout();
            this.SuspendLayout();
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
            this.lblHeading.Text = "旧データ移行";
            // 
            // secBody
            // 
            this.secBody.BackColor = System.Drawing.Color.Transparent;
            this.secBody.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secBody.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secBody.Controls.Add(this.tabMain);
            this.secBody.CornerRadius = 8;
            this.secBody.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(108)))), ((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(255)))));
            this.secBody.HeaderHeight = 0;
            this.secBody.Location = new System.Drawing.Point(10, 46);
            this.secBody.Name = "secBody";
            this.secBody.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secBody.ShadowSize = 6;
            this.secBody.Size = new System.Drawing.Size(840, 468);
            this.secBody.TabIndex = 0;
            // 
            // tabMain
            // 
            this.tabMain.Controls.Add(this.tabKaihi);
            this.tabMain.Controls.Add(this.tabIryoKikan);
            this.tabMain.Controls.Add(this.tabKaiin);
            this.tabMain.Controls.Add(this.tabSankaIkai);
            this.tabMain.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.tabMain.Location = new System.Drawing.Point(16, 16);
            this.tabMain.Name = "tabMain";
            this.tabMain.Padding = new System.Drawing.Point(16, 6);
            this.tabMain.SelectedIndex = 0;
            this.tabMain.Size = new System.Drawing.Size(808, 430);
            this.tabMain.TabIndex = 0;
            // 
            // tabKaihi
            // 
            this.tabKaihi.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(246)))), ((int)(((byte)(249)))), ((int)(((byte)(253)))));
            this.tabKaihi.Controls.Add(this.lblKaihi1);
            this.tabKaihi.Controls.Add(this.iFileKaihi1);
            this.tabKaihi.Controls.Add(this.lblKaihi1Ex);
            this.tabKaihi.Controls.Add(this.lblKaihi2);
            this.tabKaihi.Controls.Add(this.iFileKaihi2);
            this.tabKaihi.Controls.Add(this.lblKaihi2Ex);
            this.tabKaihi.Controls.Add(this.lblGunKoza);
            this.tabKaihi.Controls.Add(this.iFileGunKoza);
            this.tabKaihi.Controls.Add(this.lblGunKozaEx);
            this.tabKaihi.Controls.Add(this.lblGunIkai);
            this.tabKaihi.Controls.Add(this.iFileGunIkai);
            this.tabKaihi.Controls.Add(this.lblGunIkaiEx);
            this.tabKaihi.Controls.Add(this.lblZokusei);
            this.tabKaihi.Controls.Add(this.iFileZokusei);
            this.tabKaihi.Controls.Add(this.lblZokuseiEx);
            this.tabKaihi.Controls.Add(this.lblKaihiNote);
            this.tabKaihi.Controls.Add(this.chkClearKaihi);
            this.tabKaihi.Controls.Add(this.btnKaihiCheck);
            this.tabKaihi.Controls.Add(this.btnKaihiExec);
            this.tabKaihi.Location = new System.Drawing.Point(1, 33);
            this.tabKaihi.Name = "tabKaihi";
            this.tabKaihi.Size = new System.Drawing.Size(806, 396);
            this.tabKaihi.TabIndex = 0;
            this.tabKaihi.Text = "会費・医会会費";
            // 
            // lblKaihi1
            // 
            this.lblKaihi1.BackColor = System.Drawing.Color.Transparent;
            this.lblKaihi1.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaihi1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKaihi1.Location = new System.Drawing.Point(14, 20);
            this.lblKaihi1.Name = "lblKaihi1";
            this.lblKaihi1.Size = new System.Drawing.Size(240, 24);
            this.lblKaihi1.TabIndex = 100;
            this.lblKaihi1.TabStop = false;
            this.lblKaihi1.Text = "会費（区分1）Excel";
            // 
            // iFileKaihi1
            // 
            this.iFileKaihi1.FileFilter = "Excelファイル|*.xlsx;*.xls";
            this.iFileKaihi1.Location = new System.Drawing.Point(260, 20);
            this.iFileKaihi1.Name = "iFileKaihi1";
            this.iFileKaihi1.Size = new System.Drawing.Size(532, 24);
            this.iFileKaihi1.TabIndex = 0;
            // 
            // lblKaihi1Ex
            // 
            this.lblKaihi1Ex.BackColor = System.Drawing.Color.Transparent;
            this.lblKaihi1Ex.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaihi1Ex.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblKaihi1Ex.Location = new System.Drawing.Point(260, 46);
            this.lblKaihi1Ex.Name = "lblKaihi1Ex";
            this.lblKaihi1Ex.Size = new System.Drawing.Size(532, 18);
            this.lblKaihi1Ex.TabIndex = 101;
            this.lblKaihi1Ex.TabStop = false;
            this.lblKaihi1Ex.Text = "例: 20261130_会費種別_区分1_銀行あり.xlsx（「銀行あり」の方）";
            // 
            // lblKaihi2
            // 
            this.lblKaihi2.BackColor = System.Drawing.Color.Transparent;
            this.lblKaihi2.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaihi2.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKaihi2.Location = new System.Drawing.Point(14, 72);
            this.lblKaihi2.Name = "lblKaihi2";
            this.lblKaihi2.Size = new System.Drawing.Size(240, 24);
            this.lblKaihi2.TabIndex = 102;
            this.lblKaihi2.TabStop = false;
            this.lblKaihi2.Text = "医会会費（区分2）Excel";
            // 
            // iFileKaihi2
            // 
            this.iFileKaihi2.FileFilter = "Excelファイル|*.xlsx;*.xls";
            this.iFileKaihi2.Location = new System.Drawing.Point(260, 72);
            this.iFileKaihi2.Name = "iFileKaihi2";
            this.iFileKaihi2.Size = new System.Drawing.Size(532, 24);
            this.iFileKaihi2.TabIndex = 1;
            // 
            // lblKaihi2Ex
            // 
            this.lblKaihi2Ex.BackColor = System.Drawing.Color.Transparent;
            this.lblKaihi2Ex.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaihi2Ex.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblKaihi2Ex.Location = new System.Drawing.Point(260, 98);
            this.lblKaihi2Ex.Name = "lblKaihi2Ex";
            this.lblKaihi2Ex.Size = new System.Drawing.Size(532, 18);
            this.lblKaihi2Ex.TabIndex = 103;
            this.lblKaihi2Ex.TabStop = false;
            this.lblKaihi2Ex.Text = "例: 20261130_会費種別_区分2_銀行あり.xlsx（「銀行あり」の方）";
            // 
            // lblGunKoza
            // 
            this.lblGunKoza.BackColor = System.Drawing.Color.Transparent;
            this.lblGunKoza.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblGunKoza.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblGunKoza.Location = new System.Drawing.Point(14, 124);
            this.lblGunKoza.Name = "lblGunKoza";
            this.lblGunKoza.Size = new System.Drawing.Size(240, 24);
            this.lblGunKoza.TabIndex = 104;
            this.lblGunKoza.TabStop = false;
            this.lblGunKoza.Text = "引落口座別集計表 Excel";
            // 
            // iFileGunKoza
            // 
            this.iFileGunKoza.FileFilter = "Excelファイル|*.xlsx;*.xls";
            this.iFileGunKoza.Location = new System.Drawing.Point(260, 124);
            this.iFileGunKoza.Name = "iFileGunKoza";
            this.iFileGunKoza.Size = new System.Drawing.Size(532, 24);
            this.iFileGunKoza.TabIndex = 2;
            // 
            // lblGunKozaEx
            // 
            this.lblGunKozaEx.BackColor = System.Drawing.Color.Transparent;
            this.lblGunKozaEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblGunKozaEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblGunKozaEx.Location = new System.Drawing.Point(260, 150);
            this.lblGunKozaEx.Name = "lblGunKozaEx";
            this.lblGunKozaEx.Size = new System.Drawing.Size(532, 18);
            this.lblGunKozaEx.TabIndex = 105;
            this.lblGunKozaEx.TabStop = false;
            this.lblGunKozaEx.Text = "例: 引落口座別集計表(会費群確認).xlsx";
            // 
            // lblGunIkai
            // 
            this.lblGunIkai.BackColor = System.Drawing.Color.Transparent;
            this.lblGunIkai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblGunIkai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblGunIkai.Location = new System.Drawing.Point(14, 176);
            this.lblGunIkai.Name = "lblGunIkai";
            this.lblGunIkai.Size = new System.Drawing.Size(240, 24);
            this.lblGunIkai.TabIndex = 106;
            this.lblGunIkai.TabStop = false;
            this.lblGunIkai.Text = "所属医会別引落集計表 Excel";
            // 
            // iFileGunIkai
            // 
            this.iFileGunIkai.FileFilter = "Excelファイル|*.xlsx;*.xls";
            this.iFileGunIkai.Location = new System.Drawing.Point(260, 176);
            this.iFileGunIkai.Name = "iFileGunIkai";
            this.iFileGunIkai.Size = new System.Drawing.Size(532, 24);
            this.iFileGunIkai.TabIndex = 3;
            // 
            // lblGunIkaiEx
            // 
            this.lblGunIkaiEx.BackColor = System.Drawing.Color.Transparent;
            this.lblGunIkaiEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblGunIkaiEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblGunIkaiEx.Location = new System.Drawing.Point(260, 202);
            this.lblGunIkaiEx.Name = "lblGunIkaiEx";
            this.lblGunIkaiEx.Size = new System.Drawing.Size(532, 18);
            this.lblGunIkaiEx.TabIndex = 107;
            this.lblGunIkaiEx.TabStop = false;
            this.lblGunIkaiEx.Text = "例: 所属医会別引落集計表202611.xlsx";
            // 
            // lblZokusei
            // 
            this.lblZokusei.BackColor = System.Drawing.Color.Transparent;
            this.lblZokusei.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblZokusei.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblZokusei.Location = new System.Drawing.Point(14, 228);
            this.lblZokusei.Name = "lblZokusei";
            this.lblZokusei.Size = new System.Drawing.Size(240, 24);
            this.lblZokusei.TabIndex = 108;
            this.lblZokusei.TabStop = false;
            this.lblZokusei.Text = "会費属性 CSV";
            // 
            // iFileZokusei
            // 
            this.iFileZokusei.FileFilter = "CSVファイル|*.csv|すべてのファイル|*.*";
            this.iFileZokusei.Location = new System.Drawing.Point(260, 228);
            this.iFileZokusei.Name = "iFileZokusei";
            this.iFileZokusei.Size = new System.Drawing.Size(532, 24);
            this.iFileZokusei.TabIndex = 4;
            // 
            // lblZokuseiEx
            // 
            this.lblZokuseiEx.BackColor = System.Drawing.Color.Transparent;
            this.lblZokuseiEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblZokuseiEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblZokuseiEx.Location = new System.Drawing.Point(260, 254);
            this.lblZokuseiEx.Name = "lblZokuseiEx";
            this.lblZokuseiEx.Size = new System.Drawing.Size(532, 18);
            this.lblZokuseiEx.TabIndex = 109;
            this.lblZokuseiEx.TabStop = false;
            this.lblZokuseiEx.Text = "例: 補助\\会費属性.csv";
            // 
            // lblKaihiNote
            // 
            this.lblKaihiNote.BackColor = System.Drawing.Color.Transparent;
            this.lblKaihiNote.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaihiNote.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblKaihiNote.Location = new System.Drawing.Point(14, 288);
            this.lblKaihiNote.Name = "lblKaihiNote";
            this.lblKaihiNote.Size = new System.Drawing.Size(778, 24);
            this.lblKaihiNote.TabIndex = 110;
            this.lblKaihiNote.TabStop = false;
            this.lblKaihiNote.Text = "※ 集計表の2つは同じ月のものを組で指定します。集計表と会費属性は省略できます。";
            // 
            // chkClearKaihi
            // 
            this.chkClearKaihi.Location = new System.Drawing.Point(260, 319);
            this.chkClearKaihi.Name = "chkClearKaihi";
            this.chkClearKaihi.Size = new System.Drawing.Size(532, 24);
            this.chkClearKaihi.TabIndex = 5;
            this.chkClearKaihi.Text = "移行前に会費データをクリアする（指定したファイルと同じ会費区分）";
            this.chkClearKaihi.UseVisualStyleBackColor = false;
            // 
            // btnKaihiCheck
            // 
            this.btnKaihiCheck.Location = new System.Drawing.Point(586, 352);
            this.btnKaihiCheck.Name = "btnKaihiCheck";
            this.btnKaihiCheck.Size = new System.Drawing.Size(100, 28);
            this.btnKaihiCheck.TabIndex = 6;
            this.btnKaihiCheck.Text = "突合";
            this.btnKaihiCheck.UseVisualStyleBackColor = false;
            // 
            // btnKaihiExec
            // 
            this.btnKaihiExec.Location = new System.Drawing.Point(692, 352);
            this.btnKaihiExec.Name = "btnKaihiExec";
            this.btnKaihiExec.Size = new System.Drawing.Size(100, 28);
            this.btnKaihiExec.TabIndex = 7;
            this.btnKaihiExec.Text = "移行";
            this.btnKaihiExec.UseVisualStyleBackColor = false;
            // 
            // tabIryoKikan
            // 
            this.tabIryoKikan.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(246)))), ((int)(((byte)(249)))), ((int)(((byte)(253)))));
            this.tabIryoKikan.Controls.Add(this.lblIryoKikan);
            this.tabIryoKikan.Controls.Add(this.iFileIryoKikan);
            this.tabIryoKikan.Controls.Add(this.lblIryoKikanEx);
            this.tabIryoKikan.Controls.Add(this.lblYomikae);
            this.tabIryoKikan.Controls.Add(this.iFileYomikae);
            this.tabIryoKikan.Controls.Add(this.lblYomikaeEx);
            this.tabIryoKikan.Controls.Add(this.chkClearIryoKikan);
            this.tabIryoKikan.Controls.Add(this.btnIryoKikanCheck);
            this.tabIryoKikan.Controls.Add(this.btnIryoKikanExec);
            this.tabIryoKikan.Location = new System.Drawing.Point(1, 33);
            this.tabIryoKikan.Name = "tabIryoKikan";
            this.tabIryoKikan.Size = new System.Drawing.Size(806, 396);
            this.tabIryoKikan.TabIndex = 1;
            this.tabIryoKikan.Text = "医療機関";
            // 
            // lblIryoKikan
            // 
            this.lblIryoKikan.BackColor = System.Drawing.Color.Transparent;
            this.lblIryoKikan.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIryoKikan.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblIryoKikan.Location = new System.Drawing.Point(14, 20);
            this.lblIryoKikan.Name = "lblIryoKikan";
            this.lblIryoKikan.Required = true;
            this.lblIryoKikan.Size = new System.Drawing.Size(240, 24);
            this.lblIryoKikan.TabIndex = 100;
            this.lblIryoKikan.TabStop = false;
            this.lblIryoKikan.Text = "医療機関 テキスト";
            // 
            // iFileIryoKikan
            // 
            this.iFileIryoKikan.FileFilter = "テキストファイル|*.txt;*.csv|すべてのファイル|*.*";
            this.iFileIryoKikan.Location = new System.Drawing.Point(260, 20);
            this.iFileIryoKikan.Name = "iFileIryoKikan";
            this.iFileIryoKikan.PlaceholderText = "入力必須";
            this.iFileIryoKikan.Size = new System.Drawing.Size(532, 24);
            this.iFileIryoKikan.TabIndex = 0;
            // 
            // lblIryoKikanEx
            // 
            this.lblIryoKikanEx.BackColor = System.Drawing.Color.Transparent;
            this.lblIryoKikanEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIryoKikanEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblIryoKikanEx.Location = new System.Drawing.Point(260, 46);
            this.lblIryoKikanEx.Name = "lblIryoKikanEx";
            this.lblIryoKikanEx.Size = new System.Drawing.Size(532, 18);
            this.lblIryoKikanEx.TabIndex = 101;
            this.lblIryoKikanEx.TabStop = false;
            this.lblIryoKikanEx.Text = "例: 医療機関M.txt";
            // 
            // lblYomikae
            // 
            this.lblYomikae.BackColor = System.Drawing.Color.Transparent;
            this.lblYomikae.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblYomikae.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblYomikae.Location = new System.Drawing.Point(14, 72);
            this.lblYomikae.Name = "lblYomikae";
            this.lblYomikae.Required = true;
            this.lblYomikae.Size = new System.Drawing.Size(240, 24);
            this.lblYomikae.TabIndex = 102;
            this.lblYomikae.TabStop = false;
            this.lblYomikae.Text = "診療科目読み替え CSV";
            // 
            // iFileYomikae
            // 
            this.iFileYomikae.FileFilter = "CSVファイル|*.csv|すべてのファイル|*.*";
            this.iFileYomikae.Location = new System.Drawing.Point(260, 72);
            this.iFileYomikae.Name = "iFileYomikae";
            this.iFileYomikae.PlaceholderText = "入力必須";
            this.iFileYomikae.Size = new System.Drawing.Size(532, 24);
            this.iFileYomikae.TabIndex = 1;
            // 
            // lblYomikaeEx
            // 
            this.lblYomikaeEx.BackColor = System.Drawing.Color.Transparent;
            this.lblYomikaeEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblYomikaeEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblYomikaeEx.Location = new System.Drawing.Point(260, 98);
            this.lblYomikaeEx.Name = "lblYomikaeEx";
            this.lblYomikaeEx.Size = new System.Drawing.Size(532, 18);
            this.lblYomikaeEx.TabIndex = 103;
            this.lblYomikaeEx.TabStop = false;
            this.lblYomikaeEx.Text = "例: 補助\\診療科目読み替え.csv";
            // 
            // chkClearIryoKikan
            // 
            this.chkClearIryoKikan.Location = new System.Drawing.Point(260, 132);
            this.chkClearIryoKikan.Name = "chkClearIryoKikan";
            this.chkClearIryoKikan.Size = new System.Drawing.Size(532, 24);
            this.chkClearIryoKikan.TabIndex = 2;
            this.chkClearIryoKikan.Text = "移行前に医療機関データをクリアする（全件）";
            this.chkClearIryoKikan.UseVisualStyleBackColor = false;
            // 
            // btnIryoKikanCheck
            // 
            this.btnIryoKikanCheck.Location = new System.Drawing.Point(586, 352);
            this.btnIryoKikanCheck.Name = "btnIryoKikanCheck";
            this.btnIryoKikanCheck.Size = new System.Drawing.Size(100, 28);
            this.btnIryoKikanCheck.TabIndex = 3;
            this.btnIryoKikanCheck.Text = "突合";
            this.btnIryoKikanCheck.UseVisualStyleBackColor = false;
            // 
            // btnIryoKikanExec
            // 
            this.btnIryoKikanExec.Location = new System.Drawing.Point(692, 352);
            this.btnIryoKikanExec.Name = "btnIryoKikanExec";
            this.btnIryoKikanExec.Size = new System.Drawing.Size(100, 28);
            this.btnIryoKikanExec.TabIndex = 4;
            this.btnIryoKikanExec.Text = "移行";
            this.btnIryoKikanExec.UseVisualStyleBackColor = false;
            // 
            // tabKaiin
            // 
            this.tabKaiin.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(246)))), ((int)(((byte)(249)))), ((int)(((byte)(253)))));
            this.tabKaiin.Controls.Add(this.lblKaiinExcel);
            this.tabKaiin.Controls.Add(this.iFileKaiinExcel);
            this.tabKaiin.Controls.Add(this.lblKaiinExcelEx);
            this.tabKaiin.Controls.Add(this.lblKaiinText);
            this.tabKaiin.Controls.Add(this.iFileKaiinText);
            this.tabKaiin.Controls.Add(this.lblKaiinTextEx);
            this.tabKaiin.Controls.Add(this.lblKaiinYomikae);
            this.tabKaiin.Controls.Add(this.iFileKaiinYomikae);
            this.tabKaiin.Controls.Add(this.lblKaiinYomikaeEx);
            this.tabKaiin.Controls.Add(this.chkClearKaiin);
            this.tabKaiin.Controls.Add(this.btnKaiinCheck);
            this.tabKaiin.Controls.Add(this.btnKaiinExec);
            this.tabKaiin.Location = new System.Drawing.Point(1, 33);
            this.tabKaiin.Name = "tabKaiin";
            this.tabKaiin.Size = new System.Drawing.Size(806, 396);
            this.tabKaiin.TabIndex = 2;
            this.tabKaiin.Text = "会員";
            // 
            // lblKaiinExcel
            // 
            this.lblKaiinExcel.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinExcel.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinExcel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKaiinExcel.Location = new System.Drawing.Point(14, 20);
            this.lblKaiinExcel.Name = "lblKaiinExcel";
            this.lblKaiinExcel.Required = true;
            this.lblKaiinExcel.Size = new System.Drawing.Size(240, 24);
            this.lblKaiinExcel.TabIndex = 100;
            this.lblKaiinExcel.TabStop = false;
            this.lblKaiinExcel.Text = "会員情報 Excel";
            // 
            // iFileKaiinExcel
            // 
            this.iFileKaiinExcel.FileFilter = "Excelファイル|*.xlsx;*.xls";
            this.iFileKaiinExcel.Location = new System.Drawing.Point(260, 20);
            this.iFileKaiinExcel.Name = "iFileKaiinExcel";
            this.iFileKaiinExcel.PlaceholderText = "入力必須";
            this.iFileKaiinExcel.Size = new System.Drawing.Size(532, 24);
            this.iFileKaiinExcel.TabIndex = 0;
            // 
            // lblKaiinExcelEx
            // 
            this.lblKaiinExcelEx.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinExcelEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinExcelEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblKaiinExcelEx.Location = new System.Drawing.Point(260, 46);
            this.lblKaiinExcelEx.Name = "lblKaiinExcelEx";
            this.lblKaiinExcelEx.Size = new System.Drawing.Size(532, 18);
            this.lblKaiinExcelEx.TabIndex = 101;
            this.lblKaiinExcelEx.TabStop = false;
            this.lblKaiinExcelEx.Text = "例: 会員情報（出力）.xlsx";
            // 
            // lblKaiinText
            // 
            this.lblKaiinText.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinText.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinText.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKaiinText.Location = new System.Drawing.Point(14, 72);
            this.lblKaiinText.Name = "lblKaiinText";
            this.lblKaiinText.Required = true;
            this.lblKaiinText.Size = new System.Drawing.Size(240, 24);
            this.lblKaiinText.TabIndex = 102;
            this.lblKaiinText.TabStop = false;
            this.lblKaiinText.Text = "会員 テキスト";
            // 
            // iFileKaiinText
            // 
            this.iFileKaiinText.FileFilter = "テキストファイル|*.txt;*.csv|すべてのファイル|*.*";
            this.iFileKaiinText.Location = new System.Drawing.Point(260, 72);
            this.iFileKaiinText.Name = "iFileKaiinText";
            this.iFileKaiinText.PlaceholderText = "入力必須";
            this.iFileKaiinText.Size = new System.Drawing.Size(532, 24);
            this.iFileKaiinText.TabIndex = 1;
            // 
            // lblKaiinTextEx
            // 
            this.lblKaiinTextEx.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinTextEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinTextEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblKaiinTextEx.Location = new System.Drawing.Point(260, 98);
            this.lblKaiinTextEx.Name = "lblKaiinTextEx";
            this.lblKaiinTextEx.Size = new System.Drawing.Size(532, 18);
            this.lblKaiinTextEx.TabIndex = 103;
            this.lblKaiinTextEx.TabStop = false;
            this.lblKaiinTextEx.Text = "例: 会員M.txt";
            // 
            // lblKaiinYomikae
            // 
            this.lblKaiinYomikae.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinYomikae.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinYomikae.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKaiinYomikae.Location = new System.Drawing.Point(14, 124);
            this.lblKaiinYomikae.Name = "lblKaiinYomikae";
            this.lblKaiinYomikae.Required = true;
            this.lblKaiinYomikae.Size = new System.Drawing.Size(240, 24);
            this.lblKaiinYomikae.TabIndex = 104;
            this.lblKaiinYomikae.TabStop = false;
            this.lblKaiinYomikae.Text = "診療科目読み替え CSV";
            // 
            // iFileKaiinYomikae
            // 
            this.iFileKaiinYomikae.FileFilter = "CSVファイル|*.csv|すべてのファイル|*.*";
            this.iFileKaiinYomikae.Location = new System.Drawing.Point(260, 124);
            this.iFileKaiinYomikae.Name = "iFileKaiinYomikae";
            this.iFileKaiinYomikae.PlaceholderText = "入力必須";
            this.iFileKaiinYomikae.Size = new System.Drawing.Size(532, 24);
            this.iFileKaiinYomikae.TabIndex = 2;
            // 
            // lblKaiinYomikaeEx
            // 
            this.lblKaiinYomikaeEx.BackColor = System.Drawing.Color.Transparent;
            this.lblKaiinYomikaeEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKaiinYomikaeEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblKaiinYomikaeEx.Location = new System.Drawing.Point(260, 150);
            this.lblKaiinYomikaeEx.Name = "lblKaiinYomikaeEx";
            this.lblKaiinYomikaeEx.Size = new System.Drawing.Size(532, 18);
            this.lblKaiinYomikaeEx.TabIndex = 105;
            this.lblKaiinYomikaeEx.TabStop = false;
            this.lblKaiinYomikaeEx.Text = "例: 補助\\診療科目読み替え.csv（医療機関と同じファイル）";
            // 
            // chkClearKaiin
            // 
            this.chkClearKaiin.Location = new System.Drawing.Point(260, 184);
            this.chkClearKaiin.Name = "chkClearKaiin";
            this.chkClearKaiin.Size = new System.Drawing.Size(532, 24);
            this.chkClearKaiin.TabIndex = 3;
            this.chkClearKaiin.Text = "移行前に会員データをクリアする（全件）";
            this.chkClearKaiin.UseVisualStyleBackColor = false;
            // 
            // btnKaiinCheck
            // 
            this.btnKaiinCheck.Location = new System.Drawing.Point(586, 352);
            this.btnKaiinCheck.Name = "btnKaiinCheck";
            this.btnKaiinCheck.Size = new System.Drawing.Size(100, 28);
            this.btnKaiinCheck.TabIndex = 4;
            this.btnKaiinCheck.Text = "突合";
            this.btnKaiinCheck.UseVisualStyleBackColor = false;
            // 
            // btnKaiinExec
            // 
            this.btnKaiinExec.Location = new System.Drawing.Point(692, 352);
            this.btnKaiinExec.Name = "btnKaiinExec";
            this.btnKaiinExec.Size = new System.Drawing.Size(100, 28);
            this.btnKaiinExec.TabIndex = 5;
            this.btnKaiinExec.Text = "移行";
            this.btnKaiinExec.UseVisualStyleBackColor = false;
            // 
            // tabSankaIkai
            // 
            this.tabSankaIkai.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(246)))), ((int)(((byte)(249)))), ((int)(((byte)(253)))));
            this.tabSankaIkai.Controls.Add(this.lblSankaIkai);
            this.tabSankaIkai.Controls.Add(this.iFileSankaIkai);
            this.tabSankaIkai.Controls.Add(this.lblSankaIkaiEx);
            this.tabSankaIkai.Controls.Add(this.lblShiharai);
            this.tabSankaIkai.Controls.Add(this.iFileShiharai);
            this.tabSankaIkai.Controls.Add(this.lblShiharaiEx);
            this.tabSankaIkai.Controls.Add(this.lblSankaIkaiNote);
            this.tabSankaIkai.Controls.Add(this.btnSankaIkaiCheck);
            this.tabSankaIkai.Controls.Add(this.btnSankaIkaiExec);
            this.tabSankaIkai.Location = new System.Drawing.Point(1, 33);
            this.tabSankaIkai.Name = "tabSankaIkai";
            this.tabSankaIkai.Size = new System.Drawing.Size(806, 396);
            this.tabSankaIkai.TabIndex = 3;
            this.tabSankaIkai.Text = "参加医会・支払方法";
            // 
            // lblSankaIkai
            // 
            this.lblSankaIkai.BackColor = System.Drawing.Color.Transparent;
            this.lblSankaIkai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblSankaIkai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblSankaIkai.Location = new System.Drawing.Point(14, 20);
            this.lblSankaIkai.Name = "lblSankaIkai";
            this.lblSankaIkai.Required = true;
            this.lblSankaIkai.Size = new System.Drawing.Size(240, 24);
            this.lblSankaIkai.TabIndex = 100;
            this.lblSankaIkai.TabStop = false;
            this.lblSankaIkai.Text = "参加医会 Excel";
            // 
            // iFileSankaIkai
            // 
            this.iFileSankaIkai.FileFilter = "Excelファイル|*.xlsx;*.xls";
            this.iFileSankaIkai.Location = new System.Drawing.Point(260, 20);
            this.iFileSankaIkai.Name = "iFileSankaIkai";
            this.iFileSankaIkai.PlaceholderText = "入力必須";
            this.iFileSankaIkai.Size = new System.Drawing.Size(532, 24);
            this.iFileSankaIkai.TabIndex = 0;
            // 
            // lblSankaIkaiEx
            // 
            this.lblSankaIkaiEx.BackColor = System.Drawing.Color.Transparent;
            this.lblSankaIkaiEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblSankaIkaiEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblSankaIkaiEx.Location = new System.Drawing.Point(260, 46);
            this.lblSankaIkaiEx.Name = "lblSankaIkaiEx";
            this.lblSankaIkaiEx.Size = new System.Drawing.Size(532, 18);
            this.lblSankaIkaiEx.TabIndex = 101;
            this.lblSankaIkaiEx.TabStop = false;
            this.lblSankaIkaiEx.Text = "例: 会員情報（参加医会）.xlsx";
            // 
            // lblShiharai
            // 
            this.lblShiharai.BackColor = System.Drawing.Color.Transparent;
            this.lblShiharai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblShiharai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblShiharai.Location = new System.Drawing.Point(14, 72);
            this.lblShiharai.Name = "lblShiharai";
            this.lblShiharai.Required = true;
            this.lblShiharai.Size = new System.Drawing.Size(240, 24);
            this.lblShiharai.TabIndex = 102;
            this.lblShiharai.TabStop = false;
            this.lblShiharai.Text = "支払方法 CSV";
            // 
            // iFileShiharai
            // 
            this.iFileShiharai.FileFilter = "CSVファイル|*.csv|すべてのファイル|*.*";
            this.iFileShiharai.Location = new System.Drawing.Point(260, 72);
            this.iFileShiharai.Name = "iFileShiharai";
            this.iFileShiharai.PlaceholderText = "入力必須";
            this.iFileShiharai.Size = new System.Drawing.Size(532, 24);
            this.iFileShiharai.TabIndex = 1;
            // 
            // lblShiharaiEx
            // 
            this.lblShiharaiEx.BackColor = System.Drawing.Color.Transparent;
            this.lblShiharaiEx.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblShiharaiEx.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(84)))), ((int)(((byte)(120)))), ((int)(((byte)(160)))));
            this.lblShiharaiEx.Location = new System.Drawing.Point(260, 98);
            this.lblShiharaiEx.Name = "lblShiharaiEx";
            this.lblShiharaiEx.Size = new System.Drawing.Size(532, 18);
            this.lblShiharaiEx.TabIndex = 103;
            this.lblShiharaiEx.TabStop = false;
            this.lblShiharaiEx.Text = "例: 補助\\支払方法.csv（年会費内訳書の PDF から 補助\\支払方法_変換.py で作成）";
            // 
            // lblSankaIkaiNote
            // 
            this.lblSankaIkaiNote.BackColor = System.Drawing.Color.Transparent;
            this.lblSankaIkaiNote.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblSankaIkaiNote.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblSankaIkaiNote.Location = new System.Drawing.Point(14, 132);
            this.lblSankaIkaiNote.Name = "lblSankaIkaiNote";
            this.lblSankaIkaiNote.Size = new System.Drawing.Size(778, 24);
            this.lblSankaIkaiNote.TabIndex = 104;
            this.lblSankaIkaiNote.TabStop = false;
            this.lblSankaIkaiNote.Text = "※ 先に「会員」タブで会員を移行してください。";
            // 
            // btnSankaIkaiCheck
            // 
            this.btnSankaIkaiCheck.Location = new System.Drawing.Point(586, 352);
            this.btnSankaIkaiCheck.Name = "btnSankaIkaiCheck";
            this.btnSankaIkaiCheck.Size = new System.Drawing.Size(100, 28);
            this.btnSankaIkaiCheck.TabIndex = 2;
            this.btnSankaIkaiCheck.Text = "突合";
            this.btnSankaIkaiCheck.UseVisualStyleBackColor = false;
            // 
            // btnSankaIkaiExec
            // 
            this.btnSankaIkaiExec.Location = new System.Drawing.Point(692, 352);
            this.btnSankaIkaiExec.Name = "btnSankaIkaiExec";
            this.btnSankaIkaiExec.Size = new System.Drawing.Size(100, 28);
            this.btnSankaIkaiExec.TabIndex = 3;
            this.btnSankaIkaiExec.Text = "移行";
            this.btnSankaIkaiExec.UseVisualStyleBackColor = false;
            // 
            // btnClose
            // 
            this.btnClose.Location = new System.Drawing.Point(374, 528);
            this.btnClose.Name = "btnClose";
            this.btnClose.Primary = true;
            this.btnClose.Size = new System.Drawing.Size(113, 34);
            this.btnClose.TabIndex = 1;
            this.btnClose.Text = "閉じる";
            this.btnClose.UseVisualStyleBackColor = false;
            // 
            // FormKyuDataIko2
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 24F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackgroundImage = global::App.Properties.Resources.BackgroundWave;
            this.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.ClientSize = new System.Drawing.Size(860, 578);
            this.Controls.Add(this.secBody);
            this.Controls.Add(this.btnClose);
            this.Controls.Add(this.lblHeading);
            this.Controls.Add(this.icoHeading);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.KeyPreview = true;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormKyuDataIko2";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "旧データ移行";
            this.Controls.SetChildIndex(this.icoHeading, 0);
            this.Controls.SetChildIndex(this.lblHeading, 0);
            this.Controls.SetChildIndex(this.btnClose, 0);
            this.Controls.SetChildIndex(this.secBody, 0);
            this.secBody.ResumeLayout(false);
            this.tabMain.ResumeLayout(false);
            this.tabKaihi.ResumeLayout(false);
            this.tabIryoKikan.ResumeLayout(false);
            this.tabKaiin.ResumeLayout(false);
            this.tabSankaIkai.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentSUI.IconBox icoHeading;
        private ComponentSUI.SLabel lblHeading;
        private ComponentSUI.SectionPanel secBody;
        private ComponentSUI.STabControl tabMain;
        private System.Windows.Forms.TabPage tabKaihi;
        private ComponentSUI.SLabel lblKaihi1;
        private ComponentSUI.SFileSelect iFileKaihi1;
        private ComponentSUI.SLabel lblKaihi1Ex;
        private ComponentSUI.SLabel lblKaihi2;
        private ComponentSUI.SFileSelect iFileKaihi2;
        private ComponentSUI.SLabel lblKaihi2Ex;
        private ComponentSUI.SLabel lblGunKoza;
        private ComponentSUI.SFileSelect iFileGunKoza;
        private ComponentSUI.SLabel lblGunKozaEx;
        private ComponentSUI.SLabel lblGunIkai;
        private ComponentSUI.SFileSelect iFileGunIkai;
        private ComponentSUI.SLabel lblGunIkaiEx;
        private ComponentSUI.SLabel lblZokusei;
        private ComponentSUI.SFileSelect iFileZokusei;
        private ComponentSUI.SLabel lblZokuseiEx;
        private ComponentSUI.SLabel lblKaihiNote;
        private ComponentSUI.SCheckBox chkClearKaihi;
        private ComponentSUI.SButton btnKaihiCheck;
        private ComponentSUI.SButton btnKaihiExec;
        private System.Windows.Forms.TabPage tabIryoKikan;
        private ComponentSUI.SLabel lblIryoKikan;
        private ComponentSUI.SFileSelect iFileIryoKikan;
        private ComponentSUI.SLabel lblIryoKikanEx;
        private ComponentSUI.SLabel lblYomikae;
        private ComponentSUI.SFileSelect iFileYomikae;
        private ComponentSUI.SLabel lblYomikaeEx;
        private ComponentSUI.SCheckBox chkClearIryoKikan;
        private ComponentSUI.SButton btnIryoKikanCheck;
        private ComponentSUI.SButton btnIryoKikanExec;
        private System.Windows.Forms.TabPage tabKaiin;
        private ComponentSUI.SLabel lblKaiinExcel;
        private ComponentSUI.SFileSelect iFileKaiinExcel;
        private ComponentSUI.SLabel lblKaiinExcelEx;
        private ComponentSUI.SLabel lblKaiinText;
        private ComponentSUI.SFileSelect iFileKaiinText;
        private ComponentSUI.SLabel lblKaiinTextEx;
        private ComponentSUI.SLabel lblKaiinYomikae;
        private ComponentSUI.SFileSelect iFileKaiinYomikae;
        private ComponentSUI.SLabel lblKaiinYomikaeEx;
        private ComponentSUI.SCheckBox chkClearKaiin;
        private ComponentSUI.SButton btnKaiinCheck;
        private ComponentSUI.SButton btnKaiinExec;
        private System.Windows.Forms.TabPage tabSankaIkai;
        private ComponentSUI.SLabel lblSankaIkai;
        private ComponentSUI.SFileSelect iFileSankaIkai;
        private ComponentSUI.SLabel lblSankaIkaiEx;
        private ComponentSUI.SLabel lblShiharai;
        private ComponentSUI.SFileSelect iFileShiharai;
        private ComponentSUI.SLabel lblShiharaiEx;
        private ComponentSUI.SLabel lblSankaIkaiNote;
        private ComponentSUI.SButton btnSankaIkaiCheck;
        private ComponentSUI.SButton btnSankaIkaiExec;
        private ComponentSUI.SButton btnClose;
    }
}
