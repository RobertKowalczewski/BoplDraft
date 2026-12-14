using System;
using System.Collections.Generic;
using System.Reflection;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UObj = UnityEngine.Object;

namespace BoplDraft {
 internal sealed class DemonicCosmeticSet {
  public GameObject Root;
  public SpriteRenderer BrowsRen;
  public SpriteRenderer EyesRen;
  public SpriteRenderer HornsRen;
  public int LastCurseCount = -1;
 }

 internal sealed class FakeProjectileVisual {
  public GameObject Go;
  public Vector2 Vel;
  public float Life;
  public float MaxLife;
  public bool AffectedByGravity;
  public float SpinSpeed;
  public bool IsBeam;
  public SpriteRenderer Ren;
 }

 internal sealed class PoisonTrailBlob {
  public int OwnerId;
  public StickyRoundedRectangle Platform;
  public Fix LocalPlatPos;
  public Vec2 WorldPos;
  public Vec2 WorldNormal;
  public Fix Age;
  public bool Armed;
  public GameObject VisualGo;
  public SpriteRenderer VisualRen;
 }

 internal sealed class SonarBlip {
  public Vector2 WorldPos;
  public Color Color;
  public float BornAt;
  public float Size;
 }

 internal sealed class FloatingAlert {
  public Vector3 WorldPos;
  public string Text;
  public Color Color;
  public float BornAt;
  public float Duration;
 }

 internal sealed class PhantomCloneState {
  public GameObject Go;
  public SpriteRenderer Ren;
  public int ImitatedPlayerId;
  public bool Alive;
  public bool KilledThisRound;
  public Vector2 Pos;
  public Vector2 Vel;
  public bool Grounded;
  public StickyRoundedRectangle AttachedPlat;
  public Fix LocalPlatPos;
  public float DetachCooldown;
  public float MoveDir = 1f;
  public float DecisionTimer;
  public float JumpTimer;
  public float ShootTimer;
  public float LungeTimer;
  public float AnimPhase;
  public int WeaponCycleIdx;
  public int SortingLayerId;
  public int SortingOrder;
  public readonly List<FakeProjectileVisual> FakeShots = new List<FakeProjectileVisual>();
 }

 internal static class NegativePerks {
  // Cached reflection fields for shared simulation curses
  static readonly FieldInfo PhySlipF = AccessTools.Field(typeof(PlayerPhysics), "PlatformSlipperyness01");
  static readonly FieldInfo PhyIceSlipF = AccessTools.Field(typeof(PlayerPhysics), "IcePlatformSlipperyness01");
  static readonly FieldInfo PhyAccelF = AccessTools.Field(typeof(PlayerPhysics), "accel");
  static readonly FieldInfo PhyJumpF = AccessTools.Field(typeof(PlayerPhysics), "jumpStrength");
  static readonly FieldInfo PhyPlayerIdF = AccessTools.Field(typeof(PlayerPhysics), "playerIdHolder");
  static readonly FieldInfo SlimeAbilitiesF = AccessTools.Field(typeof(SlimeController), "abilities");
  static readonly FieldInfo SlimeReadyIndF = AccessTools.Field(typeof(SlimeController), "AbilityReadyIndicators");
  static readonly FieldInfo SlimeSpriteRenF = AccessTools.Field(typeof(SlimeController), "spriteRen");
  static readonly FieldInfo SlimeIsInAbF = AccessTools.Field(typeof(SlimeController), "isInAbility");
  static readonly FieldInfo SlimeTimersF = AccessTools.Field(typeof(SlimeController), "abilityCooldownTimers");
  static readonly FieldInfo SlimeColF = AccessTools.Field(typeof(SlimeController), "playerCollision");
  static readonly MethodInfo SlimeEnterAbM = AccessTools.Method(typeof(SlimeController), "EnterAbility");
  static readonly MethodInfo SlimeIsReadyM = AccessTools.Method(typeof(SlimeController), "isAbilityReady");
  static readonly MethodInfo SlimeIsCastableM = AccessTools.Method(typeof(SlimeController), "isAbilityCastable");

  // Cached reflection fields for indicators, camera, and real weapon projectile sprites
  static readonly FieldInfo AriFollowF = AccessTools.Field(typeof(AbilityReadyIndicator), "followTrans");
  static readonly FieldInfo AriSpriteRenF = AccessTools.Field(typeof(AbilityReadyIndicator), "spriteRen");
  static readonly FieldInfo FtLeaderF = AccessTools.Field(typeof(FollowTransform), "Leader");
  static readonly FieldInfo FtPosOffsetF = AccessTools.Field(typeof(FollowTransform), "PositionOffset");
  static readonly FieldInfo PlayerInputsF = AccessTools.Field(typeof(Player), "Inputs");
  static readonly Type InputProfileT = typeof(Player).GetNestedType("InputProfile", BindingFlags.Public | BindingFlags.NonPublic);
  static readonly FieldInfo IpBtn1F = InputProfileT != null ? InputProfileT.GetField("firstAbilityButton_IS_DOWN", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) : null;
  static readonly FieldInfo IpBtn2F = InputProfileT != null ? InputProfileT.GetField("secondAbilityButton_IS_DOWN", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) : null;
  static readonly FieldInfo IpBtn3F = InputProfileT != null ? InputProfileT.GetField("thirdAbilityButton_IS_DOWN", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) : null;
  static readonly FieldInfo CamCameraF = AccessTools.Field(typeof(PlayerAverageCamera), "camera");
  static readonly FieldInfo CamMinZoomF = AccessTools.Field(typeof(PlayerAverageCamera), "MIN_ZOOM");
  static readonly FieldInfo CamMaxZoomF = AccessTools.Field(typeof(PlayerAverageCamera), "MAX_ZOOM");
  static readonly FieldInfo CamMinHeightF = AccessTools.Field(typeof(PlayerAverageCamera), "MinHeightAboveFloor");
  static readonly FieldInfo CamOutsideXF = AccessTools.Field(typeof(PlayerAverageCamera), "outsideLevelX");
  static readonly FieldInfo BowArrowF = AccessTools.Field(typeof(BowTransform), "Arrow");
  static readonly FieldInfo ThrowItemPrefabF = AccessTools.Field(typeof(ThrowItem2), "ItemPrefab");
  static readonly FieldInfo SparkPrefabF = AccessTools.Field(typeof(SparkShot), "SparkPrefab");

  // Shared deterministic per-round curse state (cleared on ResetRound)
  static readonly Dictionary<int, Fix> BasePlatformSlip = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseIceSlip = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseAccel = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> HotFeetTimers = new Dictionary<int, Fix>();
  static readonly Dictionary<int, int> PogoGroundTicks = new Dictionary<int, int>();
  static readonly Dictionary<int, Fix[]> OverheatTimers = new Dictionary<int, Fix[]>();
  static readonly Dictionary<int, int> LastUsedAbilityInstId = new Dictionary<int, int>();
  static readonly Dictionary<int, Fix> ShuffleTimers = new Dictionary<int, Fix>();
  static readonly Dictionary<int, int> ShuffleCounts = new Dictionary<int, int>();
  static readonly Dictionary<int, int[]> ShuffleSlotToButton = new Dictionary<int, int[]>();
  static readonly Dictionary<int, Fix> FuseTimers = new Dictionary<int, Fix>();
  static readonly Dictionary<int, bool> FuseDisarmed = new Dictionary<int, bool>();
  static readonly Dictionary<int, int> FuseStartKills = new Dictionary<int, int>();
  static readonly Dictionary<int, float> FuseDefusedShownUntil = new Dictionary<int, float>();
  static readonly Dictionary<int, int> ForcedSlotByPlayer = new Dictionary<int, int>();
  static readonly Dictionary<int, Fix> ForcedTimerByPlayer = new Dictionary<int, Fix>();
  static readonly Dictionary<int, int> ForcedRollCountByPlayer = new Dictionary<int, int>();
  static readonly Dictionary<int, int> LastEatenCountByPlayer = new Dictionary<int, int>();
  static readonly Dictionary<int, Vec2> LastPoisonDropPos = new Dictionary<int, Vec2>();
  static readonly List<PoisonTrailBlob> PoisonBlobs = new List<PoisonTrailBlob>();
  static readonly Dictionary<int, DemonicCosmeticSet> DemonicCosmetics = new Dictionary<int, DemonicCosmeticSet>();
  static readonly List<FloatingAlert> Alerts = new List<FloatingAlert>();
  static Vector3[] canonicalIndicatorOffsets;

  // Client-only visual curse state
  static Sprite browsSprite, eyesSprite, hornsSprite, puffSprite, fakeShotSprite, poisonBlobSprite, beamLineSprite;
  static Texture2D whiteTex, dotTex, ringTex, bombTex, flashlightTex, echoMaskTex;
  static Color32[] flashlightPixels, echoMaskPixels;
  static int flashlightLastFrame = -1;
  static int echoMaskLastFrame = -1;
  static readonly List<SonarBlip> SonarBlips = new List<SonarBlip>();
  static readonly List<RaycastInformation> EchoRayHits = new List<RaycastInformation>(16);
  static readonly Dictionary<int, Vec2> LastKnownPlayerPos = new Dictionary<int, Vec2>();
  static readonly List<Vector3> EchoRevealCircles = new List<Vector3>(32); // x=u*aspect, y=v, z=radius
  static float sonarAngleOffset;
  static float lastSonarScanTime;
  static PhantomCloneState phantom;
  static readonly System.Random clientRng = new System.Random();
  static GUIStyle hudStyleBold, hudStyleSmall;

  // Out of Body (Client-only camera follow state)
  static int outOfBodyTargetId = -1;
  static bool outOfBodyInitialized;
  static Vector3 outOfBodyCamPos;
  static float outOfBodyZoom;

  const int MaskW = 160;
  const int MaskH = 90;
  const int EchoMaskW = 200;
  const int EchoMaskH = 112;

  public static void InstallPatches(Harmony h) {
   h.Patch(AccessTools.Method(typeof(PlayerPhysics), "Move"), new HarmonyMethod(typeof(NegativePerks), "ButterMovePrefix"), null);
   // Mirror Brain: reverse movement inputs
   h.Patch(AccessTools.Method(typeof(Player), "InputVector"), null, new HarmonyMethod(typeof(NegativePerks), "MirrorInputPostfix"));
   // Shuffled Deck (1, 2, or 3 abilities): remap physical buttons 1/2/3 cleanly
   h.Patch(AccessTools.Method(typeof(Player), "AbilityButton_1_IsDown"), null, new HarmonyMethod(typeof(NegativePerks), "ShuffleButton1Postfix"));
   h.Patch(AccessTools.Method(typeof(Player), "AbilityButton_2_IsDown"), null, new HarmonyMethod(typeof(NegativePerks), "ShuffleButton2Postfix"));
   h.Patch(AccessTools.Method(typeof(Player), "AbilityButton_3_IsDown"), null, new HarmonyMethod(typeof(NegativePerks), "ShuffleButton3Postfix"));
   // Blindfolded: hide ability icons and cooldown indicators (also after FollowTransform.LateUpdate which re-enables Renderers!)
   h.Patch(AccessTools.Method(typeof(AbilityReadyIndicator), "Update"), null, new HarmonyMethod(typeof(NegativePerks), "BlindfoldIndicatorPostfix"));
   h.Patch(AccessTools.Method(typeof(AbilityReadyIndicator), "SetCooldownProgress"), null, new HarmonyMethod(typeof(NegativePerks), "BlindfoldIndicatorPostfix"));
   h.Patch(AccessTools.Method(typeof(FollowTransform), "LateUpdate"), null, new HarmonyMethod(typeof(NegativePerks), "BlindfoldFollowLateUpdatePostfix"));
   // Out of Body: client-only camera POV follows another living player
   h.Patch(AccessTools.Method(typeof(PlayerAverageCamera), "LateUpdate"), null, new HarmonyMethod(typeof(NegativePerks), "OutOfBodyCameraPostfix"));
   // Variety Act & Simon Says: count REAL activations on cancellable charge abilities (cancelling does NOT count!)
   var actHook = new HarmonyMethod(typeof(NegativePerks), "OnChargeAbilityActivated");
   h.Patch(AccessTools.Method(typeof(CastSpell), "Cast"), null, actHook);
   h.Patch(AccessTools.Method(typeof(BowTransform), "Shoot"), null, actHook);
   h.Patch(AccessTools.Method(typeof(ThrowItem2), "Fire"), null, actHook);
   h.Patch(AccessTools.Method(typeof(SparkShot), "Fire"), null, actHook);
   h.Patch(AccessTools.Method(typeof(Roll), "ReleaseDash"), null, actHook);
   h.Patch(AccessTools.Method(typeof(MeteorSmash), "Dash"), null, actHook);
   h.Patch(AccessTools.Method(typeof(MachoThrow2), "Fire"), null, actHook);
   h.Patch(AccessTools.Method(typeof(PlatformTransform), "CreatePlatform"), null, actHook);
  }

  public static void ResetRound() {
   BasePlatformSlip.Clear();
   BaseIceSlip.Clear();
   BaseAccel.Clear();
   HotFeetTimers.Clear();
   PogoGroundTicks.Clear();
   OverheatTimers.Clear();
   LastUsedAbilityInstId.Clear();
   ShuffleTimers.Clear();
   ShuffleCounts.Clear();
   ShuffleSlotToButton.Clear();
   FuseTimers.Clear();
   FuseDisarmed.Clear();
   FuseStartKills.Clear();
   FuseDefusedShownUntil.Clear();
   ForcedSlotByPlayer.Clear();
   ForcedTimerByPlayer.Clear();
   ForcedRollCountByPlayer.Clear();
   LastEatenCountByPlayer.Clear();
   LastPoisonDropPos.Clear();
   CleanupPoisonBlobs();
   Alerts.Clear();
   SonarBlips.Clear();
   LastKnownPlayerPos.Clear();
   outOfBodyTargetId = -1;
   outOfBodyInitialized = false;
   CleanupCosmetics();
   CleanupPhantom();
  }

  static void CleanupPoisonBlobs() {
   for (int i = 0; i < PoisonBlobs.Count; i++) {
    if (PoisonBlobs[i].VisualGo != null) {
     try { UObj.Destroy(PoisonBlobs[i].VisualGo); } catch { }
    }
   }
   PoisonBlobs.Clear();
  }

  static void RemovePoisonBlobsForPlayer(int pid) {
   for (int i = PoisonBlobs.Count - 1; i >= 0; i--) {
    if (PoisonBlobs[i].OwnerId == pid) {
     if (PoisonBlobs[i].VisualGo != null) {
      try { UObj.Destroy(PoisonBlobs[i].VisualGo); } catch { }
     }
     PoisonBlobs.RemoveAt(i);
    }
   }
   LastPoisonDropPos.Remove(pid);
  }

  static void CleanupCosmetics() {
   foreach (var kv in DemonicCosmetics) {
    if (kv.Value != null && kv.Value.Root != null) {
     try { UObj.Destroy(kv.Value.Root); } catch { }
    }
   }
   DemonicCosmetics.Clear();
  }

  static void CleanupPhantom() {
   if (phantom != null) {
    if (phantom.Go != null) { try { UObj.Destroy(phantom.Go); } catch { } }
    for (int i = 0; i < phantom.FakeShots.Count; i++) {
     if (phantom.FakeShots[i].Go != null) { try { UObj.Destroy(phantom.FakeShots[i].Go); } catch { } }
    }
    phantom.FakeShots.Clear();
    phantom = null;
   }
  }

  static void AddAlert(Vector3 worldPos, string text, Color col, float duration = 1.6f) {
   Alerts.Add(new FloatingAlert {
    WorldPos = worldPos, Text = text, Color = col, BornAt = Time.realtimeSinceStartup, Duration = duration
   });
  }

  // ==================== MIRROR BRAIN (REVERSED MOVEMENT) ====================
  public static void MirrorInputPostfix(Player __instance, ref Vec2 __result) {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting || __instance == null) return;
   if (PerkRuntime.Has(__instance.Id, "neg_reverse_move")) {
    __result = -__result;
   }
  }

  // ==================== SHUFFLED DECK BUTTON REMAPPING (100% LOCKSTEP-SAFE: READS Player.Inputs, NOT localInputs!) ====================
  static bool ReadSyncedAbilityButton(Player p, int physSlot) {
   if (p == null || PlayerInputsF == null) return false;
   object inputsObj = PlayerInputsF.GetValue(p);
   if (inputsObj == null) return false;
   if (physSlot == 0 && IpBtn1F != null) return (bool)IpBtn1F.GetValue(inputsObj);
   if (physSlot == 1 && IpBtn2F != null) return (bool)IpBtn2F.GetValue(inputsObj);
   if (physSlot == 2 && IpBtn3F != null) return (bool)IpBtn3F.GetValue(inputsObj);
   return false;
  }

  static void RemapAbilityButton(Player p, int logicalSlot, ref bool result) {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting || p == null) return;
   int[] map;
   if (!ShuffleSlotToButton.TryGetValue(p.Id, out map) || map == null || logicalSlot < 0 || logicalSlot >= map.Length) return;
   result = ReadSyncedAbilityButton(p, map[logicalSlot]);
  }

  public static void ShuffleButton1Postfix(Player __instance, ref bool __result) { RemapAbilityButton(__instance, 0, ref __result); }
  public static void ShuffleButton2Postfix(Player __instance, ref bool __result) { RemapAbilityButton(__instance, 1, ref __result); }
  public static void ShuffleButton3Postfix(Player __instance, ref bool __result) { RemapAbilityButton(__instance, 2, ref __result); }

  // ==================== BLINDFOLDED (HIDE ABILITIES & COOLDOWNS) ====================
  static void HideIndicatorIfBlindfolded(AbilityReadyIndicator ind) {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting || ind == null) return;
   var ft = AriFollowF != null ? AriFollowF.GetValue(ind) as FollowTransform : ind.GetComponent<FollowTransform>();
   if (ft == null) return;
   var leader = FtLeaderF != null ? FtLeaderF.GetValue(ft) as Transform : null;
   if (leader == null) return;
   var sc = leader.GetComponent<SlimeController>();
   if (sc == null || !PerkRuntime.Has(sc.playerNumber, "neg_blind_hud")) return;

   ind.transform.localScale = Vector3.zero;
   var sr = AriSpriteRenF != null ? AriSpriteRenF.GetValue(ind) as SpriteRenderer : ind.GetComponent<SpriteRenderer>();
   if (sr != null) {
    sr.enabled = false;
    sr.color = new Color(1f, 1f, 1f, 0f);
   }
   var childRens = ind.GetComponentsInChildren<Renderer>(true);
   for (int i = 0; i < childRens.Length; i++) {
    if (childRens[i] != null) childRens[i].enabled = false;
   }
  }

  public static void BlindfoldIndicatorPostfix(AbilityReadyIndicator __instance) {
   HideIndicatorIfBlindfolded(__instance);
  }

  public static void BlindfoldFollowLateUpdatePostfix(FollowTransform __instance) {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting || __instance == null) return;
   var ind = __instance.GetComponent<AbilityReadyIndicator>();
   if (ind != null) HideIndicatorIfBlindfolded(ind);
  }

  // ==================== OUT OF BODY (CLIENT-ONLY OTHER PLAYER POV) ====================
  public static void OutOfBodyCameraPostfix(PlayerAverageCamera __instance) {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting || __instance == null) {
    outOfBodyInitialized = false;
    return;
   }
   SlimeController cursedSlime;
   Vec2 cursedPos;
   var localP = GetLocalCursedPlayer("neg_other_pov", out cursedSlime, out cursedPos);
   if (localP == null) {
    outOfBodyInitialized = false;
    return;
   }
   var ph = PlayerHandler.Get();
   if (ph == null) return;
   var players = ph.PlayerList();
   if (players == null || players.Count < 2) return;

   // Keep tracking the current target until they die, then smoothly switch to another living player
   Player target = null;
   if (outOfBodyTargetId > 0 && outOfBodyTargetId != localP.Id) {
    var existing = ph.GetPlayer(outOfBodyTargetId);
    if (existing != null && existing.IsAlive) target = existing;
   }
   if (target == null) {
    var enemies = new List<Player>();
    var others = new List<Player>();
    for (int i = 0; i < players.Count; i++) {
     var p = players[i];
     if (p == null || !p.IsAlive || p.Id == localP.Id) continue;
     others.Add(p);
     if (PerkRuntime.AreEnemies(localP.Id, p.Id)) enemies.Add(p);
    }
    var pool = enemies.Count > 0 ? enemies : others;
    if (pool.Count == 0) return;
    target = pool[clientRng.Next(pool.Count)];
    outOfBodyTargetId = target.Id;
   }

   Vec2 targetPos;
   SlimeController targetSlime;
   if (!TryGetActivePlayerWorldPos(target.Id, out targetPos, out targetSlime)) {
    targetPos = target.Position;
   }

   Camera cam = CamCameraF != null ? CamCameraF.GetValue(__instance) as Camera : Camera.main;
   if (cam == null) return;
   float minZoom = CamMinZoomF != null ? (float)CamMinZoomF.GetValue(__instance) : 10f;
   float maxZoom = CamMaxZoomF != null ? (float)CamMaxZoomF.GetValue(__instance) : 24f;
   float minHeight = CamMinHeightF != null ? (float)CamMinHeightF.GetValue(__instance) : -10f;
   float outsideX = CamOutsideXF != null ? (float)CamOutsideXF.GetValue(__instance) : 4f;

   if (!outOfBodyInitialized) {
    outOfBodyInitialized = true;
    outOfBodyCamPos = __instance.transform.position;
    outOfBodyZoom = cam.orthographicSize;
   }

   float targetZoom = Mathf.Clamp(minZoom + 2.5f, minZoom, maxZoom);
   float dt = Mathf.Min(0.05f, Time.unscaledDeltaTime);
   outOfBodyZoom = Mathf.Lerp(outOfBodyZoom, targetZoom, 1f - Mathf.Exp(-6f * dt));

   float halfW = outOfBodyZoom * cam.aspect;
   float minX = (float)SceneBounds.Camera_XMin + halfW - outsideX;
   float maxX = (float)SceneBounds.Camera_XMax - halfW + outsideX;
   float tx = (float)targetPos.x;
   float ty = (float)targetPos.y;
   if (minX <= maxX) tx = Mathf.Clamp(tx, minX, maxX);
   float maxY = (float)SceneBounds.Camera_YMax;
   if (minHeight <= maxY) ty = Mathf.Clamp(ty, minHeight, maxY);

   Vector3 desired = new Vector3(tx, ty, outOfBodyCamPos.z);
   outOfBodyCamPos = Vector3.Lerp(outOfBodyCamPos, desired, 1f - Mathf.Exp(-8.5f * dt));
   __instance.transform.position = outOfBodyCamPos;
   cam.orthographicSize = outOfBodyZoom;
  }

  // ==================== BUTTER SLIME (ICE PHYSICS) ====================
  public static void ButterMovePrefix(PlayerPhysics __instance) {
   if (!Plugin.Active || __instance == null) return;
   int phyId = __instance.GetInstanceID();
   if (!BasePlatformSlip.ContainsKey(phyId)) {
    if (PhySlipF != null) BasePlatformSlip[phyId] = (Fix)PhySlipF.GetValue(__instance);
    if (PhyIceSlipF != null) BaseIceSlip[phyId] = (Fix)PhyIceSlipF.GetValue(__instance);
    if (PhyAccelF != null) BaseAccel[phyId] = (Fix)PhyAccelF.GetValue(__instance);
   }
   var holder = PhyPlayerIdF != null ? PhyPlayerIdF.GetValue(__instance) as IPlayerIdHolder : null;
   int pid = holder != null ? holder.GetPlayerId() : 0;
   if (pid <= 0) return;

   if (PerkRuntime.Has(pid, "neg_butter_slime")) {
    if (PhySlipF != null) PhySlipF.SetValue(__instance, (Fix)0.989);
    if (PhyIceSlipF != null) PhyIceSlipF.SetValue(__instance, (Fix)0.996);
    if (PhyAccelF != null && BaseAccel.ContainsKey(phyId)) PhyAccelF.SetValue(__instance, BaseAccel[phyId] * (Fix)0.45);
   } else {
    if (PhySlipF != null && BasePlatformSlip.ContainsKey(phyId)) PhySlipF.SetValue(__instance, BasePlatformSlip[phyId]);
    if (PhyIceSlipF != null && BaseIceSlip.ContainsKey(phyId)) PhyIceSlipF.SetValue(__instance, BaseIceSlip[phyId]);
    if (PhyAccelF != null && BaseAccel.ContainsKey(phyId)) PhyAccelF.SetValue(__instance, BaseAccel[phyId]);
   }
  }

  // ==================== VARIETY ACT & SIMON SAYS (REAL ACTIVATION TRACKING) ====================
  static bool IsCancellableChargeAbility(AbilityMonoBehaviour ab) {
   if (ab == null) return false;
   return ab.GetComponent<CastSpell>() != null ||
          ab.GetComponent<BowTransform>() != null ||
          ab.GetComponent<ThrowItem2>() != null ||
          ab.GetComponent<SparkShot>() != null ||
          ab.GetComponent<Roll>() != null ||
          ab.GetComponent<MeteorSmash>() != null ||
          ab.GetComponent<MachoThrow2>() != null ||
          ab.GetComponent<PlatformTransform>() != null;
  }

  public static bool IsBlockedByNoRepeat(SlimeController sc, int slotIndex) {
   if (sc == null || !PerkRuntime.Has(sc.playerNumber, "neg_no_repeat")) return false;
   var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
   if (abilities == null || abilities.Count < 2 || slotIndex < 0 || slotIndex >= abilities.Count) return false;
   var ab = abilities[slotIndex];
   if (ab == null) return false;
   int lastInst;
   return LastUsedAbilityInstId.TryGetValue(sc.playerNumber, out lastInst) && lastInst == ab.GetInstanceID();
  }

  public static bool IsBlockedByForcedAbility(SlimeController sc, int slotIndex) {
   if (sc == null || !PerkRuntime.Has(sc.playerNumber, "neg_forced_ability")) return false;
   var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
   if (abilities == null || abilities.Count == 0 || slotIndex < 0 || slotIndex >= abilities.Count) return false;
   int forced;
   if (!ForcedSlotByPlayer.TryGetValue(sc.playerNumber, out forced)) return false;
   if (forced < 0 || forced >= abilities.Count) return false;
   return slotIndex != forced;
  }

  public static void OnEnterAbility(SlimeController sc, int slotIndex) {
   if (sc == null) return;
   var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
   if (abilities == null || slotIndex < 0 || slotIndex >= abilities.Count || abilities[slotIndex] == null) return;
   var ab = abilities[slotIndex];
   // Cancellable charge abilities only register when actually fired/cast (via OnChargeAbilityActivated)!
   if (!IsCancellableChargeAbility(ab)) {
    MarkAbilityActivated(sc.playerNumber, ab.GetInstanceID());
   }
  }

  public static void OnChargeAbilityActivated(MonoBehaviour __instance) {
   if (!Plugin.Active || Plugin.State != DraftPhase.Fighting || __instance == null) return;
   int pid = 0;
   var ab = __instance.GetComponent<Ability>();
   if (ab != null) pid = ab.GetPlayerInfo().playerId;
   if (pid <= 0) {
    var holder = __instance.GetComponent<IPlayerIdHolder>();
    if (holder != null) pid = holder.GetPlayerId();
   }
   var amb = __instance.GetComponent<AbilityMonoBehaviour>();
   if (pid <= 0 || amb == null) return;
   MarkAbilityActivated(pid, amb.GetInstanceID());
  }

  static void MarkAbilityActivated(int pid, int abInstId) {
   if (pid <= 0) return;
   LastUsedAbilityInstId[pid] = abInstId;
   // Simon Says: as soon as the circled ability is actually activated, roll a new random ability & reset 10s timer!
   if (PerkRuntime.Has(pid, "neg_forced_ability")) {
    int abCount = GetPlayerAbilityCount(pid);
    if (abCount > 0) {
     ForcedSlotByPlayer[pid] = RollForcedAbilitySlot(pid, abCount);
     double dur = PerkRuntime.Val(pid, "neg_forced_ability");
     ForcedTimerByPlayer[pid] = PerkRuntime.FixFromDouble(dur > 0 ? dur : 10.0);
    }
   }
  }

  static int GetPlayerAbilityCount(int pid) {
   var slimes = Resources.FindObjectsOfTypeAll<SlimeController>();
   for (int i = 0; i < slimes.Length; i++) {
    var sc = slimes[i];
    if (sc == null || sc.IsDestroyed || !sc.gameObject.scene.IsValid() || sc.playerNumber != pid) continue;
    if (PerkRuntime.ActiveDecoySlimes.Contains(sc.GetInstanceID())) continue;
    var abs = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
    if (abs != null && abs.Count > 0) return abs.Count;
   }
   Build b = PerkRuntime.EffectiveBuild(pid);
   return b != null ? b.Weapons.Count : 0;
  }

  static int RollForcedAbilitySlot(int pid, int abCount) {
   if (abCount <= 1) return 0;
   int rollIdx;
   ForcedRollCountByPlayer.TryGetValue(pid, out rollIdx);
   rollIdx++;
   ForcedRollCountByPlayer[pid] = rollIdx;
   int seed = (Plugin.Match != null ? Plugin.Match.Seed : 1337) ^
              ((Plugin.Match != null ? Plugin.Match.Rounds : 0) * 6271) ^
              (pid * 257) ^ (rollIdx * 4813);
   var rng = new System.Random(seed);
   return rng.Next(abCount);
  }

  public static void OnPlayerKilled(int pid) {
   LastUsedAbilityInstId.Remove(pid);
   ForcedSlotByPlayer.Remove(pid);
   ForcedTimerByPlayer.Remove(pid);
   RemovePoisonBlobsForPlayer(pid);
  }

  // ==================== SHARED SIMULATION TICK ====================
  public static void TickSimulation(Fix dt) {
   if (!Plugin.Active || Plugin.Match == null || Plugin.State != DraftPhase.Fighting) return;
   var slimes = UObj.FindObjectsOfType<SlimeController>();
   var ph = PlayerHandler.Get();
   if (ph == null) return;

   for (int i = 0; i < slimes.Length; i++) {
    var sc = slimes[i];
    if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy) continue;
    int pid = sc.playerNumber;
    if (pid <= 0) continue;
    var player = ph.GetPlayer(pid);
    if (player == null || !player.IsAlive) continue;
    int sid = sc.GetInstanceID();
    bool isInAb = SlimeIsInAbF != null && (bool)SlimeIsInAbF.GetValue(sc);
    bool isDecoy = PerkRuntime.ActiveDecoySlimes.Contains(sid);

    // 1. Update Demonic Bopl cosmetics (horns, red eyes, angry brows)
    Build b = PerkRuntime.EffectiveBuild(pid);
    int curseCount = b != null ? b.ActiveCurseCount() : 0;
    UpdateDemonicCosmetics(sc, curseCount);

    if (isDecoy || GameTime.IsTimeStoppedFor(pid)) continue;

    // 2. Hot Feet: staying still on a surface for >1.5s launches you upward in a visible puff of smoke!
    if (PerkRuntime.Has(pid, "neg_hot_feet") && sc.playerPhysics != null && sc.body != null) {
     bool grounded = sc.playerPhysics.IsGrounded();
     if (grounded && !isInAb && Fix.Abs(sc.playerPhysics.groundedSpeed) < (Fix)0.85) {
      Fix cur;
      HotFeetTimers.TryGetValue(sid, out cur);
      cur += dt;
      if (cur >= (Fix)1.5) {
       cur = Fix.Zero;
       var ground = sc.playerPhysics.getAttachedGround();
       Vec2 launchDir = ground != null && !ground.IsDestroyed ? ground.currentNormal(sc.body) : Vec2.up;
       if (Vec2.SqrMagnitude(launchDir) < (Fix)0.01) launchDir = Vec2.up;
       Vec2 footPos = sc.body.position;
       sc.playerPhysics.UnGround(false, true);
       sc.body.selfImposedVelocity = launchDir * (Fix)26L;
       sc.body.externalVelocity = Vec2.zero;
       try { AudioManager.Get().Play("jump"); } catch { }
       var baseRen = SlimeSpriteRenF != null ? SlimeSpriteRenF.GetValue(sc) as SpriteRenderer : sc.GetComponent<SpriteRenderer>();
       int sLayer = baseRen != null ? baseRen.sortingLayerID : 0;
       int sOrder = baseRen != null ? baseRen.sortingOrder : 10;
       SpawnSmokePuffVisual(new Vector3((float)footPos.x, (float)footPos.y, 0f), new Color(1f, 0.92f, 0.80f, 0.96f), sLayer, sOrder, true);
      }
      HotFeetTimers[sid] = cur;
     } else {
      HotFeetTimers[sid] = Fix.Zero;
     }
    }

    // 3. Pogo Bopl: touching any surface automatically bounces you into a short hop
    if (PerkRuntime.Has(pid, "neg_pogo") && sc.playerPhysics != null && sc.body != null) {
     if (sc.playerPhysics.IsGrounded() && !isInAb && sc.getCurrentState() != SlimeController.State.ragdoll) {
      int ticks;
      PogoGroundTicks.TryGetValue(sid, out ticks);
      ticks++;
      if (ticks >= 2) {
       ticks = 0;
       var ground = sc.playerPhysics.getAttachedGround();
       Vec2 norm = ground != null && !ground.IsDestroyed ? ground.currentNormal(sc.body) : Vec2.up;
       Vec2 tangent = ground != null && !ground.IsDestroyed ? ground.forwardsDirection(sc.body) : Vec2.right;
       Fix keptTang = sc.playerPhysics.groundedSpeed;
       Fix jStr = PhyJumpF != null ? (Fix)PhyJumpF.GetValue(sc.playerPhysics) : (Fix)20L;
       sc.playerPhysics.UnGround(false, true);
       sc.body.selfImposedVelocity = norm * (jStr * (Fix)0.68) + tangent * (keptTang * (Fix)0.85);
       try { AudioManager.Get().Play("jump"); } catch { }
      }
      PogoGroundTicks[sid] = ticks;
     } else {
      PogoGroundTicks[sid] = 0;
     }
    }

    // 4. Overheated: any ability sitting off-cooldown for >3s automatically fires in aim direction
    if (PerkRuntime.Has(pid, "neg_overheated") && !isInAb && sc.getCurrentState() != SlimeController.State.ragdoll) {
     var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
     if (abilities != null && abilities.Count > 0) {
      Fix[] timers;
      if (!OverheatTimers.TryGetValue(sid, out timers) || timers.Length < 3) {
       timers = new Fix[3];
       OverheatTimers[sid] = timers;
      }
      Fix limit = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "neg_overheated") > 0 ? PerkRuntime.Val(pid, "neg_overheated") : 3.0);
      for (int slot = 0; slot < abilities.Count && slot < 3; slot++) {
       bool ready = SlimeIsReadyM != null && (bool)SlimeIsReadyM.Invoke(sc, new object[] { slot });
       bool castable = ready && SlimeIsCastableM != null && (bool)SlimeIsCastableM.Invoke(sc, new object[] { slot });
       if (castable) {
        timers[slot] += dt;
        if (timers[slot] >= limit) {
         timers[slot] = Fix.Zero;
         if (SlimeEnterAbM != null) {
          SlimeEnterAbM.Invoke(sc, new object[] { slot, false });
          break;
         }
        }
       } else {
        timers[slot] = Fix.Zero;
       }
      }
     }
    }

    // 5. Shuffled Deck: every 4s, deterministically scramble abilities across buttons 1/2/3 (keyed by pid for 100% online lockstep!)
    if (PerkRuntime.Has(pid, "neg_shuffled_deck")) {
     EnsureCanonicalIndicatorOffsets(sc);
     Fix st;
     ShuffleTimers.TryGetValue(pid, out st);
     st += dt;
     double iv = PerkRuntime.Val(pid, "neg_shuffled_deck");
     Fix interval = PerkRuntime.FixFromDouble(iv > 0 ? iv : 4.0);
     if (st >= interval && !isInAb) {
      st = Fix.Zero;
      int scnt;
      ShuffleCounts.TryGetValue(pid, out scnt);
      scnt++;
      ShuffleCounts[pid] = scnt;
      ShufflePlayerDeck(sc, scnt);
     }
     ShuffleTimers[pid] = st;
    }

    // 6. Ticking Fuse: 15s bomb ticks above head; get a kill before 0 or explode!
    if (PerkRuntime.Has(pid, "neg_ticking_fuse")) {
     if (!FuseTimers.ContainsKey(pid)) {
      double dur = PerkRuntime.Val(pid, "neg_ticking_fuse");
      FuseTimers[pid] = PerkRuntime.FixFromDouble(dur > 0 ? dur : 15.0);
      FuseStartKills[pid] = player.Kills;
      FuseDisarmed[pid] = false;
     }
     bool disarmed;
     FuseDisarmed.TryGetValue(pid, out disarmed);
     if (!disarmed) {
      int startK;
      FuseStartKills.TryGetValue(pid, out startK);
      if (player.Kills > startK) {
       FuseDisarmed[pid] = true;
       FuseDefusedShownUntil[pid] = Time.realtimeSinceStartup + 2.0f;
       if (sc.body != null) AddAlert(new Vector3((float)sc.body.position.x, (float)sc.body.position.y + 2.4f, 0f), "FUSE DEFUSED!", new Color32(133, 238, 189, 255), 1.8f);
      } else {
       Fix rem = FuseTimers[pid] - dt;
       FuseTimers[pid] = rem;
       if (rem <= Fix.Zero && sc.body != null) {
        FuseDisarmed[pid] = true;
        PerkRuntime.SpawnExplosion(sc.body.position, (Fix)1.35, pid, true);
        var col = SlimeColF != null ? SlimeColF.GetValue(sc) as PlayerCollision : sc.GetComponent<PlayerCollision>();
        if (col != null) col.killPlayer(pid, true, true, CauseOfDeath.Other);
       }
      }
     }
    }

    // 7. Simon Says: one random ability is circled every 10s; only that ability can be used!
    if (PerkRuntime.Has(pid, "neg_forced_ability")) {
     var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
     if (abilities != null && abilities.Count > 0) {
      double dur = PerkRuntime.Val(pid, "neg_forced_ability");
      Fix interval = PerkRuntime.FixFromDouble(dur > 0 ? dur : 10.0);
      if (!ForcedSlotByPlayer.ContainsKey(pid)) {
       ForcedSlotByPlayer[pid] = RollForcedAbilitySlot(pid, abilities.Count);
       ForcedTimerByPlayer[pid] = interval;
      } else {
       if (ForcedSlotByPlayer[pid] >= abilities.Count) ForcedSlotByPlayer[pid] = RollForcedAbilitySlot(pid, abilities.Count);
       Fix rem = ForcedTimerByPlayer[pid] - dt;
       if (rem <= Fix.Zero && !isInAb) {
        ForcedSlotByPlayer[pid] = RollForcedAbilitySlot(pid, abilities.Count);
        rem = interval;
       }
       ForcedTimerByPlayer[pid] = rem;
      }
     }
    }

    // 8. Bite-Sized: eating someone grants a guaranteed Rare/Unique on your next draft!
    if (PerkRuntime.Has(pid, "neg_tiny_start")) {
     int curEaten = player.playersEatenCountThisRound;
     int prevEaten;
     LastEatenCountByPlayer.TryGetValue(pid, out prevEaten);
     if (curEaten > prevEaten) {
      int gained = curEaten - prevEaten;
      LastEatenCountByPlayer[pid] = curEaten;
      Build mb;
      if (Plugin.Match != null && Plugin.Match.Builds.TryGetValue(pid, out mb) && mb != null) {
       for (int g = 0; g < gained; g++) mb.PendingGuaranteedTargets.Add("");
      }
      if (sc.body != null) {
       AddAlert(new Vector3((float)sc.body.position.x, (float)sc.body.position.y + 2.5f, 0f), "EATEN! GUARANTEED RARE/UNIQUE!", new Color32(255, 202, 105, 255), 2.1f);
      }
     }
    }

    // 9. Toxic Wake: attach slime trail segments directly to the platform (moves WITH moving platforms!), turns red ONLY to affected player after 4s, persists all round!
    if (PerkRuntime.Has(pid, "neg_poison_trail") && sc.playerPhysics != null && sc.body != null && sc.playerPhysics.IsGrounded()) {
     var plat = sc.playerPhysics.getAttachedGround();
     if (plat != null && !plat.IsDestroyed) {
      Vec2 pos = sc.body.position;
      Vec2 lastDrop;
      bool shouldDrop = !LastPoisonDropPos.TryGetValue(pid, out lastDrop) || Vec2.SqrMagnitude(pos - lastDrop) >= (Fix)0.49;
      if (shouldDrop) {
       LastPoisonDropPos[pid] = pos;
       SpawnPoisonBlob(sc, plat, pos);
      }
     }
    }
   }

   // Tick all Toxic Wake blobs (follows moving platforms, erased when another bopl walks over it, red ONLY to affected player, lethal all round!)
   TickPoisonBlobs(slimes, ph, dt);

   // 10. Projectile Magnet: enemy projectiles and items within medium range curve gently toward cursed players
   TickProjectileMagnet(slimes, dt);
  }

  static bool ShouldShowRedPoisonToLocalClient(int ownerId) {
   if (!Plugin.Online) return true;
   return DraftNet.LocalPlayerId == ownerId;
  }

  static void SpawnPoisonBlob(SlimeController sc, StickyRoundedRectangle plat, Vec2 worldPos) {
   EnsureCosmeticSprites();
   int pid = sc.playerNumber;
   // High cap (600) so the trail remains lethal for the entire round without visually outliving its hitbox
   int countForOwner = 0;
   int oldestIdx = -1;
   for (int i = 0; i < PoisonBlobs.Count; i++) {
    if (PoisonBlobs[i].OwnerId == pid) {
     if (oldestIdx < 0) oldestIdx = i;
     countForOwner++;
    }
   }
   if (countForOwner >= 600 && oldestIdx >= 0) {
    if (PoisonBlobs[oldestIdx].VisualGo != null) { try { UObj.Destroy(PoisonBlobs[oldestIdx].VisualGo); } catch { } }
    PoisonBlobs.RemoveAt(oldestIdx);
   }

   Fix localPos = plat.LocalPlayerPosFromPos(worldPos, Fix.Zero);
   Vec2 surfPos = plat.PositionFromLocalPlayerPos(localPos, (Fix)0.08);
   Vec2 surfNorm = plat.currentNormal(surfPos);
   if (Vec2.SqrMagnitude(surfNorm) < (Fix)0.01) surfNorm = Vec2.up;

   GameObject go = null;
   SpriteRenderer ren = null;
   if (ShouldShowRedPoisonToLocalClient(pid)) {
    var baseRen = SlimeSpriteRenF != null ? SlimeSpriteRenF.GetValue(sc) as SpriteRenderer : sc.GetComponent<SpriteRenderer>();
    int sLayer = baseRen != null ? baseRen.sortingLayerID : 0;
    int sOrder = baseRen != null ? baseRen.sortingOrder - 1 : 4;

    go = new GameObject("BoplDraftPoisonStrip");
    go.transform.position = new Vector3((float)surfPos.x, (float)surfPos.y, 0f);
    go.transform.up = new Vector3((float)surfNorm.x, (float)surfNorm.y, 0f);
    go.transform.localScale = new Vector3(0.55f, 0.22f, 1f);
    ren = go.AddComponent<SpriteRenderer>();
    ren.sprite = poisonBlobSprite;
    ren.color = new Color(0.95f, 0.14f, 0.18f, 0.92f);
    ren.sortingLayerID = sLayer;
    ren.sortingOrder = sOrder;
    // Hidden while < 4s so the vanilla slime trail looks completely normal until it becomes lethal!
    ren.enabled = false;
   }

   PoisonBlobs.Add(new PoisonTrailBlob {
    OwnerId = pid,
    Platform = plat,
    LocalPlatPos = localPos,
    WorldPos = surfPos,
    WorldNormal = surfNorm,
    Age = Fix.Zero,
    Armed = false,
    VisualGo = go,
    VisualRen = ren
   });
  }

  static void TickPoisonBlobs(SlimeController[] slimes, PlayerHandler ph, Fix dt) {
   if (PoisonBlobs.Count == 0) return;
   Fix armTime = (Fix)4L;
   Fix eraseRadSq = (Fix)1.35;

   for (int i = PoisonBlobs.Count - 1; i >= 0; i--) {
    var blob = PoisonBlobs[i];
    if (blob.Platform == null || blob.Platform.IsDestroyed || !blob.Platform.gameObject.activeInHierarchy) {
     if (blob.VisualGo != null) { try { UObj.Destroy(blob.VisualGo); } catch { } }
     PoisonBlobs.RemoveAt(i);
     continue;
    }

    // Track moving / rotating / resizing platform in exact local platform coordinates!
    Vec2 curPos = blob.Platform.PositionFromLocalPlayerPos(blob.LocalPlatPos, (Fix)0.08);
    Vec2 curNorm = blob.Platform.currentNormal(curPos);
    if (Vec2.SqrMagnitude(curNorm) < (Fix)0.01) curNorm = Vec2.up;
    blob.WorldPos = curPos;
    blob.WorldNormal = curNorm;

    // If another bopl walks over this spot on the platform, erase/overwrite the poisoned trail here!
    bool erasedByOther = false;
    for (int s = 0; s < slimes.Length; s++) {
     var osc = slimes[s];
     if (osc == null || osc.IsDestroyed || !osc.gameObject.activeInHierarchy || osc.body == null) continue;
     if (osc.playerNumber == blob.OwnerId) continue;
     if (osc.playerPhysics != null && osc.playerPhysics.IsGrounded() && osc.playerPhysics.getAttachedGround() == blob.Platform) {
      if (Vec2.SqrMagnitude(osc.body.position - curPos) <= eraseRadSq) {
       erasedByOther = true;
       break;
      }
     }
    }
    if (erasedByOther) {
     if (blob.VisualGo != null) { try { UObj.Destroy(blob.VisualGo); } catch { } }
     PoisonBlobs.RemoveAt(i);
     continue;
    }

    blob.Age += dt;
    if (!blob.Armed && blob.Age >= armTime) {
     blob.Armed = true;
    }

    if (blob.VisualGo != null && blob.VisualRen != null) {
     blob.VisualGo.transform.position = new Vector3((float)curPos.x, (float)curPos.y, 0f);
     blob.VisualGo.transform.up = new Vector3((float)curNorm.x, (float)curNorm.y, 0f);
     blob.VisualRen.enabled = blob.Armed;
    }

    if (!blob.Armed) continue;

    // Lethal ONLY to the blob's own owner (never hurts other players!)
    var owner = ph.GetPlayer(blob.OwnerId);
    if (owner == null || !owner.IsAlive) continue;
    Fix hitRad = (Fix)0.58 * owner.Scale + (Fix)0.24;
    Fix hitRadSq = hitRad * hitRad;

    for (int s = 0; s < slimes.Length; s++) {
     var sc = slimes[s];
     if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy || sc.body == null) continue;
     if (sc.playerNumber != blob.OwnerId) continue;
     if (PerkRuntime.ActiveDecoySlimes.Contains(sc.GetInstanceID())) continue;
     if (Vec2.SqrMagnitude(sc.body.position - curPos) <= hitRadSq) {
      var col = SlimeColF != null ? SlimeColF.GetValue(sc) as PlayerCollision : sc.GetComponent<PlayerCollision>();
      if (col != null && !col.IsDestroyed && !col.IsInvulnerable) {
       col.killPlayer(blob.OwnerId, true, false, CauseOfDeath.Other);
       break;
      }
     }
    }
   }
  }

  static void EnsureCanonicalIndicatorOffsets(SlimeController sc) {
   if (canonicalIndicatorOffsets != null) return;
   canonicalIndicatorOffsets = new Vector3[] {
    new Vector3(-1.35f, 1.05f, 0f),
    new Vector3(0f, 1.55f, 0f),
    new Vector3(1.35f, 1.05f, 0f)
   };
   try {
    var col = SlimeColF != null ? SlimeColF.GetValue(sc) as PlayerCollision : sc.GetComponent<PlayerCollision>();
    if (col != null && col.reviveEffectPrefab != null && col.reviveEffectPrefab.AbilityReadyIndicators != null) {
     var prefabs = col.reviveEffectPrefab.AbilityReadyIndicators;
     for (int i = 0; i < 3 && i < prefabs.Length; i++) {
      if (prefabs[i] == null) continue;
      var ft = prefabs[i].GetComponent<FollowTransform>();
      if (ft != null && FtPosOffsetF != null) {
       canonicalIndicatorOffsets[i] = (Vector3)FtPosOffsetF.GetValue(ft);
      }
     }
    }
   } catch { }
  }

  static void ShufflePlayerDeck(SlimeController sc, int shuffleIndex) {
   var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
   if (abilities == null || abilities.Count == 0) return;
   int pid = sc.playerNumber;
   int equipped = Math.Min(3, abilities.Count);

   int[] oldMap;
   if (!ShuffleSlotToButton.TryGetValue(pid, out oldMap) || oldMap == null || oldMap.Length < 3) {
    oldMap = new int[] { 0, 1, 2 };
   }

   int seed = (Plugin.Match != null ? Plugin.Match.Seed : 1337) ^
              ((Plugin.Match != null ? Plugin.Match.Rounds : 0) * 7919) ^
              (pid * 131) ^ (shuffleIndex * 3571);
   var rng = new System.Random(seed);

   // Roll a deterministic permutation of all 3 physical buttons {0, 1, 2} that GUARANTEES at least one equipped ability changes buttons!
   int[] perm = new int[] { 0, 1, 2 };
   bool changed = false;
   for (int tries = 0; tries < 12 && !changed; tries++) {
    perm[0] = 0; perm[1] = 1; perm[2] = 2;
    for (int i = 2; i > 0; i--) {
     int j = rng.Next(i + 1);
     int tmp = perm[i]; perm[i] = perm[j]; perm[j] = tmp;
    }
    for (int i = 0; i < equipped; i++) {
     if (perm[i] != oldMap[i]) { changed = true; break; }
    }
   }
   if (!changed) {
    // Rotate by +1 mod 3 so even 1 ability ALWAYS moves to a new button!
    perm[0] = (oldMap[0] + 1) % 3;
    perm[1] = (oldMap[1] + 1) % 3;
    perm[2] = (oldMap[2] + 1) % 3;
   }
   ShuffleSlotToButton[pid] = perm;

   // Visually move each equipped AbilityReadyIndicator to its new button slot position & trigger flash!
   var inds = SlimeReadyIndF != null ? SlimeReadyIndF.GetValue(sc) as AbilityReadyIndicator[] : null;
   if (inds != null && canonicalIndicatorOffsets != null) {
    for (int i = 0; i < equipped && i < inds.Length; i++) {
     var ind = inds[i];
     if (ind == null) continue;
     var ft = AriFollowF != null ? AriFollowF.GetValue(ind) as FollowTransform : ind.GetComponent<FollowTransform>();
     if (ft != null && FtPosOffsetF != null) {
      FtPosOffsetF.SetValue(ft, canonicalIndicatorOffsets[perm[i]]);
     }
     ind.ResetAnimation();
    }
   }

   if (sc.body != null) {
    AddAlert(new Vector3((float)sc.body.position.x, (float)sc.body.position.y + 2.4f, 0f), "DECK SHUFFLED!", new Color32(198, 92, 255, 255), 1.3f);
   }
  }

  static void TickProjectileMagnet(SlimeController[] slimes, Fix dt) {
   var victims = new List<SlimeController>();
   for (int i = 0; i < slimes.Length; i++) {
    var sc = slimes[i];
    if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy || sc.body == null) continue;
    if (PerkRuntime.ActiveDecoySlimes.Contains(sc.GetInstanceID())) continue;
    if (PerkRuntime.Has(sc.playerNumber, "neg_proj_magnet")) victims.Add(sc);
   }
   if (victims.Count == 0) return;

   Fix maxRange = (Fix)14L;
   Fix maxRangeSq = maxRange * maxRange;
   Fix turnStrength = (Fix)3.6 * dt;

   var dp = DetPhysics.Get();
   if (dp == null || dp.circles == null) return;
   int len = dp.circles.Length;
   for (int i = 0; i < len; i++) {
    var pp = dp.circles.physicsParents[i];
    if (pp.fixTrans == null || pp.fixTrans.IsDestroyed) continue;
    var go = pp.fixTrans.gameObject;
    if (go == null || !go.activeInHierarchy) continue;
    if (go.GetComponent<SlimeController>() != null || go.GetComponent<PlayerCollision>() != null) continue;
    var body = go.GetComponent<BoplBody>();
    if (body == null || body.IsDestroyed) continue;

    int ownerId = 0;
    var holder = go.GetComponent<IPlayerIdHolder>();
    if (holder != null) ownerId = holder.GetPlayerId();
    bool isProjOrItem = go.GetComponent<Projectile>() != null || go.GetComponent<GrenadeExplode>() != null ||
     go.GetComponent<Arrow>() != null || go.GetComponent<Mine>() != null || go.GetComponent<Missile>() != null ||
     go.GetComponent<SmokeGrenadeExplode2>() != null || go.GetComponent<Item>() != null;
    if (!isProjOrItem) continue;

    Vec2 vel = body.velocity;
    Fix spdSq = Vec2.SqrMagnitude(vel);
    if (spdSq < (Fix)2L) continue;
    Vec2 bPos = body.position;

    SlimeController nearest = null;
    Fix bestDistSq = maxRangeSq;
    for (int v = 0; v < victims.Count; v++) {
     var sc = victims[v];
     if (ownerId > 0 && !PerkRuntime.AreEnemies(ownerId, sc.playerNumber)) continue;
     Fix dSq = Vec2.SqrMagnitude(sc.body.position - bPos);
     if (dSq < bestDistSq && dSq > (Fix)0.25) {
      bestDistSq = dSq;
      nearest = sc;
     }
    }
    if (nearest == null) continue;

    Fix dist = Fix.Sqrt(bestDistSq);
    Fix spd = Fix.Sqrt(spdSq);
    Vec2 curDir = vel / spd;
    Vec2 targetDir = (nearest.body.position - bPos) / dist;
    Fix falloff = Fix.One - (dist / maxRange);
    Vec2 blended = Vec2.NormalizedSafe(curDir + targetDir * (turnStrength * ((Fix)0.4 + falloff)));
    if (blended != Vec2.zero) {
     body.velocity = blended * spd;
    }
   }
  }

  // ==================== IN-GAME DEMONIC BOPL VISUALS ====================
  static void EnsureCosmeticSprites() {
   if (browsSprite != null) return;
   browsSprite = BuildSprite(64, delegate(float nx, float ny) {
    float ax = Mathf.Abs(nx);
    float browLine = 0.08f + (ax - 0.10f) * 0.65f;
    if (ax >= 0.06f && ax <= 0.56f && Mathf.Abs(ny - browLine) < 0.095f) {
     float a = Mathf.Clamp01((0.095f - Mathf.Abs(ny - browLine)) / 0.03f);
     return new Color(0.06f, 0.01f, 0.10f, a);
    }
    return Color.clear;
   });
   eyesSprite = BuildSprite(64, delegate(float nx, float ny) {
    float le = Mathf.Sqrt((nx + 0.25f) * (nx + 0.25f) * 1.5f + (ny + 0.08f) * (ny + 0.08f) * 2.0f);
    float re = Mathf.Sqrt((nx - 0.25f) * (nx - 0.25f) * 1.5f + (ny + 0.08f) * (ny + 0.08f) * 2.0f);
    float ed = Mathf.Min(le, re);
    if (ed < 0.26f) {
     float core = Mathf.Clamp01((0.14f - ed) / 0.05f);
     float glow = Mathf.Clamp01((0.26f - ed) / 0.12f) * 0.65f;
     return new Color(1f, 0.10f + 0.45f * core, 0.14f, Mathf.Max(core, glow));
    }
    return Color.clear;
   });
   hornsSprite = BuildSprite(64, delegate(float nx, float ny) {
    float ax = Mathf.Abs(nx);
    if (ny > 0.15f && ax > 0.22f && ax < 0.96f) {
     float t = Mathf.Clamp01((ny - 0.15f) / 0.80f);
     float centerX = 0.42f + t * 0.30f + t * t * 0.14f;
     float halfW = Mathf.Lerp(0.20f, 0.025f, t);
     float hd = Mathf.Abs(ax - centerX) / Mathf.Max(0.01f, halfW);
     if (hd < 1.15f) {
      float a = Mathf.Clamp01((1.15f - hd) / 0.24f);
      Color c = Color.Lerp(new Color(0.26f, 0.04f, 0.38f, 1f), new Color(0.96f, 0.22f, 0.52f, 1f), t);
      c.a = a;
      return c;
     }
    }
    return Color.clear;
   });
   puffSprite = BuildSprite(48, delegate(float nx, float ny) {
    float d = Mathf.Sqrt(nx * nx + ny * ny);
    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.25f);
    return new Color(1f, 1f, 1f, a);
   });
   fakeShotSprite = BuildSprite(32, delegate(float nx, float ny) {
    float d = Mathf.Sqrt(nx * nx * 0.65f + ny * ny * 1.6f);
    if (d < 0.9f) {
     float a = Mathf.Clamp01((0.9f - d) / 0.2f);
     float core = Mathf.Clamp01((0.45f - d) / 0.2f);
     return new Color(1f, 0.45f + 0.5f * core, 0.85f, a);
    }
    return Color.clear;
   });
   poisonBlobSprite = BuildSprite(32, delegate(float nx, float ny) {
    // Flat surface-hugging slime strip (no glowing orb!)
    float d = Mathf.Sqrt(nx * nx * 0.85f + ny * ny * 1.35f);
    if (d >= 0.95f) return Color.clear;
    float edge = Mathf.Clamp01((0.95f - d) / 0.18f);
    return new Color(1f, 1f, 1f, edge);
   });
   beamLineSprite = BuildSprite(16, delegate(float nx, float ny) {
    float a = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(ny)), 1.4f);
    return new Color(1f, 1f, 1f, a);
   });
  }

  static Sprite BuildSprite(int size, Func<float, float, Color> pixelFn) {
   var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
   tex.wrapMode = TextureWrapMode.Clamp;
   tex.filterMode = FilterMode.Bilinear;
   var px = new Color[size * size];
   for (int y = 0; y < size; y++) {
    float ny = ((y + 0.5f) / size) * 2f - 1f;
    for (int x = 0; x < size; x++) {
     float nx = ((x + 0.5f) / size) * 2f - 1f;
     px[y * size + x] = pixelFn(nx, ny);
    }
   }
   tex.SetPixels(px);
   tex.Apply();
   return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * 0.5f);
  }

  static void UpdateDemonicCosmetics(SlimeController sc, int curseCount) {
   int sid = sc.GetInstanceID();
   DemonicCosmeticSet set;
   if (curseCount <= 0) {
    if (DemonicCosmetics.TryGetValue(sid, out set)) {
     if (set != null && set.Root != null) UObj.Destroy(set.Root);
     DemonicCosmetics.Remove(sid);
    }
    return;
   }
   EnsureCosmeticSprites();
   if (!DemonicCosmetics.TryGetValue(sid, out set) || set == null || set.Root == null) {
    set = new DemonicCosmeticSet();
    set.Root = new GameObject("BoplDraftDemonic_" + sid);
    set.Root.transform.SetParent(sc.transform, false);
    set.Root.transform.localPosition = new Vector3(0f, 0.14f, 0f);
    set.Root.transform.localRotation = Quaternion.identity;
    set.Root.transform.localScale = Vector3.one;

    set.HornsRen = CreateChildRen(set.Root.transform, "Horns", hornsSprite, new Vector3(0f, 0.42f, 0f), new Vector3(1.25f, 1.25f, 1f));
    set.EyesRen = CreateChildRen(set.Root.transform, "RedEyes", eyesSprite, new Vector3(0f, 0.08f, 0f), new Vector3(0.96f, 0.96f, 1f));
    set.BrowsRen = CreateChildRen(set.Root.transform, "AngryBrows", browsSprite, new Vector3(0f, 0.18f, 0f), new Vector3(0.96f, 0.96f, 1f));
    DemonicCosmetics[sid] = set;
   }

   var baseRen = SlimeSpriteRenF != null ? SlimeSpriteRenF.GetValue(sc) as SpriteRenderer : sc.GetComponent<SpriteRenderer>();
   bool visible = baseRen != null && baseRen.enabled && baseRen.color.a > 0.08f && !PerkRuntime.IsPlayerInvisible(sc.playerNumber);
   int baseOrder = baseRen != null ? baseRen.sortingOrder : 5;
   int sortLayer = baseRen != null ? baseRen.sortingLayerID : 0;

   float hornScale = curseCount >= 4 ? (1.42f + 0.08f * Mathf.Sin(Time.realtimeSinceStartup * 5f)) : 1.25f;
   set.BrowsRen.enabled = visible && curseCount >= 1;
   set.EyesRen.enabled = visible && curseCount >= 2;
   set.HornsRen.enabled = visible && curseCount >= 3;
   set.HornsRen.transform.localScale = new Vector3(hornScale, hornScale, 1f);

   set.HornsRen.sortingLayerID = sortLayer; set.HornsRen.sortingOrder = baseOrder + 4;
   set.EyesRen.sortingLayerID = sortLayer; set.EyesRen.sortingOrder = baseOrder + 5;
   set.BrowsRen.sortingLayerID = sortLayer; set.BrowsRen.sortingOrder = baseOrder + 6;
   set.LastCurseCount = curseCount;
  }

  static SpriteRenderer CreateChildRen(Transform parent, string name, Sprite sprite, Vector3 localPos, Vector3 localScale) {
   var go = new GameObject(name);
   go.transform.SetParent(parent, false);
   go.transform.localPosition = localPos;
   go.transform.localRotation = Quaternion.identity;
   go.transform.localScale = localScale;
   var r = go.AddComponent<SpriteRenderer>();
   r.sprite = sprite;
   return r;
  }

  static void SpawnSmokePuffVisual(Vector3 worldPos, Color tint, int sortingLayerId = 0, int baseOrder = 20, bool hotEmbers = false) {
   EnsureCosmeticSprites();
   int count = hotEmbers ? 9 : 7;
   for (int i = 0; i < count; i++) {
    float frac = (count > 1) ? ((float)i / (count - 1) - 0.5f) : 0f;
    var go = new GameObject("BoplDraftPuff");
    go.transform.position = worldPos + new Vector3(frac * 1.4f, 0.15f + (i % 3) * 0.16f, 0f);
    float startSz = (hotEmbers ? 0.95f : 0.70f) + (i % 3) * 0.25f;
    go.transform.localScale = new Vector3(startSz, startSz, 1f);
    var r = go.AddComponent<SpriteRenderer>();
    r.sprite = puffSprite;
    r.color = hotEmbers && (i % 3 == 0) ? new Color(1f, 0.48f, 0.16f, 0.94f) : tint;
    r.sortingLayerID = sortingLayerId;
    r.sortingOrder = Math.Max(baseOrder + 18, 45) + (i % 3);
    var fader = go.AddComponent<TransientVisualFader>();
    fader.StartScale = startSz;
    fader.EndScale = startSz * 1.85f;
    fader.Vel = new Vector3(frac * 4.2f, 1.8f + (i % 3) * 1.1f, 0f);
    fader.Duration = hotEmbers ? 0.68f : 0.55f;
   }
  }

  // ==================== CLIENT-SIDE UPDATE (PHANTOM CLONE AI ON REAL PLATFORMS + REAL WEAPONS) ====================
  static bool TryGetActivePlayerWorldPos(int pid, out Vec2 worldPos, out SlimeController activeSlime) {
   activeSlime = null;
   worldPos = Vec2.zero;
   var slimes = UObj.FindObjectsOfType<SlimeController>();
   for (int i = 0; i < slimes.Length; i++) {
    var sc = slimes[i];
    if (sc != null && !sc.IsDestroyed && sc.gameObject.activeInHierarchy && sc.playerNumber == pid && !PerkRuntime.ActiveDecoySlimes.Contains(sc.GetInstanceID())) {
     activeSlime = sc;
     if (sc.body != null) {
      worldPos = sc.body.position;
      LastKnownPlayerPos[pid] = worldPos;
      return true;
     }
    }
   }
   var abilities = UObj.FindObjectsOfType<AbilityMonoBehaviour>();
   for (int i = 0; i < abilities.Length; i++) {
    var ab = abilities[i];
    if (ab == null || ab.IsDestroyed || !ab.gameObject.activeInHierarchy) continue;
    var holder = ab.GetComponent<IPlayerIdHolder>();
    if (holder == null || holder.GetPlayerId() != pid) continue;
    var pb = ab.GetComponent<PlayerBody>();
    if (pb != null) { worldPos = pb.position; LastKnownPlayerPos[pid] = worldPos; return true; }
    var bb = ab.GetComponent<BoplBody>();
    if (bb != null) { worldPos = bb.position; LastKnownPlayerPos[pid] = worldPos; return true; }
    var ft = ab.GetComponent<FixTransform>();
    if (ft != null) { worldPos = ft.position; LastKnownPlayerPos[pid] = worldPos; return true; }
    Vector3 tp = ab.transform.position;
    worldPos = new Vec2(PerkRuntime.FixFromDouble(tp.x), PerkRuntime.FixFromDouble(tp.y));
    LastKnownPlayerPos[pid] = worldPos;
    return true;
   }
   if (LastKnownPlayerPos.TryGetValue(pid, out worldPos)) return true;
   return false;
  }

  static Player GetLocalCursedPlayer(string curseId, out SlimeController outSlime, out Vec2 outWorldPos) {
   outSlime = null;
   outWorldPos = Vec2.zero;
   if (!Plugin.Active || Plugin.Match == null || Plugin.State != DraftPhase.Fighting) return null;
   var ph = PlayerHandler.Get();
   if (ph == null) return null;
   var players = ph.PlayerList();
   if (players == null || players.Count == 0) return null;
   // Strictly disable client-sided visual curses on Local PvP (multiple human players sharing one screen)!
   if (!Plugin.Online && players.Count > 1) return null;

   Player localP = null;
   if (Plugin.Online) {
    for (int i = 0; i < players.Count; i++) {
     if (players[i] != null && players[i].IsLocalPlayer) { localP = players[i]; break; }
    }
   } else {
    localP = players[0];
   }
   if (localP == null || !localP.IsAlive || !PerkRuntime.Has(localP.Id, curseId)) return null;
   if (!TryGetActivePlayerWorldPos(localP.Id, out outWorldPos, out outSlime)) return null;
   return localP;
  }

  public static void UpdateClientVisuals() {
   if (!Plugin.Active || Plugin.Match == null || Plugin.State != DraftPhase.Fighting) {
    CleanupPhantom();
    return;
   }
   SlimeController cursedSlime;
   Vec2 cursedPos;
   var localP = GetLocalCursedPlayer("neg_phantom_clone", out cursedSlime, out cursedPos);
   if (localP == null) {
    if (phantom != null && !phantom.KilledThisRound) CleanupPhantom();
    return;
   }
   UpdatePhantomClone(localP, cursedSlime, cursedPos);
  }

  static void UpdatePhantomClone(Player cursedPlayer, SlimeController cursedSlime, Vec2 cursedWorldPos) {
   float dt = Mathf.Min(0.05f, Time.deltaTime);
   if (phantom == null) {
    SpawnPhantomClone(cursedPlayer, cursedSlime, cursedWorldPos);
   }
   if (phantom == null) return;

   UpdateFakeProjectiles(dt);
   if (!phantom.Alive || phantom.Go == null) return;

   phantom.AnimPhase += dt;
   phantom.DecisionTimer -= dt;
   phantom.JumpTimer -= dt;
   phantom.ShootTimer -= dt;
   if (phantom.DetachCooldown > 0f) phantom.DetachCooldown -= dt;
   if (phantom.LungeTimer > 0f) phantom.LungeTimer -= dt;

   var plats = UObj.FindObjectsOfType<StickyRoundedRectangle>();
   Vector2 surfaceNormal = Vector2.up;
   Fix cloneRad = (Fix)0.82;

   if (phantom.DecisionTimer <= 0f) {
    phantom.DecisionTimer = 0.75f + (float)clientRng.NextDouble() * 1.45f;
    phantom.MoveDir = clientRng.Next(4) == 0 ? 0f : (clientRng.Next(2) == 0 ? -1f : 1f);
   }

   // Walk smoothly along real StickyRoundedRectangle surfaces (hugging tops, sides, moving platforms!)
   if (phantom.Grounded && phantom.AttachedPlat != null && !phantom.AttachedPlat.IsDestroyed && phantom.AttachedPlat.gameObject.activeInHierarchy) {
    Fix circum = phantom.AttachedPlat.Circumference() + cloneRad * Fix.PiTimes2;
    if (circum > (Fix)0.5) {
     float walkSpeed = phantom.LungeTimer > 0f ? 19f : 10.5f;
     float deltaNorm = (phantom.MoveDir * walkSpeed * dt) / (float)circum;
     double lp = (double)phantom.LocalPlatPos + deltaNorm;
     lp = lp - Math.Floor(lp);
     phantom.LocalPlatPos = PerkRuntime.FixFromDouble(lp);
    }
    Vec2 wp = phantom.AttachedPlat.PositionFromLocalPlayerPos(phantom.LocalPlatPos, cloneRad);
    Vec2 wn = phantom.AttachedPlat.currentNormal(wp);
    phantom.Pos = new Vector2((float)wp.x, (float)wp.y);
    if (Vec2.SqrMagnitude(wn) > (Fix)0.01) surfaceNormal = new Vector2((float)wn.x, (float)wn.y).normalized;

    // Hop cleanly off platform to another platform (or back upright if wrapping upside-down near water!)
    float waterY = SceneBounds.WaterHeight > (Fix)(-200L) ? (float)SceneBounds.WaterHeight : -13f;
    bool nearDanger = phantom.Pos.y < waterY + 3.2f && surfaceNormal.y < -0.25f;
    if (nearDanger || phantom.JumpTimer <= 0f) {
     phantom.JumpTimer = 1.1f + (float)clientRng.NextDouble() * 2.0f;
     phantom.Grounded = false;
     phantom.AttachedPlat = null;
     phantom.DetachCooldown = 0.22f;
     Vector2 targetPlat = FindSafePlatformPoint(plats, phantom.Pos, false, true);
     Vector2 toPlat = (targetPlat - phantom.Pos);
     Vector2 tang = new Vector2(surfaceNormal.y, -surfaceNormal.x);
     if (nearDanger) {
      phantom.Vel = new Vector2(Mathf.Clamp(toPlat.x * 0.9f, -11f, 11f), 16.5f);
     } else {
      phantom.Vel = surfaceNormal * (14.5f + (float)clientRng.NextDouble() * 3.5f) + tang * (phantom.MoveDir * 9.5f);
      if (phantom.Vel.y < 6f) phantom.Vel.y = 12f;
     }
    }
   } else {
    phantom.Grounded = false;
    phantom.AttachedPlat = null;
    phantom.Vel.y -= 28f * dt;
    phantom.Pos += phantom.Vel * dt;

    // Attach to any real platform when touching its perimeter!
    if (phantom.DetachCooldown <= 0f) {
     Vec2 pFix = new Vec2(PerkRuntime.FixFromDouble(phantom.Pos.x), PerkRuntime.FixFromDouble(phantom.Pos.y));
     for (int i = 0; i < plats.Length; i++) {
      var plat = plats[i];
      if (plat == null || plat.IsDestroyed || !plat.gameObject.activeInHierarchy) continue;
      Vec2 closest = plat.GetClosestPoint(pFix);
      Fix distSq = Vec2.SqrMagnitude(pFix - closest);
      if (distSq <= (Fix)1.05) {
       phantom.AttachedPlat = plat;
       phantom.LocalPlatPos = plat.LocalPlayerPosFromPos(pFix, cloneRad);
       Vec2 snapped = plat.PositionFromLocalPlayerPos(phantom.LocalPlatPos, cloneRad);
       phantom.Pos = new Vector2((float)snapped.x, (float)snapped.y);
       phantom.Vel = Vector2.zero;
       phantom.Grounded = true;
       Vec2 wn = plat.currentNormal(snapped);
       if (Vec2.SqrMagnitude(wn) > (Fix)0.01) surfaceNormal = new Vector2((float)wn.x, (float)wn.y).normalized;
       break;
      }
     }
    }

    // Never dies by itself: safely leap back toward a real platform if approaching water or stage edges
    float waterY = SceneBounds.WaterHeight > (Fix)(-200L) ? (float)SceneBounds.WaterHeight : -13f;
    if (!phantom.Grounded && (phantom.Pos.y < waterY + 2.5f || Mathf.Abs(phantom.Pos.x) > 27f || phantom.Pos.y > 22f)) {
     Vector2 safeTarget = FindSafePlatformPoint(plats, phantom.Pos, false, false);
     Vector2 dir = (safeTarget - phantom.Pos).normalized;
     phantom.Vel = new Vector2(dir.x * 12.5f, Mathf.Max(15f, dir.y * 15f + 8f));
     phantom.Pos.y = Mathf.Max(phantom.Pos.y, waterY + 2.2f);
     phantom.Pos.x = Mathf.Clamp(phantom.Pos.x, -26f, 26f);
     phantom.MoveDir = safeTarget.x >= phantom.Pos.x ? 1f : -1f;
    }
   }

   phantom.Go.transform.position = new Vector3(phantom.Pos.x, phantom.Pos.y, 0f);
   float targetAngle = phantom.Grounded ? (Mathf.Atan2(surfaceNormal.y, surfaceNormal.x) * Mathf.Rad2Deg - 90f) : 0f;
   Quaternion targetRot = Quaternion.Euler(0f, 0f, targetAngle);
   phantom.Go.transform.rotation = Quaternion.Slerp(phantom.Go.transform.rotation, targetRot, Mathf.Clamp01(dt * 16f));

   float squash = phantom.Grounded ? (1f + 0.055f * Mathf.Sin(phantom.AnimPhase * 11f)) : 1.07f;
   float faceX = phantom.MoveDir < -0.05f ? -1f : 1f;
   phantom.Go.transform.localScale = new Vector3(faceX * (2f - squash) * 1.04f, squash * 1.04f, 1f);

   // Shoot real-looking visual weapons matching the imitated player's actual equipped weapons!
   if (phantom.ShootTimer <= 0f) {
    phantom.ShootTimer = 1.65f + (float)clientRng.NextDouble() * 1.9f;
    FireRealLookingWeaponVisual(cursedWorldPos);
   }

   // Check if the cursed player kills the phantom clone (read-only check, zero simulation impact!)
   if (CheckCursedPlayerHitPhantom(cursedPlayer.Id, cursedSlime, phantom.Pos)) {
    phantom.Alive = false;
    phantom.KilledThisRound = true;
    UObj.Destroy(phantom.Go);
    phantom.Go = null;
    SpawnSmokePuffVisual(new Vector3(phantom.Pos.x, phantom.Pos.y, 0f), new Color32(198, 92, 255, 255), phantom.SortingLayerId, phantom.SortingOrder, false);
    AddAlert(new Vector3(phantom.Pos.x, phantom.Pos.y + 1.5f, 0f), "PHANTOM DISPELLED!", new Color32(198, 92, 255, 255), 1.6f);
    try { AudioManager.Get().Play("death"); } catch { }
   }
  }

  static void SpawnPhantomClone(Player cursedPlayer, SlimeController cursedSlime, Vec2 cursedWorldPos) {
   var ph = PlayerHandler.Get();
   if (ph == null) return;
   var allSlimes = UObj.FindObjectsOfType<SlimeController>();
   var candidates = new List<SlimeController>();
   for (int i = 0; i < allSlimes.Length; i++) {
    var sc = allSlimes[i];
    if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy) continue;
    if (sc.playerNumber != cursedPlayer.Id) candidates.Add(sc);
   }
   SlimeController template = candidates.Count > 0 ? candidates[clientRng.Next(candidates.Count)] : cursedSlime;
   if (template == null) return;

   var plats = UObj.FindObjectsOfType<StickyRoundedRectangle>();
   Vector2 cursedPos = new Vector2((float)cursedWorldPos.x, (float)cursedWorldPos.y);
   StickyRoundedRectangle startPlat;
   Vector2 spawnPos = FindSafePlatformAndPoint(plats, cursedPos, true, out startPlat);

   phantom = new PhantomCloneState();
   phantom.ImitatedPlayerId = template.playerNumber;
   phantom.Alive = true;
   phantom.Pos = spawnPos;
   phantom.AttachedPlat = startPlat;
   if (startPlat != null) {
    phantom.LocalPlatPos = startPlat.LocalPlayerPosFromPos(new Vec2(PerkRuntime.FixFromDouble(spawnPos.x), PerkRuntime.FixFromDouble(spawnPos.y)), (Fix)0.82);
    phantom.Grounded = true;
   }
   phantom.DecisionTimer = 0.6f;
   phantom.JumpTimer = 1.3f;
   phantom.ShootTimer = 1.9f;

   var go = new GameObject("BoplDraftPhantomClone");
   go.transform.position = new Vector3(spawnPos.x, spawnPos.y, 0f);
   var ren = go.AddComponent<SpriteRenderer>();
   var tRen = SlimeSpriteRenF != null ? SlimeSpriteRenF.GetValue(template) as SpriteRenderer : template.GetComponent<SpriteRenderer>();
   if (tRen != null) {
    ren.sprite = tRen.sprite;
    ren.sharedMaterial = tRen.sharedMaterial;
    ren.color = tRen.color;
    ren.sortingLayerID = tRen.sortingLayerID;
    ren.sortingOrder = tRen.sortingOrder;
    phantom.SortingLayerId = tRen.sortingLayerID;
    phantom.SortingOrder = tRen.sortingOrder;
   }
   phantom.Go = go;
   phantom.Ren = ren;
  }

  static Vector2 FindSafePlatformPoint(StickyRoundedRectangle[] plats, Vector2 refPos, bool preferFar, bool excludeCurrent) {
   StickyRoundedRectangle dummy;
   return FindSafePlatformAndPoint(plats, refPos, preferFar, out dummy, excludeCurrent ? phantom.AttachedPlat : null);
  }

  static Vector2 FindSafePlatformAndPoint(StickyRoundedRectangle[] plats, Vector2 refPos, bool preferFar, out StickyRoundedRectangle chosenPlat, StickyRoundedRectangle exclude = null) {
   chosenPlat = null;
   Vector2 best = new Vector2(0f, 3f);
   float bestScore = preferFar ? -1f : float.MaxValue;
   for (int i = 0; i < plats.Length; i++) {
    var plat = plats[i];
    if (plat == null || plat.IsDestroyed || !plat.gameObject.activeInHierarchy || plat == exclude) continue;
    var gb = plat.GetGroundBody();
    if (gb == null || gb.IsDestroyed || plat.rr == null) continue;
    Vec2 ext = plat.rr.CalcExtents();
    Vector2 pt = new Vector2((float)gb.position.x, (float)gb.position.y + (float)ext.y + 0.85f);
    if (Mathf.Abs(pt.x) > 24f || pt.y < -10f) continue;
    float d = Vector2.SqrMagnitude(pt - refPos);
    if (preferFar ? (d > bestScore) : (d < bestScore)) {
     bestScore = d;
     best = pt;
     chosenPlat = plat;
    }
   }
   return best;
  }

  static Sprite ResolveRealProjectileSprite(string wepName, out Color tint, out float scale) {
   tint = Color.white;
   scale = 1.0f;
   NamedSprite ns;
   if (!String.IsNullOrEmpty(wepName) && Plugin.Native.TryGetValue(wepName, out ns)) {
    var go = ns.associatedGameObject;
    if (go != null) {
     var bow = go.GetComponent<BowTransform>();
     if (bow != null && BowArrowF != null) {
      var arr = BowArrowF.GetValue(bow) as BoplBody;
      var sr = arr != null ? arr.GetComponentInChildren<SpriteRenderer>(true) : null;
      if (sr != null && sr.sprite != null) { tint = sr.color; scale = 1.0f; return sr.sprite; }
     }
     var ti = go.GetComponent<ThrowItem2>();
     if (ti != null && ThrowItemPrefabF != null) {
      var item = ThrowItemPrefabF.GetValue(ti) as BoplBody;
      var sr = item != null ? item.GetComponentInChildren<SpriteRenderer>(true) : null;
      if (sr != null && sr.sprite != null) { tint = sr.color; scale = 1.0f; return sr.sprite; }
     }
     var sp = go.GetComponent<SparkShot>();
     if (sp != null && SparkPrefabF != null) {
      var mis = SparkPrefabF.GetValue(sp) as BoplBody;
      var sr = mis != null ? mis.GetComponentInChildren<SpriteRenderer>(true) : null;
      if (sr != null && sr.sprite != null) { tint = sr.color; scale = 1.0f; return sr.sprite; }
     }
    }
    if (ns.sprite != null) {
     tint = Color.white;
     scale = 0.55f;
     return ns.sprite;
    }
   }
   EnsureCosmeticSprites();
   tint = new Color(1f, 0.42f, 0.25f, 0.95f);
   scale = 0.85f;
   return fakeShotSprite;
  }

  static void FireRealLookingWeaponVisual(Vec2 cursedWorldPos) {
   EnsureCosmeticSprites();
   string wep = "Bow";
   Build ib = PerkRuntime.EffectiveBuild(phantom.ImitatedPlayerId);
   if (ib != null && ib.Weapons.Count > 0) {
    wep = ib.Weapons[phantom.WeaponCycleIdx % ib.Weapons.Count];
    phantom.WeaponCycleIdx++;
   }

   Vector2 target = new Vector2((float)cursedWorldPos.x, (float)cursedWorldPos.y);
   Vector2 dir = (target - phantom.Pos).normalized;
   if (dir.sqrMagnitude < 0.01f) dir = new Vector2(phantom.MoveDir >= 0 ? 1f : -1f, 0f);
   float jitter = ((float)clientRng.NextDouble() - 0.5f) * 0.28f;
   float cs = Mathf.Cos(jitter), sn = Mathf.Sin(jitter);
   dir = new Vector2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);

   // Ray / Beam weapons: fire a realistic colored visual beam/ray from the phantom toward the cursed player!
   if (wep == "Beam" || wep == "Blink Gun" || wep == "Growth Ray" || wep == "Shrink Ray" || wep == "Magnet Gun" || wep == "Duplicator") {
    Color rayCol = new Color(1f, 0.24f, 0.30f, 0.92f);
    if (wep == "Blink Gun") rayCol = new Color(0.95f, 0.42f, 1f, 0.90f);
    else if (wep == "Growth Ray") rayCol = new Color(0.28f, 1f, 0.45f, 0.90f);
    else if (wep == "Shrink Ray") rayCol = new Color(0.30f, 0.78f, 1f, 0.90f);
    else if (wep == "Magnet Gun") rayCol = new Color(1f, 0.72f, 0.24f, 0.88f);
    else if (wep == "Duplicator") rayCol = new Color(0.50f, 0.95f, 1f, 0.90f);

    float rayLen = wep == "Beam" ? 28f : 22f;
    float thickness = wep == "Beam" ? 0.55f : 0.24f;
    var go = new GameObject("BoplDraftFakeRay");
    Vector2 mid = phantom.Pos + dir * (rayLen * 0.5f + 0.8f);
    go.transform.position = new Vector3(mid.x, mid.y, 0f);
    go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
    go.transform.localScale = new Vector3(rayLen * 0.5f, thickness, 1f);
    var r = go.AddComponent<SpriteRenderer>();
    r.sprite = beamLineSprite;
    r.color = rayCol;
    r.sortingLayerID = phantom.SortingLayerId;
    r.sortingOrder = phantom.SortingOrder + 5;
    phantom.FakeShots.Add(new FakeProjectileVisual {
     Go = go, Vel = Vector2.zero, Life = wep == "Beam" ? 0.55f : 0.30f, MaxLife = wep == "Beam" ? 0.55f : 0.30f,
     AffectedByGravity = false, IsBeam = true, Ren = r
    });
    return;
   }

   // Mobility / melee weapons (Dash / Roll / Rock / Meteor): perform a fast lunge burst!
   if (wep == "Dash" || wep == "Roll" || wep == "Rock" || wep == "Meteor") {
    phantom.LungeTimer = 0.45f;
    if (!phantom.Grounded) {
     phantom.Vel = dir * 19f;
    } else {
     phantom.MoveDir = dir.x >= 0 ? 1f : -1f;
    }
    SpawnSmokePuffVisual(new Vector3(phantom.Pos.x, phantom.Pos.y, 0f), new Color(1f, 1f, 1f, 0.65f), phantom.SortingLayerId, phantom.SortingOrder, false);
    return;
   }

   // Projectile weapons (Bow, Grenade, Smoke, Missile, Mine, Throw, Grappling Hook, etc.): spawn real sprite replica!
   Color tint;
   float scale;
   Sprite spr = ResolveRealProjectileSprite(wep, out tint, out scale);
   bool hasGrav = wep == "Bow" || wep == "Grenade" || wep == "Smoke" || wep == "Throw" || wep == "Mine";
   float speed = wep == "Bow" ? 28f : (wep == "Missile" ? 20f : (wep == "Grenade" || wep == "Smoke" ? 17f : 19f));
   if (hasGrav) dir = (dir + new Vector2(0f, 0.22f)).normalized;

   var pgo = new GameObject("BoplDraftFakeShot");
   pgo.transform.position = new Vector3(phantom.Pos.x + dir.x * 0.95f, phantom.Pos.y + dir.y * 0.95f, 0f);
   pgo.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
   pgo.transform.localScale = new Vector3(scale, scale, 1f);
   var pr = pgo.AddComponent<SpriteRenderer>();
   pr.sprite = spr;
   pr.color = tint;
   pr.sortingLayerID = phantom.SortingLayerId;
   pr.sortingOrder = phantom.SortingOrder + 6;

   phantom.FakeShots.Add(new FakeProjectileVisual {
    Go = pgo,
    Vel = dir * speed,
    Life = 2.2f,
    MaxLife = 2.2f,
    AffectedByGravity = hasGrav,
    SpinSpeed = (wep == "Grenade" || wep == "Smoke" || wep == "Mine" || wep == "Throw") ? 360f : 0f,
    IsBeam = false,
    Ren = pr
   });
  }

  static void UpdateFakeProjectiles(float dt) {
   for (int i = phantom.FakeShots.Count - 1; i >= 0; i--) {
    var fs = phantom.FakeShots[i];
    fs.Life -= dt;
    if (fs.Go == null || fs.Life <= 0f) {
     if (fs.Go != null) UObj.Destroy(fs.Go);
     phantom.FakeShots.RemoveAt(i);
     continue;
    }
    if (fs.IsBeam) {
     if (fs.Ren != null) {
      Color c = fs.Ren.color;
      c.a = Mathf.Clamp01(fs.Life / Mathf.Max(0.05f, fs.MaxLife));
      fs.Ren.color = c;
     }
     continue;
    }
    if (fs.AffectedByGravity) fs.Vel.y -= 20f * dt;
    fs.Go.transform.position += new Vector3(fs.Vel.x * dt, fs.Vel.y * dt, 0f);
    if (fs.SpinSpeed != 0f) {
     fs.Go.transform.Rotate(0f, 0f, fs.SpinSpeed * dt);
    } else if (fs.Vel.sqrMagnitude > 0.1f) {
     fs.Go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(fs.Vel.y, fs.Vel.x) * Mathf.Rad2Deg);
    }
   }
  }

  static bool CheckCursedPlayerHitPhantom(int cursedPid, SlimeController cursedSlime, Vector2 clonePos) {
   if (cursedSlime != null && cursedSlime.body != null) {
    bool inAb = SlimeIsInAbF != null && (bool)SlimeIsInAbF.GetValue(cursedSlime);
    if (inAb) {
     Vector2 cp = new Vector2((float)cursedSlime.body.position.x, (float)cursedSlime.body.position.y);
     if (Vector2.SqrMagnitude(cp - clonePos) < 4.5f) return true;
    }
   }
   var dp = DetPhysics.Get();
   if (dp != null && dp.circles != null) {
    int len = dp.circles.Length;
    for (int i = 0; i < len; i++) {
     var pp = dp.circles.physicsParents[i];
     if (pp.fixTrans == null || pp.fixTrans.IsDestroyed) continue;
     var go = pp.fixTrans.gameObject;
     if (go == null || !go.activeInHierarchy) continue;
     var holder = go.GetComponent<IPlayerIdHolder>();
     if (holder == null || holder.GetPlayerId() != cursedPid) continue;
     if (go.GetComponent<SlimeController>() != null) continue;
     Vector2 p = new Vector2((float)pp.fixTrans.position.x, (float)pp.fixTrans.position.y);
     if (Vector2.SqrMagnitude(p - clonePos) < 3.2f) return true;
    }
   }
   var exps = UObj.FindObjectsOfType<Explosion>();
   for (int i = 0; i < exps.Length; i++) {
    var ex = exps[i];
    if (ex == null || ex.IsDestroyed || !ex.gameObject.activeInHierarchy) continue;
    Vector2 ep = new Vector2(ex.transform.position.x, ex.transform.position.y);
    if (Vector2.SqrMagnitude(ep - clonePos) < 16f) return true;
   }
   return false;
  }

  // ==================== IN-GAME OVERLAYS (ECHOLOCATION, FLASHLIGHT, OPEN BOOK, TICKING FUSE, SIMON SAYS, SHUFFLE BADGES) ====================
  static void EnsureHudTextures() {
   if (whiteTex != null) return;
   whiteTex = Texture2D.whiteTexture;

   const int dn = 32;
   dotTex = new Texture2D(dn, dn, TextureFormat.RGBA32, false);
   var dpx = new Color[dn * dn];
   for (int y = 0; y < dn; y++) {
    float ny = ((y + 0.5f) / dn) * 2f - 1f;
    for (int x = 0; x < dn; x++) {
     float nx = ((x + 0.5f) / dn) * 2f - 1f;
     float d = Mathf.Sqrt(nx * nx + ny * ny);
     float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.4f);
     dpx[y * dn + x] = new Color(1f, 1f, 1f, a);
    }
   }
   dotTex.SetPixels(dpx); dotTex.Apply();

   const int rn = 64;
   ringTex = new Texture2D(rn, rn, TextureFormat.RGBA32, false);
   var rpx = new Color[rn * rn];
   for (int y = 0; y < rn; y++) {
    float ny = ((y + 0.5f) / rn) * 2f - 1f;
    for (int x = 0; x < rn; x++) {
     float nx = ((x + 0.5f) / rn) * 2f - 1f;
     float d = Mathf.Sqrt(nx * nx + ny * ny);
     float ringDist = Mathf.Abs(d - 0.80f);
     float a = Mathf.Clamp01((0.15f - ringDist) / 0.06f);
     rpx[y * rn + x] = new Color(1f, 1f, 1f, a);
    }
   }
   ringTex.SetPixels(rpx); ringTex.Apply();

   const int bn = 32;
   bombTex = new Texture2D(bn, bn, TextureFormat.RGBA32, false);
   var bpx = new Color[bn * bn];
   for (int y = 0; y < bn; y++) {
    float ny = ((y + 0.5f) / bn) * 2f - 1f;
    for (int x = 0; x < bn; x++) {
     float nx = ((x + 0.5f) / bn) * 2f - 1f;
     float d = Mathf.Sqrt(nx * nx + (ny + 0.14f) * (ny + 0.14f));
     Color c = Color.clear;
     if (d < 0.72f) {
      float a = Mathf.Clamp01((0.72f - d) / 0.08f);
      c = Color.Lerp(new Color(0.24f, 0.24f, 0.30f, a), new Color(0.06f, 0.06f, 0.09f, a), d / 0.72f);
     }
     if (ny > 0.45f && ny < 0.72f && Mathf.Abs(nx) < 0.22f) c = new Color(0.45f, 0.45f, 0.52f, 1f);
     float sparkD = Mathf.Sqrt((nx - 0.18f) * (nx - 0.18f) + (ny - 0.82f) * (ny - 0.82f));
     if (sparkD < 0.24f) c = new Color(1f, 0.55f, 0.12f, Mathf.Clamp01((0.24f - sparkD) / 0.1f));
     bpx[y * bn + x] = c;
    }
   }
   bombTex.SetPixels(bpx); bombTex.Apply();

   flashlightTex = new Texture2D(MaskW, MaskH, TextureFormat.RGBA32, false);
   flashlightTex.wrapMode = TextureWrapMode.Clamp;
   flashlightTex.filterMode = FilterMode.Bilinear;
   flashlightPixels = new Color32[MaskW * MaskH];

   echoMaskTex = new Texture2D(EchoMaskW, EchoMaskH, TextureFormat.RGBA32, false);
   echoMaskTex.wrapMode = TextureWrapMode.Clamp;
   echoMaskTex.filterMode = FilterMode.Bilinear;
   echoMaskPixels = new Color32[EchoMaskW * EchoMaskH];

   hudStyleBold = new GUIStyle(GUI.skin.label);
   hudStyleBold.fontStyle = FontStyle.Bold;
   hudStyleBold.alignment = TextAnchor.MiddleCenter;
   hudStyleBold.fontSize = 14;

   hudStyleSmall = new GUIStyle(GUI.skin.label);
   hudStyleSmall.fontStyle = FontStyle.Bold;
   hudStyleSmall.alignment = TextAnchor.MiddleCenter;
   hudStyleSmall.fontSize = 11;
  }

  public static void RenderInGameOverlays() {
   if (Event.current == null || Event.current.type != EventType.Repaint) return;
   if (!Plugin.Active || Plugin.Match == null || Plugin.State != DraftPhase.Fighting) return;
   var cam = Camera.main;
   if (cam == null) return;
   EnsureHudTextures();

   // 1. Client-sided Vision Curses (Echolocation takes priority over Tunnel Vision if both active)
   SlimeController echoSlime;
   Vec2 echoPos;
   var echoPlayer = GetLocalCursedPlayer("neg_echolocation", out echoSlime, out echoPos);
   if (echoPlayer != null) {
    RenderEcholocation(cam, echoPlayer, echoPos);
   } else {
    SlimeController flashSlime;
    Vec2 flashPos;
    var flashPlayer = GetLocalCursedPlayer("neg_flashlight", out flashSlime, out flashPos);
    if (flashPlayer != null) {
     RenderTunnelVision(cam, flashPlayer, flashPos);
    }
   }

   // 2. Shared In-Game Visual Curses (Open Book laser + cooldowns, Ticking Fuse bomb, Simon Says circle, Shuffle badges, Floating Alerts)
   RenderSharedCurseHuds(cam);
  }

  static void AddRevealWorldPoint(Camera cam, float aspect, Vector3 worldPos, float radiusNorm) {
   Vector3 sp = cam.WorldToScreenPoint(worldPos);
   if (sp.z < 0f) return;
   float u = sp.x / Mathf.Max(1f, Screen.width);
   float v = sp.y / Mathf.Max(1f, Screen.height);
   if (u < -0.25f || u > 1.25f || v < -0.25f || v > 1.25f) return;
   EchoRevealCircles.Add(new Vector3(u * aspect, v, radiusNorm));
  }

  static void CollectOwnVisibleZonesForEcholocation(Camera cam, Player player, Vec2 origin, float aspect) {
   EchoRevealCircles.Clear();
   int pid = player.Id;
   float selfScale = Mathf.Clamp((float)player.Scale, 0.7f, 2.4f);
   float haloRad = 0.088f * selfScale;

   // Create visibility halos ONLY for the main player AND every one of their clones (never arrows, projectiles, or spikes!)
   bool foundAny = false;
   var slimes = UObj.FindObjectsOfType<SlimeController>();
   for (int i = 0; i < slimes.Length && EchoRevealCircles.Count < 16; i++) {
    var sc = slimes[i];
    if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy || sc.playerNumber != pid || sc.body == null) continue;
    AddRevealWorldPoint(cam, aspect, new Vector3((float)sc.body.position.x, (float)sc.body.position.y, 0f), haloRad);
    foundAny = true;
   }
   // Include active player/clone ability transforms (Rock, Bow, Roll, Dash, Meteor, Beam, Platform, Drill, etc.)
   var abilities = UObj.FindObjectsOfType<AbilityMonoBehaviour>();
   for (int i = 0; i < abilities.Length && EchoRevealCircles.Count < 20; i++) {
    var ab = abilities[i];
    if (ab == null || ab.IsDestroyed || !ab.gameObject.activeInHierarchy) continue;
    var holder = ab.GetComponent<IPlayerIdHolder>();
    if (holder == null || holder.GetPlayerId() != pid) continue;
    var pb = ab.GetComponent<PlayerBody>();
    if (pb != null) {
     AddRevealWorldPoint(cam, aspect, new Vector3((float)pb.position.x, (float)pb.position.y, 0f), haloRad);
     foundAny = true;
     continue;
    }
    var bb = ab.GetComponent<BoplBody>();
    if (bb != null) {
     AddRevealWorldPoint(cam, aspect, new Vector3((float)bb.position.x, (float)bb.position.y, 0f), haloRad);
     foundAny = true;
    }
   }
   if (!foundAny) {
    AddRevealWorldPoint(cam, aspect, new Vector3((float)origin.x, (float)origin.y, 0f), haloRad);
   }
  }

  static void RenderEcholocation(Camera cam, Player player, Vec2 origin) {
   float now = Time.realtimeSinceStartup;
   var dp = DetPhysics.Get();

   if (dp != null && now - lastSonarScanTime >= 0.028f) {
    lastSonarScanTime = now;
    sonarAngleOffset += 0.014f;
    const int rayCount = 180;
    Fix maxDist = (Fix)130L;
    int allMask = ~0;
    float waterY = SceneBounds.WaterHeight > (Fix)(-200L) ? (float)SceneBounds.WaterHeight : -13f;

    for (int i = 0; i < rayCount; i++) {
     float ang = sonarAngleOffset + (i * Mathf.PI * 2f) / rayCount;
     float cx = Mathf.Cos(ang), sy = Mathf.Sin(ang);
     Vec2 dir = new Vec2(PerkRuntime.FixFromDouble(cx), PerkRuntime.FixFromDouble(sy));

     EchoRayHits.Clear();
     dp.RaycastAll(origin, dir, maxDist, allMask, EchoRayHits, 12);

     bool hasHit = false;
     RaycastInformation bestHit = default(RaycastInformation);
     Fix bestDist = maxDist;
     for (int h = 0; h < EchoRayHits.Count; h++) {
      var rh = EchoRayHits[h];
      if (rh.pp.fixTrans == null || rh.pp.fixTrans.IsDestroyed) continue;
      if (rh.nearDist <= (Fix)0.02 || rh.nearDist >= bestDist) continue;
      var go = rh.pp.fixTrans.gameObject;
      if (go != null) {
       var holder = go.GetComponent<IPlayerIdHolder>();
       if (holder != null && holder.GetPlayerId() == player.Id &&
           (go.GetComponent<SlimeController>() != null || go.GetComponent<PlayerCollision>() != null || go.GetComponent<AbilityMonoBehaviour>() != null)) {
        continue;
       }
      }
      bestDist = rh.nearDist;
      bestHit = rh;
      hasHit = true;
     }

     float waterT = float.MaxValue;
     if (sy < -0.015f && (float)origin.y > waterY) {
      waterT = (waterY - (float)origin.y) / sy;
      if (waterT <= 0f || waterT > 130f) waterT = float.MaxValue;
     }

     float hitT = hasHit ? (float)bestDist : float.MaxValue;

     if (phantom != null && phantom.Alive) {
      Vector2 toPh = phantom.Pos - new Vector2((float)origin.x, (float)origin.y);
      float proj = toPh.x * cx + toPh.y * sy;
      if (proj > 0.4f && proj < hitT && proj < waterT) {
       float perpSq = toPh.sqrMagnitude - proj * proj;
       if (perpSq < 0.9f * 0.9f) {
        SonarBlips.Add(new SonarBlip {
         WorldPos = new Vector2((float)origin.x + cx * proj, (float)origin.y + sy * proj),
         Color = new Color32(255, 68, 118, 255),
         BornAt = now,
         Size = 11f
        });
        continue;
       }
      }
     }

     if (waterT < hitT && waterT < 128f) {
      SonarBlips.Add(new SonarBlip {
       WorldPos = new Vector2((float)origin.x + cx * waterT, waterY),
       Color = new Color32(84, 174, 255, 255),
       BornAt = now,
       Size = 8.5f
      });
     } else if (hasHit) {
      float distBoost = Mathf.Lerp(0f, 3.5f, Mathf.Clamp01(hitT / 38f));
      Color blipCol = new Color32(88, 248, 255, 255);
      float sz = 8.0f + distBoost;
      var go = bestHit.pp.fixTrans.gameObject;
      if (go != null) {
       if (go.GetComponent<SlimeController>() != null || go.GetComponent<PlayerCollision>() != null) {
        blipCol = new Color32(255, 68, 118, 255);
        sz = 11.0f + distBoost;
       } else if (go.GetComponent<Projectile>() != null || go.GetComponent<GrenadeExplode>() != null ||
        go.GetComponent<Arrow>() != null || go.GetComponent<Mine>() != null || go.GetComponent<Missile>() != null ||
        go.GetComponent<BlackHole>() != null || go.GetComponent<SpikeAttack>() != null) {
        blipCol = new Color32(255, 224, 84, 255);
        sz = 10.0f + distBoost;
       }
      }
      SonarBlips.Add(new SonarBlip {
       WorldPos = new Vector2((float)bestHit.nearPos.x, (float)bestHit.nearPos.y),
       Color = blipCol,
       BornAt = now,
       Size = sz
      });
     }
    }
    for (int i = SonarBlips.Count - 1; i >= 0; i--) {
     if (now - SonarBlips[i].BornAt > 0.46f) SonarBlips.RemoveAt(i);
    }
    if (SonarBlips.Count > 2400) SonarBlips.RemoveRange(0, SonarBlips.Count - 2400);
   }

   float aspect = (float)Screen.width / Mathf.Max(1f, Screen.height);
   if (echoMaskLastFrame != Time.frameCount) {
    echoMaskLastFrame = Time.frameCount;
    CollectOwnVisibleZonesForEcholocation(cam, player, origin, aspect);
    int cCount = EchoRevealCircles.Count;
    for (int y = 0; y < EchoMaskH; y++) {
     float v = (y + 0.5f) / EchoMaskH;
     int row = y * EchoMaskW;
     for (int x = 0; x < EchoMaskW; x++) {
      float ux = ((x + 0.5f) / EchoMaskW) * aspect;
      float vis = 0f;
      for (int c = 0; c < cCount; c++) {
       Vector3 rc = EchoRevealCircles[c];
       float dx = ux - rc.x;
       float dy = v - rc.y;
       float r = rc.z;
       float d2 = dx * dx + dy * dy;
       if (d2 < r * r) {
        float dist = Mathf.Sqrt(d2);
        float cv = Mathf.Clamp01((r - dist) / (r * 0.35f));
        if (cv > vis) { vis = cv; if (vis >= 0.999f) break; }
       }
      }
      byte alpha = (byte)Mathf.Clamp((int)((1f - vis) * 255f), 0, 255);
      echoMaskPixels[row + x] = new Color32(0, 0, 0, alpha);
     }
    }
    echoMaskTex.SetPixels32(echoMaskPixels);
    echoMaskTex.Apply(false, false);
   }

   var old = GUI.color;
   GUI.color = Color.white;
   GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), echoMaskTex);

   Vector3 pSp = cam.WorldToScreenPoint(new Vector3((float)origin.x, (float)origin.y, 0f));
   float pGuiX = pSp.x;
   float pGuiY = Screen.height - pSp.y;
   float pulseT = (now * 0.85f) % 1f;
   float pulseR = Mathf.Lerp(24f, Screen.height * 0.52f, pulseT);
   GUI.color = new Color(0.32f, 0.88f, 1f, (1f - pulseT) * 0.11f);
   GUI.DrawTexture(new Rect(pGuiX - pulseR, pGuiY - pulseR, pulseR * 2f, pulseR * 2f), dotTex);

   for (int i = 0; i < SonarBlips.Count; i++) {
    var bl = SonarBlips[i];
    float age = (now - bl.BornAt) / 0.46f;
    if (age >= 1f) continue;
    Vector3 sp = cam.WorldToScreenPoint(new Vector3(bl.WorldPos.x, bl.WorldPos.y, 0f));
    if (sp.z < 0f) continue;
    float gx = sp.x;
    float gy = Screen.height - sp.y;
    if (gx < -20f || gx > Screen.width + 20f || gy < -20f || gy > Screen.height + 20f) continue;
    float alpha = Mathf.Clamp01(1.15f - age * 1.15f);
    Color c = bl.Color;
    c.a = alpha;
    GUI.color = c;
    float s = bl.Size * (1f - age * 0.18f);
    GUI.DrawTexture(new Rect(gx - s * 0.5f, gy - s * 0.5f, s, s), dotTex);
    if (age < 0.35f) {
     GUI.color = new Color(1f, 1f, 1f, alpha * 0.72f);
     float cs = s * 0.44f;
     GUI.DrawTexture(new Rect(gx - cs * 0.5f, gy - cs * 0.5f, cs, cs), dotTex);
    }
   }
   GUI.color = old;
  }

  static void RenderTunnelVision(Camera cam, Player player, Vec2 origin) {
   Vector3 pSp = cam.WorldToScreenPoint(new Vector3((float)origin.x, (float)origin.y, 0f));
   float px = pSp.x / Mathf.Max(1f, Screen.width);
   float py = pSp.y / Mathf.Max(1f, Screen.height);

   Vector2 aimDir = Vector2.right;
   if (Mouse.current != null && player.UsesKeyboardAndMouse) {
    Vector2 mp = Mouse.current.position.ReadValue();
    Vector2 d = mp - new Vector2(pSp.x, pSp.y);
    if (d.sqrMagnitude > 4f) aimDir = d.normalized;
   } else {
    Vec2 av = player.AimVector();
    if (Vec2.SqrMagnitude(av) > (Fix)0.01) {
     Vec2 an = Vec2.NormalizedSafe(av);
     aimDir = new Vector2((float)an.x, (float)an.y);
    }
   }

   if (flashlightLastFrame != Time.frameCount) {
    flashlightLastFrame = Time.frameCount;
    float aspect = (float)Screen.width / Mathf.Max(1f, Screen.height);
    float cosInner = Mathf.Cos(26f * Mathf.Deg2Rad);
    float cosOuter = Mathf.Cos(37f * Mathf.Deg2Rad);
    float invConeSpan = 1f / Mathf.Max(0.001f, cosInner - cosOuter);
    float maxBeamDist = 0.80f;

    for (int y = 0; y < MaskH; y++) {
     float v = (y + 0.5f) / MaskH;
     float dy = v - py;
     int row = y * MaskW;
     for (int x = 0; x < MaskW; x++) {
      float u = (x + 0.5f) / MaskW;
      float dx = (u - px) * aspect;
      float dist = Mathf.Sqrt(dx * dx + dy * dy);
      float haloVis = Mathf.Clamp01((0.105f - dist) / 0.048f);
      float coneVis = 0f;
      if (dist > 0.001f && dist < maxBeamDist) {
       float dot = (dx * aimDir.x + dy * aimDir.y) / dist;
       if (dot > cosOuter) {
        float angVis = Mathf.Clamp01((dot - cosOuter) * invConeSpan);
        float distFade = Mathf.Clamp01((maxBeamDist - dist) / 0.24f);
        coneVis = angVis * distFade;
       }
      }
      float vis = Mathf.Max(haloVis, coneVis);
      byte alpha = (byte)Mathf.Clamp((int)((1f - vis) * 255f), 0, 255);
      flashlightPixels[row + x] = new Color32(0, 0, 0, alpha);
     }
    }
    flashlightTex.SetPixels32(flashlightPixels);
    flashlightTex.Apply(false, false);
   }

   var old = GUI.color;
   GUI.color = Color.white;
   GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), flashlightTex);
   GUI.color = old;
  }

  static void RenderSharedCurseHuds(Camera cam) {
   var slimes = UObj.FindObjectsOfType<SlimeController>();
   var ph = PlayerHandler.Get();
   if (ph == null) return;
   float now = Time.realtimeSinceStartup;

   for (int i = 0; i < slimes.Length; i++) {
    var sc = slimes[i];
    if (sc == null || sc.IsDestroyed || !sc.gameObject.activeInHierarchy || sc.body == null) continue;
    if (PerkRuntime.ActiveDecoySlimes.Contains(sc.GetInstanceID())) continue;
    int pid = sc.playerNumber;
    var player = ph.GetPlayer(pid);
    if (player == null || !player.IsAlive) continue;

    Vec2 pos = sc.body.position;
    Vector3 headSp = cam.WorldToScreenPoint(new Vector3((float)pos.x, (float)pos.y + 1.4f, 0f));
    if (headSp.z < 0f) continue;
    float hx = headSp.x;
    float hy = Screen.height - headSp.y;

    // A. Open Book: thinner, less-bright aim laser + floating exact ability cooldowns above head!
    if (PerkRuntime.Has(pid, "neg_open_book")) {
     Vec2 aim = player.AimVector();
     if (Vec2.SqrMagnitude(aim) > (Fix)0.01) {
      Vec2 an = Vec2.NormalizedSafe(aim);
      Vec2 endWorld = pos + an * (Fix)45L;
      var dp = DetPhysics.Get();
      if (dp != null) {
       RaycastInformation hit = dp.RaycastToClosest(pos + an * (Fix)1.3, an, (Fix)45L, ~0);
       if (hit.pp.fixTrans != null && !hit.pp.fixTrans.IsDestroyed && hit.nearDist > Fix.Zero) {
        endWorld = hit.nearPos;
       }
      }
      Vector3 p0 = cam.WorldToScreenPoint(new Vector3((float)pos.x, (float)pos.y, 0f));
      Vector3 p1 = cam.WorldToScreenPoint(new Vector3((float)endWorld.x, (float)endWorld.y, 0f));
      DrawScreenLaser(new Vector2(p0.x, Screen.height - p0.y), new Vector2(p1.x, Screen.height - p1.y));
     }

     var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
     var timers = SlimeTimersF != null ? SlimeTimersF.GetValue(sc) as Fix[] : null;
     if (abilities != null && abilities.Count > 0 && timers != null) {
      float pillW = 54f, gap = 4f;
      float totalW = abilities.Count * pillW + (abilities.Count - 1) * gap;
      float sx = hx - totalW * 0.5f;
      float sy = hy - 34f;
      for (int slot = 0; slot < abilities.Count && slot < timers.Length; slot++) {
       var ab = abilities[slot];
       float rem = 0f;
       if (ab != null) {
        Fix cd = ab.GetCooldown();
        Fix elapsed = timers[slot];
        rem = Mathf.Max(0f, (float)(cd - elapsed));
       }
       bool ready = rem <= 0.04f;
       Rect pr = new Rect(sx + slot * (pillW + gap), sy, pillW, 18f);
       DrawFlatRect(pr, new Color(0.06f, 0.08f, 0.14f, 0.86f));
       hudStyleSmall.normal.textColor = ready ? new Color32(133, 238, 189, 255) : new Color32(255, 196, 102, 255);
       GUI.Label(pr, ready ? ((slot + 1) + ":RDY") : ((slot + 1) + ":" + rem.ToString("0.0") + "s"), hudStyleSmall);
      }
     }
    }

    // B. Ticking Fuse: 15s bomb ticking visibly above head!
    if (PerkRuntime.Has(pid, "neg_ticking_fuse")) {
     bool disarmed;
     FuseDisarmed.TryGetValue(pid, out disarmed);
     float fy = PerkRuntime.Has(pid, "neg_open_book") ? (hy - 62f) : (hy - 38f);
     if (!disarmed && FuseTimers.ContainsKey(pid)) {
      float rem = Mathf.Max(0f, (float)FuseTimers[pid]);
      bool urgent = rem <= 5.0f;
      float pulse = urgent ? (0.5f + 0.5f * Mathf.Sin(now * 16f)) : 0f;
      Rect br = new Rect(hx - 42f, fy, 84f, 24f);
      DrawFlatRect(br, urgent ? Color.Lerp(new Color(0.45f, 0.04f, 0.08f, 0.92f), new Color(0.95f, 0.12f, 0.18f, 0.96f), pulse) : new Color(0.10f, 0.05f, 0.16f, 0.90f));
      var old = GUI.color;
      GUI.color = Color.white;
      GUI.DrawTexture(new Rect(br.x + 4f, br.y + 2f, 20f, 20f), bombTex);
      GUI.color = old;
      hudStyleBold.normal.textColor = urgent ? Color.white : (Color)new Color32(255, 190, 108, 255);
      GUI.Label(new Rect(br.x + 24f, br.y, br.width - 26f, br.height), rem.ToString("0.0") + "s", hudStyleBold);
     }
    }

    // C. Shuffled Deck: show crisp button number (1/2/3) next to each ability indicator unless Blindfolded
    int[] shuffleMap;
    if (PerkRuntime.Has(pid, "neg_shuffled_deck") && !PerkRuntime.Has(pid, "neg_blind_hud") && ShuffleSlotToButton.TryGetValue(pid, out shuffleMap) && shuffleMap != null) {
     var inds = SlimeReadyIndF != null ? SlimeReadyIndF.GetValue(sc) as AbilityReadyIndicator[] : null;
     var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
     if (inds != null && abilities != null) {
      for (int slot = 0; slot < abilities.Count && slot < inds.Length && slot < shuffleMap.Length; slot++) {
       var ind = inds[slot];
       if (ind == null) continue;
       Vector3 isp = cam.WorldToScreenPoint(ind.transform.position);
       if (isp.z < 0f) continue;
       Rect badge = new Rect(isp.x + 8f, Screen.height - isp.y - 20f, 16f, 16f);
       DrawFlatRect(badge, new Color(0.14f, 0.04f, 0.24f, 0.88f));
       hudStyleSmall.normal.textColor = new Color32(236, 178, 255, 255);
       GUI.Label(badge, (shuffleMap[slot] + 1).ToString(), hudStyleSmall);
      }
     }
    }

    // D. Simon Says: draw a vivid glowing circle directly around the one usable ability indicator!
    int forcedSlot;
    if (PerkRuntime.Has(pid, "neg_forced_ability") && ForcedSlotByPlayer.TryGetValue(pid, out forcedSlot)) {
     var inds = SlimeReadyIndF != null ? SlimeReadyIndF.GetValue(sc) as AbilityReadyIndicator[] : null;
     if (inds != null && forcedSlot >= 0 && forcedSlot < inds.Length && inds[forcedSlot] != null) {
      Vector3 isp = cam.WorldToScreenPoint(inds[forcedSlot].transform.position);
      if (isp.z >= 0f) {
       float cx = isp.x;
       float cy = Screen.height - isp.y;
       float pulse = 0.5f + 0.5f * Mathf.Sin(now * 9f);
       float sz = 44f + 6f * pulse;
       var old = GUI.color;
       GUI.color = Color.Lerp(new Color32(255, 206, 86, 245), new Color32(210, 96, 255, 245), pulse * 0.45f);
       GUI.DrawTexture(new Rect(cx - sz * 0.5f, cy - sz * 0.5f, sz, sz), ringTex);
       GUI.color = old;
       if (ForcedTimerByPlayer.ContainsKey(pid)) {
        float rem = Mathf.Max(0f, (float)ForcedTimerByPlayer[pid]);
        Rect tr = new Rect(cx - 18f, cy + sz * 0.5f - 2f, 36f, 15f);
        DrawFlatRect(tr, new Color(0.08f, 0.04f, 0.14f, 0.82f));
        hudStyleSmall.normal.textColor = new Color32(255, 212, 108, 255);
        GUI.Label(tr, Mathf.CeilToInt(rem) + "s", hudStyleSmall);
       }
      }
     }
    }
   }

   // E. Floating alerts (Deck Shuffled, Fuse Defused, Phantom Dispelled, Eaten Rare/Unique!)
   for (int i = Alerts.Count - 1; i >= 0; i--) {
    var al = Alerts[i];
    float t = (now - al.BornAt) / Mathf.Max(0.1f, al.Duration);
    if (t >= 1f) { Alerts.RemoveAt(i); continue; }
    Vector3 sp = cam.WorldToScreenPoint(al.WorldPos + new Vector3(0f, t * 1.4f, 0f));
    if (sp.z < 0f) continue;
    Color c = al.Color;
    c.a = 1f - t * t;
    hudStyleBold.normal.textColor = c;
    GUI.Label(new Rect(sp.x - 130f, Screen.height - sp.y - 12f, 260f, 24f), al.Text, hudStyleBold);
   }
  }

  static void DrawFlatRect(Rect r, Color col) {
   var old = GUI.color;
   GUI.color = col;
   GUI.DrawTexture(r, whiteTex);
   GUI.color = old;
  }

  // Open Book laser: sleek, thinner, and less bright so it telegraphs aim without blinding the screen!
  static void DrawScreenLaser(Vector2 a, Vector2 b) {
   Vector2 d = b - a;
   float len = d.magnitude;
   if (len < 2f) return;
   float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
   Matrix4x4 prev = GUI.matrix;
   Color old = GUI.color;
   GUIUtility.RotateAroundPivot(ang, a);
   GUI.color = new Color(1f, 0.26f, 0.62f, 0.16f);
   GUI.DrawTexture(new Rect(a.x, a.y - 1.5f, len, 3f), whiteTex);
   GUI.color = new Color(1f, 0.72f, 0.88f, 0.46f);
   GUI.DrawTexture(new Rect(a.x, a.y - 0.5f, len, 1f), whiteTex);
   GUI.color = old;
   GUI.matrix = prev;
  }
 }

 internal sealed class TransientVisualFader : MonoBehaviour {
  public Vector3 Vel;
  public float Duration = 0.5f;
  public float StartScale = 0.6f;
  public float EndScale = 1.35f;
  float elapsed;
  SpriteRenderer ren;
  Color startCol;
  void Start() {
   ren = GetComponent<SpriteRenderer>();
   if (ren != null) startCol = ren.color;
  }
  void Update() {
   elapsed += Time.deltaTime;
   if (elapsed >= Duration) { Destroy(gameObject); return; }
   transform.position += Vel * Time.deltaTime;
   float t = elapsed / Duration;
   float sc = Mathf.Lerp(StartScale, EndScale, t);
   transform.localScale = new Vector3(sc, sc, 1f);
   if (ren != null) {
    Color c = startCol;
    c.a = startCol.a * (1f - t * t);
    ren.color = c;
   }
  }
 }
}
