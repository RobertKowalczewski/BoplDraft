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
  public bool AffectedByGravity;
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
  public float MoveDir = 1f;
  public float DecisionTimer;
  public float JumpTimer;
  public float ShootTimer;
  public float AnimPhase;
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
  static readonly Dictionary<int, Fix> FuseTimers = new Dictionary<int, Fix>();
  static readonly Dictionary<int, bool> FuseDisarmed = new Dictionary<int, bool>();
  static readonly Dictionary<int, int> FuseStartKills = new Dictionary<int, int>();
  static readonly Dictionary<int, float> FuseDefusedShownUntil = new Dictionary<int, float>();
  static readonly Dictionary<int, DemonicCosmeticSet> DemonicCosmetics = new Dictionary<int, DemonicCosmeticSet>();
  static readonly List<FloatingAlert> Alerts = new List<FloatingAlert>();

  // Client-only visual curse state
  static Sprite browsSprite, eyesSprite, hornsSprite, puffSprite, fakeShotSprite;
  static Texture2D whiteTex, dotTex, bombTex, flashlightTex, echoMaskTex;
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

  const int MaskW = 160;
  const int MaskH = 90;
  const int EchoMaskW = 200;
  const int EchoMaskH = 112;

  public static void InstallPatches(Harmony h) {
   h.Patch(AccessTools.Method(typeof(PlayerPhysics), "Move"), new HarmonyMethod(typeof(NegativePerks), "ButterMovePrefix"), null);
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
   FuseTimers.Clear();
   FuseDisarmed.Clear();
   FuseStartKills.Clear();
   FuseDefusedShownUntil.Clear();
   Alerts.Clear();
   SonarBlips.Clear();
   LastKnownPlayerPos.Clear();
   CleanupCosmetics();
   CleanupPhantom();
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

  // ==================== VARIETY ACT (CANNOT USE SAME ABILITY TWICE IN A ROW) ====================
  public static bool IsBlockedByNoRepeat(SlimeController sc, int slotIndex) {
   if (sc == null || !PerkRuntime.Has(sc.playerNumber, "neg_no_repeat")) return false;
   var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
   if (abilities == null || abilities.Count < 2 || slotIndex < 0 || slotIndex >= abilities.Count) return false;
   var ab = abilities[slotIndex];
   if (ab == null) return false;
   int lastInst;
   return LastUsedAbilityInstId.TryGetValue(sc.playerNumber, out lastInst) && lastInst == ab.GetInstanceID();
  }

  public static void RecordAbilityUsed(SlimeController sc, int slotIndex) {
   if (sc == null) return;
   var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
   if (abilities == null || slotIndex < 0 || slotIndex >= abilities.Count || abilities[slotIndex] == null) return;
   LastUsedAbilityInstId[sc.playerNumber] = abilities[slotIndex].GetInstanceID();
  }

  public static void OnPlayerKilled(int pid) {
   LastUsedAbilityInstId.Remove(pid);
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

    // 2. Hot Feet: staying still on a surface for >1.5s launches you upward in smoke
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
       SpawnSmokePuffVisual(new Vector3((float)footPos.x, (float)footPos.y, 0f), new Color(1f, 0.56f, 0.24f, 0.92f));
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
          break; // only enter one ability this tick
         }
        }
       } else {
        timers[slot] = Fix.Zero;
       }
      }
     }
    }

    // 5. Shuffled Deck: every 10s, deterministically scramble equipped abilities across buttons 1/2/3
    if (PerkRuntime.Has(pid, "neg_shuffled_deck")) {
     Fix st;
     ShuffleTimers.TryGetValue(sid, out st);
     st += dt;
     Fix interval = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "neg_shuffled_deck") > 0 ? PerkRuntime.Val(pid, "neg_shuffled_deck") : 10.0);
     if (st >= interval && !isInAb) {
      st = Fix.Zero;
      int scnt;
      ShuffleCounts.TryGetValue(sid, out scnt);
      scnt++;
      ShuffleCounts[sid] = scnt;
      ShufflePlayerDeck(sc, player, scnt);
     }
     ShuffleTimers[sid] = st;
    }

    // 6. Ticking Fuse: 20s bomb ticks above head; get a kill before 0 or explode!
    if (PerkRuntime.Has(pid, "neg_ticking_fuse")) {
     if (!FuseTimers.ContainsKey(pid)) {
      double dur = PerkRuntime.Val(pid, "neg_ticking_fuse");
      FuseTimers[pid] = PerkRuntime.FixFromDouble(dur > 0 ? dur : 20.0);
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
   }

   // 7. Projectile Magnet: enemy projectiles and items within medium range curve gently toward cursed players
   TickProjectileMagnet(slimes, dt);
  }

  static void ShufflePlayerDeck(SlimeController sc, Player player, int shuffleIndex) {
   var abilities = SlimeAbilitiesF != null ? SlimeAbilitiesF.GetValue(sc) as List<AbilityMonoBehaviour> : null;
   if (abilities == null || abilities.Count < 2) return;
   int n = abilities.Count;
   int seed = (Plugin.Match != null ? Plugin.Match.Seed : 1337) ^ ((Plugin.Match != null ? Plugin.Match.Rounds : 0) * 7919) ^ (sc.playerNumber * 131) ^ (shuffleIndex * 3571);
   var rng = new System.Random(seed);
   int[] perm = new int[n];
   for (int i = 0; i < n; i++) perm[i] = i;
   // Guarantee a non-identity permutation so the deck genuinely scrambles!
   if (n == 2) {
    perm[0] = 1; perm[1] = 0;
   } else {
    bool same = true;
    for (int tries = 0; tries < 8 && same; tries++) {
     for (int i = n - 1; i > 0; i--) {
      int j = rng.Next(i + 1);
      int tmp = perm[i]; perm[i] = perm[j]; perm[j] = tmp;
     }
     same = true;
     for (int i = 0; i < n; i++) if (perm[i] != i) { same = false; break; }
    }
    if (same) { int tmp = perm[0]; perm[0] = perm[1]; perm[1] = tmp; }
   }

   var oldAbs = new List<AbilityMonoBehaviour>(abilities);
   for (int i = 0; i < n; i++) abilities[i] = oldAbs[perm[i]];

   var timers = SlimeTimersF != null ? SlimeTimersF.GetValue(sc) as Fix[] : null;
   if (timers != null && timers.Length >= n) {
    var oldTimers = new Fix[n];
    for (int i = 0; i < n; i++) oldTimers[i] = timers[i];
    for (int i = 0; i < n; i++) timers[i] = oldTimers[perm[i]];
   }

   if (player != null && player.AbilityIcons != null && player.AbilityIcons.Count >= n) {
    var oldIcons = new List<Sprite>(player.AbilityIcons);
    for (int i = 0; i < n; i++) player.AbilityIcons[i] = oldIcons[perm[i]];
    var inds = SlimeReadyIndF != null ? SlimeReadyIndF.GetValue(sc) as AbilityReadyIndicator[] : null;
    if (inds != null) {
     for (int i = 0; i < n && i < inds.Length; i++) {
      if (inds[i] != null && player.AbilityIcons[i] != null) {
       inds[i].SetSprite(player.AbilityIcons[i], true);
       inds[i].ResetAnimation();
      }
     }
    }
   }

   if (sc.body != null) {
    AddAlert(new Vector3((float)sc.body.position.x, (float)sc.body.position.y + 2.4f, 0f), "DECK SHUFFLED!", new Color32(198, 92, 255, 255), 1.5f);
   }
  }

  static void TickProjectileMagnet(SlimeController[] slimes, Fix dt) {
   // Collect living players who have Projectile Magnet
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
    // Skip players & static/grounded things
    if (go.GetComponent<SlimeController>() != null || go.GetComponent<PlayerCollision>() != null) continue;
    var body = go.GetComponent<BoplBody>();
    if (body == null || body.IsDestroyed) continue;

    // Identify enemy projectiles / items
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
   puffSprite = BuildSprite(32, delegate(float nx, float ny) {
    float d = Mathf.Sqrt(nx * nx + ny * ny);
    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f);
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

   // Stage 1: angry brows; Stage 2: + glowing red eyes; Stage 3+: + devil horns (grow bigger at 4+)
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

  static void SpawnSmokePuffVisual(Vector3 worldPos, Color tint) {
   EnsureCosmeticSprites();
   for (int i = 0; i < 6; i++) {
    var go = new GameObject("BoplDraftPuff");
    go.transform.position = worldPos + new Vector3((i - 2.5f) * 0.22f, 0.1f, 0f);
    float sz = 0.55f + (i % 3) * 0.2f;
    go.transform.localScale = new Vector3(sz, sz, 1f);
    var r = go.AddComponent<SpriteRenderer>();
    r.sprite = puffSprite;
    r.color = tint;
    r.sortingOrder = 40;
    var fader = go.AddComponent<TransientVisualFader>();
    fader.Vel = new Vector3((i - 2.5f) * 1.4f, 1.5f + (i % 2) * 0.9f, 0f);
    fader.Duration = 0.55f;
   }
  }

  // ==================== CLIENT-SIDE UPDATE (PHANTOM CLONE AI) ====================
  // Resolves a player's current world position even when SlimeController is deactivated inside Rock, Bow, Roll, Dash, Meteor, Beam, etc.!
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
   // Player is inside an active Ability transform (Rock/BounceBall, BowTransform, Dash, Roll, Meteor, Beam, Platform, CastSpell, Drill, Throw, SparkShot...)
   var abilities = UObj.FindObjectsOfType<AbilityMonoBehaviour>();
   for (int i = 0; i < abilities.Length; i++) {
    var ab = abilities[i];
    if (ab == null || ab.IsDestroyed || !ab.gameObject.activeInHierarchy) continue;
    var holder = ab.GetComponent<IPlayerIdHolder>();
    if (holder == null || holder.GetPlayerId() != pid) continue;
    var pb = ab.GetComponent<PlayerBody>();
    if (pb != null) {
     worldPos = pb.position;
     LastKnownPlayerPos[pid] = worldPos;
     return true;
    }
    var bb = ab.GetComponent<BoplBody>();
    if (bb != null) {
     worldPos = bb.position;
     LastKnownPlayerPos[pid] = worldPos;
     return true;
    }
    var ft = ab.GetComponent<FixTransform>();
    if (ft != null) {
     worldPos = ft.position;
     LastKnownPlayerPos[pid] = worldPos;
     return true;
    }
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
   UpdatePhantomClone(localP, cursedSlime);
  }

  static void UpdatePhantomClone(Player cursedPlayer, SlimeController cursedSlime) {
   float dt = Mathf.Min(0.05f, Time.deltaTime);
   if (phantom == null) {
    SpawnPhantomClone(cursedPlayer, cursedSlime);
   }
   if (phantom == null) return;

   // Update active fake visual projectiles even if clone was killed
   UpdateFakeProjectiles(dt);
   if (!phantom.Alive || phantom.Go == null) return;

   phantom.AnimPhase += dt;
   phantom.DecisionTimer -= dt;
   phantom.JumpTimer -= dt;
   phantom.ShootTimer -= dt;

   // Read real arena platforms read-only so the hallucination walks & hops naturally and never dies by itself!
   var plats = UObj.FindObjectsOfType<StickyRoundedRectangle>();
   Vector2 myPos = phantom.Pos;

   // Apply gentle gravity
   phantom.Vel.y -= 28f * dt;
   Vector2 nextPos = myPos + phantom.Vel * dt;
   bool landed = false;

   // Simple read-only platform top support
   for (int i = 0; i < plats.Length; i++) {
    var plat = plats[i];
    if (plat == null || plat.IsDestroyed || !plat.gameObject.activeInHierarchy) continue;
    var gb = plat.GetGroundBody();
    if (gb == null || gb.IsDestroyed) continue;
    var rr = plat.rr;
    if (rr == null) continue;
    Vector2 pCenter = new Vector2((float)gb.position.x, (float)gb.position.y);
    Vec2 ext = rr.CalcExtents();
    float halfW = (float)ext.x + 0.6f;
    float halfH = (float)ext.y + 0.65f;
    float topY = pCenter.y + halfH;
    if (Mathf.Abs(nextPos.x - pCenter.x) <= halfW && myPos.y >= topY - 0.8f && nextPos.y <= topY && phantom.Vel.y <= 0.5f) {
     nextPos.y = topY;
     phantom.Vel.y = 0f;
     landed = true;
     break;
    }
   }
   phantom.Grounded = landed;

   // Cannot die by itself: if falling near water or arena edges, immediately leap safely back toward a platform!
   float waterY = SceneBounds.WaterHeight > (Fix)(-200L) ? (float)SceneBounds.WaterHeight : -13f;
   if (nextPos.y < waterY + 2.6f || Mathf.Abs(nextPos.x) > 28f || nextPos.y > 22f) {
    Vector2 safeTarget = FindSafePlatformPoint(plats, myPos);
    Vector2 dir = (safeTarget - nextPos).normalized;
    phantom.Vel = new Vector2(dir.x * 11f, Mathf.Max(14f, dir.y * 14f + 8f));
    nextPos.y = Mathf.Max(nextPos.y, waterY + 2.2f);
    nextPos.x = Mathf.Clamp(nextPos.x, -27f, 27f);
    phantom.MoveDir = safeTarget.x >= nextPos.x ? 1f : -1f;
   } else {
    if (phantom.DecisionTimer <= 0f) {
     phantom.DecisionTimer = 0.65f + (float)clientRng.NextDouble() * 1.4f;
     phantom.MoveDir = clientRng.Next(3) == 0 ? 0f : (clientRng.Next(2) == 0 ? -1f : 1f);
    }
    phantom.Vel.x = Mathf.Lerp(phantom.Vel.x, phantom.MoveDir * 9.5f, dt * 6f);
    if (phantom.Grounded && phantom.JumpTimer <= 0f) {
     phantom.JumpTimer = 0.9f + (float)clientRng.NextDouble() * 1.7f;
     phantom.Vel.y = 13.5f + (float)clientRng.NextDouble() * 4.5f;
    }
   }

   phantom.Pos = nextPos;
   phantom.Go.transform.position = new Vector3(nextPos.x, nextPos.y, 0f);
   float squash = phantom.Grounded ? (1f + 0.06f * Mathf.Sin(phantom.AnimPhase * 10f)) : 1.08f;
   float faceX = phantom.MoveDir < -0.05f ? -1f : 1f;
   phantom.Go.transform.localScale = new Vector3(faceX * (2f - squash) * 1.05f, squash * 1.05f, 1f);

   // Shoot purely visual fake shots randomly toward/near the cursed player to bait them!
   if (phantom.ShootTimer <= 0f) {
    phantom.ShootTimer = 1.5f + (float)clientRng.NextDouble() * 1.8f;
    FireFakeShotFromPhantom(cursedSlime);
   }

   // Check if the cursed player kills the phantom clone (read-only distance check, zero simulation impact!)
   if (CheckCursedPlayerHitPhantom(cursedPlayer.Id, cursedSlime, nextPos)) {
    phantom.Alive = false;
    phantom.KilledThisRound = true;
    UObj.Destroy(phantom.Go);
    phantom.Go = null;
    SpawnSmokePuffVisual(new Vector3(nextPos.x, nextPos.y, 0f), new Color32(198, 92, 255, 255));
    AddAlert(new Vector3(nextPos.x, nextPos.y + 1.5f, 0f), "PHANTOM DISPELLED!", new Color32(198, 92, 255, 255), 1.6f);
    try { AudioManager.Get().Play("death"); } catch { }
   }
  }

  static void SpawnPhantomClone(Player cursedPlayer, SlimeController cursedSlime) {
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
   Vector2 cursedPos = cursedSlime.body != null ? new Vector2((float)cursedSlime.body.position.x, (float)cursedSlime.body.position.y) : Vector2.zero;
   Vector2 spawnPos = FindSafePlatformPoint(plats, cursedPos, true);

   phantom = new PhantomCloneState();
   phantom.ImitatedPlayerId = template.playerNumber;
   phantom.Alive = true;
   phantom.Pos = spawnPos;
   phantom.DecisionTimer = 0.5f;
   phantom.JumpTimer = 1.0f;
   phantom.ShootTimer = 1.8f;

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
   }
   phantom.Go = go;
   phantom.Ren = ren;
  }

  static Vector2 FindSafePlatformPoint(StickyRoundedRectangle[] plats, Vector2 refPos, bool preferFar = false) {
   Vector2 best = new Vector2(0f, 3f);
   float bestScore = preferFar ? -1f : float.MaxValue;
   for (int i = 0; i < plats.Length; i++) {
    var plat = plats[i];
    if (plat == null || plat.IsDestroyed || !plat.gameObject.activeInHierarchy) continue;
    var gb = plat.GetGroundBody();
    if (gb == null || gb.IsDestroyed || plat.rr == null) continue;
    Vec2 ext = plat.rr.CalcExtents();
    Vector2 pt = new Vector2((float)gb.position.x, (float)gb.position.y + (float)ext.y + 0.9f);
    if (Mathf.Abs(pt.x) > 24f || pt.y < -10f) continue;
    float d = Vector2.SqrMagnitude(pt - refPos);
    if (preferFar ? (d > bestScore) : (d < bestScore)) {
     bestScore = d;
     best = pt;
    }
   }
   return best;
  }

  static void FireFakeShotFromPhantom(SlimeController cursedSlime) {
   EnsureCosmeticSprites();
   Vector2 target = cursedSlime != null && cursedSlime.body != null
    ? new Vector2((float)cursedSlime.body.position.x, (float)cursedSlime.body.position.y)
    : (phantom.Pos + new Vector2(phantom.MoveDir * 10f, 0f));
   Vector2 dir = (target - phantom.Pos).normalized;
   float jitter = ((float)clientRng.NextDouble() - 0.5f) * 0.45f;
   float cs = Mathf.Cos(jitter), sn = Mathf.Sin(jitter);
   dir = new Vector2(dir.x * cs - dir.y * sn, dir.x * sn + dir.y * cs);
   float speed = 17f + (float)clientRng.NextDouble() * 8f;

   var go = new GameObject("BoplDraftFakeShot");
   go.transform.position = new Vector3(phantom.Pos.x + dir.x * 0.9f, phantom.Pos.y + dir.y * 0.9f, 0f);
   go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
   go.transform.localScale = new Vector3(0.9f, 0.55f, 1f);
   var r = go.AddComponent<SpriteRenderer>();
   r.sprite = fakeShotSprite;
   r.color = new Color(1f, 0.42f, 0.25f, 0.95f);
   r.sortingOrder = 35;

   phantom.FakeShots.Add(new FakeProjectileVisual {
    Go = go,
    Vel = dir * speed,
    Life = 2.2f,
    AffectedByGravity = clientRng.Next(2) == 0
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
    if (fs.AffectedByGravity) fs.Vel.y -= 18f * dt;
    fs.Go.transform.position += new Vector3(fs.Vel.x * dt, fs.Vel.y * dt, 0f);
    fs.Go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(fs.Vel.y, fs.Vel.x) * Mathf.Rad2Deg);
   }
  }

  static bool CheckCursedPlayerHitPhantom(int cursedPid, SlimeController cursedSlime, Vector2 clonePos) {
   // 1. Check cursed player's own active offensive ability (Dash/Roll/Rock/Meteor/Drill/etc.) near clone
   if (cursedSlime != null && cursedSlime.body != null) {
    bool inAb = SlimeIsInAbF != null && (bool)SlimeIsInAbF.GetValue(cursedSlime);
    if (inAb) {
     Vector2 cp = new Vector2((float)cursedSlime.body.position.x, (float)cursedSlime.body.position.y);
     if (Vector2.SqrMagnitude(cp - clonePos) < 4.5f) return true;
    }
   }
   // 2. Check cursed player's active projectiles / items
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
   // 3. Check active explosions near clone
   var exps = UObj.FindObjectsOfType<Explosion>();
   for (int i = 0; i < exps.Length; i++) {
    var ex = exps[i];
    if (ex == null || ex.IsDestroyed || !ex.gameObject.activeInHierarchy) continue;
    Vector2 ep = new Vector2(ex.transform.position.x, ex.transform.position.y);
    if (Vector2.SqrMagnitude(ep - clonePos) < 16f) return true;
   }
   return false;
  }

  // ==================== IN-GAME OVERLAYS (ECHOLOCATION, FLASHLIGHT, OPEN BOOK, TICKING FUSE) ====================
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
   // Uses TryGetActivePlayerWorldPos so vision curses NEVER turn off during Rock, Bow, Dash, Roll, Meteor, or charging!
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

   // 2. Shared In-Game Visual Curses (Open Book laser + cooldowns, Ticking Fuse bomb, Floating Alerts)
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
   // Own character + active ability transform clearly visible!
   AddRevealWorldPoint(cam, aspect, new Vector3((float)origin.x, (float)origin.y, 0f), 0.088f * selfScale);

   // Own active abilities / projectiles / deployed objects clearly visible!
   var dp = DetPhysics.Get();
   if (dp != null && dp.circles != null) {
    int len = dp.circles.Length;
    for (int i = 0; i < len && EchoRevealCircles.Count < 28; i++) {
     var pp = dp.circles.physicsParents[i];
     if (pp.fixTrans == null || pp.fixTrans.IsDestroyed) continue;
     var go = pp.fixTrans.gameObject;
     if (go == null || !go.activeInHierarchy) continue;
     var holder = go.GetComponent<IPlayerIdHolder>();
     if (holder == null || holder.GetPlayerId() != pid) continue;
     if (go.GetComponent<SlimeController>() != null) continue;
     float r = go.GetComponent<BlackHole>() != null || go.GetComponent<Explosion>() != null ? 0.095f : 0.055f;
     AddRevealWorldPoint(cam, aspect, new Vector3((float)pp.fixTrans.position.x, (float)pp.fixTrans.position.y, 0f), r);
    }
   }
   var spikes = UObj.FindObjectsOfType<SpikeAttack>();
   for (int i = 0; i < spikes.Length && EchoRevealCircles.Count < 32; i++) {
    var sp = spikes[i];
    int owner;
    if (sp != null && !sp.IsDestroyed && sp.gameObject.activeInHierarchy && PerkRuntime.SpikeOwnerById.TryGetValue(sp.GetInstanceID(), out owner) && owner == pid) {
     AddRevealWorldPoint(cam, aspect, sp.transform.position, 0.068f);
    }
   }
  }

  static void RenderEcholocation(Camera cam, Player player, Vec2 origin) {
   float now = Time.realtimeSinceStartup;
   var dp = DetPhysics.Get();

   // Cast 180 full 360-degree radial rays starting from player center (skipping ONLY own collider!) so terrain underneath & distant objects are ALWAYS crystal clear!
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
       // Skip own character / own active ability collider so rays exit cleanly in all 360 degrees!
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

     // Intersect horizontal water surface so you see the water line in 360 degrees
     float waterT = float.MaxValue;
     if (sy < -0.015f && (float)origin.y > waterY) {
      waterT = (waterY - (float)origin.y) / sy;
      if (waterT <= 0f || waterT > 130f) waterT = float.MaxValue;
     }

     float hitT = hasHit ? (float)bestDist : float.MaxValue;

     // Also ray-check client-side Phantom Clone if active!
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
      // Scale dot size slightly UP with distance so far terrain, enemies, and projectiles remain super crisp & easy to read!
      float distBoost = Mathf.Lerp(0f, 3.5f, Mathf.Clamp01(hitT / 38f));
      Color blipCol = new Color32(88, 248, 255, 255); // terrain = vivid cyan
      float sz = 8.0f + distBoost;
      var go = bestHit.pp.fixTrans.gameObject;
      if (go != null) {
       if (go.GetComponent<SlimeController>() != null || go.GetComponent<PlayerCollision>() != null) {
        blipCol = new Color32(255, 68, 118, 255); // enemy player = vivid crimson
        sz = 11.0f + distBoost;
       } else if (go.GetComponent<Projectile>() != null || go.GetComponent<GrenadeExplode>() != null ||
        go.GetComponent<Arrow>() != null || go.GetComponent<Mine>() != null || go.GetComponent<Missile>() != null ||
        go.GetComponent<BlackHole>() != null || go.GetComponent<SpikeAttack>() != null) {
        blipCol = new Color32(255, 224, 84, 255); // projectiles & hazards = vivid gold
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

   // Build dynamic pitch-black mask with clear cutouts over yourself & your own abilities so you see them normally!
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

   // Subtle expanding sonar pulse ring around player
   Vector3 pSp = cam.WorldToScreenPoint(new Vector3((float)origin.x, (float)origin.y, 0f));
   float pGuiX = pSp.x;
   float pGuiY = Screen.height - pSp.y;
   float pulseT = (now * 0.85f) % 1f;
   float pulseR = Mathf.Lerp(24f, Screen.height * 0.52f, pulseT);
   GUI.color = new Color(0.32f, 0.88f, 1f, (1f - pulseT) * 0.11f);
   GUI.DrawTexture(new Rect(pGuiX - pulseR, pGuiY - pulseR, pulseR * 2f, pulseR * 2f), dotTex);

   // Draw all 360-degree sonar intersection blips brightly (outer glow + crisp white-hot core for distant readability)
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
      // 100% opaque pitch black (alpha 255) outside the cone!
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

    // A. Open Book: bright permanent aim laser + floating exact ability cooldowns above head!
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

     // Exact ability cooldown pills floating above head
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

    // B. Ticking Fuse: 20s bomb ticking visibly above head!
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
   }

   // C. Floating alerts (Deck Shuffled, Fuse Defused, Phantom Dispelled)
   for (int i = Alerts.Count - 1; i >= 0; i--) {
    var al = Alerts[i];
    float t = (now - al.BornAt) / Mathf.Max(0.1f, al.Duration);
    if (t >= 1f) { Alerts.RemoveAt(i); continue; }
    Vector3 sp = cam.WorldToScreenPoint(al.WorldPos + new Vector3(0f, t * 1.4f, 0f));
    if (sp.z < 0f) continue;
    Color c = al.Color;
    c.a = 1f - t * t;
    hudStyleBold.normal.textColor = c;
    GUI.Label(new Rect(sp.x - 90f, Screen.height - sp.y - 12f, 180f, 24f), al.Text, hudStyleBold);
   }
  }

  static void DrawFlatRect(Rect r, Color col) {
   var old = GUI.color;
   GUI.color = col;
   GUI.DrawTexture(r, whiteTex);
   GUI.color = old;
  }

  static void DrawScreenLaser(Vector2 a, Vector2 b) {
   Vector2 d = b - a;
   float len = d.magnitude;
   if (len < 2f) return;
   float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
   Matrix4x4 prev = GUI.matrix;
   Color old = GUI.color;
   GUIUtility.RotateAroundPivot(ang, a);
   GUI.color = new Color(1f, 0.22f, 0.65f, 0.42f);
   GUI.DrawTexture(new Rect(a.x, a.y - 3.5f, len, 7f), whiteTex);
   GUI.color = new Color(1f, 0.88f, 0.96f, 0.92f);
   GUI.DrawTexture(new Rect(a.x, a.y - 1f, len, 2f), whiteTex);
   GUI.color = old;
   GUI.matrix = prev;
  }
 }

 internal sealed class TransientVisualFader : MonoBehaviour {
  public Vector3 Vel;
  public float Duration = 0.5f;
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
   transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.35f, t);
   if (ren != null) {
    Color c = startCol;
    c.a = startCol.a * (1f - t);
    ren.color = c;
   }
  }
 }
}
