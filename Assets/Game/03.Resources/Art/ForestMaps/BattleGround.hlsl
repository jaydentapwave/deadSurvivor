#ifndef FOREST_BATTLE_GROUND
#define FOREST_BATTLE_GROUND
// Metres on the FP1 plane. Deeper texels compensate for the shallow camera angle.
// Keep the actual surface under the combatants flat so the foot cards stay grounded.
float band(float distanceToLine, float halfWidth) {
    return 1.-smoothstep(halfWidth, halfWidth+.038, abs(distanceToLine));
}

float3 riverStones(float2 p, float3 soil, float fleck, float patch, out float3 glint) {
    float2 grid=p/float2(1.34,1.54)+.082*(patch-.5);
    float2 base=floor(grid), cell=frac(grid);
    float near1=10., near2=10., tint=0.;
    float2 delta=0.;
    [unroll] for(int j=-1;j<=1;j++){
        [unroll] for(int i=-1;i<=1;i++){
            float2 idx=float2(i,j);
            float seed=hash(base+idx);
            float2 diff=cell-idx-.15-.70*float2(seed,hash(base+idx+19.68));
            float dist=dot(diff,diff);
            if(dist<near1){
                near2=near1; near1=dist; delta=diff; tint=seed;
            }else near2=min(near2,dist);
        }
    }
    float depth=min((near2-near1)*.76,.732-sqrt(near1))+.059*(patch-.5)+.017*fleck;
    float wear=grain(p*.53);
    float inside=smoothstep(.018,.067,depth);
    float3 rock=lerp(float3(.317,.376,.364),float3(.544,.54,.469),tint);
    float3 cuts=ink(6.,p*float2(29.,-18.)+floor(tint*17.)*4.);
    rock=lerp(rock,cuts*float3(.89,1.02,1.08),.29);
    rock*=.934+.17*wear+.16*patch;
    float lip=band(depth-.083,.013);
    rock*=1.+lip*clamp(.71*delta.y-.42*delta.x,-.23,.3);
    float3 bed=lerp(float3(.207,.273,.257),float3(.249,.328,.159),smoothstep(.38,.63,wear));
    float3 surface=lerp(bed,rock,inside);
    // Exposed high spots between broken pools and short bands of reflected sky.
    float water=smoothstep(.52,.66,.54*grain(p*float2(.57,1.16))+.26*wear+.09*patch+
                              .29*smoothstep(1.9,4.1,abs(p.y))-.32*depth);
    float ripple=grain(p*float2(2.71,12.5)+float2(.14*sin(_Clock*2.1),0.));
    surface=lerp(surface,float3(.177,.323,.34)*(.76+.41*ripple),water*.94);
    float gleam=step(.74,ripple)*(.4+.6*step(.45,fleck));
    glint=water*(float3(.026,.066,.09)+gleam*float3(.127,.183,.216));
    glint+=lip*inside*saturate(delta.y-delta.x)*float3(.022,.035,.039);
    return lerp(surface,soil*.76,smoothstep(2.44,4.85,abs(p.y)+wear)*.47);
}

float3 campTrail(float2 p, float3 soil, float patch, float grit) {
    float z=p.y-.59*sin(.405*p.x+.26)-.21*sin(.73*p.x);
    float drift=grain(p*float2(.49,1.21));
    float rut=abs(z+.087*(patch-.5))-.97;
    float worn=band(rut,.085)*(.39+.61*drift);
    float ridge=band(rut-.156,.056)*(.21+.79*patch);
    float3 clay=lerp(soil*float3(.93,.78,.69),float3(.671,.456,.277),.19+.54*drift);
    clay*=1.-.26*worn+.137*ridge+.114*(grit-.5);
    float margin=smoothstep(1.62,4.37,abs(p.y)+.91*(drift-.48));
    float scatter=grain(p*float2(9.31,12.97));
    float3 litter=lerp(float3(.339,.175,.09),float3(.73,.397,.117),floor(4.*scatter)/3.);
    return lerp(clay,litter,margin*(.21+.58*patch));
}

float3 shrineCourt(float2 p, float grit, float patch, out float3 glint) {
    // Flagstones give way to hand-cut concentric courses at the centre.
    float2 v=p-float2(.61,0.);
    float r=length(v);
    float a=atan2(v.y,v.x+.00001);
    float2 rect=p/float2(1.66,1.17);
    rect.x+=.5*fmod(abs(floor(rect.y)),2.);
    float2 block=frac(rect);
    float2 edge=min(block,1.-block)*float2(1.66,1.17);
    float joint=min(edge.x,edge.y);
    float id=hash(floor(rect));
    float lip=block.y>.5?1.:-.48;
    if(r<3.41){
        float radius=(r-.71)/.9;
        float sectors=r<.71?1.:(r<1.61?10.:(r<2.51?16.:24.));
        float sector=(a/6.2831853+.5)*sectors+step(1.61,r)*.5;
        float tangent=abs(frac(sector+.5)-.5)*6.2831853*r/sectors;
        joint=r<.71?.71-r:min(abs(frac(radius+.5)-.5)*.9,tangent);
        id=hash(float2(floor(sector),floor(radius)));
        lip=frac(radius)>.5?1.:-.39;
    }
    joint+=.039*(grit-.5)+.028*(patch-.5);
    float3 slab=lerp(float3(.288,.325,.319),float3(.511,.518,.468),.22+.72*id);
    slab=lerp(slab,ink(6.,p*float2(31.,-21.)+id*57.)*float3(.86,.959,.973),.29);
    slab*=.89+.17*patch+.08*grit+.165*lip*band(joint-.064,.013);
    float3 moss=lerp(float3(.166,.193,.151),float3(.281,.333,.159),smoothstep(.4,.8,patch));
    slab=lerp(moss,slab,smoothstep(.009,.043,joint));
    // The same brass ring and split diamond as the altar. Gaps follow worn joints.
    float arc=abs(frac(a*8./6.2831853+.5)-.5)*.785398;
    float2 spoke=r*float2(cos(arc),sin(arc));
    float leaf=abs(spoke.x-1.54)*.38+spoke.y;
    float boss=abs(r-2.98)+2.76*arc;
    float brass=max(band(r-3.18,.021),band(r-2.78,.019));
    brass=max(brass,max(band(leaf-.313,.018),band(boss-.184,.024)));
    brass=max(brass,band(abs(v.x)+abs(v.y)-.46,.021));
    float erosion=smoothstep(.09,.36,grit+.36*patch-.27)*smoothstep(.003,.06,joint);
    slab=lerp(slab,float3(.716,.558,.306),.72*brass*erosion);
    float jade=max(band(boss,.089),band(abs(v.x)+abs(v.y),.246));
    glint=float3(.025,.126,.098)*jade;
    return lerp(slab,float3(.227,.509,.443),jade*.9);
}

float3 oreDeck(float2 p, float patch, float grit) {
    // Stagger the joints on the trestles. Bolt heads are part of the flush surface.
    float course=(p.y+4.16)/.712;
    float row=floor(course);
    float shift=step(.5,hash(float2(53.,row)))*2.76;
    float bay=(p.x+shift+.34)/5.52;
    float2 st=frac(float2(bay,course));
    float2 e=min(st,1.-st)*float2(5.52,.712);
    float id=hash(float2(floor(bay),row));
    float2 woodUV=float2(p.x*29.+floor(id*94.),st.y*14.+16.*floor(id*8.));
    float3 wood=ink(0.,woodUV);
    wood=lerp(wood*float3(.917,.997,1.046),float3(.504,.391,.263),.47);
    wood*=.826+.314*id+.09*(patch-.5);
    wood=lerp(wood,wood.bgr*float3(.86,.83,.72),.17+.26*grain(p*.63));
    float split=min(e.x,e.y)+.022*(grit-.5);
    float cut=smoothstep(.008,.048,split);
    wood*=.67+.33*cut+.098*band(st.y-.92,.015);
    float fastener=length(float2(e.x-.127,e.y-.177));
    wood=lerp(wood,float3(.183,.163,.136),band(fastener,.034));
    float strip=abs(frac((p.x+.34)/2.76+.5)-.5)*2.76;
    float metal=1.-smoothstep(.067,.095,strip);
    float3 strap=lerp(float3(.19,.212,.222),float3(.338,.268,.213),grit);
    strap+=.137*band(strip-.051,.007);
    strap+=.196*band(length(float2(strip,(st.y-.5)*.66)),.031);
    return lerp(wood,strap,metal*.76);
}

float3 travelSurface(float region, float2 p, float3 original, float fleck, float grit, float patch, out float3 highlight) {
    highlight=0.;
    float edge=abs(p.y);
    if(edge>5.45)return original;
    float3 surface;
    float fade=smoothstep(3.12,4.91,edge+.71*(patch-.5)+.33*(grit-.5));
    [branch] if(region==0.)surface=riverStones(p,original,fleck,patch,highlight);
    else if(region==1.)surface=campTrail(p,original,patch,grit);
    else if(region==2.){
        surface=shrineCourt(p,grit,patch,highlight);
        fade*=smoothstep(3.16,4.12,length(p-float2(.61,0.)));
    }else{
        surface=oreDeck(p,patch,grit);
        fade=smoothstep(3.93,4.22,edge);
    }
    highlight*=1.-fade;
    return lerp(surface,original,fade);
}
#endif
