// X04 の道具の写しを作る（x04-prepare.sh から呼ぶ）。元のファイルは変えない
// 使い方: node x04-tools.js <写しの FMKaiin のツリー（src/Ishikai/FMKaiin）> <作業フォルダー>
const fs = require("fs");
const path = require("path");
const [tree, work] = process.argv.slice(2);
if (!tree || !work) { console.error("使い方: node x04-tools.js <ツリー> <作業フォルダー>"); process.exit(2); }
let s;
function rep(from, to) {
  if (s.split(from).length !== 2) { console.error("見つからない: " + from); process.exit(1); }
  s = s.replace(from, () => to);
}

// 1. qa-run-ui.sh の写し: 起動するフォルダー（QA_APP）とドライバーのソース（QA_DRIVER_DIR）を替えられるようにする
s = fs.readFileSync(path.join(tree, "Test/qa-run-ui.sh"), "utf8");
rep('SRC="$ROOT/FMKaiin/bin/Debug"',
  '# X04: ドライバーのソースは QA_DRIVER_DIR で替えられる（既定は Test/UiDriver）\n' +
  '# X04: 起動する出力のフォルダーを QA_APP で指定する（配る形の Release の出力）。空なら止まる\n' +
  'SRC="${QA_APP:?QA_APP に、起動する出力のフォルダーを指定してください}"');
// ドライバーのソース（QaUiDriver.cs と、足した命令の *Commands.cs）を読む所を、すべて替える。コンパイルの行は、ふつうのドライバーと、
// 印 #dpi-aware のドライバーの 2 か所にある
{
  const sources = /"\$\(cygpath -w "\$HERE\/UiDriver\/((?:QaUiDriver|[A-Za-z0-9]+Commands)\.cs)"\)"/g;
  if (sources.test(s) === false) { console.error("見つからない: ドライバーのソースを読む所"); process.exit(1); }
  s = s.replace(sources, (m, name) => '"$(cygpath -w "${QA_DRIVER_DIR:-$HERE/UiDriver}/' + name + '")"');
}
fs.writeFileSync(path.join(tree, "Test/qa-run-ui-x04.sh"), s);

// 2. ドライバーの写し: X04_CWD があれば、結果のフォルダーなどを決めた後、アプリを起動する直前にカレント フォルダーを変える
s = fs.readFileSync(path.join(tree, "Test/UiDriver/QaUiDriver.cs"), "utf8");
const nl = s.includes("\r\n") ? "\r\n" : "\n";
rep("\t\tdomain.ExecuteAssembly(app);", [
  "\t\t//¶ X04: 環境変数 X04_CWD があれば、カレント フォルダーをそこへ変えてから起動する。結果のフォルダーなどを決めた後に変える（作業フォルダーが実行ファイルの横でない起動をまねる）",
  "\t\tstring x04cwd = Environment.GetEnvironmentVariable(\"X04_CWD\");",
  "\t\tif (string.IsNullOrEmpty(x04cwd) == false)",
  "\t\t{",
  "\t\t\tDirectory.CreateDirectory(x04cwd);",
  "\t\t\tDirectory.SetCurrentDirectory(x04cwd);",
  "\t\t\tConsole.WriteLine(\"X04: カレント フォルダー = \" + Directory.GetCurrentDirectory());",
  "\t\t}",
  "\t\tdomain.ExecuteAssembly(app);"].join(nl));
fs.writeFileSync(path.join(work, "driver/QaUiDriver.cs"), s);

// 3. startup-test.ps1 の写し（UTF-8 の BOM 付き。改行は元のまま）
const src = path.join(tree, "Test/startup-test.ps1");
const dst = path.join(work, "X04-startup.ps1");
s = fs.readFileSync(src, "utf8").replace(/^\uFEFF/, "");
rep("# 起動まわりの動作検証（A-04", "# X04 の写し（Release の出力を起動する。元は Test/startup-test.ps1）。-Src・-Tree・-DemoDb・-Work を必ず渡す。\n# 作業フォルダーにすでに同じ名前のフォルダーがあれば止まる（消さない）。X04 で足したケース: X-cwd、X-nosys\n#\n# 起動まわりの動作検証（A-04");
rep("param(\n\t[string]$Case = '',\n\t[string]$Work = (Join-Path $env:TEMP 'FMKaiinStartupTest')\n)",
    "param(\n\t[string]$Case = '',\n\t[string]$Work = '',\n\t[string]$Src = '',\n\t[string]$Tree = '',\n\t[string]$DemoDb = ''\n)");
rep("$Src = Join-Path $Root 'FMKaiin\\bin\\Debug'\n", "");
rep("$Demo = Join-Path $Root '_doc\\manual\\tools\\make-demo-db.ps1'\n", "");
rep("$AllCases = @('J-06', 'A-05', 'A-04', 'J-01', 'J-02', 'J-03a', 'J-03b', 'J-03c')",
    "$AllCases = @('J-06', 'A-05', 'A-04', 'J-01', 'J-02', 'J-03a', 'J-03b', 'J-03c', 'X-cwd', 'X-nosys')\n" +
    "foreach ($v in @($Work, $Src, $Tree, $DemoDb)) { if ([string]::IsNullOrWhiteSpace($v)) { Write-Output '-Work・-Src・-Tree・-DemoDb を指定してください。'; exit 2 } }\n" +
    "if (-not (Test-Path (Join-Path $Src 'FMKaiin.exe'))) { Write-Output \"FMKaiin.exe がありません: $Src\"; exit 2 }\n" +
    "if (-not (Test-Path (Join-Path $Tree 'FMKaiin\\AppConst.cs'))) { Write-Output \"AppConst.cs がありません: $Tree\"; exit 2 }\n" +
    "if (-not (Test-Path $DemoDb)) { Write-Output \"DB がありません: $DemoDb\"; exit 2 }");
rep("\tif (Test-Path $dir) { Remove-Item -Recurse -Force $dir }\n", "\tif (Test-Path $dir) { throw \"作業フォルダーがすでにあります（消さないので、別の -Work を指定する）: $dir\" }\n");
rep("\tif ($db -eq 'template' -or $db -eq 'demo') {\n\t\tCopy-Item (Join-Path $dir 'system\\Data.mdb') $dbPath\n\t}\n\tif ($db -eq 'demo') {\n\t\t& $Ps32 -NoProfile -ExecutionPolicy Bypass -File $Demo -DbPath $dbPath > (Join-Path $dir 'db.log') 2>&1\n\t\tif ($LASTEXITCODE -ne 0) { throw \"架空データの投入に失敗しました（$dir\\db.log）\" }\n\t}",
    "\tif ($db -eq 'template') {\n\t\tCopy-Item (Join-Path $dir 'system\\Data.mdb') $dbPath\n\t}\n\tif ($db -eq 'demo') {\n\t\tCopy-Item $DemoDb $dbPath\n\t}");
rep("\t$p = Start-Process -FilePath (Join-Path $script:Dir 'FMKaiin.exe') -WorkingDirectory $script:Dir -PassThru\n\tInfo \"起動 pid=$($p.Id)\"",
    "\tparam([string]$cwd = '')\n\tif ($cwd -eq '') { $cwd = $script:Dir }\n\t$p = Start-Process -FilePath (Join-Path $script:Dir 'FMKaiin.exe') -WorkingDirectory $cwd -PassThru\n\tStart-Sleep -Milliseconds 1500\n\t$wow = $false\n\ttry { [void][StartupWin]::IsWow64Process($p.Handle, [ref]$wow) } catch { }\n\tInfo \"起動 pid=$($p.Id) 32 ビット(WOW64)=$wow 作業フォルダー=$cwd\"");
rep("\tpublic static int ForegroundPid()", "\t[DllImport(\"kernel32.dll\")] public static extern bool IsWow64Process(IntPtr h, out bool w);\n\n\tpublic static int ForegroundPid()");
rep("(Join-Path $Root 'FMKaiin\\AppConst.cs')", "(Join-Path $Tree 'FMKaiin\\AppConst.cs')");
rep("#endregion\n\n$cases = $AllCases", `# X-cwd 作業フォルダー（カレント フォルダー）を、実行ファイルのフォルダーと違う所にして起動する（ショートカットの「作業フォルダー」が空のときなど）
function Case-Xcwd {
	$db = New-Work 'X-cwd' 'demo'
	$cwd = Join-Path $script:Dir 'cwd'
	New-Item -ItemType Directory -Force $cwd | Out-Null
	[void](Start-App $cwd)
	$r = Watch-App 30
	$w = Wait-Login 3
	if ($w -ne $null) { [StartupWin]::Close($w.H) }
	[void](Wait-Exit)
	Stop-App
	Info "観察: プロセス $($r.Pids)、メッセージ $($r.Dialogs)、ログイン画面 $($r.Logins)、残り $($r.Alive)"
	Info "作業フォルダーにできたもの: $((Get-ChildItem $cwd -Recurse -ErrorAction SilentlyContinue | ForEach-Object { $_.FullName.Substring($cwd.Length) }) -join ', ')"
	Check '実行ファイルの横の Data.db は変わらない（会員の件数）' (Sql $DemoDb 'SELECT COUNT(*) FROM t_kaiin') (Sql $db 'SELECT COUNT(*) FROM t_kaiin')
}

# X-nosys system フォルダーが無い（Release の出力だけを写した形）で、Data.db も無いときの初回の起動
function Case-Xnosys {
	$db = New-Work 'X-nosys' 'none'
	Rename-Item (Join-Path $script:Dir 'system') 'system-off'
	[void](Start-App)
	$r = Watch-App 30
	$w = Wait-Login 3
	if ($w -ne $null) { [StartupWin]::Close($w.H) }
	[void](Wait-Exit)
	Stop-App
	Info "観察: プロセス $($r.Pids)、メッセージ $($r.Dialogs)、ログイン画面 $($r.Logins)、残り $($r.Alive)"
	Info "できたもの: $((Get-ChildItem $script:Dir -Name -ErrorAction SilentlyContinue | Where-Object { $_ -match '^(Data|backup|err|work|tmp)' }) -join ', ')"
	Rename-Item (Join-Path $script:Dir 'system-off') 'system'
}

#endregion

$cases = $AllCases`);
fs.writeFileSync(dst, "\uFEFF" + s);
console.log("ok");
