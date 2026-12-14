import audioUrl from '@audio/trommelsand.mp3?url';

const $ = id => document.getElementById(id);
const clock = t => Math.floor(t / 60) + ':' + String(Math.floor(t % 60)).padStart(2, '0');

// Start fetching in parallel with the rig. Local blobs also allow exact seeks
// on static hosts that ignore Range requests.
export async function loadSong() {
  try {
    const response = await fetch(audioUrl);
    if (response.ok) return URL.createObjectURL(await response.blob());
  } catch { /* Let the media element retry directly. */ }
  return audioUrl;
}

export async function startPreview({ director, music, canvas, song, params }) {
  const stage = $('stage'), controls = $('controls'), timeline = $('timeline');
  const shots = $('shots'), res = $('res'), hud = $('hud');
  const audio = new Audio();
  const start = Math.min(music.duration, Math.max(0, Number(params.get('t')) || 0));
  let dirty = true, hideTimer, lastFrame = -1, lastTick, fps = music.fps;
  const message = text => {
    $('loadmsg').textContent = text;
    $('loading').hidden = !text;
  };
  const reveal = () => {
    clearTimeout(hideTimer);
    stage.classList.remove('idle');
    if (!audio.paused) hideTimer = setTimeout(() => {
      if (timeline.matches(':active')) return reveal();
      stage.classList.add('idle');
    }, 2400);
  };
  const enter = () => {
    $('cover').hidden = true;
    controls.hidden = false;
    message('');
    reveal();
  };
  const toggle = async () => {
    if (!audio.paused) return audio.pause();
    enter();
    try { await audio.play(); }
    catch (error) {
      if (error.name !== 'AbortError') message('Wiedergabe fehlgeschlagen. Bitte erneut auf Play tippen.');
    }
  };
  const seek = t => {
    audio.currentTime = Math.max(0, Math.min(music.duration, t));
    dirty = true;
    reveal();
  };
  const stepBar = dir => seek(music.barTime(Math.max(1, music.barAt(audio.currentTime + 0.001).bar + dir)));
  const stepShot = dir => {
    const i = director.shots.indexOf(director.shotAt(audio.currentTime + 0.001));
    const next = director.shots[Math.max(0, Math.min(director.shots.length - 1, i + dir))];
    seek(next.start + 0.001);
  };
  const info = () => {
    hud.hidden = !hud.hidden;
    $('hudBtn').setAttribute('aria-pressed', String(!hud.hidden));
    dirty = true;
  };

  timeline.max = music.duration;
  timeline.oninput = () => seek(timeline.valueAsNumber);
  $('duration').textContent = ' / ' + clock(music.duration);
  for (const shot of director.shots) {
    shots.add(new Option(clock(shot.start) + ' · ' + shot.id + ' — ' + shot.name, shot.id));
    const mark = document.createElement('i');
    mark.style.left = (100 * shot.start / music.duration) + '%';
    $('marks').append(mark);
  }
  shots.onchange = () => seek(director.shots[shots.selectedIndex].start + 0.001);
  res.value = canvas.width + 'x' + canvas.height;
  res.onchange = () => {
    director.setSize(...res.value.split('x').map(Number));
    dirty = true;
    reveal();
  };

  $('start').onclick = $('play').onclick = toggle;
  $('prevBar').onclick = () => stepBar(-1);
  $('nextBar').onclick = () => stepBar(1);
  $('prevShot').onclick = () => stepShot(-1);
  $('nextShot').onclick = () => stepShot(1);
  $('hudBtn').onclick = info;
  $('fs').hidden = !document.fullscreenEnabled;
  $('fs').onclick = async () => {
    try {
      if (document.fullscreenElement) await document.exitFullscreen();
      else {
        await stage.requestFullscreen();
        await screen.orientation?.lock?.('landscape').catch(() => {});
      }
    } catch { message('Vollbild ist in diesem Browser nicht verfügbar.'); }
  };
  document.onfullscreenchange = () => {
    $('fs').setAttribute('aria-pressed', String(!!document.fullscreenElement));
    reveal();
  };
  canvas.onclick = toggle;
  stage.onpointermove = e => { if (e.pointerType === 'mouse') reveal(); };
  controls.onpointerdown = controls.onfocusin = controls.onchange = reveal;
  window.addEventListener('keydown', e => {
    if ($('cover').hidden === false || e.target instanceof HTMLSelectElement || e.altKey || e.ctrlKey || e.metaKey) return;
    if (e.code === 'Space') toggle();
    else if (e.key === 'ArrowRight' || e.key === 'ArrowLeft') {
      const dir = e.key === 'ArrowRight' ? 1 : -1;
      if (e.shiftKey) stepShot(dir); else stepBar(dir);
    } else if (e.key === 'h') info();
    else if (e.key === ',' || e.key === '.') {
      audio.pause();
      seek((Math.round(audio.currentTime * music.fps) + (e.key === '.' ? 1 : -1)) / music.fps);
    } else return;
    e.preventDefault();
    reveal();
  });

  // One render per film frame at most, always driven by the audio clock.
  function loop(now) {
    requestAnimationFrame(loop);
    const t = audio.currentTime;
    const frame = Math.floor(t * music.fps);
    if (!dirty && lastFrame === frame) return;
    dirty = false;
    lastFrame = frame;
    director.render(t);
    const shot = director.shotAt(t);
    if (shots.value !== shot.id || !$('shot').textContent) {
      shots.value = shot.id;
      $('shot').textContent = 'Szene ' + shot.id;
    }
    $('time').textContent = clock(t);
    timeline.value = t;
    $('marks').style.setProperty('--progress', (100 * t / music.duration) + '%');
    if (lastTick && !audio.paused) fps = fps * 0.9 + 100 / Math.max(1, now - lastTick);
    lastTick = now;
    if (!hud.hidden) {
      const bar = music.barAt(t);
      hud.textContent = [
        shot.id + ' · ' + shot.name,
        t.toFixed(2) + ' s · Takt ' + bar.bar + ' · ' + music.bpmAt(t) + ' BPM · ' + (audio.paused ? 'Pause' : fps.toFixed(0) + ' fps'),
        ['kick','snare','hat'].map((k,i) => k + ' ' + music.envelope(k,t,[0.18,0.25,0.12][i]).toFixed(2)).join('  '),
      ].join('\n');
    }
  }

  audio.onplay = audio.onpause = () => {
    stage.classList.toggle('playing', !audio.paused);
    $('play').setAttribute('aria-label', audio.paused ? 'Abspielen' : 'Pause');
    dirty = true;
    lastTick = null;
    reveal();
  };
  audio.onseeked = () => { dirty = true; };
  audio.onended = () => { seek(0); controls.hidden = true; $('cover').hidden = false; };
  audio.onerror = () => {
    if (audio.src.startsWith('blob:')) audio.src = audioUrl;
    else message('Ton konnte nicht geladen werden. Bitte die Seite neu laden.');
  };
  canvas.addEventListener('webglcontextlost', e => {
    e.preventDefault();
    audio.pause();
    message('Grafik unterbrochen. Bitte die Seite neu laden.');
  });
  audio.preload = 'auto';
  // Some mobile browsers defer metadata until a user gesture.
  audio.onloadedmetadata = () => {
    if (start > 0) { enter(); seek(start); }
  };
  audio.src = await song;
  message('');
  $('start').disabled = false;
  requestAnimationFrame(loop);
}
