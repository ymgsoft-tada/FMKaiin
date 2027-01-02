// 検査のドライバー（qa-common スキルの tools/winforms/driver）の拡張のうち、FMKaiin の画面やクラスの名前に頼る命令。
// ドライバーと一緒にコンパイルする（このフォルダーは、../qa.config.json の extensions に書いてある）。
// 起動・ログイン・終了・DB の開き方は FMKaiinApp.cs。どのアプリでも使える命令の説明は、ドライバーの README.md。拡張の約束は、ドライバーの Extension.cs と Api.cs の先頭。
//
// 命令:
//   preview-ready [秒]           プレビュー（FormReportPreview2）が、全ページの並びを作り終え、いまのページを画面に描き終え、前もって作る PDF（全ページ）を書き終えるまで待つ。
//                                秒は、書かなければ 120
//   preview-walk                 プレビューで、2 ページ目から最後まで「次のページ」を押し、ページごとに画面に描き終えるまで待つ
//   settings-save-fail <on|off>  アプリの設定（App.Properties.Settings。user.config に保存するもの）の保存を、このプロセスの中だけで失敗させる・元に戻す。
//                                保存の直前に起きる知らせ（ApplicationSettingsBase.SettingsSaving）に、例外を投げる受け口を付ける。
//                                user.config も、そのフォルダーも触らない（user.config は作業フォルダーの外にあるので、鍵や読み取り専用の仕掛けは使えない）。
//                                余白設定を保存できなかったときの知らせ（FormReportPreview2.btnSetting_Click、AppReportMargin.Save）を出すためのもの。
//                                アプリは失敗の理由をエラー ログに書くので、シナリオに「#errlog-ok 設定の保存を失敗させた」を書く
//   dump-sql <ファイル> <SQL>    SQL の結果を、アプリの DB の接続（App.AppGlobal.DB）で読んで、タブ区切りの UTF-8 で書き出す
using System;
using System.Collections;
using System.Configuration;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using static UiDriver.Qa;

/// <summary>
/// [作成者 CC]
/// 検査のドライバーの拡張。FMKaiin だけの命令（プレビューの描き終わりを待つ、設定の保存を失敗させる、SQL の結果を書き出す）。
/// </summary>
internal sealed class FMKaiinCommandsExtension : QaExtension
{
	// S 系の部品の拡張より先に聞かれるようにする
	public override int Priority
	{
		get { return 100; }
	}

	public override bool Command(string cmd, string arg, out string note)
	{
		string a, b;
		Split(arg, out a, out b);
		note = null;
		switch (cmd)
		{
			case "preview-ready": note = PreviewReady(arg.Length > 0 ? int.Parse(arg) : 120); return true;
			case "preview-walk": note = PreviewWalk(); return true;
			case "settings-save-fail":
				return SettingsSaveFail(cmd, arg, out note);
			case "dump-sql":
				// dump-sql <ファイル> <SQL>   SQL の結果を、タブ区切りの UTF-8 で書き出す
				DumpSql(a, b);
				return true;
		}
		return false;
	}

	private const BindingFlags PreviewAll = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static object PreviewField(object target, string name)
	{
		for (Type t = target.GetType(); t != null; t = t.BaseType)
		{
			FieldInfo f = t.GetField(name, PreviewAll | BindingFlags.DeclaredOnly);
			if (f != null) { return f.GetValue(target); }
		}
		throw new ScenarioException(target.GetType().Name + " に、フィールド " + name + " がありません。");
	}

	private static Form PreviewForm()
	{
		Form form = Current();
		if (form.GetType().Name != "FormReportPreview2") { throw new ScenarioException("操作の対象がプレビューではありません: " + form.GetType().Name); }
		return form;
	}

	/// <summary>
	/// 描き終わりを待つ。ページの並び（repInfo._pages）ができ、いまのページを画面に描き（ppc.Update で、残っている描き直しを済ませる）、
	/// 前もって作る PDF（repInfo._prepared。全ページを書く）が終わるまで。
	/// </summary>
	private static string PreviewReady(int seconds)
	{
		Form form = PreviewForm();
		Stopwatch sw = Stopwatch.StartNew();
		object info = Field(form, "repInfo");
		int pages = -1;
		long builtAt = -1, paintedAt = -1;
		string prep;
		while (true)
		{
			bool built = false;
			Ui(form, delegate ()
			{
				IList list = PreviewField(info, "_pages") as IList;
				if (list == null) { return; }
				built = true;
				pages = list.Count;
				Control ppc = (Control)Field(form, "ppc");
				ppc.Update();
			});
			if (built)
			{
				if (builtAt < 0) { builtAt = sw.ElapsedMilliseconds; paintedAt = builtAt; }
				object p = PreviewField(info, "_prepared");
				if (p == null)
				{
					prep = "前もって作る PDF は無い";
					break;
				}
				ManualResetEventSlim done = (ManualResetEventSlim)PreviewField(p, "_finished");
				if (done.IsSet)
				{
					prep = "前もって作る PDF（全ページ）を書き終えた" + (PreviewField(p, "_pdf") == null ? "（中身なし: 捨てたか、作れなかった）" : "");
					break;
				}
			}
			if (sw.Elapsed.TotalSeconds > seconds) { throw new ScenarioException(seconds + " 秒待っても、描き終わりませんでした（ページの並び " + (builtAt >= 0 ? "済み" : "まだ") + "）。"); }
			Thread.Sleep(50);
		}
		return "ページ " + pages + "、画面に描いた " + paintedAt + " ms、" + prep + " " + sw.ElapsedMilliseconds + " ms";
	}

	/// <summary>「次のページ」のボタンの処理を最後のページまで呼び、ページごとに画面へ描き終えるまで待つ。</summary>
	private static string PreviewWalk()
	{
		Form form = PreviewForm();
		object info = Field(form, "repInfo");
		MethodInfo next = FindMethod(form.GetType(), "btnPageNext_Click");
		int max = 0, shown = 0;
		long longest = 0;
		Stopwatch all = Stopwatch.StartNew();
		Ui(form, delegate () { max = (int)info.GetType().GetProperty("MaxPage").GetValue(info, null); });
		for (int i = 2; i <= max; i++)
		{
			Stopwatch one = Stopwatch.StartNew();
			int now = 0;
			Ui(form, delegate ()
			{
				next.Invoke(form, new object[] { null, EventArgs.Empty });
				((Control)Field(form, "ppc")).Update();
				now = (int)Field(form, "currentPage");
			});
			if (now != i) { throw new ScenarioException(i + " ページ目へ進めませんでした（いまのページ " + now + "）。"); }
			longest = Math.Max(longest, one.ElapsedMilliseconds);
			shown++;
		}
		return "全 " + max + " ページ。2 ページ目から " + shown + " ページを順に描いた。計 " + all.ElapsedMilliseconds + " ms、1 ページで最も長い " + longest + " ms";
	}

	private static SettingsSavingEventHandler _saveFail;

	private static bool SettingsSaveFail(string cmd, string arg, out string note)
	{
		note = null;
		if (cmd != "settings-save-fail")
		{
			return false;
		}
		ApplicationSettingsBase settings = null;
		foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
		{
			Type t = asm.GetType("App.Properties.Settings");
			if (t != null)
			{
				settings = (ApplicationSettingsBase)t.GetProperty("Default", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).GetValue(null, null);
				break;
			}
		}
		if (settings == null) { throw new ScenarioException("App.Properties.Settings が見つかりません。"); }
		string mode = arg.Trim();
		if (mode == "on")
		{
			if (_saveFail == null)
			{
				_saveFail = delegate (object sender, System.ComponentModel.CancelEventArgs e)
				{
					throw new System.IO.IOException("検査の道具が、設定の保存を失敗させた（settings-save-fail）");
				};
				settings.SettingsSaving += _saveFail;
			}
			note = "設定の保存は、これから失敗する";
			return true;
		}
		if (mode == "off")
		{
			if (_saveFail != null)
			{
				settings.SettingsSaving -= _saveFail;
				_saveFail = null;
			}
			note = "設定の保存を、元に戻した";
			return true;
		}
		throw new ScenarioException("settings-save-fail <on|off>");
	}

	private static void DumpSql(string file, string sql)
	{
		object db = null;
		foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
		{
			Type t = asm.GetType("App.AppGlobal");
			if (t != null) { db = t.GetProperty("DB", BindingFlags.Public | BindingFlags.Static).GetValue(null, null); break; }
		}
		if (db == null) { throw new ScenarioException("App.AppGlobal.DB が見つかりません。"); }
		System.Data.DataTable dt = (System.Data.DataTable)db.GetType().GetMethod("FillQuery", new Type[] { typeof(string) }).Invoke(db, new object[] { sql });
		StringBuilder sb = new StringBuilder(string.Join("\t", dt.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName).ToArray()) + "\n");
		foreach (System.Data.DataRow r in dt.Rows)
		{
			sb.Append(string.Join("\t", r.ItemArray.Select(v => v is DateTime ? ((DateTime)v).ToString("yyyy/MM/dd") : Convert.ToString(v)).ToArray())).Append("\n");
		}
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
		File.WriteAllText(Path.GetFullPath(file), sb.ToString(), new UTF8Encoding(false));
	}
}
