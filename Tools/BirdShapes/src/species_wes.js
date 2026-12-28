// ---------- after Wes: the seven island birds, December 2025 ----------
bird({w:44,name:'Temple strips',tag:'wes',bg:'#e6e6e6',wing:{x:.11,y:.02,z:.02,shut:[58,0,0]},
  flap:{up:40,down:-30,df:.57,lag:.13,lagc:.14,droop:24,flex:20,tuck:.26,tw:14,twu:14,sweep:.12,dih:8,camber:.5},move:{spd:2,freq:1.1,pat:'flapglide',beats:[2,4],glide:[1.6,3],bob:.12,agile:1.6,turn:.7,heavy:.45},cam:{r:1.34,aim:.44,pitch:40,tilt:20,yaw:75},group:{},
  rope:{len:2.1,z:.30,stiff:.8,grav:.10,flow:.10},mats:[FLAT],paint(P){},
  build(B){const c=['#f4e09a','#f0dc97','#dcc888','#cdb87a','#e7d28e'];fan(B,{n:15,x0:.34,x1:1,f0:.02,w:[.030,.028,.022],cols:c,h:0,push:[.02,.05]});fan(B,{n:15,x0:0,x1:.52,f0:.10,w:.030,cols:c,h:.004});fan(B,{n:16,x0:0,x1:.8,f0:.02,f1:.52,w:.026,cols:['#c9b476','#bda86b','#e0cb8c'],h:.016});fan(B,{n:12,x0:0,x1:.45,f0:0,f1:.26,w:.022,cols:['#b9a467','#d6c183'],h:.026});
    fan(B,{n:9,x0:.05,x1:.9,f0:0,f1:.36,w:.026,cols:['#d8c384','#c4af73'],h:-.016});B.stroke([[.02,.0],[.20,-.12],[.44,-.18],[.72,-.16],[1.0,-.02]],.022,{col:'#f6e4a2',h:.03,sq:9});
    scatter(B,{n:120,len:2.05,rad:[.03,.095,.085,.05,.018,.005],size:[.10,.17,.17,.15,.12,.07],cols:c.concat(['#bda86b']),asp:.17,sq:8});}});

bird({w:45,name:'Cave stones',tag:'wes',bg:'#b1a9b9',wing:{x:.12,y:.02,z:.02,shut:[58,0,0]},
  flap:{up:34,down:-30,df:.62,lag:.17,lagc:.20,droop:26,flex:22,tuck:.22,tw:12,twu:12,sweep:.10,dih:4,camber:.5},move:{spd:1.4,freq:.8,pat:'flapglide',beats:[2,3],glide:[1.2,2.4],bob:.20,agile:1.0,turn:.5,heavy:.8},cam:{r:1.34,aim:.44,pitch:26,tilt:20,yaw:72},group:{},
  rope:{len:2.1,z:.34,stiff:.7,grav:.22,flow:.08},mats:[{...FLAT,lit:.42}],paint(P){},
  // every stone keeps its own time: the farther from the shoulder, the later it hears about it
  build(B){const c=['#6b6871','#5d5a63','#7f7b85','#75717b','#514e57'],r=B.r;const E=EDGE,T=TRAIL;const pebble=(a,b,s,asp,rot,h,k)=>{const col=c[Math.floor(r()*c.length)],o={rot,asp,loose:.012,push:.05*a,ph:.06*r()*a,shape:t=>1+.06*Math.sin(t*2+k)+.04*Math.sin(t*3+k*2),dome:.05};const seed=r();B.blob(a,b,s,{...o,h,col,edge:lum(col,-.10),seed});if(B.q&&r()<.6)B.blob(a,b,s*.60,{...o,h:h+.007,col:lum(col,r()<.5?-.16:.14),edge:lum(col,r()<.5?-.12:.10),seed})};
    const row=(n,x0,x1,f0,f1,m,s,h)=>{for(let i=0;i<n;i++){const x=lerp(x0,x1,i/(n-1)),e=spline(E,x),t=spline(T,x),an=Math.atan2(t[1]-e[1],t[0]-e[0]);for(let j=0;j<m;j++){const f=lerp(f0,f1,(j+.5)/m)+(r()-.5)*.05;pebble(lerp(e[0],t[0],f)+(r()-.5)*.02,lerp(e[1],t[1],f)+(r()-.5)*.02,along(s,x)*(.85+r()*.35),.36,an+(r()-.5)*.25,h+(r()-.5)*.018,i*3+j)}}};
    row(9,.42,1,.05,1,3,[.095,.10,.085],0);row(9,0,.46,.12,1,4,.070,.0);row(9,0,.7,0,.42,2,.058,.022);if(B.q)row(8,0,.9,0,.6,2,.055,-.02);
    const m=B.q?90:36;for(let i=0;i<m;i++){const k=Math.pow((i+.5)/m,1.1),R=spline([.03,.085,.09,.06,.03,.008],k),L=spline([.09,.15,.16,.12,.09,.05],k)*(.6+r()*.7),a=i*2.399,col=c[Math.floor(r()*c.length)],d=k*2.0+(r()-.5)*.04,rr=R*(.5+r()*.6),lo=lerp(.004,.03,k);B.bit({a,d,len:L,w:L*.32,r:rr,col,sq:2.1,loose:lo,seed:i/m});if(B.q&&i%2)B.bit({a,d:d+L*.2,len:L*.6,w:L*.18,r:rr+.006,col:lum(col,i%4==1?-.16:.14),sq:2.1,loose:lo,seed:i/m})}}});

bird({w:35,name:'Shipwreck coral',tag:'wes',bg:'#fbf8ea',wing:{x:.13,y:.02,z:.02,shut:[52,0,0]},
  flap:{up:36,down:-34,df:.52,lag:.16,lagc:.30,droop:22,flex:26,tuck:.18,tw:16,twu:16,sweep:.10,dih:6,camber:.4},move:{spd:1.5,freq:1.0,pat:'flap',bob:.10,agile:1.6,turn:.7,heavy:.45},cam:{r:1.34,aim:.44,pitch:30,tilt:24,yaw:70},group:{},
  rope:{len:1.75,z:.32,stiff:.6,grav:.10,flow:.35},mats:[{...FLAT,lit:.30}],paint(P){},
  build(B){const r=B.r;const branch=(a,b,an,len,w,col,dep,h,side,o={})=>{const pts=[[a,b]];let x=a,y=b,t=an;const n=4;for(let i=0;i<n;i++){t+=(r()-.5)*(o.wig??.55);x+=Math.cos(t)*len/n;y+=Math.sin(t)*len/n;pts.push([x,y]);if(dep>0&&i>0){const k=o.kids??1;for(let j=0;j<k;j++)branch(x,y,t+(r()<.5?1:-1)*(.45+r()*.5),len*(.42+r()*.22),w*.62,col,dep-1,h+(r()-.5)*.012,side,o)}}
      B.stroke(pts,[w,w*.75,w*.45],{sides:[side],col,h,sq:14,push:.05*a,loose:.004,m:B.q==0?3:B.q==1?5:9})};const dd=B.q==2?2:1;
    for(const s of[1,-1]){const main=s>0?['#c08360','#9f6f55']:['#c98f76','#e2a08c'],tip=s>0?['#dcb587','#c9a27c','#b9ad95']:['#eeb2a6','#e6968d','#d8c9a9'];
      for(let i=0;i<4;i++)branch(.03,.02+i*.03,-.42+i*.16,.72-.06*i,.020,main[i%2],dd,.012,s,{wig:.35});
      for(let i=0;i<(B.q?9:4);i++)branch(.06+i*.055,.03+r()*.05,.75+r()*.7,.27,.011,['#a9d6d8','#c4e4e2','#93c6cc'][i%3],dd,-.012-r()*.01,s,{kids:2,wig:.4});
      const e=EDGE;for(let i=0;i<10;i++){const x=.55+i*.05,p=spline(EDGE,x),q=spline(TRAIL,x);B.stroke([[lerp(p[0],q[0],.05),lerp(p[1],q[1],.05)],[lerp(p[0],q[0],.55)+.02,lerp(p[1],q[1],.45)],q],.022,{sides:[s],col:tip[i%3],h:.002+r()*.014,push:.05,sq:4})}
      for(let i=0;i<(B.q?26:10);i++){const x=r()*.55,p=spline(EDGE,x),q=spline(TRAIL,x),f=r()*.55;B.blob(lerp(p[0],q[0],f),lerp(p[1],q[1],f),.018+r()*.022,{sides:[s],col:['#a8bfa4','#e0a37b','#8fb7ae','#d98a63','#cfd3a6'][i%5],h:.026+r()*.01,asp:.75,rot:r()*3,loose:.006})}
      // a brain coral at each shoulder, folded like one
      B.blob(.09,-.045,.062,{sides:[s],col:'#b98a63',h:.036,asp:.85,dome:.4});if(B.q)for(let i=0;i<9;i++){const a=i/9*TAU;B.stroke([[.09+Math.cos(a)*.012,-.045+Math.sin(a)*.012],[.09+Math.cos(a+.5)*.032,-.045+Math.sin(a+.5)*.028],[.09+Math.cos(a+.1)*.050,-.045+Math.sin(a+.1)*.042]],.0055,{sides:[s],col:'#7e5b41',h:.052,sq:6})}}
    scatter(B,{n:80,len:1.7,rad:[.03,.07,.075,.055,.04,.02],size:[.06,.10,.10,.09,.07,.045],cols:['#cf8a63','#a9c2a2','#e9bd8e','#8fb9b4','#d9a27e','#b9cfae','#c9674f'],asp:.38,sq:2.1,loose:[.002,.012]});
    const m=B.q?20:6;for(let i=0;i<m;i++)B.bit({a:i*1.9,d:.25+i/m*1.1,len:.16,w:.007,r:.085,bow:.03,twist:1.2,col:i%2?'#a9d6d8':'#c9674f',sq:9})}});

bird({w:43,name:'Mossed ruin',tag:'wes',bg:'#dfe2dc',wing:{x:.12,y:.02,z:.02,shut:[55,0,0]},
  flap:{up:30,down:-26,df:.60,lag:.10,lagc:.06,droop:20,flex:10,tuck:.30,tw:12,twu:12,sweep:.10,dih:3,camber:.3},move:{spd:1.9,freq:.9,pat:'flapglide',beats:[1,3],glide:[2,4],bob:.15,agile:1.1,turn:.45,heavy:.7},cam:{r:1.34,aim:.44,pitch:36,tilt:20,yaw:76},group:{},
  rope:{len:1.9,z:.30,stiff:.9,grav:.08,flow:.05},mats:[{...FLAT,lit:.46},{...FLAT,lit:.4}],paint(P){},
  build(B){const g=['#9d9d94','#b5b5ac','#8b8a82','#c6c5bc','#7d7b73'],m=['#8a9c55','#75894a','#9caf66'];fan(B,{n:13,x0:.42,x1:1.02,f0:.0,w:[.026,.022,.016],cols:g,sq:22,bow:.03,h:0,dh:.03,push:[.0,.03]});fan(B,{n:13,x0:.02,x1:.5,f0:.1,f1:.98,w:.024,cols:g,sq:24,bow:.0,h:.0,dh:.03,rag:.08});fan(B,{n:12,x0:0,x1:.7,f0:0,f1:.45,w:.028,cols:g.concat(m),sq:14,bow:.04,h:.024});
    const r=B.r;for(let i=0;i<(B.q?46:14);i++){const x=r()*r()*.75,p=spline(EDGE,x),q=spline(TRAIL,x),f=r()*.55;B.blob(lerp(p[0],q[0],f),lerp(p[1],q[1],f)-.01,.022+r()*.032,{col:m[i%3],h:.040+r()*.02,asp:.7,rot:r()*3,shape:t=>1+.16*Math.sin(t*5+i),dome:.4,mat:1})}
    B.stroke([[.02,-.01],[.24,-.13],[.46,-.185],[.80,-.145],[1.06,-.035]],.020,{col:'#c9c8c0',h:.03,sq:26});
    scatter(B,{n:84,len:1.8,rad:[.03,.08,.075,.05,.026,.006],size:[.10,.16,.17,.17,.16,.12],cols:g.concat(['#8a9c55']),asp:.17,sq:20});for(let i=0;i<(B.q?26:8);i++)B.bit({a:i*2.4,d:.08+r()*1.0,len:.09,w:.035,r:.085,col:m[i%3],sq:2,mat:1})}});

bird({w:37,name:'Branch and leaf',tag:'wes',bg:'#dcb48e',wing:{x:.12,y:.02,z:.02,shut:[52,0,0]},
  flap:{up:46,down:-34,df:.55,lag:.13,lagc:.22,droop:24,flex:24,tuck:.26,tw:16,twu:16,sweep:.12,dih:8,camber:.5},move:{spd:1.9,freq:1.25,pat:'flapglide',beats:[3,6],glide:[.8,1.8],bob:.13,agile:1.8,turn:.8,heavy:.35},cam:{r:1.28,aim:.38,pitch:28,tilt:22,yaw:72},group:{},
  rope:{len:1.75,z:.32,stiff:.6,grav:.14,flow:.3},mats:[{...FLAT,lit:.42},{...FLAT,lit:.46,thru:.5}],paint(P){},
  build(B){const r=B.r,L=['#8fa84e','#a2ba5c','#7c9643','#b3c86c','#96ad52'],K=['#7a5340','#6a4636','#8c6149'];const E=[[.02,.02],[.18,-.08],[.40,-.15],[.62,-.15],[.80,-.07],[.92,.06]],T=[[.05,.28],[.22,.40],[.42,.42],[.62,.38],[.78,.30],[.88,.20]];
    const n=[40,150,300][B.q];for(let i=0;i<n;i++){const x=Math.pow(r(),.8),p=spline(E,x),q=spline(T,x),f=.10+r()*.95,an=Math.atan2(q[1]-p[1],q[0]-p[0])+(r()-.5)*.9,a=lerp(p[0],q[0],f),b=lerp(p[1],q[1],f),s=(.030+r()*.020)*(B.q==0?1.7:B.q==1?1.15:1);B.blob(a,b,s,{rot:an,asp:.52,h:(r()-.5)*.05,col:L[i%5],edge:lum(L[i%5],-.05),loose:.010+.012*x,push:.05*x,mat:1,shape:t=>1+.10*Math.cos(t*2),dome:.12})}
    const br=(pts,w,c)=>B.stroke(pts,[w,w*.8,w*.4],{col:c,h:.028,sq:18,m:B.q?14:5});br([[-.02,.0],[.16,-.07],[.40,-.10],[.62,-.07],[.84,.05]],.017,K[0]);for(let i=0;i<9;i++){const x=.06+i*.082,p=spline([[-.02,.0],[.16,-.07],[.40,-.10],[.62,-.07],[.84,.05]],x),q=spline(T,Math.min(x+.10,1));br([p,[lerp(p[0],q[0],.5)-.02,lerp(p[1],q[1],.42)],[lerp(p[0],q[0],.92),lerp(p[1],q[1],.9)]],.0085,K[i%3]);if(B.q)br([[lerp(p[0],q[0],.45),lerp(p[1],q[1],.4)],[lerp(p[0],q[0],.6)+.05,lerp(p[1],q[1],.5)],[lerp(p[0],q[0],.75)+.09,lerp(p[1],q[1],.62)]],.005,K[(i+1)%3])}
    // two vines wound round each other for a spine
    const m=B.q?26:12;for(let i=0;i<m;i++)for(const s of[0,1])B.bit({a:s*Math.PI+i/m*9,d:i/m*1.7,len:1.7/m*1.25,w:lerp(.020,.005,i/m),r:lerp(.030,.018,i/m),twist:9/m*1.25,col:K[s],sq:40});for(let i=0;i<(B.q?60:20);i++){const k=r();B.bit({a:i*2.4,d:.10+k*1.55,len:.085,w:.026,r:.05+.03*(1-k),col:L[i%5],loose:.008,mat:1,sq:2})}}});

bird({w:34,name:'Line drawing',tag:'wes',bg:'#a2939c',wing:{x:.10,y:.02,z:.02,shut:[55,0,0]},soft:0,
  flap:{up:46,down:-36,df:.53,lag:.12,lagc:.10,droop:24,flex:18,tuck:.32,tw:14,twu:14,sweep:.12,dih:7,camber:.3},move:{spd:2.3,freq:1.6,pat:'flapglide',beats:[3,6],glide:[.8,1.7],bob:.09,agile:2.2,turn:.9,heavy:.28},cam:{r:1.15,aim:.3,pitch:32,tilt:20,yaw:68},group:{},
  rope:{len:1.6,z:.36,stiff:.75,grav:.06,flow:.10},mats:[{lit:0,glow:.55,rim:0,thru:0,under:0}],paint(P){},flecks:1,
  build(B){const c0='#ffffff',c1='#cdf0f2',c2='#fdf0d2';const l=(p,o={})=>B.stroke(p,o.w??.0065,{cols:o.c||[[0,c1],[1,c2]],h:o.h||0,sq:40,m:B.q==0?Math.max(5,p.length*2):p.length*(B.q==1?4:7),push:(p[0][0])*.04});const ring=(a,b,s,c)=>l(Array.from({length:9},(_,i)=>[a+Math.cos(i/8*TAU)*s,b+Math.sin(i/8*TAU)*s]),{c:[[0,c||c1],[1,c||c1]]});
    // the hand: long open loops
    l([[.52,-.12],[.74,-.19],[.98,-.18],[1.05,-.14],[.98,-.115],[.76,-.12],[.60,-.07]],{c:[[0,c1],[.5,c0],[1,c2]],w:.008});l([[.60,-.03],[.78,-.06],[.96,-.07],[1.0,-.045]],{});l([[.58,.02],[.76,.03],[.92,.055]],{});l([[.56,.06],[.70,.11],[.86,.16]],{});l([[.52,.10],[.62,.18],[.74,.25]],{});ring(1.0,-.02,.015,c2);ring(.945,.066,.014,c2);ring(.878,.172,.014,c2);ring(.752,.264,.014,c2);
    // the arm
    l([[.0,.0],[.10,-.10],[.24,-.155],[.40,-.16],[.52,-.12],[.44,-.09],[.30,-.10],[.18,-.06]],{c:[[0,c0],[1,c1]],w:.008});l([[.05,.06],[.16,.0],[.32,-.04],[.48,-.05],[.56,-.01]],{});
    // the scribbled coverts
    for(let k=0;k<3;k++)l(Array.from({length:12},(_,i)=>{const x=i/11;return[.10+x*.40,.06+k*.055+.028*Math.sin(x*15+k*2)]}),{c:[[0,c2],[1,c1]],w:.005});l(Array.from({length:14},(_,i)=>{const k=i/13,a=k*9;return[.24+Math.cos(a)*(.075*(1-k)+.01),.13+Math.sin(a)*(.06*(1-k)+.01)]}),{w:.0055});
    // scalloped hem
    for(let i=0;i<7;i++){const x=.04+i*.075,y=.27+.045*Math.sin(i*.6);l([[x,y],[x+.012,y+.035],[x+.0375,y+.048],[x+.063,y+.035],[x+.075,y]],{w:.0055});l([[x+.0375,y-.10],[x+.0375,y+.02]],{w:.0045});if(i%2)l([[x+.018,y-.05],[x+.057,y-.05]],{w:.0045})}
    // body: a chain of little marks
    const M=(o)=>B.bit({w:.006,sq:30,r:.03,...o,cols:[[0,c0],[1,c1]]});for(const s of[0,Math.PI]){M({a:s,d:.10,len:.28,r:.05,bow:.02,w:.008});M({a:s,d:.40,len:.34,r:.045,bow:.018});M({a:s,d:.76,len:.36,r:.035,bow:.014});M({a:s,d:1.14,len:.40,r:.02,bow:.006});for(let i=0;i<14;i++){const d=.16+i*.09;M({a:s+.0,d,len:.012,w:.045-.02*i/14,r:.012,sq:30});M({a:s+(i%2?.5:-.5),d:d+.03,len:.05,r:.055-.02*i/14,bow:.012,w:.005})}}
    for(let i=0;i<8;i++)for(const s of[0,1])M({a:s*Math.PI+.5,d:.02+.0,len:.10,r:.035,bow:.012});for(const s of[0,Math.PI])for(let i=0;i<8;i++){const t=i/8*TAU;M({a:s+Math.cos(t)*.32,d:.035+Math.sin(t)*.024,len:.022,r:.040,w:.004})}
    if(B.q)for(let i=0;i<10;i++)for(const s of[0,Math.PI])M({a:s,d:.3+i*.11,len:.02,w:.010,r:.075-.03*i/10,sq:2})}});

bird({w:36,name:'Kelp',tag:'wes',bg:'#8c98b2',wing:{x:.12,y:.02,z:.02,shut:[45,0,0]},
  flap:{up:44,down:-40,df:.54,lag:.30,lagc:.42,droop:16,flex:26,tuck:.12,tw:20,twu:20,sweep:.10,dih:4,camber:.2},move:{spd:1.4,freq:.85,pat:'flap',bob:.16,agile:1.4,turn:.8,heavy:.5},cam:{r:1.34,aim:.44,pitch:22,tilt:26,yaw:72},group:{},
  rope:{len:2.0,z:.34,stiff:.35,grav:.06,flow:.75},mats:[{...FLAT,lit:.42,thru:.35}],paint(P){},
  build(B){const c=['#6f8a78','#8fa394','#a9b6aa','#5b7866','#c3ccc0'],d=['#4f6f4c','#5f8056','#46634a'],r=B.r;const wavy=(x,f0,f1,w,col,h)=>{const p=spline(EDGE,x),q=spline(TRAIL,x),P=[];for(let i=0;i<=6;i++){const f=lerp(f0,f1,i/6),s=.016*Math.sin(i*1.7+x*30);P.push([lerp(p[0],q[0],f)+s*.6,lerp(p[1],q[1],f)+s])}B.stroke(P,[w*.7,w,w*.35],{col,h,prof:vane(.35,.5),push:.06*x,loose:.004})};
    for(let i=0;i<20;i++){const x=.30+i/19*.72;wavy(x,.05,1.05,.024,c[i%5],r()*.012-.006)}for(let i=0;i<18;i++)wavy(i/17*.55,.05,.9+r()*.12,.022,c[(i*2)%5],r()*.014);for(let i=0;i<20;i++)wavy(i/19*.85,0,.50,.020,d[i%3],.022+r()*.012);for(let i=0;i<12;i++)wavy(i/11*.6,-.12,.24,.016,d[(i+1)%3],.036+r()*.01);
    const m=B.q?34:14;for(let i=0;i<m;i++){const k=i/m;B.bit({a:i*2.1,d:k*1.7,len:.30,w:lerp(.026,.010,k),r:lerp(.05,.02,k),bow:.030,twist:1.6,col:i%3?d[i%3]:c[i%5],sq:1.6,loose:.008})}for(let i=0;i<12;i++)B.bit({a:i*2.4,d:.1+i*.10,len:.05,w:.020,r:.085,col:c[i%5],sq:2,loose:.010})}});
