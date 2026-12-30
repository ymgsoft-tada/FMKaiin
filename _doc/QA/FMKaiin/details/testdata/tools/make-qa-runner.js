// QA 用の実行スクリプトとドライバーを、Test/run-ui.sh と Test/UiDriver/UiDriver.cs の写しから作る（製品と Test のファイルは変えない）。
//
// 使い方:
//   node make-qa-runner.js <検査する版を取り出したツリー>
//     <ツリー>/Test/qa-run-ui.sh と <ツリー>/Test/UiDriver/QaUiDriver.cs ができる。使い方は run-ui.sh と同じ。
//
// 元との違い:
//   1. 二重起動を防ぐ鍵（Program の _mutex）を、プロセスごとに別のものにする。別々の UITEST_WORK で、並べて実行できる
//      （二重起動の防止そのものの検査は、Test/startup-test.ps1 で行う）
//   2. 環境変数 QA_SCENARIOS で、シナリオのフォルダーを指定できる
//   3. 「#db 名前」に demo・copy・dummy 以外を書くと、環境変数 QA_DB_DIR のフォルダーの <名前>.db を写して使う
//   4. 「#db copy」（開発用の実データ）は使えない
//   5. QaHidden.cs で、利用者に見えないデスクトップの中で動かす。見えるデスクトップで直接動かしたときは、アプリを起動せずに止まる
//   6. ドライバーのプロセスの中だけ、音を鳴らす API を無効にする（Windows の音の設定は変えない）
//   7. この PC 全体で同時に 2 本まで（環境変数 QA_LANES で変えられる）。何人で呼んでも、空くまで待つ。優先度と CPU の数も抑える
//   8. 出力の検査（check.py）は、中で Excel を起動するので、同時に 1 つだけ
//   9. 画像は、dwm.exe に描かせずに撮る（題の帯は Windows の古い形の絵になる）。環境変数 QA_CAPTURE_DWM=1 で、もとの撮り方に戻せる
//  10. シナリオごとの時間を、<UITEST_WORK>/qa-times.tsv に 1 行ずつ書き足す（環境変数 QA_TIMES で、別のファイルにできる）。
//      列は、終わった時刻・シナリオ・結果（合格・失敗・流せず）と、秒で、全体・枠待ち・用意・操作・照らし。
//      枠待ち（同時に流す数の空きを待った時間）と、用意に入るドライバーのコンパイルは、1 回の呼び出しの初めのシナリオにだけ付く
//  11. 環境変数 QA_ROOT で、検査する版のツリーの場所を指定できる。命令を足した Test の写しを、ツリーの外に置いて流せる
//      （写しの隣にツリーを見せるために、リンク（ジャンクションなど）を作らなくて済むようにする）
//      環境変数 QA_SRC で、流すビルドのフォルダーも指定できる（前の版のビルドを、今の版の道具で流して比べるとき）
//  12. 作業フォルダーの中にリンク（ジャンクション・シンボリックリンク）があるシナリオは、作業フォルダーを消さずに止める
//      （消す道具によっては、リンクの先まで消える）。作業フォルダーを消す道具は qa-clean.js
// 写しを直す先の行が見つからないときは、止まる。
const fs = require('fs');
const path = require('path');

const root = process.argv[2];
if (!root) { console.error('使い方: node make-qa-runner.js <ツリー>'); process.exit(2); }

function patch(text, from, to, all) {
  if (!text.includes(from)) { console.error('直す先の行が見つかりません: ' + from); process.exit(1); }
  return all ? text.split(from).join(to) : text.replace(from, () => to);
}

let cs = fs.readFileSync(path.join(root, 'Test/UiDriver/UiDriver.cs'), 'utf8');
const nl = cs.includes('\r\n') ? '\r\n' : '\n';
cs = cs.split('\r\n').join('\n');
// 見えるデスクトップでは動かさない。音は、アプリを読み込む前に止める
cs = patch(cs, '\t\tstring here = Directory.GetCurrentDirectory();\n', '\t\tif (QaPrepare() == false)\n\t\t{\n\t\t\treturn 2;\n\t\t}\n\n\t\tstring here = Directory.GetCurrentDirectory();\n');
cs = patch(cs, '\t[STAThread]\n\tprivate static int Main(string[] args)\n', `	[DllImport("user32.dll")]
	private static extern IntPtr GetThreadDesktop(int threadId);
	[DllImport("kernel32.dll")]
	private static extern int GetCurrentThreadId();
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern bool GetUserObjectInformationW(IntPtr h, int index, StringBuilder info, int length, out int needed);
	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr LoadLibraryW(string name);
	[DllImport("kernel32.dll", CharSet = CharSet.Ansi)]
	private static extern IntPtr GetProcAddress(IntPtr module, string name);
	[DllImport("kernel32.dll")]
	private static extern bool VirtualProtect(IntPtr address, IntPtr size, uint protect, out uint old);

	/// <summary>QA: 見えないデスクトップにいることを確かめ、このプロセスの音を止める。</summary>
	private static bool QaPrepare()
	{
		StringBuilder name = new StringBuilder(256);
		int needed;
		if (GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()), 2, name, 512, out needed) == false
			|| name.ToString().StartsWith("FMKaiinQa_", StringComparison.Ordinal) == false)
		{
			Console.WriteLine("NG 0 (QA) : 見えないデスクトップではないので、動かしません（" + name + "）。QaHidden.exe から実行してください。");
			return false;
		}

		// 32 ビットの stdcall の関数を、成功（1）を返すだけの命令に替える。数は引数のバイト数
		bool ok = QaMute("user32.dll", "MessageBeep", 4);
		QaMute("win32u.dll", "NtUserMessageBeep", 4);
		ok &= QaMute("kernel32.dll", "Beep", 8);
		ok &= QaMute("winmm.dll", "PlaySoundW", 12);
		ok &= QaMute("winmm.dll", "PlaySoundA", 12);
		ok &= QaMute("winmm.dll", "sndPlaySoundW", 8);
		ok &= QaMute("winmm.dll", "sndPlaySoundA", 8);
		if (ok == false)
		{
			Console.WriteLine("NG 0 (QA) : 音を止められなかったので、動かしません。");
			return false;
		}
		if (QaPrivateMutex() == false)
		{
			Console.WriteLine("NG 0 (QA) : 二重起動を防ぐ鍵を分けられなかったので、動かしません。");
			return false;
		}
		return true;
	}

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate IntPtr QaCreateMutex(IntPtr attributes, int owner, IntPtr name);
	[DllImport("kernel32.dll", SetLastError = true)]
	private static extern IntPtr CreateMutexExW(IntPtr attributes, IntPtr name, uint flags, uint access);
	private static readonly QaCreateMutex _qaCreateMutex = QaMutex;

	/// <summary>QA: 名前の付いた鍵を、名前の無いもの（このプロセスだけのもの）にする。アプリを並べて起動できるようにするため。</summary>
	private static IntPtr QaMutex(IntPtr attributes, int owner, IntPtr name)
	{
		string text = name == IntPtr.Zero ? "" : Marshal.PtrToStringUni(name);
		return CreateMutexExW(attributes, text.IndexOf((char)92) < 0 ? IntPtr.Zero : name, owner != 0 ? 1u : 0u, 0x1F0001);
	}

	private static bool QaPrivateMutex()
	{
		// CreateMutexW の先頭を、QaMutex へ飛ぶ命令に替える
		IntPtr p = GetProcAddress(LoadLibraryW("kernel32.dll"), "CreateMutexW");
		uint old;
		if (IntPtr.Size != 4 || p == IntPtr.Zero || VirtualProtect(p, (IntPtr)5, 0x40, out old) == false)
		{
			return false;
		}
		Marshal.WriteByte(p, 0xE9);
		Marshal.WriteInt32(p, 1, Marshal.GetFunctionPointerForDelegate(_qaCreateMutex).ToInt32() - p.ToInt32() - 5);
		return VirtualProtect(p, (IntPtr)5, old, out old);
	}

	private static bool QaMute(string dll, string function, byte argumentBytes)
	{
		IntPtr p = GetProcAddress(LoadLibraryW(dll), function);
		uint old;
		if (IntPtr.Size != 4 || p == IntPtr.Zero || VirtualProtect(p, (IntPtr)8, 0x40, out old) == false)
		{
			return false;
		}
		Marshal.Copy(new byte[] { 0xB8, 1, 0, 0, 0, 0xC2, argumentBytes, 0 }, 0, p, 8);
		return VirtualProtect(p, (IntPtr)8, old, out old);
	}

	[STAThread]
	private static int Main(string[] args)
`);
// 起動の順番待ちは、専用のファイルを排他で開いて行う（プロセスが落ちても、OS が閉じるので残らない）
cs = patch(cs, '\tprivate static void Automate()\n\t{\n', `	/// <summary>QA: 二重起動を防ぐ鍵を、持ち主（ログイン画面のスレッド）から放す。</summary>
	private static void QaReleaseAppMutex()
	{
		string last = "ログイン画面が出ませんでした";
		for (int i = 0; i < 600; i++)
		{
			try
			{
				Form login = null;
				foreach (Form f in Application.OpenForms)
				{
					if (f != null && f.GetType().Name == "FormLogin2" && f.IsHandleCreated == true)
					{
						login = f;
					}
				}
				if (login != null)
				{
					Ui(login, delegate ()
					{
						((Mutex)AppType("Program").GetField("_mutex", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).ReleaseMutex();
					});
					return;
				}
			}
			catch (Exception ex)
			{
				// 画面が開閉されている途中。見直す
				last = Unwrap(ex).Message;
			}
			Thread.Sleep(50);
		}
		Write("NG 0 (QA) : 二重起動を防ぐ鍵を放せませんでした: " + last);
		Environment.Exit(1);
	}

	private static void Automate()
	{
		QaReleaseAppMutex();
`);
// 画像は、DWM（dwm.exe）に描かせずに、画面のスレッドに自分で描かせて撮る（PrintWindow のフラグを 2 から 0 にする）。
// もとの撮り方（PW_RENDERFULLCONTENT）は、撮るたびに dwm.exe の返事を待つ。見えないデスクトップの検査が重なると dwm.exe が詰まり、
// 1 枚に数十秒かかるうえ、利用者の見えているアプリ（dwm.exe の返事を待つもの）まで止まる。
// 題の帯は Windows の古い形の絵になり、製品が付けた題の帯の色は写らない。画面の中身は同じ。
// 題の帯の色を見たいときだけ、環境変数 QA_CAPTURE_DWM=1 で、もとの撮り方に戻せる（ほかの検査と同時に流さない）。
cs = patch(cs, '\t/// <summary>画面を、タイトル バーと枠も含めて PNG に保存する。</summary>\n\tprivate static void Capture(Form form, string name)\n', `	//¶ QA: もとの撮り方（dwm.exe に描かせる）に戻す印。ふだんは使わない
	private static readonly bool _qaCaptureDwm = Environment.GetEnvironmentVariable("QA_CAPTURE_DWM") == "1";

	//¶ QA: 画面のスレッドが絵を描き終えるのを待つ時間の上限（ミリ秒）
	private const int QaPrintTimeout = 5000;

	/// <summary>
	/// QA: 画面を、画面のスレッドに自分で描かせて（WM_PRINT）、g に写す。dwm.exe には頼まない。
	/// 画面のスレッドが時間内に描き終えないときは、待つのをやめて false を返す（時間切れの後の画像で、終了が止まらないように）。
	/// </summary>
	private static bool QaPrint(Form form, IntPtr handle, Graphics g, Size size)
	{
		object gate = new object();
		Bitmap drawn = null;
		bool abandoned = false;
		IAsyncResult ar = form.BeginInvoke((Action)delegate ()
		{
			Bitmap b = null;
			try
			{
				b = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
				using (Graphics bg = Graphics.FromImage(b))
				{
					IntPtr hdc = bg.GetHdc();
					PrintWindow(handle, hdc, 0);
					bg.ReleaseHdc(hdc);
				}
			}
			catch (Exception)
			{
				// 描けなかったときは、画像なしにする（画面のスレッドに例外を出さない）
				if (b != null)
				{
					b.Dispose();
					b = null;
				}
			}
			lock (gate)
			{
				if (abandoned == true)
				{
					if (b != null)
					{
						b.Dispose();
					}
				}
				else
				{
					drawn = b;
				}
			}
		});
		ar.AsyncWaitHandle.WaitOne(QaPrintTimeout);
		lock (gate)
		{
			// この後で描き終えた絵は、描いた側が捨てる
			abandoned = true;
			if (drawn == null)
			{
				return false;
			}
		}
		using (drawn)
		{
			g.DrawImageUnscaled(drawn, 0, 0);
		}
		return true;
	}

	/// <summary>画面を、タイトル バーと枠も含めて PNG に保存する。</summary>
	private static void Capture(Form form, string name)
`);
// 自分で描かせた絵には、目に見えない枠が無い（枠も古い形で描かれる）ので、切り出さない。dwm.exe にも聞かない
cs = patch(cs, '\t\tif (DwmGetWindowAttribute(handle, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out frame, Marshal.SizeOf(typeof(RECT))) != 0)\n',
  '\t\tif (_qaCaptureDwm == false || DwmGetWindowAttribute(handle, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out frame, Marshal.SizeOf(typeof(RECT))) != 0)\n');
cs = patch(cs, '\t\t\t\tIntPtr hdc = g.GetHdc();\n\t\t\t\tPrintWindow(handle, hdc, 2 /* PW_RENDERFULLCONTENT */);\n\t\t\t\tg.ReleaseHdc(hdc);\n', `				if (_qaCaptureDwm == true)
				{
					IntPtr hdc = g.GetHdc();
					PrintWindow(handle, hdc, 2 /* PW_RENDERFULLCONTENT */);
					g.ReleaseHdc(hdc);
				}
				else if (QaPrint(form, handle, g, whole.Size) == false)
				{
					Write("（画像なし）" + name + " : 画面のスレッドが " + QaPrintTimeout + " ミリ秒の間に描き終えなかったので、撮っていません。");
					return;
				}
`);
fs.writeFileSync(path.join(root, 'Test/UiDriver/QaUiDriver.cs'), cs.split('\n').join(nl));

let sh = fs.readFileSync(path.join(root, 'Test/run-ui.sh'), 'utf8');
sh = patch(sh, 'SCENARIOS="$HERE/scenarios"', 'SCENARIOS="${QA_SCENARIOS:-$HERE/scenarios}"');
// ツリーの場所を、環境変数で替えられるようにする（Test の写しを、ツリーの外に置いて流すため）
sh = patch(sh, 'ROOT="$HERE/.."\n', 'ROOT="$(cygpath -u "${QA_ROOT:-$HERE/..}")"\nif [ ! -d "$ROOT/FMKaiin" ]; then\n  echo "検査する版のツリーが見つかりません（QA_ROOT）: $ROOT" >&2\n  exit 2\nfi\n');
sh = patch(sh, 'SRC="$ROOT/FMKaiin/bin/Debug"\n', 'SRC="$(cygpath -u "${QA_SRC:-$ROOT/FMKaiin/bin/Debug}")"\nif [ ! -f "$SRC/FMKaiin.exe" ]; then\n  echo "流すビルドが見つかりません（QA_SRC）: $SRC" >&2\n  exit 2\nfi\n');
// 作業フォルダーを消す前に、中のリンクを探す。あれば消さずに、そのシナリオを止める
sh = patch(sh, '  rm -rf "$WORK"\n', '  QA_LINK="$(find "$WORK" -type l -print -quit 2> /dev/null)"\n  if [ -n "$QA_LINK" ]; then\n    echo "$id: 作業フォルダーの中にリンクがあるので、消さずに止めました。リンクを外してから、やり直してください（qa-clean.js の --links）: $QA_LINK"\n    FAILED=1\n    continue\n  fi\n  rm -rf "$WORK"\n');
sh = patch(sh, '$HERE/UiDriver/UiDriver.cs', '$HERE/UiDriver/QaUiDriver.cs');
sh = patch(sh, '# ドライバーのコンパイル', `# 見えないデスクトップで動かす道具
if [ -z "$QA_IN_SLOT" ]; then
# QA: 枠を待つ前の時刻（ミリ秒）。枠の中の自分へ渡して、待った時間を出す
export QA_T0="$(date +%s%3N)"
rm -f "$WORKROOT/_driver/QaHidden.exe"
"$CSC" -nologo -langversion:7.3 -target:exe "-out:$(cygpath -w "$WORKROOT/_driver/QaHidden.exe")" "$(cygpath -w "$HERE/UiDriver/QaHidden.cs")" 2>&1 | iconv -f CP932 -t UTF-8
if [ ! -f "$WORKROOT/_driver/QaHidden.exe" ]; then
  echo "QaHidden.cs のコンパイルに失敗しました。" >&2
  exit 1
fi
# 枠を 1 つ取って、この後の全部（複製・コンパイル・実行・検査）を、抑えた優先度で動かす
QA_IN_SLOT=1 exec "$WORKROOT/_driver/QaHidden.exe" --limit run "\${QA_LANES:-2}" "$(cygpath -w /usr/bin/sh)" "$0" "$@"
fi

# QA: シナリオごとの時間を、1 つの表（タブ区切り）に書き足す。時刻はミリ秒で持ち、表には秒で書く
QA_TIMES="$(cygpath -u "\${QA_TIMES:-$WORKROOT/qa-times.tsv}")"
mkdir -p "$(dirname "$QA_TIMES")"
qa_now() { date +%s%3N; }
qa_sec() { echo "$(( $1 / 1000 )).$(( $1 % 1000 / 100 ))"; }
QA_TPREV="$(qa_now)"
QA_WAIT=$(( QA_TPREV - \${QA_T0:-$QA_TPREV} ))
QA_ID=""
# 前のシナリオの 1 行を書く。繰り返しの先頭と、繰り返しの後で呼ぶ（途中で continue したシナリオの行も書けるように）
qa_time_row() {
  [ -n "$QA_ID" ] || return 0
  qa_end="$(qa_now)"
  if [ -z "$QA_TD1" ]; then
    # 操作まで進まなかった（シナリオが無い、複製や DB の用意に失敗した）
    qa_res="流せず"
    QA_TD0="$qa_end"
    QA_TD1="$qa_end"
  elif [ "$QA_RC" != "0" ] || [ "\${QA_CHECK:-0}" != "0" ]; then
    qa_res="失敗"
  else
    qa_res="合格"
  fi
  # 見出しは、ファイルが無いときだけ書く（set -C。並べて流しても、見出しが 2 つにならない）
  ( set -C; printf '終わった時刻\\tシナリオ\\t結果\\t全体(秒)\\t枠待ち(秒)\\t用意(秒)\\t操作(秒)\\t照らし(秒)\\n' > "$QA_TIMES" ) 2> /dev/null
  printf '%s\\t%s\\t%s\\t%s\\t%s\\t%s\\t%s\\t%s\\n' "$(date '+%Y-%m-%d %H:%M:%S')" "$QA_ID" "$qa_res" \\
    "$(qa_sec $(( qa_end - QA_TPREV + QA_WAIT )))" "$(qa_sec $QA_WAIT)" "$(qa_sec $(( QA_TD0 - QA_TPREV )))" \\
    "$(qa_sec $(( QA_TD1 - QA_TD0 )))" "$(qa_sec $(( \${QA_TC1:-$QA_TD1} - QA_TD1 )))" >> "$QA_TIMES"
  QA_TPREV="$qa_end"
  QA_WAIT=0
  QA_ID=""
  QA_TD0=""
  QA_TD1=""
  QA_TC1=""
  QA_RC=""
  QA_CHECK=""
}

# ドライバーのコンパイル`);
// 時間の表: シナリオの始まり、操作の前後、照らしの後に時刻を取り、次のシナリオの先頭（と、繰り返しの後）で 1 行を書く
sh = patch(sh, 'FAILED=0\nfor id in $IDS; do\n', 'FAILED=0\nfor id in $IDS; do\n  qa_time_row\n  QA_ID="$id"\n');
sh = patch(sh, '  (cd "$WORK" && ', '  QA_TD0="$(qa_now)"\n  (cd "$WORK" && ');
sh = patch(sh, '  RESULT=$?\n', '  RESULT=$?\n  QA_TD1="$(qa_now)"\n  QA_RC=$RESULT\n');
sh = patch(sh, '"$WORK/check.log" 2>&1\n    if [ $? -ne 0 ]; then\n', '"$WORK/check.log" 2>&1\n    QA_CHECK=$?\n    QA_TC1="$(qa_now)"\n    if [ $QA_CHECK -ne 0 ]; then\n');
sh = patch(sh, 'if [ $FAILED -ne 0 ]; then\n  echo "失敗があります"', 'qa_time_row\nif [ $FAILED -ne 0 ]; then\n  echo "失敗があります"');
sh = patch(sh, '&& ./UiDriver.exe "', '&& "$WORKROOT/_driver/QaHidden.exe" "$(cygpath -w "$WORK/UiDriver.exe")" "');
sh = patch(sh, 'PYTHONIOENCODING=utf-8 python "', 'PYTHONIOENCODING=utf-8 "$WORKROOT/_driver/QaHidden.exe" --limit excel 1 "${QA_PYTHON:-python}" "');
sh = patch(sh, '      cp "$SRC/Data.db" "$WORK/Data.db"\n', '      echo "$id: QA では #db copy（開発用の実データ）を使いません"\n      FAILED=1\n      continue\n');
sh = patch(sh, '    *)\n      echo "$id: #db の指定が誤っています',
  '    *)\n      if [ -n "$QA_DB_DIR" ] && [ -f "$QA_DB_DIR/$DB.db" ]; then\n        cp "$QA_DB_DIR/$DB.db" "$WORK/Data.db"\n      else\n      echo "$id: #db の指定が誤っています');
sh = patch(sh, '（demo・copy・dummy）: $DB"\n      FAILED=1\n      continue\n', '（demo・dummy・QA_DB_DIR のファイル名）: $DB"\n      FAILED=1\n      continue\n      fi\n');
// ほかの担当の検査の FMKaiin が動いていても待たない（利用者の FMKaiin のときだけ止める）
sh = patch(sh, "if tasklist //FI \"IMAGENAME eq FMKaiin.exe\" | grep -qi \"FMKaiin.exe\"; then\n  echo \"FMKaiin.exe を実行中です。終了してからやり直してください。\" >&2\n  exit 2\nfi\n", "if tasklist //FI \"IMAGENAME eq FMKaiin.exe\" | grep -qi \"FMKaiin.exe\"; then\n  QA_RUNS=\"$(cygpath -w \"${QA_RUN_ROOT:-$(dirname \"$WORKROOT\")}\" | tr '[:upper:]' '[:lower:]')\"\n  QA_OTHER=\"$(powershell.exe -NoProfile -Command \"Get-Process FMKaiin -ErrorAction SilentlyContinue | ForEach-Object { \\$_.Path }\" | tr -d '\\r' | tr '[:upper:]' '[:lower:]' | grep -vF \"$QA_RUNS\" || true)\"\n  if [ -n \"$QA_OTHER\" ] || [ -z \"$QA_RUNS\" ]; then\n    echo \"FMKaiin.exe を実行中です。終了してからやり直してください。\" >&2\n    exit 2\n  fi\nfi\n");
const a = sh.indexOf('if tasklist //FI "IMAGENAME eq UiDriver.exe"');
const b = sh.indexOf('\nfi\n', a);
if (a < 0 || b < 0) { console.error('残りのプロセスを調べる部分が見つかりません'); process.exit(1); }
sh = sh.slice(0, a) + sh.slice(b + 4);
fs.writeFileSync(path.join(root, 'Test/qa-run-ui.sh'), sh);
fs.copyFileSync(path.join(__dirname, 'QaHidden.cs'), path.join(root, 'Test/UiDriver/QaHidden.cs'));
console.log('作りました: Test/qa-run-ui.sh, Test/UiDriver/QaUiDriver.cs');
