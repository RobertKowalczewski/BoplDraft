using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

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
  AllChoicesChosenWeaponPrioritized = 6,
  GuaranteedWeaponRareNoWeapons = 7,
  GuaranteedWeaponRareNext = 8,
  ExtraOfferAndNoWeapons = 9,
  DoubleLuckAndReroll = 10,
  DarkPactOrOfferNoWeapons = 11,
  GuaranteedRareOnEat = 12
 }

 public static class PerkFormatting {
  static readonly Dictionary<string, string> KeywordColors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
  static readonly Regex KeywordRegex;

  static PerkFormatting() {
   // Cooldown -> Ice Cyan
   AddGroup("#6AE3FF", "cooldowns", "cooldown", "CD");
   // Explosion / Blast / Area / Radius / Range -> Fiery Coral-Orange
   AddGroup("#FF7A59", "explosion area", "push area", "area of effect", "explosions", "explosion", "explodes", "explode", "exploding", "radius", "range", "length");
   // Size / Scale / Width -> Warm Amber
   AddGroup("#FFBF69", "projectile size", "maximum size", "starting size", "size", "width", "stages", "stage");
   // Speed / Charge / Channel / Turn / Rotation / Accel -> Mint Green
   AddGroup("#7BF1A8", "channeling speed", "charge speed", "movement speed", "rotation speed", "turn speed", "pickup speed", "deploy speed", "revive speed", "exit speed", "chase speed", "acceleration", "speed");
   // Duration / Fuse / Delay -> Soft Lavender
   AddGroup("#B8A1FF", "fuse time", "burn duration", "duration", "delay");
   // Force / Knockback / Bounce / Gravity -> Gold
   AddGroup("#FFD166", "knockback force", "knockback", "push force", "pull force", "throw force", "gravity", "bounces", "bounce", "jump height");
   // Invulnerable / Invisible -> Ethereal Sky
   AddGroup("#8ECAE6", "invulnerable", "invisible", "invisibility");
   // Lethal / Kills / Destroy / Eat -> Crimson Rose
   AddGroup("#FF5C8A", "lethal", "kills", "kill", "destroys", "destroy", "eats", "eating");
   // Homing / Ricochet / Duplicate / Clone -> Arcane Purple
   AddGroup("#D49BFF", "duplicates", "duplicate", "ricochet", "homing", "clones", "clone");

   var keys = new List<string>(KeywordColors.Keys);
   keys.Sort(delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
   var escaped = new string[keys.Count];
   for (int i = 0; i < keys.Count; i++) escaped[i] = Regex.Escape(keys[i]);
   KeywordRegex = new Regex(@"\b(" + String.Join("|", escaped) + @")\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
  }

  static void AddGroup(string hex, params string[] terms) {
   for (int i = 0; i < terms.Length; i++) KeywordColors[terms[i]] = hex;
  }

  public static string Colorize(string text) {
   if (String.IsNullOrEmpty(text)) return "";
   return KeywordRegex.Replace(text, delegate(Match m) {
    string hex;
    if (KeywordColors.TryGetValue(m.Value, out hex)) {
     return "<color=" + hex + ">" + m.Value + "</color>";
    }
    return m.Value;
   });
  }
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
  public static double IncreaseMul(double totalPercent) {
   return Math.Max(0.0, 1.0 + totalPercent / 100.0);
  }

  public static double ReductionMul(double totalNegativeOrPositivePercent, double minFloor) {
   double delta = totalNegativeOrPositivePercent > 0 ? -totalNegativeOrPositivePercent : totalNegativeOrPositivePercent;
   return Math.Max(minFloor, 1.0 + delta / 100.0);
  }

  public static double Combine(double a, double b) { return a * b; }
  public static double Combine(double a, double b, double c) { return a * b * c; }
  public static double Combine(double a, double b, double c, double d) { return a * b * c * d; }

  public static double TurnRateMultiplier(double reductionPercent) {
   double r = Math.Abs(reductionPercent) / 100.0;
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

   // ==================== GENERAL PERKS (11) ====================
   C("gen_move_speed", "Swift Slime", null, "Increases movement speed", 15, "%");
   C("gen_jump_height", "Springy Slime", null, "Increases jump height", 15, "%");
   C("gen_low_gravity", "Moon Boots", null, "Reduces gravity", -15, "%");
   R("gen_size_up", "Giant Start", null, "Increases starting size", 1, 2, 3, "stage", "gen_start_size");
   R("gen_size_down", "Tiny Start", null, "Reduces starting size", -1, -2, -3, "stage", "gen_start_size");
   U("gen_first_use_cd", "Quick Draw", null, "Reduces first-use cooldown of all weapons by -87% at round start", -87, "%", null);
   U("gen_double_jump", "Double Jump", null, "Grants an extra jump in mid-air");
   R("gen_start_clone", "Twin Partner", null, "Start with a clone carrying random weapons (inherits perks)", 1, 2, 3, "count");
   R("gen_less_slot", "Focused Loadout", null, "Removes 1 weapon slot (right to left) to reduce all cooldowns", -50, -100, -150, "%");
   R("gen_fast_anim", "Swift Hands", null, "Shortens ability animation duration (does not affect charge speed)", -25, -50, -100, "%");
   R("gen_dark_pact", "Dark Temptation", null, "Increases chance of a Devil's Bargain appearing each draft", 20, 40, 60, "%");

   // ==================== 1. DASH (11) ====================
   C("dash_cd", "Dash Cooldown", "Dash", "Reduces Dash cooldown", -20, "%");
   C("dash_length", "Long Dash", "Dash", "Increases Dash length", 20, "%");
   C("dash_exit_speed", "Afterburner", "Dash", "Increases Dash exit speed", 20, "%");
   R("dash_explosive_trail", "Blazing Trail", "Dash", "Leaves an exploding trail after a short delay", 1.5, 1.0, 0.65, "s");
   U("dash_phase", "Phase Dash", "Dash", "Dash passes straight through walls and objects", 1, "", "dash_mode");
   R("dash_low_grav", "Feather Dash", "Dash", "Reduces gravity after dashing until landing", -30, -45, -60, "%");
   U("dash_double", "Double Dash", "Dash", "Allows dashing twice in quick succession", 1.5, "s", null);
   U("dash_invinc", "Ghost Dash", "Dash", "Invulnerable during Dash");
   U("dash_slash", "Afterimage Slash", "Dash", "Dashing near projectiles slices and destroys them");
   U("dash_infinite", "Mach Speed", "Dash", "Infinite Dash length until hitting an obstacle or dying", 1, "", "dash_mode");
   U("dash_refresh", "Overclock Dash", "Dash", "Resets all other weapon cooldowns when using Dash");

   // ==================== 2. GRENADE (12) ====================
   C("grenade_exp_size", "Blast Radius", "Grenade", "Increases Grenade explosion area", 40, "%");
   C("grenade_cd", "Grenade Cooldown", "Grenade", "Reduces Grenade cooldown", -20, "%");
   C("grenade_speed", "Fast Pitch", "Grenade", "Increases Grenade throw speed", 25, "%");
   C("grenade_size", "Jumbo Grenade", "Grenade", "Increases Grenade size", 1, "stage");
   C("grenade_charge", "Quick Cook", "Grenade", "Increases Grenade charge speed", 20, "%");
   R("grenade_bounce", "Super Bouncer", "Grenade", "Increases Grenade bounce off walls", 40, 80, 120, "%");
   R("grenade_bounce_explode", "Cluster Bounce", "Grenade", "Grenade explodes on wall bounce without despawning", 1, 2, 3, "count");
   U("grenade_cluster", "Chaos Shrapnel", "Grenade", "Grenade explosions launch 3 random projectiles in random directions", 3, 8, "count", null);
   R("grenade_fuse", "Long Fuse", "Grenade", "Increases Grenade fuse time", 100, 200, 300, "%");
   R("grenade_extra", "Extra Grenade", "Grenade", "Throws additional Grenades", 1, 2, 3, "count");
   R("grenade_knockback", "Shock Wave", "Grenade", "Increases Grenade knockback force and radius", 100, 200, 300, "%");
   R("grenade_larpa", "Larpa", "Grenade", "Thrown Grenades drop a stationary gravity-affected copy periodically", 1.0, 0.5, 0.25, "s");

   // ==================== 3. BOW (11) ====================
   C("bow_cd", "Bow Cooldown", "Bow", "Reduces Bow cooldown", -20, "%");
   C("bow_size", "Heavy Arrows", "Bow", "Increases Arrow size", 1, "stage");
   C("bow_speed", "High Velocity", "Bow", "Increases Arrow speed", 25, "%");
   C("bow_charge", "Quick Nock", "Bow", "Increases Bow charge speed", 20, "%");
   R("bow_homing", "Seeking Arrows", "Bow", "Arrows gain homing toward the nearest enemy", 1, 2, 3, "count");
   R("bow_extra", "Multi-Shot", "Bow", "Fires additional Arrows", 1, 2, 3, "count");
   U("bow_stuck_lethal", "Lethal Thorns", "Bow", "Stuck Arrows stay lethal for 5s duration", 5, "s", "bow_arrow_mode");
   R("bow_explosive", "Explosive Arrows", "Bow", "Arrows create an explosion on impact (scales with size)", 50, 75, 100, "%");
   U("bow_ricochet", "Ricochet Arrows", "Bow", "Arrows ricochet up to 3 bounces off walls instead of sticking", 3, "count", "bow_arrow_mode");
   U("bow_no_gravity", "Non-Newtonian Solid", "Bow", "Arrows ignore gravity");
   R("bow_barrage", "Barrage", "Bow", "Fires additional follow-up volleys right after the first shot", 1, 2, 3, "count");

   // ==================== 4. ENGINE (10) ====================
   C("engine_cd", "Engine Cooldown", "Engine", "Reduces Engine cooldown", -20, "%");
   C("engine_duration", "Extra Fuel", "Engine", "Increases Engine burn duration", 20, "%");
   C("engine_force", "Overdrive", "Engine", "Increases Engine push force", 25, "%");
   C("engine_deploy", "Rapid Mount", "Engine", "Increases Engine deploy speed", 30, "%");
   U("engine_explode", "Meltdown", "Engine", "Engine triggers an explosion when burn duration ends");
   R("engine_steer", "Steering Thruster", "Engine", "Active Engines steer their platform toward your cursor", 1, 2, 3, "count");
   U("engine_jetpack", "Detachable Jet", "Engine", "Use Engine mid-air to mount a mini Engine on your back (50% duration)", 50, "%", null);
   R("engine_chain", "Chain Ignition", "Engine", "Engine platforms colliding with terrain transfer a burning Engine", 1, 2, 3, "count");
   U("engine_burst", "Hydrogen Fuel", "Engine", "Compresses total Engine push force into a burst lasting 10% duration", 10, "%", null);
   U("engine_torpedo", "Torpedo", "Engine", "Attached terrain cannot rotate while Engine burns, flying straight");

   // ==================== 5. BLINK GUN (10) ====================
   C("blink_duration", "Longer Blink", "Blink Gun", "Increases Blink disappear duration", 33, "%");
   C("blink_cd", "Blink Cooldown", "Blink Gun", "Reduces Blink Gun cooldown", -20, "%");
   R("blink_surface_bounce", "Surface Ricochet", "Blink Gun", "Ray ricochet bounces off surfaces, blinking hit surfaces too", 1, 2, 3, "count");
   U("blink_edge_bounce", "Screen Ricochet", "Blink Gun", "Ray ricochet bounces off screen edges and water up to 10 times", 10, "count", null);
   U("blink_autoaim", "Seeking Reflection", "Blink Gun", "Reflected rays aim with homing toward the nearest enemy");
   R("blink_permanent", "Void Vault", "Blink Gun", "Blinked objects stay vanished until the vault cap is exceeded", 3, 4, 5, "count");
   U("blink_impersonate", "Identity Theft", "Blink Gun", "Blinks hit player and swaps loadouts for 10s duration", 10, "s", null);
   R("blink_silence", "Fluster", "Blink Gun", "Hit players cannot use abilities after reappearing", 3, 5, 7, "s");
   R("blink_root", "Drowsy", "Blink Gun", "Hit players cannot move after reappearing", 2, 3, 4, "s");
   R("blink_pierce", "Phase Piercer", "Blink Gun", "Ray pierces through additional objects and terrain", 1, 2, 3, "count");

   // ==================== 6. GUST (9) ====================
   C("gust_cd", "Gust Cooldown", "Gust", "Reduces Gust cooldown", -20, "%");
   C("gust_force", "Gale Force", "Gust", "Increases Gust push force", 20, "%");
   C("gust_range", "Wide Gust", "Gust", "Increases Gust range", 20, "%");
   R("gust_smoke", "Dust Storm", "Gust", "Leaves Smoke clouds in the wind", 3, 5, 7, "count");
   U("gust_aim_dir", "Directed Gale", "Gust", "Applies push force to all targets in your aim direction");
   U("gust_pull", "Vacuum Gust", "Gust", "Reverses push force into pull force toward you");
   U("gust_permanent", "Lasting Dislocation", "Gust", "Pushed terrain no longer returns to its original position");
   U("gust_unground", "Updraft", "Gust", "Detaches players in range from whatever platform they stand on");
   R("gust_cannon", "Wind Cannon", "Gust", "Fires in a narrow strip toward aim with multiplied range and push force", 100, 200, 300, "%");

   // ==================== 7. GROWTH RAY (8) ====================
   C("grow_cd", "Growth Cooldown", "Growth Ray", "Reduces Growth Ray cooldown", -20, "%");
   R("grow_stage", "Super Growth", "Growth Ray", "Grows targets by additional size stages", 1, 2, 3, "stage");
   R("grow_surface_bounce", "Surface Ricochet", "Growth Ray", "Ray ricochet bounces off surfaces, growing hit surfaces too", 1, 2, 3, "count");
   U("grow_edge_bounce", "Screen Ricochet", "Growth Ray", "Ray ricochet bounces off screen edges and water up to 10 times", 10, "count", null);
   U("grow_autoaim", "Seeking Reflection", "Growth Ray", "Reflected rays aim with homing toward the nearest enemy");
   C("grow_width", "Wide Ray", "Growth Ray", "Increases Growth Ray width", 25, "%");
   U("grow_knockback", "Centrifugal Force", "Growth Ray", "Growing a platform applies outward knockback to players on it");
   U("grow_pop", "Pop", "Growth Ray", "Hitting a player big enough to eat you immediately kills them");

   // ==================== 8. ROCK (11) ====================
   C("rock_cd", "Rock Cooldown", "Rock", "Reduces Rock cooldown", -20, "%");
   C("rock_shorter", "Quick Rock", "Rock", "Reduces Rock duration", -25, "%", "rock_dur");
   C("rock_longer", "Enduring Rock", "Rock", "Increases Rock duration", 25, "%", "rock_dur");
   R("rock_bounce", "Pinball Rock", "Rock", "Increases Rock bounce strength", 40, 80, 120, "%", "rock_bounce_mode");
   C("rock_size", "Boulder Size", "Rock", "Increases Rock size", 1, "stage");
   U("rock_wrap", "Portal Boulder", "Rock", "Falling out of bounds as Rock wraps to the opposite edge");
   U("rock_perm_grow", "Growing Stone", "Rock", "Using Rock permanently increases your size by +1 stage this round", 1, "stage", null);
   U("rock_clone", "Twin Boulder", "Rock", "Using Rock spawns a lethal Rock clone for its duration");
   U("rock_panic", "Panic Button", "Rock", "Press Rock again to exit early, doubling Rock cooldown", 2, "x", null);
   R("rock_planetoid", "Planetoid", "Rock", "Pulls nearby players and projectiles toward you in Rock form", 100, 160, 220, "%");
   U("rock_sticky", "Adhesive Boulder", "Rock", "No longer bounces; sticks to first platform contacted (even upside down)", 1, "", "rock_bounce_mode");

   // ==================== 9. MISSILE (11) ====================
   C("missile_exp_size", "Warhead Size", "Missile", "Increases Missile explosion area", 35, "%");
   C("missile_cd", "Missile Cooldown", "Missile", "Reduces Missile cooldown", -20, "%");
   C("missile_speed", "Jet Thruster", "Missile", "Increases Missile speed", 25, "%");
   C("missile_size", "Heavy Missile", "Missile", "Increases Missile size", 1, "stage");
   C("missile_turn", "Agile Fins", "Missile", "Increases Missile turn speed (-20% turn radius)", 20, "%");
   R("missile_split", "MIRV Split", "Missile", "Splits into multiple Missiles when released", 2, 3, 4, "count");
   U("missile_phase", "Ghost Missile", "Missile", "Missile passes through terrain while controlled");
   U("missile_move", "Remote Pilot", "Missile", "Allows movement while steering Missile", 1, "", "missile_control");
   U("missile_kamikaze", "Kamikaze Speed", "Missile", "Hold Jump while steering Missile to double its speed", 100, "%", "missile_control");
   U("missile_bluetooth", "Bluetooth", "Missile", "Hold Missile again to regain control of active Missiles (multi-missile capable)");
   U("missile_airstrike", "Airstrike", "Missile", "Reaching the top of the screen rains 5 parallel rockets straight down", 5, "count", null);

   // ==================== 10. SPIKE (11) ====================
   C("spike_cd", "Spike Cooldown", "Spike", "Reduces Spike cooldown", -20, "%");
   C("spike_size", "Giant Spike", "Spike", "Increases Spike size", 1, "stage");
   R("spike_cap", "Spike Garden", "Spike", "Increases maximum Spikes allowed on screen", 1, 2, 3, "count");
   R("spike_chain", "Chain Spikes", "Spike", "Spiked terrain touching other terrain spawns bonus Spikes", 1, 2, 3, "count");
   U("spike_orbit", "Orbiting Spike", "Spike", "After 5s delay, Spike orbits clockwise around its platform", 5, "s", null);
   R("spike_volley", "Spike Volley", "Spike", "Spawns smaller flanking Spikes beside placed Spikes", 1, 2, 3, "count");
   U("spike_boomerang", "Parting Shot", "Spike", "When a Spike is deleted (including by Spike limit), it launches with homing at the nearest enemy");
   U("spike_hidden", "Hidden Trap", "Spike", "Retracts after 2s delay and snaps out when enemies approach", 2, "s", null);
   U("spike_omni", "Omnidirectional Coverage", "Spike", "Aim through your platform to place a Spike toward your cursor");
   U("spike_safe", "Home Spikes", "Spike", "You can safely walk on your own Spikes (tinted your color)");
   U("spike_javelin", "Javelin Spike", "Spike", "Spike detaches after emerging, flies straight out, and sticks to the first surface hit");

   // ==================== 11. TIME STOP (8) ====================
   C("time_cd", "Time Cooldown", "Time Stop", "Reduces Time Stop cooldown", -20, "%");
   C("time_channel", "Fast Channel", "Time Stop", "Increases Time Stop channeling speed", 50, "%");
   C("time_duration", "Frozen Epoch", "Time Stop", "Increases Time Stop duration", 30, "%");
   R("time_move", "Chrono Drift", "Time Stop", "Allows movement toward cursor while channeling", 20, 40, 60, "%");
   U("time_deflect", "Chrono Parry", "Time Stop", "Deflects up to 1 projectile per cast while channeling");
   U("time_gravity_freeze", "Gravity Freeze", "Time Stop", "Removes gravity for free 360-degree flight during Time Stop");
   R("time_keep_charge", "Stop Motion", "Time Stop", "Cancelling channel subtracts timer instead of resetting to 0", 5.0, 3.5, 2.0, "s");
   U("time_teleportitis", "Teleportitis", "Time Stop", "Once per cast, dying while channeling teleports you randomly and resets channel timer");

   // ==================== 12. SMOKE (10) ====================
   C("smoke_cd", "Smoke Cooldown", "Smoke", "Reduces Smoke cooldown", -20, "%");
   C("smoke_speed", "Fast Toss", "Smoke", "Increases Smoke throw speed", 25, "%");
   C("smoke_size", "Dense Cloud", "Smoke", "Increases Smoke cloud size", 1, "stage");
   R("smoke_toxic", "Toxic Smog", "Smoke", "Smoke becomes lethal to players staying inside continuously", 5.0, 3.5, 2.0, "s");
   R("smoke_extra", "Extra Smoke", "Smoke", "Throws additional Smoke grenades", 1, 2, 3, "count");
   U("smoke_line", "Smoke Wall", "Smoke", "Spawns Smoke clouds in a line toward the nearest enemy");
   U("smoke_chain", "Remote Detonation", "Smoke", "Igniting one Smoke cloud sends an expanding wave igniting all clouds");
   U("smoke_thermal", "Thermal Goggles", "Smoke", "Smoke clouds have lower opacity on your screen so you can see through them");
   U("smoke_combust", "Spontaneous Combustion", "Smoke", "Every 2nd Smoke throw instantly triggers an explosion on impact");
   U("smoke_teargas", "Tear Gas", "Smoke", "Players inside Smoke clouds cannot use abilities");

   // ==================== 13. PLATFORM (9) ====================
   C("plat_cd", "Platform Cooldown", "Platform", "Reduces Platform cooldown", -20, "%");
   C("plat_resize_speed", "Quick Builder", "Platform", "Increases Platform resize speed", 25, "%");
   C("plat_duration", "Enduring Architect", "Platform", "Increases Platform form duration", 40, "%");
   C("plat_home_buff", "Home Turf", "Platform", "Increases movement speed and jump height on your own Platforms", 40, "%");
   R("plat_cap", "Extra Platform", "Platform", "Increases maximum Platforms allowed on screen", 1, 2, 3, "count");
   C("plat_max_size", "Mega Platform", "Platform", "Increases Platform maximum size", 25, "%");
   U("plat_explode", "Explosive Demolition", "Platform", "Your Platforms trigger an explosion whenever deleted or destroyed");
   U("plat_lethal_form", "Hot Blob", "Platform", "Platform is lethal to enemies on contact while forming");
   U("plat_side_exit", "Side Exit", "Platform", "Hold a direction (W/A/S/D) to choose which of the 4 sides you emerge from");

   // ==================== 14. REVIVAL (10) ====================
   C("revive_cd", "Revival Cooldown", "Revival", "Reduces Revival cooldown", -20, "%");
   C("revive_speed", "Swift Return", "Revival", "Increases Revival revive speed", 30, "%");
   R("revive_first_cd", "Early Insurance", "Revival", "Reduces first-use Revival cooldown", -60, -80, -100, "%");
   R("revive_bonus_perk", "Second Wind", "Revival", "Reviving grants random Rare/Unique perks to your weapons this round", 1, 2, 3, "count");
   R("revive_cap", "Multi-Anchor", "Revival", "Increases maximum Revival markers (all revive at once)", 1, 2, 3, "count");
   U("revive_invis", "Ghost Revival", "Revival", "Revive invisible for 5s duration", 5, "s", null);
   U("revive_duplicate", "Twin Revival", "Revival", "Spawns a duplicate clone with all weapons on revive");
   U("revive_martyr", "Martyr Bomb", "Revival", "Dying with an active Revival marker triggers a large explosion");
   R("revive_grace", "Grace Period", "Revival", "Dying within 0.5s of casting Revival revives you invulnerable (min 1s CD)", 2, 4, 6, "s");
   R("revive_clone_gen", "Clone Beacon", "Revival", "Placed Revival periodically spawns a clone with all your weapons", 15, 10, 5, "s");

   // ==================== 15. ROLL (7) ====================
   C("roll_cd", "Roll Cooldown", "Roll", "Reduces Roll cooldown", -20, "%");
   C("roll_channel", "Fast Windup", "Roll", "Increases Roll channeling speed", 25, "%");
   U("roll_hop", "Momentum Transfer", "Roll", "Aim and press Jump while rolling to transfer onto another platform repeatedly");
   U("roll_invinc", "Unstoppable Roll", "Roll", "Invulnerable while rolling");
   U("roll_edge_bounce", "Collision Detection", "Roll", "Reverses Roll direction at stage kill edges instead of dying");
   U("roll_clone", "Sonic Shadow", "Roll", "Spawns a temporary killable clone rolling in the opposite direction");
   R("roll_hover", "Hover Roll", "Roll", "Fly freely while channeling Roll in mid-air until landing", 40, 70, 100, "%");

   // ==================== 16. SHRINK RAY (9) ====================
   C("shrink_cd", "Shrink Cooldown", "Shrink Ray", "Reduces Shrink Ray cooldown", -20, "%");
   R("shrink_stage", "Super Shrink", "Shrink Ray", "Shrinks targets by additional size stages", 1, 2, 3, "stage");
   R("shrink_surface_bounce", "Surface Ricochet", "Shrink Ray", "Ray ricochet bounces off surfaces, shrinking hit surfaces too", 1, 2, 3, "count");
   U("shrink_edge_bounce", "Screen Ricochet", "Shrink Ray", "Ray ricochet bounces off screen edges and water up to 10 times", 10, "count", null);
   U("shrink_autoaim", "Seeking Reflection", "Shrink Ray", "Reflected rays aim with homing toward the nearest enemy");
   C("shrink_width", "Wide Ray", "Shrink Ray", "Increases Shrink Ray width", 25, "%");
   U("shrink_eat", "Virtual Stomach", "Shrink Ray", "Shooting an edible smaller player immediately eats them");
   R("shrink_mega", "Megalophobia", "Shrink Ray", "Slows nearby smaller players linearly toward you (+20% radius/tier)", 80, 90, 100, "%");
   U("shrink_shared", "Shared Shrink", "Shrink Ray", "Shrinking a platform also shrinks all players standing on it");

   // ==================== 17. BLACK HOLE (9) ====================
   C("bh_force", "Singularity Pull", "Black Hole", "Increases pull force (or White Hole push force)", 20, "%");
   U("bh_white_hole", "White Hole", "Black Hole", "Replaces Black Hole with White Hole (+500% push force and +300% push area)", 500, "%", "bh_mode");
   R("bh_uses", "Extra Singularity", "Black Hole", "Grants additional Black Hole casts per life", 1, 2, 3, "count");
   U("bh_wander", "Wandering Void", "Black Hole", "Black Hole drifts randomly around the arena");
   U("bh_echo", "Void Echo", "Black Hole", "Ranged weapons also fire from your Black Hole (immune to its pull force)");
   U("bh_grow", "Expanding Horizon", "Black Hole", "Black Hole slowly grows in size over time");
   U("bh_eject", "Hawking Burst", "Black Hole", "Eaten projectiles eject in 8 random-angle directions", 8, "count", null);
   R("bh_disco", "Disco Ball", "Black Hole", "Fires a clockwise rotating Beam (starts rotating at 2s delay)", 45, 90, 180, "deg/s");
   U("bh_world_eater", "World Eater", "Black Hole", "Whenever your Black Hole eats terrain, grow +1 size stage", 1, "stage", "bh_mode");

   // ==================== 18. INVISIBILITY (7) ====================
   C("invis_cd", "Cloak Cooldown", "Invisibility", "Reduces Invisibility cooldown", -20, "%");
   R("invis_speed", "Phantom Sprint", "Invisibility", "Increases movement speed while invisible", 40, 80, 120, "%");
   U("invis_no_trail", "Clean Escape", "Invisibility", "Leaves no slime trail while invisible");
   U("invis_proj", "Ghost Arsenal", "Invisibility", "Projectiles and rays fired while invisible are invisible");
   U("invis_invinc", "Ethereal Form", "Invisibility", "Invulnerable while invisible (cooldown reduction capped at -80%)", -80, "%", null);
   C("invis_duration", "Lingering Cloak", "Invisibility", "Increases Invisibility duration", 25, "%");
   U("invis_decoy", "Decoy Clone", "Invisibility", "Leaves a 3s duration clone that pops into smoke when hit", 3, "s", null);

   // ==================== 19. METEOR (9) ====================
   C("meteor_knockback", "Shock Impact", "Meteor", "Increases Meteor knockback force", 30, "%");
   C("meteor_cd", "Meteor Cooldown", "Meteor", "Reduces Meteor cooldown", -20, "%");
   C("meteor_aoe", "Crater Radius", "Meteor", "Increases Meteor area of effect", 20, "%");
   U("meteor_spike", "Tectonic Spike", "Meteor", "Spawns a Spike on the opposite platform face (scales with charge)", 1, "", "meteor_impact");
   U("meteor_aim", "Aimed Meteor", "Meteor", "Aim Meteor smash toward cursor instead of straight down (min 20% CD)");
   C("meteor_charge", "Faster Charge", "Meteor", "Increases Meteor charge speed", 40, "%");
   R("meteor_crush", "Crushing Impact", "Meteor", "Increases platform knockback in smash direction", 30, 60, 90, "%");
   U("meteor_bounce", "Shatter Bounce", "Meteor", "Bounces off impacted terrain and destroys it", 1, "", "meteor_impact");
   R("meteor_fireball", "Fire Ball", "Meteor", "Creates a self-safe explosion on impact", 100, 130, 160, "%");

   // ==================== 20. THROW (12) ====================
   C("throw_cd", "Throw Cooldown", "Throw", "Reduces Throw cooldown", -20, "%");
   U("throw_ride", "Boulder Rider", "Throw", "Places you on top of your thrown rock");
   U("throw_spike", "Spiked Boulder", "Throw", "Spawns a Spike on the opposite side of picked-up rocks");
   U("throw_explode", "Demolition Rock", "Throw", "Thrown rock triggers an explosion on every platform impact");
   U("throw_zero_g", "Zero-G Rock", "Throw", "Removes gravity from thrown terrain");
   C("throw_force", "Titan Arm", "Throw", "Increases Throw throw force", 25, "%");
   C("throw_pickup", "Quick Lift", "Throw", "Increases terrain pickup speed", 25, "%");
   R("throw_heavy", "Heavy Hitter", "Throw", "Increases picked-up boulder size without reducing throw distance", 1, 2, 3, "stage", "throw_size_mode");
   R("throw_ricochet", "Ricochet Boulder", "Throw", "Adds high bounce to thrown boulder's first wall hits", 1, 2, 3, "count");
   U("throw_homing", "Homing Boulder", "Throw", "Thrown terrain gains gentle homing toward the nearest enemy");
   U("throw_spin", "They See Me Rollin", "Throw", "Increases thrown rock initial rotation speed by +500%", 500, "%", null);
   U("throw_pebble", "Pebble Toss", "Throw", "Picked-up boulders shrink to minimum possible size", 1, "", "throw_size_mode");

   // ==================== 21. PUSH (11) ====================
   C("push_force", "Bulldozer", "Push", "Increases Push push force", 30, "%");
   C("push_accel", "Quick Push", "Push", "Increases Push acceleration without exceeding top speed", 20, "%");
   C("push_turn", "Tight Grip", "Push", "Increases Push turning control and reduces drift", 20, "%");
   C("push_no_rot", "Gyro Stabilizer", "Push", "Reduces rotation of pushed terrain", 20, "%");
   U("push_shrink", "Gorilla Grip", "Push", "Shrinks pushed platform to minimum size");
   U("push_invinc", "Astral Push", "Push", "Invulnerable for up to 5s duration while pushing (Push continues after); +100% cooldown", 5, 100, "s", null);
   U("push_multitask", "Multitask", "Push", "Your other ability cooldowns still advance while using Push");
   U("push_steamroller", "Steamroller", "Push", "Pushing terrain for at least 1s makes it lethal to other players on touch", 1, "s", null);
   U("push_saucer", "Pocket Saucer", "Push", "Use Push mid-air to create and push a temporary platform (releasing deletes it)");
   U("push_maglock", "Mag-Lock", "Push", "Enemies cannot jump off a platform you are pushing");
   U("push_precision", "Precision Drive", "Push", "Full platform control: zero rotation, instant max speed, stop, and 8-way turning");

   // ==================== 22. TESLA COIL (6) ====================
   C("tesla_cd", "Tesla Cooldown", "Tesla Coil", "Reduces Tesla Coil cooldown", -20, "%");
   R("tesla_extra", "Tesla Grid", "Tesla Coil", "Increases maximum coils connected in a closed electricity loop", 1, 2, 3, "count");
   U("tesla_self_coil", "Living Conduit", "Tesla Coil", "You become a coil (immune to own Tesla; 1 fewer placed coil, forming a loop with coils)", 1, "count", "tesla_self_mode");
   U("tesla_mobile", "Mobile Coils", "Tesla Coil", "Placed Tesla Coils slowly orbit clockwise around their platform");
   R("tesla_turret", "Arc Turret", "Tesla Coil", "Coils fire lightning bolts at nearby enemies (T2: 2/s, T3: 2x range)", 1, 2, 3, "count");
   U("tesla_portal", "Tesla Portal", "Tesla Coil", "Touching your own electricity teleports you to the connected Tesla Coil's ground", 1, "", "tesla_self_mode");

   // ==================== 23. MINE (10) ====================
   C("mine_exp_size", "Mine Blast", "Mine", "Increases Mine explosion area", 35, "%");
   C("mine_size", "Mega Mine", "Mine", "Increases Mine size", 1, "stage");
   C("mine_cd", "Mine Cooldown", "Mine", "Reduces Mine cooldown", -20, "%");
   C("mine_fuse", "Relentless Chase", "Mine", "Increases Mine fuse time after detecting an enemy", 30, "%");
   C("mine_speed", "Turbo Mine", "Mine", "Increases Mine chase speed after detecting an enemy", 30, "%");
   C("mine_range", "Wide Radar", "Mine", "Increases Mine detection range", 30, "%");
   R("mine_stealth", "Stealth Mines", "Mine", "Reduces Mine opacity (20% / 10% / 0% for everyone)", 20, 10, 0, "%");
   U("mine_wander", "Wandering Mines", "Mine", "Mines float freely, wander 3x faster randomly, and can travel off-screen", 1, "", "mine_move");
   U("mine_homing", "Stalker Mines", "Mine", "Mines float freely with homing toward the nearest enemy", 1, "", "mine_move");
   U("mine_launcher", "Mine Launcher", "Mine", "Launches Mines toward your cursor when placed");

   // ==================== 24. TELEPORT (8) ====================
   C("tp_cd", "Teleport Cooldown", "Teleport", "Reduces Teleport cooldown", -20, "%");
   C("tp_size", "Wide Portal", "Teleport", "Increases Teleport portal radius", 1, "stage");
   U("tp_mine", "Parting Gift", "Teleport", "Leaves an armed Mine behind when teleporting");
   U("tp_no_self", "Remote Swap", "Teleport", "Swaps targets between portals without moving you");
   U("tp_terrain", "World Shifter", "Teleport", "Allows Teleport to swap terrain inside its radius");
   U("tp_refresh", "Temporal Reset", "Teleport", "Resets all other weapon cooldowns on teleport");
   U("tp_safety", "Emergency Recall", "Teleport", "Automatically recalls you to your marker before dying out of bounds");
   U("tp_echo", "Portal Echo", "Teleport", "Ranged weapons also fire from your placed Teleport marker");

   // ==================== 25. DRILL (8) ====================
   C("drill_cd", "Drill Cooldown", "Drill", "Reduces Drill cooldown", -20, "%");
   C("drill_init_speed", "Turbo Bore", "Drill", "Increases initial Drill speed", 20, "%");
   C("drill_turn", "Sharp Bore", "Drill", "Increases Drill turn speed (-20% turn radius)", 20, "%");
   R("drill_accel", "Deep Accel", "Drill", "Increases Drill acceleration", 20, 40, 60, "%");
   U("drill_air_decel", "Sky Skimmer", "Drill", "Drill through air with negative acceleration", 1, "", "drill_air");
   U("drill_air_invert", "Sky Drill", "Drill", "Drill through air as terrain (touching terrain kills you; max 15s duration)", 15, "s", "drill_air");
   R("drill_burst", "Bore Dash", "Drill", "Bursts straight toward cursor for half screen height at high speed before normal drilling", 50, 100, 150, "%");
   R("drill_whirlwind", "Whirlwind", "Drill", "Pulls nearby enemies toward you while drilling", 100, 160, 220, "%");

   // ==================== 26. GRAPPLING HOOK (9) ====================
   C("hook_cd", "Hook Cooldown", "Grappling Hook", "Reduces Grappling Hook cooldown", -20, "%");
   C("hook_speed", "Fast Hook", "Grappling Hook", "Increases Hook projectile speed", 20, "%");
   C("hook_short", "Short Leash", "Grappling Hook", "Reduces Hook rope length when attached to an enemy", -20, "%");
   U("hook_zip_enemy", "Winch Pull", "Grappling Hook", "Hooking an enemy rapidly zips them to your position");
   U("hook_zip_self", "Zip Line", "Grappling Hook", "Hooking terrain rapidly zips you to the hook point");
   U("hook_unbreakable", "Iron Chain", "Grappling Hook", "Enemies cannot break Hook via stretch, jump, or abilities");
   U("hook_silence", "Null Tether", "Grappling Hook", "Hooked enemies cannot use abilities");
   U("hook_swap", "Anchor Swap", "Grappling Hook", "Hooking an enemy immediately swaps positions with them");
   R("hook_slow", "Weighted Tether", "Grappling Hook", "Slows hooked enemies while attached and for 2s duration after release", 50, 65, 80, "%");

   // ==================== 27. BEAM (13) ====================
   C("beam_width", "Wide Beam", "Beam", "Increases Beam width", 25, "%");
   C("beam_cd", "Beam Cooldown", "Beam", "Reduces Beam cooldown", -20, "%");
   C("beam_channel", "Quick Charge", "Beam", "Increases Beam channeling speed", 25, "%");
   C("beam_turn", "Fast Swivel", "Beam", "Increases Beam turn speed", 25, "%");
   C("beam_duration", "Sustained Beam", "Beam", "Increases Beam firing duration", 20, "%");
   R("beam_heavy_push", "Siege Beam", "Beam", "Increases terrain push force; aim locks once channeling starts", 100, 200, 300, "%");
   R("beam_air_move", "Hover Beam", "Beam", "Allows slow air movement while channeling and firing", 20, 40, 60, "%");
   R("beam_terrain_bounce", "Prism Beam", "Beam", "Beam ricochet bounces off terrain", 1, 2, 3, "count");
   U("beam_edge_wrap", "Portal Beam", "Beam", "Beam wraps through screen edges to the opposite side", 4, "count", "beam_edge");
   R("beam_edge_bounce", "Mirror Arena", "Beam", "Beam ricochet bounces off screen edges", 1, 2, 3, "count", "beam_edge");
   U("beam_pull", "Tractor Beam", "Beam", "Reverses terrain push force into pull force (+50% force)", 50, "%", null);
   U("beam_permanent", "Tectonic Beam", "Beam", "Permanently displaces terrain (-85% push force)", -85, "%", null);
   U("beam_safe", "Refraction Shield", "Beam", "You cannot die to your own Beam");

   // ==================== 28. DUPLICATOR (9) ====================
   C("dupe_cd", "Duplicator Cooldown", "Duplicator", "Reduces Duplicator cooldown", -20, "%");
   C("dupe_terrain_speed", "Rapid Clone", "Duplicator", "Increases terrain duplication speed", 30, "%");
   R("dupe_surface_bounce", "Surface Ricochet", "Duplicator", "Ray ricochet bounces off surfaces, duplicating hit surfaces too", 1, 2, 3, "count");
   R("dupe_cap", "Extra Copy", "Duplicator", "Increases maximum duplicated Platforms allowed on screen", 1, 2, 3, "count");
   U("dupe_keep_weapons", "Armed Clones", "Duplicator", "Duplicated player clones keep all their weapons");
   R("dupe_extra_proj", "Mass Duplication", "Duplicator", "Duplicates additional projectiles (+2 per tier)", 2, 4, 6, "count");
   U("dupe_homing", "Seeking Copies", "Duplicator", "Duplicated projectiles gain homing toward enemies");
   U("dupe_lethal", "Lethal Clone", "Duplicator", "Your duplicated terrain kills enemies on touch");
   U("dupe_phylactery", "Terrestrial Phylactery", "Duplicator", "Invulnerable to 1 hit on your own duplicated terrain (destroys it and grants 1s invulnerable)", 1, "s", null);

   // ==================== 29. MAGNET GUN (9) ====================
   C("magnet_cd", "Magnet Cooldown", "Magnet Gun", "Reduces Magnet Gun cooldown", -20, "%");
   C("magnet_throw", "Rail Throw", "Magnet Gun", "Increases Magnet throw force", 30, "%");
   C("magnet_pull", "Strong Pull", "Magnet Gun", "Increases Magnet pull force", 30, "%");
   R("magnet_surge", "Magnetic Surge", "Magnet Gun", "Move forward accelerating while holding Magnet (cap 2x speed)", 20, 45, 70, "%");
   R("magnet_dupe", "Split Launcher", "Magnet Gun", "Duplicates caught projectiles when firing (+1 copy per tier)", 1, 2, 3, "count");
   C("magnet_range", "Long Reach", "Magnet Gun", "Increases Magnet pull range", 25, "%");
   U("magnet_ripper", "Platform Ripper", "Magnet Gun", "Pull and fling small platforms and boulders at double throw force", 100, "%", null);
   R("magnet_supercharge", "Supercharge Catch", "Magnet Gun", "Caught projectiles gain size stages and +50% speed when fired", 1, 2, 3, "stage");
   R("magnet_printer", "Ammo Printer", "Magnet Gun", "While holding a projectile, fires a copy periodically", 1.0, 0.66, 0.33, "s");

   // ==================== DEVIL'S BARGAINS / NEGATIVE PERKS (19) ====================
   Neg("neg_echolocation", "Echolocation", "You see only sonar hits around you and your clones", "All choices next draft are for your chosen weapon (Unique > Rare > Common)", CurseRewardKind.AllChoicesChosenWeaponPrioritized, true, 1, "");
   Neg("neg_flashlight", "Tunnel Vision", "Screen is dark except a flashlight cone aimed toward your cursor", "+1 extra perk choice shown each draft", CurseRewardKind.ExtraOfferSlot, true, 1, "");
   Neg("neg_open_book", "Open Book", "A laser shows your aim to enemies and your cooldowns float above you", "2x chance of Rare & Unique perks", CurseRewardKind.DoubleLuck, false, 1, "");
   Neg("neg_butter_slime", "Butter Slime", "Very low friction - slide with momentum and struggle to brake", "+1 reroll every round", CurseRewardKind.RerollPerRound, false, 1, "");
   Neg("neg_hot_feet", "Hot Feet", "Staying still on a surface for >1.5s launches you upward in smoke", "2x chance of Rare & Unique perks", CurseRewardKind.DoubleLuck, false, 1.5, "s");
   Neg("neg_pogo", "Pogo Bopl", "Touching any surface automatically bounces you into a short hop", "1 guaranteed Rare/Unique for a random weapon next draft + no weapons", CurseRewardKind.GuaranteedWeaponRareNoWeapons, false, 1, "");
   Neg("neg_proj_magnet", "Projectile Magnet", "Enemy projectiles and items within range curve gently toward you", "+1 extra perk choice shown each draft", CurseRewardKind.ExtraOfferSlot, false, 1, "");
   Neg("neg_overheated", "Overheated", "Any ability off cooldown for >3s automatically fires toward your aim", "+1 reroll every round", CurseRewardKind.RerollPerRound, false, 3.0, "s");
   Neg("neg_no_repeat", "Variety Act", "Cannot use the same ability twice in a row (must activate another)", "2x chance of Rare & Unique perks", CurseRewardKind.DoubleLuck, false, 1, "");
   Neg("neg_shuffled_deck", "Shuffled Deck", "Every 4s, your abilities scramble across buttons 1/2/3", "Select +1 additional perk from available cards each draft", CurseRewardKind.ExtraPick, false, 4.0, "s");
   Neg("neg_ticking_fuse", "Ticking Fuse", "A 15s bomb ticks above you - get a kill before 0 or explode", "+1 extra perk choice & no weapons in draft", CurseRewardKind.ExtraOfferAndNoWeapons, false, 15.0, "s");
   Neg("neg_phantom_clone", "Phantom Clone", "A hallucination clone roams platforms and fires fake weapons on your screen", "Select +1 additional perk from available cards each draft", CurseRewardKind.ExtraPick, true, 1, "");
   Neg("neg_reverse_move", "Mirror Brain", "Movement inputs are reversed", "2x chance of Rare & Unique perks", CurseRewardKind.DoubleLuck, false, 1, "");
   Neg("neg_other_pov", "Out of Body", "Camera smoothly follows another player's POV instead of your view", "+1 extra perk choice shown each draft", CurseRewardKind.ExtraOfferSlot, true, 1, "");
   Neg("neg_poison_trail", "Toxic Wake", "Your slime trail turns red and lethal to you after 4s for the whole round", "1 guaranteed Rare/Unique for a random weapon next draft", CurseRewardKind.GuaranteedWeaponRareNext, false, 4.0, "s");
   Neg("neg_blind_hud", "Blindfolded", "You cannot see your abilities or cooldowns during the round", "2x Rare/Unique luck & +1 reroll every round", CurseRewardKind.DoubleLuckAndReroll, false, 1, "");
   Neg("neg_curse_extend", "Soul Debt", "Increases the duration of all other negative perks by +2 rounds", "+1 Dark Temptation level (if max: +1 choice & no weapons)", CurseRewardKind.DarkPactOrOfferNoWeapons, false, 2, "count");
   Neg("neg_tiny_start", "Bite-Sized", "You start each round at minimum size", "Eating a player guarantees 1 Rare/Unique card on your next draft", CurseRewardKind.GuaranteedRareOnEat, false, 1, "");
   Neg("neg_forced_ability", "Simon Says", "A random ability is circled every 10s - only that ability can be used", "1 guaranteed Rare/Unique for a random weapon next draft", CurseRewardKind.GuaranteedWeaponRareNext, false, 10.0, "s");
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
