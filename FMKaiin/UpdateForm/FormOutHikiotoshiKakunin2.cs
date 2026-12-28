using System;
using ComponentSUI;
using ComponentDB;

namespace App
{
    /// <summary>
    /// 引落金額確認表の印刷条件の画面。<see cref="FormOutHikiotoshiKakunin"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。対象年月は <see cref="SDateBox"/>、会員は <see cref="STableComboBox"/>、支払方法は <see cref="SComboBox"/> を使う。
    /// 帳票は、新しい帳票エンジンの版（<see cref="ReportHikiotoshiKakunin"/>。元の画面が使う C1 の版は <see cref="ReportFlexHikiotoshiKakunin"/>）を使う。
    /// </remarks>
    public partial class FormOutHikiotoshiKakunin2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormOutHikiotoshiKakunin2()
        {
            InitializeComponent();

            // 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            // 対象年月の初期値: 今月（引落データは○月1日登録のため、月の 1 日にする）
            iTaishoYM.Value = AppSDate.ParseDateFirstDay(DateTime.Now);

            //¶ 2026/12/23 CC 期間指定の初期値は「単月」（開いてすぐ印刷プレビューすると、今月の単月の帳票になる）
            rdoTangetsu.Checked = true;
            changeKikan();
            //¶ 2026/12/23 CC ラジオボタンは、外れた側と選ばれた側の両方で変更の通知が来るので、選ばれた側だけで処理する
            foreach (SRadioButton rdo in new SRadioButton[] { rdoTangetsu, rdoFukusu })
            {
                rdo.CheckedChanged += (s, ev) => { if (((SRadioButton)s).Checked == true) { changeKikan(); } };
            }

            // コンボの作成
            // 会員コード
            DBView dv = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
            AppSTableCombo.SetComboBox_Kaiin(iKaiinFrom, dv);
            AppSTableCombo.SetComboBox_Kaiin(iKaiinTo, dv);

            // 支払区分。値の範囲で指定するので、値の並びが分かるように「値：名称」の形で表示する
            AppSCombo.SetComboBoxWithCode(iShiharaiFrom, enumKbn.DShiharai);
            AppSCombo.SetComboBoxWithCode(iShiharaiTo, enumKbn.DShiharai);

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutHikiotoshiKakunin.Functions);

            funcKeys.On(FuncOutHikiotoshiKakunin.Preview, preview);
            funcKeys.On(FuncOutHikiotoshiKakunin.Close, formClose);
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
            // 空白チェック（入力必須は、対象年月だけ。ほかの欄は、空欄なら絞り込まない）
            if (iTaishoYM.Value == null)
            {
                iTaishoYM.Select();
                appToolTip.Show(iTaishoYM, AppToolTipIndex.CannotUseBlank);
                return false;
            }

            //¶ 2026/12/23 CC 複数月のときは、終了も入力必須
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
                ReportHikiotoshiKakunin rep = new ReportHikiotoshiKakunin();
                rep.SelectedDateYM = iTaishoYM.Value.Value;
                //¶ 2026/12/23 CC 複数月のときだけ、終了の月を渡す（単月のときは、終了の欄に値が残っていても渡さない）
                if (rdoFukusu.Checked == true)
                {
                    rep.SelectedDateYMTo = iTaishoYMTo.Value;
                }
                rep.CreateView(
                    iKaiinFrom.SelectedValue, iKaiinTo.SelectedValue,
                    iShiharaiFrom.GetValue(iShiharaiFrom.SelectedIndex), iShiharaiTo.GetValue(iShiharaiTo.SelectedIndex));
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
