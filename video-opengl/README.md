# Trommelsand · OpenGL edition

This version renders locally on Windows. To watch a scene, generate a short clip with
the song and open it in your video player. The [browser edition](../video/) runs separately.

## Requirements

- Windows x64, a GPU with an OpenGL 4.5 compatibility driver, and the .NET 8 SDK with the Windows Desktop runtime
- Node.js and FFmpeg on your PATH. The scripts use only built-in Node modules.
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
combines two shutter samples. The renderer draws each sample at 3840×2160
and downsamples it to soften dune edges. Allow about 1.3 GB for the finished film.
Rendering again replaces the file. Close your player first if it locks the MP4.

To check the completed render, run `node scripts/verify.cjs`. It decodes the video,
compares the frame count with the timeline, checks for unexpected black frames
and reports audio correlation at five points. The ten black frames at 4:43.2 are intentional.

## Inspect individual frames

```powershell
dotnet run -c Release -- still 13.5 202.8 296
Invoke-Item .\out\still001.jpg
```

Supply one or more times in seconds. Stills are numbered in argument order starting
at `still001.jpg`. Previews and stills use one shutter sample per frame.

## Source layout

| Path | Purpose |
|---|---|
| [src/Stage.cs](src/Stage.cs) | Cameras, impact timing and shot selection in the order of the 58 [storyboard cuts](../docs/02-storyboard.md) |
| [src/Geometry.cs](src/Geometry.cs) | Animated walker, cloak, thumper, skeleton and worm |
| [src/GL.cs](src/GL.cs) | Command line, Windows OpenGL context, drawing passes, titles and FFmpeg export |
| [shaders/](shaders/) | Terrain, sky, lighting, particles, color and compositing |
| [scripts/](scripts/) | Analysis of the [shared recording](../audio/trommelsand.mp3) and checks for the completed film |
| `out/` | Local timing data, previews, stills and full render. Git ignores this directory and the .NET build directories. |
