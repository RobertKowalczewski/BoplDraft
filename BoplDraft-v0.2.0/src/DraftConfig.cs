using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace BoplDraft {
 public sealed class DraftSettingsData {
  // Rarity & weapon roll weights at 3 weapons (or full slots)
  public double Weight3W_Common = 77.0;
  public double Weight3W_Rare = 4.0;
  public double Weight3W_Unique = 4.0;
  public double Weight3W_Weapon = 15.0;
  // Rarity & weapon roll weights at < 3 weapons
  public double WeightLt3W_Common = 72.5;
  public double WeightLt3W_Rare = 3.75;
  public double WeightLt3W_Unique = 3.75;
  public double WeightLt3W_Weapon = 20.0;
  // Reroll economy: start with 1, +1 every 2 losses, max 5
  public int StartingRerolls = 1;
  public int LossesPerReroll = 2;
  public int MaxRerolls = 5;
  // Offer count & reveal timing
  public int OfferCount = 3;
  public float PickRevealSeconds = 1.15f;
  // Devil's Bargain (Negative Perks) settings
  public double DevilsBargainBaseChance = 15.0;
  public int DevilsBargainDuration = 6;

  public void ResetDefaults() {
   Weight3W_Common = 77.0; Weight3W_Rare = 4.0; Weight3W_Unique = 4.0; Weight3W_Weapon = 15.0;
   WeightLt3W_Common = 72.5; WeightLt3W_Rare = 3.75; WeightLt3W_Unique = 3.75; WeightLt3W_Weapon = 20.0;
   StartingRerolls = 1; LossesPerReroll = 2; MaxRerolls = 5;
   OfferCount = 3; PickRevealSeconds = 1.15f;
   DevilsBargainBaseChance = 15.0; DevilsBargainDuration = 6;
  }
 }

 public static class DraftConfig {
  public static readonly DraftSettingsData Settings = new DraftSettingsData();
  public static string ConfigFilePath;
  public static string LegacyCsvPath;
  public static string SavesDirectory;
  public static string LatestSavePath;

  static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

  public static void InitPaths(string configRoot) {
   if (String.IsNullOrEmpty(configRoot)) return;
   ConfigFilePath = Path.Combine(configRoot, "BoplDraft_Perks.ini");
   LegacyCsvPath = Path.Combine(configRoot, "BoplDraft_Perks.csv");
   SavesDirectory = Path.Combine(configRoot, "BoplDraft_Saves");
   LatestSavePath = Path.Combine(configRoot, "BoplDraft_Save_Latest.txt");
   try {
    if (!Directory.Exists(configRoot)) Directory.CreateDirectory(configRoot);
   } catch { }
  }

  public static void ResetAllToDefaults() {
   Settings.ResetDefaults();
   for (int i = 0; i < Catalog.Perks.Count; i++) {
    Catalog.Perks[i].ResetToDefaults();
   }
  }

  public static string ExportIni() {
   var sb = new StringBuilder(32768);
   sb.AppendLine("# ==============================================================================");
   sb.AppendLine("# Bopl Draft Configuration (BoplDraft_Perks.ini)");
   sb.AppendLine("# ==============================================================================");
   sb.AppendLine("# Edit this file in any text editor while the game is closed, or click");
   sb.AppendLine("# \"Reload Config\" in the Draft Settings panel (F8 in menus).");
   sb.AppendLine("# In online matches, the Host's config is automatically synced to all players.");
   sb.AppendLine("#");
   sb.AppendLine("# Perk Line Format:");
   sb.AppendLine("#   perk_id = Enabled:true/false | Rarity:Common/Rare/Unique | MaxTier:Infinite or number | <Values>");
   sb.AppendLine("#");
   sb.AppendLine("# Value Formats:");
   sb.AppendLine("#   Common : PerTier:<amount>           (stacks linearly each time you pick it)");
   sb.AppendLine("#   Rare   : T1:<v1>, T2:<v2>, T3:<v3>  (exact value at Tier 1, Tier 2, Tier 3)");
   sb.AppendLine("#   Unique : Value:<v1>                 (single parameter, or omitted if toggle-only)");
   sb.AppendLine("#   Units  : % (percent), s (seconds), plain numbers (counts or size stages).");
   sb.AppendLine("#            Unit suffixes (% / s) are optional when editing.");
   sb.AppendLine("# ==============================================================================");
   sb.AppendLine();
   sb.AppendLine("[Settings]");
   sb.AppendLine("# Draft roll weights when a player ALREADY HAS 3 weapons (relative percentages)");
   sb.AppendLine("Weight3W_Common = " + FmtNum(Settings.Weight3W_Common) + "%");
   sb.AppendLine("Weight3W_Rare = " + FmtNum(Settings.Weight3W_Rare) + "%");
   sb.AppendLine("Weight3W_Unique = " + FmtNum(Settings.Weight3W_Unique) + "%");
   sb.AppendLine("Weight3W_Weapon = " + FmtNum(Settings.Weight3W_Weapon) + "%");
   sb.AppendLine();
   sb.AppendLine("# Draft roll weights when a player has FEWER THAN 3 weapons");
   sb.AppendLine("WeightLt3W_Common = " + FmtNum(Settings.WeightLt3W_Common) + "%");
   sb.AppendLine("WeightLt3W_Rare = " + FmtNum(Settings.WeightLt3W_Rare) + "%");
   sb.AppendLine("WeightLt3W_Unique = " + FmtNum(Settings.WeightLt3W_Unique) + "%");
   sb.AppendLine("WeightLt3W_Weapon = " + FmtNum(Settings.WeightLt3W_Weapon) + "%");
   sb.AppendLine();
   sb.AppendLine("# Reroll economy");
   sb.AppendLine("StartingRerolls = " + Settings.StartingRerolls.ToString(Inv));
   sb.AppendLine("LossesPerReroll = " + Settings.LossesPerReroll.ToString(Inv));
   sb.AppendLine("MaxRerolls = " + Settings.MaxRerolls.ToString(Inv));
   sb.AppendLine();
   sb.AppendLine("# Draft UI options");
   sb.AppendLine("OfferCount = " + Settings.OfferCount.ToString(Inv));
   sb.AppendLine("PickRevealSeconds = " + FmtNum(Settings.PickRevealSeconds) + "s");
   sb.AppendLine();
   sb.AppendLine("# Devil's Bargain (Negative Perks)");
   sb.AppendLine("DevilsBargainBaseChance = " + FmtNum(Settings.DevilsBargainBaseChance) + "%");
   sb.AppendLine("DevilsBargainDuration = " + Settings.DevilsBargainDuration.ToString(Inv));

   // Group perks in catalog order by category: General first, then each ability, then Devil's Bargains
   var sectionOrder = new List<string>();
   var bySection = new Dictionary<string, List<PerkDef>>(StringComparer.OrdinalIgnoreCase);
   for (int i = 0; i < Catalog.Perks.Count; i++) {
    var p = Catalog.Perks[i];
    string sec = p.Rarity == Rarity.Curse ? "Devil's Bargains" : (String.IsNullOrEmpty(p.Weapon) ? "General" : p.Weapon);
    List<PerkDef> list;
    if (!bySection.TryGetValue(sec, out list)) {
     list = new List<PerkDef>();
     bySection[sec] = list;
     sectionOrder.Add(sec);
    }
    list.Add(p);
   }

   for (int s = 0; s < sectionOrder.Count; s++) {
    string sec = sectionOrder[s];
    var list = bySection[sec];
    sb.AppendLine();
    sb.AppendLine("# ==============================================================================");
    sb.AppendLine("[" + sec + "]");
    sb.AppendLine("# ==============================================================================");
    for (int i = 0; i < list.Count; i++) {
     var p = list[i];
     sb.AppendLine();
     sb.Append("# ").Append(p.Name).Append(" - ").Append(p.Description);
     string hint = DescribeParamHint(p);
     if (!String.IsNullOrEmpty(hint)) sb.Append(" (").Append(hint).Append(")");
     sb.AppendLine();
     sb.Append(p.Id).Append(" = ");
     sb.Append("Enabled:").Append(p.Enabled ? "true" : "false");
     sb.Append(" | Rarity:").Append(p.Rarity.ToString());
     string maxTierStr = p.MaxTier == int.MaxValue || p.MaxTier <= 0 ? "Infinite" : p.MaxTier.ToString(Inv);
     sb.Append(" | MaxTier:").Append(maxTierStr);
     string valStr = FormatIniValues(p);
     if (!String.IsNullOrEmpty(valStr)) sb.Append(" | ").Append(valStr);
     sb.AppendLine();
    }
   }
   return sb.ToString();
  }

  static string DescribeParamHint(PerkDef p) {
   if (String.Equals(p.Id, "grenade_cluster", StringComparison.OrdinalIgnoreCase))
    return "Count = projectiles spawned, MaxRecursion = max chain depth";
   if (String.Equals(p.Id, "push_invinc", StringComparison.OrdinalIgnoreCase))
    return "MaxDuration = max push seconds, CooldownPenalty = extra cooldown %";
   if (p.Rarity == Rarity.Common) {
    if (p.Unit == "%") return "percent per tier, stacks linearly";
    if (p.Unit == "stage") return "size stages per tier, stacks linearly";
    if (p.Unit == "s") return "seconds per tier, stacks linearly";
    return "per tier, stacks linearly";
   }
   if (p.Rarity == Rarity.Rare) {
    if (p.Unit == "%") return "percent at Tier 1 / 2 / 3";
    if (p.Unit == "stage") return "size stages at Tier 1 / 2 / 3";
    if (p.Unit == "s") return "seconds at Tier 1 / 2 / 3";
    if (p.Unit == "count") return "count at Tier 1 / 2 / 3";
    if (p.Unit == "deg/s") return "degrees per second at Tier 1 / 2 / 3";
    return "value at Tier 1 / 2 / 3";
   }
   if (p.Rarity == Rarity.Curse) {
    if (IsToggleOnlyUnique(p)) return "devil's bargain curse";
    if (p.Unit == "s") return "curse timer in seconds";
    return "devil's bargain curse";
   }
   // Unique
   if (IsToggleOnlyUnique(p)) return "toggle only";
   if (p.Unit == "%") return "percent value";
   if (p.Unit == "stage") return "size stages";
   if (p.Unit == "s") return "duration in seconds";
   if (p.Unit == "count") return "count / cap";
   if (p.Unit == "x") return "multiplier";
   if (p.Unit == "deg/s") return "degrees per second";
   return "";
  }

  static bool IsToggleOnlyUnique(PerkDef p) {
   return (p.Rarity == Rarity.Unique || p.Rarity == Rarity.Curse) &&
    String.IsNullOrEmpty(p.Unit) &&
    Math.Abs(p.Values[0] - 1.0) < 1e-6 &&
    Math.Abs(p.Values[1]) < 1e-6 &&
    Math.Abs(p.Values[2]) < 1e-6;
  }

  static string FormatIniValues(PerkDef p) {
   if (String.Equals(p.Id, "grenade_cluster", StringComparison.OrdinalIgnoreCase))
    return "Count:" + FmtNum(p.Values[0]) + ", MaxRecursion:" + FmtNum(p.Values[1]);
   if (String.Equals(p.Id, "push_invinc", StringComparison.OrdinalIgnoreCase))
    return "MaxDuration:" + FmtNum(p.Values[0]) + "s, CooldownPenalty:" + FmtSigned(p.Values[1]) + "%";
   if (p.Rarity == Rarity.Common)
    return "PerTier:" + FormatSingleVal(p.Values[0], p.Unit, true);
   if (p.Rarity == Rarity.Rare) {
    bool signed = p.Unit == "%" || p.Unit == "stage";
    return "T1:" + FormatSingleVal(p.Values[0], p.Unit, signed) +
     ", T2:" + FormatSingleVal(p.Values[1], p.Unit, signed) +
     ", T3:" + FormatSingleVal(p.Values[2], p.Unit, signed);
   }
   if (IsToggleOnlyUnique(p)) return "";
   if (Math.Abs(p.Values[1]) > 1e-6 || Math.Abs(p.Values[2]) > 1e-6)
    return "V1:" + FmtNum(p.Values[0]) + ", V2:" + FmtNum(p.Values[1]) + ", V3:" + FmtNum(p.Values[2]);
   bool uSigned = p.Unit == "%" || p.Unit == "stage";
   return "Value:" + FormatSingleVal(p.Values[0], p.Unit, uSigned);
  }

  static string FormatSingleVal(double v, string unit, bool signed) {
   string num = signed ? FmtSigned(v) : FmtNum(v);
   if (unit == "%") return num + "%";
   if (unit == "s") return FmtNum(v) + "s";
   if (unit == "deg/s") return FmtNum(v) + "deg/s";
   if (unit == "x") return FmtNum(v) + "x";
   return num;
  }

  static string FmtNum(double v) {
   return v.ToString("0.###", Inv);
  }

  static string FmtSigned(double v) {
   return (v > 0 ? "+" : "") + FmtNum(v);
  }

  public static string ExportCsv() {
   var sb = new StringBuilder(16384);
   sb.AppendLine("# Bopl Draft Runtime Config (legacy CSV export)");
   sb.AppendLine("CONFIG,Weight3W_Common," + FmtNum(Settings.Weight3W_Common));
   sb.AppendLine("CONFIG,Weight3W_Rare," + FmtNum(Settings.Weight3W_Rare));
   sb.AppendLine("CONFIG,Weight3W_Unique," + FmtNum(Settings.Weight3W_Unique));
   sb.AppendLine("CONFIG,Weight3W_Weapon," + FmtNum(Settings.Weight3W_Weapon));
   sb.AppendLine("CONFIG,WeightLt3W_Common," + FmtNum(Settings.WeightLt3W_Common));
   sb.AppendLine("CONFIG,WeightLt3W_Rare," + FmtNum(Settings.WeightLt3W_Rare));
   sb.AppendLine("CONFIG,WeightLt3W_Unique," + FmtNum(Settings.WeightLt3W_Unique));
   sb.AppendLine("CONFIG,WeightLt3W_Weapon," + FmtNum(Settings.WeightLt3W_Weapon));
   sb.AppendLine("CONFIG,StartingRerolls," + Settings.StartingRerolls.ToString(Inv));
   sb.AppendLine("CONFIG,LossesPerReroll," + Settings.LossesPerReroll.ToString(Inv));
   sb.AppendLine("CONFIG,MaxRerolls," + Settings.MaxRerolls.ToString(Inv));
   sb.AppendLine("CONFIG,OfferCount," + Settings.OfferCount.ToString(Inv));
   sb.AppendLine("CONFIG,PickRevealSeconds," + FmtNum(Settings.PickRevealSeconds));
   sb.AppendLine("# --- PERKS ---");
   for (int i = 0; i < Catalog.Perks.Count; i++) {
    var p = Catalog.Perks[i];
    int mt = p.MaxTier == int.MaxValue ? 0 : p.MaxTier;
    sb.Append("PERK,");
    sb.Append(p.Id).Append(',');
    sb.Append(p.Weapon ?? "General").Append(',');
    sb.Append(p.Rarity.ToString()).Append(',');
    sb.Append(p.Enabled ? "true" : "false").Append(',');
    sb.Append(mt.ToString(Inv)).Append(',');
    sb.Append(FmtNum(p.Values[0])).Append(',');
    sb.Append(FmtNum(p.Values[1])).Append(',');
    sb.Append(FmtNum(p.Values[2])).Append(',');
    sb.AppendLine((p.Description ?? "").Replace(',', ';'));
   }
   return sb.ToString();
  }

  public static int LoadConfigText(string text) {
   return LoadConfigText(text, null);
  }

  static int LoadConfigText(string text, HashSet<string> seenPerks) {
   if (IsLegacyCsv(text)) return LoadCsvTextInternal(text, seenPerks);
   return LoadIniTextInternal(text, seenPerks);
  }

  static bool IsLegacyCsv(string text) {
   if (String.IsNullOrEmpty(text)) return false;
   using (var sr = new StringReader(text)) {
    string line;
    while ((line = sr.ReadLine()) != null) {
     line = line.Trim();
     if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
     if (line[0] == '[') return false;
     if (line.StartsWith("CONFIG,", StringComparison.OrdinalIgnoreCase) ||
         line.StartsWith("PERK,", StringComparison.OrdinalIgnoreCase)) return true;
     return false;
    }
   }
   return false;
  }

  public static int LoadIniText(string text) {
   return LoadIniTextInternal(text, null);
  }

  static int LoadIniTextInternal(string text, HashSet<string> seenPerks) {
   ResetAllToDefaults();
   if (String.IsNullOrEmpty(text)) return 0;
   int applied = 0;
   string section = "";
   using (var sr = new StringReader(text)) {
    string line;
    while ((line = sr.ReadLine()) != null) {
     line = line.Trim();
     if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
     if (line[0] == '[' && line[line.Length - 1] == ']') {
      section = line.Substring(1, line.Length - 2).Trim();
      continue;
     }
     int eq = line.IndexOf('=');
     if (eq <= 0) continue;
     string key = line.Substring(0, eq).Trim();
     string val = line.Substring(eq + 1).Trim();
     if (String.Equals(section, "Settings", StringComparison.OrdinalIgnoreCase)) {
      if (ApplySetting(key, val)) applied++;
      continue;
     }
     var p = Catalog.Perk(key);
     if (p == null) continue;
     if (seenPerks != null) seenPerks.Add(p.Id);
     if (ApplyIniPerkFields(p, val)) applied++;
    }
   }
   return applied;
  }

  static bool ApplySetting(string key, string rawVal) {
   double dv;
   int iv;
   if (String.Equals(key, "Weight3W_Common", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.Weight3W_Common = Math.Max(0, dv); return true; }
   if (String.Equals(key, "Weight3W_Rare", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.Weight3W_Rare = Math.Max(0, dv); return true; }
   if (String.Equals(key, "Weight3W_Unique", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.Weight3W_Unique = Math.Max(0, dv); return true; }
   if (String.Equals(key, "Weight3W_Weapon", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.Weight3W_Weapon = Math.Max(0, dv); return true; }
   if (String.Equals(key, "WeightLt3W_Common", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.WeightLt3W_Common = Math.Max(0, dv); return true; }
   if (String.Equals(key, "WeightLt3W_Rare", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.WeightLt3W_Rare = Math.Max(0, dv); return true; }
   if (String.Equals(key, "WeightLt3W_Unique", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.WeightLt3W_Unique = Math.Max(0, dv); return true; }
   if (String.Equals(key, "WeightLt3W_Weapon", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.WeightLt3W_Weapon = Math.Max(0, dv); return true; }
   if (String.Equals(key, "StartingRerolls", StringComparison.OrdinalIgnoreCase) && TryInt(rawVal, out iv)) { Settings.StartingRerolls = Math.Max(0, Math.Min(20, iv)); return true; }
   if (String.Equals(key, "LossesPerReroll", StringComparison.OrdinalIgnoreCase) && TryInt(rawVal, out iv)) { Settings.LossesPerReroll = Math.Max(1, Math.Min(20, iv)); return true; }
   if (String.Equals(key, "MaxRerolls", StringComparison.OrdinalIgnoreCase) && TryInt(rawVal, out iv)) { Settings.MaxRerolls = Math.Max(0, Math.Min(50, iv)); return true; }
   if (String.Equals(key, "OfferCount", StringComparison.OrdinalIgnoreCase) && TryInt(rawVal, out iv)) { Settings.OfferCount = Math.Max(2, Math.Min(4, iv)); return true; }
   if (String.Equals(key, "PickRevealSeconds", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.PickRevealSeconds = (float)Math.Max(0.2, Math.Min(4.0, dv)); return true; }
   if (String.Equals(key, "DevilsBargainBaseChance", StringComparison.OrdinalIgnoreCase) && TryNumeric(rawVal, out dv)) { Settings.DevilsBargainBaseChance = Math.Max(0.0, Math.Min(100.0, dv)); return true; }
   if (String.Equals(key, "DevilsBargainDuration", StringComparison.OrdinalIgnoreCase) && TryInt(rawVal, out iv)) { Settings.DevilsBargainDuration = Math.Max(1, Math.Min(30, iv)); return true; }
   return false;
  }

  static bool ApplyIniPerkFields(PerkDef p, string rhs) {
   if (String.IsNullOrEmpty(rhs)) return false;
   bool hasMaxTier = false;
   bool maxTierInfinite = false;
   int parsedMaxTier = 0;
   bool any = false;
   string[] segments = rhs.Split('|');
   for (int s = 0; s < segments.Length; s++) {
    string[] pairs = segments[s].Split(',');
    for (int k = 0; k < pairs.Length; k++) {
     string token = pairs[k].Trim();
     if (token.Length == 0) continue;
     int col = token.IndexOf(':');
     if (col <= 0) continue;
     string fk = token.Substring(0, col).Trim().ToLowerInvariant();
     string fv = token.Substring(col + 1).Trim();
     if (fk == "enabled") {
      bool en;
      if (TryBool(fv, out en)) { p.Enabled = en; any = true; }
     } else if (fk == "rarity") {
      Rarity rar;
      if (TryRarity(fv, out rar)) { p.Rarity = rar; any = true; }
     } else if (fk == "maxtier") {
      string fvl = fv.ToLowerInvariant();
      if (fvl == "infinite" || fvl == "inf" || fvl == "unlimited") {
       hasMaxTier = true; maxTierInfinite = true; any = true;
      } else {
       int mt;
       if (TryInt(fv, out mt)) { hasMaxTier = true; maxTierInfinite = mt <= 0; parsedMaxTier = mt; any = true; }
      }
     } else if (fk == "pertier" || fk == "value" || fk == "t1" || fk == "v1" || fk == "count" || fk == "maxduration") {
      double dv;
      if (TryNumeric(fv, out dv)) { p.Values[0] = dv; any = true; }
     } else if (fk == "t2" || fk == "v2" || fk == "maxrecursion" || fk == "cooldownpenalty") {
      double dv;
      if (TryNumeric(fv, out dv)) { p.Values[1] = dv; any = true; }
     } else if (fk == "t3" || fk == "v3") {
      double dv;
      if (TryNumeric(fv, out dv)) { p.Values[2] = dv; any = true; }
     }
    }
   }
   if (hasMaxTier) {
    p.MaxTier = maxTierInfinite
     ? (p.Rarity == Rarity.Common ? int.MaxValue : ((p.Rarity == Rarity.Unique || p.Rarity == Rarity.Curse) ? 1 : 3))
     : parsedMaxTier;
   }
   return any;
  }

  public static int LoadCsvText(string text) {
   return LoadCsvTextInternal(text, null);
  }

  static int LoadCsvTextInternal(string text, HashSet<string> seenPerks) {
   ResetAllToDefaults();
   if (String.IsNullOrEmpty(text)) return 0;
   int applied = 0;
   using (var sr = new StringReader(text)) {
    string line;
    while ((line = sr.ReadLine()) != null) {
     line = line.Trim();
     if (line.Length == 0 || line[0] == '#') continue;
     string[] parts = line.Split(',');
     if (parts.Length < 3) continue;
     string tag = parts[0].Trim().ToUpperInvariant();
     if (tag == "CONFIG") {
      if (ApplySetting(parts[1].Trim(), parts[2])) applied++;
     } else if (tag == "PERK" && parts.Length >= 9) {
      var p = Catalog.Perk(parts[1].Trim());
      if (p == null) continue;
      if (seenPerks != null) seenPerks.Add(p.Id);
      Rarity rar;
      if (TryRarity(parts[3].Trim(), out rar)) p.Rarity = rar;
      bool en;
      if (TryBool(parts[4].Trim(), out en)) p.Enabled = en;
      int mt;
      if (TryInt(parts[5].Trim(), out mt)) p.MaxTier = mt <= 0 ? (p.Rarity == Rarity.Common ? int.MaxValue : (p.Rarity == Rarity.Unique ? 1 : 3)) : mt;
      double v1, v2, v3;
      if (TryNumeric(parts[6], out v1)) p.Values[0] = v1;
      if (TryNumeric(parts[7], out v2)) p.Values[1] = v2;
      if (TryNumeric(parts[8], out v3)) p.Values[2] = v3;
      applied++;
     }
    }
   }
   return applied;
  }

  public static void LoadOrGenerateConfigFile() {
   if (String.IsNullOrEmpty(ConfigFilePath)) return;
   try {
    if (!File.Exists(ConfigFilePath)) {
     // Auto-migrate existing BoplDraft_Perks.csv if present so user edits are preserved
     if (!String.IsNullOrEmpty(LegacyCsvPath) && File.Exists(LegacyCsvPath)) {
      string legacyText = File.ReadAllText(LegacyCsvPath, Encoding.UTF8);
      LoadCsvText(legacyText);
     } else {
      ResetAllToDefaults();
     }
     File.WriteAllText(ConfigFilePath, ExportIni(), Encoding.UTF8);
     return;
    }
    string text = File.ReadAllText(ConfigFilePath, Encoding.UTF8);
    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    LoadConfigText(text, seen);
    // If new perks were added in an update, rewrite cleanly in categorized INI format while keeping user edits
    if (seen.Count < Catalog.Perks.Count) {
     File.WriteAllText(ConfigFilePath, ExportIni(), Encoding.UTF8);
    }
   } catch { }
  }

  // Compact binary sync of settings + modified perks for online Host -> Clients
  public static byte[] EncodeConfigSync() {
   using (var ms = new MemoryStream())
   using (var w = new BinaryWriter(ms)) {
    w.Write((float)Settings.Weight3W_Common);
    w.Write((float)Settings.Weight3W_Rare);
    w.Write((float)Settings.Weight3W_Unique);
    w.Write((float)Settings.Weight3W_Weapon);
    w.Write((float)Settings.WeightLt3W_Common);
    w.Write((float)Settings.WeightLt3W_Rare);
    w.Write((float)Settings.WeightLt3W_Unique);
    w.Write((float)Settings.WeightLt3W_Weapon);
    w.Write((byte)Settings.StartingRerolls);
    w.Write((byte)Settings.LossesPerReroll);
    w.Write((byte)Settings.MaxRerolls);
    w.Write((byte)Settings.OfferCount);
    w.Write(Settings.PickRevealSeconds);
    w.Write((float)Settings.DevilsBargainBaseChance);
    w.Write((byte)Math.Max(1, Math.Min(30, Settings.DevilsBargainDuration)));
    var diffs = new List<int>();
    for (int i = 0; i < Catalog.Perks.Count; i++) {
     var p = Catalog.Perks[i];
     if (p.Enabled != p.DefaultEnabled || p.Rarity != p.DefaultRarity || p.MaxTier != p.DefaultMaxTier ||
      Math.Abs(p.Values[0] - p.DefaultValues[0]) > 1e-6 ||
      Math.Abs(p.Values[1] - p.DefaultValues[1]) > 1e-6 ||
      Math.Abs(p.Values[2] - p.DefaultValues[2]) > 1e-6) {
      diffs.Add(i);
     }
    }
    w.Write((ushort)diffs.Count);
    for (int d = 0; d < diffs.Count; d++) {
     int idx = diffs[d];
     var p = Catalog.Perks[idx];
     w.Write((ushort)idx);
     w.Write((byte)p.Rarity);
     w.Write(p.Enabled);
     w.Write(p.MaxTier == int.MaxValue ? 0 : p.MaxTier);
     w.Write((float)p.Values[0]);
     w.Write((float)p.Values[1]);
     w.Write((float)p.Values[2]);
    }
    return ms.ToArray();
   }
  }

  public static void DecodeConfigSync(byte[] data) {
   ResetAllToDefaults();
   if (data == null || data.Length == 0) return;
   using (var ms = new MemoryStream(data))
   using (var r = new BinaryReader(ms)) {
    Settings.Weight3W_Common = r.ReadSingle();
    Settings.Weight3W_Rare = r.ReadSingle();
    Settings.Weight3W_Unique = r.ReadSingle();
    Settings.Weight3W_Weapon = r.ReadSingle();
    Settings.WeightLt3W_Common = r.ReadSingle();
    Settings.WeightLt3W_Rare = r.ReadSingle();
    Settings.WeightLt3W_Unique = r.ReadSingle();
    Settings.WeightLt3W_Weapon = r.ReadSingle();
    Settings.StartingRerolls = r.ReadByte();
    Settings.LossesPerReroll = Math.Max(1, (int)r.ReadByte());
    Settings.MaxRerolls = r.ReadByte();
    Settings.OfferCount = Math.Max(2, Math.Min(4, (int)r.ReadByte()));
    Settings.PickRevealSeconds = r.ReadSingle();
    Settings.DevilsBargainBaseChance = r.ReadSingle();
    Settings.DevilsBargainDuration = Math.Max(1, (int)r.ReadByte());
    int count = r.ReadUInt16();
    for (int i = 0; i < count; i++) {
     int idx = r.ReadUInt16();
     Rarity rar = (Rarity)r.ReadByte();
     bool en = r.ReadBoolean();
     int mt = r.ReadInt32();
     float v1 = r.ReadSingle();
     float v2 = r.ReadSingle();
     float v3 = r.ReadSingle();
     if (idx >= 0 && idx < Catalog.Perks.Count) {
      var p = Catalog.Perks[idx];
      p.Rarity = rar;
      p.Enabled = en;
      p.MaxTier = mt <= 0 ? (rar == Rarity.Common ? int.MaxValue : (rar == Rarity.Unique ? 1 : 3)) : mt;
      p.Values[0] = v1;
      p.Values[1] = v2;
      p.Values[2] = v3;
     }
    }
   }
  }

  static bool TryNumeric(string s, out double val) {
   val = 0.0;
   if (String.IsNullOrEmpty(s)) return false;
   string t = s.Trim();
   if (t.EndsWith("stages", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 6).Trim();
   else if (t.EndsWith("stage", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 5).Trim();
   else if (t.EndsWith("deg/s", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 5).Trim();
   else if (t.EndsWith("sec", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 3).Trim();
   else if (t.EndsWith("s", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 1).Trim();
   else if (t.EndsWith("%", StringComparison.Ordinal)) t = t.Substring(0, t.Length - 1).Trim();
   else if (t.EndsWith("x", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 1).Trim();
   return double.TryParse(t, NumberStyles.Float, Inv, out val);
  }
  static bool TryInt(string s, out int val) {
   return int.TryParse(s.Trim(), NumberStyles.Integer, Inv, out val);
  }
  static bool TryBool(string s, out bool val) {
   string u = s.Trim().ToLowerInvariant();
   if (u == "true" || u == "1" || u == "yes" || u == "on") { val = true; return true; }
   if (u == "false" || u == "0" || u == "no" || u == "off") { val = false; return true; }
   val = true; return false;
  }
  static bool TryRarity(string s, out Rarity rar) {
   string u = s.Trim().ToLowerInvariant();
   if (u == "common" || u == "c") { rar = Rarity.Common; return true; }
   if (u == "rare" || u == "r") { rar = Rarity.Rare; return true; }
   if (u == "unique" || u == "u") { rar = Rarity.Unique; return true; }
   if (u == "curse" || u == "neg" || u == "negative" || u == "bargain") { rar = Rarity.Curse; return true; }
   rar = Rarity.Common; return false;
  }
 }

 // ==================== LATEST-ROUND HUMAN-EDITABLE SAVE / LOAD ====================
 public sealed class MatchSaveData {
  public int Round;
  public int Goal = 10;
  public int Seed;
  public int Draws;
  public float FastestRoundSeconds;
  public float LongestRoundSeconds;
  public float TotalMatchSeconds;
  public Dictionary<int, int> Scores = new Dictionary<int, int>();
  public List<BuildSnapshot> Builds = new List<BuildSnapshot>();
 }

 public static class MatchSaveManager {
  static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

  public static string Serialize(Engine match) {
   if (match == null) return "";
   var sb = new StringBuilder(1024);
   sb.AppendLine("# Bopl Draft Latest-Round Save File (Human-Editable)");
   sb.AppendLine("# Format: P<id>=Team:<team>|Rerolls:<credits>|Losses:<losses>|Kills:<k>|Deaths:<d>|Stats:<perks,rerolls,skips,weps>|Weapons:<w1,w2,...>|Perks:<perkId:lvl,...>");
   sb.AppendLine("Version=3");
   sb.AppendLine("Round=" + match.Rounds);
   sb.AppendLine("Goal=" + match.Goal);
   sb.AppendLine("Seed=" + match.Seed);
   sb.AppendLine("Draws=" + match.Draws);
   sb.AppendLine("FastestRound=" + match.FastestRoundSeconds.ToString("0.###", Inv));
   sb.AppendLine("LongestRound=" + match.LongestRoundSeconds.ToString("0.###", Inv));
   sb.AppendLine("TotalSeconds=" + match.TotalMatchSeconds.ToString("0.###", Inv));
   sb.Append("Scores=");
   sb.AppendLine(String.Join(",", match.Scores.OrderBy(x => x.Key).Select(x => x.Key + ":" + x.Value).ToArray()));
   foreach (var b in match.Builds.Values.OrderBy(x => x.Id)) {
    string weps = String.Join(",", b.Weapons.ToArray());
    var ordered = b.OrderedPerkIds();
    var perkPairs = new List<string>(ordered.Count);
    for (int pi = 0; pi < ordered.Count; pi++) {
     string pidStr = ordered[pi];
     int lvl = b.Level(pidStr);
     if (lvl > 0) perkPairs.Add(pidStr + ":" + lvl);
    }
    string perks = String.Join(",", perkPairs.ToArray());
    sb.Append("P").Append(b.Id).Append("=");
    sb.Append("Team:").Append(b.Team);
    sb.Append("|Rerolls:").Append(b.Credits);
    sb.Append("|Losses:").Append(b.Losses);
    sb.Append("|Kills:").Append(b.Kills);
    sb.Append("|Deaths:").Append(b.Deaths);
    sb.Append("|Stats:").Append(b.PerksPicked).Append(',').Append(b.RerollsUsed).Append(',').Append(b.SkipsUsed).Append(',').Append(b.WeaponsPicked);
    sb.Append("|Weapons:").Append(weps);
    if (b.SteamId != 0UL) sb.Append("|Steam:").Append(b.SteamId.ToString(Inv));
    sb.Append("|Perks:").Append(perks);
    var cursePairs = new List<string>();
    foreach (var ck in b.CurseRounds.OrderBy(x => x.Key, StringComparer.Ordinal)) {
     if (ck.Value > 0 && b.Level(ck.Key) > 0) cursePairs.Add(ck.Key + ":" + ck.Value);
    }
    if (cursePairs.Count > 0) sb.Append("|Curses:").Append(String.Join(",", cursePairs.ToArray()));
    if (b.PendingGuaranteedTargets.Count > 0) sb.Append("|GuarTargets:").Append(String.Join(",", b.PendingGuaranteedTargets.ToArray()));
    if (b.SoulDebtUsedFallback) sb.Append("|SoulFallback:1");
    sb.AppendLine();
   }
   return sb.ToString();
  }

  public static MatchSaveData Deserialize(string text) {
   if (String.IsNullOrEmpty(text)) return null;
   text = text.TrimStart('\uFEFF');
   var data = new MatchSaveData();
   using (var sr = new StringReader(text)) {
    string line;
    while ((line = sr.ReadLine()) != null) {
     line = line.Trim();
     if (line.Length == 0 || line[0] == '#') continue;
     int eq = line.IndexOf('=');
     if (eq <= 0) continue;
     string key = line.Substring(0, eq).Trim();
     string val = line.Substring(eq + 1).Trim();
     int iv;
     float fv;
     if (key == "Round" && int.TryParse(val, out iv)) data.Round = Math.Max(0, iv);
     else if (key == "Goal" && int.TryParse(val, out iv)) data.Goal = Math.Max(1, iv);
     else if (key == "Seed" && int.TryParse(val, out iv)) data.Seed = iv;
     else if (key == "Draws" && int.TryParse(val, out iv)) data.Draws = Math.Max(0, iv);
     else if (key == "FastestRound" && float.TryParse(val, NumberStyles.Float, Inv, out fv)) data.FastestRoundSeconds = Math.Max(0f, fv);
     else if (key == "LongestRound" && float.TryParse(val, NumberStyles.Float, Inv, out fv)) data.LongestRoundSeconds = Math.Max(0f, fv);
     else if (key == "TotalSeconds" && float.TryParse(val, NumberStyles.Float, Inv, out fv)) data.TotalMatchSeconds = Math.Max(0f, fv);
     else if (key == "Scores") {
      if (val.Length > 0) {
       string[] pairs = val.Split(',');
       for (int i = 0; i < pairs.Length; i++) {
        string[] kv = pairs[i].Split(':');
        int t, s;
        if (kv.Length == 2 && int.TryParse(kv[0].Trim(), out t) && int.TryParse(kv[1].Trim(), out s)) {
         data.Scores[t] = Math.Max(0, s);
        }
       }
      }
     } else if (key.Length >= 2 && (key[0] == 'P' || key[0] == 'p')) {
      int pid;
      if (!int.TryParse(key.Substring(1), out pid) || pid < 1 || pid > 4) continue;
      var bs = new BuildSnapshot { Id = pid };
      string[] segs = val.Split('|');
      for (int i = 0; i < segs.Length; i++) {
       int col = segs[i].IndexOf(':');
       if (col <= 0) continue;
       string sk = segs[i].Substring(0, col).Trim().ToLowerInvariant();
       string sv = segs[i].Substring(col + 1).Trim();
       if (sk == "team" && int.TryParse(sv, out iv)) bs.Team = Math.Max(0, iv);
       else if (sk == "steam") { ulong ulv; if (ulong.TryParse(sv, NumberStyles.Integer, Inv, out ulv)) bs.SteamId = ulv; }
       else if (sk == "rerolls" && int.TryParse(sv, out iv)) bs.Credits = Math.Max(0, iv);
       else if (sk == "losses" && int.TryParse(sv, out iv)) bs.Losses = Math.Max(0, iv);
       else if (sk == "kills" && int.TryParse(sv, out iv)) bs.Kills = Math.Max(0, iv);
       else if (sk == "deaths" && int.TryParse(sv, out iv)) bs.Deaths = Math.Max(0, iv);
       else if (sk == "stats" && sv.Length > 0) {
        string[] st = sv.Split(',');
        int v;
        if (st.Length > 0 && int.TryParse(st[0].Trim(), out v)) bs.PerksPicked = Math.Max(0, v);
        if (st.Length > 1 && int.TryParse(st[1].Trim(), out v)) bs.RerollsUsed = Math.Max(0, v);
        if (st.Length > 2 && int.TryParse(st[2].Trim(), out v)) bs.SkipsUsed = Math.Max(0, v);
        if (st.Length > 3 && int.TryParse(st[3].Trim(), out v)) bs.WeaponsPicked = Math.Max(0, v);
       } else if (sk == "weapons" && sv.Length > 0) {
        string[] ws = sv.Split(',');
        for (int j = 0; j < ws.Length; j++) {
         string w = ws[j].Trim();
         if (w.Length > 0 && !bs.Weapons.Contains(w)) bs.Weapons.Add(w);
        }
       } else if (sk == "perks" && sv.Length > 0) {
        string[] ps = sv.Split(',');
        for (int j = 0; j < ps.Length; j++) {
         string[] pkv = ps[j].Split(':');
         int lvl;
         if (pkv.Length == 2 && int.TryParse(pkv[1].Trim(), out lvl) && lvl > 0) {
          string pidStr = pkv[0].Trim();
          if (Catalog.Perk(pidStr) != null) {
           bs.Levels[pidStr] = lvl;
           if (!bs.PerkOrder.Contains(pidStr)) bs.PerkOrder.Add(pidStr);
          }
         }
        }
       } else if (sk == "curses" && sv.Length > 0) {
        string[] cs = sv.Split(',');
        for (int j = 0; j < cs.Length; j++) {
         string[] ckv = cs[j].Split(':');
         int rem;
         if (ckv.Length == 2 && int.TryParse(ckv[1].Trim(), out rem) && rem > 0) {
          string cidStr = ckv[0].Trim();
          if (Catalog.Perk(cidStr) != null) bs.CurseRounds[cidStr] = rem;
         }
        }
       } else if (sk == "guarrare") {
        if (sv == "1" || sv.Equals("true", StringComparison.OrdinalIgnoreCase)) bs.PendingGuaranteedTargets.Add("");
       } else if (sk == "guartargets" && sv.Length > 0) {
        string[] gt = sv.Split(',');
        for (int j = 0; j < gt.Length; j++) bs.PendingGuaranteedTargets.Add(gt[j].Trim());
       } else if (sk == "soulfallback") {
        bs.SoulDebtUsedFallback = sv == "1" || sv.Equals("true", StringComparison.OrdinalIgnoreCase);
       }
      }
      data.Builds.Add(bs);
     }
    }
   }
   return data.Builds.Count > 0 ? data : null;
  }

  // Saves ONLY the single most recent completed, unfinished round in BoplDraft_Save_Latest.txt.
  // Never overwrites the saved match with an empty Round 0 initial draft or an already-finished match!
  public static void SaveRoundSnapshot(Engine match) {
   if (match == null || match.Rounds < 1 || match.Finished || String.IsNullOrEmpty(DraftConfig.LatestSavePath)) return;
   try {
    string content = Serialize(match);
    File.WriteAllText(DraftConfig.LatestSavePath, content, new UTF8Encoding(false));
   } catch { }
  }

  public static bool HasLatestSave() {
   return !String.IsNullOrEmpty(DraftConfig.LatestSavePath) && File.Exists(DraftConfig.LatestSavePath);
  }

  public static MatchSaveData LoadLatestSave() {
   return LoadFromFile(DraftConfig.LatestSavePath);
  }

  public static string DescribeLatestSave() {
   var d = LoadLatestSave();
   if (d == null) return "No saved match found";
   string sc = String.Join("-", d.Scores.OrderBy(x => x.Key).Select(x => x.Value.ToString()).ToArray());
   int totalPerks = 0;
   for (int i = 0; i < d.Builds.Count; i++) totalPerks += d.Builds[i].Levels.Count;
   return "Round " + d.Round + "  |  " + d.Builds.Count + "P  |  Score " + (String.IsNullOrEmpty(sc) ? "0-0" : sc) + "  |  " + totalPerks + " perks";
  }

  public static List<string> ListSavedFiles() {
   var result = new List<string>();
   if (HasLatestSave()) result.Add(DraftConfig.LatestSavePath);
   return result;
  }

  public static MatchSaveData LoadFromFile(string path) {
   if (String.IsNullOrEmpty(path) || !File.Exists(path)) return null;
   try {
    return Deserialize(File.ReadAllText(path, Encoding.UTF8));
   } catch { return null; }
  }
 }
}
