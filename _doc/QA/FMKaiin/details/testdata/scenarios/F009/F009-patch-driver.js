// G12: QaUiDriver.cs の写しに check-text 命令を足す。node patch-driver.js <写しのパス>
const fs = require("fs");
const p = process.argv[2];
let s = fs.readFileSync(p, "utf8");
const anchor = "\t\t\tcase \"expect-visible\":";
const add = [
  "\t\t\t//¶ G12 足した命令: check-text <チェックボックスの文字> <true|false> 名前の無いチェックボックスを、表示の文字で探して付け外しする（取込設定の画面のため）",
  "\t\t\tcase \"check-text\":",
  "\t\t\t\t{",
  "\t\t\t\t\tint sp = arg.LastIndexOf(' ');",
  "\t\t\t\t\tstring txt = arg.Substring(0, sp); bool on = arg.Substring(sp + 1).ToLowerInvariant() == \"true\";",
  "\t\t\t\t\tForm form = Current(); string found = null;",
  "\t\t\t\t\tUi(form, delegate () {",
  "\t\t\t\t\t\tSystem.Collections.Generic.Stack<Control> st = new System.Collections.Generic.Stack<Control>(); st.Push(form);",
  "\t\t\t\t\t\twhile (st.Count > 0) { Control c = st.Pop(); foreach (Control k in c.Controls) st.Push(k);",
  "\t\t\t\t\t\t\tif (c != form && c.Text == txt && c.GetType().GetProperty(\"Checked\") != null) { if (c.Enabled == false) { found = \"disabled\"; break; } c.Select(); FindProperty(c.GetType(), \"Checked\").SetValue(c, on, null); found = \"ok\"; break; } }",
  "\t\t\t\t\t});",
  "\t\t\t\t\tif (found == null) throw new ScenarioException(\"チェックボックスが無い: \" + txt);",
  "\t\t\t\t\tif (found == \"disabled\") throw new ScenarioException(\"チェックボックスが無効: \" + txt);",
  "\t\t\t\t}",
  "\t\t\t\treturn null;",
  "",
  ""].join("\n");
if (!s.includes(anchor)) throw new Error("no anchor");
if (s.includes("case \"check-text\"")) { console.log("already"); process.exit(0); }
s = s.replace(anchor, add + anchor);
fs.writeFileSync(p, s);
console.log("patched");
