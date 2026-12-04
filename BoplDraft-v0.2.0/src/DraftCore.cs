using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace BoplDraft {
 public enum DraftPhase : byte {
  Idle = 0,
  Initial = 1,
  Draft = 2,
  Ready = 3,
  Complete = 4,
  Fighting = 5,
  Settling = 6,
  Syncing = 7,
  SettlingWait = 8,
  Reveal = 9
 }

 public enum DraftActionKind : byte {
  PickCard = 0,
  CommitReplace = 1,
  Reroll = 2,
  ReadyContinue = 3,
  ForceStart = 4
 }

 public enum DraftMsgType : byte {
  Hello = 1,
  MatchInit = 2,
  DraftAction = 3,
  DraftState = 4,
  RoundReached = 5,
  StartRound = 6,
  ReturnToLobby = 7,
  RequestSync = 8,
  HoverUpdate = 9,
  ConfigSync = 10
 }

 public sealed class Card {
  public Kind Kind;
  public string Id;
  public Card(Kind kind, string id) { Kind = kind; Id = id; }
  public string Key { get { return Kind + ":" + Id; } }
 }

 public sealed class Build {
  public const int BaseMaxWeapons = 3;
  public int Id;
  public int Team;
  public int Credits;
  public int Losses;
  public List<string> Weapons = new List<string>();
  public Dictionary<string, int> Levels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
  // Most-recently picked/upgraded perk IDs first (index 0 = newest)
  public List<string> PerkOrder = new List<string>();

  public void RecordPerkPicked(string id) {
   if (String.IsNullOrEmpty(id)) return;
   for (int i = PerkOrder.Count - 1; i >= 0; i--) {
    if (String.Equals(PerkOrder[i], id, StringComparison.OrdinalIgnoreCase)) PerkOrder.RemoveAt(i);
   }
   PerkOrder.Insert(0, id);
  }

  public List<string> OrderedPerkIds() {
   var result = new List<string>();
   var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   for (int i = 0; i < PerkOrder.Count; i++) {
    string id = PerkOrder[i];
    int lvl;
    if (Levels.TryGetValue(id, out lvl) && lvl > 0 && seen.Add(id)) result.Add(id);
   }
   foreach (var kv in Levels.OrderBy(x => x.Key, StringComparer.Ordinal)) {
    if (kv.Value > 0 && seen.Add(kv.Key)) result.Add(kv.Key);
   }
   return result;
  }

  public Build(int id, int team) {
   Id = id;
   Team = team;
   Credits = DraftConfig.Settings.StartingRerolls;
   Losses = 0;
  }

  public int Level(string id) {
   int n;
   return Levels.TryGetValue(id, out n) ? n : 0;
  }

  public bool Equipped(string id) {
   for (int i = 0; i < Weapons.Count; i++) {
    if (String.Equals(Weapons[i], id, StringComparison.OrdinalIgnoreCase)) return true;
   }
   return false;
  }

  public int MaxWeaponSlots {
   get {
    int reduced = Level("gen_less_slot");
    return Math.Max(0, BaseMaxWeapons - reduced);
   }
  }

  public void TrimWeaponSlots() {
   int max = MaxWeaponSlots;
   while (Weapons.Count > max) {
    Weapons.RemoveAt(Weapons.Count - 1);
   }
  }

  public bool HasExclusiveConflict(PerkDef p) {
   if (p == null || String.IsNullOrEmpty(p.ExclusiveGroup)) return false;
   foreach (var kv in Levels) {
    if (kv.Value <= 0) continue;
    if (String.Equals(kv.Key, p.Id, StringComparison.OrdinalIgnoreCase)) continue;
    var other = Catalog.Perk(kv.Key);
    if (other != null && String.Equals(other.ExclusiveGroup, p.ExclusiveGroup, StringComparison.OrdinalIgnoreCase)) {
     return true;
    }
   }
   return false;
  }

  public bool Eligible(PerkDef p) {
   if (p == null || !p.Enabled) return false;
   if (p.Weapon != null && !Equipped(p.Weapon)) return false;
   if (Level(p.Id) >= p.EffectiveMaxTier()) return false;
   if (HasExclusiveConflict(p)) return false;
   return true;
  }
 }

 public sealed class Engine {
  public readonly List<WeaponDef> Weapons;
  public readonly Dictionary<int, Build> Builds = new Dictionary<int, Build>();
  public readonly List<PerkDef> Perks;
  public int Goal;
  public int Seed;
  public int Rounds;
  public readonly Dictionary<int, int> Scores = new Dictionary<int, int>();
  readonly Random rng;

  public Engine(IEnumerable<WeaponDef> weapons, IEnumerable<PerkDef> perks, int seed, int goal) {
   Weapons = weapons.OrderBy(w => w.Id, StringComparer.Ordinal).ToList();
   Perks = perks.ToList();
   Seed = seed;
   Goal = Math.Max(1, goal);
   rng = new Random(seed);
  }

  public Build Add(int id, int team) {
   var b = new Build(id, team);
   Builds.Add(id, b);
   if (!Scores.ContainsKey(team)) Scores.Add(team, 0);
   return b;
  }

  public int Score(int team) {
   int s;
   return Scores.TryGetValue(team, out s) ? s : 0;
  }

  public bool Finished {
   get { return Scores.Values.Any(s => s >= Goal); }
  }

  public void EndRound(int? winner) {
   Rounds++;
   if (winner.HasValue) {
    if (!Scores.ContainsKey(winner.Value)) Scores[winner.Value] = 0;
    Scores[winner.Value]++;
    int per = Math.Max(1, DraftConfig.Settings.LossesPerReroll);
    int maxR = Math.Max(0, DraftConfig.Settings.MaxRerolls);
    foreach (var b in Builds.Values) {
     if (b.Team != winner.Value) {
      b.Losses++;
      if (b.Losses % per == 0 && b.Credits < maxR) {
       b.Credits++;
      }
     }
    }
   }
  }

  public bool Reroll(Build b) {
   if (b == null || b.Credits < 1) return false;
   b.Credits--;
   return true;
  }

  public List<Card> Offer(Build b, bool initial, List<Card> previous = null) {
   int targetCount = Math.Max(1, DraftConfig.Settings.OfferCount);
   var result = new List<Card>();
   var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var any = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   if (previous != null) {
    for (int i = 0; i < previous.Count; i++) excluded.Add(previous[i].Key);
   }

   if (initial) {
    if (!AddWeapon(result, b, true, excluded)) AddWeapon(result, b, true, any);
    while (result.Count < targetCount && (AddWeapon(result, b, false, excluded) || AddWeapon(result, b, false, any))) { }
    Shuffle(result);
    return result;
   }

   var usedExclGroups = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   var s = DraftConfig.Settings;
   bool hasThreeOrFull = b.Weapons.Count >= 3 || b.Weapons.Count >= b.MaxWeaponSlots;
   double wCommon = hasThreeOrFull ? s.Weight3W_Common : s.WeightLt3W_Common;
   double wRare = hasThreeOrFull ? s.Weight3W_Rare : s.WeightLt3W_Rare;
   double wUnique = hasThreeOrFull ? s.Weight3W_Unique : s.WeightLt3W_Unique;
   double wWeapon = b.MaxWeaponSlots <= 0 ? 0.0 : (hasThreeOrFull ? s.Weight3W_Weapon : s.WeightLt3W_Weapon);

   for (int slot = 0; slot < targetCount; slot++) {
    if (!PickWeightedSlot(result, b, excluded, usedExclGroups, wCommon, wRare, wUnique, wWeapon)) {
     if (!PickWeightedSlot(result, b, any, usedExclGroups, wCommon, wRare, wUnique, wWeapon)) {
      break;
     }
    }
   }

   Shuffle(result);
   return result;
  }

  bool PickWeightedSlot(
   List<Card> result,
   Build b,
   HashSet<string> excluded,
   HashSet<string> usedExclGroups,
   double wCommon,
   double wRare,
   double wUnique,
   double wWeapon) {
   var commons = EligiblePool(b, Rarity.Common, result, excluded, usedExclGroups);
   var rares = EligiblePool(b, Rarity.Rare, result, excluded, usedExclGroups);
   var uniques = EligiblePool(b, Rarity.Unique, result, excluded, usedExclGroups);
   var weapons = b.MaxWeaponSlots > 0 ? EligibleWeaponPool(b, false, result, excluded) : new List<WeaponDef>();

   double pC = commons.Count > 0 ? wCommon : 0.0;
   double pR = rares.Count > 0 ? wRare : 0.0;
   double pU = uniques.Count > 0 ? wUnique : 0.0;
   double pW = weapons.Count > 0 ? wWeapon : 0.0;
   double total = pC + pR + pU + pW;
   if (total <= 1e-9) {
    // Fallback if weights were set to 0 on non-empty pools
    if (commons.Count > 0) pC = 1;
    if (rares.Count > 0) pR = 1;
    if (uniques.Count > 0) pU = 1;
    if (weapons.Count > 0) pW = 1;
    total = pC + pR + pU + pW;
    if (total <= 1e-9) return false;
   }

   double roll = rng.NextDouble() * total;
   if (roll < pC && commons.Count > 0) {
    var pick = PickFromPerkPool(commons, false);
    if (!String.IsNullOrEmpty(pick.ExclusiveGroup)) usedExclGroups.Add(pick.ExclusiveGroup);
    result.Add(new Card(Kind.Perk, pick.Id));
    return true;
   }
   roll -= pC;
   if (roll < pR && rares.Count > 0) {
    var pick = PickFromPerkPool(rares, true);
    if (!String.IsNullOrEmpty(pick.ExclusiveGroup)) usedExclGroups.Add(pick.ExclusiveGroup);
    result.Add(new Card(Kind.Perk, pick.Id));
    return true;
   }
   roll -= pR;
   if (roll < pU && uniques.Count > 0) {
    var pick = PickFromPerkPool(uniques, true);
    if (!String.IsNullOrEmpty(pick.ExclusiveGroup)) usedExclGroups.Add(pick.ExclusiveGroup);
    result.Add(new Card(Kind.Perk, pick.Id));
    return true;
   }
   if (weapons.Count > 0) {
    var pick = weapons[rng.Next(weapons.Count)];
    result.Add(new Card(Kind.Weapon, pick.Id));
    return true;
   }
   // Rounding guard
   if (commons.Count > 0) {
    var pick = PickFromPerkPool(commons, false);
    if (!String.IsNullOrEmpty(pick.ExclusiveGroup)) usedExclGroups.Add(pick.ExclusiveGroup);
    result.Add(new Card(Kind.Perk, pick.Id));
    return true;
   }
   if (rares.Count > 0) {
    var pick = PickFromPerkPool(rares, true);
    if (!String.IsNullOrEmpty(pick.ExclusiveGroup)) usedExclGroups.Add(pick.ExclusiveGroup);
    result.Add(new Card(Kind.Perk, pick.Id));
    return true;
   }
   if (uniques.Count > 0) {
    var pick = PickFromPerkPool(uniques, true);
    if (!String.IsNullOrEmpty(pick.ExclusiveGroup)) usedExclGroups.Add(pick.ExclusiveGroup);
    result.Add(new Card(Kind.Perk, pick.Id));
    return true;
   }
   return false;
  }

  // Prefer weapon perks (75% vs 25% general) in Rare/Unique buckets when both are available
  // so General Uniques/Rares do not drown out weapon-specific perks on 1-2 weapon builds.
  PerkDef PickFromPerkPool(List<PerkDef> pool, bool preferWeaponPerks) {
   if (!preferWeaponPerks || pool.Count <= 1) return pool[rng.Next(pool.Count)];
   var weaponPerks = new List<PerkDef>();
   var generalPerks = new List<PerkDef>();
   for (int i = 0; i < pool.Count; i++) {
    if (pool[i].Weapon != null) weaponPerks.Add(pool[i]);
    else generalPerks.Add(pool[i]);
   }
   if (weaponPerks.Count > 0 && generalPerks.Count > 0) {
    if (rng.NextDouble() < 0.75) return weaponPerks[rng.Next(weaponPerks.Count)];
    return generalPerks[rng.Next(generalPerks.Count)];
   }
   return pool[rng.Next(pool.Count)];
  }

  List<PerkDef> EligiblePool(Build b, Rarity rarity, List<Card> current, HashSet<string> excluded, HashSet<string> usedExclGroups) {
   var list = new List<PerkDef>();
   for (int i = 0; i < Perks.Count; i++) {
    var p = Perks[i];
    if (p.Rarity != rarity) continue;
    if (!b.Eligible(p)) continue;
    string key = "Perk:" + p.Id;
    if (excluded.Contains(key)) continue;
    if (!String.IsNullOrEmpty(p.ExclusiveGroup) && usedExclGroups.Contains(p.ExclusiveGroup)) continue;
    bool dup = false;
    for (int j = 0; j < current.Count; j++) {
     if (current[j].Kind == Kind.Perk && String.Equals(current[j].Id, p.Id, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
    }
    if (!dup) list.Add(p);
   }
   return list;
  }

  List<WeaponDef> EligibleWeaponPool(Build b, bool offensiveOnly, List<Card> current, HashSet<string> excluded) {
   var list = new List<WeaponDef>();
   for (int i = 0; i < Weapons.Count; i++) {
    var w = Weapons[i];
    if (b.Equipped(w.Id)) continue;
    if (offensiveOnly && !w.Offensive) continue;
    if (excluded.Contains("Weapon:" + w.Id)) continue;
    bool dup = false;
    for (int j = 0; j < current.Count; j++) {
     if (current[j].Kind == Kind.Weapon && String.Equals(current[j].Id, w.Id, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
    }
    if (!dup) list.Add(w);
   }
   return list;
  }

  bool AddWeapon(List<Card> result, Build b, bool offensiveOnly, HashSet<string> excluded) {
   var pool = EligibleWeaponPool(b, offensiveOnly, result, excluded);
   if (pool.Count == 0) return false;
   result.Add(new Card(Kind.Weapon, pool[rng.Next(pool.Count)].Id));
   return true;
  }

  void Shuffle(List<Card> list) {
   for (int i = list.Count - 1; i > 0; i--) {
    int j = rng.Next(i + 1);
    Card tmp = list[i];
    list[i] = list[j];
    list[j] = tmp;
   }
  }

  public bool Choose(Build b, Card c, int replace = -1) {
   if (b == null || c == null) return false;
   if (c.Kind == Kind.Perk) {
    var p = Catalog.Perk(c.Id);
    if (p == null || !b.Eligible(p)) return false;
    b.Levels[p.Id] = b.Level(p.Id) + 1;
    b.RecordPerkPicked(p.Id);
    b.TrimWeaponSlots();
    return true;
   }
   if (!Weapons.Any(w => String.Equals(w.Id, c.Id, StringComparison.OrdinalIgnoreCase)) || b.Equipped(c.Id)) return false;
   int maxSlots = b.MaxWeaponSlots;
   if (maxSlots <= 0) return false;
   if (b.Weapons.Count < maxSlots) {
    b.Weapons.Add(c.Id);
    return true;
   }
   if (replace < 0 || replace >= b.Weapons.Count) return false;
   b.Weapons[replace] = c.Id;
   return true;
  }

  public void ApplySnapshot(DraftSnapshot snap) {
   if (snap == null) return;
   Rounds = snap.Rounds;
   Goal = Math.Max(1, snap.Goal);
   Scores.Clear();
   foreach (var kv in snap.Scores) Scores[kv.Key] = kv.Value;
   Builds.Clear();
   foreach (var bs in snap.Builds) {
    var b = new Build(bs.Id, bs.Team);
    b.Credits = bs.Credits;
    b.Losses = bs.Losses;
    foreach (var kv in bs.Levels) {
     if (!String.IsNullOrEmpty(kv.Key) && kv.Value > 0) b.Levels[kv.Key] = kv.Value;
    }
    for (int pIdx = 0; pIdx < bs.PerkOrder.Count; pIdx++) {
     string pidStr = bs.PerkOrder[pIdx];
     if (b.Level(pidStr) > 0 && !b.PerkOrder.Contains(pidStr)) b.PerkOrder.Add(pidStr);
    }
    foreach (var kv in b.Levels.OrderBy(x => x.Key, StringComparer.Ordinal)) {
     if (kv.Value > 0 && !b.PerkOrder.Contains(kv.Key)) b.PerkOrder.Add(kv.Key);
    }
    int maxSlots = b.MaxWeaponSlots;
    foreach (var w in bs.Weapons) {
     if (!String.IsNullOrEmpty(w) && !b.Equipped(w) && b.Weapons.Count < maxSlots) b.Weapons.Add(w);
    }
    Builds[b.Id] = b;
    if (!Scores.ContainsKey(b.Team)) Scores[b.Team] = 0;
   }
  }

  public bool ApplySaveData(MatchSaveData save) {
   if (save == null || save.Builds.Count == 0) return false;
   Rounds = save.Round;
   Goal = Math.Max(1, save.Goal);
   Scores.Clear();
   foreach (var kv in save.Scores) Scores[kv.Key] = kv.Value;
   // Map saved builds onto currently connected player IDs by ID match first, then order
   var currentIds = Builds.Keys.OrderBy(x => x).ToList();
   foreach (var bs in save.Builds) {
    Build target;
    if (!Builds.TryGetValue(bs.Id, out target)) continue;
    target.Credits = Math.Min(DraftConfig.Settings.MaxRerolls, Math.Max(0, bs.Credits));
    target.Losses = Math.Max(0, bs.Losses);
    target.Levels.Clear();
    target.PerkOrder.Clear();
    foreach (var kv in bs.Levels) {
     if (Catalog.Perk(kv.Key) != null && kv.Value > 0) target.Levels[kv.Key] = kv.Value;
    }
    for (int pIdx = 0; pIdx < bs.PerkOrder.Count; pIdx++) {
     string pidStr = bs.PerkOrder[pIdx];
     if (target.Level(pidStr) > 0 && !target.PerkOrder.Contains(pidStr)) target.PerkOrder.Add(pidStr);
    }
    foreach (var kv in target.Levels.OrderBy(x => x.Key, StringComparer.Ordinal)) {
     if (kv.Value > 0 && !target.PerkOrder.Contains(kv.Key)) target.PerkOrder.Add(kv.Key);
    }
    target.Weapons.Clear();
    int maxSlots = target.MaxWeaponSlots;
    foreach (var w in bs.Weapons) {
     if (Weapons.Any(x => String.Equals(x.Id, w, StringComparison.OrdinalIgnoreCase)) && !target.Equipped(w) && target.Weapons.Count < maxSlots) {
      target.Weapons.Add(w);
     }
    }
    if (!Scores.ContainsKey(target.Team)) Scores[target.Team] = 0;
   }
   return currentIds.Count > 0;
  }
 }

 public sealed class BuildSnapshot {
  public int Id, Team, Credits, Losses;
  public List<string> Weapons = new List<string>();
  public Dictionary<string, int> Levels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
  public List<string> PerkOrder = new List<string>();
 }

 public sealed class DraftSnapshot {
  public int MatchId, StateSeq, Seed, Goal, Rounds, TurnId;
  public DraftPhase Phase;
  public byte ReadyMask;
  public sbyte HoveredIndex = -1;
  public sbyte PickedIndex = -1;
  public bool RevealWasInitial;
  public string RoundMessage = "";
  public Dictionary<int, int> Scores = new Dictionary<int, int>();
  public List<int> Queue = new List<int>();
  public List<Card> Cards = new List<Card>();
  public List<BuildSnapshot> Builds = new List<BuildSnapshot>();

  public static DraftSnapshot Capture(
   Engine match,
   int matchId,
   int stateSeq,
   DraftPhase phase,
   int turnId,
   IEnumerable<int> queue,
   IEnumerable<Card> cards,
   string roundMessage,
   byte readyMask,
   sbyte hoveredIndex,
   sbyte pickedIndex,
   bool revealWasInitial) {
   var s = new DraftSnapshot();
   s.MatchId = matchId;
   s.StateSeq = stateSeq;
   s.Phase = phase;
   s.TurnId = turnId;
   s.ReadyMask = readyMask;
   s.HoveredIndex = hoveredIndex;
   s.PickedIndex = pickedIndex;
   s.RevealWasInitial = revealWasInitial;
   s.RoundMessage = roundMessage ?? "";
   if (match != null) {
    s.Seed = match.Seed;
    s.Goal = match.Goal;
    s.Rounds = match.Rounds;
    foreach (var kv in match.Scores) s.Scores[kv.Key] = kv.Value;
    foreach (var b in match.Builds.Values.OrderBy(x => x.Id)) {
     var bs = new BuildSnapshot { Id = b.Id, Team = b.Team, Credits = b.Credits, Losses = b.Losses };
     foreach (var w in b.Weapons) bs.Weapons.Add(w);
     var ordered = b.OrderedPerkIds();
     for (int oi = 0; oi < ordered.Count; oi++) {
      string pk = ordered[oi];
      bs.PerkOrder.Add(pk);
      bs.Levels[pk] = b.Level(pk);
     }
     s.Builds.Add(bs);
    }
   }
   if (queue != null) foreach (var id in queue) s.Queue.Add(id);
   if (cards != null) foreach (var c in cards) s.Cards.Add(new Card(c.Kind, c.Id));
   return s;
  }
 }

 public sealed class HelloPacket {
  public byte ProtocolVersion;
  public string ModVersion;
  public bool Enabled;
  public int Goal;
 }

 public sealed class DraftActionPacket {
  public int MatchId, StateSeq, Arg1, Arg2;
  public DraftActionKind Kind;
 }

 public sealed class HoverPacket {
  public int MatchId, StateSeq;
  public sbyte HoveredIndex;
 }

 public sealed class RoundReachedPacket {
  public int MatchId, RoundNumber, WinnerTeam;
 }

 public sealed class StartRoundPacket {
  public int MatchId, RoundNumber;
  public byte LevelIndex, FrameBufferSize;
  public uint SimSeed;
  public DraftSnapshot Snapshot;
 }

 public static class DraftProtocol {
  public const byte Version = 2;
  public const int HeaderSize = 8;
  public const int MaxPacketSize = 3800;
  public static readonly byte[] Magic = { (byte)'B', (byte)'D', (byte)'R', (byte)'F' };

  public static bool IsVanillaSize(int size) {
   return size == 1 || size == 2 || size == 3 || size == 4 || size == 6 || size == 14 || size == 15 || size == 67 || size == 83 || size == 105;
  }

  public static byte[] Frame(DraftMsgType type, byte[] payload) {
   int len = payload == null ? 0 : payload.Length;
   int total = HeaderSize + len;
   while (IsVanillaSize(total)) total++;
   if (total > MaxPacketSize) throw new InvalidOperationException("Draft packet too large: " + total);
   byte[] buf = new byte[total];
   buf[0] = Magic[0]; buf[1] = Magic[1]; buf[2] = Magic[2]; buf[3] = Magic[3];
   buf[4] = Version; buf[5] = (byte)type;
   buf[6] = (byte)(len & 0xFF); buf[7] = (byte)((len >> 8) & 0xFF);
   if (len > 0) Buffer.BlockCopy(payload, 0, buf, HeaderSize, len);
   return buf;
  }

  public static bool TryUnframe(byte[] raw, int size, out DraftMsgType type, out byte[] payload) {
   type = 0; payload = null;
   if (raw == null || size < HeaderSize || size > raw.Length) return false;
   if (raw[0] != Magic[0] || raw[1] != Magic[1] || raw[2] != Magic[2] || raw[3] != Magic[3]) return false;
   if (raw[4] != Version) return false;
   int len = raw[6] | (raw[7] << 8);
   if (len < 0 || HeaderSize + len > size) return false;
   type = (DraftMsgType)raw[5];
   payload = new byte[len];
   if (len > 0) Buffer.BlockCopy(raw, HeaderSize, payload, 0, len);
   return true;
  }

  static void WriteStr(BinaryWriter w, string s) {
   byte[] b = Encoding.UTF8.GetBytes(s ?? "");
   w.Write((ushort)b.Length);
   if (b.Length > 0) w.Write(b);
  }

  static string ReadStr(BinaryReader r) {
   int len = r.ReadUInt16();
   if (len == 0) return "";
   return Encoding.UTF8.GetString(r.ReadBytes(len));
  }

  static void WriteWeaponRef(BinaryWriter w, string weaponId, List<WeaponDef> weapons) {
   int idx = -1;
   if (weapons != null) for (int i = 0; i < weapons.Count; i++) if (weapons[i].Id == weaponId) { idx = i; break; }
   if (idx >= 0 && idx < 255) { w.Write((byte)idx); } else { w.Write((byte)255); WriteStr(w, weaponId); }
  }

  static string ReadWeaponRef(BinaryReader r, List<WeaponDef> weapons) {
   byte idx = r.ReadByte();
   if (idx == 255) return ReadStr(r);
   return (weapons != null && idx < weapons.Count) ? weapons[idx].Id : "";
  }

  static void WritePerkRef(BinaryWriter w, string perkId) {
   int idx = Catalog.IndexOf(perkId);
   if (idx >= 0 && idx < 65535) { w.Write((ushort)idx); } else { w.Write((ushort)65535); WriteStr(w, perkId); }
  }

  static string ReadPerkRef(BinaryReader r) {
   ushort idx = r.ReadUInt16();
   if (idx == 65535) return ReadStr(r);
   return idx < Catalog.Perks.Count ? Catalog.Perks[idx].Id : "";
  }

  public static byte[] EncodeHello(HelloPacket p) {
   using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms)) {
    w.Write(p.ProtocolVersion); WriteStr(w, p.ModVersion); w.Write(p.Enabled); w.Write(p.Goal);
    return ms.ToArray();
   }
  }

  public static HelloPacket DecodeHello(byte[] data) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) {
    var p = new HelloPacket();
    p.ProtocolVersion = r.ReadByte(); p.ModVersion = ReadStr(r); p.Enabled = r.ReadBoolean(); p.Goal = r.ReadInt32();
    return p;
   }
  }

  public static byte[] EncodeHover(HoverPacket p) {
   using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms)) {
    w.Write(p.MatchId); w.Write(p.StateSeq); w.Write(p.HoveredIndex);
    return ms.ToArray();
   }
  }

  public static HoverPacket DecodeHover(byte[] data) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) {
    var p = new HoverPacket();
    p.MatchId = r.ReadInt32(); p.StateSeq = r.ReadInt32(); p.HoveredIndex = r.ReadSByte();
    return p;
   }
  }

  public static void WriteSnapshot(BinaryWriter w, DraftSnapshot s, List<WeaponDef> weapons) {
   w.Write(s.MatchId); w.Write(s.StateSeq); w.Write(s.Seed); w.Write((byte)Math.Min(255, s.Goal)); w.Write((ushort)s.Rounds);
   w.Write((byte)s.Phase); w.Write((sbyte)s.TurnId); w.Write(s.ReadyMask);
   w.Write(s.HoveredIndex); w.Write(s.PickedIndex); w.Write(s.RevealWasInitial);
   WriteStr(w, s.RoundMessage);
   w.Write((byte)s.Scores.Count);
   foreach (var kv in s.Scores.OrderBy(x => x.Key)) { w.Write((byte)kv.Key); w.Write((ushort)kv.Value); }
   w.Write((byte)s.Queue.Count);
   foreach (var id in s.Queue) w.Write((byte)id);
   w.Write((byte)s.Cards.Count);
   foreach (var c in s.Cards) {
    w.Write((byte)c.Kind);
    if (c.Kind == Kind.Weapon) WriteWeaponRef(w, c.Id, weapons); else WritePerkRef(w, c.Id);
   }
   w.Write((byte)s.Builds.Count);
   foreach (var b in s.Builds.OrderBy(x => x.Id)) {
    w.Write((byte)b.Id); w.Write((byte)b.Team); w.Write((ushort)b.Credits); w.Write((ushort)b.Losses);
    w.Write((byte)b.Weapons.Count);
    foreach (var wep in b.Weapons) WriteWeaponRef(w, wep, weapons);
    // Serialize perks in recency order (most recent first!) so online clients & spectators see identical recency sorting
    var orderedKeys = new List<string>();
    var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    for (int oi = 0; oi < b.PerkOrder.Count; oi++) {
     string pk = b.PerkOrder[oi];
     int lvl;
     if (b.Levels.TryGetValue(pk, out lvl) && lvl > 0 && seenKeys.Add(pk)) orderedKeys.Add(pk);
    }
    foreach (var kv in b.Levels.OrderBy(x => x.Key, StringComparer.Ordinal)) {
     if (kv.Value > 0 && seenKeys.Add(kv.Key)) orderedKeys.Add(kv.Key);
    }
    w.Write((ushort)orderedKeys.Count);
    for (int oi = 0; oi < orderedKeys.Count; oi++) {
     string pk = orderedKeys[oi];
     WritePerkRef(w, pk);
     w.Write((ushort)Math.Min(65535, Math.Max(0, b.Levels[pk])));
    }
   }
  }

  public static DraftSnapshot ReadSnapshot(BinaryReader r, List<WeaponDef> weapons) {
   var s = new DraftSnapshot();
   s.MatchId = r.ReadInt32(); s.StateSeq = r.ReadInt32(); s.Seed = r.ReadInt32(); s.Goal = r.ReadByte(); s.Rounds = r.ReadUInt16();
   s.Phase = (DraftPhase)r.ReadByte(); s.TurnId = r.ReadSByte(); s.ReadyMask = r.ReadByte();
   s.HoveredIndex = r.ReadSByte(); s.PickedIndex = r.ReadSByte(); s.RevealWasInitial = r.ReadBoolean();
   s.RoundMessage = ReadStr(r);
   int sc = r.ReadByte(); for (int i = 0; i < sc; i++) { int t = r.ReadByte(); int v = r.ReadUInt16(); s.Scores[t] = v; }
   int qc = r.ReadByte(); for (int i = 0; i < qc; i++) s.Queue.Add(r.ReadByte());
   int cc = r.ReadByte(); for (int i = 0; i < cc; i++) { Kind k = (Kind)r.ReadByte(); string id = k == Kind.Weapon ? ReadWeaponRef(r, weapons) : ReadPerkRef(r); s.Cards.Add(new Card(k, id)); }
   int bc = r.ReadByte();
   for (int i = 0; i < bc; i++) {
    var b = new BuildSnapshot(); b.Id = r.ReadByte(); b.Team = r.ReadByte(); b.Credits = r.ReadUInt16(); b.Losses = r.ReadUInt16();
    int wc = r.ReadByte(); for (int j = 0; j < wc; j++) b.Weapons.Add(ReadWeaponRef(r, weapons));
    int lc = r.ReadUInt16();
    for (int j = 0; j < lc; j++) {
     string pid = ReadPerkRef(r);
     int lvl = r.ReadUInt16();
     b.Levels[pid] = lvl;
     if (!String.IsNullOrEmpty(pid) && lvl > 0 && !b.PerkOrder.Contains(pid)) b.PerkOrder.Add(pid);
    }
    s.Builds.Add(b);
   }
   return s;
  }

  public static byte[] EncodeSnapshot(DraftSnapshot s, List<WeaponDef> weapons) {
   using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms)) { WriteSnapshot(w, s, weapons); return ms.ToArray(); }
  }

  public static DraftSnapshot DecodeSnapshot(byte[] data, List<WeaponDef> weapons) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) { return ReadSnapshot(r, weapons); }
  }

  public static byte[] EncodeAction(DraftActionPacket p) {
   using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms)) {
    w.Write(p.MatchId); w.Write(p.StateSeq); w.Write((byte)p.Kind); w.Write((sbyte)p.Arg1); w.Write((sbyte)p.Arg2);
    return ms.ToArray();
   }
  }

  public static DraftActionPacket DecodeAction(byte[] data) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) {
    var p = new DraftActionPacket();
    p.MatchId = r.ReadInt32(); p.StateSeq = r.ReadInt32(); p.Kind = (DraftActionKind)r.ReadByte(); p.Arg1 = r.ReadSByte(); p.Arg2 = r.ReadSByte();
    return p;
   }
  }

  public static byte[] EncodeRoundReached(RoundReachedPacket p) {
   using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms)) {
    w.Write(p.MatchId); w.Write((ushort)p.RoundNumber); w.Write((sbyte)p.WinnerTeam);
    return ms.ToArray();
   }
  }

  public static RoundReachedPacket DecodeRoundReached(byte[] data) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) {
    var p = new RoundReachedPacket();
    p.MatchId = r.ReadInt32(); p.RoundNumber = r.ReadUInt16(); p.WinnerTeam = r.ReadSByte();
    return p;
   }
  }

  public static byte[] EncodeStartRound(StartRoundPacket p, List<WeaponDef> weapons) {
   using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms)) {
    w.Write(p.MatchId); w.Write((ushort)p.RoundNumber); w.Write(p.LevelIndex); w.Write(p.FrameBufferSize); w.Write(p.SimSeed);
    WriteSnapshot(w, p.Snapshot, weapons);
    return ms.ToArray();
   }
  }

  public static StartRoundPacket DecodeStartRound(byte[] data, List<WeaponDef> weapons) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) {
    var p = new StartRoundPacket();
    p.MatchId = r.ReadInt32(); p.RoundNumber = r.ReadUInt16(); p.LevelIndex = r.ReadByte(); p.FrameBufferSize = r.ReadByte(); p.SimSeed = r.ReadUInt32();
    p.Snapshot = ReadSnapshot(r, weapons);
    return p;
   }
  }

  public static byte[] EncodeMatchId(int matchId) {
   using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms)) { w.Write(matchId); return ms.ToArray(); }
  }

  public static int DecodeMatchId(byte[] data) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) { return r.ReadInt32(); }
  }
 }
}
