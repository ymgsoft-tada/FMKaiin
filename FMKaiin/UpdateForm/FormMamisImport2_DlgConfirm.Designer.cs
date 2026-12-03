
namespace App
{
    partial class FormMamisImport2_DlgConfirm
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormMamisImport2_DlgConfirm));
            this.funckey = new ComponentSUI.FunctionKeyBar();
            this.icoHeading = new ComponentSUI.IconBox();
            this.lblHeading = new ComponentSUI.SLabel();
            this.secBody = new ComponentSUI.SectionPanel();
            this.lblSummary = new ComponentSUI.SLabel();
            this.lblSetting = new ComponentSUI.SLabel();
            this.gridHead = new C1.Win.C1TrueDBGrid.C1TrueDBGrid();
            this.lblDetail = new ComponentSUI.SLabel();
            this.gridDetail = new C1.Win.C1TrueDBGrid.C1TrueDBGrid();
            this.secBody.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.gridHead)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridDetail)).BeginInit();
            this.SuspendLayout();
            // 
            // funckey
            // 
            this.funckey.Location = new System.Drawing.Point(0, 666);
            this.funckey.Name = "funckey";
            this.funckey.Size = new System.Drawing.Size(1100, 66);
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
            this.lblHeading.Text = "取込確認";
            // 
            // secBody
            // 
            this.secBody.BackColor = System.Drawing.Color.Transparent;
            this.secBody.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secBody.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secBody.Controls.Add(this.lblSummary);
            this.secBody.Controls.Add(this.lblSetting);
            this.secBody.Controls.Add(this.gridHead);
            this.secBody.Controls.Add(this.lblDetail);
            this.secBody.Controls.Add(this.gridDetail);
            this.secBody.CornerRadius = 8;
            this.secBody.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(108)))), ((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(255)))));
            this.secBody.HeaderHeight = 0;
            this.secBody.Location = new System.Drawing.Point(10, 46);
            this.secBody.Name = "secBody";
            this.secBody.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secBody.ShadowSize = 6;
            this.secBody.Size = new System.Drawing.Size(1080, 600);
            this.secBody.TabIndex = 0;
            // 
            // lblSummary
            // 
            this.lblSummary.BackColor = System.Drawing.Color.Transparent;
            this.lblSummary.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblSummary.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblSummary.Location = new System.Drawing.Point(16, 16);
            this.lblSummary.Name = "lblSummary";
            this.lblSummary.Size = new System.Drawing.Size(1048, 24);
            this.lblSummary.TabIndex = 101;
            this.lblSummary.TabStop = false;
            this.lblSummary.Text = "CSVの会員数";
            // 
            // lblSetting
            // 
            this.lblSetting.BackColor = System.Drawing.Color.Transparent;
            this.lblSetting.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblSetting.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblSetting.Location = new System.Drawing.Point(16, 42);
            this.lblSetting.Name = "lblSetting";
            this.lblSetting.Size = new System.Drawing.Size(1048, 24);
            this.lblSetting.TabIndex = 103;
            this.lblSetting.TabStop = false;
            this.lblSetting.Text = "取込項目";
            // 
            // gridHead
            // 
            this.gridHead.CaptionHeight = 16;
            this.gridHead.GroupByCaption = "列でグループ化するには、ここに列ヘッダをドラッグします。";
            this.gridHead.Images.Add(((System.Drawing.Image)(resources.GetObject("gridHead.Images"))));
            this.gridHead.Location = new System.Drawing.Point(16, 72);
            this.gridHead.Name = "gridHead";
            this.gridHead.PreviewInfo.Caption = "印刷プレビューウィンドウ";
            this.gridHead.PreviewInfo.Location = new System.Drawing.Point(0, 0);
            this.gridHead.PreviewInfo.Size = new System.Drawing.Size(0, 0);
            this.gridHead.PreviewInfo.ZoomFactor = 75D;
            this.gridHead.PrintInfo.MeasurementDevice = C1.Win.C1TrueDBGrid.PrintInfo.MeasurementDeviceEnum.Screen;
            this.gridHead.PrintInfo.MeasurementPrinterName = null;
            this.gridHead.PrintInfo.PageSettings = ((System.Drawing.Printing.PageSettings)(resources.GetObject("gridHead.PrintInfo.PageSettings")));
            this.gridHead.PropBag = resources.GetString("gridHead.PropBag");
            this.gridHead.RowHeight = 14;
            this.gridHead.Size = new System.Drawing.Size(1048, 246);
            this.gridHead.TabIndex = 0;
            this.gridHead.UseCompatibleTextRendering = false;
            // 
            // lblDetail
            // 
            this.lblDetail.BackColor = System.Drawing.Color.Transparent;
            this.lblDetail.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblDetail.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblDetail.Location = new System.Drawing.Point(16, 328);
            this.lblDetail.Name = "lblDetail";
            this.lblDetail.Size = new System.Drawing.Size(1048, 24);
            this.lblDetail.TabIndex = 102;
            this.lblDetail.TabStop = false;
            this.lblDetail.Text = "選択中の会員の取込内容";
            // 
            // gridDetail
            // 
            this.gridDetail.CaptionHeight = 16;
            this.gridDetail.GroupByCaption = "列でグループ化するには、ここに列ヘッダをドラッグします。";
            this.gridDetail.Images.Add(((System.Drawing.Image)(resources.GetObject("gridDetail.Images"))));
            this.gridDetail.Location = new System.Drawing.Point(16, 358);
            this.gridDetail.Name = "gridDetail";
            this.gridDetail.PreviewInfo.Caption = "印刷プレビューウィンドウ";
            this.gridDetail.PreviewInfo.Location = new System.Drawing.Point(0, 0);
            this.gridDetail.PreviewInfo.Size = new System.Drawing.Size(0, 0);
            this.gridDetail.PreviewInfo.ZoomFactor = 75D;
            this.gridDetail.PrintInfo.MeasurementDevice = C1.Win.C1TrueDBGrid.PrintInfo.MeasurementDeviceEnum.Screen;
            this.gridDetail.PrintInfo.MeasurementPrinterName = null;
            this.gridDetail.PrintInfo.PageSettings = ((System.Drawing.Printing.PageSettings)(resources.GetObject("gridDetail.PrintInfo.PageSettings")));
            this.gridDetail.PropBag = resources.GetString("gridDetail.PropBag");
            this.gridDetail.RowHeight = 14;
            this.gridDetail.Size = new System.Drawing.Size(1048, 220);
            this.gridDetail.TabIndex = 1;
            this.gridDetail.UseCompatibleTextRendering = false;
            // 
            // FormMamisImport2_DlgConfirm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 24F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackgroundImage = global::App.Properties.Resources.BackgroundWave;
            this.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.ClientSize = new System.Drawing.Size(1100, 732);
            this.Controls.Add(this.secBody);
            this.Controls.Add(this.lblHeading);
            this.Controls.Add(this.icoHeading);
            this.Controls.Add(this.funckey);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.KeyPreview = true;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormMamisImport2_DlgConfirm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "MAMISデータ取込：取込確認";
            this.Controls.SetChildIndex(this.funckey, 0);
            this.Controls.SetChildIndex(this.icoHeading, 0);
            this.Controls.SetChildIndex(this.lblHeading, 0);
            this.Controls.SetChildIndex(this.secBody, 0);
            this.secBody.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.gridHead)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.gridDetail)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentSUI.FunctionKeyBar funckey;
        private ComponentSUI.IconBox icoHeading;
        private ComponentSUI.SLabel lblHeading;
        private ComponentSUI.SectionPanel secBody;
        private ComponentSUI.SLabel lblSummary;
        private ComponentSUI.SLabel lblSetting;
        private C1.Win.C1TrueDBGrid.C1TrueDBGrid gridHead;
        private ComponentSUI.SLabel lblDetail;
        private C1.Win.C1TrueDBGrid.C1TrueDBGrid gridDetail;
    }
}
