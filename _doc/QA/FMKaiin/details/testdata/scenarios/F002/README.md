# F002 のシナリオと道具

結果は [F002](../../../runs/2026-12-29/forms/F002.md)。

## 誤りのファイルを作る（F002-bad・F002-stale）

[fix-ws.js](../../tools/fix-ws.js) の `run` で流すときは、次の用意を道具（[qa-prep.js](../../tools/qa-prep.js)）が行う。手で流すときの手順は次のとおり。

1. `make-bad-db.ps1 -Src <検査用の DB の写し> -OutDir <作業フォルダーの下> -Tree <FMKaiin のツリーの根>` を、32 ビットの PowerShell で流す。`upper.db`（DB の版が 9.9.9）と `notkaiin.db`（t_kaiin が無い）ができる
2. `make-bad-dbz.py <同じフォルダー> <検査用の DB の写し>` で、.dbz を作る（good・upper・notkaiin・nodb・subdir・garbagedb・halfdb・notzip・empty・cut）
3. `F002-bad.txt`・`F002-stale.txt`・`F002-tempre-ro.txt`・`F002-tempre-lock.txt` の `<files>` を、そのフォルダーの絶対パスに置き換えた写しを流す。F002-stale・F002-tempre-ro・F002-tempre-lock には、ほかに前の時点の `Data.db` を `stale-s2.db` の名前で置く。F002-tempre-lock には、`X05-mkdbz` で作った `mark.dbz`（[X05 の README](../X05/README.md)）も置く

作業フォルダー（リポジトリの外）は、`make-bad-db.ps1` では `-Work`、`make-bad-dbz.py` では 3 つめの引数で渡す。その外には書かない。DB のパスワードは、道具が流れるときにツリーの `AppConst.cs` から読む。道具にもシナリオにも書いていない。

## DB を全表・全列で比べる（F002-br1・F002-bad・F002-ro・F002-stale・F002-restart）

シナリオの後の作業フォルダーの `Data.db`、保存した .dbz の中の `Data.db`、`backup` の自動の控えを、次の 2 つで比べる。

- `dump-all.ps1 -Db <DB> -Out <tsv> -Tree <ツリーの根>`: 写しを作ってから、すべての表のすべての列を、行を並べ替えて書き出す。元の DB は開かない。32 ビットの PowerShell で流す（Jet の OLE DB のため）
- `diffdump.py <tsv A> <tsv B> [表ごとに見せる行の数]`: 表ごとに、行の多重集合で比べる。最後の行が「全表・全列が同じ」か「違いあり」

検査で比べた組み合わせと結果は、[証拠の F002-db-compare.log](../../../runs/2026-12-29/evidence/F002/F002-db-compare.log) にある。

## 再起動の二重起動の判定（K-46。redo-RF-F002-restart）

`redo-RF-k46.sh` で流す。`redo-RF-k46-RfK46.cs` が、`redo-RF-F002-restart` を K-46 のドライバーで流し、再起動した FMKaiin.exe を外から見る。K-46 のドライバーは、ツリーの `QaUiDriver.cs` の写しに `redo-RF-k46-driver.patch` を当てたもの（ツリーは書き換えない）。使い方と環境変数はスクリプトの先頭、確かめ方と結果は [前の全件の回の RF の記録](../../../runs/2026-12-29/notes/redo-RF.md) の「K-46 の道具」と [2026-12-30-2 の RK の記録](../../../runs/2026-12-30-2/notes/redo-RK.md)。

- 流している間は、ほかの検査を止める（ドライバーが製品と同じ名前の二重起動の鍵を持つ）。ほかの検査が流れていない時に流す
- パッチが当たらないときは、スクリプトが止まる。ドライバー（`make-qa-runner.js` が作る `QaUiDriver.cs`）が変わったので、同じ手当て（二重起動の鍵を分けない・終わりを遅らせる・`#exit-ok` の待ちに入らない・鍵を放さない）を当て直して、パッチを作り直す

## 流し方の注意

- F002-br1・F002-restart・redo-RF-F002-restart・F002-logout は、アプリが終わるのが正しい動きなので、印 `#exit-ok` を付けてある
- F002-bad・F002-bkerr・F002-stale は、アプリが失敗をエラーログに書くのが正しい動きなので、書かれる文を印 `#errlog-ok` で書いてある
- 印の働きは [qa-commands.md](../../tools/qa-commands.md) の「シナリオの印」
- F002-restart で、再起動した FMKaiin.exe の様子を見るには、ドライバーがアプリの終了の後すぐに抜けないようにする必要がある。検査では、手元のドライバーの写しに、環境変数で待つ秒数を受ける行を足した（`domain.ExecuteAssembly` の直後で待つ）。待っても、ドライバーの中のアプリが二重起動の判定をつかんだままなので、再起動した側はすぐ終わる
