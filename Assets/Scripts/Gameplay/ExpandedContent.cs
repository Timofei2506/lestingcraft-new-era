using System;
namespace LestingCraft.Gameplay
{
 public readonly struct ExpandedBlock
 {public readonly int Id,Layer;public readonly string Name,Surface;public readonly float Hardness;public readonly bool Pick;public ExpandedBlock(int id,string name,string surface,float hardness,bool pick,int layer){Id=id;Name=name;Surface=surface;Hardness=hardness;Pick=pick;Layer=layer;}}
 public static class ExpandedContent
 {
  public const int MaxBlock=97,Version=6;
  public static readonly ExpandedBlock[] Blocks={
   new ExpandedBlock(19,"Угольная руда","ore-coal",2.5f,true,25),
   new ExpandedBlock(20,"Железная руда","ore",3.0f,true,14),
   new ExpandedBlock(21,"Медная руда","ore-copper",2.8f,true,24),
   new ExpandedBlock(22,"Золотая руда","ore-gold",3.2f,true,26),
   new ExpandedBlock(23,"Серебряная руда","ore-silver",3.0f,true,27),
   new ExpandedBlock(24,"Оловянная руда","ore-tin",2.7f,true,28),
   new ExpandedBlock(25,"Кварцевая жила","ore-quartz",2.6f,true,29),
   new ExpandedBlock(26,"Серная руда","ore-sulfur",2.3f,true,30),
   new ExpandedBlock(27,"Гранит","granite",2.5f,true,31),
   new ExpandedBlock(28,"Известняк","limestone",1.6f,true,32),
   new ExpandedBlock(29,"Сланец","slate",1.8f,true,33),
   new ExpandedBlock(30,"Мрамор","marble",2.4f,true,34),
   new ExpandedBlock(31,"Обсидиан","obsidian",6.0f,true,35),
   new ExpandedBlock(32,"Гравий","gravel",0.7f,false,36),
   new ExpandedBlock(33,"Глина","clay",0.6f,false,37),
   new ExpandedBlock(34,"Ил","mud",0.5f,false,38),
   new ExpandedBlock(35,"Замшелый камень","mossy-stone",1.5f,true,39),
   new ExpandedBlock(36,"Булыжник","cobblestone",1.7f,true,40),
   new ExpandedBlock(37,"Каменные кирпичи","stone-bricks",2.0f,true,41),
   new ExpandedBlock(38,"Треснувшие кирпичи","cracked-bricks",1.8f,true,42),
   new ExpandedBlock(39,"Глиняные кирпичи","clay-bricks",1.9f,true,43),
   new ExpandedBlock(40,"Полированный камень","polished-stone",2.1f,true,44),
   new ExpandedBlock(41,"Полированный гранит","polished-granite",2.6f,true,48),
   new ExpandedBlock(42,"Полированный мрамор","polished-marble",2.5f,true,49),
   new ExpandedBlock(43,"Песчаник","sandstone",1.2f,true,45),
   new ExpandedBlock(44,"Стекло","crystal",0.4f,false,12),
   new ExpandedBlock(45,"Угольный блок","coal-block",3.0f,true,46),
   new ExpandedBlock(46,"Медный блок","copper-block",3.5f,true,47),
   new ExpandedBlock(47,"Алмазная руда","diamond-ore",5.0f,true,57),
   new ExpandedBlock(48,"Алмазный блок","diamond-facets",5.5f,true,58),
   new ExpandedBlock(54,"Уличный факел","bark",0.35f,false,4),
   new ExpandedBlock(55,"Уютная кровать","planks",0.8f,false,16),
   new ExpandedBlock(56,"Кованый фонарь","metal-ingot",1.4f,true,51),
   new ExpandedBlock(57,"Книжный шкаф","planks",1.2f,false,16),
   new ExpandedBlock(58,"Резной дуб","wood-end",1.5f,false,5),
   new ExpandedBlock(59,"Черепичная крыша","terracotta-shingles",1.8f,true,80),
   new ExpandedBlock(60,"Листва сакуры","cherry-blossom",0.3f,false,81),
   new ExpandedBlock(61,"Светящийся гриб","glow-shroom",0.6f,false,82),
   new ExpandedBlock(62,"Красная терракота","red-mesa",1.9f,true,83),
   new ExpandedBlock(63,"Ледниковый лёд","glacial-ice",1.3f,true,84),
   new ExpandedBlock(64,"Магмовый базальт","magma-basalt",2.8f,true,85),
   new ExpandedBlock(65,"Лавандовый дёрн","grass-side",0.7f,false,3),
   new ExpandedBlock(70,"Урановая руда","uranium-ore",4.2f,true,86),
   new ExpandedBlock(71,"Урановый топливный блок","uranium-block",5.0f,true,87),
   new ExpandedBlock(72,"Силовой медный кабель","copper-cable",0.9f,false,88),
   new ExpandedBlock(73,"Промышленный аккумулятор","battery-bank",3.2f,true,89),
   new ExpandedBlock(74,"Топливный электрогенератор","generator-casing",3.5f,true,90),
   new ExpandedBlock(76,"Ядерный реактор ВВЭР","nuclear-reactor",6.5f,true,91),
   new ExpandedBlock(77,"Электрический прожектор","metal-ingot",1.8f,true,51),
   new ExpandedBlock(79,"Армированный бетон","reinforced-concrete",5.5f,true,92),
   new ExpandedBlock(80,"Сигнальная сталь","hazard-steel",4.0f,true,93),
   new ExpandedBlock(81,"Свинцовая биозащита","lead-shield",4.8f,true,94),
   new ExpandedBlock(82,"Белая ферменная опора","polished-marble",3.4f,true,49),
   new ExpandedBlock(83,"Асфальтобетон","basalt",2.6f,true,11),
   new ExpandedBlock(84,"Бронированное стекло","crystal",3.0f,true,12),
   new ExpandedBlock(85,"Стальные рельсы","steel-rail",1.6f,true,95),
   new ExpandedBlock(86,"Контактный электрорельс","powered-rail",1.9f,true,96),
   new ExpandedBlock(87,"Фугасный заряд С-4","c4-explosive",0.8f,false,97),
   new ExpandedBlock(88,"Остеклованный тринитит","obsidian",4.4f,true,35),
   new ExpandedBlock(92,"Саженец дуба","leaves",0.2f,false,6),
   new ExpandedBlock(93,"Саженец сакуры","cherry-blossom",0.2f,false,81),
   new ExpandedBlock(94,"Солнечный одуванчик","leaves",0.15f,false,6),
   new ExpandedBlock(95,"Алый мак","red-mesa",0.15f,false,83),
   new ExpandedBlock(96,"Небесный василёк","crystal",0.15f,false,12),
   new ExpandedBlock(97,"Лавандовый цветок","cherry-blossom",0.15f,false,81),
  };
  // Block ids are sparse above 97, so lookups go
  // through a table built once instead of assuming id-19 indexes the array.
  static readonly bool[] Known=BuildKnown();
  static bool[] BuildKnown(){var t=new bool[MaxBlock+1];for(int i=0;i<Blocks.Length;i++)t[Blocks[i].Id]=true;return t;}
  static readonly ExpandedBlock[] ById=BuildIndex();
  static ExpandedBlock[] BuildIndex(){var t=new ExpandedBlock[MaxBlock+1];for(int i=0;i<Blocks.Length;i++)t[Blocks[i].Id]=Blocks[i];return t;}
  public static bool Has(int id)=>id>=1&&id<=MaxBlock&&Known[id];
  /// <summary>Sparse lookup; Id==0 means &quot;not an expanded block&quot;.</summary>
  public static ExpandedBlock Lookup(int id)=>id>=0&&id<=MaxBlock?ById[id]:default(ExpandedBlock);
  public static bool NeedsPick(int id)=>id==1||id>=10&&id<=13||id==17||Has(id)&&ById[id].Pick;
  public static int Smelt(int id)=>id==70?190:id>=20&&id<=26?140+id-20:id==6?44:id==33?39:id==135?138:0;
 }
}
