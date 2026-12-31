using ComponentIO;
using System;
using System.Collections.Generic;
using System.Data;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 医療機関マスターのExcel取込
	/// 医療機関コードをキーに、あれば上書き・なければ追加する。Excelにない医療機関は変更しない。
	/// </summary>
	public class AppExcelImportIryoKikan : AppExcelImport2
	{
		// Excelの見出し名（半角カナ・全角数字は元ファイルの表記のまま）
		const string COL_Code = "医療機関ｺｰﾄﾞ";
		const string COL_Name = "施設正式名";
		const string COL_Kana = "施設ｶﾅ";
		const string COL_Post = "郵便番号";
		const string COL_Addr1 = "住所１";
		const string COL_Addr2 = "住所２";
		const string COL_Tel = "TEL";
		const string COL_Fax = "FAX";
		const string COL_Taikai = "退会区分";
		const string COL_Kumi = "組ｺｰﾄﾞ";
		/// <summary>診療科目の見出しの先頭（診療科目１～診療科目10）</summary>
		const string COL_ShinryokaPrefix = "診療科目";

		//¶ 2026/12/02 CC 以下、旧システムのテキスト出力（医療機関M.txt）にある列。旧形式のExcelにはないため、列があるときだけ使う
		const string COL_Tel2 = "電話番号";
		const string COL_Tsusho = "施設漢字通称";
		const string COL_TsushoKana = "施設通称ｶﾅ";
		/// <summary>診療科目の名称の見出しの先頭（診療科目名１～）。コードの列と区別するために使う</summary>
		const string COL_ShinryokaNamePrefix = "診療科目名";
		const string COL_Hyobo = "標榜科目";
		const string COL_Kaisetsu = "開設主体";
		const string COL_Byosho = "病床有無";
		const string COL_Kyoka = "許可病床";
		const string COL_Kaigo = "併設施設１(介護施設)";
		const string COL_Etc = "併設施設２(その他)";
		const string COL_HeisetsuName = "併設施設名";

		/// <summary>標榜科目の区切り文字</summary>
		const char HYOBO_Separator = '、';
		/// <summary>標榜科目の名称が診療科マスターに当たらないときに使う「その他」の診療科コード</summary>
		const int SRK_Sonota = 800;

		const string TAIKAI_Kaiin = "会員";
		const string TAIKAI_Taikai = "退会";
		const string BYOSHO_Ari = "有";
		const string BYOSHO_Nashi = "無";

		/// <summary>
		/// 医療機関の診療科1件分
		/// </summary>
		class ShinryoItem
		{
			/// <summary>診療科のID</summary>
			public int ID;
			/// <summary>診療科目（○）か。falseは標榜科目のみ</summary>
			public bool Chk;
		}

		/// <summary>
		/// 検証済みの1行分
		/// </summary>
		class ImportRow
		{
			public int Code;
			public string Name;
			public string Kana;
			public string Post;
			public string Addr1;
			public string Addr2;
			public string Tel;
			public string Fax;
			public bool TaikaiKbn;
			/// <summary>組コードのID。未入力はnull</summary>
			public int? KumiID;
			/// <summary>診療科（標榜科目の並び順。標榜科目にない診療科目は後ろに付ける）</summary>
			public List<ShinryoItem> Shinryokas = new List<ShinryoItem>();
			//¶ 2026/12/02 CC 以下、テキスト出力にだけある項目
			public string Tsusho;
			public string TsushoKana;
			/// <summary>開設主体のID。未設定はnull</summary>
			public int? KaisetsuID;
			public bool ByoshoUmu;
			/// <summary>許可病床。病床なしはnull</summary>
			public int? Kyoka;
			public bool Kaigo;
			public bool Etc;
			public string HeisetsuName;
		}

		List<ImportRow> rows;

		//¶ 2026/12/02 CC 列の有無（旧形式のExcelにない列は、登録済みの値を変えない）
		bool hasTsusho;
		bool hasKaisetsu;
		bool hasByosho;
		bool hasKyoka;
		bool hasKaigo;
		bool hasEtc;
		bool hasHeisetsuName;

		/// <summary>診療科コードの読み替え（旧システムのコード → 診療科）</summary>
		Dictionary<int, Shinryoka> dicYomiCode;
		/// <summary>標榜科目の名称の読み替え（旧システムの名称 → 診療科）</summary>
		Dictionary<string, Shinryoka> dicYomiName;
		/// <summary>診療科マスターの名称 → 診療科</summary>
		Dictionary<string, Shinryoka> dicSrkName;
		/// <summary>標榜科目を「その他」で登録した件数</summary>
		int cntSonota;

		/// <summary>
		/// 診療科目読み替え表（CSV）のパス。空の場合は読み替えをしません。
		/// </summary>
		public string YomikaePath { get; set; }

		/// <summary>
		/// 取込前に、医療機関と医療機関の診療科を全て削除するか。
		/// 削除は検証が通った後に行うため、Excelにエラーがあれば削除しません。
		/// </summary>
		public bool ClearAll { get; set; }

		/// <summary>
		/// 必須の見出し名
		/// </summary>
		protected override string[] RequiredColumns
		{
			get
			{
				return new string[]
				{
					//¶ 2026/12/02 CC 電話番号は見出しが2通り（TEL／電話番号）あるため、validateData() で確認する
					COL_Code, COL_Name, COL_Kana, COL_Post, COL_Addr1, COL_Addr2,
					COL_Fax, COL_Taikai, COL_Kumi,
				};
			}
		}

		/// <summary>
		/// 読み込んだデータを検証します。
		/// </summary>
		protected override bool validateData()
		{
			rows = new List<ImportRow>();

			int cnt_error = 0;
			Dictionary<int, int> codes = new Dictionary<int, int>(); // 医療機関コード → Excelの行番号

			// 診療科目の列（Excelの列順）
			List<string> shinryoCols = new List<string>();
			foreach (DataColumn col in dtSrc.Columns)
			{
				//¶ 2026/12/02 CC 名称の列（診療科目名１～）は対象外
				if (col.ColumnName.StartsWith(COL_ShinryokaPrefix) == true &&
					col.ColumnName.StartsWith(COL_ShinryokaNamePrefix) == false)
				{
					shinryoCols.Add(col.ColumnName);
				}
			}

			//¶ 2026/12/02 CC 電話番号の見出し（旧形式のExcelは TEL、テキスト出力は 電話番号）
			string colTel = COL_Tel;
			if (dtSrc.Columns.Contains(COL_Tel) == false)
			{
				colTel = COL_Tel2;

				if (dtSrc.Columns.Contains(COL_Tel2) == false)
				{
					Log.Apend(LogTable.eStatus.Error, $"指定されたファイルは、取込対象のファイルではありません。（見出し「{COL_Tel}」「{COL_Tel2}」のどちらもありません）");
					return false;
				}
			}

			hasTsusho = dtSrc.Columns.Contains(COL_Tsusho) && dtSrc.Columns.Contains(COL_TsushoKana);
			hasKaisetsu = dtSrc.Columns.Contains(COL_Kaisetsu);
			hasByosho = dtSrc.Columns.Contains(COL_Byosho);
			hasKyoka = dtSrc.Columns.Contains(COL_Kyoka);
			hasKaigo = dtSrc.Columns.Contains(COL_Kaigo);
			hasEtc = dtSrc.Columns.Contains(COL_Etc);
			hasHeisetsuName = dtSrc.Columns.Contains(COL_HeisetsuName);
			bool hasHyobo = dtSrc.Columns.Contains(COL_Hyobo);
			cntSonota = 0;

			// 診療科マスターの名称（標榜科目の名称を当てるために使う）
			dicSrkName = new Dictionary<string, Shinryoka>();
			foreach (DataRow srow in AppGlobal.DB.GetFillTable(TableProp.t_shinryoka).Rows)
			{
				string name = Cast.String(srow[t_shinryoka.FSRK_Name]).Trim();
				Shinryoka sk = AppGlobal.Shinryokas.GetCode(srow[t_shinryoka.FSRK_Code]);

				if (name != "" && sk != null && dicSrkName.ContainsKey(name) == false)
				{
					dicSrkName.Add(name, sk);
				}
			}

			if (loadYomikae(YomikaePath, out dicYomiCode, out dicYomiName) == false)
			{
				return false;
			}

			//¶ 2026/12/02 CC 標榜科目の名称が当たらないときの登録先。標榜科目の列があるのにマスターにない場合は先に止める
			Shinryoka skSonota = AppGlobal.Shinryokas.GetCode(SRK_Sonota);
			if (hasHyobo == true && skSonota == null)
			{
				Log.Apend(LogTable.eStatus.Error, $"診療科マスターに「その他」（コード{SRK_Sonota}）が登録されていません。標榜科目の名称が当たらない場合の登録先がありません。");
				return false;
			}

			DataTable def = t_iryokikan.GetTable(); //¶ 2027/01/01 CC 列の長さを調べるための定義（QA-184）

			foreach (DataRow src in dtSrc.Rows)
			{
				int rowno = getRowNo(src);
				bool ok = true;
				ImportRow rec = new ImportRow();

				// 医療機関コード
				string code = getValue(src, COL_Code);
				if (int.TryParse(code, out rec.Code) == false || rec.Code <= 0 || rec.Code > AppDbID.Max_Code)
				{
					Log.Apend(LogTable.eStatus.Error, $"{rowno}行目：医療機関コード「{code}」が正しくありません。");
					cnt_error++;
					continue;
				}

				string who = $"{rowno}行目（{rec.Code}）";

				if (codes.ContainsKey(rec.Code) == true)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：医療機関コードが{codes[rec.Code]}行目と重複しています。");
					ok = false;
				}
				else
				{
					codes.Add(rec.Code, rowno);
				}

				rec.Name = getValue(src, COL_Name);
				rec.Kana = getValue(src, COL_Kana);
				rec.Post = getValue(src, COL_Post);
				rec.Addr1 = getValue(src, COL_Addr1);
				rec.Addr2 = getValue(src, COL_Addr2);

				//¶ 2026/12/31 CC 医療機関マスタの画面と同じく、施設名を必須にする。文字列で登録する列は、画面では入力できない文字も知らせる（QA-105）
				if (isEmpty(rec.Name) == true)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：{COL_Name}が入力されていません。");
					ok = false;
				}
				ok &= checkControlChar(src, who, COL_Name, COL_Kana, COL_Post, COL_Addr1, COL_Addr2, colTel, COL_Fax, COL_HeisetsuName);

				//¶ 2027/01/01 CC 長すぎて、登録のときに後ろが切れる値を知らせる（QA-184）
				ok &= checkLength(def, t_iryokikan.FIRK_Name, rec.Name, who, COL_Name);
				ok &= checkLength(def, t_iryokikan.FIRK_Kana, rec.Kana, who, COL_Kana);
				ok &= checkLength(def, t_iryokikan.FIRK_Post, rec.Post, who, COL_Post);
				ok &= checkLength(def, t_iryokikan.FIRK_Addr1, rec.Addr1, who, COL_Addr1);
				ok &= checkLength(def, t_iryokikan.FIRK_Addr2, rec.Addr2, who, COL_Addr2);

				// TEL・FAX
				bool warn;
				rec.Tel = formatTel(getValue(src, colTel), out warn);
				if (checkLength(def, t_iryokikan.FIRK_Tel1, rec.Tel, who, colTel) == false) //¶ 2027/01/01 CC （QA-184）
				{
					ok = false;
				}
				else
				if (warn == true)
				{
					Log.Apend(LogTable.eStatus.Warning, $"{who}：TEL「{rec.Tel}」は区切り位置を判定できないため、ハイフンなしで登録します。");
				}
				rec.Fax = formatTel(getValue(src, COL_Fax), out warn);
				if (checkLength(def, t_iryokikan.FIRK_Fax1, rec.Fax, who, COL_Fax) == false) //¶ 2027/01/01 CC （QA-184）
				{
					ok = false;
				}
				else
				if (warn == true)
				{
					Log.Apend(LogTable.eStatus.Warning, $"{who}：FAX「{rec.Fax}」は区切り位置を判定できないため、ハイフンなしで登録します。");
				}

				// 退会区分
				string taikai = getValue(src, COL_Taikai);
				if (taikai == TAIKAI_Kaiin)
				{
					rec.TaikaiKbn = true;
				}
				else
				if (taikai == TAIKAI_Taikai)
				{
					rec.TaikaiKbn = false;
				}
				else
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：退会区分「{taikai}」が正しくありません。（{TAIKAI_Kaiin}／{TAIKAI_Taikai}）");
					ok = false;
				}

				// 組コード（コード → ID）
				string kumi = getValue(src, COL_Kumi);
				if (kumi != "")
				{
					int kumicd;
					KumiCode kc = null;

					if (int.TryParse(kumi, out kumicd) == true)
					{
						kc = AppGlobal.KumiCodes.GetCode(kumicd);
					}

					if (kc == null)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：組コード「{kumi}」が組コードマスターに登録されていません。");
						ok = false;
					}
					else
					{
						rec.KumiID = kc.ID;
					}
				}

				//¶ 2026/12/02 CC 以下、テキスト出力にだけある項目
				if (hasTsusho == true)
				{
					ok &= checkControlChar(src, who, COL_Tsusho, COL_TsushoKana); //¶ 2026/12/31 CC （QA-105）
					ok &= checkLength(def, t_iryokikan.FIRK_Tsusho, getValue(src, COL_Tsusho), who, COL_Tsusho); //¶ 2027/01/01 CC （QA-184）
					ok &= checkLength(def, t_iryokikan.FIRK_TsushoKana, getValue(src, COL_TsushoKana), who, COL_TsushoKana);

					// 通称・通称カナが空の場合は、正式名・カナを入れる
					rec.Tsusho = getValue(src, COL_Tsusho);
					if (rec.Tsusho == "")
					{
						rec.Tsusho = rec.Name;
					}
					rec.TsushoKana = getValue(src, COL_TsushoKana);
					if (rec.TsushoKana == "")
					{
						rec.TsushoKana = rec.Kana;
					}
				}

				// 開設主体（コード → ID）。空と0は未設定
				if (hasKaisetsu == true)
				{
					string kst = getValue(src, COL_Kaisetsu);
					int kstcd = 0;

					if (kst != "" && int.TryParse(kst, out kstcd) == false)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：開設主体「{kst}」が正しくありません。");
						ok = false;
					}
					else
					if (kstcd != 0)
					{
						Kaisetsushutai ks = AppGlobal.Kaisetsushutais.GetCode(kstcd);

						if (ks == null)
						{
							Log.Apend(LogTable.eStatus.Error, $"{who}：開設主体「{kst}」が開設主体マスターに登録されていません。");
							ok = false;
						}
						else
						{
							rec.KaisetsuID = ks.ID;
						}
					}
				}

				// 病床有無（空は無）
				if (hasByosho == true)
				{
					string byosho = getValue(src, COL_Byosho);

					if (byosho == BYOSHO_Ari)
					{
						rec.ByoshoUmu = true;
					}
					else
					if (byosho != BYOSHO_Nashi && byosho != "")
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：病床有無「{byosho}」が正しくありません。（{BYOSHO_Ari}／{BYOSHO_Nashi}）");
						ok = false;
					}
				}

				// 許可病床
				if (hasKyoka == true)
				{
					string kyoka = getValue(src, COL_Kyoka);
					int num = 0;

					if (kyoka != "" && (int.TryParse(kyoka, out num) == false || num < 0 || num > 9999))
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：許可病床「{kyoka}」が正しくありません。");
						ok = false;
					}
					else
					if (hasByosho == true && rec.ByoshoUmu == false)
					{
						//¶ 2026/12/02 CC 医療機関マスタ画面は、病床「無」のとき許可病床を空にする。取込も同じ扱いにする
						if (num > 0)
						{
							Log.Apend(LogTable.eStatus.Warning, $"{who}：病床有無が「{BYOSHO_Ari}」ではないため、許可病床「{kyoka}」は登録しません。");
						}
					}
					else
					{
						rec.Kyoka = num;
					}
				}

				// 併設施設（1：あり）
				if (hasKaigo == true && parseFlag(getValue(src, COL_Kaigo), out rec.Kaigo) == false)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：{COL_Kaigo}「{getValue(src, COL_Kaigo)}」が正しくありません。（0／1）");
					ok = false;
				}
				if (hasEtc == true && parseFlag(getValue(src, COL_Etc), out rec.Etc) == false)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：{COL_Etc}「{getValue(src, COL_Etc)}」が正しくありません。（0／1）");
					ok = false;
				}

				//¶ 2026/12/02 CC 併設施設名は、会員画面の「併設の施設-その他名称」と同じ IRK_Memo へ登録する（ユーザー了承）
				rec.HeisetsuName = getValue(src, COL_HeisetsuName);
				ok &= checkLength(def, t_iryokikan.FIRK_Memo, rec.HeisetsuName, who, COL_HeisetsuName); //¶ 2027/01/01 CC （QA-184）

				// 診療科目（コード → 診療科）。0は未設定
				List<int> srkids = new List<int>();

				foreach (string colname in shinryoCols)
				{
					string srk = getValue(src, colname);
					if (srk == "")
					{
						continue;
					}

					int srkcd;
					Shinryoka sk = null;

					if (int.TryParse(srk, out srkcd) == true)
					{
						if (srkcd == 0)
						{
							continue;
						}

						//¶ 2026/12/02 CC 読み替え表にあるコードは、そちらの診療科を使う（同じコードで別の科がマスターにあるため）
						if (dicYomiCode.ContainsKey(srkcd) == true)
						{
							sk = dicYomiCode[srkcd];
						}
						else
						{
							sk = AppGlobal.Shinryokas.GetCode(srkcd);
						}
					}

					if (sk == null)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：{colname}「{srk}」が診療科マスターに登録されていません。");
						ok = false;
					}
					else
					if (srkids.Contains(sk.ID) == true)
					{
						Log.Apend(LogTable.eStatus.Warning, $"{who}：{colname}「{srk}」は同じ行で重複しているため、1件だけ登録します。");
					}
					else
					{
						srkids.Add(sk.ID);
					}
				}

				//¶ 2026/12/02 CC 標榜科目は全て診療科の一覧へ登録し、診療科目１～１０に当たる行に「○」を付ける
				if (hasHyobo == true)
				{
					foreach (string part in getValue(src, COL_Hyobo).Split(HYOBO_Separator))
					{
						string name = part.Trim();
						if (name == "")
						{
							continue;
						}

						Shinryoka sk;

						if (dicYomiName.ContainsKey(name) == true)
						{
							sk = dicYomiName[name];
						}
						else
						if (dicSrkName.ContainsKey(name) == true)
						{
							sk = dicSrkName[name];
						}
						else
						{
							sk = skSonota;
							cntSonota++;
							Log.Apend(LogTable.eStatus.Warning, $"{who}：標榜科目「{name}」は診療科マスターにないため、「その他」（{SRK_Sonota}）で登録します。");
						}

						if (findShinryo(rec.Shinryokas, sk.ID) == null)
						{
							rec.Shinryokas.Add(new ShinryoItem() { ID = sk.ID, Chk = srkids.Contains(sk.ID) });
						}
					}
				}

				// 標榜科目にない診療科目は、「○」付きで後ろに付ける
				foreach (int srkid in srkids)
				{
					if (findShinryo(rec.Shinryokas, srkid) == null)
					{
						rec.Shinryokas.Add(new ShinryoItem() { ID = srkid, Chk = true });
					}
				}

				if (ok == true)
				{
					rows.Add(rec);
				}
				else
				{
					cnt_error++;
				}
			}

			if (cnt_error > 0)
			{
				Log.Apend(LogTable.eStatus.Error, $"{cnt_error}件の行にエラーがあります。");
				return false;
			}

			return true;
		}

		/// <summary>
		/// 0／1の値を真偽値にします。空は0として扱います。
		/// </summary>
		/// <returns>正しい値：true</returns>
		bool parseFlag(string src, out bool value)
		{
			value = (src == "1");

			return src == "" || src == "0" || src == "1";
		}

		/// <summary>
		/// 診療科の一覧から、IDが同じものを探します。
		/// </summary>
		ShinryoItem findShinryo(List<ShinryoItem> list, int id)
		{
			foreach (ShinryoItem item in list)
			{
				if (item.ID == id)
				{
					return item;
				}
			}

			return null;
		}

		/// <summary>
		/// 診療科の一覧を、ログ表示用の文字列にします。診療科目には「○」を付けます。
		/// </summary>
		string toShinryoString(List<ShinryoItem> list)
		{
			List<string> names = new List<string>();

			foreach (ShinryoItem item in list)
			{
				Shinryoka sk = AppGlobal.Shinryokas.Get(item.ID);
				string name = (sk == null) ? $"ID{item.ID}" : Cast.String(sk.XRow.Row[t_shinryoka.FSRK_Name]);

				names.Add(((item.Chk == true) ? "○" : "") + name);
			}

			return string.Join("、", names);
		}

		/// <summary>
		/// 検証済みのデータをDBへ反映します。
		/// </summary>
		protected override bool updateData()
		{
			DataTable tblKikan = AppGlobal.DB.GetFillTable(TableProp.t_iryokikan);
			DataTable tblShinryo = AppGlobal.DB.GetFillTable(TableProp.t_iryokikan_shinryoka);

			try
			{
				if (ClearAll == true)
				{
					//¶ 2026/11/14 CC 全クリア。以降は既存データなしとして全件を追加する（IDは1から振り直しになる）
					int cnt_del = tblKikan.Rows.Count;

					foreach (DataRow row in tblShinryo.Select())
					{
						row.Delete();
					}
					foreach (DataRow row in tblKikan.Select())
					{
						row.Delete();
					}

					if (CheckOnly == true)
					{
						//¶ 2026/12/02 CC 突合ではバッファ上で削除して差分を出し、最後に取り消す
						Log.Apend(LogTable.eStatus.None, $"移行では、登録済みの医療機関{cnt_del}件を削除してから取り込みます。");
					}
					else
					{
						Log.Apend(LogTable.eStatus.None, $"登録済みの医療機関{cnt_del}件を削除しました。");
						//¶ 2026/11/14 CC 会員は医療機関をIDで参照しているが、付け替えはしない（会員も取込し直す前提。ユーザー了承）
						Log.Apend(LogTable.eStatus.Warning, "医療機関のIDを振り直したため、登録済みの会員の所属医療機関は再設定が必要です。");
					}
				}

				// 既存の医療機関（コード → 行）と、IDの最大値
				Dictionary<int, DataRow> dicKikan = new Dictionary<int, DataRow>();
				int maxid = 0;

				foreach (DataRow row in tblKikan.Rows)
				{
					if (row.RowState == DataRowState.Deleted)
					{
						continue;
					}

					t_iryokikan xrow = new t_iryokikan(row);

					int cd = Cast.Int(xrow.IRK_Code_Null);
					if (dicKikan.ContainsKey(cd) == false)
					{
						dicKikan.Add(cd, row);
					}
					if (xrow.ID_Iryokikan > maxid)
					{
						maxid = xrow.ID_Iryokikan;
					}
				}

				// 既存の診療科（医療機関ID → 行。登録順）
				Dictionary<int, List<DataRow>> dicShinryo = new Dictionary<int, List<DataRow>>();

				foreach (DataRow row in tblShinryo.Rows)
				{
					if (row.RowState == DataRowState.Deleted)
					{
						continue;
					}

					int id =Cast.Int(row[t_iryokikan_shinryoka.FID_Iryokikan]);

					if (dicShinryo.ContainsKey(id) == false)
					{
						dicShinryo.Add(id, new List<DataRow>());
					}
					dicShinryo[id].Add(row);
				}

				//¶ 2026/12/02 CC DBから読んだ行の並びは登録順とは限らないため、登録順（オートナンバー）に並べ直してから比べる
				if (tblShinryo.Columns.Contains(F_IdAuto) == true)
				{
					foreach (int key in new List<int>(dicShinryo.Keys))
					{
						dicShinryo[key] = sortByIdAuto(dicShinryo[key]);
					}
				}

				int cnt_add = 0;
				int cnt_update = 0;
				int cnt_same = 0;

				foreach (ImportRow rec in rows)
				{
					DataRow row;
					bool isnew = false;
					bool changed = false;

					if (dicKikan.ContainsKey(rec.Code) == true)
					{
						row = dicKikan[rec.Code];
					}
					else
					{
						//¶ 2026/11/14 CC Excelにない項目は、追加時のみ既定値を入れる（病床有無＝無、併設＝なし）。更新時は既存値を残す
						isnew = true;
						maxid++;

						row = tblKikan.NewRow();
						row[t_iryokikan.FID_Iryokikan] = maxid;
						row[t_iryokikan.FIRK_Code] = rec.Code;
						row[t_iryokikan.FIRK_ByoshoUmu] = false;
						row[t_iryokikan.FIRK_Kaigo] = false;
						row[t_iryokikan.FIRK_Etc] = false;
					}

					//¶ 2026/12/02 CC 登録済みの行は、変更前後の値をログへ出す（突合で差分を確かめるため）
					string who = $"医療機関 {rec.Code}";

					changed |= setValueLog(row, t_iryokikan.FIRK_Name, rec.Name, who, "施設正式名");
					changed |= setValueLog(row, t_iryokikan.FIRK_Kana, rec.Kana, who, "施設カナ");
					if (hasTsusho == true)
					{
						changed |= setValueLog(row, t_iryokikan.FIRK_Tsusho, rec.Tsusho, who, "通称");
						changed |= setValueLog(row, t_iryokikan.FIRK_TsushoKana, rec.TsushoKana, who, "通称カナ");
					}
					else
					{
						//¶ 2026/11/14 CC Excelに通称の列がないため、通称が空なら正式名を、通称カナが空ならカナを入れる（入力済みの通称は変えない）
						if (isEmpty(row[t_iryokikan.FIRK_Tsusho]) == true)
						{
							changed |= setValueLog(row, t_iryokikan.FIRK_Tsusho, rec.Name, who, "通称");
						}
						if (isEmpty(row[t_iryokikan.FIRK_TsushoKana]) == true)
						{
							changed |= setValueLog(row, t_iryokikan.FIRK_TsushoKana, rec.Kana, who, "通称カナ");
						}
					}
					changed |= setValueLog(row, t_iryokikan.FIRK_Post, rec.Post, who, "郵便番号");
					changed |= setValueLog(row, t_iryokikan.FIRK_Addr1, rec.Addr1, who, "住所１");
					changed |= setValueLog(row, t_iryokikan.FIRK_Addr2, rec.Addr2, who, "住所２");
					changed |= setValueLog(row, t_iryokikan.FIRK_Tel1, rec.Tel, who, "電話番号");
					changed |= setValueLog(row, t_iryokikan.FIRK_Fax1, rec.Fax, who, "FAX");
					changed |= setValueLog(row, t_iryokikan.FIRK_TaikaiKbn, rec.TaikaiKbn, who, "退会区分");
					changed |= setValueLog(row, t_iryokikan.FIRK_KumiCode, rec.KumiID, who, "組コード(ID)");
					//¶ 2026/12/02 CC テキスト出力にだけある項目。列がない場合は登録済みの値を変えない
					if (hasKaisetsu == true)
					{
						changed |= setValueLog(row, t_iryokikan.FIRK_KaisetsuShutai, rec.KaisetsuID, who, "開設主体(ID)");
					}
					if (hasByosho == true)
					{
						changed |= setValueLog(row, t_iryokikan.FIRK_ByoshoUmu, rec.ByoshoUmu, who, "病床有無");
					}
					if (hasKyoka == true)
					{
						changed |= setValueLog(row, t_iryokikan.FIRK_Kyoka, rec.Kyoka, who, "許可病床");
					}
					if (hasKaigo == true)
					{
						changed |= setValueLog(row, t_iryokikan.FIRK_Kaigo, rec.Kaigo, who, "併設施設（介護施設）");
					}
					if (hasEtc == true)
					{
						changed |= setValueLog(row, t_iryokikan.FIRK_Etc, rec.Etc, who, "併設施設（その他）");
					}
					if (hasHeisetsuName == true)
					{
						changed |= setValueLog(row, t_iryokikan.FIRK_Memo, rec.HeisetsuName, who, "併設施設名");
					}

					int id = Cast.Int(row[t_iryokikan.FID_Iryokikan]);

					// 診療科目は、内容が変わる場合だけ入れ直す
					List<DataRow> olds = null;
					if (dicShinryo.ContainsKey(id) == true)
					{
						olds = dicShinryo[id];
					}

					if (isSameShinryoka(olds, rec.Shinryokas) == false)
					{
						changed = true;

						if (isnew == false)
						{
							List<ShinryoItem> befores = new List<ShinryoItem>();
							if (olds != null)
							{
								foreach (DataRow old in olds)
								{
									befores.Add(new ShinryoItem()
									{
										ID = Cast.Int(old[t_iryokikan_shinryoka.FID_Shinryoka]),
										Chk = Cast.Bool(old[t_iryokikan_shinryoka.FChk_Shinryoka]),
									});
								}
							}
							appendDiffLog($"{who}：診療科「{toShinryoString(befores)}」→「{toShinryoString(rec.Shinryokas)}」");
						}

						if (olds != null)
						{
							foreach (DataRow old in olds)
							{
								old.Delete();
							}
						}

						foreach (ShinryoItem item in rec.Shinryokas)
						{
							DataRow nrow = tblShinryo.NewRow();
							nrow[t_iryokikan_shinryoka.FID_Iryokikan] = id;
							nrow[t_iryokikan_shinryoka.FID_Shinryoka] = item.ID;
							nrow[t_iryokikan_shinryoka.FChk_Shinryoka] = item.Chk;
							tblShinryo.Rows.Add(nrow);
						}
					}

					//¶ 2026/12/22 CC 移行で登録・変更した行は、最終更新者を空にする（移行した担当者（SU）が、帳票の最終更新者に出ていた）。
					//¶ 2026/12/22 CC 画面で保存した時点で、その担当者が入る
					if (isnew == true)
					{
						row[t_iryokikan.FLastUpdateUser] = DBNull.Value;
						tblKikan.Rows.Add(row);
						cnt_add++;
					}
					else
					if (changed == true)
					{
						row[t_iryokikan.FLastUpdateUser] = DBNull.Value;
						cnt_update++;
					}
					else
					{
						cnt_same++;
					}
				}

				if (cntSonota > 0)
				{
					Log.Apend(LogTable.eStatus.None, $"標榜科目を「その他」で登録：{cntSonota}件");
				}

				if (CheckOnly == true)
				{
					//¶ 2026/12/02 CC 突合のみの場合は、バッファ上の変更を取り消してDBを更新しない
					tblKikan.RejectChanges();
					tblShinryo.RejectChanges();

					Log.Apend(LogTable.eStatus.Success, $"医療機関マスターを突合しました。追加：{cnt_add}件／更新：{cnt_update}件／変更なし：{cnt_same}件");

					return true;
				}

				if (AppGlobal.DB.UpdateTable(TableProp.t_iryokikan) == false ||
					AppGlobal.DB.UpdateTable(TableProp.t_iryokikan_shinryoka) == false)
				{
					tblKikan.RejectChanges();
					tblShinryo.RejectChanges();
					return false;
				}

				Log.Apend(LogTable.eStatus.Success, $"医療機関マスターを取り込みました。追加：{cnt_add}件／更新：{cnt_update}件／変更なし：{cnt_same}件");

				return true;
			}
			catch
			{
				//¶ 2026/11/14 CC 途中で失敗した場合は、バッファ上の変更を取り消してから呼び出し元へ伝える
				tblKikan.RejectChanges();
				tblShinryo.RejectChanges();
				throw;
			}
		}

		/// <summary>
		/// 反映後の処理
		/// </summary>
		protected override void afterUpdate()
		{
			// 医療機関情報(共通)の再取得
			AppGlobal.InitIryoKikan();
		}

		/// <summary>
		/// 登録済みの診療科と、取り込む診療科が同じ内容（並び順を含む）かを調べます。
		/// </summary>
		bool isSameShinryoka(List<DataRow> olds, List<ShinryoItem> items)
		{
			int cnt = (olds == null) ? 0 : olds.Count;

			if (cnt != items.Count)
			{
				return false;
			}

			for (int i = 0; i < cnt; i++)
			{
				//¶ 2026/12/02 CC 診療科目（○）の有無も比べる
				if (Cast.Int(olds[i][t_iryokikan_shinryoka.FID_Shinryoka]) != items[i].ID ||
					Cast.Bool(olds[i][t_iryokikan_shinryoka.FChk_Shinryoka]) != items[i].Chk)
				{
					return false;
				}
			}

			return true;
		}
	}
}
