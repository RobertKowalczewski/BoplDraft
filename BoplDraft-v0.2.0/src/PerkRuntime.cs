using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UObj = UnityEngine.Object;

namespace BoplDraft {
 // Bitmask flags for PlayerCollision.SetInvulnerable(bool, uint) (vanilla uses low bits 1, 2, 4, 8, etc.)
 internal static class InvulnBits {
  public const uint Dash = 1u << 10;
  public const uint Roll = 1u << 11;
  public const uint Invisibility = 1u << 12;
  public const uint Push = 1u << 13;
  public const uint RoundSpawn = 1u << 14;
  public const uint ReviveGrace = 1u << 15;
  public const uint Phylactery = 1u << 16;
 }

 internal sealed class SmokeDetonationWave {
  public Vec2 Origin;
  public Fix Radius;
  public Fix MaxRadius;
  public Fix Speed;
 }

 internal sealed class DiscoBeamState {
  public Vec2 StartDir;
  public Fix Age;
  public Fix RotatedRad;
 }

 internal sealed class BluetoothMissileEntry {
  public Missile Missile;
  public BoplBody Body;
  public int OwnerId;
  public Fix TurnSpeed;
  public Fix MinSpeed;
 }

 internal sealed class ImpersonationState {
  public int ImpersonatorId;
  public int TargetBuildId; // whose perks/loadout are copied (supports chaining!)
  public Material OriginalMaterial;
  public List<GameObject> OriginalAbilityPrefabs;
  public List<Sprite> OriginalAbilityIcons;
  public List<string> OriginalWeaponNames;
  public Fix TimeRemaining;
 }

 internal sealed class DelayedExplosionTask {
  public Vec2 Pos;
  public Fix Scale;
  public Fix Delay;
  public int OwnerId;
  public bool CanHurtOwner;
 }

 internal sealed class HomingEntry {
  public BoplBody Body;
  public int OwnerId;
  public Fix TurnRate;
  public Fix MinSpeed;
  public bool IsBoulder;
  public Fix Age;
  public Fix MaxLife;
 }

 internal sealed class DecoyEntry {
  public SlimeController Slime;
  public int OwnerId;
  public Fix TimeLeft;
 }

 internal sealed class JetpackEntry {
  public SlimeController Slime;
  public int OwnerId;
  public Fix TimeLeft;
  public Fix Force;
  public bool ExplodeOnEnd;
 }

 internal sealed class RemoteMissileEntry {
  public Missile Missile;
  public BoplBody Body;
  public int OwnerId;
  public int AbilitySlot;
  public Fix TurnSpeed;
  public Fix Accel;
  public Fix MinSpeed;
  public bool Steering;
  public int SpawnTick;
 }

 internal sealed class WinchZipEntry {
  public RopeBody Rope;
  public PlayerBody PullBody;
  public PlayerPhysics PullPhysics;
  public int DestOwnerId;
  public bool PullEnemyToOwner; // true = Winch Pull (enemy -> caster), false = Zip Line (caster -> hook end)
  public Fix TimeLeft;
 }

 internal static class PerkRuntime {
  // Cached native prefabs extracted from Plugin.Native on match init
  public static Explosion ExplosionPrefab;
  public static FlammableSmoke FlammableSmokePrefab;
  public static SpikeAttack SpikeAttackPrefab;
  public static ScaleChanger ShrinkScaleChangerPrefab;
  public static BoplBody MinePrefab;
  public static BoplBody GrenadePrefab;
  public static BoplBody SmokeGrenadePrefab;
  public static BoplBody ArrowPrefab;
  public static BoplBody MissilePrefab;
  public static Boulder BoulderPrefab;
  public static GameObject RocketEnginePrefab;
  public static GameObject LightningPrefab;

  // Per-round runtime tracking
  public static readonly Dictionary<int, string> AbilityWeaponById = new Dictionary<int, string>();
  public static readonly Dictionary<int, int> AbilityOwnerById = new Dictionary<int, int>();
  public static readonly Dictionary<int, Dictionary<string, int>> RoundTempPerks = new Dictionary<int, Dictionary<string, int>>();
  public static readonly Dictionary<int, ImpersonationState> ActiveImpersonations = new Dictionary<int, ImpersonationState>();
  public static readonly Dictionary<int, HashSet<int>> FirstUseConsumedSlots = new Dictionary<int, HashSet<int>>();
  public static readonly HashSet<int> AppliedSlimePhysics = new HashSet<int>();
  public static readonly HashSet<int> SpawnedStartingClones = new HashSet<int>();
  public static readonly Dictionary<int, int> DoubleJumpsLeft = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> DashGravityMult = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, int> DashSecondCharge = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> DashSecondWindow = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, int> DashNeedsButtonRelease = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> BeamChargeAccum = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> MeteorChargeAccum = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> ThrowPickupAccum = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> PlatAnimAccum = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> GustRangeMulById = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> RoundSpawnInvulnTimers = new Dictionary<int, Fix>();
  public static readonly HashSet<int> ActiveDecoyRenderers = new HashSet<int>();
  public static readonly Dictionary<int, int> MissileOwnerSafeUntilTick = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> ChaosShrapnelSafeUntilTick = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> MissilePhaseOrigInvMass = new Dictionary<int, Fix>();
  public static readonly HashSet<int> ZeroGBoulders = new HashSet<int>();
  public static readonly Dictionary<int, int> BlackHoleCastsUsed = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> TemporaryReviveInvis = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, int> GrenadeRecursionDepth = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> GrenadeWallBounces = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> GrenadeLastBounceTick = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> ArrowRicochetsLeft = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> ArrowLastBounceTick = new Dictionary<int, int>();
  public static readonly HashSet<int> ArrowExploded = new HashSet<int>();
  public static readonly Dictionary<int, Fix> StuckArrowTimers = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, int> StuckArrowOwners = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> QuantumFlusterDur = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> QuantumDrowsyDur = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, int> IgnoredBlackHoleByBody = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> PlatformOwnerByRR = new Dictionary<int, int>();
  public static readonly Dictionary<int, List<int>> PushSlowedPlatformsByPlayer = new Dictionary<int, List<int>>();
  public static readonly Dictionary<int, int> BoulderRicochetsLeft = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> BoulderOwnerById = new Dictionary<int, int>();
  public static readonly HashSet<int> BoulderExplodeOnHit = new HashSet<int>();
  public static readonly HashSet<int> BoulderExplodedOnce = new HashSet<int>();
  public static readonly HashSet<int> BoulderHeavyApplied = new HashSet<int>();
  public static readonly Dictionary<int, int> BoulderSourcePlatform = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> BoulderThrowTick = new Dictionary<int, int>();
  public static readonly Dictionary<int, HashSet<int>> BoulderTouchedPlatforms = new Dictionary<int, HashSet<int>>();
  public static readonly Dictionary<int, int> BoulderLastExplodeTick = new Dictionary<int, int>();
  public static readonly HashSet<int> BoulderSpiked = new HashSet<int>();
  public static readonly Dictionary<int, Boulder> PendingBoulderRide = new Dictionary<int, Boulder>();
  public static readonly Dictionary<int, int> MissileSiblingGroup = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> MissileSiblingSafeUntilTick = new Dictionary<int, int>();
  public static int NextMissileSiblingGroup;
  public static readonly Dictionary<int, Vec2> EngineSteerDir = new Dictionary<int, Vec2>();
  public static readonly HashSet<int> EngineExploded = new HashSet<int>();
  public static readonly Dictionary<int, Fix> DrillPreSpeed = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, bool> DrillWasUnderground = new Dictionary<int, bool>();
  public static readonly Dictionary<int, Fix> TectonicSettleTimers = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, AnimateVelocity> TectonicSettleAvs = new Dictionary<int, AnimateVelocity>();
  public static readonly Dictionary<int, Fix> ExtraBeamWarmupTimers = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Vec2> GustAimDir = new Dictionary<int, Vec2>();
  public static readonly Dictionary<int, int> RockLastBounceTick = new Dictionary<int, int>();
  public static readonly List<WinchZipEntry> WinchZips = new List<WinchZipEntry>();
  public static int DuplicationDepth;
  public static bool AllowForcedRopeDetach;
  public static readonly HashSet<int> InvisibleProjectiles = new HashSet<int>();
  public static readonly Dictionary<int, int> SmokeOwnerById = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> SmokeExposureBySlime = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> ReviveMarkersByOwnerLock = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, List<RevivePositionIndicator>> ReviveMarkerQueues = new Dictionary<int, List<RevivePositionIndicator>>();
  public static readonly Dictionary<int, List<QuantumTunnel>> PermanentBlinkQueues = new Dictionary<int, List<QuantumTunnel>>();
  public static readonly Dictionary<int, int> QuantumOwnerById = new Dictionary<int, int>();
  public static readonly HashSet<int> NonPlayerQuantum = new HashSet<int>();
  public static readonly Dictionary<int, List<FixTransform>> DuplicatedPlatformQueues = new Dictionary<int, List<FixTransform>>();
  public static readonly Dictionary<int, Vec2> TimeStopStartPosByPlayer = new Dictionary<int, Vec2>();
  public static readonly HashSet<int> TimeStopDeflectedThisCast = new HashSet<int>();
  public static readonly HashSet<int> ActiveTimeStopCasters = new HashSet<int>();
  public static readonly Dictionary<int, int> HookOwnerByRopeIdx = new Dictionary<int, int>();
  public static readonly HashSet<int> UnbreakableRopes = new HashSet<int>();
  public static readonly HashSet<int> SilencingRopes = new HashSet<int>();
  public static readonly Dictionary<int, Fix> RollHopRemaining = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, int> RollHopSourcePlatform = new Dictionary<int, int>();
  public static readonly Dictionary<int, bool> RollHopMovingRight = new Dictionary<int, bool>();
  public static readonly HashSet<int> MissilePhaseActive = new HashSet<int>();
  public static readonly HashSet<int> MissileHasSplit = new HashSet<int>();
  public static readonly Dictionary<int, int> SpikeChainRemaining = new Dictionary<int, int>();
  public static readonly Dictionary<int, HashSet<int>> SpikeVisitedPlatforms = new Dictionary<int, HashSet<int>>();
  public static readonly Dictionary<int, int> SpikeCastIdBySpike = new Dictionary<int, int>();
  public static readonly Dictionary<int, List<SpikeAttack>> ActiveChainSpikesByPlayer = new Dictionary<int, List<SpikeAttack>>();
  public static readonly Dictionary<int, int> LastChainCastIdByPlayer = new Dictionary<int, int>();
  public static int NextSpikeCastId;
  public static readonly Dictionary<int, int> SpikeOwnerById = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> SpikeAgeById = new Dictionary<int, Fix>();
  public static readonly HashSet<int> SpikeBonusNoCap = new HashSet<int>();
  public static readonly Dictionary<int, bool> SpikeHiddenRetracted = new Dictionary<int, bool>();
  public static readonly Dictionary<int, int> EngineChainRemaining = new Dictionary<int, int>();
  public static readonly Dictionary<int, HashSet<int>> EngineVisitedPlatforms = new Dictionary<int, HashSet<int>>();
  public static readonly Dictionary<int, List<SimpleSparkNode>> TeslaCoilLists = new Dictionary<int, List<SimpleSparkNode>>();
  public static readonly Dictionary<int, List<StretchableLightning>> ExtraTeslaBeams = new Dictionary<int, List<StretchableLightning>>();
  public static readonly Dictionary<int, StretchableLightning> SelfTeslaBeams = new Dictionary<int, StretchableLightning>();
  public static readonly Dictionary<int, Vec2> MineWanderTarget = new Dictionary<int, Vec2>();
  public static readonly Dictionary<int, Fix> MineWanderTimer = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Vec2> BlackHoleWanderTarget = new Dictionary<int, Vec2>();
  public static readonly Dictionary<int, Fix> BlackHoleWanderTimer = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Vec2> BeamLockedAim = new Dictionary<int, Vec2>();
  public static readonly Dictionary<int, Fix> PushInvincTimer = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> DrillSkyTimer = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> MagnetHoldTimer = new Dictionary<int, Fix>();
  public static readonly HashSet<int> CustomInvulnSlimeIds = new HashSet<int>();
  public static readonly HashSet<int> ActiveDecoySlimes = new HashSet<int>();

  // New perk runtime state (v0.5.0 batch)
  public static readonly Dictionary<int, Fix> ReviveGraceWindow = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> PendingReviveInvuln = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> ReviveInvulnTimers = new Dictionary<int, Fix>();
  public static readonly HashSet<int> ReviveUsedOncePlayers = new HashSet<int>();
  public static readonly Dictionary<int, int> RollEdgeBounceLastTick = new Dictionary<int, int>();
  public static readonly HashSet<int> SonicShadowRolls = new HashSet<int>();
  public static readonly Dictionary<int, int> SonicShadowOwnerByRoll = new Dictionary<int, int>();
  public static readonly HashSet<int> SonicShadowSlimes = new HashSet<int>();
  public static readonly Dictionary<int, Vec2> LastBlackHoleCasterUp = new Dictionary<int, Vec2>();
  public static readonly Dictionary<int, DiscoBeamState> BlackHoleDiscoBeams = new Dictionary<int, DiscoBeamState>();
  public static readonly HashSet<int> RockClones = new HashSet<int>();
  public static readonly Dictionary<int, int> RockCloneOwnerById = new Dictionary<int, int>();
  public static readonly Dictionary<int, List<GameObject>> ActiveRockClonesByPlayer = new Dictionary<int, List<GameObject>>();
  public static readonly Dictionary<int, bool> RockButtonReleased = new Dictionary<int, bool>();
  public static readonly HashSet<int> RockPanicDoubleCdAbilityIds = new HashSet<int>();
  public static readonly Dictionary<int, Fix> BowChargeAccum = new Dictionary<int, Fix>();
  public static readonly HashSet<int> ZeroGArrows = new HashSet<int>();
  public static readonly Dictionary<int, Fix> EngineDeployAccum = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> FlusterTimers = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> DrowsyTimers = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, List<BluetoothMissileEntry>> PlayerActiveMissiles = new Dictionary<int, List<BluetoothMissileEntry>>();
  public static readonly HashSet<int> BluetoothControllingPlayers = new HashSet<int>();
  public static readonly Dictionary<int, Fix[]> BluetoothSavedTimers = new Dictionary<int, Fix[]>();
  public static readonly Dictionary<int, Fix> FastAnimAccum = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, Fix> TimeStopSavedCharge = new Dictionary<int, Fix>();
  public static readonly List<SmokeDetonationWave> SmokeWaves = new List<SmokeDetonationWave>();
  public static readonly HashSet<int> WaveIgnitedSmokes = new HashSet<int>();
  public static readonly HashSet<int> SmokeExplosionIds = new HashSet<int>();
  public static readonly Dictionary<int, int> FormingHotPlatforms = new Dictionary<int, int>();
  public static readonly Dictionary<int, Color> FormingHotPlatOrigColor = new Dictionary<int, Color>();
  public static bool SuppressDiscoBeamRecursion;
  public static readonly Dictionary<int, Fix> HookSlowTimers = new Dictionary<int, Fix>();
  public static readonly Dictionary<int, double> HookSlowPct = new Dictionary<int, double>();
  public static readonly HashSet<int> TearGasSilencedSlimes = new HashSet<int>();
  public static readonly Dictionary<int, int> MagLockPusherByRR = new Dictionary<int, int>();
  public static readonly Dictionary<int, int> DuplicatedPlatformOwnerByRR = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> PhylacteryInvulnTimers = new Dictionary<int, Fix>();
  public static readonly HashSet<int> TimeStopTeleportitisUsed = new HashSet<int>();
  public static readonly Dictionary<int, int> SmokeThrowCountByPlayer = new Dictionary<int, int>();
  public static readonly Dictionary<int, Fix> TeslaPortalImmunity = new Dictionary<int, Fix>();
  public static readonly HashSet<int> PocketSaucerRRIds = new HashSet<int>();
  public static readonly Dictionary<int, Fix> ReviveCloneGenTimers = new Dictionary<int, Fix>();
  public static bool SuppressTeleportEcho;
  static readonly FieldInfo SmokeChildSpriteF = AccessTools.Field(typeof(FlammableSmoke), "childSpriteRen");

  public static readonly List<DelayedExplosionTask> DelayedExplosions = new List<DelayedExplosionTask>();
  public static readonly List<HomingEntry> HomingObjects = new List<HomingEntry>();
  public static readonly List<DecoyEntry> Decoys = new List<DecoyEntry>();
  public static readonly List<JetpackEntry> Jetpacks = new List<JetpackEntry>();
  public static readonly List<RemoteMissileEntry> RemoteMissiles = new List<RemoteMissileEntry>();

  public static bool SuppressBlackHoleEcho;
  public static bool SuppressSelfExplosionRecursion;
  public static int CurrentGrenadeRecursionDepth;
  static PerkSimTicker ticker;

  // Cached reflection fields
  public static readonly FieldInfo SlimeTimersField = AccessTools.Field(typeof(SlimeController), "abilityCooldownTimers");
  public static readonly FieldInfo SlimeIsInAbilityField = AccessTools.Field(typeof(SlimeController), "isInAbility");

  public static Fix FixFromDouble(double d) {
   long scaled = (long)Math.Round(d * 10000.0);
   return (Fix)scaled / (Fix)10000L;
  }

  public static void EnsureTicker() {
   if (ticker != null && !ticker.IsDestroyed) return;
   try {
    var go = new GameObject("BoplDraftSimTicker");
    ticker = go.AddComponent<PerkSimTicker>();
   } catch (Exception e) { Plugin.Error(e); }
  }

  public static void CachePrefabs() {
   try {
    NamedSprite ns;
    if (Plugin.Native.TryGetValue("Grenade", out ns) && ns.associatedGameObject != null) {
     var ti = ns.associatedGameObject.GetComponentInChildren<ThrowItem2>(true);
     if (ti != null && ti.ItemPrefab != null) {
      GrenadePrefab = ti.ItemPrefab;
      var ge = ti.ItemPrefab.GetComponent<GrenadeExplode>();
      if (ge != null && ge.explosion != null) ExplosionPrefab = ge.explosion;
     }
    }
    if (Plugin.Native.TryGetValue("Smoke", out ns) && ns.associatedGameObject != null) {
     var ti = ns.associatedGameObject.GetComponentInChildren<ThrowItem2>(true);
     if (ti != null && ti.ItemPrefab != null) {
      SmokeGrenadePrefab = ti.ItemPrefab;
      var se = ti.ItemPrefab.GetComponent<SmokeGrenadeExplode2>();
      if (se != null && se.Smoke != null) FlammableSmokePrefab = se.Smoke;
     }
    }
    if (Plugin.Native.TryGetValue("Spike", out ns) && ns.associatedGameObject != null) {
     var sp = ns.associatedGameObject.GetComponentInChildren<Spike>(true);
     var f = AccessTools.Field(typeof(Spike), "spikePrefab");
     if (sp != null && f != null) SpikeAttackPrefab = f.GetValue(sp) as SpikeAttack;
    }
    if (Plugin.Native.TryGetValue("Mine", out ns) && ns.associatedGameObject != null) {
     var ti = ns.associatedGameObject.GetComponentInChildren<ThrowItem2>(true);
     if (ti != null && ti.ItemPrefab != null) MinePrefab = ti.ItemPrefab;
    }
    if (Plugin.Native.TryGetValue("Bow", out ns) && ns.associatedGameObject != null) {
     var bt = ns.associatedGameObject.GetComponentInChildren<BowTransform>(true);
     var f = AccessTools.Field(typeof(BowTransform), "Arrow");
     if (bt != null && f != null) ArrowPrefab = f.GetValue(bt) as BoplBody;
    }
    if (Plugin.Native.TryGetValue("Missile", out ns) && ns.associatedGameObject != null) {
     var ss = ns.associatedGameObject.GetComponentInChildren<SparkShot>(true);
     var f = AccessTools.Field(typeof(SparkShot), "SparkPrefab");
     if (ss != null && f != null) MissilePrefab = f.GetValue(ss) as BoplBody;
    }
    if (Plugin.Native.TryGetValue("Throw", out ns) && ns.associatedGameObject != null) {
     var mt = ns.associatedGameObject.GetComponentInChildren<MachoThrow2>(true);
     var f = AccessTools.Field(typeof(MachoThrow2), "boulderPrefab");
     if (mt != null && f != null) BoulderPrefab = f.GetValue(mt) as Boulder;
    }
    if (Plugin.Native.TryGetValue("Engine", out ns) && ns.associatedGameObject != null) {
     var pr = ns.associatedGameObject.GetComponentInChildren<PlaceRocketEngine>(true);
     var f = AccessTools.Field(typeof(PlaceRocketEngine), "plantablePrefab");
     if (pr != null && f != null) RocketEnginePrefab = f.GetValue(pr) as GameObject;
    }
    if (Plugin.Native.TryGetValue("Shrink Ray", out ns) && ns.associatedGameObject != null) {
     var ssc = ns.associatedGameObject.GetComponentInChildren<ShootScaleChange>(true);
     if (ssc != null && ssc.ScaleChangerPrefab != null) ShrinkScaleChangerPrefab = ssc.ScaleChangerPrefab;
    }
    if (Plugin.Native.TryGetValue("Tesla Coil", out ns) && ns.associatedGameObject != null) {
     var ps = ns.associatedGameObject.GetComponentInChildren<PlaceSparkNode>(true);
     var f = AccessTools.Field(typeof(PlaceSparkNode), "plantablePrefab");
     if (ps != null && f != null) {
      var nodeGo = f.GetValue(ps) as GameObject;
      if (nodeGo != null) {
       var ssn = nodeGo.GetComponent<SimpleSparkNode>();
       var lf = AccessTools.Field(typeof(SimpleSparkNode), "lightningPrefab");
       if (ssn != null && lf != null) LightningPrefab = lf.GetValue(ssn) as GameObject;
      }
     }
    }
   } catch (Exception e) { Plugin.Diagnostic("CachePrefabs partial error: " + e.Message); }
  }

  public static void ResetRound() {
   AbilityWeaponById.Clear();
   AbilityOwnerById.Clear();
   RoundTempPerks.Clear();
   ActiveImpersonations.Clear();
   FirstUseConsumedSlots.Clear();
   AppliedSlimePhysics.Clear();
   SpawnedStartingClones.Clear();
   DoubleJumpsLeft.Clear();
   DashGravityMult.Clear();
   DashSecondCharge.Clear();
   DashSecondWindow.Clear();
   DashNeedsButtonRelease.Clear();
   BeamChargeAccum.Clear();
   MeteorChargeAccum.Clear();
   ThrowPickupAccum.Clear();
   PlatAnimAccum.Clear();
   GustRangeMulById.Clear();
   RoundSpawnInvulnTimers.Clear();
   ActiveDecoyRenderers.Clear();
   MissileOwnerSafeUntilTick.Clear();
   ChaosShrapnelSafeUntilTick.Clear();
   MissilePhaseOrigInvMass.Clear();
   ZeroGBoulders.Clear();
   BlackHoleCastsUsed.Clear();
   TemporaryReviveInvis.Clear();
   GrenadeRecursionDepth.Clear();
   GrenadeWallBounces.Clear();
   GrenadeLastBounceTick.Clear();
   ArrowRicochetsLeft.Clear();
   ArrowLastBounceTick.Clear();
   ArrowExploded.Clear();
   StuckArrowTimers.Clear();
   StuckArrowOwners.Clear();
   QuantumFlusterDur.Clear();
   QuantumDrowsyDur.Clear();
   IgnoredBlackHoleByBody.Clear();
   PlatformOwnerByRR.Clear();
   PushSlowedPlatformsByPlayer.Clear();
   BoulderRicochetsLeft.Clear();
   BoulderOwnerById.Clear();
   BoulderExplodeOnHit.Clear();
   BoulderExplodedOnce.Clear();
   BoulderHeavyApplied.Clear();
   BoulderSourcePlatform.Clear();
   BoulderThrowTick.Clear();
   BoulderTouchedPlatforms.Clear();
   BoulderLastExplodeTick.Clear();
   BoulderSpiked.Clear();
   PendingBoulderRide.Clear();
   MissileSiblingGroup.Clear();
   MissileSiblingSafeUntilTick.Clear();
   NextMissileSiblingGroup = 0;
   EngineSteerDir.Clear();
   EngineExploded.Clear();
   DrillPreSpeed.Clear();
   DrillWasUnderground.Clear();
   TectonicSettleTimers.Clear();
   TectonicSettleAvs.Clear();
   ExtraBeamWarmupTimers.Clear();
   GustAimDir.Clear();
   RockLastBounceTick.Clear();
   WinchZips.Clear();
   DuplicationDepth = 0;
   AllowForcedRopeDetach = false;
   InvisibleProjectiles.Clear();
   SmokeOwnerById.Clear();
   SmokeExposureBySlime.Clear();
   ReviveMarkersByOwnerLock.Clear();
   ReviveMarkerQueues.Clear();
   PermanentBlinkQueues.Clear();
   QuantumOwnerById.Clear();
   NonPlayerQuantum.Clear();
   DuplicatedPlatformQueues.Clear();
   TimeStopStartPosByPlayer.Clear();
   TimeStopDeflectedThisCast.Clear();
   ActiveTimeStopCasters.Clear();
   HookOwnerByRopeIdx.Clear();
   UnbreakableRopes.Clear();
   SilencingRopes.Clear();
   RollHopRemaining.Clear();
   RollHopSourcePlatform.Clear();
   RollHopMovingRight.Clear();
   MissilePhaseActive.Clear();
   MissileHasSplit.Clear();
   SpikeChainRemaining.Clear();
   SpikeVisitedPlatforms.Clear();
   SpikeCastIdBySpike.Clear();
   ActiveChainSpikesByPlayer.Clear();
   LastChainCastIdByPlayer.Clear();
   NextSpikeCastId = 0;
   SpikeOwnerById.Clear();
   SpikeAgeById.Clear();
   SpikeBonusNoCap.Clear();
   SpikeHiddenRetracted.Clear();
   EngineChainRemaining.Clear();
   EngineVisitedPlatforms.Clear();
   TeslaCoilLists.Clear();
   ExtraTeslaBeams.Clear();
   SelfTeslaBeams.Clear();
   MineWanderTarget.Clear();
   MineWanderTimer.Clear();
   BlackHoleWanderTarget.Clear();
   BlackHoleWanderTimer.Clear();
   BeamLockedAim.Clear();
   PushInvincTimer.Clear();
   DrillSkyTimer.Clear();
   MagnetHoldTimer.Clear();
   CustomInvulnSlimeIds.Clear();
   ActiveDecoySlimes.Clear();
   ReviveGraceWindow.Clear();
   PendingReviveInvuln.Clear();
   ReviveInvulnTimers.Clear();
   ReviveUsedOncePlayers.Clear();
   RollEdgeBounceLastTick.Clear();
   SonicShadowRolls.Clear();
   SonicShadowOwnerByRoll.Clear();
   SonicShadowSlimes.Clear();
   LastBlackHoleCasterUp.Clear();
   BlackHoleDiscoBeams.Clear();
   RockClones.Clear();
   RockCloneOwnerById.Clear();
   ActiveRockClonesByPlayer.Clear();
   RockButtonReleased.Clear();
   RockPanicDoubleCdAbilityIds.Clear();
   BowChargeAccum.Clear();
   ZeroGArrows.Clear();
   EngineDeployAccum.Clear();
   FlusterTimers.Clear();
   DrowsyTimers.Clear();
   PlayerActiveMissiles.Clear();
   BluetoothControllingPlayers.Clear();
   BluetoothSavedTimers.Clear();
   FastAnimAccum.Clear();
   TimeStopSavedCharge.Clear();
   SmokeWaves.Clear();
   WaveIgnitedSmokes.Clear();
   SmokeExplosionIds.Clear();
   FormingHotPlatforms.Clear();
   FormingHotPlatOrigColor.Clear();
   SuppressDiscoBeamRecursion = false;
   HookSlowTimers.Clear();
   HookSlowPct.Clear();
   TearGasSilencedSlimes.Clear();
   MagLockPusherByRR.Clear();
   DuplicatedPlatformOwnerByRR.Clear();
   PhylacteryInvulnTimers.Clear();
   TimeStopTeleportitisUsed.Clear();
   SmokeThrowCountByPlayer.Clear();
   TeslaPortalImmunity.Clear();
   PocketSaucerRRIds.Clear();
   ReviveCloneGenTimers.Clear();
   SuppressTeleportEcho = false;
   DelayedExplosions.Clear();
   HomingObjects.Clear();
   Decoys.Clear();
   Jetpacks.Clear();
   RemoteMissiles.Clear();
   SuppressBlackHoleEcho = false;
   SuppressSelfExplosionRecursion = false;
   CurrentGrenadeRecursionDepth = 0;
   NegativePerks.ResetRound();
  }

  public static Build EffectiveBuild(int playerId) {
   if (!Plugin.Active || Plugin.Match == null) return null;
   int targetId = playerId;
   ImpersonationState imp;
   if (ActiveImpersonations.TryGetValue(playerId, out imp) && imp != null) {
    targetId = imp.TargetBuildId;
   }
   Build b;
   return Plugin.Match.Builds.TryGetValue(targetId, out b) ? b : null;
  }

  public static int EffectiveOwnerId(int playerId) {
   ImpersonationState imp;
   if (ActiveImpersonations.TryGetValue(playerId, out imp) && imp != null) return imp.TargetBuildId;
   return playerId;
  }

  public static int Level(int playerId, string perkId) {
   if (!Plugin.Active || Plugin.Match == null) return 0;
   var def = Catalog.Perk(perkId);
   if (def == null || !def.Enabled) return 0;
   int effId = EffectiveOwnerId(playerId);
   Build b;
   if (!Plugin.Match.Builds.TryGetValue(effId, out b)) return 0;
   int lvl = b.Level(perkId);
   Dictionary<string, int> temp;
   if (RoundTempPerks.TryGetValue(effId, out temp)) {
    int tl;
    if (temp.TryGetValue(perkId, out tl)) lvl += tl;
   }
   if (lvl <= 0) return 0;
   if (def.Weapon != null) {
    // Allow weapon perks on starting clones even if their random weapon is not on the main player's build
    if (!b.Equipped(def.Weapon) && !PlayerHasLiveWeapon(playerId, def.Weapon)) return 0;
   }
   return lvl;
  }

  static bool PlayerHasLiveWeapon(int playerId, string weapon) {
   foreach (var kv in AbilityWeaponById) {
    if (String.Equals(kv.Value, weapon, StringComparison.OrdinalIgnoreCase)) {
     int owner;
     if (AbilityOwnerById.TryGetValue(kv.Key, out owner) && owner == playerId) return true;
    }
   }
   return false;
  }

  public static bool Has(int playerId, string perkId) {
   return Level(playerId, perkId) > 0;
  }

  public static double Val(int playerId, string perkId) {
   int lvl = Level(playerId, perkId);
   if (lvl <= 0) return 0.0;
   var def = Catalog.Perk(perkId);
   return def == null ? 0.0 : def.ValueAtLevel(lvl);
  }

  public static double IncreaseMul(int playerId, string perkId) {
   double v = Val(playerId, perkId);
   return v == 0.0 ? 1.0 : PerkMath.IncreaseMul(v);
  }

  public static double ReductionMul(int playerId, string perkId, double minFloor) {
   double v = Val(playerId, perkId);
   return v == 0.0 ? 1.0 : PerkMath.ReductionMul(v, minFloor);
  }

  public static Fix IncreaseFix(int playerId, string perkId) {
   return FixFromDouble(IncreaseMul(playerId, perkId));
  }

  public static Fix ReductionFix(int playerId, string perkId, double minFloor) {
   return FixFromDouble(ReductionMul(playerId, perkId, minFloor));
  }

  // +1 size = 1 growth ray hit (~0.5 scale). Clamps stay vanilla [0.3, 3.0] for players.
  public static Fix GrowthStageDelta(int stages) {
   return (Fix)stages * (Fix)0.5;
  }

  public static void AddTempPerk(int playerId, string perkId, int amount) {
   Dictionary<string, int> d;
   if (!RoundTempPerks.TryGetValue(playerId, out d)) {
    d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    RoundTempPerks[playerId] = d;
   }
   int cur;
   d.TryGetValue(perkId, out cur);
   d[perkId] = cur + amount;
  }

  public static bool AreEnemies(int idA, int idB) {
   if (idA == idB) return false;
   var ph = PlayerHandler.Get();
   if (ph == null) return true;
   var pA = ph.GetPlayer(idA);
   var pB = ph.GetPlayer(idB);
   if (pA == null || pB == null) return idA != idB;
   return pA.Team != pB.Team;
  }

  public static bool IsPlayerInvisible(int playerId) {
   var ph = PlayerHandler.Get();
   var p = ph != null ? ph.GetPlayer(playerId) : null;
   if (p != null && p.isInvisible) return true;
   Fix t;
   return TemporaryReviveInvis.TryGetValue(playerId, out t) && t > Fix.Zero;
  }

  public static bool FindNearestEnemy(int ownerId, Vec2 fromPos, out Vec2 enemyPos, out SlimeController enemySlime) {
   enemyPos = Vec2.zero;
   enemySlime = null;
   Fix bestSqr = (Fix)999999L;
   bool found = false;
   var slimes = UObj.FindObjectsOfType<SlimeController>();
   for (int i = 0; i < slimes.Length; i++) {
    var sc = slimes[i];
    if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy) continue;
    if (ActiveDecoySlimes.Contains(sc.GetInstanceID())) continue;
    if (!AreEnemies(ownerId, sc.playerNumber)) continue;
    Vec2 pos = sc.GetPos();
    Fix d2 = Vec2.SqrMagnitude(pos - fromPos);
    if (d2 < bestSqr) {
     bestSqr = d2;
     enemyPos = pos;
     enemySlime = sc;
     found = true;
    }
   }
   // Also check players currently inside an active Ability transform (Rock, Roll, Beam, Dash, etc.)
   var ph = PlayerHandler.Get();
   if (ph != null) {
    var list = ph.PlayerList();
    for (int i = 0; i < list.Count; i++) {
     var p = list[i];
     if (p == null || !p.IsAlive || !AreEnemies(ownerId, p.Id)) continue;
     if (p.Position == Vec2.zero) continue;
     Fix d2 = Vec2.SqrMagnitude(p.Position - fromPos);
     if (d2 < bestSqr) {
      bestSqr = d2;
      enemyPos = p.Position;
      found = true;
     }
    }
   }
   return found;
  }

  public static Vec2[] BuildFanDirections(Vec2 baseDir, int extraCount, double stepDeg) {
   int total = 1 + Math.Max(0, extraCount);
   Vec2[] dirs = new Vec2[total];
   Vec2 norm = Vec2.NormalizedSafe(baseDir);
   if (norm == Vec2.zero) norm = Vec2.right;
   dirs[0] = norm;
   double stepRad = stepDeg * Math.PI / 180.0;
   for (int i = 1; i < total; i++) {
    int ring = (i + 1) / 2;
    double sign = (i % 2 == 1) ? 1.0 : -1.0;
    Fix ang = FixFromDouble(sign * ring * stepRad);
    dirs[i] = Vec2.NormalizedSafe(Vec2.ComplexMul(norm, new Vec2(ang)));
   }
   return dirs;
  }

  public static Explosion SpawnExplosion(Vec2 pos, Fix scale, int ownerId, bool canHurtOwner) {
   if (ExplosionPrefab == null) CachePrefabs();
   if (ExplosionPrefab == null) return null;
   var exp = FixTransform.InstantiateFixed(ExplosionPrefab, pos);
   exp.PlayerOwnerId = ownerId;
   exp.canHurtOwner = canHurtOwner;
   Fix clamped = Fix.Clamp(scale, (Fix)0.2, (Fix)6L);
   var dc = exp.GetComponent<DPhysicsCircle>();
   if (dc != null) dc.Scale = clamped;
   else exp.transform.localScale *= (float)clamped;
   return exp;
  }

  public static FlammableSmoke SpawnSmokeCloud(Vec2 pos, Fix scale, int ownerId) {
   if (FlammableSmokePrefab == null) CachePrefabs();
   if (FlammableSmokePrefab == null) return null;
   var sm = FixTransform.InstantiateFixed(FlammableSmokePrefab, pos);
   sm.SetPlayerOwnerId(ownerId);
   SmokeOwnerById[sm.GetInstanceID()] = ownerId;
   Fix clamped = Fix.Clamp(scale, (Fix)0.3, (Fix)4L);
   var dc = sm.GetComponent<DPhysicsCircle>();
   if (dc != null) dc.Scale = clamped;
   else sm.transform.localScale *= (float)clamped;
   return sm;
  }

  public static SpikeAttack SpawnSpikeOnPlatform(StickyRoundedRectangle srr, Fix localPos, Fix scale, int ownerId, bool isBonusNoCap) {
   if (SpikeAttackPrefab == null) CachePrefabs();
   if (SpikeAttackPrefab == null || srr == null || srr.IsDestroyed) return null;
   srr.UpdateBounds();
   Fix wrapped = (localPos + (Fix)1000L) % Fix.One;
   Vec2 pos = srr.PositionFromLocalPlayerPos(wrapped, Fix.Zero);
   Vec2 outNormal = srr.currentNormal(pos);
   return SpawnSpikeAtSurfacePoint(srr, pos, outNormal, scale, ownerId, isBonusNoCap);
  }

  // Spawns a SpikeAttack at exact surfacePos pointing OUTWARD along outwardNormal!
  // Note: Vanilla SpikeAttack thrusts along -fixTrans.up, so fixTrans.up MUST equal -outwardNormal!
  public static SpikeAttack SpawnSpikeAtSurfacePoint(StickyRoundedRectangle srr, Vec2 surfacePos, Vec2 outwardNormal, Fix scale, int ownerId, bool isBonusNoCap) {
   if (SpikeAttackPrefab == null) CachePrefabs();
   if (SpikeAttackPrefab == null || srr == null || srr.IsDestroyed) return null;
   srr.UpdateBounds();
   Vec2 norm = Vec2.NormalizedSafe(outwardNormal);
   if (norm == Vec2.zero) norm = srr.currentNormal(surfacePos);
   if (norm == Vec2.zero) norm = Vec2.up;
   var sp = FixTransform.InstantiateFixed(SpikeAttackPrefab, surfacePos);
   var ft = sp.GetComponent<FixTransform>();
   if (ft != null) ft.up = -norm;
   sp.transform.SetParent(srr.transform);
   float parentScaleX = Math.Abs(srr.transform.localScale.x) > 0.001f ? srr.transform.localScale.x : 1f;
   sp.transform.localScale = new Vector3(1f / parentScaleX, 1f / parentScaleX, 1f);
   Fix clamped = Fix.Clamp(scale, (Fix)0.3, (Fix)3L);
   sp.Initialize(surfacePos, (Fix)0.5, srr, clamped, true);
   SpikeOwnerById[sp.GetInstanceID()] = ownerId;
   SpikeAgeById[sp.GetInstanceID()] = Fix.Zero;
   if (isBonusNoCap) SpikeBonusNoCap.Add(sp.GetInstanceID());
   var hb = sp.GetComponent<Hitbox>();
   if (hb != null) hb.SetPlayerId(ownerId);
   ApplyHomeSpikeTint(sp, ownerId);
   return sp;
  }

  public static void ApplyHomeSpikeTint(SpikeAttack sp, int ownerId) {
   if (sp == null || ownerId <= 0 || !Has(ownerId, "spike_safe")) return;
   try {
    var ph = PlayerHandler.Get();
    var p = ph != null ? ph.GetPlayer(ownerId) : null;
    Color tint = new Color(0.45f, 0.95f, 0.55f, 1f);
    if (p != null && p.Color != null) {
     if (p.Color.HasProperty("_MainColor")) tint = p.Color.GetColor("_MainColor");
     else if (p.Color.HasProperty("_Color")) tint = p.Color.GetColor("_Color");
    }
    var rens = sp.GetComponentsInChildren<SpriteRenderer>(true);
    for (int i = 0; i < rens.Length; i++) {
     if (rens[i] != null) rens[i].color = Color.Lerp(Color.white, tint, 0.78f);
    }
   } catch { }
  }

  public static BoplBody SpawnMineAt(Vec2 pos, int ownerId) {
   if (MinePrefab == null) CachePrefabs();
   if (MinePrefab == null) return null;
   var body = FixTransform.InstantiateFixed(MinePrefab, pos);
   var item = body.GetComponent<Item>();
   if (item != null) item.OwnerId = ownerId;
   var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(ownerId) : null;
   var mine = body.GetComponent<Mine>();
   if (mine != null && p != null) mine.SetMaterial(p.Color);
   return body;
  }

  public static void ApplyInvisibilityVisual(GameObject go, int ownerId, bool ownerSeesFaint) {
   if (go == null) return;
   InvisibleProjectiles.Add(go.GetInstanceID());
   var ph = PlayerHandler.Get();
   var p = ph != null ? ph.GetPlayer(ownerId) : null;
   bool isLocalOwner = p != null && p.IsLocalPlayer;
   float alpha = (ownerSeesFaint && isLocalOwner) ? 0.22f : 0f;
   var rens = go.GetComponentsInChildren<SpriteRenderer>(true);
   for (int i = 0; i < rens.Length; i++) {
    Color c = rens[i].color;
    c.a = alpha;
    rens[i].color = c;
   }
   var ps = go.GetComponentsInChildren<ParticleSystem>(true);
   for (int i = 0; i < ps.Length; i++) {
    var main = ps[i].main;
    Color c = main.startColor.color;
    c.a = alpha;
    main.startColor = c;
   }
  }

  public static void ResetAllCooldownsForPlayer(int playerId) {
   var slimes = UObj.FindObjectsOfType<SlimeController>();
   for (int i = 0; i < slimes.Length; i++) {
    var sc = slimes[i];
    if (sc == null || sc.IsDestroyed || sc.playerNumber != playerId) continue;
    var timers = SlimeTimersField != null ? SlimeTimersField.GetValue(sc) as Fix[] : null;
    if (timers == null) continue;
    for (int j = 0; j < timers.Length; j++) timers[j] = (Fix)100000L;
    if (sc.AbilityReadyIndicators != null) {
     for (int j = 0; j < sc.AbilityReadyIndicators.Length; j++) {
      if (sc.AbilityReadyIndicators[j] != null) {
       sc.AbilityReadyIndicators[j].SetCooldownProgress(1f);
       sc.AbilityReadyIndicators[j].ResetAnimation();
      }
     }
    }
   }
  }

  public static double ComputeCooldownMultiplier(int playerId, string weapon) {
   double mult = 1.0;
   // 1. Weapon-specific cooldown perk (additive within perk)
   string cdPerk = WeaponCooldownPerkId(weapon);
   if (cdPerk != null) {
    mult *= ReductionMul(playerId, cdPerk, 0.0);
   }
   // 2. General Focused Loadout (-50% per tier, additive within perk, multiplicative across perks!)
   if (Has(playerId, "gen_less_slot")) {
    mult *= ReductionMul(playerId, "gen_less_slot", 0.0);
   }
   // 3. Push Invincible Unique (+100% cooldown)
   if (weapon == "Push" && Has(playerId, "push_invinc")) {
    var def = Catalog.Perk("push_invinc");
    double extraPct = def != null ? def.Val(1) : 100.0;
    mult *= PerkMath.IncreaseMul(extraPct);
   }
   // 4. Invisibility Invincible Unique: cooldown reduction cannot go below -80% (multiplier >= 0.20)
   if (weapon == "Invisibility" && Has(playerId, "invis_invinc")) {
    if (mult < 0.20) mult = 0.20;
   }
   // 5. Aimed Meteor Unique: minimum cooldown of 20% of base cooldown (multiplier >= 0.20)
   if (weapon == "Meteor" && Has(playerId, "meteor_aim")) {
    if (mult < 0.20) mult = 0.20;
   }
   return Math.Max(0.0, mult);
  }

  public static double ComputeFirstUseMultiplier(int playerId, string weapon) {
   double mult = 1.0;
   if (Has(playerId, "gen_first_use_cd")) {
    mult *= ReductionMul(playerId, "gen_first_use_cd", 0.0);
   }
   if (weapon == "Revival" && Has(playerId, "revive_first_cd")) {
    mult *= ReductionMul(playerId, "revive_first_cd", 0.0);
   }
   return Math.Max(0.0, mult);
  }

  public static string WeaponCooldownPerkId(string weapon) {
   switch (weapon) {
    case "Dash": return "dash_cd";
    case "Grenade": return "grenade_cd";
    case "Bow": return "bow_cd";
    case "Engine": return "engine_cd";
    case "Blink Gun": return "blink_cd";
    case "Gust": return "gust_cd";
    case "Growth Ray": return "grow_cd";
    case "Rock": return "rock_cd";
    case "Missile": return "missile_cd";
    case "Spike": return "spike_cd";
    case "Time Stop": return "time_cd";
    case "Smoke": return "smoke_cd";
    case "Platform": return "plat_cd";
    case "Revival": return "revive_cd";
    case "Roll": return "roll_cd";
    case "Shrink Ray": return "shrink_cd";
    case "Invisibility": return "invis_cd";
    case "Meteor": return "meteor_cd";
    case "Throw": return "throw_cd";
    case "Tesla Coil": return "tesla_cd";
    case "Mine": return "mine_cd";
    case "Teleport": return "tp_cd";
    case "Drill": return "drill_cd";
    case "Grappling Hook": return "hook_cd";
    case "Beam": return "beam_cd";
    case "Duplicator": return "dupe_cd";
    case "Magnet Gun": return "magnet_cd";
    default: return null;
   }
  }

  public static void RegisterAbilityBinding(GameObject go, int playerId, string weapon) {
   if (go == null) return;
   var amb = go.GetComponent<AbilityMonoBehaviour>();
   if (amb != null) {
    int id = amb.GetInstanceID();
    AbilityWeaponById[id] = weapon;
    AbilityOwnerById[id] = playerId;
   }
   var comps = go.GetComponentsInChildren<MonoBehaviour>(true);
   for (int i = 0; i < comps.Length; i++) {
    if (comps[i] == null) continue;
    int cid = comps[i].GetInstanceID();
    AbilityWeaponById[cid] = weapon;
    AbilityOwnerById[cid] = playerId;
   }
  }

  public static void SetCustomInvulnerable(PlayerCollision col, uint mask, bool on) {
   if (col == null || col.IsDestroyed) return;
   col.SetInvulnerable(on, mask);
   if (mask != InvulnBits.RoundSpawn) {
    if (on) CustomInvulnSlimeIds.Add(col.GetInstanceID());
    else if (!col.IsInvulnerable) CustomInvulnSlimeIds.Remove(col.GetInstanceID());
   }
  }

  public static readonly FieldInfo PlayerColIdHolderField = AccessTools.Field(typeof(PlayerCollision), "playerIdHolder");
  public static readonly FieldInfo PlayerColBodyField = AccessTools.Field(typeof(PlayerCollision), "body");

  public static int GetCollisionPlayerId(PlayerCollision col) {
   if (col == null || PlayerColIdHolderField == null) return 0;
   var h = PlayerColIdHolderField.GetValue(col) as IPlayerIdHolder;
   return h != null ? h.GetPlayerId() : 0;
  }

  // Deterministic per-tick update called by PerkSimTicker
  public static void TickSimulation(Fix dt) {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting) return;
   if (GameSessionHandler.HasGameEnded()) return;

   TickSpawnInvulnerability(dt);
   TickReviveGraceInvuln(dt);
   TickPhylacteryInvuln(dt);
   TickDelayedExplosions(dt);
   TickSmokeWaves(dt);
   TickImpersonations(dt);
   TickHomingObjects(dt);
   TickStuckArrows(dt);
   TickSmokeExposure(dt);
   TickTemporaryTimers(dt);
   TickDecoys(dt);
   TickJetpacks(dt);
   TickRemoteMissiles(dt);
   WeaponPerks_Projectiles.TickBluetoothMissiles(dt);
   WeaponPerks_Projectiles.TickProjectilePerks(dt);
   WeaponPerks_Mobility.TickMobilityPerks(dt);
   TickWinchZips(dt);
   TickTectonicPlatforms(dt);
   WeaponPerks_ArenaAndSpells.TickArenaPerks(dt);
   NegativePerks.TickSimulation(dt);
  }

  static void TickPhylacteryInvuln(Fix dt) {
   var expired = new HashSet<int>();
   if (PhylacteryInvulnTimers.Count > 0) {
    var keys = PhylacteryInvulnTimers.Keys.OrderBy(k => k).ToList();
    for (int i = 0; i < keys.Count; i++) {
     int pid = keys[i];
     Fix rem = PhylacteryInvulnTimers[pid] - GameTime.FixedDeltaTime(pid, dt);
     if (rem <= Fix.Zero) {
      PhylacteryInvulnTimers.Remove(pid);
      expired.Add(pid);
     } else {
      PhylacteryInvulnTimers[pid] = rem;
     }
    }
   }
   if (PhylacteryInvulnTimers.Count > 0 || expired.Count > 0) {
    var cols = UObj.FindObjectsOfType<PlayerCollision>();
    for (int i = 0; i < cols.Length; i++) {
     var col = cols[i];
     if (col == null || col.IsDestroyed) continue;
     int pid = GetCollisionPlayerId(col);
     if (pid <= 0) continue;
     if (PhylacteryInvulnTimers.ContainsKey(pid)) {
      var sc = col.GetComponent<SlimeController>();
      if (sc == null || !ActiveDecoySlimes.Contains(sc.GetInstanceID())) {
       col.SetInvulnerable(true, InvulnBits.Phylactery);
      }
     } else if (expired.Contains(pid)) {
      col.SetInvulnerable(false, InvulnBits.Phylactery);
     }
    }
    if (expired.Count > 0) {
     var allCols = Resources.FindObjectsOfTypeAll<PlayerCollision>();
     for (int i = 0; i < allCols.Length; i++) {
      var col = allCols[i];
      if (col == null || col.IsDestroyed || !col.gameObject.scene.IsValid()) continue;
      int pid = GetCollisionPlayerId(col);
      if (pid <= 0 || expired.Contains(pid)) col.SetInvulnerable(false, InvulnBits.Phylactery);
     }
    }
   }
  }

  public static void RenderInGameCurseOverlays() {
   NegativePerks.RenderInGameOverlays();
  }

  static void TickReviveGraceInvuln(Fix dt) {
   var expired = new HashSet<int>();
   if (ReviveInvulnTimers.Count > 0) {
    var keys = ReviveInvulnTimers.Keys.OrderBy(k => k).ToList();
    for (int i = 0; i < keys.Count; i++) {
     int pid = keys[i];
     Fix rem = ReviveInvulnTimers[pid] - GameTime.FixedDeltaTime(pid, dt);
     if (rem <= Fix.Zero) {
      ReviveInvulnTimers.Remove(pid);
      expired.Add(pid);
     } else {
      ReviveInvulnTimers[pid] = rem;
     }
    }
   }
   if (ReviveInvulnTimers.Count > 0 || expired.Count > 0) {
    var cols = UObj.FindObjectsOfType<PlayerCollision>();
    for (int i = 0; i < cols.Length; i++) {
     var col = cols[i];
     if (col == null || col.IsDestroyed) continue;
     int pid = GetCollisionPlayerId(col);
     if (pid <= 0) continue;
     if (ReviveInvulnTimers.ContainsKey(pid)) {
      var sc = col.GetComponent<SlimeController>();
      if (sc == null || !ActiveDecoySlimes.Contains(sc.GetInstanceID())) {
       col.SetInvulnerable(true, InvulnBits.ReviveGrace);
      }
     } else if (expired.Contains(pid)) {
      col.SetInvulnerable(false, InvulnBits.ReviveGrace);
     }
    }
    if (expired.Count > 0) {
     var allCols = Resources.FindObjectsOfTypeAll<PlayerCollision>();
     for (int i = 0; i < allCols.Length; i++) {
      var col = allCols[i];
      if (col == null || col.IsDestroyed || !col.gameObject.scene.IsValid()) continue;
      int pid = GetCollisionPlayerId(col);
      if (pid <= 0 || expired.Contains(pid)) col.SetInvulnerable(false, InvulnBits.ReviveGrace);
     }
    }
   }
  }

  static readonly FieldInfo SmokeTimeDetF = AccessTools.Field(typeof(FlammableSmoke), "timeSinceDetonated");
  static readonly FieldInfo SmokeFtF = AccessTools.Field(typeof(FlammableSmoke), "fixTrans");

  static void TickSmokeWaves(Fix dt) {
   if (GameTime.IsTimeStopped() || SmokeWaves.Count == 0) return;
   var smokes = UObj.FindObjectsOfType<FlammableSmoke>();
   for (int i = SmokeWaves.Count - 1; i >= 0; i--) {
    var w = SmokeWaves[i];
    w.Radius += w.Speed * dt;
    Fix r2 = w.Radius * w.Radius;
    for (int j = 0; j < smokes.Length; j++) {
     var sm = smokes[j];
     if (sm == null || sm.IsDestroyed || !sm.gameObject.activeInHierarchy) continue;
     if (SmokeTimeDetF != null && (Fix)SmokeTimeDetF.GetValue(sm) >= Fix.Zero) continue;
     var ft = SmokeFtF != null ? SmokeFtF.GetValue(sm) as FixTransform : sm.GetComponent<FixTransform>();
     if (ft == null) continue;
     if (Vec2.SqrMagnitude(ft.position - w.Origin) <= r2) {
      WaveIgnitedSmokes.Add(sm.GetInstanceID());
      sm.Ignite();
     }
    }
    if (w.Radius >= w.MaxRadius) {
     SmokeWaves.RemoveAt(i);
    }
   }
  }

  static void TickSpawnInvulnerability(Fix dt) {
   var expired = new HashSet<int>();
   if (RoundSpawnInvulnTimers.Count > 0) {
    var keys = RoundSpawnInvulnTimers.Keys.OrderBy(k => k).ToList();
    for (int i = 0; i < keys.Count; i++) {
     int pid = keys[i];
     Fix rem = RoundSpawnInvulnTimers[pid] - GameTime.FixedDeltaTime(pid, dt);
     if (rem <= Fix.Zero) {
      RoundSpawnInvulnTimers.Remove(pid);
      expired.Add(pid);
     } else {
      RoundSpawnInvulnTimers[pid] = rem;
     }
    }
   }
   // Always sync InvulnBits.RoundSpawn on active PlayerCollisions (clears any stale bit if timer already ended!)
   var cols = UObj.FindObjectsOfType<PlayerCollision>();
   for (int i = 0; i < cols.Length; i++) {
    var col = cols[i];
    if (col == null || col.IsDestroyed) continue;
    int pid = GetCollisionPlayerId(col);
    if (pid <= 0) continue;
    if (RoundSpawnInvulnTimers.ContainsKey(pid)) {
     var sc = col.GetComponent<SlimeController>();
     if (sc == null || !ActiveDecoySlimes.Contains(sc.GetInstanceID())) {
      col.SetInvulnerable(true, InvulnBits.RoundSpawn);
     }
    } else {
     col.SetInvulnerable(false, InvulnBits.RoundSpawn);
    }
   }
   if (expired.Count > 0) {
    // CRITICAL: Also clear InvulnBits.RoundSpawn on ALL INACTIVE ability & slime PlayerCollisions in the scene!
    // Otherwise an ability cast during the opening 2s would retain RoundSpawn invuln every time it is cast later in the round!
    var allCols = Resources.FindObjectsOfTypeAll<PlayerCollision>();
    for (int i = 0; i < allCols.Length; i++) {
     var col = allCols[i];
     if (col == null || col.IsDestroyed || !col.gameObject.scene.IsValid()) continue;
     int pid = GetCollisionPlayerId(col);
     if (pid <= 0 || expired.Contains(pid)) {
      col.SetInvulnerable(false, InvulnBits.RoundSpawn);
     }
    }
   }
  }

  static void TickTectonicPlatforms(Fix dt) {
   if (GameTime.IsTimeStopped() || TectonicSettleTimers.Count == 0) return;
   var keys = TectonicSettleTimers.Keys.ToList();
   for (int i = 0; i < keys.Count; i++) {
    int id = keys[i];
    AnimateVelocity av;
    if (!TectonicSettleAvs.TryGetValue(id, out av) || av == null || av.IsDestroyed) {
     TectonicSettleTimers.Remove(id);
     TectonicSettleAvs.Remove(id);
     continue;
    }
    var gb = av.GetComponent<BoplBody>();
    if (gb != null && !gb.IsDestroyed) {
     av.ActAsFloatingPlatformForAFrame();
     bool prev = av.HomeIsMovable;
     av.HomeIsMovable = true;
     av.HomePosition = gb.position;
     if (!av.isInRotationMode()) av.homeRotation = gb.rotation;
     av.HomeIsMovable = prev;
    }
    Fix rem = TectonicSettleTimers[id] - dt;
    if (rem <= Fix.Zero) {
     TectonicSettleTimers.Remove(id);
     TectonicSettleAvs.Remove(id);
    } else {
     TectonicSettleTimers[id] = rem;
    }
   }
  }

  static void TickWinchZips(Fix dt) {
   if (GameTime.IsTimeStopped() || WinchZips.Count == 0) return;
   for (int i = WinchZips.Count - 1; i >= 0; i--) {
    var z = WinchZips[i];
    if (z.Rope == null || !z.Rope.enabled || z.PullBody == null || z.PullBody.IsDestroyed || !z.PullBody.gameObject.activeInHierarchy) {
     WinchZips.RemoveAt(i);
     continue;
    }
    z.TimeLeft -= dt;
    Vec2 dest;
    if (z.PullEnemyToOwner) {
     var ownerPlayer = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(z.DestOwnerId) : null;
     if (ownerPlayer == null || !ownerPlayer.IsAlive) { WinchZips.RemoveAt(i); continue; }
     dest = ownerPlayer.Position;
    } else {
     // Zip Line: pull caster toward hook end (segment[0] since hook attaches at topAttachment=true)
     dest = z.Rope.segment[0];
    }
    Vec2 delta = dest - z.PullBody.position;
    Fix dist = Vec2.Magnitude(delta);
    if (dist <= (Fix)2.4 || z.TimeLeft <= Fix.Zero) {
     WinchZips.RemoveAt(i);
     continue;
    }
    if (z.PullPhysics != null && z.PullPhysics.IsGrounded()) z.PullPhysics.UnGround(true, false);
    Vec2 dir = delta / dist;
    Fix stepDist = Fix.Min(dist - (Fix)1.8, (Fix)68L * dt);
    if (stepDist > Fix.Zero) {
     z.PullBody.position += dir * stepDist;
     z.PullBody.selfImposedVelocity = dir * (Fix)26L;
     z.PullBody.externalVelocity = Vec2.zero;
    }
    // Keep rope segments smoothly interpolated between endpoints so vanilla maxStretchLength never snaps the rope!
    int count = z.Rope.segmentCount;
    if (count > 4) {
     if (z.PullEnemyToOwner) z.Rope.ReelInSegment(3);
     else z.Rope.ReverseReelInSegment(3);
     count = z.Rope.segmentCount;
    }
    if (count >= 2) {
     Vec2 p0 = z.PullEnemyToOwner ? z.PullBody.position : dest;
     Vec2 pN = z.PullEnemyToOwner ? dest : z.PullBody.position;
     for (int s = 0; s < count; s++) {
      Fix t = (Fix)s / (Fix)(count - 1);
      Vec2 interp = Vec2.Lerp(p0, pN, t);
      z.Rope.segment[s] = interp;
      z.Rope.segmentPrev[s] = interp;
     }
    }
   }
  }

  static void TickDelayedExplosions(Fix dt) {
   if (GameTime.IsTimeStopped()) return;
   for (int i = DelayedExplosions.Count - 1; i >= 0; i--) {
    var t = DelayedExplosions[i];
    t.Delay -= dt;
    if (t.Delay <= Fix.Zero) {
     SpawnExplosion(t.Pos, t.Scale, t.OwnerId, t.CanHurtOwner);
     DelayedExplosions.RemoveAt(i);
    }
   }
  }

  static void TickImpersonations(Fix dt) {
   if (ActiveImpersonations.Count == 0) return;
   var expired = new List<int>();
   foreach (var kv in ActiveImpersonations) {
    kv.Value.TimeRemaining -= GameTime.FixedDeltaTime(kv.Key, dt);
    if (kv.Value.TimeRemaining <= Fix.Zero) expired.Add(kv.Key);
   }
   for (int i = 0; i < expired.Count; i++) {
    WeaponPerks_RaysAndBeams.RevertImpersonation(expired[i]);
   }
  }

  static void TickHomingObjects(Fix dt) {
   if (GameTime.IsTimeStopped()) return;
   for (int i = HomingObjects.Count - 1; i >= 0; i--) {
    var h = HomingObjects[i];
    if (h.Body == null || h.Body.IsDestroyed || !h.Body.gameObject.activeInHierarchy) {
     HomingObjects.RemoveAt(i);
     continue;
    }
    if (h.MaxLife > Fix.Zero) {
     h.Age += dt;
     if (h.Age >= h.MaxLife) {
      Updater.DestroyFix(h.Body.gameObject);
      HomingObjects.RemoveAt(i);
      continue;
     }
    }
    Vec2 enemyPos; SlimeController enemySc;
    if (!FindNearestEnemy(h.OwnerId, h.Body.position, out enemyPos, out enemySc)) continue;
    Vec2 vel = h.Body.velocity;
    Fix speed = Vec2.Magnitude(vel);
    if (speed < h.MinSpeed) speed = h.MinSpeed;
    if (speed <= (Fix)0.1) continue;
    Vec2 curDir = vel / speed;
    Vec2 desired = Vec2.NormalizedSafe(enemyPos - h.Body.position);
    if (desired == Vec2.zero) continue;
    Fix t = Fix.Clamp(h.TurnRate * dt, Fix.Zero, Fix.One);
    Vec2 newDir = Vec2.NormalizedSafe(Vec2.Lerp(curDir, desired, t));
    if (newDir != Vec2.zero) {
     h.Body.velocity = newDir * speed;
     if (!h.IsBoulder) h.Body.up = newDir;
    }
   }
  }

  static readonly FieldInfo SlimeAbListF = AccessTools.Field(typeof(SlimeController), "abilities");

  public static void DestroyDecoySlime(SlimeController decoy, bool spawnSmoke) {
   if (decoy == null) return;
   int did = decoy.GetInstanceID();
   int ownerId = decoy.playerNumber;
   Vec2 pos = !decoy.IsDestroyed ? decoy.GetPos() : Vec2.zero;
   ActiveDecoySlimes.Remove(did);
   for (int i = Decoys.Count - 1; i >= 0; i--) {
    if (Decoys[i].Slime == decoy || (Decoys[i].Slime != null && Decoys[i].Slime.GetInstanceID() == did)) {
     Decoys.RemoveAt(i);
    }
   }
   if (!decoy.IsDestroyed) {
    var abs = SlimeAbListF != null ? SlimeAbListF.GetValue(decoy) as List<AbilityMonoBehaviour> : null;
    if (abs != null) {
     for (int a = 0; a < abs.Count; a++) {
      if (abs[a] != null && !abs[a].IsDestroyed) Updater.DestroyFix(abs[a].gameObject);
     }
     abs.Clear();
    }
    Updater.DestroyFix(decoy.gameObject);
    if (spawnSmoke && ownerId > 0) SpawnSmokeCloud(pos, (Fix)0.8, ownerId);
   }
  }

  static void TickStuckArrows(Fix dt) {
   if (GameTime.IsTimeStopped() || StuckArrowTimers.Count == 0) return;
   var arrows = UObj.FindObjectsOfType<Arrow>();
   var cols = UObj.FindObjectsOfType<PlayerCollision>();
   var keys = StuckArrowTimers.Keys.ToList();
   for (int i = 0; i < keys.Count; i++) {
    int id = keys[i];
    Arrow arr = null;
    for (int j = 0; j < arrows.Length; j++) {
     if (arrows[j] != null && !arrows[j].IsDestroyed && arrows[j].GetInstanceID() == id) { arr = arrows[j]; break; }
    }
    if (arr == null || !arr.gameObject.activeInHierarchy) {
     StuckArrowTimers.Remove(id);
     StuckArrowOwners.Remove(id);
     continue;
    }
    Fix rem = StuckArrowTimers[id] - dt;
    if (rem <= Fix.Zero) {
     StuckArrowTimers.Remove(id);
     StuckArrowOwners.Remove(id);
     Updater.DestroyFix(arr.gameObject);
     continue;
    }
    StuckArrowTimers[id] = rem;

    // Lethal Thorns Unique: vanilla Arrow.OnCollide destroys Arrow.hitbox on landing, so perform deterministic lethal contact check here!
    int ownerId;
    if (!StuckArrowOwners.TryGetValue(id, out ownerId)) ownerId = Constants.ENVIRONMENTAL_PLAYER_ID;
    var ft = arr.GetComponent<FixTransform>();
    Vec2 aPos = ft != null ? ft.position : new Vec2(FixFromDouble(arr.transform.position.x), FixFromDouble(arr.transform.position.y));
    Vec2 aTip = ft != null ? (aPos + ft.up * ((Fix)0.75 * ft.Scale)) : aPos;
    Fix killRad = (Fix)1.15 * (ft != null ? Fix.Max(Fix.One, ft.Scale) : Fix.One);
    Fix killRadSq = killRad * killRad;
    for (int c = 0; c < cols.Length; c++) {
     var col = cols[c];
     if (col == null || col.IsDestroyed || !col.gameObject.activeInHierarchy || col.IsInvulnerable) continue;
     var pb = PlayerColBodyField != null ? PlayerColBodyField.GetValue(col) as PlayerBody : null;
     var cFt = col.GetComponent<FixTransform>();
     Vec2 pPos = pb != null ? pb.position : (cFt != null ? cFt.position : Vec2.zero);
     if (Vec2.SqrMagnitude(pPos - aPos) <= killRadSq || Vec2.SqrMagnitude(pPos - aTip) <= killRadSq) {
      col.killPlayer(ownerId, true, false, CauseOfDeath.Other);
     }
    }
   }
  }

  static void TickSmokeExposure(Fix dt) {
   TearGasSilencedSlimes.Clear();
   if (GameTime.IsTimeStopped()) return;
   var smokes = UObj.FindObjectsOfType<FlammableSmoke>();
   if (smokes.Length == 0) { SmokeExposureBySlime.Clear(); return; }
   var slimes = UObj.FindObjectsOfType<SlimeController>();
   // Thermal Goggles: online = lower opacity on owner's screen; offline = lower opacity on clouds the owner is inside
   bool onlineThermal = false;
   if (GameLobby.isOnlineGame && PlayerHandler.Get() != null) {
    var plist = PlayerHandler.Get().PlayerList();
    for (int i = 0; i < plist.Count; i++) {
     var pl = plist[i];
     if (pl != null && pl.IsLocalPlayer && Has(pl.Id, "smoke_thermal")) {
      onlineThermal = true;
      break;
     }
    }
   }
   var thermalSmokes = new HashSet<int>();
   for (int i = 0; i < slimes.Length; i++) {
    var sc = slimes[i];
    if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy) continue;
    if (ActiveDecoySlimes.Contains(sc.GetInstanceID())) continue;
    Vec2 pos = sc.GetPos();
    int toxicOwner = -1;
    Fix minThreshold = (Fix)999L;
    bool inTearGas = false;
    bool slimeHasThermal = !GameLobby.isOnlineGame && Has(sc.playerNumber, "smoke_thermal");
    for (int j = 0; j < smokes.Length; j++) {
     var sm = smokes[j];
     if (sm == null || sm.IsDestroyed || !sm.gameObject.activeInHierarchy) continue;
     var dc = sm.GetComponent<DPhysicsCircle>();
     if (dc == null) continue;
     Fix rad = dc.radius + (Fix)0.5;
     if (Vec2.SqrMagnitude(pos - dc.position) > rad * rad) continue;
     int smId = sm.GetInstanceID();
     if (slimeHasThermal) thermalSmokes.Add(smId);
     int owner;
     if (!SmokeOwnerById.TryGetValue(smId, out owner)) continue;
     if (Has(owner, "smoke_teargas")) inTearGas = true;
     int lvl = Level(owner, "smoke_toxic");
     if (lvl > 0) {
      Fix th = FixFromDouble(Val(owner, "smoke_toxic"));
      if (th < minThreshold) { minThreshold = th; toxicOwner = owner; }
     }
    }
    int sid = sc.GetInstanceID();
    if (inTearGas) TearGasSilencedSlimes.Add(sid);
    if (toxicOwner >= 0) {
     Fix cur;
     SmokeExposureBySlime.TryGetValue(sid, out cur);
     cur += dt;
     SmokeExposureBySlime[sid] = cur;
     if (cur >= minThreshold) {
      SmokeExposureBySlime.Remove(sid);
      var col = sc.GetPlayerCollision();
      if (col != null) col.killPlayer(toxicOwner, true, false, CauseOfDeath.Other);
     }
    } else {
     // Resets immediately on leaving smoke (per Q22)
     SmokeExposureBySlime.Remove(sid);
    }
   }
   // Apply Thermal Goggles visual alpha cleanly (purely visual, zero sim impact)
   for (int j = 0; j < smokes.Length; j++) {
    var sm = smokes[j];
    if (sm == null || sm.IsDestroyed || !sm.gameObject.activeInHierarchy) continue;
    bool lowAlpha = onlineThermal || thermalSmokes.Contains(sm.GetInstanceID());
    float targetA = lowAlpha ? 0.25f : 1f;
    var srs = sm.GetComponentsInChildren<SpriteRenderer>(true);
    for (int k = 0; k < srs.Length; k++) {
     if (srs[k] == null) continue;
     Color c = srs[k].color;
     if (Mathf.Abs(c.a - targetA) > 0.02f) {
      c.a = targetA;
      srs[k].color = c;
     }
    }
    if (SmokeChildSpriteF != null) {
     var csr = SmokeChildSpriteF.GetValue(sm) as SpriteRenderer;
     if (csr != null) {
      Color c = csr.color;
      if (Mathf.Abs(c.a - targetA) > 0.02f) {
       c.a = targetA;
       csr.color = c;
      }
     }
    }
   }
  }

  static void TickTemporaryTimers(Fix dt) {
   // Dash second-charge window
   if (DashSecondWindow.Count > 0) {
    var keys = DashSecondWindow.Keys.ToList();
    for (int i = 0; i < keys.Count; i++) {
     int k = keys[i];
     Fix rem = DashSecondWindow[k] - dt;
     if (rem <= Fix.Zero) {
      DashSecondWindow.Remove(k);
      DashSecondCharge.Remove(k);
     } else DashSecondWindow[k] = rem;
    }
   }
   // Roll hop window
   if (RollHopRemaining.Count > 0) {
    var keys = RollHopRemaining.Keys.ToList();
    for (int i = 0; i < keys.Count; i++) {
     int k = keys[i];
     Fix rem = RollHopRemaining[k] - dt;
     if (rem <= Fix.Zero) {
      RollHopRemaining.Remove(k);
      RollHopSourcePlatform.Remove(k);
      RollHopMovingRight.Remove(k);
     } else RollHopRemaining[k] = rem;
    }
   }
   // Temporary Revival invisibility (5s)
   if (TemporaryReviveInvis.Count > 0) {
    var keys = TemporaryReviveInvis.Keys.ToList();
    for (int i = 0; i < keys.Count; i++) {
     int pid = keys[i];
     Fix rem = TemporaryReviveInvis[pid] - GameTime.FixedDeltaTime(pid, dt);
     var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
     if (rem <= Fix.Zero) {
      TemporaryReviveInvis.Remove(pid);
      if (p != null) { p.isInvisible = false; p.timeSpentInvisible = Fix.Zero; }
     } else {
      TemporaryReviveInvis[pid] = rem;
      if (p != null) { p.isInvisible = true; p.timeSpentInvisible = Fix.Zero; }
     }
    }
   }
   // Revival Grace Period 0.5s window
   if (ReviveGraceWindow.Count > 0) {
    var keys = ReviveGraceWindow.Keys.ToList();
    for (int i = 0; i < keys.Count; i++) {
     int pid = keys[i];
     Fix rem = ReviveGraceWindow[pid] - GameTime.FixedDeltaTime(pid, dt);
     if (rem <= Fix.Zero) ReviveGraceWindow.Remove(pid);
     else ReviveGraceWindow[pid] = rem;
    }
   }
   // Blink Gun Fluster (silence) timers
   if (FlusterTimers.Count > 0) {
    var keys = FlusterTimers.Keys.ToList();
    for (int i = 0; i < keys.Count; i++) {
     int pid = keys[i];
     Fix rem = FlusterTimers[pid] - GameTime.FixedDeltaTime(pid, dt);
     if (rem <= Fix.Zero) FlusterTimers.Remove(pid);
     else FlusterTimers[pid] = rem;
    }
   }
   // Blink Gun Drowsy (root/cannot move) timers
   if (DrowsyTimers.Count > 0) {
    var keys = DrowsyTimers.Keys.ToList();
    for (int i = 0; i < keys.Count; i++) {
     int pid = keys[i];
     Fix rem = DrowsyTimers[pid] - GameTime.FixedDeltaTime(pid, dt);
     if (rem <= Fix.Zero) DrowsyTimers.Remove(pid);
     else DrowsyTimers[pid] = rem;
    }
   }
   // Grappling Hook Weighted Tether slow timers
   if (HookSlowTimers.Count > 0) {
    var keys = HookSlowTimers.Keys.ToList();
    for (int i = 0; i < keys.Count; i++) {
     int sid = keys[i];
     Fix rem = HookSlowTimers[sid] - dt;
     if (rem <= Fix.Zero) {
      HookSlowTimers.Remove(sid);
      HookSlowPct.Remove(sid);
     } else HookSlowTimers[sid] = rem;
    }
   }
   // Tesla Portal re-teleport immunity timers
   if (TeslaPortalImmunity.Count > 0) {
    var keys = TeslaPortalImmunity.Keys.ToList();
    for (int i = 0; i < keys.Count; i++) {
     int pid = keys[i];
     Fix rem = TeslaPortalImmunity[pid] - GameTime.FixedDeltaTime(pid, dt);
     if (rem <= Fix.Zero) TeslaPortalImmunity.Remove(pid);
     else TeslaPortalImmunity[pid] = rem;
    }
   }
  }

  static void TickDecoys(Fix dt) {
   if (GameTime.IsTimeStopped()) return;
   for (int i = Decoys.Count - 1; i >= 0; i--) {
    var d = Decoys[i];
    if (d.Slime == null || d.Slime.IsDestroyed || !d.Slime.gameObject.activeInHierarchy) {
     if (d.Slime != null) ActiveDecoySlimes.Remove(d.Slime.GetInstanceID());
     Decoys.RemoveAt(i);
     continue;
    }
    d.TimeLeft -= dt;
    if (d.TimeLeft <= Fix.Zero) {
     DestroyDecoySlime(d.Slime, true);
    }
   }
  }

  static void TickJetpacks(Fix dt) {
   if (GameTime.IsTimeStopped()) return;
   for (int i = Jetpacks.Count - 1; i >= 0; i--) {
    var j = Jetpacks[i];
    if (j.Slime == null || j.Slime.IsDestroyed || !j.Slime.gameObject.activeInHierarchy) {
     Jetpacks.RemoveAt(i);
     continue;
    }
    j.TimeLeft -= GameTime.FixedDeltaTime(j.OwnerId, dt);
    var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(j.OwnerId) : null;
    Vec2 aim = p != null ? Vec2.NormalizedSafe(p.AimVector()) : Vec2.up;
    if (aim == Vec2.zero) aim = Vec2.up;
    if (j.Slime.playerPhysics != null && j.Slime.playerPhysics.IsGrounded()) {
     j.Slime.playerPhysics.UnGround(true, false);
    }
    if (j.Slime.body != null) {
     j.Slime.body.externalVelocity += aim * j.Force * dt;
    }
    if (j.TimeLeft <= Fix.Zero) {
     if (j.ExplodeOnEnd) SpawnExplosion(j.Slime.GetPos(), Fix.One, j.OwnerId, false);
     Jetpacks.RemoveAt(i);
    }
   }
  }

  public static Vec2 SteerVectorSmooth(Vec2 curDir, Vec2 targetDir, Fix maxTurnAngle) {
   Vec2 cur = Vec2.NormalizedSafe(curDir);
   Vec2 tgt = Vec2.NormalizedSafe(targetDir);
   if (cur == Vec2.zero) return tgt;
   if (tgt == Vec2.zero || maxTurnAngle <= Fix.Zero) return cur;
   Fix dot = Vec2.Dot(cur, tgt);
   Fix cross = Vec2.Cross(cur, tgt);
   if (dot >= Fix.Zero) {
    if (maxTurnAngle >= Fix.PiOver2) return tgt;
    Fix sinMax = Fix.Sin(maxTurnAngle);
    if (Fix.Abs(cross) <= sinMax) return tgt;
   }
   Fix signedStep = cross >= Fix.Zero ? maxTurnAngle : -maxTurnAngle;
   return Vec2.NormalizedSafe(Vec2.ComplexMul(new Vec2(signedStep), cur));
  }

  public static bool IsMissileRemotelyControlled(int missileInstanceId) {
   for (int i = 0; i < RemoteMissiles.Count; i++) {
    var rm = RemoteMissiles[i];
    if (rm.Steering && rm.Missile != null && !rm.Missile.IsDestroyed && rm.Missile.GetInstanceID() == missileInstanceId) return true;
   }
   return false;
  }

  static bool HasActiveRemoteMissileForPlayer(int playerId) {
   for (int i = 0; i < RemoteMissiles.Count; i++) {
    if (RemoteMissiles[i].Steering && RemoteMissiles[i].OwnerId == playerId) return true;
   }
   return false;
  }

  static void TickRemoteMissiles(Fix dt) {
   if (GameTime.IsTimeStopped()) return;
   for (int i = RemoteMissiles.Count - 1; i >= 0; i--) {
    var rm = RemoteMissiles[i];
    var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(rm.OwnerId) : null;
    if (rm.Missile == null || rm.Missile.IsDestroyed || rm.Body == null || rm.Body.IsDestroyed || !rm.Missile.gameObject.activeInHierarchy) {
     rm.Steering = false;
     RemoteMissiles.RemoveAt(i);
     if (p != null && !HasActiveRemoteMissileForPlayer(rm.OwnerId)) p.InSparkShot = false;
     continue;
    }
    if (p == null || !p.IsAlive) {
     rm.Steering = false;
     RemoteMissiles.RemoveAt(i);
     if (p != null && !HasActiveRemoteMissileForPlayer(rm.OwnerId)) p.InSparkShot = false;
     continue;
    }
    // Release missile control when player lets go of the Missile ability button (with brief 6-tick launch grace)
    bool btnDown = rm.AbilitySlot >= 0 && p.AbilityButtonIsDown(rm.AbilitySlot);
    if (!btnDown && Updater.SimulationTicks - rm.SpawnTick >= 6) {
     rm.Steering = false;
     WeaponPerks_Projectiles.TryTriggerMirvSplit(rm.Missile, rm.Body, rm.OwnerId);
     RemoteMissiles.RemoveAt(i);
     if (!HasActiveRemoteMissileForPlayer(rm.OwnerId)) p.InSparkShot = false;
     continue;
    }
    // Keep missile stabilized while remotely steered so Missile.UpdateSim doesn't trigger instability after 3 ticks!
    rm.Missile.Stabilize();
    // CRITICAL FOR BOTH LOCKSTEP & MOVING WHILE STEERING:
    // InputUpdater.Update() computes AimVector relative to CustomAimAbilityPosition whenever InSparkShot == true,
    // and packs that exact angle into InputPacket for all online peers!
    // Keeping InSparkShot = true + CustomAimAbilityPosition = rm.Body.position ensures the missile ALWAYS chases
    // your cursor even while your slime runs/jumps around, with 100% deterministic lockstep across all peers!
    if (!p.InPlatformTransform && !p.InMachoThrow) {
     p.InSparkShot = true;
     p.CustomAimAbilityPosition = rm.Body.position;
    }
    Vec2 desired = Vec2.NormalizedSafe(p.AimVector());
    if (desired != Vec2.zero) {
     Fix step = GameTime.FixedDeltaTime(rm.OwnerId, dt) * rm.TurnSpeed;
     Vec2 curDir = Vec2.NormalizedSafe(rm.Body.velocity);
     if (curDir == Vec2.zero) curDir = rm.Body.up;
     Vec2 nextDir = SteerVectorSmooth(curDir, desired, step);
     if (nextDir != Vec2.zero) {
      if (Fix.Abs(Vec2.Dot(desired, rm.Body.up)) < (Fix)0.8) {
       rm.Missile.SteerAnimation(Vec2.Cross(desired, rm.Body.up) < Fix.Zero);
      }
      rm.Body.up = nextDir;
      Fix spd = Fix.Max(rm.MinSpeed, Vec2.Magnitude(rm.Body.velocity));
      rm.Body.velocity = nextDir * spd;
     }
    }
   }
  }
 }

 public sealed class PerkSimTicker : MonoUpdatable {
  const int RingSegments = 36;
  const int ArcSegments = 10;
  readonly List<LineRenderer> outerRings = new List<LineRenderer>();
  readonly List<LineRenderer> innerArcs = new List<LineRenderer>();
  Material ringMat;

  private void Awake() {
   Updater.RegisterUpdatable(this);
  }

  public override void Init() { }

  public override void UpdateSim(Fix simDeltaTime) {
   PerkRuntime.TickSimulation(simDeltaTime);
  }

  // Purely visual invincibility halo rendered in LateUpdate — zero physics/lockstep impact!
  private void LateUpdate() {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting || GameSessionHandler.HasGameEnded()) {
    HideRingsFrom(0);
    return;
   }
   try {
    var cols = UObj.FindObjectsOfType<PlayerCollision>();
    int used = 0;
    float t = Time.realtimeSinceStartup;
    for (int i = 0; i < cols.Length; i++) {
     var col = cols[i];
     if (col == null || col.IsDestroyed || !col.gameObject.activeInHierarchy || !col.IsInvulnerable) continue;
     int pid = PerkRuntime.GetCollisionPlayerId(col);
     if (pid <= 0) continue;
     var sc = col.GetComponent<SlimeController>();
     // Do not draw shield while player is hidden during spawn-drop / revive waiting animation
     if (sc != null && !sc.HasSpawned) continue;
     var sr = col.GetComponent<SpriteRenderer>();
     if (sr != null && !sr.enabled) continue;
     // Never leak invisible Ethereal Form players to enemies (local owner still sees a subtle ring!)
     var player = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
     bool invis = PerkRuntime.IsPlayerInvisible(pid);
     if (invis && (player == null || !player.IsLocalPlayer)) continue;

     Vector3 center = col.transform.position;
     var pb = PerkRuntime.PlayerColBodyField != null ? PerkRuntime.PlayerColBodyField.GetValue(col) as PlayerBody : null;
     if (pb != null && !pb.IsDestroyed) center = (Vector3)pb.position;
     center.z = -1.5f;

     float scale = player != null ? Mathf.Clamp((float)player.Scale, 0.35f, 3.2f) : 1f;
     float baseRad = 1.45f * scale;

     // Flash faster during final 0.6s of round-start spawn invincibility to warn player!
     Fix spawnRem;
     bool endingSoon = PerkRuntime.RoundSpawnInvulnTimers.TryGetValue(pid, out spawnRem) && spawnRem > Fix.Zero && spawnRem < (Fix)0.6;
     float pulseFreq = endingSoon ? 18f : 6.5f;
     float pulse = 0.5f + 0.5f * Mathf.Sin(t * pulseFreq);
     float alpha = invis ? 0.38f : (endingSoon ? (0.35f + 0.65f * pulse) : (0.72f + 0.28f * pulse));
     float rad = baseRad * (1f + 0.06f * pulse);

     Color outerCol = Color.Lerp(new Color(1f, 0.84f, 0.22f, alpha), new Color(1f, 0.99f, 0.80f, alpha), pulse);
     Color innerCol = new Color(0.55f, 0.96f, 1f, alpha * 0.92f);

     EnsureRingPool(used + 1);
     DrawCircle(outerRings[used], center, rad, 0.14f * Mathf.Clamp(scale, 0.7f, 1.8f), outerCol);
     DrawSpinningArc(innerArcs[used], center, rad * 1.18f, t * 4.2f + pid * 1.3f, 0.09f * Mathf.Clamp(scale, 0.7f, 1.8f), innerCol);
     used++;
    }
    HideRingsFrom(used);
   } catch { }
  }

  Material GetRingMaterial() {
   if (ringMat == null) {
    Shader sh = Shader.Find("Sprites/Default");
    if (sh == null) sh = Shader.Find("UI/Default");
    ringMat = new Material(sh);
   }
   return ringMat;
  }

  LineRenderer CreateRingRenderer(string name, int count, bool loop, int sortingOrder) {
   var go = new GameObject(name);
   go.transform.SetParent(transform, false);
   var lr = go.AddComponent<LineRenderer>();
   lr.useWorldSpace = true;
   lr.loop = loop;
   lr.positionCount = count;
   lr.material = GetRingMaterial();
   lr.sortingOrder = sortingOrder;
   lr.numCapVertices = 4;
   lr.numCornerVertices = 4;
   lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
   lr.receiveShadows = false;
   return lr;
  }

  void EnsureRingPool(int needed) {
   while (outerRings.Count < needed) {
    outerRings.Add(CreateRingRenderer("InvulnRing_" + outerRings.Count, RingSegments, true, 500));
    innerArcs.Add(CreateRingRenderer("InvulnArc_" + innerArcs.Count, ArcSegments, false, 501));
   }
  }

  void HideRingsFrom(int startIdx) {
   for (int i = startIdx; i < outerRings.Count; i++) {
    if (outerRings[i] != null && outerRings[i].gameObject.activeSelf) outerRings[i].gameObject.SetActive(false);
    if (innerArcs[i] != null && innerArcs[i].gameObject.activeSelf) innerArcs[i].gameObject.SetActive(false);
   }
  }

  static void DrawCircle(LineRenderer lr, Vector3 center, float radius, float width, Color col) {
   if (lr == null) return;
   if (!lr.gameObject.activeSelf) lr.gameObject.SetActive(true);
   lr.startWidth = width;
   lr.endWidth = width;
   lr.startColor = col;
   lr.endColor = col;
   float step = Mathf.PI * 2f / RingSegments;
   for (int i = 0; i < RingSegments; i++) {
    float a = i * step;
    lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * radius, center.y + Mathf.Sin(a) * radius, center.z));
   }
  }

  static void DrawSpinningArc(LineRenderer lr, Vector3 center, float radius, float startAngle, float width, Color col) {
   if (lr == null) return;
   if (!lr.gameObject.activeSelf) lr.gameObject.SetActive(true);
   lr.startWidth = width;
   lr.endWidth = width * 0.25f;
   lr.startColor = col;
   lr.endColor = new Color(col.r, col.g, col.b, 0f);
   float arcLen = Mathf.PI * 0.72f;
   for (int i = 0; i < ArcSegments; i++) {
    float f = i / (float)(ArcSegments - 1);
    float a = startAngle - f * arcLen;
    lr.SetPosition(i, new Vector3(center.x + Mathf.Cos(a) * radius, center.y + Mathf.Sin(a) * radius, center.z));
   }
  }

  private void OnDestroy() {
   if (ringMat != null) UObj.Destroy(ringMat);
  }
 }
}
