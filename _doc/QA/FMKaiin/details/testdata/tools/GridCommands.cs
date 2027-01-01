// 担当 E3 が足した命令（2027-01-01-2 の回）。一覧（SDataGrid）の見出しのクリックでの並べ替えと、ホイールを確かめるためのもの。
//   grid-head <グリッド> <列>                    見出しの列のまん中へ、左ボタンの押す・離すのメッセージを送る（マウスは動かさない）。結果に並べ替えの列と向き
//   grid-order <グリッド> [<ファイル>]            表示の順（上から）に、表示の位置・行の番号・セルの文字を並べる。ファイルを書けば全行をタブ区切りで書く。結果には先頭の 12 行
//   expect-grid-order <グリッド> <列> <値|値|…>  表示の順の上から、その列のセルの文字が、並べた値と同じ
//   grid-click-pos <グリッド> <表示の位置> [<列>]  上から何番目（0 始まり）の行を、見える位置までスクロールしてから、セルのまん中をクリックする（メッセージ）
//   grid-current <グリッド>                      指している行の、行の番号・表示の位置・セルの文字
//   expect-grid-current <グリッド> <列> <文字>     指している行の、その列のセルの文字が同じ
//   wheel <欄> <量> [ctrl] [<回数> [<間隔のミリ秒>]]  欄へ WM_MOUSEWHEEL を送る。ctrl を書くと、その間だけ Ctrl を押した状態にする。間隔は、書かなければ 500
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static partial class UiDriver
{
	[DllImport("user32.dll", EntryPoint = "SendMessageW")] private static extern IntPtr GridSendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
	[DllImport("user32.dll", EntryPoint = "PostMessageW")] private static extern bool GridPostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
	[DllImport("user32.dll", EntryPoint = "GetKeyboardState")] private static extern bool GridGetKeyboardState(byte[] state);
	[DllImport("user32.dll", EntryPoint = "SetKeyboardState")] private static extern bool GridSetKeyboardState(byte[] state);

	private const BindingFlags GridAll = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static bool QaRunGrid(string cmd, string arg, out string note)
	{
		note = null;
		string a, b;
		Split(arg, out a, out b);
		switch (cmd)
		{
			case "grid-head": note = GridHead(a, int.Parse(b.Trim())); return true;
			case "grid-order": note = GridOrder(a, b.Trim()); return true;
			case "expect-grid-order":
				{
					string c, d;
					Split(b, out c, out d);
					note = GridExpectOrder(a, int.Parse(c.Trim()), d);
					return true;
				}
			case "grid-click-pos":
				{
					string c, d;
					Split(b, out c, out d);
					note = GridClickPos(a, int.Parse(c.Trim()), d.Trim().Length == 0 ? 0 : int.Parse(d.Trim()));
					return true;
				}
			case "grid-current": note = GridCurrent(a); return true;
			case "expect-grid-current":
				{
					string c, d;
					Split(b, out c, out d);
					note = GridExpectCurrent(a, int.Parse(c.Trim()), d.Trim());
					return true;
				}
			case "wheel": note = GridWheel(a, b); return true;
		}
		return false;
	}

	private static object GridCall(object target, string name, params object[] args)
	{
		foreach (MethodInfo m in target.GetType().GetMethods(GridAll))
		{
			if (m.Name == name && m.GetParameters().Length == args.Length)
			{
				ParameterInfo[] ps = m.GetParameters();
				bool ok = true;
				for (int i = 0; i < ps.Length; i++)
				{
					if (args[i] != null && ps[i].ParameterType != args[i].GetType()) { ok = false; }
				}
				if (ok) { return m.Invoke(target, args); }
			}
		}
		throw new ScenarioException("メソッドがありません: " + target.GetType().Name + "." + name);
	}

	private static object GridProp(object target, string name)
	{
		for (Type t = target.GetType(); t != null; t = t.BaseType)
		{
			PropertyInfo p = t.GetProperty(name, GridAll | BindingFlags.DeclaredOnly);
			if (p != null) { return p.GetValue(target, null); }
		}
		throw new ScenarioException("プロパティがありません: " + target.GetType().Name + "." + name);
	}

	private static void GridSetProp(object target, string name, object value)
	{
		for (Type t = target.GetType(); t != null; t = t.BaseType)
		{
			PropertyInfo p = t.GetProperty(name, GridAll | BindingFlags.DeclaredOnly);
			if (p != null) { p.SetValue(target, value, null); return; }
		}
		throw new ScenarioException("プロパティがありません: " + target.GetType().Name + "." + name);
	}

	private static string GridSortState(Control grid)
	{
		return "並べ替え: 列=" + GridProp(grid, "HeadingSortColumn") + " 向き=" + GridProp(grid, "HeadingSortDirection") + " 指す行=" + GridProp(grid, "Row");
	}

	private static void GridClick(Control ctl, Point client)
	{
		IntPtr pos = (IntPtr)((client.Y << 16) | (client.X & 0xFFFF));
		GridPostMessage(ctl.Handle, 0x0201 /* WM_LBUTTONDOWN */, (IntPtr)1, pos);
		GridPostMessage(ctl.Handle, 0x0202 /* WM_LBUTTONUP */, IntPtr.Zero, pos);
	}

	private static string GridHead(string name, int col)
	{
		Control grid = ControlOf(name);
		Rectangle r = Rectangle.Empty;
		Ui(Current(), delegate () { r = (Rectangle)GridCall(grid, "GetHeadingBounds", col); });
		if (r.IsEmpty) { throw new ScenarioException("見出しが見えていません: 列 " + col); }
		Ui(Current(), delegate () { GridClick(grid, new Point(r.X + r.Width / 2, r.Y + r.Height / 2)); });
		Thread.Sleep(400);
		string s = null;
		Ui(Current(), delegate () { Application.DoEvents(); s = GridSortState(grid); });
		return "見出し " + r + " → " + s;
	}

	private static List<string[]> GridRows(Control grid, int max)
	{
		List<string[]> rows = new List<string[]>();
		Ui(Current(), delegate ()
		{
			int count = (int)GridProp(grid, "RowCount");
			System.Collections.IList cols = (System.Collections.IList)GridProp(grid, "Columns");
			for (int pos = 0; pos < count && (max < 0 || pos < max); pos++)
			{
				int row = (int)GridCall(grid, "GetRowAtDisplayPosition", pos);
				string[] cells = new string[cols.Count + 2];
				cells[0] = pos.ToString();
				cells[1] = row.ToString();
				for (int c = 0; c < cols.Count; c++)
				{
					cells[c + 2] = Convert.ToString(GridCall(grid, "GetCellText", row, c));
				}
				rows.Add(cells);
			}
		});
		return rows;
	}

	private static string GridOrder(string name, string file)
	{
		Control grid = ControlOf(name);
		List<string[]> rows = GridRows(grid, -1);
		if (file.Length > 0)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
			using (StreamWriter w = new StreamWriter(file, false, new UTF8Encoding(false)))
			{
				foreach (string[] r in rows) { w.Write(string.Join("\t", r) + "\n"); }
			}
		}
		StringBuilder sb = new StringBuilder();
		string state = null;
		Ui(Current(), delegate () { state = GridSortState(grid); });
		sb.Append(state + " 行数=" + rows.Count);
		for (int i = 0; i < rows.Count && i < 12; i++)
		{
			sb.Append("\n    " + string.Join(" | ", rows[i]));
		}
		return sb.ToString();
	}

	private static string GridExpectOrder(string name, int col, string list)
	{
		Control grid = ControlOf(name);
		string[] want = list.Trim().Split('|');
		List<string[]> rows = GridRows(grid, want.Length);
		List<string> got = new List<string>();
		foreach (string[] r in rows) { got.Add(r[col + 2]); }
		string g = string.Join("|", got.ToArray());
		if (g != string.Join("|", want))
		{
			throw new ScenarioException("期待: " + string.Join("|", want) + " / 実際: " + g);
		}
		return g;
	}

	private static string GridClickPos(string name, int pos, int col)
	{
		Control grid = ControlOf(name);
		Rectangle r = Rectangle.Empty;
		int row = -1;
		Ui(Current(), delegate ()
		{
			row = (int)GridCall(grid, "GetRowAtDisplayPosition", pos);
			int visible = (int)GridProp(grid, "VisibleRows");
			int first = (int)GridProp(grid, "FirstDisplayPosition");
			if (pos < first || pos >= first + visible - 1)
			{
				GridSetProp(grid, "FirstDisplayPosition", Math.Max(0, pos - 1));
			}
			r = (Rectangle)GridCall(grid, "GetCellBounds", row, col);
		});
		if (r.IsEmpty || r.Height <= 0) { throw new ScenarioException("セルが見えていません: 位置 " + pos); }
		Ui(Current(), delegate () { grid.Focus(); GridClick(grid, new Point(r.X + r.Width / 2, r.Y + r.Height / 2)); });
		Thread.Sleep(400);
		return "位置 " + pos + " = 行 " + row + " → " + GridCurrent(name);
	}

	private static string GridCurrent(string name)
	{
		Control grid = ControlOf(name);
		string s = null;
		Ui(Current(), delegate ()
		{
			Application.DoEvents();
			int row = (int)GridProp(grid, "Row");
			int pos = row < 0 ? -1 : (int)GridCall(grid, "GetDisplayPosition", row);
			System.Collections.IList cols = (System.Collections.IList)GridProp(grid, "Columns");
			List<string> cells = new List<string>();
			for (int c = 0; c < cols.Count && row >= 0; c++) { cells.Add(Convert.ToString(GridCall(grid, "GetCellText", row, c))); }
			s = "行=" + row + " 表示の位置=" + pos + " 最初に見える位置=" + GridProp(grid, "FirstDisplayPosition") + " [" + string.Join(" | ", cells.ToArray()) + "]";
		});
		return s;
	}

	private static string GridExpectCurrent(string name, int col, string want)
	{
		Control grid = ControlOf(name);
		string got = null;
		Ui(Current(), delegate () { int row = (int)GridProp(grid, "Row"); got = row < 0 ? "" : Convert.ToString(GridCall(grid, "GetCellText", row, col)); });
		if (got != QaUnescape(want)) { throw new ScenarioException("期待: " + want + " / 実際: " + got + " （" + GridCurrent(name) + "）"); }
		return GridCurrent(name);
	}

	private static string GridWheel(string name, string rest)
	{
		string[] p = rest.Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		int delta = int.Parse(p[0]);
		int i = 1;
		bool ctrl = false;
		if (p.Length > i && p[i] == "ctrl") { ctrl = true; i++; }
		int times = p.Length > i ? int.Parse(p[i]) : 1;
		int gap = p.Length > i + 1 ? int.Parse(p[i + 1]) : 500;
		Control ctl = ControlOf(name);
		for (int n = 0; n < times; n++)
		{
			Ui(Current(), delegate ()
			{
				Point screen = ctl.PointToScreen(new Point(ctl.Width / 2, ctl.Height / 2));
				byte[] saved = new byte[256], state = new byte[256];
				GridGetKeyboardState(saved);
				Array.Copy(saved, state, 256);
				state[0x11] = state[0xA2] = (byte)(ctrl ? 0x80 : 0);
				GridSetKeyboardState(state);
				try
				{
					IntPtr w = (IntPtr)((delta << 16) | (ctrl ? 0x0008 : 0));
					IntPtr l = (IntPtr)((screen.Y << 16) | (screen.X & 0xFFFF));
					GridSendMessage(ctl.Handle, 0x020A /* WM_MOUSEWHEEL */, w, l);
				}
				finally
				{
					GridSetKeyboardState(saved);
				}
			});
			Thread.Sleep(gap);
		}
		return "量=" + delta + (ctrl ? " Ctrl" : "") + " 回数=" + times + " 間隔=" + gap;
	}
}
