"""検査用のドライバー（QaUiDriver.cs）に、帳票の検査で使う命令を足す。

使い方: python add-driver-commands.py <もとの QaUiDriver.cs> <書き出す QaUiDriver.cs>
    書き出したものは、Test/qa-run-ui.sh の写しの中で、もとの QaUiDriver.cs の代わりにコンパイルする（検査するツリーのファイルは変えない）。
足す命令:
    dump-table <道筋> <ファイル>      表の全行を、タブ区切りの UTF-8 で書き出す（show-table は 50 行まで）
    show-mem                          ごみ集めの後の、メモリーとハンドルの数を表示する
    print-image <道筋> <保存先の頭>   印刷と同じ処理を、スプールしない PreviewPrintController で流し、紙の絵を PNG にする。
                                      プリンターには何も送らない（用紙の情報だけ Microsoft Print to PDF から読む）
"""
import sys
s=open(sys.argv[1],encoding='utf-8-sig').read()
nl='\r\n' if '\r\n' in s else '\n'
s=s.replace('\r\n','\n')
anchor='\t\t\tcase "select-row":\n'
assert s.count(anchor)==1
s=s.replace(anchor,'''			case "dump-table":
				// dump-table <メンバーの道筋> <ファイル>   （表の全行を、タブ区切りの UTF-8 で書き出す）
				Split(arg, out a, out b);
				{
					System.Data.DataTable t = ReadTable(a);
					Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(b)));
					using (StreamWriter w = new StreamWriter(b, false, new UTF8Encoding(false)))
					{
						List<string> cells = new List<string>();
						foreach (System.Data.DataColumn col in t.Columns) { cells.Add(col.ColumnName); }
						w.Write(string.Join("\\t", cells.ToArray()) + "\\n");
						foreach (System.Data.DataRow r in t.Rows)
						{
							cells.Clear();
							foreach (object cell in r.ItemArray) { cells.Add(Format(cell)); }
							w.Write(string.Join("\\t", cells.ToArray()) + "\\n");
						}
					}
					return "行数: " + t.Rows.Count;
				}

			case "show-mem":
				// show-mem   （ごみ集めの後の、メモリーとハンドルの数を表示する）
				{
					GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
					using (System.Diagnostics.Process me = System.Diagnostics.Process.GetCurrentProcess())
					{
						me.Refresh();
						return "Private " + (me.PrivateMemorySize64 / 1024) + " KB, 最大 Working " + (me.PeakWorkingSet64 / 1024) + " KB, 管理 " + (GC.GetTotalMemory(true) / 1024) +
							" KB, USER " + GetGuiResources(me.Handle, 1) + ", GDI " + GetGuiResources(me.Handle, 0) + ", ハンドル " + me.HandleCount;
					}
				}

			case "print-image":
				// print-image <RepReportInfo の道筋> <保存先の頭>   （印刷と同じ処理 RepPrinter.Run を、スプールしない PreviewPrintController で流し、紙の絵を PNG にする。プリンターには出ない）
				Split(arg, out a, out b);
				return PrintImage(a, b);

'''+anchor)
a2='	/// <summary>\n	/// 対象の画面から、ピリオド区切りの道筋'
assert s.count(a2)==1
s=s.replace(a2,'''	private static string PrintImage(string path, string prefix)
	{
		object info = ResolvePath(path);
		string printer = null;
		foreach (string name in System.Drawing.Printing.PrinterSettings.InstalledPrinters)
		{
			if (name == "Microsoft Print to PDF") { printer = name; }
		}
		if (printer == null) { throw new ScenarioException("Microsoft Print to PDF がありません（用紙の情報だけに使う）。"); }
		int count = 0;
		string paper = "";
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefix)));
		Ui(Current(), delegate ()
		{
			object pages = info.GetType().GetProperty("Pages").GetValue(info, null);
			int total = (int)info.GetType().GetProperty("MaxPage").GetValue(info, null);
			Type rp = info.GetType().Assembly.GetType("ComponentPrint.RepPrinter");
			MethodInfo run = rp.GetMethod("Run", BindingFlags.Static | BindingFlags.NonPublic);
			using (System.Drawing.Printing.PrintDocument doc = new System.Drawing.Printing.PrintDocument())
			{
				doc.PrinterSettings.PrinterName = printer;
				System.Drawing.Printing.PreviewPrintController pc = new System.Drawing.Printing.PreviewPrintController();
				doc.PrintController = pc;
				run.Invoke(null, new object[] { doc, pages, 1, total, "print-image" });
				foreach (System.Drawing.Printing.PreviewPageInfo page in pc.GetPreviewPageInfo())
				{
					count++;
					paper = page.PhysicalSize.Width + "x" + page.PhysicalSize.Height;
					using (Bitmap bmp = new Bitmap((int)(page.PhysicalSize.Width * 1.5), (int)(page.PhysicalSize.Height * 1.5)))
					using (Graphics g = Graphics.FromImage(bmp))
					{
						g.Clear(Color.White);
						g.DrawImage(page.Image, 0, 0, bmp.Width, bmp.Height);
						bmp.Save(prefix + "-p" + count + ".png", ImageFormat.Png);
					}
				}
			}
		});
		return "ページ数: " + count + "、紙（1/100 インチ）: " + paper;
	}

'''+a2)
open(sys.argv[2],'w',encoding='utf-8-sig',newline='').write(s.replace('\n',nl))
