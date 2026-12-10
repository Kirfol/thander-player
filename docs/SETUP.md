# Setup and build

[Русская версия](SETUP.ru.md) · [Project overview](../README.md)

## Requirements

- Windows x64 with .NET Framework 4.8.
- A compatible local GTA VI Xbox Series build and a compatible Windows runtime with its required libraries.
- A writable folder for preferences, caches and logs.

<a name="runtime-layout"></a>
## Runtime layout

Extract **Thander-Player-0.4.0-windows-x64.zip**, then use this folder layout for the runtime.

    Thander Player/
    ├── thander player.exe
    ├── LICENSE.txt
    └── bin/
        ├── thander-runtime.exe
        └── runtime libraries, in their supplied folders

The launcher also detects **thander-runtime.exe** beside **thander player.exe** when the standard **bin/** copy is absent. Keep the runtime's accompanying files in the layout provided with that runtime. The launcher expects the runtime to support **run <exe> --execute** and **warm-cache**. The in-game F10 menu requires a runtime with the matching menu implementation.

## First launch

1. Open **thander player.exe**. If no game path is configured, the launcher searches local drives in the background. It identifies this build by **game_scarlett_master.exe** and the title manifest.
2. Under **Settings**, use **Find game** to search again or **Choose EXE** to select the file manually. The search can be canceled.
3. In **Settings**, choose the resolution and frame rate limit. Set the controller prompts in **Library**. Open **Graphics** to edit the graphics profile.
4. Select **Play**. With a supported runtime, **F10** opens **Graphics**, **Performance**, **Experimental** and **Interface**. Switch tabs using **Tab**, **L1/R1** or **LB/RB**. Select **Performance** to pin the live monitor.
5. Change the language under **Settings → More → Language** or **F10 → Interface**. The shared preference controls the launcher and its overlay. The base game's language is controlled by the game.

## Moving the package

Copy the entire folder to carry over settings. Paths within that folder are relative. If the game is installed elsewhere, use **Choose EXE** after moving it to another path. Local files include **launcher.ini**, **options.ini**, **bindings.ini** and the **data/**, **cache/** and **logs/** directories.

## Troubleshooting

| What you see | What to check |
| --- | --- |
| Runtime is missing | Confirm the filename and placement shown in [Runtime layout](#runtime-layout). |
| Game executable required | Use **Find game** or **Choose EXE** and confirm the game has its accompanying files and manifest. |
| Play returns immediately | Open **Log → Launcher** and note the exit code. Check **Game** and **Command output** for details. |
| A graphics option has no effect | Check your game build, runtime, GPU and vendor libraries. The experimental section depends on the game build. |
| F10 does nothing | Confirm that the supplied runtime supports the Thander in-game menu. |

## Build from source

Install Visual Studio 2022 Build Tools with the .NET desktop build workload and the .NET Framework 4.8 developer pack. Run the following command from a Developer Command Prompt at the repository root.

    msbuild src\ThanderPlayer.csproj /p:Configuration=Release

The launcher EXE is written to **src/bin/Release/thander player.exe**. The repository builds the launcher. Build and distribute the compatibility runtime under its own project and notices.
