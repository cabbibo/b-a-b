// Which of the fifty go into the game, and the few extra numbers the page never needed:
// real size, how it stands, how it holds its wings when it sits.
// Angles are degrees. Lengths are in half wingspans, like everything else here.
const pick=n=>BIRDS.find(b=>b.name==n);
const ravenPaint=P=>{const f=(a,b)=>({c:[[0,a],[.55,b],[1,'#08080c']],shaft:.32,jit:.22,edge:['#3a4468',.10,.35]});
  P.feather(0,f('#23232c','#121219'));P.feather(1,f('#262a3a','#14151f'));for(const i of[2,3,4])P.feather(i,{c:[[0,'#1a1c2a'],[1,'#2a2f48']],jit:.22,edge:['#56618f',.12,.45]});P.feather(5,{c:[[0,'#2a2a30'],[1,'#1c1c22']]});P.feather(6,f('#23242f','#13131b'));
  P.plumage({z0:.44,z1:-.36,rows:44,cols:30,jit:.2,rim:.16,size:z=>z>.2?.8:1,c:(z,t,r)=>mixc('#1b1d2b','#0e0e15',t*.8+r()*.2)})};
const GAME=[
 {id:'Cathedral',from:pick('Cathedral'),title:'Cathedral butterfly',wingspan:.34,flaps:2.4,speed:1.6,hover:12,land:18,
  stand:{hip:[.02,-.03,.02],pitch:8,wings:-86,wrap:0,toe:0,fold:0,open:.55,level:0,turn:0,neck:[0,.12,.14]},legs:{len:.10,r:.0035,toe:.02,col:'#2b1a12',mat:1,hind:0}},
 {id:'Ruby',from:pick('Ruby'),title:'Ruby hummingbird',wingspan:.30,flaps:11,speed:5,hover:46,
  stand:{hip:[.03,-.07,-.10],pitch:44,wings:12,wrap:78,toe:0.26,fold:1,turn:60,restless:.7,neck:[.03,.16,.30]},legs:{len:.09,r:.006,toe:.035,col:'#2a2020',thigh:.022,thighCol:'#e9e2d4'}},
 {id:'Starling',from:{...pick('Murmuration'),mats:[{irid:.9,hue:.50,gloss:.5,thru:.2},{irid:1.5,hue:.52,gloss:.55}]},title:'Starling',wingspan:.62,flaps:5.2,speed:9,hover:34,
  stand:{hip:[.045,-.06,-.09],pitch:44,wings:4,wrap:82,toe:.26,fold:1,restless:.8,neck:[.02,.18,.32]},legs:{len:.20,r:.0095,toe:.075,col:'#a5623f',thigh:.040}},
 {id:'Kestrel',from:pick('Windhover'),title:'Kestrel',wingspan:.95,flaps:3.4,speed:7,glides:1,glide:[1,2.5],hover:26,
  stand:{hip:[.035,-.045,-.09],pitch:58,wings:8,wrap:86,toe:0.24,fold:1,neck:[.02,.15,.25]},legs:{len:.15,r:.0085,toe:.055,col:'#e0b030',thigh:.034,thighCol:'#d59a63'}},
 {id:'BarnOwl',from:pick('Barn owl'),title:'Barn owl',wingspan:1.15,flaps:1.9,speed:5,hover:36,
  stand:{hip:[.045,-.05,-.13],pitch:70,wings:6,wrap:84,toe:0.20,fold:1,turn:150,restless:3,neck:[.02,.07,.17]},legs:{len:.15,r:.011,toe:.055,col:'#f0dfc2',thigh:.050,thighCol:'#fbf1de'}},
 {id:'Raven',from:{...pick('Grey raven'),name:'Raven',tex:512,under:['#1c1d2a',.3],
   mats:[{irid:.55,hue:.42,gloss:.5,thru:.10,rim:.6},{irid:.7,hue:.44,gloss:.5,rim:.5}],paint:ravenPaint,
   build(B){wings(B,{p:{n:10,ang:[80,46,6],len:[.34,.45,.40],w:[.052,.047,.030],curl:[.05,.14,.20],tip:.78,base:.45},s:{n:12,len:[.32,.34],w:.052},cov:[[.56,2],[.36,3],[.22,4]]});
     B.tail({n:12,ang:[4,26],len:[.42,.27],w:.046,cell:cell(6),prof:vane(.78,.6)});
     torso(B,{zf:.38,hr:.078,hy:.03,nz:.2,nr:.084,bz:.05,br:.112,hz:-.15,hw:.072,zt:-.34,mat:1,eye:{r:.0125},beak:{len:.135,h:.036,w:.027,hook:.5,pow:.5,c:['#17161b','#0c0b0e']}});
     const n=[0,16,44][B.q];for(let i=0;i<n;i++){const k=i/n,a=(i%5-2)*.34,z=.30-k*.16,N=nrm([Math.sin(a),-Math.cos(a),.25]);B.dab([N[0]*.066,.026+N[1]*.068,z],[N[0]*.092,.020+N[1]*.100,z-.075],.011,N,{cell:cell(3),mat:1,hw:.9-.7*k,prof:vane(.3,.7)})}}},
  title:'Raven',wingspan:1.35,flaps:2.4,speed:8,hover:36,
  stand:{hip:[.045,-.055,-.09],pitch:32,wings:8,wrap:84,toe:0.26,fold:1,neck:[.02,.15,.27]},legs:{len:.20,r:.011,toe:.070,col:'#141318',thigh:.044}},
 {id:'SnowGoose',from:pick('Snow geese'),title:'Snow goose',wingspan:1.7,flaps:2.7,speed:11,hover:30,
  stand:{hip:[.055,-.075,-.06],pitch:10,wings:6,wrap:80,toe:0.25,fold:1,raise:72,neck:[.02,.24,.60]},legs:{len:.20,r:.012,toe:.085,col:'#d9707a',thigh:.040,web:1}},
 {id:'Condor',from:pick('Condor'),title:'Condor',wingspan:3.0,flaps:1.0,speed:8,hover:34,
  stand:{hip:[.05,-.06,-.10],pitch:42,wings:6,wrap:86,toe:0.22,fold:1,raise:14,restless:3,neck:[.0,.14,.31]},legs:{len:.19,r:.012,toe:.070,col:'#8d8788',thigh:.050}},
];
