# Second screening · Motion and continuity

[Play the review](https://erigrus.github.io/trommelsand/review/) · [First screening source](https://github.com/erigrus/trommelsand/tree/0c1b99a)

The song and the boundaries of all 55 cuts stay in place. The browser samples motion on each display refresh as the audio clock advances. The offline render keeps the 25 fps master timeline. For a fresh render on this branch use `npm run render -- --out out/motion` from video/.

## Crossing the skeleton

![Jaw crossing, tracks and exit](img/motion-jaw.jpg)

The teeth share the deformed jaw's centreline and depth. Three staggered rows start inside the bone. The wind moves sand along the ground in 06b and 06e. A single path connects 06c through 06g, including the pause. The last shot follows the boots into open desert. In 07b the walker keeps a steady pace until a smooth stop. Extra kicks excite the sand independently. The 08b telephoto no longer magnifies dust sprites.

## Two hits and the storm

The old storm flashes were keyed to the boundaries of silent gaps. The new cues use selected attacks in the decoded song. The timing check used 24 kHz mono PCM, 40 ms Hann windows at 5 ms intervals and peaks in positive spectral flux. Times in seconds are in `video/src/core/accents.js`.

| Shot | Attacks (seconds) | Action |
|---|---|---|
| 10 | 175.310, 175.640 | Two short camera vibrations |
| 15a | 236.310 | Wall impact on entry |
| 15b | 240.420, 241.100, 241.800 | Main accents around the stops |
| 15c | 244.530, 245.930, 246.600 | Rear and push toward the rider |
| 15d | 247.295, 251.400, 252.080, 252.785 | Return to the rider and the second phrase |

Flashes hold their peak through the first output sample after the attack. The rapid subdivisions between accents stay dark. The first 15a frame is at 236.320 s. Actual browser timing depends on device performance.

![Storm phrase sampled every 120 ms around the first attack in 15b](img/motion-storm.jpg)

The rider bends from the spine and stands on one plate. The rig samples animated boot vertices to plant the lowest sole on the plate in every pose. The storm wall uses the dune fog function at the distance where the view ray hits it.

## Dive

![Head-first entry, trailing body and closing funnel](img/motion-funnel.jpg)

The head leads down a stationary shaft. Each body section traverses the same curve at a fixed distance behind the next. The trailing tip narrows and disappears below the funnel. Its centre also anchors the rings of shot 19.

## Verification

Run the two [browser checks](06-landscape.md#checking-the-build) after downloading the model. The suite also checks the trail across cuts, steady walking speed, individual music cues, a clear sightline to the rider, contact between the animated soles and the worm mesh, and the dive path. Software rendering validates sampled frames and geometry. A physical phone is still needed for a sustained frame-rate measurement.
