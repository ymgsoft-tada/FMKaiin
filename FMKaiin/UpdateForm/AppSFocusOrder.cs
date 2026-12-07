using System.Collections.Generic;
using System.Windows.Forms;
using C1.Win.C1TrueDBGrid;
using ComponentSUI;

namespace App
{
    /// <summary>
    /// [作成者 CC]
    /// 入力の画面で、Enter・Tab でフォーカスを移す順番。入力欄と、セルの中で入力する一覧（<see cref="SGridDB"/>）を、
    /// 移る順に登録しておき、<see cref="Move"/> で次・前へ移す。
    /// </summary>
    /// <remarks>
    /// <para>
    /// フォームの決まり（デザイナーのタブ順）だけでは移れないところを補う。
    /// 一覧では、セルの入力欄を順に移り、端まで来たら一覧の外へ出る。行の無い一覧は飛ばす。
    /// タブのページ（<see cref="TabPage"/>）の中の入力欄へ移るときは、先にそのページへ切り替える
    /// （表示していないページの中へは、フォーカスを移せない）。最後まで来たら、最初へ戻る。
    /// </para>
    /// <para>
    /// 使い方: 一覧の準備（SGridDB.EndAdd）が終わったあとで作り、<see cref="Add"/>・<see cref="AddGrid"/>・<see cref="AddPass"/> を、移る順に呼ぶ。
    /// フォームの KeyDown（Enter と、一覧の中の Tab）と ProcessDialogKey（そのほかの Tab）から <see cref="Move"/> を呼ぶ。
    /// </para>
    /// </remarks>
    internal sealed class AppSFocusOrder
    {
        /// <summary>移る先の 1 つ（入力欄か、一覧）。</summary>
        private sealed class Stop
        {
            /// <summary>入力欄。一覧のときは、グリッド</summary>
            public Control Control;
            /// <summary>一覧。入力欄のときは null</summary>
            public SGridDB Grid;
            /// <summary>一覧で、次へ移ってきたときに入力を始める列</summary>
            public int FirstCol;
            /// <summary>一覧で、前へ移ってきたときに入力を始める列</summary>
            public int LastCol;
            /// <summary>false なら、移る先にしない（ここから移ることだけができる）</summary>
            public bool Enterable = true;
        }

        private readonly Form _form;
        private readonly List<Stop> _stops = new List<Stop>();

        /// <param name="form">入力欄のあるフォーム。</param>
        public AppSFocusOrder(Form form)
        {
            _form = form;
        }

        /// <summary>入力欄を、移る順に登録する。</summary>
        public void Add(params Control[] controls)
        {
            foreach (Control control in controls)
            {
                _stops.Add(new Stop { Control = control });
            }
        }

        /// <summary>
        /// セルの中で入力する一覧を登録する。
        /// </summary>
        /// <param name="sgrid">一覧。</param>
        /// <param name="firstCol">行の中で、最初に入力する列の番号。</param>
        /// <param name="lastCol">行の中で、最後に入力する列の番号。</param>
        public void AddGrid(SGridDB sgrid, int firstCol, int lastCol)
        {
            _stops.Add(new Stop { Control = sgrid.Grid, Grid = sgrid, FirstCol = firstCol, LastCol = lastCol });
        }

        /// <summary>
        /// 移る先にはしないが、そこにフォーカスがあるときは、ここに登録した位置から次・前へ移るコントロールを登録する
        /// （Enter を別の用途に使う一覧など）。
        /// </summary>
        public void AddPass(Control control)
        {
            _stops.Add(new Stop { Control = control, Enterable = false });
        }

        /// <summary>
        /// フォーカスを、次（<paramref name="forward"/> が false なら前）へ移す。
        /// </summary>
        /// <param name="forward">true で次へ、false で前へ。</param>
        /// <param name="startInputOnGrid">
        /// 一覧（グリッド）にフォーカスがあるときに、指しているセルで入力を始めるなら true（Enter）。
        /// false なら、一覧の外へ移る（Tab）。
        /// </param>
        /// <returns>
        /// 処理したら true。フォーカスのあるコントロールが登録されていなければ、何もせずに false を返す
        /// （呼び出した側で、フォームの決まりどおりに移す）。
        /// </returns>
        public bool Move(bool forward, bool startInputOnGrid)
        {
            bool inInput;
            int current = IndexOfActive(out inInput);
            if (current < 0)
            {
                return false;
            }

            Stop stop = _stops[current];
            if (stop.Grid != null)
            {
                if (inInput == true)
                {
                    //¶ 2026/12/07 CC セルの入力欄を、順に移る。端まで来たら false が返り、フォーカスはグリッドに戻っている
                    if (stop.Grid.SelectNextInput(forward) == true)
                    {
                        return true;
                    }
                }
                else if (startInputOnGrid == true)
                {
                    stop.Grid.SelectInput();
                    if (stop.Grid.IsInputActive == true)
                    {
                        return true;
                    }
                }
            }

            //¶ 2026/12/07 CC 次・前の、移れるところを探す。最後まで来たら、最初へ戻る
            for (int n = 1; n < _stops.Count; n++)
            {
                int index = forward ? (current + n) % _stops.Count : (current - n + _stops.Count) % _stops.Count;
                if (Enter(_stops[index], forward) == true)
                {
                    return true;
                }
            }

            //¶ 2026/12/07 CC 移れるところが、ほかに無い
            return true;
        }

        /// <summary>
        /// フォーカスのあるコントロールが、何番目に登録したものか。登録が無ければ -1。
        /// </summary>
        /// <param name="inInput">一覧の、セルの入力欄にフォーカスがあるなら true。</param>
        private int IndexOfActive(out bool inInput)
        {
            inInput = false;

            //¶ 2026/12/07 CC 入力欄が、別のコントロールの中に作られていることがあるので、親へたどりながら探す
            for (Control control = ActiveLeaf(); control != null && control != _form; control = control.Parent)
            {
                for (int i = 0; i < _stops.Count; i++)
                {
                    Stop stop = _stops[i];
                    if (stop.Control == control)
                    {
                        return i;
                    }
                    if (stop.Grid != null && stop.Grid.IsInputControl(control) == true)
                    {
                        inInput = true;
                        return i;
                    }
                }
            }
            return -1;
        }

        /// <summary>フォーカスのあるコントロール（コンテナーの中まで、たどったもの）。</summary>
        private Control ActiveLeaf()
        {
            Control control = _form.ActiveControl;
            while (true)
            {
                ContainerControl container = control as ContainerControl;
                if (container == null || container.ActiveControl == null)
                {
                    return control;
                }
                control = container.ActiveControl;
            }
        }

        /// <summary>
        /// <paramref name="stop"/> へフォーカスを移す。移れなければ（無効、非表示、行の無い一覧など）false。
        /// </summary>
        private bool Enter(Stop stop, bool forward)
        {
            if (stop.Enterable == false || stop.Control.Enabled == false)
            {
                return false;
            }

            if (stop.Grid != null)
            {
                C1TrueDBGrid grid = stop.Grid.Grid;
                if (grid.RowCount <= 0)
                {
                    return false;
                }
                if (ShowPage(grid) == false)
                {
                    return false;
                }

                //¶ 2026/12/07 CC 次へ移ってきたら最初の行の最初の入力欄、前へ移ってきたら最後の行の最後の入力欄から
                stop.Grid.SetRow(forward ? 0 : grid.RowCount - 1);
                stop.Grid.Select();
                grid.Col = forward ? stop.FirstCol : stop.LastCol;
                stop.Grid.SelectInput();
                return stop.Grid.IsInputActive;
            }

            if (ShowPage(stop.Control) == false)
            {
                return false;
            }
            stop.Control.Select();
            return true;
        }

        /// <summary>
        /// <paramref name="control"/> がタブのページの中にあれば、そのページへ切り替える。
        /// 切り替えても表示されないコントロールなら false。
        /// </summary>
        private static bool ShowPage(Control control)
        {
            for (Control parent = control.Parent; parent != null; parent = parent.Parent)
            {
                TabPage page = parent as TabPage;
                TabControl tab = page == null ? null : page.Parent as TabControl;
                if (tab != null && tab.SelectedTab != page)
                {
                    tab.SelectedTab = page;
                }
            }
            return control.Visible;
        }
    }
}
