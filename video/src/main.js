import * as THREE from 'three';
import analysis from '@analysis/analysis.json';
import { startPreview, loadSong } from './player.js';
import { Music } from './core/music.js';
import { Director } from './director.js';

// Two modes, same Director:
//   preview (default)  — plays the song, renders whatever audio.currentTime is
//   ?render            — no UI; exposes window.renderFrame(frame) for scripts/render.mjs
//
// URL params: ?render  ?w=1920&h=1080  ?t=<seconds> (start position)
//             ?quality=0.5 (fewer terrain vertices / particles, for phones and slow GPUs)

const params = new URLSearchParams(location.search);
const RENDER = params.has('render');
const MOBILE = matchMedia('(pointer: coarse)').matches || Math.min(screen.width, screen.height) < 600;
const music = new Music(analysis);
const canvas = document.getElementById('c');
const $ = (id) => document.getElementById(id);

// Preview defaults: 360p on phones, 540p on desktop (the final render is always set explicitly).
const defaultRes = RENDER ? '1920x1080' : MOBILE ? '640x360' : '960x540';
const [W, H] = (params.has('w') ? `${params.get('w')}x${params.get('h')}` : defaultRes).split('x').map(Number);
const quality = +(params.get('quality') ?? (MOBILE && !RENDER ? 0.5 : 1));

const song = RENDER ? null : loadSong();
let director;
try {
  const renderer = new THREE.WebGLRenderer({ canvas, antialias: !MOBILE, preserveDrawingBuffer: RENDER, powerPreference: 'high-performance' });
  renderer.setPixelRatio(1);
  renderer.setSize(W, H, false);
  director = new Director({ renderer, music, width: W, height: H, quality });
  await director.init();
  const gl = renderer.getContext();
  const dbg = gl.getExtension('WEBGL_debug_renderer_info');
  window.glRenderer = dbg ? gl.getParameter(dbg.UNMASKED_RENDERER_WEBGL) : 'unknown';
} catch (e) {
  $('loadmsg').textContent = `Film konnte nicht geladen werden. Bitte WebGL 2 aktivieren oder einen aktuellen Browser verwenden. (${e.message})`;
  throw e;
}
window.director = director;
window.music = music;

if (RENDER) {
  document.body.classList.add('render');
  // Render one frame and return it as a data URL (JPEG unless png requested).
  // ?mb=N averages N sub-frames per frame (motion blur, 180° shutter)
  const mb = +(params.get('mb') ?? 1);
  window.renderFrame = (frame, type = 'image/jpeg', q = 0.95) => {
    director.renderFrame(frame / music.fps, { samples: mb });
    return canvas.toDataURL(type, q);
  };
  window.__ready = true;
} else {
  startPreview({ director, music, canvas, song, params });
}
