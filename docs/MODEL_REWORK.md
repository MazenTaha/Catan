# 3D model rework checklist

Started 2026-12-02. The owner wants every 3D model in the game reworked from the concept-art
pack in `E:\Catan_art_obj` (24 sheets). Each sheet is cut into one picture per object in
`E:\Catan_art_obj\cuts\sheetNN\NN.png`; `cuts\sheetNN\_overview.jpg` shows the numbers.
A cut written `03/00` means `cuts\sheet03\00.png`.

## Steps (one column each)

| Step | Done when |
|---|---|
| **Cut** | The concept picture shows just this object on a plain background. `fix` = the cutter split or merged it wrongly; `none` = the pack has no picture of it. |
| **3D** | An image-to-3D model (TRELLIS.2 or the local fallback) exists in `E:\Catan_art_obj\models\`. |
| **Clean** | In Blender: metre scale, pivot on the ground, front facing +Z (Unity forward), sensible triangle count, textures packed, owner-colour parts kept separate where the old model had them. |
| **Unity** | Imported into `apps/unity` and replacing the old model in the game (table and/or coast). |
| **OK** | The owner has looked at it in a real Unity screenshot and accepted it. |

✓ = done · ☐ = to do · – = not needed

**Generator:** TripoSR on this PC (owner's choice, 2026-12-02), via
`E:\GameDevTools\triposr\make_models.py <out_dir> <cut.png> ...` into
`E:\Catan_art_obj\models\local\` (about 1 minute a model). It stands models up and turns them to face
+Z, and matches the texture colours to the picture. TRELLIS.2 (24 GB) stays the higher-quality
option on a rented GPU or with the owner's Hugging Face token.
✓ in the 3D column = a generated model exists. Previews:
`models\local\preview\review1.jpg` – `review7.jpg` (cut-out, front, ¾, side).

**Things to watch**
- Knight, horse and sheep are rigged and animated. A generated mesh comes without a skeleton,
  so these also need re-rigging and their animations re-targeted before **Unity**.
- Grass, flowers and wheat are drawn thousands of times with wind. They need very low triangle
  counts (hundreds, not tens of thousands); keep the Blender versions if the generated
  ones cannot get that light.
- Buildings you can walk into (cottage, hall, mill) have rooms, doors and collision built from
  `buildings.json`. The generated shell must match that plan or the plan must be updated.
- Owner colour (ridge cap, shutters, banners, plume, shield) has to stay a separate material.
- The knight stays without a cape.

## Characters and animals

| # | Model | Cut | Now in | Cut | 3D | Clean | Unity | OK |
|---|---|---|---|---|---|---|---|---|
| 1 | Knight (body) | 00/00 front (00/01 side, 00/02 back, 00/03 ¾) | knight.glb, Knight.fbx | ✓ | ✓ | ✓ | ✓ | ☐ |
| 2 | Helm: Great helm | 19/00 | knight.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 3 | Helm: Armet | 19/01 | knight.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 4 | Helm: Bascinet | 19/02 | knight.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 5 | Helm: Crowned | 19/03 | knight.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 6 | Horse (with tack) | 17/00 bay (coats 17/01 grey, 17/02 chestnut; tack 17/04, 17/07) | horse.glb, Horse.fbx | ✓ | ✓ | ✓ | ✓ | ☐ |
| 7 | Sheep (+ far LOD) | 17/05 grazing, 17/06 standing | village.glb, CoastSheep.fbx | ✓ | ✓ | ✓ | ✓ | ☐ |
| 8 | Robber figure | 19/04 front (19/05 side, 19/06 back) | village.glb | ✓ | ✓ | ✓ | ✓ | ☐ |

## Buildings

| # | Model | Cut | Now in | Cut | 3D | Clean | Unity | OK |
|---|---|---|---|---|---|---|---|---|
| 9 | Cottage A (settlement) | 03/00 (rear 03/03, room 03/04) | village.glb, concept_kit.glb, CoastalCottage.fbx | ✓ | ✓ | ✓ | ✓ | ☐ |
| 10 | Cottage B | 03/01 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 11 | Cottage C | 03/02 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 12 | Cottage door | 03/05 | village.glb (part) | ✓ | ✓ | ✓ | ✓ | ☐ |
| 13 | Hall A (city) | 08/01 (rear 08/03, room 08/04) | village.glb, concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 14 | Hall B | 08/00 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 15 | Hall C | 08/02 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 16 | Hall double door | 08/05 | village.glb (part) | ✓ | ✓ | ✓ | ✓ | ☐ |
| 17 | Windmill (body) | 09/00 (rear 09/03, room 09/04) | village.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 18 | Windmill sails | 09/05 | village.glb (part) | ✓ | ✓ | ✓ | ✓ | ☐ |
| 19 | Millstone | fixed/millstone (from 14/06+07) | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 20 | Barn | 10/00 | village.glb, concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 21 | Kiln | 10/02 | village.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 22 | Mine | 10/04 | village.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 23 | Dock A | 12/00 | village.glb, concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 24 | Dock B | 12/01 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 25 | Landing stage | 12/02 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 26 | Boat: cog trader | 12/03 | village.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 27 | Boat: sloop | 12/04 | village.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 28 | Boat: striped sail | 12/05 | village.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 29 | Bridge A | 11/00 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 30 | Bridge B | 11/01 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 31 | Road (bridge piece) | 20/02 | village.glb | ✓ | ✓ | ✓ | ✓ | ☐ |

## Trees, plants and crops

| # | Model | Cut | Now in | Cut | 3D | Clean | Unity | OK |
|---|---|---|---|---|---|---|---|---|
| 32 | Oak | 02/00 | flora.glb, HearthOak.fbx | ✓ | ✓ | ✓ | ✓ | ☐ |
| 33 | Oak B | 02/03 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 34 | Lime | 02/01 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 35 | Lime B | 02/02 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 36 | Spruce | 02/04 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 37 | Fir | 02/05 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 38 | Sapling | 02/06 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 39 | Shrub A | 04/00 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 40 | Shrub B | 04/01 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 41 | Dry scrub | 04/02 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 42 | Grass A (light) | 04/03 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 43 | Grass B (light) | 04/04 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 44 | Daisies (light) | 04/05 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 45 | Poppies (light) | 04/06 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 46 | Buttercups (light) | 04/07 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 47 | Lavender (light) | 04/08 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 48 | Red mushrooms | 04/09 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 49 | Brown mushrooms | 04/10 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 50 | Pond reeds | 04/11 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 51 | Wheat A (light) | 05/00 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 52 | Wheat B (light) | 05/01 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 53 | Wheat C (light) | 05/02 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 54 | Mid wheat (light) | 05/03 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 55 | Far wheat (light) | 05/04 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 56 | Stook | 05/05 | flora.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 57 | Hay bale | 05/06 | village.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 58 | Blossom tree | none | BlossomTree.fbx (coast) | none | ☐ | ☐ | ☐ | ☐ |

"(light)" = drawn in large numbers; needs a very low triangle count.

## Rocks, woodland and outdoor props

| # | Model | Cut | Now in | Cut | 3D | Clean | Unity | OK |
|---|---|---|---|---|---|---|---|---|
| 59 | Boulder A | 07/00 | rocks.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 60 | Boulder B | 07/01 | rocks.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 61 | Boulder C | 07/02 | rocks.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 62 | Crag A | 07/03 | rocks.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 63 | Crag B | 07/04 | rocks.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 64 | Crag C | 07/05 | rocks.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 65 | Ore face | 07/06 | rocks.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 66 | Shoulder ledge | 07/07 | rocks.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 67 | Slate outcrop | 07/01 or 07/02 | SlateOutcrop.fbx (coast) | ✓ | ✓ | ✓ | ✓ | ☐ |
| 68 | Clay bank A | none (hills tile 22/01 for colour) | rocks.glb | none | ☐ | ☐ | ☐ | ☐ |
| 69 | Clay bank B | none | rocks.glb | none | ☐ | ☐ | ☐ | ☐ |
| 70 | Stump A | 06/02 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 71 | Stump B | 06/00 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 72 | Axe in stump | 06/01 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 73 | Log pile | fixed/logpile (06/03 without the axe) | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 74 | Single log | 06/07 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 75 | Wood chips | 06/08 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 76 | Support stakes | 06/04 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 77 | Fence post | 11/06 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 78 | Fence rail | 11/03 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 79 | Gate | 11/05 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 80 | Trough A (log) | 11/07 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 81 | Trough B (stone) | 11/08 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 82 | Brick stack | 11/09 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 83 | Desert stones | none (desert tile 22/05) | props.glb | none | ☐ | ☐ | ☐ | ☐ |
| 84 | Sand ridge | none | props.glb | none | ☐ | ☐ | ☐ | ☐ |
| 85 | Column | none (22/05) | props.glb | none | ☐ | ☐ | ☐ | ☐ |
| 86 | Column drums | none (22/05) | props.glb | none | ☐ | ☐ | ☐ | ☐ |
| 87 | Lintel | none | props.glb | none | ☐ | ☐ | ☐ | ☐ |
| 88 | Ruin | none (22/05) | props.glb | none | ☐ | ☐ | ☐ | ☐ |
| 89 | Stone wall | none | StoneWall.fbx (coast) | none | ☐ | ☐ | ☐ | ☐ |
| 90 | Paving stone | none | PavingStone.fbx (coast) | none | ☐ | ☐ | ☐ | ☐ |
| 91 | Well | none | island.glb (Unreal) | none | ☐ | ☐ | ☐ | ☐ |
| 92 | Market stall | none | island.glb | none | ☐ | ☐ | ☐ | ☐ |
| 93 | Handcart | none | island.glb | none | ☐ | ☐ | ☐ | ☐ |
| 94 | Lantern post | none | island.glb | none | ☐ | ☐ | ☐ | ☐ |
| 95 | Waystone | none | island.glb | none | ☐ | ☐ | ☐ | ☐ |
| 96 | Flowerbed | none | island.glb | none | ☐ | ☐ | ☐ | ☐ |

## Furniture, storage and decor

| # | Model | Cut | Now in | Cut | 3D | Clean | Unity | OK |
|---|---|---|---|---|---|---|---|---|
| 97 | Bed | 13/00 | concept_kit.glb, rooms | ✓ | ✓ | ✓ | ✓ | ☐ |
| 98 | Cottage table | 13/01 | concept_kit.glb, supplies.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 99 | Long table | 13/02 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 100 | Bench | 13/03 | concept_kit.glb, supplies.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 101 | Hall bench | 13/04 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 102 | Chair | 13/05 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 103 | Stool | 13/10 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 104 | Dresser | fixed/dresser (13/06+07 joined) | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 105 | Shelf | 13/08 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 106 | Bookshelf | 13/09 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 107 | Hearth (rooms) | 14/00 | rooms (homes.py) | ✓ | ✓ | ✓ | ✓ | ☐ |
| 108 | Barrel A | 14/02 | concept_kit.glb, supplies.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 109 | Barrel B | 14/03 | concept_kit.glb, supplies.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 110 | Grain sack | 14/04 | concept_kit.glb, supplies.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 111 | Mill bin | 14/09 | concept_kit.glb, supplies.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 112 | Ladder | 14/05 | concept_kit.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 113 | Storage crate | 14/10 | concept_kit.glb, supplies.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 114 | Antler trophy | 16/00 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 115 | Candle wheel | 16/01 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 116 | Potted floor plant | 16/02 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 117 | Table plant | 16/03 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 118 | Armour stand | 16/04 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 119 | Candles | 16/05 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 120 | Crossed shields | 16/06 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 121 | Tapestry | 16/07 (or 15/05) | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 122 | Wall banner | 15/06 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 123 | Owner pennant (on buildings) | 15/00 (red; 15/01–03 other colours) | part of cottage/hall | ✓ | ✓ | ✓ | ✓ | ☐ |

## Weapons and gear

| # | Model | Cut | Now in | Cut | 3D | Clean | Unity | OK |
|---|---|---|---|---|---|---|---|---|
| 124 | Sword A | 01/00 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 125 | Shield A | 18/00 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 126 | Training dummy A | fixed/dummyA (18/06 without the revolver) | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 127 | Training dummy B | 18/07 | props.glb | ✓ | ✓ | ✓ | ✓ | ☐ |
| 128 | Weapon chest (+ lid) | none in this pack | props.glb | none | ☐ | ☐ | ☐ | ☐ |
| – | Revolver | 18/04 | retired | – | – | – | – | – |

## Board pieces (the table)

| # | Model | Cut | Now in | Cut | 3D | Clean | Unity | OK |
|---|---|---|---|---|---|---|---|---|
| 129 | Robber token | 20/03 | village.glb (Robber) | ✓ | ✓ | ✓ | ✓ | ☐ |
| 130 | Number sign | 20/06 | built in code (makeTokenSign) | ✓ | ✓ | ✓ | ✓ | ☐ |

The table's settlement, city and road use rows 9, 13 and 31. The board tokens 20/00 (settlement)
and 20/01 (city) are an alternative if the owner prefers token-style pieces on the table.

## Optional: in the concept art but not in the game yet

Not part of the rework. Add a row above if the owner wants one in the game.

| Object | Cut |
|---|---|
| Swords B–F | 01/01 – 01/05 |
| Woodcutter axes | 06/05, 06/06 |
| Mill B, Mill C | 09/01, 09/02 |
| Barn B, Kiln B, Mine B | 10/01, 10/03, 10/05 |
| Bridge module, Fence B | 11/02, 11/04 |
| Hearth B, open sack | 14/01, 14/08 |
| Cottage rug, hall rug | 15/07, 15/04 (cuts overlap: fix) |
| Shutter kit, roof trim | 15/08, 15/09 |
| Book and candle | 16/08 |
| Shield B, Shield C, gauntlets | 18/01, 18/02, 18/08–09 |
| Stubble patch, crop rows | 05/07, 05/08 |
| Horizon range | 07/08 |
| Hairstyle heads | 19/08 – 19/13 |
| Settlement / city tokens, dice, number tokens | 20/00, 20/01, 20/04, 20/05 |
| Terrain hex tiles | 22/00 – 22/05 |
| Capes | 15/10, 15/11 (not wanted: the knight stays cape-free) |

Flat art, not 3D: cards (sheet 21), ground and water swatches (22/06–11), effects and sky
(sheet 23), cloth swatches (15/12–17), hair colours (19/07), harbour badges and claims (20/07–11).

## Progress

130 models to rework · 112 generated · 112 cleaned · 112 in Unity (the coastal walk) · 0 accepted.

**Clean (2026-12-04)**, `E:\GameDevTools	riposr\clean_models.py` (targets in `clean_spec.py`) into
`E:\Catan_art_obj\models\clean\<row>_<name>.glb`: seam copies welded, specks and stray bits
removed, real size in metres, origin at the base centre, front +Z, decimated to a budget (buildings
8–12k triangles, props 1–4k, trees 4–6k), smooth-shaded, JPEG textures 512–2048. Before/after
sheets: `clean\preview\clean1.jpg` – `clean7.jpg`.
- **Plants as crossed cards:** grass, flowers, reeds and wheat (rows 42–47, 50–55) lose their thin
  leaves when decimated, so they are 3 crossed picture cards (6 triangles, alpha mask, from the
  cut-out art; `make_cards.py`, sheet `clean\preview\cards.jpg`). The decimated meshes are kept
  in `clean\mesh_alt\`.
- **Sapling (38) redone** with a white-key cut-out (`make_models.py --key-white`); the faded first
  try is in `models\localirst_try\`.
- **Hand work (2026-12-04)**, `fix_parts.py` (originals kept in `models\clean_backup\`):
  - 2–5 Helms: the olive cloth collar cut off flat; the helms now end in an open rim.
  - 9–11 Cottages, 13–15 Halls, 123 Pennant, 125 Shield: the art's owner-coloured areas
    (`owner_masks.py`: red shutters and banners, blue shutters, orange banners) are projected from the
    concept art onto the faces that face it and become an `Owner_Trim` material (a grey copy of the
    painting, tinted back to the art's colour), so the game can paint them a seat colour. Hall B's navy
    banner maps onto only a few faces, and side or back trim the art does not show stays painted.
  - 12 Cottage door: split into `012_cottage_door` (closed) and `012_cottage_door_open` (frame).
  - 17 Windmill: sails cut away; the clean back half of the tower is mirrored over the front (its
    door was lost under the sails, so the closed cottage door is set in front). Row 18 sails turn on
    a hub at 6.87 m (`017_windmill.sails.json`).
  - 101 Hall bench: the spike trimmed, length back to 2.4 m.
  - 1 Knight, 6 Horse (`rig_heroes.py`): skinned on the game's own rigs from `build_heroes.py`. Weights
    come from the native meshes, then smoothed; the knight's tabard hangs from the hips, and the
    horse's legs are found on the mesh and its leg bones moved onto them. The texture is baked into
    vertex colours (the hero shader reads those). The knight's rig and all eight clips are unchanged,
    checked bone by bone against the staged ones, so only `Knight.fbx` was replaced. The horse's
    clips were regenerated for the moved legs. The old FBX are in `models\heroes_backup\`.
  - 7 Sheep: no skeleton. The model is already head-down grazing, so in the walk it breathes, nods
    and turns slowly (`Graze.cs`).
- **In Unity (2026-12-04):** every cleaned model is placed in the coastal walk (`CoastScenery.cs`):
  - Village: the six homes and their pennants in seat colours.
  - Farm: the turning windmill, the rigged horse idling by the barn.
  - Harbour: docks and boats.
  - Hall ruin: furnished.
  - Training yard, pasture with grazing sheep, creek bridges, woodcutter, quarry, forest and meadow.
  - The player walks as the new knight.
  - The smoke test fails if any model is unused.
  - The 3D table still uses the old models.
- Still off but kept: 7 Sheep and 119 Candles are greenish, the candle flames are lost; 44 Daisies
  are greyish as a mesh (fine as cards).
Bad cuts fixed (2026-12-02) in `cuts\fixed\`: 19 millstone, 73 log pile, 104 dresser, 126 dummy A.
No picture in the pack: 18 models (rows marked `none`); they need new concept art or stay as
they are.
