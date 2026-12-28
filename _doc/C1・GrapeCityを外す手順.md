# FMKaiin から C1 と GrapeCity を外す手順

FMKaiin から、ComponentOne(C1)と GrapeCity(InputMan・PlusPak)の部品を全部外すための手順書である。**上から順に、書いてあるとおりに進める。** 各手順の「確かめ」が通ってから、次の手順へ進む。順番を入れ替えると、ビルドが通らなくなる。

| 項目 | 内容 |
| --- | --- |
| 記載日 | 2026-12-16 |
| 状態 | 手順を書いただけ。作業はまだ行っていない |
| 調べた時点 | FMKaiin は `flexrep` ブランチ、`_Library` は `main` ブランチ。この文書の数(参照の数、登録の数、行番号など)は、この時点のもの |

Claude に作業させるときは、ファイルを消す所(手順 2・4・5)で、消す前に必ず確認を取ること。

## 手順 0. 準備

1. 作業中の変更をコミットする(FMKaiin と `_Library` の両方)。
2. comset を直した所が、scomset にも入っていることを確かめる。2 つは `Excel`・`Print`・`UI` などに同じソースを持っている。次のコマンド(Git Bash)で、違いが出るのは「Only in」の行だけであること。

   ```sh
   cd /d/client/ymg_net4.6/_Library/_All
   diff -rq -x bin -x obj -x Properties -x '*.csproj*' -x packages.config comset/comset scomset/scomset
   ```

   「Only in comset/comset」と出てよいのは、次の 19 行だけである(2026-12-16 に実行した結果)。
   - scomset に入れない部品: `GControlDB.cs`、`GControlDBRule.cs`、`GGridDB.cs`、`Gc○○Ex.cs` の 4 つ、`Yc○○Ex.cs` の 3 つ、`MsgBox.cs`、`MsgBox.Designer.cs`、`MsgBox.resx`、`ToolTip.cs`、`UI` の `XGrid○○.cs` の 4 つ
   - Visual Studio の作業用のフォルダー: `.vs`

   「differ」と出たファイルと、上に無い「Only in」のファイルは、中身をそろえてから進む。
3. scomset をビルドする(`_Library\_All\scomset\scomset.sln`)。

確かめ:

- scomset のビルドにエラーが無い。
- `_Library\_All\scomset\scomset\bin\Debug\scomset.dll` ができている。

## 手順 1. `bk` をビルドの対象から外す

`bk` フォルダーとファイルは、ここではまだ消さない(消すのは手順 5)。

1. `FMKaiin\FMKaiin\FMKaiin.csproj` から、`bk\` で始まる登録を全部外す。235 個ある(Compile 169、EmbeddedResource 66)。Visual Studio なら、ソリューション エクスプローラーで `bk` フォルダーを選び、「プロジェクトから除外」する。
2. FMKaiin をビルドする。1 回目に lc.exe が異常終了することがある(以前からある、GrapeCity のライセンスの誤判定)。そのときは、もう一度ビルドする。

確かめ:

- `FMKaiin.csproj` の中に `Include="bk\` が 1 つも無い。
- ビルドが通る。

ここまでをコミットする。

## 手順 2. comset を scomset に替える

1. `FMKaiin.csproj` から `<EmbeddedResource Include="Properties\licenses.licx" />` を消し、`FMKaiin\FMKaiin\Properties\licenses.licx` のファイルも消す。参照を替える前に、必ず先に行う(残っていると、次のビルドが失敗する見込み)。
2. `FMKaiin.csproj` の `ProjectReference` を書き換える。

   | | パス | GUID | 名前 |
   | --- | --- | --- | --- |
   | 今 | `..\..\..\_Library\_All\comset\comset\comset.csproj` | `{d17aeb80-16ea-461e-8707-22a309d4e71c}` | `comset` |
   | 後 | `..\..\..\_Library\_All\scomset\scomset\scomset.csproj` | `{C9E300CD-6D47-46CB-B2A1-493F939B2191}` | `scomset` |

3. `FMKaiin.sln` のプロジェクトを、comset から scomset に替える。8 行目のプロジェクトの行と、24 ～ 27 行の構成の行(GUID `{D17AEB80-…}`)が comset を指している。Visual Studio なら、ソリューションから comset を外し、scomset を「既存のプロジェクト」として足して、FMKaiin の参照を付け直す(このとき、2 は Visual Studio が行う)。
4. FMKaiin をビルドする。コードの書き換えは要らない(名前空間が同じため)。

確かめ:

- ビルドが通る。1 回目から通る(lc.exe は、もう動かない)。
- `FMKaiin\FMKaiin\bin\Debug` に `scomset.dll` ができる。

ここまでをコミットする。

## 手順 3. C1 と GrapeCity の参照と、設定を外す

1. `FMKaiin.csproj` から、次の参照を 23 個外す。
   - C1(19 個): `C1.C1Excel.4`、`C1.C1Pdf.4`、`C1.C1Report.4`、`C1.C1Zip.4`、`C1.Win.4`、`C1.Win.BarCode.4`、`C1.Win.Bitmap.4`、`C1.Win.C1Chart.4`、`C1.Win.C1Chart3D.4`、`C1.Win.C1Document.4`、`C1.Win.C1DX.4`、`C1.Win.C1InputPanel.4`、`C1.Win.C1Report.4`、`C1.Win.C1Ribbon.4`、`C1.Win.C1TrueDBGrid.4`、`C1.Win.FlexChart.4`、`C1.Win.FlexReport.4`、`C1.Win.FlexViewer.4`、`C1.Win.ImportServices.4`
   - GrapeCity(4 個): `GrapeCity.Framework.InputMan.v21`、`GrapeCity.Framework.PlusPak.v21`、`GrapeCity.Win.Editors.v60`、`GrapeCity.Win.PlusPak.v60`
2. `FMKaiin\FMKaiin\App.config` から、GrapeCity の和暦の設定を消す。**次の 2 つを、必ず一緒に消す**(片方だけ残すと、起動のときに例外になる見込み)。
   - `<configSections>` の中の `<section name="eras" type="GrapeCity.Win.Editors.ErasSectionHandler, GrapeCity.Win.Editors.v60, …"/>` の 1 行
   - その下の `<eras>` から `</eras>` まで(明治から令和までの 5 行を含む)
3. FMKaiin をビルドする。

確かめ:

- `FMKaiin.csproj` の中に、`<Reference Include="C1.` と `<Reference Include="GrapeCity.` が 1 つも無い。
- `App.config` の中に `eras` と `GrapeCity` の文字が無い。
- ビルドが通る。
- 次の PowerShell の結果に、`C1.` と `GrapeCity.` と `comset` で始まる名前が無い(`scomset` はある)。

  ```powershell
  [Reflection.Assembly]::ReflectionOnlyLoadFrom("D:\client\ymg_net4.6\Ishikai\FMKaiin\FMKaiin\bin\Debug\FMKaiin.exe").GetReferencedAssemblies() | ForEach-Object Name
  ```

ここまでをコミットする。

## 手順 4. 出力先の古いファイルを消して、動かして確かめる

`bin\Debug` には、前のビルドで写された古い DLL が残っている。ビルドでは消えない。残ったままだと、どこかで古い DLL を読んでいても気づけないので、消してから動かす。

1. `FMKaiin\FMKaiin\bin\Debug` から、次のものを消す(どれも Git には入っていない)。
   - `C1.` で始まるファイル(20 種類。`C1.C1Word.4` を含む)
   - `GrapeCity.` で始まるファイル(4 種類)
   - `comset.dll`、`comset.pdb`
   - `ja\` フォルダー(GrapeCity の日本語のリソース 4 つ)
2. 次のものは消さない: `Data.db`、`system\`、`backup\`、`x86\`、`x64\`、`arm64\`、`licenses\`、`scomset.dll`。
3. アプリを起動し、`FormMain2` のメニューから、全部の画面を一度ずつ開く。あわせて、次の操作を行う。
   - 帳票のプレビューと、PDF の保存
   - Excel の出力(6 つ)
   - 旧データ移行の取込
   - DB のバックアップと復元
4. アプリを開いたまま、32 ビットの PowerShell(`C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe`)で、次を実行する(Debug のビルドは 32 ビットのため)。

   ```powershell
   (Get-Process FMKaiin).Modules | Where-Object { $_.ModuleName -match '^(C1\.|GrapeCity\.|comset\.)' }
   ```

確かめ:

- 3 の操作が、どれも最後までできる。
- DLL が見つからないという例外(`FileNotFoundException`・`TypeLoadException`)が、画面にもエラーのログにも出ていない。
- 4 の結果に、何も表示されない。

うまくいかないときは、ここで止める。`bk` はまだ残っているので、古い画面のコードと見比べて原因を調べられる。

## 手順 5. `bk` フォルダーを消す

1. C1 の版と比べる必要がある作業(古い画面との見比べ、出力の比べ)が残っていないことを確かめる。残っているなら、先に済ませる。
2. `FMKaiin\FMKaiin\bk\` を、フォルダーごと消す。

   ```sh
   cd /d/client/ymg_net4.6/Ishikai/FMKaiin
   git rm -r FMKaiin/bk
   ```

   ファイルは 238 個あり、全部 Git に入っている。
3. FMKaiin をビルドする。

確かめ:

- `FMKaiin\FMKaiin\bk` が無い。
- ビルドが通る。

ここまでをコミットする。

## 手順 6. インストーラーを直す

Visual Studio(セットアップ プロジェクトの拡張が入っているもの)で、`AppSetup` を開いて行う。

1. 「検出された依存関係」を右クリックし、「依存関係の更新」を行う。
2. ファイル システム エディターで、アプリケーション フォルダーの中の `ja` フォルダーを消す。中の 4 つ(`GrapeCity.Win.PlusPak.v60.resources.dll`、`GrapeCity.Framework.PlusPak.v21.resources.dll`、`GrapeCity.Framework.InputMan.v21.resources.dll`、`GrapeCity.Win.Editors.v60.resources.dll`)は `..\FMKaiin\bin\Debug\ja\` を名指しで取り込んでいて、手順 4 でファイルを消したので、残っているとビルドがエラーになる。
3. 名指しで入れてある次の項目は、消さずに残す。
   - NPOI と SkiaSharp の DLL(16 個)
   - `x86`・`x64`・`arm64` フォルダーの `libSkiaSharp.dll`
   - `licenses\NPOI`(5 つ)と `licenses\SkiaSharp`(3 つ)
   - `system\excel` の .xlsx(11 本)
4. 版を上げる。`FMKaiin\FMKaiin\AppConst.cs` の版(今は 0.9.0)を先に直し、AppSetup のプロパティ「Version」を同じ値にする。ProductCode を変えるかと聞かれたら、「はい」と答える。
5. ここでは、まだインストーラーをビルドしない(署名の後の手順 7 でビルドする)。

確かめ:

- 「検出された依存関係」に、`C1.` と `GrapeCity.` で始まるものと `comset.dll` が無い。`scomset.dll` がある。
- `AppSetup\AppSetup.vdproj` の中に、`C1.`、`GrapeCity`、`comset.dll`(`scomset.dll` は除く)の文字が無い。

## 手順 7. 署名して、インストーラーをビルドする

1. `_Build\thirdparty-sign-list.txt` を直す。
   - 23 行の `FMKaiin\bin\Debug\ja` を消す(すぐ上の説明のコメントも)。
   - 27 行の `..\..\_Library\_All\comset\packages` を、`..\..\_Library\_All\scomset\packages` にする。
   - 30・31 行(GrapeCity の InputMan・PlusPak のフォルダー)と、35 行(ComponentOne のフォルダー)を消す(すぐ上の説明のコメントも)。
2. 署名の環境で、SignKit の `sign-thirdparty.ps1` を実行する。
3. 次の DLL に署名が付いたことを確かめる(2026-12-16 の時点で、署名が無かったもの)。

   ```powershell
   Get-ChildItem "D:\client\ymg_net4.6\_Library\DLL" -Recurse -Filter *.dll | Get-AuthenticodeSignature | Where-Object Status -ne 'Valid' | Select-Object Status, Path
   ```

   - `_Library\DLL\ICSharpCode.SharpZipLib.dll`
   - `_Library\DLL\NPOI\` の 8 個: `NPOI.Core`、`NPOI.OOXML`、`NPOI.OpenXml4Net`、`NPOI.OpenXmlFormats`、`Enums.NET`、`ExtendedNumerics.BigDecimal`、`MathNet.Numerics`、`ZString`

   署名が付かないものが残ったら、スクリプトがサブフォルダー(`NPOI`)まで走査していない見込み。一覧に `..\..\_Library\DLL\NPOI` を足して、もう一度実行する。
4. FMKaiin をビルドし直す(インストーラーは `bin\Debug` から DLL を取るため)。
5. インストーラーをビルドする。
   - 「同じ場所に 2 つのファイル」という警告が出たら、手順 6 の 3 の項目と同じ DLL が、依存としても拾われている。「検出された依存関係」の側を「除外」にして、もう一度ビルドする。
   - `x64`・`arm64` の `libSkiaSharp.dll` に、32 ビット向けのインストーラーに合わないという警告が出る見込み。警告なら、そのままでよい。エラーになるときは、この 2 つを外して `x86` だけにする。

確かめ:

- 3 のコマンドの結果に、上の 9 個が出ない。
- インストーラーのビルドにエラーが無い。

ここまでをコミットする。

## 手順 8. インストールして確かめる

C1 と GrapeCity の製品が入っていない PC で行う(入っている PC では、DLL が足りなくても動いてしまうことがある)。

1. 新しく入れて、インストール先を見る。
2. 起動して、手順 4 の 3 と同じ操作を行う。
3. 前の版(0.9.0)が入っている PC に、上書きで入れる。

確かめ:

- インストール先に、`C1.` と `GrapeCity.` で始まるファイル、`comset.dll`、`ja\` が無い。
- インストール先に、`scomset.dll`、NPOI の DLL、`x86\libSkiaSharp.dll`、`licenses\NPOI`、`licenses\SkiaSharp`、`system\excel\` の .xlsx(11 本)がある。
- インストール先の `FMKaiin.exe.config` に、`eras` が無い。`assemblyBinding` の中に、`System.Memory`、`System.Buffers`、`System.Numerics.Vectors`、`System.Runtime.CompilerServices.Unsafe` の `bindingRedirect` がある。
- 2 の操作が、どれも最後までできる。
- 3 の後、インストール先から古い C1・GrapeCity の DLL と `comset.dll` が消えている。

## 手順 9. 文書とテストを直す

`bk` のクラス、comset、C1、GrapeCity を前提に書いている所を直す。仕様書の直し方は、これまでと同じ(訂正の注と、「記載日」への追記)。

| 場所 | ファイルの数 | 直すこと |
| --- | --- | --- |
| `_doc\spec\` | 2 | `コントロール・フォーム仕様.md`(3.1 の「既存の FormMain などは変更も削除もしていない」など) |
| `Test\scenarios\`、`Test\cases\` | 6 | 説明に `bk` のクラスや C1 を挙げている所 |
| `Test\c1trace\`、`Test\baseline\C1\`、`Test\reptest\` | 4 | C1 の帳票と比べるための道具と記録。C1 が無いと動かせないものは、残すかどうかを決める |

最後に、この文書の表の「状態」を「済み」にして、行った日を書く。

確かめ(全体の終わり):

- `FMKaiin\FMKaiin\bk\` が無く、アプリが問題なく動く。
- FMKaiin の参照に C1 と GrapeCity が無く、アプリが問題なく動く。

---

ここから下は、手順ではない。困ったときと、手順の理由を知りたいときに読む。

## 参考 1. 戻し方

- 手順ごとにコミットしてあれば、その手順のコミットを取り消すだけで戻せる。
- 手順 4 で消す `bin\Debug` の DLL は、Git に入っていない。戻すときは、参照を戻してビルドし直せば、また写される。
- 手順 5 の `bk` は Git に入っているので、コミットを取り消せば戻る。

## 参考 2. FMKaiin の外で、やってはいけないこと

- `_Library\_All\comset` と、`_Library\DLL` の C1 の DLL は消さない。NAS などが、まだ comset と C1 を使っている。
- 開発用の PC から、C1 と GrapeCity の製品をアンインストールしない(同じ理由)。
- comset と scomset は、`Excel`・`Print`・`UI` などに同じソースを持っている。NAS などが comset を使い続ける間は、片方だけ直すと、ずれる。直すときは両方に入れる。

## 参考 3. この順番にした理由

- **`bk` をビルドから外すのが最初(手順 1)。** `bk` の中のコードは、C1・GrapeCity と、comset にしか無い部品(Gc 系・Yc 系のコントロール、`GGridDB`、`XGrid○○`、`MsgBox`、`ToolTip`)を使っている。`bk` がビルドの対象に入ったまま、参照を外したり scomset に替えたりすると、ビルドが通らない。
- **`bk` フォルダーを消すのは、動作を確かめた後(手順 5)。** それまでファイルを残しておけば、うまく動かないときに古い画面のコードと見比べられる。
- **`licenses.licx` は、scomset に替える前に外す(手順 2 の 1)。** 中身は 21 行とも、C1・GrapeCity・comset の Gc 系のコントロールである。scomset に替えた後に残っていると、lc.exe が comset の型を見つけられず、ビルドが失敗する見込み。`bk` の外のコードは、ライセンスの要る部品を使っていない。
- **`App.config` の `eras`。** GrapeCity の和暦の入力のための設定で、`bk` の外のコードと scomset に、これを読むコードは無い。宣言(`<section>`)だけを消して `<eras>` を残すと、起動して最初に設定を読むときに例外になる見込み(試してはいない)。
- **インストーラーの依存は、Visual Studio に更新させる(手順 6 の 1)。** C1・GrapeCity・`comset.dll` は、Visual Studio が自動で拾った「検出された依存関係」の項目(27 個)なので、手で書き換えるより確実である。
- **版を上げる(手順 6 の 4)。** インストーラーの「前の版を消す」設定(RemovePreviousVersions)は有効なので、版を上げれば、利用者の PC に残っている古い DLL も消える。`AppConst.cs` と AppSetup の版が合っているかは、インストーラーのビルドの前に `_Build\Check-SetupVersion.ps1` が確かめる。

## 参考 4. 手順を書く前に調べたこと(2026-12-16)

プロジェクトは変えずに、試しのビルド(付録 A)で、コンパイルだけを確かめた。

| 試したこと | 結果 |
| --- | --- |
| `bk` の登録を外す | エラー無し |
| さらに、C1 と GrapeCity の参照と `licenses.licx` を外す | エラー無し。できた exe は、C1 も GrapeCity も参照していない |
| さらに、comset の代わりに scomset を参照する | エラーは 1 件だけ。作業中の `AppReportMargin.cs` が使う `RepMarginSetting` が、試しに使った `scomset.dll`(少し古いビルド)に無かったため。scomset のソースにはあるので、ビルドし直せば消える見込み |

ほかに確かめたこと:

- `bk` の外のコードは、`bk` の中のクラスを使っていない(上の 1 つ目の試し)。
- `bk` の外のコード・リソース(.resx)・設定に、アセンブリの名前としての「comset」は無い。残っているのは `Properties\licenses.licx` と `AppSetup.vdproj` だけ。
- scomset は、SkiaSharp の本体(`x86`・`x64`・`arm64` の `libSkiaSharp.dll`)と `licenses\SkiaSharp` を出力先へ写す設定を、comset と同じく持っている。
- comset と scomset の `Excel`・`Print`・`UI`・直下のファイルは、scomset に無いものを除いて、中身が同じだった。
- 元の `App.config` には binding redirect が無い。`FMKaiin.exe.config` の binding redirect は、ビルドのときに自動で作られる。

確かめていないこと:

- 実行しての動作。
- インストーラーのビルド(調べた PC には、Visual Studio のセットアップ プロジェクトの拡張が無い)。
- 署名のスクリプトが、`_Library\DLL` のサブフォルダーまで走査するか。

関係する文書:

- Excel の置き換え: `_Library\_All\doc\excel\`(`00_目次.md`、`04_ラッパーの設計案.md` の 8.6)
- 帳票の置き換え: `_Library\_All\doc\Print\`

## 付録 A. 試しのビルドのやり方

プロジェクトを変えずに、「`bk` を消し、C1 と GrapeCity を外し、scomset を参照したら、コンパイルできるか」を確かめる方法。MSBuild に外から設定のファイルを渡し、出力は一時フォルダーに出す。手順を始める前に見通しを立てるときに使える。手順の一部ではない。

次の中身のファイルを、リポジトリの外の一時フォルダーに `scomset.targets` という名前で作る。

```xml
<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <ItemGroup>
    <Compile Remove="bk\**" />
    <EmbeddedResource Remove="bk\**" />
    <None Remove="bk\**" />
    <EmbeddedResource Remove="Properties\licenses.licx" />
    <ProjectReference Remove="..\..\..\_Library\_All\comset\comset\comset.csproj" />
    <Reference Include="scomset">
      <HintPath>D:\client\ymg_net4.6\_Library\_All\scomset\scomset\bin\Debug\scomset.dll</HintPath>
    </Reference>
  </ItemGroup>
  <Target Name="DropVendorRefs" BeforeTargets="ResolveAssemblyReferences">
    <ItemGroup>
      <Reference Remove="@(Reference)" Condition="$([System.String]::Copy('%(Identity)').StartsWith('C1.')) Or $([System.String]::Copy('%(Identity)').StartsWith('GrapeCity.'))" />
    </ItemGroup>
  </Target>
</Project>
```

先に scomset をビルドしてから、`FMKaiin\FMKaiin` のフォルダーで、次を実行する(`<一時フォルダー>` は、上のファイルを置いたフォルダー)。

```powershell
& "C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe" FMKaiin.csproj -nologo -v:minimal -t:Compile -p:Configuration=Debug -p:BuildProjectReferences=false "-p:CustomAfterMicrosoftCommonTargets=<一時フォルダー>\scomset.targets" "-p:IntermediateOutputPath=<一時フォルダー>\obj\"
```

- エラーが出なければ、`<一時フォルダー>\obj\FMKaiin.exe` ができる。
- 確かめられるのはコンパイルだけで、実行しての動作は確かめられない。
- `App.config` の `eras` は、この試しでは外れない(コンパイルには関係しないため)。
