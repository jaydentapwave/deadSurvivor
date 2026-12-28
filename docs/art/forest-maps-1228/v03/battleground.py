"""Small-scale edge geometry for the FP1 battle plane. Keep combat at y=0."""
from math import cos, sin, pi
from random import Random
from geometry import shape, col, field

def dress_road(name, h, box):
    # Do not move the original forest when changing how many leaves we draw.
    rng = Random({'Brook':512, 'Camp':853, 'Shrine':1017, 'Mine':2117}[name])
    u, pick = rng.uniform, rng.choice

    def pebble(x,z,w,tint,ratio=.48):
        shape('rock',(x,h(x,z)+.007,z),(w,w*ratio,w*u(.58,1.02)),
              col(tint,u(.82,1.15)),u(0,2*pi),22,lean=u(-.14,.14))

    def blades(x,z,size,tints):
        for i in range(7):
            xx=x+u(-.12,.12); zz=z+u(-.14,.14)
            w=u(.04,.12); y=h(xx,zz)-.018
            dx=u(-.12,.12); dy=u(.45,1.11)*size
            field.quad([(xx-w,y,zz),(xx+w,y,zz),(xx+w+dx,y+dy,zz),(xx-w+dx,y+dy,zz)],
                       col(pick(tints),u(.79,1.15)),10,(0,.74,-.64))

    def maple(x,z,r):
        # Five lobes folded along the veins. Largest leaves collect by the verge.
        a=u(-pi,pi); ca=cos(a); sa=sin(a)
        c=pick(['ce531b','ba3419','e69b28','da7f23','c68728','a52e1f','edb642'])
        y=h(x,z)+u(.013,.041)
        def tip(t,l,dy):
            i,j=cos(t)*r*l,sin(t)*r*l
            return (x+ca*i-sa*j,y+dy*r,z+sa*i+ca*j)
        for index in (-2,-1,0,1,2):
            t=index*.931
            points=[(x,y,z),tip(t-.51,.34,.09),
                    tip(t,1.29-.239*abs(index),u(.08,.36)),tip(t+.51,.37,.09)]
            field.quad(points,col(c,u(.77,1.19)),20,(0,.91,-.26))
        field.quad([(x,y,z),tip(3.03,.61,.1),tip(3.24,.65,.14),
                    tip(3.4,.12,.02)],col('a86425'),20,(0,1,0))

    if name=='Camp':
        for s in (-1,1):
            for i in range(34):
                x=u(-11,11)
                z=s*u(3.02,4.48)+.21*sin(x*1.8)
                for _ in range(rng.randrange(6,18)):
                    maple(x+u(-.87,.87),z+u(-.66,.66),u(.057,.162))
                if i%3==1:blades(x,z,u(.11,.25),['a89a39','c67924','987c28'])
            for i in range(52):
                maple(u(-11,11),s*u(.25,3.06),u(.051,.13))
        for i in range(64):
            x=u(-11,11);z=pick([-1,1])*u(2.36,4.1)
            pebble(x,z,u(.049,.24),pick(['927856','a48461','754e34']),.34)
        # Split logs sunk into the shoulders with short cut stakes.
        for x,z,L in [(-7.83,3.99,2.42),(6.91,4.11,2.29),(-3.31,-4.15,1.97),(6.27,-4.04,3.58)]:
            box(x,.051,z,L,.184,.213,'744225',0,6,.061)
            for dx in (-.39,.39):
                xx=x+dx*L
                shape('post',(xx,.12,z-.11),(.16,.31,.173),'693f28',tag=5)
                shape('post',(xx,.281,z-.11),(.141,.021,.167),'c6864b',tag=13)

    if name=='Brook':
        for s in (-1,1):
            for j in range(29):
                x=u(-11,11);z=s*(u(3.19,4.37)+.23*sin(x))
                for _ in range(7):
                    pebble(x+u(-.72,.72),z+u(-.41,.41),u(.068,.44),
                           pick(['779084','415354','87826a','666858','48504e']),.41)
                if j%2:blades(x,z,u(.14,.42),['497548','77a343','63824a'])
            for j in range(15):
                x=u(-10,10);z=s*u(3.34,4.03)
                shape('rock',(x,.058,z),(.57,.087,.41),'476333',tag=7)
                for k in range(4):
                    angle=k*pi/2
                    shape('rock',(x+.061*cos(angle),.13,z+.061*sin(angle)),
                          (.112,.09,.094),'b7d4c2',angle,11)
                shape('rock',(x,.17,z),.078,'d1b035',tag=11)
            for j in range(49):
                pebble(u(-10,10),s*u(2.12,3.46),u(.033,.18),'6c7c6d',.26)

    if name=='Shrine':
        # Broken coping stones bracket the court. Leave a gap at the stairs.
        for s in (-1,1):
            for i in range(-11,12):
                x=i*.97;z=s*3.87
                if (s>0 and .33<x<5.88) or rng.random()<.26:continue
                box(x,.006,z,u(.81,.969),u(.117,.212),.552,
                    pick(['807a64','726d5c','78705f']),u(-.048,.048),1,u(-.06,.06))
                if i%3==1:
                    box(x,.124,z,.188,.043,.188,'ad8a49',0,26,pi*.25)
                for j in range(rng.randint(1,5)):
                    shape('rock',(x+u(-.46,.46),.079,z+u(-.23,.23)),
                          (u(.13,.47),.109,u(.14,.32)),pick(['50612d','697134','596534']),tag=7)
                if i%2:blades(x+.41,z,.19,['677334','7f8c40','47612f'])
        for i in range(106):
            x=u(-10,10);z=pick([-1,1])*u(2.72,4.22)
            if (x-.61)**2+z*z<11.52:continue
            pebble(x,z,u(.053,.191),'757966',.31)

    if name=='Mine':
        # Low sleepers with paired dogs. The uninterrupted central boards take the actors.
        for s in (-1,1):
            z=s*4.043
            for i in range(-4,5):
                x=i*2.76-.34
                if s>0 and abs(x-3.6)<1.37:continue
                box(x,.044,z,2.742,.147,.333,'6c432b',k=6)
                for t in (-1,1):
                    xx=x+1.23*t
                    box(xx,.085,z,.163,.128,.384,'444142',k=24)
                    shape('post',(xx,.168,z),(.089,.065,.089),'a57849',tag=26)
            for j in range(29):
                x=u(-11,11)
                if s>0 and abs(x-3.6)<1.54:continue
                for k in range(6):
                    xx=x+u(-.48,.48);zz=z+u(-.58,.29)
                    pebble(xx,zz,u(.096,.412),pick(['554e4c','483f3b','71625a','57575a']),.69)
                    if k==2:
                        shape('blade',(xx,.128,zz),(.081,.19,.096),
                              pick(['648884','9c6747','687e83']),tag=24,lean=u(-.65,.65))
        for i in range(50):
            box(u(-11,11),.026,pick([-1,1])*u(2.97,3.98),
                u(.063,.34),.026,.05,'956440',0,6,u(-.91,.91))
