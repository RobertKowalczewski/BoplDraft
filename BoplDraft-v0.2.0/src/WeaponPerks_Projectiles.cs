using System;
using System.Collections.Generic;
using System.Reflection;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UObj = UnityEngine.Object;

namespace BoplDraft {
 internal sealed class LarpaGrenadeEntry {
  public BoplBody Body;
  public BoplBody Prefab;
  public int OwnerId;
  public Fix Interval;
  public Fix Timer;
 }

 internal sealed class BowBarrageEntry {
  public int OwnerId;
  public Vec2 Dir;
  public Fix Speed;
  public BoplBody Prefab;
  public Fix Delay;
  public int ExtraFan;
 }

 internal static class WeaponPerks_Projectiles {
  static readonly FieldInfo TiInfoF = AccessTools.Field(typeof(ThrowItem2), "playerInfo");
  static readonly FieldInfo TiBodyF = AccessTools.Field(typeof(ThrowItem2), "grenadeBody");
  static readonly FieldInfo TiDirF = AccessTools.Field(typeof(ThrowItem2), "dir");
  static readonly FieldInfo TiPlayerBodyF = AccessTools.Field(typeof(ThrowItem2), "body");
  static readonly FieldInfo TiFireTimeF = AccessTools.Field(typeof(ThrowItem2), "FireInputTimeStamp");

  static readonly FieldInfo BowInfoF = AccessTools.Field(typeof(BowTransform), "playerInfo");
  static readonly FieldInfo BowSpeedF = AccessTools.Field(typeof(BowTransform), "ArrowSpeed");
  static readonly FieldInfo BowArrowPrefabF = AccessTools.Field(typeof(BowTransform), "Arrow");
  static readonly FieldInfo BowArrowsBufF = AccessTools.Field(typeof(BowTransform), "Arrows");
  static readonly FieldInfo BowIsLoadingF = AccessTools.Field(typeof(BowTransform), "isLoading");
  static readonly FieldInfo BowHasFiredF = AccessTools.Field(typeof(BowTransform), "hasFired");
  static readonly FieldInfo BowAnimF = AccessTools.Field(typeof(BowTransform), "animator");

  static readonly FieldInfo ArrowBodyF = AccessTools.Field(typeof(Arrow), "body");
  static readonly FieldInfo ArrowHitboxF = AccessTools.Field(typeof(Arrow), "hitbox");
  static readonly FieldInfo ArrowHasLandedF = AccessTools.Field(typeof(Arrow), "hasLanded");

  static readonly FieldInfo SmokeTimeDetF = AccessTools.Field(typeof(FlammableSmoke), "timeSinceDetonated");
  static readonly FieldInfo SmokeFtF = AccessTools.Field(typeof(FlammableSmoke), "fixTrans");
  static readonly FieldInfo SmokeItemF = AccessTools.Field(typeof(FlammableSmoke), "item");
  static readonly FieldInfo SwHitsF = AccessTools.Field(typeof(Shockwave), "hits");

  static readonly FieldInfo SparkInfoF = AccessTools.Field(typeof(SparkShot), "playerInfo");
  static readonly FieldInfo SparkPlayerF = AccessTools.Field(typeof(SparkShot), "player");
  static readonly FieldInfo SparkBodyF = AccessTools.Field(typeof(SparkShot), "sparkBody");
  static readonly FieldInfo SparkMissileF = AccessTools.Field(typeof(SparkShot), "missile");
  static readonly FieldInfo SparkStateF = AccessTools.Field(typeof(SparkShot), "state");
  static readonly MethodInfo SparkFinishM = AccessTools.Method(typeof(SparkShot), "Finish");

  static readonly FieldInfo MissileFixTransF = AccessTools.Field(typeof(Missile), "fixTrans");
  static readonly FieldInfo MissileBodyF = AccessTools.Field(typeof(Missile), "body");

  static readonly FieldInfo MineStateF = AccessTools.Field(typeof(Mine), "state");
  static readonly FieldInfo MineBodyF = AccessTools.Field(typeof(Mine), "body");
  static readonly FieldInfo MineSpriteF = AccessTools.Field(typeof(Mine), "spriteRen");
  static readonly FieldInfo MineScanRadF = AccessTools.Field(typeof(Mine), "scanRadius");
  static readonly FieldInfo MineItemF = AccessTools.Field(typeof(Mine), "item");
  static readonly FieldInfo MineMaxAlphaF = AccessTools.Field(typeof(Mine), "maxAlpha");

  static readonly FieldInfo SmokeExplodeFtF = AccessTools.Field(typeof(SmokeGrenadeExplode2), "fixTrans");

  static readonly FieldInfo ThrowInfoF = AccessTools.Field(typeof(MachoThrow2), "playerInfo");
  static readonly FieldInfo ThrowHeldF = AccessTools.Field(typeof(MachoThrow2), "heldBoulder");
  static readonly FieldInfo ThrowBodyF = AccessTools.Field(typeof(MachoThrow2), "body");
  static readonly FieldInfo ThrowPhyF = AccessTools.Field(typeof(MachoThrow2), "physics");
  static readonly FieldInfo ThrowStateF = AccessTools.Field(typeof(MachoThrow2), "state");
  static readonly FieldInfo ThrowAnimF = AccessTools.Field(typeof(MachoThrow2), "animator");

  static readonly Dictionary<int, Fix> BaseTiMaxForce = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseTiMinForce = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseTiChargeSpd = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseBowSpeed = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseSparkRot = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseSparkStart = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseThrowSpeed = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseThrowQuick = new Dictionary<int, Fix>();
  static readonly Dictionary<int, int> BaseThrowFrames = new Dictionary<int, int>();
  static readonly HashSet<int> AppliedItems = new HashSet<int>();
  static readonly List<LarpaGrenadeEntry> LarpaGrenades = new List<LarpaGrenadeEntry>();
  static readonly HashSet<int> LarpaCopyIds = new HashSet<int>();
  static readonly List<BowBarrageEntry> PendingBowBarrages = new List<BowBarrageEntry>();
  static readonly HashSet<int> AirstrikeChildIds = new HashSet<int>();
  static readonly HashSet<int> CombustSmokeIds = new HashSet<int>();
  static bool insideSmokeDetonation;

  public static void ResetCaches() {
   BaseTiMaxForce.Clear(); BaseTiMinForce.Clear(); BaseTiChargeSpd.Clear(); BaseBowSpeed.Clear();
   BaseSparkRot.Clear(); BaseSparkStart.Clear();
   BaseThrowSpeed.Clear(); BaseThrowQuick.Clear(); BaseThrowFrames.Clear();
   AppliedItems.Clear();
   LarpaGrenades.Clear();
   LarpaCopyIds.Clear();
   PendingBowBarrages.Clear();
   AirstrikeChildIds.Clear();
   CombustSmokeIds.Clear();
   insideSmokeDetonation = false;
  }

  public static void InstallPatches(Harmony h) {
   // ThrowItem2 (Grenade, Smoke, Mine)
   h.Patch(AccessTools.Method(typeof(ThrowItem2), "Fire"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ThrowItemFirePostfix"));
   h.Patch(AccessTools.Method(typeof(Item), "set_OwnerId"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ItemOwnerPostfix"));

   // Grenade
   h.Patch(AccessTools.Method(typeof(GrenadeExplode), "Detonate"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "GrenadeDetonatePrefix"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "GrenadeDetonatePostfix"));
   h.Patch(AccessTools.Method(typeof(GrenadeExplode), "OnCollide"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "GrenadeCollidePrefix"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "GrenadeCollidePostfix"));

   // Smoke
   h.Patch(AccessTools.Method(typeof(SmokeGrenadeExplode2), "SpawnCloud"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "SmokeSpawnCloudPrefix"), null);
   h.Patch(AccessTools.Method(typeof(FlammableSmoke), "Ignite"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "SmokeIgnitePrefix"), null);
   h.Patch(AccessTools.Method(typeof(FlammableSmoke), "OnCollide"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "SmokeCollidePrefix"), null);
   h.Patch(AccessTools.Method(typeof(FlammableSmoke), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "SmokeUpdatePrefix"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "SmokeUpdatePostfix"));

   // Bow / Arrow
   h.Patch(AccessTools.Method(typeof(BowTransform), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "BowEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(BowTransform), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "BowUpdatePrefix"), null);
   h.Patch(AccessTools.Method(typeof(BowTransform), "Shoot"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "BowShootPostfix"));
   h.Patch(AccessTools.Method(typeof(Arrow), "UpdateSim"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ArrowUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(Arrow), "OnCollide"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ArrowCollidePrefix"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ArrowCollidePostfix"));

   // Missile / SparkShot
   h.Patch(AccessTools.Method(typeof(SparkShot), "Fire"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "SparkFirePostfix"));
   h.Patch(AccessTools.Method(typeof(SparkShot), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "SparkUpdatePrefix"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "SparkUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(SparkShot), "Finish"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "SparkFinishPrefix"), null);
   h.Patch(AccessTools.Method(typeof(Missile), "OnCollide"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "MissileCollidePrefix"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "MissileCollidePostfix"));
   h.Patch(AccessTools.Method(typeof(Missile), "UpdateSim"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "MissileUpdatePostfix"));

   // Mine
   h.Patch(AccessTools.Method(typeof(Mine), "UpdateSim"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "MineUpdateSimPostfix"));
   h.Patch(AccessTools.Method(typeof(Mine), "Update"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "MineVisualUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(Mine), "Detonate"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "MineDetonatePrefix"), null);

   // Explosion scaling for Grenade / Mine / Missile
   h.Patch(AccessTools.Method(typeof(Explosion), "Init"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ExplosionInitPostfix"));

   // Throw (MachoThrow2 / Boulder)
   h.Patch(AccessTools.Method(typeof(MachoThrow2), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ThrowEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(MachoThrow2), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ThrowUpdatePrefix"), null);
   h.Patch(AccessTools.Method(typeof(MachoThrow2), "SpawnBoulder"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ThrowSpawnBoulderPostfix"));
   h.Patch(AccessTools.Method(typeof(MachoThrow2), "Fire"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ThrowFirePostfix"));
   h.Patch(AccessTools.Method(typeof(MachoThrow2), "ExitAbility", new Type[] { typeof(AbilityExitInfo) }), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "ThrowExitPostfix"));
   h.Patch(AccessTools.Method(typeof(Boulder), "UpdateSim"), null, new HarmonyMethod(typeof(WeaponPerks_Projectiles), "BoulderUpdatePostfix"));
  }

  public static void ApplyStatic(GameObject go, int pid, string wep) {
   if (wep == "Grenade" || wep == "Smoke") {
    var ti = go.GetComponent<ThrowItem2>();
    if (ti != null) {
     int id = ti.GetInstanceID();
     if (!BaseTiMaxForce.ContainsKey(id)) {
      BaseTiMaxForce[id] = ti.maxThrowForce;
      BaseTiMinForce[id] = ti.minThrowForce;
      BaseTiChargeSpd[id] = ti.ThrowForceGainSpeed;
     }
     string perk = wep == "Grenade" ? "grenade_speed" : "smoke_speed";
     Fix f = PerkRuntime.IncreaseFix(pid, perk);
     ti.maxThrowForce = BaseTiMaxForce[id] * f;
     ti.minThrowForce = BaseTiMinForce[id] * f;
     if (wep == "Grenade") {
      ti.ThrowForceGainSpeed = BaseTiChargeSpd[id] * PerkRuntime.IncreaseFix(pid, "grenade_charge");
     }
    }
   } else if (wep == "Bow") {
    var bt = go.GetComponent<BowTransform>();
    if (bt != null && BowSpeedF != null) {
     int id = bt.GetInstanceID();
     if (!BaseBowSpeed.ContainsKey(id)) BaseBowSpeed[id] = (Fix)BowSpeedF.GetValue(bt);
     BowSpeedF.SetValue(bt, BaseBowSpeed[id] * PerkRuntime.IncreaseFix(pid, "bow_speed"));
    }
   } else if (wep == "Missile") {
    var ss = go.GetComponent<SparkShot>();
    if (ss != null) {
     int id = ss.GetInstanceID();
     if (!BaseSparkRot.ContainsKey(id)) { BaseSparkRot[id] = ss.SparkRotationSpeed; BaseSparkStart[id] = ss.projectileStartSpeed; }
     ss.projectileStartSpeed = BaseSparkStart[id] * PerkRuntime.IncreaseFix(pid, "missile_speed");
     double turnMul = PerkMath.TurnRateMultiplier(PerkRuntime.Val(pid, "missile_turn"));
     ss.SparkRotationSpeed = BaseSparkRot[id] * PerkRuntime.FixFromDouble(turnMul);
    }
   } else if (wep == "Throw") {
    var mt = go.GetComponent<MachoThrow2>();
    if (mt != null) {
     int id = mt.GetInstanceID();
     if (!BaseThrowSpeed.ContainsKey(id)) {
      BaseThrowSpeed[id] = mt.throwSpeed;
      BaseThrowQuick[id] = mt.quickThrowStr;
      BaseThrowFrames[id] = mt.framesUntilPlatformShrinks;
     }
     Fix f = PerkRuntime.IncreaseFix(pid, "throw_force");
     mt.throwSpeed = BaseThrowSpeed[id] * f;
     mt.quickThrowStr = BaseThrowQuick[id] * f;
     double pickMul = PerkRuntime.IncreaseMul(pid, "throw_pickup");
     mt.framesUntilPlatformShrinks = Math.Max(1, (int)Math.Round(BaseThrowFrames[id] / pickMul));
    }
   }
  }

  // ==================== ITEM OWNED (GRENADE / SMOKE / MINE / MISSILE) ====================
  public static void ItemOwnerPostfix(Item __instance, int __0) {
   if (!Plugin.Active || __instance == null || __0 <= 0) return;
   int id = __instance.GetInstanceID();
   if (!AppliedItems.Add(id)) return;
   // Duplicator copies already inherit the source object's modified Scale/fuse/bounce; do not stack spawn perks twice!
   if (PerkRuntime.DuplicationDepth > 0) return;
   var go = __instance.gameObject;
   var body = go.GetComponent<BoplBody>();

   // Ghost Arsenal Unique (Invisibility): projectiles shot while invisible are invisible (owner sees faint outline)
   if (PerkRuntime.IsPlayerInvisible(__0) && PerkRuntime.Has(__0, "invis_proj")) {
    PerkRuntime.ApplyInvisibilityVisual(go, __0, true);
   }

   var gren = go.GetComponent<Grenade>();
   if (gren != null) {
    Fix fuseMul = PerkRuntime.IncreaseFix(__0, "grenade_fuse");
    if (fuseMul > Fix.One) {
     gren.detonationTime = gren.detonationTime * fuseMul;
     if (gren.selfDestructDelay > Fix.Zero) gren.selfDestructDelay = gren.selfDestructDelay * fuseMul;
    }
    if (body != null) {
     int sz = (int)Math.Round(PerkRuntime.Val(__0, "grenade_size"));
     if (sz > 0) body.Scale = Fix.Clamp(body.Scale + PerkRuntime.GrowthStageDelta(sz), (Fix)0.3, (Fix)3L);
     Fix bMul = PerkRuntime.IncreaseFix(__0, "grenade_bounce");
     if (bMul > Fix.One) body.bounciness = body.bounciness * bMul;
    }
    return;
   }

   var sm = go.GetComponent<SmokeGrenadeExplode2>();
   if (sm != null && body != null) {
    int sz = (int)Math.Round(PerkRuntime.Val(__0, "smoke_size"));
    if (sz > 0) body.Scale = Fix.Clamp(body.Scale + PerkRuntime.GrowthStageDelta(sz), (Fix)0.3, (Fix)3L);
    return;
   }

   var mine = go.GetComponent<Mine>();
   if (mine != null) {
    if (body != null) {
     int sz = (int)Math.Round(PerkRuntime.Val(__0, "mine_size"));
     if (sz > 0) body.Scale = Fix.Clamp(body.Scale + PerkRuntime.GrowthStageDelta(sz), (Fix)0.3, (Fix)3L);
     if (PerkRuntime.Has(__0, "mine_wander") || PerkRuntime.Has(__0, "mine_homing")) {
      body.gravityScale = Fix.Zero;
     }
    }
    Fix fuseMul = PerkRuntime.IncreaseFix(__0, "mine_fuse");
    if (fuseMul > Fix.One) {
     mine.anticipationDuration = mine.anticipationDuration * fuseMul;
     mine.chaseTime = mine.chaseTime * fuseMul;
    }
    Fix spdMul = PerkRuntime.IncreaseFix(__0, "mine_speed");
    if (spdMul > Fix.One) mine.chaseStrength = mine.chaseStrength * spdMul;
    Fix rngMul = PerkRuntime.IncreaseFix(__0, "mine_range");
    if (rngMul > Fix.One && MineScanRadF != null) {
     MineScanRadF.SetValue(mine, (Fix)MineScanRadF.GetValue(mine) * rngMul);
    }
    ApplyMineStealth(mine, __0);
    return;
   }

   var mis = go.GetComponent<Missile>();
   if (mis != null) {
    Fix spdMul = PerkRuntime.IncreaseFix(__0, "missile_speed");
    if (spdMul > Fix.One) {
     mis.minimumForwardsSpeed = mis.minimumForwardsSpeed * spdMul;
     mis.accel = mis.accel * spdMul;
    }
    if (body != null) {
     int sz = (int)Math.Round(PerkRuntime.Val(__0, "missile_size"));
     if (sz > 0) body.Scale = Fix.Clamp(body.Scale + PerkRuntime.GrowthStageDelta(sz), (Fix)0.3, (Fix)3L);
    }
   }
  }

  // ==================== THROW ITEM FIRE (EXTRA GRENADES / EXTRA SMOKE / BH ECHO) ====================
  public static void ThrowItemFirePostfix(ThrowItem2 __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)TiInfoF.GetValue(__instance);
   int pid = info.playerId;
   var firedBody = TiBodyF.GetValue(__instance) as BoplBody;
   if (firedBody == null || firedBody.IsDestroyed) return;
   // ThrowItem2.Fire() uses AddForce(..., ForceMode2D.Impulse) which queues force into DetPhysics
   // without changing firedBody.velocity until end of tick — compute the exact vanilla throw impulse!
   Vec2 dir = Vec2.NormalizedSafe((Vec2)TiDirF.GetValue(__instance));
   if (dir == Vec2.zero) dir = Vec2.right;
   Fix fireStamp = TiFireTimeF != null ? (Fix)TiFireTimeF.GetValue(__instance) : Fix.Zero;
   Fix chargeT = Fix.Clamp01(fireStamp * __instance.ThrowForceGainSpeed);
   Fix throwForce = Fix.Lerp(__instance.minThrowForce, __instance.maxThrowForce, chargeT);
   var playerBody = TiPlayerBodyF != null ? TiPlayerBodyF.GetValue(__instance) as PlayerBody : null;
   Fix pScale = playerBody != null && playerBody.fixtrans != null ? playerBody.fixtrans.Scale : Fix.One;
   Fix impulseMag = pScale * throwForce;

   bool isGrenade = __instance.isExplosiveGrenade && firedBody.GetComponent<Grenade>() != null;
   bool isSmoke = firedBody.GetComponent<SmokeGrenadeExplode2>() != null;
   bool isMine = firedBody.GetComponent<Mine>() != null;

   // Mine Launcher Unique: launch placed Mines straight toward cursor like a Magnet Gun throw!
   if (isMine && PerkRuntime.Has(pid, "mine_launcher")) {
    var mp = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
    Vec2 launchDir = mp != null ? Vec2.NormalizedSafe(mp.AimVector()) : dir;
    if (launchDir == Vec2.zero) launchDir = dir;
    dir = launchDir;
    firedBody.velocity = launchDir * (Fix)22L;
    firedBody.AddForce(launchDir * (Fix)22L * pScale, ForceMode2D.Impulse);
    impulseMag = Fix.Max(impulseMag, (Fix)28L * pScale);
   }

   // Spontaneous Combustion Unique (Smoke): every 2nd throw instantly detonates on impact!
   bool thisSmokeCombusts = false;
   if (isSmoke && PerkRuntime.Has(pid, "smoke_combust")) {
    int cnt;
    PerkRuntime.SmokeThrowCountByPlayer.TryGetValue(pid, out cnt);
    cnt++;
    PerkRuntime.SmokeThrowCountByPlayer[pid] = cnt;
    if (cnt % 2 == 0) {
     thisSmokeCombusts = true;
     CombustSmokeIds.Add(firedBody.gameObject.GetInstanceID());
    }
   }

   // Larpa Rare (Grenade): thrown grenades drop stationary gravity-affected copies every 1s/0.5s/0.25s (copies don't inherit)
   Fix larpaInterval = Fix.Zero;
   if (isGrenade && PerkRuntime.Has(pid, "grenade_larpa")) {
    larpaInterval = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "grenade_larpa"));
    if (larpaInterval > Fix.Zero && !LarpaCopyIds.Contains(firedBody.GetInstanceID())) {
     LarpaGrenades.Add(new LarpaGrenadeEntry {
      Body = firedBody,
      Prefab = __instance.ItemPrefab ?? PerkRuntime.GrenadePrefab,
      OwnerId = pid,
      Interval = larpaInterval,
      Timer = larpaInterval
     });
    }
   }

   int extra = 0;
   if (isGrenade) extra = (int)Math.Round(PerkRuntime.Val(pid, "grenade_extra"));
   else if (isSmoke) extra = (int)Math.Round(PerkRuntime.Val(pid, "smoke_extra"));

   if (extra > 0 && __instance.ItemPrefab != null) {
    Vec2[] dirs = PerkRuntime.BuildFanDirections(dir, extra, 10.0);
    for (int i = 1; i < dirs.Length; i++) {
     Vec2 spawnPos = firedBody.position + dirs[i] * (Fix)0.8;
     var ex = SpawnExtraThrownItem(__instance.ItemPrefab, spawnPos, dirs[i] * impulseMag, pid, isGrenade, true);
     if (ex != null) {
      if (thisSmokeCombusts) CombustSmokeIds.Add(ex.gameObject.GetInstanceID());
      if (isGrenade && larpaInterval > Fix.Zero) {
       LarpaGrenades.Add(new LarpaGrenadeEntry {
        Body = ex,
        Prefab = __instance.ItemPrefab ?? PerkRuntime.GrenadePrefab,
        OwnerId = pid,
        Interval = larpaInterval,
        Timer = larpaInterval
       });
      }
     }
    }
   }

   // Black Hole Void Echo Unique: echo Grenade, Smoke, Mine from owned black holes!
   if (!PerkRuntime.SuppressBlackHoleEcho && (isGrenade || isSmoke || isMine) && PerkRuntime.Has(pid, "bh_echo") && __instance.ItemPrefab != null) {
    WeaponPerks_ArenaAndSpells.EchoProjectileFromBlackHoles(pid, dir, impulseMag, __instance.ItemPrefab, isGrenade, false);
   }
   // Teleport Portal Echo Unique: echo Grenade, Smoke, Mine from owned Teleport markers!
   if (!PerkRuntime.SuppressTeleportEcho && (isGrenade || isSmoke || isMine) && PerkRuntime.Has(pid, "tp_echo") && __instance.ItemPrefab != null) {
    BoplBody tpPrefab = __instance.ItemPrefab;
    WeaponPerks_Mobility.EchoProjectileFromTeleports(pid, dir, delegate(Vec2 sp, Vec2 sd) {
     SpawnExtraThrownItem(tpPrefab, sp, sd * impulseMag, pid, isGrenade, true);
    });
   }
  }

  public static BoplBody SpawnExtraThrownItem(BoplBody prefab, Vec2 pos, Vec2 velOrImpulse, int pid, bool isGrenade, bool applyAsImpulse = false) {
   var b = FixTransform.InstantiateFixed(prefab, pos);
   var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
   if (p != null) b.Scale = p.Scale;
   var item = b.GetComponent<Item>();
   if (item != null) item.OwnerId = pid;
   var dc = b.GetComponent<DPhysicsCircle>();
   if (dc != null && !dc.initHasBeenCalled) dc.ManualInit();
   if (applyAsImpulse) {
    b.AddForce(velOrImpulse, ForceMode2D.Impulse);
   } else {
    b.StartVelocity = velOrImpulse;
    b.velocity = velOrImpulse;
   }
   var g = b.GetComponent<Grenade>();
   if (g != null) {
    g.Initialize(null);
    g.hasBeenThrown = true;
    // Smoke bombs rely on Grenade.DetonatesOnOwner to explode on impact; arm quickly so echoed/extra smoke doesn't bounce around!
    bool isSmoke = b.GetComponent<SmokeGrenadeExplode2>() != null;
    if (isSmoke) {
     g.DelayedEnableHurtOwner(PerkRuntime.SuppressBlackHoleEcho ? (Fix)0.04 : (Fix)0.12);
    } else if (isGrenade) {
     g.DelayedEnableHurtOwner((Fix)0.25);
    }
   }
   return b;
  }

  // ==================== GRENADE EXPLOSION & BOUNCE & CLUSTER ====================
  static int pendingExplosionOwner = -1;
  static string pendingExplosionSource = null;

  public static void GrenadeDetonatePrefix(GrenadeExplode __instance) {
   if (!Plugin.Active || __instance == null) return;
   var item = __instance.GetComponent<Item>();
   pendingExplosionOwner = item != null ? item.OwnerId : -1;
   pendingExplosionSource = "Grenade";
  }

  public static void GrenadeDetonatePostfix(GrenadeExplode __instance) {
   int owner = pendingExplosionOwner;
   pendingExplosionOwner = -1;
   pendingExplosionSource = null;
   if (!Plugin.Active || __instance == null || owner <= 0) return;
   // Ensure ONLY true Grenade explosions trigger Chaos Shrapnel (never Smoke or non-grenade objects!)
   if (__instance.GetComponent<Grenade>() == null || __instance.GetComponent<SmokeGrenadeExplode2>() != null) return;

   // Chaos Shrapnel Unique: launch evenly spaced random projectiles far enough out + brief immunity from parent blast & siblings!
   if (PerkRuntime.Has(owner, "grenade_cluster")) {
    int depth;
    PerkRuntime.GrenadeRecursionDepth.TryGetValue(__instance.gameObject.GetInstanceID(), out depth);
    int maxRec = 8;
    var def = Catalog.Perk("grenade_cluster");
    if (def != null && def.Val(1) > 0) maxRec = (int)Math.Round(def.Val(1));
    int count = def != null && def.Val(0) > 0 ? (int)Math.Round(def.Val(0)) : 3;
    if (depth < maxRec && count > 0) {
     var ft = __instance.GetComponent<FixTransform>();
     Vec2 origin = ft != null ? ft.position : Vec2.zero;
     Fix baseScale = ft != null ? Fix.Max(Fix.One, ft.Scale) : Fix.One;
     Fix expMul = PerkRuntime.IncreaseFix(owner, "grenade_exp_size");
     Fix spawnDist = (Fix)2.6 * Fix.Min((Fix)2.5, baseScale * Fix.Sqrt(expMul));
     Fix baseAng = Updater.RandomFix(Fix.Zero, Fix.PiTimes2);
     Fix stepAng = Fix.PiTimes2 / (Fix)count;
     int safeUntil = Updater.SimulationTicks + 16;
     for (int i = 0; i < count; i++) {
      Fix jitter = Updater.RandomFix((Fix)(-0.18), (Fix)0.18);
      Fix ang = baseAng + stepAng * (Fix)i + jitter;
      Vec2 dir = Vec2.NormalizedSafe(new Vec2(ang));
      if (dir == Vec2.zero) dir = Vec2.up;
      SpawnChaosProjectile(origin + dir * spawnDist, dir, owner, depth + 1, safeUntil);
     }
    }
   }
  }

  static void SpawnChaosProjectile(Vec2 pos, Vec2 dir, int ownerId, int nextDepth, int safeUntilTick) {
   // Pool: 0=Arrow, 1=Grenade, 2=Smoke, 3=Mine, 4=Missile
   int pick = Updater.RandomInt(0, 5);
   if (pick == 0 && PerkRuntime.ArrowPrefab != null) {
    var a = FixTransform.InstantiateFixed(PerkRuntime.ArrowPrefab, pos);
    a.velocity = dir * (Fix)32L;
    a.up = dir;
    var proj = a.GetComponent<Projectile>();
    if (proj != null) { proj.SetPlayerId(ownerId); proj.DelayedEnableHurtOwner((Fix)0.3); }
    PerkRuntime.ChaosShrapnelSafeUntilTick[a.gameObject.GetInstanceID()] = safeUntilTick;
   } else if (pick == 1 && PerkRuntime.GrenadePrefab != null) {
    var g = SpawnExtraThrownItem(PerkRuntime.GrenadePrefab, pos, dir * (Fix)24L, ownerId, true);
    if (g != null) {
     int gid = g.gameObject.GetInstanceID();
     PerkRuntime.GrenadeRecursionDepth[gid] = nextDepth;
     PerkRuntime.ChaosShrapnelSafeUntilTick[gid] = safeUntilTick;
    }
   } else if (pick == 2 && PerkRuntime.SmokeGrenadePrefab != null) {
    var sm = SpawnExtraThrownItem(PerkRuntime.SmokeGrenadePrefab, pos, dir * (Fix)22L, ownerId, false);
    if (sm != null) PerkRuntime.ChaosShrapnelSafeUntilTick[sm.gameObject.GetInstanceID()] = safeUntilTick;
   } else if (pick == 3 && PerkRuntime.MinePrefab != null) {
    var m = PerkRuntime.SpawnMineAt(pos, ownerId);
    if (m != null) {
     m.velocity = dir * (Fix)18L;
     PerkRuntime.ChaosShrapnelSafeUntilTick[m.gameObject.GetInstanceID()] = safeUntilTick;
    }
   } else if (PerkRuntime.MissilePrefab != null) {
    var ms = FixTransform.InstantiateFixed(PerkRuntime.MissilePrefab, pos);
    ms.velocity = dir * (Fix)24L;
    ms.up = dir;
    var it = ms.GetComponent<Item>();
    if (it != null) it.OwnerId = ownerId;
    PerkRuntime.ChaosShrapnelSafeUntilTick[ms.gameObject.GetInstanceID()] = safeUntilTick;
   }
  }

  // Prevent Chaos Shrapnel grenades from immediately detonating on the parent blast or sibling shrapnel!
  public static bool GrenadeCollidePrefix(GrenadeExplode __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return true;
   int safeUntil;
   if (PerkRuntime.ChaosShrapnelSafeUntilTick.TryGetValue(__instance.gameObject.GetInstanceID(), out safeUntil) && Updater.SimulationTicks <= safeUntil) {
    if (__0.layer == LayerMask.NameToLayer("Explosion") || __0.layer == LayerMask.NameToLayer("Projectile") || __0.layer == LayerMask.NameToLayer("item")) {
     return false;
    }
   }
   return true;
  }

  // Cluster Bounce Rare: explode on first 1/2/3 wall bounces without despawning!
  public static void GrenadeCollidePostfix(GrenadeExplode __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   if (__0.layer != LayerMask.NameToLayer("wall")) return;
   var item = __instance.GetComponent<Item>();
   if (item == null || item.OwnerId <= 0) return;
   int pid = item.OwnerId;
   int maxBounces = (int)Math.Round(PerkRuntime.Val(pid, "grenade_bounce_explode"));
   if (maxBounces <= 0) return;
   int gid = __instance.GetInstanceID();
   int lastTick;
   if (PerkRuntime.GrenadeLastBounceTick.TryGetValue(gid, out lastTick) && Updater.SimulationTicks - lastTick < 6) return;
   int done;
   PerkRuntime.GrenadeWallBounces.TryGetValue(gid, out done);
   if (done >= maxBounces) return;
   PerkRuntime.GrenadeWallBounces[gid] = done + 1;
   PerkRuntime.GrenadeLastBounceTick[gid] = Updater.SimulationTicks;
   var ft = __instance.GetComponent<FixTransform>();
   Vec2 pos = ft != null ? ft.position : Vec2.zero;
   Fix scale = PerkRuntime.IncreaseFix(pid, "grenade_exp_size");
   PerkRuntime.SpawnExplosion(pos, scale, pid, true);
  }

  // ==================== SMOKE ====================
  public static bool SmokeSpawnCloudPrefix(SmokeGrenadeExplode2 __instance) {
   if (!Plugin.Active || __instance == null) return true;
   var item = __instance.GetComponent<Item>();
   int pid = item != null ? item.OwnerId : -1;
   if (pid <= 0) return true;
   int sizeStages = (int)Math.Round(PerkRuntime.Val(pid, "smoke_size"));
   bool lineMode = PerkRuntime.Has(pid, "smoke_line");
   bool combust = CombustSmokeIds.Remove(__instance.gameObject.GetInstanceID());
   Fix scale = Fix.One + PerkRuntime.GrowthStageDelta(sizeStages);

   if (!lineMode && sizeStages <= 0 && !PerkRuntime.Has(pid, "smoke_toxic") && !PerkRuntime.Has(pid, "smoke_teargas") && !combust) return true;

   var ft = SmokeExplodeFtF != null ? SmokeExplodeFtF.GetValue(__instance) as FixTransform : __instance.GetComponent<FixTransform>();
   Vec2 origin = ft != null ? ft.position : Vec2.zero;

   if (lineMode) {
    Vec2 targetPos; SlimeController sc;
    Vec2 dir = Vec2.right;
    if (PerkRuntime.FindNearestEnemy(pid, origin, out targetPos, out sc)) {
     dir = Vec2.NormalizedSafe(targetPos - origin);
     if (dir == Vec2.zero) dir = Vec2.right;
    }
    int count = __instance.cloudOffsets != null && __instance.cloudOffsets.Length > 0 ? __instance.cloudOffsets.Length : 6;
    Fix spacing = (Fix)2.2 * __instance.spread;
    for (int i = 0; i < count; i++) {
     Vec2 pos = origin + dir * (spacing * (Fix)i);
     PerkRuntime.SpawnSmokeCloud(pos, scale, pid);
    }
    if (combust) PerkRuntime.SpawnExplosion(origin, scale, pid, true);
    return false;
   }

   // Circle mode with size/toxic/teargas/combust tracking
   if (__instance.cloudOffsets != null && __instance.cloudOffsets.Length > 0) {
    for (int i = 0; i < __instance.cloudOffsets.Length; i++) {
     Vec2 pos = origin + __instance.cloudOffsets[i] * __instance.spread;
     PerkRuntime.SpawnSmokeCloud(pos, scale, pid);
    }
    if (combust) PerkRuntime.SpawnExplosion(origin, scale, pid, true);
    return false;
   }
   if (combust) PerkRuntime.SpawnExplosion(origin, scale, pid, true);
   return true;
  }

  // Remote Detonation Unique (Smoke):
  // First ignited cloud spawns an expanding circular wave that ignites all unignited smoke clouds across the stage!
  // Clouds activated by another smoke cloud do NOT perform this global check.
  public static void SmokeCollidePrefix(FlammableSmoke __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null || __0.colliderPP.fixTrans == null) return;
   if (PerkRuntime.SmokeExplosionIds.Contains(__0.colliderPP.fixTrans.gameObject.GetInstanceID())) {
    PerkRuntime.WaveIgnitedSmokes.Add(__instance.GetInstanceID());
   }
  }

  public static void SmokeIgnitePrefix(FlammableSmoke __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   if (SmokeTimeDetF != null && (Fix)SmokeTimeDetF.GetValue(__instance) >= Fix.Zero) return;
   int smId = __instance.GetInstanceID();
   if (PerkRuntime.WaveIgnitedSmokes.Contains(smId)) return;

   int owner = 0;
   var it = SmokeItemF != null ? SmokeItemF.GetValue(__instance) as Item : __instance.GetComponent<Item>();
   if (it != null) owner = it.OwnerId;
   if (owner <= 0) PerkRuntime.SmokeOwnerById.TryGetValue(smId, out owner);

   bool shouldChain = owner > 0 && PerkRuntime.Has(owner, "smoke_chain");
   if (!shouldChain && Plugin.Match != null) {
    foreach (var kv in Plugin.Match.Builds) {
     if (PerkRuntime.Has(kv.Key, "smoke_chain")) { shouldChain = true; break; }
    }
   }
   if (!shouldChain) return;

   var ft = SmokeFtF != null ? SmokeFtF.GetValue(__instance) as FixTransform : __instance.GetComponent<FixTransform>();
   if (ft == null) return;
   PerkRuntime.SmokeWaves.Add(new SmokeDetonationWave {
    Origin = ft.position,
    Radius = (Fix)2L,
    MaxRadius = (Fix)160L,
    Speed = (Fix)45L
   });
  }

  public static void SmokeUpdatePrefix() {
   insideSmokeDetonation = true;
  }

  public static void SmokeUpdatePostfix() {
   insideSmokeDetonation = false;
  }

  // ==================== BOW / ARROW ====================
  public static void BowEnterPostfix(BowTransform __instance) {
   if (!Plugin.Active || __instance == null) return;
   PerkRuntime.BowChargeAccum[__instance.GetInstanceID()] = Fix.Zero;
  }

  // Quick Nock Common (+20%/tier charging speed): deterministically accelerate Bow "load" animation!
  public static void BowUpdatePrefix(BowTransform __instance) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)BowInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (pid <= 0 || GameTime.IsTimeStoppedFor(pid)) return;
   if (BowIsLoadingF == null || !(bool)BowIsLoadingF.GetValue(__instance)) return;
   if (BowHasFiredF != null && (bool)BowHasFiredF.GetValue(__instance)) return;
   Fix chMul = PerkRuntime.IncreaseFix(pid, "bow_charge");
   if (chMul <= Fix.One || BowAnimF == null) return;
   var anim = BowAnimF.GetValue(__instance) as SpriteAnimator;
   if (anim == null) return;
   int id = __instance.GetInstanceID();
   Fix acc;
   PerkRuntime.BowChargeAccum.TryGetValue(id, out acc);
   acc += (chMul - Fix.One);
   int guard = 0;
   while (acc >= Fix.One && guard < 12) {
    acc -= Fix.One;
    guard++;
    anim.UpdateAnimations();
    if (!(bool)BowIsLoadingF.GetValue(__instance)) { acc = Fix.Zero; break; }
   }
   PerkRuntime.BowChargeAccum[id] = acc;
  }

  // Non-Newtonian Solid Unique: keep arrow gravity at zero throughout flight!
  public static void ArrowUpdatePostfix(Arrow __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   if (!PerkRuntime.ZeroGArrows.Contains(__instance.GetInstanceID())) return;
   var body = ArrowBodyF != null ? ArrowBodyF.GetValue(__instance) as BoplBody : null;
   if (body != null) body.gravityScale = Fix.Zero;
   var hb = ArrowHitboxF != null ? ArrowHitboxF.GetValue(__instance) as DPhysicsCircle : null;
   if (hb != null && hb.initHasBeenCalled) {
    int cIdx = DetPhysics.Get().circles.ColliderIndex(hb.pp.instanceId);
    if (cIdx >= 0) DetPhysics.Get().circles.physicsBodies[cIdx].gravityScale = Fix.Zero;
   }
  }
  public static void BowShootPostfix(BowTransform __instance, Vec2 __0) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)BowInfoF.GetValue(__instance);
   int pid = info.playerId;
   Vec2 dir = Vec2.NormalizedSafe(__0);
   if (dir == Vec2.zero) dir = Vec2.right;

   // Find the arrow that was just fired (most recent in RingBuffer)
   var buf = BowArrowsBufF != null ? BowArrowsBufF.GetValue(__instance) as RingBuffer<BoplBody> : null;
   BoplBody primary = null;
   if (buf != null && buf.Length > 0) {
    for (int i = buf.Length - 1; i >= 0; i--) {
     if (buf[i] != null && !buf[i].IsDestroyed) { primary = buf[i]; break; }
    }
   }
   if (primary != null) ConfigureArrow(primary, pid);

   // Multi-Shot Rare (+1 arrow/tier at 10-degree offsets)
   int extra = (int)Math.Round(PerkRuntime.Val(pid, "bow_extra"));
   var prefab = BowArrowPrefabF != null ? BowArrowPrefabF.GetValue(__instance) as BoplBody : PerkRuntime.ArrowPrefab;
   if (extra > 0 && prefab != null && primary != null) {
    Fix speed = Vec2.Magnitude(primary.velocity);
    Vec2[] dirs = PerkRuntime.BuildFanDirections(dir, extra, 10.0);
    for (int i = 1; i < dirs.Length; i++) {
     var a = FixTransform.InstantiateFixed(prefab, primary.position + dirs[i] * (Fix)0.7);
     a.velocity = dirs[i] * speed;
     a.up = dirs[i];
     var proj = a.GetComponent<Projectile>();
     if (proj != null) { proj.SetPlayerId(pid); proj.DelayedEnableHurtOwner((Fix)0.3); }
     ConfigureArrow(a, pid);
    }
   }

   // Barrage Rare (+1/+2/+3 follow-up volleys right after first shot; stacks with Multi-Shot up to 16 arrows!)
   int barrage = (int)Math.Round(PerkRuntime.Val(pid, "bow_barrage"));
   if (barrage > 0 && prefab != null && primary != null) {
    Fix bSpeed = Vec2.Magnitude(primary.velocity);
    for (int k = 1; k <= barrage; k++) {
     PendingBowBarrages.Add(new BowBarrageEntry {
      OwnerId = pid,
      Dir = dir,
      Speed = bSpeed,
      Prefab = prefab,
      Delay = (Fix)0.11 * (Fix)k,
      ExtraFan = extra
     });
    }
   }

   // Black Hole Void Echo Unique
   if (!PerkRuntime.SuppressBlackHoleEcho && PerkRuntime.Has(pid, "bh_echo") && prefab != null && primary != null) {
    WeaponPerks_ArenaAndSpells.EchoProjectileFromBlackHoles(pid, dir, Vec2.Magnitude(primary.velocity), prefab, false, true);
   }
   // Teleport Portal Echo Unique
   if (!PerkRuntime.SuppressTeleportEcho && PerkRuntime.Has(pid, "tp_echo") && prefab != null && primary != null) {
    Fix tpSpeed = Vec2.Magnitude(primary.velocity);
    WeaponPerks_Mobility.EchoProjectileFromTeleports(pid, dir, delegate(Vec2 sp, Vec2 sd) {
     var a = FixTransform.InstantiateFixed(prefab, sp);
     a.velocity = sd * tpSpeed;
     a.up = sd;
     var proj = a.GetComponent<Projectile>();
     if (proj != null) { proj.SetPlayerId(pid); proj.DelayedEnableHurtOwner((Fix)0.3); }
     ConfigureArrow(a, pid);
    });
   }
  }

  public static void ConfigureArrow(BoplBody arrowBody, int pid) {
   if (arrowBody == null || arrowBody.IsDestroyed) return;
   int sz = (int)Math.Round(PerkRuntime.Val(pid, "bow_size"));
   if (sz > 0) arrowBody.Scale = Fix.Clamp(arrowBody.Scale + PerkRuntime.GrowthStageDelta(sz), (Fix)0.3, (Fix)3L);
   if (PerkRuntime.IsPlayerInvisible(pid) && PerkRuntime.Has(pid, "invis_proj")) {
    PerkRuntime.ApplyInvisibilityVisual(arrowBody.gameObject, pid, true);
   }
   int homLvl = PerkRuntime.Level(pid, "bow_homing");
   if (homLvl > 0) {
    Fix rate = homLvl == 1 ? (Fix)3.5 : (homLvl == 2 ? (Fix)6.5 : (Fix)10L);
    PerkRuntime.HomingObjects.Add(new HomingEntry {
     Body = arrowBody, OwnerId = pid, TurnRate = rate, MinSpeed = (Fix)14L, IsBoulder = false
    });
   }
   if (PerkRuntime.Has(pid, "bow_ricochet")) {
    var arrow = arrowBody.GetComponent<Arrow>();
    if (arrow != null) {
     int b = (int)Math.Round(PerkRuntime.Val(pid, "bow_ricochet"));
     PerkRuntime.ArrowRicochetsLeft[arrow.GetInstanceID()] = Math.Max(1, b);
    }
   }
   // Non-Newtonian Solid Unique: arrows are not affected by gravity!
   if (PerkRuntime.Has(pid, "bow_no_gravity")) {
    arrowBody.gravityScale = Fix.Zero;
    var dc = arrowBody.GetComponent<DPhysicsCircle>();
    if (dc != null && dc.initHasBeenCalled) {
     int cIdx = DetPhysics.Get().circles.ColliderIndex(dc.pp.instanceId);
     if (cIdx >= 0) DetPhysics.Get().circles.physicsBodies[cIdx].gravityScale = Fix.Zero;
    }
    var arrow = arrowBody.GetComponent<Arrow>();
    if (arrow != null) PerkRuntime.ZeroGArrows.Add(arrow.GetInstanceID());
   }
  }

  public static bool ArrowCollidePrefix(Arrow __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return true;
   if ((bool)ArrowHasLandedF.GetValue(__instance)) return true;
   var proj = __instance.GetComponent<Projectile>();
   int pid = proj != null ? proj.GetPlayerId() : 0;
   if (pid <= 0) return true;

   int playerLayer = LayerMask.NameToLayer("Player");
   int wallLayer = LayerMask.NameToLayer("wall");
   // Ignore collisions with the shooter while self-damage is still disabled (prevents exploding in player's face on launch!)
   if (__0.layer == playerLayer) {
    var hitFt = __0.colliderPP.fixTrans;
    if (hitFt != null) {
     var holder = hitFt.GetComponent<IPlayerIdHolder>();
     if (holder != null && holder.GetPlayerId() == pid && (proj == null || !proj.canHurtOwner)) {
      return true;
     }
    }
   } else if (!Tools.LayerMaskContains(__instance.StickTo, __0.layer)) {
    return true;
   }

   int aid = __instance.GetInstanceID();
   var body = ArrowBodyF.GetValue(__instance) as BoplBody;

   // Ricochet Arrows Unique: bounce off walls up to 3 times instead of sticking!
   int bouncesLeft;
   if (__0.layer == wallLayer && PerkRuntime.ArrowRicochetsLeft.TryGetValue(aid, out bouncesLeft) && bouncesLeft > 0) {
    int lastT;
    if (PerkRuntime.ArrowLastBounceTick.TryGetValue(aid, out lastT) && Updater.SimulationTicks - lastT < 6) {
     return false;
    }
    if (body != null) {
     Vec2 v = body.velocity;
     Vec2 n = Vec2.zero;
     if (__0.colliderPP.fixTrans != null) {
      var srr = __0.colliderPP.fixTrans.GetComponent<StickyRoundedRectangle>();
      if (srr != null && !srr.IsDestroyed) n = srr.currentNormal(body.position);
     }
     if (n == Vec2.zero) n = Vec2.NormalizedSafe(__0.normal);
     if (n == Vec2.zero) n = Vec2.up;
     // Ensure normal points strictly AGAINST incoming velocity (outward from wall)
     if (Vec2.Dot(v, n) > Fix.Zero) n = -n;
     Vec2 reflected = v - (Fix)2L * Vec2.Dot(v, n) * n;
     if (Vec2.SqrMagnitude(reflected) < (Fix)4L) reflected = n * (Fix)18L;
     var hb = ArrowHitboxF.GetValue(__instance) as DPhysicsCircle;
     Fix pushDist = (hb != null ? hb.radius * body.Scale : (Fix)0.4) + (Fix)0.65;
     body.velocity = reflected;
     body.position = __0.contactPoint + n * pushDist;
     body.up = Vec2.NormalizedSafe(reflected);
     PerkRuntime.ArrowRicochetsLeft[aid] = bouncesLeft - 1;
     PerkRuntime.ArrowLastBounceTick[aid] = Updater.SimulationTicks;

     // If Explosive Arrows is ALSO owned, detonate at bounce point
     if (PerkRuntime.Has(pid, "bow_explosive")) {
      Fix basePct = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "bow_explosive") / 100.0);
      PerkRuntime.SpawnExplosion(__0.contactPoint, basePct * body.Scale, pid, true);
     }
     AudioManager.Get().Play("arrowHit");
     return false;
    }
   }

   // Explosive Arrows Rare: impact explosion (T1:50%, T2:75%, T3:100% base grenade * arrow scale)
   if (PerkRuntime.Has(pid, "bow_explosive") && PerkRuntime.ArrowExploded.Add(aid)) {
    Vec2 pos = body != null ? body.position : __0.contactPoint;
    Fix arrowScale = body != null ? body.Scale : Fix.One;
    Fix basePct = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "bow_explosive") / 100.0);
    PerkRuntime.SpawnExplosion(pos, basePct * arrowScale, pid, true);
   }

   return true;
  }

  public static void ArrowCollidePostfix(Arrow __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   bool landed = (bool)ArrowHasLandedF.GetValue(__instance);
   if (!landed) return;
   var proj = __instance.GetComponent<Projectile>();
   int pid = proj != null ? proj.GetPlayerId() : 0;
   if (pid <= 0 || !PerkRuntime.Has(pid, "bow_stuck_lethal")) return;
   // Lethal Thorns Unique: stuck arrows remain lethal (including to owner) and despawn after 5s!
   __instance.gameObject.layer = LayerMask.NameToLayer("Projectile");
   if (proj != null) proj.canHurtOwner = true;
   var hb = ArrowHitboxF.GetValue(__instance) as DPhysicsCircle;
   if (hb != null) hb.enabled = true;
   int aid = __instance.GetInstanceID();
   PerkRuntime.StuckArrowOwners[aid] = pid;
   if (!PerkRuntime.StuckArrowTimers.ContainsKey(aid)) {
    PerkRuntime.StuckArrowTimers[aid] = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "bow_stuck_lethal"));
   }
  }

  // ==================== MISSILE / SPARKSHOT ====================
  public static void SparkFirePostfix(SparkShot __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)SparkInfoF.GetValue(__instance);
   int pid = info.playerId;
   ApplyStatic(__instance.gameObject, pid, "Missile");
   var mis = SparkMissileF.GetValue(__instance) as Missile;
   var mb = SparkBodyF.GetValue(__instance) as BoplBody;
   if (mis == null || mb == null) return;

   int mid = mis.GetInstanceID();
   // Heavy Missile spawn safety: push oversized missiles cleanly forward of the caster + brief owner collision grace!
   if (mb.Scale > Fix.One) {
    Vec2 pushDir = Vec2.NormalizedSafe(mb.up);
    if (pushDir == Vec2.zero) pushDir = Vec2.up;
    Vec2 shifted = mb.position + pushDir * (mb.Scale - Fix.One) * (Fix)1.75;
    mb.position = shifted;
    var ft = MissileFixTransF != null ? MissileFixTransF.GetValue(mis) as FixTransform : mis.GetComponent<FixTransform>();
    if (ft != null) ft.position = shifted;
    var col = mis.GetComponent<IPhysicsCollider>();
    if (col != null) col.UpdatePhysicsPositions();
   }
   PerkRuntime.MissileOwnerSafeUntilTick[mid] = Updater.SimulationTicks + 14;

   if (PerkRuntime.Has(pid, "missile_phase")) {
    PerkRuntime.MissilePhaseActive.Add(mid);
    SetMissileTriggerMode(mis, true);
   }

   // Track active missile for Bluetooth Unique!
   RegisterActiveMissile(pid, mis, mb, __instance.SparkRotationSpeed);

   // Black Hole Void Echo Unique
   if (!PerkRuntime.SuppressBlackHoleEcho && PerkRuntime.Has(pid, "bh_echo") && PerkRuntime.MissilePrefab != null) {
    Vec2 dir = Vec2.NormalizedSafe(mb.velocity);
    if (dir != Vec2.zero) WeaponPerks_ArenaAndSpells.EchoProjectileFromBlackHoles(pid, dir, Vec2.Magnitude(mb.velocity), PerkRuntime.MissilePrefab, false, false);
   }
   // Teleport Portal Echo Unique
   if (!PerkRuntime.SuppressTeleportEcho && PerkRuntime.Has(pid, "tp_echo") && PerkRuntime.MissilePrefab != null) {
    Vec2 mDir = Vec2.NormalizedSafe(mb.velocity);
    Fix mSpd = Vec2.Magnitude(mb.velocity);
    if (mDir != Vec2.zero) {
     WeaponPerks_Mobility.EchoProjectileFromTeleports(pid, mDir, delegate(Vec2 sp, Vec2 sd) {
      var mc = FixTransform.InstantiateFixed(PerkRuntime.MissilePrefab, sp);
      mc.velocity = sd * mSpd;
      mc.up = sd;
      var it = mc.GetComponent<Item>();
      if (it != null) it.OwnerId = pid;
     });
    }
   }

   // Remote Pilot Unique: exit player immediately so character can walk/jump while steering missile with aim!
   if (PerkRuntime.Has(pid, "missile_move")) {
    PerkRuntime.RemoteMissiles.Add(new RemoteMissileEntry {
     Missile = mis,
     Body = mb,
     OwnerId = pid,
     AbilitySlot = info.AbilityButtonUsedIndex012,
     TurnSpeed = __instance.SparkRotationSpeed,
     Accel = mis.accel,
     MinSpeed = mis.minimumForwardsSpeed,
     Steering = true,
     SpawnTick = Updater.SimulationTicks
    });
    if (SparkFinishM != null) {
     SparkFinishM.Invoke(__instance, null);
    }
   }
  }

  // Kamikaze Speed Unique + Agile Fins smooth anti-vibration steering!
  public static void SparkUpdatePrefix(SparkShot __instance, out Vec2 __state) {
   __state = Vec2.zero;
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)SparkInfoF.GetValue(__instance);
   int pid = info.playerId;
   var mb = SparkBodyF.GetValue(__instance) as BoplBody;
   if (mb != null && !mb.IsDestroyed && mb.HasBeenInitialized) {
    __state = Vec2.NormalizedSafe(mb.velocity);
    if (__state == Vec2.zero) __state = mb.up;
   }
   if (!PerkRuntime.Has(pid, "missile_kamikaze")) return;
   var player = SparkPlayerF.GetValue(__instance) as Player;
   var mis = SparkMissileF.GetValue(__instance) as Missile;
   if (player != null && mb != null && mis != null && player.JumpButton_isDown()) {
    Fix targetSpd = __instance.projectileStartSpeed * (Fix)2L;
    Vec2 dir = Vec2.NormalizedSafe(mb.velocity);
    if (dir != Vec2.zero && Vec2.Magnitude(mb.velocity) < targetSpd) {
     mb.velocity = dir * targetSpd;
    }
   }
  }

  // Agile Fins anti-vibration fix: prevent high SparkRotationSpeed from overshooting the aim vector back and forth!
  public static void SparkUpdatePostfix(SparkShot __instance, Fix __0, Vec2 __state) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy || __state == Vec2.zero) return;
   var info = (PlayerInfo)SparkInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (!PerkRuntime.Has(pid, "missile_turn")) return;
   var mb = SparkBodyF.GetValue(__instance) as BoplBody;
   var player = SparkPlayerF.GetValue(__instance) as Player;
   if (mb == null || mb.IsDestroyed || !mb.HasBeenInitialized || player == null) return;
   if (SparkStateF != null && Convert.ToInt32(SparkStateF.GetValue(__instance)) == 5) return; // State.Exit
   Vec2 aim = player.AimVector();
   if (Vec2.SqrMagnitude(aim) < Constants.DEADZONE * Constants.DEADZONE) return;
   Fix step = GameTime.FixedDeltaTime(player.Id, __0) * __instance.SparkRotationSpeed;
   Vec2 smoothDir = PerkRuntime.SteerVectorSmooth(__state, aim, step);
   if (smoothDir != Vec2.zero) {
    Fix spd = Vec2.Magnitude(mb.velocity);
    mb.up = smoothDir;
    mb.velocity = smoothDir * spd;
   }
  }

  // MIRV Split Rare: splits into 2/3/4 missiles when you stop controlling!
  public static void SparkFinishPrefix(SparkShot __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)SparkInfoF.GetValue(__instance);
   int pid = info.playerId;
   var mis = SparkMissileF.GetValue(__instance) as Missile;
   var mb = SparkBodyF.GetValue(__instance) as BoplBody;
   if (mis == null || mis.IsDestroyed || mb == null || mb.IsDestroyed) return;
   // Do not prematurely split on Remote Pilot launch; TickRemoteMissiles triggers split when player releases control!
   if (PerkRuntime.IsMissileRemotelyControlled(mis.GetInstanceID())) return;
   TryTriggerMirvSplit(mis, mb, pid);
  }

  public static void TryTriggerMirvSplit(Missile mis, BoplBody mb, int pid) {
   if (mis == null || mis.IsDestroyed || mb == null || mb.IsDestroyed) return;
   int totalSplit = (int)Math.Round(PerkRuntime.Val(pid, "missile_split"));
   if (totalSplit >= 2 && PerkRuntime.MissileHasSplit.Add(mis.GetInstanceID()) && PerkRuntime.MissilePrefab != null) {
    Vec2 vel = mb.velocity;
    Fix spd = Fix.Max(mis.minimumForwardsSpeed, Vec2.Magnitude(vel));
    Vec2 dir = spd > (Fix)0.01 ? (vel / spd) : mb.up;
    Vec2[] dirs = PerkRuntime.BuildFanDirections(dir, totalSplit - 1, 14.0);
    Vec2 perp = new Vec2(-dir.y, dir.x);
    Fix sep = (Fix)2.4 * Fix.Max(Fix.One, mb.Scale);
    int groupId = ++PerkRuntime.NextMissileSiblingGroup;
    int safeUntil = Updater.SimulationTicks + 24;
    PerkRuntime.MissileSiblingGroup[mis.GetInstanceID()] = groupId;
    PerkRuntime.MissileSiblingSafeUntilTick[mis.GetInstanceID()] = safeUntil;
    for (int i = 1; i < dirs.Length; i++) {
     int ring = (i + 1) / 2;
     Fix side = (i % 2 == 1) ? Fix.One : -Fix.One;
     Vec2 spawnPos = mb.position + dirs[i] * (sep * (Fix)0.5) + perp * (side * sep * (Fix)ring);
     var clone = FixTransform.InstantiateFixed(PerkRuntime.MissilePrefab, spawnPos);
     clone.velocity = dirs[i] * spd;
     clone.up = dirs[i];
     clone.Scale = mb.Scale;
     var it = clone.GetComponent<Item>();
     if (it != null) {
      PerkRuntime.DuplicationDepth++;
      try { it.OwnerId = pid; } finally { PerkRuntime.DuplicationDepth = Math.Max(0, PerkRuntime.DuplicationDepth - 1); }
     }
     var cm = clone.GetComponent<Missile>();
     if (cm != null) {
      int cmid = cm.GetInstanceID();
      PerkRuntime.MissileHasSplit.Add(cmid);
      PerkRuntime.MissileSiblingGroup[cmid] = groupId;
      PerkRuntime.MissileSiblingSafeUntilTick[cmid] = safeUntil;
      double turnMul = PerkMath.TurnRateMultiplier(PerkRuntime.Val(pid, "missile_turn"));
      RegisterActiveMissile(pid, cm, clone, (Fix)5.5 * PerkRuntime.FixFromDouble(turnMul));
     }
    }
   }
  }

  public static void RegisterActiveMissile(int pid, Missile mis, BoplBody body, Fix turnSpeed) {
   if (pid <= 0 || mis == null || body == null) return;
   List<BluetoothMissileEntry> list;
   if (!PerkRuntime.PlayerActiveMissiles.TryGetValue(pid, out list)) {
    list = new List<BluetoothMissileEntry>();
    PerkRuntime.PlayerActiveMissiles[pid] = list;
   }
   int mid = mis.GetInstanceID();
   for (int i = 0; i < list.Count; i++) {
    if (list[i].Missile != null && list[i].Missile.GetInstanceID() == mid) return;
   }
   list.Add(new BluetoothMissileEntry {
    Missile = mis,
    Body = body,
    OwnerId = pid,
    TurnSpeed = turnSpeed > Fix.Zero ? turnSpeed : (Fix)5.5,
    MinSpeed = mis.minimumForwardsSpeed
   });
  }

  static int FindMissileAbilitySlot(int pid) {
   var slimes = UObj.FindObjectsOfType<SlimeController>();
   for (int i = 0; i < slimes.Length; i++) {
    var sc = slimes[i];
    if (sc == null || sc.IsDestroyed || sc.playerNumber != pid || sc.abilities == null) continue;
    for (int s = 0; s < sc.abilities.Count; s++) {
     var ab = sc.abilities[s];
     if (ab != null && !ab.IsDestroyed && ab.GetComponent<SparkShot>() != null) return s;
    }
   }
   var b = PerkRuntime.EffectiveBuild(pid);
   if (b != null) {
    for (int s = 0; s < b.Weapons.Count; s++) {
     if (String.Equals(b.Weapons[s], "Missile", StringComparison.OrdinalIgnoreCase)) return s;
    }
   }
   return -1;
  }

  // Bluetooth Unique: hold Missile button again to regain control of released active missiles (supports multi-missile + Remote Pilot + MIRV Split)!
  public static void TickBluetoothMissiles(Fix dt) {
   if (GameTime.IsTimeStopped() || PerkRuntime.PlayerActiveMissiles.Count == 0) return;
   var ph = PlayerHandler.Get();
   if (ph == null) return;
   var activeSparks = UObj.FindObjectsOfType<SparkShot>();
   var keys = new List<int>(PerkRuntime.PlayerActiveMissiles.Keys);

   for (int k = 0; k < keys.Count; k++) {
    int pid = keys[k];
    List<BluetoothMissileEntry> list;
    if (!PerkRuntime.PlayerActiveMissiles.TryGetValue(pid, out list) || list == null) continue;
    for (int i = list.Count - 1; i >= 0; i--) {
     var e = list[i];
     if (e.Missile == null || e.Missile.IsDestroyed || e.Body == null || e.Body.IsDestroyed || !e.Missile.gameObject.activeInHierarchy) {
      list.RemoveAt(i);
     }
    }
    var p = ph.GetPlayer(pid);
    if (list.Count == 0 || p == null || !p.IsAlive || !PerkRuntime.Has(pid, "missile_bluetooth")) {
     if (PerkRuntime.BluetoothControllingPlayers.Remove(pid) && p != null) {
      bool hasRemote = false;
      for (int r = 0; r < PerkRuntime.RemoteMissiles.Count; r++) {
       if (PerkRuntime.RemoteMissiles[r].Steering && PerkRuntime.RemoteMissiles[r].OwnerId == pid) { hasRemote = true; break; }
      }
      if (!hasRemote) p.InSparkShot = false;
     }
     continue;
    }

    // Check if player is currently inside an active SparkShot (e.g. just fired a 2nd missile!)
    SparkShot liveSpark = null;
    int sparkMissileId = -1;
    int slot = -1;
    for (int s = 0; s < activeSparks.Length; s++) {
     var ss = activeSparks[s];
     if (ss == null || ss.IsDestroyed || !ss.gameObject.activeInHierarchy) continue;
     var sInfo = (PlayerInfo)SparkInfoF.GetValue(ss);
     if (sInfo.playerId == pid) {
      liveSpark = ss;
      slot = sInfo.AbilityButtonUsedIndex012;
      var sm = SparkMissileF.GetValue(ss) as Missile;
      if (sm != null && !sm.IsDestroyed) sparkMissileId = sm.GetInstanceID();
      break;
     }
    }
    if (slot < 0) slot = FindMissileAbilitySlot(pid);
    bool btnDown = slot >= 0 && p.AbilityButtonIsDown(slot);

    if (liveSpark != null) {
     // Controlling 2+ missiles at once while SparkShot is active: steer all other active missiles too!
     PerkRuntime.BluetoothControllingPlayers.Remove(pid);
     Vec2 aim = Vec2.NormalizedSafe(p.AimVector());
     for (int i = 0; i < list.Count; i++) {
      var bm = list[i];
      int mid = bm.Missile.GetInstanceID();
      if (mid == sparkMissileId || PerkRuntime.IsMissileRemotelyControlled(mid)) continue;
      SteerBluetoothMissile(bm, pid, p, aim, dt);
     }
     continue;
    }

    if (btnDown) {
     PerkRuntime.BluetoothControllingPlayers.Add(pid);
     if (!p.InPlatformTransform && !p.InMachoThrow) {
      p.InSparkShot = true;
      p.CustomAimAbilityPosition = list[0].Body.position;
     }
     Vec2 aim = Vec2.NormalizedSafe(p.AimVector());
     for (int i = 0; i < list.Count; i++) {
      var bm = list[i];
      int mid = bm.Missile.GetInstanceID();
      if (PerkRuntime.IsMissileRemotelyControlled(mid)) continue;
      SteerBluetoothMissile(bm, pid, p, aim, dt);
     }
    } else {
     if (PerkRuntime.BluetoothControllingPlayers.Remove(pid)) {
      bool hasRemote = false;
      for (int r = 0; r < PerkRuntime.RemoteMissiles.Count; r++) {
       if (PerkRuntime.RemoteMissiles[r].Steering && PerkRuntime.RemoteMissiles[r].OwnerId == pid) { hasRemote = true; break; }
      }
      if (!hasRemote) p.InSparkShot = false;
     }
    }
   }
  }

  static void SteerBluetoothMissile(BluetoothMissileEntry bm, int pid, Player p, Vec2 aim, Fix dt) {
   bm.Missile.Stabilize();
   if (PerkRuntime.Has(pid, "missile_phase")) {
    PerkRuntime.MissilePhaseActive.Add(bm.Missile.GetInstanceID());
    SetMissileTriggerMode(bm.Missile, true);
   }
   if (aim != Vec2.zero) {
    Fix step = GameTime.FixedDeltaTime(pid, dt) * bm.TurnSpeed;
    Vec2 curDir = Vec2.NormalizedSafe(bm.Body.velocity);
    if (curDir == Vec2.zero) curDir = bm.Body.up;
    Vec2 nextDir = PerkRuntime.SteerVectorSmooth(curDir, aim, step);
    if (nextDir != Vec2.zero) {
     if (Fix.Abs(Vec2.Dot(aim, bm.Body.up)) < (Fix)0.8) {
      bm.Missile.SteerAnimation(Vec2.Cross(aim, bm.Body.up) < Fix.Zero);
     }
     bm.Body.up = nextDir;
     // Bluetooth: slow missile back down to controlled steering speed when regaining control (unless Kamikaze jump boost is held)!
     Fix spd = bm.MinSpeed;
     if (PerkRuntime.Has(pid, "missile_kamikaze") && p.JumpButton_isDown()) {
      spd = bm.MinSpeed * (Fix)2L;
     }
     bm.Body.velocity = nextDir * spd;
    }
   }
  }

  static void SetMissileTriggerMode(Missile mis, bool makeTrigger) {
   if (mis == null || mis.IsDestroyed) return;
   int mid = mis.GetInstanceID();
   var dp = DetPhysics.Get();
   if (dp == null) return;
   var box = mis.GetComponent<DPhysicsBox>();
   if (box != null && box.initHasBeenCalled) {
    int idx = dp.boxes.ColliderIndex(box.pp.instanceId);
    if (idx >= 0) {
     Fix cur = dp.boxes.physicsBodies[idx].inverseMass;
     if (makeTrigger) {
      if (!PerkRuntime.MissilePhaseOrigInvMass.ContainsKey(mid)) PerkRuntime.MissilePhaseOrigInvMass[mid] = Fix.Abs(cur) > Fix.Zero ? Fix.Abs(cur) : Fix.One;
      dp.boxes.physicsBodies[idx].inverseMass = -PerkRuntime.MissilePhaseOrigInvMass[mid];
     } else {
      Fix orig;
      if (!PerkRuntime.MissilePhaseOrigInvMass.TryGetValue(mid, out orig)) orig = Fix.Abs(cur) > Fix.Zero ? Fix.Abs(cur) : Fix.One;
      dp.boxes.physicsBodies[idx].inverseMass = orig;
      PerkRuntime.MissilePhaseOrigInvMass.Remove(mid);
     }
    }
    return;
   }
   var circ = mis.GetComponent<DPhysicsCircle>();
   if (circ != null && circ.initHasBeenCalled) {
    int idx = dp.circles.ColliderIndex(circ.pp.instanceId);
    if (idx >= 0) {
     Fix cur = dp.circles.physicsBodies[idx].inverseMass;
     if (makeTrigger) {
      if (!PerkRuntime.MissilePhaseOrigInvMass.ContainsKey(mid)) PerkRuntime.MissilePhaseOrigInvMass[mid] = Fix.Abs(cur) > Fix.Zero ? Fix.Abs(cur) : Fix.One;
      dp.circles.physicsBodies[idx].inverseMass = -PerkRuntime.MissilePhaseOrigInvMass[mid];
     } else {
      Fix orig;
      if (!PerkRuntime.MissilePhaseOrigInvMass.TryGetValue(mid, out orig)) orig = Fix.Abs(cur) > Fix.Zero ? Fix.Abs(cur) : Fix.One;
      dp.circles.physicsBodies[idx].inverseMass = orig;
      PerkRuntime.MissilePhaseOrigInvMass.Remove(mid);
     }
    }
   }
  }

  // Ghost Missile Unique, Heavy Missile owner spawn grace, Chaos Shrapnel blast grace, & MIRV Split sibling immunity
  public static bool MissileCollidePrefix(Missile __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null) return true;
   int mid = __instance.GetInstanceID();
   if (__0.layer == LayerMask.NameToLayer("wall") && PerkRuntime.MissilePhaseActive.Contains(mid)) {
    return false;
   }
   // Chaos Shrapnel blast & sibling immunity
   int shrapSafe;
   if (PerkRuntime.ChaosShrapnelSafeUntilTick.TryGetValue(__instance.gameObject.GetInstanceID(), out shrapSafe) && Updater.SimulationTicks <= shrapSafe) {
    if (__0.layer == LayerMask.NameToLayer("Explosion") || __0.layer == LayerMask.NameToLayer("Projectile") || __0.layer == LayerMask.NameToLayer("item")) {
     return false;
    }
   }
   // Heavy Missile / spawn grace against owner so big missiles don't explode in caster's face!
   int ownerSafe;
   if (PerkRuntime.MissileOwnerSafeUntilTick.TryGetValue(mid, out ownerSafe) && Updater.SimulationTicks <= ownerSafe) {
    if ((__0.layer == LayerMask.NameToLayer("Player") || __0.layer == LayerMask.NameToLayer("Ability")) && __0.colliderPP.fixTrans != null) {
     var holder = __0.colliderPP.fixTrans.GetComponent<IPlayerIdHolder>();
     var itemOwn = __instance.GetComponent<Item>();
     if (holder != null && itemOwn != null && holder.GetPlayerId() == itemOwn.OwnerId) {
      return false;
     }
    }
   }
   int grpA, safeA;
   if (PerkRuntime.MissileSiblingGroup.TryGetValue(mid, out grpA) &&
    PerkRuntime.MissileSiblingSafeUntilTick.TryGetValue(mid, out safeA) &&
    Updater.SimulationTicks <= safeA &&
    __0.colliderPP.fixTrans != null) {
    var otherMis = __0.colliderPP.fixTrans.GetComponent<Missile>();
    int grpB;
    if (otherMis != null && PerkRuntime.MissileSiblingGroup.TryGetValue(otherMis.GetInstanceID(), out grpB) && grpB == grpA) {
     return false;
    }
   }
   var item = __instance.GetComponent<Item>();
   pendingExplosionOwner = item != null ? item.OwnerId : -1;
   pendingExplosionSource = "Missile";
   return true;
  }

  static Explosion lastMissileExplosion;
  static int lastMissileExplosionOwner = -1;

  public static void MissileCollidePostfix(Missile __instance) {
   if (!Plugin.Active || lastMissileExplosion == null || lastMissileExplosion.IsDestroyed) {
    lastMissileExplosion = null;
    lastMissileExplosionOwner = -1;
    return;
   }
   int owner = lastMissileExplosionOwner;
   var exp = lastMissileExplosion;
   lastMissileExplosion = null;
   lastMissileExplosionOwner = -1;
   if (owner <= 0) return;
   Fix mult = PerkRuntime.IncreaseFix(owner, "missile_exp_size");
   if (mult != Fix.One) {
    // Missile.OnCollide overwrites IPhysicsCollider.Scale = missile.fixTrans.Scale AFTER Explosion.Init(),
    // so apply Warhead Size multiplier here onto BOTH the actual physics hitbox and transform!
    var col = exp.GetComponent<IPhysicsCollider>();
    if (col != null) {
     Fix targetScale = Fix.Clamp(col.Scale * mult, (Fix)0.2, (Fix)6L);
     col.Scale = targetScale;
    } else {
     exp.transform.localScale *= (float)mult;
    }
   }
  }

  static void LaunchAirstrike(int pid, Fix centerX, Fix scale, Fix speed) {
   if (PerkRuntime.MissilePrefab == null) return;
   Fix effScale = Fix.Max((Fix)0.3, scale);
   Fix spacing = Fix.Max((Fix)2.8, (Fix)2.6 * effScale);
   Fix spawnY = SceneBounds.Camera_YMax - (Fix)0.8;
   int groupId = ++PerkRuntime.NextMissileSiblingGroup;
   int safeUntil = Updater.SimulationTicks + 600;
   double turnMul = PerkMath.TurnRateMultiplier(PerkRuntime.Val(pid, "missile_turn"));
   Fix btTurn = (Fix)5.5 * PerkRuntime.FixFromDouble(turnMul);
   for (int i = -2; i <= 2; i++) {
    Vec2 pos = new Vec2(centerX + spacing * (Fix)i, spawnY);
    var clone = FixTransform.InstantiateFixed(PerkRuntime.MissilePrefab, pos);
    clone.up = Vec2.down;
    clone.velocity = Vec2.down * speed;
    clone.Scale = effScale;
    var it = clone.GetComponent<Item>();
    if (it != null) {
     PerkRuntime.DuplicationDepth++;
     try { it.OwnerId = pid; } finally { PerkRuntime.DuplicationDepth = Math.Max(0, PerkRuntime.DuplicationDepth - 1); }
    }
    var cm = clone.GetComponent<Missile>();
    if (cm != null) {
     int cmid = cm.GetInstanceID();
     AirstrikeChildIds.Add(cmid);
     PerkRuntime.MissileHasSplit.Add(cmid);
     PerkRuntime.MissileSiblingGroup[cmid] = groupId;
     PerkRuntime.MissileSiblingSafeUntilTick[cmid] = safeUntil;
     RegisterActiveMissile(pid, cm, clone, btTurn);
    }
   }
  }

  public static void MissileUpdatePostfix(Missile __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   int mid = __instance.GetInstanceID();
   var item = __instance.GetComponent<Item>();
   int pid = item != null ? item.OwnerId : 0;
   var body = MissileBodyF != null ? MissileBodyF.GetValue(__instance) as BoplBody : __instance.GetComponent<BoplBody>();
   var ft = MissileFixTransF != null ? MissileFixTransF.GetValue(__instance) as FixTransform : __instance.GetComponent<FixTransform>();

   // Airstrike Unique: reaching the top edge of the screen sends down 5 parallel rockets from that X position!
   if (pid > 0 && !AirstrikeChildIds.Contains(mid) && PerkRuntime.Has(pid, "missile_airstrike") && body != null && !body.IsDestroyed && !body.IsBeingHeld()) {
    Vec2 mPos = ft != null ? ft.position : body.position;
    if (mPos.y >= SceneBounds.Camera_YMax - (Fix)0.4 && body.velocity.y > Fix.Zero) {
     Fix spd = Fix.Max(__instance.minimumForwardsSpeed, Vec2.Magnitude(body.velocity));
     LaunchAirstrike(pid, mPos.x, body.Scale, spd);
     Updater.DestroyFix(__instance.gameObject);
     return;
    }
   }

   if (!PerkRuntime.MissilePhaseActive.Contains(mid)) return;
   // Keep Ghost Missile collider in trigger mode so DetPhysics lets it pass straight through terrain!
   SetMissileTriggerMode(__instance, true);
   // DetPhysics skips SyncGameObject for IsTrigger() bodies, so integrate position smoothly here!
   if (body != null && !body.IsDestroyed && !GameTime.IsTimeStopped() && !body.IsBeingHeld()) {
    Fix dt = GameTime.FixedDeltaTime(pid > 0 ? pid : Constants.ENVIRONMENTAL_PLAYER_ID, __0);
    Vec2 dir = Vec2.NormalizedSafe(body.velocity);
    if (dir == Vec2.zero) dir = body.up;
    Fix spd = Fix.Max(__instance.minimumForwardsSpeed, Vec2.Magnitude(body.velocity));
    body.velocity = dir * spd;
    Vec2 nextPos = body.position + body.velocity * dt;
    body.position = nextPos;
    if (ft != null) ft.position = nextPos;
    var col = __instance.GetComponent<IPhysicsCollider>();
    if (col != null) col.UpdatePhysicsPositions();
   }
   var p = pid > 0 ? PlayerHandler.Get().GetPlayer(pid) : null;
   bool stillControlled = (p != null && p.InSparkShot) || PerkRuntime.IsMissileRemotelyControlled(mid) || (pid > 0 && PerkRuntime.BluetoothControllingPlayers.Contains(pid));
   if (!stillControlled) {
    // Stay intangible until exiting any wall (per Q20)!
    if (ft != null) {
     var hit = DetPhysics.Get().PointCheckAllRoundedRects(ft.position);
     if (!(bool)hit) {
      SetMissileTriggerMode(__instance, false);
      PerkRuntime.MissilePhaseActive.Remove(mid);
     }
    } else {
     SetMissileTriggerMode(__instance, false);
     PerkRuntime.MissilePhaseActive.Remove(mid);
    }
   }
  }

  // ==================== MINE ====================
  static void ApplyMineStealth(Mine mine, int pid) {
   if (mine == null || !PerkRuntime.Has(pid, "mine_stealth")) return;
   float alpha = (float)(PerkRuntime.Val(pid, "mine_stealth") / 100.0);
   var sr = MineSpriteF != null ? MineSpriteF.GetValue(mine) as SpriteRenderer : mine.GetComponent<SpriteRenderer>();
   if (sr != null) { Color c = sr.color; c.a = alpha; sr.color = c; }
   if (mine.Light != null) { Color lc = mine.Light.color; lc.a = Math.Min(lc.a, alpha); mine.Light.color = lc; }
   if (MineMaxAlphaF != null) MineMaxAlphaF.SetValue(mine, alpha);
  }

  public static void MineVisualUpdatePostfix(Mine __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   var it = MineItemF != null ? MineItemF.GetValue(__instance) as Item : __instance.GetComponent<Item>();
   if (it != null && it.OwnerId > 0 && PerkRuntime.Has(it.OwnerId, "mine_stealth")) {
    ApplyMineStealth(__instance, it.OwnerId);
   }
  }

  public static void MineUpdateSimPostfix(Mine __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed || GameTime.IsTimeStopped()) return;
   var it = MineItemF != null ? MineItemF.GetValue(__instance) as Item : __instance.GetComponent<Item>();
   if (it == null || it.OwnerId <= 0) return;
   int pid = it.OwnerId;
   var state = (Mine.MineState)MineStateF.GetValue(__instance);
   if (state != Mine.MineState.armed && state != Mine.MineState.off) return;
   var body = MineBodyF.GetValue(__instance) as BoplBody;
   if (body == null) return;

   // Stalker Mines Unique: float freely & slowly move toward nearest enemy at all times
   if (PerkRuntime.Has(pid, "mine_homing")) {
    body.gravityScale = Fix.Zero;
    Vec2 targetPos; SlimeController sc;
    if (PerkRuntime.FindNearestEnemy(pid, body.position, out targetPos, out sc)) {
     Vec2 dir = Vec2.NormalizedSafe(targetPos - body.position);
     body.velocity = Vec2.Lerp(body.velocity, dir * (Fix)3.2, (Fix)0.1);
    }
    return;
   }

   // Wandering Mines Unique: 3x faster (13.5), truly random directions (no center bias!), allowed to wander off-screen!
   if (PerkRuntime.Has(pid, "mine_wander")) {
    body.gravityScale = Fix.Zero;
    int id = __instance.GetInstanceID();
    Fix timer;
    PerkRuntime.MineWanderTimer.TryGetValue(id, out timer);
    timer -= __0;
    Vec2 dir;
    if (timer <= Fix.Zero || !PerkRuntime.MineWanderTarget.TryGetValue(id, out dir) || dir == Vec2.zero) {
     Fix ang = Updater.RandomFix(Fix.Zero, Fix.PiTimes2);
     dir = new Vec2(ang);
     PerkRuntime.MineWanderTarget[id] = dir;
     timer = Updater.RandomFix((Fix)0.8, (Fix)2.2);
    }
    PerkRuntime.MineWanderTimer[id] = timer;
    body.velocity = Vec2.Lerp(body.velocity, dir * (Fix)13.5, (Fix)0.12);
   }
  }

  public static void MineDetonatePrefix(Mine __instance) {
   if (!Plugin.Active || __instance == null) return;
   var it = MineItemF != null ? MineItemF.GetValue(__instance) as Item : __instance.GetComponent<Item>();
   pendingExplosionOwner = it != null ? it.OwnerId : -1;
   pendingExplosionSource = "Mine";
  }

  public static void ExplosionInitPostfix(Explosion __instance) {
   if (!Plugin.Active || __instance == null) return;
   if (insideSmokeDetonation) {
    PerkRuntime.SmokeExplosionIds.Add(__instance.gameObject.GetInstanceID());
   }
   if (pendingExplosionOwner <= 0 || pendingExplosionSource == null) return;
   int owner = pendingExplosionOwner;
   string src = pendingExplosionSource;
   pendingExplosionSource = null;
   pendingExplosionOwner = -1;

   string perk = src == "Grenade" ? "grenade_exp_size" :
    (src == "Mine" ? "mine_exp_size" : (src == "Missile" ? "missile_exp_size" : null));
   if (src == "Missile") {
    lastMissileExplosion = __instance;
    lastMissileExplosionOwner = owner;
   } else if (perk != null) {
    Fix mult = PerkRuntime.IncreaseFix(owner, perk);
    if (mult != Fix.One) {
     var dc = __instance.GetComponent<DPhysicsCircle>();
     if (dc != null) dc.Scale = Fix.Clamp(dc.Scale * mult, (Fix)0.2, (Fix)6L);
     else __instance.transform.localScale *= (float)mult;
    }
   }

   // Shock Wave Rare (Grenade): increased knockback force and radius (+100% per tier: 2x / 3x / 4x)!
   if (src == "Grenade" && PerkRuntime.Has(owner, "grenade_knockback")) {
    Fix kbMul = PerkRuntime.IncreaseFix(owner, "grenade_knockback");
    var sw = __instance.GetComponentInChildren<Shockwave>(true);
    if (sw != null) {
     sw.radius *= kbMul;
     sw.defaultForce *= kbMul;
     sw.platformForce *= kbMul;
     if (SwHitsF != null) {
      var arr = SwHitsF.GetValue(sw) as PhysicsParent[];
      if (arr == null || arr.Length < 64) SwHitsF.SetValue(sw, new PhysicsParent[64]);
     }
    } else {
     // Apply radial shockwave knockback impulse directly if Explosion prefab has no Shockwave child!
     var ft = __instance.GetComponent<FixTransform>();
     Vec2 center = ft != null ? ft.position : (Vec2)(Vector2)__instance.transform.position;
     Fix rad = (Fix)8.5 * kbMul;
     LayerMask mask = (1 << LayerMask.NameToLayer("Player")) | (1 << LayerMask.NameToLayer("wall")) | (1 << LayerMask.NameToLayer("item")) | (1 << LayerMask.NameToLayer("Projectile"));
     PhysicsParent[] hits = new PhysicsParent[64];
     int n = DetPhysics.Get().CircleCastAll(center, rad, mask, ref hits);
     Fix forceBase = (Fix)26L * kbMul;
     for (int i = 0; i < n; i++) {
      if (hits[i].fixTrans == null || hits[i].fixTrans.IsDestroyed) continue;
      var go = hits[i].fixTrans.gameObject;
      Vec2 delta = hits[i].fixTrans.position - center;
      Fix dist = Vec2.Magnitude(delta);
      Vec2 dir = dist > (Fix)0.05 ? (delta / dist) : Vec2.up;
      Fix falloff = Fix.Clamp01(Fix.One - dist / rad);
      if (falloff <= (Fix)0.05) continue;
      var phy = go.GetComponent<PlayerPhysics>();
      var pb = go.GetComponent<PlayerBody>();
      if (phy != null && pb != null) {
       if (phy.IsGrounded()) phy.UnGround(true, false);
       pb.externalVelocity += dir * forceBase * falloff;
      } else if (pb != null) {
       pb.externalVelocity += dir * forceBase * falloff;
      } else {
       var bb = go.GetComponent<BoplBody>();
       if (bb != null) bb.AddForce(dir * forceBase * falloff * (Fix)6L, ForceMode2D.Impulse);
      }
     }
    }
   }
  }

  // ==================== THROW (MACHOTHROW2 / BOULDER) ====================
  public static void ThrowEnterPostfix(MachoThrow2 __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)ThrowInfoF.GetValue(__instance);
   ApplyStatic(__instance.gameObject, info.playerId, "Throw");
   PerkRuntime.ThrowPickupAccum[__instance.GetInstanceID()] = Fix.Zero;
  }

  // Quick Lift Common (+30%/tier pickup speed): MachoThrow2 pickup is driven by SpriteAnimator("enter")!
  // Deterministically advance extra animation frames during ThrowState.enter (0) and ThrowState.pickup (1)!
  public static void ThrowUpdatePrefix(MachoThrow2 __instance) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)ThrowInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (pid <= 0 || GameTime.IsTimeStoppedFor(pid)) return;
   Fix pickMul = PerkRuntime.IncreaseFix(pid, "throw_pickup");
   if (pickMul <= Fix.One || ThrowStateF == null || ThrowAnimF == null) return;
   int st = Convert.ToInt32(ThrowStateF.GetValue(__instance));
   if (st == 0 || st == 1) {
    var anim = ThrowAnimF.GetValue(__instance) as SpriteAnimator;
    if (anim != null) {
     int tid = __instance.GetInstanceID();
     Fix acc;
     PerkRuntime.ThrowPickupAccum.TryGetValue(tid, out acc);
     acc += (pickMul - Fix.One);
     int guard = 0;
     while (acc >= Fix.One && guard < 12) {
      acc -= Fix.One;
      guard++;
      anim.UpdateAnimations();
      int curSt = Convert.ToInt32(ThrowStateF.GetValue(__instance));
      if (curSt != 0 && curSt != 1) { acc = Fix.Zero; break; }
     }
     PerkRuntime.ThrowPickupAccum[tid] = acc;
    }
   }
  }

  static void ApplyHeavyHitterScale(Boulder b, int pid) {
   if (b == null || b.IsDestroyed || b.hitbox == null) return;
   int bid = b.GetInstanceID();
   if (!PerkRuntime.BoulderHeavyApplied.Add(bid)) return;
   // Pebble Toss Unique: boulders are always the smallest size possible (0.3)!
   if (PerkRuntime.Has(pid, "throw_pebble")) {
    b.hitbox.Scale = (Fix)0.3;
    b.hitbox.UpdatePhysicsPositions();
    return;
   }
   int heavyStages = (int)Math.Round(PerkRuntime.Val(pid, "throw_heavy"));
   if (heavyStages > 0) {
    b.hitbox.Scale = Fix.Clamp(b.hitbox.Scale + PerkRuntime.GrowthStageDelta(heavyStages), (Fix)0.3, (Fix)3L);
    b.hitbox.UpdatePhysicsPositions();
   }
  }

  public static void ThrowSpawnBoulderPostfix(MachoThrow2 __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)ThrowInfoF.GetValue(__instance);
   int pid = info.playerId;
   ApplyStatic(__instance.gameObject, pid, "Throw");
   var b = ThrowHeldF.GetValue(__instance) as Boulder;
   if (b == null || b.IsDestroyed) return;
   int bid = b.GetInstanceID();
   PerkRuntime.BoulderOwnerById[bid] = pid;

   // Heavy Hitter Rare: picked-up boulders grow +1/+2/+3 stages
   ApplyHeavyHitterScale(b, pid);

   // Spiked Boulder Unique: after picking up rock, a Spike appears on opposite side of the picked-up boulder!
   if (PerkRuntime.Has(pid, "throw_spike") && PerkRuntime.BoulderSpiked.Add(bid)) {
    SpawnOppositeSideBoulderSpike(b, __instance, pid);
   }
  }

  static void SpawnOppositeSideBoulderSpike(Boulder b, MachoThrow2 mt, int pid) {
   if (b == null || b.IsDestroyed || b.hitbox == null) return;
   var srr = b.GetComponent<StickyRoundedRectangle>();
   if (srr == null || srr.IsDestroyed) return;
   var playerBody = ThrowBodyF.GetValue(mt) as PlayerBody;
   Vec2 boulderPos = b.hitbox.position;
   Vec2 playerPos = playerBody != null ? playerBody.position : (boulderPos - Vec2.up * (Fix)2L);
   // Direction from player through boulder accounts for tilted or upside-down player orientation!
   Vec2 away = Vec2.NormalizedSafe(boulderPos - playerPos);
   if (away == Vec2.zero) away = playerBody != null ? Vec2.NormalizedSafe(playerBody.up) : Vec2.up;
   if (away == Vec2.zero) away = Vec2.up;
   srr.UpdateBounds();
   // Raycast from player position through the boulder along 'away' to find the exact far surface point
   Fix distNear = Fix.Zero;
   Fix distFar = Fix.Zero;
   Vec2 farSurfacePos;
   Vec2 rayStart = playerPos - away * (Fix)2L;
   if (Raycast.RayCastRoundedRect(rayStart, away, b.hitbox.GetRoundedRect(), out distNear, out distFar) && distFar > Fix.Zero) {
    farSurfacePos = rayStart + away * distFar;
   } else {
    farSurfacePos = srr.GetClosestPoint(boulderPos + away * (b.hitbox.radius * b.hitbox.Scale + (Fix)3L));
   }
   // Outward normal at farSurfacePos points away from player; SpawnSpikeAtSurfacePoint sets ft.up = -norm so spike thrusts outward!
   PerkRuntime.SpawnSpikeAtSurfacePoint(srr, farSurfacePos, away, Fix.One, pid, true);
  }

  public static void ThrowFirePostfix(MachoThrow2 __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)ThrowInfoF.GetValue(__instance);
   int pid = info.playerId;
   // Find the boulder that was just thrown (covers both normal throw and quickThrow which instantiates inside Fire!)
   var boulders = UObj.FindObjectsOfType<Boulder>();
   Boulder thrown = null;
   var playerBody = ThrowBodyF.GetValue(__instance) as PlayerBody;
   Vec2 pPos = playerBody != null ? playerBody.position : Vec2.zero;
   Fix best = (Fix)99999L;
   for (int i = 0; i < boulders.Length; i++) {
    var b = boulders[i];
    if (b == null || b.IsDestroyed || !b.gameObject.activeInHierarchy || b.body == null) continue;
    int owner;
    if (PerkRuntime.BoulderOwnerById.TryGetValue(b.GetInstanceID(), out owner) && owner != pid) continue;
    Fix d2 = Vec2.SqrMagnitude(b.body.position - pPos);
    if (d2 < best) { best = d2; thrown = b; }
   }
   if (thrown == null || thrown.body == null) return;
   int bid = thrown.GetInstanceID();
   PerkRuntime.BoulderOwnerById[bid] = pid;

   // Quick-throw support for Heavy Hitter & Spiked Boulder (SpawnBoulder doesn't run on immediate quickThrow!)
   ApplyHeavyHitterScale(thrown, pid);
   if (PerkRuntime.Has(pid, "throw_spike") && PerkRuntime.BoulderSpiked.Add(bid)) {
    SpawnOppositeSideBoulderSpike(thrown, __instance, pid);
   }

   // Track source platform & throw tick so Demolition Rock never explodes on the platform you just ripped it off of!
   var phy = ThrowPhyF != null ? ThrowPhyF.GetValue(__instance) as PlayerPhysics : null;
   var srcGround = phy != null ? phy.getAttachedGround() : null;
   if (srcGround != null && !srcGround.IsDestroyed) {
    PerkRuntime.BoulderSourcePlatform[bid] = srcGround.gameObject.GetInstanceID();
   }
   PerkRuntime.BoulderThrowTick[bid] = Updater.SimulationTicks;

   // Zero-G Rock Unique: set BOTH BoplBody & DPhysicsRoundedRect gravityScale = 0 and register in ZeroGBoulders
   // so Boulder.UpdateSim()'s deferred Drop() cannot reset gravity back to 1 on the next tick!
   if (PerkRuntime.Has(pid, "throw_zero_g")) {
    PerkRuntime.ZeroGBoulders.Add(bid);
    thrown.body.gravityScale = Fix.Zero;
    if (thrown.hitbox != null && thrown.hitbox.initHasBeenCalled) thrown.hitbox.SetGravityScale(Fix.Zero);
   }
   // Heavy Hitter Rare: bigger boulders still fly just as far as normal size
   if (PerkRuntime.Has(pid, "throw_heavy") && thrown.hitbox != null && thrown.hitbox.Scale > Fix.One) {
    thrown.body.velocity = thrown.body.velocity * Fix.Sqrt(thrown.hitbox.Scale);
   }
   // They See Me Rollin Unique: thrown rock rotates violently (+500% initial rotation speed = 6x)!
   if (PerkRuntime.Has(pid, "throw_spin") && thrown.hitbox != null) {
    Fix curAng = thrown.hitbox.angularVelocity;
    if (Fix.Abs(curAng) < (Fix)0.5) curAng = (Fix)4L;
    thrown.hitbox.angularVelocity = curAng * PerkRuntime.IncreaseFix(pid, "throw_spin");
   }
   // Demolition Rock Unique: explodes on impact with every new terrain platform (boulder survives!)
   if (PerkRuntime.Has(pid, "throw_explode")) {
    PerkRuntime.BoulderExplodeOnHit.Add(bid);
    PerkRuntime.BoulderTouchedPlatforms[bid] = new HashSet<int>();
   }
   // Ricochet Boulder Rare: super-bounciness for first 1/2/3 wall hits
   int ric = (int)Math.Round(PerkRuntime.Val(pid, "throw_ricochet"));
   if (ric > 0) {
    PerkRuntime.BoulderRicochetsLeft[bid] = ric;
    thrown.body.bounciness = (Fix)1.35;
    if (thrown.hitbox != null && thrown.hitbox.initHasBeenCalled) {
     int rrIdx = DetPhysics.Get().roundedRects.ColliderIndex(thrown.hitbox.pp.instanceId);
     if (rrIdx >= 0) DetPhysics.Get().roundedRects.physicsBodies[rrIdx].bounciness = (Fix)1.35;
    }
   }
   // Homing Boulder Unique: gently curves mid-air toward nearest enemy
   if (PerkRuntime.Has(pid, "throw_homing")) {
    PerkRuntime.HomingObjects.Add(new HomingEntry {
     Body = thrown.body, OwnerId = pid, TurnRate = (Fix)2.2, MinSpeed = (Fix)8L, IsBoulder = true
    });
   }
   // Boulder Rider Unique: defer attachment to ThrowExitPostfix so MachoThrow2.ExitAbility doesn't overwrite SlimeController position!
   if (PerkRuntime.Has(pid, "throw_ride")) {
    PerkRuntime.PendingBoulderRide[pid] = thrown;
   }
  }

  public static void ThrowExitPostfix(MachoThrow2 __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)ThrowInfoF.GetValue(__instance);
   int pid = info.playerId;
   Boulder thrown;
   if (!PerkRuntime.PendingBoulderRide.TryGetValue(pid, out thrown)) return;
   PerkRuntime.PendingBoulderRide.Remove(pid);
   if (thrown == null || thrown.IsDestroyed || thrown.body == null) return;
   var srr = thrown.GetComponent<StickyRoundedRectangle>();
   var sc = info.slimeController;
   if (srr == null || srr.IsDestroyed || sc == null || sc.IsDestroyed || sc.playerPhysics == null || sc.body == null) return;
   Fix rad = thrown.hitbox != null ? thrown.hitbox.radius * thrown.hitbox.Scale : (Fix)1.5;
   Vec2 topPos = thrown.body.position + Vec2.up * (rad + (Fix)1.2);
   srr.UpdateBounds();
   sc.body.position = topPos;
   sc.body.selfImposedVelocity = Vec2.zero;
   sc.body.externalVelocity = Vec2.zero;
   sc.playerPhysics.AttachToGround(srr, topPos);
  }

  public static void BoulderUpdatePostfix(Boulder __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed || __instance.body == null) return;
   int bid = __instance.GetInstanceID();
   if (PerkRuntime.ZeroGBoulders.Contains(bid)) {
    __instance.body.gravityScale = Fix.Zero;
    if (__instance.hitbox != null && __instance.hitbox.initHasBeenCalled) __instance.hitbox.SetGravityScale(Fix.Zero);
   }
   int owner;
   if (!PerkRuntime.BoulderOwnerById.TryGetValue(bid, out owner)) return;

   // Never explode or ricochet while the boulder is still being held before throw!
   if (!__instance.HasBeenDropped()) return;

   bool checkExplode = PerkRuntime.BoulderExplodeOnHit.Contains(bid);
   int ricLeft = 0;
   PerkRuntime.BoulderRicochetsLeft.TryGetValue(bid, out ricLeft);
   if (!checkExplode && ricLeft <= 0) return;

   int throwTick;
   PerkRuntime.BoulderThrowTick.TryGetValue(bid, out throwTick);
   int ticksSinceThrow = Updater.SimulationTicks - throwTick;
   int srcPlatId = 0;
   PerkRuntime.BoulderSourcePlatform.TryGetValue(bid, out srcPlatId);

   // Detect platform contact around boulder
   PhysicsParent[] hits = new PhysicsParent[12];
   Fix rad = (__instance.hitbox != null ? __instance.hitbox.radius * __instance.hitbox.Scale : Fix.One) + (Fix)0.65;
   int n = DetPhysics.Get().circleCastRoundedRect(__instance.body.position, rad, ref hits);
   bool stillTouchingSource = false;
   for (int i = 0; i < n; i++) {
    if (hits[i].fixTrans == null || hits[i].fixTrans.gameObject == __instance.gameObject) continue;
    int hitGoId = hits[i].fixTrans.gameObject.GetInstanceID();
    if (srcPlatId != 0 && hitGoId == srcPlatId && ticksSinceThrow < 14) {
     stillTouchingSource = true;
     continue;
    }
    if (checkExplode) {
     HashSet<int> touched;
     if (!PerkRuntime.BoulderTouchedPlatforms.TryGetValue(bid, out touched)) {
      touched = new HashSet<int>();
      PerkRuntime.BoulderTouchedPlatforms[bid] = touched;
     }
     int lastExp;
     PerkRuntime.BoulderLastExplodeTick.TryGetValue(bid, out lastExp);
     if (touched.Add(hitGoId) && Updater.SimulationTicks - lastExp >= 4) {
      PerkRuntime.BoulderLastExplodeTick[bid] = Updater.SimulationTicks;
      // Brief owner grace during first 10 ticks after throw so close-range launches never insta-kill thrower
      PerkRuntime.SpawnExplosion(__instance.body.position, (Fix)1.7, owner, ticksSinceThrow >= 10);
     }
    }
    if (ricLeft > 0) {
     ricLeft--;
     PerkRuntime.BoulderRicochetsLeft[bid] = ricLeft;
     if (ricLeft <= 0) __instance.body.bounciness = __instance.bouncinessWhenDropped01;
    }
   }
   // Once boulder leaves the source platform cleanly, it CAN explode on it if it later returns!
   if (srcPlatId != 0 && !stillTouchingSource && ticksSinceThrow >= 6) {
    PerkRuntime.BoulderSourcePlatform.Remove(bid);
   }
  }

  // ==================== PER-TICK PROJECTILE PERKS (LARPA + BOW BARRAGE) ====================
  public static void TickProjectilePerks(Fix dt) {
   if (GameTime.IsTimeStopped()) return;

   // 1. Larpa Rare (Grenade): drop stationary gravity-affected grenade copy on interval (copies don't inherit)
   for (int i = LarpaGrenades.Count - 1; i >= 0; i--) {
    var lg = LarpaGrenades[i];
    if (lg.Body == null || lg.Body.IsDestroyed || !lg.Body.gameObject.activeInHierarchy) {
     LarpaGrenades.RemoveAt(i);
     continue;
    }
    lg.Timer -= dt;
    if (lg.Timer <= Fix.Zero) {
     lg.Timer += lg.Interval;
     var prefab = lg.Prefab ?? PerkRuntime.GrenadePrefab;
     if (prefab != null) {
      var copy = SpawnExtraThrownItem(prefab, lg.Body.position, Vec2.zero, lg.OwnerId, true, false);
      if (copy != null) {
       copy.velocity = Vec2.zero;
       copy.StartVelocity = Vec2.zero;
       copy.gravityScale = lg.Body.gravityScale;
       LarpaCopyIds.Add(copy.GetInstanceID());
      }
     }
    }
   }

   // 2. Barrage Rare (Bow): staggered follow-up arrow volleys (stacks with Multi-Shot + Void/Portal Echo!)
   var ph = PlayerHandler.Get();
   for (int i = PendingBowBarrages.Count - 1; i >= 0; i--) {
    var b = PendingBowBarrages[i];
    b.Delay -= GameTime.FixedDeltaTime(b.OwnerId, dt);
    if (b.Delay > Fix.Zero) continue;
    PendingBowBarrages.RemoveAt(i);
    var p = ph != null ? ph.GetPlayer(b.OwnerId) : null;
    if (p == null || !p.IsAlive || b.Prefab == null) continue;
    Vec2 origin = p.Position;
    Vec2[] dirs = PerkRuntime.BuildFanDirections(b.Dir, b.ExtraFan, 10.0);
    for (int j = 0; j < dirs.Length; j++) {
     var a = FixTransform.InstantiateFixed(b.Prefab, origin + dirs[j] * (Fix)0.8);
     a.velocity = dirs[j] * b.Speed;
     a.up = dirs[j];
     var proj = a.GetComponent<Projectile>();
     if (proj != null) { proj.SetPlayerId(b.OwnerId); proj.DelayedEnableHurtOwner((Fix)0.3); }
     ConfigureArrow(a, b.OwnerId);
    }
    if (!PerkRuntime.SuppressBlackHoleEcho && PerkRuntime.Has(b.OwnerId, "bh_echo")) {
     WeaponPerks_ArenaAndSpells.EchoProjectileFromBlackHoles(b.OwnerId, b.Dir, b.Speed, b.Prefab, false, true);
    }
    if (!PerkRuntime.SuppressTeleportEcho && PerkRuntime.Has(b.OwnerId, "tp_echo")) {
     BoplBody tpPrefab = b.Prefab;
     Fix tpSpeed = b.Speed;
     int tpOwner = b.OwnerId;
     WeaponPerks_Mobility.EchoProjectileFromTeleports(tpOwner, b.Dir, delegate(Vec2 sp, Vec2 sd) {
      var a = FixTransform.InstantiateFixed(tpPrefab, sp);
      a.velocity = sd * tpSpeed;
      a.up = sd;
      var proj = a.GetComponent<Projectile>();
      if (proj != null) { proj.SetPlayerId(tpOwner); proj.DelayedEnableHurtOwner((Fix)0.3); }
      ConfigureArrow(a, tpOwner);
     });
    }
    try { AudioManager.Get().Play("arrowShoot"); } catch { }
   }
  }
 }
}
