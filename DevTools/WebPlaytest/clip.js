// A short moving picture of one boss finisher on the web demo (F2 시안, 2026-11-29, Docs/BossFinishers.md 7): the
// game's clock is slowed (timescale) while frames are taken as fast as the page allows, and each frame is shown for
// the game time it covered, so the GIF plays at the game's own speed. A phone still in the middle of the wind-up too.
//   node DevTools/WebPlaytest/clip.js [--boss lava_titan] [--attack fire_rain] [--seconds 4.4] [--scale 0.125]
//     [--width 640] [--fps 15] [--name titan] [--out DIR] [--url URL] [--wait [SHA]] [--still] [--phase 2]
//   node DevTools/WebPlaytest/clip.js --side LEFT.gif RIGHT.gif OUT.gif   (two side by side, "원래" | "시안" over them)
//   --phase 2|3: the boss is hurt into that phase first (66|33 thresholds) and its roar and interlude let pass.
//   --list boss:attack:phase:seconds[:first],...  one GIF each, named <boss>-p<phase>-<attack> (Docs/Screenshots/finisher-gif).
//   --first ATTACK (or the list's fifth part): that attack is used first at full speed and let land, for a finisher
//     that needs another before it (the crown's constellation over the prison's crystals, 2026-11-29).
//   --colors N, --dither none: the GIF's palette (128, bayer), smaller files with fewer colours and no dither.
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
let boss = option('--boss', 'lava_titan');
let attack = option('--attack', 'fire_rain');
let seconds = Number(option('--seconds', '4.4'));
let phase = Number(option('--phase', '1'));
const colors = Number(option('--colors', '128'));
const dither = option('--dither', 'bayer:bayer_scale=4');
const scale = Number(option('--scale', '0.125'));
const width = Number(option('--width', '640'));
const fps = Number(option('--fps', '15'));
let name = option('--name', 'titan');
let firstAttack = option('--first', '');
const out = path.resolve(option('--out', 'clip-out'));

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
    `fps=${fps},scale=${width}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=${colors}:stats_mode=diff[p];[b][p]paletteuse=dither=${dither}:diff_mode=rectangle`,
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
  await game.send('heal 100000; clear');
  await game.wait(1200);
  if (phase > 1) {
    // 66|33: hurt to 60 % or 30 % of its health, then wait out the roar, the blast and any interlude.
    await game.send(`heal 100000; boss ${boss} hurt ${phase === 2 ? 0.4 : 0.7}`);
    await game.wait(1500);
    for (let i = 0; i < 40; i++) {
      const s = await game.state();
      if (!['Roar', 'Interlude', 'Spent', 'Stun'].includes(s.bossState)) break;
      await game.send('heal 100000');
      await game.wait(1000);
    }
    await game.send('heal 100000; clear');
    await game.wait(1500);
    const s = await game.state();
    console.log(`${boss}: phase ${s.bossPhase}, ${s.bossState}`);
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
  const list = option('--list', null);
  if (!list) return clip();
  for (const job of list.split(',')) {
    [boss, attack] = job.split(':');
    phase = Number(job.split(':')[2] || 3);
    seconds = Number(job.split(':')[3] || 5);
    firstAttack = job.split(':')[4] || '';
    name = `${boss}-p${phase}-${attack}`;
    try {
      await clip();
    } catch (e) {
      console.log(`failed ${name}: ${e.message}`);
    }
  }
}

async function clip() {
  const run = createRun(out);
  const browser = await chromium.launch({ args: LaunchArgs });
  try {
    const game = await open(browser, run, Profiles.pc, url);
    await into(game);
    const frames = [];
    const dir = path.join(out, `${name}-frames`);
    fs.mkdirSync(dir, { recursive: true });
    // Between the boss's own attacks, so the one forced is not laid over another already on the ground.
    for (let i = 0; i < 100; i++) {
      const t = await game.state();
      if (t.bossState === 'Approach' && !t.finisherStage) break;
      await game.send('heal 100000');
      await game.wait(150);
    }
    if (firstAttack) {
      await game.send(`heal 100000; boss ${boss} use ${firstAttack}`);
      for (let i = 0; i < 40; i++) {
        await game.wait(150);
        await game.send('heal 100000');
      }
      for (let i = 0; i < 100; i++) {
        if ((await game.state()).bossState === 'Approach') break;
        await game.send('heal 100000');
        await game.wait(150);
      }
    }
    // The web burst over the webs its drops have left on the floor (finisher review 2: they stay until it bursts).
    if (attack === 'web_burst') await game.send(`boss ${boss} webs 5`);
    // The storm brand over a floor of puddles (finisher review 3: they seep up to twelve; five of them are struck).
    if (attack === 'storm_brand') await game.send(`boss ${boss} puddles 8`);
    // The procession is thrown by the wraith's heralds too (finisher review B): three stand first.
    if (attack === 'procession') await game.send(`boss ${boss} heralds 3`);
    // The first frame at full speed, then the clock slowed: game time is real time at that share from there.
    const opening = path.join(dir, '0000.jpg');
    await game.page.screenshot({ path: opening, type: 'jpeg', quality: 85 });
    frames.push({ file: opening, at: 0 });
    await game.send(`timescale ${scale}`);
    const start = Date.now();
    const now = () => 1 / fps + (Date.now() - start) / 1000 * scale;
    let used = false;
    while (now() < seconds) {
      if (!used && now() > 0.1) {
        await game.send(`heal 100000; boss ${boss} use ${attack}`);
        used = true;
      }
      const at = now();
      const file = path.join(dir, `${String(frames.length).padStart(4, '0')}.jpg`);
      await game.page.screenshot({ path: file, type: 'jpeg', quality: 85 });
      frames.push({ file, at });
      await game.send('heal 100000');
    }
    await game.send('timescale 1');
    const s = await game.state();
    console.log(`${name}: frames ${frames.length}, released ${s.finisherReleases}, phase ${s.bossPhase}`);
    makeGif(frames, path.join(out, `${name}.gif`));
    fs.rmSync(dir, { recursive: true, force: true });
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
