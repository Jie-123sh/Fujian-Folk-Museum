# The Sunken Archive

A VR museum built for **CS423FZ Designing for a Virtual Environment** (Maynooth University).

Visitors enter an underwater archaeology station built on a shipwreck site. Four chambers are being pumped dry layer by layer — the deeper you go, the wetter and colder it gets, and the water level drops as you turn the pump wheel in the entrance hall.

---

## What it does

| Requirement | Where it lives |
|---|---|
| **Inspect objects** | Exhibits in all four galleries — grab an artefact, it floats up to chest height, thumbstick rotates it, trigger scales it, and an info panel appears with name, period, excavation site and description. Release returns it to its stand. |
| **Change the environment** | The pump wheel in the entrance hall. Turning it drives a single global `_Wetness` value that simultaneously controls fog, water plane height, material appearance, ambient light and audio filtering across the whole museum. |
| **Select objects** | The gift shop by the exit. Pick up replicas from the shelves, drop them in the basket, the basket lists what you have and the counter shows the total. |

---

## Team

| Name | Role |
|---|---|
| SHIHAN JIE ([Jie-123sh](https://github.com/Jie-123sh)) | ① Navigation Gallery · XR rig, grab framework, repair station |
| _to be filled_ | ② Cargo Hold · building shell, lighting, wetness shader |
| _to be filled_ | ③ Captain's Quarters · UI, audio |
| _to be filled_ | ④ Crew Quarters · entrance hall, gift shop, build & docs |

---

## Tech stack

| Component | Version |
|---|---|
| Unity | 2022.3.62f3c1 |
| Render pipeline | Built-in (custom wetness shader) |
| XR Interaction Toolkit | 2.5.4 |
| OpenXR Plugin | 1.10.0 |
| XR Plug-in Management | 4.4.0 |
| Input System | 1.7.0 |
| Target device | Meta Quest (Android / ARM64) |

---

## Getting started

1. `git clone` this repository, then **`git lfs install`** — without it, models come down as 130-byte pointer files and Unity shows nothing.
2. Open the project folder in Unity 2022.3.62f3c1.
3. Open `Assets/_Project/Scenes/Main.unity`.
4. Press Play.

Full setup, including the three XR settings that must be checked by hand, is in **[SETUP.md](SETUP.md)**.

> The OpenXR **Oculus Touch Controller Profile** is easy to miss. Skip it and the headset renders fine but the controllers do nothing, with no error in the console.

---

## Repository layout

```
Assets/
  _Project/
    Art/          # A_Navigation · B_Cargo · C_Captain · D_Crew · Shader
    Audio/        # ambience and one-shots
    Materials/    # all materials use the shared wetness shader
    Prefabs/      # exhibit prefabs
    Rooms/        # one prefab per chamber
    Scenes/       # Main.unity
    Scripts/      # Core · Environment · Interaction · Locomotion · UI
    Resources/    # WetnessProfile and Palette scriptable objects
```

---

## Documentation

| File | What it covers |
|---|---|
| [SETUP.md](SETUP.md) | One-time project configuration and known pitfalls |
| [SOURCES.md](SOURCES.md) | Every external asset with author, link and licence |
| [详细制作计划.md](../详细制作计划.md) | Detailed production plan: room coordinates, water levels, interactions, schedule |
| [03_Submission/README.md](../03_Submission/README.md) | Submission requirements mapped to the marking rubric |

---

## Status

Work in progress — Week 15 of 17. Project skeleton, XR packages, environment state system and inspection framework are in place. Rooms and exhibits are being built.

---

## Sources

All third-party assets are listed in [SOURCES.md](SOURCES.md). No AI-generated models or code are used in this project.
