using System;
using ComponentSUI;
using ComponentDB;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// 所属医会別引落明細表の印刷条件の画面。<see cref="FormOutHikiotoshiIkaiMeisai"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。対象年月は <see cref="SDateBox"/>、医会は <see cref="STableComboBox"/>、金額は <see cref="SNumberBox"/>。
    /// 帳票は、新しい帳票エンジンの版（<see cref="ReportFlexHikiotoshiIkaiMeisai2"/>。元の画面が使う C1 の版は <see cref="ReportFlexHikiotoshiIkaiMeisai"/>）を使い、帳票へは元の画面と同じ値を渡す。
    /// </remarks>
    public partial class FormOutHikiotoshiIkaiMeisai2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormOutHikiotoshiIkaiMeisai2()
        {
            InitializeComponent();

            //¶ 2026/12/03 CC 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            //¶ 2026/12/03 CC 対象年月の初期値: 今月（引落データは○月1日登録のため、月の 1 日にする）
            iTaishoYM.Value = AppSDate.ParseDateFirstDay(DateTime.Now);

            //¶ 2026/12/03 CC 医会の一覧（会費マスタの全件。元の画面と同じ）
            DBView dv = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaihi));
            AppSTableCombo.SetComboBox_Kaihi(iIkaiFrom, dv);
            AppSTableCombo.SetComboBox_Kaihi(iIkaiTo, dv);

            //¶ 2026/12/03 CC 金額の欄の入力ルール（引落金額と同じ。7 桁まで）
            AppSControlRule.SetControlByRule(iCostFrom, t_hikiotoshi.FHiki_Cost);
            AppSControlRule.SetControlByRule(iCostTo, t_hikiotoshi.FHiki_Cost);

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutHikiotoshiIkaiMeisai.Functions);

            funcKeys.On(FuncOutHikiotoshiIkaiMeisai.Preview, preview);
            funcKeys.On(FuncOutHikiotoshiIkaiMeisai.Close, formClose);
        }

        /// <summary>
        /// 検証処理
        /// </summary>
        /// <returns></returns>
        bool validateRow()
        {
            //¶ 2026/12/03 CC 空白チェック（入力必須は、対象年月だけ。ほかの欄は、空欄なら絞り込まない）
            if (iTaishoYM.Value == null)
            {
                iTaishoYM.Select();
                appToolTip.Show(iTaishoYM, AppToolTipIndex.CannotUseBlank);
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
                ReportFlexHikiotoshiIkaiMeisai2 rep = new ReportFlexHikiotoshiIkaiMeisai2();
                rep.SelectedDateYM = iTaishoYM.Value.Value;
                rep.CreateView(iIkaiFrom.SelectedValue, iIkaiTo.SelectedValue, iCostFrom.Value, iCostTo.Value);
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
