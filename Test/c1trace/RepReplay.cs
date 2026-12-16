// 新しい帳票エンジン（comset の Print フォルダー）に、C1 に渡された値の記録（計測用のビルドが書いた dump.txt）を流し込んで、
// ページを作らせる。出来上がったページを「描くものの一覧」に書き出し、C1 の PDF から作った一覧と比べるために使う。
// replay.sh が、comset の Print フォルダーのソースと一緒にコンパイルして実行する。C1 も、FMKaiin.exe も使わない。
//
// 使い方:
//   RepReplay.exe <定義ファイルのフォルダー> <値の記録(dump.txt)> <出力するフォルダー> [--png <ページ>] [--dpi <解像度>] [--pdf] [--biz]
//
//   記録にある帳票ごとに、<出力するフォルダー>\<帳票の名前>.dl を書く（同じ名前が 2 回目からは、名前の後に _2・_3 を付ける）。
//   --png を付けると、指定したページの画像（<帳票の名前>.p<ページ>.png）も書く。
//   --pdf を付けると、全ページを PDF（<帳票の名前>.pdf）にも保存する（製品と同じ RepPrinter.SavePdf を通す）。
//   定義は、記録にある定義ファイルの名前で、フォルダーから読む。古い記録（ファイルの名前が無い）では、帳票の名前で探す。
//   終了コードは、すべての帳票でページを作れたら 0、作れない帳票があれば 1。
//
// 記録の当て方:
//   記録を、区画の種類ごとに「PrintSection の後の値（P）と、その直前の StartSection の後の値（S）」の組にする。
//   エンジンが、ある種類の区画で n 回目の StartSection を起こしたら、n 番目の組の S の値を、項目にすべて当てる。
//   続く PrintSection では、同じ組の P の値のうち、位置・大きさ・表示するかどうか以外（文字と描き方）を当てる。
//   帳票クラスが、それぞれのイベントの中で項目を書き換えたのと、同じことになる。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;
using ComponentPrint;

internal static class RepReplay
{
    /// <summary>記録の中の、項目 1 つの値。</summary>
    private sealed class FieldValue
    {
        public bool IsText;
        public string Name;
        public bool Visible;
        public double Left, Top, Width, Height;
        public double MarginLeft, MarginTop, MarginRight, MarginBottom;
        public string FontName;
        public double FontSize;
        public bool Bold, Italic, Underline;
        public RepAlign Align;
        public RepTextFitMode TextFitMode;
        public bool WordWrap;
        public Color ForeColor;
        public string Text;
    }

    /// <summary>記録の中の、区画のイベント 1 回分。</summary>
    private sealed class SectionRecord
    {
        public bool SectionVisible;
        public List<FieldValue> Fields = new List<FieldValue>();
    }

    /// <summary>区画 1 回分の、StartSection の後の値と、PrintSection の後の値。</summary>
    private sealed class Pair
    {
        public SectionRecord Start;
        public SectionRecord Print;
    }

    /// <summary>記録の中の、帳票 1 回分。</summary>
    private sealed class ReportRecord
    {
        public string Name;
        public int MaxLine;
        public int RowCount;
        /// <summary>定義ファイルの名前（フォルダーなし）。古い記録には無い。</summary>
        public string FileName;
        public Dictionary<RepSectionType, List<Pair>> Pairs = new Dictionary<RepSectionType, List<Pair>>();
    }

    private static int Main(string[] args)
    {
        // 出力は、replay.sh がファイルに受けて読む。コンソールの文字コード（Shift-JIS）ではなく、UTF-8 で書く
        Console.OutputEncoding = new UTF8Encoding(false);

        if (args.Length < 3)
        {
            Console.Error.WriteLine("usage: RepReplay <定義のフォルダー> <dump.txt> <出力するフォルダー> [--png <ページ>] [--dpi n] [--pdf] [--biz]");
            return 2;
        }
        int pngPage = 0;
        float dpi = 150;
        bool pdf = false;
        for (int i = 3; i < args.Length; i++)
        {
            if (args[i] == "--png") { pngPage = int.Parse(args[++i], CultureInfo.InvariantCulture); }
            else if (args[i] == "--dpi") { dpi = float.Parse(args[++i], CultureInfo.InvariantCulture); }
            else if (args[i] == "--pdf") { pdf = true; }
            else if (args[i] == "--biz")
            {
                if (RepFontSubstitution.UseBizUd() == false)
                {
                    Console.Error.WriteLine("BIZ UD のフォント（BIZ UDゴシック と BIZ UD明朝）が、この PC にそろっていません。--biz は使えません。");
                    return 2;
                }
            }
            else { Console.Error.WriteLine("分からない指定です: " + args[i]); return 2; }
        }

        Dictionary<string, string> definitions = FindDefinitions(args[0]);
        Directory.CreateDirectory(args[2]);

        bool allOk = true;
        Dictionary<string, int> seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (ReportRecord record in ReadDump(args[1]))
        {
            int times;
            seen.TryGetValue(record.Name, out times);
            seen[record.Name] = ++times;
            string outName = (times == 1) ? record.Name : record.Name + "_" + times;

            try
            {
                // 同じ名前の帳票が、別の定義ファイルにもある（宛名ラベル）。記録にファイルの名前があれば、それを使う
                string definition;
                if (record.FileName != null)
                {
                    definition = Path.Combine(args[0], record.FileName);
                    // 記録は、C1 のとき（.flxr）に取った。同じ名前の .rep があれば、それを読む
                    string asRep = Path.ChangeExtension(definition, ".rep");
                    if (File.Exists(asRep) == true)
                    {
                        definition = asRep;
                    }
                }
                else if (definitions.TryGetValue(record.Name, out definition) == false)
                {
                    throw new FileNotFoundException("帳票の定義が、フォルダーにありません。");
                }
                List<RepPage> pages = Replay(RepLoader.Load(definition, record.Name), record);
                RepDrawList.Save(Path.Combine(args[2], outName + ".dl"), pages);
                Console.WriteLine(outName + ": " + pages.Count + " ページ、" + record.RowCount + " 行（1 ページ " + record.MaxLine + " 行）");

                if (pdf == true)
                {
                    RepPrinter.SavePdf(pages, Path.Combine(args[2], outName + ".pdf"), outName);
                }
                if (pngPage >= 1 && pngPage <= pages.Count)
                {
                    using (Bitmap bitmap = RepRenderer.ToBitmap(pages[pngPage - 1], dpi))
                    {
                        bitmap.Save(Path.Combine(args[2], outName + ".p" + pngPage + ".png"), ImageFormat.Png);
                    }
                }
            }
            catch (Exception ex)
            {
                // 1 つの帳票で作れなくても、ほかの帳票は続ける
                Console.WriteLine(outName + ": 作れない: " + ex.Message);
                allOk = false;
            }
        }
        return allOk ? 0 : 1;
    }

    /// <summary>
    /// 記録の値を当てながら、エンジンにページを作らせる。
    /// </summary>
    private static List<RepPage> Replay(RepReport report, ReportRecord record)
    {
        RepBuilder builder = new RepBuilder(report);
        Dictionary<RepSectionType, int> counts = new Dictionary<RepSectionType, int>();

        builder.StartSection += delegate (object sender, RepEventArgs e)
        {
            int n;
            counts.TryGetValue(e.Section, out n);
            counts[e.Section] = n + 1;

            Pair pair = PairOf(record, e.Section, n);
            if (pair == null)
            {
                // 記録に無い区画（C1 が描かなかった区画）は、出さない
                report.Section(e.Section).Visible = false;
                return;
            }
            report.Section(e.Section).Visible = pair.Start.SectionVisible;
            foreach (FieldValue v in pair.Start.Fields)
            {
                RepField field = report.Fields[v.Name];
                field.Left = v.Left;
                field.Top = v.Top;
                field.Width = v.Width;
                field.Height = v.Height;
                field.Visible = v.Visible;
                ApplyText(field, v);
            }
        };
        builder.PrintSection += delegate (object sender, RepEventArgs e)
        {
            Pair pair = PairOf(record, e.Section, counts[e.Section] - 1);
            if (pair == null)
            {
                return;
            }
            foreach (FieldValue v in pair.Print.Fields)
            {
                ApplyText(report.Fields[v.Name], v);
            }
        };

        List<RepPage> pages = builder.Build(record.RowCount, record.MaxLine);

        // 記録の組を、すべて使ったかを確かめる（区画の回数が C1 と違えば、ここで分かる）
        foreach (KeyValuePair<RepSectionType, List<Pair>> kv in record.Pairs)
        {
            int used;
            counts.TryGetValue(kv.Key, out used);
            if (used != kv.Value.Count)
            {
                throw new InvalidDataException("区画の回数が、C1 と違います: " + kv.Key + "  C1 = " + kv.Value.Count + "  エンジン = " + used);
            }
        }
        return pages;
    }

    private static Pair PairOf(ReportRecord record, RepSectionType type, int index)
    {
        List<Pair> list;
        if (record.Pairs.TryGetValue(type, out list) == false || index >= list.Count)
        {
            return null;
        }
        return list[index];
    }

    private static void ApplyText(RepField field, FieldValue v)
    {
        RepTextField text = field as RepTextField;
        if (text == null || v.IsText == false)
        {
            return;
        }
        text.MarginLeft = v.MarginLeft;
        text.MarginTop = v.MarginTop;
        text.MarginRight = v.MarginRight;
        text.MarginBottom = v.MarginBottom;
        text.Font.Name = v.FontName;
        text.Font.Size = v.FontSize;
        text.Font.Bold = v.Bold;
        text.Font.Italic = v.Italic;
        text.Font.Underline = v.Underline;
        text.Align = v.Align;
        text.TextFitMode = v.TextFitMode;
        text.WordWrap = v.WordWrap;
        text.ForeColor = v.ForeColor;
        text.Text = v.Text;
    }

    /// <summary>
    /// フォルダーの中の定義ファイルから、帳票の名前 → ファイル の対応を作る。
    /// </summary>
    private static Dictionary<string, string> FindDefinitions(string folder)
    {
        Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
        List<string> files = new List<string>();
        // 同じ帳票が両方にあるときは、新しい帳票エンジンが読む .rep を使う（FMKaiin の .flxr は 2026-12-16 に消した。.flxr も読むのは、まだ .rep にしていない定義のフォルダーを REP_DEFS で指したときのため）
        files.AddRange(Directory.GetFiles(folder, "*.rep"));
        files.AddRange(Directory.GetFiles(folder, "*.flxr"));
        foreach (string file in files)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(file);
            foreach (XmlNode node in doc.SelectNodes("/Reports/Report/Name"))
            {
                if (map.ContainsKey(node.InnerText) == false)
                {
                    map.Add(node.InnerText, file);
                }
            }
        }
        return map;
    }

    /// <summary>
    /// 記録を、帳票 1 回分ずつ読む（行の多い帳票では大きなファイルになるので、1 回分ずつ返す）。
    /// </summary>
    private static IEnumerable<ReportRecord> ReadDump(string path)
    {
        ReportRecord record = null;
        Dictionary<RepSectionType, SectionRecord> lastStart = new Dictionary<RepSectionType, SectionRecord>();
        SectionRecord current = null;
        HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        int lineNo = 0;
        using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                lineNo++;
                if (line.Length == 0)
                {
                    continue;
                }
                string[] c = line.Split('\t');
                switch (c[0])
                {
                    case "REP":
                        if (record != null)
                        {
                            yield return record;
                        }
                        record = new ReportRecord();
                        record.Name = c[1];
                        record.MaxLine = int.Parse(c[2], CultureInfo.InvariantCulture);
                        record.RowCount = int.Parse(c[4], CultureInfo.InvariantCulture);
                        record.FileName = (c.Length > 5) ? c[5] : null;
                        lastStart.Clear();
                        current = null;
                        break;

                    case "PAGE":
                        current = null;
                        break;

                    case "SEC":
                        if (record == null)
                        {
                            throw new InvalidDataException(lineNo + " 行目: 区画の前に、帳票の行（REP）がありません。");
                        }
                        RepSectionType type = (RepSectionType)Enum.Parse(typeof(RepSectionType), c[2]);
                        current = new SectionRecord();
                        current.SectionVisible = c[4] == "1";
                        names.Clear();
                        if (c[1] == "S")
                        {
                            lastStart[type] = current;
                        }
                        else
                        {
                            SectionRecord start;
                            if (lastStart.TryGetValue(type, out start) == false)
                            {
                                throw new InvalidDataException(lineNo + " 行目: PrintSection の前に、同じ区画の StartSection がありません。");
                            }
                            List<Pair> list;
                            if (record.Pairs.TryGetValue(type, out list) == false)
                            {
                                list = new List<Pair>();
                                record.Pairs.Add(type, list);
                            }
                            list.Add(new Pair { Start = start, Print = current });
                        }
                        break;

                    case "T":
                    case "H":
                        if (current == null)
                        {
                            throw new InvalidDataException(lineNo + " 行目: 項目の前に、区画の行がありません。");
                        }
                        FieldValue v = new FieldValue();
                        v.IsText = c[0] == "T";
                        v.Name = string.Intern(c[1]);
                        if (names.Add(v.Name) == false)
                        {
                            // 名前で当てるので、同じ名前が 2 つある区画は、正しく再現できない
                            throw new InvalidDataException(lineNo + " 行目: 同じ区画に、同じ名前の項目が 2 つあります（" + v.Name + "）。");
                        }
                        v.Visible = c[2] == "1";
                        v.Left = Num(c[3]);
                        v.Top = Num(c[4]);
                        v.Width = Num(c[5]);
                        v.Height = Num(c[6]);
                        if (v.IsText == true)
                        {
                            v.MarginLeft = Num(c[7]);
                            v.MarginTop = Num(c[8]);
                            v.MarginRight = Num(c[9]);
                            v.MarginBottom = Num(c[10]);
                            v.FontName = string.Intern(c[11]);
                            v.FontSize = Num(c[12]);
                            v.Bold = c[13] == "1";
                            v.Italic = c[14] == "1";
                            v.Underline = c[15] == "1";
                            v.Align = (RepAlign)Enum.Parse(typeof(RepAlign), c[16]);
                            v.TextFitMode = (RepTextFitMode)Enum.Parse(typeof(RepTextFitMode), c[17]);
                            v.WordWrap = c[18] == "1";
                            v.ForeColor = Color.FromArgb(int.Parse(c[19], NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                            v.Text = Unescape(c.Length > 20 ? c[20] : "");
                        }
                        current.Fields.Add(v);
                        break;

                    default:
                        throw new InvalidDataException(lineNo + " 行目: 分からない行です（" + c[0] + "）。");
                }
            }
        }

        if (record == null)
        {
            throw new InvalidDataException("記録に、帳票の行（REP）がありません: " + path);
        }
        yield return record;
    }

    private static double Num(string text)
    {
        return double.Parse(text, CultureInfo.InvariantCulture);
    }

    /// <summary>記録の中の \t・\n・\r・\\ を、元の文字に戻す。</summary>
    private static string Unescape(string text)
    {
        if (text.IndexOf('\\') < 0)
        {
            return text;
        }
        StringBuilder sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch == '\\' && i + 1 < text.Length)
            {
                char next = text[++i];
                switch (next)
                {
                    case 't': sb.Append('\t'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    default: sb.Append(next); break;
                }
            }
            else
            {
                sb.Append(ch);
            }
        }
        return sb.ToString();
    }
}
