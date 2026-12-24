What does each setting do?

Press **F6** to change them in the game. The names below are the ones in the config file.

**Auto-fade**

| Setting | Default | What it does |
|---|---|---|
| Blend seconds | 0.5 | How long a full fade takes, in seconds (0 = at once). Fading in and out both blend at this speed. Applies to every rule below. |
| Crowd - Enabled | true | Crowd rule: when several players or tamed animals near you wear a bubble at the same time, their bubbles (and yours) dim. |
| Crowd - Fade to | 30 | Crowd rule: how far the bubbles dim, in percent of their normal appearance (100 = not at all, 0 = invisible). |
| Crowd - Characters | 3 | Crowd rule: how many characters with a bubble make a crowd. Players and tamed animals count, you included while you wear a bubble (2 to 20). |
| Crowd - Radius | 20 | Crowd rule: characters with a bubble are counted within this distance of you, in metres (5 to 60). |
| Interior - Enabled | true | Interior rule: every bubble dims while you are inside a dungeon, cave or any other interior, or sheltered under a roof (the game's Shelter status). |
| Interior - Fade to | 30 | Interior rule: how far the bubbles dim, in percent of their normal appearance (100 = not at all, 0 = invisible). |
| Camera close - Enabled | true | Camera rule: a bubble dims as soon as the camera is closer to its shell than the start distance, or inside it. |
| Camera close - Fade to | 30 | Camera rule: how far a bubble dims while the camera is that close, in percent of its normal appearance (100 = not at all, 0 = invisible). |
| Camera close - Start distance | 3 | Camera rule: the bubble dims while the camera is within this distance outside its shell, in metres (0 = only at the shell or inside it). |
| Mounted - Enabled | true | Mounted rule: while you ride, your bubble and your mount's bubble dim. |
| Mounted - Fade to | 30 | Mounted rule: how far the bubbles dim, in percent of their normal appearance (100 = not at all, 0 = invisible). |
| Aiming - Enabled | true | Aiming rule: your own bubble dims while you draw a bow (a charging staff cannot be told apart from the game's data). |
| Aiming - Fade to | 30 | Aiming rule: how far your bubble dims, in percent of its normal appearance (100 = not at all, 0 = invisible). |
| Building - Enabled | true | Building rule: your own bubble dims while you have the hammer out (build mode). |
| Building - Fade to | 30 | Building rule: how far your bubble dims, in percent of its normal appearance (100 = not at all, 0 = invisible). |
| Night - Enabled | true | Night rule: at night every bubble dims. |
| Night - Fade to | 30 | Night rule: how far the bubbles dim, in percent of their normal appearance (100 = not at all, 0 = invisible). |

**DebugLog**

| Setting | Default | What it does |
|---|---|---|
| Enable | false | Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off while playing normally. |

**General**

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | Switches the whole mod on / off while playing. Off: no effects from this mod; things already built stay in the world. |
| Enable Auto-Fade | true | Auto-fade: bubbles dim by themselves in situations where they block the view (the rules below). OFF: no rule dims anything; the Opacity settings still apply. |

**(each staff) - Appearance**

| Setting | Default | What it does |
|---|---|---|
| Opacity | 100 | How opaque the staff's bubble is, in percent of the game's own opacity. 100 = unchanged, 0 = invisible. Applies to every wearer (you, other players, tamed animals) and to every colour. |
| Distortion-free | false | ON: the staff's bubble no longer bends the view behind it (no refraction). OFF: the game's own appearance. Applies to every wearer and every colour. |
| Reflection | true | ON: the staff's bubble keeps the game's own shine (the reflection of the surroundings and the light highlights). OFF: it is drawn as clear glass without highlights, and a pattern loses its sky reflection. Applies to every wearer and every colour. |
| Pattern | GameDefault | The pattern drawn on the staff's bubble. GameDefault keeps the game's own bubble. The pattern uses your colour rows, opacity, reflection and distortion-free setting. Applies to every wearer. |
| Pattern strength | 100 | How bright the pattern is, in percent of its authored brightness. 100 = as authored, 0 = no pattern (rim only). |
| Pattern speed | 100 | How fast the pattern moves, in percent of its authored speed. 100 = as authored, 0 = standing still. |
| Pattern density | 100 | How large the pattern motifs are, in percent of the authored size. Higher = larger and fewer, lower = smaller and more (25 to 400). |

**(each staff) - Yourself, Other players, Tamed animals**

| Setting | Default | What it does |
|---|---|---|
| Default color | true | ON: Other players (staff's bubble) keeps the game's own bubble colour and the Hex / Red / Green / Blue below are ignored. OFF: the bubble uses the colour below. Default: ON. |
| Hex | #FFFFFF | The bubble colour for Other players (staff's bubble) as #RRGGBB. Type a colour here or change Red / Green / Blue: the other side follows at once. Used only while 'Default color' is OFF. |
| Red | 255 | Red part (0-255) of the bubble colour for Other players (staff's bubble). Used only while 'Default color' is OFF. |
| Green | 255 | Green part (0-255) of the bubble colour for Other players (staff's bubble). Used only while 'Default color' is OFF. |
| Blue | 255 | Blue part (0-255) of the bubble colour for Other players (staff's bubble). Used only while 'Default color' is OFF. |
