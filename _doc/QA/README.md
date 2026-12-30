# 品質保証テスト

まず開く文書: **[FMKaiin/チェックリスト.md](FMKaiin/チェックリスト.md)**（人がすること: 直すもの・決めること）。手で確かめるものは **[FMKaiin/手で確認して欲しいもの.md](FMKaiin/手で確認して欲しいもの.md)**

## いまの状態

| アプリ | 最新の回 | 種類 | 判定 | フォーム（OK / 一部未検査 / NG / 未検査） | 帳票（同じ） | 未解決の重大・中 | まとめ |
|---|---|---|---|---|---|---|---|
| FMKaiin | 2026-12-29-2 | 一部（直しの起こし直し。1 件ごとの判定はし直していない） | 不合格 | — | — | 6・36 | [まとめ](FMKaiin/details/runs/2026-12-29-2/summary.md) |
| FMKaiin（直近の full） | 2026-12-29 | full | 不合格 | 4 / 0 / 54 / 0 | 8 / 0 / 30 / 0 | 7・36（この回の時点） | [まとめ](FMKaiin/details/runs/2026-12-29/summary.md) |

- その後の 2026-12-30 に、残したシナリオの期待値を「正しい動き」にそろえて流し直した。判定は変わらない（[まとめ](FMKaiin/details/runs/2026-12-30/summary.md)）

## 人がすること

| アプリ | 直さなければならないもの | 手で確かめてほしいもの | 決めてほしいこと | 開く文書 |
|---|---|---|---|---|
| FMKaiin | 重大 6・中 36・軽微 40 | 7 | 88（ほかに、検査の進め方が 1） | [チェックリスト.md](FMKaiin/チェックリスト.md)・[手で確認して欲しいもの.md](FMKaiin/手で確認して欲しいもの.md) |

## 文書の読み方

| 知りたいこと | 開く文書 |
|---|---|
| 何を直すか、何を決めるか | [チェックリスト.md](FMKaiin/チェックリスト.md) |
| 何を手で確かめるか | [手で確認して欲しいもの.md](FMKaiin/手で確認して欲しいもの.md) |
| 出荷してよいか、何が残っているか | [直近の全件の回のまとめ](FMKaiin/details/runs/2026-12-29/summary.md)と、その後の直しを確かめた [2026-12-29-2 のまとめ](FMKaiin/details/runs/2026-12-29-2/summary.md) |
| 問題の一覧と、直ったかどうか | [issues.md](FMKaiin/details/issues.md) |
| あるフォーム・帳票の結果 | [フォームの一覧](FMKaiin/details/runs/2026-12-29/forms.md)・[帳票の一覧](FMKaiin/details/runs/2026-12-29/reports.md) から、1 件ごとのファイルへ |
| 何を検査の対象にしているか | [inventory.md](FMKaiin/details/inventory.md) |
| 利用者が決めたこと | [decisions.md](FMKaiin/details/decisions.md) |
| 製品をどう理解して検査しているか | [product-model.md](FMKaiin/details/product-model.md) |
| テストデータの中身と作り方 | [testdata/README.md](FMKaiin/details/testdata/README.md) |
