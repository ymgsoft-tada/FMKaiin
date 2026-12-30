using System;
using ComponentSUI;
using ComponentDB;

namespace App
{
    /// <summary>
    /// 年会費内訳書の印刷条件の画面。<see cref="FormOutKaihiUchiwakeYear"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。対象年は <see cref="SDateBox"/>、会員は <see cref="STableComboBox"/>、在籍区分と月別会費内訳は <see cref="SComboBox"/> を使う。
    /// 帳票は、新しい帳票エンジンの版（<see cref="ReportKaihiUchiwakeYear"/>。元の画面が使う C1 の版は <see cref="ReportFlexKaihiUchiwakeYear"/>）を使う。
    /// 対象年は、帳票のタイトル（「令和08年分　会費内訳」）と、その年の会費調整を足すのに使う（2026/12/07 に実装。それまでは「※未実装」と表示していた）。
    /// </remarks>
    public partial class FormOutKaihiUchiwakeYear2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        //¶ 2026/12/22 CC 「サイン」の行（なし／OP前／OP後）。帳票の右上に出す OP前・OP後サインを選ぶ
        OpSignSelector opSign;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormOutKaihiUchiwakeYear2()
        {
            InitializeComponent();

            //¶ 2026/12/22 CC 条件の枠のいちばん下に、「サイン」の行を足す
            opSign = new OpSignSelector(this, secBody, funckey);

            // 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            // 対象年の初期値: 今年
            //¶ 2026/12/29 CC 値は今年の 12 月 31 日にする（年を入力したときの値と同じ。iTaishoYear の PeriodEdge）。帳票の題は値の月日から元号を決めるので、今日の日付のままだと、改元のある年に、欄の表示と違う元号になる（QA-134）
            iTaishoYear.Value = new DateTime(DateTime.Now.Year, 12, 31);

            // コンボの作成
            // 会員コード
            DBView dv = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
            AppSTableCombo.SetComboBox_KaiinCode(iKaiinFrom, dv);
            AppSTableCombo.SetComboBox_KaiinCode(iKaiinTo, dv);

            // 在籍区分。値の範囲で指定するので、値の並びが分かるように「値：名称」の形で表示する
            AppSCombo.SetComboBoxWithCode(iZaisekiFrom, enumKbn.DTypeZaiseki);
            AppSCombo.SetComboBoxWithCode(iZaisekiTo, enumKbn.DTypeZaiseki);

			iZaisekiFrom.SelectedIndex = 1; // #6303 初期値セット
			iZaisekiTo.SelectedIndex = 2;

			// 月別会費内訳
			iUchiwakeFrom.BeginUpdate();
            iUchiwakeFrom.AddItem("", null);
            iUchiwakeFrom.AddItem("不要", true);
            iUchiwakeFrom.AddItem("必要", false);
            iUchiwakeFrom.EndUpdate();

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
            // 空白チェック（入力必須は、対象年だけ。ほかの欄は、空欄なら絞り込まない）
            if (iTaishoYear.Value == null)
            {
                iTaishoYear.Select();
                appToolTip.Show(iTaishoYear, AppToolTipIndex.CannotUseBlank);
                return false;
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
                ReportKaihiUchiwakeYear rep = new ReportKaihiUchiwakeYear();
                //¶ 2026/12/07 CC 対象年は表の作成（CreateView）で会費調整を読むのに使うので、先に渡す
                rep.SelectedDateYear = iTaishoYear.Value.Value;
                rep.OpSign = opSign.Kind; //¶ 2026/12/22 CC OP前・OP後サイン
                rep.CreateView(
                    iKaiinFrom.SelectedValue, iKaiinTo.SelectedValue,
                    iZaisekiFrom.GetValue(iZaisekiFrom.SelectedIndex), iZaisekiTo.GetValue(iZaisekiTo.SelectedIndex),
                    iUchiwakeFrom.GetValue(iUchiwakeFrom.SelectedIndex));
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
