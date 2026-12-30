from PIL import Image, ImageDraw, ImageFilter
import numpy as np,random, math
random.seed(30)
rng=np.random.default_rng(45)
W,H=2400,980
x,y=np.meshgrid(np.arange(W)/W,np.arange(H)/H)
def rgb(h):return tuple(bytes.fromhex(h))
def grad(z,positions,colors):
    return np.stack([np.interp(z,positions,c) for c in zip(*[rgb(k) for k in colors])],axis=-1)
sky=grad(y,[0,.23,.42,.58,.69,.83,1],['111925','273452','756182','db8684','ffbb89','344160','101723'])
radius=(((x-.618)*2.45)**2+(y-.467)**2)**.5
sky+=np.exp(-(radius/.32)**2)[:,:,None]*[78,44,11]
sky+=np.exp(-(radius/.16)**2)[:,:,None]*[32,28,14]
# feathered cloud streaks
for i in range(40):
    u,v=random.uniform(.03,.97),random.uniform(.18,.57)
    wid=random.randint(75,410)
    h=random.randint(2,11)
    a,b=int(u*W),int(v*H)
    xx,yy=np.meshgrid(np.arange(-wid,wid+1),np.arange(-h*3,h*3+1))
    if a<wid or a+wid>=W:continue
    mask=np.maximum(0,1-(xx/wid)**2)*np.exp(-((yy+np.sin(xx/wid*3)*h*.7)/h)**2)
    sky[b-3*h:b+3*h+1,a-wid:a+wid+1]+=mask[:,:,None]*[17,8,4]
sky[radius<.097]=[255,230,181]
def toimg(a):return Image.fromarray(np.clip(a,0,255).astype('uint8'))
im=toimg(sky)
d=ImageDraw.Draw(im,'RGBA')
for i in range(210):
    a,b=random.randrange(W),random.randrange(50,430)
    r=random.choice([.5,1,1,1.4,2])
    d.ellipse((a-r,b-r,a+r,b+r),fill=(255,238,212,random.randrange(60,210)))
for a,b,z in [(890,403,21),(939,377,13),(967,391,9),(843,384,10)]:
    d.line([(a-z,b-z*.38),(a-z*.3,b-z*.23),(a,b),(a+z*.36,b-z*.4),(a+z,b-z*.61)],width=max(2,int(z/6)),fill='#483c59',joint='curve')
def ridge(pts,noise):
    y=np.interp(np.arange(W),np.linspace(0,W,len(pts)),pts)*H
    for n in (12,26,63,119,270,570,1400):
        y+=np.interp(np.arange(W),np.linspace(0,W,n),rng.standard_normal(n))*(noise*(12/n)**.68)
    return y.astype(int)
def mount(pts,clr,noise,base,trees=0):
    ys=ridge(pts,noise)
    d.polygon([(0,base)]+list(enumerate(ys.tolist()))+[(W,base)],fill=clr)
    if trees:
        for a in range(0,W,3):
            if ys[a]>base:continue
            pine(a,ys[a]+6,random.uniform(.22,1)*trees,clr)
def pine(a,b,h,c):
    w=h*.16
    d.polygon([(a,b-h),(a-w*.15,b),(a+w*.15,b)],fill=c)
    for j in range(12):
        t=.08+j*.065
        q=b-h*(1-t)
        l=w*t*random.uniform(.65,1.25)
        d.polygon([(a,q-.08*h),(a-l,q+.09*h),(a-.36*l,q+.076*h),(a,q+.1*h),(a+l,q+.08*h)],fill=c)
level=655
mount([.44,.4,.49,.44,.54,.48,.56,.51,.555,.47,.52,.43,.39,.51,.43,.36],'#ae6d7c',14,level)
mount([.45,.38,.53,.51,.49,.55,.57,.62,.56,.6,.58,.5,.53,.42,.47,.42],'#795977',13,level)
mount([.38,.43,.39,.5,.56,.58,.64,.645,.59,.56,.49,.442,.35],'#4c4667',9,level,13)
mount([.31,.35,.48,.5,.59,.62,.655,.68,.63,.61,.53,.52,.4,.29],'#2a354f',6,level,24)
arr=np.array(im).astype(float)
for j in range(level,H):
    k=j-level
    off=rng.normal(0,4+k*.05)+rng.normal(0,1.5,W)
    mirror=arr[np.maximum(0,level-1-((k*.87+off).astype(int))),np.arange(W)]
    arr[j]=mirror*.67+np.array([29,28,40])+rng.normal(0,4)
    f=np.exp(-((np.arange(W)-W*.618)/(68+.39*k))**2)
    arr[j]+=f[:,None]*[105,55,22]
im=toimg(arr)
d=ImageDraw.Draw(im,'RGBA')
for i in range(1750):
    a=random.randrange(W);b=random.randint(level,H);l=random.randint(2,55)
    d.line((a,b,a+l,b),fill=(216,195,219,random.randrange(8,45)),width=random.choice([1,2]))
for i in range(150):
    b=random.randint(level,900);a=rng.normal(W*.618,28+(b-level)*.32)
    l=random.uniform(2,18+(b-level)*.14)
    d.line((a-l,b,a+l,b),fill=(255,210,140,random.randint(50,208)),width=random.randint(1,4))
mount([.38,.47,.61,.64,.69,.78,.95,1.1,1.1,.96,.85,.74,.61,.54,.45],'#182336',6,H,48)
mount([.57,.64,.74,.8,.91,.96,1.1,1.2,1.1,1.1,.89,.82,.74,.65,.55],'#101723',5,H,85)
for a,b,h in [(46,748,440),(142,805,389),(211,800,270),(291,834,250),(362,831,168),(454,864,162),(2150,819,264),(2020,856,159),(2280,748,317),(2372,755,439),(2215,766,221)]:
    pine(a,b,h,'#101723')
arr=np.asarray(im).astype(float)
arr+=rng.normal(0,2.3,(H,W,1))
f=np.minimum(np.clip((1-y)/.248,0,1),np.clip(y/.16,0,1))[:,:,None]
arr=arr*f+np.array([16,23,35])*(1-f)
toimg(arr).save('dusk.jpg',quality=94,subsampling=0)
toimg(arr).resize((900,368)).save('dusk.png')
ico=Image.new('RGBA',(256,256))
d=ImageDraw.Draw(ico)
d.rounded_rectangle((0,0,255,255),63,'#151f32')
d.ellipse((34,34,222,222),fill='#ffb482')
d.polygon([(25,143),(69,111),(143,165),(202,131),(233,142),(233,225),(22,225)],fill='#151f32')
d.polygon([(39,167),(69,143),(117,176),(193,163),(145,201),(97,205)],fill='#91abdc')
d.polygon([(106,76),(106,147),(164,111)],fill='#151f32')
ico.save('light.ico',sizes=[(i,i) for i in (16,24,32,48,64,128,256)])
