using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UObj = UnityEngine.Object;

namespace BoplDraft {
 internal sealed class JavelinSpikeEntry {
  public SpikeAttack Spike;
  public FixTransform Ft;
  public DPhysicsBox Hb;
  public int OwnerId;
  public Vec2 Pos;
  public Vec2 Dir;
  public Fix Speed;
  public Fix Scale;
  public int SourcePlatGoId;
  public Fix Age;
  public bool ExceededCap;
 }

 internal sealed class TeslaArcBoltEntry {
  public Vec2 Pos;
  public Vec2 Dir;
  public Fix Speed;
  public Fix Life;
  public Fix Age;
  public int OwnerId;
  public GameObject VisualGo;
  public LineRenderer Line;
 }

 internal static class WeaponPerks_ArenaAndSpells {
  // Reflection caches
  static readonly FieldInfo EngClockF = AccessTools.Field(typeof(RocketEngine), "timeSinceEngineStarted");
  static readonly FieldInfo EngOnF = AccessTools.Field(typeof(RocketEngine), "isEngineOn");
  static readonly FieldInfo EngStopF = AccessTools.Field(typeof(RocketEngine), "inStoppingAnimation");
  static readonly FieldInfo EngGroundBodyF = AccessTools.Field(typeof(RocketEngine), "groundBody");
  static readonly FieldInfo EngSrrF = AccessTools.Field(typeof(RocketEngine), "srr");
  static readonly FieldInfo EngFtF = AccessTools.Field(typeof(RocketEngine), "fixTrans");
  static readonly FieldInfo EngHitboxF = AccessTools.Field(typeof(RocketEngine), "hitbox");
  static readonly FieldInfo PlantAnimF = AccessTools.Field(typeof(PlantObjectOnPlatform), "animator");
  static readonly FieldInfo PlantDummyF = AccessTools.Field(typeof(PlantObjectOnPlatform), "playDummyAnimation");
  static readonly FieldInfo BhClapInfoF = AccessTools.Field(typeof(BlackHoleClap), "playerInfo");
  static readonly FieldInfo BhClapBodyF = AccessTools.Field(typeof(BlackHoleClap), "body");
  static readonly FieldInfo BhClapAbilityF = AccessTools.Field(typeof(BlackHoleClap), "ability");
  static readonly FieldInfo BhTargetSizeF = AccessTools.Field(typeof(BlackHole), "targetSize");
  static readonly FieldInfo BhPrevTargetSizeF = AccessTools.Field(typeof(BlackHole), "prevTargetSize");
  static readonly FieldInfo DetPlayerBeamColorsF = AccessTools.Field(typeof(DetPhysics), "playerBeamColors");

  static readonly FieldInfo SpikeInfoF = AccessTools.Field(typeof(Spike), "playerInfo");
  static readonly FieldInfo SpikeBodyF = AccessTools.Field(typeof(Spike), "body");
  static readonly FieldInfo SpikeDustFarF = AccessTools.Field(typeof(Spike), "dustParticleFar");
  static readonly FieldInfo SpikeCurrentF = AccessTools.Field(typeof(Spike), "currentSpike");
  static readonly FieldInfo SpikeAttGroundF = AccessTools.Field(typeof(SpikeAttack), "attachedGround");
  static readonly FieldInfo SpikeFtF = AccessTools.Field(typeof(SpikeAttack), "fixTrans");
  static readonly FieldInfo SpikeHbF = AccessTools.Field(typeof(SpikeAttack), "hitbox");
  static readonly FieldInfo SpikeLocalPosBackingF = AccessTools.Field(typeof(SpikeAttack), "<LocalPlatformPosition>k__BackingField");
  static readonly FieldInfo SwScaleF = AccessTools.Field(typeof(Shockwave), "scale");
  static readonly FieldInfo SwHitsF = AccessTools.Field(typeof(Shockwave), "hits");
  static readonly FieldInfo SwHitCountF = AccessTools.Field(typeof(Shockwave), "hitCount");
  static readonly FieldInfo SwIdsHitF = AccessTools.Field(typeof(Shockwave), "gameObjectIdsHit");
  static readonly FieldInfo SwExtraIgnoreF = AccessTools.Field(typeof(Shockwave), "extraObjectsToIgnore");
  static readonly FieldInfo SwTimeAliveF = AccessTools.Field(typeof(Shockwave), "timeAlive");
  static readonly FieldInfo SwFixTransF = AccessTools.Field(typeof(Shockwave), "fixTrans");

  static readonly FieldInfo CastInfoF = AccessTools.Field(typeof(CastSpell), "playerInfo");
  static readonly FieldInfo CastTimeF = AccessTools.Field(typeof(CastSpell), "castTime");
  static readonly FieldInfo CastTimeActF = AccessTools.Field(typeof(CastSpell), "timeSinceActivation");
  static readonly FieldInfo CastHasFiredF = AccessTools.Field(typeof(CastSpell), "hasFired");
  static readonly FieldInfo CastSpellPrefabF = AccessTools.Field(typeof(CastSpell), "spell");
  static readonly FieldInfo CastBodyF = AccessTools.Field(typeof(CastSpell), "body");
  static readonly FieldInfo CastPhyF = AccessTools.Field(typeof(CastSpell), "physics");
  static readonly FieldInfo CastPlayerF = AccessTools.Field(typeof(CastSpell), "player");
  static readonly FieldInfo CastPosEntryF = AccessTools.Field(typeof(CastSpell), "positionOnEntry");
  static readonly FieldInfo CastIsCastingF = AccessTools.Field(typeof(CastSpell), "isCastingSpell");

  static readonly FieldInfo TsDurF = AccessTools.Field(typeof(TimeStop), "duration");
  static readonly FieldInfo TsCasterF = AccessTools.Field(typeof(TimeStop), "casterId");

  static readonly FieldInfo PlatInfoF = AccessTools.Field(typeof(PlatformTransform), "playerInfo");
  static readonly FieldInfo PlatBufF = AccessTools.Field(typeof(PlatformTransform), "srrBuffer");
  static readonly FieldInfo PlatSrrF = AccessTools.Field(typeof(PlatformTransform), "StickyRect");
  static readonly FieldInfo PlatStateF = AccessTools.Field(typeof(PlatformTransform), "state");
  static readonly FieldInfo PlatAnimF = AccessTools.Field(typeof(PlatformTransform), "spriteAnim");
  static readonly FieldInfo PlatTimePassedF = AccessTools.Field(typeof(PlatformTransform), "timePassed");
  static readonly FieldInfo PlatTimeExitF = AccessTools.Field(typeof(PlatformTransform), "TimeInExit");
  static readonly FieldInfo PlatCursorTransF = AccessTools.Field(typeof(PlatformTransform), "cursorTransform");
  static readonly FieldInfo PlatPlayerF = AccessTools.Field(typeof(PlatformTransform), "player");
  static readonly FieldInfo PlatCursorSensF = AccessTools.Field(typeof(PlatformTransform), "cursorSensitivity");

  static readonly FieldInfo RevIndF = AccessTools.Field(typeof(Revive), "reviveIndicator");
  static readonly FieldInfo RevPartSpeedF = AccessTools.Field(typeof(ReviveParticle), "speed");
  static readonly FieldInfo RevPartArrivedF = AccessTools.Field(typeof(ReviveParticle), "hasArrived");
  static readonly FieldInfo RevPartSlimeF = AccessTools.Field(typeof(ReviveParticle), "slimeContToRevive");


  static readonly FieldInfo MetInfoF = AccessTools.Field(typeof(MeteorSmash), "playerInfo");
  static readonly FieldInfo MetPlayerF = AccessTools.Field(typeof(MeteorSmash), "player");
  static readonly FieldInfo MetBodyF = AccessTools.Field(typeof(MeteorSmash), "body");
  static readonly FieldInfo MetPhyF = AccessTools.Field(typeof(MeteorSmash), "physics");
  static readonly FieldInfo MetAbilityF = AccessTools.Field(typeof(MeteorSmash), "ability");
  static readonly FieldInfo MetStateF = AccessTools.Field(typeof(MeteorSmash), "state");
  static readonly FieldInfo MetAnimatorF = AccessTools.Field(typeof(MeteorSmash), "animator");
  static readonly FieldInfo MetDashUpdF = AccessTools.Field(typeof(MeteorSmash), "updatesPassedInDash");
  static readonly FieldInfo QsSpellF = AccessTools.Field(typeof(QuickSpell), "spell");
  static readonly FieldInfo QsInfoF = AccessTools.Field(typeof(QuickSpell), "playerInfo");
  static readonly FieldInfo QsPartOnCastF = AccessTools.Field(typeof(QuickSpell), "ParticleOnCast");
  static readonly FieldInfo MetSpriteF = AccessTools.Field(typeof(MeteorSmash), "spriteRen");
  static readonly FieldInfo MetHitsF = AccessTools.Field(typeof(MeteorSmash), "raycastHits");
  static readonly FieldInfo MetFtF = AccessTools.Field(typeof(MeteorSmash), "fixTrans");
  static readonly FieldInfo MetHbF = AccessTools.Field(typeof(MeteorSmash), "hitbox");
  static readonly FieldInfo MetSmokeF = AccessTools.Field(typeof(MeteorSmash), "smokeParticle");
  static readonly FieldInfo MetHasEnteredF = AccessTools.Field(typeof(MeteorSmash), "hasEnteredAbility");
  static readonly FieldInfo MetTimePassedF = AccessTools.Field(typeof(MeteorSmash), "timePassed");
  static readonly FieldInfo MetHitGroundF = AccessTools.Field(typeof(MeteorSmash), "hitGround");
  static readonly FieldInfo MetHitLocalF = AccessTools.Field(typeof(MeteorSmash), "HitGroundLocalPosition");
  static readonly MethodInfo MetExitGroundedM = AccessTools.Method(typeof(MeteorSmash), "ExitAbilityGrounded");
  static readonly MethodInfo MetExitNoGroundM = AccessTools.Method(typeof(MeteorSmash), "ExitAbilityNoGround");

  static readonly FieldInfo PushInfoF = AccessTools.Field(typeof(ControlPlatform), "playerInfo");
  static readonly FieldInfo PushPhyF = AccessTools.Field(typeof(ControlPlatform), "physics");
  static readonly FieldInfo PushBodyF = AccessTools.Field(typeof(ControlPlatform), "body");
  static readonly FieldInfo PushPlayerF = AccessTools.Field(typeof(ControlPlatform), "player");
  static readonly FieldInfo PlatPrefabF = AccessTools.Field(typeof(PlatformTransform), "platformPrefab");
  static readonly MethodInfo PushExitM = AccessTools.Method(typeof(ControlPlatform), "ExitAbility", new Type[0]);

  static readonly FieldInfo TeslaBufF = AccessTools.Field(typeof(PlaceSparkNode), "plantBuffer");
  static readonly FieldInfo NodeSrrF = AccessTools.Field(typeof(SimpleSparkNode), "attachedGround");
  static readonly FieldInfo NodeFtF = AccessTools.Field(typeof(SimpleSparkNode), "fixTrans");
  static readonly FieldInfo NodeHbF = AccessTools.Field(typeof(SimpleSparkNode), "hitbox");
  static readonly FieldInfo NodeHitBoxOffYF = AccessTools.Field(typeof(SimpleSparkNode), "_hitBoxOffsetY");
  static readonly FieldInfo NodeLineLenF = AccessTools.Field(typeof(SimpleSparkNode), "lightningLineLength");
  static readonly FieldInfo NodeLineBoxF = AccessTools.Field(typeof(SimpleSparkNode), "lightningLine");

  static readonly FieldInfo MagInfoF = AccessTools.Field(typeof(MagnetGun), "playerInfo");
  static readonly FieldInfo MagBodyF = AccessTools.Field(typeof(MagnetGun), "body");
  static readonly FieldInfo MagPhyF = AccessTools.Field(typeof(MagnetGun), "physics");
  static readonly FieldInfo MagPlayerF = AccessTools.Field(typeof(MagnetGun), "player");
  static readonly FieldInfo MagInputF = AccessTools.Field(typeof(MagnetGun), "inputVector");
  static readonly FieldInfo MagHeldItemF = AccessTools.Field(typeof(MagnetGun), "heldItem");

  static readonly Dictionary<int, Fix> BaseCastTime = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BasePlatSpd = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BasePlatArea = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BasePlatMaxSz = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BasePlatMaxTime = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BasePlatExitTime = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMetForce = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMetGForce = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMetMinHold = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMetDrop = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BasePushForce = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagPickup = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagPullW = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagPullStr = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagPlayerPull = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagProjPull = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagWallPull = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagFire = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagFireMines = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagFireRag = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagFireBH = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagFireRock = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagFireMis = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseMagFireBoul = new Dictionary<int, Fix>();

  static readonly HashSet<int> AppliedReviveParticles = new HashSet<int>();
  static readonly HashSet<int> ProcessedReviveArrivals = new HashSet<int>();
  static readonly HashSet<int> AppliedBlackHoles = new HashSet<int>();
  static readonly HashSet<int> AppliedGusts = new HashSet<int>();
  static readonly HashSet<int> TriggeredPartingShots = new HashSet<int>();
  static readonly Dictionary<int, List<SpikeAttack>> PlayerSpikeLists = new Dictionary<int, List<SpikeAttack>>();
  static readonly Dictionary<int, List<StretchableLightning>> SelfLoopBeams = new Dictionary<int, List<StretchableLightning>>();
  static readonly Dictionary<int, Fix> EngineTorpedoRot = new Dictionary<int, Fix>();
  static readonly List<JavelinSpikeEntry> FlyingJavelins = new List<JavelinSpikeEntry>();
  static readonly HashSet<int> JavelinDetachedIds = new HashSet<int>();
  static readonly HashSet<int> JavelinLandedIds = new HashSet<int>();
  static readonly Dictionary<int, int> PlatHeldKey = new Dictionary<int, int>();
  static readonly Dictionary<int, int> PlatChosenSide = new Dictionary<int, int>();
  static readonly HashSet<int> WorldEaterCountedIds = new HashSet<int>();
  static readonly Dictionary<int, Fix> PushHoldTimeByCp = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> PushLockedRotByCp = new Dictionary<int, Fix>();
  static readonly Dictionary<int, StickyRoundedRectangle> PushSaucerByCp = new Dictionary<int, StickyRoundedRectangle>();
  static readonly Dictionary<int, int> PushMagLockRRByCp = new Dictionary<int, int>();
  static readonly Dictionary<int, int> PushSteamrollerRRByCp = new Dictionary<int, int>();
  static readonly Dictionary<int, int> SteamrollerActivePlats = new Dictionary<int, int>();
  static readonly Dictionary<int, Color> SteamrollerOrigColor = new Dictionary<int, Color>();
  static readonly Dictionary<int, Fix> TeslaTurretCooldowns = new Dictionary<int, Fix>();
  static readonly List<TeslaArcBoltEntry> ActiveArcBolts = new List<TeslaArcBoltEntry>();
  static readonly Dictionary<int, SimpleSparkNode[]> ExtraBeamEndpoints = new Dictionary<int, SimpleSparkNode[]>();
  static readonly Dictionary<int, Fix> MagnetPrinterTimers = new Dictionary<int, Fix>();
  static Material arcBoltMat;

  public static void ResetCaches() {
   BaseCastTime.Clear(); BasePlatSpd.Clear(); BasePlatArea.Clear(); BasePlatMaxSz.Clear(); BasePlatMaxTime.Clear(); BasePlatExitTime.Clear();
   BaseMetForce.Clear(); BaseMetGForce.Clear(); BaseMetMinHold.Clear(); BaseMetDrop.Clear(); BasePushForce.Clear();
   BaseMagPickup.Clear(); BaseMagPullW.Clear(); BaseMagPullStr.Clear(); BaseMagPlayerPull.Clear();
   BaseMagProjPull.Clear(); BaseMagWallPull.Clear(); BaseMagFire.Clear(); BaseMagFireMines.Clear();
   BaseMagFireRag.Clear(); BaseMagFireBH.Clear(); BaseMagFireRock.Clear(); BaseMagFireMis.Clear(); BaseMagFireBoul.Clear();
   AppliedReviveParticles.Clear(); ProcessedReviveArrivals.Clear(); AppliedBlackHoles.Clear();
   AppliedGusts.Clear(); TriggeredPartingShots.Clear(); PlayerSpikeLists.Clear(); SelfLoopBeams.Clear();
   EngineTorpedoRot.Clear(); FlyingJavelins.Clear(); JavelinDetachedIds.Clear(); JavelinLandedIds.Clear();
   PlatHeldKey.Clear(); PlatChosenSide.Clear(); WorldEaterCountedIds.Clear();
   PushHoldTimeByCp.Clear(); PushLockedRotByCp.Clear(); PushSaucerByCp.Clear();
   PushMagLockRRByCp.Clear(); PushSteamrollerRRByCp.Clear(); SteamrollerActivePlats.Clear(); SteamrollerOrigColor.Clear();
   TeslaTurretCooldowns.Clear(); ExtraBeamEndpoints.Clear(); MagnetPrinterTimers.Clear();
   for (int i = 0; i < ActiveArcBolts.Count; i++) {
    if (ActiveArcBolts[i].VisualGo != null) UObj.Destroy(ActiveArcBolts[i].VisualGo);
   }
   ActiveArcBolts.Clear();
  }

  public static void InstallPatches(Harmony h) {
   // Engine
   h.Patch(AccessTools.Method(typeof(PlaceRocketEngine), "Place"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "EnginePlacePostfix"));
   h.Patch(AccessTools.Method(typeof(RocketEngine), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "EngineUpdatePrefix"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "EngineUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(RocketEngine), "TurnOff"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "EngineTurnOffPrefix"), null);
   h.Patch(AccessTools.Method(typeof(PlantObjectOnPlatform), "OnEnterAbility"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PlantEnterPrefix"), null);
   h.Patch(AccessTools.Method(typeof(PlantObjectOnPlatform), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PlantUpdatePrefix"), null);

   // Gust
   h.Patch(AccessTools.Method(typeof(Shockwave), "SetPlayerId"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "GustOwnedPostfix"));
   h.Patch(AccessTools.Method(typeof(Shockwave), "ActivateShockWave"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "GustActivatePrefix"), null);
   h.Patch(AccessTools.Method(typeof(Shockwave), "UpdateHitObjects"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "GustUpdateHitObjectsPrefix"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "GustUpdateHitObjectsPostfix"));
   h.Patch(AccessTools.Method(typeof(QuickSpell), "Cast"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "QuickSpellCastPostfix"));

   // Spike
   h.Patch(AccessTools.Method(typeof(Spike), "CastSpike"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "SpikeCastPrefix"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "SpikeCastPostfix"));
   h.Patch(AccessTools.Method(typeof(SpikeAttack), "OnCollide"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "SpikeAttackCollidePostfix"));
   h.Patch(AccessTools.Method(typeof(Updater), "DestroyFix", new Type[] { typeof(GameObject) }), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "DestroyFixGoPrefix"), null);
   h.Patch(AccessTools.Method(typeof(Updater), "DestroyFix", new Type[] { typeof(MonoBehaviour) }), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "DestroyFixMbPrefix"), null);

   // CastSpell (Time Stop & Black Hole)
   h.Patch(AccessTools.Method(typeof(CastSpell), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "CastSpellEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(CastSpell), "UpdateSim"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "CastSpellUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(CastSpell), "ExitAbility", new Type[0]), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "CastSpellExitPrefix"), null);
   h.Patch(AccessTools.Method(typeof(CastSpell), "ExitAbility", new Type[] { typeof(AbilityExitInfo) }), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "CastSpellExitPrefix"), null);
   h.Patch(AccessTools.Method(typeof(CastSpell), "Cast"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "CastSpellCastPostfix"));
   h.Patch(AccessTools.Method(typeof(TimeStop), "SetPlayerId"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "TimeStopOwnedPostfix"));
   h.Patch(AccessTools.Method(typeof(TimeStop), "End"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "TimeStopEndPrefix"), null);

   // Platform
   h.Patch(AccessTools.Method(typeof(PlatformTransform), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PlatEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(PlatformTransform), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PlatUpdatePrefix"), null);
   h.Patch(AccessTools.Method(typeof(PlatformTransform), "CreatePlatform"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PlatCreatePostfix"));
   h.Patch(AccessTools.Method(typeof(PlatformTransform), "ExitAbility", new Type[] { typeof(AbilityExitInfo) }), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PlatExitPrefix"), null);
   h.Patch(AccessTools.Method(typeof(ResizablePlatform), "RemovePlatform"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PlatRemovePrefix"), null);

   // Revival
   h.Patch(AccessTools.Method(typeof(Revive), "SetReviveFlag"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "ReviveSetFlagPrefix"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "ReviveSetFlagPostfix"));
   h.Patch(AccessTools.Method(typeof(ReviveParticle), "InitRevive"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "ReviveInitPostfix"));
   h.Patch(AccessTools.Method(typeof(ReviveParticle), "UpdateSim"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "ReviveUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(PlayerCollision), "killPlayer"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "KillPlayerMartyrPrefix"), null);

   // Black Hole
   h.Patch(AccessTools.Method(typeof(BlackHoleClap), "FireCommon"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "BlackHoleClapFirePrefix"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "BlackHoleClapFirePostfix"));
   h.Patch(AccessTools.Method(typeof(BlackHole), "set_OwnerId"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "BhOwnedPostfix"));
   h.Patch(AccessTools.Method(typeof(BlackHole), "OnCollide"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "BhCollidePrefix"), null);
   h.Patch(AccessTools.Method(typeof(BlackHole), "GravityForce"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "BhGravityForcePostfix"));

   // Meteor
   h.Patch(AccessTools.Method(typeof(MeteorSmash), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "MeteorEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(MeteorSmash), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "MeteorUpdatePrefix"), null);
   h.Patch(AccessTools.Method(typeof(MeteorSmash), "Dash"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "MeteorDashPrefix"), null);
   h.Patch(AccessTools.Method(typeof(MeteorSmash), "ExitAbilityGrounded"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "MeteorLandPrefix"), null);

   // Push
   h.Patch(AccessTools.Method(typeof(ControlPlatform), "OnEnterAbility"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PushEnterPrefix"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PushEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(ControlPlatform), "UpdateSim"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PushUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(ControlPlatform), "ExitAbility", new Type[] { typeof(AbilityExitInfo) }), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "PushExitPrefix"), null);

   // Tesla Coil
   h.Patch(AccessTools.Method(typeof(PlaceSparkNode), "Place"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "TeslaPlacePrefix"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "TeslaPlacePostfix"));
   h.Patch(AccessTools.Method(typeof(PlayerCollision), "KillPlayerOnCollision"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "TeslaSelfImmunePrefix"), null);

   // Magnet Gun
   h.Patch(AccessTools.Method(typeof(MagnetGun), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "MagnetEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(MagnetGun), "UpdateSim"), null, new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "MagnetUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(MagnetGun), "Fire"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "MagnetFirePrefix"), new HarmonyMethod(typeof(WeaponPerks_ArenaAndSpells), "MagnetFirePostfix"));
  }

  public static void ApplyStatic(GameObject go, int pid, string wep) {
   if (wep == "Time Stop") {
    var cs = go.GetComponent<CastSpell>();
    if (cs != null && CastTimeF != null) {
     int id = cs.GetInstanceID();
     if (!BaseCastTime.ContainsKey(id)) BaseCastTime[id] = (Fix)CastTimeF.GetValue(cs);
     Fix chMul = PerkRuntime.IncreaseFix(pid, "time_channel");
     if (chMul > Fix.Zero) CastTimeF.SetValue(cs, BaseCastTime[id] / chMul);
    }
   } else if (wep == "Platform") {
    var pt = go.GetComponent<PlatformTransform>();
    if (pt != null) {
     int id = pt.GetInstanceID();
     if (!BasePlatSpd.ContainsKey(id)) {
      BasePlatSpd[id] = pt.SizeChangeSpeed;
      BasePlatArea[id] = pt.maxArea;
      BasePlatMaxSz[id] = pt.MaxSize;
      BasePlatMaxTime[id] = pt.maxSizeTime;
      BasePlatExitTime[id] = PlatTimeExitF != null ? (Fix)PlatTimeExitF.GetValue(pt) : (Fix)0.25;
     }
     Fix buildSpd = PerkRuntime.IncreaseFix(pid, "plat_resize_speed");
     pt.SizeChangeSpeed = BasePlatSpd[id] * buildSpd;
     if (PlatTimeExitF != null && buildSpd > Fix.Zero) {
      PlatTimeExitF.SetValue(pt, Fix.Max((Fix)0.04, BasePlatExitTime[id] / buildSpd));
     }
     pt.maxSizeTime = BasePlatMaxTime[id] * PerkRuntime.IncreaseFix(pid, "plat_duration");
     Fix maxSzMul = PerkRuntime.IncreaseFix(pid, "plat_max_size");
     pt.maxArea = BasePlatArea[id] * maxSzMul;
     pt.MaxSize = BasePlatMaxSz[id] * maxSzMul;
     int extra = (int)Math.Round(PerkRuntime.Val(pid, "plat_cap"));
     int cap = 1 + extra;
     var buf = PlatBufF != null ? PlatBufF.GetValue(pt) as ResizablePlatform[] : null;
     if (buf != null && buf.Length != cap) {
      var next = new ResizablePlatform[cap];
      Array.Copy(buf, next, Math.Min(buf.Length, cap));
      PlatBufF.SetValue(pt, next);
     }
    }
   } else if (wep == "Meteor") {
    var ms = go.GetComponent<MeteorSmash>();
    if (ms != null) {
     int id = ms.GetInstanceID();
     if (!BaseMetForce.ContainsKey(id)) {
      BaseMetForce[id] = ms.playerPushForce;
      BaseMetGForce[id] = ms.groundForce;
      BaseMetMinHold[id] = ms.minHoldTime;
      BaseMetDrop[id] = ms.timeBeforeDrop;
     }
     ms.playerPushForce = BaseMetForce[id] * PerkRuntime.IncreaseFix(pid, "meteor_knockback");
     ms.groundForce = BaseMetGForce[id] * PerkRuntime.IncreaseFix(pid, "meteor_crush");
     // Keep minHoldTime & timeBeforeDrop at base values; MeteorUpdatePrefix accelerates startup animations & timePassed by chMul so full knockback is preserved!
     ms.minHoldTime = BaseMetMinHold[id];
     ms.timeBeforeDrop = BaseMetDrop[id];
    }
   } else if (wep == "Engine") {
    var ab = go.GetComponent<AbilityMonoBehaviour>();
    if (ab != null) {
     // Detachable Jet Unique: allow casting Engine while mid-air so ability icon is never greyed out!
     ab.OnlyCastableOnGround = !PerkRuntime.Has(pid, "engine_jetpack");
    }
   } else if (wep == "Push") {
    var cp = go.GetComponent<ControlPlatform>();
    if (cp != null) {
     int id = cp.GetInstanceID();
     if (!BasePushForce.ContainsKey(id)) BasePushForce[id] = cp.platformForce;
     cp.platformForce = BasePushForce[id] * PerkRuntime.IncreaseFix(pid, "push_force");
    }
    var ab = go.GetComponent<AbilityMonoBehaviour>();
    if (ab != null) {
     // Pocket Saucer Unique: allow casting Push mid-air so ability icon is never greyed out!
     ab.OnlyCastableOnGround = !PerkRuntime.Has(pid, "push_saucer");
    }
   } else if (wep == "Roll") {
    var ab = go.GetComponent<AbilityMonoBehaviour>();
    if (ab != null) {
     // Hover Roll Rare: allow starting Roll in mid-air to hover while channeling!
     ab.OnlyCastableOnGround = !PerkRuntime.Has(pid, "roll_hover");
    }
   } else if (wep == "Magnet Gun") {
    var mg = go.GetComponent<MagnetGun>();
    if (mg != null) {
     int id = mg.GetInstanceID();
     if (!BaseMagPickup.ContainsKey(id)) {
      BaseMagPickup[id] = mg.pickupRadius; BaseMagPullW[id] = mg.pullWidth;
      BaseMagPullStr[id] = mg.pullStr; BaseMagPlayerPull[id] = mg.playerPullStr;
      BaseMagProjPull[id] = mg.projectilePullStr; BaseMagWallPull[id] = mg.wallPullStr;
      BaseMagFire[id] = mg.FireForce; BaseMagFireMines[id] = mg.FireForceMines;
      BaseMagFireRag[id] = mg.FireRagdollForce; BaseMagFireBH[id] = mg.FireBlackHoleForce;
      BaseMagFireRock[id] = mg.FireRockForce; BaseMagFireMis[id] = mg.FireMissileForce;
      BaseMagFireBoul[id] = mg.FireBoulderForce;
     }
     Fix rng = PerkRuntime.IncreaseFix(pid, "magnet_range");
     Fix pull = PerkRuntime.IncreaseFix(pid, "magnet_pull");
     Fix thr = PerkRuntime.IncreaseFix(pid, "magnet_throw");
     Fix rip = PerkRuntime.Has(pid, "magnet_ripper") ? (Fix)2L : Fix.One;
     mg.pickupRadius = BaseMagPickup[id] * rng;
     mg.pullWidth = BaseMagPullW[id] * rng;
     mg.pullStr = BaseMagPullStr[id] * pull;
     mg.playerPullStr = BaseMagPlayerPull[id] * pull;
     mg.projectilePullStr = BaseMagProjPull[id] * pull;
     mg.wallPullStr = BaseMagWallPull[id] * pull * rip;
     mg.FireForce = BaseMagFire[id] * thr;
     mg.FireForceMines = BaseMagFireMines[id] * thr;
     mg.FireRagdollForce = BaseMagFireRag[id] * thr;
     mg.FireBlackHoleForce = BaseMagFireBH[id] * thr;
     mg.FireRockForce = BaseMagFireRock[id] * thr;
     mg.FireMissileForce = BaseMagFireMis[id] * thr;
     mg.FireBoulderForce = BaseMagFireBoul[id] * thr * rip;
    }
   }
  }

  // ==================== ENGINE (9 PERKS) ====================
  // Detachable Jet Unique: pressing Engine while mid-air attaches mini engine to own back for half duration!
  public static bool PlantEnterPrefix(PlantObjectOnPlatform __instance) {
   if (!Plugin.Active || __instance == null) return true;
   var pre = __instance.GetComponent<PlaceRocketEngine>();
   if (pre == null) return true;
   PerkRuntime.EngineDeployAccum[__instance.GetInstanceID()] = Fix.Zero;
   var ab = __instance.GetComponent<Ability>();
   if (ab == null) return true;
   var info = ab.GetPlayerInfo();
   int pid = info.playerId;
   if (pid <= 0) return true;
   if (!info.isGrounded && PerkRuntime.Has(pid, "engine_jetpack")) {
    var sc = info.slimeController;
    if (sc != null) {
     Fix dur = (Fix)2.2 * PerkRuntime.IncreaseFix(pid, "engine_duration") * (Fix)0.5;
     Fix force = (Fix)42L * PerkRuntime.IncreaseFix(pid, "engine_force");
     if (PerkRuntime.Has(pid, "engine_burst")) {
      dur = Fix.Max((Fix)0.08, dur * (Fix)0.1);
      force = force * (Fix)10L;
     }
     PerkRuntime.Jetpacks.Add(new JetpackEntry {
      Slime = sc, OwnerId = pid, TimeLeft = dur, Force = force, ExplodeOnEnd = PerkRuntime.Has(pid, "engine_explode")
     });
     AudioManager.Get().Play("plantObjectOnPlatform");
     var exit = new AbilityExitInfo {
      position = info.position, isGrounded = false, isFacingRight = info.isFacingRight,
      selfImposedVelocity = info.selfImposedVelocity, externalVelocity = info.externalVelocity,
      radius = info.radius, lastSprite = info.EntrySprite
     };
     ab.ExitAbility(exit);
     return false;
    }
   }
   return true;
  }

  // Rapid Mount Common (+30%/tier deploy time): deterministically accelerate Engine placement animation!
  public static void PlantUpdatePrefix(PlantObjectOnPlatform __instance) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   if (__instance.GetComponent<PlaceRocketEngine>() == null) return;
   var ab = __instance.GetComponent<Ability>();
   if (ab == null) return;
   int pid = ab.GetPlayerInfo().playerId;
   if (pid <= 0 || GameTime.IsTimeStoppedFor(pid)) return;
   Fix deployMul = PerkRuntime.IncreaseFix(pid, "engine_deploy");
   if (deployMul <= Fix.One || PlantAnimF == null) return;
   var anim = PlantAnimF.GetValue(__instance) as SpriteAnimator;
   if (anim == null) return;
   int id = __instance.GetInstanceID();
   Fix acc;
   PerkRuntime.EngineDeployAccum.TryGetValue(id, out acc);
   acc += (deployMul - Fix.One);
   int guard = 0;
   while (acc >= Fix.One && guard < 12) {
    acc -= Fix.One;
    guard++;
    anim.UpdateAnimations();
    if (!__instance.gameObject.activeInHierarchy) { acc = Fix.Zero; break; }
   }
   PerkRuntime.EngineDeployAccum[id] = acc;
  }

  public static void EnginePlacePostfix(GameObject __result, int __0, StickyRoundedRectangle __1) {
   if (!Plugin.Active || __result == null || __0 <= 0) return;
   var re = __result.GetComponent<RocketEngine>();
   if (re == null) return;
   int chain = (int)Math.Round(PerkRuntime.Val(__0, "engine_chain"));
   if (chain > 0) {
    int rid = re.GetInstanceID();
    PerkRuntime.EngineChainRemaining[rid] = chain;
    var vis = new HashSet<int>();
    if (__1 != null) vis.Add(__1.GetInstanceID());
    PerkRuntime.EngineVisitedPlatforms[rid] = vis;
   }
  }

  public static void EngineUpdatePrefix(RocketEngine __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed || GameTime.IsTimeStopped()) return;
   if (!(bool)EngOnF.GetValue(__instance) || (bool)EngStopF.GetValue(__instance)) return;
   int pid = __instance.ownerId;
   if (pid <= 0) return;
   Fix dt = GameTime.FixedDeltaTime(Constants.ENVIRONMENTAL_PLAYER_ID, __0);

   // Extra Fuel Common (+20%/tier duration) * Hydrogen Fuel Unique (10% duration = 10x faster burn!)
   Fix durMul = PerkRuntime.IncreaseFix(pid, "engine_duration");
   if (PerkRuntime.Has(pid, "engine_burst")) {
    durMul = durMul * (Fix)0.1;
   }
   if (durMul != Fix.One && durMul > (Fix)0.001) {
    Fix old = (Fix)EngClockF.GetValue(__instance);
    EngClockF.SetValue(__instance, old + dt / durMul - dt);
   }

   // Chain Ignition Rare: if platform carrying Engine touches another platform, transfer a burning Engine!
   int rid = __instance.GetInstanceID();
   int chainLeft;
   if (PerkRuntime.EngineChainRemaining.TryGetValue(rid, out chainLeft) && chainLeft > 0) {
    var srr = EngSrrF.GetValue(__instance) as StickyRoundedRectangle;
    if (srr != null && !srr.IsDestroyed && srr.rr != null) {
     PhysicsParent[] hits = new PhysicsParent[8];
     int n = DetPhysics.Get().circleCastRoundedRect(srr.rr.position, srr.rr.radius + (Fix)3.5, ref hits);
     HashSet<int> visited;
     PerkRuntime.EngineVisitedPlatforms.TryGetValue(rid, out visited);
     if (visited == null) { visited = new HashSet<int>(); PerkRuntime.EngineVisitedPlatforms[rid] = visited; }
     for (int i = 0; i < n; i++) {
      if (hits[i].fixTrans == null) continue;
      var other = hits[i].fixTrans.GetComponent<StickyRoundedRectangle>();
      if (other == null || other.IsDestroyed || other == srr) continue;
      if (!visited.Add(other.GetInstanceID())) continue;
      if (PerkRuntime.RocketEnginePrefab != null) {
       Vec2 spawnPos = other.PositionFromLocalPlayerPos(Updater.RandomFix(Fix.Zero, Fix.One), Fix.Zero);
       var go = FixTransform.InstantiateFixed(PerkRuntime.RocketEnginePrefab, spawnPos);
       var newRe = go.GetComponent<RocketEngine>();
       if (newRe != null) {
        newRe.RocketEngineInit(other, (Fix)0.3, spawnPos, Fix.One, pid, true);
        PerkRuntime.EngineChainRemaining[newRe.GetInstanceID()] = chainLeft - 1;
        PerkRuntime.EngineVisitedPlatforms[newRe.GetInstanceID()] = new HashSet<int>(visited);
       }
      }
      PerkRuntime.EngineChainRemaining[rid] = chainLeft - 1;
      break;
     }
    }
   }
  }

  // Runs right after vanilla RocketEngine.UpdateSim so we redirect vanilla's exact ForceAnim force vector cleanly!
  public static void EngineUpdatePostfix(RocketEngine __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed || GameTime.IsTimeStopped()) return;
   if (!(bool)EngOnF.GetValue(__instance) || (bool)EngStopF.GetValue(__instance)) return;
   int pid = __instance.ownerId;
   if (pid <= 0) return;
   var gb = EngGroundBodyF.GetValue(__instance) as BoplBody;
   var srr = EngSrrF.GetValue(__instance) as StickyRoundedRectangle;
   var ft = EngFtF.GetValue(__instance) as FixTransform;
   var hb = EngHitboxF.GetValue(__instance) as DPhysicsBox;
   if (gb == null || gb.IsDestroyed || srr == null || srr.IsDestroyed || hb == null) return;

   Fix dt = GameTime.FixedDeltaTime(Constants.ENVIRONMENTAL_PLAYER_ID, __0);
   Fix t = (Fix)EngClockF.GetValue(__instance);
   Vec2 pos = srr.PositionFromLocalPlayerPos(__instance.LocalPlatformPosition, Fix.Zero);
   Vec2 vanillaDir = -srr.currentNormal(pos);
   Fix baseMag = __instance.ForceAnim.Evaluate(t) * hb.Scale;
   Vec2 thrustDir = vanillaDir;

   // Steering Thruster Rare: smoothly rotate engine thrust direction toward player cursor!
   int steerLvl = PerkRuntime.Level(pid, "engine_steer");
   if (steerLvl > 0) {
    int rid = __instance.GetInstanceID();
    Vec2 curDir;
    if (!PerkRuntime.EngineSteerDir.TryGetValue(rid, out curDir) || curDir == Vec2.zero) curDir = vanillaDir;
    var p = PlayerHandler.Get().GetPlayer(pid);
    if (p != null) {
     Vec2 aim = Vec2.NormalizedSafe(p.AimVector());
     if (aim != Vec2.zero) {
      Fix turnSpd = steerLvl == 1 ? (Fix)2.5 : (steerLvl == 2 ? (Fix)5.0 : (Fix)8.5);
      curDir = Vec2.ApproachNormalizedVector(curDir, aim, turnSpd * dt);
      if (curDir == Vec2.zero) curDir = vanillaDir;
     }
    }
    PerkRuntime.EngineSteerDir[rid] = curDir;
    thrustDir = curDir;
    // Replace vanilla's unsteered thrust vector with our steered vector at exact engine position!
    gb.AddForceAtPosition((thrustDir - vanillaDir) * baseMag, pos);
    if (ft != null) ft.up = -thrustDir;
   }

   // Overdrive Common (+25%/tier push force) * Hydrogen Fuel Unique (10x force during 10% burst!)
   Fix forceMul = PerkRuntime.IncreaseFix(pid, "engine_force");
   if (PerkRuntime.Has(pid, "engine_burst")) {
    forceMul = forceMul * (Fix)10L;
   }
   if (forceMul > Fix.One) {
    gb.AddForceAtPosition(thrustDir * baseMag * (forceMul - Fix.One), pos);
   }

   // Torpedo Unique: attached terrain cannot rotate for the duration of the Engine so it flies straight!
   if (PerkRuntime.Has(pid, "engine_torpedo")) {
    int rid = __instance.GetInstanceID();
    Fix lockedRot;
    if (!EngineTorpedoRot.TryGetValue(rid, out lockedRot)) {
     lockedRot = gb.rotation;
     EngineTorpedoRot[rid] = lockedRot;
    }
    gb.angularVelocity = Fix.Zero;
    gb.rotation = lockedRot;
    if (srr.rr != null && srr.rr.initHasBeenCalled) {
     int rrIdx = DetPhysics.Get().roundedRects.ColliderIndex(srr.rr.pp.instanceId);
     if (rrIdx >= 0) DetPhysics.Get().roundedRects.physicsBodies[rrIdx].angularVelocity = Fix.Zero;
    }
   }
  }

  // Meltdown Unique: explodes when engine duration ends!
  public static void EngineTurnOffPrefix(RocketEngine __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   if (!PerkRuntime.EngineExploded.Add(__instance.GetInstanceID())) return;
   int pid = __instance.ownerId;
   if (pid > 0 && PerkRuntime.Has(pid, "engine_explode")) {
    var ft = EngFtF.GetValue(__instance) as FixTransform;
    Vec2 pos = ft != null ? ft.position : Vec2.zero;
    PerkRuntime.SpawnExplosion(pos, (Fix)1.35, pid, true);
   }
  }

  // ==================== GUST (8 PERKS) ====================
  public static void GustOwnedPostfix(Shockwave __instance, int __0) {
   if (!Plugin.Active || __instance == null || !__instance.isGustAbility || __0 <= 0) return;
   if (!AppliedGusts.Add(__instance.GetInstanceID())) return;
   Fix cannonMul = PerkRuntime.IncreaseFix(__0, "gust_cannon");
   Fix forceMul = PerkRuntime.IncreaseFix(__0, "gust_force") * cannonMul;
   Fix rangeMul = PerkRuntime.IncreaseFix(__0, "gust_range") * cannonMul;
   __instance.defaultForce *= forceMul;
   __instance.platformForce *= forceMul;
   __instance.radius *= rangeMul;
   PerkRuntime.GustRangeMulById[__instance.GetInstanceID()] = rangeMul;
   // Ensure CircleCastAll buffer is large enough so roundedRects (terrain, checked last!) are never truncated on wide gusts!
   if (SwHitsF != null) {
    var existingHits = SwHitsF.GetValue(__instance) as PhysicsParent[];
    if (existingHits == null || existingHits.Length < 128) {
     SwHitsF.SetValue(__instance, new PhysicsParent[128]);
    }
   }

   // Capture aiming direction at cast time for Directed Gale / Vacuum Gust
   var player = PlayerHandler.Get().GetPlayer(__0);
   Vec2 aim = player != null ? Vec2.NormalizedSafe(player.AimVector()) : Vec2.right;
   if (aim == Vec2.zero && player != null) aim = Vec2.NormalizedSafe(player.InputVector());
   if (aim == Vec2.zero) aim = Vec2.right;
   PerkRuntime.GustAimDir[__instance.GetInstanceID()] = aim;

   // Dust Storm Rare: leave 3/5/7 smoke clouds after the wind!
   int clouds = (int)Math.Round(PerkRuntime.Val(__0, "gust_smoke"));
   if (clouds > 0) {
    var ft = __instance.GetComponent<FixTransform>();
    Vec2 center = ft != null ? ft.position : Vec2.zero;
    for (int i = 0; i < clouds; i++) {
     Fix ang = Fix.PiTimes2 * (Fix)i / (Fix)clouds;
     Vec2 pos = center + new Vec2(ang) * (__instance.radius * (Fix)0.55);
     PerkRuntime.SpawnSmokeCloud(pos, (Fix)0.85, __0);
    }
   }
  }

  // Scale Gust visual wind particle to match Wide Gust expanded radius!
  public static void QuickSpellCastPostfix(QuickSpell __instance) {
   if (!Plugin.Active || __instance == null || QsSpellF == null || QsInfoF == null || QsPartOnCastF == null) return;
   var spellPrefab = QsSpellF.GetValue(__instance) as GameObject;
   if (spellPrefab == null) return;
   var sw = spellPrefab.GetComponent<Shockwave>();
   if (sw == null || !sw.isGustAbility) return;
   var info = (PlayerInfo)QsInfoF.GetValue(__instance);
   if (info.playerId <= 0) return;
   Fix rangeMul = PerkRuntime.IncreaseFix(info.playerId, "gust_range");
   if (rangeMul > Fix.One) {
    var ps = QsPartOnCastF.GetValue(__instance) as ParticleSystem;
    if (ps != null) ps.transform.localScale *= (float)rangeMul;
   }
  }

  static bool IsInsideWindCannonStrip(Vec2 origin, Vec2 aim, Vec2 targetPos, Fix maxRange) {
   Vec2 rel = targetPos - origin;
   Fix along = Vec2.Dot(rel, aim);
   if (along < (Fix)(-0.8) || along > maxRange) return false;
   Vec2 perp = new Vec2(-aim.y, aim.x);
   return Fix.Abs(Vec2.Dot(rel, perp)) <= (Fix)2.6;
  }

  // Directed Gale, Vacuum Gust, Updraft (unground), & Wind Cannon (narrow strip)!
  // Mirrors vanilla Shockwave.ActivateShockWave force math exactly while replacing push direction & populating gameObjectIdsHit!
  public static bool GustActivatePrefix(Shockwave __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || !__instance.isGustAbility) return true;
   int pid = __instance.GetPlayerId();
   if (pid <= 0) return true;
   bool aimDir = PerkRuntime.Has(pid, "gust_aim_dir");
   bool pull = PerkRuntime.Has(pid, "gust_pull");
   bool cannon = PerkRuntime.Has(pid, "gust_cannon");
   bool unground = PerkRuntime.Has(pid, "gust_unground");
   if (!aimDir && !pull && !cannon && !unground) return true;

   var ft = SwFixTransF != null ? SwFixTransF.GetValue(__instance) as FixTransform : __instance.GetComponent<FixTransform>();
   var hits = SwHitsF != null ? SwHitsF.GetValue(__instance) as PhysicsParent[] : null;
   var idsHit = SwIdsHitF != null ? SwIdsHitF.GetValue(__instance) as HashSet<int> : null;
   if (ft == null || hits == null || idsHit == null) return true;
   Fix scale = SwScaleF != null ? (Fix)SwScaleF.GetValue(__instance) : Fix.One;

   Vec2 aim;
   if (!PerkRuntime.GustAimDir.TryGetValue(__instance.GetInstanceID(), out aim) || aim == Vec2.zero) {
    var player = PlayerHandler.Get().GetPlayer(pid);
    aim = player != null ? Vec2.NormalizedSafe(player.AimVector()) : Vec2.right;
    if (aim == Vec2.zero) aim = Vec2.right;
   }

   idsHit.Clear();
   Fix effRad = __instance.radius * scale;
   int hitCount = DetPhysics.Get().CircleCastAll(ft.position, effRad, __instance.collisionMask, ref hits);
   SwHitCountF.SetValue(__instance, hitCount);

   int playerLayer = LayerMask.NameToLayer("Player");
   int lethalLayer = LayerMask.NameToLayer("LethalTerrain");

   for (int i = 0; i < hitCount; i++) {
    int instanceId = hits[i].instanceId;
    if (idsHit.Contains(instanceId) || hits[i].fixTrans == null || hits[i].fixTrans.IsDestroyed || hits[i].monobehaviourCollider == null) continue;
    var go = hits[i].fixTrans.gameObject;
    // Never push the caster themselves
    var holder = go.GetComponent<IPlayerIdHolder>();
    if (holder != null && holder.GetPlayerId() == pid && (go.GetComponent<SlimeController>() != null || go.GetComponent<AbilityMonoBehaviour>() != null)) continue;

    // Wind Cannon Rare: filter to ONLY a narrow rectangular strip toward aim!
    if (cannon) {
     Vec2 checkPos = hits[i].fixTrans.position;
     var srrCheck = hits[i].fixTrans.GetComponent<StickyRoundedRectangle>();
     if (srrCheck != null && srrCheck.rr != null) {
      Fix projAlong = Fix.Clamp(Vec2.Dot(srrCheck.rr.position - ft.position, aim), Fix.Zero, effRad);
      checkPos = srrCheck.GetClosestPoint(ft.position + aim * projAlong);
     }
     if (!IsInsideWindCannonStrip(ft.position, aim, checkPos, effRad)) continue;
    }

    Vec2 radial = hits[i].fixTrans.position - ft.position;
    Fix radialMag = Fix.Max((Fix)1.5, Vec2.Magnitude(radial));
    Vec2 dir = (aimDir || cannon) ? aim : Vec2.NormalizedSafe(radial);
    if (dir == Vec2.zero) dir = aim;
    if (pull) dir = -dir;
    Vec2 forceDirScaled = dir * radialMag;

    if (go.layer == playerLayer) {
     var ab = go.GetComponent<Ability>();
     if (ab != null && !ab.isPushable) continue;
     Fix div = __instance.CallEveryFrame ? Fix.One : (Fix)7L;
     Fix scaleAvg = (scale + Fix.One) / (Fix)2L;
     Fix rangeMul;
     if (!PerkRuntime.GustRangeMulById.TryGetValue(__instance.GetInstanceID(), out rangeMul) || rangeMul < Fix.One) rangeMul = Fix.One;
     Fix invRangeSq = Fix.One / (rangeMul * rangeMul);
     Fix falloff = Fix.Max(Vec2.SqrMagnitude(radial) * invRangeSq / (Fix)10L, (Fix)3L);
     Fix strength = scaleAvg * __instance.defaultForce / (falloff * div);
     var phy = go.GetComponent<PlayerPhysics>();
     if (phy == null) {
      var pb = go.GetComponent<PlayerBody>();
      if (pb != null) pb.AddForce(forceDirScaled * strength);
      else {
       var bb = go.GetComponent<BoplBody>();
       if (bb != null) bb.AddForce(forceDirScaled * strength * (Fix)9000L);
      }
     } else {
      // Updraft Unique: detach players in range from whatever platform they stand on!
      if (unground && phy.IsGrounded()) phy.UnGround(true, false);
      if (phy.IsGrounded()) phy.AddForce(__instance.groundedPlayerForceMultiplier * forceDirScaled * strength);
      else phy.AddForce(forceDirScaled * strength);
     }
     continue;
    }
    if (go.layer == lethalLayer) {
     if (go.GetComponent<IPlatformAttachable>() == null) {
      Fix div = __instance.CallEveryFrame ? Fix.One : (Fix)7L;
      Fix scaleAvg = (scale + Fix.One) / (Fix)2L;
      Fix falloff = Fix.Max(Vec2.SqrMagnitude(radial) / (Fix)10L, (Fix)3L);
      Fix strength = scaleAvg * __instance.defaultForce / (falloff * div);
      var bb = go.GetComponent<BoplBody>();
      if (bb != null) bb.AddForce(forceDirScaled * strength * (Fix)9000L);
     }
     continue;
    }
    idsHit.Add(instanceId);
   }
   ApplyCustomGustToObjects(__instance, __0, aim, aimDir || cannon, pull);
   return false;
  }

  public static bool GustUpdateHitObjectsPrefix(Shockwave __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || !__instance.isGustAbility) return true;
   int pid = __instance.GetPlayerId();
   if (pid <= 0) return true;
   bool aimDir = PerkRuntime.Has(pid, "gust_aim_dir");
   bool pull = PerkRuntime.Has(pid, "gust_pull");
   bool cannon = PerkRuntime.Has(pid, "gust_cannon");
   Fix rangeMul;
   if (!PerkRuntime.GustRangeMulById.TryGetValue(__instance.GetInstanceID(), out rangeMul)) rangeMul = Fix.One;
   if (!aimDir && !pull && !cannon && rangeMul <= Fix.One) return true;
   Vec2 aim;
   if (!PerkRuntime.GustAimDir.TryGetValue(__instance.GetInstanceID(), out aim) || aim == Vec2.zero) aim = Vec2.right;
   ApplyCustomGustToObjects(__instance, __0, aim, aimDir || cannon, pull);
   return false;
  }

  // Lasting Dislocation Unique: pushed terrain no longer returns to its previous position!
  public static void GustUpdateHitObjectsPostfix(Shockwave __instance) {
   if (!Plugin.Active || __instance == null || !__instance.isGustAbility) return;
   int pid = __instance.GetPlayerId();
   if (pid <= 0 || !PerkRuntime.Has(pid, "gust_permanent")) return;
   RegisterPermanentGustTerrain(__instance);
  }

  static void RegisterPermanentGustTerrain(Shockwave sw) {
   var hits = SwHitsF != null ? SwHitsF.GetValue(sw) as PhysicsParent[] : null;
   var idsHit = SwIdsHitF != null ? SwIdsHitF.GetValue(sw) as HashSet<int> : null;
   if (hits == null || idsHit == null) return;
   int hitCount = (int)SwHitCountF.GetValue(sw);
   for (int i = 0; i < hitCount && i < hits.Length; i++) {
    if (hits[i].fixTrans == null || hits[i].fixTrans.IsDestroyed) continue;
    if (!idsHit.Contains(hits[i].instanceId)) continue;
    var av = hits[i].fixTrans.GetComponent<AnimateVelocity>();
    var gb = hits[i].fixTrans.GetComponent<BoplBody>();
    if (av != null && !av.IsDestroyed && gb != null && !gb.IsDestroyed) {
     av.ActAsFloatingPlatformForAFrame();
     bool prev = av.HomeIsMovable;
     av.HomeIsMovable = true;
     av.HomePosition = gb.position;
     if (!av.isInRotationMode()) av.homeRotation = gb.rotation;
     av.HomeIsMovable = prev;
     int avId = av.GetInstanceID();
     PerkRuntime.TectonicSettleAvs[avId] = av;
     PerkRuntime.TectonicSettleTimers[avId] = (Fix)4.0;
    }
   }
  }

  static void ApplyCustomGustToObjects(Shockwave sw, Fix simDeltaTime, Vec2 aim, bool aimDir, bool pull) {
   var ft = SwFixTransF != null ? SwFixTransF.GetValue(sw) as FixTransform : sw.GetComponent<FixTransform>();
   var hits = SwHitsF != null ? SwHitsF.GetValue(sw) as PhysicsParent[] : null;
   var idsHit = SwIdsHitF != null ? SwIdsHitF.GetValue(sw) as HashSet<int> : null;
   var extraIgnore = SwExtraIgnoreF != null ? SwExtraIgnoreF.GetValue(sw) as HashSet<int> : null;
   if (ft == null || hits == null || idsHit == null) return;
   Fix timeAlive = (Fix)SwTimeAliveF.GetValue(sw);
   Fix curveVal = sw.forceCurve01.Evaluate(timeAlive);
   timeAlive += simDeltaTime;
   SwTimeAliveF.SetValue(sw, timeAlive);
   if (timeAlive > sw.forceCurve01.Duration()) {
    Updater.DestroyFix(sw.gameObject);
    return;
   }
   Fix scale = SwScaleF != null ? (Fix)SwScaleF.GetValue(sw) : Fix.One;
   Fix rangeMul;
   if (!PerkRuntime.GustRangeMulById.TryGetValue(sw.GetInstanceID(), out rangeMul) || rangeMul < Fix.One) rangeMul = Fix.One;
   Fix invRangeSq = Fix.One / (rangeMul * rangeMul);
   int hitCount = (int)SwHitCountF.GetValue(sw);
   int affectorLayer = LayerMask.NameToLayer("RigidBodyAffector");

   for (int i = 0; i < hitCount; i++) {
    if (hits[i].fixTrans == null || hits[i].fixTrans.IsDestroyed || hits[i].monobehaviourCollider == null) continue;
    if (!idsHit.Contains(hits[i].instanceId)) continue;
    if (extraIgnore != null && extraIgnore.Contains(hits[i].instanceId)) continue;
    var srr = hits[i].fixTrans.GetComponent<StickyRoundedRectangle>();
    Vec2 applyPos;
    Vec2 pushDir;
    Fix forceMag;
    if (srr != null) {
     applyPos = srr.GetClosestPoint(ft.position);
     Vec2 radial = -srr.currentNormal(applyPos);
     // Scale falloff distance by 1/rangeMul so terrain across the full Wide Gust radius gets strong push (not crushed by 1/r^2)!
     Fix falloff = Fix.Max(Vec2.SqrMagnitude(ft.position - applyPos) * invRangeSq / (Fix)10L, (Fix)1.5);
     forceMag = (!srr.CompareTag("boulder")) ? (sw.platformForce / falloff) : (sw.defaultForce / falloff);
     pushDir = aimDir ? aim : radial;
    } else {
     applyPos = hits[i].fixTrans.position;
     Vec2 radial = applyPos - ft.position;
     Fix falloff = Fix.Max(Vec2.SqrMagnitude(radial) * invRangeSq / (Fix)10L, (Fix)1.5);
     forceMag = sw.defaultForce / falloff;
     pushDir = aimDir ? aim : Vec2.NormalizedSafe(radial);
    }
    if (pushDir == Vec2.zero) pushDir = aim;
    if (pull) pushDir = -pushDir;
    forceMag *= scale;
    if (hits[i].fixTrans.gameObject.layer == affectorLayer) {
     var bh = hits[i].fixTrans.GetComponent<BlackHole>();
     if (bh != null) bh.AddForce(Vec2.NormalizedSafe(pushDir) * forceMag * curveVal);
    } else {
     hits[i].monobehaviourCollider.AddForceAtPosition(Vec2.NormalizedSafe(pushDir) * forceMag * curveVal, applyPos, ForceMode2D.Impulse);
    }
   }
  }

  // ==================== SPIKE (8 PERKS) ====================
  // Spike Garden Rare & Javelin Spike Unique: prevent vanilla Spike.CastSpike() from destroying currentSpike prematurely!
  public static void SpikeCastPrefix(Spike __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)SpikeInfoF.GetValue(__instance);
   if (PerkRuntime.Val(info.playerId, "spike_cap") > 0.0 || PerkRuntime.Has(info.playerId, "spike_javelin")) {
    SpikeCurrentF.SetValue(__instance, null);
   }
  }

  static void SpawnChainSpike(int srcSid, int owner, StickyRoundedRectangle other, HashSet<int> visited, int chainLeft, Fix sc) {
   int castId;
   if (!PerkRuntime.SpikeCastIdBySpike.TryGetValue(srcSid, out castId)) castId = srcSid;

   // When Chain Spikes are created for a new cast, remove ALL previous Chain Spikes owned by this player!
   int lastChainCast;
   bool hasLastChain = PerkRuntime.LastChainCastIdByPlayer.TryGetValue(owner, out lastChainCast);
   List<SpikeAttack> chainList;
   if (!PerkRuntime.ActiveChainSpikesByPlayer.TryGetValue(owner, out chainList)) {
    chainList = new List<SpikeAttack>();
    PerkRuntime.ActiveChainSpikesByPlayer[owner] = chainList;
   }
   chainList.RemoveAll(x => x == null || x.IsDestroyed);
   if (!hasLastChain || lastChainCast != castId) {
    for (int i = 0; i < chainList.Count; i++) {
     if (chainList[i] != null && !chainList[i].IsDestroyed) {
      Updater.DestroyFix(chainList[i].gameObject);
     }
    }
    chainList.Clear();
    PerkRuntime.LastChainCastIdByPlayer[owner] = castId;
   }

   var spawned = PerkRuntime.SpawnSpikeOnPlatform(other, Updater.RandomFix(Fix.Zero, Fix.One), sc, owner, true);
   if (spawned != null) {
    int spawnedId = spawned.GetInstanceID();
    PerkRuntime.SpikeChainRemaining[spawnedId] = chainLeft - 1;
    PerkRuntime.SpikeVisitedPlatforms[spawnedId] = new HashSet<int>(visited);
    PerkRuntime.SpikeCastIdBySpike[spawnedId] = castId;
    chainList.Add(spawned);
   }
   PerkRuntime.SpikeChainRemaining[srcSid] = chainLeft - 1;
  }

  // Chain Spikes Rare: trigger directly when a SpikeAttack collides with a DIFFERENT platform!
  public static void SpikeAttackCollidePostfix(SpikeAttack __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   if (__0.layer != LayerMask.NameToLayer("wall") || __0.colliderPP.fixTrans == null) return;
   int sid = __instance.GetInstanceID();
   int chainLeft;
   if (!PerkRuntime.SpikeChainRemaining.TryGetValue(sid, out chainLeft) || chainLeft <= 0) return;
   int owner;
   if (!PerkRuntime.SpikeOwnerById.TryGetValue(sid, out owner) || owner <= 0) return;
   var srcGround = SpikeAttGroundF.GetValue(__instance) as StickyRoundedRectangle;
   var other = __0.colliderPP.fixTrans.GetComponent<StickyRoundedRectangle>();
   if (other == null || other.IsDestroyed) return;
   if (srcGround != null && (other == srcGround || other.gameObject.GetInstanceID() == srcGround.gameObject.GetInstanceID())) return;
   HashSet<int> visited;
   if (!PerkRuntime.SpikeVisitedPlatforms.TryGetValue(sid, out visited) || visited == null) {
    visited = new HashSet<int>();
    if (srcGround != null) visited.Add(srcGround.gameObject.GetInstanceID());
    PerkRuntime.SpikeVisitedPlatforms[sid] = visited;
   }
   if (!visited.Add(other.gameObject.GetInstanceID())) return;
   var ft = SpikeFtF.GetValue(__instance) as FixTransform;
   Fix sc = ft != null ? ft.Scale : Fix.One;
   SpawnChainSpike(sid, owner, other, visited, chainLeft, sc);
  }
  public static void SpikeCastPostfix(Spike __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)SpikeInfoF.GetValue(__instance);
   int pid = info.playerId;
   var sp = SpikeCurrentF.GetValue(__instance) as SpikeAttack;
   if (sp == null || sp.IsDestroyed) return;
   int sid = sp.GetInstanceID();
   int castId = ++PerkRuntime.NextSpikeCastId;
   PerkRuntime.SpikeOwnerById[sid] = pid;
   PerkRuntime.SpikeAgeById[sid] = Fix.Zero;
   PerkRuntime.SpikeCastIdBySpike[sid] = castId;

   // Omnidirectional Coverage Unique: if the line from player toward cursor passes through standing platform,
   // emerge the spike at the exit edge along that line instead of straight beneath you!
   var ground = SpikeAttGroundF.GetValue(sp) as StickyRoundedRectangle;
   if (PerkRuntime.Has(pid, "spike_omni") && ground != null && !ground.IsDestroyed && ground.rr != null) {
    var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
    var pBody = SpikeBodyF != null ? SpikeBodyF.GetValue(__instance) as PlayerBody : null;
    var spFt = SpikeFtF.GetValue(sp) as FixTransform;
    if (p != null && pBody != null && spFt != null) {
     Vec2 aim = Vec2.NormalizedSafe(p.AimVector());
     Vec2 standNorm = ground.currentNormal(pBody.position);
     if (aim != Vec2.zero && Vec2.Dot(aim, standNorm) < (Fix)(-0.04)) {
      Fix dNear = Fix.Zero;
      Fix dFar = Fix.Zero;
      if (Raycast.RayCastRoundedRect(pBody.position, aim, ground.rr.GetRoundedRect(), out dNear, out dFar) && dFar > Fix.Zero) {
       Vec2 exitPos = pBody.position + aim * dFar;
       Vec2 outNorm = ground.currentNormal(exitPos);
       if (outNorm == Vec2.zero) outNorm = aim;
       ground.UpdateBounds();
       Fix nextLocal = ground.LocalPlayerPosFromPos(exitPos, Fix.Zero);
       if (SpikeLocalPosBackingF != null) SpikeLocalPosBackingF.SetValue(sp, nextLocal);
       spFt.up = -outNorm;
       sp.UpdateRelativeOrientation();
       sp.UpdatePosition();
       var dustFar = SpikeDustFarF != null ? SpikeDustFarF.GetValue(__instance) as ParticleSystem : null;
       if (dustFar != null && dustFar.transform.parent != null) {
        dustFar.transform.parent.position = (Vector3)exitPos;
        dustFar.transform.parent.up = (Vector3)(-outNorm);
       }
      }
     }
    }
   }

   // Home Spikes Unique: tint your own spikes your player color so safe spikes are visually clear!
   PerkRuntime.ApplyHomeSpikeTint(sp, pid);

   // Giant Spike Common (+1 stage/tier)
   int sz = (int)Math.Round(PerkRuntime.Val(pid, "spike_size"));
   if (sz > 0) {
    var hb = SpikeHbF.GetValue(sp) as DPhysicsBox;
    Fix ns = Fix.Clamp(Fix.One + PerkRuntime.GrowthStageDelta(sz), (Fix)0.3, (Fix)3L);
    if (hb != null) hb.Scale = ns;
   }

   // Track player's manual spikes for Extra Spike cap (+1/tier)
   List<SpikeAttack> list;
   if (!PlayerSpikeLists.TryGetValue(pid, out list)) { list = new List<SpikeAttack>(); PlayerSpikeLists[pid] = list; }
   list.RemoveAll(x => x == null || x.IsDestroyed);
   list.Add(sp);
   int cap = 1 + (int)Math.Round(PerkRuntime.Val(pid, "spike_cap"));
   while (list.Count > cap) {
    var old = list[0];
    list.RemoveAt(0);
    if (old != null && !old.IsDestroyed && !PerkRuntime.SpikeBonusNoCap.Contains(old.GetInstanceID())) {
     // Javelin Spike: if limit is exceeded while the spike is STILL flying, keep flying without sticking!
     bool flyingNow = false;
     for (int f = 0; f < FlyingJavelins.Count; f++) {
      if (FlyingJavelins[f].Spike == old) {
       FlyingJavelins[f].ExceededCap = true;
       flyingNow = true;
       break;
      }
     }
     if (!flyingNow) Updater.DestroyFix(old.gameObject);
    }
   }

   // Chain Spikes Rare (T1=1, T2=2, T3=3 jumps) — track platform GameObject ID so same platform is NEVER hit again!
   int chain = (int)Math.Round(PerkRuntime.Val(pid, "spike_chain"));
   if (chain > 0) {
    PerkRuntime.SpikeChainRemaining[sid] = chain;
    var vis = new HashSet<int>();
    if (ground != null) vis.Add(ground.gameObject.GetInstanceID());
    PerkRuntime.SpikeVisitedPlatforms[sid] = vis;
   }

   // Spike Volley Rare (+1/2/3 smaller flanking spikes on same platform)
   int volley = (int)Math.Round(PerkRuntime.Val(pid, "spike_volley"));
   if (volley > 0 && ground != null && !ground.IsDestroyed) {
    Fix baseLocal = sp.LocalPlatformPosition;
    Fix circum = Fix.Max((Fix)4L, ground.Circumference());
    for (int i = 1; i <= volley; i++) {
     int ring = (i + 1) / 2;
     Fix sign = (i % 2 == 1) ? Fix.One : -Fix.One;
     Fix delta = sign * (Fix)2.2 * (Fix)ring / circum;
     PerkRuntime.SpawnSpikeOnPlatform(ground, baseLocal + delta, (Fix)0.65, pid, true);
    }
   }
  }

  // ==================== TIME STOP & BLACK HOLE (CASTSPELL) ====================
  public static void CastSpellEnterPostfix(CastSpell __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)CastInfoF.GetValue(__instance);
   int pid = info.playerId;
   PerkRuntime.TimeStopDeflectedThisCast.Remove(__instance.GetInstanceID());
   PerkRuntime.TimeStopTeleportitisUsed.Remove(__instance.GetInstanceID());
   var prefab = CastSpellPrefabF.GetValue(__instance) as GameObject;
   if (prefab != null && prefab.GetComponent<TimeStop>() != null) {
    ApplyStatic(__instance.gameObject, pid, "Time Stop");
    PerkRuntime.TimeStopStartPosByPlayer[pid] = (Vec2)CastPosEntryF.GetValue(__instance);
    // Stop Motion Rare: restore saved channel progress when resuming Time Stop!
    Fix saved;
    if (PerkRuntime.Has(pid, "time_keep_charge") && PerkRuntime.TimeStopSavedCharge.TryGetValue(pid, out saved) && saved > Fix.Zero && CastTimeActF != null && CastTimeF != null) {
     Fix cTime = (Fix)CastTimeF.GetValue(__instance);
     CastTimeActF.SetValue(__instance, Fix.Min(saved, Fix.Max(Fix.Zero, cTime - (Fix)0.05)));
    }
   }
  }

  // Stop Motion Rare: stopping channeling early reduces saved timer by 5s / 3.5s / 2s (clamped >= 0) instead of resetting to 0!
  public static void CastSpellExitPrefix(CastSpell __instance) {
   if (!Plugin.Active || __instance == null) return;
   var prefab = CastSpellPrefabF.GetValue(__instance) as GameObject;
   if (prefab == null || prefab.GetComponent<TimeStop>() == null) return;
   var info = (PlayerInfo)CastInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (pid <= 0 || !PerkRuntime.Has(pid, "time_keep_charge")) return;
   bool fired = CastHasFiredF != null && (bool)CastHasFiredF.GetValue(__instance);
   if (fired) {
    PerkRuntime.TimeStopSavedCharge[pid] = Fix.Zero;
    return;
   }
   if (CastTimeActF == null) return;
   Fix curT = (Fix)CastTimeActF.GetValue(__instance);
   Fix chMul = PerkRuntime.IncreaseFix(pid, "time_channel");
   if (chMul <= Fix.Zero) chMul = Fix.One;
   Fix penalty = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "time_keep_charge")) / chMul;
   Fix kept = Fix.Max(Fix.Zero, curT - penalty);
   PerkRuntime.TimeStopSavedCharge[pid] = kept;
  }

  public static void CastSpellUpdatePostfix(CastSpell __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   // In vanilla CastSpell, isCastingSpell is FALSE while channeling and only turns TRUE once channeling completes!
   if ((bool)CastIsCastingF.GetValue(__instance)) return;
   var prefab = CastSpellPrefabF.GetValue(__instance) as GameObject;
   if (prefab == null || prefab.GetComponent<TimeStop>() == null) return;
   var info = (PlayerInfo)CastInfoF.GetValue(__instance);
   int pid = info.playerId;
   var body = CastBodyF.GetValue(__instance) as PlayerBody;
   var phy = CastPhyF.GetValue(__instance) as PlayerPhysics;
   var player = CastPlayerF.GetValue(__instance) as Player;

   // Chrono Drift Rare: slowly move toward cursor while channeling Time Stop (20%/40%/60% walk speed)
   if (PerkRuntime.Has(pid, "time_move") && body != null && phy != null && player != null) {
    Vec2 aim = Vec2.NormalizedSafe(player.AimVector());
    if (aim == Vec2.zero) aim = Vec2.NormalizedSafe(player.InputVector());
    if (aim != Vec2.zero) {
     if (phy.IsGrounded()) phy.UnGround(true, false);
     Fix spd = phy.Speed * PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "time_move") / 100.0);
     body.position += aim * spd * GameTime.FixedDeltaTime(pid, __0);
     body.selfImposedVelocity = Vec2.zero;
    }
   }

   // Chrono Parry Unique: deflect up to 1 projectile per usage while channeling!
   if (PerkRuntime.Has(pid, "time_deflect") && !PerkRuntime.TimeStopDeflectedThisCast.Contains(__instance.GetInstanceID()) && body != null) {
    LayerMask mask = (1 << LayerMask.NameToLayer("Projectile")) | (1 << LayerMask.NameToLayer("item"));
    PhysicsParent[] buf = new PhysicsParent[12];
    int n = DetPhysics.Get().CircleCastAll(body.position, (Fix)4.0, mask, ref buf);
    for (int i = 0; i < n; i++) {
     if (buf[i].fixTrans == null || buf[i].fixTrans.IsDestroyed) continue;
     var go = buf[i].fixTrans.gameObject;
     var proj = go.GetComponent<Projectile>();
     var it = go.GetComponent<Item>();
     int pOwner = proj != null ? proj.GetPlayerId() : (it != null ? it.OwnerId : -1);
     if (pOwner == pid) continue;
     var bb = go.GetComponent<BoplBody>();
     if (bb != null) {
      Vec2 rev = Vec2.SqrMagnitude(bb.velocity) > (Fix)1L ? -bb.velocity : Vec2.NormalizedSafe(bb.position - body.position) * (Fix)22L;
      bb.velocity = rev;
      bb.up = Vec2.NormalizedSafe(rev);
      if (proj != null) proj.SetPlayerId(pid);
      if (it != null) it.OwnerId = pid;
      PerkRuntime.TimeStopDeflectedThisCast.Add(__instance.GetInstanceID());
      AudioManager.Get().Play("parry");
      break;
     }
    }
   }
  }

  // Capture caster's up vector on Black Hole placement for Disco Ball starting beam direction!
  public static void BlackHoleClapFirePrefix(BlackHoleClap __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)BhClapInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (pid <= 0) return;
   var body = BhClapBodyF != null ? BhClapBodyF.GetValue(__instance) as PlayerBody : null;
   Vec2 up = body != null ? Vec2.NormalizedSafe(body.up) : Vec2.NormalizedSafe(info.upVector);
   if (up == Vec2.zero) up = Vec2.up;
   PerkRuntime.LastBlackHoleCasterUp[pid] = up;
  }

  // Extra Singularity Rare: Black Hole uses BlackHoleClap.FireCommon() (sets ability.isCastable = false)!
  public static void BlackHoleClapFirePostfix(BlackHoleClap __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)BhClapInfoF.GetValue(__instance);
   int pid = info.playerId;
   int extra = (int)Math.Round(PerkRuntime.Val(pid, "bh_uses"));
   if (extra <= 0) return;
   int used;
   PerkRuntime.BlackHoleCastsUsed.TryGetValue(pid, out used);
   used++;
   PerkRuntime.BlackHoleCastsUsed[pid] = used;
   var ab = BhClapAbilityF != null ? BhClapAbilityF.GetValue(__instance) as Ability : __instance.GetComponent<Ability>();
   if (ab != null && used < 1 + extra) {
    ab.isCastable = true;
   }
  }

  // Extra Singularity Rare fallback for CastSpell + reset Stop Motion charge on Time Stop cast
  public static void CastSpellCastPostfix(CastSpell __instance) {
   if (!Plugin.Active || __instance == null) return;
   var prefab = CastSpellPrefabF.GetValue(__instance) as GameObject;
   if (prefab == null) return;
   var info = (PlayerInfo)CastInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (prefab.GetComponent<TimeStop>() != null) {
    PerkRuntime.TimeStopSavedCharge[pid] = Fix.Zero;
    return;
   }
   if (prefab.GetComponent<BlackHole>() == null) return;
   int extra = (int)Math.Round(PerkRuntime.Val(pid, "bh_uses"));
   if (extra <= 0) return;
   int used;
   PerkRuntime.BlackHoleCastsUsed.TryGetValue(pid, out used);
   used++;
   PerkRuntime.BlackHoleCastsUsed[pid] = used;
   var ab = __instance.GetComponent<Ability>();
   if (ab != null && used < 1 + extra) {
    ab.isCastable = true;
   }
  }

  public static void TimeStopOwnedPostfix(TimeStop __instance, int __0) {
   if (!Plugin.Active || __instance == null || __0 <= 0) return;
   PerkRuntime.ActiveTimeStopCasters.Add(__0);
   double durMul = PerkRuntime.IncreaseMul(__0, "time_duration");
   if (durMul != 1.0 && TsDurF != null) {
    TsDurF.SetValue(__instance, (float)TsDurF.GetValue(__instance) * (float)durMul);
   }
  }

  public static void TimeStopEndPrefix(TimeStop __instance) {
   if (!Plugin.Active || __instance == null) return;
   int pid = TsCasterF != null ? (int)TsCasterF.GetValue(__instance) : __instance.GetPlayerId();
   PerkRuntime.ActiveTimeStopCasters.Remove(pid);
  }

  // Teleportitis Unique (Time Stop): first time you would die while channeling Time Stop (once per cast),
  // teleport to a random safe map location and reset channeling timer while keeping the channel ongoing!
  public static bool TryTriggerTeleportitis(PlayerCollision col, int pid) {
   if (col == null || pid <= 0 || !PerkRuntime.Has(pid, "time_teleportitis")) return false;
   CastSpell cs = col.GetComponent<CastSpell>();
   if (cs == null || cs.IsDestroyed || !cs.gameObject.activeInHierarchy) {
    var allCs = UObj.FindObjectsOfType<CastSpell>();
    for (int i = 0; i < allCs.Length; i++) {
     if (allCs[i] == null || allCs[i].IsDestroyed || !allCs[i].gameObject.activeInHierarchy) continue;
     var cInfo = (PlayerInfo)CastInfoF.GetValue(allCs[i]);
     if (cInfo.playerId == pid) { cs = allCs[i]; break; }
    }
   }
   if (cs == null || cs.IsDestroyed || !cs.gameObject.activeInHierarchy) return false;
   var prefab = CastSpellPrefabF != null ? CastSpellPrefabF.GetValue(cs) as GameObject : null;
   if (prefab == null || prefab.GetComponent<TimeStop>() == null) return false;
   if (CastIsCastingF != null && (bool)CastIsCastingF.GetValue(cs)) return false; // already finished channeling
   int csId = cs.GetInstanceID();
   if (!PerkRuntime.TimeStopTeleportitisUsed.Add(csId)) return false;

   // Choose a deterministic random safe location in the arena
   Vec2 dest = new Vec2(Updater.RandomFix((Fix)(-22L), (Fix)22L), Updater.RandomFix(SceneBounds.WaterHeight + (Fix)10L, (Fix)16L));
   var plats = UObj.FindObjectsOfType<StickyRoundedRectangle>();
   var validPlats = new List<StickyRoundedRectangle>();
   for (int i = 0; i < plats.Length; i++) {
    var srr = plats[i];
    if (srr == null || srr.IsDestroyed || !srr.gameObject.activeInHierarchy || srr.rr == null) continue;
    Vec2 p = srr.rr.position;
    if (p.y > SceneBounds.WaterHeight + (Fix)3L && p.x > SceneBounds.BlastZone_XMin + (Fix)4L && p.x < SceneBounds.BlastZone_XMax - (Fix)4L) {
     validPlats.Add(srr);
    }
   }
   if (validPlats.Count > 0) {
    var pick = validPlats[Updater.RandomInt(0, validPlats.Count)];
    Fix lp = Updater.RandomFix(Fix.Zero, Fix.One);
    Vec2 surf = pick.PositionFromLocalPlayerPos(lp, (Fix)2.2);
    if (surf.y > SceneBounds.WaterHeight + (Fix)3L) dest = surf;
   }

   var body = CastBodyF != null ? CastBodyF.GetValue(cs) as PlayerBody : null;
   var phy = CastPhyF != null ? CastPhyF.GetValue(cs) as PlayerPhysics : null;
   var ft = cs.GetComponent<FixTransform>();
   if (phy != null && phy.IsGrounded()) phy.UnGround(true, false);
   if (body != null) {
    body.position = dest;
    body.selfImposedVelocity = Vec2.zero;
    body.externalVelocity = Vec2.zero;
   }
   if (ft != null) { ft.position = dest; ft.SyncTransform(); }
   if (CastPosEntryF != null) CastPosEntryF.SetValue(cs, dest);
   if (CastTimeActF != null) CastTimeActF.SetValue(cs, Fix.Zero);
   try { AudioManager.Get().Play("swap"); } catch { }
   return true;
  }

  // ==================== PLATFORM (8 PERKS) ====================
  public static void PlatEnterPostfix(PlatformTransform __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)PlatInfoF.GetValue(__instance);
   ApplyStatic(__instance.gameObject, info.playerId, "Platform");
   int ptId = __instance.GetInstanceID();
   PerkRuntime.PlatAnimAccum[ptId] = Fix.Zero;
   PlatHeldKey.Remove(ptId);
   PlatChosenSide.Remove(ptId);
  }

  static bool IsSideKeyDown(Player p, int key) {
   if (p == null) return false;
   Vec2 v = p.InputVector();
   if (key == 1) return v.y > (Fix)0.35;
   if (key == 2) return v.y < (Fix)(-0.35);
   if (key == 3) return v.x < (Fix)(-0.35);
   if (key == 4) return v.x > (Fix)0.35;
   return false;
  }

  // Quick Builder Common (+35%/tier) & Side Exit Unique (hold W/A/S/D to choose emerge side, first key takes priority)!
  public static void PlatUpdatePrefix(PlatformTransform __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)PlatInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (pid <= 0 || GameTime.IsTimeStoppedFor(pid)) return;
   int ptId = __instance.GetInstanceID();

   // Side Exit Unique: track first held directional key W(1)/S(2)/A(3)/D(4)
   if (PerkRuntime.Has(pid, "plat_side_exit")) {
    var p = PlatPlayerF != null ? PlatPlayerF.GetValue(__instance) as Player : PlayerHandler.Get().GetPlayer(pid);
    if (p != null) {
     int curHeld;
     PlatHeldKey.TryGetValue(ptId, out curHeld);
     if (curHeld != 0 && !IsSideKeyDown(p, curHeld)) curHeld = 0;
     if (curHeld == 0) {
      for (int k = 1; k <= 4; k++) {
       if (IsSideKeyDown(p, k)) { curHeld = k; break; }
      }
     }
     PlatHeldKey[ptId] = curHeld;
     if (curHeld != 0) PlatChosenSide[ptId] = curHeld;
    }
   }

   Fix spdMul = PerkRuntime.IncreaseFix(pid, "plat_resize_speed");
   if (spdMul <= Fix.One || PlatStateF == null) return;
   int st = Convert.ToInt32(PlatStateF.GetValue(__instance));
   Fix dt = GameTime.FixedDeltaTime(pid, __0);
   if (st == 3 || st == 0 || st == 2) {
    // State 3 = Anticipation, State 0 = Rotation/EnterScale, State 2 = Exit
    var anim = PlatAnimF != null ? PlatAnimF.GetValue(__instance) as SpriteAnimator : null;
    if (anim != null) {
     Fix acc;
     PerkRuntime.PlatAnimAccum.TryGetValue(ptId, out acc);
     acc += (spdMul - Fix.One);
     int guard = 0;
     while (acc >= Fix.One && guard < 12) {
      acc -= Fix.One;
      guard++;
      anim.UpdateAnimations();
      int curSt = Convert.ToInt32(PlatStateF.GetValue(__instance));
      if (curSt != st) { acc = Fix.Zero; break; }
     }
     PerkRuntime.PlatAnimAccum[ptId] = acc;
    }
    if (st == 0 && PlatTimePassedF != null) {
     Fix curT = (Fix)PlatTimePassedF.GetValue(__instance);
     PlatTimePassedF.SetValue(__instance, curT + dt * (spdMul - Fix.One));
    }
   } else if (st == 1) {
    // State 1 = Size: boost resize cursor movement proportionally to spdMul (vanilla clamps cursor to platform bounds right after!)
    var cTrans = PlatCursorTransF != null ? PlatCursorTransF.GetValue(__instance) as FixTransform : null;
    var player = PlatPlayerF != null ? PlatPlayerF.GetValue(__instance) as Player : null;
    if (cTrans != null && player != null && PlatCursorSensF != null) {
     Fix sens = (Fix)PlatCursorSensF.GetValue(null);
     Vec2 aim = player.AimVector();
     cTrans.position += aim * sens * (spdMul - Fix.One) * __0;
    }
   }
  }

  public static void PlatCreatePostfix(PlatformTransform __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)PlatInfoF.GetValue(__instance);
   var srr = PlatSrrF.GetValue(__instance) as StickyRoundedRectangle;
   if (srr != null) {
    int rid = srr.GetInstanceID();
    PerkRuntime.PlatformOwnerByRR[rid] = info.playerId;
    // Hot Blob Unique: platform is lethal to enemies while forming!
    if (PerkRuntime.Has(info.playerId, "plat_lethal_form")) {
     PerkRuntime.FormingHotPlatforms[rid] = info.playerId;
     var sr = srr.GetComponent<SpriteRenderer>();
     if (sr != null) {
      if (!PerkRuntime.FormingHotPlatOrigColor.ContainsKey(rid)) PerkRuntime.FormingHotPlatOrigColor[rid] = sr.color;
      sr.color = new Color(1f, 0.30f, 0.12f, 1f);
     }
    }
   }
  }

  public static void PlatExitPrefix(PlatformTransform __instance, ref AbilityExitInfo __0) {
   if (!Plugin.Active || __instance == null) return;
   int ptId = __instance.GetInstanceID();
   var info = (PlayerInfo)PlatInfoF.GetValue(__instance);
   int pid = info.playerId;
   var srr = PlatSrrF.GetValue(__instance) as StickyRoundedRectangle;
   if (srr != null) {
    int rid = srr.GetInstanceID();
    if (PerkRuntime.FormingHotPlatforms.Remove(rid)) {
     Color orig;
     if (PerkRuntime.FormingHotPlatOrigColor.TryGetValue(rid, out orig)) {
      var sr = srr.GetComponent<SpriteRenderer>();
      if (sr != null) sr.color = orig;
      PerkRuntime.FormingHotPlatOrigColor.Remove(rid);
     }
    }
    // Side Exit Unique: emerge from chosen side (W=1 default, S=2 opposite, A=3 left, D=4 right)!
    int side;
    if (PerkRuntime.Has(pid, "plat_side_exit") && PlatChosenSide.TryGetValue(ptId, out side) && side >= 2 && side <= 4 && srr.rr != null) {
     Vec2 up = Vec2.NormalizedSafe(srr.rr.up);
     if (up == Vec2.zero) up = Vec2.up;
     Vec2 right = new Vec2(up.y, -up.x);
     Vec2 ext = srr.rr.CalcExtents();
     Fix slimeRad = info.radius > Fix.Zero ? info.radius : (Fix)0.8;
     Vec2 sideDir = side == 2 ? -up : (side == 3 ? -right : right);
     Fix dist = (side == 2 ? ext.y : ext.x) + srr.rr.radius + slimeRad + (Fix)0.15;
     srr.UpdateBounds();
     Vec2 probe = srr.rr.position + sideDir * dist;
     Fix lp = srr.LocalPlayerPosFromPos(probe, slimeRad);
     Vec2 snap = srr.PositionFromLocalPlayerPos(lp, slimeRad);
     __0.isGrounded = true;
     __0.currentlyAttachedGround = srr;
     __0.groundedLocalPosition = lp;
     __0.position = snap;
     __0.selfImposedVelocity = Vec2.zero;
     __0.externalVelocity = Vec2.zero;
    }
   }
   PlatHeldKey.Remove(ptId);
   PlatChosenSide.Remove(ptId);
  }

  // Explosive Demolition Unique: whenever one of your platforms is deleted or destroyed, it explodes!
  public static void PlatRemovePrefix(ResizablePlatform __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   var srr = __instance.GetComponent<StickyRoundedRectangle>();
   if (srr == null) return;
   int owner;
   if (PerkRuntime.PlatformOwnerByRR.TryGetValue(srr.GetInstanceID(), out owner) && PerkRuntime.Has(owner, "plat_explode")) {
    PerkRuntime.PlatformOwnerByRR.Remove(srr.GetInstanceID());
    var ft = __instance.GetComponent<FixTransform>();
    Vec2 pos = ft != null ? ft.position : Vec2.zero;
    PerkRuntime.SpawnExplosion(pos, (Fix)1.35, owner, true);
   }
  }

  // ==================== REVIVAL (8 PERKS) ====================
  // Multi-Anchor Rare (+1 marker on screen/tier; dying revives at ALL markers at once!)
  public static bool ReviveSetFlagPrefix(Revive __instance, GameObject __0) {
   if (!Plugin.Active || __instance == null || __0 == null) return true;
   var holder = __instance.GetComponent<IPlayerIdHolder>();
   int pid = holder != null ? holder.GetPlayerId() : 0;
   if (pid <= 0) return true;
   int extra = (int)Math.Round(PerkRuntime.Val(pid, "revive_cap"));
   if (extra <= 0) return true;
   int cap = 1 + extra;
   var ind = __0.GetComponent<RevivePositionIndicator>();
   var player = PlayerHandler.Get().GetPlayer(pid);
   if (ind == null || player == null) return true;

   List<RevivePositionIndicator> q;
   if (!PerkRuntime.ReviveMarkerQueues.TryGetValue(pid, out q)) {
    q = new List<RevivePositionIndicator>();
    PerkRuntime.ReviveMarkerQueues[pid] = q;
   }
   q.RemoveAll(x => x == null || x.IsDestroyed);
   while (q.Count >= cap) {
    var oldest = q[0];
    q.RemoveAt(0);
    if (oldest != null && !oldest.IsDestroyed) {
     oldest.End();
     player.RespawnPositions.Remove(oldest);
    }
   }
   q.Add(ind);
   RevIndF.SetValue(__instance, ind);
   player.ExtraLife = ReviveStatus.willReviveOnDeath;
   player.ReviveInstance = __instance;
   player.RespawnPositions.Add(ind);
   RecordRevivePlaced(pid);
   return false;
  }

  public static void ReviveSetFlagPostfix(Revive __instance) {
   if (!Plugin.Active || __instance == null) return;
   var holder = __instance.GetComponent<IPlayerIdHolder>();
   int pid = holder != null ? holder.GetPlayerId() : 0;
   if (pid > 0) RecordRevivePlaced(pid);
  }

  static void RecordRevivePlaced(int pid) {
   PerkRuntime.ReviveUsedOncePlayers.Add(pid);
   if (PerkRuntime.Has(pid, "revive_grace")) {
    PerkRuntime.ReviveGraceWindow[pid] = (Fix)0.5;
   }
  }

  // Martyr Bomb Unique + Grace Period Rare (die within 0.5s after placing Revival -> revive with 2/4/6s invuln!)
  public static void KillPlayerMartyrPrefix(PlayerCollision __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   int pid = __instance.GetPlayerId();
   if (pid <= 0) return;
   var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
   bool hasMarker = p != null && p.RespawnPositions != null && p.RespawnPositions.Count > 0;
   if (hasMarker && PerkRuntime.Has(pid, "revive_martyr")) {
    var ft = __instance.GetComponent<FixTransform>();
    Vec2 pos = ft != null ? ft.position : p.Position;
    PerkRuntime.SpawnExplosion(pos, (Fix)1.65, pid, false);
   }
   if (hasMarker && PerkRuntime.Has(pid, "revive_grace")) {
    Fix winRem;
    if (PerkRuntime.ReviveGraceWindow.TryGetValue(pid, out winRem) && winRem > Fix.Zero) {
     PerkRuntime.PendingReviveInvuln[pid] = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "revive_grace"));
     PerkRuntime.ReviveGraceWindow.Remove(pid);
    }
   }
  }

  public static void ReviveInitPostfix(ReviveParticle __instance, SlimeController __1) {
   if (!Plugin.Active || __instance == null || __1 == null) return;
   if (!AppliedReviveParticles.Add(__instance.GetInstanceID())) return;
   int pid = __1.playerNumber;
   Fix spdMul = PerkRuntime.IncreaseFix(pid, "revive_speed");
   if (spdMul > Fix.One && RevPartSpeedF != null) {
    RevPartSpeedF.SetValue(__instance, (Fix)RevPartSpeedF.GetValue(__instance) * spdMul);
   }
  }

  public static void ReviveUpdatePostfix(ReviveParticle __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   if (!(bool)RevPartArrivedF.GetValue(__instance)) return;
   if (!ProcessedReviveArrivals.Add(__instance.GetInstanceID())) return;
   var sc = RevPartSlimeF.GetValue(__instance) as SlimeController;
   if (sc == null || sc.IsDestroyed) return;
   int pid = sc.playerNumber;

   // Reset Black Hole uses per life on revival
   PerkRuntime.BlackHoleCastsUsed[pid] = 0;
   if (sc.abilities != null) {
    for (int i = 0; i < sc.abilities.Count; i++) {
     var ab = sc.abilities[i] as Ability;
     if (ab != null && ab.GetComponent<BlackHoleClap>() != null) ab.isCastable = true;
    }
   }

   // Grace Period Rare: grant queued invulnerability upon reviving!
   Fix graceDur;
   if (PerkRuntime.PendingReviveInvuln.TryGetValue(pid, out graceDur) && graceDur > Fix.Zero) {
    PerkRuntime.PendingReviveInvuln.Remove(pid);
    PerkRuntime.ReviveInvulnTimers[pid] = graceDur;
    var rCol = sc.GetPlayerCollision();
    if (rCol != null && !rCol.IsDestroyed) rCol.SetInvulnerable(true, InvulnBits.ReviveGrace);
   }

   // Ghost Revival Unique: revive invisible for 5 seconds!
   if (PerkRuntime.Has(pid, "revive_invis")) {
    PerkRuntime.TemporaryReviveInvis[pid] = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "revive_invis"));
   }

   // Second Wind Rare: every equipped weapon gains +1/+2/+3 random Rare/Unique perk(s) for this round only!
   int bonusCount = (int)Math.Round(PerkRuntime.Val(pid, "revive_bonus_perk"));
   if (bonusCount > 0) {
    Build b = PerkRuntime.EffectiveBuild(pid);
    if (b != null) {
     for (int w = 0; w < b.Weapons.Count; w++) {
      string wep = b.Weapons[w];
      // Exclude revive_first_cd ("Lower cooldown before first Revival use") since Revival has already been used!
      var pool = Catalog.Perks.Where(x => x.Enabled && x.Weapon == wep && x.Rarity != Rarity.Common && x.Id != "revive_first_cd" && b.Eligible(x)).ToList();
      for (int c = 0; c < bonusCount && pool.Count > 0; c++) {
       int idx = Updater.RandomInt(0, pool.Count);
       PerkRuntime.AddTempPerk(pid, pool[idx].Id, 1);
       pool.RemoveAt(idx);
      }
     }
     GeneralPerks.BindSlimeAbilities(sc, pid, b);
    }
   }

   // Twin Revival Unique: duplicate with ALL weapons when respawning!
   if (PerkRuntime.Has(pid, "revive_duplicate")) {
    var player = PlayerHandler.Get().GetPlayer(pid);
    var col = sc.GetPlayerCollision();
    if (player != null && col != null) {
     Vec2 off = new Vec2((Fix)1.6, (Fix)1.0);
     var twin = col.SpawnClone(player, sc, sc.GetPos() + off);
     if (twin != null) {
      // Keep isAbilitylessClone=true so Updater's subsequent Init() skips BeforeSpawnInit() after manual ReSpawn/Spawn!
      twin.isAbilitylessClone = true;
      twin.ReSpawn(sc.GetPos() + off);
      twin.Spawn();
      twin.PopIntoAir(Vec2.NormalizedSafe(new Vec2((Fix)0.5, Fix.One)));
     }
    }
   }
  }

  // ==================== BLACK HOLE (7 PERKS) ====================
  public static void BhOwnedPostfix(BlackHole __instance, int __0) {
   if (!Plugin.Active || __instance == null || __0 <= 0) return;
   if (!AppliedBlackHoles.Add(__instance.GetInstanceID())) return;
   Fix forceMul = PerkRuntime.IncreaseFix(__0, "bh_force");
   __instance.G *= forceMul;
   __instance.playerForce *= forceMul;

   // White Hole Unique: replace Black Hole with native White Hole (+500% push force & +300% push area = 4x area -> 2x push radius)!
   if (PerkRuntime.Has(__0, "bh_white_hole")) {
    Fix baseM = Fix.Max(Fix.Abs(__instance.GetMass()), Fix.Max(Fix.Abs(__instance.startingMass), (Fix)10L));
    __instance.SetMass(-baseM);
    Fix pushMul = PerkRuntime.IncreaseFix(__0, "bh_white_hole"); // 1 + 5.0 = 6.0x!
    __instance.G *= pushMul;
    __instance.playerForce *= pushMul;
    __instance.influenceRadiusMultiplier *= (Fix)2L;
   }

   // Disco Ball Rare: starts shooting beam upward relative to caster immediately; rotates clockwise after 2s!
   if (PerkRuntime.Has(__0, "bh_disco")) {
    Vec2 startUp;
    if (!PerkRuntime.LastBlackHoleCasterUp.TryGetValue(__0, out startUp) || startUp == Vec2.zero) startUp = Vec2.up;
    PerkRuntime.BlackHoleDiscoBeams[__instance.GetInstanceID()] = new DiscoBeamState {
     StartDir = startUp,
     Age = Fix.Zero,
     RotatedRad = Fix.Zero
    };
   }
  }

  // Void Echo & Hawking Burst: echoed/ejected projectiles must NEVER get sucked into their source Black Hole!
  public static void BhGravityForcePostfix(BlackHole __instance, FixTransform __2, ref Fix __result) {
   if (!Plugin.Active || __instance == null || __2 == null || __result == Fix.Zero) return;
   var bb = __2.GetComponent<BoplBody>();
   if (bb == null) return;
   int ignoredBh;
   if (PerkRuntime.IgnoredBlackHoleByBody.TryGetValue(bb.GetInstanceID(), out ignoredBh) && ignoredBh == __instance.GetInstanceID()) {
    __result = Fix.Zero;
   }
  }

  // Hawking Burst Unique: eaten projectiles eject in 8 directions at random base angle;
  // Also enforce IgnoredBlackHoleByBody so echoed/ejected copies don't interact with source BH!
  public static bool BhCollidePrefix(BlackHole __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return true;
   if (__0.colliderPP.fixTrans == null) return true;
   var go = __0.colliderPP.fixTrans.gameObject;
   var bb = go.GetComponent<BoplBody>();
   if (bb != null) {
    int ignoredBh;
    if (PerkRuntime.IgnoredBlackHoleByBody.TryGetValue(bb.GetInstanceID(), out ignoredBh) && ignoredBh == __instance.GetInstanceID()) {
     return false;
    }
   }
   int pid = __instance.OwnerId;
   // World Eater Unique (Black Hole): whenever Black Hole eats terrain, user grows by 1 stage!
   if (pid > 0 && __instance.GetMass() > Fix.Zero && PerkRuntime.Has(pid, "bh_world_eater")) {
    if (go.layer == LayerMask.NameToLayer("wall") || go.GetComponent<StickyRoundedRectangle>() != null || go.GetComponent<Boulder>() != null) {
     if (WorldEaterCountedIds.Add(go.GetInstanceID())) {
      var ownerPl = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
      if (ownerPl != null) {
       ownerPl.Scale = Fix.Min((Fix)3L, ownerPl.Scale + PerkRuntime.GrowthStageDelta(1));
      }
     }
    }
   }
   if (pid > 0 && __instance.GetMass() > Fix.Zero && PerkRuntime.Has(pid, "bh_eject")) {
    int layer = go.layer;
    if (layer == LayerMask.NameToLayer("Projectile") || layer == LayerMask.NameToLayer("item")) {
     if (bb != null && __instance.dCircle != null) {
      int dirsCount = 8;
      Fix baseAngle = Updater.RandomFix(Fix.Zero, Fix.PiTimes2);
      Fix rad = __instance.dCircle.radius + (Fix)1.8;
      Fix outSpd = Fix.Max((Fix)20L, Vec2.Magnitude(bb.velocity));
      int bhId = __instance.GetInstanceID();
      for (int k = 0; k < dirsCount; k++) {
       Fix ang = baseAngle + Fix.PiTimes2 * (Fix)k / (Fix)dirsCount;
       Vec2 d = new Vec2(ang);
       Vec2 sp = __instance.dCircle.position + d * rad;
       var copy = ShootDuplicator.DuplicateObject(sp, go, 900);
       if (copy == null) continue;
       var cb = copy.GetComponent<BoplBody>();
       if (cb != null) {
        cb.StartVelocity = d * outSpd;
        ManualInitCollider(copy);
        cb.velocity = d * outSpd;
        cb.up = d;
        PerkRuntime.IgnoredBlackHoleByBody[cb.GetInstanceID()] = bhId;
       }
       var gr = copy.GetComponent<Grenade>();
       if (gr != null) {
        gr.Initialize(null);
        gr.hasBeenThrown = true;
        gr.DelayedEnableHurtOwner((Fix)0.12);
       }
       var pr = copy.GetComponent<Projectile>();
       if (pr != null) {
        pr.SetPlayerId(pid);
        pr.DelayedEnableHurtOwner((Fix)0.12);
       }
      }
     }
    }
   }
   return true;
  }

  // Void Echo Unique Helpers (called by Bow, Grenade, Smoke, Mine, Missile, Blink, Growth, Shrink, Duplicator, Beam)
  public static void EchoProjectileFromBlackHoles(int pid, Vec2 dir, Fix speedOrImpulse, BoplBody prefab, bool isGrenade, bool isArrow) {
   PerkRuntime.SuppressBlackHoleEcho = true;
   try {
    var bhs = UObj.FindObjectsOfType<BlackHole>();
    for (int i = 0; i < bhs.Length; i++) {
     var bh = bhs[i];
     if (bh == null || bh.IsDestroyed || bh.OwnerId != pid || bh.dCircle == null) continue;
     Vec2 pos = bh.dCircle.position + dir * (bh.dCircle.radius + (Fix)1.3);
     BoplBody copy;
     if (isArrow) {
      copy = FixTransform.InstantiateFixed(prefab, pos);
      copy.StartVelocity = dir * speedOrImpulse;
      ManualInitCollider(copy.gameObject);
      copy.velocity = dir * speedOrImpulse;
      copy.up = dir;
      var proj = copy.GetComponent<Projectile>();
      if (proj != null) { proj.SetPlayerId(pid); proj.DelayedEnableHurtOwner((Fix)0.3); }
      WeaponPerks_Projectiles.ConfigureArrow(copy, pid);
     } else {
      bool isMissile = prefab.GetComponent<Missile>() != null;
      copy = WeaponPerks_Projectiles.SpawnExtraThrownItem(prefab, pos, dir * speedOrImpulse, pid, isGrenade, !isMissile);
      if (isMissile && copy != null) copy.up = dir;
     }
     if (copy != null) PerkRuntime.IgnoredBlackHoleByBody[copy.GetInstanceID()] = bh.GetInstanceID();
    }
   } finally {
    PerkRuntime.SuppressBlackHoleEcho = false;
   }
  }

  static void ManualInitCollider(GameObject go) {
   if (go == null) return;
   var dc = go.GetComponent<DPhysicsCircle>();
   if (dc != null) { if (!dc.initHasBeenCalled) dc.ManualInit(); return; }
   var db = go.GetComponent<DPhysicsBox>();
   if (db != null) { if (!db.initHasBeenCalled) db.ManualInit(); return; }
   var dr = go.GetComponent<DPhysicsRoundedRect>();
   if (dr != null && !dr.initHasBeenCalled) dr.ManualInit();
  }

  public static void EchoRayFromBlackHoles(int pid, Vec2 dir, Action<Vec2, Vec2> fireRay) {
   PerkRuntime.SuppressBlackHoleEcho = true;
   try {
    var bhs = UObj.FindObjectsOfType<BlackHole>();
    for (int i = 0; i < bhs.Length; i++) {
     var bh = bhs[i];
     if (bh == null || bh.IsDestroyed || bh.OwnerId != pid || bh.dCircle == null) continue;
     Vec2 pos = bh.dCircle.position + Vec2.NormalizedSafe(dir) * (bh.dCircle.radius + (Fix)1.3);
     fireRay(pos, dir);
    }
   } finally {
    PerkRuntime.SuppressBlackHoleEcho = false;
   }
  }

  // ==================== METEOR (7 PERKS) ====================
  public static void MeteorEnterPostfix(MeteorSmash __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)MetInfoF.GetValue(__instance);
   ApplyStatic(__instance.gameObject, info.playerId, "Meteor");
   PerkRuntime.MeteorChargeAccum[__instance.GetInstanceID()] = Fix.Zero;
  }

  // Faster Charge Common (+40%/tier): speeds up BOTH startup animations (gEnter / air jump) AND hold charge accumulation!
  public static void MeteorUpdatePrefix(MeteorSmash __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)MetInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (pid <= 0 || GameTime.IsTimeStoppedFor(pid)) return;
   Fix chMul = PerkRuntime.IncreaseFix(pid, "meteor_charge");
   if (chMul <= Fix.One || MetStateF == null) return;
   int st = Convert.ToInt32(MetStateF.GetValue(__instance));
   if (st == 0 || st == 1) {
    // Windup ("gEnter") and Jump ("air") phases are driven by SpriteAnimator callbacks!
    var anim = MetAnimatorF != null ? MetAnimatorF.GetValue(__instance) as SpriteAnimator : null;
    if (anim != null) {
     int mid = __instance.GetInstanceID();
     Fix acc;
     PerkRuntime.MeteorChargeAccum.TryGetValue(mid, out acc);
     acc += (chMul - Fix.One);
     int guard = 0;
     while (acc >= Fix.One && guard < 12) {
      acc -= Fix.One;
      guard++;
      anim.UpdateAnimations();
      int curSt = Convert.ToInt32(MetStateF.GetValue(__instance));
      if (curSt != 0 && curSt != 1) { acc = Fix.Zero; break; }
     }
     PerkRuntime.MeteorChargeAccum[mid] = acc;
    }
   } else if (st == 2) {
    // Hold/Charge phase: advance timePassed by extra (chMul - 1) * dt so minHoldTime, timeBeforeDrop, and maxHoldTime all fill chMul times faster!
    Fix dt = GameTime.FixedDeltaTime(pid, __0);
    Fix curT = (Fix)MetTimePassedF.GetValue(__instance);
    MetTimePassedF.SetValue(__instance, curT + dt * (chMul - Fix.One));
   }
  }

  // Aimed Meteor Unique: aim smash toward cursor instead of straight downwards!
  public static bool MeteorDashPrefix(MeteorSmash __instance) {
   if (!Plugin.Active || __instance == null) return true;
   var info = (PlayerInfo)MetInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (!PerkRuntime.Has(pid, "meteor_aim")) return true;
   var player = MetPlayerF.GetValue(__instance) as Player;
   var body = MetBodyF.GetValue(__instance) as PlayerBody;
   var physics = MetPhyF.GetValue(__instance) as PlayerPhysics;
   var ab = MetAbilityF != null ? MetAbilityF.GetValue(__instance) as Ability : null;
   var ft = MetFtF != null ? MetFtF.GetValue(__instance) as FixTransform : null;
   var hb = MetHbF != null ? MetHbF.GetValue(__instance) as DPhysicsBox : null;
   var sr = MetSpriteF != null ? MetSpriteF.GetValue(__instance) as SpriteRenderer : null;
   var hits = MetHitsF != null ? MetHitsF.GetValue(__instance) as List<RaycastInformation> : null;
   if (player == null || body == null || physics == null || ab == null || ft == null || hb == null || hits == null) return true;

   Vec2 aim = Vec2.NormalizedSafe(player.AimVector());
   if (aim == Vec2.zero) aim = Vec2.down;

   Fix timePassed = (Fix)MetTimePassedF.GetValue(__instance);
   Fix charge01 = Fix.Min(timePassed / Fix.Max((Fix)0.1, __instance.maxHoldTime), Fix.One);
   Fix fix2 = (charge01 + Fix.One) * (Fix)0.5;

   ab.KillPlayersOnContact = true;
   if (MetStateF != null) MetStateF.SetValue(__instance, Enum.ToObject(MetStateF.FieldType, 3)); // State.Dash
   if (MetDashUpdF != null) MetDashUpdF.SetValue(__instance, 0);
   body.selfImposedVelocity = Vec2.zero;
   body.externalVelocity = Vec2.zero;
   if (sr != null) sr.enabled = false;
   hits.Clear();

   Vec2 startPos = body.position;
   bool didHit = DetPhysics.Get().RaycastAll(ft.position + aim * physics.radius, aim, (Fix)1000000L, __instance.raycastMask, hits, hb.GetPhysicsParent().instanceId);
   int wallLayer = LayerMask.NameToLayer("wall");
   int waterLayer = LayerMask.NameToLayer("Water");
   bool resolved = false;

   if (didHit) {
    for (int i = 0; i < hits.Count; i++) {
     Vec2 nearPos = hits[i].nearPos;
     if (hits[i].layer == wallLayer) {
      var ground = hits[i].pp.fixTrans.GetComponent<StickyRoundedRectangle>();
      Vec2 closestPoint = ground.GetClosestPoint(nearPos);
      var smoke = MetSmokeF != null ? MetSmokeF.GetValue(__instance) as ParticleSystem : null;
      if (smoke != null && smoke.transform.parent != null) {
       smoke.transform.parent.position = (Vector3)closestPoint;
       float sNum = (1f + (float)charge01 * 0.4f) * Mathf.Min((float)ft.Scale, 1.5f);
       smoke.transform.localScale = new Vector3(sNum, sNum, 1f);
       if (smoke.transform.childCount > 0) smoke.transform.GetChild(0).localScale = new Vector3(sNum, sNum, 1f);
       smoke.Play();
      }
      body.position = nearPos;
      Fix localPos = ground.LocalPlayerPosFromPos(closestPoint, physics.radius);
      if (MetHitLocalF != null) MetHitLocalF.SetValue(__instance, localPos);
      if (MetHitGroundF != null) MetHitGroundF.SetValue(__instance, ground);
      ground.GetGroundBody().AddForceAtPosition(aim * __instance.groundForce * fix2, nearPos);
      var sp = ground.GetComponent<ShakablePlatform>();
      if (timePassed > __instance.timeBeforeDrop) {
       ground.DropAllAttachedPlayers(info.playerId, __instance.playerPushForce * timePassed);
       if (sp != null) sp.AddShake(__instance.shakeDuration, __instance.shakeStr, 100, null, __instance.spinCurve);
      } else if (sp != null) {
       sp.AddShake(__instance.shakeDuration, __instance.shakeStr / (Fix)3L, 0, null, __instance.spinCurve);
      }
      var shockwave = FixTransform.InstantiateFixed(__instance.ShockwavePrefab, nearPos);
      shockwave.SetPlayerId(info.playerId);
      shockwave.AddObjectToIgnore(ground.gameObject.GetInstanceID());
      shockwave.platformForce *= fix2;
      shockwave.defaultForce *= fix2;
      SpawnAimedMeteorSmear(__instance, ab, ft, sr, info.playerId, startPos, nearPos, aim);
      body.position = ground.PositionFromLocalPlayerPos(localPos, physics.radius);
      physics.AttachToGround(ground, ft.position);
      AudioManager.Get().Play("meteor_dash");
      if (MetExitGroundedM != null) MetExitGroundedM.Invoke(__instance, null);
      resolved = true;
      break;
     }
     if (hits[i].layer == waterLayer) {
      body.position = nearPos + aim * (Fix)4L;
      __instance.transform.position = (Vector3)body.position;
      SpawnAimedMeteorSmear(__instance, ab, ft, sr, info.playerId, startPos, nearPos, aim);
      AudioManager.Get().Play("dash");
      if (MetExitNoGroundM != null) MetExitNoGroundM.Invoke(__instance, null);
      resolved = true;
      break;
     }
     // Hit player or item along aimed ray!
     body.position = nearPos;
     Box physicsBox = hb.physicsBox;
     physicsBox.center = nearPos;
     CollisionInformation colA = new CollisionInformation {
      collider = physicsBox,
      colliderImpactVelocity = aim * (Fix)50L,
      colliderPP = hb.pp,
      contactPoint = nearPos,
      layer = __instance.gameObject.layer,
      normal = -aim,
      penetration = (Fix)0.1,
      pp = hits[i].pp
     };
     hits[i].pp.collisionCallback.OnCollide(colA);
     Circle circle = new Circle { center = nearPos, layer = hits[i].layer, radius = Fix.One };
     CollisionInformation colB = new CollisionInformation {
      collider = circle,
      colliderImpactVelocity = Vec2.zero,
      colliderPP = hits[i].pp,
      contactPoint = nearPos,
      layer = hits[i].layer,
      normal = -aim,
      penetration = (Fix)0.1,
      pp = hb.pp
     };
     hb.OnCollide(colB);
     if (MetHasEnteredF != null && !(bool)MetHasEnteredF.GetValue(__instance)) {
      AudioManager.Get().Play("dash");
      SpawnAimedMeteorSmear(__instance, ab, ft, sr, info.playerId, startPos, nearPos, aim);
      resolved = true;
      break;
     }
    }
   }

   if (!resolved) {
    // Nothing solid along aimed direction (e.g. aiming into open sky or sideways off-map):
    // Perform a TRUE full-range Meteor all the way past the blast zone, even if it kills the player!
    Fix bestT = (Fix)120L;
    if (aim.x > (Fix)0.001) {
     Fix tx = (SceneBounds.BlastZone_XMax - startPos.x) / aim.x;
     if (tx > Fix.Zero && tx < bestT) bestT = tx;
    } else if (aim.x < (Fix)(-0.001)) {
     Fix tx = (SceneBounds.BlastZone_XMin - startPos.x) / aim.x;
     if (tx > Fix.Zero && tx < bestT) bestT = tx;
    }
    if (aim.y > (Fix)0.001) {
     Fix ty = (SceneBounds.BlastZone_YMax - startPos.y) / aim.y;
     if (ty > Fix.Zero && ty < bestT) bestT = ty;
    } else if (aim.y < (Fix)(-0.001)) {
     Fix ty = (SceneBounds.WaterHeight - startPos.y) / aim.y;
     if (ty > Fix.Zero && ty < bestT) bestT = ty;
    }
    Vec2 edgePos = startPos + aim * bestT;
    Vec2 finalPos = startPos + aim * (bestT + (Fix)12L);
    SpawnAimedMeteorSmear(__instance, ab, ft, sr, info.playerId, startPos, edgePos, aim);
    body.position = finalPos;
    __instance.transform.position = (Vector3)finalPos;
    body.selfImposedVelocity = Vec2.zero;
    body.externalVelocity = Vec2.zero;
    AudioManager.Get().Play("meteor_dash");
    if (MetExitNoGroundM != null) MetExitNoGroundM.Invoke(__instance, null);
   }
   return false;
  }

  static void SpawnAimedMeteorSmear(MeteorSmash ms, Ability ab, FixTransform ft, SpriteRenderer sr, int pid, Vec2 from, Vec2 to, Vec2 aim) {
   try {
    if (ms.SmearFramePrefab == null) return;
    GameObject go = FixTransform.InstantiateFixed(ms.SmearFramePrefab, to);
    var smearSr = go.GetComponent<SpriteRenderer>();
    var box = go.GetComponent<DPhysicsBox>();
    var smearFt = go.GetComponent<FixTransform>();
    if (box != null) {
     box.ManualInit();
     if (ab.GetSlimeController() != null && ab.GetSlimeController().GetPlayerCollision() != null)
      ab.GetSlimeController().GetPlayerCollision().IgnoreCollider(box, PlayerCollision.IgnoreColliderInd.meteor);
     if (ab.GetPlayerCollision() != null)
      ab.GetPlayerCollision().IgnoreCollider(box, PlayerCollision.IgnoreColliderInd.meteor);
    }
    Vec2 vec = to - from;
    Fix dist = Vec2.Magnitude(vec);
    if (box != null && smearFt != null) {
     Fix rot = Tools.GetRotationFromDirection(-aim, Vec2.up);
     smearFt.rotation = rot;
     Vec2 ext = box.CalcExtents();
     Fix origY = Fix.Max((Fix)0.1, ext.y);
     ext.y = Fix.Max((Fix)0.5, dist * (Fix)0.5);
     ext.x *= ft.Scale;
     box.SetExtents(ext);
     Vec2 off = smearFt.offset;
     off.y *= ext.y / origY;
     smearFt.offset = off;
     float yScale = ((Vector2)vec).magnitude / (float)origY;
     go.transform.localScale = new Vector3((float)ft.Scale, yScale, 1f);
     go.transform.rotation = Quaternion.Euler(0f, 0f, (float)rot * 57.29578f);
     if (smearSr != null && sr != null && sr.material != null) {
      smearSr.material.SetVector("_Scale", new Vector4(1f, yScale * (float)ms.smearScaling, 1f));
      smearSr.material.SetColor("_ShadowColor", sr.material.GetColor("_ShadowColor"));
      smearSr.material.SetColor("_MainColor", sr.material.GetColor("_MainColor"));
      smearSr.material.SetColor("_ReflectionColour", sr.material.GetColor("_ReflectionColour"));
     }
    }
    var exp = go.GetComponent<Explosion>();
    if (exp != null) exp.PlayerOwnerId = pid;
   } catch { }
  }

  // Tectonic Spike Unique, Shatter Bounce Unique, Fire Ball Rare, & Crater Radius Common (+20%/tier AoE)
  public static bool MeteorLandPrefix(MeteorSmash __instance) {
   if (!Plugin.Active || __instance == null) return true;
   var info = (PlayerInfo)MetInfoF.GetValue(__instance);
   int pid = info.playerId;
   var ground = MetHitGroundF.GetValue(__instance) as StickyRoundedRectangle;
   var phy = MetPhyF != null ? MetPhyF.GetValue(__instance) as PlayerPhysics : null;
   if (ground == null || ground.IsDestroyed) ground = phy != null ? phy.getAttachedGround() : null;
   var body = MetBodyF.GetValue(__instance) as PlayerBody;

   // Bigger AoE Common (+20%/tier): emit extra scaled knockback impulse
   Fix aoeMul = PerkRuntime.IncreaseFix(pid, "meteor_aoe");
   if (aoeMul > Fix.One && body != null) {
    Fix extraRad = (Fix)7L * aoeMul;
    PhysicsParent[] hits = new PhysicsParent[16];
    int n = DetPhysics.Get().CircleCastAll(body.position, extraRad, (1 << LayerMask.NameToLayer("Player")) | (1 << LayerMask.NameToLayer("item")), ref hits);
    for (int i = 0; i < n; i++) {
     if (hits[i].fixTrans == null) continue;
     var sc = hits[i].fixTrans.GetComponent<SlimeController>();
     if (sc != null && sc.playerNumber != pid && sc.body != null) {
      Vec2 dir = Vec2.NormalizedSafe(sc.body.position - body.position);
      if (sc.playerPhysics != null && sc.playerPhysics.IsGrounded()) sc.playerPhysics.UnGround(true, false);
      sc.body.externalVelocity += dir * (__instance.playerPushForce * (Fix)0.4);
     }
    }
   }

   // Crushing Impact Rare (+30%/+60%/+90%): vanilla groundForce is already scaled by ApplyStatic;
   // add only a modest directional nudge in smashDir (especially for Aimed Meteor) instead of triple-dipping huge impulses!
   if (PerkRuntime.Has(pid, "meteor_crush") && ground != null && !ground.IsDestroyed && body != null) {
    var gb = ground.GetGroundBody();
    if (gb != null && !gb.IsDestroyed) {
     Vec2 smashDir = Vec2.down;
     if (PerkRuntime.Has(pid, "meteor_aim")) {
      var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
      if (p != null) {
       Vec2 av = Vec2.NormalizedSafe(p.AimVector());
       if (av != Vec2.zero) smashDir = av;
      }
     }
     Fix crushPct = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "meteor_crush") / 100.0);
     gb.velocity += smashDir * ((Fix)2.2 * crushPct);
    }
   }

   // Fire Ball Rare: create an explosion on impact that cannot hurt you (+30% size per tier: 100/130/160%)!
   if (PerkRuntime.Has(pid, "meteor_fireball") && body != null) {
    Fix expScale = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "meteor_fireball") / 100.0);
    PerkRuntime.SpawnExplosion(body.position, expScale, pid, false);
   }

   // Shatter Bounce Unique (mutually exclusive with Tectonic Spike): bounce off the platform you hit (+100% bigger jump) and destroy it!
   if (PerkRuntime.Has(pid, "meteor_bounce") && ground != null && !ground.IsDestroyed && body != null) {
    Vec2 bounceNorm = ground.currentNormal(body.position);
    if (bounceNorm == Vec2.zero) bounceNorm = Vec2.up;
    ground.DropAllAttachedPlayers(pid, __instance.playerPushForce);
    if (phy != null && phy.IsGrounded()) phy.UnGround(true, false);
    body.position = body.position + bounceNorm * (Fix)1.1;
    body.selfImposedVelocity = bounceNorm * (Fix)56L;
    body.externalVelocity = Vec2.zero;
    var rp = ground.GetComponent<ResizablePlatform>();
    if (rp != null) rp.RemovePlatform();
    else Updater.DestroyFix(ground.gameObject);
    if (MetExitNoGroundM != null) MetExitNoGroundM.Invoke(__instance, null);
    return false;
   }

   // Tectonic Spike Unique: MeteorSmash.Dash() attaches ground via physics.AttachToGround (leaving hitGround field null!),
   // so read ground from physics.getAttachedGround() and raycast through the platform to the exact opposite side!
   if (PerkRuntime.Has(pid, "meteor_spike")) {
    if (ground != null && !ground.IsDestroyed && body != null) {
     Fix charged = (Fix)MetTimePassedF.GetValue(__instance);
     Fix ratio = Fix.Clamp(charged / Fix.Max((Fix)0.5, __instance.maxHoldTime), (Fix)0.6, (Fix)2.4);
     Vec2 topNormal = ground.currentNormal(body.position);
     if (topNormal == Vec2.zero) topNormal = Vec2.up;
     Fix distNear = Fix.Zero;
     Fix distFar = Fix.Zero;
     Vec2 farPos;
     if (ground.rr != null && Raycast.RayCastRoundedRect(body.position, -topNormal, ground.rr.GetRoundedRect(), out distNear, out distFar) && distFar > Fix.Zero) {
      farPos = body.position - topNormal * distFar;
     } else {
      Fix hitLocal = phy != null ? phy.LocalPlatformPos : (Fix)MetHitLocalF.GetValue(__instance);
      farPos = ground.PositionFromLocalPlayerPos((hitLocal + (Fix)0.5) % Fix.One, Fix.Zero);
     }
     // Outward normal on opposite side is -topNormal (or ground.currentNormal(farPos))
     Vec2 oppNormal = ground.currentNormal(farPos);
     if (oppNormal == Vec2.zero) oppNormal = -topNormal;
     PerkRuntime.SpawnSpikeAtSurfacePoint(ground, farPos, oppNormal, ratio, pid, true);
     AudioManager.Get().Play("spikeRock");
    }
   }
   return true;
  }

  // ==================== PUSH (12 PERKS) ====================
  static StickyRoundedRectangle GetPlatformPrefab() {
   NamedSprite ns;
   if (Plugin.Native.TryGetValue("Platform", out ns) && ns.associatedGameObject != null) {
    var pt = ns.associatedGameObject.GetComponentInChildren<PlatformTransform>(true);
    if (pt != null && PlatPrefabF != null) return PlatPrefabF.GetValue(pt) as StickyRoundedRectangle;
   }
   return null;
  }

  // Pocket Saucer Unique: if starting Push in mid-air, spawn a small temporary rectangular platform right under you and attach!
  public static void PushEnterPrefix(ControlPlatform __instance) {
   if (!Plugin.Active || __instance == null) return;
   var ab = __instance.GetComponent<Ability>();
   if (ab == null) return;
   var info = ab.GetPlayerInfo();
   int pid = info.playerId;
   if (pid <= 0 || !PerkRuntime.Has(pid, "push_saucer")) return;
   if (info.isGrounded && info.currentlyAttachedGround != null && !info.currentlyAttachedGround.IsDestroyed) return;
   var pref = GetPlatformPrefab();
   if (pref == null) return;
   try {
    Fix rad = info.radius > Fix.Zero ? info.radius : (Fix)0.8;
    Vec2 platPos = info.position - Vec2.up * (rad + (Fix)0.75);
    var srr = FixTransform.InstantiateFixed(pref, platPos);
    if (srr != null) {
     var rp = srr.GetComponent<ResizablePlatform>();
     if (rp != null) rp.ResizePlatform((Fix)2.2, (Fix)0.45, (Fix)0.28, false);
     srr.UpdateBounds();
     Fix lp = srr.LocalPlayerPosFromPos(info.position, rad);
     Vec2 snap = srr.PositionFromLocalPlayerPos(lp, rad);
     info.isGrounded = true;
     info.currentlyAttachedGround = srr;
     info.groundedLocalPosition = lp;
     info.position = snap;
     if (PushInfoF != null) PushInfoF.SetValue(__instance, info);
     var phy = PushPhyF != null ? PushPhyF.GetValue(__instance) as PlayerPhysics : null;
     var body = PushBodyF != null ? PushBodyF.GetValue(__instance) as PlayerBody : null;
     if (body != null) body.position = snap;
     if (phy != null) phy.AttachToGround(srr, snap);
     int cid = __instance.GetInstanceID();
     PushSaucerByCp[cid] = srr;
     PerkRuntime.PocketSaucerRRIds.Add(srr.GetInstanceID());
    }
   } catch (Exception e) { Plugin.Diagnostic("PocketSaucer spawn failed: " + e.Message); }
  }

  public static void PushEnterPostfix(ControlPlatform __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)PushInfoF.GetValue(__instance);
   int pid = info.playerId;
   ApplyStatic(__instance.gameObject, pid, "Push");
   int cid = __instance.GetInstanceID();
   PerkRuntime.PushInvincTimer[cid] = Fix.Zero;
   PushHoldTimeByCp[cid] = Fix.Zero;
   PushLockedRotByCp.Remove(cid);
   PushMagLockRRByCp.Remove(cid);
   PushSteamrollerRRByCp.Remove(cid);

   var phy = PushPhyF.GetValue(__instance) as PlayerPhysics;
   var ground = phy != null ? phy.getAttachedGround() : null;
   if (ground == null || ground.IsDestroyed) {
    StickyRoundedRectangle saucer;
    if (PushSaucerByCp.TryGetValue(cid, out saucer) && saucer != null && !saucer.IsDestroyed) {
     ground = saucer;
     if (phy != null) phy.AttachToGround(saucer, info.position);
    }
   }
   if (ground != null && !ground.IsDestroyed) {
    var gb = ground.GetGroundBody();
    if (gb != null && !gb.IsDestroyed) PushLockedRotByCp[cid] = gb.rotation;
    // Mag-Lock Unique: enemies cannot jump off the platform you are pushing!
    if (PerkRuntime.Has(pid, "push_maglock")) {
     int rrId = ground.GetInstanceID();
     PerkRuntime.MagLockPusherByRR[rrId] = pid;
     PushMagLockRRByCp[cid] = rrId;
    }
    // Crushing Grip Unique: smoothly shrink pushed platform to lowest size using Shrink Ray's ScaleChanger & sound
    // so all attached objects (Spikes, Coils, Engines) automatically reposition cleanly instead of levitating!
    if (PerkRuntime.Has(pid, "push_shrink") && ground.rr != null) {
     if (PerkRuntime.ShrinkScaleChangerPrefab == null) PerkRuntime.CachePrefabs();
     if (PerkRuntime.ShrinkScaleChangerPrefab != null) {
      var sc = FixTransform.InstantiateFixed(PerkRuntime.ShrinkScaleChangerPrefab, Vec2.zero);
      sc.victim = ground.rr;
      sc.multiplier *= (Fix)6L;
      sc.smallNonPlayersMultiplier *= (Fix)6L;
      AudioManager.Get().Play("shrink");
     } else {
      ground.rr.Scale = ground.rr.MinScale;
     }
    }
   }

   // Astral Push Unique: invincible while pushing; max use 5s (+100% CD handled in PerkRuntime)
   if (PerkRuntime.Has(pid, "push_invinc")) {
    PerkRuntime.SetCustomInvulnerable(__instance.GetComponent<PlayerCollision>(), InvulnBits.Push, true);
   }
  }

  public static void PushUpdatePostfix(ControlPlatform __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)PushInfoF.GetValue(__instance);
   int pid = info.playerId;
   int cid = __instance.GetInstanceID();
   Fix dt = GameTime.FixedDeltaTime(pid, __0);

   // Track total Push hold time
   Fix holdT;
   PushHoldTimeByCp.TryGetValue(cid, out holdT);
   holdT += dt;
   PushHoldTimeByCp[cid] = holdT;

   // Astral Push Unique: stop invulnerability after 5s WITHOUT cancelling Push!
   if (PerkRuntime.Has(pid, "push_invinc")) {
    Fix t;
    PerkRuntime.PushInvincTimer.TryGetValue(cid, out t);
    t += dt;
    PerkRuntime.PushInvincTimer[cid] = t;
    Fix maxDur = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "push_invinc"));
    if (t >= maxDur) {
     PerkRuntime.SetCustomInvulnerable(__instance.GetComponent<PlayerCollision>(), InvulnBits.Push, false);
    }
   }

   // Multitask Unique: other abilities continue advancing their cooldowns while using Push!
   if (PerkRuntime.Has(pid, "push_multitask") && info.slimeController != null && dt > Fix.Zero) {
    var sc = info.slimeController;
    var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(sc) as Fix[] : null;
    if (timers != null && sc.abilities != null) {
     for (int s = 0; s < sc.abilities.Count && s < timers.Length; s++) {
      if (s == info.AbilityButtonUsedIndex012 || sc.abilities[s] == null) continue;
      timers[s] += dt;
      if (sc.AbilityReadyIndicators != null && s < sc.AbilityReadyIndicators.Length && sc.AbilityReadyIndicators[s] != null) {
       Fix cd = sc.abilities[s].GetCooldown();
       float prog = cd > Fix.Zero ? Mathf.Clamp01((float)(timers[s] / cd)) : 1f;
       sc.AbilityReadyIndicators[s].SetCooldownProgress(prog);
      }
     }
    }
   }

   var phy = PushPhyF != null ? PushPhyF.GetValue(__instance) as PlayerPhysics : null;
   var ground = phy != null ? phy.getAttachedGround() : null;
   if (ground == null || ground.IsDestroyed) return;
   int rrId = ground.GetInstanceID();

   // Mag-Lock Unique: keep registry fresh
   if (PerkRuntime.Has(pid, "push_maglock")) {
    PerkRuntime.MagLockPusherByRR[rrId] = pid;
    PushMagLockRRByCp[cid] = rrId;
   }

   // Steamroller Unique: pushing a piece of terrain for >= 1s makes it kill other players on touch!
   if (PerkRuntime.Has(pid, "push_steamroller") && holdT >= Fix.One) {
    if (!SteamrollerActivePlats.ContainsKey(rrId)) {
     SteamrollerActivePlats[rrId] = pid;
     PushSteamrollerRRByCp[cid] = rrId;
     var sr = ground.GetComponent<SpriteRenderer>();
     if (sr != null) {
      if (!SteamrollerOrigColor.ContainsKey(rrId)) SteamrollerOrigColor[rrId] = sr.color;
      sr.color = new Color(1f, 0.25f, 0.2f, 1f);
     }
    }
   }

   // Push control perks: Precision Drive (Unique) or Quick Push / Tight Grip / Gyro Stabilizer (Commons)
   var gb = ground.GetGroundBody();
   var player = PushPlayerF != null ? PushPlayerF.GetValue(__instance) as Player : PlayerHandler.Get().GetPlayer(pid);
   if (gb == null || gb.IsDestroyed || player == null) return;

   Fix topSpeed = (Fix)13.5 * PerkRuntime.IncreaseFix(pid, "push_force");
   Vec2 inp = player.InputVector();
   bool hasInp = Vec2.SqrMagnitude(inp) > (Fix)0.04;

   if (PerkRuntime.Has(pid, "push_precision")) {
    // Full control: zero rotation, instant max speed, instant stop, instant 8-way direction change!
    gb.angularVelocity = Fix.Zero;
    Fix lockedRot;
    if (PushLockedRotByCp.TryGetValue(cid, out lockedRot)) gb.rotation = lockedRot;
    gb.velocity = hasInp ? (Vec2.NormalizedSafe(inp) * topSpeed) : Vec2.zero;
    if (ground.rr != null && ground.rr.initHasBeenCalled) {
     int idx = DetPhysics.Get().roundedRects.ColliderIndex(ground.rr.pp.instanceId);
     if (idx >= 0) DetPhysics.Get().roundedRects.physicsBodies[idx].angularVelocity = Fix.Zero;
    }
   } else {
    // Gyro Stabilizer Common (+20%/tier less rotation; >= 100% stops rotation completely)
    double noRotPct = PerkRuntime.Val(pid, "push_no_rot");
    if (noRotPct >= 100.0) {
     gb.angularVelocity = Fix.Zero;
     Fix lockedRot;
     if (PushLockedRotByCp.TryGetValue(cid, out lockedRot)) gb.rotation = lockedRot;
    } else if (noRotPct > 0.0) {
     gb.angularVelocity = gb.angularVelocity * PerkRuntime.FixFromDouble(1.0 - noRotPct / 100.0);
    }

    // Quick Push Common (+20%/tier faster acceleration, never bypassing top speed)
    double accelPct = PerkRuntime.Val(pid, "push_accel");
    if (accelPct > 0.0 && hasInp && dt > Fix.Zero) {
     Vec2 dDir = Vec2.NormalizedSafe(inp);
     Fix curSpd = Vec2.Magnitude(gb.velocity);
     if (curSpd < topSpeed) {
      Fix bonus = (Fix)18L * PerkRuntime.FixFromDouble(accelPct / 100.0) * dt;
      Vec2 nextV = gb.velocity + dDir * bonus;
      Fix nextSpd = Vec2.Magnitude(nextV);
      if (nextSpd > topSpeed && nextSpd > Fix.Zero) nextV = (nextV / nextSpd) * topSpeed;
      gb.velocity = nextV;
     }
    }

    // Tight Grip Common (+20%/tier faster turning / less drift)
    double turnPct = PerkRuntime.Val(pid, "push_turn");
    if (turnPct > 0.0 && dt > Fix.Zero) {
     Fix damp = Fix.Clamp01(PerkRuntime.FixFromDouble(turnPct / 100.0) * (Fix)6.5 * dt);
     if (!hasInp) {
      gb.velocity = Vec2.Lerp(gb.velocity, Vec2.zero, damp);
     } else {
      Vec2 dDir = Vec2.NormalizedSafe(inp);
      Fix spd = Fix.Min(Vec2.Magnitude(gb.velocity), topSpeed);
      gb.velocity = Vec2.Lerp(gb.velocity, dDir * spd, damp);
     }
    }
   }
  }

  public static void PushExitPrefix(ControlPlatform __instance, ref AbilityExitInfo __0) {
   if (!Plugin.Active || __instance == null) return;
   int cid = __instance.GetInstanceID();
   PerkRuntime.SetCustomInvulnerable(__instance.GetComponent<PlayerCollision>(), InvulnBits.Push, false);
   PushHoldTimeByCp.Remove(cid);
   PushLockedRotByCp.Remove(cid);

   // Clear Mag-Lock registration
   int mlRr;
   if (PushMagLockRRByCp.TryGetValue(cid, out mlRr)) {
    PushMagLockRRByCp.Remove(cid);
    PerkRuntime.MagLockPusherByRR.Remove(mlRr);
   }

   // Clear Steamroller lethality & restore color
   int srRr;
   if (PushSteamrollerRRByCp.TryGetValue(cid, out srRr)) {
    PushSteamrollerRRByCp.Remove(cid);
    SteamrollerActivePlats.Remove(srRr);
    Color origC;
    if (SteamrollerOrigColor.TryGetValue(srRr, out origC)) {
     SteamrollerOrigColor.Remove(srRr);
     var allPlats = UObj.FindObjectsOfType<StickyRoundedRectangle>();
     for (int i = 0; i < allPlats.Length; i++) {
      if (allPlats[i] != null && allPlats[i].GetInstanceID() == srRr) {
       var sr = allPlats[i].GetComponent<SpriteRenderer>();
       if (sr != null) sr.color = origC;
       break;
      }
     }
    }
   }

   // Pocket Saucer Unique: releasing Push deletes the temporary saucer platform!
   StickyRoundedRectangle saucer;
   if (PushSaucerByCp.TryGetValue(cid, out saucer)) {
    PushSaucerByCp.Remove(cid);
    if (saucer != null && !saucer.IsDestroyed) {
     PerkRuntime.PocketSaucerRRIds.Remove(saucer.GetInstanceID());
     if (__0.currentlyAttachedGround == saucer) {
      __0.isGrounded = false;
      __0.currentlyAttachedGround = null;
     }
     var phy = PushPhyF != null ? PushPhyF.GetValue(__instance) as PlayerPhysics : null;
     if (phy != null && phy.IsGrounded() && phy.getAttachedGround() == saucer) phy.UnGround(false, false);
     Updater.DestroyFix(saucer.gameObject);
    }
   }
  }

  // ==================== TESLA COIL (4 PERKS — LIVING CONDUIT + TESLA GRID STACKABLE!) ====================
  static int ComputeTeslaCap(int pid) {
   int baseCap = 2 + (int)Math.Round(PerkRuntime.Val(pid, "tesla_extra"));
   return PerkRuntime.Has(pid, "tesla_self_coil") ? Math.Max(1, baseCap - 1) : baseCap;
  }

  public static void TeslaPlacePrefix(PlaceSparkNode __instance, int __0) {
   if (!Plugin.Active || __instance == null || __0 <= 0) return;
   int desiredCap = ComputeTeslaCap(__0);
   var buf = TeslaBufF.GetValue(__instance) as RingBuffer<SimpleSparkNode>;
   if (buf != null && buf.Length != desiredCap) {
    var next = new RingBuffer<SimpleSparkNode>(desiredCap);
    for (int i = 0; i < buf.Length && i < desiredCap; i++) {
     if (buf[i] != null && !buf[i].IsDestroyed) next.Add(buf[i]);
    }
    TeslaBufF.SetValue(__instance, next);
   }
  }

  public static void TeslaPlacePostfix(GameObject __result, int __0) {
   if (!Plugin.Active || __result == null || __0 <= 0) return;
   var node = __result.GetComponent<SimpleSparkNode>();
   if (node == null) return;
   List<SimpleSparkNode> list;
   if (!PerkRuntime.TeslaCoilLists.TryGetValue(__0, out list)) {
    list = new List<SimpleSparkNode>();
    PerkRuntime.TeslaCoilLists[__0] = list;
   }
   list.RemoveAll(x => x == null || x.IsDestroyed);
   list.Add(node);
   int cap = ComputeTeslaCap(__0);
   while (list.Count > cap) list.RemoveAt(0);
   RebuildExtraTeslaBeams(__0);
  }

  static StretchableLightning SpawnWarmupBeam(int pid) {
   var go = FixTransform.InstantiateFixed(PerkRuntime.LightningPrefab, Vec2.zero);
   go.SetActive(false);
   var sl = go.GetComponent<StretchableLightning>();
   if (sl != null) {
    sl.InitLightning(pid);
    PerkRuntime.ExtraBeamWarmupTimers[sl.GetInstanceID()] = (Fix)0.65;
   }
   return sl;
  }

  // Closed-loop electricity across all coils AND player when Living Conduit is owned!
  static void RebuildExtraTeslaBeams(int pid) {
   if (PerkRuntime.LightningPrefab == null) PerkRuntime.CachePrefabs();
   if (PerkRuntime.LightningPrefab == null) return;
   List<StretchableLightning> old;
   if (PerkRuntime.ExtraTeslaBeams.TryGetValue(pid, out old)) {
    for (int i = 0; i < old.Count; i++) if (old[i] != null && !old[i].IsDestroyed) Updater.DestroyFix(old[i].gameObject);
    old.Clear();
   } else {
    old = new List<StretchableLightning>();
    PerkRuntime.ExtraTeslaBeams[pid] = old;
   }
   StretchableLightning oldSelf;
   if (PerkRuntime.SelfTeslaBeams.TryGetValue(pid, out oldSelf) && oldSelf != null && !oldSelf.IsDestroyed) {
    Updater.DestroyFix(oldSelf.gameObject);
    PerkRuntime.SelfTeslaBeams.Remove(pid);
   }
   List<StretchableLightning> oldSelfLoops;
   if (SelfLoopBeams.TryGetValue(pid, out oldSelfLoops)) {
    for (int i = 0; i < oldSelfLoops.Count; i++) if (oldSelfLoops[i] != null && !oldSelfLoops[i].IsDestroyed) Updater.DestroyFix(oldSelfLoops[i].gameObject);
    oldSelfLoops.Clear();
   } else {
    oldSelfLoops = new List<StretchableLightning>();
    SelfLoopBeams[pid] = oldSelfLoops;
   }

   List<SimpleSparkNode> nodes;
   if (!PerkRuntime.TeslaCoilLists.TryGetValue(pid, out nodes)) return;
   nodes.RemoveAll(x => x == null || x.IsDestroyed);
   if (nodes.Count == 0) return;

   bool playedLoad = false;
   if (PerkRuntime.Has(pid, "tesla_self_coil")) {
    if (nodes.Count == 1) {
     var sl = SpawnWarmupBeam(pid);
     if (sl != null) { oldSelfLoops.Add(sl); playedLoad = true; }
    } else {
     for (int i = 0; i < nodes.Count - 1; i++) {
      var a = nodes[i];
      var b = nodes[i + 1];
      if (a.childNode == b || b.childNode == a) continue;
      var sl = SpawnWarmupBeam(pid);
      if (sl != null) { old.Add(sl); playedLoad = true; }
     }
     var slFirst = SpawnWarmupBeam(pid);
     if (slFirst != null) { oldSelfLoops.Add(slFirst); playedLoad = true; }
     var slLast = SpawnWarmupBeam(pid);
     if (slLast != null) { oldSelfLoops.Add(slLast); playedLoad = true; }
    }
    if (playedLoad) AudioManager.Get().Play("loadLightning");
    return;
   }

   if (nodes.Count >= 3) {
    for (int i = 0; i < nodes.Count; i++) {
     var a = nodes[i];
     var b = nodes[(i + 1) % nodes.Count];
     if (a.childNode == b || b.childNode == a) continue;
     var sl = SpawnWarmupBeam(pid);
     if (sl != null) { old.Add(sl); playedLoad = true; }
    }
    if (playedLoad) AudioManager.Get().Play("loadLightning");
   }
  }

  // Living Conduit Unique (Tesla) + Home Spikes Unique (own spikes safe) + Hot Blob Unique (forming platform kills enemies)!
  public static bool TeslaSelfImmunePrefix(PlayerCollision __instance, CollisionInformation __0, ref bool __result) {
   if (!Plugin.Active || __instance == null || __0.colliderPP.fixTrans == null) return true;
   int pid = __instance.GetPlayerId();

   // Home Spikes Unique: immune to your own spikes!
   var spike = __0.colliderPP.fixTrans.GetComponent<SpikeAttack>();
   if (spike != null) {
    int spOwner;
    if (PerkRuntime.SpikeOwnerById.TryGetValue(spike.GetInstanceID(), out spOwner) && spOwner == pid && PerkRuntime.Has(pid, "spike_safe")) {
     __result = false;
     return false;
    }
   }

   // Hot Blob, Steamroller (Push), & Lethal Clone (Duplicator): touching lethal terrain kills enemies!
   var srr = __0.colliderPP.fixTrans.GetComponent<StickyRoundedRectangle>();
   if (srr != null) {
    int rrId = srr.GetInstanceID();
    int lethalOwner = 0;
    int tmpOwner;
    if (PerkRuntime.FormingHotPlatforms.TryGetValue(rrId, out tmpOwner) && tmpOwner > 0) lethalOwner = tmpOwner;
    else if (SteamrollerActivePlats.TryGetValue(rrId, out tmpOwner) && tmpOwner > 0) lethalOwner = tmpOwner;
    else if (PerkRuntime.DuplicatedPlatformOwnerByRR.TryGetValue(rrId, out tmpOwner) && tmpOwner > 0 && PerkRuntime.Has(tmpOwner, "dupe_lethal")) lethalOwner = tmpOwner;
    if (lethalOwner > 0 && lethalOwner != pid && PerkRuntime.AreEnemies(lethalOwner, pid)) {
     if (!__instance.IsInvulnerable) {
      __result = __instance.killPlayer(lethalOwner, true, false, CauseOfDeath.Other);
      return false;
     }
    }
   }

   if (!__0.colliderPP.fixTrans.CompareTag("ChainLightning")) return true;
   var sl = __0.colliderPP.fixTrans.GetComponent<StretchableLightning>();
   var exp = __0.colliderPP.fixTrans.GetComponent<Explosion>();
   int owner = sl != null ? sl.GetPlayerId() : (exp != null ? exp.PlayerOwnerId : -1);
   if (owner != pid) return true;

   // Living Conduit Unique: immune to your own electricity!
   if (PerkRuntime.Has(pid, "tesla_self_coil")) {
    __result = false;
    return false;
   }

   // Tesla Portal Unique: instead of dying to your own electricity, teleport to the ground of the further connected Tesla Coil!
   if (PerkRuntime.Has(pid, "tesla_portal")) {
    if (PerkRuntime.TeslaPortalImmunity.ContainsKey(pid)) {
     __result = false;
     return false;
    }
    SimpleSparkNode coilA = null;
    SimpleSparkNode coilB = null;
    if (sl != null) {
     SimpleSparkNode[] pair;
     if (ExtraBeamEndpoints.TryGetValue(sl.GetInstanceID(), out pair) && pair != null && pair.Length >= 2) {
      coilA = pair[0];
      coilB = pair[1];
     } else {
      var allNodes = UObj.FindObjectsOfType<SimpleSparkNode>();
      for (int i = 0; i < allNodes.Length; i++) {
       var n = allNodes[i];
       if (n == null || n.IsDestroyed) continue;
       var lb = NodeLineBoxF != null ? NodeLineBoxF.GetValue(n) as DPhysicsBox : null;
       if (lb != null && lb.gameObject == sl.gameObject) {
        coilA = n;
        coilB = n.childNode;
        break;
       }
      }
     }
    }
    if ((coilA == null || coilA.IsDestroyed) || (coilB == null || coilB.IsDestroyed)) {
     List<SimpleSparkNode> pList;
     if (PerkRuntime.TeslaCoilLists.TryGetValue(pid, out pList) && pList != null) {
      pList.RemoveAll(x => x == null || x.IsDestroyed);
      if (pList.Count >= 2) { coilA = pList[0]; coilB = pList[pList.Count - 1]; }
      else if (pList.Count == 1) { coilA = pList[0]; coilB = pList[0]; }
     }
    }
    SimpleSparkNode destCoil = null;
    var ftSelf = __instance.GetComponent<FixTransform>();
    Vec2 myPos = ftSelf != null ? ftSelf.position : Vec2.zero;
    if (coilA != null && !coilA.IsDestroyed && coilB != null && !coilB.IsDestroyed) {
     Fix dA = Vec2.SqrMagnitude(NodeOrbWorldPos(coilA) - myPos);
     Fix dB = Vec2.SqrMagnitude(NodeOrbWorldPos(coilB) - myPos);
     destCoil = dA >= dB ? coilA : coilB;
    } else if (coilA != null && !coilA.IsDestroyed) destCoil = coilA;
    else if (coilB != null && !coilB.IsDestroyed) destCoil = coilB;

    if (destCoil != null && !destCoil.IsDestroyed) {
     var destSrr = NodeSrrF != null ? NodeSrrF.GetValue(destCoil) as StickyRoundedRectangle : null;
     var phy = __instance.GetComponent<PlayerPhysics>();
     var pb = PerkRuntime.PlayerColBodyField != null ? PerkRuntime.PlayerColBodyField.GetValue(__instance) as PlayerBody : __instance.GetComponent<PlayerBody>();
     Fix pRad = phy != null ? phy.radius : (Fix)0.85;
     Vec2 destPos = (destSrr != null && !destSrr.IsDestroyed)
      ? destSrr.PositionFromLocalPlayerPos(destCoil.LocalPlatformPosition, pRad)
      : NodeOrbWorldPos(destCoil);
     if (pb != null) {
      pb.position = destPos;
      pb.selfImposedVelocity = Vec2.zero;
      pb.externalVelocity = Vec2.zero;
     }
     if (ftSelf != null) { ftSelf.position = destPos; ftSelf.SyncTransform(); }
     var bb = __instance.GetComponent<BoplBody>();
     if (bb != null) { bb.position = destPos; bb.velocity = Vec2.zero; }
     if (phy != null && destSrr != null && !destSrr.IsDestroyed) {
      phy.AttachToGround(destSrr, destPos);
      phy.AlignToGround();
     }
     PerkRuntime.TeslaPortalImmunity[pid] = (Fix)0.45;
     try { AudioManager.Get().Play("swap"); } catch { }
    }
    __result = false;
    return false;
   }
   return true;
  }

  // ==================== MAGNET GUN (9 PERKS) ====================
  public static void MagnetEnterPostfix(MagnetGun __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)MagInfoF.GetValue(__instance);
   ApplyStatic(__instance.gameObject, info.playerId, "Magnet Gun");
   int mid = __instance.GetInstanceID();
   PerkRuntime.MagnetHoldTimer[mid] = Fix.Zero;
   MagnetPrinterTimers[mid] = Fix.Zero;
  }

  // Magnetic Surge Rare & Ammo Printer Rare (while holding a projectile, shoot a copy every 1.0/0.66/0.33s)!
  public static void MagnetUpdatePostfix(MagnetGun __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)MagInfoF.GetValue(__instance);
   int pid = info.playerId;
   int mid = __instance.GetInstanceID();
   Fix dt = GameTime.FixedDeltaTime(pid, __0);

   // Ammo Printer Rare: while holding a projectile/item, shoot a copy every 1.0s / 0.66s / 0.33s!
   double printIntervalSec = PerkRuntime.Val(pid, "magnet_printer");
   if (printIntervalSec > 0.0 && dt > Fix.Zero) {
    var held = MagHeldItemF != null ? MagHeldItemF.GetValue(__instance) as BoplBody : null;
    bool isPrintable = held != null && !held.IsDestroyed &&
     held.GetComponent<SlimeController>() == null &&
     held.GetComponent<BounceBall>() == null &&
     (held.GetComponent<Projectile>() != null || held.GetComponent<Item>() != null || held.GetComponent<Boulder>() != null);
    if (isPrintable) {
     Fix pt;
     MagnetPrinterTimers.TryGetValue(mid, out pt);
     pt += dt;
     Fix interval = PerkRuntime.FixFromDouble(printIntervalSec);
     if (pt >= interval) {
      pt -= interval;
      Vec2 dir = Vec2.NormalizedSafe((Vec2)MagInputF.GetValue(__instance));
      if (dir == Vec2.zero) {
       var pl = MagPlayerF != null ? MagPlayerF.GetValue(__instance) as Player : PlayerHandler.Get().GetPlayer(pid);
       if (pl != null) dir = Vec2.NormalizedSafe(pl.AimVector());
      }
      if (dir == Vec2.zero) dir = Vec2.right;
      Vec2 spawnPos = held.position + dir * (Fix.Max(Fix.One, held.Scale) * (Fix)1.6);
      var copyGo = ShootDuplicator.DuplicateObject(spawnPos, held.gameObject, 1200);
      var cb = copyGo != null ? copyGo.GetComponent<BoplBody>() : null;
      if (cb != null) {
       Fix fireSpd = (Fix)26L * PerkRuntime.IncreaseFix(pid, "magnet_throw");
       cb.StartVelocity = dir * fireSpd;
       ManualInitCollider(copyGo);
       cb.velocity = dir * fireSpd;
       cb.up = dir;
       cb.Scale = held.Scale;
       var it = cb.GetComponent<Item>();
       if (it != null) it.OwnerId = pid;
       var pr = cb.GetComponent<Projectile>();
       if (pr != null) { pr.SetPlayerId(pid); pr.DelayedEnableHurtOwner((Fix)0.22); }
       var gr = cb.GetComponent<Grenade>();
       if (gr != null) { gr.Initialize(null); gr.hasBeenThrown = true; gr.DelayedEnableHurtOwner((Fix)0.22); }
       var cm = cb.GetComponent<Missile>();
       if (cm != null) {
        PerkRuntime.MissileOwnerSafeUntilTick[cm.GetInstanceID()] = Updater.SimulationTicks + 14;
       }
      }
     }
     MagnetPrinterTimers[mid] = pt;
    } else {
     MagnetPrinterTimers[mid] = Fix.Zero;
    }
   }

   if (!PerkRuntime.Has(pid, "magnet_surge")) return;
   var body = MagBodyF.GetValue(__instance) as PlayerBody;
   var phy = MagPhyF.GetValue(__instance) as PlayerPhysics;
   if (body == null || phy == null) return;
   Vec2 surgeDir = Vec2.NormalizedSafe((Vec2)MagInputF.GetValue(__instance));
   if (surgeDir == Vec2.zero) return;

   Fix t;
   PerkRuntime.MagnetHoldTimer.TryGetValue(mid, out t);
   t += dt;
   PerkRuntime.MagnetHoldTimer[mid] = t;

   double baseRatio = PerkRuntime.Val(pid, "magnet_surge") / 100.0; // 0.20, 0.45, 0.70
   double mult = Math.Min(2.0, baseRatio * (1.0 + (double)t * 0.85)); // capped at 2.0x walk speed (per Q30!)
   if (phy.IsGrounded() && surgeDir.y > (Fix)0.25) phy.UnGround(true, false);
   Fix spd = phy.Speed * PerkRuntime.FixFromDouble(mult);
   body.selfImposedVelocity = surgeDir * spd;
  }

  static BoplBody magnetFiringBody;
  static int magnetFiringOwner;

  public static void MagnetFirePrefix(MagnetGun __instance) {
   magnetFiringBody = null;
   magnetFiringOwner = -1;
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)MagInfoF.GetValue(__instance);
   magnetFiringOwner = info.playerId;
   magnetFiringBody = MagHeldItemF.GetValue(__instance) as BoplBody;
  }

  // Split Launcher Rare (+1/+2/+3 copies on fire) & Supercharge Catch Rare (+1/+2/+3 size & +50% speed!)
  public static void MagnetFirePostfix(MagnetGun __instance, Vec2 __0) {
   var fired = magnetFiringBody;
   int pid = magnetFiringOwner;
   magnetFiringBody = null;
   magnetFiringOwner = -1;
   if (!Plugin.Active || fired == null || fired.IsDestroyed || pid <= 0) return;

   int superStages = (int)Math.Round(PerkRuntime.Val(pid, "magnet_supercharge"));
   if (superStages > 0) {
    fired.Scale = Fix.Clamp(fired.Scale + PerkRuntime.GrowthStageDelta(superStages), (Fix)0.3, (Fix)3L);
    fired.velocity = fired.velocity * (Fix)1.5;
   }

   int dupes = (int)Math.Round(PerkRuntime.Val(pid, "magnet_dupe"));
   if (dupes > 0) {
    Fix spd = Vec2.Magnitude(fired.velocity);
    Vec2 dir = spd > (Fix)0.01 ? (fired.velocity / spd) : Vec2.NormalizedSafe(__0);
    Vec2[] dirs = PerkRuntime.BuildFanDirections(dir, dupes, 12.0);
    var origMis = fired.GetComponent<Missile>();
    int misGroupId = 0;
    int misSafeUntil = Updater.SimulationTicks + 35;
    int ownerSafeUntil = Updater.SimulationTicks + 14;
    if (origMis != null) {
     misGroupId = ++PerkRuntime.NextMissileSiblingGroup;
     int omid = origMis.GetInstanceID();
     PerkRuntime.MissileSiblingGroup[omid] = misGroupId;
     PerkRuntime.MissileSiblingSafeUntilTick[omid] = misSafeUntil;
     PerkRuntime.MissileOwnerSafeUntilTick[omid] = ownerSafeUntil;
    }
    Fix sep = origMis != null ? ((Fix)1.8 * Fix.Max(Fix.One, fired.Scale)) : (Fix)1.2;
    for (int i = 1; i < dirs.Length; i++) {
     var copyGo = ShootDuplicator.DuplicateObject(fired.position + dirs[i] * sep, fired.gameObject, 1200);
     var cb = copyGo != null ? copyGo.GetComponent<BoplBody>() : null;
     if (cb != null) {
      cb.velocity = dirs[i] * spd;
      cb.Scale = fired.Scale;
      var it = cb.GetComponent<Item>();
      if (it != null) it.OwnerId = pid;
      if (origMis != null) {
       var cm = cb.GetComponent<Missile>();
       if (cm != null) {
        int cmid = cm.GetInstanceID();
        PerkRuntime.MissileSiblingGroup[cmid] = misGroupId;
        PerkRuntime.MissileSiblingSafeUntilTick[cmid] = misSafeUntil;
        PerkRuntime.MissileOwnerSafeUntilTick[cmid] = ownerSafeUntil;
        cb.up = dirs[i];
        double turnMul = PerkMath.TurnRateMultiplier(PerkRuntime.Val(pid, "missile_turn"));
        WeaponPerks_Projectiles.RegisterActiveMissile(pid, cm, cb, (Fix)5.5 * PerkRuntime.FixFromDouble(turnMul));
       }
      }
     }
    }
   }
  }

  // ==================== CENTRALIZED DETERMINISTIC ARENA TICK ====================
  public static void TickArenaPerks(Fix dt) {
   if (GameTime.IsTimeStopped()) return;
   TickSpikes(dt);
   TickBlackHoles(dt);
   TickTeslaCoils(dt);
   TickRevivalCloneBeacons(dt);
   TickLethalPlatforms();
  }

  // Clone Beacon Rare (Revival): placed Revival spawns a full-weapon clone every 15s / 10s / 5s without consuming the Revival!
  static void TickRevivalCloneBeacons(Fix dt) {
   var ph = PlayerHandler.Get();
   if (ph == null) return;
   var plist = ph.PlayerList();
   for (int i = 0; i < plist.Count; i++) {
    var p = plist[i];
    if (p == null || !p.IsAlive || p.RespawnPositions == null || p.RespawnPositions.Count == 0) continue;
    double intervalSec = PerkRuntime.Val(p.Id, "revive_clone_gen");
    if (intervalSec <= 0.0) continue;
    Fix interval = PerkRuntime.FixFromDouble(intervalSec);
    for (int j = 0; j < p.RespawnPositions.Count; j++) {
     var ind = p.RespawnPositions[j];
     if (ind == null || ind.IsDestroyed || !ind.gameObject.activeInHierarchy) continue;
     int indId = ind.GetInstanceID();
     Fix cur;
     PerkRuntime.ReviveCloneGenTimers.TryGetValue(indId, out cur);
     cur += dt;
     if (cur >= interval) {
      cur -= interval;
      if (p.playersAndClonesStillAlive < Constants.MaxClones + 1) {
       SlimeController templateSc = null;
       var allSlimes = Resources.FindObjectsOfTypeAll<SlimeController>();
       for (int s = 0; s < allSlimes.Length; s++) {
        var cand = allSlimes[s];
        if (cand == null || cand.IsDestroyed || !cand.gameObject.scene.IsValid() || cand.playerNumber != p.Id) continue;
        if (PerkRuntime.ActiveDecoySlimes.Contains(cand.GetInstanceID())) continue;
        templateSc = cand;
        if (cand.gameObject.activeInHierarchy) break;
       }
       var col = templateSc != null ? templateSc.GetPlayerCollision() : null;
       if (col != null) {
        var indFt = ind.GetComponent<FixTransform>();
        Vec2 spawnPos = indFt != null ? indFt.position : new Vec2(PerkRuntime.FixFromDouble(ind.transform.position.x), PerkRuntime.FixFromDouble(ind.transform.position.y));
        var clone = col.SpawnClone(p, templateSc, spawnPos);
        if (clone != null) {
         clone.isAbilitylessClone = true;
         clone.ReSpawn(spawnPos);
         clone.Spawn();
         clone.PopIntoAir(Vec2.up);
        }
       }
      }
     }
     PerkRuntime.ReviveCloneGenTimers[indId] = cur;
    }
   }
  }

  // Hot Blob (Platform), Steamroller (Push), & Lethal Clone (Duplicator): actively check for enemies touching lethal terrain!
  static void TickLethalPlatforms() {
   bool anyLethalDupe = false;
   if (PerkRuntime.DuplicatedPlatformOwnerByRR.Count > 0) {
    foreach (var kv in PerkRuntime.DuplicatedPlatformOwnerByRR) {
     if (PerkRuntime.Has(kv.Value, "dupe_lethal")) { anyLethalDupe = true; break; }
    }
   }
   if (PerkRuntime.FormingHotPlatforms.Count == 0 && SteamrollerActivePlats.Count == 0 && !anyLethalDupe) return;
   var plats = UObj.FindObjectsOfType<StickyRoundedRectangle>();
   var cols = UObj.FindObjectsOfType<PlayerCollision>();
   for (int i = 0; i < plats.Length; i++) {
    var srr = plats[i];
    if (srr == null || srr.IsDestroyed || !srr.gameObject.activeInHierarchy || srr.rr == null) continue;
    int rrId = srr.GetInstanceID();
    int lethalOwner = 0;
    int tmp;
    if (PerkRuntime.FormingHotPlatforms.TryGetValue(rrId, out tmp) && tmp > 0) lethalOwner = tmp;
    else if (SteamrollerActivePlats.TryGetValue(rrId, out tmp) && tmp > 0) lethalOwner = tmp;
    else if (anyLethalDupe && PerkRuntime.DuplicatedPlatformOwnerByRR.TryGetValue(rrId, out tmp) && tmp > 0 && PerkRuntime.Has(tmp, "dupe_lethal")) lethalOwner = tmp;
    if (lethalOwner <= 0) continue;
    for (int j = 0; j < cols.Length; j++) {
     var col = cols[j];
     if (col == null || col.IsDestroyed || !col.gameObject.activeInHierarchy || col.IsInvulnerable) continue;
     int vicPid = col.GetPlayerId();
     if (vicPid <= 0 || vicPid == lethalOwner || !PerkRuntime.AreEnemies(lethalOwner, vicPid)) continue;
     var pb = PerkRuntime.PlayerColBodyField != null ? PerkRuntime.PlayerColBodyField.GetValue(col) as PlayerBody : null;
     var ft = col.GetComponent<FixTransform>();
     Vec2 pPos = pb != null ? pb.position : (ft != null ? ft.position : Vec2.zero);
     var phy = col.GetComponent<PlayerPhysics>();
     bool attached = phy != null && phy.IsGrounded() && phy.getAttachedGround() == srr;
     Fix rad = phy != null ? phy.radius : (Fix)0.9;
     Vec2 closest = srr.GetClosestPoint(pPos);
     if (attached || Vec2.SqrMagnitude(pPos - closest) <= (rad + (Fix)0.35) * (rad + (Fix)0.35)) {
      col.killPlayer(lethalOwner, true, false, CauseOfDeath.Other);
     }
    }
   }
  }

  // Parting Shot Unique (renamed Boomerang Spike): trigger whenever a Spike is deleted (including by hitting the Spike cap or platform death)!
  public static void DestroyFixGoPrefix(GameObject __0) {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting || __0 == null) return;
   var sp = __0.GetComponent<SpikeAttack>();
   if (sp != null) TryTriggerPartingShot(sp);
  }

  public static void DestroyFixMbPrefix(MonoBehaviour __0) {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting || __0 == null) return;
   var sp = __0 as SpikeAttack;
   if (sp == null) sp = __0.GetComponent<SpikeAttack>();
   if (sp != null) TryTriggerPartingShot(sp);
  }

  static void TryTriggerPartingShot(SpikeAttack sp) {
   if (sp == null) return;
   int sid = sp.GetInstanceID();
   int owner;
   if (!PerkRuntime.SpikeOwnerById.TryGetValue(sid, out owner) || owner <= 0) return;
   if (!PerkRuntime.Has(owner, "spike_boomerang")) return;
   if (!TriggeredPartingShots.Add(sid)) return;
   var ft = SpikeFtF != null ? SpikeFtF.GetValue(sp) as FixTransform : sp.GetComponent<FixTransform>();
   Vec2 pos = ft != null ? ft.position : new Vec2(PerkRuntime.FixFromDouble(sp.transform.position.x), PerkRuntime.FixFromDouble(sp.transform.position.y));
   Vec2 targetPos; SlimeController sc;
   Vec2 dir = Vec2.up;
   if (PerkRuntime.FindNearestEnemy(owner, pos, out targetPos, out sc)) {
    dir = Vec2.NormalizedSafe(targetPos - pos);
   }
   if (PerkRuntime.ArrowPrefab == null) PerkRuntime.CachePrefabs();
   if (PerkRuntime.ArrowPrefab != null) {
    var proj = FixTransform.InstantiateFixed(PerkRuntime.ArrowPrefab, pos);
    proj.velocity = dir * (Fix)28L;
    proj.up = dir;
    proj.Scale = (Fix)1.6;
    var pComp = proj.GetComponent<Projectile>();
    if (pComp != null) { pComp.SetPlayerId(owner); pComp.canHurtOwner = false; }
    PerkRuntime.HomingObjects.Add(new HomingEntry { Body = proj, OwnerId = owner, TurnRate = (Fix)6L, MinSpeed = (Fix)22L, MaxLife = (Fix)5L });
   }
  }

  static void TickSpikes(Fix dt) {
   var spikes = UObj.FindObjectsOfType<SpikeAttack>();
   for (int i = 0; i < spikes.Length; i++) {
    var sp = spikes[i];
    if (sp == null || sp.IsDestroyed || !sp.gameObject.activeInHierarchy) continue;
    int sid = sp.GetInstanceID();
    int owner;
    if (!PerkRuntime.SpikeOwnerById.TryGetValue(sid, out owner)) continue;
    Fix age;
    PerkRuntime.SpikeAgeById.TryGetValue(sid, out age);
    age += dt;
    PerkRuntime.SpikeAgeById[sid] = age;

    var srr = SpikeAttGroundF.GetValue(sp) as StickyRoundedRectangle;
    var ft = SpikeFtF.GetValue(sp) as FixTransform;
    var hb = SpikeHbF.GetValue(sp) as DPhysicsBox;

    // Parting Shot: if carrying platform was destroyed or fell near water, destroy the spike (which triggers TryTriggerPartingShot cleanly!)
    if (PerkRuntime.Has(owner, "spike_boomerang") && ft != null) {
     bool platGone = srr == null || srr.IsDestroyed || (srr.rr != null && srr.rr.position.y < SceneBounds.WaterHeight + (Fix)2L);
     if (platGone) {
      Updater.DestroyFix(sp.gameObject);
      continue;
     }
    }

    if (srr == null || srr.IsDestroyed || ft == null) continue;

    // Javelin Spike Unique: once emerged (age >= 0.22s), detach and shoot straight perpendicular to its surface!
    if (PerkRuntime.Has(owner, "spike_javelin") && !JavelinDetachedIds.Contains(sid) && !JavelinLandedIds.Contains(sid) && age >= (Fix)0.22) {
     JavelinDetachedIds.Add(sid);
     Vec2 outDir = Vec2.NormalizedSafe(-ft.up);
     if (outDir == Vec2.zero) outDir = Vec2.up;
     SpikeAttGroundF.SetValue(sp, null);
     FlyingJavelins.Add(new JavelinSpikeEntry {
      Spike = sp,
      Ft = ft,
      Hb = hb,
      OwnerId = owner,
      Pos = ft.position,
      Dir = outDir,
      Speed = (Fix)28L,
      Scale = hb != null ? hb.Scale : Fix.One,
      SourcePlatGoId = srr.gameObject.GetInstanceID(),
      Age = Fix.Zero,
      ExceededCap = false
     });
     continue;
    }

    // Orbiting Spike Unique: 5s after spawning, move clockwise around platform!
    // Must update LocalPlatformPosition backing field, ft.up (-outNormal), UpdateRelativeOrientation(), and RepositionOnParent()!
    if (PerkRuntime.Has(owner, "spike_orbit") && age >= PerkRuntime.FixFromDouble(PerkRuntime.Val(owner, "spike_orbit"))) {
     Fix circum = Fix.Max((Fix)4L, srr.Circumference());
     Fix nextLocal = (sp.LocalPlatformPosition + (Fix)4.5 * dt / circum) % Fix.One;
     if (SpikeLocalPosBackingF != null) SpikeLocalPosBackingF.SetValue(sp, nextLocal);
     Vec2 pos = srr.PositionFromLocalPlayerPos(nextLocal, Fix.Zero);
     Vec2 outNormal = srr.currentNormal(pos);
     if (outNormal != Vec2.zero) ft.up = -outNormal;
     sp.UpdateRelativeOrientation();
     sp.RepositionOnParent();
    }

    // Hidden Trap Unique: retract after 2s, snap back out when an enemy gets close!
    if (PerkRuntime.Has(owner, "spike_hidden") && hb != null && age >= PerkRuntime.FixFromDouble(PerkRuntime.Val(owner, "spike_hidden"))) {
     Vec2 enemyPos; SlimeController sc;
     bool enemyNear = PerkRuntime.FindNearestEnemy(owner, hb.position, out enemyPos, out sc) && Vec2.SqrMagnitude(enemyPos - hb.position) < (Fix)42L;
     bool retracted;
     PerkRuntime.SpikeHiddenRetracted.TryGetValue(sid, out retracted);
     if (enemyNear && retracted) {
      PerkRuntime.SpikeHiddenRetracted[sid] = false;
      hb.enabled = true;
      var sr = sp.GetComponent<SpriteRenderer>();
      if (sr != null) sr.enabled = true;
     } else if (!enemyNear && !retracted) {
      PerkRuntime.SpikeHiddenRetracted[sid] = true;
      hb.enabled = false;
      var sr = sp.GetComponent<SpriteRenderer>();
      if (sr != null) sr.enabled = false;
     }
    }

    // Chain Spikes Rare fallback check using hitbox world position & GameObject ID so same platform is NEVER hit
    int chainLeft;
    if (hb != null && PerkRuntime.SpikeChainRemaining.TryGetValue(sid, out chainLeft) && chainLeft > 0) {
     PhysicsParent[] hits = new PhysicsParent[6];
     int n = DetPhysics.Get().circleCastRoundedRect(hb.position, (Fix)1.8, ref hits);
     HashSet<int> visited;
     PerkRuntime.SpikeVisitedPlatforms.TryGetValue(sid, out visited);
     if (visited == null) { visited = new HashSet<int>(); visited.Add(srr.gameObject.GetInstanceID()); PerkRuntime.SpikeVisitedPlatforms[sid] = visited; }
     for (int k = 0; k < n; k++) {
      if (hits[k].fixTrans == null) continue;
      var other = hits[k].fixTrans.GetComponent<StickyRoundedRectangle>();
      if (other == null || other.IsDestroyed || other == srr || other.gameObject.GetInstanceID() == srr.gameObject.GetInstanceID()) continue;
      if (!visited.Add(other.gameObject.GetInstanceID())) continue;
      SpawnChainSpike(sid, owner, other, visited, chainLeft, ft.Scale);
      break;
     }
    }
   }

   // Tick flying Javelin Spikes
   if (FlyingJavelins.Count > 0) {
    int wallMask = 1 << LayerMask.NameToLayer("wall");
    for (int i = FlyingJavelins.Count - 1; i >= 0; i--) {
     var jv = FlyingJavelins[i];
     if (jv.Spike == null || jv.Spike.IsDestroyed || jv.Ft == null || !jv.Spike.gameObject.activeInHierarchy) {
      FlyingJavelins.RemoveAt(i);
      continue;
     }
     jv.Age += dt;
     Fix stepDist = jv.Speed * dt;
     // Raycast ahead for terrain impact
     bool stuckNow = false;
     if (jv.Age >= (Fix)0.06) {
      var hit = DetPhysics.Get().RaycastToClosest(jv.Pos, jv.Dir, stepDist + (Fix)0.75, wallMask);
      if ((bool)hit && hit.pp.fixTrans != null) {
       var hitPlat = hit.pp.fixTrans.GetComponent<StickyRoundedRectangle>();
       bool sameSrc = hitPlat != null && hitPlat.gameObject.GetInstanceID() == jv.SourcePlatGoId && jv.Age < (Fix)0.18;
       if (hitPlat != null && !hitPlat.IsDestroyed && !sameSrc) {
        if (!jv.ExceededCap) {
         Vec2 hitPt = hit.nearPos;
         Vec2 outNorm = hitPlat.currentNormal(hitPt);
         if (outNorm == Vec2.zero) outNorm = -jv.Dir;
         var landed = PerkRuntime.SpawnSpikeAtSurfacePoint(hitPlat, hitPt, outNorm, jv.Scale, jv.OwnerId, false);
         if (landed != null) {
          int lid = landed.GetInstanceID();
          JavelinLandedIds.Add(lid);
          List<SpikeAttack> pList;
          if (PlayerSpikeLists.TryGetValue(jv.OwnerId, out pList)) {
           int idx = pList.IndexOf(jv.Spike);
           if (idx >= 0) pList[idx] = landed;
           else pList.Add(landed);
          }
         }
         // Suppress Parting Shot when transferring flying spike to landed spike!
         TriggeredPartingShots.Add(jv.Spike.GetInstanceID());
         Updater.DestroyFix(jv.Spike.gameObject);
         FlyingJavelins.RemoveAt(i);
         stuckNow = true;
        }
       }
      }
     }
     if (stuckNow) continue;
     jv.Pos += jv.Dir * stepDist;
     jv.Ft.position = jv.Pos;
     jv.Ft.up = -jv.Dir;
     jv.Ft.SyncTransform();
     if (jv.Hb != null) jv.Hb.UpdatePhysicsPositions();
     // Out of bounds / lifetime cleanup
     if (jv.Age > (Fix)6L || jv.Pos.x < SceneBounds.BlastZone_XMin - (Fix)8L || jv.Pos.x > SceneBounds.BlastZone_XMax + (Fix)8L || jv.Pos.y < SceneBounds.WaterHeight - (Fix)6L || jv.Pos.y > SceneBounds.BlastZone_YMax + (Fix)8L) {
      Updater.DestroyFix(jv.Spike.gameObject);
      FlyingJavelins.RemoveAt(i);
     }
    }
   }
  }

  static void TickBlackHoles(Fix dt) {
   var bhs = UObj.FindObjectsOfType<BlackHole>();
   for (int i = 0; i < bhs.Length; i++) {
    var bh = bhs[i];
    if (bh == null || bh.IsDestroyed || !bh.gameObject.activeInHierarchy || bh.dCircle == null) continue;
    int pid = bh.OwnerId;
    if (pid <= 0) continue;

    // Enforce White Hole sign unconditionally (prevents Growth Ray / Void Echo / 0-startingMass from turning it back into a Black Hole!)
    bool isWhiteHole = PerkRuntime.Has(pid, "bh_white_hole");
    if (isWhiteHole && bh.GetMass() >= Fix.Zero) {
     Fix baseM = Fix.Max(Fix.Abs(bh.GetMass()), Fix.Max(Fix.Abs(bh.startingMass), (Fix)10L));
     bh.SetMass(-baseM);
    }

    // Expanding Horizon Unique: slowly grows bigger over time (works for BOTH Black Hole and White Hole!)
    if (PerkRuntime.Has(pid, "bh_grow")) {
     Fix m = bh.GetMass();
     Fix sign = (isWhiteHole || m < Fix.Zero) ? -Fix.One : Fix.One;
     Fix absM = Fix.Abs(m);
     if (absM < (Fix)900L) {
      Fix rate = Fix.Max((Fix)18L, Fix.Abs(bh.startingMass) * (Fix)0.15);
      bh.GrowIncrementally(sign * rate * dt);
      if (BhPrevTargetSizeF != null && BhTargetSizeF != null) {
       BhPrevTargetSizeF.SetValue(bh, BhTargetSizeF.GetValue(bh));
      }
     }
    }

    // Wandering Void Unique: moves around the map randomly!
    if (PerkRuntime.Has(pid, "bh_wander")) {
     int bid = bh.GetInstanceID();
     Fix t;
     PerkRuntime.BlackHoleWanderTimer.TryGetValue(bid, out t);
     t -= dt;
     Vec2 wp;
     if (t <= Fix.Zero || !PerkRuntime.BlackHoleWanderTarget.TryGetValue(bid, out wp) || Vec2.SqrMagnitude(wp - bh.dCircle.position) < (Fix)4L) {
      wp = new Vec2(Updater.RandomFix((Fix)(-28L), (Fix)28L), Updater.RandomFix(SceneBounds.WaterHeight + (Fix)8L, (Fix)20L));
      PerkRuntime.BlackHoleWanderTarget[bid] = wp;
      t = (Fix)3L;
     }
     PerkRuntime.BlackHoleWanderTimer[bid] = t;
     Vec2 dir = Vec2.NormalizedSafe(wp - bh.dCircle.position);
     bh.dCircle.position += dir * (Fix)4.2 * dt;
    }

    // Disco Ball Rare: shoot a rotating clockwise Beam out of the Black Hole (starts immediately, rotates at 2s, eases over 3s)!
    int dBid = bh.GetInstanceID();
    DiscoBeamState disco;
    if (PerkRuntime.Has(pid, "bh_disco") && PerkRuntime.BlackHoleDiscoBeams.TryGetValue(dBid, out disco)) {
     disco.Age += dt;
     if (disco.Age >= (Fix)2L) {
      Fix ease = Fix.Clamp01((disco.Age - (Fix)2L) / (Fix)3L);
      double degPerSec = PerkRuntime.Val(pid, "bh_disco");
      Fix radPerSec = PerkRuntime.FixFromDouble(degPerSec * Math.PI / 180.0) * ease;
      disco.RotatedRad += radPerSec * dt;
     }
     Vec2 bDir = Vec2.NormalizedSafe(Vec2.ComplexMul(disco.StartDir, new Vec2(-disco.RotatedRad)));
     if (bDir == Vec2.zero) bDir = Vec2.up;
     Vec2 firePos = bh.dCircle.position + bDir * (bh.dCircle.radius + (Fix)0.4);
     if (firePos.y >= Constants.WATER_HEIGHT || Constants.isSpaceLevel) {
      var det = DetPhysics.Get();
      if (det != null) {
       DetPhysics.BeamColors bCols = default(DetPhysics.BeamColors);
       var colList = DetPlayerBeamColorsF != null ? DetPlayerBeamColorsF.GetValue(det) as BeamColorList : null;
       if (colList != null && colList.beamColors != null && colList.beamColors.Length > 0) {
        int cIdx = Math.Abs(pid - 1) % colList.beamColors.Length;
        bCols = colList.beamColors[cIdx];
       }
       var bb = new DetPhysics.BeamBody {
        position = firePos,
        direction = bDir,
        scale = Fix.One,
        colors = bCols,
        timePassed = disco.Age,
        id = 700000 + Math.Abs(bh.HierarchyNumber),
        ownerId = pid,
        ground = null
       };
       PerkRuntime.SuppressDiscoBeamRecursion = true;
       try { det.AddBeamBody(bb); } finally { PerkRuntime.SuppressDiscoBeamRecursion = false; }
      }
     }
    }
   }
  }

  static Vec2 NodeOrbWorldPos(SimpleSparkNode n) {
   var hb = NodeHbF != null ? NodeHbF.GetValue(n) as DPhysicsCircle : null;
   if (hb != null && !hb.IsDestroyed) {
    Fix offY = NodeHitBoxOffYF != null ? (Fix)NodeHitBoxOffYF.GetValue(n) : Fix.One;
    return hb.position + hb.up * offY;
   }
   var ft = NodeFtF != null ? NodeFtF.GetValue(n) as FixTransform : n.GetComponent<FixTransform>();
   return ft != null ? ft.position : Vec2.zero;
  }

  static Fix NodeLightningLineLen(SimpleSparkNode n) {
   if (n != null && NodeLineLenF != null) {
    Fix v = (Fix)NodeLineLenF.GetValue(n);
    if (v > (Fix)0.05) return v;
   }
   return (Fix)5L;
  }

  static void TickTeslaCoils(Fix dt) {
   // 1. Mobile Coils Unique: placed coils slowly slide clockwise AND visually rotate along surface normal!
   var nodes = UObj.FindObjectsOfType<SimpleSparkNode>();
   for (int i = 0; i < nodes.Length; i++) {
    var n = nodes[i];
    if (n == null || n.IsDestroyed || !n.gameObject.activeInHierarchy) continue;
    int owner = n.GetPlayerId();
    if (owner <= 0 || !PerkRuntime.Has(owner, "tesla_mobile")) continue;
    var srr = NodeSrrF.GetValue(n) as StickyRoundedRectangle;
    if (srr == null || srr.IsDestroyed) continue;
    Fix circum = Fix.Max((Fix)4L, srr.Circumference());
    Fix nextLocal = (n.LocalPlatformPosition + (Fix)3.2 * dt / circum) % Fix.One;
    Vec2 surfPos = srr.PositionFromLocalPlayerPos(nextLocal, Fix.Zero);
    Vec2 norm = srr.currentNormal(surfPos);
    var ft = NodeFtF != null ? NodeFtF.GetValue(n) as FixTransform : n.GetComponent<FixTransform>();
    if (ft != null && norm != Vec2.zero) {
     ft.up = norm;
     ft.SyncTransform();
    }
    n.SetLocalPlatformPos(nextLocal);
   }

   // 2. Tick warmup timers for extra & self tesla beams (prevents instant self-kill when placing coil!)
   if (PerkRuntime.ExtraBeamWarmupTimers.Count > 0) {
    var wKeys = PerkRuntime.ExtraBeamWarmupTimers.Keys.ToList();
    for (int i = 0; i < wKeys.Count; i++) {
     int id = wKeys[i];
     Fix rem = PerkRuntime.ExtraBeamWarmupTimers[id] - dt;
     if (rem <= Fix.Zero) PerkRuntime.ExtraBeamWarmupTimers.Remove(id);
     else PerkRuntime.ExtraBeamWarmupTimers[id] = rem;
    }
   }

   // 3. Update closed-loop extra lightning beams (matching vanilla UpdateLightningLine exact scaling & rotation!)
   foreach (var kv in PerkRuntime.ExtraTeslaBeams) {
    int pid = kv.Key;
    var beams = kv.Value;
    List<SimpleSparkNode> pNodes;
    if (!PerkRuntime.TeslaCoilLists.TryGetValue(pid, out pNodes)) continue;
    pNodes.RemoveAll(x => x == null || x.IsDestroyed);
    bool hasSelf = PerkRuntime.Has(pid, "tesla_self_coil");
    int edgeLimit = hasSelf ? Math.Max(0, pNodes.Count - 1) : pNodes.Count;
    int bIdx = 0;
    for (int i = 0; i < edgeLimit && bIdx < beams.Count; i++) {
     var a = pNodes[i];
     var b = pNodes[(i + 1) % pNodes.Count];
     if (a.childNode == b || b.childNode == a) continue;
     var sl = beams[bIdx++];
     if (sl == null || sl.IsDestroyed) continue;
     ExtraBeamEndpoints[sl.GetInstanceID()] = new SimpleSparkNode[] { a, b };
     PositionLightningBetween(sl, NodeOrbWorldPos(a), NodeOrbWorldPos(b), NodeLightningLineLen(a));
     if (!sl.gameObject.activeSelf && !PerkRuntime.ExtraBeamWarmupTimers.ContainsKey(sl.GetInstanceID())) {
      sl.gameObject.SetActive(true);
      AudioManager.Get().Play("lightning");
     }
    }
    for (int k = bIdx; k < beams.Count; k++) {
     if (beams[k] != null && !beams[k].IsDestroyed && beams[k].gameObject.activeSelf) beams[k].gameObject.SetActive(false);
    }
   }

   // 4. Update Living Conduit beams (1 coil: Coil0 <-> Player; 2+ coils with Tesla Grid: Coil0 <-> Player AND Coil(N-1) <-> Player to complete the loop!)
   foreach (var kv in SelfLoopBeams.ToList()) {
    int pid = kv.Key;
    var sBeams = kv.Value;
    List<SimpleSparkNode> pNodes = null;
    var p = PlayerHandler.Get().GetPlayer(pid);
    bool valid = p != null && p.IsAlive && PerkRuntime.TeslaCoilLists.TryGetValue(pid, out pNodes) && pNodes != null;
    if (valid) pNodes.RemoveAll(x => x == null || x.IsDestroyed);
    if (!valid || pNodes.Count == 0) {
     for (int i = 0; i < sBeams.Count; i++) {
      if (sBeams[i] != null && !sBeams[i].IsDestroyed) Updater.DestroyFix(sBeams[i].gameObject);
     }
     sBeams.Clear();
     SelfLoopBeams.Remove(pid);
     continue;
    }
    if (sBeams.Count >= 1 && sBeams[0] != null && !sBeams[0].IsDestroyed) {
     PositionLightningBetween(sBeams[0], NodeOrbWorldPos(pNodes[0]), p.Position, NodeLightningLineLen(pNodes[0]));
     if (!sBeams[0].gameObject.activeSelf && !PerkRuntime.ExtraBeamWarmupTimers.ContainsKey(sBeams[0].GetInstanceID())) {
      sBeams[0].gameObject.SetActive(true);
      AudioManager.Get().Play("lightning");
     }
    }
    if (sBeams.Count >= 2 && sBeams[1] != null && !sBeams[1].IsDestroyed) {
     if (pNodes.Count >= 2) {
      var lastNode = pNodes[pNodes.Count - 1];
      PositionLightningBetween(sBeams[1], NodeOrbWorldPos(lastNode), p.Position, NodeLightningLineLen(lastNode));
      if (!sBeams[1].gameObject.activeSelf && !PerkRuntime.ExtraBeamWarmupTimers.ContainsKey(sBeams[1].GetInstanceID())) {
       sBeams[1].gameObject.SetActive(true);
       AudioManager.Get().Play("lightning");
      }
     } else if (sBeams[1].gameObject.activeSelf) {
      sBeams[1].gameObject.SetActive(false);
     }
    }
   }

   // 5. Arc Turret Rare (Tesla Coil): coils shoot straight dodgeable lightning bolts at nearest enemy in range (even if unconnected)!
   var slimes = UObj.FindObjectsOfType<SlimeController>();
   for (int i = 0; i < nodes.Length; i++) {
    var n = nodes[i];
    if (n == null || n.IsDestroyed || !n.gameObject.activeInHierarchy) continue;
    int owner = n.GetPlayerId();
    if (owner <= 0) continue;
    int tLvl = PerkRuntime.Level(owner, "tesla_turret");
    if (tLvl <= 0) continue;
    int nid = n.GetInstanceID();
    Fix cd;
    TeslaTurretCooldowns.TryGetValue(nid, out cd);
    cd -= dt;
    if (cd <= Fix.Zero) {
     Fix range = tLvl >= 3 ? (Fix)32L : (Fix)16L;
     Fix rangeSq = range * range;
     Vec2 orbPos = NodeOrbWorldPos(n);
     SlimeController bestTarget = null;
     Fix bestDistSq = rangeSq;
     for (int s = 0; s < slimes.Length; s++) {
      var sc = slimes[s];
      if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy) continue;
      if (!PerkRuntime.AreEnemies(owner, sc.playerNumber)) continue;
      Fix dSq = Vec2.SqrMagnitude(sc.GetPos() - orbPos);
      if (dSq < bestDistSq) { bestDistSq = dSq; bestTarget = sc; }
     }
     if (bestTarget != null) {
      Fix fireInterval = tLvl >= 2 ? (Fix)0.5 : Fix.One;
      cd = fireInterval;
      Vec2 dir = Vec2.NormalizedSafe(bestTarget.GetPos() - orbPos);
      if (dir != Vec2.zero) SpawnTeslaArcBolt(orbPos + dir * (Fix)0.9, dir, owner);
     } else {
      cd = (Fix)0.1;
     }
    }
    TeslaTurretCooldowns[nid] = cd;
   }
   TickTeslaArcBolts(dt);
  }

  static void SpawnTeslaArcBolt(Vec2 pos, Vec2 dir, int ownerId) {
   GameObject vis = null;
   LineRenderer lr = null;
   try {
    vis = new GameObject("BoplDraftArcBolt");
    lr = vis.AddComponent<LineRenderer>();
    if (arcBoltMat == null) arcBoltMat = new Material(Shader.Find("Sprites/Default"));
    lr.sharedMaterial = arcBoltMat;
    lr.positionCount = 4;
    lr.startWidth = 0.22f;
    lr.endWidth = 0.14f;
    lr.startColor = new Color(0.55f, 0.92f, 1f, 1f);
    lr.endColor = new Color(1f, 0.95f, 0.45f, 1f);
    lr.sortingOrder = 50;
    lr.useWorldSpace = true;
   } catch { }
   ActiveArcBolts.Add(new TeslaArcBoltEntry {
    Pos = pos,
    Dir = dir,
    Speed = (Fix)23L,
    Life = (Fix)2.6,
    Age = Fix.Zero,
    OwnerId = ownerId,
    VisualGo = vis,
    Line = lr
   });
   try { AudioManager.Get().Play("lightning"); } catch { }
  }

  static void TickTeslaArcBolts(Fix dt) {
   if (ActiveArcBolts.Count == 0) return;
   var cols = UObj.FindObjectsOfType<PlayerCollision>();
   for (int i = ActiveArcBolts.Count - 1; i >= 0; i--) {
    var b = ActiveArcBolts[i];
    b.Age += dt;
    b.Life -= dt;
    b.Pos += b.Dir * b.Speed * dt;
    bool destroy = b.Life <= Fix.Zero ||
     b.Pos.x < SceneBounds.BlastZone_XMin - (Fix)4L || b.Pos.x > SceneBounds.BlastZone_XMax + (Fix)4L ||
     b.Pos.y < SceneBounds.WaterHeight - (Fix)2L || b.Pos.y > SceneBounds.BlastZone_YMax + (Fix)4L;
    if (!destroy && (bool)DetPhysics.Get().PointCheckAllRoundedRects(b.Pos)) {
     destroy = true;
    }
    if (!destroy) {
     for (int c = 0; c < cols.Length; c++) {
      var col = cols[c];
      if (col == null || col.IsDestroyed || !col.gameObject.activeInHierarchy || col.IsInvulnerable) continue;
      int vicPid = col.GetPlayerId();
      if (vicPid <= 0) continue;
      // Brief 0.14s spawn grace for owner right next to their coil; afterwards CAN hurt owner if walked into!
      if (vicPid == b.OwnerId && b.Age < (Fix)0.14) continue;
      var pb = PerkRuntime.PlayerColBodyField != null ? PerkRuntime.PlayerColBodyField.GetValue(col) as PlayerBody : col.GetComponent<PlayerBody>();
      var ft = col.GetComponent<FixTransform>();
      Vec2 pPos = pb != null ? pb.position : (ft != null ? ft.position : Vec2.zero);
      if (Vec2.SqrMagnitude(pPos - b.Pos) <= (Fix)0.95) {
       col.killPlayer(b.OwnerId, true, false, CauseOfDeath.Other);
       destroy = true;
       break;
      }
     }
    }
    if (destroy) {
     if (b.VisualGo != null) UObj.Destroy(b.VisualGo);
     ActiveArcBolts.RemoveAt(i);
     continue;
    }
    // Update crackling lightning fragment visuals (pure visual, zero sim impact)
    if (b.Line != null) {
     Vector3 head = new Vector3((float)b.Pos.x, (float)b.Pos.y, -0.5f);
     Vector3 d = new Vector3((float)b.Dir.x, (float)b.Dir.y, 0f);
     Vector3 perp = new Vector3(-d.y, d.x, 0f);
     float zig = ((Updater.SimulationTicks + i) % 2 == 0) ? 0.18f : -0.18f;
     b.Line.SetPosition(0, head);
     b.Line.SetPosition(1, head - d * 0.55f + perp * zig);
     b.Line.SetPosition(2, head - d * 1.15f - perp * zig);
     b.Line.SetPosition(3, head - d * 1.70f);
    }
   }
  }

  // Exact match to vanilla SimpleSparkNode.UpdateLightningLine() so both hitbox AND visual shader stretch cleanly across full distance!
  static void PositionLightningBetween(StretchableLightning sl, Vec2 posA, Vec2 posB, Fix lightningLineLength) {
   if (sl == null || sl.IsDestroyed) return;
   var ft = sl.GetComponent<FixTransform>();
   var box = sl.GetComponent<DPhysicsBox>();
   if (ft == null) return;
   Vec2 delta = posB - posA;
   Fix len = Vec2.Magnitude(delta);
   Vec2 dir = len != Fix.Zero ? (delta / len) : Vec2.up;
   Vec2 up = new Vec2(-dir.y, dir.x);
   ft.position = posA + delta * (Fix)0.5;
   ft.up = up;
   ft.SyncTransform();
   Fix scaleX = Fix.Max(len / Fix.Max((Fix)0.05, lightningLineLength), (Fix)0.01);
   if (box != null) {
    Vec2 ext = box.CalcExtents();
    box.SetExtents(new Vec2(len * (Fix)0.5, ext.y));
    box.transform.localScale = new Vector3((float)scaleX, box.transform.localScale.y, box.transform.localScale.z);
   } else {
    sl.transform.localScale = new Vector3((float)scaleX, sl.transform.localScale.y, sl.transform.localScale.z);
   }
  }
 }
}
