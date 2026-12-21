using System;
namespace LestingCraft.Gameplay
{
    public enum GameMode { Survival=0,Hardcore=1,Creative=2 }
    public static class GameRules
    {
        public const int Version=17;
        public static readonly string[] ModeNames={"Выживание","Хардкор","Творческий"};
        public static readonly string[] ModeDescriptions={"Свободное выживание в одном естественном мире.","Одна жизнь на команду. Любая смерть завершает забег.","Свободное строительство и полёты."};
        public static bool AcceptsRoom(int roomRules,int serverRules)=>serverRules>=Version&&(roomRules>=3&&roomRules<=Version);
        public static bool IsValid(int mode)=>mode>=0&&mode<3;
        public static bool CanDie(GameMode mode)=>mode!=GameMode.Creative;
    }
    [Serializable] public sealed class CampaignProgress
    {
        public int milestones;public bool runEnded;
    }
}
