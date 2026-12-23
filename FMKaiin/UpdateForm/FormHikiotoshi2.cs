using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Windows.Forms;
using ComponentSUI;
using ComponentDB;
using ComponentDebug;
using ComponentIO;

namespace App
{
    /// <summary>
    /// 引落データの一覧画面。<see cref="FormHikiotoshi"/> と同じ内容を、S 系の部品（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。処理月度は <see cref="SDateBox"/>、一覧は <see cref="SGridDB"/>、
    /// 合計は、無効にした <see cref="SNumberBox"/>（表示するだけ）を使う。
    /// 引落データの作成・個別再作成の処理は、元の画面と同じ。編集は、S 系の画面（<see cref="FormHikiotoshi2_DlgEntry"/>）を開く。
    /// </remarks>
    public partial class FormHikiotoshi2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        // 引落データ
        DBView dvHiki;
        DBView dvGrid;

        SGridDB sgrid;

        /// <summary>グリッドに、データを結び付けたか（最初の読み込みで結び付け、その後は差し替える）</summary>
        bool gridBound = false;

        const string F_Hiki_CostTotal = "F_Hiki_CostTotal";

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormHikiotoshi2()
        {
            InitializeComponent();

            // 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// キー操作
        /// </summary>
        protected override void FormFrame_KeyDown(object sender, KeyEventArgs e)
        {
            //■ ファンクションキーの標準ショートカットの抑止
            e.Handled = base.Patcher_CheckShortcutForKillingWindowsAction(e.KeyCode, e.Alt);

            // 処理が必要かどうかチェック。
            if (base.CheckEnabledFormKeyPreview(e.KeyCode) == true)
            {
                return;
            }
            if (this.ActiveControl == null)
            {
                return;
            }

            switch (e.KeyCode)
            {
                case Keys.Enter:
                    if (this.ActiveControl == grid)
                    {
                        showEdit();
                    }
                    break;
            }
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            dvHiki = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_hikiotoshi));

            // 初期値はシステム日付（当月）
            DateTime dt = DateTime.Now;
            iDateYM.Value = new DateTime(dt.Year, dt.Month, 1);

            sgrid = new SGridDB(grid, this);
            sgrid.Add(new SGridDBNumber(t_kaiin.FCD_Kaiin, "会員コード", 120));
            sgrid.Add(new SGridDBText(t_kaiin.FKaiin_Name, "氏名", 200));
            sgrid.Add(new SGridDBCurrency(F_Hiki_CostTotal, "引落金額", 0.0f));

            // 読み込んで、グリッドに結び付ける
            dataLoad();

            // イベントの登録
            iDateYM.ValueChanged += iDateYM_ValueChanged;
            grid.MouseDoubleClick += grid_MouseDoubleClick;

            base.FormFrame_Shown(sender, e);
        }

        private void grid_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (dvGrid.Count > 0)
            {
                showEdit();
            }
        }

        /// <summary>
        /// 処理月度を確定したとき（Enter・フォーカスの移動・カレンダーでの選択）に、その月度のデータを読み込む
        /// </summary>
        private void iDateYM_ValueChanged(object sender, EventArgs e)
        {
            dataLoad();
        }

        /// <summary>
        /// 引落データ（個人合算分）のロード
        /// </summary>
        void dataLoad()
        {
            DateTime ym;
            if (iDateYM.Value == null)
            {
                ym = new DateTime(1900, 1, 1);
            }
            else
            {
                ym = iDateYM.Value.Value;
            }

            FormBg_Progress prog = new FormBg_Progress();
            prog.TitleText = "しばらくお待ちください。";
            prog.LabelText = "データを取得しています。";
            prog.DoWorkEvent += prog_DoWorkEvent;
            prog.Args = new object[] { ym };
            prog.ShowDialog();
            prog.Dispose();

            // 読み込むたびに、新しいビューになる。最初は列と一緒に結び付け、その後はデータだけを差し替える
            if (gridBound == false)
            {
                sgrid.EndAdd(dvGrid);
                gridBound = true;
            }
            else
            {
                sgrid.SetView(dvGrid);
            }

            iTotalCount.Value = dvGrid.Count;

            decimal cost = 0;
            for (int i = 0; i < dvGrid.Count; i++)
            {
                cost += Cast.Decimal(dvGrid[i][F_Hiki_CostTotal]);
            }
            iTotalCost.Value = cost;

            DBView dv = new DBView(dvHiki);
            dv.RowFilterQuery($"{t_hikiotoshi.FHiki_DateYM} = #{ym}#");
            dv.SortQuery($"{t_hikiotoshi.FLastUpdate} DESC");

            string lblupdate = "";
            string lbluser = "";
            if (dv.Count > 0)
            {
                t_hikiotoshi xrow = new t_hikiotoshi(dv[0]);
                Tanto tnt = AppGlobal.Tantos.Get(xrow.LastUpdateUser);
                lblupdate = $"最終更新：{xrow.LastUpdate.ToString("yyyy/MM/dd HH:mm")}"; //¶ 2026/12/05 CC 時刻を 24 時間制にした（hh は 12 時間制で、午前・午後の区別が付かなかった）
                if (tnt != null)
                {
                    lbluser = $"{tnt.Name}";
                }
            }
            lblCreateDate.Text = lblupdate;
            lblUpdateUser.Text = lbluser;

            // 編集ボタンの使用可否
            funcKeys.SetEnabled(FuncHikiotoshi.Edit.Key, dvGrid.Count > 0);
            funcKeys.SetEnabled(FuncHikiotoshi.ReMake.Key, dvGrid.Count > 0);
        }

        private void prog_DoWorkEvent(object sender, DoWorkEventArgs e)
        {
            FormBg_Progress prog = (FormBg_Progress)sender;
            DateTime ym = Cast.DateTime(prog.Args[0]);

            // 集計結果のクエリ
            string sql = $"SELECT " +
                 $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FID_Kaiin}, " +
                 $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM}, " +
                 $"Sum({TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_Cost}) AS {F_Hiki_CostTotal}, " +
                 $"{TableProp.t_kaiin}.{t_kaiin.FCD_Kaiin}, " +
                 $"{TableProp.t_kaiin}.{t_kaiin.FKaiin_Name} " +
                 $"FROM {TableProp.t_hikiotoshi} " +
                 $"LEFT JOIN {TableProp.t_kaiin} ON {TableProp.t_hikiotoshi}.{t_hikiotoshi.FID_Kaiin} = {TableProp.t_kaiin}.{t_kaiin.FID_Kaiin} " +
                 $"GROUP BY " +
                 $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FID_Kaiin}, " +
                 $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM}, " +
                 $"{TableProp.t_kaiin}.{t_kaiin.FCD_Kaiin}, " +
                 $"{TableProp.t_kaiin}.{t_kaiin.FKaiin_Name} " +
                 $"HAVING ((({TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM}) = #{ym}#)) " +
                 $"ORDER BY " +
                 $"{TableProp.t_kaiin}.{t_kaiin.FCD_Kaiin}, " +
                 $"{TableProp.t_kaiin}.{t_kaiin.FKaiin_Name}";

            DataTable dt = AppGlobal.DB.FillQuery(sql);

            dvGrid = new DBView(dt, this.BindingContext);
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncHikiotoshi.Functions);

            funcKeys.On(FuncHikiotoshi.Exec, doExec);
            funcKeys.On(FuncHikiotoshi.ReMake, reMake);
            funcKeys.On(FuncHikiotoshi.Edit, showEdit);
            funcKeys.On(FuncHikiotoshi.Close, formClose);
        }

        /// <summary>
        /// 個別再作成（選んでいる会員の引落データだけを、作り直す）
        /// </summary>
        void reMake()
        {
            if (dvGrid.Count > 0)
            {
                t_kaiin xrow = new t_kaiin(dvGrid.CurrentRow);
                string name = $"{xrow.CD_Kaiin}：{xrow.Kaiin_Name}";

                //¶ 2026/12/23 CC 作り直しても行が 1 つもできない会員は、再作成しない（行も消さない）。
                //¶ 2026/12/23 CC 退会した会員でも、退会月までの月度と、調整金額のある月度は作るようになったので、「退会しているため再作成できません」で止めるのをやめた。
                //¶ 2026/12/23 CC 行ができないのに作り直すと、行が消えるだけで「再作成しました」と表示される。引落から外したいときは、編集の画面で行を消す
                Kaiin target = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);
                if (target == null || iDateYM.Value == null || hasCreateTarget(target, iDateYM.Value.Value) == false)
                {
                    AppMsgBox.Show(this, AppMsgBoxIndex.NotFoundDataExport);
                    return;
                }

                if (AppMsgBox.Show(this, AppMsgBoxIndex.ConfirmRemakeHikiotoshiOnlyOne, name) == DialogResult.Yes)
                {
                    // 既存のデータは消す
                    //¶ 2026/12/04 CC 消すのは、選んでいる月度の行だけにした（会員だけで絞っていて、その会員のほかの月度の行まで消えていた）
                    DBView dv = new DBView(dvHiki);
                    dv.RowFilterQuery($"{t_hikiotoshi.FID_Kaiin} = {xrow.ID_Kaiin} AND {t_hikiotoshi.FHiki_DateYM} = #{iDateYM.Value}#");
                    for (; dv.Count > 0;)
                    {
                        dv.Delete();
                    }

                    if (createData(xrow.ID_Kaiin) == true)
                    {
                        // 現在の位置
                        int frow = grid.FirstRow;
                        int crow = grid.Row;

                        // データのロード
                        dataLoad();

                        // 元のグリッド位置へ
                        grid.FirstRow = frow;
                        grid.Row = crow;

                        AppMsgBox.Show(this, AppMsgBoxIndex.RemakeHikiotoshiData, name);
                    }
                    else
                    {
                        AppMsgBox.Show(this, AppMsgBoxIndex.FailedHikiotoshiData);
                    }
                }
            }
        }

        /// <summary>
        /// 編集（選んでいる会員の引落データの編集画面を開く）
        /// </summary>
        void showEdit()
        {
            if (dvGrid.Count > 0)
            {
                t_kaiin xrow = new t_kaiin(dvGrid.CurrentRow);

                FormHikiotoshi2_DlgEntry frm = new FormHikiotoshi2_DlgEntry();
                frm.SelectYM = iDateYM.Value.Value;
                frm.SelectKaiin = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);
                frm.ShowDialog();
                if (frm.FormCloseReason == FormCloseReason.Save)
                {
                    // 現在の位置
                    int frow = grid.FirstRow;
                    int crow = grid.Row;

                    // データのロード
                    dataLoad();

                    // 元のグリッド位置へ
                    grid.FirstRow = frow;
                    grid.Row = crow;
                }
            }
        }

        /// <summary>
        /// 作成実行（処理月度の引落データを作る。すでにあれば、確認してから作り直す）
        /// </summary>
        void doExec()
        {
            if (iDateYM.Value == null)
            {
                iDateYM.Select();
                appToolTip.Show(iDateYM, AppToolTipIndex.CannotUseBlank);
            }
            else
            {
                //¶ 2026/12/04 CC 作成後のメッセージ（CreateHikiotoshiData）は、文言の側に「度」があるので、「度」を付けない年月を渡す（「12月度度」と表示されていた）
                string ym = AppSDate.GetYearMonth(iDateYM.Value.Value);
                string date = ym + "度";

                if (dvGrid.Count == 0)
                {
                    if (AppMsgBox.Show(this, AppMsgBoxIndex.ConfirmCreateHikiotoshi, date) == DialogResult.Yes)
                    {
                        if (createData() == true)
                        {
                            dataLoad();
                            showCreated(ym);
                        }
                        else
                        {
                            AppMsgBox.Show(this, AppMsgBoxIndex.FailedHikiotoshiData);
                        }
                    }
                }
                else
                {
                    if (AppMsgBox.Show(this, AppMsgBoxIndex.ConfirmRemakeHikiotoshi, date) == DialogResult.Yes &&
                        AppMsgBox.Show(this, AppMsgBoxIndex.ConfirmRemakeHikiotoshi2) == DialogResult.Yes)
                    {
                        // 既存のデータは消す
                        DBView dv = new DBView(dvHiki);
                        dv.RowFilterQuery($"{t_hikiotoshi.FHiki_DateYM} = #{iDateYM.Value}#");
                        for (; dv.Count > 0;)
                        {
                            dv.Delete();
                        }

                        if (createData() == true)
                        {
                            dataLoad();
                            showCreated(ym);
                        }
                        else
                        {
                            AppMsgBox.Show(this, AppMsgBoxIndex.FailedHikiotoshiData);
                        }
                    }
                }
            }
        }

        //¶ 2026/12/04 CC ここから 作成後のメッセージ
        /// <summary>
        /// 作成が終わったことを知らせる。対象の会員がいなくて 1 行もできなかったときは、「作成しました」ではなく、対象が無いことを知らせる
        /// </summary>
        /// <param name="ym">「令和08年12月」の形の年月（「度」は付けない）</param>
        void showCreated(string ym)
        {
            if (dvGrid.Count == 0)
            {
                AppMsgBox.Show(this, AppMsgBoxIndex.NotFoundDataExport);
            }
            else
            {
                AppMsgBox.Show(this, AppMsgBoxIndex.CreateHikiotoshiData, ym);
            }
        }
        //¶ 2026/12/04 CC ここまで

        //¶ 2026/12/04 CC 引落データの保存ができたかどうか（進行状況の画面の裏で動く prog_create が入れる）
        bool createSaved = false;

        bool createData(object kaiin_id = null)
        {
            bool ret = true;
            try
            {
                FormBg_Progress prog = new FormBg_Progress();
                //¶ 2026/12/04 CC タイトルとラベルを指定した（指定が無く、ラベルが空で表示されていた）
                prog.TitleText = "しばらくお待ちください。";
                prog.LabelText = "引落データを作成しています。";
                prog.DoWorkEvent += prog_create;
                prog.Arg = kaiin_id;
                createSaved = false;
                prog.ShowDialog();
                prog.Dispose();

                //¶ 2026/12/04 CC 保存に失敗したら（取り消し済み）、失敗として返す。以前は、保存の結果を見ていなかった
                ret = createSaved;
            }
            catch (Exception ex)
            {
                ErrLog.WriteException(ex);
                ret = false;
            }
            return ret;
        }

        //¶ 2026/12/23 CC ここから 作成の対象の決め方
        /// <summary>
        /// 指定した月度に、会員の会費設定から引落データの行を作るかを返す。
        /// 在籍区分が退会以外の会員は、作る。退会した会員は、退会年月日の月までは作り（退会月を含む）、その後の月度は作らない。
        /// 在籍区分が退会で、退会年月日が空の会員は、作らない。
        /// </summary>
        /// <remarks>
        /// 予定の帳票（年間会費徴収予定表・年会費内訳書・年間会費徴収書類の予定通知書）の「退会月まで出す」と同じ規則。
        /// 調整金額の行は、この判定に関係なく作る（<see cref="hasCreateTarget"/>、<see cref="prog_create"/>）。
        /// </remarks>
        bool isKaihiTarget(Kaiin ka, DateTime ym)
        {
            if (ka.XRow.Kaiin_TypeZaiseki != eTypeZaiseki.Taikai)
            {
                return true;
            }

            DateTime? taikai = ka.XRow.Kaiin_DateTaikai_Null;
            if (taikai == null)
            {
                return false;
            }

            return AppSDate.ParseDateFirstDay(ym) <= AppSDate.ParseDateFirstDay(taikai.Value);
        }

        /// <summary>
        /// 指定した月度に、会員の引落データの行が 1 つでもできるかを返す（会費設定の行か、調整金額の行）。
        /// </summary>
        bool hasCreateTarget(Kaiin ka, DateTime ym)
        {
            if (isKaihiTarget(ka, ym) == true && ka.Kaihis.Count > 0)
            {
                return true;
            }

            return ka.Choseis.ContainsKey(ym) && ka.Choseis[ym].Count > 0;
        }
        //¶ 2026/12/23 CC ここまで

        /// <summary>
        /// 引落データの生成
        /// </summary>
        private void prog_create(object sender, DoWorkEventArgs e)
        {
            FormBg_Progress prog = (FormBg_Progress)sender;

            //¶ 2026/12/04 CC 進み具合は、会員ごとの作成が終わったら 5％、DB への保存で 5 ～ 100％ にする。
            //¶ 2026/12/04 CC 時間のほとんどは保存（実測: 作成 0.03 秒、保存 2 ～ 3 秒）。
            //¶ 2026/12/04 CC 以前は、最初に 20％ → 100％ と進めていたので、バーがすぐ右端まで届き、保存の間は止まって見えた
            //¶ 2026/12/23 CC 退会した会員も、ここでは外さない（以前は、在籍区分が退会の会員を丸ごと外していた）。
            //¶ 2026/12/23 CC 会費設定の行を作るかは、会員ごとに退会年月日と月度で決める（isKaihiTarget）。調整金額の行は、在籍区分に関係なく作る
            DBView dv_kai = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
            dv_kai.SortQuery($"{t_kaiin.FCD_Kaiin}");

            int lastPerc = 0;

            // 新規ID
            int id = AppDbID.GetNewID(dvHiki, t_hikiotoshi.FID_Hikiotoshi);
            DateTime ym = iDateYM.Value.Value;
            // 会員IDが指定されていれば数値が入る
            int kaiin_id = Cast.Int(prog.Arg);

            for (int i = 0; i < dv_kai.Count; i++)
            {
                t_kaiin xrow = new t_kaiin(dv_kai[i]);

                // 会員情報から所属会費を取得
                Kaiin ka = null;

                // 会員指定がない、または指定された会員であればデータを作成する
                if (kaiin_id == 0 || kaiin_id == xrow.ID_Kaiin)
                {
                    ka = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);
                }

                if (ka != null)
                {
                    //¶ 2026/12/23 CC 会費設定から作った行（キーは会費ID）。下の「調整金額」で、同じ会費の行を上書きするために覚えておく
                    Dictionary<int, t_hikiotoshi> kaihiRows = new Dictionary<int, t_hikiotoshi>();

                    //¶ 2026/12/23 CC 退会した会員は、退会月より後の月度では、会費設定の行を作らない（調整金額の行だけになる）
                    bool kaihiTarget = isKaihiTarget(ka, ym);

                    foreach (Kaihi k in ka.Kaihis)
                    {
                        if (kaihiTarget == false)
                        {
                            break;
                        }

                        t_hikiotoshi nrow = new t_hikiotoshi(dvHiki.NewRow());
                        nrow.ID_Hikiotoshi = id++;
                        nrow.ID_Kaihi = k.ID;
                        nrow.ID_Kaiin = ka.ID;
                        nrow.Hiki_DateYM = ym;
                        nrow.Hiki_Cost_Null = k.GetCost(ym);
                        nrow.Hiki_Shiharai = ka.GetShiharai(k);
                        nrow.LastUpdateUser = AppGlobal.LoginUser.ID;
                        dvHiki.Add(nrow.Row);

                        if (kaihiRows.ContainsKey(k.ID) == false)
                        {
                            kaihiRows.Add(k.ID, nrow);
                        }
                    }

                    // 調整金額
                    if (ka.Choseis.ContainsKey(ym))
                    {
                        foreach (var crow in ka.Choseis[ym])
                        {
                            //¶ 2026/12/23 CC 同じ会費の行（会費設定から作った行）があれば、行を足さずに、その行の金額と支払方法を調整金額のものに書き換える（調整金額を優先）。
                            //¶ 2026/12/23 CC 行の位置は会費設定のままになる（調整金額の行だけを作ると、編集画面でその会費が一番下に並んだ）。
                            //¶ 2026/12/23 CC 書き換えるのは 1 回だけ。同じ会費の調整金額が 2 件以上あるときと、会費設定にない会費の調整金額は、今までどおり下に行を足す
                            if (kaihiRows.ContainsKey(crow.ID_Kaihi) == true)
                            {
                                t_hikiotoshi krow = kaihiRows[crow.ID_Kaihi];
                                krow.Hiki_Cost_Null = crow.KCS_Cost_Null;
                                krow.Hiki_Shiharai = crow.KCS_Shiharai;
                                kaihiRows.Remove(crow.ID_Kaihi);
                                continue;
                            }

                            t_hikiotoshi nrow = new t_hikiotoshi(dvHiki.NewRow());
                            nrow.ID_Hikiotoshi = id++;
                            nrow.ID_Kaihi = crow.ID_Kaihi;
                            nrow.ID_Kaiin = ka.ID;
                            nrow.Hiki_DateYM = ym;
                            nrow.Hiki_Cost_Null = crow.KCS_Cost_Null;
                            nrow.Hiki_Shiharai = crow.KCS_Shiharai;
                            nrow.LastUpdateUser = AppGlobal.LoginUser.ID;
                            dvHiki.Add(nrow.Row);
                        }
                    }
                }

            }

            prog.SetProgress(5);

            //¶ 2026/12/04 CC 保存は、1 つのトランザクションにまとめる（実測で約半分の時間になる。途中で失敗したら、削除も作成も取り消す）。
            //¶ 2026/12/04 CC 保存した行数に応じてバーを進める（％が変わったときだけ画面へ伝える）
            createSaved = AppGlobal.DB.UpdateTableInTransaction(TableProp.t_hikiotoshi, delegate (int done, int total)
            {
                int perc = (total > 0) ? 5 + 95 * done / total : 100;
                if (perc != lastPerc)
                {
                    lastPerc = perc;
                    prog.SetProgress(perc);
                }
            });

            prog.SetProgress(100);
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
