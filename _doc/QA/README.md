# 品質保証テスト

まず開く文書: **[FMKaiin/チェックリスト.md](FMKaiin/チェックリスト.md)**（人がすること: 直すもの・決めること）。手で確かめるものは **[FMKaiin/手で確認して欲しいもの.md](FMKaiin/手で確認して欲しいもの.md)**

## いまの状態

| アプリ | 最新の回 | 種類 | 判定 | フォーム（OK / 一部未検査 / NG / 未検査） | 帳票（同じ） | 未解決の重大・中 | まとめ |
|---|---|---|---|---|---|---|---|
| FMKaiin | 2026-12-30-2 | full | 不合格 | 4 / 0 / 54 / 0 | 6 / 0 / 32 / 0 | 6・36 | [まとめ](FMKaiin/details/runs/2026-12-30-2/summary.md) |

- 通しの検査（9 件）は、OK 2・OK（一部未検査）3・NG 4
- NG の数は不具合の数ではない。共通の部品の不具合 1 つが多くの画面を NG にしている。どれを直すと何件が OK になるかは、チェックリストの「[直すと多くの画面が直るもの](FMKaiin/チェックリスト.md#直すと多くの画面が直るもの)」にある

## 人がすること

| アプリ | 直さなければならないもの | 手で確かめてほしいもの | 決めてほしいこと | 開く文書 |
|---|---|---|---|---|
| FMKaiin | 重大 6・中 36・軽微 42 | 8 | 90（ほかに、検査の進め方が 1） | [チェックリスト.md](FMKaiin/チェックリスト.md)・[手で確認して欲しいもの.md](FMKaiin/手で確認して欲しいもの.md) |

## 文書の読み方

| 知りたいこと | 開く文書 |
|---|---|
| 何を直すか、何を決めるか | [チェックリスト.md](FMKaiin/チェックリスト.md) |
| 何を手で確かめるか | [手で確認して欲しいもの.md](FMKaiin/手で確認して欲しいもの.md) |
| 出荷してよいか、何が残っているか | [最新の回のまとめ](FMKaiin/details/runs/2026-12-30-2/summary.md) |
| 問題の一覧と、直ったかどうか | [issues.md](FMKaiin/details/issues.md) |
| あるフォーム・帳票の結果 | [フォームの一覧](FMKaiin/details/runs/2026-12-30-2/forms.md)・[帳票の一覧](FMKaiin/details/runs/2026-12-30-2/reports.md) から、1 件ごとのファイルへ |
| 何を検査の対象にしているか | [inventory.md](FMKaiin/details/inventory.md) |
| 利用者が決めたこと | [decisions.md](FMKaiin/details/decisions.md) |
| 製品をどう理解して検査しているか | [product-model.md](FMKaiin/details/product-model.md) |
| テストデータの中身と作り方 | [testdata/README.md](FMKaiin/details/testdata/README.md) |
