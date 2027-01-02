# FMKaiin

## comset と scomset

- `_Library\_All\scomset\scomset` は、`_Library\_All\comset\comset` から C1・GrapeCity を使う部分を外した写しである
- 2 つに同じ名前のファイルがあるときは、comset のファイルを直してから、そのファイルを scomset へそのまま写す。scomset だけを直さない
- 写す前に、scomset のファイルが、直す前の comset のファイルと同じ中身であることを確かめる。違っていれば写さずに、違いを伝える
- comset にしか無いファイル（C1・GrapeCity を使うもの）は絶対写さない

## 知らせの文言（Tips・MsgBox）

- 文言は、`_doc/AppMsgBox.xlsx`・`_doc/AppToolTip.xlsx` に登録した項目を使う。`AnythingMessage`・`AnythingTips` に文を直に渡すことは禁止
- 出すのは、必ず S 系（`SToolTip`・`SMsgBox`）
