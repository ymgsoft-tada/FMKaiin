// make-qa-db.ps1 が読み込んで使う部品。引落データの行を作り、期待値を計算し、表の指紋を取る。
//
// 期待値は、DB に書いた定義（会員・会費設定・調整・会費マスター）から、product-model.md の決まりだけで計算する。
// アプリのコードは呼ばず、アプリが作った結果も読まない。
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

public class QaFee
{
	public int Id, Code, Type, Zokusei, Ifax, Bank, Shiten, KozaType;
	public string Name, KozaNo;
	public decimal[] Month = new decimal[13];
}

public class QaSetting { public QaFee Fee; public int Pay, Ikai; }
public class QaChosei { public QaFee Fee; public DateTime Ym; public decimal Cost; public int Pay; }

public class QaMember
{
	public int Id, Code, Zaiseki, Kikan;
	public string Name;
	public DateTime Join;
	public DateTime? Leave;
	public List<QaSetting> Settings = new List<QaSetting>();
	public List<QaChosei> Choseis = new List<QaChosei>();
}

public class QaRow
{
	public int Id, Pay;
	public QaMember Member;
	public QaFee Fee;
	public DateTime Ym;
	public decimal Cost;
	public string Memo = "";
}

public class QaDb
{
	const int Taikai = 3;
	const int Genkin = 9;
	const int KumiShimin = 11;
	const int BankIshishin = 2304;
	const int FeeOther = 200;

	readonly OleDbConnection cn;
	public Dictionary<int, QaFee> Fees = new Dictionary<int, QaFee>();
	public List<QaMember> Members = new List<QaMember>();
	readonly Dictionary<int, QaMember> byId = new Dictionary<int, QaMember>();
	readonly HashSet<int> shiminKikan = new HashSet<int>();
	readonly Dictionary<int, int> ifaxCode = new Dictionary<int, int>();

	/// <summary>月度ごとの行。Direct は DB に直接入れた月、App はアプリに作らせる月の正解</summary>
	public SortedDictionary<DateTime, List<QaRow>> Direct = new SortedDictionary<DateTime, List<QaRow>>();
	public SortedDictionary<DateTime, List<QaRow>> App = new SortedDictionary<DateTime, List<QaRow>>();
	int nextId = 1;

	public QaDb(OleDbConnection cn) { this.cn = cn; }

	static int I(object o) { return o == DBNull.Value ? 0 : Convert.ToInt32(o); }
	static decimal N(object o) { return o == DBNull.Value ? 0m : Convert.ToDecimal(o); }
	static DateTime First(DateTime d) { return new DateTime(d.Year, d.Month, 1); }

	IEnumerable<IDataRecord> Query(string sql)
	{
		using (OleDbCommand cmd = cn.CreateCommand())
		{
			cmd.CommandText = sql;
			using (OleDbDataReader rd = cmd.ExecuteReader())
			{
				while (rd.Read()) { yield return rd; }
			}
		}
	}

	/// <summary>期待値のもとになる定義を、DB から読む</summary>
	public void Load()
	{
		foreach (IDataRecord r in Query("SELECT * FROM t_kaihi"))
		{
			QaFee f = new QaFee();
			f.Id = I(r["ID_Kaihi"]); f.Code = I(r["CD_Kaihi"]); f.Type = I(r["Kaihi_KaihiType"]); f.Zokusei = I(r["Kaihi_Zokusei"]);
			f.Ifax = I(r["Kaihi_BankIfax"]); f.Bank = I(r["Kaihi_BankCode"]); f.Shiten = I(r["Kaihi_BankCodeShiten"]); f.KozaType = I(r["Kaihi_BankKozaType"]);
			f.Name = Convert.ToString(r["Kaihi_Name"]); f.KozaNo = Convert.ToString(r["Kaihi_BankKozaNo"]).Trim().TrimStart('0');
			for (int m = 1; m <= 12; m++) { f.Month[m] = N(r["Kaihi_GetsugakuCost" + m]); }
			Fees.Add(f.Id, f);
		}
		foreach (IDataRecord r in Query("SELECT * FROM t_kaiin ORDER BY CD_Kaiin"))
		{
			QaMember m = new QaMember();
			m.Id = I(r["ID_Kaiin"]); m.Code = I(r["CD_Kaiin"]); m.Zaiseki = I(r["Kaiin_TypeZaiseki"]); m.Kikan = I(r["ID_Iryokikan"]);
			m.Name = Convert.ToString(r["Kaiin_Name"]); m.Join = Convert.ToDateTime(r["Kaiin_DateNyukai"]);
			if (r["Kaiin_DateTaikai"] != DBNull.Value) { m.Leave = Convert.ToDateTime(r["Kaiin_DateTaikai"]); }
			Members.Add(m); byId.Add(m.Id, m);
		}
		foreach (IDataRecord r in Query("SELECT * FROM t_kaiin_kaihi ORDER BY ID_Auto"))
		{
			byId[I(r["ID_Kaiin"])].Settings.Add(new QaSetting { Fee = Fees[I(r["ID_Kaihi"])], Pay = I(r["KaihiShiharai"]), Ikai = I(r["KaihiTypeIkai"]) });
		}
		foreach (IDataRecord r in Query("SELECT * FROM t_kaiin_chosei ORDER BY ID_Auto"))
		{
			byId[I(r["ID_Kaiin"])].Choseis.Add(new QaChosei { Fee = Fees[I(r["ID_Kaihi"])], Ym = Convert.ToDateTime(r["KCS_DateYM"]), Cost = N(r["KCS_Cost"]), Pay = I(r["KCS_Shiharai"]) });
		}
		foreach (IDataRecord r in Query("SELECT k.ID_Iryokikan FROM t_iryokikan AS k INNER JOIN t_kumicd AS c ON k.IRK_KumiCode = c.ID_KumiCode WHERE c.CD_KumiCode = " + KumiShimin)) { shiminKikan.Add(I(r[0])); }
		foreach (IDataRecord r in Query("SELECT ID_iFax, CD_iFax FROM t_ifax")) { ifaxCode.Add(I(r[0]), I(r[1])); }
	}

	/// <summary>
	/// 1 か月分の引落の行を作る（product-model.md の「会費の計算の決まり」と「引落データの作成」）。
	/// includeBeforeJoin は、入会月より前の会員も作るか。アプリは作る（D-07 で要確認）。直接入れる月は、当時まだ登録されていないので作らない。
	/// </summary>
	List<QaRow> Make(DateTime ym, bool includeBeforeJoin)
	{
		List<QaRow> rows = new List<QaRow>();
		foreach (QaMember m in Members)
		{
			bool target = m.Zaiseki != Taikai || (m.Leave != null && ym <= First(m.Leave.Value));
			if (includeBeforeJoin == false && ym < First(m.Join)) { target = false; }

			List<QaRow> open = new List<QaRow>();
			if (target)
			{
				foreach (QaSetting s in m.Settings)
				{
					QaRow row = new QaRow { Member = m, Fee = s.Fee, Ym = ym, Cost = s.Fee.Month[ym.Month], Pay = s.Pay };
					rows.Add(row); open.Add(row);
				}
			}
			HashSet<int> done = new HashSet<int>();
			foreach (QaChosei c in m.Choseis.Where(x => x.Ym == ym))
			{
				QaRow hit = done.Contains(c.Fee.Id) ? null : open.FirstOrDefault(x => x.Fee.Id == c.Fee.Id);
				if (hit != null) { hit.Cost = c.Cost; hit.Pay = c.Pay; done.Add(c.Fee.Id); }
				else { rows.Add(new QaRow { Member = m, Fee = c.Fee, Ym = ym, Cost = c.Cost, Pay = c.Pay }); }
			}
		}
		return rows;
	}

	public void AddDirect(DateTime ym)
	{
		List<QaRow> rows = Make(ym, false);
		foreach (QaRow r in rows) { r.Id = nextId++; }
		Direct.Add(ym, rows);
	}

	public void AddApp(DateTime ym) { App.Add(ym, Make(ym, true)); }

	/// <summary>引落データの編集画面で、金額を直した形にする</summary>
	public void EditRow(DateTime ym, int memberCode, int feeCode, decimal cost, string memo)
	{
		QaRow r = Direct[ym].Single(x => x.Member.Code == memberCode && x.Fee.Code == feeCode);
		r.Cost = cost; r.Memo = memo;
	}

	/// <summary>引落データの編集画面で、行を足した形にする</summary>
	public void AppendRow(DateTime ym, int memberCode, int feeCode, decimal cost, int pay, string memo)
	{
		Direct[ym].Add(new QaRow { Id = nextId++, Member = Members.Single(x => x.Code == memberCode), Fee = Fees.Values.Single(x => x.Code == feeCode), Ym = ym, Cost = cost, Pay = pay, Memo = memo });
	}

	/// <summary>直接入れる月の行を、まとめて取り込むための CSV に書く。最終更新は、月度の 10 日の 10 時</summary>
	public int WriteDirectCsv(string file, int userId)
	{
		int n = 0;
		using (StreamWriter w = new StreamWriter(file, false, Encoding.GetEncoding(932)))
		{
			w.WriteLine("ID_Hikiotoshi,ID_Kaiin,ID_Kaihi,Hiki_DateYM,Hiki_Cost,Hiki_Memo,Hiki_Shiharai,LastUpdate,LastUpdateUser");
			foreach (List<QaRow> rows in Direct.Values)
			{
				foreach (QaRow r in rows)
				{
					w.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3:yyyy'/'MM'/'dd} 00:00:00,{4:0},{5},{6},{3:yyyy'/'MM}/10 10:00:00,{7}",
						r.Id, r.Member.Id, r.Fee.Id, r.Ym, r.Cost, r.Memo == "" ? "" : "\"" + r.Memo + "\"", r.Pay, userId));
					n++;
				}
			}
		}
		return n;
	}

	// ---- ここから期待値 ----

	static void Save(string dir, string name, string header, IEnumerable<string> lines)
	{
		File.WriteAllText(Path.Combine(dir, name), header + "\r\n" + string.Concat(lines.Select(x => x + "\r\n")), new UTF8Encoding(true));
	}

	static string Csv(params object[] v)
	{
		return string.Join(",", v.Select(o =>
		{
			string s = Convert.ToString(o, CultureInfo.InvariantCulture);
			if (o is DateTime) { s = ((DateTime)o).ToString("yyyy'/'MM", CultureInfo.InvariantCulture); }
			if (o is decimal) { s = ((decimal)o).ToString("0", CultureInfo.InvariantCulture); }
			return s.IndexOfAny(new char[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
		}).ToArray());
	}

	static bool Koza(int pay) { return pay >= 1 && pay <= 3; }
	static decimal Sum(IEnumerable<QaRow> rows, int pay) { return rows.Where(x => x.Pay == pay).Sum(x => x.Cost); }
	static int Pages(int lines, int max) { return (lines + max - 1) / max; }

	/// <param name="dir">書き出す先</param>
	/// <param name="detailFrom">会員ごと・会費ごとの明細を書き出す、最初の月度（負荷用を小さくするため）</param>
	/// <param name="years">年間の期待値を書き出す年</param>
	/// <param name="nendos">市民病院の請求の期待値を書き出す年度</param>
	public void WriteExpected(string dir, DateTime detailFrom, int[] years, int[] nendos)
	{
		var months = Direct.Select(x => new { Ym = x.Key, How = "直接", Rows = x.Value })
			.Concat(App.Select(x => new { Ym = x.Key, How = "アプリ", Rows = x.Value })).ToList();
		var detail = months.Where(x => x.Ym >= detailFrom).ToList();

		Save(dir, "hikiotoshi_month.csv", "月度,作り方,会員数,行数,合計,口座①,口座②,口座③,現金,FBの件数,FBの金額,0円の件数,マイナスの件数,マイナスの合計,支払方法なし", months.Select(x =>
		{
			var fb = x.Rows.Where(r => Koza(r.Pay)).GroupBy(r => r.Member.Id + "_" + r.Pay).Select(g => g.Sum(r => r.Cost)).ToList();
			return Csv(x.Ym, x.How, x.Rows.Select(r => r.Member.Id).Distinct().Count(), x.Rows.Count, x.Rows.Sum(r => r.Cost),
				Sum(x.Rows, 1), Sum(x.Rows, 2), Sum(x.Rows, 3), Sum(x.Rows, Genkin),
				fb.Count(c => c > 0), fb.Where(c => c > 0).Sum(), fb.Count(c => c == 0), fb.Count(c => c < 0), fb.Where(c => c < 0).Sum(), Sum(x.Rows, 0));
		}));

		Save(dir, "hikiotoshi_kaiin.csv", "月度,会員コード,氏名,行数,合計,口座①,口座②,口座③,現金,支払方法なし", detail.SelectMany(x => x.Rows.GroupBy(r => r.Member).OrderBy(g => g.Key.Code)
			.Select(g => Csv(x.Ym, g.Key.Code, g.Key.Name, g.Count(), g.Sum(r => r.Cost), Sum(g, 1), Sum(g, 2), Sum(g, 3), Sum(g, Genkin), Sum(g, 0)))));

		Save(dir, "hikiotoshi_kaihi.csv", "月度,会費コード,会費名,会費区分,会費属性,件数,金額,うち口座①～③", detail.SelectMany(x => x.Rows.GroupBy(r => r.Fee).OrderBy(g => g.Key.Code)
			.Select(g => Csv(x.Ym, g.Key.Code, g.Key.Name, g.Key.Type, g.Key.Zokusei, g.Count(), g.Sum(r => r.Cost), g.Where(r => Koza(r.Pay)).Sum(r => r.Cost)))));

		// 総合振込: 会費属性 × 振込先。属性の合算（26→25、34→33）と、0 円の行を出さないことは、製品の決まりを借りている
		Save(dir, "furikomi.csv", "月度,会費属性,銀行,支店,口座区分,口座番号,金額,手数料", detail.SelectMany(x => x.Rows.Where(r => Koza(r.Pay))
			.GroupBy(r =>
			{
				int z = r.Fee.Zokusei == 26 ? 25 : (r.Fee.Zokusei == 34 ? 33 : r.Fee.Zokusei);
				bool has = r.Fee.Bank != 0 && r.Fee.KozaNo != "";
				return new { Z = z, B = has ? r.Fee.Bank : 0, S = has ? r.Fee.Shiten : 0, T = has ? r.Fee.KozaType : 0, No = has ? r.Fee.KozaNo : "" };
			})
			.Where(g => g.Sum(r => r.Cost) != 0).OrderBy(g => g.Key.Z).ThenBy(g => g.Key.B).ThenBy(g => g.Key.S).ThenBy(g => g.Key.No, StringComparer.Ordinal)
			.Select(g => Csv(x.Ym, g.Key.Z, g.Key.B, g.Key.S, g.Key.T, g.Key.No, g.Sum(r => r.Cost), g.Key.B == 0 || g.Key.B == BankIshishin ? 0 : FeeOther))));

		Save(dir, "nofusho.csv", "月度,会費属性,行,会費コード,名称,1件の金額,会員数か件数,金額", detail.SelectMany(x => Nofusho(x.Ym, x.Rows)));

		// 徴収明細書: 直接入れた月だけの、暦年の実績
		string monthHead = string.Join(",", Enumerable.Range(1, 12).Select(m => m + "月").ToArray());
		Save(dir, "choshu_year.csv", "年,会員コード,支払方法," + monthHead + ",合計,うち在籍期間の中", years.SelectMany(y => Direct.Where(x => x.Key.Year == y).SelectMany(x => x.Value)
			.GroupBy(r => new { r.Member.Code, r.Pay }).OrderBy(g => g.Key.Code).ThenBy(g => g.Key.Pay)
			.Select(g => Csv(new object[] { y, g.Key.Code, g.Key.Pay }.Concat(Enumerable.Range(1, 12).Select(m => (object)g.Where(r => r.Ym.Month == m).Sum(r => r.Cost))).Concat(new object[] { g.Sum(r => r.Cost), g.Where(InTerm).Sum(r => r.Cost) }).ToArray()))));

		// 予定: 会費の計算（暦年）
		Save(dir, "yotei_year.csv", "年,会員コード," + monthHead + ",帳票の年額,Excelの年額", years.SelectMany(y => Members.Select(m =>
		{
			decimal[] rep = Enumerable.Range(1, 12).Select(i => Yotei(m, new DateTime(y, i, 1), false)).ToArray();
			decimal xls = Enumerable.Range(1, 12).Sum(i => Yotei(m, new DateTime(y, i, 1), true));
			return Csv(new object[] { y, m.Code }.Concat(rep.Cast<object>()).Concat(new object[] { rep.Sum(), xls }).ToArray());
		})));

		// 市民病院の請求（年度の 3 期。県医と市医。現金だけ）
		int[][] ki = { new int[] { 4, 5, 6, 7 }, new int[] { 8, 9, 10, 11 }, new int[] { 12, 1, 2, 3 } };
		List<string> shimin = new List<string>();
		foreach (int nendo in nendos)
		{
			for (int k = 0; k < 3; k++)
			{
				foreach (int ikai in new int[] { 2, 3 })
				{
					foreach (QaMember m in Members.Where(x => shiminKikan.Contains(x.Kikan) && (x.Zaiseki != Taikai || x.Leave != null)))
					{
						decimal?[] c = ki[k].Select(mm => Shimin(m, new DateTime(mm >= 4 ? nendo : nendo + 1, mm, 1), ikai)).ToArray();
						if (c.All(x => x == null)) { continue; }
						shimin.Add(Csv(new object[] { nendo, k + 1, ikai == 2 ? "県医" : "市医", m.Code, m.Name }.Concat(c.Select(x => x == null ? (object)"-" : x.Value)).Concat(new object[] { c.Sum(x => x ?? 0m) }).ToArray()));
					}
				}
			}
		}
		Save(dir, "shimin.csv", "年度,期,医会,会員コード,氏名,1か月目,2か月目,3か月目,4か月目,合計", shimin);

		Save(dir, "ifax.csv", "iFAXグループ,件数", Members.Where(m => m.Zaiseki != Taikai).SelectMany(m => m.Settings).Where(s => ifaxCode.ContainsKey(s.Fee.Ifax))
			.GroupBy(s => ifaxCode[s.Fee.Ifax]).OrderBy(g => g.Key).Select(g => Csv(g.Key, g.Count())));

		// 会員ごとのページ数。1 ページの行数は、製品の値を借りている
		Save(dir, "pages.csv", "月度,会員コード,行数,未入金者用請求書,会費月別内訳", detail.SelectMany(x => x.Rows.GroupBy(r => r.Member.Code).OrderBy(g => g.Key)
			.Select(g => Csv(x.Ym, g.Key, g.Count(), Pages(g.Count(), 10), Pages(g.Count(), 17)))));
		Save(dir, "pages_year.csv", "年,会員コード,会費の数,年会費内訳書,年間会費徴収予定表", years.SelectMany(y => Members.Select(m =>
		{
			int n = m.Settings.Count + m.Choseis.Where(c => c.Ym.Year == y && m.Settings.All(s => s.Fee.Id != c.Fee.Id)).Select(c => c.Fee.Id).Distinct().Count();
			return Csv(y, m.Code, n, Pages(n, 17), Pages(n, 15));
		})));

		Save(dir, "kensu.csv", "項目,件数", new string[]
		{
			Csv("会員", Members.Count),
			Csv("会員（在籍）", Members.Count(m => m.Zaiseki == 1)),
			Csv("会員（異動）", Members.Count(m => m.Zaiseki == 2)),
			Csv("会員（退会）", Members.Count(m => m.Zaiseki == Taikai)),
			Csv("会員一覧の初めの表示（退会を除く）", Members.Count(m => m.Zaiseki != Taikai)),
			Csv("会員の会費設定", Members.Sum(m => m.Settings.Count)),
			Csv("会費設定がいちばん多い会員の件数", Members.Max(m => m.Settings.Count)),
			Csv("会費額調整", Members.Sum(m => m.Choseis.Count)),
			Csv("引落データ（直接入れた分）", Direct.Values.Sum(x => x.Count)),
			Csv("会費マスター", Fees.Count),
			Csv("医療機関", Scalar("SELECT COUNT(*) FROM t_iryokikan")),
			Csv("医療機関（退会）", Scalar("SELECT COUNT(*) FROM t_iryokikan WHERE IRK_TaikaiKbn = False")),
			Csv("担当者", Scalar("SELECT COUNT(*) FROM t_tantosha")),
			Csv("異動情報", Scalar("SELECT COUNT(*) FROM t_kaiin_ido")),
			Csv("会員の診療科", Scalar("SELECT COUNT(*) FROM t_kaiin_shinryoka")),
			Csv("会員の学会", Scalar("SELECT COUNT(*) FROM t_kaiin_gakkai")),
			Csv("MAMISの取込履歴", Scalar("SELECT COUNT(*) FROM t_mamis_log")),
			Csv("MAMISの取込履歴の明細", Scalar("SELECT COUNT(*) FROM t_mamis_log_detail")),
		});
	}

	static bool InTerm(QaRow r)
	{
		QaMember m = r.Member;
		return r.Ym >= First(m.Join) && (m.Zaiseki != Taikai || m.Leave == null || r.Ym <= First(m.Leave.Value));
	}

	/// <summary>納付書の行（日医・県医・市医）。医師会会費は会費ごと、それ以外は名称と金額ごとにまとめる。会費設定に無い会費の調整だけの会員は、会員数に数えない</summary>
	static IEnumerable<string> Nofusho(DateTime ym, List<QaRow> rows)
	{
		foreach (int z in new int[] { 1, 2, 3 })
		{
			foreach (var g in rows.Where(r => r.Fee.Zokusei == z && r.Fee.Type == 1).GroupBy(r => r.Fee).OrderBy(g => g.Key.Code))
			{
				int n = g.Where(r => r.Member.Settings.Any(s => s.Fee.Id == r.Fee.Id)).Select(r => r.Member.Id).Distinct().Count();
				yield return Csv(ym, z, "会費", g.Key.Code, g.Key.Name, g.Key.Month[ym.Month], n, g.Sum(r => r.Cost));
			}
			foreach (var g in rows.Where(r => r.Fee.Zokusei == z && r.Fee.Type != 1 && r.Cost != 0).GroupBy(r => new { r.Fee.Name, r.Cost }).OrderBy(g => g.Key.Name, StringComparer.Ordinal).ThenBy(g => g.Key.Cost))
			{
				yield return Csv(ym, z, "調整金", "", g.Key.Name, g.Key.Cost, g.Count(), g.Sum(r => r.Cost));
			}
		}
	}

	/// <summary>予定の 1 か月分。調整があれば月額の代わりに使い、在籍期間の外でも数える。xls は、在籍区分を見ずに退会日だけで止める</summary>
	static decimal Yotei(QaMember m, DateTime ym, bool xls)
	{
		decimal total = m.Choseis.Where(c => c.Ym == ym).Sum(c => c.Cost);
		bool inTerm = ym >= First(m.Join) && (m.Leave == null || (xls == false && m.Zaiseki != Taikai) || ym <= First(m.Leave.Value));
		if (inTerm)
		{
			total += m.Settings.Where(s => m.Choseis.All(c => c.Ym != ym || c.Fee.Id != s.Fee.Id)).Sum(s => s.Fee.Month[ym.Month]);
		}
		return total;
	}

	static decimal? Shimin(QaMember m, DateTime ym, int ikai)
	{
		if (m.Join >= ym.AddMonths(1) || (m.Leave != null && m.Leave.Value < ym)) { return null; }
		decimal total = 0;
		foreach (QaSetting s in m.Settings.Where(x => x.Ikai == ikai))
		{
			List<QaChosei> c = m.Choseis.Where(x => x.Ym == ym && x.Fee.Id == s.Fee.Id).ToList();
			if (c.Count > 0) { total += c.Where(x => x.Pay == Genkin).Sum(x => x.Cost); }
			else if (s.Pay == Genkin) { total += s.Fee.Month[ym.Month]; }
		}
		return total;
	}

	// ---- ここから確かめ ----

	public object Scalar(string sql)
	{
		using (OleDbCommand cmd = cn.CreateCommand()) { cmd.CommandText = sql; return cmd.ExecuteScalar(); }
	}

	/// <summary>全部の表の、件数と中身の指紋。もう一度作って同じになるかを比べるのに使う</summary>
	public string[] Fingerprint()
	{
		List<string> list = new List<string>();
		DataTable tables = cn.GetSchema("Tables", new string[] { null, null, null, "TABLE" });
		foreach (string t in tables.Rows.Cast<DataRow>().Select(r => (string)r["TABLE_NAME"]).OrderBy(x => x, StringComparer.Ordinal))
		{
			int n = 0;
			using (SHA256 sha = SHA256.Create())
			{
				foreach (IDataRecord r in Query("SELECT * FROM [" + t + "] ORDER BY ID_Auto"))
				{
					StringBuilder b = new StringBuilder();
					for (int i = 0; i < r.FieldCount; i++)
					{
						object v = r.GetValue(i);
						string s = v == DBNull.Value ? "\u0001" : (v is DateTime ? ((DateTime)v).ToString("s", CultureInfo.InvariantCulture) : (v is decimal ? ((decimal)v).ToString("0.####", CultureInfo.InvariantCulture) : Convert.ToString(v, CultureInfo.InvariantCulture)));
						b.Append(s).Append('\u0002');
					}
					byte[] bytes = Encoding.UTF8.GetBytes(b.Append('\u0003').ToString());
					sha.TransformBlock(bytes, 0, bytes.Length, null, 0);
					n++;
				}
				sha.TransformFinalBlock(new byte[0], 0, 0);
				list.Add(t + "," + n + "," + BitConverter.ToString(sha.Hash).Replace("-", "").Substring(0, 16));
			}
		}
		return list.ToArray();
	}
}
