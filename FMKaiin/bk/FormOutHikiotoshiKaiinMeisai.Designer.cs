
namespace App
{
	partial class FormOutHikiotoshiKaiinMeisai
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
			this.iCostTo = new GControlGcTextBoxEx.GcTextBoxEx();
			this.iCostFrom = new GControlGcTextBoxEx.GcTextBoxEx();
			this.iTaishoYMFrom = new App.UcDate();
			this.ycLabelEx33 = new YControlLabelEx.YcLabelEx();
			this.ycLabelEx14 = new YControlLabelEx.YcLabelEx();
			this.iKaiinTo = new App.UcTableComboBox();
			this.iKaiinFrom = new App.UcTableComboBox();
			this.ycLabelEx6 = new YControlLabelEx.YcLabelEx();
			this.funckey = new GrapeCity.Win.Bars.GcFunctionKey();
			this.lblTitle = new YControlLabelEx.YcLabelEx();
			this.ycLabelEx3 = new YControlLabelEx.YcLabelEx();
			this.iTaishoYMTo = new App.UcDate();
			((System.ComponentModel.ISupportInitialize)(this.iCostTo)).BeginInit();
			((System.ComponentModel.ISupportInitialize)(this.iCostFrom)).BeginInit();
			this.SuspendLayout();
			// 
			// iCostTo
			// 
			this.iCostTo.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iCostTo.ExFocusHighlight = true;
			this.iCostTo.ImeStr = "";
			this.iCostTo.Location = new System.Drawing.Point(320, 137);
			this.iCostTo.Name = "iCostTo";
			this.iCostTo.SingleBorderColor = System.Drawing.Color.DarkGray;
			this.iCostTo.Size = new System.Drawing.Size(88, 23);
			this.iCostTo.TabIndex = 423;
			// 
			// iCostFrom
			// 
			this.iCostFrom.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iCostFrom.ExFocusHighlight = true;
			this.iCostFrom.ImeStr = "";
			this.iCostFrom.Location = new System.Drawing.Point(134, 137);
			this.iCostFrom.Name = "iCostFrom";
			this.iCostFrom.SingleBorderColor = System.Drawing.Color.DarkGray;
			this.iCostFrom.Size = new System.Drawing.Size(88, 23);
			this.iCostFrom.TabIndex = 422;
			// 
			// iTaishoYMFrom
			// 
			this.iTaishoYMFrom.DisabledBackColor = System.Drawing.SystemColors.Control;
			this.iTaishoYMFrom.DisabledForeColor = System.Drawing.Color.Black;
			this.iTaishoYMFrom.Location = new System.Drawing.Point(135, 53);
			this.iTaishoYMFrom.Name = "iTaishoYMFrom";
			this.iTaishoYMFrom.SingleBorderColor = System.Drawing.Color.DarkGray;
			this.iTaishoYMFrom.Size = new System.Drawing.Size(115, 25);
			this.iTaishoYMFrom.TabIndex = 419;
			this.iTaishoYMFrom.UcBackColor = System.Drawing.SystemColors.Window;
			this.iTaishoYMFrom.UcBorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iTaishoYMFrom.UcCalenderMaxDate = new System.DateTime(2100, 12, 31, 23, 59, 59, 0);
			this.iTaishoYMFrom.UcCalenderMinDate = new System.DateTime(1868, 1, 1, 0, 0, 0, 0);
			this.iTaishoYMFrom.UcEnabled = true;
			this.iTaishoYMFrom.UcFormat = App.UcDate.UcDateFormat.YYYYMMDD;
			this.iTaishoYMFrom.UcReadOnly = false;
			this.iTaishoYMFrom.UcSideButton = true;
			this.iTaishoYMFrom.UcValue = new System.DateTime(2023, 3, 23, 15, 30, 51, 214);
			// 
			// ycLabelEx33
			// 
			this.ycLabelEx33.BackColor = System.Drawing.Color.SteelBlue;
			this.ycLabelEx33.BackColor2 = System.Drawing.Color.Empty;
			this.ycLabelEx33.DisabledBackColor = System.Drawing.SystemColors.ControlDark;
			this.ycLabelEx33.ForeColor = System.Drawing.Color.White;
			this.ycLabelEx33.ForeShadowColor = System.Drawing.Color.Empty;
			this.ycLabelEx33.IconImage = null;
			this.ycLabelEx33.LabelBorderStyle = YControlLabelEx.YcLabelEx.SingleBorderStyle.FixedRoundLeft;
			this.ycLabelEx33.Location = new System.Drawing.Point(28, 53);
			this.ycLabelEx33.Name = "ycLabelEx33";
			this.ycLabelEx33.SingleBorderColor = System.Drawing.Color.Empty;
			this.ycLabelEx33.Size = new System.Drawing.Size(100, 25);
			this.ycLabelEx33.TabIndex = 429;
			this.ycLabelEx33.Text = "対象年月";
			this.ycLabelEx33.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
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
			this.ycLabelEx14.Location = new System.Drawing.Point(28, 136);
			this.ycLabelEx14.Name = "ycLabelEx14";
			this.ycLabelEx14.SingleBorderColor = System.Drawing.Color.Empty;
			this.ycLabelEx14.Size = new System.Drawing.Size(100, 25);
			this.ycLabelEx14.TabIndex = 428;
			this.ycLabelEx14.Text = "金額";
			this.ycLabelEx14.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
			// 
			// iKaiinTo
			// 
			this.iKaiinTo.BackColor = System.Drawing.Color.Transparent;
			this.iKaiinTo.ComboBorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iKaiinTo.CompareValue = null;
			this.iKaiinTo.ContentAlignment = System.Drawing.ContentAlignment.MiddleLeft;
			this.iKaiinTo.DBView = null;
			this.iKaiinTo.DiabledBackColor = System.Drawing.SystemColors.Control;
			this.iKaiinTo.DisabledForeColor = System.Drawing.SystemColors.GrayText;
			this.iKaiinTo.DropDownSize = new System.Drawing.Size(100, 44);
			this.iKaiinTo.EnterImeMode = System.Windows.Forms.ImeMode.NoControl;
			this.iKaiinTo.ForeColor = System.Drawing.Color.Transparent;
			this.iKaiinTo.HighlightText = true;
			this.iKaiinTo.Location = new System.Drawing.Point(320, 93);
			this.iKaiinTo.Name = "iKaiinTo";
			this.iKaiinTo.RowFilter = "";
			this.iKaiinTo.SelectedIndexNullLeave = -1;
			this.iKaiinTo.Size = new System.Drawing.Size(138, 25);
			this.iKaiinTo.Sort = "";
			this.iKaiinTo.TabIndex = 421;
			this.iKaiinTo.TextSubItemIndex = -1;
			// 
			// iKaiinFrom
			// 
			this.iKaiinFrom.BackColor = System.Drawing.Color.Transparent;
			this.iKaiinFrom.ComboBorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iKaiinFrom.CompareValue = null;
			this.iKaiinFrom.ContentAlignment = System.Drawing.ContentAlignment.MiddleLeft;
			this.iKaiinFrom.DBView = null;
			this.iKaiinFrom.DiabledBackColor = System.Drawing.SystemColors.Control;
			this.iKaiinFrom.DisabledForeColor = System.Drawing.SystemColors.GrayText;
			this.iKaiinFrom.DropDownSize = new System.Drawing.Size(100, 44);
			this.iKaiinFrom.EnterImeMode = System.Windows.Forms.ImeMode.NoControl;
			this.iKaiinFrom.ForeColor = System.Drawing.Color.Transparent;
			this.iKaiinFrom.HighlightText = true;
			this.iKaiinFrom.Location = new System.Drawing.Point(134, 93);
			this.iKaiinFrom.Name = "iKaiinFrom";
			this.iKaiinFrom.RowFilter = "";
			this.iKaiinFrom.SelectedIndexNullLeave = -1;
			this.iKaiinFrom.Size = new System.Drawing.Size(138, 25);
			this.iKaiinFrom.Sort = "";
			this.iKaiinFrom.TabIndex = 420;
			this.iKaiinFrom.TextSubItemIndex = -1;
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
			this.ycLabelEx6.Location = new System.Drawing.Point(28, 93);
			this.ycLabelEx6.Name = "ycLabelEx6";
			this.ycLabelEx6.SingleBorderColor = System.Drawing.Color.Empty;
			this.ycLabelEx6.Size = new System.Drawing.Size(100, 25);
			this.ycLabelEx6.TabIndex = 427;
			this.ycLabelEx6.Text = "会員";
			this.ycLabelEx6.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
			// 
			// funckey
			// 
			this.funckey.Location = new System.Drawing.Point(0, 189);
			this.funckey.Name = "funckey";
			this.funckey.Size = new System.Drawing.Size(491, 25);
			this.funckey.TabIndex = 426;
			this.funckey.Text = "gcFunctionKey1";
			// 
			// lblTitle
			// 
			this.lblTitle.AutoSize = true;
			this.lblTitle.BackColor2 = System.Drawing.Color.Empty;
			this.lblTitle.DisabledBackColor = System.Drawing.SystemColors.ControlDark;
			this.lblTitle.Font = new System.Drawing.Font("メイリオ", 11.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(128)));
			this.lblTitle.ForeShadowColor = System.Drawing.Color.Empty;
			this.lblTitle.IconImage = null;
			this.lblTitle.Location = new System.Drawing.Point(44, 11);
			this.lblTitle.Name = "lblTitle";
			this.lblTitle.SingleBorderColor = System.Drawing.Color.Empty;
			this.lblTitle.Size = new System.Drawing.Size(70, 23);
			this.lblTitle.TabIndex = 425;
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
			this.ycLabelEx3.Location = new System.Drawing.Point(24, 7);
			this.ycLabelEx3.Name = "ycLabelEx3";
			this.ycLabelEx3.SingleBorderColor = System.Drawing.Color.Empty;
			this.ycLabelEx3.Size = new System.Drawing.Size(10, 29);
			this.ycLabelEx3.TabIndex = 424;
			// 
			// iTaishoYMTo
			// 
			this.iTaishoYMTo.DisabledBackColor = System.Drawing.SystemColors.Control;
			this.iTaishoYMTo.DisabledForeColor = System.Drawing.Color.Black;
			this.iTaishoYMTo.Location = new System.Drawing.Point(320, 53);
			this.iTaishoYMTo.Name = "iTaishoYMTo";
			this.iTaishoYMTo.SingleBorderColor = System.Drawing.Color.DarkGray;
			this.iTaishoYMTo.Size = new System.Drawing.Size(115, 25);
			this.iTaishoYMTo.TabIndex = 430;
			this.iTaishoYMTo.UcBackColor = System.Drawing.SystemColors.Window;
			this.iTaishoYMTo.UcBorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
			this.iTaishoYMTo.UcCalenderMaxDate = new System.DateTime(2100, 12, 31, 23, 59, 59, 0);
			this.iTaishoYMTo.UcCalenderMinDate = new System.DateTime(1868, 1, 1, 0, 0, 0, 0);
			this.iTaishoYMTo.UcEnabled = true;
			this.iTaishoYMTo.UcFormat = App.UcDate.UcDateFormat.YYYYMMDD;
			this.iTaishoYMTo.UcReadOnly = false;
			this.iTaishoYMTo.UcSideButton = true;
			this.iTaishoYMTo.UcValue = new System.DateTime(2023, 3, 23, 15, 30, 51, 214);
			// 
			// FormOutHikiotoshiKaiinMeisai
			// 
			this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 20F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.ClientSize = new System.Drawing.Size(491, 214);
			this.Controls.Add(this.iTaishoYMTo);
			this.Controls.Add(this.iCostTo);
			this.Controls.Add(this.iCostFrom);
			this.Controls.Add(this.iTaishoYMFrom);
			this.Controls.Add(this.ycLabelEx33);
			this.Controls.Add(this.ycLabelEx14);
			this.Controls.Add(this.iKaiinTo);
			this.Controls.Add(this.iKaiinFrom);
			this.Controls.Add(this.ycLabelEx6);
			this.Controls.Add(this.funckey);
			this.Controls.Add(this.lblTitle);
			this.Controls.Add(this.ycLabelEx3);
			this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
			this.KeyPreview = true;
			this.Name = "FormOutHikiotoshiKaiinMeisai";
			this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
			this.Text = "会員別引落明細表";
			this.Controls.SetChildIndex(this.ycLabelEx3, 0);
			this.Controls.SetChildIndex(this.lblTitle, 0);
			this.Controls.SetChildIndex(this.funckey, 0);
			this.Controls.SetChildIndex(this.ycLabelEx6, 0);
			this.Controls.SetChildIndex(this.iKaiinFrom, 0);
			this.Controls.SetChildIndex(this.iKaiinTo, 0);
			this.Controls.SetChildIndex(this.ycLabelEx14, 0);
			this.Controls.SetChildIndex(this.ycLabelEx33, 0);
			this.Controls.SetChildIndex(this.iTaishoYMFrom, 0);
			this.Controls.SetChildIndex(this.iCostFrom, 0);
			this.Controls.SetChildIndex(this.iCostTo, 0);
			this.Controls.SetChildIndex(this.iTaishoYMTo, 0);
			((System.ComponentModel.ISupportInitialize)(this.iCostTo)).EndInit();
			((System.ComponentModel.ISupportInitialize)(this.iCostFrom)).EndInit();
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion

		private GControlGcTextBoxEx.GcTextBoxEx iCostTo;
		private GControlGcTextBoxEx.GcTextBoxEx iCostFrom;
		private UcDate iTaishoYMFrom;
		private YControlLabelEx.YcLabelEx ycLabelEx33;
		private YControlLabelEx.YcLabelEx ycLabelEx14;
		private UcTableComboBox iKaiinTo;
		private UcTableComboBox iKaiinFrom;
		private YControlLabelEx.YcLabelEx ycLabelEx6;
		private GrapeCity.Win.Bars.GcFunctionKey funckey;
		private YControlLabelEx.YcLabelEx lblTitle;
		private YControlLabelEx.YcLabelEx ycLabelEx3;
		private UcDate iTaishoYMTo;
	}
}