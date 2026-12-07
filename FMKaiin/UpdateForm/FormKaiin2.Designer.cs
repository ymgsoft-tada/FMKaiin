
namespace App
{
    partial class FormKaiin2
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
			System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormKaiin2));
			this.funckey = new ComponentSUI.FunctionKeyBar();
			this.icoHeading = new ComponentSUI.IconBox();
			this.lblHeading = new ComponentSUI.SLabel();
			this.secBody = new ComponentSUI.SectionPanel();
			this.lblSearch = new ComponentSUI.SLabel();
			this.iSearch = new ComponentSUI.STextBox();
			this.lblSearchBirthday = new ComponentSUI.SLabel();
			this.iSearchBirthday = new ComponentSUI.SDateBox();
			this.lblSearchIsekiTorokuNo = new ComponentSUI.SLabel();
			this.iSearchIsekiTorokuNo = new ComponentSUI.STextBox();
			this.lblSearchZaiseki = new ComponentSUI.SLabel();
			this.iSearchZaisekiFrom = new ComponentSUI.SNumberBox();
			this.lblSearchZaisekiFrom = new ComponentSUI.SLabel();
			this.iSearchZaisekiTo = new ComponentSUI.SNumberBox();
			this.lblSearchZaisekiTo = new ComponentSUI.SLabel();
			this.btnClear = new ComponentSUI.SButton();
			this.grid = new C1.Win.C1TrueDBGrid.C1TrueDBGrid();
			this.chkUnUsed = new ComponentSUI.SCheckBox();
			this.secBody.SuspendLayout();
			((System.ComponentModel.ISupportInitialize)(this.grid)).BeginInit();
			this.SuspendLayout();
			// 
			// funckey
			// 
			this.funckey.Location = new System.Drawing.Point(0, 571);
			this.funckey.Name = "funckey";
			this.funckey.Size = new System.Drawing.Size(1098, 66);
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
			this.lblHeading.Text = "会員一覧";
			// 
			// secBody
			// 
			this.secBody.BackColor = System.Drawing.Color.Transparent;
			this.secBody.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
			this.secBody.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
			this.secBody.Controls.Add(this.lblSearch);
			this.secBody.Controls.Add(this.iSearch);
			this.secBody.Controls.Add(this.lblSearchBirthday);
			this.secBody.Controls.Add(this.iSearchBirthday);
			this.secBody.Controls.Add(this.lblSearchIsekiTorokuNo);
			this.secBody.Controls.Add(this.iSearchIsekiTorokuNo);
			this.secBody.Controls.Add(this.lblSearchZaiseki);
			this.secBody.Controls.Add(this.iSearchZaisekiFrom);
			this.secBody.Controls.Add(this.lblSearchZaisekiFrom);
			this.secBody.Controls.Add(this.iSearchZaisekiTo);
			this.secBody.Controls.Add(this.lblSearchZaisekiTo);
			this.secBody.Controls.Add(this.btnClear);
			this.secBody.Controls.Add(this.grid);
			this.secBody.Controls.Add(this.chkUnUsed);
			this.secBody.CornerRadius = 8;
			this.secBody.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(108)))), ((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(255)))));
			this.secBody.HeaderHeight = 0;
			this.secBody.Location = new System.Drawing.Point(10, 46);
			this.secBody.Name = "secBody";
			this.secBody.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
			this.secBody.ShadowSize = 6;
			this.secBody.Size = new System.Drawing.Size(1078, 505);
			this.secBody.TabIndex = 0;
			// 
			// lblSearch
			// 
			this.lblSearch.BackColor = System.Drawing.Color.Transparent;
			this.lblSearch.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblSearch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblSearch.Location = new System.Drawing.Point(16, 20);
			this.lblSearch.Name = "lblSearch";
			this.lblSearch.Size = new System.Drawing.Size(38, 24);
			this.lblSearch.TabIndex = 189;
			this.lblSearch.TabStop = false;
			this.lblSearch.Text = "検索";
			this.lblSearch.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
			// 
			// iSearch
			// 
			this.iSearch.Location = new System.Drawing.Point(64, 20);
			this.iSearch.Name = "iSearch";
			this.iSearch.PlaceholderText = "コード、氏名、フリガナで検索";
			this.iSearch.Size = new System.Drawing.Size(250, 24);
			this.iSearch.TabIndex = 0;
			// 
			// lblSearchBirthday
			// 
			this.lblSearchBirthday.BackColor = System.Drawing.Color.Transparent;
			this.lblSearchBirthday.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblSearchBirthday.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblSearchBirthday.Location = new System.Drawing.Point(328, 20);
			this.lblSearchBirthday.Name = "lblSearchBirthday";
			this.lblSearchBirthday.Size = new System.Drawing.Size(74, 24);
			this.lblSearchBirthday.TabIndex = 190;
			this.lblSearchBirthday.TabStop = false;
			this.lblSearchBirthday.Text = "生年月日";
			this.lblSearchBirthday.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
			// 
			// iSearchBirthday
			// 
			this.iSearchBirthday.ContentAlignment = System.Drawing.ContentAlignment.MiddleCenter;
			this.iSearchBirthday.Location = new System.Drawing.Point(412, 20);
			this.iSearchBirthday.Name = "iSearchBirthday";
			this.iSearchBirthday.Size = new System.Drawing.Size(186, 24);
			this.iSearchBirthday.TabIndex = 1;
			this.iSearchBirthday.TextAlign = System.Windows.Forms.HorizontalAlignment.Center;
			// 
			// lblSearchIsekiTorokuNo
			// 
			this.lblSearchIsekiTorokuNo.BackColor = System.Drawing.Color.Transparent;
			this.lblSearchIsekiTorokuNo.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblSearchIsekiTorokuNo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblSearchIsekiTorokuNo.Location = new System.Drawing.Point(606, 20);
			this.lblSearchIsekiTorokuNo.Name = "lblSearchIsekiTorokuNo";
			this.lblSearchIsekiTorokuNo.Size = new System.Drawing.Size(108, 24);
			this.lblSearchIsekiTorokuNo.TabIndex = 191;
			this.lblSearchIsekiTorokuNo.TabStop = false;
			this.lblSearchIsekiTorokuNo.Text = "医籍登録番号";
			this.lblSearchIsekiTorokuNo.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
			// 
			// iSearchIsekiTorokuNo
			// 
			this.iSearchIsekiTorokuNo.Location = new System.Drawing.Point(724, 20);
			this.iSearchIsekiTorokuNo.Name = "iSearchIsekiTorokuNo";
			this.iSearchIsekiTorokuNo.Size = new System.Drawing.Size(100, 24);
			this.iSearchIsekiTorokuNo.TabIndex = 2;
			// 
			// lblSearchZaiseki
			// 
			this.lblSearchZaiseki.BackColor = System.Drawing.Color.Transparent;
			this.lblSearchZaiseki.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblSearchZaiseki.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblSearchZaiseki.Location = new System.Drawing.Point(328, 52);
			this.lblSearchZaiseki.Name = "lblSearchZaiseki";
			this.lblSearchZaiseki.Size = new System.Drawing.Size(74, 24);
			this.lblSearchZaiseki.TabIndex = 192;
			this.lblSearchZaiseki.TabStop = false;
			this.lblSearchZaiseki.Text = "在籍期間";
			this.lblSearchZaiseki.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
			// 
			// iSearchZaisekiFrom
			// 
			this.iSearchZaisekiFrom.ContentAlignment = System.Drawing.ContentAlignment.MiddleRight;
			this.iSearchZaisekiFrom.Location = new System.Drawing.Point(412, 52);
			this.iSearchZaisekiFrom.Name = "iSearchZaisekiFrom";
			this.iSearchZaisekiFrom.Size = new System.Drawing.Size(60, 24);
			this.iSearchZaisekiFrom.TabIndex = 3;
			this.iSearchZaisekiFrom.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
			// 
			// lblSearchZaisekiFrom
			// 
			this.lblSearchZaisekiFrom.BackColor = System.Drawing.Color.Transparent;
			this.lblSearchZaisekiFrom.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblSearchZaisekiFrom.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblSearchZaisekiFrom.Location = new System.Drawing.Point(476, 52);
			this.lblSearchZaisekiFrom.Name = "lblSearchZaisekiFrom";
			this.lblSearchZaisekiFrom.Size = new System.Drawing.Size(80, 24);
			this.lblSearchZaisekiFrom.TabIndex = 193;
			this.lblSearchZaisekiFrom.TabStop = false;
			this.lblSearchZaisekiFrom.Text = "年以上 ～";
			// 
			// iSearchZaisekiTo
			// 
			this.iSearchZaisekiTo.ContentAlignment = System.Drawing.ContentAlignment.MiddleRight;
			this.iSearchZaisekiTo.Location = new System.Drawing.Point(560, 52);
			this.iSearchZaisekiTo.Name = "iSearchZaisekiTo";
			this.iSearchZaisekiTo.Size = new System.Drawing.Size(60, 24);
			this.iSearchZaisekiTo.TabIndex = 4;
			this.iSearchZaisekiTo.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
			// 
			// lblSearchZaisekiTo
			// 
			this.lblSearchZaisekiTo.BackColor = System.Drawing.Color.Transparent;
			this.lblSearchZaisekiTo.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblSearchZaisekiTo.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
			this.lblSearchZaisekiTo.Location = new System.Drawing.Point(624, 52);
			this.lblSearchZaisekiTo.Name = "lblSearchZaisekiTo";
			this.lblSearchZaisekiTo.Size = new System.Drawing.Size(60, 24);
			this.lblSearchZaisekiTo.TabIndex = 194;
			this.lblSearchZaisekiTo.TabStop = false;
			this.lblSearchZaisekiTo.Text = "年未満";
			// 
			// btnClear
			// 
			this.btnClear.Location = new System.Drawing.Point(842, 20);
			this.btnClear.Name = "btnClear";
			this.btnClear.Size = new System.Drawing.Size(100, 24);
			this.btnClear.TabIndex = 5;
			this.btnClear.Text = "検索クリア";
			this.btnClear.UseVisualStyleBackColor = false;
			// 
			// grid
			// 
			this.grid.CaptionHeight = 16;
			this.grid.GroupByCaption = "列でグループ化するには、ここに列ヘッダをドラッグします。";
			this.grid.Images.Add(((System.Drawing.Image)(resources.GetObject("grid.Images"))));
			this.grid.Location = new System.Drawing.Point(16, 88);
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
			this.grid.Size = new System.Drawing.Size(1046, 375);
			this.grid.TabIndex = 10;
			this.grid.UseCompatibleTextRendering = false;
			// 
			// chkUnUsed
			// 
			this.chkUnUsed.Location = new System.Drawing.Point(20, 469);
			this.chkUnUsed.Name = "chkUnUsed";
			this.chkUnUsed.Size = new System.Drawing.Size(160, 24);
			this.chkUnUsed.TabIndex = 20;
			this.chkUnUsed.TabStop = false;
			this.chkUnUsed.Text = "退会者を含める";
			this.chkUnUsed.UseVisualStyleBackColor = false;
			// 
			// FormKaiin2
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 20F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.BackgroundImage = global::App.Properties.Resources.BackgroundWave;
			this.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
			this.ClientSize = new System.Drawing.Size(1098, 637);
			this.Controls.Add(this.secBody);
			this.Controls.Add(this.lblHeading);
			this.Controls.Add(this.icoHeading);
			this.Controls.Add(this.funckey);
			this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
			this.KeyPreview = true;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "FormKaiin2";
			this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
			this.Text = "会員データ";
			this.Controls.SetChildIndex(this.funckey, 0);
			this.Controls.SetChildIndex(this.icoHeading, 0);
			this.Controls.SetChildIndex(this.lblHeading, 0);
			this.Controls.SetChildIndex(this.secBody, 0);
			this.secBody.ResumeLayout(false);
			((System.ComponentModel.ISupportInitialize)(this.grid)).EndInit();
			this.ResumeLayout(false);

        }

        #endregion

        private ComponentSUI.FunctionKeyBar funckey;
        private ComponentSUI.IconBox icoHeading;
        private ComponentSUI.SLabel lblHeading;
        private ComponentSUI.SectionPanel secBody;
        private ComponentSUI.SLabel lblSearch;
        private ComponentSUI.STextBox iSearch;
        private ComponentSUI.SLabel lblSearchBirthday;
        private ComponentSUI.SDateBox iSearchBirthday;
        private ComponentSUI.SLabel lblSearchIsekiTorokuNo;
        private ComponentSUI.STextBox iSearchIsekiTorokuNo;
        private ComponentSUI.SLabel lblSearchZaiseki;
        private ComponentSUI.SNumberBox iSearchZaisekiFrom;
        private ComponentSUI.SLabel lblSearchZaisekiFrom;
        private ComponentSUI.SNumberBox iSearchZaisekiTo;
        private ComponentSUI.SLabel lblSearchZaisekiTo;
        private ComponentSUI.SButton btnClear;
        private C1.Win.C1TrueDBGrid.C1TrueDBGrid grid;
        private ComponentSUI.SCheckBox chkUnUsed;
    }
}
