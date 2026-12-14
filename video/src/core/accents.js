// Centred spectral-flux peaks in the decoded track (40 ms Hann, 5 ms hop).
// Use selected attacks, not silence boundaries. Secondary hits in the rapid
// fills are left dark so there is time for the eye to recover.
export const doubleHit = [175.310, 175.640];
export const stormHits = [
  236.310, 240.420, 241.100, 241.800, 244.530, 245.930, 246.600,
  247.295, 251.400, 252.080, 252.785,
];

// Let even an attack between two output frames reach peak brightness once.
export function accent(t, hits, fps, decay) {
  let level = 0;
  for (const hit of hits) {
    const age = t - hit;
    if (age >= 0 && age < decay * 6) {
      level = Math.max(level, Math.exp(-Math.max(0, age - 1 / fps) / decay));
    }
  }
  return level;
}
