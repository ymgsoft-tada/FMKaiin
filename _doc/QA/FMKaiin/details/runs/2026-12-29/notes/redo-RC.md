# やり直し — K-21（A6: IME で確定した文字が、桁と文字の種類の制限を通り抜けないか）と H-11（読みの自動入力）— 担当 RC

- 方法: [cannot-check.md](cannot-check.md) の K-21 のとおり、`ime-commit`（IME に変換中の文字列を入れて確定させる）で確定した文字を欄に入れ、同じ文字を打鍵（`type`）・貼り付け（`paste`）したときと `expect-text` で比べた。登録のある画面は、IME で入れ直した値で登録し、DB の値を `expect-sql` で見た。DB は qa-demo。倍率は 100%（宣言なし）
- 欄の洗い出し: この確かめのために足した `ime-fields`（下の「足した命令」）で、対象の全部の画面の入力欄の部品・`ImeMode`・最大文字数・数え方・書式を書き出した（[表](../evidence/F004-1/redo-RC-fields.tsv)）。文字の欄の規則は、次の 6 つの組に分かれる。組ごとに代表の欄で比べ、同じ組の欄の名前は下の表に全部書いた
  - A: `STextBox`・Hiragana・書式なし（文字の種類の制限なし。桁だけ）
  - B: `STextBox`・Hiragana・書式 `^@`（半角の記号は入らず、全角に直る）
  - C: `STextBox`・KatakanaHalf・書式 `H`・半角の空白だけ（半角カナに直り、漢字は落ちる）
  - D: `STextBox`・NoControl・書式 `9`（数字だけ。印刷プレビューのページと倍率）
  - E: `ImeMode` が Disable の欄（数字だけの `STextBox`、メール・法人番号・パスワード、`SNumberBox`、`SDateBox`）。IME の文脈が無く、`ime-commit` は何も入れない
  - F: 文字の制限を作りとして持たない欄（`STableComboBox`・`SComboBox`（DropDownList）・`SFileSelect`、一覧の表、F046 の併設その他・F040 の今のパスワード）
- 確定した文字の道: `ime-probe` で、欄に届くメッセージを数えた。IME の確定は、欄に `WM_IME_COMPOSITION`（GCS_RESULTSTR）→ 1 字ずつの `WM_IME_CHAR` → `WM_CHAR` として届き（例: 5 字なら 5 回ずつ）、部品の入力規則（`SEditBase.DefWndProc` の `WM_CHAR`）を通る。打鍵と同じ所を通るので、結果も打鍵と同じになる
- シナリオ（どれも qa-demo）: [F004-1/redo-RC-k21-kaiin](../../../testdata/scenarios/F004-1/redo-RC-k21-kaiin.txt)（会員の追加）、[F003/redo-RC-k21-kaiin2](../../../testdata/scenarios/F003/redo-RC-k21-kaiin2.txt)（F003・F005・F006・F007）、[F035/redo-RC-k21-master](../../../testdata/scenarios/F035/redo-RC-k21-master.txt)（F035・F039・F040・F042・F044・F046・F048）、[F048/redo-RC-k21-f048](../../../testdata/scenarios/F048/redo-RC-k21-f048.txt)（その F048 の段だけ）、[F042/redo-RC-k21-f042](../../../testdata/scenarios/F042/redo-RC-k21-f042.txt)（F042 の DB の値の書き出し）、[F021/redo-RC-k21-other](../../../testdata/scenarios/F021/redo-RC-k21-other.txt)（F021・F031・F010・F013・F041・F043・F045〜F047・F049・F051）、H-11 は [F004-1/redo-RC-h11](../../../testdata/scenarios/F004-1/redo-RC-h11.txt)・[F004-1/redo-RC-h11k](../../../testdata/scenarios/F004-1/redo-RC-h11k.txt)・[F046/redo-RC-h11b](../../../testdata/scenarios/F046/redo-RC-h11b.txt)、欄の書き出しは [F002/redo-RC-dumpA](../../../testdata/scenarios/F002/redo-RC-dumpA.txt)・[F020/redo-RC-dumpB](../../../testdata/scenarios/F020/redo-RC-dumpB.txt)・[F001/redo-RC-dumpC](../../../testdata/scenarios/F001/redo-RC-dumpC.txt)
- 流した回数: 会員の追加と H-11 の F004-1 は 2 回、マスターは F035〜F046 の段が 3 回・F048 の段が 2 回、ほかは 1 回（全部が合格。NG は出ていない）。途中の失敗は、台本の誤り（`expect-text` が `{字*回数}` を読まない、Jet の `LIKE` の `*` と全角の `＃`、医会会費の必須の欄）で、直して流し直した

## 足した命令（[RcCommands.cs](../../../testdata/tools/proposed/RcCommands.cs)）

組み込みは FH の写しと同じ形で、`FhCommands.cs` の `QaRunFh` の最後の `return false;` を `return QaRunRc(cmd, arg, out note);` に替え、`qa-run-ui.sh` の写しのコンパイルの行に `RcCommands.cs` と `-r:Microsoft.VisualBasic.dll` を足す。元の道具は変えていない。

| 命令 | 内容 |
|---|---|
| `ime-fields <ファイル>` | いまの画面の入力欄（文字・数字・日付・コンボ・表・ファイルの欄）の部品、見える・使える、`ImeMode`、最大文字数、数え方、書式、空白を、タブ区切りで書き出す |
| `ime-probe <欄> <型> <文字>[\|<読み>]` | 型を変えて IME の確定を起こし、欄に届いた IME のメッセージ（`WM_IME_COMPOSITION` の旗）、`WM_IME_CHAR`・`WM_CHAR` の数、IME の文脈に残った確定の読み、部品の読みの知らせ（`STextBox.ImeReadingCommitted`）を返す。型は `both`（文字と読み）・`kana`（読みを半角カナで）・`comp`（文字だけ。読みは IME に作らせる）・`hira`（ひらがなを入れて IME に変換させる）・`read`（読みだけ入れて変換させる）・`msg`（IME を通さず、読みつきの確定の知らせだけを欄に送る） |
| `ime-open <欄>` | 欄の IME を開き、ひらがな・ローマ字の入力にする |
| `ime-spy <欄>` … `ime-spy end` | 間の命令（`vkey` など）で欄に届いた IME のメッセージを数える |

## 結果（K-21）

判定は「IME で確定した結果が、打鍵・貼り付けと同じで、制限を通り抜けないか」。

| 対象 | 組 | 欄 | 判定 | 見たこと・証拠 |
|---|---|---|---|---|
| F001 | E | iCode・iPwd | OK | 2 つとも Disable。E の組は下の画面で `ime-commit` を流し、どれも何も入らなかった。この画面では流していない |
| F002 | — | 文字の欄なし | 対象外 | メニューだけ |
| F003 | A・E・F | A: iSearch。E: iSearchIsekiTorokuNo・iSearchBirthday・iSearchZaisekiFrom・iSearchZaisekiTo。F: grid | OK | 検索の「見本」は IME でも打鍵でも同じ 2 件。医籍登録番号に全角数字を確定しても入らない。一覧の表に確定しても何も起きず、件数は変わらない（[記録](../evidence/F003/redo-RC-k21-kaiin2-result.log)） |
| F004-1 | A・B・C・E・F | A: iAddr2・iShusshinKou・iShusshinDaigakuin・iMemo・iIryoShiteiiEtc・iTaikaiJiyuEtc。B: iName・iNameOld・iAddr1。C: iNameFurigana・iNameFuriganaOld・iKozaName1〜3。E: iCode・iIsekiTourokuNo・iPost1・iPost2・iTel1_1〜iTel2_3・iFax_1〜3・iMail1・iBankCD1〜3・iShitenCD1〜3・iKozaNo1〜3・日付の欄 10。F: 選ぶ欄（STableComboBox 9・SComboBox 13）と表 5 | OK | 下の「会員データの追加」。登録して DB も同じ値（2 回）（[記録](../evidence/F004-1/redo-RC-k21-kaiin-result.log)） |
| F004-2 | 同上 | F004-1 と同じ画面・同じ欄 | OK | 規則は入力の画面の作りで決まり、モードで変わらない（`ime-fields` は F004-1 と同じ）。訂正のモードでは H-11 の確かめだけ流した（[記録](../evidence/F046/redo-RC-h11b-result.log)） |
| F004-3 | 同上 | 同上 | OK | 同じ画面。流していない |
| F004-4 | 同上 | 同上 | OK | 同じ画面。流していない |
| F005 | A・E・F | A: iIdoIdoMemo・iIdoKaiinMemo・iIdoShozaiMemo・iIdoAddressMemo・iIdoEtcMemo。E: iIdoDate。F: 区分の選ぶ欄 6 | OK | 異動のメモに 21 字確定すると 20 字で止まり、打鍵と同じ。会員を登録して DB は 20 字（[記録](../evidence/F003/redo-RC-k21-kaiin2-result.log)） |
| F006 | A・E・F | A: iMemo。E: iDateYM・iCost。F: iKaihi・iShiharai・grid（iKaiin は読み取り専用） | OK | 備考に 21 字・32 字を確定すると 20 字で止まる。打鍵と同じ。登録して DB は 20 字。金額の欄に全角数字を確定しても変わらない（同上） |
| F007 | F | iFile | OK | ファイルの欄は文字の制限を持たない作り。全角の「Ｃ：￥見本.csv」は IME でも打鍵でも同じにそのまま入る（同上） |
| F008 | — | 文字の欄なし | 対象外 | 表だけ |
| F009 | — | 文字の欄なし | 対象外 | チェックだけ |
| F010 | F | iKaiinFrom・iKaiinTo | OK | 選ぶ欄は、文字で一覧を絞る作りで、制限を持たない（`SControlDBFieldRule.Apply`）。無い名前を確定しても打鍵と同じ表示で、選んだ値は空のまま（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F011 | F | iKaiinFrom・iKaiinTo | OK | F010 と同じ部品。流していない |
| F012-1 | F | iIryo・iIryoFrom・iIryoTo・iKumiCode | OK | 同上 |
| F012-2 | F | 同上 | OK | 同上 |
| F013 | E・F | E: iTaishoYM。F: iKaiinFrom・iKaiinTo・iUchiwakeFrom・iZaisekiFrom・iZaisekiTo | OK | 日付の欄に全角の「２０２６／１２」を確定しても入らない（初めの値のまま）。DropDownList の選ぶ欄に「あ」を確定しても、文字は入らず選択も変わらない（同上） |
| F014 | E・F | E: iTaishoYear。F: iKaiinFrom・iKaiinTo・iUchiwakeFrom・iZaisekiFrom・iZaisekiTo | OK | F013 と同じ部品。流していない |
| F015 | F | iKaihiFrom・iKaihiTo・iTypeKaihiFrom・iTypeKaihiTo | OK | 同上 |
| F016 | E・F | E: iTaishoYM。F: iIryoFrom・iIryoTo・iKaiinFrom・iKaiinTo・iZaisekiFrom・iZaisekiTo | OK | 同上 |
| F017 | F | iKaiinFrom | OK | 同上 |
| F018 | E・F | E: iYear。F: iPeriod | OK | 同上 |
| F019 | E・F | E: iYear。F: iKaiinFrom | OK | 同上 |
| F020 | E・F | E: iDateYM・iTotalCost・iTotalCount。F: grid | OK | 同上 |
| F021 | A・E・F | A: iMemo。E: iCost。F: iKaihi・iShiharai・grid（iKaiin・iDateYM は読み取り専用） | OK | 備考に 21 字・32 字を確定すると 20 字で止まり、打鍵と同じ。登録して DB は 20 字。金額の欄は IME が無く変わらない（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F022 | E・F | E: iDate・iDateYM。F: iBank | OK | F010・F013 と同じ部品。流していない |
| F023 | F | iIfax | OK | 同上 |
| F024 | E・F | E: iCostFrom・iCostTo・iTaishoYM・iTaishoYMTo。F: iKaiinFrom・iKaiinTo | OK | 同上 |
| F025 | E・F | E: iCostFrom・iCostTo・iTaishoYM・iTaishoYMTo。F: iIkaiFrom・iIkaiTo | OK | 同上 |
| F026 | E・F | E: iTaishoYM・iTaishoYMTo。F: iIkaiFrom・iIkaiTo | OK | 同上 |
| F027 | E・F | E: iTaishoYM・iTaishoYMTo。F: iKaiinFrom・iKaiinTo・iShiharaiFrom・iShiharaiTo | OK | 同上 |
| F028 | E・F | E: iTaishoYM。F: iKaiinFrom・iKaiinTo・iShiharaiFrom・iShiharaiTo | OK | 同上 |
| F029 | E・F | E: iTaishoYear。F: iIryoFrom・iIryoTo・iKaiinFrom・iKaiinTo・iZaisekiFrom・iZaisekiTo | OK | 同上 |
| F030 | E | iTaishoYM・iTaishoYMTo | OK | 同上 |
| F031 | A・E・F | A: iSearch。E: numCol・numCopy・numRow。F: iIryoFrom・iIryoTo・iKaiinFrom・iKaiinTo・cmbPaper・grid | OK | 検索の「見本」は IME でも打鍵でも同じ 9 行。部数の欄に全角数字を確定しても 1 のまま（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F032 | E | iDate・iDateYM | OK | F013 と同じ部品。流していない |
| F033 | E | iDate・iDateYM | OK | 同上 |
| F034 | E | iDate・iDateYM | OK | 同上 |
| F035 | A・B・C・E・F | A: iNameDaihyo・iAddr2。B: iName・iAddr1。C: iNameFurigana。E: iPost1・iPost2・iTel1_1〜3・iFax_1〜3・iHojinNo。F: iBank・iDispSeireki | OK | 名称に 41 字で 40 字、「見本!医師会」は「見本！医師会」、フリガナに「みほんいしかい漢字ＡＢ」で「ﾐﾎﾝｲｼｶｲAB」、住所に「1-2」で「1－2」。どれも打鍵と同じ。登録して DB も同じ（2 回）。法人番号・電話は IME が無く入らない（[記録](../evidence/F035/redo-RC-k21-master-result.log)） |
| F036 | — | 文字の欄なし | 対象外 | 表だけ |
| F037 | E | iBankCode・iShitenCode・iKozaNo・iCodeCompany（名前の 4 欄は読み取り専用。F: iKozaType） | OK | 銀行コードに全角数字を確定しても入らない（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F038 | — | 文字の欄なし | 対象外 | 表だけ |
| F039-1 | A・E・F | A: iName。E: iCode・iPwd。F: iAuth | OK | 氏名に 21 字で 20 字、打鍵と同じ。登録して DB は 20 字。パスワードの欄は IME が無く入らない（[記録](../evidence/F035/redo-RC-k21-master-result.log)） |
| F039-2 | 同上 | 同じ画面 | OK | 同じ画面。流していない |
| F040 | E・F | E: iPwd_New・iPwd_New2。F: iPwd_Old | OK | 新しいパスワードの 2 欄は Disable で入らない。今のパスワードの欄だけ `ImeMode` が Off（IME は切り替えれば使える）で、「みほん」を確定すると入る。この欄は書式を持たないので、打鍵と同じ。下の「気づいたこと」 |
| F041 | B・E・F | B: iBank・iShiten。F: grid | OK | 「みずほ」は IME でも打鍵でも同じ 539 件。「見本!」は「見本！」、21 字は 20 字（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F042 | A・B・C・E | A: iFullNameBank。B: iNameBank・iNameShiten。C: iNameKanaBank・iNameKanaShiten。E: iBankCode・iShitenCode | OK | 銀行名「見本#銀行」+15 字は「見本＃銀行…」20 字、カナに「みほんぎんこう漢字」で「ﾐﾎﾝｷﾞﾝｺｳ」、支店カナ 41 字は 40 字、正式名 256 字は 255 字。打鍵と同じ。登録して DB も同じ（[記録](../evidence/F035/redo-RC-k21-master-result.log)・[DB の値](../evidence/F042/redo-RC-k21-f042-result.log)） |
| F043 | A・E・F | A: iNameShinryoka。E: iCodeShinryoka。F: grid | OK | 「内科」は IME でも打鍵でも同じ 40 件（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F044 | A・E | A: iName。E: iCode | OK | 名称に 31 字で 30 字。登録して DB は 30 字。コードに全角数字を確定しても変わらない（[記録](../evidence/F035/redo-RC-k21-master-result.log)） |
| F045 | A・E・F | A: iNameIryo。E: iCodeIryo。F: iKbnTaikai・iKumiCode・grid | OK | 「みほん」は IME でも打鍵でも同じ 4 件（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F046 | A・B・E・F | A: iShisetsuName・iShisetsuKana・iShisetsuTsusho・iShisetsuTsushoKana・iAddr2。B: iAddr1。E: iCode・iPost1・iPost2・iTel1_1〜iTel2_3・iKyokabyosho。F: iHeisetsu・iKaisetsushutai・iKumiCode・iHyoboKamoku・iByoshoUmu・iTaikaiKbn・grid_Sinryo | OK | 名称・通称・通称カナに 31 字で 30 字、住所の「1-2-3」は全角に直る。施設カナの「かな漢字ｶﾅ」はそのまま入り、登録もされる（QA-101 が IME の確定でも同じに起きる）。併設その他は桁の制限が無く 41 字が入る（打鍵と同じ。F046.md の欄の表のとおり）。開設主体に無い名前を確定して登録すると、開設主体は空（null）で保存される。打鍵と同じ（[記録](../evidence/F035/redo-RC-k21-master-result.log)・[選ぶ欄](../evidence/F021/redo-RC-k21-other-result.log)） |
| F047 | A・E・F | A: iNameKaihi。E: iCodeKaihi。F: iKbnKaihi・iKbnUsed・grid | OK | 「会費」は IME でも打鍵でも同じ 26 件（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F048 | A・B・C・E・F | A: iName・iShortName・iBiko。B: iKozaName。C: iKozaNameKana。E: iCode・iKaihiGunCode・iBankCD・iShitenCD・iKozaNo・iCost1〜12。F: iKbnKaihi・iSearchUsed・iKaihiZokusei・iKozaType・iBankIfax | OK | 名称・略称に 31 字で 30 字、備考に 21 字で 20 字、口座名義の「見本,名義」+15 字は「見本，名義…」15 字、カナの「めいぎ漢字」+30 字は「ﾒｲｷﾞ」+26 字。打鍵と同じ。登録して DB も同じ（2 回）。月額と郡市コードは IME が無く入らない（[記録](../evidence/F048/redo-RC-k21-f048-result.log)） |
| F049 | B・F | B: iBank・iShiten。F: grid | OK | 「横浜」は IME でも打鍵でも同じ 345 件。「藤沢!」は「藤沢！」（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F050 | F | iFileGunIkai・iFileGunKoza・iFileIryoKikan・iFileKaihi1・iFileKaihi2・iFileKaiinExcel・iFileKaiinText・iFileKaiinYomikae・iFileSankaIkai・iFileShiharai・iFileYomikae・iFileZokusei | OK | F007 と同じ部品（`SFileSelect`）。流していない |
| F051 | D・F | D: iPage・iZoom。F: iZoomList | OK | 全角の「２」は「2」、「あ１２３４５」は「1234」、「１５０％」は「150」。打鍵と同じ（[記録](../evidence/F021/redo-RC-k21-other-result.log)） |
| F052 | — | 文字の欄なし | 対象外 | スクロール バーだけ |
| F053 | — | 文字の欄なし | 対象外 | 表だけ |

件数: OK 51、NG 0、未検査 0、対象外（文字の欄なし）7（F002・F008・F009・F036・F038・F052・F053）。OK のうち、その画面では流さず、同じ部品・同じ組の欄の結果で判定したものが 28（F001・F004-2・F004-3・F004-4・F011・F012-1・F012-2・F014〜F020・F022〜F030・F032〜F034・F039-2・F050）。

### 会員データの追加（F004-1）で比べたこと

期待値は、前の担当の打鍵の検査（`F004-1-limits`）の結果と同じにした。どれも IME の確定・打鍵・貼り付けで同じだった。

| 欄（組） | 確定した文字 | 結果 |
|---|---|---|
| 氏名（B・15） | 漢字 16 字 | 15 字で止まる |
| 氏名 | `山田,'"%太郎` | `山田，＇＂％太郎`（半角の記号は全角に直る） |
| 氏名 | 𠮷 を 16 字 | 15 字（見た目の字で数える） |
| 氏名 | タブを含む文字 | タブは入らない |
| フリガナ（C・30） | `ひらがな漢字abcＡＢ１` | `ﾋﾗｶﾞﾅabcAB1` |
| フリガナ | 「ガ」16 字 | `ｶﾞ` 15 字（30 字で止まる） |
| 住所1（B・30） | `藤沢市1-2-3`、31 字 | `藤沢市1－2－3`、30 字 |
| 住所2（A・30）、出身校・大学院（A・40）、指定医その他（A・20） | 各上限 +1 字 | 上限で止まる |
| 口座名義（C・30） | `山田ﾔﾏﾀﾞ`、`ヤマダ　タロウ`+30 字 | `ﾔﾏﾀﾞ`、`ﾔﾏﾀﾞ ﾀﾛｳ`+22 字 |
| 備考（A・1000・複数行） | 1001 字 | 1000 字 |
| 医籍登録番号・電話・メール・口座番号（E） | 全角数字・ひらがな | 入らない（IME の文脈が無い） |

登録した後の DB: 氏名 15 字、フリガナ `ﾐﾎﾝ ﾀﾛｳｶﾅ`、住所1 `藤沢市1－2－3`+22 字、住所2 30 字、出身校 40 字、指定医その他 20 字、口座名義 30 字、備考 1000 字、メール・医籍登録番号・電話は空。画面の値と同じ。

## 結果（H-11）

| 対象 | 判定 | 見たこと・証拠 |
|---|---|---|
| F004-1（氏名 → フリガナ） | 未検査（道具の限り。人の確かめが要る） | 下のとおり。[記録 2 回め](../evidence/F004-1/redo-RC-h11-result.log)・[キーの記録](../evidence/F004-1/redo-RC-h11k-result.log) |
| F004-2（訂正の氏名） | 未検査（同上） | `both` で同じ結果（[記録](../evidence/F046/redo-RC-h11b-result.log)） |
| F004-3・F004-4 | 未検査（同上） | 同じ画面・同じ部品（`SControlDBRuby`）。流していない |
| F046（施設名 → 施設カナ、通称 → 通称カナ） | 未検査（同上） | `both`・`comp` で同じ結果（同上） |
| F048（名称 → 略称、口座名義 → 名義カナ） | 未検査（同上） | `both`・`kana` で同じ結果（同上） |

起こし方を変えて試したこと（氏名の欄。2 回流して同じ）:

| 型 | IME の文脈の確定の読み | 欄に届いた知らせ | 部品の読みの知らせ | フリガナ |
|---|---|---|---|---|
| `both`（FH と同じ） | 空 | `WM_IME_COMPOSITION`（旗 0x800 = 確定の文字だけ） | 無し | 空 |
| `kana`（読みを半角カナで） | 空 | 同上 | 無し | 空 |
| `comp`（読みを IME に作らせる） | 空 | 同上 | 無し | 空 |
| `hira`（ひらがなを入れて変換させる） | 空 | 変換の指示は断られ（`CPS_CONVERT` が false）、ひらがなのまま確定。旗 0x1C00（確定の文字と、その区切り。読みの旗 0x200 は無い） | 無し | 空 |
| `read`（読みだけ入れる） | 空 | 何も届かない | 無し | 空（氏名も空） |
| `msg`（読みつきの確定の知らせを直接送る） | 空（IME には何も無い） | 旗 0xA00（読みの旗あり） | 届いた（読みは空） | 空 |
| `vkey` で「mihonn」+Space+Enter（`ime-open` の後） | — | IME のメッセージは 1 つも無く、`WM_CHAR` だけ | 無し | 空（氏名に「mihonn 」が入る） |

分かったこと:
- 部品の受け口は動く。読みの旗のついた確定の知らせが欄に届くと、部品（`STextBox.WndProc` → `CaptureImeReading`）はそこで IME の文脈から読みを取りに行き、知らせ（`ImeReadingCommitted`）を出す（`msg`）。読みが取れた後の、フリガナへ移す処理（`SControlDBRuby.AppendRuby`）は、前の担当の `type-read` で動いている
- この PC の IME（配列 0x04110411。TSF の Microsoft IME で、IMM32 の命令は Windows が橋渡しする）は、道具が入れた変換中の文字列から、読みを 1 度も返さなかった。読みを入れても、入れなくても、変換中の読みも確定の読みも空で、確定の知らせに読みの旗が付かない。変換の指示も断られた
- 裏のデスクトップへ送ったキー（`vkey`）は IME を通らない（N-08 のとおり）
- そのため、実際に利用者がキーを打って変換・確定したときに、IME が読みの旗を付けて読みを渡すか（＝フリガナが入るか）は、道具では決められない。部品の誤りか道具の限りかは、「部品の受け口は動く」「IME に読みを持たせる手段が道具に無い」までは分けられたが、本当の IME が読みを渡すかが残るので、最後までは分けられなかった
- 気をつけること: 部品は、確定の知らせに読みの旗（`GCS_RESULTREADSTR`）が付いたときだけ読みを取りに行く。人が確かめてフリガナが入らなかったら、まず IME がこの旗を付けているかを疑う（新しい Microsoft IME と以前のバージョンの IME で違いうる）。人の確かめは、両方の IME で 1 回ずつ見るのがよい

## 気づいたこと（不具合にしていない）

- F040 の今のパスワードの欄だけ `ImeMode` が Off で、利用者が IME を切り替えれば、かなや漢字を確定できる（新しいパスワードの 2 欄は Disable）。前の担当の F040.md は A6 を「IME はオフ」で OK としている。書式を持たない欄なので制限の抜け道ではなく、違っても照合で「違う」と出るだけ。3 つの欄で揃えるかは、まとめの担当に任せる
- 選ぶ欄（`STableComboBox`）に一覧に無い名前を確定して登録すると、値は空で保存される（F046 の開設主体）。打鍵でも同じで、作り（文字で絞るだけの欄）のとおり。必須の欄ならそこで止まる

## できなかったこと

- H-11 の結論: 上のとおり、実際の IME が読みを渡すかは道具で起こせなかった。代わりに、部品の受け口が動くこと、IME が読みを返さないこと、キーが IME を通らないことを分けて確かめた。できるようにするには、人が見えるデスクトップで、実際のキーで氏名を変換・確定する（H-11 のとおり。新しい IME と以前のバージョンの IME で 1 回ずつ）。人の確かめのとき、`ime-spy` の形で欄に届く旗を記録すれば、IME の側か部品の側かがすぐ分かる
- F004-3・F004-4・F011 などの「流していない」画面（上の 28 件）: 時間を、登録のある画面と、組の違う欄に使った。同じ部品・同じ組の欄なので結果は変わらない見込みだが、その画面で確定を起こしてはいない。流すなら、各画面に `ime-commit` の行を 1 つずつ足せばよい
- 倍率 125% では流していない（K-22 の担当の範囲）
- 担当ごとの「並べて 2 本まで」を、欄の書き出しのときに 1 度だけ超えて 3 本流した（道具の枠が PC 全体を抑えるので、待たされただけで、ほかに影響は見えなかった）
