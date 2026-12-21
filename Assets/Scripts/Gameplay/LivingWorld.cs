using System;
using System.Collections.Generic;
using UnityEngine;
using LestingCraft.Networking;
using LestingCraft.Presentation;
namespace LestingCraft.Gameplay
{
 public sealed class LivingWorld:MonoBehaviour
 {
  SurvivalSession s;LivingSimulation sim;LivingSave remote=new LivingSave();readonly Dictionary<Vector3Int,LivingCell> cellCache=new Dictionary<Vector3Int,LivingCell>();readonly Dictionary<string,GameObject> drops=new Dictionary<string,GameObject>();float tick,spawn,collect,pendingAt;int request;string pendingAction="";public bool Pending{get;private set;}public string Owner="local";
  public string Hint="";
  public bool Enabled=>s&&s.World.Ready;
  public void Initialize(SurvivalSession session){s=session;sim=new LivingSimulation(s.World.Seed,s.Data.living,s.World.GetBlock,s.World.Edit);if(s.Data.blocks!=null)for(int i=s.Data.blocks.Length-1;i>=0;i--){var b=s.Data.blocks[i];for(int axis=0;axis<7;axis++){int x=b.x+(axis==1?1:axis==2?-1:0),y=b.y+(axis==3?1:axis==4?-1:0),z=b.z+(axis==5?1:axis==6?-1:0);int id=s.World.GetBlock(x,y,z);if(id==6||id==7||id==8||id==32)sim.Wake(new Vector3Int(x,y,z));}}sim.OnImpact=(damage,part)=>s.Impact(damage,part,-s.Player.transform.forward);s.World.FluidHeight=Height;}
  public float Height(int x,int y,int z){if(!Enabled)return 1;if(!s.Game.Online)return sim.Height(x,y,z);return cellCache.TryGetValue(new Vector3Int(x,y,z),out var c)&&c.level>0?Mathf.Max(.125f,1-c.level/8f):1;}
  public LivingSave Save()=>s.Game.Online?remote:sim.Save();
  public void Edited(Vector3Int p){if(Enabled&&!s.Game.Online)sim.Edited(p);}
  public bool CanDrop=>Enabled&&(!s.Game.Online||!Pending);
  public bool SpawnDrop(int item,int count,int durability,Vector3 p,Vector3 velocity){return Enabled&&!s.Game.Online&&sim.Drop(item,count,durability,p,velocity)!=null;}
  public void Apply(NetPacket packet){if(packet.living!=null){remote=packet.living;var previous=new Dictionary<Vector3Int,LivingCell>(cellCache);cellCache.Clear();if(remote.cells!=null)foreach(var c in remote.cells){var key=new Vector3Int(c.x,c.y,c.z);cellCache[key]=c;if(!previous.TryGetValue(key,out var old)||old.block!=c.block||old.level!=c.level)s.World.Edit(c.x,c.y,c.z,(ushort)c.block);}}if(!string.IsNullOrEmpty(packet.ownerTag))Owner=packet.ownerTag;if(packet.type=="living_saved"&&packet.requestId==request){if(packet.save!=null){if(!s.Vitals.dead){s.Data.player.inventory=packet.save.inventory;s.Inventory.Normalize();}else if(s.Mode!=GameMode.Hardcore){s.Data.player.grave=packet.save.inventory.Clone().slots;s.Data.player.graveExtras=packet.save.inventory.ExtraStacks();}}Pending=false;}if(packet.type=="error"&&packet.code=="living_action"){Pending=false;s.Notice=string.IsNullOrEmpty(packet.message)?"Действие отклонено сервером":packet.message;}}
  void Send(string action,string id=""){if(Pending)return;s.ResetMining();Pending=true;pendingAction=action;pendingAt=Time.unscaledTime;s.Game.SendPacket(new NetPacket{type="living_action",action=action,animal=id,requestId=++request,save=s.Data.player});}
  public void DropActive(){if(!Enabled||Pending||!s.CanInteract)return;var stack=s.Inventory.Active;if(stack.count<=0)return;if(s.Game.Online){Send("drop");return;}float reach=.6f;if(LestingCraft.Runtime.VoxelRaycast.Trace(s.Player.Camera.transform.position,s.Player.Camera.transform.forward,.8f,s.World.GetBlock,out var wall))reach=Mathf.Clamp(wall.Distance-.16f,.02f,.6f);Vector3 p=s.Player.Camera.transform.position+s.Player.Camera.transform.forward*reach;if(SpawnDrop(stack.item,1,stack.durability,p,s.Player.Camera.transform.forward*3+Vector3.up)){stack.count--;if(stack.count<=0){stack.item=0;stack.durability=0;}s.Inventory.revision++;s.Checkpoint();}}
  public bool Overlaps(Vector3Int p){if(!Enabled)return false;var b=new Bounds((Vector3)p+Vector3.one*.5f,Vector3.one);foreach(var a in Save().actors)if(a.health>0&&b.Intersects(new Bounds(new Vector3(a.x,a.y+.8f,a.z),new Vector3(.6f,a.kind==1?.6f:1.8f,.6f))))return true;return false;}
  void Update()
  {
   if(!Enabled||!s.World.Ready||s.Data.campaign.runEnded)return;
   if(Pending&&Time.unscaledTime-pendingAt>8){s.Notice="Ожидание ответа сервера: повторный вход восстановит подтверждённый инвентарь";return;}
   var eye=s.Player.Camera.transform.position;tick+=Time.deltaTime;spawn+=Time.deltaTime;collect+=Time.deltaTime;
   if(!s.Game.Online){if(spawn>2){spawn=0;sim.Spawn(eye.x,eye.z);}int steps=0;while(tick>=.05f&&steps++<5){sim.Step(.05f,s.Data.clock,eye.x,eye.y,eye.z,Owner);tick-=.05f;}}
   var state=Save();if(collect>.45f&&!s.Vitals.dead&&!Pending){collect=0;foreach(var d in state.drops)if(!d.blockBody&&d.age>.6f&&Vector3.Distance(new Vector3(d.x,d.y,d.z),eye-Vector3.up*.8f)<1.8f&&s.Inventory.CanAdd(d.item,d.count)){if(s.Game.Online)Send("pickup",d.id);else{if(s.Inventory.AddStack(new ItemStack{item=d.item,count=d.count,durability=d.durability})){sim.Drops.Remove(d);s.Checkpoint();}}break;}}
   // Settler visuals are gone with the structure/NPC systems; only drops render.
   var visible=new HashSet<string>();var remove=new List<string>();
   visible.Clear();foreach(var d in state.drops){visible.Add(d.id);if(!drops.TryGetValue(d.id,out var g)){g=new GameObject("Выпавший предмет "+d.item,typeof(MeshFilter),typeof(MeshRenderer));g.transform.SetParent(transform);g.GetComponent<MeshFilter>().sharedMesh=VoxelItemModels.MeshFor(d.item);g.GetComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>(d.item==7?"Generated/Water":d.item==44?"Generated/Glass":d.item==11||d.item==145?"Generated/Crystal":"Generated/VoxelObjects");g.transform.localScale=Vector3.one*(d.blockBody?.98f:.26f);drops[d.id]=g;}g.transform.localScale=Vector3.one*(d.blockBody?.98f:.26f);g.transform.position=new Vector3(d.x,d.y+(d.blockBody?.5f:.13f),d.z);if(!d.blockBody)g.transform.Rotate(0,Time.deltaTime*30,0);}remove.Clear();foreach(var pair in drops)if(!visible.Contains(pair.Key)){Destroy(pair.Value);remove.Add(pair.Key);}foreach(var id in remove)drops.Remove(id);
  }
 }
}
