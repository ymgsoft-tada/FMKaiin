// 倍率の確かめ（担当 RA、K-22）で足した命令。QaCommands.cs の QaRun が順に呼ぶ（組み込みは add-qa-commands.js）。
//   layout <名前>   操作の対象の画面の大きさと、欄の配置の気になる所を、結果のフォルダーの <名前>.layout.tsv に書く
//                   はみ出し（親の見える範囲の外）、兄弟の重なり、文字が欄に入りきらない所、表の見出しが列に入りきらない所
//                   倍率 100% と 125% の結果を比べて、125% でだけ出る所を探すための道具。判定はしない
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

internal static partial class UiDriver
{
	private static bool QaRunRa(string cmd, string arg, out string note)
	{
		note = null;
		switch (cmd)
		{
			case "layout": note = RaLayout(arg); return true;
		}
		return false;
	}

	private static string RaLayout(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			throw new ScenarioException("layout には名前が要ります");
		}
		Form form = Current();
		StringBuilder sb = new StringBuilder();
		string head = null;
		int count = 0;
		Ui(form, delegate ()
		{
			float scale;
			using (Graphics g = form.CreateGraphics())
			{
				scale = g.DpiX / 96f;
			}
			Screen s = Screen.FromControl(form);
			head = "画面=" + form.GetType().Name + " dpi=" + (int)(scale * 96) + " Size=" + form.Width + "x" + form.Height
				+ " Client=" + form.ClientSize.Width + "x" + form.ClientSize.Height + " Min=" + form.MinimumSize.Width + "x" + form.MinimumSize.Height
				+ " State=" + form.WindowState + " 位置=" + form.Left + "," + form.Top
				+ " 画面の作業領域=" + s.WorkingArea.Width + "x" + s.WorkingArea.Height + "（全体 " + s.Bounds.Width + "x" + s.Bounds.Height + "）";
			sb.AppendLine("#\t" + head);
			RaWalk(form, form.Name.Length > 0 ? form.Name : form.GetType().Name, scale, sb, ref count);
		});
		File.WriteAllText(Path.Combine(_outDir, name + ".layout.tsv"), sb.ToString(), new UTF8Encoding(false));
		return head + " 気になる所=" + count;
	}

	private static string RaName(Control c)
	{
		return c.Name.Length > 0 ? c.Name : c.GetType().Name;
	}

	private static void RaWalk(Control parent, string path, float scale, StringBuilder sb, ref int count)
	{
		List<Control> vis = new List<Control>();
		foreach (Control c in parent.Controls)
		{
			if (c.Visible == true)
			{
				vis.Add(c);
			}
		}
		bool scrolls = parent is ScrollableControl && ((ScrollableControl)parent).AutoScroll == true;
		Rectangle area = parent.ClientRectangle;
		foreach (Control c in vis)
		{
			string p = path + "/" + RaName(c);
			// はみ出し
			if (scrolls == false && area.Width > 0 && area.Height > 0)
			{
				Rectangle b = c.Bounds;
				if (b.Right > area.Right + 1 || b.Bottom > area.Bottom + 1 || b.Left < area.Left - 1 || b.Top < area.Top - 1)
				{
					sb.AppendLine("clip\t" + p + "\t" + b + "\t親=" + area.Size);
					count++;
				}
			}
			// 文字が入りきらない
			RaText(c, p, scale, sb, ref count);
			// 表の見出し
			if (c.GetType().Name.StartsWith("SDataGrid"))
			{
				RaGrid(c, p, scale, sb, ref count);
				continue;
			}
			if (c.Controls.Count > 0)
			{
				RaWalk(c, p, scale, sb, ref count);
			}
		}
		// 兄弟の重なり
		for (int i = 0; i < vis.Count; i++)
		{
			for (int j = i + 1; j < vis.Count; j++)
			{
				Rectangle r = Rectangle.Intersect(vis[i].Bounds, vis[j].Bounds);
				if (r.Width > 2 && r.Height > 2)
				{
					sb.AppendLine("overlap\t" + path + "/" + RaName(vis[i]) + " × " + RaName(vis[j]) + "\t" + r.Size);
					count++;
				}
			}
		}
	}

	private static void RaText(Control c, string p, float scale, StringBuilder sb, ref int count)
	{
		string text = c.Text;
		if (c is TextBoxBase || c is ComboBox)
		{
			// 1 行の入力欄は、字の高さが欄に入るかだけを見る
			if (c is TextBoxBase && ((TextBoxBase)c).Multiline == false && c.Font.Height > c.ClientSize.Height + 1)
			{
				sb.AppendLine("text-h\t" + p + "\t字の高さ=" + c.Font.Height + " 欄=" + c.ClientSize.Height);
				count++;
			}
			return;
		}
		if (string.IsNullOrEmpty(text) || c.Controls.Count > 0 && !(c is ButtonBase) && !(c is Label))
		{
			return;
		}
		int pad;
		if (c is CheckBox || c is RadioButton)
		{
			pad = (int)Math.Round(18 * scale);
		}
		else if (c is ButtonBase)
		{
			pad = (int)Math.Round(6 * scale);
		}
		else if (c is Label)
		{
			pad = c.Padding.Horizontal;
			if (((Label)c).AutoSize == true)
			{
				return;
			}
		}
		else
		{
			return;
		}
		if (c is CheckBox && ((CheckBox)c).AutoSize == true || c is RadioButton && ((RadioButton)c).AutoSize == true)
		{
			return;
		}
		int width = c.ClientSize.Width - pad;
		if (width <= 0)
		{
			return;
		}
		TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;
		if (c is Label && ((Label)c).UseMnemonic == false || c is ButtonBase && ((ButtonBase)c).UseMnemonic == false)
		{
			flags |= TextFormatFlags.NoPrefix;
		}
		Size one = TextRenderer.MeasureText(text, c.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
		Size need = TextRenderer.MeasureText(text, c.Font, new Size(width, int.MaxValue), flags | TextFormatFlags.NoPadding);
		if (need.Height > c.ClientSize.Height - c.Padding.Vertical + 1 || need.Width > width + 1)
		{
			sb.AppendLine("text\t" + p + "\t「" + text.Replace("\r", "").Replace("\n", "\\n") + "」 要る=" + need + "（1 行なら " + one.Width + "） 欄=" + c.ClientSize + " 型=" + c.GetType().Name);
			count++;
		}
	}

	private static void RaGrid(Control grid, string p, float scale, StringBuilder sb, ref int count)
	{
		PropertyInfo cols = grid.GetType().GetProperty("Columns");
		if (cols == null)
		{
			return;
		}
		IEnumerable list = cols.GetValue(grid, null) as IEnumerable;
		if (list == null)
		{
			return;
		}
		int total = 0;
		StringBuilder line = new StringBuilder();
		foreach (object col in list)
		{
			Type t = col.GetType();
			bool visible = (bool)t.GetProperty("Visible").GetValue(col, null);
			if (visible == false)
			{
				continue;
			}
			string caption = Convert.ToString(t.GetProperty("Caption").GetValue(col, null));
			int w = (int)t.GetProperty("Width").GetValue(col, null);
			total += w;
			int px = w; // SDataGridColumn.Width は倍率を掛けた後の実際のピクセル（SGridDB が掛ける）
			int need = string.IsNullOrEmpty(caption) ? 0 : TextRenderer.MeasureText(caption.Replace("\n", " "), grid.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
			line.Append(caption.Replace("\n", "\\n") + ":" + w + " ");
			if (need > px)
			{
				sb.AppendLine("head\t" + p + "\t「" + caption.Replace("\n", "\\n") + "」 要る=" + need + " 列=" + px);
				count++;
			}
		}
		sb.AppendLine("grid\t" + p + "\t列の幅の合計=" + total + " 表=" + grid.ClientSize + "\t" + line.ToString().TrimEnd());
	}
}
