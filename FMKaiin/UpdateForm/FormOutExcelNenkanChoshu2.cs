using System;
using System.Collections.Generic;
using System.ComponentModel;
using ComponentSUI;
using ComponentDB;
using ComponentIO;

namespace App
{
    /// <summary>
    /// 年間会費徴収書類の Excel 出力の画面。<see cref="FormOutExcelNenkanChoshu"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。年は <see cref="SDateBox"/>、会員は <see cref="STableComboBox"/>、
    /// 書類タイプの選択は <see cref="SRadioButton"/> を使う。出力の処理は <see cref="AppExcelNenkanChoshu2"/>（ComponentExcel を使う版）を使う。
    /// </remarks>
    public partial class FormOutExcelNenkanChoshu2 : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormOutExcelNenkanChoshu2()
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
            // 会員コンボの作成
            DBView dv = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
            AppSTableCombo.SetComboBox_Kaiin(iKaiinFrom, dv);

            //¶ 2026/12/23 CC 会員の一覧は、退会者を除く。「退会者を含める」にチェックを付けたときだけ、退会者も出す
            setKaiinFilter();
            chkTaikai.CheckedChanged += chkTaikai_CheckedChanged;

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// 「退会者を含める」のチェックに合わせて、会員の一覧を絞り込む。
        /// 選んでいる会員が一覧から外れたときは、未選択に戻し、会員の欄も空にする。
        /// </summary>
        void setKaiinFilter()
        {
            bool selected = (iKaiinFrom.SelectedRow != null);

            if (chkTaikai.Checked == true)
            {
                iKaiinFrom.RowFilter = "";
            }
            else
            {
                iKaiinFrom.RowFilter = DBQuery.GetSql($"{t_kaiin.FKaiin_TypeZaiseki} <> {(int)eTypeZaiseki.Taikai}"); // 在籍区分:退会以外
            }

            //¶ 2026/12/31 CC 絞り込みで選択が外れても、入力欄の氏名は残る（STableComboBox.RowFilter の動き）。選んだままに見えないように、欄も空にする
            if (selected == true && iKaiinFrom.SelectedRow == null)
            {
                iKaiinFrom.SelectedValue = null;
            }
        }

        private void chkTaikai_CheckedChanged(object sender, EventArgs e)
        {
            setKaiinFilter();
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutExcelNenkanChoshu.Functions);

            iYear.Value = AppSDate.ParseDateFirstDay(DateTime.Now);

            rdoYotei.Checked = true;

            funcKeys.On(FuncOutExcelNenkanChoshu.OutExcel, doExec);
            funcKeys.On(FuncOutExcelNenkanChoshu.Close, formClose);
        }

        /// <summary>
        /// Excel 出力
        /// </summary>
        void doExec()
        {
            if (iYear.Value == null)
            {
                iYear.Select();
                appToolTip.Show(iYear, AppToolTipIndex.CannotUseBlank);
                return;
            }

            // 会員の指定は必須
            Kaiin ka = AppGlobal.Kaiins.Get(Cast.Int(iKaiinFrom.SelectedValue));
            if (ka == null)
            {
                iKaiinFrom.Select();
                appToolTip.Show(iKaiinFrom, AppToolTipIndex.CannotUseBlank);
                return;
            }

            int year = iYear.Value.Value.Year;
            AppExcelNenkanChoshu2.eType type = (rdoYotei.Checked == true) ? AppExcelNenkanChoshu2.eType.Yotei : AppExcelNenkanChoshu2.eType.Meisai;

            // 出力は1人ずつ。複数人に広げる場合は、このリストに会員を足す
            List<Kaiin> kaiins = new List<Kaiin>();
            kaiins.Add(ka);

            AppExcelNenkanChoshu2 xls = new AppExcelNenkanChoshu2(year, type, kaiins);

            switch (xls.Execute())
            {
                case AppExcel2.eResult.Success:
                    //¶ 2026/12/25 CC 出力したファイルを開く。完了メッセージは、開けなかったときだけ出す
                    if (AppExcel2.OpenFile(xls.FilePath) == false)
                    {
                        AppMsgBox.Show(this, AppMsgBoxIndex.CreateExcelFile);
                    }
                    break;
                case AppExcel2.eResult.Cancel:
                    break;
                case AppExcel2.eResult.NotExistTemplate:
                    AppMsgBox.Show(this, AppMsgBoxIndex.NotExistFile);
                    break;
                case AppExcel2.eResult.NotFoundData:
                    AppMsgBox.Show(this, AppMsgBoxIndex.NotFoundDataExport);
                    break;
                case AppExcel2.eResult.CannotFileSave:
                    //¶ 2026/12/31 CC 保存先のファイルが開かれている場合など。確かめることと保存先を知らせる（PDF の保存と同じ）
                    AppMsgBox.Show(this, AppMsgBoxIndex.FailedSaveExcelFile, xls.FilePath);
                    break;
                default:
                    AppMsgBox.Show(this, AppMsgBoxIndex.FailedExcelFile);
                    break;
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
