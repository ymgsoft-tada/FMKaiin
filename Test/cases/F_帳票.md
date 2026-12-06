# F. 帳票（印刷条件 → プレビュー）

条件の画面は F9 印刷プレビュー・F12 閉じる。プレビューは `FormReportPreview2`、余白設定は `FormOutBlankSetting2`。仕様は `_doc/control/S画面仕様.md`、`CC/調査/会員帳票.md`、`CC/調査/新UI移行.md` の 4.4。

| # | 帳票 | 条件の画面 | メニューのボタン |
|---|---|---|---|
| 1 | 会員情報（1 会員 1 ページ） | `FormOutKaiinJoho2` | `btnRepKaiinJoho` |
| 2 | 会員一覧表（銀行名） | `FormOutKaiinList2` | `btnRepKaiinList` |
| 3 | 会員一覧表（参加医会） | 同上 | 同上 |
| 4 | 医療機関情報 | `FormOutIryoKikan2` | `btnRepIryoKikanJoho` |
| 5 | 医療機関一覧表 | 同上 | `btnRepIryoKikanList` |
| 6 | 会費月別内訳 | `FormOutKaihiUchiwakeMonth2` | `btnRepKaihiUchiwakeMonth` |
| 7 | 年会費内訳書 | `FormOutKaihiUchiwakeYear2` | `btnRepKaihiUchiwakeYear` |
| 8 | 会費種別一覧表（銀行情報あり・なし） | `FormOutKaihiList2` | `btnRepKaihiList` |
| 9 | 年間会費徴収予定通知書 | `FormOutKaihiYoteiYear2` | `btnRepKaihiYoteiYear` |
| 10 | 会員別引落明細表 | `FormOutHikiotoshiKaiinMeisai2` | `btnRepHikiMeisai` |
| 11 | 引落金額確認表 | `FormOutHikiotoshiKakunin2` | `btnRepHikiotoshiKakunin` |
| 12 | 未入金者用請求書 | `FormOutSeikyuMinyukin2` | `btnRepSeikyuMinyukin` |
| 13 | 年間会費徴収明細書 | `FormOutChosyuMeisaiYear2` | `btnRepChosyuMeisaiYear` |
| 14 | 所属医会別引落明細表 | `FormOutHikiotoshiIkaiMeisai2` | `btnRepHikiIkaiMeisai` |
| 15 | 所属医会別引落集計表 | `FormOutHikiotoshiIkaiShukei2` | `btnRepHikiIkaiShukei` |
| 16 | 引落口座別集計表 | `FormOutHikiotoshiKozaShukei2` | `btnRepHikiKozaShukei` |

ケースは、帳票の番号を枝番にして分ける（例: `F-01-08`）。ページ数や元データをプレビューから読む方法、PDF や画像にする方法は未確認。ドライバーへの命令の追加が要る。

| ID | 内容 | DB | 方法 | 状態 | 備考 |
|---|---|---|---|---|---|
| F-01 | 各帳票が、条件を既定のまま（必須だけ入れて）F9 でプレビューでき、F12 で閉じられる | demo | 自 | 未 | 16 件。引落の帳票は、先に引落データを作る |
| F-02 | 各帳票で、必須（対象年月など）を空欄にして F9 を押すと、エラーになりプレビューは出ない | demo | 自 | 未 | |
| F-03 | 範囲指定: From だけ、To だけ、From が To より大きい、同じ値、該当 0 件 | demo | 自 | 保留 | From > To と 0 件のときの期待する動き（メッセージか、空の帳票か）を、帳票ごとに確かめる |
| F-04 | 各帳票の件数と合計が、DB の集計と一致する | demo | 自 | 未 | 架空データは件数が少ないので、値を 1 つずつ確かめられる |
| F-05 | 各帳票の見た目（文字切れ、見出し、桁区切り、日付の形） | demo / copy | 目 | 未 | |
| F-06 | 会費種別一覧表は、「銀行情報 出力する」の有無で帳票が切り替わる | demo | 自＋目 | 未 | |
| F-07 | 会員一覧表は、（銀行名）と（参加医会）を切り替えられる | demo | 自＋目 | 未 | |
| F-08 | 会員情報は 1 会員 1 ページで、会員コードの範囲と在籍区分で絞り込める | demo | 自 | 未 | |
| F-09 | 年会費内訳書は、「※未実装」の注記どおりに動く | demo | 目 | 保留 | 何が未実装かを確かめてから |
| F-10 | 余白設定は、変更がプレビューに反映され、次回も残る | demo | 自＋目 | 未 | |
| F-11 | 実際のプリンターで印刷し、用紙の向きと余白を確かめる | — | 人 | 人 | |
| F-12 | 16 帳票を全件で出し、ページ数が SQL から計算した値と一致する。最終ページの合計が全体の合計と一致する | copy | 自 | 未 | 1 ページの行数は、帳票の定義（`.flxr`）から決める |
| F-13 | グループの切り替わり（医会、口座、会員）で改ページされる。ページをまたぐ明細に見出しが再表示される。小計がグループの末尾にある | copy | 目 | 未 | 改ページの単位は帳票ごとに定義から確かめる |
| F-14 | 1 ページにちょうど収まる件数と、そこから 1 件多い件数で、空白ページや合計だけのページが出ない | copy | 自＋目 | 未 | 範囲指定で件数を調整する |
| F-15 | 会員情報を全会員で出す。診療科、学会、参加医会、異動の行が多い会員で、はみ出しがない | copy | 目 | 未 | 行の多い会員は SQL で探す |
| F-16 | 全件のプレビューが出るまでの時間 | copy | 自 | 未 | |
