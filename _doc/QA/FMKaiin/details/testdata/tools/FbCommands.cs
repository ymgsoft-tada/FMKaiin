// 担当 FB が足した命令（2026-12-30-2 の回。「できなかった」の確かめ）。
//   settings-save-fail <on|off>
//     アプリの設定（App.Properties.Settings。user.config に保存するもの）の保存を、このプロセスの中だけで失敗させる・元に戻す。
//     保存の直前に起きる知らせ（ApplicationSettingsBase.SettingsSaving）に、例外を投げる受け口を付ける。
//     user.config も、そのフォルダーも触らない（user.config は作業フォルダーの外にあるので、鍵や読み取り専用の仕掛けは使えない）。
//     余白設定を保存できなかったときの知らせ（FormReportPreview2.btnSetting_Click、AppReportMargin.Save）を出すためのもの。
//     アプリは失敗の理由をエラー ログに書くので、シナリオに「#errlog-ok 設定の保存を失敗させた」を書く
using System;
using System.Configuration;
using System.Reflection;

internal static partial class UiDriver
{
	private static SettingsSavingEventHandler _fbSaveFail;

	private static bool QaRunFb(string cmd, string arg, out string note)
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
			if (_fbSaveFail == null)
			{
				_fbSaveFail = delegate (object sender, System.ComponentModel.CancelEventArgs e)
				{
					throw new System.IO.IOException("検査の道具が、設定の保存を失敗させた（settings-save-fail）");
				};
				settings.SettingsSaving += _fbSaveFail;
			}
			note = "設定の保存は、これから失敗する";
			return true;
		}
		if (mode == "off")
		{
			if (_fbSaveFail != null)
			{
				settings.SettingsSaving -= _fbSaveFail;
				_fbSaveFail = null;
			}
			note = "設定の保存を、元に戻した";
			return true;
		}
		throw new ScenarioException("settings-save-fail <on|off>");
	}
}
