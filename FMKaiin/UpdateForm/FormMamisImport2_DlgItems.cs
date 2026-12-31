using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ComponentSUI;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// MAMISデータ取込の取込設定の画面。<see cref="FormMamisImport_DlgItems"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// MAMISのデータで更新する項目を選択します。設定は基本情報に保存し、次回の取込でも使います。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。チェックは <see cref="SCheckBox"/>、まとまりの見出しは <see cref="SLabel"/>。
    /// チェックと見出しは、取込設定の項目の一覧（<see cref="AppMamisImport.ItemGroups"/>）から作るので、Designer.cs には無い。
    /// </remarks>
    public partial class FormMamisImport2_DlgItems : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        /// <summary>1行に並べるチェックの数</summary>
        const int ColCount = 3;
        /// <summary>チェック1つ分の幅（次のチェックとのすき間を含む）</summary>
        const int ColWidth = 250;
        /// <summary>横に並べるチェックの間のすき間</summary>
        const int ColGap = 6;
        /// <summary>チェックの四角と、文字との間・右の余白の分の幅</summary>
        const int CheckMargin = 30;
        /// <summary>行の間隔（高さ 24 + すき間 7）</summary>
        const int RowPitch = 31;
        /// <summary>行の高さ</summary>
        const int RowHeight = 24;
        /// <summary>まとまりの見出しの左端（項目名と同じ位置）</summary>
        const int HeadLeft = 26;
        /// <summary>チェックの左端（見出しより 16 右へ下げる）</summary>
        const int ItemLeft = HeadLeft + 16;
        /// <summary>次のまとまりの見出しまでのすき間</summary>
        const int GroupGap = 17;
        /// <summary>最後の行の下のすき間</summary>
        const int BottomGap = 32;

        /// <summary>
        /// チェックボックスと取込設定の項目の対応
        /// </summary>
        Dictionary<SCheckBox, AppMamisImport.ItemGroup> chks = new Dictionary<SCheckBox, AppMamisImport.ItemGroup>();

        //¶ 2026/12/31 CC 追加（QA-073）
        /// <summary>
        /// 画面を表示したときの、取り込まない項目のキー（閉じるときに、変更があったかを調べる）
        /// </summary>
        List<string> shownOffKeys = null;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormMamisImport2_DlgItems()
        {
            InitializeComponent();

            //¶ 2026/12/03 CC チェックと見出しは、ここで作る（画面を表示する前に作っておくと、表示倍率に合わせた拡大が、ほかのコントロールと同じように働く）
            createCheckBoxes();

            //¶ 2026/12/03 CC 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            //¶ 2026/12/03 CC 保存してある取込設定（取り込まない項目）を、チェックに反映する
            List<string> offs = AppMamisImport.GetOffKeys();

            foreach (KeyValuePair<SCheckBox, AppMamisImport.ItemGroup> pair in chks)
            {
                if (pair.Value.Fixed == false)
                {
                    pair.Key.Checked = (offs.Contains(pair.Value.Key) == false);
                }
            }

            shownOffKeys = getOffKeys(); //¶ 2026/12/31 CC 追加（QA-073）

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// 取込設定の項目の一覧（AppMamisImport.ItemGroups）から、チェックボックスを作成します。
        /// 会員情報入力画面の場所（基本情報・情報1・情報3）ごとに、見出しを付けます。
        /// </summary>
        void createCheckBoxes()
        {
            int top = lblGuide.Bottom + (RowPitch - RowHeight); //¶ 2026/12/03 CC 説明文の次の行から始める
            int bottom = lblGuide.Bottom;
            int tab = 0;

            secBody.SuspendLayout();

            foreach (string category in AppMamisImport.ItemGroups.Select(x => x.Category).Distinct())
            {
                AppMamisImport.ItemGroup[] grps = AppMamisImport.ItemGroups.Where(x => x.Category == category).ToArray();
                int col = 0;
                int row = 0;

                //¶ 2026/12/03 CC まとまりの見出し（枠は置かない。S画面仕様の 1.7「項目のまとまり」）
                SLabel head = new SLabel();
                head.BackColor = Color.Transparent;
                head.Font = new Font("BIZ UDPゴシック", 10.5F, FontStyle.Bold, GraphicsUnit.Point, ((byte)(128)));
                head.ForeColor = Color.FromArgb(17, 42, 74);
                head.Location = new Point(HeadLeft, top);
                head.Size = new Size(400, RowHeight);
                head.TabStop = false;
                head.Text = category;
                secBody.Controls.Add(head);

                for (int i = 0; i < grps.Length; i++)
                {
                    AppMamisImport.ItemGroup grp = grps[i];

                    SCheckBox chk = new SCheckBox();
                    chk.TabIndex = tab++;
                    chk.Text = grp.Name;
                    chk.UseVisualStyleBackColor = false;
                    chk.Checked = true;

                    //¶ 2026/12/03 CC 常に取り込む項目は、チェックを付けたまま変更できないようにする
                    if (grp.Fixed == true)
                    {
                        chk.Text = $"{grp.Name}（常に取込）";
                        chk.Enabled = false;
                    }

                    //¶ 2026/12/03 CC 名前が 1 列の幅に収まらない項目は、2 列分（または 3 列分）の幅にする。その行に入らなければ、次の行へ送る
                    int need = TextRenderer.MeasureText(chk.Text, chk.Font).Width + CheckMargin;
                    int span = Math.Min(ColCount, Math.Max(1, (need + ColGap + ColWidth - 1) / ColWidth));
                    if (col + span > ColCount)
                    {
                        col = 0;
                        row++;
                    }

                    chk.Location = new Point(ItemLeft + ColWidth * col, top + RowPitch * (1 + row));
                    chk.Size = new Size(ColWidth * span - ColGap, RowHeight);

                    col += span;
                    if (col >= ColCount)
                    {
                        col = 0;
                        row++;
                    }

                    secBody.Controls.Add(chk);
                    chks.Add(chk, grp);
                }

                int rows = (col == 0) ? row : row + 1;
                bottom = top + RowPitch * rows + RowHeight;
                top = bottom + GroupGap;
            }

            secBody.ResumeLayout(false);

            //¶ 2026/12/03 CC 項目の数が変わっても収まるよう、パネルとフォームの高さを、作った行に合わせる
            int diff = (bottom + BottomGap) - secBody.Height;
            if (diff != 0)
            {
                secBody.Height += diff;
                funckey.Top += diff;
                this.ClientSize = new Size(this.ClientSize.Width, this.ClientSize.Height + diff);
            }
        }

        /// <summary>
        /// ファンクションの登録
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncMamisImport_DlgItems.Functions);

            funcKeys.On(FuncMamisImport_DlgItems.SelectAll, selectAll);
            funcKeys.On(FuncMamisImport_DlgItems.Save, saveClose);
            funcKeys.On(FuncMamisImport_DlgItems.Cancel, formClose);
        }

        //¶ 2026/12/31 CC 追加。ほかの登録の画面と同じく、変更があったときだけ、破棄の確認を出す（QA-073）
        /// <summary>
        /// 閉じる処理
        /// </summary>
        protected override void FormFrame_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (formCloseReason != FormCloseReason.Save)
            {
                if (shownOffKeys != null && shownOffKeys.SequenceEqual(getOffKeys()) == false)
                {
                    if (AppMsgBox.Show(this, AppMsgBoxIndex.CancelClose) == DialogResult.No)
                    {
                        e.Cancel = true;
                    }
                }
            }

            base.FormFrame_FormClosing(sender, e);
        }

        /// <summary>
        /// 全て選択（初期状態に戻す）
        /// </summary>
        void selectAll()
        {
            foreach (SCheckBox chk in chks.Keys)
            {
                chk.Checked = true;
            }
        }

        //¶ 2026/12/31 CC 閉じるときの変更の有無の確かめでも使うので、saveClose から分けた（QA-073）
        /// <summary>
        /// チェックの付いていない項目（取り込まない項目）のキーを取得します。常に取り込む項目は含みません。
        /// </summary>
        List<string> getOffKeys()
        {
            List<string> offs = new List<string>();

            foreach (KeyValuePair<SCheckBox, AppMamisImport.ItemGroup> pair in chks)
            {
                if (pair.Value.Fixed == false && pair.Key.Checked == false)
                {
                    offs.Add(pair.Value.Key);
                }
            }

            return offs;
        }

        /// <summary>
        /// 登録
        /// </summary>
        void saveClose()
        {
            //¶ 2026/12/03 CC 保存するのは「取り込まない項目」。全てのチェックを外しても、常に取り込む項目は残る
            if (AppMamisImport.SaveOffKeys(getOffKeys()) == false)
            {
                AppMsgBox.Show(this, AppMsgBoxIndex.FailedSaveMamisImportItems);
                return;
            }

            formCloseReason = FormCloseReason.Save;
            this.Close();
        }

        /// <summary>
        /// キャンセル
        /// </summary>
        void formClose()
        {
            this.Close();
        }
    }
}
