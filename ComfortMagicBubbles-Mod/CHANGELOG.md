# Changelog

## 1.0.3

### Changed
- The code that starts the mod, adds its F6 page and reads the settings of older versions comes from KydlCore 1.3.0 instead of an own copy. Nothing changes while you play.
- Needs KydlCore 1.3.0 or newer.
- Every text of the F6 page is now in the language files (config text), checked by a lab test.
- The 3D preview windows log the exact exception when the scene cannot be made.
- Inside: the code was reworked to the current code-quality rules (smaller methods, no suppressed warnings); nothing you see in game changes.

### Testing
- Unit tests: 239 passed.
- Integration tests: 71 passed.
- Coverage of the testable code: 98.1%. Mutation testing (Stryker): 98.3% of the mutants are caught by the tests.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 43 tests per run, run 3 times in a row on the release build.

## 1.0.2

### New
- A live 3D preview of the bubble in each staff tab of the F6 hub; it redraws while you change colour, opacity, pattern and the other appearance settings.

### Changed
- Needs KydlCore 1.2.0 or newer (the version check on joining a server comes from KydlCore, as before: only when both sides have the mod the versions must match).
- The clear glass (a staff's bubble with `Reflection` off) now watches itself: every second or two it compares how white it looks with the game's own bubble in the same scene and lowers its glow in steps when it gets whiter (0.025: one small step, 0.03: a harder step, until it is back under 0.02), so it no longer turns milky in bright scenes.
- Debug log (`[DebugLog] Enable`): much more detailed. Every step says what it did and with which values, every early stop says why, and frequent lines are throttled so the log stays readable.

### Docs
- The FAQ has 11 questions.

### Testing
- Unit tests: 233 passed.
- Integration tests: 61 passed.
- Property-based tests (FsCheck, included in the unit tests above): 3 property checks with generated inputs.
- Coverage of the testable code: 98.3%. Mutation testing (Stryker): 99.6% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 4.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 41 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 1 (screenshots of icons and views, looked at in the test run).

## 1.0.1

- Changed: the menus of this mod take their text sizes, text colours and font from KydlCore. Needs KydlCore 1.1.1 or newer.
- Changed: all the **Enable** switches are now together in `[General]` and have new names: `Enable Mod` (was `EnableAll`) and `Enable Auto-Fade` (was `Enable` in `[Auto-fade]`). The values you had set are taken over; the old entries are removed from your config file.
- Changed: `Enable Mod` is now the first setting of `[General]`, in the F1 menu and in the F6 hub (your value is taken over).
- Fixed: your bubble settings (colours, opacity, patterns, auto-fade) were reset to their defaults at every game start. They are kept now.
- Fixed: the **Interior** auto-fade rule now also works in your own buildings: it fires when you are sheltered under a roof, not only in dungeons and caves.
- Changed: the **Night** auto-fade rule dims the whole bubble like every other rule (before: only its light, which was hard to see).
- Changed: the **Camera close** auto-fade rule applies its full fade as soon as the camera is within the start distance (before: step by step, reaching the set value only at the bubble itself).
- Changed: the **Goblin Shaman shield** has one colour row (`Other creatures`); `Yourself`, `Other players` and `Tamed animals` are gone, because only creatures cast that shield. Their entries are removed from your config file.
- Changed: the staves carry their English in-game names: **Staff of Protection** (was "Staff of Shield") and **Northern Vengeance** (was "Staff of Frost Orbs"), in the config and in the F6 menu. Your saved values are moved to the new section names.
- Changed: the main settings of a bubble are its **Appearance** (the config sections were called "Look"). Your saved values are moved.
- Changed: **Reflection** is a switch: on = the game's own shine, off = clear glass without highlights (it was 0-100, where 0 to 99 all looked the same). A saved 100 becomes on, anything lower becomes off.
- Changed: in every colour row `Default color` comes first and `Hex` second, in the F1 config menu and in the F6 Settings tab; the Appearance section of a bubble is directly followed by its colour rows.
- Changed: `Blend seconds` is the first entry of the Auto-fade section in the F1 config menu, as it applies to every rule below it.
- Changed: the F6 menu has no `Bubbles` tab any more. The **Colour** panel of each staff is now at the end of that staff's own tab (`Staff of Protection`, `Northern Vengeance`, `Goblin Shaman shield`), and the colour editor opens only when you click `Pick colour`. Appearance, pattern and the auto-fade rules are plain settings in their own tabs, like every other setting. `General` is the first tab and `DebugLog` the last. All your settings are kept.
- New: every colour row in the config (F1 menu and cfg file) has a `Hex` entry (`#RRGGBB`). Type a colour there or move Red / Green / Blue: the other side follows at once. A wrong text is put back to the current colour.

### Testing
- Unit tests: 214 passed. Integration tests: 53 passed.
- Property-based tests (FsCheck, included in the unit tests above): 4 property checks with generated inputs.
- Coverage of the testable code: 98.1%. Mutation testing (Stryker): 100% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 4.
- Static analysis (SonarQube): no Medium or High issues.
- In game with DrakesTestLab: the full suite of 40 tests per run, run 3 times in a row on the release build, all green (the release requirement).

## 1.0.0
- Opacity, colour, distortion-free and reflection for the Staff of Shield, Staff of Frost Orbs and Goblin Shaman shield bubbles, separately for yourself, other players and tames.
- Patterns: Stardust (blue, gold, violet), Clear Sky, Hex, Comb, Cage, Outline only, Invisible - no bubble.
- Auto-fade rules: Crowd, Interior, Camera close, Mounted, Aiming, Building, Night.
- KY hub (F6) "Bubbles" tab with live changes.
- Colour rows: 'Pick colour' opens a preview; Apply saves the colour and turns 'Default color' off so it is used. A small square on each row shows the saved colour.
- Reflection below 100 % on the game's default bubble draws it as clear glass in its colour (the mod's own shader): no light highlights, no washed-out look; the reflection follows the slider, 100 % is the game's own bubble.
