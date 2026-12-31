using ComponentExcel;
using ComponentIO;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 会費申請書類（各種医会等 入会・変更・退会 申請書）のExcel出力
	/// 書類タイプごとのテンプレートに、会員の氏名・基本会費の金額・入会中の会費の○を書き込む。
	/// C1Excel の代わりに comset の ComponentExcel(XlsBook など)を使う版。C1Excel を使う版は bk\AppExcelKaihiShinsei.cs。
	/// </summary>
	public class AppExcelKaihiShinsei2 : AppExcel2
	{
		/// <summary>
		/// 書類タイプ
		/// </summary>
		public enum eType
		{
			/// <summary>新入会</summary>
			Nyukai = 1,
			/// <summary>新入会（研修医）</summary>
			NyukaiKenshui = 2,
			/// <summary>変更</summary>
			Henko = 11,
			/// <summary>変更（高齢用）</summary>
			HenkoKorei = 12,
			/// <summary>変更（4条C）</summary>
			Henko4joC = 13,
		}

		/// <summary>1年の月数</summary>
		const int MonthCount = 12;
		/// <summary>入会中の行に付ける印</summary>
		const string Maru = "○";
		/// <summary>組グループ会費の行に、2 段に分けて書ける会費の数。これより多いときは 1 行にまとめる</summary>
		const int GroupLineMax = 2;
		/// <summary>組グループ会費を 3 つ以上持つ会員の、名称の後に付ける語</summary>
		const string GroupOther = "　他";

		//¶ 2026/11/16 CC テンプレート上の位置（0始まり）。全書類タイプで共通のもの
		//¶ 2026/12/23 CC テンプレートの最上段に医療機関名の行、左端に 1 列を足したので、行・列の位置を 1 つずつずらした
		/// <summary>医療機関名の行</summary>
		const int RowIryo = 0;
		/// <summary>医療機関名の列</summary>
		const int ColIryo = 0;
		/// <summary>宛名の列</summary>
		const int ColAtena = 1;
		/// <summary>組グループ会費の名称の列</summary>
		const int ColGroupName = 2;
		/// <summary>金額の列（基本会費は年額、医会等は月額）</summary>
		const int ColCost = 3;
		/// <summary>○の列（新入会は「入会希望」、変更は「現在」）</summary>
		const int ColMaru = 4;

		//¶ 2026/11/16 CC 基本会費の行に対応する会費コード。属性は日医・県医・市医の3つしかなく、行は会費コードで決める
		/// <summary>標準（日医4・県医6・市医3）</summary>
		static readonly int[] CodesStandard =
		{
			12000, 13000, 13001, 15000,
			21000, 22000, 23000, 23001, 25000, 25001,
			31001, 32001, 35001,
		};

		/// <summary>研修医（日医6・県医8・市医4）</summary>
		static readonly int[] CodesKenshui =
		{
			12000, 13000, 13001, 15000, 14001, 16001,
			21000, 22000, 23000, 23001, 25000, 25001, 24001, 26001,
			31001, 32001, 35001, 35121,
		};

		/// <summary>高齢用（日医3・県医4・市医4）</summary>
		static readonly int[] CodesKorei =
		{
			12010, 13010, 15010,
			21010, 22010, 23010, 25010,
			31001, 32011, 35011, 35111,
		};

		/// <summary>4条C（標準＋市医4条C）</summary>
		static readonly int[] Codes4joC =
		{
			12000, 13000, 13001, 15000,
			21000, 22000, 23000, 23001, 25000, 25001,
			31001, 32001, 35001, 35101,
		};

		/// <summary>高齢用で、年額ではなく月額（1月の月額）を出す会費コード（市医の4行）</summary>
		static readonly int[] CodesKoreiMonthly = { 31001, 32011, 35011, 35111 };

		//¶ 2026/11/16 CC 各医会の行（テンプレートの並び順）に対応する会費属性。金額はテンプレートの固定値を使う
		static readonly eKaihiZokusei[][] IkaiZokuseis =
		{
			new eKaihiZokusei[] { eKaihiZokusei.GakkoShii, eKaihiZokusei.GakkoKeni },	// 10 学校・保育園医部会費
			new eKaihiZokusei[] { eKaihiZokusei.Sangyo },		// 11 産業医部会費
			new eKaihiZokusei[] { eKaihiZokusei.Naika },		// 20 内科医会費
			new eKaihiZokusei[] { eKaihiZokusei.Shonika },		// 21 小児科医会費
			new eKaihiZokusei[] { eKaihiZokusei.GekaRinsho },	// 22 臨床外科医会費
			new eKaihiZokusei[] { eKaihiZokusei.GekaNoshin },	// 23 脳神経外科医会費
			new eKaihiZokusei[] { eKaihiZokusei.GekaSeikei },	// 24 整形外科医会費
			new eKaihiZokusei[] { eKaihiZokusei.Sanfujinka },	// 25 産婦人科医会費
			new eKaihiZokusei[] { eKaihiZokusei.Hifuka },		// 26 皮膚科医会費
			new eKaihiZokusei[] { eKaihiZokusei.Ganka },		// 27 眼科医会費
			new eKaihiZokusei[] { eKaihiZokusei.Jibika },		// 28 耳鼻科医会費
			new eKaihiZokusei[] { eKaihiZokusei.Hinyokika },	// 29 泌尿器科医会費
			new eKaihiZokusei[] { eKaihiZokusei.Sports },		// 40 健康スポーツ医部会費
			new eKaihiZokusei[] { eKaihiZokusei.Shokakika },	// 41 消化器病医会費
			new eKaihiZokusei[] { eKaihiZokusei.Josei },		// 42 女性医部会
			new eKaihiZokusei[] { eKaihiZokusei.HoikuKeni },	// 50 県医保育園医部会費
			new eKaihiZokusei[] { eKaihiZokusei.Jidosha },		// 51 神奈川県医療用自動車協会費
			new eKaihiZokusei[] { eKaihiZokusei.Kokyuki },		// 60 呼吸器・循環器研究会費
			new eKaihiZokusei[] { eKaihiZokusei.NaikaTaiken },	// 61 内科体験学習費
			new eKaihiZokusei[] { },	//¶ 2026/12/04 CC 62 日本臨床内科医会費。藤沢市医師会では徴収しない（先方回答）ため、○を付けない。行はテンプレートに残す
		};

		/// <summary>俳句会会費の行に対応する会費属性</summary>
		static readonly eKaihiZokusei[] HaikuZokuseis = { eKaihiZokusei.Aoiku };
		/// <summary>将棋部会費の行に対応する会費属性</summary>
		static readonly eKaihiZokusei[] ShogiZokuseis = { eKaihiZokusei.Shogi };
		/// <summary>組グループ会費の行に対応する会費属性</summary>
		static readonly eKaihiZokusei[] GroupZokuseis =
		{
			eKaihiZokusei.Group1, eKaihiZokusei.Group2, eKaihiZokusei.Group3, eKaihiZokusei.Group4,
			eKaihiZokusei.Group5, eKaihiZokusei.Group5Gojo, eKaihiZokusei.Group6, eKaihiZokusei.Group7,
			eKaihiZokusei.Group8, eKaihiZokusei.Group9, eKaihiZokusei.Group10, eKaihiZokusei.KumiGroup,
		};

		/// <summary>
		/// 書類タイプごとのテンプレート上の位置（0始まり）。ない項目は-1
		/// </summary>
		class Layout
		{
			/// <summary>テンプレートファイル名</summary>
			public string TemplateFile;
			/// <summary>書類名（ファイル名に使う）</summary>
			public string Title;
			/// <summary>宛名の行</summary>
			public int RowAtena = -1;
			/// <summary>基本会費の先頭行</summary>
			public int RowKihon;
			/// <summary>基本会費の行に対応する会費コード</summary>
			public int[] KihonCodes;
			/// <summary>年額ではなく月額を出す会費コード</summary>
			public int[] MonthlyCodes = new int[0];
			/// <summary>各医会の先頭行</summary>
			public int RowIkai;
			/// <summary>俳句会会費の行</summary>
			public int RowHaiku = -1;
			/// <summary>将棋部会費の行</summary>
			public int RowShogi = -1;
			/// <summary>組グループ会費の行</summary>
			public int RowGroup = -1;
			/// <summary>組グループ会費の行に、入会中のグループ会費の名称と月額を書くかどうか</summary>
			public bool WriteGroup = false;
		}

		static readonly Dictionary<eType, Layout> Layouts = new Dictionary<eType, Layout>()
		{
			{
				eType.Nyukai, new Layout()
				{
					TemplateFile = "KaihiShinseiNyukai.xlsx",
					Title = "各種医会等申請書（新入会）",
					RowAtena = 1,
					RowKihon = 10,
					KihonCodes = CodesStandard,
					RowIkai = 25,
					RowGroup = 45,
				}
			},
			{
				//¶ 2026/11/16 CC 研修医用は、元のひな形に宛名と組グループ会費の行がない
				eType.NyukaiKenshui, new Layout()
				{
					TemplateFile = "KaihiShinseiNyukaiKenshui.xlsx",
					Title = "各種医会等申請書（新入会・研修医）",
					RowKihon = 9,
					KihonCodes = CodesKenshui,
					RowIkai = 29,
				}
			},
			{
				eType.Henko, new Layout()
				{
					TemplateFile = "KaihiShinseiHenko.xlsx",
					Title = "各種医会等申請書（変更）",
					RowAtena = 1,
					RowKihon = 9,
					KihonCodes = CodesStandard,
					RowIkai = 24,
					RowHaiku = 44,
					RowShogi = 45,
					RowGroup = 46,
					WriteGroup = true,
				}
			},
			{
				eType.HenkoKorei, new Layout()
				{
					TemplateFile = "KaihiShinseiHenkoKorei.xlsx",
					Title = "各種医会等申請書（変更・高齢用）",
					RowAtena = 1,
					RowKihon = 9,
					KihonCodes = CodesKorei,
					MonthlyCodes = CodesKoreiMonthly,
					RowIkai = 22,
					RowHaiku = 42,
					RowShogi = 43,
					RowGroup = 44,
					WriteGroup = true,
				}
			},
			{
				eType.Henko4joC, new Layout()
				{
					TemplateFile = "KaihiShinseiHenko4joC.xlsx",
					Title = "各種医会等申請書（変更・4条C）",
					RowAtena = 1,
					RowKihon = 9,
					KihonCodes = Codes4joC,
					RowIkai = 25,
					RowHaiku = 45,
					RowShogi = 46,
					RowGroup = 47,
					WriteGroup = true,
				}
			},
		};

		//¶ 2026/12/31 CC 組グループ会費を 2 段で書くときのフォント（テンプレートの同じセルは 11 ポイント。行を増やさずに 2 段を入れるため、小さくする）
		static readonly Font GroupFont = new Font("ＭＳ Ｐ明朝", 8);
		/// <summary>組グループ会費を 2 段で書くときの行の高さ（1/20 ポイント単位。20.25 ポイント）</summary>
		const int GroupRowHeight = 405;

		Kaiin kaiin;
		Layout layout;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="type">書類タイプ</param>
		/// <param name="kaiin">出力する会員</param>
		public AppExcelKaihiShinsei2(eType type, Kaiin kaiin)
		{
			this.kaiin = kaiin;
			this.layout = Layouts[type];
		}

		/// <summary>
		/// テンプレートファイル名
		/// </summary>
		protected override string TemplateFile
		{
			get { return layout.TemplateFile; }
		}

		/// <summary>
		/// 保存ダイアログに初期表示するファイル名
		/// </summary>
		protected override string DefaultFileName
		{
			get
			{
				if (kaiin == null)
				{
					return $"{layout.Title}.xlsx";
				}

				string name = Cast.String(kaiin.XRow.Kaiin_Name);

				//¶ 2026/11/16 CC ファイル名に使えない文字は置き換える
				foreach (char c in System.IO.Path.GetInvalidFileNameChars())
				{
					name = name.Replace(c, '_');
				}

				return $"{layout.Title}_{kaiin.CodeString}{name}.xlsx";
			}
		}

		/// <summary>
		/// 前回保存したファイルパス
		/// </summary>
		protected override string SavePath
		{
			get { return Properties.Settings.Default.ExcelKaihiShinseiSavePath; }
			set { Properties.Settings.Default.ExcelKaihiShinseiSavePath = value; }
		}

		/// <summary>
		/// ブックへ書き込みます。
		/// </summary>
		protected override eResult writeBook()
		{
			if (kaiin == null)
			{
				return eResult.NotFoundData;
			}

			XlsSheet sheet = book.Sheets[0];

			if (kaiin.CodeString != "")
			{
				sheet.Name = kaiin.CodeString;
			}

			//¶ 2026/12/23 CC 医療機関名（通称）。最上段に、全角空白を 1 つ付けて出す。医療機関が未登録の会員は空欄
			IryoKikan irk = AppGlobal.IryoKikans.Get(kaiin.XRow.ID_Iryokikan);
			string iryoName = (irk == null) ? "" : Cast.String(irk.XRow.IRK_Tsusho).Trim();
			setCellValue(sheet, RowIryo, ColIryo, (iryoName == "") ? "" : $"　{iryoName}");

			// 宛名
			if (layout.RowAtena >= 0)
			{
				setCellValue(sheet, layout.RowAtena, ColAtena, $"{kaiin.XRow.Kaiin_Name}　先生");
			}

			//¶ 2026/12/16 CC 注意文の下線は、ComponentExcel ではテンプレートのまま残るので、C1Excel の版で行っていた付け直しはしない

			// 基本会費の金額
			for (int i = 0; i < layout.KihonCodes.Length; i++)
			{
				Kaihi k = AppGlobal.Kaihis.GetCode(layout.KihonCodes[i]);

				//¶ 2026/11/16 CC 会費マスターにないコードの行は、テンプレートの金額のままにする
				if (k == null)
				{
					continue;
				}

				setCellValue(sheet, layout.RowKihon + i, ColCost, getKihonCost(k));
			}

			//¶ 2026/11/16 CC 入会中の会費の行に○を付ける。変更希望・退会希望は手入力なので書かない
			foreach (Kaihi k in kaiin.Kaihis)
			{
				if (k.XRow.Kaihi_KaihiType == eTypeKaihi.Ishikai)
				{
					//¶ 2026/11/16 CC 基本会費がこの書式の行にない場合は、○を付けずに出力する
					int idx = Array.IndexOf(layout.KihonCodes, k.CD);
					if (idx >= 0)
					{
						setCellValue(sheet, layout.RowKihon + idx, ColMaru, Maru);
					}
				}
				else if (k.XRow.Kaihi_KaihiType == eTypeKaihi.Ikai)
				{
					writeIkai(sheet, k);
				}
			}

			writeGroup(sheet);

			return eResult.Success;
		}

		/// <summary>
		/// 基本会費の行に出す金額を取得します。
		/// </summary>
		/// <param name="k">会費</param>
		/// <returns>年額（1月～12月の計）。月額で出す会費は1月の月額</returns>
		decimal getKihonCost(Kaihi k)
		{
			if (Array.IndexOf(layout.MonthlyCodes, k.CD) >= 0)
			{
				return k.GetCost(1) ?? 0;
			}

			decimal total = 0;
			for (int m = 1; m <= MonthCount; m++)
			{
				total += k.GetCost(m) ?? 0;
			}

			return total;
		}

		/// <summary>
		/// 医会等会費の○を、会費属性が一致する行へ書き込みます。
		/// </summary>
		/// <param name="sheet">シートオブジェクト</param>
		/// <param name="k">会員が入会中の医会等会費</param>
		void writeIkai(XlsSheet sheet, Kaihi k)
		{
			eKaihiZokusei zokusei = k.XRow.Kaihi_Zokusei;

			for (int i = 0; i < IkaiZokuseis.Length; i++)
			{
				if (Array.IndexOf(IkaiZokuseis[i], zokusei) >= 0)
				{
					setCellValue(sheet, layout.RowIkai + i, ColMaru, Maru);
					return;
				}
			}

			if (layout.RowHaiku >= 0 && Array.IndexOf(HaikuZokuseis, zokusei) >= 0)
			{
				setCellValue(sheet, layout.RowHaiku, ColMaru, Maru);
				return;
			}

			if (layout.RowShogi >= 0 && Array.IndexOf(ShogiZokuseis, zokusei) >= 0)
			{
				setCellValue(sheet, layout.RowShogi, ColMaru, Maru);
				return;
			}

			if (layout.RowGroup >= 0 && Array.IndexOf(GroupZokuseis, zokusei) >= 0)
			{
				setCellValue(sheet, layout.RowGroup, ColMaru, Maru);
			}
		}

		/// <summary>
		/// 変更の書式の組グループ会費の行に、入会中のグループ会費の名称と1月の月額を書き込みます。
		/// </summary>
		/// <remarks>
		/// 紙の下に余りが無いので、行は増やさない。1 つならそのまま、2 つなら同じセルの中に 2 段で、3 つ以上なら「～　他」と合計の金額を 1 行で書く。
		/// </remarks>
		/// <param name="sheet">シートオブジェクト</param>
		void writeGroup(XlsSheet sheet)
		{
			if (layout.WriteGroup == false)
			{
				return;
			}

			//¶ 2026/12/31 CC グループ会費は 1 人で 2 つ以上持てる（例: 第5グループ会と互助会）。後の 1 つだけが出ていたので、全部を集めてから書く（QA-139）
			List<Kaihi> groups = new List<Kaihi>();
			foreach (Kaihi k in kaiin.Kaihis)
			{
				if (k.XRow.Kaihi_KaihiType != eTypeKaihi.Ikai || Array.IndexOf(GroupZokuseis, k.XRow.Kaihi_Zokusei) < 0)
				{
					continue;
				}

				//¶ 2026/12/31 CC 同じ会費が 2 行登録されている古いデータでも、2 回数えない
				if (groups.Exists(x => x.ID == k.ID) == false)
				{
					groups.Add(k);
				}
			}

			if (groups.Count == 0)
			{
				return;
			}

			groups.Sort((a, b) => a.CD.CompareTo(b.CD));

			if (groups.Count > 1 && groups.Count <= GroupLineMax)
			{
				List<string> names = new List<string>();
				List<string> costs = new List<string>();
				foreach (Kaihi k in groups)
				{
					names.Add(Cast.String(k.XRow.Kaihi_Name_Null));
					costs.Add($"{k.GetCost(1) ?? 0:#,0}");
				}

				setCellValue(sheet, layout.RowGroup, ColGroupName, string.Join("\n", names));
				setCellValue(sheet, layout.RowGroup, ColCost, string.Join("\n", costs));
				sheet[layout.RowGroup, ColGroupName].Style = createGroupStyle(XlsAlignHorzEnum.Left);
				sheet[layout.RowGroup, ColCost].Style = createGroupStyle(XlsAlignHorzEnum.Right);

				//¶ 2026/12/31 CC 2 段めの下の端が罫線にかからないように、行を少し高くする。1 ページに収まるぎりぎりの長さなので、その分、すぐ下の空の行を低くする
				int add = GroupRowHeight - sheet.Rows[layout.RowGroup].Height;
				if (add > 0)
				{
					sheet.Rows[layout.RowGroup].Height += add;
					sheet.Rows[layout.RowGroup + 1].Height -= add;
				}
				return;
			}

			decimal total = 0;
			foreach (Kaihi k in groups)
			{
				total += k.GetCost(1) ?? 0;
			}

			string name = Cast.String(groups[0].XRow.Kaihi_Name_Null);
			setCellValue(sheet, layout.RowGroup, ColGroupName, (groups.Count == 1) ? name : $"{name}{GroupOther}");
			setCellValue(sheet, layout.RowGroup, ColCost, total);
		}

		/// <summary>
		/// 組グループ会費を 2 段で書くセルの書式を作ります。
		/// </summary>
		/// <remarks>
		/// ComponentExcel は、書式を入れるとセルの書式がまるごと入れ替わるので、テンプレートの同じセルの罫線（四方の細線）もここで作る。
		/// テンプレートの組グループ会費の行の罫線とフォントを変えるときは、ここも合わせて変えること。
		/// </remarks>
		/// <param name="horz">横の配置</param>
		/// <returns>書式</returns>
		XlsStyle createGroupStyle(XlsAlignHorzEnum horz)
		{
			XlsStyle style = new XlsStyle(book);
			style.Font = GroupFont;
			style.AlignHorz = horz;
			style.AlignVert = XlsAlignVertEnum.Center;
			style.WordWrap = true;
			style.SetBorderStyle(XlsLineStyleEnum.Thin);

			return style;
		}
	}
}
