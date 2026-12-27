// ---------- real birds, small ----------
const hoverDart=(o={})=>(b,dt,F,t)=>{b.k-=dt;if(b.k<0||!b.g){b.k=lerp(...(o.stay||[1.4,2.8]),F.r());const a=F.r()*TAU;b.g=[Math.sin(a)*1.5,(F.r()-.5)*1.1,Math.cos(a)*1.5];b.look=a+Math.PI+(F.r()-.5)*1.4}
  const g=add(b.g,[wob(t*1.3,b.s)*.12,wob(t*1.7,b.s+.2)*.12,wob(t*1.1,b.s+.5)*.12]);const a=toward(b,F,g,o.spd||4.5,dt,5);const s=len3(b.v);turnTo(b,s>1.2?b.v:[Math.sin(b.look+.4*wob(t,b.s)),0,Math.cos(b.look+.4*wob(t,b.s))],5,dt);b.pitchT=lerp(o.up??48,14,ss(.6,3.2,s))*D;b.spreadT=s<1?.75:.2;return a};
bird({w:12,name:'Ruby',tag:'real',bg:'#dfe5d6',
  wing:{L:[.07,.07,.13],open:[10,-20,-4],shut:[60,-20,80],x:.07,y:.05,z:.07},
  flap:{up:58,down:-52,df:.5,lag:.045,droop:4,flex:10,tuck:.05,tw:22,twu:118,sweep:.05,tilt:-40,dih:10,dih2:0,inc:8,camber:.1},
  blur:{n:7,d:.042,a:.34},cam:{r:.95,pitch:8,tilt:14,sway:50,yaw:70},
  move:{freq:7.5,spd:3,bob:.012,agile:4,heavy:.12},act:hoverDart(),tail:{z:-.33,pitch:-10},
  mats:[{gloss:.1},{irid:.6,hue:.70,gloss:.3,rim:.3},{irid:1.8,hue:1.12,gloss:.5},{thru:.9}],sun:[.3,.7,.65],
  paint(P){const w={c:[[0,'#6a5d62'],[1,'#3d3439']],shaft:.3,jit:.12};P.feather(0,w);P.feather(1,w);for(const i of[2,3,4])P.feather(i,{c:[[0,'#2f6a44'],[1,'#5fae62']],edge:['#b6d68a',.1,.5]});P.feather(5,{c:[[0,'#a99a92'],[1,'#8a7d78']]});P.feather(6,{c:[[0,'#2b5a44'],[.6,'#231c26'],[1,'#17121a']],edge:['#e9e4dc',.05,.7]});
    P.plumage({z0:.5,z1:-.36,rows:40,cols:30,scale:['#12301c',.18],size:z=>z>.2?.7:1,c:(z,t)=>{if(z>.2&&t>.42)return z<.24?mixc('#efe9dd','#8c1530',ss(.2,.24,z)):hex('#b3142f');if(t>.55)return mixc('#efe9dd','#c9c4ae',ss(-.05,-.3,z));return mixc('#3e8a4a','#5fb25a',t*1.6)}})},
  build(B){const wm=B.into;wings(B,{p:{n:10,ang:[78,44,6],len:[.34,.60,.80],w:[.05,.05,.036],curl:[.02,.05,.08],shut:[110,100,95],tip:.7,mat:3},s:{n:6,len:.30,w:.05,mat:3},cov:[[.42,2],[.25,3]],cmat:1,ccol:null,lining:0,arm:[.030,.028,.022,.01],alula:0});
    B.tail({n:10,ang:[14,34],len:[.30,.36],w:.034,cell:cell(6),prof:vane(.85,.6),shut:3});
    torso(B,{zf:.46,hr:.088,hy:.05,nz:.20,nr:.075,ny:.03,bz:.05,br:.112,by:-.012,hz:-.16,hw:.07,zt:-.36,mat:1,eye:{r:.017,z:1.0,y:.22,x:.93},beak:{len:.36,h:.013,w:.014,down:.02,pow:.35,lower:0,c:['#1c1716']}});
    // the gorget: loose scales that catch fire when it turns its throat to you
    if(B.q)for(let i=0;i<46;i++){const z=.385-(i%9)*.024,a=(Math.floor(i/9)-2+((i%9)%2)*.5)*.46,r=.084+(.385-z)*.05;const n=[Math.sin(a),-Math.cos(a),.12];B.dab([n[0]*r,.045+n[1]*r-(.385-z)*.12,z],[n[0]*r*1.09,.045+n[1]*r*1.1-(.41-z)*.12,z-.04],.021,nrm(n),{col:'#c01534',mat:2,hw:1,prof:vane(.45,.8)})}}});

bird({w:14,name:'Gouldian charm',tag:'real',bg:'#e8dcc4',
  wing:{L:[.17,.18,.14],open:[24,-14,10],x:.10,y:.05,z:.07},
  flap:{up:62,down:-46,df:.52,lag:.07,droop:28,flex:12,tuck:.55,tw:18,twu:18,sweep:.12,dih:8,camber:.4},
  move:{spd:3.2,freq:5.2,pat:'bound',beats:[4,6],glide:[.22,.34],bob:.05,sink:1.5,climb:1.3,agile:3,heavy:.14,turn:.9},group:{kind:'solo2',n:5,gap:2.5,cam:{r:2.95}},solo:{cam:{r:1.15}},
  tail:{z:-.42},mats:[{gloss:.12,thru:.5},{gloss:.18,rim:.4}],
  paint(P){P.feather(0,{c:[[0,'#5d6a3c'],[.5,'#3c3a30'],[1,'#26231f']],shaft:.3,edge:['#8fae4c',.10,.7]});P.feather(1,{c:[[0,'#5f8f35'],[1,'#3d5a2c']],edge:['#9cc552',.14,.7]});for(const i of[2,3,4])P.feather(i,{c:[[0,'#5b9a33'],[1,'#7fbb3c']],edge:['#b9dc5e',.12,.6]});P.feather(5,{c:[[0,'#c9cdb8'],[1,'#a8ad97']]});P.feather(6,{c:[[0,'#2f8fb0'],[.25,'#1b1a1f'],[1,'#121116']]});
    P.plumage({z0:.62,z1:-.46,rows:44,cols:30,size:z=>z>.3?.65:1,c:(z,t,r)=>{if(z>.47-(t>.5?.02:0)-Math.abs(t-.45)*.05)return t<.85&&z<.60?hex('#cf2417'):hex('#17131a');if(z>.435)return hex('#19151b');if(z>.40)return hex('#3cc3cf');if(z<-.25&&t<.5)return hex('#38b2d6');if(t>.44){if(z>.12)return mixc('#7a35ab','#9a55c9',(t-.5)*2);if(z>.09)return hex('#ef9a1e');return mixc('#ffd21f','#f6e27a',ss(-.05,-.35,z))}return mixc('#5fa32f','#86c13f',ss(.3,-.2,z))}})},
  build(B){wings(B,{p:{n:9,ang:[76,50,20],len:[.34,.44,.47],w:[.055,.05,.034],curl:[.03,.06,.09]},s:{n:9,len:[.30,.33],w:.052,ang:[104,92,84]},cov:[[.55,2],[.34,3],[.2,4]]});
    B.tail({n:10,ang:[4,17],len:x=>.42-.13*x+(x<.15?.22:0),w:x=>x<.15?.02:.032,cell:cell(6),prof:v=>vane(.5,.7)(v)});
    torso(B,{zf:.57,hr:.125,hy:.06,nz:.28,nr:.125,ny:.04,bz:.08,br:.17,by:-.02,hz:-.2,hw:.11,zt:-.46,mat:1,eye:{r:.022,z:.85,y:.12,ring:'#5d6f7a',rs:1.5},beak:{len:.12,h:.052,w:.048,pow:.75,c:['#efe3cf','#e8d5bd']}})}});

bird({w:15,name:'Kingfisher',tag:'real',bg:'#c7d3cf',
  wing:{L:[.17,.18,.13],open:[26,-12,12],x:.11,y:.05,z:.05},
  flap:{up:56,down:-44,df:.5,lag:.06,droop:24,flex:10,tuck:.45,tw:16,twu:16,sweep:.12,dih:6},
  move:{spd:4.6,freq:6,pat:'flapglide',beats:[9,16],glide:[.35,.6],bob:.025,agile:3.4,turn:1.5,heavy:.13,g:5},
  tail:{z:-.36},mats:[{irid:.6,hue:.48,gloss:.25,thru:.5},{irid:.4,hue:.46,gloss:.3}],
  paint(P){P.feather(0,{c:[[0,'#1d6f8c'],[.4,'#164a63'],[1,'#12303f']],shaft:.3,edge:['#2aa3b8',.10,.6]});P.feather(1,{c:[[0,'#1a7f96'],[1,'#155d76']],edge:['#35c0c4',.12,.7]});P.feather(2,{c:[[0,'#127a8e'],[1,'#1aa0a6']],draw(g,w,h){g.fillStyle='#8ff3ee';g.beginPath();g.ellipse(.5,.86,.2,.05,0,0,TAU);g.fill()}});P.feather(3,{c:[[0,'#127a8e'],[1,'#18939c']],draw(g){g.fillStyle='#8ff3ee';g.beginPath();g.ellipse(.5,.82,.2,.07,0,0,TAU);g.fill()}});P.feather(4,{c:[[0,'#127a8e'],[1,'#1b9ea4']]});P.feather(5,{c:[[0,'#e08a3c'],[1,'#c9742f']]});P.feather(6,{c:[[0,'#1f8fce'],[1,'#123f86']]});
    P.plumage({z0:.66,z1:-.4,rows:46,cols:32,size:z=>z>.3?.6:.9,c:(z,t,r)=>{const cr=z>.30;if(cr){if(t<.40)return r()<.22?hex('#7ff0f0'):mixc('#12586e','#1a7f94',t*2);if(z>.52&&t<.62)return hex('#1c1514');if(z>.42&&t<.62)return hex('#e07a22');if(t<.62)return z<.37?hex('#fbf4e6'):hex('#1f7f96');return hex('#fbf1e0')}if(t<.22)return mixc('#25c6f0','#8ff5ff',1-t*4);if(t<.44)return hex('#17758b');return mixc('#ee8a2c','#d8691a',ss(.2,-.2,z))}})},
  build(B){wings(B,{p:{n:10,ang:[78,52,22],len:[.33,.42,.44],w:[.05,.048,.034]},s:{n:10,len:[.30,.32],w:.052},cov:[[.56,2],[.36,3],[.22,4]],lining:null});
    B.tail({n:10,ang:20,len:.22,w:.036,cell:cell(6),prof:vane(.75,.7)});
    torso(B,{zf:.58,hr:.150,hy:.05,nz:.24,nr:.145,ny:.03,bz:.05,br:.170,by:-.02,hz:-.18,hw:.11,zt:-.4,mat:1,eye:{r:.025,z:.78,y:.16},beak:{len:.40,h:.048,w:.044,pow:.8,c:['#241d1c','#c2542a']}});legs(B,{x:.05,y:-.10,z:-.14,len:.08,r:.012,col:'#d8421f',toe:.05})}});

bird({w:16,name:'Barn swallow',tag:'real',bg:'#cdd6e2',
  wing:{L:[.15,.17,.13],open:[22,-8,24],x:.07,y:.03,z:.06},
  flap:{up:46,down:-38,df:.54,lag:.10,droop:26,flex:16,tuck:.50,tw:18,twu:16,sweep:.16,dih:6,dih2:6},
  move:{spd:3.8,freq:3.4,pat:'flapglide',beats:[2,5],glide:[.4,1.1],bob:.05,sink:.7,climb:.8,agile:3.6,turn:1.7,heavy:.15,g:3.4},group:{kind:'solo2',n:3,gap:2.6,cam:{r:2.45}},solo:{cam:{r:1.15}},
  rope:{len:.75,z:-.30,y:0,stiff:.75,grav:.15,flow:.3},tail:{z:-.26},
  mats:[{irid:.7,hue:.36,gloss:.4,thru:.35},{irid:.9,hue:.36,gloss:.45}],under:['#8d8790',.45],
  paint(P){P.feather(0,{c:[[0,'#232b45'],[1,'#12141f']],shaft:.3});P.feather(1,{c:[[0,'#24325a'],[1,'#151a2c']]});for(const i of[2,3,4])P.feather(i,{c:[[0,'#1c2b5c'],[1,'#2c4a8f']],edge:['#4a6fc4',.1,.5]});P.feather(5,{c:[[0,'#e8cdb2'],[1,'#d9b796']]});P.feather(6,{c:[[0,'#1b2440'],[1,'#11131f']],draw(g){g.fillStyle='#f2ead9';g.beginPath();g.ellipse(.62,.5,.26,.05,.2,0,TAU);g.fill()}});P.feather(7,{c:[[0,'#1b2440'],[1,'#11131f']],shaft:.5});
    P.plumage({z0:.42,z1:-.34,rows:40,size:z=>z>.2?.7:1,c:(z,t)=>{if(z>.34&&t<.35)return hex('#8c2f1c');if(z>.2&&t>.5)return z<.235?hex('#1a2547'):hex('#a13a20');if(t>.5)return mixc('#f3dcc0','#e8c4a0',ss(.1,-.3,z));return mixc('#1d2f6b','#2a4796',t)}})},
  build(B){wings(B,{p:{n:9,ang:[84,54,26],len:[.24,.42,.60],w:[.04,.038,.026],si:.10,tip:.45,curl:[.03,.06,.12]},s:{n:9,len:[.21,.22],w:.04},cov:[[.55,2],[.34,3],[.2,4]],lining:null});
    B.tail({n:10,ang:[6,30],len:x=>.17+.16*x*x,w:.024,cell:cell(6),prof:vane(.6,.7)});
    for(const s of[1,-1])B.plume({x:s*.02,d:.02,len:.62,splay:s*.12,w:.018,cell:cell(7),prof:v=>v<.35?1-.4*v:lerp(.86,.12,ss(.3,.7,v)),wave:.012,curl:.02});
    torso(B,{zf:.38,hr:.068,hy:.028,nz:.2,nr:.066,ny:.02,bz:.05,br:.088,hz:-.14,hw:.055,zt:-.33,mat:1,eye:{r:.013},beak:{len:.04,h:.020,w:.032,c:['#1a1617']}})}});

bird({w:18,name:'Murmuration',tag:'real',bg:'#e3cdb9',
  wing:{L:[.17,.18,.13],open:[20,-12,14],x:.08,y:.04,z:.06},
  flap:{up:48,down:-38,df:.53,lag:.07,droop:24,flex:12,tuck:.48,tw:16,twu:14,sweep:.12,dih:4},
  move:{spd:4.6,freq:4.6,pat:'flapglide',beats:[5,12],glide:[.3,.7],bob:.03,agile:3.4,heavy:.16,g:5,sink:.1,climb:.1},
  group:{kind:'flock',n:260,gap:1.25,rad:8,roam:.62,home:1.5,near:.35,string:4.2,ali:.8,coh:.12,flat:.9,warm:8,q:0,look:260,cam:{r:9.8,world:1,pitch:4,tilt:9}},solo:{cam:{r:1.2}},
  tail:{z:-.34},mats:[{irid:1.6,hue:.66,gloss:.5,thru:.2},{irid:2.6,hue:.70,gloss:.55}],
  paint(P){const e=['#a08a5a',.10,.8];P.feather(0,{c:[[0,'#2c2a2e'],[1,'#1d1a1e']],shaft:.3,edge:e});P.feather(1,{c:[[0,'#2c2a30'],[1,'#1f1c22']],edge:e});for(const i of[2,3,4])P.feather(i,{c:[[0,'#1f1c28'],[1,'#25222e']],edge:['#c2a56c',.14,.9]});P.feather(5,{c:[[0,'#5a5250'],[1,'#4a4342']]});P.feather(6,{c:[[0,'#2a272c'],[1,'#1c191e']],edge:e});
    P.plumage({z0:.55,z1:-.4,rows:40,cols:30,size:z=>z>.3?.6:1,c:(z,t)=>mixc('#1b1826','#221f30',t),over(g,w,h,r){for(let i=0;i<330;i++){const v=r(),u=r();const s=.5+.5*v;g.fillStyle=v<.35?'rgba(240,232,214,.9)':'rgba(222,196,140,.95)';g.save();g.translate(u,v);g.beginPath();g.moveTo(-.007*s,0);g.lineTo(.007*s,0);g.lineTo(0,-.022*s);g.fill();g.restore()}}})},
  build(B){wings(B,{p:{n:9,ang:[78,48,16],len:[.30,.42,.48],w:[.05,.046,.030],tip:.5},s:{n:10,len:[.27,.29],w:.048}});
    B.tail({n:10,ang:20,len:.27,w:.036,cell:cell(6),prof:vane(.75,.7)});
    torso(B,{zf:.48,hr:.09,hy:.04,nz:.24,nr:.10,bz:.06,br:.128,hz:-.17,hw:.08,zt:-.4,mat:1,eye:{r:.015},beak:{len:.16,h:.026,w:.024,c:['#e3b13a','#b98a28']}});if(B.q)legs(B,{x:.04,y:-.08,z:-.15,len:.14,r:.008,col:'#a5623f'})}});
