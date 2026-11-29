// A short moving picture of one boss finisher on the web demo (F2 시안, 2026-11-29, Docs/BossFinishers.md 7): the
// game's clock is slowed (timescale) while frames are taken as fast as the page allows, and each frame is shown for
// the game time it covered, so the GIF plays at the game's own speed. A phone still in the middle of the wind-up too.
//   node DevTools/WebPlaytest/clip.js [--boss lava_titan] [--attack fire_rain] [--seconds 4.4] [--scale 0.125]
//     [--width 640] [--fps 15] [--name titan] [--out DIR] [--url URL] [--wait [SHA]] [--still] [--phase 2]
//   --phase 2: the boss is hurt into its second phase first (F3: a second phase finisher with that phase's boosts).
//   node DevTools/WebPlaytest/clip.js --side LEFT.gif RIGHT.gif OUT.gif   (two side by side, "원래" | "시안" over them)
'use strict';
const fs = require('fs');
const path = require('path');
const { execFileSync } = require('child_process');
const { chromium } = require('playwright');
const { createRun, Profiles, open, waitForCommit, LaunchArgs } = require('./lib');

const args = process.argv.slice(2);
const option = (name, fallback) => {
  const i = args.indexOf(name);
  return i >= 0 && i + 1 < args.length && !args[i + 1].startsWith('--') ? args[i + 1] : fallback;
};
const url = option('--url', 'https://learc6910.github.io/pray-to/').replace(/\/?$/, '/');
const boss = option('--boss', 'lava_titan');
const attack = option('--attack', 'fire_rain');
const seconds = Number(option('--seconds', '4.4'));
const scale = Number(option('--scale', '0.125'));
const width = Number(option('--width', '640'));
const fps = Number(option('--fps', '15'));
const name = option('--name', 'titan');
const out = path.resolve(option('--out', 'clip-out'));
const phase = Number(option('--phase', '1'));

const ffmpeg = list => execFileSync('ffmpeg', ['-y', '-loglevel', 'error', ...list], { stdio: 'inherit' });

// Frames (files with the game time each starts at) into one GIF, each shown for the game time to the next.
function makeGif(frames, file) {
  const list = path.join(out, `${name}-frames.txt`);
  const lines = [];
  for (let i = 0; i < frames.length; i++) {
    const next = i + 1 < frames.length ? frames[i + 1].at : frames[i].at + 1 / fps;
    lines.push(`file '${frames[i].file}'`, `duration ${Math.max(0.02, next - frames[i].at).toFixed(3)}`);
  }
  lines.push(`file '${frames[frames.length - 1].file}'`);
  fs.writeFileSync(list, lines.join('\n') + '\n');
  ffmpeg(['-f', 'concat', '-safe', '0', '-i', list, '-vf',
    `fps=${fps},scale=${width}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=128:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle`,
    '-loop', '0', file]);
}

// Two GIFs side by side with a small label over each.
function sideBySide(left, right, file) {
  const font = ['/usr/share/fonts/truetype/wqy/wqy-zenhei.ttc', '/usr/share/fonts/truetype/nanum/NanumGothicBold.ttf']
    .find(f => fs.existsSync(f));
  const label = text => font ? `,drawtext=fontfile=${font}:text='${text}':fontcolor=white:fontsize=18:box=1:boxcolor=black@0.6:boxborderw=5:x=8:y=6` : '';
  ffmpeg(['-i', left, '-i', right, '-filter_complex',
    `[0:v]fps=${fps},scale=${width / 2}:-1${label('원래')}[l];[1:v]fps=${fps},scale=${width / 2}:-1${label('시안')}[r];` +
    `[l][r]hstack=inputs=2:shortest=1,split[a][b];[a]palettegen=max_colors=128:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=4:diff_mode=rectangle`,
    '-loop', '0', file]);
}

async function into(game) {
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send(`heal; goto boss ${boss}`);
  await game.until(t => (t.entrance || '') !== '' || (t.banner || '') !== '', 8000, game.texts);
  await game.wait(4500);
  await game.send('heal; clear');
  await game.wait(1200);
  if (phase === 2) {
    await game.send(`heal; boss ${boss} hurt 0.36`);
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(3000);
    await game.send('heal; clear');
    await game.wait(600);
  }
}

async function main() {
  if (args[0] === '--side') return sideBySide(args[1], args[2], args[3]);
  fs.mkdirSync(out, { recursive: true });
  const waitAt = args.indexOf('--wait');
  if (waitAt >= 0) {
    const sha = option('--wait', null) || execFileSync('git', ['rev-parse', 'HEAD']).toString().trim();
    await waitForCommit(url, sha);
  }
  const run = createRun(out);
  const browser = await chromium.launch({ args: LaunchArgs });
  try {
    const game = await open(browser, run, Profiles.pc, url);
    await into(game);
    const frames = [];
    const dir = path.join(out, `${name}-frames`);
    fs.mkdirSync(dir, { recursive: true });
    // The first frame at full speed, then the clock slowed: game time is real time at that share from there.
    const first = path.join(dir, '0000.jpg');
    await game.page.screenshot({ path: first, type: 'jpeg', quality: 85 });
    frames.push({ file: first, at: 0 });
    await game.send(`timescale ${scale}`);
    const start = Date.now();
    const now = () => 1 / fps + (Date.now() - start) / 1000 * scale;
    let used = false;
    while (now() < seconds) {
      if (!used && now() > 0.25) {
        await game.send(`heal; boss ${boss} use ${attack}`);
        used = true;
      }
      const at = now();
      const file = path.join(dir, `${String(frames.length).padStart(4, '0')}.jpg`);
      await game.page.screenshot({ path: file, type: 'jpeg', quality: 85 });
      frames.push({ file, at });
      if (frames.length % 20 === 0) await game.send('heal');
    }
    await game.send('timescale 1');
    const s = await game.state();
    console.log(`frames ${frames.length}, released ${s.finisherReleases}`);
    makeGif(frames, path.join(out, `${name}.gif`));
    await game.context.close();
    if (args.includes('--still')) {
      const phone = await open(browser, run, Profiles.phone, url);
      await into(phone);
      await phone.send(`heal; timescale ${scale}; boss ${boss} use ${attack}`);
      // Into the second half of the wind-up (1.4 s titan's at an eighth: about 7 s).
      await phone.wait(6500);
      await phone.page.screenshot({ path: path.join(out, `${name}-phone.jpg`), type: 'jpeg', quality: 80 });
      await phone.send('timescale 1');
      await phone.context.close();
    }
    for (const e of run.errors) console.log('error: ' + e);
  } finally {
    await browser.close();
  }
}

main().catch(e => {
  console.error(e);
  process.exit(1);
});
