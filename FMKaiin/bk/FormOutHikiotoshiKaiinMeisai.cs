using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ComponentDB;
using ComponentIO;

namespace App
{
	/// <summary>
	/// 会員別引落明細表 tachi
	/// </summary>
	public partial class FormOutHikiotoshiKaiinMeisai:FormFrame
	{
		public FormOutHikiotoshiKaiinMeisai()
		{
			InitializeComponent();
		}
		/// <summary>
		/// 初回描画処理
		/// </summary>
		protected override void FormFrame_Shown(object sender, EventArgs e)
		{
			// 年月初期値:当日
			iTaishoYMFrom.UcFormat = UcDate.UcDateFormat.YYYYMM;
			iTaishoYMFrom.UcDateCtl.DropDownCalendar.CalendarType = GrapeCity.Win.Editors.CalendarType.YearMonth;
			iTaishoYMFrom.UcValue = AppDate.ParseDateFirstDay(DateTime.Now); // 引落データは○月1日登録のため加工する

			// コンボの作成
			// 医会コード
			DBView dv = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
			AppTableCombo.SetComboBox_KaiinKbn(iKaiinFrom, dv);
			AppTableCombo.SetComboBox_KaiinKbn(iKaiinTo, dv);

			// 金額欄の入力ルール
			AppDbRule.SetControlByRule(iCostFrom, t_hikiotoshi.FHiki_Cost);
			AppDbRule.SetControlByRule(iCostTo, t_hikiotoshi.FHiki_Cost);

			//■ イベントの登録

			base.FormFrame_Shown(sender, e);
		}

		/// <summary>
		/// ファンクションの設定
		/// </summary>
		protected override void SetFunction()
		{
			appFuncKey = new AppFunctionKey(funckey, FuncOutHikiotoshiKaiinMeisai.Functions);

			FuncOutHikiotoshiKaiinMeisai.Preview.Execute = preview;
			FuncOutHikiotoshiKaiinMeisai.Close.Execute = formClose;
		}

		/// <summary>
		/// 検証処理
		/// </summary>
		/// <returns></returns>
		bool validateRow()
		{
			// 空白チェック
			Control[] ctls =
			{
				iTaishoYMFrom,
			};

			foreach (Control ctl in ctls)
			{
				int len = ctl.Text.Length;

				if (ctl is UcDate)
				{
					UcDate tmp = (UcDate)ctl; // プロパティ指定のためいったん変換して格納
					if (tmp.UcValue == null) // 日付変換できない場合UcValueはnull
					{
						ctl.Select();
						appToolTip.Show(ctl, AppToolTipIndex.CannotUseBlank);
						return false;
					}
				}
				else
				{
					if (ctl is UcTableComboBox)
					{
						len = ( (UcTableComboBox)ctl ).Text.Length;
					}

					if (len == 0)
					{
						ctl.Select();
						appToolTip.Show(ctl, AppToolTipIndex.CannotUseBlank);
						return false;
					}
				}
			}

			return true;
		}

		/// <summary>
		/// プレビュー
		/// </summary>
		void preview()
		{
			if (validateRow() == true)
			{
				ReportFlexHikiotoshiKaiinMeisai rep = new ReportFlexHikiotoshiKaiinMeisai();
				rep.SelectedDateYMFrom = Cast.DateTime(iTaishoYMFrom.UcValue);
				rep.SelectedDateYMTo = Cast.DateTime(iTaishoYMTo.UcValue);
				rep.CreateView(iKaiinFrom.Value, iKaiinTo.Value, iCostFrom.Text, iCostTo.Text);
				rep.ReportExec();

				rep = null;
			}
		}

		/// <summary>
		/// 閉じる
		/// </summary>
		void formClose()
		{
			this.Close();
		}
	}
}
