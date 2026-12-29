// DbDump.exe <db> <out.tsv> [DB のパスワード。検査用 DB は make-qa-db.ps1 の既定値]  全部の表を、表の名前と主な並び（全部の列の文字の順）で 1 つのファイルに書く
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Globalization;
using System.IO;
using System.Text;
internal static class DbDump
{
	static string F(object v)
	{
		if (v == null || v is DBNull) { return "<null>"; }
		if (v is DateTime) { return ((DateTime)v).ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture); }
		if (v is byte[]) { return "0x" + BitConverter.ToString((byte[])v); }
		if (v is double) { return ((double)v).ToString("R", CultureInfo.InvariantCulture); }
		if (v is float) { return ((float)v).ToString("R", CultureInfo.InvariantCulture); }
		return Convert.ToString(v, CultureInfo.InvariantCulture).Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n");
	}
	static int Main(string[] a)
	{
		using (OleDbConnection cn = new OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Mode=Read;Data Source=" + a[0] + (a.Length > 2 ? ";Jet OLEDB:Database Password=" + a[2] : "")))
		using (StreamWriter w = new StreamWriter(a[1], false, new UTF8Encoding(false)))
		{
			cn.Open();
			DataTable cols = cn.GetOleDbSchemaTable(OleDbSchemaGuid.Columns, null);
			List<string> names = new List<string>();
			foreach (DataRow r in cn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, new object[] { null, null, null, "TABLE" }).Rows) { names.Add((string)r["TABLE_NAME"]); }
			names.Sort(StringComparer.Ordinal);
			foreach (string n in names)
			{
				foreach (DataRow c in cols.Select("TABLE_NAME = '" + n + "'", "ORDINAL_POSITION"))
				{
					w.Write("COL\t" + n + "\t" + c["COLUMN_NAME"] + "\t" + c["DATA_TYPE"] + "\t" + F(c["CHARACTER_MAXIMUM_LENGTH"]) + "\n");
				}
				DataTable t = new DataTable();
				new OleDbDataAdapter("SELECT * FROM [" + n + "]", cn).Fill(t);
				List<string> h = new List<string>();
				foreach (DataColumn c in t.Columns) { h.Add(c.ColumnName); }
				w.Write("TAB\t" + n + "\t" + t.Rows.Count + "\n");
				w.Write("HDR\t" + n + "\t" + string.Join("\t", h.ToArray()) + "\n");
				List<string> rows = new List<string>();
				foreach (DataRow r in t.Rows)
				{
					string[] v = new string[t.Columns.Count];
					for (int i = 0; i < v.Length; i++) { v[i] = F(r[i]); }
					rows.Add("ROW\t" + n + "\t" + string.Join("\t", v) + "\n");
				}
				int key = t.Columns.IndexOf("ID_Auto");
				if (key >= 0) { rows.Sort((x, y) => long.Parse(x.Split('\t')[2 + key]).CompareTo(long.Parse(y.Split('\t')[2 + key]))); }
				else { rows.Sort(StringComparer.Ordinal); }
				foreach (string r in rows) { w.Write(r); }
			}
		}
		return 0;
	}
}
