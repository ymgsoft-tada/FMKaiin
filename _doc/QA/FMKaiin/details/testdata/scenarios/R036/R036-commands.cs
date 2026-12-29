// FB・iFAX・総合振込の検査で足した命令（上書きの確認に答える、鍵をかける、表を TSV に書き出す、など）。
// 使い方: 検査用の UiDriver のコンパイルにこのファイルを足し、QaCommands.cs の QaRun の先頭で
//   if (G4Run(cmd, arg, out note)) { return true; }
// を呼ぶ。対象は検査の作業フォルダーの中だけ。
// G4 が足した命令。検査用の作業フォルダーの中だけで使う。
//   dialog-show                      保存のダイアログの題・ファイル名の初めの値・フォルダーを表示する（閉じない）
//   filedialog-ow <パス> <Yes|No>     保存のダイアログに答え、上書きの確認に答える。No のときは、保存のダイアログも取り消す
//   filedialog-try <パス>             答えた後に出た知らせの本文を表示し、すべて取り消す（OS が断る場所を見る）
//   lock <パス> / unlock             ファイルをつかむ / 放す
//   attr <パス> <ro|rw>              読み取り専用の印を付ける / 外す
//   put <パス> <文字>                 ファイルを作る
//   copy <元> <先>                   ファイルを写す
//   setting <名前>                    ユーザー設定の値を表示する
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static partial class UiDriver
{
	private static FileStream g4Lock;
	private static readonly System.Diagnostics.Stopwatch g4Watch = System.Diagnostics.Stopwatch.StartNew();
	private static void G4Icacls(string path, string arg)
	{
		System.Diagnostics.ProcessStartInfo i = new System.Diagnostics.ProcessStartInfo("icacls.exe", "\"" + path + "\" " + arg) { UseShellExecute = false, CreateNoWindow = true };
		using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(i)) { p.WaitForExit(); if (p.ExitCode != 0) { throw new ScenarioException("icacls " + p.ExitCode); } }
	}

	private static List<IntPtr> G4Dialogs()
	{
		List<IntPtr> list = new List<IntPtr>();
		uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
		EnumWindows(delegate (IntPtr h, IntPtr l)
		{
			uint pid; GetWindowThreadProcessId(h, out pid);
			if (pid == me && IsWindowVisible(h) && ClassOf(h) == "#32770") { list.Add(h); }
			return true;
		}, IntPtr.Zero);
		return list;
	}
	private static string G4Text(IntPtr h)
	{
		StringBuilder sb = new StringBuilder(2000);
		SendMessageG4(h, 0x000D, (IntPtr)2000, sb);
		return sb.ToString();
	}
	[DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessageG4(IntPtr h, int m, IntPtr w, StringBuilder l);

	private static string G4Dump(IntPtr dlg)
	{
		StringBuilder sb = new StringBuilder(CaptionOf(dlg) + ": ");
		EnumChildWindows(dlg, delegate (IntPtr h, IntPtr l)
		{
			if (IsWindowVisible(h)) { string t = G4Text(h).Replace("\r", " ").Replace("\n", " "); if (t.Length > 0) { sb.Append("[" + ClassOf(h) + " " + t + "]"); } }
			return true;
		}, IntPtr.Zero);
		return sb.ToString();
	}
	private static IntPtr G4WaitDialog()
	{
		for (int i = 0; i < 150; i++)
		{
			ThrowAsyncError();
			IntPtr d = FindDialog();
			if (d != IntPtr.Zero) { Thread.Sleep(700); return d; }
			Thread.Sleep(100);
		}
		throw new ScenarioException("ファイルのダイアログが出ませんでした。");
	}
	private static IntPtr G4Edit(IntPtr dialog)
	{
		IntPtr edit = IntPtr.Zero;
		EnumChildWindows(dialog, delegate (IntPtr h, IntPtr l)
		{
			if (ClassOf(h) == "Edit" && IsWindowVisible(h) && ClassOf(GetParent(h)) == "ComboBox" && ClassOf(GetParent(GetParent(h))) != "ComboBoxEx32" && edit == IntPtr.Zero) { edit = h; }
			return true;
		}, IntPtr.Zero);
		return edit;
	}

	private static string G4Save(string path, string answer)
	{
		IntPtr dlg = G4WaitDialog();
		IntPtr edit = G4Edit(dlg);
		if (edit == IntPtr.Zero) { throw new ScenarioException("ファイル名の入力欄が見つかりません"); }
		SendMessage(edit, 0x000C, IntPtr.Zero, Path.GetFullPath(path));
		Thread.Sleep(300);
		PostMessage(dlg, 0x0111, (IntPtr)1, IntPtr.Zero);
		IntPtr sub = IntPtr.Zero;
		for (int i = 0; i < 80 && sub == IntPtr.Zero; i++)
		{
			Thread.Sleep(100);
			sub = G4Dialogs().FirstOrDefault(h => h != dlg);
			if (!IsWindow(dlg)) { return "確認は出ずに閉じた"; }
		}
		if (sub == IntPtr.Zero) { throw new ScenarioException("確認が出ず、ダイアログも閉じません"); }
		Thread.Sleep(500);
		string text = G4Dump(sub);
		int id = answer == "Yes" ? 6 : answer == "No" ? 7 : 1;
		PostMessage(sub, 0x0400 + 102, (IntPtr)id, IntPtr.Zero);   // TDM_CLICK_BUTTON
		Thread.Sleep(700);
		if (IsWindow(sub) && IsWindowVisible(sub)) { PostMessage(sub, 0x0111, (IntPtr)id, IntPtr.Zero); Thread.Sleep(700); }
		if (IsWindow(sub) && IsWindowVisible(sub)) { PostMessage(sub, 0x0010, IntPtr.Zero, IntPtr.Zero); Thread.Sleep(700); text += " （×で閉じた）"; }
		if (answer != "Yes")
		{
			text += " → 保存の画面は" + (IsWindow(dlg) && IsWindowVisible(dlg) ? "残る" : "閉じた");
			PostMessage(dlg, 0x0111, (IntPtr)2, IntPtr.Zero);
		}
		for (int i = 0; i < 60; i++) { if (!IsWindow(dlg) || !IsWindowVisible(dlg)) { Thread.Sleep(300); return text; } Thread.Sleep(100); }
		throw new ScenarioException("保存の画面が閉じません: " + text);
	}

	private static bool G4Run(string cmd, string arg, out string note)
	{
		string a, b; Split(arg, out a, out b); note = null;
		switch (cmd)
		{
			case "dialog-show":
				{
					IntPtr d = G4WaitDialog();
					note = "題「" + CaptionOf(d) + "」 名前「" + G4Text(G4Edit(d)) + "」 " + G4Dump(d);
					if (note.Length > 900) { note = note.Substring(0, 900); }
					return true;
				}
			case "filedialog-ow": note = G4Save(a, b); return true;
			case "filedialog-try": note = G4Save(a, "OK"); return true;
			case "lock": g4Lock = new FileStream(Path.GetFullPath(a), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); return true;
			case "lock-read": g4Lock = new FileStream(Path.GetFullPath(a), FileMode.Open, FileAccess.Read, FileShare.Read); return true;
			case "unlock": g4Lock.Dispose(); g4Lock = null; return true;
			case "attr": File.SetAttributes(Path.GetFullPath(a), b == "ro" ? FileAttributes.ReadOnly : FileAttributes.Normal); return true;
			case "put": Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(a))); File.WriteAllText(Path.GetFullPath(a), b); return true;
			case "copy": File.Copy(Path.GetFullPath(a), Path.GetFullPath(b), true); return true;
			case "file-info": { FileInfo f = new FileInfo(Path.GetFullPath(a)); note = f.Exists ? f.Length + " バイト" : "無い"; return true; }
			case "tick": note = g4Watch.ElapsedMilliseconds + "ms"; g4Watch.Restart(); return true;
			case "deny": G4Icacls(Path.GetFullPath(a), "/deny \"" + Environment.UserName + ":(OI)(CI)(WD,AD)\""); return true;
			case "allow": G4Icacls(Path.GetFullPath(a), "/remove:d \"" + Environment.UserName + "\""); return true;
			case "probe":
				{
					// probe <キー>   キーを押して、起きたことを表示する。保存のダイアログは取り消し、メッセージは OK で閉じる
					Form before = Current();
					QaKeys(a, 1, 300);
					for (int i = 0; i < 25; i++)
					{
						Thread.Sleep(100);
						IntPtr d = FindDialog();
						if (d != IntPtr.Zero)
						{
							Thread.Sleep(700);
							note = "保存の画面が出た（名前「" + G4Text(G4Edit(d)) + "」）";
							Run("filedialog", "cancel");
							return true;
						}
						if (Top().GetType().Name == "SMsgBox") { note = "知らせ「" + MsgBoxText(Top()) + "」"; Run("msgbox", "OK"); return true; }
					}
					note = "保存の画面は出ない。" + QaToolTip() + " フォーカス: " + QaFocus() + " 画面: " + Top().GetType().Name;
					return true;
				}
			case "culture": note = Thread.CurrentThread.CurrentCulture.Name + " / " + DateTime.Now.ToString(); return true;
			case "dump-sql":
				{
					// dump-sql <ファイル> <SQL>
					DataTableG4(a, b); return true;
				}
		}
		return false;
	}
	private static void DataTableG4(string file, string sql)
	{
		object db = null;
		foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
		{
			Type t = asm.GetType("App.AppGlobal");
			if (t != null) { db = t.GetProperty("DB", BindingFlags.Public | BindingFlags.Static).GetValue(null, null); break; }
		}
		System.Data.DataTable dt = (System.Data.DataTable)db.GetType().GetMethod("FillQuery", new Type[] { typeof(string) }).Invoke(db, new object[] { sql });
		StringBuilder sb = new StringBuilder(string.Join("\t", dt.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName).ToArray()) + "\n");
		foreach (System.Data.DataRow r in dt.Rows) { sb.Append(string.Join("\t", r.ItemArray.Select(v => v is DateTime ? ((DateTime)v).ToString("yyyy/MM/dd") : Convert.ToString(v)).ToArray())).Append("\n"); }
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
		File.WriteAllText(Path.GetFullPath(file), sb.ToString(), new UTF8Encoding(false));
	}
}
