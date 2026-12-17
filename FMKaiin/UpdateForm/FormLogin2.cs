using System;
using System.ComponentModel;
using System.Windows.Forms;
using ComponentSUI;
using ComponentDB;

namespace App
{
    /// <summary>
    /// ログイン画面。<see cref="FormLogin"/> と同じ内容を、S 系の部品（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。担当者コードの入力ルールは <see cref="AppSControlRule"/> を使う。
    /// 上の団体のロゴと名前は、メイン画面（<see cref="FormMain2"/>）の見出しと同じ部品・同じ色。
    /// ファンクション キーのバーは無い（操作は、ログイン ボタンだけ）。
    /// </remarks>
    public partial class FormLogin2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        DBView dvTnt;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormLogin2()
        {
            InitializeComponent();

            // 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);

            this.Text = AppConst.AppTitle + " ＜ログイン＞";

            //¶ 2026/12/04 CC ちらつき防止用のマスク（表示の処理が終わるまで、画面全体を覆うパネル）は使わない。
            //¶ 2026/12/04 CC この画面は、表示の処理の中で起動時の準備をするので、マスクがあると、準備の間ずっと画面が白いままになる
            ShownMask = false;

            //¶ 2026/12/04 CC バージョンの表示（メイン画面と同じ書き方）
            lblVersion.Text = "Version" + AppConst.AppVersion;
        }

        /// <summary>
        /// 起動時の準備（データベースの準備）が失敗したかどうか。true のときは、呼び出し元でアプリを再起動する。
        /// </summary>
        public bool StartupFailed { get; private set; }

        /// <summary>
        /// 起動時の準備の途中で起きた例外。起きなかったときは null。
        /// </summary>
        public Exception StartupException { get; private set; }

        /// <summary>
        /// 起動時の準備（データベースの準備）を行う。
        /// 準備には時間がかかるので、この画面を先に表示して「起動しています…」と出し、その間に行う。
        /// 準備が終わるまで、入力欄とボタンは使えない。
        /// </summary>
        /// <returns>準備ができたら true。失敗して、この画面を閉じるときは false。</returns>
        bool startup()
        {
            //¶ 2026/12/04 CC 準備中は入力できないようにして、画面を描いてから始める（準備の間は、画面の描画が止まるため）
            secBody.Enabled = false;
            lblStartup.Visible = true;
            this.Cursor = Cursors.WaitCursor;
            this.Refresh();

            try
            {
                //¶ 2026/12/04 CC ここでは、データベースへ接続するところまで（最適化、バージョンアップ、接続、自動バックアップ）。
                //¶ 2026/12/04 CC テーブルの読み込みと AppGlobal.Init は、ログインに成功した後で行う（loadData）
                if (AppGlobal.InitDB() == false)
                {
                    StartupFailed = true;
                }
            }
            catch (Exception ex)
            {
                //¶ 2026/12/04 CC 例外は呼び出し元（Program）へ渡して、これまでと同じ扱い（メッセージとログ）にする
                StartupException = ex;
            }
            finally
            {
                this.Cursor = Cursors.Default;
            }

            if (StartupFailed == true || StartupException != null)
            {
                this.Close();
                return false;
            }

            lblStartup.Visible = false;
            secBody.Enabled = true;

            return true;
        }

        /// <summary>
        /// 初回描画
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            // 自分自身にフォーカスさせる
            this.Activate();

            //¶ 2026/12/04 CC 起動時の準備。以前は、この画面を開く前に Program で行っていた
            if (startup() == false)
            {
                return;
            }

            // 前回ログインした担当者のコードを入れておく（入っていれば、パスワードから入力を始める）
            iCode.Text = Properties.Settings.Default.LastTantosha;

            if (iCode.TextLength == 0)
            {
                iCode.Select();
            }
            else
            {
                iPwd.Select();
            }

            AppSControlRule.SetControlByRule(iCode, t_tantosha.FCD_Tanto);

            btnLogin.Click += btnLogin_Click;

#if DEBUG
            // 開発中の動作確認用: 担当者コードとパスワードを入れておく（Debug ビルドだけ。Release ビルドには入らない）
            iCode.Text = "0";
            iPwd.Text = "adm";
#endif

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// 全テーブルの読み込みと、マスター・会員などの初期化を行う。数秒かかるので、進行状況の画面を表示して、その裏で行う。
        /// </summary>
        /// <returns>読み込めたら true。例外が起きたら false（例外は <see cref="StartupException"/> に入る）。</returns>
        bool loadData()
        {
            FormBg_Progress prog = new FormBg_Progress();
            prog.TitleText = "しばらくお待ちください。";
            prog.LabelText = "データを読み込んでいます。";
            prog.DoWorkEvent += prog_loadData;
            prog.ShowDialog();
            prog.Dispose();

            return StartupException == null;
        }

        //¶ 2026/12/04 CC 進行状況の画面の裏（別スレッド）で動く
        void prog_loadData(object sender, DoWorkEventArgs e)
        {
            FormBg_Progress prog = (FormBg_Progress)sender;

            try
            {
                //¶ 2026/12/04 CC 進み具合を、進行状況の画面のバーへ伝える
                AppGlobal.InitData(prog.SetProgress);
            }
            catch (Exception ex)
            {
                StartupException = ex;
            }
        }

        void btnLogin_Click(object sender, EventArgs e)
        {
            if (iCode.TextLength == 0)
            {
                appToolTip.Show(iCode, AppToolTipIndex.CannotUseBlank);
                iCode.Select();
            }
            else
            if (iPwd.TextLength == 0)
            {
                appToolTip.Show(iPwd, AppToolTipIndex.CannotUseBlank);
                iPwd.Select();
            }
            else
            {
                // ログイン時に情報を担当者マスタ情報は取得する
                this.Cursor = Cursors.WaitCursor;

                dvTnt = new DBView(AppGlobal.DB.GetReFillTable(TableProp.t_tantosha));
                dvTnt.SortQuery(t_tantosha.FCD_Tanto);

                this.Cursor = Cursors.Default;

                if (dvTnt.FindRow(iCode.Text) == true)
                {
                    t_tantosha xrow = new t_tantosha(dvTnt.CurrentRow);

                    if (xrow.TNT_Password == iPwd.Text)
                    {
                        Properties.Settings.Default.LastTantosha = iCode.Text;
                        Properties.Settings.Default.Save();

                        //¶ 2026/12/04 CC 担当者の ID を先に取っておく（この後の読み込みで、担当者のテーブルも読み込み直すため）
                        int tantoId = xrow.ID_Tanto;

                        //¶ 2026/12/04 CC ログインできたので、残りのデータを読み込む（進行状況を表示する）
                        if (loadData() == false)
                        {
                            //¶ 2026/12/04 CC 読み込みに失敗した。呼び出し元（Program）が、メッセージとログを出して終了する
                            this.Close();
                            return;
                        }

                        AppGlobal.SetLoginUser(tantoId);

                        formCloseReason = FormCloseReason.Exec;
                        this.Close();
                    }
                    else
                    {
                        appToolTip.Show(iPwd, AppToolTipIndex.UnMatchPassword);
                        iPwd.Select();
                        iPwd.SelectAll();
                    }
                }
                else
                {
                    appToolTip.Show(iCode, AppToolTipIndex.NotFoundTantosha);
                    iCode.Select();
                    iCode.SelectAll();
                }
            }
        }
    }
}
