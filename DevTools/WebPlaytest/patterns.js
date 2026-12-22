// Each attack of a boss as a GIF at its real speed, from the web demo itself (the owner, 2026-12-22, "각 패턴도 gif로"):
// the warning, the blow, and the player getting out of it, with a mark over the player that is red in danger and green
// where it is safe, and a line saying what to do. The clock is slowed while it is pictured and each picture is shown for
// the game time it took; the player is walked by real keys.
//
//   node DevTools/WebPlaytest/patterns.js --boss hero_kyle [--only thrust,flash] [--wait [commit]] [--url <page>]
//        [--out <folder>] [--width 560] [--fps 14] [--scale 0.125] [--colors 96]
'use strict';

const { execFileSync } = require('child_process');
const fs = require('fs');
const path = require('path');
const { chromium } = require('playwright');
const { createRun, Profiles, open, waitForCommit, LaunchArgs } = require('./lib');

const args = process.argv.slice(2);
const option = (name, fallback) => {
  const at = args.indexOf(name);
  return at >= 0 && at + 1 < args.length && !args[at + 1].startsWith('--') ? args[at + 1] : fallback;
};
const url = option('--url', 'https://learc6910.github.io/pray-to/');
const boss = option('--boss', 'hero_kyle');
const only = option('--only', '').split(',').filter(Boolean);
const out = path.resolve(option('--out', path.join(__dirname, 'out', 'patterns')));
const width = Number(option('--width', '560'));
const fps = Number(option('--fps', '14'));
const scale = Number(option('--scale', '0.125'));
const colors = option('--colors', '96');
// The part of the 1280 x 720 page that is kept: the player's surroundings without the bars at its edges.
const View = { x: 190, y: 30, width: 900, height: 660 };

// A boss: how to stand before it awake, how to bring it to a phase, and its attacks. An attack's `move` is what the
// player does a moment after the warning: 'out' the nearest way out of every warning, 'green' to the green ground,
// 'stay' nothing. `react` that moment, `wind` the warning's seconds, `seconds` how long the GIF is, `say` its line.
const Bosses = {
  hero_kyle: {
    enter: async game => {
      const id = 'hero_kyle';
      for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
      await game.toWorldList({ name: 'patterns', newCharacter: true });
      await game.press('시험장');
      await game.press('시험장 들어가기');
      await game.until(r => r.playing && r.testground, 45000);
      await game.wait(1200);
      await game.send('test undying on; test hits hide');
      await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; clock 12; bosses wake; heal; clear; goto arena ${id}`);
      await game.wait(2000);
      await game.send(`boss ${id} echoes; clock 5; heal`);
      await game.until(t => t.gimmickStep === 1 && t.gimmickThings === 4, 6000, game.state);
      for (const n of [1, 2, 3, 4]) {
        await game.send('heal; goto gimmick 1');
        await game.wait(400);
        await game.send('attack on 0 1');
        await game.until(t => t.gimmickThings === 4 - n || !/hero_kyle:[^ ]*:Dormant/.test(t.bosses || ''), 9000, game.state);
        await game.send('attack off');
      }
      await game.until(t => /hero_kyle:[^ ]*:(Approach|Recover|Telegraph|Strike)/.test(t.bosses || ''), 12000, game.state);
    },
    phase: { 2: 0.35, 3: 0.26 },
    attacks: [
      { id: 'thrust', name: '곧은 찌르기', from: 1, wind: 0.7, seconds: 2.0, move: 'out', say: '줄 옆으로 비킨다' },
      { id: 'cuts', name: '두 번 베기', from: 1, wind: 0.7, seconds: 2.8, move: 'out', say: '부채꼴 밖으로 물러난다. 두 번 온다' },
      { id: 'noto', name: '받아 베기', from: 1, wind: 1.6, seconds: 2.6, move: 'stay', say: '발밑 고리가 있는 동안 때리지 않는다' },
      { id: 'noto', file: 'noto_hit', name: '받아 베기', from: 1, wind: 1.6, seconds: 2.6, move: 'stay', strike: 0.8, say: '고리가 있을 때 때리면 되받아친다' },
      { id: 'read', name: '읽고 베기', from: 1, wind: 0.9, seconds: 2.2, move: 'out', roll: true, react: 0.45, say: '구른 끝자리를 벤다. 구른 뒤 한 번 더 비킨다' },
      { id: 'echo_general', name: '메아리: 불화살', from: 2, wind: 1.3, seconds: 3.4, move: 'out', say: '띠와 띠 사이로 옮긴다' },
      { id: 'echo_samurai', name: '메아리: 거합', from: 2, wind: 0.9, seconds: 2.2, move: 'out', say: '넓은 부채꼴 밖으로 물러난다' },
      { id: 'echo_knight', name: '메아리: 망치', from: 2, wind: 1.5, seconds: 2.8, move: 'out', say: '앞을 비우고 옆으로 돈다' },
      { id: 'echo_titan', name: '메아리: 균열', from: 2, wind: 1.6, seconds: 3.0, move: 'out', say: '십자와 십자 사이에 선다' },
      { id: 'echo_void', name: '메아리: 되감기', from: 2, wind: 1.2, seconds: 2.4, move: 'out', before: 'thrust', say: '방금 맞은 자리에 또 떨어진다. 떠난다' },
      { id: 'flash', name: '필살기: 용사의 일섬', from: 2, wind: 2.0, seconds: 3.6, move: 'green', react: 0.5, say: '허수아비 뒤 초록 자리에 숨는다' },
      { id: 'thrust', file: 'shade', name: '검은 잔상', from: 3, wind: 0.7, seconds: 2.4, move: 'out', say: '같은 자리를 잔상이 한 번 더 찌른다. 돌아오지 않는다' },
      { id: 'last_day', name: '필살기: 마왕성의 마지막 날', from: 3, wind: 2.4, seconds: 7.0, move: 'green', react: 0.5, say: '일곱 칼이 모두 비켜 가는 초록 자리에 선다' },
    ],
  },
};

const ffmpeg = list => execFileSync('ffmpeg', ['-y', '-loglevel', 'error', ...list], { stdio: 'inherit' });

function makeGif(frames, file) {
  const list = file.replace(/\.gif$/, '.txt');
  const lines = [];
  frames.forEach((f, i) => {
    const next = i + 1 < frames.length ? frames[i + 1].at : f.at + 0.6;
    lines.push(`file '${f.file}'`, `duration ${Math.max(0.01, next - f.at).toFixed(3)}`);
  });
  lines.push(`file '${frames[frames.length - 1].file}'`);
  fs.writeFileSync(list, lines.join('\n') + '\n');
  ffmpeg(['-f', 'concat', '-safe', '0', '-i', list, '-vf',
    `fps=${fps},scale=${width}:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=${colors}:stats_mode=diff[p];[b][p]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle`,
    '-loop', '0', file]);
  fs.rmSync(list);
}

// The mark over the player and the two lines of words, laid over the page.
const overlay = (page, o) => page.evaluate(({ o, View }) => {
  let box = document.getElementById('pattern-note');
  if (!o) return box && box.remove();
  if (!box) {
    box = document.createElement('div');
    box.id = 'pattern-note';
    box.style.cssText = 'position:fixed;inset:0;pointer-events:none;z-index:99999;font:700 24px "Noto Sans CJK KR","NanumGothic","WenQuanYi Zen Hei",sans-serif;color:#fff';
    box.innerHTML = '<div id="pn-me" style="position:absolute;transform:translate(-50%,-100%);text-align:center;line-height:1;text-shadow:0 0 4px #000,0 0 4px #000"></div>'
      + `<div id="pn-top" style="position:absolute;left:${View.x}px;top:${View.y}px;width:${View.width}px;box-sizing:border-box;padding:9px 14px;background:rgba(12,14,24,.86);display:flex;justify-content:space-between"></div>`
      + `<div id="pn-say" style="position:absolute;left:${View.x}px;top:${View.y + View.height - 48}px;width:${View.width}px;height:48px;box-sizing:border-box;padding:10px 14px;background:rgba(12,14,24,.86)"></div>`;
    document.body.appendChild(box);
  }
  const [x, y] = o.me.split(',').map(Number);
  const canvas = document.querySelector('canvas').getBoundingClientRect();
  const me = document.getElementById('pn-me');
  me.style.left = `${canvas.left + x * canvas.width}px`;
  me.style.top = `${canvas.top + y * canvas.height - 62 / o.view}px`;
  me.style.color = o.danger ? '#ff5a4d' : '#5dff8b';
  me.innerHTML = '나<br><span style="font-size:20px">▼</span>';
  document.getElementById('pn-top').innerHTML = `<span>${o.name}</span><span style="color:${o.stageColor}">${o.stage}</span>`;
  document.getElementById('pn-say').textContent = o.say;
}, { o, View });

const down = new Set();
async function keys(page, x, y) {
  const want = new Set();
  if (x > 0.12) want.add('d');
  if (x < -0.12) want.add('a');
  if (y > 0.12) want.add('w');
  if (y < -0.12) want.add('s');
  for (const k of [...down]) if (!want.has(k)) { await page.keyboard.up(k); down.delete(k); }
  for (const k of want) if (!down.has(k)) { await page.keyboard.down(k); down.add(k); }
}

const pair = text => (text ? text.split(',').map(Number) : null);

async function clip(game, a, file) {
  const dir = path.join(out, 'frames');
  fs.rmSync(dir, { recursive: true, force: true });
  fs.mkdirSync(dir, { recursive: true });
  const quiet = () => game.until(t => !t.warningSign && !t.hazards && new RegExp(`${boss}:[^ ]*:Approach`).test(t.bosses || ''), 20000, game.state);
  await game.send(`heal; clear; goto boss ${boss}`);
  await game.wait(900);
  await quiet();
  if (a.before) {
    await game.send(`heal; boss ${boss} use ${a.before}`);
    await game.wait(1100);
  }
  await game.send(`heal; timescale ${scale}`);
  const start = Date.now();
  const now = () => (Date.now() - start) / 1000 * scale;
  const frames = [];
  let used = -1, rolled = false, struck = false, safeSeen = false, inDanger = 0, mostDanger = 0;
  while (now() < a.seconds + 0.2) {
    if (a.roll && !rolled && now() > 0.05) {
      rolled = true;
      await keys(game.page, 1, 0);
      await game.send('roll');
    }
    if (used < 0 && now() > (a.roll ? 0.3 : 0.12)) {
      await keys(game.page, 0, 0);
      await game.send(`boss ${boss} use ${a.id}`);
      used = now();
    }
    const s = await game.state();
    const since = used < 0 ? -1 : now() - used;
    if (a.strike && !struck && since > a.strike) {
      struck = true;
      await game.send(`boss ${boss} strike`);
    }
    const green = pair(s.safeAt);
    const sheltered = a.move === 'green' && green && Math.hypot(green[0], green[1]) < 0.7;
    if (sheltered) safeSeen = true;
    // The game's own answer; green ground is safe whatever stroke is drawn over it.
    const danger = s.danger !== undefined && s.danger !== null && !sheltered;
    if (since >= (a.react || 0.3)) {
      if (a.move === 'green' && green) await keys(game.page, sheltered ? 0 : green[0], sheltered ? 0 : green[1]);
      else if (a.move === 'out' && danger) await keys(game.page, ...pair(s.danger));
      else await keys(game.page, 0, 0);
    }
    if (danger && since > a.wind) mostDanger = Math.max(mostDanger, ++inDanger);
    else inDanger = 0;
    const landed = since > a.wind + (a.strike ? -1 : 0) && (!a.strike || struck);
    const stage = since < 0 ? ['', '#fff'] : landed ? ['터짐', '#ff8a4d'] : [`경고 ${Math.max(0, a.wind - since).toFixed(1)}초`, '#ffd75a'];
    await overlay(game.page, { me: s.me, view: s.viewScale || 1, danger, name: a.name, stage: stage[0], stageColor: stage[1], say: a.say });
    const at = now();
    const shot = path.join(dir, `${String(frames.length).padStart(4, '0')}.jpg`);
    await game.page.screenshot({ path: shot, type: 'jpeg', quality: 88, clip: View });
    frames.push({ file: shot, at });
  }
  await keys(game.page, 0, 0);
  await game.send('timescale 1; heal');
  await overlay(game.page, null);
  makeGif(frames, path.join(out, file));
  fs.rmSync(dir, { recursive: true, force: true });
  const size = (fs.statSync(path.join(out, file)).size / 1048576).toFixed(2);
  console.log(`${file}: ${frames.length} pictures, ${size} MB${a.move === 'green' ? `, sheltered ${safeSeen}` : ''}, pictures in danger after the warning ${mostDanger}`);
}

async function main() {
  const plan = Bosses[boss];
  if (!plan) throw new Error(`no plan for '${boss}' (${Object.keys(Bosses).join(', ')})`);
  fs.mkdirSync(out, { recursive: true });
  if (args.includes('--wait')) await waitForCommit(url, option('--wait', null) || execFileSync('git', ['rev-parse', 'HEAD']).toString().trim());
  const run = createRun(out);
  const browser = await chromium.launch({ args: LaunchArgs });
  try {
    const game = await open(browser, run, Profiles.pc, url);
    await plan.enter(game);
    let phase = 1;
    for (const a of plan.attacks) {
      const name = a.file || a.id;
      if (only.length && !only.includes(name)) continue;
      while (phase < a.from) {
        phase++;
        await game.send(`heal; clear; boss ${boss} hurt ${plan.phase[phase]}`);
        await game.wait(3500);
      }
      try {
        await clip(game, a, `pattern_${name}.gif`);
      } catch (e) {
        console.log(`failed ${name}: ${e.message}`);
        await game.send('timescale 1; heal');
      }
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
