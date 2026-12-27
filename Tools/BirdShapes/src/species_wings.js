// ---------- membranes: butterflies, moths, a dragonfly, a bat ----------
const FW=[-.02,-.58,1.02,.27],HW=[-.02,-.16,.84,.74];
const fore=[[0,-.05],[.30,-.24],[.66,-.45],[.92,-.52],[.985,-.45],[.93,-.24],[.84,-.02],[.70,.17],[.42,.19],[.14,.13],[0,.07]];
const hind=[[0,-.08],[.24,-.13],[.52,-.08],[.73,.08],[.78,.30],[.68,.50],[.48,.64],[.28,.68],[.13,.52],[.05,.24],[0,.06]];
const fveins=[[[0,-.03],[.34,-.22],[.70,-.42],[.95,-.49]],[[.05,-.02],[.42,-.20],[.78,-.33],[.96,-.36]],[[.42,-.20],[.70,-.20],[.93,-.20]],[[.44,-.12],[.68,-.10],[.88,-.07]],[[.40,-.05],[.62,.0],[.80,.06]],[[.30,.0],[.50,.07],[.66,.17]],[[.03,.03],[.22,.08],[.46,.18]],[[.05,-.01],[.24,-.03],[.42,-.05],[.45,-.12],[.42,-.20]]];
const hveins=[[[0,-.05],[.30,-.05],[.58,-.02],[.74,.10]],[[.30,-.02],[.55,.08],[.78,.24]],[[.32,.08],[.54,.22],[.74,.40]],[[.30,.16],[.46,.34],[.60,.56]],[[.24,.20],[.34,.42],[.44,.65]],[[.16,.18],[.21,.42],[.28,.66]],[[.03,.02],[.09,.26],[.15,.52]],[[.04,0],[.20,.0],[.32,.05],[.32,.14],[.22,.20],[.10,.14]]];
const ink=(g,L,c,w)=>{g.strokeStyle=c;for(const v of L){for(let i=0;i<14;i++){const x=i/14,p=spline(v,x),q=spline(v,x+.09);g.lineWidth=w*(1.35-x*.8);g.beginPath();g.moveTo(...p);g.lineTo(...q);g.stroke()}}};
const eyespot=(g,a,b,s,cs)=>{cs.forEach(([c,k,dx=0])=>{g.fillStyle=c;g.beginPath();g.ellipse(a+dx*s,b,s*k,s*k*1.08,0,0,TAU);g.fill()})};
const lepFlap={up:80,down:-36,df:.44,lag:.05,lagc:.10,droop:14,flex:18,tuck:.06,tw:16,twu:22,sweep:.05,dih:20,dih2:0,camber:.12,hold:.55};

bird({w:3,name:'Glasswing',tag:'real',bg:'#b4c2ab',tex:1024,soft:1,wing:{shut:[24,0,0],x:.02,y:.02,z:.03},
  flap:{...lepFlap,up:72},move:{spd:1.0,freq:3.4,pat:'flapglide',beats:[5,12],glide:[.2,.5],bob:.02,agile:5,heavy:.12},act:flit({jink:1.8}),cam:{r:1.28,pitch:32,tilt:20},group:{tight:2.2},
  mats:[{irid:.25,hue:.95,gloss:.45,thru:.3},{gloss:.1}],
  paint(P){const wing=(R,r,out,V,bd,sp)=>wingArt(P,R,r,(g,px,q)=>{g.save();cut(g,out);g.fillStyle='rgba(220,236,232,.10)';g.fillRect(-1,-1,3,3);
        // smoky rust border with a white slash
        for(const[w,c]of bd){g.strokeStyle=c;g.lineWidth=w;curve(g,out,true);g.stroke()}sp?.(g);ink(g,V,'#3a2522',px*3.2);g.restore();g.strokeStyle='#2b1a19';g.lineWidth=px*2.5;curve(g,out,true);g.stroke()});
    wing(LEP.fw,FW,fore,fveins,[[.16,'rgba(66,36,30,.92)'],[.10,'rgba(168,74,40,.9)'],[.045,'rgba(44,26,25,.96)']],g=>{g.fillStyle='rgba(255,252,246,.9)';g.beginPath();g.moveTo(.70,-.42);g.quadraticCurveTo(.80,-.30,.74,-.16);g.quadraticCurveTo(.70,-.28,.62,-.38);g.fill()});
    wing(LEP.hw,HW,hind,hveins,[[.17,'rgba(66,36,30,.92)'],[.11,'rgba(186,86,44,.92)'],[.045,'rgba(44,26,25,.96)']],g=>{g.fillStyle='rgba(255,250,242,.85)';for(const[a,b]of[[.66,.42],[.55,.56],[.40,.62]]){g.beginPath();g.arc(a,b,.016,0,TAU);g.fill()}})},
  build(B){B.sheet({r:HW,cell:LEP.hw,h:-.012,ph:.05});B.sheet({r:FW,cell:LEP.fw,h:0});lepBody(B,{col:'#33231f',fuzz:'#8a6a52',r:.036,len:.72,ab:[.9,.8]})}});

bird({w:4,name:'Morpho',tag:'real',bg:'#cfd8c6',tex:1024,wing:{shut:[24,0,0],x:.02,y:.02,z:.03},
  flap:{...lepFlap,up:84,down:-42,lag:.07,lagc:.13,flex:24,hold:.7},move:{spd:1.35,freq:2.5,pat:'flapglide',beats:[3,7],glide:[.35,.9],bob:.02,agile:4.5,heavy:.14},act:flit({jink:1.5,g:5}),cam:{r:1.28,pitch:38,tilt:20},group:{tight:2.4},
  mats:[{irid:1.7,hue:.40,gloss:.4,thru:.05,rim:.1},{gloss:.1},{thru:.7}],
  paint(P){const top=(R,r,out,V,isF)=>wingArt(P,R,r,(g,px,q)=>{g.save();cut(g,out);const cg=g.createRadialGradient(.3,isF?-.12:.18,.05,.35,isF?-.12:.2,.85);cg.addColorStop(0,'#0d49c4');cg.addColorStop(.35,'#1f86f2');cg.addColorStop(.62,'#2f9cf8');cg.addColorStop(1,'#0f3f9e');g.fillStyle=cg;g.fillRect(-1,-1,3,3);dust(g,px,q,P.S*9,r,(a,b,r)=>r()<.5?'#6cc7ff':'#0a3fae',.024);
        g.strokeStyle='#0b0d18';g.lineWidth=isF?.15:.12;curve(g,out,true);g.stroke();dust(g,px,q,P.S*3,r,(a,b,r)=>null);if(isF){g.fillStyle='#0b0d18';g.beginPath();g.moveTo(.62,-.5);g.quadraticCurveTo(.80,-.34,.86,-.02);g.lineTo(1.1,-.1);g.lineTo(1,-.6);g.fill()}
        ink(g,V,'rgba(8,16,46,.75)',px*2.4);g.fillStyle='#eef4ff';const dots=isF?[[.88,-.42],[.895,-.33],[.88,-.24],[.855,-.14],[.82,-.04],[.77,.06]]:[[.74,.22],[.72,.36],[.64,.49],[.52,.59],[.38,.64]];for(const[a,b]of dots){g.beginPath();g.ellipse(a,b,.012,.017,0,0,TAU);g.fill()}g.restore()});
    top(LEP.fw,FW,fore,fveins,1);top(LEP.hw,HW,hind,hveins,0);
    const und=(R,r,out,V,E)=>wingArt(P,R,r,(g,px,q)=>{g.save();cut(g,out);g.fillStyle='#7a5a42';g.fillRect(-1,-1,3,3);dust(g,px,q,P.S*8,r,(a,b,r)=>mixc('#5b3f2f','#a98662',r()),.03);for(const[w,c]of[[.10,'#4d3528'],[.065,'#c9a87c'],[.045,'#4d3528'],[.02,'#b88e62']]){g.strokeStyle=c;g.lineWidth=w;curve(g,out,true);g.stroke()}ink(g,V,'rgba(60,38,28,.8)',px*2.4);for(const[a,b,s]of E)eyespot(g,a,b,s,[['#d9b06a',1],['#1d1210',.82],['#c98a3a',.55],['#1d1210',.42],['#f7f1ff',.13,-.1]]);g.restore()});
    und(LEP.fu,FW,fore,fveins,[[.72,-.30,.055],[.70,-.12,.065],[.62,.03,.06]]);und(LEP.hu,HW,hind,hveins,[[.52,.06,.07],[.57,.28,.055],[.48,.42,.075],[.34,.50,.055]])},
  build(B){B.sheet({r:HW,cell:LEP.hu,h:-.018,ph:.05,mat:2});B.sheet({r:HW,cell:LEP.hw,h:-.012,ph:.05});B.sheet({r:FW,cell:LEP.fu,h:-.006,mat:2});B.sheet({r:FW,cell:LEP.fw,h:0});lepBody(B,{col:'#1d1a22',fuzz:'#33405e',r:.040,len:.56})}});

// Tiffany by way of a swallowtail: every cell its own poured glass, leaded in bronze
const sFore=[[0,-.05],[.26,-.26],[.60,-.48],[.90,-.56],[.99,-.50],[.95,-.32],[.80,-.10],[.62,.10],[.38,.18],[.14,.13],[0,.07]];
const sHind=[[0,-.08],[.22,-.12],[.48,-.06],[.66,.08],[.70,.26],[.62,.40],[.60,.54],[.66,.72],[.64,.86],[.57,.84],[.52,.68],[.45,.56],[.34,.60],[.22,.58],[.12,.46],[.05,.24],[0,.06]];const SHR=[-.02,-.16,.76,.92];
bird({w:5,name:'Cathedral',tag:'ornate',bg:'#2c2440',tex:1024,wing:{shut:[24,0,0],x:.02,y:.02,z:.03},sun:[.15,.55,-.75],
  flap:{...lepFlap,up:70,down:-30,lag:.07,lagc:.10},move:{spd:.9,freq:1.7,pat:'flapglide',beats:[3,6],glide:[.6,1.4],bob:.02,agile:3.5,heavy:.2},act:flit({jink:1.1,g:3.2,rock:12}),cam:{r:1.15,pitch:18,tilt:24},group:{tight:2.2},
  mats:[{thru:1.5,gloss:.8,lit:.9,glow:.10,rim:.2},{gloss:.6,irid:.3,hue:.1}],
  paint(P){const glass=(R,r,out,pal,lines,rings,jewels)=>wingArt(P,R,r,(g,px,q)=>{g.save();cut(g,out);g.fillStyle='#2a1a3a';g.fillRect(-1,-1,3,3);
        // panes: nearest-seed cells, each with its own pour of colour
        const seeds=[];for(let i=0;i<90;i++){const a=lerp(r[0],r[2],q()),b=lerp(r[1],r[3],q());seeds.push([a,b,ramp(pal,clamp(Math.hypot(a,b*1.0)/1.0+(q()-.5)*.10)),q()])}const N=P.S>800?150:90;for(let j=0;j<N;j++)for(let i=0;i<N;i++){const a=lerp(r[0],r[2],i/N),b=lerp(r[1],r[3],j/N),l=Math.hypot(a,b),t=Math.atan2(b,a);let k=0,d=9;const wa=a+.018*Math.sin(b*40),wb=b+.018*Math.sin(a*36);seeds.forEach((s,n)=>{const e=(s[0]-wa)**2+(s[1]-wb)**2;if(e<d){d=e;k=n}});const st=.5+.5*Math.sin(l*46+t*9+seeds[k][3]*20+Math.sin(a*22)*1.6);g.fillStyle=css(lum(seeds[k][2],(st-.45)*.34));g.fillRect(a,b,(r[2]-r[0])/N*1.3,(r[3]-r[1])/N*1.3)}
        // whiplash leading
        const lead=(p,w)=>{g.strokeStyle='#1a120f';g.lineWidth=w*1.0;curve(g,p);g.stroke();g.strokeStyle='#c99a4a';g.lineWidth=w*.34;curve(g,p);g.stroke()};
        for(const x of rings){const p=out.map(([a,b])=>[a*x,b*x]);g.strokeStyle='#1a120f';g.lineWidth=.016;curve(g,p,true);g.stroke();g.strokeStyle='#c99a4a';g.lineWidth=.005;curve(g,p,true);g.stroke()}
        for(const p of lines)lead(p,.020);for(const[a,b,s,c]of jewels){g.fillStyle='#1a120f';g.beginPath();g.arc(a,b,s*1.32,0,TAU);g.fill();const jg=g.createRadialGradient(a-s*.3,b-s*.3,s*.1,a,b,s);jg.addColorStop(0,'#fff');jg.addColorStop(.25,c);jg.addColorStop(1,css(lum(c,-.35)));g.fillStyle=jg;g.beginPath();g.arc(a,b,s,0,TAU);g.fill()}
        g.restore();g.strokeStyle='#1a120f';g.lineWidth=.036;curve(g,out,true);g.stroke();g.strokeStyle='#d9ad5c';g.lineWidth=.012;curve(g,out,true);g.stroke()});
    const swirl=(a,b,r0,dir,ph)=>Array.from({length:14},(_,i)=>{const k=i/13,q=r0*(1-k*.86),t=ph+dir*k*7.2;return[a+Math.cos(t)*q,b+Math.sin(t)*q]});
    glass(LEP.fw,FW,sFore,[[0,'#f6e3ae'],[.28,'#eeb554'],[.50,'#d9752f'],[.70,'#a8323a'],[.88,'#5e1f3f'],[1,'#2f6f6a']],[...fveins.slice(0,7),swirl(.58,-.26,.12,1,.4),swirl(.44,.02,.09,-1,2)],[.80,.90],[[.58,-.26,.022,'#ffe06a'],[.44,.02,.018,'#9fd6b8'],[.90,-.47,.020,'#f0c070']]);
    glass(LEP.hw,SHR,sHind,[[0,'#f6e3ae'],[.25,'#cfcf7a'],[.48,'#6f9e6c'],[.68,'#2c7a78'],[.86,'#8c2f45'],[1,'#e08a3c']],[...hveins.slice(1,7),swirl(.42,.26,.12,-1,1),[[.50,.60],[.56,.70],[.61,.84]]],[.84],[[.42,.26,.026,'#d8543c'],[.40,.50,.022,'#ffd050'],[.61,.79,.020,'#f2b060']])},
  build(B){B.sheet({r:SHR,cell:LEP.hw,h:-.012,ph:.06});B.sheet({r:FW,cell:LEP.fw,h:0});lepBody(B,{col:'#3a2417',fuzz:'#d9a94e',antCol:'#d9ad5c',r:.042,len:.62,ab:[1,.9]})}});

const lF=[[0,-.05],[.20,-.22],[.52,-.37],[.84,-.42],[.94,-.36],[.88,-.20],[.74,-.04],[.60,.12],[.40,.20],[.16,.16],[0,.08]];
const lH=[[0,-.06],[.24,-.08],[.46,.04],[.54,.22],[.50,.40],[.44,.56],[.43,.76],[.47,.98],[.56,1.18],[.64,1.34],[.62,1.44],[.52,1.42],[.42,1.26],[.35,1.02],[.30,.78],[.24,.58],[.14,.44],[.05,.24],[0,.08]];const LHR=[-.02,-.14,.70,1.48];
bird({w:6,name:'Luna',tag:'real',bg:'#3d4660',tex:1024,wing:{shut:[22,0,0],x:.02,y:.02,z:.03},sun:[.2,.8,-.35],
  flap:{...lepFlap,up:66,down:-40,df:.48,lag:.09,lagc:.30,flex:26,tw:14,twu:18,hold:.35},move:{spd:.75,freq:1.9,pat:'flap',bob:.02,agile:3,heavy:.2},act:flit({jink:1.0,g:3.4,rock:16,pitch:20}),cam:{r:1.35,pitch:16,tilt:26,yaw:80},group:{tight:2},
  mats:[{thru:.62,rim:.6,glow:0},{rim:.6}],
  paint(P){const w=(R,r,out,V,E)=>wingArt(P,R,r,(g,px,q)=>{g.save();cut(g,out);const cg=g.createRadialGradient(.1,.05,.02,.2,.3,1.3);cg.addColorStop(0,'#eef6d6');cg.addColorStop(.3,'#cdeab2');cg.addColorStop(.65,'#a5dbab');cg.addColorStop(1,'#f0e6a6');g.fillStyle=cg;g.fillRect(-1,-1,3,4);dust(g,px,q,P.S*9,r,(a,b,r)=>r()<.5?'#f4fbe2':'#9fd3a0',.03);g.strokeStyle='#f0dd8c';g.lineWidth=.035;curve(g,out,true);g.stroke();ink(g,V,'rgba(142,178,120,.55)',px*2.6);for(const[a,b,s]of E)eyespot(g,a,b,s,[['#3c2a3e',1.15],['#f2c85a',.95],['#e9f5cf',.6],['#7a3a5e',.34,.15],['#fff',.16,-.2]]);g.restore()});
    w(LEP.fw,FW,lF,fveins.map(v=>v.map(([a,b])=>[a*.93,b*.8+.02])),[[.50,-.14,.042]]);wingArt(P,LEP.fw,FW,(g,px)=>{g.strokeStyle='#8a4a70';g.lineWidth=.032;curve(g,lF.slice(0,5));g.stroke()});
    w(LEP.hw,LHR,lH,[[[0,-.02],[.24,0],[.46,.08]],[[.12,.06],[.32,.18],[.51,.32]],[[.14,.12],[.30,.40],[.40,.70],[.46,1.0],[.57,1.38]],[[.10,.12],[.22,.42],[.32,.76],[.40,1.10],[.55,1.40]]],[[.30,.20,.046]])},
  build(B){B.sheet({r:LHR,cell:LEP.hw,h:-.014,ph:.06,grid:[[5,12],[8,22],[14,40]][B.q]});B.sheet({r:FW,cell:LEP.fw,h:0});lepBody(B,{col:'#f6efe0',fuzz:'#fffaf0',r:.062,len:.48,ab:[1.2,1],feathery:1,antCol:'#c98a5a',ant:.30})}});

const dF=[[0,-.035],[.30,-.075],[.66,-.085],[.93,-.07],[1,-.02],[.94,.045],[.66,.085],[.30,.075],[0,.03]],dH=[[0,-.035],[.30,-.07],[.62,-.075],[.88,-.05],[.94,.0],[.86,.08],[.58,.14],[.26,.17],[.06,.12],[0,.04]];const DFR=[-.02,-.12,1.02,.12],DHR=[-.02,-.10,.97,.20];
bird({w:7,name:'Dragonfly',tag:'real',bg:'#d3dccd',tex:1024,soft:1,wing:{shut:[10,0,0],x:.015,y:.05,z:.05},
  flap:{up:30,down:-26,df:.5,lag:.05,lagc:.2,droop:4,flex:8,tuck:0,tw:26,twu:34,sweep:.05,dih:6,dih2:0,camber:0},blur:{n:4,d:.05,a:.62},
  move:{spd:3,freq:5.5,pat:'flap',bob:.006,agile:5,heavy:.09,g:6},act:hoverDart({up:4,spd:6.5,stay:[.7,1.8]}),cam:{r:1.12,pitch:26,tilt:20,sway:60},
  mats:[{irid:.5,hue:.9,gloss:.7,thru:.3},{irid:.55,hue:.60,gloss:.6}],
  paint(P){const w=(R,r,out)=>wingArt(P,R,r,(g,px,q)=>{g.save();cut(g,out);g.fillStyle='rgba(214,232,226,.20)';g.fillRect(-1,-1,3,3);g.fillStyle='rgba(200,130,40,.28)';g.beginPath();g.ellipse(0,0,.20,.2,0,0,TAU);g.fill();
        // five long veins, then a net of small cells between them
        const L=[-.050,-.030,-.004,.028,.062];g.strokeStyle='rgba(40,28,24,.95)';for(const y of L){g.lineWidth=px*2.2;curve(g,[[0,y*.35],[.4,y*1.1],[.75,y*1.25],[.99,y*.7]]);g.stroke()}g.strokeStyle='rgba(46,34,30,.72)';g.lineWidth=px*1.2;for(let i=1;i<74;i++){const a=i/74+q()*.006;for(let k=0;k<7;k++){const b=-.09+k*.040+(i%2)*.012;g.beginPath();g.moveTo(a,b);g.lineTo(a+(q()-.5)*.012,b+.030+a*.01);g.stroke()}}
        g.fillStyle='rgba(120,52,24,.95)';g.beginPath();g.moveTo(.80,-.085);g.lineTo(.90,-.078);g.lineTo(.89,-.052);g.lineTo(.79,-.058);g.fill();g.restore();g.strokeStyle='rgba(34,24,22,.98)';g.lineWidth=px*3;curve(g,out,true);g.stroke()});w(LEP.fw,DFR,dF);w(LEP.hw,DHR,dH);
    P.box([0,.44,.6,.42],(g,W,H)=>{const q=g.createLinearGradient(0,0,0,1);q.addColorStop(0,'#17606a');q.addColorStop(.28,'#1fa08a');q.addColorStop(.36,'#1a7f8c');q.addColorStop(1,'#1d5fb0');g.fillStyle=q;g.fillRect(0,0,1,1);for(let i=0;i<10;i++){const y=.34+i*.066;g.fillStyle='#10212c';g.fillRect(0,y,1,.014);g.fillStyle='rgba(150,240,220,.5)';g.fillRect(.4,y+.02,.2,.024)}g.fillStyle='#0f2228';g.fillRect(.47,0,.06,1);for(let i=0;i<60;i++){g.fillStyle='rgba(200,255,230,.10)';g.fillRect(P.r(),P.r(),.12,.006)}})},
  build(B){const g=[[8,3],[18,5],[34,8]][B.q];
    const shift=(r,z)=>[r[0],r[1]-z,r[2],r[3]-z];B.sheet({r:shift(DHR,-.16),cell:LEP.hw,h:-.01,ph:.34,grid:g});B.sheet({r:shift(DFR,0),cell:LEP.fw,h:.01,grid:g});
    B.loft([[.20,.03,.02,.02],[.185,.035,.045,.05],[.15,.04,.05,.052],[.12,.035,.022,.022],[.09,.03,.05,.065],[0,.02,.075,.095],[-.12,.015,.062,.080],[-.2,.02,.030,.034],[-.30,.022,.026,.026],[-.6,.022,.021,.021],[-.9,.018,.023,.021],[-1.12,.012,.026,.018],[-1.18,.01,.008,.006]],{cell:[0,.44,.6,.42],mat:1,head:[.1,.13]});
    for(const s of[1,-1])B.ball(s*.034,.055,.165,.043,{col:'#2f9aa8',mat:7,flat:.95});for(let i=0;i<3;i++)B.pair([[.03,-.05,.06-i*.05],[.07,-.10,.10-i*.07],[.045,-.15,.05-i*.08]],.0035,{col:'#141a1c',m:5})}});

// fruit bat: five long fingers with a skin between them
const bat=[[0,-.04],[.18,-.16],[.38,-.20],[.52,-.24],[.60,-.23],[.80,-.17],[1.0,.02],[.93,.05],[.86,.13],[.80,.27],[.71,.20],[.62,.20],[.55,.36],[.46,.28],[.37,.28],[.30,.42],[.20,.36],[.10,.40],[0,.42]];const BR=[-.02,-.28,1.02,.46];
bird({w:26,name:'Flying fox',tag:'real',bg:'#e4a878',tex:1024,sun:[.1,.42,-.85],wing:{shut:[46,0,0],x:.055,y:.02,z:.02},
  flap:{up:48,down:-46,df:.56,lag:.09,lagc:.16,droop:34,flex:26,tuck:.42,tw:20,twu:20,sweep:.16,dih:6,camber:.9},move:{spd:1.9,freq:1.75,pat:'flap',bob:.12,agile:2.2,turn:.9,heavy:.26},cam:{pitch:4,tilt:16,r:1.18},group:{},
  mats:[{thru:1.5,rim:.3,gloss:.1},{rim:.7},{thru:.4}],
  paint(P){wingArt(P,[0,0,1,.62],BR,(g,px,q)=>{g.save();cut(g,bat);const cg=g.createRadialGradient(.2,.05,.05,.3,.05,.85);cg.addColorStop(0,'#5a3226');cg.addColorStop(.5,'#6e3a2b');cg.addColorStop(1,'#4b2a26');g.fillStyle=cg;g.fillRect(-1,-1,3,3);
      for(let i=0;i<150;i++){const a=q()*1,b=lerp(-.2,.42,q());g.strokeStyle='rgba(30,12,12,.20)';g.lineWidth=px*(1+q()*1.6);let x=a,y=b,t=Math.atan2(b-.02,a-.4)+(q()-.5);g.beginPath();g.moveTo(x,y);for(let k=0;k<8;k++){t+=(q()-.5)*.7;x+=Math.cos(t)*.02;y+=Math.sin(t)*.02;g.lineTo(x,y)}g.stroke()}
      for(let i=0;i<70;i++){const x=i/70;g.strokeStyle='rgba(255,170,120,.10)';g.lineWidth=px*2;g.beginPath();g.moveTo(x*.98,-.2+x*.05);g.quadraticCurveTo(x*.9+.02,.1,x*.92,.44);g.stroke()}g.restore();
      const bone=(p,w)=>{g.strokeStyle='#2a1512';for(let i=0;i<20;i++){g.lineWidth=w*(1.2-i/20*.85);g.beginPath();g.moveTo(...spline(p,i/20));g.lineTo(...spline(p,(i+1.6)/20));g.stroke()}};bone([[0,-.01],[.12,-.09],[.24,-.10]],.046);bone([[.24,-.10],[.40,-.19],[.55,-.235]],.036);bone([[.55,-.235],[.80,-.165],[.99,.018]],.020);bone([[.55,-.235],[.70,-.05],[.80,.26]],.018);bone([[.55,-.235],[.58,.02],[.55,.35]],.018);bone([[.24,-.10],[.27,.15],[.30,.40]],.012);bone([[.55,-.235],[.56,-.275]],.02)});
    P.plumage({R:[0,.625,1,.25],z0:.40,z1:-.26,rows:60,cols:60,jit:.24,c:(z,t,r)=>z>.13&&z<.24?mixc('#e8a24a','#c9772c',r()):z>.24?mixc('#5a3a30','#7a5244',r()):mixc('#3a2524','#54362f',r())})},
  build(B){B.sheet({r:BR,cell:[0,0,1,.62],grid:[[10,6],[24,14],[44,26]][B.q]});for(const s of[1,-1]);
    const C=[0,.64,1,.23];B.loft([[.405,-.006,.012,.012],[.39,-.006,.022,.020],[.35,.0,.030,.028],[.31,.015,.054,.054],[.26,.02,.062,.064],[.19,.012,.072,.074],[.08,-.01,.095,.10],[-.06,-.012,.085,.088],[-.18,-.005,.055,.05],[-.25,0,.02,.02]],{cell:[0,.5,1,.375].map((v,i)=>[0,.625,1,.25][i]),mat:1,head:[.14,.26]});
    B.eye(.318,.032,.046,.013,{col:'#1b0f0c',ring:'#8a4a22',rs:1.2,rmat:7});B.ball(0,-.002,.405,.013,{col:'#1d1212',mat:7});for(const s of[1,-1])B.dab([s*.036,.058,.275],[s*.062,.125,.255],.026,[s*.25,.1,1],{col:'#33211f',mat:2,hw:1,prof:vane(.25,.8)});
    const n=[20,120,260][B.q];for(let i=0;i<n;i++){const a=i*2.399,z=.25-.42*((i*.618)%1),N=[Math.cos(a),Math.sin(a),0],R=z>.15?.068:.085*(1-Math.max(0,-z-.05)*2.6);B.dab([N[0]*R,.0+N[1]*R,z],[N[0]*R*1.18,N[1]*R*1.18,z-.05],.006,N,{col:z>.13?lum('#e39a44',(i%7-3)*.05):lum('#4a302b',(i%7-3)*.05),mat:1,prof:v=>1-v*.8})}}});
