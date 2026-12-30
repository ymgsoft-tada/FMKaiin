using System;
using System.Data;
using System.Windows.Forms;
using ComponentSUI;
using ComponentDB;
using ComponentIO;

namespace App
{
    /// <summary>
    /// 引落データ編集画面。<see cref="FormHikiotoshi_DlgEntry"/> と同じ内容を、S 系の部品（comset の UI）で作ったもの。
    /// </summary>
    /// <remarks>
    /// Gc 系・Yc 系のコントロール・コードは使っていない。一覧は <see cref="SGridDB"/> で、セルに入力欄を重ねて、その場で編集する
    /// （参加医会は <see cref="STableComboBox"/>、金額は <see cref="SNumberBox"/>、支払方法は <see cref="SComboBox"/>、備考は <see cref="STextBox"/>）。
    /// 入力欄と行の値の受け渡しは <see cref="SControlDB"/>、入力ルールは <see cref="AppSControlRule"/> を使う。
    /// </remarks>
    public partial class FormHikiotoshi2_DlgEntry : FormFrame2
    {
        /// <summary>BIZ UDPゴシックが PC に無いときに、見出しや項目名に使うフォント。</summary>
        private const string FallbackFontFamily = "Meiryo UI";

        /// <summary>選択中の月度</summary>
        public DateTime SelectYM { get; set; }

        /// <summary>選択中の会員情報</summary>
        public Kaiin SelectKaiin { get; set; }

        DBView dvHiki;

        SGridDB sgrid;
        SControlDB sctl;

        /// <summary>
        /// ほかの行と同じ会費が入力されたので、空にしたか。登録の検査（<see cref="validateRow"/>）で使う
        /// </summary>
        bool clearedDuplicate; //¶ 2026/12/30 CC （QA-015）

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public FormHikiotoshi2_DlgEntry()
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
            if (sgrid != null)
            {
                switch (e.KeyCode)
                {
                    case Keys.Enter:
                        if (this.ActiveControl == grid)
                        {
                            // グリッドで Enter: 指しているセルの入力を始める
                            sgrid.SelectInput();
                            return;
                        }
                        if (sgrid.IsInputControl(this.ActiveControl))
                        {
                            // 参加医会の一覧を開いている間の Enter は、コントロールが使う（指している行の確定）
                            if (base.CheckEnabledFormKeyPreview(e.KeyCode) == true)
                            {
                                return;
                            }

                            // 次の入力欄へ。最後の行の最後の入力欄からは、グリッドへ戻る
                            sgrid.SelectNextInput(!e.Shift);
                            return;
                        }
                        break;

                    case Keys.Escape:
                        if (sgrid.IsInputControl(this.ActiveControl))
                        {
                            // 一覧を開いている間の Esc は、コントロールが使う（一覧を閉じる）
                            if (base.CheckEnabledFormKeyPreview(e.KeyCode) == true)
                            {
                                return;
                            }

                            // 入力をやめて、グリッドへ戻る
                            sgrid.Select();
                            return;
                        }
                        break;
                }
            }

            base.FormFrame_KeyDown(sender, e); // 条件に合わない場合は、親の処理
        }

        /// <summary>
        /// 初回描画処理
        /// </summary>
        protected override void FormFrame_Shown(object sender, EventArgs e)
        {
            dvHiki = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_hikiotoshi), this.BindingContext);
            dvHiki.RowFilterQuery($"{t_hikiotoshi.FID_Kaiin} = {SelectKaiin.ID} AND {t_hikiotoshi.FHiki_DateYM} = #{SelectYM}#");

            iDateYM.Text = AppSDate.GetYearMonth(SelectYM);
            iKaiin.Text = $"{SelectKaiin.CD} {SelectKaiin.XRow.Kaiin_Name}";

            //¶ 2026/12/23 CC 参加医会は、全会費から選ぶ（会員データの会費額調整の画面と同じ範囲）。
            //¶ 2026/12/23 CC 以前は、会員に登録してある会費だけに絞っていたので、日医調整金などの、会員の設定にない会費を足せなかった。
            //¶ 2026/12/23 CC 調整額から作られた、設定にない会費の行も、入力欄が空になっていた
            DBView dvKaihi = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaihi));
            dvKaihi.SortQuery($"{t_kaihi.FCD_Kaihi}");

            AppSTableCombo.SetComboBox_Kaihi(iKaihi, dvKaihi); // iSearch 参加医会

            //¶ 2026/12/23 CC 支払方法（会費額調整の画面と同じ選択肢）
            AppSCombo.SetComboBox(iShiharai, enumKbn.DShiharai, (int)eShiharai.None);

            sgrid = new SGridDB(grid, this);
            AppSGrid.SetInputMarquee(sgrid); // 入力できる一覧なので、指しているセルを枠で囲む
            sgrid.Add(new SGridDBText(t_hikiotoshi.FID_Kaihi, "参加医会", 180)
            {
                UnboundFetch = ubIkai,
                InputControl = iKaihi,
                ClearByDeleteKey = false, // グリッドの上の Delete・BackSpace で、項目を空にしない（C1 版と同じ動き）
                InputTabIndex = 0,
            });
            sgrid.Add(new SGridDBCurrency(t_hikiotoshi.FHiki_Cost, "金額", 150)
            {
                InputControl = iCost,
                ClearByDeleteKey = false, // グリッドの上の Delete・BackSpace で、項目を空にしない（C1 版と同じ動き）
                InputTabIndex = 1,
            });
            sgrid.Add(new SGridDBText(t_hikiotoshi.FHiki_Shiharai, "支払方法", 100, SGridDBCellDisp.Center)
            {
                UnboundFetch = ubShiharai,
                InputControl = iShiharai,
                ClearByDeleteKey = false, //¶ 2026/12/23 CC グリッドの上の Delete・BackSpace で、項目を空にしない（ほかの列と同じ）
                InputTabIndex = 2,
            });
            sgrid.Add(new SGridDBText(t_hikiotoshi.FHiki_Memo, "備考", 0.0f)
            {
                InputControl = iMemo,
                ClearByDeleteKey = false, // グリッドの上の Delete・BackSpace で、項目を空にしない（C1 版と同じ動き）
                InputTabIndex = 3,
            });
            sgrid.EndAdd(dvHiki);

            sctl = new SControlDB(this, getDataRow);
            SControlDBCombo cmb = new SControlDBCombo(t_hikiotoshi.FID_Kaihi, iKaihi);
            cmb.UpdateRunEx = cmbUpdateRunEx;
            sctl.Add(cmb);
            sctl.Add(new SControlDBNumber(t_hikiotoshi.FHiki_Cost, iCost));
            sctl.Add(new SControlDBCombo(t_hikiotoshi.FHiki_Shiharai, iShiharai));
            sctl.Add(new SControlDBText(t_hikiotoshi.FHiki_Memo, iMemo));
            sctl.EndAdd(AppSControlRule.Rule);

            rowFetch();
            calcTotal();

            // イベント登録
            grid.RowColChange += grid_RowColChange;
            iCost.ValueChanged += iCost_ValueChanged;

            grid.Select();

            base.FormFrame_Shown(sender, e);
        }

        /// <summary>
        /// 参加医会を行へ書き戻すとき: 参加医会が変わっていれば、その会費の支払方法を入れる。
        /// 会員の設定にある会費は、その設定の支払方法。設定にない会費（日医調整金など）は、口座①（会費額調整の画面の初期値と同じ）。
        /// 入れた後も、支払方法の列で変えられる。
        /// ほかの行と同じ会費なら、空にして知らせる（支払方法も空になる）。
        /// </summary>
        object cmbUpdateRunEx(ISRow row, object data)
        {
            DataRow current = getDataRow();
            if (current != null)
            {
                t_hikiotoshi xrow = new t_hikiotoshi(current);

                //¶ 2026/12/23 CC 参加医会が変わっていないときは、支払方法を入れ直さない。
                //¶ 2026/12/23 CC 入れ直すと、支払方法の列で選び直した内容が、参加医会の欄を通るたびに元へ戻る
                if (Cast.Int(xrow.ID_Kaihi_Null) == Cast.Int(data))
                {
                    return data;
                }

                //¶ 2026/12/30 CC ほかの行と同じ会費は入れさせない。空にして、この後は、参加医会を空にしたときと同じ処理をする（QA-015）
                if (findSameRow(current, Cast.Int(data)) >= 0)
                {
                    data = null;
                    iKaihi.SelectByValue(null);
                    clearedDuplicate = true;
                    showDuplicate(current);
                }

                xrow.Hiki_Shiharai = eShiharai.None;
                Kaihi kaihi = AppGlobal.Kaihis.Get(Cast.Int(data));
                if (kaihi != null)
                {
                    xrow.Hiki_Shiharai = SelectKaiin.GetShiharai(kaihi);

                    //¶ 2026/12/23 CC 会員の設定にない会費（支払方法が決まらない）は、口座①にする。
                    //¶ 2026/12/23 CC 支払方法が無いままだと、銀行へ出す引落ファイルなどから漏れる
                    if (xrow.Hiki_Shiharai == eShiharai.None)
                    {
                        xrow.Hiki_Shiharai = eShiharai.Koza1;
                    }
                }

                //¶ 2026/12/23 CC 支払方法の入力欄を、行に入れた値に合わせる
                sctl.FetchByControl(iShiharai);
            }

            return data;
        }

        //¶ 2026/12/30 CC ここから 同じ会費の 2 行めを止める（QA-015）
        /// <summary>
        /// 同じ会費の行を、<paramref name="current"/> のほかから探す。会費が空なら、同じとはしない
        /// </summary>
        /// <returns>行の番号。無ければ -1</returns>
        int findSameRow(DataRow current, int kaihi)
        {
            if (kaihi == 0)
            {
                return -1;
            }

            for (int i = 0; i < dvHiki.Count; i++)
            {
                t_hikiotoshi xrow = new t_hikiotoshi(dvHiki[i]);
                if (xrow.Row != current && xrow.ID_Kaihi == kaihi)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// 空にした参加医会の入力欄に、会費が重なっていることを表示する
        /// </summary>
        /// <param name="target">入力していた行</param>
        void showDuplicate(DataRow target)
        {
            if (sgrid.IsInputActive == true)
            {
                // F11 など、入力欄にフォーカスがあるまま書き戻したとき
                appToolTip.Show(iKaihi, AppToolTipIndex.DuplicateKaihi);
                return;
            }

            // フォーカスがほかへ移っている最中なので、移り終えてから、空にした欄へ戻して知らせる
            // （ここで知らせると、入力欄はもう見えない位置にあり、ツールチップも見えない）
            BeginInvoke(new MethodInvoker(delegate
            {
                if (this.CanFocus == false)
                {
                    return; // 画面を閉じた後など
                }
                for (int i = 0; i < dvHiki.Count; i++)
                {
                    if (dvHiki[i].Row == target)
                    {
                        sgrid.SetRow(i);
                        sgrid.Select();
                        grid.Col = 0;
                        sgrid.SelectInput();
                        appToolTip.Show(iKaihi, AppToolTipIndex.DuplicateKaihi);
                        break;
                    }
                }
            }));
        }
        //¶ 2026/12/30 CC ここまで

        /// <summary>
        /// 閉じる処理
        /// </summary>
        protected override void FormFrame_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (formCloseReason == FormCloseReason.Save)
            {
                AppGlobal.DB.UpdateTable(TableProp.t_hikiotoshi);
            }
            else
            {
                // フォーカスがある入力欄の内容を、行へ書き戻してから、変更の有無を調べる
                if (sctl != null)
                {
                    sctl.Update();
                }

                if (dvHiki.HasChanges() == true && AppMsgBox.Show(this, AppMsgBoxIndex.CancelClose) == DialogResult.No)
                {
                    e.Cancel = true;
                }
                else
                {
                    dvHiki.RejectChanges();
                }
            }

            base.FormFrame_FormClosing(sender, e);
        }

        /// <summary>
        /// 金額の変更: 入力するたびに、行へ書いて、合計を直す
        /// </summary>
        private void iCost_ValueChanged(object sender, EventArgs e)
        {
            sctl.UpdateByControl(iCost);
            calcTotal();
        }

        private void grid_RowColChange(object sender, SDataGridRowColChangeEventArgs e)
        {
            rowFetch();
        }

        /// <summary>
        /// 引落金額の合計の更新
        /// </summary>
        void calcTotal()
        {
            decimal cost = 0;
            for (int i = 0; i < dvHiki.Count; i++)
            {
                t_hikiotoshi xrow = new t_hikiotoshi(dvHiki[i]);
                cost += xrow.Hiki_Cost;
            }
            iTotalCost.Value = cost;
        }

        /// <summary>
        /// 指している行の内容を、入力欄にセットします（行が無ければ、入力欄を空にします）
        /// </summary>
        void rowFetch()
        {
            if (dvHiki.CurrentRow == null)
            {
                sctl.ClearAll();
            }
            else
            {
                sctl.FetchAll();
            }
        }

        /// <summary>
        /// 入力欄とやり取りする行（グリッドで指している行）
        /// </summary>
        DataRow getDataRow()
        {
            if (dvHiki.CurrentRow != null)
            {
                return dvHiki.CurrentRow.Row;
            }

            return null;
        }

        /// <summary>
        /// 参加医会名
        /// </summary>
        string ubIkai(SGridDBColumn col, int row)
        {
            t_hikiotoshi xrow = new t_hikiotoshi(dvHiki[row]);
            Kaihi ka = AppGlobal.Kaihis.Get(xrow.ID_Kaihi);

            if (ka != null)
            {
                return ka.XRow.Kaihi_Name;
            }

            return null;
        }

        /// <summary>
        /// 支払方法（支払方法が入っていない行は、空欄）
        /// </summary>
        string ubShiharai(SGridDBColumn col, int row)
        {
            t_hikiotoshi xrow = new t_hikiotoshi(dvHiki[row]);
            int val = (int)xrow.Hiki_Shiharai;

            if (xrow.Hiki_Shiharai != eShiharai.None && enumKbn.DShiharai.ContainsKey(val) == true)
            {
                return enumKbn.DShiharai[val];
            }

            return null;
        }

        /// <summary>
        /// ファンクションの設定
        /// </summary>
        protected override void SetFunction()
        {
            funcKeys = new FunctionKeyBinder(funckey, FuncHikiotoshi_DlgEntry.Functions);

            funcKeys.On(FuncHikiotoshi_DlgEntry.RowAdd, rowAdd);
            funcKeys.On(FuncHikiotoshi_DlgEntry.RowDelete, rowDelete);
            funcKeys.On(FuncHikiotoshi_DlgEntry.Save, saveClose);
            funcKeys.On(FuncHikiotoshi_DlgEntry.Cancel, formClose);
        }

        /// <summary>
        /// 追加（行を足して、参加医会の入力を始める）
        /// </summary>
        void rowAdd()
        {
            t_hikiotoshi xrow = new t_hikiotoshi(dvHiki.NewRow());
            xrow.ID_Hikiotoshi = AppDbID.GetNewID(dvHiki, t_hikiotoshi.FID_Hikiotoshi);
            xrow.ID_Kaiin = SelectKaiin.ID;
            xrow.Hiki_DateYM = SelectYM;
            xrow.LastUpdateUser = AppGlobal.LoginUser.ID;
            dvHiki.Add(xrow.Row);

            // 追加した行を指して、編集状態にする
            sgrid.SetRow(dvHiki.Count - 1);
            sgrid.Select();
            grid.Col = 0;
            sgrid.SelectInput();
        }

        /// <summary>
        /// 削除（指している行を消す）
        /// </summary>
        void rowDelete()
        {
            if (dvHiki.Count == 0)
            {
                return;
            }

            if (AppMsgBox.Show(this, AppMsgBoxIndex.DeleteSelectedRow) == DialogResult.Yes)
            {
                dvHiki.Delete();

                //¶ 2026/12/04 CC 先に、入力欄を、新しく指している行の内容にする。
                //¶ 2026/12/04 CC 入力欄にフォーカスがあるまま消すと、下の Select でフォーカスが外れるときに、入力欄に残っている「消した行の値」が、次の行へ書き戻されていた
                rowFetch();

                // 入力状態になっているかもしれないので、グリッドへフォーカスを移す
                sgrid.Select();
                rowFetch();
                calcTotal();
            }
        }

        /// <summary>
        /// 検証処理
        /// </summary>
        bool validateRow()
        {
            // フォーカスがある入力欄の内容を、行へ書き戻す（ファンクション キーではフォーカスが動かないため）
            clearedDuplicate = false;
            sctl.Update();

            //¶ 2026/12/30 CC 入力中の会費がほかの行と同じで、空にして知らせたところなので、登録しない（QA-015）
            if (clearedDuplicate == true)
            {
                return false;
            }

            for (int i = 0; i < dvHiki.Count; i++)
            {
                t_hikiotoshi xrow = new t_hikiotoshi(dvHiki[i]);

                if (xrow.ID_Kaihi_Null == null)
                {
                    sgrid.SetRow(i);
                    sgrid.Select();
                    grid.Col = 0;
                    sgrid.SelectInput();
                    appToolTip.Show(iKaihi, AppToolTipIndex.CannotUseBlank);
                    return false;
                }

                //¶ 2026/12/30 CC 前の行と同じ会費。入力のときにも止めているので、ここで見つかるのは、もとから 2 行あるデータ。値は空にしない（QA-015）
                int same = findSameRow(xrow.Row, xrow.ID_Kaihi);
                if (same >= 0 && same < i)
                {
                    sgrid.SetRow(i);
                    sgrid.Select();
                    grid.Col = 0;
                    sgrid.SelectInput();
                    appToolTip.Show(iKaihi, AppToolTipIndex.DuplicateKaihi);
                    return false;
                }

                //¶ 2026/12/23 CC 支払方法が空の行は、登録させない（銀行へ出す引落ファイルなどから漏れるため）
                if (xrow.Hiki_Shiharai == eShiharai.None)
                {
                    sgrid.SetRow(i);
                    sgrid.Select();
                    grid.Col = 2;
                    sgrid.SelectInput();
                    appToolTip.Show(iShiharai, AppToolTipIndex.CannotUseBlank);
                    return false;
                }

                if (xrow.Row.RowState != DataRowState.Unchanged)
                {
                    xrow.LastUpdateUser = AppGlobal.LoginUser.ID;
                }
            }

            return true;
        }

        /// <summary>
        /// 登録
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
        void formClose()
        {
            this.Close();
        }
    }
}
