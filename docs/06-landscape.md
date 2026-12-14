# Landscape review · 14 December 2026

[Watch the review](https://erigrus.github.io/trommelsand/review/) · [Original](https://erigrus.github.io/trommelsand/)

The soundtrack, simulation inputs and 55 cut boundaries use the original analysis. Selected comparisons below use the original at left and the review at right.

![Basin, approach, breach and night flight](img/landscape-comparison.jpg)

| Time | Change |
|---|---|
| 0:12 / 5:18 | Sample the title from a full-size, premultiplied texture even after a resolution change. Smooth out the start of the dissolve. |
| 2:05–2:46 | Add contact shade under the walker, move the thumper down into the sand on impact, keep the cropped tripod out of the macro and give the distant plume enough draw distance. |
| 3:02–3:20 | Separate the walker and pole. The old 11e camera missed the braced figure. Keep the pullback on the same side. |
| 3:20–3:56 | Keep the breach in frame, raise the chase, stabilize the tube surface, and reuse the worm's geometry buffers. Reset the sand draw distance after the aerial shot. |
| 4:18–5:10 | Reduce lunar glare, frame both moons on the last flight, and keep falling sand visible during the dive. |

Wind now accumulates displacement on the analysis grid so a change in speed cannot move a grain by a whole song's worth of travel. Seeking remains deterministic. The mobile path uses fewer shadow samples and worm vertices. The player skips redundant frames and uses the song as its clock.

## Checking the build

From video/ with dependencies and model installed, run:

```sh
npm run build:web
CHROME_PATH=/usr/bin/chromium npm test -- --swiftshader
CHROME_PATH=/usr/bin/chromium node tests/player.mjs
```

The test setup uses software WebGL and emulated touch. It cannot measure sustained mobile GPU performance. This review sampled shots and transitions and did not include a full real-time screening. Regenerate any cached render chunks before making a master.
