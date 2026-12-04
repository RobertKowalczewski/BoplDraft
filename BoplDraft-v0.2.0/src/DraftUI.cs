using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BoplDraft {
 public sealed class DraftUI : MonoBehaviour {
  static readonly Color Ink = new Color32(13, 20, 30, 255);
  static readonly Color Panel = new Color32(26, 39, 50, 255);
  static readonly Color CardBg = new Color32(39, 53, 67, 255);
  static readonly Color Muted = new Color32(169, 190, 204, 255);
  static readonly Color White = new Color32(246, 250, 247, 255);
  static readonly Color Mint = new Color32(133, 238, 189, 255);
  static readonly Color Coral = new Color32(255, 162, 143, 255);
  static readonly Color Gold = new Color32(255, 202, 105, 255);
  static readonly Color[] RarityColors = {
   new Color32(181, 196, 211, 255), // Common
   new Color32(142, 152, 255, 255), // Rare
   new Color32(255, 202, 105, 255)  // Unique
  };
  static readonly Color[] PlayerColors = {
   new Color32(255, 174, 94, 255),
   new Color32(113, 200, 255, 255),
   new Color32(158, 225, 132, 255),
   new Color32(224, 150, 245, 255)
  };

  bool settings, inspector, stylesReady;
  int focus = -1, lastTurn = -1;
  bool usingKeyboardNav;
  Vector2 lastMousePos = new Vector2(-9999f, -9999f);
  DraftPhase lastPhase;
  Card lastReplacement;
  readonly Vector2[] inspectScrolls = new Vector2[4];
  GUIStyle title, subtitle, label, small, center, body, button, selected;
  Texture2D white, backdrop, roundedTexture;
  GUIStyle roundedStyle;
  readonly Dictionary<string, GUIStyle> textStyles = new Dictionary<string, GUIStyle>();
  float lastNav;
  string error = "";
  string configNotice = "";
  int saveFileCursor;
  List<string> cachedSaveFiles = new List<string>();
  System.Action pending;
  internal bool HasTicked { get; private set; }
  internal bool HasRendered { get; private set; }
  bool guiEntered, legacyError;
  int lastToggleFrame = -1;

  public void Awake() { Plugin.Diagnostic("Draft UI Awake reached"); }
  public void OnEnable() { Plugin.Diagnostic("Draft UI OnEnable reached"); }
  public void Start() { Plugin.Diagnostic("Draft UI Start reached"); }
  public void OnDestroy() {
   if (roundedTexture != null) Destroy(roundedTexture);
   if (backdrop != null) Destroy(backdrop);
   Plugin.Diagnostic("Draft UI destroyed");
  }

  void RefreshSaveList() {
   cachedSaveFiles = MatchSaveManager.ListSavedFiles();
   if (saveFileCursor >= cachedSaveFiles.Count) saveFileCursor = 0;
  }

  void ToggleSettings(string source) {
   if (Plugin.Modal || (Plugin.Active && !GameSession.inMenus) || lastToggleFrame == Time.frameCount) return;
   lastToggleFrame = Time.frameCount;
   settings = !settings;
   if (settings) RefreshSaveList();
   Plugin.Diagnostic("Settings " + (settings ? "opened" : "closed") + " via " + source);
  }

  void Update() {
   try {
    if (!HasTicked) { HasTicked = true; Plugin.Diagnostic("Draft UI Update reached; frame=" + Time.frameCount); }
    DraftNet.Tick();
    if (pending != null) { var action = pending; pending = null; action(); lastNav = Time.realtimeSinceStartup; return; }
    var k = Keyboard.current;
    bool toggle = k != null && k.f8Key.wasPressedThisFrame;
    bool tab = k != null && k.tabKey.wasPressedThisFrame;
    if (toggle) ToggleSettings("Input System F8");
    if (!toggle) {
     try { if (Input.GetKeyDown(KeyCode.F8)) ToggleSettings("legacy F8"); }
     catch (Exception e) { if (!legacyError) { legacyError = true; Plugin.Diagnostic("Legacy input unavailable: " + e.Message); } }
    }
    if (tab && Plugin.Active && Plugin.Match != null) inspector = !inspector;
    if (!Plugin.Active) { inspector = false; return; }
    if (!Plugin.Modal) return;
    settings = false;
    if (Plugin.State == DraftPhase.Syncing || Plugin.State == DraftPhase.SettlingWait || Plugin.State == DraftPhase.Reveal) return;
    if ((Plugin.State == DraftPhase.Initial || Plugin.State == DraftPhase.Draft) && !DraftNet.CanLocalAct) return;

    int id = Plugin.Turn == null ? -1 : Plugin.Turn.Id;
    if (id != lastTurn || lastPhase != Plugin.State || lastReplacement != Plugin.Replacement) {
     focus = -1; usingKeyboardNav = false;
     lastTurn = id; lastPhase = Plugin.State; lastReplacement = Plugin.Replacement;
     if (Plugin.State == DraftPhase.Ready) RefreshSaveList();
    }
    if (inspector) return;
    int count = NavigationCount();
    if (count <= 0) return;
    int delta = 0; bool choose = false, reroll = false, back = false;
    if (k != null) {
     if (k.leftArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) delta = -1;
     if (k.rightArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) delta = 1;
     choose = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
     reroll = k.rKey.wasPressedThisFrame;
     back = k.backspaceKey.wasPressedThisFrame;
     if (Plugin.State == DraftPhase.Initial || Plugin.State == DraftPhase.Draft) {
      if (Plugin.Replacement == null) {
       if (k.digit1Key.wasPressedThisFrame && Plugin.Cards.Count >= 1) { focus = 0; choose = true; }
       if (k.digit2Key.wasPressedThisFrame && Plugin.Cards.Count >= 2) { focus = 1; choose = true; }
       if (k.digit3Key.wasPressedThisFrame && Plugin.Cards.Count >= 3) { focus = 2; choose = true; }
       if (k.digit4Key.wasPressedThisFrame && Plugin.Cards.Count >= 4) { focus = 3; choose = true; }
      }
     }
    }
    foreach (var pad in Gamepad.all) {
     if (pad.dpad.left.wasPressedThisFrame || pad.dpad.up.wasPressedThisFrame) delta = -1;
     if (pad.dpad.right.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) delta = 1;
     if (pad.buttonSouth.wasPressedThisFrame) choose = true;
     if (pad.buttonNorth.wasPressedThisFrame) reroll = true;
     if (pad.buttonEast.wasPressedThisFrame) back = true;
    }
    if (delta != 0) {
     usingKeyboardNav = true;
     focus = focus < 0 ? (delta > 0 ? 0 : count - 1) : ((focus + delta + count) % count);
    }
    if (focus >= count) focus = count - 1;
    if (Time.realtimeSinceStartup - lastNav < 0.16f) return;
    if (back && Plugin.Replacement != null) { Plugin.Replacement = null; lastNav = Time.realtimeSinceStartup; return; }
    if (reroll && (Plugin.State == DraftPhase.Initial || Plugin.State == DraftPhase.Draft) && Plugin.Replacement == null) { Plugin.Reroll(); lastNav = Time.realtimeSinceStartup; return; }
    if (choose) {
     int target = focus >= 0 ? focus : (Plugin.State == DraftPhase.Ready || Plugin.State == DraftPhase.Complete ? 0 : -1);
     if (target >= 0) { Activate(target); lastNav = Time.realtimeSinceStartup; }
    }
   } catch (Exception e) {
    if (error != e.Message) { error = e.Message; Plugin.Error(e); }
   }
  }

  void QueueUI(System.Action a) { if (pending == null) pending = a; }

  int NavigationCount() {
   if (Plugin.State == DraftPhase.Ready || Plugin.State == DraftPhase.Complete) return 1;
   if (Plugin.Turn == null) return 0;
   if (Plugin.Replacement != null) return Plugin.Turn.Weapons.Count + 1;
   return Plugin.Cards.Count + (Plugin.Turn.Credits > 0 ? 1 : 0);
  }

  void Activate(int index) {
   if (Plugin.State == DraftPhase.Ready || Plugin.State == DraftPhase.Complete) { Plugin.Continue(false); return; }
   if (Plugin.Turn == null || !DraftNet.CanLocalAct) return;
   if (Plugin.Replacement != null) {
    if (index >= Plugin.Turn.Weapons.Count) { Plugin.Replacement = null; return; }
    Plugin.Commit(Plugin.Replacement, index);
    return;
   }
   if (index >= Plugin.Cards.Count) { Plugin.Reroll(); return; }
   Plugin.Pick(index);
  }

  GUIStyle Text(int size, Color color, TextAnchor anchor, bool bold = false) {
   string key = size + "/" + color.GetHashCode() + "/" + anchor + "/" + bold;
   GUIStyle style;
   if (textStyles.TryGetValue(key, out style)) return style;
   style = new GUIStyle(GUI.skin.label);
   style.fontSize = size;
   style.normal.textColor = color;
   style.alignment = anchor;
   style.wordWrap = true;
   style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
   style.padding = new RectOffset(0, 0, 0, 0);
   textStyles[key] = style;
   return style;
  }

  Texture2D MakeRounded() {
   int n = 40, rad = 12;
   var t = new Texture2D(n, n, TextureFormat.RGBA32, false);
   var px = new Color[n * n];
   for (int y = 0; y < n; y++)
    for (int x = 0; x < n; x++) {
     float dx = Mathf.Max(0, rad - Mathf.Min(x, n - 1 - x));
     float dy = Mathf.Max(0, rad - Mathf.Min(y, n - 1 - y));
     float a = Mathf.Clamp01(rad + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
     px[y * n + x] = new Color(1, 1, 1, a);
    }
   t.SetPixels(px); t.Apply(); return t;
  }

  Texture2D MakeBackdrop() {
   int w = 320, h = 180;
   var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
   var px = new Color[w * h];
   for (int y = 0; y < h; y++)
    for (int x = 0; x < w; x++) {
     float a = x / (float)w, b = y / (float)h;
     Color c = Color.Lerp(new Color32(10, 19, 30, 255), new Color32(25, 52, 61, 255), Mathf.Clamp01(0.65f * b + 0.25f * a));
     if ((x % 12 == 0) && (y % 12 == 0)) c = Color.Lerp(c, new Color32(103, 157, 154, 255), 0.18f);
     px[y * w + x] = c;
    }
   t.SetPixels(px); t.Apply(); return t;
  }

  void Styles() {
   if (stylesReady) return;
   white = Texture2D.whiteTexture;
   roundedTexture = MakeRounded();
   backdrop = MakeBackdrop();
   roundedStyle = new GUIStyle();
   roundedStyle.normal.background = roundedTexture;
   roundedStyle.border = new RectOffset(13, 13, 13, 13);
   title = Text(34, White, TextAnchor.MiddleLeft, true);
   subtitle = Text(17, Muted, TextAnchor.MiddleLeft);
   label = Text(19, White, TextAnchor.MiddleLeft, true);
   small = Text(14, Muted, TextAnchor.MiddleLeft);
   body = Text(17, White, TextAnchor.MiddleLeft);
   center = Text(22, White, TextAnchor.MiddleCenter, true);
   button = Text(16, White, TextAnchor.MiddleCenter, true);
   selected = Text(16, Ink, TextAnchor.MiddleCenter, true);
   stylesReady = true;
  }

  void Round(Rect r, Color color) {
   if (Event.current.type != EventType.Repaint) return;
   var old = GUI.color; GUI.color = color;
   roundedStyle.Draw(r, GUIContent.none, false, false, false, false);
   GUI.color = old;
  }

  Color Alpha(Color c, float a) { c.a = a; return c; }
  void Fill(Rect r, Color color) { var old = GUI.color; GUI.color = color; GUI.DrawTexture(r, white); GUI.color = old; }
  void Border(Rect r, Color color, float width = 2) {
   Fill(new Rect(r.x, r.y, r.width, width), color);
   Fill(new Rect(r.x, r.yMax - width, r.width, width), color);
   Fill(new Rect(r.x, r.y, width, r.height), color);
   Fill(new Rect(r.xMax - width, r.y, width, r.height), color);
  }
  void TextAt(Rect r, string value, GUIStyle style) { GUI.Label(r, value, style); }

  bool Action(Rect r, string value, bool highlighted = false, bool enabled = true) {
   bool active = enabled && GUI.enabled;
   bool hover = active && r.Contains(Event.current.mousePosition);
   Color c = highlighted ? Mint : hover ? (Color)new Color32(61, 79, 91, 255) : CardBg;
   Round(r, enabled ? c : Panel);
   TextAt(r, value, highlighted ? selected : enabled ? button : Text(15, Muted, TextAnchor.MiddleCenter, true));
   bool prev = GUI.enabled; GUI.enabled = active;
   bool hit = GUI.Button(r, GUIContent.none, GUIStyle.none);
   GUI.enabled = prev;
   return hit;
  }

  void Icon(Rect r, string weapon) {
   NamedSprite e;
   if (String.IsNullOrEmpty(weapon) || !Plugin.Native.TryGetValue(weapon, out e) || e.sprite == null) {
    TextAt(r, "?", center); return;
   }
   var sprite = e.sprite;
   try {
    var tex = sprite.texture;
    var tr = sprite.textureRect;
    float a = tr.width / tr.height;
    Rect dest = r;
    if (a > 1) { dest.height = r.width / a; dest.y += 0.5f * (r.height - dest.height); }
    else { dest.width = r.height * a; dest.x += 0.5f * (r.width - dest.width); }
    GUI.DrawTextureWithTexCoords(dest, tex, new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height), true);
   } catch { TextAt(r, weapon, center); }
  }

  string DescribeWeapon(string w) {
   switch (w) {
    case "Rock": return "Lethal, momentum-preserving rolling boulder transformation.";
    case "Dash": return "Burst swiftly in an aimed direction.";
    case "Bow": return "Aim and fire a lethal arrow.";
    case "Black Hole": return "Summon a persistent gravitational singularity.";
    case "Roll": return "Charge and race around platform surfaces.";
    case "Drill": return "Tunnel through terrain and steer underground.";
    case "Magnet Gun": return "Pull, capture, and launch objects or slimes.";
    case "Teleport": return "Swap objects and players between two portals.";
    case "Revival": return "Place a resurrection marker for extra life.";
    case "Smoke": return "Throw a flammable smoke cloud grenade.";
    case "Gust": return "Repel nearby players, projectiles, and platforms.";
    case "Platform": return "Transform into a resizable solid platform.";
    case "Engine": return "Attach a rocket thruster to terrain.";
    case "Throw": return "Rip up and hurl a chunk of terrain.";
    case "Grappling Hook": return "Latch onto targets to swing, reel, or trap.";
    case "Mine": return "Deploy a proximity-chasing explosive mine.";
    case "Missile": return "Guide a rocket and release to boost.";
    case "Meteor": return "Charge and slam down with heavy knockback.";
    case "Beam": return "Channel a devastating continuous laser beam.";
    case "Grenade": return "Cook and throw a bouncing explosive.";
    case "Spike": return "Plant a lethal spike onto any surface.";
    case "Blink Gun": return "Temporarily blink targets out of reality.";
    case "Growth Ray": return "Enlarge players, objects, and terrain.";
    case "Shrink Ray": return "Shrink targets or destabilize black holes.";
    case "Push": return "Directly push and steer platforms.";
    case "Invisibility": return "Turn invisible to ambush or escape.";
    case "Time Stop": return "Freeze everyone else in time briefly.";
    case "Tesla Coil": return "Place coils connected by lethal electricity.";
    case "Duplicator": return "Duplicate projectiles, terrain, and slimes.";
    default: return "Vanilla Bopl Battle weapon.";
   }
  }

  void OnGUI() {
   try {
    if (!guiEntered) { guiEntered = true; Plugin.Diagnostic("Draft UI OnGUI reached"); }
    Styles();
    var before = GUI.matrix; int oldDepth = GUI.depth;
    float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
    if (scale <= 0) return;
    GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2, (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
    try {
     GUI.depth = -1000;
     if (Event.current != null && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.F8) { ToggleSettings("IMGUI F8"); Event.current.Use(); }
     if (Plugin.Modal) {
      bool prevEnabled = GUI.enabled;
      if (inspector) GUI.enabled = false;
      Modal();
      GUI.enabled = prevEnabled;
      if (inspector && Plugin.Match != null) Inspect();
      MarkRendered();
      return;
     }
     // Zero buttons or HUD clutter while a round is actively playing; press TAB anytime for builds + scores!
     if (Plugin.Active && Plugin.Match != null) {
      if (inspector) Inspect();
      MarkRendered();
      return;
     }
     if (DraftNet.IsOnlineSession && GameSession.inMenus) OnlineLobbyBadge();
     if (Action(new Rect(1093, 12, 168, 38), "DRAFT  /  F8")) ToggleSettings("button");
     if (settings) SettingsPanel();
     MarkRendered();
    } finally { GUI.matrix = before; GUI.depth = oldDepth; }
   } catch (Exception e) { if (error != e.Message) { error = e.Message; Plugin.Error(e); } }
  }

  void MarkRendered() { if (!HasRendered) { HasRendered = true; Plugin.Diagnostic("Draft UI first successful render"); } }

  void OnlineLobbyBadge() {
   int modded = DraftNet.ModdedCountInLobby(), total = DraftNet.TotalLobbyCount();
   bool ready = DraftNet.OnlineDraftReadyForLobby();
   bool hostOn = DraftNet.HostDraftEnabled;
   Color accent = ready ? Mint : (!hostOn ? Muted : (total <= 1 ? Gold : Coral));
   string text;
   if (total <= 1) text = hostOn ? "ONLINE DRAFT: WAITING FOR FRIENDS" : "ONLINE DRAFT: OFF";
   else if (!hostOn) text = "ONLINE DRAFT: OFF (HOST)";
   else if (ready) text = "ONLINE DRAFT READY  (" + modded + "/" + total + ")  ·  FIRST TO " + DraftNet.HostDraftGoal;
   else text = "ONLINE: " + modded + "/" + total + " MODDED  (VANILLA FALLBACK)";
   Rect r = new Rect(695, 12, 386, 38);
   Round(r, Alpha(Ink, 0.9f));
   Border(r, accent, 1.5f);
   TextAt(r, text, Text(14, accent, TextAnchor.MiddleCenter, true));
  }

  string Scores() {
   if (Plugin.Match == null) return "";
   return String.Join("   ", Plugin.Match.Scores.OrderBy(x => x.Key).Select(x => "T" + (x.Key + 1) + " " + x.Value + "/" + Plugin.Match.Goal).ToArray());
  }

  void SettingsPanel() {
   bool onlineLobby = DraftNet.IsOnlineSession && GameSession.inMenus;
   bool isHost = !DraftNet.IsOnlineSession || DraftNet.IsHost;
   Rect p = new Rect(804, 62, 456, onlineLobby ? 530 : 460);
   Fill(p, Ink); Border(p, Mint);
   TextAt(new Rect(826, 74, 412, 42), "DRAFT SETTINGS", title);
   TextAt(new Rect(826, 118, 412, 26), DraftNet.IsOnlineSession ? (isHost ? "ONLINE LOBBY HOST / synced to peers" : "ONLINE LOBBY CLIENT / controlled by host") : "LOCAL & PRIVATE ONLINE MODE", subtitle);
   bool editable = !Plugin.Active && isHost;
   bool enabled = DraftNet.IsOnlineSession && !isHost ? DraftNet.HostDraftEnabled : Plugin.Enabled.Value;
   int goal = DraftNet.IsOnlineSession && !isHost ? DraftNet.HostDraftGoal : Mathf.Clamp(Plugin.Goal.Value, 1, 30);
   if (Action(new Rect(826, 154, 412, 38), enabled ? "Draft mode: ON" : "Draft mode: OFF", enabled, editable)) {
    Plugin.Enabled.Value = !Plugin.Enabled.Value; DraftNet.NotifyConfigChanged();
   }
   TextAt(new Rect(826, 202, 280, 34), "First to " + goal + " wins", label);
   if (Action(new Rect(1110, 200, 56, 36), "-", false, editable && goal > 1)) { Plugin.Goal.Value = Math.Max(1, Plugin.Goal.Value - 1); DraftNet.NotifyConfigChanged(); }
   if (Action(new Rect(1176, 200, 56, 36), "+", false, editable && goal < 30)) { Plugin.Goal.Value = Math.Min(30, Plugin.Goal.Value + 1); DraftNet.NotifyConfigChanged(); }

   int enabledPerks = Catalog.Perks.Count(x => x.Enabled);
   if (Action(new Rect(826, 248, 412, 36), "RELOAD PERKS CONFIG  (" + enabledPerks + "/" + Catalog.Perks.Count + " ON)", false, isHost)) {
    DraftConfig.LoadOrGenerateConfigFile();
    if (DraftNet.IsOnlineSession && DraftNet.IsHost && Plugin.Active) DraftNet.BroadcastConfigSync();
    configNotice = "Reloaded BoplDraft_Perks.ini (" + Catalog.Perks.Count(x => x.Enabled) + " enabled)";
   }
   TextAt(new Rect(826, 288, 412, 36), String.IsNullOrEmpty(configNotice) ? "Edit BepInEx/config/BoplDraft_Perks.ini to tweak % / rarities / toggles." : configNotice, Text(13, Mint, TextAnchor.MiddleLeft));

   // Quick-Load Save selector (usable before/during match as Host)
   string saveLabel = cachedSaveFiles.Count == 0 ? "No saved rounds found" : Path.GetFileName(cachedSaveFiles[saveFileCursor % cachedSaveFiles.Count]);
   TextAt(new Rect(826, 330, 412, 22), "SAVED ROUND: " + saveLabel, Text(13, Gold, TextAnchor.MiddleLeft, true));
   if (Action(new Rect(826, 355, 198, 34), "NEXT SAVE FILE", false, cachedSaveFiles.Count > 1)) {
    saveFileCursor = (saveFileCursor + 1) % cachedSaveFiles.Count;
   }
   bool canLoadNow = cachedSaveFiles.Count > 0 && isHost && Plugin.Active && Plugin.Match != null;
   if (Action(new Rect(1034, 355, 204, 34), "QUICK LOAD NOW", false, canLoadNow)) {
    var data = MatchSaveManager.LoadFromFile(cachedSaveFiles[saveFileCursor % cachedSaveFiles.Count]);
    if (data != null) { DraftNet.HostApplyLoadedSave(data); configNotice = "Loaded " + saveLabel; settings = false; }
   }

   if (onlineLobby) {
    int modded = DraftNet.ModdedCountInLobby(), total = DraftNet.TotalLobbyCount();
    var missing = DraftNet.MissingModNames();
    string peerLine = missing.Count == 0 ? (total <= 1 ? "Invite friends to your private lobby." : "All " + modded + "/" + total + " lobby players have Bopl Draft!") : ("Missing mod: " + String.Join(", ", missing.ToArray()));
    TextAt(new Rect(826, 404, 412, 48), peerLine, Text(14, missing.Count == 0 && total > 1 ? Mint : Gold, TextAnchor.MiddleLeft, true));
    TextAt(new Rect(826, 458, 412, 60), Plugin.Active ? "Settings lock for the active match." : Plugin.Status, small);
   } else {
    TextAt(new Rect(826, 404, 412, 48), Plugin.Active ? "Quick Load works on the Ready / Draft screen." : Plugin.Status, small);
   }
  }

  void Modal() {
   GUI.DrawTexture(new Rect(0, 0, 1280, 720), backdrop);
   Fill(new Rect(0, 0, 1280, 5), Mint);
   TextAt(new Rect(34, 18, 460, 40), Plugin.Online ? "BOPL DRAFT  ·  ONLINE" : "BOPL DRAFT", title);
   TextAt(new Rect(37, 58, 760, 24), Plugin.RoundMessage, subtitle);
   if (Plugin.Match != null) {
    Round(new Rect(850, 22, 396, 54), Alpha(Ink, 0.82f));
    TextAt(new Rect(862, 28, 372, 42), Scores(), Text(21, White, TextAnchor.MiddleCenter, true));
   }
   if (Plugin.State == DraftPhase.Syncing || Plugin.State == DraftPhase.SettlingWait) { WaitingModal(); return; }
   if (Plugin.State == DraftPhase.Ready || Plugin.State == DraftPhase.Complete) { Summary(); return; }

   var b = Plugin.Turn;
   if (b == null) return;
   bool isReveal = Plugin.State == DraftPhase.Reveal;
   bool canAct = DraftNet.CanLocalAct && !isReveal;
   Color pc = PlayerColors[(b.Id - 1 + 4) % 4];
   string playerName = DraftNet.PlayerLabel(b.Id);

   Round(new Rect(36, 98, 240, 48), pc);
   TextAt(new Rect(42, 101, 228, 42), playerName, Text(16, Ink, TextAnchor.MiddleCenter, true));

   string headline;
   if (isReveal) headline = playerName + " CHOSE A CARD!";
   else if (canAct) headline = Plugin.State == DraftPhase.Initial ? "Choose your starting weapon" : (Plugin.Replacement != null ? "Replace a weapon" : "Choose your next card");
   else headline = "Spectating " + playerName + "...";
   TextAt(new Rect(292, 96, 650, 31), headline, Text(25, isReveal ? Mint : (canAct ? White : Gold), TextAnchor.MiddleLeft, true));

   string sub;
   if (isReveal) sub = "Locking in choice...";
   else if (canAct) sub = Plugin.State == DraftPhase.Initial ? "Pick 1 starting weapon. Build your perks every round you lose." : "Common: infinite tiers  |  Rare: 3 tiers  |  Unique: 1 tier";
   else sub = "Live spectator view  |  Press TAB to inspect builds";
   TextAt(new Rect(294, 129, 680, 20), sub, small);

   int perLoss = Math.Max(1, DraftConfig.Settings.LossesPerReroll);
   int lossRem = b.Losses % perLoss;
   TextAt(new Rect(960, 98, 282, 26), "REROLLS  " + b.Credits + " / " + DraftConfig.Settings.MaxRerolls, Text(19, Gold, TextAnchor.MiddleRight, true));
   TextAt(new Rect(960, 124, 282, 20), (b.Credits >= DraftConfig.Settings.MaxRerolls ? "MAX REROLLS" : (lossRem + "/" + perLoss + " losses to +1")), Text(13, Muted, TextAnchor.MiddleRight));

   if (canAct && Plugin.Replacement != null) { Loadout(b); return; }

   int count = Plugin.Cards.Count;
   float width = count <= 3 ? 372 : 289;
   float gap = count <= 3 ? 22 : 14;
   float startX = (1280 - count * width - (count - 1) * gap) / 2f;

   int activeCard = -1;
   if (canAct && !inspector) {
    Vector2 mp = Event.current.mousePosition;
    if ((mp - lastMousePos).sqrMagnitude > 2f) {
     lastMousePos = mp;
     usingKeyboardNav = false;
     focus = -1;
    }
    int mouseCard = -1;
    for (int i = 0; i < count; i++) {
     Rect hr = new Rect(startX + i * (width + gap), 166, width, 412);
     if (hr.Contains(mp)) { mouseCard = i; break; }
    }
    activeCard = usingKeyboardNav ? (focus >= 0 && focus < count ? focus : -1) : mouseCard;
    if (Event.current.type == EventType.Repaint) {
     sbyte localHover = (sbyte)activeCard;
     Plugin.HoveredCardIndex = localHover;
     DraftNet.SendHoverIfChanged(localHover);
    }
   }

   for (int i = 0; i < count; i++) {
    Rect r = new Rect(startX + i * (width + gap), 166, width, 412);
    DrawCard(r, Plugin.Cards[i], b, i, canAct && !inspector, isReveal, activeCard == i);
   }

   Round(new Rect(36, 594, 1208, 82), Alpha(Ink, 0.88f));
   int maxSlots = b.MaxWeaponSlots;
   TextAt(new Rect(52, 600, 340, 18), "ACTIVE WEAPONS  " + b.Weapons.Count + " / " + maxSlots, Text(13, Muted, TextAnchor.MiddleLeft, true));
   for (int j = 0; j < 3; j++) {
    Rect slot = new Rect(52 + j * 128, 622, 116, 43);
    bool locked = j >= maxSlots;
    Round(slot, locked ? Alpha(Coral, 0.16f) : Panel);
    if (j < b.Weapons.Count) {
     Icon(new Rect(slot.x + 5, slot.y + 5, 32, 32), b.Weapons[j]);
     TextAt(new Rect(slot.x + 40, slot.y + 1, 73, 41), b.Weapons[j], Text(13, White, TextAnchor.MiddleLeft, true));
    } else {
     TextAt(slot, locked ? "LOCKED" : "EMPTY", Text(12, locked ? Coral : Muted, TextAnchor.MiddleCenter, locked));
    }
   }

   TextAt(new Rect(454, 603, 440, 26), b.Levels.Count + " perks  |  " + Plugin.Queue.Count + " waiting in queue", label);
   TextAt(new Rect(454, 634, 440, 30), isReveal ? "Advancing to next player..." : (canAct ? "Pick a weapon or permanent perk" : ("Watching " + playerName + " decide")), Text(15, isReveal ? Mint : Muted, TextAnchor.MiddleLeft));

   if (canAct) {
    if (Action(new Rect(925, 608, 300, 53), "REROLL  (" + b.Credits + ")  /  R", usingKeyboardNav && focus == count, !inspector && b.Credits > 0)) QueueUI(() => Plugin.Reroll());
    TextAt(new Rect(37, 685, 1205, 25), "Mouse or arrows + Enter  |  1-3 quick select  |  Y or R to reroll  |  TAB to inspect builds", Text(14, Muted, TextAnchor.MiddleCenter));
   } else {
    if (Action(new Rect(925, 608, 300, 53), inspector ? "CLOSE BUILDS  /  TAB" : "INSPECT BUILDS  /  TAB", false, true)) inspector = !inspector;
    TextAt(new Rect(37, 685, 1205, 25), isReveal ? "Choice locked!" : ("Waiting for " + playerName + "  |  Press TAB to inspect builds"), Text(14, isReveal ? Mint : Gold, TextAnchor.MiddleCenter));
   }
  }

  void WaitingModal() {
   Rect box = new Rect(290, 250, 700, 180);
   Round(box, Alpha(Ink, 0.92f));
   Border(box, Mint, 2f);
   string head = Plugin.State == DraftPhase.Syncing ? "SYNCING MATCH WITH HOST..." : "SYNCING ROUND RESULTS...";
   TextAt(new Rect(310, 278, 660, 48), head, Text(28, White, TextAnchor.MiddleCenter, true));
   TextAt(new Rect(310, 336, 660, 54), String.IsNullOrEmpty(Plugin.RoundMessage) ? "Waiting for all online players to finish synchronizing." : Plugin.RoundMessage, Text(17, Muted, TextAnchor.MiddleCenter));
  }

  void DrawCard(Rect baseRect, Card c, Build b, int i, bool canAct, bool isReveal, bool isLocalActive) {
   PerkDef p = c.Kind == Kind.Perk ? Catalog.Perk(c.Id) : null;
   Color rarity = c.Kind == Kind.Weapon ? Mint : (p != null ? RarityColors[(int)p.Rarity] : White);
   bool upgrade = p != null && b.Level(p.Id) > 0;
   bool isPicked = isReveal && Plugin.PickedCardIndex == i;
   bool isOtherDimmed = isReveal && Plugin.PickedCardIndex >= 0 && Plugin.PickedCardIndex != i;
   bool isRemoteHover = !canAct && !isReveal && Plugin.HoveredCardIndex == i;
   bool active = isPicked || isRemoteHover || (canAct && isLocalActive);

   Rect r = baseRect;
   float pulse = 0f;
   if (isPicked) {
    float t = Mathf.Clamp01((Time.realtimeSinceStartup - Plugin.RevealStartedAt) / Mathf.Max(0.2f, DraftConfig.Settings.PickRevealSeconds));
    float pop = Mathf.Sin(Mathf.Min(1f, t * 2.2f) * Mathf.PI * 0.5f) * 14f;
    pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 14f);
    r = new Rect(baseRect.x - pop * 0.5f, baseRect.y - pop * 0.8f, baseRect.width + pop, baseRect.height + pop);
   } else if (isRemoteHover) {
    pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 8f);
    r = new Rect(baseRect.x, baseRect.y - 5f, baseRect.width, baseRect.height);
   }

   float dimAlpha = isOtherDimmed ? 0.35f : 1f;
   Color oldGui = GUI.color;
   if (isOtherDimmed) GUI.color = new Color(1f, 1f, 1f, dimAlpha);

   Round(new Rect(r.x + 3, r.y + 6, r.width, r.height), Alpha(Color.black, 0.38f * dimAlpha));
   Color borderCol = isPicked ? Color.Lerp(rarity, White, 0.35f + 0.35f * pulse) : (isRemoteHover ? Color.Lerp(rarity, Gold, 0.45f * pulse) : (active ? rarity : Alpha(rarity, 0.65f)));
   Round(r, borderCol);
   Rect inner = new Rect(r.x + (isPicked ? 4 : 2), r.y + (isPicked ? 4 : 2), r.width - (isPicked ? 8 : 4), r.height - (isPicked ? 8 : 4));
   Round(inner, CardBg);
   if (active) Round(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), Color.Lerp(CardBg, borderCol, isPicked ? 0.24f : 0.13f));

   Rect tag = new Rect(r.x + 14, r.y + 14, r.width - 28, 28);
   Round(tag, Alpha(rarity, 0.22f));
   string tagText = c.Kind == Kind.Weapon ? "WEAPON" : (p == null ? "PERK" : p.Rarity.ToString().ToUpperInvariant() + (upgrade ? "  /  UPGRADE" : ""));
   if (isPicked) tagText = "CHOSEN  ·  " + tagText;
   else if (isRemoteHover) tagText = "HOVERING  ·  " + tagText;
   TextAt(tag, tagText, Text(13, isPicked ? White : rarity, TextAnchor.MiddleCenter, true));

   Rect art = new Rect(r.x + 14, r.y + 50, r.width - 28, 100);
   Round(art, Alpha(Ink, 0.7f));
   Rect halo = new Rect(art.center.x - 45, art.y + 5, 90, 90);
   Round(halo, Alpha(rarity, 0.18f));
   if (c.Kind == Kind.Weapon) Icon(new Rect(art.center.x - 46, art.y + 6, 92, 88), c.Id);
   else if (p != null && p.Weapon != null) Icon(new Rect(art.center.x - 46, art.y + 6, 92, 88), p.Weapon);
   else TextAt(halo, "GEN", Text(24, rarity, TextAnchor.MiddleCenter, true));

   string name = c.Kind == Kind.Weapon ? c.Id : (p != null ? p.Name : c.Id);
   TextAt(new Rect(r.x + 14, r.y + 158, r.width - 28, 36), name, Text(22, White, TextAnchor.MiddleCenter, true));

   if (c.Kind == Kind.Weapon) {
    TextAt(new Rect(r.x + 16, r.y + 200, r.width - 32, 82), DescribeWeapon(c.Id), Text(16, White, TextAnchor.MiddleCenter));
    Round(new Rect(r.x + 14, r.y + 292, r.width - 28, 48), Alpha(Mint, 0.12f));
    TextAt(new Rect(r.x + 20, r.y + 296, r.width - 40, 40), b.Weapons.Count >= b.MaxWeaponSlots ? "Replace one equipped weapon" : "Add to an empty weapon slot", Text(15, Mint, TextAnchor.MiddleCenter, true));
   } else if (p != null) {
    int level = isPicked ? Math.Max(0, b.Level(p.Id) - 1) : b.Level(p.Id);
    TextAt(new Rect(r.x + 16, r.y + 198, r.width - 120, 22), p.Weapon == null ? "GENERAL PERK" : p.Weapon.ToUpperInvariant(), Text(13, Muted, TextAnchor.MiddleLeft, true));
    if (p.Rarity == Rarity.Rare) {
     float pipX = r.xMax - 86;
     for (int z = 0; z < 3; z++) Round(new Rect(pipX + z * 24, r.y + 203, 20, 10), z < level ? Mint : z == level ? rarity : Panel);
    } else if (p.Rarity == Rarity.Common) {
     TextAt(new Rect(r.xMax - 110, r.y + 198, 94, 22), "LVL " + (level + 1), Text(13, Mint, TextAnchor.MiddleRight, true));
    } else {
     TextAt(new Rect(r.xMax - 110, r.y + 198, 94, 22), "UNIQUE", Text(13, Gold, TextAnchor.MiddleRight, true));
    }
    Round(new Rect(r.x + 14, r.y + 226, r.width - 28, 120), Alpha(rarity, 0.11f));
    TextAt(new Rect(r.x + 22, r.y + 232, r.width - 44, 108), p.FormatTierSummary(level), Text(16, White, TextAnchor.MiddleCenter));
   }

   Rect select = new Rect(r.x + 14, r.y + 362, r.width - 28, 36);
   Round(select, isPicked ? Mint : (active ? rarity : Alpha(rarity, 0.18f)));
   string btnText;
   if (isPicked) btnText = "LOCKED IN!";
   else if (isRemoteHover) btnText = "HOVERING";
   else if (!canAct) btnText = "SPECTATING";
   else btnText = (upgrade ? "UPGRADE  /  " : "CHOOSE  /  ") + (i + 1);
   TextAt(select, btnText, Text(15, (active || isPicked) ? Ink : rarity, TextAnchor.MiddleCenter, true));

   GUI.color = oldGui;
   if (canAct && GUI.Button(r, GUIContent.none, GUIStyle.none)) QueueUI(() => Activate(i));
  }

  void Loadout(Build b) {
   TextAt(new Rect(36, 165, 1208, 48), "Replace one weapon with " + Plugin.Replacement.Id + ". Your permanent perks are kept.", subtitle);
   float width = 300, gap = 20, x = (1280 - b.Weapons.Count * width - (b.Weapons.Count - 1) * gap) / 2f;
   for (int i = 0; i < b.Weapons.Count; i++) {
    int slot = i;
    Rect r = new Rect(x + i * (width + gap), 230, width, 280);
    Round(r, focus == i ? Mint : Muted);
    Round(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), CardBg);
    TextAt(new Rect(r.x + 16, r.y + 12, r.width - 32, 26), "EQUIPPED SLOT " + (i + 1), Text(14, Muted, TextAnchor.MiddleCenter, true));
    Icon(new Rect(r.center.x - 55, r.y + 48, 110, 110), b.Weapons[i]);
    TextAt(new Rect(r.x + 12, r.y + 170, r.width - 24, 48), b.Weapons[i], center);
    if (Action(new Rect(r.x + 18, r.y + 230, r.width - 36, 36), "REPLACE", focus == i)) QueueUI(() => Activate(slot));
   }
   if (Action(new Rect(490, 535, 300, 48), "BACK TO CARDS", focus == b.Weapons.Count)) QueueUI(() => Activate(b.Weapons.Count));
   TextAt(new Rect(36, 605, 1208, 54), "Weapon perks stay saved when unequipped. Reacquire that weapon to reactivate them.", Text(17, Muted, TextAnchor.MiddleCenter));
  }

  void Summary() {
   bool end = Plugin.State == DraftPhase.Complete;
   TextAt(new Rect(36, 102, 760, 46), end ? "MATCH COMPLETE" : "READY FOR THE NEXT ROUND", title);
   bool canLoad = (!Plugin.Online || DraftNet.IsHost) && !end && cachedSaveFiles.Count > 0;
   if (Action(new Rect(620, 106, 198, 38), inspector ? "CLOSE BUILDS / TAB" : "BUILDS / TAB", false, true)) {
    inspector = !inspector;
   }
   if (canLoad) {
    string fn = Path.GetFileName(cachedSaveFiles[saveFileCursor % cachedSaveFiles.Count]);
    if (Action(new Rect(826, 106, 210, 38), "SAVE: " + fn, false, cachedSaveFiles.Count > 1)) {
     saveFileCursor = (saveFileCursor + 1) % cachedSaveFiles.Count;
    }
    if (Action(new Rect(1044, 106, 200, 38), "QUICK LOAD", false, true)) {
     var data = MatchSaveManager.LoadFromFile(cachedSaveFiles[saveFileCursor % cachedSaveFiles.Count]);
     if (data != null) DraftNet.HostApplyLoadedSave(data);
    }
   }

   var builds = Plugin.Match.Builds.Values.OrderBy(x => x.Team).ThenBy(x => x.Id).ToList();
   for (int i = 0; i < builds.Count; i++) {
    var b = builds[i];
    Rect r = new Rect(36 + i * (1208f / builds.Count), 166, 1208f / builds.Count - 12, 354);
    Fill(r, Panel);
    Fill(new Rect(r.x, r.y, r.width, 5), PlayerColors[(b.Team + 4) % 4]);
    TextAt(new Rect(r.x + 14, r.y + 14, r.width - 28, 30), DraftNet.PlayerLabel(b.Id) + "  ·  " + Plugin.Match.Score(b.Team) + "W", Text(17, White, TextAnchor.MiddleLeft, true));
    if (b.Weapons.Count == 0) {
     TextAt(new Rect(r.x + 16, r.y + 80, r.width - 32, 40), "NO WEAPONS (0/" + b.MaxWeaponSlots + ")", Text(15, Coral, TextAnchor.MiddleCenter, true));
    } else {
     for (int j = 0; j < b.Weapons.Count && j < 3; j++) {
      Rect a = new Rect(r.x + 16, r.y + 56 + 44 * j, r.width - 32, 38);
      Icon(new Rect(a.x, a.y, 36, 36), b.Weapons[j]);
      TextAt(new Rect(a.x + 44, a.y, a.width - 44, 36), b.Weapons[j], body);
     }
    }
    TextAt(new Rect(r.x + 16, r.y + 266, r.width - 32, 24), b.Levels.Count + " perks  |  " + b.Credits + " rerolls", small);
    if (Plugin.Online) {
     bool ready = DraftNet.IsPlayerReady(b.Id);
     Round(new Rect(r.x + 16, r.y + 298, r.width - 32, 34), ready ? Alpha(Mint, 0.22f) : Alpha(Ink, 0.65f));
     TextAt(new Rect(r.x + 16, r.y + 298, r.width - 32, 34), ready ? "READY" : "WAITING...", Text(14, ready ? Mint : Muted, TextAnchor.MiddleCenter, true));
    }
   }

   if (Plugin.Online) {
    bool localReady = DraftNet.IsPlayerReady(DraftNet.LocalPlayerId);
    int rCount = DraftNet.ReadyCount(), total = DraftNet.ActivePlayerCount();
    if (DraftNet.IsHost) {
     string readyLabel = end ? "RETURN TO CHARACTER SELECT" : (localReady ? "WAITING FOR PLAYERS (" + rCount + "/" + total + ")" : "READY FOR ROUND " + (Plugin.Match.Rounds + 1) + " (" + rCount + "/" + total + ")");
     if (Action(new Rect(36, 555, end ? 1208 : 840, 60), readyLabel, !localReady, !localReady || end)) QueueUI(() => Plugin.Continue(end));
     if (!end && Action(new Rect(892, 555, 352, 60), "START NOW (HOST)", false, true)) QueueUI(() => Plugin.Continue(true));
    } else {
     string clientLabel = end ? (localReady ? "WAITING FOR HOST TO RETURN (" + rCount + "/" + total + ")" : "READY TO RETURN (" + rCount + "/" + total + ")") : (localReady ? "WAITING FOR PLAYERS (" + rCount + "/" + total + ")" : "READY FOR ROUND " + (Plugin.Match.Rounds + 1) + " (" + rCount + "/" + total + ")");
     if (Action(new Rect(36, 555, 1208, 60), clientLabel, !localReady, !localReady)) QueueUI(() => Plugin.Continue(false));
    }
    TextAt(new Rect(40, 632, 1190, 52), end ? "All progression resets in the next match." : "Auto-saved each round to BepInEx/config/BoplDraft_Saves/. Permanent perks sync across all clients.", subtitle);
   } else {
    if (Action(new Rect(36, 555, 1208, 60), end ? "RETURN TO CHARACTER SELECT" : "CONTINUE TO ROUND " + (Plugin.Match.Rounds + 1), true)) QueueUI(() => Activate(0));
    TextAt(new Rect(40, 632, 1190, 52), end ? "All progression resets in the next match." : "Auto-saved each round to BepInEx/config/BoplDraft_Saves/. Press TAB anytime to inspect builds.", subtitle);
   }
  }

  void Inspect() {
   // Subtle dim scrim behind overlay so builds + scores pop cleanly over gameplay or draft screens
   Fill(new Rect(0, 0, 1280, 720), Alpha(Color.black, 0.62f));
   Rect outer = new Rect(36, 26, 1208, 668);
   Round(outer, Alpha(Ink, 0.96f));
   Border(outer, Mint, 2f);
   Fill(new Rect(outer.x, outer.y, outer.width, 5), Mint);

   // Top Header: Round info + Team Scores scoreboard
   TextAt(new Rect(56, 38, 360, 32), (Plugin.Online ? "ONLINE DRAFT" : "BOPL DRAFT") + "  ·  ROUND " + (Plugin.Match.Rounds + 1), Text(22, White, TextAnchor.MiddleLeft, true));
   TextAt(new Rect(56, 68, 360, 20), "FIRST TO " + Plugin.Match.Goal + " WINS  |  PERKS SORTED NEWEST FIRST", Text(12, Muted, TextAnchor.MiddleLeft, true));

   var teamScores = Plugin.Match.Scores.OrderBy(x => x.Key).ToList();
   float pillW = 138f, pillGap = 10f;
   float totalScoreW = teamScores.Count * pillW + Math.Max(0, teamScores.Count - 1) * pillGap;
   float scoreX = 1224f - totalScoreW - 140f;
   for (int t = 0; t < teamScores.Count; t++) {
    int team = teamScores[t].Key;
    int sc = teamScores[t].Value;
    Color tc = PlayerColors[(team + 4) % 4];
    Rect sr = new Rect(scoreX + t * (pillW + pillGap), 42, pillW, 42);
    Round(sr, Alpha(tc, 0.18f));
    Border(sr, Alpha(tc, 0.75f), 1.5f);
    TextAt(sr, "TEAM " + (team + 1) + "   " + sc + "/" + Plugin.Match.Goal, Text(15, White, TextAnchor.MiddleCenter, true));
   }
   Round(new Rect(1096, 46, 128, 34), Alpha(Panel, 0.9f));
   TextAt(new Rect(1096, 46, 128, 34), "TAB TO CLOSE", Text(12, Muted, TextAnchor.MiddleCenter, true));

   Fill(new Rect(54, 96, 1172, 1.5f), Alpha(Mint, 0.35f));

   // Side-by-side Player Columns
   var builds = Plugin.Match.Builds.Values.OrderBy(x => x.Team).ThenBy(x => x.Id).ToList();
   if (builds.Count == 0) return;
   float colGap = 14f;
   float colW = (1172f - colGap * (builds.Count - 1)) / builds.Count;
   float colY = 108f;
   float colH = 572f;

   for (int i = 0; i < builds.Count; i++) {
    var b = builds[i];
    Color tc = PlayerColors[(b.Team + 4) % 4];
    Rect col = new Rect(54 + i * (colW + colGap), colY, colW, colH);
    Round(col, Alpha(Panel, 0.92f));
    Fill(new Rect(col.x, col.y, col.width, 4), tc);

    // Player Name & Meta
    TextAt(new Rect(col.x + 12, col.y + 10, col.width - 110, 26), DraftNet.PlayerLabel(b.Id), Text(17, White, TextAnchor.MiddleLeft, true));
    TextAt(new Rect(col.xMax - 104, col.y + 10, 92, 26), Plugin.Match.Score(b.Team) + " WINS", Text(14, tc, TextAnchor.MiddleRight, true));
    TextAt(new Rect(col.x + 12, col.y + 35, col.width - 24, 18), "Rerolls: " + b.Credits + "   |   Weapon Slots: " + b.Weapons.Count + "/" + b.MaxWeaponSlots, Text(12, Muted, TextAnchor.MiddleLeft));

    // Equipped Weapons Strip
    Rect wepBox = new Rect(col.x + 10, col.y + 58, col.width - 20, 44);
    Round(wepBox, Alpha(Ink, 0.72f));
    if (b.Weapons.Count == 0) {
     TextAt(wepBox, "NO WEAPONS EQUIPPED", Text(12, Coral, TextAnchor.MiddleCenter, true));
    } else {
     float wItemW = (wepBox.width - 12f) / Math.Max(1, b.Weapons.Count);
     for (int w = 0; w < b.Weapons.Count; w++) {
      Rect wr = new Rect(wepBox.x + 6 + w * wItemW, wepBox.y + 5, wItemW - 4, 34);
      Round(wr, Alpha(CardBg, 0.85f));
      Icon(new Rect(wr.x + 4, wr.y + 3, 28, 28), b.Weapons[w]);
      TextAt(new Rect(wr.x + 35, wr.y, wr.width - 38, 34), b.Weapons[w], Text(12, White, TextAnchor.MiddleLeft, true));
     }
    }

    // Perks List (Most Recent on Top, Rarity Colored, With Ability Icons!)
    var ordered = b.OrderedPerkIds();
    TextAt(new Rect(col.x + 12, col.y + 108, col.width - 24, 18), "PERKS (" + ordered.Count + ")  ·  MOST RECENT ON TOP", Text(11, Muted, TextAnchor.MiddleLeft, true));

    Rect scrollViewRect = new Rect(col.x + 8, col.y + 128, col.width - 16, col.height - 136);
    float rowH = 58f, rowGap = 6f;
    float contentH = Math.Max(scrollViewRect.height, ordered.Count * (rowH + rowGap) + 4f);
    int scrollIdx = i < inspectScrolls.Length ? i : 0;
    inspectScrolls[scrollIdx] = GUI.BeginScrollView(scrollViewRect, inspectScrolls[scrollIdx], new Rect(0, 0, scrollViewRect.width - 16, contentH));
    if (ordered.Count == 0) {
     TextAt(new Rect(8, 16, scrollViewRect.width - 32, 28), "No perks drafted yet.", Text(14, Muted, TextAnchor.MiddleCenter));
    } else {
     float innerW = scrollViewRect.width - 18f;
     for (int k = 0; k < ordered.Count; k++) {
      string pidStr = ordered[k];
      var perk = Catalog.Perk(pidStr);
      if (perk == null) continue;
      int lvl = b.Level(pidStr);
      bool on = perk.Weapon == null || b.Equipped(perk.Weapon);
      Color rarCol = RarityColors[(int)perk.Rarity];
      Color effectiveCol = on ? rarCol : Alpha(rarCol, 0.55f);

      Rect row = new Rect(0, k * (rowH + rowGap), innerW, rowH);
      Round(row, on ? Color.Lerp(CardBg, rarCol, 0.10f) : Alpha(Ink, 0.7f));
      Fill(new Rect(row.x, row.y + 3, 4, row.height - 6), effectiveCol);

      // Left icon box (weapon icon if ability perk, or rarity-colored GEN badge)
      Rect iconBox = new Rect(row.x + 10, row.y + 10, 38, 38);
      Round(iconBox, Alpha(Ink, 0.85f));
      Border(iconBox, Alpha(effectiveCol, 0.55f), 1f);
      if (perk.Weapon != null) {
       Icon(new Rect(iconBox.x + 3, iconBox.y + 3, 32, 32), perk.Weapon);
      } else {
       TextAt(iconBox, "GEN", Text(12, effectiveCol, TextAnchor.MiddleCenter, true));
      }

      // Right-aligned tier pill
      string tierText = perk.Rarity == Rarity.Unique ? "UNIQUE" : (perk.Rarity == Rarity.Rare ? ("T" + lvl + "/3") : ("LVL " + lvl));
      if (!on) tierText = "DORMANT";
      float badgeW = on ? 62f : 72f;
      Rect badge = new Rect(row.xMax - badgeW - 8, row.y + 7, badgeW, 19);
      Round(badge, Alpha(on ? rarCol : Coral, 0.22f));
      TextAt(badge, tierText, Text(11, on ? rarCol : Coral, TextAnchor.MiddleCenter, true));

      // Perk Name in rarity color + Active description underneath
      TextAt(new Rect(row.x + 56, row.y + 5, row.width - 66 - badgeW, 22), perk.Name, Text(14, effectiveCol, TextAnchor.MiddleLeft, true));
      TextAt(new Rect(row.x + 56, row.y + 26, row.width - 64, 28), perk.FormatActiveSummary(lvl), Text(12, on ? White : Muted, TextAnchor.MiddleLeft));
     }
    }
    GUI.EndScrollView();
   }
  }
 }
}
