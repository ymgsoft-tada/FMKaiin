using System;
using System.Data;
using ComponentSUI;
using ComponentDB;
using ComponentIO;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// 医療機関一覧表・医療機関情報の印刷条件の画面。メニューのボタンから、出す帳票を指定して開く。
    /// </summary>
    /// <remarks>
    /// 以前は、医療機関マスタの一覧の画面から、絞り込んだ結果（医療機関一覧表）と、選んでいる 1 件（医療機関情報）を出していた。
    /// メニューから開くようにしたので、出す範囲を、この画面で指定する。
    /// 帳票は、新しい帳票エンジンの版（<see cref="ReportIryoKikan"/>・<see cref="ReportIryoKikanJoho"/>）を使う。元の画面は、C1 の版（<see cref="ReportFlexIryoKikan"/>・<see cref="ReportFlexIryoKikanJoho"/>）を使う。
    /// Gc 系・Yc 系のコントロール・コードは使っていない。
    /// </remarks>
    public partial class FormOutIryoKikan2 : FormFrame2
    {
        /// <summary>
        /// 出す帳票
        /// </summary>
        public enum eReport
        {
            /// <summary>医療機関一覧表</summary>
            List,
            /// <summary>医療機関情報</summary>
            Joho,
        }

        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        //¶ 2026/12/03 CC 出す帳票（開くときに決まる。画面の中では変えられない）
        eReport report;

        //¶ 2026/12/22 CC 「サイン」の行（なし／OP前／OP後）。帳票の右上に出す OP前・OP後サインを選ぶ。医療機関情報のときだけ作る
        OpSignSelector opSign;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="_report">出す帳票</param>
        public FormOutIryoKikan2(eReport _report)
        {
            report = _report;
            InitializeComponent();

            //¶ 2026/12/03 CC 帳票に合わせて、条件の欄とタイトルを切り替える
            pnlList.Visible = (report == eReport.List);
            pnlJoho.Visible = (report == eReport.Joho);
            if (report == eReport.List)
            {
                this.Text = "医療機関一覧表";
            }
            else
            {
                this.Text = "医療機関情報";

                //¶ 2026/12/03 CC 医療機関情報の条件は 1 行だけなので、その分、画面を低くする
                int diff = pnlList.Height - pnlJoho.Height;
                secBody.Height -= diff;
                funckey.Top -= diff;
                this.ClientSize = new System.Drawing.Size(this.ClientSize.Width, this.ClientSize.Height - diff);
            }
            //¶ 2026/12/22 CC 医療機関情報のときは、条件の枠のいちばん下に「サイン」の行を足す（医療機関一覧表は対象外）
            if (report == eReport.Joho)
            {
                opSign = new OpSignSelector(this, secBody, funckey);
            }

            //¶ 2026/12/04 CC 見出しのラベルは、フォームのタイトルと同じにする
            lblHeading.Text = this.Text;

            //¶ 2026/12/03 CC 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            //¶ 2026/12/03 CC コンボの作成
            //¶ 2026/12/03 CC 医療機関コード（選択後は、医療機関コードを表示する）
            DBView dv_iryo = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_iryokikan));
            AppSTableCombo.SetComboBox_IryoKikan(iIryoFrom, dv_iryo);
            AppSTableCombo.SetComboBox_IryoKikan(iIryoTo, dv_iryo);
            AppSTableCombo.SetComboBox_IryoKikan(iIryo, dv_iryo);

            //¶ 2026/12/03 CC 組コード
            DBView dv_kumi = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kumicd));
            AppSTableCombo.SetComboBox_KumiCode(iKumiCode, dv_kumi);

            //¶ 2026/12/03 CC 初期値
            chkTaikaiNozoku.Checked = true;

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutIryoKikan.Functions);

            funcKeys.On(FuncOutIryoKikan.Preview, preview);
            funcKeys.On(FuncOutIryoKikan.Close, formClose);
        }

        /// <summary>
        /// 一覧で選んだ医療機関のコードを取得する。選んでいなければ null
        /// </summary>
        int? getCode(STableComboBox cmb)
        {
            DataRow row = cmb.SelectedRow;
            if (row == null || row[t_iryokikan.FIRK_Code] == DBNull.Value)
            {
                return null;
            }

            int val;
            if (int.TryParse(Cast.String(row[t_iryokikan.FIRK_Code]).Trim(), out val) == false)
            {
                return null;
            }
            return val;
        }

        /// <summary>
        /// 印刷プレビュー
        /// </summary>
        void preview()
        {
            if (report == eReport.List)
            {
                previewList();
            }
            else
            {
                previewJoho();
            }
        }

        /// <summary>
        /// 医療機関一覧表（条件に合う医療機関を、コードの順に出す）
        /// </summary>
        void previewList()
        {
            //¶ 2026/12/03 CC 抽出条件
            string filter = "";

            //¶ 2026/12/03 CC 医療機関コードの範囲（空欄の側は絞り込まない。逆順に指定されたら入れ替える）
            int? cdFrom = getCode(iIryoFrom);
            int? cdTo = getCode(iIryoTo);
            if (cdFrom != null && cdTo != null && cdFrom.Value > cdTo.Value)
            {
                int? tmp = cdFrom;
                cdFrom = cdTo;
                cdTo = tmp;
            }
            if (cdFrom != null)
            {
                filter += $"{t_iryokikan.FIRK_Code} >= {cdFrom.Value}";
            }
            if (cdTo != null)
            {
                if (filter != "") filter += " AND ";
                filter += $"{t_iryokikan.FIRK_Code} <= {cdTo.Value}";
            }

            //¶ 2026/12/03 CC 組コード
            if (iKumiCode.SelectedValue != null)
            {
                if (filter != "") filter += " AND ";
                filter += $"{t_iryokikan.FIRK_KumiCode} = {Cast.Int(iKumiCode.SelectedValue)}";
            }

            //¶ 2026/12/03 CC 退会区分
            if (chkTaikaiNozoku.Checked == true)
            {
                if (filter != "") filter += " AND ";
                //¶ 2026/12/07 CC 退会区分は True が会員、False が退会。退会を除くので、True（会員）だけにする
                filter += $"{t_iryokikan.FIRK_TaikaiKbn} = True";
            }

            //¶ 2026/12/03 CC 帳票は、渡したビューに空の行を足す（1 ページの行数にそろえるため）ので、
            //¶ 2026/12/03 CC 読み込み済みのテーブルをそのまま渡さず、条件に合う行だけを写したテーブルを渡す
            DataTable src = AppGlobal.DB.GetFillTable(TableProp.t_iryokikan);
            DataTable dst = src.Clone();
            foreach (DataRow row in src.Select(filter, t_iryokikan.FIRK_Code))
            {
                dst.ImportRow(row);
            }

            if (dst.Rows.Count == 0)
            {
                AppMsgBox.Show(this, AppMsgBoxIndex.AnythingMessage, "条件に合う医療機関がありません。");
                return;
            }

            ReportIryoKikan rep = new ReportIryoKikan(new DBView(dst));
            rep.ReportExec();
            rep = null;
        }

        /// <summary>
        /// 医療機関情報（選んだ 1 件を出す）
        /// </summary>
        void previewJoho()
        {
            DataRow row = iIryo.SelectedRow;
            if (row == null)
            {
                iIryo.Select();
                appToolTip.Show(iIryo, AppToolTipIndex.CannotUseBlank);
                return;
            }

            DBView view = new DBView(row.Table.Clone());
            view.DataTable.ImportRow(row);

            ReportIryoKikanJoho rep = new ReportIryoKikanJoho(view);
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
