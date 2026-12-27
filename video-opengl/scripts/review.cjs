// Keep each transition inside its excerpt, with the original sound.
const {execFileSync} = require('node:child_process')
const fs = require('node:fs')
const input = 'out/Trommelsand.mp4'
const steps = process.argv[2] === '--steps'
const previous = process.argv[steps ? 3 : 2]
const output = previous ? 'out/compare.mp4' : 'out/review.mp4'
const fps = 25
const sections = steps ? [
  [16, 26.4, 'First landing and double kicks on the crest'],
  [49, 56, 'Double and triple kicks'],
  [109, 115.4, 'Four-hit rolls across the basin'],
  [120.2, 130.2, 'Last fill, stop and first thumper strike']
] : [
  [9, 18, 'Windblown title'],
  [19, 24, 'Sunrise and footfalls'],
  [41, 46, 'Distant ridges and sunlight'],
  [50, 55, 'Heat shimmer'],
  [89, 95, 'Through the ribs and out on the snare'],
  [126, 132, 'Foot contact and first strikes'],
  [139, 144, 'Hammer in focus'],
  [176, 182, 'Sunset across the cut'],
  [198, 204, 'Approach and breach'],
  [236, 242, 'Storm and turn'],
  [260, 265, 'Moonlight'],
  [281, 286, 'Blackout and return'],
  [312, 319, 'Rings and dawn']
]
if (!fs.existsSync(input)) throw Error('Run the full render first.')
if (previous && !fs.existsSync(previous)) throw Error('Cannot find reference render: ' + previous)
const args = ['-v', 'error', '-xerror', '-y', '-filter_complex_threads', '4', '-i', input]
if (previous) args.push('-i', previous)
const ranges = []
const filters = ['[0:a]asplit=' + sections.length + sections.map((_, i) => `[audio${i}]`).join('')]
let frames = 0
for (const [i, [start, end, label]] of sections.entries()) {
  const count = Math.round((end - start) * fps)
  const duration = count / fps
  console.log((frames / fps).toFixed(2), 's  ', label, '  original', start, 's')
  const first = Math.round(start * fps)
  ranges.push(`between(n,${first},${first+count-1})`)
  filters.push(`[audio${i}]atrim=start=${start}:duration=${duration},asetpts=PTS-STARTPTS,afade=in:d=0.018,afade=out:st=${(duration-.018).toFixed(3)}:d=0.018[a${i}]`)
  frames += count
}
filters.push(sections.map((_, i) => `[a${i}]`).join('') + `concat=n=${sections.length}:v=0:a=1[a]`)
// Both versions use the same frame numbers from the 25 fps master timeline.
// Decode each film once and reset timestamps after removing the gaps.
const select = `select='${ranges.join('+')}',settb=1/${fps},setpts=N`
if (previous) {
  function panel(index, label, name) {
    const font = "fontfile='C\\:/Windows/Fonts/seguisb.ttf'"
    filters.push(`[${index}:v]${select},scale=1280:720:flags=lanczos,pad=1280:788:0:68:color=0x171820,` +
      `drawtext=${font}:text='${label}':fontcolor=0xffe6c1:fontsize=29:x=32:y=(68-text_h)/2[${name}]`)
  }
  panel(1, 'Vorher', 'left')
  panel(0, 'Nachher', 'right')
  filters.push('[left][right]hstack=inputs=2:shortest=1[v]')
} else {
  filters.push(`[0:v]${select}[v]`)
}
execFileSync('ffmpeg', [...args, '-filter_complex', filters.join(';'), '-map', '[v]', '-map', '[a]',
  '-c:v', 'libx264', '-preset', 'veryfast', '-crf', '16', '-pix_fmt', 'yuv420p',
  '-colorspace', 'bt709', '-color_trc', 'bt709', '-color_primaries', 'bt709',
  '-c:a', 'aac', '-b:a', '256k', '-movflags', '+faststart', output], {stdio: 'inherit'})
const actual = Number(execFileSync('ffprobe', ['-v', 'error', '-select_streams', 'v:0',
  '-show_entries', 'stream=nb_frames', '-of', 'csv=p=0', output]))
if (actual !== frames) throw Error(`Expected ${frames} frames, got ${actual}`)
console.log(output, frames, 'frames', frames / fps, 'seconds')
