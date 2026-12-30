// 担当 FB が足した命令（2026-12-30-2 の回。「できなかった」の確かめ）。
//   snap-form <画面のクラス> <名前> [hold] [秒]
//     短い間しか出ない画面（進行状況の画面 FormBg_Progress など）を、出た時に撮る。出す操作の「前」に書く。
//     別のスレッドが 15 ミリ秒ごとに開いている画面を見て、そのクラスの画面が見えたら、配置（layout-check と同じ形の layout-<名前>.tsv）を書き出し、絵（<名前>.png）を撮る。
//     hold を書くと、撮り終えるまで、その画面が閉じるのを 1 回だけ止め、撮ってから閉じる（処理の結果は変えない。閉じるのが遅れるだけ）。
//     秒は、画面が出るのを待つ長さ。書かなければ 120
//   snap-form-result [秒]
//     snap-form が撮り終えるのを待って、結果（撮れたか、画面の大きさ、気になる所の数）を出す。撮れていなければ NG
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static partial class UiDriver
{
	private static Thread _fbSnapThread;
	private static string _fbSnapNote;
	private static bool _fbSnapDone;

	private static bool QaRunFbSnap(string cmd, string arg, out string note)
	{
		note = null;
		if (cmd == "snap-form-result")
		{
			int wait = 60;
			if (arg.Trim().Length > 0) { wait = int.Parse(arg.Trim()); }
			if (_fbSnapThread == null) { throw new ScenarioException("snap-form を先に書いてください。"); }
			_fbSnapThread.Join(wait * 1000);
			if (_fbSnapDone == false) { throw new ScenarioException("撮れていません: " + (_fbSnapNote ?? "画面がまだ出ていないか、撮っている途中")); }
			note = _fbSnapNote;
			return true;
		}
		if (cmd != "snap-form")
		{
			return false;
		}
		string[] p = arg.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		if (p.Length < 2) { throw new ScenarioException("snap-form <画面のクラス> <名前> [hold] [秒]"); }
		string cls = p[0];
		string name = p[1];
		bool hold = false;
		int seconds = 120;
		for (int i = 2; i < p.Length; i++)
		{
			if (p[i] == "hold") { hold = true; } else { seconds = int.Parse(p[i]); }
		}
		_fbSnapDone = false;
		_fbSnapNote = null;
		_fbSnapThread = new Thread(delegate () { FbSnapWatch(cls, name, hold, seconds); });
		_fbSnapThread.IsBackground = true;
		_fbSnapThread.Start();
		note = cls + " が出るのを見はじめた" + (hold ? "（撮り終えるまで、閉じるのを止める）" : "");
		return true;
	}

	private static void FbSnapWatch(string cls, string name, bool hold, int seconds)
	{
		DateTime end = DateTime.UtcNow.AddSeconds(seconds);
		Form found = null;
		while (found == null && DateTime.UtcNow < end)
		{
			try
			{
				foreach (Form f in Application.OpenForms)
				{
					if (f.GetType().Name == cls && f.IsHandleCreated && f.Visible) { found = f; break; }
				}
			}
			catch (Exception) { }
			if (found == null) { Thread.Sleep(15); }
		}
		if (found == null) { _fbSnapNote = cls + " は " + seconds + " 秒の間に出なかった"; return; }

		DateTime seen = DateTime.UtcNow;
		bool holding = hold;
		bool closeWanted = false;
		FormClosingEventHandler stop = delegate (object sender, FormClosingEventArgs e)
		{
			if (holding == true) { e.Cancel = true; closeWanted = true; }
		};
		if (hold == true) { found.FormClosing += stop; }
		try
		{
			List<string> rows = new List<string>();
			int[] counts = new int[5];
			string title = null;
			IAsyncResult ar = found.BeginInvoke((Action)delegate ()
			{
				float dpi;
				using (Graphics g = found.CreateGraphics()) { dpi = g.DpiX; }
				title = found.Text;
				rows.Add("FORM\t" + found.GetType().Name + "\tDPI=" + dpi + "\tBounds=" + found.Bounds + "\tClient=" + found.ClientSize
					+ "\tState=" + found.WindowState + "\tWorking=" + Screen.FromControl(found).WorkingArea);
				RbWalk(found, found.Name, rows, counts);
			});
			bool walked = ar.AsyncWaitHandle.WaitOne(5000);
			if (walked == true && rows.Count > 0)
			{
				File.WriteAllLines(Path.Combine(_outDir, "layout-" + name + ".tsv"), rows.ToArray(), new UTF8Encoding(false));
			}
			Capture(found, name);
			bool shot = File.Exists(Path.Combine(_outDir, name + ".png"));
			_fbSnapNote = (shot ? "撮れた" : "絵は撮れなかった") + "（題: " + title + "）"
				+ (rows.Count > 0 ? " " + rows[0].Replace('\t', ' ') + " CLIP=" + counts[0] + " OVER=" + counts[1] + " TEXT=" + counts[2] + " COL=" + counts[3] : " 配置は書き出せなかった")
				+ " 見つけてから " + (int)(DateTime.UtcNow - seen).TotalMilliseconds + " ミリ秒" + (closeWanted ? "（閉じるのを止めた）" : "");
			_fbSnapDone = shot && rows.Count > 0;
		}
		catch (Exception ex)
		{
			_fbSnapNote = "撮る途中で失敗: " + ex.GetType().Name + ": " + ex.Message;
		}
		finally
		{
			holding = false;
			if (hold == true)
			{
				try
				{
					found.FormClosing -= stop;
					if (closeWanted == true && found.IsDisposed == false) { found.BeginInvoke((Action)delegate () { found.Close(); }); }
				}
				catch (Exception) { }
			}
		}
	}
}
