// Which of the fifty go into the game, and the few extra numbers the page never needed:
// real size, how it stands, how it holds its wings when it sits.
// Angles are degrees. Lengths are in half wingspans, like everything else here.
const pick=n=>BIRDS.find(b=>b.name==n);
const ravenPaint=P=>{const f=(a,b)=>({c:[[0,a],[.55,b],[1,'#08080c']],shaft:.32,jit:.22,edge:['#3a4468',.10,.35]});
  P.feather(0,f('#23232c','#121219'));P.feather(1,f('#262a3a','#14151f'));for(const i of[2,3,4])P.feather(i,{c:[[0,'#1a1c2a'],[1,'#2a2f48']],jit:.22,edge:['#56618f',.12,.45]});P.feather(5,{c:[[0,'#2a2a30'],[1,'#1c1c22']]});P.feather(6,f('#23242f','#13131b'));
  P.plumage({z0:.44,z1:-.36,rows:44,cols:30,jit:.2,rim:.16,size:z=>z>.2?.8:1,c:(z,t,r)=>mixc('#1b1d2b','#0e0e15',t*.8+r()*.2)})};
// Small feathers wrapped round the arm bones, so the front edge of the wing reads as feathers close up.
// rad: thickness of the arm from shoulder to tip. top and under: which painted feathers.
const sleeve=(B,{rad,top=4,under=5,flat=.62,mat=0,n=26})=>{ if(!B.q)return;const m=B.q>1?n:Math.round(n*.55);
  for(const side of[1,-1])for(const[a0,a1,c,rows]of[[Math.PI*1.12,.10,top,2],[-Math.PI*.96,-.02,under,2]])for(let r=rows-1;r>=0;r--)for(let i=0;i<m;i++){
    const s=(i+(r%2)*.5)/m*2.8+.0,R=spline(rad,clamp(s/2.85)),w=2.8/m*.85,V=B.q>1?[0,.3,.6,.85,1]:[0,.5,1],seed=B.r(),A=lerp(a0,a1,r*.36),Z=lerp(a0,a1,r*.36+.64);let p;
    for(const v of V){const a=lerp(A,Z,v),k=1.06+.16*v+.05*r+.03*(i%2),h=w*vane(.6,.8)(v),e=[-1,1].map(u=>B.vert(5,side,v,u,[s+u*h+v*w*.9,a,R*k,R*flat*k],[0,0,0,0],uvIn(cell(c),.5+u*.45,.01+.98*v),mat,seed));if(p)B.quad(p[0],p[1],e[0],e[1]);p=e}}};
const owl=pick('Barn owl');
const GAME=[
 {id:'Cathedral',from:pick('Cathedral'),title:'Cathedral butterfly',wingspan:.34,flaps:2.4,speed:1.6,hover:12,land:18,
  stand:{hip:[.02,-.03,.02],pitch:8,wings:-86,wrap:0,toe:0,fold:0,open:.55,level:0,turn:0,neck:[0,.12,.14]},legs:{len:.10,r:.0035,toe:.02,col:'#2b1a12',mat:1,hind:0}},
 {id:'Ruby',from:pick('Ruby'),title:'Ruby hummingbird',wingspan:.30,flaps:11,speed:5,hover:46,
  stand:{hip:[.03,-.07,-.10],pitch:44,wings:12,wrap:78,toe:0.26,fold:1,turn:60,restless:.7,neck:[.03,.16,.30]},legs:{len:.09,r:.006,toe:.035,col:'#2a2020',thigh:.022,thighCol:'#e9e2d4'}},
 {id:'Starling',from:{...pick('Murmuration'),mats:[{irid:.9,hue:.50,gloss:.5,thru:.2},{irid:1.5,hue:.52,gloss:.55}]},title:'Starling',wingspan:.62,flaps:5.2,speed:9,hover:34,
  stand:{hip:[.045,-.06,-.09],pitch:44,wings:4,wrap:82,toe:.26,fold:1,restless:.62,neck:[.02,.18,.32]},legs:{len:.20,r:.0095,toe:.075,col:'#a5623f',thigh:.040}},
 {id:'Kestrel',from:pick('Windhover'),title:'Kestrel',wingspan:.95,flaps:3.4,speed:7,glides:1,glide:[1,2.5],hover:26,
  stand:{hip:[.035,-.045,-.09],pitch:58,wings:8,wrap:86,toe:0.24,fold:1,neck:[.02,.15,.25]},legs:{len:.15,r:.0085,toe:.055,col:'#e0b030',thigh:.034,thighCol:'#d59a63'}},
 {id:'BarnOwl',from:{...owl,build(B){const arm=B.arm;B.arm=function(r,o){arm.call(this,r,{...o,cell:SOLID,col:'#f1ddb8'});sleeve(this,{rad:r})};owl.build(B)}},title:'Barn owl',wingspan:1.15,flaps:1.9,speed:5,hover:36,
  stand:{hip:[.045,-.05,-.13],pitch:70,wings:6,wrap:84,toe:0.20,fold:1,turn:150,restless:3,neck:[.02,.07,.17]},legs:{len:.15,r:.011,toe:.055,col:'#f0dfc2',thigh:.050,thighCol:'#fbf1de'}},
 {id:'Raven',from:{...pick('Grey raven'),name:'Raven',tex:512,under:['#1c1d2a',.3],
   mats:[{irid:.55,hue:.42,gloss:.5,thru:.10,rim:.6},{irid:.7,hue:.44,gloss:.5,rim:.5}],paint:ravenPaint,
   build(B){wings(B,{p:{n:10,ang:[80,46,6],len:[.34,.45,.40],w:[.052,.047,.030],curl:[.05,.14,.20],tip:.78,base:.45},s:{n:12,len:[.32,.34],w:.052},cov:[[.56,2],[.36,3],[.22,4]]});
     B.tail({n:12,ang:[4,26],len:[.42,.27],w:.046,cell:cell(6),prof:vane(.78,.6)});
     torso(B,{zf:.38,hr:.078,hy:.03,nz:.2,nr:.084,bz:.05,br:.112,hz:-.15,hw:.072,zt:-.34,mat:1,eye:{r:.0125},beak:{len:.135,h:.036,w:.027,hook:.5,pow:.5,c:['#17161b','#0c0b0e']}});
     const n=[0,16,44][B.q];for(let i=0;i<n;i++){const k=i/n,a=(i%5-2)*.34,z=.30-k*.16,N=nrm([Math.sin(a),-Math.cos(a),.25]);B.dab([N[0]*.066,.026+N[1]*.068,z],[N[0]*.092,.020+N[1]*.100,z-.075],.011,N,{cell:cell(3),mat:1,hw:.9-.7*k,prof:vane(.3,.7)})}}},
  title:'Raven',wingspan:1.35,flaps:2.4,speed:8,hover:36,
  stand:{hip:[.045,-.055,-.09],pitch:45,wings:8,wrap:84,toe:0.26,fold:1,neck:[.02,.15,.27]},legs:{len:.20,r:.011,toe:.070,col:'#141318',thigh:.044}},
 {id:'SnowGoose',from:pick('Snow geese'),title:'Snow goose',wingspan:1.7,flaps:2.7,speed:11,hover:30,
  stand:{hip:[.055,-.075,-.06],pitch:10,wings:6,wrap:80,toe:0.25,fold:1,raise:72,neck:[.02,.24,.60]},legs:{len:.20,r:.012,toe:.085,col:'#d9707a',thigh:.040,web:1}},
 {id:'Condor',from:pick('Condor'),title:'Condor',wingspan:3.0,flaps:1.0,speed:8,hover:34,
  stand:{hip:[.062,-.085,-.07],pitch:33,wings:6,wrap:86,toe:0.20,fold:1,raise:26,restless:3,neck:[.0,.15,.275]},legs:{len:.175,r:.0155,toe:.078,col:'#a89f9a',thigh:.072}},
 {id:'Swallow',from:{...pick('Barn swallow'),name:'Swallow',rope:null,under:['#a89f98',.35],mats:[{irid:.35,hue:.36,gloss:.4,thru:.25},{irid:.28,hue:.36,gloss:.4}],
   build(B){wings(B,{p:{n:9,ang:[84,54,26],len:[.24,.42,.60],w:[.04,.038,.026],si:.10,tip:.45,curl:[.03,.06,.12]},s:{n:9,len:[.21,.22],w:.04},cov:[[.55,2],[.34,3],[.2,4]],lining:null});
     // the page hangs the long streamers from a rope; here they are simply the outer tail feathers
     B.tail({n:12,ang:[5,27],len:x=>.17+.12*x+.40*Math.pow(x,7),w:x=>lerp(.027,.021,x*x),cell:cell(6),prof:vane(.5,.7)});
     torso(B,{zf:.38,hr:.068,hy:.028,nz:.2,nr:.066,ny:.02,bz:.05,br:.088,hz:-.14,hw:.055,zt:-.33,mat:1,eye:{r:.013},beak:{len:.04,h:.020,w:.032,c:['#1a1617']}})}},
  title:'Swallow',wingspan:.52,flaps:4.6,speed:11,hover:34,
  stand:{hip:[.025,-.045,-.08],pitch:34,wings:6,wrap:82,toe:.22,fold:1,restless:.7,neck:[.015,.14,.24]},legs:{len:.085,r:.006,toe:.035,col:'#2a2022',thigh:.022,thighCol:'#ecd2b4'}},
 // not on the page: a grey heron, made from the same parts
 {id:'Heron',from:{id:61,name:'Heron',wing:{L:[.22,.25,.15],open:[18,-14,6],x:.055,y:.03,z:.02},
   flap:{up:40,down:-34,df:.58,lag:.12,droop:26,flex:20,tuck:.32,tw:14,twu:15,sweep:.09,dih:2,dih2:-5,camber:.6},move:{pat:'flapglide',beats:[8,16],glide:[.8,1.8],bob:.09,heavy:.42},
   tail:{z:-.27},mats:[{thru:.55,rim:.4},{rim:.45}],
   paint(P){P.feather(0,{c:[[0,'#3a3f4b'],[1,'#1f222b']],shaft:.32,edge:['#5b6473',.08,.4]});P.feather(1,{c:[[0,'#5a6474'],[.5,'#3d4452'],[1,'#2a2e39']],edge:['#8b97a8',.10,.5]});for(const i of[2,3])P.feather(i,{c:[[0,'#7c8898'],[1,'#97a3b1']],edge:['#c9d1d9',.12,.6]});P.feather(4,{c:[[0,'#95a1af'],[1,'#b2bcc7']],edge:['#dfe4e8',.12,.6]});P.feather(5,{c:[[0,'#8e98a5'],[1,'#a5aeb9']]});P.feather(6,{c:[[0,'#808c9b'],[1,'#99a5b2']],edge:['#c4ccd5',.1,.5]});P.feather(7,{c:[[0,'#d8dde1'],[1,'#fbfbf8']],jit:.08});
     P.plumage({z0:.74,z1:-.36,rows:50,cols:26,jit:.08,c:(z,t,r)=>{if(z>.60){if(t<.40&&z<.72)return z>.655&&t<.22?hex('#f3f1ea'):hex('#1a1c25');return hex('#f6f4ee')}if(z>.20){if(t>.80&&r()<.55)return hex('#23262f');return mixc('#f1efe8','#b9c0c6',ss(.34,.16,z)*(1-t))}if(t>.62)return r()<.16?hex('#2a2d37'):hex('#eceae4');return mixc('#8693a2','#a3aeba',r())}})},
   build(B){wings(B,{p:{n:10,ang:[82,48,8],len:[.32,.45,.40],w:[.054,.048,.032],curl:[.05,.13,.20],tip:.72},s:{n:15,len:[.35,.36],w:.052},cov:[[.55,2],[.38,3],[.24,4]]});
     B.tail({n:10,ang:18,len:.19,w:.040,cell:cell(6),prof:vane(.8,.7)});
     torso(B,{zf:.72,hr:.043,hy:.03,neck:longneck({nr:.027,nz1:.56,y1:.022,nz2:.42,y2:.010,nz3:.29,y3:-.004}),nz:.23,nr:.062,ny:-.010,bz:.03,br:.106,by:-.02,hz:-.16,hw:.072,zt:-.34,mat:1,head:[.3,.64],eye:{r:.0085,ring:'#f0c93a',rs:1.45},beak:{len:.185,h:.024,w:.018,pow:.85,c:['#e2a63a','#b9802a']}});
     // the long black crest, and loose plumes on the breast
     for(const s of[1,-1])B.dab([s*.012,.066,.665],[s*.030,.040,.50],.0075,[s*.3,1,0],{col:'#14161e',mat:1,hw:1,bow:.012,prof:vane(.2,.9)});
     const n=[0,14,34][B.q];for(let i=0;i<n;i++){const k=i/n,a=(i%5-2)*.26,N=nrm([Math.sin(a),-Math.cos(a),.2]);B.dab([N[0]*.045,-.008+N[1]*.050,.27-k*.12],[N[0]*.085,-.022+N[1]*.105,.17-k*.14],.0085,N,{cell:cell(7),mat:1,prof:vane(.2,.8)})}}},
  title:'Grey heron',wingspan:1.85,flaps:1.9,speed:8,hover:30,
  stand:{hip:[.035,-.055,-.10],pitch:34,wings:5,wrap:82,toe:.18,fold:1,raise:52,drawn:1,trail:1,restless:4,turn:50,neck:[-.002,.20,.60]},legs:{len:.50,r:.0095,toe:.095,col:'#8a7a4c',thigh:.034,thighCol:'#aab3bd'}},
];
