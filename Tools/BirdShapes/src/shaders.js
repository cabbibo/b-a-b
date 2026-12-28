// One vertex shader for every bird. A wing is a flat drawing (a = out along the span, b = back along
// the chord) that gets bent through the wingbeat; bodies are lofts; trains hang from a little rope.
// Nothing here is WebGL-only: it is written so it can be moved to Cg almost line for line.
const VS = `#version 300 es
precision highp float; precision highp int;
layout(location=0) in vec4 aA;   // kind, side, v (along), u (across)
layout(location=1) in vec4 aB;   // depends on kind, see below
layout(location=2) in vec4 aC;
layout(location=3) in vec4 aD;   // uv, material, seed
layout(location=4) in vec4 aE;   // tint
layout(location=5) in vec4 i0;   // position, scale
layout(location=6) in vec4 i1;   // rotation
layout(location=7) in vec4 i2;   // wingbeat phase, how hard it is flapping, fold, turn
layout(location=8) in vec4 i3;   // tail spread, seed, rope row, heave
uniform mat4 uVP; uniform vec3 uEye; uniform float uT, uSpan, uGhost, uRopeN, uRopeL;
uniform vec4 uL, uOpen, uFoldA, uF0, uF1, uF2, uF3, uF4, uTail;
uniform vec4 uM0[8], uM1[8]; uniform vec3 uPal[8]; uniform float uPalOn;
uniform highp sampler2D uRope;
out vec2 vUv; out vec3 vP, vN, vT; out vec4 vC; flat out vec4 vM0, vM1; out float vV;
const float PI=3.14159265;

// The wingbeat. x: where the shoulder is, 1 at the top and -1 at the bottom.
// y: how hard the downstroke is pushing. z: how far into the upstroke's tuck.
vec3 stroke(float ph){
  ph=fract(ph); float df=uF0.z;
  if(ph<df){ float k=ph/df; float l=sin(PI*pow(k,.85)); return vec3(cos(PI*k), l*l, 0.); }
  float k=(ph-df)/(1.-df); float w=sin(PI*pow(k,.72)); return vec3(-cos(PI*k), 0., w*w);
}
float bendAt(float q,float lagc,float ph,float amp){
  vec3 s=stroke(ph-uF0.w*max(q,0.)-lagc);
  float glide=uF3.x+uF3.y*q*abs(q);
  float beat=mix(uF0.y,uF0.x,.5+.5*s.x);
  float o=smoothstep(.25,1.,q);
  return mix(glide,beat,amp) + amp*(uF1.z*s.y*q*q - uF1.y*s.z*o);
}
vec3 rotX(vec3 p,float a){ float c=cos(a),s=sin(a); return vec3(p.x,p.y*c-p.z*s,p.y*s+p.z*c); }
void wingField(vec2 ab,float h,float ph,float amp,float turn,float side,out vec3 P,out vec3 N,out vec3 T,out vec3 C){
  float lagc=uF1.x*ab.y/uSpan, q=ab.x/uSpan;
  vec3 s=stroke(ph-uF0.w*max(q,0.)-lagc);
  ab.y+=uF2.z*s.x*max(q,0.)*uSpan*amp;
  vec2 p=vec2(0.); float dq=ab.x/5.;
  for(int i=0;i<5;i++){ float an=bendAt((float(i)+.5)*dq/uSpan,lagc,ph,amp); p+=dq*vec2(cos(an),sin(an)); }
  float an=bendAt(q,lagc,ph,amp);
  T=vec3(cos(an),sin(an),0.); vec3 Nw=vec3(-sin(an),cos(an),0.);
  float tq=clamp(q,0.,1.3);
  float tw=uF2.w + amp*(-uF2.x*s.y+uF2.y*s.z)*(.25+.75*tq) - turn*side*.22*tq;
  C=vec3(0.,0.,-1.)*cos(tw)-Nw*sin(tw); N=Nw*cos(tw)+vec3(0.,0.,-1.)*sin(tw);
  float ch=ab.y/uSpan; h-=uF4.z*ch*ch*uSpan;
  N=normalize(N+C*2.*uF4.z*ch);
  P=vec3(p,0.)+C*ab.y+N*h;
  if(uF3.z!=0.){ P=rotX(P,uF3.z); N=rotX(N,uF3.z); T=rotX(T,uF3.z); C=rotX(C,uF3.z); }
  P+=vec3(uL.w,uF4.x,uF4.y);
}
vec3 qrot(vec4 q,vec3 v){ return v+2.*cross(q.xyz,cross(q.xyz,v)+q.w*v); }
vec3 ropeAt(float d,float row){
  float x=clamp(d/uRopeL,0.,1.)*(uRopeN-1.); float i=min(floor(x),uRopeN-2.),t=x-i; int r=int(row+.5),k=int(i),n=int(uRopeN)-1;
  vec3 a=texelFetch(uRope,ivec2(max(k-1,0),r),0).xyz,b=texelFetch(uRope,ivec2(k,r),0).xyz,c=texelFetch(uRope,ivec2(k+1,r),0).xyz,e=texelFetch(uRope,ivec2(min(k+2,n),r),0).xyz;
  return .5*(2.*b+(c-a)*t+(2.*a-5.*b+4.*c-e)*t*t+(3.*b-a-3.*c+e)*t*t*t);
}
void main(){
  float side=aA.y, v=aA.z, u=aA.w; int kind=int(aA.x+.5);
  float ph=i2.x+uGhost, amp=i2.y, turn=i2.w;
  vec3 st=stroke(ph);
  vec3 P,N,T,C; bool world=false;
  if(kind<=1||kind==5){
    float fold=clamp(i2.z+uF1.w*amp*st.z+max(0.,turn*side)*.16,0.,1.);
    vec2 ab; float h; float push=mix(1.,.35+1.1*st.y-.7*st.z,amp);
    if(kind==1){                       // free drawing on the wing: a, b, height, wing pair
      ab=aB.xy; h=aB.z; ph-=aB.w; float f=fold*uFoldA.x; float c=cos(f),s=sin(f);
      ab=vec2(ab.x*c-ab.y*s*.35,ab.y*mix(1.,.7,fold)+ab.x*s);
      h+=aC.z*push+aC.w*sin(uT*2.3+aD.w*40.+i3.y*9.)*(.6+.8*amp);
      ab+=aC.w*.5*vec2(sin(uT*1.7+aD.w*77.),cos(uT*1.3+aD.w*51.));
    }else{
      vec3 th=mix(uOpen.xyz,uFoldA.xyz,fold);
      vec2 d1=vec2(cos(th.x),sin(th.x)),d2=vec2(cos(th.y),sin(th.y)),d3=vec2(cos(th.z),sin(th.z));
      float s=aB.x; vec2 r=uL.x*d1*clamp(s,-1.,1.)+uL.y*d2*clamp(s-1.,0.,1.)+uL.z*d3*clamp(s-2.,0.,1.2);
      if(kind==5){ ab=r+vec2(0.,aB.z*cos(aB.y)); h=aB.w*sin(aB.y); }
      else{                            // a feather: where it is rooted, angle open, angle folded, length
        float an=mix(aB.y,aB.z,fold), si=aC.y; vec2 dir=vec2(cos(an),sin(an)),pr=vec2(-sin(an),cos(an));
        vec2 c=r+aB.w*(v*dir+.5*si*v*v*pr); float a2=an+si*v; vec2 p2=vec2(-sin(a2),cos(a2));
        ab=c+u*aC.x*p2; h=aC.w-u*aC.x*.10+aC.z*v*v*aB.w*push;
        h+=uF3.w*sin(uT*9.+aD.w*50.+v*5.)*v*v*aB.w;
      }
    }
    wingField(ab,h,ph,amp,turn,side,P,N,T,C);
    if(kind==5) N=normalize(N*sin(aB.y)+C*cos(aB.y)*1.2);
    if(kind==0){ float an=mix(aB.y,aB.z,fold)+aC.y*v; vec3 al=T*cos(an)+C*sin(an), ac=-T*sin(an)+C*cos(an);
      N=normalize(N+ac*u*.38-al*2.*aC.z*v*push); T=al; }
    P.x*=side; N.x*=side; T.x*=side;
  }else if(kind==2){
    P=aB.xyz; N=aC.xyz; T=vec3(0.,0.,-1.); float w=aB.w;
    P.y-=i3.w*w*.75; float r=-turn*.35*w; float c=cos(r),s=sin(r); P.xy=mat2(c,s,-s,c)*P.xy; N.xy=mat2(c,s,-s,c)*N.xy;
    P.x+=turn*w*w*.10*P.z; float bk=max(0.,-P.z); P.y+=amp*(st.y-st.z)*.03*bk; P.x+=turn*bk*bk*.12;
    C=vec3(1.,0.,0.);
  }else if(kind==4){                   // tail feather: angle, angle shut, length, sideways root
    float sp=i3.x*uTail.w, an=mix(aB.y,aB.x,sp), si=aC.y;
    vec2 dir=vec2(sin(an),cos(an)),pr=vec2(cos(an),-sin(an)); vec2 c=vec2(aB.w,0.)+aB.z*(v*dir+.5*si*v*v*pr); float a2=an+si*v;
    vec2 q=c+u*aC.x*vec2(cos(a2),-sin(a2)); float h=aC.w-u*aC.x*.08+aC.z*v*v*aB.z;
    float pt=uTail.z+amp*(st.z-st.y)*.12*v-i3.w*.3;
    P=vec3(q.x,h-q.x*q.x*.25/max(aB.z,.1),-q.y); N=normalize(vec3(q.x*.8+u*.35*cos(a2),1.,0.)); T=vec3(sin(a2),0.,-cos(a2));
    P=rotX(P,pt); N=rotX(N,pt); T=rotX(T,pt);
    float r=-turn*.45; float cc=cos(r),s=sin(r); P.xy=mat2(cc,s,-s,cc)*P.xy; N.xy=mat2(cc,s,-s,cc)*N.xy;
    float bk=-P.z; P.x+=turn*bk*bk*.10; P+=vec3(0.,uTail.y,uTail.x);
  }else if(kind==6){                   // pieces floating round a long body: angle, how far back, length, radius
    float d=aB.y+aB.z*v, e=.02*uRopeL; vec3 c=ropeAt(d,i3.z), t=normalize(ropeAt(d+e,i3.z)-ropeAt(max(d-e,0.),i3.z)+vec3(0.,1e-5,0.));
    vec3 up=normalize(mix(qrot(i1,vec3(0.,1.,0.)),vec3(0.,1.,0.),clamp(d/uRopeL*.6,0.,.6))), r=normalize(cross(up,t)); up=cross(t,r);
    float an=aB.x+aC.w*v; vec3 o=r*cos(an)+up*sin(an), g=-r*sin(an)+up*cos(an); float jt=aC.y*sin(uT*1.6+aD.w*60.);
    P=c+i0.w*(o*(aB.w+aC.z*4.*v*(1.-v)+jt)+g*u*aC.x+t*jt); N=normalize(o+g*u*.5); T=t; world=true;
  }else{                               // hung from the rope: side offset, start, length, splay
    float d=aB.y+aB.z*v; float e=.02*uRopeL; vec3 c=ropeAt(d,i3.z), c2=ropeAt(d+e,i3.z), c0=ropeAt(max(d-e,0.),i3.z);
    vec3 t=normalize(c2-c0+vec3(0.,1e-5,0.)); vec3 up=normalize(mix(qrot(i1,vec3(0.,1.,0.)),vec3(0.,1.,0.),clamp(d/uRopeL*.8,0.,.8)));
    vec3 r=normalize(cross(up,t)); up=cross(t,r); float s=i0.w;
    float wv=sin(uT*3.1-d*5./uSpan+aD.w*30.)*aC.y*v;
    float x=aB.x+aB.w*v*(1.6-.6*v)+wv; float y=aC.w+aC.z*v*v+cos(uT*2.6-d*4./uSpan+aD.w*50.)*abs(aC.y)*.7*v;
    float roll=sin(d*2.2/uSpan+aD.w*20.+uT*1.2)*.55*step(.0001,abs(aC.y))*v; vec3 r2=r*cos(roll)+up*sin(roll);
    P=c+s*(r*x+up*y+r2*u*aC.x); N=normalize(up*cos(roll)-r*sin(roll)+r2*u*.4); T=t; world=true;
  }
  vec3 W=P;
  if(!world){ W=i0.xyz+i0.w*qrot(i1,P); N=qrot(i1,N); T=qrot(i1,T); }
  vP=W; vN=N; vT=T; vUv=aD.xy; vC=aE; vV=v; int m=int(aD.z+.5); vM0=uM0[m]; vM1=uM1[m];
  if(uPalOn>.5){ float k=clamp(i3.y,0.,.9999)*7.; int a=int(k); vC.rgb*=mix(uPal[a],uPal[min(a+1,7)],smoothstep(.3,.7,fract(k))); } else vC.rgb*=1.+(i3.y-.5)*.16;
  gl_Position=uVP*vec4(W,1.);
}`;

const FS = `#version 300 es
precision highp float;
in vec2 vUv; in vec3 vP, vN, vT; in vec4 vC; flat in vec4 vM0, vM1; in float vV;
uniform sampler2D uTex; uniform vec3 uEye, uSun, uBg; uniform vec4 uUnder; uniform float uAlpha, uBlend, uT;
out vec4 o;
vec3 film(float x){ return .5+.5*cos(6.28318*(x+vec3(0.,.33,.67))); }
void main(){
  vec4 t=texture(uTex,vUv); float a=t.a*vC.a;
  if(uBlend<.5){ a=clamp((a-.45)/max(fwidth(a),.08)+.5,0.,1.); if(a<.04) discard; }
  else if(a<.004) discard;
  vec3 b=t.rgb/max(t.a,.02)*vC.rgb; b=pow(max(b,0.),vec3(2.2));
  vec3 N=normalize(vN), V=normalize(uEye-vP); bool back=dot(N,V)<0.; if(back) N=-N;
  float lm=dot(b,vec3(.3,.6,.1));
  if(back) b=mix(b,uUnder.rgb*(uUnder.a>.95?1.:.35+1.3*sqrt(lm)),uUnder.a*vM1.y);
  float nl=dot(N,uSun), nv=max(dot(N,V),0.);
  vec3 sky=pow(uBg,vec3(2.2));
  float wrap=max(0.,(nl+.35)/1.35);
  vec3 amb=mix(sky*.62+.10,vec3(.80,.86,.96),.5+.5*N.y)*.56;
  vec3 lit=b*(amb+vec3(1.10,1.0,.86)*wrap*1.02);
  float thru=pow(max(dot(-V,uSun),0.),3.)*.9+max(-nl,0.)*.75;
  lit+=vM0.w*thru*b*(b*.9+vec3(.80,.62,.46))*1.7;
  vec3 H=normalize(uSun+V); float nh=max(dot(N,H),0.);
  vec3 sh=vec3(0.);
  if(vM0.x>0.){                          // structural colour: the hue slides as the angle changes
    float th=length(cross(normalize(vT),H)); float lobe=.30*nv+.95*pow(nh,5.)+.35*pow(th,14.);
    vec3 fc=film(vM0.y-(1.-nv)*.28-vV*.04); sh+=fc*fc*vM0.x*lobe*(.015+lm*1.7);
  }
  sh+=vM0.z*(pow(nh,46.)*.9+pow(nh,8.)*.10)*mix(vec3(1.),b*3.,.25);
  lit+=vM1.z*pow(1.-nv,3.)*(sky*.7+.3)*.34;
  if(uBlend<.5) lit+=sh;
  vec3 c=mix(b,lit,vM1.x)+b*vM1.w;
  c=pow(max(c,0.),vec3(1./2.2));
  a*=uAlpha; vec3 g=uBlend>.5?pow(sh,vec3(.7))*.8*uAlpha*smoothstep(.0,.05,a):vec3(0.); o=vec4(c*a+g*(1.-a*.5),a);
}`;

// little wind flecks, so soaring has something to move past
const FVS = `#version 300 es
precision highp float; layout(location=0) in vec4 a; layout(location=1) in vec4 b;
uniform mat4 uVP; uniform vec3 uC, uEye, uDrift; uniform float uR,uT; out float k; out vec2 q;
void main(){ vec3 p=mod(b.xyz*2.*uR-uC+uR,2.*uR)-uR; vec3 w=uC+p; w.y+=sin(uT*.5+b.w*40.)*.05*uR;
  vec3 d=normalize(uDrift+vec3(1e-4)); float L=uR*(.014+.10*min(length(uDrift)*.22,1.))*(.5+b.w); vec3 V=normalize(uEye-w); vec3 s=normalize(cross(V,d));
  w+=d*a.x*L+s*a.y*uR*.0042*(1.-.75*a.x*a.x)+cross(s,V)*0.; k=smoothstep(1.,.55,length(p)/uR)*(.35+.65*b.w); q=a.xy; gl_Position=uVP*vec4(w,1.); }`;
const FFS = `#version 300 es
precision highp float; in float k; in vec2 q; uniform vec4 uCol; out vec4 o;
void main(){ float a=k*uCol.a*(1.-q.x*q.x); o=vec4(uCol.rgb*a,a); }`;
