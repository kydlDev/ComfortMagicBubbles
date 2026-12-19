# ComfortMagicBubbles

Makes the magic bubbles of Valheim readable and pretty: change the **opacity, colour, pattern and distortion** of the Staff of Protection, Northern Vengeance and Goblin Shaman shield bubbles, separately for **yourself, other players and tames**. Client-side: it only changes what *you* see.

## Features
- **Opacity 0-100 %** per weapon (Staff of Protection, Northern Vengeance, Goblin Shaman shield). The bubble's light and the Goblin smoke follow it.
- **Colour** per weapon and per wearer (you, other players, tames): the game's colour or your own RGB colour. The Goblin Shaman shield is cast by creatures only, so it has one colour row.
- **Live 3D preview**: each staff tab shows a small 3D bubble that redraws while you change colour, opacity, pattern and the other settings.
- **Distortion-free** switch: removes the see-through warping so you can look through the bubble without a blur.
- **Reflection** switch: on = the game's own shine. Off = the bubble is drawn as clear glass in its colour, without light highlights.
- **Patterns**: the game's own appearance, three Stardust variants (blue, gold, violet), Clear Sky, Hex, Comb, Cage, **Outline only** (just the rim, nothing on the surface) and **Invisible - no bubble** (removes everything). Strength, speed and density can be tuned. All patterns work with colour, opacity, reflection and auto-fade.
- **Auto-fade**: bubbles dim by themselves (blended over half a second) when
  - **Crowd**: 3 or more bubbled characters (players or tames, you included when you wear one) are within 20 m,
  - **Interior**: you are inside a dungeon or cave, or sheltered under a roof (the game's Shelter status),
  - **Camera close**: the camera is closer to a bubble than the start distance, or inside it (the full fade at once, not step by step),
  - **Mounted**: you ride a mount,
  - **Aiming**: you draw a bow or channel a staff,
  - **Building**: the hammer is out,
  - **Night**: it is night.
  Every rule has its own switch and a "fade to" percentage (default 30 %).

Shield generators and Forsaken power shields are not touched.

## How to use
- Requires **KydlCore 1.3.0 or newer** (installed automatically by the mod manager).
- Open the KY hub with **F6** and choose the tab of your staff (**Staff of Protection**, **Northern Vengeance** or **Goblin Shaman shield**): its appearance and pattern are there, and its **Colour** panel is at the end of the tab. The colour editor opens only when you click **Pick colour**. A 3D preview of the bubble in each tab shows your changes as you make them. The auto-fade rules are in the **Auto-fade** tab. Changes apply live.

## Configuration
Every setting is in the F6 tabs above; the same values live in `BepInEx/config/com.kydldev.ComfortMagicBubbles.cfg` (or the in-game config manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | Enable Mod, Enable Auto-Fade | true | Enable Mod switches the whole mod on / off while playing; Enable Auto-Fade switches the auto-fade rules |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |
| `<Weapon> - Appearance` | Opacity | 100 | Bubble opacity in percent (one section per weapon) |
| `<Weapon> - Appearance` | Distortion-free | false | Removes the distortion of the game's bubble |
| `<Weapon> - Appearance` | Reflection | true | The game's own shine; off = clear glass without highlights |
| `<Weapon> - Appearance` | Pattern, Pattern strength / speed / density | Game's default | Surface pattern and its strength, speed and size |
| `<Weapon> - ...` colour rows | Default color, Hex, Red, Green, Blue | game colour | Colour for you, other players and tames (Goblin Shaman shield: one row, `Other creatures`) |
| Auto-fade | Blend seconds (applies to every rule; shown first in the F1 menu), `<Rule> - Enabled`, `<Rule> - Fade to` | on, 30 % | The auto-fade rules above (Crowd also has Characters and Radius, Camera close has Start distance) |

Edits to the file are picked up while the game runs.
## Multiplayer
Client-side only: nobody else needs the mod, and other players see the game's normal bubbles. Other players' and tames' bubbles are recoloured on your screen only.

## Credits

The hologram-style bubble patterns are based on the [Shield Shader FREE](https://assetstore.unity.com/packages/vfx/shaders/shield-shader-free-349218) pack by SR Studios Kerala (Unity Asset Store, Extension Asset licence). The pack's source is not part of this repository; the mod ships only the compiled result.

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev

