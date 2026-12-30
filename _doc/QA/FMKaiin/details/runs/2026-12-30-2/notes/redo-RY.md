# 続きの検査（RY）: 1.0.1 で、年月の列に月の 1 日でない日付が保存されうるか

[RD の確かめ](redo-RD.md) の続き。RD は「1 日でない行が DB に残っていると、今の版で見えず、二重になり、作り直しで消えず、帳票で多く数えられる」ことを確かめた。ここでは、その行が **1.0.1 を使っていた利用者の DB にありうるか** を、1.0.1 のビルドを動かして確かめた。あわせて、1.0.1 自身が 1 日でない行をどう扱うかを、今の版と比べた。

検査した版:

- 1.0.1: リポジトリの 2786405 と `_Library` の a5b7667 を組んだビルド（検査用に取り出したツリーでビルドしたもの）。`_Library` の版は推定である（[前の回の X01](../../2026-12-29/cross/X01.md) の「1.0.1 のビルドについて」）
- 今の版: 1151290（`sdev`）と `_Library` の fbce917（この回の検査用に取り出したツリーのビルド）

担当: RY

## 結論

**1.0.1 では、QA-001 の形（2027/01/31 のような、実際に使う月の月末日）は、画面の操作からは保存されない。保存されうる 1 日でない日付は、次の 2 つだけである。**

1. **範囲の上を超える年を確定させたまま保存したときの 2100/12/31**（引落データ・会費予定額調整・会員の学歴の年月。3 つとも動かして確かめた）。今の版でも同じに起きる（QA-020 の動き）
2. **会員の学歴の年月に、取込のもとのファイルの日がそのまま入る**（MAMIS データ取込と旧データ移行。動かして確かめた）。引落データと調整には、取込は書かない

「打ち間違えて直す」（QA-001 の操作）は、1.0.1 ではその月の 1 日になる。1.0.1 の `SDateBox` には、QA-001 の原因の `SDateText.KeepHiddenPart` が無い。

したがって、利用者の DB に実際の月の月末日の引落データ（RD の QA-176 の行）があるのは、**QA-001 のあった版（`_Library` の dee143d から fbce917 の前まで。前の回に検査した fab58ba を含む）でその DB を使ったとき** に限られる。1.0.1 だけを使っていたなら、ありうるのは 2100/12/31 の行である。どちらも、下の「利用者が実データで確かめるための問い合わせ」で数えられる。

### 列ごと・操作ごと

「起きる」は 1 日でない日付が保存されること。動かしたものは 1.0.1 で 2 回流し、値は同じだった（1 回だけのものは、その旨を書いた）。

| 操作 | 引落データ（F020） | 会費予定額調整（F006） | 会員の卒業年月・修了年月・学位取得年月（F004） |
|---|---|---|---|
| 2101 年より後になる年を確定させたまま保存（「3027/01」「9999/12」。和暦の表示では「88/01」も同じ） | **起きる**。2100/12/31 で保存 | **起きる**。2100/12/31 で保存（「8301」も同じ） | **起きる**。2100/12/31 で保存（「85/3」「8703」） |
| 範囲の外を打った後、正しい年月に打ち直す | 起きない（1 日） | 起きない（1 日） | — （引落データと同じ部品。この画面では打ち直しを流していない） |
| キーで打つ・日まで打つ・区切りなし・和暦・月だけ・貼り付け・後ろに足して直す・空にしてから打つ・Enter で確定・Esc で戻す | 起きない（1 日。1 回） | 起きない（打つ・日まで打つ・貼り付け・空からカレンダー） | 起きない（「S58/3」「1985/03/25」「H2/9」は 1 日） |
| カレンダーをキーで開いて選ぶ | 起きない（1 日。2100/12/31 の欄で開いて Enter でも 2100/12/01。1 回） | 起きない | — |
| 処理日が月末の日（2027/01/31 23:40）に画面を開き、何も触らずに作成・登録 | 起きない（初めの値が 2027/01/01。1 回） | 起きない（空からカレンダーで 2027/01/01。1 回） | — |
| 1 日でない値のある行を開き、変えずに登録 | — （引落データに訂正の欄は無い） | 新しくは起きない。もとの日のまま残る（1 回） | 新しくは起きない。もとの日のまま残る |
| コピー追加 | — | — | 起きない（学歴の年月を引き継がず、空で開く） |
| 再入会 | — | — | 新しくは起きない。もとの会員の日つきの値を、新しい行へそのまま引き継ぐ |
| MAMIS データ取込 | 書かない（読んだだけ） | 書かない（読んだだけ） | **起きる**（CSV の年月に日が入っているとき。その日のまま保存） |
| 旧データ移行 | 書かない。行の数は変わらなかった | 書かない。行の数は変わらなかった | **起きる**（ファイルの卒業年月・学位取得年月に日が入っているとき。その日のまま保存） |

- 下の端（1868 年より前）は 1868/01/01 になる。1 日だが、打った年月とは違う（QA-020）
- 2 桁の年が令和になる動き（QA-020）で、2101 年より前に収まる年（たとえば「62/3」は 2080/03/01）は、1 日のまま誤った年で保存される。「1 日でない行」を数えるだけでは見つからないので、問い合わせに先の年の行を数えるものを足した

### 分からないこと（残った穴）

- 配った 1.0.1 そのものは動かしていない。ビルドの `_Library` の版は推定である。ただし、`SDateBox`・`SDateText`・`SCalendarPopup` の履歴を読んだかぎり、1.0.1 のコミットより前のどの版にも `KeepHiddenPart` は無く、端にそろえる `Clamp` はある（a5b7667 から、1.0.1 のコミットの直前の 19671dc までの差は、月日の形の追加だけ）
- S 系の画面になる前の Gc 系の画面（`bk` の `FormHikiotoshi`・`FormKaiin_DlgChosei`）は動かしていない。配った版からは開けない（`FormMain2` の `OpenLegacySideBySide` が false）。開発中の版でその DB を使っていたなら、その時の行は確かめられていない
- カレンダーをマウスで選ぶ操作は動かしていない（キーでは動かした。`SCalendarPopup.Normalize` が月の形で 1 日にそろえることは読んだ）
- 1.0.1 のファンクションキーは、道具の `key`（ボタンの処理を直に呼ぶ）で押した。実際のキーの道（`FunctionKeyBinder` が先に `ISEditCommit.CommitEdit` を呼ぶ）は読んだだけである。確定されなければ前の値（1 日）が使われるので、1 日でない値が増える向きではない
- MAMIS の実際の CSV で、年月の項目に日が入るかは分からない（日を入れた CSV は検査のために作った）
- 利用者の実データは開いていない（開かない決まり）

## 年月を日付の型で持つ列

テンプレート（`system/Data.mdb`）の定義と `XApp_t_*.cs` を突き合わせた。年月として使う日付の型の列は次の 7 つで、ほかの日付の列は年月日か更新の時刻である。テンプレートは 1.0.1 と今の版でバイトまで同じ。

| 列 | 書く所（1.0.1。今の版も同じ形） | 1 日にそろえる所 | 読む所 |
|---|---|---|---|
| `t_hikiotoshi.Hiki_DateYM` | `FormHikiotoshi2` の `createData`（作成・作り直し・個別再作成）、`FormHikiotoshi2_DlgEntry`（編集。親の `SelectYM`） | コードには無い。画面を開いたときの初めの値だけ、月の 1 日にしている。あとは入力の部品（`SDateBox`）まかせ | 等しい: `FormHikiotoshi2`、`FormHikiotoshi2_DlgEntry`、`AppBankFile`（FB データ）、`AppExcelFurikomi`、`AppExcelNofusho`、引落の帳票の単月、`ReportFlexSeikyuMinyukin`。範囲: 引落の帳票の複数月、`ReportFlexHikiotoshiKaiinMeisai`、`ReportFlexChoshuMeisaiYear`、`AppExcelFurikomiIrai`、`AppExcelNenkanChoshu` |
| `t_kaiin_chosei.KCS_DateYM` | `FormKaiin2_DlgChosei`（`SControlDBDate` で欄の値をそのまま） | コードには無い。部品まかせ | 等しい: `AppKaiin` の `Choseis`（年月をキーにした辞書。引落データの作成と `AppExcelShiminByoinKaihi` が引く）、`AppExcelNofusho`、`ReportFlexKaihiUchiwakeMonth`。範囲: `ReportFlexKaihiUchiwakeYear`、`ReportFlexKaihiYoteiYear`（月だけを使う） |
| `t_kaiin.Kaiin_DateSotsugyo`・`Kaiin_DateShuryo`・`Kaiin_DateShutokuGakui` | `FormKaiin2_DlgEntry`（`SControlDBDate`）、`AppMamisImport`（`addDate`。年月が同じなら変えず、違えば CSV の値をそのまま）、`AppExcelImportKaiin`（旧データ移行。卒業年月と学位取得年月。`AppExcelImport.tryParseDate` は、日があれば日つき、無ければ 1 日） | コードには無い。部品まかせ。取込は、もとの値の日をそのまま入れる | 年月としてだけ使う（画面と一覧の表示、MAMIS の突き合わせ）。日で絞る所は無い |
| `t_basic.BAS_DateYM`・`BAS_DateYMLatest` | どちらの版のコードも書かない | — | どちらの版のコードも読まない |

- `SDateBox` の年月の形で、打った文字は `SDateText.TryParse` が日の無い年月を 1 日にし、3 つめの区切りの後の日は捨てる。カレンダーは `SCalendarPopup.Normalize` が 1 日にそろえる。範囲（`MinDate`・`MaxDate`。画面はどれも既定のまま）の外は `Clamp` が端の日付そのもの（上は 2100/12/31）にする。プログラムから入れた値と DB から読んだ値は、日も時刻もそのまま持つ
- 読む所の SQL の形は、1.0.1 と今の版で同じである

## 1.0.1 を動かして見た値

どれも裏のデスクトップで流し、最後まで流れた。DB の行は `show-sql`・`dump-sql` で見た。「両方」は 1.0.1 と今の版の両方に流して、値がすべて同じだったもの。

| シナリオ | 版と回数 | 見た値 |
|---|---|---|
| `RY-hiki-type`（F020 の処理月度への入れ方） | 両方。各 1 回 | 初めの値 2026/12/01。「2027/01」→ 01/01、「2027/03/31」→ 03/01、「2027/2/30」→ 02/01、「202704」→ 04/01、「0906」→ 2027/06/01、「R9/7」「R09.08.31」「令和9年9月30日」→ 1 日、「H31/4」→ 2019/04/01、「1」→ 2026/01/01、「20270531」「2027」「2027/13」→ 読めずに前の値、空 → 空、空の後「2027/10」→ 10/01、貼り付け「2027/11/30」→ 11/01、後ろに足して直す → 12/01。「2207/01」「88/01」「3027/01」「9999/12」→ **2100/12/31**、打ち直すと 1 日。「1700/05」→ 1868/01/01。カレンダーはいつも 1 日。2027/01 を作成 → 83 行・276,466 円、1 日でない行 0、時刻つきの行 0 |
| `RY-hiki-far`（範囲の外の年のまま作成） | 1.0.1 で 2 回、今の版で 2 回 | 「3027/01」のまま作成 → 確認は「令和82年12月度」→ **2100/12/31 で 82 行・270,966 円が保存された**。開き直して「2100/12」→ 2100/12/01 で 0 件に見え、作成すると二重（12/01 と 12/31 に 82 行ずつ）。作り直しても 12/31 の行は残る。もう一度範囲の外の年を打って 12/31 にすると、その行が見え、作り直しはその行を作り直す |
| `RY-chosei-type`（F006 の月分） | 1.0.1 で 2 回、今の版で 1 回 | 打つ → 2027/01/01、「2207/01」を直す → 01/01、「88/01」を「R9/2」に直す → 02/01、**「3027/01」のまま → 2100/12/31**、空からカレンダー → 2027/01/01、「2027/03/31」→ 03/01、**「8301」→ 2100/12/31**、貼り付け → 04/01。開き直して変えずに登録しても同じ。時刻つきの行 0 |
| `RY-kaiin-ym`（F004 の学歴の年月） | 1.0.1 で 2 回、今の版で 2 回 | 「S58/3」→ 1983/03/01、「1985/03/25」→ 03/01、**「85/3」→ 2100/12/31**、**「8703」→ 2100/12/31**、「H2/9」→ 1990/09/01。卒業年月が 1990/03/25 の会員（`sql` で作った）は「平成 02年03月」と出て、変えずに登録しても 03/25 のまま。コピー追加は学歴の年月が空で開く |
| `RY-monthend-now`（今日を 2027/01/31 23:40 にする） | 1.0.1 で 1 回 | F020 の初めの値 2027/01/01。触らずに作成 → 83 行・276,466 円、1 日でない行 0。月だけ「2」→ 2027/02/01。F006 は空からカレンダー → 2027/01/01、月だけ「3」→ 2027/03/01 |
| `RY-rejoin`（再入会） | 1.0.1 で 2 回、今の版で 1 回 | 卒業年月 1989/03/20・修了年月 1995/03/31 の退会した会員（`sql` で作った）を再入会 → 画面に同じ値で出て、新しい行にも 1989/03/20・1995/03/31 で保存された |
| `RY-mamis-day`（MAMIS データ取込） | 1.0.1 で 2 回、今の版で 1 回 | CSV の 2010/03/15・2014/03/31・2019/9/20 は、確認の画面では「2010/03」「2014/03」「2019/09」と出て、**2010/03/15・2014/03/31・2019/09/20 で保存された** |
| `RY-kyu-day`（旧データ移行の会員） | 1.0.1 で 2 回、今の版で 1 回 | 「1995/03/31」→ **1995/03/31**、「2001/9」→ 2001/09/01、「1990/3/25」→ **1990/03/25**、「平成5年3月31日」→ **1993/03/31**、「昭和60年3月」→ 1985/03/01、日付の連番「33000」→ **1990/05/07**。調整と引落データの行の数は、前後で変わらない（全クリアは流していない） |

## 1.0.1 は、1 日でない行をどう扱うか

RD の DB（`qa-demo-end`・`qa-demo-dbl`）とシナリオを、1.0.1 に流した。**値は、RD が今の版で見たものとすべて同じだった。1.0.1 と今の版の違いは無い。** 個々の値の意味は [RD の「場面ごとの結果」](redo-RD.md#場面ごとの結果) にある。

| シナリオ（1.0.1 で 1 回ずつ） | 見た値 |
|---|---|
| `RY-end101`（`qa-demo-end`。RD の `RD-end-chain` の写し） | 2027/01 は 0 件に見え、個別再作成・編集は無効。作成すると 1 日に 83 行・276,466 円ができ、31 日の 82 行・271,966 円は残る。作り直し・個別再作成でも残る。FB データは 2027/01 が 15 件・235,066 円。R017 は単月 276,466、2026/12〜2027/01 が 547,932、**2027/01〜02 が 819,648**。R016 の年間徴収金額の和は **819,648**。R028 は 1 月が 2 倍 |
| `RY-dbl101`（`qa-demo-dbl`。RD の `RD-dbl-reps` の写し） | R017 は 276,466／547,932／548,432。R016 の年間徴収金額の和は 548,432。R028 は 1 月が 2 倍。FB データは 15 件・235,066 円 |
| `RY-chosei-end`（調整を 2027/02/28 にした DB。RD の `RD-chosei-end` の写し） | 調整が効かずに作られる（会員 10015 は 10,700）。会費予定額調整の画面は「令和 09年02月」と出て値は 02/28。変えずに登録すると 02/28 のまま、打ち直して登録すると 02/01。その後の作り直しで 12,200 になる |

- RD の QA-176（月末日の行が見えず・消えず・多く数えられる）は、今の版で悪くなったことではない。1.0.1 でも同じに起きる
- 1.0.1 の出力の読み方: R028 は .xls を NPOI の道具（XA の `XlDump.exe`。Excel は使わない）で読み、合計の式に計算済みの値が無いので明細の行を足した。R016 は、1.0.1 の PDF で字の位置が今の版と少し違い、`r015_lib` が月の欄を 1 つ右に読むので、月の欄を全部足して比べた（行の合計は今の版と同じ）

## DB の版の更新

- `AppDbUpdate.Data.DB.cs` の更新は、列の追加（`t_basic`・`t_kaiin_kaihi`・`t_kaiin`）だけで、年月の列にも、その行にも触らない
- このファイルと `AppDbUpdate.cs`・`AppDbUpdateManager.cs` は、1.0.1 と今の版で中身が同じである。1.0.1 の DB を今の版で開いても、年月の列は変わらない（読んで確かめた。RD と上の表の DB は、どちらの版でも同じ値で読めた）

## 利用者が実データで確かめるための問い合わせ

実データの写しを Access（Jet）で開いて流す。検査では実データに流していない。検査用の DB に 1 日でない行・時刻つきの行・先の年の行を仕込み、どの問い合わせも流れて、仕込んだ行を拾うことを確かめた（`RY-sqlcheck`）。空の欄があっても止まらない書き方にしてある。

1 つめで、列ごとの数が分かる。全部 0 なら、1 日でない行は無い。

```sql
SELECT 't_hikiotoshi.Hiki_DateYM' AS 列, COUNT(*) AS 行数 FROM t_hikiotoshi
 WHERE (Day(Hiki_DateYM) <> 1 OR Hour(Hiki_DateYM) <> 0 OR Minute(Hiki_DateYM) <> 0 OR Second(Hiki_DateYM) <> 0)
UNION ALL SELECT 't_kaiin_chosei.KCS_DateYM', COUNT(*) FROM t_kaiin_chosei
 WHERE (Day(KCS_DateYM) <> 1 OR Hour(KCS_DateYM) <> 0 OR Minute(KCS_DateYM) <> 0 OR Second(KCS_DateYM) <> 0)
UNION ALL SELECT 't_kaiin.Kaiin_DateSotsugyo', COUNT(*) FROM t_kaiin
 WHERE (Day(Kaiin_DateSotsugyo) <> 1 OR Hour(Kaiin_DateSotsugyo) <> 0 OR Minute(Kaiin_DateSotsugyo) <> 0 OR Second(Kaiin_DateSotsugyo) <> 0)
UNION ALL SELECT 't_kaiin.Kaiin_DateShuryo', COUNT(*) FROM t_kaiin
 WHERE (Day(Kaiin_DateShuryo) <> 1 OR Hour(Kaiin_DateShuryo) <> 0 OR Minute(Kaiin_DateShuryo) <> 0 OR Second(Kaiin_DateShuryo) <> 0)
UNION ALL SELECT 't_kaiin.Kaiin_DateShutokuGakui', COUNT(*) FROM t_kaiin
 WHERE (Day(Kaiin_DateShutokuGakui) <> 1 OR Hour(Kaiin_DateShutokuGakui) <> 0 OR Minute(Kaiin_DateShutokuGakui) <> 0 OR Second(Kaiin_DateShutokuGakui) <> 0)
UNION ALL SELECT 't_basic.BAS_DateYM', COUNT(*) FROM t_basic
 WHERE (Day(BAS_DateYM) <> 1 OR Hour(BAS_DateYM) <> 0 OR Minute(BAS_DateYM) <> 0 OR Second(BAS_DateYM) <> 0)
UNION ALL SELECT 't_basic.BAS_DateYMLatest', COUNT(*) FROM t_basic
 WHERE (Day(BAS_DateYMLatest) <> 1 OR Hour(BAS_DateYMLatest) <> 0 OR Minute(BAS_DateYMLatest) <> 0 OR Second(BAS_DateYMLatest) <> 0);
```

引落データに 1 日でない行があったとき。その日付ごとの行数・金額と、書かれた時期（どの版で作られたかの手がかり）。

```sql
SELECT Hiki_DateYM, COUNT(*) AS 行数, SUM(Hiki_Cost) AS 金額, MIN(LastUpdate) AS 最初の更新, MAX(LastUpdate) AS 最後の更新
  FROM t_hikiotoshi
 WHERE (Day(Hiki_DateYM) <> 1 OR Hour(Hiki_DateYM) <> 0 OR Minute(Hiki_DateYM) <> 0 OR Second(Hiki_DateYM) <> 0)
 GROUP BY Hiki_DateYM
 ORDER BY Hiki_DateYM;
```

その月に 1 日の行もあるか（あれば二重。期間で拾う帳票で、その月が多く出る）。

```sql
SELECT Format(Hiki_DateYM, 'yyyy/mm') AS 月,
       SUM(IIf((Day(Hiki_DateYM) <> 1 OR Hour(Hiki_DateYM) <> 0 OR Minute(Hiki_DateYM) <> 0 OR Second(Hiki_DateYM) <> 0), 0, 1)) AS 一日の行数,
       SUM(IIf((Day(Hiki_DateYM) <> 1 OR Hour(Hiki_DateYM) <> 0 OR Minute(Hiki_DateYM) <> 0 OR Second(Hiki_DateYM) <> 0), 0, Hiki_Cost)) AS 一日の金額,
       SUM(IIf((Day(Hiki_DateYM) <> 1 OR Hour(Hiki_DateYM) <> 0 OR Minute(Hiki_DateYM) <> 0 OR Second(Hiki_DateYM) <> 0), 1, 0)) AS 一日でない行数,
       SUM(IIf((Day(Hiki_DateYM) <> 1 OR Hour(Hiki_DateYM) <> 0 OR Minute(Hiki_DateYM) <> 0 OR Second(Hiki_DateYM) <> 0), Hiki_Cost, 0)) AS 一日でない金額
  FROM t_hikiotoshi
 GROUP BY Format(Hiki_DateYM, 'yyyy/mm')
HAVING SUM(IIf((Day(Hiki_DateYM) <> 1 OR Hour(Hiki_DateYM) <> 0 OR Minute(Hiki_DateYM) <> 0 OR Second(Hiki_DateYM) <> 0), 1, 0)) > 0
 ORDER BY Format(Hiki_DateYM, 'yyyy/mm');
```

調整に 1 日でない行があったとき（会員は ID だけを出す）。

```sql
SELECT ID_Auto, ID_Kaiin, ID_Kaihi, KCS_DateYM, KCS_Cost, LastUpdate
  FROM t_kaiin_chosei
 WHERE (Day(KCS_DateYM) <> 1 OR Hour(KCS_DateYM) <> 0 OR Minute(KCS_DateYM) <> 0 OR Second(KCS_DateYM) <> 0)
 ORDER BY KCS_DateYM, ID_Kaiin;
```

会員の学歴の年月に 1 日でない行があったとき（会員コードだけを出す）。

```sql
SELECT CD_Kaiin, Kaiin_DateSotsugyo, Kaiin_DateShuryo, Kaiin_DateShutokuGakui
  FROM t_kaiin
 WHERE (Day(Kaiin_DateSotsugyo) <> 1 OR Hour(Kaiin_DateSotsugyo) <> 0 OR Minute(Kaiin_DateSotsugyo) <> 0 OR Second(Kaiin_DateSotsugyo) <> 0)
    OR (Day(Kaiin_DateShuryo) <> 1 OR Hour(Kaiin_DateShuryo) <> 0 OR Minute(Kaiin_DateShuryo) <> 0 OR Second(Kaiin_DateShuryo) <> 0)
    OR (Day(Kaiin_DateShutokuGakui) <> 1 OR Hour(Kaiin_DateShutokuGakui) <> 0 OR Minute(Kaiin_DateShutokuGakui) <> 0 OR Second(Kaiin_DateShutokuGakui) <> 0)
 ORDER BY CD_Kaiin;
```

1 日だが、ありそうにない年の行（範囲の下の端の 1868/01/01 と、2 桁の年が令和になったもの）。引落データと調整は 2000 年より前か今日から 2 年より先、会員の学歴は今日より後を数える。

```sql
SELECT 't_hikiotoshi' AS 表, COUNT(*) AS 行数 FROM t_hikiotoshi
 WHERE Hiki_DateYM < #2000/01/01# OR Hiki_DateYM > DateAdd('yyyy', 2, Date())
UNION ALL SELECT 't_kaiin_chosei', COUNT(*) FROM t_kaiin_chosei
 WHERE KCS_DateYM < #2000/01/01# OR KCS_DateYM > DateAdd('yyyy', 2, Date())
UNION ALL SELECT 't_kaiin', COUNT(*) FROM t_kaiin
 WHERE Kaiin_DateSotsugyo > Date() OR Kaiin_DateShuryo > Date() OR Kaiin_DateShutokuGakui > Date();
```

```sql
SELECT CD_Kaiin, Kaiin_DateSotsugyo, Kaiin_DateShuryo, Kaiin_DateShutokuGakui
  FROM t_kaiin
 WHERE Kaiin_DateSotsugyo > Date() OR Kaiin_DateShuryo > Date() OR Kaiin_DateShutokuGakui > Date()
 ORDER BY CD_Kaiin;
```

結果の読み方:

- 引落データの 1 日でない行が **2100/12/31 だけ** なら、範囲の外の年のまま作成したものである。今の帳票には出ない（2100 年を指定したときだけ出る）。画面からは、もう一度範囲の外の年を打つと見えるが、消す手段は無い
- 引落データに **実際の月の月末日** の行があれば、RD の QA-176 の害が、その月を含む期間の帳票に出ている。直し方は [RD の「4. 今の版の画面で直せるか」](redo-RD.md#4-今の版の画面で直せるか) にある
- 調整の 1 日でない行は、その月の引落データに効いていない。会費予定額調整の画面で年月を打ち直して登録すれば 1 日になる
- 会員の学歴の年月の 1 日でない行は、年月としてだけ使われるので、金額や帳票の数には響かない（読んだ範囲）。2100/12/31 と今日より後の行は、打ち間違いなので、会員データの画面で直す

## 指摘の案

| 番号 | 重大度の案 | 見出し | 確かめ |
|---|---|---|---|
| [QA-020](../../../issues.md)（新しい番号にせず、QA-020 に入れた。起きる画面に F020 を足した） | 軽微 | 引落データ作成（F020）で、範囲の外の年を打ったまま作成すると、2100/12/31 の引落データが保存される。その行は「2100/12」を選んでも見えず、画面から消す手段が無い | `RY-hiki-far` を 1.0.1 で 2 回、今の版で 2 回。値は同じ |

- QA-020（範囲の外の日付が端の日付へ変わる）の起きる画面に F020 を足すなら、新しい番号は要らない。F006 と F004 の 2100/12/31 は、この回の [F006](../forms/F006.md)・[F004-1](../forms/F004-1.md) に QA-020 として書いてある。足すことは「1.0.1 でも同じに起きる」だけである
- 軽微とするわけ: 確認の知らせに「令和82年12月度」と出るので、気づける。保存されるのは 2100 年の行で、今の月の画面・FB データ・帳票には出ない。ただし、気づかずに「はい」を押すと、打ったつもりの月のデータは作られていない
- 和暦の表示で、西暦の下 2 桁のつもりの「85/3」「8703」が 2100/12/31 になるのは、QA-020 の「2 桁の年は令和になる」と端の日付の組み合わせである。卒業年月ではありうる打ち方なので、QA-020 を決めるときの材料になる
- 取込で会員の学歴の年月に日が残ることは、害が見つからないので指摘にしない。年月の列を 1 日にそろえる直し（道具や版の更新）を入れるなら、この 3 つの列も対象にするかを決める材料になる
- RD の QA-176 について: 1.0.1 でも扱いは同じなので、「今の版で悪くなった」とは書かない。1.0.1 だけを使っていた DB には、実際の月の月末日の行は画面の操作からはできない（上の結論）

## シナリオと置き場

下のシナリオ・道具・結果は、リポジトリの外の作業フォルダーにあった（回の終わりに消した）。シナリオはリポジトリへ入れていない（[scenarios](scenarios.md) の「入れなかったもの」）。

- シナリオ: どれも `#look`。旧データ移行だけは SU でログインするので、`fill-su-password.ps1` で埋めた写しを流した
- 流し方: 版（1.0.1・今の版）を選んで流す写しの道具（RB の `ver-rb.sh` の写し）で流した。RD の DB（直す前の版の残した行のある DB）を使うものは、その DB のフォルダーを替えて流した。1.0.1 では、ファンクションキーを `key` で押す。もう一度流すには、1.0.1 のツリーを取り出してビルドし、本体の道具の `QA_SRC` にそのビルドのフォルダーを書く。RD の DB は [S の F020](../../../testdata/scenarios/F020/) の `FB-mkend-a`・`FB-mkend-b` で作り、`QA_DB_DIR` に置く（どちらも [product-model.md](../../../product-model.md) の「検査用の環境」）
- 結果と `dump-sql` の書き出し: 版ごと・シナリオごとに作業フォルダーにあった。値は上の各節に写してある
- 1.0.1 の出力と DB の行の突き合わせ: 担当の読み取りの道具（`ana101.py`）と、その結果（`end101.txt`・`dbl101.txt`）。値は上の各節に写してある
- 問い合わせ: 中身は上の「利用者が実データで確かめるための問い合わせ」にある（`RY-sqlcheck` が流したのは、その 1 行ずつの形の写し）
