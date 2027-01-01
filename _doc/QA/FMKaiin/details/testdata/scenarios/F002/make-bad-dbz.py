# make-bad-dbz.py <ファイルのフォルダー> <正しい DB> <作業の根>
# データ復旧の誤りを試すための .dbz を作る。フォルダーには make-bad-db.ps1 の upper.db・notkaiin.db があること。
import os, sys, zipfile, random
if len(sys.argv) < 4 or not all(sys.argv[1:4]):
    print('NG 引数が空'); sys.exit(2)
d, good = sys.argv[1], sys.argv[2]
# 書き出してよいのは、作業の根（リポジトリの外）の中だけ
W = os.path.join(os.path.abspath(sys.argv[3]), '')
if not os.path.abspath(d).lower().startswith(W.lower()):
    print('NG 作業フォルダーの外'); sys.exit(2)
def z(name, entries):
    with zipfile.ZipFile(os.path.join(d, name), 'w', zipfile.ZIP_DEFLATED) as f:
        for arc, data in entries:
            f.writestr(arc, data)
    print('ok', name)
gb = open(good, 'rb').read()
z('good.dbz', [('Data.db', gb)])
z('upper.dbz', [('Data.db', open(os.path.join(d, 'upper.db'), 'rb').read())])
z('notkaiin.dbz', [('Data.db', open(os.path.join(d, 'notkaiin.db'), 'rb').read())])
z('nodb.dbz', [('readme.txt', b'G15 test')])
z('subdir.dbz', [('save/Data.db', gb)])
random.seed(15)
z('garbagedb.dbz', [('Data.db', bytes(random.randrange(256) for _ in range(200000)))])
z('halfdb.dbz', [('Data.db', gb[:len(gb) // 2])])
open(os.path.join(d, 'notzip.dbz'), 'wb').write(b'this is not a zip file\r\n' * 100)
open(os.path.join(d, 'empty.dbz'), 'wb').close()
full = open(os.path.join(d, 'good.dbz'), 'rb').read()
open(os.path.join(d, 'cut.dbz'), 'wb').write(full[:len(full) // 2])
print('ok others')
