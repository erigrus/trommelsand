# 04 — Handoff: continue locally

State on 2026-10-12, **v3 (figures + story)**: all 55 cuts are built and locked to the music's bars,
hits and section edges. v3 replaced the walker with a rigged, animated figure in skinned cloth, gave the worm
a detailed skin and mouth, gave part A a story (the first step, the worm skeleton in A3), removed the
Chladni patterns, and made walking and the cameras that follow it smooth. Everything was checked on stills
and frame strips in the cloud container (CPU only). **Nobody has watched it in real time with the song yet:**
that is the first job at home.

![v3, cuts 02a-10](img/v3-contact-1.jpg)
![v3, cuts 11a-20](img/v3-contact-2.jpg)

*v3, middle of every cut (CPU render at 640×360). Earlier passes: [v2](img/v2-contact-1.jpg),
[first pass](img/first-pass-contact.jpg).*

## Review update — 2026-11-16

See [the defect review](05-review.md) for fixes and validation. All 55 cut midpoints were rendered;
wave origins, rider placement, retreat continuity, camera tracking, dive completion and blackouts were
corrected. Browser regressions check frozen pixels, seek determinism, finite transforms and fixed wave
origins. The original per-shot aesthetic ratings below remain provisional until a full viewing with audio.
Delete any existing `video/out/chunks/` before rendering these changes.

## Review update — 2026-12-14

[Landscape review](06-landscape.md) covers the new player and render changes. On this branch, tap **Film starten**. Tap the picture to pause or resume. The scene selector jumps directly to any cut. Use comma / period to inspect individual frames. The info overlay now shows time, shot, tempo, bar, frame rate and percussion levels. Earlier setup notes below describe the previous player.

## Second screening · 14 December 2026

[Motion and continuity notes](07-motion.md) supersede the first screening. Render to a fresh directory with `npm run render -- --out out/motion` so chunks from the earlier review cannot be reused.

## 1. Set up on your PC

Needs: **git**, **Node 20+** (22 tested), **ffmpeg** on PATH (Windows: `winget install Gyan.FFmpeg`;
macOS: `brew install ffmpeg`). Python is only needed to re-run the analysis.

```bash
git clone https://github.com/erigrus/trommelsand.git
cd trommelsand
git checkout review/landscape
cd video
npm install
npx playwright install chromium
npm run models         # downloads the rigged walker into public/models/ (not in git)
npm run dev            # → http://localhost:5173
```

Preview controls: **space** play/pause · **←/→** one bar · **shift+←/→** previous/next shot ·
click or drag the timeline · resolution menu (270p–1080p) · **h** or the Info button toggle the HUD.
There are touch buttons for all of these.
`?t=200` starts at 200 s. `?quality=0.5` gives fewer vertices and particles for weak GPUs.
The HUD shows the shot, the section, live kick/snare/hat envelopes, fps, and the GPU in use.

Renders (all in `video/`):

```bash
npm run still -- --shots                         # one PNG per cut (out/stills/)
npm run cuts                                     # print the cut list (bars, times, names)
npm run render -- --from 17 --to 40 --w 960 --h 540 --mb 1   # quick draft clip with audio (out/)
npm run render                                   # final 1920x1080 with motion blur (--mb 6)
```

**The walker model:** `npm run models` fetches `Soldier.glb` (a Mixamo character from the three.js examples)
into `video/public/models/`. It is git-ignored because Mixamo's terms don't allow redistributing the file
by itself. Without it, everything still runs with the older procedural walker, which looks much cheaper.

Check the `renderer:` line printed by the scripts. It should name your GPU. If it says SwiftShader,
add `--headed`. Delete `out/chunks/` after any visual change, because finished chunks are reused.

### Web preview (phone)

The public video page is hosted at **https://erigrus.github.io/trommelsand/**.
The workflow in `.github/workflows/pages.yml` rebuilds and publishes from `main`; it downloads the walker
model with `npm run models` before `npm run build:web`, so the rigged figure is included.
Repository **Settings → Pages → Source** must remain **GitHub Actions**.

The static build uses relative URLs so scripts, fonts, audio and models load below `/trommelsand/`.
To build locally, run `npm run build:web` in `video/`; the output is `video/dist/`.

## 2. Continue with Claude Code locally

Open the repo folder in Claude Code. It reads `CLAUDE.md` automatically. A good first prompt:

> Read docs/04-handoff.md. Start the dev server and render stills for shots 02–04, then work
> through the to-do list for those shots. Show me the stills before and after.

The agent can view PNG stills, so it can check its own visual work. You check motion and sync in the
browser preview.

## 3. Status per shot

| Shot | Cuts | Time | State | What's left |
|---|---|---|---|---|
| 02 Intro | 02a–d | 0:00–0:17.4 | ◑ | Blue hour, dawn clouds, the figure waiting on a crest while the title forms. Check the title grains in motion |
| 03 Band entry | 03 | 0:17.4–0:22 | ◑ | His first step on the downbeat sends the giant ring. Judge in motion whether the ring reads as it rolls in |
| 04 A1 walker | 04a–d | 0:22–0:38 | ● | Rigged walker, footprints, step rings; camera position and aim both use the smoothed anchor (reviewed 2026-11-16) |
| 05 A2 | 05a–d | 0:38–1:14.6 | ◑ | 05c (slip face) and 05d (skeleton from above, kicks like rain) are strong. 05a flight is plain |
| 06 A3 skeleton | 06a–g | 1:14.6–1:51.2 | ◑ | Ground-level drift, embedded teeth and a continuous trail from 06c through the new tracking shot in 06g |
| 07 A4 noon | 07a–g | 1:51.2–2:27.7 | ● | Steady stride with a smooth stop. Kicks emit rings independently of the stride |
| 08 A5 mound | 08a–b | 2:27.7–2:46 | ◑ | Removed the suspended plume from the long-lens shot |
| 09 Break | 09 | 2:46–2:50.5 | ◑ | Hanging grains plus the push-in. Check in motion |
| 10 B1 drop | 10 | 2:50.5–2:58.7 | ◑ | Orbit with two camera impulses at 175.310 and 175.640 s |
| 11 B2 approach | 11a–e | 2:58.7–3:12.5 | ● | Reframed 11b–e to separate the walker and pole. Three retreat steps across the bass break persist into 11d–13 |
| 12 B3 build | 12 | 3:12.5–3:20.7 | ● | The mound grows against the sun |
| 13 Breach | 13 | 3:20.7 | ● | Wider breach with headroom. Mouth toward the camera: hooked teeth spiralling down a ridged throat, flesh-lined petals |
| 14 B4 ride | 14a–f | 3:20.7–3:56.4 | ◑ | Animated boot soles planted on a fixed plate. Dunes and storm share atmospheric attenuation |
| 15 B5 storm | 15a–d | 3:56.4–4:15.6 | ● | Flashes on measured attacks. Broadside view of rider in 15c |
| 16 Eye | 16a–b | 4:15.6–4:21 | ● | The calm cuts in on the bass drop-out and the moons appear |
| 17 B6 night drum | 17a–e | 4:21–5:02.2 | ◑ | Both moons framed at the crest and on the last flight. In 17b the circling worm doesn't read at night |
| 18 B7 dive | 18 | 5:02.2–5:10.4 | ◑ | Arc-length dive into a fixed funnel. Camera rises above the opening |
| 19 Final hits | 19 | 5:10.4–5:14.6 | ◑ | The funnel closes as the final rings expand |
| 20 Ring-out | 20 | 5:14.6–5:21.4 | ◑ | Title and fade work; fade now covers grain for true black (reviewed 2026-11-16). The figure is very small |

◐ blocked in · ◑ close · ● done

## 4. Cross-cutting to-do

- **Watch it with the song** (`npm run dev`) and note the cuts that feel late or early. Adjust with
  `CUT_LEAD` or per cut in `timeline.js`.
- **GPU performance:** the shaders are much heavier now (shadow march, 60k spindrift particles that each
  evaluate the dunes 5×). If the preview is slow at 1080p, use 540p for previewing. For speed, lower the
  `drift` count in `director.js` and the shadow steps in `terrain.js` first.
- **Render time:** `--mb 6` renders every frame six times. Do a `--mb 1` draft of the whole video first.
- **Phone preview** gets heavy with these shaders. It defaults to 360p with half geometry; 270p is the fallback.
- **Walker:** the cloth is skinned, not simulated. It follows the legs and flutters at the hem, but it
  doesn't collide or swing. Very close shots can show the robe intersecting the legs at full stride.
- **Worm in the far distance:** the skin detail is texture; past ~500 m it's the silhouette that counts.

## 5. Definition of done

Every shot is ● in the table above. A full 1080p render plays in sync start to finish. The process log
in `docs/00-process.md` covers each session. PR merged.
