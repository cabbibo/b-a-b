// How they fly. Everything is measured in half-wingspans, so every bird is about 1 wide each side.
const add=(a,b,k=1)=>[a[0]+b[0]*k,a[1]+b[1]*k,a[2]+b[2]*k],dot3=(a,b)=>a[0]*b[0]+a[1]*b[1]+a[2]*b[2],len3=a=>Math.hypot(a[0],a[1],a[2]),nrm=a=>{const l=len3(a)||1e-6;return[a[0]/l,a[1]/l,a[2]/l]},crs=(a,b)=>[a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]];
const quat=(x,y,z)=>{const t=x[0]+y[1]+z[2];let s,q;if(t>0){s=Math.sqrt(t+1)*2;q=[(y[2]-z[1])/s,(z[0]-x[2])/s,(x[1]-y[0])/s,s/4]}else if(x[0]>y[1]&&x[0]>z[2]){s=Math.sqrt(1+x[0]-y[1]-z[2])*2;q=[s/4,(y[0]+x[1])/s,(z[0]+x[2])/s,(y[2]-z[1])/s]}else if(y[1]>z[2]){s=Math.sqrt(1+y[1]-x[0]-z[2])*2;q=[(y[0]+x[1])/s,s/4,(z[1]+y[2])/s,(z[0]-x[2])/s]}else{s=Math.sqrt(1+z[2]-x[0]-y[1])*2;q=[(z[0]+x[2])/s,(z[1]+y[2])/s,s/4,(x[1]-y[0])/s]}return q};
const wob=(t,s)=>(Math.sin(t+s*17.1)+.6*Math.sin(t*1.93+s*41.7)+.4*Math.sin(t*3.17+s*7.3))/2;
const push=(ph,df)=>{ph-=Math.floor(ph);if(ph>=df)return 0;const l=Math.sin(Math.PI*Math.pow(ph/df,.85));return l*l};
const ROPE=16;

class Flight{
  constructor(sp,o={}){this.sp=sp;this.M={spd:2.2,freq:2.5,pat:'flap',agile:2.2,g:3.2,bob:.06,sink:.35,climb:.25,pitch:0,turn:.5,heavy:.25,glide:[.6,1.4],beats:[4,8],...sp.move};this.G={kind:'solo',n:1,...sp.group,...o};this.t=o.t0??sp.id*3.7;this.r=rng(sp.id*97+5);const n=this.G.n,r=this.r;this.R=this.G.rad??(2.2*Math.cbrt(n));this.b=[];
    for(let i=0;i<n;i++){const p=n==1?[0,0,0]:[(r()-.5)*2*this.R,(r()-.5)*this.R*.8,(r()-.5)*2*this.R];const a=(this.G.dir??r()*TAU);this.b.push({i,s:r(),p,v:[Math.sin(a)*this.M.spd,0,Math.cos(a)*this.M.spd],x:[1,0,0],ph:r(),amp:1,fold:0,turn:0,a3:[0,0,0],sp:.4,on:true,left:r()*6,wait:0,h:0,hv:0,bank:0,pit:0,k:0,t:r()*9,rope:null,sc:1+(r()-.5)*.12,q:[0,0,0,1],F:[0,0,1],U:[0,1,0],X:[1,0,0]})}
    this.cam=[0,0,0];this.cv=[0,0,0];this.yaw=null;this.inst=new Float32Array(n*16);this.rope=sp.rope?new Float32Array(ROPE*n*4):null;sp.init?.(this);
    const w=this.G.warm??6,hz=n>60?18:30;for(let i=0;i<w*hz;i++)this.step(1/hz)}
  // --- when to beat, when to hold still
  beat(b,dt){const M=this.M,F=this.sp.flap;let fm=b.fm??1,aT=1,fT=b.foldT??0;
    if(b.force!=null)b.on=b.force;else switch(M.pat){
      case'flapglide':case'bound':case'soar':if(b.on){if(b.left<=0){b.on=false;b.wait=lerp(...M.glide,this.r())}}else{b.wait-=dt;if(b.wait<=0){b.on=true;b.left=Math.round(lerp(...M.beats,this.r()))}}break;
      default:b.on=true}
    if(M.pat=='bound'&&!b.on&&b.force==null)fT=1;
    const df=F.df,k=b.ph-Math.floor(b.ph);let rate=M.freq*fm*(1+.10*wob(this.t*.9,b.s));
    if(F.hold){const d=Math.min(k,1-k);rate*=1-.78*Math.exp(-(d*d)/.004)*F.hold}      // butterflies hang at the top
    if(!b.on&&k>.90){rate=0;aT=0}
    const o=Math.floor(b.ph);b.ph+=rate*dt;b.beat=Math.floor(b.ph)>o;if(b.beat){b.left--}
    if(!b.on&&aT)aT=.8;const ra=M.freq*(aT>b.amp?3.2:1.5);b.amp+=(aT*(b.aT??1)-b.amp)*(1-Math.exp(-ra*dt));b.fold+=(fT-b.fold)*(1-Math.exp(-dt*(M.freq*2.2+2)));
    // the body rides the stroke: pushed up on the downstroke, sinking while the wings reset
    const w=TAU*M.freq,Gv=M.bob*w*w*.5,L=push(b.ph,df)/(.5*df);b.hv+=(Gv*b.amp*(L-1)-b.hv*w*.28-b.h*w*w*.07)*dt;b.h+=b.hv*dt}
  // --- point the body along the flight and lean into turns
  pose(b,dt,acc){const M=this.M,s0=b.face||b.v,px=b.x,q=b.q;let l=Math.hypot(s0[0],s0[1],s0[2])||1e-6;const fx=s0[0]/l,fy=s0[1]/l,fz=s0[2]/l;
    let ax=fz+px[0]*.08,ay=px[1]*.08,az=-fx+px[2]*.08;l=Math.hypot(ax,ay,az)||1e-6;ax/=l;ay/=l;az/=l;px[0]=ax;px[1]=ay;px[2]=az;
    const ux=fy*az-fz*ay,uy=fz*ax-fx*az,uz=fx*ay-fy*ax,roll=b.roll||0,lat=acc[0]*ax+acc[1]*ay+acc[2]*az,bt=clamp(Math.atan2(lat,M.g),-1.25,1.25)+roll,k=1-Math.exp(-dt/M.heavy);
    b.bank+=(bt-b.bank)*k;b.turn+=(clamp((bt-roll)*1.1,-1,1)-b.turn)*k;const c=Math.cos(b.bank),s=Math.sin(b.bank);
    const xx=ax*c-ux*s,xy=ay*c-uy*s,xz=az*c-uz*s,vx=fy*xz-fz*xy,vy=fz*xx-fx*xz,vz=fx*xy-fy*xx;
    const pt=(b.pitchT??M.pitch*D)+b.hv*(M.nod??.05);b.pit+=(pt-b.pit)*k;const cp=Math.cos(b.pit),sp=Math.sin(b.pit);
    b.F[0]=fx*cp+vx*sp;b.F[1]=fy*cp+vy*sp;b.F[2]=fz*cp+vz*sp;b.U[0]=vx*cp-fx*sp;b.U[1]=vy*cp-fy*sp;b.U[2]=vz*cp-fz*sp;b.X[0]=xx;b.X[1]=xy;b.X[2]=xz;b.q=quat(b.X,b.U,b.F);
    const st=clamp((b.spreadT??(.35+Math.abs(b.turn)*.6+(b.on?.1:0))));b.sp+=(st-b.sp)*k}
  move(b,W,dt,lim){const M=this.M,a=b.a3,v=b.v,p=b.p;let l=0;for(let i=0;i<3;i++){a[i]=(W[i]-v[i])*M.agile;l+=a[i]*a[i]}l=Math.sqrt(l);const mx=lim??M.agile*M.spd*1.4,k=l>mx?mx/l:1;for(let i=0;i<3;i++){a[i]*=k;v[i]+=a[i]*dt;p[i]+=v[i]*dt}return a}
  step(dt){this.t+=dt;const{G,M,b:B,t}=this;
    if(this.sp.act){for(const b of B){b.t+=dt;const a=this.sp.act(b,dt,this,t)||[0,0,0];this.beat(b,dt);this.pose(b,dt,a)}}
    else if(this.sp.sim)this.sp.sim(this,dt,t);
    else{const f=this[G.kind];f.call(this,dt)}
    if(this.sp.rope)for(const b of B)this.hang(b,dt);
    this.follow(dt)}
  vert(b){return b.on?this.M.climb:-this.M.sink}
  solo(dt){const M=this.M;for(const b of this.b){b.t+=dt;const y=M.turn*(M.circle?1+.25*wob(b.t*.3,b.s):1.5*wob(b.t*.42,b.s));b.hd=(b.hd??b.s*TAU)+y*dt;const sp=M.spd*(1+.18*wob(b.t*.5,b.s+.3));this.beat(b,dt);
      const W=[Math.sin(b.hd)*sp,this.vert(b)*(M.pat=='flap'?0:1)+M.spd*.16*wob(b.t*.6,b.s+.6),Math.cos(b.hd)*sp];this.pose(b,dt,this.move(b,W,dt))}}
  // a few, loosely together
  pair(dt){this.solo2(dt)}
  solo2(dt){const M=this.M,B=this.b;const L=B[0];L.hd=(L.hd??1)+M.turn*1.4*wob(this.t*.35,.2)*dt;const F=[Math.sin(L.hd),0,Math.cos(L.hd)],X=[F[2],0,-F[0]],gap=this.G.gap??2.4;
    B.forEach((b,i)=>{b.t+=dt;this.beat(b,dt);const sp=M.spd*(1+.1*wob(b.t*.5,b.s));let W=add([F[0]*sp,this.vert(b)*.8,F[2]*sp],[0,0,0]);if(i){const a=i*2.4,off=[Math.sin(a)*gap*Math.sqrt(i)*.8,Math.cos(a*1.7)*gap*.42,-gap*.55*Math.sqrt(i)-.3*Math.cos(a)];const tgt=[0,1,2].map(k=>L.p[k]+X[k]*(off[0]+.5*wob(b.t*.5,b.s))+F[k]*off[2]+(k==1?off[1]+.35*wob(b.t*.6,b.s+.4):0));W=add(W,add(tgt,b.p,-1),.9)}else W[1]+=.3*wob(b.t*.5,.1)-b.p[1]*.1;this.pose(b,dt,this.move(b,W,dt))})}
  // each bird minds its nearest seven, and the whole flock pours along a wandering path
  path(t,o){const R=this.R,w=this.G.roam??.35;t*=w;o[0]=R*(1.15*Math.sin(t)+.45*Math.sin(t*2.3+1));o[1]=R*(.42*Math.sin(t*1.7)+.16*Math.sin(t*3.1+2));o[2]=R*(.95*Math.cos(t*1.2+.6)+.35*Math.sin(t*2.7));return o}
  flock(dt){const{M,G,b:B}=this,n=B.length,t=this.t,R=this.R,gap=G.gap??1.6,see=gap*3.2,s2=see*see,cs=see,H=509,step=n>60?4:n>20?2:1;this.odd=((this.odd??0)+1)%step;
    const head=this.gh||=new Int32Array(H),next=this.gn||=new Int32Array(n),nd=this.nd||=new Float32Array(7),ni=this.ni||=new Int32Array(7),c=[0,0,0],W=[0,0,0];head.fill(-1);const h3=(x,y,z)=>((x*73856093^y*19349663^z*83492791)>>>0)%H;
    for(let i=0;i<n;i++){const p=B[i].p,k=h3(Math.floor(p[0]/cs),Math.floor(p[1]/cs),Math.floor(p[2]/cs));next[i]=head[k];head[k]=i}
    for(let i=0;i<n;i++){const b=B[i],p=b.p,v=b.v;b.t+=dt;b.w||=[...v];if(i%step==this.odd){let m=0;const gx=Math.floor(p[0]/cs),gy=Math.floor(p[1]/cs),gz=Math.floor(p[2]/cs);
        for(let a=-1;a<2;a++)for(let e=-1;e<2;e++)for(let f=-1;f<2;f++)for(let j=head[h3(gx+a,gy+e,gz+f)];j>=0;j=next[j]){if(j==i)continue;const o=B[j].p,dx=o[0]-p[0],dy=o[1]-p[1],dz=o[2]-p[2],d=dx*dx+dy*dy+dz*dz;if(d>s2||(m==7&&d>=nd[6]))continue;let k=m<7?m++:6;while(k>0&&nd[k-1]>d){nd[k]=nd[k-1];ni[k]=ni[k-1];k--}nd[k]=d;ni[k]=j}
        let sx=0,sy=0,sz=0,ax=0,ay=0,az=0,cx=0,cy=0,cz=0;for(let k=0;k<m;k++){const o=B[ni[k]],l=Math.sqrt(nd[k])+1e-3,q=Math.max(0,gap/l-1)/l;sx-=(o.p[0]-p[0])*q;sy-=(o.p[1]-p[1])*q;sz-=(o.p[2]-p[2])*q;ax+=o.v[0];ay+=o.v[1];az+=o.v[2];cx+=o.p[0];cy+=o.p[1];cz+=o.p[2]}
        const S=M.spd*(G.sep??1.6),A=G.ali??.75,C=(G.coh??.22)*M.spd/gap,q=m||1;let wx=v[0]+sx*S,wy=v[1]+sy*S,wz=v[2]+sz*S;if(m){wx+=(ax/q-v[0])*A+(cx/q-p[0])*C;wy+=(ay/q-v[1])*A+(cy/q-p[1])*C;wz+=(az/q-v[2])*A+(cz/q-p[2])*C}
        this.path(t-b.s*(G.string??0),c);const hx=c[0]-p[0],hy=c[1]-p[1],hz=c[2]-p[2],hl=Math.hypot(hx,hy,hz)||1,hk=(G.home??.5)*M.spd*Math.min(1,hl/(R*(G.near??1)))/hl,N=(G.nerve??.12)*M.spd;
        wx+=hx*hk+wob(t*.9,b.s)*N;wy=(wy+hy*hk)*(G.flat??.85)+wob(t*1.1,b.s+.3)*N*.6;wz+=hz*hk+wob(t*.8,b.s+.7)*N;const l=Math.hypot(wx,wy,wz)||1;b.w[0]=wx/l;b.w[1]=wy/l;b.w[2]=wz/l}
      this.beat(b,dt);const sp=M.spd*(1+.12*wob(t*.4,b.s));W[0]=b.w[0]*sp;W[1]=b.w[1]*sp+this.vert(b)*.5;W[2]=b.w[2]*sp;this.pose(b,dt,this.move(b,W,dt))}}
  // geese: every bird off the last one's wingtip, beating a little behind it
  vee(dt){const{M,G,b:B}=this,L=B[0],g=G.gap??2.1;L.hd=(L.hd??.6)+M.turn*wob(this.t*.22,.3)*dt;
    B.forEach((b,i)=>{b.t+=dt;const arm=i==0?0:(i&1?1:-1),k=Math.ceil(i/2),lead=i<3?L:B[i-2];const f=nrm([Math.sin(lead.hd??L.hd),0,Math.cos(lead.hd??L.hd)]),x=[f[2],0,-f[0]];let W;
      if(!i)W=[f[0]*M.spd,M.spd*.10*wob(b.t*.4,.2)-b.p[1]*.05,f[2]*M.spd];else{const tg=add(add(add(lead.p,x,arm*g*.92),f,-g*(G.back??.62)),[0,1,0],.10+.18*wob(b.t*.45,b.s));const e=add(tg,b.p,-1);W=add([lead.v[0],lead.v[1],lead.v[2]],e,.9);b.hd=Math.atan2(b.v[0],b.v[2]);
        const want=lead.ph-(G.wave??.18),d=want-b.ph,w=d-Math.round(d);b.fm=1+clamp(w*1.6,-.35,.35);if(G.copy){b.force=null;if(b.on!==lead.on){b.lagT=(b.lagT||0)+dt;if(b.lagT>(G.copy)){b.on=lead.on;b.left=99;b.wait=99;b.lagT=0}}else{b.lagT=0;b.left=99;b.wait=99}}}
      this.beat(b,dt);this.pose(b,dt,this.move(b,W,dt))})}
  // vultures: round and up a column of warm air, peel off, come back in underneath
  kettle(dt){const{M,G,b:B}=this,H=G.high??9,rad=G.r??3.4;B.forEach((b,i)=>{b.t+=dt;b.y??=(i+.5)/B.length*H;b.a??=b.s*TAU;b.rr??=rad*(.75+.6*b.s);const w=M.spd/b.rr;b.y+=dt*(M.rise??.32);let tr=b.rr;if(b.y>H){b.y-=H;b.p[1]-=H;b.a=this.r()*TAU;b.p=[Math.sin(b.a)*rad*3,b.p[1],Math.cos(b.a)*rad*3]}
      const r=Math.hypot(b.p[0],b.p[2]);const out=nrm([b.p[0],0,b.p[2]]),tan=[out[2],0,-out[0]];const W=[0,1,2].map(k=>tan[k]*M.spd-out[k]*(r-tr)*.9);W[1]=(b.y-H/2-b.p[1])*.8+.06*wob(b.t*.7,b.s);b.roll=(M.rock||0)*wob(b.t*1.5,b.s);this.beat(b,dt);this.pose(b,dt,this.move(b,W,dt))})}
  // trains and long bodies: a rope that remembers where the bird has been
  hang(b,dt){const o=this.sp.rope,N=ROPE,seg=o.len/(N-1)*b.sc;const A=add(add(add(b.p,b.F,(o.z??-.3)*b.sc),b.U,(o.y??0)*b.sc),[0,1,0],b.h),back=[-b.F[0],-b.F[1],-b.F[2]];if(!b.rope||len3(add(b.rope[0],A,-1))>3){b.rope=Array.from({length:N},(_,i)=>add(A,back,seg*i));b.rp=b.rope.map(p=>[...p])}
    const R=b.rope,P=b.rp;let dir=back;const dmp=Math.exp(-dt*(o.drag??220));P[0]=R[0];R[0]=A;for(let i=1;i<N;i++){const p=R[i],v=add(p,P[i],-1);P[i]=[...p];const x=i/N;let q=add(p,v,dmp);q[1]-=(o.grav??.5)*dt*x;const s=(o.flow??.35)*dt*x*1.6;q=add(q,[wob(this.t*2.1-x*4,b.s),wob(this.t*2.6-x*5,b.s+.4),wob(this.t*1.9-x*4,b.s+.8)],s);let d=nrm(add(q,R[i-1],-1));const st=Math.max(.05,(o.stiff??.5)*Math.pow(1-x,2));d=nrm(add([d[0]*(1-st),d[1]*(1-st),d[2]*(1-st)],dir,st));R[i]=add(R[i-1],d,seg);dir=d}
    const f=this.rope,k=b.i*N*4;for(let i=0;i<N;i++){f[k+i*4]=R[i][0];f[k+i*4+1]=R[i][1];f[k+i*4+2]=R[i][2]}}
  follow(dt){const B=this.b,G=this.G,n=G.look??B.length;let c=[0,0,0],v=[0,0,0];for(let i=0;i<n;i++){c=add(c,B[i].p,1/n);v=add(v,B[i].v,1/n)}
    if(G.still){this.cam=G.still===true?[0,0,0]:G.still;this.cv=[0,0,0];return}
    if(!this.camOk){this.cam=c;this.cv=v;this.camOk=1}const k=1-Math.exp(-dt*(n==1?3:1.6)),k2=1-Math.exp(-dt*(G.tight??(n==1?4.5:2.4))),ky=1-Math.exp(-dt*(G.tight??1.5)*.55);this.cv=add(this.cv,add(v,this.cv,-1),k);const e=add(add(c,this.cam,-1),[0,0,0]);this.cam=add(this.cam,[this.cv[0],this.cv[1]*(G.ty??.6),this.cv[2]],dt);this.cam=add(this.cam,[e[0]*k2,e[1]*ky,e[2]*k2]);
    const hd=Math.atan2(this.cv[0],this.cv[2]);if(this.yaw==null)this.yaw=hd;let d=hd-this.yaw;d-=Math.round(d/TAU)*TAU;this.yaw+=d*(1-Math.exp(-dt*(G.chase??.9)))}
  write(){const f=this.inst;this.b.forEach((b,i)=>{const o=i*16;f[o]=b.p[0];f[o+1]=b.p[1]+b.h;f[o+2]=b.p[2];f[o+3]=b.sc;f.set(b.q,o+4);f[o+8]=b.ph%64;f[o+9]=clamp(b.amp,0,1.2);f[o+10]=clamp(b.fold);f[o+11]=b.turn;f[o+12]=b.sp;f[o+13]=b.s;f[o+14]=i;f[o+15]=clamp(b.h,-.2,.2)});return f}
}

// the same bending wing as the shader, for anything that has to know where the wing is
const wingPoint=(sp,a,b,ph,amp)=>{const K=sp.flap,df=K.df,st=p=>{p-=Math.floor(p);if(p<df){const k=p/df,l=Math.sin(Math.PI*Math.pow(k,.85));return[Math.cos(Math.PI*k),l*l,0]}const k=(p-df)/(1-df),w=Math.sin(Math.PI*Math.pow(k,.72));return[-Math.cos(Math.PI*k),0,w*w]};
  const at=q=>{const s=st(ph-K.lag*Math.max(q,0)-(K.lagc??.05)*b),gl=(K.dih??4)+(K.dih2??4)*q*Math.abs(q),be=lerp(K.down,K.up,.5+.5*s[0]);return(lerp(gl,be,amp)+amp*((K.flex??14)*s[1]*q*q-(K.droop??18)*s[2]*ss(.25,1,q)))*Math.PI/180};let x=0,y=0;const s0=st(ph-K.lag*Math.max(a,0));const f=1-(K.tuck??.3)*.35*amp*s0[2]*ss(.2,1,a);const A=a*f,B=b+(1-f)*a*.9+(K.sweep??.1)*s0[0]*a*amp;for(let i=0;i<5;i++){const an=at((i+.5)*A/5);x+=A/5*Math.cos(an);y+=A/5*Math.sin(an)}const an=at(A),tw=amp*(-(K.tw??16)*s0[1]+(K.twu??14)*s0[2])*Math.PI/180*(.25+.75*A);return[x+(sp.wing.x??.05)-Math.sin(an)*Math.sin(tw)*-B,y+(sp.wing.y??.02)-Math.cos(an)*Math.sin(tw)*B,(sp.wing.z??.05)-Math.cos(tw)*B]};

// the same bird on its own, for a closer look
const alone=sp=>{const s=sp.solo||{};return[{...sp,move:{...sp.move,...s.move}},{kind:'solo',n:1,still:0,look:1,q:undefined,cam:undefined,warm:5,tight:undefined,rad:2,...s}]};
