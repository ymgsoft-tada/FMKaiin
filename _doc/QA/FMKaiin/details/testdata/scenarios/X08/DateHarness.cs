// X08 の検査用。製品のコードは変えず、ビルド済みの FMKaiin.exe と scomset.dll を読み込んで、
// 「今日」を引数で受け取る関数・日付から計算する関数に、検査したい日付を渡して結果を出す。
// 使い方: DateHarness.exe <FMKaiin の bin\Debug のフォルダー>
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

static class DateHarness
{
    static Assembly app;
    static Assembly scom;
    static int ng = 0;

    static int Main(string[] args)
    {
        if (args.Length < 1 || string.IsNullOrWhiteSpace(args[0]) || !Directory.Exists(args[0]))
        {
            Console.Error.WriteLine("bin フォルダーを指定してください");
            return 2;
        }
        string bin = args[0];
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) =>
        {
            string p = Path.Combine(bin, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(p) ? Assembly.LoadFrom(p) : null;
        };
        scom = Assembly.LoadFrom(Path.Combine(bin, "scomset.dll"));
        app = Assembly.LoadFrom(Path.Combine(bin, "FMKaiin.exe"));

        Shoribi();
        Membership();
        Era();
        Parse();
        Console.WriteLine("NG=" + ng);
        return ng == 0 ? 0 : 1;
    }

    static void Check(string name, object got, object expect)
    {
        bool ok = Equals(got, expect);
        if (!ok) ng++;
        Console.WriteLine((ok ? "OK " : "NG ") + name + " => " + got + (ok ? "" : "  (期待 " + expect + ")"));
    }

    // 1. 送金指定日・処理日の初めの値（翌月 15 日。土日なら次の月曜）
    static void Shoribi()
    {
        Console.WriteLine("## 送金指定日 GetDefaultShoribi（2018/01～2031/12 の全月）");
        MethodInfo m = app.GetType("App.AppExcelFurikomiIrai").GetMethod("GetDefaultShoribi", BindingFlags.Public | BindingFlags.Static);
        int count = 0, bad = 0;
        for (var ym = new DateTime(2018, 1, 1); ym <= new DateTime(2031, 12, 1); ym = ym.AddMonths(1))
        {
            // 月分の欄は、今日の月の 1 日。月末・うるう日の今日でも 1 日になるので、1 日と末日の両方で試す
            foreach (DateTime today in new[] { ym, ym.AddMonths(1).AddDays(-1) })
            {
                DateTime first = (DateTime)app.GetType("App.AppSDate").GetMethod("ParseDateFirstDay", new[] { typeof(DateTime) }).Invoke(null, new object[] { today });
                DateTime got = (DateTime)m.Invoke(null, new object[] { first });
                DateTime exp = new DateTime(ym.AddMonths(1).Year, ym.AddMonths(1).Month, 15);
                if (exp.DayOfWeek == DayOfWeek.Saturday) exp = exp.AddDays(2);
                if (exp.DayOfWeek == DayOfWeek.Sunday) exp = exp.AddDays(1);
                count++;
                if (got != exp) { bad++; Check("shoribi " + today.ToString("yyyy/MM/dd"), got.ToString("yyyy/MM/dd"), exp.ToString("yyyy/MM/dd")); }
            }
        }
        Check("送金指定日 全 " + count + " 件の不一致", bad, 0);
        foreach (var t in new[] { new DateTime(2026, 12, 31), new DateTime(2027, 3, 31), new DateTime(2028, 2, 29), new DateTime(2019, 4, 30), new DateTime(2019, 5, 1) })
        {
            DateTime first = new DateTime(t.Year, t.Month, 1);
            DateTime got = (DateTime)m.Invoke(null, new object[] { first });
            Console.WriteLine("  例 今日 " + t.ToString("yyyy/MM/dd") + " → 月分 " + first.ToString("yyyy/MM") + " 処理日 " + got.ToString("yyyy/MM/dd ddd"));
        }
    }

    // 2. 在籍期間（退会日を含めて数え、民法の期間の数え方と同じになるか）
    static int RefMonths(DateTime f, DateTime to)
    {
        if (to < f) return 0;
        int n = 0;
        while (true)
        {
            int k = n + 1;
            DateTime mfirst = new DateTime(f.Year, f.Month, 1).AddMonths(k);
            DateTime end;
            if (f.Day <= DateTime.DaysInMonth(mfirst.Year, mfirst.Month))
                end = new DateTime(mfirst.Year, mfirst.Month, f.Day).AddDays(-1);
            else
                end = new DateTime(mfirst.Year, mfirst.Month, DateTime.DaysInMonth(mfirst.Year, mfirst.Month));
            if (end <= to) n = k; else break;
        }
        return n;
    }

    static void Membership()
    {
        Console.WriteLine("## 在籍期間 Kaiin.GetMembershipMonths(入会日, 今日または退会日)");
        MethodInfo m = app.GetType("App.Kaiin").GetMethod("GetMembershipMonths", BindingFlags.NonPublic | BindingFlags.Static, null, new[] { typeof(DateTime?), typeof(DateTime) }, null);
        int count = 0, bad = 0;
        var froms = new List<DateTime>();
        for (var d = new DateTime(2023, 12, 25); d <= new DateTime(2024, 3, 31); d = d.AddDays(1)) froms.Add(d);
        froms.Add(new DateTime(2019, 4, 30)); froms.Add(new DateTime(2019, 5, 1)); froms.Add(new DateTime(2023, 4, 1));
        foreach (DateTime f in froms)
        {
            for (var t = f.AddDays(-2); t <= f.AddYears(5).AddDays(40); t = t.AddDays(1))
            {
                int got = (int)m.Invoke(null, new object[] { (DateTime?)f, t });
                int exp = RefMonths(f, t);
                count++;
                if (got != exp) { bad++; if (bad <= 20) Check("months " + f.ToString("yyyy/MM/dd") + "～" + t.ToString("yyyy/MM/dd"), got, exp); }
            }
        }
        Check("在籍月数 全 " + count + " 件の不一致", bad, 0);
        foreach (var p in new[] {
            new[] { new DateTime(2024, 2, 29), new DateTime(2025, 2, 28) },
            new[] { new DateTime(2024, 2, 29), new DateTime(2028, 2, 28) },
            new[] { new DateTime(2024, 2, 29), new DateTime(2028, 2, 29) },
            new[] { new DateTime(2024, 1, 31), new DateTime(2024, 2, 29) },
            new[] { new DateTime(2023, 4, 1), new DateTime(2024, 3, 31) },
            new[] { new DateTime(2026, 12, 29), new DateTime(2026, 12, 29) },
            new[] { new DateTime(2019, 4, 30), new DateTime(2019, 5, 29) } })
        {
            int got = (int)m.Invoke(null, new object[] { (DateTime?)p[0], p[1] });
            Console.WriteLine("  例 " + p[0].ToString("yyyy/MM/dd") + "～" + p[1].ToString("yyyy/MM/dd") + " → " + (got / 12) + "年" + (got % 12) + "ヶ月");
        }
    }

    // 3. 元号の変わり目の表示（和暦の設定で）
    static void Era()
    {
        Console.WriteLine("## 和暦の表示 AppSDate（和暦の設定）");
        Type t = app.GetType("App.AppSDate");
        t.GetMethod("SetDispSeireki").Invoke(null, new object[] { false });
        foreach (var d in new[] { new DateTime(1989, 1, 7), new DateTime(1989, 1, 8), new DateTime(2019, 4, 30), new DateTime(2019, 5, 1), new DateTime(2019, 12, 31), new DateTime(2020, 1, 1) })
        {
            string ym = (string)t.GetMethod("GetYearMonth", new[] { typeof(DateTime) }).Invoke(null, new object[] { d });
            string y = (string)t.GetMethod("GetYear", new[] { typeof(DateTime) }).Invoke(null, new object[] { d });
            string dd = (string)t.GetMethod("GetDate", new[] { typeof(DateTime) }).Invoke(null, new object[] { d });
            Console.WriteLine("  " + d.ToString("yyyy/MM/dd") + " 年=" + y + " 年月=" + ym + " 日付=" + dd);
        }
        Check("2019/04/30 の年", (string)t.GetMethod("GetYear", new[] { typeof(DateTime) }).Invoke(null, new object[] { new DateTime(2019, 4, 30) }), "平成31");
        Check("2019/05/01 の年", (string)t.GetMethod("GetYear", new[] { typeof(DateTime) }).Invoke(null, new object[] { new DateTime(2019, 5, 1) }), "令和01");
        Check("1989/01/07 の年", (string)t.GetMethod("GetYear", new[] { typeof(DateTime) }).Invoke(null, new object[] { new DateTime(1989, 1, 7) }), "昭和64");
        Check("1989/01/08 の年", (string)t.GetMethod("GetYear", new[] { typeof(DateTime) }).Invoke(null, new object[] { new DateTime(1989, 1, 8) }), "平成01");
        t.GetMethod("SetDispSeireki").Invoke(null, new object[] { true });
    }

    // 4. 日付の欄で、年や月を省いて打ったときに「今日」から補う値
    static object Format(string name)
    {
        return Enum.Parse(scom.GetType("ComponentSUI.SDateFormat"), name);
    }

    static string P(string text, string fmt, bool jp, DateTime today, DateTime? prev)
    {
        Type st = scom.GetType("ComponentSUI.SDateText");
        MethodInfo m = st.GetMethod("TryParse", BindingFlags.Public | BindingFlags.Static | BindingFlags.NonPublic, null,
            new[] { typeof(string), scom.GetType("ComponentSUI.SDateFormat"), typeof(bool), typeof(DateTime), typeof(DateTime?), typeof(DateTime).MakeByRefType() }, null);
        object[] a = { text, Format(fmt), jp, today, prev, DateTime.MinValue };
        bool ok = (bool)m.Invoke(null, a);
        return ok ? ((DateTime)a[5]).ToString("yyyy/MM/dd") : "読めない";
    }

    static void Parse()
    {
        Console.WriteLine("## 省いた年・月の補い SDateText.TryParse（today を渡す）");
        var t0430 = new DateTime(2019, 4, 30); var t0501 = new DateTime(2019, 5, 1);
        var t1231 = new DateTime(2026, 12, 31); var t0101 = new DateTime(2027, 1, 1);
        var t2028 = new DateTime(2028, 2, 29); var t2027 = new DateTime(2027, 2, 28);
        // 年月日の欄
        Check("今日 2019/04/30 和暦で「1/5/1」", P("1/5/1", "YearMonthDay", true, t0430, null), "1989/05/01");
        Check("今日 2019/05/01 和暦で「1/5/1」", P("1/5/1", "YearMonthDay", true, t0501, null), "2019/05/01");
        Check("今日 2019/04/30 和暦で「31/4/30」", P("31/4/30", "YearMonthDay", true, t0430, null), "2019/04/30");
        Check("今日 2019/05/01 和暦で「31/4/30」（令和31年）", P("31/4/30", "YearMonthDay", true, t0501, null), "2049/04/30");
        Check("今日 2019/04/30 和暦で「4/30」", P("4/30", "YearMonthDay", true, t0430, null), "2019/04/30");
        Check("今日 2019/05/01 和暦で「4/30」", P("4/30", "YearMonthDay", true, t0501, null), "2019/04/30");
        Check("今日 2026/12/31 で「1/5」", P("1/5", "YearMonthDay", false, t1231, null), "2026/01/05");
        Check("今日 2027/01/01 で「12/28」", P("12/28", "YearMonthDay", false, t0101, null), "2027/12/28");
        Check("今日 2028/02/29 で「29」", P("29", "YearMonthDay", false, t2028, null), "2028/02/29");
        Check("今日 2027/02/28 で「29」", P("29", "YearMonthDay", false, t2027, null), "読めない");
        Check("今日 2027/02/28 で「2/29」", P("2/29", "YearMonthDay", false, t2027, null), "読めない");
        Check("今日 2028/02/29 で「2/29」", P("2/29", "YearMonthDay", false, t2028, null), "2028/02/29");
        // 年月の欄: 前の値の日を引き継がず、打った月の 1 日（台帳 QA-001 の「正しくは」。SDateText の PeriodEdge の既定は始まり）
        Check("年月 前の値 2028/02/29 に「2027/2」", P("2027/2", "YearMonth", false, t2028, new DateTime(2028, 2, 29)), "2027/02/01");
        Check("年月 前の値 2026/12/01 に「1」（今日 2027/01/01）", P("1", "YearMonth", false, t0101, new DateTime(2026, 12, 1)), "2027/01/01");
        Check("年月 前の値 2026/12/01 に「1」（今日 2026/12/31）", P("1", "YearMonth", false, t1231, new DateTime(2026, 12, 1)), "2026/01/01");
        // 年の欄（初めの値が今日そのままの画面: 会費年間内訳・年間会費徴収明細）: 前の値の月日を引き継がず、打った年の 1 月 1 日（同じ根拠。
        // 年の終わりにする画面は、欄の PeriodEdge で決める。ここでは既定の始まり）。元号の年は、その年の西暦の 1 月 1 日（表示は年の終わりの元号）
        Check("年 前の値 2028/02/29 に「2027」", P("2027", "Year", false, t2028, new DateTime(2028, 2, 29)), "2027/01/01");
        Check("年 前の値 2019/04/30（今日）に「2019」", P("2019", "Year", false, t0430, t0430), "2019/01/01");
        Check("年 前の値 2019/05/01（今日）に「2019」", P("2019", "Year", false, t0501, t0501), "2019/01/01");
        Check("年 前の値 2026/12/29 に「H31」", P("H31", "Year", true, new DateTime(2026, 12, 29), new DateTime(2026, 12, 29)), "2019/01/01");
        Check("年 前の値 2026/03/10 に「R1」", P("R1", "Year", true, new DateTime(2026, 3, 10), new DateTime(2026, 3, 10)), "2019/01/01");
    }
}
