using System;
using System.Collections.Generic;
using System.Reflection;
using BoplFixedMath;
using HarmonyLib;
using UnityEngine;
using UObj = UnityEngine.Object;

namespace BoplDraft {
 internal static class WeaponPerks_RaysAndBeams {
  static readonly FieldInfo QuantumMaxDistF = AccessTools.Field(typeof(ShootQuantum), "maxDistance");
  static readonly FieldInfo QuantumRayPartF = AccessTools.Field(typeof(ShootQuantum), "rayParticle");
  static readonly FieldInfo QuantumAbilityF = AccessTools.Field(typeof(ShootQuantum), "ability");
  static readonly FieldInfo QuantumPlayerCdF = AccessTools.Field(typeof(ShootQuantum), "onPlayerHitCD");
  static readonly MethodInfo QuantumSpawnRayM = AccessTools.Method(typeof(ShootQuantum), "spawnRayCastEffect");

  static readonly FieldInfo QtLifeSpanF = AccessTools.Field(typeof(QuantumTunnel), "LifeSpan");
  static readonly FieldInfo QtAgeF = AccessTools.Field(typeof(QuantumTunnel), "age");
  static readonly FieldInfo QtInitF = AccessTools.Field(typeof(QuantumTunnel), "IsInitialized");
  static readonly FieldInfo QtVictimF = AccessTools.Field(typeof(QuantumTunnel), "Victim");
  static readonly FieldInfo ScaleMaxDistF = AccessTools.Field(typeof(ShootScaleChange), "maxDistance");
  static readonly FieldInfo ScaleRayPartF = AccessTools.Field(typeof(ShootScaleChange), "rayParticle");
  static readonly MethodInfo ScaleSpawnRayM = AccessTools.Method(typeof(ShootScaleChange), "spawnRayCastEffect");
  static readonly FieldInfo SlimeScaleDiffF = AccessTools.Field(typeof(SlimeController), "scaleDiffBeforeNomNom");
  static readonly FieldInfo SlimeScaleIncF = AccessTools.Field(typeof(SlimeController), "scaleIncreaseOnNom");
  static readonly FieldInfo PhyBodyF = AccessTools.Field(typeof(PlayerPhysics), "body");

  static readonly FieldInfo DupeMaxDistF = AccessTools.Field(typeof(ShootDuplicator), "maxDistance");
  static readonly FieldInfo DupeRayPartF = AccessTools.Field(typeof(ShootDuplicator), "rayParticle");

  static readonly FieldInfo BeamInfoF = AccessTools.Field(typeof(Beam), "playerInfo");
  static readonly FieldInfo BeamPlayerF = AccessTools.Field(typeof(Beam), "player");
  static readonly FieldInfo BeamBodyF = AccessTools.Field(typeof(Beam), "body");
  static readonly FieldInfo BeamPhysicsF = AccessTools.Field(typeof(Beam), "physics");
  static readonly FieldInfo BeamStaffDirF = AccessTools.Field(typeof(Beam), "staffDir");
  static readonly FieldInfo BeamStateF = AccessTools.Field(typeof(Beam), "state");
  static readonly FieldInfo BeamAnimatorF = AccessTools.Field(typeof(Beam), "animator");
  static readonly FieldInfo BeamOrbEffectF = AccessTools.Field(typeof(Beam), "orbEffect");

  static readonly FieldInfo DetBeamsThisFrameF = AccessTools.Field(typeof(DetPhysics), "beamsThisFrame");
  static readonly FieldInfo DetBeamBodiesF = AccessTools.Field(typeof(DetPhysics), "beamBodies");
  static readonly FieldInfo DetBeamHitRRsF = AccessTools.Field(typeof(DetPhysics), "beamRaycastHitRRs");
  static readonly FieldInfo DetBeamPoolF = AccessTools.Field(typeof(DetPhysics), "beamObjectPool");
  static readonly FieldInfo DetBeamReflF = AccessTools.Field(typeof(DetPhysics), "beamIsReflected");
  static readonly FieldInfo DetBeamRolesF = AccessTools.Field(typeof(DetPhysics), "beamRoles");
  static readonly FieldInfo DetDupListF = AccessTools.Field(typeof(DetPhysics), "duplicatedObjects");
  static readonly FieldInfo TpiFixTransF = AccessTools.Field(typeof(TeleportIndicator), "fixTrans");

  static readonly Dictionary<int, Fix> BaseQuantumWallDur = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseQuantumMinDur = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseDupeShakeDur = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseBeamAngSpd = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseBeamMaxTime = new Dictionary<int, Fix>();
  static readonly Dictionary<int, Fix> BaseBeamMaxTimeAir = new Dictionary<int, Fix>();
  static readonly Dictionary<int, int> DupeEffectOwnerById = new Dictionary<int, int>();
  static readonly List<RaycastInformation> BlinkRayHitBuf = new List<RaycastInformation>(16);

  static int currentRayShooterId = -1;
  static string currentRayWeapon = null;
  static ShootQuantum currentQuantumShooter = null;
  static int activeDupeEffectOwner = -1;
  static bool insideModRay;
  static bool emittingChildBeam;

  public static void ResetCaches() {
   BaseQuantumWallDur.Clear(); BaseQuantumMinDur.Clear();
   BaseDupeShakeDur.Clear();
   BaseBeamAngSpd.Clear(); BaseBeamMaxTime.Clear(); BaseBeamMaxTimeAir.Clear();
   DupeEffectOwnerById.Clear();
   activeDupeEffectOwner = -1;
  }

  public static void InstallPatches(Harmony h) {
   // Blink Gun
   h.Patch(AccessTools.Method(typeof(ShootQuantum), "Shoot"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "BlinkShootPrefix"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "BlinkShootPostfix"));
   h.Patch(AccessTools.Method(typeof(ShootQuantum), "BlinkObject"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "BlinkObjectPrefix"), null);
   h.Patch(AccessTools.Method(typeof(QuantumTunnel), "DelayedInit"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "QuantumDelayedInitPrefix"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "QuantumDelayedInitPostfix"));
   h.Patch(AccessTools.Method(typeof(QuantumTunnel), "Init", new Type[] { typeof(GameObject), typeof(Fix), typeof(Material), typeof(bool) }), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "QuantumInitPrefix"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "QuantumInitPostfix"));
   h.Patch(AccessTools.Method(typeof(QuantumTunnel), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "QuantumUpdatePrefix"), null);

   // Growth & Shrink Ray
   h.Patch(AccessTools.Method(typeof(ShootScaleChange), "Shoot"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "ScaleShootPrefix"), null);
   h.Patch(AccessTools.Method(typeof(ShootScaleChange), "ApplyScaleChange"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "ScaleApplyPrefix"), null);
   h.Patch(AccessTools.Method(typeof(ScaleChanger), "Init"), null, new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "ScaleChangerInitPostfix"));

   // Duplicator
   h.Patch(AccessTools.Method(typeof(ShootDuplicator), "Shoot"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupeShootPrefix"), null);
   h.Patch(AccessTools.Method(typeof(ShootDuplicator), "ApplyDuplicationEffect"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupeApplyPrefix"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupeApplyPostfix"));
   h.Patch(AccessTools.Method(typeof(ShootDuplicator), "DuplicateObject"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupeObjectPrefix"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupeObjectPostfix"));
   h.Patch(AccessTools.Method(typeof(ShootDuplicator), "FanOut"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupeFanOutPrefix"), null);
   h.Patch(AccessTools.Method(typeof(ShootDuplicator), "duplicateBoplBody"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupeBoplBodyPrefix"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupeBoplBodyPostfix"));
   h.Patch(AccessTools.Method(typeof(DuplicatePlatformEffect), "Initialize"), null, new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupePlatformEffectInitPostfix"));
   h.Patch(AccessTools.Method(typeof(DuplicatePlatformEffect), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupePlatformEffectUpdatePrefix"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupePlatformEffectUpdatePostfix"));
   h.Patch(AccessTools.Method(typeof(DetPhysics), "DeleteObjectFromDuplicateListWithId"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DupeDeleteCapPrefix"), null);

   // Beam
   h.Patch(AccessTools.Method(typeof(Beam), "OnEnterAbility"), null, new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "BeamEnterPostfix"));
   h.Patch(AccessTools.Method(typeof(Beam), "UpdateSim"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "BeamUpdatePrefix"), null);
   h.Patch(AccessTools.Method(typeof(Beam), "UpdateBeam"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "BeamAimLockPrefix"), null);
   h.Patch(AccessTools.Method(typeof(DetPhysics), "AddBeamBody"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DetAddBeamPrefix"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DetAddBeamPostfix"));
   h.Patch(AccessTools.Method(typeof(DetPhysics), "renderBeams"), null, new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "DetRenderBeamsPostfix"));
   h.Patch(AccessTools.Method(typeof(PlayerCollision), "killPlayer"), new HarmonyMethod(typeof(WeaponPerks_RaysAndBeams), "BeamSelfSafePrefix"), null);
  }

  public static void ApplyStatic(GameObject go, int pid, string wep) {
   if (wep == "Blink Gun") {
    var sq = go.GetComponent<ShootQuantum>();
    if (sq != null) {
     int id = sq.GetInstanceID();
     if (!BaseQuantumWallDur.ContainsKey(id)) {
      BaseQuantumWallDur[id] = sq.WallDuration;
      BaseQuantumMinDur[id] = sq.minPlayerDuration;
     }
     Fix f = PerkRuntime.IncreaseFix(pid, "blink_duration");
     sq.WallDuration = BaseQuantumWallDur[id] * f;
     sq.minPlayerDuration = BaseQuantumMinDur[id] * f;
    }
   } else if (wep == "Duplicator") {
    var sd = go.GetComponent<ShootDuplicator>();
    if (sd != null) {
     int id = sd.GetInstanceID();
     if (!BaseDupeShakeDur.ContainsKey(id)) BaseDupeShakeDur[id] = sd.PlatformShakeDuration;
     Fix f = PerkRuntime.IncreaseFix(pid, "dupe_terrain_speed");
     if (f > Fix.Zero) sd.PlatformShakeDuration = Fix.Max((Fix)0.12, BaseDupeShakeDur[id] / f);
    }
   } else if (wep == "Beam") {
    var b = go.GetComponent<Beam>();
    if (b != null) {
     int id = b.GetInstanceID();
     if (!BaseBeamAngSpd.ContainsKey(id)) {
      BaseBeamAngSpd[id] = b.angularAimSpeed;
      BaseBeamMaxTime[id] = b.maxTime;
      BaseBeamMaxTimeAir[id] = b.maxTimeAir;
     }
     b.angularAimSpeed = BaseBeamAngSpd[id] * PerkRuntime.IncreaseFix(pid, "beam_turn");
     Fix durF = PerkRuntime.IncreaseFix(pid, "beam_duration");
     b.maxTime = BaseBeamMaxTime[id] * durF;
     b.maxTimeAir = BaseBeamMaxTimeAir[id] * durF;
    }
   }
  }

  // ==================== SHARED SCREEN-EDGE INTERSECTION & REFLECTION ====================
  static bool IntersectScreenEdge(Vec2 origin, Vec2 dir, Fix maxDist, out Fix hitDist, out Vec2 hitPos, out Vec2 edgeNormal, out bool hitWater) {
   hitDist = maxDist;
   hitPos = origin + dir * maxDist;
   edgeNormal = Vec2.up;
   hitWater = false;
   Fix leftX = SceneBounds.Camera_XMin;
   Fix rightX = SceneBounds.Camera_XMax;
   Fix topY = SceneBounds.Camera_YMax;
   Fix botY = SceneBounds.WaterHeight; // Bottom edge = water surface (per Q9)
   bool found = false;

   if (dir.x < (Fix)(-0.0001)) {
    Fix t = (leftX - origin.x) / dir.x;
    if (t > (Fix)0.05 && t < hitDist) { hitDist = t; edgeNormal = Vec2.right; hitWater = false; found = true; }
   } else if (dir.x > (Fix)0.0001) {
    Fix t = (rightX - origin.x) / dir.x;
    if (t > (Fix)0.05 && t < hitDist) { hitDist = t; edgeNormal = -Vec2.right; hitWater = false; found = true; }
   }
   if (dir.y > (Fix)0.0001) {
    Fix t = (topY - origin.y) / dir.y;
    if (t > (Fix)0.05 && t < hitDist) { hitDist = t; edgeNormal = -Vec2.up; hitWater = false; found = true; }
   } else if (dir.y < (Fix)(-0.0001)) {
    Fix t = (botY - origin.y) / dir.y;
    if (t > (Fix)0.05 && t < hitDist) { hitDist = t; edgeNormal = Vec2.up; hitWater = true; found = true; }
   }
   if (found) hitPos = origin + dir * hitDist;
   return found;
  }

  static Vec2 ComputeReflectedDir(Vec2 curDir, Vec2 hitPos, Vec2 normal, int playerId, bool autoAim) {
   if (autoAim) {
    Vec2 enemyPos; SlimeController sc;
    if (PerkRuntime.FindNearestEnemy(playerId, hitPos, out enemyPos, out sc)) {
     Vec2 aimed = Vec2.NormalizedSafe(enemyPos - hitPos);
     if (aimed != Vec2.zero) return aimed;
    }
   }
   Vec2 n = Vec2.NormalizedSafe(normal);
   if (n == Vec2.zero) n = Vec2.up;
   return Vec2.NormalizedSafe(curDir - (Fix)2L * Vec2.Dot(curDir, n) * n);
  }

  static Vec2 SurfaceNormal(RaycastInformation hit, Vec2 dir) {
   if (hit.pp.fixTrans != null) {
    var srr = hit.pp.fixTrans.GetComponent<StickyRoundedRectangle>();
    if (srr != null && !srr.IsDestroyed) {
     Vec2 n = srr.currentNormal(hit.nearPos);
     if (n != Vec2.zero) return n;
    }
   }
   return -dir;
  }

  static void MaybeHideRayParticle(ParticleSystem ps, int playerId) {
   if (ps == null) return;
   if (PerkRuntime.IsPlayerInvisible(playerId) && PerkRuntime.Has(playerId, "invis_proj")) {
    var p = PlayerHandler.Get().GetPlayer(playerId);
    bool local = p != null && p.IsLocalPlayer;
    var main = ps.main;
    Color c = main.startColor.color;
    c.a = local ? 0.2f : 0f;
    main.startColor = c;
   }
  }

  // Spawn an independent ParticleSystem per bounce segment so Screen Ricochet & Surface Ricochet display ALL segments simultaneously!
  static void SpawnMultiRayVisual(ParticleSystem rayPrefab, ParticleSystem hitPrefab, Vector2 start, Vector2 dir, float dist, bool didHit, Vec2 normal, int playerId) {
   if (rayPrefab != null && dist > 0.05f) {
    try {
     var ps = UObj.Instantiate(rayPrefab);
     var shape = ps.shape;
     var emission = ps.emission;
     if (emission.burstCount > 0) {
      var burst = emission.GetBurst(0);
      float baseX = shape.scale.x > 0.01f ? shape.scale.x : 1f;
      float density = burst.count.constant / baseX;
      shape.scale = new Vector3(dist, shape.scale.y, shape.scale.z);
      burst.count = dist * density;
      emission.SetBurst(0, burst);
     } else {
      shape.scale = new Vector3(dist, shape.scale.y, shape.scale.z);
     }
     ps.transform.right = dir;
     ps.transform.position = start + dir * dist * 0.5f;
     if (ps.transform.childCount > 0) {
      var childPs = ps.transform.GetChild(0).GetComponent<ParticleSystem>();
      if (childPs != null) {
       var cs = childPs.shape;
       var ce = childPs.emission;
       if (ce.burstCount > 0) {
        var cb = ce.GetBurst(0);
        float cBaseX = cs.scale.x > 0.01f ? cs.scale.x : 1f;
        float cDens = cb.count.constant / cBaseX;
        cs.scale = new Vector3(dist, cs.scale.y, cs.scale.z);
        cb.count = dist * cDens;
        ce.SetBurst(0, cb);
       }
       MaybeHideRayParticle(childPs, playerId);
      }
     }
     MaybeHideRayParticle(ps, playerId);
     ps.Play();
     UObj.Destroy(ps.gameObject, 1.5f);
    } catch { }
   }
   if (didHit && hitPrefab != null) {
    try {
     var hp = UObj.Instantiate(hitPrefab);
     hp.transform.position = start + dir * dist;
     hp.transform.up = (Vector3)normal;
     MaybeHideRayParticle(hp, playerId);
     hp.Play();
     UObj.Destroy(hp.gameObject, 1.5f);
    } catch { }
   }
  }

  public static void BlinkShootPostfix() {
   if (!insideModRay) {
    currentRayShooterId = -1;
    currentRayWeapon = null;
    currentQuantumShooter = null;
   }
  }

  // ==================== BLINK GUN ====================
  public static bool BlinkShootPrefix(ShootQuantum __instance, Vec2 __0, Vec2 __1, ref bool __2, int __3, bool __4) {
   if (!Plugin.Active || insideModRay || __instance == null) return true;
   int pid = __3;
   ApplyStatic(__instance.gameObject, pid, "Blink Gun");
   MaybeHideRayParticle(QuantumRayPartF != null ? QuantumRayPartF.GetValue(__instance) as ParticleSystem : null, pid);

   int surfBounces = (int)Math.Round(PerkRuntime.Val(pid, "blink_surface_bounce"));
   int edgeBounces = PerkRuntime.Has(pid, "blink_edge_bounce") ? (int)Math.Round(PerkRuntime.Val(pid, "blink_edge_bounce")) : 0;
   int pierces = (int)Math.Round(PerkRuntime.Val(pid, "blink_pierce"));
   bool autoAim = PerkRuntime.Has(pid, "blink_autoaim");

   // Black Hole Void Echo Unique (fire copy from owned black holes!)
   if (!__4 && !PerkRuntime.SuppressBlackHoleEcho && PerkRuntime.Has(pid, "bh_echo")) {
    WeaponPerks_ArenaAndSpells.EchoRayFromBlackHoles(pid, __1, delegate(Vec2 bhOrigin, Vec2 bhDir) {
     bool hf = false;
     __instance.Shoot(bhOrigin, bhDir, ref hf, pid, false);
    });
   }
   // Teleport Portal Echo Unique (fire copy from owned teleport markers!)
   if (!__4 && !PerkRuntime.SuppressTeleportEcho && PerkRuntime.Has(pid, "tp_echo")) {
    WeaponPerks_Mobility.EchoRayFromTeleports(pid, __1, delegate(Vec2 tpOrigin, Vec2 tpDir) {
     bool hf = false;
     __instance.Shoot(tpOrigin, tpDir, ref hf, pid, false);
    });
   }

   if (surfBounces <= 0 && edgeBounces <= 0 && pierces <= 0 && !autoAim) {
    currentRayShooterId = pid;
    currentRayWeapon = "Blink Gun";
    currentQuantumShooter = __instance;
    return true;
   }

   insideModRay = true;
   currentRayShooterId = pid;
   currentRayWeapon = "Blink Gun";
   currentQuantumShooter = __instance;
   try {
    RunMultiBounceBlink(__instance, __0, Vec2.NormalizedSafe(__1), ref __2, pid, surfBounces, edgeBounces, pierces, autoAim);
   } finally {
    insideModRay = false;
    currentRayShooterId = -1;
    currentRayWeapon = null;
    currentQuantumShooter = null;
   }
   return false;
  }

  static RaycastInformation RaycastSkipIds(Vec2 origin, Vec2 dir, Fix maxDist, LayerMask mask, HashSet<int> skipIds) {
   var dp = DetPhysics.Get();
   if (skipIds == null || skipIds.Count == 0) return dp.RaycastToClosest(origin, dir, maxDist, mask);
   BlinkRayHitBuf.Clear();
   dp.RaycastAll(origin, dir, maxDist, mask, BlinkRayHitBuf, 16);
   RaycastInformation best = default(RaycastInformation);
   Fix bestDist = maxDist + Fix.One;
   for (int i = 0; i < BlinkRayHitBuf.Count; i++) {
    var rh = BlinkRayHitBuf[i];
    if (!(bool)rh) continue;
    if (skipIds.Contains(rh.pp.instanceId)) continue;
    if (rh.nearDist < bestDist) {
     bestDist = rh.nearDist;
     best = rh;
    }
   }
   return best;
  }

  static void RunMultiBounceBlink(ShootQuantum sq, Vec2 origin, Vec2 dir, ref bool hasFired, int pid, int surfBounces, int edgeBounces, int pierces, bool autoAim) {
   Fix maxDist = QuantumMaxDistF != null ? (Fix)QuantumMaxDistF.GetValue(sq) : (Fix)100L;
   int waterLayer = LayerMask.NameToLayer("Water");
   int wallLayer = LayerMask.NameToLayer("wall");
   bool usedWater = false;
   var piercedIds = new HashSet<int>();
   int totalSteps = 1 + surfBounces + edgeBounces + pierces + 3;
   for (int step = 0; step < totalSteps; step++) {
    var hit = RaycastSkipIds(origin, dir, maxDist, sq.collisionMask, piercedIds);
    Fix edgeDist = Fix.Zero; Vec2 edgePos = Vec2.zero; Vec2 edgeNorm = Vec2.up; bool edgeWater = false;
    bool hasEdge = edgeBounces > 0 && IntersectScreenEdge(origin, dir, maxDist, out edgeDist, out edgePos, out edgeNorm, out edgeWater);

    if ((bool)hit && (!hasEdge || hit.nearDist <= edgeDist)) {
     if (hit.layer == waterLayer) {
      SpawnMultiRayVisual(sq.RaycastParticlePrefab, sq.RaycastParticleHitPrefab, (Vector2)origin, (Vector2)dir, (float)hit.nearDist, true, Vec2.up, pid);
      if (!usedWater || edgeBounces > 0) {
       if (usedWater) edgeBounces--;
       usedWater = true;
       piercedIds.Clear();
       origin = hit.nearPos + Vec2.up * (Fix)0.2;
       dir = ComputeReflectedDir(dir, origin, Vec2.up, pid, autoAim);
       continue;
      }
      break;
     }
     Vec2 normal = SurfaceNormal(hit, dir);
     SpawnMultiRayVisual(sq.RaycastParticlePrefab, sq.RaycastParticleHitPrefab, (Vector2)origin, (Vector2)dir, (float)hit.nearDist, true, normal, pid);
     // Affect hit surface/object!
     sq.BlinkObject(hit, origin, dir, normal, ref hasFired, pid, step > 0);

     // Phase Piercer Rare: prioritize piercing through objects/terrain unless paired with Surface Ricochet
     // AND continuing straight would miss everything and go off screen (with no Screen Ricochet bounces left)!
     if (pierces > 0) {
      bool shouldBounceInstead = false;
      Vec2 pierceOrigin = hit.nearPos + dir * (Fix)0.12;
      if (hit.layer == wallLayer && surfBounces > 0 && edgeBounces <= 0) {
       var lookSkip = new HashSet<int>(piercedIds);
       lookSkip.Add(hit.pp.instanceId);
       var ahead = RaycastSkipIds(pierceOrigin, dir, maxDist, sq.collisionMask, lookSkip);
       if (!(bool)ahead || ahead.layer == waterLayer) {
        shouldBounceInstead = true;
       }
      }
      if (!shouldBounceInstead) {
       pierces--;
       piercedIds.Add(hit.pp.instanceId);
       origin = pierceOrigin;
       continue;
      }
     }

     // Surface bounce?
     if (hit.layer == wallLayer && surfBounces > 0) {
      surfBounces--;
      piercedIds.Clear();
      origin = hit.nearPos + normal * (Fix)0.35;
      dir = ComputeReflectedDir(dir, origin, normal, pid, autoAim);
      continue;
     }
     break;
    } else if (hasEdge && edgeBounces > 0) {
     SpawnMultiRayVisual(sq.RaycastParticlePrefab, sq.RaycastParticleHitPrefab, (Vector2)origin, (Vector2)dir, (float)edgeDist, true, edgeNorm, pid);
     edgeBounces--;
     piercedIds.Clear();
     origin = edgePos + edgeNorm * (Fix)0.35;
     dir = ComputeReflectedDir(dir, origin, edgeNorm, pid, autoAim);
     continue;
    } else {
     SpawnMultiRayVisual(sq.RaycastParticlePrefab, sq.RaycastParticleHitPrefab, (Vector2)origin, (Vector2)dir, (float)maxDist, false, Vec2.up, pid);
     break;
    }
   }
   hasFired = true;
  }

  // ==================== BLINK VOID VAULT & IDENTITY THEFT (IMPERSONATE) ====================
  // Walls/platforms use DelayedInit (Init runs ~1s later when currentRayShooterId is already cleared!),
  // so capture owner & register Void Vault here too!
  public static void QuantumDelayedInitPrefix(QuantumTunnel __instance) {
   if (!Plugin.Active || __instance == null || currentRayShooterId <= 0) return;
   int qid = __instance.GetInstanceID();
   PerkRuntime.QuantumOwnerById[qid] = currentRayShooterId;
   PerkRuntime.NonPlayerQuantum.Add(qid);
  }

  public static void QuantumDelayedInitPostfix(QuantumTunnel __instance) {
   if (!Plugin.Active || __instance == null) return;
   int qid = __instance.GetInstanceID();
   int pid;
   if (!PerkRuntime.QuantumOwnerById.TryGetValue(qid, out pid)) return;
   RegisterVoidVault(__instance, pid);
  }

  static void RegisterVoidVault(QuantumTunnel qt, int pid) {
   if (qt == null || qt.IsDestroyed || !PerkRuntime.Has(pid, "blink_permanent")) return;
   int cap = (int)Math.Round(PerkRuntime.Val(pid, "blink_permanent"));
   List<QuantumTunnel> q;
   if (!PerkRuntime.PermanentBlinkQueues.TryGetValue(pid, out q)) {
    q = new List<QuantumTunnel>();
    PerkRuntime.PermanentBlinkQueues[pid] = q;
   }
   q.RemoveAll(x => x == null || x.IsDestroyed);
   if (!q.Contains(qt)) q.Add(qt);
   while (q.Count > cap) {
    var oldest = q[0];
    q.RemoveAt(0);
    if (oldest != null && !oldest.IsDestroyed && QtLifeSpanF != null && QtAgeF != null) {
     QtAgeF.SetValue(oldest, (Fix)QtLifeSpanF.GetValue(oldest) + (Fix)1L);
    }
   }
  }

  static Fix pendingBlinkFlusterDur;
  static Fix pendingBlinkDrowsyDur;

  // Identity Theft Unique: hitting a player with Blink Gun swaps weapons & perks between shooter and target for 10s
  // AND still blinks / disappears the target as normal!
  // Snapshot Fluster & Drowsy durations BEFORE StartBuildSwap so Identity Theft + Fluster/Drowsy always work together!
  public static bool BlinkObjectPrefix(ShootQuantum __instance, RaycastInformation __0, Vec2 __1, Vec2 __2, Vec2 __3, ref bool __4, int __5, bool __6) {
   pendingBlinkFlusterDur = Fix.Zero;
   pendingBlinkDrowsyDur = Fix.Zero;
   if (!Plugin.Active || __instance == null || __5 <= 0) return true;
   if (__0.layer != LayerMask.NameToLayer("Player") || __0.pp.fixTrans == null) return true;
   if (PerkRuntime.Has(__5, "blink_silence")) pendingBlinkFlusterDur = PerkRuntime.FixFromDouble(PerkRuntime.Val(__5, "blink_silence"));
   if (PerkRuntime.Has(__5, "blink_root")) pendingBlinkDrowsyDur = PerkRuntime.FixFromDouble(PerkRuntime.Val(__5, "blink_root"));
   if (!PerkRuntime.Has(__5, "blink_impersonate")) return true;
   var victimGo = __0.pp.fixTrans.gameObject;
   var holder = victimGo != null ? victimGo.GetComponent<IPlayerIdHolder>() : null;
   int victimId = holder != null ? holder.GetPlayerId() : 0;
   if (victimId <= 0 || victimId == __5) return true;

   Fix swapDur = PerkRuntime.FixFromDouble(PerkRuntime.Val(__5, "blink_impersonate"));
   if (swapDur <= Fix.Zero) swapDur = (Fix)10L;
   StartBuildSwap(__5, victimId, swapDur, __instance.gameObject, victimGo);
   // Return true so vanilla BlinkObject proceeds and blinks/disappears the hit player normally!
   return true;
  }

  public static void QuantumInitPrefix(QuantumTunnel __instance, GameObject __0, ref Fix __1, bool __3) {
   if (!Plugin.Active || __instance == null) return;
   int qid = __instance.GetInstanceID();
   int pid = currentRayShooterId;
   if (pid <= 0) {
    if (!PerkRuntime.QuantumOwnerById.TryGetValue(qid, out pid) || pid <= 0) return;
   } else {
    PerkRuntime.QuantumOwnerById[qid] = pid;
   }
   if (!__3) {
    PerkRuntime.NonPlayerQuantum.Add(qid);
   } else {
    if (pendingBlinkFlusterDur > Fix.Zero) PerkRuntime.QuantumFlusterDur[qid] = pendingBlinkFlusterDur;
    if (pendingBlinkDrowsyDur > Fix.Zero) PerkRuntime.QuantumDrowsyDur[qid] = pendingBlinkDrowsyDur;
    pendingBlinkFlusterDur = Fix.Zero;
    pendingBlinkDrowsyDur = Fix.Zero;
   }
  }

  public static void QuantumInitPostfix(QuantumTunnel __instance, GameObject __0, Fix __1, bool __3) {
   if (!Plugin.Active || __instance == null) return;
   int qid = __instance.GetInstanceID();
   int pid;
   if (!PerkRuntime.QuantumOwnerById.TryGetValue(qid, out pid)) return;

   // Void Vault Rare: non-player objects stay vanished until max cap (3/4/5) exceeded
   if (!__3) {
    RegisterVoidVault(__instance, pid);
   }
  }

  public static void QuantumUpdatePrefix(QuantumTunnel __instance) {
   if (!Plugin.Active || __instance == null || __instance.IsDestroyed) return;
   int qid = __instance.GetInstanceID();
   int pid;
   if (!PerkRuntime.QuantumOwnerById.TryGetValue(qid, out pid)) return;

   // Void Vault Rare: freeze non-player objects inside vault
   if (PerkRuntime.NonPlayerQuantum.Contains(qid)) {
    if (!PerkRuntime.Has(pid, "blink_permanent")) return;
    List<QuantumTunnel> q;
    if (PerkRuntime.PermanentBlinkQueues.TryGetValue(pid, out q) && q.Contains(__instance)) {
     // Keep age frozen at 0.2s so object never returns on timer while inside the vault!
     if (QtAgeF != null) QtAgeF.SetValue(__instance, (Fix)0.2);
    }
    return;
   }

   // Fluster Rare (cannot use abilities for 3/5/7s) & Drowsy Rare (cannot move for 2/3/4s) when blinked player reappears!
   bool isInit = QtInitF != null && (bool)QtInitF.GetValue(__instance);
   if (isInit && QtAgeF != null && QtLifeSpanF != null && QtVictimF != null) {
    Fix age = (Fix)QtAgeF.GetValue(__instance);
    Fix life = (Fix)QtLifeSpanF.GetValue(__instance);
    if (age > life) {
     var vicGo = QtVictimF.GetValue(__instance) as GameObject;
     var holder = vicGo != null ? vicGo.GetComponent<IPlayerIdHolder>() : null;
     int vicPid = holder != null ? holder.GetPlayerId() : 0;
     if (vicPid > 0 && vicPid != pid) {
      Fix flusterDur;
      if (!PerkRuntime.QuantumFlusterDur.TryGetValue(qid, out flusterDur) && PerkRuntime.Has(pid, "blink_silence")) {
       flusterDur = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "blink_silence"));
      }
      if (flusterDur > Fix.Zero) {
       Fix cur;
       PerkRuntime.FlusterTimers.TryGetValue(vicPid, out cur);
       PerkRuntime.FlusterTimers[vicPid] = Fix.Max(cur, flusterDur);
      }
      Fix drowsyDur;
      if (!PerkRuntime.QuantumDrowsyDur.TryGetValue(qid, out drowsyDur) && PerkRuntime.Has(pid, "blink_root")) {
       drowsyDur = PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "blink_root"));
      }
      if (drowsyDur > Fix.Zero) {
       Fix cur;
       PerkRuntime.DrowsyTimers.TryGetValue(vicPid, out cur);
       PerkRuntime.DrowsyTimers[vicPid] = Fix.Max(cur, drowsyDur);
      }
     }
     PerkRuntime.QuantumFlusterDur.Remove(qid);
     PerkRuntime.QuantumDrowsyDur.Remove(qid);
     PerkRuntime.QuantumOwnerById.Remove(qid);
    }
   }
  }

  static ImpersonationState EnsureSwapState(int playerId, Player player) {
   ImpersonationState state;
   if (!PerkRuntime.ActiveImpersonations.TryGetValue(playerId, out state)) {
    state = new ImpersonationState {
     ImpersonatorId = playerId,
     OriginalMaterial = player.Color,
     OriginalAbilityPrefabs = new List<GameObject>(player.Abilities),
     OriginalAbilityIcons = new List<Sprite>(player.AbilityIcons),
     OriginalWeaponNames = Plugin.Match != null && Plugin.Match.Builds.ContainsKey(playerId)
      ? new List<string>(Plugin.Match.Builds[playerId].Weapons)
      : new List<string>()
    };
    PerkRuntime.ActiveImpersonations[playerId] = state;
   }
   return state;
  }

  static void ApplyBuildToPlayer(int playerId, Player player, int sourceBuildId, List<string> weapons, GameObject keepAliveAbilityGo) {
   if (player == null) return;
   if (weapons != null) {
    player.Abilities = new List<GameObject>();
    player.AbilityIcons = new List<Sprite>();
    for (int w = 0; w < weapons.Count && w < 3; w++) {
     NamedSprite ns;
     if (Plugin.Native.TryGetValue(weapons[w], out ns) && ns.associatedGameObject != null) {
      player.Abilities.Add(ns.associatedGameObject);
      player.AbilityIcons.Add(ns.sprite);
     }
    }
   }
   var allSlimes = Resources.FindObjectsOfTypeAll<SlimeController>();
   var processed = new HashSet<int>();
   for (int i = 0; i < allSlimes.Length; i++) {
    var sc = allSlimes[i];
    if (sc == null || sc.IsDestroyed || !sc.gameObject.scene.IsValid() || sc.playerNumber != playerId) continue;
    if (!processed.Add(sc.GetInstanceID())) continue;
    ApplyImpersonatedLoadoutToSlime(sc, playerId, null, weapons, keepAliveAbilityGo);
   }
   if (keepAliveAbilityGo != null) {
    var ab = keepAliveAbilityGo.GetComponent<Ability>();
    var activeSlime = ab != null ? ab.GetSlimeController() : null;
    if (activeSlime != null && !activeSlime.IsDestroyed && activeSlime.playerNumber == playerId && processed.Add(activeSlime.GetInstanceID())) {
     ApplyImpersonatedLoadoutToSlime(activeSlime, playerId, null, weapons, keepAliveAbilityGo);
    }
   }
  }

  public static void StartBuildSwap(int shooterId, int victimId, Fix duration, GameObject shooterActiveGo, GameObject victimHitGo) {
   try {
    var ph = PlayerHandler.Get();
    var shooter = ph != null ? ph.GetPlayer(shooterId) : null;
    var victim = ph != null ? ph.GetPlayer(victimId) : null;
    if (shooter == null || victim == null) return;

    // Capture current effective builds BEFORE swapping so chained swaps work cleanly!
    int effShooterBuildId = PerkRuntime.EffectiveOwnerId(shooterId);
    int effVictimBuildId = PerkRuntime.EffectiveOwnerId(victimId);
    var curShooterBuild = PerkRuntime.EffectiveBuild(shooterId);
    var curVictimBuild = PerkRuntime.EffectiveBuild(victimId);
    List<string> weaponsForShooter = curVictimBuild != null ? new List<string>(curVictimBuild.Weapons) : new List<string>();
    List<string> weaponsForVictim = curShooterBuild != null ? new List<string>(curShooterBuild.Weapons) : new List<string>();

    var shooterState = EnsureSwapState(shooterId, shooter);
    var victimState = EnsureSwapState(victimId, victim);
    shooterState.TargetBuildId = effVictimBuildId;
    shooterState.TimeRemaining = duration;
    victimState.TargetBuildId = effShooterBuildId;
    victimState.TimeRemaining = duration;

    ApplyBuildToPlayer(shooterId, shooter, effVictimBuildId, weaponsForShooter, shooterActiveGo);
    GameObject victimKeepAlive = (victimHitGo != null && victimHitGo.GetComponent<AbilityMonoBehaviour>() != null) ? victimHitGo : null;
    ApplyBuildToPlayer(victimId, victim, effShooterBuildId, weaponsForVictim, victimKeepAlive);
   } catch (Exception e) { Plugin.Diagnostic("StartBuildSwap error: " + e.Message); }
  }

  public static void ApplyImpersonationVisualToClone(SlimeController clone, int pid) {
   ImpersonationState state;
   if (!PerkRuntime.ActiveImpersonations.TryGetValue(pid, out state)) return;
   var targetBuild = Plugin.Match != null && Plugin.Match.Builds.ContainsKey(state.TargetBuildId) ? Plugin.Match.Builds[state.TargetBuildId] : null;
   ApplyImpersonatedLoadoutToSlime(clone, pid, null, targetBuild != null ? targetBuild.Weapons : null, null);
  }

  static void ApplyImpersonatedLoadoutToSlime(SlimeController sc, int pid, Material mat, List<string> weaponNames, GameObject keepAliveAbilityGo) {
   if (sc == null || sc.IsDestroyed) return;
   var sr = sc.GetPlayerSprite();
   if (sr != null && mat != null) sr.material = mat;
   if (weaponNames == null) return;
   // Rebuild active abilities cleanly WITHOUT destroying an ability GameObject currently mid-execution!
   if (sc.abilities != null) {
    for (int i = 0; i < sc.abilities.Count; i++) {
     var oldAb = sc.abilities[i];
     if (oldAb != null && !oldAb.IsDestroyed && oldAb.gameObject != keepAliveAbilityGo && !oldAb.gameObject.activeInHierarchy) {
      Updater.DestroyFix(oldAb.gameObject);
     }
    }
    sc.abilities.Clear();
   }
   if (sc.AbilityReadyIndicators != null) {
    for (int i = 0; i < sc.AbilityReadyIndicators.Length; i++) {
     if (sc.AbilityReadyIndicators[i] != null) sc.AbilityReadyIndicators[i].gameObject.SetActive(false);
    }
   }
   for (int i = 0; i < weaponNames.Count && i < 3; i++) {
    NamedSprite ns;
    if (!Plugin.Native.TryGetValue(weaponNames[i], out ns) || ns.associatedGameObject == null) continue;
    var go = FixTransform.InstantiateFixed(ns.associatedGameObject, Vec2.zero);
    go.SetActive(false);
    var amb = go.GetComponent<AbilityMonoBehaviour>();
    if (amb == null) continue;
    sc.abilities.Add(amb);
    if (sc.AbilityReadyIndicators != null && i < sc.AbilityReadyIndicators.Length && sc.AbilityReadyIndicators[i] != null) {
     sc.AbilityReadyIndicators[i].SetSprite(ns.sprite);
     sc.AbilityReadyIndicators[i].SetCooldownProgress(1f);
     sc.AbilityReadyIndicators[i].gameObject.SetActive(sc.gameObject.activeInHierarchy);
    }
    PerkRuntime.RegisterAbilityBinding(go, pid, weaponNames[i]);
    GeneralPerks.ApplyStaticAbilityPerks(go, pid, weaponNames[i]);
   }
   var timers = PerkRuntime.SlimeTimersField != null ? PerkRuntime.SlimeTimersField.GetValue(sc) as Fix[] : null;
   if (timers != null) for (int i = 0; i < timers.Length; i++) timers[i] = (Fix)100000L;
  }

  public static void RevertImpersonation(int shooterId) {
   ImpersonationState state;
   if (!PerkRuntime.ActiveImpersonations.TryGetValue(shooterId, out state)) return;
   PerkRuntime.ActiveImpersonations.Remove(shooterId);
   try {
    var p = PlayerHandler.Get() != null ? PlayerHandler.Get().GetPlayer(shooterId) : null;
    if (p != null) {
     if (state.OriginalMaterial != null) p.Color = state.OriginalMaterial;
     if (state.OriginalAbilityPrefabs != null) p.Abilities = new List<GameObject>(state.OriginalAbilityPrefabs);
     if (state.OriginalAbilityIcons != null) p.AbilityIcons = new List<Sprite>(state.OriginalAbilityIcons);
    }
    var slimes = Resources.FindObjectsOfTypeAll<SlimeController>();
    for (int i = 0; i < slimes.Length; i++) {
     var sc = slimes[i];
     if (sc == null || sc.IsDestroyed || !sc.gameObject.scene.IsValid() || sc.playerNumber != shooterId) continue;
     ApplyImpersonatedLoadoutToSlime(sc, shooterId, state.OriginalMaterial, state.OriginalWeaponNames, null);
    }
   } catch (Exception e) { Plugin.Diagnostic("RevertImpersonation error: " + e.Message); }
  }

  // ==================== GROWTH RAY & SHRINK RAY ====================
  public static bool ScaleShootPrefix(ShootScaleChange __instance, Vec2 __0, Vec2 __1, ref bool __2, int __3, bool __4) {
   if (!Plugin.Active || insideModRay || __instance == null) return true;
   int pid = __3;
   bool isGrow = __instance.blackHoleGrowthInverse01 > Fix.Zero;
   string wep = isGrow ? "Growth Ray" : "Shrink Ray";
   MaybeHideRayParticle(ScaleRayPartF != null ? ScaleRayPartF.GetValue(__instance) as ParticleSystem : null, pid);

   // Black Hole Void Echo Unique
   if (!__4 && !PerkRuntime.SuppressBlackHoleEcho && PerkRuntime.Has(pid, "bh_echo")) {
    WeaponPerks_ArenaAndSpells.EchoRayFromBlackHoles(pid, __1, delegate(Vec2 bhOrigin, Vec2 bhDir) {
     bool hf = false;
     __instance.Shoot(bhOrigin, bhDir, ref hf, pid, false);
    });
   }
   // Teleport Portal Echo Unique
   if (!__4 && !PerkRuntime.SuppressTeleportEcho && PerkRuntime.Has(pid, "tp_echo")) {
    WeaponPerks_Mobility.EchoRayFromTeleports(pid, __1, delegate(Vec2 tpOrigin, Vec2 tpDir) {
     bool hf = false;
     __instance.Shoot(tpOrigin, tpDir, ref hf, pid, false);
    });
   }

   int surfBounces = (int)Math.Round(PerkRuntime.Val(pid, isGrow ? "grow_surface_bounce" : "shrink_surface_bounce"));
   int edgeBounces = PerkRuntime.Has(pid, isGrow ? "grow_edge_bounce" : "shrink_edge_bounce") ? (int)Math.Round(PerkRuntime.Val(pid, isGrow ? "grow_edge_bounce" : "shrink_edge_bounce")) : 0;
   bool autoAim = PerkRuntime.Has(pid, isGrow ? "grow_autoaim" : "shrink_autoaim");
   double widthBonus = PerkRuntime.Val(pid, isGrow ? "grow_width" : "shrink_width");

   if (surfBounces <= 0 && edgeBounces <= 0 && !autoAim && widthBonus <= 0) {
    currentRayShooterId = pid;
    currentRayWeapon = wep;
    return true;
   }

   insideModRay = true;
   currentRayShooterId = pid;
   currentRayWeapon = wep;
   try {
    RunMultiBounceScale(__instance, __0, Vec2.NormalizedSafe(__1), ref __2, pid, surfBounces, edgeBounces, autoAim, widthBonus);
   } finally {
    insideModRay = false;
    currentRayShooterId = -1;
    currentRayWeapon = null;
   }
   return false;
  }

  static void RunMultiBounceScale(ShootScaleChange sc, Vec2 origin, Vec2 dir, ref bool hasFired, int pid, int surfBounces, int edgeBounces, bool autoAim, double widthPct) {
   Fix maxDist = ScaleMaxDistF != null ? (Fix)ScaleMaxDistF.GetValue(sc) : (Fix)100L;
   int waterLayer = LayerMask.NameToLayer("Water");
   int wallLayer = LayerMask.NameToLayer("wall");
   Fix extraRad = widthPct > 0 ? (Fix)0.4 * PerkRuntime.FixFromDouble(1.0 + widthPct / 100.0) : Fix.Zero;
   bool usedWater = false;
   int totalSteps = 1 + surfBounces + edgeBounces + 2;
   for (int step = 0; step < totalSteps; step++) {
    LayerMask mask = usedWater ? sc.collisionMaskNoWater : sc.collisionMask;
    RaycastInformation hit = extraRad > Fix.Zero
     ? DetPhysics.Get().RaycastToClosestTriple(origin, dir, maxDist, mask, extraRad)
     : DetPhysics.Get().RaycastToClosest(origin, dir, maxDist, mask);
    Fix edgeDist = Fix.Zero; Vec2 edgePos = Vec2.zero; Vec2 edgeNorm = Vec2.up; bool edgeWater = false;
    bool hasEdge = edgeBounces > 0 && IntersectScreenEdge(origin, dir, maxDist, out edgeDist, out edgePos, out edgeNorm, out edgeWater);

    if ((bool)hit && (!hasEdge || hit.nearDist <= edgeDist)) {
     if (hit.layer == waterLayer) {
      SpawnMultiRayVisual(sc.RaycastParticlePrefab, sc.RaycastParticleHitPrefab, (Vector2)origin, (Vector2)dir, (float)hit.nearDist, true, Vec2.up, pid);
      if (!usedWater || edgeBounces > 0) {
       if (usedWater) edgeBounces--;
       usedWater = true;
       origin = hit.nearPos + Vec2.up * (Fix)0.2;
       dir = ComputeReflectedDir(dir, origin, Vec2.up, pid, autoAim);
       continue;
      }
      break;
     }
     Vec2 normal = SurfaceNormal(hit, dir);
     SpawnMultiRayVisual(sc.RaycastParticlePrefab, sc.RaycastParticleHitPrefab, (Vector2)origin, (Vector2)dir, (float)hit.nearDist, true, normal, pid);
     sc.ApplyScaleChange(hit, origin, dir, ref hasFired, pid);
     if (hit.layer == wallLayer && surfBounces > 0) {
      surfBounces--;
      origin = hit.nearPos + normal * (Fix)0.35;
      dir = ComputeReflectedDir(dir, origin, normal, pid, autoAim);
      continue;
     }
     break;
    } else if (hasEdge && edgeBounces > 0) {
     SpawnMultiRayVisual(sc.RaycastParticlePrefab, sc.RaycastParticleHitPrefab, (Vector2)origin, (Vector2)dir, (float)edgeDist, true, edgeNorm, pid);
     edgeBounces--;
     origin = edgePos + edgeNorm * (Fix)0.35;
     dir = ComputeReflectedDir(dir, origin, edgeNorm, pid, autoAim);
     continue;
    } else {
     SpawnMultiRayVisual(sc.RaycastParticlePrefab, sc.RaycastParticleHitPrefab, (Vector2)origin, (Vector2)dir, (float)maxDist, false, Vec2.up, pid);
     break;
    }
   }
   hasFired = true;
  }

  // Virtual Stomach (Shrink), Shared Shrink (Shrink), Pop (Growth), & Centrifugal Force (Growth)!
  public static bool ScaleApplyPrefix(ShootScaleChange __instance, RaycastInformation __0, Vec2 __1, Vec2 __2, ref bool __3, int __4) {
   if (!Plugin.Active || __instance == null || __4 <= 0 || __0.pp.fixTrans == null) return true;
   bool isGrow = __instance.blackHoleGrowthInverse01 > Fix.Zero;

   // Centrifugal Force Unique (Growth Ray): hitting a platform knocks back everyone standing on it outwards!
   if (isGrow && PerkRuntime.Has(__4, "grow_knockback") && __0.layer == LayerMask.NameToLayer("wall")) {
    var srr = __0.pp.fixTrans.GetComponent<StickyRoundedRectangle>();
    if (srr != null && !srr.IsDestroyed) {
     var phys = UObj.FindObjectsOfType<PlayerPhysics>();
     for (int i = 0; i < phys.Length; i++) {
      var phy = phys[i];
      if (phy == null || phy.IsDestroyed || !phy.gameObject.activeInHierarchy) continue;
      if (!phy.IsGrounded() || phy.getAttachedGround() != srr) continue;
      var pb = PhyBodyF != null ? PhyBodyF.GetValue(phy) as PlayerBody : phy.GetPlayerBody();
      if (pb == null || pb.IsDestroyed) continue;
      Vec2 outDir = srr.currentNormal(pb.position);
      if (outDir == Vec2.zero) outDir = Vec2.NormalizedSafe(pb.position - __0.pp.fixTrans.position);
      if (outDir == Vec2.zero) outDir = Vec2.up;
      phy.UnGround(true, false);
      pb.externalVelocity += outDir * (Fix)34L;
     }
    }
    return true;
   }

   // Pop Unique (Growth Ray): hitting a player big enough to eat you kills them!
   if (isGrow && PerkRuntime.Has(__4, "grow_pop") && __0.layer == LayerMask.NameToLayer("Player")) {
    var vicGo = __0.pp.fixTrans.gameObject;
    var vicCol = vicGo != null ? vicGo.GetComponent<PlayerCollision>() : null;
    if (vicCol != null && !vicCol.IsDestroyed && !vicCol.IsInvulnerable) {
     int vicPid = vicCol.GetPlayerId();
     var ph = PlayerHandler.Get();
     var caster = ph != null ? ph.GetPlayer(__4) : null;
     if (vicPid > 0 && vicPid != __4 && caster != null) {
      Fix scaleDiffReq = (Fix)0.49;
      var allSlimes = Resources.FindObjectsOfTypeAll<SlimeController>();
      for (int i = 0; i < allSlimes.Length; i++) {
       var sc = allSlimes[i];
       if (sc == null || sc.IsDestroyed || !sc.gameObject.scene.IsValid() || sc.playerNumber != vicPid) continue;
       if (SlimeScaleDiffF != null) scaleDiffReq = (Fix)SlimeScaleDiffF.GetValue(sc);
       break;
      }
      Fix vicScale = __0.pp.fixTrans.Scale;
      if (vicScale - caster.Scale >= scaleDiffReq) {
       if (!insideModRay && ScaleSpawnRayM != null) {
        try { ScaleSpawnRayM.Invoke(__instance, new object[] { (Vector2)__1, (Vector2)__2, (float)__0.nearDist, true, false }); } catch { }
       }
       vicCol.killPlayer(__4, true, false, CauseOfDeath.Other);
       try { AudioManager.Get().Play("explosion"); } catch { }
       __3 = true;
       return false;
      }
     }
    }
   }

   // Shared Shrink Unique (Shrink Ray): shrinking a platform also shrinks all players standing on it!
   if (!isGrow && PerkRuntime.Has(__4, "shrink_shared") && __0.layer == LayerMask.NameToLayer("wall")) {
    var srr = __0.pp.fixTrans.GetComponent<StickyRoundedRectangle>();
    if (srr != null && !srr.IsDestroyed && __instance.ScaleChangerPrefab != null) {
     var ph = PlayerHandler.Get();
     var phys = UObj.FindObjectsOfType<PlayerPhysics>();
     int prevShooter = currentRayShooterId;
     currentRayShooterId = __4;
     try {
      for (int i = 0; i < phys.Length; i++) {
       var phy = phys[i];
       if (phy == null || phy.IsDestroyed || !phy.gameObject.activeInHierarchy) continue;
       if (!phy.IsGrounded() || phy.getAttachedGround() != srr) continue;
       var holder = phy.GetComponent<IPlayerIdHolder>();
       int targetPid = holder != null ? holder.GetPlayerId() : 0;
       var targetPlayer = targetPid > 0 && ph != null ? ph.GetPlayer(targetPid) : null;
       if (targetPlayer == null) continue;
       var changer = FixTransform.InstantiateFixed(__instance.ScaleChangerPrefab, Vec2.zero);
       if (changer != null) {
        changer.player = targetPlayer;
        changer.victim = phy.GetComponent<IPhysicsCollider>();
       }
      }
     } finally {
      currentRayShooterId = prevShooter;
     }
    }
    return true;
   }

   // Virtual Stomach Unique (Shrink Ray): if you can eat a player, shooting them with Shrink Ray immediately eats them!
   if (!isGrow && PerkRuntime.Has(__4, "shrink_eat") && __0.layer == LayerMask.NameToLayer("Player")) {
    var vicGo = __0.pp.fixTrans.gameObject;
    var vicCol = vicGo != null ? vicGo.GetComponent<PlayerCollision>() : null;
    if (vicCol == null || vicCol.IsDestroyed || vicCol.IsInvulnerable) return true;
    int vicPid = vicCol.GetPlayerId();
    if (vicPid <= 0 || vicPid == __4 || !PerkRuntime.AreEnemies(__4, vicPid)) return true;
    var ph = PlayerHandler.Get();
    var caster = ph != null ? ph.GetPlayer(__4) : null;
    if (caster == null) return true;

    Fix scaleDiffReq = (Fix)0.49;
    Fix scaleInc = (Fix)0.2;
    var allSlimes = Resources.FindObjectsOfTypeAll<SlimeController>();
    for (int i = 0; i < allSlimes.Length; i++) {
     var sc = allSlimes[i];
     if (sc == null || sc.IsDestroyed || !sc.gameObject.scene.IsValid() || sc.playerNumber != __4) continue;
     if (SlimeScaleDiffF != null) scaleDiffReq = (Fix)SlimeScaleDiffF.GetValue(sc);
     if (SlimeScaleIncF != null) scaleInc = (Fix)SlimeScaleIncF.GetValue(sc);
     break;
    }

    Fix vicScale = __0.pp.fixTrans.Scale;
    if (caster.Scale - vicScale >= scaleDiffReq) {
     if (!insideModRay && ScaleSpawnRayM != null) {
      try { ScaleSpawnRayM.Invoke(__instance, new object[] { (Vector2)__1, (Vector2)__2, (float)__0.nearDist, true, false }); } catch { }
     }
     vicCol.killPlayer(__4, false, false, CauseOfDeath.Eaten);
     caster.playersEatenCountThisRound++;
     if (scaleInc > Fix.Zero) caster.Scale = caster.Scale + scaleInc;
     AudioManager.Get().Play("bite");
     AudioManager.Get().Play("swallow");
     __3 = true;
     return false;
    }
   }
   return true;
  }

  // Super Growth / Super Shrink (+1/+2/+3 extra stages)
  public static void ScaleChangerInitPostfix(ScaleChanger __instance) {
   if (!Plugin.Active || __instance == null || currentRayShooterId <= 0) return;
   int pid = currentRayShooterId;
   bool isGrow = __instance.PlayerMultiplier > Fix.Zero || __instance.multiplier > Fix.Zero;
   int extra = (int)Math.Round(PerkRuntime.Val(pid, isGrow ? "grow_stage" : "shrink_stage"));
   if (extra > 0) {
    Fix factor = (Fix)(1 + extra);
    __instance.multiplier *= factor;
    __instance.PlayerMultiplier *= factor;
    __instance.smallNonPlayersMultiplier *= factor;
   }
  }

  // ==================== DUPLICATOR ====================
  public static bool DupeShootPrefix(ShootDuplicator __instance, Vec2 __0, Vec2 __1, ref bool __2, int __3, bool __4) {
   if (!Plugin.Active || insideModRay || __instance == null) return true;
   int pid = __3;
   ApplyStatic(__instance.gameObject, pid, "Duplicator");
   MaybeHideRayParticle(DupeRayPartF != null ? DupeRayPartF.GetValue(__instance) as ParticleSystem : null, pid);

   if (!__4 && !PerkRuntime.SuppressBlackHoleEcho && PerkRuntime.Has(pid, "bh_echo")) {
    WeaponPerks_ArenaAndSpells.EchoRayFromBlackHoles(pid, __1, delegate(Vec2 bhOrigin, Vec2 bhDir) {
     bool hf = false;
     __instance.Shoot(bhOrigin, bhDir, ref hf, pid, false);
    });
   }
   if (!__4 && !PerkRuntime.SuppressTeleportEcho && PerkRuntime.Has(pid, "tp_echo")) {
    WeaponPerks_Mobility.EchoRayFromTeleports(pid, __1, delegate(Vec2 tpOrigin, Vec2 tpDir) {
     bool hf = false;
     __instance.Shoot(tpOrigin, tpDir, ref hf, pid, false);
    });
   }

   int surfBounces = (int)Math.Round(PerkRuntime.Val(pid, "dupe_surface_bounce"));
   if (surfBounces <= 0) {
    currentRayShooterId = pid;
    currentRayWeapon = "Duplicator";
    return true;
   }

   insideModRay = true;
   currentRayShooterId = pid;
   currentRayWeapon = "Duplicator";
   try {
    Fix maxDist = DupeMaxDistF != null ? (Fix)DupeMaxDistF.GetValue(__instance) : (Fix)100L;
    int waterLayer = LayerMask.NameToLayer("Water");
    int wallLayer = LayerMask.NameToLayer("wall");
    Vec2 origin = __0;
    Vec2 dir = Vec2.NormalizedSafe(__1);
    bool usedWater = false;
    for (int step = 0; step <= surfBounces + 1; step++) {
     LayerMask mask = usedWater ? __instance.collisionMaskNoWater : __instance.collisionMask;
     var hit = DetPhysics.Get().RaycastToClosestTriple(origin, dir, maxDist, mask, __instance.tripleRaycastRadius);
     if ((bool)hit) {
      if (hit.layer == waterLayer && !usedWater) {
       SpawnMultiRayVisual(__instance.RaycastParticlePrefab, __instance.OnHitParticlePrefab, (Vector2)origin, (Vector2)dir, (float)hit.nearDist, true, Vec2.up, pid);
       usedWater = true;
       origin = hit.nearPos + Vec2.up * (Fix)0.2;
       dir = new Vec2(dir.x, -dir.y);
       continue;
      }
      Vec2 normal = SurfaceNormal(hit, dir);
      SpawnMultiRayVisual(__instance.RaycastParticlePrefab, __instance.OnHitParticlePrefab, (Vector2)origin, (Vector2)dir, (float)hit.nearDist, true, normal, pid);
      __instance.ApplyDuplicationEffect(hit, hit.pp.fixTrans.position, hit.nearPos, hit.pp.fixTrans.gameObject, dir, origin, hit.layer, pid, ref __2, false);
      if (hit.layer == wallLayer && surfBounces > 0) {
       surfBounces--;
       origin = hit.nearPos + normal * (Fix)0.35;
       dir = ComputeReflectedDir(dir, origin, normal, pid, false);
       continue;
      }
      break;
     } else {
      SpawnMultiRayVisual(__instance.RaycastParticlePrefab, __instance.OnHitParticlePrefab, (Vector2)origin, (Vector2)dir, (float)maxDist, false, Vec2.up, pid);
      break;
     }
    }
    __2 = true;
   } finally {
    insideModRay = false;
    currentRayShooterId = -1;
    currentRayWeapon = null;
   }
   return false;
  }

  static int activeDupeExtraProj;
  static int activeDupePlayerId;

  public static void DupeObjectPrefix() {
   PerkRuntime.DuplicationDepth++;
  }

  public static void DupeObjectPostfix(GameObject __result) {
   PerkRuntime.DuplicationDepth = Math.Max(0, PerkRuntime.DuplicationDepth - 1);
   if (!Plugin.Active || __result == null) return;
   int owner = activeDupeEffectOwner > 0 ? activeDupeEffectOwner : activeDupePlayerId;
   if (owner <= 0) return;
   var srr = __result.GetComponent<StickyRoundedRectangle>();
   if (srr != null && !srr.IsDestroyed) {
    PerkRuntime.DuplicatedPlatformOwnerByRR[srr.GetInstanceID()] = owner;
   }
  }

  public static void DupePlatformEffectInitPostfix(DuplicatePlatformEffect __instance) {
   if (!Plugin.Active || __instance == null || activeDupePlayerId <= 0) return;
   DupeEffectOwnerById[__instance.GetInstanceID()] = activeDupePlayerId;
  }

  public static void DupePlatformEffectUpdatePrefix(DuplicatePlatformEffect __instance) {
   if (!Plugin.Active || __instance == null) return;
   int owner;
   if (DupeEffectOwnerById.TryGetValue(__instance.GetInstanceID(), out owner)) {
    activeDupeEffectOwner = owner;
   }
  }

  public static void DupePlatformEffectUpdatePostfix() {
   activeDupeEffectOwner = -1;
  }

  public static bool DupeApplyPrefix(ShootDuplicator __instance, RaycastInformation __0, Vec2 __1, Vec2 __2, GameObject __3, Vec2 __4, Vec2 __5, int __6, int __7, ref bool __8, bool __9) {
   if (!Plugin.Active || __instance == null) return true;
   PerkRuntime.DuplicationDepth++;
   activeDupePlayerId = __7;
   activeDupeExtraProj = (int)Math.Round(PerkRuntime.Val(__7, "dupe_extra_proj"));

   // Armed Clones Unique: duplicated players keep ALL their weapons!
   if (__6 == LayerMask.NameToLayer("Player") && PerkRuntime.Has(__7, "dupe_keep_weapons") && __3 != null) {
    var sc = __3.GetComponent<SlimeController>();
    var amb = __3.GetComponent<AbilityMonoBehaviour>();
    if (amb != null && __3.GetComponent<BounceBall>() == null) sc = amb.GetSlimeController();
    if (sc != null && __3.GetComponent<BounceBall>() == null) {
     var col = sc.GetActivePlayerCollision() ?? sc.GetPlayerCollision();
     var victimPlayer = PlayerHandler.Get().GetPlayer(sc.playerNumber);
     if (col != null && victimPlayer != null) {
      var clone = col.SpawnClone(victimPlayer, sc, __1);
      if (clone != null) {
       // Keep isAbilitylessClone=true so Updater's subsequent Init() skips BeforeSpawnInit() after manual ReSpawn/Spawn!
       clone.isAbilitylessClone = true;
       clone.ReSpawn(__1);
       clone.Spawn();
       Vec2 norm = sc.CurrentNormal();
       Vec2 popDir = (__4 == norm) ? __4 : Vec2.Slerp(__4, norm, (Fix)0.3);
       clone.PopIntoAir(popDir);
       __8 = true;
       return false;
      }
     }
    }
   }

   // Mass Duplication Rare (+2/tier on item/smoke layer): temporarily boost nrOfClonesWhenDuplicated
   if (activeDupeExtraProj > 0 && (__6 == LayerMask.NameToLayer("item") || __6 == LayerMask.NameToLayer("Smoke")) && __3 != null) {
    var item = __3.GetComponent<Item>();
    if (item != null) item.nrOfClonesWhenDuplicated += activeDupeExtraProj;
   }
   return true;
  }

  public static void DupeApplyPostfix(ShootDuplicator __instance, RaycastInformation __0, Vec2 __1, Vec2 __2, GameObject __3, Vec2 __4, Vec2 __5, int __6, int __7, ref bool __8, bool __9) {
   if (!Plugin.Active) return;
   if (activeDupeExtraProj > 0 && (__6 == LayerMask.NameToLayer("item") || __6 == LayerMask.NameToLayer("Smoke")) && __3 != null) {
    var item = __3.GetComponent<Item>();
    if (item != null) item.nrOfClonesWhenDuplicated = Math.Max(1, item.nrOfClonesWhenDuplicated - activeDupeExtraProj);
   }
   // Extra copies for Projectile layer (vanilla hardcodes num = 4)
   if (activeDupeExtraProj > 0 && __6 == LayerMask.NameToLayer("Projectile") && __3 != null && !__9) {
    var comp = __3.GetComponent<BoplBody>();
    if (comp != null) {
     Fix offset = (Fix)7L * comp.Scale;
     Fix spd = Vec2.Magnitude(comp.velocity) + (Fix)10L;
     Vec2[] dirs = PerkRuntime.BuildFanDirections(__4, activeDupeExtraProj, 14.0);
     for (int i = 1; i < dirs.Length; i++) {
      Vec2 spawnPos = __1 + dirs[i] * offset;
      var dupGo = ShootDuplicator.DuplicateObject(spawnPos, __3);
      var dupBody = dupGo != null ? dupGo.GetComponent<BoplBody>() : null;
      if (dupBody != null) {
       dupBody.velocity = dirs[i] * spd;
       dupBody.Scale = comp.Scale;
       if (PerkRuntime.Has(__7, "dupe_homing")) {
        PerkRuntime.HomingObjects.Add(new HomingEntry { Body = dupBody, OwnerId = __7, TurnRate = (Fix)6L, MinSpeed = (Fix)12L });
       }
      }
     }
    }
   }
   activeDupeExtraProj = 0;
   PerkRuntime.DuplicationDepth = Math.Max(0, PerkRuntime.DuplicationDepth - 1);
  }

  // Generalized FanOut so >4 clones never stack on top of each other!
  public static bool DupeFanOutPrefix(int __0, Vec2 __1, Vec2 __2, Fix __3, Fix __4, int __5, ref Vec2 __result) {
   if (__0 <= 4) return true;
   int pair = (__5 / 2) + 1;
   Fix sign = (__5 % 2 == 0) ? Fix.One : -Fix.One;
   Fix ang = sign * __4 * (Fix)pair * (Fix)0.7;
   Vec2 dir = Vec2.ComplexMul(__1, new Vec2(ang));
   __result = __2 + dir * __3;
   return false;
  }

  // Guard onSpawnParticle[index] from IndexOutOfRangeException when index >= 10!
  public static void DupeBoplBodyPrefix(ref int __3) {
   if (__3 >= 10) __3 = __3 % 10;
  }

  // Seeking Copies Unique: tag every duplicated projectile to home toward nearest enemy!
  public static void DupeBoplBodyPostfix(BoplBody __result) {
   if (!Plugin.Active || __result == null || activeDupePlayerId <= 0) return;
   if (PerkRuntime.Has(activeDupePlayerId, "dupe_homing")) {
    PerkRuntime.HomingObjects.Add(new HomingEntry {
     Body = __result, OwnerId = activeDupePlayerId, TurnRate = (Fix)6L, MinSpeed = (Fix)12L
    });
   }
  }

  // Extra Duplicated Platform Rare (+1/tier): allow multiple duplicated platforms instead of deleting after 1!
  public static bool DupeDeleteCapPrefix(DetPhysics __instance, int __0, int __1) {
   if (!Plugin.Active || __instance == null) return true;
   // Find owner of this Duplicator hierarchy number if they have dupe_cap
   int maxCopies = 1;
   foreach (var kv in PerkRuntime.AbilityOwnerById) {
    int cap = (int)Math.Round(PerkRuntime.Val(kv.Value, "dupe_cap"));
    if (cap > 0 && 1 + cap > maxCopies) maxCopies = 1 + cap;
   }
   if (maxCopies <= 1) return true;
   var list = DetDupListF != null ? DetDupListF.GetValue(__instance) as System.Collections.IList : null;
   if (list == null) return true;
   int existingCount = 0;
   FieldInfo hField = null;
   for (int i = 0; i < list.Count; i++) {
    object entry = list[i];
    if (hField == null) hField = AccessTools.Field(entry.GetType(), "HierarchyNumberIfPermanent");
    if (hField != null && (int)hField.GetValue(entry) == __0) existingCount++;
   }
   // Only let vanilla delete once we are at/above maxCopies!
   return existingCount >= maxCopies;
  }

  // ==================== BEAM (12 PERKS) ====================
  public static void BeamEnterPostfix(Beam __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)BeamInfoF.GetValue(__instance);
   int pid = info.playerId;
   ApplyStatic(__instance.gameObject, pid, "Beam");
   int bid = __instance.GetInstanceID();
   PerkRuntime.BeamLockedAim.Remove(bid);
   PerkRuntime.BeamChargeAccum[bid] = Fix.Zero;
  }

  public static void BeamUpdatePrefix(Beam __instance, Fix __0) {
   if (!Plugin.Active || __instance == null || !__instance.gameObject.activeInHierarchy) return;
   var info = (PlayerInfo)BeamInfoF.GetValue(__instance);
   int pid = info.playerId;

   // Quick Charge Common (+25%/tier channeling speed): Beam charge is driven by SpriteAnimator("enter"/"enterUp"/"enterAir")!
   // Advance animator & orbEffect extra deterministic frames while BeamState == enter (0).
   Fix chMul = PerkRuntime.IncreaseFix(pid, "beam_channel");
   if (chMul > Fix.One && BeamStateF != null && BeamAnimatorF != null && !GameTime.IsTimeStoppedFor(pid)) {
    int st = Convert.ToInt32(BeamStateF.GetValue(__instance));
    if (st == 0) {
     int bid = __instance.GetInstanceID();
     Fix acc;
     PerkRuntime.BeamChargeAccum.TryGetValue(bid, out acc);
     acc += (chMul - Fix.One);
     var anim = BeamAnimatorF.GetValue(__instance) as SpriteAnimator;
     var orb = BeamOrbEffectF != null ? BeamOrbEffectF.GetValue(__instance) as SpriteAnimator : null;
     int guard = 0;
     while (acc >= Fix.One && guard < 12) {
      acc -= Fix.One;
      guard++;
      if (anim != null) anim.UpdateAnimations();
      if (orb != null) orb.UpdateAnimations();
      if (Convert.ToInt32(BeamStateF.GetValue(__instance)) != 0) {
       acc = Fix.Zero;
       break;
      }
     }
     PerkRuntime.BeamChargeAccum[bid] = acc;
    }
   }

   // Hover Beam Rare: slowly move mid-air while channeling & shooting (20%/40%/60% walk speed)
   if (PerkRuntime.Has(pid, "beam_air_move")) {
    var player = BeamPlayerF.GetValue(__instance) as Player;
    var body = BeamBodyF.GetValue(__instance) as PlayerBody;
    var phy = BeamPhysicsF.GetValue(__instance) as PlayerPhysics;
    if (player != null && body != null && phy != null) {
     Vec2 inp = player.InputVector();
     if (Vec2.SqrMagnitude(inp) > (Fix)0.04) {
      if (phy.IsGrounded()) phy.UnGround(true, false);
      Fix spd = phy.Speed * PerkRuntime.FixFromDouble(PerkRuntime.Val(pid, "beam_air_move") / 100.0);
      Vec2 delta = Vec2.NormalizedSafe(inp) * spd * GameTime.FixedDeltaTime(pid, __0);
      body.position += delta;
      body.selfImposedVelocity = Vec2.zero;
     }
    }
   }
  }

  // Siege Beam Rare: lock aim after channeling starts!
  public static void BeamAimLockPrefix(Beam __instance) {
   if (!Plugin.Active || __instance == null) return;
   var info = (PlayerInfo)BeamInfoF.GetValue(__instance);
   int pid = info.playerId;
   if (!PerkRuntime.Has(pid, "beam_heavy_push")) return;
   int bid = __instance.GetInstanceID();
   Vec2 locked;
   if (!PerkRuntime.BeamLockedAim.TryGetValue(bid, out locked)) {
    locked = (Vec2)BeamStaffDirF.GetValue(__instance);
    PerkRuntime.BeamLockedAim[bid] = locked;
   } else {
    BeamStaffDirF.SetValue(__instance, locked);
   }
  }

  public static void DetAddBeamPrefix(DetPhysics __instance, ref DetPhysics.BeamBody __0) {
   if (!Plugin.Active || PerkRuntime.SuppressDiscoBeamRecursion || __0.ownerId <= 0) return;
   // Wide Beam Common (+25%/tier)
   Fix wMul = PerkRuntime.IncreaseFix(__0.ownerId, "beam_width");
   if (wMul != Fix.One) __0.scale = __0.scale * wMul;
  }

  // Refraction Shield Unique (Beam): you cannot die to your own Beam!
  public static bool BeamSelfSafePrefix(PlayerCollision __instance, int __0, CauseOfDeath __3) {
   if (!Plugin.Active || __instance == null) return true;
   if (__3 == CauseOfDeath.Beamed && __0 > 0 && __0 == __instance.GetPlayerId() && PerkRuntime.Has(__0, "beam_safe")) {
    return false;
   }
   return true;
  }

  public static void DetAddBeamPostfix(DetPhysics __instance, DetPhysics.BeamBody __0) {
   if (!Plugin.Active || PerkRuntime.SuppressDiscoBeamRecursion || emittingChildBeam || __0.ownerId <= 0) return;
   int pid = __0.ownerId;
   int terrainBounces = (int)Math.Round(PerkRuntime.Val(pid, "beam_terrain_bounce"));
   int edgeBounces = (int)Math.Round(PerkRuntime.Val(pid, "beam_edge_bounce"));
   bool edgeWrap = PerkRuntime.Has(pid, "beam_edge_wrap");
   bool bhEcho = !PerkRuntime.SuppressBlackHoleEcho && PerkRuntime.Has(pid, "bh_echo");
   bool tpEcho = !PerkRuntime.SuppressTeleportEcho && PerkRuntime.Has(pid, "tp_echo");

   if (terrainBounces <= 0 && edgeBounces <= 0 && !edgeWrap && !bhEcho && !tpEcho) return;

   emittingChildBeam = true;
   try {
    // Emit chained bounces & screen-edge wraps
    if (terrainBounces > 0 || edgeBounces > 0 || edgeWrap) {
     EmitChainedBeamSegments(__instance, __0, terrainBounces, edgeBounces, edgeWrap);
    }
    // Void Echo Unique (Black Hole): echo beam from each owned black hole!
    if (bhEcho) {
     var bhs = UObj.FindObjectsOfType<BlackHole>();
     for (int i = 0; i < bhs.Length; i++) {
      var bh = bhs[i];
      if (bh == null || bh.IsDestroyed || bh.OwnerId != pid || bh.dCircle == null) continue;
      DetPhysics.BeamBody copy = __0;
      copy.id = __0.id + 400 + i;
      copy.position = bh.dCircle.position + __0.direction * (bh.dCircle.radius + (Fix)1.2);
      __instance.AddBeamBody(copy);
     }
    }
    // Portal Echo Unique (Teleport): echo beam from each owned Teleport marker!
    if (tpEcho) {
     var inds = UObj.FindObjectsOfType<TeleportIndicator>();
     for (int i = 0; i < inds.Length; i++) {
      var ind = inds[i];
      if (ind == null || ind.IsDestroyed || !ind.gameObject.activeInHierarchy || ind.ownerId != pid) continue;
      var indFt = TpiFixTransF != null ? TpiFixTransF.GetValue(ind) as FixTransform : ind.GetComponent<FixTransform>();
      if (indFt == null) continue;
      DetPhysics.BeamBody copy = __0;
      copy.id = __0.id + 550 + i;
      copy.position = indFt.position + __0.direction * (Fix)0.8;
      __instance.AddBeamBody(copy);
     }
    }
   } finally {
    emittingChildBeam = false;
   }
  }

  static void EmitChainedBeamSegments(DetPhysics det, DetPhysics.BeamBody root, int terrainBounces, int edgeBounces, bool edgeWrap) {
   Vec2 origin = root.position;
   Vec2 dir = Vec2.NormalizedSafe(root.direction);
   int wrapsLeft = edgeWrap ? 4 : 0;
   int wallLayer = LayerMask.NameToLayer("wall");
   int childIdx = 1;

   for (int step = 0; step < 8; step++) {
    var hit = det.RaycastToClosest(origin, dir, det.maxBeamDistance, det.beamHitMask);
    Fix edgeDist = Fix.Zero; Vec2 edgePos = Vec2.zero; Vec2 edgeNorm = Vec2.up; bool edgeWater = false;
    bool hasEdge = (edgeBounces > 0 || wrapsLeft > 0) && IntersectScreenEdge(origin, dir, det.maxBeamDistance, out edgeDist, out edgePos, out edgeNorm, out edgeWater);

    if ((bool)hit && (!hasEdge || hit.nearDist <= edgeDist)) {
     if (hit.layer == wallLayer && terrainBounces > 0) {
      terrainBounces--;
      Vec2 normal = SurfaceNormal(hit, dir);
      origin = hit.nearPos + normal * (Fix)0.4;
      dir = ComputeReflectedDir(dir, origin, normal, root.ownerId, false);
      DetPhysics.BeamBody child = root;
      child.id = root.id + 1000 + childIdx++;
      child.position = origin;
      child.direction = dir;
      det.AddBeamBody(child);
      continue;
     }
     break;
    } else if (hasEdge && edgeBounces > 0) {
     edgeBounces--;
     origin = edgePos + edgeNorm * (Fix)0.4;
     dir = ComputeReflectedDir(dir, origin, edgeNorm, root.ownerId, false);
     DetPhysics.BeamBody child = root;
     child.id = root.id + 1000 + childIdx++;
     child.position = origin;
     child.direction = dir;
     det.AddBeamBody(child);
     continue;
    } else if (hasEdge && wrapsLeft > 0) {
     wrapsLeft--;
     Vec2 wrapped = edgePos;
     if (edgeNorm.x > Fix.Zero) wrapped.x = SceneBounds.Camera_XMax - (Fix)0.5;
     else if (edgeNorm.x < Fix.Zero) wrapped.x = SceneBounds.Camera_XMin + (Fix)0.5;
     else if (edgeNorm.y > Fix.Zero) wrapped.y = SceneBounds.Camera_YMax - (Fix)0.5;
     else if (edgeNorm.y < Fix.Zero) wrapped.y = SceneBounds.WaterHeight + (Fix)0.5;
     origin = wrapped;
     DetPhysics.BeamBody child = root;
     child.id = root.id + 1000 + childIdx++;
     child.position = origin;
     child.direction = dir;
     det.AddBeamBody(child);
     continue;
    } else {
     break;
    }
   }
  }

  // Beam terrain force modifiers: Siege Beam (+100%/tier), Tractor Beam (pull +50%), Tectonic Beam (permanent displace, -85% force)
  // Plus Ghost Arsenal (invis_proj) hiding beam visuals when caster is invisible!
  // Patched on renderBeams (BEFORE UpdateBeams resets beamsThisFrame = 0!) so beamsThisFrame + __0 is the live count!
  public static void DetRenderBeamsPostfix(DetPhysics __instance, int __0) {
   if (!Plugin.Active || __instance == null) return;
   int baseCount = DetBeamsThisFrameF != null ? (int)DetBeamsThisFrameF.GetValue(__instance) : 0;
   int count = baseCount + __0;
   if (count <= 0) return;
   var bodies = DetBeamBodiesF != null ? DetBeamBodiesF.GetValue(__instance) as DetPhysics.BeamBody[] : null;
   var hitRRs = DetBeamHitRRsF != null ? DetBeamHitRRsF.GetValue(__instance) as FixTransform[] : null;
   var pool = DetBeamPoolF != null ? DetBeamPoolF.GetValue(__instance) as BeamObject[] : null;
   var refl = DetBeamReflF != null ? DetBeamReflF.GetValue(__instance) as bool[] : null;
   var roles = DetBeamRolesF != null ? DetBeamRolesF.GetValue(__instance) as Array : null;
   if (bodies == null || hitRRs == null) return;

   int wallLayer = LayerMask.NameToLayer("wall");
   int nonLethalLayer = LayerMask.NameToLayer("NonLethalTerrain");
   int lethalLayer = LayerMask.NameToLayer("LethalTerrain");

   for (int i = 0; i < count && i < bodies.Length; i++) {
    int pid = bodies[i].ownerId;
    if (pid <= 0) continue;

    // Ghost Arsenal: hide beams shot while invisible
    if (pool != null && i < pool.Length && pool[i] != null && PerkRuntime.IsPlayerInvisible(pid) && PerkRuntime.Has(pid, "invis_proj")) {
     PerkRuntime.ApplyInvisibilityVisual(pool[i].gameObject, pid, true);
    }

    // Skip pre-reflection water segments & crossed child beams that didn't hit terrain
    if (refl != null && i < baseCount && refl[i]) continue;
    if (roles != null && i < roles.Length) {
     int rVal = Convert.ToInt32(roles.GetValue(i));
     // BeamRole: Single=0, Parent=1, Child=2, ParentAndChild=3, ChildWithEffect=4, MaybeChild=5
     if (rVal == 2 || rVal == 3 || rVal == 4 || rVal == 5) continue;
    }

    var hitFt = hitRRs[i];
    if (hitFt == null || hitFt.IsDestroyed) continue;
    int hitLayer = hitFt.gameObject.layer;
    if (hitLayer != wallLayer && hitLayer != nonLethalLayer && hitLayer != lethalLayer) continue;
    if (GameTime.IsTimeStoppedFor(pid)) continue;
    var col = hitFt.GetComponent<IPhysicsCollider>();
    if (col == null || col.IsDestroyed) continue;

    double heavyMul = PerkRuntime.IncreaseMul(pid, "beam_heavy_push");
    bool isPull = PerkRuntime.Has(pid, "beam_pull");
    bool isPerm = PerkRuntime.Has(pid, "beam_permanent");
    if (heavyMul == 1.0 && !isPull && !isPerm) continue;

    double desiredMul = heavyMul;
    if (isPull) desiredMul *= -1.5; // reverse direction + 50%
    if (isPerm) desiredMul *= 0.15; // -85% force
    // Vanilla renderBeams already applied: vec3 * beamPlatformPushForce * Min(scale, 40); apply exact delta!
    Fix scaleFactor = Fix.Min(bodies[i].scale, (Fix)40L);
    Fix deltaForce = __instance.beamPlatformPushForce * scaleFactor * PerkRuntime.FixFromDouble(desiredMul - 1.0);
    col.AddForce(bodies[i].direction * deltaForce);

    if (isPerm) {
     var av = hitFt.GetComponent<AnimateVelocity>();
     var gb = hitFt.GetComponent<BoplBody>();
     if (av != null && gb != null && !av.IsDestroyed) {
      av.ActAsFloatingPlatformForAFrame();
      bool prev = av.HomeIsMovable;
      av.HomeIsMovable = true;
      av.HomePosition = gb.position;
      av.HomeIsMovable = prev;
      int avId = av.GetInstanceID();
      PerkRuntime.TectonicSettleAvs[avId] = av;
      PerkRuntime.TectonicSettleTimers[avId] = (Fix)1.25;
     }
    }
   }
  }
 }
}
