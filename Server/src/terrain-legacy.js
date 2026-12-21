// Realistic heightfield (generation 4): warped fBm continents, ridged mountain
// ranges, carved river channels with elevated water levels and inland lake basins.
// Every float operation is fround-wrapped so JS matches the C# float32 TerrainGenerator
// bit-for-bit. The old generation-1/2 sampler below now rides this heightfield.
export const f=Math.fround;
export function hash(x,y,z,seed){let h=(seed^Math.imul(x,374761393)^Math.imul(y,668265263)^Math.imul(z,2246822519))>>>0;h=Math.imul(h^(h>>>13),1274126177)>>>0;return (h^(h>>>16))>>>0;}
export function noise(x,z,seed){let ix=Math.floor(x),iz=Math.floor(z),tx=f(x-ix),tz=f(z-iz);tx=f(f(tx*tx)*f(3-f(2*tx)));tz=f(f(tz*tz)*f(3-f(2*tz)));const unit=(x,z)=>f((hash(x,0,z,seed)&65535)/65535),lerp=(a,b,t)=>f(a+f(t*f(b-a)));return lerp(lerp(unit(ix,iz),unit(ix+1,iz),tx),lerp(unit(ix,iz+1),unit(ix+1,iz+1),tx),tz);}
const add=(a,b)=>f(f(a)+f(b)),sub=(a,b)=>f(f(a)-f(b)),mul=(a,b)=>f(f(a)*f(b)),div=(a,b)=>f(f(a)/f(b));
const clamp01=x=>Math.max(0,Math.min(1,x));
const smooth=(a,b,x)=>{let t=clamp01(div(sub(x,a),sub(b,a)));return mul(mul(t,t),sub(3,mul(2,t)));};
function fbm(x,z,seed,oct){let s=0,amp=.5,norm=0,fx=x,fz=z;for(let i=0;i<oct;i++){s=add(s,mul(amp,noise(fx,fz,seed+i*7919)));norm=add(norm,amp);fx=mul(fx,2.03);fz=mul(fz,2.03);amp=mul(amp,.5);}return div(s,norm);}
function lakeDepth(x,z,seed){
  let cx=Math.floor(x/224),cz=Math.floor(z/224),best=0;
  for(let dz=-1;dz<=1;dz++)for(let dx=-1;dx<=1;dx++){
    let a=cx+dx,b=cz+dz,h=hash(a,0,b,seed^6060);
    if(h%3!==0)continue;
    let lx=a*224+40+(h%144),lz=b*224+40+((h>>>8)%144),rad=30+((h>>>16)%26),dep=4+((h>>>24)%5);
    let ddx=x-lx,ddz=z-lz,dist=f(Math.sqrt(ddx*ddx+ddz*ddz));
    let t=smooth(0,1,sub(1,div(dist,rad))),v=mul(dep,mul(t,t));
    if(v>best)best=v;
  }
  return best;
}
// Shared elevation fields: domain-warped coordinates, continent mask, mountain mask,
// river channel proximity t (0..1) and the channel's float water elevation above sea.
// Mirrors TerrainGenerator.Fields in C# operation for operation.
function fields(x,z,seed){
  let wx=add(x,mul(sub(noise(div(x,170),div(z,170),seed^7771),.5),120));
  let wz=add(z,mul(sub(noise(div(x,170),div(z,170),seed^7787),.5),120));
  let c=fbm(div(wx,230),div(wz,230),seed^101,4);
  let m=smooth(.56,.74,fbm(div(wx,280),div(wz,280),seed^404,3));
  let rn=add(div(wx,120),31.7),rz=add(div(wz,120),11.3);
  let d=sub(1,Math.abs(sub(mul(2,noise(rn,rz,seed^808)),1)));
  let t=smooth(.86,.995,d);
  let e=mul(mul(smooth(.52,.78,fbm(div(wx,260),div(wz,260),seed^111,2)),44),add(.3,mul(.7,m)));
  return {wx,wz,c,m,t,e};
}
export function waterLevel(x,z,seed){let F=fields(x,z,seed);return 40+Math.trunc(add(mul(F.e,F.t),.5));}
export function height(x,z,seed){
  let F=fields(x,z,seed);
  let h=add(30,mul(F.c,32));
  h=add(h,mul(sub(fbm(div(F.wx,41),div(F.wz,41),seed^202,3),.5),10));
  h=add(h,mul(sub(noise(div(x,9),div(z,9),seed^303),.5),2.5));
  let r1=sub(1,Math.abs(sub(mul(2,noise(div(F.wx,105),div(F.wz,105),seed^505)),1)));
  let r2=sub(1,Math.abs(sub(mul(2,noise(div(F.wx,38),div(F.wz,38),seed^606)),1)));
  let ridge=add(mul(r1,.72),mul(r2,.28));
  ridge=mul(mul(ridge,ridge),mul(ridge,ridge));
  h=add(h,mul(mul(mul(ridge,88),F.m),smooth(.42,.58,F.c)));
  h=sub(h,lakeDepth(x,z,seed));
  // Guaranteed spawn meadow: every seed starts on dry grassland near the origin.
  let sd=f(Math.sqrt(x*x+z*z)),st=sub(1,smooth(45,150,sd));
  h=add(h,mul(sub(48,h),st));
  if(F.t>0){let bed=sub(add(40,mul(F.e,F.t)),2);h=add(h,mul(sub(Math.min(h,bed),h),F.t));}
  h=h<6?6:h>150?150:h;
  return Math.trunc(h);
}
// A cell is falling water when a neighbour column's (higher) water surface reaches
// this height while its own bed lies below: the sheet between two river terraces.
export function fallsAt(x,y,z,seed,wl){
  if(y>wl+30)return false;
  const ns=[[1,0],[-1,0],[0,1],[0,-1]];
  for(const [dx,dz] of ns){let nx=x+dx,nz=z+dz;if(height(nx,nz,seed)<y&&waterLevel(nx,nz,seed)>=y)return true;}
  return false;
}
export function steep(x,z,h,seed){
  return h-height(x+1,z,seed)>=3||h-height(x-1,z,seed)>=3||h-height(x,z+1,seed)>=3||h-height(x,z-1,seed)>=3;
}
function tree(x,y,z,seed){let cx=Math.floor(x/8),cz=Math.floor(z/8);for(let a=cx-1;a<=cx+1;a++)for(let b=cz-1;b<=cz+1;b++){let h=hash(a,0,b,seed^500);if(h%4)continue;let ax=a*8+2+h%4,az=b*8+2+(h>>>4)%4,top=height(ax,az,seed);if(top<=41||top>=62)continue;let dy=y-top,dx=Math.abs(x-ax),dz=Math.abs(z-az);if(!dx&&!dz&&dy>=1&&dy<=5)return 4;if(dy>=4&&dy<=7&&dx<=2&&dz<=2&&dx+dz<4)return 5;}return 0;}
export function sampleLegacy(x,y,z,seed,edits){const edited=edits.get(`${x},${y},${z}`);if(edited)return edited.block;if(y<0||y>=256)return 0;if(y===0)return 9;let h=height(x,z,seed);if(y>h){if(y<=40)return 7;if(y<=h+8&&h>41&&h<62)return tree(x,y,z,seed);return 0;}if(y>4&&y<h-4&&noise(f(f(x/9)+f(y*.12)),f(f(z/9)-f(y*.09)),seed^910)>.81)return 0;if(y===h)return h<=41?6:h>=64?14:3;if(y>h-4)return 2;return hash(x,y,z,seed)%143===0?13:1;}
