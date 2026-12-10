# Thander Player

[Русская версия](README.ru.md) · [Setup and build guide](docs/SETUP.md)

**Thander Player** is a portable Windows launcher by **shadow bird** for a locally installed, compatible GTA VI Xbox Series build. It discovers game files, keeps launch settings in one place, and starts the game through a separately supplied compatible runtime.

![Thander Player library with game status, launch settings and the Play button](docs/library.png)

## Features

- Background game discovery on local drives, with manual EXE selection.
- Resolution and FPS settings, plus DualSense, Xbox and keyboard prompt options.
- Graphics profiles for DLSS, FSR, frame generation, Reflex and texture detail. Available effects depend on the runtime, hardware and game build.
- Russian and English interface. A compatible Thander runtime also uses this preference in its **F10** menu.
- Shader cache preparation and a launch log with exit codes.

## Quick start

1. Download **Thander-Player-0.4.0-windows-x64.zip** from the release and extract it to a writable folder.
2. Place a compatible runtime and its required libraries in the package layout described in the [setup guide](docs/SETUP.md#runtime-layout).
3. Open **thander player.exe**. If discovery finds no compatible build, open **Settings** and choose your game EXE.
4. Select **Play**. For the in-game graphics settings and performance monitor, press **F10** in a runtime that supports this menu.

The release asset contains the launcher, its embedded artwork and the launcher license. Supply your own compatible game files and runtime. Thander Player is an independent community project.

[Installation, troubleshooting and building from source](docs/SETUP.md)

## License and credits

The launcher is released under [GPL-3.0-or-later](LICENSE.txt). Launcher interface and branding by **shadow bird**. The original cover illustration was generated with ImageGen. The separately distributed runtime and any vendor libraries have their own notices and metadata.
