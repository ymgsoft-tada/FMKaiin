// 検査用の DB（Jet）を、アプリの外から読む・鍵をかける小さな道具（32 ビット）。
//   QaJet dump <DB> <パスワード> <出力.tsv> <SELECT 文>
//   QaJet lock <DB> <パスワード> <始める合図のファイル> <終える合図のファイル> <鍵をかける更新の SQL> [最長の秒]
//     合図のファイルができたら、トランザクションの中で SQL を実行して鍵をかけ、終わりの合図（または最長の秒）で取り消す。DB の中身は変えない
// 使うのは検査用の写しだけ。画面は出さないが、決まりに合わせて QaHidden.exe から動かす。
using System;
using System.Data.OleDb;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

static class QaJet
{
	static OleDbConnection Open(string db, string pw)
	{
		OleDbConnection cn = new OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + db + ";OLE DB Services=-4;Jet OLEDB:Database Password=" + pw);
		cn.Open();
		return cn;
	}

	static string F(object o)
	{
		if (o == DBNull.Value) { return "NULL"; }
		if (o is DateTime) { return ((DateTime)o).ToString("yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture); }
		if (o is decimal) { return ((decimal)o).ToString("0.####", CultureInfo.InvariantCulture); }
		return Convert.ToString(o, CultureInfo.InvariantCulture).Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n");
	}

	static int Main(string[] a)
	{
		if (a[0] == "dump")
		{
			using (OleDbConnection cn = Open(a[1], a[2]))
			using (OleDbCommand c = new OleDbCommand(a[4], cn))
			using (OleDbDataReader r = c.ExecuteReader())
			using (StreamWriter w = new StreamWriter(a[3], false, new UTF8Encoding(false)))
			{
				w.Write(string.Join("\t", Enumerable.Range(0, r.FieldCount).Select(i => r.GetName(i)).ToArray()) + "\n");
				while (r.Read()) { w.Write(string.Join("\t", Enumerable.Range(0, r.FieldCount).Select(i => F(r[i])).ToArray()) + "\n"); }
			}
			return 0;
		}
		DateTime limit = DateTime.Now.AddMinutes(240);
		while (!File.Exists(a[3])) { if (DateTime.Now > limit) { Console.WriteLine("合図が来ない"); return 1; } Thread.Sleep(50); }
		using (OleDbConnection cn = Open(a[1], a[2]))
		{
			OleDbTransaction t = cn.BeginTransaction();
			using (OleDbCommand c = new OleDbCommand(a[5], cn, t)) { Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " 鍵をかけた。行数 " + c.ExecuteNonQuery()); }
			DateTime end = DateTime.Now.AddSeconds(a.Length > 6 ? int.Parse(a[6]) : 120);
			while (!File.Exists(a[4]) && DateTime.Now < end) { Thread.Sleep(50); }
			t.Rollback();
			Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " 鍵を外した");
		}
		return 0;
	}
}
