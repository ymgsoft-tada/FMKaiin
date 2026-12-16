# FMKaiin

## comset と scomset

- `_Library\_All\scomset\scomset` は、`_Library\_All\comset\comset` から C1・GrapeCity を使う部分を外した写しである
- 2 つに同じ名前のファイルがあるときは、comset のファイルを直してから、そのファイルを scomset へそのまま写す。scomset だけを直さない
- 写す前に、scomset のファイルが、直す前の comset のファイルと同じ中身であることを確かめる。違っていれば写さずに、違いを伝える
- comset にしか無いファイル（C1・GrapeCity を使うもの）は写さない
- scomset の `bin\Debug` は git に入っている。確かめるためだけのビルドでは、出力先（DLL と XML コメントのファイル）をリポジトリの外へ向ける
