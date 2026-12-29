import sys,zipfile,re
import xml.etree.ElementTree as E
N='{http://schemas.openxmlformats.org/spreadsheetml/2006/main}'
def rd(p):
    z=zipfile.ZipFile(p); ss=[]
    if 'xl/sharedStrings.xml' in z.namelist():
        for si in E.fromstring(z.read('xl/sharedStrings.xml')).findall(N+'si'):
            for ph in si.findall(N+'rPh'): si.remove(ph)
            ss.append(''.join(t.text or '' for t in si.iter(N+'t')))
    wb=E.fromstring(z.read('xl/workbook.xml')); rel={r.get('Id'):r.get('Target') for r in E.fromstring(z.read('xl/_rels/workbook.xml.rels'))}
    out={}
    for s in wb.iter(N+'sheet'):
        t=rel[s.get('{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id')]
        t=t.lstrip('/'); t=t if t.startswith('xl/') else 'xl/'+t
        root=E.fromstring(z.read(t)); cells={}
        for c in root.iter(N+'c'):
            v=c.find(N+'v'); f=c.find(N+'f'); i=c.find(N+'is'); x=None
            if i is not None: x=''.join(q.text or '' for q in i.iter(N+'t'))
            elif v is not None: x=ss[int(v.text)] if c.get('t')=='s' else v.text
            if x is not None or f is not None: cells[c.get('r')]=(x,None if f is None else (f.text or '')+(' '+str(f.attrib) if f.attrib else ''))
        hid=[r.get('r') for r in root.iter(N+'row') if r.get('hidden') in('1','true')]
        out[s.get('name')]=(cells,hid,root,s.get('state'))
    dn=[(d.get('name'),d.get('localSheetId'),d.text) for d in wb.iter(N+'definedName')]
    return out,dn,z,wb
if __name__=='__main__':
    o,dn,z,wb=rd(sys.argv[1]); print(dn)
    print([n for n in z.namelist()])
    for k,(c,h,root,st) in o.items():
        print('=====',k,st,'hidden',h)
        for e in root:
            if e.tag[len(N):] not in('sheetData','cols','mergeCells','conditionalFormatting'): print('  ',E.tostring(e,encoding='unicode')[:600])
        for a,(x,f) in c.items(): print(a,repr(x),('='+f) if f else '')
