using System;
using System.Collections.Generic;
using System.Reflection;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UObj = UnityEngine.Object;

namespace BoplDraft {
 internal static class WeaponPerks_Mobility {
  // Reflection caches
  static readonly FieldInfo DashBodyF = AccessTools.Field(typeof(Dash), "body");
  static readonly FieldInfo DashColF = AccessTools.Field(typeof(Dash), "playerCol");
  static readonly FieldInfo DashInputF = AccessTools.Field(typeof(Dash), "inputVector");
  static readonly FieldInfo DashInfoF = AccessTools.Field(typeof(Dash), "playerInfo");
  static readonly FieldInfo DashHitGroundF = AccessTools.Field(typeof(Dash), "hitGround");
  static readonly FieldInfo DashHitLocalF = AccessTools.Field(typeof(Dash), "HitGroundLocalPosition");
  static readonly FieldInfo DashPhysicsF = AccessTools.Field(typeof(Dash), "physics");
  static readonly FieldInfo DashSmearF = AccessTools.Field(typeof(Dash), "SmearFrame");

  static readonly FieldInfo RollColF = AccessTools.Field(typeof(Roll), "playerCol");
  static readonly FieldInfo RollInfoF = AccessTools.Field(typeof(Roll), "playerInfo");
  static readonly FieldInfo RollPhyF = AccessTools.Field(typeof(Roll), "playerPhysics");
  static readonly FieldInfo RollBodyF = AccessTools.Field(typeof(Roll), "body");
  static readonly FieldInfo RollHurtBoxF = AccessTools.Field(typeof(Roll), "hurtBox");
  static readonly FieldInfo RollTimeRelF = AccessTools.Field(typeof(Roll), "timeSinceRelease");
  static readonly FieldInfo RollMovingRightF = AccessTools.Field(typeof(Roll), "movingRight");
  static readonly FieldInfo RollHasChargedF = AccessTools.Field(typeof(Roll), "hasCharged");
  static readonly FieldInfo RollIsChargingF = AccessTools.Field(typeof(Roll), "isCharging");
  static readonly FieldInfo RollJumpUpF = AccessTools.Field(typeof(Roll), "jumpButtonHasBeenUp");
  static readonly FieldInfo RollHopBufF = AccessTools.Field(typeof(Roll), "platformHopBuffer");
  static readonly MethodInfo RollReleaseDashM = AccessTools.Method(typeof(Roll), "ReleaseDash");

  static readonly FieldInfo RockBodyF = AccessTools.Field(typeof(BounceBall), "body");
  static readonly FieldInfo RockInfoF = AccessTools.Field(typeof(BounceBall), "playerInfo");
  static readonly FieldInfo RockCircleF = AccessTools.Field(typeof(BounceBall), "collisionCircle");
  static readonly FieldInfo RockPlayerF = AccessTools.Field(typeof(BounceBall), "player");
  static readonly FieldInfo RockAbilityF = AccessTools.Field(typeof(BounceBall), "ability");
  static readonly FieldInfo RockIsExitingF = AccessTools.Field(typeof(BounceBall), "IsExiting");
  static readonly FieldInfo RockTimeActF = AccessTools.Field(typeof(BounceBall), "timeSinceActivation");

  static readonly FieldInfo DrillBodyF = AccessTools.Field(typeof(Drill), "body");
  static readonly FieldInfo DrillInfoF = AccessTools.Field(typeof(Drill), "playerInfo");
  static readonly FieldInfo DrillIsDrillingF = AccessTools.Field(typeof(Drill), "isDrilling");
  static readonly FieldInfo DrillIsUnderF = AccessTools.Field(typeof(Drill), "isUnderground");
  static readonly MethodInfo DrillExitM = AccessTools.Method(typeof(Drill), "exitAbility", new Type[] { typeof(bool) });

  static readonly FieldInfo TpIndF = AccessTools.Field(typeof(Teleport), "teleportIndicator");
  static readonly FieldInfo TpFixTransF = AccessTools.Field(typeof(Teleport), "fixTrans");
  static readonly FieldInfo TpiFixTransF = AccessTools.Field(typeof(TeleportIndicator), "fixTrans");
  static readonly FieldInfo TpiPlayerPosF = AccessTools.Field(typeof(TeleportIndicator), "playerTeleportPosition");
  static readonly FieldInfo TpiPlayerRadF = AccessTools.Field(typeof(TeleportIndicator), "playerTeleportRadius");

  static readonly FieldInfo HookInfoF = AccessTools.Field(typeof(HookshotInstant), "playerInfo");
  static readonly FieldInfo HookEndPlayerF = AccessTools.Field(typeof(RopeHook), "endPlayerId");
  static readonly FieldInfo HookRopeBodyF = AccessTools.Field(typeof(RopeHook), "ropeBody");
  static readonly FieldInfo RaIsPlatF = AccessTools.Field(typeof(RopeAttachment), "isPlatformAttachment");
  static readonly FieldInfo RaPlatF = AccessTools.Field(typeof(RopeAttachment), "platform");
  static readonly FieldInfo RaParentF = AccessTools.Field(typeof(RopeAttachment), "parentObject");
  static readonly FieldInfo RaRopeF = AccessTools.Field(typeof(RopeAttachment), "ropeBody");

  static readonly FieldInfo TrailSlimeF = AccessTools.Field(typeof(SlimeTrailHandler), "slimeController");
  static readonly FieldInfo TrailBlobsF = AccessTools.Field(typeof(SlimeTrailHandler), "slimeTrailBlobs");
  static readonly FieldInfo BoundsFixTransF = AccessTools.Field(typeof(DestroyIfOutsideSceneBounds), "fixTrans");

  static readonly Dictionary<int, Fix> BaseDashLen = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseDashLeave = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseDashPause = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseRollCharge = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseRockDur = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseRockBounce = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseDrillStr = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseDrillRot = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseDrillRotAir = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseHookSpd = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseTpRad = new Dictionary<int, Fix>();

  public static void ResetCaches() {
   BaseDashLen.Clear(); BaseDashLeave.Clear(); BaseDashPause.Clear(); BaseRollCharge.Clear();
   BaseRockDur.Clear(); BaseRockBounce.Clear();
   BaseDrillStr.Clear(); BaseDrillRot.Clear(); BaseDrillRotAir.Clear();
   BaseHookSpd.Clear(); BaseTpRad.Clear();
  }

  public static void InstallPatches(Harmony h) {
   // Dash
   h.Patch(AccessTools.Method(typeof(Dash), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_Mobility), "DashEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(Dash), "performDash"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "DashPerformPrefix"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "DashPerformPostfix"));
   h.Patch(AccessTools.Method(typeof(Dash), "ExitAbility", new Type[] { typeof(AbilityExitInfo) }), new HarmonyMethod(typeof(WeaponPerks_Mobility), "DashExitPrefix"), null);

   // Roll
   h.Patch(AccessTools.Method(typeof(Roll), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_Mobility), "RollEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(Roll), "ReleaseDash"), null, new HarmonyMethod(typeof(WeaponPerks_Mobility), "RollReleaseDashPostfix"));
   h.Patch(AccessTools.Method(typeof(Roll), "OldUpdate"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "RollOldUpdatePrefix"), null);
   h.Patch(AccessTools.Method(typeof(Roll), "ExitAbility", new Type[] { typeof(AbilityExitInfo) }), new HarmonyMethod(typeof(WeaponPerks_Mobility), "RollExitPrefix"), null);

   // Rock
   h.Patch(AccessTools.Method(typeof(BounceBall), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_Mobility), "RockEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(BounceBall), "LateUpdateSim"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "RockLateUpdatePrefix"), null);
   h.Patch(AccessTools.Method(typeof(BounceBall), "OnCollide"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "RockCollidePrefix"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "RockCollidePostfix"));
   h.Patch(AccessTools.Method(typeof(BounceBall), "EnterAbilityClearRope"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "RockClearRopePrefix"), null);
   h.Patch(AccessTools.Method(typeof(PlayerCollision), "KillPlayerOnCollision"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "MobilityCloneCollisionPrefix"), null);

   // Drill
   h.Patch(AccessTools.Method(typeof(Drill), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_Mobility), "DrillEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(Drill), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "DrillUpdatePrefix"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "DrillUpdatePostfix"));

   // Teleport
   h.Patch(AccessTools.Method(typeof(Teleport), "CastAbility"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "TeleportCastPrefix"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "TeleportCastPostfix"));
   h.Patch(AccessTools.Method(typeof(TeleportIndicator), "DoTeleport"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "TeleportDoPrefix"), null);
   h.Patch(AccessTools.Method(typeof(TeleportIndicator), "teleportObject"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "TeleportObjectPrefix"), null);

   // Grappling Hook
   h.Patch(AccessTools.Method(typeof(HookshotInstant), "FireHook"), null, new HarmonyMethod(typeof(WeaponPerks_Mobility), "HookFirePostfix"));
   h.Patch(AccessTools.Method(typeof(RopeHook), "OnCollide"), null, new HarmonyMethod(typeof(WeaponPerks_Mobility), "HookCollidePostfix"));
   h.Patch(AccessTools.Method(typeof(RopeAttachment), "Deattach"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "RopeAttachmentDetachPrefix"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "RopeAttachmentDetachPostfix"));
   h.Patch(AccessTools.Method(typeof(RopeBody), "Dettach"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "RopeDetachPrefix"), null);
   h.Patch(AccessTools.Method(typeof(PlayerBody), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "PlayerBodyRopePrefix"), null);

   // Invisibility
   h.Patch(AccessTools.Method(typeof(Invisibility), "CastInvisibility"), null, new HarmonyMethod(typeof(WeaponPerks_Mobility), "InvisCastPostfix"));
   h.Patch(AccessTools.Method(typeof(Invisibility), "SetAlphaBasedOnPlayerInvisibiltyTime"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "InvisSetAlphaPrefix"), null);
   h.Patch(AccessTools.Method(typeof(Player), "UpdatePlayer"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "InvisUpdatePlayerPrefix"), null);
   h.Patch(AccessTools.Method(typeof(SlimeTrailHandler), "Update"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "SlimeTrailPrefix"), null);

   // Out-of-bounds wrap (Rock) & emergency recall (Teleport)
   h.Patch(AccessTools.Method(typeof(DestroyIfOutsideSceneBounds), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_Mobility), "OutOfBoundsPrefix"), null);
  }

  public static void ApplyStatic(GameObject go, int pid, string wep) {
   if (wep == "Dash") {
    var d = go.GetComponent<Dash>();
    if (d != null) {
     int id = d.GetInstanceID();
     if (!BaseDashLen.ContainsKey(id)) { BaseDashLen[id] = d.dashLength; BaseDashLeave[id] = d.leaveSpeed; BaseDashPause[id] = d.pauseLength; }
     d.dashLength = PerkRuntime.Has(pid, "dash_infinite") ? (Fix)260L : (BaseDashLen[id] * PerkRuntime.IncreaseFix(pid, "dash_length"));
     d.leaveSpeed = BaseDashLeave[id] * PerkRuntime.IncreaseFix(pid, "dash_exit_speed");
     d.pauseLength = BaseDashPause[id] * PerkRuntime.ReductionFix(pid, "gen_fast_anim", 0.0);
    }
   } else if (wep == "Roll") {
    var r = go.GetComponent<Roll>();
    if (r != null) {
     int id = r.GetInstanceID();
     if (!BaseRollCharge.ContainsKey(id)) BaseRollCharge[id] = r.chargeTime;
     Fix chMul = PerkRuntime.IncreaseFix(pid, "roll_channel");
     if (chMul > Fix.Zero) r.chargeTime = BaseRollCharge[id] / chMul;
    }
   } else if (wep == "Rock") {
    var bb = go.GetComponent<BounceBall>();
    if (bb != null) {
     int id = bb.GetInstanceID();
     if (!BaseRockDur.ContainsKey(id)) { BaseRockDur[id] = bb.maxDuration; BaseRockBounce[id] = bb.playerCollisionBounce; }
     double durMul = PerkRuntime.IncreaseMul(pid, "rock_longer") * PerkRuntime.ReductionMul(pid, "rock_shorter", 0.15);
     bb.maxDuration = BaseRockDur[id] * PerkRuntime.FixFromDouble(durMul);
     bb.playerCollisionBounce = BaseRockBounce[id] * PerkRuntime.IncreaseFix(pid, "rock_bounce");
    }
   } else if (wep == "Drill") {
    var d = go.GetComponent<Drill>();
    if (d != null) {
     int id = d.GetInstanceID();
     if (!BaseDrillStr.ContainsKey(id)) { BaseDrillStr[id] = d.drillstr; BaseDrillRot[id] = d.rotationSpeed; BaseDrillRotAir[id] = d.rotationSpeedAir; }
     d.drillstr = BaseDrillStr[id] * PerkRuntime.IncreaseFix(pid, "drill_init_speed");
     double turnMul = PerkMath.TurnRateMultiplier(PerkRuntime.Val(pid, "drill_turn"));
     Fix tf = PerkRuntime.FixFromDouble(turnMul);
     d.rotationSpeed = BaseDrillRot[id] * tf;
     d.rotationSpeedAir = BaseDrillRotAir[id] * tf;
    }
   } else if (wep == "Grappling Hook") {
    var hk = go.GetComponent<HookshotInstant>();
    if (hk != null) {
     int id = hk.GetInstanceID();
     if (!BaseHookSpd.ContainsKey(id)) BaseHookSpd[id] = hk.hookSpeed;
     hk.hookSpeed = BaseHookSpd[id] * PerkRuntime.IncreaseFix(pid, "hook_speed");
    }
   } else if (wep == "Teleport") {
    var tp = go.GetComponent<Teleport>();
    if (tp != null) {
     int id = tp.GetInstanceID();
     if (!BaseTpRad.ContainsKey(id)) BaseTpRad[id] = tp.radius;
     int stages = (int)Math.Round(PerkRuntime.Val(pid, "tp_size"));
     if (stages > 0) tp.radius = BaseTpRad[id] + PerkRuntime.GrowthStageDelta(stages) * (Fix)2L;
    }
   }
  }

  // ==================== DASH ====================
  public static void DashEnterPostfix(Dash __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)DashInfoF.GetValue(__instance);
   int pid = info.playerId;
   ApplyStatic(__instance.gameObject, pid, "Dash");
   if (PerkRuntime.Has(pid, "dash_invinc")) {
    var col = DashColF.GetValue(__instance) as PlayerCollision;
    PerkRuntime.SetCustomInvulnerable(col, InvulnBits.Dash, true);
   }
  }

  public static void DashPerformPrefix(Dash __instance, out Vec2 __state) {
   __state = Vec2.zero;
   if (!Plugin.Active || __instance == null) return;
   var body = DashBodyF.GetValue(__instance) as PlayerBody;
   if (body != null) __state = body.position;
  }

  public static void DashPerformPostfix(Dash __instance, Vec2 __state) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)DashInfoF.GetValue(__instance);
   int pid = info.playerId;
   var body = DashBodyF.GetValue(__instance) as PlayerBody;
   if (body == null) return;
   // Vanilla performDash already normalized inputVector (and defaulted neutral input to Vec2.up!)
   Vec2 dir = Vec2.NormalizedSafe((Vec2)DashInputF.GetValue(__instance));
   if (dir == Vec2.zero) dir = Vec2.up;

   // Phase Dash Unique: pass straight through walls/objects!
   if (PerkRuntime.Has(pid, "dash_phase")) {
    Vec2 targetPos = __state + dir * __instance.dashLength;
    DashHitGroundF.SetValue(__instance, null);
    body.position = targetPos;
    var hb = __instance.GetComponent<DPhysicsBox>();
    if (hb != null) DetPhysics.Get().MoveObjectOutOfWalls(hb);
   }

   // Vanilla performDash does NOT move body.position yet (UpdateSim moves it frames later!),
   // so compute the true dash destination from hitGround or start + dir * dashLength!
   Vec2 endPos;
   var hitG = DashHitGroundF.GetValue(__instance) as StickyRoundedRectangle;
   if (hitG != null && !hitG.IsDestroyed) {
    var phy = DashPhysicsF.GetValue(__instance) as PlayerPhysics;
    Fix rad = phy != null ? phy.radius : (Fix)0.8;
    endPos = hitG.PositionFromLocalPlayerPos((Fix)DashHitLocalF.GetValue(__instance), rad);
   } else if (PerkRuntime.Has(pid, "dash_phase")) {
    endPos = body.position;
   } else {
    Fix effLen = PerkRuntime.Has(pid, "dash_infinite") ? (Fix)80L : __instance.dashLength;
    endPos = __state + dir * effLen;
    if (endPos.y < SceneBounds.WaterHeight) endPos.y = SceneBounds.WaterHeight;
    if (PerkRuntime.Has(pid, "dash_infinite") && DashSmearF != null) {
     var sm = DashSmearF.GetValue(__instance) as SpriteRenderer;
     if (sm != null && sm.transform.localScale.y > 90f) {
      sm.transform.localScale = new Vector3(1f, 90f, 1f);
     }
    }
   }

   // Afterimage Slash Unique: slice/destroy nearby projectiles along dash line!
   if (PerkRuntime.Has(pid, "dash_slash")) {
    LayerMask projMask = (1 << LayerMask.NameToLayer("Projectile")) | (1 << LayerMask.NameToLayer("item"));
    PhysicsParent[] buf = new PhysicsParent[16];
    int steps = 6;
    for (int s = 0; s <= steps; s++) {
     Vec2 pt = Vec2.Lerp(__state, endPos, (Fix)s / (Fix)steps);
     int hits = DetPhysics.Get().CircleCastAll(pt, (Fix)2.2, projMask, ref buf);
     for (int k = 0; k < hits; k++) {
      if (buf[k].fixTrans == null || buf[k].fixTrans.IsDestroyed) continue;
      var go = buf[k].fixTrans.gameObject;
      var proj = go.GetComponent<Projectile>();
      if (proj != null && proj.GetPlayerId() == pid) continue;
      var item = go.GetComponent<Item>();
      if (item != null && item.OwnerId == pid) continue;
      Updater.DestroyFix(go);
     }
    }
   }

   // Blazing Trail Rare: leave rich line of exploding trail along the ENTIRE dash path!
   int trailLvl = PerkRuntime.Level(pid, "dash_explosive_trail");
   if (trailLvl > 0) {
    Fix delay = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "dash_explosive_trail"));
    if (delay < (Fix)0.45) delay = (Fix)0.45;
    Fix expScale = trailLvl == 1 ? (Fix)0.65 : (trailLvl == 2 ? (Fix)0.9 : (Fix)1.2);
    Fix dist = Vec2.Distance(__state, endPos);
    int byDist = (int)Math.Round((double)dist / 2.6) + 1;
    int points = Math.Max(3 + trailLvl, byDist);
    if (points > 12) points = 12;
    for (int i = 0; i < points; i++) {
     Fix t = points <= 1 ? (Fix)0.5 : (Fix)i / (Fix)(points - 1);
     Vec2 pt = Vec2.Lerp(__state, endPos, t);
     PerkRuntime.DelayedExplosions.Add(new DelayedExplosionTask {
      Pos = pt,
      Scale = expScale,
      Delay = delay + (Fix)i * (Fix)0.07,
      OwnerId = pid,
      CanHurtOwner = true
     });
    }
   }
  }

  public static void DashExitPrefix(Dash __instance, ref AbilityExitInfo __0) {
   if (!Plugin.Active || __instance == null) return;
   var col = DashColF.GetValue(__instance) as PlayerCollision;
   PerkRuntime.SetCustomInvulnerable(col, InvulnBits.Dash, false);
   var info = (PlayerInfo)DashInfoF.GetValue(__instance);
   int pid = info.playerId;
   // Mach Speed Unique: if dashing downward into water with no obstacle hit, let it plunge into the water and die!
   if (PerkRuntime.Has(pid, "dash_infinite") && !__0.isGrounded && !Constants.isSpaceLevel) {
    var hitG = DashHitGroundF.GetValue(__instance) as StickyRoundedRectangle;
    var body = DashBodyF.GetValue(__instance) as PlayerBody;
    Vec2 dir = (Vec2)DashInputF.GetValue(__instance);
    if ((hitG == null || hitG.IsDestroyed) && dir.y < Fix.Zero && body != null && body.position.y <= SceneBounds.WaterHeight + (Fix)0.2) {
     Vec2 drownPos = new Vec2(body.position.x, SceneBounds.WaterHeight - (Fix)4L);
     body.position = drownPos;
     __0.position = drownPos;
    }
   }
   var sc = info.slimeController;
   if (sc == null) return;
   int sid = sc.GetInstanceID();

   // Feather Dash Rare: lower gravity until landing
   if (PerkRuntime.Has(pid, "dash_low_grav") && !__0.isGrounded) {
    PerkRuntime.DashGravityMult[sid] = PerkRuntime.ReductionFix(pid, "dash_low_grav", 0.1);
   }

   // Double Dash Unique: 1st dash grants a 2nd charge for 1.5s, but ONLY after the Dash button is released (2nd click)!
   if (PerkRuntime.Has(pid, "dash_double")) {
    int used;
    PerkRuntime.DashSecondCharge.TryGetValue(sid, out used);
    if (used == 0) {
     PerkRuntime.DashSecondCharge[sid] = 1;
     PerkRuntime.DashSecondWindow[sid] = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "dash_double"));
     int slot = info.AbilityButtonUsedIndex012;
     var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(pid) : null;
     var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(sc) as Fix[] : null;
     if (p != null && slot >= 0 && p.AbilityButtonIsDown(slot)) {
      // Hold cooldown at 0 until player releases the Dash button, then unlock the 2nd charge!
      PerkRuntime.DashNeedsButtonRelease[sid] = slot;
      if (timers != null && slot < timers.Length) timers[slot] = Fix.Zero;
     } else {
      PerkRuntime.DashNeedsButtonRelease.Remove(sid);
      if (timers != null && slot >= 0 && slot < timers.Length) timers[slot] = (Fix)100000L;
     }
    } else {
     PerkRuntime.DashSecondCharge.Remove(sid);
     PerkRuntime.DashSecondWindow.Remove(sid);
     PerkRuntime.DashNeedsButtonRelease.Remove(sid);
    }
   }
  }

  // ==================== ROLL ====================
  public static void RollEnterPostfix(Roll __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)RollInfoF.GetValue(__instance);
   int pid = info.playerId;
   ApplyStatic(__instance.gameObject, pid, "Roll");
   if (PerkRuntime.Has(pid, "roll_invinc")) {
    var col = RollColF.GetValue(__instance) as PlayerCollision;
    PerkRuntime.SetCustomInvulnerable(col, InvulnBits.Roll, true);
   }
  }

  // Sonic Shadow Unique: spawn a temporary killable clone rolling in the opposite direction!
  public static void RollReleaseDashPostfix(Roll __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   int rid = __instance.GetInstanceID();
   if (PerkRuntime.SonicShadowRolls.Contains(rid)) return;
   var info = (PlayerInfo)RollInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (pid <= 0 || !PerkRuntime.Has(pid, "roll_clone")) return;
   var phy = RollPhyF != null ? RollPhyF.GetValue(__instance) as PlayerPhysics : null;
   var body = RollBodyF != null ? RollBodyF.GetValue(__instance) as PlayerBody : null;
   var ground = phy != null ? phy.getAttachedGround() : null;
   if (body == null || phy == null || ground == null || ground.IsDestroyed) return;
   NamedSprite ns;
   if (!Plugin.Native.TryGetValue("Roll", out ns) || ns.associatedGameObject == null) return;

   try {
    bool origRight = (bool)RollMovingRightF.GetValue(__instance);
    bool cloneRight = !origRight;
    var cloneGo = FixTransform.InstantiateFixed(ns.associatedGameObject, body.position);
    if (cloneGo == null) return;
    var cloneAb = cloneGo.GetComponent<Ability>();
    var cloneRoll = cloneGo.GetComponent<Roll>();
    if (cloneAb == null || cloneRoll == null) { Updater.DestroyFix(cloneGo); return; }

    int crid = cloneRoll.GetInstanceID();
    PerkRuntime.SonicShadowRolls.Add(crid);
    PerkRuntime.SonicShadowOwnerByRoll[crid] = pid;

    PlayerInfo cInfo = info;
    cInfo.position = body.position;
    cInfo.rotation = body.rotation;
    cInfo.isGrounded = true;
    cInfo.currentlyAttachedGround = ground;
    cInfo.groundedLocalPosition = phy.LocalPlatformPos;
    cInfo.isFacingRight = cloneRight;
    cInfo.radius = phy.radius;
    cInfo.selfImposedVelocity = Vec2.zero;
    cInfo.externalVelocity = Vec2.zero;
    cInfo.slimeController = null;
    cInfo.ropeBody = null;

    cloneAb.EnterAbility(cInfo, delegate(AbilityExitInfo exitInfo) {
     PerkRuntime.SonicShadowRolls.Remove(crid);
     PerkRuntime.SonicShadowOwnerByRoll.Remove(crid);
     if (cloneGo != null) Updater.DestroyFix(cloneGo);
    });

    RollMovingRightF.SetValue(cloneRoll, cloneRight);
    int dirSign = cloneRight ? -1 : 1;
    cloneRoll.transform.localScale = new Vector3(Mathf.Abs(cloneRoll.transform.localScale.y) * dirSign, cloneRoll.transform.localScale.y, cloneRoll.transform.localScale.z);
    RollHasChargedF.SetValue(cloneRoll, true);
    if (RollReleaseDashM != null) RollReleaseDashM.Invoke(cloneRoll, null);
    else RollIsChargingF.SetValue(cloneRoll, false);
    RollTimeRelF.SetValue(cloneRoll, (Fix)RollTimeRelF.GetValue(__instance));

    // Prevent caster and clone from colliding with each other while rolling
    var origCol = RollColF.GetValue(__instance) as PlayerCollision;
    var cloneCol = RollColF.GetValue(cloneRoll) as PlayerCollision;
    var origHb = RollHurtBoxF != null ? RollHurtBoxF.GetValue(__instance) as IPhysicsCollider : null;
    var cloneHb = RollHurtBoxF != null ? RollHurtBoxF.GetValue(cloneRoll) as IPhysicsCollider : null;
    if (origCol != null && cloneHb != null) origCol.IgnoreCollider(cloneHb, PlayerCollision.IgnoreColliderInd.roll);
    if (cloneCol != null && origHb != null) cloneCol.IgnoreCollider(origHb, PlayerCollision.IgnoreColliderInd.roll);
   } catch (Exception e) { Plugin.Diagnostic("SonicShadow spawn failed: " + e.Message); }
  }

  // Keep Sonic Shadow clones rolling smoothly even if the real player jumps out of their Roll!
  public static void RollOldUpdatePrefix(Roll __instance) {
   if (!Plugin.Active || __instance == null) return;
   if (PerkRuntime.SonicShadowRolls.Contains(__instance.GetInstanceID()) && RollJumpUpF != null) {
    RollJumpUpF.SetValue(__instance, false);
   }
  }

  public static void RollExitPrefix(Roll __instance, AbilityExitInfo __0) {
   if (!Plugin.Active || __instance == null) return;
   var col = RollColF.GetValue(__instance) as PlayerCollision;
   PerkRuntime.SetCustomInvulnerable(col, InvulnBits.Roll, false);
   var info = (PlayerInfo)RollInfoF.GetValue(__instance);
   int pid = info.playerId;
   var sc = info.slimeController;
   if (sc == null || __0.isDead) return;
   if (PerkRuntime.Has(pid, "roll_hop") && !__0.isGrounded) {
    bool wasCharging = RollIsChargingF != null && (bool)RollIsChargingF.GetValue(__instance);
    if (!wasCharging) {
     Fix elapsed = (Fix)RollTimeRelF.GetValue(__instance);
     Fix rem = __instance.dashTime - elapsed;
     if (rem > (Fix)0.12) {
      var phy = RollPhyF.GetValue(__instance) as PlayerPhysics;
      var g = phy != null ? phy.getAttachedGround() : null;
      int sid = sc.GetInstanceID();
      PerkRuntime.RollHopRemaining[sid] = rem;
      PerkRuntime.RollHopSourcePlatform[sid] = g != null ? g.GetInstanceID() : -1;
      PerkRuntime.RollHopMovingRight[sid] = (bool)RollMovingRightF.GetValue(__instance);
     }
    }
   }
  }

  public static void TryTriggerRollHopOnLand(SlimeController sc, StickyRoundedRectangle newGround) {
   if (sc == null || newGround == null) return;
   int sid = sc.GetInstanceID();
   Fix rem;
   if (!PerkRuntime.RollHopRemaining.TryGetValue(sid, out rem) || rem <= Fix.Zero) return;
   int srcId;
   PerkRuntime.RollHopSourcePlatform.TryGetValue(sid, out srcId);
   bool movingRight = true;
   PerkRuntime.RollHopMovingRight.TryGetValue(sid, out movingRight);
   PerkRuntime.RollHopRemaining.Remove(sid);
   PerkRuntime.RollHopSourcePlatform.Remove(sid);
   PerkRuntime.RollHopMovingRight.Remove(sid);
   if (newGround.GetInstanceID() == srcId) return;
   // Find Roll ability on this slime, enter it, and immediately invoke ReleaseDash() so it rolls at full speed with zero charge anim!
   if (sc.abilities == null) return;
   for (int i = 0; i < sc.abilities.Count; i++) {
    var ab = sc.abilities[i];
    if (ab == null || ab.IsDestroyed) continue;
    var roll = ab.GetComponent<Roll>();
    if (roll != null) {
     var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(sc) as Fix[] : null;
     if (timers != null && i < timers.Length) timers[i] = (Fix)100000L;
     var enterM = AccessTools.Method(typeof(SlimeController), "EnterAbility");
     if (enterM != null) {
      try {
       enterM.Invoke(sc, new object[] { i, false });
       RollMovingRightF.SetValue(roll, movingRight);
       int dirSign = movingRight ? -1 : 1;
       roll.transform.localScale = new Vector3(Mathf.Abs(roll.transform.localScale.y) * dirSign, roll.transform.localScale.y, roll.transform.localScale.z);
       RollHasChargedF.SetValue(roll, true);
       if (RollReleaseDashM != null) RollReleaseDashM.Invoke(roll, null);
       else RollIsChargingF.SetValue(roll, false);
       Fix used = Fix.Max(Fix.Zero, roll.dashTime - rem);
       RollTimeRelF.SetValue(roll, used);
      } catch { }
     }
     break;
    }
   }
  }

  // ==================== ROCK ====================
  public static void RockEnterPostfix(BounceBall __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)RockInfoF.GetValue(__instance);
   int pid = info.playerId;
   int rid = __instance.GetInstanceID();
   PerkRuntime.RockButtonReleased[rid] = false;
   var ab = RockAbilityF != null ? RockAbilityF.GetValue(__instance) as Ability : __instance.GetComponent<Ability>();
   if (ab != null) PerkRuntime.RockPanicDoubleCdAbilityIds.Remove(ab.GetInstanceID());
   ApplyStatic(__instance.gameObject, pid, "Rock");
   var body = RockBodyF.GetValue(__instance) as BoplBody;
   if (body != null) {
    if (PerkRuntime.Has(pid, "rock_bounce")) {
     Fix bVal = (Fix)0.85 * PerkRuntime.IncreaseFix(pid, "rock_bounce");
     body.bounciness = bVal;
     // BoplBody only copies bounciness during Init(); update DetPhysics PhysicsBody directly too!
     var circ = RockCircleF.GetValue(__instance) as DPhysicsCircle;
     if (circ != null && circ.initHasBeenCalled) {
      int cIdx = DetPhysics.Get().circles.ColliderIndex(circ.pp.instanceId);
      if (cIdx >= 0) DetPhysics.Get().circles.physicsBodies[cIdx].bounciness = bVal;
     }
    }
    int sizeStages = (int)Math.Round(PerkRuntime.Val(pid, "rock_size"));
    if (sizeStages > 0) {
     Fix target = Fix.Clamp(body.Scale + PerkRuntime.GrowthStageDelta(sizeStages), (Fix)0.3, (Fix)3L);
     body.Scale = target;
    }
   }
   bool isClone = PerkRuntime.RockClones.Contains(rid);
   // Growing Stone Unique: permanently grow player by +1 stage for rest of round (only for real Rock, not clone!)
   if (!isClone && PerkRuntime.Has(pid, "rock_perm_grow")) {
    var p = PlayerHandler.Get().GetPlayer(pid);
    if (p != null) {
     p.Scale = p.Scale + PerkRuntime.GrowthStageDelta(1);
    }
   }

   // Twin Boulder Unique: spawn a temporary Rock clone with the exact same velocity vector that disappears when it runs out!
   if (!isClone && PerkRuntime.Has(pid, "rock_clone") && body != null) {
    NamedSprite ns;
    if (Plugin.Native.TryGetValue("Rock", out ns) && ns.associatedGameObject != null) {
     try {
      Vec2 spawnPos = body.position + new Vec2((Fix)0.14, (Fix)0.04);
      var cloneGo = FixTransform.InstantiateFixed(ns.associatedGameObject, spawnPos);
      if (cloneGo != null) {
       var cloneAb = cloneGo.GetComponent<Ability>();
       var cloneBb = cloneGo.GetComponent<BounceBall>();
       if (cloneAb != null && cloneBb != null) {
        int cbid = cloneBb.GetInstanceID();
        PerkRuntime.RockClones.Add(cbid);
        PerkRuntime.RockCloneOwnerById[cbid] = pid;
        PlayerInfo cInfo = info;
        cInfo.position = spawnPos;
        cInfo.isGrounded = false;
        cInfo.currentlyAttachedGround = null;
        cInfo.ropeBody = null;
        cInfo.slimeController = null;
        cInfo.selfImposedVelocity = body.velocity;
        cInfo.externalVelocity = Vec2.zero;
        cloneAb.EnterAbility(cInfo, delegate(AbilityExitInfo exitInfo) {
         PerkRuntime.RockClones.Remove(cbid);
         PerkRuntime.RockCloneOwnerById.Remove(cbid);
         if (cloneGo != null) Updater.DestroyFix(cloneGo);
        });
        cloneBb.maxDuration = __instance.maxDuration;
        cloneBb.IsCancellable = false;
        var cloneBody = RockBodyF.GetValue(cloneBb) as BoplBody;
        if (cloneBody != null) {
         cloneBody.position = spawnPos;
         cloneBody.velocity = body.velocity;
         cloneBody.Scale = body.Scale;
        }
       } else {
        Updater.DestroyFix(cloneGo);
       }
      }
     } catch (Exception e) { Plugin.Diagnostic("RockClone spawn failed: " + e.Message); }
    }
   }
  }

  // Panic Button Unique: pressing Rock button again exits Rock form early, putting Rock on 2x cooldown!
  public static void RockLateUpdatePrefix(BounceBall __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   int rid = __instance.GetInstanceID();
   if (PerkRuntime.RockClones.Contains(rid)) return;
   var info = (PlayerInfo)RockInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (pid <= 0 || !PerkRuntime.Has(pid, "rock_panic")) return;
   var player = RockPlayerF != null ? RockPlayerF.GetValue(__instance) as Player : PlayerHandler.Get().GetPlayer(pid);
   if (player == null) return;
   bool isDown = player.AbilityButtonIsDown(info.AbilityButtonUsedIndex012);
   bool wasReleased;
   PerkRuntime.RockButtonReleased.TryGetValue(rid, out wasReleased);
   if (!isDown) {
    PerkRuntime.RockButtonReleased[rid] = true;
    return;
   }
   bool isExiting = RockIsExitingF != null && (bool)RockIsExitingF.GetValue(__instance);
   if (wasReleased && !isExiting) {
    if (RockTimeActF != null) RockTimeActF.SetValue(__instance, __instance.maxDuration + Fix.One);
    var ab = RockAbilityF != null ? RockAbilityF.GetValue(__instance) as Ability : __instance.GetComponent<Ability>();
    if (ab != null) PerkRuntime.RockPanicDoubleCdAbilityIds.Add(ab.GetInstanceID());
   }
  }

  // Prevent Sonic Shadow clone & caster from colliding with each other while rolling,
  // and prevent temporary Twin Boulder Rock clone from killing its own owner!
  public static bool MobilityCloneCollisionPrefix(PlayerCollision __instance, CollisionInformation __0, ref bool __result) {
   if (!Plugin.Active || __instance == null || __0.colliderPP.fixTrans == null) return true;
   int victimPid = __instance.GetPlayerId();
   var atkGo = __0.colliderPP.fixTrans.gameObject;
   if (atkGo == null) return true;

   var atkRoll = atkGo.GetComponent<Roll>();
   if (atkRoll != null) {
    int owner;
    if (PerkRuntime.SonicShadowOwnerByRoll.TryGetValue(atkRoll.GetInstanceID(), out owner) && owner == victimPid) {
     __result = false;
     return false;
    }
   }
   var vicRoll = __instance.GetComponent<Roll>();
   if (vicRoll != null) {
    int owner;
    if (PerkRuntime.SonicShadowOwnerByRoll.TryGetValue(vicRoll.GetInstanceID(), out owner)) {
     var atkHolder = atkGo.GetComponent<IPlayerIdHolder>();
     if (atkHolder != null && atkHolder.GetPlayerId() == owner && atkGo.GetComponent<Roll>() != null) {
      __result = false;
      return false;
     }
    }
   }
   var atkRock = atkGo.GetComponent<BounceBall>();
   if (atkRock != null) {
    int owner;
    if (PerkRuntime.RockCloneOwnerById.TryGetValue(atkRock.GetInstanceID(), out owner) && owner == victimPid) {
     __result = false;
     return false;
    }
   }
   return true;
  }

  static bool IsSameOwnerRockTwinCollision(BounceBall self, CollisionInformation col) {
   if (self == null || col.colliderPP.fixTrans == null) return false;
   var otherGo = col.colliderPP.fixTrans.gameObject;
   if (otherGo == null) return false;
   var otherRock = otherGo.GetComponent<BounceBall>();
   if (otherRock == null) return false;
   int selfId = self.GetInstanceID();
   int otherId = otherRock.GetInstanceID();
   int selfOwner = 0, otherOwner = 0;
   bool selfIsClone = PerkRuntime.RockCloneOwnerById.TryGetValue(selfId, out selfOwner);
   bool otherIsClone = PerkRuntime.RockCloneOwnerById.TryGetValue(otherId, out otherOwner);
   if (!selfIsClone && !otherIsClone) return false;
   if (!selfIsClone) selfOwner = ((PlayerInfo)RockInfoF.GetValue(self)).playerId;
   if (!otherIsClone) otherOwner = ((PlayerInfo)RockInfoF.GetValue(otherRock)).playerId;
   return selfOwner > 0 && selfOwner == otherOwner;
  }

  // Prevent violent playerCollisionBounce rocket launch between a player's Rock and their Twin Boulder clone
  // while letting DetPhysics circle-circle collision smoothly separate them!
  public static bool RockCollidePrefix(BounceBall __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return true;
   if (IsSameOwnerRockTwinCollision(__instance, __0)) return false;
   return true;
  }

  // Pinball Rock Rare (+40%/+80%/+120% bounce strength): apply lively pinball bounce impulse on wall/object collisions!
  public static void RockCollidePostfix(BounceBall __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   if (IsSameOwnerRockTwinCollision(__instance, __0)) return;
   var info = (PlayerInfo)RockInfoF.GetValue(__instance);
   int pid = info.playerId;
   double bouncePct = PerkRuntime.Val(pid, "rock_bounce");
   if (bouncePct <= 0.0) return;
   if (__0.layer != LayerMask.NameToLayer("wall") && __0.layer != LayerMask.NameToLayer("Player")) return;
   int rid = __instance.GetInstanceID();
   int lastT;
   if (PerkRuntime.RockLastBounceTick.TryGetValue(rid, out lastT) && Updater.SimulationTicks - lastT < 4) return;
   PerkRuntime.RockLastBounceTick[rid] = Updater.SimulationTicks;

   var body = RockBodyF.GetValue(__instance) as BoplBody;
   if (body == null) return;
   Vec2 n = Vec2.zero;
   if (__0.colliderPP.fixTrans != null) {
    var srr = __0.colliderPP.fixTrans.GetComponent<StickyRoundedRectangle>();
    if (srr != null && !srr.IsDestroyed) n = srr.currentNormal(body.position);
   }
   if (n == Vec2.zero) n = Vec2.NormalizedSafe(__0.normal);
   if (n == Vec2.zero) n = Vec2.up;
   if (Vec2.Dot(body.position - __0.contactPoint, n) < Fix.Zero) n = -n;

   Fix bonusFrac = PerkRuntime.FixFromDouble(bouncePct / 100.0);
   Fix spd = Vec2.Magnitude(body.velocity);
   Fix kick = Fix.Clamp(Fix.Max((Fix)12L, spd) * bonusFrac * (Fix)0.75, (Fix)6L, (Fix)45L);
   body.AddForce(n * kick, ForceMode2D.Impulse);
  }

  public static bool RockClearRopePrefix(BounceBall __instance) {
   if (!Plugin.Active || __instance == null) return true;
   var info = (PlayerInfo)RockInfoF.GetValue(__instance);
   if (info.ropeBody != null && PerkRuntime.UnbreakableRopes.Contains(info.ropeBody.indexInArray)) {
    int owner;
    if (PerkRuntime.HookOwnerByRopeIdx.TryGetValue(info.ropeBody.indexInArray, out owner) && owner != info.playerId) {
     return false; // Iron Chain prevents escaping via Rock!
    }
   }
   return true;
  }

  // ==================== DRILL ====================
  public static void DrillEnterPostfix(Drill __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)DrillInfoF.GetValue(__instance);
   int pid = info.playerId;
   ApplyStatic(__instance.gameObject, pid, "Drill");
   int did = __instance.GetInstanceID();
   PerkRuntime.DrillSkyTimer[did] = Fix.Zero;
   PerkRuntime.DrillPreSpeed.Remove(did);
   PerkRuntime.DrillWasUnderground[did] = false;
  }

  public static void DrillUpdatePrefix(Drill __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)DrillInfoF.GetValue(__instance);
   int pid = info.playerId;
   bool isDrilling = (bool)DrillIsDrillingF.GetValue(__instance);
   if (!isDrilling) return;
   bool isUnder = (bool)DrillIsUnderF.GetValue(__instance);
   var body = DrillBodyF.GetValue(__instance) as PlayerBody;
   if (body == null) return;
   int did = __instance.GetInstanceID();
   PerkRuntime.DrillPreSpeed[did] = Vec2.Magnitude(body.selfImposedVelocity);
   PerkRuntime.DrillWasUnderground[did] = isUnder;

   // Sky Drill Unique: dig through air as if terrain; die on hitting terrain; max 15s!
   if (PerkRuntime.Has(pid, "drill_air_invert")) {
    if (isUnder) {
     var col = __instance.GetComponent<PlayerCollision>();
     if (col != null) col.killPlayer(pid, true, false, CauseOfDeath.Accident);
     return;
    }
    Fix t;
    PerkRuntime.DrillSkyTimer.TryGetValue(did, out t);
    t += GameTime.FixedDeltaTime(pid, __0);
    PerkRuntime.DrillSkyTimer[did] = t;
    Fix maxDur = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "drill_air_invert"));
    if (t >= maxDur && DrillExitM != null) {
     DrillExitM.Invoke(__instance, new object[] { false });
    }
   }
  }

  public static void DrillUpdatePostfix(Drill __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)DrillInfoF.GetValue(__instance);
   int pid = info.playerId;
   bool isDrilling = (bool)DrillIsDrillingF.GetValue(__instance);
   if (!isDrilling) return;
   bool isUnder = (bool)DrillIsUnderF.GetValue(__instance);
   var body = DrillBodyF.GetValue(__instance) as PlayerBody;
   if (body == null) return;
   Fix dt = GameTime.FixedDeltaTime(pid, __0);
   if (dt <= Fix.Zero) return;

   int did = __instance.GetInstanceID();
   Fix preSpd;
   if (!PerkRuntime.DrillPreSpeed.TryGetValue(did, out preSpd)) preSpd = Vec2.Magnitude(body.selfImposedVelocity);
   bool wasUnder;
   PerkRuntime.DrillWasUnderground.TryGetValue(did, out wasUnder);
   // Vanilla Drill moves FORWARD along -body.up (not +body.up)!
   Vec2 fwd = -body.up;

   // Sky Drill Unique: dig through air as if terrain (with acceleration), die on hitting terrain
   if (PerkRuntime.Has(pid, "drill_air_invert")) {
    if (isUnder) {
     var col = __instance.GetComponent<PlayerCollision>();
     if (col != null) col.killPlayer(pid, true, false, CauseOfDeath.Accident);
     return;
    }
    Fix spd = Fix.Max(__instance.minUndergroundSpeed, preSpd) + __instance.drillstr * dt;
    if (PerkRuntime.Has(pid, "drill_accel")) {
     spd += PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "drill_accel") / 100.0) * (Fix)10L * dt;
    }
    if (spd > (Fix)55L) spd = (Fix)55L;
    body.selfImposedVelocity = fwd * spd;
    body.externalVelocity = Vec2.zero;
    return;
   }

   // Sky Skimmer Unique: dig through air with negative acceleration (slows down smoothly toward 0, never reverses; ignores drill_accel)
   if (PerkRuntime.Has(pid, "drill_air_decel") && !isUnder) {
    Fix startSpd = wasUnder ? Fix.Max(preSpd, Vec2.Magnitude(body.selfImposedVelocity)) : preSpd;
    Fix decel = (Fix)6.5 * dt;
    Fix nextSpd = Fix.Max(Fix.Zero, startSpd - decel);
    if (nextSpd > (Fix)2L) {
     body.selfImposedVelocity = fwd * nextSpd;
     body.externalVelocity = Vec2.zero;
    } else if (nextSpd > Fix.Zero) {
     body.selfImposedVelocity = fwd * nextSpd;
    }
    return;
   }

   // Deep Accel Rare: accelerate forward (-body.up) while drilling underground (ignored if Sky Skimmer owned)
   if (isUnder && PerkRuntime.Has(pid, "drill_accel") && !PerkRuntime.Has(pid, "drill_air_decel")) {
    Fix accelBonus = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "drill_accel") / 100.0) * (Fix)10L * dt;
    body.selfImposedVelocity += fwd * accelBonus;
   }
  }

  // ==================== TELEPORT ====================
  static Vec2 lastTpDeparturePos;
  static bool lastTpWasActualSwap;

  public static void TeleportCastPrefix(Teleport __instance) {
   lastTpWasActualSwap = false;
   if (!Plugin.Active || __instance == null) return;
   var ind = TpIndF.GetValue(__instance) as TeleportIndicator;
   if (ind != null && !ind.IsDestroyed) {
    lastTpWasActualSwap = true;
    var ft = TpFixTransF.GetValue(__instance) as FixTransform;
    if (ft != null) lastTpDeparturePos = ft.position;
   }
  }

  public static void TeleportCastPostfix(Teleport __instance) {
   if (!Plugin.Active || __instance == null) return;
   var ia = __instance.GetComponent<InstantAbility>();
   int pid = ia != null ? ia.GetPlayerId() : 0;
   if (pid <= 0) return;

   var ind = TpIndF.GetValue(__instance) as TeleportIndicator;
   if (ind != null && !ind.IsDestroyed) {
    ind.ownerId = pid;
    int sizeStages = (int)Math.Round(PerkRuntime.Val(pid, "tp_size"));
    if (sizeStages > 0) {
     Fix bonus = PerkRuntime.GrowthStageDelta(sizeStages) * (Fix)2L;
     ind.teleportRadius = ind.teleportRadius + bonus;
    }
   }

   if (lastTpWasActualSwap) {
    // Parting Gift Unique: leave armed Mine behind
    if (PerkRuntime.Has(pid, "tp_mine")) {
     PerkRuntime.SpawnMineAt(lastTpDeparturePos, pid);
    }
    // Temporal Reset Unique: refresh all OTHER weapon cooldowns!
    if (PerkRuntime.Has(pid, "tp_refresh")) {
     var slimes = UObj.FindObjectsOfType<SlimeController>();
     for (int i = 0; i < slimes.Length; i++) {
      var sc = slimes[i];
      if (sc == null || sc.IsDestroyed || sc.playerNumber != pid) continue;
      var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(sc) as Fix[] : null;
      if (timers == null || sc.abilities == null) continue;
      for (int s = 0; s < sc.abilities.Count && s < timers.Length; s++) {
       if (sc.abilities[s] == null) continue;
       string w;
       if (PerkRuntime.AbilityWeaponById.TryGetValue(sc.abilities[s].GetInstanceID(), out w) && w == "Teleport") continue;
       timers[s] = (Fix)100000L;
      }
     }
    }
   }
  }

  // World Shifter Unique: also teleport terrain inside both portal circles!
  public static void TeleportDoPrefix(TeleportIndicator __instance) {
   if (!Plugin.Active || __instance == null) return;
   int pid = __instance.ownerId;
   if (!PerkRuntime.Has(pid, "tp_terrain")) return;
   var ft = TpiFixTransF.GetValue(__instance) as FixTransform;
   if (ft == null) return;
   Vec2 posA = (Vec2)TpiPlayerPosF.GetValue(__instance);
   Vec2 posB = ft.position;
   Fix radA = (Fix)TpiPlayerRadF.GetValue(__instance);
   Fix radB = __instance.teleportRadius;
   Vec2 diff = posB - posA;
   PhysicsParent[] hitsA = new PhysicsParent[16];
   PhysicsParent[] hitsB = new PhysicsParent[16];
   int nA = DetPhysics.Get().circleCastRoundedRect(posA, radA, ref hitsA);
   int nB = DetPhysics.Get().circleCastRoundedRect(posB, radB, ref hitsB);
   var moved = new HashSet<int>();
   for (int i = 0; i < nA; i++) {
    if (hitsA[i].fixTrans == null || !moved.Add(hitsA[i].instanceId)) continue;
    MovePlatform(hitsA[i].fixTrans, diff);
   }
   for (int i = 0; i < nB; i++) {
    if (hitsB[i].fixTrans == null || !moved.Add(hitsB[i].instanceId)) continue;
    MovePlatform(hitsB[i].fixTrans, -diff);
   }
  }

  static void MovePlatform(FixTransform ft, Vec2 delta) {
   ft.position += delta;
   var av = ft.GetComponent<AnimateVelocity>();
   if (av != null) {
    bool prev = av.HomeIsMovable;
    av.HomeIsMovable = true;
    av.HomePosition = ft.position;
    av.HomeIsMovable = prev;
   }
  }

  // Remote Swap Unique: teleport does not affect the caster!
  public static bool TeleportObjectPrefix(TeleportIndicator __instance, FixTransform __0) {
   if (!Plugin.Active || __instance == null || __0 == null) return true;
   int pid = __instance.ownerId;
   if (!PerkRuntime.Has(pid, "tp_no_self")) return true;
   var holder = __0.GetComponent<IPlayerIdHolder>();
   if (holder != null && holder.GetPlayerId() == pid) {
    var sc = __0.GetComponent<SlimeController>();
    var ab = __0.GetComponent<AbilityMonoBehaviour>();
    if (sc != null || ab != null) return false;
   }
   return true;
  }

  // ==================== GRAPPLING HOOK ====================
  public static void HookFirePostfix(HookshotInstant __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)HookInfoF.GetValue(__instance);
   int pid = info.playerId;
   // Record owner on latest rope
   var hooks = UObj.FindObjectsOfType<RopeHook>();
   for (int i = 0; i < hooks.Length; i++) {
    if (hooks[i] == null || hooks[i].IsDestroyed) continue;
    var rb = HookRopeBodyF.GetValue(hooks[i]) as RopeBody;
    if (rb != null && rb.enabled && !PerkRuntime.HookOwnerByRopeIdx.ContainsKey(rb.indexInArray)) {
     PerkRuntime.HookOwnerByRopeIdx[rb.indexInArray] = pid;
     if (PerkRuntime.Has(pid, "hook_unbreakable")) PerkRuntime.UnbreakableRopes.Add(rb.indexInArray);
     if (PerkRuntime.Has(pid, "hook_silence")) PerkRuntime.SilencingRopes.Add(rb.indexInArray);
    }
   }
  }

  public static void HookCollidePostfix(RopeHook __instance, CollisionInformation __0) {
   if (!Plugin.Active || __instance == null) return;
   var rb = HookRopeBodyF.GetValue(__instance) as RopeBody;
   if (rb == null) return;
   int owner;
   if (!PerkRuntime.HookOwnerByRopeIdx.TryGetValue(rb.indexInArray, out owner)) {
    owner = (int)HookEndPlayerF.GetValue(__instance);
    if (owner > 0) PerkRuntime.HookOwnerByRopeIdx[rb.indexInArray] = owner;
   }
   if (owner <= 0) return;

   bool hitEnemy = false;
   SlimeController victimSlime = null;
   PlayerBody victimBody = null;
   PlayerPhysics victimPhysics = null;
   if (__0.colliderPP.fixTrans != null) {
    var go = __0.colliderPP.fixTrans.gameObject;
    victimSlime = go.GetComponent<SlimeController>();
    var amb = go.GetComponent<AbilityMonoBehaviour>();
    if (victimSlime == null && amb != null) victimSlime = amb.GetSlimeController();
    victimBody = go.GetComponent<PlayerBody>() ?? (victimSlime != null ? victimSlime.body : null);
    victimPhysics = go.GetComponent<PlayerPhysics>() ?? (victimSlime != null ? victimSlime.playerPhysics : null);
    var holder = go.GetComponent<IPlayerIdHolder>();
    int hitPid = victimSlime != null ? victimSlime.playerNumber : (holder != null ? holder.GetPlayerId() : -1);
    if (hitPid > 0 && hitPid != owner && (victimSlime != null || victimBody != null)) hitEnemy = true;
   }

   if (hitEnemy && victimBody != null) {
    // Short Leash Common: reduce rope length when attached to enemy
    if (PerkRuntime.Has(owner, "hook_short")) {
     Fix mult = PerkRuntime.ReductionFix(owner, "hook_short", 0.15);
     rb.segmentSeparation = rb.segmentSeparation * mult;
    }
    // Anchor Swap Unique: immediately swap positions between caster and enemy!
    if (PerkRuntime.Has(owner, "hook_swap")) {
     var slimes = UObj.FindObjectsOfType<SlimeController>();
     for (int i = 0; i < slimes.Length; i++) {
      if (slimes[i] != null && !slimes[i].IsDestroyed && slimes[i].playerNumber == owner && slimes[i].gameObject.activeInHierarchy) {
       Vec2 pA = slimes[i].GetPos();
       Vec2 pB = victimBody.position;
       if (slimes[i].playerPhysics != null && slimes[i].playerPhysics.IsGrounded()) slimes[i].playerPhysics.UnGround(true, false);
       if (victimPhysics != null && victimPhysics.IsGrounded()) victimPhysics.UnGround(true, false);
       slimes[i].body.position = pB;
       victimBody.position = pA;
       break;
      }
     }
    }
    // Winch Pull Unique: smoothly high-speed zip enemy all the way to caster regardless of distance (no maxStretchLength snap!)
    if (PerkRuntime.Has(owner, "hook_zip_enemy")) {
     PerkRuntime.WinchZips.Add(new WinchZipEntry {
      Rope = rb,
      PullBody = victimBody,
      PullPhysics = victimPhysics,
      DestOwnerId = owner,
      PullEnemyToOwner = true,
      TimeLeft = (Fix)0.65
     });
    }
   } else if (__0.layer == LayerMask.NameToLayer("wall")) {
    // Zip Line Unique: smoothly high-speed zip self along rope to terrain destination!
    if (PerkRuntime.Has(owner, "hook_zip_self")) {
     var slimes = UObj.FindObjectsOfType<SlimeController>();
     for (int i = 0; i < slimes.Length; i++) {
      if (slimes[i] != null && !slimes[i].IsDestroyed && slimes[i].playerNumber == owner && slimes[i].gameObject.activeInHierarchy) {
       PerkRuntime.WinchZips.Add(new WinchZipEntry {
        Rope = rb,
        PullBody = slimes[i].body,
        PullPhysics = slimes[i].playerPhysics,
        DestOwnerId = owner,
        PullEnemyToOwner = false,
        TimeLeft = (Fix)0.65
       });
       break;
      }
     }
    }
   }
  }

  // If the platform/object that a RopeAttachment is anchored to gets deleted/vanished, allow Iron Chain to detach cleanly
  // instead of leaving a dangling rope dragging the hooked player downward!
  public static void RopeAttachmentDetachPrefix(RopeAttachment __instance) {
   if (!Plugin.Active || __instance == null) return;
   bool isPlat = RaIsPlatF != null && (bool)RaIsPlatF.GetValue(__instance);
   bool anchorGone = false;
   if (isPlat) {
    var plat = RaPlatF != null ? RaPlatF.GetValue(__instance) as StickyRoundedRectangle : null;
    if (plat == null || plat.IsDestroyed || !plat.gameObject.activeInHierarchy) anchorGone = true;
   } else {
    var par = RaParentF != null ? RaParentF.GetValue(__instance) as FixTransform : null;
    if (par == null || par.IsDestroyed || !par.gameObject.activeInHierarchy) anchorGone = true;
   }
   if (anchorGone) {
    PerkRuntime.AllowForcedRopeDetach = true;
    var rb = RaRopeF != null ? RaRopeF.GetValue(__instance) as RopeBody : null;
    if (rb != null) {
     PerkRuntime.UnbreakableRopes.Remove(rb.indexInArray);
     rb.enabled = false;
     rb.disabledThisFrame = true;
     var pbs = UObj.FindObjectsOfType<PlayerBody>();
     for (int i = 0; i < pbs.Length; i++) {
      if (pbs[i] != null && !pbs[i].IsDestroyed && pbs[i].ropeBody == rb) {
       pbs[i].ropeBody = null;
      }
     }
    }
   }
  }

  public static void RopeAttachmentDetachPostfix() {
   PerkRuntime.AllowForcedRopeDetach = false;
  }

  // Iron Chain Unique: enemies cannot break hook via stretch, jump, or abilities (unless owner dies or anchor platform is deleted!)
  public static bool RopeDetachPrefix(RopeBody __instance) {
   if (!Plugin.Active || __instance == null) return true;
   if (PerkRuntime.AllowForcedRopeDetach) return true;
   if (!PerkRuntime.UnbreakableRopes.Contains(__instance.indexInArray)) return true;
   int owner;
   if (!PerkRuntime.HookOwnerByRopeIdx.TryGetValue(__instance.indexInArray, out owner)) return true;
   var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(owner) : null;
   if (p == null || !p.IsAlive) return true;
   return false;
  }

  public static void PlayerBodyRopePrefix(PlayerBody __instance) {
   if (!Plugin.Active || __instance == null || __instance.ropeBody == null || !__instance.ropeBody.enabled) return;
   int rIdx = __instance.ropeBody.indexInArray;
   if (!PerkRuntime.UnbreakableRopes.Contains(rIdx)) return;
   int owner;
   if (!PerkRuntime.HookOwnerByRopeIdx.TryGetValue(rIdx, out owner)) return;
   var sc = __instance.GetComponent<SlimeController>();
   if (sc == null || sc.playerNumber == owner) return;
   // Clamp enemy inside maxStretchLength so stretch-break never fires
   int anchorIdx = __instance.topAttachment ? __instance.ropeBody.segmentCount - 1 : 0;
   Vec2 anchor = __instance.ropeBody.segment[anchorIdx];
   Vec2 delta = __instance.position - anchor;
   Fix maxLen = __instance.ropeBody.segmentSeparation * (Fix)__instance.ropeBody.segmentCount + (Fix)1.5;
   Fix dist = Vec2.Magnitude(delta);
   if (dist > maxLen && dist > Fix.Zero) {
    __instance.position = anchor + (delta / dist) * maxLen;
   }
  }

  // ==================== INVISIBILITY ====================
  public static void InvisCastPostfix(Invisibility __instance) {
   if (!Plugin.Active || __instance == null) return;
   var ia = __instance.GetComponent<InstantAbility>();
   int pid = ia != null ? ia.GetPlayerId() : 0;
   if (pid <= 0) return;

   // Ethereal Form Unique: invincible while invisible
   if (PerkRuntime.Has(pid, "invis_invinc")) {
    var slimes = UObj.FindObjectsOfType<SlimeController>();
    for (int i = 0; i < slimes.Length; i++) {
     if (slimes[i] != null && !slimes[i].IsDestroyed && slimes[i].playerNumber == pid) {
      PerkRuntime.SetCustomInvulnerable(slimes[i].GetPlayerCollision(), InvulnBits.Invisibility, true);
     }
    }
   }

   // Clean Escape Unique: immediately hide any active goop trail blobs on cast!
   if (PerkRuntime.Has(pid, "invis_no_trail")) {
    var trails = UObj.FindObjectsOfType<SlimeTrailHandler>();
    for (int i = 0; i < trails.Length; i++) {
     var th = trails[i];
     if (th == null) continue;
     var tsc = TrailSlimeF != null ? TrailSlimeF.GetValue(th) as SlimeController : null;
     if (tsc != null && tsc.playerNumber == pid && !PerkRuntime.ActiveDecoySlimes.Contains(tsc.GetInstanceID())) {
      HideTrailBlobs(th);
     }
    }
   }

   // Decoy Clone Unique: leaves a 3s hologram clone w/ abilities (cannot use them) that stays 100% VISIBLE and pops into smoke when hit!
   if (PerkRuntime.Has(pid, "invis_decoy")) {
    var slimes = UObj.FindObjectsOfType<SlimeController>();
    var player = PlayerHandler.Get().GetPlayer(pid);
    for (int i = 0; i < slimes.Length; i++) {
     var sc = slimes[i];
     if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy || sc.playerNumber != pid) continue;
     if (PerkRuntime.ActiveDecoySlimes.Contains(sc.GetInstanceID())) continue;
     var col = sc.GetPlayerCollision();
     if (col != null && player != null) {
      var decoy = col.SpawnClone(player, sc, sc.GetPos());
      if (decoy != null) {
       // Never count hologram decoy in playersAndClonesStillAlive so it can NEVER stall a round or consume Revive!
       if (player.playersAndClonesStillAlive > 1) player.playersAndClonesStillAlive--;
       decoy.isAbilitylessClone = true;
       PerkRuntime.ActiveDecoySlimes.Add(decoy.GetInstanceID());
       var rens = decoy.GetComponentsInChildren<SpriteRenderer>(true);
       for (int r = 0; r < rens.Length; r++) {
        if (rens[r] != null) {
         PerkRuntime.ActiveDecoyRenderers.Add(rens[r].GetInstanceID());
         Color c = rens[r].color;
         c.a = 1f;
         rens[r].color = c;
        }
       }
       decoy.ReSpawn(sc.GetPos());
       decoy.Spawn();
       Fix dur = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "invis_decoy"));
       PerkRuntime.Decoys.Add(new DecoyEntry { Slime = decoy, OwnerId = pid, TimeLeft = dur });
      }
     }
     break;
    }
   }
  }

  // Keep Decoy Clone completely visible (alpha = 1) even while its owner Player.isInvisible == true!
  public static bool InvisSetAlphaPrefix(Player __0, SpriteRenderer __1) {
   if (!Plugin.Active || __1 == null) return true;
   if (PerkRuntime.ActiveDecoyRenderers.Contains(__1.GetInstanceID())) {
    Color c = __1.color;
    c.a = 1f;
    __1.color = c;
    return false;
   }
   return true;
  }

  static void HideTrailBlobs(SlimeTrailHandler th) {
   if (th == null || TrailBlobsF == null) return;
   var blobs = TrailBlobsF.GetValue(th) as List<GameObject>;
   if (blobs == null) return;
   for (int i = 0; i < blobs.Count; i++) {
    if (blobs[i] != null && blobs[i].activeSelf) blobs[i].SetActive(false);
   }
  }

  public static void InvisUpdatePlayerPrefix(Player __instance, Fix __0) {
   if (!Plugin.Active || __instance == null) return;
   int pid = __instance.Id;
   if (!__instance.isInvisible) {
    // Ensure invincibility bit cleared once invisibility ends
    if (PerkRuntime.Has(pid, "invis_invinc")) {
     var slimes = UObj.FindObjectsOfType<SlimeController>();
     for (int i = 0; i < slimes.Length; i++) {
      if (slimes[i] != null && !slimes[i].IsDestroyed && slimes[i].playerNumber == pid) {
       PerkRuntime.SetCustomInvulnerable(slimes[i].GetPlayerCollision(), InvulnBits.Invisibility, false);
      }
     }
    }
    return;
   }
   // Lingering Cloak Common (+25%/tier duration): slow down timeSpentInvisible clock
   Fix durMul = PerkRuntime.IncreaseFix(pid, "invis_duration");
   if (durMul > Fix.One) {
    Fix dt = GameTime.FixedDeltaTime(pid, __0);
    __instance.timeSpentInvisible = __instance.timeSpentInvisible + dt / durMul - dt;
   }
  }

  public static bool SlimeTrailPrefix(SlimeTrailHandler __instance) {
   if (!Plugin.Active || __instance == null) return true;
   var sc = TrailSlimeF != null ? TrailSlimeF.GetValue(__instance) as SlimeController : null;
   if (sc == null) return true;
   if (PerkRuntime.ActiveDecoySlimes.Contains(sc.GetInstanceID())) return true;
   if (PerkRuntime.IsPlayerInvisible(sc.playerNumber) && PerkRuntime.Has(sc.playerNumber, "invis_no_trail")) {
    HideTrailBlobs(__instance);
    return false;
   }
   return true;
  }

  // ==================== OUT-OF-BOUNDS: ROCK WRAP & TELEPORT SAFETY ====================
  public static bool OutOfBoundsPrefix(DestroyIfOutsideSceneBounds __instance) {
   if (!Plugin.Active || __instance == null) return true;
   var ft = BoundsFixTransF != null ? BoundsFixTransF.GetValue(__instance) as FixTransform : __instance.GetComponent<FixTransform>();
   if (ft == null) return true;

   // Check if actually outside bounds (exact match to DestroyIfOutsideSceneBounds.UpdateSim)
   Vec2 pos = ft.position;
   Fix botY = Constants.isSpaceLevel ? SceneBounds.Camera_YMin : SceneBounds.WaterHeight;
   Fix topY = SceneBounds.BlastZone_YMax;
   Fix leftX = SceneBounds.BlastZone_XMin;
   Fix rightX = SceneBounds.BlastZone_XMax;
   bool outBottom = __instance.DestroyIfTooFarY && pos.y < botY;
   bool outTop = __instance.DestroyIfTooFarY && !__instance.DoNotDestroyUp && pos.y > topY;
   bool outLeft = __instance.DestroyIfTooFarX && pos.x < leftX;
   bool outRight = __instance.DestroyIfTooFarX && pos.x > rightX;
   if (!outBottom && !outTop && !outLeft && !outRight) return true;

   // 0. Collision Detection Unique (Roll): reverse rolling direction when hitting a stage kill edge instead of dying!
   var roll = __instance.GetComponent<Roll>();
   if (roll != null && !roll.IsDestroyed && roll.gameObject.activeInHierarchy) {
    bool isCharging = RollIsChargingF != null && (bool)RollIsChargingF.GetValue(roll);
    if (!isCharging) {
     var info = (PlayerInfo)RollInfoF.GetValue(roll);
     if (PerkRuntime.Has(info.playerId, "roll_edge_bounce")) {
      int rid = roll.GetInstanceID();
      int lastFlip;
      if (!PerkRuntime.RollEdgeBounceLastTick.TryGetValue(rid, out lastFlip) || Updater.SimulationTicks - lastFlip >= 4) {
       PerkRuntime.RollEdgeBounceLastTick[rid] = Updater.SimulationTicks;
       bool mr = !(bool)RollMovingRightF.GetValue(roll);
       RollMovingRightF.SetValue(roll, mr);
       int dirSign = mr ? -1 : 1;
       roll.transform.localScale = new Vector3(Mathf.Abs(roll.transform.localScale.y) * dirSign, roll.transform.localScale.y, roll.transform.localScale.z);
       var phy = RollPhyF != null ? RollPhyF.GetValue(roll) as PlayerPhysics : null;
       var rBody = RollBodyF != null ? RollBodyF.GetValue(roll) as PlayerBody : null;
       if (phy != null && rBody != null && phy.IsGrounded()) {
        var hopBuf = RollHopBufF != null ? RollHopBufF.GetValue(roll) as int[] : new int[4];
        if (hopBuf == null) hopBuf = new int[4];
        Fix nudgeSpd = mr ? (Fix)24L : (Fix)(-24L);
        phy.MoveAlongCurrentPlatFormSwapIfBlocked(rBody, phy.radius, nudgeSpd, (Fix)0.06, ref hopBuf);
        phy.AlignToGround();
       }
      }
      return false;
     }
    }
   }

   // 1. Portal Boulder Unique (Rock): wrap to opposite side!
   var rock = __instance.GetComponent<BounceBall>();
   if (rock != null && !rock.IsDestroyed) {
    var info = (PlayerInfo)RockInfoF.GetValue(rock);
    if (PerkRuntime.Has(info.playerId, "rock_wrap")) {
     Vec2 newPos = pos;
     if (outBottom) newPos.y = topY - (Fix)2L;
     else if (outTop) newPos.y = botY + (Fix)2L;
     if (outLeft) newPos.x = rightX - (Fix)2L;
     else if (outRight) newPos.x = leftX + (Fix)2L;
     ft.position = newPos;
     var rb = RockBodyF.GetValue(rock) as BoplBody;
     if (rb != null) rb.position = newPos;
     return false;
    }
   }

   // 2. Emergency Recall Unique (Teleport): if falling OOB & marker placed & Teleport ready -> auto-use!
   var sc = __instance.GetComponent<SlimeController>();
   if (sc != null && !sc.IsDestroyed && PerkRuntime.Has(sc.playerNumber, "tp_safety")) {
    if (sc.abilities != null) {
     var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(sc) as Fix[] : null;
     for (int i = 0; i < sc.abilities.Count; i++) {
      var ab = sc.abilities[i];
      if (ab == null || ab.IsDestroyed) continue;
      var tp = ab.GetComponent<Teleport>();
      if (tp == null) continue;
      var ind = TpIndF.GetValue(tp) as TeleportIndicator;
      bool ready = timers == null || i >= timers.Length || timers[i] >= ab.GetCooldown();
      if (ind != null && !ind.IsDestroyed && ready) {
       // Auto-cast teleport!
       tp.CastAbility();
       if (timers != null && i < timers.Length) timers[i] = Fix.Zero;
       if (sc.body != null) { sc.body.selfImposedVelocity = Vec2.zero; sc.body.externalVelocity = Vec2.zero; }
       return false;
      }
     }
    }
   }
   return true;
  }
 }
}
