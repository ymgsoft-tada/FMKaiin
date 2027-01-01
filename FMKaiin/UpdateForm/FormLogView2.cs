using System;
using System.Data;
using System.Drawing;
using System.Windows.Forms;
using ComponentSUI;
using ComponentDB;
using ComponentDebug;
using ComponentIO;

namespace App
{
    /// <summary>
    /// ログ表示画面（処理の結果を一覧で見せる）。<see cref="FormLogView"/> と同じ内容を、S 系の部品（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。一覧は <see cref="SGridDB"/>、ボタンは <see cref="SButton"/> を使う。
    /// 元の画面と同じく、ファンクション キーのバーは無く、下のボタンで操作する。
    /// </remarks>
    public partial class FormLogView2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        SGridDB sgrid;

        /// <summary>ログの種類。</summary>
        public enum eLogType
        {
            /// <summary>実行結果</summary>
            Result,
            /// <summary>検証結果</summary>
            TestResult,
        }

        /// <summary>
        /// ログの種類
        /// </summary>
        public eLogType LogType { get; set; }

        /// <summary>
        /// ログ用のテーブル
        /// </summary>
        public DataTable Table { get; set; }

        /// <summary>
        /// タイトルラベル
        /// </summary>
        public string TitleText
        {
            get { return lblHeading.Text; }
            set { lblHeading.Text = value; }
        }

        /// <summary>
        /// 処理月度
        /// </summary>
        public DateTime SelectedYM { get; set; }

        //¶ 2026/12/19 CC どの処理の結果でも「FBログ_{年月}分」になっていたので、呼び出し側で指定できるようにした
        /// <summary>
        /// ログ出力で、はじめに入れておくファイル名（拡張子なし）。指定が無ければ、タイトルラベルの文字を使う
        /// </summary>
        public string LogFileName { get; set; }

        DBView dv;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormLogView2()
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
            dv = new DBView(Table);

            sgrid = new SGridDB(grid, this);
            // 見るだけの一覧なので、指している行を選択の色で塗らない（元の画面と同じ）。状況ごとの文字の色を、すべての行に付ける
            grid.MarqueeStyle = SDataGridMarquee.None;

            sgrid.Add(new SGridDBNumber(LogTable.F_No, "No", 50));
            sgrid.Add(new SGridDBText(LogTable.F_Type, "状況", 50, SGridDBCellDisp.Center) { UnboundFetch = ubType });
            // 内容は、残りの幅をすべて使う（元の画面は幅 500 で、横スクロール バーを出していた）
            sgrid.Add(new SGridDBText(LogTable.F_Message, "内容", 0.0f));
            sgrid.RowStyle = rowStyle;
            sgrid.EndAdd(dv);

            btnClose.Click += btnOK_Click;
            btnExec.Click += btnExec_Click;
            btnCancel.Click += btnOK_Click;
            btnLog.Click += btnLog_Click;

            if (LogType == eLogType.Result)
            {
                btnExec.Visible = false;
                btnCancel.Visible = false;
                btnClose.Select();
            }
            else
            if (LogType == eLogType.TestResult)
            {
                btnClose.Visible = false;
                btnExec.Select();
            }

            base.FormFrame_Shown(sender, e);
        }

        private void btnExec_Click(object sender, EventArgs e)
        {
            if (AppMsgBox.Show(this, AppMsgBoxIndex.ExecImportCSV) == DialogResult.Yes)
            {
                formCloseReason = FormCloseReason.Exec;
                this.Close();
            }
        }

        /// <summary>
        /// ログ出力で、はじめに入れておくファイル名（拡張子なし。LogFileName が無ければタイトルラベル）
        /// </summary>
        string InitialLogFileName
        {
            get
            {
                //¶ 2026/12/19 CC 指定が無ければ、画面の見出し（「CSV出力結果」など）をファイル名にする
                string name = LogFileName;
                if (string.IsNullOrEmpty(name) == true)
                {
                    name = TitleText;
                }

                // ファイル名に使えない文字は、置き換える
                foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                {
                    name = name.Replace(c, '_');
                }

                return name;
            }
        }

        private void btnLog_Click(object sender, EventArgs e)
        {
            SaveFileDialog fd = new SaveFileDialog();

            // はじめに表示されるフォルダ
            string inipath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            fd.InitialDirectory = inipath;
            fd.FileName = InitialLogFileName;

            // [ファイルの種類]に表示される選択肢を指定する
            fd.Filter = string.Format("csvファイル|*.csv");
            fd.FilterIndex = 0;
            fd.Title = "ログファイルの保存先を指定してください。";
            fd.RestoreDirectory = true;

            // ダイアログを表示
            if (fd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    //¶ 2026/12/31 CC 書き出す間だけ、値を CSV の形に直す（部品は、値をそのまま書き出す）。金額のカンマなどで、列が分かれていた（QA-161）
                    grid.FetchCellText += csvCellText;
                    try
                    {
                        //¶ 2027/01/01 CC Shift_JIS に無い字（「𠮷」など）が「?」に変わっていたので、ほかの CSV と同じ UTF-8（BOM 付き）で書く（QA-162）。BOM は部品が付ける
                        grid.ExportToDelimitedFile(fd.FileName, ",", "", "", true, "utf-8");
                    }
                    finally
                    {
                        grid.FetchCellText -= csvCellText;
                    }
                    AppMsgBox.Show(this, AppMsgBoxIndex.SuccessExportLog);
                }
                catch (Exception ex)
                {
                    ErrLog.WriteException(ex);
                    AppMsgBox.Show(this, AppMsgBoxIndex.FailedExportLogReasonSave);
                }
            }
        }

        //¶ 2026/12/31 CC 追加（QA-161）
        /// <summary>
        /// セルの文字列を、CSV の 1 項目として書き出せる形にする（ログ出力の間だけ使う）。
        /// カンマ・ダブルクォート・改行を含む場合は、ダブルクォートで囲む
        /// </summary>
        void csvCellText(object sender, SDataGridCellTextEventArgs e)
        {
            string text = e.Text ?? "";

            if (text.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0)
            {
                e.Text = "\"" + text.Replace("\"", "\"\"") + "\"";
            }
        }

        /// <summary>
        /// 閉じる時の処理
        /// </summary>
        protected override void FormFrame_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (LogType == eLogType.TestResult && formCloseReason != FormCloseReason.Exec)
            {
                if (AppMsgBox.Show(this, AppMsgBoxIndex.CancelImportCSV) == DialogResult.No)
                {
                    e.Cancel = true;
                }
            }

            base.FormFrame_FormClosing(sender, e);
        }

        /// <summary>
        /// 状況の列に表示する記号（〇・△・×）
        /// </summary>
        string ubType(SGridDBColumn col, int row)
        {
            LogTable.eStatus sts = Cast.Enumelate<LogTable.eStatus>(dv[row][LogTable.F_Type], LogTable.eStatus.None);
            string ret = "";

            switch (sts)
            {
                case LogTable.eStatus.Success: ret = "〇"; break;
                case LogTable.eStatus.Warning: ret = "△"; break;
                case LogTable.eStatus.Error: ret = "×"; break;
            }

            return ret;
        }

        /// <summary>
        /// 行の文字の色（成功は青、エラーは赤。ほかは、グリッドの文字の色のまま）
        /// </summary>
        void rowStyle(int row, SDataGridStyle style)
        {
            LogTable.eStatus sts = Cast.Enumelate<LogTable.eStatus>(dv[row][LogTable.F_Type], LogTable.eStatus.None);

            switch (sts)
            {
                //¶ 2026/12/28 CC 成功は青に戻した（1.0.1 と同じ。2026/12/15 に緑へ変えていた）。行の文字の色は、画面の配色の色相の設定（ComponentSUI.SColor）では変わらない
                case LogTable.eStatus.Success: style.ForeColor = Color.Blue; break;
                case LogTable.eStatus.Error: style.ForeColor = Color.Red; break;
            }
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            formCloseReason = FormCloseReason.Save;
            this.Close();
        }
    }
}
