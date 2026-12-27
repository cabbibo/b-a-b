// Standing legs. Drawn hanging straight down from the hip, so the game can swing them back in flight
// and put them under the bird when it stands. Every bird gets a pair; "stand" says how long and thick.
const STAND={now:null};
const swingLegs=(B,o)=>{ if(!B.q&&!o.far)return;
  const{len:L=.16,r=.010,col='#2a2422',mat=6,toe=.06,thigh,thighCol,thighCell,hind=1,web=0}=o,keep=B.into;B.into=B.body;
  const put=(p,n,uv,c,m,w=0)=>B.vert(7,S,0,0,[p[0],p[1],p[2],w],[n[0],n[1],n[2],0],uv,m,.5,c);let S=1;
  const tube=(P,R,c,m,cellR)=>{const n=B.q>1?8:5,M=B.q>1?9:4;let q;for(let i=0;i<=M;i++){const x=i/M,at=spline(P,x),a=spline(P,x-.05),b=spline(P,x+.05);let t=nrm([b[0]-a[0],b[1]-a[1],b[2]-a[2]]);let s=nrm(Math.abs(t[0])>.8?[0,t[2],-t[1]]:[1-t[0]*t[0],-t[0]*t[1],-t[0]*t[2]]);const w=crs(t,s),rr=along(R,x),e=[];for(let j=0;j<=n;j++){const g=j/n*TAU,N=[0,1,2].map(k=>s[k]*Math.cos(g)+w[k]*Math.sin(g));e.push(put([0,1,2].map(k=>at[k]+N[k]*rr),N,uvIn(cellR||SOLID,j/n,x),c,m))}if(q)for(let j=0;j<n;j++)B.quad(q[j],q[j+1],e[j],e[j+1]);q=e}};
  for(S of[1,-1]){
    const an=[0,-L*.50,-L*.20],ft=[0,-L+r*.8,0];
    tube([[0,L*.10,0],[0,-L*.2,-L*.07],an,[0,-L*.76,-L*.09],ft],[r*1.25,r*1.1,r*1.15,r*.95,r*1.05],col,mat);
    if(thigh)tube([[0,L*.30+thigh*.4,L*.02],[0,L*.02,-L*.01],[0,-L*.24,-L*.10],[0,-L*.46,-L*.18]],[thigh*.7,thigh,thigh*.66,r*1.3],thighCol,1,thighCell||(thighCol?null:[.02,.80,.96,.06]));
    const T=[[-.42,1],[0,1.18],[.42,1]];for(const[a,k]of T){const d=[Math.sin(a),0,Math.cos(a)],l=toe*k;tube([[ft[0],ft[1],ft[2]],[d[0]*l*.4,ft[1]+r*.55,d[2]*l*.4],[d[0]*l*.8,ft[1]-r*.1,d[2]*l*.8],[d[0]*l*1.02,ft[1]-r*1.2,d[2]*l*1.02]],[r*.85,r*.8,r*.6,r*.12],col,mat)}
    if(hind)tube([ft,[0,ft[1]+r*.3,-toe*.35],[0,ft[1]-r*1.2,-toe*.68]],[r*.8,r*.6,r*.12],col,mat);
    if(web){const N=[0,1,0];const c=put([0,ft[1],0],N,uvIn(SOLID,.5,.5),col,mat);let p=null;for(let i=0;i<=8;i++){const a=(i/8-.5)*.9,l=toe*(1.05-.14*Math.sin(Math.abs(i/8*2-1)*Math.PI));const e=put([Math.sin(a)*l,ft[1]-r*.3,Math.cos(a)*l],N,uvIn(SOLID,.5,.5),col,mat);if(p!=null)B.into.push(c,p,e);p=e}}
  }B.into=keep};
