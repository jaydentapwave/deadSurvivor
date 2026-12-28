#ifndef FOREST_LIGHT_CANOPY_INCLUDED
#define FOREST_LIGHT_CANOPY_INCLUDED
// Parallel sunlight. The same footprint lights the sprites, leaves, and the road.
float2 sunPlane(float3 p){return p.xz+float2(1.06,.386)*p.y;}
float glade(float3 p){
 float2 s=sunPlane(p)-float2(1.63,3.76);
 return exp(-dot(s*s,float2(.074,.035)));
}
float dapple(float3 p){
 float2 q=floor(sunPlane(p)*31.)/31.;
 float low=sin(q.x*2.34+.61*q.y)*cos(q.y*3.41-1.76*q.x);
 float high=sin(q.y*7.43+q.x*5.81)*cos(q.x*4.6-q.y*3.91);
 return smoothstep(-.41,.55,low+.44*high+.129*sin(dot(q,float2(23.,6.))));
}
// Approximate transmittance by the closest point along the visible ray, bounded by its first surface.
float scatterBand(float2 origin,float2 dir,float2 ctr,float width,float radius){
 float2 delta=(origin-ctr)/float2(width,radius);
 float2 slope=dir/float2(width,radius);
 float len2=max(.0001,dot(slope,slope));
 float t=-dot(delta,slope)/len2;
 float2 at=delta+slope*t;
 return exp2(-1.44*dot(at,at))*smoothstep(-1.2,1.3,(1.-t)*sqrt(len2))*saturate(t*4.);
}
float3 airLight(float3 camera,float3 p,float seconds){
 float2 o=sunPlane(camera),dir=sunPlane(p)-o;
 float2 b=float2(1.41,4.28)+float2(.129*sin(seconds*.523599),0.);
 float haze=.097*scatterBand(o,dir,b,2.95,3.4);
 float rays=.237*scatterBand(o,dir,b,.69,2.7)
           +.121*scatterBand(o,dir,b+float2(-1.37,.45),.224,1.55)
           +.145*scatterBand(o,dir,b+float2(1.23,-.17),.391,1.36)
           +.088*scatterBand(o,dir,b+float2(.76,-.7),.126,.92);
 return float3(.77,.871,1.)*haze+float3(1.,.866,.611)*rays;
}
#endif
