using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ComponentSUI;

namespace App
{
    /// <summary>
    /// アプリのトップメニュー（白を基調にした、透明感のある明るいデザイン）。
    /// 左のメニューで業務の区分（会員登録・引き落とし業務・マスター設定）を選ぶと、右側のボタン一覧がその区分のものに入れ替わる。
    /// 右側には区分ごとのパネル（ページ）を重ねて置いてあり、選んだ区分のパネルだけを表示する。
    /// 右側のボタンを押すと、対応する画面をモーダルで開く。ボタンと開く画面の対応は <see cref="RegisterMenuActions"/> にまとめてある。
    /// 画面の構成は FormMain2.Designer.cs にあり、ボタンやセクションの見た目は Controls 配下のコントロールが描画する。
    /// 背景画像を画面いっぱいに描く処理は、継承元の <see cref="GlassBackdropForm"/> にある。
    /// 仕様は _doc/spec/コントロール・フォーム仕様.md にある。
    /// </summary>
    public partial class FormMain2 : GlassBackdropForm
    {
        /// <summary>画面で指定しているフォント（BIZ UDPゴシック）が PC に入っていない場合に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        /// <summary>タイトルバーの背景色。濃い紺色。</summary>
        private static readonly Color TitleBarBackColor = Color.FromArgb(32, 64, 99);

        /// <summary>タイトルバーの文字色。</summary>
        private static readonly Color TitleBarForeColor = Color.White;

        /// <summary>左メニューの項目と、その項目を選んだときに右側へ表示するパネルの組。</summary>
        private sealed class MenuPage
        {
            public MenuPage(SideMenuButton navButton, Control panel)
            {
                NavButton = navButton;
                Panel = panel;
            }

            /// <summary>左メニューのボタン。ボタンの文字列は、右側の見出しにもそのまま使う。</summary>
            public SideMenuButton NavButton { get; private set; }

            /// <summary>右側に表示するパネル。</summary>
            public Control Panel { get; private set; }
        }

        private readonly MenuPage[] _pages;
        private MenuPage _currentPage;

        //¶ 2026/12/31 CC （QA-097）
        /// <summary>「データ復旧」を隠すために、その右のボタンを左へ詰めている幅。詰めていないときは 0。</summary>
        private int _toolbarShift = 0;

        /// <summary>メイン画面を作る。</summary>
        public FormMain2()
        {
            InitializeComponent();
            ApplyFontFallback();

            lblVersion.Text = "Version" + AppConst.AppVersion;

            _pages = new[]
            {
                new MenuPage(navKaiin, pnlPageKaiin),
                new MenuPage(navHikiotoshi, pnlPageHikiotoshi),
                new MenuPage(navMaster, pnlPageMaster)
            };
            foreach (MenuPage page in _pages)
            {
                MenuPage target = page;
                page.NavButton.Click += delegate { SelectPage(target); };
            }
            SelectPage(_pages[0]);

            RegisterToolbarActions();
            RegisterMenuActions();
            ApplyLoginUser(); //¶ 2026/12/31 CC ログイン名と、権限による表示の切り替え（QA-097）

            // 起動直後に Enter キーで先頭のメニューを実行できるよう、最初のページの先頭のボタンにフォーカスを置く
            ActiveControl = btnKaiin;
        }

        /// <summary>ウィンドウが作られたときに、タイトルバーの色を付ける。</summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            // タイトルバーの色を指定できるのは Windows 11 以降。それより前では標準の色のままになる
            TitleBarColor.Apply(this, TitleBarBackColor, TitleBarForeColor);
        }

        /// <summary>表示する前に、いまの大きさを最小の大きさにする（縮小できないようにする）。</summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            // デザイン時の大きさより小さくするとボタンの文字が収まらなくなるため、縮小できないようにする
            MinimumSize = Size;
        }

        //¶ 2026/12/04 CC データ復旧後の再起動中かどうか。再起動のときは終了の確認を出さない（FMKyuyo の FormMain と同じ）
        private bool restart = false;

        /// <summary>閉じる前に、終了の確認を出す。「いいえ」なら閉じない。データ復旧後の再起動のときは、確認を出さない。</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            //¶ 2026/12/04 CC 終了の確認。「いいえ」なら閉じるのをやめる
            if (restart == false)
            {
                if (AppMsgBox.Show(this, AppMsgBoxIndex.ShutDown) == DialogResult.No)
                {
                    e.Cancel = true;
                    return;
                }
            }

            base.OnFormClosing(e);
        }

        /// <summary>
        /// 画面で指定しているフォントが入っていない PC では、
        /// そのフォントを使っている箇所を <see cref="FallbackFontFamily"/> に差し替える。
        /// フォントが入っている PC では何も変わらない。
        /// </summary>
        private void ApplyFontFallback()
        {
            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        #region ページの切り替え

        /// <summary>
        /// 右側の表示を <paramref name="page"/> に切り替え、左メニューの選択状態と見出しをそれに合わせる。
        /// </summary>
        private void SelectPage(MenuPage page)
        {
            if (page == _currentPage)
            {
                return;
            }

            // 新しいページを表示してから、ほかのページを隠す。
            // 逆の順にすると、どのページも表示されていない状態が一瞬見えてしまう
            pnlContent.SuspendLayout();
            page.Panel.Visible = true;
            foreach (MenuPage other in _pages)
            {
                other.NavButton.Selected = other == page;
                if (other != page)
                {
                    other.Panel.Visible = false;
                }
            }
            pnlContent.ResumeLayout();

            lblHeading.Text = page.NavButton.Text;
            _currentPage = page;
        }

        #endregion

        #region メニューのボタンと開く画面の対応

        /// <summary>
        /// 右側の各ボタンに、押したときに開く画面を割り当てる。
        /// ここで割り当てていないボタンは、開く画面がまだ無いもの。表示はするが、押しても何も起きない。
        /// </summary>
        private void RegisterMenuActions()
        {
            // 会員登録 ＞ 入力・データ作成
            OpenOnClick(btnKaiin, () => new FormKaiin2());
            OpenOnClick(btnMamisImport, () => new FormMamisImport2());

            // 会員登録 ＞ 帳票
            //¶ 2026/12/03 CC 会員の帳票も、従来の画面が無い（会員一覧表は、以前は、会員データの一覧の画面から出していた）ので、新しい画面だけを開く。
            OpenOnClick(btnRepKaiinJoho, () => new FormOutKaiinJoho2());
            OpenOnClick(btnRepKaiinList, () => new FormOutKaiinList2());
            //¶ 2026/12/03 CC 医療機関の帳票は、従来の画面が無い（以前は、医療機関マスタの一覧の画面から出していた）ので、新しい画面だけを開く
            OpenOnClick(btnRepIryoKikanJoho, () => new FormOutIryoKikan2(FormOutIryoKikan2.eReport.Joho));
            OpenOnClick(btnRepIryoKikanList, () => new FormOutIryoKikan2(FormOutIryoKikan2.eReport.List));
            OpenOnClick(btnRepKaihiUchiwakeMonth, () => new FormOutKaihiUchiwakeMonth2());
            OpenOnClick(btnRepKaihiUchiwakeYear, () => new FormOutKaihiUchiwakeYear2());
            OpenOnClick(btnRepKaihiList, () => new FormOutKaihiList2());
            OpenOnClick(btnRepKaihiYoteiYear, () => new FormOutKaihiYoteiYear2());

            // 会員登録 ＞ Excel出力
            OpenOnClick(btnXlsKaihiShinsei, () => new FormOutExcelKaihiShinsei2());
            OpenOnClick(btnXlsShiminByoin, () => new FormOutExcelShimingyoinKaihi2());
            OpenOnClick(btnXlsNenkanChoshu, () => new FormOutExcelNenkanChoshu2());

            // 引き落とし業務 ＞ 入力・データ作成
            OpenOnClick(btnHikiotoshi, () => new FormHikiotoshi2());
            OpenOnClick(btnCreateBankFile, () => new FormCreateBankFile2());
            OpenOnClick(btnCreateIfaxFile, () => new FormCreateIfaxFile2());

            // 引き落とし業務 ＞ 帳票
            OpenOnClick(btnRepHikiMeisai, () => new FormOutHikiotoshiKaiinMeisai2());
            OpenOnClick(btnRepHikiotoshiKakunin, () => new FormOutHikiotoshiKakunin2());
            OpenOnClick(btnRepSeikyuMinyukin, () => new FormOutSeikyuMinyukin2());
            OpenOnClick(btnRepChosyuMeisaiYear, () => new FormOutChosyuMeisaiYear2());
            OpenOnClick(btnRepHikiIkaiMeisai, () => new FormOutHikiotoshiIkaiMeisai2());
            OpenOnClick(btnRepHikiIkaiShukei, () => new FormOutHikiotoshiIkaiShukei2());
            OpenOnClick(btnRepHikiKozaShukei, () => new FormOutHikiotoshiKozaShukei2());
            OpenOnClick(btnRepAtenaLabel, () => new FormOutAtenaLabel2()); //¶ 2026/11/28 CC 宛名ラベル

            // 引き落とし業務 ＞ Excel出力
            OpenOnClick(btnXlsFurikomi, () => new FormOutExcelFurikomi2());
            OpenOnClick(btnXlsFurikomiIrai, () => new FormOutExcelFurikomiIrai2());
            OpenOnClick(btnXlsNofusho, () => new FormOutExcelNofusho2());

            // マスター設定
            OpenOnClick(btnMasterBasic, () => new FormMasterBasic2());
            //¶ 2026/12/31 CC ログイン中の担当者の氏名・権限を直したときのために、閉じた後で、ログイン名とメニューの表示を合わせ直す（QA-097）
            OpenOnClick(btnMasterTantosha, () => new FormMasterTantosha2(), ApplyLoginUser);
            OpenOnClick(btnMasterBankCode, () => new FormMasterBankCode2());
            OpenOnClick(btnMasterShinryoka, () => new FormMasterShinryoka2());
            OpenOnClick(btnMasterIryoKikan, () => new FormMasterIryoKikan2());
            OpenOnClick(btnMasterIkaiKaihi, () => new FormMasterKaihi2());

            //¶ 2026/12/31 CC 表示するかどうかは、ApplyAuth で決める（QA-097）
            OpenOnClick(btnMasterKyuDataIko, () => new FormKyuDataIko2());
        }

        /// <summary>
        /// <paramref name="button"/> を押したときに、<paramref name="createForm"/> が作る画面をモーダルで開くようにする。
        /// <paramref name="closed"/> を渡すと、その画面を閉じた後に呼ぶ。
        /// </summary>
        private void OpenOnClick(Button button, Func<Form> createForm, Action closed = null)
        {
            button.Click += delegate
            {
                using (Form form = createForm())
                {
                    form.ShowDialog();
                }

                if (closed != null)
                {
                    closed();
                }
            };
        }

        #endregion

        #region ツールバー

        private void RegisterToolbarActions()
        {
            btnDataSave.Click += delegate { BackupData(); };
            btnDataRestore.Click += delegate { RestoreData(); };
            btnRemoteSupport.Click += delegate { StartRemoteSupport(); };

            // ログアウトは、この画面を閉じてアプリを終了する
            btnLogout.Click += delegate { Close(); };
        }

        //¶ 2026/12/31 CC （QA-097）
        /// <summary>
        /// ログイン名とメニューの表示を、ログイン中の担当者（<see cref="AppGlobal.LoginUser"/>）のいまの内容に合わせる。
        /// 画面を作るときと、担当者マスタを閉じたときに呼ぶ。
        /// </summary>
        private void ApplyLoginUser()
        {
            lblLoginUser.Text = "ログイン：" + (AppGlobal.LoginUser != null ? AppGlobal.LoginUser.Name : string.Empty);
            ApplyAuth();
        }

        //¶ 2026/12/15 CC ここから 権限による表示の切り替え
        /// <summary>
        /// ログインした担当者の権限に合わせて、使えない機能を隠し、使える機能を表示する。何度呼んでもよい。
        /// 一般の担当者には、左メニューの「マスター設定」と、ツールバーの「データ復旧」を表示しない
        /// （データ復旧は、担当者とマスターを含む全データを置き換えるため）。
        /// マスターの画面を開く入口はこのメニューだけなので、各マスターの画面では権限を調べていない。
        /// </summary>
        private void ApplyAuth()
        {
            bool canUseMaster = (AppGlobal.LoginUser != null && AppGlobal.LoginUser.CanUseMaster == true);

            //¶ 2026/12/31 CC マスター設定を開いたまま使えなくなったときは、ログインした直後と同じページに戻す（QA-097）
            if (canUseMaster == false && _currentPage.Panel == pnlPageMaster)
            {
                SelectPage(_pages[0]);
                ActiveControl = btnKaiin;
            }

            navMaster.Visible = canUseMaster;

            //¶ 2026/12/01 CC 旧データ移行は、SUでログインしたときだけ表示する（会費の口座の確認に銀行コードを使う）
            btnMasterKyuDataIko.Visible = (AppGlobal.LoginUser != null && AppGlobal.LoginUser.XRow.TNT_Auth == eAuth.SU);

            // データ復旧を隠した分、その右のボタンを左へ詰める（表示するときは、元の位置に戻す）
            int shift = 0;
            if (canUseMaster == false)
            {
                shift = btnRemoteSupport.Left + _toolbarShift - btnDataRestore.Left;
            }
            btnDataRestore.Visible = canUseMaster;
            btnRemoteSupport.Left += _toolbarShift - shift;
            btnLogout.Left += _toolbarShift - shift;
            _toolbarShift = shift;
        }
        //¶ 2026/12/15 CC ここまで

        /// <summary>
        /// データ保存。保存先を選んでもらい、データベースをバックアップ ファイルへ書き出す。
        /// 成功したら、次回の保存・復旧で同じフォルダを最初に開けるよう、保存先のフォルダを設定に覚えておく。
        /// </summary>
        private void BackupData()
        {
            string fileName = string.Format("会員管理データ_{0}.{1}", DateTime.Now.ToString("yyMMdd_HHmm"), AppConst.BackUpFileExt);
            string backupDir = Properties.Settings.Default.BackUpDir;
            if (!string.IsNullOrEmpty(backupDir))
            {
                fileName = Path.Combine(backupDir, fileName);
            }

            string path = AppDb.ShowSaveFilePath(fileName);
            if (path == null)
            {
                return;
            }

            bool succeeded;
            Cursor = Cursors.WaitCursor;
            try
            {
                succeeded = AppGlobal.DB.BackupToZip(path);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            if (succeeded)
            {
                Properties.Settings.Default.BackUpDir = Path.GetDirectoryName(path);
                Properties.Settings.Default.Save();
            }
            AppMsgBox.Show(succeeded ? AppMsgBoxIndex.BackupSuccess : AppMsgBoxIndex.BackupFailed);
        }

        /// <summary>
        /// データ復旧。バックアップ ファイルを選んでもらい、データベースをその内容に戻す。
        /// 成功したら、戻したデータを読み直すためにアプリを再起動する。
        /// </summary>
        private void RestoreData()
        {
            string path = AppDb.ShowOpenFilePath(Properties.Settings.Default.BackUpDir);
            if (path == null)
            {
                return;
            }

            //¶ 2026/12/07 CC 復元できなかった理由（別システムのデータ・新しいバージョン）ごとにメッセージを分ける
            AppDb.eRestoreResult result;
            string dbversion;
            Cursor = Cursors.WaitCursor;
            try
            {
                result = AppGlobal.DB.RestoreFromZip(path, out dbversion);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            bool succeeded = (result == AppDb.eRestoreResult.Success);
            switch (result)
            {
                case AppDb.eRestoreResult.Success:
                    AppMsgBox.Show(AppMsgBoxIndex.RestoreSuccess);
                    break;
                case AppDb.eRestoreResult.NotKaiinData:
                    AppMsgBox.Show(AppMsgBoxIndex.RestoreNotKaiinData);
                    break;
                case AppDb.eRestoreResult.UpperVersion:
                    AppMsgBox.Show(AppMsgBoxIndex.CannotOpenUpperVersion, dbversion);
                    break;
                default:
                    AppMsgBox.Show(AppMsgBoxIndex.RestoreFailed);
                    break;
            }
            if (succeeded)
            {
                restart = true; //¶ 2026/12/04 CC 再起動では終了の確認を出さない
                Application.Restart();
            }
        }

        /// <summary>
        /// 遠隔サポート用のプログラムを起動する。
        /// </summary>
        private void StartRemoteSupport()
        {
            try
            {
                Process.Start(AppConst.RemoteSupportFilePath);
            }
            catch (Win32Exception)
            {
                // 起動時の確認画面で利用者がキャンセルした場合と、プログラムが見つからない場合はここに来る。何もしない
            }
            catch (FileNotFoundException)
            {
                // プログラムが見つからない場合。何もしない
            }
        }

        #endregion
    }
}
