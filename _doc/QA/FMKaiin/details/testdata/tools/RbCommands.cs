// 倍率 125% の確かめ（担当 RB）で足した命令。QaCommands.cs の QaRun が順に呼ぶ（組み込みは add-qa-commands.js）。
//   layout-check <名前>   操作の対象の画面の、見えている欄の配置を調べて、<結果のフォルダー>/layout-<名前>.tsv に書く。
//                        行の種類: FORM（画面の大きさ・DPI・作業領域）、CLIP（親の表示域からはみ出す）、OVER（兄弟の欄と重なる）、
//                        TEXT（字が欄の幅や高さに入らない見込み。TextRenderer で測る）、COL（表の列の見出しが列の幅に入らない見込み）。
//                        判定はしない。100% と 125% の結果を並べて、125% で増えた行だけを画像で確かめる。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

internal static partial class UiDriver
{
	private static bool QaRunRb(string cmd, string arg, out string note)
	{
		note = null;
		switch (cmd)
		{
			case "layout-check": note = RbLayoutCheck(arg); return true;
		}
		return false;
	}

	private static string RbLayoutCheck(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			throw new ScenarioException("layout-check の名前がありません");
		}
		Form form = Current();
		List<string> rows = new List<string>();
		int[] counts = new int[5];
		Ui(form, delegate ()
		{
			float dpi;
			using (Graphics g = form.CreateGraphics()) { dpi = g.DpiX; }
			Rectangle wa = Screen.FromControl(form).WorkingArea;
			Rectangle sb = Screen.FromControl(form).Bounds;
			rows.Add("FORM\t" + form.GetType().Name + "\tDPI=" + dpi + "\tBounds=" + form.Bounds + "\tClient=" + form.ClientSize
				+ "\tState=" + form.WindowState + "\tMin=" + form.MinimumSize + "\tScreen=" + sb + "\tWorking=" + wa
				+ "\tFits1920x1080=" + (form.Width <= 1920 && form.Height <= 1080) + "\tFits1920x1032=" + (form.Width <= 1920 && form.Height <= 1032));
			RbWalk(form, form.Name, rows, counts);
		});
		string path = Path.Combine(_outDir, "layout-" + name + ".tsv");
		File.WriteAllLines(path, rows.ToArray(), new UTF8Encoding(false));
		return rows[0].Replace('\t', ' ') + " CLIP=" + counts[0] + " OVER=" + counts[1] + " TEXT=" + counts[2] + " COL=" + counts[3];
	}

	private static void RbWalk(Control parent, string path, List<string> rows, int[] counts)
	{
		List<Control> kids = new List<Control>();
		foreach (Control c in parent.Controls)
		{
			if (c.Visible && c.Width > 0 && c.Height > 0 && c.Name != "pnlMask")
			{
				kids.Add(c);
			}
		}
		bool scroll = (parent is ScrollableControl) && ((ScrollableControl)parent).AutoScroll;
		Rectangle client = parent.ClientRectangle;
		if (parent is TabPage == false && parent is GroupBox)
		{
			client = parent.DisplayRectangle;
		}
		for (int i = 0; i < kids.Count; i++)
		{
			Control c = kids[i];
			string p = path + "/" + (string.IsNullOrEmpty(c.Name) ? c.GetType().Name : c.Name);
			if (!scroll && !client.Contains(c.Bounds))
			{
				Rectangle inter = Rectangle.Intersect(client, c.Bounds);
				rows.Add("CLIP\t" + p + "\t" + c.GetType().Name + "\tBounds=" + c.Bounds + "\tParentClient=" + client + "\tVisiblePart=" + inter.Size);
				counts[0]++;
			}
			for (int j = i + 1; j < kids.Count; j++)
			{
				Control d = kids[j];
				Rectangle r = Rectangle.Intersect(c.Bounds, d.Bounds);
				if (r.Width > 0 && r.Height > 0)
				{
					rows.Add("OVER\t" + p + "\t" + (string.IsNullOrEmpty(d.Name) ? d.GetType().Name : d.Name) + "\t" + c.Bounds + "\t" + d.Bounds + "\tInter=" + r);
					counts[1]++;
				}
			}
			RbText(c, p, rows, counts);
			RbGrid(c, p, rows, counts);
			if (c.Controls.Count > 0 && !(c is TextBoxBase) && !(c is ComboBox))
			{
				RbWalk(c, p, rows, counts);
			}
		}
	}

	private static void RbText(Control c, string p, List<string> rows, int[] counts)
	{
		string text = null;
		try { text = c.Text; } catch { }
		if (string.IsNullOrEmpty(text) || c.Controls.Count > 0 && !(c is TextBoxBase))
		{
			return;
		}
		if (c is Form || c is GroupBox || c is TabControl || c is ListControl && !(c is ComboBox))
		{
			return;
		}
		int avail = c.ClientSize.Width;
		int availH = c.ClientSize.Height;
		string kind = "label";
		if (c is CheckBox || c is RadioButton) { avail -= (int)(18 * c.DeviceDpiOrDefault() / 96f); kind = "check"; }
		else if (c is ButtonBase) { avail -= 6; kind = "button"; }
		else if (c is TextBoxBase) { avail -= 4; kind = "edit"; }
		else if (c is ComboBox) { avail -= SystemInformation.VerticalScrollBarWidth + 4; kind = "combo"; }
		bool multi = c is TextBoxBase && ((TextBoxBase)c).Multiline;
		Size one = TextRenderer.MeasureText(text, c.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding);
		bool wrap = text.Contains("\n") || multi || kind == "label" || kind == "button";
		Size wrapped = TextRenderer.MeasureText(text, c.Font, new Size(Math.Max(avail, 1), int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
		bool bad;
		if (kind == "edit" && multi) bad = false;
		else if (kind == "edit" || kind == "combo") bad = one.Width > avail || one.Height > availH;
		else if (wrap) bad = wrapped.Height > availH || wrapped.Width > avail + 1;
		else bad = one.Width > avail || one.Height > availH;
		if (bad)
		{
			string shrink = "";
			PropertyInfo sp = c.GetType().GetProperty("ShrinkTextToFit");
			if (sp != null) { try { shrink = "\tShrink=" + sp.GetValue(c, null); } catch { } }
			string t = text.Replace("\r", "").Replace("\n", "\\n");
			if (t.Length > 40) t = t.Substring(0, 40) + "…";
			rows.Add("TEXT\t" + p + "\t" + c.GetType().Name + "\t" + kind + "\tSize=" + c.ClientSize + "\tOne=" + one + "\tWrapped=" + wrapped + "\tFont=" + c.Font.Name + " " + c.Font.SizeInPoints + shrink + "\t「" + t + "」");
			counts[2]++;
		}
	}

	private static int DeviceDpiOrDefault(this Control c)
	{
		using (Graphics g = c.CreateGraphics()) { return (int)g.DpiX; }
	}

	private static void RbGrid(Control c, string p, List<string> rows, int[] counts)
	{
		PropertyInfo colsProp = c.GetType().GetProperty("Columns");
		if (colsProp == null || c is ListView)
		{
			return;
		}
		object cols = null;
		try { cols = colsProp.GetValue(c, null); } catch { return; }
		System.Collections.IEnumerable list = cols as System.Collections.IEnumerable;
		if (list == null)
		{
			return;
		}
		Font hf = c.Font;
		PropertyInfo hfp = c.GetType().GetProperty("HeadingFont");
		if (hfp != null) { try { Font f = hfp.GetValue(c, null) as Font; if (f != null) hf = f; } catch { } }
		int total = 0;
		int n = 0;
		foreach (object col in list)
		{
			Type t = col.GetType();
			PropertyInfo cap = t.GetProperty("Caption") ?? t.GetProperty("HeaderText");
			PropertyInfo w = t.GetProperty("Width");
			PropertyInfo vis = t.GetProperty("Visible");
			if (cap == null || w == null) continue;
			if (vis != null && !(bool)vis.GetValue(col, null)) continue;
			string caption = Convert.ToString(cap.GetValue(col, null));
			int width = Convert.ToInt32(w.GetValue(col, null));
			total += width;
			n++;
			if (string.IsNullOrEmpty(caption) || width <= 0) continue;
			int longest = 0;
			foreach (string line in caption.Replace("\r", "").Split('\n'))
			{
				longest = Math.Max(longest, TextRenderer.MeasureText(line, hf, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width);
			}
			if (longest > width - 2)
			{
				rows.Add("COL\t" + p + "\t" + caption.Replace("\r", "").Replace("\n", "\\n") + "\tWidth=" + width + "\tCaptionWidth=" + longest + "\tFont=" + hf.Name + " " + hf.SizeInPoints);
				counts[3]++;
			}
		}
		rows.Add("GRID\t" + p + "\t" + c.GetType().Name + "\tColumns=" + n + "\tTotalWidth=" + total + "\tClient=" + c.ClientSize);
	}
}
