using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using ComponentSUI;
using ComponentDB;
using ComponentIO;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// 宛名ラベルの印刷条件の画面。<see cref="FormOutAtenaLabel"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。会員コード・医療機関コードの範囲は <see cref="STableComboBox"/>、
    /// 会員区分は <see cref="SComboBox"/>、宛先は <see cref="SRadioButton"/>、印字開始位置と繰返し枚数は <see cref="SNumberBox"/>。
    /// 帳票は、元の画面と同じもの（<see cref="ReportFlexAtenaLabel"/>）を使い、帳票へは元の画面と同じ値を渡す。
    /// </remarks>
    public partial class FormOutAtenaLabel2 : FormFrame
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        //¶ 2026/12/03 CC 出力する参加医会（会費属性）。初期状態はすべて出力
        List<int> ikaiSelected = new List<int>();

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

            //¶ 2026/12/03 CC 会員区分（先頭は「すべて」。初期値も「すべて」）
            AppSCombo.SetComboBox(iKaiinKbn, enumKbn.DTypeKaiin, true, (int)eTypeKaiin.None);
            iKaiinKbn.SelectedIndex = 0;

            // 参加医会（初期状態はすべて出力）
            ikaiSelected = FormOutAtenaLabel2_DlgIkai.GetIkaiList().Select(x => x.Key).ToList();
            showIkaiInfo();

            // 初期値
            chkZaiseki.Checked = true;
            chkIdo.Checked = true; //¶ 2026/12/04 CC 異動も、最初からチェックしておく（在籍と同じに扱う。会員情報・会員一覧表の条件と同じ）
            chkTaikaiNozoku.Checked = true;
            rdoKaiin.Checked = true;
            changeDest();

            //■ イベントの登録
            rdoKaiin.CheckedChanged += (s, ev) => changeDest();
            rdoIkai.CheckedChanged += (s, ev) => changeDest();
            rdoIryo.CheckedChanged += (s, ev) => changeDest();
            btnIkaiSelect.Click += (s, ev) => selectIkai();

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// 出力する参加医会を選択ダイアログで選ぶ
        /// </summary>
        void selectIkai()
        {
            FormOutAtenaLabel2_DlgIkai frm = new FormOutAtenaLabel2_DlgIkai(ikaiSelected);
            frm.ShowDialog();
            if (frm.FormCloseReason == FormCloseReason.Save)
            {
                ikaiSelected = frm.Selected;
            }
            frm.Dispose();
            frm = null;

            showIkaiInfo();
        }

        /// <summary>
        /// 出力する参加医会の件数と、除外した参加医会の名前を表示する
        /// </summary>
        void showIkaiInfo()
        {
            //¶ 2026/12/03 CC SLabel は 1 行だけ表示するので、件数と、除外した参加医会の名前を、2 行に分けて表示する
            //¶ 2026/12/03 CC （名前が収まらないときは、末尾が「…」になる）
            List<KeyValuePair<int, string>> ikais = FormOutAtenaLabel2_DlgIkai.GetIkaiList();
            string[] offs = ikais.Where(x => ikaiSelected.Contains(x.Key) == false).Select(x => x.Value).ToArray();
            if (offs.Length == 0)
            {
                lblIkaiInfo.Text = $"{ikais.Count}件すべてを出力";
                lblIkaiOff.Text = "";
            }
            else if (offs.Length == ikais.Count)
            {
                lblIkaiInfo.Text = "出力する参加医会がありません";
                lblIkaiOff.Text = "";
            }
            else
            {
                lblIkaiInfo.Text = $"{ikais.Count}件中 {ikais.Count - offs.Length}件を出力";
                lblIkaiOff.Text = $"（除外: {string.Join("、", offs)}）";
            }
        }

        /// <summary>
        /// 宛先の切り替え
        /// </summary>
        void changeDest()
        {
            //¶ 2026/12/03 CC 画面の大きさは変えない。会員と医療機関の条件は同じ位置で入れ替え、
            //¶ 2026/12/03 CC 参加医会の行は宛先が参加医会のときだけ表示する（一覧は別ダイアログ）
            bool isIryo = (rdoIryo.Checked == true);
            bool isIkai = (rdoIkai.Checked == true);
            pnlKaiin.Visible = (isIryo == false);
            pnlIryo.Visible = isIryo;
            lblIkai.Visible = isIkai;
            btnIkaiSelect.Visible = isIkai;
            lblIkaiInfo.Visible = isIkai;
            lblIkaiOff.Visible = isIkai;
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutAtenaLabel.Functions);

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
        ReportFlexAtenaLabel.Joken createJoken()
        {
            ReportFlexAtenaLabel.Joken joken = new ReportFlexAtenaLabel.Joken();
            if (rdoIryo.Checked == true)
            {
                joken.Dest = ReportFlexAtenaLabel.eDest.IryoKikan;
            }
            else if (rdoIkai.Checked == true)
            {
                joken.Dest = ReportFlexAtenaLabel.eDest.Ikai;
            }
            else
            {
                joken.Dest = ReportFlexAtenaLabel.eDest.Kaiin;
            }

            // 会員の条件
            joken.KaiinCdFrom = getCode(iKaiinFrom, t_kaiin.FCD_Kaiin);
            joken.KaiinCdTo = getCode(iKaiinTo, t_kaiin.FCD_Kaiin);
            if (iKaiinKbn.SelectedIndex >= 0)
            {
                int kbn = Cast.Int(iKaiinKbn.GetValue(iKaiinKbn.SelectedIndex));
                if (kbn != AppSCombo.SelectAllValue)
                {
                    joken.KaiinKbn = kbn;
                }
            }
            if (chkZaiseki.Checked == true)
            {
                joken.Zaiseki.Add((int)eTypeZaiseki.Zaiseki);
            }
            if (chkIdo.Checked == true)
            {
                joken.Zaiseki.Add((int)eTypeZaiseki.Ido);
            }
            if (chkTaikai.Checked == true)
            {
                joken.Zaiseki.Add((int)eTypeZaiseki.Taikai);
            }

            // 参加医会の条件
            joken.Zokusei.AddRange(ikaiSelected);

            // 医療機関の条件
            joken.IryoCdFrom = getCode(iIryoFrom, t_iryokikan.FIRK_Code);
            joken.IryoCdTo = getCode(iIryoTo, t_iryokikan.FIRK_Code);
            joken.ExceptTaikai = chkTaikaiNozoku.Checked;

            // 印刷の設定
            joken.StartRow = (int)numRow.Value.Value;
            joken.StartCol = (int)numCol.Value.Value;
            joken.Copies = (int)numCopy.Value.Value;
            return joken;
        }

        /// <summary>
        /// プレビュー
        /// </summary>
        void preview()
        {
            if (validateRow() == true)
            {
                ReportFlexAtenaLabel rep = new ReportFlexAtenaLabel();
                rep.CreateView(createJoken());
                rep.ReportExec();
                rep = null;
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
