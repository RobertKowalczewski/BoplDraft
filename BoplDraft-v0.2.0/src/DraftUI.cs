using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BoplDraft {
 public sealed class DraftUI : MonoBehaviour {
  static readonly Color Ink = new Color32(13, 20, 30, 255);
  static readonly Color Panel = new Color32(25, 38, 50, 255);
  static readonly Color CardBg = new Color32(38, 52, 66, 255);
  static readonly Color Muted = new Color32(169, 190, 204, 255);
  static readonly Color White = new Color32(246, 250, 247, 255);
  static readonly Color Mint = new Color32(133, 238, 189, 255);
  static readonly Color Coral = new Color32(255, 146, 128, 255);
  static readonly Color Gold = new Color32(255, 202, 105, 255);
  static readonly Color CursePurple = new Color32(198, 92, 255, 255);
  static readonly Color CurseCrimson = new Color32(255, 68, 128, 255);
  static readonly Color CurseBg = new Color32(28, 11, 42, 255);
  static readonly Color[] RarityColors = {
   new Color32(181, 196, 211, 255), // Common
   new Color32(142, 152, 255, 255), // Rare
   new Color32(255, 202, 105, 255), // Unique
   new Color32(198, 92, 255, 255)   // Curse (Devil's Bargain)
  };
  static readonly Color[] FallbackTeamColors = {
   new Color32(84, 168, 255, 255),
   new Color32(255, 114, 102, 255),
   new Color32(124, 219, 128, 255),
   new Color32(255, 206, 86, 255)
  };

  bool settings, inspector, sandboxEditor, confirmRestartRound, confirmLoadSave, stylesReady;
  bool lastInMenus;
  int focus = -1, lastTurn = -1;
  bool usingKeyboardNav;
  Vector2 lastMousePos = new Vector2(-9999f, -9999f);
  DraftPhase lastPhase;
  Card lastReplacement;
  readonly Vector2[] inspectScrolls = new Vector2[4];
  Vector2 sandboxPerkScroll;
  int sandboxPlayerId = 1;
  string sandboxFilter = "EQUIPPED";
  readonly Dictionary<int, Build> stagedOnlineBuilds = new Dictionary<int, Build>();
  int lastSandboxSyncSeq = -1;
  int lastSandboxMatchId;
  string sandboxNotice = "";
  float sandboxNoticeUntil;

  GUIStyle title, subtitle, label, small, center, body, button, selected;
  Texture2D white, backdrop, roundedTexture, pillTexture, tinyPillTexture;
  Texture2D circleBorderTex, circleFillTex, flameBlobTex, devilEmblemTex;
  Texture2D boplBrowsTex, boplRedEyesTex, boplHornsTex;
  GUIStyle roundedStyle, pillStyle, tinyPillStyle;
  readonly Dictionary<string, GUIStyle> textStyles = new Dictionary<string, GUIStyle>();

  float lastNav;
  string error = "";
  string configNotice = "";
  string cachedSaveSummary = "";
  bool cachedHasSave;
  int cachedSaveRound;
  System.Action pending;
  internal bool HasTicked { get; private set; }
  internal bool HasRendered { get; private set; }
  static DraftUI activeInstance;
  internal static bool IsSandboxEditorOpen { get { return activeInstance != null && activeInstance.sandboxEditor; } }
  bool guiEntered, legacyError;
  int lastToggleFrame = -1;

  public void Awake() { activeInstance = this; Plugin.Diagnostic("Draft UI Awake reached"); }
  public void OnEnable() { activeInstance = this; Plugin.Diagnostic("Draft UI OnEnable reached"); }
  public void Start() { Plugin.Diagnostic("Draft UI Start reached"); RefreshSaveInfo(); }
  public void OnDestroy() {
   DestroyTex(roundedTexture);
   DestroyTex(pillTexture);
   DestroyTex(tinyPillTexture);
   DestroyTex(backdrop);
   DestroyTex(circleBorderTex);
   DestroyTex(circleFillTex);
   DestroyTex(flameBlobTex);
   DestroyTex(devilEmblemTex);
   DestroyTex(boplBrowsTex);
   DestroyTex(boplRedEyesTex);
   DestroyTex(boplHornsTex);
   if (activeInstance == this) activeInstance = null;
   Plugin.Diagnostic("Draft UI destroyed");
  }

  static void DestroyTex(Texture2D t) { if (t != null) Destroy(t); }

  void RefreshSaveInfo() {
   cachedHasSave = MatchSaveManager.HasLatestSave();
   if (cachedHasSave) {
    var d = MatchSaveManager.LoadLatestSave();
    cachedSaveRound = d != null ? d.Round : 0;
    cachedSaveSummary = MatchSaveManager.DescribeLatestSave();
   } else {
    cachedSaveRound = 0;
    cachedSaveSummary = "No saved match found";
   }
  }

  void ToggleSettings(string source) {
   if (Plugin.Modal || (Plugin.Active && !GameSession.inMenus) || lastToggleFrame == Time.frameCount) return;
   lastToggleFrame = Time.frameCount;
   settings = !settings;
   if (settings) RefreshSaveInfo();
   Plugin.Diagnostic("Settings " + (settings ? "opened" : "closed") + " via " + source);
  }

  void Update() {
   try {
    if (!HasTicked) { HasTicked = true; Plugin.Diagnostic("Draft UI Update reached; frame=" + Time.frameCount); }
    DraftNet.Tick();
    NegativePerks.UpdateClientVisuals();
    if (pending != null) { var action = pending; pending = null; action(); lastNav = Time.realtimeSinceStartup; return; }
    var k = Keyboard.current;
    bool toggle = k != null && k.f8Key.wasPressedThisFrame;
    bool tab = k != null && k.tabKey.wasPressedThisFrame;
    bool f9 = k != null && k.f9Key.wasPressedThisFrame;
    if (toggle) ToggleSettings("Input System F8");
    if (!toggle) {
     try { if (Input.GetKeyDown(KeyCode.F8)) ToggleSettings("legacy F8"); }
     catch (Exception e) { if (!legacyError) { legacyError = true; Plugin.Diagnostic("Legacy input unavailable: " + e.Message); } }
    }
    if (tab && Plugin.Active && Plugin.Match != null) {
     inspector = !inspector;
     if (!inspector) { confirmRestartRound = false; confirmLoadSave = false; }
     if (inspector) { sandboxEditor = false; RefreshSaveInfo(); }
    }
    if (f9 && Plugin.Active && Plugin.SandboxMode && Plugin.Match != null && (Plugin.State == DraftPhase.Fighting || Plugin.State == DraftPhase.Ready)) {
     if (sandboxEditor) sandboxEditor = false;
     else OpenSandboxEditor();
    }
    if (GameSession.inMenus && !lastInMenus) RefreshSaveInfo();
    lastInMenus = GameSession.inMenus;
    if (!Plugin.Active) { inspector = false; sandboxEditor = false; confirmRestartRound = false; confirmLoadSave = false; stagedOnlineBuilds.Clear(); return; }
    if (Plugin.Online && (DraftNet.CurrentMatchId != lastSandboxMatchId || DraftNet.CurrentStateSeq != lastSandboxSyncSeq)) {
     lastSandboxMatchId = DraftNet.CurrentMatchId;
     lastSandboxSyncSeq = DraftNet.CurrentStateSeq;
     stagedOnlineBuilds.Clear();
    }
    if (Plugin.State != lastPhase && (Plugin.State == DraftPhase.Initial || Plugin.State == DraftPhase.Ready)) RefreshSaveInfo();
    if (!Plugin.Modal) return;
    settings = false;
    if (!Plugin.SandboxMode || Plugin.State != DraftPhase.Ready) sandboxEditor = false;
    if (Plugin.State != DraftPhase.Fighting) { confirmRestartRound = false; confirmLoadSave = false; }
    if (Plugin.State == DraftPhase.Syncing || Plugin.State == DraftPhase.SettlingWait || Plugin.State == DraftPhase.Reveal) return;
    if ((Plugin.State == DraftPhase.Initial || Plugin.State == DraftPhase.Draft) && !DraftNet.CanLocalAct) return;

    int id = Plugin.Turn == null ? -1 : Plugin.Turn.Id;
    Player offlineTurnPlayer = GetOfflineDraftTurnPlayer();
    if (id != lastTurn || lastPhase != Plugin.State || lastReplacement != Plugin.Replacement) {
     bool startGamepadFocus = offlineTurnPlayer != null && !offlineTurnPlayer.UsesKeyboardAndMouse;
     focus = startGamepadFocus ? 0 : -1;
     usingKeyboardNav = startGamepadFocus;
     lastTurn = id; lastPhase = Plugin.State; lastReplacement = Plugin.Replacement;
     if (Plugin.State == DraftPhase.Initial || Plugin.State == DraftPhase.Ready) RefreshSaveInfo();
    }

    // Gamepad Select button toggles TAB Builds Inspector ONLY while that gamepad player is choosing their perk!
    if (offlineTurnPlayer != null && !offlineTurnPlayer.UsesKeyboardAndMouse && Plugin.Match != null) {
     Gamepad activePad = ResolvePlayerGamepad(offlineTurnPlayer);
     if (activePad != null && activePad.selectButton.wasPressedThisFrame) {
      inspector = !inspector;
      if (!inspector) { confirmRestartRound = false; confirmLoadSave = false; }
      if (inspector) { sandboxEditor = false; RefreshSaveInfo(); }
      lastNav = Time.realtimeSinceStartup;
      return;
     }
    }

    if (inspector || sandboxEditor) return;
    int count = NavigationCount();
    if (count <= 0) return;
    int delta = 0; bool choose = false, reroll = false, skip = false, back = false;

    bool allowKeyboardForDraft = offlineTurnPlayer == null || offlineTurnPlayer.UsesKeyboardAndMouse;
    if (k != null && allowKeyboardForDraft) {
     if (k.leftArrowKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame) delta = -1;
     if (k.rightArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame) delta = 1;
     choose = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
     reroll = k.rKey.wasPressedThisFrame;
     skip = k.sKey.wasPressedThisFrame;
     back = k.backspaceKey.wasPressedThisFrame;
     if (Plugin.State == DraftPhase.Initial || Plugin.State == DraftPhase.Draft) {
      if (Plugin.Replacement == null) {
       if (k.digit1Key.wasPressedThisFrame && Plugin.Cards.Count >= 1) { focus = 0; choose = true; }
       if (k.digit2Key.wasPressedThisFrame && Plugin.Cards.Count >= 2) { focus = 1; choose = true; }
       if (k.digit3Key.wasPressedThisFrame && Plugin.Cards.Count >= 3) { focus = 2; choose = true; }
       if (k.digit4Key.wasPressedThisFrame && Plugin.Cards.Count >= 4) { focus = 3; choose = true; }
       if (k.digit5Key.wasPressedThisFrame && Plugin.Cards.Count >= 5) { focus = 4; choose = true; }
       if (k.digit6Key.wasPressedThisFrame && Plugin.Cards.Count >= 6) { focus = 5; choose = true; }
       if (k.digit7Key.wasPressedThisFrame && Plugin.Cards.Count >= 7) { focus = 6; choose = true; }
       if (k.digit8Key.wasPressedThisFrame && Plugin.Cards.Count >= 8) { focus = 7; choose = true; }
       if (k.digit9Key.wasPressedThisFrame && Plugin.Cards.Count >= 9) { focus = 8; choose = true; }
      }
     }
    }

    // In offline draft, ONLY the active turn player's gamepad can control navigation & picks!
    if (offlineTurnPlayer != null) {
     if (!offlineTurnPlayer.UsesKeyboardAndMouse) {
      Gamepad activePad = ResolvePlayerGamepad(offlineTurnPlayer);
      if (activePad != null) ReadGamepadDraftInput(activePad, ref delta, ref choose, ref reroll, ref skip, ref back);
     }
    } else {
     foreach (var pad in Gamepad.all) {
      ReadGamepadDraftInput(pad, ref delta, ref choose, ref reroll, ref skip, ref back);
     }
    }
    if (delta != 0) {
     usingKeyboardNav = true;
     focus = focus < 0 ? (delta > 0 ? 0 : count - 1) : ((focus + delta + count) % count);
    }
    if (focus >= count) focus = count - 1;
    if (Time.realtimeSinceStartup - lastNav < 0.16f) return;
    if (back && Plugin.Replacement != null) { Plugin.Replacement = null; lastNav = Time.realtimeSinceStartup; return; }
    if (reroll && (Plugin.State == DraftPhase.Initial || Plugin.State == DraftPhase.Draft) && Plugin.Replacement == null) { Plugin.Reroll(); lastNav = Time.realtimeSinceStartup; return; }
    if (skip && Plugin.State == DraftPhase.Draft && Plugin.Replacement == null) { Plugin.Skip(); lastNav = Time.realtimeSinceStartup; return; }
    if (choose) {
     int target = focus >= 0 ? focus : (Plugin.State == DraftPhase.Ready || Plugin.State == DraftPhase.Complete ? 0 : -1);
     if (target >= 0) { Activate(target); lastNav = Time.realtimeSinceStartup; }
    }
   } catch (Exception e) {
    if (error != e.Message) { error = e.Message; Plugin.Error(e); }
   }
  }

  void OpenSandboxEditor() {
   sandboxEditor = true;
   inspector = false;
   confirmRestartRound = false;
   confirmLoadSave = false;
   EnsureValidSandboxPlayer();
   if (Plugin.Online && Plugin.Match != null) {
    GetOrCreateStagedBuild(sandboxPlayerId);
   }
  }

  void EnsureValidSandboxPlayer() {
   if (Plugin.Match == null || Plugin.Match.Builds.Count == 0) return;
   if (Plugin.Online && !DraftNet.IsHost) {
    if (Plugin.Match.Builds.ContainsKey(DraftNet.LocalPlayerId)) {
     sandboxPlayerId = DraftNet.LocalPlayerId;
     return;
    }
   }
   if (!Plugin.Match.Builds.ContainsKey(sandboxPlayerId)) {
    if (Plugin.Online && Plugin.Match.Builds.ContainsKey(DraftNet.LocalPlayerId)) sandboxPlayerId = DraftNet.LocalPlayerId;
    else sandboxPlayerId = Plugin.Match.Builds.Keys.OrderBy(x => x).First();
   }
  }

  Build GetOrCreateStagedBuild(int pid) {
   if (Plugin.Match == null) return null;
   Build live;
   if (!Plugin.Match.Builds.TryGetValue(pid, out live)) return null;
   if (!Plugin.Online) return live;
   Build staged;
   if (stagedOnlineBuilds.TryGetValue(pid, out staged) && staged != null) return staged;
   staged = new Build(live.Id, live.Team);
   BuildSnapshot pendingSnap;
   if (DraftNet.IsHost && DraftNet.StagedSandboxBuilds.TryGetValue(pid, out pendingSnap) && pendingSnap != null) {
    for (int i = 0; i < pendingSnap.Weapons.Count; i++) staged.Weapons.Add(pendingSnap.Weapons[i]);
    foreach (var kv in pendingSnap.Levels) staged.Levels[kv.Key] = kv.Value;
    for (int i = 0; i < pendingSnap.PerkOrder.Count; i++) staged.PerkOrder.Add(pendingSnap.PerkOrder[i]);
   } else {
    for (int i = 0; i < live.Weapons.Count; i++) staged.Weapons.Add(live.Weapons[i]);
    foreach (var kv in live.Levels) staged.Levels[kv.Key] = kv.Value;
    for (int i = 0; i < live.PerkOrder.Count; i++) staged.PerkOrder.Add(live.PerkOrder[i]);
   }
   stagedOnlineBuilds[pid] = staged;
   return staged;
  }

  void PushAllStagedBuildsToHost() {
   if (!Plugin.Online || !DraftNet.IsHost || Plugin.Match == null) return;
   foreach (var kv in stagedOnlineBuilds) {
    DraftNet.SubmitOnlineSandboxBuild(BuildSnapshot.FromBuild(kv.Value));
   }
  }

  static Player GetOfflineDraftTurnPlayer() {
   if (Plugin.Online || Plugin.Turn == null) return null;
   if (Plugin.State != DraftPhase.Initial && Plugin.State != DraftPhase.Draft) return null;
   var ph = PlayerHandler.Get();
   return ph != null ? ph.GetPlayer(Plugin.Turn.Id) : null;
  }

  static Gamepad ResolvePlayerGamepad(Player p) {
   if (p == null) return null;
   var gp = p.inputDevice as Gamepad;
   if (gp != null) return gp;
   if (p.inputDevice != null) {
    int devId = p.inputDevice.deviceId;
    foreach (var g in Gamepad.all) {
     if (g != null && g.deviceId == devId) return g;
    }
   }
   return null;
  }

  static bool CanMouseControlDraftSelection() {
   Player tp = GetOfflineDraftTurnPlayer();
   return tp == null || tp.UsesKeyboardAndMouse;
  }

  void ReadGamepadDraftInput(Gamepad pad, ref int delta, ref bool choose, ref bool reroll, ref bool skip, ref bool back) {
   if (pad == null) return;
   if (pad.dpad.left.wasPressedThisFrame || pad.dpad.up.wasPressedThisFrame) delta = -1;
   if (pad.dpad.right.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) delta = 1;
   if (delta == 0 && Time.realtimeSinceStartup - lastNav >= 0.22f) {
    Vector2 ls = pad.leftStick.ReadValue();
    if (ls.x < -0.55f || ls.y > 0.55f) { delta = -1; lastNav = Time.realtimeSinceStartup; }
    else if (ls.x > 0.55f || ls.y < -0.55f) { delta = 1; lastNav = Time.realtimeSinceStartup; }
   }
   if (pad.buttonSouth.wasPressedThisFrame) choose = true;
   if (pad.buttonNorth.wasPressedThisFrame) reroll = true;
   if (pad.buttonWest.wasPressedThisFrame) skip = true;
   if (pad.buttonEast.wasPressedThisFrame) back = true;
  }

  void QueueUI(System.Action a) { if (pending == null) pending = a; }

  bool IsEcholocationPicker() {
   return Plugin.Replacement != null && Plugin.Replacement.Kind == Kind.Perk &&
    String.Equals(Plugin.Replacement.Id, "neg_echolocation", StringComparison.OrdinalIgnoreCase);
  }

  int NavigationCount() {
   if (Plugin.State == DraftPhase.Ready || Plugin.State == DraftPhase.Complete) return 1;
   if (Plugin.Turn == null) return 0;
   if (Plugin.Replacement != null) return Plugin.Turn.Weapons.Count + 1;
   int extras = (Plugin.Turn.Credits > 0 ? 1 : 0) + (Plugin.State == DraftPhase.Draft ? 1 : 0);
   return Plugin.Cards.Count + extras;
  }

  void Activate(int index) {
   if (Plugin.State == DraftPhase.Ready || Plugin.State == DraftPhase.Complete) { Plugin.Continue(false); return; }
   if (Plugin.Turn == null || !DraftNet.CanLocalAct) return;
   if (Plugin.Replacement != null) {
    if (index >= Plugin.Turn.Weapons.Count) { Plugin.Replacement = null; return; }
    Plugin.Commit(Plugin.Replacement, index);
    return;
   }
   if (index < Plugin.Cards.Count) { Plugin.Pick(index); return; }
   int offset = index - Plugin.Cards.Count;
   if (Plugin.Turn.Credits > 0) {
    if (offset == 0) { Plugin.Reroll(); return; }
    offset--;
   }
   if (Plugin.State == DraftPhase.Draft && offset == 0) Plugin.Skip();
  }

  GUIStyle Text(int size, Color color, TextAnchor anchor, bool bold = false, bool wordWrap = true, bool richText = false) {
   string key = size + "/" + color.GetHashCode() + "/" + anchor + "/" + bold + "/" + wordWrap + "/" + richText;
   GUIStyle style;
   if (textStyles.TryGetValue(key, out style)) return style;
   style = new GUIStyle(GUI.skin.label);
   style.fontSize = size;
   style.normal.textColor = color;
   style.alignment = anchor;
   style.wordWrap = wordWrap;
   style.richText = richText;
   style.clipping = TextClipping.Clip;
   style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
   style.padding = new RectOffset(0, 0, 0, 0);
   textStyles[key] = style;
   return style;
  }

  GUIStyle FitSingleLine(string value, float maxWidth, int maxSize, int minSize, Color color, TextAnchor anchor, bool bold = true) {
   var content = new GUIContent(value ?? "");
   for (int sz = maxSize; sz >= minSize; sz--) {
    var st = Text(sz, color, anchor, bold, false, false);
    if (st.CalcSize(content).x <= maxWidth) return st;
   }
   return Text(minSize, color, anchor, bold, false, false);
  }

  Texture2D MakeRounded(int size, int rad) {
   var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
   t.wrapMode = TextureWrapMode.Clamp;
   t.filterMode = FilterMode.Bilinear;
   var px = new Color[size * size];
   for (int y = 0; y < size; y++)
    for (int x = 0; x < size; x++) {
     float dx = Mathf.Max(0, rad - Mathf.Min(x, size - 1 - x));
     float dy = Mathf.Max(0, rad - Mathf.Min(y, size - 1 - y));
     float a = Mathf.Clamp01(rad + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
     px[y * size + x] = new Color(1, 1, 1, a);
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
     if ((x % 12 == 0) && (y % 12 == 0)) c = Color.Lerp(c, new Color32(103, 157, 154, 255), 0.16f);
     px[y * w + x] = c;
    }
   t.SetPixels(px); t.Apply(); return t;
  }

  // Crisp anti-aliased player-color circle with black border for menus, scoreboard, and sandbox editor
  void BuildCircleTextures() {
   const int n = 64;
   circleBorderTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
   circleFillTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
   var borderPx = new Color[n * n];
   var fillPx = new Color[n * n];
   float outerR = 0.92f;
   float innerR = 0.74f;
   float aa = 3.0f / n;
   for (int y = 0; y < n; y++) {
    float ny = ((y + 0.5f) / n) * 2f - 1f;
    for (int x = 0; x < n; x++) {
     float nx = ((x + 0.5f) / n) * 2f - 1f;
     float dist = Mathf.Sqrt(nx * nx + ny * ny);
     int idx = y * n + x;
     float aOuter = Mathf.Clamp01((outerR - dist) / aa);
     float aInner = Mathf.Clamp01((innerR - dist) / aa);
     borderPx[idx] = new Color(0.05f, 0.06f, 0.09f, aOuter);
     fillPx[idx] = new Color(1f, 1f, 1f, aInner);
    }
   }
   ApplyMask(circleBorderTex, borderPx);
   ApplyMask(circleFillTex, fillPx);
   BuildDevilTextures();
  }

  void BuildDevilTextures() {
   const int fn = 48;
   flameBlobTex = new Texture2D(fn, fn, TextureFormat.RGBA32, false);
   var fpx = new Color[fn * fn];
   for (int y = 0; y < fn; y++) {
    float ny = ((y + 0.5f) / fn) * 2f - 1f;
    for (int x = 0; x < fn; x++) {
     float nx = ((x + 0.5f) / fn) * 2f - 1f;
     float taper = Mathf.Lerp(1.05f, 0.35f, (ny + 1f) * 0.5f);
     float dx = nx / Mathf.Max(0.2f, taper);
     float dy = (ny + 0.12f) * 0.92f;
     float d = Mathf.Sqrt(dx * dx + dy * dy);
     float a = Mathf.Pow(Mathf.Clamp01(1f - d), 1.85f);
     fpx[y * fn + x] = new Color(1f, 1f, 1f, a);
    }
   }
   ApplyMask(flameBlobTex, fpx);

   const int n = 64;
   boplBrowsTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
   boplRedEyesTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
   boplHornsTex = new Texture2D(n, n, TextureFormat.RGBA32, false);
   var bPx = new Color[n * n];
   var ePx = new Color[n * n];
   var hPx = new Color[n * n];
   for (int y = 0; y < n; y++) {
    float ny = ((y + 0.5f) / n) * 2f - 1f;
    for (int x = 0; x < n; x++) {
     float nx = ((x + 0.5f) / n) * 2f - 1f;
     int idx = y * n + x;
     float ax = Mathf.Abs(nx);
     float browLine = 0.08f + (ax - 0.12f) * 0.62f;
     if (ax >= 0.08f && ax <= 0.48f && Mathf.Abs(ny - browLine) < 0.075f) {
      bPx[idx] = new Color(0.08f, 0.02f, 0.10f, 0.95f);
     }
     float le = Mathf.Sqrt((nx + 0.24f) * (nx + 0.24f) * 1.4f + (ny + 0.04f) * (ny + 0.04f) * 1.8f);
     float re = Mathf.Sqrt((nx - 0.24f) * (nx - 0.24f) * 1.4f + (ny + 0.04f) * (ny + 0.04f) * 1.8f);
     float ed = Mathf.Min(le, re);
     if (ed < 0.24f) {
      float core = Mathf.Clamp01((0.15f - ed) / 0.05f);
      float glow = Mathf.Clamp01((0.24f - ed) / 0.11f) * 0.55f;
      ePx[idx] = new Color(1f, 0.12f + 0.35f * core, 0.16f, Mathf.Max(core, glow));
     }
     if (ny > 0.38f && ax > 0.28f && ax < 0.94f) {
      float t = Mathf.Clamp01((ny - 0.38f) / 0.58f);
      float centerX = 0.44f + t * 0.30f + t * t * 0.12f;
      float halfW = Mathf.Lerp(0.18f, 0.025f, t);
      float hd = Mathf.Abs(ax - centerX) / Mathf.Max(0.01f, halfW);
      if (hd < 1.15f) {
       float aa = Mathf.Clamp01((1.15f - hd) / 0.25f);
       Color hc = Color.Lerp(new Color(0.32f, 0.06f, 0.45f, 1f), new Color(0.95f, 0.22f, 0.48f, 1f), t);
       hc.a = aa;
       hPx[idx] = hc;
      }
     }
    }
   }
   ApplyMask(boplBrowsTex, bPx);
   ApplyMask(boplRedEyesTex, ePx);
   ApplyMask(boplHornsTex, hPx);

   const int dn = 96;
   devilEmblemTex = new Texture2D(dn, dn, TextureFormat.RGBA32, false);
   var dPx = new Color[dn * dn];
   for (int y = 0; y < dn; y++) {
    float ny = ((y + 0.5f) / dn) * 2f - 1f;
    for (int x = 0; x < dn; x++) {
     float nx = ((x + 0.5f) / dn) * 2f - 1f;
     float ax = Mathf.Abs(nx);
     int idx = y * dn + x;
     Color c = new Color(0f, 0f, 0f, 0f);
     if (ny > 0.22f && ax > 0.24f && ax < 0.92f) {
      float t = Mathf.Clamp01((ny - 0.22f) / 0.72f);
      float cx = 0.40f + t * 0.28f + t * t * 0.14f;
      float hw = Mathf.Lerp(0.19f, 0.02f, t);
      float hd = Mathf.Abs(ax - cx) / Mathf.Max(0.01f, hw);
      if (hd < 1.12f) {
       float a = Mathf.Clamp01((1.12f - hd) / 0.22f);
       c = Color.Lerp(new Color(0.28f, 0.05f, 0.42f, a), new Color(0.92f, 0.28f, 0.62f, a), t);
      }
     }
     float headDist = Mathf.Sqrt(nx * nx * 1.15f + (ny + 0.14f) * (ny + 0.14f) * 1.25f);
     if (headDist < 0.62f) {
      float a = Mathf.Clamp01((0.62f - headDist) / 0.05f);
      Color bodyC = Color.Lerp(new Color(0.46f, 0.12f, 0.68f, a), new Color(0.18f, 0.04f, 0.28f, a), headDist / 0.62f);
      if (headDist > 0.53f) bodyC = Color.Lerp(bodyC, new Color(0.82f, 0.36f, 1f, a), 0.65f);
      c = bodyC;
     }
     float eyeY = ny + 0.10f - (ax - 0.22f) * 0.35f;
     float eyeDist = Mathf.Sqrt((ax - 0.22f) * (ax - 0.22f) * 3.2f + eyeY * eyeY * 5.2f);
     if (ax > 0.06f && eyeDist < 0.26f) {
      float ea = Mathf.Clamp01((0.26f - eyeDist) / 0.08f);
      Color ec = Color.Lerp(new Color(1f, 0.18f, 0.32f, 1f), new Color(1f, 0.88f, 0.45f, 1f), Mathf.Clamp01(1f - eyeDist * 4.5f));
      c = Color.Lerp(c, ec, ea);
      c.a = Mathf.Max(c.a, ea);
     }
     float grinY = ny + 0.36f - ax * ax * 0.65f;
     if (ax < 0.30f && Mathf.Abs(grinY) < 0.045f) {
      float ga = Mathf.Clamp01((0.045f - Mathf.Abs(grinY)) / 0.02f);
      c = Color.Lerp(c, new Color(1f, 0.58f, 0.85f, 1f), ga);
     }
     dPx[idx] = c;
    }
   }
   ApplyMask(devilEmblemTex, dPx);
  }

  void DrawPurpleFlames(Rect r, float dimAlpha) {
   if (Event.current.type != EventType.Repaint || flameBlobTex == null) return;
   float t = Time.realtimeSinceStartup;
   var old = GUI.color;
   Round(new Rect(r.x - 9, r.y - 9, r.width + 18, r.height + 18), Alpha(CursePurple, (0.18f + 0.08f * Mathf.Sin(t * 5.5f)) * dimAlpha));
   int topFlames = Math.Max(6, (int)(r.width / 26f));
   for (int f = 0; f < topFlames; f++) {
    float u = (f + 0.5f) / topFlames;
    float wave = Mathf.Sin(t * (5.2f + (f % 3) * 1.4f) + f * 1.7f);
    float wave2 = Mathf.Cos(t * (7.1f + (f % 4) * 0.9f) + f * 2.3f);
    float fw = 26f + 12f * (0.5f + 0.5f * wave2);
    float fh = 30f + 18f * (0.5f + 0.5f * wave);
    float fx = r.x + u * r.width - fw * 0.5f + wave2 * 4f;
    float fy = r.y - fh * 0.66f - Mathf.Abs(wave) * 5f;
    Color fc = Color.Lerp(new Color(0.56f, 0.14f, 0.96f, 0.72f * dimAlpha), new Color(1f, 0.28f, 0.68f, 0.68f * dimAlpha), 0.5f + 0.5f * wave);
    GUI.color = fc;
    GUI.DrawTexture(new Rect(fx, fy, fw, fh), flameBlobTex);
    GUI.color = new Color(0.92f, 0.64f, 1f, 0.50f * dimAlpha);
    GUI.DrawTexture(new Rect(fx + fw * 0.24f, fy + fh * 0.34f, fw * 0.52f, fh * 0.54f), flameBlobTex);
   }
   int sideFlames = Math.Max(4, (int)(r.height / 54f));
   for (int s = 0; s < sideFlames; s++) {
    float v = (s + 0.4f) / sideFlames;
    float wL = Mathf.Sin(t * 6.0f + s * 2.1f);
    float wR = Mathf.Cos(t * 5.7f + s * 2.5f);
    float szL = 20f + 10f * (0.5f + 0.5f * wL);
    float szR = 20f + 10f * (0.5f + 0.5f * wR);
    GUI.color = new Color(0.66f, 0.16f, 0.98f, 0.52f * dimAlpha);
    GUI.DrawTexture(new Rect(r.x - szL * 0.58f, r.y + v * r.height - szL * 0.5f, szL, szL * 1.25f), flameBlobTex);
    GUI.DrawTexture(new Rect(r.xMax - szR * 0.42f, r.y + v * r.height - szR * 0.5f, szR, szR * 1.25f), flameBlobTex);
   }
   GUI.color = old;
  }

  static void ApplyMask(Texture2D tex, Color[] px) {
   tex.wrapMode = TextureWrapMode.Clamp;
   tex.filterMode = FilterMode.Bilinear;
   tex.SetPixels(px);
   tex.Apply();
  }

  void Styles() {
   if (stylesReady) return;
   white = Texture2D.whiteTexture;
   roundedTexture = MakeRounded(40, 12);
   pillTexture = MakeRounded(24, 6);
   tinyPillTexture = MakeRounded(14, 4);
   backdrop = MakeBackdrop();
   BuildCircleTextures();

   roundedStyle = new GUIStyle();
   roundedStyle.normal.background = roundedTexture;
   roundedStyle.border = new RectOffset(13, 13, 13, 13);

   pillStyle = new GUIStyle();
   pillStyle.normal.background = pillTexture;
   pillStyle.border = new RectOffset(7, 7, 7, 7);

   tinyPillStyle = new GUIStyle();
   tinyPillStyle.normal.background = tinyPillTexture;
   tinyPillStyle.border = new RectOffset(4, 4, 4, 4);

   title = Text(34, White, TextAnchor.MiddleLeft, true, false);
   subtitle = Text(17, Muted, TextAnchor.MiddleLeft, false, true);
   label = Text(19, White, TextAnchor.MiddleLeft, true, false);
   small = Text(14, Muted, TextAnchor.MiddleLeft, false, false);
   body = Text(17, White, TextAnchor.MiddleLeft, false, true);
   center = Text(22, White, TextAnchor.MiddleCenter, true, false);
   button = Text(16, White, TextAnchor.MiddleCenter, true, false);
   selected = Text(16, Ink, TextAnchor.MiddleCenter, true, false);
   stylesReady = true;
  }

  // Smart 3-tier 9-slice rounded rectangle: eliminates horizontal/vertical overlap seams on small pills & pips!
  void Round(Rect r, Color color) {
   if (Event.current.type != EventType.Repaint || r.width <= 0.5f || r.height <= 0.5f) return;
   var old = GUI.color; GUI.color = color;
   if (r.width < 10f || r.height < 10f) {
    GUI.DrawTexture(r, white);
   } else if (r.width < 16f || r.height < 16f) {
    tinyPillStyle.Draw(r, GUIContent.none, false, false, false, false);
   } else if (r.width < 30f || r.height < 30f) {
    pillStyle.Draw(r, GUIContent.none, false, false, false, false);
   } else {
    roundedStyle.Draw(r, GUIContent.none, false, false, false, false);
   }
   GUI.color = old;
  }

  // True rounded box with rounded border (never wraps rounded corners inside sharp squares!)
  void RoundBox(Rect r, Color fill, Color border, float thickness = 1.8f) {
   Round(r, border);
   if (r.width > thickness * 2f + 1f && r.height > thickness * 2f + 1f) {
    Round(new Rect(r.x + thickness, r.y + thickness, r.width - thickness * 2f, r.height - thickness * 2f), fill);
   }
  }

  Color Alpha(Color c, float a) { c.a = a; return c; }
  void Fill(Rect r, Color color) { var old = GUI.color; GUI.color = color; GUI.DrawTexture(r, white); GUI.color = old; }
  void TextAt(Rect r, string value, GUIStyle style) { GUI.Label(r, value, style); }

  void ShadowTextAt(Rect r, string value, int size, Color color, TextAnchor anchor, bool bold = true, bool wordWrap = true) {
   TextAt(new Rect(r.x + 1, r.y + 1, r.width, r.height), value, Text(size, Alpha(Color.black, 0.72f), anchor, bold, wordWrap));
   TextAt(r, value, Text(size, color, anchor, bold, wordWrap));
  }

  void GetTeamColors(int team, out Color fill, out Color border) {
   try {
    if (Plugin.CachedTeamColors != null && team >= 0 && team < Plugin.CachedTeamColors.Length) {
     var tc = Plugin.CachedTeamColors[team];
     fill = tc.fill; fill.a = 1f;
     border = tc.border; border.a = 1f;
     return;
    }
   } catch { }
   Color fb = FallbackTeamColors[(team + 4) % 4];
   fill = Color.Lerp(fb, Ink, 0.25f);
   border = fb;
  }

  void GetPlayerSlimeColors(int playerId, out Color mainCol, out Color shadowCol, out Color reflCol) {
   Color fb = FallbackTeamColors[(playerId - 1 + 4) % 4];
   mainCol = fb;
   shadowCol = Color.Lerp(fb, Color.black, 0.30f);
   reflCol = Color.Lerp(fb, Color.white, 0.55f);
   try {
    var ph = PlayerHandler.Get();
    var p = ph != null ? ph.GetPlayer(playerId) : null;
    if (p != null && p.Color != null) {
     if (p.Color.HasProperty("_MainColor")) mainCol = p.Color.GetColor("_MainColor");
     if (p.Color.HasProperty("_ShadowColor")) shadowCol = p.Color.GetColor("_ShadowColor");
     if (p.Color.HasProperty("_ReflectionColour")) reflCol = p.Color.GetColor("_ReflectionColour");
     mainCol.a = 1f; shadowCol.a = 1f; reflCol.a = 1f;
    }
   } catch { }
  }

  void DrawBopl(Rect r, int playerId) {
   if (Event.current.type != EventType.Repaint || circleFillTex == null) return;
   Color mainCol, shadowCol, reflCol;
   GetPlayerSlimeColors(playerId, out mainCol, out shadowCol, out reflCol);
   var old = GUI.color;
   int curses = 0;
   if (Plugin.Match != null) {
    Build mb;
    if (Plugin.Match.Builds.TryGetValue(playerId, out mb) && mb != null) curses = mb.ActiveCurseCount();
   }
   if (curses >= 3 && boplHornsTex != null) {
    GUI.color = Color.white;
    GUI.DrawTexture(new Rect(r.x - r.width * 0.12f, r.y - r.height * 0.22f, r.width * 1.24f, r.height * 1.15f), boplHornsTex);
   }
   GUI.color = Color.white;
   GUI.DrawTexture(r, circleBorderTex);
   GUI.color = mainCol;
   GUI.DrawTexture(r, circleFillTex);
   if (curses >= 2 && boplRedEyesTex != null) {
    GUI.color = Color.white;
    GUI.DrawTexture(r, boplRedEyesTex);
   }
   if (curses >= 1 && boplBrowsTex != null) {
    GUI.color = Color.white;
    GUI.DrawTexture(r, boplBrowsTex);
   }
   GUI.color = old;
  }

  // Scoreboard pill: team-colored rounded background + colored Bopl slime(s) + crisp score
  void DrawTeamScorePill(Rect r, int team, int score, int goal) {
   Color teamFill, teamBorder;
   GetTeamColors(team, out teamFill, out teamBorder);
   Color bg = Color.Lerp(teamFill, Ink, 0.22f);
   RoundBox(r, bg, teamBorder, 2f);

   var members = Plugin.Match != null
    ? Plugin.Match.Builds.Values.Where(b => b.Team == team).OrderBy(b => b.Id).ToList()
    : new List<Build>();
   float iconSize = Mathf.Min(r.height - 8f, 30f);
   float iconY = r.y + (r.height - iconSize) * 0.5f;
   float x = r.x + 8f;
   float step = members.Count > 2 ? (iconSize * 0.62f) : (members.Count > 1 ? (iconSize * 0.76f) : iconSize);
   for (int i = 0; i < members.Count; i++) {
    DrawBopl(new Rect(x + i * step, iconY, iconSize, iconSize), members[i].Id);
   }
   float iconsRight = members.Count == 0 ? (r.x + 8f) : (x + (members.Count - 1) * step + iconSize + 6f);
   Rect scoreRect = new Rect(iconsRight, r.y, Math.Max(36f, r.xMax - iconsRight - 8f), r.height);
   ShadowTextAt(scoreRect, score + "/" + goal, 16, White, TextAnchor.MiddleRight, true);
  }

  void DrawScoreboardStrip(float rightX, float y, float height) {
   if (Plugin.Match == null) return;
   var teams = Plugin.Match.Scores.OrderBy(x => x.Key).ToList();
   if (teams.Count == 0) return;
   float gap = 8f;
   float[] widths = new float[teams.Count];
   float totalW = 0f;
   for (int i = 0; i < teams.Count; i++) {
    int cnt = Plugin.Match.Builds.Values.Count(b => b.Team == teams[i].Key);
    widths[i] = 92f + Math.Max(0, cnt - 1) * 20f;
    totalW += widths[i] + (i > 0 ? gap : 0f);
   }
   float curX = rightX - totalW;
   for (int i = 0; i < teams.Count; i++) {
    DrawTeamScorePill(new Rect(curX, y, widths[i], height), teams[i].Key, teams[i].Value, Plugin.Match.Goal);
    curX += widths[i] + gap;
   }
  }

  bool Action(Rect r, string value, bool highlighted = false, bool enabled = true, Color? accentOverride = null) {
   bool active = enabled && GUI.enabled;
   bool hover = active && r.Contains(Event.current.mousePosition);
   Color accent = accentOverride.HasValue ? accentOverride.Value : Mint;
   Color fill = !enabled ? Alpha(Panel, 0.78f) : (highlighted ? accent : (hover ? Color.Lerp(CardBg, accent, 0.24f) : CardBg));
   Color border = !enabled ? Alpha(Muted, 0.22f) : (highlighted ? accent : (hover ? accent : Alpha(accent, 0.35f)));
   RoundBox(r, fill, border, 1.5f);
   Color txtCol = highlighted ? Ink : (enabled ? White : Muted);
   int maxSz = r.height < 28f ? 12 : (r.height < 36f ? 14 : 16);
   GUIStyle st = FitSingleLine(value, Math.Max(16f, r.width - 12f), maxSz, 10, txtCol, TextAnchor.MiddleCenter, true);
   TextAt(r, value, st);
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
      if (inspector || sandboxEditor) GUI.enabled = false;
      Modal();
      GUI.enabled = prevEnabled;
      if (sandboxEditor && Plugin.SandboxMode && Plugin.Match != null) SandboxEditor();
      else if (inspector && Plugin.Match != null) Inspect();
      MarkRendered();
      return;
     }
     // Zero buttons or HUD clutter while a round is actively playing; TAB = Builds/Scores, F9 = Sandbox Editor!
     if (Plugin.Active && Plugin.Match != null) {
      if (Plugin.State == DraftPhase.Fighting) {
       GUI.matrix = before;
       GUI.depth = -200;
       PerkRuntime.RenderInGameCurseOverlays();
       GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280 * scale) / 2, (Screen.height - 720 * scale) / 2, 0), Quaternion.identity, new Vector3(scale, scale, 1));
       GUI.depth = -1000;
      }
      if (sandboxEditor && Plugin.SandboxMode) SandboxEditor();
      else if (inspector) Inspect();
      MarkRendered();
      return;
     }
     if (DraftNet.IsOnlineSession && GameSession.inMenus) OnlineLobbyBadge();
     if (Plugin.PendingSaveLoad && GameSession.inMenus && !Plugin.SandboxMode) {
      Rect sr = new Rect(DraftNet.IsOnlineSession ? 448 : 835, 12, 246, 38);
      RoundBox(sr, Alpha(Ink, 0.92f), Gold, 1.6f);
      TextAt(sr, "WILL LOAD SAVE (R" + cachedSaveRound + ") ON START", Text(13, Gold, TextAnchor.MiddleCenter, true));
     }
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
   bool hostSandbox = DraftNet.HostSandboxMode;
   bool hostOn = DraftNet.HostDraftEnabled;
   Color accent = hostSandbox ? (ready ? Gold : Coral) : (ready ? Mint : (!hostOn ? Muted : (total <= 1 ? Gold : Coral)));
   string text;
   if (hostSandbox) {
    if (ready) text = "ONLINE SANDBOX READY  (" + modded + "/" + total + ")  ·  F9 IN-GAME";
    else text = "ONLINE SANDBOX: " + modded + "/" + total + " MODDED  (CHECK MOD)";
   } else if (total <= 1) text = hostOn ? "ONLINE DRAFT: WAITING FOR FRIENDS" : "ONLINE DRAFT: OFF";
   else if (!hostOn) text = "ONLINE DRAFT: OFF (HOST)";
   else if (ready) text = "ONLINE DRAFT READY  (" + modded + "/" + total + ")  ·  FIRST TO " + DraftNet.HostDraftGoal;
   else text = "ONLINE: " + modded + "/" + total + " MODDED  (VERSION/MOD CHECK)";
   Rect r = new Rect(695, 12, 386, 38);
   RoundBox(r, Alpha(Ink, 0.92f), accent, 1.6f);
   TextAt(r, text, Text(14, accent, TextAnchor.MiddleCenter, true));
  }

  void SettingsPanel() {
   bool onlineLobby = DraftNet.IsOnlineSession && GameSession.inMenus;
   bool isHost = !DraftNet.IsOnlineSession || DraftNet.IsHost;
   Rect p = new Rect(796, 62, 464, onlineLobby ? 574 : 542);
   RoundBox(p, Alpha(Ink, 0.96f), Mint, 2f);
   TextAt(new Rect(818, 74, 420, 40), "DRAFT SETTINGS", title);
   TextAt(new Rect(818, 115, 420, 24), DraftNet.IsOnlineSession ? (isHost ? "ONLINE LOBBY HOST / synced to peers" : "ONLINE LOBBY CLIENT / controlled by host") : "LOCAL & PRIVATE ONLINE MODE", subtitle);
   bool editable = !Plugin.Active && isHost;
   bool enabled = DraftNet.IsOnlineSession && !isHost ? DraftNet.HostDraftEnabled : Plugin.Enabled.Value;
   bool sandboxOn = DraftNet.IsOnlineSession && !isHost ? DraftNet.HostSandboxMode : Plugin.SandboxMode;
   int goal = DraftNet.IsOnlineSession && !isHost ? DraftNet.HostDraftGoal : Mathf.Clamp(Plugin.Goal.Value, 1, 30);

   if (Action(new Rect(818, 150, 420, 38), enabled ? "Draft mode: ON" : "Draft mode: OFF", enabled && !sandboxOn, editable)) {
    Plugin.Enabled.Value = !Plugin.Enabled.Value;
    if (Plugin.Enabled.Value) Plugin.SandboxMode = false;
    DraftNet.NotifyConfigChanged();
   }

   string sbLabel = sandboxOn ? "Sandbox Mode (1-4P): ON  [F9 in arena]" : "Sandbox Mode (1-4P): OFF";
   if (Action(new Rect(818, 196, 420, 38), sbLabel, sandboxOn, editable, Gold)) {
    Plugin.SandboxMode = !Plugin.SandboxMode;
    if (Plugin.SandboxMode) Plugin.PendingSaveLoad = false;
    DraftNet.NotifyConfigChanged();
   }

   float yOff = 244f;
   TextAt(new Rect(818, yOff + 2, 280, 34), "First to " + goal + " wins", label);
   if (Action(new Rect(1110, yOff, 56, 36), "-", false, editable && goal > 1)) { Plugin.Goal.Value = Math.Max(1, Plugin.Goal.Value - 1); DraftNet.NotifyConfigChanged(); }
   if (Action(new Rect(1182, yOff, 56, 36), "+", false, editable && goal < 30)) { Plugin.Goal.Value = Math.Min(30, Plugin.Goal.Value + 1); DraftNet.NotifyConfigChanged(); }

   int enabledPerks = Catalog.Perks.Count(x => x.Enabled);
   if (Action(new Rect(818, yOff + 48, 420, 36), "RELOAD PERKS CONFIG  (" + enabledPerks + "/" + Catalog.Perks.Count + " ON)", false, isHost)) {
    DraftConfig.LoadOrGenerateConfigFile();
    if (DraftNet.IsOnlineSession && DraftNet.IsHost && Plugin.Active) DraftNet.BroadcastConfigSync();
    configNotice = "Reloaded BoplDraft_Perks.ini (" + Catalog.Perks.Count(x => x.Enabled) + " enabled)";
   }
   TextAt(new Rect(818, yOff + 88, 420, 32), String.IsNullOrEmpty(configNotice) ? "Edit BepInEx/config/BoplDraft_Perks.ini to tweak values." : configNotice, Text(13, Mint, TextAnchor.MiddleLeft));

   // Latest Saved Match loader (queues loading on match start so it NEVER gets overwritten!)
   float sy = yOff + 128f;
   RoundBox(new Rect(818, sy, 420, 96), Alpha(Panel, 0.9f), cachedHasSave ? Alpha(Gold, 0.65f) : Alpha(Muted, 0.25f), 1.5f);
   TextAt(new Rect(832, sy + 8, 392, 20), "LATEST SAVED MATCH", Text(12, Gold, TextAnchor.MiddleLeft, true));
   TextAt(new Rect(832, sy + 28, 392, 20), cachedSaveSummary, Text(13, cachedHasSave ? White : Muted, TextAnchor.MiddleLeft));
   bool canToggleLoad = cachedHasSave && isHost && !sandboxOn;
   string loadBtnText = Plugin.PendingSaveLoad ? "WILL LOAD SAVE ON MATCH START: ON" : "LOAD LATEST SAVE ON MATCH START";
   if (Action(new Rect(832, sy + 52, 392, 34), loadBtnText, Plugin.PendingSaveLoad, canToggleLoad, Gold)) {
    Plugin.PendingSaveLoad = !Plugin.PendingSaveLoad;
   }

   float fy = sy + 106f;
   if (onlineLobby) {
    int modded = DraftNet.ModdedCountInLobby(), total = DraftNet.TotalLobbyCount();
    var missing = DraftNet.MissingModNames();
    string peerLine = missing.Count == 0
     ? (sandboxOn ? "Online Sandbox active! Everyone can press F9 to customize builds." : (total <= 1 ? "Invite friends to your private lobby." : "All " + modded + "/" + total + " lobby players have Bopl Draft!"))
     : ("Missing / outdated mod: " + String.Join(", ", missing.ToArray()));
    TextAt(new Rect(818, fy, 420, 42), peerLine, Text(14, missing.Count == 0 && (total > 1 || sandboxOn) ? Mint : Gold, TextAnchor.MiddleLeft, true));
    TextAt(new Rect(818, fy + 44, 420, 44), Plugin.Status, small);
   } else {
    TextAt(new Rect(818, fy, 420, 48), sandboxOn ? "Start with 1-4 players! Press F9 or TAB in-arena to pick any weapons & perks." : Plugin.Status, small);
   }
  }

  void Modal() {
   GUI.DrawTexture(new Rect(0, 0, 1280, 720), backdrop);
   Fill(new Rect(0, 0, 1280, 5), Mint);
   TextAt(new Rect(34, 18, 460, 40), Plugin.Online ? "BOPL DRAFT  ·  ONLINE" : "BOPL DRAFT", title);
   TextAt(new Rect(37, 58, 600, 24), Plugin.RoundMessage, subtitle);

   // Top-right Scoreboard with colored Bopls on team color backgrounds
   if (Plugin.Match != null) {
    DrawScoreboardStrip(1244f, 22f, 46f);
   }

   if (Plugin.State == DraftPhase.Syncing || Plugin.State == DraftPhase.SettlingWait) { WaitingModal(); return; }
   if (Plugin.State == DraftPhase.Complete) { Recap(); return; }
   if (Plugin.State == DraftPhase.Ready) { Summary(); return; }

   var b = Plugin.Turn;
   if (b == null) return;
   bool isReveal = Plugin.State == DraftPhase.Reveal;
   bool canAct = DraftNet.CanLocalAct && !isReveal;
   Color teamFill, teamBorder;
   GetTeamColors(b.Team, out teamFill, out teamBorder);
   string playerName = DraftNet.PlayerLabel(b.Id);

   // Player turn pill with actual colored Bopl slime!
   Rect turnPill = new Rect(36, 96, 256, 48);
   RoundBox(turnPill, Color.Lerp(teamFill, Ink, 0.28f), teamBorder, 2f);
   DrawBopl(new Rect(turnPill.x + 8, turnPill.y + 8, 32, 32), b.Id);
   ShadowTextAt(new Rect(turnPill.x + 46, turnPill.y, turnPill.width - 54, turnPill.height), playerName, 16, White, TextAnchor.MiddleLeft, true);

   string headline;
   if (isReveal) headline = playerName + " CHOSE A CARD!";
   else if (canAct) {
    if (Plugin.State == DraftPhase.Initial) headline = "Choose your starting weapon";
    else if (Plugin.Replacement != null) headline = IsEcholocationPicker() ? "Choose guaranteed Rare/Unique target" : "Replace a weapon";
    else if (Plugin.PicksTotalForTurn > 1) headline = "Pick " + (Plugin.PicksTotalForTurn - Plugin.PicksRemaining + 1) + " of " + Plugin.PicksTotalForTurn + " cards";
    else headline = "Choose your next card";
   } else headline = "Spectating " + playerName + "...";
   TextAt(new Rect(306, 95, 580, 30), headline, Text(24, isReveal ? Mint : (Plugin.PicksTotalForTurn > 1 && canAct ? CursePurple : (canAct ? White : Gold)), TextAnchor.MiddleLeft, true));

   string sub;
   if (isReveal) sub = Plugin.PicksRemaining > 1 ? "Locking in pick - next pick coming up..." : "Locking in choice...";
   else if (canAct) {
    if (Plugin.State == DraftPhase.Initial) sub = "Pick 1 starting weapon. Build your perks every round you lose.";
    else {
     int activeCurses = b.ActiveCurseCount();
     string extraInfo = b.PendingGuaranteedRare
      ? FormatPendingGuarantees(b)
      : (activeCurses > 0 ? ("  |  " + activeCurses + " DEVIL'S BARGAIN" + (activeCurses > 1 ? "S" : "") + " ACTIVE") : "");
     sub = "Common: infinite  |  Rare: 3 tiers  |  Unique: 1 tier" + extraInfo;
    }
   } else sub = "Live spectator view  |  Press TAB to inspect builds";
   TextAt(new Rect(308, 127, 630, 20), sub, Text(13, b.PendingGuaranteedRare ? Gold : (b.ActiveCurseCount() > 0 && canAct ? CursePurple : Muted), TextAnchor.MiddleLeft, b.PendingGuaranteedRare));

   // On Initial Draft (Round 0), allow Host to directly Load Latest Save right here!
   bool canLoadHere = Plugin.State == DraftPhase.Initial && cachedHasSave && cachedSaveRound >= 1 && (!Plugin.Online || DraftNet.IsHost);
   if (canLoadHere) {
    if (Action(new Rect(938, 98, 306, 44), "LOAD SAVED MATCH (ROUND " + cachedSaveRound + ")", false, !inspector, Gold)) {
     var data = MatchSaveManager.LoadLatestSave();
     if (data != null) QueueUI(() => DraftNet.HostApplyLoadedSave(data));
    }
   } else {
    int perLoss = Math.Max(1, DraftConfig.Settings.LossesPerReroll);
    int lossRem = b.Losses % perLoss;
    TextAt(new Rect(960, 96, 282, 26), "REROLLS  " + b.Credits + " / " + DraftConfig.Settings.MaxRerolls, Text(19, Gold, TextAnchor.MiddleRight, true));
    TextAt(new Rect(960, 122, 282, 20), (b.Credits >= DraftConfig.Settings.MaxRerolls ? "MAX REROLLS" : (lossRem + "/" + perLoss + " losses to +1")), Text(13, Muted, TextAnchor.MiddleRight));
   }

   if (canAct && Plugin.Replacement != null) { Loadout(b); return; }

   int count = Plugin.Cards.Count;
   Rect[] cardRects = ComputeCardRects(count);
   bool compactGrid = count >= 6;

   int activeCard = -1;
   bool allowMouseDraft = CanMouseControlDraftSelection();
   if (canAct && !inspector) {
    int mouseCard = -1;
    if (allowMouseDraft) {
     Vector2 mp = Event.current.mousePosition;
     if ((mp - lastMousePos).sqrMagnitude > 2f) {
      lastMousePos = mp;
      usingKeyboardNav = false;
      focus = -1;
     }
     for (int i = 0; i < count; i++) {
      if (cardRects[i].Contains(mp)) { mouseCard = i; break; }
     }
     activeCard = usingKeyboardNav ? (focus >= 0 && focus < count ? focus : -1) : mouseCard;
    } else {
     activeCard = focus >= 0 && focus < count ? focus : -1;
    }
    if (Event.current.type == EventType.Repaint) {
     sbyte localHover = (sbyte)activeCard;
     Plugin.HoveredCardIndex = localHover;
     DraftNet.SendHoverIfChanged(localHover);
    }
   }

   for (int i = 0; i < count; i++) {
    DrawCard(cardRects[i], Plugin.Cards[i], b, i, canAct && !inspector, isReveal, activeCard == i, compactGrid, allowMouseDraft);
   }

   RoundBox(new Rect(36, 594, 1208, 82), Alpha(Ink, 0.90f), Alpha(Mint, 0.25f), 1.5f);
   int maxSlots = b.MaxWeaponSlots;
   TextAt(new Rect(52, 600, 340, 18), "ACTIVE WEAPONS  " + b.Weapons.Count + " / " + maxSlots, Text(13, Muted, TextAnchor.MiddleLeft, true));
   for (int j = 0; j < 3; j++) {
    Rect slot = new Rect(52 + j * 128, 622, 116, 43);
    bool locked = j >= maxSlots;
    RoundBox(slot, locked ? Alpha(Coral, 0.14f) : Panel, locked ? Alpha(Coral, 0.45f) : Alpha(Muted, 0.25f), 1.2f);
    if (j < b.Weapons.Count) {
     Icon(new Rect(slot.x + 5, slot.y + 5, 32, 32), b.Weapons[j]);
     TextAt(new Rect(slot.x + 40, slot.y + 1, 73, 41), b.Weapons[j], FitSingleLine(b.Weapons[j], 71f, 13, 9, White, TextAnchor.MiddleLeft, true));
    } else {
     TextAt(slot, locked ? "LOCKED" : "EMPTY", Text(12, locked ? Coral : Muted, TextAnchor.MiddleCenter, locked, false));
    }
   }

   TextAt(new Rect(450, 603, 360, 26), b.Levels.Count + " perks  |  " + Plugin.Queue.Count + " waiting in queue", label);
   TextAt(new Rect(450, 634, 360, 30), isReveal ? "Advancing to next player..." : (canAct ? "Pick a weapon, perk, or skip" : ("Watching " + playerName + " decide")), Text(15, isReveal ? Mint : Muted, TextAnchor.MiddleLeft));

   if (canAct) {
    bool canSkip = Plugin.State == DraftPhase.Draft;
    int rerollFocusIdx = count;
    int skipFocusIdx = count + (b.Credits > 0 ? 1 : 0);
    if (canSkip) {
     if (Action(new Rect(830, 608, 210, 53), "REROLL (" + b.Credits + ")  /  R", usingKeyboardNav && b.Credits > 0 && focus == rerollFocusIdx, !inspector && b.Credits > 0, Gold) && allowMouseDraft) QueueUI(() => Plugin.Reroll());
     if (Action(new Rect(1050, 608, 178, 53), "SKIP PICK  /  S", usingKeyboardNav && focus == skipFocusIdx, !inspector, Coral) && allowMouseDraft) QueueUI(() => Plugin.Skip());
     TextAt(new Rect(37, 685, 1205, 25), allowMouseDraft ? ("Mouse or arrows + Enter  |  1-" + Math.Min(9, count) + " quick select  |  R to reroll  |  S to skip  |  TAB to inspect builds") : "Gamepad D-Pad/Stick + A to choose  |  Y to reroll  |  X to skip  |  Select to inspect builds", Text(14, Muted, TextAnchor.MiddleCenter));
    } else {
     if (Action(new Rect(925, 608, 303, 53), "REROLL (" + b.Credits + ")  /  R", usingKeyboardNav && focus == rerollFocusIdx, !inspector && b.Credits > 0, Gold) && allowMouseDraft) QueueUI(() => Plugin.Reroll());
     TextAt(new Rect(37, 685, 1205, 25), allowMouseDraft ? ("Mouse or arrows + Enter  |  1-" + Math.Min(9, count) + " quick select  |  R to reroll  |  TAB to inspect builds") : "Gamepad D-Pad/Stick + A to choose  |  Y to reroll  |  Select to inspect builds", Text(14, Muted, TextAnchor.MiddleCenter));
    }
   } else {
    if (Action(new Rect(925, 608, 303, 53), inspector ? "CLOSE BUILDS  /  TAB" : "INSPECT BUILDS  /  TAB", false, true)) inspector = !inspector;
    TextAt(new Rect(37, 685, 1205, 25), isReveal ? "Choice locked!" : ("Waiting for " + playerName + "  |  Press TAB to inspect builds"), Text(14, isReveal ? Mint : Gold, TextAnchor.MiddleCenter));
   }
  }

  void WaitingModal() {
   Rect box = new Rect(290, 250, 700, 180);
   RoundBox(box, Alpha(Ink, 0.94f), Mint, 2f);
   string head = Plugin.State == DraftPhase.Syncing ? "SYNCING MATCH WITH HOST..." : "SYNCING ROUND RESULTS...";
   TextAt(new Rect(310, 278, 660, 48), head, Text(28, White, TextAnchor.MiddleCenter, true));
   TextAt(new Rect(310, 336, 660, 54), String.IsNullOrEmpty(Plugin.RoundMessage) ? "Waiting for all online players to finish synchronizing." : Plugin.RoundMessage, Text(17, Muted, TextAnchor.MiddleCenter));
  }

  Rect[] ComputeCardRects(int count) {
   var rects = new Rect[Math.Max(0, count)];
   if (count <= 0) return rects;
   if (count <= 5) {
    float gap = count <= 3 ? 22f : (count == 4 ? 16f : 12f);
    float width = count <= 3 ? 372f : (count == 4 ? 286f : 230f);
    float totalW = count * width + (count - 1) * gap;
    float startX = (1280f - totalW) * 0.5f;
    for (int i = 0; i < count; i++) {
     rects[i] = new Rect(startX + i * (width + gap), 166f, width, 412f);
    }
    return rects;
   }
   int topRow = (count + 1) / 2;
   int botRow = count - topRow;
   float colGap = 14f;
   float rowGap = 14f;
   float cardH = 200f;
   float cardW = Mathf.Min(360f, (1208f - (topRow - 1) * colGap) / topRow);
   float topStartX = (1280f - (topRow * cardW + (topRow - 1) * colGap)) * 0.5f;
   float botStartX = (1280f - (botRow * cardW + (botRow - 1) * colGap)) * 0.5f;
   for (int i = 0; i < topRow; i++) {
    rects[i] = new Rect(topStartX + i * (cardW + colGap), 164f, cardW, cardH);
   }
   for (int i = 0; i < botRow; i++) {
    rects[topRow + i] = new Rect(botStartX + i * (cardW + colGap), 164f + cardH + rowGap, cardW, cardH);
   }
   return rects;
  }

  void DrawCard(Rect baseRect, Card c, Build b, int i, bool canAct, bool isReveal, bool isLocalActive, bool compact, bool allowMouse = true) {
   PerkDef p = c.Kind == Kind.Perk ? Catalog.Perk(c.Id) : null;
   bool isCurse = p != null && p.IsNegative;
   Color rarity = c.Kind == Kind.Weapon ? Mint : (p != null ? RarityColors[Math.Min(RarityColors.Length - 1, (int)p.Rarity)] : White);
   bool upgrade = p != null && !isCurse && b.Level(p.Id) > 0;
   bool isPicked = isReveal && Plugin.PickedCardIndex == i;
   bool isOtherDimmed = isReveal && Plugin.PickedCardIndex >= 0 && Plugin.PickedCardIndex != i;
   bool isRemoteHover = !canAct && !isReveal && Plugin.HoveredCardIndex == i;
   bool active = isPicked || isRemoteHover || (canAct && isLocalActive);

   Rect r = baseRect;
   float pulse = 0f;
   if (isPicked) {
    float t = Mathf.Clamp01((Time.realtimeSinceStartup - Plugin.RevealStartedAt) / Math.Max(0.2f, DraftConfig.Settings.PickRevealSeconds));
    float pop = Mathf.Sin(Mathf.Min(1f, t * 2.2f) * Mathf.PI * 0.5f) * (compact ? 10f : 14f);
    pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 14f);
    r = new Rect(baseRect.x - pop * 0.5f, baseRect.y - pop * 0.8f, baseRect.width + pop, baseRect.height + pop);
   } else if (isRemoteHover) {
    pulse = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 8f);
    r = new Rect(baseRect.x, baseRect.y - 5f, baseRect.width, baseRect.height);
   } else if (active && canAct) {
    r = new Rect(baseRect.x, baseRect.y - 4f, baseRect.width, baseRect.height);
   }

   float dimAlpha = isOtherDimmed ? 0.35f : 1f;
   Color oldGui = GUI.color;
   if (isOtherDimmed) GUI.color = new Color(1f, 1f, 1f, dimAlpha);

   if (isCurse) {
    DrawPurpleFlames(r, dimAlpha);
   }

   Round(new Rect(r.x + 3, r.y + 7, r.width, r.height), Alpha(Color.black, 0.38f * dimAlpha));
   float curseFlicker = isCurse ? (0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 6.5f)) : 0f;
   Color baseBg = isCurse ? CurseBg : CardBg;
   Color borderCol = isPicked
    ? Color.Lerp(rarity, White, 0.35f + 0.35f * pulse)
    : (isCurse
     ? Color.Lerp(CursePurple, CurseCrimson, active ? (0.25f + 0.35f * curseFlicker) : (0.18f + 0.25f * curseFlicker))
     : (isRemoteHover ? Color.Lerp(rarity, Gold, 0.45f * pulse) : (active ? rarity : Alpha(rarity, 0.55f))));
   RoundBox(r, baseBg, borderCol, isPicked ? 4f : (isCurse ? 2.8f : 2.2f));
   if (active || isCurse) Round(new Rect(r.x + 5, r.y + 5, r.width - 10, r.height - 10), Color.Lerp(baseBg, borderCol, isPicked ? 0.22f : (active ? 0.14f : 0.06f)));

   string name = c.Kind == Kind.Weapon ? c.Id : (p != null ? p.Name : c.Id);
   bool narrow = r.width < 255f;
   int curseDur = Math.Max(1, DraftConfig.Settings.DevilsBargainDuration) + (isCurse && p != null && !String.Equals(p.Id, "neg_curse_extend", StringComparison.OrdinalIgnoreCase) && b != null ? b.CurseDurationBonus() : 0);
   string curseRewardText = isCurse && p != null ? FormatCurseReward(p, c, b) : "";

   if (compact) {
    Rect tag = new Rect(r.x + 10, r.y + 8, r.width - 20, 22);
    Round(tag, Alpha(isCurse ? CurseCrimson : rarity, 0.22f));
    string cTag = c.Kind == Kind.Weapon ? "WEAPON" : (isCurse ? ("DEVIL'S BARGAIN · " + curseDur + "R") : (p != null ? p.Rarity.ToString().ToUpperInvariant() : "PERK"));
    if (isPicked) cTag = "CHOSEN · " + cTag;
    TextAt(tag, cTag, Text(11, isPicked ? White : (isCurse ? CurseCrimson : rarity), TextAnchor.MiddleCenter, true, false));

    Rect iconBox = new Rect(r.x + 10, r.y + 36, 44, 44);
    Round(iconBox, Alpha(Ink, 0.78f));
    if (isCurse && devilEmblemTex != null) { GUI.DrawTexture(new Rect(iconBox.x + 2, iconBox.y + 2, 40, 40), devilEmblemTex); }
    else if (c.Kind == Kind.Weapon) Icon(new Rect(iconBox.x + 4, iconBox.y + 4, 36, 36), c.Id);
    else if (p != null && p.Weapon != null) Icon(new Rect(iconBox.x + 4, iconBox.y + 4, 36, 36), p.Weapon);
    else TextAt(iconBox, "GEN", Text(13, rarity, TextAnchor.MiddleCenter, true, false));

    TextAt(new Rect(r.x + 60, r.y + 36, r.width - 70, 24), name, FitSingleLine(name, Math.Max(40f, r.width - 74f), 15, 11, White, TextAnchor.MiddleLeft, true));
    string subLbl = c.Kind == Kind.Weapon ? "WEAPON" : (isCurse ? "CURSE + REWARD" : (p.Weapon == null ? "GENERAL" : p.Weapon.ToUpperInvariant()));
    TextAt(new Rect(r.x + 60, r.y + 58, r.width - 70, 18), subLbl, Text(11, isCurse ? CursePurple : Muted, TextAnchor.MiddleLeft, true, false));

    Rect descBox = new Rect(r.x + 10, r.y + 84, r.width - 20, 74);
    Round(descBox, Alpha(isCurse ? CursePurple : rarity, 0.12f));
    if (isCurse && p != null) {
     TextAt(new Rect(descBox.x + 6, descBox.y + 3, descBox.width - 12, 36), PerkFormatting.Colorize(p.Description), Text(11, new Color(1f, 0.80f, 0.88f, 1f), TextAnchor.MiddleCenter, false, true, true));
     TextAt(new Rect(descBox.x + 6, descBox.y + 40, descBox.width - 12, 30), "REWARD: " + curseRewardText, Text(10, Gold, TextAnchor.MiddleCenter, true, true));
    } else if (c.Kind == Kind.Weapon) {
     TextAt(new Rect(descBox.x + 6, descBox.y + 4, descBox.width - 12, 66), PerkFormatting.Colorize(DescribeWeapon(c.Id)), Text(12, White, TextAnchor.MiddleCenter, false, true, true));
    } else if (p != null) {
     int lvl = isPicked ? Math.Max(0, b.Level(p.Id) - 1) : b.Level(p.Id);
     TextAt(new Rect(descBox.x + 6, descBox.y + 4, descBox.width - 12, 66), PerkFormatting.Colorize(p.FormatTierSummary(lvl)), Text(12, White, TextAnchor.MiddleCenter, false, true, true));
    }

    Rect selBtn = new Rect(r.x + 10, r.y + 164, r.width - 20, 28);
    Round(selBtn, isPicked ? Mint : (active ? (isCurse ? CursePurple : rarity) : Alpha(rarity, 0.20f)));
    string cBtn = isPicked ? "LOCKED IN!" : (!canAct ? "SPECTATING" : ((isCurse ? "ACCEPT  /  " : "CHOOSE  /  ") + (i + 1)));
    TextAt(selBtn, cBtn, Text(12, (active || isPicked) ? Ink : rarity, TextAnchor.MiddleCenter, true, false));
   } else {
    Rect tag = new Rect(r.x + 12, r.y + 14, r.width - 24, 28);
    Round(tag, Alpha(isCurse ? CurseCrimson : rarity, 0.22f));
    string tagText = c.Kind == Kind.Weapon
     ? "WEAPON"
     : (isCurse
      ? ("DEVIL'S BARGAIN  ·  " + curseDur + "R")
      : (p == null ? "PERK" : p.Rarity.ToString().ToUpperInvariant() + (upgrade ? "  /  UPGRADE" : "")));
    if (isPicked) tagText = "CHOSEN  ·  " + tagText;
    else if (isRemoteHover) tagText = "HOVERING  ·  " + tagText;
    TextAt(tag, tagText, Text(narrow ? 11 : 13, isPicked ? White : (isCurse ? CurseCrimson : rarity), TextAnchor.MiddleCenter, true, false));

    Rect art = new Rect(r.x + 12, r.y + 48, r.width - 24, isCurse ? 86 : 100);
    Round(art, Alpha(Ink, isCurse ? 0.82f : 0.72f));
    float haloSz = isCurse ? 78f : 90f;
    Rect halo = new Rect(art.center.x - haloSz * 0.5f, art.y + (art.height - haloSz) * 0.5f, haloSz, haloSz);
    Round(halo, Alpha(isCurse ? CursePurple : rarity, isCurse ? 0.24f : 0.16f));
    if (isCurse && devilEmblemTex != null) {
     GUI.DrawTexture(new Rect(art.center.x - 38, art.y + 5, 76, 76), devilEmblemTex);
    } else if (c.Kind == Kind.Weapon) Icon(new Rect(art.center.x - 44, art.y + 6, 88, 86), c.Id);
    else if (p != null && p.Weapon != null) Icon(new Rect(art.center.x - 44, art.y + 6, 88, 86), p.Weapon);
    else TextAt(halo, "GEN", Text(24, rarity, TextAnchor.MiddleCenter, true));

    float nameY = isCurse ? (r.y + 140) : (r.y + 156);
    TextAt(new Rect(r.x + 10, nameY, r.width - 20, 34), name, FitSingleLine(name, Math.Max(60f, r.width - 24f), narrow ? 18 : 22, 13, isCurse ? Color.Lerp(White, CursePurple, 0.22f) : White, TextAnchor.MiddleCenter, true));

    if (isCurse && p != null) {
     Rect curseBox = new Rect(r.x + 12, r.y + 178, r.width - 24, 92);
     RoundBox(curseBox, Alpha(new Color(0.18f, 0.03f, 0.14f, 1f), 0.92f), Alpha(CurseCrimson, 0.55f), 1.3f);
     TextAt(new Rect(curseBox.x + 8, curseBox.y + 4, curseBox.width - 16, 16), "CURSE  (" + curseDur + " ROUNDS)", Text(10, CurseCrimson, TextAnchor.MiddleCenter, true, false));
     TextAt(new Rect(curseBox.x + 8, curseBox.y + 20, curseBox.width - 16, 68), PerkFormatting.Colorize(p.Description), Text(narrow ? 12 : 14, White, TextAnchor.MiddleCenter, false, true, true));

     Rect rewBox = new Rect(r.x + 12, r.y + 276, r.width - 24, 78);
     RoundBox(rewBox, Alpha(new Color(0.14f, 0.11f, 0.04f, 1f), 0.92f), Alpha(Gold, 0.65f), 1.3f);
     TextAt(new Rect(rewBox.x + 8, rewBox.y + 4, rewBox.width - 16, 16), "REWARD", Text(10, Gold, TextAnchor.MiddleCenter, true, false));
     TextAt(new Rect(rewBox.x + 8, rewBox.y + 20, rewBox.width - 16, 54), curseRewardText, Text(narrow ? 11 : 13, Mint, TextAnchor.MiddleCenter, true, true));
    } else if (c.Kind == Kind.Weapon) {
     TextAt(new Rect(r.x + 14, r.y + 198, r.width - 28, 84), PerkFormatting.Colorize(DescribeWeapon(c.Id)), Text(narrow ? 14 : 16, White, TextAnchor.MiddleCenter, false, true, true));
     Round(new Rect(r.x + 12, r.y + 292, r.width - 24, 48), Alpha(Mint, 0.12f));
     TextAt(new Rect(r.x + 16, r.y + 296, r.width - 32, 40), b.Weapons.Count >= b.MaxWeaponSlots ? "Replace one equipped weapon" : "Add to an empty weapon slot", Text(narrow ? 13 : 15, Mint, TextAnchor.MiddleCenter, true));
    } else if (p != null) {
     int level = isPicked ? Math.Max(0, b.Level(p.Id) - 1) : b.Level(p.Id);
     TextAt(new Rect(r.x + 14, r.y + 196, r.width - (narrow ? 86 : 112), 22), p.Weapon == null ? "GENERAL PERK" : p.Weapon.ToUpperInvariant(), Text(narrow ? 11 : 13, Muted, TextAnchor.MiddleLeft, true, false));
     if (p.Rarity == Rarity.Rare) {
      float pipW = narrow ? 16f : 20f;
      float pipStep = narrow ? 19f : 24f;
      float pipX = r.xMax - (pipStep * 3f + 10f);
      for (int z = 0; z < 3; z++) Round(new Rect(pipX + z * pipStep, r.y + 201, pipW, 10), z < level ? Mint : z == level ? rarity : Panel);
     } else if (p.Rarity == Rarity.Common) {
      TextAt(new Rect(r.xMax - 86, r.y + 196, 74, 22), "LVL " + (level + 1), Text(narrow ? 11 : 13, Mint, TextAnchor.MiddleRight, true, false));
     } else {
      TextAt(new Rect(r.xMax - 86, r.y + 196, 74, 22), "UNIQUE", Text(narrow ? 11 : 13, Gold, TextAnchor.MiddleRight, true, false));
     }
     Round(new Rect(r.x + 12, r.y + 224, r.width - 24, 126), Alpha(rarity, 0.11f));
     TextAt(new Rect(r.x + 18, r.y + 230, r.width - 36, 114), PerkFormatting.Colorize(p.FormatTierSummary(level)), Text(narrow ? 14 : 16, White, TextAnchor.MiddleCenter, false, true, true));
    }

    Rect select = new Rect(r.x + 12, r.y + 362, r.width - 24, 36);
    Round(select, isPicked ? Mint : (active ? (isCurse ? CursePurple : rarity) : Alpha(rarity, 0.20f)));
    string btnText;
    if (isPicked) btnText = "LOCKED IN!";
    else if (isRemoteHover) btnText = "HOVERING";
    else if (!canAct) btnText = "SPECTATING";
    else btnText = (isCurse ? "ACCEPT  /  " : (upgrade ? "UPGRADE  /  " : "CHOOSE  /  ")) + (i + 1);
    TextAt(select, btnText, Text(narrow ? 13 : 15, (active || isPicked) ? Ink : rarity, TextAnchor.MiddleCenter, true, false));
   }

   GUI.color = oldGui;
   if (canAct && allowMouse && GUI.Button(r, GUIContent.none, GUIStyle.none)) QueueUI(() => Activate(i));
  }

  static string FormatPendingGuarantees(Build b) {
   if (b == null || b.PendingGuaranteedTargets.Count == 0) return "";
   var parts = new List<string>();
   for (int i = 0; i < b.PendingGuaranteedTargets.Count; i++) {
    string t = b.PendingGuaranteedTargets[i];
    if (!String.IsNullOrEmpty(t) && t.StartsWith("ALL:", StringComparison.OrdinalIgnoreCase)) {
     parts.Add("ALL " + t.Substring(4).ToUpperInvariant());
    } else {
     parts.Add(String.IsNullOrEmpty(t) ? "ANY" : t.ToUpperInvariant());
    }
   }
   return "  |  GUARANTEED: " + String.Join(", ", parts.ToArray()) + "!";
  }

  static string FormatCurseReward(PerkDef p, Card c, Build b) {
   if (p == null) return "";
   if (p.CurseReward == CurseRewardKind.GuaranteedWeaponRareNoWeapons) {
    string tgt = (c != null && !String.IsNullOrEmpty(c.RewardTarget)) ? c.RewardTarget.ToUpperInvariant() : "RANDOM WEAPON";
    return "1 guaranteed Rare/Unique for " + tgt + " next draft + no weapons";
   }
   if (p.CurseReward == CurseRewardKind.GuaranteedWeaponRareNext) {
    string tgt = (c != null && !String.IsNullOrEmpty(c.RewardTarget)) ? c.RewardTarget.ToUpperInvariant() : "RANDOM WEAPON";
    return "1 guaranteed Rare/Unique for " + tgt + " next draft";
   }
   if (p.CurseReward == CurseRewardKind.DarkPactOrOfferNoWeapons) {
    var dp = Catalog.Perk("gen_dark_pact");
    if (b != null && dp != null && b.Level("gen_dark_pact") >= dp.EffectiveMaxTier()) {
     return "+1 perk choice + no weapons in draft (Dark Temptation maxed)";
    }
   }
   return p.RewardSummary;
  }

  void Loadout(Build b) {
   bool allowMouseDraft = CanMouseControlDraftSelection();
   if (IsEcholocationPicker()) {
    TextAt(new Rect(36, 165, 1208, 48), "Echolocation Bargain: choose a weapon — all choices next draft will be for that weapon (Unique > Rare > Common).", subtitle);
    int totalOpts = b.Weapons.Count;
    float width = 300f;
    float gap = 20f;
    float x = (1280f - totalOpts * width - Math.Max(0, totalOpts - 1) * gap) / 2f;
    for (int i = 0; i < b.Weapons.Count; i++) {
     int slot = i;
     Rect r = new Rect(x + i * (width + gap), 230, width, 280);
     RoundBox(r, CurseBg, focus == i ? Gold : Alpha(CursePurple, 0.55f), 2f);
     TextAt(new Rect(r.x + 16, r.y + 12, r.width - 32, 26), "EQUIPPED WEAPON", Text(13, CursePurple, TextAnchor.MiddleCenter, true, false));
     Icon(new Rect(r.center.x - 52, r.y + 48, 104, 104), b.Weapons[i]);
     TextAt(new Rect(r.x + 12, r.y + 168, r.width - 24, 48), b.Weapons[i], FitSingleLine(b.Weapons[i], r.width - 28f, 22, 14, White, TextAnchor.MiddleCenter, true));
     if (Action(new Rect(r.x + 18, r.y + 228, r.width - 36, 38), "CHOOSE WEAPON", focus == i, true, Gold) && allowMouseDraft) QueueUI(() => Activate(slot));
    }
    int backIdx = b.Weapons.Count;
    if (Action(new Rect(490, 535, 300, 48), "BACK TO CARDS", focus == backIdx) && allowMouseDraft) QueueUI(() => Activate(backIdx));
    TextAt(new Rect(36, 605, 1208, 54), "All choices in your next draft will belong to the selected weapon, prioritizing Unique, then Rare, then Common.", Text(16, Muted, TextAnchor.MiddleCenter));
    return;
   }

   TextAt(new Rect(36, 165, 1208, 48), "Replace one weapon with " + Plugin.Replacement.Id + ". Your permanent perks are kept.", subtitle);
   float rwidth = 300, rgap = 20, rx = (1280 - b.Weapons.Count * rwidth - (b.Weapons.Count - 1) * rgap) / 2f;
   for (int i = 0; i < b.Weapons.Count; i++) {
    int slot = i;
    Rect r = new Rect(rx + i * (rwidth + rgap), 230, rwidth, 280);
    RoundBox(r, CardBg, focus == i ? Mint : Alpha(Muted, 0.45f), 2f);
    TextAt(new Rect(r.x + 16, r.y + 12, r.width - 32, 26), "EQUIPPED SLOT " + (i + 1), Text(14, Muted, TextAnchor.MiddleCenter, true));
    Icon(new Rect(r.center.x - 55, r.y + 48, 110, 110), b.Weapons[i]);
    TextAt(new Rect(r.x + 12, r.y + 170, r.width - 24, 48), b.Weapons[i], center);
    if (Action(new Rect(r.x + 18, r.y + 230, r.width - 36, 36), "REPLACE", focus == i) && allowMouseDraft) QueueUI(() => Activate(slot));
   }
   if (Plugin.State == DraftPhase.Draft) {
    if (Action(new Rect(360, 535, 270, 48), "BACK TO CARDS", focus == b.Weapons.Count) && allowMouseDraft) QueueUI(() => Activate(b.Weapons.Count));
    if (Action(new Rect(650, 535, 270, 48), "SKIP PICK  /  S", false, true, Coral) && allowMouseDraft) QueueUI(() => Plugin.Skip());
   } else {
    if (Action(new Rect(490, 535, 300, 48), "BACK TO CARDS", focus == b.Weapons.Count) && allowMouseDraft) QueueUI(() => Activate(b.Weapons.Count));
   }
   TextAt(new Rect(36, 605, 1208, 54), "Weapon perks stay saved when unequipped. Reacquire that weapon to reactivate them.", Text(17, Muted, TextAnchor.MiddleCenter));
  }

  void Summary() {
   string readyTitle = Plugin.SandboxMode ? "ONLINE SANDBOX  ·  CUSTOMIZE BUILDS" : ("READY FOR ROUND " + (Plugin.Match.Rounds + 1));
   TextAt(new Rect(36, 102, 620, 46), readyTitle, title);
   if (Plugin.SandboxMode) {
    float rx = 1244f;
    if (Action(new Rect(rx - 184f, 106, 184, 38), inspector ? "CLOSE BUILDS / TAB" : "BUILDS / TAB", false, true)) {
     inspector = !inspector;
    }
    rx -= 194f;
    if (!Plugin.Online || DraftNet.IsHost) {
     if (Action(new Rect(rx - 186f, 106, 186, 38), Plugin.SandboxNoCooldowns ? "NO COOLDOWNS: ON" : "NO COOLDOWNS: OFF", Plugin.SandboxNoCooldowns, true, Mint)) {
      DraftNet.HostToggleSandboxNoCooldowns(!Plugin.SandboxNoCooldowns);
     }
     rx -= 196f;
    }
    if (Action(new Rect(rx - 196f, 106, 196, 38), "EDIT BUILD  (F9)", true, true, Gold)) {
     OpenSandboxEditor();
    }
   } else {
    bool canLoad = (!Plugin.Online || DraftNet.IsHost) && cachedHasSave && cachedSaveRound >= 1;
    if (Action(new Rect(canLoad ? 756 : 1036, 106, 208, 38), inspector ? "CLOSE BUILDS / TAB" : "BUILDS / TAB", false, true)) {
     inspector = !inspector;
    }
    if (canLoad) {
     if (Action(new Rect(976, 106, 268, 38), "LOAD LATEST SAVE (R" + cachedSaveRound + ")", false, true, Gold)) {
      var data = MatchSaveManager.LoadLatestSave();
      if (data != null) QueueUI(() => DraftNet.HostApplyLoadedSave(data));
     }
    }
   }

   var builds = Plugin.Match.Builds.Values.OrderBy(x => x.Team).ThenBy(x => x.Id).ToList();
   for (int i = 0; i < builds.Count; i++) {
    var b = builds[i];
    Color teamFill, teamBorder;
    GetTeamColors(b.Team, out teamFill, out teamBorder);
    Rect r = new Rect(36 + i * (1208f / builds.Count), 166, 1208f / builds.Count - 12, 354);
    RoundBox(r, Panel, Alpha(teamBorder, 0.72f), 2f);

    // Header band with colored Bopl + player name + wins
    Rect head = new Rect(r.x + 10, r.y + 10, r.width - 20, 44);
    Round(head, Alpha(teamFill, 0.30f));
    DrawBopl(new Rect(head.x + 6, head.y + 6, 32, 32), b.Id);
    ShadowTextAt(new Rect(head.x + 44, head.y, head.width - 102, head.height), DraftNet.PlayerLabel(b.Id), 16, White, TextAnchor.MiddleLeft, true);
    ShadowTextAt(new Rect(head.xMax - 58, head.y, 50, head.height), Plugin.Match.Score(b.Team) + "W", 16, teamBorder, TextAnchor.MiddleRight, true);

    if (b.Weapons.Count == 0) {
     TextAt(new Rect(r.x + 16, r.y + 92, r.width - 32, 40), "NO WEAPONS (0/" + b.MaxWeaponSlots + ")", Text(15, Coral, TextAnchor.MiddleCenter, true));
    } else {
     for (int j = 0; j < b.Weapons.Count && j < 3; j++) {
      Rect a = new Rect(r.x + 14, r.y + 66 + 46 * j, r.width - 28, 38);
      Round(a, Alpha(Ink, 0.55f));
      Icon(new Rect(a.x + 4, a.y + 2, 34, 34), b.Weapons[j]);
      TextAt(new Rect(a.x + 44, a.y, a.width - 48, 38), b.Weapons[j], Text(16, White, TextAnchor.MiddleLeft, true));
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
     string readyLabel = localReady ? "WAITING FOR PLAYERS (" + rCount + "/" + total + ")" : "READY FOR ROUND " + (Plugin.Match.Rounds + 1) + " (" + rCount + "/" + total + ")";
     if (Action(new Rect(36, 555, 840, 60), readyLabel, !localReady, !localReady)) QueueUI(() => Plugin.Continue(false));
     if (Action(new Rect(892, 555, 352, 60), "START NOW (HOST)", false, true, Gold)) QueueUI(() => Plugin.Continue(true));
    } else {
     string clientLabel = localReady ? "WAITING FOR PLAYERS (" + rCount + "/" + total + ")" : "READY FOR ROUND " + (Plugin.Match.Rounds + 1) + " (" + rCount + "/" + total + ")";
     if (Action(new Rect(36, 555, 1208, 60), clientLabel, !localReady, !localReady)) QueueUI(() => Plugin.Continue(false));
    }
    TextAt(new Rect(40, 632, 1190, 52),
     Plugin.SandboxMode
      ? "Press F9 to pick any weapons & perks before spawning (live synced!), then Ready Up or Host clicks START NOW."
      : "Most recent round auto-saves to BepInEx/config/BoplDraft_Save_Latest.txt. Press TAB to inspect builds.",
     subtitle);
   } else {
    if (Action(new Rect(36, 555, 1208, 60), "CONTINUE TO ROUND " + (Plugin.Match.Rounds + 1), true)) QueueUI(() => Activate(0));
    TextAt(new Rect(40, 632, 1190, 52), "Most recent round auto-saves to BepInEx/config/BoplDraft_Save_Latest.txt. Press TAB anytime to inspect builds.", subtitle);
   }
  }

  // ==================== END-OF-MATCH RECAP SCREEN ====================
  void Recap() {
   var builds = Plugin.Match.Builds.Values.OrderByDescending(b => Plugin.Match.Score(b.Team)).ThenByDescending(b => b.Kills).ThenBy(b => b.Id).ToList();
   int winTeam = Plugin.Match.Scores.OrderByDescending(kv => kv.Value).FirstOrDefault().Key;
   int winScore = Plugin.Match.Score(winTeam);
   Color winFill, winBorder;
   GetTeamColors(winTeam, out winFill, out winBorder);
   var winners = builds.Where(b => b.Team == winTeam).ToList();

   // Champion Banner
   Rect banner = new Rect(36, 94, 1208, 92);
   RoundBox(banner, Color.Lerp(winFill, Ink, 0.35f), winBorder, 2.2f);
   float bx = banner.x + 18f;
   for (int i = 0; i < winners.Count; i++) {
    DrawBopl(new Rect(bx + i * 52f, banner.y + 18f, 56f, 56f), winners[i].Id);
   }
   float textX = bx + Math.Max(1, winners.Count) * 52f + 16f;
   string winNames = winners.Count > 0 ? String.Join(" & ", winners.Select(w => DraftNet.PlayerLabel(w.Id)).ToArray()) : ("TEAM " + (winTeam + 1));
   ShadowTextAt(new Rect(textX, banner.y + 10, 620, 38), "MATCH CHAMPIONS  ·  " + winNames, 24, White, TextAnchor.MiddleLeft, true);
   string durStr = FormatDuration(Plugin.Match.TotalMatchSeconds);
   string fastStr = Plugin.Match.FastestRoundSeconds > 0.05f ? (Plugin.Match.FastestRoundSeconds.ToString("0.0") + "s") : "--";
   TextAt(new Rect(textX, banner.y + 50, 680, 26),
    "Final Score: " + winScore + "/" + Plugin.Match.Goal + "   |   " + Plugin.Match.Rounds + " Rounds" +
    (Plugin.Match.Draws > 0 ? (" (" + Plugin.Match.Draws + " draws)") : "") +
    "   |   Match Time: " + durStr + "   |   Fastest Round: " + fastStr,
    Text(14, White, TextAnchor.MiddleLeft, true));

   if (Action(new Rect(banner.xMax - 196, banner.y + 26, 178, 40), inspector ? "CLOSE BUILDS" : "FULL BUILDS / TAB", false, true, Mint)) {
    inspector = !inspector;
   }

   // Auto-computed Match Awards Row
   var awards = ComputeAwards(builds);
   float awY = 198f;
   if (awards.Count > 0) {
    float awGap = 12f;
    float awW = (1208f - awGap * (awards.Count - 1)) / awards.Count;
    for (int i = 0; i < awards.Count; i++) {
     var aw = awards[i];
     Rect ar = new Rect(36 + i * (awW + awGap), awY, awW, 56);
     RoundBox(ar, Alpha(Panel, 0.94f), Alpha(aw.Accent, 0.72f), 1.5f);
     DrawBopl(new Rect(ar.x + 10, ar.y + 11, 34, 34), aw.PlayerId);
     TextAt(new Rect(ar.x + 52, ar.y + 6, ar.width - 60, 18), aw.Title, Text(11, aw.Accent, TextAnchor.MiddleLeft, true));
     TextAt(new Rect(ar.x + 52, ar.y + 24, ar.width - 60, 24), aw.Detail, Text(13, White, TextAnchor.MiddleLeft, true));
    }
   }

   // Player Recap Cards
   float cardY = awards.Count > 0 ? 266f : 204f;
   float cardH = awards.Count > 0 ? 314f : 376f;
   float colGap = 12f;
   float colW = (1208f - colGap * Math.Max(0, builds.Count - 1)) / Math.Max(1, builds.Count);
   for (int i = 0; i < builds.Count; i++) {
    var b = builds[i];
    bool isChamp = b.Team == winTeam;
    Color tFill, tBorder;
    GetTeamColors(b.Team, out tFill, out tBorder);
    Rect cr = new Rect(36 + i * (colW + colGap), cardY, colW, cardH);
    RoundBox(cr, Alpha(Panel, 0.94f), isChamp ? Gold : Alpha(tBorder, 0.75f), isChamp ? 2.2f : 1.6f);

    Rect ch = new Rect(cr.x + 10, cr.y + 10, cr.width - 20, 42);
    Round(ch, Alpha(tFill, 0.30f));
    DrawBopl(new Rect(ch.x + 6, ch.y + 5, 32, 32), b.Id);
    ShadowTextAt(new Rect(ch.x + 44, ch.y, ch.width - 108, ch.height), DraftNet.PlayerLabel(b.Id), 15, White, TextAnchor.MiddleLeft, true);
    ShadowTextAt(new Rect(ch.xMax - 64, ch.y, 56, ch.height), Plugin.Match.Score(b.Team) + " WINS", 13, isChamp ? Gold : tBorder, TextAnchor.MiddleRight, true);

    // Compact Stats Strip
    Rect st = new Rect(cr.x + 10, cr.y + 58, cr.width - 20, 40);
    Round(st, Alpha(Ink, 0.72f));
    float sW = st.width / 4f;
    DrawMiniStat(new Rect(st.x, st.y, sW, st.height), "KILLS", b.Kills.ToString(), Mint);
    DrawMiniStat(new Rect(st.x + sW, st.y, sW, st.height), "DEATHS", b.Deaths.ToString(), Coral);
    DrawMiniStat(new Rect(st.x + sW * 2, st.y, sW, st.height), "PERKS", b.PerksPicked.ToString(), White);
    DrawMiniStat(new Rect(st.x + sW * 3, st.y, sW, st.height), "REROLLS", b.RerollsUsed.ToString(), Gold);

    // Equipped Weapons Row
    float wy = cr.y + 106f;
    if (b.Weapons.Count == 0) {
     TextAt(new Rect(cr.x + 12, wy, cr.width - 24, 28), "No weapons equipped", Text(12, Coral, TextAnchor.MiddleCenter, true));
    } else {
     float ww = (cr.width - 20f - (b.Weapons.Count - 1) * 6f) / b.Weapons.Count;
     for (int w = 0; w < b.Weapons.Count; w++) {
      Rect wr = new Rect(cr.x + 10 + w * (ww + 6f), wy, ww, 30);
      Round(wr, Alpha(CardBg, 0.9f));
      Icon(new Rect(wr.x + 4, wr.y + 3, 24, 24), b.Weapons[w]);
      TextAt(new Rect(wr.x + 31, wr.y, wr.width - 34, 30), b.Weapons[w], Text(11, White, TextAnchor.MiddleLeft, true));
     }
    }

    // Top Perks Preview (highest stacked first, then newest)
    var topPerks = b.Levels.Where(kv => kv.Value > 0)
     .OrderByDescending(kv => kv.Value)
     .ThenBy(kv => { var p = Catalog.Perk(kv.Key); return p != null ? -(int)p.Rarity : 0; })
     .Take(4).ToList();
    float py = cr.y + 144f;
    TextAt(new Rect(cr.x + 12, py, cr.width - 24, 18), "SIGNATURE PERKS (" + b.Levels.Count + " total)", Text(11, Muted, TextAnchor.MiddleLeft, true));
    if (topPerks.Count == 0) {
     TextAt(new Rect(cr.x + 12, py + 24, cr.width - 24, 26), "No perks drafted", Text(13, Muted, TextAnchor.MiddleCenter));
    } else {
     for (int k = 0; k < topPerks.Count; k++) {
      var perk = Catalog.Perk(topPerks[k].Key);
      if (perk == null) continue;
      int lvl = topPerks[k].Value;
      Color rc = RarityColors[(int)perk.Rarity];
      Rect pr = new Rect(cr.x + 10, py + 22 + k * 34f, cr.width - 20, 30);
      Round(pr, Color.Lerp(Ink, rc, 0.14f));
      if (perk.Weapon != null) Icon(new Rect(pr.x + 5, pr.y + 3, 24, 24), perk.Weapon);
      else TextAt(new Rect(pr.x + 3, pr.y, 28, 30), "GEN", Text(10, rc, TextAnchor.MiddleCenter, true));
      TextAt(new Rect(pr.x + 34, pr.y, pr.width - 96, 30), perk.Name, Text(13, rc, TextAnchor.MiddleLeft, true));
      string lvLbl = perk.Rarity == Rarity.Unique ? "UNIQUE" : ("LVL " + lvl);
      Round(new Rect(pr.xMax - 58, pr.y + 5, 52, 20), Alpha(rc, 0.22f));
      TextAt(new Rect(pr.xMax - 58, pr.y + 5, 52, 20), lvLbl, Text(10, rc, TextAnchor.MiddleCenter, true));
     }
    }
   }

   // Bottom Continue Button
   if (Plugin.Online) {
    bool localReady = DraftNet.IsPlayerReady(DraftNet.LocalPlayerId);
    int rCount = DraftNet.ReadyCount(), total = DraftNet.ActivePlayerCount();
    string btnLbl = DraftNet.IsHost
     ? "RETURN TO CHARACTER SELECT"
     : (localReady ? "WAITING FOR HOST (" + rCount + "/" + total + ")" : "READY TO RETURN (" + rCount + "/" + total + ")");
    if (Action(new Rect(36, 596, 1208, 56), btnLbl, !localReady || DraftNet.IsHost, !localReady || DraftNet.IsHost)) {
     QueueUI(() => Plugin.Continue(DraftNet.IsHost));
    }
   } else {
    if (Action(new Rect(36, 596, 1208, 56), "RETURN TO CHARACTER SELECT", true)) QueueUI(() => Activate(0));
   }
   TextAt(new Rect(40, 662, 1200, 26), "Press TAB to inspect complete builds. All progression resets in the next match.", Text(14, Muted, TextAnchor.MiddleCenter));
  }

  void DrawMiniStat(Rect r, string lbl, string val, Color col) {
   TextAt(new Rect(r.x, r.y + 3, r.width, 14), lbl, Text(10, Muted, TextAnchor.MiddleCenter, true));
   TextAt(new Rect(r.x, r.y + 17, r.width, 20), val, Text(15, col, TextAnchor.MiddleCenter, true));
  }

  sealed class MatchAward {
   public string Title, Detail;
   public int PlayerId;
   public Color Accent;
  }

  List<MatchAward> ComputeAwards(List<Build> builds) {
   var list = new List<MatchAward>();
   if (builds == null || builds.Count == 0) return list;

   var topKiller = builds.OrderByDescending(b => b.Kills).FirstOrDefault();
   if (topKiller != null && topKiller.Kills > 0) {
    list.Add(new MatchAward { Title = "DEADLIEST", Detail = DraftNet.PlayerLabel(topKiller.Id) + " (" + topKiller.Kills + " kills)", PlayerId = topKiller.Id, Accent = Coral });
   }

   Build bestStackBuild = null;
   string bestStackPerk = null;
   int bestStackLvl = 0;
   for (int i = 0; i < builds.Count; i++) {
    foreach (var kv in builds[i].Levels) {
     if (kv.Value > bestStackLvl) { bestStackLvl = kv.Value; bestStackBuild = builds[i]; bestStackPerk = kv.Key; }
    }
   }
   if (bestStackBuild != null && bestStackLvl >= 2) {
    var pd = Catalog.Perk(bestStackPerk);
    string pn = pd != null ? pd.Name : bestStackPerk;
    list.Add(new MatchAward { Title = "BIGGEST STACK", Detail = pn + " LVL " + bestStackLvl, PlayerId = bestStackBuild.Id, Accent = RarityColors[1] });
   }

   var survivor = builds.OrderBy(b => b.Deaths).ThenByDescending(b => Plugin.Match.Score(b.Team)).FirstOrDefault();
   if (survivor != null) {
    list.Add(new MatchAward { Title = "SURVIVOR", Detail = DraftNet.PlayerLabel(survivor.Id) + " (" + survivor.Deaths + " deaths)", PlayerId = survivor.Id, Accent = Mint });
   }

   var gambler = builds.OrderByDescending(b => b.RerollsUsed).FirstOrDefault();
   if (gambler != null && gambler.RerollsUsed > 0) {
    list.Add(new MatchAward { Title = "HIGH ROLLER", Detail = DraftNet.PlayerLabel(gambler.Id) + " (" + gambler.RerollsUsed + " rerolls)", PlayerId = gambler.Id, Accent = Gold });
   } else {
    var skipper = builds.OrderByDescending(b => b.SkipsUsed).FirstOrDefault();
    if (skipper != null && skipper.SkipsUsed > 0) {
     list.Add(new MatchAward { Title = "MINIMALIST", Detail = DraftNet.PlayerLabel(skipper.Id) + " (" + skipper.SkipsUsed + " skips)", PlayerId = skipper.Id, Accent = Gold });
    }
   }
   return list;
  }

  static string FormatDuration(float sec) {
   if (sec <= 0.5f) return "--";
   int total = Mathf.RoundToInt(sec);
   int m = total / 60;
   int s = total % 60;
   return m + ":" + s.ToString("00");
  }

  // ==================== TAB BUILDS + SCORES OVERLAY ====================
  void Inspect() {
   Fill(new Rect(0, 0, 1280, 720), Alpha(Color.black, 0.64f));
   Rect outer = new Rect(36, 24, 1208, 672);
   RoundBox(outer, Alpha(Ink, 0.96f), Mint, 2f);

   string headerTitle = Plugin.SandboxMode
    ? (Plugin.Online ? "ONLINE SANDBOX MODE" : "SANDBOX MODE")
    : ((Plugin.Online ? "ONLINE DRAFT" : "BOPL DRAFT") + "  ·  ROUND " + (Plugin.Match.Rounds + 1));
   TextAt(new Rect(56, 36, 360, 30), headerTitle, Text(22, White, TextAnchor.MiddleLeft, true));
   TextAt(new Rect(56, 66, 380, 20), Plugin.SandboxMode ? "PRESS F9 TO EDIT WEAPONS & PERKS  |  TAB TO CLOSE" : ("FIRST TO " + Plugin.Match.Goal + " WINS  |  PERKS SORTED NEWEST FIRST"), Text(12, Muted, TextAnchor.MiddleLeft, true));

   // Host-only Restart Round (with confirmation) + Sandbox quick buttons!
   bool canRestart = Plugin.State == DraftPhase.Fighting && (!Plugin.Online || DraftNet.IsHost);
   float rightEdge = 1226f;

   Round(new Rect(rightEdge - 116f, 44, 116, 34), Alpha(Panel, 0.95f));
   TextAt(new Rect(rightEdge - 116f, 44, 116, 34), "TAB TO CLOSE", Text(11, Muted, TextAnchor.MiddleCenter, true));
   rightEdge -= 126f;

   if (Plugin.SandboxMode) {
    if (Action(new Rect(rightEdge - 158f, 42, 158, 38), "EDIT BUILD  (F9)", true, true, Gold)) {
     OpenSandboxEditor();
    }
    rightEdge -= 168f;
    if (!Plugin.Online || DraftNet.IsHost) {
     bool cdOffShown = Plugin.Online ? DraftNet.StagedSandboxNoCooldowns : Plugin.SandboxNoCooldowns;
     bool cdPending = Plugin.Online && Plugin.State == DraftPhase.Fighting && DraftNet.StagedSandboxNoCooldowns != Plugin.SandboxNoCooldowns;
     string cdLabel = (cdOffShown ? "COOLDOWNS: OFF" : "COOLDOWNS: ON") + (cdPending ? "*" : "");
     if (Action(new Rect(rightEdge - 156f, 42, 156, 38), cdLabel, cdOffShown, true, Mint)) {
      if (Plugin.Online) {
       DraftNet.HostToggleSandboxNoCooldowns(!DraftNet.StagedSandboxNoCooldowns);
      } else {
       Plugin.SandboxNoCooldowns = !Plugin.SandboxNoCooldowns;
       if (Plugin.SandboxNoCooldowns) {
        foreach (var pid in Plugin.Match.Builds.Keys) PerkRuntime.ResetAllCooldownsForPlayer(pid);
       }
      }
     }
     rightEdge -= 166f;
     if (Action(new Rect(rightEdge - 122f, 42, 122, 38), "NEXT ARENA", false, true, Mint)) {
      inspector = false;
      confirmRestartRound = false;
      QueueUI(() => Plugin.RestartCurrentRound(true));
     }
     rightEdge -= 132f;
     if (Plugin.Online && Plugin.State == DraftPhase.Fighting && DraftNet.HasPendingSandboxChanges) {
      int pCount = DraftNet.PendingSandboxBuildCount;
      string applyText = pCount > 0 ? ("APPLY & RESTART (" + pCount + ")") : "APPLY & RESTART";
      if (Action(new Rect(rightEdge - 178f, 42, 178, 38), applyText, true, true, Mint)) {
       inspector = false;
       confirmRestartRound = false;
       QueueUI(() => DraftNet.HostSandboxApplyAndRestart(false));
      }
      rightEdge -= 188f;
     }
    }
   }

   if (canRestart) {
    if (!confirmRestartRound) {
     if (Action(new Rect(rightEdge - 144f, 42, 144, 38), "RESTART ROUND", false, true, Coral)) {
      confirmRestartRound = true;
      confirmLoadSave = false;
     }
     rightEdge -= 154f;
    } else {
     if (Action(new Rect(rightEdge - 84f, 42, 84, 38), "CANCEL", false, true, Muted)) {
      confirmRestartRound = false;
     }
     rightEdge -= 92f;
     if (Action(new Rect(rightEdge - 152f, 42, 152, 38), "CONFIRM RESTART", true, true, Coral)) {
      confirmRestartRound = false;
      inspector = false;
      QueueUI(() => Plugin.RestartCurrentRound(false));
     }
     rightEdge -= 162f;
    }
    if (!Plugin.SandboxMode && cachedHasSave && cachedSaveRound >= 1) {
     if (!confirmLoadSave) {
      if (Action(new Rect(rightEdge - 126f, 42, 126, 38), "LOAD SAVE R" + cachedSaveRound, false, true, Gold)) {
       confirmLoadSave = true;
       confirmRestartRound = false;
      }
      rightEdge -= 136f;
     } else {
      if (Action(new Rect(rightEdge - 80f, 42, 80, 38), "CANCEL", false, true, Muted)) {
       confirmLoadSave = false;
      }
      rightEdge -= 88f;
      if (Action(new Rect(rightEdge - 138f, 42, 138, 38), "CONFIRM LOAD", true, true, Gold)) {
       confirmLoadSave = false;
       inspector = false;
       var data = MatchSaveManager.LoadLatestSave();
       if (data != null) QueueUI(() => DraftNet.HostApplyLoadedSave(data));
      }
      rightEdge -= 148f;
     }
    }
   }

   // Team Scoreboard with colored Bopls on Team Color Backgrounds
   if (!Plugin.SandboxMode) {
    DrawScoreboardStrip(rightEdge, 39f, 44f);
   }

   Fill(new Rect(54, 94, 1172, 1.5f), Alpha(Mint, 0.30f));

   // Side-by-side Player Columns
   var builds = Plugin.Match.Builds.Values.OrderBy(x => x.Team).ThenBy(x => x.Id).ToList();
   if (builds.Count == 0) return;
   float colGap = 14f;
   float colW = (1172f - colGap * (builds.Count - 1)) / builds.Count;
   float colY = 106f;
   float colH = 574f;

   for (int i = 0; i < builds.Count; i++) {
    var b = builds[i];
    Color tFill, tBorder;
    GetTeamColors(b.Team, out tFill, out tBorder);
    Rect col = new Rect(54 + i * (colW + colGap), colY, colW, colH);
    RoundBox(col, Alpha(Panel, 0.93f), Alpha(tBorder, 0.65f), 1.8f);

    // Column Header with Colored Bopl Slime + Team tint
    Rect ch = new Rect(col.x + 8, col.y + 8, col.width - 16, 42);
    Round(ch, Alpha(tFill, 0.28f));
    DrawBopl(new Rect(ch.x + 6, ch.y + 5, 32, 32), b.Id);
    int nameFontSz = builds.Count >= 4 ? 13 : (builds.Count == 3 ? 14 : 16);
    float winsReserve = Plugin.SandboxMode ? 8f : 76f;
    ShadowTextAt(new Rect(ch.x + 44, ch.y, Math.Max(40f, ch.width - 48f - winsReserve), ch.height), DraftNet.PlayerLabel(b.Id), nameFontSz, White, TextAnchor.MiddleLeft, true, false);
    if (!Plugin.SandboxMode) {
     ShadowTextAt(new Rect(ch.xMax - 74, ch.y, 68, ch.height), Plugin.Match.Score(b.Team) + " WINS", builds.Count >= 4 ? 12 : 14, tBorder, TextAnchor.MiddleRight, true, false);
    }

    TextAt(new Rect(col.x + 12, col.y + 54, col.width - 24, 18),
     Plugin.SandboxMode ? ("Weapons: " + b.Weapons.Count + "/" + b.MaxWeaponSlots + "   |   Active Perks: " + b.Levels.Count)
      : ("Rerolls: " + b.Credits + "   |   Weapon Slots: " + b.Weapons.Count + "/" + b.MaxWeaponSlots),
     Text(12, Muted, TextAnchor.MiddleLeft, false, false));

    // Equipped Weapons Strip
    Rect wepBox = new Rect(col.x + 10, col.y + 76, col.width - 20, 44);
    Round(wepBox, Alpha(Ink, 0.72f));
    if (b.Weapons.Count == 0) {
     TextAt(wepBox, "NO WEAPONS EQUIPPED", Text(12, Coral, TextAnchor.MiddleCenter, true, false));
    } else {
     float wItemW = (wepBox.width - 12f) / Math.Max(1, b.Weapons.Count);
     bool compactWep = wItemW < 105f;
     float iconSz = compactWep ? 22f : 28f;
     int wepFont = compactWep ? 10 : 12;
     for (int w = 0; w < b.Weapons.Count; w++) {
      Rect wr = new Rect(wepBox.x + 6 + w * wItemW, wepBox.y + 5, wItemW - 4, 34);
      Round(wr, Alpha(CardBg, 0.90f));
      Icon(new Rect(wr.x + 4, wr.y + (34f - iconSz) * 0.5f, iconSz, iconSz), b.Weapons[w]);
      float tx = wr.x + 6f + iconSz;
      TextAt(new Rect(tx, wr.y, Math.Max(12f, wr.xMax - tx - 3f), 34), b.Weapons[w], Text(wepFont, White, TextAnchor.MiddleLeft, true, false));
     }
    }

    // Perks List (Most Recent on Top, Rarity Colored, With Ability Icons & Dynamic Row Heights so text NEVER clips!)
    var ordered = b.OrderedPerkIds();
    TextAt(new Rect(col.x + 12, col.y + 126, col.width - 24, 18), "PERKS (" + ordered.Count + ")  ·  MOST RECENT ON TOP", Text(11, Muted, TextAnchor.MiddleLeft, true, false));

    Rect scrollViewRect = new Rect(col.x + 8, col.y + 146, col.width - 16, col.height - 154);
    float rowGap = 6f;
    float innerW = scrollViewRect.width - 18f;
    var rowPerks = new List<PerkDef>(ordered.Count);
    var rowDescs = new List<string>(ordered.Count);
    var rowNameHs = new List<float>(ordered.Count);
    var rowDescHs = new List<float>(ordered.Count);
    var rowHeights = new List<float>(ordered.Count);
    float totalH = 4f;
    for (int k = 0; k < ordered.Count; k++) {
     var perk = Catalog.Perk(ordered[k]);
     if (perk == null) continue;
     int lvl = b.Level(ordered[k]);
     bool on = perk.Weapon == null || b.Equipped(perk.Weapon);
     float badgeW = on ? 64f : 74f;
     float nameW = Math.Max(40f, innerW - 68f - badgeW);
     float descW = Math.Max(60f, innerW - 66f);
     string rawDesc = perk.IsNegative ? (perk.Description + "  |  Reward: " + perk.RewardSummary) : perk.FormatActiveSummary(lvl);
     string descText = PerkFormatting.Colorize(rawDesc);
     GUIStyle nameSt = Text(14, White, TextAnchor.UpperLeft, true, true);
     GUIStyle descSt = Text(12, White, TextAnchor.UpperLeft, false, true, true);
     float nameH = Math.Max(20f, nameSt.CalcHeight(new GUIContent(perk.Name), nameW));
     float descH = Math.Max(18f, descSt.CalcHeight(new GUIContent(descText), descW));
     float rh = Math.Max(56f, 7f + nameH + 3f + descH + 8f);
     rowPerks.Add(perk);
     rowDescs.Add(descText);
     rowNameHs.Add(nameH);
     rowDescHs.Add(descH);
     rowHeights.Add(rh);
     totalH += rh + rowGap;
    }

    float contentH = Math.Max(scrollViewRect.height, totalH);
    int scrollIdx = i < inspectScrolls.Length ? i : 0;
    inspectScrolls[scrollIdx] = GUI.BeginScrollView(scrollViewRect, inspectScrolls[scrollIdx], new Rect(0, 0, scrollViewRect.width - 16, contentH));
    if (rowPerks.Count == 0) {
     TextAt(new Rect(8, 16, scrollViewRect.width - 32, 28), "No perks drafted yet.", Text(14, Muted, TextAnchor.MiddleCenter));
    } else {
     float curY = 0f;
     for (int k = 0; k < rowPerks.Count; k++) {
      var perk = rowPerks[k];
      int lvl = b.Level(perk.Id);
      bool on = perk.Weapon == null || b.Equipped(perk.Weapon);
      Color rarCol = RarityColors[(int)perk.Rarity];
      Color effectiveCol = on ? rarCol : Alpha(rarCol, 0.55f);
      float rh = rowHeights[k];

      Rect row = new Rect(0, curY, innerW, rh);
      Round(row, on ? Color.Lerp(CardBg, rarCol, 0.11f) : Alpha(Ink, 0.72f));
      Round(new Rect(row.x + 2, row.y + 6, 4, row.height - 12), effectiveCol);

      // Left icon box (vertically centered in dynamic row!)
      Rect iconBox = new Rect(row.x + 12, row.y + (row.height - 38f) * 0.5f, 38, 38);
      RoundBox(iconBox, Alpha(Ink, 0.88f), Alpha(effectiveCol, 0.65f), 1.4f);
      if (perk.IsNegative && devilEmblemTex != null) {
       GUI.DrawTexture(new Rect(iconBox.x + 3, iconBox.y + 3, 32, 32), devilEmblemTex);
      } else if (perk.Weapon != null) {
       Icon(new Rect(iconBox.x + 3, iconBox.y + 3, 32, 32), perk.Weapon);
      } else {
       TextAt(iconBox, "GEN", Text(12, effectiveCol, TextAnchor.MiddleCenter, true, false));
      }

      // Right-aligned tier pill (or remaining rounds for Devil's Bargains!)
      string tierText = perk.IsNegative
       ? (b.CurseRemainingRounds(perk.Id) + "R LEFT")
       : (perk.Rarity == Rarity.Unique ? "UNIQUE" : (perk.Rarity == Rarity.Rare ? ("T" + lvl + "/3") : ("LVL " + lvl)));
      if (!on) tierText = "DORMANT";
      float badgeW = on ? 64f : 74f;
      Rect badge = new Rect(row.xMax - badgeW - 8, row.y + 7, badgeW, 20);
      Round(badge, Alpha(on ? rarCol : Coral, 0.22f));
      TextAt(badge, tierText, Text(11, on ? rarCol : Coral, TextAnchor.MiddleCenter, true, false));

      float nameH = rowNameHs[k];
      float descH = rowDescHs[k];
      TextAt(new Rect(row.x + 58, row.y + 7, Math.Max(40f, row.width - 68f - badgeW), nameH + 2f), perk.Name, Text(14, effectiveCol, TextAnchor.UpperLeft, true, true));
      TextAt(new Rect(row.x + 58, row.y + 7 + nameH + 3f, Math.Max(60f, row.width - 66f), descH + 4f), rowDescs[k], Text(12, on ? White : Muted, TextAnchor.UpperLeft, false, true, true));
      curY += rh + rowGap;
     }
    }
    GUI.EndScrollView();
   }
  }

  // ==================== SANDBOX BUILD EDITOR (F9) ====================
  void SandboxEditor() {
   EnsureValidSandboxPlayer();
   if (Plugin.Match == null) return;
   Build b = GetOrCreateStagedBuild(sandboxPlayerId);
   if (b == null) return;
   bool isOnline = Plugin.Online;
   bool isHost = !isOnline || DraftNet.IsHost;
   bool isPreRound = Plugin.State == DraftPhase.Ready;

   Fill(new Rect(0, 0, 1280, 720), Alpha(Color.black, 0.68f));
   Rect outer = new Rect(28, 20, 1224, 680);
   RoundBox(outer, Alpha(Ink, 0.97f), Gold, 2f);

   // Header
   TextAt(new Rect(48, 30, 380, 32), isOnline ? "ONLINE SANDBOX EDITOR" : "SANDBOX BUILD EDITOR", Text(23, Gold, TextAnchor.MiddleLeft, true));
   string subHint;
   if (!String.IsNullOrEmpty(sandboxNotice) && Time.realtimeSinceStartup < sandboxNoticeUntil) {
    subHint = sandboxNotice;
   } else if (!isOnline) {
    subHint = "Pick any weapons & perks freely, then click APPLY & RESTART";
   } else if (isHost) {
    subHint = isPreRound ? "Edit any player, then click APPLY BUILD or START ARENA" : "Edits are staged safely — click APPLY & RESTART to sync all peers";
   } else {
    subHint = isPreRound ? "Customize your build, then click APPLY BUILD (live syncs to lobby)" : "Customize your build, then click SEND BUILD TO HOST (applies on restart)";
   }
   TextAt(new Rect(48, 62, 430, 18), subHint, Text(12, (!String.IsNullOrEmpty(sandboxNotice) && Time.realtimeSinceStartup < sandboxNoticeUntil) ? Mint : Muted, TextAnchor.MiddleLeft, !String.IsNullOrEmpty(sandboxNotice) && Time.realtimeSinceStartup < sandboxNoticeUntil));

   // Player selector tabs (Host & Local see all players; Online Clients edit only themselves!)
   var allBuilds = Plugin.Match.Builds.Values.OrderBy(x => x.Id).ToList();
   float px = 440f;
   if (isHost) {
    for (int i = 0; i < allBuilds.Count; i++) {
     var pb = allBuilds[i];
     bool sel = pb.Id == sandboxPlayerId;
     bool hasStaged = isOnline && DraftNet.StagedSandboxBuilds.ContainsKey(pb.Id);
     Color tf, tb;
     GetTeamColors(pb.Team, out tf, out tb);
     Rect pr = new Rect(px + i * 124f, 36, 118, 40);
     RoundBox(pr, sel ? Color.Lerp(tf, Ink, 0.2f) : Alpha(Panel, 0.85f), sel ? Gold : (hasStaged ? Mint : Alpha(tb, 0.55f)), sel ? 2f : 1.2f);
     DrawBopl(new Rect(pr.x + 6, pr.y + 6, 28, 28), pb.Id);
     string pTab = "PLAYER " + pb.Id + (hasStaged ? "*" : "");
     ShadowTextAt(new Rect(pr.x + 38, pr.y, pr.width - 42, pr.height), pTab, 13, White, TextAnchor.MiddleLeft, true);
     if (GUI.Button(pr, GUIContent.none, GUIStyle.none)) { sandboxPlayerId = pb.Id; sandboxPerkScroll = Vector2.zero; }
    }
   } else {
    Color tf, tb;
    GetTeamColors(b.Team, out tf, out tb);
    Rect pr = new Rect(px, 36, 230, 40);
    RoundBox(pr, Color.Lerp(tf, Ink, 0.2f), Gold, 2f);
    DrawBopl(new Rect(pr.x + 8, pr.y + 6, 28, 28), b.Id);
    ShadowTextAt(new Rect(pr.x + 42, pr.y, pr.width - 48, pr.height), DraftNet.PlayerLabel(b.Id), 13, White, TextAnchor.MiddleLeft, true);
   }

   bool cdOffShown = isOnline ? (isHost ? DraftNet.StagedSandboxNoCooldowns : Plugin.SandboxNoCooldowns) : Plugin.SandboxNoCooldowns;
   bool cdPending = isOnline && isHost && !isPreRound && DraftNet.StagedSandboxNoCooldowns != Plugin.SandboxNoCooldowns;
   string cdBtnLabel = (cdOffShown ? "NO COOLDOWNS: ON" : "NO COOLDOWNS: OFF") + (cdPending ? "*" : (!isHost ? " (H)" : ""));
   if (Action(new Rect(940, 38, 168, 36), cdBtnLabel, cdOffShown, isHost, Mint)) {
    if (isOnline) {
     DraftNet.HostToggleSandboxNoCooldowns(!DraftNet.StagedSandboxNoCooldowns);
     if (!isPreRound) { sandboxNotice = "No Cooldowns staged — click APPLY & RESTART!"; sandboxNoticeUntil = Time.realtimeSinceStartup + 3.5f; }
    } else {
     Plugin.SandboxNoCooldowns = !Plugin.SandboxNoCooldowns;
     if (Plugin.SandboxNoCooldowns && Plugin.Match != null) {
      foreach (var pid in Plugin.Match.Builds.Keys) PerkRuntime.ResetAllCooldownsForPlayer(pid);
     }
    }
   }
   if (Action(new Rect(1118, 38, 114, 36), "CLOSE  (F9)", false, true, Muted)) sandboxEditor = false;
   Fill(new Rect(46, 88, 1188, 1.5f), Alpha(Gold, 0.35f));

   // --- LEFT COLUMN: WEAPONS (460px) ---
   Rect leftPane = new Rect(46, 100, 466, 584);
   RoundBox(leftPane, Alpha(Panel, 0.90f), Alpha(Mint, 0.35f), 1.5f);
   TextAt(new Rect(leftPane.x + 14, leftPane.y + 10, 438, 22), "EQUIPPED WEAPONS (" + b.Weapons.Count + " / " + b.MaxWeaponSlots + ")", Text(14, Mint, TextAnchor.MiddleLeft, true));

   for (int s = 0; s < 3; s++) {
    Rect sr = new Rect(leftPane.x + 12 + s * 149f, leftPane.y + 38, 143, 44);
    bool locked = s >= b.MaxWeaponSlots;
    RoundBox(sr, locked ? Alpha(Coral, 0.16f) : Alpha(Ink, 0.85f), locked ? Alpha(Coral, 0.5f) : Alpha(Mint, 0.45f), 1.2f);
    if (s < b.Weapons.Count) {
     Icon(new Rect(sr.x + 5, sr.y + 6, 30, 30), b.Weapons[s]);
     TextAt(new Rect(sr.x + 38, sr.y, sr.width - 64, sr.height), b.Weapons[s], FitSingleLine(b.Weapons[s], Math.Max(20f, sr.width - 66f), 12, 9, White, TextAnchor.MiddleLeft, true));
     if (Action(new Rect(sr.xMax - 24, sr.y + 10, 20, 24), "X", false, true, Coral)) {
      b.Weapons.RemoveAt(s);
      break;
     }
    } else {
     TextAt(sr, locked ? "LOCKED" : "EMPTY", Text(11, locked ? Coral : Muted, TextAnchor.MiddleCenter, true));
    }
   }

   TextAt(new Rect(leftPane.x + 14, leftPane.y + 90, 438, 18), "CLICK ANY WEAPON TO EQUIP / REMOVE (29 WEAPONS)", Text(11, Muted, TextAnchor.MiddleLeft, true));
   int cols = 3;
   float wGap = 6f;
   float wBtnW = (leftPane.width - 24f - (cols - 1) * wGap) / cols;
   float wBtnH = 34f;
   for (int i = 0; i < Plugin.Names.Length; i++) {
    string wName = Plugin.Names[i];
    int col = i % cols;
    int row = i / cols;
    Rect wr = new Rect(leftPane.x + 12 + col * (wBtnW + wGap), leftPane.y + 112 + row * (wBtnH + 4f), wBtnW, wBtnH);
    bool eq = b.Equipped(wName);
    RoundBox(wr, eq ? Color.Lerp(CardBg, Mint, 0.25f) : Alpha(Ink, 0.72f), eq ? Mint : Alpha(Muted, 0.25f), eq ? 1.5f : 1f);
    Icon(new Rect(wr.x + 4, wr.y + 4, 26, 26), wName);
    TextAt(new Rect(wr.x + 33, wr.y, wr.width - 36, wr.height), wName, FitSingleLine(wName, Math.Max(24f, wr.width - 38f), 11, 9, eq ? Mint : White, TextAnchor.MiddleLeft, eq));
    if (GUI.Button(wr, GUIContent.none, GUIStyle.none)) {
     if (eq) {
      b.Weapons.RemoveAll(x => String.Equals(x, wName, StringComparison.OrdinalIgnoreCase));
     } else if (b.MaxWeaponSlots > 0) {
      if (b.Weapons.Count >= b.MaxWeaponSlots) b.Weapons[b.Weapons.Count - 1] = wName;
      else b.Weapons.Add(wName);
     }
    }
   }

   // Left bottom controls
   float by = leftPane.yMax - 54f;
   if (Action(new Rect(leftPane.x + 12, by, 126, 42), "CLEAR PERKS", false, true, Coral)) {
    b.Levels.Clear();
    b.PerkOrder.Clear();
   }
   if (!isOnline) {
    if (Action(new Rect(leftPane.x + 144, by, 126, 42), "NEXT ARENA", false, true, Gold)) {
     sandboxEditor = false;
     QueueUI(() => Plugin.RestartCurrentRound(true));
    }
    if (Action(new Rect(leftPane.x + 276, by, 178, 42), "APPLY & RESTART", true, true, Mint)) {
     sandboxEditor = false;
     QueueUI(() => Plugin.RestartCurrentRound(false));
    }
   } else if (isHost) {
    if (isPreRound) {
     if (Action(new Rect(leftPane.x + 144, by, 146, 42), "APPLY BUILD", false, true, Gold)) {
      PushAllStagedBuildsToHost();
      sandboxNotice = "Build synced to all players!";
      sandboxNoticeUntil = Time.realtimeSinceStartup + 3f;
     }
     if (Action(new Rect(leftPane.x + 296, by, 158, 42), "START ARENA", true, true, Mint)) {
      PushAllStagedBuildsToHost();
      sandboxEditor = false;
      QueueUI(() => Plugin.Continue(true));
     }
    } else {
     if (Action(new Rect(leftPane.x + 144, by, 126, 42), "NEXT ARENA", false, true, Gold)) {
      PushAllStagedBuildsToHost();
      sandboxEditor = false;
      QueueUI(() => DraftNet.HostSandboxApplyAndRestart(true));
     }
     int pendingOthers = DraftNet.PendingSandboxBuildCount;
     string applyBtn = pendingOthers > 0 ? ("APPLY & RESTART (" + pendingOthers + ")") : "APPLY & RESTART";
     if (Action(new Rect(leftPane.x + 276, by, 178, 42), applyBtn, true, true, Mint)) {
      PushAllStagedBuildsToHost();
      sandboxEditor = false;
      QueueUI(() => DraftNet.HostSandboxApplyAndRestart(false));
     }
    }
   } else {
    string sendLabel = isPreRound ? "APPLY BUILD  (LIVE SYNC)" : "SEND BUILD TO HOST";
    if (Action(new Rect(leftPane.x + 144, by, 310, 42), sendLabel, true, true, Mint)) {
     DraftNet.SubmitOnlineSandboxBuild(BuildSnapshot.FromBuild(b));
     sandboxNotice = isPreRound ? "Build applied & synced!" : "Build sent! Applies on Host restart or next round.";
     sandboxNoticeUntil = Time.realtimeSinceStartup + 4f;
     if (isPreRound) sandboxEditor = false;
    }
   }

   // --- RIGHT COLUMN: PERKS (708px) ---
   Rect rightPane = new Rect(524, 100, 710, 584);
   RoundBox(rightPane, Alpha(Panel, 0.90f), Alpha(Gold, 0.35f), 1.5f);

   // Category Filter Chips
   var filters = new List<string> { "EQUIPPED", "GENERAL", "CURSES", "ALL" };
   for (int i = 0; i < b.Weapons.Count; i++) filters.Add(b.Weapons[i]);
   if (!filters.Contains(sandboxFilter)) sandboxFilter = "EQUIPPED";
   float fx = rightPane.x + 12f;
   for (int i = 0; i < filters.Count; i++) {
    string f = filters[i];
    float fw = Math.Max(72f, f.Length * 8.4f + 22f);
    if (fx + fw > rightPane.xMax - 12f) break;
    Color chipCol = f == "CURSES" ? CursePurple : Gold;
    if (Action(new Rect(fx, rightPane.y + 10, fw, 28), f.ToUpperInvariant(), sandboxFilter == f, true, chipCol)) {
     sandboxFilter = f;
     sandboxPerkScroll = Vector2.zero;
    }
    fx += fw + 5f;
   }

   // Filtered Perks List
   var filtered = new List<PerkDef>();
   for (int i = 0; i < Catalog.Perks.Count; i++) {
    var pk = Catalog.Perks[i];
    if (sandboxFilter == "ALL") filtered.Add(pk);
    else if (sandboxFilter == "CURSES") { if (pk.IsNegative) filtered.Add(pk); }
    else if (sandboxFilter == "GENERAL") { if (pk.Weapon == null && !pk.IsNegative) filtered.Add(pk); }
    else if (sandboxFilter == "EQUIPPED") { if ((pk.Weapon == null && !pk.IsNegative) || b.Equipped(pk.Weapon)) filtered.Add(pk); }
    else if (String.Equals(pk.Weapon, sandboxFilter, StringComparison.OrdinalIgnoreCase)) filtered.Add(pk);
   }

   Rect pScrollRect = new Rect(rightPane.x + 10, rightPane.y + 46, rightPane.width - 20, rightPane.height - 56);
   float prH = 60f, prGap = 5f;
   float pContentH = Math.Max(pScrollRect.height, filtered.Count * (prH + prGap) + 6f);
   sandboxPerkScroll = GUI.BeginScrollView(pScrollRect, sandboxPerkScroll, new Rect(0, 0, pScrollRect.width - 18, pContentH));
   float pInnerW = pScrollRect.width - 20f;
   for (int i = 0; i < filtered.Count; i++) {
    var perk = filtered[i];
    int lvl = b.Level(perk.Id);
    int maxT = perk.EffectiveMaxTier();
    Color rc = RarityColors[(int)perk.Rarity];
    Rect rr = new Rect(0, i * (prH + prGap), pInnerW, prH);
    RoundBox(rr, lvl > 0 ? Color.Lerp(CardBg, rc, 0.16f) : Alpha(Ink, 0.72f), lvl > 0 ? rc : Alpha(Muted, 0.22f), lvl > 0 ? 1.5f : 1f);

    Rect ib = new Rect(rr.x + 8, rr.y + 12, 36, 36);
    RoundBox(ib, Alpha(Ink, 0.90f), Alpha(rc, 0.55f), 1.2f);
    if (perk.IsNegative && devilEmblemTex != null) GUI.DrawTexture(new Rect(ib.x + 3, ib.y + 3, 30, 30), devilEmblemTex);
    else if (perk.Weapon != null) Icon(new Rect(ib.x + 3, ib.y + 3, 30, 30), perk.Weapon);
    else TextAt(ib, "GEN", Text(11, rc, TextAnchor.MiddleCenter, true, false));

    string nameLine = perk.Name + "  (" + (perk.IsNegative ? "Devil's Bargain" : perk.Rarity.ToString()) + ")";
    TextAt(new Rect(rr.x + 52, rr.y + 4, rr.width - 205, 20), nameLine, FitSingleLine(nameLine, Math.Max(80f, rr.width - 210f), 13, 10, rc, TextAnchor.MiddleLeft, true));
    string sbRaw = perk.IsNegative ? (perk.Description + " | Reward: " + perk.RewardSummary) : (lvl > 0 ? perk.FormatActiveSummary(lvl) : perk.Description);
    TextAt(new Rect(rr.x + 52, rr.y + 24, rr.width - 205, 32), PerkFormatting.Colorize(sbRaw), Text(11, lvl > 0 ? White : Muted, TextAnchor.UpperLeft, false, true, true));

    // - / LVL / + buttons
    float ctlX = rr.xMax - 142f;
    if (Action(new Rect(ctlX, rr.y + 15, 34, 30), "-", false, lvl > 0, Coral)) {
     if (lvl <= 1) {
      b.Levels.Remove(perk.Id);
      b.CurseRounds.Remove(perk.Id);
      b.PerkOrder.RemoveAll(x => String.Equals(x, perk.Id, StringComparison.OrdinalIgnoreCase));
     } else b.Levels[perk.Id] = lvl - 1;
     b.TrimWeaponSlots();
    }
    string lvText = lvl == 0 ? "0" : (perk.IsNegative ? (b.CurseRemainingRounds(perk.Id) + "R") : (perk.Rarity == Rarity.Unique ? "ON" : (perk.Rarity == Rarity.Rare ? (lvl + "/3") : ("L" + lvl))));
    Round(new Rect(ctlX + 38, rr.y + 15, 56, 30), Alpha(Ink, 0.85f));
    TextAt(new Rect(ctlX + 38, rr.y + 15, 56, 30), lvText, Text(13, lvl > 0 ? (perk.IsNegative ? CursePurple : Mint) : Muted, TextAnchor.MiddleCenter, true, false));
    if (Action(new Rect(ctlX + 98, rr.y + 15, 34, 30), "+", false, lvl < maxT, Mint)) {
     // Auto-clear mutually exclusive partner in sandbox so switching is effortless!
     if (!String.IsNullOrEmpty(perk.ExclusiveGroup)) {
      var toRemove = b.Levels.Keys.Where(k => {
       if (String.Equals(k, perk.Id, StringComparison.OrdinalIgnoreCase)) return false;
       var other = Catalog.Perk(k);
       return other != null && String.Equals(other.ExclusiveGroup, perk.ExclusiveGroup, StringComparison.OrdinalIgnoreCase);
      }).ToList();
      for (int r = 0; r < toRemove.Count; r++) {
       b.Levels.Remove(toRemove[r]);
       b.PerkOrder.RemoveAll(x => String.Equals(x, toRemove[r], StringComparison.OrdinalIgnoreCase));
      }
     }
     b.Levels[perk.Id] = lvl + 1;
     if (perk.IsNegative) b.CurseRounds[perk.Id] = Math.Max(1, DraftConfig.Settings.DevilsBargainDuration);
     b.RecordPerkPicked(perk.Id);
     b.TrimWeaponSlots();
    }
   }
   GUI.EndScrollView();
  }
 }
}
