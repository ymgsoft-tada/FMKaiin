using ComponentDB;
using ComponentFile;
using ComponentIO;
using ComponentRegistry;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;

namespace App
{
	/// <summary>
	/// グローバル値の管理
	/// tachi
	/// </summary>
	public class AppGlobal
	{
		/// <summary>DB</summary>
		public static AppDb DB { get; private set; }

		/// <summary>基本情報</summary>
		public static t_basic Basic { get; private set; }
		/// <summary>振込元銀行</summary>
		public static Bank BasicBank { get; private set; }
		/// <summary>会員情報</summary>
		public static AppKaiin Kaiins { get; private set; }
		/// <summary>銀行情報</summary>
		public static AppBank Banks { get; private set; }
		/// <summary>担当者情報</summary>
		public static AppTanto Tantos { get; private set; }

		/// <summary>医療機関情報</summary>
		public static AppIryoKikan IryoKikans { get; private set; }
		/// <summary>医会会費情報</summary>
		public static AppKaihi Kaihis { get; private set; }

		/// <summary>組コード情報</summary>
		public static AppKumiCd KumiCodes { get; private set; }
		/// <summary>診療科情報</summary>
		public static AppShinryoka Shinryokas { get; private set; }
		/// <summary>学会情報</summary>
		public static AppGakkai Gakkais { get; private set; }
		/// <summary>学校情報</summary>
		public static AppGakko Gakkos { get; private set; }
		/// <summary>施設・業務情報</summary>
		public static AppShisetsugyomu Shisetsugyomus { get; private set; }
		/// <summary>開設主体情報</summary>
		public static AppKaisetsushutai Kaisetsushutais{ get; private set; }
		/// <summary>iFAXグループ情報</summary>
		public static AppIfaxGroup IfaxGroups { get; private set; }

		/// <summary>ログインユーザー</summary>
		public static Tanto LoginUser { get; private set; }

		/// <summary>
		/// 銀行コード管理クラス
		/// </summary>
		public static BankCodeManager BankCodeMg { get; private set; }

		/// <summary>
		/// 全初期化
		/// </summary>
		public static void Init()
		{
			enumKbn.InitEnumDictionary();

			//¶ 2026/12/04 fj bk/ のみで使われているのでコメント
			//AppDbRule.Initialize();

			RegCommon.SetMasterKey(AppConst.RegKey);

			//¶ 2026/12/04 CC 銀行コードの辞書は、ここで作る。以前は、銀行コードを使う画面を開く前に、メニューや画面がそれぞれ作っていた。
			//¶ 2026/12/04 CC その呼び出しを忘れると、銀行名が空になったり、BankCodeMg が null のまま参照されたりするため、起動時に必ず作る形にした。
			//¶ 2026/12/04 CC t_bank_code の読み込みは、全テーブルの読み込み（AppDb.LoadTables）で済んでいる。ここで行うのは、メモリ上の辞書の作成だけ。
			//¶ 2026/12/04 CC InitBasic（振込元銀行の一覧）が銀行名を引くので、その前に呼ぶこと。
			InitBankCodeMg();

			InitBasic();
			InitTanto();
			InitIryoKikan();
			InitKaihi();
			InitShinryoka();
			InitGakkai();
			InitGakko();
			InitKumiCode();
			InitShisetsugyomu();
			InitKaisetsusyutai();
			InitIfaxGroup();

			// 会員情報は最後に初期化
			InitKaiin();
		}

		/// <summary>
		/// 基本情報の初期化
		/// </summary>
		public static void InitBasic()
		{
			DBView dv = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_basic));

			Basic = new t_basic(dv[0]);

			InitBanks(); //¶ 2026/12/31 CC 銀行情報だけを読み直せるように分けた（QA-089）

			//¶　2026/12/15 fj Obsolateクラスなのでコメント
//			AppDate.SetDispSeireki(Basic.BAS_DispSeireki);
			//¶ 2026/12/15 CC S 系の画面用の AppSDate は、設定を別に持つので、同じ値を設定する
			AppSDate.SetDispSeireki(Basic.BAS_DispSeireki);
		}

		//¶ 2026/12/31 CC （QA-089）
		/// <summary>
		/// 銀行情報の初期化（振込元銀行を含む）。
		/// 基本情報の表は読み直さないので、基本情報の画面に入力中の値は消えない（<see cref="InitBasic"/> を呼ぶと、登録前の入力が取り消される）
		/// </summary>
		public static void InitBanks()
		{
			Banks = new AppBank();
			Banks.Init();
			// 振込元銀行は、登録済みの値から決める（基本情報の画面で選び直した、登録前の値は使わない）
			BasicBank = Banks.Get(Cast.Int(Basic.Row[t_basic.FID_Bank, DataRowVersion.Original]));
		}

		/// <summary>
		/// 会員情報の初期化
		/// </summary>
		public static void InitKaiin()
		{
			Kaiins = new AppKaiin();
			Kaiins.Init();
		}

		/// <summary>
		/// 担当者の初期化
		/// </summary>
		public static void InitTanto()
		{
			t_tantosha xrow = null;
			if (LoginUser != null)
			{
				xrow = LoginUser.XRow;
			}

			Tantos = new AppTanto();
			Tantos.Init();

			// ログインユーザー情報の更新
			if (xrow != null)
			{
				SetLoginUser(xrow);
			}
		}

		/// <summary>
		/// 銀行コード管理クラスの初期化
		/// </summary>
		public static void InitBankCodeMg()
		{
			BankCodeMg = new BankCodeManager();
			BankCodeMg.Init();
		}

		/// <summary>
		/// 医療機関情報の初期化
		/// </summary>
		public static void InitIryoKikan()
		{
			IryoKikans = new AppIryoKikan();
			IryoKikans.Init();
		}

		/// <summary>
		/// 医会会費情報の初期化
		/// </summary>
		public static void InitKaihi()
		{
			Kaihis = new AppKaihi();
			Kaihis.Init();

			//¶ 2026/12/19 CC 会員は会費マスターの行を持っているので、会費マスターを作り直したら会員も作り直す。
			//¶ 2026/12/19 CC 起動時（Init）は会員情報がまだ無く、最後に InitKaiin が呼ばれるので、ここでは何もしない
			if (Kaiins != null)
			{
				InitKaiin();
			}
		}

		/// <summary>
		/// 診療科情報の初期化
		/// </summary>
		public static void InitShinryoka()
		{
			Shinryokas = new AppShinryoka();
			Shinryokas.Init();
		}

		/// <summary>
		/// 組コード情報の初期化
		/// </summary>
		public static void InitKumiCode()
		{
			KumiCodes = new AppKumiCd();
			KumiCodes.Init();
		}

		/// <summary>
		/// 学会情報の初期化
		/// </summary>
		public static void InitGakkai()
		{
			Gakkais = new AppGakkai();
			Gakkais.Init();
		}

		/// <summary>
		/// 学校情報の初期化
		/// </summary>
		public static void InitGakko()
		{
			Gakkos = new AppGakko();
			Gakkos.Init();
		}

		/// <summary>
		/// 施設・業務情報の初期化
		/// </summary>
		public static void InitShisetsugyomu()
		{
			Shisetsugyomus = new AppShisetsugyomu();
			Shisetsugyomus.Init();
		}

		/// <summary>
		/// 開設主体情報の初期化
		/// </summary>
		public static void InitKaisetsusyutai()
		{
			Kaisetsushutais = new AppKaisetsushutai();
			Kaisetsushutais.Init();
		}

		/// <summary>
		/// iFAXグループ情報の初期化
		/// </summary>
		public static void InitIfaxGroup()
		{
			IfaxGroups = new AppIfaxGroup();
			IfaxGroups.Init();
		}
		//----

		/// <summary>
		/// DBの初期化処理
		/// </summary>
		public static bool InitDB()
		{
			if (FileIO.Exists(AppConst.DBPath) == false)
			{
				FileIO.Copy(AppConst.SystemDBPath, AppConst.DBPath);
			}

			AppGlobal.DB = new AppDb();

			return AppGlobal.DB.Init();
		}

		/// <summary>
		/// 全テーブルを読み込んで、マスター・会員などの共通の情報を初期化します。InitDB の後に呼びます。
		/// </summary>
		/// <remarks>
		/// InitDB は、データベースへ接続するところまで（テーブルは読み込まない）。
		/// ログイン画面が、ログインに成功した後で、進行状況を表示しながらこの関数を呼ぶ。
		/// </remarks>
		/// <param name="progress">進み具合（0 ～ 100 の％）を知らせる処理。知らせなくてよいときは null</param>
		public static void InitData(Action<int> progress = null)
		{
			//¶ 2026/12/04 CC 追加。全テーブルの読み込みは、以前は InitDB（AppDb.Init）の中で行っていた
			//¶ 2026/12/04 CC 進み具合は、テーブルの読み込みを 0 ～ 95％、その後の Init が終わったら 100％ とする（時間のほとんどは、テーブルの読み込み）
			AppGlobal.DB.LoadTables(delegate (int done, int total)
			{
				if (progress != null && total > 0)
				{
					progress(95 * done / total);
				}
			});

			Init();

			if (progress != null)
			{
				progress(100);
			}
		}

		/// <summary>
		/// 終了処理
		/// </summary>
		public static void Finish()
		{
			if (AppGlobal.DB != null)
			{
				AppGlobal.DB.Finish();
			}
		}

		/// <summary>
		/// ログインユーザーを設定します。
		/// </summary>
		/// <param name="trow"></param>
		public static void SetLoginUser(t_tantosha trow)
		{
			SetLoginUser(trow.ID_Tanto);
		}

		/// <summary>
		/// ログインユーザーを設定します。
		/// </summary>
		/// <param name="id"></param>
		public static void SetLoginUser(int id)
		{
			LoginUser = Tantos.Get(id);
		}

		/// <summary>
		/// 金額の小数点以下の端数処理をおこないます。
		/// </summary>
		/// <param name="cost">金額</param>
		/// <param name="hasu">端数処理</param>
		/// <param name="n">端数処理をする小数位</param>
		/// <returns></returns>
		public static decimal Round(decimal cost, eHasu hasu, int n = 0)
		{
			double pow = Math.Pow(10, n);
			double dob = (double)cost * pow;

			switch(hasu)
			{
				case eHasu.Kiriage :
					dob = Math.Ceiling(dob)/pow;
					break;
				case eHasu.Kirisute :
					dob = Math.Truncate(dob)/pow;
					break;
				case eHasu.Shishagonyu :
					dob = Math.Round(dob,MidpointRounding.AwayFromZero)/pow;
					break;
				default :
					break;
			}

			if (dob - Math.Truncate(dob) == 0)
			{
				// 「#.0」と言った表示はさせない。
				dob = Math.Truncate(dob);
			}

			return Cast.Decimal(dob);
		}
	}
}
