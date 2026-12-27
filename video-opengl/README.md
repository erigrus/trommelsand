# Trommelsand · OpenGL edition

This version renders locally on Windows. To watch a scene, generate a short clip with
the song and open it in your video player. The [browser edition](../video/) runs separately.

## Requirements

- Windows x64, a GPU with an OpenGL 4.5 compatibility driver, and the .NET 8 SDK with the Windows Desktop runtime
- Node.js, FFmpeg and ffprobe on your PATH. The scripts use only built-in Node modules.
- FFmpeg with AAC and H.264 encoding. The default encoder is NVIDIA NVENC. For CPU encoding,
  set `$env:FILM_ENCODER = "libx264"` in PowerShell before running the video commands.
  OpenGL still draws the frames.

## Watch a scene

Open PowerShell at the repository root. These commands analyze the shared track,
render ten seconds starting at 3:18, and open the clip in the default video player.

```powershell
Set-Location video-opengl
node scripts/analyse.cjs
dotnet run -c Release -- preview 198 10
Invoke-Item .\out\preview.mp4
```

The two preview arguments are **start time** and **duration**, both in seconds.
Use `preview 7 12` to see the opening title settle and disperse before sunrise.
The intro uses a separate [grain pass](shaders/lettering.vert) with a shared
`titleFlight` timing function in [world.glsl](shaders/world.glsl). Run
`dotnet run -c Release -- still 13.4` for the fully settled title.
Use `preview 124 6` for a side view of the knees as the walker approaches the thumper.

For the sand walk, [Stage.cs](src/Stage.cs) groups consecutive kicks less
than 400 ms apart. The foot lands on the first hit of each group, leaving
a print and starting one ring.
A louder follow-up hit or a long roll cannot move the landing or add a step.
Try `preview 120.2 10` to see the last five-hit group at 127.99 s and the
switch to the thumper's independent beat clock.

Try `preview 17 10` for sunrise or `preview 261 12` for the moonlit flight.
Each preview replaces `out/preview.mp4` at 960×540 and 25 fps.

To check the wind direction through the storm, use `preview 232 12`. The camera
turns from the worm's side to a head-on view at 239.1 seconds. To check the
last bass hits and the pause before them, use `preview 309 6`.

The OpenGL cut keeps the camera steady on ordinary kicks and thumper strikes.
Only the first step (0:17.41), the breach (3:20.67) and the return from black
(4:43.64) have a brief lens accent. Adjust these in `LensAccent` in
[Stage.cs](src/Stage.cs) independently of the footfalls and sand waves.

Stay in `video-opengl/` for the remaining commands. Run the analysis again after
changing the song, cut table, or analysis script.

## Render the full film

```powershell
dotnet run -c Release -- render
Invoke-Item .\out\Trommelsand.mp4
```

This writes **1920×1080 at 25 fps** with H.264 video and stereo AAC. Each frame
combines three shutter samples, or five on fast shots. The renderer draws
each sample at 3840×2160 and downsamples it to soften dune edges.
Allow about 1.3 GB for the finished film.
Rendering again replaces the file. Close your player first if it locks the MP4.

To check the completed render, run `node scripts/verify.cjs`. It decodes the video,
compares the frame count with the timeline, checks for unexpected black frames
and reports audio correlation at five points. The 21 frames from 4:42.80 up to the
return at 4:43.64 must be black.

## V7 lighting and camera effects

- [lit.frag](shaders/lit.frag) integrates airborne dust along the view ray. Low
  angles through the dunes pick up more haze and warm light toward the sun.
- [optics.glsl](shaders/optics.glsl) uses scene depth for contact shadows, heat
  shimmer over distant sand (29–166 s) and selective focus. `focusAt` uses the
  camera target on selected close shots. `grade` blends color settings over
  song time for dawn, noon, sunset, the storm and night.
- [post.frag](shaders/post.frag) adds warm halation around bright areas.
  The horizontal flare in `anamorphic` is limited to selected shots and uses
  the visible solar disc from [sky.frag](shaders/sky.frag). Both the mountains
  and foreground geometry mask the disc. The final title ink is composited
  after the lens effects.
- [GL.cs](src/GL.cs) sets the shutter duration to 45% of a frame, or 60% during
  fast travel. Each sample updates the camera, geometry and particles. Samples
  stay inside the current frame to preserve cuts and the black pause.

## Review the revised shots

After rendering, run the following commands in `video-opengl/` to make a local
highlight reel with sound. The script uses FFmpeg's libx264 encoder and prints
the start time of each excerpt alongside its position in the full film.

```powershell
node scripts/review.cjs
Invoke-Item .\out\review.mp4
```

For a side-by-side comparison, save the previous full render under a separate
name before rendering again. Both inputs must use the same timeline at 25 fps.
For example, to review just the walking shots against a saved V7 render, run
these commands after rendering the new version.

```powershell
node scripts/review.cjs --steps .\out\Trommelsand-v7.mp4
Invoke-Item .\out\compare.mp4
```

This uses FFmpeg's `drawtext` filter and Segoe UI Semibold on Windows. The left
panel shows the saved render and the right panel shows the current render.
Each panel preserves the full framing at 1280×720. The sound comes from the
current render. Omit `--steps` for the standard 13 excerpts, or run
`node scripts/review.cjs --steps` for four full-HD excerpts of the current walk.

For a quicker check before the full render, use any one of these commands.
Run `node scripts/analyse.cjs` first to pick up the earlier cut to the thumper.

| Command after `dotnet run -c Release --` | What to look for |
|---|---|
| `preview 0 19` and `preview 22 14` | Dawn, windblown opening title, curving crest and foot placement |
| `preview 41 5` and `preview 50 5` | Sunlight, distant layers of dust and heat shimmer |
| `preview 89 8` | The cut on the snare at 91.96 s and the gust through the ribs |
| `preview 128 16` | The first thumper strike and the rings viewed from above |
| `preview 176 7` | A gradual sunset through the change of camera |
| `preview 197 7` | Walker and thumper in the foreground as the worm surfaces |
| `preview 276 10` | Curved moonlit ridge, full blackout and one returning wave |
| `preview 307 13` | One continuous rise over the funnel into the last rings, followed by dawn |

The OpenGL renderer uses the 58 storyboard entries as timing markers. Sections 18
and 19 share a continuous camera path from 302.12 to 314.60 s. The edit starts
07c at 129.12 s so the first impact can land at 129.462 s. The hammer and waves
share the same 105 BPM beat timestamps until the mechanism stops at 166 s.
Within 14a the camera cuts from the climb to the wide ride at 205.48 s.

Keep the crest curves in `Path` and `Ridge` in [Stage.cs](src/Stage.cs) aligned
with `ground` in [world.glsl](shaders/world.glsl) when editing the terrain.

[The particle shader](shaders/dust.vert) reconstructs the source at the instant
each grain leaves the sand. The moving mound uses recent terrain heights, the
breach uses the intersection of the rising lip and the sinking dune, and the
wake follows both sides of the curved body. Each wave has its own seeds.
Sampling by song time makes a short preview reproducible without a warm-up.

## Inspect individual frames

```powershell
dotnet run -c Release -- still 13.5 202.8 296
Invoke-Item .\out\still001.jpg
```

Supply one or more times in seconds. Stills are numbered in argument order starting
at `still001.jpg`. Stills use a single sample. Previews use two shutter
samples per frame.

## Source layout

| Path | Purpose |
|---|---|
| [src/Stage.cs](src/Stage.cs) | Cameras, impact timing and shot selection in the order of the 58 [storyboard cuts](../docs/02-storyboard.md) |
| [src/Geometry.cs](src/Geometry.cs) | Animated walker, cloak, thumper, skeleton and worm |
| [src/GL.cs](src/GL.cs) | Command line, Windows OpenGL context, drawing passes, titles and FFmpeg export |
| [shaders/](shaders/) | Terrain, sky, lighting, particles, color and compositing |
| [scripts/](scripts/) | Analysis of the [shared recording](../audio/trommelsand.mp3) and checks for the completed film |
| `out/` | Local timing data, previews, stills and full render. Git ignores this directory and the .NET build directories. |
