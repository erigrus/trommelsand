// Keep each transition inside its excerpt, with the original sound.
const {execFileSync} = require('node:child_process')
const fs = require('node:fs')
const input = 'out/Trommelsand.mp4'
const output = 'out/review.mp4'
const fps = 25
const sections = [
  [0, 19, 'Dawn and windblown title'],
  [22, 27.2, 'Footfalls and weight transfer'],
  [31.12, 35.72, 'Ridge from above'],
  [89, 96.6, 'Through the ribs and out on the snare'],
  [124, 133.6, 'Knee flexion, plant and first strikes'],
  [138, 143.6, 'Overhead rings and hammer'],
  [176, 182.4, 'Sunset across the cut'],
  [197.2, 203.4, 'Approach and breach'],
  [276, 285.72, 'Moonlit ridge, break and return'],
  [307.4, 319.6, 'Continuous dive, last waves and dawn']
]
if (!fs.existsSync(input)) throw Error('Run the full render first.')
const args = ['-v', 'error', '-xerror', '-y']
const filters = []
let frames = 0
for (const [i, [start, end, label]] of sections.entries()) {
  const count = Math.round((end - start) * fps)
  const duration = count / fps
  console.log((frames / fps).toFixed(2), 's  ', label, '  original', start, 's')
  args.push('-threads', '2', '-ss', String(start), '-t', String(duration), '-i', input)
  filters.push(`[${i}:v]trim=end_frame=${count},setpts=PTS-STARTPTS[v${i}]`)
  filters.push(`[${i}:a]atrim=duration=${duration},asetpts=PTS-STARTPTS,afade=in:d=0.018,afade=out:st=${(duration-.018).toFixed(3)}:d=0.018[a${i}]`)
  frames += count
}
filters.push(sections.map((_, i) => `[v${i}][a${i}]`).join('') + `concat=n=${sections.length}:v=1:a=1[v][a]`)
execFileSync('ffmpeg', [...args, '-filter_complex', filters.join(';'), '-map', '[v]', '-map', '[a]',
  '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '16', '-pix_fmt', 'yuv420p',
  '-c:a', 'aac', '-b:a', '256k', '-movflags', '+faststart', output], {stdio: 'inherit'})
const actual = Number(execFileSync('ffprobe', ['-v', 'error', '-select_streams', 'v:0',
  '-show_entries', 'stream=nb_frames', '-of', 'csv=p=0', output]))
if (actual !== frames) throw Error(`Expected ${frames} frames, got ${actual}`)
console.log(output, frames, 'frames', frames / fps, 'seconds')
