using System;
using System.Windows.Forms;
using ComponentForm;
using ComponentIO;
using ComponentPrint;
using ComponentSUI;

namespace App
{
    /// <summary>
    /// 印刷プレビュー。<see cref="FormReportPreview"/> と同じ内容で、上のツール バーだけを、S 系の画面の見た目に作り替えたもの。
    /// </summary>
    /// <remarks>
    /// 帳票を表示する部分は、自前の帳票エンジンの表示部品（<see cref="RepPreviewControl"/>）で、1 ページずつ表示する。
    /// ツール バーは、標準の ToolStrip をやめて、半透明のパネルの上に、アイコン付きのボタン（<see cref="ToolbarButton"/>）と、
    /// S 系の入力欄・コンボ ボックスを並べた。帳票のクラス（Report○○）が、<see cref="SetReport"/> で帳票を渡してから開く。
    /// 元の画面と違う点:
    /// 倍率の欄は、数字だけを表示する（「%」は、欄の右の文字）。倍率の選択肢は、ボタンから開くメニューではなく、コンボ ボックスにした。
    /// 倍率・ページの欄は、Enter のほか、フォーカスが外れたときにも反映する（倍率は、内容を変えたときだけ）。
    /// 余白設定は、S 系版の <see cref="FormOutBlankSetting2"/> を開く。
    /// </remarks>
    public partial class FormReportPreview2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、ボタンや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        /// <summary>倍率の一覧で、「実際のサイズ」を表す値。</summary>
        private const int ZoomChoiceActualSize = 10000;
        /// <summary>倍率の一覧で、「ページ全体」を表す値。</summary>
        private const int ZoomChoiceWholePage = 10001;
        /// <summary>倍率の一覧に並べる倍率（%）。</summary>
        private static readonly int[] ZoomChoices = { 400, 200, 150, 125, 100, 75, 50 };

        /// <summary>
        /// レポート
        /// </summary>
        RepReportInfo repInfo;
        /// <summary>
        /// カレントページ
        /// </summary>
        int currentPage;
        /// <summary>
        /// 倍率の欄に、最後に表示した文字列。欄の内容がこれと違うときだけ、倍率として反映する
        /// （「ページ全体」で表示している間に、欄を通り過ぎただけで、倍率の指定に変わってしまわないようにするため）。
        /// </summary>
        string shownZoomText = "";

        /// <summary>
        /// .ctor
        /// </summary>
        public FormReportPreview2()
        {
            InitializeComponent();

            //¶ 2026/12/29 CC 最大化して開き、帳票の表示を画面の大きさに合わせる（OnLoad）ので、作業領域に合わせて縮める処理はしない（QA-054）
            fitsToWorkingArea = false;

            // 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);

            currentPage = 1;
            KeyPreview = true;

            //¶ 2026/12/14 CC 画面の大きさに合わせる設定と最大化は、ロードのとき（OnLoad）に移した

            this.SizeChanged += FormReportPreview_SizeChanged;
        }

        //¶ 2026/12/14 CC ここから 高 DPI 対応を宣言したので、DPI に合わせた拡大の後に、画面の大きさに合わせる設定と最大化を行う
        /// <summary>
        /// ロード処理。DPI に合わせた拡大（<see cref="FormFrame2.OnLoad"/>）を済ませてから、
        /// 画面の大きさに合わせる設定と、最大化を行う。
        /// </summary>
        /// <remarks>
        /// この順番を変えないこと。コンストラクターで行うと、表示倍率が 100% より大きい画面で、次の 2 つが起きる。
        /// 最大化した画面に合わせて広げたコントロールが、その後の拡大でさらに大きくなり、画面からはみ出す。
        /// FormLayout は、作ったときの位置と大きさを基準にするので、基準が拡大の前のものになり、
        /// 画面の大きさを変えたときに、ツール バーの高さなどが拡大の前に戻る。
        /// </remarks>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            //¶ 2026/12/15 CC 開く側（帳票クラス）が、開く前に画面の幅を変えている（frm.Width = 1220）。コントロールは元の大きさのままなので、
            // 先に、いまの画面の大きさに合わせておく。合わせないと、FormLayout が、広がった分を「右の空き」として覚えてしまい、
            // 最大化しても、右に同じ幅の空きが残る。右と下の空きは、Designer の配置と同じく、左の空きと同じにする
            int margin = secTool.Left;
            secTool.Width = ClientSize.Width - margin * 2;
            ppc.Size = new System.Drawing.Size(ClientSize.Width - margin * 2, ClientSize.Height - ppc.Top - margin);

            // 画面の大きさを変えたとき: ツール バーは幅だけ、帳票の表示は幅と高さを、画面に合わせる
            layout = new FormLayout(this);
            layout.AddControl(secTool, FormLayoutRule.None, FormLayoutRule.None, FormLayoutRule.LinkBottom, FormLayoutRule.None);
            layout.AddControl(ppc, FormLayoutRule.None, FormLayoutRule.None, FormLayoutRule.LinkBottom, FormLayoutRule.LinkBottom);
            layout.EndAdd();

            // 最大化を標準とする。
            this.WindowState = FormWindowState.Maximized;
        }
        //¶ 2026/12/14 CC ここまで

        /// <summary>
        /// 初回描画
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            //¶ 2026/12/16 CC 保存してある余白設定は、ここでは読まない。下の LoadReport の中で、帳票エンジンが当てる
            //¶ （ComponentPrint.RepReportInfo.MarginProvider に設定した AppReportMargin.Load。Program.Main）

            // 倍率の一覧
            iZoomList.BeginUpdate();
            foreach (int zoom in ZoomChoices)
            {
                iZoomList.AddItem(zoom + "%", zoom);
            }
            iZoomList.AddItem("実際のサイズ", ZoomChoiceActualSize);
            iZoomList.AddItem("ページ全体", ZoomChoiceWholePage);
            iZoomList.EndUpdate();

            // レポート情報の初期化
            repInfo.LoadReport();

            // 最初のページを表示
            refreshPane();
            // 初期はページ全体で描画
            updateZoom(0);

            // event
            btnPageFirst.Click += btnPageFirst_Click;
            btnPagePrev.Click += btnPagePrev_Click;
            btnPageNext.Click += btnPageNext_Click;
            btnPageLast.Click += btnPageLast_Click;
            iPage.KeyDown += iPage_KeyDown;
            iPage.Leave += iPage_Leave;

            btnSetting.Click += btnSetting_Click;
            btnPrint.Click += btnPrint_Click;
            btnSave.Click += btnSave_Click;

            iZoomList.SelectionChangeCommitted += iZoomList_SelectionChangeCommitted;
            iZoom.KeyDown += iZoom_KeyDown;
            iZoom.Leave += iZoom_Leave;
            btnZoomIn.Click += btnZoomIn_Click;
            btnZoomOut.Click += btnZoomOut_Click;

            //¶ 2026/12/31 CC 帳票の上でのホイール。端からさらに回すと前・次のページ、Ctrl を押しながら回すと拡大・縮小。
            //¶ どれも、ツール バーのボタンと同じ処理を呼ぶ（いつ頼むかは、RepPreviewControl が決める）
            ppc.PreviousPageRequested += btnPagePrev_Click;
            ppc.NextPageRequested += btnPageNext_Click;
            ppc.ZoomInRequested += btnZoomIn_Click;
            ppc.ZoomOutRequested += btnZoomOut_Click;

            // last call
            base.FormFrame_Shown(sender, e);
        }

        void FormReportPreview_SizeChanged(object sender, EventArgs e)
        {
            // ページ全体の場合にフォームサイズに合わせて倍率表示を変更
            if (ppc.ZoomMode == RepZoomMode.WholePage)
            {
                updateZoom(0);
            }
        }

        /// <summary>
        /// レポートをセットする
        /// </summary>
        /// <param name="_repinfo">レポート情報クラス</param>
        public void SetReport(RepReportInfo _repinfo)
        {
            repInfo = _repinfo;
        }

        /// <summary>
        /// レポートをレポート名から取得
        /// </summary>
        /// <param name="reportName">レポート名</param>
        /// <returns>レポート情報</returns>
        public RepReportInfo GetReport(string reportName)
        {
            return repInfo;
        }

        #region Zoom
        /// <summary>拡大・縮小のボタンで、順に切り替える倍率（%）。大きい順。</summary>
        int[] zoomList = { 1000, 800, 400, 200, 150, 125, 100, 65, 50, 25, 5 };

        /// <summary>
        /// 倍率の欄の内容を、数値にして返す。読めないときは -1（<see cref="updateZoom"/> が 100 にする）。
        /// </summary>
        int readZoomText()
        {
            return Cast.Int(iZoom.Text, -1);
        }

        /// <summary>
        /// ＋
        /// </summary>
        void btnZoomIn_Click(object sender, EventArgs e)
        {
            int zoom = readZoomText();

            if (zoom < 0)
            {
                zoom = 100;
            }

            for (int i = zoomList.Length - 1; i > -1; i--)
            {
                if (zoom < zoomList[i])
                {
                    updateZoom(zoomList[i]);
                    break;
                }
            }
        }

        /// <summary>
        /// －
        /// </summary>
        void btnZoomOut_Click(object sender, EventArgs e)
        {
            int zoom = readZoomText();

            if (zoom < 0)
            {
                zoom = 100;
            }

            for (int i = 0; i < zoomList.Length; i++)
            {
                if (zoom > zoomList[i])
                {
                    updateZoom(zoomList[i]);
                    break;
                }
            }
        }

        /// <summary>
        /// 直接入力
        /// </summary>
        void iZoom_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                applyZoomText();
            }
        }

        void iZoom_Leave(object sender, EventArgs e)
        {
            applyZoomText();
        }

        /// <summary>
        /// 倍率の欄の内容が、表示したときから変わっていれば、倍率として反映する。
        /// </summary>
        void applyZoomText()
        {
            if (iZoom.Text != shownZoomText)
            {
                updateZoom(readZoomText());
            }
        }

        /// <summary>
        /// コンボ選択
        /// </summary>
        void iZoomList_SelectionChangeCommitted(object sender, EventArgs e)
        {
            int no = Cast.Int(iZoomList.SelectedValue, -1);

            switch (no)
            {
                case ZoomChoiceActualSize: no = 100; break;
                case ZoomChoiceWholePage: no = 0; break;
                default: break;
            }
            updateZoom(no);
        }
        #endregion

        #region Page
        /// <summary>
        /// 直接入力
        /// </summary>
        void iPage_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                updatePage(Cast.Int(iPage.Text));
            }
        }

        /// <summary>
        /// ページ直接入力
        /// </summary>
        void iPage_Leave(object sender, EventArgs e)
        {
            updatePage(Cast.Int(iPage.Text));
        }

        /// <summary>
        /// 先頭に
        /// </summary>
        void btnPageFirst_Click(object sender, EventArgs e)
        {
            showPage(1);
        }

        /// <summary>
        /// １ページ前
        /// </summary>
        void btnPagePrev_Click(object sender, EventArgs e)
        {
            showPage(Math.Max(1, currentPage - 1));
        }

        /// <summary>
        /// １ページ後
        /// </summary>
        void btnPageNext_Click(object sender, EventArgs e)
        {
            showPage(Math.Min(repInfo.MaxPage, currentPage + 1));
        }

        /// <summary>
        /// 末尾に
        /// </summary>
        void btnPageLast_Click(object sender, EventArgs e)
        {
            showPage(repInfo.MaxPage);
        }

        /// <summary>
        /// 指定のページを表示する。いまのページと同じなら、何もしない。
        /// </summary>
        void showPage(int page)
        {
            if (page != currentPage)
            {
                currentPage = page;
                refreshPane();
            }
        }
        #endregion

        /// <summary>
        /// 余白設定
        /// </summary>
        void btnSetting_Click(object sender, EventArgs e)
        {
            //■ 余白設定画面の表示
            //¶ 2026/12/16 CC 最初の表示は、開いている帳票が、いま実際に動いている量にする
            //¶ （値は帳票ごとに覚えている。以前のレジストリの値で動いている間は、動く量が帳票の余白で決まる。AppReportMargin）
            FormOutBlankSetting2 form = new FormOutBlankSetting2(
                "blank",
                FormOutBlankSetting2.ToScrollValue(repInfo.OffsetXMm),
                FormOutBlankSetting2.ToScrollValue(repInfo.OffsetYMm));
            form.ShowDialog();

            if (form.Cancel == false)
            {
                //¶ 2026/12/16 CC 画面に出ているミリの値を、この帳票の値として保存して、その量だけ、ページ全体を動かす。ほかの帳票の値は変えない
                double xMm = FormOutBlankSetting2.ToMillimeters(form.MarginH);
                double yMm = FormOutBlankSetting2.ToMillimeters(form.MarginV);
                bool saved = AppReportMargin.Save(repInfo, xMm, yMm);

                repInfo.SetOffset(xMm, yMm);
                refreshPane();

                if (saved == false)
                {
                    //¶ 2026/12/16 CC 保存できなかったことを伝える。黙っていると、次に開いたときに元へ戻った理由が分からない（理由はエラーログにある）
                    AppMsgBox.Show(this, AppMsgBoxIndex.FailedSaveReportMargin);
                }
            }

            form.Dispose();
            form = null;
        }

        /// <summary>
        /// 印刷
        /// </summary>
        void btnPrint_Click(object sender, EventArgs e)
        {
            // 直接印刷
            repInfo.Print();
        }

        /// <summary>
        /// PDF作成
        /// </summary>
        void btnSave_Click(object sender, EventArgs e)
        {
            // PDF作成
            savePdf();
        }

        /// <summary>
        /// [作成者 CC]
        /// PDF の保存先を聞くときに、最初に入れておくファイル名（拡張子なし）。「帳票の名前_今日の日付（年月日の 8 桁）」。
        /// 帳票の名前は、印刷ジョブの名前（DocumentName）。それが空の帳票は、定義ファイルの中の帳票の名前（Reportname）を使う。
        /// </summary>
        string defaultPdfName()
        {
            string name = repInfo.DocumentName;
            if (string.IsNullOrEmpty(name) == true)
            {
                name = repInfo.Reportname;
            }
            // ファイル名に使えない文字は、下線に替える
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }
            // 日付は、Windows の暦の設定（和暦など）に関係なく、西暦の 8 桁にする
            return name + "_" + DateTime.Today.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// [作成者 CC]
        /// 保存先を聞いて、PDF に保存する。書いている間は、進み具合の画面（FormBg_Progress）を出す。
        /// 保存できなかったときは、理由を画面に出す。
        /// </summary>
        /// <returns>保存したら true。取り消したとき・保存できなかったときは false。</returns>
        bool savePdf()
        {
            string path;
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Adobe PDF|*.pdf";
                sfd.DefaultExt = "pdf";
                sfd.RestoreDirectory = true;
                //¶ 2026/12/15 CC 最初のファイル名を、「帳票の名前_今日の日付」にしておく（例: 会員別引落明細表_20261215）
                sfd.FileName = defaultPdfName();
                if (sfd.ShowDialog(this) != DialogResult.OK)
                {
                    return false;
                }
                path = sfd.FileName;
            }

            //¶ 2026/12/15 CC PDF は、進み具合の画面が持つ別のスレッドで書く（帳票エンジンは、画面を出さない）。
            //¶ 進み具合（%）は、帳票エンジンのイベントで受け取って、画面のバーに出す。
            //¶ 書いている途中の例外は、別のスレッドの中で消えてしまうので、ここで受けておき、画面を閉じてから扱う
            Exception error = null;
            EventHandler<RepProgressEventArgs> onProgress = null;
            FormBg_Progress prog = new FormBg_Progress();
            try
            {
                prog.TitleText = "しばらくお待ちください。";
                prog.LabelText = "PDF を保存しています。";
                onProgress = (s, ev) => prog.SetProgress(ev.Percent);
                repInfo.SaveProgress += onProgress;
                prog.DoWorkEvent += (s, ev) =>
                {
                    try
                    {
                        repInfo.SavePDF(path);
                    }
                    catch (Exception ex)
                    {
                        error = ex;
                    }
                };
                prog.ShowDialog(this);
            }
            finally
            {
                repInfo.SaveProgress -= onProgress;
                prog.Dispose();
            }

            RepPrintException failure = error as RepPrintException;
            if (failure != null)
            {
                // 保存先に書けない、など。理由の文は、利用者にそのまま見せられる
                AppMsgBox.Show(this, AppMsgBoxIndex.FailedSavePDF, failure.Message);
                return false;
            }
            if (error != null)
            {
                // 想定していない例外は、握りつぶさずに、元の例外のまま投げ直す
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
            }
            return true;
        }

        /// <summary>
        /// ページ更新
        /// </summary>
        void updatePage(int page)
        {
            if (page < 1)
            {
                page = 1;
            }
            if (page >= repInfo.MaxPage)
            {
                page = repInfo.MaxPage;
            }

            if (page != currentPage)
            {
                currentPage = page;
                refreshPane();
            }
            else
            {
                iPage.Text = currentPage.ToString();
                if (iPage.Focused)
                {
                    iPage.SelectAll();
                }
            }
        }

        /// <summary>
        /// 指定されたZoom値を適正までまるめ、設定する
        /// </summary>
        /// <param name="zoom">ズーム値(-1..Error, 範囲 0 - 1000, 0..ページ全体)</param>
        void updateZoom(int zoom)
        {
            if (zoom < 0)
            {
                // エラーは100に
                zoom = 100;
            }
            if (zoom > 1000)
            {
                zoom = 1000;
            }

            // 倍率の一覧で選んでおく項目（無ければ、何も選ばない）
            object choice = null;

            if (zoom == 100)
            {
                ppc.ZoomMode = RepZoomMode.ActualSize;
                // 「実際のサイズ」を選んだときは、そのままにする（100% と同じ意味）
                choice = Cast.Int(iZoomList.SelectedValue, -1) == ZoomChoiceActualSize ? ZoomChoiceActualSize : 100;
            }
            else if (zoom == 0)
            {
                ppc.ZoomMode = RepZoomMode.WholePage;
                choice = ZoomChoiceWholePage;
                zoom = (int)(ppc.ZoomFactor * 100);
            }
            else
            {
                ppc.ZoomMode = RepZoomMode.Custom;
                ppc.ZoomFactor = (float)zoom / 100;
                if (Array.IndexOf(ZoomChoices, zoom) >= 0)
                {
                    choice = zoom;
                }
            }

            if (choice == null || iZoomList.SelectByValue(choice) == false)
            {
                iZoomList.SelectedIndex = -1;
            }

            iZoom.Text = zoom.ToString();
            shownZoomText = iZoom.Text;
            if (iZoom.Focused)
            {
                iZoom.SelectAll();
            }
        }

        /// <summary>
        /// ページ表示の更新
        /// </summary>
        void refreshPane()
        {
            this.Cursor = Cursors.WaitCursor;

            secTool.Enabled = false;

            // 現在のページを表示（ページの並びは、最初に使うときに、全ページ分をまとめて作る）
            repInfo.SetCurrentPage(currentPage);

            ppc.Page = repInfo.Pages[currentPage - 1];
            ppc.Select();

            iPage.Text = currentPage.ToString();
            lblMaxPage.Text = string.Format("/ {0}", repInfo.MaxPage);

            // 先頭、終端ページでの押せるボタン、押せないボタンの制御
            btnPageFirst.Enabled = btnPagePrev.Enabled = currentPage != 1;
            btnPageLast.Enabled = btnPageNext.Enabled = currentPage != repInfo.MaxPage;

            secTool.Enabled = true;

            this.Cursor = Cursors.Default;
        }
    }
}
