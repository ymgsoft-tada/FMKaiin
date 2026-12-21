using ComponentSUI;

namespace App
{
    /// <summary>
    /// グリッド（<see cref="SDataGrid"/>）の、画面に共通の設定。S 系のコントロールを使う画面用。
    /// </summary>
    public static class AppSGrid
    {
        /// <summary>
        /// セルに入力欄を重ねるグリッドの、指している位置の示し方を設定する。
        /// 指している行を色で示して、指しているセルを枠で囲む。
        /// 枠の色と枠の中の色は、SDataGrid・SGridDB の既定に任せる（入力を始められるセルは白い背景に青い枠、
        /// 入力欄の無い列では枠だけ）。
        /// </summary>
        /// <remarks>
        /// 見るだけの一覧では呼ばない（行を色で示すだけの、SDataGrid の既定のままにする）。
        /// <see cref="SGridDB"/> を作った後なら、列を足す前でも後でも呼べる。
        /// </remarks>
        public static void SetInputMarquee(SGridDB sgrid)
        {
            SDataGrid grid = sgrid.Grid;
            grid.MarqueeStyle = SDataGridMarquee.RowAndCell;
        }
    }
}
