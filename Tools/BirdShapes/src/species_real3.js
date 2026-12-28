// ---------- real birds, large ----------
bird({w:38,name:'Peregrine',tag:'real',bg:'#b9c2cf',
  wing:{L:[.19,.21,.15],open:[24,-18,24],shut:[78,-58,98],x:.065,y:.03,z:.06},
  flap:{up:40,down:-32,df:.55,lag:.08,droop:20,flex:12,tuck:.35,tw:15,twu:14,sweep:.10,dih:3},
  move:{spd:3,freq:3,pat:'flap',bob:.05,agile:2.4,heavy:.22},group:{tight:9,ty:1},cam:{sway:22,yaw:72,pitch:10,tilt:12,r:1.15},
  // climb, tip over, fold to a teardrop, fall, and spend it all on the pull-out
  act(b,dt,F,t){b.k-=dt;b.st??=3;b.hd??=.6;if(b.k<0){b.st=(b.st+1)%4;b.k=[3.4,.55,2.3,1.9][b.st]}b.hd+=.28*wob(t*.5,b.s)*dt;const f=[Math.sin(b.hd),0,Math.cos(b.hd)];let W;b.foldT=0;b.fm=1;b.roll=0;b.spreadT=.2;if(b.st==0){W=[f[0]*2.7,1.0,f[2]*2.7];b.force=!(b.k<1.7&&b.k>1.0)}else if(b.st==1){W=[f[0]*2.2,-1.5,f[2]*2.2];b.roll=1.25;b.force=false;b.foldT=.35}else if(b.st==2){W=[f[0]*4.2,-9,f[2]*4.2];b.foldT=.93;b.force=false;b.spreadT=0;b.roll=.5*Math.sin((2.3-b.k)*2.6)}else{W=[f[0]*7,1.6+b.k,f[2]*7];b.force=false;b.foldT=.18*clamp(b.k-.8);b.spreadT=.7}return F.move(b,W,dt,b.st==3?13:11)},
  tail:{z:-.27},mats:[{thru:.5},{}],under:['#c9bfb4',.35],
  paint(P){P.feather(0,{c:[[0,'#56606f'],[1,'#262a33']],shaft:.28,bars:[.2,.35,.5].map(v=>[v,.05,'#c9b8a4',.35])});P.feather(1,{c:[[0,'#5c6778'],[1,'#3f4756']],bars:[.3,.5,.7].map(v=>[v,.06,'#8b95a4',.45])});for(const i of[2,3,4])P.feather(i,{c:[[0,'#56627a'],[1,'#667287']],edge:['#9aa5b6',.12,.6],bars:[[.6,.07,'#3c4658',.5]]});P.feather(5,{c:[[0,'#efe2cf'],[1,'#e4d5c0']],bars:[.25,.45,.65,.85].map(v=>[v,.055,'#443b3a',.8])});P.feather(6,{c:[[0,'#6c7687'],[1,'#4d5666']],bars:[.2,.34,.48,.62,.76].map(v=>[v,.05,'#2a2f3a',.7]),edge:['#f0e6d6',.06,.8]});
    P.plumage({z0:.42,z1:-.34,rows:44,cols:30,size:z=>z>.2?.6:1,c:(z,t,r)=>{if(z>.24){if(t<.40)return hex('#2b303c');if(t<.66&&z<.36&&z>.275)return hex('#22262f');return hex('#f6ead8')}if(t>.42){if(z>.14)return hex('#f4e4cd');return Math.sin(z*150)>.35?hex('#3d3535'):hex('#eedfc9')}return Math.sin(z*90)>.5?hex('#465063'):hex('#5d687b')}})},
  build(B){wings(B,{p:{n:10,ang:[84,54,22],len:[.25,.44,.52],w:[.044,.040,.026],si:.05,tip:.40,curl:[.02,.05,.08]},s:{n:12,len:[.27,.26],w:.044},cov:[[.56,2],[.36,3],[.22,4]]});
    B.tail({n:12,ang:[3,16],len:.32,w:.040,cell:cell(6),prof:vane(.8,.65)});
    torso(B,{zf:.39,hr:.078,hy:.032,nz:.2,nr:.082,bz:.05,br:.118,hz:-.14,hw:.07,zt:-.32,mat:1,eye:{r:.016,ring:'#efc63e',rs:1.4},beak:{len:.045,h:.028,hook:1.1,pow:.6,c:['#e9c23e','#3f4a58']}});legs(B,{x:.035,y:-.06,z:-.15,len:.05,r:.009,col:'#eac03a',toe:.035})}});

const longneck=o=>[[o.nz1,o.y1,o.nr,o.nr],[o.nz2,o.y2,o.nr*1.05,o.nr*1.05],[o.nz3,o.y3,o.nr*1.35,o.nr*1.4]];
bird({w:39,name:'Snow geese',tag:'real',bg:'#e6c9b3',
  wing:{L:[.20,.22,.15],open:[22,-14,12],x:.075,y:.03,z:.0},
  flap:{up:34,down:-30,df:.55,lag:.08,droop:20,flex:14,tuck:.32,tw:14,twu:13,sweep:.09,dih:3},
  move:{spd:3.2,freq:2.1,pat:'flap',bob:.06,agile:2,turn:.45,heavy:.35},group:{kind:'vee',n:11,gap:2.0,back:.72,wave:.16,cam:{r:6.5,yaw:115,sway:30,pitch:14,tilt:14}},solo:{cam:{r:1.25}},
  tail:{z:-.32},mats:[{thru:1,rim:.3},{rim:.4}],sun:[.5,.5,.1],
  paint(P){P.feather(0,{c:[[0,'#e9e5e0'],[.22,'#8a8788'],[.34,'#23222a'],[1,'#131218']],shaft:.3});P.feather(1,{c:[[0,'#f3f0eb'],[1,'#fffdfa']],jit:.06});for(const i of[2,3,4])P.feather(i,{c:[[0,'#f1eee9'],[1,'#fffefb']],jit:.05,edge:['#ffffff',.1,.5]});P.feather(5,{c:[[0,'#f6f3ee'],[1,'#ffffff']],jit:.05});P.feather(6,{c:[[0,'#f3f0eb'],[1,'#ffffff']],jit:.05});
    P.plumage({z0:.76,z1:-.42,rows:50,jit:.05,rim:.05,c:(z,t,r)=>z>.62?mixc('#fffdf8','#eccfa6',r()*.7):hex('#fffdf9')})},
  build(B){wings(B,{p:{n:10,ang:[80,52,20],len:[.28,.42,.46],w:[.046,.042,.028],tip:.5},s:{n:14,len:[.27,.29],w:.044},cov:[[.58,2],[.38,3],[.22,4]]});
    B.tail({n:12,ang:26,len:.20,w:.040,cell:cell(6),prof:vane(.75,.7)});
    torso(B,{zf:.76,hr:.060,hy:.035,neck:longneck({nr:.036,nz1:.58,y1:.028,nz2:.42,y2:.018,nz3:.27,y3:.0}),nz:.24,nr:.075,ny:-.005,bz:.04,br:.128,by:-.03,hz:-.18,hw:.09,zt:-.40,mat:1,head:[.3,.66],eye:{r:.010},beak:{len:.085,h:.034,w:.028,pow:.6,c:['#e88a86','#2b1d20']}});legs(B,{x:.035,y:-.07,z:-.24,len:.12,r:.010,col:'#d9707a',toe:.05})}});

bird({w:40,name:'Flamingos',tag:'real',bg:'#cfe0e0',
  wing:{L:[.21,.23,.15],open:[18,-12,10],x:.05,y:.02,z:.0},
  flap:{up:36,down:-34,df:.54,lag:.09,droop:20,flex:16,tuck:.30,tw:14,twu:13,sweep:.08,dih:2},
  move:{spd:3,freq:1.9,pat:'flap',bob:.05,agile:1.8,turn:.55,heavy:.35},group:{kind:'vee',n:7,gap:.9,back:2.1,wave:.24,cam:{r:4.3,yaw:78,sway:26,pitch:10,tilt:16}},solo:{cam:{r:1.35}},
  tail:{z:-.24},mats:[{thru:1.1,rim:.3},{rim:.4}],sun:[.3,.8,.3],
  paint(P){P.feather(0,{c:[[0,'#2a1a20'],[1,'#120c10']],shaft:.3});P.feather(1,{c:[[0,'#3a1c24'],[1,'#160d11']]});P.feather(2,{c:[[0,'#e2324a'],[1,'#f0566a']],edge:['#ff9aa4',.14,.6]});P.feather(3,{c:[[0,'#ea4a5e'],[1,'#f9808c']],edge:['#ffc0c2',.14,.6]});P.feather(4,{c:[[0,'#f59aa2'],[1,'#fcc0c2']],edge:['#ffe2de',.12,.6]});P.feather(5,{c:[[0,'#e4364f'],[1,'#f2647a']]});P.feather(6,{c:[[0,'#f7b6b8'],[1,'#fcd6d2']]});
    P.plumage({z0:1.02,z1:-.32,rows:54,cols:26,jit:.07,c:(z,t,r)=>mixc('#fbd2cd','#f5a3a6',ss(-.1,.75,z)+(r()-.5)*.3)})},
  build(B){wings(B,{p:{n:11,ang:[80,52,18],len:[.26,.40,.42],w:[.046,.042,.028],tip:.55},s:{n:16,len:[.25,.27],w:.042},cov:[[.66,2],[.46,3],[.28,4]]});
    B.tail({n:8,ang:22,len:.13,w:.034,cell:cell(6),prof:vane(.7,.7)});
    torso(B,{zf:1.00,hr:.050,hy:-.045,neck:[[.86,-.03,.024,.024],[.68,-.045,.023,.023],[.50,-.055,.025,.025],[.34,-.035,.034,.036]],nz:.24,nr:.06,ny:-.015,bz:.04,br:.112,by:-.02,hz:-.13,hw:.075,zt:-.30,mat:1,head:[.4,.9],eye:{r:.009,ring:'#f6e27a',rs:1.4}});
    const K=[[.965,-.045,.034,.036],[.995,-.055,.028,.034],[1.03,-.078,.022,.030],[1.045,-.115,.018,.024],[1.04,-.145,.010,.012],[1.034,-.156,.002,.003]].reverse();B.loft(K.map(([z,y,a,b])=>[z+(y+.05)*.0,y,a,b]),{n:12,m:16,hw:1,mat:6,col:'#f6e4dc'});B.tube([[0,-.105,1.040],[0,-.135,1.042],[0,-.158,1.034]],[.022,.016,.003],{col:'#171216',mat:6,hw:1});
    legs(B,{x:.022,y:-.05,z:-.16,len:.86,r:.0085,col:'#f28d98',toe:.09})}});

bird({w:46,name:'Albatross',tag:'real',bg:'#93a6b1',
  wing:{L:[.33,.36,.13],open:[15,-13,15],shut:[60,-45,90],x:.038,y:.02,z:.02},
  flap:{up:20,down:-18,df:.55,lag:.10,droop:14,flex:8,tuck:.16,tw:9,twu:8,sweep:.04,dih:-2,dih2:-10,camber:.8},
  move:{spd:3.6,freq:1.1,pat:'soar',bob:.03,agile:1.5,heavy:.45,g:1.9},group:{tight:3.5},cam:{r:1.12,yaw:52,sway:50,pitch:30,tilt:26},
  // dynamic soaring: climb into the wind, roll over the top, slide down it, skim, again
  act(b,dt,F,t){const p=t*.62,h=Math.sin(p),d=.75*Math.sin(p*.5+.3);b.force=(p%TAU)>5.4&&(p%TAU)<5.75;return F.move(b,[Math.sin(d*1.5)*3.6,1.5*h,Math.cos(d*1.5)*(3.6+.8*Math.cos(p))],dt)},
  tail:{z:-.25},mats:[{thru:.5},{rim:.4}],under:['#f3f1ec',.80],
  paint(P){P.feather(0,{c:[[0,'#3a3636'],[1,'#17151a']],shaft:.3});P.feather(1,{c:[[0,'#2e2b2e'],[1,'#1d1b20']],edge:['#5e5a5c',.1,.5]});P.feather(2,{c:[[0,'#2c2a2e'],[1,'#3b373a']],edge:['#6d686a',.14,.5]});P.feather(3,{c:[[0,'#38353a'],[1,'#59555a']],edge:['#c9c4c0',.14,.6]});P.feather(4,{c:[[0,'#57545a'],[1,'#a5a1a2']],edge:['#efece6',.16,.7]});P.feather(5,{c:[[0,'#ffffff'],[1,'#f7f5f0']],jit:.05});P.feather(6,{c:[[0,'#fbf9f5'],[.7,'#f3f0ea'],[1,'#2a272b']],jit:.06});
    P.plumage({z0:.40,z1:-.32,rows:42,cols:28,jit:.05,rim:.05,c:(z,t,r)=>{if(t>.5||z>.16||z<-.17){return Math.abs(t-.42)<.07&&z>.31&&z<.345?hex('#6d6c74'):hex('#fdfbf6')}return mixc('#fbf9f4','#8d8a8c',ss(.16,.02,z)*(.4+.6*r())*ss(.6,.2,t))}})},
  build(B){wings(B,{p:{n:10,ang:[84,54,17],len:[.12,.22,.31],w:[.030,.028,.020],tip:.4,curl:[.0,.01,.02]},s:{n:30,len:[.145,.125],w:.025,lo:.4},cov:[[.62,2],[.44,3],[.28,4]],covn:.7,arm:[.030,.026,.018,.009],alula:0});
    B.tail({n:12,ang:24,len:.115,w:.026,cell:cell(6),prof:vane(.75,.7)});
    torso(B,{zf:.35,hr:.052,hy:.018,nz:.19,nr:.055,ny:.008,bz:.03,br:.084,by:-.012,hz:-.14,hw:.055,zt:-.27,mat:1,eye:{r:.009},beak:{len:.115,h:.024,w:.018,hook:.85,pow:.35,c:['#f0c9b4','#e39a86']}})}});

bird({w:49,name:'Turkey vulture kettle',tag:'real',bg:'#ded3bd',
  wing:{L:[.21,.25,.15],open:[16,-10,2],x:.05,y:.03,z:.04},
  flap:{up:40,down:-30,df:.57,lag:.10,droop:24,flex:18,tuck:.35,tw:14,twu:14,sweep:.08,dih:17,dih2:6,flut:.012},
  move:{spd:1.9,freq:1.25,pat:'soar',beats:[1,3],glide:[7,18],bob:.12,agile:1.5,heavy:.5,g:2.2,rock:.24,rise:.30},group:{kind:'kettle',n:9,r:3.1,high:7,still:[0,0,0],cam:{r:5.7,world:1,yaw:30,sway:20,pitch:-14,tilt:12,spin:.05}},
  solo:{kind:'solo',n:1,move:{circle:1,turn:.55},cam:{r:1.15}},
  tail:{z:-.28},mats:[{thru:.85},{},{thru:.3,gloss:.2}],under:['#9a9087',.0],sun:[.2,.9,.1],
  paint(P){P.feather(0,{c:[[0,'#a59a90'],[.6,'#8f857c'],[1,'#4a403b']],shaft:.32});P.feather(1,{c:[[0,'#a2978d'],[.8,'#8b8078'],[1,'#4f443e']]});for(const i of[2,3,4])P.feather(i,{c:[[0,'#2f2622'],[1,'#4a3a31']],edge:['#8a6f58',.16,.65]});P.feather(5,{c:[[0,'#2c2421'],[1,'#3a2f2a']]});P.feather(6,{c:[[0,'#8d837a'],[1,'#5a4f48']]});
    P.plumage({z0:.27,z1:-.36,rows:32,c:(z,t,r)=>mixc('#2e2521','#4b3b32',r())})},
  build(B){wings(B,{p:{n:10,ang:[80,46,4],len:[.36,.46,.38],w:[.050,.042,.027],curl:[.06,.17,.26],tip:.76},s:{n:14,len:[.33,.35],w:.050},cov:[[.56,2],[.40,3],[.26,4]]});
    B.tail({n:12,ang:[4,18],len:[.42,.34],w:.042,cell:cell(6),prof:vane(.82,.65)});
    B.loft([[.27,.01,.03,.03],[.24,.005,.075,.075],[.17,0,.094,.094],[.05,-.012,.105,.105],[-.1,-.004,.085,.078],[-.24,0,.05,.034],[-.36,0,.022,.010]],{cell:BODY,mat:1});
    B.loft([[.375,.020,.010,.010],[.365,.022,.030,.030],[.325,.026,.040,.041],[.28,.018,.034,.034],[.22,.008,.032,.032]],{col:'#c43a34',mat:2,head:[.2,.3]});B.eye(.342,.034,.037,.008,{col:'#1a0f0e'});beak(B,.37,.018,{len:.062,h:.021,hook:1.1,pow:.45,c:['#f3e3cd','#e6cfb4']});
    if(B.q)for(let i=0;i<18;i++){const a=i/18*TAU;const n=[Math.cos(a),Math.sin(a),.1];B.dab([n[0]*.062,n[1]*.062,.25],[n[0]*.088,n[1]*.088,.18],.022,nrm(n),{cell:cell(4),mat:1})}}});

bird({w:48,name:'Lammergeier',tag:'real',bg:'#c3cad6',
  wing:{L:[.22,.27,.17],open:[20,-16,10],x:.055,y:.03,z:.05},
  flap:{up:34,down:-30,df:.58,lag:.11,droop:24,flex:18,tuck:.36,tw:14,twu:14,sweep:.09,dih:1,dih2:3,flut:.008},
  move:{spd:2.6,freq:1.15,pat:'flapglide',beats:[2,4],glide:[3,5.5],bob:.12,agile:1.4,turn:.42,heavy:.5,g:2.4},cam:{r:1.15,sway:46},group:{},
  tail:{z:-.24},mats:[{thru:.4},{rim:.4}],under:['#6f6a6c',.0],
  paint(P){P.feather(0,{c:[[0,'#5b5a62'],[.5,'#35343c'],[1,'#1d1c23']],shaft:.32,quill:'#d9d4cc',edge:['#7e7c84',.08,.5]});P.feather(1,{c:[[0,'#66646c'],[1,'#34323a']],quill:'#d9d4cc',edge:['#8a8890',.1,.5]});for(const i of[2,3,4])P.feather(i,{c:[[0,'#2c2b33'],[1,'#4a4850']],quill:'#efe6d6',draw(g){g.fillStyle='#f0e4cc';g.beginPath();g.moveTo(.47,.4);g.lineTo(.53,.4);g.lineTo(.60,.97);g.lineTo(.40,.97);g.fill()}});P.feather(5,{c:[[0,'#25242b'],[1,'#3a3840']],quill:'#cfc6b8'});P.feather(6,{c:[[0,'#57555e'],[1,'#2d2b33']],quill:'#d9d4cc'});P.feather(7,{c:[[0,'#e8a55e'],[1,'#f8dcae']],jit:.2});
    P.plumage({z0:.40,z1:-.36,rows:42,cols:28,jit:.12,c:(z,t,r)=>{if(z>.31)return hex('#fbf1de');if(z>.17||t>.44)return mixc('#f0b062','#d97a2c',ss(.32,.05,z)*.8+r()*.25);return r()<.2?hex('#efe4cd'):hex('#2f2d35')}})},
  build(B){wings(B,{p:{n:10,ang:[82,52,14],len:[.32,.46,.46],w:[.048,.042,.026],curl:[.04,.10,.18],tip:.55},s:{n:18,len:[.30,.30],w:.044},cov:[[.58,2],[.42,3],[.26,4]]});
    B.tail({n:12,ang:[3,26],len:x=>.56-.30*x,w:.044,cell:cell(6),prof:vane(.72,.6)});
    torso(B,{zf:.385,hr:.056,hy:.022,nz:.24,nr:.066,bz:.05,br:.110,hz:-.14,hw:.08,zt:-.32,mat:1,eye:{r:.010,ring:'#d8261c',rs:1.75,pupil:0},beak:{len:.085,h:.027,hook:1.1,pow:.4,c:['#cfc6b8','#8d857c']}});
    for(const s of[1,-1]){B.dab([s*.012,.036,.392],[s*.046,.034,.315],.014,[s*.7,.6,.2],{col:'#17151a',hw:1,mat:0,bow:.012});B.dab([s*.007,-.004,.398],[s*.007,-.056,.376],.010,[s*.5,.1,1],{col:'#17151a',hw:1,mat:0})}
    // lancet feathers round the neck
    if(B.q)for(let i=0;i<40;i++){const a=i*2.399,z=.29-(i%5)*.03;const n=[Math.cos(a),Math.sin(a),0],r=.062+(.29-z)*.28;B.dab([n[0]*r,.014+n[1]*r,z],[n[0]*r*1.28,.008+n[1]*r*1.28,z-.085],.017,nrm([n[0],n[1],.3]),{cell:cell(7),mat:1,prof:vane(.2,.8)})}
    legs(B,{x:.035,y:-.07,z:-.14,len:.10,r:.018,col:'#e9a55c',toe:.05,mat:1})}});

bird({w:51,name:'Condor',tag:'real',bg:'#aab0c0',
  wing:{L:[.23,.28,.17],open:[14,-9,2],x:.065,y:.035,z:.06},
  flap:{up:38,down:-30,df:.60,lag:.12,droop:26,flex:20,tuck:.34,tw:13,twu:13,sweep:.08,dih:5,dih2:5,flut:.01},
  move:{spd:1.9,freq:.82,pat:'soar',beats:[1,2],glide:[6,12],bob:.17,agile:1.1,circle:1,turn:.30,heavy:.7,g:1.8},cam:{r:1.12,sway:50,pitch:24,tilt:30},group:{},
  tail:{z:-.24},mats:[{gloss:.12,thru:.35},{gloss:.1},{gloss:.2,thru:.3,rim:.6},{thru:.6}],under:['#23212a',.0],
  paint(P){P.feather(0,{c:[[0,'#2d2b35'],[1,'#0f0e14']],shaft:.32,jit:.2});P.feather(1,{c:[[0,'#c9c6c6'],[.9,'#f1efec'],[1,'#6f6c70']],jit:.09,quill:'#8a8688'});P.feather(2,{c:[[0,'#34323c'],[.55,'#4a4751'],[.6,'#e9e6e3'],[1,'#fbfaf7']],jit:.09});for(const i of[3,4])P.feather(i,{c:[[0,'#1c1b22'],[1,'#33313b']],edge:['#5b5864',.12,.5]});P.feather(5,{c:[[0,'#17161c'],[1,'#26242c']]});P.feather(6,{c:[[0,'#1f1d25'],[1,'#121117']]});P.feather(7,{c:[[0,'#e6e2de'],[1,'#ffffff']],jit:.14});
    P.plumage({z0:.23,z1:-.36,rows:32,c:(z,t,r)=>mixc('#17161c','#2f2d36',r())})},
  build(B){wings(B,{p:{n:10,ang:[80,44,0],len:[.40,.46,.36],w:[.054,.043,.028],curl:[.08,.24,.36],tip:.80,base:.4},s:{n:16,len:[.36,.39],w:.054},cov:[[.55,2],[.38,3],[.25,4]]});
    B.tail({n:12,ang:31,len:.235,w:.060,cell:cell(6),prof:vane(.86,.78)});
    // deep in the chest , broad across the back , short
    B.loft([[.205,-.004,.055,.052],[.185,-.004,.100,.096],[.12,-.010,.134,.132],[.03,-.022,.146,.146],[-.08,-.016,.132,.124],[-.19,-.002,.094,.070],[-.30,.004,.048,.020]],{cell:BODY,mat:1});
    // bare head, folded skin, comb
    B.loft([[.352,.012,.010,.010],[.342,.014,.027,.027],[.304,.020,.036,.038],[.264,.014,.034,.035],[.228,.002,.043,.043],[.185,-.006,.056,.056]],{col:'#96524c',mat:2,head:[.18,.27]});
    B.dab([0,.040,.362],[0,.052,.290],.011,[1,.0,0],{col:'#8a3f3a',mat:2,hw:1,bow:.0});B.dab([0,.036,.366],[0,.058,.290],.013,[0,1,.2],{col:'#7c3834',mat:2,hw:1,bow:.010});B.eye(.314,.029,.033,.0085,{ring:'#b98a5a',rs:1.3,rmat:2});beak(B,.347,.010,{len:.060,h:.023,hook:1.1,pow:.45,c:['#efe0c4','#d9c6a6']});
    // the white ruff
    const n=[14,40,90][B.q];for(let i=0;i<n;i++){const a=i*2.399,k=i/n;const N=[Math.cos(a),Math.sin(a),0],r=.052+.026*k;B.dab([N[0]*r,-.004+N[1]*r,.232-.03*k],[N[0]*(r+.048),-.004+N[1]*(r+.048),.196-.06*k],.022,nrm([N[0]*.4,N[1]*.4,1]),{cell:cell(7),mat:3,prof:vane(.5,.6),lift:.008})}}});
