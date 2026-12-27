"""Draws the virile gene's icon (needs Pillow): a drop that keeps refilling. Usage: python make_virile_icon.py <out folder>"""
import math
import sys
from PIL import Image, ImageDraw

N=1024; C=N/2
OUT=(38,34,32,255)
def drop(cx,cy,r,top):
    a=math.acos(r/(cy-top)); p=[(cx,top)]
    s=-math.pi/2+a; e=math.pi*1.5-a
    p+=[(cx+r*math.cos(s+(e-s)*i/80),cy+r*math.sin(s+(e-s)*i/80)) for i in range(81)]
    return p
def ring(d,r,w,col,grow=0):
    for a0 in(-60,120):
        a1=a0+128
        d.arc([C-r-w/2-grow,C-r-w/2-grow,C+r+w/2+grow,C+r+w/2+grow],a0-(grow/7),a1,fill=col,width=int(w+2*grow))
        t=math.radians(a1); h=78+grow*1.7
        x,y=C+r*math.cos(t),C+r*math.sin(t); u=(-math.sin(t),math.cos(t)); n=(math.cos(t),math.sin(t))
        b=grow*.8
        d.polygon([(x-u[0]*b+n[0]*h,y-u[1]*b+n[1]*h),(x-u[0]*b-n[0]*h,y-u[1]*b-n[1]*h),(x+u[0]*(120+grow*1.6),y+u[1]*(120+grow*1.6))],fill=col)
def icon(level):
    im=Image.new('RGBA',(N,N),(0,0,0,0)); d=ImageDraw.Draw(im)
    ring(d,390,58,OUT,24); ring(d,390,58,(104,196,190,255))
    d.polygon(drop(C,575,205,205),fill=OUT)
    inner=drop(C,575,177,258); d.polygon(inner,fill=(96,98,100,255))
    m=Image.new('L',(N,N),0); ImageDraw.Draw(m).polygon(inner,fill=255)
    y=752-(752-258)*level; f=Image.new('RGBA',(N,N),(0,0,0,0)); fd=ImageDraw.Draw(f)
    fd.polygon([(x,y+16*math.sin(x/58)) for x in range(0,N+1,8)]+[(N,N),(0,N)],fill=(243,240,226,255))
    im.paste(f,(0,0),Image.composite(m,Image.new('L',(N,N),0),f.getchannel('A')))
    d.arc([C-125,450,C+125,700],115,170,fill=(255,255,255,255) if level<.4 else (205,200,184,255),width=26)
    return im.resize((128,128),Image.LANCZOS)
icon(.62).save(sys.argv[1] + "/Virile.png")
