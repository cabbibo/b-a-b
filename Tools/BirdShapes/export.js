// Turns birds from the "Fifty birds" page into files the game can read.
//   npm i @napi-rs/canvas      (once, next to this file)
//   node export.js             every bird in game_species.js
//   node export.js Raven       just one
// Writes geometry (.bytes), paint (.png) and, only if there is none yet, the preset (.asset).
const fs=require('fs'),path=require('path'),zlib=require('zlib'),crypto=require('crypto');
const{createCanvas}=(()=>{try{return require(process.env.CANVAS||'@napi-rs/canvas')}catch{console.log('Run this first:  npm i @napi-rs/canvas');process.exit(1)}})();
global.document={createElement:()=>createCanvas(8,8)};
const args=process.argv.slice(2),out=process.env.OUT||path.join(__dirname,'../../Assets/Resources/DesignConfigs/BirdBodies');
const names='shaders paint build sim kit species_ornate species_poems species_real1 species_real2 species_real3 species_wes species_wes2 species_wings'.split(' ');
let S=names.map(f=>fs.readFileSync(path.join(__dirname,'src',f+'.js'),'utf8')).join('\n');
S=S.replace("cell:p.cell??cell(0),cells:p.cells,mat:p.mat||0,layer:.045","cell:cell(3),mat:s.mat||0,layer:.045");   // the thumb feathers match the coverts, not the wingtip
S=S.replace('const legs=(B,o)=>{','const legs=()=>{};const oldLegs=(B,o)=>{');            // the page's legs only trail; ours can stand
S+='\n'+fs.readFileSync(path.join(__dirname,'legs.js'),'utf8')+'\n'+fs.readFileSync(path.join(__dirname,'game_species.js'),'utf8')+'\n'+fs.readFileSync(path.join(__dirname,'more_species.js'),'utf8')+'\n'+fs.readFileSync(path.join(__dirname,'new_species.js'),'utf8');
const{GAME,make,legsOf,takeOff}=new Function('createCanvas',S+`;return{GAME,legsOf,takeOff,make(g,q){const B=new Build(q);g.from.build(B,q);swingLegs(B,g.legs);return B.done()}, paint(g){}} `)(createCanvas);
const Paint=new Function(S+';return Paint')();
const f32=new Float32Array(1),u32=new Uint32Array(f32.buffer);
const half=x=>{f32[0]=x;const b=u32[0],s=b>>>16&0x8000;let e=(b>>>23&255)-112,m=b&0x7fffff;if(e<=0)return e<-10?s:s|((m|0x800000)>>(14-e))+1>>1;if(e>30)return s|0x7bff;const r=s|e<<10|m>>13;return m&0x1000?r+1:r};
const guid=s=>crypto.createHash('md5').update('be-a-bird bird body '+s).digest('hex');
const save=(p,d)=>{fs.mkdirSync(path.dirname(p),{recursive:true});fs.writeFileSync(p,d)};
const once=(p,d)=>{if(!fs.existsSync(p))save(p,d)};
// ---- what Unity needs beside each file, so the links between them hold ----
const tail='  userData: \n  assetBundleName: \n  assetBundleVariant: \n',head=n=>'fileFormatVersion: 2\nguid: '+guid(n)+'\n';
const TEX=`TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 11
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 1
    alphaTestReferenceValue: 0.45
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 2
    aniso: 4
    mipBias: -0.4
    wrapU: 1
    wrapV: 1
    wrapW: -1
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  applyGammaDecoding: 0
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 
    internalID: 0
    vertices: []
    indices: 
    edges: []
    weights: []
    secondaryTextures: []
  spritePackingTag: 
  pSDRemoveMatte: 0
  pSDShowRemoveMatteOption: 0
  userData: 
  assetBundleName: 
  assetBundleVariant: 
`;
function metas(dir,id){once(dir+'.meta',head('folder '+id)+'folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n'+tail);
  once(path.join(dir,id+'_shape.bytes.meta'),head('shape '+id)+'TextScriptImporter:\n  externalObjects: {}\n'+tail);
  once(path.join(dir,id+'_paint.png.meta'),head('paint '+id)+TEX);
  once(path.join(dir,id+'.asset.meta'),head('preset '+id)+'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n'+tail)}
// A new bird borrows its landing from one that has it: landsLike in the species file
const like=g=>{if(!g.landsLike)return'';const f=path.join(out,g.landsLike,g.landsLike+'.asset');if(!fs.existsSync(f))return'';const m=/^  landing:\n(    .*\n)+/m.exec(fs.readFileSync(f,'utf8'));return m?m[0]:''};
// First draft of the preset, from the page's numbers. After that it belongs to you: it is never written again.
function preset(g,dir){const f=path.join(dir,g.id+'.asset');if(fs.existsSync(f))return;
  const s=g.from,W=s.wing,K=s.flap,T=s.tail||{},M=s.move||{},t=g.stand,n=x=>String(+(+x).toFixed(5)),v=(a,k='xyz')=>'{'+a.map((x,i)=>k[i]+': '+n(x)).join(', ')+'}';
  const col=h=>'{'+hex(h).map((x,i)=>'rgb'[i]+': '+n(x/255)).join(', ')+', a: 1}',ref=(k,type)=>`{fileID: ${type==3?(k.startsWith('paint')?2800000:4900000):k.startsWith('mat')?2100000:11500000}, guid: ${guid(k)}, type: ${type}}`;
  const glides=['flapglide','bound','soar'].includes(M.pat)||g.glides,m=[].concat(s.mats||[]).map(q=>({irid:0,hue:0,gloss:0,thru:.35,lit:1,under:1,rim:.5,glow:0,...q})),b=s.blur;
  save(f,`%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 0}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: ${ref('script BirdSpeciesSO.cs',0).replace('type: 0','type: 3')}
  m_Name: ${g.id}
  m_EditorClassIdentifier: 
  shape: ${ref('shape '+g.id,3)}
  myMesh: {fileID: 0}
  bodyHalfWidth: 0.1
  paint: ${ref('paint '+g.id,3)}
  material: ${ref('mat BirdBody',2)}
  blurMaterial: ${ref('mat BirdBodyBlur',2)}
  wingspan: ${n(g.wingspan)}
  cruiseSpeed: ${n(g.speed)}
  flapsPerSecond: ${n(g.flaps)}
  flapsInARow: ${v(M.beats||[4,8],'xy')}
  glideSeconds: ${v(glides?g.glide||M.glide||[.6,1.4]:[0,0],'xy')}
  hoverPitch: ${n(g.hover??35)}
  landPitch: ${n(g.land??42)}
  heaviness: ${n(M.heavy??.25)}
  wing:
    bones: ${v(W.L||[.24,.26,.16])}
    open: ${v(W.open||[22,-16,8])}
    shut: ${v(W.shut||[72,-52,96])}
    shoulder: ${v([W.x??.05,W.y??.02,W.z??.05])}
    cup: ${n(K.camber??.35)}
    glide: ${v([K.dih??4,K.dih2??4],'xy')}
    flutter: ${n(K.flut??0)}
  flap:
    top: ${n(K.up)}
    bottom: ${n(K.down)}
    downShare: ${n(K.df)}
    tipLag: ${n(K.lag)}
    backLag: ${n(K.lagc??.05)}
    tuck: ${n(K.tuck??.35)}
    droop: ${n(K.droop??18)}
    flex: ${n(K.flex??14)}
    twistDown: ${n(K.tw??16)}
    twistUp: ${n(K.twu??14)}
    restTwist: ${n(K.inc??3)}
    sweep: ${n(K.sweep??.1)}
    tilt: ${n(K.tilt??0)}
    lift: ${n(M.bob??.06)}
    holdAtTop: ${n(K.hold??0)}
  tail:
    root: ${v([T.y??0,T.z??-.34],'xy')}
    pitch: ${n(T.pitch??0)}
    spread: ${n(T.spread??1)}
${like(g)}  standing:
    hip: ${v(t.hip)}
    legLength: ${n(g.legs.len)}
    legBones: ${v(legsOf(g).slice(0,2),'xy')}
    legsInFlight: ${legsOf(g)[2]}
    upright: ${n(t.pitch)}
    foldWings: ${t.fold?1:0}
    wingAngle: ${n(t.wings)}
    wingWrap: ${n(t.wrap)}
    wingClose: ${n(t.toe)}
    openWings: ${n(t.open??0)}
    neck: ${v(t.neck)}
    neckUp: ${n(t.raise??0)}
    neckDrawnIn: ${n(t.drawn??0)}
    headTurn: ${n(t.turn??70)}
    restless: ${n(t.restless??1.6)}
  takeOff:
    kind: ${takeOff(g)[0]}
    crouchSeconds: ${n(takeOff(g)[1])}
    jump: ${n(takeOff(g)[2])}
    angle: ${n(takeOff(g)[3])}
    steps: ${takeOff(g)[4]}
  surfaces:
${(m.length?m:[{irid:0,hue:0,gloss:0,thru:.35,lit:1,under:1,rim:.5,glow:0}]).map(q=>`  - shimmer: ${n(q.irid)}
    shimmerHue: ${n(((q.hue%1)+1)%1)}
    gloss: ${n(q.gloss)}
    lightThrough: ${n(q.thru)}
    lit: ${n(q.lit)}
    undersideTint: ${n(q.under)}
    rim: ${n(q.rim)}
    glow: ${n(q.glow)}`).join('\n')}
  underside: ${s.under?col(s.under[0]):'{r: 1, g: 1, b: 1, a: 1}'}
  undersideAmount: ${n(s.under?.[1]??0)}
  blurCopies: ${b?b.n:0}
  blurStep: ${n(b?b.d:.04)}
  blurAlpha: ${n(b?b.a:.34)}
`)}
const hex=c=>[1,3,5].map(i=>parseInt(c.slice(i,i+2),16));
for(const g of GAME){if(args.length&&!args.includes(g.id))continue;
  const L=[0,1,2].map(q=>make(g,q)),dir=path.join(out,g.id);
  for(const m of L)for(let i=0;i<m.verts;i++)if([3,6].includes(m.f[i*17]))throw Error(g.id+' hangs from a rope (a long train); the game body has no rope yet');
  // header, then per level: 14 half floats per corner, uv as 16 bit, tint, triangles
  const parts=[Buffer.from('BIRD'),Buffer.from(new Int32Array([1,L.length,...L.flatMap(m=>[m.verts,m.nb,m.nw])]).buffer)];
  for(const m of L){const n=m.verts;if(n>65535)throw Error('too many corners');const h=new Uint16Array(n*16);for(let k=0;k<16;k++)for(let i=0;i<n;i++){const v=m.f[i*17+k];if(!isFinite(v))throw Error(g.id+' has a bad number');h[k*n+i]=k==12||k==13?Math.round(Math.min(1,Math.max(0,v))*65535):half(v)}
    const c=Buffer.from(m.f.buffer),t=Buffer.alloc(n*4);for(let k=0;k<4;k++)for(let i=0;i<n;i++)t[k*n+i]=c[(i*17+16)*4+k];parts.push(Buffer.from(h.buffer),t,Buffer.from(Uint16Array.from(m.idx).buffer))}
  const gz=zlib.deflateRawSync(Buffer.concat(parts),{level:9});save(path.join(dir,g.id+'_shape.bytes'),gz);
  const P=new Paint(g.from.tex||512,g.from.id),paint=g.from.paint;paint.call(g.from,P);save(path.join(dir,g.id+'_paint.png'),P.c.toBuffer('image/png'));
  metas(dir,g.id);preset(g,dir);if(process.env.META)save(path.join(process.env.META,g.id+'.json'),JSON.stringify(g,(k,v)=>typeof v=='function'?undefined:v));
  console.log(g.id.padEnd(10),L.map(m=>((m.nb+m.nw)/3|0)+' tris').join(', '),(gz.length/1024|0)+' KB')}
