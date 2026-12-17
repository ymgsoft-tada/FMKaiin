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
    /// 宛名ラベルの、出力する参加医会を選ぶ画面。<see cref="FormOutAtenaLabel_DlgIkai"/> と同じ内容を、S 系のコントロール（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。チェックは <see cref="SCheckBox"/>。
    /// チェックは、参加医会（会費属性）の一覧から作るので、Designer.cs には無い。
    /// </remarks>
    public partial class FormOutAtenaLabel2_DlgIkai : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        /// <summary>並べる列の数</summary>
        const int ColCount = 3;
        /// <summary>チェック1つ分の幅（次のチェックとのすき間を含む）</summary>
        const int ColWidth = 250;
        /// <summary>横に並べるチェックの間のすき間</summary>
        const int ColGap = 6;
        /// <summary>行の間隔（高さ 24 + すき間 7）</summary>
        const int RowPitch = 31;
        /// <summary>行の高さ</summary>
        const int RowHeight = 24;
        /// <summary>チェックの左端（項目名と同じ位置）</summary>
        const int ItemLeft = 26;
        /// <summary>最後の行の下のすき間</summary>
        const int BottomGap = 32;

        //¶ 2026/12/03 CC チェックボックスと会費属性の対応
        Dictionary<SCheckBox, int> chks = new Dictionary<SCheckBox, int>();

        /// <summary>
        /// 出力する参加医会（会費属性）。決定で閉じたときに更新される
        /// </summary>
        public List<int> Selected { get; private set; }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        /// <param name="selected">出力する参加医会（会費属性）</param>
        public FormOutAtenaLabel2_DlgIkai(List<int> selected)
        {
            Selected = new List<int>(selected);
            InitializeComponent();

            //¶ 2026/12/03 CC チェックは、ここで作る（画面を表示する前に作っておくと、表示倍率に合わせた拡大が、ほかのコントロールと同じように働く）
            createCheckBoxes();

            //¶ 2026/12/03 CC 背景の画像と、その上に重ねる透明なコントロールをまとめて描いて、ちらつきを抑える
            DoubleBuffered = true;

            FontFallback.ReplaceMissingFamilies(this, FallbackFontFamily);
        }

        /// <summary>
        /// 選択できる参加医会（会費属性）を番号順に取得する
        /// </summary>
        public static List<KeyValuePair<int, string>> GetIkaiList()
        {
            //¶ 2026/12/03 CC 医師会（日医・県医・市医）は参加医会として扱わない（元の画面と同じ）
            int[] ignores = { (int)eKaihiZokusei.None, (int)eKaihiZokusei.Nichii, (int)eKaihiZokusei.Keni, (int)eKaihiZokusei.Shii };
            return enumKbn.DKaihiZokusei
                .Where(x => ignores.Contains(x.Key) == false)
                .OrderBy(x => x.Key)
                .ToList();
        }

        /// <summary>
        /// 参加医会のチェックボックスを会費属性の番号順に並べる
        /// </summary>
        void createCheckBoxes()
        {
            List<KeyValuePair<int, string>> ikais = GetIkaiList();
            //¶ 2026/12/03 CC 上から下、左の列から右の列の順に並べる（元の画面と同じ）
            int rows = Math.Max(1, (ikais.Count + ColCount - 1) / ColCount);
            int top = lblGuide.Bottom + (RowPitch - RowHeight); //¶ 2026/12/03 CC 説明文の次の行から始める

            secBody.SuspendLayout();
            for (int i = 0; i < ikais.Count; i++)
            {
                SCheckBox chk = new SCheckBox();
                chk.Location = new Point(ItemLeft + ColWidth * (i / rows), top + RowPitch * (i % rows));
                chk.Size = new Size(ColWidth - ColGap, RowHeight);
                chk.TabIndex = i;
                chk.Text = ikais[i].Value;
                chk.UseVisualStyleBackColor = false;
                chk.Checked = Selected.Contains(ikais[i].Key);
                secBody.Controls.Add(chk);
                chks.Add(chk, ikais[i].Key);
            }
            secBody.ResumeLayout(false);

            //¶ 2026/12/03 CC 参加医会の数が変わっても収まるよう、パネルとフォームの高さを、作った行に合わせる
            int bottom = top + RowPitch * (rows - 1) + RowHeight;
            int diff = (bottom + BottomGap) - secBody.Height;
            if (diff != 0)
            {
                secBody.Height += diff;
                funckey.Top += diff;
                this.ClientSize = new Size(this.ClientSize.Width, this.ClientSize.Height + diff);
            }
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncOutAtenaLabel_DlgIkai.Functions);

            funcKeys.On(FuncOutAtenaLabel_DlgIkai.SelectAll, () => setChecked(true));
            funcKeys.On(FuncOutAtenaLabel_DlgIkai.ClearAll, () => setChecked(false));
            funcKeys.On(FuncOutAtenaLabel_DlgIkai.Save, okClose);
            funcKeys.On(FuncOutAtenaLabel_DlgIkai.Cancel, formClose);
        }

        /// <summary>
        /// チェックをまとめて切り替える
        /// </summary>
        void setChecked(bool value)
        {
            foreach (SCheckBox chk in chks.Keys)
            {
                chk.Checked = value;
            }
        }

        /// <summary>
        /// 決定して閉じる
        /// </summary>
        void okClose()
        {
            Selected = chks.Where(x => x.Key.Checked == true).Select(x => x.Value).ToList();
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
