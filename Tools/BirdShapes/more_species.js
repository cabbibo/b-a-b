// Three more the living birds need. Same format as game_species.js.
const swallowFrom=(()=>{const s=pick('Barn swallow');const{rope,...r}=s;return{...r,id:s.id,name:'Swallow',
  build(B){wings(B,{p:{n:9,ang:[84,54,26],len:[.24,.42,.60],w:[.04,.038,.026],si:.10,tip:.45,curl:[.03,.06,.12]},s:{n:9,len:[.21,.22],w:.04},cov:[[.55,2],[.34,3],[.2,4]],lining:null});
    B.tail({n:10,ang:[6,34],len:x=>.17+.62*Math.pow(x,5)+.10*x*x,w:x=>.024-.008*x,cell:cell(6),prof:v=>Math.max(.05,1-.75*v*v),shut:1.2});
    torso(B,{zf:.38,hr:.068,hy:.028,nz:.2,nr:.066,ny:.02,bz:.05,br:.088,hz:-.14,hw:.055,zt:-.33,mat:1,eye:{r:.013},beak:{len:.04,h:.020,w:.032,c:['#1a1617']}})}}})();
const heronFrom={id:71,name:'Heron',tex:512,wing:{L:[.21,.25,.15],open:[20,-14,10],x:.055,y:.03,z:.0},
  flap:{up:38,down:-36,df:.56,lag:.12,droop:28,flex:20,tuck:.32,tw:14,twu:16,sweep:.08,dih:-2,dih2:-9},move:{pat:'flapglide',beats:[6,12],glide:[1,2.2],bob:.10,heavy:.5},
  tail:{z:-.30},mats:[{thru:.35,gloss:.15},{gloss:.12,rim:.6}],under:['#8f9aa8',.35],
  paint(P){P.feather(0,{c:[[0,'#39414f'],[.6,'#2b3140'],[1,'#1d212c']],shaft:.32,edge:['#5d6980',.1,.4]});P.feather(1,{c:[[0,'#6b7a90'],[1,'#3a4456']],edge:['#8fa0b8',.12,.5]});for(const i of[2,3,4])P.feather(i,{c:[[0,'#7e8fa6'],[.7,'#93a4ba'],[1,'#b9c7d6']],edge:['#dbe4ec',.14,.6]});P.feather(5,{c:[[0,'#a7b3c2'],[1,'#c2ccd8']]});P.feather(6,{c:[[0,'#77879d'],[1,'#8c9bb0']]});P.feather(7,{c:[[0,'#20242f'],[1,'#10131b']]});
    P.plumage({z0:.80,z1:-.38,rows:46,cols:26,jit:.08,c:(z,t,r)=>{if(z>.70)return t<.42&&z<.755?hex('#1d2230'):hex('#f6f4ee');if(z>.26)return t>.80&&r()<.6?hex('#3a4252'):mixc('#eceae6','#c9ced6',ss(.6,0,t));if(t<.55)return mixc('#8494ab','#a3b1c4',r());return mixc('#dfe3e8','#f3f2ee',r())}})},
  build(B){wings(B,{p:{n:10,ang:[82,50,10],len:[.32,.44,.40],w:[.050,.044,.030],curl:[.05,.13,.20],tip:.62},s:{n:13,len:[.36,.34],w:.048,curl:.09},cov:[[.55,2],[.38,3],[.24,4]]});B.tail({n:8,ang:14,len:.19,w:.040,cell:cell(6)});
    torso(B,{zf:.80,hr:.044,hy:.045,neck:longneck({nr:.026,nz1:.64,y1:.036,nz2:.47,y2:.018,nz3:.30,y3:.0}),nz:.24,nr:.060,ny:-.005,bz:.04,br:.104,by:-.022,hz:-.16,hw:.072,zt:-.38,mat:1,head:[.34,.72],eye:{r:.010,col:'#1a0f08',ring:'#f2cf4a',rs:1.35},beak:{len:.20,h:.020,w:.016,pow:.8,c:['#d9a441','#b07c2a']}});
    if(B.q){for(const s of[1,-1])B.dab([s*.018,.085,.735],[s*.026,.055,.50],.010,[s*.3,1,0],{cell:cell(7),mat:0,hw:1,prof:vane(.3,.8)});
      const n=[0,8,16][B.q];for(let i=0;i<n;i++){const a=(i/n-.5)*1.6;B.dab([Math.sin(a)*.05,-.055,.25],[Math.sin(a)*.09,-.16-.03*Math.cos(i*2),.13],.010,nrm([Math.sin(a),-.4,.6]),{cell:cell(5),mat:1,hw:.3,prof:vane(.3,.7)})}}}};
const penguinFrom={id:72,name:'Penguin',tex:512,wing:{L:[.26,.28,.24],open:[6,4,6],shut:[84,84,86],x:.31,y:.10,z:.34},
  flap:{up:36,down:-40,df:.5,lag:.03,droop:6,flex:4,tuck:0,tw:8,twu:8,sweep:0,dih:-18,dih2:0},move:{pat:'flap',bob:0,heavy:.2},
  tail:{z:-.92,y:-.02},mats:[{gloss:.35,thru:.05},{gloss:.18,rim:.7,thru:.1}],
  paint(P){for(let i=0;i<8;i++)P.feather(i,{c:[[0,'#2a3140'],[1,'#151a26']],jit:.2,edge:['#3d475c',.1,.4]});P.feather(5,{c:[[0,'#e9e6dc'],[1,'#d9d8d2']]});
    P.plumage({z0:1.10,z1:-.96,rows:64,cols:40,jit:.10,rim:.10,c:(z,t,r)=>{const e=.50+.05*Math.sin(z*7);if(z>.72){const ear=Math.hypot((z-.84)*3.2,(t-.44)*3.0);if(ear<.42)return mixc('#ff9d2e','#ffd15a',ear*2);return hex('#171b27')}
      if(z>.50&&t>.52)return mixc('#ffbe49','#fbf3df',ss(.72,.46,z));if(t>e+.03)return mixc('#fbf9f2','#eceae6',r());if(t>e-.03)return hex('#10131c');return mixc('#3f4b62','#5a6884',r()*.9)}})},
  build(B){B.sheet?0:0;const n=[5,9,14][B.q];
    B.row({n,s0:.1,s1:2.75,ao:[92,96],af:[92,96],len:x=>.20*(1-.35*x),w:.075,curl:.0,prof:vane(.7,.9),cell:cell(1),mat:0,step:-.001,layer:0,lo:1});
    B.row({n,s0:.1,s1:2.75,ao:[92,96],af:[92,96],len:x=>.13*(1-.35*x),w:.075,curl:.0,prof:vane(.7,.9),cell:cell(3),mat:0,step:-.001,layer:.014,lo:1});
    B.row({n,s0:.1,s1:2.70,ao:[92,96],af:[92,96],len:x=>.15*(1-.35*x),w:.07,curl:.0,prof:vane(.7,.9),cell:cell(5),mat:0,step:-.001,layer:-.014,lo:1});
    B.arm([.060,.052,.040,.022],{cell:cell(2),mat:0,flat:.45});
    B.tail({n:7,ang:20,len:.22,w:.05,cell:cell(6),prof:vane(.6,.7)});
    B.loft([[1.10,.03,.02,.02],[1.07,.035,.09,.09],[.99,.045,.155,.16],[.88,.045,.180,.185],[.76,.035,.170,.180],[.62,.015,.200,.215],[.42,-.015,.300,.320],[.15,-.04,.365,.385],[-.18,-.05,.385,.400],[-.50,-.04,.340,.345],[-.75,-.02,.225,.210],[-.92,0,.06,.05]],{cell:BODY,mat:1,head:[.55,.85]});
    B.eye(.965,.085,.140,.022,{col:'#17120f',ring:'#2b3040',rs:1.25});beak(B,1.05,.025,{len:.27,h:.040,w:.030,hook:.25,down:.12,pow:.7,c:['#1a1720','#e07a3a']})}};
GAME.push(
 {id:'Swallow',from:swallowFrom,title:'Swallow',wingspan:.55,flaps:4.6,speed:10,glides:1,hover:30,
  stand:{hip:[.035,-.05,-.08],pitch:46,wings:5,wrap:82,toe:.25,fold:1,restless:.8,neck:[.02,.17,.29]},legs:{len:.10,r:.006,toe:.045,col:'#2a2022',thigh:.028}},
 {id:'Heron',from:heronFrom,title:'Grey heron',wingspan:1.9,flaps:1.6,speed:7,glides:1,glide:[1,2.2],hover:30,
  stand:{trail:1,hip:[.035,-.055,-.12],pitch:22,wings:7,wrap:80,toe:.25,fold:1,raise:66,restless:4,turn:40,neck:[.0,.20,.69]},legs:{len:.50,r:.0105,toe:.085,col:'#8a7a55',thigh:.036}},
 {id:'Penguin',from:penguinFrom,title:'Penguin',wingspan:1.0,flaps:3,speed:2,hover:70,
  stand:{hip:[.15,-.30,-.66],pitch:78,wings:10,wrap:62,toe:.0,fold:1,restless:1.4,neck:[.03,.55,.80]},legs:{len:.16,r:.035,toe:.20,col:'#3a3038',web:1,hind:0}});
