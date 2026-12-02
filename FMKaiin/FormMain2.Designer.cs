namespace App
{
    partial class FormMain2
    {
        /// <summary>
        /// 必要なデザイナー変数です。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 使用中のリソースをすべてクリーンアップします。
        /// </summary>
        /// <param name="disposing">マネージド リソースを破棄する場合は true を指定し、その他の場合は false を指定します。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows フォーム デザイナーで生成されたコード

        /// <summary>
        /// デザイナー サポートに必要なメソッドです。このメソッドの内容を
        /// コード エディターで変更しないでください。
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormMain2));
            this.pnlHeader = new App.Controls.SectionPanel();
            this.iconLogo = new App.Controls.IconBox();
            this.lblCorporateType = new App.Controls.SingleLineLabel();
            this.lblOrganization = new App.Controls.SingleLineLabel();
            this.sepHeaderLeft = new App.Controls.BufferedPanel();
            this.lblAppTitle = new App.Controls.SingleLineLabel();
            this.sepHeaderRight = new App.Controls.BufferedPanel();
            this.lblLoginUser = new App.Controls.SingleLineLabel();
            this.pnlHeaderBorder = new App.Controls.BufferedPanel();
            this.pnlToolbar = new App.Controls.SectionPanel();
            this.btnDataSave = new App.Controls.ToolbarButton();
            this.sepToolbar1 = new App.Controls.BufferedPanel();
            this.btnDataRestore = new App.Controls.ToolbarButton();
            this.sepToolbar2 = new App.Controls.BufferedPanel();
            this.btnRemoteSupport = new App.Controls.ToolbarButton();
            this.sepToolbar3 = new App.Controls.BufferedPanel();
            this.btnLogout = new App.Controls.ToolbarButton();
            this.pnlToolbarBorder = new App.Controls.BufferedPanel();
            this.pnlNav = new App.Controls.SectionPanel();
            this.navKaiin = new App.Controls.SideMenuButton();
            this.navHikiotoshi = new App.Controls.SideMenuButton();
            this.navMaster = new App.Controls.SideMenuButton();
            this.pnlNavBorder = new App.Controls.BufferedPanel();
            this.pnlContent = new App.Controls.BufferedPanel();
            this.pnlPageKaiin = new App.Controls.BufferedTableLayoutPanel();
            this.secKaiinInput = new App.Controls.SectionPanel();
            this.tblKaiinInput = new App.Controls.BufferedTableLayoutPanel();
            this.btnKaiin = new App.Controls.CardTileButton();
            this.btnMamisImport = new App.Controls.CardTileButton();
            this.secKaiinReport = new App.Controls.SectionPanel();
            this.tblKaiinReport = new App.Controls.BufferedTableLayoutPanel();
            this.btnRepKaiinJoho = new App.Controls.CardTileButton();
            this.btnRepKaiinList = new App.Controls.CardTileButton();
            this.btnRepKaihiUchiwakeMonth = new App.Controls.CardTileButton();
            this.btnRepKaihiUchiwakeYear = new App.Controls.CardTileButton();
            this.btnRepKaihiList = new App.Controls.CardTileButton();
            this.btnRepIryoKikanJoho = new App.Controls.CardTileButton();
            this.btnRepIryoKikanList = new App.Controls.CardTileButton();
            this.btnRepKaihiYoteiYear = new App.Controls.CardTileButton();
            this.secKaiinExcel = new App.Controls.SectionPanel();
            this.tblKaiinExcel = new App.Controls.BufferedTableLayoutPanel();
            this.btnXlsKaihiShinsei = new App.Controls.CardTileButton();
            this.btnXlsShiminByoin = new App.Controls.CardTileButton();
            this.btnXlsNenkanChoshu = new App.Controls.CardTileButton();
            this.pnlPageHikiotoshi = new App.Controls.BufferedTableLayoutPanel();
            this.secHikiotoshiInput = new App.Controls.SectionPanel();
            this.tblHikiotoshiInput = new App.Controls.BufferedTableLayoutPanel();
            this.btnHikiotoshi = new App.Controls.CardTileButton();
            this.btnCreateBankFile = new App.Controls.CardTileButton();
            this.btnCreateIfaxFile = new App.Controls.CardTileButton();
            this.secHikiotoshiReport = new App.Controls.SectionPanel();
            this.tblHikiotoshiReport = new App.Controls.BufferedTableLayoutPanel();
            this.btnRepHikiMeisai = new App.Controls.CardTileButton();
            this.btnRepHikiIkaiMeisai = new App.Controls.CardTileButton();
            this.btnRepHikiIkaiShukei = new App.Controls.CardTileButton();
            this.btnRepHikiotoshiKakunin = new App.Controls.CardTileButton();
            this.btnRepSeikyuMinyukin = new App.Controls.CardTileButton();
            this.btnRepChosyuMeisaiYear = new App.Controls.CardTileButton();
            this.btnRepHikiKozaShukei = new App.Controls.CardTileButton();
            this.btnRepAtenaLabel = new App.Controls.CardTileButton();
            this.secHikiotoshiExcel = new App.Controls.SectionPanel();
            this.tblHikiotoshiExcel = new App.Controls.BufferedTableLayoutPanel();
            this.btnXlsFurikomi = new App.Controls.CardTileButton();
            this.btnXlsFurikomiIrai = new App.Controls.CardTileButton();
            this.btnXlsNofusho = new App.Controls.CardTileButton();
            this.pnlPageMaster = new App.Controls.BufferedTableLayoutPanel();
            this.secMaster = new App.Controls.SectionPanel();
            this.tblMaster = new App.Controls.BufferedTableLayoutPanel();
            this.btnMasterBasic = new App.Controls.CardTileButton();
            this.btnMasterTantosha = new App.Controls.CardTileButton();
            this.btnMasterBankCode = new App.Controls.CardTileButton();
            this.btnMasterKaihi = new App.Controls.CardTileButton();
            this.btnMasterShinryoka = new App.Controls.CardTileButton();
            this.btnMasterIryoKikan = new App.Controls.CardTileButton();
            this.btnMasterIkaiKaihi = new App.Controls.CardTileButton();
            this.btnMasterKyuDataIko = new App.Controls.CardTileButton();
            this.pnlHeading = new App.Controls.BufferedPanel();
            this.icoHeading = new App.Controls.IconBox();
            this.lblHeading = new App.Controls.SingleLineLabel();
            this.pnlHeadingLineAccent = new App.Controls.BufferedPanel();
            this.pnlFooter = new App.Controls.BufferedPanel();
            this.lblVersion = new App.Controls.SingleLineLabel();
            this.pnlHeader.SuspendLayout();
            this.pnlToolbar.SuspendLayout();
            this.pnlNav.SuspendLayout();
            this.pnlContent.SuspendLayout();
            this.pnlPageKaiin.SuspendLayout();
            this.secKaiinInput.SuspendLayout();
            this.tblKaiinInput.SuspendLayout();
            this.secKaiinReport.SuspendLayout();
            this.tblKaiinReport.SuspendLayout();
            this.secKaiinExcel.SuspendLayout();
            this.tblKaiinExcel.SuspendLayout();
            this.pnlPageHikiotoshi.SuspendLayout();
            this.secHikiotoshiInput.SuspendLayout();
            this.tblHikiotoshiInput.SuspendLayout();
            this.secHikiotoshiReport.SuspendLayout();
            this.tblHikiotoshiReport.SuspendLayout();
            this.secHikiotoshiExcel.SuspendLayout();
            this.tblHikiotoshiExcel.SuspendLayout();
            this.pnlPageMaster.SuspendLayout();
            this.secMaster.SuspendLayout();
            this.tblMaster.SuspendLayout();
            this.pnlHeading.SuspendLayout();
            this.pnlFooter.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlHeader
            // 
            this.pnlHeader.BackColor = System.Drawing.Color.Transparent;
            this.pnlHeader.BorderColor = System.Drawing.Color.Transparent;
            this.pnlHeader.Controls.Add(this.iconLogo);
            this.pnlHeader.Controls.Add(this.lblCorporateType);
            this.pnlHeader.Controls.Add(this.lblOrganization);
            this.pnlHeader.Controls.Add(this.sepHeaderLeft);
            this.pnlHeader.Controls.Add(this.lblAppTitle);
            this.pnlHeader.Controls.Add(this.sepHeaderRight);
            this.pnlHeader.Controls.Add(this.lblLoginUser);
            this.pnlHeader.Controls.Add(this.pnlHeaderBorder);
            this.pnlHeader.CornerRadius = 0;
            this.pnlHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeader.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.pnlHeader.HeaderHeight = 0;
            this.pnlHeader.Location = new System.Drawing.Point(0, 0);
            this.pnlHeader.Margin = new System.Windows.Forms.Padding(4);
            this.pnlHeader.Name = "pnlHeader";
            this.pnlHeader.Size = new System.Drawing.Size(1294, 66);
            this.pnlHeader.TabIndex = 0;
            // 
            // iconLogo
            // 
            this.iconLogo.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(84)))), ((int)(((byte)(145)))));
            this.iconLogo.CornerRadius = 10;
            this.iconLogo.ForeColor = System.Drawing.Color.White;
            this.iconLogo.IconKind = App.Controls.MenuIconKind.OrganizationLogo;
            this.iconLogo.LineWeight = 0.85F;
            this.iconLogo.Location = new System.Drawing.Point(33, 9);
            this.iconLogo.Margin = new System.Windows.Forms.Padding(4);
            this.iconLogo.Name = "iconLogo";
            this.iconLogo.Padding = new System.Windows.Forms.Padding(7);
            this.iconLogo.Size = new System.Drawing.Size(48, 48);
            this.iconLogo.TabIndex = 0;
            this.iconLogo.TabStop = false;
            // 
            // lblCorporateType
            // 
            this.lblCorporateType.Font = new System.Drawing.Font("BIZ UDPゴシック", 8F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblCorporateType.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(60)))), ((int)(((byte)(84)))));
            this.lblCorporateType.Location = new System.Drawing.Point(93, 6);
            this.lblCorporateType.Name = "lblCorporateType";
            this.lblCorporateType.Size = new System.Drawing.Size(120, 23);
            this.lblCorporateType.TabIndex = 1;
            this.lblCorporateType.TabStop = false;
            this.lblCorporateType.Text = "公益社団法人";
            // 
            // lblOrganization
            // 
            this.lblOrganization.Font = new System.Drawing.Font("BIZ UDPゴシック", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblOrganization.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(60)))), ((int)(((byte)(84)))));
            this.lblOrganization.Location = new System.Drawing.Point(92, 30);
            this.lblOrganization.Margin = new System.Windows.Forms.Padding(4);
            this.lblOrganization.Name = "lblOrganization";
            this.lblOrganization.Size = new System.Drawing.Size(150, 27);
            this.lblOrganization.TabIndex = 2;
            this.lblOrganization.TabStop = false;
            this.lblOrganization.Text = "藤沢市医師会";
            // 
            // sepHeaderLeft
            // 
            this.sepHeaderLeft.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(110)))), ((int)(((byte)(96)))), ((int)(((byte)(112)))), ((int)(((byte)(134)))));
            this.sepHeaderLeft.Location = new System.Drawing.Point(252, 13);
            this.sepHeaderLeft.Margin = new System.Windows.Forms.Padding(4);
            this.sepHeaderLeft.Name = "sepHeaderLeft";
            this.sepHeaderLeft.Size = new System.Drawing.Size(1, 40);
            this.sepHeaderLeft.TabIndex = 3;
            // 
            // lblAppTitle
            // 
            this.lblAppTitle.Font = new System.Drawing.Font("BIZ UDPゴシック", 18F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblAppTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(38)))), ((int)(((byte)(66)))));
            this.lblAppTitle.Location = new System.Drawing.Point(276, 6);
            this.lblAppTitle.Margin = new System.Windows.Forms.Padding(4);
            this.lblAppTitle.Name = "lblAppTitle";
            this.lblAppTitle.Size = new System.Drawing.Size(359, 53);
            this.lblAppTitle.TabIndex = 4;
            this.lblAppTitle.TabStop = false;
            this.lblAppTitle.Text = "会員管理システム";
            // 
            // sepHeaderRight
            // 
            this.sepHeaderRight.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.sepHeaderRight.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(110)))), ((int)(((byte)(96)))), ((int)(((byte)(112)))), ((int)(((byte)(134)))));
            this.sepHeaderRight.Location = new System.Drawing.Point(1041, 18);
            this.sepHeaderRight.Margin = new System.Windows.Forms.Padding(4);
            this.sepHeaderRight.Name = "sepHeaderRight";
            this.sepHeaderRight.Size = new System.Drawing.Size(1, 31);
            this.sepHeaderRight.TabIndex = 5;
            // 
            // lblLoginUser
            // 
            this.lblLoginUser.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblLoginUser.Font = new System.Drawing.Font("BIZ UDPゴシック", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblLoginUser.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(60)))), ((int)(((byte)(84)))));
            this.lblLoginUser.Location = new System.Drawing.Point(1064, 12);
            this.lblLoginUser.Margin = new System.Windows.Forms.Padding(4);
            this.lblLoginUser.Name = "lblLoginUser";
            this.lblLoginUser.Size = new System.Drawing.Size(220, 41);
            this.lblLoginUser.TabIndex = 6;
            this.lblLoginUser.TabStop = false;
            this.lblLoginUser.Text = "ログイン：";
            // 
            // pnlHeaderBorder
            // 
            this.pnlHeaderBorder.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(44)))), ((int)(((byte)(70)))), ((int)(((byte)(90)))), ((int)(((byte)(120)))));
            this.pnlHeaderBorder.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlHeaderBorder.Location = new System.Drawing.Point(0, 65);
            this.pnlHeaderBorder.Margin = new System.Windows.Forms.Padding(4);
            this.pnlHeaderBorder.Name = "pnlHeaderBorder";
            this.pnlHeaderBorder.Size = new System.Drawing.Size(1294, 1);
            this.pnlHeaderBorder.TabIndex = 7;
            // 
            // pnlToolbar
            // 
            this.pnlToolbar.BackColor = System.Drawing.Color.Transparent;
            this.pnlToolbar.BorderColor = System.Drawing.Color.Transparent;
            this.pnlToolbar.Controls.Add(this.btnDataSave);
            this.pnlToolbar.Controls.Add(this.sepToolbar1);
            this.pnlToolbar.Controls.Add(this.btnDataRestore);
            this.pnlToolbar.Controls.Add(this.sepToolbar2);
            this.pnlToolbar.Controls.Add(this.btnRemoteSupport);
            this.pnlToolbar.Controls.Add(this.sepToolbar3);
            this.pnlToolbar.Controls.Add(this.btnLogout);
            this.pnlToolbar.Controls.Add(this.pnlToolbarBorder);
            this.pnlToolbar.CornerRadius = 0;
            this.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlToolbar.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(105)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.pnlToolbar.HeaderHeight = 0;
            this.pnlToolbar.Location = new System.Drawing.Point(0, 66);
            this.pnlToolbar.Margin = new System.Windows.Forms.Padding(4);
            this.pnlToolbar.Name = "pnlToolbar";
            this.pnlToolbar.Size = new System.Drawing.Size(1294, 41);
            this.pnlToolbar.TabIndex = 1;
            // 
            // btnDataSave
            // 
            this.btnDataSave.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnDataSave.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(66)))), ((int)(((byte)(90)))));
            this.btnDataSave.HoverColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(204)))), ((int)(((byte)(226)))), ((int)(((byte)(246)))));
            this.btnDataSave.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(96)))), ((int)(((byte)(160)))));
            this.btnDataSave.IconKind = App.Controls.MenuIconKind.FileDown;
            this.btnDataSave.IconLineWeight = 0.85F;
            this.btnDataSave.IconSize = 19;
            this.btnDataSave.Location = new System.Drawing.Point(31, 5);
            this.btnDataSave.Margin = new System.Windows.Forms.Padding(4);
            this.btnDataSave.Name = "btnDataSave";
            this.btnDataSave.Size = new System.Drawing.Size(139, 31);
            this.btnDataSave.TabIndex = 0;
            this.btnDataSave.Text = "データ保存";
            // 
            // sepToolbar1
            // 
            this.sepToolbar1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(110)))), ((int)(((byte)(96)))), ((int)(((byte)(112)))), ((int)(((byte)(134)))));
            this.sepToolbar1.Location = new System.Drawing.Point(186, 11);
            this.sepToolbar1.Margin = new System.Windows.Forms.Padding(4);
            this.sepToolbar1.Name = "sepToolbar1";
            this.sepToolbar1.Size = new System.Drawing.Size(1, 19);
            this.sepToolbar1.TabIndex = 1;
            // 
            // btnDataRestore
            // 
            this.btnDataRestore.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnDataRestore.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(66)))), ((int)(((byte)(90)))));
            this.btnDataRestore.HoverColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(204)))), ((int)(((byte)(226)))), ((int)(((byte)(246)))));
            this.btnDataRestore.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(96)))), ((int)(((byte)(160)))));
            this.btnDataRestore.IconKind = App.Controls.MenuIconKind.Upload;
            this.btnDataRestore.IconLineWeight = 0.85F;
            this.btnDataRestore.IconSize = 19;
            this.btnDataRestore.Location = new System.Drawing.Point(202, 5);
            this.btnDataRestore.Margin = new System.Windows.Forms.Padding(4);
            this.btnDataRestore.Name = "btnDataRestore";
            this.btnDataRestore.Size = new System.Drawing.Size(139, 31);
            this.btnDataRestore.TabIndex = 2;
            this.btnDataRestore.Text = "データ復旧";
            // 
            // sepToolbar2
            // 
            this.sepToolbar2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(110)))), ((int)(((byte)(96)))), ((int)(((byte)(112)))), ((int)(((byte)(134)))));
            this.sepToolbar2.Location = new System.Drawing.Point(357, 11);
            this.sepToolbar2.Margin = new System.Windows.Forms.Padding(4);
            this.sepToolbar2.Name = "sepToolbar2";
            this.sepToolbar2.Size = new System.Drawing.Size(1, 19);
            this.sepToolbar2.TabIndex = 3;
            // 
            // btnRemoteSupport
            // 
            this.btnRemoteSupport.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRemoteSupport.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(66)))), ((int)(((byte)(90)))));
            this.btnRemoteSupport.HoverColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(204)))), ((int)(((byte)(226)))), ((int)(((byte)(246)))));
            this.btnRemoteSupport.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(96)))), ((int)(((byte)(160)))));
            this.btnRemoteSupport.IconKind = App.Controls.MenuIconKind.Laptop;
            this.btnRemoteSupport.IconLineWeight = 0.85F;
            this.btnRemoteSupport.IconSize = 19;
            this.btnRemoteSupport.Location = new System.Drawing.Point(374, 5);
            this.btnRemoteSupport.Margin = new System.Windows.Forms.Padding(4);
            this.btnRemoteSupport.Name = "btnRemoteSupport";
            this.btnRemoteSupport.Size = new System.Drawing.Size(156, 31);
            this.btnRemoteSupport.TabIndex = 4;
            this.btnRemoteSupport.Text = "遠隔サポート";
            // 
            // sepToolbar3
            // 
            this.sepToolbar3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(110)))), ((int)(((byte)(96)))), ((int)(((byte)(112)))), ((int)(((byte)(134)))));
            this.sepToolbar3.Location = new System.Drawing.Point(545, 11);
            this.sepToolbar3.Margin = new System.Windows.Forms.Padding(4);
            this.sepToolbar3.Name = "sepToolbar3";
            this.sepToolbar3.Size = new System.Drawing.Size(1, 19);
            this.sepToolbar3.TabIndex = 5;
            // 
            // btnLogout
            // 
            this.btnLogout.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnLogout.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(66)))), ((int)(((byte)(90)))));
            this.btnLogout.HoverColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(204)))), ((int)(((byte)(226)))), ((int)(((byte)(246)))));
            this.btnLogout.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(30)))), ((int)(((byte)(96)))), ((int)(((byte)(160)))));
            this.btnLogout.IconKind = App.Controls.MenuIconKind.LogOut;
            this.btnLogout.IconLineWeight = 0.85F;
            this.btnLogout.IconSize = 19;
            this.btnLogout.Location = new System.Drawing.Point(562, 5);
            this.btnLogout.Margin = new System.Windows.Forms.Padding(4);
            this.btnLogout.Name = "btnLogout";
            this.btnLogout.Size = new System.Drawing.Size(139, 31);
            this.btnLogout.TabIndex = 6;
            this.btnLogout.Text = "ログアウト";
            // 
            // pnlToolbarBorder
            // 
            this.pnlToolbarBorder.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(44)))), ((int)(((byte)(70)))), ((int)(((byte)(90)))), ((int)(((byte)(120)))));
            this.pnlToolbarBorder.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlToolbarBorder.Location = new System.Drawing.Point(0, 40);
            this.pnlToolbarBorder.Margin = new System.Windows.Forms.Padding(4);
            this.pnlToolbarBorder.Name = "pnlToolbarBorder";
            this.pnlToolbarBorder.Size = new System.Drawing.Size(1294, 1);
            this.pnlToolbarBorder.TabIndex = 7;
            // 
            // pnlNav
            // 
            this.pnlNav.BackColor = System.Drawing.Color.Transparent;
            this.pnlNav.BorderColor = System.Drawing.Color.Transparent;
            this.pnlNav.Controls.Add(this.navKaiin);
            this.pnlNav.Controls.Add(this.navHikiotoshi);
            this.pnlNav.Controls.Add(this.navMaster);
            this.pnlNav.Controls.Add(this.pnlNavBorder);
            this.pnlNav.CornerRadius = 0;
            this.pnlNav.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlNav.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.pnlNav.HeaderHeight = 0;
            this.pnlNav.Location = new System.Drawing.Point(0, 107);
            this.pnlNav.Margin = new System.Windows.Forms.Padding(4);
            this.pnlNav.Name = "pnlNav";
            this.pnlNav.Size = new System.Drawing.Size(226, 738);
            this.pnlNav.TabIndex = 2;
            // 
            // navKaiin
            // 
            this.navKaiin.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.navKaiin.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(60)))), ((int)(((byte)(84)))));
            this.navKaiin.HoverColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(204)))), ((int)(((byte)(226)))), ((int)(((byte)(246)))));
            this.navKaiin.IconKind = App.Controls.MenuIconKind.User;
            this.navKaiin.IconLineWeight = 0.85F;
            this.navKaiin.Location = new System.Drawing.Point(12, 40);
            this.navKaiin.Margin = new System.Windows.Forms.Padding(4);
            this.navKaiin.Name = "navKaiin";
            this.navKaiin.Size = new System.Drawing.Size(202, 52);
            this.navKaiin.TabIndex = 0;
            this.navKaiin.Text = "会員登録";
            // 
            // navHikiotoshi
            // 
            this.navHikiotoshi.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.navHikiotoshi.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(60)))), ((int)(((byte)(84)))));
            this.navHikiotoshi.HoverColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(204)))), ((int)(((byte)(226)))), ((int)(((byte)(246)))));
            this.navHikiotoshi.IconKind = App.Controls.MenuIconKind.Bank;
            this.navHikiotoshi.IconLineWeight = 0.85F;
            this.navHikiotoshi.Location = new System.Drawing.Point(12, 100);
            this.navHikiotoshi.Margin = new System.Windows.Forms.Padding(4);
            this.navHikiotoshi.Name = "navHikiotoshi";
            this.navHikiotoshi.Size = new System.Drawing.Size(202, 52);
            this.navHikiotoshi.TabIndex = 1;
            this.navHikiotoshi.Text = "引き落とし業務";
            // 
            // navMaster
            // 
            this.navMaster.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.navMaster.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(60)))), ((int)(((byte)(84)))));
            this.navMaster.HoverColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(204)))), ((int)(((byte)(226)))), ((int)(((byte)(246)))));
            this.navMaster.IconKind = App.Controls.MenuIconKind.Sliders;
            this.navMaster.IconLineWeight = 0.85F;
            this.navMaster.Location = new System.Drawing.Point(12, 160);
            this.navMaster.Margin = new System.Windows.Forms.Padding(4);
            this.navMaster.Name = "navMaster";
            this.navMaster.Size = new System.Drawing.Size(202, 52);
            this.navMaster.TabIndex = 2;
            this.navMaster.Text = "マスター設定";
            // 
            // pnlNavBorder
            // 
            this.pnlNavBorder.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(44)))), ((int)(((byte)(70)))), ((int)(((byte)(90)))), ((int)(((byte)(120)))));
            this.pnlNavBorder.Dock = System.Windows.Forms.DockStyle.Right;
            this.pnlNavBorder.Location = new System.Drawing.Point(225, 0);
            this.pnlNavBorder.Margin = new System.Windows.Forms.Padding(4);
            this.pnlNavBorder.Name = "pnlNavBorder";
            this.pnlNavBorder.Size = new System.Drawing.Size(1, 738);
            this.pnlNavBorder.TabIndex = 3;
            // 
            // pnlContent
            // 
            this.pnlContent.BackColor = System.Drawing.Color.Transparent;
            this.pnlContent.Controls.Add(this.pnlPageKaiin);
            this.pnlContent.Controls.Add(this.pnlPageHikiotoshi);
            this.pnlContent.Controls.Add(this.pnlPageMaster);
            this.pnlContent.Controls.Add(this.pnlFooter);
            this.pnlContent.Controls.Add(this.pnlHeading);
            this.pnlContent.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlContent.Location = new System.Drawing.Point(226, 107);
            this.pnlContent.Margin = new System.Windows.Forms.Padding(4);
            this.pnlContent.Name = "pnlContent";
            this.pnlContent.Padding = new System.Windows.Forms.Padding(22, 0, 20, 8);
            this.pnlContent.Size = new System.Drawing.Size(1068, 738);
            this.pnlContent.TabIndex = 3;
            // 
            // pnlPageKaiin
            // 
            this.pnlPageKaiin.ColumnCount = 1;
            this.pnlPageKaiin.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.pnlPageKaiin.Controls.Add(this.secKaiinInput, 0, 0);
            this.pnlPageKaiin.Controls.Add(this.secKaiinReport, 0, 1);
            this.pnlPageKaiin.Controls.Add(this.secKaiinExcel, 0, 2);
            this.pnlPageKaiin.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlPageKaiin.Location = new System.Drawing.Point(22, 92);
            this.pnlPageKaiin.Margin = new System.Windows.Forms.Padding(0);
            this.pnlPageKaiin.Name = "pnlPageKaiin";
            this.pnlPageKaiin.RowCount = 4;
            this.pnlPageKaiin.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 166F));
            this.pnlPageKaiin.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 236F));
            this.pnlPageKaiin.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 154F));
            this.pnlPageKaiin.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.pnlPageKaiin.Size = new System.Drawing.Size(1026, 610);
            this.pnlPageKaiin.TabIndex = 1;
            // 
            // secKaiinInput
            // 
            this.secKaiinInput.BackColor = System.Drawing.Color.Transparent;
            this.secKaiinInput.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secKaiinInput.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secKaiinInput.Controls.Add(this.tblKaiinInput);
            this.secKaiinInput.CornerRadius = 10;
            this.secKaiinInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.secKaiinInput.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(88)))), ((int)(((byte)(190)))), ((int)(((byte)(212)))), ((int)(((byte)(240)))));
            this.secKaiinInput.Font = new System.Drawing.Font("BIZ UDPゴシック", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.secKaiinInput.HeaderColor = System.Drawing.Color.FromArgb(((int)(((byte)(200)))), ((int)(((byte)(86)))), ((int)(((byte)(148)))), ((int)(((byte)(214)))));
            this.secKaiinInput.HeaderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(142)))), ((int)(((byte)(186)))), ((int)(((byte)(232)))));
            this.secKaiinInput.HeaderHeight = 38;
            this.secKaiinInput.HeaderIcon = App.Controls.MenuIconKind.FilePlus;
            this.secKaiinInput.HeaderIconLeft = 22;
            this.secKaiinInput.HeaderIconLineWeight = 0.8F;
            this.secKaiinInput.HeaderIconSize = 22;
            this.secKaiinInput.Location = new System.Drawing.Point(0, 0);
            this.secKaiinInput.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.secKaiinInput.Name = "secKaiinInput";
            this.secKaiinInput.Padding = new System.Windows.Forms.Padding(14, 12, 13, 6);
            this.secKaiinInput.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secKaiinInput.ShadowSize = 10;
            this.secKaiinInput.Size = new System.Drawing.Size(1026, 154);
            this.secKaiinInput.TabIndex = 0;
            this.secKaiinInput.Title = "入力・データ作成";
            // 
            // tblKaiinInput
            // 
            this.tblKaiinInput.ColumnCount = 3;
            this.tblKaiinInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblKaiinInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblKaiinInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblKaiinInput.Controls.Add(this.btnKaiin, 0, 0);
            this.tblKaiinInput.Controls.Add(this.btnMamisImport, 1, 0);
            this.tblKaiinInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tblKaiinInput.Location = new System.Drawing.Point(18, 62);
            this.tblKaiinInput.Margin = new System.Windows.Forms.Padding(0);
            this.tblKaiinInput.Name = "tblKaiinInput";
            this.tblKaiinInput.RowCount = 2;
            this.tblKaiinInput.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.tblKaiinInput.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tblKaiinInput.Size = new System.Drawing.Size(991, 74);
            this.tblKaiinInput.TabIndex = 0;
            // 
            // btnKaiin
            // 
            this.btnKaiin.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnKaiin.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnKaiin.CornerRadius = 9;
            this.btnKaiin.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnKaiin.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnKaiin.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnKaiin.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnKaiin.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnKaiin.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnKaiin.IconKind = App.Controls.MenuIconKind.Laptop;
            this.btnKaiin.IconLineWeight = 0.75F;
            this.btnKaiin.IconSize = 26;
            this.btnKaiin.Location = new System.Drawing.Point(4, 0);
            this.btnKaiin.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnKaiin.Name = "btnKaiin";
            this.btnKaiin.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnKaiin.ShadowSize = 6;
            this.btnKaiin.Size = new System.Drawing.Size(322, 66);
            this.btnKaiin.TabIndex = 0;
            this.btnKaiin.Text = "会員データ";
            this.btnKaiin.TextGap = 15;
            // 
            // btnMamisImport
            // 
            this.btnMamisImport.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMamisImport.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnMamisImport.CornerRadius = 9;
            this.btnMamisImport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnMamisImport.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMamisImport.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMamisImport.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnMamisImport.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnMamisImport.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnMamisImport.IconKind = App.Controls.MenuIconKind.FileDown;
            this.btnMamisImport.IconLineWeight = 0.75F;
            this.btnMamisImport.IconSize = 26;
            this.btnMamisImport.Location = new System.Drawing.Point(334, 0);
            this.btnMamisImport.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnMamisImport.Name = "btnMamisImport";
            this.btnMamisImport.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnMamisImport.ShadowSize = 6;
            this.btnMamisImport.Size = new System.Drawing.Size(322, 66);
            this.btnMamisImport.TabIndex = 1;
            this.btnMamisImport.Text = "MAMISデータ取込";
            this.btnMamisImport.TextGap = 15;
            // 
            // secKaiinReport
            // 
            this.secKaiinReport.BackColor = System.Drawing.Color.Transparent;
            this.secKaiinReport.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secKaiinReport.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secKaiinReport.Controls.Add(this.tblKaiinReport);
            this.secKaiinReport.CornerRadius = 10;
            this.secKaiinReport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.secKaiinReport.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(88)))), ((int)(((byte)(190)))), ((int)(((byte)(212)))), ((int)(((byte)(240)))));
            this.secKaiinReport.Font = new System.Drawing.Font("BIZ UDPゴシック", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.secKaiinReport.HeaderColor = System.Drawing.Color.FromArgb(((int)(((byte)(200)))), ((int)(((byte)(50)))), ((int)(((byte)(108)))), ((int)(((byte)(172)))));
            this.secKaiinReport.HeaderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(96)))), ((int)(((byte)(154)))), ((int)(((byte)(206)))));
            this.secKaiinReport.HeaderHeight = 38;
            this.secKaiinReport.HeaderIcon = App.Controls.MenuIconKind.Printer;
            this.secKaiinReport.HeaderIconLeft = 22;
            this.secKaiinReport.HeaderIconLineWeight = 0.8F;
            this.secKaiinReport.HeaderIconSize = 22;
            this.secKaiinReport.Location = new System.Drawing.Point(0, 166);
            this.secKaiinReport.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.secKaiinReport.Name = "secKaiinReport";
            this.secKaiinReport.Padding = new System.Windows.Forms.Padding(14, 12, 13, 6);
            this.secKaiinReport.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secKaiinReport.ShadowSize = 10;
            this.secKaiinReport.Size = new System.Drawing.Size(1026, 224);
            this.secKaiinReport.TabIndex = 1;
            this.secKaiinReport.Title = "帳票";
            // 
            // tblKaiinReport
            // 
            this.tblKaiinReport.ColumnCount = 4;
            this.tblKaiinReport.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblKaiinReport.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblKaiinReport.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblKaiinReport.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblKaiinReport.Controls.Add(this.btnRepKaiinJoho, 0, 0);
            this.tblKaiinReport.Controls.Add(this.btnRepKaiinList, 1, 0);
            this.tblKaiinReport.Controls.Add(this.btnRepKaihiUchiwakeMonth, 2, 0);
            this.tblKaiinReport.Controls.Add(this.btnRepKaihiUchiwakeYear, 3, 0);
            this.tblKaiinReport.Controls.Add(this.btnRepKaihiList, 0, 1);
            this.tblKaiinReport.Controls.Add(this.btnRepIryoKikanJoho, 1, 1);
            this.tblKaiinReport.Controls.Add(this.btnRepIryoKikanList, 2, 1);
            this.tblKaiinReport.Controls.Add(this.btnRepKaihiYoteiYear, 3, 1);
            this.tblKaiinReport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tblKaiinReport.Location = new System.Drawing.Point(18, 62);
            this.tblKaiinReport.Margin = new System.Windows.Forms.Padding(0);
            this.tblKaiinReport.Name = "tblKaiinReport";
            this.tblKaiinReport.RowCount = 3;
            this.tblKaiinReport.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.tblKaiinReport.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.tblKaiinReport.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tblKaiinReport.Size = new System.Drawing.Size(991, 144);
            this.tblKaiinReport.TabIndex = 0;
            // 
            // btnRepKaiinJoho
            // 
            this.btnRepKaiinJoho.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaiinJoho.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepKaiinJoho.CornerRadius = 9;
            this.btnRepKaiinJoho.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepKaiinJoho.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaiinJoho.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaiinJoho.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepKaiinJoho.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepKaiinJoho.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepKaiinJoho.IconKind = App.Controls.MenuIconKind.User;
            this.btnRepKaiinJoho.IconLineWeight = 0.75F;
            this.btnRepKaiinJoho.IconSize = 26;
            this.btnRepKaiinJoho.Location = new System.Drawing.Point(4, 0);
            this.btnRepKaiinJoho.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepKaiinJoho.Name = "btnRepKaiinJoho";
            this.btnRepKaiinJoho.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepKaiinJoho.ShadowSize = 6;
            this.btnRepKaiinJoho.Size = new System.Drawing.Size(239, 66);
            this.btnRepKaiinJoho.TabIndex = 0;
            this.btnRepKaiinJoho.Text = "会員情報";
            this.btnRepKaiinJoho.TextGap = 15;
            // 
            // btnRepKaiinList
            // 
            this.btnRepKaiinList.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaiinList.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepKaiinList.CornerRadius = 9;
            this.btnRepKaiinList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepKaiinList.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaiinList.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaiinList.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepKaiinList.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepKaiinList.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepKaiinList.IconKind = App.Controls.MenuIconKind.Users;
            this.btnRepKaiinList.IconLineWeight = 0.75F;
            this.btnRepKaiinList.IconSize = 26;
            this.btnRepKaiinList.Location = new System.Drawing.Point(251, 0);
            this.btnRepKaiinList.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepKaiinList.Name = "btnRepKaiinList";
            this.btnRepKaiinList.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepKaiinList.ShadowSize = 6;
            this.btnRepKaiinList.Size = new System.Drawing.Size(239, 66);
            this.btnRepKaiinList.TabIndex = 1;
            this.btnRepKaiinList.Text = "会員一覧表";
            this.btnRepKaiinList.TextGap = 15;
            // 
            // btnRepKaihiUchiwakeMonth
            // 
            this.btnRepKaihiUchiwakeMonth.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiUchiwakeMonth.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepKaihiUchiwakeMonth.CornerRadius = 9;
            this.btnRepKaihiUchiwakeMonth.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepKaihiUchiwakeMonth.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiUchiwakeMonth.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiUchiwakeMonth.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepKaihiUchiwakeMonth.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepKaihiUchiwakeMonth.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepKaihiUchiwakeMonth.IconKind = App.Controls.MenuIconKind.Coins;
            this.btnRepKaihiUchiwakeMonth.IconLineWeight = 0.75F;
            this.btnRepKaihiUchiwakeMonth.IconSize = 26;
            this.btnRepKaihiUchiwakeMonth.Location = new System.Drawing.Point(498, 0);
            this.btnRepKaihiUchiwakeMonth.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepKaihiUchiwakeMonth.Name = "btnRepKaihiUchiwakeMonth";
            this.btnRepKaihiUchiwakeMonth.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepKaihiUchiwakeMonth.ShadowSize = 6;
            this.btnRepKaihiUchiwakeMonth.Size = new System.Drawing.Size(239, 66);
            this.btnRepKaihiUchiwakeMonth.TabIndex = 2;
            this.btnRepKaihiUchiwakeMonth.Text = "会費月別内訳";
            this.btnRepKaihiUchiwakeMonth.TextGap = 15;
            // 
            // btnRepKaihiUchiwakeYear
            // 
            this.btnRepKaihiUchiwakeYear.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiUchiwakeYear.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepKaihiUchiwakeYear.CornerRadius = 9;
            this.btnRepKaihiUchiwakeYear.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepKaihiUchiwakeYear.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiUchiwakeYear.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiUchiwakeYear.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepKaihiUchiwakeYear.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepKaihiUchiwakeYear.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepKaihiUchiwakeYear.IconKind = App.Controls.MenuIconKind.Calendar;
            this.btnRepKaihiUchiwakeYear.IconLineWeight = 0.75F;
            this.btnRepKaihiUchiwakeYear.IconSize = 26;
            this.btnRepKaihiUchiwakeYear.Location = new System.Drawing.Point(745, 0);
            this.btnRepKaihiUchiwakeYear.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepKaihiUchiwakeYear.Name = "btnRepKaihiUchiwakeYear";
            this.btnRepKaihiUchiwakeYear.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepKaihiUchiwakeYear.ShadowSize = 6;
            this.btnRepKaihiUchiwakeYear.Size = new System.Drawing.Size(239, 66);
            this.btnRepKaihiUchiwakeYear.TabIndex = 3;
            this.btnRepKaihiUchiwakeYear.Text = "年間会費内訳";
            this.btnRepKaihiUchiwakeYear.TextGap = 15;
            // 
            // btnRepKaihiList
            // 
            this.btnRepKaihiList.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiList.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepKaihiList.CornerRadius = 9;
            this.btnRepKaihiList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepKaihiList.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiList.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiList.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepKaihiList.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepKaihiList.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepKaihiList.IconKind = App.Controls.MenuIconKind.ListChecks;
            this.btnRepKaihiList.IconLineWeight = 0.75F;
            this.btnRepKaihiList.IconSize = 26;
            this.btnRepKaihiList.Location = new System.Drawing.Point(4, 70);
            this.btnRepKaihiList.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepKaihiList.Name = "btnRepKaihiList";
            this.btnRepKaihiList.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepKaihiList.ShadowSize = 6;
            this.btnRepKaihiList.Size = new System.Drawing.Size(239, 66);
            this.btnRepKaihiList.TabIndex = 4;
            this.btnRepKaihiList.Text = "会費種別一覧表";
            this.btnRepKaihiList.TextGap = 15;
            // 
            // btnRepIryoKikanJoho
            // 
            this.btnRepIryoKikanJoho.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepIryoKikanJoho.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepIryoKikanJoho.CornerRadius = 9;
            this.btnRepIryoKikanJoho.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepIryoKikanJoho.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepIryoKikanJoho.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepIryoKikanJoho.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepIryoKikanJoho.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepIryoKikanJoho.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepIryoKikanJoho.IconKind = App.Controls.MenuIconKind.Hospital;
            this.btnRepIryoKikanJoho.IconLineWeight = 0.75F;
            this.btnRepIryoKikanJoho.IconSize = 26;
            this.btnRepIryoKikanJoho.Location = new System.Drawing.Point(251, 70);
            this.btnRepIryoKikanJoho.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepIryoKikanJoho.Name = "btnRepIryoKikanJoho";
            this.btnRepIryoKikanJoho.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepIryoKikanJoho.ShadowSize = 6;
            this.btnRepIryoKikanJoho.Size = new System.Drawing.Size(239, 66);
            this.btnRepIryoKikanJoho.TabIndex = 5;
            this.btnRepIryoKikanJoho.Text = "医療機関情報";
            this.btnRepIryoKikanJoho.TextGap = 15;
            // 
            // btnRepIryoKikanList
            // 
            this.btnRepIryoKikanList.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepIryoKikanList.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepIryoKikanList.CornerRadius = 9;
            this.btnRepIryoKikanList.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepIryoKikanList.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepIryoKikanList.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepIryoKikanList.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepIryoKikanList.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepIryoKikanList.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepIryoKikanList.IconKind = App.Controls.MenuIconKind.BuildingList;
            this.btnRepIryoKikanList.IconLineWeight = 0.75F;
            this.btnRepIryoKikanList.IconSize = 26;
            this.btnRepIryoKikanList.Location = new System.Drawing.Point(498, 70);
            this.btnRepIryoKikanList.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepIryoKikanList.Name = "btnRepIryoKikanList";
            this.btnRepIryoKikanList.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepIryoKikanList.ShadowSize = 6;
            this.btnRepIryoKikanList.Size = new System.Drawing.Size(239, 66);
            this.btnRepIryoKikanList.TabIndex = 6;
            this.btnRepIryoKikanList.Text = "医療機関一覧表";
            this.btnRepIryoKikanList.TextGap = 15;
            // 
            // btnRepKaihiYoteiYear
            // 
            this.btnRepKaihiYoteiYear.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiYoteiYear.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepKaihiYoteiYear.CornerRadius = 9;
            this.btnRepKaihiYoteiYear.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepKaihiYoteiYear.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiYoteiYear.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepKaihiYoteiYear.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepKaihiYoteiYear.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepKaihiYoteiYear.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepKaihiYoteiYear.IconKind = App.Controls.MenuIconKind.CalendarDays;
            this.btnRepKaihiYoteiYear.IconLineWeight = 0.75F;
            this.btnRepKaihiYoteiYear.IconSize = 26;
            this.btnRepKaihiYoteiYear.Location = new System.Drawing.Point(745, 70);
            this.btnRepKaihiYoteiYear.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepKaihiYoteiYear.Name = "btnRepKaihiYoteiYear";
            this.btnRepKaihiYoteiYear.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepKaihiYoteiYear.ShadowSize = 6;
            this.btnRepKaihiYoteiYear.Size = new System.Drawing.Size(239, 66);
            this.btnRepKaihiYoteiYear.TabIndex = 7;
            this.btnRepKaihiYoteiYear.Text = "年間会費徴収予定表";
            this.btnRepKaihiYoteiYear.TextGap = 15;
            // 
            // secKaiinExcel
            // 
            this.secKaiinExcel.BackColor = System.Drawing.Color.Transparent;
            this.secKaiinExcel.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secKaiinExcel.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secKaiinExcel.Controls.Add(this.tblKaiinExcel);
            this.secKaiinExcel.CornerRadius = 10;
            this.secKaiinExcel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.secKaiinExcel.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(88)))), ((int)(((byte)(192)))), ((int)(((byte)(226)))), ((int)(((byte)(208)))));
            this.secKaiinExcel.Font = new System.Drawing.Font("BIZ UDPゴシック", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.secKaiinExcel.HeaderColor = System.Drawing.Color.FromArgb(((int)(((byte)(215)))), ((int)(((byte)(72)))), ((int)(((byte)(176)))), ((int)(((byte)(160)))));
            this.secKaiinExcel.HeaderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(140)))), ((int)(((byte)(132)))), ((int)(((byte)(212)))), ((int)(((byte)(160)))));
            this.secKaiinExcel.HeaderHeight = 38;
            this.secKaiinExcel.HeaderIcon = App.Controls.MenuIconKind.FileSpreadsheet;
            this.secKaiinExcel.HeaderIconLeft = 22;
            this.secKaiinExcel.HeaderIconLineWeight = 0.8F;
            this.secKaiinExcel.HeaderIconSize = 22;
            this.secKaiinExcel.Location = new System.Drawing.Point(0, 402);
            this.secKaiinExcel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 0);
            this.secKaiinExcel.Name = "secKaiinExcel";
            this.secKaiinExcel.Padding = new System.Windows.Forms.Padding(14, 12, 13, 6);
            this.secKaiinExcel.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secKaiinExcel.ShadowSize = 10;
            this.secKaiinExcel.Size = new System.Drawing.Size(1026, 154);
            this.secKaiinExcel.TabIndex = 2;
            this.secKaiinExcel.Title = "Excel出力";
            // 
            // tblKaiinExcel
            // 
            this.tblKaiinExcel.ColumnCount = 3;
            this.tblKaiinExcel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblKaiinExcel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblKaiinExcel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblKaiinExcel.Controls.Add(this.btnXlsKaihiShinsei, 0, 0);
            this.tblKaiinExcel.Controls.Add(this.btnXlsShiminByoin, 1, 0);
            this.tblKaiinExcel.Controls.Add(this.btnXlsNenkanChoshu, 2, 0);
            this.tblKaiinExcel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tblKaiinExcel.Location = new System.Drawing.Point(18, 62);
            this.tblKaiinExcel.Margin = new System.Windows.Forms.Padding(0);
            this.tblKaiinExcel.Name = "tblKaiinExcel";
            this.tblKaiinExcel.RowCount = 2;
            this.tblKaiinExcel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.tblKaiinExcel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tblKaiinExcel.Size = new System.Drawing.Size(991, 74);
            this.tblKaiinExcel.TabIndex = 0;
            // 
            // btnXlsKaihiShinsei
            // 
            this.btnXlsKaihiShinsei.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsKaihiShinsei.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnXlsKaihiShinsei.CornerRadius = 9;
            this.btnXlsKaihiShinsei.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnXlsKaihiShinsei.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsKaihiShinsei.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsKaihiShinsei.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnXlsKaihiShinsei.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(208)))), ((int)(((byte)(240)))), ((int)(((byte)(228)))));
            this.btnXlsKaihiShinsei.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(128)))), ((int)(((byte)(112)))));
            this.btnXlsKaihiShinsei.IconKind = App.Controls.MenuIconKind.FileText;
            this.btnXlsKaihiShinsei.IconLineWeight = 0.75F;
            this.btnXlsKaihiShinsei.IconSize = 26;
            this.btnXlsKaihiShinsei.Location = new System.Drawing.Point(4, 0);
            this.btnXlsKaihiShinsei.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnXlsKaihiShinsei.Name = "btnXlsKaihiShinsei";
            this.btnXlsKaihiShinsei.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnXlsKaihiShinsei.ShadowSize = 6;
            this.btnXlsKaihiShinsei.Size = new System.Drawing.Size(322, 66);
            this.btnXlsKaihiShinsei.TabIndex = 0;
            this.btnXlsKaihiShinsei.Text = "各種医会等申請書";
            this.btnXlsKaihiShinsei.TextGap = 15;
            // 
            // btnXlsShiminByoin
            // 
            this.btnXlsShiminByoin.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsShiminByoin.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnXlsShiminByoin.CornerRadius = 9;
            this.btnXlsShiminByoin.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnXlsShiminByoin.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsShiminByoin.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsShiminByoin.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnXlsShiminByoin.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(208)))), ((int)(((byte)(240)))), ((int)(((byte)(228)))));
            this.btnXlsShiminByoin.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(128)))), ((int)(((byte)(112)))));
            this.btnXlsShiminByoin.IconKind = App.Controls.MenuIconKind.Hospital;
            this.btnXlsShiminByoin.IconLineWeight = 0.75F;
            this.btnXlsShiminByoin.IconSize = 26;
            this.btnXlsShiminByoin.Location = new System.Drawing.Point(334, 0);
            this.btnXlsShiminByoin.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnXlsShiminByoin.Name = "btnXlsShiminByoin";
            this.btnXlsShiminByoin.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnXlsShiminByoin.ShadowSize = 6;
            this.btnXlsShiminByoin.Size = new System.Drawing.Size(322, 66);
            this.btnXlsShiminByoin.TabIndex = 1;
            this.btnXlsShiminByoin.Text = "市民病院在籍者一覧";
            this.btnXlsShiminByoin.TextGap = 15;
            // 
            // btnXlsNenkanChoshu
            // 
            this.btnXlsNenkanChoshu.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsNenkanChoshu.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnXlsNenkanChoshu.CornerRadius = 9;
            this.btnXlsNenkanChoshu.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnXlsNenkanChoshu.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsNenkanChoshu.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsNenkanChoshu.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnXlsNenkanChoshu.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(208)))), ((int)(((byte)(240)))), ((int)(((byte)(228)))));
            this.btnXlsNenkanChoshu.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(128)))), ((int)(((byte)(112)))));
            this.btnXlsNenkanChoshu.IconKind = App.Controls.MenuIconKind.Table;
            this.btnXlsNenkanChoshu.IconLineWeight = 0.75F;
            this.btnXlsNenkanChoshu.IconSize = 26;
            this.btnXlsNenkanChoshu.Location = new System.Drawing.Point(664, 0);
            this.btnXlsNenkanChoshu.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnXlsNenkanChoshu.Name = "btnXlsNenkanChoshu";
            this.btnXlsNenkanChoshu.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnXlsNenkanChoshu.ShadowSize = 6;
            this.btnXlsNenkanChoshu.Size = new System.Drawing.Size(322, 66);
            this.btnXlsNenkanChoshu.TabIndex = 2;
            this.btnXlsNenkanChoshu.Text = "年間会費予定通知・徴収明細書";
            this.btnXlsNenkanChoshu.TextGap = 15;
            // 
            // pnlPageHikiotoshi
            // 
            this.pnlPageHikiotoshi.ColumnCount = 1;
            this.pnlPageHikiotoshi.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.pnlPageHikiotoshi.Controls.Add(this.secHikiotoshiInput, 0, 0);
            this.pnlPageHikiotoshi.Controls.Add(this.secHikiotoshiReport, 0, 1);
            this.pnlPageHikiotoshi.Controls.Add(this.secHikiotoshiExcel, 0, 2);
            this.pnlPageHikiotoshi.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlPageHikiotoshi.Location = new System.Drawing.Point(22, 92);
            this.pnlPageHikiotoshi.Margin = new System.Windows.Forms.Padding(0);
            this.pnlPageHikiotoshi.Name = "pnlPageHikiotoshi";
            this.pnlPageHikiotoshi.RowCount = 4;
            this.pnlPageHikiotoshi.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 166F));
            this.pnlPageHikiotoshi.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 236F));
            this.pnlPageHikiotoshi.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 154F));
            this.pnlPageHikiotoshi.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.pnlPageHikiotoshi.Size = new System.Drawing.Size(1026, 610);
            this.pnlPageHikiotoshi.TabIndex = 2;
            // 
            // secHikiotoshiInput
            // 
            this.secHikiotoshiInput.BackColor = System.Drawing.Color.Transparent;
            this.secHikiotoshiInput.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secHikiotoshiInput.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secHikiotoshiInput.Controls.Add(this.tblHikiotoshiInput);
            this.secHikiotoshiInput.CornerRadius = 10;
            this.secHikiotoshiInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.secHikiotoshiInput.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(88)))), ((int)(((byte)(190)))), ((int)(((byte)(212)))), ((int)(((byte)(240)))));
            this.secHikiotoshiInput.Font = new System.Drawing.Font("BIZ UDPゴシック", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.secHikiotoshiInput.HeaderColor = System.Drawing.Color.FromArgb(((int)(((byte)(200)))), ((int)(((byte)(86)))), ((int)(((byte)(148)))), ((int)(((byte)(214)))));
            this.secHikiotoshiInput.HeaderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(142)))), ((int)(((byte)(186)))), ((int)(((byte)(232)))));
            this.secHikiotoshiInput.HeaderHeight = 38;
            this.secHikiotoshiInput.HeaderIcon = App.Controls.MenuIconKind.FilePlus;
            this.secHikiotoshiInput.HeaderIconLeft = 22;
            this.secHikiotoshiInput.HeaderIconLineWeight = 0.8F;
            this.secHikiotoshiInput.HeaderIconSize = 22;
            this.secHikiotoshiInput.Location = new System.Drawing.Point(0, 0);
            this.secHikiotoshiInput.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.secHikiotoshiInput.Name = "secHikiotoshiInput";
            this.secHikiotoshiInput.Padding = new System.Windows.Forms.Padding(14, 12, 13, 6);
            this.secHikiotoshiInput.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secHikiotoshiInput.ShadowSize = 10;
            this.secHikiotoshiInput.Size = new System.Drawing.Size(1026, 154);
            this.secHikiotoshiInput.TabIndex = 0;
            this.secHikiotoshiInput.Title = "入力・データ作成";
            // 
            // tblHikiotoshiInput
            // 
            this.tblHikiotoshiInput.ColumnCount = 3;
            this.tblHikiotoshiInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblHikiotoshiInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblHikiotoshiInput.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblHikiotoshiInput.Controls.Add(this.btnHikiotoshi, 0, 0);
            this.tblHikiotoshiInput.Controls.Add(this.btnCreateBankFile, 1, 0);
            this.tblHikiotoshiInput.Controls.Add(this.btnCreateIfaxFile, 2, 0);
            this.tblHikiotoshiInput.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tblHikiotoshiInput.Location = new System.Drawing.Point(18, 62);
            this.tblHikiotoshiInput.Margin = new System.Windows.Forms.Padding(0);
            this.tblHikiotoshiInput.Name = "tblHikiotoshiInput";
            this.tblHikiotoshiInput.RowCount = 2;
            this.tblHikiotoshiInput.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.tblHikiotoshiInput.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tblHikiotoshiInput.Size = new System.Drawing.Size(991, 74);
            this.tblHikiotoshiInput.TabIndex = 0;
            // 
            // btnHikiotoshi
            // 
            this.btnHikiotoshi.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnHikiotoshi.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnHikiotoshi.CornerRadius = 9;
            this.btnHikiotoshi.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnHikiotoshi.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnHikiotoshi.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnHikiotoshi.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnHikiotoshi.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnHikiotoshi.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnHikiotoshi.IconKind = App.Controls.MenuIconKind.FileText;
            this.btnHikiotoshi.IconLineWeight = 0.75F;
            this.btnHikiotoshi.IconSize = 26;
            this.btnHikiotoshi.Location = new System.Drawing.Point(4, 0);
            this.btnHikiotoshi.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnHikiotoshi.Name = "btnHikiotoshi";
            this.btnHikiotoshi.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnHikiotoshi.ShadowSize = 6;
            this.btnHikiotoshi.Size = new System.Drawing.Size(322, 66);
            this.btnHikiotoshi.TabIndex = 0;
            this.btnHikiotoshi.Text = "引落データ作成";
            this.btnHikiotoshi.TextGap = 15;
            // 
            // btnCreateBankFile
            // 
            this.btnCreateBankFile.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnCreateBankFile.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnCreateBankFile.CornerRadius = 9;
            this.btnCreateBankFile.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnCreateBankFile.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnCreateBankFile.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnCreateBankFile.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnCreateBankFile.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnCreateBankFile.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnCreateBankFile.IconKind = App.Controls.MenuIconKind.Database;
            this.btnCreateBankFile.IconLineWeight = 0.75F;
            this.btnCreateBankFile.IconSize = 26;
            this.btnCreateBankFile.Location = new System.Drawing.Point(334, 0);
            this.btnCreateBankFile.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnCreateBankFile.Name = "btnCreateBankFile";
            this.btnCreateBankFile.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnCreateBankFile.ShadowSize = 6;
            this.btnCreateBankFile.Size = new System.Drawing.Size(322, 66);
            this.btnCreateBankFile.TabIndex = 1;
            this.btnCreateBankFile.Text = "FBデータ作成";
            this.btnCreateBankFile.TextGap = 15;
            // 
            // btnCreateIfaxFile
            // 
            this.btnCreateIfaxFile.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnCreateIfaxFile.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnCreateIfaxFile.CornerRadius = 9;
            this.btnCreateIfaxFile.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnCreateIfaxFile.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnCreateIfaxFile.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnCreateIfaxFile.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnCreateIfaxFile.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnCreateIfaxFile.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnCreateIfaxFile.IconKind = App.Controls.MenuIconKind.Printer;
            this.btnCreateIfaxFile.IconLineWeight = 0.75F;
            this.btnCreateIfaxFile.IconSize = 26;
            this.btnCreateIfaxFile.Location = new System.Drawing.Point(664, 0);
            this.btnCreateIfaxFile.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnCreateIfaxFile.Name = "btnCreateIfaxFile";
            this.btnCreateIfaxFile.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnCreateIfaxFile.ShadowSize = 6;
            this.btnCreateIfaxFile.Size = new System.Drawing.Size(322, 66);
            this.btnCreateIfaxFile.TabIndex = 2;
            this.btnCreateIfaxFile.Text = "iFAXデータ作成";
            this.btnCreateIfaxFile.TextGap = 15;
            // 
            // secHikiotoshiReport
            // 
            this.secHikiotoshiReport.BackColor = System.Drawing.Color.Transparent;
            this.secHikiotoshiReport.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secHikiotoshiReport.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secHikiotoshiReport.Controls.Add(this.tblHikiotoshiReport);
            this.secHikiotoshiReport.CornerRadius = 10;
            this.secHikiotoshiReport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.secHikiotoshiReport.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(88)))), ((int)(((byte)(190)))), ((int)(((byte)(212)))), ((int)(((byte)(240)))));
            this.secHikiotoshiReport.Font = new System.Drawing.Font("BIZ UDPゴシック", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.secHikiotoshiReport.HeaderColor = System.Drawing.Color.FromArgb(((int)(((byte)(200)))), ((int)(((byte)(50)))), ((int)(((byte)(108)))), ((int)(((byte)(172)))));
            this.secHikiotoshiReport.HeaderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(96)))), ((int)(((byte)(154)))), ((int)(((byte)(206)))));
            this.secHikiotoshiReport.HeaderHeight = 38;
            this.secHikiotoshiReport.HeaderIcon = App.Controls.MenuIconKind.Printer;
            this.secHikiotoshiReport.HeaderIconLeft = 22;
            this.secHikiotoshiReport.HeaderIconLineWeight = 0.8F;
            this.secHikiotoshiReport.HeaderIconSize = 22;
            this.secHikiotoshiReport.Location = new System.Drawing.Point(0, 166);
            this.secHikiotoshiReport.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.secHikiotoshiReport.Name = "secHikiotoshiReport";
            this.secHikiotoshiReport.Padding = new System.Windows.Forms.Padding(14, 12, 13, 6);
            this.secHikiotoshiReport.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secHikiotoshiReport.ShadowSize = 10;
            this.secHikiotoshiReport.Size = new System.Drawing.Size(1026, 224);
            this.secHikiotoshiReport.TabIndex = 1;
            this.secHikiotoshiReport.Title = "帳票";
            // 
            // tblHikiotoshiReport
            // 
            this.tblHikiotoshiReport.ColumnCount = 4;
            this.tblHikiotoshiReport.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblHikiotoshiReport.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblHikiotoshiReport.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblHikiotoshiReport.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblHikiotoshiReport.Controls.Add(this.btnRepHikiMeisai, 0, 0);
            this.tblHikiotoshiReport.Controls.Add(this.btnRepHikiIkaiMeisai, 1, 0);
            this.tblHikiotoshiReport.Controls.Add(this.btnRepHikiIkaiShukei, 2, 0);
            this.tblHikiotoshiReport.Controls.Add(this.btnRepHikiotoshiKakunin, 3, 0);
            this.tblHikiotoshiReport.Controls.Add(this.btnRepSeikyuMinyukin, 0, 1);
            this.tblHikiotoshiReport.Controls.Add(this.btnRepChosyuMeisaiYear, 1, 1);
            this.tblHikiotoshiReport.Controls.Add(this.btnRepHikiKozaShukei, 2, 1);
            this.tblHikiotoshiReport.Controls.Add(this.btnRepAtenaLabel, 3, 1);
            this.tblHikiotoshiReport.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tblHikiotoshiReport.Location = new System.Drawing.Point(18, 62);
            this.tblHikiotoshiReport.Margin = new System.Windows.Forms.Padding(0);
            this.tblHikiotoshiReport.Name = "tblHikiotoshiReport";
            this.tblHikiotoshiReport.RowCount = 3;
            this.tblHikiotoshiReport.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.tblHikiotoshiReport.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.tblHikiotoshiReport.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tblHikiotoshiReport.Size = new System.Drawing.Size(991, 144);
            this.tblHikiotoshiReport.TabIndex = 0;
            // 
            // btnRepHikiMeisai
            // 
            this.btnRepHikiMeisai.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiMeisai.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepHikiMeisai.CornerRadius = 9;
            this.btnRepHikiMeisai.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepHikiMeisai.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiMeisai.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiMeisai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepHikiMeisai.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepHikiMeisai.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepHikiMeisai.IconKind = App.Controls.MenuIconKind.ListChecks;
            this.btnRepHikiMeisai.IconLineWeight = 0.75F;
            this.btnRepHikiMeisai.IconSize = 26;
            this.btnRepHikiMeisai.Location = new System.Drawing.Point(4, 0);
            this.btnRepHikiMeisai.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepHikiMeisai.Name = "btnRepHikiMeisai";
            this.btnRepHikiMeisai.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepHikiMeisai.ShadowSize = 6;
            this.btnRepHikiMeisai.Size = new System.Drawing.Size(239, 66);
            this.btnRepHikiMeisai.TabIndex = 0;
            this.btnRepHikiMeisai.Text = "会員別引落明細表";
            this.btnRepHikiMeisai.TextGap = 15;
            // 
            // btnRepHikiIkaiMeisai
            // 
            this.btnRepHikiIkaiMeisai.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiIkaiMeisai.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepHikiIkaiMeisai.CornerRadius = 9;
            this.btnRepHikiIkaiMeisai.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepHikiIkaiMeisai.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiIkaiMeisai.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiIkaiMeisai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepHikiIkaiMeisai.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepHikiIkaiMeisai.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepHikiIkaiMeisai.IconKind = App.Controls.MenuIconKind.Users;
            this.btnRepHikiIkaiMeisai.IconLineWeight = 0.75F;
            this.btnRepHikiIkaiMeisai.IconSize = 26;
            this.btnRepHikiIkaiMeisai.Location = new System.Drawing.Point(251, 0);
            this.btnRepHikiIkaiMeisai.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepHikiIkaiMeisai.Name = "btnRepHikiIkaiMeisai";
            this.btnRepHikiIkaiMeisai.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepHikiIkaiMeisai.ShadowSize = 6;
            this.btnRepHikiIkaiMeisai.Size = new System.Drawing.Size(239, 66);
            this.btnRepHikiIkaiMeisai.TabIndex = 1;
            this.btnRepHikiIkaiMeisai.Text = "所属医会別\r\n引落明細表";
            this.btnRepHikiIkaiMeisai.TextGap = 15;
            // 
            // btnRepHikiIkaiShukei
            // 
            this.btnRepHikiIkaiShukei.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiIkaiShukei.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepHikiIkaiShukei.CornerRadius = 9;
            this.btnRepHikiIkaiShukei.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepHikiIkaiShukei.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiIkaiShukei.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiIkaiShukei.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepHikiIkaiShukei.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepHikiIkaiShukei.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepHikiIkaiShukei.IconKind = App.Controls.MenuIconKind.Coins;
            this.btnRepHikiIkaiShukei.IconLineWeight = 0.75F;
            this.btnRepHikiIkaiShukei.IconSize = 26;
            this.btnRepHikiIkaiShukei.Location = new System.Drawing.Point(498, 0);
            this.btnRepHikiIkaiShukei.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepHikiIkaiShukei.Name = "btnRepHikiIkaiShukei";
            this.btnRepHikiIkaiShukei.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepHikiIkaiShukei.ShadowSize = 6;
            this.btnRepHikiIkaiShukei.Size = new System.Drawing.Size(239, 66);
            this.btnRepHikiIkaiShukei.TabIndex = 2;
            this.btnRepHikiIkaiShukei.Text = "所属医会別\r\n引落集計表";
            this.btnRepHikiIkaiShukei.TextGap = 15;
            // 
            // btnRepHikiotoshiKakunin
            // 
            this.btnRepHikiotoshiKakunin.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiotoshiKakunin.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepHikiotoshiKakunin.CornerRadius = 9;
            this.btnRepHikiotoshiKakunin.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepHikiotoshiKakunin.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiotoshiKakunin.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiotoshiKakunin.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepHikiotoshiKakunin.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepHikiotoshiKakunin.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepHikiotoshiKakunin.IconKind = App.Controls.MenuIconKind.Calculator;
            this.btnRepHikiotoshiKakunin.IconLineWeight = 0.75F;
            this.btnRepHikiotoshiKakunin.IconSize = 26;
            this.btnRepHikiotoshiKakunin.Location = new System.Drawing.Point(745, 0);
            this.btnRepHikiotoshiKakunin.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepHikiotoshiKakunin.Name = "btnRepHikiotoshiKakunin";
            this.btnRepHikiotoshiKakunin.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepHikiotoshiKakunin.ShadowSize = 6;
            this.btnRepHikiotoshiKakunin.Size = new System.Drawing.Size(239, 66);
            this.btnRepHikiotoshiKakunin.TabIndex = 3;
            this.btnRepHikiotoshiKakunin.Text = "引落金額確認表";
            this.btnRepHikiotoshiKakunin.TextGap = 15;
            // 
            // btnRepSeikyuMinyukin
            // 
            this.btnRepSeikyuMinyukin.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepSeikyuMinyukin.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepSeikyuMinyukin.CornerRadius = 9;
            this.btnRepSeikyuMinyukin.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepSeikyuMinyukin.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepSeikyuMinyukin.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepSeikyuMinyukin.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepSeikyuMinyukin.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepSeikyuMinyukin.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepSeikyuMinyukin.IconKind = App.Controls.MenuIconKind.FileText;
            this.btnRepSeikyuMinyukin.IconLineWeight = 0.75F;
            this.btnRepSeikyuMinyukin.IconSize = 26;
            this.btnRepSeikyuMinyukin.Location = new System.Drawing.Point(4, 70);
            this.btnRepSeikyuMinyukin.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepSeikyuMinyukin.Name = "btnRepSeikyuMinyukin";
            this.btnRepSeikyuMinyukin.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepSeikyuMinyukin.ShadowSize = 6;
            this.btnRepSeikyuMinyukin.Size = new System.Drawing.Size(239, 66);
            this.btnRepSeikyuMinyukin.TabIndex = 4;
            this.btnRepSeikyuMinyukin.Text = "未入金者用請求書";
            this.btnRepSeikyuMinyukin.TextGap = 15;
            // 
            // btnRepChosyuMeisaiYear
            // 
            this.btnRepChosyuMeisaiYear.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepChosyuMeisaiYear.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepChosyuMeisaiYear.CornerRadius = 9;
            this.btnRepChosyuMeisaiYear.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepChosyuMeisaiYear.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepChosyuMeisaiYear.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepChosyuMeisaiYear.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepChosyuMeisaiYear.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepChosyuMeisaiYear.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepChosyuMeisaiYear.IconKind = App.Controls.MenuIconKind.Calendar;
            this.btnRepChosyuMeisaiYear.IconLineWeight = 0.75F;
            this.btnRepChosyuMeisaiYear.IconSize = 26;
            this.btnRepChosyuMeisaiYear.Location = new System.Drawing.Point(251, 70);
            this.btnRepChosyuMeisaiYear.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepChosyuMeisaiYear.Name = "btnRepChosyuMeisaiYear";
            this.btnRepChosyuMeisaiYear.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepChosyuMeisaiYear.ShadowSize = 6;
            this.btnRepChosyuMeisaiYear.Size = new System.Drawing.Size(239, 66);
            this.btnRepChosyuMeisaiYear.TabIndex = 5;
            this.btnRepChosyuMeisaiYear.Text = "年間会費徴収明細書";
            this.btnRepChosyuMeisaiYear.TextGap = 15;
            // 
            // btnRepHikiKozaShukei
            // 
            this.btnRepHikiKozaShukei.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiKozaShukei.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepHikiKozaShukei.CornerRadius = 9;
            this.btnRepHikiKozaShukei.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepHikiKozaShukei.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiKozaShukei.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepHikiKozaShukei.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepHikiKozaShukei.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepHikiKozaShukei.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepHikiKozaShukei.IconKind = App.Controls.MenuIconKind.BarChart;
            this.btnRepHikiKozaShukei.IconLineWeight = 0.75F;
            this.btnRepHikiKozaShukei.IconSize = 26;
            this.btnRepHikiKozaShukei.Location = new System.Drawing.Point(498, 70);
            this.btnRepHikiKozaShukei.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepHikiKozaShukei.Name = "btnRepHikiKozaShukei";
            this.btnRepHikiKozaShukei.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepHikiKozaShukei.ShadowSize = 6;
            this.btnRepHikiKozaShukei.Size = new System.Drawing.Size(239, 66);
            this.btnRepHikiKozaShukei.TabIndex = 6;
            this.btnRepHikiKozaShukei.Text = "引落口座別集計表";
            this.btnRepHikiKozaShukei.TextGap = 15;
            // 
            // btnRepAtenaLabel
            // 
            this.btnRepAtenaLabel.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepAtenaLabel.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnRepAtenaLabel.CornerRadius = 9;
            this.btnRepAtenaLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnRepAtenaLabel.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepAtenaLabel.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnRepAtenaLabel.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnRepAtenaLabel.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnRepAtenaLabel.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnRepAtenaLabel.IconKind = App.Controls.MenuIconKind.Tag;
            this.btnRepAtenaLabel.IconLineWeight = 0.75F;
            this.btnRepAtenaLabel.IconSize = 26;
            this.btnRepAtenaLabel.Location = new System.Drawing.Point(745, 70);
            this.btnRepAtenaLabel.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnRepAtenaLabel.Name = "btnRepAtenaLabel";
            this.btnRepAtenaLabel.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnRepAtenaLabel.ShadowSize = 6;
            this.btnRepAtenaLabel.Size = new System.Drawing.Size(239, 66);
            this.btnRepAtenaLabel.TabIndex = 7;
            this.btnRepAtenaLabel.Text = "宛名ラベル";
            this.btnRepAtenaLabel.TextGap = 15;
            // 
            // secHikiotoshiExcel
            // 
            this.secHikiotoshiExcel.BackColor = System.Drawing.Color.Transparent;
            this.secHikiotoshiExcel.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secHikiotoshiExcel.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secHikiotoshiExcel.Controls.Add(this.tblHikiotoshiExcel);
            this.secHikiotoshiExcel.CornerRadius = 10;
            this.secHikiotoshiExcel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.secHikiotoshiExcel.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(88)))), ((int)(((byte)(192)))), ((int)(((byte)(226)))), ((int)(((byte)(208)))));
            this.secHikiotoshiExcel.Font = new System.Drawing.Font("BIZ UDPゴシック", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.secHikiotoshiExcel.HeaderColor = System.Drawing.Color.FromArgb(((int)(((byte)(215)))), ((int)(((byte)(72)))), ((int)(((byte)(176)))), ((int)(((byte)(160)))));
            this.secHikiotoshiExcel.HeaderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(140)))), ((int)(((byte)(132)))), ((int)(((byte)(212)))), ((int)(((byte)(160)))));
            this.secHikiotoshiExcel.HeaderHeight = 38;
            this.secHikiotoshiExcel.HeaderIcon = App.Controls.MenuIconKind.FileSpreadsheet;
            this.secHikiotoshiExcel.HeaderIconLeft = 22;
            this.secHikiotoshiExcel.HeaderIconLineWeight = 0.8F;
            this.secHikiotoshiExcel.HeaderIconSize = 22;
            this.secHikiotoshiExcel.Location = new System.Drawing.Point(0, 402);
            this.secHikiotoshiExcel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 0);
            this.secHikiotoshiExcel.Name = "secHikiotoshiExcel";
            this.secHikiotoshiExcel.Padding = new System.Windows.Forms.Padding(14, 12, 13, 6);
            this.secHikiotoshiExcel.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secHikiotoshiExcel.ShadowSize = 10;
            this.secHikiotoshiExcel.Size = new System.Drawing.Size(1026, 154);
            this.secHikiotoshiExcel.TabIndex = 2;
            this.secHikiotoshiExcel.Title = "Excel出力";
            // 
            // tblHikiotoshiExcel
            // 
            this.tblHikiotoshiExcel.ColumnCount = 3;
            this.tblHikiotoshiExcel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblHikiotoshiExcel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblHikiotoshiExcel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this.tblHikiotoshiExcel.Controls.Add(this.btnXlsFurikomi, 0, 0);
            this.tblHikiotoshiExcel.Controls.Add(this.btnXlsFurikomiIrai, 1, 0);
            this.tblHikiotoshiExcel.Controls.Add(this.btnXlsNofusho, 2, 0);
            this.tblHikiotoshiExcel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tblHikiotoshiExcel.Location = new System.Drawing.Point(18, 62);
            this.tblHikiotoshiExcel.Margin = new System.Windows.Forms.Padding(0);
            this.tblHikiotoshiExcel.Name = "tblHikiotoshiExcel";
            this.tblHikiotoshiExcel.RowCount = 2;
            this.tblHikiotoshiExcel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 70F));
            this.tblHikiotoshiExcel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tblHikiotoshiExcel.Size = new System.Drawing.Size(991, 74);
            this.tblHikiotoshiExcel.TabIndex = 0;
            // 
            // btnXlsFurikomi
            // 
            this.btnXlsFurikomi.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsFurikomi.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnXlsFurikomi.CornerRadius = 9;
            this.btnXlsFurikomi.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnXlsFurikomi.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsFurikomi.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsFurikomi.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnXlsFurikomi.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(208)))), ((int)(((byte)(240)))), ((int)(((byte)(228)))));
            this.btnXlsFurikomi.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(128)))), ((int)(((byte)(112)))));
            this.btnXlsFurikomi.IconKind = App.Controls.MenuIconKind.FileText;
            this.btnXlsFurikomi.IconLineWeight = 0.75F;
            this.btnXlsFurikomi.IconSize = 26;
            this.btnXlsFurikomi.Location = new System.Drawing.Point(4, 0);
            this.btnXlsFurikomi.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnXlsFurikomi.Name = "btnXlsFurikomi";
            this.btnXlsFurikomi.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnXlsFurikomi.ShadowSize = 6;
            this.btnXlsFurikomi.Size = new System.Drawing.Size(322, 66);
            this.btnXlsFurikomi.TabIndex = 0;
            this.btnXlsFurikomi.Text = "医師信用組合振込データ一覧";
            this.btnXlsFurikomi.TextGap = 15;
            // 
            // btnXlsFurikomiIrai
            // 
            this.btnXlsFurikomiIrai.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsFurikomiIrai.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnXlsFurikomiIrai.CornerRadius = 9;
            this.btnXlsFurikomiIrai.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnXlsFurikomiIrai.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsFurikomiIrai.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsFurikomiIrai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnXlsFurikomiIrai.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(208)))), ((int)(((byte)(240)))), ((int)(((byte)(228)))));
            this.btnXlsFurikomiIrai.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(128)))), ((int)(((byte)(112)))));
            this.btnXlsFurikomiIrai.IconKind = App.Controls.MenuIconKind.Bank;
            this.btnXlsFurikomiIrai.IconLineWeight = 0.75F;
            this.btnXlsFurikomiIrai.IconSize = 26;
            this.btnXlsFurikomiIrai.Location = new System.Drawing.Point(334, 0);
            this.btnXlsFurikomiIrai.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnXlsFurikomiIrai.Name = "btnXlsFurikomiIrai";
            this.btnXlsFurikomiIrai.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnXlsFurikomiIrai.ShadowSize = 6;
            this.btnXlsFurikomiIrai.Size = new System.Drawing.Size(322, 66);
            this.btnXlsFurikomiIrai.TabIndex = 1;
            this.btnXlsFurikomiIrai.Text = "会費振込依頼書";
            this.btnXlsFurikomiIrai.TextGap = 15;
            // 
            // btnXlsNofusho
            // 
            this.btnXlsNofusho.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsNofusho.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnXlsNofusho.CornerRadius = 9;
            this.btnXlsNofusho.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnXlsNofusho.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsNofusho.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnXlsNofusho.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnXlsNofusho.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(208)))), ((int)(((byte)(240)))), ((int)(((byte)(228)))));
            this.btnXlsNofusho.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(20)))), ((int)(((byte)(128)))), ((int)(((byte)(112)))));
            this.btnXlsNofusho.IconKind = App.Controls.MenuIconKind.Receipt;
            this.btnXlsNofusho.IconLineWeight = 0.75F;
            this.btnXlsNofusho.IconSize = 26;
            this.btnXlsNofusho.Location = new System.Drawing.Point(664, 0);
            this.btnXlsNofusho.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnXlsNofusho.Name = "btnXlsNofusho";
            this.btnXlsNofusho.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnXlsNofusho.ShadowSize = 6;
            this.btnXlsNofusho.Size = new System.Drawing.Size(322, 66);
            this.btnXlsNofusho.TabIndex = 2;
            this.btnXlsNofusho.Text = "会費納付書";
            this.btnXlsNofusho.TextGap = 15;
            // 
            // pnlPageMaster
            // 
            this.pnlPageMaster.ColumnCount = 1;
            this.pnlPageMaster.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.pnlPageMaster.Controls.Add(this.secMaster, 0, 0);
            this.pnlPageMaster.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlPageMaster.Location = new System.Drawing.Point(22, 92);
            this.pnlPageMaster.Margin = new System.Windows.Forms.Padding(0);
            this.pnlPageMaster.Name = "pnlPageMaster";
            this.pnlPageMaster.RowCount = 2;
            this.pnlPageMaster.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 198F));
            this.pnlPageMaster.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.pnlPageMaster.Size = new System.Drawing.Size(1026, 610);
            this.pnlPageMaster.TabIndex = 3;
            // 
            // secMaster
            // 
            this.secMaster.BackColor = System.Drawing.Color.Transparent;
            this.secMaster.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secMaster.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secMaster.Controls.Add(this.tblMaster);
            this.secMaster.CornerRadius = 10;
            this.secMaster.Dock = System.Windows.Forms.DockStyle.Fill;
            this.secMaster.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(88)))), ((int)(((byte)(200)))), ((int)(((byte)(212)))), ((int)(((byte)(230)))));
            this.secMaster.Font = new System.Drawing.Font("BIZ UDPゴシック", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.secMaster.HeaderHeight = 0;
            this.secMaster.Location = new System.Drawing.Point(0, 0);
            this.secMaster.Margin = new System.Windows.Forms.Padding(0, 0, 0, 0);
            this.secMaster.Name = "secMaster";
            this.secMaster.Padding = new System.Windows.Forms.Padding(14, 14, 13, 8);
            this.secMaster.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secMaster.ShadowSize = 10;
            this.secMaster.Size = new System.Drawing.Size(1026, 198);
            this.secMaster.TabIndex = 0;
            // 
            // tblMaster
            // 
            this.tblMaster.ColumnCount = 4;
            this.tblMaster.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblMaster.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblMaster.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblMaster.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 25F));
            this.tblMaster.Controls.Add(this.btnMasterBasic, 0, 0);
            this.tblMaster.Controls.Add(this.btnMasterTantosha, 1, 0);
            this.tblMaster.Controls.Add(this.btnMasterBankCode, 2, 0);
            this.tblMaster.Controls.Add(this.btnMasterKaihi, 3, 0);
            this.tblMaster.Controls.Add(this.btnMasterShinryoka, 0, 1);
            this.tblMaster.Controls.Add(this.btnMasterIryoKikan, 1, 1);
            this.tblMaster.Controls.Add(this.btnMasterIkaiKaihi, 2, 1);
            this.tblMaster.Controls.Add(this.btnMasterKyuDataIko, 3, 1);
            this.tblMaster.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tblMaster.Location = new System.Drawing.Point(18, 18);
            this.tblMaster.Margin = new System.Windows.Forms.Padding(0);
            this.tblMaster.Name = "tblMaster";
            this.tblMaster.RowCount = 3;
            this.tblMaster.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 78F));
            this.tblMaster.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 78F));
            this.tblMaster.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.tblMaster.Size = new System.Drawing.Size(991, 160);
            this.tblMaster.TabIndex = 0;
            // 
            // btnMasterBasic
            // 
            this.btnMasterBasic.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterBasic.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnMasterBasic.CornerRadius = 9;
            this.btnMasterBasic.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnMasterBasic.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterBasic.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterBasic.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnMasterBasic.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnMasterBasic.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnMasterBasic.IconKind = App.Controls.MenuIconKind.Gear;
            this.btnMasterBasic.IconLineWeight = 0.75F;
            this.btnMasterBasic.IconSize = 26;
            this.btnMasterBasic.Location = new System.Drawing.Point(4, 0);
            this.btnMasterBasic.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnMasterBasic.Name = "btnMasterBasic";
            this.btnMasterBasic.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnMasterBasic.ShadowSize = 6;
            this.btnMasterBasic.Size = new System.Drawing.Size(239, 74);
            this.btnMasterBasic.TabIndex = 0;
            this.btnMasterBasic.Text = "基本情報";
            this.btnMasterBasic.TextGap = 15;
            // 
            // btnMasterTantosha
            // 
            this.btnMasterTantosha.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterTantosha.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnMasterTantosha.CornerRadius = 9;
            this.btnMasterTantosha.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnMasterTantosha.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterTantosha.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterTantosha.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnMasterTantosha.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnMasterTantosha.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnMasterTantosha.IconKind = App.Controls.MenuIconKind.User;
            this.btnMasterTantosha.IconLineWeight = 0.75F;
            this.btnMasterTantosha.IconSize = 26;
            this.btnMasterTantosha.Location = new System.Drawing.Point(251, 0);
            this.btnMasterTantosha.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnMasterTantosha.Name = "btnMasterTantosha";
            this.btnMasterTantosha.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnMasterTantosha.ShadowSize = 6;
            this.btnMasterTantosha.Size = new System.Drawing.Size(239, 74);
            this.btnMasterTantosha.TabIndex = 1;
            this.btnMasterTantosha.Text = "担当者マスター";
            this.btnMasterTantosha.TextGap = 15;
            // 
            // btnMasterBankCode
            // 
            this.btnMasterBankCode.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterBankCode.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnMasterBankCode.CornerRadius = 9;
            this.btnMasterBankCode.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnMasterBankCode.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterBankCode.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterBankCode.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnMasterBankCode.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnMasterBankCode.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnMasterBankCode.IconKind = App.Controls.MenuIconKind.Bank;
            this.btnMasterBankCode.IconLineWeight = 0.75F;
            this.btnMasterBankCode.IconSize = 26;
            this.btnMasterBankCode.Location = new System.Drawing.Point(498, 0);
            this.btnMasterBankCode.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnMasterBankCode.Name = "btnMasterBankCode";
            this.btnMasterBankCode.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnMasterBankCode.ShadowSize = 6;
            this.btnMasterBankCode.Size = new System.Drawing.Size(239, 74);
            this.btnMasterBankCode.TabIndex = 2;
            this.btnMasterBankCode.Text = "銀行マスター";
            this.btnMasterBankCode.TextGap = 15;
            // 
            // btnMasterKaihi
            // 
            this.btnMasterKaihi.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterKaihi.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnMasterKaihi.CornerRadius = 9;
            this.btnMasterKaihi.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnMasterKaihi.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterKaihi.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterKaihi.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnMasterKaihi.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnMasterKaihi.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnMasterKaihi.IconKind = App.Controls.MenuIconKind.Coins;
            this.btnMasterKaihi.IconLineWeight = 0.75F;
            this.btnMasterKaihi.IconSize = 26;
            this.btnMasterKaihi.Location = new System.Drawing.Point(745, 0);
            this.btnMasterKaihi.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnMasterKaihi.Name = "btnMasterKaihi";
            this.btnMasterKaihi.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnMasterKaihi.ShadowSize = 6;
            this.btnMasterKaihi.Size = new System.Drawing.Size(239, 74);
            this.btnMasterKaihi.TabIndex = 3;
            this.btnMasterKaihi.Text = "会費マスター";
            this.btnMasterKaihi.TextGap = 15;
            // 
            // btnMasterShinryoka
            // 
            this.btnMasterShinryoka.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterShinryoka.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnMasterShinryoka.CornerRadius = 9;
            this.btnMasterShinryoka.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnMasterShinryoka.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterShinryoka.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterShinryoka.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnMasterShinryoka.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnMasterShinryoka.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnMasterShinryoka.IconKind = App.Controls.MenuIconKind.Stethoscope;
            this.btnMasterShinryoka.IconLineWeight = 0.75F;
            this.btnMasterShinryoka.IconSize = 26;
            this.btnMasterShinryoka.Location = new System.Drawing.Point(4, 78);
            this.btnMasterShinryoka.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnMasterShinryoka.Name = "btnMasterShinryoka";
            this.btnMasterShinryoka.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnMasterShinryoka.ShadowSize = 6;
            this.btnMasterShinryoka.Size = new System.Drawing.Size(239, 74);
            this.btnMasterShinryoka.TabIndex = 4;
            this.btnMasterShinryoka.Text = "診療科目マスター";
            this.btnMasterShinryoka.TextGap = 15;
            // 
            // btnMasterIryoKikan
            // 
            this.btnMasterIryoKikan.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterIryoKikan.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnMasterIryoKikan.CornerRadius = 9;
            this.btnMasterIryoKikan.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnMasterIryoKikan.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterIryoKikan.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterIryoKikan.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnMasterIryoKikan.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnMasterIryoKikan.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnMasterIryoKikan.IconKind = App.Controls.MenuIconKind.Hospital;
            this.btnMasterIryoKikan.IconLineWeight = 0.75F;
            this.btnMasterIryoKikan.IconSize = 26;
            this.btnMasterIryoKikan.Location = new System.Drawing.Point(251, 78);
            this.btnMasterIryoKikan.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnMasterIryoKikan.Name = "btnMasterIryoKikan";
            this.btnMasterIryoKikan.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnMasterIryoKikan.ShadowSize = 6;
            this.btnMasterIryoKikan.Size = new System.Drawing.Size(239, 74);
            this.btnMasterIryoKikan.TabIndex = 5;
            this.btnMasterIryoKikan.Text = "医療機関マスター";
            this.btnMasterIryoKikan.TextGap = 15;
            // 
            // btnMasterIkaiKaihi
            // 
            this.btnMasterIkaiKaihi.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterIkaiKaihi.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnMasterIkaiKaihi.CornerRadius = 9;
            this.btnMasterIkaiKaihi.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnMasterIkaiKaihi.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterIkaiKaihi.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterIkaiKaihi.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnMasterIkaiKaihi.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnMasterIkaiKaihi.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnMasterIkaiKaihi.IconKind = App.Controls.MenuIconKind.DocumentCoin;
            this.btnMasterIkaiKaihi.IconLineWeight = 0.75F;
            this.btnMasterIkaiKaihi.IconSize = 26;
            this.btnMasterIkaiKaihi.Location = new System.Drawing.Point(498, 78);
            this.btnMasterIkaiKaihi.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnMasterIkaiKaihi.Name = "btnMasterIkaiKaihi";
            this.btnMasterIkaiKaihi.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnMasterIkaiKaihi.ShadowSize = 6;
            this.btnMasterIkaiKaihi.Size = new System.Drawing.Size(239, 74);
            this.btnMasterIkaiKaihi.TabIndex = 6;
            this.btnMasterIkaiKaihi.Text = "医会会費マスター";
            this.btnMasterIkaiKaihi.TextGap = 15;
            // 
            // btnMasterKyuDataIko
            // 
            this.btnMasterKyuDataIko.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(245)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterKyuDataIko.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(130)))), ((int)(((byte)(176)))), ((int)(((byte)(190)))), ((int)(((byte)(208)))));
            this.btnMasterKyuDataIko.CornerRadius = 9;
            this.btnMasterKyuDataIko.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnMasterKyuDataIko.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterKyuDataIko.FillGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(48)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.btnMasterKyuDataIko.Font = new System.Drawing.Font("BIZ UDPゴシック", 11.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.btnMasterKyuDataIko.HoverFillColor = System.Drawing.Color.FromArgb(((int)(((byte)(225)))), ((int)(((byte)(206)))), ((int)(((byte)(230)))), ((int)(((byte)(250)))));
            this.btnMasterKyuDataIko.IconColor = System.Drawing.Color.FromArgb(((int)(((byte)(16)))), ((int)(((byte)(86)))), ((int)(((byte)(150)))));
            this.btnMasterKyuDataIko.IconKind = App.Controls.MenuIconKind.Database;
            this.btnMasterKyuDataIko.IconLineWeight = 0.75F;
            this.btnMasterKyuDataIko.IconSize = 26;
            this.btnMasterKyuDataIko.Location = new System.Drawing.Point(745, 78);
            this.btnMasterKyuDataIko.Margin = new System.Windows.Forms.Padding(4, 0, 4, 4);
            this.btnMasterKyuDataIko.Name = "btnMasterKyuDataIko";
            this.btnMasterKyuDataIko.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.btnMasterKyuDataIko.ShadowSize = 6;
            this.btnMasterKyuDataIko.Size = new System.Drawing.Size(239, 74);
            this.btnMasterKyuDataIko.TabIndex = 7;
            this.btnMasterKyuDataIko.Text = "旧データ移行";
            this.btnMasterKyuDataIko.TextGap = 15;
            // 
            // pnlHeading
            // 
            this.pnlHeading.Controls.Add(this.icoHeading);
            this.pnlHeading.Controls.Add(this.lblHeading);
            this.pnlHeading.Controls.Add(this.pnlHeadingLineAccent);
            this.pnlHeading.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlHeading.Location = new System.Drawing.Point(22, 0);
            this.pnlHeading.Margin = new System.Windows.Forms.Padding(4);
            this.pnlHeading.Name = "pnlHeading";
            this.pnlHeading.Size = new System.Drawing.Size(1026, 92);
            this.pnlHeading.TabIndex = 0;
            // 
            // icoHeading
            // 
            this.icoHeading.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(32)))), ((int)(((byte)(100)))), ((int)(((byte)(161)))));
            this.icoHeading.IconKind = App.Controls.MenuIconKind.DoubleSlash;
            this.icoHeading.LineWeight = 0.9F;
            this.icoHeading.Location = new System.Drawing.Point(2, 25);
            this.icoHeading.Margin = new System.Windows.Forms.Padding(4);
            this.icoHeading.Name = "icoHeading";
            this.icoHeading.Size = new System.Drawing.Size(36, 36);
            this.icoHeading.TabIndex = 0;
            this.icoHeading.TabStop = false;
            // 
            // lblHeading
            // 
            this.lblHeading.Font = new System.Drawing.Font("BIZ UDPゴシック", 20F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblHeading.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(17)))), ((int)(((byte)(42)))), ((int)(((byte)(74)))));
            this.lblHeading.Location = new System.Drawing.Point(46, 17);
            this.lblHeading.Margin = new System.Windows.Forms.Padding(4);
            this.lblHeading.Name = "lblHeading";
            this.lblHeading.Size = new System.Drawing.Size(600, 53);
            this.lblHeading.TabIndex = 1;
            this.lblHeading.TabStop = false;
            this.lblHeading.Text = "会員登録";
            // 
            // pnlHeadingLineAccent
            // 
            this.pnlHeadingLineAccent.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(32)))), ((int)(((byte)(100)))), ((int)(((byte)(161)))));
            this.pnlHeadingLineAccent.Location = new System.Drawing.Point(46, 70);
            this.pnlHeadingLineAccent.Margin = new System.Windows.Forms.Padding(4);
            this.pnlHeadingLineAccent.Name = "pnlHeadingLineAccent";
            this.pnlHeadingLineAccent.Size = new System.Drawing.Size(54, 3);
            this.pnlHeadingLineAccent.TabIndex = 2;
            // 
            // pnlFooter
            // 
            this.pnlFooter.Controls.Add(this.lblVersion);
            this.pnlFooter.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlFooter.Location = new System.Drawing.Point(22, 702);
            this.pnlFooter.Margin = new System.Windows.Forms.Padding(4);
            this.pnlFooter.Name = "pnlFooter";
            this.pnlFooter.Size = new System.Drawing.Size(1026, 28);
            this.pnlFooter.TabIndex = 4;
            // 
            // lblVersion
            // 
            this.lblVersion.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblVersion.Font = new System.Drawing.Font("BIZ UDPゴシック", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblVersion.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(46)))), ((int)(((byte)(60)))), ((int)(((byte)(84)))));
            this.lblVersion.Location = new System.Drawing.Point(826, 2);
            this.lblVersion.Margin = new System.Windows.Forms.Padding(4);
            this.lblVersion.Name = "lblVersion";
            this.lblVersion.Size = new System.Drawing.Size(200, 24);
            this.lblVersion.TabIndex = 0;
            this.lblVersion.TabStop = false;
            this.lblVersion.Text = "Version";
            this.lblVersion.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // FormMain2
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(115F, 115F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(250)))), ((int)(((byte)(251)))), ((int)(((byte)(252)))));
            this.BackgroundImage = global::App.Properties.Resources.BackgroundWave2;
            this.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.ClientSize = new System.Drawing.Size(1294, 845);
            this.Controls.Add(this.pnlContent);
            this.Controls.Add(this.pnlNav);
            this.Controls.Add(this.pnlToolbar);
            this.Controls.Add(this.pnlHeader);
            this.Font = new System.Drawing.Font("BIZ UDPゴシック", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(34)))), ((int)(((byte)(56)))));
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Margin = new System.Windows.Forms.Padding(4);
            this.Name = "FormMain2";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "会員管理システム";
            this.pnlHeader.ResumeLayout(false);
            this.pnlToolbar.ResumeLayout(false);
            this.pnlNav.ResumeLayout(false);
            this.pnlContent.ResumeLayout(false);
            this.pnlPageKaiin.ResumeLayout(false);
            this.secKaiinInput.ResumeLayout(false);
            this.tblKaiinInput.ResumeLayout(false);
            this.secKaiinReport.ResumeLayout(false);
            this.tblKaiinReport.ResumeLayout(false);
            this.secKaiinExcel.ResumeLayout(false);
            this.tblKaiinExcel.ResumeLayout(false);
            this.pnlPageHikiotoshi.ResumeLayout(false);
            this.secHikiotoshiInput.ResumeLayout(false);
            this.tblHikiotoshiInput.ResumeLayout(false);
            this.secHikiotoshiReport.ResumeLayout(false);
            this.tblHikiotoshiReport.ResumeLayout(false);
            this.secHikiotoshiExcel.ResumeLayout(false);
            this.tblHikiotoshiExcel.ResumeLayout(false);
            this.pnlPageMaster.ResumeLayout(false);
            this.secMaster.ResumeLayout(false);
            this.tblMaster.ResumeLayout(false);
            this.pnlHeading.ResumeLayout(false);
            this.pnlFooter.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private App.Controls.SectionPanel pnlHeader;
        private App.Controls.IconBox iconLogo;
        private App.Controls.SingleLineLabel lblCorporateType;
        private App.Controls.SingleLineLabel lblOrganization;
        private App.Controls.BufferedPanel sepHeaderLeft;
        private App.Controls.SingleLineLabel lblAppTitle;
        private App.Controls.BufferedPanel sepHeaderRight;
        private App.Controls.SingleLineLabel lblLoginUser;
        private App.Controls.BufferedPanel pnlHeaderBorder;
        private App.Controls.SectionPanel pnlToolbar;
        private App.Controls.ToolbarButton btnDataSave;
        private App.Controls.BufferedPanel sepToolbar1;
        private App.Controls.ToolbarButton btnDataRestore;
        private App.Controls.BufferedPanel sepToolbar2;
        private App.Controls.ToolbarButton btnRemoteSupport;
        private App.Controls.BufferedPanel sepToolbar3;
        private App.Controls.ToolbarButton btnLogout;
        private App.Controls.BufferedPanel pnlToolbarBorder;
        private App.Controls.SectionPanel pnlNav;
        private App.Controls.SideMenuButton navKaiin;
        private App.Controls.SideMenuButton navHikiotoshi;
        private App.Controls.SideMenuButton navMaster;
        private App.Controls.BufferedPanel pnlNavBorder;
        private App.Controls.BufferedPanel pnlContent;
        private App.Controls.BufferedTableLayoutPanel pnlPageKaiin;
        private App.Controls.SectionPanel secKaiinInput;
        private App.Controls.BufferedTableLayoutPanel tblKaiinInput;
        private App.Controls.CardTileButton btnKaiin;
        private App.Controls.CardTileButton btnMamisImport;
        private App.Controls.SectionPanel secKaiinReport;
        private App.Controls.BufferedTableLayoutPanel tblKaiinReport;
        private App.Controls.CardTileButton btnRepKaiinJoho;
        private App.Controls.CardTileButton btnRepKaiinList;
        private App.Controls.CardTileButton btnRepKaihiUchiwakeMonth;
        private App.Controls.CardTileButton btnRepKaihiUchiwakeYear;
        private App.Controls.CardTileButton btnRepKaihiList;
        private App.Controls.CardTileButton btnRepIryoKikanJoho;
        private App.Controls.CardTileButton btnRepIryoKikanList;
        private App.Controls.CardTileButton btnRepKaihiYoteiYear;
        private App.Controls.SectionPanel secKaiinExcel;
        private App.Controls.BufferedTableLayoutPanel tblKaiinExcel;
        private App.Controls.CardTileButton btnXlsKaihiShinsei;
        private App.Controls.CardTileButton btnXlsShiminByoin;
        private App.Controls.CardTileButton btnXlsNenkanChoshu;
        private App.Controls.BufferedTableLayoutPanel pnlPageHikiotoshi;
        private App.Controls.SectionPanel secHikiotoshiInput;
        private App.Controls.BufferedTableLayoutPanel tblHikiotoshiInput;
        private App.Controls.CardTileButton btnHikiotoshi;
        private App.Controls.CardTileButton btnCreateBankFile;
        private App.Controls.CardTileButton btnCreateIfaxFile;
        private App.Controls.SectionPanel secHikiotoshiReport;
        private App.Controls.BufferedTableLayoutPanel tblHikiotoshiReport;
        private App.Controls.CardTileButton btnRepHikiMeisai;
        private App.Controls.CardTileButton btnRepHikiIkaiMeisai;
        private App.Controls.CardTileButton btnRepHikiIkaiShukei;
        private App.Controls.CardTileButton btnRepHikiotoshiKakunin;
        private App.Controls.CardTileButton btnRepSeikyuMinyukin;
        private App.Controls.CardTileButton btnRepChosyuMeisaiYear;
        private App.Controls.CardTileButton btnRepHikiKozaShukei;
        private App.Controls.CardTileButton btnRepAtenaLabel;
        private App.Controls.SectionPanel secHikiotoshiExcel;
        private App.Controls.BufferedTableLayoutPanel tblHikiotoshiExcel;
        private App.Controls.CardTileButton btnXlsFurikomi;
        private App.Controls.CardTileButton btnXlsFurikomiIrai;
        private App.Controls.CardTileButton btnXlsNofusho;
        private App.Controls.BufferedTableLayoutPanel pnlPageMaster;
        private App.Controls.SectionPanel secMaster;
        private App.Controls.BufferedTableLayoutPanel tblMaster;
        private App.Controls.CardTileButton btnMasterBasic;
        private App.Controls.CardTileButton btnMasterTantosha;
        private App.Controls.CardTileButton btnMasterBankCode;
        private App.Controls.CardTileButton btnMasterKaihi;
        private App.Controls.CardTileButton btnMasterShinryoka;
        private App.Controls.CardTileButton btnMasterIryoKikan;
        private App.Controls.CardTileButton btnMasterIkaiKaihi;
        private App.Controls.CardTileButton btnMasterKyuDataIko;
        private App.Controls.BufferedPanel pnlHeading;
        private App.Controls.IconBox icoHeading;
        private App.Controls.SingleLineLabel lblHeading;
        private App.Controls.BufferedPanel pnlHeadingLineAccent;
        private App.Controls.BufferedPanel pnlFooter;
        private App.Controls.SingleLineLabel lblVersion;
    }
}
