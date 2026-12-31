using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Windows.Forms;
using ComponentSUI;
using ComponentDB;
using ComponentIO;

namespace App
{
    /// <summary>
    /// 会員情報入力画面。<see cref="FormKaiin_DlgEntry"/> と同じ内容を、S 系の部品（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// <para>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。項目と入力欄の受け渡しは <see cref="SControlDB"/>、
    /// 入力ルールは <see cref="AppSControlRule"/>、区分の一覧は <see cref="AppSCombo"/>、
    /// 表から選ぶ一覧（医療機関・医師会・診療科・学会・会費など）は <see cref="AppSTableCombo"/> を使う。
    /// 情報1 ～ 情報3 の切り替えは <see cref="STabControl"/>。
    /// </para>
    /// <para>
    /// 一覧（医師会の会費・診療科目・参加医会・所属学会）は <see cref="SGridDB"/> で、セルに入力欄を重ねて、その場で編集する。
    /// 異動情報の追加・訂正は <see cref="FormKaiin2_DlgEntry_Idoinfo"/>、銀行コードの選択は <see cref="FormSelectorBankCode2"/> で行う。
    /// </para>
    /// </remarks>
    public partial class FormKaiin2_DlgEntry : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        // 異動情報の一覧の、データに無い列（詳細・その他）の名前。表示する文字列は、異動事由に応じて、複数の項目から作る
        private const string F_IdoDetail = "F_IdoDetail";
        private const string F_IdoDetailMemo = "F_IdoDetailMemo";

        /// <summary>
        /// 処理モード
        /// </summary>
        public enum eMode
        {
            /// <summary>追加</summary>
            Add,
            /// <summary>訂正</summary>
            Edit,
            /// <summary>コピー追加</summary>
            Copy,
            /// <summary>再入会</summary>
            Rejoin,
        }

        /// <summary>
        /// 処理モード
        /// </summary>
        public eMode Mode
        {
            get; set;
        }

        /// <summary>
        /// コピー追加・再入会で、もとにした会員の表示（会員CD と氏名）を取得・設定します。
        /// </summary>
        public string SourceKaiin
        {
            get; set;
        }

        /// <summary>
        /// コントロールとデータ連結クラス
        /// </summary>
        SControlDB sctl;

        /// <summary>
        /// 医療機関マスタ DBView iSearch用
        /// </summary>
        DBView dvIryoKikanCmb;

        /// <summary>
        /// 医師会マスタ DBView iSearch用
        /// </summary>
        DBView dvIshikai;

        /// <summary>
        /// 施設業務マスタ DBView iSearch用
        /// </summary>
        DBView dvShisetsugyomu;

        /// <summary>
        /// 医療機関マスタ DBView
        /// </summary>
        DBView dvIryoKikan;
        /// <summary>
        /// コントロールとデータ連結クラス 医療機関情報用
        /// </summary>
        SControlDB sctl_iryo;

        // --医師会会員Grid--
        /// <summary>
        /// 医会会費マスタ(医師会会費) DBView iSearch用
        /// </summary>
        DBView dvIkai;
        /// <summary>
        /// 会員-医会(医師会)の関連 DBView
        /// </summary>
        DBView dvKaiinKaihiIshikai;
        /// <summary>
        /// 会員-医会(医師会)の関連のビューを受け取る。この画面でバインドするために、同じテーブルを見る別のビューを作って持つ。
        /// </summary>
        public DBView DvKaiinKaihiIshikai
        {
            //get { return dvKaiinKaihi; }
            set { dvKaiinKaihiIshikai = CreateChildView(value); } // DlgEntry画面でBindするため、受取ったDBViewを引数にnewして別Viewを準備(DataTableは同じ)
        }
        /// <summary>
        /// 医師会会員Grid
        /// </summary>
        SGridDB sgrid_kaihiIshikai;
        /// <summary>
        /// コントロールとデータ連結クラス_医師会会員Grid用
        /// </summary>
        SControlDB sctl_kaihiIshikai;

        // --診療科目Grid--
        /// <summary>
        /// 診療科マスタ DBView
        /// </summary>
        DBView dvShinryo;
        /// <summary>
        /// 会員-診療科の関連 DBView
        /// </summary>
        DBView dvKaiinShinryo;
        /// <summary>
        /// 会員-診療科の関連のビューを受け取る。この画面でバインドするために、同じテーブルを見る別のビューを作って持つ。
        /// </summary>
        public DBView DvKaiinShinryo
        {
            //get { return dvKaiinShinryo; }
            set { dvKaiinShinryo = CreateChildView(value); } // DlgEntry画面でBindするため、受取ったDBViewを引数にnewして別Viewを準備(DataTableは同じ)
        }
        /// <summary>
        /// 診療科目Grid
        /// </summary>
        SGridDB sgrid_shinryo;
        /// <summary>
        /// コントロールとデータ連結クラス_診療科目Grid用
        /// </summary>
        SControlDB sctl_shinryo;

        // --所属学会Grid--
        /// <summary>
        /// 学会マスタ DBView
        /// </summary>
        DBView dvGakkai;
        /// <summary>
        /// 会員-学会の関連 DBView
        /// </summary>
        DBView dvKaiinGakkai;
        /// <summary>
        /// 会員-学会の関連のビューを受け取る。この画面でバインドするために、同じテーブルを見る別のビューを作って持つ。
        /// </summary>
        public DBView DvKaiinGakkai
        {
            //get { return dvKaiinGakkai; }
            set { dvKaiinGakkai = CreateChildView(value); } // DlgEntry画面でBindするため、受取ったDBViewを引数にnewして別Viewを準備(DataTableは同じ)
        }
        /// <summary>
        /// 所属学会Grid
        /// </summary>
        SGridDB sgrid_gakkai;
        /// <summary>
        /// コントロールとデータ連結クラス_所属学会Grid用
        /// </summary>
        SControlDB sctl_gakkai;

        // --参加医会Grid--
        /// <summary>
        /// 医会会費マスタ DBView
        /// </summary>
        DBView dvKaihi;
        /// <summary>
        /// 会員-医会の関連 DBView
        /// </summary>
        DBView dvKaiinKaihi;
        /// <summary>
        /// 会員-医会の関連のビューを受け取る。この画面でバインドするために、同じテーブルを見る別のビューを作って持つ。
        /// </summary>
        public DBView DvKaiinKaihi
        {
            //get { return dvKaiinKaihi; }
            set { dvKaiinKaihi = CreateChildView(value); } // DlgEntry画面でBindするため、受取ったDBViewを引数にnewして別Viewを準備(DataTableは同じ)
        }
        /// <summary>
        /// 参加医会Grid
        /// </summary>
        SGridDB sgrid_kaihi;
        /// <summary>
        /// コントロールとデータ連結クラス_参加医会Grid用
        /// </summary>
        SControlDB sctl_kaihi;

        // --異動情報Grid--
        /// <summary>
        /// 会員-異動情報の関連 DBView
        /// </summary>
        DBView dvKaiinIdo;
        /// <summary>
        /// 会員-異動情報の関連のビューを受け取る。この画面でバインドするために、同じテーブルを見る別のビューを作って持つ。
        /// </summary>
        public DBView DvKaiinIdo
        {
            //get { return dvKaiinIdo; }
            set { dvKaiinIdo = CreateChildView(value); } // DlgEntry画面でBindするため、受取ったDBViewを引数にnewして別Viewを準備(DataTableは同じ)
        }
        /// <summary>
        /// 異動情報Grid
        /// </summary>
        SGridDB sgrid_ido;

        /// <summary>
        /// Enter・Tab でフォーカスを移す順番。初回描画処理で、一覧の準備が終わってから作る
        /// </summary>
        AppSFocusOrder focusOrder; //¶ 2026/12/07 CC

        /// <summary>
        /// 指定医のチェックを行から読み込んでいる最中か。この間は、チェックが変わっても行へ書き込まない
        /// </summary>
        bool fetchingIryoShiteii; //¶ 2026/12/31 CC （QA-056・057）

        /// <summary>
        /// 会費の一覧（医師会・参加医会）で、ほかの行と同じ会費が入力されたので、空にしたか。登録の検査（<see cref="validateRow"/>）で使う
        /// </summary>
        bool clearedDuplicateKaihi; //¶ 2026/12/30 CC （QA-015）

        /// <summary>
        /// 医師会の会費の一覧に出す会費の条件。行の医会区分（日医・県医・市医）ごとに、画面を表示したときに決めておく（<see cref="getIshikaiKaihiFilter"/>）
        /// </summary>
        readonly Dictionary<eTypeIkai, string> ishikaiKaihiFilters = new Dictionary<eTypeIkai, string>(); //¶ 2026/12/31 CC （QA-007）

        /// <summary>
        /// 起動時のレコード状態
        /// </summary>
        DataRow srcrow = null;
        /// <summary>
        /// 編集するレコード
        /// </summary>
        DataRow editrow = null;
        /// <summary>
        /// 画面を表示したときの、編集するレコードの内容（閉じるときに、入力があったかを調べるのに使う）
        /// </summary>
        RowSnapshot shownrow = null;
        /// <summary>
        /// 画面を表示したときの、一覧の行の内容（同じく、一覧に入力があったかを調べるのに使う）
        /// </summary>
        string shownChildren = null;

        /// <summary>
        /// 画面間連携用レコード
        /// </summary>
        public DataRow Row
        {
            get
            {
                return editrow;
            }
            set
            {
                srcrow = value;
                if (this.Mode == eMode.Add)
                {
                    editrow = srcrow;
                }
                else
                {
                    editrow = srcrow.Table.NewRow();
                    AppDb.CopyDataRow(srcrow, editrow);
                }
            }
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormKaiin2_DlgEntry()
        {
            InitializeComponent();

            // 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);

            Mode = eMode.Add;
        }

        /// <summary>
        /// キーダウン処理
        /// </summary>
        protected override void FormFrame_KeyDown(object sender, KeyEventArgs e)
        {
            //■ ファンクションキーの標準ショートカットの抑止
            e.Handled = base.Patcher_CheckShortcutForKillingWindowsAction(e.KeyCode, e.Alt);

            // 処理が必要かどうかチェック（一覧・カレンダーを開いている間の Enter などは、コントロールが使う）
            if (base.CheckEnabledFormKeyPreview(e.KeyCode) == true)
            {
                return;
            }
            if (this.ActiveControl == null)
            {
                return;
            }
            if (focusOrder == null)
            {
                // 初回描画処理が終わる前（グリッドの準備がまだ）
                base.FormFrame_KeyDown(sender, e);
                return;
            }

            //¶ 2026/12/07 CC ここから Enter・Tab でのフォーカスの移動を、移る順番の表（focusOrder）で行うようにした
            switch (e.KeyCode)
            {
                case Keys.Enter:
                    if (e.Control == true)
                    {
                        break;
                    }
                    if (iMemo.Focused == true)
                    {
                        //¶ 2026/12/11 CC 備考（複数行）での Enter・Shift+Enter は改行。次の項目へは Tab で移る
                        return;
                    }
                    if (this.ActiveControl == grid_Ido && dvKaiinIdo.Count > 0)
                    {
                        // 異動情報の一覧での Enter は、指している行の訂正
                        rowEditIdo();
                        return;
                    }
                    if (focusOrder.Move(!e.Shift, true) == true)
                    {
                        e.Handled = true;
                        return;
                    }
                    break;

                case Keys.Tab:
                    // ここに来る Tab は、一覧と、一覧のセルの入力欄でのもの（ほかの入力欄での Tab は、ProcessDialogKey に来る）
                    if (e.Control == false && e.Alt == false && focusOrder.Move(!e.Shift, false) == true)
                    {
                        e.Handled = true;
                        e.SuppressKeyPress = true;
                        return;
                    }
                    break;
            }
            //¶ 2026/12/07 CC ここまで

            base.FormFrame_KeyDown(sender, e); // 条件合致しない場合、親のメソッド実行
        }

        //¶ 2026/12/11 CC 備考（複数行）では、Enter の文字を捨てずに入力欄へ渡す（基底は、フォーカス移動後の音を消すために Enter を処理済みにする）
        /// <summary>
        /// キープレス処理
        /// </summary>
        protected override void FormFrame_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (iMemo.Focused == true)
            {
                return;
            }

            base.FormFrame_KeyPress(sender, e);
        }

        //¶ 2026/12/07 CC ここから Tab でのフォーカスの移動
        /// <summary>
        /// Tab でのフォーカスの移動を、Enter と同じ順番（focusOrder）で行う
        /// </summary>
        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (focusOrder != null
                && (keyData & Keys.KeyCode) == Keys.Tab
                && (keyData & (Keys.Control | Keys.Alt)) == Keys.None
                && base.CheckEnabledFormKeyPreview(Keys.Tab) == false
                && focusOrder.Move((keyData & Keys.Shift) == Keys.None, false) == true)
            {
                return true;
            }

            return base.ProcessDialogKey(keyData);
        }
        //¶ 2026/12/07 CC ここまで

        /// <summary>
        /// フォームロード
        /// </summary>
        protected override void FormFrame_Load(object sender, EventArgs e)
        {
            string title = "：追加";

            switch(Mode)
            {
                case eMode.Edit:
                    title = "：訂正";
                    break;

                case eMode.Copy:
                    title = "：コピー追加";
                    break;

                case eMode.Rejoin:
                    title = "：追加(再入会)";
                    break;
            }

            this.Text += title;

            //¶ 2026/12/07 CC タイトルバーだけでは気づきにくいので、見出しの行にもモードを表示する
            setModeHeader();

            base.FormFrame_Load(sender, e);
        }

        /// <summary>
        /// 見出しの行に、モードの名前と説明を表示します。
        /// 追加・コピー追加・再入会はモード名に色を付け、訂正は色を付けません（色が付いていれば新しい会員の登録だと分かるようにする）。
        /// </summary>
        void setModeHeader()
        {
            string info = "";
            System.Drawing.Color modeColor = System.Drawing.Color.Empty;

            switch (Mode)
            {
                case eMode.Add:
                    lblMode.Text = "追加";
                    modeColor = System.Drawing.Color.FromArgb(46, 139, 87);
                    info = "新しい会員を登録します";
                    break;

                case eMode.Copy:
                    lblMode.Text = "コピー追加";
                    modeColor = System.Drawing.Color.FromArgb(217, 130, 43);
                    info = $"コピー元：{SourceKaiin}　　本人の情報（氏名・連絡先・生年月日・医籍・学歴・口座・経歴・備考）は引き継ぎません"; //¶ 2026/12/22 CC 引き継がない項目を明示した（ラベルの幅に収まるよう、元の文より短くしてある）
                    break;

                case eMode.Rejoin:
                    lblMode.Text = "再入会";
                    modeColor = System.Drawing.Color.FromArgb(122, 79, 181);
                    info = $"退会した会員：{SourceKaiin}　　同じ人を、新しい会員データとして登録します（異動情報を引き継ぎます）";
                    break;

                default:
                    lblMode.Text = "訂正";
                    break;
            }

            if (modeColor.IsEmpty == false)
            {
                lblMode.BackColor = modeColor;
                lblMode.ForeColor = System.Drawing.Color.White;
            }

            //¶ 2026/12/15 CC モード名は SLabel にした（訂正のときの青い札が、画面の配色の色相の設定（ComponentSUI.SColor）に合わせて変わるように）。
            //¶ 2026/12/15 CC 幅は、AutoWidth で文字列に合わせて決まる（Designer）

            //¶ 2026/12/07 CC 説明は、モード名のすぐ右から画面の右端まで（モード名の幅が文字数で変わるため、ここで位置を決める）
            //¶ 2026/12/07 CC 訂正では説明を出さないので、ラベルごと隠す（透明なラベルでも、下に重なる最終更新の表示を隠してしまうため）
            lblModeInfo.Text = info;
            lblModeInfo.Visible = (info != "");
            lblModeInfo.Left = lblMode.Right + 12;
            lblModeInfo.Width = this.ClientSize.Width - lblModeInfo.Left - 10;
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            // 訂正の場合、最終更新の情報表示
            if (Mode == eMode.Edit)
            {
                t_kaiin tmprow = new t_kaiin(editrow);
                oLastUpdate.Text = tmprow.LastUpdate_Null == null ? "" : $"{tmprow.LastUpdate:yyyy/MM/dd HH:mm}"; // 最終更新日時
                Tanto tt = AppGlobal.Tantos.Get(Cast.Int(tmprow.LastUpdateUser_Null));
                // 該当情報が存在したら名称をreturn
                if (tt != null)
                {
                    oLastUpdateUser.Text = tt.Name;
                }
                else
                {
                    oLastUpdateUser.Text = null;
                }
            }
            else
            {
                lblLastUpdate.Visible = false;
                oLastUpdate.Visible = false;
                oLastUpdateUser.Visible = false;
            }

            // 卒業年月・修了年月・学位取得年月は、年月で入力する（デザイナーで、DateFormat に YearMonth を指定してある）

            // コンボボックスの作成
            // enumから
            AppSCombo.SetComboBox(iSex, enumKbn.DSex); // 性別
            AppSCombo.SetComboBox(iKaiinKbn, enumKbn.DTypeKaiin); // 会員区分
            AppSCombo.SetComboBox(iZaiseki, enumKbn.DTypeZaiseki, (int)eTypeZaiseki.None); // 在籍区分
            AppSCombo.SetComboBox(iTaikaiJiyu, enumKbn.DTypeTaikaiJiyu); // 退会事由
            AppSCombo.SetComboBox(iKozaType1, enumKbn.DTypeKoza); // 銀行 口座区分 空欄選択あり
            AppSCombo.SetComboBox(iKozaType2, enumKbn.DTypeKoza);
            AppSCombo.SetComboBox(iKozaType3, enumKbn.DTypeKoza);
            AppSCombo.SetComboBox(iGenmen, enumKbn.DTypeGenmen); // 会費減免事由

            // iSearch
            dvIryoKikan = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_iryokikan)); // 下で会員IDフィルタし情報表示に使うdv
            dvIryoKikanCmb = new DBView(dvIryoKikan); // DBViewを複製(フィルタかけない版)
            AppSTableCombo.SetComboBox_IryoKikan(iIryoKikan, dvIryoKikanCmb); // 医療機関コード

            dvIshikai = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_ishikai));
            AppSTableCombo.SetComboBox_Ishikai(iIshikaiIdomae, dvIshikai); // 異動前医師会
            AppSTableCombo.SetComboBox_Ishikai(iIshikaiIdosaki, dvIshikai); // 異動先医師会

            dvShisetsugyomu = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_shisetsugyomu));
            AppSTableCombo.SetComboBox_Shisetsugyomu(iIryoShisetsugyomu, dvShisetsugyomu); // 医療 - 施設・業務

            dvShinryo = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_shinryoka)); // ※下記の担当診療GridのiSearchでも利用
            AppSTableCombo.SetComboBox_Shinryoka(iTantoMainKamoku, dvShinryo); // 診療科目(主担当)

            // 手動
            setBoolCombo(iBunshoSofu, "施設", "自宅"); // 文書送付先
            setBoolCombo(iFaxSofu, "施設", "自宅"); // FAX送付先
            setBoolCombo(iKaihiUchiwake, "不要", "必要"); // 月別会費内訳

            sctl = new SControlDB(this, getDataRow, AppGlobal.DB.DBZipCode);

            sctl.Add(new SControlDBText(t_kaiin.FCD_Kaiin, iCode)); // 会員コード
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_Mail1, iMail1)); // メールアドレス
            sctl.Add(new SControlDBNumber(t_kaiin.FKaiin_IsekiTorokuNo, iIsekiTourokuNo)); // 医籍登録番号
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateIsekiToroku, iIsekiTorokuDate)); // 医籍登録年月日
            sctl.Add(new SControlDBRuby(
                new string[] {
                                t_kaiin.FKaiin_Name,    // 氏名
                                t_kaiin.FKaiin_NameKana // 氏名カナ
                },
                new STextBox[] {
                                iName,
                                iNameFurigana
                }
            ));
            sctl.Add(new SControlDBRuby(
                new string[] {
                                t_kaiin.FKaiin_NameOld,    // 旧氏名
                                t_kaiin.FKaiin_NameKanaOld // 氏名カナ
                },
                new STextBox[] {
                                iNameOld,
                                iNameFuriganaOld
                }
            ));
            sctl.Add(new SControlDBPostAddr(
                new string[]{
                                t_kaiin.FKaiin_Post, // 郵便番号
                                t_kaiin.FKaiin_Addr1 // 住所1
                },
                new STextBox[]{
                                iPost1,
                                iPost2,
                                iAddr1
                }
            ));
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_Addr2, iAddr2)); // 住所2
            sctl.Add(new SControlDBHyphenSplit(t_kaiin.FKaiin_Tel1, new STextBox[] { iTel1_1, iTel1_2, iTel1_3 })); // 電話番号
            sctl.Add(new SControlDBHyphenSplit(t_kaiin.FKaiin_Tel2, new STextBox[] { iTel2_1, iTel2_2, iTel2_3 })); // 携帯電話番号
            sctl.Add(new SControlDBHyphenSplit(t_kaiin.FKaiin_Fax, new STextBox[] { iFax_1, iFax_2, iFax_3 })); // FAX
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateBirth, iBirthday)); // 生年月日
            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_Sex, iSex)); // 性別

            sctl.Add(new SControlDBText(t_kaiin.FKaiin_ShusshinKo, iShusshinKou)); // 出身校
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateSotsugyo, iSotsugyoNengetsu)); // 卒業年月
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_ShusshinIn, iShusshinDaigakuin)); // 出身校(大学院)
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateShuryo, iShuryoNengetsu)); // 修了年月
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateShutokuGakui, iGakuiNengetsu)); // 学位取得年月
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateToroku, iTorokuDate)); // 登録日
            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_TypeKaiin, iKaiinKbn)); // 会員区分
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateNyukai, iNyukaiDate)); // 入会年月日
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateShonin, iShoninDate)); // 承認日
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateShinsei, iShinseiDate)); // 申請年月日

            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_TypeZaiseki, iZaiseki)); // 在籍区分
            sctl.Add(new SControlDBCombo(t_kaiin.FID_Ishikai_Idomae, iIshikaiIdomae)); // 異動前医師会

            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_TypeGenmen, iGenmen)); // 会費減免事由

            // 医師会会員Grid準備
            // ■コントロール設定
            // コンボボックス
            AppSCombo.SetComboBox(iIshikaiShiharai, enumKbn.DShiharai, (int)eShiharai.None); // 支払方法

            //¶ 2026/12/30 CC 一覧に出す会費に、この会員が使っている「表示しない」の会費も入れる（QA-055）。
            //¶ 2026/12/30 CC 開いた時点のものに決めておくので、別の会費に変えた後も、元の会費を選び直せる。参加医会の一覧（dvKaihi）でも使う
            string listedKaihi = getListedKaihiFilter();

            dvIkai = new DBView(AppGlobal.Kaihis.DbView); // 念のためdvKaihiと合わせてFillから変更
            dvIkai.RowFilterQuery($"{listedKaihi} AND {t_kaihi.FKaihi_KaihiType} = {(int)eTypeKaihi.Ishikai}"); // 会費区分1
            dvIkai.SortQuery($"{ t_kaihi.FCD_Kaihi}");
            AppSTableCombo.SetComboBox_Kaihi(iIshikai, dvIkai); // 医師会会員区分

            //¶ 2026/12/31 CC 一覧に出す会費を、行の日医・県医・市医で絞る（QA-007）。行を読み込むとき（ishikaiFetchRunEx）に、その行の条件へ切り替える
            foreach (eTypeIkai ikai in new eTypeIkai[] { eTypeIkai.Nichii, eTypeIkai.Keni, eTypeIkai.Shii })
            {
                ishikaiKaihiFilters[ikai] = getIshikaiKaihiFilter(ikai, dvIkai.RowFilter);
            }

            // ■Grid設定
            // 列ごとに、セルに重ねて入力するコントロール（InputControl）と、入力欄を移る順番（InputTabIndex）を指定する
            sgrid_kaihiIshikai = new SGridDB(grid_KaihiIshikai, this);
            AppSGrid.SetInputMarquee(sgrid_kaihiIshikai); // 入力できる一覧なので、指しているセルを枠で囲む

            sgrid_kaihiIshikai.Add(new SGridDBText(t_kaiin_kaihi.FKaihiTypeIkai, "会員区分", 102, SGridDBCellDisp.Center)
            {
                UnboundFetch = ubTypeIshikai, // 名称変換
            });
            //¶ 2026/12/15 CC 支払方法の幅を 100 に詰めたので、医師会名称が残りの幅を使う（それまでは 300）
            sgrid_kaihiIshikai.Add(new SGridDBText(t_kaiin_kaihi.FID_Kaihi, "医師会名称", 0.0f, SGridDBCellDisp.Left)
            {
                UnboundFetch = ubIkaiNameIshikai, // ID→名称変換
                InputControl = iIshikai,
                ClearByDeleteKey = false, // グリッドの上の Delete・BackSpace で、項目を空にしない（C1 版と同じ動き）
                InputTabIndex = 0,
            });
            //¶ 2026/12/15 CC 入力欄（コンボ）の表示に合わせて左寄せにし、幅を詰めた（それまでは中央寄せで、残りの幅）
            sgrid_kaihiIshikai.Add(new SGridDBText(t_kaiin_kaihi.FKaihiShiharai, "支払方法", 100, SGridDBCellDisp.Left)
            {
                UnboundFetch = ubShiharaiHohoIshikai, // 名称変換
                InputControl = iIshikaiShiharai,
                ClearByDeleteKey = false, // グリッドの上の Delete・BackSpace で、項目を空にしない（C1 版と同じ動き）
                InputTabIndex = 1,
            });

            sgrid_kaihiIshikai.EndAdd(dvKaiinKaihiIshikai);

            // コントロールのDBバインド
            //¶ 2026/12/31 CC 行を返す関数ではなく、一覧を渡す。入力中に行が消えるなどして、指している行が変わったとき、打った値を別の行へ書き戻さない（QA-063）。
            //¶ 2026/12/31 CC 行が変わったときに入力欄を読み直すのも、SControlDB が行う
            sctl_kaihiIshikai = new SControlDB(this, sgrid_kaihiIshikai);
            sctl_kaihiIshikai.Add(new SControlDBCombo(t_kaiin_kaihi.FID_Kaihi, iIshikai)
            {
                FetchRunEx = ishikaiFetchRunEx,   //¶ 2026/12/31 CC 一覧に出す会費を、行の日医・県医・市医で絞る（QA-007）
                UpdateRunEx = ishikaiUpdateRunEx, //¶ 2026/12/30 CC ほかの行と同じ会費は入れさせない（QA-015）
            }); // 医師会ID
            sctl_kaihiIshikai.Add(new SControlDBCombo(t_kaiin_kaihi.FKaihiShiharai, iIshikaiShiharai)); // 支払方法
            sctl_kaihiIshikai.EndAdd(AppSControlRule.Rule);

            changeFilterKaihiIshikai(); // 表示中会員の情報のみへフィルタ
            sctl_kaihiIshikai.FetchRow(); // コントロール値セット(グリッド初期表示値) //¶ 2026/12/31 CC 絞り込みで、指している行が入れ替わったので、読み直す（QA-063）

            // --タブ1--
            sctl.Add(new SControlDBCombo(t_kaiin.FID_Shinryoka_Main, iTantoMainKamoku)); // 診療科目(主)

            // 医療機関
            sctl.Add(new SControlDBCombo(t_kaiin.FID_Iryokikan, iIryoKikan)); // 医療機関コード
            sctl.Add(new SControlDBCombo(t_kaiin.FID_ShisetsuGyomu, iIryoShisetsugyomu)); // 施設・業務
            // 指定医chkbox → バインドでなく個別に対応(fetchIryoShiteii())
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_ShiteiiEtc, iIryoShiteiiEtc)); // 指定医:その他入力欄

            // --タブ2--
            // 銀行
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankCode1, iBankCD1)); // 銀行コード
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankShitenCode1, iShitenCD1)); // 支店コード
            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_BankKozaType1, iKozaType1)); // 口座区分
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankKozaNo1, iKozaNo1)); // 口座番号
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankKozaName1, iKozaName1)); // 口座名義
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankCode2, iBankCD2));
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankShitenCode2, iShitenCD2));
            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_BankKozaType2, iKozaType2));
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankKozaNo2, iKozaNo2));
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankKozaName2, iKozaName2));
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankCode3, iBankCD3));
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankShitenCode3, iShitenCD3));
            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_BankKozaType3, iKozaType3));
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankKozaNo3, iKozaNo3));
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_BankKozaName3, iKozaName3));

            // --タブ3--
            // 退会
            sctl.Add(new SControlDBDate(t_kaiin.FKaiin_DateTaikai, iTaikaiDate)); // 退会年月日
            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_TypeTaikaiJiyu, iTaikaiJiyu)); // 退会事由
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_TaikaiEtcmemo, iTaikaiJiyuEtc)); // 退会事由その他
            sctl.Add(new SControlDBCombo(t_kaiin.FID_Ishikai_Idosaki, iIshikaiIdosaki)); // 異動先医師会

            // 処理区分
            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_BunshoSofusaki, iBunshoSofu)); // 文書送付先
            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_FaxSofusaki, iFaxSofu)); // FAX送付先
            sctl.Add(new SControlDBText(t_kaiin.FKaiin_Memo, iMemo)); //¶ 2026/12/11 CC 備考（複数行の自由記述）
            sctl.Add(new SControlDBCombo(t_kaiin.FKaiin_KaihiUchiwake, iKaihiUchiwake)); // 月別会費内訳

            sctl.EndAdd(AppSControlRule.Rule);

            // 医療機関情報-指定医
            // 指定医情報チェックボックスのTag値設定
            iIryoShiteii1.Tag  = AppConst.eShiteii.Hokeni;
            iIryoShiteii2.Tag  = AppConst.eShiteii.Botai;
            iIryoShiteii3.Tag  = AppConst.eShiteii.Seishin;
            iIryoShiteii4.Tag  = AppConst.eShiteii.Seikatsu;
            iIryoShiteii5.Tag  = AppConst.eShiteii.Rosai;
            iIryoShiteii6.Tag  = AppConst.eShiteii.Kekkaku;
            iIryoShiteii7.Tag  = AppConst.eShiteii.Shogai;
            iIryoShiteii8.Tag  = AppConst.eShiteii.Genbaku;
            iIryoShiteii9.Tag  = AppConst.eShiteii.Nanbyo;
            iIryoShiteii10.Tag = AppConst.eShiteii.Etc;

            // 入力させないコントロールの非活性
            iBankName1.Enabled = false; // 銀行名
            iShitenName1.Enabled = false; // 支店名
            iBankName2.Enabled = false; // 銀行名
            iShitenName2.Enabled = false; // 支店名
            iBankName3.Enabled = false; // 銀行名
            iShitenName3.Enabled = false; // 支店名

            //¶ 2026/12/31 CC 指定医が空の会員は、チェックなし（0）にそろえておく。チェックを付けて元に戻したときに、空と 0 の違いで「変更あり」にならないようにするため（QA-056）。
            //¶ 2026/12/31 CC 登録すると 0 が入るのは、これまでと同じ
            if (Row[t_kaiin.FKaiin_Shiteii] == DBNull.Value)
            {
                Row[t_kaiin.FKaiin_Shiteii] = 0;
            }

            // コントロールへDB値セット (中に指定医chkboxセット有)
            rowFetch();

            // 銀行名称1～3表示
            fetchBank();
            fetchShiten();

            // 退会事由コントロール 状態制御
            enabled_iTaikaiJiyuCtl();

            //■ イベントの登録
            iIryoKikan.SelectedValueChanged += iIryoKikan_SelectedValueChanged;
            iBankCD1.TextChanged += iBankCD_TextChanged;
            iBankCD1.MouseDoubleClick += cd_MouseDoubleClick;
            iBankCD2.TextChanged += iBankCD_TextChanged;
            iBankCD2.MouseDoubleClick += cd_MouseDoubleClick;
            iBankCD3.TextChanged += iBankCD_TextChanged;
            iBankCD3.MouseDoubleClick += cd_MouseDoubleClick;
            iShitenCD1.TextChanged += iShitenCD_TextChanged;
            iShitenCD1.MouseDoubleClick += cd_MouseDoubleClick;
            iShitenCD2.TextChanged += iShitenCD_TextChanged;
            iShitenCD2.MouseDoubleClick += cd_MouseDoubleClick;
            iShitenCD3.TextChanged += iShitenCD_TextChanged;
            iShitenCD3.MouseDoubleClick += cd_MouseDoubleClick;
            //¶ 2026/12/04 CC F9（銀行選択）は、口座1～3の銀行コード・支店コードの欄にフォーカスがある間だけ押せるようにする
            foreach (STextBox txt in new STextBox[] { iBankCD1, iShitenCD1, iBankCD2, iShitenCD2, iBankCD3, iShitenCD3 })
            {
                txt.Enter += bankCD_Enter;
                txt.Leave += bankCD_Leave;
            }
            iTaikaiJiyu.SelectedIndexChanged += iTaikaiJiyu_SelectedIndexChanged; // 退会事由cmb
            foreach (SCheckBox chk in getIryoShiteiiChecks())
            {
                chk.CheckedChanged += iIryoShiteii_CheckedChanged; // 医療-指定医chk //¶ 2026/12/31 CC 「その他」だけだったのを、10 個すべてにした（QA-056・057）
            }

            // 医療機関情報準備
            // 医療機関情報バインド（表示するだけ。入力は、医療機関マスタで行う）
            sctl_iryo = new SControlDB(this, getDataRowIryo);

            sctl_iryo.Add(new SControlDBText(t_iryokikan.FIRK_Tsusho, iIryoShisetsuName)); // 通称
            sctl_iryo.Add(new SControlDBText(t_iryokikan.FIRK_TsushoKana, iIryoShisetsuNameKana)); // 通称カナ
            sctl_iryo.Add(new SControlDBHyphenSplit(t_iryokikan.FIRK_Post, new STextBox[] { iIryoPost1, iIryoPost2 })); // 郵便番号
            sctl_iryo.Add(new SControlDBText(t_iryokikan.FIRK_Addr1, iIryoAddr1)); // 住所1
            sctl_iryo.Add(new SControlDBText(t_iryokikan.FIRK_Addr2, iIryoAddr2)); // 住所2
            sctl_iryo.Add(new SControlDBHyphenSplit(t_iryokikan.FIRK_Tel1, new STextBox[] { iIryoTel1_1, iIryoTel1_2, iIryoTel1_3 })); // TEL
            sctl_iryo.Add(new SControlDBHyphenSplit(t_iryokikan.FIRK_Fax1, new STextBox[] { iIryoFax1_1, iIryoFax1_2, iIryoFax1_3 })); // FAX
            SControlDBText txtKaisetsuShutai = new SControlDBText(t_iryokikan.FIRK_KaisetsuShutai, iIryoKaisetsushutai); // 開設主体 (ID→名称へ)
            txtKaisetsuShutai.FetchRunEx = KaisetsuShutaiEx; // 文言変換用メソッドへ
            sctl_iryo.Add(txtKaisetsuShutai);
            SControlDBText txtByoshoUmu = new SControlDBText(t_iryokikan.FIRK_ByoshoUmu, iIryoByoshoUmu); // 病床有無
            txtByoshoUmu.FetchRunEx = ByoshoUmuEx; // 文言変換用メソッドへ
            sctl_iryo.Add(txtByoshoUmu);
            sctl_iryo.Add(new SControlDBNumber(t_iryokikan.FIRK_Kyoka, iIryoByoshoCnt)); // 許可病床数
            sctl_iryo.Add(new SControlDBCheckBox(t_iryokikan.FIRK_Kaigo, iIryoHeisetsu)); // 併設の施設-介護施設
            sctl_iryo.Add(new SControlDBCheckBox(t_iryokikan.FIRK_Etc, iIryoHeisetsuEtc)); // 併設の施設-その他
            sctl_iryo.Add(new SControlDBText(t_iryokikan.FIRK_Memo, iIryoHeisetsuName)); // 併設の施設-その他名称
            SControlDBText txtKumiCode = new SControlDBText(t_iryokikan.FIRK_KumiCode, iIryoKumi); // 組コード
            txtKumiCode.FetchRunEx = KumiCodeEx; // 文言変換用メソッドへ
            sctl_iryo.Add(txtKumiCode);

            sctl_iryo.EndAdd(AppSControlRule.Rule);

            changeFilterIryoKikanShown(); // 表示中会員の情報のみへフィルタ
            rowFetchIryoKikan(); // コントロール値セット

            // 医療機関情報の非活性
            iIryoShisetsuName.Enabled = false;
            iIryoShisetsuNameKana.Enabled = false;
            iIryoPost1.Enabled = false;
            iIryoPost2.Enabled = false;
            iIryoAddr1.Enabled = false;
            iIryoAddr2.Enabled = false;
            iIryoTel1_1.Enabled = false;
            iIryoTel1_2.Enabled = false;
            iIryoTel1_3.Enabled = false;
            iIryoFax1_1.Enabled = false;
            iIryoFax1_2.Enabled = false;
            iIryoFax1_3.Enabled = false;
            iIryoKaisetsushutai.Enabled = false;
            iIryoByoshoUmu.Enabled = false;
            iIryoByoshoCnt.Enabled = false;
            iIryoHeisetsu.Enabled = false;
            iIryoHeisetsuEtc.Enabled = false;
            iIryoHeisetsuName.Enabled = false;
            iIryoKumi.Enabled = false;

            //-----担当診療科目Grid準備-----
            // ■コントロール設定
            // コンボボックス
            AppSTableCombo.SetComboBox_Shinryoka(iTantoKamoku, dvShinryo); // iSearch

            // ■Grid設定
            sgrid_shinryo = new SGridDB(grid_Sinryo, this);
            AppSGrid.SetInputMarquee(sgrid_shinryo); // 入力できる一覧なので、指しているセルを枠で囲む

            sgrid_shinryo.Add(new SGridDBText(t_kaiin_shinryoka.FID_Shinryoka, "名称", 0.0f, SGridDBCellDisp.Left)
            {
                UnboundFetch = ubShinryokaName, // ID→名称変換
                InputControl = iTantoKamoku,
                ClearByDeleteKey = false, // グリッドの上の Delete・BackSpace で、項目を空にしない（C1 版と同じ動き）
                InputTabIndex = 1,
            });

            sgrid_shinryo.EndAdd(dvKaiinShinryo);

            // コントロールのDBバインド
            sctl_shinryo = new SControlDB(this, sgrid_shinryo); //¶ 2026/12/31 CC 一覧を渡す（QA-063）
            sctl_shinryo.Add(new SControlDBCombo(t_kaiin_shinryoka.FID_Shinryoka, iTantoKamoku));
            sctl_shinryo.EndAdd(AppSControlRule.Rule);

            // イベント登録
            btnKamokuAdd.Click += btnKamokuAdd_Click;
            btnKamokuDel.Click += btnKamokuDel_Click;
            dvKaiinShinryo.RowFetchDemand += dvKaiinShinryo_RowFetchDemand;

            changeFilterShinryoka(); // 表示中会員の情報のみへフィルタ
            sctl_shinryo.FetchRow(); // コントロール値セット(グリッド初期表示値) //¶ 2026/12/31 CC 絞り込みで、指している行が入れ替わったので、読み直す（QA-063）

            //-----所属学会Grid準備-----
            // ■コントロール設定
            // コンボボックス
            dvGakkai = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_gakkai));
            AppSTableCombo.SetComboBox_Gakkai(iSyozokuGakkai, dvGakkai); // iSearch

            // ■Grid設定
            sgrid_gakkai = new SGridDB(grid_Gakkai, this);
            AppSGrid.SetInputMarquee(sgrid_gakkai); // 入力できる一覧なので、指しているセルを枠で囲む

            sgrid_gakkai.Add(new SGridDBText(t_kaiin_gakkai.FID_Gakkai, "名称", 0.0f, SGridDBCellDisp.Left)
            {
                UnboundFetch = ubGakkaiName, // ID→名称変換
                InputControl = iSyozokuGakkai,
                ClearByDeleteKey = false, // グリッドの上の Delete・BackSpace で、項目を空にしない（C1 版と同じ動き）
                InputTabIndex = 1,
            });

            sgrid_gakkai.EndAdd(dvKaiinGakkai);

            // コントロールのDBバインド
            sctl_gakkai = new SControlDB(this, sgrid_gakkai); //¶ 2026/12/31 CC 一覧を渡す（QA-063）
            sctl_gakkai.Add(new SControlDBCombo(t_kaiin_gakkai.FID_Gakkai, iSyozokuGakkai));
            sctl_gakkai.EndAdd(AppSControlRule.Rule);

            // イベント登録
            btnGakkaiAdd.Click += btnGakkaiAdd_Click;
            btnGakkaiDel.Click += btnGakkaiDel_Click;
            dvKaiinGakkai.RowFetchDemand += dvKaiinGakkai_RowFetchDemand;

            changeFilterGakkai(); // 表示中会員の情報のみへフィルタ
            sctl_gakkai.FetchRow(); // コントロール値セット(グリッド初期表示値) //¶ 2026/12/31 CC 絞り込みで、指している行が入れ替わったので、読み直す（QA-063）

            //-----参加医会Grid準備-----
            // ■コントロール設定
            // コンボボックス
            AppSCombo.SetComboBox(iShiharai, enumKbn.DShiharai, (int)eShiharai.None); // 支払方法

            dvKaihi = new DBView(AppGlobal.Kaihis.DbView); // iサーチ内でテーブル外項目を利用するためFillから変更
            dvKaihi.RowFilterQuery($"{listedKaihi} AND {t_kaihi.FKaihi_KaihiType} IN ({(int)eTypeKaihi.Ikai}, {(int)eTypeKaihi.Group})"); // 会費区分2,3
            dvKaihi.SortQuery($"{t_kaihi.FCD_Kaihi}");
            AppSTableCombo.SetComboBox_Kaihi2(iSankaIkai, dvKaihi); // iSearch 参加医会

            // ■Grid設定
            sgrid_kaihi = new SGridDB(grid_Kaihi, this);
            AppSGrid.SetInputMarquee(sgrid_kaihi); // 入力できる一覧なので、指しているセルを枠で囲む

            //¶ 2026/12/15 CC 支払方法の幅を 100 に決めたので、名称が残りの幅を使う（それまでは 250）
            sgrid_kaihi.Add(new SGridDBText(t_kaiin_kaihi.FID_Kaihi, "名称", 0.0f, SGridDBCellDisp.Left)
            {
                UnboundFetch = ubIkaiName, // ID→名称変換
                InputControl = iSankaIkai,
                ClearByDeleteKey = false, // グリッドの上の Delete・BackSpace で、項目を空にしない（C1 版と同じ動き）
                InputTabIndex = 1,
            });
            //¶ 2026/12/11 CC 「宛名出力」（宛名ラベルの優先順）の列は削除した（2026/12/10 の打合せで不要になった）。テーブルの列 KaihiAtenaPrtNo は残している
            //¶ 2026/12/15 CC 医師会会費の一覧と同じく、入力欄（コンボ）の表示に合わせて左寄せにし、幅を 100 にした（それまでは中央寄せで、残りの幅）
            sgrid_kaihi.Add(new SGridDBText(t_kaiin_kaihi.FKaihiShiharai, "支払方法", 100, SGridDBCellDisp.Left)
            {
                UnboundFetch = ubShiharaiHoho, // 名称変換
                InputControl = iShiharai,
                ClearByDeleteKey = false, // グリッドの上の Delete・BackSpace で、項目を空にしない（C1 版と同じ動き）
                InputTabIndex = 2,
            });

            sgrid_kaihi.EndAdd(dvKaiinKaihi);

            // コントロールのDBバインド
            sctl_kaihi = new SControlDB(this, sgrid_kaihi); //¶ 2026/12/31 CC 一覧を渡す（QA-063）
            sctl_kaihi.Add(new SControlDBCombo(t_kaiin_kaihi.FID_Kaihi, iSankaIkai) { UpdateRunEx = sankaIkaiUpdateRunEx }); //¶ 2026/12/30 CC ほかの行と同じ会費は入れさせない（QA-015）
            sctl_kaihi.Add(new SControlDBCombo(t_kaiin_kaihi.FKaihiShiharai, iShiharai));
            sctl_kaihi.EndAdd(AppSControlRule.Rule);

            // イベント登録
            btnKaihiAdd.Click += btnKaihiAdd_Click;
            btnKaihiDel.Click += btnKaihiDel_Click;
            dvKaiinKaihi.RowFetchDemand += dvKaiinKaihi_RowFetchDemand;

            changeFilterKaihi(); // 表示中会員の情報のみへフィルタ
            sctl_kaihi.FetchRow(); // コントロール値セット(グリッド初期表示値) //¶ 2026/12/31 CC 絞り込みで、指している行が入れ替わったので、読み直す（QA-063）

            //-----異動情報Grid準備-----
            // ■Grid設定
            sgrid_ido = new SGridDB(grid_Ido, this);

            //¶ 2026/12/15 CC 1 件を 2 段で表示する（1 段では、事由と詳細が幅に収まらず切れていた）。上段 = 年月日・事由、下段 = 詳細・その他
            //¶ 2026/12/15 CC 列は、登録した順に 2 列ずつ上段・下段になる。見出しは上段の列のものを 1 段だけ描くので、下段の内容も見出しに書く
            //¶ 2026/12/15 CC 上段と下段で列の幅をそろえる（左 140、右は残りの幅）。段の数は EndAdd の前に設定する
            grid_Ido.LinesPerRow = 2;

            // 上段
            sgrid_ido.Add(new SGridDBDate(t_kaiin_ido.FIdoDate, "年月日／詳細", 140)
            {
                CellDisp = SGridDBCellDisp.Left, //¶ 2026/12/15 CC 下段の詳細と頭をそろえるため、左寄せにする（日付の列の既定は中央寄せ）
            });
            sgrid_ido.Add(new SGridDBText(t_kaiin_ido.FIdoJiyuKbn, "事由／その他", 0.0f, SGridDBCellDisp.Left)
            {
                UnboundFetch = ubIdoJiyuKbn, // 名称変換
            });
            // 下段
            sgrid_ido.Add(new SGridDBUnbound(F_IdoDetail, "詳細", ubIdoJiyuDetail, 140, SGridDBCellDisp.Left)); // 利用DB値が1つではないためSGridDBUnboundを使用
            sgrid_ido.Add(new SGridDBUnbound(F_IdoDetailMemo, "その他", ubIdoJiyuDetailMemo, 0.0f, SGridDBCellDisp.Left));

            sgrid_ido.EndAdd(dvKaiinIdo);

            // イベント登録
            btnIdoAdd.Click += btnIdoAdd_Click;
            btnIdoEdit.Click += btnIdoEdit_Click;
            btnIdoDel.Click += btnIdoDel_Click;
            grid_Ido.MouseDoubleClick += grid_Ido_MouseDoubleClick; // 編集へ
            dvKaiinIdo.RowFetchDemand += dvKaiinIdo_RowFetchDemand;

            changeFilterIdo(); // 表示中会員の情報のみへフィルタ

            //¶ 2026/12/07 CC ここから Enter・Tab でフォーカスを移す順番。一覧は、行の最初と最後の入力列の番号を渡す
            AppSFocusOrder order = new AppSFocusOrder(this);
            order.Add(
                iNyukaiDate, iShoninDate, iShinseiDate, iCode, iMail1, iIsekiTourokuNo, iIsekiTorokuDate,
                iName, iNameFurigana, iNameOld, iNameFuriganaOld,
                iPost1, iPost2, iAddr1, iAddr2,
                iTel2_1, iTel2_2, iTel2_3, iTel1_1, iTel1_2, iTel1_3, iFax_1, iFax_2, iFax_3,
                iBirthday, iSex, iShusshinKou, iSotsugyoNengetsu, iShusshinDaigakuin, iShuryoNengetsu, iGakuiNengetsu,
                iKaiinKbn, iZaiseki, iIshikaiIdomae, iGenmen);
            order.AddGrid(sgrid_kaihiIshikai, 1, 2); // 医師会の会費（医師会名称・支払方法）
            //¶ 2026/12/07 CC 情報1
            order.Add(iTantoMainKamoku);
            order.AddGrid(sgrid_shinryo, 0, 0); // 診療科目
            order.Add(
                iIryoKikan, iIryoShisetsuName, iIryoShisetsuNameKana, iIryoPost1, iIryoPost2, iIryoAddr1, iIryoAddr2,
                iIryoTel1_1, iIryoTel1_2, iIryoTel1_3, iIryoFax1_1, iIryoFax1_2, iIryoFax1_3,
                iIryoKaisetsushutai, iIryoByoshoUmu, iIryoByoshoCnt, iIryoHeisetsu, iIryoHeisetsuEtc, iIryoHeisetsuName,
                iIryoShisetsugyomu,
                iIryoShiteii1, iIryoShiteii2, iIryoShiteii3, iIryoShiteii4, iIryoShiteii5,
                iIryoShiteii6, iIryoShiteii7, iIryoShiteii8, iIryoShiteii9, iIryoShiteii10,
                iIryoShiteiiEtc, iIryoKumi);
            //¶ 2026/12/07 CC 情報2
            order.AddGrid(sgrid_kaihi, 0, 1); // 参加医会（名称・支払方法）
            order.Add(
                iBankCD1, iBankName1, iShitenCD1, iShitenName1, iKozaType1, iKozaNo1, iKozaName1,
                iBankCD2, iBankName2, iShitenCD2, iShitenName2, iKozaType2, iKozaNo2, iKozaName2,
                iBankCD3, iBankName3, iShitenCD3, iShitenName3, iKozaType3, iKozaNo3, iKozaName3);
            //¶ 2026/12/07 CC 情報3
            order.AddGrid(sgrid_gakkai, 0, 0); // 所属学会
            order.AddPass(grid_Ido); // 異動情報の一覧は、Enter を訂正に使うので、移る先にしない
            order.Add(
                iTaikaiDate, iTaikaiJiyu, iTaikaiJiyuEtc, iIshikaiIdosaki,
                iBunshoSofu, iKaihiUchiwake, iFaxSofu);
            order.Add(iMemo); //¶ 2026/12/11 CC 備考
            order.Add(iTorokuDate);
            focusOrder = order;
            //¶ 2026/12/07 CC ここまで

            // ここまでに入れた最初の値を控える。閉じるときに、これと比べて、入力があったかを調べる
            shownrow = new RowSnapshot(editrow);
            shownChildren = childRowsText();

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// 値が true / false の 2 つの項目を持つコンボを作って、true の項目を選んでおく
        /// </summary>
        static void setBoolCombo(SComboBox cmb, string trueText, string falseText)
        {
            cmb.BeginUpdate();
            cmb.Items.Clear();
            cmb.AddItem(trueText, true);
            cmb.AddItem(falseText, false);
            cmb.EndUpdate();

            cmb.SelectByValue(true);
        }

        /// <summary>
        /// この会員の、一覧（医師会の会費・診療科目・所属学会・参加医会・異動情報）の行の内容を、1 つの文字列にする。
        /// 閉じるときに、画面を表示したときのものと比べて、一覧に入力があったかを調べるのに使う
        /// （一覧の行は、追加のときなど、この画面を開く前に呼び元が足していることがあるので、テーブルの変更の有無では調べられない）。
        /// </summary>
        string childRowsText()
        {
            StringBuilder sb = new StringBuilder();

            foreach (DBView dv in new DBView[] { dvKaiinKaihiIshikai, dvKaiinShinryo, dvKaiinGakkai, dvKaiinKaihi, dvKaiinIdo })
            {
                sb.Append('[');
                for (int i = 0; i < dv.Count; i++)
                {
                    foreach (object value in dv[i].Row.ItemArray)
                    {
                        sb.Append(Cast.String(value)).Append('\t');
                    }
                    sb.Append('\n');
                }
                sb.Append(']');
            }

            return sb.ToString();
        }

        /// <summary>
        /// 退会事由コンボボックス変更
        /// </summary>
        void iTaikaiJiyu_SelectedIndexChanged(object sender, EventArgs e)
        {
            enabled_iTaikaiJiyuCtl();
        }

        /// <summary>
        /// 退会事由関連コントロール制御
        /// </summary>
        void enabled_iTaikaiJiyuCtl()
        {
            if (iTaikaiJiyu.SelectedIndex == (int)eTypeTaikaiJiyu.Ido)
            {
                iIshikaiIdosaki.Enabled = true; // 退会事由:医師会の異動→活性
            }
            else
            {
                iIshikaiIdosaki.Enabled = false;
            }

            if (iTaikaiJiyu.SelectedIndex == (int)eTypeTaikaiJiyu.Etc)
            {
                iTaikaiJiyuEtc.Enabled = true; // 退会事由:その他→活性
            }
            else
            {
                iTaikaiJiyuEtc.Enabled = false;
            }
        }

        // <summary>
        // 会員区分コンボボックス変更
        // </summary>
        //void iKaiinKbn_SelectedIndexChanged(object sender, EventArgs e)
        //{
        //}

        /// <summary>
        /// 銀行-銀行コード 値変更
        /// </summary>
        private void iBankCD_TextChanged(object sender, EventArgs e)
        {
            fetchBank((STextBox)sender);
            fetchShiten((STextBox)sender);
        }

        /// <summary>
        /// 銀行-支店コード 値変更
        /// </summary>
        private void iShitenCD_TextChanged(object sender, EventArgs e)
        {
            fetchShiten((STextBox)sender);
        }

        /// <summary>
        /// 銀行-銀行コード,支店コード ダブルクリック
        /// </summary>
        private void cd_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            showBankCode((STextBox)sender);
        }

        /// <summary>
        /// 銀行-銀行名,支店名のセット(口座1～3)
        /// </summary>
        void fetchBank()
        {
            BankCode bc;
            string name = "";

            // 銀行名のセット(口座1)
            bc = AppGlobal.BankCodeMg.GetBankCode(Cast.Int(iBankCD1.Text));
            name = "";
            if (bc != null)
            {
                name = bc.Name;
            }
            iBankName1.Text = name;

            // 銀行名のセット(口座2)
            bc = AppGlobal.BankCodeMg.GetBankCode(Cast.Int(iBankCD2.Text));
            name = "";
            if (bc != null)
            {
                name = bc.Name;
            }
            iBankName2.Text = name;

            // 銀行名のセット(口座3)
            bc = AppGlobal.BankCodeMg.GetBankCode(Cast.Int(iBankCD3.Text));
            name = "";
            if (bc != null)
            {
                name = bc.Name;
            }
            iBankName3.Text = name;
        }

        /// <summary>
        /// 銀行-支店名のセット(口座1～3)
        /// </summary>
        void fetchShiten()
        {
            t_bank_code si;
            string name = "";

            // 銀行-支店名のセット(口座1)
            si = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(iBankCD1.Text), Cast.Int(iShitenCD1.Text));
            if (si != null)
            {
                name = BankCodeManager.GetShitenDispName(si);
            }
            iShitenName1.Text = name;

            // 銀行-支店名のセット(口座2)
            si = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(iBankCD2.Text), Cast.Int(iShitenCD2.Text));
            name = "";
            if (si != null)
            {
                name = BankCodeManager.GetShitenDispName(si);
            }
            iShitenName2.Text = name;

            // 銀行-支店名のセット(口座3)
            si = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(iBankCD3.Text), Cast.Int(iShitenCD3.Text));
            name = "";
            if (si != null)
            {
                name = BankCodeManager.GetShitenDispName(si);
            }
            iShitenName3.Text = name;
        }

        /// <summary>
        /// 銀行-銀行名のセット(入力時イベント用)
        /// </summary>
        void fetchBank(STextBox txtbox)
        {
            // 銀行名の取得
            BankCode bc = AppGlobal.BankCodeMg.GetBankCode(Cast.Int(txtbox.Text));
            string name = "";
            if (bc != null)
            {
                name = bc.Name;
            }

            // イベント発生元分岐 文字列セット先決定
            switch (txtbox.Name)
            {
                case "iBankCD1":
                    iBankName1.Text = name;
                    break;
                case "iBankCD2":
                    iBankName2.Text = name;
                    break;
                case "iBankCD3":
                    iBankName3.Text = name;
                    break;
            }
        }

        /// <summary>
        /// 銀行-支店名のセット(入力時イベント用)
        /// </summary>
        void fetchShiten(STextBox txtbox)
        {
            t_bank_code si;
            string name = "";

            // イベント発生元分岐 銀行コード欄の特定やテキストセット先の決定
            switch (txtbox.Name)
            {
                case "iBankCD1":
                case "iShitenCD1":
                    si = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(iBankCD1.Text), Cast.Int(iShitenCD1.Text));
                    if (si != null)
                    {
                        name = BankCodeManager.GetShitenDispName(si);
                    }
                    iShitenName1.Text = name;
                    break;

                case "iBankCD2":
                case "iShitenCD2":
                    si = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(iBankCD2.Text), Cast.Int(iShitenCD2.Text));
                    if (si != null)
                    {
                        name = BankCodeManager.GetShitenDispName(si);
                    }
                    iShitenName2.Text = name;
                    break;

                case "iBankCD3":
                case "iShitenCD3":
                    si = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(iBankCD3.Text), Cast.Int(iShitenCD3.Text));
                    if (si != null)
                    {
                        name = BankCodeManager.GetShitenDispName(si);
                    }
                    iShitenName3.Text = name;
                    break;
            }
        }

        //¶ 2026/12/04 CC F9（銀行選択）の対象になっている欄。銀行コード・支店コードの欄にフォーカスがある間だけ入っている
        STextBox bankFocus;

        /// <summary>
        /// 銀行コード・支店コードの欄にフォーカスが入った: F9（銀行選択）を押せるようにする
        /// </summary>
        private void bankCD_Enter(object sender, EventArgs e)
        {
            bankFocus = (STextBox)sender;
            setSelectBankEnabled(true);
        }

        /// <summary>
        /// 銀行コード・支店コードの欄からフォーカスが出た: F9（銀行選択）を押せなくする
        /// </summary>
        private void bankCD_Leave(object sender, EventArgs e)
        {
            bankFocus = null;
            setSelectBankEnabled(false);
        }

        /// <summary>
        /// F9（銀行選択）を押せるかどうかを切り替える
        /// </summary>
        void setSelectBankEnabled(bool enabled)
        {
            if (funcKeys != null)
            {
                funcKeys.SetEnabled(FuncKaiin_DlgEntry.SelectBank.Key, enabled);
            }
        }

        /// <summary>
        /// F9（銀行選択）: フォーカスがある口座の、銀行コードの選択画面を開く
        /// </summary>
        void selectBank()
        {
            STextBox txtbox = bankFocus;

            if (txtbox == null)
            {
                return;
            }

            showBankCode(txtbox);

            //¶ 2026/12/04 CC 選択画面を閉じた後は、元の欄へフォーカスを戻す（続けて F9 を押せる状態にする）
            if (txtbox.ContainsFocus == false)
            {
                txtbox.Select();
            }
        }

        /// <summary>
        /// 銀行コード選択呼出し
        /// </summary>
        void showBankCode(STextBox txtbox)
        {
            t_kaiin xrow = new t_kaiin(editrow);
            FormSelectorBankCode2 frm = new FormSelectorBankCode2();

            // イベント発生元分岐 銀行コード欄の特定やテキストセット先の決定
            switch (txtbox.Name)
            {
                case "iBankCD1":
                case "iShitenCD1":
//					FormSelectorBankCode2 frm = new FormSelectorBankCode2();
                    frm.SelectedBankCode = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(iBankCD1.Text), Cast.Int(iShitenCD1.Text));
//					frm.SelectedBankCode = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(xrow.Kaiin_BankCode1_Null), Cast.Int(xrow.Kaiin_BankShitenCode1_Null));
                    frm.ShowDialog();
                    if (frm.FormCloseReason == FormCloseReason.Exec)
                    {
                        xrow.Kaiin_BankCode1 = frm.SelectedBankCode.BCD_Code;
                        xrow.Kaiin_BankShitenCode1 = frm.SelectedBankCode.BCD_CodeShiten;

                        rowFetch();
                    }
                    break;

                case "iBankCD2":
                case "iShitenCD2":
                    frm.SelectedBankCode = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(iBankCD2.Text), Cast.Int(iShitenCD2.Text));
                    frm.ShowDialog();
                    if (frm.FormCloseReason == FormCloseReason.Exec)
                    {
                        xrow.Kaiin_BankCode2 = frm.SelectedBankCode.BCD_Code;
                        xrow.Kaiin_BankShitenCode2 = frm.SelectedBankCode.BCD_CodeShiten;

                        rowFetch();
                    }
                    break;

                case "iBankCD3":
                case "iShitenCD3":
                    frm.SelectedBankCode = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(iBankCD3.Text), Cast.Int(iShitenCD3.Text));
                    frm.ShowDialog();
                    if (frm.FormCloseReason == FormCloseReason.Exec)
                    {
                        xrow.Kaiin_BankCode3 = frm.SelectedBankCode.BCD_Code;
                        xrow.Kaiin_BankShitenCode3 = frm.SelectedBankCode.BCD_CodeShiten;

                        rowFetch();
                    }
                    break;
            }

            frm.Dispose();
        }

        // --医師会会員Grid--
        /// <summary>
        ///  Enum値より、Gridに医会区分名を表示します。
        /// </summary>
        string ubTypeIshikai(SGridDBColumn col, int row)
        {
            t_kaiin_kaihi xrow = new t_kaiin_kaihi(dvKaiinKaihiIshikai[row]);

            if (enumKbn.DTypeIkai.ContainsKey((int)xrow.KaihiTypeIkai) == true)
            {
                return enumKbn.DTypeIkai[(int)xrow.KaihiTypeIkai];
            }

            return null;
        }

        /// <summary>
        /// IDを基に、Gridに医会名を表示します。
        /// </summary>
        string ubIkaiNameIshikai(SGridDBColumn col, int row)
        {
            t_kaiin_kaihi xrow = new t_kaiin_kaihi(dvKaiinKaihiIshikai[row]);

            Kaihi kh = AppGlobal.Kaihis.Get(xrow.ID_Kaihi);

            string name = "";
            if (kh != null)
            {
                name = kh.XRow.Kaihi_Name;
            }

            return name;
        }

        /// <summary>
        /// Enum値より、Gridに支払方法名を表示します。
        /// </summary>
        string ubShiharaiHohoIshikai(SGridDBColumn col, int row)
        {
            t_kaiin_kaihi xrow = new t_kaiin_kaihi(dvKaiinKaihiIshikai[row]);
            //			eShiharai hoho = Cast.Enumelate<eShiharai>(xrow.KaihiShiharai_Null, eShiharai.None);
            //			Kaihi kh = AppGlobal.Kaihis.Get(xrow.ID_Kaihi);

            if (enumKbn.DShiharai.ContainsKey((int)xrow.KaihiShiharai) == true)
            {
                return enumKbn.DShiharai[(int)xrow.KaihiShiharai];
            }

            return null;
        }

        //¶ 2026/12/30 CC 追加（QA-055）
        /// <summary>
        /// 会費の一覧（医師会・参加医会）に出す会費の条件を返します。「表示する」の会費と、この会員がいま使っている会費です。
        /// </summary>
        /// <remarks>
        /// 使っている会費が一覧に無いと、入力欄（STableComboBox）はその会費を表せず、Tab で通っただけで会費が消える。
        /// </remarks>
        /// <returns>会費の表（t_kaihi）の条件。ほかの条件と AND でつなげるよう、かっこで囲んである</returns>
        string getListedKaihiFilter()
        {
            t_kaiin tmprow = new t_kaiin(editrow);
            List<int> usedIds = new List<int>();

            // 医師会と参加医会の行は、同じ表（t_kaiin_kaihi）にある
            foreach (DataRow row in dvKaiinKaihi.DataTable.Select($"{t_kaiin_kaihi.FID_Kaiin} = {tmprow.ID_Kaiin}"))
            {
                int id = Cast.Int(row[t_kaiin_kaihi.FID_Kaihi]); // 会費を選んでいない行は 0
                if (id != 0 && usedIds.Contains(id) == false)
                {
                    usedIds.Add(id);
                }
            }

            if (usedIds.Count == 0)
            {
                return $"({t_kaihi.FKaihi_SearchUsed} = TRUE)";
            }
            return $"({t_kaihi.FKaihi_SearchUsed} = TRUE OR {t_kaihi.FID_Kaihi} IN ({string.Join(", ", usedIds)}))";
        }

        //¶ 2026/12/31 CC ここから 追加（QA-007）
        /// <summary>
        /// 医師会の会費の一覧に出す会費の条件を、行の医会区分（日医・県医・市医）で絞って返します。
        /// </summary>
        /// <remarks>
        /// 会費の側の区分は、会費属性（Kaihi_Zokusei）で見る。ほかの 2 つの医師会の会費だけを外すので、
        /// 会費属性が日医・県医・市医のどれでもない医師会会費は、どの行でも選べる。
        /// 画面を開いた時点でその区分の行に登録されていた会費は、区分が違っていても出す（出さないと、Tab で通っただけで会費が消える。<see cref="getListedKaihiFilter"/>）。
        /// </remarks>
        /// <param name="ikai">行の医会区分</param>
        /// <param name="listed">絞る前の条件（医師会会費の一覧に出す会費）</param>
        /// <returns>会費の表（t_kaihi）の条件</returns>
        string getIshikaiKaihiFilter(eTypeIkai ikai, string listed)
        {
            // ほかの 2 つの医師会の会費属性
            List<int> others = new List<int>();
            if (ikai != eTypeIkai.Nichii) others.Add((int)eKaihiZokusei.Nichii);
            if (ikai != eTypeIkai.Keni) others.Add((int)eKaihiZokusei.Keni);
            if (ikai != eTypeIkai.Shii) others.Add((int)eKaihiZokusei.Shii);

            string filter = $"({listed} AND ISNULL({t_kaihi.FKaihi_Zokusei}, 0) NOT IN ({string.Join(", ", others)}))";

            t_kaiin tmprow = new t_kaiin(editrow);
            foreach (DataRow row in dvKaiinKaihiIshikai.DataTable.Select($"{t_kaiin_kaihi.FID_Kaiin} = {tmprow.ID_Kaiin} AND {t_kaiin_kaihi.FKaihiTypeIkai} = {(int)ikai}"))
            {
                filter += $" OR {t_kaihi.FID_Kaihi} = {Cast.Int(row[t_kaiin_kaihi.FID_Kaihi])}"; // 会費を選んでいない行は 0（どの会費にも当たらない）
            }

            return filter;
        }

        /// <summary>
        /// 医師会の会費を行から読み込むとき: 値を入力欄に入れる前に、一覧に出す会費を、その行の日医・県医・市医のものへ切り替える
        /// </summary>
        object ishikaiFetchRunEx(ISRow row, object data)
        {
            string filter;
            if (ishikaiKaihiFilters.TryGetValue((eTypeIkai)Cast.Int(row[t_kaiin_kaihi.FKaihiTypeIkai]), out filter) == true && iIshikai.RowFilter != filter)
            {
                iIshikai.RowFilter = filter;
            }

            return data;
        }
        //¶ 2026/12/31 CC ここまで

        /// <summary>
        /// 医師会会員gridの現在行を返します。
        /// </summary>
        /// <returns>現在行</returns>
        DataRow getDataRowKaihiIshikai()
        {
            if (dvKaiinKaihiIshikai.CurrentRow != null && dvKaiinKaihiIshikai.Count > 0)
            {
                return dvKaiinKaihiIshikai.CurrentRow.Row;
            }

            return null;
        }

        /// <summary>
        /// フィルタ変更(t_kaiin_kaihi)_医師会会員
        /// </summary>
        void changeFilterKaihiIshikai()
        {
            string filter = "";

            // 該当会員の情報&医会区分が1,2,3へフィルタ
            t_kaiin tmprow = new t_kaiin(editrow);

            filter =
                $"{t_kaiin_kaihi.FID_Kaiin} = {tmprow.ID_Kaiin}" +
                $" AND {t_kaiin_kaihi.FKaihiTypeIkai} IN ({(int)eTypeIkai.Nichii}, {(int)eTypeIkai.Keni}, {(int)eTypeIkai.Shii})";

            // 適用
            dvKaiinKaihiIshikai.RowFilterQuery(filter);
        }

        //¶ 2026/12/30 CC ここから 同じ会費の 2 行めを止める（QA-015）。
        //¶ 2026/12/30 CC 支払方法は会費ごとに 1 つしか覚えないので（Kaiin.AddKaihi）、同じ会費が 2 行あると、引落データの支払方法がどちらか一方にまとまる
        /// <summary>
        /// 医師会の会費を行へ書き戻すとき: ほかの行と同じ会費なら、空にして知らせる
        /// </summary>
        object ishikaiUpdateRunEx(ISRow row, object data)
        {
            return clearDuplicateKaihi(dvKaiinKaihiIshikai, getDataRowKaihiIshikai(), sgrid_kaihiIshikai, grid_KaihiIshikai, 1, iIshikai, data);
        }

        /// <summary>
        /// 参加医会の会費を行へ書き戻すとき: ほかの行と同じ会費なら、空にして知らせる
        /// </summary>
        object sankaIkaiUpdateRunEx(ISRow row, object data)
        {
            return clearDuplicateKaihi(dvKaiinKaihi, getDataRowKaihi(), sgrid_kaihi, grid_Kaihi, 0, iSankaIkai, data);
        }

        /// <summary>
        /// 会費の一覧で、入力された会費がほかの行にもあれば、入力欄を空にして、その入力欄に誤りを表示する。
        /// </summary>
        /// <param name="dv">一覧の行（この会員の分だけに絞り込んだもの）</param>
        /// <param name="current">入力している行</param>
        /// <param name="sgrid">一覧</param>
        /// <param name="grid">一覧のグリッド</param>
        /// <param name="col">会費の列の番号</param>
        /// <param name="input">会費の入力欄</param>
        /// <param name="data">入力された会費の ID</param>
        /// <returns>行に入れる値（重なっていれば null）</returns>
        object clearDuplicateKaihi(DBView dv, DataRow current, SGridDB sgrid, SDataGrid grid, int col, STableComboBox input, object data)
        {
            int id = Cast.Int(data);

            // 会費が変わっていないときは調べない（もとから 2 行あるデータの会費を、入力欄を通っただけで消さないため。登録のときに調べる）
            if (current == null || id == 0 || id == Cast.Int(current[t_kaiin_kaihi.FID_Kaihi]))
            {
                return data;
            }

            bool duplicate = false;
            for (int i = 0; i < dv.Count; i++)
            {
                if (dv[i].Row != current && Cast.Int(dv[i][t_kaiin_kaihi.FID_Kaihi]) == id)
                {
                    duplicate = true;
                    break;
                }
            }
            if (duplicate == false)
            {
                return data;
            }

            input.SelectByValue(null);
            clearedDuplicateKaihi = true;

            if (sgrid.IsInputActive == true)
            {
                // F11 など、入力欄にフォーカスがあるまま書き戻したとき
                appToolTip.Show(input, AppToolTipIndex.DuplicateKaihi);
            }
            else
            {
                // フォーカスがほかへ移っている最中なので、移り終えてから、空にした欄へ戻して知らせる
                // （ここで知らせると、入力欄はもう見えない位置にあり、ツールチップも見えない）
                BeginInvoke(new MethodInvoker(delegate
                {
                    if (this.CanFocus == false)
                    {
                        return; // 画面を閉じた後など
                    }
                    for (int i = 0; i < dv.Count; i++)
                    {
                        if (dv[i].Row == current)
                        {
                            selectListInput(sgrid, grid, i, col);
                            appToolTip.Show(input, AppToolTipIndex.DuplicateKaihi);
                            break;
                        }
                    }
                }));
            }

            return null;
        }
        //¶ 2026/12/30 CC ここまで

        // --医療機関情報関連--
        /// <summary>
        /// 医療機関情報-開設主体の文字列変換
        /// </summary>
        /// <param name="row">対象の行</param>
        /// <param name="data">バインドしたDB値</param>
        object KaisetsuShutaiEx(ISRow row, object data)
        {
            // 開設主体情報の取得
            Kaisetsushutai ks = AppGlobal.Kaisetsushutais.Get(Cast.Int(data));

            // 該当情報が存在したら名称をreturn
            if (ks != null)
            {
                return ks.XRow.KST_Name_Null;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 医療機関情報-病床有無の文字列変換
        /// </summary>
        /// <param name="row">対象の行</param>
        /// <param name="data">バインドしたDB値</param>
        object ByoshoUmuEx(ISRow row, object data)
        {
            // DB値によって名称をreturn
            if (Cast.Bool(data) == true)
            {
                return "有";
            }
            else
            {
                return "無";
            }
        }

        /// <summary>
        /// 医療機関情報-組コードの文字列変換
        /// </summary>
        /// <param name="row">対象の行</param>
        /// <param name="data">バインドしたDB値</param>
        object KumiCodeEx(ISRow row, object data)
        {
            // 組コード情報の取得
            KumiCode kc = AppGlobal.KumiCodes.Get(Cast.Int(data));

            // 該当情報が存在したら名称をreturn
            if (kc != null)
            {
                return kc.XRow.KMC_Name_Null;
            }
            else
            {
                return null;
            }
        }

        /// <summary>
        /// 指定医のチェックボックスを返します。
        /// </summary>
        SCheckBox[] getIryoShiteiiChecks() //¶ 2026/12/31 CC 読み込みと書き込みで別々に並べていたのを、1 か所にした
        {
            return new SCheckBox[]
            {
                iIryoShiteii1, iIryoShiteii2, iIryoShiteii3, iIryoShiteii4, iIryoShiteii5,
                iIryoShiteii6, iIryoShiteii7, iIryoShiteii8, iIryoShiteii9, iIryoShiteii10,
            };
        }

        /// <summary>
        /// 指定医情報をチェックボックスにセットします。
        /// </summary>
        void fetchIryoShiteii()
        {
            int si = Cast.Int(this.Row[t_kaiin.FKaiin_Shiteii]);

            // コントロールごとに処理
            fetchingIryoShiteii = true;
            foreach (SCheckBox chk in getIryoShiteiiChecks())
            {
                chk.Checked = (si & (int)chk.Tag) != 0; //¶ 2026/12/31 CC 付けるだけでなく、外しもする（QA-057）
            }
            fetchingIryoShiteii = false;

            // その他チェックありの場合、入力欄を活性
            enabled_ShiteiiCtl();
        }

        /// <summary>
        /// 指定医情報をDB対象フィールドにセットします。
        /// </summary>
        void updateIryoShiteii()
        {
            int shiteii = 0;

            // コントロールごとに処理
            foreach (SCheckBox chk in getIryoShiteiiChecks())
            {
                if (chk.Checked == true)
                {
                    shiteii |= (int)chk.Tag;
                }
            }

            this.Row[t_kaiin.FKaiin_Shiteii] = shiteii;

            // その他チェックありの場合、DB値をセット, それ以外はクリア
            /*if (iIryoShiteii10.Checked == true)
            {
                this.Row[t_kaiin.FKaiin_ShiteiiEtc] = iIryoShiteiiEtc.Text;
            }
            else
            {
                this.Row[t_kaiin.FKaiin_ShiteiiEtc] = null;
            }*/

            //¶ 2026/12/05 CC 「その他」のチェックが外れているときは、その他のメモを消す。
            //¶ 2026/12/05 CC 画面ではメモ欄が無効になって空になるが、行には前のメモが残り、そのまま登録されていた。チェックがあるときは、入力欄から行へ書き戻された値をそのまま使う
            if (iIryoShiteii10.Checked == false)
            {
                this.Row[t_kaiin.FKaiin_ShiteiiEtc] = null;
            }

        }

        /// <summary>
        /// 医療機関-指定医 チェック変更。すぐに行へ書き込む
        /// </summary>
        //¶ 2026/12/31 CC 登録のときだけ行へ書いていたので、チェックだけを変えて閉じると確認が出ず（QA-056）、銀行を選ぶと、行に残っていた前のチェックに戻っていた（QA-057）
        void iIryoShiteii_CheckedChanged(object sender, EventArgs e)
        {
            if (fetchingIryoShiteii == true)
            {
                return;
            }

            enabled_ShiteiiCtl();
            updateIryoShiteii();
        }

        /// <summary>
        /// 指定医情報のその他メモ欄制御
        /// </summary>
        void enabled_ShiteiiCtl()
        {
            // その他チェックありの場合、入力欄を活性
            if (iIryoShiteii10.Checked == true)
            {
                iIryoShiteiiEtc.Enabled = true;
            }
            else
            {
                iIryoShiteiiEtc.Enabled = false;
                iIryoShiteiiEtc.Text = null;
            }
        }

        /// <summary>
        /// 医療機関情報の現在行を返します。
        /// </summary>
        /// <returns>現在行</returns>
        DataRow getDataRowIryo()
        {
            if (dvIryoKikan.CurrentRow != null && dvIryoKikan.Count > 0)
            {
                return dvIryoKikan.CurrentRow.Row;
            }

            return null;
        }

        /// <summary>
        /// 画面表示時フィルタ(t_iryokikan)
        /// </summary>
        void changeFilterIryoKikanShown()
        {
            string filter = "";

            // 該当会員の医療機関情報へフィルタ
            t_kaiin tmprow = new t_kaiin(editrow);

            filter =
                $"{t_iryokikan.FID_Iryokikan} = {tmprow.ID_Iryokikan}";

            // 適用
            dvIryoKikan.RowFilterQuery(filter);
        }

        /// <summary>
        /// 入力時フィルタ変更(t_iryokikan)。選んだ医療機関の情報を表示する
        /// </summary>
        void changeFilterIryoKikan()
        {
            // 選んでいる医療機関（未選択なら、どの行にも当たらない 0 になる）
            int iryoKikanId = Cast.Int(iIryoKikan.SelectedValue);

            // フィルタ適用
            dvIryoKikan.RowFilterQuery($"{t_iryokikan.FID_Iryokikan} = {iryoKikanId}");
        }

        /// <summary>
        /// 医療機関マスタDBView値を各コントロールにセットします
        /// </summary>
        void rowFetchIryoKikan()
        {
            if (sctl_iryo == null)
            {
                //				Debug.WriteLine("SControlDBが設定されていません。");
                return;
            }

            if (dvIryoKikan.CurrentRow == null)
            {
                // 現在行がないので、コントロールの内容をクリアする。
                sctl_iryo.ClearAll();
            }
            else
            {
                // 現在行を取得
                sctl_iryo.FetchAll();
            }

            //setEnableFunctionButton();
        }

        /// <summary>
        /// 医療機関コード イベント
        /// </summary>
        private void iIryoKikan_SelectedValueChanged(object sender, EventArgs e)
        {
            changeFilterIryoKikan();
            rowFetchIryoKikan();
        }

        // --診療Grid--
        /// <summary>
        /// IDを基に、Gridに診療科名を表示します。
        /// </summary>
        string ubShinryokaName(SGridDBColumn col, int row)
        {
            t_kaiin_shinryoka xrow = new t_kaiin_shinryoka(dvKaiinShinryo[row]);

            Shinryoka sk = AppGlobal.Shinryokas.Get(xrow.ID_Shinryoka);

            string name = "";
            if (sk != null)
            {
                name = sk.XRow.SRK_Name;
            }

            return name;
        }

        /// <summary>
        /// フィルタ変更(t_kaiin_shinryoka)
        /// </summary>
        void changeFilterShinryoka()
        {
            string filter = "";

            // 該当会員の情報へフィルタ
            t_kaiin tmprow = new t_kaiin(editrow);

            filter =
                $"{t_kaiin_shinryoka.FID_Kaiin} = {tmprow.ID_Kaiin}";

            // 適用
            dvKaiinShinryo.RowFilterQuery(filter);
        }

        /// <summary>
        /// 追加(担当診療Grid)
        /// </summary>
        private void btnKamokuAdd_Click(object sender, EventArgs e)
        {
            t_kaiin tmprow = new t_kaiin(editrow);
            t_kaiin_shinryoka nrow = new t_kaiin_shinryoka(dvKaiinShinryo.NewRow());

            // NewRowへフィルタ済の会員IDセット
            nrow.ID_Kaiin = tmprow.ID_Kaiin;

            // 行追加
            dvKaiinShinryo.Add(nrow.Row);
            // 追加した行をカレント行にする
            sgrid_shinryo.SetRow(dvKaiinShinryo.Count - 1);

            // 編集状態にして表示
            sgrid_shinryo.Select();
            grid_Sinryo.Col = 0;
            sgrid_shinryo.SelectInput();
        }

        /// <summary>
        /// 削除(担当診療Grid)
        /// </summary>
        private void btnKamokuDel_Click(object sender, EventArgs e)
        {
            if (dvKaiinShinryo.Count > 0)
            {
                t_kaiin_shinryoka xrow = new t_kaiin_shinryoka(dvKaiinShinryo.CurrentRow);

                // 他で使われているかチェック,必要か検討 → 医会会費のときは必要そう？
                //				if (AppDbKeiyaku.CheckUsedField(T_Keiyaku.FID_BukkenRoom, xrow.ID_BukkenRoom) == true)
                //				{
                //					AppMsgBox.Show(AppMsgBoxIndex.CanNotDeleteReaseonUsed, xrow.BukkenRoom_Name);
                //					return;
                //				}

                DialogResult dr = AppMsgBox.Show(AppMsgBoxIndex.Delete, "選択中の診療科目(担当)情報");
                if (dr == DialogResult.No)
                {
                    return;
                }

                dvKaiinShinryo.Delete();
                grid_Sinryo.Refresh();

                // 削除後にソート番号を振り直す。
                //				for (int i = 0; i < dvRoom.Count; i++)
                //				{
                //					T_BukkenRoom row = new T_BukkenRoom(dvRoom[i]);

                //					row.BukkenRoom_SortNo = i;
                //				}

                // 入力状態になっているかもしれないので、グリッドへフォーカスを移す。
                sgrid_shinryo.Select();
            }
        }

        /// <summary>
        /// 変更要求処理(担当診療Grid)
        /// </summary>
        void dvKaiinShinryo_RowFetchDemand(object sender, EventArgs e)
        {
            // 再フィルタ
            changeFilterShinryoka();
        }

        // --学会Grid--
        /// <summary>
        /// IDを基に、Gridに学会名を表示します。
        /// </summary>
        string ubGakkaiName(SGridDBColumn col, int row)
        {
            t_kaiin_gakkai xrow = new t_kaiin_gakkai(dvKaiinGakkai[row]);

            Gakkai gk = AppGlobal.Gakkais.Get(xrow.ID_Gakkai);

            string name = "";
            if (gk != null)
            {
                name = gk.XRow.GKAI_Name;
            }

            return name;
        }

        /// <summary>
        /// フィルタ変更(t_kaiin_gakkai)
        /// </summary>
        void changeFilterGakkai()
        {
            string filter = "";

            // 該当会員の情報へフィルタ
            t_kaiin tmprow = new t_kaiin(editrow);

            filter =
                $"{t_kaiin_gakkai.FID_Kaiin} = {tmprow.ID_Kaiin}";

            // 適用
            dvKaiinGakkai.RowFilterQuery(filter);
        }

        /// <summary>
        /// 追加(所属学会Grid)
        /// </summary>
        private void btnGakkaiAdd_Click(object sender, EventArgs e)
        {
            t_kaiin tmprow = new t_kaiin(editrow);
            t_kaiin_gakkai nrow = new t_kaiin_gakkai(dvKaiinGakkai.NewRow());

            // NewRowへフィルタ済の会員IDセット
            nrow.ID_Kaiin = tmprow.ID_Kaiin;

            // 行追加
            dvKaiinGakkai.Add(nrow.Row);
            // 追加した行をカレント行にする
            sgrid_gakkai.SetRow(dvKaiinGakkai.Count - 1);

            // 編集状態にして表示
            sgrid_gakkai.Select();
            grid_Gakkai.Col = 0;
            sgrid_gakkai.SelectInput();
        }

        /// <summary>
        /// 削除(所属学会Grid)
        /// </summary>
        private void btnGakkaiDel_Click(object sender, EventArgs e)
        {
            if (dvKaiinGakkai.Count > 0)
            {
                t_kaiin_gakkai xrow = new t_kaiin_gakkai(dvKaiinGakkai.CurrentRow);

                // 他で使われているかチェック,必要か検討 → 医会会費のときは必要そう？
//				if (AppDbKeiyaku.CheckUsedField(T_Keiyaku.FID_BukkenRoom, xrow.ID_BukkenRoom) == true)
//				{
//					AppMsgBox.Show(AppMsgBoxIndex.CanNotDeleteReaseonUsed, xrow.BukkenRoom_Name);
//					return;
//				}

                DialogResult dr = AppMsgBox.Show(AppMsgBoxIndex.Delete, "選択中の学会所属情報");
                if (dr == DialogResult.No)
                {
                    return;
                }

                dvKaiinGakkai.Delete();
                grid_Gakkai.Refresh();

                // 削除後にソート番号を振り直す。
//				for (int i = 0; i < dvRoom.Count; i++)
//				{
//					T_BukkenRoom row = new T_BukkenRoom(dvRoom[i]);

//					row.BukkenRoom_SortNo = i;
//				}

                // 入力状態になっているかもしれないので、グリッドへフォーカスを移す。
                sgrid_gakkai.Select();
            }
        }

        /// <summary>
        /// 変更要求処理(所属学会Grid)
        /// </summary>
        void dvKaiinGakkai_RowFetchDemand(object sender, EventArgs e)
        {
            // 再フィルタ
            changeFilterGakkai();
        }

        // --参加医会Grid--
        /// <summary>
        /// IDを基に、Gridに医会名を表示します。
        /// </summary>
        string ubIkaiName(SGridDBColumn col, int row)
        {
            t_kaiin_kaihi xrow = new t_kaiin_kaihi(dvKaiinKaihi[row]);

            Kaihi kh = AppGlobal.Kaihis.Get(xrow.ID_Kaihi);

            string name = "";
            if (kh != null)
            {
                name = kh.XRow.Kaihi_Name;
            }

            return name;
        }

        /// <summary>
        /// Enum値より、Gridに支払方法名を表示します。
        /// </summary>
        string ubShiharaiHoho(SGridDBColumn col, int row)
        {
            t_kaiin_kaihi xrow = new t_kaiin_kaihi(dvKaiinKaihi[row]);
//			eShiharai hoho = Cast.Enumelate<eShiharai>(xrow.KaihiShiharai_Null, eShiharai.None);
            //			Kaihi kh = AppGlobal.Kaihis.Get(xrow.ID_Kaihi);

            if (enumKbn.DShiharai.ContainsKey((int)xrow.KaihiShiharai) == true)
            {
                return enumKbn.DShiharai[(int)xrow.KaihiShiharai];
            }

            return null;
        }

        /// <summary>
        /// 参加医会gridの現在行を返します。
        /// </summary>
        /// <returns>現在行</returns>
        DataRow getDataRowKaihi()
        {
            if (dvKaiinKaihi.CurrentRow != null && dvKaiinKaihi.Count > 0)
            {
                return dvKaiinKaihi.CurrentRow.Row;
            }

            return null;
        }

        /// <summary>
        /// フィルタ変更(t_kaiin_kaihi)
        /// </summary>
        void changeFilterKaihi()
        {
            string filter = "";

            // 該当会員の情報&医会区分が4へフィルタ
            t_kaiin tmprow = new t_kaiin(editrow);

            filter =
                $"{t_kaiin_kaihi.FID_Kaiin} = {tmprow.ID_Kaiin}" +
                $" AND {t_kaiin_kaihi.FKaihiTypeIkai} = {(int)eTypeIkai.Etc}";

            // 適用
            dvKaiinKaihi.RowFilterQuery(filter);
        }

        /// <summary>
        /// 追加(参加医会Grid)
        /// </summary>
        private void btnKaihiAdd_Click(object sender, EventArgs e)
        {
            t_kaiin tmprow = new t_kaiin(editrow);
            t_kaiin_kaihi nrow = new t_kaiin_kaihi(dvKaiinKaihi.NewRow());

            // NewRowへフィルタ済の会員IDセット
            nrow.ID_Kaiin = tmprow.ID_Kaiin;

            // デフォルト値セット
            nrow.KaihiShiharai = eShiharai.Koza1; // 支払方法
            nrow.KaihiTypeIkai = eTypeIkai.Etc; // その他(参加医会)

            // 行追加
            dvKaiinKaihi.Add(nrow.Row);
            // 追加した行をカレント行にする
            sgrid_kaihi.SetRow(dvKaiinKaihi.Count - 1);

            // 編集状態にして表示
            sgrid_kaihi.Select();
            grid_Kaihi.Col = 0;
            sgrid_kaihi.SelectInput();
        }

        /// <summary>
        /// 削除(参加医会Grid)
        /// </summary>
        private void btnKaihiDel_Click(object sender, EventArgs e)
        {
            if (dvKaiinKaihi.Count > 0)
            {
                t_kaiin_kaihi xrow = new t_kaiin_kaihi(dvKaiinKaihi.CurrentRow);

                // 他で使われているかチェック,必要か検討 → 医会会費のときは必要そう？
                //				if (AppDbKeiyaku.CheckUsedField(T_Keiyaku.FID_BukkenRoom, xrow.ID_BukkenRoom) == true)
                //				{
                //					AppMsgBox.Show(AppMsgBoxIndex.CanNotDeleteReaseonUsed, xrow.BukkenRoom_Name);
                //					return;
                //				}

                DialogResult dr = AppMsgBox.Show(AppMsgBoxIndex.Delete, "選択中の参加医会情報");
                if (dr == DialogResult.No)
                {
                    return;
                }

                dvKaiinKaihi.Delete();
                grid_Kaihi.Refresh();

                // 削除後にソート番号を振り直す。
                //				for (int i = 0; i < dvRoom.Count; i++)
                //				{
                //					T_BukkenRoom row = new T_BukkenRoom(dvRoom[i]);

                //					row.BukkenRoom_SortNo = i;
                //				}

                // 入力状態になっているかもしれないので、グリッドへフォーカスを移す。
                sgrid_kaihi.Select();
            }
        }

        /// <summary>
        /// 変更要求処理(参加医会Grid)
        /// </summary>
        void dvKaiinKaihi_RowFetchDemand(object sender, EventArgs e)
        {
            // 再フィルタ
            changeFilterKaihi();
        }

        // --異動情報Grid--
        /// <summary>
        /// Gridに異動事由名称を表示します(Enum値より)。
        /// </summary>
        string ubIdoJiyuKbn(SGridDBColumn col, int row)
        {
            t_kaiin_ido xrow = new t_kaiin_ido(dvKaiinIdo[row]);

            return enumKbn.DTypeIdoJiyu[(int)xrow.IdoJiyuKbn];
        }

        /// <summary>
        /// Gridに異動詳細名称を表示します(Enum値より)。
        /// </summary>
        string ubIdoJiyuDetail(SGridDBColumn col, int row)
        {
            t_kaiin_ido xrow = new t_kaiin_ido(dvKaiinIdo[row]);
            string name = "";

            // 異動事由区分により詳細の参照値を決定
            switch (xrow.IdoJiyuKbn)
            {
                // 医師会の異動・施設開業・施設異動
                case eTypeIdoJiyu.Ido:
                    name = enumKbn.DIdoShisetsu[(int)xrow.IdoJiyuDetail_Ido];
                    break;

                // 会員区分の変更
                case eTypeIdoJiyu.Kaiin:
                    name = enumKbn.DIdoKaiinHenko[(int)xrow.IdoJiyuDetail_Kaiin];
                    break;

                // 施設所在地変更
                case eTypeIdoJiyu.Shozai:
                    name = enumKbn.DIdoShozai[(int)xrow.IdoJiyuDetail_Shozai];
                    break;

                // 現住所変更
                case eTypeIdoJiyu.Address:
                    name = enumKbn.DIdoAddress[(int)xrow.IdoJiyuDetail_Address];
                    break;

                // その他
                case eTypeIdoJiyu.Etc:
                    name = enumKbn.DIdoEtc[(int)xrow.IdoJiyuDetail_Etc];
                    break;

                default:
                    break;
            }

            return name;
        }

        /// <summary>
        /// Gridに異動詳細その他のメモを表示します。
        /// </summary>
        string ubIdoJiyuDetailMemo(SGridDBColumn col, int row)
        {
            t_kaiin_ido xrow = new t_kaiin_ido(dvKaiinIdo[row]);
            string memo = "";

            // 異動事由区分により詳細の参照値を決定
            switch (xrow.IdoJiyuKbn)
            {
                // 医師会の異動・施設開業・施設異動
                case eTypeIdoJiyu.Ido:
                    memo = xrow.IdoJiyuDetail_IdoMemo_Null;
                    break;

                // 会員区分の変更
                case eTypeIdoJiyu.Kaiin:
                    memo = xrow.IdoJiyuDetail_KaiinMemo_Null;
                    break;

                // 施設所在地変更
                case eTypeIdoJiyu.Shozai:
                    memo = xrow.IdoJiyuDetail_ShozaiMemo_Null;
                    break;

                // 現住所変更
                case eTypeIdoJiyu.Address:
                    memo = xrow.IdoJiyuDetail_AddressMemo_Null;
                    break;

                // その他
                case eTypeIdoJiyu.Etc:
                    memo = xrow.IdoJiyuDetail_EtcMemo_Null;
                    break;

                default:
                    break;
            }

            return memo;
        }

        //		/// <summary>
        //		/// 異動情報gridの現在行を返します。
        //		/// </summary>
        //		/// <param name="datatag">タグ</param>
        //		/// <returns>現在行</returns>
        //		DataRow getDataRowIdo()
        //		{
        //			if (dvKaiinIdo.CurrentRow != null && dvKaiinIdo.Count > 0)
        //			{
        //				return dvKaiinIdo.CurrentRow.Row;
        //			}

        //			return null;
        //		}

        /// <summary>
        /// フィルタ変更(t_kaiin_ido)
        /// </summary>
        void changeFilterIdo()
        {
            string filter = "";

            // 該当会員の情報へフィルタ
            t_kaiin tmprow = new t_kaiin(editrow);

            filter =
                $"{t_kaiin_ido.FID_Kaiin} = {tmprow.ID_Kaiin}";

            // 適用
            dvKaiinIdo.RowFilterQuery(filter);
        }

        /// <summary>
        /// 追加ボタン(異動情報Grid)
        /// </summary>
        private void btnIdoAdd_Click(object sender, EventArgs e)
        {
            t_kaiin tmprow = new t_kaiin(editrow);
            t_kaiin_ido nrow = new t_kaiin_ido(dvKaiinIdo.NewRow());

            // NewRowへ内部項目をセット
            nrow.ID_Kaiin = tmprow.ID_Kaiin; // フィルタ済の会員ID
            nrow.ID_Ido = AppDbID.GetNewID(dvKaiinIdo, t_kaiin_ido.FID_Ido); // 異動情報ID(新規)

            // 編集画面表示
            FormKaiin2_DlgEntry_Idoinfo frm = new FormKaiin2_DlgEntry_Idoinfo();
            frm.Mode = FormKaiin2_DlgEntry_Idoinfo.eMode.Add;
            frm.Row = nrow.Row;
            frm.ShowDialog();

            if (frm.FormCloseReason == FormCloseReason.Save)
            {
                // DBViewへ行追加
                dvKaiinIdo.Add(frm.Row);

                // 追加行にフォーカス
                dvKaiinIdo.SearchRow(t_kaiin_ido.FID_Ido, nrow.ID_Ido);
            }

            frm.Dispose();
            frm = null;
        }

        /// <summary>
        /// 訂正ボタン(異動情報Grid)
        /// </summary>
        private void btnIdoEdit_Click(object sender, EventArgs e)
        {
            if (dvKaiinIdo.Count > 0)
            {
                rowEditIdo();
            }
        }

        /// <summary>
        /// ダブルクリック(異動情報Grid)
        /// </summary>
        private void grid_Ido_MouseDoubleClick(object sender, EventArgs e)
        {
            if (dvKaiinIdo.Count > 0)
            {
                rowEditIdo();
            }
        }

        /// <summary>
        /// 編集(異動情報Grid)
        /// </summary>
        void rowEditIdo()
        {
            if (dvKaiinIdo.Count > 0)
            {
                DataRow row = dvKaiinIdo.NewRow();

                AppDb.CopyDataRow(dvKaiinIdo.CurrentRow.Row, row);

                FormKaiin2_DlgEntry_Idoinfo frm = new FormKaiin2_DlgEntry_Idoinfo();
                frm.Mode = FormKaiin2_DlgEntry_Idoinfo.eMode.Edit;
                frm.Row = row;
                frm.ShowDialog();

                if (frm.FormCloseReason == FormCloseReason.Save)
                {
                    AppDb.CopyDataRow(frm.Row, dvKaiinIdo.CurrentRow.Row);
                    // DB更新はDlgEntry呼び元画面で実施
                }

                frm.Dispose();
                frm = null;
            }
        }

        /// <summary>
        /// 削除(異動情報Grid)
        /// </summary>
        private void btnIdoDel_Click(object sender, EventArgs e)
        {
            if (dvKaiinIdo.Count > 0)
            {
                t_kaiin_ido xrow = new t_kaiin_ido(dvKaiinIdo.CurrentRow);

                // 他で使われているかチェック,必要か検討 → 医会会費のときは必要そう？
                //				if (AppDbKeiyaku.CheckUsedField(T_Keiyaku.FID_BukkenRoom, xrow.ID_BukkenRoom) == true)
                //				{
                //					AppMsgBox.Show(AppMsgBoxIndex.CanNotDeleteReaseonUsed, xrow.BukkenRoom_Name);
                //					return;
                //				}

                DialogResult dr = AppMsgBox.Show(AppMsgBoxIndex.Delete, "選択中の異動情報");
                if (dr == DialogResult.No)
                {
                    return;
                }

                dvKaiinIdo.Delete();
                grid_Ido.Refresh();

                // 入力状態になっているかもしれないので、グリッドへフォーカスを移す。
                sgrid_ido.Select();
            }
        }

        /// <summary>
        /// 変更要求処理(異動情報Grid)
        /// </summary>
        void dvKaiinIdo_RowFetchDemand(object sender, EventArgs e)
        {
            // 再フィルタ
            changeFilterIdo();
        }

        /// <summary>
        /// 行情報の取得(会員情報)
        /// </summary>
        void rowFetch()
        {
            if (Row != null)
            {
                sctl.FetchAll();

                // 医療機関-指定医のセット
                fetchIryoShiteii();
            }
            else
            {
                sctl.ClearAll();
            }
        }

        /// <summary>
        /// 閉じる処理
        /// </summary>
        protected override void FormFrame_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (formCloseReason != App.FormCloseReason.Save)
            {
                // フォーカスがある入力欄の内容を、行へ書き戻してから、変更の有無を調べる
                updateFocusedInput();

                // 画面を表示したときから内容が変わっているときだけ、破棄の確認を出す（一覧の行の変更も含む）
                if (shownrow != null && (shownrow.IsModified(editrow) == true || shownChildren != childRowsText()))
                {
                    if (AppMsgBox.Show(AppMsgBoxIndex.CancelClose) == System.Windows.Forms.DialogResult.No)
                    {
                        e.Cancel = true;
                    }
                }
            }

            base.FormFrame_FormClosing(sender, e);
        }

        /// <summary>
        /// フォーカスがある入力欄の内容を、行へ書き戻す（ファンクション キーや、閉じるボタンでは、フォーカスが動かないため）。
        /// 一覧のセルで入力している最中なら、その内容は、一覧の行へ書き戻す
        /// </summary>
        void updateFocusedInput()
        {
            foreach (SControlDB ctl in new SControlDB[] { sctl, sctl_iryo, sctl_kaihiIshikai, sctl_shinryo, sctl_gakkai, sctl_kaihi })
            {
                if (ctl != null)
                {
                    ctl.Update();
                }
            }
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncKaiin_DlgEntry.Functions);

            funcKeys.On(FuncKaiin_DlgEntry.ShowTab1, showTab1);
            funcKeys.On(FuncKaiin_DlgEntry.ShowTab2, showTab2);
            funcKeys.On(FuncKaiin_DlgEntry.ShowTab3, showTab3);

            //¶ 2026/12/04 CC 銀行選択。押せるのは、銀行コード・支店コードの欄にフォーカスがある間だけ（bankCD_Enter・bankCD_Leave）なので、最初は押せない状態にしておく
            funcKeys.On(FuncKaiin_DlgEntry.SelectBank, selectBank);
            funcKeys.SetEnabled(FuncKaiin_DlgEntry.SelectBank.Key, false);

            funcKeys.On(FuncKaiin_DlgEntry.Save, saveClose);
            funcKeys.On(FuncKaiin_DlgEntry.Cancel, closeCancel);

//			bool enabled = false;

            //if (AppGlobal.LoginUser.AvailableMyno == true)
            ////if (AppGlobal.LoginUser.XRow.TNT_Auth == eAuth.Admin ||
            ////  　AppGlobal.LoginUser.XRow.TNT_Auth == eAuth.SU)
            //{
            //	enabled = true;
            //}

        }

        /// <summary>
        /// 検証処理
        /// </summary>
        /// <returns></returns>
        bool validateRow()
        {
            // 最終フォーカスコントロールをRowへ反映
            clearedDuplicateKaihi = false;
            updateFocusedInput();

            //¶ 2026/12/30 CC 入力中の会費がほかの行と同じで、空にして知らせたところなので、登録しない（QA-015）
            if (clearedDuplicateKaihi == true)
            {
                return false;
            }

            // 医療機関-指定医のDB値セット(chkbox)
            updateIryoShiteii();

            // 更新担当者のセット
            this.Row[t_kaiin.FLastUpdateUser] = AppGlobal.LoginUser.ID;

            // 退会事由:医師会の異動 以外を選択→異動先医師会のDB値をクリア
            if (iTaikaiJiyu.SelectedIndex != (int)eTypeTaikaiJiyu.Ido)
            {
                this.Row[t_kaiin.FID_Ishikai_Idosaki] = DBNull.Value;
            }
            // 退会事由:その他 以外を選択→退会その他詳細のDB値をクリア
            if (iTaikaiJiyu.SelectedIndex != (int)eTypeTaikaiJiyu.Etc)
            {
                this.Row[t_kaiin.FKaiin_TaikaiEtcmemo] = null;
            }

            // 空白チェック
            Control[] ctls =
            {
                iCode, iName, iNameFurigana, iNyukaiDate, iZaiseki, iTorokuDate, iBunshoSofu,
            };

            foreach (Control ctl in ctls)
            {
                bool blank;

                SDateBox date = ctl as SDateBox;
                if (date != null)
                {
                    blank = date.Value == null; // 日付変換できない場合Valueはnull
                }
                else
                {
                    blank = ctl.Text.Trim().Length == 0; //¶ 2026/12/30 CC 空白だけの入力も、空と同じに扱う（QA-008）
                }

                if (blank == true)
                {
                    showInputError(ctl, AppToolTipIndex.CannotUseBlank);
                    return false;
                }
            }

            // 重複チェック
            Kaiin obj = AppGlobal.Kaiins.GetCode(iCode.Text);

            if (obj != null && obj.ID != Cast.Int(editrow[t_kaiin.FID_Kaiin]))
            {
                showInputError(iCode, AppToolTipIndex.BookingCode);
                return false;
            }

            // 日付範囲チェック
            //¶ 2026/12/04 CC ここから 日付の前後関係の検査。どちらかが空欄の組み合わせは調べない。
            //¶ 2026/12/04 CC 入会年月日と医籍登録年月日の前後は調べない（移行したデータに、入会のほうが前の会員がいるため）
            DateTime? nyukai = iNyukaiDate.Value;
            DateTime? taikai = iTaikaiDate.Value;
            DateTime? birth = iBirthday.Value;
            DateTime? iseki = iIsekiTorokuDate.Value;
            DateTime? shinsei = iShinseiDate.Value;
            DateTime? shonin = iShoninDate.Value;

            //¶ 2026/12/31 CC 知らせの文を検査に合わせる。同じ日が通る検査は InvalidDateOrderSameDay（以前・以降）、同じ日が通らない検査は InvalidDateOrder（より前・より後）を使う（QA-011）
            if (birth != null && birth.Value.Date > DateTime.Today)
            {
                showInputError(iBirthday, AppToolTipIndex.InvalidDateOrderSameDay, "本日", "前");
                return false;
            }
            if (nyukai != null && birth != null && nyukai.Value.Date <= birth.Value.Date)
            {
                showInputError(iNyukaiDate, AppToolTipIndex.InvalidDateOrder, "生年月日", "後");
                return false;
            }
            if (iseki != null && birth != null && iseki.Value.Date <= birth.Value.Date)
            {
                showInputError(iIsekiTorokuDate, AppToolTipIndex.InvalidDateOrder, "生年月日", "後");
                return false;
            }
            if (shonin != null && shinsei != null && shonin.Value.Date < shinsei.Value.Date)
            {
                showInputError(iShoninDate, AppToolTipIndex.InvalidDateOrderSameDay, "申請年月日", "降");
                return false;
            }
            if (taikai != null && nyukai != null && taikai.Value.Date < nyukai.Value.Date)
            {
                showInputError(iTaikaiDate, AppToolTipIndex.InvalidDateOrderSameDay, "入会年月日", "降");
                return false;
            }
            //¶ 2026/12/04 CC ここまで

            //¶ 2026/12/19 CC ここから 同じ人（同じ会員グループ）の別の会員データと、在籍期間が重なっていないかの検査。
            //¶ 2026/12/31 CC 同じ条件の検査が、MAMIS の取込（AppMamisImport.checkZaisekiKikan）にもある。片方を変えるときは、もう片方も変える（QA-072）
            //¶ 2026/12/19 CC 在籍期間の合計（Kaiin.GetTotalMembershipMonths）は期間を単純に足すので、重なった分が二重に数えられる。
            //¶ 2026/12/19 CC 再入会の登録だけでなく、訂正で入会年月日・退会年月日を動かしたときも調べる。
            //¶ 2026/12/19 CC 相手の退会年月日が空のときは、在籍中の相手なら「終わりなし」の期間として比べる（在籍期間の合計では、今日までを数える）。
            //¶ 2026/12/19 CC 在籍区分が退会なのに退会年月日が空の相手は、比べない（在籍期間の合計でも数えない。比べると、その会員からの再入会ができなくなる）。
            //¶ 2026/12/19 CC 退会年月日の当日は在籍に含めて数えるので、相手の退会年月日と同じ日の入会も重なりとする
            int groupId = Cast.Int(editrow[t_kaiin.FID_KaiinGroup]);
            if (nyukai != null && groupId > 0)
            {
                int kaiinId = Cast.Int(editrow[t_kaiin.FID_Kaiin]);
                DateTime from = nyukai.Value.Date;
                DateTime to = (taikai != null) ? taikai.Value.Date : DateTime.MaxValue.Date;

                foreach (DataRow other in editrow.Table.Rows)
                {
                    if (other.RowState == DataRowState.Deleted || other.RowState == DataRowState.Detached)
                    {
                        continue;
                    }
                    if (Cast.Int(other[t_kaiin.FID_Kaiin]) == kaiinId || Cast.Int(other[t_kaiin.FID_KaiinGroup]) != groupId)
                    {
                        continue;
                    }

                    DateTime? otherNyukai = other[t_kaiin.FKaiin_DateNyukai] as DateTime?;
                    DateTime? otherTaikai = other[t_kaiin.FKaiin_DateTaikai] as DateTime?;
                    if (otherNyukai == null)
                    {
                        continue;
                    }
                    if (otherTaikai == null && Cast.Int(other[t_kaiin.FKaiin_TypeZaiseki]) == (int)eTypeZaiseki.Taikai)
                    {
                        continue;
                    }

                    DateTime otherFrom = otherNyukai.Value.Date;
                    DateTime otherTo = (otherTaikai != null) ? otherTaikai.Value.Date : DateTime.MaxValue.Date;

                    if (from > otherTo || otherFrom > to)
                    {
                        continue; // 重なっていない
                    }

                    if (from < otherFrom && (taikai != null || otherTaikai == null))
                    {
                        //¶ 2026/12/19 CC 相手より前に入会していて、相手の入会年月日までに退会していない（元の会員の退会年月日を後ろへ動かした、など）: 退会年月日を直してもらう
                        showInputError(iTaikaiDate, AppToolTipIndex.InvalidDateOrder, $"再入会後の入会年月日（{AppSDate.GetDateSlash(otherFrom)}）", "前");
                    }
                    else if (otherTaikai != null)
                    {
                        //¶ 2026/12/19 CC 入会年月日が、相手の退会年月日以前（再入会での入力ミス）: 入会年月日を直してもらう
                        showInputError(iNyukaiDate, AppToolTipIndex.InvalidDateOrder, $"前回の退会年月日（{AppSDate.GetDateSlash(otherTo)}）", "後");
                    }
                    else
                    {
                        //¶ 2026/12/19 CC 同じ人の在籍中の会員データが既にあり、その入会年月日以降に入会しようとしている（同じ退会データから2回目の再入会、など）
                        showInputError(iNyukaiDate, AppToolTipIndex.InvalidDateOrder, $"同じ人の在籍中の会員データの入会年月日（{AppSDate.GetDateSlash(otherFrom)}）", "前");
                    }
                    return false;
                }
            }
            //¶ 2026/12/19 CC ここまで

            //¶ 2026/12/07 CC ここから 在籍区分と退会年月日の食い違いの検査。
            //¶ 2026/12/07 CC 在籍中かどうかは在籍区分で判定する（退会以外が在籍中。2026/12/07 に確定）。
            //¶ 2026/12/07 CC 引落データの作成と iFAX は在籍区分、在籍期間と年間徴収の Excel は退会年月日で判定するので、食い違うと機能ごとに結果が割れる。
            //¶ 2026/12/07 CC 退会年月日が明日以降のときは、退会の予定として、在籍・異動のままでも登録できる
            //¶ 2026/12/07 CC 在籍区分のコンボは「未設定」の項目を持たないので、選択位置ではなく、項目の値で比べる
            bool isTaikai = Cast.Int(iZaiseki.GetValue(iZaiseki.SelectedIndex)) == (int)eTypeZaiseki.Taikai;
            if (isTaikai == true && taikai == null)
            {
                showInputError(iTaikaiDate, AppToolTipIndex.CannotUseBlank);
                return false;
            }
            if (isTaikai == false && taikai != null && taikai.Value.Date <= DateTime.Today)
            {
                showInputError(iZaiseki, AppToolTipIndex.NeedZaisekiTaikai);
                return false;
            }
            //¶ 2026/12/07 CC ここまで

            //¶ 2026/12/05 CC ここから 一覧の、名称が空の行の検査。
            //¶ 2026/12/05 CC 「追加」を押して何も選ばないまま登録すると、中身が空の行が保存されていた（引落データの編集画面 FormHikiotoshi2_DlgEntry と同じ検査）。
            //¶ 2026/12/30 CC 医師会会費（日医・県医・市医）の一覧も調べる。追加で行は増えないが、名称を空にできるため（QA-015・QA-006）。未入会は、未入会の会費を選んだ行なので、空ではない
            if (checkBlankListRow(dvKaiinKaihiIshikai, t_kaiin_kaihi.FID_Kaihi, sgrid_kaihiIshikai, grid_KaihiIshikai, 1, iIshikai) == false ||
                checkBlankListRow(dvKaiinShinryo, t_kaiin_shinryoka.FID_Shinryoka, sgrid_shinryo, grid_Sinryo, 0, iTantoKamoku) == false ||
                checkBlankListRow(dvKaiinKaihi, t_kaiin_kaihi.FID_Kaihi, sgrid_kaihi, grid_Kaihi, 0, iSankaIkai) == false ||
                checkBlankListRow(dvKaiinGakkai, t_kaiin_gakkai.FID_Gakkai, sgrid_gakkai, grid_Gakkai, 0, iSyozokuGakkai) == false)
            {
                return false;
            }
            //¶ 2026/12/05 CC ここまで

            //¶ 2026/12/30 CC 一覧に、同じ会費の行が無いことの検査。入力のときにも止めているので、ここで見つかるのは、もとから 2 行あるデータ（QA-015）
            if (checkDuplicateKaihiRow(dvKaiinKaihiIshikai, sgrid_kaihiIshikai, grid_KaihiIshikai, 1, iIshikai) == false ||
                checkDuplicateKaihiRow(dvKaiinKaihi, sgrid_kaihi, grid_Kaihi, 0, iSankaIkai) == false)
            {
                return false;
            }

            return true;
        }

        //¶ 2026/12/05 CC ここから 一覧の、名称が空の行の検査
        /// <summary>
        /// 一覧に、名称（診療科・会費・学会）が空の行が無いことを確かめる。
        /// あれば、その一覧があるタブへ切り替えて、その行を入力状態にし、入力欄に誤りを表示して false を返す
        /// </summary>
        /// <param name="dv">一覧の行（この会員の分だけに絞り込んだもの）</param>
        /// <param name="field">名称の ID の列名</param>
        /// <param name="sgrid">一覧</param>
        /// <param name="grid">一覧のグリッド</param>
        /// <param name="col">名称の列の番号</param>
        /// <param name="input">名称の入力欄</param>
        bool checkBlankListRow(DBView dv, string field, SGridDB sgrid, SDataGrid grid, int col, Control input) //¶ 2026/12/30 CC 医師会会費の一覧は、名称が先頭の列ではないので、列を渡す（QA-015）
        {
            for (int i = 0; i < dv.Count; i++)
            {
                // 未入力は、NULL のほか、0（数値の列の既定値）のこともある
                if (Cast.Int(dv[i][field]) != 0)
                {
                    continue;
                }

                selectListInput(sgrid, grid, i, col);
                appToolTip.Show(input, AppToolTipIndex.CannotUseBlank);
                return false;
            }

            return true;
        }
        //¶ 2026/12/05 CC ここまで

        //¶ 2026/12/30 CC ここから （QA-015）
        /// <summary>
        /// 会費の一覧に、同じ会費の行が無いことを確かめる。あれば、後ろの行を入力状態にし、入力欄に誤りを表示して false を返す
        /// （もとからあるデータなので、値は空にしない）
        /// </summary>
        /// <param name="dv">一覧の行（この会員の分だけに絞り込んだもの）</param>
        /// <param name="sgrid">一覧</param>
        /// <param name="grid">一覧のグリッド</param>
        /// <param name="col">会費の列の番号</param>
        /// <param name="input">会費の入力欄</param>
        bool checkDuplicateKaihiRow(DBView dv, SGridDB sgrid, SDataGrid grid, int col, Control input)
        {
            List<int> ids = new List<int>();

            for (int i = 0; i < dv.Count; i++)
            {
                int id = Cast.Int(dv[i][t_kaiin_kaihi.FID_Kaihi]);
                if (ids.Contains(id) == true)
                {
                    selectListInput(sgrid, grid, i, col);
                    appToolTip.Show(input, AppToolTipIndex.DuplicateKaihi);
                    return false;
                }
                ids.Add(id);
            }

            return true;
        }

        /// <summary>
        /// 一覧の、指定した行・列のセルの入力を始める。一覧がタブの中にあれば、先にそのタブを表示する
        /// （表示していないタブの中へは、フォーカスを移せない）
        /// </summary>
        void selectListInput(SGridDB sgrid, SDataGrid grid, int row, int col)
        {
            for (Control parent = grid.Parent; parent != null; parent = parent.Parent)
            {
                TabPage page = parent as TabPage;
                if (page != null)
                {
                    tabInfo.SelectedTab = page;
                    break;
                }
            }

            sgrid.SetRow(row);
            sgrid.Select();
            grid.Col = col;
            sgrid.SelectInput();
        }
        //¶ 2026/12/30 CC ここまで

        /// <summary>
        /// 入力の誤りを、その入力欄に表示する。入力欄が、表示していないタブのページにあるときは、先にそのページへ切り替える
        /// （切り替えないと、フォーカスを移せず、メッセージも見えない位置に出る）
        /// </summary>
        void showInputError(Control ctl, AppToolTipIndex index, params object[] arglist) //¶ 2026/12/04 CC 文言に差し込む値（{0} など）を渡せるようにした
        {
            for (Control parent = ctl.Parent; parent != null; parent = parent.Parent)
            {
                TabPage page = parent as TabPage;
                if (page != null)
                {
                    tabInfo.SelectedTab = page;
                    break;
                }
            }

            ctl.Select();
            appToolTip.Show(ctl, index, arglist);
        }


        /// <summary>
        /// 保存終了
        /// </summary>
        void saveClose()
        {
            if (validateRow() == true)
            {
                formCloseReason = FormCloseReason.Save;
                this.Close();
            }
        }

        /// <summary>
        /// キャンセル
        /// </summary>
        void closeCancel()
        {
            this.Close();
        }

        /// <summary>
        /// タブ表示切替
        /// </summary>
        void showTab1()
        {
            tabInfo.SelectedIndex = 0;
        }

        /// <summary>
        /// タブ表示切替
        /// </summary>
        void showTab2()
        {
            tabInfo.SelectedIndex = 1;
        }

        /// <summary>
        /// タブ表示切替
        /// </summary>
        void showTab3()
        {
            tabInfo.SelectedIndex = 2;
        }

        /// <summary>
        /// データ取得
        /// </summary>
        DataRow getDataRow()
        {
            if (editrow != null)
            {
                return editrow;
            }

            return null;
        }
    }
}
