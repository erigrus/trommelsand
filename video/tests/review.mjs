// Browser regressions for the defects found during the video review.
// CHROME_PATH=/usr/bin/chromium npm test -- --swiftshader
import assert from 'node:assert/strict';
import { windTrack } from '../src/core/wind.js';
import { Music } from '../src/core/music.js';
import { openApp, parseArgs } from '../scripts/lib.mjs';
const sampleMusic = new Music({fps:25,duration:1,curves:{test:[0,1,0]},beats:[],bars:[],sections:[],tempo_regions:[],events:{},hits:{}});
assert.equal(sampleMusic.curve('test', 0.02), 0.5, 'interpolate the first curve interval');
const wind = windTrack({ frames: 5000, fps: 25, curve: (_, t) => t > 180 ? 1 : 0 }, t => t);
assert.ok(wind(180.04).offset[0] - wind(180).offset[0] < 0.53, 'wind speed changes cannot teleport grains');
const args = parseArgs();
const app = await openApp({ w: 320, h: 180, quality: 0.5, swiftshader: !!args.swiftshader });
const errors = [];
app.page.on('pageerror', e => errors.push(e.message));
try {
  const result = await app.page.evaluate(async () => {
    const d = window.director, m = window.music;
    const { U } = await import('/src/world/shared.js');
    const { duneHeight } = await import('/src/world/terrain-fn.js');
    const originalWorld = d.applyWorld.bind(d), originalRender = d.post.render.bind(d.post);
    let ctx;
    d.applyWorld = (c, look) => { ctx = c; originalWorld(c, look); };
    // Inspect world state without spending GPU time on each timeline query.
    d.post.render = () => {};
    const moving = [], nonfinite = [];
    let checked = 0, cameraError = 0;
    for (const shot of d.shots) {
      const t = (shot.start + shot.end) / 2;
      d.render(t);
      const h = m.recentHits('kick', t, 3).at(-1);
      const a = h && ctx.rings?.(h);
      const numbers = [...d.camera.position, ...d.camera.quaternion, ...(ctx.walker ? Object.values(ctx.walker).filter(v => typeof v === 'number') : [])];
      if (!numbers.every(Number.isFinite)) nonfinite.push(shot.id);
      cameraError = Math.max(cameraError, U.uCamPos.value.distanceTo(d.camera.position));
      d.render(t + 0.12);
      const b = h && ctx.rings?.(h);
      if (a && b) { checked++; if (Math.hypot(a[0] - b[0], a[1] - b[1]) > 1e-6) moving.push(shot.id); }
    }
    // Review notes: exercise cut boundaries and actual rendered geometry.
    const { doubleHit, stormHits } = await import('/src/core/accents.js');
    const check = (v, msg) => { if (!v) throw new Error(msg); };
    const shot = id => d.shots.find(s => s.id === id);
    for (const id of ['06b', '06e', '08b']) {
      d.render(shot(id).start + 0.6);
      check(!d.pour.points.visible, id + ' has no airborne pour');
    }
    for (const id of ['06d', '06e', '06f', '06g']) {
      const t = shot(id).start;
      d.render(t - 0.001);
      const old = ctx.feet;
      d.render(t + 0.001);
      check(old.length && old.every(f => ctx.feet.some(g => f.every((v, j) => v === g[j]))), id + ' keeps the trail');
    }
    const distances = [];
    for (let i = 0; i <= 20; i++) {
      d.render(shot('07b').start + i * 0.25);
      distances.push(ctx.walker.z);
    }
    const step = distances[1] - distances[0];
    check(step < 0 && distances.every((z, i) => Math.abs(z - distances[0] - i * step) < 1e-6), 'stable basin pace');
    for (const hit of [...doubleHit, ...stormHits]) {
      const frame = Math.ceil(hit * m.fps);
      d.render(frame / m.fps);
      check(hit < 180 ? ctx.shake > 0.7 : ctx.post.flash > 0.28, 'missing attack at ' + hit);
    }
    const { Raycaster, Vector3 } = await import('/tests/geometry.mjs');
    const ray = new Raycaster();
    const foot = new Vector3();
    let contacts = 0;
    for (const id of ['14d', '15c', '15d']) {
      const s = shot(id);
      for (let i = 0; i < 13; i++) {
        d.render(s.start + (s.end - s.start) * i / 13);
        const { x, y, z } = ctx.walker;
        const chest = new Vector3(x, y + 1, z);
        const ndc = chest.clone().project(d.camera);
        check(Math.abs(ndc.x) < 0.96 && Math.abs(ndc.y) < 0.96 && ndc.z < 1, id + ' framing');
        ray.set(d.camera.position, chest.clone().sub(d.camera.position).normalize());
        const first = ray.intersectObject(d.worm.mesh)[0];
        check(!first || first.distance > d.camera.position.distanceTo(chest), id + ' occluded at ' + ctx.t);
        if (!d.rigged) continue;
        const { body, boots } = d.rigged;
        let low = Infinity;
        for (const v of boots) {
          body.getVertexPosition(v, foot).applyMatrix4(body.matrixWorld);
          if (foot.y < low) { low = foot.y; ray.ray.origin.copy(foot); }
        }
        ray.ray.origin.y += 1;
        ray.ray.direction.set(0, -1, 0);
        const plate = ray.intersectObject(d.worm.mesh)[0];
        check(plate && Math.abs(plate.point.y - low) < 0.035, id + ' boot contact at ' + ctx.t);
        contacts++;
      }
    }
    const hole = shot('18');
    let last = -Infinity;
    for (let i = 0; i <= 10; i++) {
      d.render(hole.start + i * (hole.end - hole.start) / 11);
      const [x, z, depth] = ctx.mounds[0];
      const head = d.worm.mouth.position;
      check(depth < 0 && Math.hypot(head.x - x, head.z - z) < 0.25, 'fixed funnel');
      const tail = ctx.worm.points[0];
      check(-tail.x >= last - 0.5, 'tail advances towards the funnel');
      last = -tail.x;
    }

    // At the final dive frame the complete mesh must have gone below the dunes.
    const dive = d.shots.find(s => s.id === '18');
    d.render(dive.end - 0.001);
    const pos = d.worm.mesh.geometry.attributes.position;
    let aboveSand = -Infinity;
    for (let i = 0; i < pos.count; i += 7) aboveSand = Math.max(aboveSand, pos.getY(i) - duneHeight(pos.getX(i), pos.getZ(i)));
    d.render(217);
    const geometry = d.worm.mesh.geometry;
    const wide = d.pour.uniforms.uBox.value.x;
    d.render(222.61);
    const resetBox = d.pour.uniforms.uBox.value.x;
    const reused = geometry === d.worm.mesh.geometry;
    const moonShots = [260.5, 277.45, 298].map(t => {
      d.render(t);
      return [U.uMoonDir1, U.uMoonDir2].every(moon => {
        const p = moon.value.clone().multiplyScalar(1000).add(d.camera.position).project(d.camera);
        return Math.abs(p.x) < 1 && Math.abs(p.y) < 1 && p.z < 1;
      });
    });
    d.post.render = originalRender;
    const freezes = [];
    for (const [a, b] of d.freezes) {
      d.render(a + 0.01); const first = d.renderer.domElement.toDataURL();
      d.render(Math.min(a + 0.08, b - 0.001));
      freezes.push({ t: a, equal: first === d.renderer.domElement.toDataURL() });
    }
    d.render(222.61);
    const pose = d.renderer.domElement.toDataURL();
    d.render(251.39);
    d.render(222.61);
    const seekEqual = pose === d.renderer.domElement.toDataURL();
    const black = [];
    for (const t of [0, 283.3, m.duration - 0.01]) {
      d.render(t);
      const gl = d.renderer.getContext(), pixels = new Uint8Array(320 * 180 * 4);
      gl.readPixels(0, 0, 320, 180, gl.RGBA, gl.UNSIGNED_BYTE, pixels);
      black.push({ t, max: pixels.reduce((v, p, i) => i % 4 === 3 ? v : Math.max(v, p), 0) });
    }
    d.applyWorld = originalWorld;
    return { contacts, wide, resetBox, reused, moonShots, moving, checked, nonfinite, cameraError, aboveSand, freezes, seekEqual, black, rigged: !!d.rigged };
  });
  console.log(JSON.stringify(result, null, 2));
  assert.equal(result.wide, 720);
  assert.equal(result.resetBox, 160, 'aerial shot does not leak into rider shot');
  assert.ok(result.reused, 'worm geometry is reused across frames');
  assert.ok(result.moonShots.every(Boolean), 'both moons are in frame');
  assert.deepEqual(result.nonfinite, [], 'all 55 shots have finite transforms');
  assert.ok(result.checked >= 25, 'exercise rings across the timeline');
  assert.deepEqual(result.moving, [], 'impact centers stay fixed as waves expand');
  assert.equal(result.cameraError, 0, 'fog uses the final guarded camera');
  assert.ok(result.aboveSand < 0, 'worm fully submerges before the next cut');
  assert.ok(result.freezes.every(f => f.equal), 'hard stops hold identical pixels');
  assert.ok(result.seekEqual, 'seeking away and back preserves the braced pose');
  assert.ok(result.black.every(f => f.max === 0), 'blackouts and fades are fully black');
  assert.deepEqual(errors, []);
  // The procedural fallback must also remain usable without downloaded assets.
  await app.page.route('**/models/**', route => route.abort());
  await app.page.reload();
  await app.page.waitForFunction(() => window.__ready === true);
  const fallback = await app.page.evaluate(() => {
    const d = window.director;
    for (const t of [28, 222.61, 251.39, 310.4]) d.render(t);
    return !d.rigged && [...d.camera.position].every(Number.isFinite);
  });
  assert.ok(fallback, 'procedural walker renders when both model formats are missing');
  console.log('Video review regressions passed (rigged and fallback walkers).');
} finally {
  await app.close();
}
