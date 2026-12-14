// Run after npm run build:web. Exercise the built page under a Pages-style path.
import assert from 'node:assert/strict';
import { preview } from 'vite';
import { chromium } from 'playwright';

const url = process.env.REVIEW_URL;
const server = url ? null : await preview({ base: '/trommelsand/review/', preview: { host: '127.0.0.1' } });
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH || undefined,
  args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'],
});
try {
  const page = await browser.newPage({ viewport: { width: 844, height: 390 }, isMobile: true, hasTouch: true });
  const errors = [];
  page.on('pageerror', e => errors.push(e.message));
  page.on('console', m => { if (m.type() === 'error') errors.push(m.text()); });
  page.setDefaultTimeout(120000);
  await page.goto((url || server.resolvedUrls.local[0]) + '?w=224&h=126&quality=0.25');
  await page.waitForSelector('#start:enabled');
  console.log('Ready');
  assert.equal(await page.evaluate(() => !!window.director.rigged), true);
  await page.screenshot({path:'out/phone.png'});
  await page.tap('#start');
  await page.waitForSelector('#stage.playing');
  await page.waitForFunction(() => document.getElementById('timeline').valueAsNumber > 0.1);
  await page.waitForSelector('.idle');
  await page.tap('#c');
  await page.waitForSelector('#stage:not(.playing)');
  console.log('Paused via tap');
  await page.selectOption('#res', '480x270');
  await page.selectOption('#shots', '11e');
  await page.waitForFunction(() => document.getElementById('shot').textContent.endsWith('11e'));
  await page.screenshot({path:'out/paused.png'});
  await page.tap('#nextShot');
  await page.waitForFunction(() => document.getElementById('shot').textContent.endsWith('12'));
  await page.tap('#hudBtn');
  assert.ok(await page.isVisible('#hud'));
  for (const [width, height] of [[568,320],[667,375],[844,390],[932,430],[390,844],[1280,720]]) {
    await page.setViewportSize({width,height});
    const layout = await page.evaluate(() => {
      const row = document.querySelector('#row').getBoundingClientRect();
      const c = document.querySelector('#c').getBoundingClientRect();
      return { overflow: document.body.scrollWidth > innerWidth, height: row.height, full: c.width === innerWidth && c.height === innerHeight };
    });
    console.log(width, height, layout);
    assert.ok(!layout.overflow && layout.full && layout.height <= 46);
  }
  assert.deepEqual(errors, []);
} finally {
  await browser.close();
  await server?.close();
}
