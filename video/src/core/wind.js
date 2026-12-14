// Integrate on the analysis grid once. Multiplying the *current* speed by
// elapsed song time makes a 1 m/s change jump 180 metres three minutes in.
export function windTrack(music, sim) {
  const speed = t => 6 + 7 * music.curve('mid', t);
  const x = new Float64Array(music.frames + 1);
  for (let i = 1; i < x.length; i++) {
    const a = (i - 1) / music.fps, b = i / music.fps;
    x[i] = x[i - 1] + (sim(b) - sim(a)) * (speed(a) + speed(b)) / 2;
  }
  return t => {
    const f = Math.max(0, Math.min(music.frames, t * music.fps));
    const i = Math.floor(f);
    const distance = x[i] + (f - i) * (x[Math.ceil(f)] - x[i]);
    return { velocity: [speed(t), 1.5], offset: [distance, 0, sim(t) * 1.5] };
  };
}
