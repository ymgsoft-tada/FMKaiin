// XlDump.exe <入力 .xls/.xlsx> <出力 .txt>  セルの値・式・書式・結合・印刷の設定・図の位置を 1 行 1 項目で書き出す（NPOI で読む。Excel は使わない）
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.HSSF.UserModel;
using NPOI.HSSF.Util;
using NPOI.XSSF.UserModel;
internal static class XlDump
{
	static string E(string s) { return (s ?? "").Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n"); }
	static string V(ICell c, CellType t)
	{
		switch (t)
		{
			case CellType.Numeric: return "n:" + c.NumericCellValue.ToString("R", CultureInfo.InvariantCulture);
			case CellType.String: return "s:" + E(c.StringCellValue);
			case CellType.Boolean: return "b:" + c.BooleanCellValue;
			case CellType.Error: return "e:" + c.ErrorCellValue;
			default: return "";
		}
	}
	static string Color(ICellStyle s, bool xssf)
	{
		if (s.FillPattern == FillPattern.NoFill) { return "-"; }
		IColor c = s.FillForegroundColorColor;
		if (c == null) { return s.FillPattern + "?" ; }
		byte[] b = null;
		XSSFColor x = c as XSSFColor;
		if (x != null) { b = x.RGB; if (b == null) { return s.FillPattern + " idx" + x.Indexed; } }
		else { b = c.RGB; }
		return s.FillPattern + " " + (b == null ? "?" : BitConverter.ToString(b));
	}
	// C1Excel の .xls には無い記録があり、NPOI が例外にするので、項目ごとに受ける
	static void W(StreamWriter w, string head, Func<string> f)
	{
		string v;
		try { v = f(); } catch (Exception ex) { v = "(読めない " + ex.GetType().Name + ")"; }
		w.Write(head + v + "\n");
	}
	static string FontColor(IWorkbook wb, IFont f)
	{
		XSSFFont x = f as XSSFFont;
		byte[] b = null;
		if (x != null) { XSSFColor c = x.GetXSSFColor(); if (c != null) { b = c.RGB; } }
		else if (f.Color != 32767) { HSSFColor c = ((HSSFWorkbook)wb).GetCustomPalette().GetColor(f.Color); if (c != null) { b = c.RGB; } }
		string v = b == null ? "auto" : BitConverter.ToString(b, b.Length == 4 ? 1 : 0);
		return v == "00-00-00" ? "auto" : v;
	}
	static int Main(string[] a)
	{
		IWorkbook wb;
		using (FileStream fs = new FileStream(a[0], FileMode.Open, FileAccess.Read)) { wb = WorkbookFactory.Create(fs); }
		bool xssf = wb is XSSFWorkbook;
		using (StreamWriter w = new StreamWriter(a[1], false, new UTF8Encoding(false)))
		{
			w.Write("BOOK\tsheets\t" + wb.NumberOfSheets + "\n");
			w.Write("BOOK\tactive\t" + wb.ActiveSheetIndex + "\n");
			for (int i = 0; i < wb.NumberOfNames; i++) { IName n = wb.GetNameAt(i); string f = ""; try { f = n.RefersToFormula; } catch (Exception) { f = "?"; } w.Write("NAME\t" + n.NameName + "@" + n.SheetIndex + "\t" + f + "\n"); }
			for (int si = 0; si < wb.NumberOfSheets; si++)
			{
				ISheet s = wb.GetSheetAt(si);
				string p = "S" + si;
				w.Write(p + "\tname\t" + s.SheetName + "\n");
				w.Write(p + "\thidden\t" + wb.IsSheetHidden(si) + "\n");
				w.Write(p + "\tprintArea\t" + wb.GetPrintArea(si) + "\n");
				IPrintSetup ps = s.PrintSetup;
				W(w, p + "\tprint\t", delegate { return "paper=" + ps.PaperSize + " land=" + ps.Landscape + " scale=" + ps.Scale + " fitW=" + ps.FitWidth + " fitH=" + ps.FitHeight + " fit=" + s.FitToPage + " autobreak=" + s.Autobreaks; });
				W(w, p + "\tmargin\t", delegate { return "" + string.Join(" ", new string[] { s.GetMargin(MarginType.LeftMargin).ToString("0.###"), s.GetMargin(MarginType.RightMargin).ToString("0.###"), s.GetMargin(MarginType.TopMargin).ToString("0.###"), s.GetMargin(MarginType.BottomMargin).ToString("0.###"), s.GetMargin(MarginType.HeaderMargin).ToString("0.###"), s.GetMargin(MarginType.FooterMargin).ToString("0.###") }); });
				W(w, p + "\tcenter\t", delegate { return "" + s.HorizontallyCenter + " " + s.VerticallyCenter; });
				W(w, p + "\theader\t", delegate { return "" + E(s.Header.Left) + "|" + E(s.Header.Center) + "|" + E(s.Header.Right); });
				W(w, p + "\tfooter\t", delegate { return "" + E(s.Footer.Left) + "|" + E(s.Footer.Center) + "|" + E(s.Footer.Right); });
				W(w, p + "\trepeat\t", delegate { return "" + (s.RepeatingRows == null ? "" : s.RepeatingRows.FormatAsString()) + "|" + (s.RepeatingColumns == null ? "" : s.RepeatingColumns.FormatAsString()); });
				W(w, p + "\trowBreaks\t", delegate { return "" + string.Join(",", s.RowBreaks); });
				W(w, p + "\tview\t", delegate { return "grid=" + s.DisplayGridlines + " zero=" + s.DisplayZeros + " pane=" + (s.PaneInformation == null ? "" : s.PaneInformation.HorizontalSplitPosition + "," + s.PaneInformation.VerticalSplitPosition); });
				W(w, p + "\tprotect\t", delegate { return "" + s.Protect; });
				List<string> m = new List<string>();
				for (int i = 0; i < s.NumMergedRegions; i++) { m.Add(s.GetMergedRegion(i).FormatAsString()); }
				m.Sort(StringComparer.Ordinal);
				foreach (string x in m) { w.Write(p + "\tmerge " + x + "\t1\n"); }
				int maxc = 0;
				foreach (IRow r in s) { maxc = Math.Max(maxc, (int)r.LastCellNum); }
				for (int c = 0; c < maxc; c++) { w.Write(p + "\tcolw " + c + "\t" + s.GetColumnWidth(c) + (s.IsColumnHidden(c) ? " hidden" : "") + "\n"); }
				foreach (IRow r in s)
				{
					w.Write(p + "\trowh " + (r.RowNum + 1) + "\t" + r.HeightInPoints.ToString("0.##") + (r.ZeroHeight ? " hidden" : "") + "\n");
					foreach (ICell c in r.Cells)
					{
						string ad = new CellReference(c.RowIndex, c.ColumnIndex).FormatAsString();
						if (c.CellType == CellType.Formula) { w.Write(p + "\tcell " + ad + "\tf:" + E(c.CellFormula) + "\n" + p + "\tcache " + ad + "\t" + V(c, c.CachedFormulaResultType) + "\n"); }
						else if (c.CellType != CellType.Blank) { w.Write(p + "\tcell " + ad + "\t" + V(c, c.CellType) + "\n"); }
						ICellStyle st = c.CellStyle;
						IFont f = null; try { f = st.GetFont(wb); } catch (Exception) { }   // C1Excel の .xls は、書体の番号が NPOI の読み方と合わないことがある
						w.Write(p + "\tfmt " + ad + "\t" + E(st.GetDataFormatString()) + "\n");
						w.Write(p + "\tfont " + ad + "\t" + (f == null ? "?" : f.FontName + " " + f.FontHeightInPoints + (f.IsBold ? " B" : "") + (f.IsItalic ? " I" : "") + (f.Underline != FontUnderlineType.None ? " U" : "") + (f.IsStrikeout ? " S" : "")) + "\n");
						w.Write(p + "\tfcolor " + ad + "\t" + (f == null ? "?" : FontColor(wb, f)) + "\n");
						w.Write(p + "\talign " + ad + "\t" + st.Alignment + " " + st.VerticalAlignment + (st.WrapText ? " wrap" : "") + (st.ShrinkToFit ? " shrink" : "") + " ind" + st.Indention + " rot" + st.Rotation + "\n");
						w.Write(p + "\tborder " + ad + "\t" + st.BorderLeft + " " + st.BorderTop + " " + st.BorderRight + " " + st.BorderBottom + "\n");
						w.Write(p + "\tfill " + ad + "\t" + Color(st, xssf) + "\n");
						w.Write(p + "\tlock " + ad + "\t" + st.IsLocked + "\n");
					}
				}
				try
				{
					int k = 0;
					if (xssf)
					{
						XSSFDrawing d = ((XSSFSheet)s).GetDrawingPatriarch();
						if (d != null) { foreach (XSSFShape sh in d.GetShapes()) { XSSFClientAnchor an = sh.GetAnchor() as XSSFClientAnchor; w.Write(p + "\tshape " + (k++) + "\t" + (an == null ? "?" : an.Col1 + "," + an.Row1 + "-" + an.Col2 + "," + an.Row2) + "\n"); } }
					}
					else
					{
						HSSFPatriarch d = s.DrawingPatriarch as HSSFPatriarch;
						if (d != null) { foreach (HSSFShape sh in d.Children) { HSSFClientAnchor an = sh.Anchor as HSSFClientAnchor; w.Write(p + "\tshape " + (k++) + "\t" + (an == null ? "?" : an.Col1 + "," + an.Row1 + "-" + an.Col2 + "," + an.Row2) + "\n"); } }
					}
				}
				catch (Exception ex) { w.Write(p + "\tshape\t(例外) " + ex.GetType().Name + "\n"); }
			}
		}
		return 0;
	}
}
