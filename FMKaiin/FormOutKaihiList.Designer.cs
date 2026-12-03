
namespace App
{
	partial class FormOutKaihiList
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
			if (disposing && ( components != null ))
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
			this.ycLabelEx6 = new YControlLabelEx.YcLabelEx();
			this.funckey = new ComponentSUI.FunctionKeyBar();
			this.lblTitle = new YControlLabelEx.YcLabelEx();
			this.ycLabelEx3 = new YControlLabelEx.YcLabelEx();
			this.iKaihiFrom = new App.UcTableComboBox();
			this.iKaihiTo = new App.UcTableComboBox();
			this.iTypeKaihiFrom = new GControlGcComboBoxEx.GcComboBoxEx(this.components);
			this.ycLabelEx14 = new YControlLabelEx.YcLabelEx();
			this.iTypeKaihiTo = new GControlGcComboBoxEx.GcComboBoxEx(this.components);
			this.iFlgBankList = new YControlYcCheckBoxEx.YcCheckBoxEx();
			((System.ComponentModel.ISupportInitialize)(this.iTypeKaihiFrom)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.iTypeKaihiTo)).BeginInit();
			this.SuspendLayout();
			// 
			// ycLabelEx6
			// 
			this.ycLabelEx6.BackColor = System.Drawing.Color.SteelBlue;
			this.ycLabelEx6.BackColor2 = System.Drawing.Color.Empty;
			this.ycLabelEx6.DisabledBackColor = System.Drawing.SystemColors.ControlDark;
			this.ycLabelEx6.Font = new System.Drawing.Font("メイリオ", 9.75F);
			this.ycLabelEx6.ForeColor = System.Drawing.Color.White;
			this.ycLabelEx6.ForeShadowColor = System.Drawing.Color.Empty;
			this.ycLabelEx6.IconImage = null;
			this.ycLabelEx6.LabelBorderStyle = YControlLabelEx.YcLabelEx.SingleBorderStyle.FixedRoundLeft;
			this.ycLabelEx6.Location = new System.Drawing.Point(24, 104);
			this.ycLabelEx6.Name = "ycLabelEx6";
			this.ycLabelEx6.SingleBorderColor = System.Drawing.Color.Empty;
			this.ycLabelEx6.Size = new System.Drawing.Size(100, 25);
			this.ycLabelEx6.TabIndex = 75;
			this.ycLabelEx6.Text = "会費";
			this.ycLabelEx6.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
			// 
			// funckey
			// 
			this.funckey.Location = new System.Drawing.Point(0, 222);
			this.funckey.Name = "funckey";
			this.funckey.Size = new System.Drawing.Size(491, 66);
			this.funckey.TabIndex = 74;
			// 
			// lblTitle
			// 
			this.lblTitle.AutoSize = true;
			this.lblTitle.BackColor2 = System.Drawing.Color.Empty;
			this.lblTitle.DisabledBackColor = System.Drawing.SystemColors.ControlDark;
			this.lblTitle.Font = new System.Drawing.Font("メイリオ", 11.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblTitle.ForeShadowColor = System.Drawing.Color.Empty;
			this.lblTitle.IconImage = null;
			this.lblTitle.Location = new System.Drawing.Point(44, 17);
			this.lblTitle.Name = "lblTitle";
			this.lblTitle.SingleBorderColor = System.Drawing.Color.Empty;
			this.lblTitle.Size = new System.Drawing.Size(70, 23);
			this.lblTitle.TabIndex = 73;
			this.lblTitle.Text = "出力条件";
			// 
			// ycLabelEx3
			// 
			this.ycLabelEx3.BackColor = System.Drawing.Color.SteelBlue;
			this.ycLabelEx3.BackColor2 = System.Drawing.Color.Empty;
			this.ycLabelEx3.DisabledBackColor = System.Drawing.SystemColors.ControlDark;
			this.ycLabelEx3.ForeShadowColor = System.Drawing.Color.Empty;
			this.ycLabelEx3.IconImage = null;
			this.ycLabelEx3.LabelBorderStyle = YControlLabelEx.YcLabelEx.SingleBorderStyle.FixedRound;
			this.ycLabelEx3.Location = new System.Drawing.Point(24, 13);
			this.ycLabelEx3.Name = "ycLabelEx3";
			this.ycLabelEx3.SingleBorderColor = System.Drawing.Color.Empty;
			this.ycLabelEx3.Size = new System.Drawing.Size(10, 29);
			this.ycLabelEx3.TabIndex = 72;
			// 
			// iKaihiFrom
			// 
			this.iKaihiFrom.BackColor = System.Drawing.Color.Transparent;
			this.iKaihiFrom.ComboBorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iKaihiFrom.CompareValue = null;
			this.iKaihiFrom.ContentAlignment = System.Drawing.ContentAlignment.MiddleLeft;
			this.iKaihiFrom.DBView = null;
			this.iKaihiFrom.DiabledBackColor = System.Drawing.SystemColors.Control;
			this.iKaihiFrom.DisabledForeColor = System.Drawing.SystemColors.GrayText;
			this.iKaihiFrom.DropDownSize = new System.Drawing.Size(100, 44);
			this.iKaihiFrom.EnterImeMode = System.Windows.Forms.ImeMode.NoControl;
			this.iKaihiFrom.ForeColor = System.Drawing.Color.Transparent;
			this.iKaihiFrom.HighlightText = true;
			this.iKaihiFrom.Location = new System.Drawing.Point(130, 104);
			this.iKaihiFrom.Name = "iKaihiFrom";
			this.iKaihiFrom.RowFilter = "";
			this.iKaihiFrom.SelectedIndexNullLeave = -1;
			this.iKaihiFrom.Size = new System.Drawing.Size(138, 25);
			this.iKaihiFrom.Sort = "";
			this.iKaihiFrom.TabIndex = 3;
			this.iKaihiFrom.TextSubItemIndex = -1;
			// 
			// iKaihiTo
			// 
			this.iKaihiTo.BackColor = System.Drawing.Color.Transparent;
			this.iKaihiTo.ComboBorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iKaihiTo.CompareValue = null;
			this.iKaihiTo.ContentAlignment = System.Drawing.ContentAlignment.MiddleLeft;
			this.iKaihiTo.DBView = null;
			this.iKaihiTo.DiabledBackColor = System.Drawing.SystemColors.Control;
			this.iKaihiTo.DisabledForeColor = System.Drawing.SystemColors.GrayText;
			this.iKaihiTo.DropDownSize = new System.Drawing.Size(100, 44);
			this.iKaihiTo.EnterImeMode = System.Windows.Forms.ImeMode.NoControl;
			this.iKaihiTo.ForeColor = System.Drawing.Color.Transparent;
			this.iKaihiTo.HighlightText = true;
			this.iKaihiTo.Location = new System.Drawing.Point(316, 104);
			this.iKaihiTo.Name = "iKaihiTo";
			this.iKaihiTo.RowFilter = "";
			this.iKaihiTo.SelectedIndexNullLeave = -1;
			this.iKaihiTo.Size = new System.Drawing.Size(138, 25);
			this.iKaihiTo.Sort = "";
			this.iKaihiTo.TabIndex = 4;
			this.iKaihiTo.TextSubItemIndex = -1;
			// 
			// iTypeKaihiFrom
			// 
			this.iTypeKaihiFrom.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iTypeKaihiFrom.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.iTypeKaihiFrom.ExCompareContent = null;
			this.iTypeKaihiFrom.ExCompareValue = null;
			this.iTypeKaihiFrom.ExDataSource = null;
			this.iTypeKaihiFrom.ExFocusHighlight = true;
			this.iTypeKaihiFrom.FlatStyle = GrapeCity.Win.Editors.FlatStyleEx.Flat;
			this.iTypeKaihiFrom.ListHeaderPane.Height = 27;
			this.iTypeKaihiFrom.ListHeaderPane.Visible = false;
			this.iTypeKaihiFrom.Location = new System.Drawing.Point(130, 55);
			this.iTypeKaihiFrom.Name = "iTypeKaihiFrom";
			this.iTypeKaihiFrom.SingleBorderColor = System.Drawing.Color.DarkGray;
			this.iTypeKaihiFrom.Size = new System.Drawing.Size(105, 25);
			this.iTypeKaihiFrom.TabIndex = 1;
			// 
			// ycLabelEx14
			// 
			this.ycLabelEx14.BackColor = System.Drawing.Color.SteelBlue;
			this.ycLabelEx14.BackColor2 = System.Drawing.Color.Empty;
			this.ycLabelEx14.DisabledBackColor = System.Drawing.SystemColors.ControlDark;
			this.ycLabelEx14.Font = new System.Drawing.Font("メイリオ", 9.75F);
			this.ycLabelEx14.ForeColor = System.Drawing.Color.White;
			this.ycLabelEx14.ForeShadowColor = System.Drawing.Color.Empty;
			this.ycLabelEx14.IconImage = null;
			this.ycLabelEx14.LabelBorderStyle = YControlLabelEx.YcLabelEx.SingleBorderStyle.FixedRoundLeft;
			this.ycLabelEx14.Location = new System.Drawing.Point(24, 55);
			this.ycLabelEx14.Name = "ycLabelEx14";
			this.ycLabelEx14.SingleBorderColor = System.Drawing.Color.Empty;
			this.ycLabelEx14.Size = new System.Drawing.Size(100, 25);
			this.ycLabelEx14.TabIndex = 394;
			this.ycLabelEx14.Text = "会費区分";
			this.ycLabelEx14.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
			// 
			// iTypeKaihiTo
			// 
			this.iTypeKaihiTo.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iTypeKaihiTo.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
			this.iTypeKaihiTo.ExCompareContent = null;
			this.iTypeKaihiTo.ExCompareValue = null;
			this.iTypeKaihiTo.ExDataSource = null;
			this.iTypeKaihiTo.ExFocusHighlight = true;
			this.iTypeKaihiTo.FlatStyle = GrapeCity.Win.Editors.FlatStyleEx.Flat;
			this.iTypeKaihiTo.ListHeaderPane.Height = 27;
			this.iTypeKaihiTo.ListHeaderPane.Visible = false;
			this.iTypeKaihiTo.Location = new System.Drawing.Point(316, 55);
			this.iTypeKaihiTo.Name = "iTypeKaihiTo";
			this.iTypeKaihiTo.SingleBorderColor = System.Drawing.Color.DarkGray;
			this.iTypeKaihiTo.Size = new System.Drawing.Size(105, 25);
			this.iTypeKaihiTo.TabIndex = 2;
			// 
			// iFlgBankList
			// 
			this.iFlgBankList.AutoSize = true;
			this.iFlgBankList.DisabledBackColor = System.Drawing.SystemColors.Control;
			this.iFlgBankList.Location = new System.Drawing.Point(130, 155);
			this.iFlgBankList.Name = "iFlgBankList";
			this.iFlgBankList.Position = YControlYcCheckBoxEx.YcCheckBoxEx.CheckBoxExPosition.Normal;
			this.iFlgBankList.SingleBorderColor = System.Drawing.Color.DimGray;
			this.iFlgBankList.Size = new System.Drawing.Size(119, 24);
			this.iFlgBankList.TabIndex = 5;
			this.iFlgBankList.Text = "銀行情報出力有";
			this.iFlgBankList.UseVisualStyleBackColor = true;
			// 
			// FormOutKaihiList
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 20F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(491, 288);
			this.Controls.Add(this.iFlgBankList);
			this.Controls.Add(this.iTypeKaihiTo);
			this.Controls.Add(this.iTypeKaihiFrom);
			this.Controls.Add(this.ycLabelEx14);
			this.Controls.Add(this.iKaihiTo);
			this.Controls.Add(this.iKaihiFrom);
			this.Controls.Add(this.ycLabelEx6);
			this.Controls.Add(this.funckey);
			this.Controls.Add(this.lblTitle);
			this.Controls.Add(this.ycLabelEx3);
			this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
			this.KeyPreview = true;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "FormOutKaihiList";
			this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
			this.Text = "会費種別一覧表";
			this.Controls.SetChildIndex(this.ycLabelEx3, 0);
			this.Controls.SetChildIndex(this.lblTitle, 0);
			this.Controls.SetChildIndex(this.funckey, 0);
			this.Controls.SetChildIndex(this.ycLabelEx6, 0);
			this.Controls.SetChildIndex(this.iKaihiFrom, 0);
			this.Controls.SetChildIndex(this.iKaihiTo, 0);
			this.Controls.SetChildIndex(this.ycLabelEx14, 0);
			this.Controls.SetChildIndex(this.iTypeKaihiFrom, 0);
			this.Controls.SetChildIndex(this.iTypeKaihiTo, 0);
			this.Controls.SetChildIndex(this.iFlgBankList, 0);
			((System.ComponentModel.ISupportInitialize)(this.iTypeKaihiFrom)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.iTypeKaihiTo)).EndInit();
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion
		private YControlLabelEx.YcLabelEx ycLabelEx6;
		private ComponentSUI.FunctionKeyBar funckey;
		private YControlLabelEx.YcLabelEx lblTitle;
		private YControlLabelEx.YcLabelEx ycLabelEx3;
		private UcTableComboBox iKaihiFrom;
		private UcTableComboBox iKaihiTo;
		private GControlGcComboBoxEx.GcComboBoxEx iTypeKaihiFrom;
		private YControlLabelEx.YcLabelEx ycLabelEx14;
		private GControlGcComboBoxEx.GcComboBoxEx iTypeKaihiTo;
		private YControlYcCheckBoxEx.YcCheckBoxEx iFlgBankList;
	}
}