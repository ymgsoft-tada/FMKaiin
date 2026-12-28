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
    /// 帳票は、新しい帳票エンジンの版（<see cref="ReportHikiotoshiKaiinMeisai"/>。元の画面が使う C1 の版は <see cref="ReportFlexHikiotoshiKaiinMeisai"/>）を使い、帳票へは元の画面と同じ値を渡す。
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
            iTaishoYM.Value = AppSDate.ParseDateFirstDay(DateTime.Now);

            //¶ 2026/12/23 CC 期間指定の初期値は「単月」（開いてすぐ印刷プレビューすると、今月の単月の帳票になる。ほかの引落の帳票の画面と同じ）
            rdoTangetsu.Checked = true;
            changeKikan();
            //¶ 2026/12/23 CC ラジオボタンは、外れた側と選ばれた側の両方で変更の通知が来るので、選ばれた側だけで処理する
            foreach (SRadioButton rdo in new SRadioButton[] { rdoTangetsu, rdoFukusu })
            {
                rdo.CheckedChanged += (s, ev) => { if (((SRadioButton)s).Checked == true) { changeKikan(); } };
            }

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
        /// 期間指定（単月・複数月）に合わせて、対象年月の終了の欄を切り替える
        /// </summary>
        void changeKikan()
        {
            bool fukusu = rdoFukusu.Checked;

            //¶ 2026/12/23 CC 単月のときは、終了の欄と「～」を使えなくする（欄の場所は残す。入れてあった値も消さない）
            iTaishoYMTo.Enabled = fukusu;
            lblTaishoYMRange.Enabled = fukusu;

            //¶ 2026/12/23 CC 複数月に切り替えたとき、終了が空欄なら、開始と同じ月を入れる
            if (fukusu == true && iTaishoYMTo.Value == null)
            {
                iTaishoYMTo.Value = iTaishoYM.Value;
            }
        }

        /// <summary>
        /// 検証処理
        /// </summary>
        /// <returns></returns>
        bool validateRow()
        {
            //¶ 2026/12/04 CC 空白チェック（入力必須は、対象年月だけ。ほかの欄は、空欄なら絞り込まない）
            if (iTaishoYM.Value == null)
            {
                iTaishoYM.Select();
                appToolTip.Show(iTaishoYM, AppToolTipIndex.CannotUseBlank);
                return false;
            }

            //¶ 2026/12/23 CC 複数月のときは、終了も入力必須（以前は、空欄のまま F9 を押すと例外になっていた）
            if (rdoFukusu.Checked == true && iTaishoYMTo.Value == null)
            {
                iTaishoYMTo.Select();
                appToolTip.Show(iTaishoYMTo, AppToolTipIndex.CannotUseBlank);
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
                ReportHikiotoshiKaiinMeisai rep = new ReportHikiotoshiKaiinMeisai();
                rep.SelectedDateYMFrom = iTaishoYM.Value.Value;
                //¶ 2026/12/23 CC 単月のときは、終了に開始と同じ月を渡す（終了の欄に値が残っていても使わない）
                rep.SelectedDateYMTo = iTaishoYM.Value.Value;
                if (rdoFukusu.Checked == true)
                {
                    rep.SelectedDateYMTo = iTaishoYMTo.Value.Value;
                }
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
