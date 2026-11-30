# Asset Manifest — art & audio

Every third-party source below is **CC0 1.0 Universal** (public domain): free for commercial use, no attribution
required, modification & redistribution allowed. Because CC0 permits redistribution, the art is
**committed to this repo** — clone it and the project runs, with no separate asset download step.
Sources are credited here as good practice, not because the licence demands it.

**Exception:** the 2D images in `Assets/SlopCo/Art/Generated/` and `Marketing/` are AI-generated and
**not CC0** — see [AI-generated 2D images](#ai-generated-2d-images-not-cc0).

> Unity import note: Kenney 3D packs ship FBX (Unity-native), GLB, and OBJ. This project uses the
> **FBX** versions. The character pack is imported with **Rig → Animation Type = Humanoid** so the
> bundled animations drive the Animator; one Animator Controller covers every skin because they share
> a skeleton.

## In the repo

Everything below lives under `Assets/SlopCo/Art/` and is referenced by the scene and prefabs by GUID.

| Gameplay role | Source pack | Folder | Files | Used for |
|---|---|---|---|---|
| **Players** | [Kenney Mini Characters](https://kenney.nl/assets/mini-characters) | `mini-characters/` | 27 | Rigged humanoid avatars → the `Player.prefab` mesh + Animator |
| **Cargo (two-person)** | [Kenney Furniture Kit](https://kenney.nl/assets/furniture-kit) | `furniture-kit/` | 140 | Piano, sofa, bed, fridge, TV, lamp → the oversized `TwoPerson` cargo |
| **Cargo (one-hand)** | [Kenney Food Kit](https://kenney.nl/assets/food-kit) | `food-kit/` | 201 | Crate, cake and comedy throwables → `OneHand` cargo |
| **Delivery van** | [Kenney Car Kit](https://kenney.nl/assets/car-kit) | `car-kit/` | 51 | The truck at the `DeliveryZone` |
| **Greybox** | [Kenney Prototype Textures](https://kenney.nl/assets/prototype-textures) | `prototype-textures/` | 8 | Course blockout materials (path / rail readability) |
| **Audio** | [Kenney Impact](https://kenney.nl/assets/impact-sounds) + [Interface Sounds](https://kenney.nl/assets/interface-sounds) | `audio/kenney/` | 20 | UI click, grab cue, smash variety — see `audio/kenney/CREDITS.md` |
| **Harbor/Rooftop obstacles & decor** | [Kenney City Kit (Industrial)](https://kenney.nl/assets/city-kit-industrial) | `city-kit-industrial/` | 6 | Harbor decor: shipping containers A/B/C, water tower, tank (models only, no prefabs) |
| **Harbor/Rooftop obstacles & decor** | [Kenney Survival Kit](https://kenney.nl/assets/survival-kit) | `survival-kit/` | 5 | `Harbor_Drum`, `Harbor_CrateStack`, `Rooftop_DryingRack` |
| **Harbor/Rooftop obstacles & decor** | [Kenney Factory Kit](https://kenney.nl/assets/factory-kit) | `factory-kit/` | 4 | `Rooftop_ACUnit`; decor: crane, large AC unit (`machine-fortified`) |
| **Harbor/Rooftop obstacles & decor** | [Kenney Building Kit](https://kenney.nl/assets/building-kit) | `building-kit/` | 2 | `Rooftop_Vent` |
| **Harbor/Rooftop obstacles & decor** | [Kenney City Kit (Suburban)](https://kenney.nl/assets/city-kit-suburban) | `city-kit-suburban/` | 2 | `Rooftop_PlantPot` (planter) |
| **Harbor/Rooftop obstacles & decor** | [Kenney Retro Urban Kit](https://kenney.nl/assets/retro-urban-kit) | `retro-urban-kit/` | 6 | `Harbor_Pallet`, `Rooftop_TrashCan` (closed dumpster) |
| **Surfaces & sky** | [PolyHaven](https://polyhaven.com) + [AmbientCG](https://ambientcg.com) | `cc0/` | 12 | PBR ground/brick/wood/plaster textures, cargo cardboard, skybox HDRI — see `cc0/CREDITS.md` |

## AI-generated 2D images (not CC0)

These images were made for this project with OpenAI image generation (the Codex CLI image tool).
They are **not CC0** and not public domain; their use is governed by the
[OpenAI Terms of Use](https://openai.com/policies/terms-of-use/). Like the art above, they are committed to the repo.

| Folder | Contents |
|---|---|
| `Assets/SlopCo/Art/Generated/Brand/` | Game logos (EN, KO), SlopCo company logo, app icon |
| `Assets/SlopCo/Art/Generated/UI/` | Map cards, stamps, modifier / augment / item / upgrade / cargo icons, rank and grade badges, MVP badges, ping/emote and HUD pictograms, tutorial pictures |
| `Assets/SlopCo/Art/Generated/Decals/`, `Textures/` | Shipping stickers, van livery, floor markings, posters, hazard-stripe tile |
| `Assets/SlopCo/Art/Generated/VFX/` | Particle sprites: smoke, spark, explosion flash, shockwave ring, dust, cardboard debris, coin |
| `Marketing/` | Key art, store capsules, social preview |

The game finds every in-game image through `Assets/SlopCo/Settings/GameArt.asset`. Rebuild it with
**SlopCo → Art → Rebuild GameArt Registry** and reapply the import settings with
**SlopCo → Art → Apply Generated Import Settings**. When the registry is missing, each screen falls back to its
old text or glyph. World decals and posters are placed directly in `Bootstrap.unity` and `Cargo_Bomb.prefab`
(materials in `Assets/SlopCo/Settings/Decals/`). The marketing images are not used in the game.

| Images | Where they appear in the game |
|---|---|
| Game logos (EN, KO) | Title screen in English and Korean; Japanese and Chinese keep the text title |
| SlopCo logo, van livery | Both sides of the delivery van |
| App icon | Player Settings default icon |
| Map cards | Map-select buttons |
| FIRED / DELIVERED stamps | Beside the results-card title |
| Grade, rank and MVP badges, new-record icon | Results card, beside the matching lines |
| Modifier icons | Daily-modifier banner |
| Augment, item and upgrade icons | Shop cards, upgrade rows, item slots, teammate rows |
| Cargo icons | Above each loose bomb (hidden while carried) |
| Ping and emote icons | Ping wheel, world ping markers, emote bubbles |
| HUD pictograms | Cash, quota, timer, day, chain, fuse and dash gauges, lobby player count, voice indicator |
| Tutorial pictures | Grab and deliver steps of the tutorial; the help screen |
| Shipping stickers | Faces of the bomb cargo box |
| Hazard-stripe tile | Dock lip (`HazardStripeMat`) |
| Lane chevrons | Bridges leading to the van |
| Delivery-zone marking | Under the van, the size of its delivery area |
| Posters | Harbor shed walls, rooftop alley walls |
| Particle sprites | Impact, delivery and explosion effects |
| Item capsule | Capsule pickup effect |

## Prefab mapping

Cargo prefabs live in `Assets/SlopCo/Prefabs/`. `MassClass` is `OneHand = 0` / `TwoPerson = 1`
(see `Scripts/Cargo/CargoItem.cs`); `TwoPerson` cargo needs two players on the handles.

| Prefab | Mesh | Pack | MassClass | `baseValue` |
|---|---|---|---|---|
| `Player` | character mesh + Animator | Mini Characters | — | — |
| `Cargo_Fridge` | `kitchenFridgeLarge` | Furniture Kit | TwoPerson | 320 |
| `Cargo_Piano` | `loungeSofaLong` | Furniture Kit | TwoPerson | 250 |
| `Cargo_Bed` | `bedDouble` | Furniture Kit | TwoPerson | 200 |
| `Cargo_TV` | `televisionVintage` | Furniture Kit | OneHand | 180 |
| `Cargo_Lamp` | `lampRoundFloor` | Furniture Kit | OneHand | 60 |
| `Cargo_Cake` | `cake-birthday` | Food Kit | OneHand | 90 |
| `Cargo_Crate` | `watermelon` | Food Kit | OneHand | 80 |
| `Cargo_Bomb` | primitive + `BombMat` (emissive fuse) | — | TwoPerson | 500 |
| `ItemCapsule`, `Rat`, `Thief`, `Ufo` | primitives + materials | — | — | — |

Van (the `DeliveryZone` host) and the course geometry are authored in `Scenes/Bootstrap.unity`:
the van from the Car Kit plus a box trigger collider, the course from primitives textured with the
Prototype Textures set.

> `Cargo_Piano` and `Cargo_Crate` are named for their intended props but currently use the sofa and
> watermelon meshes. Harmless placeholders — rename or reskin when the final art pass happens.

### Obstacle prefabs

Static map obstacles live in `Assets/SlopCo/Prefabs/Obstacles/`: a root with solid `BoxCollider`s (no
Rigidbody, no scripts) and a `Visual` child holding the model. The map's obstacle list
(`Settings/HarborObstacles.asset`, `Settings/RooftopObstacles.asset`) picks one per slot and scales it so
its longest side is `footprint` × the seeded size roll (up to ×1.35, so every footprint stays ≤ 0.8).
Keep the list order fixed: the seeded layouts depend on it.

| Prefab | Model | Pack | List | `footprint` |
|---|---|---|---|---|
| `Harbor_Pallet` | `pallet` | Retro Urban Kit | Harbor | 0.8 |
| `Harbor_Drum` | `barrel` | Survival Kit | Harbor | 0.6 |
| `Harbor_RopeCoil` | primitives (2 cylinders + core) + `CrateMat`/`DepotMat` — no CC0 rope model found | — | Harbor | 0.7 |
| `Harbor_CrateStack` | `box-large` + `box` | Survival Kit | Harbor | 0.8 |
| `Rooftop_ACUnit` | `machine-window` | Factory Kit | Rooftop | 0.8 |
| `Rooftop_Vent` | `detail-pipe` | Building Kit | Rooftop | 0.6 |
| `Rooftop_PlantPot` | `planter` | City Kit (Suburban) | Rooftop | 0.5 |
| `Rooftop_DryingRack` | `campfire-stand` | Survival Kit | Rooftop | 0.8 |
| `Rooftop_TrashCan` | `detail-dumpster-closed` | Retro Urban Kit | Rooftop | 0.55 |

## Considered, not imported

These were scoped during planning but are **not** in the repo. Listed so the shortlist is not lost:
Kenney [Blocky Characters](https://kenney.nl/assets/blocky-characters) (alternate skins),
[Platformer Kit](https://kenney.nl/assets/platformer-kit) (modular ramps/ledges),
[Mini Arena](https://kenney.nl/assets/mini-arena) (alternate stage), and
[Quaternius](https://quaternius.com) low-poly prop packs (decor scatter).

---
The `AssetManifest` ScriptableObject (`Assets/SlopCo/Settings/AssetManifest.asset`) mirrors this list
as in-project data; keep both in sync.
