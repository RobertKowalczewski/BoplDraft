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
  ForceStart = 4,
  SkipPick = 5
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
  ConfigSync = 10,
  SandboxBuildUpdate = 11
 }

 public sealed class Card {
  public Kind Kind;
  public string Id;
  // Optional targeted weapon (or "General") shown on Devil's Bargain cards with targeted Rare/Unique rewards
  public string RewardTarget;
  public Card(Kind kind, string id, string rewardTarget = null) { Kind = kind; Id = id; RewardTarget = rewardTarget ?? ""; }
  public string Key { get { return Kind + ":" + Id; } }
 }

 public sealed class Build {
  public const int BaseMaxWeapons = 3;
  public int Id;
  public int Team;
  public ulong SteamId;
  public int Credits;
  public int Losses;
  // End-of-match recap stats
  public int Kills;
  public int Deaths;
  public int PerksPicked;
  public int RerollsUsed;
  public int SkipsUsed;
  public int WeaponsPicked;
  public List<string> Weapons = new List<string>();
  public Dictionary<string, int> Levels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
  // Active Devil's Bargain remaining round counts (each starts at 6 + Soul Debt bonus and disappears at 0)
  public Dictionary<string, int> CurseRounds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
  // One-time guaranteed Rare/Unique targets for next draft ("" = any, "General" = General perk, or weapon name)
  public List<string> PendingGuaranteedTargets = new List<string>();
  public bool PendingGuaranteedRare { get { return PendingGuaranteedTargets.Count > 0; } }
  // True when Soul Debt was picked while Dark Temptation was already max tier (grants +1 offer slot & no weapons in draft)
  public bool SoulDebtUsedFallback;
  // Most-recently picked/upgraded perk IDs first (index 0 = newest)
  public List<string> PerkOrder = new List<string>();

  public int ActiveCurseCount() {
   int count = 0;
   foreach (var kv in Levels) {
    if (kv.Value <= 0) continue;
    var p = Catalog.Perk(kv.Key);
    if (p != null && p.IsNegative) count++;
   }
   return count;
  }

  public int CurseRemainingRounds(string id) {
   int rem;
   if (CurseRounds.TryGetValue(id, out rem) && rem > 0) return rem;
   return Level(id) > 0 ? Math.Max(1, DraftConfig.Settings.DevilsBargainDuration) : 0;
  }

  public int CurseDurationBonus() {
   return Level("neg_curse_extend") > 0 ? 2 : 0;
  }

  public bool SuppressWeaponsInDraft() {
   if (Level("neg_pogo") > 0) return true;
   if (Level("neg_ticking_fuse") > 0) return true;
   if (Level("neg_curse_extend") > 0 && SoulDebtUsedFallback) return true;
   return false;
  }

  public int ExtraOfferSlots() {
   int n = 0;
   foreach (var kv in Levels) {
    if (kv.Value <= 0) continue;
    var p = Catalog.Perk(kv.Key);
    if (p == null || !p.IsNegative) continue;
    if (p.CurseReward == CurseRewardKind.ExtraOfferSlot || p.CurseReward == CurseRewardKind.ExtraOfferAndNoWeapons) n++;
    else if (p.CurseReward == CurseRewardKind.DarkPactOrOfferNoWeapons && SoulDebtUsedFallback) n++;
   }
   return n;
  }

  public int ExtraPicksPerDraft() {
   int n = 0;
   foreach (var kv in Levels) {
    if (kv.Value <= 0) continue;
    var p = Catalog.Perk(kv.Key);
    if (p != null && p.IsNegative && p.CurseReward == CurseRewardKind.ExtraPick) n++;
   }
   return n;
  }

  public double CurseLuckMultiplier() {
   double mul = 1.0;
   foreach (var kv in Levels) {
    if (kv.Value <= 0) continue;
    var p = Catalog.Perk(kv.Key);
    if (p != null && p.IsNegative && (p.CurseReward == CurseRewardKind.DoubleLuck || p.CurseReward == CurseRewardKind.DoubleLuckAndReroll)) mul *= 2.0;
   }
   return mul;
  }

  public int BonusRerollsPerRound() {
   int n = 0;
   foreach (var kv in Levels) {
    if (kv.Value <= 0) continue;
    var p = Catalog.Perk(kv.Key);
    if (p != null && p.IsNegative && (p.CurseReward == CurseRewardKind.RerollPerRound || p.CurseReward == CurseRewardKind.DoubleLuckAndReroll)) n++;
   }
   return n;
  }

  public double DevilsBargainChancePercent() {
   double chance = DraftConfig.Settings.DevilsBargainBaseChance;
   int dpLvl = Level("gen_dark_pact");
   if (dpLvl > 0) {
    var dp = Catalog.Perk("gen_dark_pact");
    if (dp != null) chance += dp.ValueAtLevel(dpLvl);
   }
   return Math.Max(0.0, Math.Min(100.0, chance));
  }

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
   int curLvl = Level(p.Id);
   if (curLvl >= p.EffectiveMaxTier()) return false;
   if (HasExclusiveConflict(p)) return false;

   // Cursed perks that target a specific weapon cannot be offered when the player owns 0 weapons
   if (p.IsNegative && Weapons.Count == 0 &&
       (p.CurseReward == CurseRewardKind.AllChoicesChosenWeaponPrioritized ||
        p.CurseReward == CurseRewardKind.GuaranteedWeaponRareNoWeapons ||
        p.CurseReward == CurseRewardKind.GuaranteedWeaponRareNext)) {
    return false;
   }

   // Stop offering Long Dash once Mach Speed (infinite dash length) is owned
   if (String.Equals(p.Id, "dash_length", StringComparison.OrdinalIgnoreCase) && Level("dash_infinite") > 0) return false;

   // Precision Drive maxes out Push acceleration, turning, and rotation control -> stop offering those 3 Commons!
   if (Level("push_precision") > 0 &&
       (String.Equals(p.Id, "push_accel", StringComparison.OrdinalIgnoreCase) ||
        String.Equals(p.Id, "push_turn", StringComparison.OrdinalIgnoreCase) ||
        String.Equals(p.Id, "push_no_rot", StringComparison.OrdinalIgnoreCase))) {
    return false;
   }

   // Stop offering weapon size perks once max scale limit (3.0, i.e. +5 growth stages from base 1.0) is reached!
   if (p.Rarity == Rarity.Common && p.Unit == "stage" && p.Values[0] > 0.0) {
    double curStages = curLvl * p.Values[0];
    if (1.0 + 0.4 * curStages >= 3.0 - 1e-6) return false;
   }

   // Stop offering weapon cooldown reduction perks once 100% reduction (or 80% cap with Ethereal Form) is reached!
   if (p.Rarity == Rarity.Common && p.Unit == "%" && p.Values[0] < 0.0 && p.Id.EndsWith("_cd", StringComparison.OrdinalIgnoreCase)) {
    double curRed = Math.Abs(p.ValueAtLevel(curLvl));
    double cap = 100.0;
    if (String.Equals(p.Id, "invis_cd", StringComparison.OrdinalIgnoreCase) && Level("invis_invinc") > 0) {
     var invDef = Catalog.Perk("invis_invinc");
     cap = invDef != null ? Math.Abs(invDef.Val(0)) : 80.0;
    } else if (String.Equals(p.Id, "meteor_cd", StringComparison.OrdinalIgnoreCase) && Level("meteor_aim") > 0) {
     cap = 80.0;
    }
    if (curRed >= cap - 1e-6) return false;
    // If Focused Loadout already grants >=100% global cooldown reduction, weapon cooldown perks do nothing further
    int lessSlotLvl = Level("gen_less_slot");
    if (lessSlotLvl > 0) {
     var lsDef = Catalog.Perk("gen_less_slot");
     if (lsDef != null && Math.Abs(lsDef.ValueAtLevel(lessSlotLvl)) >= 100.0 - 1e-6) return false;
    }
   }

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
  public int Draws;
  public bool AllowClientSidedCurses = true;
  public float FastestRoundSeconds;
  public float LongestRoundSeconds;
  public float TotalMatchSeconds;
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

  public void RecordRoundDuration(float seconds) {
   if (seconds <= 0.05f || float.IsNaN(seconds) || float.IsInfinity(seconds)) return;
   TotalMatchSeconds += seconds;
   if (FastestRoundSeconds <= 0.05f || seconds < FastestRoundSeconds) FastestRoundSeconds = seconds;
   if (seconds > LongestRoundSeconds) LongestRoundSeconds = seconds;
  }

  public void EndRound(int? winner) {
   Rounds++;
   // Apply Devil's Bargain per-round rewards & decrement 6-round timers for all active curses
   foreach (var b in Builds.Values) {
    int bonusRerolls = b.BonusRerollsPerRound();
    if (bonusRerolls > 0) {
     b.Credits += bonusRerolls;
    }
    var toExpire = new List<string>();
    var activeCurses = new List<string>();
    foreach (var kv in b.Levels) {
     if (kv.Value <= 0) continue;
     var pd = Catalog.Perk(kv.Key);
     if (pd != null && pd.IsNegative) activeCurses.Add(kv.Key);
    }
    for (int ci = 0; ci < activeCurses.Count; ci++) {
     string cid = activeCurses[ci];
     int rem = b.CurseRemainingRounds(cid) - 1;
     if (rem <= 0) toExpire.Add(cid);
     else b.CurseRounds[cid] = rem;
    }
    for (int ei = 0; ei < toExpire.Count; ei++) {
     string cid = toExpire[ei];
     b.CurseRounds.Remove(cid);
     b.Levels.Remove(cid);
     b.PerkOrder.RemoveAll(x => String.Equals(x, cid, StringComparison.OrdinalIgnoreCase));
     if (String.Equals(cid, "neg_curse_extend", StringComparison.OrdinalIgnoreCase)) b.SoulDebtUsedFallback = false;
    }
   }
   if (!winner.HasValue) {
    Draws++;
    return;
   }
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

  public bool Reroll(Build b) {
   if (b == null || b.Credits < 1) return false;
   b.Credits--;
   b.RerollsUsed++;
   return true;
  }

  public void Skip(Build b) {
   if (b != null) {
    b.SkipsUsed++;
    b.PendingGuaranteedTargets.Clear();
   }
  }

  string PickRandomGuaranteedTarget(Build b) {
   var candidates = new List<string>();
   for (int i = 0; i < b.Weapons.Count; i++) {
    string w = b.Weapons[i];
    if (HasEligibleRareOrUniqueForTarget(b, w)) candidates.Add(w);
   }
   if (candidates.Count == 0) {
    if (b.Weapons.Count > 0) return b.Weapons[rng.Next(b.Weapons.Count)];
    return "";
   }
   return candidates[rng.Next(candidates.Count)];
  }

  bool HasEligibleRareOrUniqueForTarget(Build b, string target) {
   if (String.IsNullOrEmpty(target)) return false;
   for (int i = 0; i < Perks.Count; i++) {
    var p = Perks[i];
    if (p.Rarity != Rarity.Rare && p.Rarity != Rarity.Unique) continue;
    if (!String.Equals(p.Weapon, target, StringComparison.OrdinalIgnoreCase)) continue;
    if (b.Eligible(p)) return true;
   }
   return false;
  }

  bool PickWeaponPerkByRarity(List<Card> result, Build b, string weapon, Rarity rarity, HashSet<string> excluded, HashSet<string> usedExclGroups) {
   if (String.IsNullOrEmpty(weapon)) return false;
   var pool = new List<PerkDef>();
   for (int i = 0; i < Perks.Count; i++) {
    var p = Perks[i];
    if (p.Rarity != rarity) continue;
    if (!String.Equals(p.Weapon, weapon, StringComparison.OrdinalIgnoreCase)) continue;
    if (!b.Eligible(p)) continue;
    if (excluded.Contains("Perk:" + p.Id)) continue;
    if (!String.IsNullOrEmpty(p.ExclusiveGroup) && usedExclGroups.Contains(p.ExclusiveGroup)) continue;
    bool dup = false;
    for (int j = 0; j < result.Count; j++) {
     if (result[j].Kind == Kind.Perk && String.Equals(result[j].Id, p.Id, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
    }
    if (!dup) pool.Add(p);
   }
   if (pool.Count == 0) return false;
   var pick = pool[rng.Next(pool.Count)];
   if (!String.IsNullOrEmpty(pick.ExclusiveGroup)) usedExclGroups.Add(pick.ExclusiveGroup);
   result.Add(new Card(Kind.Perk, pick.Id));
   return true;
  }

  // Echolocation reward: pick for chosen weapon strictly prioritizing Unique -> Rare -> Common!
  bool PickPrioritizedWeaponPerk(List<Card> result, Build b, string weapon, HashSet<string> excluded, HashSet<string> usedExclGroups) {
   return PickWeaponPerkByRarity(result, b, weapon, Rarity.Unique, excluded, usedExclGroups) ||
          PickWeaponPerkByRarity(result, b, weapon, Rarity.Rare, excluded, usedExclGroups) ||
          PickWeaponPerkByRarity(result, b, weapon, Rarity.Common, excluded, usedExclGroups);
  }

  bool PickTargetedRareOrUnique(List<Card> result, Build b, string target, HashSet<string> excluded, HashSet<string> usedExclGroups) {
   if (String.IsNullOrEmpty(target)) {
    return PickWeightedSlot(result, b, excluded, usedExclGroups, 0.0, 1.0, 1.0, 0.0);
   }
   // Weapon-targeted curses MUST ONLY give perks for that specific weapon (never General perks!)
   var pool = new List<PerkDef>();
   for (int i = 0; i < Perks.Count; i++) {
    var p = Perks[i];
    if (p.Rarity != Rarity.Rare && p.Rarity != Rarity.Unique) continue;
    if (!String.Equals(p.Weapon, target, StringComparison.OrdinalIgnoreCase)) continue;
    if (!b.Eligible(p)) continue;
    if (excluded.Contains("Perk:" + p.Id)) continue;
    if (!String.IsNullOrEmpty(p.ExclusiveGroup) && usedExclGroups.Contains(p.ExclusiveGroup)) continue;
    bool dup = false;
    for (int j = 0; j < result.Count; j++) {
     if (result[j].Kind == Kind.Perk && String.Equals(result[j].Id, p.Id, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
    }
    if (!dup) pool.Add(p);
   }
   if (pool.Count == 0) return false;
   var pick = pool[rng.Next(pool.Count)];
   if (!String.IsNullOrEmpty(pick.ExclusiveGroup)) usedExclGroups.Add(pick.ExclusiveGroup);
   result.Add(new Card(Kind.Perk, pick.Id));
   return true;
  }

  public List<Card> Offer(Build b, bool initial, List<Card> previous = null) {
   int baseCount = Math.Max(1, DraftConfig.Settings.OfferCount);
   int targetCount = initial ? baseCount : (baseCount + b.ExtraOfferSlots());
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
   double luckMul = b.CurseLuckMultiplier();
   double wCommon = hasThreeOrFull ? s.Weight3W_Common : s.WeightLt3W_Common;
   double wRare = (hasThreeOrFull ? s.Weight3W_Rare : s.WeightLt3W_Rare) * luckMul;
   double wUnique = (hasThreeOrFull ? s.Weight3W_Unique : s.WeightLt3W_Unique) * luckMul;
   double wWeapon = (b.MaxWeaponSlots <= 0 || b.SuppressWeaponsInDraft()) ? 0.0 : (hasThreeOrFull ? s.Weight3W_Weapon : s.WeightLt3W_Weapon);

   int startSlot = 0;
   // Check for Echolocation's all-choices chosen weapon reward ("ALL:<Weapon>") first!
   string allChoicesWeapon = null;
   for (int gi = 0; gi < b.PendingGuaranteedTargets.Count; gi++) {
    string t = b.PendingGuaranteedTargets[gi];
    if (!String.IsNullOrEmpty(t) && t.StartsWith("ALL:", StringComparison.OrdinalIgnoreCase)) {
     allChoicesWeapon = t.Substring(4);
     break;
    }
   }
   if (!String.IsNullOrEmpty(allChoicesWeapon)) {
    while (startSlot < targetCount) {
     bool ok = PickPrioritizedWeaponPerk(result, b, allChoicesWeapon, excluded, usedExclGroups) ||
               PickPrioritizedWeaponPerk(result, b, allChoicesWeapon, any, usedExclGroups);
     if (!ok) break;
     startSlot++;
    }
   }

   // Fulfill any pending one-time guaranteed Rare/Unique targets (from Pogo Bopl, Toxic Wake, Simon Says, Bite-Sized)!
   for (int gi = 0; gi < b.PendingGuaranteedTargets.Count && startSlot < targetCount; gi++) {
    string target = b.PendingGuaranteedTargets[gi];
    if (!String.IsNullOrEmpty(target) && target.StartsWith("ALL:", StringComparison.OrdinalIgnoreCase)) continue;
    bool ok;
    if (!String.IsNullOrEmpty(target)) {
     // Weapon-targeted guarantee: ONLY pick Rare/Unique for that exact weapon (fallback to Common for that weapon, NEVER General!)
     ok = PickTargetedRareOrUnique(result, b, target, excluded, usedExclGroups) ||
          PickTargetedRareOrUnique(result, b, target, any, usedExclGroups) ||
          PickWeaponPerkByRarity(result, b, target, Rarity.Common, excluded, usedExclGroups) ||
          PickWeaponPerkByRarity(result, b, target, Rarity.Common, any, usedExclGroups);
    } else {
     ok = PickWeightedSlot(result, b, excluded, usedExclGroups, 0.0, wRare > 0 ? wRare : 1.0, wUnique > 0 ? wUnique : 1.0, 0.0) ||
          PickWeightedSlot(result, b, any, usedExclGroups, 0.0, wRare > 0 ? wRare : 1.0, wUnique > 0 ? wUnique : 1.0, 0.0);
    }
    if (ok) startSlot++;
   }

   // When all weapon slots are already filled, offer at most 1 weapon card per perk choice
   bool allSlotsFilled = b.MaxWeaponSlots > 0 && b.Weapons.Count >= b.MaxWeaponSlots;
   int weaponsOffered = 0;

   for (int slot = startSlot; slot < targetCount; slot++) {
    double slotWepWeight = (allSlotsFilled && weaponsOffered >= 1) ? 0.0 : wWeapon;
    int beforeCount = result.Count;
    if (!PickWeightedSlot(result, b, excluded, usedExclGroups, wCommon, wRare, wUnique, slotWepWeight)) {
     if (!PickWeightedSlot(result, b, any, usedExclGroups, wCommon, wRare, wUnique, slotWepWeight)) {
      break;
     }
    }
    if (result.Count > beforeCount && result[result.Count - 1].Kind == Kind.Weapon) weaponsOffered++;
   }

   Shuffle(result);

   // Devil's Bargain bonus card: 15% base chance (+Dark Temptation) to appear as an EXTRA card alongside normal choices
   double curseChance = b.DevilsBargainChancePercent() / 100.0;
   if (curseChance > 0.0 && rng.NextDouble() < curseChance) {
    var cursePool = EligibleCursePool(b, result, excluded);
    if (cursePool.Count == 0) cursePool = EligibleCursePool(b, result, any);
    if (cursePool.Count > 0) {
     var pickedCurse = cursePool[rng.Next(cursePool.Count)];
     string targetTag = "";
     if (pickedCurse.CurseReward == CurseRewardKind.GuaranteedWeaponRareNoWeapons ||
         pickedCurse.CurseReward == CurseRewardKind.GuaranteedWeaponRareNext) {
      targetTag = PickRandomGuaranteedTarget(b);
     }
     result.Add(new Card(Kind.Perk, pickedCurse.Id, targetTag));
    }
   }

   return result;
  }

  List<PerkDef> EligibleCursePool(Build b, List<Card> existing, HashSet<string> excluded) {
   var pool = new List<PerkDef>();
   for (int i = 0; i < Perks.Count; i++) {
    var p = Perks[i];
    if (p.Rarity != Rarity.Curse) continue;
    if (p.ClientOnly && !AllowClientSidedCurses) continue;
    if (!b.Eligible(p)) continue;
    string key = Kind.Perk + ":" + p.Id;
    if (excluded.Contains(key)) continue;
    bool dup = false;
    for (int j = 0; j < existing.Count; j++) {
     if (String.Equals(existing[j].Key, key, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
    }
    if (dup) continue;
    pool.Add(p);
   }
   return pool;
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
    b.PerksPicked++;
    b.RecordPerkPicked(p.Id);
    b.PendingGuaranteedTargets.Clear();
    if (p.IsNegative) {
     int baseDur = Math.Max(1, DraftConfig.Settings.DevilsBargainDuration);
     if (String.Equals(p.Id, "neg_curse_extend", StringComparison.OrdinalIgnoreCase)) {
      // Soul Debt: immediately add +2 rounds to all currently active OTHER negative perks!
      var otherCurseIds = b.CurseRounds.Keys.ToList();
      for (int ci = 0; ci < otherCurseIds.Count; ci++) {
       string oc = otherCurseIds[ci];
       if (!String.Equals(oc, p.Id, StringComparison.OrdinalIgnoreCase) && b.CurseRounds[oc] > 0) {
        b.CurseRounds[oc] = b.CurseRounds[oc] + 2;
       }
      }
      b.CurseRounds[p.Id] = baseDur;
      // Reward: +1 permanent level to Dark Temptation, or if max tier (3): +1 offer slot + no weapons in draft
      var dp = Catalog.Perk("gen_dark_pact");
      int curDp = b.Level("gen_dark_pact");
      if (dp != null && curDp < dp.EffectiveMaxTier()) {
       b.Levels[dp.Id] = curDp + 1;
       b.RecordPerkPicked(dp.Id);
       b.SoulDebtUsedFallback = false;
      } else {
       b.SoulDebtUsedFallback = true;
      }
     } else {
      b.CurseRounds[p.Id] = baseDur + b.CurseDurationBonus();
      if (p.CurseReward == CurseRewardKind.GuaranteedRareNext) {
       b.PendingGuaranteedTargets.Add("");
      } else if (p.CurseReward == CurseRewardKind.AllChoicesChosenWeaponPrioritized) {
       string chosenTarget = "";
       if (replace >= 0 && replace < b.Weapons.Count) chosenTarget = b.Weapons[replace];
       else if (!String.IsNullOrEmpty(c.RewardTarget)) chosenTarget = c.RewardTarget;
       else if (b.Weapons.Count > 0) chosenTarget = b.Weapons[0];
       if (!String.IsNullOrEmpty(chosenTarget)) b.PendingGuaranteedTargets.Add("ALL:" + chosenTarget);
      } else if (p.CurseReward == CurseRewardKind.GuaranteedWeaponRareNoWeapons ||
                 p.CurseReward == CurseRewardKind.GuaranteedWeaponRareNext) {
       string t = !String.IsNullOrEmpty(c.RewardTarget) ? c.RewardTarget : PickRandomGuaranteedTarget(b);
       if (!String.IsNullOrEmpty(t)) b.PendingGuaranteedTargets.Add(t);
      }
     }
    }
    b.TrimWeaponSlots();
    return true;
   }
   if (!Weapons.Any(w => String.Equals(w.Id, c.Id, StringComparison.OrdinalIgnoreCase)) || b.Equipped(c.Id)) return false;
   int maxSlots = b.MaxWeaponSlots;
   if (maxSlots <= 0) return false;
   b.PendingGuaranteedTargets.Clear();
   if (b.Weapons.Count < maxSlots) {
    b.Weapons.Add(c.Id);
    b.WeaponsPicked++;
    return true;
   }
   if (replace < 0 || replace >= b.Weapons.Count) return false;
   b.Weapons[replace] = c.Id;
   b.WeaponsPicked++;
   return true;
  }

  public void ApplySnapshot(DraftSnapshot snap) {
   if (snap == null) return;
   Rounds = snap.Rounds;
   Goal = Math.Max(1, snap.Goal);
   Draws = snap.Draws;
   FastestRoundSeconds = snap.FastestRoundSeconds;
   LongestRoundSeconds = snap.LongestRoundSeconds;
   TotalMatchSeconds = snap.TotalMatchSeconds;
   Scores.Clear();
   foreach (var kv in snap.Scores) Scores[kv.Key] = kv.Value;
   Builds.Clear();
   foreach (var bs in snap.Builds) {
    var b = new Build(bs.Id, bs.Team);
    b.Credits = bs.Credits;
    b.Losses = bs.Losses;
    b.Kills = bs.Kills;
    b.Deaths = bs.Deaths;
    b.PerksPicked = bs.PerksPicked;
    b.RerollsUsed = bs.RerollsUsed;
    b.SkipsUsed = bs.SkipsUsed;
    b.WeaponsPicked = bs.WeaponsPicked;
    b.SoulDebtUsedFallback = bs.SoulDebtUsedFallback;
    b.PendingGuaranteedTargets.Clear();
    if (bs.PendingGuaranteedTargets != null) {
     for (int gi = 0; gi < bs.PendingGuaranteedTargets.Count; gi++) b.PendingGuaranteedTargets.Add(bs.PendingGuaranteedTargets[gi] ?? "");
    }
    foreach (var kv in bs.Levels) {
     if (!String.IsNullOrEmpty(kv.Key) && kv.Value > 0) b.Levels[kv.Key] = kv.Value;
    }
    foreach (var kv in bs.CurseRounds) {
     if (!String.IsNullOrEmpty(kv.Key) && kv.Value > 0 && b.Level(kv.Key) > 0) b.CurseRounds[kv.Key] = kv.Value;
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
   if (save == null || save.Builds.Count == 0 || Builds.Count == 0) return false;
   Rounds = save.Round;
   Goal = Math.Max(1, save.Goal);
   Draws = save.Draws;
   FastestRoundSeconds = save.FastestRoundSeconds;
   LongestRoundSeconds = save.LongestRoundSeconds;
   TotalMatchSeconds = save.TotalMatchSeconds;

   // Map saved builds onto current builds:
   // 1. Exact SteamId match first (online multiplayer players keep their exact build even if lobby slot / player ID changes!)
   // 2. Exact player Id match next (local / offline fallback)
   // 3. Sorted order fallback for any remaining builds
   var remainingTargets = Builds.Keys.OrderBy(x => x).ToList();
   var remainingSaved = new List<BuildSnapshot>();
   var paired = new List<KeyValuePair<Build, BuildSnapshot>>();
   var unmatchedAfterSteam = new List<BuildSnapshot>();

   foreach (var bs in save.Builds.OrderBy(x => x.Id)) {
    Build steamMatch = null;
    if (bs.SteamId != 0UL) {
     for (int ti = 0; ti < remainingTargets.Count; ti++) {
      var cand = Builds[remainingTargets[ti]];
      if (cand.SteamId == bs.SteamId) { steamMatch = cand; break; }
     }
    }
    if (steamMatch != null) {
     paired.Add(new KeyValuePair<Build, BuildSnapshot>(steamMatch, bs));
     remainingTargets.Remove(steamMatch.Id);
    } else {
     unmatchedAfterSteam.Add(bs);
    }
   }

   for (int i = 0; i < unmatchedAfterSteam.Count; i++) {
    var bs = unmatchedAfterSteam[i];
    Build exact;
    if (Builds.TryGetValue(bs.Id, out exact) && remainingTargets.Contains(bs.Id)) {
     paired.Add(new KeyValuePair<Build, BuildSnapshot>(exact, bs));
     remainingTargets.Remove(bs.Id);
    } else {
     remainingSaved.Add(bs);
    }
   }
   for (int i = 0; i < remainingTargets.Count && i < remainingSaved.Count; i++) {
    paired.Add(new KeyValuePair<Build, BuildSnapshot>(Builds[remainingTargets[i]], remainingSaved[i]));
   }
   if (paired.Count == 0) return false;

   // Map saved team scores onto current active teams cleanly
   var teamScoreMap = new Dictionary<int, int>();
   for (int i = 0; i < paired.Count; i++) {
    var target = paired[i].Key;
    var bs = paired[i].Value;
    int savedScore;
    if (save.Scores.TryGetValue(bs.Team, out savedScore) && !teamScoreMap.ContainsKey(target.Team)) {
     teamScoreMap[target.Team] = Math.Max(0, savedScore);
    }
   }
   Scores.Clear();
   int maxLoadedScore = 0;
   foreach (var b in Builds.Values) {
    int sc;
    if (teamScoreMap.TryGetValue(b.Team, out sc)) Scores[b.Team] = sc;
    else if (save.Scores.TryGetValue(b.Team, out sc)) Scores[b.Team] = Math.Max(0, sc);
    else if (!Scores.ContainsKey(b.Team)) Scores[b.Team] = 0;
    if (Scores[b.Team] > maxLoadedScore) maxLoadedScore = Scores[b.Team];
   }
   if (maxLoadedScore >= Goal) Goal = maxLoadedScore + 1;

   for (int i = 0; i < paired.Count; i++) {
    var target = paired[i].Key;
    var bs = paired[i].Value;
    target.Credits = Math.Min(DraftConfig.Settings.MaxRerolls, Math.Max(0, bs.Credits));
    target.Losses = Math.Max(0, bs.Losses);
    target.Kills = Math.Max(0, bs.Kills);
    target.Deaths = Math.Max(0, bs.Deaths);
    target.PerksPicked = Math.Max(0, bs.PerksPicked);
    target.RerollsUsed = Math.Max(0, bs.RerollsUsed);
    target.SkipsUsed = Math.Max(0, bs.SkipsUsed);
    target.WeaponsPicked = Math.Max(0, bs.WeaponsPicked);
    target.SoulDebtUsedFallback = bs.SoulDebtUsedFallback;
    target.PendingGuaranteedTargets.Clear();
    if (bs.PendingGuaranteedTargets != null) {
     for (int gi = 0; gi < bs.PendingGuaranteedTargets.Count; gi++) target.PendingGuaranteedTargets.Add(bs.PendingGuaranteedTargets[gi] ?? "");
    }
    target.Levels.Clear();
    target.CurseRounds.Clear();
    target.PerkOrder.Clear();
    foreach (var kv in bs.Levels) {
     if (Catalog.Perk(kv.Key) != null && kv.Value > 0) target.Levels[kv.Key] = kv.Value;
    }
    foreach (var kv in bs.CurseRounds) {
     if (Catalog.Perk(kv.Key) != null && kv.Value > 0 && target.Level(kv.Key) > 0) target.CurseRounds[kv.Key] = kv.Value;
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
     var def = Weapons.FirstOrDefault(x => String.Equals(x.Id, w, StringComparison.OrdinalIgnoreCase));
     if (def != null && !target.Equipped(def.Id) && target.Weapons.Count < maxSlots) {
      target.Weapons.Add(def.Id);
     }
    }
   }
   return true;
  }

  public bool ApplySingleBuildSnapshot(BuildSnapshot bs) {
   if (bs == null) return false;
   Build target;
   if (!Builds.TryGetValue(bs.Id, out target) || target == null) return false;
   target.Levels.Clear();
   target.CurseRounds.Clear();
   target.PerkOrder.Clear();
   var orderedIds = new List<string>();
   var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   if (bs.PerkOrder != null) {
    for (int i = 0; i < bs.PerkOrder.Count; i++) {
     string pk = bs.PerkOrder[i];
     int lvl;
     if (!String.IsNullOrEmpty(pk) && bs.Levels != null && bs.Levels.TryGetValue(pk, out lvl) && lvl > 0 && seen.Add(pk)) {
      orderedIds.Add(pk);
     }
    }
   }
   if (bs.Levels != null) {
    foreach (var kv in bs.Levels.OrderBy(x => x.Key, StringComparer.Ordinal)) {
     if (!String.IsNullOrEmpty(kv.Key) && kv.Value > 0 && seen.Add(kv.Key)) orderedIds.Add(kv.Key);
    }
   }
   // Apply in reverse recency so newer perks win exclusive conflicts (same as Sandbox UI)
   for (int i = orderedIds.Count - 1; i >= 0; i--) {
    string pk = orderedIds[i];
    var perk = Catalog.Perk(pk);
    if (perk == null) continue;
    int maxTier = perk.EffectiveMaxTier();
    int lvl = Math.Min(maxTier, Math.Max(1, bs.Levels[pk]));
    if (!String.IsNullOrEmpty(perk.ExclusiveGroup)) {
     var toRemove = new List<string>();
     foreach (var kv in target.Levels) {
      var ep = Catalog.Perk(kv.Key);
      if (ep != null && ep.Id != perk.Id && ep.ExclusiveGroup == perk.ExclusiveGroup) toRemove.Add(kv.Key);
     }
     for (int r = 0; r < toRemove.Count; r++) {
      target.Levels.Remove(toRemove[r]);
      target.PerkOrder.RemoveAll(x => String.Equals(x, toRemove[r], StringComparison.OrdinalIgnoreCase));
     }
    }
    target.Levels[perk.Id] = lvl;
    if (perk.IsNegative) {
     int cr;
     target.CurseRounds[perk.Id] = (bs.CurseRounds != null && bs.CurseRounds.TryGetValue(perk.Id, out cr) && cr > 0) ? cr : Math.Max(1, DraftConfig.Settings.DevilsBargainDuration);
    }
    target.RecordPerkPicked(perk.Id);
   }
   target.Weapons.Clear();
   int maxSlots = target.MaxWeaponSlots;
   if (bs.Weapons != null) {
    for (int i = 0; i < bs.Weapons.Count; i++) {
     string w = bs.Weapons[i];
     var def = Weapons.FirstOrDefault(x => String.Equals(x.Id, w, StringComparison.OrdinalIgnoreCase));
     if (def != null && !target.Equipped(def.Id) && target.Weapons.Count < maxSlots) {
      target.Weapons.Add(def.Id);
     }
    }
   }
   return true;
  }
 }

 public sealed class BuildSnapshot {
  public int Id, Team, Credits, Losses;
  public ulong SteamId;
  public int Kills, Deaths, PerksPicked, RerollsUsed, SkipsUsed, WeaponsPicked;
  public List<string> Weapons = new List<string>();
  public Dictionary<string, int> Levels = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
  public Dictionary<string, int> CurseRounds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
  public List<string> PendingGuaranteedTargets = new List<string>();
  public bool PendingGuaranteedRare { get { return PendingGuaranteedTargets.Count > 0; } }
  public bool SoulDebtUsedFallback;
  public List<string> PerkOrder = new List<string>();

  public static BuildSnapshot FromBuild(Build b) {
   var bs = new BuildSnapshot();
   if (b == null) return bs;
   bs.Id = b.Id;
   bs.Team = b.Team;
   bs.SteamId = b.SteamId;
   bs.Credits = b.Credits;
   bs.Losses = b.Losses;
   bs.Kills = b.Kills;
   bs.Deaths = b.Deaths;
   bs.PerksPicked = b.PerksPicked;
   bs.RerollsUsed = b.RerollsUsed;
   bs.SkipsUsed = b.SkipsUsed;
   bs.WeaponsPicked = b.WeaponsPicked;
   bs.SoulDebtUsedFallback = b.SoulDebtUsedFallback;
   for (int i = 0; i < b.PendingGuaranteedTargets.Count; i++) bs.PendingGuaranteedTargets.Add(b.PendingGuaranteedTargets[i] ?? "");
   for (int i = 0; i < b.Weapons.Count; i++) bs.Weapons.Add(b.Weapons[i]);
   var ordered = b.OrderedPerkIds();
   for (int i = 0; i < ordered.Count; i++) {
    string pk = ordered[i];
    bs.PerkOrder.Add(pk);
    bs.Levels[pk] = b.Level(pk);
   }
   foreach (var kv in b.CurseRounds) {
    if (kv.Value > 0 && b.Level(kv.Key) > 0) bs.CurseRounds[kv.Key] = kv.Value;
   }
   return bs;
  }

  public BuildSnapshot Clone() {
   var c = new BuildSnapshot {
    Id = Id, Team = Team, SteamId = SteamId, Credits = Credits, Losses = Losses,
    Kills = Kills, Deaths = Deaths, PerksPicked = PerksPicked,
    RerollsUsed = RerollsUsed, SkipsUsed = SkipsUsed, WeaponsPicked = WeaponsPicked,
    SoulDebtUsedFallback = SoulDebtUsedFallback
   };
   for (int i = 0; i < PendingGuaranteedTargets.Count; i++) c.PendingGuaranteedTargets.Add(PendingGuaranteedTargets[i]);
   for (int i = 0; i < Weapons.Count; i++) c.Weapons.Add(Weapons[i]);
   foreach (var kv in Levels) c.Levels[kv.Key] = kv.Value;
   foreach (var kv in CurseRounds) c.CurseRounds[kv.Key] = kv.Value;
   for (int i = 0; i < PerkOrder.Count; i++) c.PerkOrder.Add(PerkOrder[i]);
   return c;
  }
 }

 public sealed class DraftSnapshot {
  public int MatchId, StateSeq, Seed, Goal, Rounds, TurnId, Draws;
  public float FastestRoundSeconds, LongestRoundSeconds, TotalMatchSeconds;
  public DraftPhase Phase;
  public byte ReadyMask;
  public sbyte HoveredIndex = -1;
  public sbyte PickedIndex = -1;
  public bool RevealWasInitial;
  public bool SandboxMode;
  public bool SandboxNoCooldowns;
  public byte PicksRemaining = 1;
  public byte PicksTotal = 1;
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
    s.Draws = match.Draws;
    s.FastestRoundSeconds = match.FastestRoundSeconds;
    s.LongestRoundSeconds = match.LongestRoundSeconds;
    s.TotalMatchSeconds = match.TotalMatchSeconds;
    foreach (var kv in match.Scores) s.Scores[kv.Key] = kv.Value;
    foreach (var b in match.Builds.Values.OrderBy(x => x.Id)) {
     s.Builds.Add(BuildSnapshot.FromBuild(b));
    }
   }
   if (queue != null) foreach (var id in queue) s.Queue.Add(id);
   if (cards != null) foreach (var c in cards) s.Cards.Add(new Card(c.Kind, c.Id, c.RewardTarget));
   return s;
  }
 }

 public sealed class HelloPacket {
  public byte ProtocolVersion;
  public string ModVersion;
  public bool Enabled;
  public int Goal;
  public bool SandboxMode;
 }

 public sealed class SandboxBuildPacket {
  public int MatchId;
  public BuildSnapshot Build;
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
  public bool IsRestart;
  public DraftSnapshot Snapshot;
 }

 public static class DraftProtocol {
  public const byte Version = 6;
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
    w.Write(p.ProtocolVersion); WriteStr(w, p.ModVersion); w.Write(p.Enabled); w.Write(p.Goal); w.Write(p.SandboxMode);
    return ms.ToArray();
   }
  }

  public static HelloPacket DecodeHello(byte[] data) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) {
    var p = new HelloPacket();
    p.ProtocolVersion = r.ReadByte(); p.ModVersion = ReadStr(r); p.Enabled = r.ReadBoolean(); p.Goal = r.ReadInt32();
    p.SandboxMode = ms.Position < ms.Length && r.ReadBoolean();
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

  static void WriteBuildSnapshot(BinaryWriter w, BuildSnapshot b, List<WeaponDef> weapons) {
   w.Write((byte)b.Id); w.Write((byte)b.Team); w.Write((ushort)b.Credits); w.Write((ushort)b.Losses);
   w.Write((ushort)Math.Max(0, b.Kills)); w.Write((ushort)Math.Max(0, b.Deaths));
   w.Write((ushort)Math.Max(0, b.PerksPicked)); w.Write((ushort)Math.Max(0, b.RerollsUsed));
   w.Write((ushort)Math.Max(0, b.SkipsUsed)); w.Write((ushort)Math.Max(0, b.WeaponsPicked));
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
   w.Write(b.SoulDebtUsedFallback);
   w.Write((byte)Math.Min(255, b.PendingGuaranteedTargets.Count));
   for (int gi = 0; gi < b.PendingGuaranteedTargets.Count && gi < 255; gi++) {
    WriteStr(w, b.PendingGuaranteedTargets[gi] ?? "");
   }
   var curseEntries = b.CurseRounds.Where(kv => kv.Value > 0).OrderBy(kv => kv.Key, StringComparer.Ordinal).ToList();
   w.Write((byte)Math.Min(255, curseEntries.Count));
   for (int ci = 0; ci < curseEntries.Count && ci < 255; ci++) {
    WritePerkRef(w, curseEntries[ci].Key);
    w.Write((byte)Math.Min(255, curseEntries[ci].Value));
   }
  }

  static BuildSnapshot ReadBuildSnapshot(BinaryReader r, List<WeaponDef> weapons) {
   var b = new BuildSnapshot();
   b.Id = r.ReadByte(); b.Team = r.ReadByte(); b.Credits = r.ReadUInt16(); b.Losses = r.ReadUInt16();
   b.Kills = r.ReadUInt16(); b.Deaths = r.ReadUInt16();
   b.PerksPicked = r.ReadUInt16(); b.RerollsUsed = r.ReadUInt16();
   b.SkipsUsed = r.ReadUInt16(); b.WeaponsPicked = r.ReadUInt16();
   int wc = r.ReadByte(); for (int j = 0; j < wc; j++) b.Weapons.Add(ReadWeaponRef(r, weapons));
   int lc = r.ReadUInt16();
   for (int j = 0; j < lc; j++) {
    string pid = ReadPerkRef(r);
    int lvl = r.ReadUInt16();
    b.Levels[pid] = lvl;
    if (!String.IsNullOrEmpty(pid) && lvl > 0 && !b.PerkOrder.Contains(pid)) b.PerkOrder.Add(pid);
   }
   b.SoulDebtUsedFallback = r.ReadBoolean();
   int gc = r.ReadByte();
   for (int j = 0; j < gc; j++) b.PendingGuaranteedTargets.Add(ReadStr(r));
   int cc = r.ReadByte();
   for (int j = 0; j < cc; j++) {
    string cid = ReadPerkRef(r);
    int rem = r.ReadByte();
    if (!String.IsNullOrEmpty(cid) && rem > 0) b.CurseRounds[cid] = rem;
   }
   return b;
  }

  public static byte[] EncodeSandboxBuild(SandboxBuildPacket p, List<WeaponDef> weapons) {
   using (var ms = new MemoryStream()) using (var w = new BinaryWriter(ms)) {
    w.Write(p.MatchId);
    WriteBuildSnapshot(w, p.Build ?? new BuildSnapshot(), weapons);
    return ms.ToArray();
   }
  }

  public static SandboxBuildPacket DecodeSandboxBuild(byte[] data, List<WeaponDef> weapons) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) {
    var p = new SandboxBuildPacket();
    p.MatchId = r.ReadInt32();
    p.Build = ReadBuildSnapshot(r, weapons);
    return p;
   }
  }

  public static void WriteSnapshot(BinaryWriter w, DraftSnapshot s, List<WeaponDef> weapons) {
   w.Write(s.MatchId); w.Write(s.StateSeq); w.Write(s.Seed); w.Write((byte)Math.Min(255, s.Goal)); w.Write((ushort)s.Rounds);
   w.Write((ushort)Math.Max(0, s.Draws));
   w.Write(s.FastestRoundSeconds); w.Write(s.LongestRoundSeconds); w.Write(s.TotalMatchSeconds);
   w.Write((byte)s.Phase); w.Write((sbyte)s.TurnId); w.Write(s.ReadyMask);
   w.Write(s.HoveredIndex); w.Write(s.PickedIndex); w.Write(s.RevealWasInitial);
   w.Write(s.SandboxMode); w.Write(s.SandboxNoCooldowns);
   w.Write(s.PicksRemaining); w.Write(s.PicksTotal);
   WriteStr(w, s.RoundMessage);
   w.Write((byte)s.Scores.Count);
   foreach (var kv in s.Scores.OrderBy(x => x.Key)) { w.Write((byte)kv.Key); w.Write((ushort)kv.Value); }
   w.Write((byte)s.Queue.Count);
   foreach (var id in s.Queue) w.Write((byte)id);
   w.Write((byte)s.Cards.Count);
   foreach (var c in s.Cards) {
    w.Write((byte)c.Kind);
    if (c.Kind == Kind.Weapon) WriteWeaponRef(w, c.Id, weapons); else WritePerkRef(w, c.Id);
    WriteStr(w, c.RewardTarget ?? "");
   }
   w.Write((byte)s.Builds.Count);
   foreach (var b in s.Builds.OrderBy(x => x.Id)) {
    WriteBuildSnapshot(w, b, weapons);
   }
  }

  public static DraftSnapshot ReadSnapshot(BinaryReader r, List<WeaponDef> weapons) {
   var s = new DraftSnapshot();
   s.MatchId = r.ReadInt32(); s.StateSeq = r.ReadInt32(); s.Seed = r.ReadInt32(); s.Goal = r.ReadByte(); s.Rounds = r.ReadUInt16();
   s.Draws = r.ReadUInt16();
   s.FastestRoundSeconds = r.ReadSingle(); s.LongestRoundSeconds = r.ReadSingle(); s.TotalMatchSeconds = r.ReadSingle();
   s.Phase = (DraftPhase)r.ReadByte(); s.TurnId = r.ReadSByte(); s.ReadyMask = r.ReadByte();
   s.HoveredIndex = r.ReadSByte(); s.PickedIndex = r.ReadSByte(); s.RevealWasInitial = r.ReadBoolean();
   s.SandboxMode = r.ReadBoolean(); s.SandboxNoCooldowns = r.ReadBoolean();
   s.PicksRemaining = Math.Max((byte)1, r.ReadByte()); s.PicksTotal = Math.Max((byte)1, r.ReadByte());
   s.RoundMessage = ReadStr(r);
   int sc = r.ReadByte(); for (int i = 0; i < sc; i++) { int t = r.ReadByte(); int v = r.ReadUInt16(); s.Scores[t] = v; }
   int qc = r.ReadByte(); for (int i = 0; i < qc; i++) s.Queue.Add(r.ReadByte());
   int cc = r.ReadByte(); for (int i = 0; i < cc; i++) { Kind k = (Kind)r.ReadByte(); string id = k == Kind.Weapon ? ReadWeaponRef(r, weapons) : ReadPerkRef(r); string rt = ReadStr(r); s.Cards.Add(new Card(k, id, rt)); }
   int bc = r.ReadByte();
   for (int i = 0; i < bc; i++) {
    s.Builds.Add(ReadBuildSnapshot(r, weapons));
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
    w.Write(p.IsRestart);
    WriteSnapshot(w, p.Snapshot, weapons);
    return ms.ToArray();
   }
  }

  public static StartRoundPacket DecodeStartRound(byte[] data, List<WeaponDef> weapons) {
   using (var ms = new MemoryStream(data)) using (var r = new BinaryReader(ms)) {
    var p = new StartRoundPacket();
    p.MatchId = r.ReadInt32(); p.RoundNumber = r.ReadUInt16(); p.LevelIndex = r.ReadByte(); p.FrameBufferSize = r.ReadByte(); p.SimSeed = r.ReadUInt32();
    p.IsRestart = r.ReadBoolean();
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
