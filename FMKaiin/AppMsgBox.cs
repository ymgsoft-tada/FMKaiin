
//
// ※このプログラムはSrcMakerForApplicationMessageにより自動的に生成されました。(fj)
//
// Inport File :
//		D:\client\DotNet4.6_YMGLib5\FujisawaIshikai\FMKaiin\_doc\AppMsgBox.xlsx
// Template File :
//		D:\client\DotNet4.6_YMGLib5\FujisawaIshikai\FMKaiin\_doc\AppMsgBox.cs.template
//

using System;
using System.Collections.Generic;
using System.Text;
using System.Drawing;
using System.Windows.Forms;

using ComponentForm;

namespace App
{
	#region *** Data Class ***
	/// <summary>
	/// AppMsgBoxIndex に準じたデータを示すクラスです。
	/// </summary>
	public class AppMsgBoxData
	{
		/// <summary>
		/// メッセージボックスに表示するボタンです。
		/// </summary>
		public MessageBoxButtons	Button;
		/// <summary>
		/// メッセージボックスに表示するアイコンです。
		/// </summary>
		public MessageBoxIcon		Icon;
		/// <summary>
		/// 最初に選択されているボタン番号です。
		/// </summary>
		public MessageBoxDefaultButton	DefButton;
		/// <summary>
		/// タイトル。
		/// </summary>
		public string			Title;
		/// <summary>
		/// 本文。
		/// </summary>
		public string				Text;
		/// <summary>
		/// 本文の{0}などを変換した後の文字列。
		/// </summary>
		public string				WorkText;
		
		#region *** Constructor ***
		/// <summary>
		/// コンストラクタ。
		/// </summary>
		public AppMsgBoxData(MessageBoxButtons button, MessageBoxIcon icon, string title, string text)
		{
			Button	  = button;
			Icon	  = icon;
			DefButton = MessageBoxDefaultButton.Button1;
			Title	  = title;
			Text	  = text;
			WorkText  = text;
		}
		/// <summary>
		/// コンストラクタ。
		/// </summary>
		public AppMsgBoxData(MessageBoxButtons button, MessageBoxIcon icon, MessageBoxDefaultButton defbutton, string title, string text)
		{
			Button	  = button;
			Icon	  = icon;
			DefButton = defbutton;
			Title	  = title;
			Text	  = text;
			WorkText  = text;
		}
		#endregion
	}
	#endregion
	
	/// <summary>
	/// [作成者 fj]
	/// アプリケーションで使用するメッセージボックスのインデックス名です。
	/// </summary>
	public enum AppMsgBoxIndex
	{
		/// <summary>
		/// 
		/// </summary>
		None,
		/// <summary>
		/// ファイルが存在しません。
		/// </summary>
		NotExistFile,
		/// <summary>
		/// データベースに正しくアクセスできません。
		/// </summary>
		IllegalAccessDatabase,
		/// <summary>
		/// 選択中の行を削除しますか？
		/// </summary>
		DeleteSelectedRow,
		/// <summary>
		/// {0}を削除しますか？
		/// </summary>
		Delete,
		/// <summary>
		/// 入力内容をキャンセルします。編集した内容は破棄されますがよろしいですか？
		/// </summary>
		CancelClose,
		/// <summary>
		/// @c(Red)削除すると元には戻せません。本当によろしいですか？
		/// </summary>
		Delete2,
		/// <summary>
		/// データベースへの接続が確立できません。
		/// </summary>
		CannotConnectDB,
		/// <summary>
		/// データベースに接続出来ないため、アプリケーションを終了します。
		/// </summary>
		DisconnedtDBShutdown,
		/// <summary>
		/// データベースの接続に成功しました。
		/// </summary>
		ConnectDoneDB,
		/// <summary>
		/// 予期せぬエラーが発生したため、アプリケーションを終了します。
		/// </summary>
		UnKnownError,
		/// <summary>
		/// 既に他のデータで使用されているため、削除する事ができません。
		/// </summary>
		UsedOtherTable,
		/// <summary>
		/// 選択するデータが存在しません。
		/// </summary>
		NotFoundSelectData,
		/// <summary>
		/// データベースの自動バックアップに失敗しました。
		/// </summary>
		ErrorDBBackup,
		/// <summary>
		/// ファイルの書き出しに失敗しました。
		/// </summary>
		FailedWriteNgFile,
		/// <summary>
		/// 出力するデータがありません。
		/// </summary>
		NoPrintData,
		/// <summary>
		/// CSVのエクスポートが完了しました。
		/// </summary>
		SuccessExportCSV,
		/// <summary>
		/// CSVのエクスポートに失敗しました。ファイルがなんらかのアプリケーションによって開かれている可能性があります。
		/// </summary>
		FailedExportCSVReasonSave,
		/// <summary>
		/// CSVのエクスポートに失敗しました。
		/// </summary>
		FailedExportCSVReasonConvert,
		/// <summary>
		/// データを指定パスに保存しました。
		/// </summary>
		BackupSuccess,
		/// <summary>
		/// 何らかの理由によりデータのバックアップに失敗しました。
		/// </summary>
		BackupFailed,
		/// <summary>
		/// データの復元に成功しました。アプリケーションを再起動します。
		/// </summary>
		RestoreSuccess,
		/// <summary>
		/// 何らかの理由によりデータのデータ復元に失敗しました。
		/// </summary>
		RestoreFailed,
		/// <summary>
		/// 年度更新が完了しました。
		/// </summary>
		DoneYearUpdate,
		/// <summary>
		/// 予期せぬエラーが発生したため、データベースをバージョンアップする事が出来ません。
		/// </summary>
		FailedDataVersionUp,
		/// <summary>
		/// DBVersion：{0} は、システムでは管理できないデータです。
		/// </summary>
		CannotOpenUpperVersion,
		/// <summary>
		/// 対象となるデータがありません。
		/// </summary>
		NotFoundDataExport,
		/// <summary>
		/// コード最大値が登録されているため、これ以上新しい{0}を追加することができません。\r\n{0}マスターのコード番号を確認してください。
		/// </summary>
		MaxCodeForMaster,
		/// <summary>
		/// {0}の引落データを作成します。よろしいですか？
		/// </summary>
		ConfirmCreateHikiotoshi,
		/// <summary>
		/// {0}の引落データは既に存在します。\r\n作成済みのデータは全てクリアされますが、再作成しますか？
		/// </summary>
		ConfirmRemakeHikiotoshi,
		/// <summary>
		/// @c(Red)再作成すると元には戻せません。本当によろしいですか？
		/// </summary>
		ConfirmRemakeHikiotoshi2,
		/// <summary>
		/// CSVインポートをキャンセルします。よろしいですか？
		/// </summary>
		CancelImportCSV,
		/// <summary>
		/// CSVファイルからデータのインポートを実行します。よろしいですか？
		/// </summary>
		ExecImportCSV,
		/// <summary>
		/// ログファイルの出力が完了しました。
		/// </summary>
		SuccessExportLog,
		/// <summary>
		/// {0}は現在ログイン中のため、削除することができません。
		/// </summary>
		CannotDeleteLoginUser,
		/// <summary>
		/// パスワードを変更します。よろしいですか？
		/// </summary>
		ConfirmChangePassword,
		/// <summary>
		/// ログファイルの出力に失敗しました。ファイルがなんらかのアプリケーションによって開かれている可能性があります。
		/// </summary>
		FailedExportLogReasonSave,
		/// <summary>
		/// {0}度の引落データを作成しました。
		/// </summary>
		CreateHikiotoshiData,
		/// <summary>
		/// 何らかの理由で、引落データの作成に失敗しました。
		/// </summary>
		FailedHikiotoshiData,
		/// <summary>
		/// {0}の引落データを再作成します。\r\n作成済みのデータは全てクリアされますが、よろしいですか？
		/// </summary>
		ConfirmRemakeHikiotoshiOnlyOne,
		/// <summary>
		/// {0}の引落データを再作成しました。
		/// </summary>
		RemakeHikiotoshiData,
		/// <summary>
		/// Excelの出力が完了しました。
		/// </summary>
		CreateExcelFile,
		/// <summary>
		/// 何らかの理由で、Excelの作成に失敗しました。
		/// </summary>
		FailedExcelFile,
		/// <summary>
		/// {0}名の会員情報をMAMISのデータで更新します。よろしいですか？
		/// </summary>
		ExecMamisImport,
		/// <summary>
		/// 指定されたファイルは、MAMISの申請情報CSVではありません。
		/// </summary>
		NotMamisImportFile,
		/// <summary>
		/// 取込できる会員データがありません。
		/// </summary>
		NotFoundMamisImportData,
		/// <summary>
		/// MAMISデータの取込に失敗しました。\r\nデータベースは更新していません。
		/// </summary>
		FailedMamisImport,
		/// <summary>
		/// アプリケーションを終了します。よろしいですか？
		/// </summary>
		ShutDown,
		/// <summary>
		/// 担当者が1人だけのため、{0}を削除することはできません。
		/// </summary>
		CannotDeleteLastTanto,
		/// <summary>
		/// 指定されたファイルは、会員管理システムのデータではありません。データ復旧を中止しました。
		/// </summary>
		RestoreNotKaiinData,
		/// <summary>
		/// 管理者が1人もいなくなるため、{0}を一般に変更、または削除することはできません。
		/// </summary>
		CannotRemoveLastAdmin,
		/// <summary>
		/// 条件に合う会員がいません。
		/// </summary>
		NotFoundKaiin,
		/// <summary>
		/// 条件に合う医療機関がありません。
		/// </summary>
		NotFoundIryoKikan,
		/// <summary>
		/// ファイルを読み込めませんでした。\r\nファイルがあるか、ファイルを開く権限があるかを確かめてから、やり直してください。
		/// </summary>
		CannotOpenMamisImportFile,
		/// <summary>
		/// 取込設定を保存できませんでした。
		/// </summary>
		FailedSaveMamisImportItems,
		/// <summary>
		/// 会費マスターに {0} が登録されていないため、医師会の会費を設定できません。会費マスターに登録してから、やり直してください。
		/// </summary>
		NotRegisteredMinyukaiKaihi,
		/// <summary>
		/// ファイルが見つかりません。\r\n{0}
		/// </summary>
		NotExistKyuDataFile,
		/// <summary>
		/// 引落口座別集計表と所属医会別引落集計表は、両方を指定してください。\r\n（会費群を規則だけで設定する場合は、両方を空欄にします）
		/// </summary>
		NeedBothKyuDataShukei,
		/// <summary>
		/// 会費・医会会費の移行を実行します。よろしいですか？
		/// </summary>
		ExecKyuDataKaihi,
		/// <summary>
		/// 指定したファイルと同じ会費区分の会費データを全て削除してから、移行を実行します。\r\n会費のIDが振り直しになるため、登録済みの会員の会費・会費調整・引落データとの対応が失われます。\r\n元には戻せません。よろしいですか？
		/// </summary>
		ExecKyuDataKaihiClear,
		/// <summary>
		/// 医療機関の移行を実行します。よろしいですか？
		/// </summary>
		ExecKyuDataIryoKikan,
		/// <summary>
		/// 登録済みの医療機関と医療機関の診療科を全て削除してから、移行を実行します。\r\n医療機関のIDが振り直しになるため、登録済みの会員の所属医療機関との対応が失われます。\r\n元には戻せません。よろしいですか？
		/// </summary>
		ExecKyuDataIryoKikanClear,
		/// <summary>
		/// 会員の移行を実行します。よろしいですか？
		/// </summary>
		ExecKyuDataKaiin,
		/// <summary>
		/// 登録済みの会員と、会員に紐づくデータ（会費・診療科・学会・異動情報・会費調整・引落データ）を全て削除してから、移行を実行します。\r\n元には戻せません。よろしいですか？
		/// </summary>
		ExecKyuDataKaiinClear,
		/// <summary>
		/// 参加医会・支払方法の移行を実行します。\r\n参加医会のExcelにある会員の会費（医師会会費・医会会費）を、Excelの内容に入れ替えます。よろしいですか？
		/// </summary>
		ExecKyuDataSankaIkai,
		/// <summary>
		/// 余白設定を保存できませんでした。\r\nいま開いているプレビューと印刷には反映されますが、次に開いたときは元に戻ります。
		/// </summary>
		FailedSaveReportMargin,
		/// <summary>
		/// {0}
		/// </summary>
		FailedSavePDF,
		/// <summary>
		/// 基本情報の振込元銀行が登録されていないため、請求書を出力できません。\r\n基本情報で振込元銀行を登録してから、やり直してください。
		/// </summary>
		NotRegisteredBasicBank,
		/// <summary>
		/// 取り込む項目がないため、会員情報は更新していません。
		/// </summary>
		NoMamisImportItem,
		/// <summary>
		/// 基本情報の振込元の銀行が、銀行マスターにありません。\r\n請求書の銀行名・支店名は「＊銀行不明＊」「＊支店不明＊」になります。\r\nこのまま出力しますか？
		/// </summary>
		ConfirmUnknownBasicBank,
		/// <summary>
		/// 基本情報の振込元の支店が、銀行マスターにありません。\r\n請求書の支店名は「＊支店不明＊」になります。\r\nこのまま出力しますか？
		/// </summary>
		ConfirmUnknownBasicShiten,
		/// <summary>
		/// 会費マスターに無い会費の引落データがあります。\r\n会費名は「＊会費不明＊」になります。金額は合計に入ります。
		/// </summary>
		NotFoundHikiotoshiKaihi,
		/// <summary>
		/// 会費マスターに無い会費の引落データがあります。\r\nどの納付書の会費か分からないため、納付書には入りません。
		/// </summary>
		NotFoundHikiotoshiKaihiNofusho,
		/// <summary>
		/// ファイルがほかのアプリケーションで使用中のため、読み込めません。\r\nファイルを閉じてから、やり直してください。
		/// </summary>
		MamisImportFileInUse,
		/// <summary>
		/// ファイルの中身が壊れているため、読み込めません。\r\nMAMISから出力し直したファイルを指定してください。
		/// </summary>
		BrokenMamisImportFile,
		/// <summary>
		/// Excelを保存できませんでした。保存先のファイルを開いていないか、保存先に書き込めるかを確かめてください。\r\n{0}
		/// </summary>
		FailedSaveExcelFile,
		/// <summary>
		/// 振込先の銀行か支店が、銀行マスターにありません。\r\n総合振込の金融機関名と支店名は、空欄になります。\r\n{0}\r\n会費マスターの銀行コード・支店コードが違うときは、会費マスターで直してください。\r\n正しいときは、銀行マスターに登録してください。\r\nこのまま出力しますか？
		/// </summary>
		ConfirmUnknownFurikomiBank,
	};
	
	/// <summary>
	/// メッセージボックス情報。
	/// </summary>
	public partial class AppMsgBox
	{
		static AppMsgBoxData[]	msgBoxData =
		{
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"",
				""),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"ファイルが存在しません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"データベースに正しくアクセスできません。"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"選択中の行を削除しますか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"{0}を削除しますか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"入力内容をキャンセルします。編集した内容は破棄されますがよろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"@c(Red)削除すると元には戻せません。本当によろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"データベースへの接続が確立できません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"データベースに接続出来ないため、アプリケーションを終了します。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"確認",
				"データベースの接続に成功しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"予期せぬエラーが発生したため、アプリケーションを終了します。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"既に他のデータで使用されているため、削除する事ができません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"選択するデータが存在しません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"データベースの自動バックアップに失敗しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"ファイルの書き出しに失敗しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"出力するデータがありません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"確認",
				"CSVのエクスポートが完了しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"CSVのエクスポートに失敗しました。ファイルがなんらかのアプリケーションによって開かれている可能性があります。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"CSVのエクスポートに失敗しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"成功",
				"データを指定パスに保存しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"何らかの理由によりデータのバックアップに失敗しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"成功",
				"データの復元に成功しました。アプリケーションを再起動します。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"何らかの理由によりデータのデータ復元に失敗しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"確認",
				"年度更新が完了しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"予期せぬエラーが発生したため、データベースをバージョンアップする事が出来ません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"DBVersion：{0} は、システムでは管理できないデータです。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"対象となるデータがありません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"コード最大値が登録されているため、これ以上新しい{0}を追加することができません。\r\n{0}マスターのコード番号を確認してください。"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"{0}の引落データを作成します。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"{0}の引落データは既に存在します。\r\n作成済みのデータは全てクリアされますが、再作成しますか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"@c(Red)再作成すると元には戻せません。本当によろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"CSVインポートをキャンセルします。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"CSVファイルからデータのインポートを実行します。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"確認",
				"ログファイルの出力が完了しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"{0}は現在ログイン中のため、削除することができません。"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"パスワードを変更します。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"ログファイルの出力に失敗しました。ファイルがなんらかのアプリケーションによって開かれている可能性があります。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"成功",
				"{0}度の引落データを作成しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"何らかの理由で、引落データの作成に失敗しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"{0}の引落データを再作成します。\r\n作成済みのデータは全てクリアされますが、よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"成功",
				"{0}の引落データを再作成しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"成功",
				"Excelの出力が完了しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Error,
				MessageBoxDefaultButton.Button1,
				"エラー",
				"何らかの理由で、Excelの作成に失敗しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button2,
				"確認",
				"{0}名の会員情報をMAMISのデータで更新します。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"指定されたファイルは、MAMISの申請情報CSVではありません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"確認",
				"取込できる会員データがありません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"MAMISデータの取込に失敗しました。\r\nデータベースは更新していません。"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button1,
				"確認",
				"アプリケーションを終了します。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"確認",
				"担当者が1人だけのため、{0}を削除することはできません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"指定されたファイルは、会員管理システムのデータではありません。データ復旧を中止しました。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"管理者が1人もいなくなるため、{0}を一般に変更、または削除することはできません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"確認",
				"条件に合う会員がいません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"確認",
				"条件に合う医療機関がありません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"ファイルを読み込めませんでした。\r\nファイルがあるか、ファイルを開く権限があるかを確かめてから、やり直してください。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"取込設定を保存できませんでした。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"会費マスターに {0} が登録されていないため、医師会の会費を設定できません。会費マスターに登録してから、やり直してください。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"ファイルが見つかりません。\r\n{0}"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"引落口座別集計表と所属医会別引落集計表は、両方を指定してください。\r\n（会費群を規則だけで設定する場合は、両方を空欄にします）"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button1,
				"確認",
				"会費・医会会費の移行を実行します。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"指定したファイルと同じ会費区分の会費データを全て削除してから、移行を実行します。\r\n会費のIDが振り直しになるため、登録済みの会員の会費・会費調整・引落データとの対応が失われます。\r\n元には戻せません。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button1,
				"確認",
				"医療機関の移行を実行します。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"登録済みの医療機関と医療機関の診療科を全て削除してから、移行を実行します。\r\n医療機関のIDが振り直しになるため、登録済みの会員の所属医療機関との対応が失われます。\r\n元には戻せません。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button1,
				"確認",
				"会員の移行を実行します。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"登録済みの会員と、会員に紐づくデータ（会費・診療科・学会・異動情報・会費調整・引落データ）を全て削除してから、移行を実行します。\r\n元には戻せません。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Question,
				MessageBoxDefaultButton.Button1,
				"確認",
				"参加医会・支払方法の移行を実行します。\r\n参加医会のExcelにある会員の会費（医師会会費・医会会費）を、Excelの内容に入れ替えます。よろしいですか？"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"余白設定を保存できませんでした。\r\nいま開いているプレビューと印刷には反映されますが、次に開いたときは元に戻ります。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"{0}"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"基本情報の振込元銀行が登録されていないため、請求書を出力できません。\r\n基本情報で振込元銀行を登録してから、やり直してください。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Information,
				MessageBoxDefaultButton.Button1,
				"確認",
				"取り込む項目がないため、会員情報は更新していません。"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button2,
				"警告",
				"基本情報の振込元の銀行が、銀行マスターにありません。\r\n請求書の銀行名・支店名は「＊銀行不明＊」「＊支店不明＊」になります。\r\nこのまま出力しますか？"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button2,
				"警告",
				"基本情報の振込元の支店が、銀行マスターにありません。\r\n請求書の支店名は「＊支店不明＊」になります。\r\nこのまま出力しますか？"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"会費マスターに無い会費の引落データがあります。\r\n会費名は「＊会費不明＊」になります。金額は合計に入ります。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"会費マスターに無い会費の引落データがあります。\r\nどの納付書の会費か分からないため、納付書には入りません。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"ファイルがほかのアプリケーションで使用中のため、読み込めません。\r\nファイルを閉じてから、やり直してください。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"ファイルの中身が壊れているため、読み込めません。\r\nMAMISから出力し直したファイルを指定してください。"),
			new AppMsgBoxData(
				MessageBoxButtons.OK,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button1,
				"警告",
				"Excelを保存できませんでした。保存先のファイルを開いていないか、保存先に書き込めるかを確かめてください。\r\n{0}"),
			new AppMsgBoxData(
				MessageBoxButtons.YesNo,
				MessageBoxIcon.Warning,
				MessageBoxDefaultButton.Button2,
				"警告",
				"振込先の銀行か支店が、銀行マスターにありません。\r\n総合振込の金融機関名と支店名は、空欄になります。\r\n{0}\r\n会費マスターの銀行コード・支店コードが違うときは、会費マスターで直してください。\r\n正しいときは、銀行マスターに登録してください。\r\nこのまま出力しますか？"),
		};
	}
	
	/// <summary>
	/// アプリケーションで使用するメッセージボックスです。
	/// </summary>
	public partial class AppMsgBox
	{
		/// <summary>
		/// 親設定がなかった場合に参照される背景色です。
		/// </summary>
		public static Color BackColor
		{
			set
			{
				backcolor = value;
			}
		}
		static Color	backcolor = AppConst.FormBackColor;
		/// <summary>
		/// 親設定がなかった場合に参照される親フォームです。
		/// </summary>
		public static Control Parent
		{
			set
			{
				parent = value;
			}
		}
		static Control parent = null;

		/// <summary>
		/// 閉じられた理由
		/// </summary>
		public static ComponentSUI.SMsgBox.eCloseReason CloseReason
		{
			get
			{
				return closeReason;
			}
		}
		static ComponentSUI.SMsgBox.eCloseReason closeReason;
		
		/// <summary>
		/// メッセージボックス表示。Owner指定付。
		/// </summary>
		/// <param name="owner">ダイアログのオーナー</param>
		/// <param name="index">AppMsgBoxIndex列挙子</param>
		/// <param name="arglist">{?} 文字列と置き換えるメッセージ</param>
		/// <returns>ダイアログボタンの押された結果が返ります。</returns>
		public static DialogResult Show(Control owner, AppMsgBoxIndex index, params object[] arglist)
		{
			string					title;
			string					text;
			MessageBoxButtons		buttons;
			MessageBoxIcon			icon;
			MessageBoxDefaultButton	defbutton;
			DialogResult			result;
			
			// 表示前に初期化しておく。
			closeReason = ComponentSUI.SMsgBox.eCloseReason.Default;

			// 表示するメッセージを取得
			getMessage(index, out title, out text, out buttons, out icon, out defbutton, arglist);
			
			// nullなら設定された親を参照しにいく
			if (owner == null)
			{
				owner = parent;
			}
			//¶ 2026/12/04 CC 呼び出し元が渡されず、設定された親も無いときは、前面にある画面を呼び出し元にする（その画面の中央に表示するため）
			if (owner == null)
			{
				owner = Form.ActiveForm;
			}
			
			ComponentSUI.SMsgBox form = new ComponentSUI.SMsgBox(owner, text, title, buttons, icon, defbutton);
			if (owner != null && owner.IsDisposed == false)
			{
				form.StartPosition = FormStartPosition.CenterParent;
				form.BackColor	   = owner.BackColor;
			}
			else
			{
				// 親がなければ中央に表示
				form.StartPosition = FormStartPosition.CenterScreen;
				form.BackColor	   = backcolor;
			}
			form.ShowDialog();
			result = form.Result;
			closeReason = form.CloseReason;
			form.Dispose();
			
			return result;
		}
		
		/// <summary>
		/// メッセージボックス表示。
		/// </summary>
		/// <param name="index">AppMsgBoxIndex列挙子</param>
		/// <param name="arglist">{?} 文字列と置き換えるメッセージ</param>
		/// <returns>ダイアログボタンの押された結果が返ります。</returns>
		public static DialogResult Show(AppMsgBoxIndex index, params object[] arglist)
		{
			return Show(null, index, arglist);
		}
		
		/// <summary>
		/// メッセージボックス表示。
		/// </summary>
		/// <param name="index">AppMsgBoxIndex列挙子</param>
		/// <returns>ダイアログボタンの押された結果が返ります。</returns>
		public static DialogResult Show(AppMsgBoxIndex index)
		{
			return Show(null, index);
		}
		
		/// <summary>
		/// 該当するAppMsgBoxIndex列挙子のメッセージデータを返します。
		/// </summary>
		/// <param name="index">AppMsgBoxIndex列挙子</param>
		/// <param name="title">タイトル</param>
		/// <param name="text">表示メッセージ（取得用）</param>
		/// <param name="buttons">ボタン（取得用）</param>
		/// <param name="icon">表示アイコン（取得用）</param>
		/// <param name="defbutton">最初に選択されているボタン（取得用）</param>
		/// <param name="arglist">{?} 文字列と置き換えるメッセージ</param>
		private static void getMessage(
			AppMsgBoxIndex index,
			out string title,
			out string text,
			out MessageBoxButtons buttons,
			out MessageBoxIcon icon,
			out MessageBoxDefaultButton	defbutton,
			params object[] arglist)
		{
			AppMsgBoxData	data = GetData(index, arglist);
			
			if (data == null)
			{
				title   = "";
				text    = "";
				buttons = MessageBoxButtons.OK;
				icon    = MessageBoxIcon.None;
				defbutton = MessageBoxDefaultButton.Button1;
			}
			else
			{
				title	  = data.Title;
				text	  = data.WorkText;
				buttons	  = data.Button;
				icon	  = data.Icon;
				defbutton = data.DefButton;
			}
		}
		
		/// <summary>
		/// 表示テキストを取得します。
		/// </summary>
		/// <param name="index">メッセージインデックス。</param>
		/// <param name="arglist">表示テキストの{0}などを変換するための情報。</param>
		/// <returns>メッセージボックス情報。</returns>
		public static AppMsgBoxData GetData(AppMsgBoxIndex index, params object[] arglist)
		{
			int		idx = (int)index;
			
			if (idx < 0 || idx >= msgBoxData.Length)
			{
				return null;
			}
			
			AppMsgBoxData		data = msgBoxData[idx];
			
			data.WorkText = data.Text;
			
			// 固有パラメータの変換
			for (int i = 0; i < arglist.Length; i++)
			{
				string	param = "{" + i.ToString() + "}";
				
				data.WorkText = data.WorkText.Replace(param, arglist[i].ToString());
			}
			
			return data;
		}
	}
}

