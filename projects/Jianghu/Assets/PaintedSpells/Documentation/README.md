# Painted Spells Free Sample 2 — 4 painted 2D spell effects

Every effect is built from painted artwork (no flat vector shapes), animated frame by frame in code and exported with a
transparent background. 30 fps. What each spell suits and how to place it: `SPELLS.md` (and `GUIDE.txt` in every spell folder).

## What's inside each spell folder
| Folder | Contents | Use it in |
|---|---|---|
| PNG/full | transparent PNG frames at the original size | any engine, After Effects, video editors |
| PNG/half | the same at half size | mobile / pixel-budget projects |
| Spritesheet | one grid sheet (max 4096 px) + JSON (TexturePacker hash format with an `animations` entry) | Phaser 3, PixiJS, Cocos Creator, Defold, Unity, GameMaker, Construct |
| Godot4 | `SpriteFrames` .tres + `AnimatedSprite2D` .tscn | Godot 4.x (tested in 4.7) — drop the folder into your project and instance the scene |
| RPGMakerMV | 192×192 cells, 5 per row, 15 fps | RPG Maker MV `img/animations/` |
| Layers/Back, Layers/Front | the spell split into what goes behind your character and what goes over it — PNG full + half and a spritesheet each; `info.json → target_feet` says where that character stands (every spell) | any engine: draw Back, your character, then Front |
| Video | `_alpha.webm` (VP9 with alpha), `_alpha.mov` (ProRes 4444 with alpha, in the separate video zip), `_preview.mp4/.gif` | video editing, web, store previews |
| _Unity/PaintedSpells_FreeSample2.unitypackage | (pack root) every spell as a ready prefab: sliced sprites, AnimationClip, Animator, `PaintedSpell` component, demo scene | Unity 6 (built and tested in 6000.3) |
| Hit | attack spells: the impact on its own (320×320 around the hit point, from one frame before contact), PNG + sheet | lay it over the enemy when your own projectile or swing connects |
| info.json | frame count, fps, canvas size, anchor point, loop flag; status loops: `parts` (Apply / Loop / End) and `mount`; `hits` = every contact frame and its point on the canvas | timing damage numbers, hit-stop and screen shake to the effect |

**Anchor** (in info.json): `center` — play it where the spell lands; `bottom` — the bottom centre of the canvas is the ground point;
`left` — the left middle is the caster's hand (beams, breaths, lances).

## Quick start
- **Phaser 3**: `this.load.atlas(key, 'X_sheet.png', 'X_sheet.json')`, then create an animation from the frame names listed under
  `animations` in the JSON. See `_Showcase/phaser_demo.html` (serve the pack folder over http to run it).
- **Unity**: import `_Unity/PaintedSpells_FreeSample2.unitypackage`, open `PaintedSpells/Demo/PaintedSpellsDemo.unity` and press Play.
  Drag any prefab from `PaintedSpells/Spells/` into your scene, or call `PaintedSpell.Cast(prefab, position)`; one-shot spells
  remove themselves when they finish. 1 unit = 100 px of the original canvas; the pivot follows the anchor below.
- **GameMaker / Construct**: import the sheet as a strip using the columns / rows in info.json.
- **RPG Maker MV**: copy `RPGMakerMV/X.png` to `img/animations/`, create an animation and place the cells in order.

**Hit timing**: every attack spell lists its contact frames in `info.json` → `hits` (frame index + x, y on the canvas). Trigger your damage
number, hit-stop or camera shake on that frame and the effect will land with it.

Effects look best with additive or screen blending on dark scenes; the alpha channel also works over bright backgrounds.

## Adjusting the effects

- **Size**: 0.5–1.25× looks clean from the spritesheets. For bigger use the `PNG/full` frames — the sheets are shrunk to fit 4096 px.
  Unity: `PaintedSpell.Cast(prefab, pos, scale)` or the transform scale. Godot: the scene's `scale` (already set to the original size).
- **Speed**: 1 = 30 fps. 0.8× reads heavier, 1.2–1.3× snappier for normal attacks. Unity: `PaintedSpell.speed`; Godot: `speed_scale`;
  Phaser: `frameRate`. Hit times scale with it: time = frame ÷ 30 ÷ speed.
- **Direction**: flip X to cast the other way. `left`-anchored spells (beams, lances, breaths) start at the hand and point right;
  rotate the object to aim them (±30° stays natural).
- **Colour (live, no re-export)**: the bright cores sit near white, so a hue shift keeps the glow.
  Unity: every prefab's `PaintedSpell` component has a **Look** section — Hue Shift (−180…180°), Saturation, Brightness, Tint +
  Tint Amount, Additive, Flip X. It updates in the editor as you drag; from code set the fields and call `ApplyLook()`, or
  `PaintedSpell.Cast(prefab, pos, scale, hueShift)`. Examples: a fire spell at 180 turns icy blue, at 90 poison green, at −60 violet;
  Tint gold at 0.85 for a holy version. The shader (`PaintedSpells/Recolor`) works in Built-in and URP and can go on any sprite.
  Godot: each scene's sprite carries `painted_spell_recolor.gdshader` — set `hue_shift`, `saturation`, `brightness`, `tint`,
  `tint_amount` in the inspector or with `material.set_shader_parameter("hue_shift", 180.0)` (make the material unique per instance if
  several copies need different colours). Other engines: run a Hue/Saturation pass on the PNG sheets.
- **Blending**: Additive or Screen on dark scenes; Normal alpha over bright backgrounds (the alpha channel is clean).
  Unity: tick Additive in the Look section.
- **Back and Front layers** (every spell): draw `Layers/Back`, then your character, then
  `Layers/Front` at the same position — the spell bursts out behind the enemy, wraps round it (vines, dragon coils, tornadoes) and hits it
  from both sides. Buffs work the same way on the caster. `info.json → target_feet` is where that character's feet go. The main folders
  hold both layers already combined, for when there is nothing to put between them.
- **Holding**: to keep a shield, bind, wall or field up for longer, loop a range of frames from the middle of the animation and play the
  rest when it ends.
- **Hits**: `info.json → hits` lists every contact frame and point. Put damage numbers, hit-stop (2–3 frames) and camera shake there.
  The `Hit` folder has the impact alone for your own projectiles and melee swings.
- **Sound**: put the impact sound on the hit frame, not on frame 0 — most spells have a build-up first.
- **Status loops** (Burning, Frozen, Poisoned, Stunned, Enraged, Regenerating, Cursed, Hasted): each comes in three parts — `Apply` (once), `Loop` (repeat it seamlessly for as long as the status lasts) and `End` (when it wears off). The PNG files are named `Name_Apply_000…`, `Name_Loop_000…`, `Name_End_000…`; the spritesheet JSON has one animation per part; `info.json → parts` gives each part's first frame and length. The preview video shows Apply, three loops and End.
- **Summons that lift the target** (Storm Eagle, Breaching Whale, Mammoth Charge, Moonpull Tide): an effect cannot move your character — move your sprite up and down with the creature, timed to the hit frames.

## Spell list
| # | Spell | From | Type |
|---|---|---|---|
| 1 | Dharma Avatar | Vol.2 Treasures & Arts | impact |
| 2 | Truth Mirror | Vol.2 Treasures & Arts | beam |
| 3 | Silver Wolf Run | Vol.3 Beasts, Skies, Light & Shadow | summon |
| 4 | Burning | Vol.3 (status loop: Apply / Loop / End) | status |
