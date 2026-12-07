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
	/// 給与管理（FMKyuyo）のスタッフ情報へ取り込むための、会員データの CSV ファイル作成クラス
	/// 指定された会員（会員データ画面の一覧に表示されている会員）を会員CD順に、1行目を見出しとして UTF-8（BOM 付き）・カンマ区切りで出力します。
	/// 性別・在籍区分・口座区分は区分の値（数字）、日付は yyyy/MM/dd で出力します。
	/// </summary>
	public class AppKyuyoCsvFile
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
		const string FileNamePrefix	= "会員データ_給与管理用";
		/// <summary>日付の書式</summary>
		const string DateFormat		= "yyyy/MM/dd";
		/// <summary>所属医療機関名の列名（SQL の別名）</summary>
		const string Fld_IrkName	= "IrkName";
		/// <summary>診療科目（主）名の列名（SQL の別名）</summary>
		const string Fld_SrkName	= "SrkName";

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

			Logs.Apend(LogTable.eStatus.None, "給与管理用CSVの作成処理を開始します。");

			//¶ 2026/12/07 CC 所属医療機関名・診療科目（主）名は、取込時に人を見分けるための参考用
			//¶ 2026/12/07 CC ※ 複数テーブルに同名の列があるため「*」は使わず、必要な列だけを明示する
			string[] flds =
			{
				t_kaiin.FID_Kaiin, t_kaiin.FCD_Kaiin, t_kaiin.FKaiin_Name, t_kaiin.FKaiin_NameKana, t_kaiin.FKaiin_NameOld,
				t_kaiin.FKaiin_Sex, t_kaiin.FKaiin_DateBirth, t_kaiin.FKaiin_TypeZaiseki,
				t_kaiin.FKaiin_Post, t_kaiin.FKaiin_Addr1, t_kaiin.FKaiin_Addr2,
				t_kaiin.FKaiin_Tel1, t_kaiin.FKaiin_Tel2, t_kaiin.FKaiin_Mail1, t_kaiin.FKaiin_Mail2,
				t_kaiin.FKaiin_BankCode1, t_kaiin.FKaiin_BankShitenCode1, t_kaiin.FKaiin_BankKozaType1,
				t_kaiin.FKaiin_BankKozaNo1, t_kaiin.FKaiin_BankKozaName1,
				t_kaiin.FKaiin_DateNyukai, t_kaiin.FKaiin_DateTaikai,
			};

			string sql = $"SELECT " +
						 string.Join(", ", flds.Select(f => $"{TableProp.t_kaiin}.{f}")) + ", " +
						 $"{TableProp.t_iryokikan}.{t_iryokikan.FIRK_Name} AS {Fld_IrkName}, " +
						 $"{TableProp.t_shinryoka}.{t_shinryoka.FSRK_Name} AS {Fld_SrkName} " +
						 $"FROM ({TableProp.t_kaiin} " +
						 $"LEFT JOIN {TableProp.t_iryokikan} ON {TableProp.t_kaiin}.{t_kaiin.FID_Iryokikan} = {TableProp.t_iryokikan}.{t_iryokikan.FID_Iryokikan}) " +
						 $"LEFT JOIN {TableProp.t_shinryoka} ON {TableProp.t_kaiin}.{t_kaiin.FID_Shinryoka_Main} = {TableProp.t_shinryoka}.{t_shinryoka.FID_Shinryoka} " +
						 $"ORDER BY {TableProp.t_kaiin}.{t_kaiin.FCD_Kaiin}";

			DataTable dt = AppGlobal.DB.FillQuery(sql);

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

					string[] vals =
					{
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
						getText(row[Fld_IrkName]),
						getText(row[Fld_SrkName]),
						getDate(row[t_kaiin.FKaiin_DateNyukai]),
						getDate(row[t_kaiin.FKaiin_DateTaikai]),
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
				Logs.Apend(LogTable.eStatus.Error, $"給与管理用CSVの作成に失敗したため、処理を中断しました。");
			}
			else
			{
				Logs.Apend(LogTable.eStatus.Success, $"給与管理用CSVの作成が完了しました。");
			}

			return result;
		}

		/// <summary>
		/// 保存先を指定するダイアログを表示します。
		/// ファイル名の初期値は、システム日付から作成した「会員データ_給与管理用_yyMMdd.csv」です。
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
			if (val == null || val == DBNull.Value)
			{
				return "";
			}

			DateTime dt = Cast.DateTime(val);

			if (dt == DateTime.MinValue)
			{
				return "";
			}

			return dt.ToString(DateFormat);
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
