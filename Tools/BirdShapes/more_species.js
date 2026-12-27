// One more the living birds need ( swallow and heron are in game_species.js ). Same format as game_species.js.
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
 {id:'Penguin',from:penguinFrom,title:'Penguin',wingspan:1.0,flaps:3,speed:2,hover:70,
  stand:{hip:[.15,-.30,-.66],pitch:78,wings:10,wrap:62,toe:.0,fold:1,restless:1.4,neck:[.03,.55,.80]},legs:{len:.16,r:.035,toe:.20,col:'#3a3038',web:1,hind:0}});
