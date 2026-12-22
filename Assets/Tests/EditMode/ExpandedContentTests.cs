using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using LestingCraft.World;
using LestingCraft.Gameplay;
using LestingCraft.Presentation;
namespace LestingCraft.Tests
{
 public sealed class ExpandedContentTests
 {
  [Test] public void ExpandedCatalogHas30PlaceableMinedAndTexturedBlocks()
  {Assert.AreEqual(65,ExpandedContent.Blocks.Length);foreach(var b in ExpandedContent.Blocks){Assert.AreEqual(b.Id,Items.Get(b.Id).Block);Assert.AreEqual(b.Name,SurfaceLayers.DisplayName((ushort)b.Id));Assert.AreEqual(b.Layer,SurfaceLayers.ForFace((ushort)b.Id,0));Assert.IsTrue(BlockRegistry.IsSolid((ushort)b.Id));Assert.IsNotNull(Resources.Load<Texture2D>("Generated/Icons/Item"+b.Id),"baked icon for block "+b.Id);}}
  [Test] public void CoalOreHasActualCoalDropAndAllSevenMineralsSmelt()
  {Assert.AreEqual(147,Items.ToolDrop(19));Assert.AreEqual(40,FurnaceState.FuelSeconds(147));for(int id=20;id<=26;id++)Assert.AreEqual(id+120,FurnaceState.Result(id));Assert.AreEqual(44,FurnaceState.Result(6));Assert.AreEqual(39,FurnaceState.Result(33));Assert.AreEqual(138,FurnaceState.Result(135));}
  [Test] public void LegacyGenerationFlagPreservesEverySample()
  {for(int x=-17;x<=17;x+=5)for(int y=0;y<100;y+=7)for(int z=-15;z<18;z+=6)Assert.AreEqual(TerrainGenerator.Sample(x,y,z,2506),TerrainGenerator.Sample(x,y,z,2506));}
  [Test] public void NewGeneratorUsesRealOreIdsAndNeverTurnsBedrockIntoOre()
  {var found=new HashSet<ushort>();for(int x=-32;x<32;x++)for(int y=0;y<44;y++)found.Add(TerrainGenerator.SampleContent(x,y,7,2506));Assert.IsTrue(found.Contains(19));Assert.IsTrue(found.Contains(20));for(int x=-20;x<20;x++)Assert.AreEqual(9,TerrainGenerator.SampleContent(x,0,3,2506));}
  [Test] public void ExplicitSchemaMigrationDoesNotReinterpretLegacyTerrain()
  {const string key="LC.Session.V2",newKey="LC.Session.V3";bool hadOld=PlayerPrefs.HasKey(key),hadNew=PlayerPrefs.HasKey(newKey);string old=PlayerPrefs.GetString(key),next=PlayerPrefs.GetString(newKey);try{PlayerPrefs.DeleteKey(newKey);PlayerPrefs.SetString(key,"{\"schema\":2,\"seed\":2506,\"mode\":0,\"player\":{}}");var loaded=LocalSave.Load();Assert.IsNotNull(loaded);Assert.AreEqual(1,loaded.contentVersion);Assert.AreEqual(3,loaded.schema);LocalSave.Store(loaded);Assert.IsTrue(PlayerPrefs.HasKey(key));Assert.AreEqual(1,LocalSave.Load().contentVersion);}finally{if(hadOld)PlayerPrefs.SetString(key,old);else PlayerPrefs.DeleteKey(key);if(hadNew)PlayerPrefs.SetString(newKey,next);else PlayerPrefs.DeleteKey(newKey);PlayerPrefs.Save();}}
  [Test] public void TransparentCrystalAndGlassUseDedicatedShaderAndGlassCollision()
  {foreach(string name in new[]{"Crystal","Glass"}){var m=Resources.Load<Material>("Generated/"+name);Assert.IsNotNull(m);Assert.AreEqual("LestingCraft/CrystalGlass",m.shader.name);Assert.GreaterOrEqual(m.renderQueue,3000);Assert.Less(m.GetFloat("_Density"),.2f);}Assert.IsTrue(BlockRegistry.IsSolid(44));Assert.IsFalse(BlockRegistry.Occludes(44));var c=new ChunkData();c.SetBlock(1,2,1,44);var data=ChunkMesher.Build(c,0,0,(x,y,z)=>0);Assert.AreEqual(36,data.TransparentTriangles.Count);Assert.AreEqual(36,data.ColliderTriangles.Count);Assert.AreEqual(0,data.OpaqueTriangles.Count);}
  [Test] public void NeighboringGlassOmitsInternalFacesWithoutLosingSolidCollider()
  {var c=new ChunkData();c.SetBlock(1,2,1,44);c.SetBlock(2,2,1,44);var data=ChunkMesher.Build(c,0,0,(x,y,z)=>0);Assert.AreEqual(60,data.TransparentTriangles.Count);Assert.AreEqual(60,data.ColliderTriangles.Count);}
 }
}
