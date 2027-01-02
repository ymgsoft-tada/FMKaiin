# 品質保証テスト

まず開く文書: **[FMKaiin/チェックリスト.md](FMKaiin/チェックリスト.md)**（人がすること: 直すもの・決めること）。手で確かめるものは **[FMKaiin/手で確認して欲しいもの.md](FMKaiin/手で確認して欲しいもの.md)**

## いまの状態

| アプリ | 最新の回 | 種類 | 判定 | フォーム（OK / 一部未検査 / NG / 未検査） | 帳票（同じ） | 未解決の重大・中 | まとめ |
|---|---|---|---|---|---|---|---|
| FMKaiin | 2027-01-01-2 | diff | 不合格 | 37 / 0 / 21 / 0 | 24 / 0 / 14 / 0 | 3・5 | [まとめ](FMKaiin/details/runs/2027-01-01-2/summary.md) |

- 種類が diff の回なので、OK は変更した所だけを見た OK と、開くだけの OK。NG には、直さないと決めた番号だけの NG（帳票 10）を含む。分け方はまとめの「件数」にある
- 未解決の重大・中には、直さないと決めた番号（重大 1・中 4）を含む
- すべての観点を見た直近の回は [2026-12-30-2](FMKaiin/details/runs/2026-12-30-2/summary.md)（full）。通しの検査の結果もそこにある
- NG の数は不具合の数ではない。共通の部品の不具合 1 つが多くの画面を NG にしている。どれを直すと何件が OK になるかは、チェックリストの「[直すと多くの画面が直るもの](FMKaiin/チェックリスト.md#直すと多くの画面が直るもの)」にある

## 人がすること

| アプリ | 直さなければならないもの | 手で確かめてほしいもの | 決めてほしいこと | 開く文書 |
|---|---|---|---|---|
| FMKaiin | 重大 2・中 1・軽微 1 | 9 | 質問 93・要望 0（ほかに、検査の進め方が 1） | [チェックリスト.md](FMKaiin/チェックリスト.md)・[手で確認して欲しいもの.md](FMKaiin/手で確認して欲しいもの.md) |

## 文書の読み方

| 知りたいこと | 開く文書 |
|---|---|
| 何を直すか、何を決めるか | [チェックリスト.md](FMKaiin/チェックリスト.md) |
| 何を手で確かめるか | [手で確認して欲しいもの.md](FMKaiin/手で確認して欲しいもの.md) |
| 出荷してよいか、何が残っているか | [最新の回のまとめ](FMKaiin/details/runs/2027-01-01-2/summary.md) |
| 問題の一覧と、直ったかどうか | [issues.md](FMKaiin/details/issues.md) |
| あるフォーム・帳票の結果 | [フォームの一覧](FMKaiin/details/runs/2027-01-01-2/forms.md)・[帳票の一覧](FMKaiin/details/runs/2027-01-01-2/reports.md) から、1 件ごとのファイルへ |
| 何を検査の対象にしているか | [inventory.md](FMKaiin/details/inventory.md) |
| 利用者が決めたこと | [decisions.md](FMKaiin/details/decisions.md) |
| 製品をどう理解して検査しているか | [product-model.md](FMKaiin/details/product-model.md) |
| テストデータの中身と作り方 | [testdata/README.md](FMKaiin/details/testdata/README.md) |
