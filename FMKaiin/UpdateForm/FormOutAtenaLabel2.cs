using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ComponentSUI;
using ComponentDB;
using ComponentIO;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// 宛名ラベルの画面。左で条件を指定し、右の対象一覧で出力する宛先を確かめてから、印刷プレビューまたは CSV 出力する。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。一覧は <see cref="SGridDB"/> を使う。
    /// 条件を変えると、一覧をその場で作り直す。一覧で外した出力チェックは、画面を閉じるまで覚えている（保存はしない）。
    /// 会員区分のチェックと参加医会の行は、区分・会費属性の一覧から作るので、Designer.cs には無い。
    /// 帳票は、新しい帳票エンジンの版（<see cref="ReportFlexAtenaLabel2"/>。元の画面が使う C1 の版は <see cref="ReportFlexAtenaLabel"/>）を使う。
    /// </remarks>
    public partial class FormOutAtenaLabel2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        //¶ 2026/12/11 CC 一覧の項目名
        const string F_Idx = "F_Idx";       // rows の中での番号
        const string F_Out = "F_Out";       // 出力チェック（CheckMark か空）
        const string F_Ikai = "F_Ikai";
        const string F_Code = "F_Code";
        const string F_Name = "F_Name";
        const string F_Kbn = "F_Kbn";
        const string F_Dup = "F_Dup";       // 重複の表示（例: 1/3）
        const string F_DupNo = "F_DupNo";   // 同じ会員の中での番号（1 から）
        const string F_Dest = "F_Dest";
        const string F_Irk = "F_Irk";
        const string F_Post = "F_Post";
        const string F_Addr = "F_Addr";

        /// <summary>出力チェックのある行の、出力の列に表示する文字</summary>
        const string CheckMark = "✓";

        //¶ 2026/12/11 CC 一覧の列の番号（sgrid に登録する順）
        const int ColOut = 0;
        const int ColIkai = 1;
        //¶ 2026/12/14 CC 重複は、横にスクロールしなくても見えるよう、参加医会のすぐ右に置く
        const int ColDup = 2;
        const int ColCode = 3;
        const int ColName = 4;
        const int ColKbn = 5;
        const int ColDest = 6;
        const int ColIrk = 7;
        const int ColPost = 8;
        const int ColAddr = 9;

        //¶ 2026/12/14 CC 一覧の列の幅（96 DPI 基準）。合計が一覧の幅を超える分は、横にスクロールして見る（郵便番号と住所）
        static readonly int[] ColWidths = { 44, 170, 50, 96, 140, 120, 50, 240, 96, 480 };

        /// <summary>会員区分のチェック1つ分の幅と、行の間隔</summary>
        const int KbnColWidth = 136;
        const int KbnRowPitch = 26;
        /// <summary>参加医会の1行の間隔</summary>
        const int IkaiRowPitch = 26;

        /// <summary>
        /// 参加医会の1行（名称、出力のチェック、除くのチェック）
        /// </summary>
        class IkaiItem
        {
            /// <summary>会費属性</summary>
            public int Zokusei;
            /// <summary>この医会の行を出力する</summary>
            public SCheckBox ChkOut;
            /// <summary>この医会に所属する会員を除く</summary>
            public SCheckBox ChkExcept;
        }

        List<IkaiItem> ikaiItems = new List<IkaiItem>();
        //¶ 2026/12/11 CC 会員区分のチェックと、区分の値の対応
        Dictionary<SCheckBox, int> kbnChks = new Dictionary<SCheckBox, int>();

        /// <summary>条件に合う宛先（一覧の絞り込みをする前のもの）</summary>
        List<ReportFlexAtenaLabel2.Row> rows = new List<ReportFlexAtenaLabel2.Row>();
        /// <summary>出力チェックを外した行のキー</summary>
        HashSet<string> offKeys = new HashSet<string>();

        SGridDB sgrid;
        DBView dvGrid;

        /// <summary>true の間は、条件が変わっても一覧を作り直さない（初期化中と、チェックをまとめて切り替えている間）</summary>
        bool loading = true;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormOutAtenaLabel2()
        {
            InitializeComponent();

            //¶ 2026/12/03 CC 印字開始位置と繰返し枚数の範囲（元の画面と同じ。行は 1～6、列は 1～2、枚数は 1～99）と、初期値
            setNumberRange(numRow, 1, 6);
            setNumberRange(numCol, 1, 2);
            setNumberRange(numCopy, 1, 99);

            //¶ 2026/12/14 CC 用紙の選択肢。並びは ReportFlexAtenaLabel2.ePaper の順（選んだ位置が、そのまま用紙の種類になる）。初期値は12面
            foreach (ReportFlexAtenaLabel2.Paper paper in ReportFlexAtenaLabel2.Papers)
            {
                cmbPaper.AddItem(paper.Name, (int)paper.Type);
            }
            cmbPaper.SelectedIndex = 0;

            //¶ 2026/12/11 CC チェックは、ここで作る（画面を表示する前に作っておくと、表示倍率に合わせた拡大が、ほかのコントロールと同じように働く）
            createKbnCheckBoxes();
            createIkaiRows();

            //¶ 2026/12/03 CC 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// 数値の入力欄に、入力できる範囲を設定して、最小の値を入れる
        /// </summary>
        void setNumberRange(SNumberBox num, int min, int max)
        {
            num.MaxValue = max;
            num.MinValue = min;
            num.Value = min;
        }

        /// <summary>
        /// 会員区分のチェックボックスを、区分の番号順に2列で並べる。初期状態はすべてチェックあり
        /// </summary>
        void createKbnCheckBoxes()
        {
            List<KeyValuePair<int, string>> kbns = enumKbn.DTypeKaiin
                .Where(x => x.Key != (int)eTypeKaiin.None)
                .OrderBy(x => x.Key)
                .ToList();

            pnlKbn.SuspendLayout();
            for (int i = 0; i < kbns.Count; i++)
            {
                SCheckBox chk = new SCheckBox();
                chk.Location = new Point(KbnColWidth * (i % 2), KbnRowPitch * (i / 2));
                chk.Size = new Size(KbnColWidth - 4, 24);
                chk.TabIndex = i;
                chk.Text = kbns[i].Value;
                chk.UseVisualStyleBackColor = false;
                chk.Checked = true;
                pnlKbn.Controls.Add(chk);
                kbnChks.Add(chk, kbns[i].Key);
            }
            pnlKbn.ResumeLayout(false);
        }

        /// <summary>
        /// 参加医会の行を、会費属性の番号順に並べる。
        /// 1行に、医会名のチェックを2つ重ねて置き、宛先に合わせてどちらか1つだけを表示する。
        /// 宛先が参加医会のときは「ラベルを出す医会」（初期状態はすべてチェックあり）、
        /// 宛先が会員のときは「除く医会」（初期状態はすべてチェックなし）
        /// </summary>
        void createIkaiRows()
        {
            List<KeyValuePair<int, string>> ikais = FormOutAtenaLabel2_DlgIkai.GetIkaiList();

            pnlIkaiList.SuspendLayout();
            for (int i = 0; i < ikais.Count; i++)
            {
                int top = 2 + IkaiRowPitch * i;

                IkaiItem item = new IkaiItem();
                item.Zokusei = ikais[i].Key;
                item.ChkOut = createIkaiCheckBox(ikais[i].Value, top, i * 2);
                item.ChkOut.Checked = true;
                item.ChkExcept = createIkaiCheckBox(ikais[i].Value, top, i * 2 + 1);

                pnlIkaiList.Controls.Add(item.ChkOut);
                pnlIkaiList.Controls.Add(item.ChkExcept);
                ikaiItems.Add(item);
            }
            pnlIkaiList.ResumeLayout(false);
        }

        /// <summary>
        /// 参加医会の行に置くチェックボックスを作る
        /// </summary>
        SCheckBox createIkaiCheckBox(string text, int top, int tabIndex)
        {
            SCheckBox chk = new SCheckBox();
            chk.Location = new Point(6, top);
            chk.Size = new Size(356, 24);
            chk.TabIndex = tabIndex;
            chk.Text = text;
            chk.UseVisualStyleBackColor = false;
            return chk;
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            // コンボの作成
            //¶ 2026/12/03 CC 会員コード（選択後は、会員コードを表示する）
            DBView dv_kaiin = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
            AppSTableCombo.SetComboBox_KaiinCode(iKaiinFrom, dv_kaiin);
            AppSTableCombo.SetComboBox_KaiinCode(iKaiinTo, dv_kaiin);

            //¶ 2026/12/03 CC 医療機関コード（選択後は、医療機関コードを表示する）
            DBView dv_iryo = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_iryokikan));
            AppSTableCombo.SetComboBox_IryoKikan(iIryoFrom, dv_iryo);
            AppSTableCombo.SetComboBox_IryoKikan(iIryoTo, dv_iryo);

            //¶ 2026/12/14 CC 検索欄は、検索欄用のルールにする（フォーカスが移ると、日本語入力がひらがなになる。文字数の制限なし。会員一覧の検索欄と同じ）
            AppSControlRule.SetControlByRule(iSearch, AppSControlRule.RuleSearch);

            // 一覧
            dvGrid = new DBView(createTable());
            sgrid = new SGridDB(grid, this);
            sgrid.Add(new SGridDBText(F_Out, "出力", ColWidths[ColOut], SGridDBCellDisp.Center));
            sgrid.Add(new SGridDBText(F_Ikai, "参加医会", ColWidths[ColIkai]));
            sgrid.Add(new SGridDBText(F_Dup, "重複", ColWidths[ColDup], SGridDBCellDisp.Center));
            sgrid.Add(new SGridDBText(F_Code, "会員コード", ColWidths[ColCode], SGridDBCellDisp.Right));
            sgrid.Add(new SGridDBText(F_Name, "会員名", ColWidths[ColName]));
            sgrid.Add(new SGridDBText(F_Kbn, "会員区分", ColWidths[ColKbn]));
            sgrid.Add(new SGridDBText(F_Dest, "宛先", ColWidths[ColDest], SGridDBCellDisp.Center));
            sgrid.Add(new SGridDBText(F_Irk, "所属医療機関", ColWidths[ColIrk]));
            sgrid.Add(new SGridDBText(F_Post, "郵便番号", ColWidths[ColPost]));
            sgrid.Add(new SGridDBText(F_Addr, "住所", ColWidths[ColAddr]));
            sgrid.RowStyle = rowStyle;
            sgrid.EndAdd(dvGrid);
            //¶ 2026/12/14 CC 列を広くして、収まらない分は横スクロールで見る（SGridDB の標準は、横スクロール バーなし）
            //¶ 2026/12/14 CC SDataGrid の横スクロール バーは、列が収まっていても出したままになる（C1 版は、収まらないときだけ出していた）
            grid.HScrollBarVisible = true;

            // 初期値
            //¶ 2026/12/11 CC 退会した会員は出力しない（在籍区分に「退会」は置かない。2026/12/10 の打合せ）
            chkZaiseki.Checked = true;
            chkIdo.Checked = true; //¶ 2026/12/04 CC 異動も、最初からチェックしておく（在籍と同じに扱う。会員情報・会員一覧表の条件と同じ）
            chkTaikaiNozoku.Checked = true;
            //¶ 2026/12/14 CC 宛先の初期値は、参加医会（並びも 参加医会・医療機関・会員 の順にした）
            rdoIkai.Checked = true;
            rdoIkaiAny.Checked = true;

            //■ イベントの登録
            //¶ 2026/12/11 CC ラジオボタンは、外れた側と選ばれた側の両方で変更の通知が来るので、選ばれた側だけで処理する
            foreach (SRadioButton rdo in new SRadioButton[] { rdoKaiin, rdoIkai, rdoIryo })
            {
                rdo.CheckedChanged += (s, ev) => { if (((SRadioButton)s).Checked == true) { changeDest(); rebuild(); } };
            }
            foreach (SRadioButton rdo in new SRadioButton[] { rdoIkaiAny, rdoIkaiAll })
            {
                rdo.CheckedChanged += (s, ev) => { if (((SRadioButton)s).Checked == true) { rebuild(); } };
            }
            foreach (STableComboBox cmb in new STableComboBox[] { iKaiinFrom, iKaiinTo, iIryoFrom, iIryoTo })
            {
                cmb.SelectedValueChanged += (s, ev) => rebuild();
            }
            List<SCheckBox> jokenChks = new List<SCheckBox>() { chkZaiseki, chkIdo, chkAllShisetsu, chkTaikaiNozoku };
            jokenChks.AddRange(kbnChks.Keys);
            jokenChks.AddRange(ikaiItems.Select(x => x.ChkOut));
            jokenChks.AddRange(ikaiItems.Select(x => x.ChkExcept));
            foreach (SCheckBox chk in jokenChks)
            {
                chk.CheckedChanged += (s, ev) => rebuild();
            }
            btnIkaiAll.Click += (s, ev) => setIkaiOut(true);
            btnIkaiClear.Click += (s, ev) => { if (rdoIkai.Checked == true) { setIkaiOut(false); } else { clearIkaiExcept(); } };

            // 印刷の設定（件数とページ数の表示だけが変わる）
            cmbPaper.SelectedIndexChanged += (s, ev) => changePaper();
            numRow.ValueChanged += (s, ev) => showCount();
            numCol.ValueChanged += (s, ev) => showCount();
            numCopy.ValueChanged += (s, ev) => showCount();

            // 一覧の絞り込み
            iSearch.TextChanged += (s, ev) => showRows();
            chkFDup.CheckedChanged += (s, ev) => showRows();
            chkFJitaku.CheckedChanged += (s, ev) => showRows();
            chkFOff.CheckedChanged += (s, ev) => showRows();
            btnSearchClear.Click += (s, ev) => clearSearch();
            //¶ 2026/12/14 CC 出力チェックをまとめて切り替えるボタンは、一覧のすぐ上に置く（ファンクションキーでは、どこに効くのかが分かりにくかった）
            btnOutOn.Click += (s, ev) => setShownOut(true);
            btnOutOff.Click += (s, ev) => setShownOut(false);
            btnDupOff.Click += (s, ev) => setDupOff();

            // 一覧の出力チェック
            grid.MouseDown += Grid_MouseDown;
            grid.KeyDown += Grid_KeyDown;
            grid.KeyPress += Grid_KeyPress;

            loading = false;
            changeDest();
            rebuild();

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// 一覧に表示する表を作る（行は空）
        /// </summary>
        DataTable createTable()
        {
            DataTable tbl = new DataTable();
            tbl.Columns.Add(F_Idx, typeof(int));
            tbl.Columns.Add(F_DupNo, typeof(int));
            foreach (string f in new string[] { F_Out, F_Ikai, F_Code, F_Name, F_Kbn, F_Dup, F_Dest, F_Irk, F_Post, F_Addr })
            {
                tbl.Columns.Add(f, typeof(string));
            }
            return tbl;
        }

        /// <summary>
        /// 選んでいる宛先
        /// </summary>
        ReportFlexAtenaLabel2.eDest getDest()
        {
            if (rdoIryo.Checked == true)
            {
                return ReportFlexAtenaLabel2.eDest.IryoKikan;
            }
            if (rdoIkai.Checked == true)
            {
                return ReportFlexAtenaLabel2.eDest.Ikai;
            }
            return ReportFlexAtenaLabel2.eDest.Kaiin;
        }

        /// <summary>
        /// 宛先の切り替え
        /// </summary>
        void changeDest()
        {
            //¶ 2026/12/03 CC 画面の大きさは変えない。会員と医療機関の条件は同じ位置で入れ替える
            //¶ 2026/12/14 CC 参加医会のチェックは、宛先ごとに1列だけにする。
            //¶ 2026/12/14 CC 参加医会のときは「ラベルを出す医会」、会員（1人1枚）のときは「除く医会」。参加医会のときの「除く」はやめた
            bool isIryo = (rdoIryo.Checked == true);
            bool isIkai = (rdoIkai.Checked == true);
            pnlKaiin.Visible = (isIryo == false);
            pnlIryo.Visible = isIryo;

            //¶ 2026/12/14 CC 宛先が会員のときの「除く医会」は、一旦非表示にする（分かりづらいため。同じことは宛先＝参加医会でできる）。
            //¶ 2026/12/14 CC 医会の欄は、宛先が参加医会のときだけ表示する。戻すときは、下の5つを (isIryo == false) に、ChkExcept の表示を (isIkai == false) に戻し、createJoken の「除く医会」も戻す
            lblIkai.Visible = isIkai;
            pnlIkaiList.Visible = isIkai;
            lblIkaiInfo.Visible = isIkai;
            lblIkaiHead.Visible = isIkai;
            pnlIkaiMode.Visible = isIkai;
            btnIkaiAll.Visible = isIkai;
            btnIkaiClear.Visible = isIkai;
            foreach (IkaiItem item in ikaiItems)
            {
                item.ChkOut.Visible = isIkai;
                item.ChkExcept.Visible = false; //¶ 2026/12/14 CC 一旦非表示
            }
            if (isIkai == true)
            {
                lblIkai.Text = "参加医会";
                lblIkaiHead.Text = "チェックした医会ごとに、会員のラベルを出す";
                btnIkaiClear.Text = "医会を全て解除";
            }
            else
            {
                lblIkai.Text = "除く医会";
                lblIkaiHead.Text = "チェックした医会の会員は、出さない";
                btnIkaiClear.Text = "チェックを外す";
            }

            chkFDup.Visible = isIkai;
            btnDupOff.Visible = isIkai;
            chkFJitaku.Visible = (isIryo == false);

            // 一覧の列
            bool[] visibles = new bool[ColWidths.Length];
            for (int i = 0; i < visibles.Length; i++)
            {
                visibles[i] = true;
            }
            visibles[ColIkai] = isIkai;
            visibles[ColDup] = isIkai;
            visibles[ColName] = (isIryo == false);
            visibles[ColKbn] = (isIryo == false);
            visibles[ColDest] = (isIryo == false);

            for (int i = 0; i < visibles.Length; i++)
            {
                grid.Columns[i].Visible = visibles[i];
                //¶ 2026/12/11 CC 表示しない列は幅を 1 にする（宛先を切り替えたときに、元の幅へ戻す）
                if (ColWidths[i] > 0)
                {
                    sgrid.Columns[i].Width = (visibles[i] == true) ? ColWidths[i] : 1;
                }
            }
            grid.Columns[ColCode].Caption = (isIryo == true) ? "医療機関コード" : "会員コード";
            grid.Columns[ColIrk].Caption = (isIryo == true) ? "医療機関名" : "所属医療機関";
            if (isIryo == true)
            {
                sgrid.Columns[ColCode].Width = 110;
                sgrid.Columns[ColIrk].Width = 300;
            }
            sgrid.PerformResize();
        }

        /// <summary>
        /// 参加医会の「出力」のチェックを、まとめて切り替える
        /// </summary>
        void setIkaiOut(bool value)
        {
            //¶ 2026/12/11 CC チェック1つごとに一覧を作り直さないよう、切り替えが終わってから1回だけ作り直す
            loading = true;
            foreach (IkaiItem item in ikaiItems)
            {
                item.ChkOut.Checked = value;
            }
            loading = false;
            rebuild();
        }

        /// <summary>
        /// 「除く医会」のチェックを、すべて外す
        /// </summary>
        void clearIkaiExcept()
        {
            loading = true;
            foreach (IkaiItem item in ikaiItems)
            {
                item.ChkExcept.Checked = false;
            }
            loading = false;
            rebuild();
        }

        /// <summary>
        /// 条件に合う宛先を読み直して、一覧に表示する
        /// </summary>
        void rebuild()
        {
            if (loading == true)
            {
                return;
            }

            ReportFlexAtenaLabel2 rep = new ReportFlexAtenaLabel2();
            rows = rep.GetRows(createJoken());

            int cnt_out = ikaiItems.Count(x => x.ChkOut.Checked == true);
            int cnt_except = ikaiItems.Count(x => x.ChkExcept.Checked == true);
            lblIkaiInfo.Text = (rdoIkai.Checked == true) ? $"出す医会 {cnt_out}件" : $"除く医会 {cnt_except}件";

            showRows();
        }

        /// <summary>
        /// 宛先を、絞り込みの条件に合うものだけ一覧に表示する
        /// </summary>
        void showRows()
        {
            if (loading == true)
            {
                return;
            }

            bool isIkai = (rdoIkai.Checked == true);
            bool isIryo = (rdoIryo.Checked == true);
            string search = iSearch.Text.Trim();

            //¶ 2026/12/11 CC 同じ会員が何行あるか（参加医会で発行すると、参加している医会の数だけ行になる）
            Dictionary<string, int> dupCount = new Dictionary<string, int>();
            foreach (ReportFlexAtenaLabel2.Row r in rows)
            {
                int n;
                dupCount.TryGetValue(r.OwnerKey, out n);
                dupCount[r.OwnerKey] = n + 1;
            }

            DataTable tbl = createTable();
            Dictionary<string, int> dupNo = new Dictionary<string, int>();
            for (int i = 0; i < rows.Count; i++)
            {
                ReportFlexAtenaLabel2.Row r = rows[i];
                int cnt = dupCount[r.OwnerKey];
                int no;
                dupNo.TryGetValue(r.OwnerKey, out no);
                no++;
                dupNo[r.OwnerKey] = no;
                //¶ 2026/12/14 CC CSV に出すので、宛先にも持たせる（出力チェックを外した行も数に入る。一覧の表示と同じ）
                r.DupNo = no;
                r.DupCount = cnt;

                bool off = offKeys.Contains(r.Key);
                string code = (r.IsIryoKikan == true) ? r.IryoCode : r.KaiinCode;

                // 絞り込み
                if (isIkai == true && chkFDup.Checked == true && cnt < 2)
                {
                    continue;
                }
                if (isIryo == false && chkFJitaku.Checked == true && r.Dest != ReportFlexAtenaLabel2.DestJitaku)
                {
                    continue;
                }
                if (chkFOff.Checked == true && off == false)
                {
                    continue;
                }
                if (search.Length > 0)
                {
                    string text = $"{code} {r.KaiinName} {r.IryoCode} {r.IryoName} {r.IkaiName}";
                    if (text.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                }

                DataRow nrow = tbl.NewRow();
                nrow[F_Idx] = i;
                nrow[F_DupNo] = no;
                nrow[F_Out] = (off == true) ? "" : CheckMark;
                nrow[F_Ikai] = r.IkaiName;
                nrow[F_Code] = code;
                nrow[F_Name] = r.KaiinName;
                nrow[F_Kbn] = r.KaiinKbn;
                nrow[F_Dup] = (cnt > 1) ? $"{no}/{cnt}" : "";
                nrow[F_Dest] = r.Dest;
                nrow[F_Irk] = r.IryoName;
                nrow[F_Post] = r.Post;
                nrow[F_Addr] = (r.AddB.Length > 0) ? $"{r.AddA}　{r.AddB}" : r.AddA;
                tbl.Rows.Add(nrow);
            }

            dvGrid = new DBView(tbl);
            sgrid.SetView(dvGrid);

            showCount();
        }

        /// <summary>
        /// 用紙を変えたとき。印字開始位置の範囲を用紙の段数と列数に合わせ、1行1列に戻す
        /// </summary>
        void changePaper()
        {
            ReportFlexAtenaLabel2.Paper paper = ReportFlexAtenaLabel2.GetPaper(getPaper());
            setNumberRange(numRow, 1, paper.MaxLine);
            setNumberRange(numCol, 1, paper.MaxCol);
            showCount();
        }

        /// <summary>
        /// 選んでいる用紙の種類を取得する
        /// </summary>
        ReportFlexAtenaLabel2.ePaper getPaper()
        {
            if (cmbPaper.SelectedIndex < 0)
            {
                return ReportFlexAtenaLabel2.ePaper.Label12;
            }
            return (ReportFlexAtenaLabel2.ePaper)cmbPaper.SelectedIndex;
        }

        /// <summary>
        /// 件数とページ数を表示する
        /// </summary>
        void showCount()
        {
            if (loading == true)
            {
                return;
            }

            List<ReportFlexAtenaLabel2.Row> outs = getOutRows();
            ReportFlexAtenaLabel2.Joken joken = createJoken();
            int pages = ReportFlexAtenaLabel2.GetPageCount(joken, outs.Count);

            string text = $"抽出 {rows.Count}行　／　出力 {outs.Count * joken.Copies}枚　／　{pages}ページ";
            if (dvGrid.Count != rows.Count)
            {
                text += $"　（絞り込みで {dvGrid.Count}行を表示中）";
            }
            if (rdoIkai.Checked == true)
            {
                //¶ 2026/12/11 CC 出力する行のうち、同じ会員の2行目以降の数（ラベルが重複する枚数の目安）
                int extra = outs.Count - outs.Select(x => x.OwnerKey).Distinct().Count();
                text += $"　出力のうち同じ会員の2行目以降: {extra}行";
            }
            lblCount.Text = text;
        }

        /// <summary>
        /// 検索クリア。検索欄と絞り込みのチェックを初期状態に戻す（出力チェックと、左側の条件は変えない）
        /// </summary>
        void clearSearch()
        {
            //¶ 2026/12/14 CC 1つ戻すたびに一覧を作り直さないよう、まとめて戻してから1回だけ作り直す
            loading = true;
            iSearch.Text = "";
            chkFDup.Checked = false;
            chkFJitaku.Checked = false;
            chkFOff.Checked = false;
            loading = false;
            showRows();
        }

        /// <summary>
        /// 出力チェックのある宛先を、一覧の並び順で取得する（絞り込みで表示していない行も含む）
        /// </summary>
        List<ReportFlexAtenaLabel2.Row> getOutRows()
        {
            return rows.Where(x => offKeys.Contains(x.Key) == false).ToList();
        }

        /// <summary>
        /// 出力しない行は、文字を灰色にする
        /// </summary>
        void rowStyle(int row, SDataGridStyle style)
        {
            if (row < 0 || row >= dvGrid.Count)
            {
                return;
            }
            if (Cast.String(dvGrid[row][F_Out]).Length == 0)
            {
                style.ForeColor = Color.Gray;
            }
        }

        /// <summary>
        /// 一覧の出力の列を押したら、その行の出力チェックを切り替える
        /// </summary>
        private void Grid_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }
            if (grid.PointAt(e.Location) != SDataGridArea.DataArea)
            {
                return;
            }
            if (grid.ColContaining(e.X) != ColOut)
            {
                return;
            }
            toggleOut(grid.RowContaining(e.Y));
        }

        //¶ 2026/12/14 CC 日本語入力が処理中のキーの、実際の仮想キーコードを取得する
        [System.Runtime.InteropServices.DllImport("imm32.dll")]
        static extern int ImmGetVirtualKey(IntPtr hWnd);

        //¶ 2026/12/14 CC キーが、いま実際に押されているかを取得する（最上位のビットが立っていれば、押されている）
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int vKey);

        //¶ 2026/12/14 CC true:スペースキーの1回の押下を、キーの通知（Grid_KeyDown）で処理した。続いて届く空白の文字（Grid_KeyPress）で、もう一度切り替えないための印
        bool spaceHandled = false;

        //¶ 2026/12/14 CC キー入力を受けているウィンドウを取得する
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern IntPtr GetFocus();

        /// <summary>
        /// 一覧でスペースキーを押したら、指している行の出力チェックを切り替える
        /// </summary>
        private void Grid_KeyDown(object sender, KeyEventArgs e)
        {
            //¶ 2026/12/14 CC 日本語入力がオン（ひらがな）のときは、スペースキーが変換のキー（ProcessKey）として届くので、実際に押されたキーを調べる
            //¶ 2026/12/14 CC （一覧に ImeMode.Disable を設定する方法は、実機で効かなかった）
            //¶ 2026/12/14 CC ImmGetVirtualKey だけでは実機で効かなかったので、スペースキーが実際に押されているか（GetAsyncKeyState）も見る
            spaceHandled = false;
            bool isSpace = (e.KeyCode == Keys.Space);
            if (e.KeyCode == Keys.ProcessKey)
            {
                if (ImmGetVirtualKey(GetFocus()) == (int)Keys.Space || (GetAsyncKeyState((int)Keys.Space) & 0x8000) != 0)
                {
                    isSpace = true;
                }
            }
            if (isSpace == true)
            {
                toggleOut(grid.Row);
                spaceHandled = true;
                e.Handled = true;
            }
        }

        /// <summary>
        /// 一覧に空白の文字が届いたとき。キーの通知（Grid_KeyDown）で切り替えていなければ、ここで切り替える
        /// </summary>
        private void Grid_KeyPress(object sender, KeyPressEventArgs e)
        {
            //¶ 2026/12/14 CC 日本語入力がオンのときは、スペースキーが全角の空白の文字として届くことがある。キーの通知で拾えなかった場合の受け皿
            if (e.KeyChar != ' ' && e.KeyChar != '　')
            {
                return;
            }
            if (spaceHandled == false)
            {
                toggleOut(grid.Row);
            }
            spaceHandled = false;
            e.Handled = true;
        }

        /// <summary>
        /// 一覧の行の出力チェックを切り替える
        /// </summary>
        /// <param name="gridRow">一覧に表示している並びでの行の番号</param>
        void toggleOut(int gridRow)
        {
            if (gridRow < 0 || gridRow >= dvGrid.Count)
            {
                return;
            }

            ReportFlexAtenaLabel2.Row r = rows[Cast.Int(dvGrid[gridRow][F_Idx])];
            bool off = offKeys.Contains(r.Key);
            if (off == true)
            {
                offKeys.Remove(r.Key);
            }
            else
            {
                offKeys.Add(r.Key);
            }
            //¶ 2026/12/11 CC 一覧は作り直さず、その行の表示だけを変える（表示位置を動かさないため）
            dvGrid[gridRow].Row[F_Out] = (off == true) ? CheckMark : "";
            grid.Refresh();

            showCount();
        }

        /// <summary>
        /// 一覧に表示している行の出力チェックを、まとめて切り替える
        /// </summary>
        void setShownOut(bool value)
        {
            for (int i = 0; i < dvGrid.Count; i++)
            {
                string key = rows[Cast.Int(dvGrid[i][F_Idx])].Key;
                if (value == true)
                {
                    offKeys.Remove(key);
                }
                else
                {
                    offKeys.Add(key);
                }
            }
            showRows();
        }

        /// <summary>
        /// 一覧に表示している行のうち、同じ会員の2行目以降の出力チェックを外す
        /// </summary>
        void setDupOff()
        {
            for (int i = 0; i < dvGrid.Count; i++)
            {
                if (Cast.Int(dvGrid[i][F_DupNo]) > 1)
                {
                    offKeys.Add(rows[Cast.Int(dvGrid[i][F_Idx])].Key);
                }
            }
            showRows();
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutAtenaLabel.Functions);

            funcKeys.On(FuncOutAtenaLabel.ExportCSV, exportCsv);
            funcKeys.On(FuncOutAtenaLabel.Preview, preview);
            funcKeys.On(FuncOutAtenaLabel.Close, formClose);
        }

        /// <summary>
        /// 一覧で選んだ行のコードを取得する。選んでいなければ null
        /// </summary>
        /// <param name="cmb">一覧から選ぶ欄</param>
        /// <param name="field">コードの項目名</param>
        int? getCode(STableComboBox cmb, string field)
        {
            DataRow row = cmb.SelectedRow;
            if (row == null || row[field] == DBNull.Value)
            {
                return null;
            }

            int val;
            if (int.TryParse(Cast.String(row[field]).Trim(), out val) == false)
            {
                return null;
            }
            return val;
        }

        /// <summary>
        /// 数値の入力欄の値を取得する。空欄のときは最小の値
        /// </summary>
        int getNumber(SNumberBox num)
        {
            if (num.Value == null)
            {
                return (int)num.MinValue;
            }
            return (int)num.Value.Value;
        }

        /// <summary>
        /// 検証処理
        /// </summary>
        bool validateRow()
        {
            //¶ 2026/12/03 CC 印字開始位置と繰返し枚数は、空欄にできない（範囲の外の値は、入力欄が受け付けない）
            SNumberBox[] nums = { numRow, numCol, numCopy };

            foreach (SNumberBox num in nums)
            {
                if (num.Value == null)
                {
                    num.Select();
                    appToolTip.Show(num, AppToolTipIndex.CannotUseBlank);
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 画面の内容から出力条件を作成する
        /// </summary>
        ReportFlexAtenaLabel2.Joken createJoken()
        {
            ReportFlexAtenaLabel2.Joken joken = new ReportFlexAtenaLabel2.Joken();
            joken.Dest = getDest();

            // 会員の条件
            joken.KaiinCdFrom = getCode(iKaiinFrom, t_kaiin.FCD_Kaiin);
            joken.KaiinCdTo = getCode(iKaiinTo, t_kaiin.FCD_Kaiin);
            //¶ 2026/12/11 CC 会員区分は、すべてチェックありなら絞り込まない（区分が未登録の会員も出す）
            if (kbnChks.Keys.Any(x => x.Checked == false) == true)
            {
                joken.KaiinKbns = kbnChks.Where(x => x.Key.Checked == true).Select(x => x.Value).ToList();
            }
            if (chkZaiseki.Checked == true)
            {
                joken.Zaiseki.Add((int)eTypeZaiseki.Zaiseki);
            }
            if (chkIdo.Checked == true)
            {
                joken.Zaiseki.Add((int)eTypeZaiseki.Ido);
            }
            joken.AllShisetsu = chkAllShisetsu.Checked;

            // 参加医会の条件
            joken.Zokusei.AddRange(ikaiItems.Where(x => x.ChkOut.Checked == true).Select(x => x.Zokusei));
            joken.IkaiAll = rdoIkaiAll.Checked;
            //¶ 2026/12/14 CC 「除く医会」は、宛先が会員（1人1枚）のときだけ使う
            //¶ 2026/12/14 CC 一旦非表示にしたので、条件に入れない（joken.ZokuseiExcept は空のまま。帳票側の処理は残してある）
            //if (joken.Dest == ReportFlexAtenaLabel2.eDest.Kaiin)
            //{
            //    joken.ZokuseiExcept.AddRange(ikaiItems.Where(x => x.ChkExcept.Checked == true).Select(x => x.Zokusei));
            //}

            // 医療機関の条件
            joken.IryoCdFrom = getCode(iIryoFrom, t_iryokikan.FIRK_Code);
            joken.IryoCdTo = getCode(iIryoTo, t_iryokikan.FIRK_Code);
            joken.ExceptTaikai = chkTaikaiNozoku.Checked;

            // 印刷の設定
            joken.Paper = getPaper();
            joken.StartRow = getNumber(numRow);
            joken.StartCol = getNumber(numCol);
            joken.Copies = getNumber(numCopy);
            return joken;
        }

        /// <summary>
        /// プレビュー（出力チェックのある宛先を、一覧の並び順で印字する）
        /// </summary>
        void preview()
        {
            if (validateRow() == true)
            {
                ReportFlexAtenaLabel2 rep = new ReportFlexAtenaLabel2();
                rep.CreateView(createJoken(), getOutRows());
                rep.ReportExec();
                rep = null;
            }
        }

        /// <summary>
        /// CSV出力（出力チェックのある宛先を、一覧の並び順で出力する）
        /// </summary>
        void exportCsv()
        {
            AppAtenaLabelCsvFile csv = new AppAtenaLabelCsvFile();

            csv.ShowSaveFilePath();

            //¶ 2026/12/11 CC 保存先を指定しなかったときは何もしない
            AppAtenaLabelCsvFile.eResut ret = csv.Create(getOutRows());

            if (ret != AppAtenaLabelCsvFile.eResut.None)
            {
                FormLogView2 frm = new FormLogView2();
                frm.SelectedYM = AppSDate.ParseDateFirstDay(DateTime.Now);
                frm.Table = csv.Logs.GetTable();
                frm.TitleText = "CSV出力結果";
                frm.ShowDialog();
                frm.Dispose();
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
