using System;
using System.Drawing;
using System.Windows.Forms;
using ComponentSUI;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// 帳票の条件の画面に、「サイン」の行（なし／OP前／OP後）を足す。
    /// 押印（検印）の枠がある帳票の右上に出す、赤い丸囲みの「OP前」「OP後」を選ぶための行。
    /// </summary>
    /// <remarks>
    /// 行は、条件の枠（secBody）のいちばん下に足し、その 1 行分だけ、枠・ファンクションキー・画面を下へ広げる。
    /// 各画面のデザイナーには置かず、コンストラクタで <c>InitializeComponent()</c> の後に作る。
    /// 帳票の側は <see cref="ReportFlexCommon.AddOpSign"/>。
    /// </remarks>
    public class OpSignSelector
    {
        //¶ 2026/12/22 CC 条件の画面の行の送り・行の高さ・枠の下の余白（対象の 5 画面で共通）
        const int RowPitch = 31;
        const int RowHeight = 24;
        const int BottomPadding = 32;

        SLabel lbl;
        SRadioButton rdoNone;
        SRadioButton rdoMae;
        SRadioButton rdoAto;

        /// <summary>
        /// コンストラクタ。「サイン」の行を足す。
        /// </summary>
        /// <param name="form">条件の画面</param>
        /// <param name="secBody">条件の枠。この中に、ほかのラジオボタンを直接置いていないこと</param>
        /// <param name="funckey">ファンクションキーのバー</param>
        public OpSignSelector(Form form, Control secBody, Control funckey)
        {
            int top = secBody.Height - BottomPadding + (RowPitch - RowHeight);

            lbl = new SLabel();
            lbl.BackColor = Color.Transparent;
            lbl.Font = new Font("BIZ UDPゴシック", 10.5F, FontStyle.Regular, GraphicsUnit.Point, ((byte)(128)));
            lbl.ForeColor = Color.FromArgb(38, 86, 134);
            lbl.Location = new Point(26, top);
            lbl.Name = "lblOpSign";
            lbl.Size = new Size(118, RowHeight);
            lbl.TabIndex = 190;
            lbl.TabStop = false;
            lbl.Text = "サイン";

            rdoNone = createRadio("rdoOpSignNone", "なし", 150, top, 90);
            rdoMae = createRadio("rdoOpSignMae", "OP前", 226, top, 91);
            rdoAto = createRadio("rdoOpSignAto", "OP後", 308, top, 92);

            secBody.Controls.Add(lbl);
            secBody.Controls.Add(rdoNone);
            secBody.Controls.Add(rdoMae);
            secBody.Controls.Add(rdoAto);

            //¶ 2026/12/22 CC 初期値は「なし」（画面を開くたびに「なし」から始まる）
            rdoNone.Checked = true;

            //¶ 2026/12/22 CC 1 行分、枠・ファンクションキー・画面を下へ広げる
            secBody.Height += RowPitch;
            funckey.Top += RowPitch;
            form.ClientSize = new Size(form.ClientSize.Width, form.ClientSize.Height + RowPitch);
        }

        SRadioButton createRadio(string name, string text, int left, int top, int tabIndex)
        {
            SRadioButton rdo = new SRadioButton();
            rdo.Location = new Point(left, top);
            rdo.Name = name;
            rdo.Size = new Size(76, RowHeight);
            rdo.TabIndex = tabIndex;
            rdo.TabStop = true;
            rdo.Text = text;
            rdo.UseVisualStyleBackColor = false;
            return rdo;
        }

        /// <summary>
        /// 選んでいる区分。行を隠しているときは「出さない」
        /// </summary>
        public ReportFlexCommon.eOpSign Kind
        {
            get
            {
                if (Visible == false)
                {
                    return ReportFlexCommon.eOpSign.None;
                }
                if (rdoMae.Checked == true)
                {
                    return ReportFlexCommon.eOpSign.Mae;
                }
                if (rdoAto.Checked == true)
                {
                    return ReportFlexCommon.eOpSign.Ato;
                }
                return ReportFlexCommon.eOpSign.None;
            }
        }

        bool visible = true;

        /// <summary>
        /// 行を表示するか。サインの対象でない帳票を選んでいるときに隠す（行の場所は空けたままにする）
        /// </summary>
        public bool Visible
        {
            get { return visible; }
            set
            {
                visible = value;
                lbl.Visible = value;
                rdoNone.Visible = value;
                rdoMae.Visible = value;
                rdoAto.Visible = value;
            }
        }
    }
}
