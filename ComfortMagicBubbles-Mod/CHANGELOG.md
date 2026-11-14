# Changelog

## 1.1.0
- Test suite fix: the simulated bubble of another player (`bubble.spawnReplica`) is now removed together with its network object. Before, it was left behind without an instance, and the game's respawn near the spawn point waited for it forever, so ValheimDiscordRelay's death tests run after this suite in the same session never respawned. New check `bubble.orphanZdos` in `bubble-other-player`. Players are not affected (the mod's own bubble code never did this).

## 1.0.0
- Opacity, colour, distortion-free and reflection for the Staff of Shield, Staff of Frost Orbs and Goblin Shaman shield bubbles, separately for yourself, other players and tames.
- Patterns: Stardust (blue, gold, violet), Clear Sky, Hex, Comb, Cage, Outline only, Invisible - no bubble.
- Auto-fade rules: Crowd, Interior, Camera close, Mounted, Aiming, Building, Night.
- KY hub (F6) "Bubbles" tab with live changes.
- Colour rows: 'Pick colour' opens a preview; Apply saves the colour and turns 'Default color' off so it is used. A small square on each row shows the saved colour.
- Reflection below 100 % on the game's default bubble draws it as clear glass in its colour (the mod's own shader): no light highlights, no washed-out look; the reflection follows the slider, 100 % is the game's own bubble.
