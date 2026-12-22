using System;
using System.Collections.Generic;
using System.Data;
using ComponentSUI;
using ComponentDB;
using ComponentIO;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// 会員一覧表の印刷条件の画面。会員一覧表（銀行名）と、会員一覧表（参加医会）のどちらを出すかを選ぶ。
    /// </summary>
    /// <remarks>
    /// 会員一覧表（銀行名）は、以前は、会員データの一覧の画面から、絞り込んだ結果を出していた。
    /// メニューから開くようにしたので、出す範囲を、この画面で指定する。
    /// 帳票は <see cref="ReportFlexKaiinList"/>（銀行名）と <see cref="ReportFlexKaiinListIkai"/>（参加医会）。
    /// Gc 系・Yc 系のコントロール・コードは使っていない。
    /// </remarks>
    public partial class FormOutKaiinList2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        //¶ 2026/12/22 CC 「サイン」の行（なし／OP前／OP後）。帳票の右上に出す OP前・OP後サインを選ぶ
        OpSignSelector opSign;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormOutKaiinList2()
        {
            InitializeComponent();

            //¶ 2026/12/22 CC 条件の枠のいちばん下に、「サイン」の行を足す
            opSign = new OpSignSelector(this, secBody, funckey);
            //¶ 2026/12/22 CC サインの対象は、会員一覧表（銀行名）だけ。参加医会を選んでいるときは行を隠す
            opSign.Visible = rdoBank.Checked;
            rdoBank.CheckedChanged += (s, e) => { opSign.Visible = rdoBank.Checked; };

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

            //¶ 2026/12/03 CC 初期値: 銀行名の一覧表。在籍区分は、退会を除く（会員データの一覧の、「退会者を含める」にチェックが無い状態と同じ）
            rdoBank.Checked = true;
            chkZaiseki.Checked = true;
            chkIdo.Checked = true;

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutKaiinList.Functions);

            funcKeys.On(FuncOutKaiinList.Preview, preview);
            funcKeys.On(FuncOutKaiinList.Close, formClose);
        }

        /// <summary>
        /// 一覧で選んだ会員のコードを取得する。選んでいなければ null
        /// </summary>
        internal static int? GetKaiinCode(STableComboBox cmb)
        {
            DataRow row = cmb.SelectedRow;
            if (row == null || row[t_kaiin.FCD_Kaiin] == DBNull.Value)
            {
                return null;
            }

            int val;
            if (int.TryParse(Cast.String(row[t_kaiin.FCD_Kaiin]).Trim(), out val) == false)
            {
                return null;
            }
            return val;
        }

        /// <summary>
        /// 条件に合う会員（t_kaiin の行）を、会員コードの順に取得する。
        /// 会員情報の条件の画面（<see cref="FormOutKaiinJoho2"/>）も、これを使う。
        /// </summary>
        /// <param name="cdFrom">会員コードの範囲（から）。null なら絞り込まない</param>
        /// <param name="cdTo">会員コードの範囲（まで）。null なら絞り込まない</param>
        /// <param name="zaisekis">出力する在籍区分</param>
        /// <returns>条件に合う行だけを写したテーブル</returns>
        internal static DataTable SelectKaiin(int? cdFrom, int? cdTo, List<int> zaisekis)
        {
            //¶ 2026/12/03 CC 逆順に指定されたら入れ替える
            if (cdFrom != null && cdTo != null && cdFrom.Value > cdTo.Value)
            {
                int? tmp = cdFrom;
                cdFrom = cdTo;
                cdTo = tmp;
            }

            //¶ 2026/12/03 CC 在籍区分が 1 つも選ばれていなければ、該当なしにする
            string filter = (zaisekis.Count == 0) ? "1 = 0" : $"{t_kaiin.FKaiin_TypeZaiseki} IN ({string.Join(", ", zaisekis)})";
            if (cdFrom != null)
            {
                filter += $" AND {t_kaiin.FCD_Kaiin} >= {cdFrom.Value}";
            }
            if (cdTo != null)
            {
                filter += $" AND {t_kaiin.FCD_Kaiin} <= {cdTo.Value}";
            }

            //¶ 2026/12/03 CC 一覧の画面と同じく、読み込み直した会員の表から取る（ほかの画面での変更を反映するため）
            DataTable src = AppGlobal.DB.GetReFillTable(TableProp.t_kaiin, $"ORDER BY {t_kaiin.FCD_Kaiin}");
            DataTable dst = src.Clone();
            foreach (DataRow row in src.Select(filter, t_kaiin.FCD_Kaiin))
            {
                dst.ImportRow(row);
            }

            return dst;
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

            DataTable kaiins = SelectKaiin(GetKaiinCode(iKaiinFrom), GetKaiinCode(iKaiinTo), zaisekis);
            if (kaiins.Rows.Count == 0)
            {
                AppMsgBox.Show(this, AppMsgBoxIndex.AnythingMessage, "条件に合う会員がいません。");
                return;
            }

            if (rdoBank.Checked == true)
            {
                //¶ 2026/12/03 CC 会員一覧表（銀行名）
                ReportFlexKaiinList rep = new ReportFlexKaiinList(new DBView(kaiins));
                rep.OpSign = opSign.Kind; //¶ 2026/12/22 CC OP前・OP後サイン
                rep.ReportExec();
                rep = null;
            }
            else
            {
                //¶ 2026/12/03 CC 会員一覧表（参加医会）
                List<DataRow> rows = new List<DataRow>();
                foreach (DataRow row in kaiins.Rows)
                {
                    rows.Add(row);
                }

                ReportFlexKaiinListIkai rep = new ReportFlexKaiinListIkai(rows);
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
