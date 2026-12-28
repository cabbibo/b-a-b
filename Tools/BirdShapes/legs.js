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

// The two bones you see , in shares of the standing height ( the more over 1 , the more bent it stands ) , and where the
// legs go in flight: 0 back under the tail , 1 trailing out behind , 2 folded up against the belly.
const LEGS={Heron:[.54,.50,1],Crane:[.54,.50,1],Flamingo:[.53,.51,1],SnowGoose:[.70,.50,0],Duck:[.70,.50,0],Pelican:[.70,.52,0],Albatross:[.70,.52,0],Condor:[.72,.48,0],Lammergeier:[.72,.52,0],Peacock:[.62,.55,0],
  BarnOwl:[.72,.60,0],Raven:[.70,.60,2],Kestrel:[.72,.58,0],Peregrine:[.72,.58,0]};
for(const n of 'Cathedral Skipper Morpho Glasswing Luna'.split(' '))LEGS[n]=[.62,.58,2];
for(const n of 'Starling Finch Swallow Ruby Kingfisher Woodpecker Quetzal Macaw Cockatoo Quail Swift Nightjar'.split(' '))LEGS[n]=[.73,.62,2];
for(const n of ['Dove','Tern'])LEGS[n]=[.73,.62,0];
const legsOf=g=>LEGS[g.id]||[.66,.60,g.stand.trail==1?1:0];

// How each gets into the air: 0 leaps , 1 springs straight up , 2 drops off , 3 runs , 4 lifts. Then seconds of crouch , speed of the push , how steep , how many steps
const TAKEOFF={Heron:[0,0.46,2.6,38,7],Crane:[3,0.3,2.2,30,4],Flamingo:[3,0.25,2.2,20,7],SnowGoose:[3,0.3,2.4,20,9],Duck:[1,0.13,3.4,72,7],Pelican:[3,0.35,2.4,20,8],Albatross:[3,0.4,2.4,15,11],Condor:[3,0.42,2.4,20,7],Lammergeier:[3,0.36,2.4,25,5],Peacock:[0,0.3,3.0,48,7],BarnOwl:[0,0.2,2.3,42,7],Raven:[0,0.17,2.5,40,7],Kestrel:[2,0.2,1.6,10,7],Peregrine:[2,0.2,1.6,10,7],Swallow:[2,0.1,1.3,10,7],Swift:[2,0.1,1.3,10,7],Tern:[0,0.13,1.8,35,7],Starling:[1,0.1,2.1,64,7],Finch:[1,0.07,1.7,62,7],Kingfisher:[2,0.1,1.6,10,7],Woodpecker:[2,0.12,1.6,10,7],Quetzal:[2,0.16,1.6,10,7],Dove:[1,0.12,2.5,66,7],Macaw:[0,0.18,2.2,35,7],Cockatoo:[0,0.17,2.2,40,7],Quail:[1,0.07,2.8,68,7],Nightjar:[1,0.1,1.6,55,7],Ruby:[4,0.16,0.6,80,7],Cathedral:[4,0.14,0.6,70,7],Skipper:[4,0.14,0.6,70,7],Morpho:[4,0.14,0.6,70,7],Glasswing:[4,0.14,0.6,70,7],Luna:[4,0.14,0.6,70,7]};
const takeOff=g=>TAKEOFF[g.id]||[0,.14,2,42,7];
