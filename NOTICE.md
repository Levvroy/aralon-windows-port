# Notice

## The game

*Aralon: Sword and Shadow* and its code, art, music, text, and name belong to Crescent Moon Games and their respective owners. This project is unofficial and has no connection to them.

- The repository contains no APK, OBB, game assemblies, assets, or saves.
- The images in `docs/images/`, including the banner and GIFs, are recordings of the running port and show the game's art. They are here to document the port and are not covered by the MIT License.
- `patches/` contains short byte sequences from the game that are used to find the right place to patch.
- `game/lang/id.txt` contains short interface labels and their Indonesian translation.
- Do not share builds. A build contains the whole game.
- In-app purchases stay unavailable. Nothing here unlocks paid content or bypasses a licence check.

Rights holders can open an issue to ask for changes or removal.

## Third-party software

| Component | Licence | In this repository |
|---|---|---|
| [ReShade](https://reshade.me) 6.9.1 | BSD 3-Clause | no, you download it; licence text in `game/LICENSE-ReShade.txt` |
| `ReShade.fxh` from [reshade-shaders](https://github.com/crosire/reshade-shaders) | CC0 1.0 | yes |
| Unity 4.0.1f2 and the Mono.Cecil copy it includes | see their licences | no, comes with your Unity installation |
| dnfile, texture2ddecoder, Pillow | see each project | no, installed with pip |
| ffmpeg | LGPL or GPL, depending on the build | no, installed separately |
