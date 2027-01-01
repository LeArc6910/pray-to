#!/usr/bin/env node
// Plays the web demo in headless Chromium and checks what a person would otherwise check by hand (Docs/Playtest.md):
// it starts a solo game, uses the real keyboard and mouse on a PC-sized screen and real touches (taps, a stick
// dragged) on phone-sized ones, sets scenes up through the game's playtest remote control (Client/Playtest.cs),
// and writes screenshots, the game's own reports and every error the browser saw to an output folder with a
// report.md. The cloud session runs it and looks at the pictures.
//
//   node DevTools/WebPlaytest/playtest.js [--url URL] [--wait [SHA]] [--out DIR] [--profiles pc,phone,phone-wide]
//
//   --wait     first wait (up to 45 minutes) until the page is the given commit (version.txt), by default the newest
//              commit that changes what the web build is made of
//   --profiles which screens to play on (all three by default)
//
// Needs Playwright with Chromium (preinstalled in the cloud container: require('playwright') works anywhere).
// WebGL runs on SwiftShader there, about 20 frames a second.
'use strict';
const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');
const { chromium } = require('playwright');
const { makePilot } = require('./bot');

const args = process.argv.slice(2);
function option(name, fallback) {
  const i = args.indexOf(name);
  if (i < 0) return fallback;
  const next = args[i + 1];
  return next && !next.startsWith('--') ? next : true;
}
const url = option('--url', 'https://learc6910.github.io/pray-to/').replace(/\/?$/, '/');
const out = path.resolve(option('--out', path.join(__dirname, 'out')));
const profiles = String(option('--profiles', 'pc,phone,phone-wide')).split(',');
const wait = option('--wait', false);

const report = [];
const errors = [];
function note(line) {
  report.push(line);
  console.log(line);
}

async function waitForCommit(sha) {
  const deadline = Date.now() + 45 * 60 * 1000;
  for (;;) {
    let deployed = '';
    try {
      deployed = (await (await fetch(url + 'version.txt?' + Date.now())).text()).trim();
    } catch (e) {
      deployed = '';
    }
    if (deployed === sha) return deployed;
    if (Date.now() > deadline) throw new Error(`the page is still ${deployed || 'unknown'}, not ${sha}`);
    console.log(`waiting for ${sha.slice(0, 7)} (the page is ${deployed.slice(0, 7) || 'unknown'})`);
    await new Promise(r => setTimeout(r, 30000));
  }
}

// One browser page with the game loaded, its console collected.
async function open(browser, profile) {
  const context = await browser.newContext(profile.context);
  const page = await context.newPage();
  const logs = [];
  page.on('console', m => {
    const text = m.text();
    if (text.includes('memorysetup')) return;
    logs.push(text);
    if (m.type() === 'error' || /Exception|NullReference|IndexOutOfRange|KeyNotFound/.test(text)) errors.push(`${profile.name}: ${text.split('\n')[0]}`);
  });
  page.on('pageerror', e => errors.push(`${profile.name}: page error ${e.message}`));
  await page.goto(url + '?' + Date.now(), { waitUntil: 'load', timeout: 180000 });
  await page.waitForFunction(() => !!window.unityInstance, null, { timeout: 240000 });
  await page.waitForTimeout(2000);
  return { context, page, logs };
}

// Sends playtest commands and returns the [playtest] lines they answered with.
async function send(game, commands) {
  const mark = game.logs.length;
  await game.page.evaluate(text => window.unityInstance.SendMessage('Game', 'Playtest', text), commands);
  await game.page.waitForTimeout(300);
  // An answer too long for one console line comes in pieces: "[playtest]+" lines join onto the one before (lib.js).
  const lines = [];
  for (let count = -1; count !== game.logs.length; ) {
    count = game.logs.length;
    await game.page.waitForTimeout(40);
  }
  for (const l of game.logs.slice(mark)) {
    const text = l.replace(/\r?\n$/, '');
    if (text.startsWith('[playtest] ')) lines.push(text.slice(11));
    else if (text.startsWith('[playtest]+') && lines.length > 0) lines[lines.length - 1] += text.slice(11);
  }
  for (const line of lines) if (line.startsWith('error')) errors.push(`playtest ${line}`);
  return lines;
}

async function state(game) {
  const lines = await send(game, 'report');
  const line = lines.reverse().find(l => l.startsWith('report '));
  return line ? JSON.parse(line.slice(7)) : {};
}

async function shot(game, profile, name, caption) {
  const file = path.join(out, `${profile.name}-${name}.png`);
  await game.page.screenshot({ path: file });
  note(`- ${caption}: \`${path.basename(file)}\``);
}

// A new character has no class (2026-11-09): given a warrior and a fire mage, so the skill keys have something.
async function startSolo(game) {
  await send(game, 'solo');
  for (let i = 0; i < 40; i++) {
    await game.page.waitForTimeout(500);
    if ((await state(game)).playing) {
      await send(game, 'classes warrior,fire_mage');
      await game.page.waitForTimeout(400);
      return true;
    }
  }
  return false;
}

function check(ok, what) {
  note(`- ${ok ? '통과' : '**실패**'}: ${what}`);
  if (!ok) errors.push(`check failed: ${what}`);
}

// A finger on the screen at (x, y) moved by (dx, dy) over a second, through the DevTools protocol.
async function drag(game, x, y, dx, dy) {
  const cdp = await game.context.newCDPSession(game.page);
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y }] });
  for (let i = 1; i <= 10; i++) {
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: x + (dx * i) / 10, y: y + (dy * i) / 10 }] });
    await game.page.waitForTimeout(100);
  }
  await game.page.waitForTimeout(800);
  await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
}

const Profiles = {
  pc: { name: 'pc', context: { viewport: { width: 1280, height: 720 } } },
  phone: { name: 'phone', context: { viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true } },
  'phone-wide': { name: 'phone-wide', context: { viewport: { width: 844, height: 390 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true } },
};

async function playPc(browser, profile) {
  note(`\n## PC 화면 1280×720 (키보드·마우스)\n`);
  let game = await open(browser, profile);
  await shot(game, profile, 'menu', '메뉴');
  check(await startSolo(game), '혼자 하기가 시작된다');
  await game.page.mouse.move(900, 360);
  await game.page.mouse.click(900, 360);
  await shot(game, profile, 'solo', '혼자 하기 첫 화면(HUD, 마나 막대, 스킬·퀵슬롯)');
  // Difficulty (Docs/Difficulty.md 난이도 고르기): a world started without the page is easy, the host and the screen
  // agree; the playtest command makes it hard (the page itself is sweep.js difficulty).
  const easy = await state(game);
  check(easy.difficulty === 'easy' && easy.clientDifficulty === 'easy', `난이도를 고르지 않은 월드는 쉬움 (${easy.difficulty}, ${easy.clientDifficulty})`);
  await send(game, 'difficulty hard');
  check((await state(game)).difficulty === 'hard', '시험 명령으로 월드 난이도를 어려움으로 바꾼다');
  await send(game, 'difficulty easy');

  const before = await state(game);
  await game.page.keyboard.down('d');
  await game.page.waitForTimeout(1200);
  await game.page.keyboard.up('d');
  const moved = await state(game);
  check(moved.x > before.x + 1, `D 키로 오른쪽으로 걷는다 (x ${before.x} → ${moved.x})`);

  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(600);
  const cast = await state(game);
  check(cast.mana < before.maxMana, `Q 키로 스킬을 쓰면 마나가 준다 (${before.mana} → ${cast.mana})`);
  await shot(game, profile, 'skill', 'Q 스킬(회전베기)');

  // The roll: left Shift, one of three stored (2027-01-01). The second row of skills: the right mouse button, held.
  await game.page.keyboard.press('ShiftLeft');
  await game.page.waitForTimeout(700);
  const rolled = await state(game);
  check(rolled.rolls === cast.rolls + 1 && rolled.rollsReady === 2, `왼쪽 Shift로 구르고 세 칸 가운데 하나를 쓴다 (${cast.rolls} → ${rolled.rolls}번, 남은 칸 ${rolled.rollsReady})`);
  await shot(game, profile, 'roll', '구른 뒤 구르기 칸(둘 남고 하나 차는 중)');

  await send(game, 'mana 5');
  await game.page.waitForTimeout(400);
  await shot(game, profile, 'low-mana', '마나 5: 마나가 모자란 스킬 칸이 어둡다');
  await send(game, 'potion mana_potion 1; drink mana_potion');
  const drunk = await state(game);
  check(drunk.mana >= 50, `마나 물약이 마나를 채운다 (5 → ${drunk.mana})`);

  // The combo: held mouse button against slimes, pictures through the three steps.
  // Out of the village, where no monster may stand; back after the weapons.
  await send(game, 'goto wild');
  await game.page.waitForTimeout(800);
  await send(game, 'spawn slime 1.2 0 5000; spawn slime 1.2 0.5 5000; spawn slime 1.2 -0.5 5000');
  await game.page.mouse.move(1000, 360);
  await game.page.mouse.down();
  for (let i = 1; i <= 4; i++) {
    await game.page.waitForTimeout(260);
    // A level 1 hero falls to these slimes in a few blows.
    await send(game, 'heal');
    await shot(game, profile, `combo-${i}`, `공격을 누르고 있는 중 ${i}`);
  }
  await send(game, 'heal');
  await game.page.waitForTimeout(1500);
  await game.page.mouse.up();
  const hit = await state(game);
  check(hit.hurtMonsters > 0, `마우스를 누르고 있으면 슬라임을 친다 (맞은 슬라임 ${hit.hurtMonsters})`);
  await send(game, 'clear; heal');

  // The second weapon (Docs/Weapons.md): X swaps the weapon in hand for the spare (the phone's button: sweep.js weapons).
  await send(game, 'equip copper_sword; spare copper_bow');
  await game.page.waitForTimeout(400);
  await game.page.keyboard.press('KeyX');
  await game.page.waitForTimeout(800);
  const swapped = await state(game);
  check(swapped.weapon === 'copper_bow' && swapped.spare === 'copper_sword', `X 키로 무기를 바꾼다 (손 ${swapped.weapon}, 보조 ${swapped.spare})`);
  await shot(game, profile, 'swap', '무기를 바꾼 뒤의 스킬 줄 무기 칸');
  await game.page.keyboard.press('KeyX');
  await game.page.waitForTimeout(500);

  // A boss's weapon changes the basic attack in that boss's own way (Docs/WeaponTable.md; all of them: sweep.js bossweapons).
  await send(game, 'equip cave_warden_sword; heal; scene cryo; attack on 1 0');
  let trait = null;
  for (let i = 0; i < 20 && !trait; i++) {
    await game.page.waitForTimeout(250);
    const now = await state(game);
    if (String(now.lastTrait).startsWith('TraitWave') && now.traitsShown > 0) trait = now;
  }
  await shot(game, profile, 'trait', '수호자의 돌칼: 연타 끝의 충격파');
  check(!!trait, '보스 무기(수호자의 돌칼)의 연타 끝에 충격파가 나간다');
  await send(game, 'attack off; clear; goto spawn; heal; equip copper_sword');

  // The bot by the game's state (bot.js, Client/PlaytestBot.cs, 2026-11-11): the game's path finding says where to go
  // next, and the real keys walk there; the nearest monster, wherever it is, and then rock dug for stone.
  await huntAndDig(game, profile);

  await game.page.keyboard.press('Tab');
  await game.page.waitForTimeout(600);
  const opened = await state(game);
  check(opened.bag, 'Tab 키로 가방이 열린다');
  // The UI skin (Docs/UiRework.md U1): frames at whole device pixels, and the bag's close button in its head.
  check(opened.ui && opened.ui.dots === Math.max(1, Math.round(2 * opened.ui.scale)), `틀의 픽셀이 기기 픽셀의 정수 배 (${opened.ui && opened.ui.scale} → ${opened.ui && opened.ui.dots})`);
  await shot(game, profile, 'bag', '가방 창');
  await game.page.keyboard.press('Tab');
  await send(game, 'scene set; bag on');
  await game.page.waitForTimeout(800);
  await shot(game, profile, 'bag-set', '공허 순례자 세트를 입은 가방 창');
  await send(game, 'bag off');
  // The screens of their own (Docs/UiRework.md U2): K the skills, over the whole screen; K again shuts it.
  await game.page.keyboard.press('k');
  await game.page.waitForTimeout(600);
  const skills = await state(game);
  check(skills.window === '스킬' && skills.bag, `K 키로 [스킬] 화면이 열린다 (${skills.window || '없음'})`);
  // U4: the slot bar along the top and the picked skill's panel beside the cards.
  const slotBar = await send(game, 'buttons');
  check(slotBar.join('').includes('스킬 칸 1') && skills.growth && skills.growth.skill !== '', `[스킬] 위에 스킬 칸 줄, 옆에 고른 스킬 (${skills.growth ? skills.growth.skill : '없음'})`);
  await shot(game, profile, 'skills', '[스킬] 화면(K)');
  await game.page.keyboard.press('k');
  await game.page.waitForTimeout(400);
  check((await state(game)).window === '', 'K를 다시 누르면 닫힌다');
  // U5: J the journal as a parchment book on its goals; its index opens the bestiary. M the map on its sheet with the
  // legend's toggles.
  await game.page.keyboard.press('j');
  await game.page.waitForTimeout(600);
  const journal = await state(game);
  check(journal.window === '일지' && journal.records && journal.records.section === '목표', `J 키로 [일지]가 목표 쪽으로 열린다 (${journal.window || '없음'} ${journal.records ? journal.records.section : '-'})`);
  const index = (await send(game, 'buttons')).join(' ');
  check(['목표', '이야기', '소문', '도감', '업적'].every(n => index.includes(n)), '[일지] 목차에 목표·이야기·소문·도감·업적');
  await shot(game, profile, 'journal', '[일지] 양피지 책(목표)');
  await game.page.keyboard.press('m');
  await game.page.waitForTimeout(700);
  const map = await state(game);
  check(map.map && map.records && map.records.zoom > 0 && map.records.view[2] > 300, `M 키로 지도가 양피지 위에 열린다 (확대 ${map.records ? map.records.zoom.toFixed(1) : '-'})`);
  check(index.length > 0 && (await send(game, 'buttons')).join(' ').includes('장소'), '지도 옆에 범례 단추');
  await shot(game, profile, 'map-sheet', '지도(빗금 친 안 가 본 곳, 표시, 범례)');
  await game.page.keyboard.press('m');
  await game.page.waitForTimeout(400);
  // The encounter windows (Docs/UiRework.md U3): G by a chest opens its window, the workbench's button its own.
  await send(game, 'scene encounter');
  await game.page.waitForTimeout(800);
  await game.page.keyboard.press('g');
  await game.page.waitForTimeout(600);
  const chest = await state(game);
  check(chest.window === '상자', `상자 곁에서 G로 상자 창이 열린다 (${chest.window || '없음'})`);
  await shot(game, profile, 'chest', '상자 창(상자와 가방 두 판)');
  await game.page.keyboard.press('Escape');
  await game.page.waitForTimeout(400);
  await send(game, 'screen 작업대');
  await game.page.waitForTimeout(600);
  const station = await state(game);
  check(station.window === '작업대', `작업대 창이 열린다 (${station.window || '없음'})`);
  await shot(game, profile, 'station', '작업대 창(조합법 카드)');
  await send(game, 'screen off');

  await send(game, 'scene machines');
  await game.page.waitForTimeout(3500);
  const machines = await state(game);
  check(/WaterWheel\+/.test(machines.machines), `물가의 물레방아가 돈다 (${machines.machines})`);
  await shot(game, profile, 'machines', '새 기계: 물레방아·태양광·전기로·번개 탑·포탑·거름망·수확기');

  await send(game, 'clock 3 23');
  await game.page.waitForTimeout(1500);
  const night = await state(game);
  check(/SolarPanel(?!\+)/.test(night.machines), `밤에는 태양광 판이 쉰다 (${night.machines})`);
  await send(game, 'scene skylight; clock 3 9');
  await game.page.waitForTimeout(1500);
  await shot(game, profile, 'morning', '아침 빛 구멍과 채광창');
  await send(game, 'clock 3 19');
  await game.page.waitForTimeout(1500);
  await shot(game, profile, 'evening', '저녁 노을');
  await send(game, 'clock 8 23');
  await game.page.waitForTimeout(1500);
  const moon = await state(game);
  check(moon.event === 'FullMoon', `8일째는 보름달 (${moon.event})`);
  await shot(game, profile, 'fullmoon-night', '보름달 밤(달빛)');
  await send(game, 'clock 5 13');
  await game.page.waitForTimeout(1500);
  await shot(game, profile, 'market', '5일째 장날 낮(HUD에 행사)');
  for (const weather of ['storm', 'fog', 'rain']) {
    await send(game, `weather ${weather}`);
    await game.page.waitForTimeout(weather === 'storm' ? 4000 : 2000);
    await shot(game, profile, `weather-${weather}`, `날씨: ${weather}`);
  }

  // Gear that lasts, so the pictures are of the scene rather than of the player lying down.
  await send(game, 'clear; equip void_sword void_helmet void_armor void_boots; heal; scene defense');
  await game.page.waitForTimeout(5000);
  const defense = await state(game);
  check(!!defense.defense, `기지 방어가 시작된다 (${defense.defense})`);
  await shot(game, profile, 'defense', '기지 방어');
  await game.context.close();

  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'equip void_sword void_helmet void_armor void_boots; heal; scene riftwave');
  await game.page.waitForTimeout(4000);
  const rift = await state(game);
  check(!!rift.rift && rift.riftInside && /wave 1/.test(rift.rift), `균열 방어: 안에서 첫 물결 (${rift.rift})`);
  await shot(game, profile, 'rift', '균열 방어 첫 물결');
  await game.context.close();

  // D2: stone and a turret in the bag, on the run's open floor before the challenge (the whole check is sweep.js
  // riftbuild).
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'equip void_sword void_helmet void_armor void_boots; heal; scene riftbuild');
  await game.page.waitForTimeout(1500);
  const build = await state(game);
  check(build.riftInside && /Prep/.test(build.rift || '') && build.riftPlaced === 0, `균열 설치: 준비 중 안에 섰다 (${build.rift})`);
  await shot(game, profile, 'riftbuild', '균열 안 [놓기] 줄');
  await game.context.close();

  // D4: the new machines round the tower, challenged (the whole check is sweep.js riftmachines).
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'equip void_sword void_helmet void_armor void_boots; heal; scene riftmachines');
  await game.page.waitForTimeout(4000);
  const riftKit = await state(game);
  check(riftKit.riftInside && riftKit.riftPlaced >= 6 && !!riftKit.riftShape, `균열 새 기계: 탑 둘레에 놓였다 (${riftKit.riftPlaced}, ${riftKit.riftShape}, ${riftKit.riftBiome})`);
  await shot(game, profile, 'riftmachines', '균열 새 기계(박격포·포탑 등급·수리 기둥)');
  await game.context.close();

  // Where the stars fell (LC2, Docs/LevelCap60.md): the stars fall and the first site has its veins and star monsters.
  // The whole check is sweep.js starfall.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'equip stardust_sword stardust_armor; heal; monsters hold; scene starfall; goto starfall 0');
  await game.page.waitForTimeout(3000);
  const star = await ask(game, 'starfall');
  check(star.fallen && star.inSite && star.veins > 0, `별이 떨어진 곳에 광맥이 있다 (${star.veins}칸)`);
  await shot(game, profile, 'starfall', '별이 떨어진 곳');
  // And the great star (LC7): its first site has orichalcum veins.
  await send(game, 'equip orichalcum_sword orichalcum_armor; heal; clear; scene greatstar; goto greatstar 0');
  await game.page.waitForTimeout(3000);
  const great = await ask(game, 'starfall');
  check(great.greatFallen && great.inGreat && great.greatVeins > 0, `큰 별이 떨어진 곳에 오리하르콘 광맥이 있다 (${great.greatVeins}칸)`);
  await shot(game, profile, 'greatstar', '큰 별이 떨어진 곳');
  await game.context.close();

  // The class scenes stand out of the village, where no monster may be (goto wild).
  // The pyromancer (W1, Docs/ClassW1/pyromancer.md): E 지옥불 stacks burn, R 점화 sets them off, F 불타는 땅 where the
  // mouse aims. The whole check is sweep.js pyromancer.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes fire_mage; xp 400000; teach; classes fire_mage 2,10,4,3; heal; scene pyro; monsters hold');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(600);
  const stacked = await state(game);
  check(stacked.mechanic === 'burn_stack' && stacked.burnStacks >= 3 && stacked.mechanicClient >= 3, `지옥불이 화상 층 셋을 쌓고 점으로 보인다 (${stacked.burnStacks}, 점 ${stacked.mechanicClient})`);
  await shot(game, profile, 'pyro-stacks', '화염술사: 지옥불 뒤 화상 층 점(마나 아래)');
  await game.page.keyboard.press('r');
  await game.page.waitForTimeout(600);
  check((await state(game)).burnStacks === 0, '점화가 층을 모두 터뜨린다');
  await game.page.keyboard.press('f');
  await game.page.waitForTimeout(700);
  check((await state(game)).zones === 1, '불타는 땅이 깔린다');
  await shot(game, profile, 'pyro-zone', '화염술사: 불타는 땅(조준한 지점에 0.5초마다 불꽃)');
  // Rank-5 forks (W1 갈림길): every skill at rank 5, 지옥불's ㄱ 불바다 leaves burning ground where it struck. The screen's
  // buttons are checked in sweep.js forks.
  await send(game, 'teach 5; fork inferno 1; classes fire_mage 2,10,4,3; mana 1000; heal');
  await game.page.waitForTimeout(400);
  const zonesBefore = (await state(game)).zones;
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(600);
  const forked = await state(game);
  check(/inferno:1/.test(forked.forks || '') && forked.zones > zonesBefore, `갈림 불바다: 지옥불이 땅을 남긴다 (${forked.forks}, 땅 ${zonesBefore}→${forked.zones})`);
  await shot(game, profile, 'pyro-fork', '화염술사 갈림 불바다: 지옥불 자리에 불타는 땅');
  await game.context.close();

  // The cryomancer (W1, Docs/ClassW1/cryomancer.md): Q 서리 고리 stacks frost, E 동결 freezes, R 서리 폭발 shatters.
  // The whole check is sweep.js cryomancer.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes cryomancer; xp 400000; teach 5; fork deep_freeze 1; classes cryomancer 1,4,6,7; heal; scene cryo; monsters hold');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(400);
  const frosted = await state(game);
  check(frosted.mechanic === 'frost_stack' && frosted.frostStacks >= 1, `서리 고리가 냉기 층을 쌓는다 (${frosted.frostStacks}, 점 ${frosted.mechanicClient})`);
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(300);
  check((await state(game)).frozen >= 1, '동결이 층 있는 적을 얼린다');
  await shot(game, profile, 'cryo-freeze', '빙결술사: 동결로 언 슬라임');
  await game.page.keyboard.press('r');
  await game.page.waitForTimeout(400);
  check((await state(game)).shatters >= 1, '서리 폭발이 언 적을 깬다');
  await game.context.close();

  // The ranger (W1, Docs/ClassW1/ranger.md): Q 사냥꾼의 표식 marks full, E 추적 화살 looses its
  // arrows. The whole check is sweep.js ranger.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes archer; xp 400000; teach 5; classes archer 1,4,2; heal; mana 1000; scene ranger; monsters hold');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(400);
  const marked = await state(game);
  check(marked.mechanic === 'mark' && marked.markStacks >= 5 && marked.markedClient >= 1, `사냥꾼의 표식이 표적을 다섯 겹 표시한다 (${marked.markStacks}, 화면 ${marked.markedClient}, 점 ${marked.mechanicClient})`);
  await shot(game, profile, 'ranger-mark', '궁수: 사냥꾼의 표식이 붙은 슬라임');
  const unshot = await state(game);
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(400);
  const chased = await state(game);
  check(chased.mana < unshot.mana - 10, `추적 화살이 나간다 (마나 ${unshot.mana} → ${chased.mana})`);
  await shot(game, profile, 'ranger-chase', '궁수: 추적 화살이 표식을 따라 휜다');
  await game.context.close();

  // The gunner (W3, Docs/ClassW3/gunner.md): standing still fills the aim, Q 속사 fires, E 엄폐물 stands before them. The
  // whole check is sweep.js gunner.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes gunner; xp 400000; teach 5; classes gunner 0,4; equip copper_gun; heal; mana 1000; scene gunner; monsters hold; face 1 0');
  await game.page.waitForTimeout(3200);
  await game.page.mouse.move(1000, 360);
  const aimed = await state(game);
  check(aimed.mechanic === 'aim' && aimed.aim === 5, `총사: 서 있으면 조준이 다섯 단까지 찬다 (${aimed.aim})`);
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(500);
  const covered = await state(game);
  check(covered.coversShown >= 1, `총사: 엄폐물이 앞에 선다 (화면 ${covered.coversShown})`);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(150);
  await shot(game, profile, 'gunner', '총사: 엄폐물 뒤에서 속사, 마나 아래 황동 점 다섯');
  await game.context.close();

  // The hunter (W3, Docs/ClassW3/hunter.md): Q 올가미 lays a trap that catches what walks onto it. The whole check is
  // sweep.js hunter.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes hunter; xp 400000; teach 5; classes hunter 0,1; equip copper_bow; heal; mana 1000; monsters hold; face 1 0');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(400);
  const laid = await state(game);
  check(laid.mechanic === 'trap_bag' && laid.snares >= 1 && laid.trapsShown >= 1, `사냥꾼: 올가미가 놓이고 화면에 보인다 (${laid.snares}, 화면 ${laid.trapsShown}, 주머니 ${laid.trapBag})`);
  await shot(game, profile, 'hunter', '사냥꾼: 바닥에 놓인 올가미, 마나 아래 가죽색 점');
  await game.context.close();

  // The artillerist (W3, Docs/ClassW3/artillery.md): Q 기본 포탑 stands and fires by itself. The whole check is sweep.js
  // artillery.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes artillery; xp 400000; teach 5; classes artillery 0,2; equip copper_cannon; heal; mana 1000; mechanic 6; scene artillery; monsters hold; face 1 0');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(820, 330);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(700);
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(1800);
  const armed = await state(game);
  check(armed.mechanic === 'ammo' && armed.turrets === 2 && armed.turretsShown >= 2, `아틸러리: 포탑 둘이 서고 화면에 보인다 (${armed.turrets}, 화면 ${armed.turretsShown}, 탄약 ${armed.ammo})`);
  check(armed.turretShotsShown >= 1, `아틸러리: 포탑이 스스로 쏜다 (${armed.turretShotsShown}발)`);
  await shot(game, profile, 'artillery', '아틸러리: 기본 포탑과 박격 포탑, 마나 아래 황동 탄약 점');
  await game.context.close();

  // The alchemist (W3, Docs/ClassW3/alchemist.md): Q 산성 병 and E 힘의 병 over each other join. The whole check is
  // sweep.js alchemist.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes alchemist; xp 400000; teach 5; classes alchemist 0,2; equip copper_bow; heal; mana 1000; scene alchemist; monsters hold; face 1 0');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(820, 360);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(600);
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(900);
  const mixed = await state(game);
  check(mixed.mechanic === 'mixing' && mixed.flaskPools >= 2 && mixed.flaskPoolsShown >= 2, `연금술사: 장판 둘이 깔리고 화면에 보인다 (${mixed.flaskPools}, 화면 ${mixed.flaskPoolsShown})`);
  check(mixed.mixing >= 1 && mixed.mixesShown >= 1, `연금술사: 겹친 장판이 조합된다 (점 ${mixed.mixing}, 터짐 ${mixed.mixesShown})`);
  await shot(game, profile, 'alchemist', '연금술사: 겹친 산성·힘 장판, 마나 아래 청록 점');
  await game.context.close();

  // The priest (W1, Docs/ClassW1/priest.md): hurt, Q 치유 fills back and gathers faith, E 보호막 shields. The whole
  // check is sweep.js priest.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes priest; xp 400000; teach 5; classes priest 1,3,5,8; mana 1000; scene priest; monsters hold; heal 20');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(400);
  const healed = await state(game);
  check(healed.mechanic === 'faith' && healed.mechanicValue >= 1 && healed.healthShare > 0.2, `치유가 채우고 신앙이 쌓인다 (생명 ${healed.healthShare.toFixed(2)}, 신앙 ${healed.mechanicValue})`);
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(300);
  check((await state(game)).holyShield > 0, '보호막이 걸린다');
  await shot(game, profile, 'priest-heal', '사제: 치유와 보호막, 마나 아래 신앙 점');
  await game.context.close();

  // The berserker (W1, Docs/ClassW1/berserker.md): Q 피의 베기 costs health and fills rage. The whole check is
  // sweep.js berserker.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes berserker; xp 400000; teach 5; classes berserker 0,2,4,8; heal; scene berserker; monsters hold');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(400);
  const raged = await state(game);
  check(raged.mechanic === 'rage' && raged.mechanicValue >= 5 && raged.healthShare < 1, `피의 베기가 생명력을 쓰고 분노가 찬다 (생명 ${raged.healthShare.toFixed(2)}, 분노 ${raged.mechanicValue})`);
  await shot(game, profile, 'berserker-slash', '버서커: 피의 베기와 마나 아래 붉은 분노');
  await game.context.close();

  // The knight (W1, Docs/ClassW1/knight.md, class id warrior): Q 방패 밀치기 fills resolve (gold dots under the mana),
  // R 도발 draws the slimes. The whole check is sweep.js knightclass.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes warrior; xp 400000; teach 5; classes warrior 0,1,2,5; heal; mana 1000; scene knight; monsters hold');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(400);
  const resolved = await state(game);
  check(resolved.mechanic === 'resolve' && resolved.mechanicValue >= 1, `방패 밀치기가 맞히고 결의가 찬다 (결의 ${resolved.mechanicValue})`);
  await game.page.keyboard.press('r');
  await game.page.waitForTimeout(400);
  const taunting = await state(game);
  check(taunting.tauntedByMe >= 3, `도발이 둘레의 슬라임을 끈다 (${taunting.tauntedByMe})`);
  await shot(game, profile, 'knight-resolve', '기사: 방패 밀치기와 도발, 마나 아래 금빛 결의 점');
  await game.context.close();

  // The rogue (W2, Docs/ClassW2/rogue.md): E 은신 hides (see-through violet, a violet bar under the mana), and the
  // slimes do not notice; Q 급소 찌르기 from hiding strikes and the hiding ends. The whole check is sweep.js rogue.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes rogue; xp 400000; teach 5; classes rogue 0,1,4,6; heal; mana 1000; scene rogue; monsters hold; face 1 0');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(400);
  const hiding = await state(game);
  check(hiding.mechanic === 'stealth' && hiding.concealed && hiding.hiddenClient, `은신이 숨는다 (호스트 ${hiding.concealed}, 화면 ${hiding.hiddenClient}, 은신 ${hiding.mechanicValue})`);
  await shot(game, profile, 'rogue-hidden', '도적: 반투명 보라로 숨은 몸과 마나 아래 보라 은신 막대');
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(400);
  check(!(await state(game)).concealed, '숨은 채 찌르면 은신이 풀린다');
  await game.context.close();

  // The electromancer (W1, Docs/ClassW1/electromancer.md): Q 연쇄 번개 jumps, shocks and charges, E 전류 사슬
  // paralyses. The whole check is sweep.js electromancer.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes storm_caller; xp 400000; teach 5; classes storm_caller 0,7,4,8; heal; mana 1000; scene electro; monsters hold');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  await game.page.keyboard.press('q');
  await game.page.waitForTimeout(500);
  const charged = await state(game);
  check(charged.mechanic === 'charge' && charged.shocked >= 2 && charged.mechanicValue >= 1, `연쇄 번개가 튀며 감전시키고 전하를 모은다 (감전 ${charged.shocked}, 전하 ${charged.mechanicValue})`);
  await game.page.keyboard.press('e');
  await game.page.waitForTimeout(300);
  check((await state(game)).paralyzed >= 1, '전류 사슬이 묶어 마비시킨다');
  await shot(game, profile, 'electro-bind', '전격술사: 감전된 슬라임 줄과 사슬에 묶인 슬라임');
  await game.context.close();

  // The summoner (W1, Docs/ClassW1/summoner.md): Q 정령, E 마수, R 환수 go after slimes on their own, away from their
  // owner. The whole check is sweep.js summoner.
  game = await open(browser, profile);
  await startSolo(game);
  await send(game, 'goto wild; classes summoner; xp 400000; teach 5; classes summoner 0,3,6,5; heal; mana 1000; scene summoner; monsters hold');
  await game.page.waitForTimeout(800);
  await game.page.mouse.move(1000, 360);
  for (const key of ['q', 'e', 'r']) {
    await game.page.keyboard.press(key);
    await game.page.waitForTimeout(300);
    await send(game, 'mana 1000');
  }
  await game.page.waitForTimeout(3500);
  const summoned = await state(game);
  check(summoned.branches === 7 && summoned.minionsAtEnemy >= 2, `소환수가 스스로 적을 찾아간다 (갈래 ${summoned.branches}, 적 곁 ${summoned.minionsAtEnemy}, 가장 먼 ${summoned.minionFar})`);
  await shot(game, profile, 'summoner-hunt', '소환사: 정령·마수·환수가 주인을 떠나 슬라임과 싸운다');
  await game.context.close();
}

// The playtest's JSON answer to a command.
async function ask(game, command) {
  const word = command.split(' ')[0];
  const line = (await send(game, command)).reverse().find(l => l.startsWith(word + ' '));
  try {
    return line ? JSON.parse(line.slice(word.length + 1)) : {};
  } catch (e) {
    return {};
  }
}

async function huntAndDig(game, profile) {
  const keys = { '1,0': 'd', '-1,0': 'a', '0,1': 'w', '0,-1': 's' };
  const wait = ms => game.page.waitForTimeout(ms);
  const pilot = makePilot({
    ask: command => ask(game, command),
    wait,
    // Both keys of a diagonal, about as long as the way takes at a walk.
    move: async (dx, dy) => {
      const d = Math.hypot(dx, dy);
      if (d < 0.05) return;
      const held = [];
      if (Math.abs(dx) > d * 0.38) held.push(keys[`${Math.sign(dx)},0`]);
      if (Math.abs(dy) > d * 0.38) held.push(keys[`0,${Math.sign(dy)}`]);
      for (const k of held) await game.page.keyboard.down(k);
      await wait(Math.min(900, Math.round(d * 230 + 60)));
      for (const k of held) await game.page.keyboard.up(k);
    },
    dig: async (dx, dy) => {
      await send(game, `face ${dx} ${dy}; attack on ${dx} ${dy}`);
      await wait(1500);
      await send(game, 'attack off; face off');
    },
    strike: async (dx, dy, ms) => {
      const d = Math.hypot(dx, dy) || 1;
      await send(game, `attack on ${(dx / d).toFixed(2)} ${(dy / d).toFixed(2)}`);
      await wait(ms);
      await send(game, 'attack off');
    },
    hold: async what => {
      await game.page.keyboard.press(what === 'pickaxe' ? '2' : '1');
      await wait(200);
    },
    note,
    shot: (name, caption) => shot(game, profile, name, caption),
  });
  await send(game, 'probe on; botreset');
  const started = Date.now();
  const kills = async () => (await ask(game, 'sense')).kills || '';
  const hunted = await pilot.go('monster', { until: async () => (await kills()) !== '', seconds: 120 });
  const s = await ask(game, 'sense');
  check(hunted === 'done', `길잡이(nav)로 가장 가까운 몬스터에게 걸어가 잡는다 (${hunted}, ${Math.round((Date.now() - started) / 1000)}초, 잡은 것 ${s.kills || '없음'}, 걸음 ${pilot.counts.moves}, 캔 벽 ${pilot.counts.digs})`);
  await shot(game, profile, 'nav-hunt', '길잡이로 사냥한 뒤');
  const stone = async () => ((await ask(game, 'inventory')).materials || {}).stone || 0;
  const before = await stone();
  const dug = await pilot.go('wall', { until: async () => (await stone()) >= before + 3, seconds: 60 });
  check(dug === 'done', `길잡이로 벽을 캐서 돌 3개를 모은다 (${dug})`);
  const numbers = await ask(game, 'botreport 웹 PC 짧은 점검');
  if (typeof numbers === 'string') note('\n' + numbers);
  await send(game, 'clear; heal');
}

async function playPhone(browser, profile) {
  const { width, height } = profile.context.viewport;
  note(`\n## ${profile.name === 'phone' ? '휴대폰 세로' : '휴대폰 가로'} ${width}×${height} (터치)\n`);
  const game = await open(browser, profile);
  await shot(game, profile, 'menu', '메뉴');
  check(await startSolo(game), '혼자 하기가 시작된다');
  // A tap on empty ground: from then on the game lays itself out for touch.
  await game.page.touchscreen.tap(width / 2, height / 3);
  await game.page.waitForTimeout(800);
  const start = await state(game);
  check(start.touch, '터치를 하면 터치 화면(스틱·단추)이 된다');
  await shot(game, profile, 'solo', '터치 화면 첫 화면');

  // The move stick: a finger dragged on the left half, under the row of slots (upright they cross the screen).
  await drag(game, width * 0.2, height * 0.85, 60, 0);
  const moved = await state(game);
  check(moved.x > start.x + 0.5, `왼쪽 스틱을 끌면 걷는다 (x ${start.x} → ${moved.x})`);

  // The first skill button, bottom right: two columns of 62-point buttons 12 points from the edges, one row.
  const rows = 1;
  const left = width - 12 - 2 * 62 - 6;
  const top = height - 12 - 62 - (rows - 1) * 68;
  await game.page.touchscreen.tap(left + 31, top + 31);
  await game.page.waitForTimeout(600);
  const cast = await state(game);
  check(cast.mana < start.maxMana, `스킬 단추를 누르면 스킬이 나간다 (마나 ${start.mana} → ${cast.mana})`);

  // The roll button, where the game says it drew it: one of three stored rolls.
  const drawn = JSON.parse((await send(game, 'buttons')).join('').replace(/^[^{]*/, ''));
  const rollButton = drawn.buttons.find(b => b.label === 'roll' && b.shown);
  check(!!rollButton, '구르기 단추가 그려진다');
  if (rollButton) {
    const [x, y, w, h] = rollButton.rect;
    await game.page.touchscreen.tap(((x + w / 2) * width) / drawn.width, ((y + h / 2) * height) / drawn.height);
    await game.page.waitForTimeout(700);
    const rolled = await state(game);
    check(rolled.rolls === cast.rolls + 1 && rolled.rollsReady === 2, `구르기 단추로 구르고 세 칸 가운데 하나를 쓴다 (${cast.rolls} → ${rolled.rolls}번, 남은 칸 ${rolled.rollsReady})`);
    await shot(game, profile, 'roll', '구른 뒤 구르기 단추(둘 남고 하나 차는 중)');
  }

  await send(game, 'spawn slime 1.2 0 5000; spawn slime -1.2 0 5000');
  await drag(game, width * 0.8, height * 0.4, -50, 0);
  await shot(game, profile, 'attack', '공격 스틱을 끌어 공격');
  await send(game, 'clear; heal');

  // The bag button under the minimap.
  await game.page.touchscreen.tap(width - 10 - 120 + 27, 10 + 120 + 10 + 20);
  await game.page.waitForTimeout(800);
  check((await state(game)).bag, '미니맵 아래 [가방] 단추로 가방이 열린다');
  await shot(game, profile, 'bag', '가방 창');
  await send(game, 'bag off');
  // The [메뉴] hub beside [가방] (Docs/UiRework.md U2): the screens' buttons; [특성] opens the passives as a full sheet.
  await game.page.waitForTimeout(400);
  await game.page.touchscreen.tap(width - 10 - 120 + 55 + 10 + 27, 10 + 120 + 10 + 20);
  await game.page.waitForTimeout(600);
  check((await state(game)).hub, '미니맵 아래 [메뉴] 단추로 허브가 열린다');
  await shot(game, profile, 'hub', '[메뉴] 허브');
  await send(game, 'screen 특성');
  await game.page.waitForTimeout(600);
  const passives = await state(game);
  check(passives.window === '특성' && !passives.hub, `화면을 열면 허브가 닫힌다 (${passives.window})`);
  // U4: on a touch screen the tree opens zoomed so a finger's 40 points press a point.
  check(passives.growth && passives.growth.zoom >= 40, `휴대폰의 특성 트리는 손가락 크기로 확대되어 열린다 (${passives.growth ? Math.round(passives.growth.zoom) : '-'})`);
  await shot(game, profile, 'passives', '[특성] 전체 화면(별하늘)');
  // U5: the map on a phone, its legend under it, the toggles a finger tall.
  await send(game, 'screen 지도');
  await game.page.waitForTimeout(700);
  const phoneMap = await state(game);
  check(phoneMap.map && phoneMap.records && phoneMap.records.zoom > 0, `휴대폰에서 지도가 열린다 (확대 ${phoneMap.records ? phoneMap.records.zoom.toFixed(1) : '-'})`);
  await shot(game, profile, 'map-sheet', '휴대폰 지도(범례가 아래)');
  await send(game, 'screen off; scene machines');
  await game.page.waitForTimeout(2500);
  await shot(game, profile, 'machines', '기계 장면');
  await game.context.close();
}

(async () => {
  fs.mkdirSync(out, { recursive: true });
  for (const file of fs.readdirSync(out)) if (/\.(png|md)$/.test(file)) fs.unlinkSync(path.join(out, file));
  let deployed = '';
  if (wait) {
    const sha = wait === true
      ? execSync("git log -1 --format=%H -- . ':!*.md' ':!Docs' ':!DevTools'", { cwd: path.join(__dirname, '..', '..') }).toString().trim()
      : execSync(`git rev-parse ${wait}`, { cwd: path.join(__dirname, '..', '..') }).toString().trim();
    deployed = await waitForCommit(sha);
  } else {
    try {
      deployed = (await (await fetch(url + 'version.txt?' + Date.now())).text()).trim();
    } catch (e) {
      deployed = '';
    }
  }
  note(`# 웹 플레이 시험\n\n${new Date().toISOString()}, ${url}, 커밋 ${/^[0-9a-f]{40}$/.test(deployed) ? deployed.slice(0, 7) : '알 수 없음'}`);

  const browser = await chromium.launch({ args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  try {
    for (const name of profiles) {
      const profile = Profiles[name];
      if (!profile) throw new Error(`no profile '${name}'`);
      try {
        if (name === 'pc') await playPc(browser, profile);
        else await playPhone(browser, profile);
      } catch (e) {
        errors.push(`${name}: ${e.message.split('\n')[0]}`);
        note(`- **중단**: ${e.message.split('\n')[0]}`);
      }
    }
  } finally {
    await browser.close();
  }
  note(`\n## 에러\n`);
  if (errors.length === 0) note('- 없음');
  for (const error of [...new Set(errors)]) note(`- ${error}`);
  fs.writeFileSync(path.join(out, 'report.md'), report.join('\n') + '\n');
  process.exit(errors.length === 0 ? 0 : 1);
})();
