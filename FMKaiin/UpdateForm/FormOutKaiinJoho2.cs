using System;
using System.Collections.Generic;
using System.Data;
using ComponentSUI;
using ComponentDB;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// 会員情報の印刷条件の画面。条件に合う会員を、1 会員 1 ページで出す。
    /// </summary>
    /// <remarks>
    /// 帳票は <see cref="ReportFlexKaiinJoho"/>。1 人だけ出すときは、会員コードの範囲の両方に、同じ会員を選ぶ。
    /// Gc 系・Yc 系のコントロール・コードは使っていない。
    /// </remarks>
    public partial class FormOutKaiinJoho2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        //¶ 2026/12/22 CC 「サイン」の行（なし／OP前／OP後）。帳票の右上に出す OP前・OP後サインを選ぶ
        OpSignSelector opSign;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormOutKaiinJoho2()
        {
            InitializeComponent();

            //¶ 2026/12/22 CC 条件の枠のいちばん下に、「サイン」の行を足す
            opSign = new OpSignSelector(this, secBody, funckey);

            //¶ 2026/12/03 CC 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            //¶ 2026/12/03 CC 会員コード（選択後は、会員コードを表示する）
            DBView dv_kaiin = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
            AppSTableCombo.SetComboBox_KaiinCode(iKaiinFrom, dv_kaiin);
            AppSTableCombo.SetComboBox_KaiinCode(iKaiinTo, dv_kaiin);

            //¶ 2026/12/03 CC 初期値: 在籍区分は、退会を除く
            chkZaiseki.Checked = true;
            chkIdo.Checked = true;

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutKaiinJoho.Functions);

            funcKeys.On(FuncOutKaiinJoho.Preview, preview);
            funcKeys.On(FuncOutKaiinJoho.Close, formClose);
        }

        /// <summary>
        /// 印刷プレビュー
        /// </summary>
        void preview()
        {
            List<int> zaisekis = new List<int>();
            if (chkZaiseki.Checked == true)
            {
                zaisekis.Add((int)eTypeZaiseki.Zaiseki);
            }
            if (chkIdo.Checked == true)
            {
                zaisekis.Add((int)eTypeZaiseki.Ido);
            }
            if (chkTaikai.Checked == true)
            {
                zaisekis.Add((int)eTypeZaiseki.Taikai);
            }

            DataTable kaiins = FormOutKaiinList2.SelectKaiin(
                FormOutKaiinList2.GetKaiinCode(iKaiinFrom), FormOutKaiinList2.GetKaiinCode(iKaiinTo), zaisekis);
            if (kaiins.Rows.Count == 0)
            {
                AppMsgBox.Show(this, AppMsgBoxIndex.AnythingMessage, "条件に合う会員がいません。");
                return;
            }

            ReportFlexKaiinJoho rep = new ReportFlexKaiinJoho(new DBView(kaiins));
            rep.OpSign = opSign.Kind; //¶ 2026/12/22 CC OP前・OP後サイン
            rep.ReportExec();
            rep = null;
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
