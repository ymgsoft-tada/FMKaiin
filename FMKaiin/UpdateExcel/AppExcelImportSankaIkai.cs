using ComponentIO;
using System;
using System.Collections.Generic;
using System.Data;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 参加医会・会費ごとの支払方法の取込（旧データ移行用）
	/// 参加医会のExcel（会員ごとの日医・県医・市医の会費と医会等会費）と、支払方法のCSV（会員コード・会費コード・支払方法）から、
	/// 会員の会費（t_kaiin_kaihi）を作り直す。Excelにある会員の会費はExcelの内容に入れ替え、Excelにない会員は変更しない。
	/// 会員が登録済みであること（先に会員を移行していること）が前提。
	/// </summary>
	public class AppExcelImportSankaIkai : AppExcelImport2
	{
		#region *** 見出し名 ***
		//¶ 2026/12/02 CC 半角カナ・全角数字は元ファイルの表記のまま。
		const string COL_Code = "会員ｺｰﾄﾞ";
		const string COL_Nichii = "日医会員区分";
		const string COL_Keni = "県医会員区分";
		const string COL_Shii = "市医会員区分";
		/// <summary>医会等会費の見出しの先頭（医会等会費１〜医会等会費20）</summary>
		const string COL_IkaiPrefix = "医会等会費";
		const string COL_Ikai1 = "医会等会費１";

		//¶ 2026/12/02 CC 支払方法のCSVの見出し名
		const string CSV_Kaiin = "会員コード";
		const string CSV_Kaihi = "会費コード";
		const string CSV_Shiharai = "支払方法";
		#endregion

		/// <summary>エラー・変更対象の会員を1件ずつログへ出す件数の上限（超えた分は件数だけ出す）</summary>
		const int LIST_LOG_MAX = 20;

		/// <summary>
		/// 支払方法のCSV（補助\支払方法.csv）のパス。必須。
		/// </summary>
		public string ShiharaiPath { get; set; }

		/// <summary>
		/// 会費1件分
		/// </summary>
		class KaihiItem
		{
			/// <summary>会費ID</summary>
			public int ID;
			/// <summary>医会区分（eTypeIkai）</summary>
			public int Type;
			/// <summary>支払方法（eShiharai）</summary>
			public int Shiharai;
		}

		/// <summary>
		/// 会員1人分
		/// </summary>
		class ImportRow
		{
			/// <summary>会員コード</summary>
			public int Code;
			/// <summary>会員ID</summary>
			public int ID;
			/// <summary>会費（Excelの並び順）</summary>
			public List<KaihiItem> Items = new List<KaihiItem>();
		}

		/// <summary>検証済みのデータ</summary>
		List<ImportRow> rows;

		/// <summary>登録済みの会員のうち、Excelにない会員の数</summary>
		int cntNotInExcel;

		/// <summary>
		/// 必須の見出し名
		/// </summary>
		protected override string[] RequiredColumns
		{
			get { return new string[] { COL_Code, COL_Nichii, COL_Keni, COL_Shii, COL_Ikai1 }; }
		}

		#region *** 検証 ***
		/// <summary>
		/// 読み込んだデータを検証します。
		/// </summary>
		protected override bool validateData()
		{
			rows = new List<ImportRow>();

			//¶ 2026/12/02 CC 支払方法（会員コード → 会費コード → 支払方法）
			Dictionary<int, Dictionary<int, int>> dicShiharai;
			if (loadShiharai(out dicShiharai) == false)
			{
				return false;
			}

			//¶ 2026/12/02 CC 登録済みの会員（会員コード → 会員ID）
			Dictionary<int, int> dicKaiin = new Dictionary<int, int>();
			foreach (DataRow row in AppGlobal.DB.GetFillTable(TableProp.t_kaiin).Rows)
			{
				int cd = Cast.Int(row[t_kaiin.FCD_Kaiin]);
				if (dicKaiin.ContainsKey(cd) == false)
				{
					dicKaiin.Add(cd, Cast.Int(row[t_kaiin.FID_Kaiin]));
				}
			}

			//¶ 2026/12/02 CC 医会等会費の列（見出しの並び順）
			List<string> colsIkai = new List<string>();
			foreach (DataColumn col in dtSrc.Columns)
			{
				if (col.ColumnName.StartsWith(COL_IkaiPrefix) == true)
				{
					colsIkai.Add(col.ColumnName);
				}
			}

			string[] colsIshikai = { COL_Nichii, COL_Keni, COL_Shii };
			int[] typesIshikai = { (int)eTypeIkai.Nichii, (int)eTypeIkai.Keni, (int)eTypeIkai.Shii };

			int cnt_error = 0;
			int cnt_nokaiin = 0;
			Dictionary<int, int> codes = new Dictionary<int, int>(); //¶ 2026/12/02 CC 会員コード → Excelの行番号

			foreach (DataRow src in dtSrc.Rows)
			{
				int rowno = getRowNo(src);
				ImportRow rec = new ImportRow();

				string code = getValue(src, COL_Code);
				if (int.TryParse(code, out rec.Code) == false || rec.Code <= 0)
				{
					Log.Apend(LogTable.eStatus.Error, $"{rowno}行目：会員コード「{code}」が正しくありません。");
					cnt_error++;
					continue;
				}

				string who = $"{rowno}行目（{rec.Code}）";

				if (codes.ContainsKey(rec.Code) == true)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：会員コードが{codes[rec.Code]}行目と重複しています。");
					cnt_error++;
					continue;
				}
				codes.Add(rec.Code, rowno);

				bool ok = true;

				if (dicKaiin.ContainsKey(rec.Code) == true)
				{
					rec.ID = dicKaiin[rec.Code];
				}
				else
				{
					//¶ 2026/12/02 CC 会員を移行する前に実行すると全員が該当するので、1件ずつ出すのは先頭の数件だけにする
					cnt_nokaiin++;
					if (cnt_nokaiin <= LIST_LOG_MAX)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：会員が登録されていません。");
					}
					ok = false;
				}

				//¶ 2026/12/02 CC 日医・県医・市医（必須）
				for (int i = 0; i < colsIshikai.Length; i++)
				{
					string cd = getValue(src, colsIshikai[i]).Trim();
					if (cd == "")
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：{colsIshikai[i]}が入力されていません。");
						ok = false;
						continue;
					}

					ok &= addItem(rec, who, colsIshikai[i], cd, typesIshikai[i], eTypeKaihi.Ishikai);
				}

				//¶ 2026/12/02 CC 医会等会費（入力のある列だけ）
				foreach (string col in colsIkai)
				{
					string cd = getValue(src, col).Trim();
					if (cd == "")
					{
						continue;
					}

					ok &= addItem(rec, who, col, cd, (int)eTypeIkai.Etc, eTypeKaihi.Ikai);
				}

				//¶ 2026/12/02 CC 支払方法（ExcelとCSVで会費の組が同じこと）
				if (ok == true)
				{
					ok = setShiharai(rec, who, dicShiharai);
				}

				if (ok == false)
				{
					cnt_error++;
					continue;
				}

				rows.Add(rec);
			}

			if (cnt_nokaiin > 0)
			{
				Log.Apend(LogTable.eStatus.Error, $"登録されていない会員が{cnt_nokaiin}人います。先に「会員」タブで会員を移行してください。");
			}

			//¶ 2026/12/02 CC CSVにあってExcelにない会員
			int cnt_csvonly = 0;
			foreach (int cd in dicShiharai.Keys)
			{
				if (codes.ContainsKey(cd) == false)
				{
					cnt_csvonly++;
					if (cnt_csvonly <= LIST_LOG_MAX)
					{
						Log.Apend(LogTable.eStatus.Error, $"支払方法のCSVの会員「{cd}」が、参加医会のExcelにありません。");
					}
				}
			}
			if (cnt_csvonly > 0)
			{
				Log.Apend(LogTable.eStatus.Error, $"支払方法のCSVにあって参加医会のExcelにない会員が{cnt_csvonly}人います。");
				cnt_error += cnt_csvonly;
			}

			//¶ 2026/12/02 CC 登録済みの会員のうち、Excelにない会員（変更しない）
			cntNotInExcel = 0;
			foreach (int cd in dicKaiin.Keys)
			{
				if (codes.ContainsKey(cd) == false)
				{
					cntNotInExcel++;
				}
			}

			return cnt_error == 0;
		}

		/// <summary>
		/// 会費コードを会費マスターで確かめて、会員の会費へ追加します。
		/// </summary>
		/// <param name="rec">会員</param>
		/// <param name="who">ログの先頭に付ける対象</param>
		/// <param name="col">見出し名</param>
		/// <param name="cd">会費コード</param>
		/// <param name="type">医会区分（eTypeIkai）</param>
		/// <param name="expect">会費マスターの会費区分として正しいもの</param>
		/// <returns>エラーなし：true</returns>
		bool addItem(ImportRow rec, string who, string col, string cd, int type, eTypeKaihi expect)
		{
			Kaihi kaihi = AppGlobal.Kaihis.GetCode(cd);
			if (kaihi == null)
			{
				Log.Apend(LogTable.eStatus.Error, $"{who}：{col}「{cd}」が会費マスターに登録されていません。");
				return false;
			}

			//¶ 2026/12/02 CC 会員画面は、医師会会費と医会会費を別の一覧で扱う。区分が違う会費を入れると画面で選べないのでエラーにする
			if (kaihi.XRow.Kaihi_KaihiType != expect)
			{
				Log.Apend(LogTable.eStatus.Error, $"{who}：{col}「{cd}」は、会費マスターの会費区分が違います。");
				return false;
			}

			foreach (KaihiItem item in rec.Items)
			{
				if (item.ID == kaihi.ID)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：{col}「{cd}」が同じ会員の中で重複しています。");
					return false;
				}
			}

			rec.Items.Add(new KaihiItem() { ID = kaihi.ID, Type = type });

			return true;
		}

		/// <summary>
		/// 会員の会費へ、CSVの支払方法をセットします。ExcelとCSVで会費の組が違う場合はエラーにします。
		/// </summary>
		/// <returns>エラーなし：true</returns>
		bool setShiharai(ImportRow rec, string who, Dictionary<int, Dictionary<int, int>> dicShiharai)
		{
			if (dicShiharai.ContainsKey(rec.Code) == false)
			{
				Log.Apend(LogTable.eStatus.Error, $"{who}：支払方法のCSVに会員がありません。");
				return false;
			}

			Dictionary<int, int> dic = dicShiharai[rec.Code];
			bool ok = true;

			foreach (KaihiItem item in rec.Items)
			{
				int cd = AppGlobal.Kaihis.Get(item.ID).CD;

				if (dic.ContainsKey(cd) == false)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：会費「{cd}」が支払方法のCSVにありません。");
					ok = false;
					continue;
				}

				item.Shiharai = dic[cd];
			}

			if (ok == true && dic.Count != rec.Items.Count)
			{
				Log.Apend(LogTable.eStatus.Error, $"{who}：会費の数が支払方法のCSVと合いません（Excel {rec.Items.Count}件、CSV {dic.Count}件）。");
				ok = false;
			}

			return ok;
		}

		/// <summary>
		/// 支払方法のCSVを読み込みます。
		/// </summary>
		/// <param name="dicShiharai">会員コード → 会費コード → 支払方法</param>
		/// <returns>エラーなし：true</returns>
		bool loadShiharai(out Dictionary<int, Dictionary<int, int>> dicShiharai)
		{
			dicShiharai = new Dictionary<int, Dictionary<int, int>>();

			string path = Cast.String(ShiharaiPath);
			if (path == "")
			{
				Log.Apend(LogTable.eStatus.Error, "支払方法のCSVが指定されていません。");
				return false;
			}

			DataTable dt;
			if (loadCsv(path, new string[] { CSV_Kaiin, CSV_Kaihi, CSV_Shiharai }, out dt) != eResult.Success)
			{
				Log.Apend(LogTable.eStatus.Error, $"支払方法のCSVを読み込めません。{path}");
				return false;
			}

			int cnt_error = 0;

			foreach (DataRow src in dt.Rows)
			{
				string who = $"支払方法のCSV {getRowNo(src)}行目";
				string kaiin = getValue(src, CSV_Kaiin).Trim();
				string kaihi = getValue(src, CSV_Kaihi).Trim();
				string shiharai = getValue(src, CSV_Shiharai).Trim();
				int cdKaiin;
				int cdKaihi;
				int val;

				if (int.TryParse(kaiin, out cdKaiin) == false || cdKaiin <= 0)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：会員コード「{kaiin}」が正しくありません。");
					cnt_error++;
					continue;
				}

				if (int.TryParse(kaihi, out cdKaihi) == false || cdKaihi <= 0)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：会費コード「{kaihi}」が正しくありません。");
					cnt_error++;
					continue;
				}

				//¶ 2026/12/02 CC 支払方法は eShiharai と同じ値（0=空、1=口座①、2=口座②、3=口座③、9=現金）
				if (int.TryParse(shiharai, out val) == false || Enum.IsDefined(typeof(eShiharai), val) == false)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：支払方法「{shiharai}」が正しくありません。");
					cnt_error++;
					continue;
				}

				if (dicShiharai.ContainsKey(cdKaiin) == false)
				{
					dicShiharai.Add(cdKaiin, new Dictionary<int, int>());
				}

				if (dicShiharai[cdKaiin].ContainsKey(cdKaihi) == true)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：会員「{kaiin}」の会費「{kaihi}」が重複しています。");
					cnt_error++;
					continue;
				}

				dicShiharai[cdKaiin].Add(cdKaihi, val);
			}

			if (cnt_error > 0)
			{
				return false;
			}

			Log.Apend(LogTable.eStatus.None, $"{path}を読み込みました。データ行：{dt.Rows.Count}件");

			return true;
		}
		#endregion

		#region *** 反映 ***
		/// <summary>
		/// 検証済みのデータをDBへ反映します。
		/// </summary>
		protected override bool updateData()
		{
			DataTable tbl = AppGlobal.DB.GetFillTable(TableProp.t_kaiin_kaihi);

			try
			{
				//¶ 2026/12/02 CC 登録済みの会費（会員ID → 行。登録順）
				Dictionary<int, List<DataRow>> dicOld = new Dictionary<int, List<DataRow>>();
				foreach (DataRow row in tbl.Rows)
				{
					if (row.RowState == DataRowState.Deleted)
					{
						continue;
					}

					int id = Cast.Int(row[t_kaiin_kaihi.FID_Kaiin]);
					if (dicOld.ContainsKey(id) == false)
					{
						dicOld.Add(id, new List<DataRow>());
					}
					dicOld[id].Add(row);
				}

				int cnt_update = 0;
				int cnt_same = 0;
				int cnt_rows = 0;
				Dictionary<int, int> cntShiharai = new Dictionary<int, int>();

				foreach (ImportRow rec in rows)
				{
					//¶ 2026/12/02 CC DBから読んだ行の並びは登録順と限らないので、オートナンバーで並べ直してから比べる
					List<DataRow> olds = dicOld.ContainsKey(rec.ID) ? sortByIdAuto(dicOld[rec.ID]) : new List<DataRow>();

					cnt_rows += rec.Items.Count;
					foreach (KaihiItem item in rec.Items)
					{
						cntShiharai[item.Shiharai] = (cntShiharai.ContainsKey(item.Shiharai) ? cntShiharai[item.Shiharai] : 0) + 1;
					}

					if (isSame(olds, rec.Items) == true)
					{
						cnt_same++;
						continue;
					}

					appendDiffLog($"会員 {rec.Code}：会費が変わります。{olds.Count}件 → {rec.Items.Count}件（{getDiffText(olds, rec.Items)}）");

					//¶ 2026/12/02 CC 並び順（日医 → 県医 → 市医 → 医会等会費１〜）を保つため、その会員の会費を全て入れ直す
					foreach (DataRow old in olds)
					{
						old.Delete();
					}

					foreach (KaihiItem item in rec.Items)
					{
						DataRow nrow = tbl.NewRow();
						nrow[t_kaiin_kaihi.FID_Kaiin] = rec.ID;
						nrow[t_kaiin_kaihi.FID_Kaihi] = item.ID;
						nrow[t_kaiin_kaihi.FKaihiShiharai] = item.Shiharai;
						nrow[t_kaiin_kaihi.FKaihiTypeIkai] = item.Type;
						tbl.Rows.Add(nrow);
					}

					cnt_update++;
				}

				if (cntNotInExcel > 0)
				{
					Log.Apend(LogTable.eStatus.None, $"参加医会のExcelにない会員{cntNotInExcel}人の会費は変更しません。");
				}

				List<string> parts = new List<string>();
				foreach (eShiharai val in new eShiharai[] { eShiharai.None, eShiharai.Koza1, eShiharai.Koza2, eShiharai.Koza3, eShiharai.Genkin })
				{
					if (cntShiharai.ContainsKey((int)val) == true)
					{
						string name = (val == eShiharai.None) ? "空" : enumKbn.DShiharai[(int)val];
						parts.Add($"{name} {cntShiharai[(int)val]}件");
					}
				}
				Log.Apend(LogTable.eStatus.None, $"会員の会費：{cnt_rows}件（{string.Join("／", parts)}）");

				if (commitOrReject(tbl, TableProp.t_kaiin_kaihi) == false)
				{
					return false;
				}

				string done = (CheckOnly == true) ? "突合しました" : "取り込みました";
				Log.Apend(LogTable.eStatus.Success, $"参加医会・支払方法を{done}。会費が変わる会員：{cnt_update}人／変更なし：{cnt_same}人");

				return true;
			}
			catch
			{
				//¶ 2026/12/02 CC 途中で失敗した場合は、バッファ上の変更を取り消してから呼び出し元へ伝える
				tbl.RejectChanges();
				throw;
			}
		}

		/// <summary>
		/// 登録済みの会費が、取り込む会費と同じ内容・同じ並びかを調べます。
		/// </summary>
		bool isSame(List<DataRow> olds, List<KaihiItem> items)
		{
			if (olds.Count != items.Count)
			{
				return false;
			}

			for (int i = 0; i < items.Count; i++)
			{
				if (Cast.Int(olds[i][t_kaiin_kaihi.FID_Kaihi]) != items[i].ID ||
					Cast.Int(olds[i][t_kaiin_kaihi.FKaihiTypeIkai]) != items[i].Type ||
					Cast.Int(olds[i][t_kaiin_kaihi.FKaihiShiharai]) != items[i].Shiharai)
				{
					return false;
				}
			}

			return true;
		}

		/// <summary>
		/// 会費の変更内容（追加・削除・支払方法の変更の件数）を、ログ用の文字列にします。
		/// </summary>
		string getDiffText(List<DataRow> olds, List<KaihiItem> items)
		{
			//¶ 2026/12/02 CC 登録済みの会費（会費ID → 支払方法）
			Dictionary<int, int> dic = new Dictionary<int, int>();
			foreach (DataRow old in olds)
			{
				dic[Cast.Int(old[t_kaiin_kaihi.FID_Kaihi])] = Cast.Int(old[t_kaiin_kaihi.FKaihiShiharai]);
			}

			int cnt_add = 0;
			int cnt_shiharai = 0;
			int cnt_keep = 0;

			foreach (KaihiItem item in items)
			{
				if (dic.ContainsKey(item.ID) == false)
				{
					cnt_add++;
					continue;
				}

				cnt_keep++;
				if (dic[item.ID] != item.Shiharai)
				{
					cnt_shiharai++;
				}
			}

			int cnt_del = dic.Count - cnt_keep;

			List<string> parts = new List<string>();
			if (cnt_add > 0) parts.Add($"追加{cnt_add}");
			if (cnt_del > 0) parts.Add($"削除{cnt_del}");
			if (cnt_shiharai > 0) parts.Add($"支払方法の変更{cnt_shiharai}");
			if (parts.Count == 0) parts.Add("並び・区分の変更");

			return string.Join("・", parts);
		}
		#endregion

		/// <summary>
		/// 反映後の処理
		/// </summary>
		protected override void afterUpdate()
		{
			//¶ 2026/12/02 CC 会員情報(共通)の再取得
			AppGlobal.InitKaiin();
		}
	}
}
