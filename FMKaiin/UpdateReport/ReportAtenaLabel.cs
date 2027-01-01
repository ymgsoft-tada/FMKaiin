using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ComponentPrint;
using ComponentDB;
using ComponentDebug;
using ComponentIO;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 宛名ラベル（12面は A4縦 2列×6段、20面は 4列×5段。用紙は Papers）の帳票処理
	/// </summary>
	class ReportAtenaLabel
	{
		/// <summary>
		/// 宛先の種類
		/// </summary>
		public enum eDest
		{
			/// <summary>会員（1人1枚）</summary>
			Kaiin,
			/// <summary>参加医会（医会ごとに1枚）</summary>
			Ikai,
			/// <summary>医療機関</summary>
			IryoKikan,
		}

		/// <summary>
		/// 用紙の種類
		/// </summary>
		public enum ePaper
		{
			/// <summary>12面（アスクル 399-8546。A4 縦、2列×6段、1枚 86.4×42.3mm）</summary>
			Label12,
			/// <summary>20面 余白なし（PLUS ME-511T。A4 横、4列×5段、1枚 74.25×42mm）</summary>
			Label20A,
			/// <summary>20面（PLUS ME-508T。A4 横、4列×5段、1枚 69.3×38mm）</summary>
			Label20B,
		}

		/// <summary>
		/// 用紙ごとの定義
		/// </summary>
		public class Paper
		{
			/// <summary>用紙の種類</summary>
			public ePaper Type;
			/// <summary>画面に表示する名称</summary>
			public string Name;
			/// <summary>レポートのファイル名</summary>
			public string FileName;
			/// <summary>1ページの段数</summary>
			public int MaxLine;
			/// <summary>1段の列数</summary>
			public int MaxCol;
		}

		//¶ 2026/12/14 CC 用紙の定義。並びは ePaper の順。20面は A4 を横向きに使う（縦向きではラベルの幅が 42mm／38mm になり、住所が入らない）
		//¶ 2026/12/14 CC 20面のレポートは、12面と同じレポート名・欄名で、列の番号（末尾の 0～3）だけが増える
		public static readonly Paper[] Papers =
		{
			new Paper() { Type = ePaper.Label12,  Name = "12面（アスクル 399-8546）",       FileName = ReportProp.CRepAtenaLabelFilename, MaxLine = 6, MaxCol = 2 },
			//¶ 2026/12/16 CC 定義ファイルの拡張子を .flxr から .rep に変えた（新しい帳票エンジンが読むファイル。.flxr は、同じ日に消した）
			new Paper() { Type = ePaper.Label20A, Name = "20面 余白なし（PLUS ME-511T）", FileName = "AtenaLabel20A.rep",              MaxLine = 5, MaxCol = 4 },
			new Paper() { Type = ePaper.Label20B, Name = "20面（PLUS ME-508T）",          FileName = "AtenaLabel20B.rep",              MaxLine = 5, MaxCol = 4 },
		};

		/// <summary>
		/// 用紙の定義を取得する
		/// </summary>
		public static Paper GetPaper(ePaper type)
		{
			return Papers.First(x => x.Type == type);
		}

		/// <summary>
		/// 宛名ラベルの出力条件
		/// </summary>
		public class Joken
		{
			/// <summary>宛先</summary>
			public eDest Dest = eDest.Kaiin;
			/// <summary>会員コード（開始）。null は指定なし</summary>
			public int? KaiinCdFrom = null;
			/// <summary>会員コード（終了）。null は指定なし</summary>
			public int? KaiinCdTo = null;
			/// <summary>会員区分。null はすべて</summary>
			public int? KaiinKbn = null;
			/// <summary>出力する在籍区分</summary>
			public List<int> Zaiseki = new List<int>();
			/// <summary>出力する会員区分。null はすべて（区分が未登録の会員も含む）</summary>
			public List<int> KaiinKbns = null;
			/// <summary>true:文書送付先にかかわらず、所属医療機関の住所で出す（所属医療機関が無い会員は自宅）</summary>
			public bool AllShisetsu = false;
			/// <summary>出力する参加医会（会費属性）</summary>
			public List<int> Zokusei = new List<int>();
			/// <summary>true:出力する参加医会のすべてに所属する会員だけ false:いずれかに所属する会員</summary>
			public bool IkaiAll = false;
			/// <summary>この参加医会（会費属性）に所属する会員は出さない</summary>
			public List<int> ZokuseiExcept = new List<int>();
			/// <summary>医療機関コード（開始）。null は指定なし</summary>
			public int? IryoCdFrom = null;
			/// <summary>医療機関コード（終了）。null は指定なし</summary>
			public int? IryoCdTo = null;
			/// <summary>退会した医療機関を除く</summary>
			public bool ExceptTaikai = true;
			/// <summary>用紙の種類</summary>
			public ePaper Paper = ePaper.Label12;
			/// <summary>印字開始位置の行（1～用紙の段数）</summary>
			public int StartRow = 1;
			/// <summary>印字開始位置の列（1～用紙の列数）</summary>
			public int StartCol = 1;
			/// <summary>繰返し枚数（1～）</summary>
			public int Copies = 1;
		}

		//¶ 2026/12/14 CC レポートのファイルは、用紙で変わる（CreateView で決まる）
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepAtenaLabelFilename}";
		private DBView outView;

		//¶ 2026/11/28 CC 1ページの段数と列数。Detail セクション1つがラベル1段（左右2枚）
		//¶ 2026/12/14 CC 用紙で変わるので、定数をやめた（CreateView で決まる。初期値は12面）
		private int MAX_LINE = 6;
		private int MAX_COL = 2;

		//¶ 2026/11/28 CC 出力用テーブルの列名。末尾に列番号（0:左 1:右）を付けて使う
		private const string F_Post = "Post";
		private const string F_AddA = "AddA";
		private const string F_AddB = "AddB";
		private const string F_Shisetsu = "Shisetsu";
		private const string F_Name = "Name";
		private const string F_Code = "Code";
		private static readonly string[] F_All = { F_Post, F_AddA, F_AddB, F_Shisetsu, F_Name, F_Code };

		//¶ 2026/11/28 CC レポートの欄名（末尾の列番号を除いた部分）。XRep_AtenaLabel.cs の定数と対応する
		private static readonly Dictionary<string, string> fldNames = new Dictionary<string, string>()
		{
			{ F_Post,     CRepAtenaLabel.FFldPost0.TrimEnd('0') },
			{ F_AddA,     CRepAtenaLabel.FFldAddA0.TrimEnd('0') },
			{ F_AddB,     CRepAtenaLabel.FFldAddB0.TrimEnd('0') },
			{ F_Shisetsu, CRepAtenaLabel.FFldShisetsu0.TrimEnd('0') },
			{ F_Name,     CRepAtenaLabel.FFldName0.TrimEnd('0') },
			{ F_Code,     CRepAtenaLabel.FFldCode0.TrimEnd('0') },
		};

		/// <summary>
		/// ラベル1枚分の印字内容
		/// </summary>
		private class LabelData
		{
			public string Post = "";
			public string AddA = "";
			public string AddB = "";
			public string Shisetsu = "";
			public string Name = "";
			public string Code = "";
		}

		/// <summary>
		/// 宛先1件分の内容。対象一覧の1行、ラベル1枚、CSV の1行に当たる
		/// </summary>
		public class Row
		{
			/// <summary>行を見分けるキー（会員または医療機関と、参加医会の組）。出力チェックの状態を覚えるのに使う</summary>
			public string Key = "";
			/// <summary>同じ会員（医療機関）の行で同じになるキー。重複を数えるのに使う</summary>
			public string OwnerKey = "";
			/// <summary>true:医療機関あて false:会員あて</summary>
			public bool IsIryoKikan = false;
			/// <summary>参加医会の名称（宛先が参加医会のときだけ）</summary>
			public string IkaiName = "";
			/// <summary>会員コード（6桁）</summary>
			public string KaiinCode = "";
			/// <summary>会員名（敬称なし）</summary>
			public string KaiinName = "";
			/// <summary>会員区分の名称</summary>
			public string KaiinKbn = "";
			/// <summary>会員情報の文書送付先（施設／自宅）</summary>
			public string Sofusaki = "";
			/// <summary>所属医療機関のコード（5桁）。医療機関あてのときは、その医療機関</summary>
			public string IryoCode = "";
			/// <summary>所属医療機関の通称。医療機関あてのときは、その医療機関</summary>
			public string IryoName = "";
			/// <summary>ラベルに使った住所（施設／自宅）</summary>
			public string Dest = "";
			/// <summary>郵便番号</summary>
			public string Post = "";
			/// <summary>住所1</summary>
			public string AddA = "";
			/// <summary>住所2</summary>
			public string AddB = "";
			/// <summary>ラベルに印字する医療機関名（通称）。自宅あては空</summary>
			public string Shisetsu = "";
			/// <summary>宛名（会員名）。医療機関あては空</summary>
			public string Atena = "";
			/// <summary>敬称（様／御中）</summary>
			public string Keisho = "";
			/// <summary>同じ会員（医療機関）の行の中での番号（1～）。画面が一覧を作るときに入れる。0 は未設定</summary>
			public int DupNo = 0;
			/// <summary>同じ会員（医療機関）の行の数。画面が一覧を作るときに入れる。0 は未設定</summary>
			public int DupCount = 0;
		}

		//¶ 2026/12/11 CC 一覧・CSV・ラベルで同じ文字を使う
		public const string DestShisetsu = "施設";
		public const string DestJitaku = "自宅";
		private const string KeishoKaiin = "様";
		private const string KeishoIryo = "御中";

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public ReportAtenaLabel()
		{
		}

		/// <summary>
		/// 出力条件に合う宛先を取得する
		/// </summary>
		/// <param name="joken">出力条件</param>
		public List<Row> GetRows(Joken joken)
		{
			switch (joken.Dest)
			{
				case eDest.IryoKikan:
					return getIryoKikan(joken);
				case eDest.Ikai:
					return getKaiin(joken, true);
				default:
					return getKaiin(joken, false);
			}
		}

		/// <summary>
		/// 出力条件から印刷用のビューを作成する
		/// </summary>
		/// <param name="joken">出力条件</param>
		/// <returns>宛先の件数（繰返し・空きラベルを含まない）</returns>
		public int CreateView(Joken joken)
		{
			return CreateView(joken, GetRows(joken));
		}

		/// <summary>
		/// 指定した宛先から印刷用のビューを作成する
		/// </summary>
		/// <param name="joken">出力条件（印字開始位置と繰返し枚数を使う）</param>
		/// <param name="rows">印字する宛先。この並びで印字する</param>
		/// <returns>宛先の件数（繰返し・空きラベルを含まない）</returns>
		public int CreateView(Joken joken, List<Row> rows)
		{
			List<LabelData> labels = rows.Select(x => toLabel(x)).ToList();

			//¶ 2026/12/14 CC 用紙に合わせて、レポートのファイルと面付けを決める
			Paper paper = GetPaper(joken.Paper);
			ReportFile = $"{AppConst.ReportFolder}{paper.FileName}";
			MAX_LINE = paper.MaxLine;
			MAX_COL = paper.MaxCol;

			// 出力用テーブルの作成
			DataTable dt = new DataTable();
			for (int col = 0; col < MAX_COL; col++)
			{
				foreach (string f in F_All)
				{
					dt.Columns.Add(f + col, typeof(string));
				}
			}
			outView = new DBView(dt);
			if (labels.Count == 0)
			{
				return 0;
			}

			//¶ 2026/11/28 CC 印字開始位置より前は空きラベルにし、繰返し枚数の分だけ同じ宛先を続ける
			List<LabelData> cells = new List<LabelData>();
			int skip = (joken.StartRow - 1) * MAX_COL + (joken.StartCol - 1);
			for (int i = 0; i < skip; i++)
			{
				cells.Add(new LabelData());
			}
			foreach (LabelData label in labels)
			{
				for (int i = 0; i < joken.Copies; i++)
				{
					cells.Add(label);
				}
			}
			//¶ 2026/11/28 CC ページの途中で終わるときは、ページ末尾まで空きラベルで埋める
			while (cells.Count % (MAX_LINE * MAX_COL) != 0)
			{
				cells.Add(new LabelData());
			}

			// 1行＝ラベル1段（横に MAX_COL 枚。12面は 2枚、20面は 4枚）
			for (int i = 0; i < cells.Count; i += MAX_COL)
			{
				DataRow row = dt.NewRow();
				for (int col = 0; col < MAX_COL; col++)
				{
					LabelData c = cells[i + col];
					row[F_Post + col] = c.Post;
					row[F_AddA + col] = c.AddA;
					row[F_AddB + col] = c.AddB;
					row[F_Shisetsu + col] = c.Shisetsu;
					row[F_Name + col] = c.Name;
					row[F_Code + col] = c.Code;
				}
				dt.Rows.Add(row);
			}
			return labels.Count;
		}

		/// <summary>
		/// 印字するページ数を取得する（印字開始位置より前の空きラベルと、繰返し枚数を含めて数える）
		/// </summary>
		/// <param name="joken">出力条件（印字開始位置と繰返し枚数を使う）</param>
		/// <param name="count">宛先の件数</param>
		public static int GetPageCount(Joken joken, int count)
		{
			if (count <= 0)
			{
				return 0;
			}
			Paper paper = GetPaper(joken.Paper);
			int perPage = paper.MaxLine * paper.MaxCol;
			int skip = (joken.StartRow - 1) * paper.MaxCol + (joken.StartCol - 1);
			return (skip + count * joken.Copies + perPage - 1) / perPage;
		}

		/// <summary>
		/// 宛先1件を、ラベル1枚分の印字内容にする
		/// </summary>
		LabelData toLabel(Row row)
		{
			LabelData label = new LabelData();
			label.Post = row.Post;
			//¶ 2027/01/01 CC 住所の欄は 1 行なので、改行の後ろが出なかった。改行は空白に替える（QA-136）。一覧と CSV に出す値（Row）は変えない
			label.AddA = toOneLine(row.AddA);
			label.AddB = toOneLine(row.AddB);
			if (row.IsIryoKikan == true)
			{
				//¶ 2026/12/11 CC 通称が未登録の医療機関は、名称の行を空のままにする（「御中」だけを印字しない）
				label.Shisetsu = (row.Shisetsu.Length > 0) ? $"{row.Shisetsu} {row.Keisho}" : "";
				//¶ 2026/11/28 CC 現行の帳票に合わせ、医療機関コードは会員の氏名の行（名称の次の行）に印字する
				label.Name = row.IryoCode;
			}
			else
			{
				label.Shisetsu = row.Shisetsu;
				label.Name = $"{row.Atena} {row.Keisho}";
				label.Code = row.KaiinCode;
			}
			return label;
		}

		//¶ 2027/01/01 CC 追加（QA-136）
		/// <summary>
		/// 改行（CRLF・LF・CR）を空白 1 つに替えて、1 行にする。続いた改行、改行の前後の空白、先頭と末尾の改行で、空白を増やさない。
		/// 改行の無い文字は、そのまま返す
		/// </summary>
		string toOneLine(string text)
		{
			char[] newLines = { '\r', '\n' };
			if (text.IndexOfAny(newLines) < 0)
			{
				return text;
			}
			return string.Join(" ", text.Split(newLines).Select(x => x.Trim()).Where(x => x.Length > 0));
		}

		/// <summary>
		/// 会員ごとの、所属している参加医会（会費属性）を取得する
		/// </summary>
		/// <returns>会員ID → 会費属性の集まり。参加医会が1つも無い会員は含まない</returns>
		Dictionary<int, HashSet<int>> getIkaiOfKaiin()
		{
			string tkk = TableProp.t_kaiin_kaihi;
			string th = TableProp.t_kaihi;

			string sql = $"SELECT {tkk}.{t_kaiin_kaihi.FID_Kaiin}, {th}.{t_kaihi.FKaihi_Zokusei} " +
						 $"FROM {tkk} " +
						 $"INNER JOIN {th} ON {tkk}.{t_kaiin_kaihi.FID_Kaihi} = {th}.{t_kaihi.FID_Kaihi} " +
						 $"WHERE ({tkk}.{t_kaiin_kaihi.FKaihiTypeIkai} = {(int)eTypeIkai.Etc})";

			Dictionary<int, HashSet<int>> dic = new Dictionary<int, HashSet<int>>();
			DataTable dt = AppGlobal.DB.FillQuery(sql);
			foreach (DataRow row in dt.Rows)
			{
				int id = Cast.Int(row[t_kaiin_kaihi.FID_Kaiin]);
				if (dic.ContainsKey(id) == false)
				{
					dic.Add(id, new HashSet<int>());
				}
				dic[id].Add(Cast.Int(row[t_kaihi.FKaihi_Zokusei]));
			}
			return dic;
		}

		/// <summary>
		/// 会員の宛先を取得する
		/// </summary>
		/// <param name="joken">出力条件</param>
		/// <param name="byIkai">true:参加医会ごとに1枚 false:1人1枚</param>
		List<Row> getKaiin(Joken joken, bool byIkai)
		{
			List<Row> rows = new List<Row>();
			//¶ 2026/11/28 CC 在籍区分・参加医会のチェックが1つも無いときは対象なし（IN () は SQL エラーになる）
			if (joken.Zaiseki.Count == 0)
			{
				return rows;
			}
			if (byIkai == true && joken.Zokusei.Count == 0)
			{
				return rows;
			}
			if (joken.KaiinKbns != null && joken.KaiinKbns.Count == 0)
			{
				return rows;
			}

			string tk = TableProp.t_kaiin;
			string ti = TableProp.t_iryokikan;
			string tkk = TableProp.t_kaiin_kaihi;
			string th = TableProp.t_kaihi;

			//¶ 2026/11/28 CC 複数テーブルに同名の列（ID_Kaiin 等）があるため「*」は使わず、必要な列だけを明示する
			//¶ 2026/12/11 CC 医療機関の名称は、正式名ではなく通称を使う（正式名は長いため。2026/12/10 の打合せ）
			string sql = $"SELECT " +
						 $"{tk}.{t_kaiin.FID_Kaiin}, " +
						 $"{tk}.{t_kaiin.FCD_Kaiin}, " +
						 $"{tk}.{t_kaiin.FKaiin_Name}, " +
						 $"{tk}.{t_kaiin.FKaiin_TypeKaiin}, " +
						 $"{tk}.{t_kaiin.FKaiin_Post}, " +
						 $"{tk}.{t_kaiin.FKaiin_Addr1}, " +
						 $"{tk}.{t_kaiin.FKaiin_Addr2}, " +
						 $"{tk}.{t_kaiin.FKaiin_BunshoSofusaki}, " +
						 $"{ti}.{t_iryokikan.FIRK_Code}, " +
						 $"{ti}.{t_iryokikan.FIRK_Tsusho}, " +
						 $"{ti}.{t_iryokikan.FIRK_Post}, " +
						 $"{ti}.{t_iryokikan.FIRK_Addr1}, " +
						 $"{ti}.{t_iryokikan.FIRK_Addr2} ";
			if (byIkai == true)
			{
				sql += $", {th}.{t_kaihi.FKaihi_Zokusei} " +
					   $"FROM (({tkk} " +
					   $"INNER JOIN {th} ON {tkk}.{t_kaiin_kaihi.FID_Kaihi} = {th}.{t_kaihi.FID_Kaihi}) " +
					   $"INNER JOIN {tk} ON {tkk}.{t_kaiin_kaihi.FID_Kaiin} = {tk}.{t_kaiin.FID_Kaiin}) " +
					   $"LEFT JOIN {ti} ON {tk}.{t_kaiin.FID_Iryokikan} = {ti}.{t_iryokikan.FID_Iryokikan} ";
			}
			else
			{
				sql += $"FROM {tk} " +
					   $"LEFT JOIN {ti} ON {tk}.{t_kaiin.FID_Iryokikan} = {ti}.{t_iryokikan.FID_Iryokikan} ";
			}

			sql += $"WHERE ({tk}.{t_kaiin.FKaiin_TypeZaiseki} IN ({string.Join(",", joken.Zaiseki)})) ";
			if (joken.KaiinCdFrom != null)
			{
				sql += $"AND ({tk}.{t_kaiin.FCD_Kaiin} >= {joken.KaiinCdFrom.Value}) ";
			}
			if (joken.KaiinCdTo != null)
			{
				sql += $"AND ({tk}.{t_kaiin.FCD_Kaiin} <= {joken.KaiinCdTo.Value}) ";
			}
			if (joken.KaiinKbn != null)
			{
				sql += $"AND ({tk}.{t_kaiin.FKaiin_TypeKaiin} = {joken.KaiinKbn.Value}) ";
			}
			if (joken.KaiinKbns != null)
			{
				sql += $"AND ({tk}.{t_kaiin.FKaiin_TypeKaiin} IN ({string.Join(",", joken.KaiinKbns)})) ";
			}
			if (byIkai == true)
			{
				//¶ 2026/11/28 CC 参加医会（医会区分:その他）の行だけを対象にし、チェックのある会費属性で絞る
				sql += $"AND ({tkk}.{t_kaiin_kaihi.FKaihiTypeIkai} = {(int)eTypeIkai.Etc}) " +
					   $"AND ({th}.{t_kaihi.FKaihi_Zokusei} IN ({string.Join(",", joken.Zokusei)})) " +
					   $"ORDER BY {th}.{t_kaihi.FKaihi_Zokusei}, {tk}.{t_kaiin.FCD_Kaiin}";
			}
			else
			{
				sql += $"ORDER BY {tk}.{t_kaiin.FCD_Kaiin}";
			}

			//¶ 2026/12/11 CC 「すべてに所属」と「この医会の会員を除く」は、会員ごとの参加医会を別に読んで判定する
			bool checkAll = (byIkai == true && joken.IkaiAll == true);
			bool checkExcept = (joken.ZokuseiExcept.Count > 0);
			Dictionary<int, HashSet<int>> dicIkai = null;
			if (checkAll == true || checkExcept == true)
			{
				dicIkai = getIkaiOfKaiin();
			}

			DataTable dt = AppGlobal.DB.FillQuery(sql);
			HashSet<string> keys = new HashSet<string>();
			foreach (DataRow row in dt.Rows)
			{
				int id = Cast.Int(row[t_kaiin.FID_Kaiin]);
				int zokusei = (byIkai == true) ? Cast.Int(row[t_kaihi.FKaihi_Zokusei]) : 0;

				if (dicIkai != null)
				{
					HashSet<int> own = null;
					dicIkai.TryGetValue(id, out own);
					if (checkExcept == true && own != null && joken.ZokuseiExcept.Any(x => own.Contains(x)) == true)
					{
						continue;
					}
					if (checkAll == true && (own == null || joken.Zokusei.All(x => own.Contains(x)) == false))
					{
						continue;
					}
				}

				Row r = new Row();
				r.OwnerKey = $"K{id}";
				r.Key = (byIkai == true) ? $"K{id}_{zokusei}" : $"K{id}";
				if (byIkai == true)
				{
					//¶ 2026/11/28 CC 同じ会費属性の会費を複数持つ会員は、その医会で1枚にまとめる
					if (keys.Add(r.Key) == false)
					{
						continue;
					}
					string ikaiName;
					if (enumKbn.DKaihiZokusei.TryGetValue(zokusei, out ikaiName) == true)
					{
						r.IkaiName = ikaiName;
					}
				}

				r.KaiinCode = Cast.String(row[t_kaiin.FCD_Kaiin]).PadLeft(6, '0');
				r.KaiinName = Cast.String(row[t_kaiin.FKaiin_Name]);
				string kbnName;
				if (enumKbn.DTypeKaiin.TryGetValue(Cast.Int(row[t_kaiin.FKaiin_TypeKaiin]), out kbnName) == true)
				{
					r.KaiinKbn = kbnName;
				}

				//¶ 2026/12/11 CC 所属医療機関の有無は、医療機関の行が結合できたかどうかで見る（通称は未登録のことがある）
				bool hasIrk = (row[t_iryokikan.FIRK_Code] != DBNull.Value);
				if (hasIrk == true)
				{
					r.IryoCode = Cast.String(row[t_iryokikan.FIRK_Code]).PadLeft(5, '0');
					r.IryoName = Cast.String(row[t_iryokikan.FIRK_Tsusho]);
				}

				//¶ 2026/11/28 CC 文書送付先が施設(true)なら所属医療機関の住所、自宅(false)なら会員の住所。
				//¶ 2026/11/28 CC 施設でも所属医療機関が無いときは会員の住所にする
				//¶ 2026/12/11 CC 「全て医療機関宛て」のときは、文書送付先にかかわらず所属医療機関の住所にする（会員情報は書き換えない）
				bool shisetsu = (row[t_kaiin.FKaiin_BunshoSofusaki] is bool) && ((bool)row[t_kaiin.FKaiin_BunshoSofusaki] == true);
				r.Sofusaki = (shisetsu == true) ? DestShisetsu : DestJitaku;
				if (hasIrk == true && (shisetsu == true || joken.AllShisetsu == true))
				{
					r.Dest = DestShisetsu;
					r.Post = Cast.String(row[t_iryokikan.FIRK_Post]);
					r.AddA = Cast.String(row[t_iryokikan.FIRK_Addr1]);
					r.AddB = Cast.String(row[t_iryokikan.FIRK_Addr2]);
					r.Shisetsu = r.IryoName;
				}
				else
				{
					r.Dest = DestJitaku;
					r.Post = Cast.String(row[t_kaiin.FKaiin_Post]);
					r.AddA = Cast.String(row[t_kaiin.FKaiin_Addr1]);
					r.AddB = Cast.String(row[t_kaiin.FKaiin_Addr2]);
				}
				r.Atena = r.KaiinName;
				r.Keisho = KeishoKaiin;
				rows.Add(r);
			}
			return rows;
		}

		/// <summary>
		/// 医療機関の宛先を取得する
		/// </summary>
		/// <param name="joken">出力条件</param>
		List<Row> getIryoKikan(Joken joken)
		{
			List<Row> rows = new List<Row>();
			string ti = TableProp.t_iryokikan;

			string sql = $"SELECT " +
						 $"{ti}.{t_iryokikan.FIRK_Code}, " +
						 $"{ti}.{t_iryokikan.FIRK_Tsusho}, " +
						 $"{ti}.{t_iryokikan.FIRK_Post}, " +
						 $"{ti}.{t_iryokikan.FIRK_Addr1}, " +
						 $"{ti}.{t_iryokikan.FIRK_Addr2}, " +
						 $"{ti}.{t_iryokikan.FIRK_TaikaiKbn} " +
						 $"FROM {ti} " +
						 $"WHERE (1 = 1) ";
			if (joken.IryoCdFrom != null)
			{
				sql += $"AND ({ti}.{t_iryokikan.FIRK_Code} >= {joken.IryoCdFrom.Value}) ";
			}
			if (joken.IryoCdTo != null)
			{
				sql += $"AND ({ti}.{t_iryokikan.FIRK_Code} <= {joken.IryoCdTo.Value}) ";
			}
			sql += $"ORDER BY {ti}.{t_iryokikan.FIRK_Code}";

			DataTable dt = AppGlobal.DB.FillQuery(sql);
			foreach (DataRow row in dt.Rows)
			{
				//¶ 2026/11/28 CC 退会区分は true:会員 false:退会（医療機関一覧表と同じ扱い）。未設定は退会とみなさない
				if (joken.ExceptTaikai == true)
				{
					if ((row[t_iryokikan.FIRK_TaikaiKbn] is bool) && ((bool)row[t_iryokikan.FIRK_TaikaiKbn] == false))
					{
						continue;
					}
				}

				Row r = new Row();
				r.IsIryoKikan = true;
				r.IryoCode = Cast.String(row[t_iryokikan.FIRK_Code]).PadLeft(5, '0');
				r.IryoName = Cast.String(row[t_iryokikan.FIRK_Tsusho]);
				r.Key = $"I{r.IryoCode}";
				r.OwnerKey = r.Key;
				r.Dest = DestShisetsu;
				r.Post = Cast.String(row[t_iryokikan.FIRK_Post]);
				r.AddA = Cast.String(row[t_iryokikan.FIRK_Addr1]);
				r.AddB = Cast.String(row[t_iryokikan.FIRK_Addr2]);
				r.Shisetsu = r.IryoName;
				r.Keisho = KeishoIryo;
				rows.Add(r);
			}
			return rows;
		}

		/// <summary>
		/// レポートの実行
		/// </summary>
		/// <param name="isDirect">true:直接印刷 false:プレビュー</param>
		public bool ReportExec(bool isDirect = false)
		{
			bool success = true;
			if (ComponentFile.FileIO.Exists(ReportFile) == false)
			{
				ErrLog.WriteLine("レポートファイルが見つかりません。");
				return false;
			}

			if (outView == null || outView.Count == 0)
			{
				//出力するデータがない
				AppMsgBox.Show(AppMsgBoxIndex.NoPrintData);
				return false;
			}

			RepReportInfo repinfo = new RepReportInfo
			(
				ReportFile,
				ReportProp.CRepAtenaLabel,
				//¶ 2026/12/15 CC 印刷ジョブ名に、帳票の名前を入れた（以前は空で、PDF の最初のファイル名が定義の中の英字の名前になっていた）
				"宛名ラベル",
				MAX_LINE,
				outView
			);

			repinfo.PrintSection += Repinfo_PrintSection;

			//直接印刷
			if (isDirect == true)
			{
				repinfo.LoadReport();
				repinfo.Print();
			}
			else
			{
				//プレビュー
				FormReportPreview2 frm = new FormReportPreview2();
				frm.Width = 1220;
				frm.SetReport(repinfo);
				frm.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
				frm.ShowDialog();
				if (frm.FormCloseReason == FormCloseReason.None)
				{
					success = false;
				}
				frm.Dispose();
			}
			return success;
		}

		private void Repinfo_PrintSection(object sender, RepReportEventArgs e)
		{
			if (e.Source.Section != RepSectionType.Detail)
			{
				return;
			}
			RepReport rep = (RepReport)sender;
			DataRow xrow = outView[(e.Page - 1) * MAX_LINE + e.Line].Row;

			for (int col = 0; col < MAX_COL; col++)
			{
				foreach (string f in F_All)
				{
					setFieldValue(rep, fldNames[f] + col, xrow[f + col]);
				}
			}
		}

		RepTextField getField(RepReport rep, string name)
		{
			if (rep == null)
			{
				ErrLog.Assert("rep is null");
				return null;
			}
			if (rep.Fields.Contains(name) == false)
			{
				ErrLog.Assert($"illegal field name '{name}'");
				return null;
			}
			if (!(rep.Fields[name] is RepTextField))
			{
				ErrLog.Assert($"not FlexReport's RepTextField '{name}'");
				return null;
			}
			return (RepTextField)rep.Fields[name];
		}

		void setFieldValue(RepReport rep, string fldname, object value)
		{
			RepTextField fld = getField(rep, fldname);
			if (fld != null)
			{
				fld.Text = Cast.String(value);
			}
			else
			{
				ErrLog.WriteLine($"レポートフィールド「{fldname}」は見つかりません。");
			}
		}
	}
}
