using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ComponentSUI;
using ComponentIO;

namespace App
{
    /// <summary>
    /// 旧データ移行の画面。<see cref="FormKyuDataIko"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// 旧システム（大塚商会 Smile）から出力したファイルを指定して、突合（DBを更新しない確認）と移行を行う。
    /// SUでログインした場合だけ、メインメニューのマスター設定から開く。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。ファイルは、ファイルを選ぶ入力欄（<see cref="SFileSelect"/>）で指定する。
    /// 突合・移行の処理は、元の画面と同じ取込クラス（<see cref="AppExcelImportKaihi"/> など）を使う。メッセージの文言も、元の画面と同じ。
    /// 元の画面と同じく、ファンクション キーのバーは無く、タブごとのボタンで操作する。結果は、S 系の画面（<see cref="FormLogView2"/>）で見せる。
    /// 指定したパスは、元の画面と同じ設定（KyuDataIkoPaths）に、同じキーで覚える。
    /// </remarks>
    public partial class FormKyuDataIko2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        //¶ 2026/12/01 CC 指定したパスを覚えておくためのキー（設定 KyuDataIkoPaths に「キー=パス」を改行区切りで保存する）
        const string KEY_Kaihi1 = "Kaihi1";
        const string KEY_Kaihi2 = "Kaihi2";
        const string KEY_GunKoza = "GunKoza";
        const string KEY_GunIkai = "GunIkai";
        const string KEY_Zokusei = "Zokusei";
        const string KEY_IryoKikan = "IryoKikan";
        const string KEY_Yomikae = "Yomikae";
        const string KEY_KaiinExcel = "KaiinExcel";
        const string KEY_KaiinText = "KaiinText";
        const string KEY_KaiinYomikae = "KaiinYomikae";
        const string KEY_SankaIkai = "SankaIkai";
        const string KEY_Shiharai = "Shiharai";

        /// <summary>
        /// パスを覚えておくファイル指定欄（キー → 指定欄）
        /// </summary>
        Dictionary<string, SFileSelect> dicFiles = new Dictionary<string, SFileSelect>();

        /// <summary>
        /// 取込対象のファイル1つ分
        /// </summary>
        class KaihiTarget
        {
            public string Title;
            public string Path;
            public eTypeKaihi Type;
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormKyuDataIko2()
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
            dicFiles.Add(KEY_Kaihi1, iFileKaihi1);
            dicFiles.Add(KEY_Kaihi2, iFileKaihi2);
            dicFiles.Add(KEY_GunKoza, iFileGunKoza);
            dicFiles.Add(KEY_GunIkai, iFileGunIkai);
            dicFiles.Add(KEY_Zokusei, iFileZokusei);
            dicFiles.Add(KEY_IryoKikan, iFileIryoKikan);
            dicFiles.Add(KEY_Yomikae, iFileYomikae);
            dicFiles.Add(KEY_KaiinExcel, iFileKaiinExcel);
            dicFiles.Add(KEY_KaiinText, iFileKaiinText);
            dicFiles.Add(KEY_KaiinYomikae, iFileKaiinYomikae);
            dicFiles.Add(KEY_SankaIkai, iFileSankaIkai);
            dicFiles.Add(KEY_Shiharai, iFileShiharai);

            loadPaths();

            btnKaihiCheck.Click += BtnKaihiCheck_Click;
            btnKaihiExec.Click += BtnKaihiExec_Click;
            btnIryoKikanCheck.Click += BtnIryoKikanCheck_Click;
            btnIryoKikanExec.Click += BtnIryoKikanExec_Click;
            btnKaiinCheck.Click += BtnKaiinCheck_Click;
            btnKaiinExec.Click += BtnKaiinExec_Click;
            btnSankaIkaiCheck.Click += BtnSankaIkaiCheck_Click;
            btnSankaIkaiExec.Click += BtnSankaIkaiExec_Click;
            btnClose.Click += BtnClose_Click;

            iFileKaihi1.Select();

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// 画面を閉じる時の処理
        /// </summary>
        protected override void FormFrame_FormClosing(object sender, FormClosingEventArgs e)
        {
            savePaths();

            base.FormFrame_FormClosing(sender, e);
        }

        #region パスの記憶

        /// <summary>
        /// 前回指定したパスを、ファイル指定欄へ表示します。
        /// </summary>
        void loadPaths()
        {
            string src = Cast.String(Properties.Settings.Default.KyuDataIkoPaths);

            foreach (string line in src.Split('\n'))
            {
                int pos = line.IndexOf('=');
                if (pos <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, pos).Trim();
                string path = line.Substring(pos + 1).Trim();

                if (dicFiles.ContainsKey(key) == true)
                {
                    dicFiles[key].Text = path;
                }
            }
        }

        /// <summary>
        /// ファイル指定欄のパスを保存します。
        /// </summary>
        void savePaths()
        {
            StringBuilder sb = new StringBuilder();

            foreach (KeyValuePair<string, SFileSelect> kvp in dicFiles)
            {
                sb.Append(kvp.Key).Append('=').Append(getPath(kvp.Value)).Append('\n');
            }

            try
            {
                Properties.Settings.Default.KyuDataIkoPaths = sb.ToString();
                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                //¶ 2026/12/01 CC パスを覚えられなくても移行はできるので、エラーログだけ残して続ける
                ComponentDebug.ErrLog.WriteException(ex);
            }
        }

        /// <summary>
        /// ファイル指定欄のパスを取得します。
        /// </summary>
        string getPath(SFileSelect ctl)
        {
            //¶ 2026/12/01 CC エクスプローラーの「パスのコピー」で貼り付けた場合の「"」を取り除く
            return Cast.String(ctl.Text).Trim().Trim('"').Trim();
        }

        /// <summary>
        /// 必ず指定するファイル指定欄が、すべて指定されていて、ファイルがあるかを確かめます。
        /// 問題があれば、その欄を選んで知らせます。
        /// </summary>
        /// <param name="files">確かめるファイル指定欄</param>
        /// <returns>すべて問題なし：true</returns>
        bool checkRequiredFiles(params SFileSelect[] files)
        {
            foreach (SFileSelect ctl in files)
            {
                string path = getPath(ctl);

                if (path == "")
                {
                    ctl.Select();
                    appToolTip.Show(ctl, AppToolTipIndex.CannotUseBlank);
                    return false;
                }

                if (File.Exists(path) == false)
                {
                    showFileNotFound(ctl, path);
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// ファイルが見つからないことを知らせて、その欄を選びます。
        /// </summary>
        /// <param name="ctl">ファイル指定欄</param>
        /// <param name="path">指定されているパス</param>
        void showFileNotFound(SFileSelect ctl, string path)
        {
            SMsgBox.Show(this, $"ファイルが見つかりません。\r\n{path}", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            ctl.Select();
        }

        #endregion

        #region 会費・医会会費

        /// <summary>
        /// 会費・医会会費の突合
        /// </summary>
        private void BtnKaihiCheck_Click(object sender, EventArgs e)
        {
            runKaihi(true);
        }

        /// <summary>
        /// 会費・医会会費の移行
        /// </summary>
        private void BtnKaihiExec_Click(object sender, EventArgs e)
        {
            runKaihi(false);
        }

        /// <summary>
        /// 会費・医会会費の突合／移行を実行します。
        /// </summary>
        /// <param name="checkonly">突合のみ（DBを更新しない）：true</param>
        void runKaihi(bool checkonly)
        {
            savePaths();

            // 取込対象（指定されたものだけ）
            List<KaihiTarget> targets = new List<KaihiTarget>();

            if (getPath(iFileKaihi1) != "")
            {
                targets.Add(new KaihiTarget() { Title = "会費（区分1）", Path = getPath(iFileKaihi1), Type = eTypeKaihi.Ishikai });
            }
            if (getPath(iFileKaihi2) != "")
            {
                targets.Add(new KaihiTarget() { Title = "医会会費（区分2）", Path = getPath(iFileKaihi2), Type = eTypeKaihi.Ikai });
            }

            if (targets.Count == 0)
            {
                iFileKaihi1.Select();
                appToolTip.Show(iFileKaihi1, AppToolTipIndex.CannotUseBlank);
                return;
            }

            // 指定されたファイルの存在確認
            SFileSelect[] files = { iFileKaihi1, iFileKaihi2, iFileGunKoza, iFileGunIkai, iFileZokusei };

            foreach (SFileSelect ctl in files)
            {
                string path = getPath(ctl);

                if (path != "" && File.Exists(path) == false)
                {
                    showFileNotFound(ctl, path);
                    return;
                }
            }

            // 会費群の実績ファイルは組で指定する
            if ((getPath(iFileGunKoza) == "") != (getPath(iFileGunIkai) == ""))
            {
                SMsgBox.Show(this, "引落口座別集計表と所属医会別引落集計表は、両方を指定してください。\r\n（会費群を規則だけで設定する場合は、両方を空欄にします）",
                    this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (checkonly == false)
            {
                //¶ 2026/12/01 CC SU専用の移行画面のため、確認メッセージはAppMsgBoxに定義せず直接表示する（マスター取込と同じ扱い）
                string msg = "会費・医会会費の移行を実行します。よろしいですか？";
                MessageBoxIcon icon = MessageBoxIcon.Question;

                if (chkClearKaihi.Checked == true)
                {
                    msg = "指定したファイルと同じ会費区分の会費データを全て削除してから、移行を実行します。\r\n"
                        + "会費のIDが振り直しになるため、登録済みの会員の会費・会費調整・引落データとの対応が失われます。\r\n"
                        + "元には戻せません。よろしいですか？";
                    icon = MessageBoxIcon.Warning;
                }

                if (SMsgBox.Show(this, msg, this.Text, MessageBoxButtons.YesNo, icon) != DialogResult.Yes)
                {
                    return;
                }
            }

            LogTable log = new LogTable();

            if (checkonly == false)
            {
                //¶ 2026/12/01 CC 1つ目のファイルだけ反映されて2つ目がエラー、という状態を避けるため、
                //¶ 2026/12/01 CC 先に全ファイルを突合モードで検証し、エラーがあれば何も更新しない
                bool ok = true;
                LogTable prelog = new LogTable();

                foreach (KaihiTarget target in targets)
                {
                    AppExcelImportKaihi pre = createKaihiImport(target, true);
                    AppExcelImport2.eResult res = pre.Execute(target.Path);

                    if (res != AppExcelImport2.eResult.Success)
                    {
                        appendLog(prelog, target.Title, pre.Log);
                        ok = false;
                    }
                }

                if (ok == false)
                {
                    prelog.Apend(LogTable.eStatus.Error, "エラーがあるため、移行を中止しました。データベースは更新していません。");
                    showLog(prelog, "会費・医会会費の移行結果");
                    return;
                }
            }

            foreach (KaihiTarget target in targets)
            {
                AppExcelImportKaihi imp = createKaihiImport(target, checkonly);
                AppExcelImport2.eResult res = imp.Execute(target.Path);

                appendLog(log, target.Title, imp.Log);

                if (checkonly == false && res != AppExcelImport2.eResult.Success)
                {
                    log.Apend(LogTable.eStatus.Error, $"{target.Title}でエラーが発生したため、以降の処理を中止しました。");
                    break;
                }
            }

            showLog(log, (checkonly == true) ? "会費・医会会費の突合結果" : "会費・医会会費の移行結果");
        }

        /// <summary>
        /// 会費の取込クラスを、画面の指定内容で作成します。
        /// </summary>
        /// <param name="target">取込対象</param>
        /// <param name="checkonly">突合のみ：true</param>
        AppExcelImportKaihi createKaihiImport(KaihiTarget target, bool checkonly)
        {
            AppExcelImportKaihi imp = new AppExcelImportKaihi();

            imp.CheckOnly = checkonly;
            imp.ExpectType = target.Type;
            //¶ 2026/12/01 CC クリアは、ファイルと同じ会費区分の会費が対象。区分1と区分2の両方を指定すれば全件が入れ替わる
            imp.ClearAll = chkClearKaihi.Checked;
            imp.GunKozaPath = getPath(iFileGunKoza);
            imp.GunIkaiPath = getPath(iFileGunIkai);
            imp.ZokuseiPath = getPath(iFileZokusei);

            return imp;
        }

        #endregion

        #region 医療機関

        /// <summary>
        /// 医療機関の突合
        /// </summary>
        private void BtnIryoKikanCheck_Click(object sender, EventArgs e)
        {
            runIryoKikan(true);
        }

        /// <summary>
        /// 医療機関の移行
        /// </summary>
        private void BtnIryoKikanExec_Click(object sender, EventArgs e)
        {
            runIryoKikan(false);
        }

        /// <summary>
        /// 医療機関の突合／移行を実行します。
        /// </summary>
        /// <param name="checkonly">突合のみ（DBを更新しない）：true</param>
        void runIryoKikan(bool checkonly)
        {
            savePaths();

            //¶ 2026/12/02 CC 読み替え表なしだと、旧システムの 80（その他）・99（無）が別の科で登録されるため、両方を必須にする
            if (checkRequiredFiles(iFileIryoKikan, iFileYomikae) == false)
            {
                return;
            }

            if (checkonly == false)
            {
                string msg = "医療機関の移行を実行します。よろしいですか？";
                MessageBoxIcon icon = MessageBoxIcon.Question;

                if (chkClearIryoKikan.Checked == true)
                {
                    msg = "登録済みの医療機関と医療機関の診療科を全て削除してから、移行を実行します。\r\n"
                        + "医療機関のIDが振り直しになるため、登録済みの会員の所属医療機関との対応が失われます。\r\n"
                        + "元には戻せません。よろしいですか？";
                    icon = MessageBoxIcon.Warning;
                }

                if (SMsgBox.Show(this, msg, this.Text, MessageBoxButtons.YesNo, icon) != DialogResult.Yes)
                {
                    return;
                }
            }

            //¶ 2026/12/02 CC ファイルは1つなので、会費のような事前の一括検証は不要（取込クラスが全行を検証してから更新する）
            AppExcelImportIryoKikan imp = new AppExcelImportIryoKikan();

            imp.CheckOnly = checkonly;
            imp.ClearAll = chkClearIryoKikan.Checked;
            imp.YomikaePath = getPath(iFileYomikae);
            imp.Execute(getPath(iFileIryoKikan));

            LogTable log = new LogTable();
            appendLog(log, "医療機関", imp.Log);

            showLog(log, (checkonly == true) ? "医療機関の突合結果" : "医療機関の移行結果");
        }

        #endregion

        #region 会員

        /// <summary>
        /// 会員の突合
        /// </summary>
        private void BtnKaiinCheck_Click(object sender, EventArgs e)
        {
            runKaiin(true);
        }

        /// <summary>
        /// 会員の移行
        /// </summary>
        private void BtnKaiinExec_Click(object sender, EventArgs e)
        {
            runKaiin(false);
        }

        /// <summary>
        /// 会員の突合／移行を実行します。
        /// </summary>
        /// <param name="checkonly">突合のみ（DBを更新しない）：true</param>
        void runKaiin(bool checkonly)
        {
            savePaths();

            //¶ 2026/12/02 CC 所属医療機関はテキストの医療機関コードで、診療科目は読み替え表で決めるため、3つとも必須にする
            if (checkRequiredFiles(iFileKaiinExcel, iFileKaiinText, iFileKaiinYomikae) == false)
            {
                return;
            }

            if (checkonly == false)
            {
                string msg = "会員の移行を実行します。よろしいですか？";
                MessageBoxIcon icon = MessageBoxIcon.Question;

                if (chkClearKaiin.Checked == true)
                {
                    msg = "登録済みの会員と、会員に紐づくデータ（会費・診療科・学会・異動情報・会費調整・引落データ）を全て削除してから、移行を実行します。\r\n"
                        + "元には戻せません。よろしいですか？";
                    icon = MessageBoxIcon.Warning;
                }

                if (SMsgBox.Show(this, msg, this.Text, MessageBoxButtons.YesNo, icon) != DialogResult.Yes)
                {
                    return;
                }
            }

            AppExcelImportKaiin imp = new AppExcelImportKaiin();

            imp.CheckOnly = checkonly;
            imp.ClearAll = chkClearKaiin.Checked;
            //¶ 2026/12/02 CC 開設主体・病床・併設は医療機関の移行で入るため、会員の行からの補完はしない
            imp.FillIryoKikan = false;
            imp.KaiinTextPath = getPath(iFileKaiinText);
            imp.YomikaePath = getPath(iFileKaiinYomikae);
            imp.Execute(getPath(iFileKaiinExcel));

            LogTable log = new LogTable();
            appendLog(log, "会員", imp.Log);

            showLog(log, (checkonly == true) ? "会員の突合結果" : "会員の移行結果");
        }

        #endregion

        #region 参加医会・支払方法

        /// <summary>
        /// 参加医会・支払方法の突合
        /// </summary>
        private void BtnSankaIkaiCheck_Click(object sender, EventArgs e)
        {
            runSankaIkai(true);
        }

        /// <summary>
        /// 参加医会・支払方法の移行
        /// </summary>
        private void BtnSankaIkaiExec_Click(object sender, EventArgs e)
        {
            runSankaIkai(false);
        }

        /// <summary>
        /// 参加医会・支払方法の突合／移行を実行します。
        /// </summary>
        /// <param name="checkonly">突合のみ（DBを更新しない）：true</param>
        void runSankaIkai(bool checkonly)
        {
            savePaths();

            //¶ 2026/12/02 CC 会費はExcel、会費ごとの支払方法はCSVにしかないため、両方を必須にする
            if (checkRequiredFiles(iFileSankaIkai, iFileShiharai) == false)
            {
                return;
            }

            if (checkonly == false)
            {
                string msg = "参加医会・支払方法の移行を実行します。\r\n"
                    + "参加医会のExcelにある会員の会費（医師会会費・医会会費）を、Excelの内容に入れ替えます。よろしいですか？";

                if (SMsgBox.Show(this, msg, this.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }
            }

            AppExcelImportSankaIkai imp = new AppExcelImportSankaIkai();

            imp.CheckOnly = checkonly;
            imp.ShiharaiPath = getPath(iFileShiharai);
            imp.Execute(getPath(iFileSankaIkai));

            LogTable log = new LogTable();
            appendLog(log, "参加医会・支払方法", imp.Log);

            showLog(log, (checkonly == true) ? "参加医会・支払方法の突合結果" : "参加医会・支払方法の移行結果");
        }

        #endregion

        #region ログ

        /// <summary>
        /// 取込クラスのログを、画面表示用のログへ追加します。
        /// </summary>
        /// <param name="log">追加先</param>
        /// <param name="title">見出し</param>
        /// <param name="src">取込クラスのログ</param>
        void appendLog(LogTable log, string title, LogTable src)
        {
            log.Apend(LogTable.eStatus.None, $"■ {title}");

            foreach (DataRow row in src.GetTable().Rows)
            {
                log.Apend((LogTable.eStatus)Cast.Int(row[LogTable.F_Type]), Cast.String(row[LogTable.F_Message]));
            }
        }

        /// <summary>
        /// 結果のログを表示します。
        /// </summary>
        /// <param name="log">ログ</param>
        /// <param name="title">タイトル</param>
        void showLog(LogTable log, string title)
        {
            using (FormLogView2 frm = new FormLogView2())
            {
                frm.LogType = FormLogView2.eLogType.Result;
                frm.Table = log.GetTable();
                frm.TitleText = title;
                frm.SelectedYM = DateTime.Now;
                frm.ShowDialog();
            }
        }

        #endregion

        /// <summary>
        /// 閉じる
        /// </summary>
        private void BtnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
