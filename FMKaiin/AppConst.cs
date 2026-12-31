using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;

namespace App
{
	/// <summary>
	/// 定数群
	/// </summary>
	public class AppConst
	{
		/// <summary>
		/// 
		/// </summary>
		public const string AppName = "FMKaiin";
		/// <summary>
		/// メジャーバージョン
		/// </summary>
		public const string AppMajor = "1";
		/// <summary>
		/// マイナーバージョン
		/// </summary>
		public const string AppMinor = ".1";
		/// <summary>
		/// リビジョン
		/// </summary>
		public const string AppRevision = ".0";
		/// <summary>
		/// アプリケーションバージョン
		/// </summary>
		public const string AppVersion = AppMajor + AppMinor + AppRevision;
		/// <summary></summary>
		public const string AppDBPassword = "ymg884";
		/// <summary></summary>
		public const string AppDBVersion = "0.4.0";
		/// <summary></summary>
		public const string AppTitle = "藤沢市医師会 会員管理システム";

		/// <summary></summary>
		public const string DBSrcFile = "Data.mdb";

		/// <summary></summary>
		public const string DBFile = "Data.db";

		/// <summary>DBファイル</summary>
		public const string DBPath = DBFile;

		/// <summary>作業用DBファイルパス</summary>
		public const string DBWorkPath = WorkDBFolder + @"\" + DBFile;

		/// <summary>作業用DBファイルパス</summary>
		public const string DBWorkPath2 = WorkDBFolder + @"\" + DBFile + "2";

		/// <summary>システムフォルダ</summary>
		public const string SystemFolder = @"system\";

		/// <summary>レポートフォルダ</summary>
		public const string ReportFolder = @"system\report\";

		/// <summary>Excelテンプレートフォルダ</summary>
		public const string ExcelFolder = @"system\excel\";

		/// <summary>郵便番号ファイル</summary>
		public const string ZipDBPath = SystemFolder + "Post.db";

		/// <summary>遠隔サポートフィル</summary>
		public const string RemoteSupportFile = "TeamViewerQS_ja.exe";

		/// <summary>遠隔実行ファイルパス</summary>
		public const string RemoteSupportFilePath = SystemFolder + RemoteSupportFile;

		/// <summary>レジストリ</summary>
		public const string RegKey = @"YMG soft\FMKaiin";

		/// <summary>システムDBファイルのパス</summary>
		public const string SystemDBPath = SystemFolder + DBSrcFile;

		/// <summary>作業用エリア</summary>
		public const string WorkDBFolder = "work";

		/// <summary>バックアップフォルダ</summary>
		public const string BackupFolder = "backup";
		/// <summary>最大バックアップ数</summary>
		public const int MaxBackupFile = 30;
		/// <summary>バックアップファイルの拡張子</summary>
		public const string BackUpFileExt = "dbz";
		/// <summary>バックアップ用テンポラリフォルダ</summary>
		public const string TempBackupFolder = "temp_bk";
		/// <summary>リストア用テンポラリフォルダ。復元の前後に中身ごと消すので、ほかの用途に使わないこと</summary>
		public const string TempRestoreFolder = "temp_re";
		/// <summary>DB拡張子</summary>
		public const string DBExt = "db";

		/// <summary>フォームの背景色</summary>
		public static readonly Color FormBackColor = Color.WhiteSmoke;

		//¶ 2026/12/15 CC S 系コントロールの配色を、アプリ全体でまとめて変えるための値
		/// <summary>
		/// 画面の配色（S 系コントロールの青系の色）の色。Blue なら、いままでどおりの青系。
		/// 12 色から選ぶ（ComponentSUI.eHueColor.Blue・Violet・Rose など）。
		/// 起動時に 1 回、ComponentSUI.SColor.Hue へ設定する（Program.Main）。
		/// </summary>
		public const ComponentSUI.eHueColor ColorHue = ComponentSUI.eHueColor.Blue;

		//¶ 2026/12/15 CC 帳票のフォントを、アプリ全体でまとめて切り替えるための値
		/// <summary>
		/// 帳票のフォントを、BIZ UD のフォントに置き換えるか。true なら置き換える（ＭＳ ゴシック・MS UI Gothic → BIZ UDゴシック、ＭＳ 明朝 → BIZ UD明朝）。
		/// false なら、帳票の定義に書いてあるフォントのまま出す。帳票の定義は、どちらでも書き換えない。
		/// 起動時に 1 回、ComponentPrint.RepFontSubstitution へ設定する（Program.Main）。
		/// </summary>
		public static readonly bool ReportFontBizUd = true;

		/// <summary>読み取り専用</summary>
		public static readonly Color ReadonlyFieldColor = Color.FromArgb(235, 240, 255);
		/// <summary>通常グリッドヘッダー</summary>
		public static readonly Color GridHeaderColor = Color.FromArgb(255, 69, 150, 216);

		/// <summary>YMGSOFTのHP</summary>
		public static string YmgSoftHomePage = "http://www.ymg-soft.com/";

		/// <summary>
		/// 会員情報 医療機関情報-指定医
		/// </summary>
		[Flags]
		public enum eShiteii
		{
			/// <summary>なし</summary>
			None = 0,
			/// <summary>保険医</summary>
			Hokeni = 1 << 1,
			/// <summary>母体保護法</summary>
			Botai = 1 << 2,
			/// <summary>精神保護</summary>
			Seishin = 1 << 3,
			/// <summary>生活保護</summary>
			Seikatsu = 1 << 4,
			/// <summary>労災</summary>
			Rosai = 1 << 5,
			/// <summary>結核</summary>
			Kekkaku = 1 << 6,
			/// <summary>身体障碍者</summary>
			Shogai = 1 << 7,
			/// <summary>原爆一般</summary>
			Genbaku = 1 << 8,
			/// <summary>難病</summary>
			Nanbyo = 1 << 9,
			/// <summary>その他</summary>
			Etc = 1 << 10,
		}

	}

}
