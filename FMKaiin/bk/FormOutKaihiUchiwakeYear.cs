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
using ComponentGControlDB;
using ComponentIO;
using GControlGcTextBoxEx;
using ComponentSUI;

namespace App
{
	/// <summary>
	/// 年会費内訳書 印刷条件画面
	/// </summary>
	public partial class FormOutKaihiUchiwakeYear:FormFrame
	{
		/// <summary>
		/// コンストラクタ
		/// </summary>
		public FormOutKaihiUchiwakeYear()
		{
			InitializeComponent();
		}

		/// <summary>
		/// 初回描画処理
		/// </summary>
		protected override void FormFrame_Shown(object sender, EventArgs e)
		{
			// 年初期値:当日
			iTaishoYear.UcFormat = UcDate.UcDateFormat.YYYY;
			iTaishoYear.UcSideButton = false; // 年のみのためカレンダーは出さない
			iTaishoYear.UcValue = DateTime.Now;

			// コンボの作成
			// 会員コード
			DBView dv = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
			AppTableCombo.SetComboBox_KaiinCode(iKaiinFrom, dv);
			AppTableCombo.SetComboBox_KaiinCode(iKaiinTo, dv);

			// 在籍区分
			AppCombo.SetComboBox(iZaisekiFrom, enumKbn.DTypeZaiseki);
			AppCombo.SetComboBox(iZaisekiTo, enumKbn.DTypeZaiseki);

			// 月別会費内訳
			iUchiwakeFrom.ExBeginUpdate();
			iUchiwakeFrom.ExAddItem("", null);
			iUchiwakeFrom.ExAddItem("不要", true);
			iUchiwakeFrom.ExAddItem("必要", false);
			iUchiwakeFrom.ExEndUpdate();
			//iUchiwakeTo.ExBeginUpdate();
			//iUchiwakeTo.ExAddItem("不要", true);
			//iUchiwakeTo.ExAddItem("必要", false);
			//iUchiwakeTo.ExEndUpdate();

			//■ イベントの登録

			base.FormFrame_Shown(sender, e);
		}

		/// <summary>
		/// ファンクションの設定
		/// </summary>
		protected override void SetFunction()
		{
			funcKeys = new FunctionKeyBinder(funckey, FuncOutKaihiUchiwakeYear.Functions);

			funcKeys.On(FuncOutKaihiUchiwakeYear.Preview, preview);
			funcKeys.On(FuncOutKaihiUchiwakeYear.Close, formClose);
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
				iTaishoYear,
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
						len = ((UcTableComboBox)ctl).Text.Length;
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
				ReportFlexKaihiUchiwakeYear rep = new ReportFlexKaihiUchiwakeYear();
				rep.SelectedDateYear = Cast.DateTime(iTaishoYear.UcValue); //¶ 2026/12/07 CC CreateView で会費調整を読むのに使うので、先に渡す
				rep.CreateView(iKaiinFrom.Value, iKaiinTo.Value, iZaisekiFrom.ExGetValue(iZaisekiFrom.SelectedIndex), iZaisekiTo.ExGetValue(iZaisekiTo.SelectedIndex), iUchiwakeFrom.ExGetValue(iUchiwakeFrom.SelectedIndex));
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
