using ComponentDB;
using ComponentFile;
using ComponentIO;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 会員データの CSV ファイル作成クラス
	/// 給与管理（FMKyuyo）のスタッフ情報への取り込みと、会員情報の一覧の両方に使います。
	/// 指定された会員（会員データ画面の一覧に表示されている会員）を会員CD順に、1行目を見出しとして UTF-8（BOM 付き）・カンマ区切りで出力します。
	/// 先頭の 23 列は給与管理が見出しの名前で読むため、名前と値の形式を変えないこと（性別・在籍区分・口座区分は区分の値（数字）、日付は yyyy/MM/dd）。
	/// 列の数は固定です。1人に複数ある項目（担当診療科・所属学会・指定医・会費）は、1つの列に「、」でつなげて出力します。
	/// </summary>
	public class AppKaiinCsvFile
	{
		/// <summary>
		/// 処理結果
		/// </summary>
		public enum eResut
		{
			/// <summary></summary>
			None,
			/// <summary>成功</summary>
			Success,
			/// <summary>ファイルに保存出来ない</summary>
			CannotFileSave,
			/// <summary>該当データがない</summary>
			DataNotFound,
		}

		/// <summary>出力ファイル名の先頭（後ろに _yyMMdd.csv を付加）</summary>
		const string FileNamePrefix	= "会員データ";
		/// <summary>日付の書式</summary>
		const string DateFormat		= "yyyy/MM/dd";
		/// <summary>年月の書式（卒業年月・修了年月・学位取得年月）</summary>
		const string YmFormat		= "yyyy/MM";
		/// <summary>1つの列に複数の値を出すときの区切り</summary>
		const string Separator		= "、";
		/// <summary>会員ごとの明細を読む SQL の別名：会員ID</summary>
		const string Fld_KaiinID	= "KaiinID";
		/// <summary>会員ごとの明細を読む SQL の別名：名称</summary>
		const string Fld_ItemName	= "ItemName";
		/// <summary>会員ごとの明細を読む SQL の別名：支払方法</summary>
		const string Fld_ItemSub	= "ItemSub";

		/// <summary>指定医のフラグと名称（会員データ入力画面のチェックボックスと同じ並び・同じ文字）</summary>
		static readonly KeyValuePair<AppConst.eShiteii, string>[] Shiteiis =
		{
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Hokeni,	"保険医"),
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Botai,	"母体保護法"),
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Seishin,	"精神保護"),
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Seikatsu,	"生活保護"),
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Rosai,	"労災"),
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Kekkaku,	"結核"),
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Shogai,	"身体障碍者"),
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Genbaku,	"原爆一般"),
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Nanbyo,	"難病"),
			new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Etc,		"その他"),
		};

		/// <summary>出力文字コード</summary>
		//¶ 2026/12/07 CC 氏名に Shift_JIS で表せない文字（異体字）があり、「?」に変わると給与管理側で人を突き合わせできないため、UTF-8（BOM 付き）で出力する
		static readonly Encoding Utf8Bom = new UTF8Encoding(true);

		/// <summary>見出し（出力する列の並び）</summary>
		static readonly string[] Headers =
		{
			"会員CD", "氏名", "フリガナ", "旧氏名", "性別", "生年月日", "在籍区分",
			"郵便番号", "住所1", "住所2", "電話番号", "携帯電話番号", "メール1", "メール2",
			"銀行コード", "支店コード", "口座区分", "口座番号", "口座名義",
			"所属医療機関", "診療科目", "入会年月日", "退会年月日",
			//¶ 2026/12/11 CC ここから下は、会員情報の一覧として使うために足した列。給与管理は読まない
			"旧氏名フリガナ", "性別名", "在籍区分名", "会員区分", "FAX番号",
			"医籍登録番号", "医籍登録年月日", "出身校", "卒業年月", "出身校(大学院)", "修了年月", "学位取得年月",
			"申請年月日", "承認日", "登録日", "退会事由", "退会事由メモ", "異動前医師会", "異動先医師会", "会費減免事由",
			"医療機関コード", "医療機関郵便番号", "医療機関住所1", "医療機関住所2", "医療機関電話番号", "医療機関FAX",
			"医療機関通称", "医療機関通称カナ", "開設主体", "病床有無", "許可病床数", "併設の施設", "併設の施設その他", "組",
			"施設業務", "担当診療科", "所属学会", "指定医", "指定医その他",
			"銀行名", "支店名", "口座区分名",
			"口座2銀行コード", "口座2銀行名", "口座2支店コード", "口座2支店名", "口座2口座区分", "口座2口座区分名", "口座2口座番号", "口座2口座名義",
			"口座3銀行コード", "口座3銀行名", "口座3支店コード", "口座3支店名", "口座3口座区分", "口座3口座区分名", "口座3口座番号", "口座3口座名義",
			"会費",
			"文書送付先", "FAX送付先", "月別会費内訳", "自宅住所掲載", "備考",
		};

		/// <summary>保存先</summary>
		string file;

		/// <summary>
		/// ログ情報を取得します。
		/// </summary>
		public LogTable Logs { get; private set; }

		/// <summary>
		/// CSV ファイルを作成します。保存先が指定されていない場合は何もしません。
		/// </summary>
		/// <param name="ids_kaiin">出力する会員の会員ID</param>
		public eResut Create(ICollection<int> ids_kaiin)
		{
			eResut result = eResut.None;

			if (file == null)
			{
				return result;
			}

			Logs = new LogTable();

			Logs.Apend(LogTable.eStatus.None, "会員データCSVの作成処理を開始します。");

			//¶ 2026/12/11 CC 会員のほとんどの項目を出すので、会員は「*」で読む。他のテーブルと結合しないので、列名は重ならない
			//¶ 2026/12/11 CC 医療機関・診療科などのマスターは別に読み、ID で引く（Access は LEFT JOIN を重ねると括弧の入れ子が深くなるため）
			string sql = $"SELECT * FROM {TableProp.t_kaiin} ORDER BY {t_kaiin.FCD_Kaiin}";

			DataTable dt = AppGlobal.DB.FillQuery(sql);

			Dictionary<int, DataRow> dic_irk = loadRows(TableProp.t_iryokikan, t_iryokikan.FID_Iryokikan);
			Dictionary<int, DataRow> dic_srk = loadRows(TableProp.t_shinryoka, t_shinryoka.FID_Shinryoka);
			Dictionary<int, DataRow> dic_sgy = loadRows(TableProp.t_shisetsugyomu, t_shisetsugyomu.FID_ShisetsuGyomu);
			Dictionary<int, DataRow> dic_isk = loadRows(TableProp.t_ishikai, t_ishikai.FID_Ishikai);
			Dictionary<int, DataRow> dic_kst = loadRows(TableProp.t_kaisetsushutai, t_kaisetsushutai.FID_Kaisetsushutai);
			Dictionary<int, DataRow> dic_kmc = loadRows(TableProp.t_kumicd, t_kumicd.FID_KumiCode);

			//¶ 2026/12/11 CC 1人に複数ある項目。件数で列を増やさず、1つの列に「、」でつなげる
			Dictionary<int, List<string>> dic_tanto		= loadItems(TableProp.t_kaiin_shinryoka, TableProp.t_shinryoka, t_shinryoka.FID_Shinryoka, t_shinryoka.FSRK_Name, t_shinryoka.FSRK_Code, null);
			Dictionary<int, List<string>> dic_gakkai	= loadItems(TableProp.t_kaiin_gakkai, TableProp.t_gakkai, t_gakkai.FID_Gakkai, t_gakkai.FGKAI_Name, t_gakkai.FGKAI_Code, null);
			Dictionary<int, List<string>> dic_kaihi		= loadItems(TableProp.t_kaiin_kaihi, TableProp.t_kaihi, t_kaihi.FID_Kaihi, t_kaihi.FKaihi_Name, t_kaihi.FCD_Kaihi, t_kaiin_kaihi.FKaihiShiharai);

			//¶ 2026/12/07 CC 指定された会員だけを残す（会員CD順は SQL の並びのまま）
			HashSet<int> ids = new HashSet<int>(ids_kaiin);
			List<DataRow> rows = new List<DataRow>();

			if (dt != null)
			{
				foreach (DataRow row in dt.Rows)
				{
					if (ids.Contains(Cast.Int(row[t_kaiin.FID_Kaiin])) == true)
					{
						rows.Add(row);
					}
				}
			}

			if (rows.Count == 0)
			{
				Logs.Apend(LogTable.eStatus.Error, "出力対象のデータがありません。一覧に表示されている会員がいません。");

				result = eResut.DataNotFound;
			}
			else
			{
				StringBuilder sb = new StringBuilder();

				int cnt_nobirth	= 0;	//¶ 2026/12/07 CC 生年月日が未登録の件数

				sb.AppendLine(string.Join(",", Headers));

				for (int i = 0; i < rows.Count; i++)
				{
					DataRow row = rows[i];

					int id_kaiin	= Cast.Int(row[t_kaiin.FID_Kaiin]);
					DataRow irk		= getRow(dic_irk, row[t_kaiin.FID_Iryokikan]);

					//¶ 2026/12/11 CC 並びは Headers と同じにすること
					List<string> vals = new List<string>()
					{
						//¶ 2026/12/11 CC ここから 23 個は給与管理が読む列。値の形式を変えない
						Cast.String(Cast.Int(row[t_kaiin.FCD_Kaiin])),
						getText(row[t_kaiin.FKaiin_Name]),
						getText(row[t_kaiin.FKaiin_NameKana]),
						getText(row[t_kaiin.FKaiin_NameOld]),
						getNumber(row[t_kaiin.FKaiin_Sex]),
						getDate(row[t_kaiin.FKaiin_DateBirth]),
						getNumber(row[t_kaiin.FKaiin_TypeZaiseki]),
						getText(row[t_kaiin.FKaiin_Post]),
						getText(row[t_kaiin.FKaiin_Addr1]),
						getText(row[t_kaiin.FKaiin_Addr2]),
						getText(row[t_kaiin.FKaiin_Tel1]),
						getText(row[t_kaiin.FKaiin_Tel2]),
						getText(row[t_kaiin.FKaiin_Mail1]),
						getText(row[t_kaiin.FKaiin_Mail2]),
						getNumber(row[t_kaiin.FKaiin_BankCode1]),
						getNumber(row[t_kaiin.FKaiin_BankShitenCode1]),
						getNumber(row[t_kaiin.FKaiin_BankKozaType1]),
						getText(row[t_kaiin.FKaiin_BankKozaNo1]),
						getText(row[t_kaiin.FKaiin_BankKozaName1]),
						getField(irk, t_iryokikan.FIRK_Name),
						getField(getRow(dic_srk, row[t_kaiin.FID_Shinryoka_Main]), t_shinryoka.FSRK_Name),
						getDate(row[t_kaiin.FKaiin_DateNyukai]),
						getDate(row[t_kaiin.FKaiin_DateTaikai]),

						//¶ 2026/12/11 CC 基本
						getText(row[t_kaiin.FKaiin_NameKanaOld]),
						getEnumName(enumKbn.DSex, row[t_kaiin.FKaiin_Sex]),
						getEnumName(enumKbn.DTypeZaiseki, row[t_kaiin.FKaiin_TypeZaiseki]),
						getEnumName(enumKbn.DTypeKaiin, row[t_kaiin.FKaiin_TypeKaiin]),
						getText(row[t_kaiin.FKaiin_Fax]),

						//¶ 2026/12/11 CC 医籍・学歴
						getNumber(row[t_kaiin.FKaiin_IsekiTorokuNo]),
						getDate(row[t_kaiin.FKaiin_DateIsekiToroku]),
						getText(row[t_kaiin.FKaiin_ShusshinKo]),
						getDate(row[t_kaiin.FKaiin_DateSotsugyo], YmFormat),
						getText(row[t_kaiin.FKaiin_ShusshinIn]),
						getDate(row[t_kaiin.FKaiin_DateShuryo], YmFormat),
						getDate(row[t_kaiin.FKaiin_DateShutokuGakui], YmFormat),

						//¶ 2026/12/11 CC 入退会
						getDate(row[t_kaiin.FKaiin_DateShinsei]),
						getDate(row[t_kaiin.FKaiin_DateShonin]),
						getDate(row[t_kaiin.FKaiin_DateToroku]),
						getEnumName(enumKbn.DTypeTaikaiJiyu, row[t_kaiin.FKaiin_TypeTaikaiJiyu]),
						getText(row[t_kaiin.FKaiin_TaikaiEtcmemo]),
						getField(getRow(dic_isk, row[t_kaiin.FID_Ishikai_Idomae]), t_ishikai.FISK_Name),
						getField(getRow(dic_isk, row[t_kaiin.FID_Ishikai_Idosaki]), t_ishikai.FISK_Name),
						getEnumName(enumKbn.DTypeGenmen, row[t_kaiin.FKaiin_TypeGenmen]),

						//¶ 2026/12/11 CC 所属
						getField(irk, t_iryokikan.FIRK_Code),
						getField(irk, t_iryokikan.FIRK_Post),
						getField(irk, t_iryokikan.FIRK_Addr1),
						getField(irk, t_iryokikan.FIRK_Addr2),
						getField(irk, t_iryokikan.FIRK_Tel1),
						getField(irk, t_iryokikan.FIRK_Fax1),
						//¶ 2026/12/11 CC 会員データ入力画面の医療機関欄と同じ内容。開設主体と組は、医療機関が持つ ID からマスターの名称を引く
						getField(irk, t_iryokikan.FIRK_Tsusho),
						getField(irk, t_iryokikan.FIRK_TsushoKana),
						(irk == null) ? "" : getField(getRow(dic_kst, irk[t_iryokikan.FIRK_KaisetsuShutai]), t_kaisetsushutai.FKST_Name),
						(irk == null) ? "" : getBool(irk[t_iryokikan.FIRK_ByoshoUmu], "有", "無"),
						(irk == null) ? "" : getNumber(irk[t_iryokikan.FIRK_Kyoka]),
						getHeisetsu(irk),
						getField(irk, t_iryokikan.FIRK_Memo),
						(irk == null) ? "" : getField(getRow(dic_kmc, irk[t_iryokikan.FIRK_KumiCode]), t_kumicd.FKMC_Name),
						getField(getRow(dic_sgy, row[t_kaiin.FID_ShisetsuGyomu]), t_shisetsugyomu.FSGY_Name),
						joinItems(dic_tanto, id_kaiin),
						joinItems(dic_gakkai, id_kaiin),
						getShiteii(row[t_kaiin.FKaiin_Shiteii]),
						getText(row[t_kaiin.FKaiin_ShiteiiEtc]),

						//¶ 2026/12/11 CC 口座1 の名称（コード・番号・名義は給与管理が読む列にある）
						getBankName(row[t_kaiin.FKaiin_BankCode1]),
						getShitenName(row[t_kaiin.FKaiin_BankCode1], row[t_kaiin.FKaiin_BankShitenCode1]),
						getEnumName(enumKbn.DTypeKoza, row[t_kaiin.FKaiin_BankKozaType1]),

						//¶ 2026/12/11 CC 口座2
						getNumber(row[t_kaiin.FKaiin_BankCode2]),
						getBankName(row[t_kaiin.FKaiin_BankCode2]),
						getNumber(row[t_kaiin.FKaiin_BankShitenCode2]),
						getShitenName(row[t_kaiin.FKaiin_BankCode2], row[t_kaiin.FKaiin_BankShitenCode2]),
						getNumber(row[t_kaiin.FKaiin_BankKozaType2]),
						getEnumName(enumKbn.DTypeKoza, row[t_kaiin.FKaiin_BankKozaType2]),
						getText(row[t_kaiin.FKaiin_BankKozaNo2]),
						getText(row[t_kaiin.FKaiin_BankKozaName2]),

						//¶ 2026/12/11 CC 口座3
						getNumber(row[t_kaiin.FKaiin_BankCode3]),
						getBankName(row[t_kaiin.FKaiin_BankCode3]),
						getNumber(row[t_kaiin.FKaiin_BankShitenCode3]),
						getShitenName(row[t_kaiin.FKaiin_BankCode3], row[t_kaiin.FKaiin_BankShitenCode3]),
						getNumber(row[t_kaiin.FKaiin_BankKozaType3]),
						getEnumName(enumKbn.DTypeKoza, row[t_kaiin.FKaiin_BankKozaType3]),
						getText(row[t_kaiin.FKaiin_BankKozaNo3]),
						getText(row[t_kaiin.FKaiin_BankKozaName3]),

						//¶ 2026/12/11 CC 会費。「会費名(支払方法)」を会費コード順に並べる
						joinItems(dic_kaihi, id_kaiin),

						//¶ 2026/12/11 CC その他。文字は会員データ入力画面のコンボと同じ
						getBool(row[t_kaiin.FKaiin_BunshoSofusaki], "施設", "自宅"),
						getBool(row[t_kaiin.FKaiin_FaxSofusaki], "施設", "自宅"),
						getBool(row[t_kaiin.FKaiin_KaihiUchiwake], "不要", "必要"),
						getBool(row[t_kaiin.FKaiin_JushoKeisai], "可", "不可"),
						getMemo(row[t_kaiin.FKaiin_Memo]),
					};

					//¶ 2026/12/07 CC 給与管理側は氏名と生年月日で人を突き合わせるため、突き合わせできない行を知らせる
					if (vals[5] == "")
					{
						cnt_nobirth++;
						Logs.Apend(LogTable.eStatus.Warning, $"会員CD:{vals[0]} {vals[1]} は生年月日が未登録です。給与管理では取り込めません。");
					}

					sb.AppendLine(string.Join(",", vals.Select(v => escape(v))));
				}

				if (cnt_nobirth > 0)
				{
					Logs.Apend(LogTable.eStatus.None, $"生年月日が未登録の会員は{cnt_nobirth}件です。");
				}
				Logs.Apend(LogTable.eStatus.None, $"一覧に表示されている{rows.Count}件の会員データを作成しました。");

				Logs.Apend(LogTable.eStatus.None, $"CSVファイルを作成します。");
				Logs.Apend(LogTable.eStatus.None, $"ファイルパス：{file}");

				//¶ 2026/12/07 CC ※ FileText の既定の文字コードは実行中に変わり得るため、明示的に指定する
				if (FileText.Write(file, sb.ToString(), Utf8Bom) == false)
				{
					Logs.Apend(LogTable.eStatus.Error, $"ファイルの書き込みに失敗しました。{Path.GetFileName(file)}は、他で使用されている可能性があります。");

					result = eResut.CannotFileSave;
				}
				else
				{
					result = eResut.Success;
				}
			}

			if (result != eResut.Success)
			{
				Logs.Apend(LogTable.eStatus.Error, $"会員データCSVの作成に失敗したため、処理を中断しました。");
			}
			else
			{
				Logs.Apend(LogTable.eStatus.Success, $"会員データCSVの作成が完了しました。");
			}

			return result;
		}

		/// <summary>
		/// 保存先を指定するダイアログを表示します。
		/// ファイル名の初期値は、システム日付から作成した「会員データ_yyMMdd.csv」です。
		/// </summary>
		public void ShowSaveFilePath()
		{
			file = null;

			SaveFileDialog	fd		= new SaveFileDialog();

			fd.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
			fd.FileName			= $"{FileNamePrefix}_{DateTime.Now.ToString("yyMMdd")}.csv";
			fd.Filter			= "CSVファイル|*.csv";
			fd.FilterIndex		= 0;
			fd.Title			= "保存先を指定してください。";
			fd.RestoreDirectory = true;

			if (fd.ShowDialog() == DialogResult.OK)
			{
				file = fd.FileName;
			}
			fd.Dispose();
		}

		/// <summary>
		/// 文字列の項目を取得します。未登録は空文字にし、前後の空白と改行を取り除きます。
		/// </summary>
		string getText(object val)
		{
			return Cast.String(val).Replace("\r", "").Replace("\n", "").Trim();
		}

		/// <summary>
		/// 数値・区分の項目を取得します。未登録と 0 は空文字にします。
		/// </summary>
		string getNumber(object val)
		{
			int num = Cast.Int(val);

			if (num == 0)
			{
				return "";
			}

			return num.ToString();
		}

		/// <summary>
		/// 日付の項目を取得します。未登録は空文字にします。
		/// </summary>
		string getDate(object val)
		{
			return getDate(val, DateFormat);
		}

		/// <summary>
		/// 日付の項目を、指定した書式で取得します。未登録は空文字にします。
		/// </summary>
		string getDate(object val, string format)
		{
			if (val == null || val == DBNull.Value)
			{
				return "";
			}

			DateTime dt = Cast.DateTime(val);

			if (dt == DateTime.MinValue)
			{
				return "";
			}

			return dt.ToString(format);
		}

		/// <summary>
		/// 複数行の文字列の項目（備考）を取得します。1行に1会員を保つため、改行は半角スペースに置き換えます。
		/// </summary>
		string getMemo(object val)
		{
			return Cast.String(val).Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Trim();
		}

		/// <summary>
		/// 区分の名称を取得します。未登録と 0（なし）は空文字にします。
		/// </summary>
		string getEnumName(Dictionary<int, string> dic, object val)
		{
			int num = Cast.Int(val);

			if (num == 0 || dic == null || dic.ContainsKey(num) == false)
			{
				return "";
			}

			return Cast.String(dic[num]);
		}

		/// <summary>
		/// 真偽の項目を、画面と同じ文字で取得します。未登録は空文字にします。
		/// </summary>
		string getBool(object val, string trueText, string falseText)
		{
			if (val == null || val == DBNull.Value)
			{
				return "";
			}

			return (Convert.ToBoolean(val) == true) ? trueText : falseText;
		}

		/// <summary>
		/// 指定医の名称を「、」でつなげて取得します。
		/// </summary>
		string getShiteii(object val)
		{
			int flags = Cast.Int(val);

			List<string> names = new List<string>();

			foreach (KeyValuePair<AppConst.eShiteii, string> s in Shiteiis)
			{
				if ((flags & (int)s.Key) != 0)
				{
					names.Add(s.Value);
				}
			}

			return string.Join(Separator, names);
		}

		/// <summary>
		/// 医療機関の併設の施設（介護施設・その他）を「、」でつなげて取得します。文字は会員データ入力画面のチェックボックスと同じです。
		/// </summary>
		string getHeisetsu(DataRow irk)
		{
			if (irk == null)
			{
				return "";
			}

			List<string> names = new List<string>();

			if (getBool(irk[t_iryokikan.FIRK_Kaigo], "1", "") == "1")
			{
				names.Add("介護施設");
			}
			if (getBool(irk[t_iryokikan.FIRK_Etc], "1", "") == "1")
			{
				names.Add("その他");
			}

			return string.Join(Separator, names);
		}

		/// <summary>
		/// 銀行コードマスタから銀行名を取得します。未登録は空文字にします。
		/// </summary>
		string getBankName(object cd)
		{
			if (Cast.Int(cd) == 0 || AppGlobal.BankCodeMg == null)
			{
				return "";
			}

			BankCode bc = AppGlobal.BankCodeMg.GetBankCode(cd);

			return (bc == null) ? "" : getText(bc.Name);
		}

		/// <summary>
		/// 銀行コードマスタから支店名（画面と同じ表示用の名称）を取得します。未登録は空文字にします。
		/// </summary>
		string getShitenName(object cd, object cd_shiten)
		{
			if (Cast.Int(cd) == 0 || AppGlobal.BankCodeMg == null)
			{
				return "";
			}

			return getText(BankCodeManager.GetShitenDispName(AppGlobal.BankCodeMg.GetBankCodeRow(cd, cd_shiten)));
		}

		/// <summary>
		/// テーブルの全行を読み、ID で引けるようにします。
		/// </summary>
		Dictionary<int, DataRow> loadRows(string table, string fld_id)
		{
			Dictionary<int, DataRow> dic = new Dictionary<int, DataRow>();

			DataTable dt = AppGlobal.DB.FillQuery($"SELECT * FROM {table}");

			if (dt != null)
			{
				foreach (DataRow row in dt.Rows)
				{
					dic[Cast.Int(row[fld_id])] = row;
				}
			}

			return dic;
		}

		/// <summary>
		/// ID に該当する行を取得します。未登録と該当なしは null です。
		/// </summary>
		DataRow getRow(Dictionary<int, DataRow> dic, object id)
		{
			int key = Cast.Int(id);

			if (key == 0 || dic.ContainsKey(key) == false)
			{
				return null;
			}

			return dic[key];
		}

		/// <summary>
		/// 行の文字列の項目を取得します。行が null のときは空文字にします。
		/// </summary>
		string getField(DataRow row, string fld)
		{
			return (row == null) ? "" : getText(row[fld]);
		}

		/// <summary>
		/// 会員ごとの明細（担当診療科・所属学会・会費）の名称を読み、会員ID で引けるようにします。
		/// 支払方法の項目を指定したときは、名称の後ろに「(支払方法)」を付けます。
		/// </summary>
		/// <param name="tbl_child">会員ごとの明細のテーブル</param>
		/// <param name="tbl_master">名称を持つマスター</param>
		/// <param name="fld_id">明細とマスターを結ぶ ID（両方で同じ項目名）</param>
		/// <param name="fld_name">マスターの名称</param>
		/// <param name="fld_order">並び順に使うマスターの項目（コード）</param>
		/// <param name="fld_sub">明細の支払方法。付けないときは null</param>
		Dictionary<int, List<string>> loadItems(string tbl_child, string tbl_master, string fld_id, string fld_name, string fld_order, string fld_sub)
		{
			Dictionary<int, List<string>> dic = new Dictionary<int, List<string>>();

			string sub = (fld_sub == null) ? "" : $", {tbl_child}.{fld_sub} AS {Fld_ItemSub}";

			string sql = $"SELECT {tbl_child}.{t_kaiin.FID_Kaiin} AS {Fld_KaiinID}, {tbl_master}.{fld_name} AS {Fld_ItemName}{sub} " +
						 $"FROM {tbl_child} INNER JOIN {tbl_master} ON {tbl_child}.{fld_id} = {tbl_master}.{fld_id} " +
						 $"ORDER BY {tbl_child}.{t_kaiin.FID_Kaiin}, {tbl_master}.{fld_order}";

			DataTable dt = AppGlobal.DB.FillQuery(sql);

			if (dt != null)
			{
				foreach (DataRow row in dt.Rows)
				{
					string name = getText(row[Fld_ItemName]);

					if (name == "")
					{
						continue;
					}

					if (fld_sub != null)
					{
						string shiharai = getEnumName(enumKbn.DShiharai, row[Fld_ItemSub]);

						if (shiharai != "")
						{
							name += $"({shiharai})";
						}
					}

					int id = Cast.Int(row[Fld_KaiinID]);

					if (dic.ContainsKey(id) == false)
					{
						dic.Add(id, new List<string>());
					}
					dic[id].Add(name);
				}
			}

			return dic;
		}

		/// <summary>
		/// 会員の明細の名称を「、」でつなげて取得します。明細がないときは空文字です。
		/// </summary>
		string joinItems(Dictionary<int, List<string>> dic, int id_kaiin)
		{
			if (dic.ContainsKey(id_kaiin) == false)
			{
				return "";
			}

			return string.Join(Separator, dic[id_kaiin]);
		}

		/// <summary>
		/// CSV の1項目として出力できる形にします。カンマ・ダブルクォートを含む場合は、ダブルクォートで囲みます。
		/// </summary>
		string escape(string val)
		{
			if (val.IndexOf(',') >= 0 || val.IndexOf('"') >= 0)
			{
				return "\"" + val.Replace("\"", "\"\"") + "\"";
			}

			return val;
		}
	}
}
