// Compile-only stubs for the game types the Ember UI binds to.
// Signatures mirror the real runtime so a green mcs run in CI means the UI code
// matches the game API. Never shipped (outside Assets).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LestingCraft.Gameplay
{
    public enum WeatherKind { Clear, Cloudy, Rain, Snow, Storm }

    public readonly struct WeatherSample
    {
        public readonly WeatherKind Kind;
        public readonly float Precipitation, Air, Clouds, Wind;
        public WeatherSample(WeatherKind kind, float rain, float air, float clouds, float wind)
        { Kind = kind; Precipitation = rain; Air = air; Clouds = clouds; Wind = wind; }
    }

    public sealed class ItemStack
    {
        public int item, count, durability;
        public ItemStack Clone() { return new ItemStack { item = item, count = count, durability = durability }; }
    }

    public readonly struct ItemDefinition
    {
        public readonly int Id, MaxStack, Durability;
        public readonly string Name;
        public readonly ushort Block;
        public readonly float Food, Insulation;
    }

    public static class Items
    {
        public const int Torch = 148, Coat = 104;
        public static bool Exists(int id) { return true; }
        public static ItemDefinition Get(int id) { return default(ItemDefinition); }
    }

    public sealed class Inventory
    {
        public const int SlotCount = 45, HotbarCount = 9;
        public ItemStack[] slots = new ItemStack[SlotCount];
        public ItemStack[] grid = new ItemStack[9];
        public ItemStack[] equipment = new ItemStack[8];
        public ItemStack cursor = new ItemStack();
        public ItemStack offhand = new ItemStack();
        public int selected, revision;
        public bool AddStack(ItemStack stack) { return false; }
        public void Normalize() { }
        public void NormalizeNulls() { }
    }

    public static class Equipment
    {
        public const int Count = 8;
        public static readonly string[] Names = new string[Count];
        public static float Protection(Inventory inv) { return 0f; }
        public static float Insulation(Inventory inv) { return 0f; }
    }

    public sealed class GridRecipe
    {
        public readonly int Output, Count, Width, Height;
        public readonly int[] Pattern;
    }

    public static class CraftingTable
    {
        public static GridRecipe[] All = new GridRecipe[0];
        public static GridRecipe Match(ItemStack[] grid, int size) { return null; }
        public static bool ReturnGrid(Inventory inventory) { return false; }
        public static bool Fill(Inventory inventory, GridRecipe recipe, int size) { return false; }
        public static int Take(Inventory inventory, int size, bool toInventory) { return 0; }
    }

    public static class InventoryInteraction
    {
        public static ItemStack Get(Inventory inv, int slot) { return null; }
        public static void Click(Inventory inv, int slot, bool right, bool shift) { }
    }

    public sealed class SurvivalState
    {
        public float health = 100, hunger = 100, stamina = 100, temperature = 37, air = 100, thirst = 100;
        public bool dead;
    }

    public sealed class PlayerSave
    {
        public Inventory inventory = new Inventory();
        public SurvivalState survival = new SurvivalState();
        public void Normalize() { }
    }

    public sealed class SavedBlock { public int x, y, z, block; }

    public sealed class SessionSave
    {
        public int schema = 3, contentVersion = 8, seed, mode;
        public double clock = 420;
        public PlayerSave player = new PlayerSave();
        public SavedBlock[] blocks = new SavedBlock[0];
    }

    public static class LocalSave
    {
        public static bool Exists { get { return false; } }
        public static SessionSave Load() { return null; }
        public static void Store(SessionSave save) { }
        public static void Clear() { }
    }

    public static class GameRules
    {
        public static readonly string[] ModeNames = { "Выживание", "Хардкор", "Творческий" };
    }

    public enum GameMode { Survival, Hardcore, Creative }

    public sealed class SurvivalSession : MonoBehaviour
    {
        public SessionSave Data { get; private set; }
        public Inventory Inventory { get { return null; } }
        public SurvivalState Vitals { get { return null; } }
        public string Notice;
        public LestingCraft.Runtime.FirstPersonController Player { get { return null; } }
        public LestingCraft.Presentation.DynamicWeather Weather { get { return null; } }
        public int TakeCraft(int width, bool shift) { return 0; }
        public void Checkpoint() { }
    }
}

namespace LestingCraft.Presentation
{
    public sealed class DynamicWeather : MonoBehaviour
    {
        public LestingCraft.Gameplay.WeatherSample Sample { get; private set; }
    }

    public sealed class VisualSettings
    {
        public int SchemaVersion;
        public int Preset;
        public int ViewDistance = 3;
        public float RenderScale = 1;
        public int ShadowResolution = 2048;
        public bool PostEffects = true;
        public bool AmbientOcclusion = true;
        public int VolumetricQuality = 1;
        public float Sensitivity = .10f;
        public float FieldOfView = 75;
        public float SfxVolume = .80f;
        public float AmbientVolume = .65f;
        public static VisualSettings Current { get; private set; }
        public static bool IsMobile { get { return false; } }
        public static void Load() { }
        public void Save() { }
        public void ApplyPreset(int preset) { }
        public void Apply() { }
        public void Clamp() { }
    }

    public static class VisualQualityPolicy
    {
        public const int Mobile = 0, Balanced = 1, High = 2, Ultra = 3, Cinematic = 4, Frontier = 5, Extreme = 6;
        public static int DefaultPreset(bool mobile) { return mobile ? Balanced : High; }
        public static int MaxViewDistance(bool mobile) { return mobile ? 4 : 7; }
        public static int MinViewDistance { get { return 2; } }
        public static int ClampPreset(int preset, bool mobile) { return preset; }
        public static int ClampViewDistance(int chunks, bool mobile) { return chunks; }
        public static string DisplayName(int preset) { return string.Empty; }
    }
}

namespace LestingCraft.Networking
{
    public sealed class ServerAddress
    {
        public string name = "", host = "", note = "";
        public int port = 443;
        public long lastSeen;
        public int lastPlayers = -1;
        public string Address { get { return host; } }
        public string Url { get { return host; } }
        public string Title { get { return host; } }
    }

    public static class ServerAddressRules
    {
        public const int DefaultPort = 443;
        public static bool TryParse(string input, string portText, out string host, out int port, out string error)
        { host = ""; port = DefaultPort; error = ""; return true; }
        public static string SuggestName(string host) { return host; }
        public static string Url(string host, int port) { return host; }
        public static string Display(string host, int port) { return host; }
    }

    public sealed class PublicServer
    {
        public string code, name;
        public int players, maxPlayers;
        public bool offline;
        public string PopulationText { get { return players + "/" + maxPlayers; } }
    }

    public sealed class ServerBook
    {
        public const int Capacity = 24;
        public readonly List<ServerAddress> Servers = new List<ServerAddress>();
        public int Count { get { return Servers.Count; } }
        public int Add(ServerAddress entry) { Servers.Add(entry); return Servers.Count - 1; }
        public void RemoveAt(int index) { Servers.RemoveAt(index); }
        public int IndexOf(string host, int port) { return -1; }
    }
}

namespace LestingCraft.Runtime
{
    public sealed class FirstPersonController : MonoBehaviour
    {
        public bool Active { get; set; }
        public Camera Camera { get { return null; } }
    }

    public sealed class PrototypeGame : MonoBehaviour
    {
        internal bool paused = true;

        public LestingCraft.Gameplay.SurvivalSession Session { get; private set; }
        public bool InWorld { get { return false; } }
        public bool WorldReady { get { return false; } }
        public bool Paused { get { return paused; } }
        public bool Online { get { return false; } }
        public bool HasSave { get { return false; } }
        public int SelectedMode { get; set; }
        public string Endpoint { get { return ""; } }
        public bool IsHostingLan { get { return false; } }
        public string ActiveLanAddress { get { return ""; } }
        public Transform MenuCameraRig { get { return null; } }
        public LestingCraft.Networking.ServerBook Servers { get { return null; } }

        public void QuitGame() { }
        public void PlayOffline() { }
        public void ContinueOffline() { }
        public void PlayNewWorld(int seed) { }
        public void ReturnToMenu() { }
        public void SetCursor(bool locked) { }
        public void TogglePause() { }
        public void SaveServers() { }
        public void BrowseServers(LestingCraft.Networking.ServerAddress entry, Action<LestingCraft.Networking.PublicServer[]> done, Action<string> failed) { }
        public void JoinPublishedWorld(string serverEndpoint, string roomCode, string worldName) { }
        public void QuickJoinByCodeOrAddress(string rawInput, Action<string> failed) { }
    }
}
