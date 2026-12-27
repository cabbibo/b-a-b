// Turns a species into triangles. Feathers, strokes, membranes and trains are all strips of the same vertex.
const D=Math.PI/180, SOLID=[.93,.91,.04,.06];
const spline=(P,x)=>{const n=P.length;x=clamp(x)*(n-1);const i=Math.min(Math.floor(x),n-2),t=x-i,a=P[Math.max(i-1,0)],b=P[i],c=P[i+1],d=P[Math.min(i+2,n-1)];const f=(a,b,c,d)=>.5*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t);return Array.isArray(b)?b.map((_,k)=>f(a[k],b[k],c[k],d[k])):f(a,b,c,d)};
const along=(p,x)=>typeof p==='function'?p(x):Array.isArray(p)?spline(p,x):p;
const VQ=[[0,.35,.75,1],[0,.14,.4,.66,.83,.94,1],[0,.08,.2,.34,.48,.62,.74,.84,.91,.96,.99,1]];
// how a vane widens and closes. tip: where it starts to round off
const vane=(tip=.72,base=.35)=>v=>Math.max((base+(1-base)*ss(0,.28,v))*(v<tip?1:Math.sqrt(Math.max(0,1-((v-tip)/(1-tip))**2))),.02);

class Build{
  constructor(q){this.q=q;this.v=[];this.body=[];this.wing=[];this.into=this.wing;this.n=0;this.f=new Float32Array(1<<16);this.c=new Uint8Array(1<<14);this.r=rng(5)}
  vert(k,s,v,u,b,c,uv,mat,seed,col,al=1){const i=this.n++;if((i+1)*17>this.f.length){const f=new Float32Array(this.f.length*2);f.set(this.f);this.f=f}
    const f=this.f,o=i*17;f[o]=k;f[o+1]=s;f[o+2]=v;f[o+3]=u;for(let j=0;j<4;j++){f[o+4+j]=b[j];f[o+8+j]=c[j]}f[o+12]=uv[0];f[o+13]=uv[1];f[o+14]=mat;f[o+15]=seed;
    const h=col?hex(col):[255,255,255];new Uint8Array(f.buffer).set([h[0],h[1],h[2],al*255],(o+16)*4);return i}
  quad(a,b,c,d){this.into.push(a,b,c,b,d,c)}
  strip(kind,o,at){ // at(v)->[aB,aC with x replaced by half width]
    const V=o.vs||VQ[this.q],R=o.cell||SOLID,seed=o.seed??this.r(),pr=o.prof||vane();let p;
    for(const v of V){const[b,c,col]=at(v);const w=c[0]*pr(v);const e=[];for(const u of[-1,1])e.push(this.vert(kind,o.side??1,v,u,b,[w,c[1],c[2],c[3]],[R[0]+R[2]*(.5+u*.45),R[1]+R[3]*(.01+.98*v)],o.mat||0,seed,col||o.col,o.al));if(p)this.quad(p[0],p[1],e[0],e[1]);p=e}}
  feather(o){for(const side of o.sides||[1,-1])this.strip(0,{...o,side},v=>[[o.s,o.ao*D,(o.af??100)*D,o.len],[o.w,(o.si||0),o.curl||0,o.layer||0]])}
  // a row of feathers along the arm from s0 to s1; every number may be a curve
  row(o){const n=this.q==0?Math.max(3,Math.round(o.n*(o.lo??.6))):o.n;const k=o.n/n;for(let i=0;i<n;i++){const x=n>1?i/(n-1):.5,g=p=>along(p,x);
      this.feather({s:lerp(o.s0,o.s1,x),ao:g(o.ao),af:g(o.af??[104,96]),len:g(o.len)*(1+(this.r()-.5)*(o.rag??.03)),w:g(o.w)*lerp(1,k,.8),si:g(o.si??0),curl:g(o.curl??.03),layer:(o.layer??0)+(o.step??-.0016)*i*k,cell:o.cells?o.cells[Math.floor(x*.999*o.cells.length)]:o.cell,mat:o.mat,prof:o.prof,col:o.cols?ramp(o.cols,x):o.col,al:o.al,vs:o.vs})}}
  arm(r,o={}){const n=[6,8,12][this.q],m=[4,8,14][this.q];for(const side of[1,-1]){let p;for(let i=0;i<=m;i++){const x=i/m,s=x*2.85+.02,R=spline(r,x),e=[];for(let j=0;j<=n;j++){const a=j/n*TAU;e.push(this.vert(5,side,x,0,[s,a,R,R*(o.flat??.55)],[0,0,0,0],uvIn(o.cell||SOLID,(o.along??.5)+x*.3,j/n),o.mat||0,.5,o.col))}if(p)for(let j=0;j<n;j++)this.quad(p[j],p[j+1],e[j],e[j+1]);p=e}}}
  // body loft from [z, y, half width, half height] rings, front to back
  loft(P,o={}){const keep=this.into;this.into=this.body;const n=o.n??[10,18,32][this.q],m=o.m??[12,30,56][this.q],R=o.cell||SOLID,z0=P[0][0],z1=P[P.length-1][0];const hz=o.head||[9,9.1],rings=[];
    for(let i=0;i<=m;i++)rings.push(spline(P,i/m));let p;
    for(let i=0;i<=m;i++){const c=rings[i],a=rings[Math.max(i-1,0)],b=rings[Math.min(i+1,m)],dz=b[0]-a[0]||-1e-4,e=[];
      for(let j=0;j<=n;j++){const t=j/n*TAU,sx=-Math.sin(t),cy=-Math.cos(t);const x=c[2]*sx,y=c[1]+c[3]*cy;const sl=((b[2]-a[2])*sx*sx+(b[3]-a[3])*cy*cy+(b[1]-a[1])*cy)/dz;let nx=sx/Math.max(c[2],.001),ny=cy/Math.max(c[3],.001);const l=Math.hypot(nx,ny);nx/=l;ny/=l;const nz=-sl,L=Math.hypot(1,nz);
        e.push(this.vert(2,1,i/m,0,[x+(o.x||0),y,c[0],o.hw??ss(hz[0],hz[1],c[0])],[nx/L,ny/L,nz/L,0],[R[0]+R[2]*(j/n),R[1]+R[3]*(.005+.99*(c[0]-z0)/(z1-z0))],o.mat||0,.5,o.col))}
      if(p)for(let j=0;j<n;j++)this.quad(p[j],p[j+1],e[j],e[j+1]);p=e}
    this.into=keep}
  ball(x,y,z,r,o){const keep=this.into;this.into=this.body;const n=[6,10,18][this.q],m=[4,7,12][this.q];let p;for(let i=0;i<=m;i++){const f=i/m*Math.PI,e=[];for(let j=0;j<=n;j++){const t=j/n*TAU,N=[Math.cos(f),Math.sin(f)*Math.cos(t),Math.sin(f)*Math.sin(t)];const s=Math.sign(x)||1;e.push(this.vert(2,1,0,0,[x+N[0]*r*s*(o.flat??1),y+N[1]*r,z+N[2]*r,o.hw??1],[N[0]*s,N[1],N[2],0],uvIn(o.cell||SOLID,.5+N[1]*.5*(o.cell?1:0),.5+N[2]*.5*(o.cell?1:0)),o.mat||0,.5,o.cols&&i<=m*o.cols[1]?o.cols[0]:o.col))}if(p)for(let j=0;j<n;j++)this.quad(p[j],p[j+1],e[j],e[j+1]);p=e}this.into=keep}
  eye(z,y,x,r,o={}){for(const s of[1,-1]){if(o.ring)this.ball(s*(x-r*.22),y,z,r*(o.rs??1.45),{col:o.ring,mat:o.rmat??0,flat:.55});this.ball(s*x,y,z,r,{col:o.col||'#120d0c',mat:o.mat??7,flat:.8,cols:o.pupil?[o.pupil,.42]:null})}}
  // round tube through points: legs, twigs, antennae
  tube(P,r,o={}){const keep=this.into;this.into=o.wing?this.wing:this.body;const n=this.q?6:4,m=o.m??[4,10,18][this.q];let p;for(let i=0;i<=m;i++){const x=i/m,c=spline(P,x),a=spline(P,x-.04),b=spline(P,x+.04);let t=[b[0]-a[0],b[1]-a[1],b[2]-a[2]];let l=Math.hypot(...t)||1;t=t.map(q=>q/l);let s=Math.abs(t[1])>.9?[1,0,0]:[-t[2],0,t[0]];l=Math.hypot(...s);s=s.map(q=>q/l);const w=[t[1]*s[2]-t[2]*s[1],t[2]*s[0]-t[0]*s[2],t[0]*s[1]-t[1]*s[0]],R=along(r,x),e=[];for(let j=0;j<=n;j++){const q=j/n*TAU,N=[0,1,2].map(k=>s[k]*Math.cos(q)+w[k]*Math.sin(q));e.push(this.vert(2,1,0,0,[c[0]+N[0]*R,c[1]+N[1]*R,c[2]+N[2]*R,o.hw??0],[N[0],N[1],N[2],0],uvIn(o.cell||SOLID,.5,x),o.mat||0,.5,o.cols?ramp(o.cols,x):o.col))}if(p)for(let j=0;j<n;j++)this.quad(p[j],p[j+1],e[j],e[j+1]);p=e}this.into=keep}
  pair(P,r,o){this.tube(P,r,o);this.tube(P.map(p=>[-p[0],p[1],p[2]]),r,o)}
  // a dab lying on the body: flat strip from A to B, facing N
  dab(A,E,w,N,o={}){const keep=this.into;this.into=this.body;const V=VQ[this.q],pr=o.prof||vane(),R=o.cell||SOLID;let d=[0,1,2].map(i=>E[i]-A[i]);let s=[N[1]*d[2]-N[2]*d[1],N[2]*d[0]-N[0]*d[2],N[0]*d[1]-N[1]*d[0]];const l=Math.hypot(...s)||1;s=s.map(q=>q/l);let p;for(const v of V){const e=[],lift=(o.lift||0)*v*v+(o.bow||0)*4*v*(1-v),W=w*pr(v);for(const u of[-1,1])e.push(this.vert(2,1,v,u,[0,1,2].map(i=>A[i]+d[i]*v+s[i]*u*W+N[i]*lift).concat(o.hw??0),[N[0]+s[0]*u*.4,N[1]+s[1]*u*.4,N[2]+s[2]*u*.4,0],[R[0]+R[2]*(.5+u*.45),R[1]+R[3]*(.01+.98*v)],o.mat||0,.5,o.col));if(p)this.quad(p[0],p[1],e[0],e[1]);p=e}this.into=keep}
  // tail: fan of n feathers. ang in degrees at full spread
  tail(o){const n=o.n,keep=this.into;this.into=this.body;for(let i=0;i<n;i++){const x=n>1?i/(n-1)*2-1:0,ax=Math.abs(x),g=p=>along(p,ax);this.strip(4,{...o,side:1,cell:o.cells?o.cells[ax>.85?1:0]:o.cell,col:o.cols?ramp(o.cols,ax):o.col},v=>[[x*g(o.ang)*D,x*(o.shut??2.5)*D,g(o.len),x*(o.root??.03)],[g(o.w),x*(o.si||0),g(o.curl??0),(o.layer??0)-ax*.012*(o.w0??1)]])}this.into=keep}
  // hung on the rope behind the bird
  plume(o){const keep=this.into;this.into=this.body;this.strip(3,{vs:o.vs||(this.q==0?[0,.2,.45,.7,1]:Array.from({length:[0,18,40][this.q]+1},(_,i,)=>i/[0,18,40][this.q])),...o},v=>[[o.x||0,o.d||0,o.len,o.splay||0],[o.w,o.wave||0,o.curl||0,o.y||0],o.cols?ramp(o.cols,v):o.col]);this.into=keep}
  // a piece of a body that is only pieces. a: where round the spine, r: how far out
  bit(o){const keep=this.into;this.into=this.body;this.strip(6,{prof:v=>Math.pow(Math.max(0,1-Math.pow(Math.abs(v*2-1),o.sq??2.4)),.5)+.01,vs:this.q==0?[0,.15,.5,.85,1]:[0,.03,.1,.22,.38,.5,.62,.78,.9,.97,1],...o},v=>[[o.a||0,o.d||0,o.len,o.r||0],[o.w,o.loose||0,o.bow||0,o.twist||0],o.cols?ramp(o.cols,v):o.col]);this.into=keep}
  // free paint strokes on the wing plane, for the wings that are drawings. pts [[a,b],...]
  stroke(pts,w,o={}){const n=o.m??[3,Math.max(5,pts.length*2),Math.max(9,pts.length*4)][this.q],pr=o.prof||(v=>Math.sqrt(Math.max(0,1-Math.pow(Math.abs(v*2-1),o.sq??8)))*.98+.02),R=o.cell||SOLID;const seed=o.seed??this.r();
    for(const side of o.sides||[1,-1]){let p;for(let i=0;i<=n;i++){let v=i/n;v=.5-.5*Math.cos(v*Math.PI)*.35-.5*(1-2*v)*.65;const c=spline(pts,v),a=spline(pts,v-.03),b=spline(pts,v+.03);const tx=b[0]-a[0],ty=b[1]-a[1],l=Math.hypot(tx,ty)||1,W=along(w,v)*pr(v),e=[];for(const u of[-1,1])e.push(this.vert(1,side,v,u,[c[0]-ty/l*u*W,c[1]+tx/l*u*W,(o.h||0)+(o.arch||0)*4*v*(1-v)-(o.dome||0)*0,o.ph||0],[0,0,o.push||0,o.loose||0],[R[0]+R[2]*(.5+u*.45),R[1]+R[3]*(.02+.96*v)],o.mat||0,seed,o.cols?ramp(o.cols,v):o.col,o.al));if(p)this.quad(p[0],p[1],e[0],e[1]);p=e}}}
  // round flat pebble / leaf / petal. shape(t)->radius
  blob(a,b,r,o={}){const n=[6,12,20][this.q],seed=o.seed??this.r(),ca=Math.cos(o.rot||0),sa=Math.sin(o.rot||0),R=o.cell||SOLID;for(const side of o.sides||[1,-1]){const mk=(x,y,h,col)=>this.vert(1,side,.5,0,[a+(x*ca-y*sa)*r,b+(x*sa+y*ca)*r,(o.h||0)+h,o.ph||0],[0,0,o.push||0,o.loose||0],[R[0]+R[2]*(.5+x*.45),R[1]+R[3]*(.5+y*.45)],o.mat||0,seed,col,o.al);const m=mk(0,0,(o.dome||0)*r,o.col);let p;for(let i=0;i<=n;i++){const t=i/n*TAU,q=(o.shape?.(t)??1);const e=mk(Math.cos(t)*q,Math.sin(t)*q*(o.asp??.7),0,o.edge||o.col);if(p!=null)this.into.push(m,p,e);p=e}}}
  // a membrane: a grid over [a0,b0,a1,b1] carrying a painted, cut-out wing
  sheet(o){const[nx,ny]=o.grid||[[7,6],[12,10],[22,18]][this.q],[a0,b0,a1,b1]=o.r,R=o.cell;const seed=o.seed??.5;for(const side of o.sides||[1,-1]){const g=[];for(let j=0;j<=ny;j++)for(let i=0;i<=nx;i++){const x=i/nx,y=j/ny;g.push(this.vert(1,side,y,0,[lerp(a0,a1,x),lerp(b0,b1,y),o.h||0,o.ph||0],[0,0,0,0],uvIn(R,x,y),o.mat||0,seed,o.col,o.al))}for(let j=0;j<ny;j++)for(let i=0;i<nx;i++){const k=j*(nx+1)+i;this.quad(g[k],g[k+1],g[k+nx+1],g[k+nx+2])}}}
  done(){const idx=new Uint32Array(this.body.length+this.wing.length);idx.set(this.body);idx.set(this.wing,this.body.length);return{f:this.f.slice(0,this.n*17),idx,nb:this.body.length,nw:this.wing.length,verts:this.n}}
}
const uvIn=(R,x,y)=>[R[0]+R[2]*(.01+.98*x),R[1]+R[3]*(.01+.98*y)];
