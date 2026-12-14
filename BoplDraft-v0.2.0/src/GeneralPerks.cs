using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UObj = UnityEngine.Object;

namespace BoplDraft {
 internal static class GeneralPerks {
  static readonly FieldInfo PhyJumpField = AccessTools.Field(typeof(PlayerPhysics), "jumpStrength");
  static readonly FieldInfo PhyMaxSpeedField = AccessTools.Field(typeof(PlayerPhysics), "maxSpeed");
  static readonly FieldInfo PhyAccelField = AccessTools.Field(typeof(PlayerPhysics), "accel");
  static readonly FieldInfo PhyAirAccelField = AccessTools.Field(typeof(PlayerPhysics), "airAccel");
  static readonly FieldInfo PhyGravField = AccessTools.Field(typeof(PlayerPhysics), "gravity_accel");
  static readonly FieldInfo PhyGravModField = AccessTools.Field(typeof(PlayerPhysics), "gravity_modifier");
  static readonly FieldInfo PhyBodyField = AccessTools.Field(typeof(PlayerPhysics), "body");
  static readonly FieldInfo PhyPlayerIdField = AccessTools.Field(typeof(PlayerPhysics), "playerIdHolder");
  static readonly FieldInfo ColBodyField = AccessTools.Field(typeof(PlayerCollision), "body");
  static readonly FieldInfo ColPhysicsField = AccessTools.Field(typeof(PlayerCollision), "physics");
  static readonly FieldInfo ColSquishOffsetField = AccessTools.Field(typeof(PlayerCollision), "platformSquishPointOffset");
  static readonly FieldInfo ColIsSquishableField = AccessTools.Field(typeof(PlayerCollision), "isSquishable");
  static readonly FieldInfo SaIdHolderF = AccessTools.Field(typeof(SpriteAnimator), "idHolder");
  static readonly FieldInfo SaNextAnimF = AccessTools.Field(typeof(SpriteAnimator), "nextAnim");
  static readonly FieldInfo SaSwappedF = AccessTools.Field(typeof(SpriteAnimator), "swappedAnim");
  static readonly FieldInfo SaCallbackF = AccessTools.Field(typeof(SpriteAnimator), "animationSwappedCallBack");
  static readonly FieldInfo SaCurAnimF = AccessTools.Field(typeof(SpriteAnimator), "currentAnim");
  static readonly FieldInfo BowIsLoadingF = AccessTools.Field(typeof(BowTransform), "isLoading");
  static readonly FieldInfo TiInLoopF = AccessTools.Field(typeof(ThrowItem2), "isInLoop");
  static readonly FieldInfo MetStateF = AccessTools.Field(typeof(MeteorSmash), "state");
  static readonly FieldInfo RollChargingF = AccessTools.Field(typeof(Roll), "isCharging");
  static readonly FieldInfo CastIsCastingF = AccessTools.Field(typeof(CastSpell), "isCastingSpell");
  static readonly FieldInfo BeamStateF = AccessTools.Field(typeof(Beam), "state");
  static readonly FieldInfo PlatStateF = AccessTools.Field(typeof(PlatformTransform), "state");
  static readonly FieldInfo SpikeHbF = AccessTools.Field(typeof(SpikeAttack), "hitbox");
  static readonly Dictionary<int, Fix> BaseMaxSpeed = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseJumpStr = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseGravAccel = new Dictionary<int, Fix>();

  public static void InstallPatches(Harmony h) {
   h.Patch(AccessTools.Method(typeof(SlimeController), "Spawn"), null, new HarmonyMethod(typeof(GeneralPerks), "SlimeSpawnPostfix"));
   h.Patch(AccessTools.Method(typeof(SlimeController), "UpdateSim"), new HarmonyMethod(typeof(GeneralPerks), "SlimeUpdatePrefix"), new HarmonyMethod(typeof(GeneralPerks), "SlimeUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(SlimeController), "isAbilityCastable"), null, new HarmonyMethod(typeof(GeneralPerks), "SlimeCastablePostfix"));
   h.Patch(AccessTools.Method(typeof(SlimeController), "EnterAbility"), new HarmonyMethod(typeof(GeneralPerks), "SlimeEnterAbilityPrefix"), null);
   h.Patch(AccessTools.Method(typeof(SpriteAnimator), "UpdateSim"), null, new HarmonyMethod(typeof(GeneralPerks), "FastAnimUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(PlayerPhysics), "AttachToGround"), null, new HarmonyMethod(typeof(GeneralPerks), "AttachToGroundPostfix"));
   h.Patch(AccessTools.Method(typeof(PlayerPhysics), "AddGravityFactor"), new HarmonyMethod(typeof(GeneralPerks), "AddGravityPrefix"), null);
   h.Patch(AccessTools.Method(typeof(PlayerPhysics), "Jump"), new HarmonyMethod(typeof(GeneralPerks), "JumpPrefix"), null);
   h.Patch(AccessTools.Method(typeof(PlayerPhysics), "Move"), new HarmonyMethod(typeof(GeneralPerks), "MovePrefix"), null);
   h.Patch(AccessTools.Method(typeof(PlayerPhysics), "AirealMovement"), new HarmonyMethod(typeof(GeneralPerks), "AirMovePrefix"), null);
   h.Patch(AccessTools.Method(typeof(Ability), "GetCooldown"), null, new HarmonyMethod(typeof(GeneralPerks), "CooldownPostfix"));
   h.Patch(AccessTools.Method(typeof(InstantAbility), "GetCooldown"), null, new HarmonyMethod(typeof(GeneralPerks), "CooldownPostfix"));
   h.Patch(AccessTools.Method(typeof(AbilityReadyIndicator), "SetCooldownProgress"), new HarmonyMethod(typeof(GeneralPerks), "CooldownProgressPrefix"), null);
   h.Patch(AccessTools.Method(typeof(Player), "Kill"), null, new HarmonyMethod(typeof(GeneralPerks), "PlayerKillPostfix"));
   h.Patch(AccessTools.Method(typeof(PlayerCollision), "KillPlayerOnCollision"), new HarmonyMethod(typeof(GeneralPerks), "CollisionInvulnSquishPrefix"), null);
   h.Patch(AccessTools.Method(typeof(PlayerCollision), "killPlayer"), new HarmonyMethod(typeof(GeneralPerks), "SpawnInvulnKillGuardPrefix"), null);
   // Block clicking inside F9 Sandbox Editor from casting abilities (both Local & Online Sandbox!)
   h.Patch(AccessTools.Method(typeof(InputUpdater), "OnAbility0"), new HarmonyMethod(typeof(GeneralPerks), "SandboxBlockAbilityInputPrefix"), null);
   h.Patch(AccessTools.Method(typeof(InputUpdater), "OnAbility1"), new HarmonyMethod(typeof(GeneralPerks), "SandboxBlockAbilityInputPrefix"), null);
   h.Patch(AccessTools.Method(typeof(InputUpdater), "OnAbility2"), new HarmonyMethod(typeof(GeneralPerks), "SandboxBlockAbilityInputPrefix"), null);
  }

  public static bool SandboxBlockAbilityInputPrefix() {
   return !DraftUI.IsSandboxEditorOpen;
  }

  public static void ResetPhysicsCache() {
   BaseMaxSpeed.Clear();
   BaseJumpStr.Clear();
   BaseGravAccel.Clear();
  }

  static void EnsureBaseStats(PlayerPhysics phy) {
   int id = phy.GetInstanceID();
   if (!BaseMaxSpeed.ContainsKey(id)) {
    BaseMaxSpeed[id] = (Fix)PhyMaxSpeedField.GetValue(phy);
    BaseJumpStr[id] = (Fix)PhyJumpField.GetValue(phy);
    BaseGravAccel[id] = (Fix)PhyGravField.GetValue(phy);
   }
  }

  static Fix PhyJumpStr(PlayerPhysics phy) { return (Fix)PhyJumpField.GetValue(phy); }
  static int PhyPlayerId(PlayerPhysics phy) {
   if (PhyPlayerIdField == null || phy == null) return 0;
   var holder = PhyPlayerIdField.GetValue(phy) as IPlayerIdHolder;
   return holder != null ? holder.GetPlayerId() : 0;
  }

  // Dynamic movement speed: General Move Speed * Invisibility Phantom Sprint * Platform Home Turf * Push Sticky Slow * Megalophobia * Drowsy/Bluetooth freeze
  static Fix ComputeDynamicSpeedMultiplier(PlayerPhysics phy, int playerId) {
   if (PerkRuntime.DrowsyTimers.ContainsKey(playerId)) return Fix.Zero;
   if (PerkRuntime.BluetoothControllingPlayers.Contains(playerId) && !PerkRuntime.Has(playerId, "missile_move")) return Fix.Zero;

   double mult = PerkRuntime.IncreaseMul(playerId, "gen_move_speed");
   // Weighted Tether Rare (Grappling Hook): slowed 50%/65%/80% while hooked and for 2s after release!
   if (PerkRuntime.HookSlowTimers.ContainsKey(playerId)) {
    double slowPct;
    if (PerkRuntime.HookSlowPct.TryGetValue(playerId, out slowPct) && slowPct > 0.0) {
     mult *= Math.Max(0.05, 1.0 - slowPct / 100.0);
    }
   }
   var hookBody = PhyBodyField != null ? PhyBodyField.GetValue(phy) as PlayerBody : null;
   if (hookBody != null && hookBody.ropeBody != null && hookBody.ropeBody.enabled) {
    int hOwner;
    if (PerkRuntime.HookOwnerByRopeIdx.TryGetValue(hookBody.ropeBody.indexInArray, out hOwner) && hOwner != playerId && PerkRuntime.Has(hOwner, "hook_slow")) {
     double sp = PerkRuntime.Val(hOwner, "hook_slow");
     PerkRuntime.HookSlowPct[playerId] = Math.Max(PerkRuntime.HookSlowPct.ContainsKey(playerId) ? PerkRuntime.HookSlowPct[playerId] : 0.0, sp);
     PerkRuntime.HookSlowTimers[playerId] = (Fix)2L;
     mult *= Math.Max(0.05, 1.0 - sp / 100.0);
    }
   }
   if (PerkRuntime.IsPlayerInvisible(playerId)) {
    mult *= PerkRuntime.IncreaseMul(playerId, "invis_speed");
   }
   var ground = phy.getAttachedGround();
   if (ground != null && !ground.IsDestroyed) {
    int rrId = ground.GetInstanceID();
    int platOwner;
    if (PerkRuntime.PlatformOwnerByRR.TryGetValue(rrId, out platOwner) && platOwner == playerId) {
     mult *= PerkRuntime.IncreaseMul(playerId, "plat_home_buff");
    }
   }

   // Megalophobia Rare (Shrink Ray): players smaller than a Megalophobia owner slow linearly from 0% at edge to 80%/90%/100% at center!
   var ph = PlayerHandler.Get();
   if (ph != null) {
    var me = ph.GetPlayer(playerId);
    var body = PhyBodyField != null ? PhyBodyField.GetValue(phy) as PlayerBody : null;
    if (me != null && body != null) {
     Vec2 myPos = body.position;
     var list = ph.PlayerList();
     for (int i = 0; i < list.Count; i++) {
      var other = list[i];
      if (other == null || !other.IsAlive || other.Id == playerId || !PerkRuntime.AreEnemies(playerId, other.Id)) continue;
      int megaLvl = PerkRuntime.Level(other.Id, "shrink_mega");
      if (megaLvl <= 0) continue;
      if (me.Scale >= other.Scale - (Fix)0.04) continue;
      double baseRad = 11.0 * (1.0 + 0.2 * (megaLvl - 1)); // T1: 100%, T2: 120%, T3: 140% (~dash length)
      double dist = (double)Vec2.Distance(myPos, other.Position);
      if (dist < baseRad) {
       double t = 1.0 - (dist / baseRad);
       double maxSlow = PerkRuntime.Val(other.Id, "shrink_mega") / 100.0; // 0.80, 0.90, 1.00
       double factor = Math.Max(0.0, 1.0 - t * maxSlow);
       mult *= factor;
      }
     }
    }
   }

   return PerkRuntime.FixFromDouble(mult);
  }

  // Dynamic jump multiplier: General Jump Height * Platform Home Turf
  static Fix ComputeDynamicJumpMultiplier(PlayerPhysics phy, int playerId) {
   double mult = PerkRuntime.IncreaseMul(playerId, "gen_jump_height");
   var ground = phy.getAttachedGround();
   if (ground != null && !ground.IsDestroyed) {
    int platOwner;
    if (PerkRuntime.PlatformOwnerByRR.TryGetValue(ground.GetInstanceID(), out platOwner) && platOwner == playerId) {
     mult *= PerkRuntime.IncreaseMul(playerId, "plat_home_buff");
    }
   }
   return PerkRuntime.FixFromDouble(mult);
  }

  public static void MovePrefix(PlayerPhysics __instance) {
   if (!Plugin.Active || __instance == null) return;
   int pid = PhyPlayerId(__instance);
   if (pid <= 0) return;
   EnsureBaseStats(__instance);
   Fix baseSpd = BaseMaxSpeed[__instance.GetInstanceID()];
   Fix mult = ComputeDynamicSpeedMultiplier(__instance, pid);
   PhyMaxSpeedField.SetValue(__instance, baseSpd * mult);
   if (mult <= (Fix)0.05) {
    var body = PhyBodyField != null ? PhyBodyField.GetValue(__instance) as PlayerBody : null;
    if (body != null) body.selfImposedVelocity = Vec2.zero;
   }
  }

  public static void AirMovePrefix(PlayerPhysics __instance) {
   if (!Plugin.Active || __instance == null) return;
   int pid = PhyPlayerId(__instance);
   if (pid <= 0) return;
   EnsureBaseStats(__instance);
   Fix baseSpd = BaseMaxSpeed[__instance.GetInstanceID()];
   Fix mult = ComputeDynamicSpeedMultiplier(__instance, pid);
   PhyMaxSpeedField.SetValue(__instance, baseSpd * mult);
   if (mult <= (Fix)0.05) {
    var body = PhyBodyField != null ? PhyBodyField.GetValue(__instance) as PlayerBody : null;
    if (body != null) body.selfImposedVelocity = new Vec2(Fix.Zero, body.selfImposedVelocity.y);
   }
  }

  public static bool JumpPrefix(PlayerPhysics __instance) {
   if (!Plugin.Active || __instance == null) return true;
   int pid = PhyPlayerId(__instance);
   if (pid <= 0) return true;
   if (PerkRuntime.DrowsyTimers.ContainsKey(pid)) return false;
   if (PerkRuntime.BluetoothControllingPlayers.Contains(pid) && !PerkRuntime.Has(pid, "missile_move")) return false;
   // Mag-Lock Unique (Push): enemies standing on a platform currently being pushed cannot jump off it!
   var ground = __instance.getAttachedGround();
   if (ground != null && !ground.IsDestroyed) {
    int pusher;
    if (PerkRuntime.MagLockPusherByRR.TryGetValue(ground.GetInstanceID(), out pusher) && pusher > 0 && pusher != pid && PerkRuntime.AreEnemies(pusher, pid)) {
     return false;
    }
   }
   EnsureBaseStats(__instance);
   Fix baseJ = BaseJumpStr[__instance.GetInstanceID()];
   PhyJumpField.SetValue(__instance, baseJ * ComputeDynamicJumpMultiplier(__instance, pid));
   return true;
  }

  public static void AddGravityPrefix(PlayerPhysics __instance) {
   if (!Plugin.Active || __instance == null) return;
   int pid = PhyPlayerId(__instance);
   if (pid <= 0) return;
   EnsureBaseStats(__instance);
   // Time Stop Gravity Freeze Unique: zero gravity while time is stopped for caster!
   if (GameTime.IsTimeStopped() && PerkRuntime.ActiveTimeStopCasters.Contains(pid) && PerkRuntime.Has(pid, "time_gravity_freeze")) {
    PhyGravField.SetValue(__instance, Fix.Zero);
    return;
   }
   double gravMult = PerkRuntime.ReductionMul(pid, "gen_low_gravity", 0.05);
   Fix dashGrav;
   var body = PhyBodyField != null ? PhyBodyField.GetValue(__instance) as PlayerBody : null;
   var sc = body != null ? body.GetComponent<SlimeController>() : null;
   if (sc != null && PerkRuntime.DashGravityMult.TryGetValue(sc.GetInstanceID(), out dashGrav)) {
    gravMult *= (double)dashGrav;
   }
   Fix baseG = BaseGravAccel[__instance.GetInstanceID()];
   PhyGravField.SetValue(__instance, baseG * PerkRuntime.FixFromDouble(gravMult));
  }

  public static void AttachToGroundPostfix(PlayerPhysics __instance, StickyRoundedRectangle __0) {
   if (!Plugin.Active || __instance == null) return;
   var body = PhyBodyField != null ? PhyBodyField.GetValue(__instance) as PlayerBody : null;
   var sc = body != null ? body.GetComponent<SlimeController>() : null;
   if (sc == null) return;
   int sid = sc.GetInstanceID();
   // Reset Double Jump and Dash Feather Gravity on landing
   PerkRuntime.DoubleJumpsLeft[sid] = PerkRuntime.Has(sc.playerNumber, "gen_double_jump") ? 1 : 0;
   PerkRuntime.DashGravityMult.Remove(sid);
   // Roll Momentum Transfer Unique: landing on a different platform while roll hop window active -> resume rolling!
   WeaponPerks_Mobility.TryTriggerRollHopOnLand(sc, __0);
  }

  public static void SlimeSpawnPostfix(SlimeController __instance) {
   if (!Plugin.Active || Plugin.Match == null || __instance == null) return;
   try {
    PerkRuntime.EnsureTicker();
    int pid = __instance.playerNumber;
    Build b = PerkRuntime.EffectiveBuild(pid);
    if (b == null) return;
    int sid = __instance.GetInstanceID();
    PerkRuntime.DoubleJumpsLeft[sid] = PerkRuntime.Has(pid, "gen_double_jump") ? 1 : 0;

    var phy = __instance.GetComponent<PlayerPhysics>();
    if (phy != null && PerkRuntime.AppliedSlimePhysics.Add(phy.GetInstanceID())) {
     EnsureBaseStats(phy);
     Fix spdMul = PerkRuntime.IncreaseFix(pid, "gen_move_speed");
     PhyAccelField.SetValue(phy, (Fix)PhyAccelField.GetValue(phy) * spdMul);
     PhyAirAccelField.SetValue(phy, (Fix)PhyAirAccelField.GetValue(phy) * spdMul);
    }

    // Bind abilities to player & weapon names (works for main player AND clones!)
    BindSlimeAbilities(__instance, pid, b);

    // Apply Starting Size (+1/+2/+3 or -1/-2/-3 stages, keeping vanilla [0.3, 3.0] clamp!)
    // + Grant 2.0s Round-Start Invincibility to every player at the start of the round!
    // Apply once per round per player on first spawn
    if (!PerkRuntime.SpawnedStartingClones.Contains(pid)) {
     PerkRuntime.SpawnedStartingClones.Add(pid);
     PerkRuntime.RoundSpawnInvulnTimers[pid] = (Fix)2L;
     var spawnCol = __instance.GetPlayerCollision();
     if (spawnCol != null && !spawnCol.IsDestroyed) {
      PerkRuntime.SetCustomInvulnerable(spawnCol, InvulnBits.RoundSpawn, true);
     }
     var player = PlayerHandler.Get().GetPlayer(pid);
     if (player != null) {
      if (PerkRuntime.Has(pid, "neg_tiny_start")) {
       player.Scale = (Fix)0.3;
      } else {
       int upStages = (int)Math.Round(PerkRuntime.Val(pid, "gen_size_up"));
       int dnStages = (int)Math.Round(PerkRuntime.Val(pid, "gen_size_down"));
       int netStages = upStages + dnStages;
       if (netStages != 0) {
        player.Scale = player.Scale + PerkRuntime.GrowthStageDelta(netStages);
       }
      }
     }
     // Apply First-Use Cooldown reduction (-87% General * Revival first-use -60/-80/-100%)
     ApplyFirstUseCooldowns(__instance, pid);
     // Spawn Starting Clone(s) with random weapons (T1: 1, T2: 2, T3: 3)
     int cloneWeps = (int)Math.Round(PerkRuntime.Val(pid, "gen_start_clone"));
     if (cloneWeps > 0 && !__instance.isAbilitylessClone && !PerkRuntime.ActiveDecoySlimes.Contains(sid)) {
      SpawnStartingClone(__instance, pid, cloneWeps);
     }
    } else {
     if (PerkRuntime.RoundSpawnInvulnTimers.ContainsKey(pid) && !PerkRuntime.ActiveDecoySlimes.Contains(sid)) {
      var spawnCol = __instance.GetPlayerCollision();
      if (spawnCol != null && !spawnCol.IsDestroyed) {
       PerkRuntime.SetCustomInvulnerable(spawnCol, InvulnBits.RoundSpawn, true);
      }
     }
     if (PerkRuntime.ActiveImpersonations.ContainsKey(pid)) {
      // Clones spawned during an active impersonation inherit the impersonated appearance!
      WeaponPerks_RaysAndBeams.ApplyImpersonationVisualToClone(__instance, pid);
     }
    }
   } catch (Exception e) { Plugin.Error(e); }
  }

  public static void BindSlimeAbilities(SlimeController sc, int pid, Build b) {
   if (sc == null || sc.abilities == null) return;
   for (int i = 0; i < sc.abilities.Count; i++) {
    var ab = sc.abilities[i];
    if (ab == null || ab.IsDestroyed) continue;
    string wep = ResolveWeaponName(sc, i, b);
    if (!String.IsNullOrEmpty(wep)) {
     PerkRuntime.RegisterAbilityBinding(ab.gameObject, pid, wep);
     ApplyStaticAbilityPerks(ab.gameObject, pid, wep);
    }
   }
  }

  static string ResolveWeaponName(SlimeController sc, int slot, Build b) {
   if (sc.AbilityReadyIndicators != null && slot < sc.AbilityReadyIndicators.Length && sc.AbilityReadyIndicators[slot] != null) {
    Sprite sp = sc.AbilityReadyIndicators[slot].GetPrimarySprite();
    if (sp != null) {
     foreach (var kv in Plugin.Native) {
      if (kv.Value.sprite == sp) return kv.Key;
     }
    }
   }
   if (b != null && slot < b.Weapons.Count) return b.Weapons[slot];
   return null;
  }

  public static void ApplyStaticAbilityPerks(GameObject go, int pid, string wep) {
   if (go == null) return;
   WeaponPerks_Mobility.ApplyStatic(go, pid, wep);
   WeaponPerks_Projectiles.ApplyStatic(go, pid, wep);
   WeaponPerks_RaysAndBeams.ApplyStatic(go, pid, wep);
   WeaponPerks_ArenaAndSpells.ApplyStatic(go, pid, wep);
  }

  static void ApplyFirstUseCooldowns(SlimeController sc, int pid) {
   var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(sc) as Fix[] : null;
   if (timers == null || sc.abilities == null) return;
   for (int i = 0; i < sc.abilities.Count && i < timers.Length; i++) {
    var ab = sc.abilities[i];
    if (ab == null || ab.IsDestroyed) continue;
    string wep;
    if (!PerkRuntime.AbilityWeaponById.TryGetValue(ab.GetInstanceID(), out wep)) continue;
    double firstMult = PerkRuntime.ComputeFirstUseMultiplier(pid, wep);
    if (firstMult < 0.9999) {
     Fix cd = ab.GetCooldown();
     if (cd > Fix.Zero) {
      // Set timer so remaining time before ready is cd * firstMult
      Fix targetRemaining = cd * PerkRuntime.FixFromDouble(firstMult);
      Fix targetTimer = cd - targetRemaining;
      if (firstMult <= 0.0001) targetTimer = cd + (Fix)1L;
      timers[i] = targetTimer;
     }
    }
   }
  }

  static void SpawnStartingClone(SlimeController mainSlime, int pid, int weaponCount) {
   try {
    var player = PlayerHandler.Get().GetPlayer(pid);
    var col = mainSlime.GetPlayerCollision();
    if (player == null || col == null || col.reviveEffectPrefab == null || col.reviveEffectPrefab.emptyPlayerPrefab == null) return;
    if (player.playersAndClonesStillAlive >= Constants.MaxClones + 1) return;

    Vec2 spawnPos = mainSlime.GetPos() + new Vec2((Fix)1.8, (Fix)1.2);
    player.playersAndClonesStillAlive++;
    SlimeController clone = FixTransform.InstantiateFixed(col.reviveEffectPrefab.emptyPlayerPrefab, spawnPos);
    if (clone == null) { player.playersAndClonesStillAlive = Math.Max(1, player.playersAndClonesStillAlive - 1); return; }
    if (mainSlime.transform.parent != null) clone.transform.SetParent(mainSlime.transform.parent);
    clone.playerNumber = pid;
    clone.isAbilitylessClone = false;
    var sr = clone.GetPlayerSprite();
    if (sr != null) {
     sr.sprite = null;
     sr.material = player.Color;
    }

    var pool = new List<string>(Plugin.Names);
    var abilities = new List<AbilityMonoBehaviour>();
    var indicators = new AbilityReadyIndicator[3];
    int teamIdx = player.Team;
    if (teamIdx < 0 || teamIdx >= col.reviveEffectPrefab.teamColors.teamColors.Length) teamIdx = 0;
    Color fillCol = col.reviveEffectPrefab.teamColors.teamColors[teamIdx].fill;

    int targetCount = Math.Min(3, Math.Max(1, weaponCount));
    int added = 0;
    while (added < targetCount && pool.Count > 0) {
     int idx = Updater.RandomInt(0, pool.Count);
     string wepName = pool[idx];
     pool.RemoveAt(idx);
     NamedSprite ns;
     if (!Plugin.Native.TryGetValue(wepName, out ns) || ns.associatedGameObject == null) continue;
     var inst = FixTransform.InstantiateFixed(ns.associatedGameObject, Vec2.zero);
     inst.SetActive(false);
     var amb = inst.GetComponent<AbilityMonoBehaviour>();
     if (amb == null) { Updater.DestroyFix(inst); continue; }
     abilities.Add(amb);
     if (added < col.reviveEffectPrefab.AbilityReadyIndicators.Length && col.reviveEffectPrefab.AbilityReadyIndicators[added] != null) {
      var ind = UObj.Instantiate(col.reviveEffectPrefab.AbilityReadyIndicators[added], clone.transform.parent).GetComponent<AbilityReadyIndicator>();
      if (ind != null) {
       ind.SetSprite(ns.sprite);
       ind.Init();
       ind.SetColor(fillCol);
       var ft = ind.GetComponent<FollowTransform>();
       if (ft != null) ft.Leader = clone.transform;
       ind.gameObject.SetActive(false);
       indicators[added] = ind;
      }
     }
     PerkRuntime.RegisterAbilityBinding(inst, pid, wepName);
     ApplyStaticAbilityPerks(inst, pid, wepName);
     added++;
    }
    clone.abilities = abilities;
    clone.AbilityReadyIndicators = indicators;
    // Do NOT call PrepareToRevive/ReSpawn/Spawn here: Updater will invoke clone.Init() -> BeforeSpawnInit() -> spawn anim -> Spawn() cleanly!
   } catch (Exception e) { Plugin.Diagnostic("SpawnStartingClone failed: " + e.Message); }
  }

  // Double Jump + Time Stop Gravity Freeze 360 flight + Grappling Hook Silence + Decoy blocking
  public static bool SlimeUpdatePrefix(SlimeController __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return true;
   int sid = __instance.GetInstanceID();
   int pid = __instance.playerNumber;

   // Decoy clones cannot use abilities (per user spec)
   if (PerkRuntime.ActiveDecoySlimes.Contains(sid)) {
    var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(__instance) as Fix[] : null;
    if (timers != null) for (int i = 0; i < timers.Length; i++) timers[i] = (Fix)(-100L);
    return true;
   }

   // Bluetooth Unique: pause all cooldown timers while regaining control of active missiles!
   if (PerkRuntime.BluetoothControllingPlayers.Contains(pid)) {
    var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(__instance) as Fix[] : null;
    if (timers != null) {
     Fix[] copy = new Fix[timers.Length];
     Array.Copy(timers, copy, timers.Length);
     PerkRuntime.BluetoothSavedTimers[sid] = copy;
    }
    if (!PerkRuntime.Has(pid, "missile_move") && __instance.body != null) {
     __instance.body.selfImposedVelocity = Vec2.zero;
    }
   } else {
    PerkRuntime.BluetoothSavedTimers.Remove(sid);
   }

   // Drowsy Rare (Blink Gun): rooted player cannot move!
   if (PerkRuntime.DrowsyTimers.ContainsKey(pid) && __instance.body != null) {
    __instance.body.selfImposedVelocity = new Vec2(Fix.Zero, __instance.playerPhysics != null && __instance.playerPhysics.IsGrounded() ? Fix.Zero : __instance.body.selfImposedVelocity.y);
   }

   // Double Dash Unique: keep 2nd charge locked until player releases the Dash button (prevents accidental double-dash on hold!)
   int waitDashSlot;
   if (PerkRuntime.DashNeedsButtonRelease.TryGetValue(sid, out waitDashSlot)) {
    var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
    var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(__instance) as Fix[] : null;
    if (p != null && waitDashSlot >= 0 && p.AbilityButtonIsDown(waitDashSlot)) {
     if (timers != null && waitDashSlot < timers.Length) timers[waitDashSlot] = Fix.Zero;
    } else {
     PerkRuntime.DashNeedsButtonRelease.Remove(sid);
     int charge;
     if (PerkRuntime.DashSecondCharge.TryGetValue(sid, out charge) && charge == 1 && timers != null && waitDashSlot >= 0 && waitDashSlot < timers.Length) {
      timers[waitDashSlot] = (Fix)100000L;
     }
    }
   }

   // Grappling Hook Null Tether: enemy attached to silencing rope cannot use abilities
   if (__instance.body != null && __instance.body.ropeBody != null && __instance.body.ropeBody.enabled) {
    int rIdx = __instance.body.ropeBody.indexInArray;
    int hookOwner;
    if (PerkRuntime.SilencingRopes.Contains(rIdx) && PerkRuntime.HookOwnerByRopeIdx.TryGetValue(rIdx, out hookOwner) && hookOwner != pid) {
     var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(__instance) as Fix[] : null;
     if (timers != null) for (int i = 0; i < timers.Length; i++) if (timers[i] > (Fix)0.05) timers[i] = Fix.Zero;
    }
   }

   // Time Stop Gravity Freeze Unique: stick to surfaces normally while grounded (so Push/Spike/Engine work!),
   // and grant full 360-degree zero-G air control once you jump / are in mid-air!
   if (GameTime.IsTimeStopped() && PerkRuntime.ActiveTimeStopCasters.Contains(pid) && PerkRuntime.Has(pid, "time_gravity_freeze")) {
    var p = PlayerHandler.Get().GetPlayer(pid);
    if (p != null && __instance.body != null && __instance.playerPhysics != null && !__instance.playerPhysics.IsGrounded()) {
     Vec2 move = p.InputVector();
     if (Vec2.SqrMagnitude(move) > (Fix)0.04) {
      Fix spd = __instance.playerPhysics.Speed;
      __instance.body.selfImposedVelocity = Vec2.NormalizedSafe(move) * spd;
      __instance.body.externalVelocity = Vec2.zero;
     } else {
      __instance.body.selfImposedVelocity = Vec2.zero;
      __instance.body.externalVelocity = Vec2.zero;
     }
    }
   }

   // Double Jump check (must run before vanilla consumes JumpWasPressed or right when airborne)
   if (PerkRuntime.Has(pid, "gen_double_jump") && !PerkRuntime.DrowsyTimers.ContainsKey(pid) &&
       !(PerkRuntime.BluetoothControllingPlayers.Contains(pid) && !PerkRuntime.Has(pid, "missile_move")) &&
       __instance.playerPhysics != null && !__instance.playerPhysics.IsGrounded()) {
    int jumpsLeft;
    if (PerkRuntime.DoubleJumpsLeft.TryGetValue(sid, out jumpsLeft) && jumpsLeft > 0) {
     var p = PlayerHandler.Get().GetPlayer(pid);
     bool isInAb = PerkRuntime.SlimeIsInAbilityField != null && (bool)PerkRuntime.SlimeIsInAbilityField.GetValue(__instance);
     if (p != null && !isInAb && p.jumpButton_PressedThisFrame() && __instance.getCurrentState() != SlimeController.State.ragdoll) {
      PerkRuntime.DoubleJumpsLeft[sid] = jumpsLeft - 1;
      EnsureBaseStats(__instance.playerPhysics);
      Fix jStr = BaseJumpStr[__instance.playerPhysics.GetInstanceID()] * ComputeDynamicJumpMultiplier(__instance.playerPhysics, pid);
      __instance.body.selfImposedVelocity = new Vec2(__instance.body.selfImposedVelocity.x, jStr);
      __instance.body.externalVelocity = new Vec2(__instance.body.externalVelocity.x, Fix.Max(__instance.body.externalVelocity.y, Fix.Zero));
      if (PhyGravModField != null) PhyGravModField.SetValue(__instance.playerPhysics, Fix.One);
      AudioManager.Get().Play("jump");
     }
    }
   }
   return true;
  }

  public static void SlimeUpdatePostfix(SlimeController __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   int sid = __instance.GetInstanceID();
   int pid = __instance.playerNumber;

   // Restore paused cooldown timers during Bluetooth missile re-control!
   Fix[] savedTimers;
   if (PerkRuntime.BluetoothControllingPlayers.Contains(pid) && PerkRuntime.BluetoothSavedTimers.TryGetValue(sid, out savedTimers)) {
    var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(__instance) as Fix[] : null;
    if (timers != null) {
     int len = Math.Min(timers.Length, savedTimers.Length);
     for (int i = 0; i < len; i++) timers[i] = savedTimers[i];
    }
   }

   if (__instance.playerPhysics != null && __instance.playerPhysics.IsGrounded()) {
    PerkRuntime.DoubleJumpsLeft[sid] = PerkRuntime.Has(pid, "gen_double_jump") ? 1 : 0;
   } else if (PerkRuntime.Has(pid, "spike_safe") && __instance.body != null && __instance.playerPhysics != null) {
    // Home Spikes Unique: allow standing & jumping on your own spikes!
    var spikes = UObj.FindObjectsOfType<SpikeAttack>();
    Vec2 pPos = __instance.body.position;
    Fix pRad = __instance.playerPhysics.radius;
    for (int i = 0; i < spikes.Length; i++) {
     var sp = spikes[i];
     if (sp == null || sp.IsDestroyed || !sp.gameObject.activeInHierarchy) continue;
     int owner;
     if (!PerkRuntime.SpikeOwnerById.TryGetValue(sp.GetInstanceID(), out owner) || owner != pid) continue;
     var hb = SpikeHbF != null ? SpikeHbF.GetValue(sp) as DPhysicsBox : sp.GetComponent<DPhysicsBox>();
     if (hb == null || hb.IsDestroyed || !hb.enabled) continue;
     Vec2 delta = pPos - hb.position;
     Vec2 ext = hb.CalcExtents();
     Fix localX = Vec2.Dot(delta, hb.right);
     Fix localY = Vec2.Dot(delta, hb.up);
     if (Fix.Abs(localX) <= ext.x + pRad && Fix.Abs(localY) <= ext.y + pRad) {
      if (__instance.body.selfImposedVelocity.y <= Fix.Zero) {
       __instance.body.selfImposedVelocity = new Vec2(__instance.body.selfImposedVelocity.x, Fix.Zero);
       if (__instance.body.externalVelocity.y < Fix.Zero) __instance.body.externalVelocity = new Vec2(__instance.body.externalVelocity.x, Fix.Zero);
       PerkRuntime.DoubleJumpsLeft[sid] = PerkRuntime.Has(pid, "gen_double_jump") ? 1 : 0;
       var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
       if (p != null && p.jumpButton_PressedThisFrame() && !PerkRuntime.DrowsyTimers.ContainsKey(pid)) {
        EnsureBaseStats(__instance.playerPhysics);
        Fix jStr = BaseJumpStr[__instance.playerPhysics.GetInstanceID()] * ComputeDynamicJumpMultiplier(__instance.playerPhysics, pid);
        __instance.body.selfImposedVelocity = new Vec2(__instance.body.selfImposedVelocity.x, jStr);
        AudioManager.Get().Play("jump");
       }
      }
      break;
     }
    }
   }
  }

  // Fluster, Tear Gas, Bluetooth, No Repeat, Simon Says, plus mid-air casting for Pocket Saucer (Push) & Hover Roll (Roll)!
  public static void SlimeCastablePostfix(SlimeController __instance, int __0, ref bool __result) {
   if (!Plugin.Active || __instance == null) return;
   int pid = __instance.playerNumber;
   int sid = __instance.GetInstanceID();
   if (!__result) {
    // Allow mid-air Push (Pocket Saucer) or mid-air Roll (Hover Roll) when not grounded!
    if (__instance.abilities != null && __0 >= 0 && __0 < __instance.abilities.Count && __instance.abilities[__0] != null) {
     var ab = __instance.abilities[__0];
     if (__instance.playerPhysics != null && !__instance.playerPhysics.IsGrounded()) {
      if (ab.GetComponent<ControlPlatform>() != null && PerkRuntime.Has(pid, "push_saucer")) __result = true;
      else if (ab.GetComponent<Roll>() != null && PerkRuntime.Has(pid, "roll_hover")) __result = true;
     }
    }
    if (!__result) return;
   }
   if (PerkRuntime.FlusterTimers.ContainsKey(pid) || PerkRuntime.TearGasSilencedSlimes.Contains(sid)) {
    __result = false;
    return;
   }
   if (PerkRuntime.BluetoothControllingPlayers.Contains(pid) && !PerkRuntime.Has(pid, "missile_move")) {
    __result = false;
    return;
   }
   if (NegativePerks.IsBlockedByNoRepeat(__instance, __0) || NegativePerks.IsBlockedByForcedAbility(__instance, __0)) {
    __result = false;
   }
  }

  public static bool SlimeEnterAbilityPrefix(SlimeController __instance, int __0) {
   if (!Plugin.Active || __instance == null) return true;
   int pid = __instance.playerNumber;
   if (PerkRuntime.FlusterTimers.ContainsKey(pid) || PerkRuntime.TearGasSilencedSlimes.Contains(__instance.GetInstanceID())) return false;
   if (NegativePerks.IsBlockedByNoRepeat(__instance, __0) || NegativePerks.IsBlockedByForcedAbility(__instance, __0)) return false;
   NegativePerks.OnEnterAbility(__instance, __0);
   return true;
  }

  // Swift Hands Rare (General): shorter ability animations (-25% / -50% / -100% instant), does NOT affect charging speed!
  public static void FastAnimUpdatePostfix(SpriteAnimator __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed || !__instance.gameObject.activeInHierarchy) return;
   if (__instance.GetComponent<AbilityMonoBehaviour>() == null) return;
   var holder = SaIdHolderF != null ? SaIdHolderF.GetValue(__instance) as IPlayerIdHolder : null;
   int pid = holder != null ? holder.GetPlayerId() : 0;
   if (pid <= 0) return;
   double rawPct = PerkRuntime.Val(pid, "gen_fast_anim");
   if (rawPct == 0.0) return;
   if (GameTime.IsTimeStoppedFor(pid)) return;

   // Only accelerate finite animations (animations with a swap target or completion callback), never infinite loops!
   bool hasCallback = SaCallbackF != null && SaCallbackF.GetValue(__instance) != null;
   bool hasPendingSwap = SaNextAnimF != null && SaNextAnimF.GetValue(__instance) != null && SaSwappedF != null && !(bool)SaSwappedF.GetValue(__instance);
   if (!hasCallback && !hasPendingSwap) return;

   // Exclude charging / channeling / sizing phases so Swift Hands never affects charging speed!
   var bow = __instance.GetComponent<BowTransform>();
   if (bow != null && BowIsLoadingF != null && (bool)BowIsLoadingF.GetValue(bow)) return;
   var ti = __instance.GetComponent<ThrowItem2>();
   if (ti != null && TiInLoopF != null && (bool)TiInLoopF.GetValue(ti)) return;
   var met = __instance.GetComponent<MeteorSmash>();
   if (met != null && MetStateF != null && Convert.ToInt32(MetStateF.GetValue(met)) == 2) return;
   var roll = __instance.GetComponent<Roll>();
   if (roll != null && RollChargingF != null && (bool)RollChargingF.GetValue(roll)) return;
   var cs = __instance.GetComponent<CastSpell>();
   if (cs != null && CastIsCastingF != null && !(bool)CastIsCastingF.GetValue(cs)) return;
   var beam = __instance.GetComponent<Beam>();
   if (beam != null && BeamStateF != null && Convert.ToInt32(BeamStateF.GetValue(beam)) == 0) return;
   var plat = __instance.GetComponent<PlatformTransform>();
   if (plat != null && PlatStateF != null && Convert.ToInt32(PlatStateF.GetValue(plat)) == 1) return;

   double redPct = Math.Abs(rawPct);
   if (redPct >= 99.5) {
    // T3 (-100%): instant completion of the current finite animation!
    object startAnim = SaCurAnimF != null ? SaCurAnimF.GetValue(__instance) : null;
    object startCb = SaCallbackF != null ? SaCallbackF.GetValue(__instance) : null;
    int guard = 0;
    while (guard < 60 && __instance != null && !__instance.IsDestroyed && __instance.gameObject.activeInHierarchy) {
     guard++;
     __instance.UpdateAnimations();
     object curAnim = SaCurAnimF != null ? SaCurAnimF.GetValue(__instance) : null;
     object curCb = SaCallbackF != null ? SaCallbackF.GetValue(__instance) : null;
     bool swappedNow = SaSwappedF != null && (bool)SaSwappedF.GetValue(__instance);
     if (curAnim != startAnim || curCb != startCb || (hasPendingSwap && swappedNow)) break;
    }
    return;
   }

   double durFrac = Math.Max(0.05, 1.0 - redPct / 100.0);
   double extraPerTick = (1.0 / durFrac) - 1.0; // T1 (-25%): +0.3333, T2 (-50%): +1.0
   int id = __instance.GetInstanceID();
   Fix acc;
   PerkRuntime.FastAnimAccum.TryGetValue(id, out acc);
   acc += PerkRuntime.FixFromDouble(extraPerTick);
   object origAnim = SaCurAnimF != null ? SaCurAnimF.GetValue(__instance) : null;
   int steps = 0;
   while (acc >= Fix.One && steps < 12 && __instance != null && !__instance.IsDestroyed && __instance.gameObject.activeInHierarchy) {
    acc -= Fix.One;
    steps++;
    __instance.UpdateAnimations();
    if (SaCurAnimF != null && SaCurAnimF.GetValue(__instance) != origAnim) { acc = Fix.Zero; break; }
   }
   PerkRuntime.FastAnimAccum[id] = acc;
  }

  // Unified Cooldown Engine + Sandbox No-Cooldowns + Division-by-Zero Guard
  public static void CooldownPostfix(AbilityMonoBehaviour __instance, ref Fix __result) {
   if (!Plugin.Active || Plugin.Match == null || __instance == null) return;
   if (__result <= Fix.Zero) return;
   // CRITICAL: Vanilla Invisibility sets Cooldown = 10000 while active, and SlimeController.invisibiltyEnded()
   // checks exact equality `GetCooldown() == (Fix)10000L` to call OnInvisibiltyEnded() and restore real cooldown!
   // Never scale or overwrite the 10000 sentinel value or Invisibility gets stuck on cooldown forever!
   if (__result >= (Fix)9999L) return;
   if (Plugin.SandboxMode && Plugin.SandboxNoCooldowns) {
    __result = (Fix)0.05;
    return;
   }
   int id = __instance.GetInstanceID();
   string wep; int owner;
   if (!PerkRuntime.AbilityWeaponById.TryGetValue(id, out wep)) return;
   if (!PerkRuntime.AbilityOwnerById.TryGetValue(id, out owner)) return;
   double mult = PerkRuntime.ComputeCooldownMultiplier(owner, wep);
   Fix scaled = __result * PerkRuntime.FixFromDouble(mult);
   // Rock Panic Button Unique: exiting Rock early puts that use on 2x longer cooldown!
   if (wep == "Rock" && PerkRuntime.RockPanicDoubleCdAbilityIds.Contains(id)) {
    scaled = scaled * (Fix)2L;
   }
   // Revival Grace Period Rare: cooldown cannot go below 1s (except the first use)!
   if (wep == "Revival" && PerkRuntime.Has(owner, "revive_grace") && PerkRuntime.ReviveUsedOncePlayers.Contains(owner)) {
    if (scaled < Fix.One) scaled = Fix.One;
   }
   // Clamp to tiny positive epsilon (0.05s) so 0-CD never triggers vanilla NaN or same-frame infinite re-enter!
   if (scaled < (Fix)0.05) scaled = (Fix)0.05;
   __result = scaled;
  }

  public static void CooldownProgressPrefix(ref float __0) {
   if (float.IsNaN(__0) || float.IsInfinity(__0)) __0 = 1f;
  }

  public static void PlayerKillPostfix(Player __instance, int __0) {
   if (!Plugin.Active || __instance == null) return;
   int victimId = __instance.Id;
   if (!__instance.IsAlive) {
    PerkRuntime.TimeStopSavedCharge.Remove(victimId);
    NegativePerks.OnPlayerKilled(victimId);
   }
  }

  // Intercept Decoy Clone death so it pops cleanly into smoke without consuming Revive or stalling the round,
  // and ensure 2s Round-Start Invincibility & Revival Grace Period Invincibility protect across any ability transform!
  public static bool SpawnInvulnKillGuardPrefix(PlayerCollision __instance, int __0, bool __1, bool __2, CauseOfDeath __3, ref bool __result) {
   if (!Plugin.Active || __instance == null) return true;
   var sc = __instance.GetComponent<SlimeController>();
   if (sc != null && PerkRuntime.ActiveDecoySlimes.Contains(sc.GetInstanceID())) {
    PerkRuntime.DestroyDecoySlime(sc, true);
    __result = false;
    return false;
   }
   if (__2) return true;
   int pid = PerkRuntime.GetCollisionPlayerId(__instance);
   if (pid <= 0) return true;
   Fix rem;
   if (PerkRuntime.RoundSpawnInvulnTimers.TryGetValue(pid, out rem) && rem > Fix.Zero) {
    __instance.SetInvulnerable(true, InvulnBits.RoundSpawn);
    __result = false;
    return false;
   }
   if (PerkRuntime.ReviveInvulnTimers.TryGetValue(pid, out rem) && rem > Fix.Zero) {
    __instance.SetInvulnerable(true, InvulnBits.ReviveGrace);
    __result = false;
    return false;
   }
   if (PerkRuntime.PhylacteryInvulnTimers.TryGetValue(pid, out rem) && rem > Fix.Zero) {
    __instance.SetInvulnerable(true, InvulnBits.Phylactery);
    __result = false;
    return false;
   }
   // Teleportitis Unique (Time Stop): once per cast while channeling Time Stop, teleport randomly & reset channel timer instead of dying!
   if (WeaponPerks_ArenaAndSpells.TryTriggerTeleportitis(__instance, pid)) {
    __result = false;
    return false;
   }
   // Terrestrial Phylactery Unique (Duplicator): standing on your own duplicated terrain absorbs 1 lethal hit, destroys that terrain, and grants 1s invuln!
   if (PerkRuntime.Has(pid, "dupe_phylactery")) {
    var phy = ColPhysicsField != null ? ColPhysicsField.GetValue(__instance) as PlayerPhysics : __instance.GetComponent<PlayerPhysics>();
    var g = phy != null && phy.IsGrounded() ? phy.getAttachedGround() : null;
    int dupOwner;
    if (g != null && !g.IsDestroyed && PerkRuntime.DuplicatedPlatformOwnerByRR.TryGetValue(g.GetInstanceID(), out dupOwner) && dupOwner == pid) {
     PerkRuntime.DuplicatedPlatformOwnerByRR.Remove(g.GetInstanceID());
     phy.UnGround(true, false);
     var rp = g.GetComponent<ResizablePlatform>();
     if (rp != null) rp.RemovePlatform();
     else Updater.DestroyFix(g.gameObject);
     PerkRuntime.PhylacteryInvulnTimers[pid] = Fix.One;
     __instance.SetInvulnerable(true, InvulnBits.Phylactery);
     try { AudioManager.Get().Play("swap"); } catch { }
     __result = false;
     return false;
    }
   }
   return true;
  }

  // Custom Invincibility rules (Q12): Black Hole (already ignoreInvulnerability=true) & Squishing ALWAYS kill!
  public static bool CollisionInvulnSquishPrefix(PlayerCollision __instance, CollisionInformation __0, ref bool __result) {
   if (!Plugin.Active || __instance == null || !__instance.IsInvulnerable) return true;
   if (!PerkRuntime.CustomInvulnSlimeIds.Contains(__instance.GetInstanceID())) return true;
   if (__0.layer != LayerMask.NameToLayer("wall") || __0.colliderPP.fixTrans == null) return true;
   bool isSquishable = ColIsSquishableField != null && (bool)ColIsSquishableField.GetValue(__instance);
   if (!isSquishable) return true;
   var physics = ColPhysicsField != null ? ColPhysicsField.GetValue(__instance) as PlayerPhysics : null;
   var body = ColBodyField != null ? ColBodyField.GetValue(__instance) as PlayerBody : null;
   var srr = __0.colliderPP.fixTrans.GetComponent<StickyRoundedRectangle>();
   if (srr == null || physics == null || body == null || !physics.IsGrounded()) return true;
   var ground = physics.getAttachedGround();
   if (ground == null || ground.IsDestroyed) return true;
   if (ground.GetGroundBody().GetInstanceID().Equals(srr.GetGroundBody().GetInstanceID())) return true;
   if (srr.pickUpPlayersInsteadOfSquish) return true;
   Vec2 squishOff = ColSquishOffsetField != null ? (Vec2)ColSquishOffsetField.GetValue(__instance) : Vec2.zero;
   if (__0.collider.OverlapPoint(body.position + Vec2.ComplexMul(body.right, squishOff))) {
    __result = __instance.killPlayer(Constants.ENVIRONMENTAL_PLAYER_ID, true, true, CauseOfDeath.Squished);
    return false;
   }
   return true;
  }
 }
}
