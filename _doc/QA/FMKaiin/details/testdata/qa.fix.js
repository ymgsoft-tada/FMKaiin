// FMKaiin の、直す作業の手順（ビルドの仕方と、検査の用意）。
// 共通の検査の道具（qa-common スキルの tools/winforms/fix-ws.js）が読み込む（qa.config.json の fix.steps）。
// ここに書ける名前と、受け取る道具箱（c）の約束は、その fix-ws.js の先頭。写すリポジトリなどの値は qa.config.json の fix。
// 版を比べる道具（tools/qa-versions.js）も、同じ手順を、版ごとに呼ぶ。そのときは、3 つめに版（version）が来る（約束は、共通の qa-versions.js の先頭）。
const fs = require('fs');
const path = require('path');

const PS = ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File'];
const slash = p => p.replace(/\\/g, '/');

module.exports = {
  /** ツリーの写しの FMKaiin を、Debug でビルドし直す */
  build(c, top) {
    const app = c.app(top);
    if (!c.msbuild) c.stop('MSBuild が見つかりません（環境変数 MSBUILD に MSBuild.exe の場所を指定してください）');
    return c.hidden('build', 2, c.msbuild, [path.join(app, 'FMKaiin/FMKaiin.csproj'), '-t:Rebuild', '-p:Configuration=Debug', '-p:Platform=AnyCPU',
      '-p:SolutionDir=' + slash(app) + '/', '-v:m', '-nologo', '-nr:false']);
  },

  /**
   * 検査用のビルド（Excel を開く処理を記録に替える。tools/make-qa-build.sh）と、検査用の DB（make-qa-db.ps1）を作る。
   * 版を比べるときは、検査用のビルドは版ごとに作り、DB は基準の版（version.base）でだけ作る（どの版にも、基準の版の DB を読ませるため）
   */
  setup(c, top, version) {
    const app = c.app(top);
    c.must('検査用のビルド', c.hidden('build', 2, c.shell, [slash(path.join(__dirname, 'tools/make-qa-build.sh')), slash(app)]));
    fs.rmSync(path.join(app, 'FMKaiin/bin/Debug-product'), { recursive: true, force: true });
    if (version && !version.base) return;
    for (const set of ['demo', 'boundary']) {
      c.must('DB（' + set + '）の作成', c.hidden('build', 2, c.ps32, [...PS, path.join(__dirname, 'make-qa-db.ps1'),
        '-Set', set, '-OutDir', c.db, '-Tree', app, '-ExpectedDir', path.join(c.db, 'expected')]));
    }
  }
};
