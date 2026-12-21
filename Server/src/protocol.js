import {weapons,weapon} from './weapons.js';
import {Fauna} from './wildlife.js';
import {Living,ownerTag,transact,toolDrop} from './living.js';

export const VERSION = 1;
export const RULES_VERSION = 17;

// Day/night drives nocturnal spawns and nocturnal spawns. One cycle is 20 minutes:
// 13 minutes of day, dusk, then 7 minutes of night. Deterministic per room.
export const DAY_CYCLE = 20 * 60 * 1000;
export const NIGHT_STARTS = 0.65;
export function dayNight(now = Date.now(), startedAt = now) {
  const elapsed = Math.max(0, now - (startedAt ?? now));
  const phase = (elapsed % DAY_CYCLE) / DAY_CYCLE;
  return {phase, night: phase >= NIGHT_STARTS, cycleMs: DAY_CYCLE};
}

// Content generations are derived from the rules generation in exactly one place:
// a live room, a rehydrated room and /health must never disagree about it.
export function contentVersionFor(rulesVersion) { return 8; }
export const CONTENT_VERSION = contentVersionFor(RULES_VERSION);
export const MAX_MESSAGE = 16384;
export const MAX_PLAYERS = 8;
export const MAX_EDITS = 4096;
export const BOUNDS = { min: -64, max: 64, height: 256 };
export const validCode = code => typeof code === 'string' && /^[a-f0-9]{32}$/.test(code);
export const safeName = name => String(name || 'Player').replace(/[<>\x00-\x1f\x7f\u202a-\u202e\u2066-\u2069]/g, '').slice(0, 24) || 'Player';
export const randomCode = () => crypto.randomUUID().replaceAll('-', '');
const integer = v => typeof v === 'number' && Number.isInteger(v);
const finite = v => typeof v === 'number' && Number.isFinite(v);
export function createConfig(value) {
  if (!value || value.version !== VERSION || !integer(value.seed) || value.seed < -2147483648 || value.seed > 2147483647 || (value.dimension!==undefined&&value.dimension!==0))
    throw new Error('Expected version=1, signed 32-bit seed, dimension=0 (Lestingia)');
  if(value.rulesVersion!==undefined&&(!integer(value.rulesVersion)||value.rulesVersion<2||value.rulesVersion>RULES_VERSION))throw new Error('Unsupported game rules');
  if(value.mode!==undefined&&(!integer(value.mode)||value.mode<0||value.mode>3))throw new Error('Choose mode 0..3');
  if(value.rulesVersion>=7&&!validCode(value.ownerKey))throw Error('Creator identity required');
  return {lobby:value.rulesVersion>=7,started:value.rulesVersion<7,ownerKey:value.rulesVersion>=7?value.ownerKey:undefined,contentVersion:8,version: VERSION, rulesVersion:value.rulesVersion||1, mode:value.mode===undefined?2:(value.mode===3?0:value.mode),seed:value.seed,dimension:0,rev:0,maxPlayers:MAX_PLAYERS,startedAt:Date.now(),runEnded:false,campaign:{milestones:0,runEnded:false} };
}
export function newPeer(id, name,playerKey=null) {return {id,playerKey,name:safeName(name),lastState:0,lastForcedSave:0,x:0,y:90,z:0,yaw:0,positioned:false,windowStart:0,count:0,lastPosition:0,lastEdit:0,lastChat:-10000};}
export function publicPeer(p) {return {id:p.id,name:p.name,x:p.x,y:p.y,z:p.z,yaw:p.yaw,weapon:p.weapon||0,offhand:p.offhand||0,equipment:p.equipment||Array(8).fill(0)};}
export function consumeRate(peer, now) {
  if (now - peer.windowStart >= 1000) {peer.windowStart=now;peer.count=0;}
  return ++peer.count <= 15;
}
export function parseMessage(raw) {
  if (typeof raw !== 'string' || raw.length > MAX_MESSAGE) throw new Error('Text message must be at most 16384 bytes');
  const message=JSON.parse(raw);
  if (!message || typeof message !== 'object' || Array.isArray(message)) throw new Error('Invalid packet');
  return message;
}
export function validatePosition(p,peer,now,bound=64) {
  if (!finite(p.x)||!finite(p.y)||!finite(p.z)||!finite(p.yaw)||p.x < -bound||p.x>=bound||p.z < -bound||p.z>=bound||p.y<0||p.y>256||Math.abs(p.yaw)>360000)throw new Error('Position outside room bounds');
  if(now-peer.lastPosition<80)throw new Error('Position update too frequent');
  // Client-authoritative movement: reach validation is not an anti-cheat.
  const equipment=validateEquipmentIds(p.equipment===undefined?(peer.equipment||Array(8).fill(0)):p.equipment);
  if(p.weapon!==undefined&&p.weapon!==0&&![100,101,102,103,150,151].includes(p.weapon)&&!Object.hasOwn(weapons,p.weapon))throw Error('Invalid visible weapon');
  if(p.offhand!==undefined&&p.offhand!==0&&p.offhand!==148)throw Error('Invalid offhand');
  return {weapon:p.weapon||0,offhand:p.offhand||0,type:'player',id:peer.id,name:peer.name,x:p.x,y:p.y,z:p.z,yaw:((p.yaw%360)+360)%360,equipment};
}
export function validateEdit(p,peer,edits,now,maxBlock=18,bound=64) {
  if(!integer(p.x)||!integer(p.y)||!integer(p.z)||!integer(p.block)||p.x < -bound||p.x>=bound||p.z < -bound||p.z>=bound||p.y<=0||p.y>=256||p.block<0||p.block>maxBlock||p.block===9)throw new Error('Invalid block edit (bedrock and y=0 are protected)');
  if(!peer.positioned)throw new Error('Send position before editing');
  if(now-peer.lastEdit<100)throw new Error('Block update too frequent');
  if(Math.hypot(p.x+.5-peer.x,p.y+.5-peer.y,p.z+.5-peer.z)>8)throw new Error('Block out of reach');
  const key=`${p.x},${p.y},${p.z}`;
  if(!edits.has(key)&&edits.size>=MAX_EDITS)throw new Error('Room edit limit reached');
  return {key,x:p.x,y:p.y,z:p.z,block:p.block};
}
export class RoomState {
  constructor(config,edits=[],savedPlayers=[]) {this.config={...config,contentVersion:config.contentVersion??contentVersionFor(config.rulesVersion)};this.members=new Map();this.observers=new Map();this.savedPlayers=new Map(savedPlayers.map(s=>[s.key,s.save]));this.edits=new Map(edits.map(e=>[`${e.x},${e.y},${e.z}`,e]));this.fauna=new Fauna(config.seed,config.wildlife||{},this.edits,this.config.contentVersion);this.living=new Living(config.seed,config.living||{},this.edits,this.config.contentVersion);this.living.restorePending();this.fauna.dynamicCells=this.living.cells;}
  setMembers(peers){this.members=new Map(peers.map(p=>[p.id,p]));}

  clock(now=Date.now()){return 420+Math.max(0,(now-(this.config.startedAt||now))/1000);}
  lobbyState(){return {clock:this.clock(),type:'lobby',started:!!this.config.started,hostId:[...this.members.values()].find(p=>p.playerKey===this.config.ownerKey)?.id||'',players:[...this.members.values()].map(publicPeer),serverNow:Date.now()};}
  disconnect(peer,persist=()=>{}){this.members.delete(peer.id);this.observers.delete(peer.id);let next=this.config;
    if(next.lobby&&next.ownerKey===peer.playerKey&&this.members.size)next={...next,ownerKey:this.members.values().next().value.playerKey};
    if(next!==this.config){persist(next);this.config=next;}}
  welcome(peer,peers) {
    this.setMembers([...peers.filter(p=>p.id!==peer.id),peer]);
    const {wildlife,ownerKey,living,...publicConfig}=this.config,save=this.savedPlayers.get(peer.playerKey)||null;
    return {living:this.living.save(),ownerTag:ownerTag(peer.playerKey||peer.id),host:peer.playerKey===ownerKey,serverNow:Date.now(),type:'welcome',serverRulesVersion:RULES_VERSION,clock:420+Math.max(0,(Date.now()-(this.config.startedAt||Date.now()))/1000),...publicConfig,id:peer.id,edits:[...this.edits.values()],save,players:peers.filter(p=>p.id!==peer.id&&p.positioned).map(publicPeer),animals:this.fauna.snapshots(),loot:this.fauna.pending(peer.playerKey,save?.claimedAnimalLoot||[]),dayNight:dayNight(Date.now(),this.config.startedAt||Date.now())};
  }
  handle(peer,raw,now,persistEdit,persistPlayer=()=>{},persistFauna=()=>{}) {
    if(!consumeRate(peer,now))throw new Error('Rate limit');
    const p=parseMessage(raw);this.members.set(peer.id,peer);
    if(p.type==='lobby_start'){
      if(!this.config.lobby||this.config.started||this.config.ownerKey!==peer.playerKey)throw Error('Only host may start the waiting lobby');
      const next={...this.config,started:true,startedAt:now};persistFauna(next);this.config=next;return {...this.lobbyState(),type:'lobby_start',serverNow:now};
    }
    if(this.config.lobby&&!this.config.started)throw Error('Wait for host to start the lobby');
    if(p.type==='position') {
      const day=dayNight(now,this.config.startedAt||now);
      const message=validatePosition(p,peer,now,384);Object.assign(peer,message,{positioned:true,lastPosition:now});message.clock=this.clock(now);this.observers.set(peer.id,{...peer,seen:now});
      for(const [id,observer] of this.observers)if(now-observer.seen>5000)this.observers.delete(id);
      if(!this.config.runEnded){
        const active=[...this.observers.values()].filter(p=>this.savedPlayers.get(p.playerKey)?.survival?.health!==0);
        const tick=this.fauna.tick(now,active,day.night);if(tick){Object.assign(message,tick);if(this.config.mode===2)message.damageEvents=[];if(now-this.fauna.lastPersist>=5000){const next={...this.config,wildlife:this.fauna.save()};persistFauna(next);this.config=next;this.fauna.lastPersist=now;}}
      }
      if(!this.config.runEnded){const candidate=new Living(this.config.seed,this.living.save(),this.edits,this.config.contentVersion);candidate.last=this.living.last;candidate.flow=this.living.flow;candidate.fluidPass=this.living.fluidPass;candidate.queue=this.living.queue.map(p=>({...p}));candidate.queued=new Set(this.living.queued);candidate.paths=new Map(this.living.paths);if(candidate.tick(now,this.clock(now),[...this.observers.values()].filter(p=>this.savedPlayers.get(p.playerKey)?.survival?.health!==0))){const next={...this.config,living:candidate.save()};persistFauna(next);this.config=next;this.living=candidate;this.fauna.dynamicCells=candidate.cells;message.living=candidate.save();if(this.config.mode!==2)message.damageEvents=[...(message.damageEvents||[]),...candidate.impacts];}}
      return message;
    }
    if(p.type==='arrow_shot') {if(this.config.runEnded||!peer.positioned||this.savedPlayers.get(peer.playerKey)?.survival?.health===0||now-(peer.lastBowShot||0)<1300||!Number.isInteger(p.requestId)||p.requestId<1||p.requestId>2147483647)throw Error('Invalid bow shot / cooldown');peer.bowShots=Object.fromEntries(Object.entries(peer.bowShots||{}).filter(([id,s])=>s.until>now));if(Object.keys(peer.bowShots).length>=4)throw Error('Too many flying arrows');peer.bowShots[p.requestId]={x:peer.x,y:peer.y,z:peer.z,until:now+2500};peer.lastBowShot=now;return {type:'arrow_shot',id:peer.id,requestId:p.requestId};}
    if(p.type==='animal_hit') {
      if(this.config.runEnded||this.savedPlayers.get(peer.playerKey)?.survival?.health===0)throw Error('Wildlife interactions unavailable');
      if(!Number.isInteger(p.requestId)||p.requestId<0||p.requestId>2147483647)throw Error('Invalid attack request ID');
      const candidate=new Fauna(this.config.seed,this.fauna.save(),this.edits,this.config.contentVersion);candidate.dynamicCells=this.living.cells;const message=candidate.hit(peer,p.animal,p.weapon,now,this.config.mode===2,p.requestId),next={...this.config,wildlife:candidate.save()};
      // Death, tombstone and pending loot commit atomically BEFORE health mutation / acknowledgement.
      persistFauna(next);candidate.lastTick=this.fauna.lastTick;candidate.lastPersist=now;this.fauna=candidate;this.config=next;peer.lastAnimalHit=now;if(p.weapon===164)delete peer.bowShots[p.requestId];return message;
    }
    if(p.type==='living_action') {
      if(this.config.runEnded||!Number.isInteger(p.requestId)||p.requestId<1||p.requestId<= (peer.lastLivingRequest||0)||now-(peer.lastLivingAction||0)<350)throw Error('Living interaction unavailable / cooldown');
      const save=validatePlayerSave(p.save),previous=this.savedPlayers.get(peer.playerKey);
      if(previous&&save.inventory.revision<previous.inventory.revision)throw Error('Stale inventory');
      for(const id of save.claimedAnimalLoot)if(!this.fauna.loot.some(l=>l.id===id&&l.key===peer.playerKey))throw Error('Unknown loot claim');
      for(const id of previous?.claimedAnimalLoot||[])if(!save.claimedAnimalLoot.includes(id))throw Error('Loot rollback');
      const candidate=new Living(this.config.seed,this.living.save(),this.edits,this.config.contentVersion);candidate.last=this.living.last;candidate.flow=this.living.flow;candidate.fluidPass=this.living.fluidPass;candidate.queue=this.living.queue.map(p=>({...p}));candidate.queued=new Set(this.living.queued);candidate.paths=new Map(this.living.paths);
      transact(candidate,p,peer,save);const next={...this.config,living:candidate.save()};persistPlayer(peer.playerKey,save,next);this.config=next;this.living=candidate;this.fauna.dynamicCells=candidate.cells;this.savedPlayers.set(peer.playerKey,save);peer.lastLivingRequest=p.requestId;peer.lastLivingAction=now;
      return {type:'living',id:peer.id,requestId:p.requestId,living:candidate.save(),privateSave:save};
    }
    if(p.type==='chat') {
      if(typeof p.message!=='string'||p.message.length>240)throw new Error('Chat must be at most 240 characters');
      const message=p.message.replace(/[<>\x00-\x1f\x7f]/g,'').trim();
      if(!message)throw new Error('Empty chat message');
      if(now-(peer.lastChat??-10000)<1000)throw new Error('Chat cooldown');
      peer.lastChat=now;
      return {type:'chat',id:peer.id,name:peer.name,message};
    }
    if(p.type==='edit') {
      if(this.config.runEnded)throw new Error('Hardcore run has ended');
      const edit=validateEdit(p,peer,this.edits,now,97,384),record={x:edit.x,y:edit.y,z:edit.z,block:edit.block,rev:this.config.rev+1};
      // Persistence succeeds before acknowledgement/broadcast and memory mutation.
      let candidate=null,next={...this.config,rev:record.rev};{candidate=new Living(this.config.seed,this.living.save(),this.edits,this.config.contentVersion);candidate.queue=this.living.queue.map(p=>({...p}));candidate.queued=new Set(this.living.queued);candidate.last=this.living.last;candidate.flow=this.living.flow;candidate.fluidPass=this.living.fluidPass;const before=this.living.block(edit.x,edit.y,edit.z);candidate.edited(edit);if(edit.block===0&&before>0&&before!==7&&before!==8&&this.config.mode!==2&&!candidate.drop(toolDrop(before),1,0,edit.x+.5,edit.y+.5,edit.z+.5))throw Error('Dropped item limit');next.living=candidate.save();}persistEdit(record,next);this.config=next;if(candidate){this.living=candidate;this.fauna.dynamicCells=candidate.cells;}this.config.rev=record.rev;this.edits.set(edit.key,record);peer.lastEdit=now;
      return {type:'edit',...record,id:peer.id,living:candidate?candidate.save():undefined};
    }
    if(p.type==='state') {
      if(!integer(this.config.rulesVersion)||this.config.rulesVersion<2||this.config.rulesVersion>RULES_VERSION||!validCode(peer.playerKey))throw new Error('Persistent player key required');
      if(this.config.runEnded)throw new Error('Hardcore run has ended');
      const save=validatePlayerSave(p.save);const dead=save.survival.health<=0,previous=this.savedPlayers.get(peer.playerKey),firstDeath=dead&&(!previous||previous.survival.health>0);
      if(previous&&save.inventory.revision<previous.inventory.revision)throw Error('Stale inventory after confirmed transaction');
      for(const id of save.claimedAnimalLoot){if(!this.fauna.loot.some(l=>l.id===id&&l.key===peer.playerKey))throw Error('Unknown animal loot claim');}
      for(const id of previous?.claimedAnimalLoot||[])if(!save.claimedAnimalLoot.includes(id))throw Error('Animal loot claims cannot be rolled back');
      const forced=p.force===true;
      if(peer.lastState>0&&now-peer.lastState<19000&&!firstDeath&&!(forced&&(peer.lastForcedSave===0||now-peer.lastForcedSave>=60000)))throw new Error('Save update too frequent');
      if(!this.savedPlayers.has(peer.playerKey)&&this.savedPlayers.size>=64)throw new Error('Saved player limit reached');
      const ended=this.config.mode===1&&dead,next={...this.config,runEnded:ended||this.config.runEnded,campaign:{...this.config.campaign,milestones:(this.config.campaign?.milestones||0)|save.milestones,runEnded:ended||this.config.runEnded}};
      // Stats/inventory are trusted for friends; this is validation and persistence, not anti-cheat.
      persistPlayer(peer.playerKey,save,next);
      this.savedPlayers.set(peer.playerKey,save);this.config=next;peer.lastState=now;if(forced)peer.lastForcedSave=now;
      return ended?{type:'run_ended',id:peer.id,message:'A teammate died. The entire hardcore run is over.',runEnded:true}:{type:'state_saved',id:peer.id,campaign:next.campaign};
    }
    throw new Error('Unknown packet type');
  }
}

export function validatePlayerSave(save) {
  if(!save||typeof save!=='object'||!save.inventory||!save.survival)throw new Error('Invalid player save');
  const maxStack=id=>(id>=149&&id<=165)?1:((id>=100&&id<=108)||(id>=130&&id<=132)||(id>=190&&id<=196)||id===666)?1:[110,111,112,135,138].includes(id)?32:64;
  const validItem=id=>integer(id)&&(id===0||(id>=1&&id<=17)||(id>=19&&id<=48)||(id>=54&&id<=65)||(id>=70&&id<=74)||id===76||id===77||(id>=79&&id<=81)||(id>=86&&id<=88)||(id>=92&&id<=97)||(id>=100&&id<=114)||(id>=120&&id<=123)||(id>=130&&id<=132)||[135,136,138,139].includes(id)||(id>=140&&id<=148)||(id>=149&&id<=165)||(id>=190&&id<=196)||id===666);
  const cleanStack=s=>{
    if(!s||!validItem(s.item)||!integer(s.count)||s.count<0||s.count>maxStack(s.item)||!integer(s.durability)||s.durability<0||s.durability>1500||(s.item===0)!==(s.count===0))throw new Error('Invalid item stack');
    const life={150:450,151:1500,...Object.fromEntries(Object.entries(weapons).map(([id])=>[id,({152:380,153:1100,154:260,155:800,156:340,157:1050,158:420,159:1200,160:500,161:1400,162:450,163:1300,164:400})[id]])),100:60,101:140,102:120,103:160,105:180,106:260,107:220,108:180};if(s.durability>(life[s.item]||0))throw new Error('Invalid tool durability');
    return {item:s.item,count:s.count,durability:s.durability};
  };
  const empty=()=>({item:0,count:0,durability:0});
  const extras=(value,length)=>{if(value===undefined)return Array.from({length},empty);if(!Array.isArray(value)||value.length!==length)throw new Error('Invalid crafting/storage size');return value.map(cleanStack);};
  const inv=save.inventory;
  const offhand=cleanStack(inv.offhand||empty());if(offhand.count&&((offhand.item!==148&&offhand.item!==54)||offhand.count!==1))throw Error("Invalid offhand slot");
  if(!Array.isArray(inv.slots)||inv.slots.length!==45||!integer(inv.selected)||inv.selected<0||inv.selected>8)throw new Error('Expected 45 inventory slots and selected hotbar 0..8');
  const equipment=extras(inv.equipment,8);validateEquipmentIds(equipment.map(s=>s.count?s.item:0));
  const slots=inv.slots.map(cleanStack),grid=extras(inv.grid,9),cursor=cleanStack(inv.cursor||empty());
  const raw=inv.furnace||{},furnace={input:cleanStack(raw.input||empty()),fuel:cleanStack(raw.fuel||empty()),output:cleanStack(raw.output||empty())};
  for(const [key,min,max] of [['burn',0,40],['progress',0,8],['recipe',0,147],['x',-384,383],['y',0,255],['z',-384,383]]){
    const value=raw[key]===undefined?0:raw[key];if(!finite(value)||value<min||value>max||(!['burn','progress'].includes(key)&&!integer(value)))throw new Error('Invalid furnace '+key);furnace[key]=value;
  }
  let grave=[],graveExtras=[];
  if(save.grave?.length){
    if(!Array.isArray(save.grave)||save.grave.length!==45)throw new Error('Invalid grave inventory');
    grave=save.grave.map(cleanStack);if(save.graveExtras?.length&&![13,21,22].includes(save.graveExtras.length))throw new Error('Invalid grave equipment size');graveExtras=save.graveExtras?.length?extras(save.graveExtras,save.graveExtras.length):[];
    for(const key of ['graveX','graveY','graveZ'])if(!finite(save[key])||Math.abs(save[key])>32000)throw new Error('Invalid grave position');
  }
  const claimedAnimalLoot=save.claimedAnimalLoot||[];
  if(!Array.isArray(claimedAnimalLoot)||claimedAnimalLoot.length>256||new Set(claimedAnimalLoot).size!==claimedAnimalLoot.length||claimedAnimalLoot.some(id=>typeof id!=='string'||!/^a:-?\d{1,5}:-?\d{1,5}$/.test(id)))throw Error('Invalid animal loot claims');
  const v=save.survival;
  for(const [key,min,max] of [['health',0,100],['hunger',0,100],['stamina',0,100],['temperature',25,43],['wetness',0,1]])if(!finite(v[key])||v[key]<min||v[key]>max)throw new Error('Invalid survival '+key);
  const air=v.air===undefined?100:v.air;if(!finite(air)||air<0||air>100)throw new Error('Invalid air');
  const body=v.body===undefined?{hp:Array(6).fill(v.health),trauma:0}:v.body;
  if(!body||!Array.isArray(body.hp)||body.hp.length!==6||body.hp.some(h=>!finite(h)||h<0||h>100)||!finite(body.trauma)||body.trauma<0||body.trauma>120)throw Error('Invalid body injuries');
  if(v.health>0&&(body.hp[0]===0||body.hp[1]===0))throw Error('Vital injury must be fatal');
  return {claimedAnimalLoot:[...claimedAnimalLoot],grave,graveExtras,graveX:grave.length?save.graveX:0,graveY:grave.length?save.graveY:0,graveZ:grave.length?save.graveZ:0,hasBedRespawn:save.hasBedRespawn===true,bedX:integer(save.bedX)&&Math.abs(save.bedX)<=4096?save.bedX:0,bedY:integer(save.bedY)&&save.bedY>=0&&save.bedY<=255?save.bedY:0,bedZ:integer(save.bedZ)&&Math.abs(save.bedZ)<=4096?save.bedZ:0,milestones:integer(save.milestones)?save.milestones&3:0,inventory:{slots,grid,cursor,furnace,equipment,offhand,selected:inv.selected,revision:integer(inv.revision)?inv.revision:0},survival:{body:{hp:[...body.hp],trauma:body.trauma},health:v.health,hunger:v.hunger,stamina:v.stamina,temperature:v.temperature,wetness:v.wetness,air,dead:v.health<=0},equippedCoat:save.equippedCoat===true&&slots.some(s=>s.item===104&&s.count===1)};
}

export function validateEquipmentIds(ids){
 const allowed=[130,104,131,132,105,106,107,108];
 if(!Array.isArray(ids)||ids.length!==8||ids.some((id,i)=>!Number.isInteger(id)||(id!==0&&id!==allowed[i])))throw new Error('Invalid equipment slot');return [...ids];
}

// New content must never reach a pre-expansion client (unknown IDs would become air).
export function acceptsClient(config,clientRules){const n=Number(clientRules);return Number.isInteger(n)&&n>=2&&n<=RULES_VERSION;}

export function packetError(raw,error){let p={};try{if(typeof raw==='string'&&raw.length<=MAX_MESSAGE)p=JSON.parse(raw)||{};}catch{}return {type:'error',message:error.message,code:typeof p.type==='string'?p.type:'',requestId:Number.isInteger(p.requestId)?p.requestId:0};}

export function publicConfig(config){const {ownerKey,wildlife,living,...safe}=config;return safe;}
