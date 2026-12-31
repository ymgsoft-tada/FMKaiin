using ComponentIO;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text.RegularExpressions;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 会費マスターのExcel取込
	/// 会費コードをキーに、あれば上書き・なければ追加する。Excelにない会費は変更しない。
	/// 会費区分（医師会会費／医会等会費）は、表の上に書かれた会費区分コードから判定する。
	/// </summary>
	public class AppExcelImportKaihi : AppExcelImport2
	{
		// Excelの見出し名（半角カナ・全角数字は元ファイルの表記のまま）
		const string COL_Code = "会費ｺｰﾄﾞ";
		const string COL_Name = "会費名称";
		const string COL_Total = "合計";
		const string COL_Ifax = "iFAXｸﾞﾙｰﾌﾟ";
		/// <summary>月額の見出し（1月～12月）</summary>
		static readonly string[] COL_Months =
		{
			"１月", "２月", "３月", "４月", "５月", "６月",
			"７月", "８月", "９月", "１０月", "１１月", "１２月",
		};
		/// <summary>会費区分コードの見出し（表の上にあり、次の行に値が入る）</summary>
		const string TOP_KaihiType = "会費区分ｺｰﾄﾞ";

		//¶ 2026/12/01 CC 口座の列（「銀行あり」のファイルにだけある。ない場合は口座情報を取り込まない）
		const string COL_BankCode = "銀行ｺｰﾄﾞ";
		const string COL_ShitenCode = "支店ｺｰﾄﾞ";
		const string COL_KozaType = "口座区分";
		const string COL_KozaNo = "口座番号";
		const string COL_KozaName = "口座名義";

		//¶ 2026/12/01 CC 会費属性の補助ファイル（CSV）の見出し
		const string ZOK_Code = "会費コード";
		const string ZOK_Zokusei = "会費属性コード";

		//¶ 2026/12/01 CC 会費群の実績ファイルの見出し（「会費郡」は元ファイルの表記のまま）
		const string GKZ_Gun = "会費郡";
		const string GKZ_Name = "会費印刷用名称";
		const string GKZ_Cost = "金額";
		const string GIK_Code = "医会ｺｰﾄﾞ";
		const string GIK_Name = "医会名";
		const string GIK_Cost = "金額";

		//¶ 2026/12/01 CC 会費群の規則（ユーザー合意）
		/// <summary>名称がこの値と一致する会費は、会費群を日医調整金の群にする</summary>
		const string GUN_NameNichiiChosei = "日医調整金";
		/// <summary>日医調整金の会費群</summary>
		const int GUN_NichiiChosei = 1900;

		/// <summary>月額のフィールド名（1月～12月）</summary>
		static readonly string[] FLD_Months =
		{
			t_kaihi.FKaihi_GetsugakuCost1, t_kaihi.FKaihi_GetsugakuCost2, t_kaihi.FKaihi_GetsugakuCost3,
			t_kaihi.FKaihi_GetsugakuCost4, t_kaihi.FKaihi_GetsugakuCost5, t_kaihi.FKaihi_GetsugakuCost6,
			t_kaihi.FKaihi_GetsugakuCost7, t_kaihi.FKaihi_GetsugakuCost8, t_kaihi.FKaihi_GetsugakuCost9,
			t_kaihi.FKaihi_GetsugakuCost10, t_kaihi.FKaihi_GetsugakuCost11, t_kaihi.FKaihi_GetsugakuCost12,
		};

		/// <summary>
		/// 検証済みの1行分
		/// </summary>
		class ImportRow
		{
			public int Code;
			public string Name;
			/// <summary>月額（1月～12月）。未入力はnull</summary>
			public decimal?[] Months = new decimal?[12];
			/// <summary>iFAXグループのID。0は未設定</summary>
			public int IfaxID;
			//¶ 2026/12/01 CC 口座情報
			/// <summary>口座があるか（銀行ｺｰﾄﾞが空欄・0以外）</summary>
			public bool HasBank;
			public int BankCode;
			public int ShitenCode;
			public int KozaType;
			public string KozaNo = "";
			public string KozaName = "";
		}

		List<ImportRow> rows;

		/// <summary>ファイルの会費区分</summary>
		eTypeKaihi kaihiType = eTypeKaihi.None;

		/// <summary>ファイルに口座の列があるか</summary>
		bool hasBankColumns = false;

		/// <summary>会費属性の補助ファイルの内容（会費コード → 会費属性）。ファイルの指定がない場合はnull</summary>
		Dictionary<int, int> dicZokusei = null;

		/// <summary>実績ファイルから判定した会費群（会費コード → 会費群）</summary>
		Dictionary<int, int> dicGun = new Dictionary<int, int>();

		/// <summary>実績の会費コードの上4桁 → 会費群。同じ上4桁で群が分かれるものは含めない</summary>
		Dictionary<int, int> dicGunPrefix = new Dictionary<int, int>();

		/// <summary>
		/// 取込前に、ファイルと同じ会費区分の会費を全て削除するか。
		/// 削除は検証が通った後に行うため、Excelにエラーがあれば削除しません。
		/// </summary>
		public bool ClearAll { get; set; }

		//¶ 2026/12/01 CC 以下、旧データ移行画面からの指定
		/// <summary>
		/// ファイルの会費区分として期待する値。None以外を指定すると、違う区分のファイルをエラーにします。
		/// </summary>
		public eTypeKaihi ExpectType { get; set; } = eTypeKaihi.None;

		/// <summary>会費属性の補助ファイル（CSV）のパス。空の場合、追加する会費の属性は既定値にします。</summary>
		public string ZokuseiPath { get; set; } = "";

		/// <summary>会費群の実績ファイル「引落口座別集計表」のパス。空の場合、会費群は規則だけで設定します。</summary>
		public string GunKozaPath { get; set; } = "";

		/// <summary>会費群の実績ファイル「所属医会別引落集計表」のパス。GunKozaPath と組で指定します。</summary>
		public string GunIkaiPath { get; set; } = "";

		/// <summary>
		/// 必須の見出し名
		/// </summary>
		protected override string[] RequiredColumns
		{
			get
			{
				List<string> cols = new List<string>();

				cols.Add(COL_Code);
				cols.Add(COL_Name);
				cols.AddRange(COL_Months);
				cols.Add(COL_Total);
				cols.Add(COL_Ifax);

				return cols.ToArray();
			}
		}

		/// <summary>
		/// 読み込んだデータを検証します。
		/// </summary>
		protected override bool validateData()
		{
			rows = new List<ImportRow>();

			// 会費区分（表の上の「会費区分ｺｰﾄﾞ」の次の行）
			string type = "";
			for (int r = 0; r < getTopRowCount(); r++)
			{
				if (getTopValue(r, 0) == TOP_KaihiType)
				{
					type = getTopValue(r + 1, 0);
					break;
				}
			}

			if (type == "1")
			{
				kaihiType = eTypeKaihi.Ishikai;
			}
			else
			if (type == "2")
			{
				kaihiType = eTypeKaihi.Ikai;
			}
			else
			{
				Log.Apend(LogTable.eStatus.Error, $"会費区分コード「{type}」が正しくありません。（1：医師会会費／2：医会等会費）");
				return false;
			}

			Log.Apend(LogTable.eStatus.None, $"会費区分：{enumKbn.DTypeKaihi[(int)kaihiType]}");

			//¶ 2026/12/01 CC 区分1の欄に区分2のファイルを指定した場合などを防ぐ
			if (ExpectType != eTypeKaihi.None && ExpectType != kaihiType)
			{
				Log.Apend(LogTable.eStatus.Error, $"指定されたファイルは「{enumKbn.DTypeKaihi[(int)ExpectType]}」のファイルではありません。");
				return false;
			}

			hasBankColumns = dtSrc.Columns.Contains(COL_BankCode);
			if (hasBankColumns == false)
			{
				Log.Apend(LogTable.eStatus.Warning, "口座の列がないファイルのため、口座情報は取り込みません。");
			}

			// 登録済みの会費（会費コード → 会費区分）。別の区分で登録済みのコードを検出する
			Dictionary<int, int> dicType = new Dictionary<int, int>();
			foreach (DataRow row in AppGlobal.DB.GetFillTable(TableProp.t_kaihi).Rows)
			{
				if (row.RowState == DataRowState.Deleted)
				{
					continue;
				}

				int cd = Cast.Int(row[t_kaihi.FCD_Kaihi]);
				if (dicType.ContainsKey(cd) == false)
				{
					dicType.Add(cd, Cast.Int(row[t_kaihi.FKaihi_KaihiType]));
				}
			}

			// 銀行コードマスターにない銀行・支店（警告を1回だけ出すため）
			HashSet<long> bankcodes = getBankCodes();
			HashSet<long> warned = new HashSet<long>();

			int cnt_error = 0;
			int cnt_yobi = 0; //¶ 2026/12/31 CC コードだけの予備行の件数（QA-105）
			Dictionary<int, int> codes = new Dictionary<int, int>(); // 会費コード → Excelの行番号
			DataTable def = t_kaihi.GetTable(); //¶ 2027/01/01 CC 列の長さを調べるための定義（QA-184）

			foreach (DataRow src in dtSrc.Rows)
			{
				int rowno = getRowNo(src);
				bool ok = true;
				ImportRow rec = new ImportRow();

				// 会費コード
				string code = getValue(src, COL_Code);
				if (int.TryParse(code, out rec.Code) == false || rec.Code <= 0 || rec.Code > AppDbID.Max_Code)
				{
					Log.Apend(LogTable.eStatus.Error, $"{rowno}行目：会費コード「{code}」が正しくありません。");
					cnt_error++;
					continue;
				}

				string who = $"{rowno}行目（{rec.Code}）";

				if (codes.ContainsKey(rec.Code) == true)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：会費コードが{codes[rec.Code]}行目と重複しています。");
					ok = false;
				}
				else
				{
					codes.Add(rec.Code, rowno);
				}

				rec.Name = getValue(src, COL_Name);
				ok &= checkControlChar(src, who, COL_Name); //¶ 2026/12/31 CC 画面では入力できない文字を知らせる（QA-105）
				ok &= checkLength(def, t_kaihi.FKaihi_Name, rec.Name, who, COL_Name); //¶ 2027/01/01 CC 長すぎて、登録のときに後ろが切れる値を知らせる（QA-184）

				// 月額
				decimal sum = 0;
				for (int i = 0; i < COL_Months.Length; i++)
				{
					string val = getValue(src, COL_Months[i]);
					if (val == "")
					{
						continue;
					}

					decimal cost;
					if (decimal.TryParse(val, out cost) == false)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：{COL_Months[i]}の金額「{val}」が正しくありません。");
						ok = false;
						continue;
					}

					rec.Months[i] = cost;
					sum += cost;
				}

				// 合計は取り込まない。月額の和と合わない場合は警告のみ
				string total = getValue(src, COL_Total);
				if (total != "")
				{
					decimal totalval;
					if (decimal.TryParse(total, out totalval) == false || totalval != sum)
					{
						Log.Apend(LogTable.eStatus.Warning, $"{who}：合計「{total}」が月額の合計「{sum:0.##}」と一致しません。月額をそのまま登録します。");
					}
				}

				// iFAXグループ（コード → ID）。空欄と0は未設定
				string ifax = getValue(src, COL_Ifax);
				if (ifax != "" && ifax != "0")
				{
					int ifaxcd;
					IfaxGroup grp = null;

					if (int.TryParse(ifax, out ifaxcd) == true)
					{
						grp = AppGlobal.IfaxGroups.GetCode(ifaxcd);
					}

					if (grp == null)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：iFAXグループ「{ifax}」がiFAXグループマスターに登録されていません。");
						ok = false;
					}
					else
					{
						rec.IfaxID = grp.ID;
					}
				}

				//¶ 2026/12/01 CC 別の会費区分で登録済みのコードは、区分を黙って書き換えずにエラーにする
				if (dicType.ContainsKey(rec.Code) == true && dicType[rec.Code] != (int)eTypeKaihi.None && dicType[rec.Code] != (int)kaihiType)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：別の会費区分（{enumKbn.DTypeKaihi[dicType[rec.Code]]}）で登録済みの会費コードです。");
					ok = false;
				}

				//¶ 2026/12/01 CC 口座情報。銀行ｺｰﾄﾞが空欄・0の行は口座なし
				string bank = getValue(src, COL_BankCode);
				if (hasBankColumns == true && bank != "" && bank != "0")
				{
					rec.HasBank = true;

					if (int.TryParse(bank, out rec.BankCode) == false || rec.BankCode <= 0 || rec.BankCode > 9999)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：銀行コード「{bank}」が正しくありません。");
						ok = false;
					}

					string shiten = getValue(src, COL_ShitenCode);
					if (int.TryParse(shiten, out rec.ShitenCode) == false || rec.ShitenCode < 0 || rec.ShitenCode > 999)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：支店コード「{shiten}」が正しくありません。");
						ok = false;
					}

					string kozatype = getValue(src, COL_KozaType);
					if (kozatype == "1")
					{
						rec.KozaType = (int)eTypeKoza.Futsu;
					}
					else
					if (kozatype == "2")
					{
						rec.KozaType = (int)eTypeKoza.Touza;
					}
					else
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：口座区分「{kozatype}」が正しくありません。（1：普通／2：当座）");
						ok = false;
					}

					//¶ 2026/12/01 CC 口座番号は0埋めせず、Excelの値のまま登録する（ユーザー合意）
					rec.KozaNo = getValue(src, COL_KozaNo);
					if (Regex.IsMatch(rec.KozaNo, "^[0-9]{1,7}$") == false)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：口座番号「{toShortLogString(rec.KozaNo)}」が正しくありません。（数字7桁まで）");
						ok = false;
					}

					rec.KozaName = getValue(src, COL_KozaName);
					ok &= checkControlChar(src, who, COL_KozaName); //¶ 2026/12/31 CC （QA-105）
					ok &= checkLength(def, t_kaihi.FKaihi_BankKozaNameKana, rec.KozaName, who, COL_KozaName); //¶ 2027/01/01 CC （QA-184）

					// 銀行コードマスターにない銀行・支店は、登録はするが警告する
					long key = (long)rec.BankCode * 1000 + rec.ShitenCode;
					if (ok == true && bankcodes != null && bankcodes.Contains(key) == false && warned.Contains(key) == false)
					{
						warned.Add(key);
						Log.Apend(LogTable.eStatus.Warning, $"{who}：銀行コード「{rec.BankCode}」支店コード「{rec.ShitenCode}」が銀行コードマスターに登録されていません。そのまま登録します。");
					}
				}

				//¶ 2026/12/31 CC 会費マスタの画面と同じく、名称を必須にする（QA-105）。
				//¶ 2026/12/31 CC ただし、旧データには、名称も月額も口座もない行（コードだけの予備行）が数百件ある。使われない行なので止めずに、件数だけを知らせる
				bool yobi = isEmpty(rec.Name) == true && rec.HasBank == false && Array.TrueForAll(rec.Months, m => m == null || m.Value == 0);
				if (isEmpty(rec.Name) == true && yobi == false)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：{COL_Name}が入力されていません。");
					ok = false;
				}

				if (ok == true)
				{
					rows.Add(rec);

					if (yobi == true)
					{
						cnt_yobi++;
					}
				}
				else
				{
					cnt_error++;
				}
			}

			if (cnt_error > 0)
			{
				Log.Apend(LogTable.eStatus.Error, $"{cnt_error}件の行にエラーがあります。");
			}

			//¶ 2026/12/01 CC 参照ファイル（会費属性・会費群の実績）も、DBを更新する前に読み込んで検証する
			bool ok_zokusei = loadZokusei();
			bool ok_gun = loadGun();

			if (cnt_error > 0 || ok_zokusei == false || ok_gun == false)
			{
				return false;
			}

			//¶ 2026/12/31 CC エラーがあれば何も登録しないので、エラーのないときだけ知らせる（QA-105）
			if (cnt_yobi > 0)
			{
				Log.Apend(LogTable.eStatus.None, $"名称・月額・口座のない会費（コードだけの予備行）が{cnt_yobi}件あります。名称なしのまま登録します。");
			}

			return true;
		}

		/// <summary>
		/// 銀行コードマスターの銀行・支店の組（銀行コード×1000＋支店コード）を取得します。
		/// </summary>
		/// <returns>取得できない場合はnull（確認を行わない）</returns>
		HashSet<long> getBankCodes()
		{
			if (hasBankColumns == false)
			{
				return null;
			}

			HashSet<long> codes = new HashSet<long>();

			//¶ 2026/12/01 CC 銀行コードのテーブルが読み込まれていなければ、確認しない
			DataTable tbl = AppGlobal.DB.GetFillTable(TableProp.t_bank_code);
			if (tbl == null)
			{
				return null;
			}

			foreach (DataRow row in tbl.Rows)
			{
				if (row.RowState == DataRowState.Deleted)
				{
					continue;
				}

				codes.Add((long)Cast.Int(row[t_bank_code.FBCD_Code]) * 1000 + Cast.Int(row[t_bank_code.FBCD_CodeShiten]));
			}

			//¶ 2026/12/01 CC マスターが空の場合は全行が警告になるだけなので、確認しない
			return (codes.Count == 0) ? null : codes;
		}

		/// <summary>
		/// 会費属性の補助ファイルを読み込みます。
		/// </summary>
		/// <returns>エラーなし：true</returns>
		bool loadZokusei()
		{
			dicZokusei = null;

			string path = Cast.String(ZokuseiPath).Trim();
			if (path == "")
			{
				Log.Apend(LogTable.eStatus.Warning, "会費属性のファイルが指定されていません。追加する会費の会費属性は既定値にします。");
				return true;
			}

			DataTable dt;
			if (loadCsv(path, new string[] { ZOK_Code, ZOK_Zokusei }, out dt) != eResult.Success)
			{
				Log.Apend(LogTable.eStatus.Error, $"会費属性のファイルを読み込めません。{path}");
				return false;
			}

			Dictionary<int, int> dic = new Dictionary<int, int>();
			int cnt_error = 0;

			foreach (DataRow src in dt.Rows)
			{
				int rowno = getRowNo(src);
				int code;
				int zokusei;

				if (int.TryParse(getValue(src, ZOK_Code), out code) == false)
				{
					Log.Apend(LogTable.eStatus.Error, $"会費属性のファイル {rowno}行目：会費コード「{getValue(src, ZOK_Code)}」が正しくありません。");
					cnt_error++;
					continue;
				}

				if (int.TryParse(getValue(src, ZOK_Zokusei), out zokusei) == false || zokusei == (int)eKaihiZokusei.None || enumKbn.DKaihiZokusei.ContainsKey(zokusei) == false)
				{
					Log.Apend(LogTable.eStatus.Error, $"会費属性のファイル {rowno}行目（{code}）：会費属性コード「{getValue(src, ZOK_Zokusei)}」が正しくありません。");
					cnt_error++;
					continue;
				}

				if (dic.ContainsKey(code) == true)
				{
					Log.Apend(LogTable.eStatus.Error, $"会費属性のファイル {rowno}行目（{code}）：会費コードが重複しています。");
					cnt_error++;
					continue;
				}

				dic.Add(code, zokusei);
			}

			if (cnt_error > 0)
			{
				return false;
			}

			dicZokusei = dic;
			Log.Apend(LogTable.eStatus.None, $"会費属性のファイルを読み込みました。{dic.Count}件");

			return true;
		}

		/// <summary>
		/// 会費群の実績ファイル（引落口座別集計表・所属医会別引落集計表）を読み込み、会費コード → 会費群の対応を作ります。
		/// 引落口座別集計表（会費群・名称・金額）と所属医会別引落集計表（会費コード・名称・金額）を、名称で結び付けます。
		/// 同じ名称で会費群が分かれる場合は、金額も一致する行で判定します。
		/// </summary>
		/// <returns>エラーなし：true</returns>
		bool loadGun()
		{
			dicGun.Clear();
			dicGunPrefix.Clear();

			string path_koza = Cast.String(GunKozaPath).Trim();
			string path_ikai = Cast.String(GunIkaiPath).Trim();

			if (path_koza == "" && path_ikai == "")
			{
				Log.Apend(LogTable.eStatus.Warning, "会費群の実績ファイルが指定されていません。会費群は規則だけで設定します。");
				return true;
			}

			if (path_koza == "" || path_ikai == "")
			{
				Log.Apend(LogTable.eStatus.Error, "会費群の実績ファイルは、引落口座別集計表と所属医会別引落集計表の両方を指定してください。");
				return false;
			}

			DataTable dtKoza;
			if (loadExcel(path_koza, new string[] { GKZ_Gun, GKZ_Name, GKZ_Cost }, out dtKoza, null) != eResult.Success)
			{
				Log.Apend(LogTable.eStatus.Error, $"引落口座別集計表を読み込めません。{path_koza}");
				return false;
			}

			DataTable dtIkai;
			if (loadExcel(path_ikai, new string[] { GIK_Code, GIK_Name, GIK_Cost }, out dtIkai, null) != eResult.Success)
			{
				Log.Apend(LogTable.eStatus.Error, $"所属医会別引落集計表を読み込めません。{path_ikai}");
				return false;
			}

			// 引落口座別集計表：名称 →（会費群・金額）の一覧。小計・総合計の行（会費群が数値でない、名称がない）は読み飛ばす
			Dictionary<string, List<KeyValuePair<int, decimal>>> dicName = new Dictionary<string, List<KeyValuePair<int, decimal>>>();

			foreach (DataRow src in dtKoza.Rows)
			{
				int gun;
				string name = getValue(src, GKZ_Name);

				if (name == "" || int.TryParse(getValue(src, GKZ_Gun), out gun) == false || gun <= 0)
				{
					continue;
				}

				if (dicName.ContainsKey(name) == false)
				{
					dicName.Add(name, new List<KeyValuePair<int, decimal>>());
				}

				dicName[name].Add(new KeyValuePair<int, decimal>(gun, toCost(getValue(src, GKZ_Cost))));
			}

			// 所属医会別引落集計表：会費コードごとに会費群を判定
			int cnt_unknown = 0;

			foreach (DataRow src in dtIkai.Rows)
			{
				int code;
				string name = getValue(src, GIK_Name);

				if (name == "" || int.TryParse(getValue(src, GIK_Code), out code) == false || code <= 0)
				{
					continue;
				}

				int gun = 0;

				if (dicName.ContainsKey(name) == true)
				{
					gun = getSingleGun(dicName[name], null);

					if (gun == 0)
					{
						// 同じ名称で会費群が分かれるので、金額も一致する行で判定する
						gun = getSingleGun(dicName[name], toCost(getValue(src, GIK_Cost)));
					}
				}

				if (gun == 0)
				{
					Log.Apend(LogTable.eStatus.Warning, $"会費群の実績：会費コード「{code}」（{name}）は、引落口座別集計表から会費群を判定できません。");
					cnt_unknown++;
					continue;
				}

				if (dicGun.ContainsKey(code) == true && dicGun[code] != gun)
				{
					Log.Apend(LogTable.eStatus.Warning, $"会費群の実績：会費コード「{code}」（{name}）の会費群が複数あります。（{dicGun[code]}／{gun}）先の値を使います。");
					continue;
				}

				dicGun[code] = gun;
			}

			// 会費コードの上4桁 → 会費群（群が1つに決まるものだけ）
			Dictionary<int, int> prefix = new Dictionary<int, int>();
			HashSet<int> ambiguous = new HashSet<int>();

			foreach (KeyValuePair<int, int> kvp in dicGun)
			{
				int key = kvp.Key / 10;

				if (prefix.ContainsKey(key) == false)
				{
					prefix.Add(key, kvp.Value);
				}
				else
				if (prefix[key] != kvp.Value)
				{
					ambiguous.Add(key);
				}
			}

			foreach (KeyValuePair<int, int> kvp in prefix)
			{
				if (ambiguous.Contains(kvp.Key) == false)
				{
					dicGunPrefix.Add(kvp.Key, kvp.Value);
				}
			}

			Log.Apend(LogTable.eStatus.None, $"会費群の実績ファイルを読み込みました。会費群を判定できた会費：{dicGun.Count}件／判定できない会費：{cnt_unknown}件");

			return true;
		}

		/// <summary>
		/// 会費群が1つに決まる場合、その会費群を取得します。
		/// </summary>
		/// <param name="list">会費群・金額の一覧</param>
		/// <param name="cost">金額で絞り込む場合に指定。nullは絞り込まない</param>
		/// <returns>決まらない場合は0</returns>
		int getSingleGun(List<KeyValuePair<int, decimal>> list, decimal? cost)
		{
			int gun = 0;

			foreach (KeyValuePair<int, decimal> kvp in list)
			{
				if (cost != null && kvp.Value != cost.Value)
				{
					continue;
				}

				if (gun == 0)
				{
					gun = kvp.Key;
				}
				else
				if (gun != kvp.Key)
				{
					return 0;
				}
			}

			return gun;
		}

		/// <summary>
		/// 金額の文字列を数値にします。空欄と数値以外は0とします。
		/// </summary>
		decimal toCost(string src)
		{
			decimal cost;

			if (decimal.TryParse(src, out cost) == false)
			{
				return 0;
			}

			return cost;
		}

		/// <summary>
		/// 会費群を決めます。（ユーザー合意の順）
		/// 1. 実績ファイルにある会費は、その群
		/// 2. 会費コードの上4桁が実績の会費と同じなら、同じ群
		/// 3. 医師会会費は、会費コードの先頭桁で 1000／2000／3000
		/// 4. 名称が「日医調整金」の会費は 1900
		/// 5. それ以外は 0（設定しない）
		/// </summary>
		/// <param name="rec">取込行</param>
		/// <param name="rule">決め手になった規則の番号（1～5）</param>
		int getGunCode(ImportRow rec, out int rule)
		{
			if (dicGun.ContainsKey(rec.Code) == true)
			{
				rule = 1;
				return dicGun[rec.Code];
			}

			if (dicGunPrefix.ContainsKey(rec.Code / 10) == true)
			{
				rule = 2;
				return dicGunPrefix[rec.Code / 10];
			}

			if (kaihiType == eTypeKaihi.Ishikai)
			{
				rule = 3;

				switch (rec.Code.ToString().Substring(0, 1))
				{
					case "1": return 1000;
					case "2": return 2000;
					case "3": return 3000;
				}
			}

			if (rec.Name == GUN_NameNichiiChosei)
			{
				rule = 4;
				return GUN_NichiiChosei;
			}

			rule = 5;
			return 0;
		}

		/// <summary>
		/// 検証済みのデータをDBへ反映します。
		/// </summary>
		protected override bool updateData()
		{
			DataTable tblKaihi = AppGlobal.DB.GetFillTable(TableProp.t_kaihi);

			try
			{
				if (ClearAll == true)
				{
					//¶ 2026/11/14 CC クリアは、ファイルと同じ会費区分の行だけを対象にする（別の区分のデータを残すため。ユーザー了承）
					int cnt_del = 0;

					foreach (DataRow row in tblKaihi.Select())
					{
						if (Cast.Int(row[t_kaihi.FKaihi_KaihiType]) == (int)kaihiType)
						{
							row.Delete();
							cnt_del++;
						}
					}

					Log.Apend(LogTable.eStatus.None, $"登録済みの会費（{enumKbn.DTypeKaihi[(int)kaihiType]}）{cnt_del}件を削除{(CheckOnly == true ? "する想定で突合します。" : "しました。")}");
					//¶ 2026/11/14 CC 口座情報・会費属性はExcelにないため戻らない。IDも振り直しになる（付け替えはしない。ユーザー了承）
					//¶ 2026/12/01 CC 口座の列・会費属性のファイルがある場合はそこから入れ直すので、ない場合だけ警告する
					if (hasBankColumns == false)
					{
						Log.Apend(LogTable.eStatus.Warning, "削除した会費の口座情報は元に戻りません。再設定が必要です。");
					}
					if (dicZokusei == null)
					{
						Log.Apend(LogTable.eStatus.Warning, "削除した会費の会費属性は元に戻りません。既定値になるため、再設定が必要です。");
					}
					Log.Apend(LogTable.eStatus.Warning, "削除した会費の略称・備考・検索表示区分・口座名義（漢字）は、取込時の値に戻ります。");
					Log.Apend(LogTable.eStatus.Warning, "会費のIDを振り直したため、登録済みの会員の会費・会費調整・引落データは再設定が必要です。");
				}

				// 既存の会費（コード → 行）と、IDの最大値
				Dictionary<int, DataRow> dicKaihi = new Dictionary<int, DataRow>();
				int maxid = 0;

				foreach (DataRow row in tblKaihi.Rows)
				{
					if (row.RowState == DataRowState.Deleted)
					{
						continue;
					}

					int cd = Cast.Int(row[t_kaihi.FCD_Kaihi]);
					if (dicKaihi.ContainsKey(cd) == false)
					{
						dicKaihi.Add(cd, row);
					}

					int id = Cast.Int(row[t_kaihi.FID_Kaihi]);
					if (id > maxid)
					{
						maxid = id;
					}
				}

				int cnt_add = 0;
				int cnt_update = 0;
				int cnt_same = 0;
				//¶ 2026/12/01 CC 会費属性・会費群の設定内容の集計
				int cnt_zokusei_default = 0;
				int[] cnt_gun = new int[6]; // 規則の番号（1～5）ごとの件数

				foreach (ImportRow rec in rows)
				{
					DataRow row;
					bool isnew = false;
					bool changed = false;
					string who = $"会費 {rec.Code}";

					if (dicKaihi.ContainsKey(rec.Code) == true)
					{
						row = dicKaihi[rec.Code];
					}
					else
					{
						//¶ 2026/11/14 CC Excelにない項目は、追加時のみ既定値を入れる。更新時は既存値（口座情報・会費属性など）を残す
						isnew = true;
						maxid++;

						row = tblKaihi.NewRow();
						row[t_kaihi.FID_Kaihi] = maxid;
						row[t_kaihi.FCD_Kaihi] = rec.Code;
						// 検索表示区分：名称のない行（コードだけの予備行）は検索に出さない
						row[t_kaihi.FKaihi_SearchUsed] = (rec.Name != "");
						row[t_kaihi.FKaihi_Zokusei] = (int)getDefaultZokusei(rec.Code);

						//¶ 2026/12/01 CC 補助ファイルにない会費は既定値のままにして、ログに出す
						if (dicZokusei != null && dicZokusei.ContainsKey(rec.Code) == false)
						{
							cnt_zokusei_default++;
							Log.Apend(LogTable.eStatus.Warning, $"{who}（{rec.Name}）：会費属性のファイルにないため、会費属性を既定値「{enumKbn.DKaihiZokusei[(int)getDefaultZokusei(rec.Code)]}」にします。");
						}
					}

					//¶ 2026/12/01 CC 会費属性は、補助ファイルにあればその値にする。なければ追加時は既定値、更新時は既存値のまま
					if (dicZokusei != null && dicZokusei.ContainsKey(rec.Code) == true)
					{
						changed |= setValueLog(row, t_kaihi.FKaihi_Zokusei, dicZokusei[rec.Code], who, "会費属性");
					}

					changed |= setValueLog(row, t_kaihi.FKaihi_KaihiType, (int)kaihiType, who, "会費区分");
					changed |= setValueLog(row, t_kaihi.FKaihi_Name, rec.Name, who, "名称");

					//¶ 2026/11/14 CC Excelに略称の列がないため、略称が空なら名称を入れる（入力済みの略称は変えない）
					if (isEmpty(row[t_kaihi.FKaihi_ShortName]) == true)
					{
						changed |= setValue(row, t_kaihi.FKaihi_ShortName, rec.Name);
					}

					for (int i = 0; i < FLD_Months.Length; i++)
					{
						//¶ 2026/11/14 CC Excelが空欄で、登録済みの月額が未入力または0の場合は変更なしとみなす
						if (rec.Months[i] == null && (isEmpty(row[FLD_Months[i]]) == true || Cast.Decimal(row[FLD_Months[i]]) == 0))
						{
							continue;
						}

						changed |= setValueLog(row, FLD_Months[i], rec.Months[i], who, COL_Months[i]);
					}

					changed |= setValueLog(row, t_kaihi.FKaihi_BankIfax, rec.IfaxID, who, "iFAXグループ(ID)");

					//¶ 2026/12/01 CC 口座情報。口座の列がないファイルでは触らない
					if (hasBankColumns == true)
					{
						if (rec.HasBank == true)
						{
							changed |= setValueLog(row, t_kaihi.FKaihi_BankCode, rec.BankCode, who, "銀行コード");
							changed |= setValueLog(row, t_kaihi.FKaihi_BankCodeShiten, rec.ShitenCode, who, "支店コード");
							changed |= setValueLog(row, t_kaihi.FKaihi_BankKozaType, rec.KozaType, who, "口座区分");
							changed |= setValueLog(row, t_kaihi.FKaihi_BankKozaNo, rec.KozaNo, who, "口座番号");
							changed |= setValueLog(row, t_kaihi.FKaihi_BankKozaNameKana, rec.KozaName, who, "口座名義カナ");

							//¶ 2026/12/01 CC 口座名義（漢字）は資料にないため、空ならカナを入れる（移行後に手で直す。ユーザー合意）
							//¶ 2026/12/01 CC 入力済みの口座名義は変えない（手で直した内容を、再取込で戻さないため）
							if (isEmpty(row[t_kaihi.FKaihi_BankKozaName]) == true)
							{
								changed |= setValueLog(row, t_kaihi.FKaihi_BankKozaName, rec.KozaName, who, "口座名義");
							}
						}
						else
						{
							//¶ 2026/12/01 CC 口座なしは、登録済みのデータと同じく未入力（NULL）にする
							changed |= setValueLog(row, t_kaihi.FKaihi_BankCode, null, who, "銀行コード");
							changed |= setValueLog(row, t_kaihi.FKaihi_BankCodeShiten, null, who, "支店コード");
							changed |= setValueLog(row, t_kaihi.FKaihi_BankKozaType, null, who, "口座区分");
							changed |= setValueLog(row, t_kaihi.FKaihi_BankKozaNo, null, who, "口座番号");
							changed |= setValueLog(row, t_kaihi.FKaihi_BankKozaNameKana, null, who, "口座名義カナ");
							changed |= setValueLog(row, t_kaihi.FKaihi_BankKozaName, null, who, "口座名義");
						}
					}

					//¶ 2026/12/01 CC 会費群。決まらない（0）場合は設定せず、登録済みの値を残す
					int rule;
					int gun = getGunCode(rec, out rule);
					cnt_gun[rule]++;
					if (gun > 0)
					{
						changed |= setValueLog(row, t_kaihi.FKaihi_GunCode, gun, who, "会費群");
					}

					if (isnew == true)
					{
						tblKaihi.Rows.Add(row);
						cnt_add++;
					}
					else
					if (changed == true)
					{
						cnt_update++;
					}
					else
					{
						cnt_same++;
					}
				}

				//¶ 2026/12/01 CC 突合のみの場合は、DBへ反映せずに取り消す
				if (commitOrReject(tblKaihi, TableProp.t_kaihi) == false)
				{
					return false;
				}

				Log.Apend(LogTable.eStatus.None, $"会費群の設定　実績：{cnt_gun[1]}件／上4桁が実績と同じ：{cnt_gun[2]}件／医師会会費の先頭桁：{cnt_gun[3]}件／日医調整金：{cnt_gun[4]}件／設定なし：{cnt_gun[5]}件");

				if (dicZokusei != null)
				{
					Log.Apend(LogTable.eStatus.None, $"会費属性を既定値にした会費（追加分）：{cnt_zokusei_default}件");
				}

				if (CheckOnly == true)
				{
					Log.Apend(LogTable.eStatus.Success, $"会費マスターの突合結果（{enumKbn.DTypeKaihi[(int)kaihiType]}）　追加：{cnt_add}件／更新：{cnt_update}件／変更なし：{cnt_same}件");
				}
				else
				{
					Log.Apend(LogTable.eStatus.Success, $"会費マスターを取り込みました。追加：{cnt_add}件／更新：{cnt_update}件／変更なし：{cnt_same}件");
				}

				return true;
			}
			catch
			{
				//¶ 2026/11/14 CC 途中で失敗した場合は、バッファ上の変更を取り消してから呼び出し元へ伝える
				tblKaihi.RejectChanges();
				throw;
			}
		}

		/// <summary>
		/// 反映後の処理
		/// </summary>
		protected override void afterUpdate()
		{
			// 会費情報(共通)の再取得
			AppGlobal.InitKaihi();
		}

		/// <summary>
		/// 追加時の会費属性を取得します。
		/// 医師会会費はコードの先頭桁（1：日医／2：県医／3：市医）で決め、それ以外は「その他」とします。
		/// </summary>
		/// <param name="code">会費コード</param>
		eKaihiZokusei getDefaultZokusei(int code)
		{
			if (kaihiType == eTypeKaihi.Ishikai)
			{
				switch (code.ToString().Substring(0, 1))
				{
					case "1": return eKaihiZokusei.Nichii;
					case "2": return eKaihiZokusei.Keni;
					case "3": return eKaihiZokusei.Shii;
				}
			}

			return eKaihiZokusei.Etc;
		}
	}
}
