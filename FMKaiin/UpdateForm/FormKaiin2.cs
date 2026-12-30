using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using ComponentSUI;
using ComponentDB;
using ComponentIO;

namespace App
{
    /// <summary>
    /// 会員情報（一覧）。<see cref="FormKaiin"/> と同じ内容を、S 系の部品（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// この画面は、Gc 系・Yc 系のコントロール・コードを使っていない。グリッド（<see cref="SDataGrid"/>）と列・データの結び付けは <see cref="SGridDB"/>、
    /// 検索欄の入力ルールは <see cref="AppSControlRule"/> を使う。
    /// 追加・訂正・コピー追加・再入会は、S 系の入力画面（<see cref="FormKaiin2_DlgEntry"/>）で行う。
    /// 会費予定額の調整（<see cref="FormKaiin2_DlgChosei"/>）、在籍期間（<see cref="FormKaiin2_DlgHistory"/>）、
    /// MAMIS データ取込（<see cref="FormMamisImport2"/>）も、S 系の画面を開く。
    /// </remarks>
    public partial class FormKaiin2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        DBView dvKaiin;
        SGridDB sgrid;

        /// <summary>
        /// 会員-診療科の関連 DBView (_DlgEntryにて操作)
        /// </summary>
        DBView dvKaiinShinryo;
        /// <summary>
        /// 会員-学会の関連 DBView (_DlgEntryにて操作)
        /// </summary>
        DBView dvKaiinGakkai;
        /// <summary>
        /// 会員-医会の関連 DBView (_DlgEntryにて操作)
        /// </summary>
        DBView dvKaiinKaihi;
        /// <summary>
        /// 会員-異動情報の関連 DBView (_DlgEntryにて操作)
        /// </summary>
        DBView dvKaiinIdo;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormKaiin2()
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
                        rowEdit();
                    }
                    break;
            }

            base.FormFrame_KeyDown(sender, e);
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            // グリッド作成
            // 追加時の動作仕様のため、再表示時(Shown()時)のみソートする(GetReFillTable()の利用)
            dvKaiin = new DBView(AppGlobal.DB.GetReFillTable(TableProp.t_kaiin, $"ORDER BY {t_kaiin.FCD_Kaiin}"), this.BindingContext);

            //¶ 2026/12/30 CC 見出しのクリックで並べ替える（昇順 → 降順 → オフ）。変わるのはグリッドの表示の順だけで、dvKaiin の並びは変わらない。
            // 見えている文字の順では合わない列には、並べる値を指定する（HeadingSort は項目の値、SortValue は関数の返す値）
            grid.AllowHeadingSort = true;

            sgrid = new SGridDB(grid, this);
            sgrid.Add(new SGridDBText(t_kaiin.FCD_Kaiin, "コード", 80, SGridDBCellDisp.Right) { UnboundFetch = ubCode, HeadingSort = SDataGridHeadingSort.ByValue });
            sgrid.Add(new SGridDBText(t_kaiin.FKaiin_Name, "氏　名", 140) { SortValue = sortNameKana }); //¶ 2026/12/07 CC 幅を 200 から 140 にした（全角 8 文字が収まる幅）。空いた分は、所属医療機関の列が使う
            sgrid.Add(new SGridDBText(t_kaiin.FKaiin_Sex, "性別", 60, SGridDBCellDisp.Center) { UnboundFetch = ubSex });
            sgrid.Add(new SGridDBText(t_kaiin.FKaiin_DateBirth, "生年月日", 120, SGridDBCellDisp.Center) { UnboundFetch = ubDateBirth, HeadingSort = SDataGridHeadingSort.ByValue });
            sgrid.Add(new SGridDBText(t_kaiin.FKaiin_IsekiTorokuNo, "医籍登録番号", 110, SGridDBCellDisp.Right));
            sgrid.Add(new SGridDBText(t_kaiin.FKaiin_TypeZaiseki, "在籍区分", 80, SGridDBCellDisp.Center) { UnboundFetch = ubZaiseki });
            sgrid.Add(new SGridDBText(t_kaiin.FKaiin_DateNyukai, "在籍期間", 100, SGridDBCellDisp.Right) { UnboundFetch = ubZaisekiKikan, SortValue = sortZaisekiKikan }); //¶ 2026/12/07 CC 在籍期間の合計（F10 の在籍期間表示の「在籍期間」と同じ値）
            sgrid.Add(new SGridDBText(t_kaiin.FKaiin_TypeKaiin, "会員区分", 120, SGridDBCellDisp.Left) { UnboundFetch = ubKaiinKbn }); //¶ 2026/12/04 CC 残りの幅をすべて使う列から、幅 120 にした（最長の「藤沢市勤務会員」が収まる幅）
            sgrid.Add(new SGridDBText(t_kaiin.FID_Iryokikan, "所属医療機関", 0.0f) { UnboundFetch = ubIryoKikan }); //¶ 2026/12/04 CC 所属医療機関の名称。残りの幅をすべて使う
            //¶ 2026/12/15 CC 退会した会員の赤い文字は、行ごとの見た目（RowStyle）から、セルごとの見た目（CellStyle）に変えた。
            // 行ごとの見た目の文字の色は、指している行では、指している行の色で上書きされて見えなくなる。セルごとの見た目は、指している行の上でも見える
            foreach (SGridDBColumn column in sgrid.Columns)
            {
                column.CellStyle = cellStyleUsed;
            }

            sgrid.EndAdd(dvKaiin);

            AppSControlRule.SetControlByRule(iSearch, AppSControlRule.RuleSearch); //¶ 2026/12/14 CC 会員名のルール（15 文字まで）から、検索欄用のルール（文字数の制限なし）に変更
            AppSControlRule.SetControlByRule(iSearchBirthday, AppSControlRule.RuleDate);
            AppSControlRule.SetControlByRule(iSearchIsekiTorokuNo, t_kaiin.FKaiin_IsekiTorokuNo); //¶ 2026/12/23 CC 入力画面と同じルール（IME 無効・数字だけ・7 桁まで）にする

            //¶ 2026/12/07 CC 在籍期間の検索欄は、年数（0～999 の整数）。小数点のキーで 1000 倍する機能と、桁区切りは使わない
            foreach (SNumberBox box in new SNumberBox[] { iSearchZaisekiFrom, iSearchZaisekiTo })
            {
                box.SetDigits(3, 0, false);
                box.ThousandsSeparator = false;
                box.PeriodMultipliesByThousand = false;
            }

            changeFilter();

            //¶ 2026/12/07 CC 選んでいる会員が変わったら、再入会を押せるかどうかを切り替える
            grid.RowColChange += grid_RowColChange;

            grid.Select();

            // _DlgEntry画面のGrid用データ取得
            dvKaiinShinryo = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin_shinryoka)); // 本画面のGridと連動しないためBindingContext指定なし
            dvKaiinGakkai = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin_gakkai));
            dvKaiinKaihi = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin_kaihi));
            dvKaiinIdo = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin_ido));

            //■ イベント
            grid.MouseDoubleClick += grid_MouseDoubleClick;
            iSearch.TextChanged += iSearch_TextChanged;
            iSearchBirthday.ValueChanged += iSearchDateBirth_ValueChanged;
            iSearchIsekiTorokuNo.TextChanged += iSearchIsekiTorokuNo_TextChanged;
            iSearchZaisekiFrom.ValueChanged += iSearchZaiseki_ValueChanged;
            iSearchZaisekiTo.ValueChanged += iSearchZaiseki_ValueChanged;
            btnClear.Click += btnClear_Click;
            chkUnUsed.CheckedChanged += chkUnUsed_CheckedChanged;

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// 退会レコードの表現設定（退会した会員の行は、文字を赤くする）。どの列のセルにも、同じ関数を設定している
        /// </summary>
        void cellStyleUsed(SGridDBColumn column, int row, SDataGridStyle style)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            if (xrow.Kaiin_TypeZaiseki == eTypeZaiseki.Taikai)
            {
                style.ForeColor = Color.Firebrick;
            }
        }


        private void chkUnUsed_CheckedChanged(object sender, EventArgs e)
        {
            changeFilter();
        }

        private void iSearch_TextChanged(object sender, EventArgs e)
        {
            changeFilter();
        }

        private void iSearchDateBirth_ValueChanged(object sender, EventArgs e)
        {
            changeFilter();
        }

        private void iSearchIsekiTorokuNo_TextChanged(object sender, EventArgs e)
        {
            changeFilter();
        }

        private void iSearchZaiseki_ValueChanged(object sender, EventArgs e)
        {
            changeFilter();
        }

        /// <summary>
        /// クリアボタンクリック
        /// </summary>
        private void btnClear_Click(object sender, EventArgs e)
        {
            iSearch.TextChanged -= iSearch_TextChanged;
            iSearchBirthday.ValueChanged -= iSearchDateBirth_ValueChanged;
            iSearchIsekiTorokuNo.TextChanged -= iSearchIsekiTorokuNo_TextChanged;
            iSearchZaisekiFrom.ValueChanged -= iSearchZaiseki_ValueChanged;
            iSearchZaisekiTo.ValueChanged -= iSearchZaiseki_ValueChanged;

            // 条件初期化
            iSearch.ResetText();
            iSearchBirthday.Value = null;
            iSearchIsekiTorokuNo.ResetText();
            iSearchZaisekiFrom.Value = null;
            iSearchZaisekiTo.Value = null;

            // 初期条件でフィルタ
            changeFilter();

            iSearch.TextChanged += iSearch_TextChanged;
            iSearchBirthday.ValueChanged += iSearchDateBirth_ValueChanged;
            iSearchIsekiTorokuNo.TextChanged += iSearchIsekiTorokuNo_TextChanged;
            iSearchZaisekiFrom.ValueChanged += iSearchZaiseki_ValueChanged;
            iSearchZaisekiTo.ValueChanged += iSearchZaiseki_ValueChanged;
        }

        string ubCode(SGridDBColumn col, int row)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            Kaiin kai = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);

            if (kai != null)
            {
                return kai.CodeString;
            }

            return null;
        }

        string ubSex(SGridDBColumn col, int row)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            return Regex.Replace(enumKbn.DSex[(int)xrow.Kaiin_Sex], "性", "");
        }

        string ubDateBirth(SGridDBColumn col, int row)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            if (xrow.Kaiin_DateBirth_Null == null)
            {
                return "";
            }
            else
            {
                return AppSDate.GetDateSlash(xrow.Kaiin_DateBirth);
            }
        }

        string ubZaiseki(SGridDBColumn col, int row)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            return enumKbn.DTypeZaiseki[(int)xrow.Kaiin_TypeZaiseki];
        }

        //¶ 2026/12/07 CC 在籍期間の合計を「n年nヶ月」で返す。再入会の前の分を含む（F10 の在籍期間表示の「在籍期間」と同じ値）
        string ubZaisekiKikan(SGridDBColumn col, int row)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            Kaiin kai = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);

            if (kai != null)
            {
                return kai.GetTotalMembershipYearMonth();
            }

            return "";
        }

        //¶ 2026/12/30 CC 追加
        /// <summary>
        /// 氏名の列を並べ替えるときの値（フリガナ）を返します。
        /// </summary>
        object sortNameKana(SGridDBColumn col, int row)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            return xrow.Kaiin_NameKana;
        }

        //¶ 2026/12/30 CC 追加
        /// <summary>
        /// 在籍期間の列を並べ替えるときの値（月数）を返します。
        /// </summary>
        object sortZaisekiKikan(SGridDBColumn col, int row)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            Kaiin kai = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);

            if (kai != null)
            {
                return kai.GetTotalMembershipMonths();
            }

            return null;
        }

        string ubKaiinKbn(SGridDBColumn col, int row)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            return enumKbn.DTypeKaiin[(int)xrow.Kaiin_TypeKaiin];
        }

        //¶ 2026/12/04 CC 所属医療機関の名称を返す。所属が無い会員と、医療機関マスターに無い ID は、空欄にする
        string ubIryoKikan(SGridDBColumn col, int row)
        {
            t_kaiin xrow = new t_kaiin(dvKaiin[row]);

            IryoKikan irk = AppGlobal.IryoKikans.Get(xrow.ID_Iryokikan);

            if (irk != null)
            {
                return irk.XRow.IRK_Name;
            }

            return "";
        }

        /// <summary>画面を閉じるときに、会員の共通データを読み直す。</summary>
        protected override void FormFrame_FormClosing(object sender, FormClosingEventArgs e)
        {
            // ShownでRefillしているので終了時に共通クラスを初期化し直す。
            AppGlobal.InitKaiin();

            base.FormFrame_FormClosing(sender, e);
        }

        private void chkAll_CheckedChanged(object sender, EventArgs e)
        {
            changeFilter();
        }

        /// <summary>
        /// フィルタ変更
        /// </summary>
        void changeFilter()
        {
            string filter = "";

            if (iSearch.Text != "")
            {
                string str = iSearch.Text;
                string str_numchk = StrConv.ToNarrow(str);

                if (Regex.IsMatch(str_numchk, @"^[-.0-9]+$") == true)
                {
                    // 数値のみならコード検索
                    filter += string.Format("({0} = {1})", t_kaiin.FCD_Kaiin, Cast.Int(str_numchk));
                }
                else
                {
                    if (str.Length == 1)
                    {
                        // 一文字だけなら先頭一致
                        filter += string.Format("({0} OR {1})",
                                                DBQuery.CreateLikeKanaString(t_kaiin.FKaiin_Name, str),
                                                DBQuery.CreateLikeKanaString(t_kaiin.FKaiin_NameKana, str));
                    }
                    else
                    {
                        // 部分一致
                        filter += string.Format("({0} OR {1})",
                                                DBQuery.CreateLikeKanaString(t_kaiin.FKaiin_Name, str, true),
                                                DBQuery.CreateLikeKanaString(t_kaiin.FKaiin_NameKana, str, true));
                    }
                }
            }

            // 生年月日
            if (iSearchBirthday.Value != null)
            {
                if (filter != "")
                    filter += " AND ";
                filter += $"({t_kaiin.FKaiin_DateBirth} = #{AppSDate.GetDateSeirekiSlash(iSearchBirthday.Value.Value)}#)";
            }

            // 医籍登録番号
            if (iSearchIsekiTorokuNo.Text != "")
            {
                string strIsekino = iSearchIsekiTorokuNo.Text;
                string str_numchk = StrConv.ToNarrow(strIsekino);

                if (Regex.IsMatch(str_numchk, @"^[-.0-9]+$") == true)
                {
                    // 数値のみなら番号検索
                    if (filter != "")
                        filter += " AND ";
                    filter += $"({t_kaiin.FKaiin_IsekiTorokuNo} = {Cast.Int(str_numchk)})";
                }
            }

            // 在籍期間
            //¶ 2026/12/07 CC 在籍期間は DB の項目ではないので、条件に合う会員の ID を集めて、ID の一覧で絞り込む。
            //¶ 2026/12/07 CC 「n 年以上」は n×12 ヶ月以上、「n 年未満」は n×12 ヶ月未満。片方だけの入力でもよい
            if (iSearchZaisekiFrom.Value != null || iSearchZaisekiTo.Value != null)
            {
                List<string> ids = new List<string>();
                DBView dvAll = AppGlobal.Kaiins.DbView;

                for (int i = 0; i < dvAll.Count; i++)
                {
                    Kaiin kai = AppGlobal.Kaiins.Get(new t_kaiin(dvAll[i]).ID_Kaiin);

                    if (kai == null)
                        continue;

                    int months = kai.GetTotalMembershipMonths();

                    if (iSearchZaisekiFrom.Value != null && months < (int)iSearchZaisekiFrom.Value.Value * 12)
                        continue;
                    if (iSearchZaisekiTo.Value != null && months >= (int)iSearchZaisekiTo.Value.Value * 12)
                        continue;

                    ids.Add(kai.ID.ToString());
                }

                if (filter != "")
                    filter += " AND ";

                if (ids.Count > 0)
                {
                    filter += $"({t_kaiin.FID_Kaiin} IN ({string.Join(", ", ids)}))";
                }
                else
                {
                    filter += "(1 = 0)"; //¶ 2026/12/07 CC 条件に合う会員がいないときは、1件も出さない
                }
            }

            // 在籍区分
            if (chkUnUsed.Checked == false)
            {
                if (filter != "")
                    filter += " AND ";
                filter += $"({t_kaiin.FKaiin_TypeZaiseki} <> {(int)eTypeZaiseki.Taikai})"; // 在籍区分:退会以外
            }

            dvKaiin.RowFilterQuery(filter);

            //¶ 2026/12/07 CC 一覧が切り替わると、選んでいる会員も変わる
            changeFuncKey();
        }

        private void grid_RowColChange(object sender, SDataGridRowColChangeEventArgs e)
        {
            changeFuncKey();
        }

        /// <summary>
        /// 選んでいる会員の在籍区分が「退会」かどうかを返します。一覧が 0 件のときは false です。
        /// </summary>
        bool isTaikaiSelected()
        {
            if (dvKaiin == null || dvKaiin.Count == 0 || dvKaiin.CurrentRow == null)
            {
                return false;
            }

            t_kaiin xrow = new t_kaiin(dvKaiin.CurrentRow);

            return xrow.Kaiin_TypeZaiseki == eTypeZaiseki.Taikai;
        }

        /// <summary>
        /// 選んでいる会員に合わせて、ファンクションキーの有効・無効を切り替えます。
        /// 再入会は、在籍区分が「退会」の会員を選んでいるときだけ押せます（退会年月日は見ない。利用者の決定）。
        /// </summary>
        void changeFuncKey()
        {
            if (funcKeys == null)
            {
                return;
            }

            funcKeys.SetEnabled(FuncKaiin.Rejoin.Key, isTaikaiSelected());
        }

        /// <summary>
        /// 在籍期間で絞り込んでいるときに、絞り込みをやり直す。会員の追加・訂正のあと（<see cref="AppGlobal.InitKaiin"/> のあと）に呼ぶ。
        /// </summary>
        /// <returns>絞り込みをやり直したら true</returns>
        //¶ 2026/12/07 CC 在籍期間の条件が無いときは何もしない（これまでの動きを変えないため）
        bool refreshZaisekiFilter()
        {
            if (iSearchZaisekiFrom.Value == null && iSearchZaisekiTo.Value == null)
            {
                return false;
            }

            changeFilter();

            return true;
        }

        private void iFilter_TextChanged(object sender, EventArgs e)
        {
            changeFilter();
        }

        private void grid_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            if (dvKaiin.Count > 0)
            {
                rowEdit();
            }
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncKaiin.Functions);

            funcKeys.On(FuncKaiin.RowAdd, rowAdd);
            funcKeys.On(FuncKaiin.RowEdit, rowEdit);
            funcKeys.On(FuncKaiin.RowDelete, rowDelete);
            funcKeys.On(FuncKaiin.CopyAdd, CopyAdd);
            funcKeys.On(FuncKaiin.Rejoin, RejoinAdd);
            funcKeys.On(FuncKaiin.ShowChosei, showChosei);
            funcKeys.On(FuncKaiin.ShowZaiseki, showZaiseki);
            funcKeys.On(FuncKaiin.ExportCSV, exportCsv);
            funcKeys.On(FuncKaiin.Close, formClose);

            //bool enabled = false;

            //if (AppGlobal.LoginUser.XRow.TNT_Auth == eAuth.Admin ||
            //	AppGlobal.LoginUser.XRow.TNT_Auth == eAuth.SU)
            //{
            //	enabled = true;
            //}


        }

        /// <summary>
        /// 会費予定額の調整
        /// </summary>
        void showChosei()
        {
            if (dvKaiin.Count > 0)
            {
                t_kaiin xrow = new t_kaiin(dvKaiin.CurrentRow);

                FormKaiin2_DlgChosei frm = new FormKaiin2_DlgChosei();
                frm.SelectKaiin = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);
                frm.ShowDialog();
                frm.Dispose();
            }
        }

        /// <summary>
        /// 会員データの CSV を出力します。給与管理（FMKyuyo）のスタッフ情報への取り込みと、会員情報の一覧に使います。
        /// </summary>
        void exportCsv()
        {
            //¶ 2026/12/07 CC 一覧に表示されている会員（検索で絞り込んだ結果）だけを出力する。1件もないときは何もしない
            if (dvKaiin.Count == 0)
            {
                return;
            }

            List<int> ids = new List<int>();

            for (int i = 0; i < dvKaiin.Count; i++)
            {
                ids.Add(new t_kaiin(dvKaiin[i]).ID_Kaiin);
            }

            AppKaiinCsvFile csv = new AppKaiinCsvFile();

            csv.ShowSaveFilePath();

            //¶ 2026/12/07 CC 保存先を指定しなかったときは何もしない
            AppKaiinCsvFile.eResut ret = csv.Create(ids);

            if (ret != AppKaiinCsvFile.eResut.None)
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
        /// 在籍期間
        /// </summary>
        void showZaiseki()
        {
            if (dvKaiin.Count > 0)
            {
                t_kaiin xrow = new t_kaiin(dvKaiin.CurrentRow);

                FormKaiin2_DlgHistory frm = new FormKaiin2_DlgHistory();
                frm.SelectKaiin = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);
                frm.ShowDialog();
                frm.Dispose();
            }
        }

        /// <summary>
        /// 追加
        /// </summary>
        void rowAdd()
        {
            t_kaiin nrow = new t_kaiin(dvKaiin.NewRow());

            // カラム値の初期セット(新規IDやデフォルト値など)
            nrow.ID_Kaiin = AppDbID.GetNewID(dvKaiin, t_kaiin.FID_Kaiin);
            nrow.ID_KaiinGroup = AppDbID.GetNewID(dvKaiin, t_kaiin.FID_KaiinGroup);
            nrow.CD_Kaiin_Null = AppDbID.GetNewCode(dvKaiin, t_kaiin.FCD_Kaiin);
            nrow.Kaiin_Sex = eSex.Men;
            nrow.Kaiin_TypeZaiseki = eTypeZaiseki.Zaiseki;
            nrow.Kaiin_DateToroku = DateTime.Today;
            nrow.Kaiin_BunshoSofusaki = true;
            nrow.Kaiin_FaxSofusaki = true;
            nrow.Kaiin_KaihiUchiwake = true;
            nrow.Kaiin_JushoKeisai = false; // 自宅住所掲載:不可

            // --日医～市医Grid準備--
            if (addIshikaiKaihi(nrow.ID_Kaiin) == false) //¶ 2026/12/08 CC 会費マスターに未入会の会費が無いときは、入力画面を開かない
            {
                return;
            }

            // 入力画面呼び出し
            FormKaiin2_DlgEntry frm = new FormKaiin2_DlgEntry();
            frm.Mode = FormKaiin2_DlgEntry.eMode.Add;
            frm.Row = nrow.Row;
            frm.DvKaiinKaihiIshikai = dvKaiinKaihi; // 医師会会員grid用DBView
            frm.DvKaiinShinryo = dvKaiinShinryo;    // 担当診療科目grid用DBView
            frm.DvKaiinGakkai = dvKaiinGakkai;      // 所属学会grid用DBView
            frm.DvKaiinKaihi = dvKaiinKaihi;        // 参加医会grid用DBView
            frm.DvKaiinIdo = dvKaiinIdo;            // 異動情報grid用DBView
            frm.ShowDialog();

            if (frm.FormCloseReason == FormCloseReason.Save)
            {
                dvKaiin.Add(frm.Row);

                // 会員情報 のDB更新
                AppGlobal.DB.UpdateTable(TableProp.t_kaiin);
                dvKaiin.AcceptChanges();

                // 会員-診療科目担当 のDB更新
                AppGlobal.DB.UpdateTable(TableProp.t_kaiin_shinryoka);
                dvKaiinShinryo.AcceptChanges(); // 修正の起点

                // 会員-所属学会 のDB更新
                AppGlobal.DB.UpdateTable(TableProp.t_kaiin_gakkai);
                dvKaiinGakkai.AcceptChanges(); // 修正の起点

                // 会員-参加医会 のDB更新
                AppGlobal.DB.UpdateTable(TableProp.t_kaiin_kaihi);
                dvKaiinKaihi.AcceptChanges(); // 修正の起点

                // 会員-診療科目担当 のDB更新
                AppGlobal.DB.UpdateTable(TableProp.t_kaiin_ido);
                dvKaiinIdo.AcceptChanges(); // 修正の起点

                // 共通クラスの初期化処理
                AppGlobal.InitKaiin();
                refreshZaisekiFilter();
                dvKaiin.SearchRow(t_kaiin.FID_Kaiin, nrow.ID_Kaiin);

            }
            else
            {
                dvKaiin.RejectChanges();
                dvKaiinShinryo.RejectChanges(); // DlgEntryでの科目grid変更内容破棄
                dvKaiinGakkai.RejectChanges();  // DlgEntryでの学会grid変更内容破棄
                dvKaiinKaihi.RejectChanges();   // DlgEntryでの医会grid変更内容破棄
                dvKaiinIdo.RejectChanges();     // DlgEntryでの異動grid変更内容破棄
            }

            frm.Dispose();
            frm = null;

            changeFuncKey(); //¶ 2026/12/07 CC 追加した会員に合わせて切り替える
        }

        /// <summary>
        /// 編集
        /// </summary>
        void rowEdit()
        {
            if (dvKaiin.Count > 0)
            {
                DataRow row = dvKaiin.NewRow();
                AppDb.CopyDataRow(dvKaiin.CurrentRow.Row, row); // 選択行データをコピー

                t_kaiin kai = new t_kaiin(row);
                DBView dvIshikai = new DBView(dvKaiinKaihi);
                dvIshikai.RowFilterQuery($"{t_kaiin_kaihi.FID_Kaiin} = {kai.ID_Kaiin} AND {t_kaiin_kaihi.FKaihiTypeIkai} IN ({(int)eTypeIkai.Nichii}, {(int)eTypeIkai.Keni}, {(int)eTypeIkai.Shii})"); // 日医or県医or市医に絞込み
                if (dvIshikai.Count == 0) // 編集対象者の医師会レコードが存在しない
                {
                    // --日医～市医Grid準備--
                    if (addIshikaiKaihi(kai.ID_Kaiin) == false) //¶ 2026/12/08 CC 会費マスターに未入会の会費が無いときは、入力画面を開かない
                    {
                        return;
                    }
                }

                // 入力画面呼び出し
                FormKaiin2_DlgEntry frm = new FormKaiin2_DlgEntry();
                frm.Mode = FormKaiin2_DlgEntry.eMode.Edit;
                frm.Row = row; // 選択中会員データ
                frm.DvKaiinKaihiIshikai = dvKaiinKaihi; // 医師会会員grid用DBView
                frm.DvKaiinShinryo = dvKaiinShinryo;    // 担当診療科目grid用DBView
                frm.DvKaiinGakkai = dvKaiinGakkai;      // 所属学会grid用DBView
                frm.DvKaiinKaihi = dvKaiinKaihi;        // 参加医会grid用DBView
                frm.DvKaiinIdo = dvKaiinIdo;            // 異動情報grid用DBView
                frm.ShowDialog();

                if (frm.FormCloseReason == FormCloseReason.Save)
                {
                    // 会員情報 のDB更新
                    AppDb.CopyDataRow(frm.Row, dvKaiin.CurrentRow.Row);
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin);

                    // 会員-診療科目担当 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_shinryoka);
                    dvKaiinShinryo.AcceptChanges(); // 修正の起点

                    // 会員-所属学会 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_gakkai);
                    dvKaiinGakkai.AcceptChanges(); // 修正の起点

                    // 会員-参加医会 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_kaihi);
                    dvKaiinKaihi.AcceptChanges(); // 修正の起点

                    // 会員-診療科目担当 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_ido);
                    dvKaiinIdo.AcceptChanges(); // 修正の起点

                    // 会員情報の再取得
                    AppGlobal.InitKaiin();

                    //¶ 2026/12/07 CC 在籍期間で絞り込んでいるときは、訂正後の入会日・退会日で絞り込み直し、訂正した行へ戻る
                    if (refreshZaisekiFilter() == true)
                    {
                        dvKaiin.SearchRow(t_kaiin.FID_Kaiin, kai.ID_Kaiin);
                    }
                }
                else
                {
                    dvKaiinShinryo.RejectChanges(); // DlgEntryでの科目grid変更内容破棄
                    dvKaiinGakkai.RejectChanges();  // DlgEntryでの学会grid変更内容破棄
                    dvKaiinKaihi.RejectChanges();   // DlgEntryでの医会grid変更内容破棄
                    dvKaiinIdo.RejectChanges();     // DlgEntryでの異動grid変更内容破棄
                }

                frm.Dispose();
                frm = null;
            }

            changeFuncKey(); //¶ 2026/12/07 CC 訂正で在籍区分が変わったとき、登録した会員へ移ったときに切り替える
        }

        //¶ 2026/12/22 CC ここから コピー追加で引き継がない項目（本人にしかない情報）
        /// <summary>
        /// コピー追加で空にする会員の項目。
        /// 氏名・フリガナ・備考・退会事由・在籍区分は <see cref="CopyAdd"/> の中で個別に設定している。異動情報（t_kaiin_ido）は写していない。
        /// </summary>
        static readonly string[] copyAddClearFields =
        {
            // 氏名
            t_kaiin.FKaiin_NameOld, t_kaiin.FKaiin_NameKanaOld,
            // 連絡先
            t_kaiin.FKaiin_Mail1, t_kaiin.FKaiin_Mail2, t_kaiin.FKaiin_Post, t_kaiin.FKaiin_Addr1, t_kaiin.FKaiin_Addr2,
            t_kaiin.FKaiin_Tel1, t_kaiin.FKaiin_Tel2, t_kaiin.FKaiin_Fax,
            // 本人の属性
            t_kaiin.FKaiin_DateBirth, t_kaiin.FKaiin_IsekiTorokuNo, t_kaiin.FKaiin_DateIsekiToroku,
            // 学歴
            t_kaiin.FKaiin_ShusshinKo, t_kaiin.FKaiin_DateSotsugyo, t_kaiin.FKaiin_ShusshinIn, t_kaiin.FKaiin_DateShuryo, t_kaiin.FKaiin_DateShutokuGakui,
            // 指定口座①～③
            t_kaiin.FKaiin_BankCode1, t_kaiin.FKaiin_BankShitenCode1, t_kaiin.FKaiin_BankKozaType1, t_kaiin.FKaiin_BankKozaNo1, t_kaiin.FKaiin_BankKozaName1,
            t_kaiin.FKaiin_BankCode2, t_kaiin.FKaiin_BankShitenCode2, t_kaiin.FKaiin_BankKozaType2, t_kaiin.FKaiin_BankKozaNo2, t_kaiin.FKaiin_BankKozaName2,
            t_kaiin.FKaiin_BankCode3, t_kaiin.FKaiin_BankShitenCode3, t_kaiin.FKaiin_BankKozaType3, t_kaiin.FKaiin_BankKozaNo3, t_kaiin.FKaiin_BankKozaName3,
            // 経歴
            t_kaiin.FID_Ishikai_Idomae, t_kaiin.FKaiin_TypeGenmen,
            // 退会
            t_kaiin.FKaiin_DateTaikai, t_kaiin.FID_Ishikai_Idosaki, t_kaiin.FKaiin_TaikaiEtcmemo,
            // 最終更新者（コピー元の更新者を持ち込まない。保存時にログイン担当者が入る）
            t_kaiin.FLastUpdateUser,
        };
        //¶ 2026/12/22 CC ここまで

        /// <summary>
        /// コピー追加
        /// </summary>
        void CopyAdd()
        {
            if (dvKaiin.Count > 0)
            {
                t_kaiin nrow = new t_kaiin(dvKaiin.NewRow());
                t_kaiin srow = new t_kaiin(dvKaiin.CurrentRow);

                AppDb.CopyDataRow(srow.Row, nrow.Row); // 選択中レコードを追加用レコードへコピー

                // カラム値の初期セット(新規IDやデフォルト値など)
                nrow.ID_Kaiin = AppDbID.GetNewID(dvKaiin, t_kaiin.FID_Kaiin);
                nrow.ID_KaiinGroup = AppDbID.GetNewID(dvKaiin, t_kaiin.FID_KaiinGroup);
                nrow.CD_Kaiin_Null = AppDbID.GetNewCode(dvKaiin, t_kaiin.FCD_Kaiin);
                nrow.Kaiin_DateToroku = DateTime.Today; // 元と登録日合わせるなら無効へ
                nrow.Kaiin_Name = null; // 氏名:クリア ※コピー追加時、そのまま同じ氏名で誤登録 を防ぐため、必須を空とした
                nrow.Kaiin_NameKana = null;
                nrow.Kaiin_Memo_Null = null; //¶ 2026/12/11 CC 備考:クリア（別の会員として登録するので、もとの会員の記録は引き継がない。再入会は引き継ぐ）

                //¶ 2026/12/22 CC コピー追加は、同じ病院の人など、所属が同じ会員を続けて登録するために使う（利用者の決定）。
                //¶ 2026/12/22 CC 本人にしかない情報だけを空にして、それ以外（入会年月日・会員区分・医師会の会費・情報1・参加医会・所属学会・送付先など）は引き継ぐ。
                //¶ 2026/12/22 CC 空にする項目は copyAddClearFields に並べる。項目を足したときは、本人の情報かどうかで、ここへ入れるかを決める
                foreach (string field in copyAddClearFields)
                {
                    nrow.Row[field] = DBNull.Value;
                }
                nrow.Kaiin_TypeTaikaiJiyu = eTypeTaikaiJiyu.None; //¶ 2026/12/22 CC 退会事由:クリア（再入会と同じ値）
                nrow.Kaiin_TypeZaiseki = eTypeZaiseki.Zaiseki; //¶ 2026/12/22 CC 在籍区分:在籍（コピー元が退会・異動でも、新しい会員は在籍で登録する）

                // 会員に紐づくデータのコピー
                // 医会
                DBView dvKaiinKaihiCp = new DBView(dvKaiinKaihi); // コピー元用
                dvKaiinKaihiCp.RowFilterQuery($"{t_kaiin_kaihi.FID_Kaiin} = {srow.ID_Kaiin}");

                if (dvKaiinKaihiCp.Count > 0)
                {
                    // 元にデータ登録あり
                    for (int i = 0; i < dvKaiinKaihiCp.Count; i++)
                    {
                        t_kaiin_kaihi nrow_kh = new t_kaiin_kaihi(dvKaiinKaihi.NewRow());
                        t_kaiin_kaihi srow_kh = new t_kaiin_kaihi(dvKaiinKaihiCp[i].Row);

                        AppDb.CopyDataRow(srow_kh.Row, nrow_kh.Row); // 元レコードを追加用レコードへコピー

                        nrow_kh.ID_Kaiin = nrow.ID_Kaiin; // 追加対象の会員IDへ上書き
                        dvKaiinKaihi.Add(nrow_kh.Row);
                    }
                }

                //--日医～市医が存在しないデータの対応--
                DBView dvIshikai = new DBView(dvKaiinKaihi);
                dvIshikai.RowFilterQuery($"{t_kaiin_kaihi.FID_Kaiin} = {nrow.ID_Kaiin} AND {t_kaiin_kaihi.FKaihiTypeIkai} IN ({(int)eTypeIkai.Nichii}, {(int)eTypeIkai.Keni}, {(int)eTypeIkai.Shii})"); // 日医or県医or市医に絞込み
                if (dvIshikai.Count == 0) // 編集対象者の医師会レコードが存在しない
                {
                    // --日医～市医Grid準備--
                    if (addIshikaiKaihi(nrow.ID_Kaiin) == false) //¶ 2026/12/08 CC 会費マスターに未入会の会費が無いときは、コピーした医会の行を戻して、入力画面を開かない
                    {
                        dvKaiinKaihi.RejectChanges();
                        return;
                    }
                }
                //----

                // 担当診療科
                DBView dvKaiinShinryoCp = new DBView(dvKaiinShinryo); // コピー元用
                dvKaiinShinryoCp.RowFilterQuery($"{t_kaiin_shinryoka.FID_Kaiin} = {srow.ID_Kaiin}");

                if (dvKaiinShinryoCp.Count > 0)
                {
                    // 元にデータ登録あり
                    for (int i = 0; i < dvKaiinShinryoCp.Count; i++)
                    {
                        t_kaiin_shinryoka nrow_sn = new t_kaiin_shinryoka(dvKaiinShinryo.NewRow());
                        t_kaiin_shinryoka srow_sn = new t_kaiin_shinryoka(dvKaiinShinryoCp[i].Row);

                        AppDb.CopyDataRow(srow_sn.Row, nrow_sn.Row); // 元レコードを追加用レコードへコピー

                        nrow_sn.ID_Kaiin = nrow.ID_Kaiin; // 追加対象の会員IDへ上書き
                        dvKaiinShinryo.Add(nrow_sn.Row);
                    }
                }

                // 所属学会
                DBView dvKaiinGakkaiCp = new DBView(dvKaiinGakkai); // コピー元用
                dvKaiinGakkaiCp.RowFilterQuery($"{t_kaiin_gakkai.FID_Kaiin} = {srow.ID_Kaiin}");

                if (dvKaiinGakkaiCp.Count > 0)
                {
                    // 元にデータ登録あり
                    for (int i = 0; i < dvKaiinGakkaiCp.Count; i++)
                    {
                        t_kaiin_gakkai nrow_gk = new t_kaiin_gakkai(dvKaiinGakkai.NewRow());
                        t_kaiin_gakkai srow_gk = new t_kaiin_gakkai(dvKaiinGakkaiCp[i].Row);

                        AppDb.CopyDataRow(srow_gk.Row, nrow_gk.Row); // 元レコードを追加用レコードへコピー

                        nrow_gk.ID_Kaiin = nrow.ID_Kaiin; // 追加対象の会員IDへ上書き
                        dvKaiinGakkai.Add(nrow_gk.Row);
                    }
                }

                // 異動情報
                //¶ 2026/12/05 CC コピー追加では、異動情報を引き継がない（利用者の決定。別の人の登録に使うので、元の会員の異動の履歴は付けない）。
                //¶ 2026/12/05 CC ここにあった、元の会員の異動情報を写す処理は削除した。再入会（RejoinAdd）は、これまでどおり引き継ぐ

                // 入力画面呼び出し
                FormKaiin2_DlgEntry frm = new FormKaiin2_DlgEntry();
                frm.Mode = FormKaiin2_DlgEntry.eMode.Copy;
                frm.SourceKaiin = $"{srow.CD_Kaiin_Null}　{srow.Kaiin_Name}"; //¶ 2026/12/07 CC 見出しに出す、もとにした会員
                frm.Row = nrow.Row;
                frm.DvKaiinKaihiIshikai = dvKaiinKaihi; // 医師会会員grid用DBView
                frm.DvKaiinShinryo = dvKaiinShinryo;    // 担当診療科目grid用DBView
                frm.DvKaiinGakkai = dvKaiinGakkai;      // 所属学会grid用DBView
                frm.DvKaiinKaihi = dvKaiinKaihi;        // 参加医会grid用DBView
                frm.DvKaiinIdo = dvKaiinIdo;            // 異動情報grid用DBView
                frm.ShowDialog();

                if (frm.FormCloseReason == FormCloseReason.Save)
                {
                    dvKaiin.Add(frm.Row);

                    // 会員情報 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin);
                    dvKaiin.AcceptChanges();

                    // 会員-診療科目担当 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_shinryoka);
                    dvKaiinShinryo.AcceptChanges(); // 修正の起点

                    // 会員-所属学会 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_gakkai);
                    dvKaiinGakkai.AcceptChanges(); // 修正の起点

                    // 会員-参加医会 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_kaihi);
                    dvKaiinKaihi.AcceptChanges(); // 修正の起点

                    // 会員-診療科目担当 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_ido);
                    dvKaiinIdo.AcceptChanges(); // 修正の起点

                    // 共通クラスの初期化処理
                    AppGlobal.InitKaiin();
                    refreshZaisekiFilter();
                    dvKaiin.SearchRow(t_kaiin.FID_Kaiin, nrow.ID_Kaiin);
                }
                else
                {
                    dvKaiin.RejectChanges();
                    dvKaiinShinryo.RejectChanges(); // DlgEntryでの科目grid変更内容破棄
                    dvKaiinGakkai.RejectChanges();  // DlgEntryでの学会grid変更内容破棄
                    dvKaiinKaihi.RejectChanges();   // DlgEntryでの医会grid変更内容破棄
                    dvKaiinIdo.RejectChanges();     // DlgEntryでの異動grid変更内容破棄
                }

                frm.Dispose();
                frm = null;
            }

            changeFuncKey(); //¶ 2026/12/07 CC 訂正で在籍区分が変わったとき、登録した会員へ移ったときに切り替える
        }

        /// <summary>
        /// 再入会(コピー追加類似)
        /// </summary>
        void RejoinAdd()
        {
            //¶ 2026/12/07 CC 再入会は、在籍区分が「退会」の会員だけ（キーの表示が切り替わる前に押されたときのために、ここでも確かめる）
            if (isTaikaiSelected() == false)
            {
                return;
            }

            if (dvKaiin.Count > 0)
            {
                t_kaiin nrow = new t_kaiin(dvKaiin.NewRow());
                t_kaiin srow = new t_kaiin(dvKaiin.CurrentRow);

                AppDb.CopyDataRow(srow.Row, nrow.Row); // 選択中レコードを追加用レコードへコピー

                // カラム値の初期セット(新規IDやデフォルト値など)
                nrow.ID_Kaiin = AppDbID.GetNewID(dvKaiin, t_kaiin.FID_Kaiin);
                //nrow.ID_KaiinGroup = AppDbID.GetNewID(dvKaiin, t_kaiin.FID_KaiinGroup); // グループは同一の必要ありのためGetなし
                nrow.CD_Kaiin_Null = AppDbID.GetNewCode(dvKaiin, t_kaiin.FCD_Kaiin);
                //¶ 2026/12/04 CC 性別は、もとの会員から引き継ぐ（以前は、ここで男性に設定し直していた）
                nrow.Kaiin_TypeZaiseki = eTypeZaiseki.Zaiseki; // 再入会のため在籍とする
                nrow.Kaiin_DateToroku = DateTime.Today;
                nrow.Kaiin_DateNyukai_Null = null; // 入会年月日:クリア
                nrow.Kaiin_DateShonin_Null = null; // 承認日:クリア
                nrow.Kaiin_DateShinsei_Null = null; // 申請年月日:クリア
                nrow.Kaiin_DateTaikai_Null = null; // 退会年月日:クリア
                nrow.Kaiin_TypeTaikaiJiyu = eTypeTaikaiJiyu.None; // 退会事由:クリア
                nrow.ID_Ishikai_Idosaki_Null = null; // 退会-異動先医師会:クリア
                nrow.Kaiin_TaikaiEtcmemo_Null = null; // 退会事由その他メモ:クリア

                // 会員に紐づくデータのコピー
                // 医会
                DBView dvKaiinKaihiCp = new DBView(dvKaiinKaihi); // コピー元用
                dvKaiinKaihiCp.RowFilterQuery($"{t_kaiin_kaihi.FID_Kaiin} = {srow.ID_Kaiin}");

                if (dvKaiinKaihiCp.Count > 0)
                {
                    // 元にデータ登録あり
                    for (int i = 0; i < dvKaiinKaihiCp.Count; i++)
                    {
                        t_kaiin_kaihi nrow_kh = new t_kaiin_kaihi(dvKaiinKaihi.NewRow());
                        t_kaiin_kaihi srow_kh = new t_kaiin_kaihi(dvKaiinKaihiCp[i].Row);

                        AppDb.CopyDataRow(srow_kh.Row, nrow_kh.Row); // 元レコードを追加用レコードへコピー

                        nrow_kh.ID_Kaiin = nrow.ID_Kaiin; // 追加対象の会員IDへ上書き
                        dvKaiinKaihi.Add(nrow_kh.Row);
                    }
                }

                //--日医～市医が存在しないデータの対応--
                DBView dvIshikai = new DBView(dvKaiinKaihi);
                dvIshikai.RowFilterQuery($"{t_kaiin_kaihi.FID_Kaiin} = {nrow.ID_Kaiin} AND {t_kaiin_kaihi.FKaihiTypeIkai} IN ({(int)eTypeIkai.Nichii}, {(int)eTypeIkai.Keni}, {(int)eTypeIkai.Shii})"); // 日医or県医or市医に絞込み
                if (dvIshikai.Count == 0) // 編集対象者の医師会レコードが存在しない
                {
                    // --日医～市医Grid準備--
                    if (addIshikaiKaihi(nrow.ID_Kaiin) == false) //¶ 2026/12/08 CC 会費マスターに未入会の会費が無いときは、コピーした医会の行を戻して、入力画面を開かない
                    {
                        dvKaiinKaihi.RejectChanges();
                        return;
                    }
                }
                //----

                // 担当診療科
                DBView dvKaiinShinryoCp = new DBView(dvKaiinShinryo); // コピー元用
                dvKaiinShinryoCp.RowFilterQuery($"{t_kaiin_shinryoka.FID_Kaiin} = {srow.ID_Kaiin}");

                if (dvKaiinShinryoCp.Count > 0)
                {
                    // 元にデータ登録あり
                    for (int i = 0; i < dvKaiinShinryoCp.Count; i++)
                    {
                        t_kaiin_shinryoka nrow_sn = new t_kaiin_shinryoka(dvKaiinShinryo.NewRow());
                        t_kaiin_shinryoka srow_sn = new t_kaiin_shinryoka(dvKaiinShinryoCp[i].Row);

                        AppDb.CopyDataRow(srow_sn.Row, nrow_sn.Row); // 元レコードを追加用レコードへコピー

                        nrow_sn.ID_Kaiin = nrow.ID_Kaiin; // 追加対象の会員IDへ上書き
                        dvKaiinShinryo.Add(nrow_sn.Row);
                    }
                }

                // 所属学会
                DBView dvKaiinGakkaiCp = new DBView(dvKaiinGakkai); // コピー元用
                dvKaiinGakkaiCp.RowFilterQuery($"{t_kaiin_gakkai.FID_Kaiin} = {srow.ID_Kaiin}");

                if (dvKaiinGakkaiCp.Count > 0)
                {
                    // 元にデータ登録あり
                    for (int i = 0; i < dvKaiinGakkaiCp.Count; i++)
                    {
                        t_kaiin_gakkai nrow_gk = new t_kaiin_gakkai(dvKaiinGakkai.NewRow());
                        t_kaiin_gakkai srow_gk = new t_kaiin_gakkai(dvKaiinGakkaiCp[i].Row);

                        AppDb.CopyDataRow(srow_gk.Row, nrow_gk.Row); // 元レコードを追加用レコードへコピー

                        nrow_gk.ID_Kaiin = nrow.ID_Kaiin; // 追加対象の会員IDへ上書き
                        dvKaiinGakkai.Add(nrow_gk.Row);
                    }
                }

                // 異動情報
                DBView dvKaiinIdoCp = new DBView(dvKaiinIdo); // コピー元用
                dvKaiinIdoCp.RowFilterQuery($"{t_kaiin_gakkai.FID_Kaiin} = {srow.ID_Kaiin}");

                if (dvKaiinIdoCp.Count > 0)
                {
                    // 元にデータ登録あり
                    for (int i = 0; i < dvKaiinIdoCp.Count; i++)
                    {
                        t_kaiin_gakkai nrow_do = new t_kaiin_gakkai(dvKaiinIdo.NewRow());
                        t_kaiin_gakkai srow_do = new t_kaiin_gakkai(dvKaiinIdoCp[i].Row);

                        AppDb.CopyDataRow(srow_do.Row, nrow_do.Row); // 元レコードを追加用レコードへコピー

                        nrow_do.ID_Kaiin = nrow.ID_Kaiin; // 追加対象の会員IDへ上書き
                        dvKaiinIdo.Add(nrow_do.Row);
                    }
                }

                // 入力画面呼び出し
                FormKaiin2_DlgEntry frm = new FormKaiin2_DlgEntry();
                frm.Mode = FormKaiin2_DlgEntry.eMode.Rejoin;
                frm.SourceKaiin = $"{srow.CD_Kaiin_Null}　{srow.Kaiin_Name}"; //¶ 2026/12/07 CC 見出しに出す、もとにした会員
                frm.Row = nrow.Row;
                frm.DvKaiinKaihiIshikai = dvKaiinKaihi; // 医師会会員grid用DBView
                frm.DvKaiinShinryo = dvKaiinShinryo;    // 担当診療科目grid用DBView
                frm.DvKaiinGakkai = dvKaiinGakkai;      // 所属学会grid用DBView
                frm.DvKaiinKaihi = dvKaiinKaihi;        // 参加医会grid用DBView
                frm.DvKaiinIdo = dvKaiinIdo;            // 異動情報grid用DBView
                frm.ShowDialog();

                if (frm.FormCloseReason == FormCloseReason.Save)
                {
                    dvKaiin.Add(frm.Row);

                    // 会員情報 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin);
                    dvKaiin.AcceptChanges();

                    // 会員-診療科目担当 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_shinryoka);
                    dvKaiinShinryo.AcceptChanges(); // 修正の起点

                    // 会員-所属学会 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_gakkai);
                    dvKaiinGakkai.AcceptChanges(); // 修正の起点

                    // 会員-参加医会 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_kaihi);
                    dvKaiinKaihi.AcceptChanges(); // 修正の起点

                    // 会員-診療科目担当 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_ido);
                    dvKaiinIdo.AcceptChanges(); // 修正の起点

                    // 共通クラスの初期化処理
                    AppGlobal.InitKaiin();
                    refreshZaisekiFilter();
                    dvKaiin.SearchRow(t_kaiin.FID_Kaiin, nrow.ID_Kaiin);
                }
                else
                {
                    dvKaiin.RejectChanges();
                    dvKaiinShinryo.RejectChanges(); // DlgEntryでの科目grid変更内容破棄
                    dvKaiinGakkai.RejectChanges();  // DlgEntryでの学会grid変更内容破棄
                    dvKaiinKaihi.RejectChanges();   // DlgEntryでの医会grid変更内容破棄
                    dvKaiinIdo.RejectChanges();     // DlgEntryでの異動grid変更内容破棄
                }

                frm.Dispose();
                frm = null;
            }

            changeFuncKey(); //¶ 2026/12/07 CC 訂正で在籍区分が変わったとき、登録した会員へ移ったときに切り替える
        }

        /// <summary>
        /// 削除
        /// </summary>
        void rowDelete()
        {
            if (dvKaiin.Count > 0)
            {
                t_kaiin xrow = new t_kaiin(dvKaiin.CurrentRow);

                // 削除対象テーブル以外で他に会員IDが使用されているかチェック
                if (AppGlobal.DB.CheckUsedOtherTable(TableProp.t_kaiin, t_kaiin.FID_Kaiin, xrow.ID_Kaiin,
                    TableProp.t_kaiin, TableProp.t_kaiin_shinryoka, TableProp.t_kaiin_gakkai, TableProp.t_kaiin_kaihi, TableProp.t_kaiin_ido) == true)
                {
                    AppMsgBox.Show(AppMsgBoxIndex.UsedOtherTable);
                    return;
                }

                if (AppMsgBox.Show(AppMsgBoxIndex.DeleteSelectedRow) == System.Windows.Forms.DialogResult.Yes)
                {
                    // 紐づき情報削除
                    DBView tmpDv;

                    tmpDv = new DBView(dvKaiinShinryo); // 削除操作用のView作成
                    tmpDv.RowFilterQuery($"{t_kaiin_shinryoka.FID_Kaiin} = {xrow.ID_Kaiin}"); // 削除対象の会員でフィルタ

                    // 0件になるまでDBView.Delete()
                    while (true)
                    {
                        if (tmpDv.Count == 0) break;
                        tmpDv.Delete();
                    }

                    tmpDv = new DBView(dvKaiinGakkai); // 削除操作用のView作成
                    tmpDv.RowFilterQuery($"{t_kaiin_gakkai.FID_Kaiin} = {xrow.ID_Kaiin}"); // 削除対象の会員でフィルタ

                    // 0件になるまでDBView.Delete()
                    while (true)
                    {
                        if (tmpDv.Count == 0) break;
                        tmpDv.Delete();
                    }

                    tmpDv = new DBView(dvKaiinKaihi); // 削除操作用のView作成
                    tmpDv.RowFilterQuery($"{t_kaiin_kaihi.FID_Kaiin} = {xrow.ID_Kaiin}"); // 削除対象の会員でフィルタ

                    // 0件になるまでDBView.Delete()
                    while (true)
                    {
                        if (tmpDv.Count == 0) break;
                        tmpDv.Delete();
                    }

                    tmpDv = new DBView(dvKaiinIdo); // 削除操作用のView作成
                    tmpDv.RowFilterQuery($"{t_kaiin_ido.FID_Kaiin} = {xrow.ID_Kaiin}"); // 削除対象の会員でフィルタ

                    // 0件になるまでDBView.Delete()
                    while (true)
                    {
                        if (tmpDv.Count == 0) break;
                        tmpDv.Delete();
                    }

                    // 会員情報 指定行削除
                    dvKaiin.Delete();

                    // 会員情報 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin);
                    // 会員-診療科目担当 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_shinryoka);
                    // 会員-所属学会 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_gakkai);
                    // 会員-参加医会 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_kaihi);
                    // 会員-診療科目担当 のDB更新
                    AppGlobal.DB.UpdateTable(TableProp.t_kaiin_ido);

                    // 共通クラスの初期化処理
                    AppGlobal.InitKaiin();
                }
            }

            changeFuncKey(); //¶ 2026/12/07 CC 削除の後に選ばれている会員に合わせて切り替える
        }

        void formClose()
        {
            // DBViewの破棄
            dvKaiin.Dispose();

            this.Close();
        }

        /// <summary>
        /// 日医～市医のレコード追加処理
        /// <param name="kaiinId">追加行の会員IDセット値</param>
        /// <returns>追加できたら true。会費マスターに未入会の会費が無ければ、知らせて false</returns>
        /// </summary>
        bool addIshikaiKaihi(int kaiinId) //¶ 2026/12/08 CC 追加できたかを返す
        {
            //¶ 2026/12/08 CC 会費マスターに未入会の会費（19999・29999・39999）が無いと、ID を読むところで NullReferenceException になっていた（M-04b）。
            //¶ 2026/12/08 CC 無いときは、行を足す前に知らせて false を返す
            Kaihi nichii = AppGlobal.Kaihis.GetCode(19999);
            Kaihi keni = AppGlobal.Kaihis.GetCode(29999);
            Kaihi shii = AppGlobal.Kaihis.GetCode(39999);
            List<string> missing = new List<string>();
            if (nichii == null) missing.Add("19999（日医未入会）");
            if (keni == null) missing.Add("29999（県医未入会）");
            if (shii == null) missing.Add("39999（市医未入会）");
            if (missing.Count > 0)
            {
                AppMsgBox.Show(this, AppMsgBoxIndex.AnythingMessage, $"会費マスターに {string.Join("、", missing)} が登録されていないため、医師会の会費を設定できません。会費マスターに登録してから、やり直してください。");
                return false;
            }

            // --日医～市医Grid準備--
            t_kaiin_kaihi kaihi_nrow;

            //if(kai.Kaihis.Contains( // KaihiTypeIkai=eTypeIkai.Nichii のデータがない場合処理

            kaihi_nrow = new t_kaiin_kaihi(dvKaiinKaihi.NewRow());
            // NewRowへ追加/編集予定の会員IDセット
            kaihi_nrow.ID_Kaiin = kaiinId;
            // デフォルト値セット
            kaihi_nrow.ID_Kaihi = AppGlobal.Kaihis.GetCode(19999).ID; // 19999:日医未入会
            kaihi_nrow.KaihiShiharai = eShiharai.Koza1; // 支払方法
            kaihi_nrow.KaihiTypeIkai = eTypeIkai.Nichii; // 日医
            // 行追加
            dvKaiinKaihi.Add(kaihi_nrow.Row);

            kaihi_nrow = new t_kaiin_kaihi(dvKaiinKaihi.NewRow());
            // NewRowへ追加/編集予定の会員IDセット
            kaihi_nrow.ID_Kaiin = kaiinId;
            // デフォルト値セット
            kaihi_nrow.ID_Kaihi = AppGlobal.Kaihis.GetCode(29999).ID; // 29999:県医未入会
            kaihi_nrow.KaihiShiharai = eShiharai.Koza1; // 支払方法
            kaihi_nrow.KaihiTypeIkai = eTypeIkai.Keni; // 県医
            // 行追加
            dvKaiinKaihi.Add(kaihi_nrow.Row);

            kaihi_nrow = new t_kaiin_kaihi(dvKaiinKaihi.NewRow());
            // NewRowへ追加/編集予定の会員IDセット
            kaihi_nrow.ID_Kaiin = kaiinId;
            // デフォルト値セット
            kaihi_nrow.ID_Kaihi = AppGlobal.Kaihis.GetCode(39999).ID; // 39999:市医未入会
            kaihi_nrow.KaihiShiharai = eShiharai.Koza1; // 支払方法
            kaihi_nrow.KaihiTypeIkai = eTypeIkai.Shii; // 市医
            // 行追加
            dvKaiinKaihi.Add(kaihi_nrow.Row);

            return true; //¶ 2026/12/08 CC
        }
    }
}
