# Dark Cloud Enhanced Mod

[![CI](https://img.shields.io/github/actions/workflow/status/Gundorada-Workshop/DarkCloud-Enhanced/ci.yml?branch=main&label=build)](https://github.com/Gundorada-Workshop/DarkCloud-Enhanced/actions/workflows/ci.yml)

Enhanced Mod is a fan-made community project that brings new features and QoL changes to Dark Cloud. It runs as an external executable alongside [PCSX2](https://pcsx2.net/).

For the full feature list and changelog, see [FEATURES.md](FEATURES.md) and [CHANGELOG.md](CHANGELOG.md).

You can download ready-to-use builds from the [Releases](https://github.com/Gundorada-Workshop/DarkCloud-Enhanced/releases) page. **To run Enhanced Mod, you need PCSX2 (v1.60 or v1.7+) and a legal copy of Dark Cloud (NTSC-U or PAL).**

The mod is primarily built for Windows, with a Linux compatibility layer that reads the native PCSX2 executable's ELF exports to locate EE RAM (`EEmem`). PAL support is handled automatically at runtime, and Flatpak/Snap PCSX2 builds are supported.

## Project layout

```
.
├── src/DarkCloud.App.WinForms/    # Main C# WinForms mod
├── native/pcsx2_offsetreader/     # Windows helper DLL (Visual C++)
├── tests/                         # PAL port and Linux smoke tests
├── DarkCloud-Enhanced.sln         # Top-level Visual Studio solution
├── Directory.Build.props          # Shared MSBuild properties
├── global.json                    # .NET SDK pinning
└── .editorconfig                  # Coding style rules
```

## Building

### Windows

Open `DarkCloud-Enhanced.sln` in Visual Studio 2019+ (or use the .NET SDK / MSBuild) and build the **Release** configuration for the **x64** platform. This builds both the mod and the `pcsx2_offsetreader.dll` helper.

```powershell
msbuild -restore "DarkCloud-Enhanced.sln" /p:Configuration=Release /p:Platform=x64
```

Output is written to `src/DarkCloud.App.WinForms/bin/Release/net8.0-windows/`.

### Linux

Install the .NET 8 SDK (or newer), the Mono runtime, `gcc`, and `python3`, then build with `dotnet`:

```bash
dotnet build "src/DarkCloud.App.WinForms/DarkCloud.App.WinForms.csproj" -c Release
```

## Running

The mod discovers the PCSX2 process by name (`pcsx2`, `pcsx2-qt`, or the Flatpak app ID `net.pcsx2.PCSX2`) and reads the `EEmem` exported symbol from the PCSX2 ELF.

On Windows, start the built `DarkCloud.App.WinForms` executable:

```powershell
src/DarkCloud.App.WinForms/bin/Release/net8.0-windows/DarkCloud.App.WinForms.exe
```

### Memory access permissions (Linux testing)

Reading and writing PCSX2 memory through `/proc/PID/mem` requires `PTRACE_MODE_ATTACH`. On systems with `kernel.yama.ptrace_scope = 1` (the default on Ubuntu), a process may only access its descendants. The Linux smoke test and integration tests use this path; if you run them against a real PCSX2 process, you may need:

```bash
# Less secure, but simplest for a normal desktop
sudo sysctl kernel.yama.ptrace_scope=0
```

### Flatpak PCSX2

Flatpak builds are supported. The mod tries `/proc/PID/exe` first and falls back through `/proc/PID/root/<exe-path>` and `/proc/PID/root/<path-from-maps>` to read the ELF inside the sandbox.

## Setup: installing the PNACH cheat file

Most mod features are driven by a PCSX2 cheat patch that ships with the mod. Copy the file matching your game region from the mod's `Resources/PNACH/` output folder into your PCSX2 `cheats` folder and enable cheats in PCSX2 (`Settings -> Emulation -> Enable Cheats`):

- NTSC-U (`SCUS-97111`, CRC `A5C05C78`): `A5C05C78.pnach`
- PAL (`SCES-50295`, CRC `0BAA8DD8`): `SCES-50295_0BAA8DD8.pnach`

If the patch is missing or cheats are disabled, the mod detects it and reports "PNACH disabled".

## Options and graphics enhancements

The mod window has an **Options** panel (enabled once the game is detected) with the following toggles. Options are stored in the save file itself, so they travel with each save:

- **Improved graphics** - a patch bundle by kozarovv/asasega: increased NPC draw distance, higher LOD distance, medium shadow lock, depth-of-field removal, and a no-interlacing hack. This is *experimental*: the PCSX2 wiki notes the NPC draw distance patch can corrupt textures, and removing depth of field deliberately changes the look of distant scenery. If you dislike the result, toggle it off; the original rendering is restored.
- **Widescreen 16:9** - the same widescreen patch the official [pcsx2_patches](https://github.com/PCSX2/pcsx2_patches) database ships, but toggleable in-game. Set PCSX2's aspect ratio to 16:9 (or enable PCSX2's own widescreen patch, which does it for you) for correct proportions. **Do not enable both the mod toggle and PCSX2's built-in widescreen patch at the same time** - while the mod option is off, its patch actively restores the original projection and fights the built-in one. Pick one; the mod toggle is the more convenient option.
- **Disable low weapon HP beeping** - silences the weapon-about-to-break warning beeps.
- **Disable battle music** - keeps the ambient track instead of switching to battle music.
- **Mute all music** - applies after changing area.
- **Disable character attack voices** - mutes attack grunts and voice lines.

### HD textures

PCSX2 supports native texture replacement, so HD texture packs work independently of the mod: extract a pack into PCSX2's `textures` folder so the files end up in `textures/<game serial>/replacements/` (serial `SCUS-97111` for NTSC-U Dark Cloud), enable `Settings -> Graphics -> Texture Replacement -> Load Textures`, and set texture filtering to `Bilinear (Forced)` for best results.

The only complete pack we know of is [Dark Cloud HD 4k by 1vierock](https://www.vierockhd.com/ps2/dark-cloud-hd) (~1.5 GB):

- It is officially **paid**, sold through the author's ko-fi page. We have no affiliation with it and cannot vouch for it.
- Unofficial re-uploaded copies circulate freely, for example in the archive.org collection [ps2-hd-apr-15-2023](https://archive.org/details/ps2-hd-apr-15-2023) (file `1vierock PS2 HD Texture Packs/Dark Cloud HD PS2 1vierock/SCUS-97111(Darkcloud).7z`). Note these mirrors may not be the latest version and their contents are unverified - scan before use.
- The pack targets the NTSC-U serial. PAL users can try renaming the texture folder to their serial (`SCES-50295`); textures shared between regions should apply, while region-specific ones will not be covered.
- Some texture packs were built against older PCSX2 versions whose texture hashing has since changed, so individual textures may fail to load on current PCSX2. If that happens, check which PCSX2 version the pack recommends.
- The older Topaz-Reality pack sometimes mentioned in forum posts was never complete and was built for a long-obsolete texture-replacement plugin, so it is not usable with modern PCSX2.

### PCSX2 rendering settings

Mod-independent settings worth knowing about:

- **Internal resolution** upscaling (`Settings -> Graphics -> Rendering`) is the single biggest visual improvement on modern displays.
- **No-Interlacing patches**: PCSX2 ships a built-in no-interlace patch for Dark Cloud. The mod's "Improved graphics" bundle already includes an equivalent hack, so you do not need both.
- **Post-processing shaders**: PCSX2 removed external shader support in late 2022. CRT and scanline-style shaders currently require external tools such as ReShade; RetroArch-style shader presets may return once PCSX2's draft librashader integration lands.

## Verification

### PAL port verification

`tests/pal/test_pal.py` performs static checks on the PAL `.pnach`, `RegionAddresses.cs`, and the extracted ELF/symbol data. Point `DCEX` at the directory containing `ntsc.elf`, `pal.elf`, `ntsc_syms.txt`, and `pal_syms.txt`:

```bash
cd tests/pal
DCEX=/path/to/dc_extract python3 verify_pal.py
```

### Linux smoke test

`tests/linux_smoke/run.sh` builds a tiny fake PIE PCSX2 process and verifies the ELF `EEmem` discovery and `/proc/PID/mem` read path end-to-end:

```bash
cd tests/linux_smoke
./run.sh
```

## Continuous Integration

The GitHub Actions workflow `.github/workflows/ci.yml` runs on every push and pull request:

- **Windows:** MSBuild Release/x64 build and artifact upload.
- **Linux:** .NET SDK Release build, `python3 tests/pal/test_pal.py`, and `tests/linux_smoke/run.sh`.

`.github/workflows/release.yml` runs on `v*` tags and creates the release zips from the build artifacts.

## License and legal

This project does not contain or distribute the game itself. Enhanced Mod is only an external program; you must own a legal copy of Dark Cloud to use it. See [LICENSE](LICENSE) for the project license.
