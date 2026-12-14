using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BoplFixedMath;
using HarmonyLib;
using Steamworks;
using Steamworks.Data;
using UnityEngine;
using UnityEngine.SceneManagement;
using UObj = UnityEngine.Object;

namespace BoplDraft {
 [BepInPlugin(Id, "Bopl Draft", Version)]
 public sealed class Plugin : BaseUnityPlugin {
  public const string Id = "local.bopldraft";
  public const string Version = "0.4.0";
  internal static Plugin Self;
  internal static ConfigEntry<bool> Enabled;
  internal static ConfigEntry<int> Goal;
  internal static ConfigEntry<int> Seed;
  internal static bool SandboxMode;
  internal static bool SandboxNoCooldowns;
  internal static bool PendingSaveLoad;
  internal static TeamColors CachedTeamColors;
  internal static string Status = "Loading";
  internal static Engine Match;
  internal static readonly Dictionary<string, NamedSprite> Native = new Dictionary<string, NamedSprite>(StringComparer.OrdinalIgnoreCase);
  internal static readonly string[] Names = {
   "Dash","Grenade","Bow","Engine","Blink Gun","Gust","Growth Ray","Rock","Missile","Spike",
   "Time Stop","Smoke","Platform","Revival","Roll","Shrink Ray","Black Hole","Invisibility",
   "Meteor","Throw","Push","Tesla Coil","Mine","Teleport","Drill","Grappling Hook","Beam","Duplicator","Magnet Gun"
  };
  static readonly HashSet<string> StarterAttacks = new HashSet<string> { "Rock", "Grenade", "Bow", "Missile", "Roll", "Meteor", "Throw", "Drill", "Beam", "Mine" };

  internal static DraftPhase State = DraftPhase.Idle;
  static bool armed, transitioning, initialSpawnAttempted;
  static int? pendingWinner;
  static bool replayWarning;
  static readonly HashSet<string> ErrorTrace = new HashSet<string>();
  static GameSessionHandler delayedSpawn;
  static MethodInfo startSpawn;
  internal static readonly Queue<int> Queue = new Queue<int>();
  internal static Build Turn;
  internal static List<Card> Cards = new List<Card>();
  internal static Card Replacement;
  internal static string RoundMessage = "";
  internal static sbyte HoveredCardIndex = -1;
  internal static sbyte PickedCardIndex = -1;
  internal static bool RevealWasInitial;
  internal static float RevealStartedAt;
  internal static float RevealEndsAt;
  internal static byte PicksRemaining = 1;
  internal static byte PicksTotalForTurn = 1;
  static float roundStartedAt;
  static readonly Dictionary<int, int> deathsAtRoundStart = new Dictionary<int, int>();
  static readonly FieldInfo PlayerGamesWonField = AccessTools.Field(typeof(Player), "<GamesWon>k__BackingField");
  static readonly FieldInfo TimeBeforeSuddenDeathField = AccessTools.Field(typeof(GameSessionHandler), "TimeBeforeSuddenDeath");
  static Fix currentRoundSuddenDeathTime = (Fix)45L;

  internal static bool HooksReady { get { return hooksReady; } }
  internal static bool Online { get { return GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay; } }
  internal static bool Active { get { return !GameLobby.isPlayingAReplay && (Match != null || State == DraftPhase.Syncing); } }
  internal static bool Modal {
   get {
    return Active && (
     State == DraftPhase.Initial || State == DraftPhase.Draft || State == DraftPhase.Reveal ||
     State == DraftPhase.Ready || State == DraftPhase.Complete ||
     State == DraftPhase.Syncing || State == DraftPhase.SettlingWait);
   }
  }

  Harmony harmony;
  static ManualLogSource logSource;
  static string diagnosticPath;
  static DraftUI driver;
  static int driverCreatedFrame;
  static bool hooksReady;
  static bool menuPulseLogged, onlineMenuPulseLogged, updaterPulseLogged;
  static byte[] socketBuf = new byte[4096];
  static readonly object diagnosticLock = new object();

  static void Trace(string message) {
   try {
    if (diagnosticPath != null)
     lock (diagnosticLock) { File.AppendAllText(diagnosticPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + Environment.NewLine); }
   } catch { }
  }
  internal static void Diagnostic(string message) { Trace(message); if (logSource != null) logSource.LogInfo(message); }

  static void EnsureDriver(string reason, bool late) {
   if (driver != null && driver.isActiveAndEnabled && (!late || driver.HasTicked || Time.frameCount - driverCreatedFrame < 30)) return;
   try {
    if (driver != null) { driver.enabled = false; UObj.Destroy(driver.gameObject); }
    var root = new GameObject("BoplDraftUI");
    root.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
    UObj.DontDestroyOnLoad(root);
    driverCreatedFrame = Time.frameCount;
    driver = root.AddComponent<DraftUI>();
    Diagnostic("UI object created from " + reason);
   } catch (Exception e) { Error(e); }
  }

  static void SceneLoaded(Scene scene, LoadSceneMode mode) {
   Diagnostic("Scene loaded: " + scene.name + " (" + scene.buildIndex + ", " + mode + ")");
   EnsureDriver("sceneLoaded", true);
  }

  [MethodImpl(MethodImplOptions.NoInlining)] static int PatchProbe() { return 17; }
  public static void ProbePostfix(ref int __result) { __result = 42; }
  bool VerifyDetour() {
   var m = typeof(Plugin).GetMethod("PatchProbe", BindingFlags.Static | BindingFlags.NonPublic);
   harmony.Patch(m, null, new HarmonyMethod(typeof(Plugin), "ProbePostfix"));
   int result = (int)m.Invoke(null, null);
   Diagnostic("Harmony detour self-test: expected 42, actual " + result);
   return result == 42;
  }

  public static void MenuPulse() { if (!menuPulseLogged) { menuPulseLogged = true; Diagnostic("Local character select Update reached"); } EnsureDriver("local menu Update", true); }
  public static void OnlineMenuPulse() { if (!onlineMenuPulseLogged) { onlineMenuPulseLogged = true; Diagnostic("Online character select Update reached"); } EnsureDriver("online menu Update", true); }
  public static void LocalMenu() { Diagnostic("Local character select Awake"); Reset(); DraftNet.ResetAll(); initialSpawnAttempted = false; EnsureDriver("local menu Awake", true); }
  public static void OnlineMenu() { Diagnostic("Online character select Awake"); Reset(); DraftNet.OnEnterOnlineMenu(); initialSpawnAttempted = false; EnsureDriver("online menu Awake", true); }
  public static void OnlineForceStart() { Diagnostic("Online ForceStartGame"); EnsureDriver("online ForceStartGame", true); DraftNet.OnOnlineForceStartGame(); }

  public static bool SocketMessagePrefix(NetIdentity identity, IntPtr data, int size) {
   if (size < DraftProtocol.HeaderSize || size > socketBuf.Length || data == IntPtr.Zero) return true;
   if (Marshal.ReadByte(data, 0) != DraftProtocol.Magic[0] || Marshal.ReadByte(data, 1) != DraftProtocol.Magic[1] ||
    Marshal.ReadByte(data, 2) != DraftProtocol.Magic[2] || Marshal.ReadByte(data, 3) != DraftProtocol.Magic[3]) return true;
   if (!identity.SteamId.IsValid || SteamManager.instance == null) return false;
   if (!new Friend(identity.SteamId).IsIn(SteamManager.instance.currentLobby.Id)) return false;
   Marshal.Copy(data, socketBuf, 0, size);
   DraftNet.OnSocketMessage(identity.SteamId, socketBuf, size);
   return false;
  }

  public static void LevelInit(GameSessionHandler __instance) {
   if (__instance != null && __instance.teamColors != null) CachedTeamColors = __instance.teamColors;
   currentRoundSuddenDeathTime = (Fix)45L;
   if (__instance != null && TimeBeforeSuddenDeathField != null) {
    try {
     Fix sd = (Fix)TimeBeforeSuddenDeathField.GetValue(__instance);
     if (sd > (Fix)4L) currentRoundSuddenDeathTime = sd;
    } catch { }
   }
   EnsureDriver("level Init", true);
  }

  private void Awake() {
   Self = this; logSource = Logger;
   diagnosticPath = Path.Combine(Paths.BepInExRootPath, "BoplDraft-Diagnostics.log");
   try { File.WriteAllText(diagnosticPath, "Bopl Draft " + Version + " startup trace" + Environment.NewLine); } catch { }
   Enabled = Config.Bind("Draft", "Enabled", true, "Enable draft mode for local and private online matches.");
   Goal = Config.Bind("Draft", "WinningScore", 10, "First team to this many points (1 to 30 in UI).");
   Seed = Config.Bind("Debug", "Seed", 0, "0 chooses a new seed; set nonzero to reproduce drafts.");
   DraftConfig.InitPaths(Paths.ConfigPath);
   DraftConfig.LoadOrGenerateConfigFile();

   try {
    SceneManager.sceneLoaded += SceneLoaded;
    EnsureDriver("plugin Awake", false);
    startSpawn = AccessTools.Method(typeof(GameSessionHandler), "StartSpawnPlayersRoutine");
    harmony = new Harmony(Id);
    if (!VerifyDetour()) throw new InvalidOperationException("Harmony detour self-test failed.");

    // Core flow & online transport hooks
    Patch(typeof(CharacterSelectHandler), "Awake", null, "LocalMenu");
    Patch(typeof(CharacterSelectHandler), "Update", null, "MenuPulse");
    Patch(typeof(CharacterSelectHandler_online), "Awake", null, "OnlineMenu");
    Patch(typeof(CharacterSelectHandler_online), "Update", null, "OnlineMenuPulse");
    Patch(typeof(CharacterSelectHandler_online), "ForceStartGame", null, "OnlineForceStart");
    Patch(typeof(SteamSocket), "OnMessage", "SocketMessagePrefix", null);
    Patch(typeof(GameSessionHandler), "Init", "LevelInit", null);
    Patch(typeof(CharacterSelectHandler), "TryStartGame_inner", "LocalStartPrefix", "LocalStartPostfix");
    Patch(typeof(GameSession), "Init", null, "SessionInit");
    Patch(typeof(GameSessionHandler), "StartSpawnPlayersRoutine", "BeforeSpawn", null);
    Patch(typeof(GameSessionHandler), "SpawnPlayers", null, "AfterSpawn");
    Patch(typeof(GameSessionHandler), "WinGame", null, "Won");
    Patch(typeof(GameSessionHandler), "DeclareGameUndecided", null, "Drawn");
    Patch(typeof(GameSessionHandler), "ActivateWinnerTriangle", null, "ResultsReady");
    Patch(typeof(HandleAbilitySelectUI), "OnPlayerDied", "GuardDeathSelector", null);
    Patch(typeof(HandleAbilitySelectUI), "OnPlayerWon", "GuardWinnerSelector", null);
    var tick = AccessTools.Method(typeof(Updater), "TickSimulation");
    if (tick == null) throw new MissingMethodException("Updater", "TickSimulation");
    harmony.Patch(tick, new HarmonyMethod(typeof(Plugin), "TickPrefix"), null, null, new HarmonyMethod(typeof(Plugin), "TickFinalizer"), null);
    Patch(typeof(Host), "SaveReplay", "GuardReplay", null);
    Patch(typeof(Host), "RecordReplayFrame", "GuardReplay", null);
    Patch(typeof(GameSessionHandler), "LeaveGame", "Leaving", null);
    Patch(typeof(GameSessionHandler), "InstantlyLoadAbilitySelectScene", "Leaving", null);
    Patch(typeof(GameSessionHandler), "LoadNextLevelScene", "GuardTransition", null);
    Patch(typeof(GameSessionHandler), "LoadAbilitySelectScene", "GuardTransition", null);
    Patch(typeof(Updater), "Update", "FreezeSimulation", null);
    Patch(typeof(CharacterStatsList), "OfflineUpdate", "GuardNativeStats", null);
    Patch(typeof(CharacterStatsList), "OnlineUpdate", "GuardNativeStats", null);
    Patch(typeof(CharacterStatsList), "OnClick_NextLevel", "GuardNativeStats", null);
    Patch(typeof(CharacterStatsList), "OnClick_AbilitySelect", "GuardNativeStats", null);
    Patch(typeof(CharacterStatsList), "OnNextLevelWasSuggested", "GuardNativeStats", null);
    Patch(typeof(CharacterStatsList), "SuggestBacktoAbilitySelect", "GuardNativeStats", null);
    Patch(typeof(AbilitySpawner), "UpdateSim", "AllowMidRoundPickupsPrefix", null);
    Patch(typeof(AbilitySpawner), "Spawn", "AllowMidRoundPickupsPrefix", null);
    Patch(typeof(DynamicAbilityPickup), "OnCollide", "AllowMidRoundPickupsPrefix", null);
    Patch(typeof(SlimeController), "DropAbilities", "BlockPickups", null);

    // Modular new perk runtime patches (all old v0.2.0 perks removed!)
    GeneralPerks.InstallPatches(harmony);
    NegativePerks.InstallPatches(harmony);
    WeaponPerks_Mobility.InstallPatches(harmony);
    WeaponPerks_Projectiles.InstallPatches(harmony);
    WeaponPerks_RaysAndBeams.InstallPatches(harmony);
    WeaponPerks_ArenaAndSpells.InstallPatches(harmony);

    hooksReady = true;
    Status = "Ready / " + Catalog.Perks.Count + " perks loaded";
    Diagnostic("Bopl Draft " + Version + " initialized with " + Catalog.Perks.Count + " perks.");
   } catch (Exception e) {
    hooksReady = false;
    if (harmony != null) harmony.UnpatchSelf();
    Status = "Initialization failed: " + e.Message;
    Error(e);
   }
  }

  void Patch(Type type, string method, string prefix, string postfix) {
   var m = AccessTools.Method(type, method);
   if (m == null) throw new MissingMethodException(type.Name, method);
   harmony.Patch(m, prefix == null ? null : new HarmonyMethod(typeof(Plugin), prefix), postfix == null ? null : new HarmonyMethod(typeof(Plugin), postfix));
  }

  internal static void Log(string message) { Diagnostic(message); }
  internal static void Error(Exception e) { Trace("ERROR " + e); if (logSource != null) logSource.LogError(e); Status = e.Message; }
  public static void LocalStartPrefix() { }
  public static void LocalStartPostfix() { }
  public static void SessionInit() { Reset(); initialSpawnAttempted = false; armed = hooksReady && (Enabled.Value || SandboxMode) && !GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay; }
  public static void Leaving() { Reset(); DraftNet.ResetAll(); initialSpawnAttempted = false; }

  internal static void Reset() {
   Match = null; armed = false; transitioning = false; delayedSpawn = null;
   State = DraftPhase.Idle; pendingWinner = null; replayWarning = false; ErrorTrace.Clear();
   Turn = null; Cards.Clear(); Queue.Clear(); Replacement = null; Native.Clear();
   HoveredCardIndex = -1; PickedCardIndex = -1; RevealWasInitial = false;
   ResetRoundState();
   DraftNet.ResetMatch();
  }

  internal static void ResetRoundState() {
   PerkRuntime.ResetRound();
   GeneralPerks.ResetPhysicsCache();
   WeaponPerks_Mobility.ResetCaches();
   WeaponPerks_Projectiles.ResetCaches();
   WeaponPerks_RaysAndBeams.ResetCaches();
   WeaponPerks_ArenaAndSpells.ResetCaches();
  }

  public static bool GuardTransition() { return !Active || transitioning; }
  public static bool GuardNativeStats() { return !Active; }
  public static bool GuardReplay() { return !Active; }
  public static bool GuardDeathSelector(int __0) { return !Active; }
  public static bool GuardWinnerSelector(int __0) { return !Active; }
  public static bool FreezeSimulation() {
   if (!updaterPulseLogged) { updaterPulseLogged = true; Diagnostic("Updater.Update reached"); }
   return !(Active && delayedSpawn != null && (State == DraftPhase.Initial || State == DraftPhase.Reveal || State == DraftPhase.Ready));
  }
  public static bool BlockPickups() { return !Active; }
  // In the first 5 rounds (Rounds 1-5, i.e. Match.Rounds < 5), enable random weapon pickups once half the round (half of TimeBeforeSuddenDeath) has passed!
  public static bool AllowMidRoundPickupsPrefix() {
   if (!Active) return true;
   if (SandboxMode || Match == null || State != DraftPhase.Fighting) return false;
   if (Match.Rounds >= 5) return false;
   Fix halfTime = currentRoundSuddenDeathTime * (Fix)0.5;
   return Updater.SimTimeSinceLevelLoaded >= halfTime;
  }
  static List<Player> Players() { return PlayerHandler.Get().PlayerList(); }
  internal static void LoadCatalogInternal() { LoadCatalog(); }

  internal static List<WeaponDef> BuildWeaponDefs() {
   var defs = Native.Select(x => new WeaponDef(x.Key, x.Key, x.Value.isOffensiveAbility && StarterAttacks.Contains(x.Key))).OrderBy(w => w.Id, StringComparer.Ordinal).ToList();
   if (!defs.Any(x => x.Offensive)) throw new InvalidOperationException("Native list has no offensive entries");
   return defs;
  }

  static void LoadCatalog() {
   var list = SteamManager.instance.abilityIcons;
   if (list == null || list.sprites == null) throw new InvalidOperationException("Vanilla ability list missing");
   Native.Clear();
   foreach (var n in Names) {
    var entries = list.sprites.Where(e => String.Equals(e.name, n, StringComparison.OrdinalIgnoreCase) && e.associatedGameObject != null && e.associatedGameObject.GetComponent<RandomAbility>() == null).ToList();
    if (entries.Count == 1) Native.Add(n, entries[0]);
   }
   if (Native.Count != Names.Length) throw new InvalidOperationException("Expected 29 vanilla ability entries; found " + Native.Count);
   PerkRuntime.CachePrefabs();
  }

  public static bool BeforeSpawn(GameSessionHandler __instance) {
   if (!hooksReady || GameLobby.isPlayingAReplay) return true;
   if (__instance != null && __instance.teamColors != null) CachedTeamColors = __instance.teamColors;
   if (GameLobby.isOnlineGame) {
    if (Match != null) { HideNativeWinScreen(); ResetRoundState(); ApplyLoadouts(); return true; }
    return true;
   }
   if (!Enabled.Value && !SandboxMode) return true;
   if (Match != null) { HideNativeWinScreen(); ResetRoundState(); ApplyLoadouts(); return true; }
   if (initialSpawnAttempted) return true;
   if (!armed && !GameSession.IsInitialized()) return true;
   initialSpawnAttempted = true;
   if (!armed) armed = true;
   if (driver == null || !driver.HasRendered || !driver.HasTicked) { Reset(); return true; }
   try {
    DraftConfig.LoadOrGenerateConfigFile();
    LoadCatalog();
    var players = Players();
    if (SandboxMode) {
     if (players.Count < 1 || players.Count > 4) { Reset(); return true; }
     var defs = BuildWeaponDefs();
     int seed = Seed.Value == 0 ? Environment.TickCount : Seed.Value;
     Match = new Engine(defs, Catalog.Perks, seed, 999);
     Match.AllowClientSidedCurses = (players.Count <= 1);
     foreach (var p in players.OrderBy(x => x.Id)) {
      var b = Match.Add(p.Id, p.Team);
      SeedSandboxWeaponsFromPlayer(b, p);
     }
     State = DraftPhase.Fighting;
     RoundMessage = "Sandbox Mode (Press F9 or TAB to edit build)";
     ResetRoundState();
     ApplyLoadouts();
     Log("Sandbox mode started with " + players.Count + " player(s).");
     return true;
    }
    if (players.Count < 2 || players.Count > 4 || players.Select(p => p.Team).Distinct().Count() < 2) { Reset(); return true; }
    var draftDefs = BuildWeaponDefs();
    int draftSeed = Seed.Value == 0 ? Environment.TickCount : Seed.Value;
    Match = new Engine(draftDefs, Catalog.Perks, draftSeed, Math.Max(1, Math.Min(30, Goal.Value)));
    // Local PvP shares one screen -> disable client-sided visual curses!
    Match.AllowClientSidedCurses = false;
    foreach (var p in players.OrderBy(x => x.Id)) {
     var b = Match.Add(p.Id, p.Team);
     b.SteamId = p.steamId.Value;
    }
    delayedSpawn = __instance;
    if (PendingSaveLoad) {
     PendingSaveLoad = false;
     var saved = MatchSaveManager.LoadLatestSave();
     if (saved != null && Match.ApplySaveData(saved)) {
      SyncUnityPlayerStatsFromMatch();
      ApplyLoadouts();
      State = DraftPhase.Ready;
      RoundMessage = "Loaded saved match (Round " + Match.Rounds + ")";
      Log("Loaded saved match on start: Round=" + Match.Rounds + ", Goal=" + Match.Goal + ", Builds=" + saved.Builds.Count + ", Path=" + DraftConfig.LatestSavePath);
      return false;
     } else {
      Log("PendingSaveLoad failed: saved=" + (saved != null) + ", Path=" + DraftConfig.LatestSavePath);
     }
    }
    State = DraftPhase.Initial;
    RoundMessage = "Choose a starting ability";
    StartQueue(Match.Builds.Keys);
    Log("Initial draft ready. Seed " + draftSeed + "; goal " + Match.Goal);
    return false;
   } catch (Exception e) { Error(e); Reset(); return true; }
  }

  internal static void SeedSandboxWeaponsFromPlayer(Build b, Player p) {
   if (b == null || p == null) return;
   if (p.Abilities != null) {
    for (int i = 0; i < p.Abilities.Count && b.Weapons.Count < 3; i++) {
     var ab = p.Abilities[i];
     if (ab == null) continue;
     foreach (var kv in Native) {
      if (kv.Value.associatedGameObject == ab && !b.Equipped(kv.Key)) {
       b.Weapons.Add(kv.Key);
       break;
      }
     }
    }
   }
   string[] fallback = { "Dash", "Bow", "Grenade" };
   for (int i = 0; i < fallback.Length && b.Weapons.Count < 3; i++) {
    if (Native.ContainsKey(fallback[i]) && !b.Equipped(fallback[i])) b.Weapons.Add(fallback[i]);
   }
  }

  internal static void StartQueueInternal(IEnumerable<int> ids) { StartQueue(ids); }
  internal static void AdvanceInternal() { Advance(); }

  static void StartQueue(IEnumerable<int> ids) {
   Queue.Clear();
   foreach (int id in ids.OrderBy(x => x)) Queue.Enqueue(id);
   Advance();
  }

  internal static void BeginRevealInternal(sbyte pickedCardIndex) {
   RevealWasInitial = (State == DraftPhase.Initial);
   PickedCardIndex = pickedCardIndex;
   HoveredCardIndex = pickedCardIndex;
   State = DraftPhase.Reveal;
   RevealStartedAt = Time.realtimeSinceStartup;
   RevealEndsAt = RevealStartedAt + DraftConfig.Settings.PickRevealSeconds;
  }

  internal static void FinishRevealInternal() {
   int pickedIdx = PickedCardIndex;
   PickedCardIndex = -1;
   HoveredCardIndex = -1;
   State = RevealWasInitial ? DraftPhase.Initial : DraftPhase.Draft;
   if (!RevealWasInitial && Turn != null && PicksRemaining > 1) {
    PicksRemaining--;
    if (pickedIdx >= 0 && pickedIdx < Cards.Count) Cards.RemoveAt(pickedIdx);
    // Prune any remaining card that became ineligible after the first pick (e.g., mutually exclusive partner, duplicate weapon, 0 weapon slots)
    for (int i = Cards.Count - 1; i >= 0; i--) {
     var c = Cards[i];
     if (c.Kind == Kind.Perk) {
      var pd = Catalog.Perk(c.Id);
      if (pd == null || !Turn.Eligible(pd)) Cards.RemoveAt(i);
     } else {
      if (Turn.MaxWeaponSlots <= 0 || Turn.Equipped(c.Id)) Cards.RemoveAt(i);
     }
    }
    if (Cards.Count > 0) {
     Replacement = null;
     return;
    }
   }
   Advance();
  }

  static void Advance() {
   Replacement = null; Cards = new List<Card>(); Turn = null;
   HoveredCardIndex = -1; PickedCardIndex = -1;
   PicksRemaining = 1; PicksTotalForTurn = 1;
   if (Queue.Count > 0) {
    Turn = Match.Builds[Queue.Dequeue()];
    bool isInit = State == DraftPhase.Initial;
    PicksTotalForTurn = isInit ? (byte)1 : (byte)Math.Min(10, 1 + Turn.ExtraPicksPerDraft());
    PicksRemaining = PicksTotalForTurn;
    Cards = Match.Offer(Turn, isInit);
    if (Cards.Count == 0) { Advance(); }
    return;
   }
   if (State == DraftPhase.Initial) {
    State = DraftPhase.Ready;
    RoundMessage = "All starting weapons selected";
    return;
   }
   if (State == DraftPhase.Draft) {
    State = DraftPhase.Ready;
    if (!SandboxMode && Match != null && Match.Rounds >= 1) MatchSaveManager.SaveRoundSnapshot(Match);
    return;
   }
  }

  internal static void Reroll() {
   if (Online) { DraftNet.RequestReroll(); return; }
   if (Turn == null || Replacement != null || (State != DraftPhase.Initial && State != DraftPhase.Draft) || !Match.Reroll(Turn)) return;
   Cards = Match.Offer(Turn, State == DraftPhase.Initial, Cards);
   HoveredCardIndex = -1;
  }

  internal static void Skip() {
   if (Online) { DraftNet.RequestSkip(); return; }
   if (Turn == null || State != DraftPhase.Draft) return;
   Replacement = null;
   Match.Skip(Turn);
   Advance();
  }

  internal static void Pick(int index) {
   if (Online) { DraftNet.RequestPick(index); return; }
   if (Turn == null || (State != DraftPhase.Initial && State != DraftPhase.Draft) || index < 0 || index >= Cards.Count) return;
   var c = Cards[index];
   if (c.Kind == Kind.Weapon && Turn.Weapons.Count >= Turn.MaxWeaponSlots) {
    if (Turn.MaxWeaponSlots <= 0) return;
    Replacement = c;
    return;
   }
   if (c.Kind == Kind.Perk && String.Equals(c.Id, "neg_echolocation", StringComparison.OrdinalIgnoreCase) && Turn.Weapons.Count > 0) {
    Replacement = c;
    return;
   }
   Commit(c, -1);
  }

  internal static void Commit(Card card, int replace) {
   if (Online) { DraftNet.RequestCommitReplace(card, replace); return; }
   if (Turn == null || !Cards.Contains(card)) return;
   int idx = Cards.IndexOf(card);
   if (!Match.Choose(Turn, card, replace)) return;
   Replacement = null;
   BeginRevealInternal((sbyte)idx);
  }

  internal static void ApplyLoadoutsInternal() { ApplyLoadouts(); }

  static void ApplyLoadouts() {
   foreach (var p in Players()) {
    Build b;
    if (!Match.Builds.TryGetValue(p.Id, out b)) throw new InvalidOperationException("Missing build for player " + p.Id);
    // Supports 0-3 weapons cleanly (Focused Loadout T3 allows 0 weapons!)
    int cap = b.MaxWeaponSlots;
    var entries = b.Weapons.Take(cap).Where(w => Native.ContainsKey(w)).Select(w => Native[w]).ToList();
    p.Abilities = new List<GameObject>(entries.Select(e => e.associatedGameObject));
    p.AbilityIcons = new List<Sprite>(entries.Select(e => e.sprite));
   }
  }

  internal static void RunLoadNextLevelScene() {
   try { transitioning = true; GameSessionHandler.LoadNextLevelScene(); }
   finally { transitioning = false; }
  }

  internal static void SyncUnityPlayerStatsFromMatch() {
   if (Match == null) return;
   var list = PlayerHandler.Get() != null ? PlayerHandler.Get().PlayerList() : null;
   if (list == null) return;
   for (int i = 0; i < list.Count; i++) {
    var p = list[i];
    Build b;
    if (!Match.Builds.TryGetValue(p.Id, out b)) continue;
    p.Kills = b.Kills;
    p.KillsAtStartOfRound = b.Kills;
    p.Deaths = b.Deaths;
    deathsAtRoundStart[p.Id] = b.Deaths;
    if (PlayerGamesWonField != null) PlayerGamesWonField.SetValue(p, Match.Score(b.Team));
   }
  }

  internal static void SyncBuildSteamIdsFromUnityPlayers() {
   if (Match == null) return;
   var list = PlayerHandler.Get() != null ? PlayerHandler.Get().PlayerList() : null;
   if (list == null) return;
   for (int i = 0; i < list.Count; i++) {
    var p = list[i];
    Build b;
    if (p != null && Match.Builds.TryGetValue(p.Id, out b) && b != null && p.steamId.Value != 0UL) {
     b.SteamId = p.steamId.Value;
    }
   }
  }

  internal static void HideNativeWinScreen() {
   try {
    if (WinnerTriangleCanvas.instance != null) WinnerTriangleCanvas.instance.gameObject.SetActive(false);
    var stats = UnityEngine.Object.FindObjectsOfType<CharacterStatsList>();
    for (int i = 0; i < stats.Length; i++) {
     if (stats[i] != null && stats[i].gameObject.activeSelf) stats[i].gameObject.SetActive(false);
    }
    var gsh = UnityEngine.Object.FindObjectOfType<GameSessionHandler>();
    if (gsh != null) {
     var wtF = AccessTools.Field(typeof(GameSessionHandler), "winnerTriangle");
     var wtcF = AccessTools.Field(typeof(GameSessionHandler), "winnerTriangleCanvas");
     var wt = wtF != null ? wtF.GetValue(gsh) as GameObject : null;
     var wtc = wtcF != null ? wtcF.GetValue(gsh) as GameObject : null;
     if (wt != null && wt.activeSelf) wt.SetActive(false);
     if (wtc != null && wtc.activeSelf) wtc.SetActive(false);
    }
   } catch { }
  }

  internal static void SyncMatchStatsFromUnityPlayers() {
   if (Match == null) return;
   var list = PlayerHandler.Get() != null ? PlayerHandler.Get().PlayerList() : null;
   if (list == null) return;
   for (int i = 0; i < list.Count; i++) {
    var p = list[i];
    Build b;
    if (!Match.Builds.TryGetValue(p.Id, out b)) continue;
    if (p.steamId.Value != 0UL) b.SteamId = p.steamId.Value;
    b.Kills = Math.Max(b.Kills, p.Kills);
    b.Deaths = Math.Max(b.Deaths, p.Deaths);
   }
  }

  internal static void RevertRoundPlayerStats() {
   var list = PlayerHandler.Get() != null ? PlayerHandler.Get().PlayerList() : null;
   if (list == null) return;
   for (int i = 0; i < list.Count; i++) {
    var p = list[i];
    p.Kills = p.KillsAtStartOfRound;
    int preDeaths;
    if (deathsAtRoundStart.TryGetValue(p.Id, out preDeaths)) p.Deaths = preDeaths;
    if (Match != null) {
     Build b;
     if (Match.Builds.TryGetValue(p.Id, out b)) {
      b.Kills = p.Kills;
      b.Deaths = p.Deaths;
     }
    }
   }
  }

  internal static void RestartCurrentRound(bool advanceLevel = false) {
   if (!Active || Match == null) return;
   if (Online) {
    if (SandboxMode) DraftNet.HostSandboxApplyAndRestart(advanceLevel);
    else DraftNet.HostRestartCurrentRound();
    return;
   }
   try {
    RevertRoundPlayerStats();
    pendingWinner = null;
    delayedSpawn = null;
    if (WinnerTriangleCanvas.instance != null) WinnerTriangleCanvas.instance.gameObject.SetActive(false);
    if (advanceLevel) GameSession.RandomBagLevel();
    ResetRoundState();
    ApplyLoadouts();
    State = DraftPhase.Fighting;
    RunLoadNextLevelScene();
    Diagnostic("Local round restarted" + (advanceLevel ? " (next arena)" : ""));
   } catch (Exception e) { Error(e); }
  }

  internal static void Continue(bool forceStart = false) {
   if (!Active || (State != DraftPhase.Ready && State != DraftPhase.Complete)) return;
   if (Online) { DraftNet.RequestReadyContinue(forceStart); return; }
   try {
    if (State == DraftPhase.Complete) { transitioning = true; GameSessionHandler.LoadAbilitySelectScene(); Reset(); return; }
    SyncBuildSteamIdsFromUnityPlayers();
    if (!SandboxMode && Match.Rounds >= 1) MatchSaveManager.SaveRoundSnapshot(Match);
    HideNativeWinScreen();
    ApplyLoadouts();
    State = DraftPhase.Fighting;
    if (delayedSpawn != null) { var h = delayedSpawn; delayedSpawn = null; startSpawn.Invoke(h, null); }
    else { transitioning = true; GameSessionHandler.LoadNextLevelScene(); }
   } catch (Exception e) { Error(e); State = DraftPhase.Ready; }
   finally { transitioning = false; }
  }

  public static void Won(int __0) {
   if (Active && Match != null && State == DraftPhase.Fighting) QueueResult(__0);
  }

  public static void Drawn() {
   if (Active && Match != null && State == DraftPhase.Fighting) {
    foreach (var p in Players()) {
     var f = AccessTools.Field(typeof(Player), "<GamesWon>k__BackingField");
     if (f != null) f.SetValue(p, Match.Score(p.Team));
     p.WonThisRound = false;
    }
    QueueResult(null);
   }
  }

  static void QueueResult(int? winner) { pendingWinner = winner; State = DraftPhase.Settling; }

  public static void ResultsReady() {
   if (!Active || Match == null || State != DraftPhase.Settling) return;
   try {
    EnsureDriver("native results", true);
    if (driver == null || !driver.HasTicked || !driver.HasRendered) { Reset(); initialSpawnAttempted = true; return; }
    var winner = pendingWinner; pendingWinner = null;
    if (SandboxMode && !Online) {
     RestartCurrentRound(false);
     return;
    }
    if (Online) { DraftNet.OnLocalResultsReady(winner); return; }
    HideNativeWinScreen();
    FinishRound(winner);
   } catch (Exception e) { Error(e); Reset(); initialSpawnAttempted = true; }
  }

  internal static void FinishRoundInternal(int? winner) { FinishRound(winner); }

  static void FinishRound(int? winner) {
   SyncMatchStatsFromUnityPlayers();
   if (roundStartedAt > 0.01f) {
    Match.RecordRoundDuration(Time.realtimeSinceStartup - roundStartedAt);
    roundStartedAt = 0f;
   }
   Match.EndRound(winner);
   SyncUnityPlayerStatsFromMatch();
   if (!SandboxMode && Match.Rounds >= 1) MatchSaveManager.SaveRoundSnapshot(Match);
   RoundMessage = winner.HasValue ? ("Team " + (winner.Value + 1) + " wins round " + Match.Rounds) : ("Round " + Match.Rounds + " / draw");
   if (Match.Finished) { State = DraftPhase.Complete; return; }
   State = DraftPhase.Draft;
   StartQueue(winner.HasValue ? Match.Builds.Values.Where(b => b.Team != winner.Value).Select(b => b.Id) : new int[0]);
  }

  public static void AfterSpawn() {
   if (!Active || Match == null) return;
   HideNativeWinScreen();
   roundStartedAt = Time.realtimeSinceStartup;
   PerkRuntime.EnsureTicker();
   try {
    deathsAtRoundStart.Clear();
    foreach (var p in Players()) {
     deathsAtRoundStart[p.Id] = p.Deaths;
     Build b;
     if (!Match.Builds.TryGetValue(p.Id, out b)) continue;
     for (int i = 0; i < p.CurrentAbilities.Count && i < b.Weapons.Count; i++) {
      var go = p.CurrentAbilities[i];
      if (go != null) {
       PerkRuntime.RegisterAbilityBinding(go, p.Id, b.Weapons[i]);
       GeneralPerks.ApplyStaticAbilityPerks(go, p.Id, b.Weapons[i]);
      }
     }
    }
   } catch (Exception e) { Error(e); }
  }

  public static void TickPrefix(out bool __state) {
   __state = Host.recordReplay;
   if (Active && __state) {
    Host.recordReplay = false;
    if (!replayWarning) { replayWarning = true; Diagnostic("Vanilla replay recording suspended for draft simulation ticks"); }
   }
  }

  public static Exception TickFinalizer(Exception __exception, bool __state) {
   if (Host.recordReplay != __state) Host.recordReplay = __state;
   if (__exception != null && Active) {
    string key = __exception.GetType().FullName + " " + __exception.Message;
    if (ErrorTrace.Add(key)) Error(__exception);
   }
   return __exception;
  }
 }
}
