using System;
using System.Data;
using System.Windows.Forms;
using ComponentSUI;
using ComponentDB;

namespace App
{
    /// <summary>
    /// 基本情報。<see cref="FormMasterBasic"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系のコントロール・コードは使っていない。項目と入力欄の受け渡しは <see cref="SControlDB"/>、
    /// 入力ルールは <see cref="AppSControlRule"/>、銀行の一覧は <see cref="AppSTableCombo"/> を使う。
    /// FormMasterBasic との違いは、FAX 番号の入力欄を電話番号とは別に持つこと
    /// （FormMasterBasic は、「電話番号 2」と「FAX 番号」の 2 項目を、同じ 3 つの入力欄に結び付けている）。
    /// 「電話番号 2」の項目は、この画面では表示も変更もしない。
    /// </remarks>
    public partial class FormMasterBasic2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        private SControlDB sctl;
        private DBView dvBasic;

        /// <summary>
        /// 画面を表示したときの、行の内容。閉じるときに、入力があったかを調べるのに使う
        /// </summary>
        private RowSnapshot shownrow = null;

        /// <summary>画面を作る。</summary>
        public FormMasterBasic2()
        {
            InitializeComponent();

            // 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// フォームを閉じる
        /// </summary>
        protected override void FormFrame_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (formCloseReason == FormCloseReason.Save)
            {
                if (dvBasic.HasChanges() == true)
                {
                    AppGlobal.DB.UpdateTable(TableProp.t_basic);

                    // Basicクラスの再定義(情報更新の可能性があるため)
                    AppGlobal.InitBasic();
                }
            }
            else
            if (sctl != null && shownrow != null)
            {
                //¶ 2026/12/07 CC 追加。ほかのマスターの入力画面と同じく、入力があったときだけ、破棄の確認を出す
                // フォーカスがある入力欄の内容を、行へ書き戻してから、変更の有無を調べる
                sctl.Update();

                if (shownrow.IsModified(getDataRow()) == true)
                {
                    if (AppMsgBox.Show(AppMsgBoxIndex.CancelClose) == System.Windows.Forms.DialogResult.No)
                    {
                        e.Cancel = true;
                    }
                }

                //¶ 2026/12/31 CC 登録せずに閉じるときは、行に書き込んだ値を元に戻す。AppGlobal.Basic は同じ行を指しているので、
                //¶ 2026/12/31 CC 戻さないと、取り消した値が帳票と FB データ作成の画面に出る（QA-090）
                if (e.Cancel == false)
                {
                    AppGlobal.InitBasic();
                }
            }

            base.FormFrame_FormClosing(sender, e);
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            // 振込元銀行の一覧
            AppSTableCombo.SetComboBox_Bank(iBank);

            // 日付表示のコンボ ボックス
            iDispSeireki.BeginUpdate();
            iDispSeireki.AddItem("西暦", true);
            iDispSeireki.AddItem("和暦", false);
            iDispSeireki.EndUpdate();

            dvBasic = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_basic));

            sctl = new SControlDB(this, getDataRow, AppGlobal.DB.DBZipCode);

            sctl.Add(new SControlDBRuby(
                            new string[]{
                                t_basic.FBAS_Name,
                                t_basic.FBAS_NameFurigana,
                            },
                            new STextBox[]{
                                iName,
                                iNameFurigana,
                            }));

            sctl.Add(new SControlDBText(t_basic.FBAS_NameDaihyo, iNameDaihyo));

            sctl.Add(new SControlDBPostAddr(
                            new string[]{
                                t_basic.FBAS_Post,
                                t_basic.FBAS_Addr1
                            },
                            new STextBox[]{
                                iPost1,
                                iPost2,
                                iAddr1
                            }));

            sctl.Add(new SControlDBText(t_basic.FBAS_Addr2, iAddr2));
            sctl.Add(new SControlDBHyphenSplit(t_basic.FBAS_Tel1, new STextBox[] { iTel1_1, iTel1_2, iTel1_3 }));
            sctl.Add(new SControlDBHyphenSplit(t_basic.FBAS_Fax, new STextBox[] { iFax_1, iFax_2, iFax_3 }));
            sctl.Add(new SControlDBText(t_basic.FBAS_HojinNo, iHojinNo));
            sctl.Add(new SControlDBCombo(t_basic.FBAS_DispSeireki, iDispSeireki));
            sctl.Add(new SControlDBCombo(t_basic.FID_Bank, iBank));

            sctl.EndAdd(AppSControlRule.Rule);

            rowFetch();

            iName.Select();

            //¶ 2026/12/07 CC ここまでに入れた最初の値を控える。閉じるときに、これと比べて、入力があったかを調べる
            shownrow = new RowSnapshot(getDataRow());

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncMasterBasic.Functions);

            funcKeys.On(FuncMasterBasic.ShowBank, showBank);
            funcKeys.On(FuncMasterBasic.Save, saveClose);
            funcKeys.On(FuncMasterBasic.Cancel, cancelClose);
        }

        /// <summary>
        /// 銀行情報リスト表示
        /// </summary>
        void showBank()
        {
            //¶ 2026/12/31 CC フォーカスがある入力欄の内容を、行へ書き戻しておく。戻ったときに行の値で選択し直すので、
            //¶ 2026/12/31 CC 書き戻さないと、選び直した直後の振込元が元に戻る（QA-089）
            sctl.Update();

            FormMasterBasic2_Bank frm = new FormMasterBasic2_Bank();
            frm.ShowDialog();
            frm.Dispose();

            // 銀行情報が変更されている可能性があるので、一覧を作り直してから、行の値で選択し直す
            AppSTableCombo.SetComboBox_Bank(iBank);
            sctl.FetchByControl(iBank);
        }

        /// <summary>
        /// レコードの検証
        /// </summary>
        /// <returns></returns>
        bool validateRow()
        {
            // フォーカスがある入力欄の内容を、行へ書き戻す（ファンクション キーではフォーカスが動かないため）
            sctl.Update();

            t_basic xrow = new t_basic(dvBasic[0]);

            // 空白チェック
            //¶ 2026/12/31 CC 振込元銀行を必須にした。空のまま登録すると、未入金者用請求書を出せない（QA-091）
            Control[] ctls =
            {
                iName, iNameFurigana, iBank
            };

            foreach (Control ctl in ctls)
            {
                if (ctl.Text.Trim().Length == 0) //¶ 2026/12/30 CC 空白だけの入力も、空と同じに扱う（QA-008）
                {
                    ctl.Select();
                    appToolTip.Show(ctl, AppToolTipIndex.CannotUseBlank);
                    return false;
                }
            }

            if (xrow.BAS_Name == null)
            {
                iName.Select();
                appToolTip.Show(iName, AppToolTipIndex.CannotUseBlank);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 登録処理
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
        void cancelClose()
        {
            this.Close();
        }

        /// <summary>
        /// 行情報のフェッチ
        /// </summary>
        void rowFetch()
        {
            if (sctl != null)
            {
                sctl.FetchAll();
            }
        }

        /// <summary>
        /// 行情報の取得
        /// </summary>
        DataRow getDataRow()
        {
            return dvBasic[0].Row;
        }
    }
}
