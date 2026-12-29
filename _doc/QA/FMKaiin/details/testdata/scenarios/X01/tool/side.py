# side.py a.pdf b.pdf ページ 出力.png [dpi]  左に 1.0.1、右に 1.1.0
import sys,fitz
A,B=fitz.open(sys.argv[1]),fitz.open(sys.argv[2]); n=int(sys.argv[3])-1; dpi=int(sys.argv[5]) if len(sys.argv)>5 else 80
d=fitz.open(); r=A[n].rect; p=d.new_page(width=r.width*2+20,height=r.height)
p.show_pdf_page(fitz.Rect(0,0,r.width,r.height),A,n); p.show_pdf_page(fitz.Rect(r.width+20,0,r.width*2+20,r.height),B,n)
p.get_pixmap(dpi=dpi).save(sys.argv[4])
