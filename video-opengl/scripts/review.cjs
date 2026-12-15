// Extract the fourteen review points from the finished render, with the original sound.
const {execFileSync} = require('node:child_process')
const fs = require('node:fs')
const input = 'out/Trommelsand.mp4'
const output = 'out/review.mp4'
const fps = 25
const sections = [
  [16, 19.2, 'First step'],
  [87.4, 91, 'Stop among the ribs'],
  [107.12, 110.8, 'Reverse angle'],
  [126.6, 132, 'Footfalls, plant and retreat'],
  [186.44, 190, 'Moving dune'],
  [199, 215, 'Breach, climb and frontal wake'],
  [230.4, 235.6, 'Turn before the storm'],
  [273, 281, 'Moonlit circle'],
  [282.6, 285.72, 'Return from black'],
  [301.2, 309.6, 'Funnel and tail']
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
