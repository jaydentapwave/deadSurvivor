"""FP1 region dioramas. Reuse the project's cached FormFrame solids, metres, Y up."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'forest3d'))
from geometry import *

regions='mill bridge grove camp pass lake maple harbor'.split()
dest=root/'Assets/Game/03.Resources/Art/PixelRegions'

def box(x,y,z,w,h,d,c='62422e',k=6,a=0,batch=scene,yaw=0):
    shape('board',(x,y,z),(w,h,d),c,yaw,k,batch,a)

def bar(x,y,z,X,Y,Z,r,c,k=6,batch=scene):
    run=math.hypot(X-x,Z-z)
    box((x+X)/2,(y+Y)/2,(z+Z)/2,math.hypot(run,Y-y)+.014,r,r,c,k,math.atan2(Y-y,run),batch,math.atan2(z-Z,X-x))

def stone(x,y,z,w,h,d,c='888479',a=0):
    box(x,y,z,w,h,d,col(c,u(.84,1.12)),25,a)

def sprite(x,y,z,w,h,c,k,tilt=0):
    field.quad([(x-w/2,y,z),(x+w/2,y,z),(x+w/2+tilt,y+h,z),(x-w/2+tilt,y+h,z)],col(c) if isinstance(c,str) else c,k,(0,.7,-.7))

def pillar(x,z,H,ivy=True):
    for y,w,t in [(.13,1.03,.26),(.345,.82,.17),(H-.18,.84,.19),(H,.96,.17)]:
        stone(x,y,z,w,t,w)
    for j in range(4):
        step=(H-.65)/4
        shape('post',(x,.43+step*(j+.5),z),(.71,step-.013,.71),col('878579',u(.84,1.1)),j*.23,25)
    if ivy:vine(x,z-.46,H+.11,.47,False)

def vine(x,z,y,w,purple):
    for _ in range(15):
        xx=x+u(-w,w);L=u(.15,1.12)
        for j in range(int(L*10)):
            s=(L-j*.08)*.12+.04
            sprite(xx+u(-.055,.055),y-j*.088,z+u(-.08,.03),s*1.36,s*1.53,col(pick(['8b68bd','c599ee','a684f2'] if purple else ['61742b','738839','506327']),u(.71,1.2)),19)

def lantern(x,y,z,s=1):
    for t,w,h in [(0,.45,.1),(.12,.32,.13),(.25,.52,.08),(.79,.51,.067),(.9,.36,.17),(1.02,.105,.17)]:
        box(x,y+t*s,z,w*s,h*s,w*s,'382a22',26)
    box(x,y+.518*s,z,.334*s,.464*s,.334*s,'ffc45a',21)
    for side in [-1,1]:
        for d in [-1,1]:box(x+side*.183*s,y+.52*s,z+d*.18*s,.044*s,.51*s,.044*s,'35201a',26)
        box(x+side*.132*s,y+.916*s,z,.414*s,.06*s,.59*s,'4b453d',26,-side*.59)
    sprite(x,y-.53*s,z-.362*s,2.1*s,2.1*s,'ff9726',22)

def banner(x,z,h,c):
    box(x,h/2,z,.102,h,.102)
    box(x+.49,h-.12,z,1.4,.084,.091)
    shape('rock',(x,h+.14,z),(.19,.39,.19),'e3af64',tag=26)
    for i in range(12):
        xx=x+.12+i*.07
        sprite(xx,h-1.89+(.36-abs(i-5.5)*.069),z-.07,.074,1.408+abs(i-5.5)*.069,'dda659' if i in [0,11] else col(c,.86+.15*sin(i)),27)

def rope(x,X,y,z,dip):
    for j in range(12):
        def node(t):return (x+(X-x)*t,y-4*dip*t*(1-t),z)
        bar(*node(j/12),*node((j+1)/12),.064,'bc9662',26)

def crate(x,y,z,s):
    for i in range(6):box(x,y+s*(i+.5)/6,z,s,s*.156,s,'94663e')
    for m in [-1,1]:
        box(x+m*s*.44,y+s*.5,z-.504*s,s*.094,s,s*.069)
        box(x,y+s*(.5+m*.44),z-.51*s,s,.093*s,.081*s)
    box(x,y+.5*s,z-.527*s,1.25*s,.119*s,.08*s,'b08955',6,.785)

def ring(x,y,z,r,w,c,batch=scene,n=32,start=0,end=1,tag=26):
    for j in range(int(n*start),int(n*end)):
        a=(j+.5)*2*pi/n
        box(x+cos(a)*r,y+sin(a)*r,z,w,2*r*math.tan(pi/n)*.984,w*1.56,c,tag,a,batch)

def mill():
    global hub
    hub=(-5.94,4.97,9.78)
    shape('round',(0,0,0),(.55,.55,.48),'6a3820',tag=26,batch=rotor)
    shape('round',(0,0,-.28),(.295,.295,.14),'c18c47',tag=26,batch=rotor)
    for j in range(4):
        a=j*pi/2+.56
        def arm(x,y,z,l,w,c,k=6):
            box(x*cos(a)-y*sin(a),y*cos(a)+x*sin(a),z,l,w,.07,c,k,a,rotor)
        arm(1.48,0,0,3.04,.126,'603519')
        arm(2.0,.34,.046,1.927,.526,'edcd86',26)
        arm(2.0,.655,.026,2.02,.064,'70442b')
        for i in range(9):arm(1.02+.245*i,.33,-.023,.061,.731,'704226')
    for i in range(13):
        x=-13+2.12*i
        if -7<x<-3:continue
        box(x,.613,6.8,.19,1.39,.22,'865634',6,u(-.09,.09))
        for y in [.41,.99]:box(x+1.06,y,6.86,2.15,.152,.113,'997349',6,u(-.04,.04))
    for i in range(5):stone(-5.3,.072+.098*i,4.6+i*.468,3.4-i*.074,.17,.53)
    for i in range(2800):
        x=u(-16,16);z=u(4.9,9.82)
        if abs(x+5.4)<1.64:continue
        t=u(.38,1.03)
        sprite(x,.01,z,.145,t,col('d6a34c',u(.74,1.16)),10)
        sprite(x,t*.84,z,.067,u(.146,.25),col('f4c25a',u(.84,1.13)),19,.068)
    banner(8.55,6.52,3.71,'aa2b1f')

def terrace(lake):
    for j in range(-5,6):
        x=j*2.42
        if lake and abs(j)<1:continue
        stone(x,.34,6.83,.568,.8,.56)
        stone(x,.81,6.83,.713,.158,.74)
        if lake and abs(j)==4:lantern(x,.93,6.83,1.03)
        if not lake and abs(j)==3:lantern(x,.908,6.83,.79)
        if lake and j in (-2,-1):continue
        for i in range(3):stone(x+.61+i*.614,.17,6.88,.60,.37,.38)
        stone(x+1.21,.41,6.87,1.91,.111,.52)
    if not lake:
        banner(8.52,7.66,3.45,'325897')
        for x in [-10.8,-10,-9.56,10.84]:vine(x,4.6,5.75,.88,False)
    else:
        global hub
        hub=(8.46,4.65,10.07)
        ring(0,0,0,1.01,.051,'f2b343',rotor,48)
        for j in range(12):
            a=j*pi/6
            box(cos(a)*1.01,sin(a)*1.01,0,.19 if j%3==0 else .099,.041,.052,'fff5ac',29,a,rotor)
        for x in [10.8,-10.75]:
            pillar(x,6.58,4.16)
            vine(x,6,4.28,.86,True)

def shard(x,z,H,w,lean):
    # Six prismatic faces with an offset pyramidal termination.
    for i in range(6):
        a=i*pi/3
        def vertex(i,t):
            return (x+lean*t+cos(i*pi/3)*w,t*H,z+sin(i*pi/3)*w)
        tip=(x+lean*1.23+.042,1.29*H,z-.048)
        n=(cos(a+.52),.04,sin(a+.52))
        lo=vertex(i,0);ro=vertex(i+1,0)
        l=vertex(i,1);r=vertex(i+1,1)
        scene.quad([lo,ro,r,l],col('8844cb',u(.52,1.04)),28,n)
        scene.quad([l,r,tip,tip],col('c190ec',u(.61,1.01)),28,n)
        if i>2:bar(*l,*tip,.014,'d3aff8',29)

def ruins(cave):
    if not cave:
        for x in (-8.33,-4.29):
            pillar(x,7.51,1.93)
            for j in range(7):vine(x+u(-.35,.35),7.22,2.05,.24,False)
        for x in (4.6,8.5):
            stone(x,.42,7.53,1.33,.84,1.21)
            stone(x,.95,7.53,1.59,.24,1.36)
            stone(x,1.91,7.53,.86,1.78,.86)
            vine(x,7.01,2.91,.55,False)
        ring(6.55,2.81,7.53,1.95,.68,'756e58',scene,30,0,.192,25)
        ring(6.55,2.81,7.53,1.95,.68,'756e58',scene,30,.327,.5,25)
        for i in range(6):
            stone(-6.3,.105+i*.169,4.75+i*.45,3.42-.12*i,.245,.52)
        for x in [-9.4,-2.56,10.45]:
            pillar(x,7.5,u(1.45,3.39))
    else:
        for x,z in [(9.6,6.32),(5.43,8.3),(-9.9,7.9)]:pillar(x,z,u(2.13,3.94))
        for x in [-8.65,-5.74,7.8,10.84,-10.76]:
            for j in range(8):
                dx=u(-.61,.61)
                shard(x+dx,5.05+u(-.41,.61),u(.39,1.76),u(.085,.239),dx*.72)
            sprite(x,-1,4.22,4,4,'a11fff',22)
        for i in range(65):
            x=pick([-1,1])*u(3.5,12);z=pick([u(3.72,5.5),u(-7.21,-5.87)])
            s=u(.118,.416)
            shape('post',(x,s*.55,z),(.105*s,s,.111*s),'8dc7d8',tag=26)
            shape('rock',(x,s,z),(s,s*.481,s),'41d8ff',tag=28)
            sprite(x,0,z-.37*s,2*s,2*s,'18baff',22)

def camp():
    for j in range(82):
        x=j*.32-13
        if -8.4<x<3.72:continue
        z=8.9;H=u(1.35,1.96)
        shape('post',(x,H*.5,z),(.37,H,.37),col('7a4a34',u(.68,1.1)),j,5)
        shape('blade',(x,H+.176,z),(.33,.48,.33),'96744b',j,26)
    for x in [-9.54,-2.73,8.52]:
        z=5.9
        for j in [-1,1]:box(x+j*.193,.476,z,.117,1.01,.135,'523229',6,j*.37)
        for i in range(3):shape('post',(x,.83+i*.1,z),(.943-i*.17,.132,.943-i*.17),'342622',tag=26)
        for i in range(27):
            sprite(x+u(-.289,.289),1.05,z+u(-.22,.22),u(.096,.244),u(.25,.92),'ff7626',23,u(-.16,.16))
        sprite(x,-.126,z-.37,3.12,3.12,'ff6414',22)
    for x in [-10.6,2.8,9.74]:banner(x,6.98,u(3.43,4.31),'aa1820')
    for i in range(6):stone(-5.43,i*.091,4.67+i*.443,4.5,.176,.5,'8e6a56')
    crate(7.33,0,5.45,1.01);crate(8.4,0,5.14,.78)

def maple():
    for i in range(6):stone(-6.19,.077+i*.131,4.76+i*.444,3.15,.203,.47,'ab9885')
    for x in [-10.66,-8.21,-4.25,-1.86]:
        stone(x,.254,6.66,.68,.511,.68)
        box(x,.947,6.66,.266,1.017,.266,'af3521',26)
        for y in [.56,1.32,1.51]:box(x,y,6.66,.34,.118,.34,'347463',26)
        lantern(x,1.568,6.66,.76)
    for x in [-9.44,-3.05]:
        for y in [.75,1.216]:box(x,y,6.66,2.31,.108,.118,'ac3824',26)
        for j in range(9):box(x+(j-4)*.232,.98,6.66,.081,.4,.082,'af3925',26)
    for j in range(650):
        x=u(-12,12);z=u(-7.21,6.11)
        if abs(z)<3.25 and abs(x)<6 and j%9:continue
        box(x,.015,z,u(.036,.14),.014,.064,pick(['e98a26','d74a1c','a7321b']),26,yaw=x+z)

def harbor():
    for j in range(-5,6):
        x=j*2.5
        shape('trunk',(x,.52,6.83),(.43,1.39,.43),'643824',tag=5)
        for t in range(4):
            shape('post',(x,.618+t*.076,6.83),(.524,.065,.524),'ad8e68',tag=26)
        shape('rock',(x,1.221,6.83),(.51,.16,.55),'ccdef7',tag=26)
        rope(x,x+2.5,.856,6.83,.43)
        if j in [-3,0,3]:lantern(x,1.33,6.83,1.25)
    for x,z,s,y in [(-10,5,1.3,0),(-8.43,5.2,1.42,0),(-9,5.14,.89,1.41),(8.7,5.4,1.28,0),(7.52,5.45,.914,0)]:
        crate(x,y,z,s);box(x,y+s,z,s+.051,.064,s+.083,'ddeafc',26)
    for x in [-9.52,-6.7,5.73,8.56]:
        shape('trunk',(x,.23,-6.25),(.46,1.27,.46),'714324',tag=5)
        rope(x,x+2.84,.52,-6.25,.312)

def dress(index):
    cold=index in (4,5,7)
    for j in range(-10,11):
        for i in range(-18,18):
            # The rear edge meets the scenic flat just behind the 3D props.
            ground.quad([(i,0,j),(i+1,0,j),(i+1,0,j+1),(i,0,j+1)],(255,255,255),30+index)
    if index in [0,1,2,4,5,6]:
        for side in [-1,1]:
            if (index==0 and side<0) or (index in [1,2,6] and side>0) or index==4:continue
            x=side*(10.77 if index!=5 else 11.42)
            shape('trunk',(x,4.14,4.1),(1.47,9.81,1.71),'452f27',.62,5,lean=-.11*side)
            for j in range(9):
                shape('trunk',(x+cos(j)*.39,.48,4.1+sin(j)*.48),(.49,2.54,.59),'594230',j,5,lean=.79)
            for j in range(12):
                t=u(.2,2.7);y=u(4.4,6.9)
                bar(x,4.82,4.09,x-side*t,y,3.66,.154,'483628',5)
                for i in range(44):
                    c=pick(['ed6023','93312a','bc3013','e98827'] if index==6 else ['2b492d','4a612a','5e672a'] if not cold else ['18374b','172c3c','2f444b'])
                    sprite(x-side*t+u(-.8,.8),y+u(-.7,.74),u(2.6,4.04),u(.17,.44),u(.16,.43),col(c,u(.6,1.3)),19,u(-.26,.26))
    if index in (0,1,2,4,5,6):
        for j in range(190):
            x=u(-14,14);z=pick([u(-8.66,-6.09),u(4.61,7.4)])
            if z>0 and abs(x)<3.74:continue
            if z>0 and x<0 and index in (0,2,6) and x>-7.81:continue
            for i in range(6):
                c=pick(['886938','ba4a16','aa5424'] if index==6 else ['394922','688438','717c28'] if not cold else ['23364d','375157','254a3e'])
                sprite(x,.017,z+u(-.13,.12),u(.076,.188),u(.16,.734),col(c,u(.74,1.25)),19,u(-.65,.65))
    if index==0:
        for j in range(1100):
            x=u(-12,12);z=u(-8.7,-6.13)
            h=u(.24,.57)+.12*sin(x*2.1)
            sprite(x,h,z,.099,.284,col('dead51',u(.73,1.24)),19,.074)
            if j%13==0:sprite(x,h+.15,z,.148,.12,'f13416',11)
    if index==6:
        for j in range(700):
            x=u(-12,12);z=u(-8.29,-6.47)
            sprite(x,u(.01,.364),z,.23,.243,pick(['ad3712','fa6716','bd251c']),19,.149)
    if index in (1,5):
        # Glints on the distant water, at the plane of the scenic flat.
        for j in range(169):
            x=u(-4.9,4.66) if index==5 else u(-1.67,5.42)
            sprite(x,u(.79,1.76) if index==5 else u(1.18,1.86),10.32,u(.046,.233),.018,'b2e4ff',48)
    for i in range(172):
        x=u(-14,14);z=pick([u(-8,-6.45),u(4.75,7.64)])
        if index==7 and z>0 and abs(x)<7:continue
        if z>0 and (abs(x)<2.61 or (index in (0,2,3,6) and -8.4<x<-3.84)):continue
        a=u(.17,.83)
        shape('rock',(x,.062,z),(a,a*.706,a*.823),col('65635c',u(.58,1.37)),x,25)
        if index not in [3,4]:
            shape('rock',(x,a*.173,z),(a*.967,a*.561,a*.8),col('d3dcee' if index==7 else '645e25' if index==6 else '54632d',u(.67,1.18)),x,7)
    if index!=7:
        for i in range(3900):
            x=u(-14,14);z=pick([u(-8.95,-5.79),u(3.87,7.49)])
            if z>0 and (abs(x)<2.45 or (index in [0,2,3,6] and -8.3<x<-3.83)):continue
            h=u(.11,.52)*(.69 if z>0 else 1.12)
            if index in (1,4,5,6) and z>0:h*=.63
            c=['a48536','4e692e','57732b','81552c','315166','334c59','9a4322'][index]
            sprite(x,0,z,u(.09,.33),h,col(c,u(.61,1.36)),10,u(-.12,.12))
            if i%11==0:
                sprite(x,h*.74,z,.064,.061,pick(['ffbf52','f34526','ffeeb5'] if not cold else ['9186fc','d6d6f2']),11)
    for i in range([86,43,73,138,109,95,148,446][index]):
        x=u(-14,14);z=u(-5.83,8.64);y=u(.6,7.9)
        c=['ffde76','e1f7fc','beec5d','ff802e','63ddfc','b4b2ff','f24b15','ffffff'][index]
        s=u(.042,.097) if index==6 else u(.011,.046)
        sprite(x,y,z,s,.064,c,40+index,u(-.012,.012))

def write(index,key):
    global hub
    hub=(0,0,0)
    for g in [scene,rotor,ground,field,frame]:
        g.verts.clear();g.faces.clear()
    rng.seed(122700+index)
    [mill,lambda:terrace(False),lambda:ruins(False),camp,lambda:ruins(True),lambda:terrace(True),maple,harbor][index]()
    dress(index)
    # Fifth batch carries the distant silhouettes of the ground edge.
    for j in range(95):
        x=u(-16,16)
        shape('rock',(x,.024,9.98),(u(.17,1.42),u(.21,.48),.78),'565459',j,25,frame)
    with (dest/(key+'.bytes')).open('wb') as out:
        out.write(struct.pack('<3f',*hub))
        groups=scene,rotor,ground,field,frame
        for g in groups:
            out.write(struct.pack('<ii',g.count(),len(g.faces)//4));out.write(g.verts);out.write(g.faces)
        print(key,sum(len(g.faces)//12 for g in groups),flush=True)

if __name__=='__main__':
    for index,key in enumerate(regions):write(index,key)
