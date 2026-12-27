
namespace App
{
    partial class FormOutHikiotoshiIkaiMeisai2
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
            this.lblKikan = new ComponentSUI.SLabel();
            this.rdoTangetsu = new ComponentSUI.SRadioButton();
            this.rdoFukusu = new ComponentSUI.SRadioButton();
            this.lblTaishoYM = new ComponentSUI.SLabel();
            this.iTaishoYM = new ComponentSUI.SDateBox();
            this.lblTaishoYMRange = new ComponentSUI.SLabel();
            this.iTaishoYMTo = new ComponentSUI.SDateBox();
            this.lblIkai = new ComponentSUI.SLabel();
            this.iIkaiFrom = new ComponentSUI.STableComboBox();
            this.lblIkaiRange = new ComponentSUI.SLabel();
            this.iIkaiTo = new ComponentSUI.STableComboBox();
            this.lblCost = new ComponentSUI.SLabel();
            this.iCostFrom = new ComponentSUI.SNumberBox();
            this.lblCostRange = new ComponentSUI.SLabel();
            this.iCostTo = new ComponentSUI.SNumberBox();
            this.secBody.SuspendLayout();
            this.SuspendLayout();
            // 
            // funckey
            // 
            this.funckey.Location = new System.Drawing.Point(0, 239);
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
            this.lblHeading.Text = "所属医会別引落明細表";
            // 
            // secBody
            // 
            this.secBody.BackColor = System.Drawing.Color.Transparent;
            this.secBody.BorderColor = System.Drawing.Color.FromArgb(((int)(((byte)(235)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))), ((int)(((byte)(255)))));
            this.secBody.BorderGradientColor = System.Drawing.Color.FromArgb(((int)(((byte)(150)))), ((int)(((byte)(196)))), ((int)(((byte)(208)))), ((int)(((byte)(222)))));
            this.secBody.Controls.Add(this.lblKikan);
            this.secBody.Controls.Add(this.rdoTangetsu);
            this.secBody.Controls.Add(this.rdoFukusu);
            this.secBody.Controls.Add(this.lblTaishoYM);
            this.secBody.Controls.Add(this.iTaishoYM);
            this.secBody.Controls.Add(this.lblTaishoYMRange);
            this.secBody.Controls.Add(this.iTaishoYMTo);
            this.secBody.Controls.Add(this.lblIkai);
            this.secBody.Controls.Add(this.iIkaiFrom);
            this.secBody.Controls.Add(this.lblIkaiRange);
            this.secBody.Controls.Add(this.iIkaiTo);
            this.secBody.Controls.Add(this.lblCost);
            this.secBody.Controls.Add(this.iCostFrom);
            this.secBody.Controls.Add(this.lblCostRange);
            this.secBody.Controls.Add(this.iCostTo);
            this.secBody.CornerRadius = 8;
            this.secBody.FillColor = System.Drawing.Color.FromArgb(((int)(((byte)(108)))), ((int)(((byte)(245)))), ((int)(((byte)(245)))), ((int)(((byte)(255)))));
            this.secBody.HeaderHeight = 0;
            this.secBody.Location = new System.Drawing.Point(10, 46);
            this.secBody.Name = "secBody";
            this.secBody.ShadowColor = System.Drawing.Color.FromArgb(((int)(((byte)(60)))), ((int)(((byte)(84)))), ((int)(((byte)(120)))));
            this.secBody.ShadowSize = 6;
            this.secBody.Size = new System.Drawing.Size(560, 173);
            this.secBody.TabIndex = 0;
            // 
            // lblKikan
            // 
            this.lblKikan.BackColor = System.Drawing.Color.Transparent;
            this.lblKikan.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblKikan.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblKikan.Location = new System.Drawing.Point(26, 24);
            this.lblKikan.Name = "lblKikan";
            this.lblKikan.Size = new System.Drawing.Size(118, 24);
            this.lblKikan.TabIndex = 105;
            this.lblKikan.TabStop = false;
            this.lblKikan.Text = "期間指定";
            // 
            // rdoTangetsu
            // 
            this.rdoTangetsu.Location = new System.Drawing.Point(150, 24);
            this.rdoTangetsu.Name = "rdoTangetsu";
            this.rdoTangetsu.Size = new System.Drawing.Size(80, 24);
            this.rdoTangetsu.TabIndex = 0;
            this.rdoTangetsu.TabStop = true;
            this.rdoTangetsu.Text = "単月";
            this.rdoTangetsu.UseVisualStyleBackColor = false;
            // 
            // rdoFukusu
            // 
            this.rdoFukusu.Location = new System.Drawing.Point(240, 24);
            this.rdoFukusu.Name = "rdoFukusu";
            this.rdoFukusu.Size = new System.Drawing.Size(100, 24);
            this.rdoFukusu.TabIndex = 1;
            this.rdoFukusu.TabStop = true;
            this.rdoFukusu.Text = "複数月";
            this.rdoFukusu.UseVisualStyleBackColor = false;
            // 
            // lblTaishoYM
            // 
            this.lblTaishoYM.BackColor = System.Drawing.Color.Transparent;
            this.lblTaishoYM.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblTaishoYM.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblTaishoYM.Location = new System.Drawing.Point(26, 55);
            this.lblTaishoYM.Name = "lblTaishoYM";
            this.lblTaishoYM.Required = true;
            this.lblTaishoYM.Size = new System.Drawing.Size(118, 24);
            this.lblTaishoYM.TabIndex = 100;
            this.lblTaishoYM.TabStop = false;
            this.lblTaishoYM.Text = "対象年月";
            // 
            // iTaishoYM
            // 
            this.iTaishoYM.DateFormat = ComponentSUI.SDateFormat.YearMonth;
            this.iTaishoYM.Location = new System.Drawing.Point(150, 55);
            this.iTaishoYM.Name = "iTaishoYM";
            //¶ 2026/12/27 CC Q794 空のときは SDateBox の入力の例を出す。必須はラベルの Required の印で示すため、PlaceholderText="入力必須" は入れない
            this.iTaishoYM.Size = new System.Drawing.Size(160, 24);
            this.iTaishoYM.TabIndex = 2;
            // 
            // lblTaishoYMRange
            // 
            this.lblTaishoYMRange.BackColor = System.Drawing.Color.Transparent;
            this.lblTaishoYMRange.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblTaishoYMRange.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblTaishoYMRange.Location = new System.Drawing.Point(310, 55);
            this.lblTaishoYMRange.Name = "lblTaishoYMRange";
            this.lblTaishoYMRange.Size = new System.Drawing.Size(20, 24);
            this.lblTaishoYMRange.TabIndex = 106;
            this.lblTaishoYMRange.TabStop = false;
            this.lblTaishoYMRange.Text = "～";
            this.lblTaishoYMRange.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // iTaishoYMTo
            // 
            this.iTaishoYMTo.DateFormat = ComponentSUI.SDateFormat.YearMonth;
            this.iTaishoYMTo.Location = new System.Drawing.Point(330, 55);
            this.iTaishoYMTo.Name = "iTaishoYMTo";
            this.iTaishoYMTo.Size = new System.Drawing.Size(160, 24);
            this.iTaishoYMTo.TabIndex = 3;
            // 
            // lblIkai
            // 
            this.lblIkai.BackColor = System.Drawing.Color.Transparent;
            this.lblIkai.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIkai.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblIkai.Location = new System.Drawing.Point(26, 86);
            this.lblIkai.Name = "lblIkai";
            this.lblIkai.Size = new System.Drawing.Size(118, 24);
            this.lblIkai.TabIndex = 101;
            this.lblIkai.TabStop = false;
            this.lblIkai.Text = "医会";
            // 
            // iIkaiFrom
            // 
            this.iIkaiFrom.Location = new System.Drawing.Point(150, 86);
            this.iIkaiFrom.Name = "iIkaiFrom";
            this.iIkaiFrom.Size = new System.Drawing.Size(160, 24);
            this.iIkaiFrom.TabIndex = 4;
            // 
            // lblIkaiRange
            // 
            this.lblIkaiRange.BackColor = System.Drawing.Color.Transparent;
            this.lblIkaiRange.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblIkaiRange.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblIkaiRange.Location = new System.Drawing.Point(310, 86);
            this.lblIkaiRange.Name = "lblIkaiRange";
            this.lblIkaiRange.Size = new System.Drawing.Size(20, 24);
            this.lblIkaiRange.TabIndex = 102;
            this.lblIkaiRange.TabStop = false;
            this.lblIkaiRange.Text = "～";
            this.lblIkaiRange.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // iIkaiTo
            // 
            this.iIkaiTo.Location = new System.Drawing.Point(330, 86);
            this.iIkaiTo.Name = "iIkaiTo";
            this.iIkaiTo.Size = new System.Drawing.Size(160, 24);
            this.iIkaiTo.TabIndex = 5;
            // 
            // lblCost
            // 
            this.lblCost.BackColor = System.Drawing.Color.Transparent;
            this.lblCost.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblCost.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(38)))), ((int)(((byte)(86)))), ((int)(((byte)(134)))));
            this.lblCost.Location = new System.Drawing.Point(26, 117);
            this.lblCost.Name = "lblCost";
            this.lblCost.Size = new System.Drawing.Size(118, 24);
            this.lblCost.TabIndex = 103;
            this.lblCost.TabStop = false;
            this.lblCost.Text = "金額";
            // 
            // iCostFrom
            // 
            this.iCostFrom.Location = new System.Drawing.Point(150, 117);
            this.iCostFrom.Name = "iCostFrom";
            this.iCostFrom.Size = new System.Drawing.Size(160, 24);
            this.iCostFrom.TabIndex = 6;
            // 
            // lblCostRange
            // 
            this.lblCostRange.BackColor = System.Drawing.Color.Transparent;
            this.lblCostRange.Font = new System.Drawing.Font("BIZ UDPゴシック", 10.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
            this.lblCostRange.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(38)))), ((int)(((byte)(62)))));
            this.lblCostRange.Location = new System.Drawing.Point(310, 117);
            this.lblCostRange.Name = "lblCostRange";
            this.lblCostRange.Size = new System.Drawing.Size(20, 24);
            this.lblCostRange.TabIndex = 104;
            this.lblCostRange.TabStop = false;
            this.lblCostRange.Text = "～";
            this.lblCostRange.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // iCostTo
            // 
            this.iCostTo.Location = new System.Drawing.Point(330, 117);
            this.iCostTo.Name = "iCostTo";
            this.iCostTo.Size = new System.Drawing.Size(160, 24);
            this.iCostTo.TabIndex = 7;
            // 
            // FormOutHikiotoshiIkaiMeisai2
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(10F, 24F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackgroundImage = global::App.Properties.Resources.BackgroundWave;
            this.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.ClientSize = new System.Drawing.Size(580, 305);
            this.Controls.Add(this.secBody);
            this.Controls.Add(this.lblHeading);
            this.Controls.Add(this.icoHeading);
            this.Controls.Add(this.funckey);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.KeyPreview = true;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormOutHikiotoshiIkaiMeisai2";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "所属医会別引落明細表";
            this.Controls.SetChildIndex(this.funckey, 0);
            this.Controls.SetChildIndex(this.icoHeading, 0);
            this.Controls.SetChildIndex(this.lblHeading, 0);
            this.Controls.SetChildIndex(this.secBody, 0);
            this.secBody.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private ComponentSUI.FunctionKeyBar funckey;
        private ComponentSUI.IconBox icoHeading;
        private ComponentSUI.SLabel lblHeading;
        private ComponentSUI.SectionPanel secBody;
        private ComponentSUI.SLabel lblKikan;
        private ComponentSUI.SRadioButton rdoTangetsu;
        private ComponentSUI.SRadioButton rdoFukusu;
        private ComponentSUI.SLabel lblTaishoYM;
        private ComponentSUI.SDateBox iTaishoYM;
        private ComponentSUI.SLabel lblTaishoYMRange;
        private ComponentSUI.SDateBox iTaishoYMTo;
        private ComponentSUI.SLabel lblIkai;
        private ComponentSUI.STableComboBox iIkaiFrom;
        private ComponentSUI.SLabel lblIkaiRange;
        private ComponentSUI.STableComboBox iIkaiTo;
        private ComponentSUI.SLabel lblCost;
        private ComponentSUI.SNumberBox iCostFrom;
        private ComponentSUI.SLabel lblCostRange;
        private ComponentSUI.SNumberBox iCostTo;
    }
}
