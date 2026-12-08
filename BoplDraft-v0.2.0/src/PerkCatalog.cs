using System;
using System.Collections.Generic;
using System.Globalization;

namespace BoplDraft {
 public enum Rarity { Common = 0, Rare = 1, Unique = 2, Curse = 3 }
 public enum Kind { Weapon = 0, Perk = 1 }
 public enum CurseRewardKind {
  None = 0,
  ExtraPick = 1,
  ExtraOfferSlot = 2,
  DoubleLuck = 3,
  RerollPerRound = 4,
  GuaranteedRareNext = 5,
  GuaranteedChosenWeaponRareNext = 6,
  GuaranteedRandomOrGenRareNoWeapons = 7,
  GuaranteedWeaponRareNext = 8,
  ExtraOfferAndNoWeapons = 9,
  DoubleLuckAndReroll = 10,
  DarkPactOrOfferNoWeapons = 11,
  GuaranteedRareOnEat = 12
 }

 public sealed class WeaponDef {
  public string Id;
  public string Name;
  public bool Offensive;
  public WeaponDef(string id, string name, bool offensive) {
   Id = id;
   Name = name;
   Offensive = offensive;
  }
 }

 public sealed class PerkDef {
  public string Id;
  public string Name;
  public string Weapon; // null = General perk
  public Rarity DefaultRarity;
  public Rarity Rarity;
  public int DefaultMaxTier;
  public int MaxTier;
  public bool DefaultEnabled;
  public bool Enabled;
  public string ExclusiveGroup; // null or shared key for mutual exclusion
  public double[] DefaultValues;
  public double[] Values;
  public string Unit; // "%", "stage", "x", "s", "raw", etc. for display
  public string Description;
  public bool ClientOnly;
  public string RewardSummary;
  public CurseRewardKind CurseReward;
  public bool IsNegative { get { return Rarity == Rarity.Curse; } }

  public PerkDef(
   string id,
   string name,
   string weapon,
   Rarity rarity,
   string description,
   double v1,
   double v2,
   double v3,
   string unit,
   string exclusiveGroup) {
   Id = id;
   Name = name;
   Weapon = weapon;
   DefaultRarity = rarity;
   Rarity = rarity;
   DefaultMaxTier = rarity == Rarity.Common ? int.MaxValue : (rarity == Rarity.Rare ? 3 : 1);
   MaxTier = DefaultMaxTier;
   DefaultEnabled = true;
   Enabled = true;
   ExclusiveGroup = exclusiveGroup;
   DefaultValues = new double[] { v1, v2, v3 };
   Values = new double[] { v1, v2, v3 };
   Unit = unit ?? "";
   Description = description ?? "";
  }

  public void ResetToDefaults() {
   Rarity = DefaultRarity;
   MaxTier = DefaultMaxTier;
   Enabled = DefaultEnabled;
   Values[0] = DefaultValues[0];
   Values[1] = DefaultValues[1];
   Values[2] = DefaultValues[2];
  }

  public int EffectiveMaxTier() {
   if (Rarity == Rarity.Common) return MaxTier <= 0 ? int.MaxValue : MaxTier;
   if (Rarity == Rarity.Unique || Rarity == Rarity.Curse) return 1;
   return MaxTier <= 0 ? 3 : MaxTier;
  }

  public double Val(int index) {
   if (Values == null || index < 0 || index >= Values.Length) return 0.0;
   return Values[index];
  }

  // Value at a given 1-based tier level.
  // Common: additive (Val(0) * level).
  // Rare: if Val(1) or Val(2) is nonzero, uses tier table Values[min(level,3)-1]; else additive Val(0)*level.
  // Unique / Curse: Val(0).
  public double ValueAtLevel(int level) {
   if (level <= 0) return 0.0;
   if (Rarity == Rarity.Common) return Values[0] * level;
   if (Rarity == Rarity.Unique || Rarity == Rarity.Curse) return Values[0];
   if (Math.Abs(Values[1]) > 1e-9 || Math.Abs(Values[2]) > 1e-9) {
    int idx = level - 1;
    if (idx < 0) idx = 0;
    if (idx > 2) idx = 2;
    return Values[idx];
   }
   return Values[0] * level;
  }

  public string FormatTierSummary(int currentLevel) {
   int next = currentLevel + 1;
   if (Rarity == Rarity.Unique || Rarity == Rarity.Curse) {
    return Description;
   }
   if (Unit == "%") {
    double cur = ValueAtLevel(currentLevel);
    double nxt = ValueAtLevel(next);
    if (currentLevel <= 0) return Description + " (" + Signed(nxt) + "%)";
    return Description + " (" + Signed(cur) + "% -> " + Signed(nxt) + "%)";
   }
   if (Unit == "stage" || Unit == "count") {
    double cur = ValueAtLevel(currentLevel);
    double nxt = ValueAtLevel(next);
    string lbl = Unit == "stage" ? " stage" : "";
    if (currentLevel <= 0) return Description + " (" + Signed(nxt) + lbl + ")";
    return Description + " (" + Signed(cur) + " -> " + Signed(nxt) + lbl + ")";
   }
   if (Unit == "s") {
    double cur = ValueAtLevel(currentLevel);
    double nxt = ValueAtLevel(next);
    if (currentLevel <= 0) return Description + " (" + Fmt(nxt) + "s)";
    return Description + " (" + Fmt(cur) + "s -> " + Fmt(nxt) + "s)";
   }
   if (Unit == "deg/s") {
    double cur = ValueAtLevel(currentLevel);
    double nxt = ValueAtLevel(next);
    if (currentLevel <= 0) return Description + " (" + Fmt(nxt) + " deg/s)";
    return Description + " (" + Fmt(cur) + " -> " + Fmt(nxt) + " deg/s)";
   }
   if (currentLevel <= 0) return Description;
   return Description + " (Tier " + currentLevel + " -> " + next + ")";
  }

  public string FormatActiveSummary(int level) {
   if (level <= 0 || Rarity == Rarity.Unique || Rarity == Rarity.Curse) return Description;
   double cur = ValueAtLevel(level);
   if (Unit == "%") return Description + " (" + Signed(cur) + "%)";
   if (Unit == "stage") return Description + " (" + Signed(cur) + " stage" + (Math.Abs(cur) == 1.0 ? "" : "s") + ")";
   if (Unit == "count") return Description + " (" + Signed(cur) + ")";
   if (Unit == "s") return Description + " (" + Fmt(cur) + "s)";
   if (Unit == "deg/s") return Description + " (" + Fmt(cur) + " deg/s)";
   return Description;
  }

  static string Fmt(double v) {
   return Math.Abs(v - Math.Round(v)) < 1e-6
    ? ((long)Math.Round(v)).ToString(CultureInfo.InvariantCulture)
    : v.ToString("0.##", CultureInfo.InvariantCulture);
  }

  static string Signed(double v) {
   return (v > 0 ? "+" : "") + Fmt(v);
  }
 }

 public static class PerkMath {
  // Additive increase within same perk: e.g. +25% * level -> 1 + 0.25*level
  public static double IncreaseMul(double totalPercent) {
   return Math.Max(0.0, 1.0 + totalPercent / 100.0);
  }

  // Additive reduction within same perk: e.g. -20% * level -> max(minFloor, 1 - 0.20*level)
  public static double ReductionMul(double totalNegativeOrPositivePercent, double minFloor) {
   double delta = totalNegativeOrPositivePercent > 0 ? -totalNegativeOrPositivePercent : totalNegativeOrPositivePercent;
   return Math.Max(minFloor, 1.0 + delta / 100.0);
  }

  // Multiplicative combine across different perks
  public static double Combine(double a, double b) { return a * b; }
  public static double Combine(double a, double b, double c) { return a * b * c; }
  public static double Combine(double a, double b, double c, double d) { return a * b * c * d; }

  // Safe smooth turn-rate multiplier for "-X% turn radius per tier" (infinite Common tiers)
  public static double TurnRateMultiplier(double reductionPercent) {
   double r = Math.Abs(reductionPercent) / 100.0;
   // For small r: 1/(1-r) approximates; smoothly transitions without dividing by 0
   if (r < 0.75) return 1.0 / (1.0 - r);
   return 4.0 + (r - 0.75) * 8.0;
  }
 }

 public static class Catalog {
  public static readonly List<PerkDef> Perks = new List<PerkDef>();
  public static readonly Dictionary<string, PerkDef> ById = new Dictionary<string, PerkDef>(StringComparer.OrdinalIgnoreCase);

  static Catalog() {
   BuildCatalog();
  }

  static void Add(string id, string name, string weapon, Rarity rarity, string desc, double v1, double v2, double v3, string unit, string excl) {
   var p = new PerkDef(id, name, weapon, rarity, desc, v1, v2, v3, unit, excl);
   Perks.Add(p);
   ById[p.Id] = p;
  }

  static void C(string id, string name, string w, string desc, double step, string unit, string excl) {
   Add(id, name, w, Rarity.Common, desc, step, 0, 0, unit, excl);
  }
  static void C(string id, string name, string w, string desc, double step, string unit) {
   Add(id, name, w, Rarity.Common, desc, step, 0, 0, unit, null);
  }
  static void R(string id, string name, string w, string desc, double v1, double v2, double v3, string unit, string excl) {
   Add(id, name, w, Rarity.Rare, desc, v1, v2, v3, unit, excl);
  }
  static void R(string id, string name, string w, string desc, double v1, double v2, double v3, string unit) {
   Add(id, name, w, Rarity.Rare, desc, v1, v2, v3, unit, null);
  }
  static void U(string id, string name, string w, string desc, double v1, double v2, string unit, string excl) {
   Add(id, name, w, Rarity.Unique, desc, v1, v2, 0, unit, excl);
  }
  static void U(string id, string name, string w, string desc, double v1, string unit, string excl) {
   Add(id, name, w, Rarity.Unique, desc, v1, 0, 0, unit, excl);
  }
  static void U(string id, string name, string w, string desc) {
   Add(id, name, w, Rarity.Unique, desc, 1, 0, 0, "", null);
  }
  static void Neg(string id, string name, string desc, string rewardSummary, CurseRewardKind rewardKind, bool clientOnly, double v1, string unit) {
   var p = new PerkDef(id, name, null, Rarity.Curse, desc, v1, 0, 0, unit, null);
   p.ClientOnly = clientOnly;
   p.RewardSummary = rewardSummary ?? "";
   p.CurseReward = rewardKind;
   Perks.Add(p);
   ById[p.Id] = p;
  }

  static void BuildCatalog() {
   Perks.Clear();
   ById.Clear();

   // ==================== GENERAL PERKS (12) ====================
   C("gen_move_speed", "Swift Slime", null, "Movement speed", 15, "%");
   C("gen_jump_height", "Springy Slime", null, "Jump height", 15, "%");
   C("gen_low_gravity", "Moon Boots", null, "Lower gravity", -15, "%");
   R("gen_size_up", "Giant Start", null, "Starting size", 1, 2, 3, "stage", "gen_start_size");
   R("gen_size_down", "Tiny Start", null, "Starting size", -1, -2, -3, "stage", "gen_start_size");
   U("gen_first_use_cd", "Quick Draw", null, "On round start, weapons have -87% cooldown before first use", -87, "%", null);
   U("gen_double_jump", "Double Jump", null, "Allows jumping once more in mid-air");
   R("gen_start_clone", "Twin Partner", null, "Start with a clone with random weapons (inherits perks)", 1, 2, 3, "count");
   R("gen_less_slot", "Focused Loadout", null, "-1 weapon slot (right to left), -50% cooldowns per tier", -50, -100, -150, "%");
   R("gen_fast_anim", "Swift Hands", null, "Shorter ability animations (does not affect charging)", -25, -50, -100, "%");
   R("gen_dark_pact", "Dark Temptation", null, "Increases chance of a Devil's Bargain appearing each round", 20, 40, 60, "%");

   // ==================== 1. DASH (10) ====================
   C("dash_cd", "Dash Cooldown", "Dash", "Lower Dash cooldown", -20, "%");
   C("dash_length", "Long Dash", "Dash", "Increase Dash length", 20, "%");
   C("dash_exit_speed", "Afterburner", "Dash", "Increase Dash exit speed", 20, "%");
   R("dash_explosive_trail", "Blazing Trail", "Dash", "Leaves an exploding trail after a delay", 1.5, 1.0, 0.65, "s");
   U("dash_phase", "Phase Dash", "Dash", "Can dash straight through walls and objects", 1, "", "dash_mode");
   R("dash_low_grav", "Feather Dash", "Dash", "After dashing, lower gravity until landing", -30, -45, -60, "%");
   U("dash_double", "Double Dash", "Dash", "Can dash twice in quick succession", 1.5, "s", null);
   U("dash_invinc", "Ghost Dash", "Dash", "Invulnerable during Dash");
   U("dash_slash", "Afterimage Slash", "Dash", "Dashing near projectiles slices and destroys them");
   U("dash_infinite", "Mach Speed", "Dash", "Infinite dash length; goes until you hit an obstacle or die", 1, "", "dash_mode");

   // ==================== 2. GRENADE (11) ====================
   C("grenade_exp_size", "Blast Radius", "Grenade", "Grenade explosion size", 40, "%");
   C("grenade_cd", "Grenade Cooldown", "Grenade", "Lower Grenade cooldown", -20, "%");
   C("grenade_speed", "Fast Pitch", "Grenade", "Grenade throw speed", 25, "%");
   C("grenade_size", "Jumbo Grenade", "Grenade", "Grenade projectile size", 1, "stage");
   C("grenade_charge", "Quick Cook", "Grenade", "Faster grenade charging speed", 20, "%");
   R("grenade_bounce", "Super Bouncer", "Grenade", "Stronger bounce off walls", 40, 80, 120, "%");
   R("grenade_bounce_explode", "Cluster Bounce", "Grenade", "Explodes on wall bounce without despawning", 1, 2, 3, "count");
   U("grenade_cluster", "Chaos Shrapnel", "Grenade", "Explosions launch 3 random projectiles in random directions", 3, 8, "count", null);
   R("grenade_fuse", "Long Fuse", "Grenade", "Higher grenade fuse time", 100, 200, 300, "%");
   R("grenade_extra", "Extra Grenade", "Grenade", "Throw additional grenade(s)", 1, 2, 3, "count");
   R("grenade_knockback", "Shock Wave", "Grenade", "Increased grenade knockback force and radius", 100, 200, 300, "%");

   // ==================== 3. BOW (10) ====================
   C("bow_cd", "Bow Cooldown", "Bow", "Lower Bow cooldown", -20, "%");
   C("bow_size", "Heavy Arrows", "Bow", "Arrow projectile size", 1, "stage");
   C("bow_speed", "High Velocity", "Bow", "Arrow projectile speed", 25, "%");
   C("bow_charge", "Quick Nock", "Bow", "Faster bow charging speed", 20, "%");
   R("bow_homing", "Seeking Arrows", "Bow", "Arrows home toward nearest enemy", 1, 2, 3, "count");
   R("bow_extra", "Multi-Shot", "Bow", "Shoot additional arrow(s)", 1, 2, 3, "count");
   U("bow_stuck_lethal", "Lethal Thorns", "Bow", "Stuck arrows kill players and last 5 seconds", 5, "s", "bow_arrow_mode");
   R("bow_explosive", "Explosive Arrows", "Bow", "Arrows explode on impact (scales with arrow size)", 50, 75, 100, "%");
   U("bow_ricochet", "Ricochet Arrows", "Bow", "Arrows bounce off walls up to 3 times instead of sticking", 3, "count", "bow_arrow_mode");
   U("bow_no_gravity", "Non-Newtonian Solid", "Bow", "Arrows are not affected by gravity");

   // ==================== 4. ENGINE (9) ====================
   C("engine_cd", "Engine Cooldown", "Engine", "Lower Engine cooldown", -20, "%");
   C("engine_duration", "Extra Fuel", "Engine", "Engine burn duration", 20, "%");
   C("engine_force", "Overdrive", "Engine", "Engine push force", 25, "%");
   C("engine_deploy", "Rapid Mount", "Engine", "Faster Engine deploy time", 30, "%");
   U("engine_explode", "Meltdown", "Engine", "Engine causes an explosion when duration ends");
   R("engine_steer", "Steering Thruster", "Engine", "Active engines rotate to steer their platform toward cursor", 1, 2, 3, "count");
   U("engine_jetpack", "Detachable Jet", "Engine", "Pressing Engine mid-air attaches a mini engine to your back for half duration", 50, "%", null);
   R("engine_chain", "Chain Ignition", "Engine", "Engine platform hitting another platform transfers a burning Engine", 1, 2, 3, "count");
   U("engine_burst", "Hydrogen Fuel", "Engine", "Compresses total Engine force into a burst lasting 10% of duration", 10, "%", null);

   // ==================== 5. BLINK GUN (9) ====================
   C("blink_duration", "Longer Blink", "Blink Gun", "Disappear duration", 33, "%");
   C("blink_cd", "Blink Cooldown", "Blink Gun", "Lower Blink Gun cooldown", -20, "%");
   R("blink_surface_bounce", "Surface Ricochet", "Blink Gun", "Bounces off first surface(s), affecting hit surfaces too", 1, 2, 3, "count");
   U("blink_edge_bounce", "Screen Ricochet", "Blink Gun", "Bounces off screen edges and water up to 10 times", 10, "count", null);
   U("blink_autoaim", "Seeking Reflection", "Blink Gun", "Reflected rays aim toward nearest enemy even if obstructed");
   R("blink_permanent", "Void Vault", "Blink Gun", "Non-player objects stay vanished until cap is exceeded", 3, 4, 5, "count");
   U("blink_impersonate", "Identity Theft", "Blink Gun", "Hitting a player blinks them & swaps weapons/perks for 10s", 10, "s", null);
   R("blink_silence", "Fluster", "Blink Gun", "Hit players cannot use abilities after reappearing", 3, 5, 7, "s");
   R("blink_root", "Drowsy", "Blink Gun", "Hit players cannot move after reappearing", 2, 3, 4, "s");

   // ==================== 6. GUST (7) ====================
   C("gust_cd", "Gust Cooldown", "Gust", "Lower Gust cooldown", -20, "%");
   C("gust_force", "Gale Force", "Gust", "Gust force strength", 20, "%");
   C("gust_range", "Wide Gust", "Gust", "Gust range", 20, "%");
   R("gust_smoke", "Dust Storm", "Gust", "Leaves smoke clouds after the wind", 3, 5, 7, "count");
   U("gust_aim_dir", "Directed Gale", "Gust", "Pushes all objects (except caster) in your aiming direction");
   U("gust_pull", "Vacuum Gust", "Gust", "Pulls objects toward you (or opposite aim with Directed Gale)");
   U("gust_permanent", "Lasting Dislocation", "Gust", "Pushed terrain no longer returns to its previous position");

   // ==================== 7. GROWTH RAY (7) ====================
   C("grow_cd", "Growth Cooldown", "Growth Ray", "Lower Growth Ray cooldown", -20, "%");
   R("grow_stage", "Super Growth", "Growth Ray", "Grows targets by additional stage(s)", 1, 2, 3, "stage");
   R("grow_surface_bounce", "Surface Ricochet", "Growth Ray", "Bounces off first surface(s), growing hit surfaces too", 1, 2, 3, "count");
   U("grow_edge_bounce", "Screen Ricochet", "Growth Ray", "Bounces off screen edges and water up to 10 times", 10, "count", null);
   U("grow_autoaim", "Seeking Reflection", "Growth Ray", "Reflected rays aim toward nearest enemy even if obstructed");
   C("grow_width", "Wide Ray", "Growth Ray", "Wider raycast hitbox", 25, "%");
   U("grow_knockback", "Centrifugal Force", "Growth Ray", "Hitting a platform knocks back everyone standing on it outwards");

   // ==================== 8. ROCK (9) ====================
   C("rock_cd", "Rock Cooldown", "Rock", "Lower Rock cooldown", -20, "%");
   C("rock_shorter", "Quick Rock", "Rock", "Shorter Rock duration", -25, "%", "rock_dur");
   C("rock_longer", "Enduring Rock", "Rock", "Longer Rock duration", 25, "%", "rock_dur");
   R("rock_bounce", "Pinball Rock", "Rock", "Stronger bounce strength", 40, 80, 120, "%");
   C("rock_size", "Boulder Size", "Rock", "Rock size", 1, "stage");
   U("rock_wrap", "Portal Boulder", "Rock", "Falling out of map as Rock wraps to the opposite side");
   U("rock_perm_grow", "Growing Stone", "Rock", "Using Rock grows you +1 stage for the rest of the round", 1, "stage", null);
   U("rock_clone", "Twin Boulder", "Rock", "Using Rock creates a temporary Rock clone that disappears when it runs out");
   U("rock_panic", "Panic Button", "Rock", "Press Rock again to exit early, putting Rock on 2x cooldown", 2, "x", null);

   // ==================== 9. MISSILE (10) ====================
   C("missile_exp_size", "Warhead Size", "Missile", "Missile explosion size", 35, "%");
   C("missile_cd", "Missile Cooldown", "Missile", "Lower Missile cooldown", -20, "%");
   C("missile_speed", "Jet Thruster", "Missile", "Missile speed", 25, "%");
   C("missile_size", "Heavy Missile", "Missile", "Missile projectile size", 1, "stage");
   C("missile_turn", "Agile Fins", "Missile", "Sharper turns (-20% turn radius)", 20, "%");
   R("missile_split", "MIRV Split", "Missile", "Splits into multiple missiles when you stop controlling", 2, 3, 4, "count");
   U("missile_phase", "Ghost Missile", "Missile", "Passes through walls while controlled (intangible until exit)");
   U("missile_move", "Remote Pilot", "Missile", "Can move your character while steering the missile", 1, "", "missile_control");
   U("missile_kamikaze", "Kamikaze Speed", "Missile", "Hold Jump while controlling Missile to double its speed", 100, "%", "missile_control");
   U("missile_bluetooth", "Bluetooth", "Missile", "Hold Missile again to regain control of active missiles (multi-missile capable)");

   // ==================== 10. SPIKE (10) ====================
   C("spike_cd", "Spike Cooldown", "Spike", "Lower Spike cooldown", -20, "%");
   C("spike_size", "Giant Spike", "Spike", "Spike size", 1, "stage");
   R("spike_cap", "Spike Garden", "Spike", "Additional Spike allowed on screen", 1, 2, 3, "count");
   R("spike_chain", "Chain Spikes", "Spike", "Touching another rock spawns a bonus Spike on it", 1, 2, 3, "count");
   U("spike_orbit", "Orbiting Spike", "Spike", "5s after spawning, Spike moves clockwise around its platform", 5, "s", null);
   R("spike_volley", "Spike Volley", "Spike", "Spawns smaller flanking spikes beside placed Spike", 1, 2, 3, "count");
   U("spike_boomerang", "Boomerang Spike", "Spike", "When its platform dies/falls OOB, launches at nearest enemy");
   U("spike_hidden", "Hidden Trap", "Spike", "Retracts after 2s and snaps out rapidly when an enemy nears", 2, "s", null);
   U("spike_omni", "Omnidirectional Coverage", "Spike", "Aim through your standing platform to place a Spike toward your cursor");
   U("spike_safe", "Home Spikes", "Spike", "You can walk on your own spikes (tinted your color)");

   // ==================== 11. TIME STOP (8) ====================
   C("time_cd", "Time Cooldown", "Time Stop", "Lower Time Stop cooldown", -20, "%");
   C("time_channel", "Fast Channel", "Time Stop", "Time Stop channeling speed", 50, "%");
   C("time_duration", "Frozen Epoch", "Time Stop", "Time freeze duration", 30, "%");
   R("time_move", "Chrono Drift", "Time Stop", "Move toward cursor while channeling", 20, 40, 60, "%");
   U("time_deflect", "Chrono Parry", "Time Stop", "Deflect up to 1 projectile per usage while channeling");
   U("time_gravity_freeze", "Gravity Freeze", "Time Stop", "Zero gravity & free 360-degree flight during Time Stop");
   R("time_keep_charge", "Stop Motion", "Time Stop", "Stopping channel only reduces timer instead of resetting to 0", 5.0, 3.5, 2.0, "s");

   // ==================== 12. SMOKE (7) ====================
   C("smoke_cd", "Smoke Cooldown", "Smoke", "Lower Smoke cooldown", -20, "%");
   C("smoke_speed", "Fast Toss", "Smoke", "Smoke projectile speed", 25, "%");
   C("smoke_size", "Dense Cloud", "Smoke", "Smoke projectile & cloud size", 1, "stage");
   R("smoke_toxic", "Toxic Smog", "Smoke", "Kills anyone staying inside smoke continuously", 5.0, 3.5, 2.0, "s");
   R("smoke_extra", "Extra Smoke", "Smoke", "Throw additional smoke grenade(s)", 1, 2, 3, "count");
   U("smoke_line", "Smoke Wall", "Smoke", "Creates smoke clouds in a line toward nearest enemy");
   U("smoke_chain", "Remote Detonation", "Smoke", "Igniting one smoke cloud sends an expanding wave igniting all clouds on the stage");

   // ==================== 13. PLATFORM (8) ====================
   C("plat_cd", "Platform Cooldown", "Platform", "Lower Platform cooldown", -20, "%");
   C("plat_resize_speed", "Quick Builder", "Platform", "Platform expand/contract speed", 25, "%");
   C("plat_duration", "Enduring Architect", "Platform", "Longer time spent in Platform form", 40, "%");
   C("plat_home_buff", "Home Turf", "Platform", "Move speed & jump height on your own platforms", 40, "%");
   R("plat_cap", "Extra Platform", "Platform", "Additional Platform allowed on screen", 1, 2, 3, "count");
   C("plat_max_size", "Mega Platform", "Platform", "Maximum Platform size limit", 25, "%");
   U("plat_explode", "Explosive Demolition", "Platform", "Your platforms explode whenever deleted or destroyed");
   U("plat_lethal_form", "Hot Blob", "Platform", "Your platform kills enemies on contact while you are forming it");

   // ==================== 14. REVIVAL (9) ====================
   C("revive_cd", "Revival Cooldown", "Revival", "Lower Revival cooldown", -20, "%");
   C("revive_speed", "Swift Return", "Revival", "Faster revive time", 30, "%");
   R("revive_first_cd", "Early Insurance", "Revival", "Lower cooldown before first Revival use", -60, -80, -100, "%");
   R("revive_bonus_perk", "Second Wind", "Revival", "After reviving, all weapons gain random Rare/Unique perk(s) this round", 1, 2, 3, "count");
   R("revive_cap", "Multi-Anchor", "Revival", "Additional Revival marker on screen (all revive at once)", 1, 2, 3, "count");
   U("revive_invis", "Ghost Revival", "Revival", "Revive invisible for 5 seconds", 5, "s", null);
   U("revive_duplicate", "Twin Revival", "Revival", "Duplicate with all weapons when respawning");
   U("revive_martyr", "Martyr Bomb", "Revival", "Dying with an active Revival marker triggers a large explosion");
   R("revive_grace", "Grace Period", "Revival", "Die within 0.5s of placing Revival to revive invulnerable (min 1s CD)", 2, 4, 6, "s");

   // ==================== 15. ROLL (6) ====================
   C("roll_cd", "Roll Cooldown", "Roll", "Lower Roll cooldown", -20, "%");
   C("roll_channel", "Fast Windup", "Roll", "Roll channeling speed", 25, "%");
   U("roll_hop", "Momentum Transfer", "Roll", "Jump from Roll & land on another platform in time to keep rolling");
   U("roll_invinc", "Unstoppable Roll", "Roll", "Invincible while rolling");
   U("roll_edge_bounce", "Collision Detection", "Roll", "Reverse rolling direction when hitting a stage kill edge instead of dying");
   U("roll_clone", "Sonic Shadow", "Roll", "Creates a temporary killable clone that rolls in the opposite direction");

   // ==================== 16. SHRINK RAY (8) ====================
   C("shrink_cd", "Shrink Cooldown", "Shrink Ray", "Lower Shrink Ray cooldown", -20, "%");
   R("shrink_stage", "Super Shrink", "Shrink Ray", "Shrinks targets by additional stage(s)", 1, 2, 3, "stage");
   R("shrink_surface_bounce", "Surface Ricochet", "Shrink Ray", "Bounces off first surface(s), shrinking hit surfaces too", 1, 2, 3, "count");
   U("shrink_edge_bounce", "Screen Ricochet", "Shrink Ray", "Bounces off screen edges and water up to 10 times", 10, "count", null);
   U("shrink_autoaim", "Seeking Reflection", "Shrink Ray", "Reflected rays aim toward nearest enemy even if obstructed");
   C("shrink_width", "Wide Ray", "Shrink Ray", "Wider raycast hitbox", 25, "%");
   U("shrink_eat", "Virtual Stomach", "Shrink Ray", "Shooting a player small enough to eat immediately eats them");
   R("shrink_mega", "Megalophobia", "Shrink Ray", "Nearby smaller players slow linearly toward you (+20% radius/tier)", 80, 90, 100, "%");

   // ==================== 17. BLACK HOLE (8) ====================
   C("bh_force", "Singularity Pull", "Black Hole", "Pull (or White Hole push) force", 20, "%");
   U("bh_white_hole", "White Hole", "Black Hole", "Replaces Black Hole with White Hole (+500% push force)", 500, "%", null);
   R("bh_uses", "Extra Singularity", "Black Hole", "Additional Black Hole use(s) per life", 1, 2, 3, "count");
   U("bh_wander", "Wandering Void", "Black Hole", "Black Hole moves around the map randomly");
   U("bh_echo", "Void Echo", "Black Hole", "Ranged weapons also shoot from your Black Hole");
   U("bh_grow", "Expanding Horizon", "Black Hole", "Black Hole slowly grows bigger over time");
   U("bh_eject", "Hawking Burst", "Black Hole", "Eaten projectiles eject in 8 directions at a random angle", 8, "count", null);
   R("bh_disco", "Disco Ball", "Black Hole", "Shoots a clockwise rotating Beam (starts rotating at 2s, eases 3s)", 45, 90, 180, "deg/s");

   // ==================== 18. INVISIBILITY (7) ====================
   C("invis_cd", "Cloak Cooldown", "Invisibility", "Lower Invisibility cooldown", -20, "%");
   R("invis_speed", "Phantom Sprint", "Invisibility", "Movement speed while invisible", 40, 80, 120, "%");
   U("invis_no_trail", "Clean Escape", "Invisibility", "No longer leave goop trail while invisible");
   U("invis_proj", "Ghost Arsenal", "Invisibility", "Projectiles & rays shot while invisible are invisible");
   U("invis_invinc", "Ethereal Form", "Invisibility", "Invincible while invisible (CD reduction capped at -80%)", -80, "%", null);
   C("invis_duration", "Lingering Cloak", "Invisibility", "Invisibility duration", 25, "%");
   U("invis_decoy", "Decoy Clone", "Invisibility", "Leaves a 3s hologram clone that pops into smoke when hit", 3, "s", null);

   // ==================== 19. METEOR (9) ====================
   C("meteor_knockback", "Shock Impact", "Meteor", "Meteor knockback force", 30, "%");
   C("meteor_cd", "Meteor Cooldown", "Meteor", "Lower Meteor cooldown", -20, "%");
   C("meteor_aoe", "Crater Radius", "Meteor", "Meteor area of effect", 20, "%");
   U("meteor_spike", "Tectonic Spike", "Meteor", "Spawns a Spike on opposite side of platform (scales with charge)", 1, "", "meteor_impact");
   U("meteor_aim", "Aimed Meteor", "Meteor", "Aim Meteor smash toward cursor instead of straight down (min 20% CD)");
   C("meteor_charge", "Faster Charge", "Meteor", "Meteor charge speed", 40, "%");
   R("meteor_crush", "Crushing Impact", "Meteor", "Platform knockback in smash direction", 30, 60, 90, "%");
   U("meteor_bounce", "Shatter Bounce", "Meteor", "Bounce off the platform you hit and destroy it", 1, "", "meteor_impact");
   R("meteor_fireball", "Fire Ball", "Meteor", "Creates a safe explosion on impact", 100, 130, 160, "%");

   // ==================== 20. THROW (11) ====================
   C("throw_cd", "Throw Cooldown", "Throw", "Lower Throw cooldown", -20, "%");
   U("throw_ride", "Boulder Rider", "Throw", "After throwing a rock, you appear on top of it");
   U("throw_spike", "Spiked Boulder", "Throw", "Picking up a rock spawns a Spike on the boulder's opposite side");
   U("throw_explode", "Demolition Rock", "Throw", "Thrown rock explodes violently on platform impact (rock survives)");
   U("throw_zero_g", "Zero-G Rock", "Throw", "Turns off gravity pull for thrown terrain");
   C("throw_force", "Titan Arm", "Throw", "Throw force", 25, "%");
   C("throw_pickup", "Quick Lift", "Throw", "Faster terrain pickup speed", 25, "%");
   R("throw_heavy", "Heavy Hitter", "Throw", "Picked-up boulders grow bigger & still fly just as far", 1, 2, 3, "stage");
   R("throw_ricochet", "Ricochet Boulder", "Throw", "Super-bounciness on thrown boulder's first wall hits", 1, 2, 3, "count");
   U("throw_homing", "Homing Boulder", "Throw", "Thrown terrain gently curves mid-air toward nearest enemy");
   U("throw_spin", "They See Me Rollin", "Throw", "Thrown rock rotates violently (+500% initial rotation speed)", 500, "%", null);

   // ==================== 21. PUSH (4) ====================
   C("push_force", "Bulldozer", "Push", "Push force", 30, "%");
   U("push_shrink", "Crushing Grip", "Push", "Instantly shrinks pushed platform to lowest size");
   U("push_invinc", "Astral Push", "Push", "Invincible while pushing; max use 5s; +100% cooldown", 5, 100, "s", null);

   // ==================== 22. TESLA COIL (5) ====================
   C("tesla_cd", "Tesla Cooldown", "Tesla Coil", "Lower Tesla Coil cooldown", -20, "%");
   R("tesla_extra", "Tesla Grid", "Tesla Coil", "Extra coils connected in a closed electricity loop", 1, 2, 3, "count", "tesla_mode");
   U("tesla_self_coil", "Living Conduit", "Tesla Coil", "You become the 2nd coil (immune to own tesla, max 1 coil)", 1, "count", "tesla_mode");
   U("tesla_mobile", "Mobile Coils", "Tesla Coil", "Placed Tesla Coils slowly slide clockwise around their platform");
   U("tesla_rod", "Lightning Rod", "Tesla Coil", "Enemy projectiles passing through Tesla electricity are zapped");

   // ==================== 23. MINE (9) ====================
   C("mine_exp_size", "Mine Blast", "Mine", "Mine explosion size", 35, "%");
   C("mine_size", "Mega Mine", "Mine", "Mine size", 1, "stage");
   C("mine_cd", "Mine Cooldown", "Mine", "Lower Mine cooldown", -20, "%");
   C("mine_fuse", "Relentless Chase", "Mine", "Longer fuse time after detecting enemy", 30, "%");
   C("mine_speed", "Turbo Mine", "Mine", "Higher chase speed after detecting enemy", 30, "%");
   C("mine_range", "Wide Radar", "Mine", "Higher enemy detection range", 30, "%");
   R("mine_stealth", "Stealth Mines", "Mine", "Lower mine opacity (20% / 10% / 0% for everyone)", 20, 10, 0, "%");
   U("mine_wander", "Wandering Mines", "Mine", "Mines float freely and wander aimlessly around the map", 1, "", "mine_move");
   U("mine_homing", "Stalker Mines", "Mine", "Mines float freely and slowly move toward nearest enemy", 1, "", "mine_move");

   // ==================== 24. TELEPORT (7) ====================
   C("tp_cd", "Teleport Cooldown", "Teleport", "Lower Teleport cooldown", -20, "%");
   C("tp_size", "Wide Portal", "Teleport", "Teleport radius size", 1, "stage");
   U("tp_mine", "Parting Gift", "Teleport", "Leaves an armed Mine behind after teleporting");
   U("tp_no_self", "Remote Swap", "Teleport", "Teleport swaps others without moving the caster");
   U("tp_terrain", "World Shifter", "Teleport", "Teleport can also swap terrain in range");
   U("tp_refresh", "Temporal Reset", "Teleport", "Refreshes all other weapon cooldowns on teleport");
   U("tp_safety", "Emergency Recall", "Teleport", "Auto-uses ready Teleport if you fall out of map with marker placed");

   // ==================== 25. DRILL (6) ====================
   C("drill_cd", "Drill Cooldown", "Drill", "Lower Drill cooldown", -20, "%");
   C("drill_init_speed", "Turbo Bore", "Drill", "Increased initial Drill speed", 20, "%");
   C("drill_turn", "Sharp Bore", "Drill", "Sharper Drill turns (-20% turn radius)", 20, "%");
   R("drill_accel", "Deep Accel", "Drill", "Drilling acceleration", 20, 40, 60, "%");
   U("drill_air_decel", "Sky Skimmer", "Drill", "Dig through air with negative acceleration (ignores drilling accel)", 1, "", "drill_air");
   U("drill_air_invert", "Sky Drill", "Drill", "Dig through air as terrain; die on terrain; max 15s", 15, "s", "drill_air");

   // ==================== 26. GRAPPLING HOOK (8) ====================
   C("hook_cd", "Hook Cooldown", "Grappling Hook", "Lower Grappling Hook cooldown", -20, "%");
   C("hook_speed", "Fast Hook", "Grappling Hook", "Higher hook projectile speed", 20, "%");
   C("hook_short", "Short Leash", "Grappling Hook", "Lower hook length when enemy is attached", -20, "%");
   U("hook_zip_enemy", "Winch Pull", "Grappling Hook", "Hooking another player fast-zips them to the destination");
   U("hook_zip_self", "Zip Line", "Grappling Hook", "Hooking terrain immediately fast-zips you to destination");
   U("hook_unbreakable", "Iron Chain", "Grappling Hook", "Enemies cannot break hook via stretch, jump, or abilities");
   U("hook_silence", "Null Tether", "Grappling Hook", "Attaching to an enemy prevents them from using abilities");
   U("hook_swap", "Anchor Swap", "Grappling Hook", "Hitting an enemy immediately swaps positions with them");

   // ==================== 27. BEAM (12) ====================
   C("beam_width", "Wide Beam", "Beam", "Beam width", 25, "%");
   C("beam_cd", "Beam Cooldown", "Beam", "Lower Beam cooldown", -20, "%");
   C("beam_channel", "Quick Charge", "Beam", "Beam channeling speed", 25, "%");
   C("beam_turn", "Fast Swivel", "Beam", "Beam turn speed", 25, "%");
   C("beam_duration", "Sustained Beam", "Beam", "Beam firing duration", 20, "%");
   R("beam_heavy_push", "Siege Beam", "Beam", "Terrain push force (+100%/tier), cannot aim after channeling starts", 100, 200, 300, "%");
   R("beam_air_move", "Hover Beam", "Beam", "Slowly move mid-air while channeling & shooting", 20, 40, 60, "%");
   R("beam_terrain_bounce", "Prism Beam", "Beam", "Beam bounces off terrain", 1, 2, 3, "count");
   U("beam_edge_wrap", "Portal Beam", "Beam", "Beam passes through screen edges to opposite side", 4, "count", "beam_edge");
   R("beam_edge_bounce", "Mirror Arena", "Beam", "Beam bounces off screen edges", 1, 2, 3, "count", "beam_edge");
   U("beam_pull", "Tractor Beam", "Beam", "Pulls terrain instead of pushing (+50% force)", 50, "%", null);
   U("beam_permanent", "Tectonic Beam", "Beam", "Permanently displaces terrain (-85% push force)", -85, "%", null);

   // ==================== 28. DUPLICATOR (7) ====================
   C("dupe_cd", "Duplicator Cooldown", "Duplicator", "Lower Duplicator cooldown", -20, "%");
   C("dupe_terrain_speed", "Rapid Clone", "Duplicator", "Terrain duplication speed", 30, "%");
   R("dupe_surface_bounce", "Surface Ricochet", "Duplicator", "Bounces off first surface(s), duplicating hit surfaces too", 1, 2, 3, "count");
   R("dupe_cap", "Extra Copy", "Duplicator", "Additional duplicated platform allowed on screen", 1, 2, 3, "count");
   U("dupe_keep_weapons", "Armed Clones", "Duplicator", "Duplicated players keep all their weapons");
   R("dupe_extra_proj", "Mass Duplication", "Duplicator", "Duplicates additional projectiles (+2/tier)", 2, 4, 6, "count");
   U("dupe_homing", "Seeking Copies", "Duplicator", "Duplicated projectiles home in on enemies");

   // ==================== 29. MAGNET GUN (8) ====================
   C("magnet_cd", "Magnet Cooldown", "Magnet Gun", "Lower Magnet Gun cooldown", -20, "%");
   C("magnet_throw", "Rail Throw", "Magnet Gun", "Magnet throw strength", 30, "%");
   C("magnet_pull", "Strong Pull", "Magnet Gun", "Magnet pull strength", 30, "%");
   R("magnet_surge", "Magnetic Surge", "Magnet Gun", "Move forward accelerating while holding magnet (cap 2x walk)", 20, 45, 70, "%");
   R("magnet_dupe", "Split Launcher", "Magnet Gun", "Duplicates caught projectiles when firing (+1 copy/tier)", 1, 2, 3, "count");
   C("magnet_range", "Long Reach", "Magnet Gun", "Magnet pull range", 25, "%");
   U("magnet_ripper", "Platform Ripper", "Magnet Gun", "Can pull & fling small platforms/boulders at double force", 100, "%", null);
   R("magnet_supercharge", "Supercharge Catch", "Magnet Gun", "Caught & fired projectiles grow +1/+2/+3 stages & +50% speed", 1, 2, 3, "stage");

   // ==================== DEVIL'S BARGAINS / NEGATIVE PERKS (19) ====================
   Neg("neg_echolocation", "Echolocation", "You see only sonar points where rays hit terrain, projectiles, and players", "1 guaranteed Rare/Unique for your chosen weapon on next draft", CurseRewardKind.GuaranteedChosenWeaponRareNext, true, 1, "");
   Neg("neg_flashlight", "Tunnel Vision", "Screen is dark except a flashlight cone aimed toward your cursor", "+1 extra perk choice shown each draft", CurseRewardKind.ExtraOfferSlot, true, 1, "");
   Neg("neg_open_book", "Open Book", "A laser shows your aim to enemies & your exact cooldowns float above you", "2x chance of Rare & Unique perks", CurseRewardKind.DoubleLuck, false, 1, "");
   Neg("neg_butter_slime", "Butter Slime", "Very low friction - slide with momentum and struggle to brake on platforms", "+1 reroll every round", CurseRewardKind.RerollPerRound, false, 1, "");
   Neg("neg_hot_feet", "Hot Feet", "Staying still on a surface for >1.5s launches you upward in smoke", "2x chance of Rare & Unique perks", CurseRewardKind.DoubleLuck, false, 1.5, "s");
   Neg("neg_pogo", "Pogo Bopl", "Touching any surface automatically bounces you into a short hop", "1 guaranteed Rare/Unique on next draft + no weapons in draft", CurseRewardKind.GuaranteedRandomOrGenRareNoWeapons, false, 1, "");
   Neg("neg_proj_magnet", "Projectile Magnet", "Enemy projectiles and items within medium range curve gently toward you", "+1 extra perk choice shown each draft", CurseRewardKind.ExtraOfferSlot, false, 1, "");
   Neg("neg_overheated", "Overheated", "Any ability sitting off-cooldown for >3s automatically fires in your aim direction", "+1 reroll every round", CurseRewardKind.RerollPerRound, false, 3.0, "s");
   Neg("neg_no_repeat", "Variety Act", "Cannot use the same ability twice in a row (must activate another ability)", "2x chance of Rare & Unique perks", CurseRewardKind.DoubleLuck, false, 1, "");
   Neg("neg_shuffled_deck", "Shuffled Deck", "Every 4s, your abilities randomly scramble across buttons 1/2/3", "Select +1 additional perk from available cards each draft", CurseRewardKind.ExtraPick, false, 4.0, "s");
   Neg("neg_ticking_fuse", "Ticking Fuse", "A 15s bomb ticks above your head - get a kill or win before 0 or explode", "+1 extra perk choice & no weapons in draft", CurseRewardKind.ExtraOfferAndNoWeapons, false, 15.0, "s");
   Neg("neg_phantom_clone", "Phantom Clone", "A hallucination clone of a random player roams & shoots real weapons on your screen (killable)", "Select +1 additional perk from available cards each draft", CurseRewardKind.ExtraPick, true, 1, "");
   Neg("neg_reverse_move", "Mirror Brain", "Movement inputs are reversed", "2x chance of Rare & Unique perks", CurseRewardKind.DoubleLuck, false, 1, "");
   Neg("neg_other_pov", "Out of Body", "Camera smoothly follows another player's POV instead of your view", "+1 extra perk choice shown each draft", CurseRewardKind.ExtraOfferSlot, true, 1, "");
   Neg("neg_poison_trail", "Toxic Wake", "Each slime trail blob becomes poisoned after 4s and kills you on contact", "1 guaranteed Rare/Unique for a random owned weapon on next draft", CurseRewardKind.GuaranteedWeaponRareNext, false, 4.0, "s");
   Neg("neg_blind_hud", "Blindfolded", "You cannot see your abilities or cooldowns during the round", "2x Rare/Unique luck & +1 reroll every round", CurseRewardKind.DoubleLuckAndReroll, false, 1, "");
   Neg("neg_curse_extend", "Soul Debt", "Increases the duration of all other negative perks by +2 rounds", "+1 Dark Temptation level (if max: +1 perk choice & no weapons in draft)", CurseRewardKind.DarkPactOrOfferNoWeapons, false, 2, "count");
   Neg("neg_tiny_start", "Bite-Sized", "You start each round at minimum (max shrunk) size", "Eating a player guarantees 1 Rare/Unique card on your next draft", CurseRewardKind.GuaranteedRareOnEat, false, 1, "");
   Neg("neg_forced_ability", "Simon Says", "A random ability is circled every 10s - only that ability can be used until cast", "1 guaranteed Rare/Unique for a random owned weapon on next draft", CurseRewardKind.GuaranteedWeaponRareNext, false, 10.0, "s");
  }

  public static PerkDef Perk(string id) {
   if (String.IsNullOrEmpty(id)) return null;
   PerkDef p;
   return ById.TryGetValue(id, out p) ? p : null;
  }

  public static int IndexOf(string id) {
   if (String.IsNullOrEmpty(id)) return -1;
   for (int i = 0; i < Perks.Count; i++) {
    if (String.Equals(Perks[i].Id, id, StringComparison.OrdinalIgnoreCase)) return i;
   }
   return -1;
  }
 }
}
