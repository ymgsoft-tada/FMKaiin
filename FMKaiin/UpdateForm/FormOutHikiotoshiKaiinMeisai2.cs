using System;
using ComponentSUI;
using ComponentDB;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// 会員別引落明細表の印刷条件の画面。<see cref="FormOutHikiotoshiKaiinMeisai"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。対象年月は <see cref="SDateBox"/>、会員は <see cref="STableComboBox"/>、金額は <see cref="SNumberBox"/>。
    /// 帳票は、元の画面と同じもの（<see cref="ReportFlexHikiotoshiKaiinMeisai"/>）を使い、帳票へは元の画面と同じ値を渡す。
    /// </remarks>
    public partial class FormOutHikiotoshiKaiinMeisai2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormOutHikiotoshiKaiinMeisai2()
        {
            InitializeComponent();

            //¶ 2026/12/04 CC 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            //¶ 2026/12/04 CC 対象年月の初期値: 今月（引落データは○月1日登録のため、月の 1 日にする）
            iTaishoYMFrom.Value = AppSDate.ParseDateFirstDay(DateTime.Now);
            iTaishoYMTo.Value = AppSDate.ParseDateLastDay(DateTime.Now);

            //¶ 2026/12/04 CC 会員の一覧（会員の全件。元の画面と同じ）。選択後は、新UIのほかの帳票条件と同じく会員コードを表示する。値は会員の ID
            DBView dv = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
            AppSTableCombo.SetComboBox_KaiinCode(iKaiinFrom, dv);
            AppSTableCombo.SetComboBox_KaiinCode(iKaiinTo, dv);

            //¶ 2026/12/04 CC 金額の欄の入力ルール（引落金額と同じ。7 桁まで）
            AppSControlRule.SetControlByRule(iCostFrom, t_hikiotoshi.FHiki_Cost);
            AppSControlRule.SetControlByRule(iCostTo, t_hikiotoshi.FHiki_Cost);

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutHikiotoshiKaiinMeisai.Functions);

            funcKeys.On(FuncOutHikiotoshiKaiinMeisai.Preview, preview);
            funcKeys.On(FuncOutHikiotoshiKaiinMeisai.Close, formClose);
        }

        /// <summary>
        /// 検証処理
        /// </summary>
        /// <returns></returns>
        bool validateRow()
        {
            //¶ 2026/12/04 CC 空白チェック（入力必須は、対象年月だけ。ほかの欄は、空欄なら絞り込まない）
            if (iTaishoYMFrom.Value == null)
            {
                iTaishoYMFrom.Select();
                appToolTip.Show(iTaishoYMFrom, AppToolTipIndex.CannotUseBlank);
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
                ReportFlexHikiotoshiKaiinMeisai rep = new ReportFlexHikiotoshiKaiinMeisai();
                rep.SelectedDateYMFrom = iTaishoYMFrom.Value.Value;
                rep.SelectedDateYMTo = iTaishoYMTo.Value.Value;
                rep.CreateView(iKaiinFrom.SelectedValue, iKaiinTo.SelectedValue, iCostFrom.Value, iCostTo.Value);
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
