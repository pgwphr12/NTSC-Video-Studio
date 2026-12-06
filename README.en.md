# NTSC Video Studio · 0.0.6.1

## VHS templates and film revision · still 0.0.6.1

This revision uses the same version number; install the new Setup manually because version-only update checking cannot distinguish it from the previous 0.0.6.1.

Five built-in VHS looks: clean SP, home LP, reference-style animation, worn EP and dubbed tape. Select and Apply to refresh the preview immediately. The visible, default-enabled VHS-only checkbox disables NTSC and film when applying a template; uncheck to preserve those effects. Audio settings are untouched. Store up to 32 named local user templates, apply or delete them. Restoring preferences never reapplies a template over manual edits.

New processing includes tape-mode luma/chroma bandwidth, causal luma smear, vertical color blending, edge ringing, chroma phase instability, tracking color loss, head-switching noise and optional temporal trailing. Four new controls extend the previous nine; old settings migrate. This is a stylistic simulation, not a measured match to a physical deck. Processing-direction reference: https://github.com/ntsc-rs/ntsc-rs ; no external code or preset was copied.

Film dirt now has per-particle lifetimes and smooth fades instead of a global 12 Hz replacement. Shared coordinate work was reduced. On this PC, 720p median postprocessing time changed from about 15.58ms to 10.63ms; performance varies. Tape/film preview is capped at 960 pixels internally, without changing export resolution.

CLI: --no-ntsc --vhs-template=clean|home|animation|worn|dub. Local user templates are managed in the GUI. Synthetic tests validate continuous film lifetimes, five distinct templates, saved user templates, range/audio exports and real AMD encoding. No reference footage is packaged.


## 0.0.6.1

Independent NTSC, VHS and film toggles: use any combination, or bypass all visual effects. Bypassing NTSC avoids its quantization and processing-resolution reduction; video encoding is still lossy.

VHS has separate controls for overall damage, blur, grain, chroma bleed, horizontal jitter, tracking, dropouts, head switching, vertical instability, random damage frequency and saturation (50 = original saturation). It now uses different luma/chroma bandwidths and coherent subpixel time-base variation with subtle, occasional damage. Events remain random. Film separately adds very small gate weave, black/white dirt and scratches.

The audio tab independently enables bandwidth/sample-rate degradation and audio noise, with strengths. These affect exported original audio, not the still-scene visual preview. No audio is generated for a video without an audio stream. A non-normalizing limiter is added only when audio effects are active.

Export settings accept start/end seconds to three decimal places, or start through end of file. Video/audio are trimmed together and timestamps restart at zero. Invalid ranges are rejected; ranges are not automatically carried to a different input file. Timing can round by approximately one video frame due to sample/frame and encoder boundaries.

Dark UI with four tabs; fixed export action; compatible stored preferences. NVIDIA/AMD choices and update checking remain available. Additional native source remains in native/vhs.cpp; StudioTheme.cs provides the UI theme. verify-effects.py validates eight visual combinations, range content/audio duration, actual GPU/AMD export, audio bandwidth/noise and native tuning/film/blur. Reference footage is analysis-only and not packaged. This is a stylistic approximation, not a physical VHS reconstruction. Successful NVIDIA hardware encoding remains unverified on this AMD-only test PC.

    "NTSC Video Studio.exe" --convert "input.mp4" "clip.mp4" --no-ntsc --vhs --vhs-blur=40 --film --start=10.5 --end=25
    "NTSC Video Studio.exe" --convert "input.mp4" "audio-tape.mp4" --audio-degrade --audio-loss=50 --audio-noise --audio-noise-level=25

--film-strength, --vhs-blur, --audio-loss and --audio-noise-level accept 0..100. GUI provides additional VHS customization. Existing --vhs-strength, --vhs-seed and --encoder=cpu|nvenc|amf remain. Audio filter reference: https://www.ffmpeg.org/ffmpeg-filters.html.


## 0.0.6

Adds AMD AMF H.264 alongside CPU x264 and NVIDIA NVENC, optional randomized VHS tape effects, and GitHub release checking. Direct3D 11 effects remain vendor independent. Effects rendering and encoding are separate choices; no silent CPU fallback is performed on hardware encoder failure. AMF uses CQP; numeric quality is not equivalent to x264 CRF or NVENC CQ.

Enable VHS and refresh the preview: random chroma displacement, horizontal noise/dropouts, tracking bands, head-switching distortion and occasional vertical displacement animate over the selected still scene. Events have randomized times, positions, strength and duration; each new preview/export gets a fresh seed. VHS is off by default (50% strength). VHS postprocessing runs on CPU after either NTSC renderer. The preview does not play the entire source video. Previous settings remain compatible.

A manual button and optional startup check read the latest stable release of https://github.com/pgwphr12/NTSC-Video-Studio. Available updates prompt to open the release page; nothing is automatically installed or executed. Network failure never blocks startup. Disable startup checking in settings if desired.

Run the Windows Setup to install per-user and create a desktop shortcut. No administrator rights are requested. The uninstaller preserves exported videos and user preferences. The installer is unsigned. Full corresponding app/filter source and existing component licenses are included separately. Build the application with build.ps1; build the installer with NSIS 3.11 and installer.nsi. FFmpeg binaries/licenses must be supplied as documented below.

Actual RX 6600 D3D11/AMF output verified. NVIDIA hardware was unavailable: explicit NVENC failure was checked, successful NVIDIA encoding was not reverified. Synthetic inputs validate duration/audio, frame counts, distinct temporal tape frames, seed reproducibility, error preservation and CPU/GPU combinations. This is a tape-style simulation, not a physical VHS circuit reconstruction.

    "NTSC Video Studio.exe" --convert "input.mp4" "output.mp4" --encoder=amf --vhs --vhs-strength=50

Optional --vhs-seed=123 reproduces a tape timeline; omitted/zero generates a fresh seed. Strength accepts 0..100. Encoder accepts cpu/nvenc/amf. New sources: native/vhs.cpp, TapeEffect.cs, UpdateChecker.cs; tests: FeatureTests.cs, verify-vhs.py.

References: [AMD AMF](https://github.com/GPUOpen-LibrariesAndSDKs/AMF/wiki/AMF-Encoder-Settings-and-Tuning-in-FFmpeg), [GitHub releases API](https://docs.github.com/en/rest/releases/releases#get-the-latest-release).

The sections below also document previous features.


Version 0.0.5 adds automatic settings persistence and restoration.

## 0.0.5 export settings

This release is 0.0.5; the previous release was 0.0.4. The window title and executable version also identify 0.0.5.

The export button opens a settings dialog with output resolution (source/480p/720p/1080p/1440p/2160p), FPS (source/23.976/24/25/29.97/30/50/59.94/60/120), compression quality (best/high/balanced/small), and encoder (CPU H.264/NVIDIA NVENC). Cancel starts no encoding.

Resolution limits the long edge to 854/1280/1920/2560/3840 pixels, never enlarges the source, preserves aspect ratio, and rounds to even dimensions. Portrait output is supported. Check the actual dimensions in the dialog for non-16:9 sources. Output resolution is independent of the NTSC effect grid.

Source FPS is the default. An explicit FPS resamples frames by duplication/dropping while preserving playback speed and approximate duration. Every duplicated frame is filtered independently, so converting 30 to 60 FPS retains phase flicker. No motion interpolation is performed. Duration may round by one output frame. VFR sources are converted to constant average FPS when source FPS is selected; individual original frame timestamps are not preserved.

Quality values are 10/14/18/23 (high is the default). CPU uses CRF and NVENC uses VBR-CQ; identical values are not equivalent across encoders. Output is lossy.

The main renderer selector controls NTSC effect computation. The export encoder selector controls H.264 compression independently. CPU effects with NVENC and GPU effects with CPU encoding are supported. Earlier GPU rendering did not enable hardware video encoding. Version 0.0.5 explicitly uses h264_nvenc.

NVENC requires a supported NVIDIA GPU and compatible driver. An actual one-frame initialization check runs at the selected output dimensions/FPS before conversion. Failure reports NVIDIA's error; it never silently falls back to CPU. AMD users can select AMF; Intel users should select CPU encoding; existing Direct3D effect rendering remains available. The effect renderer and NVENC may use different adapters on a multi-GPU system.

Files are named vid/title_NTSC.mp4, then title_NTSC_2.mp4 on collision. Existing _NISC files are not renamed or overwritten. The Korean capture-card preset is now 캡처카드 · 아날로그.

    "NTSC Video Studio.exe" --export "input.mp4" --fps=60 --max-edge=1920 --quality=high --encoder=nvenc
    "NTSC Video Studio.exe" --convert "input.mp4" "output.mp4" 512 --fps=source --quality=balanced --encoder=cpu

--fps accepts source, a positive integer/rational or 23.976/29.97/59.94. --max-edge accepts 0 (source) or 64..8192. --quality accepts best/high/balanced/small or 1..40. --renderer=cpu|gpu selects effects; --encoder=cpu|nvenc|amf selects compression.

NVENC reference: [NVIDIA's official FFmpeg guide](https://docs.nvidia.com/video-technologies/video-codec-sdk/13.1/ffmpeg-with-nvidia-gpu/index.html). source/verify-export.py checks output dimensions, rate/count, quality differences, GPU effects with CPU encoding, and actual NVENC encoding or explicit failure. Hardware verification limitations are recorded in VALIDATION.txt.


A Windows application that applies the Blargg SNES NTSC filter from MesenCE to regular videos. It processes analog color bleeding, edge cross-talk, and phase-dependent artifacts, with a Windows Forms preview and MP4 encoding.

[한국어](README.md)

## Runtime requirements

- Windows 10/11, 64-bit
- .NET Framework 4.8
- `ffmpeg.exe`, `ffprobe.exe`, `ntsc.dll`, and `ntsc.hlsl` in `assets`

Python and Visual Studio are not required to run the application. No ROM or full MesenCE installation is needed. The current interface and messages are in Korean.

## Directory layout

```text
NTSC-Video-Studio/
├─ NTSC Video Studio.exe
├─ NTSC Video Studio.exe.config
├─ README.ko.md
├─ VALIDATION.txt
├─ assets/
│  ├─ ffmpeg.exe
│  ├─ ffprobe.exe
│  ├─ ntsc.dll
│  └─ ntsc.hlsl
├─ licenses/
└─ source/
   ├─ README.md
   ├─ README.en.md
   ├─ Studio.cs
   ├─ build.ps1
   ├─ verify.py
   ├─ verify-whole.py
   ├─ verify-distribution.py
   ├─ verify-gpu.py
   └─ native/
      ├─ bridge.cpp
      ├─ snes_ntsc.cpp
      ├─ snes_ntsc.h
      ├─ snes_ntsc_impl.h
      ├─ snes_ntsc_config.h
      ├─ gpu.cpp
      ├─ gpu.h
      └─ ntsc.hlsl
```

The `vid` directory does not initially exist. Opening a video or generating a preview does not create it. Starting an encode creates it beside the executable.

```text
NTSC-Video-Studio/vid/video_title_NTSC.mp4
```

The filename uses the input name without its extension, followed by `_NTSC.mp4`. Existing files are preserved: subsequent exports use `_NTSC_2.mp4`, `_NTSC_3.mp4`, and so on. `NISC` is the application's output suffix.

Both `assets` and `vid` are resolved relative to the executable, independent of the input location or current working directory. The native DLL is preloaded using its absolute path in `assets`.

## Usage

1. Extract the entire release ZIP and run `NTSC Video Studio.exe`.
2. Select an SDR video with **영상 열기** (Open video).
3. Adjust the style, effect resolution, whole-effect magnification, and sliders.
4. Select **미리보기** (Preview) to inspect phase changes at the selected position. Refresh the preview after changing settings.
5. Select **내보내기 설정 · vid에 저장** (Export settings · Save to vid), choose settings, then start encoding.

Cancellation or failure removes the unfinished temporary video. The created `vid` directory and completed videos remain.

## Source structure

| File | Responsibility |
|---|---|
| `Studio.cs` | Windows Forms, video probing, FFmpeg I/O, frame timing, preview, export, and cancellation |
| `native/bridge.cpp` | Native DLL interface, RGB-to-BGR555 conversion, two-phase processing, edge enhancement, interpolation, and scanlines |
| `native/snes_ntsc*` | Blargg implementation from the supplied MesenCE source. Only the Mesen-specific `pch.h` include was removed from `snes_ntsc.cpp` |
| `build.ps1` | Builds the C++ DLL and C# executable |
| `verify*.py` | Validation using synthetic videos and a separate portable installation |

## Processing pipeline

```text
FFmpeg decoding → working resolution → RGB24 → BGR555
→ two Blargg phases → enhancement of actual phase differences
→ row duplication / optional scanlines → original display dimensions
→ H.264/AAC MP4
```

The renderer selector at the top right offers CPU and GPU modes; CPU is the default. GPU mode runs BGR555 conversion, Blargg lookup evaluation, phase processing, edge enhancement, and scanlines in a Direct3D 11 compute shader. Lookup initialization and frame transfers remain on the CPU. Final H.264 encoding uses the independently selected CPU libx264 or NVIDIA NVENC encoder. It alternates Blargg phases 0 and 1 rather than adding synthetic rainbow stripes. Additional edge enhancement amplifies the difference between the current phase value `c` and the opposite phase value `a`:

```text
c + 1.5 × edge strength × enhancement setting × (c - a)
```

RGB values are clamped to 0–255. This enhancement introduces no new pattern where the phases are identical. The default **캡처카드 · 아날로그** (Capture card · Analog) style takes visual inspiration from the supplied sample. It does not reconstruct a particular capture card's circuitry or decoder exactly.

### Whole-effect magnification

Effect resolution is specified by width, with a default of 512. **Automatic** magnification calculates the entire filter at approximately 512 pixels wide when the selected reference width exceeds 512, then enlarges the result. Color bleeding, edge artifacts, flicker, and scanlines scale together.

Manual magnification divides the reference width by the selected factor. The GUI offers factors from 1× through 32×. A factor of 1 uses the specified effect resolution without magnification. Internal widths are adjusted to `3n+1` for Blargg's processing chunks.

Output dimensions retain the original display size, but detail lost at a lower working resolution is not recovered. BGR555 quantization also limits color precision.

### Frame timing

- By default, preserve the source average frame rate and frame count, including 24/25/30 and 23.976/29.97 fps. No frames are repeated to increase the output to 60 fps.
- Below the 60/59.94 fps clock, alternate phase 0/1 on every source frame to prevent frozen patterns. A complete A→B→A cycle at 30 fps is 15 Hz.
- At or above that clock, retain the existing phase timing. At 120 fps, the phase changes every two frames.
- Variable-frame-rate inputs retain all decoded frames but are saved at a constant average frame rate. Individual original frame timestamps are not preserved, and total duration may be rounded to the output frame interval.

The preview animates the two phases of one selected scene. It is not a full video player.

## Building

Visual Studio 2022 C++ development tools and the C# compiler are required. The script defaults to the Community installation path. Change `$vsBase` in `build.ps1` for another installation.

Run PowerShell from the application root:

```powershell
& .\source\build.ps1
```

The build produces `NTSC Video Studio.exe` in the application root and `assets\ntsc.dll`. The C++ runtime is statically linked. The script does not download or build FFmpeg; its binaries and license files must be supplied separately.

## Command line

Automatic export follows the same `vid` rules as the GUI:

```powershell
& ".\NTSC Video Studio.exe" --export "input.mp4"
```

Developer/test conversion supports an explicit output path and working width:

```powershell
& ".\NTSC Video Studio.exe" --convert "input.mp4" "output.mp4" 512
& ".\NTSC Video Studio.exe" --convert "input.mp4" "output.mp4" 1920 --effect-scale=4
& ".\NTSC Video Studio.exe" --convert "input.mp4" "output.mp4" 7680 --effect-scale=1
```

`--effect-scale=0` selects automatic magnification, `1` disables magnification, and `2–32` selects a manual factor. Specify the width before options, as shown. `--convert` also creates `output.mp4.result.txt`; `--export` and the GUI save only the video. Command-line failures are logged to `last-error.txt` beside the executable.

## Validation

The scripts use only the Python 3 standard library. Run them from the application root:

```powershell
python .\source\verify.py
python .\source\verify-whole.py
python .\source\verify-distribution.py
```

- `verify.py`: conversion, audio, aspect ratio and rotation, phase timing, preview, cancellation, file preservation, and high-resolution export.
- `verify-whole.py`: compares low-resolution and HD results at a common display size and checks color variation and flicker.
- `verify-distribution.py`: checks an unrelated working directory, Korean paths, asset loading, delayed `vid` creation, automatic naming, and duplicate handling.

Results are recorded in `VALIDATION.txt`. If the full-grid 8K check fails because available memory is insufficient, the script reports that limitation and tests 8K output using automatic whole-effect magnification instead.

## Supported scope

- SDR video only; HDR is unsupported.
- Output: MP4, H.264 (CPU CRF 14 by default; quality/encoder selectable), yuv420p, with the first audio track re-encoded as AAC at 192 kbps.
- Pixel aspect ratio, rotation, and audio start offsets are handled. Odd output dimensions are rounded up to even values.
- Input display dimensions are limited to 8192 on either axis. Working grids are limited to 8192 per axis and 33,554,432 total pixels.
- Large intermediate frames omit row duplication and interpolate horizontally before transfer. Outputs above 16,777,216 pixels use encoder settings that reduce memory usage.
- Full-grid 4K/8K processing requires considerable time and memory.
- Variable frame rates become constant frame rates. Additional audio tracks, subtitles, chapters, and interlaced-field preservation are unsupported. Deinterlace interlaced inputs first.

## Credits and licenses

- Application and `bridge.cpp`: GPL-3.0-or-later.
- Blargg `snes_ntsc 0.2.2`: Shay Green, LGPL-2.1-or-later, obtained from the supplied MesenCE source.
- Bundled FFmpeg: Gyan's FFmpeg 9.0.2 essentials build. See `licenses` for build information and license files.

Source code, license files, and the original filter's copyright notices are included in the distribution package.

## CPU / GPU selection

Select CPU or GPU · Direct3D 11 at the top right, then refresh the preview. This choice applies to preview and export. GPU mode requires a real hardware adapter supporting Direct3D feature level 11.0 or higher. It selects the first compatible adapter and shows its name. WARP software rendering is not substituted for hardware, and GPU processing failures are reported rather than silently switching to CPU. GPU speed depends on resolution, transfers, and hardware.

The assets/ntsc.hlsl shader is compiled at runtime using the Windows D3DCompiler. Small CPU/GPU color differences may result from floating-point arithmetic. This selector controls NTSC rendering; the export dialog independently selects CPU or NVIDIA NVENC encoding.

```powershell
& ".\NTSC Video Studio.exe" --export "input.mp4" --renderer=gpu
& ".\NTSC Video Studio.exe" --convert "input.mp4" "output.mp4" 512 --renderer=gpu
python .\source\verify-gpu.py
```

Use --renderer=cpu or omit the option for CPU mode. verify-gpu.py compares actual hardware GPU output against CPU output and checks preview, export, cancellation, and explicit shader errors. It reports unavailability when no compatible hardware is present. The build links d3d11.lib, dxgi.lib, and d3dcompiler.lib and copies native/ntsc.hlsl to assets. The new gpu.cpp/gpu.h backend is GPL-3.0-or-later; the shader evaluator adapts the supplied Blargg macros, with attribution retained.
## Automatic preferences

The application remembers preset/custom effect sliders, effect resolution/scale/strength/scanlines, CPU/GPU rendering, export resolution/FPS/quality/encoder, window size/maximized state, and the last input folder. Custom sliders are restored after the preset. Export changes are saved only after confirming the dialog.

Preferences are stored at `%LOCALAPPDATA%\NTSC-Video-Studio\settings.json`, about 0.5 seconds after changes and on normal exit. Missing/corrupt settings and invalid values fall back to defaults; unavailable GPU rendering falls back to CPU. Close the app and delete this file to reset. Input videos and export jobs are not automatically reopened. Snapshot commands do not read or overwrite user preferences.

From the repository root, `build.ps1` writes to `dist`; use `-OutputDirectory` to choose another location. Run `verify-settings.ps1` to check restart restoration, custom/export values, corrupt settings and write failures without changing user preferences.
