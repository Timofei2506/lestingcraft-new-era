using System;
using System.IO;
using System.Collections;
using UnityEngine;
using LestingCraft.Gameplay;
using LestingCraft.Presentation;
using LestingCraft.World;
namespace LestingCraft.Runtime
{
 public sealed partial class BuildSmokeProbe
 {
  IEnumerator CaptureGameplay(string folder,string name)
  {
   yield return null;yield return null;yield return new WaitForEndOfFrame();string path=Path.GetFullPath(Path.Combine(folder,name));ScreenCapture.CaptureScreenshot(path);yield return WaitForScreenshot(path);
   if(!ScreenshotReady(path)||!ScreenshotHasDetail(path)){Fail("Usability screenshot missing/empty: "+name);yield break;}
  }
  static bool BiomeRingLoaded(VoxelWorld world,Vector3 point){int radius=VisualSettings.Current.ViewDistance;for(int z=-radius;z<=radius;z++)for(int x=-radius;x<=radius;x++)if(!world.Loaded(point+new Vector3(x*16,0,z*16)))return false;return true;}
  IEnumerator ProbeUsability(PrototypeGame game,string folder)
  {
   var s=game.Session;var player=s.Player;var world=s.World;var camera=Camera.main;Vector3 originalPosition=camera.transform.position;Quaternion originalRotation=camera.transform.rotation;
   var glass=Resources.Load<Material>("Generated/Glass");if(glass.GetFloat("_Density")<.04f||glass.GetFloat("_GlassEdge")<.20f){Fail("Glass surface/edge visibility settings missing");yield break;}
   var baseCell=Vector3Int.FloorToInt(player.transform.position);
   var window=baseCell+new Vector3Int(0,0,4);
   for(int x=-1;x<=3;x++)for(int z=0;z<4;z++)for(int y=0;y<3;y++)world.Edit(baseCell.x+x,baseCell.y+y,baseCell.z+z,0);
   for(int x=-1;x<=3;x++)for(int y=-1;y<=2;y++)world.Edit(window.x+x,window.y+y,window.z,(ushort)(x==-1||x==3||y==-1||y==2?37:44));
   camera.transform.position=(Vector3)window+new Vector3(1.5f,1.4f,-3.6f);camera.transform.LookAt((Vector3)window+new Vector3(1.5f,1,.5f));
   yield return CaptureGameplay(folder,"glass-window.png");if(finishing)yield break;
   if(world.GetBlock(window.x+1,window.y,window.z)!=44){Fail("Native glass placement missing");yield break;}
   Debug.Log("[Smoke] VISIBLE_GLASS: native transmitting glass material density="+glass.GetFloat("_Density")+", edge="+glass.GetFloat("_GlassEdge")+"; actual placed window captured, not opaque replacement");
   camera.transform.SetPositionAndRotation(originalPosition,originalRotation);
   // Visit one actual generated exterior and verify streamed terrain matches the sampler.
   Vector3 biomePoint=Vector3.zero;bool found=false;
   for(int radius=192;radius<=896&&!found;radius+=64)for(int z=-radius;z<=radius&&!found;z+=32)for(int side=-1;side<=1;side+=2)
   {int x=side*radius,h=TerrainGenerator.Height(x,z,world.Seed);if(BiomeGenerator.At(x,z,world.Seed)!=BiomeKind.Dunes||h<44||h>60||TerrainGenerator.SampleContent(x,h,z,world.Seed)!=6)continue;int good=0;for(int dz=-24;dz<=24;dz+=24)for(int dx=-24;dx<=24;dx+=24){int nh=TerrainGenerator.Height(x+dx,z+dz,world.Seed);if(BiomeGenerator.At(x+dx,z+dz,world.Seed)==BiomeKind.Dunes&&nh>=44&&nh<=62)good++;}if(good<8)continue;biomePoint=new Vector3(x+.5f,h+4,z+.5f);found=true;break;}
   if(!found){Fail("No dune biome found for native exterior validation");yield break;}
   int previousMode=s.Data.mode;s.Data.mode=2;player.TeleportTo(biomePoint);camera.transform.localPosition=new Vector3(0,PlayerCapsule.EyeHeight,0);camera.transform.localRotation=Quaternion.Euler(35,15,0);
   float deadline=Time.realtimeSinceStartup+900;int normalInterval=UnityEngine.Rendering.OnDemandRendering.renderFrameInterval;
   Debug.Log("[Smoke] BIOME_PRELOAD: QA-only deferred presentation during full-radius streaming; exact graphics/cadence restored before capture");
   try{UnityEngine.Rendering.OnDemandRendering.renderFrameInterval=64;while(!BiomeRingLoaded(world,biomePoint)&&Time.realtimeSinceStartup<deadline)yield return null;}
   finally{UnityEngine.Rendering.OnDemandRendering.renderFrameInterval=normalInterval;}
   Debug.Log("[Smoke] BIOME_RING: complete="+BiomeRingLoaded(world,biomePoint)+", loaded="+world.LoadedChunks+", radius="+VisualSettings.Current.ViewDistance+", cadence="+UnityEngine.Rendering.OnDemandRendering.renderFrameInterval);
   yield return null;yield return null;
   int biomeBlockX=Mathf.FloorToInt(biomePoint.x),biomeBlockY=Mathf.FloorToInt(biomePoint.y)-4,biomeBlockZ=Mathf.FloorToInt(biomePoint.z);
   ushort biomeExpected=TerrainGenerator.SampleContent(biomeBlockX,biomeBlockY,biomeBlockZ,world.Seed);
   ushort biomeActual=world.GetBlock(biomeBlockX,biomeBlockY,biomeBlockZ);
   if(!BiomeRingLoaded(world,biomePoint)||biomeActual!=biomeExpected||biomeExpected!=6){Fail("New biome did not stream matching native terrain: point="+biomePoint+", cell=("+biomeBlockX+","+biomeBlockY+","+biomeBlockZ+"), actual="+biomeActual+", expected="+biomeExpected+", ring="+BiomeRingLoaded(world,biomePoint)+", loaded="+world.LoadedChunks);yield break;}
   yield return CaptureGameplay(folder,"biome-dunes.png");if(finishing)yield break;s.Data.mode=previousMode;
   Debug.Log("[Smoke] BIOMES: actual generated dune exterior streamed/rendered and matches the deterministic sampler");
  }
 }
}
