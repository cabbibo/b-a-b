// Shorthand for the birds that have real anatomy. Everything stays a number you could put on a preset.
const BIRDS=[];const bird=o=>{o.id=BIRDS.length+1;BIRDS.push(o);return o};
const cell=i=>[i/8,0,1/8,.5], BODY=[0,.5,1,.375], misc=i=>[i*.1125,.875,.1125,.125];
// flight feathers, coverts and arm. p: outer hand, s: forearm. ang: inner feather to outer feather
const wings=(B,o)=>{const p=o.p,s=o.s,k=o.k||{};
  B.row({n:p.n,s0:2.02,s1:3.0,ao:p.ang,af:p.shut||[106,97,90],len:p.len,w:p.w,si:p.si??0,curl:p.curl??[.04,.07,.10],prof:vane(p.tip??.62,p.base??.5),cell:p.cell??cell(0),cells:p.cells,mat:p.mat||0,step:-.0028,layer:0,col:p.col,cols:p.cols,lo:p.lo??.7});
  B.row({n:s.n,s0:s.s0??.55,s1:2.0,ao:s.ang||[100,92,86],af:s.shut||[112,108,104],len:s.len,w:s.w,si:s.si??0,curl:s.curl??.05,prof:vane(s.tip??.8,.6),cell:s.cell??cell(1),cells:s.cells,mat:s.mat||0,step:-.0014,layer:.012,col:s.col,cols:s.cols,lo:s.lo??.5});
  // scapulars: close the gap to the back
  if(o.scap!==0)B.row({n:4,s0:-.25,s1:.55,ao:[112,104],af:[118,112],len:o.scap||along(s.len,0)*.95,w:along(s.w,0)*1.25,curl:.02,prof:vane(.75,.7),cell:s.cell??cell(1),cells:s.cells&&[s.cells[0]],mat:s.mat||0,step:.001,layer:.02,col:o.scapCol||s.col,cols:o.scapCol?null:s.cols&&[[0,s.cols[0][1]],[1,s.cols[0][1]]]});
  const rows=o.cov||[[.55,2],[.34,3],[.2,4]];rows.forEach(([f,c,col],i)=>{if(B.q==0&&i>(o.lorows??0))return;const wk=1.25-.12*i;
    B.row({n:Math.round(s.n*(o.covn??.9)),s0:-.1,s1:2.05,ao:s.ang||[100,92,86],af:s.shut||[112,108,104],len:x=>along(s.len,x)*f,w:x=>along(s.w,x)*wk,curl:.02,prof:vane(.6,.75),cell:cell(c),mat:o.cmat??s.mat??0,step:-.0006,layer:.020+.008*i,col:col??o.ccol,lo:.5});
    B.row({n:Math.round(p.n*.9),s0:2.0,s1:2.96,ao:x=>along(p.ang,x)*.96+2,af:p.shut||[106,97,90],len:x=>along(p.len,x)*f*(o.pcov??.66),w:x=>along(p.w,x)*wk,curl:.02,prof:vane(.6,.75),cell:cell(c),mat:o.cmat??p.mat??0,step:-.0009,layer:.018+.008*i,col:col??o.ccol,lo:.5})});
  if(o.lining!==0&&B.q)for(const[f,ly]of[[.52,-.012],[.28,-.02]])B.row({n:Math.round(s.n*.7),s0:.2,s1:2.7,ao:[100,92,72],af:[112,108,100],len:x=>along(s.len,Math.min(x*1.2,1))*f,w:x=>along(s.w,x)*1.5,curl:.02,prof:vane(.6,.75),cell:cell(o.liningCell??5),mat:o.lmat??0,step:.0004,layer:ly,col:o.lining});
  B.arm(o.arm||[.040,.036,.027,.012],{cell:o.armCell||cell(rows[rows.length-1][1]),mat:o.cmat??0,col:o.armCol??o.ccol??rows[rows.length-1][2],flat:.62});
  if(B.q&&o.alula!==0)B.row({n:3,s0:2.02,s1:2.14,ao:[40,24],af:[100,96],len:along(p.len,.8)*.30,w:along(p.w,.7)*.7,curl:.03,cell:p.cell??cell(0),cells:p.cells,mat:p.mat||0,layer:.045,step:-.002,col:p.col,cols:p.cols&&[[0,p.cols[p.cols.length-1][1]],[1,p.cols[p.cols.length-1][1]]]})};
// beak from the face. len, hook and gape line; c: [top colour, tip colour]
const beak=(B,z,y,o)=>{const{len:L,h:H,w:W=H*.8,hook=0,down=0,c=['#2a2420','#120e0c'],mat=6,hw=1}=o;const P=[[z-.01,y,W*.95,H]];const n=6;for(let i=1;i<=n;i++){const x=i/n,t=Math.pow(1-x,o.pow??.8);P.push([z+L*x,y-down*L*x*x-hook*H*Math.pow(x,3)*1.6,Math.max(W*t,.0015),Math.max(H*t*(1+hook*.35*Math.sin(x*3)),.0015)])}
  P.reverse();B.loft(P,{n:B.q?12:6,m:B.q?14:5,mat,hw,cell:o.cell||SOLID,col:c[0]});if(o.lower!==0&&B.q){const Q=P.map(([a,b,c2,d])=>[z+(a-z)*.86,b-H*.55*Math.min(1,(1-(a-z)/L)*1.6)+.0,c2*.72,d*.5]);B.loft(Q,{n:10,m:10,mat,hw,col:c[1]})}};

// the usual bird body. zf face, hr/hy head, nz/nr/ny neck, bz/br/by breast, hz/hr2 hips, zt/tr root of the tail
const torso=(B,o)=>{const{zf,hr,hy=.03,nz=zf-hr*2.6,nr=hr*.95,ny=hy*.6,bz=.05,br=.1,by=-.01,hz=-.2,hw=br*.62,zt=-.4,tr=.02,flat=1}=o;
  const P=[[zf,hy-hr*.08,hr*.12,hr*.12],[zf-hr*.12,hy-hr*.05,hr*.55,hr*.55],[zf-hr*.55,hy+hr*.03,hr*.93,hr*.93],[zf-hr*1.15,hy+hr*.06,hr,hr*1.0],[zf-hr*1.9,hy*.95+ny*.05,hr*.92,hr*.95],...(o.neck||[[nz,ny,nr,nr*1.02]]),[lerp(nz,bz,.6),lerp(ny,by,.75),lerp(nr,br,.85),lerp(nr,br,.85)],[bz-.03,by,br,br*1.04*flat],[lerp(bz,hz,.55),by*.8,lerp(br,hw,.35),lerp(br,hw,.35)*1.02*flat],[hz,0,hw,hw*.85*flat],[lerp(hz,zt,.6),.002,lerp(hw,tr,.6),lerp(hw,tr,.6)*.6],[zt,0,tr,tr*.35]];
  B.loft(P,{cell:o.cell||BODY,mat:o.mat||0,head:o.head||[nz-hr*.5,zf-hr*1.9],col:o.col});
  if(o.eye!==0){const e={r:hr*.2,z:.72,y:.2,x:.9,...o.eye};B.eye(zf-hr*e.z,hy+hr*e.y,hr*e.x,e.r,e)}
  if(o.beak)beak(B,zf-hr*.10,hy-hr*.08,o.beak)};
const legs=(B,o)=>{const{x=.03,y=-.05,z=-.12,len=.4,r=.006,col='#2a2422',toe=.05,mat=6}=o;B.pair([[x,y,z],[x*.95,y+.01,z-len*.45],[x*.9,y+.02,z-len]],[r*1.3,r,r],{col,mat});if(B.q)for(const a of[-.35,0,.35])B.pair([[x*.9,y+.02,z-len],[x*.9+a*toe*.6,y+.015,z-len-toe*.6],[x*.9+a*toe*.8,y,z-len-toe]],[r*.8,r*.7,r*.2],{col,mat})};
// flights that need a plan of their own share this: glide toward a spot, face where you like
const toward=(b,F,goal,sp,dt,ag)=>{const e=add(goal,b.p,-1),l=len3(e),W=nrm(e).map(q=>q*Math.min(sp,l*2.2));const A=F.M.agile;if(ag)F.M.agile=ag;const a=F.move(b,W,dt);F.M.agile=A;return a};
const turnTo=(b,f,k,dt)=>{b.face=nrm(add(b.face||b.v,add(f,b.face||nrm(b.v),-1),1-Math.exp(-k*dt)))};
// butterfly wings: the painter draws in wing units (a out, b back) on one quarter of the canvas
const LEP={fw:[.0,.0,.5,.435],hw:[.5,.0,.5,.435],fu:[.0,.437,.5,.435],hu:[.5,.437,.5,.435]};
const wingArt=(P,R,r,fn)=>P.box(R,(g,w,h)=>{g.scale(1/(r[2]-r[0]),1/(r[3]-r[1]));g.translate(-r[0],-r[1]);fn(g,1/Math.min(w/(r[2]-r[0]),h/(r[3]-r[1])),P.r)});
const cut=(g,pts)=>{curve(g,pts,true);g.clip()};
// scales: thousands of tiny strokes pointing away from the hinge
const dust=(g,px,r,n,box,col,len=.02)=>{for(let i=0;i<n;i++){const a=lerp(box[0],box[2],r()),b=lerp(box[1],box[3],r()),c=col(a,b,r);if(!c)continue;const l=Math.hypot(a,b)+.01;g.strokeStyle=css(hex(c),.55);g.lineWidth=px*1.6;g.beginPath();g.moveTo(a,b);g.lineTo(a+a/l*len,b+b/l*len);g.stroke()}};
const lepBody=(B,o)=>{const{len=.62,r=.045,col='#2b221e',fuzz='#5a4636',mat=1,ab=[1,.8],ant=.42}=o;B.loft([[.155,.0,.008,.008],[.14,.0,r*.62,r*.6],[.095,.0,r*.66,r*.66],[.07,.0,r*.7,r*.7],[.02,.004,r*1.15,r*1.2],[-.06,0,r*1.0,r*1.05],[-.11,-.004,r*.62,r*.62],[-.2,-.012,r*ab[0]*.85,r*ab[0]*.85],[-.36,-.02,r*ab[1]*.7,r*ab[1]*.7],[-len+.12,-.03,r*.16,r*.16]],{cell:o.cell||SOLID,col:o.cell?null:col,mat});
  B.eye(.122,.008,r*.52,r*.34,{col:o.eyeCol||'#1a0f0c'});
  B.pair([[.012,.012,.15],[.06,.05,.15+ant*.45],[.13,.06,.15+ant*.98]],o.feathery?[.004,.004,.002]:[.0045,.0035,.0035],{col:o.antCol||col,m:B.q?14:5});if(o.feathery){for(let i=0;i<(B.q?16:6);i++){const x=.1+i/(B.q?16:6)*.85,c=spline([[.012,.012,.15],[.06,.05,.15+ant*.45],[.13,.06,.15+ant*.98]],x),l=.05*Math.sin(x*2.9);for(const s of[1,-1])for(const k of[1,-1])B.dab([s*c[0],c[1],c[2]],[s*c[0]+k*l,c[1]+.005,c[2]+l*.35],.005,[0,1,0],{col:o.antCol||col,mat})}}else B.pair([[.126,.06,.15+ant*.95],[.137,.061,.15+ant*1.05]],[.007,.008],{col:o.antCol||col,m:3});
  const n=[14,70,160][B.q];for(let i=0;i<n;i++){const a=i*2.399,z=.075-.15*((i*.618)%1),N=[Math.cos(a),Math.sin(a),0];const R=r*1.0;B.dab([N[0]*R*.8,N[1]*R*.85,z],[N[0]*R*1.35,N[1]*R*1.35,z-.05],.0055,N,{col:lum(fuzz,(i%5-2)*.05),mat,prof:v=>1-v*.8})}};
// lifted on each downstroke, dropped between, and never sure which way it meant to go
const flit=(o={})=>(b,dt,F,t)=>{const M=F.M,df=F.sp.flap.df;b.hd??=b.s*TAU;b.hT??=b.hd;b.vy??=0;b.sd??=1;if(b.beat){b.hT+=(F.r()-.5)*(o.jink??1.6);b.sd=.55+F.r()*.9;b.lf=.75+F.r()*.55}const home=add(o.home?.(b,F,t)||[0,0,0],b.p,-1),hl=len3(home);if(hl>(o.room??1.3)){let w=Math.atan2(home[0],home[2])-b.hT;w-=Math.round(w/TAU)*TAU;b.hT+=w*dt*2.2}
  b.hd+=(b.hT-b.hd)*(1-Math.exp(-dt*(o.quick??5)));const g=o.g??4.5;b.vy+=(push(b.ph,df)/(.5*df)*g*b.amp*(b.lf||1)*(1+clamp(home[1]*.5,-.5,.5))-g*(b.on?1:.28))*dt;b.vy*=Math.exp(-dt*(b.on?1.1:2.5));const s=M.spd*b.sd;b.v[1]=b.vy;const a=F.move(b,[Math.sin(b.hd)*s,b.vy,Math.cos(b.hd)*s],dt);b.face=[Math.sin(b.hd),.12*b.vy,Math.cos(b.hd)];b.pitchT=((o.pitch??14)-(o.rock??20)*Math.cos(b.ph*TAU)*b.amp)*D;return a};
// Wes paints wings as loose strokes: roots along the leading edge, ends along the trailing one
const EDGE=[[.02,.02],[.18,-.10],[.40,-.17],[.62,-.17],[.84,-.11],[1.0,-.02]],TRAIL=[[.05,.34],[.24,.42],[.44,.40],[.66,.32],[.90,.18],[1.14,.0]];
const fan=(B,o)=>{const{n,x0=0,x1=1,f0=.15,f1=1,w=.03,cols,bow=.12,E=EDGE,T=TRAIL}=o,r=B.r;const m=B.q==0?Math.ceil(n*.55):n;for(let i=0;i<m;i++){const x=lerp(x0,x1,m>1?i/(m-1):.5),e=spline(E,x),t=spline(T,x),j=()=>(r()-.5)*(o.rag??.05),a=[lerp(e[0],t[0],f0)+j(),lerp(e[1],t[1],f0)+j()*.6],b=[lerp(e[0],t[0],f1)+j(),lerp(e[1],t[1],f1)+j()*1.4],c=[(a[0]+b[0])/2+(b[1]-a[1])*-bow+j()*.4,(a[1]+b[1])/2-Math.abs(b[0]-a[0])*bow+j()*.3];
  B.stroke([a,c,b],along(w,x)*(.8+r()*.4)*(B.q==0?1.5:1),{h:(o.h||0)+(r()-.5)*(o.dh??.02),col:cols[Math.floor(r()*cols.length)],sq:o.sq??7,push:along(o.push??.02,x),loose:o.loose||0,mat:o.mat||0,prof:o.prof,cell:o.cell,al:o.al})}};
// and a body as a long scatter of pieces, dense at the breast, dying away to a last few
const scatter=(B,o)=>{const{n,len,rad,size,cols}=o,r=B.r,m=B.q==0?Math.ceil(n*.45):n;for(let i=0;i<m;i++){const k=Math.pow((i+.5)/m,o.pow??1.15),R=along(rad,k),L=along(size,k)*(.7+r()*.6);B.bit({a:i*2.399+r()*.6,d:clamp(k*len+(r()-.5)*.03,0,len),len:L,w:L*(o.asp??.3)*(.75+r()*.5)*(B.q==0?1.35:1),r:R*(.55+r()*.5),bow:o.bow??.004,col:cols[Math.floor(r()*cols.length)],sq:o.sq??3,loose:along(o.loose||0,k),mat:o.mat||0})}};
const FLAT={lit:.34,rim:.12,thru:.10,under:0};
