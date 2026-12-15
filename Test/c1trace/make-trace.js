// 計測用: 製品の ReportFlex.cs を写し、C1 のイベントの記録と、実験用の書き換えを足したものを作る（製品のファイルは変えない）
const fs = require('fs');
const src = process.argv[2], dst = process.argv[3];
let s = fs.readFileSync(src, 'utf8');
const rep = (a, b, all) => {
  const n = s.split(a).length - 1;
  if (n === 0 || (!all && n !== 1)) { console.error('patch target count=' + n + ': ' + a.slice(0, 50)); process.exit(1); }
  s = s.split(a).join(b);
};

const traceClass = `	/// <summary>計測用（一時ビルドだけ）。環境変数 FMK_TRACE のファイルへ、C1 のイベントを記録する</summary>
	public static class ReportTrace
	{
		static readonly string path = Environment.GetEnvironmentVariable("FMK_TRACE");
		static int seq;
		static readonly object gate = new object();

		public static void Log(string msg)
		{
			if (string.IsNullOrEmpty(path) == true) return;
			lock (gate)
			{
				System.IO.File.AppendAllText(path, (++seq) + "\\t" + System.Threading.Thread.CurrentThread.ManagedThreadId + "\\t" + msg + "\\r\\n");
			}
		}

		public static string Id(object o)
		{
			return o == null ? "null" : "#" + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o).ToString("X");
		}

		/// <summary>実験 1 つ。FMK_EXP = "start|print;行;フィールド;動作;値" を「,」でつなぐ</summary>
		public class Exp
		{
			public string Ev; public int Line; public string Field; public string Action; public string Value; public object Saved;
		}

		public static readonly List<Exp> Exps = parse();

		static List<Exp> parse()
		{
			List<Exp> list = new List<Exp>();
			string env = Environment.GetEnvironmentVariable("FMK_EXP");
			if (string.IsNullOrEmpty(env) == true) return list;
			foreach (string one in env.Split(','))
			{
				string[] p = one.Split(';');
				if (p.Length < 5) continue;
				list.Add(new Exp() { Ev = p[0], Line = int.Parse(p[1]), Field = p[2], Action = p[3], Value = p[4] });
			}
			return list;
		}

		/// <summary>1 ページ目の、指定した行でだけ値を書き換え、次の行で元に戻す</summary>
		public static void Apply(string ev, object sender, int page, int line)
		{
			if (Exps.Count == 0 || page != 1) return;
			C1FlexReport rep = (C1FlexReport)sender;
			foreach (Exp x in Exps)
			{
				if (x.Ev != ev || rep.Fields.Contains(x.Field) == false) continue;
				TextField f = rep.Fields[x.Field] as TextField;
				if (f == null) continue;
				bool set = (line == x.Line);
				bool restore = (line == x.Line + 1);
				if (set == false && restore == false) continue;
				switch (x.Action)
				{
					case "fontsize":
						if (set) { x.Saved = f.Font.Size; f.Font.Size = float.Parse(x.Value); } else { f.Font.Size = (float)x.Saved; }
						break;
					case "visible":
						if (set) { x.Saved = f.Visible; f.Visible = (x.Value == "1"); } else { f.Visible = (bool)x.Saved; }
						break;
					case "align":
						if (set) { x.Saved = f.Align; f.Align = (FieldAlignEnum)Enum.Parse(typeof(FieldAlignEnum), x.Value); } else { f.Align = (FieldAlignEnum)x.Saved; }
						break;
					case "left":
						if (set) { x.Saved = f.Left; f.Left = f.Left + double.Parse(x.Value); } else { f.Left = (double)x.Saved; }
						break;
					case "width":
						if (set) { x.Saved = f.Width; f.Width = double.Parse(x.Value); } else { f.Width = (double)x.Saved; }
						break;
					case "fit":
						if (set) { x.Saved = f.TextFitMode; f.TextFitMode = (TextFitMode)Enum.Parse(typeof(TextFitMode), x.Value); } else { f.TextFitMode = (TextFitMode)x.Saved; }
						break;
					case "wordwrap":
						if (set) { x.Saved = f.WordWrap; f.WordWrap = (x.Value == "1"); } else { f.WordWrap = (bool)x.Saved; }
						break;
					case "forecolor":
						if (set) { x.Saved = f.ForeColor; f.ForeColor = System.Drawing.Color.FromName(x.Value); } else { f.ForeColor = (System.Drawing.Color)x.Saved; }
						break;
					case "text":
						if (set) { f.Text = x.Value; }
						break;
				}
				Log("EXP\\t" + ev + "\\t" + (set ? "set" : "restore") + "\\tline=" + line + "\\t" + x.Field + "\\t" + x.Action + "=" + x.Value);
			}
		}

		/// <summary>FMK_MARGIN = "横,縦"（0 ～ 100）があれば、余白の設定をその値に置き換える（レジストリーを書き換えないため）</summary>
		public static void Margin(ref int horizontal, ref int vertical)
		{
			string env = Environment.GetEnvironmentVariable("FMK_MARGIN");
			if (string.IsNullOrEmpty(env) == true) return;
			string[] p = env.Split(',');
			horizontal = int.Parse(p[0]);
			vertical = int.Parse(p[1]);
			Log("MARGIN\\toverride\\t" + horizontal + "," + vertical);
		}
	}

`;
rep('\t/// <summary>\n\t/// [作成者 kj]\n\t/// FlexReport用管理クラス\n\t/// </summary>\n', traceClass + '\t/// <summary>\n\t/// [作成者 kj]\n\t/// FlexReport用管理クラス\n\t/// </summary>\n');

// イベント。C1 から来たままの値（e.Page・e.Section）と、こちらで数えている値（reportPage・line）を記録する
rep('\t\t\tvoid Rep_StartReport(object sender, EventArgs e)\n\t\t\t{\n',
    '\t\t\tvoid Rep_StartReport(object sender, EventArgs e)\n\t\t\t{\n\t\t\t\tReportTrace.Log("EV\\tStartReport\\t" + ReportTrace.Id(sender) + "\\tprohibit=" + prohibitStartReport);\n');
rep('\t\t\tvoid Rep_StartPage(object sender, ReportEventArgs e)\n\t\t\t{\n',
    '\t\t\tvoid Rep_StartPage(object sender, ReportEventArgs e)\n\t\t\t{\n\t\t\t\tReportTrace.Log("EV\\tStartPage\\t" + ReportTrace.Id(sender) + "\\tc1page=" + e.Page + "\\tsec=" + e.Section + "\\trepPage=" + reportPage + "\\tline=" + line);\n');
rep('\t\t\tvoid Rep_StartSection(object sender, ReportEventArgs e)\n\t\t\t{\n',
    '\t\t\tvoid Rep_StartSection(object sender, ReportEventArgs e)\n\t\t\t{\n\t\t\t\tReportTrace.Log("EV\\tStartSection\\t" + ReportTrace.Id(sender) + "\\tc1page=" + e.Page + "\\tsec=" + e.Section + "\\trepPage=" + reportPage + "\\tline=" + line);\n');
rep('\t\t\tvoid Rep_PrintSection(object sender, ReportEventArgs e)\n\t\t\t{\n',
    '\t\t\tvoid Rep_PrintSection(object sender, ReportEventArgs e)\n\t\t\t{\n\t\t\t\tReportTrace.Log("EV\\tPrintSection\\t" + ReportTrace.Id(sender) + "\\tc1page=" + e.Page + "\\tsec=" + e.Section + "\\trepPage=" + reportPage + "\\tline=" + line);\n');
rep('\t\t\tvoid Rep_EndPage(object sender, ReportEventArgs e)\n\t\t\t{\n',
    '\t\t\tvoid Rep_EndPage(object sender, ReportEventArgs e)\n\t\t\t{\n\t\t\t\tReportTrace.Log("EV\\tEndPage\\t" + ReportTrace.Id(sender) + "\\tc1page=" + e.Page + "\\tsec=" + e.Section + "\\trepPage=" + reportPage + "\\tline=" + line);\n');

// 実験の書き換え（帳票クラスの処理の後）
rep('\t\t\t\t\tStartSection?.Invoke(sender, new ReportEventArgsEx(e, View, reportPage, line, allLine));\n',
    '\t\t\t\t\tStartSection?.Invoke(sender, new ReportEventArgsEx(e, View, reportPage, line, allLine));\n\t\t\t\t\tReportTrace.Apply("start", sender, reportPage, line);\n');
rep('\t\t\t\t\tPrintSection?.Invoke(sender, new ReportEventArgsEx(e, View, reportPage, line, allLine));\n',
    '\t\t\t\t\tPrintSection?.Invoke(sender, new ReportEventArgsEx(e, View, reportPage, line, allLine));\n\t\t\t\t\tReportTrace.Apply("print", sender, reportPage, line);\n');

// 値の記録（ReportTraceDump.cs。FMK_DUMP を指定したときだけ動く）。一括の描画に使う帳票に、ReportFlex.cs のイベントの後からつなぐ
rep('\t\t\t\tout_rep.EndPage\t\t\t+= Rep_EndPage;\n',
    '\t\t\t\tout_rep.EndPage\t\t\t+= Rep_EndPage;\n\t\t\t\tReportTraceDump.Hook(out_rep, delegate () { return Reportname + "\\t" + MaxLine + "\\t" + MaxPage + "\\t" + View.Count + "\\t" + System.IO.Path.GetFileName(Filename); });\n');

// 呼び出しの前後
rep('\t\t\t\tReport.Clear();\n\t\t\t\tReport.Load(Filename, Reportname);\n',
    '\t\t\t\tReportTrace.Log("CALL\\tLoadReport\\t" + Reportname + "\\tReport=" + ReportTrace.Id(Report) + "\\tout_rep=" + ReportTrace.Id(out_rep) + "\\tmaxLine=" + MaxLine + "\\tmaxPage=" + MaxPage + "\\trows=" + View.Count);\n\t\t\t\tReport.Clear();\n\t\t\t\tReport.Load(Filename, Reportname);\n\t\t\t\tReportTrace.Log("CALL\\tLoadReport.loaded\\tmargin LTRB=" + Report.Layout.MarginLeft + "," + Report.Layout.MarginTop + "," + Report.Layout.MarginRight + "," + Report.Layout.MarginBottom + "\\tpaper=" + Report.Layout.PaperSize + "\\torient=" + Report.Layout.Orientation + "\\twidth=" + Report.Layout.Width);\n');
rep('\t\t\tpublic void SetMargin(int horizontal, int vertical)\n\t\t\t{\n',
    '\t\t\tpublic void SetMargin(int horizontal, int vertical)\n\t\t\t{\n\t\t\t\tReportTrace.Margin(ref horizontal, ref vertical);\n\t\t\t\tReportTrace.Log("CALL\\tSetMargin\\t" + horizontal + "," + vertical);\n', true);
rep('\t\t\t\tcurrentPage\t=\n\t\t\t\treportPage\t= page;\n',
    '\t\t\t\tReportTrace.Log("CALL\\tSetCurrentPage\\t" + page);\n\t\t\t\tcurrentPage\t=\n\t\t\t\treportPage\t= page;\n');
rep('\t\t\t\tprohibitStartReport = true;\n', '\t\t\t\tReportTrace.Log("CALL\\tSetProhibitStartReport");\n\t\t\t\tprohibitStartReport = true;\n');
rep('\t\t\t\tout_rep.DataSource.Recordset = dt;\n\t\t\t\tout_rep.Render();\n',
    '\t\t\t\tout_rep.DataSource.Recordset = dt;\n\t\t\t\tReportTrace.Log("CALL\\tmakeOutRep.Render.begin\\tfrom=" + from + "\\tto=" + to + "\\trows=" + dt.Rows.Count);\n\t\t\t\tout_rep.Render();\n\t\t\t\tReportTrace.Log("CALL\\tmakeOutRep.Render.end\\tpages=" + out_rep.PageCount);\n');
rep('\t\t\t\tmakeOutRep(fromPage, toPage);\n\n\t\t\t\tout_rep.Export(filter);\n',
    '\t\t\t\tmakeOutRep(fromPage, toPage);\n\n\t\t\t\tReportTrace.Log("CALL\\tExport.begin\\t" + filter.GetType().Name);\n\t\t\t\tout_rep.Export(filter);\n\t\t\t\tReportTrace.Log("CALL\\tExport.end");\n', true);
// 余白の実験: 帳票の元の余白を読み終えた後に、設定を当てる（余白設定の画面で OK を押したときと同じ）
rep('\t\t\t\tmarginRight\t = Report.Layout.MarginRight;\n\t\t\t\tmarginTop\t = Report.Layout.MarginTop;\n',
    '\t\t\t\tmarginRight\t = Report.Layout.MarginRight;\n\t\t\t\tmarginTop\t = Report.Layout.MarginTop;\n\t\t\t\tif (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("FMK_MARGIN")) == false) { SetMargin(50, 50); }\n');
fs.writeFileSync(dst, s, 'utf8');
console.log('written ' + dst);
