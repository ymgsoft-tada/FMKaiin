using System.Drawing;
using ComponentSUI;

namespace App
{
    /// <summary>
    /// グリッド（<see cref="SDataGrid"/>）の、画面に共通の設定。S 系のコントロールを使う画面用。
    /// </summary>
    public static class AppSGrid
    {
        // 指しているセルの枠の色と、枠の中の色。NAS の収入内訳の画面（FormShunyuUchiwakeS）と同じ。
        // 枠は、指している行の左端の線（SDataGrid の既定の色）と同じ濃い青にする。
        // 枠の中の白は、指している行の背景が薄い色（SDataGrid の既定の色）であることが前提。
        // 行の背景を濃い色に変える画面では、文字が読めなくなるので、ここの色も変えること
        private static readonly Color CurrentCellFrameColor = Color.FromArgb(0x21, 0x63, 0x9C);
        private static readonly Color CurrentCellBackColor = Color.White;

        /// <summary>
        /// セルに入力欄を重ねるグリッドの、指している位置の示し方を設定する。
        /// 指している行を色で示して、指しているセルを枠で囲む。枠の中を白くするのは、入力を始められるセルだけ
        /// （入力欄の無い列では、枠だけを描く）。
        /// </summary>
        /// <remarks>
        /// 見るだけの一覧では呼ばない（行を色で示すだけの、SDataGrid の既定のままにする）。
        /// <see cref="SGridDB"/> を作った後なら、列を足す前でも後でも呼べる。
        /// </remarks>
        public static void SetInputMarquee(SGridDB sgrid)
        {
            SDataGrid grid = sgrid.Grid;
            grid.MarqueeStyle = SDataGridMarquee.RowAndCell;
            grid.CurrentCellFrameColor = CurrentCellFrameColor;
            grid.CurrentCellBackColor = CurrentCellBackColor;
            sgrid.FillCurrentCellOnlyIfInputAllowed = true;
        }
    }
}
