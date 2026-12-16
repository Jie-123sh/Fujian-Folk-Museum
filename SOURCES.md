# Sources & Credits

This table generates the 5 marks for *List all sources* in the report. **Add a row the moment an external resource enters the project — do not save them up to the end.**

Every download lives under `Assets/_Project/Art/Downloaded/<source>/`. CC-BY requires attribution; a missing credit counts as plagiarism.

| Resource | Used for | Author | Link | Licence |
|---|---|---|---|---|
| **Noto Sans CJK SC** | Chinese glyphs for the info cards and exhibit plates, subset to 3,902 characters (1.6 MB) | Google / Adobe | https://github.com/googlefonts/noto-cjk | SIL Open Font License 1.1 |
| **Ocean Waves** | Sea Hall ambience `amb_sea.ogg` | Jasinski | https://opengameart.org/content/beach-ocean-waves | CC0 |
| **Fireplace Sound Loop** | Tea Hall charcoal-roasting fire `amb_fire.ogg` | (see source page) | https://opengameart.org/content/fireplace-sound-loop | CC0 |
| **Wind Whoosh Loop** | Mountain Hall wind `amb_wind.ogg` | (see source page) | https://opengameart.org/content/wind-whoosh-loop | CC0 |
| **Crowd Shouting/Speaking Ambience** | Minnan Hall crowd `amb_crowd.ogg` | (see source page) | https://opengameart.org/content/crowd-shoutingspeaking-ambience | CC0 |
| **Dripping Water / Dungeon Ambience** | Spare bed `amb_cave.ogg` (not currently mounted) | (see source page) | https://opengameart.org/content/dripping-water-loop | CC0 |
| **Rain** | Rain along the four corridors `amb_rain.ogg` | (see source page) | https://opengameart.org/content/rain | CC0 |
| **Brown Mud 02** | Rammed-earth material for the tulou cutaway ring `M_TexEarth` (1K, 815 KB) | Poly Haven (Rob Tuytel et al., see source page) | https://polyhaven.com/a/brown_mud_02 | CC0 |
| **Wood Planks** | Hull / slipway / stern-castle timber of the Fuchuan `M_TexHull` | Poly Haven | https://polyhaven.com/a/wood_planks | CC0 |
| **Granite Tile 04** | Stone lion and its plinth in the Minnan Hall `M_TexStone` | Poly Haven | https://polyhaven.com/a/granite_tile_04 | CC0 |
| **Clay Roof Tiles 02** | Roof tiles of the swallowtail ridge `M_TexTile` | Poly Haven | https://polyhaven.com/a/clay_roof_tiles_02 | CC0 |
| **Brick 4** | Smoke-fired red brick and ridge masonry `M_TexBrick` | Poly Haven | https://polyhaven.com/a/brick_4 | CC0 |
| **Denim Fabric 03** | Hakka indigo shirt `M_TexDenim` | Poly Haven | https://polyhaven.com/a/denim_fabric_03 | CC0 |
| **Velour Velvet** | Red robe of the Mazu statue `M_TexRobe` | Poly Haven | https://polyhaven.com/a/velour_velvet | CC0 |

### Audio processing

All six ambience files are CC0, but their original formats and sizes varied (one, `fire.wav`, was 9.9 MB uncompressed). Every file was processed identically — this belongs in the report's technical section:

| Step | Setting | Why |
|---|---|---|
| Transcode | ffmpeg → Ogg Vorbis, mono 44.1 kHz, quality 3 | Ambience needs neither stereo nor a high bitrate; 15 MB → 1.5 MB |
| Import | `loadType = Streaming`, no preload | Six beds decoded in full would reserve tens of MB and eat most of the Quest's memory budget |
| Volume | 0.28 in halls, 0.18 in corridors | The bed has to sit under narration and interaction feedback |
| Spatialisation | `spatialBlend = 1` (fully 3D), linear rolloff | Previously 0.25–0.35, i.e. 65–75 % of the signal was 2D and did not attenuate with distance, so five halls and six corridors stacked into one muddy wash. Fixed on 12/14 |

### How the textures were wired in (12/14)

Four Poly Haven textures sit in `Assets/_Project/Art/Downloaded/PolyHaven/`, 1K JPG.

- They do not use native UVs: objects are assembled from primitives, and a Cube's default UVs stretch the moment it is scaled. A new `ShanhaiBamin/Textured` shader projects triplanar in world space, so texel density stays constant under any scale or rotation.
- It shares the global parameters of `ShanhaiBamin/Gallery` (`_AmbientTint` / `_GlobalWetness` / `_Highlight`), so per-hall tinting, dampness and hover highlight behave identically.
- `_Color` carries the object's base tone multiplied by the texture, with `_TextureStrength = 0.85` keeping some of the flat colour so it never looks photographic.
- Each diffuse ships with a matching `nor_gl` normal map (1K), `_BumpScale` 0.5–0.8. Normal strength is kept low: it saves lighting cost on the Quest, and tangent space does not line up exactly with the primitives' default UVs, so a strong normal produces highlights pointing the wrong way.
- `denim_fabric` was replaced by `denim_fabric_03`: the former has a jeans fly zipper down the middle, which is wrong on a traditional indigo shirt.

## Self-built assets (no external source)

Assembled from Unity primitives, so the report lists them as self-built and no external credit is needed. Dimensions and assembly are in `Assets/Editor/HallArtifacts.cs`.

| Object | Hall | Construction | Materials |
|---|---|---|---|
| Rammed-earth rammer | Mountain | Cylinder handle + stone head | Wood brown / stone blue |
| Pounded-tea bowl | Mountain | Cylinder body + thin rim + separate pestle section | Clay / wood brown |
| Hakka indigo shirt | Mountain | Thin board body + two sleeves + collar + wooden hanger | Indigo / wood brown |
| Genealogy chest | Mountain | Body + lid + brass hoops + brass clasp | Wood brown / brass |
| Bamboo grain basket | Mountain | Cylinder body + rim + two handles | Bamboo yellow / wood brown |

### Self-built models (Tea Hall A2, generated in Blender, no external source)

These five are neither retouched models nor downloads: the geometry is generated procedurally by script, exported as OBJ into `Assets/_Project/Art/Models/Sculta/`, and Unity maps them back to the `M_Art*` palette materials by mesh name. The report lists them as self-built.

| Object | Hall | Model file | Triangles | Materials |
|---|---|---|---|---|
| Tea roasting basket | Tea | `Z2_06_TeaRoaster.obj` | 1154 | Bamboo yellow / wood brown |
| Tea sieve | Tea | `Z2_07_TeaSieve.obj` | 1048 | Bamboo yellow / clay / wood brown |
| Jian ware bowl | Tea | `Z2_08_JianBowl.obj` | 720 | Black glaze |
| Tea-frying pan | Tea | `Z2_09_TeaFryingPan.obj` | 852 | Cast iron / dark iron / wood brown |
| Bamboo roasting basket | Tea | `Z2_10_TeaBasket.obj` | 1350 | Bamboo yellow / wood brown |

### Wall / floor / ceiling materials (procedural shader, no external textures)

All four patterns in `Assets/_Project/Art/Shader/Surface.shader` are computed in HLSL at run time; no texture, material pack or scanned surface was imported:

| Pattern | Method | Reference |
|---|---|---|
| 0 Wall | Lime-washed wall + 1.05 m fair-faced red brick dado + grey stone coping + vertical timber posts + eaves band | The lower-course brick-and-stone bond of Minnan architecture, bricks 24 × 6 cm |
| 1 Floor | 60 × 60 cm grey-blue square tiles, 1.2 cm joints | The square-tile floors typical of ancestral halls |
| 2 Ceiling | Through-tenon timber frame: main beam every 3.0 m + rafters every 0.30 m + boarding | Through-tenon roof frames of eastern and northern Fujian |
| 3 Rammed earth | 34 cm lifts, weak bed joints, straw temper | Hakka tulou outer walls |

Patterns tile in world space in metres, so changing a wall's size or the hall itself needs no UV rework; the whole museum shares one material asset, and any edit applies to six halls and six corridors at once. The report can state "procedural material, no external source".

### Corridor prints, 8 panels (ImageGen, replaced on the evening of 12/14)

The eight panels used to be computed live by `ArtPlate.shader` from `_Pattern` (red-ground door gods, geometric genealogy blocks) — colour blocks from afar, still geometry up close. All eight are now **ImageGen-produced paper works** stored in `Assets/_Project/Art/Textures/Generated/CorrArt_*.jpg` (1024×1466 each, 4.0 MB total) and fed through the `_PlateTex` channel of `M_Art01–08`; the procedural set stays as a fallback when an image is missing.

| File | Exhibit | Brief given to the generator |
|---|---|---|
| CorrArt_C1_01_Nianhua.jpg | Woodblock New Year print, door gods | A pair of Zhangzhou door gods side by side, flat red / malachite / ochre colour blocks, heavy ink outlines, yellowed paper with creases |
| CorrArt_C1_02_TulouInterior.jpg | Inside a round Hakka tulou, the skywell | Paper-watercolour rendering (AI-generated, 2026-12-16): looking up from the skywell through three or four rings of timber galleries hung with red lanterns and laundry, a tiled ancestral hall at the centre, open round sky pouring light into the yard |
| CorrArt_C2_03_Genealogy.jpg | Genealogy chart | Vertical handwritten ink in five generation bands, vermilion lines linking the lineage, water stains and foxing |
| CorrArt_C2_04_TeaChart.jpg | Rock-tea roasting process chart | A three-register hanging scroll on silk, tea farmers around a bamboo roasting basket, a charcoal stove, a sorting table |
| CorrArt_C3_05_Lacquer.jpg | Lacquer-thread carving panel | Gold threads coiled into a four-clawed dragon and cloud scrolls on black lacquer, raised threads, crazed surface |
| CorrArt_C3_06_RidgeDraft.jpg | Swallowtail ridge ink drawing | A front-elevation ink drawing on paper: upswept ridge ends, tile courses, bracket sets, roof frame, no dimension figures |
| CorrArt_C4_07_RouteMap.jpg | Maritime Silk Road chart | A silk sea chart: Fujian coastline and islands, vermilion dashed routes, compass rose, wave border |
| CorrArt_C4_08_Qiaopi.jpg | Qiaopi remittance letter | A single ruled letter sheet in running script, red banded seal edge and a vermilion stamp along the bottom |
| RoundWall_TulouPanorama.jpg | Mountain Hall (Z1) wrap-around wall mural: inside a round Hakka tulou | AI-generated paper-watercolour panoram
a (2026-12-16, 3704x636, ends cross-faded and cropped to 3564x636 for a seamless 360-degree wrap): three tiers of timber galleries with red lanterns, laundry and bamboo trays, earthen ground-floor wall with stone bases, roof eaves shaded into the top edge. Mapped once around the 37.7 m cylindrical wall (Mural.shader), no characters, no watermarks |
| RoundCeiling_Skywell.jpg | Mountain Hall (Z1) skywell ceiling: looking straight up from a tulou courtyard | AI-generated paper-watercolour sky view (2026-12-16, 1536x1536, outer border centre-cropped to 1264x1264): a round well of blue sky and soft white clouds ringed by a tiled eaves band with timber rafters and deep eave shadow, no characters, no watermarks. Mapped on a disc (Ceiling_Round_Skywell) above the round hall so the mural's eave line meets the roof |

**Why there is not a single character in any image**: generated Chinese text is always wrong, and the real contents of these exhibits are precisely text (genealogies, remittance letters, process captions). So the writing is rendered as **illegible brushwork** and the information is carried by the exhibit plates, info cards and orientation board — real museums also let you read the form from afar and the label up close. The first qiaopi attempt produced a stamp reading `REPUBLIC OF CHINA`; it was redone and now contains no Latin letters at all.

**Tool and pre-processing**: ImageGen, one 1024×1536 image per run. The generator stamps a tool watermark in the lower-right corner, so the bottom 70 px is cropped off uniformly (leaving it in would hang my own tool's mark in the gallery), giving 1024×1466. The panel boards were resized to 0.78×1.117 (aspect 0.698) to match, so the textures are neither cropped nor stretched. JPEG quality 90, 4.0 MB for all eight.

**How this sits with the marking policy (important)**: clause 4 of the *GenAI usage policy* prohibits `Presenting AI-generated text, figures, or codes as your own original work` — that is, passing generated images off as your own unacknowledged work. Here the tool, purpose and brief for all eight panels are recorded in this section, and the report's GenAI declaration states the same, which is the transparent disclosure clause 5 asks for. The purely coded patterns in `ArtPlate.shader` are still there as a fallback, so both routes — procedural and generative — are demonstrably implemented.

#### Procedural patterns (fallback, still in ArtPlate.shader)

| Pattern | Method |
|---|---|
| 0 Woodblock print, door gods | Symmetrical composition on red, green robes with gold edging, geometric faces |
| 1 Papercut | White paper, red motif, symmetrical scrollwork + central roundel |
| 2 Lacquer-thread panel | Black lacquer ground, three gold coils at different periods |
| 3 Documents (qiaopi / chart / ink drawing) | Aged paper with vertical ink columns + vermilion seal lower right |
| 4 Route chart | Parchment landmasses + dashed routes + port dots + compass |
| 5 Genealogy | Five-generation box tree + red generation stamps |

The eight panels share the `M_Art01–08` materials and fall back to these patterns when an image is missing.

### Five seamless tiling textures (C1, synthesised procedurally, no external source, 12/14)

Five 1024×1024 PNGs were synthesised by `Tools/gen_seamless_textures.py` (numpy + Pillow) into `Assets/_Project/Art/Textures/Generated/`. Every noise field is a periodic lattice interpolation (lattice indices taken modulo), so the pattern is periodic in both x and y and any integer translation joins seamlessly — not feathered or mirrored into place.

| File | What it depicts | Surface pattern / which wall |
|---|---|---|
| `Seamless_Plaster.png` | Lime-washed wall: off-white ground + vertical trowel strokes + fine grain | Pattern 0, wall body |
| `Seamless_FloorTile.png` | Grey-blue square tiles: 4×4 per tile-sheet, 6–8 px joints, per-tile tonal variation | Pattern 1, floor |
| `Seamless_WoodPlank.png` | Through-tenon timber: four planks along the grain per sheet, plank gaps + knots | Patterns 2 / 4, ceiling and boarding |
| `Seamless_RammedEarth.png` | Rammed earth: ten horizontal lifts + short straw temper | Pattern 3, tulou walls |
| `Seamless_RedBrick.png` | Minnan red brick: eight courses running bond + pale mortar joints + per-brick colour variation | Pattern 0, brick dado |

Import rules: `ResourceImportRules.cs` treats the `Seamless_` prefix specially — Repeat + mipmaps + 4× anisotropy + compression; the sky backdrops in the same folder stay Clamp, no mipmaps, uncompressed. `AssetCheck.cs` now also verifies that these five exist and have the right wrap/mipmap settings.

Scope note: the comments in `Surface.shader` spell out why it does not use textures (world-space procedural patterns join automatically at corners and need no UV rework when a hall changes), so C1 only records the textures as delivered without rewiring the Surface materials; if the switch is ever made, the pattern numbers above map one-to-one.

### Cross-checking the exhibit list against published sources (2026-12-12)

All twenty exhibits were checked one by one against real museum and intangible-heritage records, one search round per hall. Eighteen stood as they were; two were replaced:

- Tea Hall #9 tea caddy → **tea-frying pan**: Wuyi rock tea (Da Hong Pao) processing is a first-batch national intangible heritage, its sequence including "double firing and double rolling"; the Ruiqun Rock Tea Museum's inventory of traditional tools includes a frying pan (`szb.fjjxu.edu.cn/2024/0715/c858a106992/page.htm`, `mingchawenhua.com/html/33/32210.html`)
- Sea Hall #20 conch horn → **Wangchuan (ship-burning) model**: UNESCO Representative List of the Intangible Cultural Heritage of Humanity, "Wangchuan ceremony and related practices for maintaining the sustainable connection between man and the ocean", most elaborate at Fumei Temple, Quanzhou (`szb.qzwb.com/qzwb/pc/cons/202404/09/content_76335.html`)

The remaining evidence (the Hakka Museum pounded-tea reconstruction, the Shanghang Hakka Genealogy Museum, Yongding tulou construction technique, Jian ware, Quanzhou red-brick houses and the Cai family residence, the 663 objects of the Quanzhou Maritime Museum, the 62 objects of the Xunpu women's custom) is listed in full in section 5 of `05_Final_Project/01_Docs/展品清单_网络核对.md`.

### Mountain Hall object sounds (synthesised, no external samples)

The object sounds that play as you approach a plinth are synthesised by `Tools/gen_z1_audio.py` (submitted with the project) from no sample library, so no licensing applies.

| File | Used for | Synthesis | Length |
|---|---|---|---|
| `z1_rammer.ogg` | Rammer striking earth | 55 Hz sine + 110 Hz partial, exponential envelope; 900 Hz low-passed noise for the grit of the stone head; high-frequency soil debris at the tail | 4.0 s |
| `z1_grind.ogg` | Grinding pounded tea | 280–2600 Hz band-passed noise, 3.6 peaks per second modelling the back-and-forth push | 4.0 s |
| `z1_cloth.ogg` | Indigo shirt fabric | 1.8 kHz high-passed noise, three offset double-peak envelopes | 3.0 s |
| `z1_box.ogg` | Genealogy chest clasp | 190 Hz + 330 Hz decaying sines over 1.4 kHz low-passed noise; a 620→360 Hz glide afterwards for the wooden hinge | 3.0 s |
| `z1_bamboo.ogg` | Bamboo grain basket | 2.6 kHz high-passed noise × random low-frequency envelope for individual splines rubbing; a light 420 Hz knock at 1.1 s | 3.5 s |

Why not CC0 samples: the objects themselves are assembled from one shared palette, and the sound has to match — how muffled the rammer is, how coarse the grinding is; whatever a sample library offers tends to be the timbre of *another* museum. Every parameter of a synthesised cue is reproducible; one line of code and it is regenerated.

### Tea / Minnan / Sea Hall object sounds (synthesised, no external samples, 12/14)

D2 extended object-level audio from five cues in the Mountain Hall to fifteen. The ten new ones are synthesised by `Tools/gen_artifact_audio.py` (numpy + ffmpeg, submitted with the project) — nothing downloaded, nothing sampled, registered as self-built.

| File | Object | Synthesis | Length |
|---|---|---|---|
| `z2_roaster.ogg` | Tea Hall, roasting basket | 2.6–6.2 kHz band-passed noise for charcoal hiss, plus seven short 190–250 Hz bamboo creaks | 6.0 s |
| `z2_sieve.ogg` | Tea Hall, tea sieve | A 5 Hz reciprocating envelope on 1.2–4.2 kHz noise, occasional 500–1400 Hz knocks on the bamboo rim | 6.0 s |
| `z2_bowl.ogg` | Tea Hall, Jian bowl | Two knuckle taps: 523/787/1176/1569/2093 Hz inharmonic partials decaying individually, tail up to 2.4 s | 6.0 s |
| `z2_pan.ogg` | Tea Hall, frying pan | 88/176/263 Hz low hum with slow amplitude modulation; 3.0–7.5 kHz noise hiss plus twelve small crackles | 6.0 s |
| `z2_basket.ogg` | Tea Hall, bamboo basket | Five 150–200 Hz spline creaks + 0.9–3 kHz air noise through the weave | 6.0 s |
| `z3_ridge.ogg` | Minnan Hall, swallowtail ridge | 0.5–2 kHz wind + six light 1.35–3.7 kHz porcelain-shard clicks | 6.0 s |
| `z3_brick.ogg` | Minnan Hall, smoke-fired brick | Four 300–390 Hz dull knocks + 250–1300 Hz short noise; dry, short, never bright | 6.0 s |
| `z3_stone.ogg` | Minnan Hall, skywell stone | Six drips: 900→480 Hz glides + a 180 Hz thud, 35 % echo after 0.14 s; 300–1.1 kHz air bed | 6.0 s |
| `z4_net.ogg` | Sea Hall, hand net | 120–900 Hz swell + three 130–180 Hz hemp-line creaks + 2.5–6 kHz line shimmer | 6.0 s |
| `z4_head.ogg` | Sea Hall, Xunpu headdress | Nine 2.1–3.7 kHz silver-pin and shell chimes (each with 1.47× and 2.09× partials), 1.5–4 kHz fine bed | 6.0 s |

Synthesis notes: band-limited noise is filtered over the whole buffer by FFT, which is inherently periodic; point events are written at wrapped indices so their tails fold back to the start, leaving a seamless loop. Output is 48 kHz mono Vorbis (`libvorbis -q:a 4`). Import settings reuse the `ResourceImportRules.cs` rule for `/Resources/Audio/` (Streaming, PreserveSampleRate). The ten cues are attached with `AddProximityAudio` at the end of `HallArtifacts.TeaModels.cs` (the five Tea Hall objects) and `HallArtifacts.Far.cs` (ridge, brick, skywell stone, net, headdress); triggering on approach and the 1.5 s fade on leaving are handled centrally by `ExhibitPoint`. The audio manifest in `AssetCheck.cs` grew from 12 to 22 entries.

### Entrance Hall sequence (synthesised audio + procedural layout, no external source)

Three elements open the visit: the museum plaque, the orientation wall on the west side, and the opening chime. The plaque and board lettering is set type (a build-time canvas) and the floor plan is assembled from primitives to the real hall proportions, with no external images. The chime is synthesised by `Tools/gen_z0_intro.py` (submitted with the project).

| File | Used for | Synthesis | Length |
|---|---|---|---|
| `z0_bell.ogg` | Opening chime (sounds on entry, two short and one long) | A 520 Hz chime: fundamental plus 2.76 / 5.40 inharmonic partials decaying independently, with strike noise and a 0.16 s echo on the first two; the third is an octave down at 260 Hz with a 1.8 s tail | 9.0 s |

Transcoding matches the ambience: ffmpeg → Ogg Vorbis mono 44.1 kHz; `ResourceImportRules.cs` sets Streaming.

### Entrance Hall background bed (synthesised, no external source, 12/14)

The entrance originally played `amb_crowd.ogg` (a crowd sample): you walked in to a wall of shouting that buried the opening chime and turned the entry into a market. It is now the purely synthesised `amb_intro.ogg` from `Tools/gen_intro_ambience.py` (numpy + ffmpeg), registered as self-built, with `amb_crowd.ogg` kept for the Minnan Hall street bustle.

| File | Used for | Synthesis | Length |
|---|---|---|---|
| `amb_intro.ogg` | Entrance ambience (warm, still bed) | D-major open fifth plus third (73.42 / 110 / 146.83 / 185 / 293.66 Hz) as two slightly detuned sines with a slow LFO; 1/f^0.85 air noise between 180 and 1800 Hz at about −35 dB; generated at 26 s then cross-faded with equal power over the last 2 s into a 24 s seamless loop | 24.0 s |

Loudness: peak 0.30, mean −20.5 dB (about 6 dB below the old `amb_crowd` at −14.4 dB); `BuildRoomAmbience` in `SceneBuilder` still plays it at the hall-level 0.28.

### Sea Hall / Minnan Hall backdrops (generated images, no external source)

Both backdrops are generated by `gen_far_views.py` (pure numpy + Pillow, submitted with the project): nothing downloaded, no generation service called, so no licensing applies.

| File | Used for | Generated by | Size |
|---|---|---|---|
| `FarSea_Sky.png` | Sea Hall, looking north at "where sea meets sky", on an unlit 240×75 m board 170 m beyond the north opening | Layered value noise: a three-stop sky gradient (deep blue zenith → pale blue middle → off-white horizon) + cloud clumps + a horizon haze band; the sea is perspective-corrected by distance from the horizon with three sine swells and grain; four islands as 1.8-power dome profiles plus noise, sitting on the horizon | 2048×640 |
| `Skywell_Sky.png` | Minnan Hall, the sky seen up through the skywell, on a 12×12 m board 3.5 m above the opening | A radial gradient centred on the zenith (deep blue centre, warmer haze at the edge) + two cloud layers + a central lift | 1024×1024 |

Why draw them instead of downloading a panorama: CC0 seascapes either include a sun and boats (wrong for an overcast northern Fujian coast) or are 8K equirectangular projections that would need slicing into a skybox, with the camera far plane at only 200 m. The two hand-built images let horizon height, haze colour and island density be tuned parameter by parameter; one line and they regenerate.

### Sourcing decision for the remaining fifteen objects (Tea / Minnan / Sea Halls)

**All continue as primitives, no fbx downloads.** The decision was made on 12/11 and is recorded here so it does not get relitigated:

| Reason | Detail |
|---|---|
| Visual consistency | Downloaded models come from five or six different authors, some cartoon, some photoreal; dropped into a flat-colour scene they read immediately as a mess. Self-built pieces all share one palette, so the whole museum speaks one visual language |
| Size and LFS | Twenty fbx files with textures run to tens of MB, and GitHub's free LFS gives 1 GB of storage and 1 GB/month of traffic — tight for four people sharing one repo |
| Time | The five Mountain Hall pieces took 10–20 minutes each in practice. Thirteen of the remaining fifteen are box-and-cylinder assemblies, quicker than sourcing, rescaling and re-materialling |
| Defensible in the report | "Controlling the visual language with primitives and a single palette" is a design decision; "I downloaded fifteen models" is not |

The only pieces that keep a download option are the **Fuchuan** and the **Mazu statue**: both have decisive silhouette features (pointed keel, watertight bulkheads, the pose of a deity) that primitives tend to turn into a pile of boxes. If the assembly does not read, a CC0 substitute will be sourced and added to the table above.

---

## Software and tools

| Tool | Version | Used for |
|---|---|---|
| Unity | 2022.3.62f3c1 | Engine |
| XR Interaction Toolkit | 2.5.4 | Grab, ray, locomotion |
| OpenXR Plugin | 1.10.0 | Quest runtime |
| XR Plug-in Management | 4.4.0 | Loader management |
| Input System | 1.7.0 | Controller input |
| Blender | 5.3 (Steam) | Model touch-up and export (omit if not essential) |

## Tutorials and code referenced

| Item | Link | Where used |
|---|---|---|
|  |  |  |

> Anything in the code that follows a tutorial, another repository or a forum post must be registered here, and the script comment must say "follows X's approach to Y". The 10 marks for *Code Quality* are graded on exactly this.

### Sea Hall wall-decor props: procedural textures (own generation, no external source, 2026-12-16)

Three textures for the Sea Hall west / north-west wall props, drawn pixel-by-pixel in the Unity Editor and written to `Assets/_Project/Art/Textures/Generated/`:

| File | What it depicts | Used by |
|---|---|---|
| `LuopanFace.png` (512×512) | Chinese luopan (geomantic compass) dial: lacquer rim, gilt bezel, 24-mountain tick ring, eight trigram groups with vermilion dots, inner rings and centre pool | `M_SeaLuopanFace.mat` → the wall-mounted compass disc (`CompassN/S`) |
| `ScrollEnd.png` (256×256) | Rolled-paper cross-section: parchment with an Archimedean spiral of sheet edges and dark outer wrap | `M_SeaScrollEnd.mat` → both ends of the three chart scrolls (`RollN/S`) |
| `SeaDecor_WoodGrainV.png` (256×512) / `SeaDecor_WoodGrainH.png` (512×256) | Warm brown wood grain (wavy growth lines, fine fibres, two knots); vertical and horizontal variants | `M_SeaWoodGrainV/H.mat` → old rudder stock & blade, bucket staves, shelf, nail box, scroll rack, rudder tiller |

The textures are decorative (not copied from any photograph or publication); the luopan ring layout follows the general traditional compass arrangement rather than a specific historic instrument.

### 2026-12-16 展厅墙纸与过道（原创生成素材，无外部图片下载）

| File | What it depicts | Used by | Generation |
|---|---|---|---|
| `Murals/WallIntro_ShanhaiScroll.png` (3072×768) | Very pale ink-wash 《山海序》: rice-paper ground, layered distant mountains and mist, wide blank areas | `M_HallWall_Intro` → Entrance Hall upper walls (perimeter-wrapped, mirrored ×2) | Generated from an original prompt in our own image-generation tool (seedream 5.5) |
| `Murals/WallTea_TerracesScroll.png` (3072×768) | Pale blue-green 《茶垄云岚》: Wuyi-style terraced tea hills under mist | `M_HallWall_Tea` → Tea Hall upper walls (perimeter-wrapped, mirrored ×2) | Same tool, original prompt |
| `Murals/WallFinale_ShanhaiScroll.png` (3072×768) | Ink-wash 《山海回望》: mountains on the left fading to an open sea horizon and one tiny returning sail on the right | `M_HallWall_Finale` → Finale Hall upper walls (perimeter-wrapped, mirrored ×2) | Same tool, original prompt |
| `Generated/Seamless_ChuzhuanRushi.png` (1536×1536) | Flat elevation of Minnan 出砖入石: red brick courses with irregular granite blocks; seamless tiling | `M_HallWall_House` → House Hall walls (world-coordinate tiling, saturation lowered in shader) | Same tool, original prompt for a tileable flat wall texture |

The styles were checked against published photographs of Minnan 出砖入石 (m.lfdjt.com/info_46_32675.html), Quanzhou Xunpu 蚵壳厝 (chinaqw.com/m/zhwh/2017/04-26/138845.shtml), Wuyi tea terraces and ink-wash mountain-sea paintings, but no external image is copied or redistributed in the project. Sea Hall reuses the existing own-generated `Seamless_OysterWall.png`; corridor plaster reuses existing `Seamless_Plaster.png`. Materials `M_HallWall_*`, `M_PortalStone`, `M_PortalWood` and `HallWall.shader` are our own work (Unity surface shader).

### 2026-12-16 各厅门楼（仅作实景形制参考，未下载或复用外部图片）

门楼形制与构件分别核对过以下公开实景资料后确定：闽南红砖古厝凹寿门与红砖白石门框、门簪、抱鼓石、彩绘木作、小瓦檐（`http://szb.mnw.cn/html/2014-05/30/content_4259703.htm`、`https://www.qzwb.com/qzfb/content/2019-03/15/content_5962121.htm`、`http://m.toutiao.com/group/7219184359847313977/`、`https://www.huitu.com/design/spec/show/366371.html`）；客家土楼花岗岩石门框、厚木板门、石匾门额与门洞红灯笼（`http://m.toutiao.com/group/7417302033868292635/`、`https://m.thepaper.cn/newsDetail_forward_8174772`、`http://www.zaxww.cn/2024-03/26/content_1689330.htm`）；蟳埔蚵壳厝蚵壳墙、红砖包边、条石门框与旧木门（`https://weixin.caupdcloud.com/archives/265757`、`http://fj.people.com.cn/n2/2021/0601/c181466-34754794.html`、`https://www.fujian.gov.cn/zwgk/ztzl/sxzygwzxsgzx/flsxkmh/202401/t20240123_6384984.htm`）；武夷山茶室木格扇门、半卷竹帘与圆形月窗（`https://club.m.autohome.com.cn/bbs/threadowner/fa64262f3024e5bc/111724962-1.html`、`https://www.sohu.com/a/166271408_659680`）；福州传统民居木格门（`https://www.vcg.com/creative-image/YUANGUPULUSHITU/`）。`M_Door*` 材质与全部门楼几何均为 Unity 编辑器脚本程序化生成；`M_DoorRedBrick`、`M_DoorOyster` 仅复用项目内既有自生成无缝贴图 `Seamless_RedBrick.png` / `Seamless_OysterWall.png`。

### 2026-12-17 天花主题贴图（原创生成素材，无外部图片下载）

| File | What it depicts | Used by | Generation |
|---|---|---|---|
| `Ceilings/CeilingIntro_CloudCoffer.jpg` (1024×1024) | 浅米宣纸底 + 深褐木井格，格内极淡水墨远山流云 | `M_HallCeil_Intro` → 门厅天花板（镜像平铺，5 m） | Generated from an original prompt in our own image-generation tool (seedream 5.5) |
| `Ceilings/CeilingTea_BambooMat.jpg` (1024×1024) | 暖金黄人字竹编席，横向细竹梁穿过 | `M_HallCeil_Tea` → 茶厅天花板（镜像平铺，3.6 m） | Same tool, original prompt |
| `Ceilings/CeilingHouse_TileTimber.jpg` (1024×1024) | 闽南古厝屋顶内侧：横向深褐檩条、竖向木椽与暗红陶瓦 | `M_HallCeil_House` → 厝厅天井四周四块天花（镜像平铺，4.4 m） | Same tool, original prompt |
| `Ceilings/CeilingSea_BoatWood.jpg` (1024×1024) | 灰蓝褐色风蚀旧船木横板，板缝填桐油灰、零星铜钉 | `M_HallCeil_Sea` → 海厅天花板（镜像平铺，4.8 m） | Same tool, original prompt |
| `Ceilings/CeilingFinale_MoonSky.jpg` (1024×1024) | 靛青水墨月夜云层，银白云缘与稀疏淡金星辰 | `M_HallCeil_Finale` → 尾厅天花板（整张 14×12 m，不镜像平铺） | Same tool, original prompt |

The textures are decorative and original; mirror tiling is handled in `HallWall.shader`. Corridor and exit-lobby ceilings reuse the project's own existing `Seamless_Plaster.png`; `HallCeilings.cs` and the `_Mapping=2` branch are our own work.

### 2026-12-17 海厅观海廊（原创代码与着色器，复用馆内既有贴图）

- `Assets/Editor/HallSeaView.cs`、`Assets/_Project/Art/Shader/SeaWater.shader` 为本次原创实现，无外部图片或模型下载。
- 蚵壳墩面复用 `Seamless_OysterWall.png`，红砖墙额复用 `Seamless_RedBrick.png`，远景仍用 `FarSea_Sky.png`（放大到 800×250 m 板面）；均来自本工程已有素材清单。
