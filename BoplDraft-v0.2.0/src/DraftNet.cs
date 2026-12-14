using System;
using System.Collections.Generic;
using System.Linq;
using Steamworks;
using Steamworks.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoplDraft {
 internal sealed class PeerHello {
  public ulong SteamId;
  public string Name;
  public byte ProtocolVersion;
  public string ModVersion;
  public bool Enabled;
  public int Goal;
  public bool SandboxMode;
  public float LastSeen;
 }

 internal static class DraftNet {
  internal static readonly Dictionary<ulong, PeerHello> Peers = new Dictionary<ulong, PeerHello>();
  internal static int CurrentMatchId;
  internal static int CurrentStateSeq;
  internal static byte ReadyMask;
  internal static int LocalPlayerId;
  internal static DraftSnapshot PendingMatchInit;
  static byte[] pendingConfigSync;
  static float pendingMatchInitTime;
  static ulong hostSteamIdAtStart;
  static readonly HashSet<int> RoundReachedPlayers = new HashSet<int>();
  static int? pendingOnlineWinner;
  static float settlingWaitStart;
  static float syncWaitStart;
  static float lastSyncRequest;
  static float lastHelloSent;
  static int lastLobbyPeerCount = -1;
  static bool lastHelloEnabled;
  static int lastHelloGoal = -1;
  static bool lastHelloSandbox;
  static ulong lastLobbyId;
  static sbyte lastSentHover = -2;
  static float lastHoverSendTime;
  internal static readonly Dictionary<int, BuildSnapshot> StagedSandboxBuilds = new Dictionary<int, BuildSnapshot>();
  internal static bool StagedSandboxNoCooldowns;
  internal static int PendingSandboxBuildCount { get { return StagedSandboxBuilds.Count; } }
  internal static bool HasPendingSandboxChanges {
   get { return StagedSandboxBuilds.Count > 0 || StagedSandboxNoCooldowns != Plugin.SandboxNoCooldowns; }
  }

  internal static bool IsOnlineSession { get { return GameLobby.isOnlineGame && !GameLobby.isPlayingAReplay; } }
  internal static bool IsSteamReady { get { return SteamManager.instance != null && SteamClient.IsValid; } }
  internal static bool IsHost { get { return IsSteamReady && SteamManager.LocalPlayerIsLobbyOwner; } }
  internal static ulong LocalSteamId { get { return SteamClient.IsValid ? (ulong)SteamClient.SteamId : 0UL; } }
  internal static ulong HostSteamId { get { return IsSteamReady ? (ulong)SteamManager.instance.currentLobby.Owner.Id : 0UL; } }
  internal static bool CanLocalAct { get { return !Plugin.Online || (Plugin.Turn != null && Plugin.Turn.Id == LocalPlayerId); } }

  internal static bool HostDraftEnabled {
   get {
    if (!IsOnlineSession || !IsSteamReady) return Plugin.Enabled != null && Plugin.Enabled.Value;
    if (IsHost) return Plugin.Enabled != null && Plugin.Enabled.Value;
    PeerHello h; return Peers.TryGetValue(HostSteamId, out h) && h.ProtocolVersion == DraftProtocol.Version && h.Enabled;
   }
  }
  internal static bool HostSandboxMode {
   get {
    if (!IsOnlineSession || !IsSteamReady) return Plugin.SandboxMode;
    if (IsHost) return Plugin.SandboxMode;
    PeerHello h; return Peers.TryGetValue(HostSteamId, out h) && h.ProtocolVersion == DraftProtocol.Version && h.SandboxMode;
   }
  }
  internal static int HostDraftGoal {
   get {
    if (!IsOnlineSession || !IsSteamReady || IsHost) return Plugin.Goal != null ? Mathf.Clamp(Plugin.Goal.Value, 1, 30) : 10;
    PeerHello h; if (Peers.TryGetValue(HostSteamId, out h) && h.ProtocolVersion == DraftProtocol.Version) return Mathf.Clamp(h.Goal, 1, 30);
    return Plugin.Goal != null ? Mathf.Clamp(Plugin.Goal.Value, 1, 30) : 10;
   }
  }

  internal static void ResetMatch() {
   CurrentMatchId = 0; CurrentStateSeq = 0; ReadyMask = 0; LocalPlayerId = 0; hostSteamIdAtStart = 0UL;
   RoundReachedPlayers.Clear(); pendingOnlineWinner = null; settlingWaitStart = 0f; syncWaitStart = 0f; lastSyncRequest = 0f;
   lastSentHover = -2; lastHoverSendTime = 0f;
   StagedSandboxBuilds.Clear();
   StagedSandboxNoCooldowns = Plugin.SandboxNoCooldowns;
  }

  internal static void ResetAll() {
   ResetMatch(); PendingMatchInit = null; pendingConfigSync = null; pendingMatchInitTime = 0f;
  }

  internal static void OnEnterOnlineMenu() {
   ResetMatch();
   if (PendingMatchInit != null && Time.realtimeSinceStartup - pendingMatchInitTime > 5f) PendingMatchInit = null;
   lastHelloSent = 0f;
   SendHelloToAll();
  }

  internal static void NotifyConfigChanged() {
   if (IsOnlineSession && GameSession.inMenus) SendHelloToAll();
  }

  internal static bool AllConnectedPeersCompatible(bool allowSolo = false) {
   if (!IsSteamReady) return false;
   var conns = SteamManager.instance.connectedPlayers;
   if (conns == null || conns.Count == 0) return allowSolo;
   for (int i = 0; i < conns.Count; i++) {
    var c = conns[i];
    if (c == null || !c.Connected) return false;
    PeerHello info;
    if (!Peers.TryGetValue((ulong)c.id, out info)) return false;
    if (info.ProtocolVersion != DraftProtocol.Version) return false;
   }
   return true;
  }

  internal static bool OnlineDraftReadyForLobby() {
   if (!IsOnlineSession || !IsSteamReady) return false;
   if (HostSandboxMode) return AllConnectedPeersCompatible(true);
   return HostDraftEnabled && AllConnectedPeersCompatible(false);
  }

  internal static int ModdedCountInLobby() {
   if (!IsSteamReady) return 1;
   int count = 1;
   var conns = SteamManager.instance.connectedPlayers;
   if (conns != null) {
    for (int i = 0; i < conns.Count; i++) {
     PeerHello info;
     if (conns[i] != null && Peers.TryGetValue((ulong)conns[i].id, out info) && info.ProtocolVersion == DraftProtocol.Version) count++;
    }
   }
   return count;
  }

  internal static int TotalLobbyCount() {
   if (!IsSteamReady || SteamManager.instance.connectedPlayers == null) return 1;
   return 1 + SteamManager.instance.connectedPlayers.Count;
  }

  internal static List<string> MissingModNames() {
   var missing = new List<string>();
   if (!IsSteamReady || SteamManager.instance.connectedPlayers == null) return missing;
   var conns = SteamManager.instance.connectedPlayers;
   for (int i = 0; i < conns.Count; i++) {
    var c = conns[i]; if (c == null) continue;
    PeerHello info;
    if (!Peers.TryGetValue((ulong)c.id, out info) || info.ProtocolVersion != DraftProtocol.Version) {
     missing.Add(String.IsNullOrEmpty(c.steamName) ? c.id.ToString() : c.steamName);
    }
   }
   return missing;
  }

  internal static string PlayerLabel(int playerId) {
   string teamTag = "";
   if (Plugin.Match != null) {
    Build b;
    if (Plugin.Match.Builds.TryGetValue(playerId, out b)) {
     // Show team badge whenever any team has > 1 member or > 2 players
     if (HasMultiPlayerTeams()) teamTag = " [T" + (b.Team + 1) + "]";
    }
   }
   if (!Plugin.Online) return "PLAYER " + playerId + teamTag;
   var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(playerId) : null;
   if (p == null) return "P" + playerId + teamTag;
   if (p.IsLocalPlayer) {
    string me = SteamClient.IsValid ? SteamClient.Name : "YOU";
    return TrimName(me) + " (P" + playerId + ")" + teamTag;
   }
   if (IsSteamReady && SteamManager.instance.connectedPlayers != null) {
    for (int i = 0; i < SteamManager.instance.connectedPlayers.Count; i++) {
     var c = SteamManager.instance.connectedPlayers[i];
     if (c != null && (ulong)c.id == (ulong)p.steamId && !String.IsNullOrEmpty(c.steamName)) {
      return TrimName(c.steamName) + " (P" + playerId + ")" + teamTag;
     }
    }
   }
   PeerHello h;
   if (Peers.TryGetValue((ulong)p.steamId, out h) && !String.IsNullOrEmpty(h.Name)) return TrimName(h.Name) + " (P" + playerId + ")" + teamTag;
   return "PLAYER " + playerId + teamTag;
  }

  internal static bool HasMultiPlayerTeams() {
   if (Plugin.Match == null) return false;
   var counts = new Dictionary<int, int>();
   foreach (var b in Plugin.Match.Builds.Values) {
    int c;
    counts.TryGetValue(b.Team, out c);
    counts[b.Team] = c + 1;
    if (c + 1 > 1) return true;
   }
   return false;
  }

  static string TrimName(string s) {
   if (String.IsNullOrEmpty(s)) return "PLAYER";
   return s.Length > 14 ? s.Substring(0, 13) + "…" : s;
  }

  internal static bool IsPlayerReady(int playerId) {
   return playerId >= 1 && playerId <= 4 && (ReadyMask & (1 << playerId)) != 0;
  }

  internal static int ReadyCount() {
   if (Plugin.Match == null) return 0;
   int c = 0;
   foreach (var id in Plugin.Match.Builds.Keys) if (IsPlayerReady(id)) c++;
   return c;
  }

  internal static int ActivePlayerCount() {
   return Plugin.Match == null ? 0 : Plugin.Match.Builds.Count;
  }

  static void SendRaw(SteamConnection conn, byte[] framed) {
   if (conn == null || !conn.Connected) return;
   try { conn.Connection.SendMessage(framed, SendType.Reliable); }
   catch (Exception e) { Plugin.Diagnostic("DraftNet send failed to " + conn.steamName + ": " + e.Message); }
  }

  static void SendToSteamId(ulong steamId, DraftMsgType type, byte[] payload) {
   if (!IsSteamReady || SteamManager.instance.connectedPlayers == null) return;
   byte[] framed = DraftProtocol.Frame(type, payload);
   var conns = SteamManager.instance.connectedPlayers;
   for (int i = 0; i < conns.Count; i++) {
    if (conns[i] != null && (ulong)conns[i].id == steamId) { SendRaw(conns[i], framed); return; }
   }
  }

  static void SendToHost(DraftMsgType type, byte[] payload) {
   SendToSteamId(HostSteamId, type, payload);
  }

  static void Broadcast(DraftMsgType type, byte[] payload) {
   if (!IsSteamReady || SteamManager.instance.connectedPlayers == null) return;
   byte[] framed = DraftProtocol.Frame(type, payload);
   var conns = SteamManager.instance.connectedPlayers;
   for (int i = 0; i < conns.Count; i++) SendRaw(conns[i], framed);
  }

  static void SendHelloToAll() {
   if (!IsSteamReady || SteamManager.instance.connectedPlayers == null) return;
   var pkt = new HelloPacket {
    ProtocolVersion = DraftProtocol.Version,
    ModVersion = Plugin.Version,
    Enabled = Plugin.Enabled != null && Plugin.Enabled.Value,
    Goal = Plugin.Goal != null ? Mathf.Clamp(Plugin.Goal.Value, 1, 30) : 10,
    SandboxMode = Plugin.SandboxMode
   };
   Broadcast(DraftMsgType.Hello, DraftProtocol.EncodeHello(pkt));
   lastHelloSent = Time.realtimeSinceStartup;
   lastHelloEnabled = pkt.Enabled;
   lastHelloGoal = pkt.Goal;
   lastHelloSandbox = pkt.SandboxMode;
   lastLobbyPeerCount = SteamManager.instance.connectedPlayers.Count;
  }

  static void SendHelloToPeer(ulong steamId) {
   if (!IsSteamReady) return;
   var pkt = new HelloPacket {
    ProtocolVersion = DraftProtocol.Version,
    ModVersion = Plugin.Version,
    Enabled = Plugin.Enabled != null && Plugin.Enabled.Value,
    Goal = Plugin.Goal != null ? Mathf.Clamp(Plugin.Goal.Value, 1, 30) : 10,
    SandboxMode = Plugin.SandboxMode
   };
   SendToSteamId(steamId, DraftMsgType.Hello, DraftProtocol.EncodeHello(pkt));
  }

  static int FindPlayerIdBySteamId(ulong steamId) {
   var list = PlayerHandler.Get() != null ? PlayerHandler.Get().PlayerList() : null;
   if (list == null) return 0;
   for (int i = 0; i < list.Count; i++) if ((ulong)list[i].steamId == steamId) return list[i].Id;
   return 0;
  }

  static bool IsPlayerConnected(Player p) {
   if (p == null) return false;
   if (p.IsLocalPlayer) return true;
   if (!IsSteamReady || SteamManager.instance.connectedPlayers == null) return false;
   var conns = SteamManager.instance.connectedPlayers;
   for (int i = 0; i < conns.Count; i++) if (conns[i] != null && (ulong)conns[i].id == (ulong)p.steamId) return true;
   return false;
  }

  internal static void SendHoverIfChanged(sbyte hoveredIndex) {
   if (!Plugin.Online || Plugin.Match == null || Plugin.Turn == null || Plugin.Turn.Id != LocalPlayerId) return;
   if (Plugin.State != DraftPhase.Initial && Plugin.State != DraftPhase.Draft) return;
   float now = Time.realtimeSinceStartup;
   if (hoveredIndex == lastSentHover && now - lastHoverSendTime < 0.5f) return;
   if (now - lastHoverSendTime < 0.05f && hoveredIndex == lastSentHover) return;
   lastSentHover = hoveredIndex;
   lastHoverSendTime = now;
   Plugin.HoveredCardIndex = hoveredIndex;
   var pkt = new HoverPacket { MatchId = CurrentMatchId, StateSeq = CurrentStateSeq, HoveredIndex = hoveredIndex };
   byte[] payload = DraftProtocol.EncodeHover(pkt);
   if (IsHost) Broadcast(DraftMsgType.HoverUpdate, payload);
   else SendToHost(DraftMsgType.HoverUpdate, payload);
  }

  internal static void Tick() {
   if (Plugin.Active && Plugin.State == DraftPhase.Reveal) {
    if (!Plugin.Online || IsHost) {
     if (Time.realtimeSinceStartup >= Plugin.RevealEndsAt) {
      Plugin.FinishRevealInternal();
      if (Plugin.Online && IsHost) BroadcastCurrentState();
     }
    }
   }
   if (!IsOnlineSession || !IsSteamReady) return;
   ulong curLobby = (ulong)SteamManager.instance.currentLobby.Id;
   if (curLobby != lastLobbyId) { lastLobbyId = curLobby; Peers.Clear(); lastLobbyPeerCount = -1; }
   if (GameSession.inMenus) {
    TickLobby();
    return;
   }
   if (Plugin.Active) TickActiveMatch();
  }

  static void TickLobby() {
   var conns = SteamManager.instance.connectedPlayers;
   if (conns == null) return;
   var activeIds = new HashSet<ulong>();
   for (int i = 0; i < conns.Count; i++) if (conns[i] != null) activeIds.Add((ulong)conns[i].id);
   var stale = Peers.Keys.Where(k => !activeIds.Contains(k)).ToList();
   for (int i = 0; i < stale.Count; i++) Peers.Remove(stale[i]);
   bool enabledNow = Plugin.Enabled != null && Plugin.Enabled.Value;
   int goalNow = Plugin.Goal != null ? Mathf.Clamp(Plugin.Goal.Value, 1, 30) : 10;
   bool sandboxNow = Plugin.SandboxMode;
   float now = Time.realtimeSinceStartup;
   if (conns.Count > 0 && (now - lastHelloSent >= 1.0f || conns.Count != lastLobbyPeerCount || enabledNow != lastHelloEnabled || goalNow != lastHelloGoal || sandboxNow != lastHelloSandbox)) {
    SendHelloToAll();
   }
  }

  static void TickActiveMatch() {
   float now = Time.realtimeSinceStartup;
   if (hostSteamIdAtStart != 0UL && HostSteamId != hostSteamIdAtStart) {
    Plugin.Diagnostic("Lobby host changed during online draft; returning to online character select");
    AbortToOnlineLobby();
    return;
   }
   if (Plugin.State == DraftPhase.Syncing) {
    if (PendingMatchInit != null) {
     if (pendingConfigSync != null) { DraftConfig.DecodeConfigSync(pendingConfigSync); pendingConfigSync = null; }
     var snap = PendingMatchInit; PendingMatchInit = null;
     ApplyAuthoritativeSnapshot(snap, true);
     return;
    }
    if (now - syncWaitStart > 8.0f) {
     Plugin.Diagnostic("Timed out waiting for host draft sync; returning to lobby");
     AbortToOnlineLobby();
     return;
    }
    if (now - lastSyncRequest >= 0.5f) {
     lastSyncRequest = now;
     SendToHost(DraftMsgType.RequestSync, DraftProtocol.EncodeMatchId(CurrentMatchId));
    }
    return;
   }
   if (Plugin.Match != null && Plugin.State != DraftPhase.Fighting) {
    HandleDisconnectsInDraft();
   }
   if (!Plugin.Active || Plugin.Match == null) return;
   if (IsHost && Plugin.State == DraftPhase.SettlingWait) {
    if (AllConnectedActivePlayersReached() || now - settlingWaitStart >= 2.5f) {
     HostFinalizeRoundAndBroadcast();
    }
   }
  }

  static void HandleDisconnectsInDraft() {
   var players = PlayerHandler.Get() != null ? PlayerHandler.Get().PlayerList() : null;
   if (players == null) return;
   var dropped = new List<int>();
   for (int i = players.Count - 1; i >= 0; i--) {
    if (!IsPlayerConnected(players[i])) {
     dropped.Add(players[i].Id);
     if (IsHost) players.RemoveAt(i);
    }
   }
   if (dropped.Count == 0 || !IsHost) return;
   var remainingTeams = new HashSet<int>();
   foreach (var p in players) remainingTeams.Add(p.Team);
   bool invalidPlayers = Plugin.SandboxMode ? (players.Count < 1) : (players.Count < 2 || remainingTeams.Count < 2);
   if (invalidPlayers) {
    Plugin.Diagnostic("Insufficient players/teams remain after disconnect during online match; returning to lobby");
    HostReturnToLobby();
    return;
   }
   bool stateChanged = false;
   for (int i = 0; i < dropped.Count; i++) {
    int id = dropped[i];
    if (Plugin.Match.Builds.Remove(id)) stateChanged = true;
    StagedSandboxBuilds.Remove(id);
    ReadyMask = (byte)(ReadyMask & ~(1 << id));
    RoundReachedPlayers.Remove(id);
    if (Plugin.Queue.Count > 0) {
     var kept = Plugin.Queue.Where(q => q != id).ToList();
     if (kept.Count != Plugin.Queue.Count) {
      Plugin.Queue.Clear(); foreach (var q in kept) Plugin.Queue.Enqueue(q);
      stateChanged = true;
     }
    }
    if (Plugin.Turn != null && Plugin.Turn.Id == id) {
     Plugin.AdvanceInternal();
     stateChanged = true;
    }
   }
   if (stateChanged) {
    if (Plugin.State == DraftPhase.Ready && AllConnectedActivePlayersReady()) HostStartNextRound();
    else BroadcastCurrentState();
   }
  }

  internal static void OnOnlineForceStartGame() {
   if (!Plugin.HooksReady || !IsOnlineSession) return;
   var players = PlayerHandler.Get() != null ? PlayerHandler.Get().PlayerList() : null;
   bool wantSandbox = IsHost ? Plugin.SandboxMode : (HostSandboxMode || (PendingMatchInit != null && PendingMatchInit.SandboxMode));
   bool invalidPlayers = players == null || players.Count > 4 || (wantSandbox ? players.Count < 1 : (players.Count < 2 || players.Select(p => p.Team).Distinct().Count() < 2));
   if (invalidPlayers) {
    Plugin.Diagnostic("Online ForceStartGame: invalid player/team count; leaving vanilla");
    return;
   }
   if (IsHost) {
    bool wantDraft = Plugin.Enabled != null && Plugin.Enabled.Value;
    if (!wantDraft && !Plugin.SandboxMode) return;
    if (!AllConnectedPeersCompatible(Plugin.SandboxMode)) return;
    try {
     DraftConfig.LoadOrGenerateConfigFile();
     Plugin.LoadCatalogInternal();
     PauseLockstepForDraft();
     ResetMatch();
     LocalPlayerId = FindLocalPlayerId(players);
     hostSteamIdAtStart = HostSteamId;
     int seed = Plugin.Seed.Value == 0 ? Environment.TickCount : Plugin.Seed.Value;
     int goal = Plugin.SandboxMode ? 999 : Math.Max(1, Math.Min(30, Plugin.Goal.Value));
     CurrentMatchId = Environment.TickCount ^ (seed * 397);
     if (CurrentMatchId == 0) CurrentMatchId = 1;
     CurrentStateSeq = 1;
     var defs = Plugin.BuildWeaponDefs();
     Plugin.Match = new Engine(defs, Catalog.Perks, seed, goal);
     bool loadedSaved = false;
     if (Plugin.SandboxMode) {
      foreach (var p in players.OrderBy(x => x.Id)) {
       var b = Plugin.Match.Add(p.Id, p.Team);
       b.SteamId = p.steamId.Value;
       Plugin.SeedSandboxWeaponsFromPlayer(b, p);
      }
      Plugin.ApplyLoadoutsInternal();
      Plugin.State = DraftPhase.Ready;
      Plugin.RoundMessage = "Online Sandbox — Press F9 to customize build, then Ready Up!";
     } else {
      foreach (var p in players.OrderBy(x => x.Id)) {
       var b = Plugin.Match.Add(p.Id, p.Team);
       b.SteamId = p.steamId.Value;
      }
      if (Plugin.PendingSaveLoad) {
       Plugin.PendingSaveLoad = false;
       var saved = MatchSaveManager.LoadLatestSave();
       if (saved != null && Plugin.Match.ApplySaveData(saved)) {
        Plugin.SyncUnityPlayerStatsFromMatch();
        Plugin.ApplyLoadoutsInternal();
        Plugin.State = DraftPhase.Ready;
        Plugin.RoundMessage = "Loaded saved match (Round " + Plugin.Match.Rounds + ")";
        loadedSaved = true;
       }
      }
      if (!loadedSaved) {
       Plugin.State = DraftPhase.Initial;
       Plugin.RoundMessage = "Choose a starting ability";
       Plugin.StartQueueInternal(Plugin.Match.Builds.Keys);
      }
     }
     Broadcast(DraftMsgType.ConfigSync, DraftConfig.EncodeConfigSync());
     var snap = CaptureCurrentSnapshot();
     Broadcast(DraftMsgType.MatchInit, DraftProtocol.EncodeSnapshot(snap, Plugin.Match.Weapons));
     Plugin.Diagnostic("Online match started as Host. matchId=" + CurrentMatchId + "; sandbox=" + Plugin.SandboxMode + "; loadedSave=" + loadedSaved + "; seed=" + seed + "; goal=" + goal + "; localP=" + LocalPlayerId);
    } catch (Exception e) {
     Plugin.Error(e); Plugin.Reset();
    }
   } else {
    bool hasPending = PendingMatchInit != null && Time.realtimeSinceStartup - pendingMatchInitTime < 10f;
    if (!hasPending && (!(HostDraftEnabled || HostSandboxMode) || !AllConnectedPeersCompatible(HostSandboxMode))) return;
    try {
     Plugin.LoadCatalogInternal();
     PauseLockstepForDraft();
     ResetMatch();
     LocalPlayerId = FindLocalPlayerId(players);
     hostSteamIdAtStart = HostSteamId;
     if (hasPending) {
      if (pendingConfigSync != null) { DraftConfig.DecodeConfigSync(pendingConfigSync); pendingConfigSync = null; }
      var snap = PendingMatchInit; PendingMatchInit = null;
      ApplyAuthoritativeSnapshot(snap, true);
     } else {
      Plugin.State = DraftPhase.Syncing;
      Plugin.RoundMessage = "Syncing draft with host...";
      syncWaitStart = Time.realtimeSinceStartup;
      lastSyncRequest = 0f;
      SendToHost(DraftMsgType.RequestSync, DraftProtocol.EncodeMatchId(0));
     }
    } catch (Exception e) {
     Plugin.Error(e); Plugin.Reset();
    }
   }
  }

  static int FindLocalPlayerId(List<Player> players) {
   for (int i = 0; i < players.Count; i++) if (players[i].IsLocalPlayer) return players[i].Id;
   return 0;
  }

  static void PauseLockstepForDraft() {
   GameSession.inMenus = false;
   if (SteamManager.networkClientHandle != null) SteamManager.networkClientHandle.DeInit();
  }

  internal static DraftSnapshot CaptureCurrentSnapshot() {
   int turnId = Plugin.Turn == null ? 0 : Plugin.Turn.Id;
   var snap = DraftSnapshot.Capture(
    Plugin.Match,
    CurrentMatchId,
    CurrentStateSeq,
    Plugin.State,
    turnId,
    Plugin.Queue,
    Plugin.Cards,
    Plugin.RoundMessage,
    ReadyMask,
    Plugin.HoveredCardIndex,
    Plugin.PickedCardIndex,
    Plugin.RevealWasInitial);
   snap.SandboxMode = Plugin.SandboxMode;
   snap.SandboxNoCooldowns = Plugin.SandboxNoCooldowns;
   snap.PicksRemaining = Plugin.PicksRemaining;
   snap.PicksTotal = Plugin.PicksTotalForTurn;
   return snap;
  }

  internal static void BroadcastConfigSync() {
   if (IsHost && IsOnlineSession && IsSteamReady) {
    Broadcast(DraftMsgType.ConfigSync, DraftConfig.EncodeConfigSync());
   }
  }

  internal static void BroadcastCurrentState() {
   if (!IsHost || Plugin.Match == null) return;
   CurrentStateSeq++;
   var snap = CaptureCurrentSnapshot();
   Broadcast(DraftMsgType.DraftState, DraftProtocol.EncodeSnapshot(snap, Plugin.Match.Weapons));
  }

  internal static void HostApplyLoadedSave(MatchSaveData save) {
   if (!Plugin.Active || Plugin.Match == null || save == null) {
    Plugin.Diagnostic("HostApplyLoadedSave ignored: Active=" + Plugin.Active + ", Match=" + (Plugin.Match != null) + ", save=" + (save != null));
    return;
   }
   if (Plugin.Online && !IsHost) return;
   Plugin.SyncBuildSteamIdsFromUnityPlayers();
   if (!Plugin.Match.ApplySaveData(save)) {
    Plugin.Diagnostic("HostApplyLoadedSave: ApplySaveData returned false");
    return;
   }
   Plugin.SyncUnityPlayerStatsFromMatch();
   Plugin.ApplyLoadoutsInternal();
   Plugin.Queue.Clear();
   Plugin.Turn = null;
   Plugin.Cards = new List<Card>();
   Plugin.Replacement = null;
   Plugin.HoveredCardIndex = -1;
   Plugin.PickedCardIndex = -1;
   ReadyMask = 0;
   Plugin.State = DraftPhase.Ready;
   Plugin.RoundMessage = "Loaded saved match (Round " + Plugin.Match.Rounds + ")";
   Plugin.Diagnostic("HostApplyLoadedSave succeeded: Round=" + Plugin.Match.Rounds + ", Goal=" + Plugin.Match.Goal + ", Builds=" + Plugin.Match.Builds.Count);
   if (Plugin.Online && IsHost) {
    BroadcastConfigSync();
    BroadcastCurrentState();
   }
  }

  static void ApplyAuthoritativeSnapshot(DraftSnapshot snap, bool isInit) {
   if (snap == null) return;
   if (Plugin.Native.Count == 0) Plugin.LoadCatalogInternal();
   Plugin.SandboxMode = snap.SandboxMode;
   Plugin.SandboxNoCooldowns = snap.SandboxNoCooldowns;
   if (isInit || !IsHost) StagedSandboxNoCooldowns = snap.SandboxNoCooldowns;
   if (isInit) StagedSandboxBuilds.Clear();
   if (Plugin.Match == null || isInit || CurrentMatchId != snap.MatchId) {
    var defs = Plugin.BuildWeaponDefs();
    int goal = snap.SandboxMode ? 999 : Math.Max(1, Math.Min(30, snap.Goal));
    Plugin.Match = new Engine(defs, Catalog.Perks, snap.Seed, goal);
    CurrentMatchId = snap.MatchId;
   }
   CurrentStateSeq = snap.StateSeq;
   ReadyMask = snap.ReadyMask;
   Plugin.Match.ApplySnapshot(snap);
   DraftPhase prevPhase = Plugin.State;
   Plugin.State = snap.Phase;
   Plugin.RoundMessage = snap.RoundMessage ?? "";
   Plugin.HoveredCardIndex = snap.HoveredIndex;
   Plugin.PickedCardIndex = snap.PickedIndex;
   Plugin.RevealWasInitial = snap.RevealWasInitial;
   Plugin.PicksRemaining = snap.PicksRemaining;
   Plugin.PicksTotalForTurn = snap.PicksTotal;
   if (Plugin.Match != null) Plugin.Match.AllowClientSidedCurses = true;
   if (snap.Phase == DraftPhase.Reveal && prevPhase != DraftPhase.Reveal) {
    Plugin.RevealStartedAt = Time.realtimeSinceStartup;
    Plugin.RevealEndsAt = Plugin.RevealStartedAt + DraftConfig.Settings.PickRevealSeconds;
   }
   Plugin.Queue.Clear();
   foreach (var id in snap.Queue) Plugin.Queue.Enqueue(id);
   Plugin.Cards = new List<Card>(snap.Cards);
   Plugin.Replacement = null;
   Build turn = null;
   if (snap.TurnId > 0) Plugin.Match.Builds.TryGetValue(snap.TurnId, out turn);
   Plugin.Turn = turn;
   lastSentHover = -2;
   if (snap.Phase == DraftPhase.Initial || snap.Phase == DraftPhase.Draft || snap.Phase == DraftPhase.Reveal || snap.Phase == DraftPhase.Ready || snap.Phase == DraftPhase.Complete) {
    PauseLockstepForDraft();
   }
  }

  internal static void RequestPick(int cardIndex) {
   if (!Plugin.Online || Plugin.Match == null || Plugin.Turn == null || Plugin.Turn.Id != LocalPlayerId) return;
   if (Plugin.State != DraftPhase.Initial && Plugin.State != DraftPhase.Draft) return;
   if (cardIndex < 0 || cardIndex >= Plugin.Cards.Count) return;
   var c = Plugin.Cards[cardIndex];
   if (c.Kind == Kind.Weapon && Plugin.Turn.Weapons.Count >= Plugin.Turn.MaxWeaponSlots) {
    if (Plugin.Turn.MaxWeaponSlots <= 0) return;
    Plugin.Replacement = c;
    return;
   }
   if (c.Kind == Kind.Perk && String.Equals(c.Id, "neg_echolocation", StringComparison.OrdinalIgnoreCase) && Plugin.Turn.Weapons.Count > 0) {
    Plugin.Replacement = c;
    return;
   }
   SendOrExecuteAction(DraftActionKind.PickCard, cardIndex, -1);
  }

  internal static void RequestCommitReplace(Card card, int replaceSlot) {
   if (!Plugin.Online || Plugin.Match == null || Plugin.Turn == null || Plugin.Turn.Id != LocalPlayerId) return;
   int cardIndex = Plugin.Cards.IndexOf(card);
   if (cardIndex < 0) return;
   Plugin.Replacement = null;
   SendOrExecuteAction(DraftActionKind.CommitReplace, cardIndex, replaceSlot);
  }

  internal static void RequestReroll() {
   if (!Plugin.Online || Plugin.Match == null || Plugin.Turn == null || Plugin.Turn.Id != LocalPlayerId || Plugin.Replacement != null) return;
   if (Plugin.State != DraftPhase.Initial && Plugin.State != DraftPhase.Draft) return;
   if (Plugin.Turn.Credits < 1) return;
   SendOrExecuteAction(DraftActionKind.Reroll, -1, -1);
  }

  internal static void RequestSkip() {
   if (!Plugin.Online || Plugin.Match == null || Plugin.Turn == null || Plugin.Turn.Id != LocalPlayerId) return;
   if (Plugin.State != DraftPhase.Draft) return;
   Plugin.Replacement = null;
   SendOrExecuteAction(DraftActionKind.SkipPick, -1, -1);
  }

  internal static void RequestReadyContinue(bool forceStart) {
   if (!Plugin.Online || Plugin.Match == null) return;
   if (Plugin.State != DraftPhase.Ready && Plugin.State != DraftPhase.Complete) return;
   if (forceStart && IsHost) {
    if (Plugin.State == DraftPhase.Complete) HostReturnToLobby();
    else HostStartNextRound();
    return;
   }
   SendOrExecuteAction(DraftActionKind.ReadyContinue, 0, -1);
  }

  static void SendOrExecuteAction(DraftActionKind kind, int arg1, int arg2) {
   var pkt = new DraftActionPacket { MatchId = CurrentMatchId, StateSeq = CurrentStateSeq, Kind = kind, Arg1 = arg1, Arg2 = arg2 };
   if (IsHost) HostProcessAction(LocalPlayerId, pkt);
   else SendToHost(DraftMsgType.DraftAction, DraftProtocol.EncodeAction(pkt));
  }

  static void HostProcessAction(int actorPlayerId, DraftActionPacket pkt) {
   if (!IsHost || Plugin.Match == null || pkt.MatchId != CurrentMatchId || pkt.StateSeq != CurrentStateSeq) return;
   if (pkt.Kind == DraftActionKind.ReadyContinue) {
    if (Plugin.State != DraftPhase.Ready && Plugin.State != DraftPhase.Complete) return;
    if (actorPlayerId < 1 || actorPlayerId > 4 || !Plugin.Match.Builds.ContainsKey(actorPlayerId)) return;
    ReadyMask = (byte)(ReadyMask | (1 << actorPlayerId));
    if (AllConnectedActivePlayersReady()) {
     if (Plugin.State == DraftPhase.Complete) HostReturnToLobby();
     else HostStartNextRound();
    } else {
     BroadcastCurrentState();
    }
    return;
   }
   if (Plugin.State != DraftPhase.Initial && Plugin.State != DraftPhase.Draft) return;
   if (Plugin.Turn == null || Plugin.Turn.Id != actorPlayerId) return;
   if (pkt.Kind == DraftActionKind.Reroll) {
    if (!Plugin.Match.Reroll(Plugin.Turn)) return;
    Plugin.Cards = Plugin.Match.Offer(Plugin.Turn, Plugin.State == DraftPhase.Initial, Plugin.Cards);
    Plugin.HoveredCardIndex = -1;
    Plugin.Diagnostic("Online P" + Plugin.Turn.Id + " rerolled; credits=" + Plugin.Turn.Credits);
    BroadcastCurrentState();
    return;
   }
   if (pkt.Kind == DraftActionKind.SkipPick) {
    if (Plugin.State != DraftPhase.Draft) return;
    Plugin.Match.Skip(Plugin.Turn);
    ReadyMask = 0;
    Plugin.Diagnostic("Online P" + Plugin.Turn.Id + " skipped perk pick");
    Plugin.AdvanceInternal();
    BroadcastCurrentState();
    return;
   }
   if (pkt.Arg1 < 0 || pkt.Arg1 >= Plugin.Cards.Count) return;
   var card = Plugin.Cards[pkt.Arg1];
   int replace = pkt.Kind == DraftActionKind.CommitReplace ? pkt.Arg2 : -1;
   if (card.Kind == Kind.Weapon && Plugin.Turn.Weapons.Count >= Plugin.Turn.MaxWeaponSlots && (replace < 0 || replace >= Plugin.Turn.Weapons.Count)) return;
   if (!Plugin.Match.Choose(Plugin.Turn, card, replace)) return;
   Plugin.Diagnostic("Online P" + Plugin.Turn.Id + " picked " + card.Key + " (level " + Plugin.Turn.Level(card.Id) + ")");
   ReadyMask = 0;
   Plugin.BeginRevealInternal((sbyte)pkt.Arg1);
   BroadcastCurrentState();
  }

  internal static void OnLocalResultsReady(int? winner) {
   if (!Plugin.Online || Plugin.Match == null) return;
   if (IsHost) {
    pendingOnlineWinner = winner;
    settlingWaitStart = Time.realtimeSinceStartup;
    RoundReachedPlayers.Add(LocalPlayerId);
    Plugin.State = DraftPhase.SettlingWait;
    Plugin.RoundMessage = "Syncing round results...";
    if (AllConnectedActivePlayersReached()) HostFinalizeRoundAndBroadcast();
   } else {
    Plugin.State = DraftPhase.SettlingWait;
    Plugin.RoundMessage = "Syncing round results...";
    var pkt = new RoundReachedPacket {
     MatchId = CurrentMatchId,
     RoundNumber = Plugin.Match.Rounds,
     WinnerTeam = winner.HasValue ? winner.Value : -1
    };
    SendToHost(DraftMsgType.RoundReached, DraftProtocol.EncodeRoundReached(pkt));
   }
  }

  static bool AllConnectedActivePlayersReached() {
   var players = PlayerHandler.Get() != null ? PlayerHandler.Get().PlayerList() : null;
   if (players == null) return true;
   for (int i = 0; i < players.Count; i++) {
    if (IsPlayerConnected(players[i]) && Plugin.Match.Builds.ContainsKey(players[i].Id) && !RoundReachedPlayers.Contains(players[i].Id)) return false;
   }
   return true;
  }

  static bool AllConnectedActivePlayersReady() {
   var players = PlayerHandler.Get() != null ? PlayerHandler.Get().PlayerList() : null;
   if (players == null) return false;
   int active = 0;
   for (int i = 0; i < players.Count; i++) {
    if (IsPlayerConnected(players[i]) && Plugin.Match.Builds.ContainsKey(players[i].Id)) {
     active++;
     if (!IsPlayerReady(players[i].Id)) return false;
    }
   }
   return active > 0;
  }

  static void CommitStagedSandboxChanges() {
   if (!IsHost || Plugin.Match == null || !Plugin.SandboxMode) return;
   Plugin.SandboxNoCooldowns = StagedSandboxNoCooldowns;
   foreach (var kv in StagedSandboxBuilds) {
    Plugin.Match.ApplySingleBuildSnapshot(kv.Value);
   }
   StagedSandboxBuilds.Clear();
  }

  internal static void SubmitOnlineSandboxBuild(BuildSnapshot bs) {
   if (!Plugin.Online || !Plugin.Active || !Plugin.SandboxMode || Plugin.Match == null || bs == null) return;
   if (IsHost) {
    if (Plugin.State == DraftPhase.Ready) {
     if (Plugin.Match.ApplySingleBuildSnapshot(bs)) {
      Plugin.ApplyLoadoutsInternal();
      BroadcastCurrentState();
     }
    } else {
     StagedSandboxBuilds[bs.Id] = bs.Clone();
    }
   } else {
    if (bs.Id != LocalPlayerId) return;
    var pkt = new SandboxBuildPacket { MatchId = CurrentMatchId, Build = bs.Clone() };
    SendToHost(DraftMsgType.SandboxBuildUpdate, DraftProtocol.EncodeSandboxBuild(pkt, Plugin.Match.Weapons));
   }
  }

  internal static void HostToggleSandboxNoCooldowns(bool enabled) {
   if (!IsHost || !Plugin.Online || !Plugin.Active || !Plugin.SandboxMode || Plugin.Match == null) return;
   StagedSandboxNoCooldowns = enabled;
   if (Plugin.State == DraftPhase.Ready) {
    Plugin.SandboxNoCooldowns = enabled;
    BroadcastCurrentState();
   }
  }

  internal static void HostSandboxApplyAndRestart(bool advanceLevel) {
   if (!IsHost || !Plugin.Online || !Plugin.Active || !Plugin.SandboxMode || Plugin.Match == null) return;
   CommitStagedSandboxChanges();
   if (!GameSession.IsInitialized()) GameSession.Init();
   byte curLevel = GameSession.CurrentLevel();
   byte levelIdx = curLevel;
   if (advanceLevel) {
    levelIdx = (byte)GameSession.RandomBagLevel();
    for (int tries = 0; tries < 3 && levelIdx == curLevel; tries++) levelIdx = (byte)GameSession.RandomBagLevel();
   }
   int fbRaw = Host.CurrentDelayBufferSize > 0 ? Host.CurrentDelayBufferSize : (SteamManager.instance != null ? SteamManager.instance.startFrameBuffer : 8);
   byte fb = (byte)Math.Max(1, Math.Min(32, fbRaw));
   uint simSeed = (uint)(Environment.TickCount ^ (CurrentMatchId * 71 + Plugin.Match.Rounds * 997 + CurrentStateSeq * 37));
   if (simSeed == 0u) simSeed = 1u;
   CurrentStateSeq++;
   ReadyMask = 0;
   RoundReachedPlayers.Clear();
   pendingOnlineWinner = null;
   var snap = DraftSnapshot.Capture(Plugin.Match, CurrentMatchId, CurrentStateSeq, DraftPhase.Fighting, 0, null, null, "", 0, -1, -1, false);
   snap.SandboxMode = true;
   snap.SandboxNoCooldowns = Plugin.SandboxNoCooldowns;
   var pkt = new StartRoundPacket {
    MatchId = CurrentMatchId,
    RoundNumber = Plugin.Match.Rounds + 1,
    LevelIndex = levelIdx,
    FrameBufferSize = fb,
    SimSeed = simSeed,
    IsRestart = !advanceLevel,
    Snapshot = snap
   };
   Broadcast(DraftMsgType.StartRound, DraftProtocol.EncodeStartRound(pkt, Plugin.Match.Weapons));
   Plugin.Diagnostic("Host starting online sandbox round (advanceLevel=" + advanceLevel + ", level=" + levelIdx + ", noCD=" + Plugin.SandboxNoCooldowns + ")");
   ExecuteStartRound(pkt);
  }

  static void HostFinalizeRoundAndBroadcast() {
   if (!IsHost || Plugin.Match == null) return;
   if (Plugin.SandboxMode) {
    pendingOnlineWinner = null;
    RoundReachedPlayers.Clear();
    ReadyMask = 0;
    PauseLockstepForDraft();
    HostSandboxApplyAndRestart(false);
    return;
   }
   var winner = pendingOnlineWinner;
   pendingOnlineWinner = null;
   RoundReachedPlayers.Clear();
   ReadyMask = 0;
   PauseLockstepForDraft();
   Plugin.FinishRoundInternal(winner);
   BroadcastCurrentState();
  }

  internal static void HostRestartCurrentRound() {
   if (!IsHost || !Plugin.Online || !Plugin.Active || Plugin.Match == null) return;
   if (Plugin.SandboxMode) {
    HostSandboxApplyAndRestart(false);
    return;
   }
   if (Plugin.State != DraftPhase.Fighting && Plugin.State != DraftPhase.Settling && Plugin.State != DraftPhase.SettlingWait) return;
   Plugin.RevertRoundPlayerStats();
   byte levelIdx = GameSession.CurrentLevel();
   int fbRaw = Host.CurrentDelayBufferSize > 0 ? Host.CurrentDelayBufferSize : (SteamManager.instance != null ? SteamManager.instance.startFrameBuffer : 8);
   byte fb = (byte)Math.Max(1, Math.Min(32, fbRaw));
   uint simSeed = (uint)(Environment.TickCount ^ (CurrentMatchId * 53 + Plugin.Match.Rounds * 997 + CurrentStateSeq * 29));
   if (simSeed == 0u) simSeed = 1u;
   CurrentStateSeq++;
   ReadyMask = 0;
   RoundReachedPlayers.Clear();
   pendingOnlineWinner = null;
   var snap = DraftSnapshot.Capture(Plugin.Match, CurrentMatchId, CurrentStateSeq, DraftPhase.Fighting, 0, null, null, "", 0, -1, -1, false);
   snap.SandboxMode = Plugin.SandboxMode;
   snap.SandboxNoCooldowns = Plugin.SandboxNoCooldowns;
   var pkt = new StartRoundPacket {
    MatchId = CurrentMatchId,
    RoundNumber = Plugin.Match.Rounds + 1,
    LevelIndex = levelIdx,
    FrameBufferSize = fb,
    SimSeed = simSeed,
    IsRestart = true,
    Snapshot = snap
   };
   Broadcast(DraftMsgType.StartRound, DraftProtocol.EncodeStartRound(pkt, Plugin.Match.Weapons));
   Plugin.Diagnostic("Host restarting online round " + pkt.RoundNumber + " on level " + levelIdx);
   ExecuteStartRound(pkt);
  }

  static void HostStartNextRound() {
   if (!IsHost || Plugin.Match == null) return;
   if (Plugin.SandboxMode) CommitStagedSandboxChanges();
   if (!Plugin.SandboxMode && Plugin.Match.Rounds >= 1) MatchSaveManager.SaveRoundSnapshot(Plugin.Match);
   if (!GameSession.IsInitialized()) GameSession.Init();
   byte levelIdx = 0;
   if (Plugin.Match.Rounds > 0) {
    levelIdx = GameSession.CurrentLevel();
    for (int tries = 0; tries < 3 && levelIdx == Host.level; tries++) levelIdx = (byte)GameSession.RandomBagLevel();
   }
   int fbRaw = Host.CurrentDelayBufferSize > 0 ? Host.CurrentDelayBufferSize : (SteamManager.instance != null ? SteamManager.instance.startFrameBuffer : 8);
   byte fb = (byte)Math.Max(1, Math.Min(32, fbRaw));
   uint simSeed = (uint)(Environment.TickCount ^ (CurrentMatchId * 31 + Plugin.Match.Rounds * 997 + CurrentStateSeq * 13));
   if (simSeed == 0u) simSeed = 1u;
   CurrentStateSeq++;
   ReadyMask = 0;
   var snap = DraftSnapshot.Capture(Plugin.Match, CurrentMatchId, CurrentStateSeq, DraftPhase.Fighting, 0, null, null, "", 0, -1, -1, false);
   snap.SandboxMode = Plugin.SandboxMode;
   snap.SandboxNoCooldowns = Plugin.SandboxNoCooldowns;
   var pkt = new StartRoundPacket {
    MatchId = CurrentMatchId,
    RoundNumber = Plugin.Match.Rounds + 1,
    LevelIndex = levelIdx,
    FrameBufferSize = fb,
    SimSeed = simSeed,
    IsRestart = false,
    Snapshot = snap
   };
   Broadcast(DraftMsgType.StartRound, DraftProtocol.EncodeStartRound(pkt, Plugin.Match.Weapons));
   ExecuteStartRound(pkt);
  }

  static void ExecuteStartRound(StartRoundPacket pkt) {
   try {
    if (pkt.IsRestart) Plugin.RevertRoundPlayerStats();
    ApplyAuthoritativeSnapshot(pkt.Snapshot, false);
    Plugin.SyncUnityPlayerStatsFromMatch();
    var list = PlayerHandler.Get().PlayerList();
    for (int i = list.Count - 1; i >= 0; i--) {
     if (!IsPlayerConnected(list[i])) list.RemoveAt(i);
    }
    var teams = new HashSet<int>();
    for (int i = 0; i < list.Count; i++) teams.Add(list[i].Team);
    bool invalidPlayers = Plugin.SandboxMode ? (list.Count < 1) : (list.Count < 2 || teams.Count < 2);
    if (invalidPlayers) {
     AbortToOnlineLobby();
     return;
    }
    if (SteamManager.networkClientHandle != null) SteamManager.networkClientHandle.DeInit();
    SteamManager.startParameters.seed = pkt.SimSeed;
    SteamManager.startParameters.currentLevel = pkt.LevelIndex;
    SteamManager.startParameters.frameBufferSize = pkt.FrameBufferSize;
    GameSession.SetCurrentLevel(pkt.LevelIndex);
    if (WinnerTriangleCanvas.instance != null) WinnerTriangleCanvas.instance.gameObject.SetActive(false);
    Plugin.ApplyLoadoutsInternal();
    RoundReachedPlayers.Clear();
    ReadyMask = 0;
    Plugin.State = DraftPhase.Fighting;
    Plugin.Diagnostic((pkt.IsRestart ? "Restarting" : "Starting") + " online round " + pkt.RoundNumber + ": level=" + pkt.LevelIndex + ", seed=" + pkt.SimSeed);
    Plugin.RunLoadNextLevelScene();
    if (!WinnerTriangleCanvas.HasBeenSpawned) SceneManager.LoadScene("winnerTriangle", LoadSceneMode.Additive);
   } catch (Exception e) {
    Plugin.Error(e);
    Plugin.State = DraftPhase.Ready;
   }
  }

  static void HostReturnToLobby() {
   if (!IsHost) return;
   if (IsSteamReady) SteamManager.instance.currentLobby.SetJoinable(true);
   Broadcast(DraftMsgType.ReturnToLobby, DraftProtocol.EncodeMatchId(CurrentMatchId));
   ExecuteReturnToLobby();
  }

  static void ExecuteReturnToLobby() {
   Plugin.Diagnostic("Returning online match to character select");
   if (!IsHost) {
    Plugin.SandboxMode = false;
    Plugin.SandboxNoCooldowns = false;
   }
   Plugin.Reset();
   if (IsSteamReady) SteamManager.ForceBacktoAbilitySelect_instant();
  }

  static void AbortToOnlineLobby() {
   if (IsHost && IsSteamReady) {
    SteamManager.instance.currentLobby.SetJoinable(true);
    Broadcast(DraftMsgType.ReturnToLobby, DraftProtocol.EncodeMatchId(CurrentMatchId));
   }
   ExecuteReturnToLobby();
  }

  internal static void OnSocketMessage(SteamId sender, byte[] raw, int size) {
   try {
    DraftMsgType type; byte[] payload;
    if (!DraftProtocol.TryUnframe(raw, size, out type, out payload)) return;
    ulong senderId = (ulong)sender;
    bool fromHost = IsSteamReady && SteamManager.instance.currentLobby.IsOwnedBy(sender);
    switch (type) {
     case DraftMsgType.Hello: {
      var hello = DraftProtocol.DecodeHello(payload);
      string name = "";
      if (IsSteamReady && SteamManager.instance.connectedPlayers != null) {
       for (int i = 0; i < SteamManager.instance.connectedPlayers.Count; i++) {
        if ((ulong)SteamManager.instance.connectedPlayers[i].id == senderId) { name = SteamManager.instance.connectedPlayers[i].steamName; break; }
       }
      }
      bool isNew = !Peers.ContainsKey(senderId);
      Peers[senderId] = new PeerHello {
       SteamId = senderId, Name = name, ProtocolVersion = hello.ProtocolVersion, ModVersion = hello.ModVersion,
       Enabled = hello.Enabled, Goal = hello.Goal, SandboxMode = hello.SandboxMode, LastSeen = Time.realtimeSinceStartup
      };
      if (isNew && GameSession.inMenus) SendHelloToPeer(senderId);
      break;
     }
     case DraftMsgType.ConfigSync: {
      if (!fromHost) return;
      if (IsOnlineSession && !GameSession.inMenus) DraftConfig.DecodeConfigSync(payload);
      else pendingConfigSync = payload;
      break;
     }
     case DraftMsgType.MatchInit: {
      if (!fromHost) return;
      if (Plugin.Native.Count == 0) Plugin.LoadCatalogInternal();
      var defs = Plugin.BuildWeaponDefs();
      var snap = DraftProtocol.DecodeSnapshot(payload, defs);
      if (IsOnlineSession && !GameSession.inMenus) {
       if (pendingConfigSync != null) { DraftConfig.DecodeConfigSync(pendingConfigSync); pendingConfigSync = null; }
       ApplyAuthoritativeSnapshot(snap, true);
      } else {
       PendingMatchInit = snap;
       pendingMatchInitTime = Time.realtimeSinceStartup;
      }
      break;
     }
     case DraftMsgType.DraftState: {
      if (!fromHost) return;
      if (Plugin.Native.Count == 0) Plugin.LoadCatalogInternal();
      var defs = Plugin.Match != null ? Plugin.Match.Weapons : Plugin.BuildWeaponDefs();
      var snap = DraftProtocol.DecodeSnapshot(payload, defs);
      if (Plugin.State != DraftPhase.Syncing && CurrentMatchId != 0 && snap.MatchId != CurrentMatchId) return;
      if (Plugin.State != DraftPhase.Syncing && snap.StateSeq < CurrentStateSeq) return;
      ApplyAuthoritativeSnapshot(snap, Plugin.State == DraftPhase.Syncing);
      break;
     }
     case DraftMsgType.HoverUpdate: {
      var hp = DraftProtocol.DecodeHover(payload);
      if (hp.MatchId != CurrentMatchId || hp.StateSeq != CurrentStateSeq) return;
      if (IsHost) {
       int actorId = FindPlayerIdBySteamId(senderId);
       if (Plugin.Turn != null && actorId == Plugin.Turn.Id && (Plugin.State == DraftPhase.Initial || Plugin.State == DraftPhase.Draft)) {
        Plugin.HoveredCardIndex = hp.HoveredIndex;
        Broadcast(DraftMsgType.HoverUpdate, payload);
       }
      } else if (fromHost) {
       Plugin.HoveredCardIndex = hp.HoveredIndex;
      }
      break;
     }
     case DraftMsgType.DraftAction: {
      if (!IsHost || !Plugin.Active || Plugin.Match == null) return;
      var act = DraftProtocol.DecodeAction(payload);
      int actorId = FindPlayerIdBySteamId(senderId);
      if (actorId <= 0) return;
      HostProcessAction(actorId, act);
      break;
     }
     case DraftMsgType.RoundReached: {
      if (!IsHost || !Plugin.Active || Plugin.Match == null) return;
      var rr = DraftProtocol.DecodeRoundReached(payload);
      if (rr.MatchId != CurrentMatchId || rr.RoundNumber != Plugin.Match.Rounds) return;
      int actorId = FindPlayerIdBySteamId(senderId);
      if (actorId <= 0) return;
      RoundReachedPlayers.Add(actorId);
      if (Plugin.State == DraftPhase.SettlingWait && AllConnectedActivePlayersReached()) HostFinalizeRoundAndBroadcast();
      break;
     }
     case DraftMsgType.StartRound: {
      if (!fromHost) return;
      if (Plugin.Native.Count == 0) Plugin.LoadCatalogInternal();
      var defs = Plugin.Match != null ? Plugin.Match.Weapons : Plugin.BuildWeaponDefs();
      var sr = DraftProtocol.DecodeStartRound(payload, defs);
      if (CurrentMatchId != 0 && sr.MatchId != CurrentMatchId) return;
      ExecuteStartRound(sr);
      break;
     }
     case DraftMsgType.ReturnToLobby: {
      if (!fromHost) return;
      int mid = DraftProtocol.DecodeMatchId(payload);
      if (CurrentMatchId != 0 && mid != 0 && mid != CurrentMatchId) return;
      ExecuteReturnToLobby();
      break;
     }
     case DraftMsgType.RequestSync: {
      if (!IsHost || !Plugin.Active || Plugin.Match == null) return;
      if (Plugin.State == DraftPhase.Fighting || Plugin.State == DraftPhase.Settling || Plugin.State == DraftPhase.SettlingWait) return;
      SendToSteamId(senderId, DraftMsgType.ConfigSync, DraftConfig.EncodeConfigSync());
      var snap = CaptureCurrentSnapshot();
      DraftMsgType reply = (Plugin.Match.Rounds == 0 && (Plugin.State == DraftPhase.Initial || Plugin.SandboxMode)) ? DraftMsgType.MatchInit : DraftMsgType.DraftState;
      SendToSteamId(senderId, reply, DraftProtocol.EncodeSnapshot(snap, Plugin.Match.Weapons));
      break;
     }
     case DraftMsgType.SandboxBuildUpdate: {
      if (!IsHost || !Plugin.Active || !Plugin.SandboxMode || Plugin.Match == null) return;
      int actorId = FindPlayerIdBySteamId(senderId);
      if (actorId <= 0) return;
      var sb = DraftProtocol.DecodeSandboxBuild(payload, Plugin.Match.Weapons);
      if (sb == null || sb.MatchId != CurrentMatchId || sb.Build == null || sb.Build.Id != actorId) return;
      if (Plugin.State == DraftPhase.Ready) {
       if (Plugin.Match.ApplySingleBuildSnapshot(sb.Build)) {
        Plugin.ApplyLoadoutsInternal();
        BroadcastCurrentState();
       }
      } else {
       StagedSandboxBuilds[actorId] = sb.Build.Clone();
      }
      Plugin.Diagnostic("Host received sandbox build update from P" + actorId + " (phase=" + Plugin.State + ")");
      break;
     }
    }
   } catch (Exception e) {
    Plugin.Error(e);
   }
  }
 }
}
