using System;
using System.Collections.Generic;
using System.Linq;
using BoplDraft;

public static class CoreTests {
 static int checks = 0;
 static void Check(bool test, string name) { checks++; if (!test) throw new Exception("FAILED: " + name); }

 static List<WeaponDef> Weapons() {
  string[] names = {
   "Dash","Grenade","Bow","Engine","Blink Gun","Gust","Growth Ray","Rock","Missile","Spike",
   "Time Stop","Smoke","Platform","Revival","Roll","Shrink Ray","Black Hole","Invisibility",
   "Meteor","Throw","Push","Tesla Coil","Mine","Teleport","Drill","Grappling Hook","Beam","Duplicator","Magnet Gun"
  };
  string[] attack = { "Rock", "Bow", "Grenade", "Missile", "Roll", "Drill", "Beam", "Black Hole", "Meteor", "Mine", "Throw" };
  return names.Select(n => new WeaponDef(n, n, attack.Contains(n))).ToList();
 }

 static string Keys(List<Card> a) { return String.Join(",", a.Select(c => c.Key).ToArray()); }

 static void ValidateOffer(Engine e, Build b, List<Card> offers, bool initial) {
  int maxAllowed = initial ? DraftConfig.Settings.OfferCount : (DraftConfig.Settings.OfferCount + b.ExtraOfferSlots() + 1);
  Check(offers.Count <= maxAllowed, "offer max count (" + offers.Count + " <= " + maxAllowed + ")");
  Check(offers.Select(x => x.Key).Distinct().Count() == offers.Count, "no duplicate cards in offer");
  if (initial) {
   Check(offers.Count == DraftConfig.Settings.OfferCount, "initial offer exact 3");
   Check(offers.All(c => c.Kind == Kind.Weapon), "initial weapons only");
   Check(offers.Any(c => e.Weapons.Any(w => w.Id == c.Id && w.Offensive)), "offensive starter present");
  } else {
   var groupsInOffer = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   int cursesInOffer = 0;
   int weaponsInOffer = 0;
   foreach (var c in offers) {
    if (c.Kind == Kind.Perk) {
     var p = Catalog.Perk(c.Id);
     Check(p != null && b.Eligible(p), "eligible perk " + c.Id);
     if (p.IsNegative) {
      cursesInOffer++;
      Check(!p.ClientOnly || e.AllowClientSidedCurses, "no client-only curse when disabled");
     }
     if (!String.IsNullOrEmpty(p.ExclusiveGroup)) {
      Check(groupsInOffer.Add(p.ExclusiveGroup), "no mutually exclusive pair in same offer: " + p.ExclusiveGroup);
     }
    } else {
     weaponsInOffer++;
     Check(b.MaxWeaponSlots > 0, "no weapon offered when 0 slots");
     Check(!b.Equipped(c.Id), "no already-owned weapon offered");
    }
   }
   Check(cursesInOffer <= 1, "at most 1 Devil's Bargain bonus card per offer");
   if (b.MaxWeaponSlots > 0 && b.Weapons.Count >= b.MaxWeaponSlots) {
    Check(weaponsInOffer <= 1, "at most 1 weapon card per offer when all weapon slots filled (got " + weaponsInOffer + ")");
   }
  }
 }

 public static int Main() {
  try {
   DraftConfig.ResetAllToDefaults();
   var weapons = Weapons();
   Check(weapons.Count == 29, "roster count 29");
   Check(Catalog.Perks.Count == 307, "catalog count 307 (got " + Catalog.Perks.Count + ")");
   Check(Catalog.Perk("gen_scavenger") == null, "Scavenger removed");
   Check(Catalog.Perk("time_rewind") == null, "Temporal Anchor removed");
   Check(Catalog.Perk("push_slow") == null, "Sticky Push removed");
   Check(Catalog.Perk("tesla_rod") == null, "Lightning Rod removed");
   Check(Catalog.Perk("push_shrink").Name == "Gorilla Grip", "Crushing Grip renamed to Gorilla Grip");
   Check(Catalog.Perk("spike_boomerang").Name == "Parting Shot", "Boomerang Spike renamed to Parting Shot");
   Check(String.IsNullOrEmpty(Catalog.Perk("tesla_extra").ExclusiveGroup) && Catalog.Perk("tesla_self_coil").ExclusiveGroup == "tesla_self_mode" && Catalog.Perk("tesla_portal").ExclusiveGroup == "tesla_self_mode", "Living Conduit & Tesla Portal mutually exclusive, both compatible with Tesla Grid");
   // Verify new batch of 41 perks & exclusivities
   Check(Catalog.Perk("grenade_larpa") != null && Math.Abs(Catalog.Perk("grenade_larpa").Val(0) - 1.0) < 1e-6 && Math.Abs(Catalog.Perk("grenade_larpa").Val(2) - 0.25) < 1e-6, "grenade_larpa tiers");
   Check(Catalog.Perk("bow_barrage") != null && Math.Abs(Catalog.Perk("bow_barrage").Val(2) - 3.0) < 1e-6, "bow_barrage tiers");
   Check(Catalog.Perk("gust_cannon") != null && Math.Abs(Catalog.Perk("gust_cannon").Val(0) - 100.0) < 1e-6 && Math.Abs(Catalog.Perk("gust_cannon").Val(2) - 300.0) < 1e-6, "gust_cannon tiers");
   Check(Catalog.Perk("revive_clone_gen") != null && Math.Abs(Catalog.Perk("revive_clone_gen").Val(0) - 15.0) < 1e-6 && Math.Abs(Catalog.Perk("revive_clone_gen").Val(2) - 5.0) < 1e-6, "revive_clone_gen tiers");
   Check(Catalog.Perk("roll_hover") != null && Math.Abs(Catalog.Perk("roll_hover").Val(0) - 40.0) < 1e-6 && Math.Abs(Catalog.Perk("roll_hover").Val(2) - 100.0) < 1e-6, "roll_hover tiers");
   Check(Catalog.Perk("hook_slow") != null && Math.Abs(Catalog.Perk("hook_slow").Val(0) - 50.0) < 1e-6 && Math.Abs(Catalog.Perk("hook_slow").Val(2) - 80.0) < 1e-6, "hook_slow tiers");
   Check(Catalog.Perk("magnet_printer") != null && Math.Abs(Catalog.Perk("magnet_printer").Val(0) - 1.0) < 1e-6 && Math.Abs(Catalog.Perk("magnet_printer").Val(2) - 0.33) < 1e-6, "magnet_printer tiers");
   Check(PerkFormatting.Colorize("Reduces cooldown and explosion area").Contains("<color="), "PerkFormatting colorizes keywords");
   Check(Math.Abs(Catalog.Perk("invis_speed").Val(0) - 40.0) < 1e-6 && Math.Abs(Catalog.Perk("invis_speed").Val(1) - 80.0) < 1e-6 && Math.Abs(Catalog.Perk("invis_speed").Val(2) - 120.0) < 1e-6, "Phantom Sprint 40/80/120");
   Check(Catalog.Perks.Count(p => p.IsNegative) == 19, "19 Devil's Bargain negative perks");
   Check(Catalog.Perks.Count(p => p.IsNegative && p.ClientOnly) == 4, "4 client-sided curses");
   Check(Math.Abs(Catalog.Perk("neg_shuffled_deck").Val(0) - 4.0) < 1e-6, "Shuffled Deck interval 4s");
   Check(Math.Abs(Catalog.Perk("neg_ticking_fuse").Val(0) - 15.0) < 1e-6, "Ticking Fuse timer 15s");
   Check(Catalog.Perk("gen_dark_pact") != null && Catalog.Perk("gen_dark_pact").Rarity == Rarity.Rare && Math.Abs(Catalog.Perk("gen_dark_pact").Val(0) - 20.0) < 1e-6 && Math.Abs(Catalog.Perk("gen_dark_pact").Val(2) - 60.0) < 1e-6, "gen_dark_pact tiers 20/40/60");
   Check(Catalog.Perks.Select(p => p.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Catalog.Perks.Count, "all perk IDs unique");
   Check(Catalog.Perk("tesla_invisible") == null, "invisible tesla removed");
   Check(Catalog.Perk("tp_duplicate") == null, "teleport duplicate removed");
   // Verify new batch of 29 perks & values
   Check(Catalog.Perk("gen_fast_anim") != null && Math.Abs(Catalog.Perk("gen_fast_anim").Val(0) - (-25.0)) < 1e-6 && Math.Abs(Catalog.Perk("gen_fast_anim").Val(2) - (-100.0)) < 1e-6, "gen_fast_anim tiers");
   Check(Catalog.Perk("revive_grace") != null && Math.Abs(Catalog.Perk("revive_grace").Val(0) - 2.0) < 1e-6 && Math.Abs(Catalog.Perk("revive_grace").Val(2) - 6.0) < 1e-6, "revive_grace tiers");
   Check(Catalog.Perk("shrink_mega") != null && Math.Abs(Catalog.Perk("shrink_mega").Val(0) - 80.0) < 1e-6 && Math.Abs(Catalog.Perk("shrink_mega").Val(2) - 100.0) < 1e-6, "shrink_mega tiers");
   Check(Catalog.Perk("bh_disco") != null && Math.Abs(Catalog.Perk("bh_disco").Val(0) - 45.0) < 1e-6 && Math.Abs(Catalog.Perk("bh_disco").Val(2) - 180.0) < 1e-6, "bh_disco tiers");
   Check(Catalog.Perk("time_keep_charge") != null && Math.Abs(Catalog.Perk("time_keep_charge").Val(0) - 5.0) < 1e-6 && Math.Abs(Catalog.Perk("time_keep_charge").Val(2) - 2.0) < 1e-6, "time_keep_charge tiers");
   Check(Catalog.Perk("blink_silence") != null && Math.Abs(Catalog.Perk("blink_silence").Val(0) - 3.0) < 1e-6 && Math.Abs(Catalog.Perk("blink_silence").Val(2) - 7.0) < 1e-6, "blink_silence tiers");
   Check(Catalog.Perk("blink_root") != null && Math.Abs(Catalog.Perk("blink_root").Val(0) - 2.0) < 1e-6 && Math.Abs(Catalog.Perk("blink_root").Val(2) - 4.0) < 1e-6, "blink_root tiers");
   Check(Catalog.Perk("meteor_fireball") != null && Math.Abs(Catalog.Perk("meteor_fireball").Val(0) - 100.0) < 1e-6 && Math.Abs(Catalog.Perk("meteor_fireball").Val(2) - 160.0) < 1e-6, "meteor_fireball tiers");
   Check(Catalog.Perk("grenade_knockback") != null && Math.Abs(Catalog.Perk("grenade_knockback").Val(0) - 100.0) < 1e-6 && Math.Abs(Catalog.Perk("grenade_knockback").Val(2) - 300.0) < 1e-6, "grenade_knockback tiers");
   Check(Catalog.Perk("throw_spin") != null && Math.Abs(Catalog.Perk("throw_spin").Val(0) - 500.0) < 1e-6, "throw_spin value");
   Check(Catalog.Perk("rock_panic") != null && Math.Abs(Catalog.Perk("rock_panic").Val(0) - 2.0) < 1e-6, "rock_panic value");

   foreach (var w in weapons) {
    Check(Catalog.Perks.Count(p => p.Weapon == w.Id) >= 3, "at least 3 perks for " + w.Id);
   }
   foreach (var p in Catalog.Perks) {
    Check(p.Weapon == null || weapons.Any(w => w.Id == p.Weapon), "valid weapon for " + p.Id);
    if (p.Rarity == Rarity.Common) Check(p.EffectiveMaxTier() == int.MaxValue, "common infinite " + p.Id);
    else if (p.Rarity == Rarity.Rare) Check(p.EffectiveMaxTier() == 3, "rare 3 tiers " + p.Id);
    else Check(p.EffectiveMaxTier() == 1, "unique 1 tier " + p.Id);
   }

   // Test reroll economy (start 1, +1 every 2 losses, max 5) & 2v2 team support
   var teamEng = new Engine(weapons, Catalog.Perks, 42, 10);
   var p1 = teamEng.Add(1, 0); var p2 = teamEng.Add(2, 0);
   var p3 = teamEng.Add(3, 1); var p4 = teamEng.Add(4, 1);
   Check(p1.Credits == 1 && p2.Credits == 1 && p3.Credits == 1 && p4.Credits == 1, "start with 1 reroll");
   teamEng.EndRound(0); // Team 1 loses (1 loss)
   Check(p3.Losses == 1 && p4.Losses == 1 && p3.Credits == 1 && p4.Credits == 1, "1 loss -> no reroll yet");
   teamEng.EndRound(0); // Team 1 loses (2 losses -> +1 reroll!)
   Check(p3.Losses == 2 && p4.Losses == 2 && p3.Credits == 2 && p4.Credits == 2, "2 losses -> +1 reroll for both teammates");
   Check(p1.Credits == 1 && p2.Credits == 1, "winners gain no rerolls");
   for (int k = 0; k < 20; k++) teamEng.EndRound(0);
   Check(p3.Credits == 5 && p4.Credits == 5, "rerolls capped at 5");

   // Test infinite Common tiers (uncapped perks), 100% cooldown cap, max weapon size cap, & Time Stop +50% Fast Channel
   Check(Math.Abs(Catalog.Perk("time_channel").Val(0) - 50.0) < 1e-6, "time_channel is +50% per tier");
   teamEng.Choose(p1, new Card(Kind.Weapon, "Bow"));
   for (int lvl = 1; lvl <= 7; lvl++) {
    Check(teamEng.Choose(p1, new Card(Kind.Perk, "bow_speed")), "infinite common pick " + lvl);
    Check(p1.Level("bow_speed") == lvl, "common level " + lvl);
   }
   for (int lvl = 1; lvl <= 5; lvl++) {
    Check(teamEng.Choose(p1, new Card(Kind.Perk, "bow_cd")), "cooldown pick " + lvl);
   }
   Check(!p1.Eligible(Catalog.Perk("bow_cd")), "cooldown perk stops being offered at 100% reduction");
   for (int lvl = 1; lvl <= 5; lvl++) {
    Check(teamEng.Choose(p1, new Card(Kind.Perk, "bow_size")), "size pick " + lvl);
   }
   Check(!p1.Eligible(Catalog.Perk("bow_size")), "weapon size perk stops being offered at max scale 3.0");
   var invisTestEng = new Engine(weapons, Catalog.Perks, 99, 10);
   var ip = invisTestEng.Add(1, 0);
   invisTestEng.Choose(ip, new Card(Kind.Weapon, "Invisibility"));
   invisTestEng.Choose(ip, new Card(Kind.Perk, "invis_invinc"));
   for (int lvl = 1; lvl <= 4; lvl++) Check(invisTestEng.Choose(ip, new Card(Kind.Perk, "invis_cd")), "invis_cd pick " + lvl);
   Check(!ip.Eligible(Catalog.Perk("invis_cd")), "invis_cd stops at 80% cap with Ethereal Form");
   Check(Math.Abs(PerkMath.ReductionMul(Catalog.Perk("bow_cd").ValueAtLevel(5), 0.0) - 0.0) < 1e-9, "5x -20% = 0");
   double cross = PerkMath.Combine(PerkMath.ReductionMul(-40, 0.0), PerkMath.ReductionMul(-80, 0.0));
   Check(Math.Abs(cross - 0.12) < 1e-9, "multiplicative cross-perk stacking (-40% * -80% = 0.12)");

   // Test mutual exclusivity permanently locks out partner
   Check(teamEng.Choose(p1, new Card(Kind.Perk, "gen_size_up")), "pick Giant Start");
   Check(!p1.Eligible(Catalog.Perk("gen_size_down")), "Tiny Start excluded permanently");
   Check(teamEng.Choose(p1, new Card(Kind.Perk, "bow_stuck_lethal")), "pick Lethal Thorns");
   Check(!p1.Eligible(Catalog.Perk("bow_ricochet")), "Ricochet Arrows excluded permanently");
   var exclEng = new Engine(weapons, Catalog.Perks, 123, 10);
   var ep = exclEng.Add(1, 0);
   exclEng.Choose(ep, new Card(Kind.Weapon, "Dash"));
   exclEng.Choose(ep, new Card(Kind.Weapon, "Meteor"));
   Check(exclEng.Choose(ep, new Card(Kind.Perk, "dash_infinite")), "pick Mach Speed");
   Check(!ep.Eligible(Catalog.Perk("dash_phase")), "Phase Dash excluded by Mach Speed");
   Check(!ep.Eligible(Catalog.Perk("dash_length")), "Longer Dash hidden once Mach Speed owned");
   Check(exclEng.Choose(ep, new Card(Kind.Perk, "meteor_bounce")), "pick Shatter Bounce");
   Check(!ep.Eligible(Catalog.Perk("meteor_spike")), "Tectonic Spike excluded by Shatter Bounce");
   var excl2 = new Engine(weapons, Catalog.Perks, 456, 10);
   var ep2 = excl2.Add(1, 0);
   excl2.Choose(ep2, new Card(Kind.Weapon, "Rock"));
   excl2.Choose(ep2, new Card(Kind.Weapon, "Black Hole"));
   excl2.Choose(ep2, new Card(Kind.Weapon, "Push"));
   Check(excl2.Choose(ep2, new Card(Kind.Perk, "rock_sticky")), "pick Adhesive Boulder");
   Check(!ep2.Eligible(Catalog.Perk("rock_bounce")), "Pinball Rock excluded by Adhesive Boulder");
   Check(excl2.Choose(ep2, new Card(Kind.Perk, "bh_world_eater")), "pick World Eater");
   Check(!ep2.Eligible(Catalog.Perk("bh_white_hole")), "White Hole excluded by World Eater");
   Check(ep2.Eligible(Catalog.Perk("push_accel")) && ep2.Eligible(Catalog.Perk("push_turn")) && ep2.Eligible(Catalog.Perk("push_no_rot")), "Push control commons eligible before Precision Drive");
   Check(excl2.Choose(ep2, new Card(Kind.Perk, "push_precision")), "pick Precision Drive");
   Check(!ep2.Eligible(Catalog.Perk("push_accel")) && !ep2.Eligible(Catalog.Perk("push_turn")) && !ep2.Eligible(Catalog.Perk("push_no_rot")), "Push control commons hidden once Precision Drive owned");
   var excl3 = new Engine(weapons, Catalog.Perks, 789, 10);
   var ep3 = excl3.Add(1, 0);
   excl3.Choose(ep3, new Card(Kind.Weapon, "Throw"));
   excl3.Choose(ep3, new Card(Kind.Weapon, "Tesla Coil"));
   Check(excl3.Choose(ep3, new Card(Kind.Perk, "throw_pebble")), "pick Pebble Toss");
   Check(!ep3.Eligible(Catalog.Perk("throw_heavy")), "Heavy Hitter excluded by Pebble Toss");
   Check(excl3.Choose(ep3, new Card(Kind.Perk, "tesla_portal")), "pick Tesla Portal");
   Check(!ep3.Eligible(Catalog.Perk("tesla_self_coil")), "Living Conduit excluded by Tesla Portal");
   Check(ep3.Eligible(Catalog.Perk("tesla_extra")), "Tesla Grid compatible with Tesla Portal");

   // Test Focused Loadout (-1 weapon slot right to left, allowing 0 weapons at Tier 3!)
   teamEng.Choose(p1, new Card(Kind.Weapon, "Dash"));
   teamEng.Choose(p1, new Card(Kind.Weapon, "Beam"));
   Check(p1.Weapons.Count == 3 && p1.Weapons[2] == "Beam", "3 weapons equipped");
   Check(teamEng.Choose(p1, new Card(Kind.Perk, "gen_less_slot")), "Focused Loadout T1");
   Check(p1.MaxWeaponSlots == 2 && p1.Weapons.Count == 2 && !p1.Equipped("Beam"), "rightmost Beam removed at T1");
   Check(teamEng.Choose(p1, new Card(Kind.Perk, "gen_less_slot")), "Focused Loadout T2");
   Check(p1.MaxWeaponSlots == 1 && p1.Weapons.Count == 1 && p1.Equipped("Bow"), "only Bow remains at T2");
   Check(teamEng.Choose(p1, new Card(Kind.Perk, "gen_less_slot")), "Focused Loadout T3");
   Check(p1.MaxWeaponSlots == 0 && p1.Weapons.Count == 0, "0 weapons allowed at T3");
   Check(!teamEng.Choose(p1, new Card(Kind.Weapon, "Rock")), "cannot equip weapon at 0 slots");

   // Test INI Config export/import (categorized, units, multi-param Uniques) + legacy CSV fallback & ConfigSync
   string ini = DraftConfig.ExportIni();
   Check(ini.Contains("[Settings]") && ini.Contains("[General]") && ini.Contains("[Dash]") && ini.Contains("[Magnet Gun]"), "INI sections present");
   Check(ini.Contains("gen_move_speed = Enabled:true | Rarity:Common | MaxTier:Infinite | PerTier:+15%"), "INI common format");
   Check(ini.Contains("dash_explosive_trail = Enabled:true | Rarity:Rare | MaxTier:3 | T1:1.5s, T2:1s, T3:0.65s"), "INI rare format");
   Check(ini.Contains("grenade_cluster = Enabled:true | Rarity:Unique | MaxTier:1 | Count:3, MaxRecursion:8"), "INI 2-param unique format");
   Check(ini.Contains("push_invinc = Enabled:true | Rarity:Unique | MaxTier:1 | MaxDuration:5s, CooldownPenalty:+100%"), "INI push_invinc format");
   Check(ini.Contains("bh_disco = Enabled:true | Rarity:Rare | MaxTier:3 | T1:45deg/s, T2:90deg/s, T3:180deg/s"), "INI bh_disco deg/s format");
   Check(ini.Contains("rock_panic = Enabled:true | Rarity:Unique | MaxTier:1 | Value:2x"), "INI rock_panic x format");
   Check(ini.Contains("dash_phase = Enabled:true | Rarity:Unique | MaxTier:1\r\n") || ini.Contains("dash_phase = Enabled:true | Rarity:Unique | MaxTier:1\n"), "INI toggle-only unique format");

   string customIni = ini
    .Replace("Weight3W_Common = 77%", "Weight3W_Common = 50%")
    .Replace("PickRevealSeconds = 1.15s", "PickRevealSeconds = 0.75s")
    .Replace("gen_move_speed = Enabled:true | Rarity:Common | MaxTier:Infinite | PerTier:+15%", "gen_move_speed = Enabled:false | Rarity:Common | MaxTier:Infinite | PerTier:+25%")
    .Replace("dash_explosive_trail = Enabled:true | Rarity:Rare | MaxTier:3 | T1:1.5s, T2:1s, T3:0.65s", "dash_explosive_trail = Enabled:true | Rarity:Rare | MaxTier:3 | T1:1.2s, T2:0.8s, T3:0.4s")
    .Replace("bh_disco = Enabled:true | Rarity:Rare | MaxTier:3 | T1:45deg/s, T2:90deg/s, T3:180deg/s", "bh_disco = Enabled:true | Rarity:Rare | MaxTier:3 | T1:60deg/s, T2:120deg/s, T3:240deg/s")
    .Replace("rock_panic = Enabled:true | Rarity:Unique | MaxTier:1 | Value:2x", "rock_panic = Enabled:true | Rarity:Unique | MaxTier:1 | Value:3x")
    .Replace("grenade_cluster = Enabled:true | Rarity:Unique | MaxTier:1 | Count:3, MaxRecursion:8", "grenade_cluster = Enabled:true | Rarity:Unique | MaxTier:1 | Count:5, MaxRecursion:4")
    .Replace("push_invinc = Enabled:true | Rarity:Unique | MaxTier:1 | MaxDuration:5s, CooldownPenalty:+100%", "push_invinc = Enabled:true | Rarity:Unique | MaxTier:1 | MaxDuration:7s, CooldownPenalty:+150%");
   int iniApplied = DraftConfig.LoadConfigText(customIni);
   Check(iniApplied >= Catalog.Perks.Count + 13, "INI loaded all perks & settings: " + iniApplied);
   Check(!Catalog.Perk("gen_move_speed").Enabled && Math.Abs(Catalog.Perk("gen_move_speed").Val(0) - 25.0) < 1e-6, "INI common override applied");
   Check(Math.Abs(Catalog.Perk("dash_explosive_trail").Val(0) - 1.2) < 1e-6 && Math.Abs(Catalog.Perk("dash_explosive_trail").Val(2) - 0.4) < 1e-6, "INI rare tier override applied");
   Check(Math.Abs(Catalog.Perk("bh_disco").Val(0) - 60.0) < 1e-6 && Math.Abs(Catalog.Perk("bh_disco").Val(2) - 240.0) < 1e-6, "INI bh_disco deg/s override applied");
   Check(Math.Abs(Catalog.Perk("rock_panic").Val(0) - 3.0) < 1e-6, "INI rock_panic x override applied");
   Check(Math.Abs(Catalog.Perk("grenade_cluster").Val(0) - 5.0) < 1e-6 && Math.Abs(Catalog.Perk("grenade_cluster").Val(1) - 4.0) < 1e-6, "INI 2-param unique override applied");
   Check(Math.Abs(Catalog.Perk("push_invinc").Val(0) - 7.0) < 1e-6 && Math.Abs(Catalog.Perk("push_invinc").Val(1) - 150.0) < 1e-6, "INI push_invinc override applied");
   Check(Math.Abs(DraftConfig.Settings.Weight3W_Common - 50.0) < 1e-6 && Math.Abs(DraftConfig.Settings.PickRevealSeconds - 0.75f) < 1e-4, "INI settings override applied");

   byte[] syncBytes = DraftConfig.EncodeConfigSync();
   DraftConfig.ResetAllToDefaults();
   Check(Catalog.Perk("gen_move_speed").Enabled, "reset restores defaults");
   DraftConfig.DecodeConfigSync(syncBytes);
   Check(!Catalog.Perk("gen_move_speed").Enabled && Math.Abs(Catalog.Perk("gen_move_speed").Val(0) - 25.0) < 1e-6, "ConfigSync round-trip");
   Check(Math.Abs(Catalog.Perk("grenade_cluster").Val(0) - 5.0) < 1e-6 && Math.Abs(Catalog.Perk("push_invinc").Val(1) - 150.0) < 1e-6, "ConfigSync multi-param round-trip");

   // Verify legacy CSV auto-detect fallback still works seamlessly
   DraftConfig.ResetAllToDefaults();
   string csv = DraftConfig.ExportCsv();
   Check(csv.Contains("PERK,gen_move_speed") && csv.Contains("CONFIG,Weight3W_Common,77"), "CSV legacy export valid");
   string customCsv = csv.Replace("PERK,gen_move_speed,General,Common,true,0,15,0,0", "PERK,gen_move_speed,General,Common,false,0,25,0,0")
    .Replace("CONFIG,Weight3W_Common,77", "CONFIG,Weight3W_Common,50");
   DraftConfig.LoadConfigText(customCsv);
   Check(!Catalog.Perk("gen_move_speed").Enabled && Math.Abs(Catalog.Perk("gen_move_speed").Val(0) - 25.0) < 1e-6, "Legacy CSV auto-detect override applied");
   Check(Math.Abs(DraftConfig.Settings.Weight3W_Common - 50.0) < 1e-6, "Legacy CSV weight override applied");
   DraftConfig.ResetAllToDefaults();

   // Test latest-round Save & Load round-trip + PerkOrder + Recap Stats + ID/Team remapping
   var saveEng = new Engine(weapons, Catalog.Perks, 777, 12);
   var sa = saveEng.Add(1, 0); var sb = saveEng.Add(3, 2);
   saveEng.Choose(sa, new Card(Kind.Weapon, "Rock"));
   saveEng.Choose(sa, new Card(Kind.Perk, "gen_move_speed"));
   saveEng.Choose(sa, new Card(Kind.Perk, "rock_wrap"));
   saveEng.Choose(sa, new Card(Kind.Perk, "gen_move_speed")); // re-picked -> moves back to top!
   var recency = sa.OrderedPerkIds();
   Check(recency.Count == 2 && recency[0] == "gen_move_speed" && recency[1] == "rock_wrap", "most recent perk on top");
   saveEng.Choose(sb, new Card(Kind.Weapon, "Beam"));
   saveEng.Skip(sb);
   sa.Kills = 4; sa.Deaths = 1; sb.Kills = 1; sb.Deaths = 4;
   saveEng.RecordRoundDuration(14.5f);
   saveEng.EndRound(0);
   saveEng.RecordRoundDuration(9.2f);
   saveEng.EndRound(0);
   saveEng.EndRound(null); // draw!
   Check(saveEng.Draws == 1 && Math.Abs(saveEng.FastestRoundSeconds - 9.2f) < 1e-4f && Math.Abs(saveEng.LongestRoundSeconds - 14.5f) < 1e-4f, "match duration & draw stats");
   string saveTxt = MatchSaveManager.Serialize(saveEng);
   var loaded = MatchSaveManager.Deserialize(saveTxt);
   Check(loaded != null && loaded.Round == 3 && loaded.Goal == 12 && loaded.Scores[0] == 2 && loaded.Draws == 1, "save deserialized with stats");
   // Load into a match with DIFFERENT player ID & team for player 2 (P2 Team 1 instead of P3 Team 2)
   var loadTarget = new Engine(weapons, Catalog.Perks, 1, 10);
   loadTarget.Add(1, 0); loadTarget.Add(2, 1);
   Check(loadTarget.ApplySaveData(loaded), "ApplySaveData succeeded with ID/team remap");
   var loadedRecency = loadTarget.Builds[1].OrderedPerkIds();
   Check(loadTarget.Rounds == 3 && loadTarget.Draws == 1 && Math.Abs(loadTarget.FastestRoundSeconds - 9.2f) < 1e-3f, "loaded match stats");
   Check(loadTarget.Builds[1].Equipped("Rock") && loadTarget.Builds[1].Level("rock_wrap") == 1 && loadTarget.Builds[1].Kills == 4, "loaded P1 state matches");
   Check(loadTarget.Builds[2].Equipped("Beam") && loadTarget.Builds[2].Credits == 2 && loadTarget.Builds[2].SkipsUsed == 1 && loadTarget.Builds[2].Deaths == 4, "loaded remapped P2 state matches");
   Check(loadTarget.Score(0) == 2 && loadTarget.Score(1) == 0, "loaded remapped team scores match");
   Check(loadedRecency.Count == 2 && loadedRecency[0] == "gen_move_speed" && loadedRecency[1] == "rock_wrap", "save/load preserves recency order");

   // Fuzz 600 randomized matches validating offers, exclusivity, rarity distribution, weapon-unique visibility, and slots
   var r = new Random(123456);
   int drafts = 0, offersTotal = 0, commonHits = 0, rareHits = 0, uniqueHits = 0, uniqueWeaponHits = 0, weaponHits = 0, curseHits = 0;
   for (int seed = 1; seed <= 600; seed++) {
    var e = new Engine(weapons, Catalog.Perks, seed, 10);
    var e2 = new Engine(weapons, Catalog.Perks, seed, 10);
    var b1 = e.Add(1, 0); var b2 = e2.Add(1, 0);
    var init = e.Offer(b1, true);
    Check(Keys(init) == Keys(e2.Offer(b2, true)), "seed reproducibility");
    ValidateOffer(e, b1, init, true);
    e.Choose(b1, init[r.Next(init.Count)]);
    for (int round = 0; round < 16; round++) {
     var cards = e.Offer(b1, false);
     ValidateOffer(e, b1, cards, false);
     drafts++;
     foreach (var c in cards) {
      offersTotal++;
      if (c.Kind == Kind.Weapon) weaponHits++;
      else {
       var pd = Catalog.Perk(c.Id);
       if (pd.Rarity == Rarity.Common) commonHits++;
       else if (pd.Rarity == Rarity.Rare) rareHits++;
       else if (pd.Rarity == Rarity.Curse) curseHits++;
       else {
        uniqueHits++;
        if (pd.Weapon != null) uniqueWeaponHits++;
       }
      }
     }
     if (cards.Count > 0) Check(e.Choose(b1, cards[r.Next(cards.Count)], 0), "choose valid");
    }
   }
   Check(commonHits > offersTotal * 0.50 && rareHits > 0 && uniqueHits > 0 && weaponHits > 0 && curseHits > 0, "rarity & curse distribution sanity (curses=" + curseHits + ")");
   Check(uniqueWeaponHits > uniqueHits * 0.60, "unique weapon perks appear at strong share of unique rolls (" + uniqueWeaponHits + "/" + uniqueHits + ")");

   // Online protocol v2 framing, hover packet, and snapshot with >255 Common level
   var orderedWeapons = weapons.OrderBy(w => w.Id, StringComparer.Ordinal).ToList();
   for (int len = 0; len <= 120; len++) {
    byte[] payload = new byte[len];
    byte[] framed = DraftProtocol.Frame(DraftMsgType.DraftState, payload);
    Check(!DraftProtocol.IsVanillaSize(framed.Length), "avoids vanilla size " + framed.Length);
    DraftMsgType t; byte[] outP;
    Check(DraftProtocol.TryUnframe(framed, framed.Length, out t, out outP) && outP.Length == len, "unframe " + len);
   }
   var hovIn = new HoverPacket { MatchId = 42, StateSeq = 9, HoveredIndex = 2 };
   var hovOut = DraftProtocol.DecodeHover(DraftProtocol.EncodeHover(hovIn));
   Check(hovOut.MatchId == 42 && hovOut.StateSeq == 9 && hovOut.HoveredIndex == 2, "hover packet round-trip");

   var highEng = new Engine(weapons, Catalog.Perks, 99, 15);
   var hb = highEng.Add(1, 0);
   hb.Weapons.Add("Bow");
   hb.Levels["bow_cd"] = 2; hb.RecordPerkPicked("bow_cd");
   hb.Levels["bow_speed"] = 300; hb.RecordPerkPicked("bow_speed"); // > byte.MaxValue & most recent!
   hb.Losses = 7; hb.Credits = 4; hb.Kills = 9; hb.Deaths = 3; hb.RerollsUsed = 2; hb.SkipsUsed = 1;
   highEng.Draws = 2; highEng.RecordRoundDuration(8.5f);
   var snapIn = DraftSnapshot.Capture(highEng, 999, 5, DraftPhase.Reveal, 1, new[] { 2 }, new[] { new Card(Kind.Perk, "bow_speed") }, "msg", 0x02, 0, 0, false);
   var snapOut = DraftProtocol.DecodeSnapshot(DraftProtocol.EncodeSnapshot(snapIn, orderedWeapons), orderedWeapons);
   Check(snapOut.Phase == DraftPhase.Reveal && snapOut.PickedIndex == 0 && snapOut.HoveredIndex == 0, "reveal & hover snapshot fields");
   Check(snapOut.Draws == 2 && Math.Abs(snapOut.FastestRoundSeconds - 8.5f) < 1e-4f, "snapshot recap match stats preserved");
   Check(snapOut.Builds[0].Levels["bow_speed"] == 300 && snapOut.Builds[0].Losses == 7 && snapOut.Builds[0].Kills == 9 && snapOut.Builds[0].SkipsUsed == 1, "ushort level, losses, and recap stats preserved");
   Check(snapOut.Builds[0].PerkOrder.Count == 2 && snapOut.Builds[0].PerkOrder[0] == "bow_speed" && snapOut.Builds[0].PerkOrder[1] == "bow_cd", "network snapshot preserves perk recency order");
   var srIn = new StartRoundPacket { MatchId = 999, RoundNumber = 4, LevelIndex = 3, FrameBufferSize = 8, SimSeed = 12345u, IsRestart = true, Snapshot = snapIn };
   var srOut = DraftProtocol.DecodeStartRound(DraftProtocol.EncodeStartRound(srIn, orderedWeapons), orderedWeapons);
   Check(srOut.IsRestart && srOut.LevelIndex == 3 && srOut.SimSeed == 12345u, "StartRoundPacket IsRestart preserved");
   var skipActIn = new DraftActionPacket { MatchId = 999, StateSeq = 5, Kind = DraftActionKind.SkipPick, Arg1 = -1, Arg2 = -1 };
   var skipActOut = DraftProtocol.DecodeAction(DraftProtocol.EncodeAction(skipActIn));
   Check(skipActOut.Kind == DraftActionKind.SkipPick, "SkipPick action packet round-trip");

   // 11. Online Sandbox protocol & single-build snapshot validation tests
   var helloIn = new HelloPacket { ProtocolVersion = DraftProtocol.Version, ModVersion = "0.4.0", Enabled = false, Goal = 10, SandboxMode = true };
   var helloOut = DraftProtocol.DecodeHello(DraftProtocol.EncodeHello(helloIn));
   Check(helloOut.ProtocolVersion == DraftProtocol.Version && helloOut.SandboxMode && !helloOut.Enabled && helloOut.Goal == 10, "HelloPacket SandboxMode round-trip");

   snapIn.SandboxMode = true;
   snapIn.SandboxNoCooldowns = true;
   var sbSnapOut = DraftProtocol.DecodeSnapshot(DraftProtocol.EncodeSnapshot(snapIn, orderedWeapons), orderedWeapons);
   Check(sbSnapOut.SandboxMode && sbSnapOut.SandboxNoCooldowns, "DraftSnapshot SandboxMode & SandboxNoCooldowns round-trip");

   var sbEng = new Engine(orderedWeapons, Catalog.Perks, 777, 999);
   var sbP1 = sbEng.Add(1, 0);
   sbP1.Weapons.Add("Bow");
   var sampleCommon = Catalog.Perks.First(p => p.Rarity == Rarity.Common && p.EffectiveMaxTier() > 50);
   var sampleRare = Catalog.Perks.First(p => p.Rarity == Rarity.Rare);
   var sampleUnique = Catalog.Perks.First(p => p.Rarity == Rarity.Unique);
   var sbEdit = new BuildSnapshot { Id = 1, Team = 0 };
   sbEdit.Weapons.Add("Dash");
   sbEdit.Weapons.Add("Missile");
   sbEdit.Weapons.Add("Black Hole");
   sbEdit.Weapons.Add("Rock"); // exceeds 3 slots -> must be clamped to 3
   sbEdit.Levels[sampleUnique.Id] = 4; // Unique max tier is 1 -> must clamp to 1
   sbEdit.Levels[sampleCommon.Id] = 50;
   sbEdit.Levels[sampleRare.Id] = 9; // Rare max tier is 3 -> must clamp to 3
   sbEdit.PerkOrder.Add(sampleUnique.Id);
   sbEdit.PerkOrder.Add(sampleCommon.Id);
   sbEdit.PerkOrder.Add(sampleRare.Id);
   var sbPktIn = new SandboxBuildPacket { MatchId = 4242, Build = sbEdit };
   byte[] sbFramed = DraftProtocol.Frame(DraftMsgType.SandboxBuildUpdate, DraftProtocol.EncodeSandboxBuild(sbPktIn, orderedWeapons));
   DraftMsgType sbType; byte[] sbUnframed;
   Check(DraftProtocol.TryUnframe(sbFramed, sbFramed.Length, out sbType, out sbUnframed) && sbType == DraftMsgType.SandboxBuildUpdate, "SandboxBuildUpdate frame/unframe");
   var sbPktOut = DraftProtocol.DecodeSandboxBuild(sbUnframed, orderedWeapons);
   Check(sbPktOut.MatchId == 4242 && sbPktOut.Build.Id == 1 && sbPktOut.Build.Weapons.Count == 4, "SandboxBuildPacket decoded");
   Check(sbEng.ApplySingleBuildSnapshot(sbPktOut.Build), "ApplySingleBuildSnapshot succeeds");
   Check(sbP1.Weapons.Count == 3 && sbP1.Equipped("Dash") && sbP1.Equipped("Missile") && sbP1.Equipped("Black Hole") && !sbP1.Equipped("Rock"), "ApplySingleBuildSnapshot clamps weapons to MaxWeaponSlots");
   Check(sbP1.Level(sampleUnique.Id) == 1 && sbP1.Level(sampleCommon.Id) == 50 && sbP1.Level(sampleRare.Id) == 3, "ApplySingleBuildSnapshot clamps Unique/Rare tiers and preserves Common");

   // Exclusive group check: newer exclusive perk in PerkOrder must win
   var exclEdit = new BuildSnapshot { Id = 1, Team = 0 };
   exclEdit.Weapons.Add("Black Hole");
   var exclGroup = Catalog.Perks.Where(p => !String.IsNullOrEmpty(p.ExclusiveGroup)).GroupBy(p => p.ExclusiveGroup).FirstOrDefault(g => g.Count() >= 2);
   if (exclGroup != null) {
    var pair = exclGroup.ToList();
    exclEdit.Levels[pair[0].Id] = 1;
    exclEdit.Levels[pair[1].Id] = 1;
    exclEdit.PerkOrder.Add(pair[1].Id); // pair[1] is newer (index 0)
    exclEdit.PerkOrder.Add(pair[0].Id);
    Check(sbEng.ApplySingleBuildSnapshot(exclEdit), "ApplySingleBuildSnapshot handles exclusive conflict");
    Check(sbP1.Level(pair[1].Id) == 1 && sbP1.Level(pair[0].Id) == 0, "ApplySingleBuildSnapshot keeps newest exclusive perk");
   }

   // 12. Devil's Bargain (Negative Perks) 6-round duration, rewards, Soul Debt, targeted Rare/Unique, weapon suppression, local PvP block, save & net round-trip
   var curseEng = new Engine(weapons, Catalog.Perks, 555, 20);
   var cb = curseEng.Add(1, 0);
   curseEng.Add(2, 1);
   curseEng.Choose(cb, new Card(Kind.Weapon, "Bow"));
   curseEng.Choose(cb, new Card(Kind.Weapon, "Dash"));
   Check(Math.Abs(cb.DevilsBargainChancePercent() - 15.0) < 1e-6, "base Devil's Bargain chance is 15%");
   curseEng.Choose(cb, new Card(Kind.Perk, "gen_dark_pact"));
   Check(Math.Abs(cb.DevilsBargainChancePercent() - 35.0) < 1e-6, "Dark Temptation T1 raises chance to 35%");
   curseEng.Choose(cb, new Card(Kind.Perk, "neg_butter_slime"));
   curseEng.Choose(cb, new Card(Kind.Perk, "neg_flashlight"));
   curseEng.Choose(cb, new Card(Kind.Perk, "neg_shuffled_deck"));
   curseEng.Choose(cb, new Card(Kind.Perk, "neg_open_book"));
   Check(cb.ActiveCurseCount() == 4, "4 active curses simultaneously");
   Check(cb.CurseRemainingRounds("neg_butter_slime") == 6, "curse starts with 6 rounds");
   Check(cb.ExtraOfferSlots() == 1 && cb.ExtraPicksPerDraft() == 1 && Math.Abs(cb.CurseLuckMultiplier() - 2.0) < 1e-6 && cb.BonusRerollsPerRound() == 1, "curse rewards stack properly");
   int creditsBefore = cb.Credits;
   for (int rr = 0; rr < 5; rr++) curseEng.EndRound(0);
   Check(cb.Credits == creditsBefore + 5, "Butter Slime granted +1 reroll per round across 5 rounds");
   Check(cb.Level("neg_butter_slime") == 1 && cb.CurseRemainingRounds("neg_butter_slime") == 1, "curse still active on round 6 with 1 round left");
   curseEng.EndRound(0); // 6th round ends -> all 4 curses expire!
   Check(cb.Credits == creditsBefore + 6, "Butter Slime granted 6th reroll on final active round");
   Check(cb.ActiveCurseCount() == 0 && cb.Level("neg_butter_slime") == 0 && cb.CurseRounds.Count == 0, "curses automatically disappear after 6 rounds");

   // Echolocation: ALL normal choices next draft are for the chosen weapon, prioritizing Unique -> Rare -> Common (never General!)
   Check(curseEng.Choose(cb, new Card(Kind.Perk, "neg_echolocation"), 0), "pick Echolocation targeting Bow");
   Check(cb.PendingGuaranteedRare && cb.PendingGuaranteedTargets.Count == 1 && cb.PendingGuaranteedTargets[0] == "ALL:Bow", "Echolocation sets ALL:Bow guarantee");
   var echoOffer = curseEng.Offer(cb, false);
   var echoNormalCards = echoOffer.Where(c => !(c.Kind == Kind.Perk && Catalog.Perk(c.Id).IsNegative)).ToList();
   Check(echoNormalCards.Count >= DraftConfig.Settings.OfferCount, "Echolocation fills all normal offer slots");
   Check(echoNormalCards.All(c => c.Kind == Kind.Perk && Catalog.Perk(c.Id).Weapon == "Bow"), "All Echolocation choices belong to chosen weapon (Bow, never General)");
   Check(echoNormalCards.Count(c => Catalog.Perk(c.Id).Rarity == Rarity.Unique) >= 2, "Echolocation prioritizes Uniques first");
   curseEng.Skip(cb);
   Check(!cb.PendingGuaranteedRare, "PendingGuaranteedTargets cleared after draft");

   // Weapon-targeted curses cannot be offered with 0 weapons & never produce General perks
   var zeroWepEng = new Engine(weapons, Catalog.Perks, 777, 10);
   var zwb = zeroWepEng.Add(1, 0);
   Check(!zwb.Eligible(Catalog.Perk("neg_pogo")) && !zwb.Eligible(Catalog.Perk("neg_poison_trail")) && !zwb.Eligible(Catalog.Perk("neg_forced_ability")) && !zwb.Eligible(Catalog.Perk("neg_echolocation")), "weapon-targeted curses ineligible at 0 weapons");

   // Living Conduit + Tesla Grid can be picked together!
   var teslaEng = new Engine(weapons, Catalog.Perks, 778, 10);
   var tb = teslaEng.Add(1, 0);
   teslaEng.Choose(tb, new Card(Kind.Weapon, "Tesla Coil"));
   Check(teslaEng.Choose(tb, new Card(Kind.Perk, "tesla_self_coil")) && teslaEng.Choose(tb, new Card(Kind.Perk, "tesla_extra")), "Living Conduit + Tesla Grid stack together");

   // Save/Load matching by SteamId (even when Player IDs and Teams are swapped in new lobby!)
   var steamSaveEng = new Engine(weapons, Catalog.Perks, 919, 10);
   var ssA = steamSaveEng.Add(1, 0); ssA.SteamId = 76561198000000001UL;
   var ssB = steamSaveEng.Add(2, 1); ssB.SteamId = 76561198000000002UL;
   steamSaveEng.Choose(ssA, new Card(Kind.Weapon, "Bow"));
   steamSaveEng.Choose(ssA, new Card(Kind.Perk, "bow_speed"));
   steamSaveEng.Choose(ssB, new Card(Kind.Weapon, "Meteor"));
   steamSaveEng.EndRound(0);
   string steamSaveTxt = MatchSaveManager.Serialize(steamSaveEng);
   var steamLoaded = MatchSaveManager.Deserialize(steamSaveTxt);
   var steamTarget = new Engine(weapons, Catalog.Perks, 1, 10);
   // Swap IDs: SteamUser1 is now P4 Team 1, SteamUser2 is now P1 Team 0!
   var stP1 = steamTarget.Add(1, 0); stP1.SteamId = 76561198000000002UL;
   var stP4 = steamTarget.Add(4, 1); stP4.SteamId = 76561198000000001UL;
   Check(steamTarget.ApplySaveData(steamLoaded), "ApplySaveData matched by SteamId");
   Check(stP4.Equipped("Bow") && stP4.Level("bow_speed") == 1 && stP1.Equipped("Meteor"), "SteamId matched exact player builds despite swapped player IDs");
   Check(steamTarget.Score(1) == 1 && steamTarget.Score(0) == 0, "SteamId load remapped team scores to new teams");

   // Pogo Bopl: targeted Rare/Unique + suppresses weapons in draft for its duration!
   Check(curseEng.Choose(cb, new Card(Kind.Perk, "neg_pogo", "Dash")), "pick Pogo Bopl targeting Dash");
   Check(cb.SuppressWeaponsInDraft(), "Pogo Bopl suppresses weapons in draft");
   Check(cb.PendingGuaranteedTargets.Count == 1 && cb.PendingGuaranteedTargets[0] == "Dash", "Pogo Bopl sets targeted Dash guarantee");
   var pogoOffer = curseEng.Offer(cb, false);
   Check(!pogoOffer.Any(c => c.Kind == Kind.Weapon), "no weapons offered while Pogo Bopl is active");
   Check(pogoOffer.Any(c => c.Kind == Kind.Perk && Catalog.Perk(c.Id).Weapon == "Dash" && (Catalog.Perk(c.Id).Rarity == Rarity.Rare || Catalog.Perk(c.Id).Rarity == Rarity.Unique)), "Pogo Bopl guarantees Rare/Unique for Dash");
   curseEng.Skip(cb);

   // Soul Debt (neg_curse_extend): extends active curses by +2, new curses start at 8, +1 Dark Temptation or fallback (+1 offer + no weapons)
   var sdEng = new Engine(weapons, Catalog.Perks, 654, 20);
   var sdb = sdEng.Add(1, 0); sdEng.Add(2, 1);
   sdEng.Choose(sdb, new Card(Kind.Weapon, "Bow"));
   sdEng.Choose(sdb, new Card(Kind.Perk, "neg_reverse_move")); // 6 rounds, 2x luck
   Check(sdb.CurseRemainingRounds("neg_reverse_move") == 6 && Math.Abs(sdb.CurseLuckMultiplier() - 2.0) < 1e-6, "Mirror Brain 6 rounds + 2x luck");
   sdEng.Choose(sdb, new Card(Kind.Perk, "neg_curse_extend")); // extends Mirror Brain 6->8, grants Dark Temptation T1!
   Check(sdb.CurseRemainingRounds("neg_reverse_move") == 8 && sdb.CurseRemainingRounds("neg_curse_extend") == 6, "Soul Debt adds +2 rounds to active curses");
   Check(sdb.Level("gen_dark_pact") == 1 && !sdb.SoulDebtUsedFallback, "Soul Debt grants +1 Dark Temptation");
   sdEng.Choose(sdb, new Card(Kind.Perk, "neg_blind_hud")); // new curse while Soul Debt active -> 8 rounds! +2x luck & +1 reroll!
   Check(sdb.CurseRemainingRounds("neg_blind_hud") == 8 && Math.Abs(sdb.CurseLuckMultiplier() - 4.0) < 1e-6 && sdb.BonusRerollsPerRound() == 1, "new curses get +2 duration under Soul Debt; Blindfolded gives 2x luck + 1 reroll");
   // Test Soul Debt fallback when Dark Temptation is already max tier (3)
   var sdMaxEng = new Engine(weapons, Catalog.Perks, 655, 20);
   var sdmb = sdMaxEng.Add(1, 0); sdMaxEng.Add(2, 1);
   sdMaxEng.Choose(sdmb, new Card(Kind.Weapon, "Bow"));
   sdMaxEng.Choose(sdmb, new Card(Kind.Perk, "gen_dark_pact"));
   sdMaxEng.Choose(sdmb, new Card(Kind.Perk, "gen_dark_pact"));
   sdMaxEng.Choose(sdmb, new Card(Kind.Perk, "gen_dark_pact"));
   sdMaxEng.Choose(sdmb, new Card(Kind.Perk, "neg_curse_extend"));
   Check(sdmb.SoulDebtUsedFallback && sdmb.ExtraOfferSlots() == 1 && sdmb.SuppressWeaponsInDraft(), "Soul Debt fallback grants +1 choice and suppresses weapons when Dark Temptation maxed");

   // Ticking Fuse (+1 choice + no weapons), Out of Body (+1 choice, client-only), Toxic Wake & Simon Says (targeted weapon Rare/Unique)
   var tfEng = new Engine(weapons, Catalog.Perks, 656, 20);
   var tfb = tfEng.Add(1, 0); tfEng.Add(2, 1);
   tfEng.Choose(tfb, new Card(Kind.Weapon, "Rock"));
   tfEng.Choose(tfb, new Card(Kind.Perk, "neg_ticking_fuse"));
   tfEng.Choose(tfb, new Card(Kind.Perk, "neg_other_pov"));
   Check(tfb.ExtraOfferSlots() == 2 && tfb.SuppressWeaponsInDraft(), "Ticking Fuse (+1 & no weapons) and Out of Body (+1)");
   tfEng.Choose(tfb, new Card(Kind.Perk, "neg_poison_trail", "Rock"));
   Check(tfb.PendingGuaranteedTargets.Count == 1 && tfb.PendingGuaranteedTargets[0] == "Rock", "Toxic Wake guarantees Rare/Unique for target weapon");
   tfEng.Choose(tfb, new Card(Kind.Perk, "neg_forced_ability", "Rock"));
   Check(tfb.PendingGuaranteedTargets.Count == 1 && tfb.PendingGuaranteedTargets[0] == "Rock", "Simon Says guarantees Rare/Unique for target weapon");

   // Local PvP disables all 4 client-sided curses (including Out of Body!)
   var localEng = new Engine(weapons, Catalog.Perks, 888, 20);
   localEng.AllowClientSidedCurses = false;
   var lb = localEng.Add(1, 0);
   localEng.Choose(lb, new Card(Kind.Weapon, "Rock"));
   DraftConfig.Settings.DevilsBargainBaseChance = 100.0;
   for (int t = 0; t < 50; t++) {
    var lo = localEng.Offer(lb, false);
    ValidateOffer(localEng, lb, lo, false);
    Check(!lo.Any(c => c.Kind == Kind.Perk && Catalog.Perk(c.Id).ClientOnly), "no client-only curse offered in local PvP");
   }
   DraftConfig.ResetAllToDefaults();

   // Save/Load & Net Snapshot Protocol v6 round-trip of CurseRounds, PendingGuaranteedTargets, SoulDebtUsedFallback, Card.RewardTarget, PicksRemaining
   var cSaveEng = new Engine(weapons, Catalog.Perks, 321, 10);
   var csb = cSaveEng.Add(1, 0); cSaveEng.Add(2, 1);
   cSaveEng.Choose(csb, new Card(Kind.Weapon, "Dash"));
   cSaveEng.Choose(csb, new Card(Kind.Perk, "neg_pogo", "Dash"));
   csb.SoulDebtUsedFallback = true;
   cSaveEng.EndRound(0); // Pogo Bopl now has 5 rounds left
   string cSaveTxt = MatchSaveManager.Serialize(cSaveEng);
   var cSaveData = MatchSaveManager.Deserialize(cSaveTxt);
   var cLoadEng = new Engine(weapons, Catalog.Perks, 1, 10);
   cLoadEng.Add(1, 0); cLoadEng.Add(2, 1);
   Check(cLoadEng.ApplySaveData(cSaveData), "ApplySaveData with active curses");
   Check(cLoadEng.Builds[1].CurseRemainingRounds("neg_pogo") == 5 && cLoadEng.Builds[1].PendingGuaranteedRare && cLoadEng.Builds[1].PendingGuaranteedTargets[0] == "Dash" && cLoadEng.Builds[1].SoulDebtUsedFallback, "Save/Load preserves CurseRounds, targeted guarantee, and SoulDebtUsedFallback");
   var cSnap = DraftSnapshot.Capture(cSaveEng, 77, 2, DraftPhase.Draft, 1, new int[0], new[] { new Card(Kind.Perk, "neg_poison_trail", "Dash") }, "curse", 0, -1, -1, false);
   cSnap.PicksRemaining = 2; cSnap.PicksTotal = 2;
   var cSnapOut = DraftProtocol.DecodeSnapshot(DraftProtocol.EncodeSnapshot(cSnap, orderedWeapons), orderedWeapons);
   Check(cSnapOut.PicksRemaining == 2 && cSnapOut.PicksTotal == 2 && cSnapOut.Builds[0].CurseRounds["neg_pogo"] == 5 && cSnapOut.Builds[0].PendingGuaranteedTargets.Count == 1 && cSnapOut.Builds[0].PendingGuaranteedTargets[0] == "Dash" && cSnapOut.Builds[0].SoulDebtUsedFallback, "Protocol v6 preserves multi-pick, targeted guarantees, and SoulDebtUsedFallback");
   Check(cSnapOut.Cards.Count == 1 && cSnapOut.Cards[0].RewardTarget == "Dash", "Protocol v6 preserves Card.RewardTarget");

   // Stress test: when all weapon slots are filled, at most 1 weapon card is offered even with high weapon weight
   var capEng = new Engine(weapons, Catalog.Perks, 404, 10);
   var capB = capEng.Add(1, 0);
   capEng.Choose(capB, new Card(Kind.Weapon, "Dash"));
   capEng.Choose(capB, new Card(Kind.Weapon, "Bow"));
   capEng.Choose(capB, new Card(Kind.Weapon, "Rock"));
   DraftConfig.Settings.Weight3W_Weapon = 95.0;
   DraftConfig.Settings.Weight3W_Common = 5.0;
   for (int t = 0; t < 40; t++) {
    var co = capEng.Offer(capB, false);
    ValidateOffer(capEng, capB, co, false);
   }
   DraftConfig.ResetAllToDefaults();

   Console.WriteLine("PASS: " + checks + " assertions, " + Catalog.Perks.Count + " perks verified, " + drafts + " drafts tested (C=" + commonHits + ", R=" + rareHits + ", U=" + uniqueHits + ", W=" + weaponHits + ", Cur=" + curseHits + ")");
   return 0;
  } catch (Exception e) {
   Console.Error.WriteLine("FAIL after " + checks + " assertions: " + e);
   return 1;
  }
 }
}
