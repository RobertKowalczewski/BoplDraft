# Bopl Draft 0.3.0 — Online multiplayer & progression

Local and private online multiplayer mod for Bopl Battle 2.5.1. Source distribution: the Windows installer builds the DLL against the installed game. Private friend lobbies automatically synchronize draft state, weapons, perks, scores, and level seeds over Steam Networking Sockets. If any player in an online lobby does not have Bopl Draft installed (or the host disables Draft Mode), the match falls back cleanly to vanilla.

## Install

1. Close Bopl Battle. Keep a copy of the working v0.1.5 ZIP or its DLL for rollback.
2. Disable other gameplay mods for a clean test. Extract this ZIP into a new folder.
3. Run `Install.bat`, paste the game folder from Steam > Properties > Installed Files > Browse.
4. The installer checks the exact game assembly hash, builds and runs the independent C# core tests, then compiles the plugin. It replaces the existing plugin only if every step succeeds.
5. Do not repeat StartupRepair if v0.1.5 already worked. Launch local co-op and ready up with any vanilla abilities. Draft replaces those selections before the first spawn.
6. F8 or the DRAFT button opens settings. Draft is enabled by default. Change the winning score (10–30) outside a match.

Rollback: close the game and run the previous v0.1.5 installer again. To return to vanilla, use `Uninstall.bat`. Startup config backups can be restored separately via `RestoreStartup.bat`.

## Rules

- Initial draft: 3 distinct vanilla weapon options, at least one independently offensive starter, choose one. One starting reroll.
- Later drafts: losing players choose 1 of 4 distinct cards. Maximum two weapons when fewer than three equipped; maximum one at three equipped. The normal distribution with fewer than three weapons is one weapon (75%) or two (25%); at three weapons it is zero (35%) or one (65%). Remaining choices are eligible perks. If every eligible perk is exhausted, show fewer cards rather than exceed the weapon cap. Rerolls obey the same limits.
- Only one, two or three active weapons. No extra arsenal cards, reserve weapons or fourth slot. Choose a slot to replace when selecting a weapon with all three slots filled. Never offer an already-equipped weapon.
- All players get one reroll credit every two completed rounds, including draws. Credits accumulate. Draws award no points or cards. Match wins require 10 points by default, configurable 10–30.
- 70 permanent perks (11 general + 59 weapon-specific; every vanilla ability has at least two). Two levels each. Level II is the total, not a second multiplicative bonus. Only Epic and Legendary perks have explicit tradeoffs. If there is an eligible unfinished owned perk, a later draft guarantees an upgrade, even after rerolling.
- Only general and currently equipped weapon-specific perks are eligible. Perks remain permanently owned; replacing a weapon makes its specializations dormant, and equipping it again restores them.
- Rarity weights for eligible perk groups: Common 35, Rare 30, Epic 23, Legendary 12. Category weights are renormalized among groups that still have eligible cards. Guaranteed upgrade draws, limited eligible perks and exhausted categories mean the actual proportion of offers differs from these weights.
- Stat effects add to native values, with aggregate multipliers limited to 50–200%; a displayed perk percentage is its individual contribution, so combined perks can offset each other or be capped. Native one-use locks, lethal hitboxes and damage are preserved. No new weapons, no generic damage buffs.

## UI

New four-card layout with a textured dark gradient backdrop, rounded panels, native ability icons, player-color and rarity accents, level pips, readable benefit/tradeoff panels, current-to-next upgrade values and a loadout strip. A weapon replacement screen, build inspector and round summary are included. Mouse, arrows/Enter, number keys 1–4, controller D-pad/A, R or Y to reroll, Tab for builds, F8 for settings. Local draft controls are shared sequentially (any connected controller can navigate the current player's selection). UI is coded but not visually checked in a running Unity game.

## Perk catalog / mechanics

See `PerkCatalog.csv` for all 70 cards and exact proposed numbers at both levels; `AbilityRoster.csv` records the serialized native names and offensive flags. Some effects change a native physics parameter (e.g. maximum platform area, quick throw force or ray spread), not a direct damage/range multiplier. Pinball modifies player-contact rebound, not terrain bounce. Black Hole perks change influence radius and gravity strength, not duration or cast count. Invisibility changes the native timer and dedicated cooldown; Engine changes the burn clock; Revival changes revival travel or post-revival movement. These specialized effects are candidates until playtested.

The native round transition, death-selector guards, and replay guard remain. Online matches synchronize via host-authoritative binary snapshots over Steam Networking Sockets (`BDRF` framed packets that avoid all vanilla packet sizes), pausing native lockstep cleanly during drafts and re-syncing on every round launch. Public matchmaking remains disabled by Bopl Battle's native mod guard.

## Verification

- `StaticAudit.txt`: metadata and IL-read audit against the supplied Assembly-CSharp.dll; method names checked for unique matches, field types and native reads checked. A field being read by game code is not proof of correct timing or balance in every gameplay case.
- `ModelCheck.txt`: independent Python model result (not execution of the C# source). `tests/model_check.py` can be rerun using Python 3.
- `tests/CoreTests.cs`: revised actual C# core suite; runs on the Windows computer before the DLL is installed. Covers the new offer counts and caps, upgrade guarantee, eligibility, replacement and reactivation, level cap, rerolls, rarity sanity and simulated drafts. This updated C# suite has not been run by the author.
- `build/BuildReport.txt`: created by installer; includes actual test result, compiler output and DLL checksum when successful.
- No compiler or Unity runtime available to the author; source inspection and model testing are not a compiled build or gameplay validation. The new UI, all new effects, and interactions such as clones, duplicated objects, revival, magnet capture, time stop and size scaling still need runtime regression testing.

## Recommended regression checks

1. Fresh match: initial 3 weapons; each player picks one. Both direct hits and water deaths end rounds, and a draw continues normally.
2. After loss: exactly four choices in ordinary builds; at most two weapons, at most one with 3 equipped. Reroll credits accrue after every two rounds. No reserve slots or capacity cards.
3. Take a general perk and upgrade it to II, confirm the effect is visible. Verify no level III.
4. Take a weapon-specific perk, replace that weapon, confirm the inspector marks it dormant, then reacquire it and confirm reactivation.
5. Exercise the new object and timer effects (Grenade, Mine, Missile, Smoke, Gust, Black Hole, Engine, Teleport, Invisibility, Time Stop, Revival); check unmodified opponents and native interactions.
6. Test four players, controllers, UI at your screen resolution, match completion at 10 wins, and disabling Draft Mode.

If a problem occurs, share `build/BuildReport.txt` for compile problems, or `BepInEx/BoplDraft-Diagnostics.log` and `BepInEx/LogOutput.log` for gameplay issues. The independent log includes `Perk applied` and `Perk target missing` messages for many instance-specific effects. Please include the weapon/perk and its level, and the round or match situation. To avoid a corrupted round, restart the match after a simulation exception.
