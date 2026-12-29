// 担当 G5 が足した、UiDriver の命令。QaUiDriver.cs の写しの、命令を分ける switch とクラスの中に、それぞれ入れて使う。
// F033-ops・F034-ops が使う。

// --- switch に足す分 ---

			case "filedialog-over":
				// filedialog-over <パス> <Yes|No>   （上書きなどの確認が出るパスを入れて、確認に答える。結果に確認の文を出す。No のあとは保存の画面も取り消す）
				Split(arg, out a, out b);
				return AnswerFileDialogOver(a, b);

			case "filedialog-name":
				return FileDialogName();

// --- クラスに足す分 ---

	private static string FileDialogName()
	{
		IntPtr d = IntPtr.Zero;
		for (int i = 0; i < 150 && d == IntPtr.Zero; i++) { ThrowAsyncError(); d = FindDialog(); Thread.Sleep(100); }
		if (d == IntPtr.Zero) { throw new ScenarioException("ダイアログが出ませんでした。"); }
		Thread.Sleep(700);
		string s = "";
		EnumChildWindows(d, delegate (IntPtr h, IntPtr l)
		{
			if (ClassOf(h) == "Edit" && IsWindowVisible(h) == true)
			{
				StringBuilder sb = new StringBuilder(600);
				SendMessageSb(h, 0x000D, (IntPtr)600, sb);
				s += "[" + sb + "]";
			}
			return true;
		}, IntPtr.Zero);
		return CaptionOf(d) + " " + s;
	}

	[DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessageSb(IntPtr h, int m, IntPtr w, StringBuilder l);

	private static string AnswerFileDialogOver(string arg, string answer)
	{
		IntPtr first = IntPtr.Zero;
		for (int i = 0; i < 150 && first == IntPtr.Zero; i++) { ThrowAsyncError(); first = FindDialog(); Thread.Sleep(100); }
		if (first == IntPtr.Zero) { throw new ScenarioException("ダイアログが出ませんでした。"); }
		Thread.Sleep(500);
		IntPtr edit = IntPtr.Zero;
		EnumChildWindows(first, delegate (IntPtr h, IntPtr l)
		{
			if (edit == IntPtr.Zero && ClassOf(h) == "Edit" && IsWindowVisible(h) == true && ClassOf(GetParent(h)) == "ComboBox" && ClassOf(GetParent(GetParent(h))) != "ComboBoxEx32") { edit = h; }
			return true;
		}, IntPtr.Zero);
		if (edit == IntPtr.Zero) { throw new ScenarioException("ファイル名の入力欄が見つかりません。"); }
		SendMessage(edit, 0x000C, IntPtr.Zero, Path.GetFullPath(arg));
		Thread.Sleep(300);
		PostMessage(first, 0x0111, (IntPtr)1, IntPtr.Zero);
		IntPtr conf = IntPtr.Zero;
		uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
		for (int i = 0; i < 80 && conf == IntPtr.Zero; i++)
		{
			Thread.Sleep(100);
			EnumWindows(delegate (IntPtr h, IntPtr l)
			{
				uint pid; GetWindowThreadProcessId(h, out pid);
				if (pid == me && h != first && IsWindowVisible(h) == true && ClassOf(h) == "#32770") { conf = h; return false; }
				return true;
			}, IntPtr.Zero);
			if (conf == IntPtr.Zero && IsWindowVisible(first) == false) { throw new ScenarioException("確認が出ずに閉じました。"); }
		}
		if (conf == IntPtr.Zero) { throw new ScenarioException("確認が出ませんでした。"); }
		Thread.Sleep(400);
		string text = ""; IntPtr btn = IntPtr.Zero;
		EnumChildWindows(conf, delegate (IntPtr h, IntPtr l)
		{
			string c = ClassOf(h); string s = CaptionOf(h);
			if (s != "") { text += "<" + c + ":" + s + ">"; }
			if (c == "Button" && (s.Contains(answer == "Yes" ? "はい" : "いいえ") || s.Contains(answer) || (answer == "OK" && s.Contains("OK")))) { btn = h; }
			return true;
		}, IntPtr.Zero);
		string cap = CaptionOf(conf);
		if (btn != IntPtr.Zero) { PostMessage(btn, 0x00F5, IntPtr.Zero, IntPtr.Zero); }
		else { PostMessage(conf, 0x0111, (IntPtr)(answer == "Yes" ? 6 : answer == "No" ? 7 : 1), IntPtr.Zero); }
		Thread.Sleep(1000);
		if (answer != "Yes" && IsWindow(first) == true && IsWindowVisible(first) == true) { PostMessage(first, 0x0111, (IntPtr)2, IntPtr.Zero); }
		for (int i = 0; i < 100 && IsWindow(first) == true && IsWindowVisible(first) == true; i++) { Thread.Sleep(100); }
		if (IsWindow(first) == true && IsWindowVisible(first) == true) { throw new ScenarioException("保存の画面が閉じませんでした。確認: " + cap + " " + text); }
		return "確認: " + cap + " " + text;
	}
