# 台帳 — FMKaiin

ID は付け直さない。1 つのクラスを使われ方で分けたものは、`F004-1` のように枝番を付け、枝番ごとに 1 件と数える。
数え方・使った検索・入口の無いものは、[棚卸しの控え](runs/2026-12-28/notes/inventory-count.md) にある。

検査の分母（状態が「対象」の件数）: フォーム 58、帳票 38

## フォーム

| ID | 名前 | クラス | 入口 | 種類 | 関係する帳票 | 状態 |
|---|---|---|---|---|---|---|
| F001 | ログイン | FormLogin2 | 起動（Program.Main） | 認証 | — | 対象 |
| F002 | メインメニュー（データ保存・データ復旧・遠隔サポート・ログアウトを含む） | FormMain2 | ログイン後（Program.Main） | メニュー | R039 | 対象 |
| F003 | 会員データ（一覧・検索・削除・CSV 出力。在籍期間の画面を含む） | FormKaiin2 | メニュー > 会員登録 > 会員データ | 一覧 | R034 | 対象 |
| F004-1 | 会員データ：追加 | FormKaiin2_DlgEntry（eMode.Add） | 会員データ > F2 追加 | 入力 | — | 対象 |
| F004-2 | 会員データ：訂正 | FormKaiin2_DlgEntry（eMode.Edit） | 会員データ > F3 訂正 | 入力 | — | 対象 |
| F004-3 | 会員データ：コピー追加 | FormKaiin2_DlgEntry（eMode.Copy） | 会員データ > F5 コピー追加 | 入力 | — | 対象 |
| F004-4 | 会員データ：追加(再入会) | FormKaiin2_DlgEntry（eMode.Rejoin） | 会員データ > 退会の会員を選んで F8 再入会 | 入力 | — | 対象 |
| F005 | 会員情報：異動情報（追加・訂正） | FormKaiin2_DlgEntry_Idoinfo | 会員データの入力 > 情報3 > 異動情報の追加・訂正 | 入力 | — | 対象 |
| F006 | 会員情報：会費予定額調整 | FormKaiin2_DlgChosei | 会員データ > F9 会費額調整 | 入力（一覧） | — | 対象 |
| F007 | MAMISデータ取込（取込結果・取込履歴の画面を含む） | FormMamisImport2 | メニュー > 会員登録 > MAMISデータ取込 | 取込 | — | 対象 |
| F008 | MAMISデータ取込：取込確認 | FormMamisImport2_DlgConfirm | MAMISデータ取込 > F11 取込開始 | 確認・実行 | — | 対象 |
| F009 | MAMISデータ取込：取込設定 | FormMamisImport2_DlgItems | MAMISデータ取込 > F8 取込設定 | 設定 | — | 対象 |
| F010 | 会員情報 | FormOutKaiinJoho2 | メニュー > 会員登録 > 会員情報 | 出力条件 | R001 | 対象 |
| F011 | 会員一覧表 | FormOutKaiinList2 | メニュー > 会員登録 > 会員一覧表 | 出力条件 | R002, R003 | 対象 |
| F012-1 | 医療機関情報 | FormOutIryoKikan2（eReport.Joho） | メニュー > 会員登録 > 医療機関情報 | 出力条件 | R004 | 対象 |
| F012-2 | 医療機関一覧表 | FormOutIryoKikan2（eReport.List） | メニュー > 会員登録 > 医療機関一覧表 | 出力条件 | R005 | 対象 |
| F013 | 会費月別内訳 | FormOutKaihiUchiwakeMonth2 | メニュー > 会員登録 > 会費月別内訳 | 出力条件 | R006 | 対象 |
| F014 | 年会費内訳書 | FormOutKaihiUchiwakeYear2 | メニュー > 会員登録 > 年間会費内訳 | 出力条件 | R007 | 対象 |
| F015 | 会費種別一覧表 | FormOutKaihiList2 | メニュー > 会員登録 > 会費種別一覧表 | 出力条件 | R008, R009 | 対象 |
| F016 | 年間会費徴収予定通知書 | FormOutKaihiYoteiYear2 | メニュー > 会員登録 > 年間会費徴収予定表 | 出力条件 | R010 | 対象 |
| F017 | Excel出力：各種医会等申請書 | FormOutExcelKaihiShinsei2 | メニュー > 会員登録 > 各種医会等申請書 | 出力条件 | R021, R022, R023, R024, R025 | 対象 |
| F018 | Excel出力：市民病院会費請求 | FormOutExcelShimingyoinKaihi2 | メニュー > 会員登録 > 市民病院会費請求 | 出力条件 | R026 | 対象 |
| F019 | Excel出力：年間会費徴収書類 | FormOutExcelNenkanChoshu2 | メニュー > 会員登録 > 年間会費予定通知・徴収明細書 | 出力条件 | R027, R028 | 対象 |
| F020 | 引落データ作成（個別再作成を含む） | FormHikiotoshi2 | メニュー > 引落業務 > 引落データ作成 | 作成処理 | — | 対象 |
| F021 | 引落データ作成：引落データ編集 | FormHikiotoshi2_DlgEntry | 引落データ作成 > F8 編集 | 入力（一覧） | — | 対象 |
| F022 | FBデータ作成 | FormCreateBankFile2 | メニュー > 引落業務 > FBデータ作成 | 出力条件 | R036 | 対象 |
| F023 | iFAXデータ作成 | FormCreateIfaxFile2 | メニュー > 引落業務 > iFAXデータ作成 | 出力条件 | R037 | 対象 |
| F024 | 会員別引落明細表 | FormOutHikiotoshiKaiinMeisai2 | メニュー > 引落業務 > 会員別引落明細表 | 出力条件 | R011 | 対象 |
| F025 | 所属医会別引落明細表 | FormOutHikiotoshiIkaiMeisai2 | メニュー > 引落業務 > 所属医会別引落明細表 | 出力条件 | R012 | 対象 |
| F026 | 所属医会別引落集計表 | FormOutHikiotoshiIkaiShukei2 | メニュー > 引落業務 > 所属医会別引落集計表 | 出力条件 | R013 | 対象 |
| F027 | 引落金額確認表 | FormOutHikiotoshiKakunin2 | メニュー > 引落業務 > 引落金額確認表 | 出力条件 | R014 | 対象 |
| F028 | 未入金者用請求書 | FormOutSeikyuMinyukin2 | メニュー > 引落業務 > 未入金者用請求書 | 出力条件 | R015 | 対象 |
| F029 | 年間会費徴収明細書 | FormOutChosyuMeisaiYear2 | メニュー > 引落業務 > 年間会費徴収明細書 | 出力条件 | R016 | 対象 |
| F030 | 引落口座別集計表 | FormOutHikiotoshiKozaShukei2 | メニュー > 引落業務 > 引落口座別集計表 | 出力条件 | R017 | 対象 |
| F031 | 宛名ラベル（宛先: 会員・参加医会・医療機関） | FormOutAtenaLabel2 | メニュー > 引落業務 > 宛名ラベル | 出力条件（一覧） | R018, R019, R020, R035 | 対象 |
| F032 | Excel出力：医師信用組合振込データ一覧 | FormOutExcelFurikomi2 | メニュー > 引落業務 > 医師信用組合振込データ一覧 | 出力条件 | R029 | 対象 |
| F033 | Excel出力：振込依頼書 | FormOutExcelFurikomiIrai2 | メニュー > 引落業務 > 会費振込依頼書 | 出力条件 | R030 | 対象 |
| F034 | Excel出力：会費納付書 | FormOutExcelNofusho2 | メニュー > 引落業務 > 会費納付書 | 出力条件 | R031, R032, R033 | 対象 |
| F035 | 基本情報 | FormMasterBasic2 | メニュー > マスター設定 > 基本情報 | 入力 | — | 対象 |
| F036 | 銀行情報（一覧） | FormMasterBasic2_Bank | 基本情報 > F5 銀行情報 | 一覧 | — | 対象 |
| F037 | 銀行情報（追加・訂正） | FormMasterBasic2_Bank_DlgEntry | 銀行情報 > F2 追加・F3 訂正 | 入力 | — | 対象 |
| F038 | 担当者マスタ（一覧） | FormMasterTantosha2 | メニュー > マスター設定 > 担当者マスター | 一覧 | — | 対象 |
| F039-1 | 担当者マスタ：追加 | FormMasterTantosha2_DlgEntry（eMode.Add） | 担当者マスタ > F2 追加 | 入力 | — | 対象 |
| F039-2 | 担当者マスタ：訂正 | FormMasterTantosha2_DlgEntry（eMode.Edit） | 担当者マスタ > F3 訂正 | 入力 | — | 対象 |
| F040 | 担当者マスタ：パスワード変更 | FormMasterTantosha2_DlgPwd | 担当者マスタの訂正 > F5 パスワード変更 | 入力 | — | 対象 |
| F041 | 銀行コードマスタ（一覧） | FormMasterBankCode2 | メニュー > マスター設定 > 銀行マスター | 一覧 | — | 対象 |
| F042 | 銀行コードマスタ（追加・訂正） | FormMasterBankCode2_DlgEntry | 銀行コードマスタ > F2 追加・F3 訂正 | 入力 | — | 対象 |
| F043 | 診療科マスタ（一覧） | FormMasterShinryoka2 | メニュー > マスター設定 > 診療科目マスター | 一覧 | — | 対象 |
| F044 | 診療科マスタ（追加・訂正） | FormMasterShinryoka2_DlgEntry | 診療科マスタ > F2 追加・F3 訂正 | 入力 | — | 対象 |
| F045 | 医療機関マスタ（一覧） | FormMasterIryoKikan2 | メニュー > マスター設定 > 医療機関マスター | 一覧 | — | 対象 |
| F046 | 医療機関マスタ（追加・訂正） | FormMasterIryoKikan2_DlgEntry | 医療機関マスタ > F2 追加・F3 訂正 | 入力 | — | 対象 |
| F047 | 医会会費マスタ（一覧） | FormMasterKaihi2 | メニュー > マスター設定 > 医会会費マスター | 一覧 | — | 対象 |
| F048 | 医会会費マスタ（追加・訂正・コピー追加） | FormMasterKaihi2_DlgEntry | 医会会費マスタ > F2 追加・F3 訂正・F5 コピー追加 | 入力 | — | 対象 |
| F049 | 銀行コード選択 | FormSelectorBankCode2 | 会員データの入力 > F9、医会会費マスタの入力 > F9、銀行情報の入力 > F5 | 選択 | — | 対象 |
| F050 | 旧データ移行 | FormKyuDataIko2 | メニュー > マスター設定 > 旧データ移行（権限が SU のときだけ） | 取込 | — | 対象 |
| F051 | 印刷プレビュー | FormReportPreview2 | 印刷の帳票の条件の画面 > F9 印刷プレビュー | プレビュー | R001〜R020 | 対象 |
| F052 | 余白設定 | FormOutBlankSetting2 | 印刷プレビュー > 余白設定 | 設定 | R001〜R020 | 対象 |
| F053 | 実行結果（ログ） | FormLogView2 | 会員データ・宛名ラベルの CSV 出力の後、FBデータ作成・iFAXデータ作成の後、旧データ移行の検証・取込の後 | 結果・出力 | R038 | 対象 |
| F054 | 会員情報：在籍期間 | FormKaiin2_DlgHistory | 会員データ > F6 在籍期間表示 | 表示だけ | — | 対象外（見るだけの画面。F003 に含めて検査する） |
| F055 | MAMISデータ取込：取込結果・取込履歴 | FormMamisImport2_DlgLog | MAMISデータ取込 > F9 履歴、取込の後 | 表示だけ | — | 対象外（見るだけの画面。F007 に含めて検査する） |
| F056 | 宛名ラベル：参加医会の選択 | FormOutAtenaLabel2_DlgIkai | なし | — | — | 対象外（開くコードが無い。指摘は控えに書いた） |
| F057 | 進行状況 | FormBg_Progress | 時間のかかる処理の間 | 表示だけ | — | 対象外（見るだけの画面。開く元に含めて検査する） |
| F058 | 画面の共通の土台 | FormFrame2 | なし | — | — | 対象外（ほかの画面が継ぐ基底クラスで、単独では開かない） |

## 帳票

「印刷」は、プレビューの画面（F051）から出す。

| ID | 名前 | 定義 | 出力条件の画面 | 出力先 | 元のデータ | 状態 |
|---|---|---|---|---|---|---|
| R001 | 会員情報（1 会員 1 ページ） | ReportKaiinJoho / KaiinJoho.rep「KaiinJoho」 | F010 | プレビュー・印刷・PDF | 会員・医療機関・担当診療科・所属学会・参加医会・異動情報 | 対象 |
| R002 | 会員一覧表（銀行名） | ReportKaiinList / KaiinJoho.rep「KaiinList」 | F011 | プレビュー・印刷・PDF | 会員・銀行コード | 対象 |
| R003 | 会員一覧表（参加医会） | ReportKaiinListIkai / KaiinJoho.rep「KaiinListIkai」 | F011 | プレビュー・印刷・PDF | 会員・参加医会・医会会費 | 対象 |
| R004 | 医療機関情報 | ReportIryoKikanJoho / IryoKikan.rep「IryoKikan」 | F012-1 | プレビュー・印刷・PDF | 医療機関・標榜科目・組コード・開設主体 | 対象 |
| R005 | 医療機関一覧表 | ReportIryoKikan / IryoKikan.rep「IryoKikanList」 | F012-2 | プレビュー・印刷・PDF | 医療機関・標榜科目 | 対象 |
| R006 | 会費月別内訳 | ReportKaihiUchiwakeMonth / Kaihi.rep「04_KaihiUchiwakeMonth」 | F013 | プレビュー・印刷・PDF | 引落データ・会員・銀行コード | 対象 |
| R007 | 年会費内訳書 | ReportKaihiUchiwakeYear / Kaihi.rep「05_KaihiUchiwakeYear」 | F014 | プレビュー・印刷・PDF | 会員・参加医会・会費調整・医会会費 | 対象 |
| R008 | 会費種別一覧表（銀行情報なし） | ReportKaihiList / Kaihi.rep「06_KaihiList」 | F015 | プレビュー・印刷・PDF | 医会会費 | 対象 |
| R009 | 会費種別一覧表（銀行情報あり） | ReportKaihiListBank / Kaihi.rep「07_KaihiListBank」 | F015 | プレビュー・印刷・PDF | 医会会費・銀行コード | 対象 |
| R010 | 年間会費徴収予定通知書 | ReportKaihiYoteiYear / Kaihi.rep「10_KaihiYoteiYear」 | F016 | プレビュー・印刷・PDF | 会員・参加医会・会費調整・医療機関 | 対象 |
| R011 | 会員別引落明細表 | ReportHikiotoshiKaiinMeisai / Hikiotoshi.rep「11_HikiotoshiKaiinMeisai」 | F024 | プレビュー・印刷・PDF | 引落データ・会員 | 対象 |
| R012 | 所属医会別引落明細表 | ReportHikiotoshiIkaiMeisai / Hikiotoshi.rep「12_HikiotoshiIkaiMeisai」 | F025 | プレビュー・印刷・PDF | 引落データ・医会会費 | 対象 |
| R013 | 所属医会別引落集計表 | ReportHikiotoshiIkaiShukei / Hikiotoshi.rep「13_HikiotoshiIkaiShukei」 | F026 | プレビュー・印刷・PDF | 引落データ・医会会費・銀行コード | 対象 |
| R014 | 引落金額確認表 | ReportHikiotoshiKakunin / Hikiotoshi.rep「14_HikiotoshiKakunin」 | F027 | プレビュー・印刷・PDF | 引落データ・会員・銀行コード | 対象 |
| R015 | 未入金者用請求書 | ReportSeikyuMinyukin / Hikiotoshi.rep「15_SeikyuMinyukin」 | F028 | プレビュー・印刷・PDF | 引落データ・会員・基本情報の銀行 | 対象 |
| R016 | 年間会費徴収明細書 | ReportChoshuMeisaiYear / Hikiotoshi.rep「16_ChoshuMeisaiYear」 | F029 | プレビュー・印刷・PDF | 引落データ・会員・医療機関 | 対象 |
| R017 | 引落口座別集計表 | ReportHikiotoshiKozaShukei / Hikiotoshi.rep「17_HikiotoshiKozaShukei」 | F030 | プレビュー・印刷・PDF | 引落データ・医会会費・銀行コード | 対象 |
| R018 | 宛名ラベル（12面 アスクル 399-8546） | ReportAtenaLabel / AtenaLabel.rep「AtenaLabel」 | F031 | プレビュー・印刷・PDF | 会員・参加医会・医療機関（宛先で変わる） | 対象 |
| R019 | 宛名ラベル（20面 余白なし PLUS ME-511T） | ReportAtenaLabel / AtenaLabel20A.rep「AtenaLabel」 | F031 | プレビュー・印刷・PDF | R018 と同じ | 対象 |
| R020 | 宛名ラベル（20面 PLUS ME-508T） | ReportAtenaLabel / AtenaLabel20B.rep「AtenaLabel」 | F031 | プレビュー・印刷・PDF | R018 と同じ | 対象 |
| R021 | 各種医会等申請書（新入会） | AppExcelKaihiShinsei2 / KaihiShinseiNyukai.xlsx | F017 | Excel（.xlsx） | 会員・参加医会・医会会費・医療機関 | 対象 |
| R022 | 各種医会等申請書（新入会・研修医） | AppExcelKaihiShinsei2 / KaihiShinseiNyukaiKenshui.xlsx | F017 | Excel（.xlsx） | R021 と同じ | 対象 |
| R023 | 各種医会等申請書（変更） | AppExcelKaihiShinsei2 / KaihiShinseiHenko.xlsx | F017 | Excel（.xlsx） | R021 と同じ | 対象 |
| R024 | 各種医会等申請書（変更・高齢用） | AppExcelKaihiShinsei2 / KaihiShinseiHenkoKorei.xlsx | F017 | Excel（.xlsx） | R021 と同じ | 対象 |
| R025 | 各種医会等申請書（変更・4条C） | AppExcelKaihiShinsei2 / KaihiShinseiHenko4joC.xlsx | F017 | Excel（.xlsx） | R021 と同じ | 対象 |
| R026 | 市民病院会費請求（県医・市医） | AppExcelShiminByoinKaihi2 / ShiminByoinKaihi.xlsx | F018 | Excel（.xlsx） | 会員・参加医会・医療機関（組コード）・会費調整 | 対象 |
| R027 | 年間会費徴収予定通知書（Excel） | AppExcelNenkanChoshu2 / NenkanChoshuYotei.xlsx | F019 | Excel（.xlsx） | 会員・参加医会・会費調整・医療機関 | 対象 |
| R028 | 年間会費徴収明細書（Excel） | AppExcelNenkanChoshu2 / NenkanChoshuMeisai.xlsx | F019 | Excel（.xlsx） | 引落データ・会員・医療機関・銀行コード | 対象 |
| R029 | 医師信用組合振込データ一覧（総合振込） | AppExcelFurikomi2 / Furikomi.xlsx | F032 | Excel（.xlsx） | 引落データ・医会会費・銀行コード | 対象 |
| R030 | 振込依頼書（送金通知などのシートを含む） | AppExcelFurikomiIrai（AppXlsx）/ FurikomiIrai.xlsx | F033 | Excel（.xlsx） | 引落データ・医会会費 | 対象 |
| R031 | 会費納付書（日医） | AppExcelNofusho2 / Nofusho.xlsx「Nichii」 | F034 | Excel（.xlsx） | 引落データ・会費調整・医会会費 | 対象 |
| R032 | 会費納付書（県医） | AppExcelNofusho2 / Nofusho.xlsx「Keni」 | F034 | Excel（.xlsx） | R031 と同じ | 対象 |
| R033 | 会費納付書（市医） | AppExcelNofusho2 / Nofusho.xlsx「Shii」 | F034 | Excel（.xlsx） | R031 と同じ | 対象 |
| R034 | 会員データの CSV | AppKaiinCsvFile | F003 | CSV（UTF-8 BOM 付き） | 会員データの一覧に出ている会員と、その関連のデータ | 対象 |
| R035 | 宛名ラベルの CSV | AppAtenaLabelCsvFile | F031 | CSV（UTF-8 BOM 付き） | 宛名ラベルの一覧で出力にチェックのある宛先 | 対象 |
| R036 | FBデータ（ZENGIN.TXT） | AppBankFile | F022 | FB（全銀形式のテキスト） | 引落データ・会員の口座・基本情報の銀行・銀行コード | 対象 |
| R037 | iFAXデータ | AppIfaxFile | F023 | iFAX（Shift_JIS のテキスト） | 会員・参加医会・iFAXグループ・医療機関 | 対象 |
| R038 | 実行結果のログ | FormLogView2（btnLog_Click） | F053 | CSV（Shift_JIS） | 直前の処理の LogTable | 対象 |
| R039 | データ保存のバックアップ（.dbz） | AppDb.BackupToZip | F002 | ファイル | データベース全体 | 対象外（帳票ではない。F002 のデータ保存・データ復旧として検査する） |
| R040 | エラーログ（err.log） | ErrLog | — | ファイル | 例外の内容 | 対象外（利用者に渡す出力ではない。書き込みが無いことを各画面の検査で見る） |
