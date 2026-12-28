// ---------- real birds, middling ----------
bird({w:23,name:'Tern',tag:'real',bg:'#a9bccb',
  wing:{L:[.17,.22,.15],open:[24,-20,26],x:.045,y:.025,z:.05},
  flap:{up:44,down:-34,df:.56,lag:.11,droop:30,flex:18,tuck:.40,tw:18,twu:18,sweep:.12,dih:4,dih2:-6},
  move:{spd:2.6,freq:2.3,pat:'flap',bob:.12,agile:3,turn:.9,heavy:.2},group:{tight:3},
  // it patrols, stops dead on fast shallow beats, looks down, folds and drops
  act(b,dt,F,t){b.k-=dt;b.st??=0;b.hd??=1;if(b.k<0){b.st=(b.st+1)%4;b.k=[3.2,1.9,.62,1.1][b.st]}const f=[Math.sin(b.hd),0,Math.cos(b.hd)];b.foldT=0;b.fm=1;b.aT=1;b.pitchT=2*D;b.spreadT=.25;let W;if(b.st==0){b.hd+=.9*wob(t*.5,b.s)*dt;W=[f[0]*2.6,-b.p[1]*.6+.2*wob(t,.2),f[2]*2.6]}else if(b.st==1){W=[f[0]*.15,.12,f[2]*.15];b.fm=1.75;b.aT=.8;b.pitchT=32*D;b.spreadT=1;b.face=f}else if(b.st==2){W=[f[0]*1.2,-7,f[2]*1.2];b.foldT=.72;b.face=null}else{W=[f[0]*2.2,3.4,f[2]*2.2];b.fm=1.4;b.spreadT=.6}if(b.st!=1)b.face=null;b.force=b.st!=2;return F.move(b,W,dt,b.st==2?16:9)},
  tail:{z:-.27},mats:[{thru:.85,rim:.3},{rim:.4}],sun:[.3,.8,.2],
  paint(P){P.feather(0,{c:[[0,'#e9edf0'],[.75,'#cfd6dc'],[1,'#565c66']],shaft:.28,jit:.08});P.feather(1,{c:[[0,'#dfe4e8'],[1,'#f6f7f7']],jit:.07});for(const i of[2,3,4])P.feather(i,{c:[[0,'#c5cdd6'],[1,'#d3dae1']],edge:['#f2f4f5',.12,.6],jit:.06});P.feather(5,{c:[[0,'#ffffff'],[1,'#f2f4f6']],jit:.05});P.feather(6,{c:[[0,'#ffffff'],[1,'#eef1f4']],jit:.05});
    P.plumage({z0:.43,z1:-.36,rows:38,jit:.05,rim:.05,size:z=>z>.2?.7:1,c:(z,t)=>{if(z>.215&&t<.44+ss(.4,.25,z)*.04&&z<.42)return hex('#15161c');if(t>.42)return hex('#fbfbfa');return mixc('#cfd6de','#c2cbd5',ss(.1,-.2,z))}})},
  build(B){wings(B,{p:{n:10,ang:[84,54,20],len:[.19,.40,.58],w:[.036,.034,.024],si:.08,tip:.35,curl:[.02,.05,.1]},s:{n:14,len:[.19,.18],w:.036},cov:[[.55,2],[.34,3],[.2,4]],arm:[.034,.030,.022,.010]});
    B.tail({n:10,ang:[4,16],len:x=>.18+.40*Math.pow(x,2.2),w:x=>lerp(.026,.015,x),cell:cell(6),prof:vane(.4,.7)});
    torso(B,{zf:.38,hr:.060,hy:.022,nz:.2,nr:.056,ny:.012,bz:.04,br:.078,hz:-.15,hw:.045,zt:-.34,mat:1,eye:{r:.009,z:.7,y:.05},beak:{len:.13,h:.016,w:.013,pow:.7,c:['#d1291c','#b51f16']}});legs(B,{x:.018,y:-.035,z:-.14,len:.04,r:.005,col:'#c3281c',toe:.025})}});

bird({w:24,name:'Windhover',tag:'real',bg:'#d8cfb4',
  wing:{L:[.18,.21,.15],open:[22,-16,14],x:.055,y:.03,z:.05},
  flap:{up:34,down:-24,df:.54,lag:.08,droop:20,flex:14,tuck:.25,tw:14,twu:20,sweep:.10,dih:6,dih2:4,flut:.02},
  move:{spd:2.5,freq:3.2,pat:'flap',bob:.03,agile:2.6,heavy:.3},group:{tight:1.6,chase:.5},cam:{yaw:60,pitch:4,tilt:20,sway:40},
  // the head is nailed to the sky; everything behind it works the wind
  act(b,dt,F,t){b.k-=dt;if(b.k<0||!b.g){b.st=!b.st;b.k=b.st?4.6:1.5;b.look??=.8;if(!b.st){b.look+=(F.r()-.5)*1.6;const a=b.look+(F.r()<.5?1:-1)*1.2;b.g=add(b.g||[0,0,0],[Math.sin(a)*2.6,(F.r()-.5)*.8,Math.cos(a)*2.6]);if(len3(b.g)>5)b.g=[0,0,0]}else b.g??=[0,0,0]}
    const f=[Math.sin(b.look),0,Math.cos(b.look)];let a;if(b.st){const g=add(b.g,f,.05*wob(t*1.6,.3));a=toward(b,F,g,1.6,dt,3);turnTo(b,f,4,dt);b.pitchT=(22+7*wob(t*1.9,.7))*D;b.spreadT=1;b.fm=1.35+.3*wob(t*1.2,.4);b.aT=.72+.3*wob(t*1.4,.1);b.force=true;b.roll=.10*wob(t*1.7,.5)}else{a=toward(b,F,b.g,3.2,dt,2.4);turnTo(b,b.v,5,dt);b.pitchT=0;b.spreadT=.15;b.fm=.9;b.aT=1;b.force=b.k>1;b.roll=0}return a},
  tail:{z:-.30,pitch:-8},mats:[{thru:.9},{}],sun:[.2,.75,.3],
  paint(P){P.feather(0,{c:[[0,'#7a604b'],[1,'#33292a']],shaft:.28,bars:[.15,.28,.41,.54,.67].map(v=>[v,.05,'#e8d9bd',.75])});P.feather(1,{c:[[0,'#8a5a3a'],[1,'#4b3a33']],bars:[.3,.5,.7].map(v=>[v,.06,'#d8b98e',.6])});const s={c:[[0,'#a85a2e'],[1,'#b96a38']],draw(g){g.fillStyle='#241a18';g.beginPath();g.moveTo(.5,.62);g.lineTo(.74,.86);g.lineTo(.5,.95);g.lineTo(.26,.86);g.fill()}};for(const i of[2,3,4])P.feather(i,s);P.feather(5,{c:[[0,'#f1e4cc'],[1,'#ecdcc0']],bars:[[.6,.06,'#6b5240',.7]]});P.feather(6,{c:[[0,'#8d97a4'],[.80,'#9aa3ae'],[.81,'#17161a'],[.94,'#17161a'],[.95,'#f5f0e6'],[1,'#f5f0e6']],jit:.06});
    P.plumage({z0:.40,z1:-.34,rows:40,size:z=>z>.2?.65:1,c:(z,t,r)=>{if(z>.22){if(t<.42)return mixc('#8792a0','#98a2ad',r());if(z>.27&&z<.31&&t<.7)return hex('#3a3236');return hex('#efe3cf')}if(t>.4)return r()<.26&&z<.18?hex('#4c382c'):hex('#ecd6b2');return r()<.2?hex('#2b1f1c'):hex('#ae6032')}})},
  build(B){wings(B,{p:{n:10,ang:[80,50,18],len:[.28,.42,.46],w:[.044,.042,.028],tip:.5,curl:[.03,.08,.13]},s:{n:12,len:[.25,.26],w:.042},cov:[[.55,2],[.36,3],[.22,4]]});
    B.tail({n:12,ang:[6,42],len:[.48,.38],w:.040,cell:cell(6),prof:vane(.86,.55)});
    torso(B,{zf:.37,hr:.075,hy:.035,nz:.2,nr:.072,bz:.04,br:.096,hz:-.14,hw:.06,zt:-.34,mat:1,eye:{r:.015,ring:'#e2b53a',rs:1.35},beak:{len:.045,h:.026,hook:1.1,pow:.6,c:['#e0b545','#4a5560']}});legs(B,{x:.03,y:-.05,z:-.16,len:.06,r:.007,col:'#e0b030',toe:.03})}});

bird({w:25,name:'Pennant nightjar',tag:'real',bg:'#cdb1a4',
  wing:{L:[.17,.20,.15],open:[22,-14,14],x:.07,y:.03,z:.05},
  flap:{up:58,down:-34,df:.52,lag:.12,lagc:.30,droop:24,flex:20,tuck:.35,tw:16,twu:18,sweep:.14,dih:10,dih2:8,camber:.12},
  move:{spd:1.9,freq:1.7,pat:'flapglide',beats:[2,5],glide:[.8,1.8],bob:.13,agile:2.2,turn:1.5,heavy:.24},cam:{r:1.5},group:{},
  tail:{z:-.30},mats:[{thru:.45},{},{thru:.5,rim:.5}],sun:[-.3,.8,.5],
  paint(P){const bark=(a,b,c)=>({c:(v,u,r)=>mixc(a,b,.5+.5*Math.sin(v*34+u*3)+(r()-.5)*.5),jit:.22,edge:[c,.12,.5]});P.feather(0,{c:[[0,'#6e5a48'],[.45,'#2c2526'],[.46,'#f4ead8'],[.56,'#f4ead8'],[.57,'#2c2526'],[1,'#1f1a1d']],shaft:.3});P.feather(1,{...bark('#7a5f45','#33292a','#c9a878')});for(const i of[2,3,4])P.feather(i,{...bark('#9a7a58','#3a2d2b','#e0c190')});P.feather(5,{...bark('#a88663','#5d4839','#caa77a')});P.feather(6,{...bark('#b0906a','#40322d','#e6cfa6')});P.feather(7,{c:[[0,'#2c2526'],[.4,'#5a4a50'],[.62,'#f6eee0'],[1,'#fffaf0']],jit:.08});
    P.plumage({z0:.40,z1:-.34,rows:40,cols:30,jit:.2,c:(z,t,r)=>{if(z>.31)return hex('#7d6450');if(t>.5&&z<.24&&z>.19)return hex('#f0e4cc');const n=r();return n<.3?hex('#2a2223'):n<.75?hex('#8a6c50'):hex('#cfac7c')}})},
  build(B){wings(B,{p:{n:9,ang:[78,48,20],len:[.30,.42,.44],w:[.05,.048,.032],tip:.55},s:{n:11,len:[.27,.29],w:.048},cov:[[.6,2],[.4,3],[.24,4]]});
    // two flight feathers that never stopped growing
    const long=(s,ao,len,w)=>B.feather({s,ao,af:98,len,w,si:.5,curl:.05,layer:-.004,cell:cell(7),mat:2,vs:Array.from({length:[8,26,52][B.q]+1},(_,i,)=>i/[8,26,52][B.q]),prof:v=>lerp(.42,1,ss(.15,.62,v))*(v<.82?1:Math.sqrt(Math.max(0,1-((v-.82)/.18)**2))+.02)});long(2.55,62,1.95,.034);long(2.42,70,1.25,.030);long(2.3,74,.85,.030);
    B.tail({n:10,ang:18,len:.34,w:.04,cell:cell(6),prof:vane(.8,.6)});torso(B,{zf:.36,hr:.092,hy:.03,nz:.17,nr:.09,bz:.03,br:.104,hz:-.15,hw:.07,zt:-.34,mat:1,eye:{r:.022,z:.95,y:.34,x:.84,col:'#0d0a0c'},beak:{len:.03,h:.016,w:.05,c:['#1c1718']}})}});

bird({w:27,name:'Barn owl',tag:'real',bg:'#363a52',
  wing:{L:[.20,.24,.16],open:[20,-12,8],x:.075,y:.035,z:.04},
  flap:{up:58,down:-40,df:.50,lag:.10,droop:30,flex:22,tuck:.38,tw:18,twu:18,sweep:.12,dih:10,dih2:6},
  move:{spd:1.7,freq:1.55,pat:'flapglide',beats:[3,7],glide:[.5,1.4],bob:.15,agile:2,turn:1.1,heavy:.3,sink:.4},cam:{yaw:40,sway:44,pitch:4,tilt:16},
  tail:{z:-.24},mats:[{thru:1.0,rim:.4},{rim:.5}],sun:[.1,.75,.65],under:['#fbf3e6',.55],
  paint(P){const f=(r)=>({c:(v,u,q)=>mixc('#dba558','#e9bf7c',q()),jit:.12,bars:[.3,.5,.7].map(v=>[v,.045,'#8f8a92',r])});P.feather(0,{...f(.55),shaft:.3,edge:['#f7e7c6',.16,.6]});P.feather(1,{...f(.5),edge:['#f9ecd2',.16,.6]});const g={c:[[0,'#c99548'],[1,'#b9b0b2']],jit:.2,edge:['#f0dcb4',.10,.5],draw(g){g.fillStyle='#3a3238';g.beginPath();g.ellipse(.5,.80,.10,.035,0,0,TAU);g.fill();g.fillStyle='#fff';g.beginPath();g.ellipse(.5,.87,.10,.03,0,0,TAU);g.fill()}};for(const i of[2,3,4])P.feather(i,g);P.feather(5,{c:[[0,'#fffaf2'],[1,'#fbeedb']],jit:.05});P.feather(6,{...f(.6),edge:['#fdf4e2',.14,.7]});
    P.plumage({z0:.30,z1:-.34,rows:36,cols:28,jit:.08,c:(z,t,r)=>{if(z>.16)return mixc('#e0b067','#f6e6c6',ss(.35,.65,t));if(t>.46)return r()<.06?hex('#8a6a4a'):mixc('#fffaf0','#f6e2c2',r()*.5);return r()<.4?hex('#b3aab0'):hex('#d6a154')}});
    // the face: a heart, ruffed in gold
    P.misc(0,(g,w,h)=>{g.fillStyle='#d9a551';g.fillRect(0,0,1,1);const H=s=>{g.beginPath();g.moveTo(.5,.5-.30*s);g.bezierCurveTo(.5-.1*s,.5-.52*s,.5-.50*s,.5-.46*s,.5-.46*s,.5-.04*s);g.bezierCurveTo(.5-.44*s,.5+.24*s,.5-.16*s,.5+.36*s,.5,.5+.48*s);g.bezierCurveTo(.5+.16*s,.5+.36*s,.5+.44*s,.5+.24*s,.5+.46*s,.5-.04*s);g.bezierCurveTo(.5+.50*s,.5-.46*s,.5+.1*s,.5-.52*s,.5,.5-.30*s);g.closePath()};H(1.02);g.fillStyle='#7c4c22';g.fill();H(.94);g.fillStyle='#fffaf3';g.fill();g.save();H(.94);g.clip();for(let i=0;i<70;i++){const a=i/70*TAU;g.strokeStyle='rgba(200,170,130,.28)';g.lineWidth=.008;for(const x of[.31,.69]){g.beginPath();g.moveTo(x+Math.cos(a)*.08,.46+Math.sin(a)*.08);g.lineTo(x+Math.cos(a)*.34,.46+Math.sin(a)*.36);g.stroke()}}for(const s of[-1,1]){g.fillStyle='rgba(150,96,52,.45)';g.beginPath();g.ellipse(.5+s*.12,.56,.07,.13,s*.5,0,TAU);g.fill()}g.restore()})},
  build(B){wings(B,{p:{n:10,ang:[78,50,16],len:[.30,.42,.42],w:[.056,.054,.040],tip:.72,curl:[.04,.10,.15]},s:{n:12,len:[.31,.33],w:.056},cov:[[.58,2],[.38,3],[.22,4]]});
    B.tail({n:12,ang:[4,24],len:.24,w:.044,cell:cell(6),prof:vane(.8,.7)});
    B.loft([[.285,.03,.05,.05],[.275,.03,.108,.108],[.235,.035,.132,.132],[.17,.03,.128,.128],[.09,.005,.118,.118],[0,-.01,.112,.108],[-.12,-.002,.085,.076],[-.24,0,.05,.036],[-.33,0,.025,.012]],{cell:BODY,mat:1,head:[.10,.18]});
    // dished face
    const n=B.q?30:12,keep=B.into;B.into=B.body;const N=[0,.05,1];const c=B.vert(2,1,0,0,[0,.02,.300,1],[0,0,1,0],uvIn(misc(0),.5,.5),1,.5);for(let r=1,p0=null;r<=4;r++){const row=[];for(let i=0;i<=n;i++){const a=i/n*TAU,q=r/4,x=Math.cos(a)*q,y=Math.sin(a)*q;const R=.118;row.push(B.vert(2,1,0,0,[x*R,.032+y*R,.292+.018*q*q-.030*Math.max(0,q-.8)*5+.012*Math.exp(-x*x*60)*(1-q),1],[x*-.16,y*-.12,1,0].map(k=>k/1.1),uvIn(misc(0),.5-x*.5,.5-y*.5),1,.5))}if(r==1)for(let i=0;i<n;i++)B.into.push(c,row[i],row[i+1]);else for(let i=0;i<n;i++)B.quad(p0[i],p0[i+1],row[i],row[i+1]);p0=row}B.into=keep;
    for(const s of[1,-1])B.ball(s*.044,.038,.300,.0155,{col:'#0c0808',mat:7,flat:1});B.dab([0,.028,.318],[0,-.030,.322],.0085,[0,.2,1],{col:'#e9c9a4',mat:6,hw:1,prof:vane(.4,.8),bow:.006});
    legs(B,{x:.035,y:-.07,z:-.14,len:.16,r:.012,col:'#f3e3c8',toe:.05})}});

bird({w:30,name:'Macaws',tag:'real',bg:'#cfe0d2',
  wing:{L:[.19,.22,.15],open:[22,-12,10],x:.07,y:.03,z:.05},
  flap:{up:38,down:-36,df:.52,lag:.08,droop:20,flex:12,tuck:.34,tw:16,twu:14,sweep:.10,dih:2},
  move:{spd:3,freq:2.7,pat:'flap',bob:.05,agile:2.2,turn:.6,heavy:.25},group:{kind:'solo2',n:2,gap:1.9,cam:{r:1.72,aim:.3}},solo:{cam:{r:1.3,aim:.3}},
  rope:{len:1.05,z:-.28,stiff:.85,grav:.10,flow:.10},tail:{z:-.26},
  mats:[{irid:.3,hue:.40,gloss:.3,thru:.55},{gloss:.15},{gloss:.25,thru:.4}],under:['#c33a22',.75],
  paint(P){P.feather(0,{c:[[0,'#1c50a6'],[.6,'#17408c'],[1,'#122a5c']],shaft:.3,edge:['#2f7fd0',.10,.5]});P.feather(1,{c:[[0,'#1f62b8'],[1,'#1b4f9f']],edge:['#3f98dc',.12,.6]});P.feather(2,{c:[[0,'#e0b51f'],[.7,'#f3c51d'],[1,'#3f9a3c']],edge:['#7fbe3a',.12,.5]});P.feather(3,{c:[[0,'#cf2a1b'],[.4,'#e8a21c'],[1,'#f6ca22']]});P.feather(4,{c:[[0,'#b81d16'],[1,'#dc2f1c']],edge:['#f05a2c',.10,.5]});P.feather(5,{c:[[0,'#c22a1c'],[1,'#d9402a']]});P.feather(6,{c:[[0,'#c0241a'],[.7,'#d42e1e'],[1,'#2a68b8']]});P.feather(7,{c:[[0,'#b51f18'],[.75,'#dd3320'],[1,'#7f2a55']],jit:.12});
    P.plumage({z0:.52,z1:-.34,rows:42,cols:28,size:z=>z>.24?.65:1,c:(z,t,r)=>{if(z>.36&&t>.26&&t<.72&&z<.49)return r()<.12?hex('#c43326'):hex('#f7ece2');if(z<-.16&&t<.6)return hex('#4aa7d8');return mixc('#d92c1a','#b91c14',r()*.6)}})},
  build(B){wings(B,{p:{n:10,ang:[80,52,18],len:[.30,.42,.46],w:[.05,.046,.030],tip:.5},s:{n:11,len:[.28,.30],w:.05},cov:[[.6,2],[.42,3],[.26,4]],liningCell:5});
    B.tail({n:8,ang:12,len:.34,w:.034,cell:cell(6),prof:vane(.6,.7)});for(let i=0;i<8;i++){const x=i/7*2-1;B.plume({x:x*.025,d:0,len:1.0-.62*Math.pow(Math.abs(x),.7),splay:x*.10,w:.030,cell:cell(7),mat:2,prof:vane(.35,.8),wave:.004,y:-.006*Math.abs(x)+.004*(i%2)})}
    torso(B,{zf:.48,hr:.105,hy:.03,nz:.24,nr:.095,bz:.06,br:.118,hz:-.15,hw:.08,zt:-.34,mat:1,eye:{r:.013,ring:'#f3e27a',rs:1.6,z:.85},beak:{len:.13,h:.075,w:.050,hook:1.15,down:.35,pow:.55,c:['#f2e6d2','#1a1517']}});legs(B,{x:.04,y:-.07,z:-.12,len:.05,r:.012,col:'#3b3634'})}});

bird({w:31,name:'Quetzal',tag:'real',bg:'#e9dccd',
  wing:{L:[.17,.19,.14],open:[24,-12,12],x:.075,y:.035,z:.05},
  flap:{up:54,down:-40,df:.52,lag:.09,droop:26,flex:14,tuck:.42,tw:16,twu:16,sweep:.12,dih:6},
  move:{spd:2.1,freq:2.6,pat:'flapglide',beats:[3,6],glide:[.4,.9],bob:.08,sink:.9,climb:.7,agile:2.3,turn:1.2,heavy:.24},cam:{r:1.85,aim:.85,yaw:75,sway:30,pitch:20,tilt:16},group:{},
  rope:{len:2.6,z:-.22,y:.02,stiff:.35,grav:.45,flow:.55},tail:{z:-.24},
  mats:[{irid:.4,hue:.66,gloss:.3,thru:.4},{irid:.7,hue:.68,gloss:.45,thru:.5},{irid:.7,hue:.68,gloss:.4}],
  paint(P){P.feather(0,{c:[[0,'#2e3038'],[1,'#17181d']],shaft:.3});P.feather(1,{c:[[0,'#1f3a34'],[1,'#1b2a2c']]});for(const i of[2,3,4])P.feather(i,{c:[[0,'#0f7a58'],[1,'#22a878']],edge:['#6fe0a8',.14,.7]});P.feather(5,{c:[[0,'#8c8a90'],[1,'#6a6870']]});P.feather(6,{c:[[0,'#f7f3ee'],[1,'#ffffff']],jit:.05});P.feather(7,{c:[[0,'#0f8a5e'],[.5,'#1fae7e'],[1,'#25b3a6']],jit:.22,edge:['#a7f2c4',.12,.6]});
    P.plumage({z0:.44,z1:-.32,rows:40,cols:28,rim:.16,c:(z,t,r)=>{if(t>.46&&z<.12)return mixc('#c4142a','#e0243a',r());if(t>.56&&z<.20)return hex('#12805c');return mixc('#158a62','#2fbf8c',r())}})},
  build(B){wings(B,{p:{n:10,ang:[80,54,26],len:[.30,.40,.42],w:[.05,.046,.034]},s:{n:10,len:[.29,.31],w:.05},cov:[[.62,2],[.44,3],[.28,4]],cmat:1});
    // plumed coverts that spill over the wing's edge
    B.row({n:7,s0:.2,s1:1.7,ao:[108,86],af:[112,104],len:[.34,.26],w:.022,si:.5,curl:.12,cell:cell(7),mat:1,layer:.05,prof:vane(.2,.8)});
    B.tail({n:8,ang:16,len:.36,w:.045,cell:cell(6),prof:vane(.8,.7)});
    const pl=[[-.03,2.55,-.24],[.03,2.4,.26],[-.02,1.9,-.13],[.02,1.7,.15],[-.01,1.25,-.06],[.01,1.1,.07]];pl.forEach(([x,len,sp],i)=>B.plume({x,d:0,len,splay:sp,w:.062,wave:.07,cell:cell(7),mat:1,prof:v=>lerp(.75,1,ss(0,.2,v))*Math.pow(1-v,.35)+.02,y:.01+i*.006,seed:.1+i*.21}));
    for(let i=0;i<7;i++){const x=i/6*2-1;B.plume({x:x*.05,d:-.02,len:.5-.12*Math.abs(x),splay:x*.16,w:.030,cell:cell(4),mat:1,y:.03,prof:vane(.4,.8),wave:.01})}
    torso(B,{zf:.42,hr:.092,hy:.045,nz:.22,nr:.088,ny:.03,bz:.05,br:.118,hz:-.13,hw:.08,zt:-.31,mat:2,eye:{r:.017},beak:{len:.05,h:.028,w:.030,c:['#efc23a']}});
    if(B.q)for(let i=0;i<34;i++){const a=(i/33-.5)*2.4,z=.40-.10*Math.abs(Math.sin(i*2.4)),r=.09;const n=[Math.sin(a)*.8,Math.cos(a*.7),0];B.dab([n[0]*r,.05+n[1]*r*.95,z],[n[0]*r*1.15,.075+n[1]*r*1.15,z-.02],.008,[0,.2,1],{col:'#2fc08e',mat:2,hw:1})}}});
