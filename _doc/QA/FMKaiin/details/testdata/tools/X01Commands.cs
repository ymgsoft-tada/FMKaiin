// X01（1.0.1 と 1.1.0 の比べ）で足した命令。QaCommands.cs の QaRun が順に呼ぶ（組み込みは add-qa-commands.js）。
//   dump-form <ファイル>      いまの画面の欄・表の列・キーの初めの状態を、1 行 1 項目で書き出す
//   reg-on <hive ファイル> / reg-off   HKLM を、このプロセスの中だけ、専用のファイルのハイブへ向ける（PC のレジストリは変えない）
//   reg-set <名前> <数>       向けた先の YMG soft\FMKaiin に数を書く
//   reg-show                  向けた先の値を並べる
//   try <命令>                失敗しても続ける（結果に NG の理由を残す）
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

internal static partial class UiDriver
{
	[DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
	private static extern int RegLoadAppKeyW(string file, out IntPtr key, int access, int options, int reserved);
	[DllImport("advapi32.dll")]
	private static extern int RegOverridePredefKey(IntPtr key, IntPtr newKey);
	private static IntPtr _x01Hive = IntPtr.Zero;
	/// <summary>reg-on で HKLM を向け替えている間だけ true。reg-set・reg-show は、この間だけ使える（PC の HKLM に書かないため）。</summary>
	private static bool _x01On;
	private static readonly IntPtr X01Hklm = new IntPtr(unchecked((int)0x80000002));

	private static readonly string[] X01Props = { "Text", "Enabled", "Visible", "ReadOnly", "MaxLength", "MaxValue", "MinValue", "Value", "SelectedIndex", "SelectedValue", "Checked", "TabStop", "TabIndex", "DisplayFormat", "DateFormat", "Format", "DecimalDigits", "AllowNull", "AllowMinus", "ImeMode", "MaxDate", "MinDate", "InputChars", "CharTypes", "Multiline", "Bounds" };

	private static bool X01Run(string cmd, string arg, out string note)
	{
		note = null;
		switch (cmd)
		{
			case "dump-form": note = X01DumpForm(arg); return true;
			case "try":
				{
					string a, b;
					Split(arg, out a, out b);
					try { note = "OK " + Run(a, b); ThrowAsyncError(); }
					catch (Exception ex) { note = "FAIL " + Unwrap(ex).Message; }
					return true;
				}
			case "reg-on":
				{
					if (_x01Hive == IntPtr.Zero)
					{
						int rc = RegLoadAppKeyW(Path.GetFullPath(arg), out _x01Hive, 0xF003F, 1, 0);
						if (rc != 0) { throw new ScenarioException("RegLoadAppKey " + rc); }
					}
					int r2 = RegOverridePredefKey(X01Hklm, _x01Hive);
					if (r2 != 0) { throw new ScenarioException("RegOverridePredefKey " + r2); }
					_x01On = true;
					return true;
				}
			case "reg-off": RegOverridePredefKey(X01Hklm, IntPtr.Zero); _x01On = false; return true;
			case "reg-set":
				{
					X01RequireOn(cmd);
					string a, b;
					Split(arg, out a, out b);
					using (RegistryKey k = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\YMG soft\FMKaiin")) { k.SetValue(a, int.Parse(b)); }
					return true;
				}
			case "reg-show":
				X01RequireOn(cmd);
				using (RegistryKey k = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\YMG soft\FMKaiin"))
				{
					foreach (string n in k.GetValueNames()) { note += n + "=" + k.GetValue(n) + " "; }
				}
				return true;
		}
		return false;
	}

	private static void X01RequireOn(string cmd)
	{
		if (_x01On == false) { throw new ScenarioException(cmd + " は、reg-on と reg-off の間でだけ使えます（PC のレジストリに書かないため）。"); }
	}

	private static string X01Text(object v)
	{
		if (v == null) { return "<null>"; }
		if (v is IFormattable) { v = ((IFormattable)v).ToString(null, CultureInfo.InvariantCulture); }
		string s = v.ToString();
		return s.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
	}

	private static string X01DumpForm(string file)
	{
		Form form = Current();
		SortedDictionary<string, string> lines = new SortedDictionary<string, string>(StringComparer.Ordinal);
		Ui(form, delegate ()
		{
			lines["(form).Text"] = form.Text;
			lines["(form).ClientSize"] = form.ClientSize.ToString();
			for (Type type = form.GetType(); type != null && type != typeof(Form); type = type.BaseType)
			{
				foreach (FieldInfo f in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
				{
					object v = f.GetValue(form);
					Control c = v as Control;
					if (c != null)
					{
						lines[f.Name] = c.GetType().Name;
						foreach (string p in X01Props)
						{
							try
							{
								PropertyInfo pi = null;
								for (Type t = c.GetType(); t != null && pi == null; t = t.BaseType)
								{
									pi = t.GetProperty(p, BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
								}
								if (pi != null && pi.GetIndexParameters().Length == 0) { lines[f.Name + "." + p] = X01Text(pi.GetValue(c, null)); }
							}
							catch (Exception ex) { lines[f.Name + "." + p] = "(例外) " + Unwrap(ex).GetType().Name; }
						}
						continue;
					}
					if (v != null && v.GetType().Name == "SGridDB")
					{
						try
						{
							int i = 0;
							foreach (object col in (IEnumerable)FindProperty(v.GetType(), "Columns").GetValue(v, null))
							{
								StringBuilder sb = new StringBuilder(col.GetType().Name);
								foreach (string p in new string[] { "FieldName", "DataField", "Caption", "Title", "Width", "Align", "Format", "NumberFormat", "Visible" })
								{
									PropertyInfo pi = col.GetType().GetProperty(p);
									if (pi != null) { sb.Append(" " + p + "=" + X01Text(pi.GetValue(col, null))); }
								}
								lines[f.Name + ".col" + i.ToString("00")] = sb.ToString();
								i++;
							}
						}
						catch (Exception ex) { lines[f.Name + ".cols"] = Unwrap(ex).Message; }
					}
				}
			}
		});
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
		using (StreamWriter w = new StreamWriter(file, false, new UTF8Encoding(false)))
		{
			foreach (KeyValuePair<string, string> kv in lines) { w.Write(kv.Key + "\t" + kv.Value + "\n"); }
		}
		return "項目: " + lines.Count;
	}
}
