// SPDX-License-Identifier: LicenseRef-MITNC-1.0
// ABT • Original vector pictograms, 64-unit grid. Build with Node + @resvg/resvg-js.
const {Resvg} = require('@resvg/resvg-js');
const fs=require('node:fs'), path=require('node:path');
process.chdir(__dirname);
const W='#f7fbff', T='#4bf4d1', B='#61b8ff', R='#ff696f', Y='#ffd455';
const P=(d,c=W,w=4)=>'<path d="'+d+'" stroke="'+c+'" stroke-width="'+w+'" stroke-linecap="round" stroke-linejoin="round" fill="none"/>';
const F=(d,c=W)=>'<path d="'+d+'" fill="'+c+'" fill-rule="evenodd"/>';
const dot=(x,y,r,c=W)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="'+c+'"/>';
const ring=(x,y,r,c=W,w=4)=>'<circle cx="'+x+'" cy="'+y+'" r="'+r+'" fill="none" stroke="'+c+'" stroke-width="'+w+'"/>';
const box=(x,y,a,b,r=3,c=W,w=4)=>'<rect x="'+x+'" y="'+y+'" width="'+a+'" height="'+b+'" rx="'+r+'" fill="none" stroke="'+c+'" stroke-width="'+w+'"/>';
const X=(tr,s)=>'<g transform="'+tr+'">'+s+'</g>';
const at=(x,y,k,s)=>X('translate('+x+' '+y+') scale('+k+') translate(-32 -32)',s);
const rot=(a,s)=>X('rotate('+a+' 32 32)',s);
const flip=s=>X('translate(64 0) scale(-1 1)',s);
const cross=(x,y,r,c=T,w=4)=>P('M'+(x-r)+' '+y+'h'+(2*r)+'M'+x+' '+(y-r)+'v'+(2*r),c,w);
const star=(x,y,r,c=T)=>at(x,y,r/16,F('M32 16Q34 30 48 32Q34 34 32 48Q30 34 16 32Q30 30 32 16',c));
const person=(x,y,k=1,c=W)=>at(x,y,k,dot(32,12,7,c)+P('M18 36L21 26Q22 22 27 22H37Q42 22 43 26L46 36',c,5.4)+P('M32 26V38',c,14)+P('M28 38L26 56M36 38L38 56',c,6.5));
const eye=P('M5 32C19 8 45 8 59 32C45 56 19 56 5 32Z')+ring(32,32,9,T,5)+dot(35,29,2.5,W);
const sun=ring(32,32,12,W,4.2)+Array.from({length:8},(_,i)=>rot(45*i,P('M32 6V12',T,4.7))).join('');
const reset=P('M11 26A22 22 0 1 1 13 44M9 12V26H23',W,4.7)+dot(32,32,5,T);
const move=P('M32 6V58M6 32H58M24 14L32 6L40 14M24 50L32 58L40 50M14 24L6 32L14 40M50 24L58 32L50 40',T,4);
const hero=F('M6 52 27 10Q32 2 37 10L58 52H47L32 21L17 52Z')+F('M21 54 32 33 43 54 32 49Z',T)+star(51,13,9);
const flight=F('M7 28Q5 30 9 32L24 37L30 53Q32 58 35 53L57 11Q60 5 53 7ZM27 34L43 21L32 40Z')+P('M6 50L15 41M14 58L22 50',T,4.6);
const pose=dot(33,10,6.5)+P('M23 24L31 20L42 25',W,6)+P('M23 24L12 38L5 30M42 25L50 18L55 9',W,5.3)+P('M32 24L30 34',W,11)+P('M30 34L17 44L10 56M32 34L49 39L46 55',T,6.5);
const map=P('M7 15L23 9L41 15L57 9V49L41 55L23 49L7 55ZM23 9V49M41 15V55',W,3.8)+F('M12 42L30 20L43 46L29 39Z',T);
const marker=(x=32,y=31,k=1,c=T)=>at(x,y,k,F('M32 59C29 55 11 36 11 24A21 21 0 0 1 53 24C53 36 35 55 32 59ZM32 15A9 9 0 1 0 32 33A9 9 0 1 0 32 15Z',c));
const pin=(c=T)=>marker(32,29,.87,c)+P('M19 49C0 52 8 58 32 58S64 52 45 49',W,3.5);
const pen=P('M11 35L39 7Q42 4 45 7L53 15Q56 18 53 21L25 49L7 53ZM34 12L48 26M12 35L25 48')+P('M31 56H57',T,5);
const light=F('M22 42Q22 37 17 31A19 16 0 1 1 47 31Q42 37 42 42ZM27 39H37V34L43 26H37L32 31L27 26H21L27 34Z')+P('M24 49H40M28 56H36',T,5);
const portal=P('M8 55V28A19 19 0 0 1 46 28V30M9 55H23',W,4.6)+P('M16 47V28A11 11 0 0 1 38 28',W,3.3)+P('M24 42H58M48 32L58 42L48 52',T,5);
const atlasLayers=P('M6 20L32 7L58 20L32 33Z')+P('M6 32L32 45L58 32M6 44L32 57L58 44',T);
const mountain=P('M5 53H59L42 14L34 29L24 16ZM16 32L23 37L30 32M34 29L40 40',W,4)+dot(10,12,5.8,T)+P('M37 25L42 29L47 25',T);
const packageCube=P('M9 19L31 7L55 19V44L32 57L9 44ZM9 19L32 32L55 19M32 32V56',W)+P('M21 13L44 25V36',T,5);
const special=P('M7 25L18 11H35M52 20L57 25L32 55L7 25H55M24 25L32 55L42 25M24 25L31 12',W,3.8)+star(47,12,9.5);
const click=P('M28 36V21A4.5 4.5 0 0 1 37 21V32L41 30L52 34Q56 35 56 41V47L51 57H29L14 41Q12 37 16 35Q19 33 22 36L28 40Z',W,4.3)+P('M17 23H9M20 13L14 7M32 9V4M44 13L50 7M47 23H55',T,4.1);
const player=dot(32,17,10)+F('M12 51Q12 32 32 32Q52 32 52 51Q52 55 48 55H16Q12 55 12 51Z')+P('M15 13A14 14 0 0 0 15 23M49 13A14 14 0 0 1 49 23',T,4.2);
const contour=P('M12 33V18L31 7L50 18V30M12 41L31 52L50 41M13 19L31 30L49 19M31 30V52',W,3.7)+P('M5 38V45L31 60L57 45V37M5 27V14L19 6M57 27V14L43 6',T,3.3);
const compass=ring(32,32,24,W,4)+F('M32 8L46 50L32 42L18 50Z',T)+F('M32 21L37 40L32 37Z',W);
const sliders=P('M8 16H18M32 16H56M8 32H34M48 32H56M8 48H13M27 48H56')+ring(25,16,6,T)+ring(41,32,6,T)+ring(20,48,6,T);
const hotkey=(x,y)=>box(6,10,52,44,5)+dot(x,y,8,T);
const scale=P('M6 24V7H23M41 7H58V24M58 40V57H41M6 40V57H23')+P('M18 46L46 18M18 34V46H30M34 18H46V30',T,4.5);
const drop=P('M32 6C22 20 12 30 12 40A20 20 0 0 0 52 40C52 30 42 20 32 6Z')+F('M32 20V53A13 13 0 0 0 45 40Q45 35 32 20Z',T);
const meter=P('M7 50A27 27 0 1 1 57 50M32 9V16M13 18L18 23M6 36H13M51 36H58')+P('M32 38L49 19',T,5)+dot(32,38,6,T)+P('M19 52H45',W,4.5);
const lock=(x=43,y=46,k=.65)=>at(x,y,k,P('M18 26V19A14 14 0 0 1 46 19V26',T,6)+F('M13 24H51Q56 24 56 29V53Q56 58 51 58H13Q8 58 8 53V29Q8 24 13 24ZM32 33A6 6 0 0 0 29 44V49H35V44A6 6 0 0 0 32 33Z',T));
const seat=P('M11 8V39H51M16 39V56M46 39V56',W,5)+F('M18 15Q18 11 23 11H28Q33 11 33 15V25H49Q54 25 54 30V33H18Z',T);
const portalID=(letter,c)=>P('M8 55V25A24 20 0 0 1 56 25V55M8 55H56',W,4.3)+P(letter==='A'?'M21 45L31 20H33L43 45M25 37H39':'M24 20H34C45 20 45 32 34 32H24V20M24 32V45H35C47 45 47 32 35 32',c,5);
const portalTo=c=>marker(39,27,.85,c)+P('M5 30H25M18 23L25 30L18 37M9 44C13 53 25 57 39 57H51',W,4.5);
const palette=P('M57 28A25 24 0 1 0 31 56Q37 56 36 50Q31 36 45 36H50Q57 36 57 28Z',W,4.2)+dot(43,22,5,R)+dot(28,18,5,Y)+dot(17,28,5,T)+dot(20,42,5,B);

const chairBase=P('M9 15V42H49M12 42V56M43 42V56',T,4);
const sitChest=dot(32,11,6.6)+P('M32 26V36',W,11.5)+P('M14 37L22 24Q32 19 42 24L50 37',W,5.5);
const duck=sitChest+P('M29 37L24 53L9 49M35 37L40 53L55 49',T,6.6);
const lotus=sitChest+P('M32 38L13 43Q7 46 16 49L39 55M32 38L51 43Q57 46 48 49L26 55',T,6.1);
const chairClose=chairBase+dot(23,11,6.4)+P('M23 25V35H48V53L55 54',W,6.6)+P('M23 24L35 28H44',W,4.8);
const chairOpen=dot(32,10,6.4)+P('M32 24V32',W,12)+P('M15 30L22 21H42L49 30',W,5)+P('M32 32L16 37L12 53H6M32 32L48 37L52 53H58',W,6.2)+P('M21 41H43M24 41V55M40 41V55',T,4);
const chairLean=chairBase+dot(39,10,6.4)+P('M32 21L20 35H44L50 53H57',W,6.6)+P('M31 22L45 27H53',W,4.8);
const chairCross=chairBase+dot(22,10,6.4)+P('M20 23L22 34H43L51 53H56',W,6.6)+P('M21 23L32 27',W,5)+P('M30 34L43 21L56 29',T,6.4);
const floatPose=dot(30,10,6.2)+P('M28 22L23 31L41 36L52 46',W,6.5)+P('M28 22L44 25M26 24L12 25L8 34M23 33L18 43L31 46',W,5.1)+P('M7 43L11 39L15 43M50 32L54 28L58 32M20 55Q32 58 44 55',T,3.7);
const faceDown=P('M6 52H58',T,4.2)+dot(48,36,6.5)+P('M7 39L21 36H34M33 38L38 43H56',W,6.2)+P('M29 6V23M21 15L29 23L37 15',T,4.6);
const faceUp=P('M6 52H58',T,4.2)+dot(48,37,6.5)+P('M6 41L20 33L31 40H38',W,6.4)+P('M29 7V24M21 15L29 7L37 15',T,4.6);
const faceRight=dot(49,35,6.3)+P('M8 42L21 32L31 38H37M34 39L39 44H54',W,6)+P('M8 52H57M19 15H44M36 7L44 15L36 23',T,4.5);
const knees=dot(37,10,6.5)+P('M36 24L33 37H45M34 35L36 53H13L9 47',W,7)+P('M36 23L46 31H53',T,5.6);
const squat=dot(38,13,6.7)+P('M32 24L21 38',W,10)+P('M19 40L44 37L34 53H48',T,7)+P('M31 24L41 28L55 33',W,5.3);
const openSit=sitChest+P('M32 37L20 43L11 55M32 37L44 43L53 55',T,7);
const reach=dot(28,13,6.5)+P('M25 26L20 44',W,10)+P('M24 26L12 35L7 49M25 25L39 34',W,4.7)+P('M20 45L35 37L46 52M19 48H55L58 42',T,6.2);
const lockPose=person(22,31,.92)+lock(47,40,.62);
const replacePose=at(23,35,.83,seat)+P('M34 13Q53 12 54 30M48 24L54 30L60 24M57 37Q54 50 40 50M45 44L39 50L45 56',T,4);
const sleep=dot(15,32,6.7)+P('M26 38L40 33L55 38',W,7)+P('M7 24V53M8 46H57V53',W,4.4)+P('M33 8H45L33 21H45',T,4.3)+star(55,9,6.5);
const poseHeight=person(21,32,.88)+P('M49 9V55M42 16L49 9L56 16M42 48L49 55L56 48',T,4.7);
const handLock=P('M15 38V18A3 3 0 0 1 21 18V28V11A3.5 3.5 0 0 1 28 11V28V8A3.5 3.5 0 0 1 35 8V27V14A3.5 3.5 0 0 1 42 14V22M15 35L10 31Q6 29 5 34L14 48Q18 54 28 54',W,3.5)+lock(45,43,.66);
const freeze=dot(28,10,6.3)+P('M14 26L22 20L30 22L37 30H43M25 23L20 35L12 47H6M20 35L29 42L23 56',W,5.9)+lock(47,44,.60);
const wallShield=P('M32 6L54 14V29Q54 48 32 58Q10 48 10 29V14Z',W,4.5)+P('M20 25L32 19L44 25V37L32 44L20 37ZM20 25L32 32L44 25M32 32V44',T,3.4);
const wallRadius=(plus)=>ring(29,32,plus?24:17,T,4.4)+person(29,32,.45)+ (plus?cross(51,12,7,W,4.5):P('M44 12H58',W,4.5));
const fine=P('M9 11V53H55M18 11V23M27 11V18M36 11V23M45 11V18M54 11V23',W,4.2)+P('M19 37H54M25 31L19 37L25 43M48 31L54 37L48 43',T,3.8);
const angle=at(26,32,.85,eye)+star(47,13,11)+star(54,31,6.5);
const noBG=P('M11 45L24 28L32 37L41 26L53 45M19 54H52Q56 54 56 50V20M45 10H12Q8 10 8 14V42',W,4)+dot(20,19,4)+P('M8 56L56 8',T,5.4);
const range=ring(27,26,18,W,4.5)+P('M40 40L56 56',W,7)+P('M17 26H37M22 21L17 26L22 31M32 21L37 26L32 31',T,3.5);
const altitude=P('M6 43L25 33L43 43L25 53ZM6 31L25 21L43 31M6 19L25 9L40 17',W,3.8)+P('M52 11V53M46 18L52 11L58 18M46 46L52 53L58 46',T,4);
const coarse=P('M18 9V55M7 20L18 9L29 20M7 44L18 55L29 44',T,5)+P('M39 8H56V56H39M39 24H56M39 40H56',W,4.4);
const precision=P('M17 19V45M9 27L17 19L25 27M9 37L17 45L25 37',T,4.5)+P('M34 8H55V56H34M43 16H55M37 24H55M43 32H55M37 40H55M43 48H55',W,3.8);
const zeroHeight=P('M12 32H52',W,5)+P('M32 6V22M24 14L32 22L40 14M32 58V42M24 50L32 42L40 50',T,4.8);
const panelMove=box(6,11,52,42,5)+at(32,32,.56,move);
const desktop=box(5,9,54,36,4)+P('M22 55H42M32 45V54')+at(32,27,.51,move);
const headset=P('M6 30L9 21Q11 17 16 17H48Q53 17 55 21L58 30V41Q58 46 53 46H43Q40 46 37 42Q32 36 27 42Q24 46 21 46H11Q6 46 6 41Z',W,4.2)+P('M14 30H25M19.5 24.5V35.5',T,4)+dot(44,30,5.3,T);
const flashlight=P('M8 26H23L32 19H36V45H32L23 38H8ZM23 26V38',W,4.2)+P('M44 21L56 13M44 32H59M44 43L56 51',T,4.5);
const omni=dot(32,32,8,T)+ring(32,32,15,W,4.5)+P('M18 10Q32 1 46 10M54 18Q63 32 54 46M46 54Q32 63 18 54M10 46Q1 32 10 18',T,4.2);
const self=at(25,28,.77,eye)+lock(46,43,.59);
const cruise=P('M5 15H24M11 26H22M5 37H20M12 48H27',T,4.8)+P('M30 13L46 31L30 49M44 13L60 31L44 49',W,5.4);
const protect=P('M32 6L53 14V29Q53 46 32 58Q11 46 11 29V14Z',W,4.7)+at(32,30,.59,eye);
const penOn=at(24,38,.77,pen)+cross(46,16,10,T,5);
const eraser=P('M27 53L9 36Q6 33 9 30L31 8Q34 5 37 8L54 25Q57 28 54 31L32 53ZM20 20L42 42',W,4.3)+P('M36 54H56',T,5);
const trash=P('M14 18L17 51Q17 56 22 56H42Q47 56 47 51L50 18M9 16H55M24 16V8H40V16',W,4.3)+P('M26 27L38 44M38 27L26 44',T,4.3);
const tail=P('M6 48Q20 24 35 38Q49 53 54 21',W,5)+dot(54,15,6,T)+dot(16,22,3,T)+dot(27,12,4,T)+dot(9,32,2,T);
const trace=P('M8 50C29 66 45 34 23 36S5 17 29 13',T,4.6)+at(43,26,.63,pen);
const here=marker(32,32,.98,T).replace('M32 15A9 9 0 1 0 32 33A9 9 0 1 0 32 15Z','M32 9A15 15 0 1 0 32 39A15 15 0 1 0 32 9Z')+dot(32,19.5,4.4,W)+F('M23 32Q23 26 32 26Q41 26 41 32Q32 39 23 32Z');
const index={
 Menu:[hero],
 MenuList:[pose,eye,map,portal,light,flight,pen,pin()],
 Locomotion:[lockPose,replacePose,sleep,poseHeight,handLock,freeze],
 FixedPose:[duck,lotus,chairClose,chairOpen,chairLean,chairCross,floatPose,faceDown],
 SittingPose:[duck,knees,squat,lotus,openSit,reach],
 VRSleep:[faceUp,faceDown,faceRight,flip(faceRight)],
 Clairvoyance:[player,packageCube,special,click,contour,angle,noBG],
 ClEnhance:[wallShield,ring(32,32,23,T,10)+person(32,32,.48),wallRadius(true),wallRadius(false),fine,reset],
 MapSystem:[map,range,altitude,atlasLayers,sliders,compass],
 AtlasFloor:[coarse,precision,zeroHeight],
 AtlasLayers:[mountain,player,packageCube,special,click,atlasLayers,contour],
 AtlasDisplay:[panelMove,scale,drop,sun],
 AtlasPosition:[hotkey(18,22),hotkey(46,22),hotkey(18,42),hotkey(46,42),hotkey(32,32),desktop,headset],
 Station:[protect,portal,portalID('A',T),portalID('B',B),seat,at(22,31,.77,seat)+lock(48,44,.54)],
 Light:[flashlight,omni,self,sun],
 Colider:[flight,cruise,meter],
 Marker:[protect,penOn,pen,eraser,trash,palette,tail,trace],
 Pin:[protect,here,pin(R),pin(B),pin(Y),portalTo(R),portalTo(B),portalTo(Y)]
};

const labels=JSON.parse(fs.readFileSync('../Localization/zh-CN.json','utf8').replace(/^\uFEFF/,''));
const output=(file,data)=>fs.writeFileSync(file,data);
const svg=(w,h,d,content)=>'<svg xmlns="http://www.w3.org/2000/svg" width="'+w+'" height="'+h+'" viewBox="0 0 '+d+'">'+content+'</svg>\n';
const names={
 Menu:'入口', MenuList:'主菜单',Locomotion:'姿势',FixedPose:'固定姿势',SittingPose:'替换坐姿',VRSleep:'VR 睡姿',Clairvoyance:'透视',ClEnhance:'透视增强',MapSystem:'小地图',AtlasFloor:'地图高度',AtlasLayers:'地图图层',AtlasDisplay:'地图显示',AtlasPosition:'地图位置',Station:'传送与座位',Light:'光源',Colider:'飞行',Marker:'笔与轨迹',Pin:'标记'
};
const label=(x,y,v,size=15,c=W,align='middle',bold=false)=>'<text x="'+x+'" y="'+y+'" font-family="Microsoft YaHei, Noto Sans CJK SC, sans-serif" font-size="'+size+'" font-weight="'+(bold?'bold':'normal')+'" text-anchor="'+align+'" fill="'+c+'">'+v.replaceAll('&','&amp;').replaceAll('<','&lt;')+'</text>';
const field=(x,y,w,h,color,r=0)=>'<rect x="'+x+'" y="'+y+'" width="'+w+'" height="'+h+'" fill="'+color+'" rx="'+r+'"/>';
for(const d of ['png','svg'])fs.mkdirSync(d,{recursive:true});
const menu=Object.keys(index);
const n=Object.values(index).flat().length;
const width=1460, height=180+menu.length*115;
if(Object.keys(labels).length!==menu.length)throw Error('Menu set changed');
let sheet=field(0,0,width,height,'#0b121b')+at(77,76,1.4,hero)
+label(145,69,'ABT    /    图标索引',38,W,'start',true)
+label(147,107,'VRChat   ·   '+menu.length+' 组菜单   /   '+n+' 个控件',18,'#9cbbcf','start')
+label(width-44,86,'128 × 128   /   RGBA',20,T,'end',true);
let row=0;
for(const [stem,items] of Object.entries(index)){
 if(!labels[stem]||labels[stem].length!==items.length)throw Error('Menu order changed: '+stem);
 const left=34, y=151+row*115;
 sheet+=field(left,y,width-left*2,108,row%2?'#121e2b':'#152333',11);
 sheet+=label(left+24,y+50,names[stem],19,W,'start',true);
 sheet+=label(left+24,y+76,stem,15,'#6ed6c8','start');
 sheet+=P('M220 '+(y+20)+'v68','#2a3f54',1.3);
 items.forEach((paths,i)=>{
  const key=stem+'_'+i;
  const vector=svg(128,128,'64 64',paths);
  const pic=new Resvg(vector,{font:{loadSystemFonts:false}}).render();
  if(pic.width!==128||pic.height!==128)throw Error(key);
  const pix=pic.pixels;
  let x0=127,x1=0,y0=127,y1=0,px=0;
  for(let j=0;j<128*128;j++)if(pix[j*4+3]>32){px++;x0=Math.min(x0,j%128);x1=Math.max(x1,j%128);y0=Math.min(y0,j>>7);y1=Math.max(y1,j>>7)}
  if(x0<2||x1>125||y0<2||y1>125||px<1300)console.warn('check bounds',key,x0,y0,x1,y1,px);
  output('svg/'+key+'.svg',vector);output('png/'+key+'.png',pic.asPng());
  const x=299+i*149;
  sheet+=at(x,y+40,.89,paths)+label(x,y+91,labels[stem][i],15,'#cfe0ef');
 });
 row++;
}
const proof=svg(width,height,width+' '+height,sheet);
output('ABT-icons.png',new Resvg(proof).render().asPng());
console.log('Generated '+n+' assets, '+new Set(Object.values(index).flat()).size+' unique symbols');
