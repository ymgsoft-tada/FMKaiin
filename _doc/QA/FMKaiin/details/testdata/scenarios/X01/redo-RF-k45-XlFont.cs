// K-45: Excel の書体を、1.0.1 の .xls と 1.1.0 の .xlsx で比べるために、セルごとの書体を書き出す（NPOI で読む。Excel は使わない）。担当 RF。
// 使い方: XlFont.exe <入力 .xls/.xlsx> <出力 .tsv> [all]（all を書くと、値の無いセルも書き出す。テンプレートを見るとき）
//   .xls は、FONT の記録を並びのまま自分で数えて、XF が指す番号を 2 通りに読む:
//     std = BIFF の決まり（番号 4 は欠番。4 より後ろは 1 つ前の記録）。NPOI の GetFont と同じ
//     raw = 欠番を置かない（番号どおりの記録）。C1Excel が欠番を置かずに書いた場合はこちらが正しい
//   出力の列: シート、セル、値（先頭 20 字）、std の書体、raw の書体（.xlsx は両方同じ）
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using NPOI.HSSF.Record;
using NPOI.HSSF.UserModel;
using NPOI.SS.UserModel;
using NPOI.SS.Util;
using NPOI.XSSF.UserModel;

internal static class XlFont
{
	static string F(string name, double pt, bool bold, bool italic, bool under)
	{
		return name + " " + pt + (bold ? " B" : "") + (italic ? " I" : "") + (under ? " U" : "");
	}
	static string FR(FontRecord r)
	{
		return r == null ? "?" : F(r.FontName, r.FontHeight / 20.0, r.BoldWeight >= 700, r.IsItalic, r.Underline != 0);
	}
	static int Main(string[] args)
	{
		Console.OutputEncoding = new UTF8Encoding(false);
		if (args.Length < 2) { Console.WriteLine("使い方: XlFont.exe <入力> <出力> [all]"); return 2; }
		bool all = args.Length > 2 && args[2] == "all";
		IWorkbook wb;
		using (FileStream fs = File.OpenRead(args[0])) { wb = WorkbookFactory.Create(fs); }
		List<FontRecord> fonts = new List<FontRecord>();
		NPOI.HSSF.Model.InternalWorkbook iw = null;
		HSSFWorkbook h = wb as HSSFWorkbook;
		if (h != null)
		{
			iw = h.Workbook;
			IEnumerable recs = (IEnumerable)iw.GetType().GetProperty("Records", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(iw, null);
			foreach (object r in recs) { FontRecord f = r as FontRecord; if (f != null) { fonts.Add(f); } }
		}
		using (StreamWriter w = new StreamWriter(args[1], false, new UTF8Encoding(false)))
		{
			w.WriteLine("# FONT の記録 " + fonts.Count + " 個: " + string.Join(" / ", fonts.ConvertAll(FR).ToArray()));
			for (int s = 0; s < wb.NumberOfSheets; s++)
			{
				ISheet sh = wb.GetSheetAt(s);
				for (int r = sh.FirstRowNum; r <= sh.LastRowNum; r++)
				{
					IRow row = sh.GetRow(r);
					if (row == null) { continue; }
					foreach (ICell c in row.Cells)
					{
						string v;
						try { v = c.ToString(); } catch (Exception) { v = "?"; }
						if (string.IsNullOrWhiteSpace(v) && all == false) { continue; }
						v = v.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ");
						if (v.Length > 20) { v = v.Substring(0, 20); }
						string std, raw;
						if (iw != null)
						{
							ExtendedFormatRecord xf = iw.GetExFormatAt(c.CellStyle.Index);
							int idx = xf.FontIndex;
							raw = idx < fonts.Count ? FR(fonts[idx]) : "?(" + idx + ")";
							int si = idx > 4 ? idx - 1 : idx;
							std = idx == 4 ? "欠番(4)" : (si < fonts.Count ? FR(fonts[si]) : "?(" + idx + ")");
						}
						else
						{
							IFont f = c.CellStyle.GetFont(wb);
							std = raw = F(f.FontName, f.FontHeightInPoints, f.IsBold, f.IsItalic, f.Underline != FontUnderlineType.None);
						}
						w.WriteLine(sh.SheetName + "\t" + new CellReference(c).FormatAsString() + "\t" + v + "\t" + std + "\t" + raw);
					}
				}
			}
		}
		return 0;
	}
}
