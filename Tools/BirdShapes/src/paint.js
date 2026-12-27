// Every surface is painted by code into one small canvas per bird: feathers barb by barb,
// bodies dab by dab, butterfly wings vein by vein.
const TAU=Math.PI*2, clamp=(x,a=0,b=1)=>x<a?a:x>b?b:x, lerp=(a,b,t)=>a+(b-a)*t, ss=(a,b,x)=>{x=clamp((x-a)/(b-a));return x*x*(3-2*x)};
const rng=s=>()=>{s|=0;s=s+0x6D2B79F5|0;let t=Math.imul(s^s>>>15,1|s);t=t+Math.imul(t^t>>>7,61|t)^t;return((t^t>>>14)>>>0)/4294967296};
const hex=c=>Array.isArray(c)?c:c.length<5?[1,2,3].map(i=>parseInt(c[i]+c[i],16)):[1,3,5].map(i=>parseInt(c.slice(i,i+2),16)), css=(c,a=1)=>`rgba(${c[0]|0},${c[1]|0},${c[2]|0},${a})`;
const mixc=(a,b,t)=>{a=hex(a);b=hex(b);return[0,1,2].map(i=>lerp(a[i],b[i],clamp(t)))};
const lum=(c,k)=>k>0?mixc(c,[255,255,255],k):mixc(c,[0,0,0],-k);
// colour along stops [[0,'#..'],[1,'#..']]
const ramp=(st,x)=>{if(x<=st[0][0])return hex(st[0][1]);for(let i=1;i<st.length;i++)if(x<=st[i][0])return mixc(st[i-1][1],st[i][1],(x-st[i-1][0])/(st[i][0]-st[i-1][0]));return hex(st[st.length-1][1])};

class Paint{
  constructor(size,seed){this.S=size;this.r=rng(seed*7919+13);const c=this.c=document.createElement('canvas');c.width=c.height=size;const g=this.g=c.getContext('2d');g.lineCap=g.lineJoin='round';
    this.box([.9,.875,.1,.125],()=>{g.fillStyle='#fff';g.fillRect(-1,-1,3,3)});}
  // draw in 0..1 inside a rectangle of the canvas
  box(R,fn){const g=this.g,S=this.S;g.save();g.beginPath();g.rect(R[0]*S,R[1]*S,R[2]*S,R[3]*S);g.clip();g.translate(R[0]*S,R[1]*S);g.scale(R[2]*S,R[3]*S);fn(g,R[2]*S,R[3]*S);g.restore();return R}
  // eight feather cells across the top half. o: stops along the vane, bars, edge, shaft
  feather(i,o){const R=[i/8,0,1/8,.5],r=this.r,su=o.shaft??.5;
    return this.box(R,(g,w,h)=>{const col=typeof o.c==='function'?o.c:(v,u)=>ramp(o.c,v);const N=Math.round(h*.55);for(let k=0;k<32;k++){g.fillStyle=css(hex(col(k/31,0,r)));g.fillRect(-.1,k/32-.01,1.2,.05)}
      for(let k=0;k<=N*1.15;k++){const v=1.12-k/N*1.12;for(const s of[-1,1]){const e=s<0?0:1,uu=s<0?-1:1,j=(r()-.5)*(o.jit??.16);
        let c=col(clamp(v),uu*.6,r);c=lum(c,j);g.strokeStyle=css(c);g.lineWidth=2.6/Math.min(w,h);g.beginPath();g.moveTo(su,v-.05);g.quadraticCurveTo(lerp(su,e,.5),v-.035,e+uu*.05,v+(o.sweep??.05));g.stroke()}}
      if(o.bars)for(const b of o.bars){const[v,bw,c,al=1,ch=.02]=b;for(let k=0;k<=24;k++){const u=k/24,d=Math.abs(u-su)*2;g.fillStyle=css(hex(c),al*(.8+.2*r()));g.fillRect(u-.03,v-bw/2+ch*d+(r()-.5)*.008,.07,bw*(1+(r()-.5)*.25))}}
      o.draw?.(g,w,h,r);
      if(o.edge){const[c,ew=.12,al=.9]=o.edge;g.strokeStyle=css(hex(c),al);for(let k=0;k<h*.5;k++){const v=k/(h*.5),j=ew*(.6+r()*.8);g.lineWidth=1.4/h;g.beginPath();g.moveTo(0,v);g.lineTo(j,v-.02);g.moveTo(1,v);g.lineTo(1-j,v-.02);g.stroke()}g.fillStyle=css(hex(c),al);g.fillRect(0,1-ew*.28,1,1)}
      const sh=g.createLinearGradient(0,0,1,0);sh.addColorStop(0,'rgba(0,0,0,.16)');sh.addColorStop(.25,'rgba(0,0,0,0)');sh.addColorStop(su,'rgba(255,255,255,.08)');sh.addColorStop(1,'rgba(0,0,0,.13)');g.fillStyle=sh;g.fillRect(0,0,1,1);
      const ro=g.createLinearGradient(0,0,0,1);ro.addColorStop(0,'rgba(0,0,0,.28)');ro.addColorStop(.3,'rgba(0,0,0,0)');g.fillStyle=ro;g.fillRect(0,0,1,1);
      const sc=o.quill??lum(col(.4,0,r),-.35);g.fillStyle=css(hex(sc),.9);g.beginPath();g.moveTo(su-.045,0);g.lineTo(su+.045,0);g.lineTo(su+.008,.97);g.lineTo(su-.008,.97);g.fill()})}
  // body feathers. col(z,t,r): z is the real place along the body, t 0 back to 1 belly
  plumage(o){const R=o.R||[0,.5,1,.375],r=this.r,{z0,z1}=o;
    return this.box(R,(g,w,h)=>{const at=(v,u)=>o.c(lerp(z0,z1,v),Math.abs(u-.5)*2,r,u<.5?-1:1);
      const rows=o.rows??34;for(let i=rows+1;i>=-1;i--){const v=i/rows,z=lerp(z0,z1,v),k=(o.size?.(z)??1),dh=1.9/rows*k*1.25,n=Math.round((o.cols??26)/Math.sqrt(k));
        for(let j=-1;j<=n+1;j++){const u=(j+(i%2)*.5)/n+(r()-.5)*.012,vv=v+(r()-.5)*.35/rows;const c=lum(at(clamp(vv+dh*.3),((u%1)+1)%1),(r()-.5)*(o.jit??.14));const dw=1.35/n;
          if(o.solid){g.fillStyle=css(c);g.beginPath();g.ellipse(u,vv,dw*.8,dh*1.1,0,0,TAU);g.fill();continue}
          const q=g.createLinearGradient(0,vv-dh*.6,0,vv+dh);q.addColorStop(0,css(lum(c,-.10)));q.addColorStop(.75,css(c));q.addColorStop(1,css(lum(c,o.rim??.10)));g.fillStyle=q;
          g.beginPath();g.moveTo(u-dw*.5,vv-dh*.6);g.lineTo(u+dw*.5,vv-dh*.6);g.bezierCurveTo(u+dw*.62,vv+dh*.4,u+dw*.3,vv+dh,u,vv+dh);g.bezierCurveTo(u-dw*.3,vv+dh,u-dw*.62,vv+dh*.4,u-dw*.5,vv-dh*.6);g.fill();
          if(o.scale){g.strokeStyle=css(hex(o.scale[0]),o.scale[1]);g.lineWidth=1.6/h;g.stroke()}
          if(h>240){g.strokeStyle=css(lum(c,-.3),.22);g.lineWidth=1/w;g.beginPath();g.moveTo(u,vv);g.lineTo(u,vv+dh*.85);g.stroke()}}}
      o.over?.(g,w,h,r)})}
  misc(i,fn){return this.box([i*.1125,.875,.1125,.125],fn)}
}
// smooth line through points, for veins, tendrils and lead lines
const curve=(g,p,close)=>{g.beginPath();g.moveTo(p[0][0],p[0][1]);const n=p.length,at=i=>close?p[(i+n)%n]:p[clamp(i,0,n-1)];for(let i=0;i<(close?n:n-1);i++){const a=at(i-1),b=at(i),c=at(i+1),d=at(i+2);g.bezierCurveTo(b[0]+(c[0]-a[0])/6,b[1]+(c[1]-a[1])/6,c[0]-(d[0]-b[0])/6,c[1]-(d[1]-b[1])/6,c[0],c[1])}if(close)g.closePath()};
