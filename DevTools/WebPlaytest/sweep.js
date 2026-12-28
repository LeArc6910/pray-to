#!/usr/bin/env node
// The long web playtest: goes through the checks LOCAL_TASKS.md asked people to make by hand (sections 2 to 7), on
// the deployed web demo, with real clicks, keys and taps on the game's own buttons (Ui.LastDrawn), and the game's
// playtest remote control (Client/Playtest.cs) to set scenes up and read the result. Writes pictures and report.md
// to out/sweep. Docs/Playtest.md.
//
//   node DevTools/WebPlaytest/sweep.js [--wait [SHA]] [--only menu,basics,...] [--profile pc] [--url URL] [--out DIR]
//
// Sections: classfx bossmotion bosscard sidequests endings apostlestory fxink menu gates gimmick bosscall bosscontrol title ultimate pyromancer cryomancer electromancer knightclass rogue samuraiclass necromancer druid monk wardenclass bardclass chronoclass summoner skillrows forks testground cornerbuttons hunt harvest zones towns time difficulty basics first firstphone hour bag combat hero roll weapons arts bosses patterns tempo finishers finisherturns finishersongs reviewb review2 review3 review4 ground props forces order veineater samurai knight bosstalk warden antlion serpent titan voidlord wraith queen general spider bossplain clues talkbox arenas world farm life npc factory defense riftdef riftbuild riftmachines gear skills skillfx layers monsterfx hazards bossfx hits shots blast mobwarn map packs pois travel guide pace raids dungeon base save deploysave layout touch ui screens encounter growth sizes b1mobs biomes places b1c b2mobs b3mobs b4mobs starfall
'use strict';
const fs = require('fs');
const path = require('path');
const { execSync } = require('child_process');
const { chromium } = require('playwright');
const { createRun, Profiles, open, waitForCommit, deployedCommit, LaunchArgs } = require('./lib');
const { makePilot } = require('./bot');

const args = process.argv.slice(2);
function option(name, fallback) {
  const i = args.indexOf(name);
  if (i < 0) return fallback;
  const next = args[i + 1];
  return next && !next.startsWith('--') ? next : true;
}
const url = option('--url', 'https://learc6910.github.io/pray-to/').replace(/\/?$/, '/');
const out = path.resolve(option('--out', path.join(__dirname, 'out', 'sweep')));
const wait = option('--wait', false);
// One screen alone (pc, phone, phone-wide), for the sections that go through several (endings): three can run side by side.
const profile = option('--profile', '');
const only = option('--only', '') ? String(option('--only', '')).split(',') : null;
// Of the area sidequests, only these chapters' (1 to 8, 8 for what is left; 9 the ten without Kyle; 10 where Lu went; 0 the tests' own sheet).
const chapters = option('--chapter', '') ? String(option('--chapter', '')).split(',').map(Number) : null;
const run = createRun(out);
const { note, check } = run;

const has = (text, word) => (text || '').includes(word);

// An attack's name as the sheet has it now: a finisher may be renamed there alone (Docs/BossUltimate.md), and the checks go along.
function nameOf(boss, attack) {
  const sheet = fs.readFileSync(path.join(__dirname, '../../Assets/_Project/Data/Bosses/boss_attacks.csv'), 'utf8');
  const row = sheet.split(/\r?\n/).find(line => line.startsWith(`${boss},${attack},`));
  return row ? row.split(',')[2] : '';
}

// The screens of their own (Docs/UiRework.md U2, the person's keys of 2026-11-22): what were the bag's tabs 스킬, 특성,
// 캐릭터 and 일지 are screens with keys of their own (K P U J; the map M), in two groups whose windows have the group's
// tabs (성장: 스킬·특성·캐릭터, 기록: 일지·지도). On a touch screen they open from the [메뉴] hub under the minimap.
const ScreenKeys = { '가방': 'Tab', '스킬': 'k', '특성': 'p', '캐릭터': 'u', '일지': 'j', '지도': 'm' };
const ScreenGroups = { '가방': 'bag', '스킬': 'growth', '특성': 'growth', '캐릭터': 'growth', '생활': 'growth', '일지': 'records', '지도': 'records' };

// A screen by its name, opened as a person would: a tab of the group when one of its screens is up, else its key on a
// PC, or on a touch screen the hub's button (after the open screen's close button: a full screen covers the hub).
async function openScreen(game, name) {
  const s = await game.state();
  if (s.window === name) return true;
  // [생활] (2026-11-30) has no key or hub button of its own: the growth screens' tab beside [캐릭터].
  if (name === '생활' && ScreenGroups[s.window] !== 'growth') {
    if (!(await openScreen(game, '캐릭터'))) return false;
    await game.wait(200);
    await game.press('생활');
    return !!(await game.until(t => t.window === name, 3000));
  }
  if (s.window && ScreenGroups[s.window] === ScreenGroups[name] && name !== '가방') {
    await game.press(name);
  } else if (game.touch) {
    if (s.window) await game.press(s.window === '지도' ? '지도 닫기' : '창 닫기');
    await game.wait(300);
    if (name === '가방') await game.press('가방');
    else {
      if (!(await game.state()).hub) await game.press('메뉴');
      await game.wait(300);
      await game.press(name, '메뉴');
    }
  } else {
    await game.page.keyboard.press(ScreenKeys[name]);
  }
  return !!(await game.until(t => t.window === name, 3000));
}

// The encounter windows (Docs/UiRework.md U3): what were the bag's [상인] and [상자] tabs are windows of their own,
// opened by meeting the thing, and the workbench and anvil have theirs. The old tab names (and a stall keeper's role)
// open them.
const Encounters = { '상인': '상점', '상점': '상점', '상자': '상자', '작업대': '작업대', '모루': '모루' };
const Roles = ['대장장이', '어부', '연금술사', '왕실 상인', '마족 상인', '광석상', '떠돌이 상인'];

// An encounter window opened as a person would: the button over the thing (a real click or tap; [○○와 말하기] then the
// talk's [거래] for a stall keeper), else, when another thing in reach stood first, the playtest command. True once open.
async function meet(game, name) {
  const window = Encounters[name] || (Roles.includes(name) ? '상점' : name);
  let s = await game.state();
  if (s.window === window) return true;
  if (s.window || s.talking) {
    await game.send('screen off');
    if (s.talking) await game.page.keyboard.press('Escape');
    await game.wait(300);
    s = await game.state();
  }
  const escape = text => text.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  if (window === '상점' && s.shopkeeper) {
    if (await game.press(new RegExp(`^${escape(s.shopkeeper)}(와|과) 말하기`), undefined, { quiet: true })) {
      await game.until(t => t.talking, 2000);
      await game.press('거래', undefined, { quiet: true });
    }
  } else {
    const label = { '상자': /^상자 열기/, '작업대': /^(작업대|화로) 열기/, '모루': /^모루 열기/ }[window];
    if (label) await game.press(label, undefined, { quiet: true });
  }
  if (await game.until(t => t.window === window, 2000)) return true;
  await game.send(`screen ${window}`);
  return !!(await game.until(t => t.window === window, 2000));
}

// A tab of the bag window, opened; the old tab names of what are now screens of their own open those screens, and the
// merchant's and chest's tabs their windows (meet). True once open.
async function bagTab(game, tab) {
  if (tab && (Encounters[tab] || Roles.includes(tab))) return meet(game, tab);
  if (tab && (ScreenKeys[tab] || tab === '생활') && tab !== '가방') return openScreen(game, tab);
  if ((await game.state()).window !== '가방') {
    await openScreen(game, '가방');
    await game.wait(200);
  }
  return tab ? game.press(tab) : true;
}

// Picks a thing in the bag's [장비] grid by its square (the name, a RegExp for names that may carry more), so the
// panel under the grid shows its buttons. Worn things are in the "착용" row, the rest under "소지품".
async function pick(game, name, row = '소지품') {
  return game.press(name instanceof RegExp ? name : new RegExp(`^${name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')}`), row);
}

async function closeBag(game) {
  if ((await game.state()).bag) await game.send('bag off');
  await game.wait(300);
}

// A recipe made at a station (Docs/UiRework.md U6: the bag keeps only what is made by hand): the station's window by
// the button over it ([작업대 열기], [화로 열기]; meet), on the tab that has the recipe. True once its row is there.
async function stationTab(game, name) {
  await meet(game, '작업대');
  const row = new RegExp('^' + name.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'));
  for (const tab of [null, '작업대', '화로', '손 제작']) {
    if (tab && !(await game.press(tab, undefined, { quiet: true }))) continue;
    await game.wait(300);
    if ((await game.find('만들기', row)).length > 0) return true;
  }
  return false;
}

// Leaving a game in play (U7): Esc with nothing open opens the menu (the hub's screens, [설정], [나가기]); its [나가기]
// leaves. Esc first shuts whatever is open (the map, a screen, a talk), one step at a time, as it does for a person.
async function leaveGame(game) {
  for (let i = 0; i < 4 && !(await game.state()).hub; i++) {
    await game.page.keyboard.press('Escape');
    await game.until(s => s.hub, 1500);
  }
  await game.press('나가기', '메뉴');
  // [나가기] asks once more since T3 (Docs/TitleRework.md 4-3).
  await game.press('저장하고 나가기', '메뉴');
}

// Floor all round the player, so building and walking have room.
async function clearRoom(game, w = 6, h = 4) {
  const commands = [];
  for (let dx = -w; dx <= w; dx++) for (let dy = -h; dy <= h; dy++) if (dx || dy) commands.push(`build Floor ${dx} ${dy}`);
  await game.send(commands.join(';'));
  await game.send('clear');
  await game.wait(400);
}

// A material or consumable in the bag (grilled fish is a consumable, 2026-11-11).
const count = (inv, id) => (inv.materials || {})[id] || (inv.consumables || {})[id] || 0;
const items = (inv, base) => (inv.items || []).filter(i => i.base === base).length;

// The start screen's pages (2026-11-11): back to the first screen, then the page of that name (none: stay there).
async function menuPage(game, page) {
  for (let i = 0; i < 6 && (await game.find('게임 시작')).length === 0; i++) {
    if (!(await game.press('뒤로', null, { quiet: true }))) await game.wait(400);
  }
  if (page) await game.press(page);
}

// ---------------------------------------------------------------- 메뉴와 설정 (6·14·17·21·24·36·37·46·50·131단계)
async function menu(browser) {
  note('\n## 메뉴와 설정 (PC 1280×720)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.shot('menu', '시작 화면');
  // The first screen: the game's name over a few big buttons, as other games have it (2026-11-11).
  let labels = (await game.buttons()).map(b => b.label);
  for (const word of ['게임 시작', '함께 하기', '저장 데이터', '설정', '의견 보내기']) check(labels.includes(word), `시작 화면에 [${word}]`);
  check(labels.length <= 6, `시작 화면의 단추가 적다 (${labels.join(', ')})`);
  check(!labels.includes('혼자 하기'), '시작 화면에는 [혼자 하기]가 없다(게임 시작 안에)');

  // [게임 시작] opens the character list since T3 (Docs/TitleRework.md 4-2), a new character's page says how classes go,
  // the world list holds [혼자 하기], and the new world page the day's length (the [게임 시작] page held all of them).
  await menuPage(game, '게임 시작');
  labels = (await game.buttons()).map(b => b.label);
  check(labels.includes('새 캐릭터') && labels.includes('뒤로') && !labels.includes('혼자 하기'), `[게임 시작]은 캐릭터 목록: [새 캐릭터]·[뒤로] (${labels.join(', ')})`);
  await game.press('새 캐릭터');
  labels = (await game.buttons()).map(b => b.label);
  // Classes are picked in the game (2026-11-09): the making page says so and has no class buttons.
  check(labels.filter(l => /^\[[ \d]\] /.test(l)).length === 0, '클래스 단추가 없다');
  check(/클래스는 게임 안에서 고른다/.test(await game.allText()), '새 캐릭터 만들기가 "클래스는 게임 안에서 고른다: [스킬] 화면에서…"라고 알린다');
  check(labels.includes('만들기') && labels.includes('주사위') && labels.includes('이름 칸'), `새 캐릭터 만들기에 [이름 칸]·[주사위]·[만들기] (${labels.join(', ')})`);
  await game.press('만들기');
  labels = (await game.buttons()).map(b => b.label);
  check(labels.includes('혼자 하기') && labels.includes('새 월드') && labels.includes('뒤로'), `월드 목록에 [혼자 하기]·[새 월드]·[뒤로] (${labels.join(', ')})`);
  await game.press('새 월드');
  labels = (await game.buttons()).map(b => b.label);
  check(labels.some(l => l.startsWith('하루 길이:')) && labels.includes('시드 칸'), `새 월드 만들기에 [하루 길이]·[시드 칸] (${labels.join(', ')})`);
  await game.shot('menu-play', '새 월드 만들기');
  for (let i = 0; i < 3; i++) {
    await game.page.keyboard.press('Escape');
    await game.wait(400);
  }
  check((await game.find('게임 시작')).length === 1, 'Esc로 한 단계씩 시작 화면에 돌아온다');

  await menuPage(game, '설정');
  labels = (await game.buttons()).map(b => b.label);
  for (const word of ['어둠과 빛:', '효과음:', '음악:', '소리 종류:', '개발 정보:', '글꼴:', '목표 안내:', '화면 흔들림:', '내 이펙트 투명도:', '동료 이펙트 투명도:', '키 바꾸기']) {
    check(labels.some(l => l.startsWith(word)), `[설정]에 [${word}…] 단추`);
  }
  await game.shot('menu-settings', '설정 화면');

  // The arrows keep the lit word in view (2026-11-26: a long list did not follow): from the first setting up past [뒤로]
  // to the last one ([키 바꾸기], below the fold), the list scrolls down to it; down twice, back to the top.
  await game.page.mouse.move(2, 2);
  await game.wait(200);
  for (const key of ['ArrowUp', 'ArrowUp']) await game.page.keyboard.press(key);
  await game.wait(400);
  const scrolled = (await game.title()).scroll;
  const keysRow = (await game.find('키 바꾸기'))[0];
  check(scrolled > 0 && keysRow && keysRow.shown, `↑로 맨 아래 설정에 가면 목록이 따라 내려간다 (위에서 ${Math.round(scrolled)}점, [키 바꾸기] ${keysRow && keysRow.shown ? '보임' : '안 보임'})`);
  await game.shot('menu-settings-keys', '화살표로 맨 아래 [키 바꾸기]까지 내려간 설정');
  for (const key of ['ArrowDown', 'ArrowDown']) await game.page.keyboard.press(key);
  await game.wait(400);
  check((await game.title()).scroll < 1, `↓로 맨 위로 돌아오면 목록도 위로 (${Math.round((await game.title()).scroll)}점)`);

  // UI 크기 (2026-11-26): 100 → 115 draws the words and windows bigger, and it goes round back to 100.
  const uiSize = (await game.find(/^UI 크기:/))[0];
  check(uiSize && uiSize.label === 'UI 크기: 100%', `[설정]에 [UI 크기: 100%] (${uiSize && uiSize.label})`);
  if (uiSize) {
    const before = await game.state();
    await game.press(uiSize.label);
    await game.wait(400);
    const bigger = await game.state();
    check(bigger.uiSize === 115 && bigger.uiScale > before.uiScale * 1.1, `[UI 크기]를 누르면 115%로 커진다 (배율 ${before.uiScale} → ${bigger.uiScale}, 화면 ${before.screen} → ${bigger.screen}점)`);
    await game.shot('menu-uisize', 'UI 크기 115%의 설정');
    const sizes = [bigger.uiSize];
    for (let i = 0; i < 3; i++) {
      const b = (await game.find(/^UI 크기:/))[0];
      if (!b) break;
      await game.press(b.label);
      await game.wait(300);
      sizes.push((await game.state()).uiSize);
    }
    check(sizes.join(' ') === '115 130 90 100', `[UI 크기]가 115 → 130 → 90 → 100%로 돈다 (${sizes.join(' → ')})`);
  }
  check(!(await game.buttons()).some(b => /^프레임:/.test(b.label)), '웹에는 [프레임] 설정이 없다(휴대폰 앱에만)');

  // The sound volume goes round off, 25, 50, 75, 100.
  const volumes = [];
  for (let i = 0; i < 5; i++) {
    const b = (await game.find(/^효과음:/))[0];
    volumes.push(b.label.replace('효과음: ', ''));
    await game.press(b.label);
  }
  check(new Set(volumes).size === 5, `[효과음]을 누를 때마다 다섯 단계로 돈다 (${volumes.join(' → ')})`);
  const music = [];
  for (let i = 0; i < 5; i++) {
    const b = (await game.find(/^음악:/))[0];
    music.push(b.label.replace('음악: ', ''));
    await game.press(b.label);
  }
  check(new Set(music).size >= 4, `[음악]을 누를 때마다 크기가 바뀐다 (${music.join(' → ')})`);

  // Darkness off, remembered over a reload, then back on.
  await game.press('어둠과 빛: 켜짐');
  check((await game.find('어둠과 빛: 꺼짐')).length === 1, '[어둠과 빛: 켜짐]을 누르면 꺼짐');
  await game.press('글꼴: 도트');
  check((await game.find('글꼴: 부드러운 글꼴')).length === 1, '[글꼴: 도트]를 누르면 부드러운 글꼴');
  await game.shot('menu-smooth', '부드러운 글꼴의 설정');
  await game.press('글꼴: 부드러운 글꼴');
  await game.press('개발 정보: 꺼짐');
  await game.page.reload();
  await game.page.waitForFunction(() => !!window.unityInstance, null, { timeout: 240000 });
  await game.wait(2500);
  await game.send('probe on');
  await game.wait(300);
  await menuPage(game, '설정');
  check((await game.find('어둠과 빛: 꺼짐')).length === 1, '새로 고쳐도 [어둠과 빛: 꺼짐]이 남는다');
  check((await game.find('개발 정보: 켜짐')).length === 1, '새로 고쳐도 [개발 정보: 켜짐]이 남는다');
  await game.startSolo();
  await game.wait(1500);
  // The CC0 recordings (2026-11-11, Docs/SoundCredits.md): in the build, and the ground under the spawn named.
  const heard = await game.state();
  check(heard.recordedSets >= 80, `녹음 효과음 세트가 빌드에 들어 있다 (${heard.recordedSets}세트, 발밑 ${heard.ground})`);
  // The recorded music (2026-11-26): the field plays its CC0 loop, not the one made in code.
  check(/^music_/.test(heard.musicClip || ''), `녹음 배경음악이 나온다 (${heard.musicClip || '없음'})`);
  // Louder music (2026-11-28): the tune plays at its trim (0.77~1) of the menu's setting, not 0.55 as before, never over it.
  check(heard.musicTarget > heard.musicSetting * 0.7 && heard.musicTarget <= heard.musicSetting + 1e-4 && heard.effectsDuck === 1,
    `배경음악 크기가 설정의 0.7~1배 (${(+heard.musicTarget).toFixed(2)} / 설정 ${(+heard.musicSetting).toFixed(2)}, 효과음 ${heard.effectsDuck})`);
  await game.shot('no-darkness-devinfo', '어둠 없이, 개발 정보 창(왼쪽 아래)');
  await leaveGame(game);
  await game.until(s => !s.playing, 8000);
  await menuPage(game, '설정');
  await game.press('어둠과 빛: 꺼짐');
  await game.press('개발 정보: 켜짐');

  // The string table (Docs/Strings.md, 2026-11-11): [언어] turns the menu into English and back.
  const language = (await game.find(/^언어: /))[0];
  check(!!language, `[설정]에 [언어: 한국어] 단추 (${language && language.label})`);
  if (language) {
    await game.press(language.label);
    await game.press('Back');
    const english = (await game.buttons()).map(b => b.label);
    check(english.includes('Start game') && english.includes('Settings'), `[언어]를 누르면 시작 화면이 영어 (${english.slice(0, 6).join(', ')})`);
    const korean = english.filter(l => /[가-힣]/.test(l));
    check(korean.length === 0, `영어 시작 화면에 한글 단추가 없다 (${korean.join(', ') || '없음'})`);
    await game.shot('menu-english', '영어 시작 화면');
    await game.press('Settings');
    for (let i = 0; i < 4 && (await game.find('뒤로')).length === 0; i++) {
      const next = (await game.find(/^Language: /))[0];
      if (!next) break;
      await game.press(next.label);
    }
    check((await game.find('뒤로')).length === 1, '[언어]를 다시 누르면 한국어로 돌아온다');
  }

  // Keys: skill 1 to the "1" key; W is refused; Esc gives up.
  await menuPage(game, '설정');
  await game.press('키 바꾸기');
  await game.shot('menu-keys', '키 바꾸기 목록');
  const skillKey = (await game.find(/.+/, '스킬 1'))[0];
  check(!!skillKey, `키 목록에 스킬 1 (${skillKey && skillKey.label})`);
  if (skillKey) {
    await game.press(skillKey.label, '스킬 1');
    check((await game.find('키를 누르세요…')).length === 1, '키 단추를 누르면 "키를 누르세요…"');
    await game.page.keyboard.press('1');
    await game.wait(400);
    check((await game.find('1', '스킬 1')).length === 1, '1을 누르면 스킬 1이 1');
    await game.press('1', '스킬 1');
    await game.page.keyboard.press('w');
    await game.wait(400);
    const afterW = (await game.find(/.+/, '스킬 1'))[0];
    check(afterW && afterW.label !== 'W', `W는 받지 않는다 (${afterW && afterW.label})`);
    await game.page.keyboard.press('Escape');
    await game.wait(400);
    check((await game.find('1', '스킬 1')).length === 1, 'Esc는 그만두기(1 그대로, 키 바꾸기 화면에 남는다)');
    await game.startSolo();
    await game.wait(1200);
    const before = await game.state();
    await game.page.keyboard.press('1');
    await game.wait(700);
    const after = await game.state();
    check(after.mana < before.mana, `게임에서 1이 스킬 1을 쓴다 (마나 ${before.mana} → ${after.mana})`);
    await game.shot('key-1', '스킬 칸 글자가 1');
    await leaveGame(game);
    await game.until(s => !s.playing, 8000);
    if ((await game.find('처음 키로')).length === 0) {
      await menuPage(game, '설정');
      await game.press('키 바꾸기');
    }
    await game.press('처음 키로');
    check((await game.find('Q', '스킬 1')).length === 1, '[처음 키로]로 Q로 돌아온다');
  }

  // Online without a cloud project: a plain message.
  // [함께 하기] picks a character first since T3, then [온라인 방 만들기] picks the world and [방 열기] opens it.
  await menuPage(game, '함께 하기');
  const together = (await game.title()).characters || [];
  if (together.length > 0) await game.press(together[0].split('|')[0]);
  else {
    await game.press('새 캐릭터');
    await game.press('만들기');
  }
  labels = (await game.buttons()).map(b => b.label);
  check(labels.includes('온라인 방 만들기') && labels.includes('코드로 참가'), '[함께 하기]에서 캐릭터를 고르면 [온라인 방 만들기]·[코드로 참가]');
  await game.press('온라인 방 만들기');
  if (!(await game.title()).world) {
    await game.press('새 월드');
    await game.press('만들기');
  }
  await game.press('방 열기');
  await game.wait(6000);
  const said = (await game.texts()).status || '';
  check(said.length > 0, `[온라인 방 만들기]가 알림을 띄운다 ("${said.slice(0, 80)}")`);
  await game.shot('online', '온라인 방 만들기 뒤');

  await menuPage(game, '저장 데이터');
  await game.shot('menu-saves', '저장 데이터 목록');
  await game.context.close();

  // The first Tab after starting from the menu by a real click on [혼자 하기] (LOCAL_TASKS.md, 13: the first key
  // once went unheard). Typing in the name field first, as a person would.
  const fresh = await open(browser, run, Profiles.pc, url);
  // The menu may not be drawn yet with the probe on: look again for a few seconds.
  let solo = null;
  for (let i = 0; i < 20 && !(await fresh.find('게임 시작')).length; i++) await fresh.wait(300);
  if (await fresh.press('게임 시작')) {
    // A new character named by typing into its field (T3: [새 캐릭터] → [이름 칸] → [만들기]), then a new world.
    await fresh.press('새 캐릭터');
    await fresh.typeInto('이름 칸', '탭시험');
    await fresh.press('만들기');
    await fresh.press('새 월드');
    await fresh.press('만들기');
    solo = (await fresh.find('혼자 하기'))[0];
    check((await fresh.title()).character === '탭시험', `적은 이름으로 캐릭터를 만든다 (${(await fresh.title()).character})`);
  }
  if (solo) {
    await fresh.press('혼자 하기');
    const started = await fresh.until(s => s.playing, 25000);
    check(!!started, '[혼자 하기]를 눌러 시작한다');
    await fresh.wait(1500);
    await fresh.page.keyboard.press('Tab');
    const opened = await fresh.until(s => s.bag, 2000);
    check(!!opened, '시작한 뒤 처음 누른 Tab으로 가방이 열린다');
    await fresh.shot('first-tab', '첫 Tab으로 연 가방');
  } else {
    check(false, '[게임 시작] → 새 캐릭터 → 새 월드에 [혼자 하기]');
  }
  await fresh.context.close();
}

// ---------------------------------------------------------------- 첫 화면, 이동, 캐기, 놓기, 제작, 목표 (2·3·4·9·18·26·27·28·45단계)
async function basics(browser) {
  note('\n## 첫 화면, 캐기, 놓기, 제작, 목표 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  check(await game.startSolo(), '혼자 하기가 시작된다');
  await game.wait(1500);
  let t = await game.texts();
  const hud = (t.hud || []).join(' | ');
  check((t.hud || []).some(l => /^1일째 06:\d\d 아침/.test(l)), `미니맵 아래에 1일째 아침 (${(t.hud || []).find(l => /일째/.test(l)) || ''})`);
  check(has(hud, 'Lv 1 (0%)'), '경험치 막대에 Lv 1 (0%)');
  // The first goal is picking a class (2026-11-09), which startSolo does, so stones are the second.
  check(/목표 2\/\d+: 돌 10개 모으기 \(0\/10\)/.test(hud), `목표 목록에 클래스 다음 목표와 진행도 (${(hud.match(/목표[^|]*/) || [''])[0]})`);
  check(has(hud, '보상:'), '목표 아래에 보상');
  // The controls lines began "WASD 이동" (PC) or "왼쪽 스틱 이동" (touch); a goal's hint may still say "공격 스틱".
  check(!/WASD|왼쪽\s스틱|보스 아레나:/.test(hud), '조작법·아레나 방향 줄이 HUD에 없다');
  await game.shot('first', '새 캐릭터 첫 화면');

  let inv = await game.inventory();
  check(inv.worn.Weapon === 'copper_sword', `처음 무기는 구리 검 (${inv.worn.Weapon})`);
  check(items(inv, 'copper_pickaxe') === 1, '가방에 구리 곡괭이');
  // Three to start with and one for the class goal.
  check((inv.consumables || {}).healing_potion === 4, `회복 물약 3개와 클래스 목표 보상 하나 (${(inv.consumables || {}).healing_potion})`);
  check(count(inv, 'torch') === 6 && count(inv, 'mushroom_spore') === 2, `횃불 6, 버섯 포자 2 (${count(inv, 'torch')}, ${count(inv, 'mushroom_spore')})`);

  // Quick slots: 2 is the pickaxe; a click on slot 1 is the sword again and does not swing.
  await game.page.keyboard.press('2');
  await game.wait(600);
  check((await game.state()).weapon === 'copper_pickaxe', '2를 누르면 곡괭이를 든다');
  await game.shot('pickaxe', '곡괭이를 든 모습과 퀵슬롯');
  await game.press('quick 0');
  const swordAgain = await game.state();
  check(swordAgain.weapon === 'copper_sword', '퀵슬롯 1을 누르면 검');
  check(!swordAgain.attacking, '퀵슬롯을 눌러도 휘두르지 않는다');

  // The map: M and the minimap.
  await game.page.keyboard.press('m');
  await game.wait(600);
  check((await game.state()).map, 'M으로 전체 지도가 열린다');
  await game.shot('map', '전체 지도');
  await game.page.keyboard.press('m');
  await game.wait(500);
  check(!(await game.state()).map, 'M으로 닫힌다');
  await game.press('지도');
  check((await game.state()).map, '미니맵을 누르면 전체 지도');
  await game.press('지도 닫기');
  check(!(await game.state()).map, '전체 지도를 누르면 닫힌다');

  // Digging: a wall to the right, the sword first, then the pickaxe.
  await clearRoom(game, 3, 2);
  await game.send('build Wall 1 0; face 1 0');
  await game.send('attack on 1 0');
  // The words float up for a moment, so they are looked for while the attack is held.
  const needs = await game.until(r => (r.floating || []).some(f => has(f, '곡괭이가 필요하다')), 3000, game.texts);
  await game.send('attack off');
  check(!!needs, '검으로 벽을 치면 "곡괭이가 필요하다"');
  check((await game.look(1, 0)).tile === 'Wall', '검으로는 벽이 그대로');
  // Rounded corners (Docs/ArtPipeline.md 둥근 모서리, 2026-11-11): a lone wall rounds all four corners, so the corner
  // layer has tiles round the player.
  const corners = (await game.state()).corners;
  check(corners > 0, `벽 둘레에 둥근 모서리 칸이 있다 (${corners}칸)`);
  inv = await game.inventory();
  const stoneBefore = count(inv, 'stone');
  await game.page.keyboard.press('2');
  await game.wait(400);
  await game.send('attack on 1 0');
  await game.wait(900);
  await game.shot('crack', '곡괭이로 치는 중(금)');
  let broke = null;
  for (let i = 0; i < 20 && !broke; i++) {
    await game.wait(300);
    if ((await game.look(1, 0)).tile !== 'Wall') broke = true;
  }
  await game.send('attack off');
  check(!!broke, '곡괭이로 벽이 부서진다');
  inv = await game.inventory();
  check(count(inv, 'stone') > stoneBefore, `돌이 들어온다 (${stoneBefore} → ${count(inv, 'stone')})`);
  check((await game.allText()).includes('획득: 돌'), '"획득: 돌"이 뜬다');

  // The first goal: ten stones.
  await game.send(`give stone ${Math.max(0, 10 - count(inv, 'stone'))}`);
  await game.wait(1500);
  t = await game.texts();
  check((t.acquired || []).some(l => has(l, '목표 달성: 돌 10개 모으기')), '"목표 달성: 돌 10개 모으기"');
  check(/목표 3\//.test((t.hud || []).join(' ')), '다음 목표로 넘어간다');
  // Where this player has got to, kept on the device for the feedback form (Feedback, Docs/Release.md 의견 단추).
  const steps = (await game.state()).steps || '';
  check(/로드/.test(steps) && /첫 채굴/.test(steps), `기기 안 단계 기록에 로드와 첫 채굴 (${steps})`);
  await game.shot('goal', '첫 목표를 이룬 뒤');

  // Placing a stone wall from the bag, then a workbench made and placed.
  await game.send('give stone 30; face 1 0');
  await bagTab(game, '재료·제작');
  check((await game.state()).target, '가방을 열면 놓일 칸에 틀이 그려진다');
  await game.shot('bag-materials', '가방 [재료·제작]과 놓일 칸의 틀');
  await game.press('놓기', /^돌 ×/);
  check((await game.look(1, 0)).tile === 'Wall', '[놓기]로 바라보는 칸에 돌벽');
  await game.send('build Floor 1 0');
  await game.press('만들기', /^작업대/);
  inv = await game.inventory();
  check(count(inv, 'workbench') >= 1, '돌로 작업대를 만든다');
  await game.press('놓기', '작업대 ×');
  check((await game.look(1, 0)).tile === 'Workbench', '작업대를 놓는다');
  await game.send('give copper_ore 12');
  await game.send('give copper_bar 6');
  await game.wait(300);
  const swordsBefore = items(await game.inventory(), 'copper_sword');
  // The copper sword is the workbench's (U6: the bag keeps what is made by hand): its window by [작업대 열기] over it.
  check(await stationTab(game, '구리 검'), '작업대 위 [작업대 열기]로 연 작업대 창에 구리 검');
  await game.press('만들기', /^구리 검/);
  // Gear takes time by hand (2026-11-09): a bar fills for 3 seconds while the player stays by the workbench.
  await game.wait(800);
  check(/만드는 중: 구리 검/.test(await game.allText()), '구리 검은 바로 나오지 않고 "만드는 중: 구리 검"과 막대가 보인다');
  await game.shot('bag-crafting', '작업대 창: 만드는 중의 막대와 [그만]');
  const swordDone = await game.until(i => items(i, 'copper_sword') + (i.worn.Weapon === 'copper_sword' ? 1 : 0) > swordsBefore, 5000, game.inventory);
  check(!!swordDone, '작업대 곁에서 3초 뒤 구리 검이 나온다');
  await game.shot('bag-crafted', '작업대 창의 제작 목록');
  // [만들 수 있는 것만]: the list shrinks to what the bag and the stations near make now, and back.
  const all = (await game.find('만들기')).length;
  check(await game.press('만들 수 있는 것만'), '[만들 수 있는 것만]을 누른다');
  const some = (await game.find('만들기')).length;
  check(some > 0 && some < all, `만들 수 있는 것만 남는다 (${all} → ${some})`);
  await game.shot('bag-craftable', '만들 수 있는 것만 본 제작 목록');
  await game.press('모두 보기');

  // A chest beside it: the chest tab, put in and take out. Placed from the bag's [재료·제작], as the workbench was.
  await game.send('screen off; give chest 1; face -1 0');
  await game.wait(300);
  await bagTab(game, '재료·제작');
  await game.press('놓기', '상자 ×');
  check((await game.look(-1, 0)).tile === 'Chest', '상자를 놓는다');
  check(await bagTab(game, '상자'), '상자 곁에서 [상자 열기]로 상자 창이 열린다(U3)');
  await game.press('넣기', /^돌 ×/);
  check(((await game.look(-1, 0)).chest || {}).stone > 0, '[넣기]로 상자에 돌이 들어간다');
  await game.shot('bag-chest', '상자 창');
  await game.press('꺼내기', /^돌 ×/);
  check(!((await game.look(-1, 0)).chest || {}).stone, '[꺼내기]로 다시 가방에');
  // [상자에 넣기] (2026-11-11, Docs/Research2026-11.md 후보 8): what a chest nearby holds already goes in whole;
  // what none holds, and what the player locked, stay in the bag.
  await game.send('fill -1 0 stone 1; fill -1 0 slime_gel 1; give slime_gel 4; give copper_ore 3');
  await game.wait(800);
  // Every material is in the bag's one grid (U6); a picked one's card has [잠그기].
  await bagTab(game, '장비');
  check(await pick(game, /^슬라임 젤 ×/), '가방 격자에서 슬라임 젤을 고른다');
  check(await game.press('잠그기'), '고른 재료의 [잠그기]를 누른다');
  check((await game.find('잠금 풀기')).length === 1, '잠그면 [잠금 풀기]로 바뀐다');
  await game.shot('bag-lock', '잠근 슬라임 젤');
  await bagTab(game, '상자');
  check(await game.press('상자에 넣기'), '상자 창에 [상자에 넣기]가 있다');
  await game.wait(800);
  let stashed = await game.inventory();
  const inChest = (await game.look(-1, 0)).chest || {};
  check(count(stashed, 'stone') === 0 && inChest.stone > 1, `상자에 이미 있는 돌은 모두 상자로 (가방 ${count(stashed, 'stone')}, 상자 ${inChest.stone})`);
  check(count(stashed, 'slime_gel') >= 4, `잠근 슬라임 젤은 가방에 남는다 (${count(stashed, 'slime_gel')})`);
  check(count(stashed, 'copper_ore') >= 3, `상자에 없는 구리 광석은 남는다 (${count(stashed, 'copper_ore')})`);
  await game.shot('bag-stash', '[상자에 넣기] 뒤');
  await bagTab(game, '장비');
  await pick(game, /^슬라임 젤 ×/);
  await game.press('잠금 풀기');
  await closeBag(game);

  // A torch from the quick slot in front.
  await game.send('build Floor 0 1; face 0 1');
  await game.wait(300);
  await game.page.keyboard.press('4');
  await game.wait(600);
  check((await game.look(0, 1)).tile === 'Torch', '퀵슬롯 4로 횃불을 앞에 놓는다');
  await game.shot('torch', '놓은 횃불의 빛');
  await game.context.close();
}

// ---------------------------------------------------------------- 가방: 드랍, 장착, 레벨 제한, 룬, 버리기, 회복 (M3b, 3·39단계)
async function bag(browser) {
  note('\n## 가방, 드랍, 회복 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await clearRoom(game, 2, 2);

  await game.send('drop item iron_sword rare 2');
  await game.wait(1500);
  let inv = await game.inventory();
  check(items(inv, 'iron_sword') === 1, '발밑의 철 검을 줍는다');
  check((await game.allText()).includes('획득:'), '"획득: …"이 뜬다');
  // Counted from what the bag holds before (the start may already have given a goal's reward potion).
  const potionsBefore = inv.consumables.healing_potion || 0;
  await game.send('drop rune; drop potion healing_potion');
  await game.wait(1500);
  inv = await game.inventory();
  check(inv.runes === 1, '룬을 줍는다');
  check(inv.consumables.healing_potion === potionsBefore + 1, `물약을 줍는다 (${potionsBefore} → ${inv.consumables.healing_potion})`);

  await bagTab(game, '장비');
  check(await pick(game, /철 검/), '가방 격자에서 철 검 칸을 고른다');
  const gated = await game.find(/^Lv\d+$/, '철 검');
  check(gated.length === 1, `레벨이 모자란 철 검에는 [장착] 대신 "${gated[0] && gated[0].label}"`);
  await game.shot('bag-gear', '가방 [장비] 격자와 고른 칸의 설명(레벨 제한)');
  // A description under the pointer, over the sword's square.
  const square = (await game.find(/철 검/, '소지품'))[0];
  if (square) {
    await game.page.mouse.move(square.cx, square.cy);
    await game.wait(700);
    await game.shot('tooltip', '칸에 마우스를 올린 설명');
  }
  await game.send('xp 1300');
  await game.wait(1500);
  const t = await game.texts();
  check((await game.state()).level >= 5 && (has(t.banner, '레벨') || (t.acquired || []).length >= 0), `경험치로 레벨이 오른다 (Lv ${(await game.state()).level}, 배너 "${t.banner || ''}")`);
  await game.press('장착', '철 검');
  check((await game.inventory()).worn.Weapon === 'iron_sword', '[장착]으로 철 검을 든다');
  // [정렬]: gear in slot order (weapons first), the higher level first within a slot.
  await game.send('drop item iron_helmet; drop item mithril_sword');
  await game.wait(1500);
  check(await game.press('정렬'), '[정렬]을 누른다');
  await game.wait(500);
  const order = (await game.inventory()).items.map(i => [i.slot, -i.level]);
  const sorted = order.every((pair, i) => i === 0 || order[i - 1][0] < pair[0] || (order[i - 1][0] === pair[0] && order[i - 1][1] <= pair[1]));
  check(sorted && order.length >= 3, `[정렬]하면 장비가 칸 종류, 높은 레벨 순 (${(await game.inventory()).items.map(i => i.base).join(', ')})`);
  await game.shot('bag-sorted', '[정렬]한 가방');
  // The rune into the sword's socket: pick the rune's square, then the sword's, then [끼우기].
  const runeButton = (await game.buttons()).find(b => b.shown && / 룬 ×1$/.test(b.label));
  if (runeButton) {
    await game.press(runeButton.label);
    await pick(game, /철 검/, '착용');
    const inserted = await game.press('끼우기', null, { quiet: true });
    const socketed = await game.until(i => i.runes === 0, 3000, game.inventory);
    check(inserted && !!socketed, '룬을 고르고 [끼우기]로 소켓에 넣는다');
  } else {
    check(false, '가방에 룬 단추가 보인다');
  }
  await game.shot('bag-rune', '룬을 끼운 뒤');
  // Throwing away and picking up again.
  // A thrown-away item lands 1.2 tiles ahead and can be picked up again after 5 seconds, by walking onto it.
  const swords = items(await game.inventory(), 'copper_sword');
  await game.send('face 1 0');
  await game.wait(300);
  await pick(game, /구리 검/);
  await game.press('버리기', '구리 검');
  check(items(await game.inventory(), 'copper_sword') === swords - 1, '[버리기]로 구리 검을 버린다');
  await game.wait(2000);
  await game.send('goto 1 0');
  await game.wait(1000);
  check(items(await game.inventory(), 'copper_sword') === swords - 1, '버린 바로 뒤에는 밟아도 줍지 않는다');
  await game.wait(3500);
  check(items(await game.inventory(), 'copper_sword') === swords, '5초가 지나면 그 위에서 다시 줍는다');
  await game.send('goto -1 0; face off');
  // A click inside the bag does not swing: on the empty space near the window's bottom, under the [장비] tab.
  const inBag = (await game.buttons()).find(b => b.shown && b.label === '장비');
  const bagBox = await game.canvas();
  await game.page.mouse.move(inBag.cx, bagBox.top + bagBox.height * 0.9);
  await game.page.mouse.down();
  await game.wait(500);
  const clicking = await game.state();
  await game.page.mouse.up();
  check(!clicking.attacking, '가방이 열린 동안 눌러도 공격하지 않는다');
  await closeBag(game);

  // Healing: on its own after a while, and the potion key.
  await game.send('hurt 40');
  await game.wait(400);
  const hurt = await game.state();
  const potionsHeld = (await game.inventory()).consumables.healing_potion || 0;
  await game.page.keyboard.press('c');
  await game.wait(2600);
  const drunk = await game.state();
  check(drunk.health > hurt.health + 20, `C로 물약을 마시면 찬다 (${hurt.health} → ${drunk.health})`);
  const potionsLeft = (await game.inventory()).consumables.healing_potion || 0;
  check(potionsLeft === potionsHeld - 1, `물약이 하나 준다 (${potionsHeld} → ${potionsLeft})`);
  await game.shot('potion', '물약을 마신 뒤(물약 칸이 어둡다)');
  await game.send('hurt 30');
  await game.wait(500);
  const low = await game.state();
  await game.wait(9000);
  check((await game.state()).health > low.health, `맞고 몇 초 뒤 생명력이 저절로 찬다 (${low.health} → ${(await game.state()).health})`);

  // Falling and getting up at the start.
  await game.send('goto 2 0; hurt 99999');
  await game.wait(800);
  const fell = await game.texts();
  check((fell.hud || []).some(l => has(l, '쓰러졌습니다')), 'HUD에 "쓰러졌습니다"');
  await game.shot('fallen', '쓰러진 화면');
  const up = await game.until(s => !s.dead, 9000);
  check(!!up && Math.abs(up.x - up.spawnX) < 2 && Math.abs(up.y - up.spawnY) < 2 && up.health === up.maxHealth, '5초쯤 뒤 시작 지점에서 일어난다');
  await game.context.close();
}

// ---------------------------------------------------------------- 몬스터와 싸움 (M2, 2·8·20·21·30·47·48단계)
async function combat(browser) {
  note('\n## 몬스터와 싸움 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  // Out in a room of the world: the spawn's village sets back a monster put inside it (World.KeepOutOfPlaces).
  await game.send('goto room pack any 0');
  await game.wait(900);
  await clearRoom(game, 5, 3);

  await game.send('spawn slime 2.5 0');
  await game.wait(1800);
  await game.shot('slime-windup', '다가와 빨갛게 깜박이는 슬라임');
  const hp = (await game.state()).health;
  await game.wait(1500);
  check((await game.state()).health < hp, '슬라임이 다가와 친다');
  await game.send('heal; attack on 1 0');
  const killed = await game.until(s => s.monsters === 0, 8000);
  await game.send('attack off');
  check(!!killed, '슬라임을 잡으면 사라진다');
  check((await game.state()).experience > 0, '잡으면 경험치가 오른다');

  // Every monster side by side, the world paused for the picture.
  const monsters = ['slime', 'spore_shooter', 'cave_beetle', 'crystal_bat', 'crystal_wisp', 'myconid', 'glow_bat', 'ice_slime', 'frost_wisp', 'magma_slime', 'fire_bat', 'void_wisp', 'abyss_stalker'];
  await game.send('clear');
  await game.send(monsters.map((m, i) => `spawn ${m} ${(i % 7) * 1.4 - 4.2} ${i < 7 ? 1.6 : -1.6} 5000`).join(';'));
  await game.wait(250);
  await game.send('speed 0');
  await game.wait(1000);
  await game.shot('monsters', '몬스터 열세 종류');
  await game.send('speed 1; clear');
  await game.wait(800);

  // Bow and staff shoot.
  // An arrow lives a fraction of a second, so the proof is a slime hit four tiles off, out of a sword's reach. On
  // fresh floor, away from where the gallery's monsters pushed the player about.
  await game.send('heal; goto room pack any 1');
  await game.wait(900);
  await clearRoom(game, 5, 2);
  for (const [weapon, name] of [['copper_bow', '활'], ['copper_staff', '지팡이']]) {
    await game.send(`equip ${weapon}; spawn slime 4 0 5000; speed 0`);
    await game.wait(300);
    await game.send('speed 1; attack on 1 0');
    const shot = await game.until(s => s.hurtMonsters > 0, 3000);
    await game.shot(`ranged-${weapon}`, `${name}로 쏘기`);
    await game.send('attack off; clear');
    check(!!shot, `${name}를 들면 4칸 떨어진 슬라임을 맞힌다`);
  }
  await game.send('equip copper_sword');

  // The music turns urgent in a fight and calms down after (2026-11-09): the field's tune and its fight version.
  await game.send('heal; clear');
  await game.until(t => /^tune_[a-z]+$/.test(t.music || ''), 9000);
  let tune = (await game.state()).music;
  await game.send('spawn slime 3 0 5000');
  const urgent = await game.until(t => t.music === `${tune}_battle`, 4000);
  check(!!urgent, `싸움이 붙으면 그 지역 곡이 전투판으로 (${tune} → ${(urgent || await game.state()).music})`);
  await game.send('clear');
  const calm = await game.until(t => t.music === tune, 12000);
  check(!!calm, `싸움이 끝나고 몇 초 뒤 평소 곡으로 (${(calm || await game.state()).music})`);

  // Four skills pressed at once all go. A new character knows only each class's first skill: all are taught first,
  // and the new slots reach the screen a moment later. The four (whirlwind, war cry, fireball, flame brand) cost
  // 10 + 15 + 5 + 15 = 45 mana: with exactly that much, all four leave almost none.
  await game.send('teach');
  await game.until(inv => (inv.skills || '').split(',').length === 4, 3000, game.inventory);
  await game.wait(800);
  await game.send('heal; spawn slime 2 0 5000; spawn slime -2 0 5000; mana 45');
  for (const key of ['q', 'e', 'r', 'f']) await game.page.keyboard.down(key);
  await game.wait(150);
  for (const key of ['q', 'e', 'r', 'f']) await game.page.keyboard.up(key);
  await game.wait(150);
  const after = await game.state();
  await game.shot('skills', 'Q E R F를 함께 누른 뒤(칸이 모두 어둡다)');
  check(after.mana < 5, `Q E R F를 거의 함께 눌러도 넷 다 나간다 (마나 45 → ${after.mana})`);
  await game.wait(800);
  await game.shot('burning', '불붙은 슬라임(원소)');
  await game.send('clear');

  // Falling to a monster's hit shows the hurt edge.
  await game.send('spawn magma_slime 1.5 0 5000');
  await game.wait(2500);
  await game.shot('burned', '용암 슬라임에 맞아 불타는 나');
  await game.send('clear; heal');
  await game.context.close();
}

// Each boss attack's first phase, from the sheet ("boss/attack" → 1, 2 or 3).
const BossFirstPhase = Object.fromEntries(fs.readFileSync(path.join(__dirname, '..', '..', 'Assets', '_Project', 'Data', 'Bosses', 'boss_attacks.csv'), 'utf8')
  .split('\n').slice(1).filter(l => l.trim()).map(l => l.split(','))
  .map(c => [`${c[0]}/${c[1]}`, c[3] ? Math.min(...c[3].split('|').map(Number)) : 1]));

// A phase opens with the boss's own finisher (2026-12-25), longer than any fixed wait, and no other attack can be asked of
// it until that is over: waits for it, keeping the player on their feet.
async function opened(game, ms = 45000) {
  const end = Date.now() + ms;
  let calm = 0, s = null;
  while (Date.now() < end) {
    s = await game.state();
    calm = !/^(|Roar|Announce)$/.test(s.bossState) && !s.finisherStage && !s.scene && !s.interlude && !s.warningSign ? calm + 1 : 0;
    if (calm >= 2) return s;
    await game.send('heal 100000');
    await game.wait(250);
  }
  return s;
}

// A finisher's sign and marks come beat by beat: the moment both are up, or null when that never comes.
const signed = (game, ms = 6000) => game.until(t => t.warningSign && t.marksShown > 0, ms);
// The same for any attack: one read of the clock can fall between two of its beats.
const told = async (game, strong, marked = true) =>
  (strong ? await signed(game) : marked ? await game.until(t => t.marksShown > 0, 2500) : null) || await game.state();

// Health past the most there is lasts one tick (World.Heal), so a player who has to outlive a whole string of blows is
// healed over and over from the page itself, which holds nothing else up.
async function tended(game) {
  await game.page.evaluate(() => {
    clearInterval(window.tending);
    window.tending = setInterval(() => window.unityInstance.SendMessage('Game', 'Playtest', 'heal'), 120);
  });
}

// ---------------------------------------------------------------- 보스 여덟 (M3, 19·31·40단계)
async function bosses(browser) {
  note('\n## 보스 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  // Up to the level the void gear is worn at, so the fights last through all their checks (at level 9 the bosses of
  // level 23 to 34 knocked the player down and every check after it failed, 2026-11-27).
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  let s = await game.state();
  // The other three sleep in lairs of their own (A4) and are not in the world until their door is opened: "goto boss" below.
  check(['cave_warden', 'crystal_queen', 'tide_serpent', 'antlion', 'mad_general'].every(id => s.bosses.includes(id)), `들판의 보스 다섯이 월드에 있다 (${s.bosses})`);

  // Leaving the arena puts the boss back as it was.
  await game.send('goto boss cave_warden');
  await game.wait(2500);
  await game.send('boss cave_warden hurt 0.2');
  await game.send('goto spawn');
  await game.wait(7000);
  s = await game.state();
  const warden = (s.bosses.match(/cave_warden:(\d+)\/(\d+):p(\d):(\w+)/) || []);
  check(warden[1] === warden[2], `아레나를 떠나 5초가 지나면 보스가 처음 상태로 (${warden.slice(1).join(' ')})`);

  for (const [id, name] of [['cave_warden', '동굴 수호자'], ['crystal_queen', '수정 거미 여왕'], ['lava_titan', '용암 거인'], ['void_lord', '공허의 군주'], ['tide_serpent', '물살 뱀'], ['antlion', '개미귀신'],
    // The two bosses of the places (2026-11-11, the content audit: they were not yet checked).
    ['mad_general', '미쳐 버린 장군 모르그'], ['crown_wraith', '왕관의 망령']]) {
    await game.send(`heal; goto boss ${id}`);
    // The first time a boss comes in its name card shows (the report gives "id|name|title", Playtest "entrance"); seen
    // before, the old banner.
    const woke = await game.until(t => has(t.banner, '등장') || has(t.entrance, name), 6000, game.texts);
    check(!!woke, `${name}: "${name} 등장!" 배너나 이름 카드 (${woke ? woke.banner || woke.entrance : '없음'})`);
    const theme = await game.until(t => t.music === `boss_${id}_1`, 4000);
    check(!!theme, `${name}: 보스 곡 1페이즈 (${(theme || await game.state()).music})`);
    await game.wait(2500);
    await game.shot(`boss-${id}`, `${name} 싸움(예고 장판, 체력 막대)`);
    // Winding up, it gives one of the five warnings (World.TellOf, Docs/Bosses.md 전조 말, 2026-11-11).
    const telling = await game.until(t => new RegExp(`${id}:\\d+/\\d+:p\\d:Telegraph:\\w+:(Area|Dash|Gather|Barrage|Call)`).test(t.bosses || ''), 8000);
    const tell = ((telling || {}).bosses || '').match(new RegExp(`${id}:\\d+/\\d+:p\\d:Telegraph:(\\w+):(\\w+)`));
    check(!!tell, `${name}: 예고하는 동안 전조 종류가 정해져 있다 (${tell ? `${tell[1]} → ${tell[2]}` : '없음'})`);
    if (tell) await game.shot(`boss-${id}-tell`, `${name} 예고: ${tell[1]}(${tell[2]})`);
    await game.send(`heal; boss ${id} hurt 0.36`);
    const two = await game.until(t => has(t.banner, '2페이즈'), 3000, game.texts);
    check(!!two, `${name}: 체력 66% 아래에서 "2페이즈!"`);
    // Past the roar, the first attack is one phase 2 brought (2026-11-09).
    const opener = await game.until(t => new RegExp(`${id}:\\d+/\\d+:p2:(?!Roar)\\w+:(?!-)`).test(t.bosses || ''), 14000);
    const first = ((opener || {}).bosses || '').match(new RegExp(`${id}:\\d+/\\d+:p2:\\w+:(\\w+)`));
    check(!!first && BossFirstPhase[`${id}/${first[1]}`] === 2, `${name}: 2페이즈는 새 공격으로 연다 (${first ? first[1] : '없음'})`);
    // The song that played as the finisher opened the phase plays on through it; the phase's own comes in after it.
    await opened(game);
    const second = await game.until(t => t.music === `boss_${id}_2`, 3000);
    check(!!second, `${name}: 2페이즈에 곡도 바뀐다 (${(second || await game.state()).music})`);
    await game.wait(2500);
    await game.send(`heal; boss ${id} hurt 0.34`);
    const three = await game.until(t => has(t.banner, '3페이즈'), 3000, game.texts);
    await game.wait(2500);
    await game.shot(`boss-${id}-3`, `${name} 3페이즈`);
    if (id === 'cave_warden' || id === 'crystal_queen') check(!!three, `${name}: 체력 33% 아래에서 "3페이즈!"`);
    if (three) {
      await opened(game);
      const third = await game.until(t => t.music === `boss_${id}_3`, 3000);
      check(!!third, `${name}: 3페이즈 곡 (${(third || await game.state()).music})`);
    }
    // What the bag holds before the kill: a boss falling beside the player can drop its loot where the player stands,
    // and it is picked up at once.
    const held = inv => (inv.items || []).length + Object.values(inv.materials || {}).reduce((a, b) => a + b, 0) + Object.values(inv.consumables || {}).reduce((a, b) => a + b, 0);
    const before = held(await game.inventory());
    const lay = (await game.state()).lootAll || 0;
    await game.send(`heal; boss ${id} hurt 1`);
    const dead = await game.until(t => has(t.banner, '처치'), 4000, game.texts);
    check(!!dead, `${name}: "${name} 처치!" 배너`);
    await game.wait(1200);
    const after = await game.state();
    const gained = held(await game.inventory()) - before;
    // It falls wherever its last blow took it, so all the floor is counted, not only what lies near.
    const fell = (after.lootAll || 0) - lay;
    check(fell > 0 || gained > 0, `${name}: 잡으면 떨어뜨린다 (바닥 ${fell}개, 가방에 든 것 +${gained})`);
    await game.shot(`boss-${id}-drops`, `${name}의 드랍`);
  }
  await game.context.close();
}

// ---------------------------------------------------------------- 보스의 새 패턴(2026-11-09): 고리, 십자, 연쇄 폭발, 나선, 나눠 맞기
async function patterns(browser) {
  note('\n## 보스 패턴 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  const uses = [
    ['cave_warden', 'shockwave', '둘레 도미노(둘레의 기둥이 차례로 쓰러진다)'], ['cave_warden', 'rock_trail', '기둥 줄 눕히기(기둥 줄이 옆으로 눕는다)'],
    ['crystal_queen', 'crystal_cross', '수정 십자(닿은 수정마다 네 갈래)'], ['crystal_queen', 'venom_share', '왕관의 빛(마주 선 수정 둘)'], ['crystal_queen', 'shard_ring', '수정 가시(꺾여 도는 세모 빛)'],
    ['void_lord', 'event_horizon', '사건의 지평선(문이 삼킴)'],
    ['tide_serpent', 'whirlpool', '물살 뱀의 소용돌이(몸이 물에서 솟아 한 바퀴 돌아 들어간다)'], ['tide_serpent', 'tidal_trail', '물살 뱀의 밀물(물가가 세 번 밀려온다)'],
    ['antlion', 'pit', '개미귀신의 개미지옥(멀리 있는 사람 발밑)'], ['antlion', 'quicksand', '개미귀신의 모래늪(가운데 꺼짐 → 조여드는 고리)'],
    ['tide_serpent', 'water_jet', '물살 뱀의 물줄기(물가 한 점에서 쓸고 간다)', 2],
  ];
  let woken = '';
  for (const [id, attack, name, least = 1] of uses) {
    if (woken !== id) {
      await game.send(`heal; goto boss ${id}`);
      await game.until(t => has(t.banner, '등장') || has(t.entrance, id), 6000, game.texts);
      if (!woken) {
        // A boss's ground (2026-11-28): a field monster put beside the player in the arena is set back outside it.
        await game.send('spawn slime 1.5 0');
        await game.wait(500);
        const g = await game.state();
        check(g.onBossGround && g.bossGroundMobs === 0, `보스 둘레에 일반 몬스터가 남지 않는다 (둘레 안 ${g.onBossGround}, 몬스터 ${g.bossGroundMobs})`);
      }
      woken = id;
    }
    await game.wait(1500);
    // Its later phases have more of it.
    if (least >= 2) { await game.send(`heal 100000; boss ${id} hurt 0.4`); await game.wait(2500); await opened(game); }
    await game.send(`heal 100000; boss ${id} use ${attack}`);
    await game.wait(attack.endsWith('spiral') ? 1200 : 450);
    const s = await game.state();
    check(attack.endsWith('spiral') ? s.bossShots > 0 : s.hazards >= least, `${name}: 예고가 깔린다 (장판 ${s.hazards}, 탄 ${s.bossShots})`);
    await game.shot(`pattern-${attack}`, name);
    await game.wait(1200);
    await game.shot(`pattern-${attack}-land`, `${name}이 떨어진 자리`);
  }
  await game.context.close();
}

// ---------------------------------------------------------------- 페이즈 템포와 강화 (2026-11-28, Docs/BossRedesign.md R1)
// A later phase winds up quicker and its attacks come stronger (bosses.csv tempo, boss_attacks.csv boost); a finisher is
// named under the boss bar while it winds up. The samurai: its iai in phase 1 and 3, the triple draw become five in
// phase 3, and the last finisher's name.
async function tempo(browser) {
  note('\n## 페이즈 템포와 강화 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss shrine_samurai');
  await tended(game);
  await game.until(t => has(t.banner, '시구레') || has(t.entrance, '시구레'), 8000, game.texts);
  await game.wait(2500);
  await game.send('heal; boss shrine_samurai use iai');
  await game.wait(150);
  let s = await game.state();
  check(s.bossPhase === 1 && Math.abs(s.bossTelegraph - 0.9) < 0.01, `1페이즈 거합 베기의 예고는 시트 그대로 0.9초 (페이즈 ${s.bossPhase}, ${s.bossTelegraph})`);
  await game.wait(2500);
  await game.send('heal; boss shrine_samurai hurt 0.7');
  await game.until(t => t.bossPhase === 3, 4000);
  await game.wait(3000);
  await game.send('heal; boss shrine_samurai use iai');
  await game.wait(150);
  s = await game.state();
  check(s.bossPhase === 3 && Math.abs(s.bossTelegraph - 0.9 * 0.8) < 0.01, `3페이즈 거합 베기의 예고는 0.72초(시구레 템포 0.9·0.8) (페이즈 ${s.bossPhase}, ${s.bossTelegraph})`);
  await game.wait(2500);
  await game.send('heal; boss shrine_samurai use ougi');
  // The name is written large first (nameWritten); the band comes under the bar as that goes.
  s = (await game.until(t => t.finisherShown, 4000)) || await game.state();
  const ougi = nameOf('shrine_samurai', 'ougi');
  check(s.finisher === ougi && s.finisherShown, `필살기 이름 띠: 「${ougi}」 (${s.finisher}, 보임 ${s.finisherShown})`);
  await game.shot('tempo-finisher', `${ougi}의 이름 띠(보스 막대 밑)`);
  await game.wait(3000);
  // R1b (2026-11-28): the late iai of phase 3 waits past its telegraph by a roll only the host knows; its mark fills in
  // the telegraph's time and then blinks while it waits, and the hilt flashes on the host's cue just before it lands.
  let cues = (await game.state()).cues;
  await game.send('heal; boss shrine_samurai use iai');
  await game.wait(120);
  s = await game.state();
  check(s.bossAttack === 'iai' && s.bossWait >= 0.5 * 0.4 - 0.03, `3페이즈 거합은 예고보다 늦게 떨어진다(더 기다림 ${s.bossWait.toFixed(2)}초, 0.2~0.5)`);
  await game.wait(Math.round((s.bossTelegraph + 0.05) * 1000));
  s = await game.state();
  check(s.heldFill >= 0.99 && s.heldBlinked, `늦은 거합의 표시는 예고 길이에 다 차고 깜박이며 기다린다(채움 ${s.heldFill}, 깜박임 ${s.heldBlinked}, ${s.heldWhy})`);
  await game.shot('tempo-late', '늦은 거합: 표시가 다 찬 뒤 깜박이며 기다린다');
  await game.wait(900);
  s = await game.state();
  check(s.cues > cues, `내려치기 직전 단서(Cue)가 화면에 왔다 (${cues} → ${s.cues})`);
  await game.wait(2000);
  // The noto counter: the blossom over it while it waits; struck, it answers at once.
  // (The stance is 1.3 s in phase 3: struck first, pictured after.)
  await game.send('heal; boss shrine_samurai use noto');
  await game.wait(300);
  s = await game.state();
  check(s.bossAttack === 'noto' && s.badge === 'sakura', `납도 자세 위에 벚꽃 표지 (${s.bossAttack}, ${s.badge})`);
  await game.send('heal; boss shrine_samurai strike');
  await game.wait(100);
  s = await game.state();
  check(s.bossCountered, `납도 자세에 때리면 반격한다 (${s.bossCountered}, ${s.bossState})`);
  await game.shot('tempo-counter', '납도 반격: 사방 일섬 셋');
  await game.wait(2500);
  await game.send('heal; boss shrine_samurai use noto');
  await game.wait(300);
  await game.shot('tempo-noto', '납도 반격 자세와 벚꽃 표지');
  await game.wait(2500);
  // The five-fold draw (last: it may fell the player): four more runs to come as the first winds up.
  await game.send('heal; boss shrine_samurai use sanren');
  await game.wait(100);
  s = await game.state();
  check(s.bossAttack === 'sanren' && s.bossChargesLeft === 4, `3페이즈 오연 발도: 첫 돌진 뒤에 네 번 더 (${s.bossAttack}, 남은 ${s.bossChargesLeft})`);
  await game.shot('tempo-five', '오연 발도의 첫 예고');
  await game.context.close();

  // The black knight (R1b): its hammer waits from phase 2; in phase 3 the helmet comes off, and its colour blows show a
  // red (come close) or blue (get away) sign with their marks in that colour.
  note('\n## 흑철 기사 늦은 망치·색 표지 (PC)\n');
  const knight = await open(browser, run, Profiles.pc, url);
  await knight.startSolo();
  await knight.wait(1200);
  await knight.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await knight.send('heal; goto boss black_knight');
  await knight.until(t => has(t.banner, '발두인') || has(t.entrance, '발두인'), 8000, knight.texts);
  await knight.wait(4000);
  await knight.send('heal; boss black_knight hurt 0.7');
  await knight.until(t => t.bossPhase === 3, 5000);
  await knight.wait(800);
  s = await knight.state();
  check(s.helmets >= 1, `3페이즈에 투구가 벗겨져 떨어진다 (${s.helmets})`);
  await knight.shot('tempo-helmet', '3페이즈: 투구를 벗은 발두인과 떨어진 투구');
  await knight.wait(3000);
  await knight.send('heal; boss black_knight use smash');
  await knight.wait(120);
  s = await knight.state();
  check(s.bossAttack === 'smash' && s.bossWait >= 0.6 * 0.4 - 0.03, `3페이즈 망치는 예고보다 늦게 떨어진다(더 기다림 ${s.bossWait.toFixed(2)}초)`);
  await knight.wait(4500);
  for (const [id, sign, what] of [['crimson', 'near', '붉은 표지(붙어라)'], ['azure', 'far', '푸른 표지(멀어져라)']]) {
    await knight.send(`heal; boss black_knight use ${id}`);
    await knight.wait(600);
    s = await knight.state();
    check(s.bossAttack === id && s.badge === sign, `${what} (${s.bossAttack}, ${s.badge})`);
    await knight.shot(`tempo-${sign}`, what);
    await knight.wait(4000);
  }
  await knight.context.close();
}

// ---------------------------------------------------------------- 광맥 포식자 그룸 (2026-11-12, Docs/Bosses.md)
// Every attack shows its reach on the ground and the boss glows as it winds up (2026-12-03, Docs/Bosses.md 경고 표시: once
// most of them were read from its wind-up alone); a thrown rock and a call lay nothing, so only the glow is checked. The
// strongest add a warning sign. Each attack is called once: a picture mid wind-up and one as it lands.
async function veineater(browser) {
  note('\n## 광맥 포식자 그룸 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss vein_eater');
  await tended(game);
  const woke = await game.until(t => has(t.banner, '그룸') || has(t.entrance, '그룸'), 8000, game.texts);
  check(!!woke, `철곡 광산촌 곁 아레나에서 깨면 "광맥 포식자 그룸 등장" 배너나 이름 카드 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1500);
  await game.shot('vein-awake', '깨어난 그룸');
  // [attack, name, telegraph seconds, strong: true (mark and sign), 'marked' (mark only) or 'glow' (nothing on the ground)]
  const uses = [
    ['claw', '드릴 발톱(뒤로 젖히며 드릴을 든다)', 0.8, 'marked'],
    ['rock_throw', '바위 던지기(웅크려 바위를 들어 올린다, 몸이 빛난다)', 0.9, 'glow'],
    ['tunnel_rush', '굴착 돌진(머리를 낮추고 땅을 긁는다)', 1.0, 'marked'],
    ['burrow', '파고드는 이빨(땅으로 들어가 흙더미가 달려온다, 경고)', 1.6, true],
    // A rain since 2026-11-29 (Docs/FinisherReview.md): rocks one after another round where the player stands.
    ['cave_in', '갱도 붕괴(주먹을 들고 천장에서 바위가 하나씩 쏟아진다, 경고)', 1.2, true],
    ['spike_line', '종유석 솟기(드릴을 땅에 박는다)', 0.9, 'marked'],
    ['frenzy', '광폭 연속 돌진(붉어지고 김을 뿜는다)', 0.9, 'marked'],
    // A plain heavy blow since 2026-11-29 (사람 결정: 그룸 필살기는 페이즈당 하나).
    ['quake', '대지 분쇄(깊이 웅크렸다 뛰어오른다)', 1.8, 'marked'],
    ['call_beetles', '딱정벌레 부르기(천장을 향해 포효, 몸이 빛난다)', 0.9, 'glow'],
  ];
  let phase = 1;
  for (const [attack, name, telegraph, strong] of uses) {
    // An attack of a later phase has its beats only there.
    for (const first = BossFirstPhase[`vein_eater/${attack}`]; phase < first;) {
      phase++;
      await game.send(`heal 100000; clear; boss vein_eater hurt ${phase === 2 ? 0.36 : 0.33}`);
      await game.wait(phase === 2 ? 600 : 2500);
      await game.shot(`vein-phase${phase}`, phase === 2 ? '2페이즈 포효' : '3페이즈(광석이 달아오른다)');
      await opened(game);
    }
    await game.send('heal 100000; clear');
    // After the cave-in's rain the last rocks land first (they keep falling for seconds, 2026-11-29).
    await game.wait(attack === 'spike_line' ? 5000 : 1500);
    await game.send(`heal 100000; boss vein_eater use ${attack}`);
    await game.wait(Math.round(telegraph * (attack === 'burrow' ? 700 : 550)));
    // The cave-in and the frenzy open with holes dug in the floor, drawn as such; their marks follow (2026-12-25).
    if (attack === 'cave_in' || attack === 'frenzy') await game.until(t => (t.marksShown || 0) > 0, 6000);
    const s = (strong === true && await signed(game)) || await game.state();
    const shown = s.marksShown || 0;
    // 'marked': a plain blow marked on the floor, no warning sign (the quake since 2026-11-29).
    if (strong === 'marked') check(shown > 0 && !s.warningSign, `${name}: 바닥 표시만, 경고 표지 없음 (표시 ${shown}, 표지 ${s.warningSign})`);
    else if (strong === 'glow') check(s.bossTell && !s.warningSign, `${name}: 몸이 전조 색으로 빛나고 경고 표지 없음 (빛 ${s.bossTell}, 표지 ${s.warningSign})`);
    else check(shown > 0 && s.warningSign, `${name}: 바닥 표시와 경고 표지가 보인다 (표시 ${shown}, 표지 ${s.warningSign})`);
    if (attack === 'cave_in') {
      // The rocks keep coming, several marked at once, for seconds.
      const later = await game.until(t => (t.marksShown || 0) >= 3, 5000);
      check(!!later, `갱도 붕괴: 돌이 차례로 떨어져 여러 표시가 겹친다 (표시 ${(later || {}).marksShown || shown})`);
      await game.shot('vein-cave_in-rain', '갱도 붕괴: 바위가 하나씩 쏟아지는 중');
    }
    await game.shot(`vein-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 450) + 250);
    await game.shot(`vein-${attack}-land`, `${name} 터진 뒤`);
    if (attack === 'tunnel_rush' || attack === 'burrow') {
      // The way he dug stays open behind him for a while.
      const dug = await game.until(t => (t.trenchesShown || 0) > 0, 3000);
      check(!!dug, `${name}: 지나간 굴이 바닥에 패여 남는다 (굴 ${(dug || {}).trenchesShown || 0})`);
    }
    if (attack === 'call_beetles') {
      const loaded = await game.until(t => (t.loadsShown || 0) > 0, 3000);
      check(!!loaded, `${name}: 딱정벌레가 등에 광석을 지고 온다 (광석 ${(loaded || {}).loadsShown || 0})`);
    }
  }
  const last = await game.state();
  check((last.bosses || '').includes('vein_eater') && (last.bosses || '').includes(':p3:'), `체력을 깎으면 3페이즈 (${last.bosses})`);
  await game.context.close();
}

// ---------------------------------------------------------------- 벚꽃 검귀 시구레 (2026-11-12, Docs/Bosses.md)
// Iaido: every attack is marked on the ground through a long, plain stance; the draw itself is instant. The ultimate
// (오의 천섬) shows a warning sign too. A picture mid stance and one just as the blade comes out.
async function samurai(browser) {
  note('\n## 벚꽃 검귀 시구레 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss shrine_samurai');
  await tended(game);
  const woke = await game.until(t => has(t.banner, '시구레') || has(t.entrance, '시구레'), 8000, game.texts);
  check(!!woke, `잊힌 신전 곁 아레나에서 깨면 "벚꽃 검귀 시구레 등장" 배너나 이름 카드 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1500);
  await game.shot('samurai-awake', '깨어난 시구레');
  // [attack, name, telegraph seconds, strong]
  const uses = [
    ['iai', '거합 베기(웅크려 칼자루에 손)', 0.9, false],
    ['issen', '일섬(먼 사람에게 순식간에 돌진)', 1.1, false],
    ['juji', '십자 베기(상단 자세)', 1.0, false],
    ['sanren', '삼연 발도(돌진 세 번)', 0.9, false],
    ['getsuei', '월광참(초승달 검기 다섯)', 1.0, false],
    ['kaiten', '회전 발도(둘레 원)', 0.9, false],
    ['sakura', '벚꽃 난무(사람마다 허공 베기 넷)', 1.1, false],
    ['shunpo', '순보 일섬(사라졌다 곁에서 베기)', 1.2, false],
    ['ougi', '오의 천섬(곁 원, 경고)', 1.8, true],
  ];
  for (const [attack, name, telegraph, strong] of uses) {
    await game.send('heal 100000; clear');
    await game.wait(1500);
    await game.send(`heal 100000; boss shrine_samurai use ${attack}`);
    // A finisher shows its name for a second before its first mark.
    if (strong) await game.until(t => t.marksShown > 0, 5000);
    await game.wait(Math.round(telegraph * 550));
    const s = await told(game, strong, attack !== 'getsuei');
    if (attack !== 'getsuei') check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    await game.shot(`samurai-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 450) + 60);
    await game.shot(`samurai-${attack}-draw`, `${name} 발도 순간`);
  }
  await game.send('heal 100000; clear; boss shrine_samurai hurt 0.36');
  await game.wait(600);
  await game.shot('samurai-phase2', '2페이즈 기합');
  await game.context.close();
}

// ---------------------------------------------------------------- 흑철 기사 발두인 (2026-11-12, Docs/Bosses.md)
// Slow, heavy blows: every attack is marked on the ground through a long wind-up (the hammer hauled up or drawn back),
// the leap and the judgement show a warning sign too. A picture mid wind-up and one just after the blow lands (cracks,
// dust, the hammer in the floor).
// Boss words (2026-11-30, Docs/Scenario.md): a boss that speaks says its word under its card as it comes in the whole
// way, and its last word as it falls (arenas.csv say/fall). On a PC and on a phone held upright the words fit in
// three lines and the card and band are both on screen.
async function bosstalk(browser) {
  for (const [name, profile] of [['pc', Profiles.pc], ['phone', Profiles.phone]]) {
    note(`\n## 보스 대사 (${name})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
    await game.send('heal; goto boss black_knight');
    const said = await game.until(t => has(t.bossWords, '베지 못한'), 9000, game.texts);
    check(!!said, `${name}: 발두인이 깨며 말한다 "그날 베지 못한 것을…" (${said ? said.bossWords : '없음'})`);
    check(!!said && has(said.entrance, '발두인'), `${name}: 말은 이름 카드와 함께 (${said ? said.entrance : '없음'})`);
    check(!!said && said.bossWordsFit !== false, `${name}: 말이 세 줄 안에 든다`);
    await game.wait(900);
    await game.shot(`bosstalk-say-${name}`, '발두인의 이름 카드 아래 말 띠');
    await game.wait(4000);
    await game.send('heal; boss black_knight hurt 1');
    const fell = await game.until(t => has(t.bossWords, '카일'), 6000, game.texts);
    check(!!fell, `${name}: 쓰러지며 마지막 말 "카일... 네가 옳았는지…" (${fell ? fell.bossWords : '없음'})`);
    await game.wait(1200);
    await game.shot(`bosstalk-fall-${name}`, '쓰러진 발두인의 마지막 말');
    // A beast says nothing: the serpent wakes with its card and no words (once the knight's last word is gone).
    await game.until(t => !t.bossWords, 9000, game.texts);
    await game.send('heal; goto boss tide_serpent');
    const beast = await game.until(t => has(t.entrance, '뱀') || has(t.banner, '뱀'), 9000, game.texts);
    check(!!beast && !beast.bossWords, `${name}: 짐승 보스(물살 뱀)는 말이 없다 (${beast ? beast.bossWords || '없음' : '깨지 않음'})`);
    await game.context.close();
  }
}

async function knight(browser) {
  note('\n## 흑철 기사 발두인 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss black_knight');
  await tended(game);
  const woke = await game.until(t => has(t.banner, '발두인') || has(t.entrance, '발두인'), 8000, game.texts);
  check(!!woke, `용사의 오두막 곁 아레나에서 깨면 "흑철 기사 발두인 등장" 배너나 이름 카드 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1500);
  await game.shot('knight-awake', '깨어난 발두인');
  // [attack, name, telegraph seconds, strong]
  const uses = [
    ['smash', '망치 내려찍기(머리 위로 들어 올림)', 1.5, false],
    ['sweep', '휩쓸어 치기(뒤로 크게 젖힘)', 1.4, false],
    ['bash', '어깨 돌진(어깨를 낮춤)', 1.6, false],
    ['quake', '대지 강타(둘레 원)', 1.8, false],
    ['shockwave', '충격파(앞으로 터져 나감)', 1.6, false],
    ['leap', '흑철 낙하(이끈 매듭으로 뛴다, 경고)', 1.5, true],
    ['fissure', '십자 균열', 1.7, false],
    ['rubble', '무너지는 천장(사람마다)', 1.4, false],
    ['judgement', '심판의 일격(뒤집히는 쇠판, 경고)', 1.4, true],
  ];
  for (const [attack, name, telegraph, strong] of uses) {
    await game.send('heal 100000; clear');
    await game.wait(1800);
    await game.send(`heal 100000; boss black_knight use ${attack}`);
    // A finisher shows its name for a second before its first mark.
    if (strong) await game.until(t => t.marksShown > 0, 5000);
    else await game.wait(Math.round(telegraph * 700));
    const s = await told(game, strong);
    check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    await game.shot(`knight-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 300) + 160);
    await game.shot(`knight-${attack}-hit`, `${name} 내려친 순간`);
  }
  await game.send('heal 100000; clear; boss black_knight hurt 0.36');
  await game.wait(800);
  await game.shot('knight-phase2', '2페이즈 포효');
  await game.context.close();
}

// ---------------------------------------------------------------- 미쳐 버린 장군 모르그 (2026-11-27, Docs/Bosses.md)
// A commander gone mad: every attack is an order to an army that is no longer there. The sword thrust up and swept
// down to point (fire falls there), the blade driven into the floor (ghostly spears cross), the banner pulled from his
// back and planted (fire rings out), the banner waved to call soldiers, a hand raised and pointed (the march, the lancers).
// Only the volley of burning arrows (천 개의 불화살) shows a warning sign. A picture mid wind-up and one just as it
// lands, for each attack, its entrance and its phases.
async function general(browser) {
  note('\n## 미쳐 버린 장군 모르그 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss mad_general');
  await tended(game);
  await game.wait(700);
  await game.shot('general-entrance', '입장: 꽂아 둔 대검 앞에 무릎 꿇은 장군');
  const woke = await game.until(t => has(t.banner, '모르그') || has(t.entrance, '모르그'), 8000, game.texts);
  check(!!woke, `붉은 고리 아레나에서 깨면 "모르그" 이름 카드나 배너 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1500);
  await game.shot('general-rise', '일어나 칼을 뽑아 들고 포효');
  await game.wait(2600);
  await game.shot('general-awake', '깨어난 장군(등에 군기, 손에 불꽃 대검)');
  // [attack, name, telegraph seconds, strong]
  const uses = [
    ['cleave', '진군 호령(손을 들어 가리킴)', 0.95, false],
    ['hellfire', '불길 호령(칼을 하늘로, 전쟁 북)', 1.2, false],
    ['dark_cross', '환영 창진(칼끝을 아래로 들어 올림)', 1.0, false],
    ['war_charge', '기병 돌격(손짓에 창기병이 달림)', 0.95, false],
    ['flame_ring', '군기 꽂기(군기를 뽑아 높이)', 1.2, false],
    ['ember_spiral', '엇갈린 행렬(옆 줄끼리 마주 걸음)', 0.95, false],
    ['call_soldiers', '병사 부르기(군기를 흔듦)', 0.8, false],
    ['ember_wake', '불씨 파문(제자리걸음, 바둑판)', 1.0, false],
    ['meteors', '천 개의 불화살(필살기, 경고)', 1.4, true],
  ];
  // The company answers every order but the two that only shoot or call (Docs/BossRemake.md): its men on their marks.
  const ranks = ['cleave', 'dark_cross', 'war_charge', 'flame_ring', 'ember_spiral', 'ember_wake'];
  for (const [attack, name, telegraph, strong] of uses) {
    await game.send('heal 100000; clear');
    await game.wait(1500);
    const before = await game.state();
    await game.send(`heal 100000; boss mad_general use ${attack}`);
    // A finisher shows its name for a second before its first mark.
    if (strong) await game.until(t => t.marksShown > 0, 5000);
    if (!strong) await game.wait(Math.round(telegraph * 700));
    const s = await told(game, strong, attack !== 'call_soldiers');
    if (attack !== 'call_soldiers') check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    await game.shot(`general-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 300) + 160);
    await game.shot(`general-${attack}-hit`, `${name} 떨어진 순간`);
    if (ranks.includes(attack)) {
      const drilled = await game.until(t => t.ghostsShown > 0 && t.ghostSquads > before.ghostSquads && t.generalOrders > before.generalOrders, 3500);
      check(!!drilled, `${name}: 유령 대열이 호령에 맞춰 표시 위에 선다 (병사 ${drilled ? drilled.ghostsShown : 0}, 분대 ${before.ghostSquads} → ${drilled ? drilled.ghostSquads : '그대로'})`);
      await game.shot(`general-${attack}-ranks`, `${name} 유령 대열`);
    }
  }
  // The drummer who beats the time (Docs/BossPersonality.md): struck down, the step after comes late.
  await game.send('heal 100000; clear');
  const drummed = await game.until(t => t.drummersShown > 0, 20000);
  check(!!drummed, `북 치는 병사가 진지에 서 있다 (${drummed ? drummed.drummersShown : 0}명)`);
  await game.shot('general-drummer', '군기 곁의 북 치는 병사');
  await game.send('heal 100000; boss mad_general breakdrum');
  const silent = await game.until(t => t.drummersShown === 0, 3000);
  check(!!silent, '북 치는 병사를 부수면 사라진다');
  await game.shot('general-drummer-down', '북 치는 병사가 쓰러진 뒤');
  await game.send('heal 100000; clear; boss mad_general hurt 0.36');
  await game.wait(800);
  await game.shot('general-phase2', '2페이즈 포효(칼을 높이)');
  await game.send('heal 100000; clear; boss mad_general hurt 0.33');
  await game.wait(2500);
  const last = await game.state();
  check((last.bosses || '').includes('mad_general') && (last.bosses || '').includes(':p3:'), `체력을 깎으면 3페이즈 (${last.bosses})`);
  await game.shot('general-phase3', '3페이즈 광기(붉은 안개, 하얗게 달아오른 칼날)');
  await game.context.close();
}

// ---------------------------------------------------------------- 동굴 수호자 (첫 보스, 2026-11-26, Docs/Bosses.md)
// The first boss teaches reading a boss: every attack has its own big wind-up of the whole golem (both fists overhead,
// a fist drawn back, a foot lifted, the arms folded over a blazing core), the floor blows land as the mark fills, the
// roof attacks punch the roof first. Only the cave-in (천장 붕괴) shows a warning sign. A picture mid wind-up and one
// just as the blow lands, for each of its attacks, its entrance and its phases.
async function warden(browser) {
  note('\n## 동굴 수호자 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  // Sturdy gear so the pictures are of the warden, not of the player down.
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss cave_warden');
  await tended(game);
  await game.wait(700);
  await game.shot('warden-entrance', '입장: 바위 더미가 눈과 핵을 밝히며 일어난다');
  const woke = await game.until(t => has(t.banner, '동굴 수호자') || has(t.entrance, '동굴 수호자'), 8000, game.texts);
  check(!!woke, `무너진 신전 아레나에서 깨면 "동굴 수호자" 이름 카드나 배너 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(4500);
  await game.shot('warden-awake', '깨어난 동굴 수호자');
  // [attack, name, seconds until its first beat lands, strong, what must have been counted by its end], by the phase it is
  // used in. Every blow raises pillars and topples them, and most move them once they lie there (Docs/Bosses.md 동굴 수호자).
  const byPhase = [
    [1, 0, [
      ['slam', '기둥 박아 넘기기', 1.1, false, ['wardenPillarsFell', 'wardenHeels']],
      ['sweep', '줄줄이 쓰러뜨리기', 0.9, false, ['wardenPillarsFell', 'wardenRolls']],
      ['rock_burst', '누운 기둥 굴리기', 0.9, false, ['wardenPillarsFell', 'wardenRolls']],
      ['rock_trail', '기둥 줄 눕히기', 0.9, false, ['wardenPillarsFell', 'wardenRolls']],
    ]],
    [2, 0.36, [
      ['quake', '끌어 무너뜨리기', 1.1, false, ['wardenPillarsFell', 'wardenRolls']],
      ['shockwave', '둘레 도미노', 1.2, false, ['wardenPillarsFell', 'wardenRolls']],
      ['charge', '기둥 사이 돌진', 1.0, false, []],
      ['rockfall', '신전 붕괴(필살기)', 1.6, true, ['wardenPillarsFell', 'wardenShatters']],
    ]],
    [3, 0.33, [
      ['meteor', '천장 기둥', 1.1, false, ['wardenPillarsFell']],
      ['core_burst', '코어 폭주(필살기)', 1.6, true, ['wardenPillarsFell', 'wardenShatters']],
    ]],
  ];
  for (const [phase, hurt, uses] of byPhase) {
    if (phase > 1) {
      await game.send(`heal 100000; clear; boss cave_warden hurt ${hurt}`);
      await game.wait(800);
      if (phase === 2) await game.shot('warden-phase2', '2페이즈 포효(팔을 활짝)');
      await game.until(t => t.bossPhase === phase, 6000);
      await game.wait(2500);
      await opened(game);
    }
    for (const [attack, name, first, strong, counts] of uses) {
      await game.send('heal 100000; clear');
      await game.wait(1500);
      const before = await game.state();
      await game.send(`heal 100000; boss cave_warden use ${attack}`);
      await game.wait(Math.round(first * 700));
      const s = await game.state();
      check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown})`);
      check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
      await game.shot(`warden-${attack}`, `${name} 전조`);
      if (counts.length === 0) { await game.wait(1200); await game.shot(`warden-${attack}-hit`, `${name} 떨어진 순간`); continue; }
      const fell = await game.until(t => t.wardenPillarsFell > before.wardenPillarsFell, 9000);
      await game.shot(`warden-${attack}-hit`, `${name}: 기둥이 넘어진 순간`);
      const done = await game.until(t => counts.every(c => t[c] > before[c]), 9000) || await game.state();
      check(!!fell && counts.every(c => done[c] > before[c]), `${name}: ${counts.map(c => `${c} ${before[c]} → ${done[c]}`).join(', ')}`);
      await game.shot(`warden-${attack}-end`, `${name} 마지막`);
      await game.wait(2500);
    }
  }
  const last = await game.state();
  check((last.bosses || '').includes('cave_warden') && (last.bosses || '').includes(':p3:'), `체력을 깎으면 3페이즈 (${last.bosses})`);
  await game.shot('warden-phase3', '3페이즈(핵이 붉게 달아오른다)');
  // Its fall (2026-11-27): staggered, the core going out, on its knees, slumped, crumbled into rubble, then gone.
  await game.send('heal 100000; clear; boss cave_warden hurt 1');
  await game.wait(900);
  await game.shot('warden-fall', '쓰러지는 수호자(핵이 꺼지며 무릎을 꿇는다)');
  await game.wait(900);
  await game.shot('warden-fall-crumble', '바위 더미로 무너진다');
  await game.wait(1200);
  await game.shot('warden-fallen', '무너진 바위 더미');
  const after = await game.state();
  check(!/cave_warden:[1-9]/.test(after.bosses || ''), `쓰러뜨리면 체력 0 (${(after.bosses || '').split(' ')[0]})`);
  await game.wait(2500);
  await game.shot('warden-gone', '바위 더미가 바래 사라진 뒤');
  await game.context.close();
}

// ---------------------------------------------------------------- 수정 거미 여왕 (2026-11-27, Docs/Bosses.md)
// The third boss met, a spider of pink and sky-blue crystal with a crown: light and crystal where the silk mother has
// silk and venom. Each attack has its own wind-up of the whole body (reared up with the front legs high for the bite,
// the head raised and the crown filling with light while the front legs open like a fan for the beams, rain and the
// crown's light, the legs drawn in round the bristling crystal for the shards, the front pair lifted for the ringing
// stomp, the abdomen lowered for the eggs, pressed flat for the pounce). Only the shard hail (수정 우박) shows a warning
// sign. A picture mid wind-up and one as the blow lands, for each attack, its entrance, its phases and its fall.
async function queen(browser) {
  note('\n## 수정 거미 여왕 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss crystal_queen');
  await tended(game);
  await game.wait(700);
  await game.shot('queen-entrance', '입장: 결정 고치에 빛이 번진다');
  const woke = await game.until(t => has(t.banner, '수정 거미 여왕') || has(t.entrance, '수정 거미 여왕'), 8000, game.texts);
  check(!!woke, `수정 둥지에서 깨면 "수정 거미 여왕" 이름 카드나 배너 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1100);
  await game.shot('queen-entrance-burst', '입장: 고치가 깨지고 여왕이 몸을 편다');
  await game.wait(3200);
  await game.shot('queen-awake', '깨어난 수정 거미 여왕');
  // [attack, name, telegraph seconds, marked, strong]
  const uses = [
    ['bite', '물어뜯기(가까운 수정으로 뛰어 앉음, 내려앉을 자리 표시)', 1.15, true, false],
    ['shard_ring', '수정 가시(세모 꼭짓점에 뛰어 앉음)', 1.15, true, false],
    ['pounce', '덮치기(뛰어 앉을 자리, 앉은 수정에서 여섯 갈래)', 1.15, true, false],
    ['web_quake', '수정 꽂기(수정 셋이 솟을 자리)', 1.15, true, false],
    ['resonance', '공명 순서(수정 넷이 솟을 자리)', 1.15, true, false],
    ['crystal_cross', '수정 십자(수정 둘이 솟을 자리)', 1.15, true, false],
    ['venom_share', '왕관의 빛(마주 선 수정 둘이 솟을 자리)', 1.15, true, false],
    ['call_bats', '알 낳기(배를 바닥에 내림)', 0.8, false, false],
    ['shard_hail', '왕관의 별자리(필살기, 경고)', 1.2, true, true],
  ];
  for (const [attack, name, telegraph, marked, strong] of uses) {
    await game.send('heal 100000; clear');
    await game.wait(1500);
    await game.send(`heal 100000; boss crystal_queen use ${attack}`);
    if (!strong) await game.wait(Math.round(telegraph * 700));
    const s = await told(game, strong, marked);
    if (marked) check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown}, ${(s.bosses || '').split(' ').find(b => b.startsWith('crystal_queen'))})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    await game.shot(`queen-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 300) + 160);
    await game.shot(`queen-${attack}-hit`, `${name} 떨어진 순간`);
  }
  // She never walks: leaps from crystal to crystal, and what she breaks lies glittering for a while.
  await game.send('heal 100000; clear');
  const before = await game.state();
  await game.send('heal 100000; boss crystal_queen use pounce');
  let leapt = (await game.until(t => t.queenLeaps >= before.queenLeaps + 2, 7000)) || await game.state();
  check(leapt.queenLeaps >= before.queenLeaps + 2, `덮치기: 걷지 않고 두 번 뛰어 앉는다 (${before.queenLeaps} → ${leapt.queenLeaps})`);
  leapt = (await game.until(t => t.queenSeated, 2500)) || await game.state();
  check(leapt.queenSeated, `수정 위에 앉아 있다 (${leapt.queenSeated})`);
  await game.shot('queen-seated', '뛰어 앉은 여왕: 발밑의 수정 받침과 앉은 수정에서 퍼지는 빛');
  await game.send('heal 100000; clear; boss crystal_queen use web_quake');
  await game.until(t => t.crystals >= 3, 4000);
  await game.send('heal 100000; boss crystal_queen breakcrystals 1');
  await game.wait(300);
  const broken = await game.state();
  check(broken.queenShards >= 1, `깨진 수정 조각이 바닥에 남아 반짝인다 (${broken.queenShards})`);
  await game.shot('queen-shards', '깨진 수정 조각: 지나는 빛이 세 갈래로 흩어진다');
  await game.send('heal 100000; clear; boss crystal_queen hurt 0.36');
  await game.wait(800);
  await game.shot('queen-phase2', '2페이즈 울부짖기(왕관이 타오른다)');
  await game.send('heal 100000; clear; boss crystal_queen hurt 0.33');
  await game.wait(2500);
  const last = await game.state();
  check((last.bosses || '').includes('crystal_queen') && (last.bosses || '').includes(':p3:'), `체력을 깎으면 3페이즈 (${last.bosses})`);
  await game.shot('queen-phase3', '3페이즈(무릎 보석이 달아오른다)');
  // Its fall: the legs give way and fold over it, it lies a moment and the crystal shatters.
  await game.send('heal 100000; clear; boss crystal_queen hurt 1');
  await game.wait(900);
  await game.shot('queen-fall', '쓰러지는 여왕(다리가 풀려 오므라든다)');
  await game.wait(1300);
  await game.shot('queen-shatter', '결정이 깨져 흩어진다');
  const after = await game.state();
  check(!/crystal_queen:[1-9]/.test(after.bosses || ''), `쓰러뜨리면 체력 0 (${(after.bosses || '').split(' ')[0]})`);
  await game.context.close();
}

// ---------------------------------------------------------------- 개미귀신 (2026-11-27, Docs/Bosses.md)
// The second boss, a pit-trap larva: every attack has its own wind-up of the whole body (the jaws spread before a bite,
// the head shoved into the sand before a jet, rocking to dig a pit, sinking for the quicksand, gone
// under for the humps); it never leaves its pit, and goes from one side of it to another under the sand. Only the maw
// shows a warning sign here. A picture mid wind-up and one just as the blow lands, for each attack, its
// entrance and its phases.
async function antlion(browser) {
  note('\n## 개미귀신 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss antlion');
  await tended(game);
  await game.wait(700);
  await game.shot('antlion-entrance', '입장: 굴 바닥에 턱 끝만 내놓고 숨어 있다');
  const woke = await game.until(t => has(t.banner, '개미귀신') || has(t.entrance, '개미귀신'), 8000, game.texts);
  check(!!woke, `모래 구덩이 아레나에서 깨면 "개미귀신" 이름 카드나 배너 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1500);
  await game.shot('antlion-burst', '입장: 모래를 뚫고 솟아오른다');
  await game.wait(2600);
  await game.shot('antlion-awake', '깨어난 개미귀신');
  // [attack, name, telegraph seconds, strong, marked]
  const uses = [
    ['bite', '물어뜯기(턱을 크게 벌림, 부채꼴 바닥 표시)', 0.95, false, true],
    ['sand_jet', '모래 분사(머리를 모래에 묻음)', 0.95, false, true],
    ['pit', '개미지옥(몸을 흔들며 모래를 긁음)', 1.0, false, true],
    ['sand_trail', '모래 물결(머리를 낮게 앞으로)', 1.1, false, true],
    ['mound', '둔덕 돌기(모래 밑으로 잠기고 둔덕이 구덩이를 돈다)', 1.0, false, true],
    ['quicksand', '모래늪(반쯤 가라앉음)', 1.1, false, true],
    ['sand_fountain', '모래 분수(반쯤 가라앉아 모래를 뿜는다)', 1.0, false, true],
    ['maw', '개미지옥의 입(필살기, 경고)', 1.6, true, true],
  ];
  let antlionPhase = 1;
  for (const [attack, name, telegraph, strong, marked] of uses) {
    // One of a later phase has no beats before it.
    for (const first = BossFirstPhase[`antlion/${attack}`]; antlionPhase < first;) {
      antlionPhase++;
      await game.send(`heal 100000; clear; boss antlion hurt ${antlionPhase === 2 ? 0.36 : 0.33}`);
      await game.until(t => t.bossPhase === antlionPhase, 6000);
      await game.wait(800);
      await game.shot(`antlion-phase${antlionPhase}`, `${antlionPhase}페이즈`);
      await opened(game);
    }
    await game.send('heal 100000; clear');
    await game.wait(1500);
    await game.send(`heal 100000; boss antlion use ${attack}`);
    if (!strong) await game.wait(Math.round(telegraph * 700));
    const s = await told(game, strong, marked);
    if (marked) check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    await game.shot(`antlion-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 300) + 160);
    await game.shot(`antlion-${attack}-hit`, `${name} 떨어진 순간`);

  }
  const last = await game.state();
  check((last.bosses || '').includes('antlion') && (last.bosses || '').includes(':p3:'), `체력을 깎으면 3페이즈 (${last.bosses})`);
  await game.shot('antlion-end', '3페이즈(턱 끝이 붉게 물든다)');
  await game.context.close();
}

// ---------------------------------------------------------------- 물살 뱀 (2026-11-28, Docs/Bosses.md)
// A sea serpent coiled in three loops, and the water of its hall: every attack has its own wind-up of the whole body,
// the tide stands where the last one left it, and its own body comes out of the water in lengths, a loop or a knot. A
// picture mid wind-up, one just as the first blow lands and one further on, for each attack, its entrance and its
// phases; what each is made of is counted (Playtest.cs "serpent").
async function serpent(browser) {
  note('\n## 물살 뱀 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss tide_serpent');
  await tended(game);
  await game.wait(700);
  await game.shot('serpent-entrance', '입장: 물속에 잠겨 물결만 보인다');
  const woke = await game.until(t => has(t.banner, '물살 뱀') || has(t.entrance, '물살 뱀'), 8000, game.texts);
  check(!!woke, `수몰된 홀에서 깨면 "물살 뱀" 이름 카드나 배너 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1500);
  await game.shot('serpent-surface', '입장: 머리를 내밀고 물 위로 솟는다');
  await game.wait(2600);
  await game.shot('serpent-awake', '깨어난 물살 뱀');
  // [attack, name, telegraph seconds, strong, marked, what of the serpent's has to be seen more of, the phase it is of]
  const uses = [
    ['tail_sweep', '꼬리 휩쓸기(꼬리가 물가를 밀어낸다)', 1.0, false, true, ['tides', 'crests']],
    ['water_jet', '물줄기(머리를 젖히고 목이 부풂)', 1.0, false, true, []],
    ['bubble_burst', '물방울(온몸이 부풂)', 1.0, false, true, []],
    ['tidal_trail', '밀물(머리를 바닥에 박음)', 1.0, false, true, ['tides', 'crests']],
    ['dive', '잠수 덮치기(등지느러미만 내놓고, 몸이 S자로 지나간다)', 2.0, false, false, ['lengths', 'loops', 'fins']],
    ['whirlpool', '소용돌이(몸이 솟아 사람을 한 바퀴 돈다)', 1.0, false, true, ['lengths'], 2],
    ['wave', '파도(비스듬한 앞면이 벽에서 밀려온다)', 1.0, false, true, ['crests'], 2],
    ['abyss_roar', '심해의 포효(필살기, 경고, 굽이진 몸의 품만 남는다)', 1.8, true, true, ['tides', 'lengths'], 2],
    ['squeeze', '조이는 물살(몸이 S자로 지나가고 감아 조인다)', 1.0, false, true, ['lengths', 'knots'], 3],
    ['tsunami', '해일(필살기, 경고, 물마루가 벽을 바꿔 다섯 번 들어오고 빠지지 않는다)', 1.5, true, true, ['tides'], 3],
  ];
  let phase = 1;
  for (const [attack, name, telegraph, strong, marked, grows, from = 1] of uses) {
    await game.send('heal 100000; clear');
    if (from > phase) {
      phase = from;
      await game.send(`heal 100000; boss tide_serpent hurt ${from === 2 ? 0.36 : 0.33}`);
      await game.wait(800);
      if (from === 2) await game.shot('serpent-phase2', '2페이즈 포효(볏을 펴고 머리를 높이)');
      const last = (await game.until(t => t.bossPhase === from, 4000)) || await game.state();
      check((last.bosses || '').includes('tide_serpent') && (last.bosses || '').includes(`:p${from}:`), `체력을 깎으면 ${from}페이즈 (${last.bosses})`);
      await game.wait(1700);
      if (from === 3) await game.shot('serpent-phase3', '3페이즈(눈과 볏 끝이 보랏빛으로)');
      await opened(game);
    }
    await game.wait(1500);
    const before = (await game.state()).serpent || {};
    await game.send(`heal 100000; boss tide_serpent use ${attack}`);
    if (!strong) await game.wait(Math.round(telegraph * 700));
    const s = (strong ? await signed(game) : null) || await game.state();
    if (marked) check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    await game.shot(`serpent-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 300) + 160);
    await game.shot(`serpent-${attack}-hit`, `${name} 떨어진 순간`);
    if (grows.length > 0) {
      const more = t => grows.every(k => ((t.serpent || {})[k] || 0) > (before[k] || 0));
      const after = (await game.until(more, 9000)) || await game.state();
      check(more(after), `${name}: 물과 몸이 그려진다 (${grows.map(k => `${k} ${before[k] || 0} → ${(after.serpent || {})[k] || 0}`).join(', ')})`);
      await game.shot(`serpent-${attack}-on`, `${name} 이어지는 박자`);
    }
    const tide = (await game.state()).serpent || {};
    if (attack === 'tail_sweep') check(tide.tiles > 0, `물이 방 한쪽에 서 있다 (물 칸 ${tide.tiles})`);
  }
  await game.context.close();
}

// ---------------------------------------------------------------- 공허의 군주 (2026-11-28, Docs/Bosses.md)
// A dark emperor hovering under a crown of ice with a black orb: every attack has its own wind-up of the whole body (the
// empty hand drawn back before the grasp, the orb held out swelling before the beam and the lance, both arms raised before
// the stars fall, arms and cape spread before the rings of shots, dissolving before the blink, the hand clenching before
// the collapses, the orb raised overhead before the cross and the horizon). Only the black holes (검은 구멍) show a
// warning sign. He comes in out of a rift opening in the altar's floor. A picture mid wind-up and one just as the blow
// lands, for each attack, his entrance and his phases.
async function voidlord(browser) {
  note('\n## 공허의 군주 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss void_lord');
  await tended(game);
  await game.wait(700);
  await game.shot('voidlord-entrance', '입장 전: 제단 바닥 아래에 있어 보이지 않는다');
  const woke = await game.until(t => has(t.banner, '공허의 군주') || has(t.entrance, '공허의 군주'), 8000, game.texts);
  check(!!woke, `제단에서 깨면 "공허의 군주" 이름 카드나 배너 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1500);
  await game.shot('voidlord-rift', '입장: 균열에서 왕관이 솟고 눈이 켜진다');
  await game.wait(2800);
  await game.shot('voidlord-awake', '깨어난 공허의 군주');
  // [attack, name, telegraph seconds, strong, marked]
  const uses = [
    ['grasp', '공허의 손아귀(공허의 큰 손이 어깨 위로, 문에서 잘린 부채꼴)', 1.0, false, true],
    ['beam', '공허 광선(구슬을 앞으로 내밀어 부풀림)', 1.0, false, true],
    ['void_ring', '공허 고리(문에서 짝문으로 굴러가는 테)', 1.0, false, true],
    ['blink', '순간이동(문으로 들어가 짝문에서 나옴)', 1.0, false, true],
    ['star_fall', '별똥별(두 팔을 높이 듦)', 1.0, false, true],
    ['gravity_share', '중력 붕괴(문을 잇는 길, 움켜쥠)', 1.4, false, true],
    ['event_horizon', '사건의 지평선(문이 끌어당겨 삼킴, 구슬을 머리 위로)', 1.5, false, true],
    ['black_holes', '검은 구멍(필살기, 경고, 움켜쥠)', 1.8, true, true],
    ['rewind', '되감기(모래시계, 지난 예고가 거꾸로)', 1.2, false, false],
  ];
  for (const [attack, name, telegraph, strong, marked] of uses) {
    await game.send('heal 100000; clear');
    await game.wait(1500);
    await game.send(`heal 100000; boss void_lord use ${attack}`);
    if (!strong) await game.wait(Math.round(telegraph * 700));
    const s = await told(game, strong, marked);
    if (marked) check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    await game.shot(`voidlord-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 300) + 160);
    await game.shot(`voidlord-${attack}-hit`, `${name} 떨어진 순간`);
  }
  await game.send('heal 100000; clear; boss void_lord hurt 0.36');
  await game.wait(800);
  await game.shot('voidlord-phase2', '2페이즈 포효(팔과 망토를 펼치고 떠오름)');
  await game.send('heal 100000; clear; boss void_lord hurt 0.33');
  await game.wait(2500);
  const last = await game.state();
  check((last.bosses || '').includes('void_lord') && (last.bosses || '').includes(':p3:'), `체력을 깎으면 3페이즈 (${last.bosses})`);
  await game.shot('voidlord-phase3', '3페이즈(왕관·눈·구슬이 보랏빛, 별 다섯)');
  await game.context.close();
}

// ---------------------------------------------------------------- 왕관의 망령 (2026-11-28, Docs/Bosses.md)
// A drowned king under a rusted crown, floating on a ghostly tail: every attack has its own wind-up of the whole body
// (the clawed hand drawn up and back before the rake, both arms raised before the bolts, a spear of lightning in the
// drawn-back hand, hunched and thin as a ghost before the rush, the crown lifting off its head before the ring, rising
// with the crown storming before the brands, a ball of lightning held overhead before the shared blow, the fists in
// before the pulse). Only the brands (번개 낙인) show a warning sign. It comes in as a crown on the floor that rises and
// gathers a body; it falls by coming apart into mist and leaving its crown. A picture mid wind-up and one just as the
// blow lands, for each attack, its entrance, its phases and its fall.
async function wraith(browser) {
  note('\n## 왕관의 망령 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss crown_wraith');
  await tended(game);
  await game.wait(700);
  await game.shot('wraith-entrance', '입장: 바닥에 녹슨 왕관만 놓여 있다');
  const woke = await game.until(t => has(t.banner, '왕관의 망령') || has(t.entrance, '왕관의 망령'), 8000, game.texts);
  check(!!woke, `예배당에서 깨면 "왕관의 망령" 이름 카드나 배너 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1300);
  await game.shot('wraith-strike', '입장: 왕관이 떠오르고 벼락이 내리친다');
  await game.wait(900);
  await game.shot('wraith-gather', '입장: 안개에서 몸이 모인다');
  await game.wait(2200);
  await game.shot('wraith-awake', '깨어난 왕관의 망령');
  // [attack, name, telegraph seconds, strong, marked]
  const uses = [
    ['grasp', '망령의 손길(발톱 손을 뒤로 치켜들고 왕관이 떠난다)', 1.1, false, true],
    ['lightning_fall', '벼락(두 팔을 하늘로)', 1.0, false, true],
    ['soul_lance', '넋의 창(손에 번개 창이 생김)', 0.9, false, true],
    ['phantom_rush', '유령 돌진(춤꾼 짝이 자리를 바꿈)', 0.95, false, true],
    ['crown_ring', '왕관의 고리(왕관이 바닥에 내려앉아 왈츠를 춘다)', 1.15, false, true],
    ['sunken_hands', '가라앉은 손(발자국 자리에서 손이 솟음)', 1.1, false, true],
    ['storm_brand', '번개 낙인(필살기, 경고, 왕관이 폭풍처럼)', 1.4, true, true],
  ];
  let phase = 1;
  for (const [attack, name, telegraph, strong, marked] of uses) {
    // An attack of a later phase has its beats only there.
    for (const first = BossFirstPhase[`crown_wraith/${attack}`]; phase < first;) {
      phase++;
      await game.send(`heal 100000; clear; boss crown_wraith hurt ${phase === 2 ? 0.36 : 0.33}`);
      await game.wait(800);
      await game.shot(`wraith-phase${phase}`, phase === 2 ? '2페이즈 포효(팔을 펴고 왕관에 불꽃)' : '3페이즈(눈이 하얗고 왕관에 늘 불꽃)');
      await opened(game);
    }
    await game.send('heal 100000; clear');
    await game.wait(1500);
    await game.send(`heal 100000; boss crown_wraith use ${attack}`);
    // A finisher's sign is up only through its telegraph: watched for from the start.
    if (!strong) await game.wait(Math.round(telegraph * 700));
    const s = await told(game, strong, marked);
    if (marked) check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    await game.shot(`wraith-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 300) + 160);
    await game.shot(`wraith-${attack}-hit`, `${name} 떨어진 순간`);
  }
  const last = await game.state();
  check((last.bosses || '').includes('crown_wraith') && (last.bosses || '').includes(':p3:'), `체력을 깎으면 3페이즈 (${last.bosses})`);
  // Its fall: thrown back, coming apart into mist from the tail up, the crown dropping to the floor.
  await game.send('heal 100000; clear; boss crown_wraith hurt 1');
  await game.wait(900);
  await game.shot('wraith-fall', '쓰러지는 망령(번개가 꺼지며 처진다)');
  await game.wait(1000);
  await game.shot('wraith-fall-mist', '꼬리부터 안개로 흩어진다');
  await game.wait(1000);
  await game.shot('wraith-fallen', '바닥에 떨어진 왕관');
  const after = await game.state();
  check(!/crown_wraith:[1-9]/.test(after.bosses || ''), `쓰러뜨리면 체력 0 (${(after.bosses || '').split(' ')[0]})`);
  await game.wait(2400);
  await game.shot('wraith-gone', '왕관이 바래 사라진 뒤');
  await game.context.close();
}

// ---------------------------------------------------------------- 용암 거인 (2026-11-28, Docs/Bosses.md)
// A giant of black basalt with lava in its seams: every attack has its own wind-up of the whole body (both fists heaved
// overhead before the slam, an arm drawn back ablaze before the fire wave, the arms raised in a V before the meteors,
// hunched over its swelling heart before the bursts, a fist raised from a crouch before the eruption, a hand swung back
// low before the lava trail, the arms crossed before the heat ring, a foot lifted before the cross, risen white hot
// before the fire rain). Only the fire rain (불비) shows a warning sign. It comes in from under the lava of its caldera.
// A picture mid wind-up and one just as the blow lands, for each attack, its entrance and its phases.
async function titan(browser) {
  note('\n## 용암 거인 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss lava_titan');
  await tended(game);
  await game.wait(700);
  await game.shot('titan-entrance', '입장: 용암 속에 잠겨 거품만 보인다');
  const woke = await game.until(t => has(t.banner, '용암 거인') || has(t.entrance, '용암 거인'), 8000, game.texts);
  check(!!woke, `끓는 분지에서 깨면 "용암 거인" 이름 카드나 배너 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1400);
  await game.shot('titan-erupt', '입장: 주먹이 용암을 뚫고 나와 몸을 끌어올린다');
  await game.wait(1200);
  await game.shot('titan-kindle', '입장: 식은 금에 심장부터 불이 번진다');
  await game.wait(2000);
  await game.shot('titan-awake', '깨어난 용암 거인');
  // [attack, name, telegraph seconds, strong, marked]
  const uses = [
    ['slam', '내려찍기(두 주먹을 머리 위로)', 0.9, false, true],
    ['fire_wave', '용암 쏟기(발밑 바닥을 뜯어 용암 줄기를 흘려 보냄, 줄마다 바닥 표시)', 0.8, false, true],
    ['meteor', '유성 낙하(두 팔을 V로 들고 심장이 타오름)', 1.2, false, true],
    ['magma_ring', '용암 고리(심장을 끌어안고 웅크림)', 0.5, false, false],
    ['eruption', '분출구(웅크려 한 주먹을 높이, 분출구가 없으면 발밑)', 0.8, false, true],
    ['lava_trail', '용암 줄기(낮게 숙여 손을 뒤로)', 0.8, false, true],
    ['lava_cross', '용암 십자(한 발을 높이)', 1.1, false, true],
    ['fire_rain', '화산 폭발(필살기, 경고, 식은 바위 위만 안전)', 1.4, true, true],
  ];
  for (const [attack, name, telegraph, strong, marked] of uses) {
    await game.send('heal 100000; clear');
    await game.wait(1500);
    await game.send(`heal 100000; boss lava_titan use ${attack}`);
    // A finisher's sign is up only through its telegraph: watched for from the start.
    if (!strong) await game.wait(Math.round(telegraph * 700));
    const s = await told(game, strong, marked);
    if (marked) check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 보인다 (표시 ${s.marksShown})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    await game.shot(`titan-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 300) + 160);
    await game.shot(`titan-${attack}-hit`, `${name} 떨어진 순간`);
  }
  await game.send('heal 100000; clear; boss lava_titan hurt 0.36');
  await game.wait(800);
  await game.shot('titan-phase2', '2페이즈 포효(팔을 펼치고 불꽃이 솟음)');
  await game.send('heal 100000; clear; boss lava_titan hurt 0.33');
  await game.wait(2500);
  const last = await game.state();
  check((last.bosses || '').includes('lava_titan') && (last.bosses || '').includes(':p3:'), `체력을 깎으면 3페이즈 (${last.bosses})`);
  await game.shot('titan-phase3', '3페이즈(금이 하얗게 달고 불꽃이 커짐)');
  await game.context.close();
}

// ---------------------------------------------------------------- 필살기 이름 뒤 1초 (2026-11-29, Docs/BossFinishers.md 결정)
// Chosen as in a fight (use … named), a finisher's name card comes up while the boss stands still and nothing is on the
// floor yet, and its telegraph is laid a second later. At an eighth of the clock, so a second is eight.
async function finisherNamed(browser) {
  note('\n## 필살기 이름 뒤 1초 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss lava_titan');
  await game.until(t => (t.entrance || '') !== '' || (t.banner || '') !== '', 8000, game.texts);
  await game.wait(4500);
  await game.send('heal; clear');
  await game.wait(1200);
  await game.send('heal; timescale 0.125; boss lava_titan use fire_rain named');
  let s = (await game.until(t => t.finisherStage === 'gather' && (t.finisher || '') !== '', 3000)) || await game.state();
  const named = Date.now();
  await game.shot('finisher-named', '화산 폭발: 이름 카드, 아직 바닥 표시 없음(시계 1/8)');
  check(s.bossState === 'Announce' && s.finisher === '화산 폭발', `이름 카드가 먼저 뜬다, 보스는 이름 단계 (${s.bossState}, ${s.finisher})`);
  check(!((s.marksShown || 0) > 0), `이름이 뜬 동안 바닥 표시 없음 (표시 ${s.marksShown || 0})`);
  // Its name is written across its own place (WorldView.Ultimate.cs), and the card keeps out of the way.
  check(s.nameWritten && !s.finisherShown, `이름 글자가 크게 뜨고 카드는 겹치지 않는다 (이름 ${s.nameWritten}, 카드 ${s.finisherCard || '없음'})`);
  s = await game.until(t => t.bossState === 'Telegraph' && (t.marksShown || 0) > 0, 15000);
  const seconds = (Date.now() - named) / 1000 / 8;
  await game.shot('finisher-named-laid', '화산 폭발: 1초 뒤 예고가 깔림');
  check(!!s && seconds > 0.6 && seconds < 1.6, `약 1초 뒤 예고가 깔린다 (게임 시간 ${seconds.toFixed(2)}초, 표시 ${s ? s.marksShown : 0})`);
  await game.send('timescale 1');
  await game.context.close();
}

// ---------------------------------------------------------------- 필살기가 시간으로 번갈아 (2026-12-27, Docs/BossFinishers.md 8)
// Left to itself, a boss names its first finisher about 5 s after a phase's roar and the next about 15 s after, and a third
// phase takes turns between its own and the second's (they were drawn by lot: the samurai's ougi crowded its renka out). The
// blow under way is finished first and some finishers are long, so the bounds are loose; the exact ones are the core tests'.
// The clock is the host's (tick, 30 a second), not the page's.
async function finisherturns(browser) {
  note('\n## 필살기 번갈아 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss shrine_samurai');
  await tended(game);
  await game.until(t => has(t.banner, '시구레') || has(t.entrance, '시구레'), 8000, game.texts);
  await game.wait(4500);
  // Each finisher as it is named, and the seconds since the phase's roar was over.
  const watch = async (phase, seconds) => {
    await game.until(t => t.bossPhase === phase && t.bossState !== 'Roar', 20000);
    const start = (await game.state()).tick;
    const named = [];
    let on = false, s;
    do {
      s = await game.state();
      const now = s.bossState === 'Announce' && (s.finisher || '') !== '';
      if (now && !on) {
        named.push({ name: s.finisher, at: (s.tick - start) / 30 });
        await game.shot(`finisherturns-p${phase}-${named.length}`, `${phase}페이즈 ${named.length}번째 필살기 「${s.finisher}」`);
      }
      on = now;
      await game.wait(120);
    } while (s.tick - start < seconds * 30);
    note(`- ${phase}페이즈: ${named.map(n => `${n.name} ${n.at.toFixed(1)}초`).join(', ')}`);
    check(named.length > 0 && named[0].at < 12, `${phase}페이즈 첫 필살기는 포효 뒤 5초쯤(하던 공격을 마치면) (${named.length ? named[0].at.toFixed(1) : '없음'}초)`);
    const gaps = named.slice(1).map((n, i) => n.at - named[i].at);
    check(gaps.length > 0 && gaps.every(g => g > 11 && g < 30), `${phase}페이즈 필살기 사이는 15초 안팎 (${gaps.map(g => g.toFixed(1)).join(', ')}초)`);
    return named.map(n => n.name);
  };
  await game.send('heal; clear; boss shrine_samurai hurt 0.36');
  await watch(2, 45);
  await game.send('heal; clear; boss shrine_samurai hurt 0.4');
  const third = await watch(3, 75);
  const both = [nameOf('shrine_samurai', 'renka'), nameOf('shrine_samurai', 'ougi')];
  check(both.every(n => third.includes(n)) && third.every((n, i) => i === 0 || n !== third[i - 1]), `3페이즈에는 두 필살기가 번갈아 나온다 (${third.join(' → ')})`);
  await game.context.close();
}

// ---------------------------------------------------------------- 필살기 개선 B (2026-11-29, Docs/FinisherReview.md)
// Shigure's two finishers each write their name and then bring a place of their own over the shrine (the lotus flashes a pond in
// ink, the ougi a night), and it goes as they end; the crown wraith's dancers keep turning in pairs round the room, two files of them
// pass each other across it in its procession; its storm brand floods the floor. PC only (each picture mid wind-up, the clock slowed).
async function reviewb(browser) {
  note('\n## 필살기 개선 B (PC)\n');
  let game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss shrine_samurai');
  await tended(game);
  await game.until(t => has(t.banner, '시구레') || has(t.entrance, '시구레'), 8000, game.texts);
  await game.wait(4500);
  await game.send('heal; clear; boss shrine_samurai hurt 0.36');
  await game.until(t => t.bossPhase === 2, 4000);
  await game.wait(3000);
  await game.send('heal; timescale 0.25; boss shrine_samurai use renka named');
  let s = await game.until(t => t.nameWritten, 5000);
  check(!!s && !(s.marksShown > 0), `연화 삼섬: 이름 글자는 첫 예고 앞에 지나간다 (이름 ${s ? s.nameWritten : '없음'}, 표시 ${s ? s.marksShown : '-'})`);
  await game.shot('reviewb-renka-name', '연화 삼섬: 먹으로 쓴 이름(시계 1/4)');
  s = await game.until(t => t.sceneShown > 0.95 && t.marksShown > 0, 9000);
  check(!!s && !s.nameWritten, `연화 삼섬: 먹 연못이 다 오른 뒤에도 예고가 보이고 이름 글자는 없다 (배경 ${s ? s.sceneShown : '-'}, 표시 ${s ? s.marksShown : '-'})`);
  await game.shot('reviewb-renka', '연화 삼섬: 먹 연못 위 첫 예고(시계 1/4)');
  await game.send('timescale 1');
  s = await game.until(t => t.sceneShown === 0, 20000);
  check(!!s, '연화 삼섬: 끝나면 먹 연못이 걷힌다');
  await game.wait(2500);
  await game.send('heal; clear; boss shrine_samurai hurt 0.4');
  await game.until(t => t.bossPhase === 3, 4000);
  await game.wait(3000);
  await game.send('heal; timescale 0.25; boss shrine_samurai use ougi named');
  s = await game.until(t => t.nameWritten, 5000);
  check(!!s && !(s.marksShown > 0), `오의 천섬: 이름 글자는 첫 예고 앞에 지나간다 (이름 ${s ? s.nameWritten : '없음'}, 표시 ${s ? s.marksShown : '-'})`);
  await game.shot('reviewb-ougi-name', '오의 천섬: 베인 이름 글자(시계 1/4)');
  s = await game.until(t => t.sceneShown > 0.95 && t.marksShown > 0, 9000);
  check(!!s && !s.nameWritten, `오의 천섬: 밤이 다 오른 뒤에도 예고가 보이고 이름 글자는 없다 (밤 ${s ? s.sceneShown : '-'}, 표시 ${s ? s.marksShown : '-'})`);
  await game.shot('reviewb-ougi', '오의 천섬: 밤의 연못 위 첫 예고(시계 1/4)');
  await game.send('timescale 1');
  s = await game.until(t => t.sceneShown === 0, 20000);
  check(!!s, '오의 천섬: 끝나면 밤이 걷힌다');
  await game.context.close();

  game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss crown_wraith');
  await tended(game);
  await game.until(t => has(t.banner, '왕관의 망령') || has(t.entrance, '왕관의 망령'), 8000, game.texts);
  await game.wait(4500);
  await game.send('heal; clear; boss crown_wraith hurt 0.36');
  await game.until(t => t.bossPhase === 2 && !t.interlude, 12000);
  // Past its roar and its mist interlude: the ball goes on by itself, dancers in pairs and the crown's steps before it.
  s = (await game.until(t => t.dancers >= 2 && t.dancersShown >= 2 && t.stepsShown >= 1, 20000)) || await game.state();
  check(s.dancers >= 2 && s.dancers % 2 === 0 && s.dancersShown >= 2, `망령의 무도회: 춤꾼 유령이 짝지어 돈다 (춤꾼 ${s.dancers}, 그림 ${s.dancersShown})`);
  check(s.ballSteps >= 1 && s.stepsShown >= 1, `망령의 무도회: 왕관이 갈 자리에 발자국이 먼저 놓인다 (발자국 ${s.ballSteps}, 그림 ${s.stepsShown})`);
  await game.send('heal; timescale 0.25; boss crown_wraith use procession');
  // A bar of the waltz round the hall, and those left without the crown running across it between two bars.
  const counts = [];
  let run = 0;
  for (let i = 0; i < 220; i++) {
    const t = await game.state();
    counts.push(t.lances || 0);
    if (counts.length === 12) await game.shot('reviewb-procession', '망령의 행렬: 왕관이 앉은 짝 곁만 빼고 홀 전체가 표시된다(시계 1/4)');
    if (t.dancerLines && !run) await game.shot('reviewb-procession-cut', '망령의 행렬: 마디 사이에 왕관을 잃은 춤꾼이 가로지른다(시계 1/4)');
    run = Math.max(run, t.dancerLines || 0);
    if (i % 12 === 0) await game.send('heal 100000');
    if (t.bossState === 'Recover' && i > 4) break;
    await game.wait(150);
  }
  check(Math.max(...counts) >= 2 && run >= 1, `망령의 행렬: 마디 사이에 춤꾼 둘이 함께 가로지르고 줄마다 긋는 춤꾼이 보인다 (동시에 최대 ${Math.max(...counts)}, 춤꾼이 그은 줄 ${run})`);
  await game.send('timescale 1');
  await game.wait(2500);
  await game.send('heal; clear; boss crown_wraith hurt 0.4');
  await game.until(t => t.bossPhase === 3 && !t.interlude, 12000);
  await game.wait(2000);
  const dry = (await game.state()).puddles || 0;
  await game.send('heal; timescale 0.25; boss crown_wraith use storm_brand named');
  // The drawn puddles follow the host's a snapshot later.
  s = (await game.until(t => t.puddles >= dry + 5 && t.puddlesShown >= dry + 5, 3000)) || await game.state();
  check(s.puddles >= dry + 5 && s.puddlesShown >= dry + 5, `번개 낙인: 이름과 함께 바닥이 물에 잠긴다 (웅덩이 ${dry} → ${s.puddles}, 그림 ${s.puddlesShown})`);
  await game.until(t => t.bossState === 'Telegraph', 6000);
  await game.wait(300);
  await game.shot('reviewb-storm', '번개 낙인: 웅덩이가 많아 피할 곳이 좁다(시계 1/4)');
  await game.send('timescale 1');
  await game.context.close();
}

// ---------------------------------------------------------------- 필살기 2차 개선 (2026-11-29, Docs/FinisherReview2.md)
// The antlion's maw brings the slopes down beat after beat; the storm brand bursts wider in water; the prison's crystals burst as they rise
// and can be broken before the constellation; the black knight's leap comes down twice in phase 2; the silk mother's
// webs stay until the web burst; the vein eater's cave-in rains wide and its phase 3 raid is a plain blow. PC only.
// Finisher review 3 (Docs/FinisherReview3.md): the crown wraith's puddles seep up every five seconds in its second and
// third phases, twelve at most, and its storm brand strikes five of them besides its marks.
async function review4(browser) {
  note('\n## 필살기 4차 개선: 필살기 뒤 쉼 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  const hold = async ms => {
    for (let left = ms; left > 0; left -= 250) {
      await game.send('heal 100000');
      await game.wait(Math.min(250, left));
    }
  };
  await hold(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal 100000');
  await game.send('heal 100000; goto boss cave_warden');
  await game.until(t => has(t.banner, '동굴 수호자') || has(t.entrance, '동굴 수호자'), 8000, game.texts);
  await hold(4500);
  await game.send('heal 100000; clear; boss cave_warden hurt 0.36');
  await game.until(t => t.bossPhase === 2 && !t.interlude, 12000);
  await hold(2500);
  await game.send('heal 100000; clear; boss cave_warden hurt 0.33');
  await game.until(t => t.bossPhase === 3 && !t.interlude, 12000);
  await hold(2500);
  for (let i = 0; i < 100; i++) {
    const t = await game.state();
    if (t.bossState === 'Approach' && !t.finisherStage) break;
    await game.send('heal 100000');
    await game.wait(150);
  }
  let s = await game.state();
  const before = s.breaths;
  // Named as in a fight; then the warden chooses its next blow itself, a breath after the burst has landed.
  await game.send('heal 100000; boss cave_warden use core_burst named');
  for (let i = 0; i < 60; i++) {
    s = await game.state();
    if (s.breaths > before) break;
    await game.send('heal 100000');
    await game.wait(150);
  }
  check(s.breaths > before && s.lastBreath >= 1.5 - 0.05, `코어 폭주 뒤 첫 일반 공격 예고까지 1.5초 이상 (${s.lastBreath}초, 센 횟수 ${before} → ${s.breaths})`);
  await game.shot('review4-breath', '코어 폭주가 떨어지고 1.5초 뒤에야 다음 일반 공격 예고');
  // The other way round: the warden fights on by itself until it names a finisher after a plain blow.
  const leadsBefore = s.leads;
  for (let i = 0; i < 200; i++) {
    s = await game.state();
    if (s.leads > leadsBefore) break;
    await game.send('heal 100000');
    await game.wait(150);
  }
  check(s.leads > leadsBefore && s.lastLead >= 1.5 - 0.05, `일반 공격이 떨어지고 필살기 예고까지 1.5초 이상 (${s.lastLead}초, 센 횟수 ${leadsBefore} → ${s.leads})`);
  await game.shot('review4-lead', '일반 공격이 떨어지고 1.5초 뒤 필살기 예고');
  await game.context.close();
}

async function review3(browser) {
  note('\n## 필살기 3차 개선 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  const hold = async ms => {
    for (let left = ms; left > 0; left -= 250) {
      await game.send('heal');
      await game.wait(Math.min(250, left));
    }
  };
  await hold(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal 100000');
  await game.send('heal 100000; goto boss crown_wraith');
  await game.until(t => has(t.banner, '왕관의 망령') || has(t.entrance, '왕관의 망령'), 8000, game.texts);
  await hold(4500);
  await game.send('heal 100000; clear; boss crown_wraith hurt 0.36');
  await game.until(t => t.bossPhase === 2 && !t.interlude, 12000);
  await hold(1000);
  let s = await game.state();
  const first = s.puddles;
  await hold(11000);
  s = await game.state();
  check(s.puddles >= first + 1, `왕관의 망령 2페이즈: 5초마다 웅덩이가 솟는다 (${first} → ${s.puddles}, 11초)`);
  await game.send('heal 100000; boss crown_wraith puddles 20');
  await game.wait(300);
  s = await game.state();
  check(s.puddles === 12, `웅덩이 최대 12개 (지금 ${s.puddles})`);
  await game.shot('review3-puddles', '왕관의 망령: 웅덩이 12개');
  await game.send('heal 100000; clear; boss crown_wraith hurt 0.4');
  await game.until(t => t.bossPhase === 3 && !t.interlude, 12000);
  await hold(1500);
  await game.send('heal 100000; boss crown_wraith puddles 12');
  for (let i = 0; i < 100; i++) {
    const t = await game.state();
    if (t.bossState === 'Approach' && !t.finisherStage) break;
    await game.send('heal 100000');
    await game.wait(150);
  }
  await game.send('heal 100000; timescale 0.25; boss crown_wraith use storm_brand named');
  await game.until(t => t.bossState === 'Telegraph', 6000);
  await game.wait(300);
  s = await game.state();
  check(s.litPuddles >= 5 && s.puddles <= 12, `번개 낙인: 웅덩이 다섯 이상에 번개 (번개 닿은 웅덩이 ${s.litPuddles}, 웅덩이 ${s.puddles})`);
  await game.shot('review3-storm', '번개 낙인: 사람 조준과 함께 무작위 웅덩이 다섯에 번개(시계 1/4)');
  await game.send('timescale 1');
  await game.context.close();
  // The lava titan's rift: arms out to 13 and a band from 7 round them; the black knight's judgement on its plates of iron.
  for (const [boss, name, attack, phase] of [['lava_titan', '용암 거인', 'rift', 2], ['black_knight', '흑철 기사 발두인', 'judgement', 3]]) {
    const g = await open(browser, run, Profiles.pc, url);
    await g.startSolo();
    await g.wait(1200);
    await g.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal 100000');
    await g.send(`heal 100000; goto boss ${boss}`);
    await g.until(t => has(t.banner, name) || has(t.entrance, name), 8000, g.texts);
    for (let i = 0; i < 18; i++) { await g.send('heal'); await g.wait(250); }
    for (let p = 2; p <= phase; p++) {
      await g.send(`heal 100000; clear; boss ${boss} hurt ${p === 2 ? 0.36 : 0.4}`);
      await g.until(t => t.bossPhase === p && !t.interlude, 12000);
      for (let i = 0; i < 12; i++) { await g.send('heal'); await g.wait(250); }
    }
    await g.send(`heal 100000; clear; timescale 0.25; boss ${boss} use ${attack}`);
    if (attack === 'judgement') {
      await knightPlace(g, attack, 'review3-judgement', '검은 쇠판');
      await g.context.close();
      continue;
    }
    await g.wait(500);
    const t = await g.state();
    check(t.riftBands >= 1, `대지 균열: 갈래 바깥 원형 띠 (띠 ${t.riftBands})`);
    await g.shot(`review3-${attack}`, '대지 균열: 13칸 갈래와 7칸 밖 띠(시계 1/4)');
    await g.send('timescale 1');
    await g.context.close();
  }
}

// One of the black knight's two finishers from its name to its end (Docs/BossUltimate.md 5), just told to begin with the
// clock at a quarter: the name before any mark, his own place under the marks, and the hall as it was afterwards.
async function knightPlace(game, attack, tag, place) {
  const name = nameOf('black_knight', attack);
  let s = await game.until(t => t.nameWritten, 5000);
  check(!!s && !(s.marksShown > 0), `${name}: 이름 글자는 첫 예고 앞에 지나간다 (이름 ${s ? s.nameWritten : '없음'}, 표시 ${s ? s.marksShown : '-'})`);
  await game.shot(`${tag}-name`, `${name}: 이름 글자(시계 1/4)`);
  s = await game.until(t => t.sceneShown > 0.95 && t.marksShown > 0, 9000);
  check(!!s && !s.nameWritten, `${name}: ${place} 위에 예고가 보이고 이름 글자는 없다 (배경 ${s ? s.sceneShown : '-'}, 표시 ${s ? s.marksShown : '-'})`);
  await game.shot(tag, `${name}: ${place} 위 첫 예고(시계 1/4)`);
  // Its last blow: three knots he was led to, or five of the six plates.
  const last = attack === 'leap' ? 3 : 5;
  await game.wait(12000);
  s = await game.until(t => t.marksShown >= last, 12000);
  check(!!s, `${name}: 마지막에 표시 ${last}개 이상이 한꺼번에 (${s ? s.marksShown : '안 옴'})`);
  await game.shot(`${tag}-last`, `${name}: 마지막 예고(시계 1/4)`);
  await game.send('timescale 1');
  s = await game.until(t => t.sceneShown === 0, 20000);
  check(!!s, `${name}: 끝나면 ${place} 대신 원래 방으로 돌아온다`);
}

async function review2(browser) {
  note('\n## 필살기 2차 개선 (PC)\n');
  // REVIEW2=boss,boss narrows it to those bosses' scenes.
  const want = boss => !process.env.REVIEW2 || process.env.REVIEW2.split(',').includes(boss);
  let s;
  const fight = async (boss, name, phase) => {
    const game = await open(browser, run, Profiles.pc, url);
    await game.startSolo();
    await hold(game, 1200);
    await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal 100000');
    await game.send(`heal 100000; goto boss ${boss}`);
    await game.until(t => has(t.banner, name) || has(t.entrance, name), 8000, game.texts);
    await hold(game, 4500);
    for (let p = 2; p <= phase; p++) {
      await game.send(`heal 100000; clear; boss ${boss} hurt ${p === 2 ? 0.36 : 0.4}`);
      await game.until(t => t.bossPhase === p && !t.interlude, 12000);
      await hold(game, 3000);
    }
    await game.send('heal 100000; clear');
    await calm(game);
    const t = await game.state();
    note(`- ${name}: 장면 시작 (페이즈 ${t.bossPhase}, ${t.bossState}, 생명력 ${Math.round(t.health)})`);
    return game;
  };
  // Between its own attacks and past the after of a finisher it chose itself (they come often, 2026-11-29); the
  // player outlives every blow (a fall sends them home and the boss back to sleep).
  // Waits ms, healing all the while (a heal past the most does not hold: the player is put back to full).
  const hold = async (game, ms) => {
    for (let left = ms; left > 0; left -= 250) {
      await game.send('heal');
      await game.wait(Math.min(250, left));
    }
  };
  const calm = async game => {
    for (let i = 0; i < 100; i++) {
      const t = await game.state();
      if (t.bossState === 'Approach' && !t.finisherStage) break;
      await game.send('heal 100000');
      await game.wait(150);
    }
  };
  let game;
  if (want('antlion')) {
  game = await fight('antlion', '개미귀신', 3);
  await game.send('heal 100000; timescale 0.25; boss antlion use maw');
  await game.wait(600);
  s = await game.state();
  check(s.marksShown >= 3, `개미지옥의 입: 무더기가 나선으로 흘러내린다 (표시 ${s.marksShown})`);
  const slid = s.slides || 0;
  s = (await game.until(t => (t.slides || 0) > slid, 8000)) || await game.state();
  check((s.slides || 0) > slid, `개미지옥의 입: 표시가 가운데로 흘러내린다 (흐른 표시 ${slid} → ${s.slides})`);
  await game.shot('review2-maw', '개미지옥의 입: 비탈 모래가 가운데로 흘러내린다(시계 1/4)');
  await game.send('timescale 1');
  await game.context.close();

  }
  if (want('crown_wraith')) {
  game = await fight('crown_wraith', '왕관의 망령', 3);
  await game.send('heal 100000; timescale 0.25; boss crown_wraith use storm_brand named');
  await game.until(t => t.bossState === 'Telegraph', 6000);
  await game.wait(300);
  s = await game.state();
  note(`- 번개 낙인: 물에 떨어져 커진 번개·웅덩이 ${s.flooded} (웅덩이 ${s.puddles})`);
  await game.shot('review2-storm', '번개 낙인: 웅덩이에 떨어진 번개가 크게 터지고 멀리 번진다(시계 1/4)');
  await game.send('timescale 1');
  await game.context.close();

  }
  if (want('crystal_queen')) {
  game = await fight('crystal_queen', '수정 거미 여왕', 2);
  // Woken without her puzzle (goto boss, as when called back) her cocoons still stand and take four of a boss's six
  // places. The constellation clears them for the six it is drawn over (QueenLight.Six), as her prison does.
  await calm(game);
  const cocoons = (await game.state()).gimmickThings;
  await game.send('heal 100000; clear; boss crystal_queen use shard_hail');
  s = (await game.until(t => t.crystals === 6 && t.gimmickThings === 0, 4000)) || await game.state();
  check(s.gimmickThings === 0 && s.crystals === 6,
    `왕관의 별자리: 고치가 남은 채 깨어나도 수정 여섯이 모두 선다 (고치 ${cocoons} → ${s.gimmickThings}, 수정 ${s.crystals})`);
  await calm(game);
  await game.send('heal 100000; boss crystal_queen breakcrystals');
  await calm(game);
  await game.send('heal 100000; timescale 0.25; boss crystal_queen use prison');
  await game.wait(500);
  s = await game.state();
  check(s.cageMarks >= 4, `수정 감옥: 솟을 자리에 3칸 표시 (표시 ${s.cageMarks}, 이미 선 수정 ${s.crystals})`);
  await game.shot('review2-prison', '수정 감옥: 수정의 속, 솟을 자리마다 3칸 터짐 예고(시계 1/4)');
  await game.send('timescale 1');
  s = (await game.until(t => t.crystals >= 4, 5000)) || await game.state();
  check(s.crystals >= 4, `수정 감옥: 터진 자리에 수정이 솟는다 (${s.crystals})`);
  await game.send('heal 100000; clear; boss crystal_queen hurt 0.4');
  await game.until(t => t.bossPhase === 3 && !t.interlude, 12000);
  await hold(game, 1500);
  await game.send('heal 100000; boss crystal_queen breakcrystals');
  await calm(game);
  await game.send('heal 100000; clear; boss crystal_queen breakcrystals; boss crystal_queen use prison');
  // Broken as soon as the ring stands: ten seconds on it has gone of itself, and those broken would be others.
  const ring = ((await game.until(t => t.crystals >= 6, 6000)) || await game.state()).crystals;
  await game.send('heal 100000; boss crystal_queen breakcrystals 2');
  await game.wait(300);
  const left = (await game.state()).crystals;
  // Her crown is drawn over six: whatever is missing rises again as it begins.
  await game.send('heal 100000; timescale 0.25; boss crystal_queen use shard_hail');
  s = (await game.until(t => t.lineMarks >= 1, 8000)) || await game.state();
  check(s.lineMarks >= 1 && s.crystals === 6, `왕관의 별자리: 수정이 부서져 있어도 여섯을 다시 세우고 별을 긋는다 (전 ${left}, 지금 ${s.crystals}, 빛줄기 ${s.lineMarks})`);
  await game.shot('review2-hail-broken', '왕관의 별자리: 부순 수정까지 여섯이 다시 서서 별자리가 이어진다(시계 1/4)');
  await game.send('timescale 1');
  await game.context.close();

  }
  if (want('black_knight')) {
  game = await fight('black_knight', '발두인', 2);
  await game.send('heal 100000; timescale 0.25; boss black_knight use leap');
  await knightPlace(game, 'leap', 'review2-leap', '깨진 지하');
  await game.context.close();

  }
  if (want('silk_mother')) {
  game = await fight('silk_mother', '아라네', 2);
  // An ultimate now, in a place of its own: a web is left by each of its three falls.
  await calm(game);
  await game.send('heal 100000; boss silk_mother use thread_drop');
  await hold(game, 14000);
  await hold(game, 9000);
  s = await game.state();
  check(s.webs >= 2, `매달린 죽음: 거미줄이 시간으로 사라지지 않는다 (9초 뒤 ${s.webs})`);
  await game.shot('review2-webs', '아라네: 쌓인 거미줄');
  await game.send('heal 100000; clear; boss silk_mother hurt 0.4');
  await game.until(t => t.bossPhase === 3 && !t.interlude, 12000);
  await hold(game, 2500);
  await calm(game);
  const webs = (await game.state()).webs;
  await game.send('heal 100000; boss silk_mother use web_burst');
  // They go with the first shaking of it, a moment after its telegraph.
  s = (await game.until(t => t.bossState === 'Recover', 6000)) || await game.state();
  await game.wait(2500);
  s = await game.state();
  check(s.webs === 0, `실의 폭풍: 쌓인 거미줄이 모두 터져 지워진다 (전 ${webs} → ${s.webs})`);
  await game.context.close();

  }
  if (want('vein_eater')) {
  game = await fight('vein_eater', '그룸', 3);
  await calm(game);
  await game.send('heal 100000; boss vein_eater use cave_in');
  let reach = 0;
  for (let i = 0; i < 25; i++) {
    const t = await game.state();
    reach = Math.max(reach, t.rainReach || 0);
    if (i === 12) await game.shot('review2-cave_in', '갱도 붕괴: 아레나 2/3에 돌 비');
    await game.wait(120);
  }
  check(reach > 4, `갱도 붕괴: 돌이 멀리까지 떨어진다 (가장 먼 돌 ${reach.toFixed(1)}칸)`);
  await game.context.close();
  }
}

// ---------------------------------------------------------------- 필살기 연출 틀 (2026-11-29, F1, Docs/BossFinishers.md 3)
// Every finisher (warn strong) in one frame: its name large in the middle of the screen on a brush stroke in the
// boss's colour, then small under the bar; the room steeped in that colour; the view drawn back to the whole arena;
// the music left as it is; on its first landing a hold, a flash and a shake; its scars six seconds. The pictures are taken
// while it still winds up (the card big, then the band with the dark), and just after it goes off. A finisher of an
// earlier phase (the knight's leap) a step weaker; with less motion no drawing back. PC, then the phone held upright.
async function finishers(browser) {
  // [boss, attack, name, weak, less motion]. The clock runs at an eighth while it winds up (timescale), so the pictures
  // fall inside the big card's 0.7 s and before the wind-up ends.
  // F2 (2026-11-29): every boss's own effects, its phase 2 finishers too. FINISHERS=boss,boss narrows the list.
  let all = [
    ['lava_titan', 'fire_rain', '화산 폭발', false, false],
    ['shrine_samurai', 'ougi', '오의 천섬', false, false],
    ['void_lord', 'black_holes', '검은 구멍', false, false],
    ['black_knight', 'leap', '흑철 낙하', true, false],
    ['lava_titan', 'fire_rain', '화산 폭발(움직임 줄이기)', false, true],
    ['cave_warden', 'core_burst', '코어 폭주', false, false],
    ['antlion', 'maw', '개미지옥의 입', false, false],
    ['crystal_queen', 'shard_hail', '왕관의 별자리', false, false],
    ['mad_general', 'meteors', '천 개의 불화살', false, false],
    ['black_knight', 'judgement', '심판의 일격', false, false],
    ['tide_serpent', 'tsunami', '해일', false, false],
    ['silk_mother', 'web_burst', '실의 폭풍', false, false],
    ['silk_mother', 'thread_drop', '매달린 죽음', true, false],
    ['vein_eater', 'cave_in', '갱도 붕괴', false, false],
    ['vein_eater', 'burrow', '파고드는 이빨', true, false],
    ['crown_wraith', 'storm_brand', '번개 낙인', false, false],
    // F3 (2026-11-29, Docs/BossFinishers.md 2): the nine second phase finishers, used in phase 2 (their boosts are
    // phase 2's), each weak, with no green over it (사람 결정: 초록은 기둥 그늘·화산 폭발 바위만).
    ['cave_warden', 'rockfall', '신전 붕괴', true, false, 2],
    ['crystal_queen', 'prison', '수정 감옥', true, false, 2],
    ['lava_titan', 'rift', '대지 균열', true, false, 2],
    ['void_lord', 'event_collapse', '사건의 지평선', true, false, 2],
    ['tide_serpent', 'abyss_roar', '심해의 포효', true, false, 2],
    ['antlion', 'swallow', '집어삼키는 모래', true, false, 2],
    ['mad_general', 'ghost_cavalry', '유령 기병대', true, false, 2],
    ['crown_wraith', 'procession', '망령의 행렬', true, false, 2],
    ['shrine_samurai', 'renka', '연화 삼섬', true, false, 2],
  ];
  // What each second phase finisher leaves or brings, seen from its first mark until it has gone off (F3).
  const leaves = {
    rockfall: ['기둥', t => t.pillars >= 1, t => t.pillars],
    // 2026-11-29 (Docs/FinisherFixesA.md): wide round the arena, not round the player.
    prison: ['넓게 선 수정', t => t.crystalsWide >= 4, t => `${t.crystalsWide}/${t.crystals}`],
    abyss_roar: ['뒤집힌 물때', t => ((t.serpent || {}).tides || 0) >= 1, t => (t.serpent || {}).tides],
    swallow: ['끌림 구덩이', t => t.pits >= 1, t => t.pits],
    ghost_cavalry: ['기병 대열', t => t.waves >= 1, t => t.waves],
    procession: ['춤꾼 짝', t => t.dancers >= 2 && t.dancersShown >= 2, t => `${t.dancers}/${t.dancersShown}`],
  };
  if (process.env.FINISHERS_F3) all = all.filter(row => row[5] === 2);
  // Where the safe ground is marked green over the finisher: the volcano's cooled rock. The core's burst has none any more:
  // the fallen pillars to stand on are there to be seen.
  const safe = { fire_rain: '식은 바위' };
  if (process.env.FINISHERS) all = all.filter(([boss]) => process.env.FINISHERS.split(',').includes(boss));
  // Each has a place of its own (WorldView.Ultimate.cs) since the bosses' new finishers: the place is the dark, the
  // boss's song plays on through it (finishersongs), and it goes off once, as the last of its beats lands.
  await finisherNamed(browser);
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const pc = profile === Profiles.pc;
    const where = pc ? 'PC' : '휴대폰 세로';
    note(`\n## 필살기 연출 틀 (${where})\n`);
    for (const [boss, attack, name, weak, reduced] of pc ? all : all.slice(0, 2)) {
      const tag = `finisher-${boss}-${attack}${reduced ? '-reduced' : ''}${pc ? '' : '-phone'}`;
      const game = await open(browser, run, profile, url);
      await game.startSolo();
      await game.wait(1200);
      await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
      if (reduced) await game.send('motion reduced');
      await game.send(`heal; goto boss ${boss}`);
      await game.until(t => (t.entrance || '') !== '' || (t.banner || '') !== '', 8000, game.texts);
      await game.wait(4500);
      await game.send('heal; clear');
      await game.wait(1200);
      // Used in the phase it belongs to.
      for (const to of weak ? [2] : [2, 3]) {
        await game.send(`heal 100000; boss ${boss} hurt ${to === 2 ? 0.36 : 0.33}`);
        await game.until(t => t.bossPhase === to, 4000);
        await game.wait(3000);
        await game.send('heal; clear');
        await game.wait(600);
      }
      // Between the boss's own attacks (2026-11-29: just into phase 2 it chose its new finisher by itself, over the one
      // used here), as clip.js does.
      // 2026-11-29 (Docs/BossFinishers.md 13): finishers come often now, so also past the after of one it chose itself.
      for (let i = 0; i < 260; i++) {
        const t = await game.state();
        if (t.bossState === 'Approach' && !t.finisherStage) break;
        await game.send('heal 100000');
        await game.wait(150);
      }
      const song = await songWatch(game);
      const before = song.first.finisherReleases || 0;
      await game.send(`heal 100000; timescale 0.125; boss ${boss} use ${attack}`);
      await game.wait(250);
      // The first read just after use can come before the boss's tick (known): read again until it gathers.
      let s = (await game.until(t => t.finisherStage === 'gather' && (t.finisher || '') !== '', 2000)) || await game.state();
      await game.shot(`${tag}-card`, `${name}: 큰 이름 카드(시계 1/8)`);
      check(s.finisherStage === 'gather' && s.finisher === nameOf(boss, attack), `${where} ${name}: 기 모으기 단계, 이름 (${s.finisher}, ${s.finisherStage})`);
      // A finisher with a place of its own has its name painted across the screen instead of the card (Docs/BossUltimate.md).
      if (s.nameWritten) check(!s.finisherShown, `${where} ${name}: 이름 글자가 크게 뜨고 카드는 겹치지 않는다 (${s.finisherCard || '카드 없음'})`);
      else check(['big', 'shrink'].includes(s.finisherCard) && s.finisherCardWidth > 0 && s.finisherCardWidth <= s.uiWidth, `${where} ${name}: 처음엔 가운데 큰 카드, 화면 폭 안 (${s.finisherCard}, 폭 ${Math.round(s.finisherCardWidth)}/${Math.round(s.uiWidth)})`);
      check(s.finisherWeak === weak, `${where} ${name}: ${weak ? '2페이즈 필살기라 한 단 약하게' : '3페이즈 필살기'} (${s.finisherWeak})`);
      const banded = await game.until(t => t.finisherCard === 'band', 9000);
      await game.shot(`${tag}-gather`, `${name}: 예고 중(막대 밑 띠, 보스 색 어둠${reduced ? '' : ', 물러선 카메라'})`);
      s = await game.state();
      // The swallow catches its target within a second and goes off (2026-11-29): by the band it may be over.
      // The cave-in's rain starts landing as its telegraph ends, while the band is still up (2026-11-29).
      if (attack === 'swallow' || attack === 'cave_in') check(!!banded || ['release', 'after'].includes(s.finisherStage), `${where} ${name}: 띠로 줄었거나 벌써 잡아 터졌다 (${s.finisherCard}, ${s.finisherStage})`);
      else check(!!banded && s.finisherStage === 'gather', `${where} ${name}: 0.7초 뒤 막대 밑 띠로, 아직 예고 중 (${s.finisherCard}, ${s.finisherStage})`);
      check(s.scene === attack && s.sceneShown > 0.9, `${where} ${name}: 제 전장이 다 떠올랐다 (${s.scene || '없음'}, ${Number(s.sceneShown).toFixed(2)})`);
      if (reduced) check(Math.abs(s.viewScale - 1) < 0.01, `${where} ${name}: 움직임 줄이기면 카메라는 그대로 (배율 ${Number(s.viewScale).toFixed(2)})`);
      else check(s.viewScale > 1.15, `${where} ${name}: 카메라가 물러선다 (배율 ${Number(s.viewScale).toFixed(2)})`);
      // Its first beat may be laid a while after the card has gone.
      if (!(s.marksShown > 0)) s = (await game.until(t => t.marksShown > 0, 12000)) || await game.state();
      check(s.marksShown > 0, `${where} ${name}: 전장 위에서도 예고 표시가 보인다 (표시 ${s.marksShown})`);
      if (!reduced) check(s.finisherOwnGather > 0, `${where} ${name}: 고유 연출 — 기 모으기 (그린 프레임 ${s.finisherOwnGather})`);
      if (safe[attack] && !(s.shadesShown > 0)) s = (await game.until(t => t.shadesShown > 0, 12000)) || await game.state();
      if (safe[attack]) check(s.shadesShown >= 1, `${where} ${name}: 안전한 곳(${safe[attack]})에 초록 표시 (${s.shadesShown})`);
      if (weak) check(!(s.shadesShown > 0), `${where} ${name}: 초록 안전 표시 없음 (${s.shadesShown || 0})`);
      // Seconds of beats still to come, at the clock's own pace; slowed again for the picture.
      await game.send('timescale 1');
      // Healed all the while: whoever stands still through all of its beats falls to them, and wakes in the village.
      let left = null;
      for (const end = Date.now() + 25000; Date.now() < end;) {
        const t = await game.state();
        await song.look(t);
        if (leaves[attack] && !left && leaves[attack][1](t)) left = t;
        if ((t.finisherReleases || 0) > before) break;
        await game.send('heal 100000');
        await game.wait(120);
      }
      check(song.result().ok, `${where} ${name}: 보스 곡이 그대로 이어진다 (${song.result().text})`);
      await game.send('timescale 0.125');
      await game.shot(`${tag}-release`, `${name}: 터진 순간(시계 1/8)`);
      await game.send('timescale 1');
      s = await game.state();
      if (leaves[attack]) {
        const [what, ok, count] = leaves[attack];
        left = left || await game.until(ok, 3000);
        check(!!left, `${where} ${name}: ${what}이(가) 생긴다 (${count(left || s)})`);
      }
      check((s.finisherReleases || 0) === before + 1 && ['release', 'after'].includes(s.finisherStage), `${where} ${name}: 마지막 착지에 한 번 터진다 (${(s.finisherReleases || 0) - before}번, ${s.finisherStage})`);
      // The count takes in the bosses' new blows too, some over the finishers' own 160 (the knight's leap: 272); the
      // screen's cap is 420 (WorldView.SkillFx.cs FxMostStamps).
      if (!reduced)
        check(s.finisherOwnRelease >= 1 && s.finisherOwnAfter >= 1 && s.finisherOwnPieces <= 300 && s.finisherOwnLights <= 5,
          `${where} ${name}: 고유 연출 — 발동과 여운, 한 이펙트가 300조각·빛 5개 안 (터짐 ${s.finisherOwnRelease}, 여운 ${s.finisherOwnAfter}, 조각 ${s.finisherOwnPieces}, 빛 ${s.finisherOwnLights})`);
      // The samurai's thousand flashes are its own effect and lay no shared scar (its after is F2's).
      if (pc && !weak && !reduced && boss !== 'shrine_samurai') {
        await game.wait(2200);
        s = await game.state();
        // What is left to see is the place's own: most of the new ones sweep the shared scars away.
        check(s.finisherStage === 'after', `${where} ${name}: 여운이 이어진다 (${s.finisherStage})`);
        // Seen as it comes back: a few seconds on, the boss may be at another of its own.
        const back = await game.until(t => t.finisherStage === '' && Math.abs(t.viewScale - 1) < 0.01, 9000);
        s = back || await game.state();
        check(!!back, `${where} ${name}: 여운이 끝나면 카메라가 돌아온다 (${s.finisherStage || '없음'}, 배율 ${Number(s.viewScale).toFixed(2)})`);
      }
      await game.context.close();
    }
  }
}

// ---------------------------------------------------------------- 필살기 동안의 보스 곡 (2026-12-27, Docs/BossUltimate.md 1)
// A boss's song plays on through its finishers as if nothing had begun: the same song and clip, never begun again, never
// put back in its loop, never quieter. Watched from just before the name is written to the last landing.
async function songWatch(game) {
  // A clip made in code says its place itself; a recorded one is asked of the browser (lib.js songPlace).
  const placed = async t => (t.musicPlace > 0 || !(t.musicLength > 0) ? t : { ...t, musicPlace: (await game.songPlace(t.musicLength)) ?? 0 });
  const first = await placed(await game.state());
  let last = first, at = Date.now(), seen = 0, moved = 0;
  const wrong = [];
  const blame = text => { if (wrong.length < 3 && !wrong.includes(text)) wrong.push(text); };
  return {
    first,
    async look(t) {
      t = await placed(t);
      const now = Date.now();
      if (t.music !== first.music) blame(`곡 ${first.music} → ${t.music}`);
      if (t.musicClip !== first.musicClip || t.musicTurns !== first.musicTurns) blame(`클립 ${first.musicClip} → ${t.musicClip}, 바뀐 횟수 +${t.musicTurns - first.musicTurns}`);
      if (Math.abs(t.musicTarget - first.musicTarget) > 1e-3 || t.musicVolume < Math.min(last.musicVolume, first.musicTarget * 0.95) - 1e-3) blame(`크기 ${Number(t.musicVolume).toFixed(3)} / ${Number(first.musicTarget).toFixed(3)}`);
      // As far on in its loop as the clock is, over its seam too (the page's own pauses leave a second or two between).
      const on = (t.musicPlace - last.musicPlace + t.musicLength) % t.musicLength, real = (now - at) / 1000;
      if (Math.min(Math.abs(on - real), t.musicLength - Math.abs(on - real)) > 2) blame(`자리 ${Number(last.musicPlace).toFixed(1)} → ${Number(t.musicPlace).toFixed(1)}초(지난 시간 ${real.toFixed(1)}초)`);
      moved += on;
      seen++;
      last = t;
      at = now;
    },
    result: () => ({ ok: wrong.length === 0 && seen > 0 && moved > 1 && !!first.music, text: `${first.music}, ${first.musicClip}, ${moved.toFixed(1)}초 이어짐, ${seen}번 봄${wrong.length ? `: ${wrong.join('; ')}` : ''}` }),
  };
}

// Every boss's every finisher (warn strong in boss_attacks.csv, and doom, the knight's judgement), for the song alone: no pictures. FINISHERS=boss,boss
// narrows it. The recorded song is one for all three phases; made in code (SongsMade) they are three, and the third,
// due as the finisher is used, waits for its last landing.
const SongsMade = ['cave_warden', 'hero_kyle'];
async function finishersongs(browser) {
  const sheet = fs.readFileSync(path.join(__dirname, '../../Assets/_Project/Data/Bosses/boss_attacks.csv'), 'utf8').split(/\r?\n/).map(line => line.split(','));
  const [warn, phases] = ['warn', 'phases'].map(name => sheet[0].indexOf(name));
  // The twins' second lays its finishers with the first.
  const rows = sheet.filter(row => ['strong', 'doom'].includes(row[warn]) && row[0] !== 'gate_twins_ember');
  let all = [...new Set(rows.map(row => row[0]))].map(id => [id, false]).concat(SongsMade.map(id => [id, true]));
  if (process.env.FINISHERS) all = all.filter(([id]) => process.env.FINISHERS.split(',').includes(id));
  note(`\n## 필살기 동안의 보스 곡\n`);
  for (const [id, made] of all) {
    const what = `${id}${made ? '(합성 소리)' : ''}`;
    const game = await open(browser, run, Profiles.pc, url);
    try {
      const state = t => (t.bosses || '').split(' ').find(b => b.startsWith(`${id}:`)) || '';
      const phaseOf = t => Number((state(t).match(/:p(\d)/) || [])[1] || 0);
      const free = t => /:(Approach|Recover)/.test(state(t)) && !t.finisherStage;
      for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
      await game.toWorldList({ name: 'playtest', newCharacter: true });
      await game.press('시험장');
      await game.press('시험장 들어가기');
      await game.until(r => r.playing && r.testground, 45000);
      await game.wait(1000);
      await game.send(`test undying on; sounds ${made ? 'made' : 'recorded'}`);
      await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
      await game.wait(500);
      await game.send(`boss ${id} enter again`);
      const woke = await game.until(free, 25000, game.state);
      check(!!woke, `${what}: 싸움을 시작한다 (${woke ? state(woke) : state(await game.state()) || '없음'})`);
      if (!woke) continue;
      for (const row of rows.filter(r => r[0] === id).sort((a, b) => a[phases].length < b[phases].length ? 1 : -1)) {
        const [, attack, name] = row, to = row[phases].startsWith('2') ? 2 : 3;
        for (let i = 0; i < 30 && phaseOf(await game.state()) < to; i++) {
          // The twins go on to a phase together, once both are hurt enough.
          await game.send(['heal', ...(id === 'gate_twins' ? [id, 'gate_twins_ember'] : [id]).map(b => `boss ${b} hurt 0.06`)].join('; '));
          await game.wait(120);
        }
        // The made third song is due now: used at once, it has to wait. Any other time the fight's song has settled.
        const due = made && to === 3;
        if (!due) await game.wait(4000);
        const ready = await game.until(due ? t => phaseOf(t) === 3 : free, 60000, game.state);
        check(!!ready && phaseOf(ready) === to, `${what} ${name}: ${to}페이즈에서 쓴다 (${state(ready || await game.state())})`);
        await game.send(`heal; clear; goto boss ${id}`);
        // Its song has to be up in full first (its own fade in).
        if (!due) await game.until(t => t.musicVolume >= t.musicTarget * 0.99, 8000, game.state);
        const before = (await game.state()).finisherReleases || 0;
        let watch = due ? null : await songWatch(game);
        await game.send(`heal; boss ${id} use ${attack} named`);
        if (due) {
          await game.until(t => t.finisherStage === 'gather', 3000, game.state);
          watch = await songWatch(game);
        }
        let over = null, begun = false, seenLast = '';
        // The longest (the rats' flood) lands for 14 of the game's seconds, and a heavy scene runs slower than the clock here.
        for (const end = Date.now() + 90000; Date.now() < end && !over;) {
          const t = await game.state();
          const on = t.finisherStage === 'gather' || t.finisherStage === 'release';
          if (on && t.finisher === name) begun = true;
          seenLast = `${t.finisher || '없음'}, ${t.finisherStage || '없음'}, ${(t.finisherReleases || 0) - before}번 터짐, ${state(t)}`;
          // Past its last landing the next phase's song may come.
          if ((t.finisherReleases || 0) > before && !on) over = t;
          else await watch.look(t);
          await game.wait(150);
        }
        const { ok, text } = watch.result();
        check(begun && !!over, `${what} ${name}: 이름부터 마지막 착지까지 지켜봤다 (${seenLast})`);
        check(ok && watch.first.music.startsWith(`boss_${id}_`), `${what} ${name}: 보스 곡이 바뀌지도, 처음으로 돌아가지도, 줄지도 않는다 (${text})`);
        if (made) {
          const after = await game.until(t => t.music === `boss_${id}_${to}`, 8000, game.state);
          check(!!after, `${what} ${name}: 끝난 뒤 ${to}페이즈 곡이다 (${(after || await game.state()).music})`);
        }
      }
    } finally {
      await game.context.close();
    }
  }
}

// ---------------------------------------------------------------- 용암 거인의 바닥 (2026-11-28, R2a, Docs/Bosses.md 지형·물체·분노)
// The lava titan's ground: its trail leaves a strip of lava (the first harmless, dimmer), lava cools into black rock;
// from phase 2 three vents stand and burst in turns and its heart overheats (rage); in phase 3 the outer three tiles
// sink into lava with four islands of rock, and its finisher spares only rock. PC, then the phone for the edge.
async function ground(browser) {
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const pc = profile === Profiles.pc;
    note(`\n## 용암 거인의 바닥 (${pc ? 'PC' : '휴대폰'})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    // A level 1 body falls to the titan's blows between the checks (first web check): grown up first.
    await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
    await game.send('heal; goto boss lava_titan');
    await game.until(t => has(t.banner, '용암 거인') || has(t.entrance, '용암 거인'), 8000, game.texts);
    await game.wait(4500);
    let s;
    if (pc) {
      await game.send('heal; clear; boss lava_titan use lava_trail');
      await game.wait(2300);
      s = await game.state();
      check(s.lava >= 1 && s.lavaHarmful === 0 && s.lavaShown >= 1, `용암 줄기가 용암 띠를 남긴다, 첫 번은 피해 없음 (용암 ${s.lava}, 해로움 ${s.lavaHarmful}, 그림 ${s.lavaShown})`);
      await game.shot('ground-lava-first', '첫 용암 띠(피해 없음, 조금 흐림)');
      await game.wait(1500);
      await game.send('heal; boss lava_titan use lava_trail');
      await game.wait(2300);
      s = await game.state();
      check(s.lavaHarmful >= 1, `둘째 용암 띠는 해롭다 (해로움 ${s.lavaHarmful})`);
      await game.shot('ground-lava', '둘째 용암 띠(밝게 끓음)');
      await game.wait(5000);
      s = await game.state();
      check(s.rock >= 1 && s.rockShown >= 1, `시간이 지나면 용암이 식은 바위가 된다 (바위 ${s.rock}, 그림 ${s.rockShown})`);
      await game.shot('ground-rock', '식은 검은 바위');
    }
    await game.send('heal; clear; boss lava_titan hurt 0.36');
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(2500);
    s = await game.state();
    check(s.vents === 3 && s.propsShown === 3, `2페이즈: 분출구 셋 (세상 ${s.vents}, 그림 ${s.propsShown})`);
    if (pc) {
      await game.send('heal; boss lava_titan use eruption');
      await game.wait(600);
      await game.shot('ground-vents', '분출구가 번갈아 터진다(첫 박자)');
      await game.wait(1500);
      await game.shot('ground-vents-2', '분출구 둘째 박자');
      await game.wait(2500);
      await game.send('heal; boss lava_titan rage');
      await game.wait(400);
      s = await game.state();
      check(s.raging && s.rageShown, `심장 과열: 하얗게 빛난다 (분노 ${s.raging}, 그림 ${s.rageShown})`);
      await game.shot('ground-rage', '심장 과열(분노): 흰 빛과 "과열!"');
      await game.send('heal; boss lava_titan use lava_cross');
      await game.wait(1400);
      s = await game.state();
      check(s.lava >= 4 && s.lavaShown >= 4, `용암 십자가 끊긴 용암 둑을 남긴다 (용암 ${s.lava}, 그림 ${s.lavaShown})`);
      await game.shot('ground-cracks', '용암 십자의 용암 둑(분노 중)');
    }
    await game.send('heal; clear; boss lava_titan hurt 0.33');
    await game.until(t => t.bossPhase === 3, 4000);
    await game.wait(1200);
    s = await game.state();
    check(Math.abs(s.floor - 7) < 0.01 && s.edgeShown, `3페이즈: 가장자리 3칸이 용암, 남은 바닥 반지름 7 (${s.floor}, 그림 ${s.edgeShown})`);
    await game.shot(pc ? 'ground-edge' : 'ground-edge-phone', '3페이즈: 가장자리 용암과 식은 바위 섬 넷(차오르는 중)');
    await game.wait(2500);
    s = await game.state();
    check(s.vents === 5, `3페이즈: 분출구 다섯 (${s.vents})`);
    if (pc) {
      await game.shot('ground-edge-full', '가장자리 용암이 다 찬 뒤');
      await game.send('heal; boss lava_titan use fire_rain');
      // Still winding up (its phase 3 wind-up is short): the green on each rock shows.
      await game.wait(450);
      s = await game.state();
      check(s.rock >= 1 || s.edgeShown, `화산 폭발: 안전한 바위가 있다 (바위 ${s.rock})`);
      check(s.shadesShown >= 4, `화산 폭발: 섬 넷과 식은 바위마다 초록 안전 표시 (${s.shadesShown})`);
      await game.shot('ground-refuge', '화산 폭발(필살기): 식은 바위 위만 안전');
    }
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 기둥·광맥·결계 (2026-11-28, R2b, Docs/Bosses.md 기둥·광맥·벽 돌기)
// The cave warden's pillars (its blows raise them and topple them, phase 2 stands two), its core bare when stunned; the vein
// eater's vein, its run through the wall (away, the spot shaking, then out throwing) and the vein eaten (rage); the
// samurai's ring of petals and the silk mother's curtain of webs in phase 3. PC; the phone for pillars and the petals.
async function props(browser) {
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const pc = profile === Profiles.pc;
    note(`\n## 기둥·광맥·결계 (${pc ? 'PC' : '휴대폰'})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
    await game.send('heal; goto boss cave_warden');
    await game.until(t => has(t.banner, '동굴 수호자') || has(t.entrance, '동굴 수호자'), 8000, game.texts);
    await game.wait(4500);
    let s;
    if (pc) {
      await game.send('heal; clear; boss cave_warden use rock_trail');
      s = (await game.until(t => t.pillars >= 1 && t.pillarsShown >= 1, 3000)) || await game.state();
      check(s.pillars >= 1 && s.pillarsShown >= 1, `기둥 줄 눕히기: 바닥에서 기둥이 솟아 선다 (기둥 ${s.pillars}, 그림 ${s.pillarsShown})`);
      await game.shot('props-pillar-trail', '기둥 줄 눕히기: 솟은 돌기둥');
    }
    await game.send('heal; clear; boss cave_warden hurt 0.36');
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(2500);
    s = await game.state();
    check(s.pillars >= 2 && s.pillarsShown >= 2, `2페이즈: 기둥 둘 (기둥 ${s.pillars}, 그림 ${s.pillarsShown})`);
    await game.shot(pc ? 'props-pillars' : 'props-pillars-phone', '2페이즈: 바위 기둥 둘');
    if (pc) {
      await game.send('heal; boss cave_warden use quake');
      await game.wait(1500);
      await game.shot('props-pillar-rise', '끌어 무너뜨리기: 기둥이 솟는다');
      await game.send('heal; boss cave_warden stun');
      await game.wait(400);
      s = await game.state();
      check(s.bossState === 'Stun', `기둥에 박히면 기절 (${s.bossState})`);
      await game.shot('props-core', '기절: 가슴 바위가 떨어져 핵이 드러난다');
      await game.wait(2200);
      await game.send('heal; clear; goto boss vein_eater');
      await game.until(t => has(t.banner, '그룸') || has(t.entrance, '그룸'), 8000, game.texts);
      await game.wait(4500);
      await game.send('heal; clear; boss vein_eater hurt 0.36');
      await game.until(t => t.bossPhase === 2, 4000);
      await game.wait(2500);
      s = await game.state();
      check(s.veins === 1 && s.veinsShown === 1, `2페이즈: 광맥 하나 (광맥 ${s.veins}, 그림 ${s.veinsShown})`);
      await game.shot('props-vein', '2페이즈: 빛나는 광맥');
      await game.send('heal; boss vein_eater use wall_run');
      await game.wait(350);
      s = await game.state();
      check(s.bossAway, `벽 돌기: 벽 속에 들어가 맞지 않는다 (${s.bossAway})`);
      await game.shot('props-wall-shake', '벽 돌기: 나올 자리가 흔들린다');
      // Out of the wall for 0.9 s, then into it again (three runs): wait for the moment it stands out, rather than
      // asking once at a fixed time the command's delay can push into the next run.
      s = (await game.until(t => !t.bossAway && t.bossShots >= 1, 2500)) || await game.state();
      check(!s.bossAway && s.bossShots >= 1, `벽에서 나와 바위를 던진다 (벽 밖 ${!s.bossAway}, 돌 ${s.bossShots})`);
      await game.shot('props-wall-out', '벽 돌기: 나와서 바위 던지기');
      await game.wait(4000);
      await game.send('heal; clear; boss vein_eater use eat_vein');
      await game.wait(2400);
      s = await game.state();
      check(s.raging && s.veins === 0, `광맥을 먹으면 분노 (분노 ${s.raging}, 광맥 ${s.veins})`);
      await game.shot('props-vein-eaten', '광맥을 먹었다: "분노!"');
    }

    await game.send('heal; clear; goto boss shrine_samurai');
    await game.until(t => has(t.banner, '시구레') || has(t.entrance, '시구레'), 8000, game.texts);
    await game.wait(4500);
    await game.send('heal; clear; boss shrine_samurai hurt 0.36');
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(2000);
    await game.send('heal; clear; boss shrine_samurai hurt 0.33');
    await game.until(t => t.bossPhase === 3, 4000);
    await game.wait(3500);
    s = await game.state();
    check(Math.abs(s.floor - 7.5) < 0.01 && s.edgeShown, `시구레 3페이즈: 벚꽃 결계, 남은 바닥 7.5 (${s.floor}, 그림 ${s.edgeShown})`);
    await game.shot(pc ? 'props-petal' : 'props-petal-phone', '시구레 3페이즈: 가장자리 꽃잎 벽');

    if (pc) {
      await game.send('heal; clear; goto boss silk_mother');
      await game.until(t => has(t.banner, '아라네') || has(t.entrance, '아라네'), 8000, game.texts);
      await game.wait(4500);
      await game.send('heal; clear; boss silk_mother hurt 0.36');
      await game.until(t => t.bossPhase === 2, 4000);
      await game.wait(2000);
      await game.send('heal; clear; boss silk_mother hurt 0.33');
      await game.until(t => t.bossPhase === 3, 4000);
      await game.wait(3500);
      s = await game.state();
      check(Math.abs(s.floor - 8) < 0.01 && s.edgeShown, `아라네 3페이즈: 거미줄 커튼, 남은 바닥 8 (${s.floor}, 그림 ${s.edgeShown})`);
      await game.shot('props-web', '아라네 3페이즈: 가장자리 2칸 거미줄 커튼');
    }
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 끌기·숨기·벽 (R3, 2026-11-28, Docs/Bosses.md)
// The antlion's sand pits (thrown, harmless the first time; the big one in the middle from phase 2, three small ones
// round it in phase 3), its humps going round the pit while it lies under, the pit wider each phase, and its marks that run down the slope while
// they are up (the bite behind it, the quicksand, the maw); the tide serpent's wave (its front coming in aslant,
// no green anywhere), its dive (its fin chasing), the water edge, its body winding through the hall and drawn tight, and
// the tidal wave; the silk mother's thread. Every warning is pictured while it is still coming (R2b: a picture 0.9 s on
// was after the blow).
async function forces(browser) {
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const pc = profile === Profiles.pc;
    note(`\n## 끌기·숨기·벽 (${pc ? 'PC' : '휴대폰'})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
    await game.send('heal; goto boss antlion');
    await game.until(t => has(t.banner, '개미귀신') || has(t.entrance, '개미귀신'), 8000, game.texts);
    await game.wait(4500);
    let s, pit1 = 0;
    if (pc) {
      await game.send('heal; clear; boss antlion use pit');
      await game.wait(1300);
      s = await game.state();
      check(s.pits >= 1 && s.pitsShown >= 1, `개미지옥: 모래 구덩이가 남는다 (구덩이 ${s.pits}, 그림 ${s.pitsShown})`);
      await game.shot('forces-pit', '개미지옥: 남은 모래 구덩이(첫 번은 피해 없음, 가운데로 끌림)');
      await game.send('heal; clear; boss antlion use mound');
      await game.wait(600);
      s = await game.state();
      check((s.marksShown || 0) > 0 && !s.bossChasing, `둔덕 돌기: 쫓지 않고 구덩이 둘레에 둔덕이 표시된다 (표시 ${s.marksShown}, 쫓음 ${s.bossChasing})`);
      await game.shot('forces-mound', '둔덕 돌기: 모래 밑으로 잠기고 둔덕이 구덩이를 돈다');
      check(s.sandPit >= 40, `구덩이가 방 가운데에 그려진다 (${s.sandPit / 10}칸)`);
      pit1 = s.sandPit;
      await game.wait(3500);
    }
    await game.send('heal; clear; boss antlion hurt 0.36');
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(2500);
    s = await game.state();
    check(s.pits >= 1 && s.pitsShown >= 1, `2페이즈: 가운데 큰 개미지옥 (구덩이 ${s.pits}, 그림 ${s.pitsShown})`);
    check(s.sandPit > pit1 && s.sandPit >= 50, `2페이즈: 구덩이 입이 넓어진다 (${pit1 / 10} → ${s.sandPit / 10}칸)`);
    await game.shot(pc ? 'forces-bigpit' : 'forces-bigpit-phone', '2페이즈: 가운데 큰 개미지옥');
    await game.send('heal; boss antlion use drag_bite');
    await game.wait(350);
    s = await game.state();
    check((s.marksShown || 0) >= 1, `끌고 물기: 앞 반원이 먼저 표시된다 (표시 ${s.marksShown})`);
    await game.shot(pc ? 'forces-drag' : 'forces-drag-phone', '끌고 물기: 앞 반원을 물고, 이어 비탈 세 자락이 돌며 쓸린다');
    const slid = s.slides || 0;
    s = (await game.until(t => (t.slides || 0) > slid, 4000)) || await game.state();
    check((s.slides || 0) > slid, `끌고 물기: 모래가 가운데로 흘러내린다 (흐른 표시 ${slid} → ${s.slides})`);
    await game.shot(pc ? 'forces-slide' : 'forces-slide-phone', '흐르는 모래: 표시가 비탈을 따라 가운데로 내려온다');
    if (pc) {
      await game.wait(1500);
      await game.send('heal; clear; boss antlion use quicksand');
      await game.wait(400);
      s = await game.state();
      check((s.marksShown || 0) >= 1, `모래늪: 가운데가 꺼진다 (표시 ${s.marksShown})`);
      await game.shot('forces-quicksand', '모래늪: 가운데가 꺼지고, 이어 고리가 조여든다');
      await game.wait(4500);
      await game.send('heal; clear; boss antlion hurt 0.33');
      await game.until(t => t.bossPhase === 3, 4000);
      await game.wait(2500);
      s = await game.state();
      check(s.pits >= 4, `3페이즈: 둘레에 작은 구덩이 셋 (구덩이 ${s.pits}, 그림 ${s.pitsShown})`);
      await game.shot('forces-pits3', '3페이즈: 큰 구덩이와 작은 구덩이 셋');
      await game.send('heal; clear; boss antlion use maw');
      await game.wait(550);
      s = await game.state();
      check(s.warningSign && s.marksShown >= 3, `개미지옥의 입: 경고 표지와 나선으로 선 무더기 (표지 ${s.warningSign}, 표시 ${s.marksShown})`);
      await game.shot('forces-maw', '필살 「개미지옥의 입」: 무더기가 나선으로 가운데로 흘러 모인다');
      await game.wait(2000);
    }

    await game.send('heal; clear; goto boss tide_serpent');
    await game.until(t => has(t.banner, '물살 뱀') || has(t.entrance, '물살 뱀'), 8000, game.texts);
    await game.wait(4500);
    await game.send('heal; clear; boss tide_serpent hurt 0.36');
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(2500);
    await game.send('heal; clear; boss tide_serpent use wave');
    await game.wait(450);
    s = await game.state();
    check(s.marksShown >= 1 && s.shadesShown === 0, `파도: 비스듬한 앞면이 표시되고 초록은 없다 (표시 ${s.marksShown}, 초록 ${s.shadesShown})`);
    await game.shot(pc ? 'forces-wave-front' : 'forces-wave-front-phone', '파도: 벽에서 시작하는 앞면');
    if (pc) {
      await game.wait(1200);
      await game.shot('forces-wave-run', '파도: 앞면이 방을 가로질러 온다');
      await game.wait(3000);
      await game.send('heal; clear; boss tide_serpent use dive');
      await game.wait(700);
      s = await game.state();
      check(s.bossChasing, `잠수 덮치기: 물속에서 쫓아온다 (${s.bossChasing})`);
      await game.shot('forces-dive', '잠수 덮치기: 등지느러미가 쫓아온다');
      await game.wait(2500);
      await game.send('heal; clear; boss tide_serpent hurt 0.33');
      await game.until(t => t.bossPhase === 3, 4000);
      await game.wait(3500);
      s = await game.state();
      check(Math.abs(s.floor - 8) < 0.01 && s.edgeShown, `3페이즈: 가장자리 2칸 얕은 물, 남은 바닥 8 (${s.floor}, 그림 ${s.edgeShown})`);
      await game.shot('forces-water-edge', '3페이즈: 가장자리 얕은 물');
      await game.send('heal; clear; boss tide_serpent use squeeze');
      await game.wait(450);
      s = await game.state();
      check(s.marksShown >= 1 && s.shadesShown === 0, `조이는 물살: 몸이 지나갈 굽이가 표시되고 초록은 없다 (표시 ${s.marksShown}, 초록 ${s.shadesShown})`);
      await game.shot('forces-squeeze', '조이는 물살: 물가를 따라 굽이가 표시된다');
      await game.wait(1300);
      await game.shot('forces-squeeze-run', '조이는 물살: 몸이 S자로 지나가고 굽이를 감아 조인다');
      await game.wait(2500);
      await game.send('heal; clear; boss tide_serpent use tsunami');
      await game.wait(550);
      s = await game.state();
      check(s.warningSign, `해일: 경고 표지 (${s.warningSign})`);
      await game.shot('forces-tsunami', '필살 「해일」: 폭풍 속 모래톱, 벽 하나에서 바다가 들어온다');
      await game.wait(2000);

      await game.send('heal; clear; goto boss silk_mother');
      await game.until(t => has(t.banner, '아라네') || has(t.entrance, '아라네'), 8000, game.texts);
      await game.wait(4500);
      await game.send('heal; clear; boss silk_mother hurt 0.36');
      await game.until(t => t.bossPhase === 2, 4000);
      await game.wait(2500);
      await game.send('heal; clear; boss silk_mother use thread');
      await game.wait(1200);
      s = await game.state();
      check(s.threads >= 1 && s.threadsShown >= 1, `실 잇기: 실이 보스와 이어진다 (실 ${s.threads}, 그림 ${s.threadsShown})`);
      await game.shot('forces-thread', '실 잇기: 6칸보다 멀어지면 끌려간다, 세 대 베면 끊긴다');
    }
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 순서·막간 (R4a, 2026-11-28, Docs/Bosses.md)
// The crystal queen's four crystals singing one after another, her light turning at the crystals she plants, her two
// facing prisms, the egg interlude (named with its seconds under the boss bar) and her
// constellation; Morg's banner, his marked volley (a target at the player's feet), his phantom ranks, the legion
// interlude and his volley of bands. Pictures are taken while each is still coming.
async function order(browser) {
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const pc = profile === Profiles.pc;
    note(`\n## 순서·막간 (${pc ? 'PC' : '휴대폰'})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
    await game.send('heal; goto boss crystal_queen');
    await game.until(t => has(t.banner, '수정 거미 여왕') || has(t.entrance, '수정 거미 여왕'), 8000, game.texts);
    await game.wait(4500);
    let s;
    await game.send('heal; clear; boss crystal_queen use resonance');
    s = (await game.until(t => t.queenLit >= 1 && t.crystals >= 2, 3500)) || await game.state();
    check(s.crystals >= 2 && s.crystalsShown >= 2 && s.marksShown >= 1 && s.queenLit >= 1,
      `공명 순서: 수정이 하나씩 운다 (수정 ${s.crystals}, 그림 ${s.crystalsShown}, 표시 ${s.marksShown}, 빛 ${s.queenLit})`);
    await game.shot(pc ? 'order-chime' : 'order-chime-phone', '공명 순서: 수정 넷이 차례로 울고, 함께 울면 가운데가 빈다');
    await game.wait(4500);
    if (pc) {
      s = await game.state();
      check(s.queenNotes >= 2, `수정마다 종소리 (${s.queenNotes})`);
      await game.send('heal; clear; boss crystal_queen hurt 0.36');
      await game.until(t => t.bossPhase === 2, 4000);
      await game.wait(2500);
      await opened(game);
      await game.send('heal; clear; boss crystal_queen use web_quake');
      await game.wait(1800);
      s = await game.state();
      check(s.crystals >= 1, `수정 꽂기: 수정이 선다 (${s.crystals})`);
      s = (await game.until(t => t.queenBends >= 1, 4000)) || await game.state();
      check(s.queenBends >= 1, `수정 꽂기: 빛이 수정에서 꺾인다 (${s.queenBends})`);
      await game.shot('order-bend', '수정 꽂기: 빛이 수정에서 수정으로 꺾여 달린다');
      await game.wait(3500);
      await game.send('heal; clear; boss crystal_queen use venom_share');
      await game.wait(2000);
      await game.shot('order-beam', '왕관의 빛: 마주 선 수정 둘의 빛깔 부채가 가운데로 모인다(그 뒤 갈라진다)');
      await game.wait(5000);
    }
    await game.send(pc ? 'heal; clear; boss crystal_queen hurt 0.33' : 'heal; clear; boss crystal_queen hurt 0.69');
    await game.until(t => t.bossPhase === 3, 4000);
    s = (await game.until(t => t.interlude && t.eggsShown >= 5 && has(t.interludeShown, '알'), 4000)) || await game.state();
    check(s.interlude && s.eggs === 5 && s.eggsShown === 5 && has(s.interludeShown, '알'),
      `알 막간: 알 다섯, 보스 막대 밑 안내 (막간 ${s.interlude}, 알 ${s.eggs}, 그림 ${s.eggsShown}, "${s.interludeShown}")`);
    await game.shot(pc ? 'order-eggs' : 'order-eggs-phone', '알 막간: 12초 안에 알 다섯을 깬다');
    if (pc) {
      s = (await game.until(t => !t.interlude, 14000)) || await game.state();
      check(!s.interlude, `막간이 끝난다 (${s.interlude})`);
      await game.wait(1500);
      // She opens the phase with a constellation of her own: laid over it, the forced one would show twelve places.
      await game.until(t => t.bossState === 'Approach' && !t.finisherStage, 20000);
      await game.send('heal; clear; boss crystal_queen use shard_hail');
      s = (await game.until(t => t.warningSign && t.lineMarks >= 2, 3000)) || await game.state();
      check(s.warningSign && s.lineMarks >= 2, `「왕관의 별자리」: 경고 표지와 별자리 (표지 ${s.warningSign}, 빛줄기 ${s.lineMarks})`);
      await game.shot('order-constellation', '필살 「왕관의 별자리」: 밤하늘에서 수정에서 수정으로 별자리가 이어진다');
      await game.wait(5000);
    }

    await game.send('heal; clear; goto boss mad_general');
    await tended(game);
    await game.until(t => has(t.banner, '모르그') || has(t.entrance, '모르그'), 8000, game.texts);
    await game.wait(4500);
    await game.send('heal; clear; boss mad_general hurt 0.36');
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(2500);
    await opened(game);
    if (pc) {
      await game.send('heal; clear; boss mad_general use flame_ring');
      await game.wait(1700);
      s = await game.state();
      check(s.banners >= 1 && s.bannersShown >= 1, `군기 꽂기: 군기가 선다 (${s.banners}, 그림 ${s.bannersShown})`);
      await game.shot('order-banner', '군기 꽂기: 부수면 모르그가 비틀거린다');
      await game.send('heal; clear; boss mad_general use marked_volley');
      await game.wait(400);
      s = await game.state();
      check(s.targetsShown >= 1, `호령 표적: 발밑 과녁 (${s.targetsShown})`);
      await game.shot('order-mark', '호령 표적: 따라오다 멈춘다, 걸어 나간다');
      await game.wait(1500);
    }
    await game.send('heal; clear; boss mad_general use dark_cross');
    await game.wait(450);
    s = await game.state();
    check(s.waves >= 1 && s.wavesShown >= 1, `환영 창진: 창병 대열과 틈 (벽 ${s.waves}, 그림 ${s.wavesShown})`);
    await game.shot(pc ? 'order-ranks' : 'order-ranks-phone', '환영 창진: 시작할 자리와 틈');
    if (pc) {
      await game.wait(1300);
      await game.shot('order-ranks-run', '환영 창진: 창병이 아레나를 가로지른다');
    }
    await game.wait(3000);
    await game.send('heal; clear; boss mad_general hurt 0.33');
    await game.until(t => t.bossPhase === 3, 4000);
    s = (await game.until(t => t.interlude && t.waves >= 1 && has(t.interludeShown, '군기'), 5000)) || await game.state();
    check(s.interlude && s.banners >= 1 && has(s.interludeShown, '군기'),
      `군단 막간: 군기와 돌격, 안내 (막간 ${s.interlude}, 군기 ${s.banners}, 벽 ${s.waves}, "${s.interludeShown}")`);
    await game.shot(pc ? 'order-legion' : 'order-legion-phone', '군단 막간: 군기를 부수면 끝난다');
    if (pc) {
      s = (await game.until(t => !t.interlude, 17000)) || await game.state();
      check(!s.interlude, `막간이 끝난다 (${s.interlude})`);
      await game.wait(1500);
      await opened(game);
      // He opens the phase with it himself: an order sent across his own is lost, so it is sent again until it is named.
      // (Without `named` it is laid at once, and there is no name to see.)
      for (let i = 0, named = null; i < 3 && !named; i++) {
        await game.send('heal 100000; clear; boss mad_general use meteors named');
        named = await game.until(t => t.nameWritten, 5000);
        s = named || await game.state();
      }
      check(s.nameWritten && !(s.marksShown > 0), `「천 개의 불화살」: 이름 글자는 첫 예고 앞에 지나간다 (이름 ${s.nameWritten}, 표시 ${s.marksShown})`);
      // Beats of its own now (boss_beats.csv): half the ground at a time, sparks at the feet in between.
      const heard = s.volleysHeard || 0;
      s = (await game.until(t => t.warningSign && t.marksShown >= 1, 9000)) || await game.state();
      check(s.warningSign && s.marksShown >= 1, `「천 개의 불화살」: 땅의 절반을 덮는 예고 (표지 ${s.warningSign}, 표시 ${s.marksShown})`);
      s = (await game.until(t => t.volleysHeard > heard, 6000)) || await game.state();
      check(s.volleysHeard > heard, `「천 개의 불화살」: 화살비 소리 (${heard} → ${s.volleysHeard})`);
      await game.shot('order-volley', '필살 「천 개의 불화살」: 방금 떨어진 띠로 들어간다');
    }
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 분신·되감기·별 미로 (R4b, 2026-11-28, Docs/Bosses.md)
// The crown wraith's mist interlude (named with its seconds), its puddles, the images it forms (only the true one's
// crown gold), its blow copied by them, its sunken hands, and a blow on itself scattering them; the void lord's gates
// and the beam through them, its rewind (an hourglass, the last blasts again in faint violet), its star maze and its
// gravity turned over (a violet rim). Pictures are taken while each is still coming.
async function mirror(browser) {
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const pc = profile === Profiles.pc;
    note(`\n## 분신·되감기·별 미로 (${pc ? 'PC' : '휴대폰'})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
    await game.send('heal; goto boss crown_wraith');
    await game.until(t => has(t.banner, '왕관의 망령') || has(t.entrance, '왕관의 망령'), 8000, game.texts);
    await game.wait(4500);
    let s;
    await game.send('heal; clear; boss crown_wraith hurt 0.36');
    s = (await game.until(t => t.interlude && t.mistShown && has(t.interludeShown, '안개'), 5000)) || await game.state();
    check(s.interlude && s.mistShown && has(s.interludeShown, '안개') && s.puddles >= 2 && s.puddlesShown >= 2,
      `안개 막간: 망령이 안개가 되고 웅덩이가 깔린다 (막간 ${s.interlude}, 안개 ${s.mistShown}, 웅덩이 ${s.puddles}/${s.puddlesShown}, "${s.interludeShown}")`);
    await game.shot(pc ? 'mirror-mist' : 'mirror-mist-phone', '안개 막간: 안개 속 벼락, 웅덩이');
    s = (await game.until(t => !t.interlude && t.clones >= 2 && t.clonesShown >= 2, 9000)) || await game.state();
    check(!s.interlude && s.clones >= 2 && s.clonesShown >= 2, `분신: 안개에서 셋으로 모인다 (분신 ${s.clones}, 그림 ${s.clonesShown})`);
    await game.shot(pc ? 'mirror-clones' : 'mirror-clones-phone', '분신: 진짜는 왕관 없이 푸른 불이 타고, 분신은 흐린 왕관을 썼다');
    if (pc) {
      await game.send('heal; clear; boss crown_wraith use grasp');
      await game.wait(250);
      s = await game.state();
      check(s.clonesShown >= 1 && s.hazards >= 2 && s.marksShown >= 2, `망령의 손길: 왕관의 톱니와 늦게 따라 하는 분신 (예고 ${s.hazards}, 그림 ${s.marksShown})`);
      await game.shot('mirror-mimic', '망령의 손길: 왕관이 할퀴고, 분신이 늦게 따라 한다');
      await game.wait(1500);
    }
    await game.send('heal; clear; boss crown_wraith use sunken_hands');
    await game.wait(500);
    s = await game.state();
    check(s.hands >= 2 && s.handsShown >= 2, `가라앉은 손: 발자국 자리에서 손이 솟는다 (손 ${s.hands}, 그림 ${s.handsShown})`);
    await game.shot(pc ? 'mirror-hands' : 'mirror-hands-phone', '가라앉은 손: 발자국을 앞질러 솟아 붙잡는다');
    await game.wait(1500);
    await game.send('heal; clear; boss crown_wraith clones 2');
    await game.wait(300);
    await game.send('boss crown_wraith strike');
    s = (await game.until(t => t.clones === 0 && t.clonesShown === 0, 2000)) || await game.state();
    check(s.clones === 0 && s.clonesShown === 0, `진짜를 때리면 분신이 모두 흩어진다 (분신 ${s.clones}, 그림 ${s.clonesShown}, 흩어진 수 ${s.clonesBroken})`);

    await game.send('heal; clear; goto boss void_lord');
    await game.until(t => has(t.banner, '공허의 군주') || has(t.entrance, '공허의 군주'), 8000, game.texts);
    await game.wait(4500);
    await game.send('heal; clear; boss void_lord hurt 0.36');
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(2500);
    await opened(game);
    s = await game.state();
    check(s.gates >= 2 && s.gatesShown >= 2, `공간 문: 문 둘이 선다 (${s.gates}, 그림 ${s.gatesShown})`);
    if (pc) {
      await game.send('heal; clear; boss void_lord use beam');
      await game.wait(400);
      await game.shot('mirror-gate', '공허 광선: 한 문으로 들어가 다른 문에서 나온다');
      await game.wait(1500);
    }
    await game.send('heal; clear; boss void_lord use star_fall');
    await game.wait(1800);
    await game.send('heal; boss void_lord use rewind');
    // The way walked, and walked back (Docs/BossRemake.md 4): lines of its own beats, under the hourglass.
    s = (await game.until(t => t.marksShown >= 1 && t.hourglassShown, 3500)) || await game.state();
    check(s.marksShown >= 1 && s.hourglassShown, `되감기: 모래시계와 걸어온 길의 예고 (표시 ${s.marksShown}, 모래시계 ${s.hourglassShown})`);
    await game.shot(pc ? 'mirror-rewind' : 'mirror-rewind-phone', '되감기: 방금 피한 곳이 거꾸로 다시');
    await game.wait(3000);
    await game.send('heal; clear; boss void_lord hurt 0.33');
    await game.until(t => t.bossPhase === 3, 4000);
    s = (await game.until(t => t.interlude && t.mazeRings >= 3 && t.mazeRingsShown >= 3 && has(t.interludeShown, '별'), 5000)) || await game.state();
    check(s.interlude && s.mazeRings >= 3 && s.mazeRingsShown >= 3 && has(s.interludeShown, '별'),
      `별 미로 막간: 고리마다 틈 하나 (막간 ${s.interlude}, 고리 ${s.mazeRings}, 그림 ${s.mazeRingsShown}, "${s.interludeShown}")`);
    await game.shot(pc ? 'mirror-maze' : 'mirror-maze-phone', '별 미로 막간: 바깥 고리부터 떨어진다, 틈으로 걷는다');
    if (pc) {
      await game.wait(4500);
      await game.shot('mirror-maze-burn', '별 미로: 떨어진 고리는 계속 탄다');
      s = (await game.until(t => !t.interlude && t.gravityRimShown, 12000)) || await game.state();
      check(!s.interlude && s.gravityRimShown, `막간 뒤 중력이 뒤집힌다: 화면 둘레 보라 (${s.gravityRimShown})`);
      await game.shot('mirror-gravity', '중력 반전: 화면 둘레가 보라로 숨 쉰다');
    }
    await game.context.close();
  }
}

// ---------------------------------------------------------------- R3·R4 남은 패턴 (2026-11-28, Docs/BossRedesign.md 8)
// The antlion's sand fountain round its pits, the tide serpent's two pools in phase 2 (wading) and the jets across the
// closing walls' gap, the crown wraith's dancers changing places in its phantom rush and its lances bent at the crown, the void lord's
// ring coming back and its falling stars bent toward it. Pictures are taken while each is still coming.
async function leftover(browser) {
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const pc = profile === Profiles.pc;
    note(`\n## R3·R4 남은 패턴 (${pc ? 'PC' : '휴대폰'})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
    let s;
    if (pc) {
      await game.send('heal; goto boss antlion');
      await game.until(t => has(t.banner, '개미귀신') || has(t.entrance, '개미귀신'), 8000, game.texts);
      await game.wait(4500);
      await game.send('heal; clear; boss antlion hurt 0.69');
      await game.until(t => t.bossPhase === 3, 4000);
      await game.wait(2500);
      await opened(game);
      await game.send('heal; clear; boss antlion use sand_fountain');
      await game.wait(350);
      s = await game.state();
      check(s.circleMarks >= 1 && s.marksShown >= 1, `모래 분수: 가는 앞에 모래가 솟는다 (원 ${s.circleMarks}, 그림 ${s.marksShown})`);
      await game.shot('leftover-fountain', '모래 분수: 가는 앞에서 솟고 흩어진 모래가 흘러내린다');
      await game.wait(1500);
    }

    await game.send('heal; clear; goto boss tide_serpent');
    await game.until(t => has(t.banner, '물살 뱀') || has(t.entrance, '물살 뱀'), 8000, game.texts);
    await game.wait(4500);
    await game.send('heal; clear; boss tide_serpent hurt 0.36');
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(2500);
    await opened(game);
    s = await game.state();
    check(s.puddles >= 2 && s.puddlesShown >= 2, `물살 뱀 2페이즈: 웅덩이 둘 (${s.puddles}, 그림 ${s.puddlesShown})`);
    await game.shot(pc ? 'leftover-pools' : 'leftover-pools-phone', '물살 뱀 2페이즈: 얕은 웅덩이 둘(걸음이 느려진다)');
    await game.send('heal; clear; boss tide_serpent hurt 0.33');
    await game.until(t => t.bossPhase === 3, 4000);
    await game.wait(2500);
    await opened(game);
    await game.send('heal; clear; boss tide_serpent use squeeze');
    await game.wait(1500);
    s = await game.state();
    check((s.serpent || {}).lengths >= 1 && s.lineMarks >= 1, `조이는 물살: 몸이 물 위로 솟고 다음 굽이가 표시된다 (몸 ${(s.serpent || {}).lengths}, 굽이 ${s.lineMarks})`);
    await game.shot(pc ? 'leftover-jets' : 'leftover-jets-phone', '조이는 물살: 굽이 사이로 피한다');
    await game.wait(3500);

    await game.send('heal; clear; goto boss crown_wraith');
    await game.until(t => has(t.banner, '왕관의 망령') || has(t.entrance, '왕관의 망령'), 8000, game.texts);
    await game.wait(4500);
    await game.send('heal; clear; boss crown_wraith hurt 0.36');
    await game.until(t => t.bossPhase === 2 && !t.interlude, 12000);
    await game.wait(1500);
    await opened(game);
    await game.send('heal; clear; boss crown_wraith use soul_lance');
    s = (await game.until(t => t.lineMarks >= 2, 1500)) || await game.state();
    check(s.lineMarks >= 2, `넋의 창: 왕관에 맞고 꺾인다 (${s.lineMarks})`);
    await game.shot(pc ? 'leftover-lances' : 'leftover-lances-phone', '넋의 창 2페이즈: 던진 창이 왕관에서 꺾여 사람에게 온다');
    await game.wait(1500);
    if (pc) {
      await game.send('heal; clear; boss crown_wraith use phantom_rush');
      s = (await game.until(t => t.lineMarks >= 2 && t.dancerLines >= 1, 5000)) || await game.state();
      check(s.lineMarks >= 2 && s.dancerLines >= 1, `유령 돌진: 춤꾼 짝이 자리를 바꾸며 긋는다 (줄 ${s.lineMarks}, 춤꾼이 그은 줄 ${s.dancerLines})`);
      await game.shot('leftover-cross', '유령 돌진: 춤꾼 짝이 자리를 바꾼다');
      await game.wait(3000);
    }

    await game.send('heal; clear; goto boss void_lord');
    await game.until(t => has(t.banner, '공허의 군주') || has(t.entrance, '공허의 군주'), 8000, game.texts);
    await game.wait(4500);
    await game.send('heal; clear; boss void_lord hurt 0.36');
    await game.until(t => t.bossPhase === 2, 4000);
    await game.wait(2500);
    await opened(game);
    await game.send('heal; clear; boss void_lord use void_ring');
    // The hoop (Docs/BossRemake.md 4): from a door, past the player, into its pair, several of its marks at once.
    await game.wait(700);
    s = (await game.until(t => t.marksShown >= 3, 2500)) || await game.state();
    check(s.marksShown >= 3, `공허 고리: 테가 문에서 짝문으로 굴러간다 (표시 ${s.marksShown})`);
    await game.shot(pc ? 'leftover-ring' : 'leftover-ring-phone', '공허 고리: 문에서 짝문으로 굴러가는 테');
    await game.wait(2000);
    await game.send('heal; clear; boss void_lord use star_fall');
    s = (await game.until(t => t.starsShown >= 1, 6000)) || await game.state();
    check(s.starsShown >= 1, `별똥별: 별이 문에서 나와 떨어진다 (별 ${s.starsShown})`);
    await game.shot(pc ? 'leftover-stars' : 'leftover-stars-phone', '별똥별: 문에서 나온 별');
    await game.context.close();
  }
}


// ---------------------------------------------------------------- 보스 평타 경고 (2026-12-03, Docs/Bosses.md 경고 표시)
// Every boss attack shows its warning again, plain blows too: the owner found the cave warden's unmarked sweep too hard
// to read. On a PC every boss calls each of its plain blows (bossPlain: no warning sign) and each must glow its tell and,
// but for the few that lay nothing (a thrown rock, a call), mark its reach; on a phone the cave warden's.
const OnceUnmarked = ['cave_warden:sweep', 'crystal_queen:bite', 'lava_titan:fire_wave', 'void_lord:grasp', 'tide_serpent:tail_sweep',
  'antlion:bite', 'vein_eater:claw', 'vein_eater:tunnel_rush', 'vein_eater:spike_line', 'vein_eater:frenzy', 'silk_mother:fang'];
const BossNames = { cave_warden: '동굴 수호자', crystal_queen: '수정 거미 여왕', lava_titan: '용암 거인', void_lord: '공허의 군주',
  tide_serpent: '물살 뱀', antlion: '개미귀신', mad_general: '모르그', crown_wraith: '망령', vein_eater: '그룸', shrine_samurai: '시구레',
  black_knight: '흑기사', silk_mother: '아라네' };
async function bossplain(browser) {
  for (const [profile, bosses] of [[Profiles.pc, Object.keys(BossNames)], [Profiles.phone, ['cave_warden']]]) {
    note(`\n## 보스 평타 경고 (${profile.name})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    for (const id of bosses) {
      await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
      await game.send(`heal; goto boss ${id}`);
      const awake = await game.until(t => t.bossState && t.bossState !== 'Dormant' && t.bossState !== 'Enter' && (t.bossPlain || '') !== '', 15000);
      check(!!awake, `${BossNames[id]}: 깨어나 싸움에 들어간다 (${awake ? awake.bossState : '안 깸'})`);
      if (!awake) continue;
      await game.wait(1500);
      const plain = awake.bossPlain.split(',').filter(a => a);
      check(plain.length > 0, `${BossNames[id]}: 평타 목록 (${plain.join(' ')})`);
      for (const attack of plain) {
        // Back in the arena each time: a blow can knock the player out of it, and a boss then takes no orders.
        // Counted again too: a blow that knocked the player out of the arena took them off its fighters.
        // A boss left alone goes back to sleep: it is let wake again, and a refused order is tried again.
        for (let tries = 0; tries < 4; tries++) {
          await game.send(`heal; clear; goto boss ${id}`);
          await game.until(t => t.bossState && t.bossState !== 'Dormant' && t.bossState !== 'Enter', 15000);
          await game.wait(600);
          await game.send(`boss ${id} join`);
          // Time at a quarter: the wind-up is short (0.6~0.9 s) and a poll takes about half a second.
          const errors = run.errors.length;
          const answer = await game.send(`heal; timescale 0.25; boss ${id} use ${attack}`);
          if (!answer.some(l => l.startsWith('error'))) break;
          await game.send('timescale 1');
          if (tries < 3) run.errors.length = errors;
          await game.wait(1500);
        }
        // One poll for both: the wind-up is short, so the glow and the marks are watched together and
        // whatever was seen at any moment of it counts.
        const needMarks = OnceUnmarked.includes(`${id}:${attack}`);
        let tell = false, marks = 0, seen = '';
        const s = await game.until(t => {
          if (t.bossState === 'Telegraph') {
            tell = tell || t.bossTell === true;
            marks = Math.max(marks, t.marksShown || 0);
            seen = seen || `${t.bossState}:${t.bossAttack}`;
          }
          return tell && (!needMarks || marks > 0);
        }, 5000) || await game.state();
        check(tell, `${BossNames[id]} ${attack}: 전조 동안 몸이 전조 색으로 빛난다 (빛 ${tell}, ${seen || `${s.bossState}:${s.bossAttack}`})`);
        if (needMarks) {
          check(marks > 0, `${BossNames[id]} ${attack}: 예전에 숨겼던 평타도 바닥 표시가 보인다 (표시 ${marks})`);
          if (id === 'cave_warden' || profile === Profiles.phone) await game.shot(`bossplain-${id}-${attack}`, `${BossNames[id]} ${attack} 전조: 바닥 표시와 몸의 빛`);
        }
        check(!s.warningSign, `${BossNames[id]} ${attack}: 평타라 경고 표지는 없다 (${s.warningSign})`);
        await game.send('timescale 1');
      }
      await game.send('heal; clear');
    }
    await game.context.close();
  }
}
// ---------------------------------------------------------------- 실 잣는 어미 아라네 (2026-11-13, Docs/Bosses.md)
// A spider that takes the arena piece by piece. Its fangs are announced by its body alone (no mark, no sign); the rest
// are marked through a wind-up of their own; the thread drop and the eight legs show a warning sign too. Its silk and
// venom stay on the floor: a web that snares, a pool that hurts; and plucked (실의 폭풍), its webs burst where they lie.
// A picture mid wind-up and one just as the blow lands, and the floor a moment after.
async function spider(browser) {
  note('\n## 실 잣는 어미 아라네 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('heal; goto boss silk_mother');
  await tended(game);
  const woke = await game.until(t => has(t.banner, '아라네') || has(t.entrance, '아라네'), 8000, game.texts);
  check(!!woke, `잊힌 신전 곁 둘째 아레나에서 깨면 "실 잣는 어미 아라네 등장" 배너나 이름 카드 (${woke ? woke.banner || woke.entrance : '없음'})`);
  await game.wait(1500);
  await game.shot('spider-awake', '깨어난 아라네');
  // [attack, name, telegraph seconds, marked on the ground, warning sign, what it leaves on the floor]
  const uses = [
    // (2026-11-25, B5b: the unwarned ones 0.2 s shorter, Docs/Bosses.md 구르기 뒤 다시 맞추기)
    ['fang', '독니 찌르기(앞다리를 쳐들고 몸을 세움, 부채꼴 바닥 표시)', 0.6, true, false, 0],
    ['leg_stab', '앞다리 연타(앞다리를 머리 뒤로 젖힘, 거미줄 파문이 이어진다)', 0.8, true, false, 0],
    ['web_shot', '거미줄 뿜기(배를 등 위로 세움, 거미줄이 남는다)', 0.9, true, false, 3],
    ['pounce', '덮치기(천장의 실에 매달려 흔들려 온다)', 0.95, true, false, 0],
    ['venom_spit', '독액 뿜기(몸을 빼고 배를 부풀림)', 0.8, false, false, 0],
    ['venom_pool', '독 웅덩이(독액을 토해 던짐, 웅덩이가 남는다)', 1.1, true, false, 2],
    ['thread_drop', '매달린 죽음(이슬 맺힌 검은 굴, 말뚝 넷, 실을 세 번 타고 내려옴, 경고, 거미줄이 남는다)', 1.5, true, true, 1],
    ['brood', '알주머니 터뜨리기(새끼 거미 넷)', 1.0, false, false, 0],
    // A plain heavy blow since 2026-11-29 (사람 결정: 아라네 필살기는 페이즈당 하나).
    ['eight_legs', '여덟 다리 내려찍기(여덟 다리를 치켜듦)', 1.5, true, false, 0],
    // In a place of its own (Docs/BossUltimate.md): a net over all the floor, one way of it torn open first.
    ['web_burst', '실의 폭풍(은빛 그물을 온 바닥에 치고 한 칸을 찢는다, 경고, 떨림이 칸에서 칸으로 번지고 매단 고치를 깬 칸에서 끊긴다)', 1.5, true, true, 0],
  ];
  for (const [attack, name, telegraph, marked, strong, pools] of uses) {
    await game.send('heal 100000; clear');
    // Long enough for what the last attack left on the floor to be gone.
    await game.wait(pools > 0 ? 1800 : 1500);
    // And the ring a common attack now chains on (B5b follow) gone too, so a mark seen below is this attack's own.
    await game.until(t => !((t.marksShown || 0) > 0), 3000, game.state);
    await game.send(`heal 100000; boss silk_mother use ${attack}${attack === 'web_burst' ? ' named' : ''}`);
    if (attack === 'web_burst') {
      const named = await game.until(t => (t.nameWritten || t.finisherStage === 'gather') && !t.finisherShown, 2500, game.state);
      check(!!named, `실의 폭풍: 제 자리로 바뀌고 이름 글자가 뜬다 (${named ? named.finisherStage : '없음'})`);
      await game.until(t => (t.marksShown || 0) > 0, 2500, game.state);
    }
    else await game.wait(Math.round(telegraph * 600));
    const s = await game.state();
    const shots = attack === 'venom_spit' || attack === 'brood';
    if (!shots) check(((s.marksShown || 0) > 0) === marked, `${name}: 전조 동안 바닥 표시 ${marked ? '있음' : '없음'} (표시 ${s.marksShown})`);
    check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
    check(has(s.bosses, `:Telegraph:${attack}`), `${name}: 그 공격의 전조 중 (${s.bosses})`);
    await game.shot(`spider-${attack}`, `${name} 전조`);
    await game.wait(Math.round(telegraph * 400) + 80);
    await game.shot(`spider-${attack}-hit`, `${name} 터진 순간`);
    if (pools > 0) {
      // Its first fall comes 3.8 s in; and it is let come to its own end before the next (Docs/BossUltimate.md).
      await game.wait(attack === 'thread_drop' ? 3200 : 500);
      const after = await game.state();
      check((after.pools || 0) >= pools && (after.poolsShown || 0) >= pools, `${name}: 바닥에 ${pools}개 넘게 남는다 (월드 ${after.pools}, 화면 ${after.poolsShown})`);
      await game.shot(`spider-${attack}-floor`, `${name} 뒤 바닥`);
      if (attack === 'thread_drop') await game.wait(9000);
    }
  }
  // Walk into a web: caught, and slower.
  await game.send('heal 100000; clear');
  // Healed through the wait: the level 1 body falls to its blows meanwhile (2026-11-29 web check).
  for (let i = 0; i < 8; i++) {
    await game.wait(1000);
    await game.send('heal');
  }
  await game.send('heal 100000; boss silk_mother use web_shot');
  await game.wait(1500);
  const webbed = await game.state();
  check((webbed.pools || 0) >= 3, `거미줄 셋이 깔렸다 (${webbed.pools})`);
  await game.send('heal; goto pool');
  await game.wait(400);
  const caught = await game.state();
  check(caught.snared === true, `거미줄 위에 서면 묶인다 (snared ${caught.snared})`);
  const moved = await game.state();
  check(Math.abs(moved.x - caught.x) + Math.abs(moved.y - caught.y) < 2, '묶인 자리에 그대로 있다');
  await game.shot('spider-snared', '거미줄에 묶인 플레이어');
  await game.send('heal 100000; clear; boss silk_mother hurt 0.36');
  await game.wait(700);
  await game.shot('spider-phase2', '2페이즈 울부짖음');
  await game.send('heal 100000; boss silk_mother hurt 0.34');
  await game.wait(2600);
  const last = await game.state();
  check(has(last.bosses, 'silk_mother') && has(last.bosses, ':p3:'), `체력을 깎으면 3페이즈 (${last.bosses})`);
  await game.shot('spider-phase3', '3페이즈(무늬가 타오르고 독이 흐른다)');
  await game.send('heal 100000; boss silk_mother hurt 1');
  await game.wait(900);
  await game.shot('spider-fall', '쓰러지는 아라네(다리를 오므린다)');
  await game.wait(1500);
  await game.shot('spider-fallen', '쓰러진 뒤');
  await game.context.close();
}

// ---------------------------------------------------------------- 검은 성 문지기 서리와 잿불 (EB1, 2026-12-22, Docs/Bosses.md 쌍둥이 보스)
// Two bodies in one fight: they stand frozen before their gate, wake as one, share their phases, and one felled alone
// rises again. Every attack's picture mid wind-up and as it lands, then a fall, a rise and the two felled together.
async function twins(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    note(`\n## 검은 성 문지기 서리와 잿불 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    const pc = profileName === 'pc';
    const shot = (name, text) => game.shot(`twins-${name}${pc ? '' : `-${profileName}`}`, text);
    // In the test ground, whose player never falls ("죽지 않기"): a fall sends them to the door and the pair back to
    // sleep in their first phase. Of the pair's level, and healed all the while.
    const rest = async ms => {
      for (let left = ms; left > 0; left -= 250) {
        await game.send('heal');
        await game.wait(Math.min(250, left));
      }
    };
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: 'playtest', newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    await game.until(r => r.playing && r.testground, 45000);
    await game.wait(1200);
    await game.send('test undying on; test hits hide');
    await game.send('xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses hold; heal; clear; goto boss gate_twins');
    await game.wait(2500);
    let s = await game.state();
    check((s.bosses.match(/gate_twins/g) || []).length === 2, `굴에 두 몸이 함께 있다 (${s.bosses})`);
    check(s.arenaForm === 'Split', `얼음 벽으로 갈린 문 앞 (${s.arenaForm})`);
    await shot('asleep', '문 앞에 등을 맞대고 얼어 있는 둘');
    await game.send('bosses wake; heal; boss gate_twins enter');
    await rest(1500);
    await shot('entrance-1', '등장: 얼음이 갈라진다');
    await rest(1500);
    await shot('entrance-2', '등장: 둘이 깨어난다');
    const woke = await game.until(t => /gate_twins:[^ ]*:(Approach|Recover|Telegraph|Strike)/.test(t.bosses || ''), 9000, game.state);
    check(!!woke, `둘이 싸움을 시작한다 (${woke ? woke.bosses : '없음'})`);
    await game.wait(400);
    s = await game.state();
    check((s.ui.twinBars || []).filter(Boolean).length === 2, `체력 막대가 둘 (${JSON.stringify(s.ui.twinBars)})`);
    check((s.ui.twinBars || []).every(b => /\|1(\.00)?$|\|0\.9/.test(b)), '둘 다 가득 찼다');
    await shot('bars', '두 체력 막대');
    // The way in from the entry room stands in fog while they fight, one fog for the two. It is the same few tiles once the
    // inner wall has broken: three wide, three deep.
    const fog = s.fogWallShown || 0;
    check(fog >= 1 && fog <= 14, `싸움이 시작되면 굴로 드는 길에 안개벽이 선다 (${fog})`);
    check((String(s.gimmickSounds).match(/fog[^\d]*(\d+)/) || [])[1] === '1', `안개벽이 서는 소리는 둘이서 한 번 (${s.gimmickSounds})`);
    if (s.fogWallDx !== undefined) await game.send(`heal; goto ${s.fogWallDx} ${s.fogWallDy}`);
    await rest(700);
    await shot('fog', '싸움 중 굴로 드는 길에 선 안개벽(안에서 본 모습)');
    // [body, attack, name, telegraph seconds, warning sign, phase it belongs to]
    const uses = [
      ['gate_twins', 'ice_lance', '얼음 창', 0.9, false, 1], ['gate_twins', 'frost_rush', '서리 미끄럼', 0.9, false, 1],
      ['gate_twins', 'frost_sweep', '서리 베기', 0.8, false, 1], ['gate_twins', 'ice_shard', '얼음 거울 세우기', 1.1, false, 1],
      ['gate_twins_ember', 'ember_spiral', '불씨 회오리', 0.9, false, 1], ['gate_twins_ember', 'fire_wall', '재의 벽', 1.0, false, 1],
      ['gate_twins_ember', 'ember_sweep', '잿불 베기', 0.8, false, 1], ['gate_twins_ember', 'cinder_fall', '재 떨어뜨리기', 0.9, false, 2],
      ['gate_twins', 'bound_cord', '묶인 줄', 1.0, false, 2], ['gate_twins', 'mirror_step', '거울 걸음', 1.0, false, 2],
      ['gate_twins', 'frost_mirror', '서리 거울', 1.6, true, 2], ['gate_twins', 'ice_and_ash', '얼음과 재', 1.0, false, 3],
      ['gate_twins', 'door_vow', '닫힌 문의 맹세', 1.6, true, 3],
    ];
    // What the pair leave (2026-12-23 rework, Docs/BossRework.md 4.2): the brand on the player, its bursts, the ground of the
    // two colours, the pieces that stand up out of a blow. Read at every look, checked once at the end. And the words of a
    // low screen: a banner never under the boss bar's strip nor over a finisher's big name.
    const seen = { worn: new Set(), brands: 0, bursts: 0, frost: 0, embers: 0, stood: 0, sheltersMost: 0, stormsLanded: 0 }, words = [];
    const look = (t, where) => {
      const k = t.twins || {};
      if (k.worn && k.worn !== 'None') seen.worn.add(k.worn);
      for (const key of ['brands', 'bursts', 'frost', 'embers', 'stood', 'sheltersMost', 'stormsLanded']) seen[key] = Math.max(seen[key], k[key] || 0);
      const banner = t.ui && t.ui.banner;
      if (!banner || !(banner[2] > 0)) return;
      if (t.ui.infoLines && t.ui.infoLines[2] > 0 && overlaps(banner, t.ui.infoLines)) words.push(`${where}: 배너 ${banner.map(Math.round)} / 시각·장소 ${t.ui.infoLines.map(Math.round)}`);
      if (overlaps(banner, t.ui.bossBar)) words.push(`${where}: 배너 ${banner.map(Math.round)} / 보스 막대 ${t.ui.bossBar.map(Math.round)}`);
      const middle = t.finisherCardMiddle, card = ['big', 'shrink'].includes(t.finisherCard) && t.finisherCardWidth > 0;
      if (card && banner[1] < middle && middle < banner[1] + banner[3]) words.push(`${where}: 배너 ${banner.map(Math.round)} / 필살기 이름 가운데 ${Math.round(middle)}`);
    };
    // On the phones too: the cord, and the storm that only the other's colour spares from (Docs/BossRework.md 7.6).
    const small = ['bound_cord', 'cinder_fall'];
    let phase = 1;
    for (const [body, attack, name, telegraph, strong, from] of uses) {
      if (!pc && !strong && !small.includes(attack) && from === phase) continue;
      if (from > phase) {
        phase = from;
        await game.send(phase === 2 ? 'heal; clear; boss gate_twins hurt 0.35; boss gate_twins_ember hurt 0.35' : 'heal; clear; boss gate_twins hurt 0.3; boss gate_twins_ember hurt 0.3');
        await game.wait(700);
        await shot(`phase${phase}`, `${phase}페이즈: 둘이 함께 울부짖는다`);
        look(await game.state(), `${phase}페이즈 배너`);
        await rest(2600);
        s = await game.state();
        check((s.bosses.match(new RegExp(`gate_twins[^ ]*:p${phase}:`, 'g')) || []).length === 2, `둘이 같이 ${phase}페이즈 (${s.bosses})`);
        if (phase === 2) await shot('wall-broken', '얼음 벽이 깨진 뒤의 방');
        check(s.fogWallShown === fog, `${phase}페이즈에도 안개벽은 드는 길에만 (${s.fogWallShown})`);
        await opened(game);
        if (!pc && !strong && !small.includes(attack)) continue;
      }
      // Before the two again, whatever the last blow pushed them to: both bodies and the marks are in the picture.
      await game.send('heal; clear; goto boss gate_twins');
      await rest(1300);
      // A finisher (a new phase opens with one) is let through first: its sign and its marks are not this attack's.
      await game.until(t => !((t.marksShown || 0) > 0) && !t.warningSign && !/gate_twins[^ ]*:Announce/.test(t.bosses || ''), 12000, game.state);
      await game.send(`heal; boss ${body} use ${attack}`);
      // The command itself takes a quarter of a second to arrive: late in a short wind-up the mark is already gone.
      await game.wait(Math.max(50, Math.round(telegraph * 600) - 250));
      s = (strong ? await signed(game, 3000) : await game.until(t => (t.marksShown || 0) + (t.wavesShown || 0) > 0, 1500, game.state)) || await game.state();
      const marks = (s.marksShown || 0) + (s.wavesShown || 0);
      check(marks > 0, `${name}: 전조 동안 바닥 표시가 있다 (${marks})`);
      // A wall is cut by the lair's own ground: it was once looked for among the field's arenas and never drawn.
      if (attack === 'fire_wall') check((s.wavesShown || 0) > 0, `${name}: 벽이 굴 안에 그려진다 (${s.wavesShown})`);
      // The page tells of one sign for the whole lair: while the other of the two announces its finisher, the sign is theirs.
      const other = body === 'gate_twins' ? 'gate_twins_ember' : 'gate_twins';
      const theirs = new RegExp(`(^| )${other}:[^ ]*:Announce:`).test(s.bosses || '');
      check(!!s.warningSign === (strong || theirs), `${name}: 경고 표지 ${strong ? '있음' : theirs ? '짝의 필살기 것만' : '없음'} (${s.warningSign})`);
      check(has(s.bosses, `:Telegraph:${attack}`), `${name}: 그 공격의 전조 중 (${s.bosses})`);
      await shot(attack, `${name} 전조`);
      look(s, name);
      await rest(Math.round(telegraph * 400) + 80);
      await shot(`${attack}-hit`, `${name} 터진 순간`);
      look(await game.state(), `${name} 터진 순간`);
      // Before the later beats: the cord lasts 4.6 s, and a slow machine's pictures outlast it.
      if (attack === 'bound_cord') {
        await rest(500);
        s = await game.state();
        check((s.twins.cords || 0) > 0, `묶인 줄: 둘 사이에 줄이 남는다 (${s.twins.cords})`);
        await shot('cord', '둘 사이에 남은 줄');
      }
      // The storm: the ground the other has coloured is lit up while the rest of the hall is red, then it lands.
      if (attack === 'ice_shard' || attack === 'cinder_fall') {
        // Used once more with no pictures before it, and the host stopped for the picture: on a slow machine the two
        // above outlast the storm's whole warning.
        await game.until(t => !((t.marksShown || 0) > 0) && !t.warningSign, 12000, game.state);
        await game.send('heal; clear; goto boss gate_twins');
        await rest(600);
        const landed = ((await game.state()).twins || {}).stormsLanded || 0;
        await game.send(`heal; boss ${body} use ${attack}`);
        const storm = await game.until(t => ((t.twins || {}).shelters || 0) > 0, 9000, game.state);
        await game.send('speed 0');
        check(!!storm, `${name}: 폭풍 동안 다른 색 바닥이 안전하게 떠 보인다 (${storm ? storm.twins.shelters : 0}칸)`);
        await shot(`${attack}-storm`, `${name}: 방을 덮는 폭풍과 안전한 바닥`);
        await game.send('speed 1');
        if (storm) look(storm, `${name} 폭풍`);
        const fell = await game.until(t => ((t.twins || {}).stormsLanded || 0) > landed, 4000, game.state);
        check(!!fell, `${name}: 폭풍이 떨어진다 (${fell ? fell.twins.stormsLanded : landed})`);
        await shot(`${attack}-storm-hit`, `${name}: 폭풍이 떨어진 순간`);
      }
      // The beats after the first: the picture of the attack as it is played, not of its opening alone.
      if (pc || strong) {
        await rest(900);
        await shot(`${attack}-on`, `${name} 뒤 박자`);
        look(await game.state(), `${name} 뒤 박자`);
      }
    }
    look(await game.state(), '공격이 끝난 뒤');
    check(seen.worn.size > 0 && seen.brands > 0, `맞으면 몸에 속성 표식이 붙어 보인다 (${[...seen.worn].join(', ') || '없음'})`);
    if (pc) check(seen.worn.size === 2, `서리와 잿불 표식을 둘 다 봤다 (${[...seen.worn].join(', ')})`);
    if (pc) check(seen.bursts > 0, `같은 속성에 또 맞으면 표식이 터진다 (${seen.bursts})`);
    check(seen.frost > 0 && seen.embers > 0, `바닥에 얼음과 불씨가 남는다 (얼음 ${seen.frost}칸, 불씨 ${seen.embers}칸)`);
    check(seen.stood > 0, `얼음 날·불기둥이 바닥에서 솟는다 (${seen.stood})`);
    check(!words.length, `배너가 보스 막대·필살기 이름·시각과 장소 글자와 겹치지 않는다${words.length ? ` (${words.join(' · ')})` : ''}`);
    // One down alone: it lies, its bar counts, and it rises.
    await game.send('heal; clear');
    await game.until(t => !/gate_twins_ember:[^ ]*:Roar/.test(t.bosses || ''), 5000, game.state);
    await game.send('heal; boss gate_twins_ember hurt 1');
    await game.wait(900);
    s = await game.state();
    check(/gate_twins_ember:[^ ]*:Down/.test(s.bosses), `잿불만 쓰러지면 쓰러져 있다 (${s.bosses})`);
    check((s.ui.twinBars || []).some(b => /쓰러짐 · \d+초/.test(b)), `막대가 되살아날 때까지를 센다 (${JSON.stringify(s.ui.twinBars)})`);
    await shot('down', '잿불이 쓰러짐');
    let up = null;
    for (let i = 0; i < 30 && !up; i++) {
      await game.send('heal; clear');
      up = await game.until(t => /gate_twins_ember:[^ ]*:(?!Down)/.test(t.bosses || ''), 1000, game.state);
    }
    check(!!up, `시간이 지나면 되살아난다 (${up ? up.bosses : '없음'})`);
    await shot('rise', '되살아나는 잿불');
    // Both within the time: felled.
    await rest(1500);
    await game.send('heal; clear; boss gate_twins_ember hurt 1');
    await rest(1200);
    await game.send('heal; boss gate_twins hurt 1');
    await game.wait(700);
    await shot('fall', '둘이 함께 쓰러진다');
    await game.wait(1500);
    s = await game.state();
    check(!has(s.bosses, 'gate_twins'), `둘 다 쓰러지면 싸움이 끝난다 (${s.bosses})`);
    await shot('fallen', '쓰러진 뒤');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 왕국 거신 아스트라 (EB3, 2026-12-22, Docs/Bosses.md 시계 보스)
// A clock for a hall: three chains to cut, two arms that are its hands turning on the floor, plates that hold them, a ring
// that carries you, and noon's bell and time's stop. Every attack's picture mid wind-up and as it lands, then its fall.
async function dial(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    note(`\n## 왕국 거신 아스트라 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    const pc = profileName === 'pc';
    const shot = (name, text) => game.shot(`dial-${name}${pc ? '' : `-${profileName}`}`, text);
    const rest = async ms => {
      for (let left = ms; left > 0; left -= 250) {
        await game.send('heal');
        await game.wait(Math.min(250, left));
      }
    };
    const id = 'royal_colossus';
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: 'playtest', newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    await game.until(r => r.playing && r.testground, 45000);
    await game.wait(1200);
    await game.send('test undying on; test hits hide');
    await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
    await game.wait(2500);
    let s = await game.state();
    check(s.arenaForm === 'Dial' && s.dial.hall, `시계 홀에 들어왔다 (${s.arenaForm}, ${s.dial.hall})`);
    check(s.dial.chains === 3 && s.gimmickThings === 3, `사슬 셋이 거신을 묶고 있다 (${s.dial.chains}, ${s.gimmickThings})`);
    check(s.dial.pose === 'Chained', `묶인 자세 (${s.dial.pose})`);
    await shot('asleep', '사슬 셋에 묶여 팔을 늘어뜨린 거신');
    for (const n of [1, 2, 3]) {
      await game.send(`heal; goto gimmick ${n}`);
      await game.wait(700);
      if (n === 1) await shot('chain', '사슬 말뚝 곁의 [끊기] 단추');
      const pressed = await game.press(/^끊기/);
      check(pressed, `[끊기]를 눌렀다 (사슬 ${n})`);
      if (n < 3) {
        const cut = await game.until(t => t.gimmickThings === 3 - n || t.gimmickLit === n, 5000, game.state);
        check(!!cut, `사슬 ${n}개를 끊었다 (${cut ? `남은 것 ${cut.gimmickThings}, 끊긴 것 ${cut.gimmickLit}` : '없음'})`);
        if (n === 1) await shot('chain-cut', '사슬 하나가 끊긴 순간');
      }
    }
    await game.until(t => !/royal_colossus:[^ ]*:Dormant/.test(t.bosses || ''), 5000, game.state);
    await rest(900);
    await shot('entrance-1', '등장: 풀려난 거신의 눈이 켜진다');
    await rest(1600);
    await shot('entrance-2', '등장: 두 팔을 치켜든다');
    const woke = await game.until(t => /royal_colossus:[^ ]*:(Approach|Recover|Telegraph|Strike)/.test(t.bosses || ''), 9000, game.state);
    check(!!woke, `싸움을 시작한다 (${woke ? woke.bosses : '없음'})`);
    await game.send(`heal; clear; goto boss ${id}`);
    await rest(1500);
    s = await game.state();
    check(s.dial.hands === 2, `두 팔이 시침과 분침으로 돈다 (${s.dial.hands})`);
    await shot('hands', '바닥을 도는 시침과 분침, 그것을 가리키는 두 팔');
    // The ring that carries.
    await game.send('heal; goto ring');
    await game.wait(300);
    const on = await game.state();
    await rest(1000);
    s = await game.state();
    const moved = Math.hypot(s.x - on.x, s.y - on.y);
    check(moved > 0.8, `바깥 고리가 서 있는 사람을 나른다 (${moved.toFixed(2)}칸)`);
    check(s.dial.turn !== on.dial.turn, `고리 그림도 돈다 (${on.dial.turn} → ${s.dial.turn})`);
    await shot('ring', '도는 톱니 고리 위');
    // [attack, name, telegraph seconds, finisher, phase it belongs to]
    const uses = [
      ['hour_bell', '정각의 종', 1.2, false, 1], ['cog_shot', '톱니 쏘기', 1.0, false, 1], ['arm_slam', '내려찍기', 0.95, false, 2],
      ['wind_back', '거꾸로 감기', 1.0, false, 2], ['noon_bell', nameOf('royal_colossus', 'noon_bell'), 2.6, true, 2], ['time_stop', nameOf('royal_colossus', 'time_stop'), 2.6, true, 3],
    ];
    let phase = 1;
    const quiet = () => game.until(t => !t.warningSign && !((t.marksShown || 0) > 0) && !/royal_colossus:[^ ]*:(Announce|Roar|Telegraph|Strike)/.test(t.bosses || ''), 14000, game.state);
    for (const [attack, name, telegraph, strong, from] of uses) {
      if (from > phase) {
        phase = from;
        await game.send(`heal; clear; boss ${id} hurt ${phase === 2 ? 0.35 : 0.26}`);
        await game.wait(700);
        await shot(`phase${phase}`, `${phase}페이즈: 김을 뿜으며 포효한다`);
        await rest(2600);
        s = await game.state();
        check(has(s.bosses, `:p${phase}:`), `${phase}페이즈 (${s.bosses})`);
        if (phase === 2) {
          // The plates come up only now, and its finisher comes first, its hands gone from the floor till it is over. So
          // someone stands on a plate through a few of its attacks, till between two of them one hand of the two stands:
          // an arm wound up holds its hand too, and time stopped holds both.
          let held = null;
          for (let i = 0; i < 9 && !held; i++) {
            await game.send('heal; goto holdplate 1');
            held = await game.until(t => t.dial.hands === 2 && t.dial.held === 1 && /royal_colossus:[^ ]*:(Approach|Recover)/.test(t.bosses || ''), 5000, game.state);
          }
          check(!!held, `파란 숫자 판에 서면 바늘이 멈춘다 (${held ? held.dial.held : 0})`);
          await shot('held', '파란 판을 밟아 멈춘 바늘');
        }
        if (phase === 3) {
          const three = await game.until(t => t.dial.hands === 3, 15000, game.state);
          check(!!three, `초침까지 바늘이 셋 (${three ? three.dial.hands : s.dial.hands})`);
          await shot('three-hands', '초침이 나온 뒤의 세 바늘');
        }
      }
      if (!pc && !strong && from === 1) continue;
      await game.send(`heal; clear; goto boss ${id}`);
      await rest(1000);
      await quiet();
      const before = (await game.state()).dial;
      await game.send(`heal; boss ${id} use ${attack}`);
      await game.wait(Math.max(50, Math.round(telegraph * 600) - 250));
      s = await game.state();
      check(has(s.bosses, `:Telegraph:${attack}`), `${name}: 그 공격의 전조 중 (${s.bosses})`);
      if (attack !== 'wind_back') check((s.marksShown || 0) + (s.dial.hands || 0) > 0, `${name}: 전조 동안 바닥 표시가 있다 (${s.marksShown}, 바늘 ${s.dial.hands})`);
      check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
      if (attack === 'time_stop') {
        // The telegraph may only just have begun: the colour takes a moment to go.
        const grey = await game.until(t => t.dial.still > 0.3, 3000, game.state);
        check(!!grey, `시간 정지: 화면이 잿빛이 된다 (${grey ? grey.dial.still : s.dial.still})`);
      }
      if (attack === 'time_stop') check(s.dial.numbers - before.numbers >= 6, `${name}: 멈춘 톱니가 떨어질 차례를 달고 떠 있다 (${s.dial.numbers - before.numbers})`);
      await shot(attack, `${name} 전조`);
      await rest(Math.round(telegraph * 400) + 80);
      await shot(`${attack}-hit`, `${name} 터진 순간`);
      if (attack === 'cog_shot' || attack === 'arm_slam' || attack === 'wind_back') {
        await rest(attack === 'arm_slam' ? 500 : 900);
        s = await game.state();
        if (attack === 'cog_shot') check(s.dial.wheels > before.wheels, `${name}: 톱니가 구른다 (${s.dial.wheels - before.wheels})`);
        if (attack === 'arm_slam') check(s.dial.needles > before.needles, `${name}: 두 팔의 바늘이 칸마다 끊어 돈다 (${s.dial.needles - before.needles})`);
        if (attack === 'wind_back') check(s.dial.wound > before.wound, `${name}: 큰 추가 판을 가로질러 흔들린다 (${s.dial.wound - before.wound})`);
        await shot(`${attack}-later`, `${name}: 이어지는 박자`);
      }
      if (attack === 'noon_bell') {
        await rest(900);
        s = await game.state();
        check(s.dial.cracked > 0, `정오의 종: 터진 자리의 숫자 판에 금이 간다 (${s.dial.cracked})`);
        await shot('noon_bell-later', '정오의 종: 열두 번 울리며 비는 숫자가 한 칸씩 돈다');
      }
      if (attack === 'time_stop') {
        await rest(350);
        s = await game.state();
        await shot('time_stop-later', '시간 정지: 색이 돌아오며 톱니가 차례로 떨어진다');
        const back = await game.until(t => t.dial.still < 0.05, 5000, game.state);
        check(!!back, `시간 정지: 색이 돌아온다 (${back ? back.dial.still : s.dial.still})`);
      }
    }
    await rest(1500);
    await quiet();
    await game.send(`heal; clear; boss ${id} hurt 1`);
    await game.wait(500);
    await shot('fall-1', '쓰러짐: 팔이 여섯 시로 처진다');
    await game.wait(1100);
    await shot('fall-2', '쓰러짐: 핵이 한쪽을 가리키며 떨린다');
    await game.wait(2500);
    s = await game.state();
    check(!has(s.bosses, id), `싸움이 끝난다 (${s.bosses})`);
    await shot('fallen', '쓰러진 뒤의 시계 홀');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 용사 카일 (EB2, 2026-12-22, Docs/Bosses.md 용사 카일)
// The dawn clearing behind his hut: he takes the sword up only at dawn, once four straw dummies are struck down. Every
// blow's picture mid wind-up and as it lands, the echoes named after bosses felled, the black Kyle, and his kneeling.
async function echo(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    note(`\n## 용사 카일 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    const pc = profileName === 'pc';
    const shot = (name, text) => game.shot(`echo-${name}${pc ? '' : `-${profileName}`}`, text);
    const rest = async ms => {
      for (let left = ms; left > 0; left -= 250) {
        await game.send('heal');
        await game.wait(Math.min(250, left));
      }
    };
    const id = 'hero_kyle';
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: 'playtest', newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    await game.until(r => r.playing && r.testground, 45000);
    await game.wait(1200);
    await game.send('test undying on; test hits hide');
    await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; clock 12; bosses wake; heal; clear; goto arena ${id}`);
    await game.wait(2500);
    let s = await game.state();
    check(s.arena === 'Clearing' && s.echo.house, `오두막 뒤 공터에 들어왔다 (${s.arena}, 오두막 ${s.echo.house})`);
    check(s.gimmickStep === 0 && /hero_kyle:[^ ]*:Dormant/.test(s.bosses), `낮에는 칼을 들지 않는다 (걸음 ${s.gimmickStep})`);
    await shot('day', '낮: 오두막 뒤에 앉아 있는 카일');
    await game.send(`boss ${id} echoes; clock 5; heal`);
    const dawn = await game.until(t => t.gimmickStep === 1 && t.gimmickThings === 4, 6000, game.state);
    check(!!dawn, `새벽이 되면 허수아비 넷이 선다 (${dawn ? dawn.gimmickThings : '없음'})`);
    await rest(700);
    await shot('dawn', '새벽: 허수아비 넷');
    for (const n of [1, 2, 3, 4]) {
      await game.send('heal; goto gimmick 1');
      await game.wait(400);
      await game.send('attack on 0 1');
      const down = await game.until(t => t.gimmickThings === 4 - n || !/hero_kyle:[^ ]*:Dormant/.test(t.bosses || ''), 9000, game.state);
      await game.send('attack off');
      check(!!down, `허수아비 ${n}개를 벴다 (${down ? down.gimmickThings : '그대로'})`);
      if (n === 1) await shot('dummy-down', '허수아비 하나가 쓰러진 순간');
    }
    await rest(700);
    await shot('entrance-1', '등장: 고개를 든다');
    await rest(1300);
    await shot('entrance-2', '등장: 칼을 뽑아 든다');
    const woke = await game.until(t => /hero_kyle:[^ ]*:(Approach|Recover|Telegraph|Strike)/.test(t.bosses || ''), 9000, game.state);
    check(!!woke, `싸움을 시작한다 (${woke ? woke.bosses : '없음'})`);
    // [attack, name, telegraph seconds, finisher, phase it belongs to]
    const uses = [
      ['thrust', '곧은 찌르기', 0.7, false, 1], ['cuts', '두 번 베기', 0.7, false, 1], ['noto', '받아 베기', 1.9, false, 1], ['read', '읽고 베기', 0.8, false, 1],
      ['echo_general', '메아리 불화살', 1.3, false, 2], ['echo_samurai', '메아리 거합', 0.9, false, 2], ['echo_knight', '메아리 망치', 1.5, false, 2],
      ['echo_titan', '메아리 균열', 1.6, false, 2], ['echo_void', '메아리 되감기', 1.2, false, 2], ['flash', nameOf(id, 'flash'), 2.0, true, 2],
      ['shade_thrust', '검은 잔상 찌르기', 0.7, false, 3], ['shade_cut', '검은 잔상 베기', 0.7, false, 3], ['last_day', nameOf(id, 'last_day'), 1.2, true, 3],
    ];
    // Blows whose later beat goes where the way they roll would take them (Docs/BossRework.md 4.3).
    const reads = ['thrust', 'cuts', 'read', 'echo_samurai', 'echo_titan', 'echo_void', 'flash', 'shade_thrust', 'shade_cut'];
    // Blows he changes his feet for (BeatFrom.Step): he rolls aside and strikes from there.
    const steps = ['thrust', 'cuts', 'noto', 'flash', 'last_day'];
    // Lit once he has done drawing his sword.
    const lit = await game.until(t => t.echo.habit > 0, 4000, game.state);
    check(!!lit, `칼끝에 버릇 빛이 보인다 (${lit ? lit.echo.habit : 0})`);
    if (pc) {
      // Two rolls across his front, from the same spot each time: the light turns from behind (2) to that side.
      for (let n = 0; n < 2; n++) {
        await game.send(`heal; goto boss ${id}`);
        await game.wait(250);
        const [bx, by] = String((await game.state()).bossAt || '0,1').split(',').map(Number);
        const way = Math.abs(bx) < Math.abs(by) ? 'KeyD' : 'KeyW';
        await game.page.keyboard.down(way);
        await game.wait(60);
        await game.send('roll');
        await game.wait(350);
        await game.page.keyboard.up(way);
        await rest(1500);
      }
      const side = await game.until(t => t.echo.habit === 3 || t.echo.habit === 4, 3000, game.state);
      check(!!side, `옆으로 두 번 구르면 버릇 빛이 옆을 가리킨다 (${side ? side.echo.habit : (await game.state()).echo.habit})`);
      await shot('habit', '칼끝의 버릇 빛');
    }
    let phase = 1, lamp = false;
    const quiet = () => game.until(t => !t.warningSign && !((t.marksShown || 0) > 0) && !/hero_kyle:[^ ]*:(Announce|Roar|Telegraph|Strike)/.test(t.bosses || ''), 14000, game.state);
    for (const [attack, name, telegraph, strong, from] of uses) {
      if (from > phase) {
        phase = from;
        await game.send(`heal; clear; boss ${id} hurt ${phase === 2 ? 0.35 : 0.26}`);
        // Counted as they stand up: his first technique may be the flash, which cuts all four in one breath.
        const up = await game.until(t => t.echo && t.echo.standing > 0, 3000, game.state);
        await game.wait(700);
        await shot(`phase${phase}`, `${phase}페이즈로 넘어가는 순간`);
        await rest(2600);
        s = await game.state();
        check(has(s.bosses, `:p${phase}:`), `${phase}페이즈 (${s.bosses})`);
        check(!!up, `${phase}페이즈: 허수아비가 선다 (${up ? up.echo.standing : 0})`);
      }
      if (!pc && !strong && from === 1) continue;
      const file = attack === 'shade_thrust' ? 'shade' : attack;
      await game.send(`heal; clear; goto boss ${id}`);
      await rest(1000);
      await quiet();
      const before = await game.state();
      // What it unwinds is what has landed: a thrust first.
      if (attack === 'echo_void') {
        await game.send(`heal; boss ${id} use thrust`);
        await rest(2300);
      }
      await game.send(`heal; boss ${id} use ${attack}`);
      await game.wait(Math.max(50, Math.round(telegraph * 600) - 250));
      s = await game.state();
      check(has(s.bosses, `:Telegraph:${attack}`), `${name}: 그 공격의 전조 중 (${s.bosses})`);
      // Struck while he holds the scabbard he answers: the ring at his feet is that warning, beside the marks on the floor.
      if (attack === 'noto') check(s.echo.noto, `${name}: 발밑에 고리가 있다 (${s.echo.noto})`);
      // The marks are drawn a frame after the blow is chosen, which on a slow screen is after that report.
      const marked = (s.marksShown || 0) > 0 ? s : await game.until(t => (t.marksShown || 0) > 0 && has(t.bosses, `:Telegraph:${attack}`), 1500, game.state);
      check(!!marked, `${name}: 전조 동안 바닥 표시가 있다 (${marked ? marked.marksShown : 0})`);
      check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
      // A finisher has a place of its own (Docs/BossUltimate.md).
      if (strong) {
        const risen = await game.until(t => t.scene === attack && t.sceneShown > 0.9, 1500, game.state);
        check(!!risen, `${name}: 제 전장이 다 떠올랐다 (${risen ? risen.sceneShown : '아님'})`);
      }
      // Told a frame after the blow is chosen, as the marks are.
      if (attack.startsWith('echo_')) {
        const told = s.echo.named > before.echo.named ? s : await game.until(t => t.echo.named > before.echo.named, 1500, game.state);
        check(!!told, `${name}: 누구의 기술인지 뜬다 (${told ? told.echo.named : before.echo.named})`);
      }
      await shot(file, `${name} 전조`);
      if (attack === 'noto') {
        // Taken up again and struck at once: the photo above may have outlasted the stance.
        await rest(1500);
        await quiet();
        await game.send(`heal; boss ${id} use noto`);
        const held = await game.until(t => t.echo.noto, 2500, game.state);
        check(!!held, '받아 베기: 다시 칼집을 쥔다');
        await game.send(`heal; boss ${id} strike`);
        await shot('noto-hit', '받아 베기: 때리면 되받아친다');
        const answer = await game.until(t => has(t.bosses, ':noto_answer'), 2500, game.state);
        check(!!answer, `받아 베기: 때리면 되받아 베기가 이어진다 (${answer ? answer.bosses : '없음'})`);
        await rest(700);
        await shot('noto_answer', '되받아 베기: 줄 다섯');
        continue;
      }
      await rest(Math.round(telegraph * 400) + 80);
      // Read before the photo: on a slow screen the photo can outlast the red sky.
      if (attack === 'last_day') {
        const red = await game.until(t => t.echo.dusk > 0.5, 2500, game.state);
        check(!!red, `${name}: 하늘이 붉어진다 (${red ? red.echo.dusk : '그대로'})`);
      }
      await shot(`${file}-hit`, `${name} 터진 순간`);
      if (reads.includes(attack)) {
        const read = await game.until(t => t.echo.habitCuts > before.echo.habitCuts, 4000, game.state);
        check(!!read, `${name}: 버릇대로 구르면 설 자리를 벤다 (${read ? read.echo.habitCuts : before.echo.habitCuts})`);
        if (pc && attack !== 'read') await shot(`${file}-read`, `${name}: 버릇 자리의 벤 자국`);
      }
      if (file === 'shade') {
        const black = await game.until(t => t.echo.shades > before.echo.shades, 2500, game.state);
        check(!!black, `검은 잔상이 뒤따라 찌른다 (${black ? black.echo.shades : before.echo.shades})`);
        await shot('shade-later', '검은 잔상이 뒤따라 찌른다');
      }
      // A dummy his plain cut goes through shows whose blow comes next, once a round.
      if (!lamp && s.echo.lit === 0 && !strong && !attack.startsWith('echo_')) {
        const shown = await game.until(t => t.echo.lit > 0, 1200, game.state);
        if (shown) {
          lamp = true;
          await shot('dummy', '벤 허수아비가 다음 메아리의 색을 띤다');
        }
      }
      if (steps.includes(attack)) {
        let rolled = await game.until(t => t.echo.rolls > before.echo.rolls, 4000, game.state);
        // Already standing where his step would take him he has nothing to roll to: again with you on his other side.
        for (let n = 1; n < 4 && !rolled; n++) {
          await quiet();
          await game.send(`heal; clear; goto boss ${id}`);
          await rest(300);
          const from = (await game.state()).echo.rolls;
          await game.send(`heal; boss ${id} use ${attack}`);
          await game.wait(150);
          await game.send('roll');
          rolled = await game.until(t => t.echo.rolls > from, 5000, game.state);
        }
        check(!!rolled, `${name}: 발을 바꿔 옆에서 벤다 (${rolled ? rolled.echo.rolls : before.echo.rolls})`);
        if (pc) await shot(`${file}-step`, `${name}: 옆으로 구른 자리`);
      }
      if (attack === 'flash') {
        const cut = await game.until(t => t.echo.cut > before.echo.cut, 2500, game.state);
        check(!!cut, `${name}: 허수아비가 두 동강 난다 (${cut ? cut.echo.cut : '그대로'})`);
        await rest(400);
        await shot('flash-later', `${name}: 베인 허수아비가 미끄러진다`);
      }
      if (attack === 'last_day') {
        const all = await game.until(t => t.echo.cuts >= 7, 6000, game.state);
        check(!!all, `${name}: 일곱 칼을 다 벤다 (${all ? all.echo.cuts : '모자람'})`);
        await shot('last_day-later', `${name}: 일곱째 칼, 해가 진다`);
        const back = await game.until(t => t.echo.dusk < 0.05, 6000, game.state);
        check(!!back, `${name}: 새벽이 돌아온다 (${back ? back.echo.dusk : '그대로'})`);
      }
      if (strong) {
        const over = await game.until(t => !t.scene, 12000, game.state);
        check(!!over, `${name}: 끝나면 전장이 걷힌다 (${over ? '걷힘' : '그대로'})`);
        await shot(`${attack}-over`, `${name}: 끝난 뒤`);
      }
    }
    await rest(1500);
    await quiet();
    s = await game.state();
    check(s.echo.lit > 0, `벤 허수아비가 다음 메아리의 색을 띠었다 (${s.echo.lit}번, 헛친 것 ${s.echo.misreads}번)`);
    await game.send(`heal; clear; goto boss ${id}; boss ${id} hurt 1`);
    await game.wait(700);
    await shot('yield-1', '끝: 무릎을 꿇는다');
    await game.wait(2300);
    s = await game.state();
    check(s.echo.yielded === 1 && !has(s.bosses, id), `죽지 않고 무릎을 꿇는다 (${s.echo.yielded}, ${s.bosses})`);
    await shot('yield-2', '끝: 칼집을 내민다');
    await game.wait(5500);
    await shot('after', '떠난 뒤: 오두막에 불이 켜졌다');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 역병 군단장 (EB4, 2026-12-22, 2단계에서 다시 만듦 2026-12-23, Docs/BossRework.md 4.5)
// A dead knight worn by rats: his rotten hall, every blow mid wind-up and as it lands, the ground his blows
// rot and a nest broken to heal it, the heaps he scatters into with the copy among them, broken one by one and all at once,
// the three banners' stains and their bloom, the caps the flood is waited out by, his fall.
async function swarm(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    note(`\n## 역병 군단장 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    const pc = profileName === 'pc';
    const shot = (name, text) => game.shot(`swarm-${name}${pc ? '' : `-${profileName}`}`, text);
    const rest = async ms => {
      for (let left = ms; left > 0; left -= 250) {
        await game.send('heal');
        await game.wait(Math.min(250, left));
      }
    };
    const id = 'plague_marshal';
    const state = t => ((t.bosses || '').split(' ').find(b => b.startsWith(id)) || '');
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: 'playtest', newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    await game.until(r => r.playing && r.testground, 45000);
    await game.wait(1200);
    await game.send('test undying on; test hits hide');
    await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses hold; heal; clear; goto arena ${id}`);
    await game.wait(2500);
    let s = await game.state();
    check(s.arena === 'Rot', `썩은 버섯 방에 들어왔다 (${s.arena}, ${s.arenaForm})`);
    check(/:Dormant/.test(state(s)), `깨기 전에는 빈 갑옷이다 (${state(s)})`);
    await shot('asleep', '썩은 버섯 방: 쥐들이 빈 갑옷을 지고 돈다');
    await game.send(`heal; bosses wake; goto boss ${id}`);
    await game.until(t => state(t) && !/:Dormant/.test(state(t)), 8000, game.state);
    await rest(700);
    await shot('entrance-1', '등장: 쥐들이 갑옷으로 모인다');
    await rest(1300);
    await shot('entrance-2', '등장: 투구를 쓰고 일어선다');
    const woke = await game.until(t => /:(Approach|Recover|Telegraph|Strike)/.test(state(t)), 9000, game.state);
    check(!!woke, `싸움을 시작한다 (${woke ? state(woke) : '없음'})`);
    const quiet = () => game.until(t => !t.warningSign && !((t.marksShown || 0) > 0) && !t.swarm.heaps && !/:(Announce|Roar|Telegraph|Strike|Scatter)/.test(state(t)), 16000, game.state);
    // [attack, name, telegraph seconds, finisher, phase it belongs to]
    const uses = [
      ['spear_thrust', '창 찌르기', 0.9, false, 1], ['rat_charge', '쥐 떼 돌격', 0.9, false, 1], ['call_rats', '쥐 부르기', 1.0, false, 1], ['spore_breath', '포자 숨', 0.9, false, 1],
      ['swarm', '쥐 떼로 흩어지기', 1.0, false, 2], ['plague_banner', '역병의 깃발', 1.6, true, 2],
      ['swarm', '쥐 떼로 흩어지기(가짜)', 1.0, false, 3], ['rat_flood', '역병의 물결', 1.6, true, 3],
    ];
    let phase = 1;
    for (const [attack, name, telegraph, strong, from] of uses) {
      if (from > phase) {
        phase = from;
        await quiet();
        await game.send(`heal; clear; boss ${id} hurt ${phase === 2 ? 0.35 : 0.26}`);
        await game.wait(700);
        await shot(`phase${phase}`, `${phase}페이즈로 넘어가는 순간`);
        await rest(2600);
        s = await game.state();
        check(has(state(s), `:p${phase}:`), `${phase}페이즈 (${state(s)})`);
      }
      if (!pc && from === 1) continue;
      await game.send(`heal; clear; goto boss ${id}`);
      await rest(1000);
      await quiet();
      if (attack === 'rat_flood') {
        // A nest broken leaves a cap to stand by: two raised and broken first (the flood sees to it that four stand).
        await game.send(`heal; clear; goto boss ${id}; boss ${id} use call_rats`);
        const up = await game.until(t => t.swarm.nests > 0, 4000, game.state);
        check(!!up, `역병의 물결 전에 더미를 쌓았다 (${up ? up.swarm.nests : 0})`);
        await rest(2200);
        await game.send(`heal; boss ${id} breaknests`);
        await quiet();
      }
      const before = await game.state();
      await game.send(`heal; clear; goto boss ${id}; boss ${id} use ${attack}`);
      await game.wait(Math.max(50, Math.round(telegraph * 600) - 250));
      s = await game.state();
      check(has(state(s), `:Telegraph:${attack}`), `${name}: 그 공격의 전조 중 (${state(s)})`);
      // The flood is told by its walls and lit caps.
      const marks = (s.marksShown || 0) + (s.wavesShown || 0);
      check(marks > 0, `${name}: 전조 동안 바닥 표시가 있다 (${marks})`);
      check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
      const file = attack === 'swarm' && from === 3 ? 'swarm3' : attack;
      await shot(file, `${name} 전조`);
      if (attack === 'plague_banner') {
        const up = await game.until(t => t.swarm.banner && t.swarm.banners >= 3, 3000, game.state);
        check(!!up, `역병의 깃발: 깃발 셋이 땅에 섰다 (${up ? up.swarm.banners : 0})`);
        check(s.swarm.murk > 0 || (up && up.swarm.murk > 0), `역병의 깃발: 공기가 흐려진다 (${up ? up.swarm.murk : s.swarm.murk})`);
      }
      if (attack === 'rat_flood') {
        const lit = await game.until(t => t.swarm.caps > 0, 1500, game.state);
        check(!!lit, `역병의 물결: 성한 갓이 빛난다 (${lit ? lit.swarm.caps : 0})`);
      }
      await rest(Math.round(telegraph * 400) + 80);
      await shot(`${file}-hit`, `${name} 터진 순간`);
      if (attack === 'spore_breath') {
        // The ground his blows rotted, and a nest broken: five tiles about it are clean again.
        await rest(2600);
        const rotten = await game.until(t => t.swarm.rot > 0 && t.swarm.rotShown > 0 && t.swarm.nests > 0, 3000, game.state);
        check(!!rotten, `공격이 떨어진 바닥이 썩는다 (${rotten ? `${rotten.swarm.rot}칸, 그림 ${rotten.swarm.rotShown}, 더미 ${rotten.swarm.nests}` : '없음'})`);
        await shot('rot', '썩은 바닥과 쥐 더미');
        // Between his blows, or the next one rots the ground again before it is counted. All of them: the first alone can stand far from the rot.
        await quiet();
        const was = await game.state();
        await game.send(`heal; boss ${id} breaknests`);
        const healed = await game.until(t => t.swarm.nestsBroken > was.swarm.nestsBroken && t.swarm.rot < was.swarm.rot, 2500, game.state);
        check(!!healed, `더미를 부수면 둘레 바닥이 낫는다 (${was.swarm.rot} → ${healed ? healed.swarm.rot : '그대로'})`);
        await shot('nest-broken', '더미가 부서지고 갓이 돋은 순간');
      }
      if (attack === 'swarm') {
        const many = 3;
        const heaps = await game.until(t => t.swarm.heaps >= many && t.swarm.drawn >= many, 2500, game.state);
        check(!!heaps, `쥐 떼 ${many}으로 흩어진다 (${heaps ? `${heaps.swarm.heaps}, 그림 ${heaps.swarm.drawn}` : '없음'})`);
        if (from === 3) check(!!heaps && heaps.swarm.copy, `투구를 쓴 가짜가 섞여 있다 (${heaps ? heaps.swarm.copy : '없음'})`);
        const bite = await game.until(t => (t.marksShown || 0) > 0, 3000, game.state);
        check(!!bite, `${name}: 쥐 떼가 물기 전에 바닥 표시가 있다 (${bite ? bite.marksShown : 0})`);
        // The heaps are out for seven seconds and a phone's picture can take most of them: there the breaking comes first.
        if (pc) {
          await game.send('heal');
          await shot(`${file}-heaps`, '쥐 떼들이 돌아가며 문다');
        }
        if (from === 2) {
          await game.send(`heal; boss ${id} breakrats 1`);
          const broke = await game.until(t => t.swarm.broken > before.swarm.broken, 1500, game.state);
          check(!!broke, `쥐 떼 하나를 부쉈다 (${broke ? broke.swarm.broken : before.swarm.broken})`);
          await game.send('heal');
          await shot('swarm-broken', '쥐 떼 하나가 부서진 순간');
          const met = await game.until(t => t.swarm.gathered > before.swarm.gathered, 12000, game.state);
          check(!!met, `남은 쥐가 모여 다시 일어선다 (${met ? met.swarm.gathered : '그대로'})`);
          await game.wait(150);
          await shot('swarm-gathered', '모여서 다시 일어선 순간');
        } else {
          await game.send(`heal; boss ${id} breakrats`);
          const stun = await game.until(t => /:Stun/.test(state(t)), 2000, game.state);
          check(!!stun, `모두 부수면 비틀거린다 (${stun ? state(stun) : '없음'})`);
          await game.wait(500);
          await shot('swarm-stun', '모두 부쉈을 때: 비틀거림');
        }
      }
      if (attack === 'plague_banner') {
        await shot('plague_banner-later', '역병의 깃발: 번지는 얼룩과 쥐 떼');
        const gone = await game.until(t => !t.swarm.banner, 9000, game.state);
        check(!!gone, `역병의 깃발: 만개가 끝나면 깃발이 사라진다 (${gone ? gone.swarm.banner : true})`);
        // Planted again, and one broken as soon as all three stand: the ground it stood on is what the bloom leaves clean.
        await quiet();
        await game.send(`heal; clear; goto boss ${id}; boss ${id} use ${attack}`);
        const three = await game.until(t => t.swarm.banners >= 3, 3000, game.state);
        await game.send(`heal; boss ${id} breakbanner`);
        const fewer = await game.until(t => t.swarm.banners < 3, 1500, game.state);
        check(!!three && !!fewer && fewer.swarm.banners === 2, `역병의 깃발: 깃발 하나만 부서졌다 (${three ? three.swarm.banners : 0} → ${fewer ? fewer.swarm.banners : 3})`);
        await rest(1200);
        await shot('plague_banner-broken', '역병의 깃발: 하나를 부순 뒤, 깨끗해진 바닥');
      }
      if (attack === 'rat_flood') {
        await rest(800);
        await shot('rat_flood-later', '역병의 물결: 물결이 방을 가로지른다');
        // Three rounds of it, 12.8 seconds in all.
        const dry = await game.until(t => !t.swarm.waves && !t.swarm.caps, 16000, game.state);
        check(!!dry, `역병의 물결: 물결이 지나가고 갓이 꺼진다 (${dry ? dry.swarm.caps : '그대로'})`);
        const clear = await game.until(t => t.swarm.murk < 0.05, 6000, game.state);
        check(!!clear, `역병의 물결: 공기가 맑아진다 (${clear ? clear.swarm.murk : '그대로'})`);
      }
    }
    await rest(1500);
    await quiet();
    await game.send(`heal; clear; goto boss ${id}; boss ${id} hurt 1`);
    await game.wait(600);
    await shot('fall-1', '쓰러짐: 갑옷이 무너지고 쥐가 흩어진다');
    await game.wait(1900);
    s = await game.state();
    check(s.swarm.fallen === 1 && !has(s.bosses, id), `쓰러졌다 (${s.swarm.fallen}, ${s.bosses})`);
    await shot('fall-2', '쓰러짐: 투구만 남는다');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 공허의 포식자 (EB6, 2026-12-22, Docs/Bosses.md 큰 몸·삼키기·섬)
// A whale over the void: five lamps on five isles wake it, its body's four parts, the ground it has eaten and the lights in
// its belly that give it back (three of them fell it), every attack mid wind-up, as it lands and by its own pictures, being swallowed and beating the way out, an isle that shakes and falls, its fall; then called again awakened.
async function devourer(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    note(`\n## 공허의 포식자 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    const pc = profileName === 'pc';
    const shot = (name, text) => game.shot(`devourer-${name}${pc ? '' : `-${profileName}`}`, text);
    const rest = async ms => {
      for (let left = ms; left > 0; left -= 250) {
        await game.send('heal');
        await game.wait(Math.min(250, left));
      }
    };
    const id = 'void_devourer';
    const state = t => ((t.bosses || '').split(' ').find(b => b.startsWith(id)) || '');
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: 'playtest', newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    await game.until(r => r.playing && r.testground, 45000);
    await game.wait(1200);
    await game.send('test undying on; test hits hide');
    await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
    await game.wait(2500);
    let s = await game.state();
    check(s.arenaForm === 'Isles' && s.whale.sea, `섬이 뜬 공허에 들어왔다 (${s.arenaForm}, 공허 ${s.whale.sea})`);
    check(s.gimmickThings === 5, `섬마다 등불, 모두 다섯 (${s.gimmickThings})`);
    await shot('asleep', '섬 아래 공허에 잠겨 있는 포식자');
    for (const n of [1, 2, 3, 4, 5]) {
      await game.send(`heal; goto gimmick ${n}`);
      await game.wait(800);
      if (n === 1) await shot('lamp', '섬의 등불과 [켜기] 단추');
      const pressed = await game.press(/^켜기/);
      const lit = n === 5 ? await game.until(t => state(t) && !/:Dormant/.test(state(t)), 5000, game.state) : await game.until(t => t.gimmickLit === n, 4000, game.state);
      check(pressed && !!lit, `등불 ${n}을 켰다 (${lit ? n === 5 ? state(lit) : lit.gimmickLit : '안 켜짐'})`);
    }
    let eaten = null;
    const bitten = t => { if (!eaten && t.whale.holesShown >= 2 && t.whale.lights >= 2) eaten = t; return !!eaten; };
    for (const [n, text] of [[1, '섬 아래로 그림자가 지나간다'], [2, '공허를 뚫고 솟는다'], [3, '떨어지며 운다'], [4, '이름과 함께 자세를 잡는다']]) {
      await shot(`entrance-${n}`, `등장: ${text}`);
      // Slowed from its rise on: on a phone's slow screen its first swallow was over before the holes were read.
      if (n === 2) await game.send('timescale 0.3');
      if (n < 3) await rest(900);
      else for (let i = 0; i < 3; i++) {
        await rest(300);
        bitten(await game.state());
      }
    }
    const woke = await game.until(t => (bitten(t), /:(Approach|Recover|Telegraph|Strike)/.test(state(t))), 30000, game.state);
    check(!!woke, `싸움을 시작한다 (${woke ? state(woke) : '없음'})`);
    // Two bites out of the middle isle and their two lights are there from the first breath: read before its first attack
    // lands (slowed), for the isle's pieces a swallow drops fill the holes they land on.
    await game.send('heal; clear; goto isle 0; timescale 0.3');
    if (!eaten) await game.until(bitten, 4000, game.state);
    check(!!eaten, `삼킨 땅이 구멍으로 보이고 배에 빛이 뜬다 (${eaten ? `${eaten.whale.holes}칸, 구멍 ${eaten.whale.holesShown}, 빛 ${eaten.whale.lights}` : '없음'})`);
    await shot('holes', '삼킨 땅의 구멍 둘과 배 속의 빛');
    // Its lights are out of reach while it is away under the void (its passage): asked again until it is up.
    let before = null;
    let healed = null;
    for (let i = 0; i < 12 && !healed; i++) {
      before = await game.state();
      await game.send(`heal; boss ${id} breaklights 1`);
      healed = await game.until(t => t.whale.filled > before.whale.filled && t.whale.holes < before.whale.holes, 1500, game.state);
    }
    check(!!healed, `배의 빛 하나를 끄면 구멍 하나가 메워진다 (${before.whale.holes} → ${healed ? healed.whale.holes : '그대로'}칸)`);
    await shot('healed', '배의 빛을 꺼서 메운 구멍');
    await game.send('timescale 1');
    await game.send('heal; clear; goto isle 0');
    await rest(900);
    s = await game.state();
    check(s.whale.parts === '1111' && s.whale.drawn > 0, `부위 넷이 붙어 있고 몸이 그려진다 (${s.whale.parts}, ${s.whale.drawn})`);
    check(s.whale.isles === 5, `섬 다섯이 떠 있다 (${s.whale.isles})`);
    await shot('fight', '가운데 섬 위의 포식자: 큰 몸과 부위 넷');
    const quiet = () => game.until(t => !t.warningSign && !((t.marksShown || 0) > 0) && !t.whale.held && !/:(Announce|Roar|Telegraph|Strike)/.test(state(t)), 14000, game.state);
    // From an outer isle its far side is out of a screen's reach: the one fighting it is sent it all the same.
    await quiet();
    await game.send('heal; clear; goto isle 1');
    await rest(900);
    await quiet();
    await game.send(`heal; timescale 0.3; boss ${id} far`);
    await game.wait(700);
    s = await game.state();
    check(s.whale.motion !== '' && (s.ui.bossBar || [0, 0, 0])[2] > 0, `바깥 섬에서 멀리 반대편에 있어도 몸과 체력 막대가 남는다 (${s.whale.motion || '사라짐'}, 막대 ${s.ui.bossBar})`);
    await shot('far', '바깥 섬에 서 있고 포식자는 공허 반대편에: 체력 막대가 남아 있다');
    await game.send('timescale 1');
    // [attack, name, telegraph seconds, finisher, phase it belongs to, where to stand, the pictures of its own]
    const uses = [
      ['star_passage', '별을 지나', 0.75, false, 1, 'isle 0', 'aurora fin'], ['star_scatter', '별 흩뿌리기', 0.9, false, 1, 'isle 0', 'spout comet'],
      ['tail_lash', '꼬리 치기', 0.8, false, 1, 'isle 0', 'tail trail'], ['swallow', '들이마시고 삼키기', 1.0, false, 1, 'whale', 'stream fang'],
      ['star_ring', '별자리', 0.9, false, 2, 'isle 0', 'sky thread'], ['isle_crash', '섬 덮치기', 1.8, false, 2, 'isle 1', 'isle rubble'], ['star_breath', '별의 숨', 1.3, true, 2, 'isle 0', 'fan waning nova'],
      ['world_swallow', '세계를 삼키는 자', 1.8, true, 3, 'isle 1', 'jaw gullet'],
    ];
    const slow = 0.3;
    let phase = 1;
    for (const [attack, name, telegraph, strong, from, at, works] of uses) {
      if (from > phase) {
        phase = from;
        await quiet();
        await game.send(`heal; clear; goto isle 0; boss ${id} hurt ${phase === 2 ? 0.32 : 0.26}`);
        await game.wait(700);
        await shot(`phase${phase}`, `${phase}페이즈: 운다`);
        if (phase === 3) {
          const shaking = await game.until(t => /:p3:/.test(state(t)) && !/:Roar/.test(state(t)), 6000, game.state);
          await rest(900);
          await shot('isle-shakes', '왼쪽 섬이 흔들리며 부서지기 직전');
          const fell = await game.until(t => t.whale.fallen > 0, 6000, game.state);
          check(!!shaking && !!fell && fell.whale.isles === 4, `섬 하나가 무너져 넷이 남는다 (${fell ? fell.whale.isles : '안 무너짐'})`);
          await shot('isle-falls', '섬이 공허로 떨어지는 순간');
        } else await rest(2600);
        s = await game.state();
        check(has(s.bosses, `:p${phase}:`), `${phase}페이즈 (${s.bosses})`);
      }
      if (!pc && !strong && attack !== 'swallow' && attack !== 'star_passage') continue;
      await quiet();
      await game.send(`heal; clear; goto ${at}`);
      await rest(900);
      await quiet();
      // Slowed for the two pictures: the web build under a software GPU is seconds behind, and the next blow came into them.
      await game.send(`heal; goto ${at}; timescale ${slow}; boss ${id} use ${attack}`);
      // The third phase winds up faster than the sheet says, so its pictures are taken sooner.
      await game.wait(Math.max(50, Math.round(telegraph * (from === 3 ? 350 : 600) / slow) - 250));
      s = await game.state();
      check(has(s.bosses, `:Telegraph:${attack}`), `${name}: 그 공격의 전조 중 (${s.bosses})`);
      check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 있다 (${s.marksShown})`);
      check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
      await shot(attack, `${name} 전조 (${s.whale.motion})`);
      // The blow itself, by the boss's own state: how long a picture took does not matter then.
      await game.until(t => !has(t.bosses, `:Telegraph:${attack}`), Math.round(telegraph * 400 / slow) + 6000, game.state);
      await game.send('heal');
      await game.wait(120);
      await shot(`${attack}-hit`, `${name} 터진 순간`);
      if (attack === 'star_breath') {
        await rest(1200);
        await shot('star_breath-later', '별의 숨이 은하를 돌며 뿜는 중: 막 훑고 간 꼬리 쪽만 비어 있다');
      }
      await game.send('timescale 1');
      if (attack === 'star_breath') {
        // The middle is shown to be going only at the very end: 9 to 11 seconds of the game's in.
        await game.send('heal');
        await game.until(t => /(^| )nova:/.test(t.whale.works), 20000, game.state);
        await shot('star_breath-end', '별의 숨의 끝: 한가운데가 터지고, 별이 검은 입으로 빨려 든다');
      }
      if (attack === 'swallow') {
        // The jaws close 0.7 seconds of the game's after the first blow.
        let inside = await game.until(t => t.whale.held && t.whale.belly, 6000, game.state);
        if (!inside) {
          // Under the middle of it one may be beside the jaws, which close over a fan: it is asked once more.
          await quiet();
          await game.send('heal; goto whale');
          await rest(500);
          await game.send(`heal; goto whale; boss ${id} use swallow`);
          inside = await game.until(t => t.whale.held && t.whale.belly, 9000, game.state);
        }
        check(!!inside && inside.whale.throat === 1, `삼키기: 뱃속 화면이 덮이고 목 비늘이 드러난다 (${inside ? inside.whale.throat : '안 삼켜짐'})`);
        // Beating from the start: three seconds of the game's are five or six here, and a late one is spat out by the clock.
        await game.send('attack on');
        await game.wait(500);
        await shot('belly', '삼켜진 화면: 뱃속과 "공격을 눌러 빠져나가기" 안내');
        // Both at once: standing still before it, the player may be swallowed again while a picture is taken.
        const out = await game.until(t => !t.whale.held && !t.whale.belly, 12000, game.state);
        await game.send('attack off');
        check(!!out, `삼키기: 공격을 두드리면 뱉어 내고 뱃속 화면이 걷힌다 (${out ? '나왔다' : '못 나옴'})`);
        await shot('spat', '뱉어진 순간');
      }
      await rest(1200);
      s = await game.state();
      const drawn = works.split(' ').filter(w => new RegExp(`(^| )${w}:`).test(s.whale.works));
      check(drawn.length === works.split(' ').length, `${name}: 고유 그림 ${works} (${s.whale.works})`);
    }
    await rest(1500);
    await quiet();
    // The third light: it brings up all it has eaten and lies open. One was put out before; a bite opens a hole for the
    // next. Its light is put out as it shows, for the isle's pieces falling after the bite may fill that hole again.
    await game.send(`heal; goto whale; timescale ${slow}`);
    for (let i = 0; i < 6; i++) {
      await game.send(`boss ${id} breaklights`);
      if (await game.until(t => t.whale.spewed > 0, 800, game.state)) break;
      await game.send(`heal; clear; goto whale; boss ${id} use swallow`);
      await game.until(t => t.whale.lights > 0, 12000, game.state);
    }
    s = await game.state();
    check(s.whale.spewed > 0 && /:Stun/.test(state(s)), `빛 셋을 끄면 삼킨 것을 다 토하고 드러눕는다 (${s.whale.spewed}, ${state(s)})`);
    await shot('spewed', '빛 셋을 껐다: 다 토하고 드러누운 몸, "지금 공격하세요"');
    await game.send('timescale 1');
    await rest(1500);
    // Beside it, and slowed: its fall is 3.6 seconds of the game's own time.
    await game.send(`heal; clear; goto whale`);
    await rest(900);
    await game.send(`goto whale; timescale ${slow}; boss ${id} hurt 1`);
    for (const [n, wait, text] of [[1, 2200, '몸부림치며 솟는다'], [2, 3000, '별빛으로 흩어진다'], [3, 3000, '공허로 가라앉는다']]) {
      await game.wait(wait);
      await shot(`fall-${n}`, `쓰러짐: ${text}`);
    }
    await game.send('timescale 1');
    await game.wait(2000);
    s = await game.state();
    check(!has(s.bosses, id), `싸움이 끝난다 (${s.bosses})`);
    // Called again, awakened: the step picked beside [부르기], then the red of it and what each three steps bring.
    await game.send(`heal; clear; give call_stardust 1; goto callspot ${id}`);
    await game.wait(1500);
    const place = await game.state();
    check(place.callNear === true && place.whale.isles !== 4, `쓰러뜨린 뒤 빈자리에 [부르기] (${place.callNear}, ${place.callSpots})`);
    await shot('call', '부르기: "각성 없음"과 − + 단추');
    check(await game.press('단계 올리기'), '[+]로 각성 단계를 올린다');
    await game.wait(300);
    check((await game.find(/^각성 1/)).length > 0, '부르기 단추에 "각성 1"');
    await shot('call-one', '부르기: 각성 1을 고른 모습');
    check(await game.press(/^각성 1/), '[각성 1 · 부르기]를 눌렀다');
    const again = await game.until(t => state(t) && !/:Dormant/.test(state(t)), 8000, game.state);
    check(!!again && again.whale.awakening === 1, `각성 1로 온다 (${again ? again.whale.awakening : '안 옴'})`);
    await rest(1200);
    await shot('awakened-enter', '각성 1의 등장: 이름 옆의 "각성 1"');
    await game.until(t => /:(Approach|Recover|Telegraph|Strike)/.test(state(t)), 9000, game.state);
    if (pc) {
      await game.send(`heal; clear; boss ${id} awaken 10; boss ${id} hurt 0.32; goto isle 0`);
      await rest(3300);
      s = await game.state();
      check(s.whale.awakening === 10, `각성 10 (${s.whale.awakening})`);
      await quiet();
      await game.send(`heal; goto whale; boss ${id} use swallow`);
      await game.wait(800);
      await shot('awakened-swallow', '각성 10: 붉게 물든 몸, 둘로 갈라진 턱');
      await rest(900);
      await game.send('attack on');
      await game.until(t => !t.whale.held, 7000, game.state);
      await game.send('attack off');
    }
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 붉은 별의 용 (EB8, 2026-12-26, Docs/RedDragon.md)
// A dragon in the crater of a fallen star: walked in on and woken, its ten parts standing on its body and breaking off it,
// every attack mid wind-up and as it lands, the two finishers, a part struck while it glows, its fall; then called again awakened.
async function dragon(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    if (profile && profileName !== profile) continue;
    note(`\n## 붉은 별의 용 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    const pc = profileName === 'pc';
    const shot = (name, text) => game.shot(`dragon-${name}${pc ? '' : `-${profileName}`}`, text);
    const rest = async ms => {
      for (let left = ms; left > 0; left -= 250) {
        await game.send('heal');
        await game.wait(Math.min(250, left));
      }
    };
    const id = 'red_dragon';
    const state = t => ((t.bosses || '').split(' ').find(b => b.startsWith(id)) || '');
    const quiet = () => game.until(t => !t.warningSign && !((t.marksShown || 0) > 0) && !/:(Announce|Roar|Telegraph|Strike)/.test(state(t)), 20000, game.state);
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: 'playtest', newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    await game.until(r => r.playing && r.testground, 45000);
    await game.wait(1200);
    await game.send('test undying on; test hits hide');
    await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
    for (const [n, text] of [[1, '구덩이 가운데 웅크린 몸이 눈을 뜬다'], [2, '네발로 일어선다'], [3, '포효한다'], [4, '이름과 함께 자세를 잡는다']]) {
      await rest(1000);
      await shot(`entrance-${n}`, `등장: ${text}`);
    }
    const woke = await game.until(t => /:(Approach|Recover|Telegraph|Strike)/.test(state(t)), 20000, game.state);
    check(!!woke, `싸움을 시작한다 (${woke ? state(woke) : '없음'})`);
    let s = await game.state();
    check(s.arena === 'Crater', `별이 떨어진 구덩이에 들어왔다 (${s.arena}, ${s.arenaForm})`);
    check(s.dragon.drawn > 0 && s.dragon.parts === '1111111111', `몸이 그려지고 부위 열이 붙어 있다 (${s.dragon.drawn}, ${s.dragon.parts})`);
    check(s.ui.bossBar[2] > 0 && !overlaps(s.ui.infoLines, s.ui.bossBar), `시각·장소 글이 보스 막대와 겹치지 않는다 (${s.ui.infoLines} / ${s.ui.bossBar})`);
    await quiet();
    await game.send(`heal; clear; goto boss ${id}`);
    await rest(700);
    await shot('fight', '네발로 선 붉은 용 곁: 몸의 크기와 부위 막대');
    // [attack, name, telegraph seconds, finisher, the phase it belongs to]
    const uses = [
      ['dragon_claw', '발톱 내려찍기', 0.9, false, 1], ['dragon_tail', '꼬리 쓸기', 1.0, false, 1], ['dragon_breath', '붉은 숨결', 1.0, false, 1], ['star_draw', '별빛 들이쉬기', 1.0, false, 1],
      ['dragon_dive', '덮쳐 내리기', 1.35, false, 2], ['dragon_meteor', '운석 떨구기', 0.95, false, 2], ['star_chain', '별빛 사슬', 1.0, false, 2], ['star_rain', '붉은 유성우', 1.6, true, 2],
      ['dragon_heart', '가슴 열기', 1.0, false, 3], ['red_nova', '붉은 초신성', 1.6, true, 3],
    ];
    const slow = 0.3;
    let phase = 1;
    for (const [attack, name, telegraph, strong, from] of uses) {
      if (from > phase) {
        await quiet();
        // Three parts broken take it to its second phase, six to its last: never both feet, both wings, or its head.
        for (const part of from === 2 ? [1, 3, 5] : [6, 7, 8]) await game.send(`timescale 1; heal; clear; boss ${id} breakpart ${part}`);
        await rest(1200);
        await shot(`phase-${from}`, `${from}페이즈로 넘어간다`);
        await rest(3000);
        phase = from;
      }
      await quiet();
      await game.send(`heal; clear; goto boss ${id}; timescale ${slow}; boss ${id} use ${attack}`);
      await game.until(t => has(t.bosses, `:Telegraph:${attack}`), 9000, game.state);
      await game.wait(Math.max(50, Math.round(telegraph * 450 / slow) - 250));
      s = await game.state();
      const marked = (s.marksShown || 0) > 0 ? s : await game.until(t => (t.marksShown || 0) > 0 && has(t.bosses, attack), 2500, game.state);
      check(!!marked, `${name}: 전조 동안 바닥 표시가 있다 (${marked ? marked.marksShown : 0})`);
      check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
      await shot(`${attack}-tell`, `${name}: 전조`);
      await game.until(t => has(t.bosses, `:Strike:${attack}`), Math.round(telegraph * 1000 / slow) + 3000, game.state);
      for (let i = 1; i <= (strong ? 4 : 2); i++) {
        await rest(strong ? 3000 : 1300);
        await shot(`${attack}-hit-${i}`, `${name}: 내지르는 동안 ${i}`);
      }
      await game.send('timescale 1');
      await rest(1200);
    }
    // Six parts broken by now: gone from its body and from the bars over it.
    await quiet();
    s = await game.state();
    check(s.dragon.parts === '1010100001', `왼발·왼 날개·등 가시 셋·꼬리가 부서졌다 (${s.dragon.parts}, ${s.dragon.breaks}번)`);
    await game.send(`heal; clear; goto boss ${id}`);
    await rest(500);
    await shot('broken', '부위 여섯이 부서진 몸');
    await quiet();
    await game.send(`heal; clear; goto boss ${id}; timescale ${slow}; boss ${id} hurt 1`);
    for (const [n, text] of [[1, '몸부림친다'], [2, '네 다리가 꺾인다'], [3, '붉은빛이 꺼진다']]) {
      await game.wait(2600);
      await shot(`fall-${n}`, `쓰러짐: ${text}`);
    }
    await game.send('timescale 1');
    await game.wait(2500);
    s = await game.state();
    check(!has(s.bosses, id), `싸움이 끝난다 (${s.bosses})`);
    // Called again, awakened: the step picked beside [부르기].
    await game.send(`heal; clear; give call_stardust 1; goto callspot ${id}`);
    await game.wait(1500);
    const place = await game.state();
    check(place.callNear === true, `쓰러뜨린 뒤 빈자리에 [부르기] (${place.callNear}, ${place.callSpots})`);
    check(await game.press('단계 올리기'), '[+]로 각성 단계를 올린다');
    await game.wait(300);
    await shot('call-one', '부르기: 각성 1을 고른 모습');
    check(await game.press(/^각성 1/), '[각성 1 · 부르기]를 눌렀다');
    const again = await game.until(t => state(t) && !/:Dormant/.test(state(t)), 8000, game.state);
    check(!!again && again.dragon.awakening === 1, `각성 1로 온다 (${again ? again.dragon.awakening : '안 옴'})`);
    await rest(1500);
    await shot('awakened-enter', '각성 1의 등장: 이름 옆의 "각성 1"');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 보스 모션 (2026-12-27, Docs/BossMotion.md)
// How the nineteen bosses' bodies move: walked in on and woken, coming on, winding a plain blow up, coming back from it, and
// falling. The state tells the picture each boss is in (bossMotion), so the check counts how many it goes through: a body
// that jumps from one pose to the next goes through two or three. PC all of them, the phones three. MOTIONS=boss,boss
// narrows the list (several runs side by side).
async function bossmotion(browser) {
  let all = ['cave_warden', 'antlion', 'crystal_queen', 'lava_titan', 'void_lord', 'silk_mother', 'tide_serpent', 'black_knight', 'vein_eater', 'crown_wraith', 'mad_general',
    'shrine_samurai', 'gate_twins', 'royal_colossus', 'hero_kyle', 'plague_marshal', 'old_demon_king', 'void_devourer', 'fallen_apostle'];
  if (process.env.MOTIONS) all = all.filter(id => process.env.MOTIONS.split(',').includes(id));
  // The bosses whose fall is drawn apart from the body.
  const falls = ['black_knight', 'shrine_samurai', 'mad_general', 'antlion', 'void_lord', 'tide_serpent', 'vein_eater', 'lava_titan', 'silk_mother'];
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    if (profile && profileName !== profile) continue;
    const pc = profileName === 'pc';
    const bosses = pc ? all : all.filter(id => ['shrine_samurai', 'black_knight', 'tide_serpent'].includes(id));
    if (!bosses.length) continue;
    note(`\n## 보스 모션 (${profileName})\n`);
    for (const id of bosses) {
      const game = await open(browser, run, Profiles[profileName], url);
      const shot = (name, text) => game.shot(`bossmotion-${id}-${name}${pc ? '' : `-${profileName}`}`, `${id}: ${text}`);
      // The star whale's one picture is painted over in place, so its paintings are counted.
      const body = t => (t.bossMotion || '').split(' ').filter(b => b.startsWith(id)).map(b => id === 'void_devourer' ? `${b}:${(t.whale || {}).drawn}` : b);
      const state = t => ((t.bosses || '').split(' ').find(b => b.startsWith(id)) || '');
      // The pictures seen while it is in one of these states, for so long at the most.
      const seen = async (states, ms, stop) => {
        const pictures = new Set();
        for (const end = Date.now() + ms; Date.now() < end;) {
          const t = await game.state();
          for (const b of body(t)) if (states.test(`:${b.split(':')[1]}`)) pictures.add(b);
          if (stop && stop(t)) break;
          await game.wait(30);
        }
        return pictures.size;
      };
      for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
      await game.toWorldList({ name: 'playtest', newCharacter: true });
      await game.press('시험장');
      await game.press('시험장 들어가기');
      await game.until(r => r.playing && r.testground, 45000);
      await game.wait(1000);
      await game.send('test undying on; test hits hide');
      await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
      // Most of them sleep till their gimmick is solved, whoever walks in: woken by name.
      if (!/:(Enter|Approach|Recover|Telegraph|Strike)/.test(state(await game.state()))) await game.send(`boss ${id} enter`);
      const woke = await game.until(t => /:(Enter|Approach|Recover|Telegraph|Strike)/.test(state(t)), 20000, game.state);
      check(!!woke, `${id}: 깨어난다 (${woke ? state(woke) : '없음'})`);
      if (!woke) {
        await game.context.close();
        continue;
      }
      await game.wait(700);
      await shot('enter', '등장');
      await game.until(t => /:(Approach|Recover|Telegraph|Strike)/.test(state(t)), 20000, game.state);
      // Coming on: the player back at the arena's door, between two of its blows.
      let walked = 0;
      for (let i = 0; i < 6 && walked < 4; i++) {
        await game.send(`heal 100000; clear; goto arena ${id} edge`);
        await game.until(t => /:Approach/.test(state(t)), 9000, game.state);
        walked = Math.max(walked, await seen(/:(Approach|Recover)/, 1500, t => /:(Telegraph|Strike)/.test(state(t))));
      }
      await shot('walk', '다가오거나 기다린다');
      check(walked >= 4, `${id}: 다가오는(기다리는) 동안 그림이 이어진다 (${walked}장)`);
      // A plain blow at a fifth of the speed, from its wind-up to the end of its recovery.
      // Not the whale's crossing: it is sunk in the floor all through it.
      const plain = id === 'void_devourer' ? 'tail_lash' : ((await game.state()).bossPlain || '').split(',')[0];
      await game.until(t => /:(Approach|Recover)/.test(state(t)) && !t.finisherStage, 20000, game.state);
      await game.send(`heal 100000; clear; goto boss ${id}; timescale 0.2; boss ${id} use ${plain}`);
      await game.until(t => state(t).includes(`:Telegraph:${plain}`), 6000, game.state);
      const wound = seen(/:Telegraph/, 9000, t => !/:Telegraph/.test(state(t)));
      await game.wait(1200);
      await shot('tell', `${plain}의 예비 동작`);
      const tell = await wound;
      await shot('strike', `${plain}을 내지른다`);
      const back = await seen(/:(Strike|Recover)/, 6000, t => /:(Approach|Telegraph)/.test(state(t)));
      await shot('recover', '마무리에서 돌아온다');
      check(tell >= 4, `${id} ${plain}: 예비 동작의 그림이 이어진다 (${tell}장)`);
      check(back >= 3, `${id} ${plain}: 내지르고 돌아오는 그림이 이어진다 (${back}장)`);
      // Its fall, slowed.
      await game.send('timescale 1');
      await game.until(t => /:(Approach|Recover)/.test(state(t)) && !t.finisherStage, 20000, game.state);
      await game.send(`heal 100000; clear; goto boss ${id}; timescale 0.4; boss ${id} hurt 1`);
      let fell = 0;
      for (const n of [1, 2, 3]) {
        for (let i = 0; i < 6; i++) {
          fell = Math.max(fell, (await game.state()).bossFalls || 0);
          await game.wait(120);
        }
        await shot(`fall-${n}`, `쓰러짐 ${n}`);
      }
      if (falls.includes(id)) check(fell > 0, `${id}: 제 방식으로 쓰러진다 (${fell})`);
      await game.send('timescale 1');
      await game.context.close();
    }
  }
}

// ---------------------------------------------------------------- 검은 히드라 (EB9, 2026-12-26)
// Three heads over a black lake: walked in on and woken, a head cut off and grown back, every attack mid wind-up and as it
// lands, the two finishers, its fall and the lake left clear; then called again awakened.
async function hydra(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    if (profile && profileName !== profile) continue;
    note(`\n## 검은 히드라 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    const pc = profileName === 'pc';
    const shot = (name, text) => game.shot(`hydra-${name}${pc ? '' : `-${profileName}`}`, text);
    const rest = async ms => {
      for (let left = ms; left > 0; left -= 250) {
        await game.send('heal');
        await game.wait(Math.min(250, left));
      }
    };
    const id = 'black_hydra';
    const state = t => ((t.bosses || '').split(' ').find(b => b.startsWith(id)) || '');
    const quiet = () => game.until(t => !t.warningSign && !((t.marksShown || 0) > 0) && !/:(Announce|Roar|Telegraph|Strike|Stun)/.test(state(t)), 20000, game.state);
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: 'playtest', newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    await game.until(r => r.playing && r.testground, 45000);
    await game.wait(1200);
    await game.send('test undying on; test hits hide');
    await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
    for (const [n, text] of [[1, '검은 물이 부푼다'], [2, '머리가 하나씩 솟는다'], [3, '세 머리가 함께 운다'], [4, '이름과 함께 자세를 잡는다']]) {
      await rest(1000);
      await shot(`entrance-${n}`, `등장: ${text}`);
    }
    const woke = await game.until(t => /:(Approach|Recover|Telegraph|Strike)/.test(state(t)), 20000, game.state);
    check(!!woke, `싸움을 시작한다 (${woke ? state(woke) : '없음'})`);
    let s = await game.state();
    check(s.arena === 'Lakebed', `검은 호수의 바닥에 들어왔다 (${s.arena}, ${s.arenaForm})`);
    check(s.hydra.drawn > 0 && s.hydra.heads === '111', `몸이 그려지고 머리 셋이 붙어 있다 (${s.hydra.drawn}, ${s.hydra.heads})`);
    check(s.ui.bossBar[2] > 0 && !overlaps(s.ui.infoLines, s.ui.bossBar), `시각·장소 글이 보스 막대와 겹치지 않는다 (${s.ui.infoLines} / ${s.ui.bossBar})`);
    check(s.hydra.bars === 3 && s.hydra.window === 0, `머리 막대가 셋이고 남은 시간은 아직 없다 (${s.hydra.bars}, ${s.hydra.window})`);
    await quiet();
    await game.send(`heal; clear; goto boss ${id}`);
    await rest(700);
    await shot('fight', '세 머리의 히드라 곁: 몸의 크기와 머리 막대');
    // [attack, name, telegraph seconds, finisher, the phase it belongs to]
    const uses = [
      ['hydra_bite', '세 머리의 물기', 0.85, false, 1], ['hydra_jets', '엇갈린 물줄기', 1.0, false, 1], ['black_rain', '검은 비', 1.0, false, 1], ['hydra_sweep', '목 휩쓸기', 1.0, false, 1],
      ['hydra_dive', '세 구멍', 1.35, false, 2], ['hydra_rope', '꼬인 목', 1.1, false, 2], ['black_pillar', '검은 물기둥', 1.6, true, 2],
      ['hydra_quarrel', '먹이 다툼', 0.8, false, 3], ['mother_tide', '어미의 해일', 1.6, true, 3],
    ];
    const slow = 0.3;
    let phase = 1;
    for (const [attack, name, telegraph, strong, from] of uses) {
      if (from > phase) {
        await quiet();
        // One head off leaves it two thirds of its health (its second phase), two a third (its last).
        const cuts = from === 2 ? [0] : [0, 1], left = from === 2 ? '011' : '001';
        await game.send(`timescale 1; heal; clear; goto boss ${id}`);
        const before = (await game.state()).hydra.regrowths;
        for (const head of cuts) await game.send(`boss ${id} breakpart ${head}`);
        const off = await game.until(t => t.hydra.heads === left && t.hydra.window > 0, 4000, game.state);
        check(!!off, `머리를 베면 그 머리가 떨어지고 남은 초가 나온다 (${off ? `${off.hydra.heads}, ${off.hydra.window}초` : '안 나옴'})`);
        await shot(`cut-${from}`, `머리 ${cuts.length}개를 벤 모습: 금 간 막대와 남은 시간`);
        await rest(1200);
        await shot(`phase-${from}`, `${from}페이즈로 넘어간다`);
        const grown = await (async () => {
          for (let i = 0; i < 40; i++) {
            const t = await game.state();
            if (t.hydra.heads === '111' && t.hydra.regrowths > before) return t;
            await rest(500);
          }
          return null;
        })();
        check(!!grown && grown.hydra.window === 0, `제때 다 베지 못하면 머리가 다시 자란다 (${grown ? grown.hydra.regrowths : '안 자람'}번)`);
        await shot(`regrown-${from}`, '다시 자란 머리');
        phase = from;
      }
      await quiet();
      await game.send(`heal; clear; goto boss ${id}; timescale ${slow}; boss ${id} use ${attack}`);
      await game.until(t => has(t.bosses, `:Telegraph:${attack}`), 9000, game.state);
      await game.wait(Math.max(50, Math.round(telegraph * 450 / slow) - 250));
      s = await game.state();
      const marked = (s.marksShown || 0) > 0 ? s : await game.until(t => (t.marksShown || 0) > 0 && has(t.bosses, attack), 2500, game.state);
      check(!!marked, `${name}: 전조 동안 바닥 표시가 있다 (${marked ? marked.marksShown : 0})`);
      check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
      await shot(`${attack}-tell`, `${name}: 전조`);
      await game.until(t => has(t.bosses, `:Strike:${attack}`), Math.round(telegraph * 1000 / slow) + 3000, game.state);
      let under = false;
      for (let i = 1; i <= (strong ? 5 : 3); i++) {
        // It is only under between two holes: watch the whole stretch, not the moment of the picture.
        const from = Date.now(), stretch = strong ? 5000 : 2600;
        if (attack === 'hydra_dive' && !under) under = !!(await game.until(t => t.hydra.under, stretch, async () => { await game.send('heal'); return game.state(); }));
        await rest(Math.max(0, stretch - (Date.now() - from)));
        await shot(`${attack}-hit-${i}`, `${name}: 내지르는 동안 ${i}`);
      }
      if (attack === 'hydra_dive') check(under, `세 구멍: 몸이 물 밑으로 들어간다 (${under})`);
      await game.send('timescale 1');
      await rest(1200);
    }
    await quiet();
    await game.send(`heal; clear; goto boss ${id}; timescale ${slow}; boss ${id} hurt 1`);
    for (const [n, text] of [[1, '세 목이 몸부림친다'], [2, '물에 쓰러진다'], [3, '가라앉는다']]) {
      await game.wait(2600);
      await shot(`fall-${n}`, `쓰러짐: ${text}`);
    }
    await game.send('timescale 1');
    const clear = await game.until(t => t.hydra.lake >= 0.99, 12000, game.state);
    check(!!clear, `호수가 맑아진다 (${clear ? clear.hydra.lake : (await game.state()).hydra.lake})`);
    await shot('clear', '쓰러진 뒤 맑아진 호수');
    s = await game.state();
    check(!has(s.bosses, id), `싸움이 끝난다 (${s.bosses})`);
    // Called again, awakened: the step picked beside [부르기].
    await game.send(`heal; clear; give call_stardust 1; goto callspot ${id}`);
    await game.wait(1500);
    const place = await game.state();
    check(place.callNear === true, `쓰러뜨린 뒤 빈자리에 [부르기] (${place.callNear}, ${place.callSpots})`);
    check(await game.press('단계 올리기'), '[+]로 각성 단계를 올린다');
    await game.wait(300);
    check(await game.press(/^각성 1/), '[각성 1 · 부르기]를 눌렀다');
    const again = await game.until(t => state(t) && !/:Dormant/.test(state(t)), 8000, game.state);
    check(!!again && again.hydra.awakening === 1, `각성 1로 온다 (${again ? again.hydra.awakening : '안 옴'})`);
    await rest(1500);
    await shot('awakened-enter', '각성 1의 등장: 물이 다시 검어진다');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 검은 날개의 사도 (EB10, 2026-12-22, Docs/Bosses.md 석등·날개 막기)
// An angel over a ruined court: six lamps lit in order wake it, every attack mid wind-up and as it lands, the lamps it puts
// out, the two finishers, its fall; then called again awakened.
async function apostle(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    if (profile && profileName !== profile) continue;
    note(`\n## 검은 날개의 사도 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    const pc = profileName === 'pc';
    const shot = (name, text) => game.shot(`apostle-${name}${pc ? '' : `-${profileName}`}`, text);
    const rest = async ms => {
      for (let left = ms; left > 0; left -= 250) {
        await game.send('heal');
        await game.wait(Math.min(250, left));
      }
    };
    const id = 'fallen_apostle';
    const state = t => ((t.bosses || '').split(' ').find(b => b.startsWith(id)) || '');
    const most = t => Number((state(t).match(/\/(\d+):/) || [])[1]);
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: 'playtest', newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    await game.until(r => r.playing && r.testground, 45000);
    await game.wait(1200);
    await game.send('test undying on; test hits hide');
    await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
    await game.wait(2500);
    let s = await game.state();
    check(s.apostle.court, `무너진 안뜰에 봉인이 있다 (${s.apostle.court})`);
    check(s.gimmickThings === 6, `석등이 여섯 (${s.gimmickThings})`);
    await shot('asleep', '봉인 위에 잠든 석상');
    for (const n of [1, 2, 3, 4, 5, 6]) {
      await game.send(`heal; goto gimmick ${n}`);
      await game.wait(800);
      if (n === 1) await shot('lamp', '석등과 [켜기] 단추');
      const pressed = await game.press(/^켜기/);
      const lit = n === 6 ? await game.until(t => state(t) && !/:Dormant/.test(state(t)), 5000, game.state) : await game.until(t => t.gimmickLit === n, 4000, game.state);
      check(pressed && !!lit, `석등 ${n}을 차례대로 켰다 (${lit ? n === 6 ? state(lit) : lit.gimmickLit : '안 켜짐'})`);
    }
    for (const [n, text] of [[1, '깃털이 모여든다'], [2, '몸이 빚어진다'], [3, '날개를 편다'], [4, '이름과 함께 칼을 든다']]) {
      await shot(`entrance-${n}`, `등장: ${text}`);
      await rest(800);
    }
    const woke = await game.until(t => /:(Approach|Recover|Telegraph|Strike)/.test(state(t)), 9000, game.state);
    check(!!woke, `싸움을 시작한다 (${woke ? state(woke) : '없음'})`);
    s = await game.state();
    const health = most(s);
    // All six burn until the first attack that uses a lamp, then only one (Docs/BossRework.md 4.7)
    check(s.apostle.lamps === 6 || s.apostle.lamps === 1, `싸움이 시작되면 석등 여섯이 켜져 있다가 첫 공격부터 하나만 탄다 (${s.apostle.lamps})`);
    await game.send(`heal; clear; goto boss ${id}`);
    await rest(900);
    await shot('fight', '싸우는 모습: 사도와 켜진 석등');
    const quiet = () => game.until(t => !t.warningSign && !((t.marksShown || 0) > 0) && !/:(Announce|Roar|Telegraph|Strike)/.test(state(t)), 14000, game.state);
    const rain = nameOf('fallen_apostle', 'fallen_rain'), judgment = nameOf('fallen_apostle', 'nameless_judgment');
    // [attack, name, seconds to its first landing, finisher, phase it belongs to, seconds to its last landing] (the beats: Docs/BossRework.md 4.7)
    const uses = [
      ['feather_fan', '깃 부채', 0.8, false, 1, 3.95], ['chase_dash', '깃을 따르는 칼', 0.8, false, 1, 4.5], ['triple_slash', '세 번 베기', 0.8, false, 1, 4.2],
      ['feather_ring', '깃 고리', 0.9, false, 1, 3.45], ['lamp_descend', '석등으로 내려앉기', 0.9, false, 1, 4.3], ['wing_guard', '날개 막기', 1.4, false, 1, 2.9],
      ['feather_rain', '깃비', 0.9, false, 2, 4.45], ['wing_charge', '날개 돌진', 0.8, false, 2, 5.05], ['fallen_rain', rain, 1.6, true, 2, 9.35],
      ['snuff_lamp', '석등 끄기', 1, false, 3, 4.4], ['nameless_judgment', judgment, 1, true, 3, 10.05],
    ];
    const small = ['wing_guard', 'feather_rain', 'snuff_lamp'];
    // Feathers stand after these, and fly back to the one lamp that burns.
    const pins = ['feather_fan', 'chase_dash', 'triple_slash', 'feather_ring', 'lamp_descend', 'wing_guard', 'feather_rain', 'wing_charge', 'snuff_lamp', 'fallen_rain'];
    // The lamp blazes in these, and a feather keeps it off (all but the shut wings').
    const glares = pins.filter(a => a !== 'wing_guard');
    let phase = 1;
    for (const [attack, name, telegraph, strong, from, ends] of uses) {
      if (from > phase) {
        phase = from;
        await quiet();
        await game.send(`heal; clear; goto boss ${id}; boss ${id} hurt ${phase === 2 ? 0.32 : 0.26}`);
        await game.wait(700);
        await shot(`phase${phase}`, `${phase}페이즈로 바뀌는 순간`);
        await rest(2600);
        s = await game.state();
        check(has(s.bosses, `:p${phase}:`), `${phase}페이즈 (${s.bosses})`);
      }
      if (!pc && !strong && !small.includes(attack)) continue;
      // Its wings are shut for one second only, and what is pinned to them flies soon after: slower, for the pictures.
      const slow = attack === 'wing_guard' ? 0.12 : 0.3;
      await quiet();
      await game.send(`heal; clear; goto boss ${id}`);
      await rest(900);
      await quiet();
      const before = (await game.state()).apostle;
      await game.send(`heal; goto boss ${id}; timescale ${slow}; boss ${id} use ${attack}${attack === 'nameless_judgment' ? ' named' : ''}`);
      // Its name is up for the second before its telegraph, its shades lie beside the feathers of its beats.
      if (attack === 'nameless_judgment') {
        check(!!await game.until(t => t.apostle.name, 5000, game.state), `${name}: 지워진 이름이 뜬다`);
        await game.until(t => has(t.bosses, `:Telegraph:${attack}`), 6000, game.state);
      }
      await game.wait(Math.max(50, Math.round(telegraph * (from === 3 || attack === 'wing_guard' ? 450 : 600) / slow) - 250));
      s = await game.state();
      check(has(s.bosses, `:Telegraph:${attack}`), `${name}: 그 공격의 전조 중 (${s.bosses})`);
      // A beat's mark is laid 0.8s before it lands, about when this looks: a moment more, still in the telegraph.
      const marked = (s.marksShown || 0) > 0 ? s : await game.until(t => (t.marksShown || 0) > 0 && has(t.bosses, `:Telegraph:${attack}`), 2500, game.state);
      check(!!marked, `${name}: 전조 동안 바닥 표시가 있다 (${marked ? marked.marksShown : 0})`);
      check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
      if (attack === 'wing_guard') check(s.apostle.guard, `날개 막기: 접은 날개의 막는 쪽이 보인다 (${s.apostle.guard})`);
      if (attack === 'fallen_rain' || attack === 'nameless_judgment') check(s.apostle.lamps === 1, `${name}: 석등 하나만 탄다 (${s.apostle.lamps})`);
      const shade = attack === 'nameless_judgment' ? await game.until(t => t.apostle.shades > 0, 9000, game.state) : null;
      await shot(attack, `${name} 전조`);
      if (attack === 'wing_guard') {
        await game.send(`boss ${id} strike`);
        const back = await game.until(t => t.apostle.parries > before.parries, 2500, game.state);
        check(!!back, `날개 막기: 정면의 공격을 막는다 (${back ? back.apostle.parries : before.parries})`);
        await shot('wing_guard-parry', '날개 막기: 막은 자리 앞에 깃털이 박힌다');
      }
      await game.send('heal');
      if (attack === 'nameless_judgment') {
        check(!!shade, `${judgment}: 깃털마다 그늘이 눕는다 (${shade ? shade.apostle.shades : 0})`);
        await shot('shades', `${judgment}: 등불을 등진 깃털의 그늘`);
        const fell = await game.until(t => t.apostle.judged > before.judged + 1, 20000, game.state);
        check(!!fell, `${judgment}: 심판이 이어서 떨어진다 (${fell ? fell.apostle.judged - before.judged : 0})`);
        await shot('judged', `${judgment}: 빛이 옮겨 가 그늘이 돌아누운 모습`);
      } else if (pins.includes(attack)) {
        const stuck = await game.until(t => t.apostle.quills > 0 && t.apostle.glints > 0, 9000, game.state);
        check(!!stuck, `${name}: 깃털이 박히고 등불 쪽으로 빛이 붙는다 (깃 ${stuck ? stuck.apostle.quills : 0}, 빛 ${stuck ? stuck.apostle.glints : 0})`);
        await shot(`${attack}-stuck`, `${name}: 박힌 깃털과 돌아갈 길`);
        if (glares.includes(attack)) {
          const lit = await game.until(t => t.apostle.raysStopped > before.raysStopped, Math.round(ends * 1000 / slow) + 4000, game.state);
          check(!!lit, `${name}: 석등의 빛이 깃에 막힌다 (막힌 빛살 ${lit ? lit.apostle.raysStopped - before.raysStopped : 0})`);
          await shot(`${attack}-glare`, `${name}: 석등의 빛과 깃의 그늘`);
        }
        await game.send('heal');
        const back = await game.until(t => t.apostle.recalled > before.recalled, Math.round(ends * 1000 / slow) + 6000, game.state);
        check(!!back, `${name}: 깃털이 석등으로 되돌아간다 (${back ? back.apostle.recalled - before.recalled : 0})`);
        await shot(`${attack}-hit`, `${name}: 되돌아가는 깃털`);
        // The shut wings (wing_guard) open only after the feathers are back, and swing on the two beats that follow.
        const swung = await game.until(t => t.apostle.swings > before.swings + 1, Math.round(ends * 1000 / slow) + 4000, game.state) || await game.state();
        const moved = swung.apostle.swings - before.swings;
        check(moved > 1, `${name}: 박자마다 몸이 움직인다 (${moved})`);
      }
      if (attack === 'fallen_rain') {
        s = await game.until(t => t.apostle.walls >= before.walls + 3, 9000, game.state);
        check(!!s, `${rain}: 깃의 벽이 이어 떨어진다 (${s ? s.apostle.walls - before.walls : 0})`);
        check(!!s && s.apostle.greatPlumes > before.greatPlumes, `${rain}: 큰 깃이 날개로 펼쳐진다 (${s ? s.apostle.greatPlumes - before.greatPlumes : 0})`);
      }
      await game.send('heal');
      await game.until(t => !has(t.bosses, `:${attack}`) || /:Recover/.test(state(t)), 12000, game.state);
      await game.send('timescale 1');
    }
    s = await game.state();
    check(s.apostle.lightMoves >= 2, `등불이 석등을 옮겨 다닌다 (${s.apostle.lightMoves})`);
    await rest(1500);
    await quiet();
    await game.send(`heal; clear; goto boss ${id}`);
    await rest(900);
    await game.send(`timescale 0.3; boss ${id} hurt 1`);
    for (const [n, wait, text] of [[1, 1800, '무릎을 꿇는다'], [2, 3000, '깃털이 흩어진다'], [3, 3000, '빛이 되어 사라진다']]) {
      await game.wait(wait);
      await shot(`fall-${n}`, `쓰러짐: ${text}`);
    }
    await game.send('timescale 1');
    await game.wait(2000);
    s = await game.state();
    check(!has(s.bosses, id), `싸움이 끝난다 (${s.bosses})`);
    // Called again, awakened: the step picked beside [부르기].
    await game.send(`heal; clear; give call_stardust 1; goto callspot ${id}`);
    await game.wait(1500);
    const place = await game.state();
    check(place.callNear === true, `쓰러뜨린 뒤 빈자리에 [부르기] (${place.callNear}, ${place.callSpots})`);
    check(await game.press('단계 올리기'), '[+]로 각성 단계를 올린다');
    await game.wait(300);
    await shot('call-one', '부르기: 각성 1을 고른 모습');
    check(await game.press(/^각성 1/), '[각성 1 · 부르기]를 눌렀다');
    const again = await game.until(t => state(t) && !/:Dormant/.test(state(t)), 8000, game.state);
    check(!!again && again.apostle.awakening === 1, `각성 1로 온다 (${again ? again.apostle.awakening : '안 옴'})`);
    await rest(1200);
    await shot('awakened-enter', '각성 1의 등장: 이름 옆의 "각성 1"');
    await game.until(t => /:(Approach|Recover|Telegraph|Strike)/.test(state(t)), 9000, game.state);
    if (pc) {
      await game.send(`heal; clear; boss ${id} awaken 10; boss ${id} hurt 0.32; goto boss ${id}`);
      await rest(3300);
      s = await game.state();
      check(s.apostle.awakening === 10, `각성 10 (${s.apostle.awakening})`);
      // Its own table (boss_awaken.csv), not the rift's: only so if the build's GameSheets holds the sheet.
      const row = fs.readFileSync(path.join(__dirname, '../../Assets/_Project/Data/Bosses/boss_awaken.csv'), 'utf8').split(/\r?\n/).find(l => l.startsWith(`${id},10,`));
      check(Math.abs(most(s) / health - Number(row.split(',')[2])) < 0.01, `각성 10의 체력은 제 단계표의 배수다 (${health} → ${most(s)}, ×${(most(s) / health).toFixed(2)}, 표 ${row.split(',')[2]})`);
      await quiet();
      await game.send(`heal; goto boss ${id}; boss ${id} use feather_rain`);
      await game.wait(800);
      await shot('awakened-rain', '각성 10: 붉게 물든 날개와 깃비');
    }
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 옛 마왕 (EB5, 2026-12-22, Docs/Bosses.md 옛 마왕·꿈의 홀)
// The dream of the old throne: three memories touched wake him, every blow mid wind-up and as it lands, the hall falling to
// its corridor and laid back as a mirror, the shadow that walks behind, the child he plays struck once, the steps walked
// again, the night with one lantern in it, his fall into white.
async function shadow(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide']) {
    note(`\n## 옛 마왕 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    const pc = profileName === 'pc';
    const shot = (name, text) => game.shot(`shadow-${name}${pc ? '' : `-${profileName}`}`, text);
    const rest = async ms => {
      for (let left = ms; left > 0; left -= 250) {
        await game.send('heal');
        await game.wait(Math.min(250, left));
      }
    };
    const id = 'old_demon_king';
    const state = t => ((t.bosses || '').split(' ').find(b => b.startsWith(id)) || '');
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: 'playtest', newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    await game.until(r => r.playing && r.testground, 45000);
    await game.wait(1200);
    await game.send('test undying on; test hits hide');
    await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
    await game.wait(2500);
    let s = await game.state();
    check(s.arena === 'Dream', `꿈속의 홀에 들어왔다 (${s.arena}, ${s.arenaForm})`);
    check(s.gimmickThings === 3, `기억이 셋 (${s.gimmickThings})`);
    check(/:Dormant/.test(state(s)), `만지기 전에는 왕좌에 잠들어 있다 (${state(s)})`);
    await shot('asleep', '꿈속의 홀: 왕좌에 잠든 옛 마왕');
    for (const n of [1, 2, 3]) {
      await game.send(`heal; goto gimmick ${n}`);
      await game.wait(800);
      if (n === 1) await shot('memory', '기억과 [만지기] 단추');
      const pressed = await game.press(/^만지기/);
      const lit = n === 3 ? await game.until(t => state(t) && !/:Dormant/.test(state(t)), 5000, game.state) : await game.until(t => t.gimmickLit === n, 4000, game.state);
      check(pressed && !!lit, `기억 ${n}을 만졌다 (${lit ? n === 3 ? state(lit) : lit.gimmickLit : '안 켜짐'})`);
    }
    for (const [n, text] of [[1, '눈을 뜬다'], [2, '왕좌에서 일어난다'], [3, '걸어 내려온다'], [4, '이름']]) {
      await shot(`entrance-${n}`, `등장: ${text}`);
      await rest(900);
    }
    const woke = await game.until(t => /:(Approach|Recover|Telegraph|Strike)/.test(state(t)), 9000, game.state);
    check(!!woke, `싸움을 시작한다 (${woke ? state(woke) : '없음'})`);
    s = await game.state();
    check(s.shadow.memories >= 3, `기억 셋이 빛난다 (${s.shadow.memories})`);
    await game.send(`heal; clear; goto boss ${id}`);
    await rest(900);
    await shot('fight', '싸우는 모습: 왕과 긴 그림자');
    const quiet = () => game.until(t => !t.warningSign && !((t.marksShown || 0) > 0) && !(t.shadow.night > 0.02) && !/:(Announce|Roar|Telegraph|Strike)/.test(state(t)), 16000, game.state);
    // [attack, name, telegraph seconds, finisher, phase it belongs to]. Every blow but Lou's and the dawn's is beats
    // (boss_beats.csv): one mark after another, some of them coming again in violet.
    const uses = [
      ['black_fire', '검은 불', 0.9, false, 1], ['gesture', '왕의 손짓', 0.9, false, 1], ['spear', '왕의 창', 0.9, false, 1], ['spiral', '불의 나선', 0.9, false, 1], ['echo_tide', '메아리 파도', 0.9, false, 1],
      ['my_shade', '나의 그림자', 1.2, false, 2], ['mirror_crown', nameOf(id, 'mirror_crown'), 1.5, true, 2],
      ['lou_face', '루의 모습', 2.6, false, 3], ['past_steps', '지난 걸음', 1.5, false, 3], ['dawn', nameOf(id, 'dawn'), 1.6, true, 3],
    ];
    const slow = 0.3;
    let phase = 1;
    for (const [attack, name, telegraph, strong, from] of uses) {
      if (from > phase) {
        phase = from;
        await quiet();
        const falls = (await game.state()).shadow.falls;
        await game.send(`heal; clear; goto boss ${id}; boss ${id} hurt ${phase === 2 ? 0.35 : 0.26}`);
        await game.wait(700);
        await shot(`phase${phase}`, `${phase}페이즈로 바뀌는 순간`);
        await rest(1500);
        await shot(`phase${phase}-hall`, phase === 2 ? '홀의 양옆이 무너져 내린다' : '무너진 자리에 거울이 깔린다');
        await rest(1800);
        s = await game.state();
        check(has(state(s), `:p${phase}:`), `${phase}페이즈 (${state(s)})`);
        check(s.shadow.falls > falls, `홀의 바닥이 바뀌었다 (${falls} → ${s.shadow.falls})`);
        check(s.shadow.sky > 0, `무너진 자리로 꿈의 하늘이 보인다 (${s.shadow.sky}칸)`);
      }
      if (!pc && from === 1 && attack !== 'echo_tide') continue;
      await quiet();
      await game.send(`heal; clear; goto boss ${id}`);
      await rest(900);
      await quiet();
      const start = await game.state(), before = start.shadow;
      // Those that come out of their own footprints: a real walk past him first (a jump by goto leaves none).
      const walks = pc && ['echo_tide', 'my_shade'].includes(attack);
      if (walks) {
        await game.page.keyboard.down('d');
        await game.wait(900);
        await game.page.keyboard.up('d');
      }
      await game.send(`heal; ${walks ? '' : `goto boss ${id}; `}timescale ${slow}; boss ${id} use ${attack}`);
      await game.wait(Math.max(50, Math.round(telegraph * (from === 3 ? 450 : 600) / slow) - 250));
      s = await game.state();
      check(has(state(s), `:Telegraph:${attack}`), `${name}: 그 공격의 전조 중 (${state(s)})`);
      // Read now: he remembers a walk for ten seconds, and standing still through the attack leaves no more of them.
      const prints = s.shadow.prints;
      check((s.marksShown || 0) > 0, `${name}: 전조 동안 바닥 표시가 있다 (${s.marksShown})`);
      check(!!s.warningSign === strong, `${name}: 경고 표지 ${strong ? '있음' : '없음'} (${s.warningSign})`);
      // A finisher has a place of its own (Docs/BossUltimate.md).
      if (strong) {
        const up = (await game.until(t => t.scene === attack && t.sceneShown > 0.9, 4000, game.state)) || s;
        check(up.scene === attack && up.sceneShown > 0.9, `${name}: 제 전장이 다 떠올랐다 (${up.scene}, ${up.sceneShown})`);
      }
      if (attack === 'lou_face') {
        const child = s.shadow.lou ? s : await game.until(t => t.shadow.lou, 4000, game.state);
        check(!!child, `루의 모습: 아이로 보인다 (${!!child})`);
      }
      if (attack === 'dawn') {
        check(s.shadow.lantern, `${name}: 루의 등불이 켜졌다 (${s.shadow.lantern})`);
        check(s.shadow.night > 0.1, `${name}: 화면이 어두워진다 (${s.shadow.night})`);
      }
      await shot(attack, `${name} 전조`);
      if (attack === 'lou_face') {
        await game.send(`boss ${id} strike 4000`);
        const healed = await game.until(t => t.shadow.heals > before.heals, 2500, game.state);
        check(!!healed, `루의 모습: 때리면 왕이 회복한다 (${healed ? healed.shadow.heals : before.heals})`);
        await shot('lou_face-struck', '루의 모습: 아이를 때린 순간');
      }
      await game.until(t => !has(state(t), `:Telegraph:${attack}`), Math.round(telegraph * 1000 / slow) + 6000, game.state);
      await game.send('heal');
      await game.wait(120);
      await shot(`${attack}-hit`, `${name} 터진 순간`);
      if (attack === 'dawn') {
        await game.wait(900);
        s = await game.state();
        check(s.shadow.lantern, `${name}: 밤이 끝날 때까지 등불이 남는다 (${s.shadow.lantern})`);
        await shot('dawn-later', `${name}: 다음 등불이 다른 자리에 켜졌다`);
        await game.wait(Math.round(1500 / slow) - 900);
        s = await game.state();
        check(s.shadow.lantern && s.shadow.night > 0.1, `${name}: 두 번째 밤에도 어둠과 등불이 이어진다 (${s.shadow.night}, ${s.shadow.lantern})`);
        await shot('dawn-second', `${name}: 두 번째 밤`);
      }
      await game.send('timescale 1');
      if (attack !== 'lou_face' && attack !== 'dawn') {
        // The rest of its beats, and what comes again (not every attack has it, or not in the first phase).
        // The spear's third row is a new one at a slant; what comes again of it and of his hand waits for the later phases.
        const echoes = !['gesture', 'spear', 'spiral', 'echo_tide', 'past_steps'].includes(attack);
        const again = await game.until(t => echoes ? t.repeats > start.repeats : t.surges - start.surges >= 3, 5000, game.state);
        if (echoes) check(!!again, `${name}: 메아리가 다시 터진다 (${start.repeats} → ${again ? again.repeats : '그대로'})`);
        await shot(`${attack}-echo`, `${name}: 메아리`);
        s = await game.state();
        check(s.surges - start.surges >= 3, `${name}: 박자가 셋 이상 이어진다 (${s.surges - start.surges})`);
      }
      s = await game.state();
      // The lances that stand are the mirror crown's.
      if (attack !== 'lou_face') check(s.shadow.blows > before.blows, `${name}: 터지는 이펙트가 보였다 (${before.blows} → ${s.shadow.blows})`);
      // Whoever draws a line stands on it: the walker's own shadows, on the prints they left.
      if (['gesture', 'spear', 'echo_tide', 'my_shade'].includes(attack)) {
        check(s.shadow.shadesDrawn > before.shadesDrawn, `${name}: 긋는 그림자가 보였다 (${before.shadesDrawn} → ${s.shadow.shadesDrawn})`);
        if (pc) check(prints > 0, `${name}: 바닥에 내 발자국이 남아 있다 (${prints})`);
      }
      if (attack === 'gesture') check(s.shadow.hands > before.hands, `왕의 손짓: 그림자 손이 내리쳤다 (${before.hands} → ${s.shadow.hands})`);
      if (attack === 'spiral') check(s.shadow.curls > before.curls, `불의 나선: 휜 불이 감겼다 (${before.curls} → ${s.shadow.curls})`);
      if (attack === 'mirror_crown') check(s.shadow.lances > before.lances, `${name}: 검은 창이 꽂힌다 (${s.shadow.lances})`);
      if (attack === 'my_shade') {
        const up = await game.until(t => t.shadow.shades > 0 && t.shadow.shadesDrawn > before.shadesDrawn, 4000, game.state);
        check(!!up, `나의 그림자: 그림자가 일어나 따라온다 (${up ? up.shadow.shades : 0})`);
        await game.send('heal; goto 3 0');
        await rest(700);
        await shot('my_shade-walk', '나의 그림자: 지나온 길로 따라오는 그림자');
        await game.until(t => !t.shadow.shades, 12000, game.state);
      }
      if (attack === 'past_steps') {
        await rest(500);
        await shot('past_steps-later', '지난 걸음: 지나온 길이 차례로 탄다');
      }
      if (attack === 'dawn') {
        const day = await game.until(t => t.shadow.night < 0.02 && !t.shadow.lantern, 8000, game.state);
        check(!!day, `${name}: 밤이 걷힌다 (${day ? day.shadow.night : '그대로'})`);
      }
      if (strong) {
        const over = await game.until(t => !t.scene, 12000, game.state);
        check(!!over, `${name}: 끝나면 전장이 걷힌다 (${over ? '걷힘' : '그대로'})`);
        await shot(`${attack}-over`, `${name}: 끝난 뒤`);
      }
    }
    await rest(1500);
    await quiet();
    await game.send(`heal; clear; goto boss ${id}`);
    await rest(900);
    await game.send(`timescale ${slow}; boss ${id} hurt 1`);
    for (const [n, wait, text] of [[1, 1800, '무릎을 꿇는다'], [2, 3500, '왕관이 떨어진다'], [3, 3500, '풀려 사라지고 꿈이 하얘진다']]) {
      await game.wait(wait);
      await shot(`fall-${n}`, `쓰러짐: ${text}`);
    }
    await game.send('timescale 1');
    await game.wait(2500);
    s = await game.state();
    check(s.shadow.fallen === 1 && !has(s.bosses, id), `쓰러졌다 (${s.shadow.fallen}, ${s.bosses})`);
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 생물군계, 어둠과 빛, 날씨 (12·29·31·40·71단계)
async function world(browser) {
  note('\n## 생물군계와 빛 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('equip void_sword void_helmet void_armor void_boots; heal');
  await game.send('goto biome Cave');
  await game.wait(1000);
  await game.shot('cave-dark', '흙 동굴의 어둠');
  for (const [biome, name] of [['Mushroom', '버섯 숲'], ['Ice', '얼음 동굴'], ['Crystal', '수정 동굴'], ['Lava', '용암 지대'], ['Abyss', '공허의 심연'], ['Lake', '지하 호수'], ['Sand', '모래 동굴']]) {
    await game.send(`heal; goto biome ${biome}`);
    const banner = await game.until(t => has(t.banner, name), 4000, game.texts);
    check(!!banner, `${name}에 들어서면 "${name}" 배너`);
    check((await game.texts()).hud.join(' ').includes(name), `${name}: HUD에 이름`);
    await game.send('speed 6');
    await game.wait(4000);
    await game.send('speed 1');
    const s = await game.state();
    note(`  - ${name}의 몬스터: ${s.monsterKinds || '없음'}`);
    await game.shot(`biome-${biome}`, name);
    await game.send('clear');
  }
  // Lava burns.
  await game.send('heal; goto tile Lava');
  await game.wait(2500);
  const burnt = await game.state();
  check(burnt.health < burnt.maxHealth, `용암에 들어가면 화상 (${burnt.health}/${burnt.maxHealth})`);
  await game.shot('lava', '용암 위');
  // A better pickaxe for obsidian.
  await game.send('heal; goto biome Lava');
  await clearRoom(game, 2, 2);
  await game.send('build ObsidianOre 1 0; face 1 0; equip copper_pickaxe');
  await game.send('attack on 1 0');
  const better = await game.until(r => (r.floating || []).some(f => has(f, '더 좋은 곡괭이')), 3000, game.texts);
  await game.send('attack off');
  check(!!better, '흑요석에 약한 곡괭이로는 "더 좋은 곡괭이가 필요하다"');

  // Light: a torch in the dark, the light wells over a day.
  await game.send('goto spawn; clear');
  await game.wait(800);
  for (const hour of [9, 13, 19, 23]) {
    await game.send(`clock 4 ${hour}`);
    await game.wait(1500);
    await game.shot(`light-${hour}`, `시작 지점의 빛 구멍 ${hour}시`);
  }
  await game.context.close();
}

// ---------------------------------------------------------------- 농사 (5·22·34·43·51·59단계)
async function farm(browser) {
  note('\n## 농사 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto biome Cave');
  await clearRoom(game, 4, 3);
  await game.send('face 1 0; give watering_can 1; give hoe 1; give fertilizer 2; give frost_berry_seed 2; give cave_berry_seed 1');
  await bagTab(game, '재료·제작');
  await game.press('심기', '버섯 포자');
  let crop = (await game.look(1, 0)).crop;
  check(crop && crop.id === 'mushroom', '[심기]로 바라보는 칸에 버섯');
  await game.press('물 주기', '물뿌리개');
  crop = (await game.look(1, 0)).crop;
  check(crop && crop.wet, '[물 주기]로 흙이 젖는다');
  await closeBag(game);
  await game.shot('planted', '심고 물 준 버섯');
  // Frost berries only grow in the ice caves.
  await game.send('face 0 1');
  await bagTab(game, '재료·제작');
  await game.press('심기', '서리 열매 씨앗');
  check(!(await game.look(0, 1)).crop && (await game.allText()).includes('얼음 동굴'), '흙 동굴에 서리 열매를 심으면 "얼음 동굴에서만…"');
  // Tilling and fertilising.
  await game.send('face -1 0');
  await game.wait(300);
  await game.press('밭 갈기', '호미');
  check((await game.look(-1, 0)).tile === 'Soil', '[밭 갈기]로 밭');
  await game.press('거름 주기', '비료');
  check((await game.look(-1, 0)).tile === 'FertileSoil', '[거름 주기]로 비옥한 밭');
  await game.press('심기', '동굴 딸기');
  await closeBag(game);
  // A sprinkler keeps both wet while the world runs fast.
  await game.send('build Sprinkler 0 -1; speed 60');
  await game.wait(3000);
  check((await game.look(-1, 0)).crop && (await game.look(-1, 0)).crop.wet, '스프링클러가 둘레 작물을 적신다');
  await game.shot('sprinkler', '스프링클러와 자라는 작물');
  let grown = null;
  for (let i = 0; i < 90 && !grown; i++) {
    await game.wait(1000);
    const c = (await game.look(1, 0)).crop;
    if (c && c.ripe) grown = c;
    if (i === 8) await game.shot('growing', '자라는 중');
  }
  await game.send('speed 1');
  check(!!grown, '버섯이 다 자란다');
  await game.shot('ripe', '다 자란 작물');
  // A harvest may come in silver or gold (another material id), so every mushroom of any quality counts.
  const mushrooms = inv => Object.entries(inv.materials || {}).filter(([id]) => /^mushroom(?!_spore|_soup|_soil|_pot)/.test(id)).reduce((n, [, c]) => n + c, 0);
  const before = mushrooms(await game.inventory());
  await game.send('goto 1 0');
  await game.wait(1500);
  const after = await game.inventory();
  check(mushrooms(after) > before, `다 자란 버섯 위를 걸으면 거둔다 (${Object.keys(after.materials).filter(id => /^mushroom/.test(id)).join(', ')})`);

  // At night a monster on a crop tramples it; a scarecrow guards four tiles round (2026-11-09, Docs/Farming.md).
  // Out in a room of the world: a place keeps monsters out past its edge (World.KeepOutOfPlaces), and the spawn's
  // village now reaches nine tiles down, so a slime put there was set back before it stood on the crop.
  await game.send('monsters hold; goto room pack any 0');
  await game.wait(900);
  await clearRoom(game, 6, 3);
  await game.send('clock 1 23; give mushroom_spore 2; give scarecrow 1; face 1 0');
  await game.wait(600);
  await bagTab(game, '재료·제작');
  await game.press('심기', '버섯 포자');
  await closeBag(game);
  await game.send('spawn slime 1 0 99999');
  const trampled = await game.until(t => /짓밟혔다/.test(t), 6000, game.allText);
  check(!!trampled, `밤에 몬스터가 작물 위에 서면 "짓밟혔다" (${(await game.look(0, 0)).biome})`);
  check(/허수아비/.test((await game.texts()).banner || ''), `처음 밟혔을 때 허수아비를 알려 준다 ("${(await game.texts()).banner || ''}")`);
  await game.shot('trampled', '짓밟힌 밭과 허수아비 안내');
  await game.send('clear');
  await game.wait(2500);
  // The scarecrow set down from the bag two tiles left; a crop beside it is left alone.
  await game.send('goto -1 0; face -1 0');
  await game.wait(400);
  await bagTab(game, '재료·제작');
  await game.press('놓기', /^허수아비/);
  await game.send('face 0 1');
  await game.wait(300);
  await game.press('심기', '버섯 포자');
  await closeBag(game);
  check((await game.look(-1, 0)).tile === 'Scarecrow' && !!(await game.look(0, 1)).crop, '허수아비를 [놓기]로 세우고 곁에 버섯을 심는다');
  await game.send('spawn slime 0 1 99999');
  const guarded = await game.until(t => /짓밟혔다/.test(t), 5000, game.allText);
  check(!guarded, '허수아비 곁의 작물은 몬스터가 서도 밟히지 않는다');
  await game.shot('scarecrow', '허수아비가 지키는 밭');
  await game.send('clear; clock 2 9; monsters go');
  await game.context.close();
}

// ---------------------------------------------------------------- 생활: 낚시, 가공, 동물, 통발, 잠, 귀환 (32·42·51·59·60·64단계)
async function life(browser) {
  note('\n## 낚시, 가공, 동물, 잠 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto biome Cave');
  await clearRoom(game, 5, 3);

  // A pond and the rod.
  await game.send('build Water 1 0; build Water 2 0; build Water 1 1; build Water 2 1; build Water 1 -1; build Water 2 -1; face 1 0; give fishing_rod 1; give bait 3');
  // The bag stays open on its materials page: the rod's button is [낚시], [걷기] while waiting and [낚아채기!] at a
  // bite, always in the same place, so it is pressed the moment the marker is in the green.
  await bagTab(game, '재료·제작');
  await game.press('낚시', '낚싯대');
  // Where the rod's button is, read once the page is drawn (read right after the tab changed, it was not there yet
  // and no strike was ever tried).
  const rod = (await game.find(/^(낚시|걷기|낚아채기!)$/, '낚싯대'))[0];
  check(!!rod, '낚싯대 줄의 단추가 보인다');
  check((await game.state()).fishing === 'wait', '[낚시]로 찌를 던진다');
  await game.shot('fishing', '찌를 던진 모습');
  let caught = false;
  let pictured = false;
  let tries = 0;
  const fishBefore = Object.keys((await game.inventory()).materials).length;
  const deadline = Date.now() + 150000;
  while (!caught && rod && Date.now() < deadline && tries < 6) {
    const s = await game.state();
    if (s.fishing === 'bite in') {
      await game.tapAt(rod.cx, rod.cy);
      await game.wait(700);
      caught = Object.keys((await game.inventory()).materials).length > fishBefore;
      tries++;
    } else if (s.fishing === 'bite out' && !pictured) {
      await game.shot('fishing-bite', '입질: 머리 위 게이지와 초록 칸');
      pictured = true;
    } else if (!s.fishing) {
      await game.tapAt(rod.cx, rod.cy);
      await game.wait(400);
    }
  }
  await closeBag(game);
  note(`  - 낚아채기 ${tries}번`);
  check(caught, '입질에 초록 칸에서 낚아채면 물고기가 들어온다');

  // A keg with berries, a coop with a hen, a crab pot in the pond. O is where the player stands now; "goto" moves
  // relative to the player, so each move is from the last place.
  await game.send('build Keg 0 1; build Coop -3 0; build CrabPot 3 0; give cave_berry 4; give chicken 1; give feed 6');
  await game.send('face 0 1');
  await bagTab(game, '재료·제작');
  await game.press('넣기', '동굴 딸기');
  check((((await game.look(0, 1)).machine || {}).input || {}).cave_berry > 0, '술통에 [넣기]로 딸기를 넣는다');
  await closeBag(game);
  await game.send('goto -2 0; face -1 0'); // O-2,0 facing the coop
  await game.wait(400);
  await bagTab(game, '재료·제작');
  await game.press('넣기', '닭 ×');
  await game.press('넣기', '사료');
  check(Object.keys(((await game.look(-1, 0)).machine || {}).input || {}).length > 0, '닭장에 [넣기]로 닭과 사료를 넣는다');
  // Petting (2026-11-09): once a day, the house grows fonder.
  await game.wait(600);
  check(await game.press('쓰다듬기'), '닭이 든 닭장 앞에서 가방 [재료·제작]에 [쓰다듬기]');
  await game.wait(600);
  check(((await game.look(-1, 0)).machine || {}).affection === 1, `쓰다듬으면 애정이 1 (${((await game.look(-1, 0)).machine || {}).affection})`);
  check((await game.find('쓰다듬기')).length === 0, '하루에 한 번: 쓰다듬은 뒤에는 단추 대신 "오늘 쓰다듬음"');
  await game.shot('petted', '쓰다듬은 닭장의 애정 줄');
  await closeBag(game);
  await game.send('goto 5 1; face 0 -1'); // O+3,1 facing the crab pot
  await game.wait(400);
  await bagTab(game, '재료·제작');
  await game.press('넣기', '미끼');
  await closeBag(game);
  await game.send('goto -3 -1; face 0 1'); // back at O
  const day = (await game.state()).day;
  await game.send('speed 60');
  const nextDay = await game.until(r => r.day >= day + 1, 90000);
  await game.wait(3000);
  await game.send('speed 1');
  note(`  - 빠르게 돌린 하루: ${nextDay ? '넘어갔다' : '넘어가지 못했다'}`);
  const keg = (await game.look(0, 1)).machine || {};
  check(Object.keys(keg.output || {}).length > 0, `술통이 주스를 만든다 (${JSON.stringify(keg.output)})`);
  const coop = (await game.look(-3, 0)).machine || {};
  // Petted once, an egg may come out silver (egg_silver and the like).
  check(Object.keys(coop.output || {}).some(id => /egg/.test(id)), `닭장에 하루 뒤 달걀 (${JSON.stringify(coop.output)})`);
  const pot = (await game.look(3, 0)).machine || {};
  check(Object.keys(pot.output || {}).length > 0, `통발에 잡힌 것 (${JSON.stringify(pot.output)})`);
  await game.shot('animals', '술통·닭장·통발');
  await bagTab(game, '재료·제작');
  await game.press('꺼내기');
  await closeBag(game);
  check(Object.keys((await game.inventory()).materials).some(id => /juice/.test(id)), '술통의 [꺼내기]로 주스를 받는다');

  // A bed: sleep at night, recall, and getting up beside it.
  await game.send('give bed 1; build Floor 0 -2; face 0 -1; goto 0 -1');
  await game.wait(400);
  await game.send('face 0 -1');
  const bedSide = await game.state();
  await bagTab(game, '재료·제작');
  await game.press('놓기', '침대');
  await closeBag(game);
  check((await game.look(0, -1)).tile === 'Bed' || (await game.look(0, -2)).tile === 'Bed', '침대를 놓는다');
  await game.send('clock 1 21');
  await game.wait(1500);
  check(await game.press('잠자기'), '밤에 침대 곁에서 [잠자기]');
  const slept = await game.until(t => (t.hud || []).some(l => /^2일째 0[6-7]/.test(l)), 8000, game.texts);
  check(!!slept, '혼자면 자고 나면 다음 날 아침');
  await game.send('goto 5 2; potion recall_scroll 1');
  await bagTab(game, '장비');
  await pick(game, '귀환 두루마리');
  await game.press('쓰기', '귀환 두루마리');
  await closeBag(game);
  check((await game.texts()).hud.some(l => has(l, '귀환 중')), '귀환 두루마리를 쓰면 "귀환 중…"');
  await game.wait(3000);
  const recalled = await game.state();
  const near = (a, b) => Math.hypot(a.x - b.x, a.y - b.y) < 2.5;
  check(near(recalled, bedSide), `2초 뒤 침대 곁으로 돌아온다 (${recalled.x},${recalled.y})`);
  await game.shot('recalled', '귀환한 뒤(침대 곁)');
  await game.send('goto 4 0; hurt 99999');
  const up = await game.until(s => !s.dead, 9000);
  check(!!up && near(up, bedSide), '쓰러지면 침대 곁에서 일어난다');
  const inv = await game.inventory();
  note(`  - 생활 스킬 경험치(농사, 낚시, 채굴, 요리, 대장장이, 기계, 연금술, 탐험, 인형술): ${inv.life}`);

  // Mining's first passive opens by itself at level 20 (Docs/LifeSkills.md, 2026-12-02): nothing to pick.
  await game.send('lifexp mining 1900');
  const mined = await game.until(t => (t.lifeLevels || '').split(',')[2] === '20', 3000);
  check(!!mined, `채굴 20레벨 (${(await game.state()).lifeLevels})`);
  await bagTab(game, '생활');
  await game.press('자세히 채굴');
  await game.wait(600);
  check((await game.allText()).includes('날쌘 곡괭이'), '[생활]의 채굴 패시브에 날쌘 곡괭이가 보인다');
  await game.shot('life-passive', '채굴 20: 열린 패시브 날쌘 곡괭이');
  await closeBag(game);

  // A pen (2026-11-09, Docs/Animals.md): fences round the tiles in front of a coop let the hen out to graze, and it
  // lays without feed (the day half as long again). The coop at -3,0 faces east, so its front is -2,0; the fences
  // close -2..1 by -1..1, twelve tiles for one hen.
  await game.send('goto 0 9');
  await clearRoom(game, 5, 3);
  const fences = ['build Fence -3 1', 'build Fence -3 -1'];
  for (let x = -3; x <= 2; x++) fences.push(`build Fence ${x} 2`, `build Fence ${x} -2`);
  for (let y = -1; y <= 1; y++) fences.push(`build Fence 2 ${y}`);
  await game.send(`build Coop -3 0; ${fences.join('; ')}; give chicken 1`);
  await game.send('goto -2 0; face -1 0');
  await game.wait(400);
  await bagTab(game, '재료·제작');
  await game.press('넣기', '닭 ×');
  await closeBag(game);
  check(Object.keys(((await game.look(-1, 0)).machine || {}).input || {}).length > 0, '울타리를 두른 닭장에 닭만 넣는다(사료 없이)');
  await game.wait(2500);
  await game.shot('pen', '울타리 안에서 풀을 뜯는 닭');
  await game.send('speed 60');
  const laid = await game.until(look => Object.keys((look.machine || {}).output || {}).some(id => /egg/.test(id)), 75000, () => game.look(-1, 0));
  await game.send('speed 1');
  check(!!laid, `방목하는 닭은 사료 없이도 알을 낳는다 (${JSON.stringify(((await game.look(-1, 0)).machine || {}).output)})`);
  await game.context.close();
}

// ---------------------------------------------------------------- 상인·대장장이·어부, 하루에 사는 양 (58·63·68단계)
async function npc(browser) {
  note('\n## 사람들과 상점 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto near MerchantStall; give coin 300; give copper_ore 30; give star_melon 1');
  await game.wait(800);
  // Each merchant keeps shop in a timber room of their own (2026-11-11, Docs/Npcs.md 상점 건물).
  const shop = await game.state();
  check(shop.timberNear >= 12, `상인이 나무 벽 상점 안에 있다 (둘레 나무 벽 ${shop.timberNear}칸)`);
  await game.shot('merchant', '상점 안의 상인');
  check(await bagTab(game, '상인'), '노점 곁에서 [상인 도라와 말하기] → [거래]로 상점 창(U3)');
  await game.press('말 걸기');
  check(((await game.inventory()).friends || {}).merchant > 0, '[말 걸기]로 호감이 오른다');
  await game.press('사기');
  const potions = (await game.inventory()).consumables.healing_potion;
  await game.press('사기', '회복 물약');
  check((await game.inventory()).consumables.healing_potion === potions + 1, '금화로 회복 물약을 산다');
  await game.shot('shop-buy', '[사기]');
  // The festival (2026-11-09, every eleventh day): skill crystals on sale that day only.
  check((await game.find('사기', /^확산의 결정/)).length === 0, '평소에는 상인이 확산의 결정을 팔지 않는다');
  await game.send('clock 11 9');
  await game.wait(1200);
  check((await game.find('사기', /^확산의 결정/)).length > 0, '축제 날(11일)에는 상인이 확산의 결정을 판다');
  await game.shot('festival-shop', '축제 날의 상점');
  await game.send('clock 1 9');
  await game.wait(800);
  await game.press('팔기');
  // The merchant buys copper ore (not stone): 30 offered, 20 taken in a day.
  const coins = count(await game.inventory(), 'coin');
  await game.press('모두', /^구리 광석 ×/);
  let inv = await game.inventory();
  check(count(inv, 'copper_ore') === 10 && count(inv, 'coin') > coins, `구리 광석을 팔면 하루 20개까지만 사고 금화가 는다 (광석 ${count(inv, 'copper_ore')}, 금화 ${coins} → ${count(inv, 'coin')})`);
  const stopped = (await game.find('팔기', /^구리 광석 ×/))[0];
  check(stopped && !stopped.enabled && has(stopped.row, '오늘은 그만 산다'), '20개를 판 뒤 "오늘은 그만 산다", [팔기]가 눌리지 않는다');
  await game.shot('shop-limit', '하루 한도에 닿은 [팔기]');
  await game.press('선물');
  await game.press('선물', '별 수박');
  await game.wait(600);
  check(((await game.inventory()).friends || {}).merchant >= 40 || (await game.allText()).includes('좋아한다'), '좋아하는 선물로 호감이 크게 오른다');
  await game.press('부탁');
  await game.shot('shop-request', '[부탁]');
  await closeBag(game);
  // Met now, the merchant's request for today stays in the journal; the goal box shows it only when followed
  // (2026-12-14, Docs/HintText.md 안 B).
  const listed = (await game.texts()).hud.find(l => /^부탁: 상인/.test(l));
  check(!listed, `따라가지 않는 상인의 부탁은 목표 목록에 없다 (${listed || '없음'})`);
  // The merchant's story: its first step opens at a heart, shows in the goal list, and [건네기] hands it in.
  await game.send('hearts merchant 1; give iron_bar 5; give stone 30');
  await game.wait(800);
  const story = (await game.texts()).hud.find(l => /^이야기: 상인 도라/.test(l));
  check(!!story && /노점 손보기/.test(story), `호감 1이 되면 도라의 이야기가 목표 목록에 (${story || '없음'})`);
  await bagTab(game, '상인');
  await game.press('이야기');
  await game.shot('shop-story', '[이야기] 첫 단계');
  const coinsBefore = count(await game.inventory(), 'coin');
  check(await game.press('건네기'), '[이야기]의 [건네기]를 누른다');
  const told = await game.until(i => (i.stories || {}).merchant === 1, 3000, game.inventory);
  check(!!told && count(told, 'coin') > coinsBefore, `이야기 1단계를 마치면 금화를 받고 다음 단계로 (${JSON.stringify((told || {}).stories)})`);
  await game.shot('shop-story-done', '첫 단계를 마친 [이야기]');
  // The journal: the merchant's story one step along, and today's request (a screen of its own since U2, J).
  await bagTab(game, '일지');
  const journal = (await game.buttons()).length >= 0;
  await game.shot('journal', '[일지] 탭');
  // The bestiary and the achievements, two more sections of the journal (Docs/Guide.md 도감과 업적; U5: the book's index).
  check(await game.press('도감'), '[일지]의 [도감]을 누른다');
  await game.shot('journal-bestiary', '[일지] 도감');
  check(await game.press('업적'), '[일지]의 [업적]을 누른다');
  await game.shot('journal-achievements', '[일지] 업적');
  const seen = await game.inventory();
  check(seen.records > 0, `가진 재료와 장비가 도감에 든다 (${seen.records})`);
  await game.press('목표');
  // A pet (Docs/Animals.md 펫): an egg hatched from the materials tab follows the player.
  await closeBag(game);
  await game.send('give slime_egg 1');
  await game.wait(400);
  await bagTab(game, '재료·제작');
  check(await game.press('부화', '말랑한 알'), '말랑한 알의 [부화]를 누른다');
  const hatched = await game.until(i => i.pet === 'pet_slime', 3000, game.inventory);
  check(!!hatched, `알에서 펫 말랑이가 나온다 (${hatched && hatched.pet})`);
  await closeBag(game);
  await game.send('goto 3 0');
  await game.wait(1500);
  await game.shot('pet', '따라오는 펫 말랑이');
  // Growing: the pet takes its player's experience (Docs/Animals.md 펫 키우기).
  await game.send('experience 1300');
  const grown = await game.until(i => i.petLevel >= 5, 3000, game.inventory);
  check(!!grown, `경험치를 받으면 펫도 자란다 (Lv ${grown && grown.petLevel})`);
  check((await game.allText()).includes('Lv 5이 되었다'), '"펫 말랑이이(가) Lv 5이 되었다!" 알림');
  await bagTab(game, '캐릭터');
  check(journal && (await game.state()).window === '캐릭터', '[캐릭터] 화면을 연다');
  // A name for the pet (2026-11-09): typed into the field, then [이름 짓기]. Keys typed must not walk the player.
  // No monsters about, so nothing knocks them aside meanwhile.
  await game.send('clear');
  await game.wait(600);
  const shown = await game.buttons();
  const nameButton = shown.find(b => /^이름 짓기/.test(b.label));
  const suggest = shown.find(b => b.label === '추천');
  if (nameButton && suggest) {
    // The field is just left of [이름 짓기] (140 points wide); the two buttons give the screen's scale.
    const scale = (suggest.cx - nameButton.cx) / ((nameButton.rect[2] + suggest.rect[2]) / 2 + 4);
    await game.page.mouse.click(nameButton.cx - (nameButton.rect[2] / 2 + 74) * scale, nameButton.cy);
    await game.wait(400);
    const before = await game.state();
    check(before.typing === true, '이름 칸을 누르면 글자를 칠 수 있다(게임 키가 멈춘다)');
    await game.page.keyboard.type('dw', { delay: 80 });
    await game.wait(400);
    const after = await game.state();
    const moved = Math.abs(after.x - before.x) + Math.abs(after.y - before.y);
    check(moved < 0.2, `이름 칸에 글자를 치는 동안 W·D로 걷지 않는다 (${moved.toFixed(2)}칸)`);
  }
  // A Korean name typed on a PC's browser (2026-11-26: the field took no input method's letters, WebText), named with
  // Enter.
  if (await game.typeInto('펫 이름 칸', '보리떡')) {
    await game.page.keyboard.press('Enter');
    const korean = await game.until(i => i.petName === '보리떡', 2000, game.inventory);
    check(!!korean, `펫 이름 칸에 한글로 적고 Enter로 이름을 짓는다 (${korean ? korean.petName : (await game.inventory()).petName})`);
    await game.shot('pet-korean', '한글로 지은 펫 이름');
  }
  check(await game.press('추천'), '[캐릭터] 탭의 펫 줄에 [추천]');
  check(await game.press('이름 짓기'), '[이름 짓기]를 누른다');
  const named = await game.until(i => i.petName && i.petName !== '말랑이' && i.petName !== '보리떡', 2000, game.inventory);
  check(!!named, `펫에 이름이 붙는다 (${named && named.petName})`);
  const doll = await game.find(/구리 검/, '캐릭터');
  check(doll.length === 1, `[캐릭터] 탭의 사람 모양 칸에 든 무기 (${doll.map(b => b.label).join(', ')})`);
  await game.shot('character', '[캐릭터] 탭');
  await closeBag(game);
  // The alchemist at her table: her tab and her story.
  await game.send('goto near AlchemyTable; hearts alchemist 1');
  await game.wait(800);
  await game.shot('alchemist', '연금술사의 탁자');
  check(await bagTab(game, '연금술사') && /^연금술사/.test((await game.state()).shopkeeper), '연금술사 곁에서 그의 상점 창');
  await game.press('이야기');
  check((await game.find('아직 모자라다')).length === 1 || (await game.find('건네기')).length === 1, '연금술사의 [이야기] 첫 단계(빛 버섯 연구)가 보인다');
  await game.shot('alchemist-story', '연금술사의 [이야기]');
  await closeBag(game);
  // Back at the merchant's stall: the alchemist's table is too far from it for her tab.
  await game.send('goto near MerchantStall; clock 2 7');
  await game.wait(1200);
  await bagTab(game, '상인');
  await game.press('팔기');
  const again = (await game.find('팔기', /^구리 광석 ×/))[0];
  check(again && again.enabled, '다음 날이 되면 다시 산다');
  await closeBag(game);

  for (const [tile, role] of [['SmithStall', '대장장이'], ['FisherHut', '어부']]) {
    await game.send(`goto near ${tile}`);
    await game.wait(800);
    const opened = await bagTab(game, role);
    const keeper = (await game.state()).shopkeeper;
    check(opened && keeper.startsWith(role), `${role} 곁에서 그의 상점 창 (${keeper || '없음'})`);
    await game.shot(`npc-${tile}`, `${role}의 상점 창`);
    await closeBag(game);
  }

  // Moving in (Docs/Npcs.md 이사): a room walled round, away from the people, with a door, a bed and a banner; the
  // merchant at two hearts moves into it from her stall.
  await game.send('goto spawn; goto 22 0');
  await clearRoom(game, 5, 3);
  const room = [];
  for (let x = 1; x <= 7; x++) room.push(`build Wall ${x} -1`, `build Wall ${x} 4`);
  for (let y = 0; y <= 3; y++) room.push(`build Wall 1 ${y}`, `build Wall 7 ${y}`);
  await game.send('build Floor 0 0; ' + room.join('; ') + '; build Door 4 -1; build Bed 2 3; build Banner 6 0');
  await game.send('goto near MerchantStall; hearts merchant 1');
  await game.wait(800);
  await bagTab(game, '상인');
  const early = (await game.find('이사 권하기'))[0];
  check(early && !early.enabled, `호감 1에서는 [이사 권하기]가 눌리지 않는다`);
  await game.send('hearts merchant 2');
  await game.wait(500);
  await game.shot('invite', '[이사 권하기]');
  check(await game.press('이사 권하기'), '호감 2에서 [이사 권하기]를 누른다');
  await game.wait(800);
  check((await game.allText()).includes('이사 왔다'), '"상인 도라이(가) 기지의 방으로 이사 왔다!" 알림');
  await closeBag(game);
  await game.send('goto near MerchantStall');
  await game.wait(1200);
  await game.shot('moved-in', '방으로 이사 온 상인');
  await bagTab(game, '상인');
  check((await game.find('이사 권하기')).length === 0 && (await game.find('말 걸기')).length + (await game.find('오늘은 이야기했다')).length === 1,
    '방에서도 상점 창이 열리고 [이사 권하기]는 없다');
  await game.shot('moved-in-tab', '방에 사는 상인의 상점 창');
  await closeBag(game);
  await game.context.close();
}

// ---------------------------------------------------------------- 공장 (10·23·34·44·56·57·67단계)
async function factory(browser) {
  note('\n## 공장 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto biome Cave');
  await clearRoom(game, 6, 4);
  // vein ← drill → belt → smelter → belt → chest, a row above the player.
  await game.send('build IronOre -4 2; build Drill -3 2 2; build Conveyor -2 2 0; build Smelter -1 2 0; build Conveyor 0 2 0; build Chest 1 2');
  // A generator and a pole to power the drill.
  await game.send('build Generator -3 4; fill -3 4 slime_gel 20; build PowerPole -1 4');
  await game.send('speed 20');
  await game.wait(12000);
  await game.send('speed 1');
  const chest = (await game.look(1, 2)).chest || {};
  check(chest.iron_bar > 0, `채굴기 → 벨트 → 제련기 → 벨트 → 상자로 철 주괴가 쌓인다 (${JSON.stringify(chest)})`);
  const drill = (await game.look(-3, 2)).machine || {};
  check(drill.powered, '발전기와 전신주로 채굴기에 전력');
  await game.shot('factory', '채굴기·벨트·제련기·상자, 발전기와 전신주');

  // The switch over the machine ahead: the button, and G.
  await game.send('goto -3 1; face 0 1');
  await game.wait(800);
  check(await game.press('끄기 (G)'), '기계를 바라보면 [끄기 (G)] 단추');
  check((await game.look(0, 1)).machine.enabled === false, '누르면 기계가 꺼진다');
  await game.shot('machine-off', '꺼진 채굴기');
  await game.page.keyboard.press('g');
  await game.wait(500);
  check((await game.look(0, 1)).machine.enabled === true, 'G로 다시 켜진다');

  // A filter's picks from the bag: [거르기] and [빼기].
  await game.send('goto 3 -1; build Filter 0 -1 3; face 0 -1; give iron_ore 5; give stone 5'); // back at O
  await game.wait(400);
  await bagTab(game, '재료·제작');
  await game.press('거르기', '철 광석');
  check(((await game.look(0, -1)).machine || {}).picks === 'iron_ore', '거름망 앞에서 [거르기]로 철 광석을 고른다');
  await game.press('거르기', '돌 ×');
  check(((await game.look(0, -1)).machine || {}).picks === 'iron_ore,stone', '[거르기]로 둘째 재료');
  await game.shot('filter', '거름망 분배기의 [거르기]·[빼기]');
  await game.press('빼기', '철 광석');
  check(((await game.look(0, -1)).machine || {}).picks === 'stone', '[빼기]로 뺀다');
  await closeBag(game);

  // An arc furnace takes ore from the bag; an assembler takes a recipe.
  await game.send('build ArcFurnace 2 -1; goto 2 0; face 0 -1');
  await game.wait(400);
  await bagTab(game, '재료·제작');
  await game.press('넣기', '철 광석');
  check((((await game.look(0, -1)).machine || {}).input || {}).iron_ore > 0, '전기로에 [넣기]로 광석을 넣는다');
  await closeBag(game);
  await game.send('build Assembler 4 -1; goto 4 0; face 0 -1');
  await game.wait(400);
  await bagTab(game, '재료·제작');
  await game.press('조립기에', /^철 톱니/);
  check(((await game.look(0, -1)).machine || {}).recipe, `조립기에 만들 것을 정한다 (${((await game.look(0, -1)).machine || {}).recipe})`);
  await game.shot('assembler', '조립기에 정한 뒤');
  await game.press(/^공장 생산 보기/);
  await game.shot('production', '공장 생산 보기');
  await closeBag(game);

  // A robot arm and a splitter beside a chest, and a lever.
  await game.send('build Chest -5 -2; fill -5 -2 iron_ore 10; build Arm -4 -2 0; build Splitter -3 -2 0; build Conveyor -2 -2 0; build Lever -5 0');
  await game.send('speed 10');
  await game.wait(4000);
  await game.send('speed 1');
  await game.shot('arm', '로봇 팔·분배기·레버');

  // A machine two tiles each way (2026-11-09, Docs/Automation.md 큰 기계): the big assembler, set down from the bag,
  // takes the square ahead, and each of its tiles is the machine.
  await game.send('goto 0 9');
  await clearRoom(game, 5, 3);
  await game.send('give big_assembler 1; face 1 0');
  await game.wait(400);
  await bagTab(game, '재료·제작');
  await game.press('놓기', /^대형 조립기/);
  await closeBag(game);
  let parts = 0;
  for (let dx = 1; dx <= 3; dx++) for (let dy = -1; dy <= 1; dy++) if (((await game.look(dx, dy)).machine || {}).kind === 'BigAssembler') parts++;
  check(parts === 4, `대형 조립기는 [놓기]로 앞의 네 칸을 차지한다 (${parts}칸)`);
  await game.wait(800);
  await game.shot('big-assembler', '2×2 대형 조립기');
  // The big smelter beside it (2026-11-09), from the bag, and the frame over its square while pointing at [놓기].
  await game.send('goto -4 0; give big_smelter 1; face 1 0');
  await game.wait(400);
  await bagTab(game, '재료·제작');
  await game.press('놓기', /^대형 제련로/);
  await closeBag(game);
  let smelterParts = 0;
  for (let dx = 1; dx <= 3; dx++) for (let dy = -1; dy <= 1; dy++) if (((await game.look(dx, dy)).machine || {}).kind === 'BigSmelter') smelterParts++;
  check(smelterParts === 4, `대형 제련로도 [놓기]로 네 칸을 차지한다 (${smelterParts}칸)`);
  await game.shot('big-smelter', '2×2 대형 제련로');
  await game.context.close();
}

// ---------------------------------------------------------------- 장비 다듬기, 특성, 클래스 바꾸기 (33·52·53·54단계)
async function gear(browser) {
  note('\n## 모루, 특성, 클래스 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await clearRoom(game, 3, 2);
  await game.send('build Anvil 1 0; face 1 0; drop item iron_sword rare; give essence 60; give iron_bar 20; xp 3000');
  await game.wait(1500);
  const hud = (await game.texts()).hud.join(' ');
  check(/특성 포인트 \d+/.test(hud) && /스킬 포인트 \d+/.test(hud), `레벨이 오르면 HUD에 "스킬 포인트 N · 특성 포인트 N" (${(hud.match(/스킬 포인트[^|]*/) || [''])[0]})`);
  await bagTab(game, '장비');
  await pick(game, /철 검/);
  await game.press('다듬기', '철 검');
  await game.shot('anvil', '모루 곁 [다듬기]');
  check(await game.press(/^강화 \+1/), '[강화 +1]이 보인다');
  const upgraded = (await game.inventory()).items.find(i => i.base === 'iron_sword');
  check(upgraded && upgraded.upgrade === 1, '강화하면 +1');
  // Moving an older piece's upgrade onto the newer one (Docs/Loot.md 강화 옮기기, 2026-11-11): a copper sword to +2,
  // then [강화 옮기기] on the iron sword takes its +2 and leaves it +0.
  await game.send('drop item copper_sword rare; give copper_ore 10');
  await game.wait(1200);
  await pick(game, /구리 검/);
  await game.press('다듬기', '구리 검');
  await game.press(/^강화 \+1/);
  await game.press(/^강화 \+2/);
  const copper = await game.until(i => i.items.some(x => x.base === 'copper_sword' && x.upgrade === 2), 3000, game.inventory);
  check(!!copper, '구리 검을 +2로 강화한다');
  await pick(game, /철 검/);
  await game.press('다듬기', '철 검');
  await game.shot('anvil-transfer', '철 검의 모루: [강화 옮기기]');
  check(await game.press(/^강화 옮기기: (\+2 )?구리 검의 \+2/), '철 검의 모루에 [강화 옮기기: 구리 검의 +2를 여기로]가 보이고 누른다');
  const moved = await game.until(i => i.items.some(x => x.base === 'iron_sword' && x.upgrade === 2), 3000, game.inventory);
  const old = moved && moved.items.find(x => x.base === 'copper_sword');
  check(!!moved && old && old.upgrade === 0, `철 검이 +2, 구리 검은 +0이 된다 (구리 검 +${old && old.upgrade})`);
  await bagTab(game, '특성');
  await game.shot('passives', '[특성] 탭');
  const node = (await game.buttons()).find(b => b.shown && /: /.test(b.label) && b.label.length > 4);
  if (node) {
    await game.press(node.label);
    await game.press('배우기');
  }
  check((await game.inventory()).passives === 1, '점을 골라 [배우기]');
  // Taking the tree back costs coins a point (2026-11-09).
  await game.send('give coin 20');
  await game.wait(400);
  const coinsBefore = count(await game.inventory(), 'coin');
  check(await game.press(/^모두 되돌리기 \(금화 5\)$/), '[모두 되돌리기 (금화 5)]가 보이고 누른다');
  const resetTree = await game.until(i => i.passives === 0, 3000, game.inventory);
  check(!!resetTree && count(resetTree, 'coin') === coinsBefore - 5, `되돌리면 점이 돌아오고 금화 5를 낸다 (${coinsBefore} → ${resetTree && count(resetTree, 'coin')})`);

  // Skills learned with points (Docs/Classes.md, 스킬 포인트와 단계): [배우기] on a row, then [올리기].
  await closeBag(game);
  await game.send('build Workbench -1 0; face -1 0');
  await game.wait(500);
  await bagTab(game, '스킬');
  await game.shot('skills-page', '[스킬] 탭(포인트, 칸, 배우기)');
  let before = await game.inventory();
  check(before.skills === 'whirlwind,fireball' && before.skillPoints > 0, `새 캐릭터는 클래스마다 첫 스킬만 알고 포인트가 있다 (${before.skills}, 포인트 ${before.skillPoints})`);
  check(await game.press('배우기', '전투 함성'), '[전투 함성]의 [배우기]를 누른다');
  let after = await game.inventory();
  check(/war_cry:1/.test(after.ranks) && after.skillPoints === before.skillPoints - 1, `포인트 하나로 전투 함성을 배운다 (${after.ranks}, 포인트 ${after.skillPoints})`);
  check(/war_cry/.test(after.skills), `배운 스킬이 빈 칸에 들어간다 (${after.skills})`);
  check(await game.press('올리기', '전투 함성'), '[올리기]를 누른다');
  check(/war_cry:2/.test((await game.inventory()).ranks), `전투 함성이 2단계가 된다 (${(await game.inventory()).ranks})`);
  const locked = await game.find('배우기', '칼날 폭풍');
  check(locked.length === 1 && !locked[0].enabled, '레벨이 모자란 스킬(칼날 폭풍, Lv 18)의 [배우기]는 눌리지 않는다');
  await game.shot('skills-learned', '전투 함성을 배워 올린 [스킬] 탭');
  // Forgetting them for coins: ten a point spent, the points back.
  await game.send('give coin 100');
  await game.wait(500);
  const spentBefore = await game.inventory();
  check(await game.press(/^되돌리기 \(금화 20\)$/), '[되돌리기 (금화 20)]가 보이고 누른다');
  const reset = await game.until(i => !/war_cry/.test(i.ranks), 3000, game.inventory);
  check(!!reset && reset.skillPoints === spentBefore.skillPoints + 2 && count(reset, 'coin') === count(spentBefore, 'coin') - 20,
    `되돌리면 포인트 둘이 돌아오고 금화 20을 낸다 (포인트 ${spentBefore.skillPoints} → ${reset && reset.skillPoints})`);
  await game.press('배우기', '전투 함성');
  // A support crystal into the whirlwind ([변형]), and back out.
  await game.send('give support_area 1; give support_leech 1');
  await game.wait(400);
  check(await game.press('변형', '회전베기'), '회전베기의 [변형]을 누른다');
  check(await game.press(/^확산의 결정 끼우기/), '[확산의 결정 끼우기]가 보이고 누른다');
  const supported = await game.until(i => /whirlwind:support_area/.test(i.supports), 3000, game.inventory);
  check(!!supported && count(supported, 'support_area') === 0, `확산의 결정이 회전베기에 들어간다 (${supported && supported.supports})`);
  // A rank 1 skill holds one crystal: the other is not offered once the slot is taken.
  check((await game.find(/^흡혈의 결정 끼우기/)).length === 0, '1단계 스킬은 결정 한 칸: 칸이 차면 흡혈의 결정 [끼우기]가 없다');
  await game.shot('skills-support', '회전베기에 끼운 확산의 결정');
  check(await game.press('빼기'), '[빼기]를 누른다');
  const out = await game.until(i => !i.supports && count(i, 'support_area') === 1, 3000, game.inventory);
  check(!!out, '빼면 결정이 가방으로 돌아온다');
  // The slots' order (U4: a slot's skill picked, [칸에 넣기], then the other slot; they swap).
  const skills = (await game.inventory()).skills;
  await game.press('스킬 칸 1');
  await game.press('칸에 넣기');
  await game.press('스킬 칸 2');
  const reordered = await game.until(i => i.skills !== skills, 3000, game.inventory);
  check(!!reordered, `[칸에 넣기]로 스킬 칸 순서를 바꾼다 (${skills} → ${(await game.inventory()).skills})`);
  // Giving the fire mage up for the archer: a change, for coins by level (2026-11-09); two slots at this level.
  await game.press('[2] 화염술사');
  await game.press('[ ] 궁수');
  await game.send('give coin 600');
  await game.wait(400);
  const goldBefore = count(await game.inventory(), 'coin');
  const changeButton = (await game.find(/^이대로 바꾸기 \(금화 \d+\)$/))[0];
  check(!!changeButton, `[이대로 바꾸기]에 금화가 보인다 (${changeButton && changeButton.label})`);
  await game.press(/^이대로 바꾸기/);
  const changed = await game.until(i => /archer/.test(i.classes), 3000, game.inventory);
  const price = changeButton ? Number(changeButton.label.match(/금화 (\d+)/)[1]) : 0;
  check(!!changed && count(changed, 'coin') === goldBefore - price, `작업대 곁에서 금화를 내고 클래스를 바꾼다 (${changed && changed.classes}, 금화 ${goldBefore} → ${changed && count(changed, 'coin')})`);
  await closeBag(game);
  await game.shot('archer', '궁수가 된 스킬 칸');
  // An elemental weapon (2026-11-09): the character tab shows the fire it adds, and a blow is followed by a fire hit.
  await game.send('equip flame_blade; clear');
  await game.wait(600);
  await bagTab(game, '캐릭터');
  check(/피해 [\d.]+ \+ 화염 [\d.]+/.test(await game.allText()), '불꽃 칼을 들면 [캐릭터]의 능력치에 "피해 N + 화염 M"');
  await closeBag(game);
  await game.send('spawn slime 1 0 400; face 1 0; attack on 1 0');
  await game.wait(700);
  await game.shot('flame-blade', '불꽃 칼로 친 슬라임(주황 숫자와 화상)');
  await game.send('attack off');
  await game.context.close();
}

// ---------------------------------------------------------------- 기지 방어, 포탑, 균열 (55·62·70단계)
async function defense(browser) {
  note('\n## 기지 방어와 균열의 단추 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto biome Cave');
  await clearRoom(game, 6, 4);
  // An iron wall (2026-11-09): one pickaxe blow cracks it, and the bag mends it with an iron bar.
  await game.send('build IronWall 1 0; give iron_bar 2; equip copper_pickaxe');
  await game.wait(600);
  check((await game.look(1, 0)).tile === 'IronWall', '철벽이 세워진다');
  await game.send('face 1 0; attack on 1 0');
  await game.wait(500);
  await game.send('attack off');
  await game.wait(600);
  check((await game.look(1, 0)).tile === 'IronWall', `곡괭이 한 번에는 철벽이 그대로 (${(await game.look(1, 0)).tile})`);
  await game.shot('iron-wall', '금이 간 철벽');
  const bars = count(await game.inventory(), 'iron_bar');
  // Over the wall in the world since U6 (PC: "(G)" after it), not in the bag.
  const mended = await game.press(/^고치기 \(철 주괴 1\)/);
  check(mended, '금이 간 철벽을 마주 보면 벽 위에 [고치기 (철 주괴 1)]');
  await game.wait(800);
  check(count(await game.inventory(), 'iron_bar') === bars - 1, `고치면 철 주괴 하나가 든다 (${bars} → ${count(await game.inventory(), 'iron_bar')})`);
  await closeBag(game);
  await game.send('build Floor 1 0');
  await game.send('equip void_sword void_helmet void_armor void_boots; heal');
  // A turret with ammo shoots a slime.
  await game.send('build Turret 3 2; fill 3 2 ammo 10; spawn slime 5 2 5000');
  const shot = await game.until(r => r.hurtMonsters > 0, 6000);
  check(!!shot, '탄환을 넣은 포탑이 가까운 몬스터를 쏜다');
  await game.shot('turret', '포탑이 쏘는 모습');
  await game.send('clear');
  // The ward stone's own button.
  await game.send('build WardStone 0 1');
  await game.wait(800);
  check(await game.press(/^기지 방어 시작/), '수호석 곁에 [기지 방어 시작] 단추');
  const started = await game.until(r => !!r.defense, 3000);
  check(!!started, `단추를 누르면 기지 방어가 시작된다 (${started && started.defense})`);
  const hud = (await game.texts()).hud.join(' ');
  check(/기지 방어 1단계: \d\/\d 물결/.test(hud), `목표 목록에 방어 단계·물결·수호석 (${(hud.match(/기지 방어[^|]*/) || [''])[0]})`);
  await game.wait(4000);
  await game.shot('defense-button', '단추로 시작한 기지 방어');
  await game.context.close();

}

// ---------------------------------------------------------------- 균열 방어 (Docs/RiftDefense.md D1)
// A rift gate beside the player and shards: [균열] opens the window, level 50 stage 1, [열기] takes them in; [도전]
// starts the waves; the tracker shows wave, monsters, seconds and the tower. On a PC with the mouse and on a phone by
// touch.
async function riftdef(browser) {
  note('\n## 균열 방어 (PC, 휴대폰)\n');
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const where = profile === Profiles.pc ? 'PC' : '휴대폰';
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('goto biome Cave');
    await clearRoom(game, 3, 3);
    await game.send('xp 21300; teach 3; equip void_sword void_helmet void_armor void_boots; heal; give rift_shard 10; build RiftAltar 0 1');
    await game.wait(800);
    check(await game.press(/^균열/), `${where}: 균열 관문 곁에 [균열] 단추`);
    await game.wait(500);
    await game.shot(`riftdef-window-${profile.name}`, `${where}: 균열 고르기 창(레벨·단계·비용·보상)`);
    check(await game.press('riftLevel50'), `${where}: 창에 50레벨 단추`);
    check(await game.press('riftStage1'), `${where}: 창에 1단계 단추`);
    check(await game.press('riftOpen'), `${where}: [열기]`);
    const inside = await game.until(r => r.riftInside, 5000);
    check(!!inside, `${where}: 열면 균열 안으로 들어간다 (${inside && inside.rift})`);
    check(await game.press('riftChallenge'), `${where}: 안에서 [도전]`);
    const wave = await game.until(r => r.rift && / Wave wave 1 /.test(r.rift), 9000);
    check(!!wave, `${where}: 도전하면 5초 뒤 첫 물결 (${wave && wave.rift})`);
    const hud = (await game.texts()).hud.join(' ');
    check(/균열 방어 Lv 50 · 1단계/.test(hud), `${where}: 목표 목록에 균열 단계·물결·탑 (${(hud.match(/균열 방어[^|]*/) || [''])[0]})`);
    await game.wait(3000);
    await game.shot(`riftdef-wave-${profile.name}`, `${where}: 첫 물결이 탑으로 온다`);
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 균열 설치 (Docs/RiftDefense.md D2)
// Inside a run before the challenge with stone and a turret: the column's [놓기] puts them on the floor ahead (the
// mouse on a PC, a finger on a phone); after [도전] they stay and the column says so; the run's end takes them.
async function riftbuild(browser) {
  note('\n## 균열 설치 (PC, 휴대폰)\n');
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const where = profile === Profiles.pc ? 'PC' : '휴대폰';
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('xp 21300; equip void_sword void_helmet void_armor void_boots; heal; scene riftbuild');
    await game.wait(1200);
    const start = await game.state();
    check(start.riftInside && start.riftPlaced === 0, `${where}: 균열 안, 준비 중 (${start.rift})`);
    const texts = await game.allText();
    check(/도전 뒤에는 거둘 수 없다/.test(texts), `${where}: [놓기] 줄에 "도전 뒤에는 거둘 수 없다"`);
    // On PC the aim follows the mouse, which sits over the column on the right: hold it up, toward the free tile
    // the scene stands the player before (not the tower's keep).
    await game.send('face 0 1');
    check(await game.press('riftPlacestone'), `${where}: [놓기: 돌] 단추`);
    const placed = await game.until(s => s.riftPlaced === 1, 3000);
    check(!!placed, `${where}: 돌을 놓으면 균열의 설치물 1 (${placed && placed.riftPlaced})`);
    await game.shot(`riftbuild-placed-${profile.name}`, `${where}: 균열 바닥에 놓은 돌`);
    check(await game.press('riftChallenge'), `${where}: [도전]`);
    const on = await game.until(s => s.rift && !/Prep/.test(s.rift), 3000);
    check(!!on && on.riftPlaced === 1, `${where}: 도전 뒤에도 놓은 것은 남는다 (${on && on.riftPlaced})`);
    await game.send('face off');
    const after = await game.allText();
    check(/놓은 것은 끝나면 사라진다|끝나면 사라진다/.test(after), `${where}: 도전 뒤 줄은 "끝나면 사라진다"`);
    // D8: after the challenge the party has the stage's puts for each player (1단계 한 사람 15), and the row says so.
    check(on && on.riftPutsLeft > 0 && new RegExp(`더 놓기 ${on.riftPutsLeft}개`).test(after), `${where}: 도전 뒤 줄에 남은 몫 "더 놓기 ${on && on.riftPutsLeft}개"`);
    await game.shot(`riftbuild-puts-${profile.name}`, `${where}: 도전 뒤 [놓기] 줄의 남은 몫`);
    await game.context.close();
  }
}

// D4 (Docs/RiftDefense.md): the new machines round the tower of a level 50 rift, challenged: the mortar lobs shells over
// the walls (shells fall), the turrets of each tier shoot (ammo falls), the repair pillar mends the tower on the
// generator's power. Then the four shapes, each laid from its seed, with the level's look (50: Crystal).
async function riftmachines(browser) {
  note('\n## 균열 새 기계와 맵 모양 (PC, 휴대폰)\n');
  for (const profile of [Profiles.pc, Profiles.phone]) {
    const where = profile === Profiles.pc ? 'PC' : '휴대폰';
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('xp 21300; equip void_sword void_helmet void_armor void_boots; heal; scene riftmachines');
    await game.wait(1000);
    const start = await game.state();
    check(start.riftInside && start.riftPlaced >= 6, `${where}: 균열 안에 새 기계들 (${start.riftPlaced}, ${start.rift})`);
    await game.shot(`riftmachines-laid-${profile.name}`, `${where}: 탑 둘레의 박격포·포탑 세 등급·수리 기둥`);
    const shot = await game.until(s => s.riftShells < start.riftShells, 20000);
    check(!!shot, `${where}: 박격포가 포탄을 쏜다 (${start.riftShells} → ${shot && shot.riftShells})`);
    await game.shot(`riftmachines-shell-${profile.name}`, `${where}: 포탄 궤적과 착탄 불꽃, 수리 빔`);
    const fired = await game.until(s => s.riftAmmo < start.riftAmmo, 15000);
    check(!!fired, `${where}: 포탑들이 쏜다 (${start.riftAmmo} → ${fired && fired.riftAmmo})`);
    await game.context.close();
  }
  // Each shape in its own new game: a rift's pocket stays taken until its run ends.
  for (const [scene, shape] of [['riftcross', 'Cross'], ['riftcanyon', 'Canyon'], ['riftislands', 'Islands'], ['riftring', 'Ring']]) {
    const game = await open(browser, run, Profiles.pc, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send(`xp 21300; heal; scene ${scene}`);
    await game.wait(1200);
    const s = await game.state();
    check(s.riftInside && s.riftShape === shape && s.riftBiome === 'Crystal', `${scene}: ${shape} 모양, 50레벨은 수정 모습 (${s.riftShape}, ${s.riftBiome})`);
    await game.shot(`riftshape-${shape.toLowerCase()}`, `${shape} 모양 균열 탑 둘레`);
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 저장과 불러오기, 내보내기·가져오기 (7·38·49·50단계)
async function save(browser) {
  note('\n## 저장, 새로 고침, 내보내기·가져오기 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  check(await game.startSolo('savetest'), '새 캐릭터 savetest');
  await game.wait(1200);
  // Hiding the tab saves the game (index.html → GameRoot.PageHidden, 2026-11-26: a phone's browser may drop a hidden
  // tab). Once more at once writes nothing more (at most once every 5 seconds), and the game goes on.
  await game.wait(5200);
  const hide = () => game.page.evaluate(() => {
    Object.defineProperty(document, 'visibilityState', { value: 'hidden', configurable: true });
    document.dispatchEvent(new Event('visibilitychange'));
    Object.defineProperty(document, 'visibilityState', { value: 'visible', configurable: true });
  });
  const leaveBefore = (await game.state()).leaveSaves;
  await hide();
  await game.wait(300);
  const leaveAfter = await game.state();
  await hide();
  await game.wait(300);
  const leaveAgain = await game.state();
  check(leaveAfter.leaveSaves === leaveBefore + 1 && leaveAgain.leaveSaves === leaveAfter.leaveSaves && leaveAgain.playing,
    `탭을 숨기면 저장하고 게임은 이어진다, 바로 또 숨기면 다시 쓰지 않는다 (${leaveBefore} → ${leaveAfter.leaveSaves} → ${leaveAgain.leaveSaves})`);
  await clearRoom(game, 3, 2);
  await game.send('build Wall 2 0; give stone 7; xp 400; goto biome Mushroom');
  await game.wait(1500);
  await game.send('goto biome Ice');
  await game.wait(1500);
  await game.send('goto spawn');
  await game.wait(1000);
  const level = (await game.state()).level;
  await leaveGame(game);
  await game.until(s => !s.playing, 8000);
  // The menu remembers the character's classes (2026-11-09) instead of asking again: on the world list once the
  // character is picked from the list (T3; on the [게임 시작] page from 2026-11-11). The list shows its time and day.
  await menuPage(game, '게임 시작');
  await game.wait(300);
  const row = ((await game.title()).characters || []).find(r => r.startsWith('savetest|')) || '';
  check(/\|Lv \d+\|.+ · 오늘\|/.test(row), `캐릭터 목록에 savetest의 레벨·플레이 시간·오늘 (${row})`);
  await game.press('savetest');
  await game.wait(300);
  await game.shot('menu-saved', '나간 뒤 savetest의 월드 목록(이어하기)');
  const menuText = await game.allText();
  check(/savetest의 클래스: 기사 \+ 화염술사/.test(menuText), '메뉴가 저장된 캐릭터의 클래스를 보인다(savetest의 클래스: 기사 + 화염술사)');
  check((await game.find(/^\[[ \d]\] /)).length === 0, '저장된 캐릭터는 메뉴에서 클래스 단추가 없다(게임 안에서 바꾼다)');
  await game.startSolo('savetest', true);
  await game.wait(1500);
  let inv = await game.inventory();
  let s = await game.state();
  check(s.level === level && count(inv, 'stone') >= 7, `다시 들어오면 레벨과 가방이 그대로 (Lv ${s.level}, 돌 ${count(inv, 'stone')})`);
  check((await game.look(2, 0)).tile === 'Wall', '세운 벽이 그대로');
  await game.page.keyboard.press('m');
  await game.wait(600);
  await game.shot('map-saved', '다시 들어온 뒤 지도(가 본 곳)');
  await game.page.keyboard.press('m');
  await game.until(r => !r.map, 2000);
  await leaveGame(game);
  await game.until(r => !r.playing, 8000);

  // A reload keeps it (IndexedDB).
  await game.page.reload();
  await game.page.waitForFunction(() => !!window.unityInstance, null, { timeout: 240000 });
  await game.wait(2500);
  await game.send('probe on');
  await game.startSolo('savetest', true);
  await game.wait(1200);
  s = await game.state();
  check(s.level === level, `새로 고쳐도 이어진다 (Lv ${s.level})`);
  await leaveGame(game);
  await game.until(r => !r.playing, 8000);

  // Every save out as a file, into a fresh browser.
  await menuPage(game, '저장 데이터');
  const [download] = await Promise.all([game.page.waitForEvent('download', { timeout: 15000 }).catch(() => null), game.press('전부 내보내기')]);
  check(!!download, '[전부 내보내기]가 파일을 내려받는다');
  // Cloud saves (2026-11-09): the account is checked by Unity's rules before anything goes out.
  check(await game.press('올리기'), '저장 데이터 칸에 클라우드 저장 [올리기]·[받기]·[계정 만들기]');
  await game.wait(600);
  check((await game.allText()).includes('아이디는 3~20자'), '아이디 없이 [올리기]를 누르면 아이디 규칙을 알려 준다');
  // The fields take what is typed through the page's own text box on a PC (2026-11-26): Korean in the name gets the
  // name's rule, a name and a short password the password's.
  if (await game.typeInto('아이디 칸', '한글이름')) {
    await game.press('올리기');
    await game.wait(500);
    check((await game.allText()).includes('아이디에는 영문'), '아이디 칸에 한글이 들어간다(영문만 쓰라는 알림)');
    await game.typeInto('아이디 칸', 'tester');
    await game.typeInto('비밀번호 칸', 'abc');
    await game.press('올리기');
    await game.wait(500);
    check((await game.allText()).includes('비밀번호는 8~30자'), '아이디·비밀번호 칸에 적은 것이 들어간다(비밀번호 길이 알림)');
  } else check(false, '저장 데이터 칸에 [아이디 칸]');
  await game.shot('cloud-save', '저장 데이터 칸의 클라우드 저장');
  if (!download) return game.context.close();
  const file = path.join(out, 'saves.bundle');
  await download.saveAs(file);
  note(`  - 내려받은 파일: ${download.suggestedFilename()} (${fs.statSync(file).size}바이트)`);
  await game.context.close();

  const other = await open(browser, run, Profiles.pc, url);
  await menuPage(other, '저장 데이터');
  await other.press('가져오기');
  await other.wait(800);
  const input = await other.page.$('input[type=file]');
  check(!!input, '웹에서 [가져오기]가 파일 고르기 상자를 띄운다');
  await other.shot('import-box', '파일 고르기 상자');
  if (input) {
    await input.setInputFiles(file);
    await other.wait(2500);
    await other.shot('imported', '가져온 뒤 저장 데이터 목록');
    await other.press(/^덮어쓰고 가져오기/, null, { quiet: true });
    await other.startSolo('savetest', true);
    await other.wait(1200);
    const back = await other.state();
    check(back.level === level && (await other.look(2, 0)).tile === 'Wall', `다른 브라우저에 가져오면 캐릭터와 월드가 이어진다 (Lv ${back.level})`);
  }
  await other.context.close();
}

// ---------------------------------------------------------------- 화면 크기마다 배치 (14·15·16·25·46단계, 4번)
async function layout(browser) {
  for (const name of ['pc-small', 'phone-small', 'phone-wide-small']) {
    const profile = Profiles[name];
    const { width, height } = profile.context.viewport;
    note(`\n## 화면 배치 ${name} ${width}×${height}\n`);
    const game = await open(browser, run, profile, url);
    await game.shot('menu', '시작 화면');
    const first = (await game.buttons()).filter(b => !b.shown || b.rect[1] < 0 || b.rect[1] + b.rect[3] > b.screen.height + 0.5);
    check(first.length === 0, `시작 화면의 단추가 모두 화면 안에 (${first.map(b => b.label).join(', ') || '모두'})`);
    // The world list (T3) keeps [혼자 하기] at its foot, in view however short the screen.
    await game.toWorldList();
    await game.shot('menu-play', '월드 목록');
    const solo = (await game.buttons()).find(b => b.label === '혼자 하기');
    check(solo && solo.shown && solo.rect[1] + solo.rect[3] <= solo.screen.height, '월드 목록의 [혼자 하기]가 처음부터 화면 안에 보인다');
    const rowsOut = (await game.buttons()).filter(b => b.shown && (b.rect[0] < -0.5 || b.rect[0] + b.rect[2] > b.screen.width + 0.5));
    check(rowsOut.length === 0, `월드 목록이 옆으로 넘치지 않는다 (${rowsOut.map(b => b.label).join(', ') || '모두 안'})`);
    await menuPage(game, '설정');
    await game.shot('menu-settings', '설정 화면');
    const wide = (await game.buttons()).filter(b => b.shown && (b.rect[0] < -0.5 || b.rect[0] + b.rect[2] > b.screen.width + 0.5));
    check(wide.length === 0, `설정 단추가 옆으로 넘치지 않는다 (${wide.map(b => b.label).join(', ') || '모두 안'})`);
    if (game.touch) {
      await game.startThroughMenu();
      await game.wait(800);
      await game.page.touchscreen.tap(width / 2, height / 3);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('drop item iron_sword; drop rune; drop potion healing_potion; drop material stone');
    await game.wait(1500);
    await game.shot('game', '게임 화면(HUD, 획득 줄, 스킬·퀵슬롯)');
    const inside = (await game.buttons()).filter(b => /^(skill|potion|quick)/.test(b.label));
    const out = inside.filter(b => b.rect[0] < 0 || b.rect[1] < 0 || b.rect[0] + b.rect[2] > b.screen.width + 0.5 || b.rect[1] + b.rect[3] > b.screen.height + 0.5);
    check(out.length === 0, `스킬 칸·물약·퀵슬롯이 화면 안에 (${out.map(b => b.label).join(', ') || '모두'})`);
    if (game.touch) {
      // A notched phone (a phone's own build keeps to Screen.safeArea, 2026-11-26), stood in here: every button lies in
      // the safe area, the world still fills the screen, and the bag keeps to it too.
      const [l, t, r, btm] = width > height ? [44, 0, 44, 20] : [0, 44, 0, 30];
      await game.send(`inset ${l} ${t} ${r} ${btm}`);
      await game.wait(700);
      const outsideSafe = async () => (await game.buttons()).filter(b => b.shown
        && (b.rect[0] < l - 0.5 || b.rect[1] < t - 0.5 || b.rect[0] + b.rect[2] > b.screen.width - r + 0.5 || b.rect[1] + b.rect[3] > b.screen.height - btm + 0.5));
      let away = await outsideSafe();
      check(away.length === 0, `안전 영역(${l}·${t}·${r}·${btm}점)을 두면 HUD 단추가 모두 그 안에 (${away.map(b => b.label).slice(0, 5).join(', ') || '모두'})`);
      await game.shot('game-safearea', '노치 휴대폰처럼 안전 영역을 둔 게임 화면');
      await bagTab(game, '장비');
      await game.wait(400);
      away = await outsideSafe();
      check(away.length === 0, `안전 영역을 두면 가방 단추도 그 안에 (${away.map(b => b.label).slice(0, 5).join(', ') || '모두'})`);
      await game.shot('bag-safearea', '안전 영역을 둔 가방');
      await closeBag(game);
      await game.send('inset off');
      await game.wait(300);
    }
    for (const tab of ['장비', '재료·제작', '스킬', '특성', '캐릭터', '일지']) {
      await bagTab(game, tab);
      await game.wait(300);
      const shown = (await game.buttons()).filter(b => b.shown);
      const outside = shown.filter(b => b.rect[0] < -0.5 || b.rect[0] + b.rect[2] > b.screen.width + 0.5);
      check(outside.length === 0, `가방 [${tab}]의 단추가 옆으로 넘치지 않는다 (${outside.map(b => b.label).slice(0, 4).join(', ') || '모두 안'})`);
      await game.shot(`bag-${tab}`, `가방 [${tab}]`);
    }
    await closeBag(game);
    await game.send('equip void_sword void_helmet void_armor void_boots; goto boss cave_warden');
    await game.wait(3000);
    await game.shot('boss', '보스 체력 막대와 이름');
    await game.send('goto spawn');
    await game.wait(500);
    if (game.touch) await game.press('지도');
    else await game.page.keyboard.press('m');
    await game.wait(600);
    await game.shot('map', '전체 지도');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 휴대폰 터치로 (4·5·6·27·34번·단계)
async function touch(browser) {
  for (const name of ['phone', 'phone-wide']) {
    const profile = Profiles[name];
    const { width, height } = profile.context.viewport;
    note(`\n## 휴대폰 터치 ${name} ${width}×${height}\n`);
    const game = await open(browser, run, profile, url);
    check(await game.startThroughMenu(), '[게임 시작] → 캐릭터 → 월드 → [혼자 하기]를 탭한다');
    check(!!(await game.until(s => s.playing, 25000)), '탭으로 게임이 시작된다');
    await game.page.touchscreen.tap(width / 2, height / 3);
    await game.wait(800);
    // A new character has no class (picked in the game, 2026-11-09): the two the skill buttons below are tried with.
    await game.send('classes warrior,fire_mage');
    await game.send('goto biome Cave');
    await clearRoom(game, 3, 2);

    // Map by tapping the minimap; no attack while it is open.
    await game.press('지도');
    check((await game.state()).map, '미니맵을 탭하면 전체 지도');
    await game.press('지도 닫기');
    check(!(await game.state()).map, '다시 탭하면 닫힌다');

    // Quick slot 2 by a tap.
    await game.press('quick 1');
    check((await game.state()).weapon === 'copper_pickaxe', '퀵슬롯 2를 탭하면 곡괭이');
    await game.press('quick 0');

    // The potion button.
    await game.send('hurt 40');
    await game.wait(300);
    const hurt = await game.state();
    await game.press('potion');
    await game.wait(2500);
    check((await game.state()).health > hurt.health + 20, '물약 단추를 탭하면 마신다');

    // The bag: tabs, placing a torch, equipping.
    await game.send('face 1 0; drop item iron_sword; xp 400');
    await game.wait(1500);
    await game.press('가방');
    check((await game.state()).bag, '[가방]을 탭하면 가방');
    await game.press('재료·제작');
    await game.press('놓기', '횃불');
    check((await game.look(1, 0)).tile === 'Torch', '가방의 [놓기]를 탭해 횃불');
    await game.press('장비');
    await pick(game, /철 검/);
    await game.press('장착', '철 검');
    check((await game.state()).weapon === 'iron_sword', '[장착]을 탭해 철 검');
    await game.shot('bag', '가방 [장비]');
    // Can a finger drag the list down? Many things make it long.
    await game.send('give stone 5; give copper_ore 5; give iron_ore 5; give slime_gel 5; give iron_bar 5; give mushroom 5; give fire_pepper 5; give egg 5; give milk 5');
    // Fourteen squares fit a phone held upright without scrolling (U6's grid is denser than the old rows): more.
    await game.send('give mithril_ore 5; give mithril_bar 5; give ice_crystal 5; give obsidian_ore 5; give glow_spore 5; give void_ore 5; give essence 5; give iron_gear 5; give copper_wire 5; give glow_cap 5; give frost_berry 5; give cave_minnow 5');
    // The bag's one grid (U6) holds them all, under the hero: long enough to drag.
    await game.press('장비');
    await game.wait(500);
    // The first square showing, by its name and height: a drag that scrolls moves it.
    const firstRow = async () => {
      const shown = (await game.buttons()).filter(b => b.shown && (b.row || '').startsWith('소지품'));
      return shown.length ? `${shown[0].label.slice(0, 10)}@${Math.round(shown[0].cy)}` : '';
    };
    const before = await firstRow();
    const box = await game.canvas();
    const list = (await game.buttons()).filter(b => b.shown && (b.row || '').startsWith('소지품'));
    if (list.length > 0) await game.drag(list[0].cx, list[0].cy + 20, 0, -box.height * 0.25, 200);
    await game.wait(500);
    const after = await firstRow();
    check(before !== '' && after !== before, `가방 목록을 손가락으로 끌어 내릴 수 있다 (첫 줄 ${before} → ${after})`);
    await game.shot('bag-dragged', '목록을 끈 뒤');
    await game.press('가방');

    // A machine's switch by a tap.
    await game.send('build Drill 0 -1 3; face 0 -1');
    await game.wait(800);
    check(await game.press('끄기'), '기계 위 [끄기]를 탭한다');
    check((await game.look(0, -1)).machine.enabled === false, '탭으로 기계가 꺼진다');
    await game.shot('switch', '기계 끄기 단추');

    // Skills by the buttons (every skill taught, so there is a second one).
    await game.send('teach; heal');
    const full = await game.state();
    await game.press('skill 1');
    await game.wait(500);
    check((await game.state()).mana < full.mana, '둘째 스킬 단추를 탭한다');
    // A skill button alone aims at the nearest foe (2026-11-11, Docs/WebDemo.md 터치): a slime above, the stick untouched.
    // Outside the places (monsters are kept out of them), with the second skill (an aimed one, not a buff).
    // The skill was just used above: its cooldown (over 12 seconds) runs out first. The slime is held where it is put:
    // a slime's pounce (monster_attacks.csv) lands right on the player, where no way is "toward it".
    await game.wait(16000);
    await game.send('goto wild; face off; heal; mana 100; clear; monsters hold; spawn slime 0 3 5000');
    await game.wait(1500);
    await game.press('skill 1');
    await game.wait(600);
    // The aim the press sent (the host's facing is the client's again by the next input).
    const aimed = ((await game.state()).skillAim || '0,0').split(',').map(Number);
    check(aimed[1] > 0.6, `스틱 없이 스킬 단추만 탭해도 가장 가까운 적(위쪽)으로 쓴다 (조준 ${aimed.join(',')})`);
    await game.shot('touch-autoaim', '스틱 없이 쓴 스킬');
    await game.send('monsters go');
    await game.context.close();
  }
}


// ---------------------------------------------------------------- 궁수·소환사·전격술사 스킬, 스킬 아이콘 (74단계)
async function skills(browser) {
  note('\n## 궁수·소환사·전격술사의 스킬 열하나 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto biome Cave');
  await clearRoom(game, 6, 4);
  for (const [cls, name] of [['archer', '궁수'], ['summoner', '소환사'], ['storm_caller', '전격술사']]) {
    await game.send(`classes ${cls}; xp 21300; teach 2; heal; clear`);
    await game.wait(800);
    let inv = await game.inventory();
    check(inv.classes === cls && inv.skills.split(',').length === 8, `${name}: 배운 스킬 여덟이 칸에 (${inv.skills})`);
    // Every skill of the class once, the ninth to the eleventh swapped in by turns.
    const used = [], tried = [];
    for (const order of EverySkill) {
      await game.send(`classes ${cls} ${order}; teach 2`);
      await game.wait(600);
      inv = await game.inventory();
      for (const [slot, id] of inv.skills.split(',').entries()) {
        if (!id || tried.includes(id)) continue;
        tried.push(id);
        await game.send('heal; mana 100; clear; spawn slime 3 0 5000; spawn slime 2 2 5000; spawn slime -3 1 5000');
        await game.wait(300);
        const before = (await game.state()).mana;
        await game.send(`face 1 0; skill ${slot}`);
        await game.wait(700);
        if ((await game.state()).mana < before) used.push(id);
        await game.shot(`skill-${cls}-${id}`, `${name}: ${id}`);
      }
    }
    check(used.length === 11, `${name}: 스킬 열하나가 모두 나간다 (${used.length}개, 안 나간 것 ${tried.filter(id => !used.includes(id)).join(', ') || '없음'})`);
  }
  await game.send('face off; bag 스킬');
  await game.wait(800);
  await game.shot('skills-icons', '[스킬] 탭의 스킬 아이콘');
  await game.send('bag off');
  await game.context.close();
}

// ---------------------------------------------------------------- 안내 문구 처음 한 번 (2026-12-14, Docs/HintText.md 안 B)
// A goal's how-to shows the first time, in the device's words; a window's how-to is written out the first time the
// window opens and folds to [?] after; the journal's help is folded; [안내 다시 보기] (hints forget) brings them back.
async function hints(browser) {
  for (const profile of [Profiles.pc, Profiles['phone-wide']]) {
    note(`\n## 안내 문구 처음 한 번 (${profile.name})\n`);
    const game = await open(browser, run, profile, url);
    check(await game.startSolo(), `${profile.name}: 혼자 하기가 시작된다`);
    await game.wait(1500);
    const hud = ((await game.texts()).hud || []).join(' | ');
    const how = profile.touch ? '공격 스틱' : '2로 곡괭이';
    check(hud.includes(how), `${profile.name}: 처음 나온 목표에 기기에 맞는 하는 법 "${how}" (${(hud.match(/목표 2[^|]*/) || [''])[0]})`);
    check(!/PC는|휴대폰은/.test(hud), `${profile.name}: 목표 힌트에 두 기기의 조작이 섞이지 않는다`);
    check(!/^부탁:/m.test(((await game.texts()).hud || []).join('\n')), `${profile.name}: 따라가지 않는 부탁은 목표 상자에 없다`);
    await game.shot(`hints-goal-${profile.name}`, '처음 목표와 하는 법');

    await bagTab(game, '특성');
    await game.wait(800);
    check(((await game.texts()).hints || []).includes('passives'), `${profile.name}: 특성 화면을 처음 열면 하는 법이 펼쳐져 있다`);
    await game.shot(`hints-window-first-${profile.name}`, '처음 연 특성 화면');
    await closeBag(game);
    await game.wait(400);
    await bagTab(game, '특성');
    await game.wait(800);
    check(!((await game.texts()).hints || []).includes('passives') && (await game.find('도움말 passives')).length > 0, `${profile.name}: 다시 열면 접혀 있고 [?]만 있다`);
    await game.shot(`hints-window-again-${profile.name}`, '다시 연 특성 화면([?])');
    check(await game.press('도움말 passives'), `${profile.name}: [?]를 누른다`);
    await game.wait(300);
    check(((await game.texts()).hints || []).includes('passives'), `${profile.name}: [?]를 누르면 다시 펼쳐진다`);
    await closeBag(game);
    await game.wait(400);

    await bagTab(game, '일지');
    await game.wait(800);
    check((await game.find(/^도움말 보기/)).length > 0, `${profile.name}: 일지의 도움말은 [도움말 보기]로 접혀 있다`);
    await closeBag(game);
    await game.send('hints forget');
    await game.wait(300);
    await bagTab(game, '특성');
    await game.wait(800);
    check(((await game.texts()).hints || []).includes('passives'), `${profile.name}: [안내 다시 보기] 뒤에는 다시 처음처럼 펼쳐진다`);
    await closeBag(game);
    // An alert's how-to tail (Hints.Tail): there the first time, gone the second, back after [안내 다시 보기], always
    // with 모두 and never with 끄기. A map scrap says where a place is each time, and "(지도에 표시)" once.
    await game.send('hints forget; hints once; monsters hold; potion map_scrap 5');
    const readScrap = async () => {
      // The banner before it has to be gone, or this one waits behind it.
      await game.until(t => !t.banner, 15000, game.texts);
      // A scrap has five seconds before the next (consumables.csv).
      await game.wait(5500);
      await game.send('drink map_scrap');
      const shown = await game.until(t => has(t.banner, '지도 조각'), 5000, game.texts);
      return shown ? shown.banner : '';
    };
    const tail = '(지도에 표시)';
    const first = await readScrap();
    check(first.includes(tail), `${profile.name}: 처음 뜬 알림에는 하는 법이 붙는다 ("${first}")`);
    await game.shot(`hints-alert-first-${profile.name}`, '처음 뜬 알림(뒤에 하는 법)');
    const second = await readScrap();
    check(/칸$/.test(second), `${profile.name}: 두 번째부터는 앞말만 나온다 ("${second}")`);
    await game.shot(`hints-alert-again-${profile.name}`, '다시 뜬 알림(앞말만)');
    await game.send('hints all');
    const all = await readScrap();
    check(all.includes(tail), `${profile.name}: [안내 문구: 모두]면 늘 붙는다 ("${all}")`);
    await game.send('hints forget; hints off');
    const off = await readScrap();
    check(/칸$/.test(off), `${profile.name}: [안내 문구: 끄기]면 처음에도 안 붙는다 ("${off}")`);
    await game.send('hints forget; hints once');
    const again = await readScrap();
    check(again.includes(tail), `${profile.name}: [안내 다시 보기] 뒤에는 한 번 더 붙는다 ("${again}")`);
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 알림과 월드 단추 (2026-12-27)
// An alert's words are never under a button over the world ([○○와 말하기], [균열], [웨이포인트]): the banner keeps off
// them, the HUD's columns and the player (Ui.OffButtons), and so does a dungeon's name card. Read all the while it shows.
async function alertroom(browser) {
  for (const name of ['pc', 'phone', 'phone-wide']) {
    const profile = Profiles[name];
    note(`\n## 알림과 월드 단추 (${name})\n`);
    const game = await open(browser, run, profile, url);
    check(await game.startSolo(), `${name}: 혼자 하기가 시작된다`);
    await game.wait(1500);
    await game.send('monsters hold; potion map_scrap 3');
    const watch = async (key, start, photo, about) => {
      let shown = 0, buttons = 0, at = '';
      const covered = new Set(), tops = new Set();
      await start();
      for (let i = 0; i < 14; i++) {
        const ui = (await game.state()).ui;
        const rect = ui[key];
        if (rect && rect[2] > 0) {
          shown++;
          buttons = Math.max(buttons, ui.worldButtons.length);
          tops.add(Math.round(rect[1]));
          at = rect.map(Math.round).join(',');
          // A dungeon's card is as wide as the screen, over the HUD: only its words' own middle matters there.
          const over = key === 'banner' ? [...ui.pressable, [ui.player[0] - 12, ui.player[1] - 20, 24, 30]] : ui.worldButtons;
          for (const b of over) if (overlapping(rect, b)) covered.add(`${rect.map(Math.round)} / ${b.map(Math.round)}`);
          if (shown === 1) await game.shot(photo, about); // At once: it is gone in a few looks.
        }
        await game.wait(120);
      }
      return { shown, buttons, at, covered: [...covered], tops: [...tops] };
    };
    const line = r => `본 횟수 ${r.shown}, 단추 ${r.buttons}, 자리 ${r.at}, 겹침 ${r.covered.join(' | ') || '없음'}`;
    const banner = await watch('banner', () => game.send('drink map_scrap'), `alertroom-banner-${name}`, '단추 곁의 알림');
    // The first look may come before the buttons of that spot were ever drawn: one frame, not a covered alert.
    check(banner.shown > 1 && banner.buttons > 0 && banner.covered.length === 0, `${name}: 알림이 단추·터치 조작·플레이어와 겹치지 않는다 (${line(banner)})`);
    check(banner.tops.length <= 2, `${name}: 알림이 떠 있는 동안 왔다 갔다 하지 않는다 (${banner.tops.join('→')})`);
    await game.send('clear; goto gate abandoned_mine');
    await game.wait(1500);
    const card = await watch('dungeonCard', () => game.send('dungeon enter'), `alertroom-dungeon-${name}`, '던전에 들어갈 때의 이름 카드');
    check(card.shown > 0 && card.covered.length === 0, `${name}: 던전 이름 카드를 단추가 가리지 않는다 (${line(card)})`);
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 스킬의 이펙트, 때마다 (2026-11-21, Docs/SkillEffects.md)
// Every skill of the first five classes (eleven each) cast at slimes, with a picture of each phase of its effect: the gathering before the blow,
// the blow, and what is left to thin out. "fxhold <seconds>" stops effects at that age so the picture catches the
// phase; a projectile's flight is caught by stopping the host a moment after the cast ("speed 0"). The old look (feel
// skillfx off) is pictured once for each class's first skill, for setting side by side. Then a few on a phone held
// upright, where an area must still fit the narrow screen.
const SkillKinds = {
  shield_bash: 'nova', block_stance: 'buff', taunt: 'nova', charge: 'dash', guardian_oath: 'buff', whirlwind: 'nova',
  counter_strike: 'nova', iron_skin: 'buff', shield_throw: 'nova', war_cry: 'buff', ground_slam: 'nova',
  fireball: 'shot', flame_brand: 'buff', fire_ring: 'nova', burning_ground: 'zone', ignite: 'nova', meteor: 'shot',
  flame_burst: 'shot', flame_shield: 'buff', fire_pillar: 'zone', combustion: 'nova', inferno: 'nova',
  volley: 'shot', hunters_mark: 'nova', gale_step: 'dash', power_shot: 'shot', trap: 'nova', eagle_eye: 'buff',
  explosive_arrow: 'shot', piercing_arrow: 'shot', hunting_hawk: 'summon', sniper_stance: 'buff', arrow_rain: 'zone',
  spirits: 'summon', spirit_pact: 'buff', life_spring: 'heal', beast_call: 'summon', spirit_horde: 'summon', spirit_blast: 'nova',
  phantom_call: 'summon', swap: 'nova', guardian: 'summon', wild: 'buff', command: 'nova',
  chain_lightning: 'shot', static_charge: 'buff', lightning_leap: 'dash', thunderclap: 'nova', overload: 'nova', ball_lightning: 'shot',
  storm_mantle: 'buff', current_chain: 'nova', lightning_rod: 'zone', static_field: 'buff', thunderfall: 'zone',
};

// The orders that put every skill of a class in a slot once: the usual eight, then the ninth to the eleventh by turns
// in the first slot. A place that is no active skill (a passive, a form's own skill) leaves the usual kit.
const EverySkill = ['0,1,2,3,4,5,6,7', '8,0,1,2,3,4,5,6', '9,0,1,2,3,4,5,6', '10,0,1,2,3,4,5,6'];

// The state asked again and again (every 50 ms or so) until it passes the test; the last one asked when it never does.
// The headless browser draws up to a second behind the host while it records, so these checks wait for what they look
// for instead of sleeping a fixed time.
async function pollState(game, test, ms = 3000) {
  const deadline = Date.now() + ms;
  let last = await game.state();
  while (!test(last) && Date.now() < deadline) {
    await game.wait(50);
    last = await game.state();
  }
  return last;
}

// The most a count reaches over a while: a buff's quiet cue pulses, and is down to a piece or two between pulses.
async function mostOver(game, field, ms) {
  const deadline = Date.now() + ms;
  let most = 0;
  while (Date.now() < deadline) {
    most = Math.max(most, (await game.state())[field] || 0);
    await game.wait(50);
  }
  return most;
}

async function castSkillFx(game, cls, name, id, slot, withOld, spiritsSlot) {
  const kind = SkillKinds[id];
  const far = kind === 'shot';
  // Slimes sturdy enough to stay for the pictures: near for an area, far enough for a projectile to be caught in flight
  // (two more within the chain's reach of the first).
  const slimes = far ? 'spawn slime 6.5 0 5000; spawn slime 7 1.6 5000; spawn slime 6 -1.6 5000' : 'spawn slime 1.6 0 5000; spawn slime -1.2 1.2 5000; spawn slime 0.4 -1.6 5000';
  // teach clears the cooldowns; the spirits called before stay for the pact's lines.
  const ready = `fxhold off; speed 1; teach 2; heal; mana 100; clear; ${slimes}; face 1 0`;
  if (withOld) {
    await game.send(`${ready}; feel skillfx off`);
    await game.wait(350);
    await game.send(`skill ${slot}`);
    if (far) await pollState(game, s => s.projectiles > 0, 2000);
    await game.wait(far ? 150 : 120);
    await game.shot(`skillfx-${cls}-${id}-old`, `${name} ${id}: 예전 모습(feel skillfx off)`);
    await game.wait(900);
    await game.send('feel skillfx on');
  }
  await game.send(ready);
  await game.wait(350);
  if (id === 'spirit_pact' && spiritsSlot >= 0) {
    // Spirits first, so the pact has someone to bind: its lines run to them.
    await game.send(`skill ${spiritsSlot}`);
    await game.wait(1300);
    await game.send('mana 100');
  }
  const before = (await game.state()).mana;
  await game.send(`fxhold 0.06; skill ${slot}`);
  const cast = await pollState(game, s => s.skillFx > 0 && s.skillFxPieces > 0);
  check(cast.mana < before, `${name} ${id}: 스킬이 나간다`);
  check(cast.skillFx > 0 && cast.skillFxPieces > 0, `${name} ${id}: 이펙트가 그려진다 (효과 ${cast.skillFx}개, 조각 ${cast.skillFxPieces}개)`);
  await game.shot(`skillfx-${cls}-${id}-1`, `${name} ${id}: 모으기(0.06초)`);
  if (far) {
    // The projectile was let fly while the cast's effect was held: cast again and stop the host as soon as it is in
    // the air, then wait for the screen to show it in its skill's own look (not the plain orb or arrow).
    // A fast one can land before the stop arrives: up to three tries.
    let flying, drawn;
    for (let tries = 0; tries < 3 && !(drawn && drawn.skillShots > 0); tries++) {
      await game.send('fxhold off; speed 1');
      await game.wait(900);
      await game.send(ready);
      await game.wait(350);
      await game.send(`skill ${slot}`);
      flying = await pollState(game, s => s.projectiles > 0, 2000);
      await game.send('speed 0');
      drawn = await pollState(game, s => s.skillShots > 0, 1500);
    }
    check(flying.projectiles > 0, `${name} ${id}: 투사체가 날아간다 (${flying.projectiles}발)`);
    check(drawn.skillShots > 0, `${name} ${id}: 날아가는 투사체가 스킬의 모습으로 그려진다 (${drawn.skillShots}발, 조각 ${drawn.skillFxPieces}개)`);
    await game.shot(`skillfx-${cls}-${id}-2`, `${name} ${id}: 날아가는 중`);
    // Let it land: once the projectiles are gone, what is still drawn is the landing (an arrow's hit lasts a few
    // tenths of a second, so this looks at the most seen over a while rather than holding an age, 2026-11-21).
    // The landing, on a cast of its own let fly without stopping the host (stopped and let go, the slimes rush in
    // while it is held): once the projectiles are gone, what is still drawn is the landing.
    await game.send('fxhold off; speed 1');
    await game.wait(900);
    await game.send(ready);
    await game.wait(350);
    await game.send(`skill ${slot}`);
    await pollState(game, s => s.projectiles > 0, 2000);
    await pollState(game, s => s.projectiles === 0, 4000);
    const landedPieces = await mostOver(game, 'skillFxPieces', 1200);
    check(landedPieces > 0, `${name} ${id}: 닿은 곳에 이펙트가 그려진다 (조각 ${landedPieces}개)`);
    await game.send('fxhold 0.1');
    await game.shot(`skillfx-${cls}-${id}-3`, `${name} ${id}: 맞은 순간(0.1초)`);
    await game.send('fxhold 0.45');
    await game.wait(500);
    await game.shot(`skillfx-${cls}-${id}-4`, `${name} ${id}: 흩어짐(0.45초)`);
  } else {
    await game.send(`fxhold ${id === 'blade_storm' || id === 'inferno' || id === 'blizzard' ? 0.3 : 0.2}`);
    await game.wait(350);
    const impact = await pollState(game, s => s.skillFxPieces > 0);
    await game.shot(`skillfx-${cls}-${id}-2`, `${name} ${id}: 터지는 순간`);
    check(impact.skillFxPieces > 0, `${name} ${id}: 터지는 순간의 조각 (${impact.skillFxPieces}개)`);
    await game.send('fxhold 0.6');
    await game.wait(500);
    await game.shot(`skillfx-${cls}-${id}-3`, `${name} ${id}: 흩어짐(0.6초)`);
    if (kind === 'buff') {
      // The quiet cue while the buff runs: once the cast's effect is over, the most pieces over a pulse or so.
      await game.send('fxhold off');
      await pollState(game, s => s.skillFx === 0, 3000);
      const cue = await mostOver(game, 'skillFxPieces', 1000);
      check(cue > 0, `${name} ${id}: 버프가 도는 동안 표시가 남는다 (조각 최대 ${cue}개)`);
      await game.shot(`skillfx-${cls}-${id}-loop`, `${name} ${id}: 버프가 도는 동안`);
    }
  }
  await game.send('fxhold off; speed 1');
  const after = await pollState(game, s => s.skillFx <= 1, 4000);
  check(after.skillFx <= 1, `${name} ${id}: 이펙트가 오래 남지 않는다 (남은 효과 ${after.skillFx}개)`);
}

async function skillfx(browser) {
  note('\n## 스킬 쉰다섯 가지의 이펙트 (PC)\n');
  const classes = [['warrior', '기사'], ['fire_mage', '화염술사'], ['archer', '궁수'], ['summoner', '소환사'], ['storm_caller', '전격술사']];
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto wild');
  await clearRoom(game, 7, 5);
  let seen = 0;
  for (const [cls, name] of classes) {
    await game.send(`classes ${cls}; xp 21300; teach 2; heal; clear`);
    await game.wait(800);
    let inv = await game.inventory();
    check(inv.classes === cls && inv.skills.split(',').length === 8, `${name}: 배운 스킬 여덟이 칸에 (${inv.skills})`);
    const done = [];
    for (const order of EverySkill) {
      await game.send(`classes ${cls} ${order}; teach 2`);
      await game.wait(600);
      inv = await game.inventory();
      const slots = inv.skills.split(',');
      for (const [slot, id] of slots.entries()) {
        if (!id || done.includes(id)) continue;
        done.push(id);
        if (!SkillKinds[id]) {
          check(false, `${name} ${id}: 이펙트 시험에 없는 스킬`);
          continue;
        }
        await castSkillFx(game, cls, name, id, slot, seen % 11 === 0, slots.indexOf('spirits'));
        seen++;
        if (SkillKinds[id] === 'dash') {
          // A dash carries the player along: back to open ground.
          await game.send('goto wild');
          await clearRoom(game, 7, 5);
        }
      }
    }
  }
  check(seen === 55, `스킬 쉰다섯 가지를 모두 써 봤다 (${seen})`);
  await game.context.close();

  // A phone held upright: the widest areas and a projectile, by the same commands (the effect's size on a narrow screen
  // is what is looked at; tapping the skill buttons is the touch section's).
  note('\n## 스킬 이펙트 (휴대폰 세로)\n');
  const phone = await open(browser, run, Profiles.phone, url);
  check(await phone.startThroughMenu(), '[게임 시작] → 캐릭터 → 월드 → [혼자 하기]를 탭한다');
  check(!!(await phone.until(s => s.playing, 25000)), '탭으로 게임이 시작된다');
  const { width, height } = Profiles.phone.context.viewport;
  await phone.page.touchscreen.tap(width / 2, height / 3);
  await phone.wait(800);
  await phone.send('goto wild');
  await clearRoom(phone, 7, 5);
  for (const [cls, name, order] of [['warrior', '기사', '10,0,1,2,3,4,5,6'], ['fire_mage', '화염술사', '10,0,1,2,3,4,5,6'], ['storm_caller', '전격술사', '10,0,1,2,3,4,5,6']]) {
    await phone.send(`classes ${cls}; xp 21300; teach 2; heal; clear`);
    await phone.wait(600);
    await phone.send(`classes ${cls} ${order}; teach 2`);
    await phone.wait(600);
    const inv = await phone.inventory();
    // The class's last skill (its widest area) and its first.
    for (const slot of [0, 1]) {
      const id = inv.skills.split(',')[slot];
      const far = SkillKinds[id] === 'shot';
      await phone.send(`fxhold off; speed 1; teach 2; heal; mana 100; clear; spawn slime ${far ? 3.5 : 1.6} 0 5000; face 1 0`);
      await phone.wait(350);
      await phone.send(`fxhold ${far ? 0.1 : 0.22}; skill ${slot}`);
      if (far) await pollState(phone, s => s.projectiles > 0, 2000);
      if (far) await pollState(phone, s => s.projectiles === 0, 4000);
      await phone.wait(far ? 200 : 450);
      const state = await pollState(phone, s => s.skillFxPieces > 0);
      check(state.skillFxPieces > 0, `휴대폰 ${name} ${id}: 이펙트가 그려진다 (조각 ${state.skillFxPieces}개)`);
      await phone.shot(`skillfx-phone-${cls}-${id}`, `휴대폰 세로 ${name} ${id}`);
      await phone.send('fxhold off');
      await phone.wait(900);
    }
  }
  await phone.context.close();
}

// ---------------------------------------------------------------- 일반 몬스터의 공격 (monster_attacks.csv)

// The monsters that fight from monster_attacks.csv (2026-11-21, Docs/Combat.md 몬스터의 공격 시트), one attack at a time
// in the wild: "monsters hold" keeps them from starting anything themselves, "mob <id> use <attack>" starts the one
// asked for. Three pictures each: the warning (the host stopped in the middle of the telegraph), the blow (its effect
// held at 0.06 s) and what thins out (0.3 s). A mark that starts at the monster is not sent as a hazard: the screen
// makes it from the monster's state, so "mobMarksShown" counts it while the world's "mobHazards" is the host's own.
// [monster, name, attack, kind, how far to the right the monster stands, options]
// kind: mark (a warning that lands as a blow), rush (a path it runs), shot, blink, step (a blink to behind the player
// that goes straight into the next attack), bomb (it goes off and is gone), trap (marks that wait), call (a mend or a
// rally: it needs an ally). options: pool (the blow leaves something on the floor, which must show and then clear),
// buried (it is under the ground before: a mound, not a body), hits (standing still is hit), setup (commands first),
// then (the attack it goes straight into), poison, ally (who a call is for), warn (its reach is drawn on the ground:
// only the very big attacks, warn in monster_attacks.csv; the rest show only the monster's wind-up, Docs/MonsterWarnings.md).
const MobAttacks = [
  ['slime', '슬라임', 'pounce', 'mark', 3.2, { hits: true, warn: true }],
  ['slime', '슬라임', 'bite', 'mark', 1.1, { hits: true }],
  ['spore_shooter', '가시 버섯', 'spore_sac', 'mark', 5.5, { pool: true }],
  ['spore_shooter', '가시 버섯', 'thorn_fan', 'shot', 2.5],
  ['cave_beetle', '동굴 딱정벌레', 'ram', 'rush', 3],
  ['crystal_bat', '수정 박쥐', 'swoop', 'rush', 3],
  ['crystal_wisp', '수정 정령', 'prism', 'shot', 5],
  ['crystal_wisp', '수정 정령', 'ray', 'mark', 5, { hits: true, warn: true }],
  ['crystal_wisp', '수정 정령', 'shift', 'blink', 2],
  ['myconid', '버섯 병정', 'spore_smash', 'mark', 1.3, { hits: true }],
  ['glow_bat', '빛 박쥐', 'swoop', 'rush', 3, { pool: true }],
  ['ice_slime', '얼음 슬라임', 'pounce', 'mark', 3, { pool: true, warn: true }],
  ['ice_slime', '얼음 슬라임', 'bite', 'mark', 1.1],
  ['frost_wisp', '서리 정령', 'frost_ring', 'mark', 1.8, { hits: true, warn: true }],
  ['frost_wisp', '서리 정령', 'icicle', 'mark', 5],
  ['magma_slime', '용암 슬라임', 'eruption', 'mark', 3.2, { pool: true, warn: true }],
  ['magma_slime', '용암 슬라임', 'bite', 'mark', 1.1],
  ['fire_bat', '불 박쥐', 'swoop', 'rush', 3, { pool: true }],
  ['fire_bat', '불 박쥐', 'dive_bomb', 'bomb', 3, { setup: 'mob fire_bat low 0.2', warn: true }],
  ['void_wisp', '공허 정령', 'orb', 'shot', 5],
  ['void_wisp', '공허 정령', 'gravity_well', 'mark', 5, { warn: true }],
  ['void_wisp', '공허 정령', 'shift', 'blink', 2],
  ['abyss_stalker', '심연 추적자', 'shadow_step', 'step', 4, { then: 'cleave' }],
  ['abyss_stalker', '심연 추적자', 'cleave', 'mark', 1.3, { hits: true }],
  ['abyss_stalker', '심연 추적자', 'triple', 'rush', 3.5],
  ['lake_crab', '호수 게', 'claws', 'mark', 1.3, { hits: true }],
  ['lake_crab', '호수 게', 'mud_dive', 'mark', 6, { warn: true }],
  ['tide_wisp', '물살 정령', 'wave', 'mark', 4.5],
  ['tide_wisp', '물살 정령', 'mend', 'call', 4, { ally: 'lake_crab' }],
  ['sand_scorpion', '모래 전갈', 'ambush', 'mark', 2.5, { buried: true, hits: true, warn: true }],
  ['sand_scorpion', '모래 전갈', 'pincer', 'mark', 1.2, { then: 'sting' }],
  ['sand_scorpion', '모래 전갈', 'sting', 'mark', 1.8, { poison: true }],
  ['sand_worm', '모래 지렁이', 'sand_spit', 'mark', 5, { pool: true, buried: true }],
  ['sand_worm', '모래 지렁이', 'bite', 'mark', 5, { buried: true, warn: true }],
  ['demon_soldier', '마족 병사', 'spear', 'mark', 2, { hits: true }],
  ['demon_caster', '마족 주술사', 'rune_trap', 'trap', 5, { warn: true }],
  ['demon_caster', '마족 주술사', 'rally', 'call', 4, { ally: 'demon_soldier' }],
  ['demon_caster', '마족 주술사', 'fire_wall', 'mark', 3.5, { pool: true }],
];

async function mobAttack(game, [id, name, attack, kind, gap, options], prefix = 'monsterfx') {
  const opts = options || {};
  const tag = `${prefix}-${id}-${attack}`;
  await game.send(`fxhold off; speed 1; clear; heal; face 1 0`);
  await game.wait(700);
  await game.send(`spawn ${id} ${gap} 0 5000`);
  if (opts.ally) await game.send(`spawn ${opts.ally} ${gap - 1} 2 5000; mob ${opts.ally} hurt 0.5`);
  if (opts.setup) await game.send(opts.setup);
  await game.wait(300);
  if (opts.buried) {
    // Under the ground it is a mound, not a body (the screen may show it a moment after the host has it).
    const under = await pollState(game, st => st.mobBuried > 0 && st.mobMounds > 0, 2500);
    check(under.mobBuried > 0 && under.mobMounds > 0, `${name}: 땅속에 있을 때 흙무더기로 보인다 (땅속 ${under.mobBuried}마리, 무더기 ${under.mobMounds}개)`);
    await game.shot(`${tag}-0`, `${name}: 땅속(흙무더기)`);
  }
  const before = await game.state();
  await game.send(`mob ${id} use ${attack}`);
  // The warning: wait until the screen has it, then hold the world still for the picture.
  const laid = kind !== 'shot' && kind !== 'call';
  const marked = laid && !!opts.warn;
  const warned = await pollState(game, st => st.mobMarksShown > 0 || (!marked && /Windup/.test(st.mobs || '')), 2000);
  await game.send('speed 0');
  await game.wait(250);
  // The screen can lag the host by a second in a recorded headless browser: looked at for a while, not once.
  const held = await pollState(game, st => new RegExp(`${id}:Windup:${attack}`).test(st.mobs || '') && st.mobFxPieces > 0 && (!marked || st.mobMarksShown > 0), 2500);
  check(new RegExp(`${id}:Windup:${attack}`).test(held.mobs || ''), `${name} ${attack}: 예고가 시작된다 (${held.mobs})`);
  if (laid) check(held.mobHazards > 0, `${name} ${attack}: 호스트에 장판이 있다 (${held.mobHazards}개)`);
  if (marked) {
    check((warned.mobMarksShown > 0 || held.mobMarksShown > 0) && held.mobFxPieces > 0, `${name} ${attack}: 바닥 표시가 그려진다 (표시 ${held.mobMarksShown}개, 조각 ${held.mobFxPieces}개)`);
  } else if (laid) {
    // Not a very big one: no reach on the ground and no aim line, only the body's wind-up (Docs/MonsterWarnings.md).
    check(held.mobMarksShown === 0 && held.aimDots === 0, `${name} ${attack}: 범위 표시 없이 몸짓만 (표시 ${held.mobMarksShown}개, 숨은 장판 ${held.mobHiddenMarks}개, 조준점 ${held.aimDots}개)`);
    check(held.mobFxPieces > 0, `${name} ${attack}: 예고 몸짓이 그려진다 (조각 ${held.mobFxPieces}개, 뒤로 당김 ${held.mobWindBacks}마리)`);
  } else {
    check(held.aimDots === 0, `${name} ${attack}: 조준선 없이 몸짓만 (조준점 ${held.aimDots}개)`);
    check(held.mobFxPieces > 0, `${name} ${attack}: ${kind === 'call' ? '부르는' : '쏘기 전'} 몸짓이 그려진다 (조각 ${held.mobFxPieces}개)`);
  }
  await game.shot(`${tag}-1`, `${name} ${attack}: 예고`);

  if (kind === 'shot') {
    // Let it fire, and stop again with the shot in the air.
    await game.send('speed 1');
    const flying = await pollState(game, st => st.bossShots > 0, 3000);
    await game.send('speed 0');
    check(flying.bossShots > 0, `${name} ${attack}: 탄이 나간다`);
    const drawn = await pollState(game, st => st.mobShots > 0, 2000);
    check(drawn.mobShots > 0, `${name} ${attack}: 탄이 그 몬스터의 모습으로 그려진다 (조각 ${drawn.mobFxPieces}개)`);
    await game.shot(`${tag}-2`, `${name} ${attack}: 날아가는 중`);
    await game.send('speed 1');
    const home = await pollState(game, st => st.bossShots === 0, 7000);
    check(home.bossShots === 0, `${name} ${attack}: 탄이 사라진다`);
    await game.shot(`${tag}-3`, `${name} ${attack}: 끝난 뒤`);
    return;
  }

  if (kind === 'call') {
    // Made when the telegraph is over: a line to the ally it mends, or a ring and flames at the feet of the roused.
    await game.send('fxhold 0.1; speed 1');
    const made = await pollState(game, st => attack === 'mend' ? /:Channel:/.test(st.mobs || '') : st.mobFx > 0, 3000);
    check(attack === 'mend' ? /:Channel:/.test(made.mobs || '') : made.mobFx > 0, `${name} ${attack}: 예고가 끝나면 이루어진다 (${made.mobs})`);
    await game.wait(300);
    const drawn = await pollState(game, st => st.mobFxPieces > 0, 1500);
    check(drawn.mobFxPieces > 0, `${name} ${attack}: 이음줄이나 북돋인 표시가 그려진다 (조각 ${drawn.mobFxPieces}개)`);
    await game.shot(`${tag}-2`, `${name} ${attack}: 이루어진 뒤`);
    await game.send('fxhold off');
    return;
  }

  // The blow, held at its brightest; then what thins out.
  await game.send('fxhold 0.06; speed 1');
  if (opts.then) {
    // Straight into the next attack: its wind-up shows before anything else is waited for.
    const next = await pollState(game, st => new RegExp(`${id}:Windup:${opts.then}`).test(st.mobs || ''), 3000);
    check(new RegExp(`${id}:Windup:${opts.then}`).test(next.mobs || ''), `${name} ${attack}: 쉬지 않고 ${opts.then}으로 이어진다 (${next.mobs})`);
    if (kind === 'step') {
      check(before.foe !== next.foe, `${name} ${attack}: 플레이어 뒤로 옮겨 갔다 (${before.foe} → ${next.foe})`);
      await game.shot(`${tag}-2`, `${name} ${attack}: 뒤에 나타나 ${opts.then}을 예고`);
    }
  }
  const landed = await pollState(game, st => st.mobHazards === 0, kind === 'trap' ? 10000 : 6000);
  check(landed.mobHazards === 0, `${name} ${attack}: 장판이 터지고 사라진다`);
  if (kind === 'mark' || kind === 'trap' || kind === 'bomb') {
    // Counted since the game began, so a look that comes a moment late still sees it (2026-11-22: "mobFx > 0" read
    // once missed a slime's bite in a recorded browser whose screen ran a second behind).
    const blow = await pollState(game, st => st.mobBlows > before.mobBlows, 3000);
    check(blow.mobBlows > before.mobBlows, `${name} ${attack}: 터지는 이펙트가 그려진다 (${blow.mobBlows - before.mobBlows}번, 조각 ${blow.mobFxPieces}개)`);
    if (attack === 'frost_ring') check((await pollState(game, st => st.rooted, 800)).rooted, `${name} ${attack}: 맞으면 묶인다`);
    if (opts.poison) check((await pollState(game, st => st.poisoned, 1500)).poisoned, `${name} ${attack}: 맞으면 독에 걸린다`);
    if (opts.hits) check((await pollState(game, st => st.health < before.health, 1500)).health < before.health, `${name} ${attack}: 서 있으면 맞는다`);
    if (kind === 'bomb') {
      const gone = await pollState(game, st => st.explosions > before.explosions && st.monsters === 0, 2000);
      check(gone.explosions > before.explosions && gone.monsters === 0, `${name} ${attack}: 터지고 사라진다 (폭발 ${gone.explosions - before.explosions}번, 남은 몬스터 ${gone.monsters})`);
    }
  }
  if (opts.pool) {
    // Before the picture: a swoop's trail lasts two seconds.
    const left = await pollState(game, st => st.mobPools > 0 && st.mobPoolsShown > 0, 2500);
    check(left.mobPools > 0 && left.mobPoolsShown > 0, `${name} ${attack}: 바닥에 남는 것이 그려진다 (호스트 ${left.mobPools}개, 화면 ${left.mobPoolsShown}개)`);
  }
  if (kind !== 'step') await game.shot(`${tag}-2`, `${name} ${attack}: ${kind === 'rush' ? '달리는 중' : kind === 'blink' ? '옮겨 간 뒤' : '터지는 순간(0.06초)'}`);
  if (kind === 'blink') {
    const after = await game.state();
    check(before.foe !== after.foe, `${name} ${attack}: 다른 자리로 옮겨 갔다 (${before.foe} → ${after.foe})`);
  }
  await game.send('fxhold 0.3');
  await game.wait(450);
  await game.shot(`${tag}-3`, `${name} ${attack}: 흩어짐(0.3초)`);
  await game.send('fxhold off');
  const gone = await pollState(game, st => st.mobFx === 0 && st.mobMarksShown === 0 && st.mobHazards === 0, opts.then ? 5000 : 2500);
  check(gone.mobFx === 0 && gone.mobMarksShown === 0, `${name} ${attack}: 끝난 뒤 남는 것이 없다 (이펙트 ${gone.mobFx}개, 표시 ${gone.mobMarksShown}개)`);
  if (opts.pool) {
    const cleared = await pollState(game, st => st.mobPools === 0 && st.mobPoolsShown === 0, 6000);
    check(cleared.mobPools === 0 && cleared.mobPoolsShown === 0, `${name} ${attack}: 바닥에 남은 것이 시간이 지나면 사라진다 (호스트 ${cleared.mobPools}개, 화면 ${cleared.mobPoolsShown}개)`);
  }
}

async function monsterfx(browser) {
  note('\n## 일반 몬스터의 공격과 이펙트 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto wild');
  await clearRoom(game, 9, 6);
  await game.send('monsters hold; equip iron_armor; heal');
  for (const row of MobAttacks) await mobAttack(game, row);

  // The old look of the first, for setting side by side: marks filled in the way a boss's are, no pieces.
  await game.send('fxhold off; speed 1; clear; heal; face 1 0; feel monsterfx off');
  await game.wait(600);
  await game.send('spawn slime 3.2 0 5000');
  await game.wait(300);
  await game.send('mob slime use pounce');
  await pollState(game, st => st.mobMarksShown > 0, 2000);
  await game.send('speed 0');
  await game.wait(250);
  check((await game.state()).mobFxPieces === 0, '끄면(feel monsterfx off) 조각이 그려지지 않는다');
  await game.shot('monsterfx-slime-pounce-old', '슬라임 pounce: 끈 모습(feel monsterfx off)');
  await game.send('feel monsterfx on; speed 1');

  // A slime of the second zone splits when it falls; the small ones are drawn smaller.
  await game.send('clear; heal');
  await game.wait(600);
  await game.send('spawn slime 2.5 0 5000');
  await game.wait(300);
  await game.send('mob slime kill 2');
  const split = await pollState(game, st => st.monsters === 2, 2000);
  check(split.monsters === 2 && split.monsterKinds === 'slime', `구역 2의 슬라임은 죽으면 둘로 갈라진다 (${split.monsters}마리)`);
  await game.shot('monsterfx-slime-split', '슬라임이 갈라진 뒤');

  // A beetle's front turns most of a blow; struck there it clangs.
  await game.send('clear; heal');
  await game.wait(600);
  await game.send('spawn cave_beetle 1.4 0 5000');
  await game.wait(300);
  // Held, it keeps the way it was made facing; turned to the player its shell takes the blow.
  await game.send('mob cave_beetle face');
  await game.wait(300);
  const unguarded = await game.state();
  await game.send('fxhold 0.05; mob cave_beetle hurt 0.02');
  await game.wait(350);
  const turned = await pollState(game, st => st.guardedNumbers > unguarded.guardedNumbers, 2000);
  check(turned.guardedNumbers > unguarded.guardedNumbers, `등딱지에 막힌 피해 숫자는 회색이다 (${turned.guardedNumbers - unguarded.guardedNumbers}개)`);
  await game.shot('monsterfx-beetle-guard', '딱정벌레의 앞 등딱지에 막힌 순간');

  // An ice slime felled by steel throws shards after a flash; felled by fire it melts and throws none.
  await game.send('fxhold off; clear; heal');
  await game.wait(600);
  await game.send('spawn ice_slime 3 0 5000');
  await game.wait(300);
  await game.send('mob ice_slime kill');
  const shards = await pollState(game, st => st.bossShots > 0, 2500);
  check(shards.bossShots > 0, `얼음 슬라임은 죽으면 파편을 날린다 (${shards.bossShots}발)`);
  await game.shot('monsterfx-ice-slime-shards', '얼음 슬라임의 파편');
  await pollState(game, st => st.bossShots === 0, 3000);
  await game.send('clear; heal');
  await game.wait(600);
  await game.send('spawn ice_slime 3 0 5000');
  await game.wait(300);
  await game.send('fxhold 0.15; mob ice_slime melt');
  await game.wait(1200);
  const melted = await game.state();
  check(melted.bossShots === 0 && melted.mobHazards === 0, `화염으로 잡은 얼음 슬라임은 파편을 날리지 않는다 (탄 ${melted.bossShots}발, 표시 ${melted.mobHazards}개)`);
  await game.shot('monsterfx-ice-slime-melt', '화염으로 녹은 얼음 슬라임(김)');

  // Two demon soldiers shoulder to shoulder: a thin red line between them.
  await game.send('fxhold off; clear; heal');
  await game.wait(600);
  await game.send('spawn demon_soldier 3 0 5000; spawn demon_soldier 3 1.1 5000');
  const line = await pollState(game, st => st.mobLinks > 0, 2500);
  check(line.mobLinks > 0, `붙어 선 마족 병사 사이에 이음줄이 그려진다 (${line.mobLinks}개)`);
  await game.shot('monsterfx-soldier-line', '마족 병사의 대열(붉은 이음줄)');
  await game.send('fxhold off; clear; monsters go');
  await game.context.close();

  note('\n## 일반 몬스터의 공격 (휴대폰 세로)\n');
  const phone = await open(browser, run, Profiles.phone, url);
  await phone.startSolo();
  await phone.wait(1200);
  await phone.send('goto wild');
  await clearRoom(phone, 9, 6);
  await phone.send('monsters hold; equip iron_armor; heal');
  const onPhone = (id, attack) => MobAttacks.find(row => row[0] === id && row[2] === attack);
  for (const row of [onPhone('frost_wisp', 'frost_ring'), onPhone('void_wisp', 'gravity_well'), onPhone('abyss_stalker', 'cleave'), onPhone('demon_caster', 'rune_trap')])
    await mobAttack(phone, row, 'monsterfx-phone');
  await phone.send('monsters go');
  await phone.context.close();
}

// ---------------------------------------------------------------- 보스 예고 도형과 공용 착지 (이펙트 개편 E1)
// Every shape of a boss's warning laid beside the player ('warn', WorldView.Hazards.cs) and held at three moments of
// its filling, then the blow landing in the same shapes and what it leaves; one warning left lying while its neighbour
// lands, to see that dust does not cover it; the limits (72 pieces a blow, 24 scars); and a phone held upright.
const WarnShapes = [
  'warn ring 0 0 3.4 1.7 0', 'warn circle -6.5 2.6 2 0 0', 'warn share 6.5 2.6 1.8 0 0',
  'warn cone -8 -3.2 4 80 0', 'warn line 1.5 -4 6 1.3 -12', 'warn path -3 4.6 6 1.2 0',
];

async function hazards(browser) {
  note('\n## 보스 예고 도형과 공용 착지 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto wild');
  await clearRoom(game, 12, 7);
  await game.send('monsters hold; heal; face 1 0');
  for (const [filled, text] of [[0.2, '막 깔림(20%)'], [0.6, '차오르는 중(60%)'], [0.93, '착지 직전(깜빡임)']]) {
    await game.send('warn clear; ' + WarnShapes.map(w => `${w} ${filled}`).join('; '));
    await game.wait(350);
    const st = await game.state();
    check(st.warnsShown === WarnShapes.length, `예고 ${WarnShapes.length}개가 그려진다: 고리·원·모이기·부채꼴·선·돌진 길 (${st.warnsShown}개, ${text})`);
    await game.shot(`hazards-warn-${Math.round(filled * 100)}`, `예고 도형 여섯: ${text}`);
  }
  // The blow is held at an age for each picture (fxhold), as a skill's effect is.
  await game.send('fxhold 0.03; warn land');
  await game.wait(250);
  await game.shot('hazards-blast-0', '착지 0.03초: 예고와 같은 모양의 흰 번쩍임');
  const hit = await game.state();
  check(hit.blastPieces > 0 && hit.blastPieces <= 72, `착지 하나의 조각이 한도 안 (${hit.blastPieces}조각, 한도 72)`);
  check(hit.floorScars === WarnShapes.length - 1, `해로운 예고마다 바닥 흔적 (${hit.floorScars}개, 돌진 길은 남기지 않는다)`);
  check(hit.warnsShown === 0, `착지하면 예고는 사라진다 (${hit.warnsShown}개)`);
  await game.send('fxhold 0.11');
  await game.wait(250);
  await game.shot('hazards-blast-1', '착지 0.11초: 도형을 따라 타오르는 중');
  await game.send('fxhold 0.24');
  await game.wait(250);
  await game.shot('hazards-blast-2', '착지 0.24초: 식어 가는 불');
  await game.send('fxhold off; ' + WarnShapes.slice(0, 5).map(w => `${w} 0.9`).join('; ') + '; warn land');
  await game.wait(60);
  await game.shot('hazards-bits', '착지 직후: 불티·파편·먼지(멈추지 않은 모습)');
  const gone = await pollState(game, st => st.floorScars === 0, 3000);
  check(gone.floorScars === 0, `바닥 흔적은 1.6초 안에 사라진다 (${gone.floorScars}개)`);

  // Dust and smoke stay under a warning that is still lying.
  await game.send('warn circle -1.6 1 1.8 0 0 0.5; warn circle 1.6 1 1.8 0 0 0.5; warn land 1');
  await game.wait(200);
  check((await game.state()).warnsShown === 1, '옆 예고가 착지해도 남은 예고는 그대로 보인다');
  await game.shot('hazards-dust-under', '왼쪽이 착지한 순간의 오른쪽 예고(먼지가 예고를 가리지 않는다)');
  await game.send('warn clear');

  // Thirty at once: the floor keeps twenty-four scars.
  const many = [];
  for (let i = 0; i < 30; i++) many.push(`warn circle ${-7 + (i % 10) * 1.5} ${-2 + Math.floor(i / 10) * 2} 0.7 0 0 0.9`);
  await game.send(many.join('; ') + '; warn land');
  await game.wait(120);
  const crowd = await game.state();
  check(crowd.floorScars === 24, `한꺼번에 30개가 떨어져도 바닥 흔적은 24개까지 (${crowd.floorScars}개)`);
  await game.shot('hazards-many', '작은 원 30개가 한꺼번에 착지');
  await game.send('monsters go');
  await game.context.close();

  note('\n## 보스 예고 도형과 공용 착지 (휴대폰 세로)\n');
  const phone = await open(browser, run, Profiles.phone, url);
  await phone.startSolo();
  await phone.wait(1200);
  await phone.send('goto wild');
  await clearRoom(phone, 9, 6);
  await phone.send('monsters hold; heal; face 1 0; warn ring 0 0 3 1.5 0 0.6; warn cone 0 4 3.5 80 90 0.6; warn line -3 -4.5 6 1.2 0 0.93');
  await phone.wait(350);
  check((await phone.state()).warnsShown === 3, '휴대폰 세로에서도 예고가 그려진다');
  await phone.shot('hazards-phone-warn', '휴대폰 세로: 고리·부채꼴·선 예고');
  await phone.send('fxhold 0.11; warn land');
  await phone.wait(250);
  await phone.shot('hazards-phone-blast', '휴대폰 세로: 착지 0.11초');
  await phone.send('fxhold off; monsters go');
  await phone.context.close();
}

// ---------------------------------------------------------------- 이펙트 투명도 (2026-12-26, Docs/SkillEffects.md 투명도 설정)
// The players' own effects thinned (Settings.MyFx, AllyFx): a storm of landings and casts over bosses' warnings and a
// boss's own blow, drawn at strength 100, 30 and 0 (transparency 0, 70 and 100 on the screen), one's own and another player's each on its own. The warnings and the
// boss's effects must stay as strong as they were. Then a shield, a spring and summons at 0, which stay faintly; and
// the two rows of the settings, on the title's page and in play, pressed as a player would and kept over a reload.
async function fxink(browser) {
  for (const name of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 이펙트 투명도 (${name})\n`);
    const game = await open(browser, run, Profiles[name], url);
    await game.startSolo('playtest', false, 'priest');
    await game.wait(1200);
    await game.send('goto wild');
    const tall = name !== 'pc';
    await clearRoom(game, tall ? 7 : 12, 7);
    await game.send('monsters hold; heal; face 1 0; fxalpha mine 100; fxalpha ally 100');
    const warns = tall ? 'warn ring 0 0 3 1.5 0 0.7; warn circle 0 4 1.6 0 0 0.7; warn cone 0 -3 3.5 80 -90 0.7'
      : 'warn ring 0 0 3.4 1.7 0 0.7; warn circle -6.5 2 2 0 0 0.7; warn cone 4 0 4 80 0 0.7; warn line -8 -3.6 6 1.3 0 0.7';
    const count = tall ? 3 : 4;
    const storm = (tall ? ['castfx whirlwind 0 0 2.5', 'castfx fire_ring 0 3.5 2.6', 'blast meteor 0 -3.5 2.6', 'castfx thunderclap 0 0.5 2.9']
      : ['castfx whirlwind 0 0 2.5', 'castfx thunderclap 0 0 3', 'castfx rime_ring -6.5 2 2.5', 'blast meteor 5.5 0 2.6', 'castfx ground_slam -5 -3.4 3', 'blast fireball 7 2 1.2']);
    // Whose they are, how strong (strengths, as fxalpha takes them): what the screen shows of them.
    const at = async (mine, ally, whose) => {
      await game.send(`fxhold off; warn clear; fxalpha mine ${mine}; fxalpha ally ${ally}`);
      await pollState(game, s => s.skillFx === 0, 3000);
      await game.send(`fxhold 0.14; ${warns}; ${storm.map(c => c + (whose === 'ally' ? ' ally' : '')).join('; ')}`);
      const st = await pollState(game, s => s.skillFx > 0 && s.warnsShown === count, 3000);
      await game.wait(250);
      const shown = await game.state();
      check(st.warnsShown === count && shown.warnsShown === count, `${name}: ${whose === 'ally' ? '동료' : '내'} 이펙트 투명도 ${100 - (whose === 'ally' ? ally : mine)}%: 보스 예고 ${count}개가 그대로 (${shown.warnsShown}개)`);
      return shown;
    };
    const full = await at(100, 100, 'mine');
    await game.shot(`fxink-mine-t0-${name}`, '내 이펙트 투명도 0%: 보스 예고 위에 겹친 스킬들');
    const thin = await at(30, 100, 'mine');
    await game.shot(`fxink-mine-t70-${name}`, '내 이펙트 투명도 70%: 같은 장면');
    const none = await at(0, 100, 'mine');
    await game.shot(`fxink-mine-t100-${name}`, '내 이펙트 투명도 100%: 예고만 남는다');
    check(full.playerFxPieces > 0 && full.playerFxStrongest > 0.8, `${name}: 투명도 0%에서 조각이 진하다 (${full.playerFxPieces}조각, 가장 진한 것 ${full.playerFxStrongest.toFixed(2)})`);
    check(thin.playerFxPieces > 0 && thin.playerFxStrongest > 0 && thin.playerFxStrongest <= 0.301, `${name}: 투명도 70%에서 모든 조각의 진하기가 0.3 아래 (${thin.playerFxPieces}조각, ${thin.playerFxStrongest.toFixed(2)})`);
    check(none.playerFxPieces === 0, `${name}: 투명도 100%에서 조각이 없다 (${none.playerFxPieces}조각)`);
    const other = await at(0, 100, 'ally');
    check(other.playerFxPieces > 0 && other.playerFxStrongest > 0.4, `${name}: 내 것이 투명도 100%여도 동료 것은 그대로 (${other.playerFxPieces}조각, ${other.playerFxStrongest.toFixed(2)})`);
    await game.shot(`fxink-ally-t0-${name}`, '동료 이펙트 투명도 0%(내 것은 100%)');
    const otherThin = await at(100, 30, 'ally');
    check(otherThin.playerFxPieces > 0 && otherThin.playerFxStrongest <= 0.301, `${name}: 동료 이펙트 투명도 70% (${otherThin.playerFxPieces}조각, ${otherThin.playerFxStrongest.toFixed(2)})`);
    await game.shot(`fxink-ally-t70-${name}`, '동료 이펙트 투명도 70%');
    const otherNone = await at(100, 0, 'ally');
    check(otherNone.playerFxPieces === 0, `${name}: 동료 이펙트 투명도 100%에서 조각이 없다 (${otherNone.playerFxPieces}조각)`);
    const own = await at(100, 0, 'mine');
    check(own.playerFxStrongest > 0.8, `${name}: 동료 것이 투명도 100%여도 내 것은 그대로 (${own.playerFxStrongest.toFixed(2)})`);

    // A boss's own blow is drawn alike at strength 100 and 0.
    const blow = 'warn circle 0 1.5 2.4 0 0 0.9 cave_warden slam';
    const strikes = [];
    for (const share of [100, 0]) {
      await game.send(`fxhold off; warn clear; fxalpha mine ${share}; fxalpha ally ${share}`);
      await pollState(game, s => s.bossFx === 0 && s.skillFx === 0, 3000);
      await game.send(`fxhold 0.14; ${blow}; warn land`);
      const st = await pollState(game, s => s.bossFx > 0 && s.bossFxPieces > 0, 3000);
      strikes.push(st);
      await game.shot(`fxink-boss-t${100 - share}-${name}`, `보스의 내려찍기, 이펙트 투명도 ${100 - share}%`);
    }
    check(strikes[1].bossFxPieces > 0 && strikes[1].bossFxStrongest >= strikes[0].bossFxStrongest * 0.9,
      `${name}: 보스 타격은 투명도 100%에서도 그대로 (${strikes[0].bossFxPieces} → ${strikes[1].bossFxPieces}조각, 가장 진한 것 ${strikes[0].bossFxStrongest.toFixed(2)} → ${strikes[1].bossFxStrongest.toFixed(2)})`);

    // What stands stays faintly: a shield, a spring; and real casts, not staged ones.
    await game.send('fxhold off; warn clear; classes priest; xp 400000; teach 5; classes priest 1,3,5,8; mana 1000; scene priest; monsters hold');
    await game.wait(700);
    await game.send('skill 1');
    await game.wait(500);
    await game.send('mana 1000; skill 2');
    const held = await game.until(t => (t.holyMarksClient & 1) !== 0 && t.springsClient >= 1, 3000);
    check(!!held, `${name}: 투명도 100%에서도 보호막과 치유의 샘이 걸린다`);
    await game.wait(900);
    await game.shot(`fxink-stands-t100-${name}`, '투명도 100%: 보호막 방울과 치유의 샘은 옅게 남는다');
    await game.send('fxalpha mine 100');
    await game.wait(300);
    await game.shot(`fxink-stands-t0-${name}`, '투명도 0%: 같은 장면');
    await game.send('classes summoner; xp 21300; teach 2; heal; mana 1000; clear; fxalpha mine 0');
    await game.wait(700);
    const slot = (await game.inventory()).skills.split(',').indexOf('spirits');
    await game.send(`skill ${slot}`);
    const called = await game.until(t => t.minions > 0, 3000);
    await game.wait(700);
    check(!!called, `${name}: 정령이 나온다 (${called ? called.minions : 0}마리)`);
    await game.shot(`fxink-summons-t100-${name}`, '투명도 100%: 소환수는 옅게 남는다');

    // In play, from the menu, by the buttons themselves.
    await game.send('fxalpha mine 100; fxalpha ally 100');
    if (game.touch) await game.press('메뉴');
    else await game.page.keyboard.press('Escape');
    await game.until(r => r.hub, 3000);
    await game.press('설정', '메뉴');
    await game.until(t => t.window === '설정', 2000);
    for (const [row, field] of [['내 이펙트 투명도', 'myFx'], ['동료 이펙트 투명도', 'allyFx']]) {
      const seen = [], shownAs = [];
      for (let i = 0; i < 6; i++) {
        const b = (await game.find(new RegExp(`^${row}:`)))[0];
        if (!b) break;
        await game.press(b.label);
        await game.wait(300);
        seen.push((await game.state())[field]);
        const now = (await game.find(new RegExp(`^${row}:`)))[0];
        shownAs.push(now ? now.label.split(': ')[1] : '?');
        if (i === 2) await game.shot(`fxink-settings-${field}-${name}`, `게임 안 설정: [${row}] 70%`);
      }
      check(seen.join(' ') === '70 50 30 15 0 100', `${name}: 게임 안 설정 [${row}]의 저장 값이 70 → 50 → 30 → 15 → 0 → 100 (${seen.join(' → ')})`);
      check(shownAs.join(' ') === '30% 50% 70% 85% 100% 0%', `${name}: [${row}] 화면의 투명도는 30 → 50 → 70 → 85 → 100 → 0% (${shownAs.join(' → ')})`);
    }
    await game.press('내 이펙트 투명도: 0%');
    await game.press('동료 이펙트 투명도: 0%');
    await game.press('동료 이펙트 투명도: 30%');
    await game.wait(1500);
    await game.page.reload();
    await game.page.waitForFunction(() => !!window.unityInstance, null, { timeout: 240000 });
    await game.wait(2500);
    await game.send('probe on');
    await game.wait(300);
    await menuPage(game, '설정');
    check((await game.find('내 이펙트 투명도: 30%')).length === 1 && (await game.find('동료 이펙트 투명도: 50%')).length === 1, `${name}: 새로 고쳐도 30%·50%가 남는다`);
    await game.shot(`fxink-title-${name}`, '시작 화면 설정의 두 줄');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 보스 고유 이펙트 (이펙트 개편 E6, Docs/EffectsRework.md 11절)
// Each boss's blows laid beside the player as that boss's attacks ('warn ... <boss> <attack>', WorldView.BossFx.cs)
// and landed, held at a moment for each picture: the queen's crystal and beams, the general's fire, the stone
// bosses' dust and stone (as the cave warden's), the antlion's sand, and the four plain bosses' elements.
const BossBlows = {
  queen: ['cone -8 2.6 3.2 90 0 F crystal_queen bite', 'circle -2.5 3.2 1.4 0 0 F crystal_queen crystal_rain', 'circle 2 3.2 2 0 0 F crystal_queen web_quake',
    'share 6.8 2.6 1.8 0 0 F crystal_queen venom_share', 'line -8 -3.2 8 1.2 0 F crystal_queen crystal_cross', 'circle 4 -3.4 1.3 0 0 F crystal_queen shard_hail'],
  general: ['cone -8 2.4 3.4 110 0 F mad_general cleave', 'circle -2.2 3.2 1.5 0 0 F mad_general hellfire', 'circle 1.6 3.2 1.4 0 0 F mad_general meteors',
    'ring 6 1 3.6 1.2 0 F mad_general ember_wake', 'line -8 -3.6 9 1.2 0 F mad_general dark_cross'],
  stone: ['circle -6 2.6 2.5 0 0 F cave_warden slam', 'cone -1.5 1.6 4 120 30 F cave_warden sweep', 'circle 6.6 3.2 1.6 0 0 F cave_warden meteor',
    'ring 5 -2 3.6 1.6 0 F cave_warden shockwave', 'circle -7 -3.4 1.1 0 0 F cave_warden rock_trail', 'circle -3.6 -3.4 1.1 0 0 F cave_warden rock_trail'],
  antlion: ['cone -8 2.6 3.2 90 0 F antlion bite', 'circle -2.2 3 2.2 0 0 F antlion pit', 'circle 3 3.2 1.6 0 0 F antlion mound',
    'circle 7 3.2 1.1 0 0 F antlion sand_trail', 'line -8 -3.4 8 1.4 0 F antlion sand_jet', 'ring 5 -2.4 3.4 1.4 0 F antlion quicksand'],
  elements: ['circle -7 3 2 0 0 F lava_titan slam', 'cone -4 2.6 3.6 80 0 F lava_titan fire_wave', 'circle 3 3.2 1.8 0 0 F void_lord star_fall', 'line 4.5 0.8 5 1.4 0 F void_lord beam',
    'circle -7 -3 1.6 0 0 F tide_serpent dive', 'cone -4.6 -3.4 3.4 80 0 F tide_serpent tail_sweep', 'circle 1.4 -3.2 1.5 0 0 F crown_wraith lightning_fall',
    'cone 3.6 -3.4 3.2 80 0 F crown_wraith grasp'],
  // The tide serpent's own water (2026-11-28): the wave, the jet, the whirl and the columns.
  serpent: ['cone -8 2.6 3.6 120 0 F tide_serpent tail_sweep', 'circle -2.2 3 1.2 0 0 F tide_serpent tidal_trail', 'circle 3 3.2 1.6 0 0 F tide_serpent dive',
    'circle 7 3.2 1.4 0 0 F tide_serpent bubble_burst', 'line -8 -3.4 8 1.4 0 F tide_serpent water_jet', 'ring 5 -2.4 3.4 1.4 0 F tide_serpent whirlpool'],
  // The void lord's own void and frost (2026-11-28): claws, a star, a rift, a lance, the floor drawn in, a horizon.
  voidlord: ['cone -8 2.6 3.8 110 0 F void_lord grasp', 'circle -2.2 3 1.8 0 0 F void_lord star_fall', 'share 3 3.2 2 0 0 F void_lord gravity_share',
    'circle 7 3.2 1.6 0 0 F void_lord black_holes', 'line -8 -3.4 8 1.6 0 F void_lord beam', 'ring 5 -2.4 4 1.2 0 F void_lord event_horizon'],
  // The crown wraith's own lightning (2026-11-28): the claws, the bolts, the spear, the ring and the shared blow.
  wraith: ['cone -8 2.6 3.4 110 0 F crown_wraith grasp', 'circle -2.2 3 1.5 0 0 F crown_wraith lightning_fall', 'circle 3 3.2 1.3 0 0 F crown_wraith sunken_hands',
    'circle 7 3.2 1.4 0 0 F crown_wraith storm_brand', 'line -8 -3.4 8 1.2 0 F crown_wraith soul_lance', 'ring 5 -2.4 3.4 1.4 0 F crown_wraith crown_ring'],
  // The lava titan's own fire (2026-11-28): lava bursting out of the floor, the wall of fire, the split floor, the band.
  titan: ['circle -7 3 2.2 0 0 F lava_titan slam', 'cone -3.6 2.4 3.8 110 0 F lava_titan fire_wave', 'circle 2.6 3.2 2.2 0 0 F lava_titan eruption',
    'circle 7 3.2 1.5 0 0 F lava_titan fire_rain', 'line -8 -3.4 9 1.6 0 F lava_titan lava_cross', 'circle 5 -2.4 1.6 0 0 F lava_titan meteor'],
  // F3: the stone bosses' own attacks by their own names (E6 looked at them only as the warden's).
  vein: ['cone -8 2.6 3.6 120 0 F vein_eater claw', 'circle -2.6 3 1.5 0 0 F vein_eater cave_in', 'circle 2.4 2.6 2.6 0 0 F vein_eater burrow',
    'circle -6 -2.8 3.2 0 0 F vein_eater quake', 'circle 0.4 -3.4 1.2 0 0 F vein_eater spike_line', 'circle 5.6 -2.2 1.8 0 0 F vein_eater wall_run'],
  knight: ['cone -8 2.6 4.2 70 0 F black_knight smash', 'circle -2.4 3.2 1.5 0 0 F black_knight rubble', 'circle 2.6 2.6 2.8 0 0 F black_knight leap',
    'circle -5.6 -2.6 3.4 0 0 F black_knight quake', 'circle 0.6 -3.4 1.3 0 0 F black_knight shockwave', 'line 3 -3.6 7 1.6 0 F black_knight fissure'],
};
// Blows laid by hand carry no beat, and these bosses' own effects hang on their beats (their own sections and the finishers'
// look at those in a fight): of theirs by hand, only so many have an effect over the shared landing.
const BeatlessFx = { general: 4, antlion: 5, vein: 1, knight: 2 };
const blowsAt = (blows, filled) => blows.map(b => 'warn ' + b.replace(' F ', ` ${filled} `)).join('; ');

async function bossfx(browser) {
  note('\n## 보스 고유 이펙트 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto wild');
  await clearRoom(game, 12, 7);
  await game.send('monsters hold; heal; face 1 0');
  const Names = { queen: '수정 거미 여왕', general: '장군 모르그', stone: '돌 보스(수호자의 공격으로)', antlion: '개미귀신', serpent: '물살 뱀', titan: '용암 거인', voidlord: '공허의 군주', wraith: '왕관의 망령', elements: '용암·공허·물·망령', vein: '광맥 포식자(제 공격 이름으로)', knight: '흑철 기사 발두인(제 공격 이름으로)' };
  for (const [key, blows] of Object.entries(BossBlows)) {
    if (key === 'queen' || key === 'general') {
      // What falls onto the warnings before the blow.
      await game.send('fxhold off; warn clear; ' + blowsAt(blows, 0.93));
      await game.wait(350);
      await game.shot(`bossfx-${key}-warn`, `${Names[key]}: 착지 직전(떨어지는 결정·불)`);
    }
    await game.send('warn clear; fxhold 0.14; ' + blowsAt(blows, 0.9) + '; warn land');
    await game.wait(300);
    // A heavy landing holds the picture still for a moment (hit-stop: the knight's hammer, up to 0.23 s and longer
    // at a headless frame rate). Nothing is drawn while it holds, so the pieces of the last frame drawn are still
    // those from before the blow (0) though the effects are laid. Read the first frame drawn with them (F4).
    const least = BeatlessFx[key] ?? blows.length;
    const st = await pollState(game, t => t.bossFx >= least && t.bossFxPieces > 0, 3000);
    check(st.bossFx >= least, `${Names[key]}: 손으로 놓은 타격에 고유 이펙트가 놓인다 (${st.bossFx}개, 타격 ${blows.length}, 박자 없이 ${least})`);
    check(st.bossFxPieces > 0 && st.bossFxPieces <= 72, `${Names[key]}: 이펙트 하나의 조각이 한도 안 (${st.bossFxPieces}조각, 한도 72)`);
    check(st.skillFxLights <= 12, `${Names[key]}: 바닥 빛이 화면 한도 안 (${st.skillFxLights}개, 한도 12)`);
    await game.shot(`bossfx-${key}-1`, `${Names[key]}: 착지 0.14초`);
    await game.send('fxhold 0.5');
    await game.wait(300);
    await game.shot(`bossfx-${key}-2`, `${Names[key]}: 착지 0.5초(남는 것)`);
    await game.send('fxhold off');
    await pollState(game, t => t.bossFx === 0, 3000);
  }
  // The dust of a slam stays under a warning that is still lying.
  await game.send('warn circle -1.8 1 2 0 0 0.5 cave_warden slam; warn circle 1.8 1 2 0 0 0.5 cave_warden slam; fxhold 0.2; warn land 1');
  await game.wait(250);
  check((await game.state()).warnsShown === 1, '내려찍기의 먼지 옆에서도 남은 예고는 그대로 보인다');
  await game.shot('bossfx-dust-under', '왼쪽 내려찍기 0.2초와 오른쪽 예고(먼지가 예고를 가리지 않는다)');
  await game.send('fxhold off; warn clear; monsters go');
  await game.context.close();

  note('\n## 보스 고유 이펙트 (휴대폰 세로)\n');
  const phone = await open(browser, run, Profiles.phone, url);
  await phone.startSolo();
  await phone.wait(1200);
  await phone.send('goto wild');
  await clearRoom(phone, 9, 6);
  await phone.send('monsters hold; heal; face 1 0; fxhold 0.14; warn line -3 4.5 6 1.2 0 0.9 crystal_queen crystal_cross; warn circle 0 1.5 1.4 0 0 0.9 crystal_queen crystal_rain; ' +
    'warn ring 0 -3 3 1.2 0 0.9 mad_general ember_wake; warn cone -2.5 -6.5 3.4 110 0 0.9 mad_general cleave; warn land');
  await phone.wait(300);
  const small = await phone.state();
  check(small.bossFx >= 3 && small.bossFxPieces <= 72, `휴대폰 세로에서도 고유 이펙트가 놓인다 (${small.bossFx}개, 가장 많은 것 ${small.bossFxPieces}조각)`);
  await phone.shot('bossfx-phone', '휴대폰 세로: 여왕의 광선·결정, 모르그의 불 고리·베기 0.14초');
  await phone.send('fxhold off; warn clear; monsters go');
  await phone.context.close();
}

// ---------------------------------------------------------------- 타격 이펙트와 피해 숫자 (이펙트 개편 E7, Docs/EffectsRework.md 12절)
// Blows put beside the player by hand ('hit <element> ...', WorldView.HitFx.cs) and held at a moment for each picture:
// every element's pieces (ordinary above, strong below), numbers off one body side by side, a crowd struck at once,
// then real blows on slimes and the 'impact' switch.
const HitElements = ['plain', 'fire', 'cold', 'bolt', 'poison', 'crystal', 'sand', 'stone', 'water', 'void'];
const HitNumbers = 'hit plain -4 1.5 0 12; hit fire -4 1.5 0 5 added; hit plain -4 1.5 0 31 strong; hit cold -4 1.5 0 4 added; hit bolt -4 1.5 0 3 added';

async function hits(browser) {
  note('\n## 타격 이펙트와 피해 숫자 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto wild');
  await clearRoom(game, 12, 7);
  await game.send('monsters hold; heal; face 1 0');
  const table = HitElements.map((e, i) => `hit ${e} ${-6.75 + i * 1.5} 2.5 0; hit ${e} ${-6.75 + i * 1.5} -2.5 0 0 strong`).join('; ');
  await game.send('fxhold 0.08; ' + table);
  await game.wait(300);
  let st = await game.state();
  check(st.hitFx === 20, `원소 열 가지의 타격이 보통·강하게 놓인다 (${st.hitFx}개)`);
  check(st.hitFxPieces > 0 && st.hitFxPieces <= 12, `타격 하나의 조각이 한도 안 (${st.hitFxPieces}조각, 한도 12)`);
  check(st.skillFxLights <= 12, `바닥 빛이 화면 한도 안 (${st.skillFxLights}개, 한도 12)`);
  await game.shot('hits-elements-1', '원소별 타격 0.08초: 위 보통, 아래 강한 타격(금색 별). 왼쪽부터 ' + HitElements.join('·'));
  await game.send('fxhold 0.2');
  await game.wait(300);
  await game.shot('hits-elements-2', '원소별 타격 0.2초');
  await game.send('fxhold off');
  check((await pollState(game, t => t.hitFx === 0, 2000)).hitFx === 0, '타격 이펙트는 멈춤을 풀면 곧 끝난다');

  // Numbers: five off one body, one on oneself, a crit alone.
  await game.send(`fxhold 0.2; ${HitNumbers}; hit plain 0 2 180 9 mine; hit plain 4 1.5 0 128 strong; hit plain 4 -1.5 0 7`);
  await game.wait(300);
  st = await game.state();
  check(st.numbers === 8 && st.numberSlots === 5, `한 몸에서 나온 숫자 다섯이 옆으로 벌려 선다 (숫자 ${st.numbers}개, 자리 ${st.numberSlots})`);
  await game.shot('hits-numbers', '피해 숫자 0.2초: 왼쪽 한 몸에서 다섯(보통·불·치명타·냉기·번개), 가운데 내가 맞음(빨강), 오른쪽 치명타와 보통');
  await game.send('fxhold off');
  await pollState(game, t => t.numbers === 0, 2500);

  // A crowd struck at once.
  const crowd = [];
  for (let i = 0; i < 40; i++) crowd.push(`hit ${HitElements[i % 4]} ${-5.6 + (i % 8) * 1.6} ${3 - Math.floor(i / 8) * 1.5} 0 ${6 + i}${i % 7 === 0 ? ' strong' : ''}`);
  await game.send('fxhold 0.1; ' + crowd.join('; '));
  await game.wait(300);
  st = await game.state();
  check(st.hitFx > 0 && st.hitFx <= 36 && st.hitFxAll <= 420, `마흔 대가 한꺼번에 들어가도 한도 안 (이펙트 ${st.hitFx}개, 조각 ${st.hitFxAll}, 화면 한도 420)`);
  check(st.skillFxLights <= 12, `한꺼번에 맞을 때의 바닥 빛 (${st.skillFxLights}개, 한도 12)`);
  await game.shot('hits-crowd', '마흔 대가 한꺼번에 0.1초(뒤에 놓인 것은 조각이 절반)');
  await game.send('fxhold off');
  await pollState(game, t => t.hitFx === 0 && t.numbers === 0, 2500);

  // Real blows.
  await game.send('monsters go; spawn slime 1.3 0 5000; spawn slime 1.5 0.8 5000; spawn slime 1.5 -0.8 5000; attack on 1 0');
  const struck = await pollState(game, t => t.hitFx > 0 && t.numbers > 0, 5000);
  check(struck.hitFx > 0 && struck.numbers > 0, `슬라임을 치면 타격 이펙트와 숫자가 나온다 (이펙트 ${struck.hitFx}개, 숫자 ${struck.numbers}개)`);
  await game.shot('hits-real', '슬라임 셋을 칼로 치는 중');
  await game.send('feel impact off');
  await game.wait(700);
  st = await game.state();
  check(st.hitFx === 0 && st.numbers > 0, `손맛 스위치 '별'을 끄면 타격 이펙트가 꺼지고 숫자는 남는다 (이펙트 ${st.hitFx}개, 숫자 ${st.numbers}개)`);
  await game.send('feel impact on; feel numbers off');
  await game.wait(1000);
  st = await game.state();
  check(st.numbers === 0, `'숫자'를 끄면 숫자가 꺼진다 (${st.numbers}개)`);
  await game.send('feel numbers on; attack off; clear');
  // A skill's projectile that lands long after the cast: the host's hit names its element (0.113.0), so the body
  // struck by a fireball shows fire, not the steel star.
  await game.send('monsters hold; classes fire_mage; xp 21300; teach 2; heal; mana 100');
  await game.wait(800);
  const fireSlot = (await game.inventory()).skills.split(',').indexOf('fireball');
  check(fireSlot >= 0, '화염구가 칸에 있다');
  const named = (await game.state()).namedHits;
  // Blows held at a tenth of a second old, so the one that lands is still there to be pictured.
  await game.send(`fxhold 0.1; spawn slime 8 0 5000; face 1 0; skill ${Math.max(0, fireSlot)}`);
  const burned = await pollState(game, t => t.namedHits > named, 4000);
  await game.send('speed 0');
  check(burned.namedHits > named && burned.lastHitElement === 'Fire', `8칸 밖 슬라임이 화염구에 맞으면 불 타격이 나온다 (원소 ${burned.lastHitElement}, 호스트가 원소를 알린 타격 ${burned.namedHits - named}대)`);
  await game.wait(200);
  await game.shot('hits-skill-shot', '화염구가 8칸 밖 슬라임에 맞은 순간: 불 타격(불티와 불꽃 혀)');
  await game.send('fxhold off; speed 1; clear');
  await game.context.close();

  note('\n## 타격 이펙트와 피해 숫자 (휴대폰 세로)\n');
  const phone = await open(browser, run, Profiles.phone, url);
  await phone.startSolo();
  await phone.wait(1200);
  await phone.send('goto wild');
  await clearRoom(phone, 9, 6);
  await phone.send('monsters hold; heal; face 1 0; fxhold 0.14; ' + HitElements.map((e, i) => `hit ${e} ${-2.4 + (i % 5) * 1.2} ${i < 5 ? 5 : 3.6} 0 0${i % 2 ? ' strong' : ''}`).join('; ') +
    '; ' + HitNumbers.replace(/-4 1\.5/g, '0 -3') + '; hit plain -1.5 1.5 180 9 mine; hit plain 1.5 1.5 0 128 strong');
  await phone.wait(300);
  const small = await phone.state();
  check(small.hitFx >= 10 && small.numberSlots === 5, `휴대폰 세로에서도 타격과 숫자가 놓인다 (이펙트 ${small.hitFx}개, 숫자 ${small.numbers}개, 자리 ${small.numberSlots})`);
  await phone.shot('hits-phone', '휴대폰 세로: 위 원소별 타격 0.14초, 가운데 빨강(내가 맞음)과 치명타, 아래 한 몸의 숫자 다섯');
  await phone.send('fxhold off; monsters go');
  await phone.context.close();
}

// ---------------------------------------------------------------- 일반 몬스터의 예고·탄·장판 (E5, Docs/EffectsRework.md 9절)
// The four the mock-ups showed, all at once round the player: a fan of crystal shots (aim lines), a thrown sac of
// spores (the pool it leaves), a trampling charge (arrowed path, dust) and a wall of fire (a line, then burning pools).
const MobWarnRows = [
  ['crystal_shooter', 'spray', -5, 2.6],
  ['spore_shooter', 'spore_sac', -5, -2.6],
  ['frost_mammoth', 'trample', 6, 3.2],
  ['demon_caster', 'fire_wall', 5, -3],
];

async function mobWarnScene(game, tag, hold) {
  // (heal 5000: the player outlives the four blows, so the pictures after them are not of a fallen one.)
  await game.send('fxhold off; speed 1; clear; monsters hold; heal 5000; face 1 0');
  await game.wait(600);
  for (const [id, , dx, dy] of MobWarnRows) await game.send(`mob ${id} spawn ${dx} ${dy}`);
  // As if a boss had called them: their marks show as before (an ordinary one's show only for the very big attacks,
  // Docs/MonsterWarnings.md), so the pictures of each shape are still looked at.
  await game.send(MobWarnRows.map(([id]) => `mob ${id} boss`).join('; '));
  await game.wait(300);
  await game.send(MobWarnRows.map(([id]) => `mob ${id} face`).join('; '));
  await game.send(MobWarnRows.map(([id, attack]) => `mob ${id} use ${attack}`).join('; '));
  // The shortest wind-up (the fan's) is 0.6 s: the world is held a moment in, and the screen given time to catch up.
  await game.wait(hold);
  await game.send('speed 0');
  await game.wait(250);
  const st = await pollState(game, t => t.mobWarnsShown >= 3 && t.aimDots > 0, 3000);
  check(st.mobWarnsShown >= 3, `${tag}: 예고 셋(던지기 원, 돌진 길, 불 벽 선)이 도형 그림으로 그려진다 (${st.mobWarnsShown}개, ${st.mobs})`);
  check(st.aimDots > 0 && st.aimDots <= 72, `${tag}: 부채 사격의 조준선이 깔린다 (${st.aimDots}점, 한도 72)`);
  check(st.mobFxPieces <= 420, `${tag}: 넷이 함께 예고해도 화면 조각 한도 안 (${st.mobFxPieces}/420)`);
  return st;
}

async function mobwarn(browser) {
  note('\n## 일반 몬스터의 예고·탄·장판 (E5, PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto wild');
  await clearRoom(game, 12, 7);
  await mobWarnScene(game, 'PC', 200);
  await game.shot('mobwarn-together', '넷이 함께 예고: 왼쪽 위 결정 부채(조준선), 왼쪽 아래 포자 주머니(원), 오른쪽 위 짓밟기 돌진(노란 길과 화살표), 오른쪽 아래 불 벽(붉은 선)');
  // The shots leave, the charge runs, the sac and the wall land.
  await game.send('speed 1');
  let st = await pollState(game, t => t.mobShots > 0 && t.enemyShots > 0, 3000);
  check(st.enemyShots > 0 && st.mobShots > 0, `결정 가시가 원소 그림(적의 탄)으로 난다 (${st.enemyShots}발, 몬스터 탄 ${st.mobShots})`);
  check(st.muzzleFlashes > 0, `쏘는 순간 쏜 자리에 섬광이 놓인다 (${st.muzzleFlashes}번)`);
  await game.send('speed 0');
  await game.wait(250);
  await game.shot('mobwarn-shots', '결정 가시가 나는 순간(붉은 테, 꼬리)');
  await game.send('speed 1');
  st = await pollState(game, t => t.mobRushes > 0, 3000);
  check(st.mobRushes > 0, `돌진하는 몸에 먼지와 속도 줄이 붙는다 (${st.mobRushes}마리)`);
  await game.send('speed 0');
  await game.wait(250);
  await game.shot('mobwarn-rush', '짓밟으며 돌진: 발밑 먼지와 속도 줄');
  await game.send('speed 1');
  st = await pollState(game, t => t.mobPoolsShown >= 2, 4000);
  check(st.mobPoolsShown >= 2, `포자 웅덩이와 불 벽이 바닥에 남는다 (${st.mobPoolsShown}개)`);
  check(st.skillFxLights <= 12, `바닥 빛은 화면 12개까지 (${st.skillFxLights})`);
  await game.wait(300);
  await game.send('speed 0');
  await game.wait(250);
  st = await game.state();
  check(st.mobFxPieces > 0 && st.mobFxPieces <= 420, `장판의 조각이 한도 안 (${st.mobFxPieces}/420)`);
  check(st.poolBands >= 1, `불 벽이 남긴 장판은 원 여럿이 아니라 띠 하나다 (띠 ${st.poolBands}개, 장판 ${st.mobPoolsShown}개)`);
  check(st.mobShapeBlows >= 1, `불 벽(선)이 예고와 같은 모양으로 터졌다 (${st.mobShapeBlows}번)`);
  await game.shot('mobwarn-pools', '남은 것: 포자 웅덩이와 불 벽(띠 하나, 띠 둘레의 붉은 점선 테, 바닥 빛)');
  await game.send('speed 1; clear');
  // F2: a wedge lands as its warning's shape in what the kind is made of: a plain slime's bite in its own colour, a
  // myconid's smash in spores, a stalker's cleave in the void's violet.
  {
    const before = (await game.state()).mobShapeBlows;
    await game.send('clear; heal 5000; monsters hold; face 1 0; spawn slime 1.3 1.2 5000; spawn myconid 2 -1.4 5000; spawn abyss_stalker -2.2 0.4 5000');
    await game.wait(300);
    await game.send('mob slime face; mob myconid face; mob abyss_stalker face; fxhold 0.14; mob slime use bite; mob myconid use spore_smash; mob abyss_stalker use cleave');
    const landed = await pollState(game, t => t.mobShapeBlows >= before + 3, 4000);
    check(landed.mobShapeBlows >= before + 3, `부채꼴 셋(무색·포자·공허)이 예고와 같은 모양으로 터진다 (${landed.mobShapeBlows - before}번)`);
    check(landed.mobFxPieces <= 420, `부채꼴 착지의 조각이 화면 한도 안 (${landed.mobFxPieces}/420)`);
    await game.wait(250);
    await game.shot('mobwarn-shape-blows', '부채꼴 착지 0.14초: 슬라임(제 색), 버섯 병사(포자 보라), 심연 추적자(공허 보라)');
    await game.send('fxhold off; clear');
  }
  {
    // F3: the line follows its target while it moves. The host is held in the wind-up (speed 0 stops the host, not
    // the player's own steps), the player walks down with the keys, and the line turns after them.
    await pollState(game, t => t.bossShots === 0, 5000);
    await game.send('clear; heal; monsters hold; face 1 0; spawn crystal_wisp 4 1.5 5000; mob crystal_wisp boss; mob crystal_wisp use prism');
    await game.wait(350);
    await game.send('speed 0');
    await game.wait(250);
    const first = await game.state();
    await game.page.keyboard.down('s');
    await game.wait(700);
    await game.page.keyboard.up('s');
    await game.wait(150);
    const walked = await game.state();
    const turned = Math.abs(((walked.targetAimWay - first.targetAimWay + 540) % 360) - 180);
    check(first.targetAims > 0 && walked.targetAims > 0 && turned > 4, `한 발짜리 조준선이 움직이는 대상을 따라간다 (${first.targetAimWay}도 → ${walked.targetAimWay}도, ${turned.toFixed(1)}도 돌았다, ${walked.targetAims}줄)`);
    await game.shot('mobwarn-aim-follows', '수정 정령의 조준선: 예고 중에 아래로 걸은 뒤에도 나를 향한다');
    await game.send('speed 1; clear');
    await game.wait(400);
  }
  // A single shot (a bouncing or a returning one) is aimed as it leaves: the host says whom it is for and the line
  // goes to them through the wind-up (0.113.0, Docs/EffectsRework.md 14절); then the shot flies along it.
  for (const [id, attack, name] of [['crystal_wisp', 'prism', '수정 정령의 튕기는 빛'], ['void_wisp', 'orb', '공허 정령의 돌아오는 구슬']]) {
    await pollState(game, t => t.bossShots === 0, 5000);
    await game.send(`clear; heal; monsters hold; face 1 0; spawn ${id} 4 1.5 5000; mob ${id} boss; mob ${id} use ${attack}`);
    // Held partway into the wind-up (reading the state takes longer than the wind-up lasts).
    await game.wait(350);
    await game.send('speed 0');
    await game.wait(250);
    const aimed = await game.state();
    check(aimed.targetAims > 0 && aimed.aimDots > 0 && aimed.bossShots === 0, `${name}: 쏘기 전에 나를 겨눈 조준선이 나온다 (${aimed.targetAims}줄, ${aimed.aimDots}점, 방향 ${aimed.targetAimWay}도, 아직 탄 ${aimed.bossShots}발)`);
    if (id === 'crystal_wisp') await game.shot('mobwarn-single-aim', `${name} 예고: 나를 따라오는 붉은 점선 한 줄`);
    // On in single ticks until the shot is out, so it is read before it reaches anyone or any wall.
    let shot = aimed;
    for (let i = 0; i < 40 && !String(shot.enemyShotWays || '').length; i++) {
      await game.send('speed 1');
      await game.wait(40);
      await game.send('speed 0');
      await game.wait(120);
      shot = await game.state();
    }
    const ways = String(shot.enemyShotWays || '').split(' ').filter(Boolean).map(Number);
    const off = ways.length ? Math.min(...ways.map(w => Math.abs(((w - shot.targetAimWay + 540) % 360) - 180))) : 999;
    check(off < 6, `${name}: 탄이 조준선을 따라 난다 (선 ${shot.targetAimWay}도, 탄 ${ways.join(' ') || '없음'}도)`);
    await game.send('speed 1');
    const after = await pollState(game, t => t.targetAims === 0, 2000);
    check(after.targetAims === 0, `${name}: 쏜 뒤에는 조준선이 없다`);
  }
  await game.send('monsters go; clear');
  await game.context.close();

  note('\n## 일반 몬스터의 예고 (E5, 휴대폰 세로)\n');
  const phone = await open(browser, run, Profiles.phone, url);
  await phone.startSolo();
  await phone.wait(1200);
  await phone.send('goto wild');
  await clearRoom(phone, 12, 7);
  await mobWarnScene(phone, '휴대폰', 200);
  await phone.shot('mobwarn-phone', '휴대폰 세로: 넷이 함께 예고');
  await phone.send('speed 1; clear');
  await phone.context.close();
}

// ---------------------------------------------------------------- 적의 탄 (E2, Docs/EffectsRework.md 7절)
// Nine elements a row of three flying right, over a warning; a player's orbs beside them to tell them from.
const ShotRows = [0, 1, 2, 3, 4, 5, 6, 7, 8].map(e => `shots ${e} ${-9 + (e % 3) * 6.5} ${3.4 - Math.floor(e / 3) * 2.6} ${e % 3 === 1 ? 20 : e % 3 === 2 ? -25 : 0} 3 0`);

// A boss's line in the state's "bosses" (id:health:phase:state:attack:tell), and whether it is winding an attack up.
const bossOf = (t, id) => String(t.bosses || '').split(' ').find(b => b.startsWith(id + ':')) || '-';
const windingUp = (t, id) => bossOf(t, id).split(':')[3] === 'Telegraph';

async function shots(browser) {
  note('\n## 적의 탄: 원소별 모습·꼬리·소멸·조준선 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto wild');
  await clearRoom(game, 12, 7);
  await game.send('monsters hold; heal; face 1 0');
  await game.send('warn circle -2.2 0.8 2.2 0 0 0.6; warn line 2 -1.8 6 1.3 0 0.6; ' + ShotRows.join('; ') + '; shots -1 -8 -4.2 0 3 0; shots 0 -8 -5.4 0 3 0');
  await game.wait(400);
  let st = await game.state();
  check(st.enemyShots === 30, `적의 탄 서른 발이 원소 그림으로 그려진다 (${st.enemyShots}발: 불씨·돌·결정·모래·불·용암·공허·물·망령, 예고 위 포함)`);
  await game.shot('shots-elements', '원소 아홉(왼쪽 위부터 불씨·돌·결정 / 모래·불·용암 / 공허·물·망령), 아래 두 줄은 플레이어 구슬(위)과 적의 탄(아래)');
  await game.send('fxhold 0.07; shots clear');
  st = await pollState(game, t => t.shotEnds > 0 && t.enemyShots === 0, 2000);
  check(st.shotEnds === 30 && st.enemyShots === 0, `탄이 사라진 자리마다 고리와 파편 (${st.shotEnds}개, 남은 탄 ${st.enemyShots})`);
  await game.shot('shots-ends', '사라진 0.07초: 고리와 파편');
  await game.send('fxhold off');
  st = await pollState(game, t => t.shotEnds === 0, 2000);
  check(st.shotEnds === 0, `소멸 이펙트는 0.24초 뒤 남지 않는다 (${st.shotEnds}개)`);
  await game.send('warn clear; shots aim -4 1 0 5 50 0.35; shots aim 3 -1 200 3 40 0.9');
  await game.wait(300);
  st = await game.state();
  check(st.aimDots > 20 && st.aimDots <= 72, `조준선 점선이 깔린다 (${st.aimDots}점, 한도 72)`);
  await game.shot('shots-aim', '조준선: 왼쪽은 예고 35%(다섯 갈래), 오른쪽은 90%(세 갈래)');
  await game.send('shots clear');
  st = await pollState(game, t => t.aimDots === 0, 1500);
  check(st.aimDots === 0, `예고가 끝나면 조준선이 사라진다 (${st.aimDots}점)`);

  // The real ones: a boss's volley in its own element, the largest storm, and the lines before an aimed throw.
  await game.send('monsters go; equip void_sword void_helmet void_armor void_boots; heal');
  for (const [id, attack, name, least] of [['cave_warden', 'rock_burst', '동굴 수호자의 돌 파편', 6], ['lava_titan', 'magma_ring', '용암 거인의 용암 고리', 8]]) {
    await game.send(`heal; goto boss ${id}`);
    await game.until(t => has(t.banner, '등장') || has(t.entrance, '등장'), 6000, game.texts);
    await game.wait(1500);
    // The boss is awake and fights on by itself between what the check tells it to do (2026-11-27: one run in two
    // failed here by a rock of its own burst flying along the new line, or by its next wind-up's lines showing "after
    // the shot"). So: told to attack only once nothing of its own is in the air, and afterwards lines count only when
    // it is not winding up again.
    await pollState(game, t => t.bossShots === 0 && !windingUp(t, id), 8000);
    await game.send(`heal; boss ${id} use ${attack}`);
    // Before the shots: the lines of a burst all the way round, at the angle the host settled as the wind-up began
    // (0.113.0, Docs/EffectsRework.md 14절); then a shot flies along the first line.
    // Held a third of a second into the wind-up (reading the state takes longer than the wind-up lasts).
    await game.wait(300);
    await game.send('speed 0');
    await game.wait(250);
    const lined = await game.state();
    const mine = t => String(t.enemyShotWays || '').split(' ').filter(Boolean).map(Number).filter(w => Math.abs(((w - t.roundAimLast + 540) % 360) - 180) < 3).length;
    check(lined.roundAim >= 0 && lined.aimDots > 0 && mine(lined) === 0, `${name}: 쏘기 전에 사방 조준선이 나온다 (시작 각도 ${lined.roundAim}도, ${lined.aimDots}점, 그 줄을 나는 탄 ${mine(lined)}발)`);
    if (id === 'cave_warden') await game.shot(`shots-${id}-round-aim`, `${name} 예고: 탄마다 붉은 점선(쏘기 전)`);
    await game.send('speed 1');
    const flying = await pollState(game, t => t.enemyShots >= least && mine(t) > 0, 3000);
    check(flying.enemyShots >= least, `${name}: 탄이 원소 그림으로 난다 (화면 ${flying.enemyShots}발, 호스트 ${flying.bossShots}발)`);
    check(flying.muzzleFlashes > 0 && flying.muzzleShots >= least, `${name}: 쏘는 순간 보스 둘레에 섬광·고리가 한 번 놓인다 (${flying.muzzleFlashes}번, 마지막은 ${flying.muzzleShots}발 몫)`);
    const ways = String(flying.enemyShotWays || '').split(' ').filter(Boolean).map(Number);
    const off = ways.length ? Math.min(...ways.map(w => Math.abs(((w - flying.roundAimLast + 540) % 360) - 180))) : 999;
    check(off < 3, `${name}: 탄이 조준선을 따라 난다 (첫 줄 ${flying.roundAimLast}도, 가장 가까운 탄과 ${off.toFixed(1)}도 차이, 탄 ${ways.length}발)`);
    await game.shot(`shots-${id}`, `${name}이 날아가는 중`);
    // The lines are gone once the shots are out: looked for from the moment they fly. Lines seen while the boss winds
    // up again are its next burst's, rightly there (the old check read them seconds later and failed on those).
    const fired = await pollState(game, t => t.roundAim < 0, 3000);
    check(fired.roundAim < 0 || windingUp(fired, id), `${name}: 쏜 뒤에는 조준선이 없다 (${fired.roundAim}, 보스 ${bossOf(fired, id)})`);
    const ended = await pollState(game, t => t.shotEnds > 0, 5000);
    check(ended.shotEnds > 0, `${name}: 벽·수명에서 고리와 파편으로 사라진다 (${ended.shotEnds}개)`);
  }
  {
    // The bosses' wind-ups and entrances throw pieces where they threw square dots. (F2 also looked here at a spiral's
    // later volleys being lined up: no boss's own attack is of that shape since Morg's files took his whirl's place.)
    await game.send('heal; goto boss mad_general');
    await game.until(t => has(t.banner, '등장') || has(t.entrance, '등장'), 6000, game.texts);
    await game.wait(1500);
    await game.send('heal; boss mad_general use ember_spiral');
    await game.wait(900);
    const bits = await game.state();
    check(bits.bitsThrown > 0, `보스의 예고·입장에서 사각 점 대신 조각이 튄다 (${bits.bitsThrown}개)`);
  }
  await game.send('heal; goto boss vein_eater');
  await tended(game);
  await game.until(t => has(t.banner, '등장') || has(t.entrance, '등장'), 9000, game.texts);
  await game.wait(1500);
  await game.send('heal; boss vein_eater use rock_throw');
  const aimed = await pollState(game, t => t.aimDots > 0, 2000);
  check(aimed.aimDots > 0, `그룸의 바위 던지기: 쏘기 전에 세 갈래 조준선 (${aimed.aimDots}점)`);
  await game.wait(350);
  await game.shot('shots-vein-aim', '그룸의 바위 던지기 예고: 조준선 세 갈래');
  const thrown = await pollState(game, t => t.bossShots > 0, 3000);
  check(thrown.bossShots > 0 && thrown.enemyShots === 0, `그룸의 바위는 제 그림 그대로다 (호스트 ${thrown.bossShots}발, 원소 그림 ${thrown.enemyShots}발)`);
  {
    // F3 (0.114.0): the rocks a burrow flings are lined up before it comes up, from the circle it marked (where it
    // will come up), and fly along those lines.
    await pollState(game, t => t.bossShots === 0 && !windingUp(t, 'vein_eater'), 8000);
    const had = (await game.state()).landAims;
    await game.send('heal; boss vein_eater use burrow');
    await game.wait(500);
    await game.send('speed 0');
    await game.wait(250);
    const dug = await game.state();
    check(dug.landAims > had && dug.roundAim >= 0 && dug.aimDots > 0, `그룸의 파고들기: 솟기 전에 바위 여덟의 조준선이 솟을 자리에서 나온다 (시작 각도 ${dug.roundAim}도, ${dug.aimDots}점, 보스에게서 ${dug.landAimAway}칸)`);
    await game.shot('shots-burrow-aim', '그룸의 파고들기 예고: 솟을 자리(붉은 원)에서 바위마다 붉은 점선');
    await game.send('speed 1');
    const up = await pollState(game, t => t.bossShots >= 8, 4000);
    check(up.bossShots >= 8, `그룸의 파고들기: 솟으며 바위가 난다 (호스트 ${up.bossShots}발)`);
    const gone = await pollState(game, t => t.roundAim < 0, 3000);
    check(gone.roundAim < 0 || windingUp(gone, 'vein_eater'), `그룸의 파고들기: 솟은 뒤에는 조준선이 없다 (${gone.roundAim})`);
  }
  await game.context.close();

  note('\n## 적의 탄 (휴대폰 세로)\n');
  const phone = await open(browser, run, Profiles.phone, url);
  await phone.startSolo();
  await phone.wait(1200);
  await phone.send('goto wild');
  await clearRoom(phone, 9, 6);
  await phone.send('monsters hold; heal; face 1 0; warn circle 0 2.5 2 0 0 0.6; shots 2 -3 4 0 3 0; shots 5 -3 2.5 0 3 0; shots 6 -3 1 0 3 0; shots 7 -3 -1.5 0 3 0; shots -1 -3 -3 0 3 0; shots aim 0 -5.5 90 3 40 0.7');
  await phone.wait(400);
  st = await phone.state();
  check(st.enemyShots === 12 && st.aimDots > 0, `휴대폰 세로에서도 탄과 조준선이 그려진다 (탄 ${st.enemyShots}, 점 ${st.aimDots})`);
  await phone.shot('shots-phone', '휴대폰 세로: 결정·용암·공허·물 탄과 플레이어 구슬, 조준선');
  await phone.send('shots clear; warn clear; monsters go');
  await phone.context.close();
}

// ---------------------------------------------------------------- 공용 폭발 (이펙트 개편 E3)
// The rework's blast (FxLayers.Blast, Docs/EffectsRework.md 8): a fireball's and a meteor's landings put beside the
// player and held at each phase: the flash, the swelling ball, the hollowing, the smoke, what is left on the floor.
// Each within an effect's pieces, lighting the floor with at most three lights of its own; then a real fireball.
async function blast(browser) {
  note('\n## 공용 폭발: 화염구·유성 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto wild');
  await clearRoom(game, 12, 7);
  await game.send('monsters hold; heal; face 1 0');
  const phases = [[0.03, '흰 번쩍임'], [0.12, '부푸는 불덩이'], [0.26, '속부터 연기로 비워짐'], [0.5, '오르는 연기와 그을음'], [1.0, '바닥 흔적']];
  for (const [age, what] of phases) {
    await game.send(`fxhold ${age}; blast fireball -4.5 1 1.2; blast meteor 3 0.5 2.6`);
    const s = await pollState(game, st => st.skillFx >= 2 && st.skillFxPieces > 0);
    check(s.skillFx >= 2 && s.skillFxPieces > 0 && s.skillFxPieces <= 180, `${age}초(${what}): 두 폭발이 한도 안에서 그려진다 (효과 ${s.skillFx}개, 조각 ${s.skillFxPieces}개, 한도 90×2)`);
    if (age < 0.45) {
      const lit = await pollState(game, st => st.skillFxLights > 0, 1500);
      check(lit.skillFxLights >= 2 && lit.skillFxLights <= 6, `${age}초: 바닥 빛이 폭발마다 3개 이하로 켜진다 (${lit.skillFxLights}개)`);
    }
    await game.wait(250);
    await game.shot(`blast-${String(age).replace('.', '_')}`, `왼쪽 화염구(1.2칸)·오른쪽 유성(2.6칸) ${age}초: ${what}`);
    await game.send('fxhold off');
    await pollState(game, st => st.skillFx === 0, 3000);
  }
  const over = await pollState(game, st => st.skillFx === 0 && st.skillFxLights === 0, 3000);
  check(over.skillFx === 0 && over.skillFxLights === 0, `폭발이 1.4초 안에 끝나고 빛도 꺼진다 (효과 ${over.skillFx}개, 빛 ${over.skillFxLights}개)`);
  // Twelve lights on screen at most, however many blasts.
  await game.send('fxhold 0.12; ' + [0, 1, 2, 3, 4, 5].map(i => `blast fireball ${-6 + i * 2.4} ${i % 2 ? 2 : -2} 1.2`).join('; '));
  const many = await pollState(game, st => st.skillFx >= 6 && st.skillFxLights > 0);
  check(many.skillFxLights > 0 && many.skillFxLights <= 12, `폭발 여섯: 바닥 빛은 화면 12개까지 (${many.skillFxLights}개, 조각 ${many.skillFxPieces}개)`);
  await game.send('fxhold off');
  await pollState(game, st => st.skillFx === 0, 3000);
  // A real fireball, thrown by the skill itself, lands with the same blast.
  await game.send('monsters go; classes fire_mage; xp 21300; teach 2; heal; clear');
  await game.wait(800);
  const slot = Math.max(0, (await game.inventory()).skills.split(',').indexOf('fireball'));
  await game.send('heal; mana 100; spawn slime 5 0 5000; face 1 0');
  await game.wait(400);
  await game.send(`skill ${slot}`);
  await pollState(game, st => st.projectiles > 0, 2000);
  await pollState(game, st => st.projectiles === 0, 4000);
  const landed = await pollState(game, st => st.skillFxLights > 0, 1500);
  check(landed.skillFxLights > 0, `진짜 화염구가 닿은 곳에서 새 폭발이 빛을 낸다 (빛 ${landed.skillFxLights}개, 조각 ${landed.skillFxPieces}개)`);
  await game.context.close();

  note('\n## 공용 폭발 (휴대폰 세로)\n');
  const phone = await open(browser, run, Profiles.phone, url);
  await phone.startSolo();
  await phone.wait(1200);
  await phone.send('goto wild');
  await clearRoom(phone, 9, 6);
  await phone.send('monsters hold; heal; face 1 0; fxhold 0.12; blast fireball -1.5 3 1.2; blast meteor 0.5 -2.5 2.6');
  const small = await pollState(phone, st => st.skillFx >= 2 && st.skillFxPieces > 0);
  check(small.skillFxPieces > 0 && small.skillFxPieces <= 180, `휴대폰 세로: 두 폭발이 그려진다 (조각 ${small.skillFxPieces}개)`);
  await phone.wait(250);
  await phone.shot('blast-phone', '휴대폰 세로: 위 화염구, 아래 유성 0.12초');
  await phone.send('fxhold off; monsters go');
  await phone.context.close();
}

// ---------------------------------------------------------------- 직업 열여섯의 새 이펙트 (2026-12-27, Docs/PlayerMotion.md)
// What the classes' effects cost and cover (reported, not lowered). Every active skill and both ultimates of every class
// really cast among sturdy slimes, each one's most pieces at once and the time the game took to lay them out (fxmeter);
// the same skills in a row with the effects on and off (feel skillfx off), for the frames' length against each other: the
// headless browser draws without a graphics card, so only the difference says anything. Then four players' ultimates at
// once; and boss warnings under each ultimate and each class's largest skill, held at its fullest: how much of what the
// warnings change on the screen is still there. CLASSFX=warrior,priest runs those classes alone.
const ClassFx = {
  // class: [name, [ultimate, radius, fullest at (seconds)] twice, its largest skill the same]
  warrior: ['기사', ['bulwark', 6, 1.27], ['judgement_sword', 3.5, 0.43], ['ground_slam', 3, 0.33]],
  fire_mage: ['화염술사', ['meteor_shower', 1.8, 0.42], ['phoenix_descent', 1, 1.23], ['ignite', 6, 0.45]],
  archer: ['궁수', ['arrow_storm', 6, 1.62], ['sky_piercer', 0, 1.27], ['arrow_rain', 3, 0.53]],
  summoner: ['소환사', ['phantom_king', 3, 2.32], ['spirit_legion', 6, 2.78], ['spirit_blast', 2.6, 0.27]],
  storm_caller: ['전격술사', ['thunder_god', 2, 3.27], ['thunder_storm', 1.2, 3.42], ['current_chain', 4, 0.25]],
  cryomancer: ['빙결술사', ['absolute_zero', 7, 0.85], ['glacier', 3, 0.43], ['shatter', 5, 0.47]],
  priest: ['프리스트', ['resurrection', 20, 3.03], ['heavens_grace', 6, 1.17], ['great_heal', 20, 0.92]],
  berserker: ['광전사', ['blood_frenzy', 0, 0.88], ['ground_rift', 0.75, 1.88], ['chain_pull', 0.6, 0.55]],
  rogue: ['도적', ['shadow_execution', 7, 1.23], ['smoke_storm', 5, 2.18], ['assassinate', 1.6, 0.5]],
  samurai: ['사무라이', ['issen', 10, 0.97], ['senbonzakura', 5, 0.47], ['triple_draw', 4, 0.82]],
  necromancer: ['네크로맨서', ['army_of_dead', 0, 1.45], ['soul_harvest', 6, 3.5], ['plague', 3.5, 0.62]],
  druid: ['드루이드', ['ancient_treant', 6, 3.68], ['dragon_awakening', 3, 1.45], ['nature_wrath', 4, 0.47]],
  monk: ['몽크', ['hundred_fists', 1.8, 2.43], ['shadowless_step', 6, 1.93], ['ki_burst', 3.5, 0.4]],
  warden: ['결계사', ['sanctuary', 6, 3.23], ['net_of_heaven', 7, 3.23], ['ward_burst', 3, 0.43]],
  bard: ['음유시인', ['grand_chorus', 0, 2.57], ['requiem', 7, 3.35], ['encore', 6, 0.6]],
  chronomancer: ['시간술사', ['time_stop', 12, 2.52], ['regression', 0, 0.75], ['haste_field', 4, 0.67]],
};
const ClassFxPassives = ['frenzy', 'slaughter', 'evasion_mastery', 'lord_of_dead', 'dual_ward', 'harmony', 'hourglass'];

// How much of what the warnings change on the screen (b against a, without them) is still there under an effect (d with
// them, c without): the change left over the change there was, over the ground the warnings mark. 100 is all of it.
async function warningLeft(page, pictures) {
  return page.evaluate(async sources => {
    const [a, b, c, d] = await Promise.all(sources.map(async source => {
      const picture = await createImageBitmap(await (await fetch('data:image/png;base64,' + source)).blob());
      const canvas = new OffscreenCanvas(picture.width, picture.height), pen = canvas.getContext('2d', { willReadFrequently: true });
      pen.drawImage(picture, 0, 0);
      return pen.getImageData(0, 0, canvas.width, canvas.height).data;
    }));
    let was = 0, left = 0, ground = 0, gone = 0;
    const apart = (x, y, i) => Math.abs(x[i] - y[i]) + Math.abs(x[i + 1] - y[i + 1]) + Math.abs(x[i + 2] - y[i + 2]);
    for (let i = 0; i < a.length; i += 4) {
      const before = apart(a, b, i);
      if (before < 24) continue;
      const after = Math.min(before, apart(c, d, i));
      ground++;
      was += before;
      left += after;
      if (after < before * 0.25) gone++;
    }
    return { ground, left: was ? (100 * left) / was : 0, gone: ground ? (100 * gone) / ground : 0 };
  }, pictures);
}

async function classfx(browser) {
  const only = (process.env.CLASSFX || '').split(',').filter(c => c);
  const parts = (process.env.CLASSFXPARTS || 'cast,party,warn').split(',');
  const classes = Object.keys(ClassFx).filter(c => !only.length || only.includes(c));
  for (const name of profile ? [profile] : ['pc', 'phone']) {
    const pc = name === 'pc';
    note(`\n## 직업 열여섯의 이펙트 (${name})\n`);
    const game = await open(browser, run, Profiles[name], url);
    await game.startSolo('playtest', false, classes[0]);
    await game.wait(1200);
    await game.send('xp 400000; goto wild; monsters hold');
    const w = pc ? 12 : 7;
    await clearRoom(game, w, 7);
    const measured = async (commands, ms) => {
      await game.send(`fxmeter on; ${commands}`);
      await game.wait(ms);
      await game.send('fxmeter off');
      return (await game.state()).fxMeter;
    };
    const mean = m => (m.frames ? (1000 * m.seconds) / m.frames : 0);
    const laid = m => (m.frames ? m.lay / m.frames : 0);
    const slimes = 'clear; spawn slime 2 0 50000; spawn slime -1.4 1.2 50000; spawn slime 0.6 -1.8 50000; spawn slime 3.5 1 50000';
    const cost = [];
    if (parts.includes('cast')) {
      for (const cls of classes) {
        const [title, first, second] = ClassFx[cls];
        // From open ground each time: a dash or a summon of the class before may have moved the player or stay about.
        // The class before's ranks go back too (resetskills): they would leave no points for this one's ultimates.
        await game.send(`fxhold off; feel skillfx on; classes ${cls}; resetskills; teach 5; goto wild`);
        await clearRoom(game, w, 7);
        const seen = {}, rows = { on: [], off: [] };
        // The necromancer's raising and bursting are paid in souls (or corpses), the warden's wards in ward strength
        // (the sanctuary 60 of it): full of them before each.
        const souls = async () => {
          if (cls !== 'necromancer' && cls !== 'warden') return;
          await game.send('mechanic 99');
          await game.until(s => s.mechanicClient === s.mechanicValue, 2000);
        };
        for (const order of EverySkill) {
          await game.send(`classes ${cls} ${order}; teach 5; heal; mana 1000; ${slimes}; face 1 0`);
          await game.wait(700);
          const slots = (await game.inventory()).skills.split(',');
          const fresh = slots.map((id, slot) => [id, slot]).filter(([id]) => id && !(id in seen) && !ClassFxPassives.includes(id));
          if (!fresh.length) continue;
          for (const [id, slot] of fresh) {
            await souls();
            seen[id] = await measured(`heal; mana 1000; skill ${slot}`, 1000);
            if (id === ClassFx[cls][3][0]) await game.shot(`classfx-${cls}-skill-${name}`, `${title} ${id}`);
          }
          // The same ones again in a row, with the effects and without.
          for (const how of ['on', 'off']) {
            await game.send(`feel skillfx ${how}; teach 5; heal; mana 1000; ${slimes}; face 1 0`);
            await game.wait(900);
            await game.send('fxmeter on');
            for (const [id, slot] of fresh) {
              // A form puts its own skills in the slots: the rest of the row would not go off.
              if (/_form$/.test(id)) continue;
              await souls();
              await game.send(`mana 1000; skill ${slot}`);
              await game.wait(220);
            }
            await game.wait(500);
            await game.send('fxmeter off');
            rows[how].push((await game.state()).fxMeter);
          }
          await game.send('feel skillfx on');
        }
        // A druid's wolf and bear have skills of their own, in the slots once the form is on.
        for (const form of cls === 'druid' ? ['wolf_form', 'bear_form'] : []) {
          await game.send(`classes druid 0,1,2,3,4,5; teach 5; heal; mana 1000; ${slimes}; face 1 0`);
          await game.wait(700);
          await game.send(`skill ${form === 'wolf_form' ? 1 : 2}`);
          const s = await game.until(t => t.form > 0, 3000);
          await game.wait(600);
          for (const [slot, id] of ((s && s.slotSkills) || '').split(',').entries())
            if (id && !(id in seen) && !ClassFxPassives.includes(id)) seen[id] = await measured(`heal; mana 1000; skill ${slot}`, 1000);
          await game.send('skill 0');
          await game.until(t => t.form === 0, 2000);
        }
        const none = Object.entries(seen).filter(([, m]) => m.pieces === 0).map(([id]) => id);
        const count = Object.keys(seen).length;
        // Eleven skills a class but its passives (one, two for the berserker).
        const actives = { berserker: 9, rogue: 10, necromancer: 10, warden: 10, bard: 10, chronomancer: 10 }[cls] || 11;
        check(count === actives && none.length === 0, `${name} ${title}: 배운 기술 ${count}/${actives}개가 모두 그려진다${none.length ? ` (안 그려진 것: ${none.join(', ')})` : ''}`);
        note(`  - 기술마다 조각 최대: ${Object.entries(seen).map(([id, m]) => `${id} ${m.pieces}`).join(', ')}`);
        const sum = list => list.reduce((all, m) => ({ frames: all.frames + m.frames, seconds: all.seconds + m.seconds, lay: all.lay + m.lay, worstLay: Math.max(all.worstLay, m.worstLay),
          worstFrame: Math.max(all.worstFrame, m.worstFrame), hitches: all.hitches + m.hitches, pieces: Math.max(all.pieces, m.pieces), drawn: all.drawn + m.drawn, draw: all.draw + m.draw }));
        const on = sum(rows.on), off = sum(rows.off);
        cost.push([`${title} 연달아`, on, off]);
        for (const [id] of [first, second]) {
          await game.send(`fxhold off; unlearn ${first[0]}; unlearn ${second[0]}; learn ${id}; heal; mana 1000; ${slimes}; face 1 0`);
          await game.until(s => s.ultimate === id, 4000);
          const both = {};
          for (const how of ['on', 'off']) {
            const before = (await game.state()).ultimatesUsed || 0;
            // The client counts its own cooldown and mana: it takes the button only once the host's word has come.
            await game.send(`feel skillfx ${how}; ultimate ready; heal; mana 1000`);
            await game.until(s => s.ultimateTicks === 0 && s.ultimateClientSeconds <= 0, 4000);
            await souls();
            await game.wait(300);
            await game.send('fxmeter on; ultimate');
            await game.wait(how === 'on' ? 2200 : 4200);
            if (how === 'on') {
              await game.shot(`classfx-${cls}-${id}-${name}`, `${title} 필살기 ${id}`);
              await game.wait(1700);
            }
            await game.send('fxmeter off');
            const s = await game.state();
            both[how] = s.fxMeter;
            if (how === 'on') check((s.ultimatesUsed || 0) > before && both.on.pieces > 0, `${name} ${title} ${id}: 필살기가 나가고 그려진다 (조각 최대 ${both.on.pieces})`);
          }
          await game.send('feel skillfx on; monsters hold');
          cost.push([`${title} ${id}`, both.on, both.off]);
        }
      }
    }
    if (parts.includes('party')) {
      // Four players' ultimates at once beside each other over the same floor, for the screen's limit and its worst frames.
      const heavy = [['thunder_storm', 1.2], ['grand_chorus', 0], ['spirit_legion', 6], ['resurrection', 20], ['sanctuary', 6], ['absolute_zero', 7], ['ground_rift', 0.75], ['army_of_dead', 0]];
      for (const four of [heavy.slice(0, 4), heavy.slice(4)]) {
        const at = pc ? [[-6, 2], [6, 2], [-5, -3], [5, -3]] : [[-2, 4], [2, 4], [-2, -4], [2, -4]];
        await game.send(`fxhold off; warn clear; feel skillfx on; clear; goto wild`);
        await clearRoom(game, w, 7);
        const stage = four.map(([id, r], i) => `castfx ${id} ${at[i][0]} ${at[i][1]} ${r}${i ? ' ally' : ''}`).join('; ');
        const on = await measured(stage, 5200);
        const off = await measured('feel skillfx off', 3000);
        await game.send('feel skillfx on');
        cost.push([`넷의 필살기(${four.map(f => f[0]).join('·')})`, on, off]);
        check(on.pieces > 0 && on.pieces <= 510 + 60, `${name}: 필살기 넷이 겹쳐도 화면 조각 한도 안 (${on.pieces}개)`);
        await game.send(`fxhold 2.5; ${stage}`);
        await pollState(game, s => s.skillFxPieces > 0, 2000);
        await game.wait(500);
        await game.shot(`classfx-party-${four[0][0]}-${name}`, `필살기 넷(${four.map(f => f[0]).join('·')}), 2.5초에 멈춤`);
        await game.send('fxhold off');
      }
    }
    if (cost.length) {
      note('\n| 장면 | 조각 최대 | 놓는 시간 평균/최악 ms | 처음 그린 조각(ms) | 프레임 평균 켬/끔 ms | 최악 켬/끔 ms | 1/15초 넘은 프레임 켬/끔 |');
      note('|---|---|---|---|---|---|---|');
      for (const [title, on, off] of cost) note(`| ${title} | ${on.pieces} | ${laid(on).toFixed(2)} / ${on.worstLay.toFixed(1)} | ${on.drawn} (${on.draw.toFixed(0)}) | ${mean(on).toFixed(1)} / ${mean(off).toFixed(1)} | ${on.worstFrame.toFixed(0)} / ${off.worstFrame.toFixed(0)} | ${on.hitches}/${on.frames} · ${off.hitches}/${off.frames} |`);
      note('');
    }
    if (parts.includes('warn')) {
      await game.send('fxhold off; warn clear; feel skillfx on; clear; goto wild; clock 12 12');
      await clearRoom(game, w, 7);
      await game.send('monsters hold; clear; heal; face 1 0');
      await game.wait(1500);
      const warns = pc ? 'warn ring 0 0 3.4 1.7 0 0.7; warn circle -5.5 2 2 0 0 0.7; warn cone 3 0 4.5 80 0 0.7; warn line -7 -3 14 1.3 0 0.7'
        : 'warn ring 0 0 3 1.5 0 0.7; warn circle 0 4.4 1.6 0 0 0.7; warn cone 0 -3 3.5 80 -90 0.7';
      const seen = [];
      const picture = async () => (await game.page.screenshot()).toString('base64');
      const bare = await picture();
      await game.send(warns);
      await pollState(game, s => s.warnsShown >= 3, 3000);
      await game.wait(300);
      const warned = await picture();
      await game.shot(`classfx-warn-none-${name}`, '이펙트 없이 보스 예고만');
      for (const cls of classes) {
        const [title, ...effects] = ClassFx[cls];
        for (const [id, r, fullest] of effects) {
          await game.send(`warn clear; fxhold ${fullest}; castfx ${id} 0 0 ${r}`);
          await pollState(game, s => s.skillFxPieces > 0, 2000);
          await game.wait(fullest * 1000 + 400);
          const without = await picture();
          await game.send(warns);
          await pollState(game, s => s.warnsShown >= 3, 3000);
          await game.wait(300);
          const under = await picture();
          const left = await warningLeft(game.page, [bare, warned, without, under]);
          seen.push([`${title} ${id}`, left]);
          if (left.left < 70 || id === effects[0][0]) await game.shot(`classfx-warn-${id}-${name}`, `${title} ${id}: 가장 꽉 찬 순간(${fullest}초), 예고 ${left.left.toFixed(0)}%가 남는다`);
          await game.send('fxhold off');
          await pollState(game, s => s.skillFx === 0, 6000);
        }
      }
      check(seen.length === classes.length * 3 && seen.every(([, l]) => l.ground > 2000), `${name}: 예고가 가려지는 정도를 ${seen.length}가지에서 쟀다`);
      note('\n| 이펙트(가장 꽉 찬 순간, 예고 위에) | 예고가 남은 정도 % | 거의 안 보이는 넓이 % |');
      note('|---|---|---|');
      for (const [title, l] of seen.sort((x, y) => x[1].left - y[1].left)) note(`| ${title} | ${l.left.toFixed(0)} | ${l.gone.toFixed(0)} |`);
      note('');
    }
    await game.context.close();
  }
}

// The players' skills in the rework's layers (E4, Docs/EffectsRework.md 10): six area skills laid round the player
// as if cast there (castfx) and held at each phase, within the screen's pieces and twelve lights; then real casts: a
// meteor caught coming down over its shadow, a fireball in flight lighting the floor.
async function layers(browser) {
  note('\n## 스킬의 다섯 층: 범위 스킬 여섯 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto wild');
  await clearRoom(game, 12, 7);
  await game.send('monsters hold; heal; face 1 0');
  const six = 'castfx rime_ring -7 2.8 2.55; castfx thunderclap 0 3 2.95; castfx fire_ring 7 2.8 2.75; castfx whirlwind -7 -3 2.15; castfx ground_slam 0 -3.4 3.15; castfx spirit_blast 7 -3 2.95';
  for (const [age, what] of [[0.06, '모으기'], [0.2, '터짐: 파면·바닥·가장자리'], [0.45, '서 있는 결정·불꽃, 남는 번개'], [0.75, '깨지는 결정, 바닥 흔적']]) {
    await game.send(`fxhold ${age}; ${six}`);
    const s = await pollState(game, st => st.skillFx >= 6 && st.skillFxPieces > 0);
    check(s.skillFx >= 6 && s.skillFxPieces > 0 && s.skillFxPieces <= 510, `${age}초(${what}): 여섯 이펙트가 화면 한도 안에서 그려진다 (효과 ${s.skillFx}개, 조각 ${s.skillFxPieces}개, 한도 510)`);
    if (age === 0.2) {
      const lit = await pollState(game, st => st.skillFxLights >= 4, 1500);
      check(lit.skillFxLights >= 4 && lit.skillFxLights <= 12, `${age}초: 원소 스킬이 바닥 빛을 켠다, 화면 12개까지 (${lit.skillFxLights}개)`);
    }
    await game.wait(250);
    await game.shot(`layers-${String(age).replace('.', '_')}`, `위: 서리 고리·천둥·화염 고리, 아래: 회전베기·대지 강타·정령 폭발 ${age}초: ${what}`);
    await game.send('fxhold off');
    await pollState(game, st => st.skillFx === 0, 3000);
  }
  const over = await pollState(game, st => st.skillFx === 0 && st.skillFxLights === 0, 3000);
  check(over.skillFx === 0 && over.skillFxLights === 0, `1.5초 안에 모두 끝나고 빛도 꺼진다 (효과 ${over.skillFx}개, 빛 ${over.skillFxLights}개)`);
  // Real casts: the meteor's picture comes down over its shadow, a fireball flies as a comet with a light under it.
  await game.send('monsters go; classes fire_mage; xp 21300; teach 2; heal; clear');
  await game.wait(800);
  for (const [id, order, name] of [['meteor', '3,0,1,2', '유성: 그림자 위로 내려오는 바위'], ['fireball', null, '화염구: 혜성 꼬리와 바닥 빛']]) {
    if (order) {
      await game.send(`classes fire_mage ${order}; teach 2`);
      await game.wait(600);
    }
    const slot = (await game.inventory()).skills.split(',').indexOf(id);
    check(slot >= 0, `${id}가 칸에 있다`);
    await game.send('fxhold off; speed 1; teach 2; heal; mana 100; clear; spawn slime 7 0 5000; face 1 0');
    await game.wait(400);
    await game.send(`skill ${Math.max(0, slot)}`);
    await pollState(game, st => st.projectiles > 0, 2000);
    await game.wait(id === 'meteor' ? 40 : 120);
    await game.send('speed 0');
    const flying = await pollState(game, st => st.skillShots > 0 && st.skillFxLights > 0);
    check(flying.skillShots > 0 && flying.skillFxLights > 0, `${name}: 날아가는 동안 제 모습으로 그려지고 바닥을 밝힌다 (${flying.skillShots}발, 빛 ${flying.skillFxLights}개, 조각 ${flying.skillFxPieces}개)`);
    await game.shot(`layers-${id}-flight`, name);
    // Where it will end is said while it flies (World.Landing, 0.113.0; the meteor draws it as a pale amber ring), and
    // it bursts there. The slime it is thrown at walks, so the last word before the burst is the one held to.
    const before = flying.skillBursts;
    let said = flying.landingMark;
    check(said !== '-', `${name}: 날아가는 동안 떨어질 자리를 안다 (${said})`);
    await game.send('speed 1');
    for (const until = Date.now() + 5000; Date.now() < until;) {
      const st = await game.state();
      if (st.landingMark !== '-') said = st.landingMark;
      if (st.projectiles === 0 && st.skillBursts > before) break;
      await game.wait(30);
    }
    const ended = await pollState(game, st => st.skillBursts > before, 2000);
    const [mx, my] = String(said).split(',').map(Number), [bx, by] = String(ended.lastBurst).split(',').map(Number);
    const apart = Math.hypot(mx - bx, my - by);
    check(ended.skillBursts > before && apart < 0.8, `${name}: 표시한 자리에서 터진다 (표시 ${said}, 터진 곳 ${ended.lastBurst}, ${apart.toFixed(2)}칸 차이)`);
    await pollState(game, st => st.projectiles === 0, 4000);
    await pollState(game, st => st.skillFx === 0, 3000);
  }
  // Thrown at a wall: the ring stops at the wall, short of its range.
  await game.send('monsters hold; clear; heal; mana 100; teach 2');
  await game.wait(300);
  {
    const order = (await game.inventory()).skills.split(',');
    if (order.indexOf('meteor') < 0) {
      await game.send('classes fire_mage 3,0,1,2; teach 2; heal; mana 100');
      await game.wait(600);
    }
    const slot = (await game.inventory()).skills.split(',').indexOf('meteor');
    await game.send('build Wall 4 -1; build Wall 4 0; build Wall 4 1; face 1 0');
    await game.wait(300);
    const from = await game.state();
    await game.send(`skill ${Math.max(0, slot)}`);
    const marked = await pollState(game, st => st.landingMark !== '-', 2500);
    await game.send('speed 0');
    await game.wait(250);
    const [wx] = String(marked.landingMark).split(',').map(Number);
    check(marked.landingMark !== '-' && wx - from.x < 5, `유성을 벽에 던지면 고리가 벽 앞에 멈춘다 (나 ${from.x}, 표시 ${marked.landingMark}, 사거리 끝이면 ${(from.x + 11).toFixed(1)})`);
    await game.shot('layers-meteor-wall', '유성을 4칸 앞 벽에 던짐: 호박색 점선 고리가 벽 앞에');
    await game.send('speed 1');
    await pollState(game, st => st.projectiles === 0, 4000);
  }
  await game.context.close();

  note('\n## 스킬의 다섯 층 (휴대폰 세로)\n');
  const phone = await open(browser, run, Profiles.phone, url);
  await phone.startSolo();
  await phone.wait(1200);
  await phone.send('goto wild');
  await clearRoom(phone, 9, 6);
  await phone.send('monsters hold; heal; face 1 0; fxhold 0.2; castfx rime_ring 0 3.4 2.55; castfx thunderclap 0 -3.6 2.95');
  const small = await pollState(phone, st => st.skillFx >= 2 && st.skillFxPieces > 0);
  check(small.skillFxPieces > 0 && small.skillFxPieces <= 180, `휴대폰 세로: 두 이펙트가 그려진다 (조각 ${small.skillFxPieces}개)`);
  await phone.wait(250);
  await phone.shot('layers-phone', '휴대폰 세로: 위 서리 고리, 아래 천둥 0.2초');
  await phone.send('fxhold off; monsters go');
  await phone.context.close();
}

// ---------------------------------------------------------------- 바닥, 문, 장식 (41단계)
async function base(browser) {
  note('\n## 바닥·문·장식 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('goto biome Cave');
  await clearRoom(game, 6, 4);
  // Three floors in a row, a wall across with a door in it, a table and a banner.
  const commands = ['build StoneFloor -3 2', 'build BrickFloor -2 2', 'build GlowFloor -1 2', 'build Table -3 -2', 'build Banner -1 -2', 'build Door 2 0',
    // Rugs and hung walls (2026-11-09).
    'build RedCarpet -3 1', 'build BlueCarpet -2 1', 'build YellowCarpet -1 1', 'build TapestryWall -3 -3', 'build ShieldWall -2 -3'];
  for (let dy = -4; dy <= 4; dy++) if (dy !== 0) commands.push(`build Wall 2 ${dy}`);
  await game.send(commands.join('; '));
  await game.wait(1000);
  const tiles = [];
  for (const [dx, dy] of [[-3, 2], [-2, 2], [-1, 2], [-3, -2], [-1, -2], [2, 0]]) tiles.push((await game.look(dx, dy)).tile);
  check(tiles.join(',') === 'StoneFloor,BrickFloor,GlowFloor,Table,Banner,Door', `바닥 셋, 탁자, 깃발, 문이 놓인다 (${tiles.join(', ')})`);
  const decor = [];
  for (const [dx, dy] of [[-3, 1], [-2, 1], [-1, 1], [-3, -3], [-2, -3]]) decor.push((await game.look(dx, dy)).tile);
  check(decor.join(',') === 'RedCarpet,BlueCarpet,YellowCarpet,TapestryWall,ShieldWall', `깔개 셋과 걸개 벽·방패 장식 벽이 놓인다 (${decor.join(', ')})`);
  check((await game.state()).doorsOpen === 0, '아무도 곁에 없으면 문은 닫혀 있다');
  await game.shot('base', '돌·벽돌·빛 바닥, 문 달린 벽, 탁자와 깃발');
  // A monster on the far side stays behind the door; the player walks through it.
  await game.send('spawn slime 4 0 5000');
  await game.wait(2500);
  const start = await game.state();
  await game.page.keyboard.down('d');
  let opened = false;
  for (let i = 0; i < 7; i++) {
    await game.wait(200);
    if ((await game.state()).doorsOpen > 0 && !opened) {
      opened = true;
      await game.shot('door-open', '문을 지나는 중(열린 문)');
    }
  }
  await game.page.keyboard.up('d');
  check(opened, '문 곁을 지날 때 문이 열린다');
  const after = await game.state();
  check(after.x > start.x + 2.2, `플레이어는 문을 지나간다 (x ${start.x.toFixed(1)} → ${after.x.toFixed(1)})`);
  await game.shot('base-door', '문을 지나간 뒤');
  // Gone well away from it, the door swings shut.
  await game.send('goto 3 0');
  await game.wait(800);
  check((await game.state()).doorsOpen === 0, `멀어지면 문이 닫힌다 (${(await game.state()).doorsOpen})`);
  // Locking it (2026-11-09): the bag's [문 잠그기] facing the door; whoever locked it still walks through. goto x y is
  // from where the player stands, so the door's own tile (built 2 east of the start) is worked out from here.
  const doorX = Math.floor(start.x) + 2, doorY = Math.floor(start.y);
  const doorFrom = async () => {
    const p = await game.state();
    return [doorX - Math.floor(p.x), doorY - Math.floor(p.y)];
  };
  // Beside this door on one side (1 east, -1 west), facing it. Not "goto near Door": a house's door in a village close
  // by can be nearer (the 2026-11-23 sweep went to one 7 tiles off). goto is from the host's tile, which can be one off
  // the reported x when the player stopped on a tile's edge (x 511.0): once in a tile's middle the rest is exact.
  const besideDoor = async side => {
    let [dx, dy] = await doorFrom();
    for (let i = 0; i < 2 && (dx !== -side || dy !== 0); i++) {
      await game.send(`goto ${dx + side} ${dy}`);
      await game.wait(400);
      [dx, dy] = await doorFrom();
    }
    await game.send(`face ${-side} 0`);
    await game.wait(400);
    return doorFrom();
  };
  let [ddx, ddy] = await besideDoor(1);
  // Over the door in the world since U6 ("(G)" on a PC), not in the bag.
  check(await game.press(/^문 잠그기/), `문을 마주 보면 문 위에 [문 잠그기] (문이 ${ddx},${ddy})`);
  await game.wait(900);
  check((await game.look(ddx, ddy)).tile === 'LockedDoor', `[문 잠그기]로 문이 잠긴다 (${(await game.look(ddx, ddy)).tile})`);
  check((await game.find(/^잠금 풀기/)).length > 0, '내가 잠근 문 앞에서는 [잠금 풀기]');
  await game.shot('locked-door', '잠근 문(자물쇠)과 [잠금 풀기]');
  await closeBag(game);
  await game.send('face off');
  // Through it the other way: from the east side, west.
  const locked = await game.state();
  const west = locked.x > doorX + 0.5;
  await game.page.keyboard.down(west ? 'a' : 'd');
  await game.wait(900);
  await game.page.keyboard.up(west ? 'a' : 'd');
  const past = await game.state();
  check(west ? past.x < doorX : past.x > doorX + 1, `잠근 사람은 잠긴 문을 지나간다 (x ${locked.x.toFixed(1)} → ${past.x.toFixed(1)}, 문 ${doorX})`);
  // From the far side, beside it, the lock comes off.
  const side = west ? -1 : 1;
  [ddx, ddy] = await besideDoor(side);
  check(await game.press(/^잠금 풀기/), `안쪽에서도 문 위에 [잠금 풀기] (문이 ${ddx},${ddy})`);
  await game.wait(900);
  check((await game.look(ddx, ddy)).tile === 'Door', `[잠금 풀기]로 다시 문이 된다 (${(await game.look(ddx, ddy)).tile})`);
  await closeBag(game);
  await game.context.close();
}

// ---------------------------------------------------------------- 이야기와 장소 (100단계, 2026-11-10)
// The story (Docs/Story.md): the village round the spawn, talking to its chief through the talk at the bottom of the
// screen, the step in the goal list with its way, reaching the royal city along the road, its waypoint, and going back
// by waypoint.
async function story(browser) {
  note('\n## 이야기와 장소 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1500);
  let s = await game.state();
  check(s.places >= 4, `장소가 동굴에 깎여 있다 (${s.places}곳)`);
  check(s.place === 'dawn_village', `처음 서는 곳은 새벽 마을 (${s.place})`);
  check(s.journey === 1 && !s.journeyTaken, `이야기는 1단계에서 시작한다 (${s.journey})`);
  check(/dawn_village/.test(s.waypoints), `마을 웨이포인트는 처음부터 열린다 (${s.waypoints})`);
  // The people go about their plaza by day (2026-11-11): over twenty seconds someone in the village has moved. Then
  // they are held at home so the talks below can walk up to them.
  const before = s.people;
  await game.wait(20000);
  const after = (await game.state()).people;
  check(before && after && before !== after, `마을 사람들이 낮에 광장을 돌아다닌다 (${before} → ${after})`);
  await game.shot('people-walk', '돌아다니는 마을 사람들');
  await game.send('still');
  check((await game.allText()).includes('촌장 바르도에게 말 걸기'), '목표 목록 맨 위에 "촌장 바르도에게 말 걸기"');
  await game.shot('village', '새벽 마을과 촌장(이름 앞 !)');
  await game.send('goto person chief');
  await game.wait(800);
  check(await game.press(/촌장 바르도와 말하기/), '촌장 곁에서 [! 촌장 바르도와 말하기]');
  await game.wait(500);
  await game.shot('story-talk', '이야기 대화 창');
  let pages = 0;
  while (pages < 12 && (await game.press('다음', undefined, { quiet: true }))) {
    pages++;
    await game.wait(250);
  }
  check(pages >= 3, `대화를 [다음]으로 넘긴다 (${pages}번)`);
  check(await game.press('알겠다'), '마지막 줄에서 [알겠다]');
  await game.wait(1000);
  s = await game.state();
  check(s.journeyTaken, '[알겠다]로 이야기 단계를 받는다');
  const tracker = await game.allText();
  check(/왕도 루미나에 가기/.test(tracker) && /칸/.test(tracker), `목표 목록에 "왕도 루미나에 가기"와 방향·거리 (${(tracker.match(/왕도 루미나[^|]*/) || [''])[0]})`);
  await game.shot('story-taken', '받은 단계와 목표 목록');
  // The map: every place's name and the gold ring where the story leads.
  await game.page.keyboard.press('m');
  await game.wait(700);
  await game.shot('story-map', '지도의 장소와 이야기 목적지');
  await game.page.keyboard.press('m');
  // The royal city: arriving finishes the step, and its waypoint opens when stood on.
  await game.send('goto place royal_city');
  await game.wait(1500);
  s = await game.state();
  check(s.place === 'royal_city', `왕도에 닿는다 (${s.place})`);
  check(s.journey === 2, `왕도에 닿으면 1단계가 끝난다 (단계 ${s.journey})`);
  await game.send('goto 0 2');
  await game.wait(1200);
  s = await game.state();
  check(/royal_city/.test(s.waypoints), `웨이포인트를 밟으면 열린다 (${s.waypoints})`);
  await game.shot('royal-city', '왕도 루미나와 여왕');
  check(await game.press('웨이포인트'), '웨이포인트 위에서 [웨이포인트]');
  await game.wait(500);
  await game.shot('waypoints', '웨이포인트 목록');
  check(await game.press('새벽 마을'), '목록에서 [새벽 마을]');
  await game.wait(1200);
  s = await game.state();
  check(s.place === 'dawn_village', `웨이포인트로 마을에 돌아간다 (${s.place})`);
  // One next thing (2026-11-11, Docs/Guide.md 첫 30분): with the queen's request for the warden taken and the guide's
  // goal the warden too, the goal list shows one entry, the story's, carrying the guide's count.
  await game.send('journey 2 taken; guide boss');
  const merged = await game.until(t => (t.hud || []).some(l => /깨어난 수호자 · 목표 \d+\/\d+/.test(l)), 6000, game.texts);
  const hudNow = ((merged || await game.texts()).hud || []);
  check(!!merged && !hudNow.some(l => /^목표 \d+\/\d+/.test(l)), `여왕의 수호자 부탁과 안내 목표가 한 항목으로 (${hudNow.filter(l => /수호자|목표/.test(l)).join(' / ')})`);
  await game.shot('one-goal', '이야기와 안내가 합쳐진 목표 목록');
  // A choice (2026-11-10, story.csv choices): the queen asks at step 9; the answer picked leads to step 11, whose words
  // follow on by themselves, and that is the end of the story so far.
  await game.send('journey 9; goto person queen');
  await game.wait(1200);
  check(await game.press(/여왕 세라핀과 말하기/), '여왕 곁에서 [! 여왕 세라핀과 말하기]');
  await game.wait(500);
  pages = 0;
  while (pages < 12 && (await game.press('다음', undefined, { quiet: true }))) {
    pages++;
    await game.wait(250);
  }
  // The answers are buttons, not text on the screen.
  const asked = (await game.buttons()).map(b => b.label).join(' | ');
  check(/루가 마왕이라고 말한다/.test(asked) && /아무것도 없었다고 한다/.test(asked), '마지막 줄에 고를 말 둘');
  await game.shot('story-choice', '이야기 고르기');
  check(await game.press('아무것도 없었다고 한다'), '[아무것도 없었다고 한다]를 고른다');
  await game.wait(1500);
  s = await game.state();
  check(s.journey === 11, `고른 쪽 단계로 간다 (단계 ${s.journey})`);
  check(/아무것도 없었다라/.test(await game.allText()), '여왕의 다음 말이 바로 이어진다');
  await game.shot('story-answer', '고른 뒤 이어지는 말');
  pages = 0;
  while (pages < 12 && (await game.press('다음', undefined, { quiet: true }))) {
    pages++;
    await game.wait(250);
  }
  check(await game.press('알겠다'), '이어진 말의 끝에서 [알겠다]');
  await game.wait(1200);
  s = await game.state();
  check(s.journey === 22, `그 갈래 뒤로 4장(단계 22)이 이어진다 (단계 ${s.journey})`);
  check(/4장 · 가라앉은 왕관/.test(await game.allText()), '목표 목록에 4장 · 가라앉은 왕관');
  // A side story (2026-11-11, story.csv chain): the fisher at the harbour gives one apart from the main story; it shows
  // in the goal list, and the minnows brought finish its first step. The harbour master's words then follow the answer
  // given to the queen (?9=2: kept the secret).
  await game.send('goto person fisher_ida');
  await game.wait(1200);
  check(await game.press(/어부 이다와 말하기/), '항구의 어부 곁에서 [! 어부 이다와 말하기]');
  await game.wait(500);
  pages = 0;
  while (pages < 12 && (await game.press('다음', undefined, { quiet: true }))) {
    pages++;
    await game.wait(250);
  }
  check(await game.press('알겠다'), '곁이야기 대화 끝에서 [알겠다]');
  await game.wait(1200);
  s = await game.state();
  check(/harbor:\d+\*/.test(s.sides), `곁이야기 단계를 받는다 (${s.sides})`);
  const side = await game.allText();
  check(/곁이야기 · 물안개 항구/.test(side) && /동굴 송사리 0\/3/.test(side), `목표 목록에 곁이야기와 "동굴 송사리 0/3" (${(side.match(/곁이야기[^|]*/) || [''])[0]})`);
  await game.shot('side-story', '곁이야기를 받은 목표 목록');
  await game.send('give cave_minnow 3');
  await game.wait(800);
  check(await game.press(/어부 이다와 말하기/), '송사리를 들고 다시 [어부 이다와 말하기]');
  await game.wait(500);
  check(await game.press('알겠다'), '"가져왔군"에 [알겠다]');
  await game.wait(1200);
  s = await game.state();
  check(/harbor:13(,|$)/.test(s.sides), `송사리를 건네면 다음 단계로 (${s.sides})`);
  await game.send('goto person harbor_master');
  await game.wait(1200);
  check(await game.press(/항구지기 마렌과 말하기/), '항구지기 곁에서 [! 항구지기 마렌과 말하기]');
  await game.wait(500);
  let heard = '';
  pages = 0;
  do {
    heard += ' ' + (await game.allText());
    pages++;
  } while (pages < 12 && (await game.press('다음', undefined, { quiet: true })) && (await game.wait(250), true));
  check(/우리끼리만/.test(heard) && !/근위대가 와서/.test(heard), '여왕에게 숨긴 갈래의 말만 나온다');
  await game.shot('side-story-branch', '고른 말에 따라 바뀌는 대사');
  await game.press('알겠다', undefined, { quiet: true });
  await game.press('닫기', undefined, { quiet: true });
  // The journal's story so far (2026-11-11): the chapters passed, the answer given, and the side stories (U5: the
  // [이야기] section of the book).
  await bagTab(game, '일지');
  await game.press('이야기');
  await game.wait(400);
  const log = await game.allText();
  check(/큰 이야기/.test(log) && /고른 말/.test(log) && /아무것도 없었다고 한다/.test(log), '[일지]에 지나온 큰 이야기와 고른 말');
  check(/곁이야기/.test(log) && /물안개 항구/.test(log), '[일지]에 곁이야기의 진행');
  await game.shot('journal-story', '[일지]의 이야기 기록');
  await closeBag(game);
  // A road signpost says where its road goes (2026-11-11).
  await game.send('goto signpost');
  await game.wait(900);
  const sign = await game.allText();
  check(/(새벽 마을|왕도 루미나|용사의 오두막|마족 둥지|물안개 항구|철곡 광산촌|잊힌 신전) · (동|북동|북|북서|서|남서|남|남동)쪽/.test(sign), `이정표 곁에서 갈 곳과 방향 (${(sign.match(/[가-힣 ]+ · [가-힣]+쪽/) || [''])[0]})`);
  await game.shot('signpost', '길 이정표와 갈 곳');
  await game.context.close();
}

// ---------------------------------------------------------------- 배포를 넘어 남는 웹 저장본 (49·50단계)
// A browser profile kept between runs (out/profile-deploy): the first run leaves a character and its commit; a run on
// a later deploy loads it and checks its level and bag are still there.
async function deploysave() {
  note('\n## 다음 배포 뒤에도 남는 저장본 (PC)\n');
  const dir = path.join(__dirname, 'out', 'profile-deploy');
  const marker = path.join(dir, 'left-by.json');
  const context = await chromium.launchPersistentContext(dir, { ...Profiles.pc.context, args: LaunchArgs });
  const game = await open(null, run, Profiles.pc, url, context);
  const deployed = await deployedCommit(url);
  const left = fs.existsSync(marker) ? JSON.parse(fs.readFileSync(marker, 'utf8')) : null;
  await game.startSolo('배포시험', true);
  await game.wait(1500);
  const s = await game.state();
  const inv = await game.inventory();
  if (left && left.commit !== deployed) {
    check(s.level === left.level && count(inv, 'stone') === left.stone, `배포(${left.commit.slice(0, 7)} → ${deployed.slice(0, 7)})를 넘어 캐릭터가 남는다 (Lv ${s.level}/${left.level}, 돌 ${count(inv, 'stone')}/${left.stone})`);
  } else {
    note(`- 처음이거나 같은 배포라 다음 배포 때 확인한다 (지금 ${deployed.slice(0, 7)})`);
    await game.send('xp 300; give stone 23');
    await game.wait(1500);
  }
  const now = await game.state();
  const bag = await game.inventory();
  await leaveGame(game);
  await game.until(st => !st.playing, 8000);
  await game.wait(1000);
  fs.writeFileSync(marker, JSON.stringify({ commit: deployed, level: now.level, stone: count(bag, 'stone') }));
  await context.close();
}

// ---------------------------------------------------------------- 처음 10분 (사람 요청 2026-11-09의 4번)
// A new character follows only the goal list (its first goals, to the copper gear), with its own hands: keys, the bag's buttons,
// attacking toward a wall.
// No give, build or goto, except one goto where the screen does not say where to go (noted in the report). Each
// goal's time and what got in the way are written down.
async function first(browser) {
  await firstRun(browser, Profiles.pc, false);
}

// The same on a phone (2026-11-09): every step by finger, the move stick on the left half, the attack stick on the
// right, quick slots and buttons tapped.
async function firstphone(browser) {
  await firstRun(browser, Profiles.phone, false);
}

// The first hour (2026-11-09): the first ten minutes and on through the goals after (plant, till, fish, sell, furnace,
// mining skill, level 3, the cave warden, a bed, level 5).
async function hour(browser) {
  await firstRun(browser, Profiles.pc, true);
}

async function firstRun(browser, profile, hourLong) {
  note(`\n## ${hourLong ? '처음 한 시간' : '처음 10분'}: 목표 안내만 따라가기 (${profile.touch ? `휴대폰 터치 ${profile.context.viewport.width}×${profile.context.viewport.height}` : 'PC'})\n`);
  const game = await open(browser, run, profile, url);
  check(await game.startSolo(hourLong ? 'firsthour' : profile.touch ? 'first10phone' : 'first10', false, null), '새 캐릭터로 혼자 하기');
  await game.wait(1500);
  // A finger on the screen (phone): the move stick on the left half, the attack stick on the right, mid-height
  // where nothing is drawn over the world.
  let cdp = null;
  const finger = async (type, points) => {
    cdp = cdp || (await game.context.newCDPSession(game.page));
    await cdp.send('Input.dispatchTouchEvent', { type, touchPoints: points });
  };
  // Taken beside a thing (the playtest's "goto near"), which turns the player to it by holding the aim
  // (GameRoot.AimHeld). On the phone nothing else lets go of that hold, so the attack stick never turned the player
  // again and every dig after it struck the same side (2026-11-09: 75 of 91 digs did not break): let go at once.
  const gotoNear = async what => {
    const answer = await game.send(`goto near ${what}`);
    if (game.touch) await game.send('face off');
    return answer;
  };
  const screen = await game.canvas();
  const sticks = {
    move: { x: screen.left + screen.width * 0.25, y: screen.top + screen.height * 0.55 },
    aim: { x: screen.left + screen.width * 0.75, y: screen.top + screen.height * 0.55 },
  };
  const Pull = 45;
  const hold = async (stick, dx, dy) => {
    const at = sticks[stick];
    await finger('touchStart', [{ x: at.x, y: at.y }]);
    await game.wait(40);
    await finger('touchMove', [{ x: at.x + dx * Pull, y: at.y - dy * Pull }]);
  };
  const lift = async () => finger('touchEnd', []);
  // Quick slot n (1 = the first): its key on PC, a tap on the phone. What it put in hand is kept for the pilot.
  let holding = null;
  const slot = async n => {
    if (game.touch) await game.press(`quick ${n - 1}`);
    else await game.page.keyboard.press(String(n));
    holding = n === 2 ? 'pickaxe' : n === 1 ? 'weapon' : null;
    await game.wait(300);
  };
  const began = Date.now();
  const clock = () => `${Math.round((Date.now() - began) / 1000)}초`;
  const goalNow = async () => {
    const hud = ((await game.texts()).hud || []).join(' | ');
    // "목표 3/65: …", or merged with the story's step "깨어난 수호자 · 목표 10/65" (2026-11-11).
    const m = hud.match(/목표 (\d+)\/\d+:? ?([^|]*)/);
    return m ? { n: +m[1], text: m[2].trim() } : { n: 0, text: '' };
  };
  // Each goal's place in the guide (goals.csv, 1 = the first), so the checks follow the sheet when the order changes
  // (2026-11-11: the furnace, level 3, the warden and the bed came before planting, tilling, fishing and selling).
  const order = fs.readFileSync(path.join(__dirname, '..', '..', 'Assets', '_Project', 'Data', 'Guide', 'goals.csv'), 'utf8')
    .split('\n').slice(1).filter(l => l.trim()).map(l => l.split(',')[0]);
  const at = id => order.indexOf(id) + 1;
  const steps = [];
  const passed = async (n, what) => {
    const now = await goalNow();
    const ok = now.n > n;
    steps.push(`${clock()} 목표 ${n} "${what}" ${ok ? '이룸' : '못 이룸'} → 지금 목표 ${now.n}: ${now.text}`);
    check(ok, `목표 ${n} "${what}"를 안내만 보고 이룬다 (${clock()})`);
    return ok;
  };
  const near = async () => {
    const out = [];
    for (const [dx, dy] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) out.push({ dx, dy, tile: (await game.look(dx, dy)).tile });
    return out;
  };
  // Rock and ore only: the walls of the story's places (TimberWall, CastleWall) are not dug (2026-11-10).
  const solid = t => t === 'Wall' || /Ore$/.test(t || '');
  const toward = (dx, dy) => (Math.abs(dx) > Math.abs(dy) ? [Math.sign(dx), 0] : [0, Math.sign(dy)]);
  const offset = text => (text ? text.split(',').map(Number) : null);
  // Digs the wall at (dx, dy) with what is in hand: attack toward it until it breaks (at most six seconds). On the
  // phone the attack stick is held pulled toward it.
  // Where the time goes (seconds walking to veins, seconds digging, digs that did not break), for the report.
  const spent = { vein: 0, dig: 0, digs: 0, stuck: 0, fights: 0 };
  const dig = async (dx, dy) => {
    const started = Date.now();
    spent.digs++;
    if (game.touch) await hold('aim', dx, dy);
    else await game.send(`face ${dx} ${dy}; attack on ${dx} ${dy}`);
    let gone = false;
    for (let i = 0; i < 20 && !gone; i++) {
      await game.wait(300);
      gone = !solid((await game.look(dx, dy)).tile);
    }
    if (game.touch) await lift();
    else await game.send('attack off');
    spent.dig += (Date.now() - started) / 1000;
    if (!gone) {
      spent.stuck++;
      // The first few that did not break, with where the bot stood in its tile and what was near, for the report.
      if (spent.stuck <= 3) {
        const s = await game.state();
        const t = await game.texts();
        note(`  - (안 깨진 벽 ${spent.stuck}) 방향 ${dx},${dy}, 벽 ${(await game.look(dx, dy)).tile}, 선 곳 ${s.x},${s.y}, 바라본 칸 ${s.ahead}, 손 ${s.weapon}, 가까운 몬스터 ${s.foe || '없음'}(${s.monsters}마리), 체력 ${s.health}, 떠 있는 글 ${(t.floating || []).join('/') || '없음'}`);
      }
    }
    return gone;
  };
  const key = { '1,0': 'd', '-1,0': 'a', '0,1': 'w', '0,-1': 's' };
  const step = async (dx, dy, ms = 260) => {
    if (game.touch) {
      await hold('move', dx, dy);
      await game.wait(ms);
      await lift();
    } else {
      await game.page.keyboard.down(key[`${dx},${dy}`]);
      await game.wait(ms);
      await game.page.keyboard.up(key[`${dx},${dy}`]);
    }
    await game.wait(150);
  };
  // Moves (dx, dy) tiles in any direction (2026-11-10: the warden bot stepped one axis at a time out of a warning that
  // wanted a diagonal, and stayed in the rock trail): both keys of a diagonal held on PC, the stick on the phone, for
  // about as long as the distance takes at a walk.
  const move = async (dx, dy) => {
    const d = Math.hypot(dx, dy);
    if (d < 0.05) return;
    const ms = Math.min(900, Math.round(d * 230 + 60));
    if (game.touch) {
      await hold('move', dx / d, dy / d);
      await game.wait(ms);
      await lift();
      return;
    }
    const keys = [];
    if (Math.abs(dx) > d * 0.38) keys.push(key[`${Math.sign(dx)},0`]);
    if (Math.abs(dy) > d * 0.38) keys.push(key[`0,${Math.sign(dy)}`]);
    for (const k of keys) await game.page.keyboard.down(k);
    await game.wait(ms);
    for (const k of keys) await game.page.keyboard.up(k);
  };
  // Mines a tunnel: the nearest wall beside, else a step toward open floor, until `enough` says stop.
  // With `prefer` (a tile type) it digs that first, and with none beside it goes to the next one (`onNone`).
  // The dodge roll toward (dx, dy): the way held and the roll pressed (PC: Z, Shift is the second row of skills since 2026-12-03; phone: the roll button).
  const roll = async (dx, dy) => {
    const d = Math.hypot(dx, dy) || 1;
    if (game.touch) {
      await hold('move', dx / d, dy / d);
      await game.press('roll', undefined, { quiet: true });
      await game.wait(350);
      await lift();
      return;
    }
    const keys = [];
    if (Math.abs(dx) > d * 0.38) keys.push(key[`${Math.sign(dx)},0`]);
    if (Math.abs(dy) > d * 0.38) keys.push(key[`0,${Math.sign(dy)}`]);
    for (const k of keys) await game.page.keyboard.down(k);
    await game.page.keyboard.press('KeyZ');
    await game.wait(350);
    for (const k of keys) await game.page.keyboard.up(k);
  };
  const drink = async () => {
    if (game.touch) await game.press('potion', undefined, { quiet: true });
    else await game.page.keyboard.press('c');
  };
  // Attacks toward (dx, dy) for a moment: the attack stick pulled that way on the phone, the aim on PC.
  const strike = async (dx, dy, ms) => {
    const d = Math.hypot(dx, dy) || 1;
    if (game.touch) {
      await hold('aim', dx / d, dy / d);
      await game.wait(ms);
      await lift();
    } else {
      await game.send(`attack on ${(dx / d).toFixed(2)} ${(dy / d).toFixed(2)}`);
      await game.wait(ms);
      await game.send('attack off');
    }
  };
  // The bot by the game's state (bot.js, Client/PlaytestBot.cs, 2026-11-11): the game's own path finding says where
  // to go next (round water, digging through rock, at the nearest monster or vein even off the screen), and the bot
  // does it with the keys and touches above. It replaced looking round the screen tile by tile, which met no monster
  // in the hunts and stood in the village plaza with no rock in sight (2026-11-10).
  const pilot = makePilot({
    ask: command => game.ask(command),
    wait: ms => game.wait(ms),
    move: (dx, dy) => move(dx, dy),
    dig: (dx, dy) => dig(dx, dy),
    strike: (dx, dy, ms) => strike(dx, dy, ms),
    hold: async what => {
      if (holding !== what) await slot(what === 'pickaxe' ? 2 : 1);
    },
    note,
    shot: (name, caption) => game.shot(name, caption),
  });
  await game.send('botreset');
  // Digs rock (or the tile type given, an ore vein) until `enough` says stop: the nearest by the way there, through
  // what is in the way; monsters that come near are fought on the way.
  const mine = async (enough, seconds, prefer = null) => {
    const result = await pilot.go(prefer ? `tile ${prefer}` : 'wall', { until: enough, seconds });
    if (result !== 'done') note(`  - (캐기 ${prefer || '벽'}: ${result}) ${seconds}초 안에 다 못 캠`);
    return result;
  };
  // Walks to stand beside the nearest tile of the type, facing it (2026-11-11: no more taken there by the playtest's
  // "goto near"); taken there only if the way cannot be found, which the report says.
  const walkTo = async (what, why) => {
    const result = await pilot.go(`near ${what}`, { seconds: 120 });
    if (result === 'arrived') {
      const at = pilot.last;
      if (at.x || at.y) await turn(Math.sign(Math.round(at.x)), Math.sign(Math.round(at.y)));
      return true;
    }
    note(`  - (${why}) 걸어서 못 감(${result}): 옮겨졌다`);
    await gotoNear(what);
    await game.wait(800);
    return false;
  };
  const inv = () => game.inventory();
  // Presses [만들기] on the row of the thing (only what can be made shown) until the bag holds one more of it: a
  // press during the list's redraw can land elsewhere. True when it was made.
  const makeOne = async (name, id) => {
    const before = count(await inv(), id);
    for (let attempt = 0; attempt < 3; attempt++) {
      await game.press('만들 수 있는 것만', undefined, { quiet: true });
      await game.wait(400);
      await game.press('만들기', new RegExp('^' + name), { quiet: true });
      // Some things take a few seconds by hand (Docs/Crafting.md 제작 시간).
      for (let i = 0; i < 10 && count(await inv(), id) <= before; i++) await game.wait(500);
      if (count(await inv(), id) > before) break;
    }
    await game.press('모두 보기', undefined, { quiet: true });
    return count(await inv(), id) > before;
  };
  // What the screen and the map said when something did not happen, for the report.
  const why = async label => {
    const t = await game.texts();
    const here = await game.look(0, 0);
    const s = await game.state();
    const around = (await near()).map(a => `${a.dx},${a.dy}=${a.tile}`).join(' ');
    note(`  - (${label}) 칸 ${here.x},${here.y}, 체력 ${s.health}/${s.maxHealth}${s.dead ? ' 쓰러짐' : ''}, 곁: ${around}; 떠 있는 글: ${(t.floating || []).join(' / ') || '없음'}; 알림: ${(t.acquired || []).slice(-3).join(' / ') || '없음'}`);
  };
  const t0 = await goalNow();
  note(`- 첫 목표: ${t0.n}. ${t0.text}`);

  // 1. A class (2026-11-09): picked in the bag's skills page, as the first goal's hint says; the warrior. On the
  // phone the touch buttons ([가방]) come with the first touch: the test browser is a desktop one in a phone's size, so
  // the game does not know it for a phone until touched (a phone's browser starts touch-first, Controls.UsingTouch),
  // so a person's first touch on the world first.
  if (game.touch) {
    await hold('move', 0, 0);
    await game.wait(200);
    await lift();
    check(!!(await game.until(b => b.some(x => x.label === '가방'), 10000, game.buttons)), '휴대폰: 첫 터치 뒤 [가방] 단추가 보인다');
  }
  await bagTab(game, '스킬');
  await game.wait(500);
  await game.shot('class-pick', '클래스 고르기 목록(고르기 전)');
  // The role band over the cards (the class overhaul, Docs/ClassW0.md W0a): [전체] and one a role the cards have.
  // (The count on it is read, not written here: it grew from 1 to 3 as classes were added, 2026-12-26.)
  const tankChip = (await game.buttons()).find(b => b.shown && /^탱 \d+$/.test(b.label));
  const tankCards = tankChip ? Number(tankChip.label.split(' ')[1]) : -1;
  check(tankChip && (await game.press(tankChip.label)), `클래스 카드 위에 역할 띠([전체]·[탱 ${tankCards}]·…)가 있다`);
  await game.wait(400);
  const tanks = (await game.find('고르기')).length;
  check(tanks === tankCards, `[탱]을 누르면 탱 카드 ${tankCards}개만 남는다 (${tanks})`);
  await game.shot('class-roles', '역할 띠로 거른 클래스 카드(탱)');
  await game.press('전체');
  await game.wait(400);
  // Its six skills before picking (2026-11-09).
  check(await game.press('미리보기', /^기사:/), '클래스마다 [미리보기]가 있다');
  await game.wait(500);
  check(/막기 자세 · Lv 3부터/.test(await game.allText()), '미리보기에 그 클래스의 스킬과 열리는 레벨이 나온다(막기 자세 · Lv 3부터)');
  await game.shot('class-preview', '기사 미리보기');
  check(await game.press('고르기', /^기사:/), '가방 [스킬] 탭에 클래스마다 [고르기]가 있다');
  await game.wait(800);
  const picked = (await game.inventory()).classes;
  check(picked === 'warrior', `기사를 고르면 클래스가 된다 (${picked})`);
  check((await game.find('고르기')).length === 0, '레벨 1에는 하나만: 고른 뒤에는 [고르기]가 없다');
  await game.shot('class-picked', '기사를 고른 [스킬] 탭');
  await closeBag(game);
  await passed(at('class'), '클래스 고르기');

  // 2. Ten stones, with the pickaxe on 2.
  await slot(2);
  await mine(async () => count(await inv(), 'stone') >= 10, 120);
  await game.wait(1200);
  await passed(at('stone'), '돌 10개 모으기');
  await game.shot('first-stone', '돌을 캔 굴');
  // Room to put things: the walls on every side dug out, as a person clears a little room for a base (a workbench
  // set down in a tunnel one wide shuts the way back).
  for (const a of await near()) if (solid(a.tile)) await dig(a.dx, a.dy);

  // Puts the thing from the bag's materials tab, facing each open side in turn until the goal moves on.
  const placeFor = async (n, what, row) => {
    const tried = [];
    let walked = false;
    for (let attempt = 0; attempt < 4; attempt++) {
      // Up again first if a monster felled it (2026-11-10: the bot tried to set its torch down lying on the floor).
      if ((await game.state()).dead) {
        await game.until(st => !st.dead, 15000);
        await game.wait(800);
      }
      let at = await faceOpen(tried);
      // No bare floor beside (2026-11-11: on the 512-tile map the workbench went up among the village's roads, and
      // the stone floor had nowhere to go): to the nearest bare floor by the game's path finding, and again.
      if (!at && !walked) {
        walked = true;
        const result = await pilot.go('near Floor', { seconds: 40 });
        note(`  - (${what}) 곁에 맨바닥이 없어 가까운 맨바닥으로 걸어감(${result})`);
        at = await faceOpen(tried);
      }
      if (!at) {
        await why(`${what}: 놓을 맨바닥 없음`);
        break;
      }
      tried.push(`${at.dx},${at.dy}`);
      await bagTab(game, '재료·제작');
      const pressed = await game.press('놓기', row, { quiet: attempt > 0 });
      await game.wait(400);
      await closeBag(game);
      await game.wait(600);
      if ((await goalNow()).n > n) break;
      if (!pressed) break;
      await why(`${what} ${attempt + 1}번째`);
    }
    return passed(n, what);
  };

  // 2. A workbench: the bag's materials tab, [만들기], then [놓기] onto open floor ahead.
  // Faces open floor, two tiles of it if there are (a thing goes on the tile after when the body is in the first);
  // with only one, takes a short step back from it first. Sides already tried are skipped.
  // On a phone a person turns by a nudge of the move stick, so the bot does the same (the attack stick's last pull
  // would otherwise still decide which way it faces).
  const turn = async (dx, dy) => {
    if (game.touch) await step(dx, dy, 120);
    else await game.send(`face ${dx} ${dy}`);
  };
  const faceOpen = async (skip = [], depth = 0) => {
    // Open floor with nothing growing on it (a person sees the sprouts).
    const around = [];
    for (const a of await near()) if (a.tile === 'Floor' && !skip.includes(`${a.dx},${a.dy}`) && !(await game.look(a.dx, a.dy)).crop) around.push(a);
    for (const a of around) {
      if ((await game.look(2 * a.dx, 2 * a.dy)).tile === 'Floor') {
        await turn(a.dx, a.dy);
        return a;
      }
    }
    const open = around[0];
    if (open) {
      await step(-open.dx, -open.dy, 90).catch(() => {});
      await turn(open.dx, open.dy);
      return open;
    }
    // No open floor beside (things and sprouts all round): a step onto the floor or crop beside, and look again.
    const walkable = (await near()).find(a => a.tile === 'Floor' || a.tile === 'StoneFloor' || a.tile === 'Soil' || a.tile === 'Road');
    if (walkable && depth < 3) {
      await step(walkable.dx, walkable.dy, 400);
      return faceOpen([], depth + 1);
    }
    return null;
  };
  await bagTab(game, '재료·제작');
  check(await game.press('만들기', /^작업대/), '[재료·제작]에 작업대 [만들기]가 있다');
  await closeBag(game);
  await placeFor(at('workbench'), '작업대 세우기', '작업대 ×');

  // 3. A torch from the bag, onto other open floor.
  await placeFor(at('torch'), '횃불 세우기', /^횃불 ×/);

  // 4. Stone floor: made at the workbench (beside it), laid on open floor.
  await mine(async () => count(await inv(), 'stone') >= 4, 150);
  const bench = (await near()).find(a => a.tile === 'Workbench');
  if (!bench) {
    // Dug away from it for the stone: back beside it, as a person would walk back down the tunnel.
    await walkTo('Workbench', '돌 바닥을 만들려고 작업대로');
  }
  // Stone floor is the workbench's: its window (U6), shown only what can be made, as a person might.
  await stationTab(game, '돌 바닥');
  const rows = await game.find('만들기', /^돌 바닥/);
  const made = await makeOne('돌 바닥', 'stone_floor');
  await closeBag(game);
  check(made, '작업대 곁에서 돌 바닥 [만들기]');
  if (!made) {
    note(`  - 돌 바닥 줄: ${rows.map(b => `${b.enabled ? '눌림' : '안 눌림'}${b.shown ? '' : '(가려짐)'} "${b.row}"`).join(' / ') || '없음'}, 돌 ${count(await inv(), 'stone')}`);
    await why('돌 바닥');
  }
  await placeFor(at('floor'), '돌 바닥 깔기', /^돌 바닥 ×/);

  // 5. Six copper ores: the nearest veins by the way there (the minimap rings the nearest; the bot knows them all within
  // a screen and a half, and goes on past the edge of what it has seen when there are none).
  await mine(async () => count(await inv(), 'copper_ore') >= 6, 150, 'CopperOre');
  if (count(await inv(), 'copper_ore') < 6) await why(`구리 ${count(await inv(), 'copper_ore')}개에서 멈춤`);
  note(`- 구리까지: 길잡이 ${pilot.counts.navs}번 물음, 걸음 ${pilot.counts.moves}번, 캐기 ${pilot.counts.digs}번(그 가운데 6초 안에 안 깨진 것 ${spent.stuck}번), 싸움 ${pilot.counts.fights}번, 멈춤 ${pilot.counts.stalls}번`);
  await game.wait(1000);
  await passed(at('copper'), '구리 광석 6개 캐기');

  const moved = new Set();
  // Where the bot is taken instead of walking back down its tunnels (once a reason, for the report).
  const taken = async (where, why) => {
    // A bot that fell gets up at the spawn (or its bed) a few seconds later: moved before that, it would be put
    // back there (the first-hour run of 2026-11-09 stood at the spawn when it went to make the rod).
    if ((await game.state()).dead) {
      note(`  - (${why}) 봇이 쓰러져 있었다: 일어날 때까지 기다린다`);
      await game.until(s => !s.dead, 15000);
      await game.wait(500);
    }
    // Walked there by the game's path finding (2026-11-11); taken there only when the way cannot be found.
    if (where.startsWith('near ') || where.startsWith('boss ')) {
      const result = await pilot.go(where, { seconds: 150 });
      if (result === 'arrived') {
        const at = pilot.last;
        if (where.startsWith('near ') && (at.x || at.y)) await turn(Math.sign(Math.round(at.x)), Math.sign(Math.round(at.y)));
        return;
      }
      note(`  - (${why}) 걸어서 못 감(${result})`);
    }
    const answer = (await game.send(`goto ${where}`)).join(' ');
    if (game.touch && where.startsWith('near ')) await game.send('face off');
    await game.wait(800);
    if (!/^ok/.test(answer)) note(`  - (${why}) goto ${where}: ${answer || '대답 없음'}`);
    if (!moved.has(why)) note(`- ${why}: 봇은 옮겨졌다(걸어서 못 가서)`);
    moved.add(why);
  };
  const ids = { 호미: 'hoe', 낚싯대: 'fishing_rod', 화로: 'furnace', '구리 주괴': 'copper_bar', 침대: 'bed', '생선 구이': 'grilled_fish' };
  // Each made at its station, in the station's window (U6).
  const craft = async name => {
    await stationTab(game, name);
    const made = await makeOne(name, ids[name]);
    await closeBag(game);
    if (!made) await why(`${name} 만들기`);
    return made;
  };
  const copperFor = async n => {
    if (count(await inv(), 'copper_ore') >= n) return;
    await mine(async () => count(await inv(), 'copper_ore') >= n, 150, 'CopperOre');
  };
  // Copper bars (2 ores each) from the furnace, until the bag holds n.
  const barsFor = async n => {
    const short = n - count(await inv(), 'copper_bar');
    if (short <= 0) return;
    await copperFor(short * 2);
    await taken('near Furnace', '구리 주괴를 녹이러 화로로 갈 때');
    for (let i = 0; i < short; i++) if (!(await craft('구리 주괴'))) break;
  };

  // 6. The furnace, before the gear (2026-12-26: copper gear is made of bars): stone 15 and copper 2 at the workbench (2026-11-10: a stone run that ended short left it unmade and
  // every goal after it standing), set down.
  if (count(await inv(), 'stone') < 15 || count(await inv(), 'copper_ore') < 2) {
    await copperFor(2);
    await mine(async () => count(await inv(), 'stone') >= 15, 300);
    note(`- 화로 재료를 모았다: 돌 ${count(await inv(), 'stone')}, 구리 ${count(await inv(), 'copper_ore')}`);
  }
  await taken('near Workbench', '작업대로 돌아갈 때');
  await craft('화로');
  await placeFor(at('furnace'), '화로 세우기', /^화로 ×/);

  // 7. A piece of copper gear of two bars, made beside the workbench and worn. (Mining skill 2 was a goal here until
  // 2026-11-09: a hundred walls, three minutes or more of digging alone, held up every goal after it.)
  await barsFor(2);
  await walkTo('Workbench', '구리 장비를 만들려고 작업대로');
  await stationTab(game, '구리 투구');
  let gear = false;
  await game.press('만들 수 있는 것만');
  for (const name of ['구리 투구', '구리 장화', '구리 갑옷']) {
    if (!gear && (await game.find('만들기', new RegExp('^' + name))).some(b => b.enabled)) gear = await game.press('만들기', new RegExp('^' + name)) && name;
  }
  // Gear takes 3 seconds by hand: the bot stays by the workbench meanwhile, as a person would watch the bar.
  if (gear) await game.wait(3800);
  await game.press('모두 보기', undefined, { quiet: true });
  check(!!gear, `구리 장비 하나를 만든다 (${gear || '재료 부족'})`);
  if (gear) {
    await bagTab(game, '장비');
    await pick(game, new RegExp(gear));
    await game.press('장착');
  }
  await closeBag(game);
  await game.wait(1000);
  await passed(at('copper_gear'), '구리 장비 하나 만들기');
  await game.shot('first-gear', '처음 10분 끝');
  if (!hourLong) {
    // A second class at level 25 (the class overhaul, Docs/ClassW0.md; 10 before): the slot opens, the banner says so,
    // and the skills page offers the other classes again, free. Two is the most.
    // In parts: a snapshot carries 14 events at most (WorldHost.MaxEventsPerSnapshot), so 23 levels at once lose the
    // last ones and the banner stops at 16 (2026-12-26). A player goes up one at a time.
    for (let part = 0; part < 9; part++) {
      await game.send('xp 900');
      await game.wait(300);
    }
    // A long banner wraps over lines (Ui.Wrap), so the words may come with a line break between them.
    // Read off the banner itself, every one that came kept for the report.
    const banners = new Set();
    const up = await game.until(t => {
      if (t.banner) banners.add(t.banner);
      return /클래스를\s*하나\s*더\s*고를\s*수\s*있다/.test(t.banner || '');
    }, 15000, () => game.texts());
    check(!!up, `레벨 25가 되면 "클래스를 하나 더 고를 수 있다" 알림 (${[...banners].join(' / ') || '배너 없음'})`);
    await bagTab(game, '스킬');
    check(await game.press('고르기', /^화염술사:/), '레벨 25에는 [스킬] 탭에 다시 [고르기]가 있다');
    const two = await game.until(i => i.classes === 'warrior,fire_mage', 4000, game.inventory);
    check(!!two, `둘째 클래스를 금화 없이 고른다 (${(await game.inventory()).classes})`);
    check(/클래스 2\/2/.test(await game.allText()) && (await game.find('고르기')).length === 0, '고른 뒤에는 "클래스 2/2"이고 [고르기]가 없다(둘까지)');
    await game.shot('second-class', '둘째 클래스를 고른 [스킬] 탭');
    await closeBag(game);
  }
  if (hourLong) await onwards();

  note('\n목표마다 걸린 때:\n');
  for (const line of steps) note(`- ${line}`);
  // The run's numbers by the game's state (BotReport, the same tables as the sim's CoreSandbox --hour).
  const numbers = await game.ask(`botreport 웹 ${game.touch ? '휴대폰' : 'PC'}`);
  if (typeof numbers === 'string') note('\n### 숫자 지표\n\n' + numbers);
  note(`\n- 길잡이: ${pilot.counts.navs}번 물음, 걸음 ${pilot.counts.moves}, 캐기 ${pilot.counts.digs}, 싸움 ${pilot.counts.fights}, 멈춤 ${pilot.counts.stalls}, 막힘 ${pilot.counts.stuck}`);
  await game.context.close();

  // ---- From level 3 on, the rest of the first hour ----
  async function onwards() {
    // Walks onto the drops lying near.
    const gather = async seconds => {
      await pilot.go('loot', { seconds });
    };
    // Monsters felled on the run so far (the game's bestiary, by kind).
    const felled = async () => ((await game.ask('sense')).kills || '').split(',').filter(Boolean).reduce((n, k) => n + Number(k.split(':')[1]), 0);
    // Fights the nearest monsters until `enough` (or the time runs out): the game's path finding takes the bot to the
    // nearest within a screen and a half, not much above its level, and on past the edge of what it has seen when
    // there is none (2026-11-10: looking only at the screen, the hunts met no monster in five runs). Drinks below 40%
    // health on the way; picks up what falls.
    // With a kind, only that one (the bed's gel comes from slimes alone, 2026-11-11: the web run hunted 49 of seven
    // kinds and had two gel).
    const hunt = async (enough, seconds, kind = null) => {
      const before = await felled();
      const end = Date.now() + seconds * 1000;
      let result = 'time';
      while (Date.now() < end) {
        const s = await game.state();
        if (s.dead) {
          await game.until(t => !t.dead, 15000);
          continue;
        }
        if (s.health < s.maxHealth * 0.4) await drink();
        const low = async () => {
          const t = await game.state();
          return t.health < t.maxHealth * 0.4;
        };
        result = await pilot.go(kind ? `monster ${kind}` : 'monster', { until: async () => (await enough()) || (await low()), seconds: Math.max(5, (end - Date.now()) / 1000) });
        if (result === 'done' && (await enough())) break;
        if (result === 'done') await gather(3);
        if (result === 'stuck' || result === 'noway') break;
      }
      await gather(4);
      if (!(await enough())) note(`  - (사냥: ${result}) ${seconds}초 안에 다 못 이룸`);
      return (await felled()) - before;
    };

    // In the guide's order (goals.csv, 2026-12-26): level 3, a skill, the copper armor, the warden, the bed and a
    // passive, then planting, tilling, fishing, cooking, selling, the mining skill and level 5.
    // Level 3 by hunting, away from the spawn, as the goal's hint says.
    const early = await hunt(async () => (await game.state()).level >= 3, 300);
    note(`- 레벨 3까지 사냥: ${early}마리, 레벨 ${(await game.state()).level}`);
    await game.wait(800);
    await passed(at('level3'), '레벨 3 되기');

    // The first skill, with the points levels 2 and 3 gave.
    await bagTab(game, '스킬');
    check(await game.press('배우기'), '레벨 3에는 [스킬] 탭에 [배우기]가 있다');
    await game.wait(500);
    await closeBag(game);
    await passed(at('skill'), '스킬 하나 배우기');

    // The copper armor before the warden (2026-11-25, Docs/Difficulty.md: a band's blows are made against its full
    // armor): the helmet, chest and boots not yet worn, made at the workbench and worn.
    for (const [name, id, bars] of [['구리 투구', 'copper_helmet', 2], ['구리 갑옷', 'copper_armor', 4], ['구리 장화', 'copper_boots', 2]]) {
      if (Object.values((await inv()).worn || {}).includes(id)) continue;
      if (items(await inv(), id) === 0) {
        await barsFor(bars);
        await walkTo('Workbench', `${name}을 만들려고 작업대로`);
        await stationTab(game, name);
        await game.press('만들 수 있는 것만', undefined, { quiet: true });
        await game.press('만들기', new RegExp('^' + name), { quiet: true });
        for (let i = 0; i < 10 && items(await inv(), id) === 0; i++) await game.wait(500);
        await game.press('모두 보기', undefined, { quiet: true });
        await closeBag(game);
      }
      if (items(await inv(), id) > 0) {
        await bagTab(game, '장비');
        await pick(game, new RegExp(name));
        await game.press('장착');
        await closeBag(game);
      }
    }
    await game.wait(800);
    const armored = (await inv()).worn || {};
    note(`- 수호자 앞 구리 방어구: ${['copper_helmet', 'copper_armor', 'copper_boots'].filter(id => Object.values(armored).includes(id)).join(', ') || '없음'}`);
    await passed(at('copper_armor_set'), '구리 방어구 갖추기');

    // The cave warden, fought with what the bot has: up to eight tries in ten minutes, back to the arena after a
    // fall. Two levels more first (the bot dodges slower than a person; at level 3 it fell five times and at level 4
    // eight, at level 6 none, 2026-11-10).
    if ((await game.state()).level < 5) {
      // Up to eight minutes (2026-11-11: five ended at level 4 on the web, and the warden then felled the bot seven
      // times in ten minutes).
      const more = await hunt(async () => (await game.state()).level >= 5, 480);
      note(`- 수호자 앞 사냥: ${more}마리, 레벨 ${(await game.state()).level}`);
    }
    // The points a player spends before a boss (the HUD keeps saying 스킬 포인트·특성 포인트): every [배우기] and
    // [올리기] on the skills page, then the passive tree's open nodes (2026-11-10: the bot fought the warden with them
    // all unspent).
    await bagTab(game, '스킬');
    let raised = 0;
    for (let i = 0; i < 8; i++) {
      const b = (await game.buttons()).find(x => x.shown && x.enabled && /^(배우기|올리기)$/.test(x.label));
      if (!b) break;
      await game.tapAt(b.cx, b.cy);
      await game.wait(500);
      raised++;
    }
    await game.press('특성');
    for (let i = 0; i < 6; i++) {
      const nodes = (await game.buttons()).filter(b => b.shown && b.enabled && /: /.test(b.label) && b.label.length > 4);
      const node = nodes[i % Math.max(1, nodes.length)];
      if (!node) break;
      await game.tapAt(node.cx, node.cy);
      await game.wait(300);
      await game.press('배우기', undefined, { quiet: true });
      await game.wait(400);
    }
    await closeBag(game);
    note(`- 수호자 앞에서 포인트를 썼다: 스킬 ${raised}번, 특성 ${(await inv()).passives}점`);
    const wardenAt = Date.now();
    let falls = 0;
    let dodges = 0;
    let rolls = 0;
    let rolledAt = 0;
    let swings = 0;
    let wakes = 0;
    let closest = Infinity;
    let lowest = Infinity;
    await slot(1);
    await taken('boss cave_warden', '동굴 수호자에게 갈 때(HUD에 방향과 거리가 나온다)');
    // Fifteen minutes since 2026-11-25 (Docs/Difficulty.md): in ten the web bot, one action a round trip, took the
    // warden to 159 of 690 and fell twice; most of the time goes on the walk back.
    while (Date.now() - wardenAt < 900000 && (await goalNow()).n <= at('boss') && falls < 8) {
      const s = await game.state();
      if (s.dead) {
        falls++;
        await game.until(t => !t.dead, 15000);
        await taken('boss cave_warden', '쓰러진 뒤 동굴 수호자에게 다시 갈 때');
        continue;
      }
      if (s.health < s.maxHealth * 0.5) await drink();
      // Asleep: onto the four plates round it, as the story's second step and the arena's own line ("발판 밟기 1/4") say.
      // (state's bossAt is only for a boss awake.) The arena first, or 'gimmick' would take another boss's nearer plates.
      if (/cave_warden:[^ ]*:Dormant/.test(s.bosses || '')) {
        await gather(5);
        await game.send('goto arena cave_warden');
        await game.wait(500);
        for (let n = 1; n <= 4; n++) {
          await game.send(`goto gimmick ${n}`);
          await game.wait(700);
        }
        const woke = await game.until(t => t.dead || !/cave_warden:[^ ]*:Dormant/.test(t.bosses || ''), 4000);
        wakes += woke && !woke.dead ? 1 : 0;
        continue;
      }
      // A warning on the floor underfoot: out of it first, as the goal's hint says, the way the screen shows clear
      // (the nearest safe spot, diagonals too).
      const away = offset(s.danger);
      if (away && (away[0] || away[1])) {
        // Out of it by the dodge roll when it is ready, as the goal's hint says (2026-11-25, Docs/Difficulty.md: a
        // warden's blow now takes two fifths of the health), else on foot.
        if (Date.now() - rolledAt > 1000 && !s.rolling) {
          await roll(away[0], away[1]);
          rolledAt = Date.now();
          rolls++;
        } else await move(away[0], away[1]);
        dodges++;
        continue;
      }
      const boss = offset(s.bossAt);
      if (!boss) {
        // Felled, or not to be seen: the drops, or to it by the way there.
        await gather(5);
        if ((await goalNow()).n > at('boss')) break;
        await pilot.go('fight cave_warden', { seconds: 4 });
        continue;
      }
      const d = Math.hypot(boss[0], boss[1]);
      closest = Math.min(closest, d);
      const hp = (s.bosses || '').match(/cave_warden:(\d+)\//);
      if (hp) lowest = Math.min(lowest, Number(hp[1]));
      if (/pickaxe/.test(s.weapon || '')) await slot(1);
      // A monster at the bot's side (the arena's sand scorpions) first, or it wears the bot down.
      const add = offset(s.foe);
      if (add && Math.hypot(add[0], add[1]) < 1.6 && d > 2.4) {
        await strike(add[0], add[1], 400);
        continue;
      }
      if (d > 2.2) {
        // Round what is in the way by the game's path finding (a person sees the way on the screen).
        const step = await game.ask('nav fight cave_warden');
        if (step.do === 'move') await move(step.x, step.y);
        else await move(boss[0] * (d - 1.8) / d, boss[1] * (d - 1.8) / d);
      } else {
        // The class's skills too, as a player would (Q, E), aimed at it.
        if (!game.touch) {
          await game.send(`face ${(boss[0] / d).toFixed(2)} ${(boss[1] / d).toFixed(2)}`);
          await game.page.keyboard.press('q');
          await game.page.keyboard.press('e');
          await game.send('face off');
        }
        await strike(boss[0], boss[1], 450);
        swings++;
      }
    }
    await gather(5);
    const fought = await game.state();
    note(`- 동굴 수호자: ${Math.round((Date.now() - wardenAt) / 1000)}초, 발판으로 깨움 ${wakes}번, 쓰러짐 ${falls}번, 피하기 ${dodges}번(구르기 ${rolls}번), 휘두름 ${swings}번, 가장 가까이 ${closest.toFixed(1)}칸, 가장 낮은 체력 ${lowest}, 레벨 ${fought.level}, 무기 ${fought.weapon} (${fought.bosses.split(' ').find(b => b.startsWith('cave_warden')) || ''})`);
    await game.shot('hour-warden', '동굴 수호자와 싸운 뒤');
    // Since the difficulty rework (2026-11-26, Docs/Difficulty.md: a band-geared player loses ~40% a hit to the warden),
    // this bot, asking the game one step at a time and slower to dodge than a person, may not finish it in 15 minutes;
    // the owner said the bots under-read how a careful person plays, so the warden is not softened for it. What is
    // checked: the guide brought the bot to the warden in its band's armour and it took the warden past half. Whether
    // it fell is written down (and the sandbox bot, --hour, kills it on every seed).
    const wardenMax = Number(((fought.bosses || '').match(/cave_warden:\d+\/(\d+)/) || [])[1]) || 690;
    const killed = (await goalNow()).n > at('boss');
    steps.push(`${clock()} 목표 ${at('boss')} "동굴 수호자 쓰러뜨리기" ${killed ? '이룸' : `못 이룸(가장 낮은 체력 ${lowest}/${wardenMax}, 쓰러짐 ${falls})`}`);
    check(killed || lowest <= wardenMax / 2, `안내대로 구리 방어구를 갖추고 동굴 수호자와 싸워 절반 넘게 깎는다 (${killed ? '쓰러뜨림' : `${lowest}/${wardenMax}`}, ${clock()})`);
    if (!killed) {
      // The guide waits at the warden; the later goals could not be told apart from it. Recorded as failed above,
      // then the guide is moved on to the bed (playtest "guide") so the rest is still checked (2026-11-11).
      await game.send('guide bed');
      await game.wait(800);
      note('  - 수호자를 못 잡아 안내를 침대 목표로 넘기고 뒤 목표를 이어서 본다(guide bed)');
    }

    // A bed: stone 6 and slime gel 3, the gel from slimes; and two more for the rod after it (the guide's order since
    // 2026-11-11 makes the bed before the rod, so the torch goal's two gel go into the bed).
    // Until both are in the bag (2026-11-10: three minutes of hunting left it short of gel, and the bed unmade).
    for (let round = 0; round < 3; round++) {
      const bag = await inv();
      if (count(bag, 'slime_gel') >= 5 && count(bag, 'stone') >= 6) break;
      await hunt(async () => count(await inv(), 'slime_gel') >= 5, 240, 'slime');
      await mine(async () => count(await inv(), 'stone') >= 6, 90);
    }
    note(`- 침대 재료: 슬라임 젤 ${count(await inv(), 'slime_gel')}, 돌 ${count(await inv(), 'stone')}`);
    await taken('near Workbench', '작업대로 돌아갈 때');
    await craft('침대');
    await placeFor(at('bed'), '침대 세우기', /^침대 ×/);
    // Learned before the warden already (the points spent there), so it passes at once.
    await passed(at('passive'), '특성 하나 배우기');

    // The two spores a new character has, planted on the cave floor ahead.
    await faceOpen();
    await bagTab(game, '재료·제작');
    await game.press('심기', '버섯 포자');
    await closeBag(game);
    await game.wait(800);
    await passed(at('plant'), '버섯 심기');

    // Copper and stone for the hoe and the rod (copper 2 + 2, stone 2 + 1).
    await copperFor(4);
    await mine(async () => count(await inv(), 'stone') >= 5, 150);
    await taken('near Workbench', '작업대로 돌아갈 때');

    // A hoe, and [밭 갈기] on the floor ahead (other open sides when it does not take).
    const hoe = await craft('호미');
    note(`- 호미: ${hoe ? '만듦' : '못 만듦'} (구리 ${count(await inv(), 'copper_ore')}, 돌 ${count(await inv(), 'stone')}, 호미 ${count(await inv(), 'hoe')})`);
    const tilled = [];
    for (let attempt = 0; attempt < 4 && (await goalNow()).n <= at('hoe'); attempt++) {
      const at = await faceOpen(tilled);
      if (!at) break;
      tilled.push(`${at.dx},${at.dy}`);
      await bagTab(game, '재료·제작');
      const pressed = await game.press('밭 갈기', '호미', { quiet: attempt > 0 });
      await game.wait(500);
      const s = await game.state();
      await closeBag(game);
      await game.wait(600);
      if (s.ahead !== 'Soil') {
        note(`  - (밭 갈기 ${attempt + 1}번째) 눌림 ${pressed}, 바라본 쪽 ${at.dx},${at.dy}, 앞 칸 ${s.ahead}, 그 칸 ${JSON.stringify(await game.look(at.dx, at.dy))}`);
        await why('밭 갈기');
      }
    }
    await passed(at('hoe'), '밭 갈기');

    // A rod (slime gel 2, from the slimes before the bed), at the nearest water.
    await taken('near Workbench', '작업대로 돌아갈 때');
    await craft('낚싯대');
    // Fishes at the water in front, pressing the rod's button as the bite comes, until `enough` (or the time runs out).
    let strikes = 0;
    const fishUntil = async (enough, seconds) => {
      await bagTab(game, '재료·제작');
      await game.press('낚시', '낚싯대');
      const rod = (await game.find(/^(낚시|걷기|낚아채기!)$/, '낚싯대'))[0];
      const end = Date.now() + seconds * 1000;
      const seen = { wait: 0, bites: 0, fights: 0 };
      while (rod && Date.now() < end && !(await enough())) {
        const st = await game.state();
        // A monster near first (2026-11-11: a spore shooter's shots broke every line in the sim): the bag shut, the
        // monster fought by the game's path finding, then back to the water and the rod.
        const foe = offset(st.foe);
        if (foe && Math.hypot(foe[0], foe[1]) < 6) {
          seen.fights++;
          await closeBag(game);
          await pilot.go('monster', { until: async () => { const t = offset((await game.state()).foe); return !t || Math.hypot(t[0], t[1]) >= 6; }, seconds: 30 });
          await taken(waterAt, '낚시하다 몬스터를 잡은 뒤 물가로');
          await bagTab(game, '재료·제작');
          await game.press('낚시', '낚싯대');
          continue;
        }
        const f = st.fishing;
        if (f === 'wait') seen.wait++;
        if (f && f.startsWith('bite')) seen.bites++;
        if (f === 'bite in') {
          await game.tapAt(rod.cx, rod.cy);
          strikes++;
          await game.wait(700);
        } else if (!f) {
          await game.tapAt(rod.cx, rod.cy);
          await game.wait(400);
        }
      }
      await closeBag(game);
      note(`  - (낚시) 기다림 ${seen.wait}번 봄, 입질 ${seen.bites}번 봄, 몬스터 먼저 ${seen.fights}번${rod ? '' : ', 낚싯대 단추 없음'}`);
    };
    let waterAt = 'near Water Cave';
    // At the dirt cave's water (2026-11-11: the cooking goal after it wants two cave minnows, which live there
    // alone; the playtest's "nav near Water Cave"), until the goal and the two minnows.
    await taken('near Water Cave', '흙 동굴 물웅덩이를 찾을 때(안내는 "동굴 가장자리 물웅덩이"라고만 한다)');
    await fishUntil(async () => (await goalNow()).n > at('fishing') && count(await inv(), 'cave_minnow') >= 2, 240);
    note(`- 낚시: 낚아채기 ${strikes}번, 송사리 ${count(await inv(), 'cave_minnow')}`);
    await passed(at('fishing'), '물고기 낚기');

    // Cooking (2026-11-11): grilled fish from two minnows, made beside the furnace as the goal's hint says.
    await taken('near Furnace', '화로로 갈 때');
    const cooked = await craft('생선 구이');
    note(`- 요리: 생선 구이 ${cooked ? '만듦' : '못 만듦'} (송사리 ${count(await inv(), 'cave_minnow')}, 생선 구이 ${count(await inv(), 'grilled_fish')})`);
    if (!(await passed(at('cook'), '요리 하나 만들기'))) {
      // Recorded as failed; moved on, or every goal after it would read as failed too.
      await game.send('guide merchant');
      await game.wait(800);
      note('  - 요리를 못 해 안내를 상인 목표로 넘긴다(guide merchant)');
    }

    // Ten coins: what the merchant buys of the bag (fish, ore, mushrooms), at the stall near the spawn.
    await taken('near MerchantStall', '상인 노점으로 갈 때');
    await bagTab(game, '상인');
    await game.press('팔기');
    for (let i = 0; i < 40 && count(await inv(), 'coin') < 10; i++) {
      const sell = (await game.find('팔기')).find(b => b.enabled && b.shown && /광석|송사리|메기|송어|게 ×|새우|버섯|젤/.test(b.row || ''));
      if (!sell) break;
      await game.tapAt(sell.cx, sell.cy);
      await game.wait(350);
    }
    note(`- 상인: 금화 ${count(await inv(), 'coin')}`);
    await closeBag(game);
    await game.wait(800);
    await passed(at('merchant'), '상인에게 팔아 금화 10개 모으기');

    // The merchant's request of the day (2026-11-11): what it needs is in the goal list once she has been met
    // ("부탁: 상인 도라 · 생선 구이 0/3"). Grilled fish: minnows from the dirt cave's water, made at the furnace;
    // mushroom spores: bought from her. Then [건네기] in her [부탁].
    // The entry's title and what it needs may come as separate lines: the title's line and the one after it.
    const requestLine = async () => {
      const hud = (await game.texts()).hud || [];
      const i = hud.findIndex(l => /^부탁: 상인 도라/.test(l));
      return i < 0 ? '' : /\d+\/\d+/.test(hud[i]) ? hud[i] : `${hud[i]} · ${hud[i + 1] || ''}`;
    };
    // What the request needs, from her [부탁] page ("필요한 것: 버섯 포자 10"; 2026-11-11: the goal list did not always
    // show the request), against the bag.
    const things = { '버섯 포자': 'mushroom_spore', '생선 구이': 'grilled_fish' };
    await taken('near MerchantStall', '부탁을 보러 상인에게');
    await bagTab(game, '상인');
    await game.press('부탁');
    await game.wait(400);
    const page = (await game.allText()).replace(/\s*\n\s*/g, ' ');
    await closeBag(game);
    const needLine = ((page.match(/필요한 것: ([^|"]+)/) || [])[1] || '').trim();
    note(`- 부탁: ${needLine || '읽지 못함'} (목표 목록: ${(await requestLine()) || '없음'})`);
    const short = {};
    for (const m of needLine.matchAll(/([^\d·,]+?) (\d+)/g)) {
      const name = m[1].trim();
      short[name] = Math.max(0, +m[2] - (things[name] ? count(await inv(), things[name]) : 0));
      if (!things[name]) note(`  - 봇이 모을 줄 모르는 부탁이다: ${name}`);
    }
    const fish = short['생선 구이'] || 0;
    if (fish > 0) {
      await taken('near Water Cave', '부탁의 생선을 낚으러 갈 때');
      await fishUntil(async () => count(await inv(), 'cave_minnow') >= fish * 2, 300);
      await taken('near Furnace', '부탁의 생선을 구우러 화로로');
      for (let i = 0; i < fish && count(await inv(), 'cave_minnow') >= 2; i++) await craft('생선 구이');
    }
    const spores = short['버섯 포자'] || 0;
    if (spores > 0) {
      await taken('near MerchantStall', '버섯 포자를 사러 상인에게');
      await bagTab(game, '상인');
      await game.press('사기');
      const goal = count(await inv(), 'mushroom_spore') + spores;
      for (let i = 0; i < 20 && count(await inv(), 'mushroom_spore') < goal; i++) {
        if (!(await game.press('사기', '버섯 포자', { quiet: i > 0 }))) break;
        await game.wait(350);
      }
      note(`  - 버섯 포자를 샀다: ${count(await inv(), 'mushroom_spore')}`);
      await closeBag(game);
    }
    await taken('near MerchantStall', '부탁을 건네러 상인에게');
    await bagTab(game, '상인');
    await game.press('부탁');
    const handed = await game.press('건네기', undefined, { quiet: true });
    await game.wait(800);
    if (!handed) await game.shot('hour-request', '건네지 못한 [부탁]');
    await closeBag(game);
    note(`- 부탁 건네기: ${handed ? '누름' : '못 누름'} (지금: ${(await requestLine()) || '목표 목록에서 사라짐'})`);
    if (!(await passed(at('request'), '부탁 하나 들어주기'))) {
      await game.send('guide life_mining');
      await game.wait(800);
      note('  - 부탁을 못 들어줘 안내를 채굴 기술 목표로 넘긴다(guide life_mining)');
    }

    // Mining skill 2, from all the walls dug so far and more.
    // Level 2 is 100 mining experience, a wall each (ore two), so it can take some minutes after the copper.
    const lifeBefore = (await inv()).life;
    const stoneBefore = count(await inv(), 'stone');
    const digsBefore = spent.digs;
    const stuckBefore = spent.stuck;
    await mine(async () => (await goalNow()).n > at('life_mining'), 900);
    // What the ten minutes went on (2026-11-10: three runs ended this step at level 1).
    note(`- 채굴 기술 단계: 생활 경험치(농사,낚시,요리,채굴) ${lifeBefore} → ${(await inv()).life}, 돌 ${stoneBefore} → ${count(await inv(), 'stone')}, 친 벽 ${spent.digs - digsBefore}번, 6초 안에 안 깨진 것 ${spent.stuck - stuckBefore}번`);
    await passed(at('life_mining'), '채굴 기술 2레벨 되기');

    // Level 5 by hunting.
    const kills = await hunt(async () => (await game.state()).level >= 5, 300);
    note(`- 레벨 5까지 사냥: ${kills}마리, 레벨 ${(await game.state()).level}`);
    await game.wait(800);
    await passed(at('level5'), '레벨 5 되기');
    await game.shot('hour-end', '처음 한 시간 끝');
  }
}

// Candidate 15 of Docs/Research2026-11.md (2026-11-11): the host may make the days longer. The menu's button goes
// round the lengths; a longer day runs the clock slower than play, and the client's clock keeps the host's pace.
async function time(browser) {
  note('\n## 하루 길이 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  // On the settings page and the new world page since T3 (it was on the [게임 시작] page).
  await menuPage(game, '설정');
  const lengths = [];
  for (let i = 0; i < 4; i++) {
    const b = (await game.find(/^하루 길이:/))[0];
    if (!b) break;
    lengths.push(b.label.replace('하루 길이: ', ''));
    await game.press(b.label);
  }
  check(lengths.join(',') === '20분,30분,40분,60분', `메뉴의 [하루 길이]가 20→30→40→60분으로 돈다 (${lengths.join(' → ')})`);
  // Back at 20 after going round: two presses make it 40.
  await game.press('하루 길이: 20분');
  await game.press('하루 길이: 30분');
  check((await game.find('하루 길이: 40분')).length === 1, '[하루 길이: 40분]으로 맞춘다');
  await game.startSolo('daylength');
  await game.wait(1200);
  let s = await game.state();
  check(s.dayMinutes === 40, `고른 하루 길이로 월드가 열린다 (${s.dayMinutes}분)`);
  const before = await game.state();
  await game.wait(3000);
  const after = await game.state();
  const ratio = (after.clockTicks - before.clockTicks) / Math.max(1, after.tick - before.tick);
  check(Math.abs(ratio - 0.5) < 0.05, `40분이면 시계가 플레이의 절반 빠르기로 간다 (${ratio.toFixed(2)})`);
  await game.shot('daylength-hud', '하루 40분 월드의 HUD');
  await game.send('daylength 20');
  const b2 = await game.state();
  await game.wait(2000);
  const a2 = await game.state();
  const ratio2 = (a2.clockTicks - b2.clockTicks) / Math.max(1, a2.tick - b2.tick);
  check(Math.abs(ratio2 - 1) < 0.05, `20분으로 돌리면 시계가 플레이와 같이 간다 (${ratio2.toFixed(2)})`);
  await game.context.close();
}

// ---------------------------------------------------------------- 난이도 고르기 (2026-12-03, Docs/Difficulty.md 난이도 고르기)
// The new world page has a row of three difficulties (쉬움, 보통, 어려움), the chosen one lit and its multipliers under
// them; the world is made at the one chosen, its row in the list says so, the host and the client both play at it, and
// the settings page in the game shows it. On a PC, a phone upright and a small phone on its side.
async function difficulty(browser) {
  for (const profileName of ['pc', 'phone', 'phone-wide-small']) {
    note(`\n## 난이도 고르기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.toWorldList();
    await game.press('새 월드');
    let t = await game.until(r => r.title && r.title.page === 'makeworld', 5000);
    check(!!t && t.title.makeDifficulty === 'easy', `${profileName}: 새 월드 화면은 쉬움에서 시작한다 (${t && t.title.makeDifficulty})`);
    const rows = [];
    for (const key of ['easy', 'normal', 'hard']) rows.push(...(await game.find(`난이도: ${key}`)).filter(b => b.shown));
    check(rows.length === 3, `${profileName}: 난이도 단추가 셋 보인다 (${rows.map(b => b.label).join(', ')})`);
    const out = rows.filter(b => b.rect[0] < -0.5 || b.rect[0] + b.rect[2] > b.screen.width + 0.5 || b.rect[1] + b.rect[3] > b.screen.height + 0.5);
    check(out.length === 0, `${profileName}: 난이도 단추가 화면 안에 들어간다 (${out.map(b => b.label).join(', ') || '모두 안'})`);
    await game.press('난이도: hard');
    t = await game.until(r => r.title && r.title.makeDifficulty === 'hard', 3000);
    check(!!t, `${profileName}: [어려움]을 누르면 어려움이 골라진다`);
    const written = ((await game.texts()).written || []).join(' ');
    check(/몬스터 체력 2\.5배 · 공격력 1\.3배/.test(written), `${profileName}: 고른 난이도의 배율이 설명에 보인다 (${(written.match(/어려움[^.]*/) || [''])[0]})`);
    await game.shot(`difficulty-make-${profileName}`, '새 월드 화면: 난이도 [어려움]을 고르고 배율 설명');
    await game.press('난이도: normal');
    t = await game.until(r => r.title && r.title.makeDifficulty === 'normal', 3000);
    check(!!t && /몬스터 체력 1\.5배 · 공격력 1\.1배/.test(((await game.texts()).written || []).join(' ')), `${profileName}: [보통]으로 바꾸면 설명도 1.5배·1.1배`);
    await game.press('난이도: hard');
    await game.until(r => r.title && r.title.makeDifficulty === 'hard', 3000);
    await game.press('만들기');
    t = await game.until(r => r.title && r.title.page === 'worlds', 5000);
    check(!!t && t.title.newWorldDifficulty === 'hard', `${profileName}: 만든 월드가 어려움으로 남는다 (${t && t.title.newWorldDifficulty})`);
    await game.shot(`difficulty-list-${profileName}`, '월드 목록: 새 월드 줄에 시드와 어려움');
    await game.press('혼자 하기');
    check(!!(await game.until(r => r.playing, 30000)), `${profileName}: 어려움 월드로 들어간다`);
    await game.wait(1200);
    const s = await game.state();
    check(s.difficulty === 'hard' && s.clientDifficulty === 'hard', `${profileName}: 호스트와 화면 모두 어려움 (${s.difficulty}, ${s.clientDifficulty})`);
    await game.send('monsters hold');
    if (game.touch) await game.press('메뉴');
    else await game.page.keyboard.press('Escape');
    await game.until(r => r.hub, 3000);
    await game.press('설정', '메뉴');
    await game.wait(600);
    const inGame = ((await game.texts()).written || []).join(' ');
    check(/난이도: 어려움 — 몬스터 체력 2\.5배 · 공격력 1\.3배/.test(inGame), `${profileName}: 게임 안 설정 화면에 이 월드의 난이도 (${(inGame.match(/난이도:[^.]*/) || [''])[0]})`);
    await game.shot(`difficulty-settings-${profileName}`, '게임 안 설정 화면 위의 「이 월드」 난이도');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 아레나 컨셉과 입장 연출 (2026-11-17, Docs/Bosses.md)
// Every boss's arena is dressed to its own idea (arenas.csv): a picture of each with the boss held asleep, and the
// report says its kind and that it is dressed. Then the entrances: the four with a motion of their own are photographed
// as they come in (asleep, early, midway, the beat, at rest), with their name card; a common one; the short way the
// second time; and the card on a phone held upright and sideways with the longest name.
const ArenaList = [
  ['cave_warden', 'Ruin', '동굴 수호자', '무너진 신전'], ['crystal_queen', 'Nest', '수정 거미 여왕', '수정 둥지'], ['lava_titan', 'Caldera', '용암 거인', '용암 분지'],
  ['void_lord', 'Altar', '공허의 군주', '소환 제단'], ['tide_serpent', 'Flooded', '물살 뱀', '수몰된 홀'], ['antlion', 'Pit', '개미귀신', '모래 구덩이'],
  ['mad_general', 'Warcamp', '미쳐 버린 장군 모르그', '전쟁 진지'], ['crown_wraith', 'Chapel', '왕관의 망령', '가라앉은 예배당'],
  ['vein_eater', 'Mine', '광맥 포식자 그룸', '광산 갱도'], ['shrine_samurai', 'Dojo', '벚꽃 검귀 시구레', '벚꽃 결투장'],
  ['black_knight', 'Hall', '흑철 기사 발두인', '흑철 왕좌의 방'], ['silk_mother', 'Web', '실 잣는 어미 아라네', '거미줄 납골당'],
];
const ArenaForms = { cave_warden: 'Pillars', crystal_queen: 'Pillars', mad_general: 'Gorge', tide_serpent: 'Islands', shrine_samurai: 'Gorge', antlion: 'Funnel',
  lava_titan: 'Moat', void_lord: 'Ring', crown_wraith: 'Pillars', vein_eater: 'Warren', black_knight: 'Gorge', silk_mother: 'Tiers' };
const ArenaLairs = ['lava_titan', 'void_lord', 'crown_wraith', 'vein_eater', 'black_knight', 'silk_mother'];
// [boss, whole entrance seconds, short seconds, what it does]
const OwnEntrances = [
  ['cave_warden', 4.2, 1.4, '바위 더미가 눈과 핵을 밝히고 일어나 두 주먹으로 바닥을 내려찍는다'],
  ['crystal_queen', 3.6, 1.4, '결정 고치에 금빛이 번지다 깨지고, 다리를 펴고 일어나 왕관을 빛낸다'],
  ['antlion', 3.8, 1.3, '굴 바닥에 턱 끝만 내놓고 숨어 모래를 튕기다 솟아올라 턱을 닫는다'],
  ['tide_serpent', 3.6, 1.2, '물속에 잠겨 물결만 보이다 머리를 내밀고, 볏을 펴며 솟아올라 포효한다'],
  ['lava_titan', 4.0, 1.2, '용암 속에서 주먹이 먼저 나오고 몸을 끌어올려 솟구친 뒤, 식은 금에 심장부터 불이 번지며 포효한다'],
  ['crown_wraith', 3.8, 1.2, '바닥에 놓인 녹슨 왕관이 떠오르고 벼락을 맞아, 안개에서 몸이 모여 팔을 펴고 포효한다'],
  ['void_lord', 3.8, 1.2, '제단 바닥에 균열이 열리고 얼음 왕관부터 솟아 눈을 밝히고, 망토를 펼치며 떠올라 포효한다'],
  ['mad_general', 3.8, 1.1, '꽂아 둔 대검 앞에 무릎 꿇었다가 일어나 칼을 뽑아 들고 포효한다'],
  ['vein_eater', 3.2, 1.2, '흙더미가 들썩이다 바닥을 뚫고 솟는다'], ['silk_mother', 3.4, 1.2, '천장에서 실을 타고 내려와 다리를 편다'],
  ['shrine_samurai', 3.6, 1.2, '정좌에서 일어나 칼자루에 손을 얹는다'], ['black_knight', 4.6, 1.4, '무릎을 펴고 망치를 끌며 나와 바닥을 내려찍는다'],
];

// ---------------------------------------------------------------- 보스 기믹 (BE2, Docs/BossEncounters.md 3절)
// BE5: a felled boss leaves an empty place in its arena; [부르기] there spends a calling item (here the warden's sigil)
// and after a 3-second gathering it comes awake. Without one the button says so and nothing is spent.
async function bosscall(browser) {
  for (const [name, profile] of [['pc', Profiles.pc], ['phone', Profiles.phone]]) {
    note(`\n## 보스 부르기 (${name})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('equip void_sword void_helmet void_armor void_boots; bosses wake; boss cave_warden fell; boss antlion fell; heal; clear; goto callspot antlion');
    await game.wait(1500);
    let s = await game.state();
    check(/cave_warden:away/.test(s.callSpots || '') && !/cave_warden/.test(s.bosses || ''), `${name}: 쓰러뜨린 파수꾼은 자리만 남는다 (${s.callSpots})`);
    check(s.callNear === true, `${name}: 빈자리 곁에 [부르기] (${s.callNear})`);
    const refused = await game.press(/^부르기/);
    await game.wait(800);
    s = await game.state();
    check(refused && /antlion:away/.test(s.callSpots || ''), `${name}: 부름 아이템 없이는 오지 않는다 (${s.callSpots})`);
    await game.shot(`bosscall-${name}-none`, '개미지옥의 빈자리: "부르기 · 부름 아이템 필요"와 거절 알림');
    await game.send('give warden_sigil 1; heal; goto callspot cave_warden');
    await game.wait(1200);
    await game.shot(`bosscall-${name}-spot`, '파수꾼의 빈자리: 희미한 원, "무너진 신전의 파수꾼의 빈자리", [부르기 · 파수꾼 문양석]');
    const pressed = await game.press(/^부르기/);
    await game.wait(700);
    s = await game.state();
    check(pressed && /cave_warden:calling/.test(s.callSpots || ''), `${name}: [부르기]로 모이기 시작 (${s.callSpots})`);
    await game.shot(`bosscall-${name}-calling`, '부르는 중: 밝아지는 원과 "부름이 울린다" 알림');
    await game.wait(3200);
    s = await game.state();
    const warden = (s.bosses || '').split(' ').find(b => b.startsWith('cave_warden')) || '';
    check(warden && !/:Dormant:/.test(warden), `${name}: 3초 뒤 파수꾼이 깨어 온다 (${warden})`);
    await game.shot(`bosscall-${name}-come`, '불려 온 파수꾼(짧은 등장)');
    await game.context.close();
  }
}

// A gimmick's steps done one after another while the boss sleeps: here the queen given "light:2>plates:3:order" by the
// playtest (no shipped arena has one yet), told everything (guidance arrow: without it the order is asked of people, clues). Lamps lit by [켜기] (a click on the PC, a tap on the phone), then plates
// stepped on in their order; one out of turn puts them out; the last wakes her. Neither a line over her nor a number over
// the things says how far along it is (2026-12-27): the things themselves do, lit or not.
async function gimmick(browser) {
  for (const [name, profile] of [['pc', Profiles.pc], ['phone', Profiles.phone]]) {
    note(`\n## 보스 기믹 (${name})\n`);
    const game = await open(browser, run, profile, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('equip void_sword void_helmet void_armor void_boots; bosses wake; guidance arrow; boss crystal_queen gimmick light:2>plates:3:order; heal; clear; goto arena crystal_queen');
    await game.wait(1500);
    let s = await game.state();
    check(s.wakeRule === 'Gimmick' && s.gimmickStep === 0 && s.gimmickThings === 2, `${name}: 첫 걸음, 등불 둘 (${s.wakeRule}, 걸음 ${s.gimmickStep}, ${s.gimmickThings}개)`);
    // BE7: a gimmick's things wear their boss's look (chosen by the boss they stand by).
    check((s.gimmickLooksShown || 0) === 2, `${name}: 등불 둘이 여왕 아레나의 모습 (${s.gimmickLooksShown})`);
    await game.shot(`gimmick-${name}-start`, '여왕의 기믹: 등불 둘과 아무 글도 없는 잠든 여왕');
    for (const n of [1, 2]) {
      await game.send(`heal; goto gimmick ${n}`);
      await game.wait(700);
      s = await game.state();
      check(s.lampNear === true, `${name}: 등불 ${n} 곁에 [켜기] (${s.lampNear})`);
      if (n === 1) await game.shot(`gimmick-${name}-lamp`, '등불 곁의 [켜기] 단추');
      const pressed = await game.press(/^켜기/);
      await game.wait(1600);
      s = await game.state();
      check(pressed && (n === 1 ? s.gimmickLit === 1 : s.gimmickStep === 1), `${name}: [켜기]로 등불 ${n} 켬 (켜짐 ${s.gimmickLit}, 걸음 ${s.gimmickStep})`);
    }
    // BE7: each lamp catching is heard in its own sound.
    const heard = kind => Number((new RegExp(`${kind}:(\\d+)`).exec(s.gimmickSounds || '') || [])[1] || 0);
    check(heard('lamp') >= 2, `${name}: 등불 둘이 켜지는 소리 (${s.gimmickSounds})`);
    check(s.gimmickThings === 3 && s.floodNumbers === 0, `${name}: 둘째 걸음, 발판 셋, 숫자 없음 (${s.gimmickThings}개, 숫자 ${s.floodNumbers})`);
    await game.shot(`gimmick-${name}-plates`, '발판 셋: 숫자도 보스 위 글도 없다');
    if (name === 'pc') {
      await game.send('heal; goto gimmick 2');
      await game.wait(600);
      s = await game.state();
      check(s.gimmickLit === 0 && s.gimmickDone === 0, `${name}: 순서가 틀리면 다 꺼진다 (켜짐 ${s.gimmickLit})`);
      await game.send('clear');
    }
    for (const n of [1, 2, 3]) {
      await game.send(`heal; goto gimmick ${n}`);
      await game.wait(600);
      if (n === 2) await game.shot(`gimmick-${name}-lit`, '발판 하나가 켜진 모습');
    }
    await game.wait(800);
    s = await game.state();
    check(!/crystal_queen:\d+\/\d+:p1:Dormant/.test(s.bosses || ''), `${name}: 마지막 걸음으로 여왕이 깬다 (${(s.bosses || '').split(' ').find(b => b.startsWith('crystal_queen'))})`);
    // BE7: a fight under way in the open world stands in its fog wall (a lair's is looked at in the twins' zone).
    if (!s.lair) {
      // Rock round an arena needs none, so only its ways in stand in fog (at least one).
      check((s.fogWallShown || 0) >= 1, `${name}: 싸움이 시작되면 아레나로 드는 길에 안개벽이 선다 (${s.fogWallShown})`);
      check(heard('fog') >= 1, `${name}: 안개벽이 서는 소리 (${s.gimmickSounds})`);
      if (s.fogWallDx !== undefined) await game.send(`heal; goto ${s.fogWallDx} ${s.fogWallDy}`);
      await game.wait(700);
      await game.shot(`gimmick-${name}-fog`, '깨어난 여왕의 아레나로 드는 길에 선 안개벽(아레나 안에서 본 모습)');
    }
    // BE7: a walled gorge of the open world (the general's camp) stands in fog at its ways in too.
    if (name === 'pc') {
      await game.send('heal; clear; goto boss mad_general');
      await game.wait(1800);
      s = await game.state();
      if (!s.lair) {
        check((s.fogWallShown || 0) >= 1, `${name}: 장군이 깨면 진영으로 드는 길에 안개벽이 선다 (${s.fogWallShown})`);
        if (s.fogWallDx !== undefined) await game.send(`heal; goto ${s.fogWallDx} ${s.fogWallDy}`);
        await game.wait(900);
        await game.shot(`gimmick-${name}-fog-general`, '깨어난 장군의 진영으로 드는 길에 선 붉은 안개벽');
      }
    }
    // BE7: the calling items' and the sigil stone's own pictures, in the bag.
    await game.send('bosses hold; heal; clear; give call_iron 1; give call_mithril 1; give call_obsidian 1; give call_void 1; give call_stardust 1; give warden_sigil 1');
    await openScreen(game, '가방');
    await game.wait(700);
    await game.shot(`gimmick-${name}-callitems`, '가방의 부름 아이템 다섯(뿔나팔: 철·미스릴·흑요석·공허·별가루)과 파수꾼 문양석');
    await game.context.close();
  }
}

// How a boss is woken is asked of people (Docs/StoryReview.md 4·5, boss_hints.csv; the crown wraith is the first): the
// quest list names who to ask, each says their piece (kept in the list and the journal), the boss's own line says what
// is seen and never the answer, a candle out of turn puts all out, and the hints grow with the time spent in its arena (hint_rules.csv): the
// player says to themselves who to ask again, that one has a "!" and tells more only when asked.
async function clues(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone', 'phone-wide']) {
    note(`\n## 보스를 불러내는 단서: 왕관의 망령 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 23 taken');
    await game.wait(1200);
    // The step before this one was the tide serpent's: not felled, 이다 and 마렌 would speak of it first.
    await game.ask('clue tide_serpent felled');
    const clue = (rest = '') => game.ask(`clue crown_wraith${rest}`);
    const hear = async (person, label, picture) => {
      await game.send(`clear; heal; goto person ${person}`);
      await game.wait(1000);
      if (picture) await game.shot(`clues-near-${picture}-${profileName}`, `${label} 곁: 단추에 "!"`);
      const button = (await game.find(new RegExp(`${label}.*말하기`)))[0];
      const spoke = await game.press(new RegExp(`${label}.*말하기`));
      let heard = '';
      for (let page = 0; page < 14; page++) {
        await game.wait(300);
        heard += ` ${await game.allText()}`;
        if (picture && page === 1) await game.shot(`clues-talk-${picture}-${profileName}`, `${label}의 말`);
        if (!(await game.press('다음', undefined, { quiet: true }))) break;
      }
      if (picture) await game.shot(`clues-last-${picture}-${profileName}`, `${label}의 마지막 줄과 "일지에 적었다"`);
      if (!(await game.press('알겠다', undefined, { quiet: true }))) await game.press('닫기', undefined, { quiet: true });
      await game.wait(600);
      return { spoke, heard, marked: !!button && button.label.startsWith('!') };
    };

    let c = await clue();
    check(c.given && !c.open && c.stage === 1, `${profileName}: 23단계를 받으면 단서 찾기가 시작된다 (단계 ${c.stage})`);
    check(/이다/.test(c.goals) && /에일라/.test(c.goals) && !/차례로/.test(c.goals), `${profileName}: 할 일에 물어볼 사람 둘, 답은 없다 (${c.goals.slice(0, 200)})`);
    await game.shot(`clues-ask-${profileName}`, '할 일: 물어볼 사람');

    const ida = await hear('fisher_ida', '이다', 'ida');
    check(ida.spoke && ida.marked && /불이 그 사람을 따라서 켜졌/.test(ida.heard) && /일지에 적었다/.test(ida.heard), `${profileName}: 이다가 본 것을 말한다 ("!" ${ida.marked})`);
    c = await clue();
    check(/불이 그 사람을 따라서 켜졌어/.test(c.told) && /에일라/.test(c.told), `${profileName}: 들은 말이 할 일에 남고 에일라가 남는다 (${c.told})`);
    // While one is still to be asked: the journal names only who has something left to say.
    await bagTab(game, '일지');
    await game.press('이야기');
    await game.wait(500);
    const book = await game.allText();
    const askLine = (book.match(/불러내는 법을 물어볼 사람:[^\n]*/) || [''])[0];
    check(/불이 그 사람을 따라서/.test(book) && /에일라/.test(askLine), `${profileName}: [일지] 이야기에 들은 말과 남은 물어볼 사람 (${askLine.slice(0, 60)})`);
    await game.shot(`clues-journal-${profileName}`, '[일지] 이야기: 들은 말과 물어볼 사람');
    await closeBag(game);
    const eila = await hear('temple_keeper', '에일라', 'eila');
    check(eila.spoke && eila.marked && /왕의 걸음은 뒤로 가지 않는단다/.test(eila.heard), `${profileName}: 에일라가 까닭을 말한다 ("!" ${eila.marked})`);
    c = await clue();
    check(/fisher_ida:1/.test(c.heard) && /temple_keeper:1/.test(c.heard) && !c.open, `${profileName}: 두 사람의 말을 다 들었다 (${c.heard})`);
    await game.shot(`clues-heard-${profileName}`, '할 일: 들은 두 마디');

    // The place itself says nothing in words: neither over the boss nor over the candles.
    await game.send('heal; clear; goto arena crown_wraith');
    await game.wait(1500);
    c = await clue();
    let s = await game.state();
    check(s.gimmickThings === 4 && s.gimmickLit === 0 && s.floodNumbers === 0, `${profileName}: 꺼진 촛대 넷, 숫자 없음 (${s.gimmickThings}개, 켜짐 ${s.gimmickLit}, 숫자 ${s.floodNumbers})`);
    await game.shot(`clues-arena-${profileName}`, '꺼진 촛대 넷');
    const light = async n => {
      await game.send(`heal; clear; goto gimmick ${n}`);
      await game.wait(700);
      return game.press(/^켜기/);
    };
    check(await light(1), `${profileName}: 입구 촛대에 [켜기]`);
    await game.until(t => t.gimmickLit === 1, 4000);
    await game.shot(`clues-lit-${profileName}`, '첫 촛대가 켜지며 퍼지는 금빛 고리');
    c = await clue();
    check(/lit 1/.test(c.signs), `${profileName}: 켜지는 표시 (${c.signs})`);
    await light(3);
    await game.wait(350);
    await game.shot(`clues-out-${profileName}`, '건너뛰어 켠 순간: 촛대가 모두 꺼지며 연기');
    s = (await game.until(t => t.gimmickLit === 0, 4000)) || (await game.state());
    c = await clue();
    check(s.gimmickLit === 0 && /out/.test(c.signs) && c.stage === 1, `${profileName}: 건너뛰면 모두 꺼지고, 틀린 것만으로는 막힌 것이 아니다 (켜짐 ${s.gimmickLit}, ${c.signs}, 단계 ${c.stage})`);
    // The last second before the time is full, standing by a candle: what they say to themselves then.
    const stuck = async (minutes, stage, name, id, picture) => {
      // Its own arena first: from the harbour another boss's things may be the nearest.
      await game.send('heal; clear; goto arena crown_wraith');
      await game.wait(1500);
      await game.send('heal; clear; goto gimmick 1');
      await game.wait(900);
      c = await clue(` minutes ${minutes}`);
      check(c.stage === stage - 1 && !c.think, `${profileName}: ${minutes}분은 아직 ${stage - 1}단계 (단계 ${c.stage}, "${c.think}")`);
      for (let i = 0; i < 20 && !c.think; i++) {
        await game.wait(250);
        c = await clue();
      }
      check(c.stage === stage && c.think.includes(name), `${profileName}: 시간이 차면 머리 위 혼잣말 (단계 ${c.stage}, "${c.think}")`);
      await game.shot(`clues-think-${picture}-${profileName}`, `촛대 곁에서 뜬 혼잣말: ${c.think}`);
      check(c.told.includes(name), `${profileName}: 할 일에도 다시 물어볼 사람 (${c.told})`);
      await game.wait(6000);
      c = await clue();
      check(!c.think, `${profileName}: 혼잣말은 잠깐 뒤 사라진다 ("${c.think}")`);
      await game.send(`clear; heal; goto person ${id}`);
      await game.wait(1000);
      c = await clue();
      check(c.marked.split(',').includes(id), `${profileName}: ${name} 머리 위에 "!" (${c.marked})`);
      await game.shot(`clues-mark-${picture}-${profileName}`, `${name} 머리 위 "!"`);
    };
    await stuck(9.98, 2, '이다', 'fisher_ida', 'ida');
    const again = await hear('fisher_ida', '이다', null);
    check(/혹시 가운데부터/.test(again.heard), `${profileName}: 이다의 두 번째 힌트`);
    await stuck(29.98, 3, '마렌', 'harbor_master', 'maren');
    const maren = await hear('harbor_master', '마렌', 'maren');
    check(/앞에서부터 하나씩/.test(maren.heard), `${profileName}: 더 막히면 마렌이 답을 말한다`);
    await game.send('heal; clear; goto arena crown_wraith');
    await game.wait(1500);
    s = await game.state();
    c = await clue();
    check(s.floodNumbers === 0 && /앞/.test(c.told), `${profileName}: 답은 할 일에 남고 촛대에는 숫자가 없다 (${c.told}, 숫자 ${s.floodNumbers})`);
    await game.shot(`clues-told-${profileName}`, '답을 들은 뒤의 촛대: 숫자 없음, 답은 할 일에');
    const him = t => (t.bosses || '').split(' ').find(b => b.startsWith('crown_wraith')) || '';
    for (const n of [1, 2, 3, 4]) {
      await light(n);
      await game.until(t => (n === 4 ? him(t) && !/:Dormant/.test(him(t)) : t.gimmickLit === n), 5000);
    }
    s = await game.state();
    check(him(s) && !/:Dormant/.test(him(s)), `${profileName}: 앞에서부터 차례로 켜면 깬다 (${him(s)})`);
    await game.shot(`clues-woke-${profileName}`, '왕좌에 맺힌 망령');
    c = await clue();
    check(c.open, `${profileName}: 깨운 뒤에는 불러내는 법을 아는 것으로 남는다`);
    await game.context.close();
  }

  // Told at once by choice: the arrows' mode gives the way without asking anyone.
  note('\n## 단서: 바로 알려 주기 (pc)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('still; guidance arrow; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 23 taken');
  await game.wait(1500);
  await game.send('heal; clear; goto arena crown_wraith');
  await game.wait(1500);
  const s = await game.state();
  const c = await game.ask('clue crown_wraith');
  check(/입구에서 왕좌 쪽으로 촛대 넷을 차례로/.test(c.goals) && s.floodNumbers === 0, `화살표 모드: 묻지 않아도 할 일이 답을 말하고, 촛대에는 숫자가 없다 (${c.goals.slice(0, 260)}, 숫자 ${s.floodNumbers})`);
  await game.shot('clues-arrow-pc', '화살표 모드: 답이 담긴 할 일');
  await game.send('guidance rumor');
  await game.context.close();
}

// The talk box's frame (Docs/StoryReview.md 2절, 7절 4번): skipping to what there is to do, asking more, reading an old talk
// again in the journal, the towns' people's own words, and what is said once a boss is gone.
async function talkbox(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone', 'phone-wide', 'pc-small']) {
    note(`\n## 대화 창: 더 묻기, 건너뛰기, 다시 읽기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 23');
    await game.wait(1000);
    const talk = async () => {
      await game.send('clear; heal; goto person harbor_master');
      await game.wait(1000);
      return game.press(/마렌.*말하기/);
    };
    // The last line all out: its buttons stand only then.
    const settle = async test => (await game.until(test, 8000)) || (await game.state());

    check(await talk(), `${profileName}: 마렌에게 [말하기]`);
    let s = await settle(t => t.talkSkip);
    check(s.talkSkip && !s.talkAsks, `${profileName}: 첫 줄에 [건너뛰기]가 있고 물음은 아직 없다 (${s.talkSkip}, "${s.talkAsks}")`);
    await game.wait(900);
    await game.shot(`talkbox-first-${profileName}`, '첫 줄: [건너뛰기]와 [다음]');
    check(await game.press('건너뛰기'), `${profileName}: [건너뛰기]를 누른다`);
    s = await settle(t => t.talkAsks);
    await game.wait(1800);
    const doing = await game.allText();
    check(/피난민은 얼마나 날랐어\?/.test(s.talkAsks) && /그 배가 가라앉던 밤에는\?/.test(s.talkAsks) && /망령이 무섭지 않아\?/.test(s.talkAsks) && !s.talkSkip, `${profileName}: 할 일 줄로 가고 물음이 셋 (${s.talkAsks})`);
    check(/망령/.test(doing), `${profileName}: 건너뛰어도 할 일을 말한다`);
    await game.shot(`talkbox-asks-${profileName}`, '건너뛴 뒤: 할 일과 더 묻기 셋, [알겠다]');
    check(await game.press('망령이 무섭지 않아?'), `${profileName}: 물음을 누른다`);
    await game.wait(1600);
    await game.shot(`talkbox-answer-${profileName}`, '물음의 답');
    for (let i = 0; i < 8 && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(500);
    s = await settle(t => t.talkAsks);
    await game.wait(2500);
    check(/\*망령이 무섭지 않아\?/.test(s.talkAsks) && !/\*그 배가/.test(s.talkAsks), `${profileName}: 물은 것만 물었다고 남는다 (${s.talkAsks})`);
    await game.shot(`talkbox-asked-${profileName}`, '답 뒤: 물은 것은 흐리게, 안 물은 것은 또렷하게');
    check(await game.press('알겠다'), `${profileName}: [알겠다]로 단계를 받는다`);
    await game.wait(900);
    let c = await game.ask('clue crown_wraith');
    check(c.given && c.stage === 1 && !c.open && !c.heard, `${profileName}: 단계를 받고 단서는 처음 그대로다 (단계 ${c.stage}, 들은 것 "${c.heard}")`);

    // Again later: still there to ask, and the one asked still faint.
    await talk();
    await game.wait(600);
    for (let i = 0; i < 8 && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(500);
    s = await settle(t => t.talkAsks);
    check(/\*망령이/.test(s.talkAsks) && /그 배가/.test(s.talkAsks), `${profileName}: 다시 말을 걸어도 물을 수 있다 (${s.talkAsks})`);
    await game.wait(2500);
    if (!(await game.press('닫기', undefined, { quiet: true }))) await game.press('알겠다', undefined, { quiet: true });
    await game.wait(500);

    // The journal: the step's own talk, and what was asked.
    await bagTab(game, '일지');
    await game.press('이야기');
    await game.wait(500);
    await game.shot(`talkbox-journal-${profileName}`, '[일지] 이야기: [다시 읽기]');
    check(await game.press('다시 읽기'), `${profileName}: [일지]의 [다시 읽기]`);
    await game.wait(600);
    s = await game.state();
    const read = await game.allText();
    check(s.rereading && /망령이 무섭지 않아\?/.test(read) && /지키지 못한 놈의 등/.test(read), `${profileName}: 들은 말과 물은 말을 다시 읽는다`);
    check(!/그 배가 가라앉던 밤에는/.test(read), `${profileName}: 안 물은 것은 나오지 않는다`);
    await game.shot(`talkbox-reread-${profileName}`, '다시 읽기: 들은 말, 물은 말과 답');
    check(await game.press('돌아가기'), `${profileName}: [돌아가기]`);
    await game.wait(500);
    check(!(await game.state()).rereading, `${profileName}: 이야기 목록으로 돌아온다`);
    await closeBag(game);

    // Someone of the harbour says a word now and then; with the wraith gone, other words.
    const says = async (before, label) => {
      let said = '';
      for (let i = 0; i < 60 && !said; i++) {
        // Beside a fisher saying a word now, or about to (2026-12-27: by the harbour master none came near enough).
        if (i % 6 === 0) await game.send('clear; heal; goto townsfolk fisher mist_harbor');
        await game.wait(300);
        said = (await game.state()).townSays || '';
      }
      if (said) await game.shot(`talkbox-town-${label}-${profileName}`, `안개 항구 사람: ${said}`);
      check(said && (before ? /밤마다 호수가|못 띄우겠군/ : /잠잠해졌어|띄워도 되겠어/).test(said), `${profileName}: 항구 사람의 한마디 (${said || '못 봄'})`);
    };
    {
      await says(true, 'before');
      await game.ask('clue crown_wraith felled');
      await game.send('journey 24');
      await game.wait(6000);
      await says(false, 'after');
    }

    // Others along the whole story (Docs/StoryReview.md 7절 5·6번): what there is to ask each, and the answer's longest line
    // whole. The fifth to seventh chapters just before the last question, then after an ending.
    for (const [journey, people] of [
      ['journey 8 taken', [
        ['queen', '세라핀', '전쟁은 왜 시작됐어?', '루미나는 무릎 꿇지 않는다고', 3], ['hero', '카일', '마지막 날 무슨 일이 있었어?', '문을 열고 나니 벨 것이 없더군', 3],
        ['lu', '루', '무서운 꿈은 어떤 꿈이야?', '울고 있는데 왜 우는지', 3], ['demon_elder', '우르', '이 둥지는 어떤 곳이야?', '칼을 든 적도 없는', 3],
      ]],
      ['journey 53 taken 9=1,25=1', [
        ['queen', '세라핀', '거신은 누가 만들었어?', '빛의 일족이 올라오며 가져온 병기라', 3], ['temple_keeper', '에일라', '그릇의 주인들은 어떻게 됐어?', '그릇을 한 번도 치우지 않았어', 3],
        ['hero', '카일', '그날 아이는 뭐라고 했어?', '그냥 끝났다고 하고 업고 나왔지', 3],
      ]],
      ['journey 60 taken 9=1,25=1,54=2', [
        ['demon_elder', '우르', '왕을 다시 모시니 어때?', '옆자리는 누구나 앉으라 하셨지', 3], ['lu', '루시엔', '왕 노릇은 어때?', '삼촌 코 고는 소리를 떠올려', 1],
      ]],
    ]) {
      const at = journey.split(' ')[1];
      await game.send(`skiptalk; ${journey}`);
      await game.wait(1000);
      for (const [id, name, ask, longest, count] of people) {
        await game.send(`clear; heal; goto person ${id}`);
        await game.wait(1500);
        if (!check(await game.press(new RegExp(`${name}.*말하기`)), `${profileName}: ${at}단계의 ${name}에게 [말하기]`)) continue;
        await game.wait(600);
        for (let i = 0; i < 8 && !(await game.state()).talkAsks && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(500);
        s = await settle(q => q.talkAsks);
        await game.wait(2000);
        const asks = s.talkAsks || '';
        check(asks.includes(ask) && (asks.match(/\?/g) || []).length === count, `${profileName}: ${at}단계 ${name}의 물음 ${count}개 (${asks})`);
        await game.shot(`talkbox-asks-${at}-${id}-${profileName}`, `${at}단계 ${name}의 물음`);
        if (!check(await game.press(ask), `${profileName}: "${ask}"`)) continue;
        let seen = false;
        for (let i = 0; i < 6 && !seen; i++) {
          await game.wait(2600);
          seen = (await game.allText()).includes(longest);
          if (seen) await game.shot(`talkbox-answer-${at}-${id}-${profileName}`, `${at}단계 ${name}의 긴 답`);
          else if (!(await game.press('다음', undefined, { quiet: true }))) break;
        }
        check(seen, `${profileName}: ${at}단계 ${name}의 긴 답이 다 보인다`);
        await game.send('skiptalk');
        await game.wait(500);
      }
    }

    // A stall keeper's word of the day follows the story too: the same day, before the war's truth and after the first ending.
    for (const [tile, name, day, after] of [['MerchantStall', '도라', 13, /둥지에도 장사하러 갔다 왔어/], ['SmithStall', '강철', 9, /둥지의 대장장이와 망치를 바꿨어/]]) {
      for (const [journey, later] of [['journey 5 taken 9=1', false], ['journey 60 taken 9=1,25=1,54=1', true]]) {
        await game.send(`skiptalk; ${journey}; clock ${day} 12; clear; heal; goto near ${tile}`);
        await game.wait(1500);
        if (!check(await game.press(new RegExp(`${name}.*말하기`)), `${profileName}: ${name}에게 [말하기]`)) continue;
        await game.wait(3000);
        const said = await game.allText();
        check((await game.state()).talking && after.test(said) === later, `${profileName}: ${name}의 말이 이야기를 따른다 (${later ? '엔딩 뒤: 둥지 이야기' : '5단계: 아직 하지 않는다'})`);
        await game.shot(`talkbox-merchant-${tile}-${later ? 'after' : 'before'}-${profileName}`, `${name}의 말 (${later ? '엔딩 A 뒤' : '5단계'})`);
        await game.send('skiptalk');
        await game.wait(500);
      }
    }
    await game.context.close();
  }
}

function questTalk(game, profileName) {
  return {
    settle: async test => (await game.until(test, 8000)) || (await game.state()),
    meetWith: async (id, name) => {
      await game.send(`clear; heal; goto person ${id}`);
      await game.wait(1200);
      return check(await game.press(new RegExp(`${name}.*말하기`)), `${profileName}: ${name}에게 [말하기]`);
    },
    // Through what is said to the last line, its buttons up.
    listen: async () => {
      await game.wait(500);
      for (let i = 0; i < 8 && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(450);
      await game.wait(1800);
    },
    // One of the person's quests in the list under their talk, turning its pages when they have more than fit.
    pick: async label => {
      for (let turned = 0; turned < 12; turned++) {
        const listed = (await game.state()).talkErrands || '';
        if (listed.split(' | ').includes(label) || !/다른 곁이야기/.test(listed)) break;
        await game.press(/^다른 곁이야기/, undefined, { quiet: true });
      }
      return game.press(label);
    },
    shot: (name, words) => game.shot(`sidequests-${name}-${profileName}`, words),
  };
}

// The shipped quests of the first chapter: three traces looked at one after the other, what a quest leaves standing in the
// town by day and night, an answer given, and the words that follow from it.
async function firstQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 1장의 실제 이야기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; bosses wake; skiptalk; journey 1 taken; clock 10');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';

    // The lamp's notches: the well, the statue and the signpost of this world's village.
    await meetWith('chief', '바르도');
    await listen();
    check(await pick('곁이야기: 등불 밑의 눈금'), `${profileName}: 촌장의 곁이야기를 누른다`);
    await listen();
    await shot('ch1-asking', '등불 밑의 눈금: 부탁의 마지막 줄');
    await game.press('알겠다');
    let s = await settle(t => at(t, 'night_notches') === 'night_notches:ask*');
    check(at(s, 'night_notches') === 'night_notches:ask*', `${profileName}: 받는다 (${s.quests})`);
    for (const [name, next, words] of [['well', 'statue', '우물'], ['statue', 'post', '동상'], ['post', 'tell', '이정표']]) {
      await game.send('clear; heal; goto questspot on');
      await game.wait(1300);
      await shot(`ch1-${name}`, `${words} 곁의 반짝이는 자리`);
      check(await game.press(/^살펴보기/), `${profileName}: ${words} 곁에서 [살펴보기]`);
      await listen();
      if (name === 'post') await shot('ch1-found', '이정표에서 찾은 것');
      (await game.press('닫기', undefined, { quiet: true })) || (await game.press('알겠다', undefined, { quiet: true }));
      s = await settle(t => at(t, 'night_notches').startsWith(`night_notches:${next}`));
      check(at(s, 'night_notches').startsWith(`night_notches:${next}`), `${profileName}: ${words} 다음은 ${next} (${s.quests})`);
    }
    await meetWith('chief', '바르도');
    await listen();
    await pick('! 등불 밑의 눈금');
    await listen();
    await shot('ch1-tell', '촌장에게 전한 뒤의 말');
    await game.press('알겠다');
    s = await settle(t => at(t, 'night_notches') === 'night_notches:done' && t.questsKept === 1);
    check(at(s, 'night_notches') === 'night_notches:done' && s.questsKept === 1, `${profileName}: 끝나고 등불이 하나 남는다 (${s.quests}, 남은 물건 ${s.questsKept})`);
    await game.send('clear; clock 23; goto questkept');
    await game.wait(1500);
    await shot('ch1-lantern', '이정표 곁에 남은 등불 (밤)');

    // An answer, and what comes of it: the captain's question about the spear, then the village guard's own words.
    await game.send('skiptalk; journey 5 taken; clock 10; quest spare_spear answer');
    await game.wait(500);
    await meetWith('captain', '레온');
    await listen();
    await pick('! 주인 없는 창');
    await listen();
    await shot('ch1-choices', '주인 없는 창: 고르기');
    check(await game.press(/아무도 못 봤어/), `${profileName}: 숨기기로 고른다`);
    s = await settle(t => t.questShown === 'hide');
    check(s.questShown === 'hide', `${profileName}: 그 답에 이어 말한다 (${s.questShown})`);
    await listen();
    await shot('ch1-hidden', '주인 없는 창: 숨긴 뒤의 말');
    await game.press('알겠다');
    s = await settle(t => at(t, 'spare_spear') === 'spare_spear:done');
    check(at(s, 'spare_spear') === 'spare_spear:done', `${profileName}: 끝난다 (${s.quests})`);

    // What the others leave, each choice its own: the pot and the bench by the well, the picture in the royal city.
    await game.send('skiptalk; quest night_notches none; quest road_pot done answer 2; quest burnt_field done answer 1; clock 19');
    s = await settle(t => t.questsKept === 2);
    check(s.questsKept === 2, `${profileName}: 우물 곁의 솥과 의자 (${s.questsKept})`);
    await game.send('clear; goto questkept');
    await game.wait(1500);
    await shot('ch1-pot', '우물 곁의 솥과 의자 (저녁)');
    await game.send('quest road_pot none; quest burnt_field none; quest mina_drawing done answer 1; clock 12');
    s = await settle(t => t.questsKept === 1);
    check(s.questsKept === 1, `${profileName}: 왕도에 붙은 그림 하나 (${s.questsKept})`);
    await game.send('clear; goto questkept');
    await game.wait(1500);
    await shot('ch1-drawing', '왕도 동상 곁에 붙은 미나의 그림');
    await game.context.close();
  }
}

// The second chapter's shipped quests: one from the asking to the end over two people, one that is a way stone touched, and
// what each answer leaves standing at the hut, the harbour and the temple.
async function secondQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 2장의 실제 이야기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 6 taken; clock 10');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';

    // The marks on the bell: the mine's mouth, the guard of the nest, and back to the foreman with one of two answers.
    await meetWith('foreman', '도르');
    await listen();
    check(await pick('곁이야기: 종에 찍힌 자국'), `${profileName}: 도르의 곁이야기를 누른다`);
    await listen();
    await shot('ch2-asking', '종에 찍힌 자국: 부탁의 마지막 줄');
    await game.press('알겠다');
    let s = await settle(t => at(t, 'bell_marks') === 'bell_marks:ask*');
    check(at(s, 'bell_marks') === 'bell_marks:ask*', `${profileName}: 받는다 (${s.quests})`);
    await game.send('clear; heal; goto questspot on');
    await game.wait(1300);
    await shot('ch2-spot', '갱도 입구 곁의 반짝이는 자리');
    check(await game.press(/^살펴보기/), `${profileName}: 갱도 입구에서 [살펴보기]`);
    await listen();
    await shot('ch2-found', '종에서 찾은 것');
    (await game.press('닫기', undefined, { quiet: true })) || (await game.press('알겠다', undefined, { quiet: true }));
    s = await settle(t => at(t, 'bell_marks').startsWith('bell_marks:nest'));
    check(at(s, 'bell_marks').startsWith('bell_marks:nest'), `${profileName}: 다음은 둥지의 가르 (${s.quests})`);
    await meetWith('demon_watch', '가르');
    await listen();
    await pick('! 종에 찍힌 자국');
    await listen();
    await shot('ch2-nest', '가르가 막내를 말한다');
    await game.press('알겠다');
    s = await settle(t => at(t, 'bell_marks').startsWith('bell_marks:tell'));
    check(at(s, 'bell_marks').startsWith('bell_marks:tell'), `${profileName}: 다음은 도르에게 전하기 (${s.quests})`);
    await meetWith('foreman', '도르');
    await listen();
    await pick('! 종에 찍힌 자국');
    await listen();
    await shot('ch2-choices', '종에 찍힌 자국: 고르기');
    check(await game.press(/망치를 내민 노인/), `${profileName}: 노인을 말하기로 고른다`);
    s = await settle(t => t.questShown === 'father');
    check(s.questShown === 'father', `${profileName}: 그 답에 이어 말한다 (${s.questShown})`);
    await listen();
    await shot('ch2-father', '노인을 말한 뒤의 말');
    await game.press('알겠다');
    s = await settle(t => at(t, 'bell_marks') === 'bell_marks:done' && t.questsKept === 1);
    check(at(s, 'bell_marks') === 'bell_marks:done' && s.questsKept === 1, `${profileName}: 끝나고 꽃이 남는다 (${s.quests}, 남은 물건 ${s.questsKept})`);
    await game.send('clear; goto questkept');
    await game.wait(1500);
    await shot('ch2-flowers', '갱도 입구 곁에 남은 꽃');

    // What an answer leaves, one quest at a time: a different thing, or nothing at all.
    await game.send('quest bell_marks none');
    for (const [quest, answer, kept, name, words] of [
      ['two_rings', 1, 1, 'bench', '등대 밑의 의자'], ['two_rings', 2, 1, 'late', '등대 밑의 등불'],
      ['lost_signs', 1, 0, '', ''], ['lost_signs', 2, 1, 'seat', '오두막 앞의 의자'],
      ['night_steps', 2, 0, '', ''], ['night_steps', 1, 1, 'way', '버섯 나무 곁의 등불'],
      ['two_doors', 1, 1, 'human', '인간이 오는 문의 등불'], ['two_doors', 2, 1, 'demon', '마족이 오는 문의 등불']]) {
      await game.send(`skiptalk; clear; quest ${quest} done answer ${answer}; clock 21`);
      s = await settle(t => at(t, quest) === `${quest}:done` && t.questsKept === kept);
      check(at(s, quest) === `${quest}:done` && s.questsKept === kept, `${profileName}: ${quest} 답 ${answer}: 남은 물건 ${s.questsKept}`);
      if (kept) {
        await game.send('clear; goto questkept');
        await game.wait(1500);
        await shot(`ch2-${name}`, `${words} (밤)`);
      }
      await game.send(`quest ${quest} none`);
      await settle(t => t.questsKept === 0);
    }
    await game.context.close();
  }
}

// The third chapter's shipped quests: one from the asking to the end (a cage bolted from the inside),
// and what each answer leaves standing at the temple, the harbour, the capital, the nest and the towns.
async function thirdQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 3장의 실제 이야기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 10 taken; clock 10');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';

    // The cage: the bolt inside it, Eila who housed the captives, and back to Ur with one of two answers.
    await meetWith('demon_elder', '우르');
    await listen();
    check(await pick('곁이야기: 안에서 잠근 우리'), `${profileName}: 우르의 곁이야기를 누른다`);
    await listen();
    await shot('ch3-asking', '안에서 잠근 우리: 부탁의 마지막 줄');
    await game.press('알겠다');
    let s = await settle(t => at(t, 'inside_bolt') === 'inside_bolt:ask*');
    check(at(s, 'inside_bolt') === 'inside_bolt:ask*', `${profileName}: 받는다 (${s.quests})`);
    await game.send('clear; heal; goto questspot on');
    await game.wait(1300);
    await shot('ch3-spot', '둥지의 우리 곁의 반짝이는 자리');
    check(await game.press(/^살펴보기/), `${profileName}: 우리 곁에서 [살펴보기]`);
    await listen();
    await shot('ch3-found', '우리에서 찾은 것');
    (await game.press('닫기', undefined, { quiet: true })) || (await game.press('알겠다', undefined, { quiet: true }));
    s = await settle(t => at(t, 'inside_bolt').startsWith('inside_bolt:temple'));
    check(at(s, 'inside_bolt').startsWith('inside_bolt:temple'), `${profileName}: 다음은 신전의 에일라 (${s.quests})`);
    await meetWith('temple_keeper', '에일라');
    await listen();
    await pick('! 안에서 잠근 우리');
    await listen();
    await shot('ch3-temple', '에일라가 포로 열둘을 말한다');
    await game.press('알겠다');
    s = await settle(t => at(t, 'inside_bolt').startsWith('inside_bolt:tell'));
    check(at(s, 'inside_bolt').startsWith('inside_bolt:tell'), `${profileName}: 다음은 우르에게 전하기 (${s.quests})`);
    await meetWith('demon_elder', '우르');
    await listen();
    await pick('! 안에서 잠근 우리');
    await listen();
    await shot('ch3-choices', '안에서 잠근 우리: 고르기');
    check(await game.press(/포로들이 아이들을 숨겼대/), `${profileName}: 포로들의 일을 말하기로 고른다`);
    s = await settle(t => t.questShown === 'saved');
    check(s.questShown === 'saved', `${profileName}: 그 답에 이어 말한다 (${s.questShown})`);
    await listen();
    await shot('ch3-saved', '포로들의 일을 말한 뒤의 말');
    await game.press('알겠다');
    s = await settle(t => at(t, 'inside_bolt') === 'inside_bolt:done' && t.questsKept === 1);
    check(at(s, 'inside_bolt') === 'inside_bolt:done' && s.questsKept === 1, `${profileName}: 끝나고 토템이 남는다 (${s.quests}, 남은 물건 ${s.questsKept})`);
    await game.send('clear; goto questkept');
    await game.wait(1500);
    await shot('ch3-totem', '우리 곁에 남은 토템');

    // What an answer leaves, one quest at a time: a different thing, or nothing at all.
    await game.send('quest inside_bolt none');
    for (const [quest, answer, kept, name, words] of [
      ['unsent_reply', 1, 0, '', ''], ['unsent_reply', 2, 1, 'letters', '제단 곁의 편지 상자'],
      ['fish_whistle', 2, 0, '', ''], ['fish_whistle', 1, 1, 'barrel', '배 곁의 생선 통'],
      ['no_horns', 2, 0, '', ''], ['no_horns', 1, 1, 'dummy', '병영 곁의 뿔 없는 허수아비'],
      ['pebble_price', 2, 0, '', ''], ['pebble_price', 1, 1, 'bed', '조약돌을 두른 꽃밭'],
      ['late_gloves', 1, 0, '', ''], ['late_gloves', 2, 1, 'tree', '오두막 곁의 버섯 나무']]) {
      await game.send(`skiptalk; clear; quest ${quest} done answer ${answer}`);
      s = await settle(t => at(t, quest) === `${quest}:done` && t.questsKept === kept);
      check(at(s, quest) === `${quest}:done` && s.questsKept === kept, `${profileName}: ${quest} 답 ${answer}: 남은 물건 ${s.questsKept}`);
      if (kept) {
        await game.send('clear; goto questkept');
        await game.wait(1500);
        await shot(`ch3-${name}`, words);
      }
      await game.send(`quest ${quest} none`);
      await settle(t => t.questsKept === 0);
    }
    await game.context.close();
  }
}

// The fourth chapter's shipped quests: one from the asking to the end (three things looked at around the harbour), what
// each answer leaves standing, and one who comes to live at the nest once his fire has been answered.
async function fourthQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 4장의 실제 이야기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 36 taken; clock 20');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';

    // The roll of the ship that was fired on: the boat, the crates and the nets, back to Maren, and on to Ur who reads it.
    await meetWith('harbor_master', '마렌');
    await listen();
    check(await pick('곁이야기: 안개 속의 명부'), `${profileName}: 마렌의 곁이야기를 누른다`);
    await listen();
    await shot('ch4-asking', '안개 속의 명부: 부탁의 마지막 줄');
    await game.press('알겠다');
    let s = await settle(t => at(t, 'drowned_roll') === 'drowned_roll:ask*');
    check(at(s, 'drowned_roll') === 'drowned_roll:ask*', `${profileName}: 받는다 (${s.quests})`);
    for (const [name, next, words] of [['boat', 'crates', '배'], ['crates', 'net', '상자'], ['net', 'tell', '그물 걸이']]) {
      await game.send('clear; heal; goto questspot on');
      await game.wait(1300);
      await shot(`ch4-${name}`, `${words} 곁의 반짝이는 자리`);
      check(await game.press(/^살펴보기/), `${profileName}: ${words} 곁에서 [살펴보기]`);
      await listen();
      await shot(`ch4-${name}-found`, `${words}에서 찾은 것`);
      (await game.press('닫기', undefined, { quiet: true })) || (await game.press('알겠다', undefined, { quiet: true }));
      s = await settle(t => at(t, 'drowned_roll').startsWith(`drowned_roll:${next}`));
      check(at(s, 'drowned_roll').startsWith(`drowned_roll:${next}`), `${profileName}: ${words} 다음 (${s.quests})`);
    }
    await meetWith('harbor_master', '마렌');
    await listen();
    await pick('! 안개 속의 명부');
    await listen();
    await shot('ch4-choices', '안개 속의 명부: 고르기');
    check(await game.press(/내가 우르에게 전할게/), `${profileName}: 우르에게 전하기로 고른다`);
    s = await settle(t => at(t, 'drowned_roll').startsWith('drowned_roll:elder'));
    check(at(s, 'drowned_roll').startsWith('drowned_roll:elder'), `${profileName}: 다음은 둥지의 우르 (${s.quests})`);
    await meetWith('demon_elder', '우르');
    await listen();
    await pick('! 안개 속의 명부');
    await listen();
    await shot('ch4-elder', '우르가 명부를 읽는다');
    await game.press('알겠다');
    s = await settle(t => at(t, 'drowned_roll') === 'drowned_roll:done');
    check(at(s, 'drowned_roll') === 'drowned_roll:done', `${profileName}: 끝난다 (${s.quests})`);

    // The keeper of the ship's lamp: nobody to talk to until his quest is done, and standing at the nest after it.
    await game.send('quest drowned_roll none; quest lamp_son done answer 2');
    s = await settle(t => at(t, 'lamp_son') === 'lamp_son:done' && t.questsKept === 1);
    check(s.questsKept === 1, `${profileName}: 첨탑 곁에 등불이 남는다 (${s.questsKept})`);
    await game.send('clear; goto questkept');
    await game.wait(1500);
    await shot('ch4-lantern', '첨탑 곁의 등불(밤)');
    await meetWith('lamp_son', '등불지기의 아들');
    await listen();
    await shot('ch4-lamp-son', '둥지에 사는 등불지기의 아들');
    (await game.press('닫기', undefined, { quiet: true })) || (await game.press('알겠다', undefined, { quiet: true }));
    await game.send('quest lamp_son none');
    await settle(t => t.questsKept === 0);

    // What an answer leaves, one quest at a time: a different thing, or nothing at all.
    for (const [quest, answer, kept, name, words] of [
      ['drowned_roll', 1, 0, '', ''], ['drowned_roll', 2, 1, 'well', '항구 우물 곁의 등불'],
      ['king_walk', 2, 0, '', ''], ['king_walk', 1, 1, 'quilt', '오두막 장작더미 곁의 짐'],
      ['crown_keeper', 1, 0, '', ''], ['crown_keeper', 2, 1, 'bed', '룬 곁의 꽃밭'],
      ['first_fish', 2, 0, '', ''], ['first_fish', 1, 1, 'fish', '분수 곁의 상자'],
      ['lamp_son', 1, 0, '', ''],
      ['empty_post', 2, 0, '', ''], ['empty_post', 1, 1, 'barrel', '모닥불 곁의 물통'],
      ['general_flag', 1, 0, '', ''], ['general_flag', 2, 1, 'flag', '큰 천막 곁의 깃발'],
      ['hot_porridge', 1, 0, '', ''], ['hot_porridge', 2, 1, 'beans', '새벽 마을 우물 곁의 콩밭'],
      ['foreman_catch', 1, 0, '', ''], ['foreman_catch', 2, 1, 'inn', '철곡 여관 곁의 통']]) {
      await game.send(`skiptalk; clear; quest ${quest} done answer ${answer}`);
      s = await settle(t => at(t, quest) === `${quest}:done` && t.questsKept === kept);
      check(at(s, quest) === `${quest}:done` && s.questsKept === kept, `${profileName}: ${quest} 답 ${answer}: 남은 물건 ${s.questsKept}`);
      if (kept) {
        await game.send('clear; goto questkept');
        await game.wait(1500);
        await shot(`ch4-${name}`, words);
      }
      await game.send(`quest ${quest} none`);
      await settle(t => t.questsKept === 0);
    }
    await game.context.close();
  }
}

// The fifth chapter's shipped quests: the stones put back where they were dug from, from the asking to the end, and what
// each answer leaves standing.
async function fifthQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 5장의 실제 이야기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 33 taken; clock 12');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';

    // The void stones picked out of the heap and held against the wall they were dug from.
    await meetWith('foreman', '도르');
    await listen();
    check(await pick('곁이야기: 되돌려 놓는 돌'), `${profileName}: 도르의 곁이야기를 누른다`);
    await listen();
    await shot('ch5-asking', '되돌려 놓는 돌: 부탁의 마지막 줄');
    await game.press('알겠다');
    let s = await settle(t => at(t, 'stone_back') === 'stone_back:ask*');
    check(at(s, 'stone_back') === 'stone_back:ask*', `${profileName}: 받는다 (${s.quests})`);
    for (const [name, next, words] of [['heap', 'mouth', '광석 더미'], ['mouth', 'tell', '갱도 입구']]) {
      await game.send('clear; heal; goto questspot on');
      await game.wait(1300);
      await shot(`ch5-${name}`, `${words} 곁의 반짝이는 자리`);
      check(await game.press(/^살펴보기/), `${profileName}: ${words} 곁에서 [살펴보기]`);
      await listen();
      await shot(`ch5-${name}-found`, `${words}에서 찾은 것`);
      (await game.press('닫기', undefined, { quiet: true })) || (await game.press('알겠다', undefined, { quiet: true }));
      s = await settle(t => at(t, 'stone_back').startsWith(`stone_back:${next}`));
      check(at(s, 'stone_back').startsWith(`stone_back:${next}`), `${profileName}: ${words} 다음 (${s.quests})`);
    }
    await meetWith('foreman', '도르');
    await listen();
    await pick('! 되돌려 놓는 돌');
    await listen();
    await shot('ch5-choices', '되돌려 놓는 돌: 고르기');
    check(await game.press(/모두 제자리에 돌려놓자/), `${profileName}: 모두 돌려놓기로 고른다`);
    await listen();
    await shot('ch5-end', '돌을 다 넣은 도르');
    await game.press('알겠다');
    s = await settle(t => at(t, 'stone_back') === 'stone_back:done' && t.questsKept === 1);
    check(at(s, 'stone_back') === 'stone_back:done' && s.questsKept === 1, `${profileName}: 끝나고 갱도 입구 곁에 돌무더기가 남는다 (${s.quests}, ${s.questsKept})`);
    await game.send('clear; goto questkept');
    await game.wait(1500);
    await shot('ch5-stones', '갱도 입구 곁의 돌무더기');
    await game.send('quest stone_back none');
    await settle(t => t.questsKept === 0);

    // What an answer leaves, one quest at a time: a different thing, or nothing at all.
    for (const [quest, answer, kept, name, words] of [
      ['tune_half', 2, 0, '', ''],
      ['tune_half', 1, 1, 'rune', '토템 곁의 룬 돌'],
      ['third_step', 1, 0, '', ''],
      ['third_step', 2, 1, 'hedge', '훈련 허수아비 곁의 울타리'],
      ['knock_below', 1, 0, '', ''],
      ['knock_below', 2, 1, 'barrel', '오두막 통 곁의 통'],
      ['stone_back', 2, 0, '', ''],
      ['gate_unseen', 1, 0, '', ''],
      ['gate_unseen', 2, 1, 'brazier', '첨탑 곁의 화로'],
      ['late_echo', 1, 0, '', ''],
      ['late_echo', 2, 1, 'totem', '제단 곁의 토템'],
      ['two_fires', 1, 0, '', ''],
      ['two_fires', 2, 0, '', ''],
      ['empty_hole', 2, 0, '', ''],
      ['empty_hole', 1, 1, 'tree', '쓰러진 기둥 곁의 벚나무'],
      ['corn_night', 2, 0, '', ''],
      ['corn_night', 1, 1, 'tent', '마구간 곁의 천막'],
      ['snore_guard', 1, 0, '', ''],
      ['snore_guard', 2, 0, '', '']]) {
      await game.send(`skiptalk; clear; quest ${quest} done answer ${answer}`);
      s = await settle(t => at(t, quest) === `${quest}:done` && t.questsKept === kept);
      check(at(s, quest) === `${quest}:done` && s.questsKept === kept, `${profileName}: ${quest} 답 ${answer}: 남은 물건 ${s.questsKept}`);
      if (kept) {
        await game.send('clear; goto questkept');
        await game.wait(1500);
        await shot(`ch5-${name}`, words);
      }
      await game.send(`quest ${quest} none`);
      await settle(t => t.questsKept === 0);
    }
    await game.context.close();
  }
}

// The sixth chapter's shipped quests: the old man under the palace heard at night and told of as it is, and what each
// answer leaves standing.
async function sixthQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 6장의 실제 이야기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 46 taken; clock 20');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';

    // The clicks under the palace wall and the little wheel in the fountain.
    await meetWith('captain', '레온');
    await listen();
    check(await pick('곁이야기: 쥐 소리라고 답하라'), `${profileName}: 레온의 곁이야기를 누른다`);
    await listen();
    await shot('ch6-asking', '쥐 소리라고 답하라: 부탁의 마지막 줄');
    await game.press('알겠다');
    let s = await settle(t => at(t, 'spring_keeper') === 'spring_keeper:ask*');
    check(at(s, 'spring_keeper') === 'spring_keeper:ask*', `${profileName}: 받는다 (${s.quests})`);
    for (const [name, next, words] of [['palace', 'wheel', '왕궁'], ['fountain', 'tell', '큰 분수']]) {
      await game.send('clear; heal; clock 20; goto questspot on');
      await game.wait(1300);
      await shot(`ch6-${name}`, `${words} 곁의 반짝이는 자리`);
      check(await game.press(/^살펴보기/), `${profileName}: ${words} 곁에서 [살펴보기]`);
      await listen();
      await shot(`ch6-${name}-found`, `${words}에서 찾은 것`);
      (await game.press('닫기', undefined, { quiet: true })) || (await game.press('알겠다', undefined, { quiet: true }));
      s = await settle(t => at(t, 'spring_keeper').startsWith(`spring_keeper:${next}`));
      check(at(s, 'spring_keeper').startsWith(`spring_keeper:${next}`), `${profileName}: ${words} 다음 (${s.quests})`);
    }
    await meetWith('captain', '레온');
    await listen();
    await pick('! 쥐 소리라고 답하라');
    await listen();
    await shot('ch6-choices', '쥐 소리라고 답하라: 고르기');
    check(await game.press(/있는 그대로 말하자/), `${profileName}: 있는 그대로 말하기로 고른다`);
    s = await settle(t => at(t, 'spring_keeper').startsWith('spring_keeper:truth'));
    await meetWith('queen', '세라핀');
    await listen();
    await pick('! 쥐 소리라고 답하라');
    await listen();
    await shot('ch6-end', '노인에게 분수를 맡긴 여왕');
    await game.press('알겠다');
    s = await settle(t => at(t, 'spring_keeper') === 'spring_keeper:done' && t.questsKept === 1);
    check(at(s, 'spring_keeper') === 'spring_keeper:done' && s.questsKept === 1, `${profileName}: 끝나고 큰 분수 곁에 꽃밭이 남는다 (${s.quests}, ${s.questsKept})`);
    await game.send('clear; clock 12; goto questkept');
    await game.wait(1500);
    await shot('ch6-flowers', '큰 분수 곁의 꽃밭');
    await game.send('quest spring_keeper none');
    await settle(t => t.questsKept === 0);

    // What an answer leaves, one quest at a time: a different thing, or nothing at all.
    for (const [quest, answer, kept, name, words] of [
      ['empty_grave', 2, 0, '', ''],
      ['empty_grave', 1, 1, 'lantern', '왕도 신전 곁의 등불'],
      ['silk_dream', 1, 0, '', ''],
      ['silk_dream', 2, 1, 'bench', '돌무더기 곁의 의자'],
      ['spring_keeper', 2, 0, '', ''],
      ['rat_return', 2, 0, '', ''],
      ['rat_return', 1, 1, 'crates', '철곡 통 곁의 물건 상자'],
      ['star_names', 1, 0, '', ''],
      ['star_names', 2, 1, 'fire', '새벽 마을 신전 곁의 불가'],
      ['come_home', 2, 0, '', ''],
      ['come_home', 1, 1, 'barrel', '둥지 화로 곁의 국통'],
      ['third_days', 2, 0, '', ''],
      ['third_days', 1, 1, 'seats', '둥지 깃발 곁의 빈자리'],
      ['fear_line', 2, 0, '', ''],
      ['fear_line', 1, 1, 'reports', '옥좌 곁의 보고서 상자'],
      ['queen_supper', 1, 0, '', ''],
      ['queen_supper', 2, 1, 'chair', '오두막 버섯나무 곁의 짧은 의자'],
      ['sleep_smoke', 1, 0, '', ''],
      ['sleep_smoke', 2, 1, 'censer', '큰 천막 곁의 등']]) {
      await game.send(`skiptalk; clear; quest ${quest} done answer ${answer}`);
      s = await settle(t => at(t, quest) === `${quest}:done` && t.questsKept === kept);
      check(at(s, quest) === `${quest}:done` && s.questsKept === kept, `${profileName}: ${quest} 답 ${answer}: 남은 물건 ${s.questsKept}`);
      if (kept) {
        await game.send('clear; goto questkept');
        await game.wait(1500);
        await shot(`ch6-${name}`, words);
      }
      await game.send(`quest ${quest} none`);
      await settle(t => t.questsKept === 0);
    }
    await game.context.close();
  }
}

// The seventh chapter's shipped quests: how each side greets the other, from the totem to the queen; then after the ending
// that puts the nest under guard, the map's one box and what the queen says of it all.
async function seventhQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 7장의 실제 이야기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 52 taken; clock 12');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';

    await meetWith('queen', '세라핀');
    await listen();
    check(await pick('곁이야기: 고개를 숙이면'), `${profileName}: 여왕의 곁이야기를 누른다`);
    await listen();
    await shot('ch7-asking', '고개를 숙이면: 부탁의 마지막 줄');
    await game.press('알겠다');
    let s = await settle(t => at(t, 'bow_down') === 'bow_down:ask*');
    check(at(s, 'bow_down') === 'bow_down:ask*', `${profileName}: 받는다 (${s.quests})`);
    await game.send('clear; heal; clock 12; goto questspot on');
    await game.wait(1300);
    await shot('ch7-totem', '둥지 토템 곁의 반짝이는 자리');
    check(await game.press(/^살펴보기/), `${profileName}: 토템 곁에서 [살펴보기]`);
    await listen();
    await shot('ch7-totem-found', '토템에서 찾은 것');
    (await game.press('닫기', undefined, { quiet: true })) || (await game.press('알겠다', undefined, { quiet: true }));
    s = await settle(t => at(t, 'bow_down').startsWith('bow_down:gar'));
    check(at(s, 'bow_down').startsWith('bow_down:gar'), `${profileName}: 토템 다음은 가르 (${s.quests})`);
    await meetWith('demon_watch', '가르');
    await listen();
    await pick('! 고개를 숙이면');
    await listen();
    await shot('ch7-gar', '턱을 드는 인사를 말하는 가르');
    await game.press('알겠다');
    s = await settle(t => at(t, 'bow_down').startsWith('bow_down:tell'));
    check(at(s, 'bow_down').startsWith('bow_down:tell'), `${profileName}: 가르 다음은 여왕 (${s.quests})`);
    await meetWith('queen', '세라핀');
    await listen();
    await pick('! 고개를 숙이면');
    await listen();
    await shot('ch7-choices', '고개를 숙이면: 고르기');
    check(await game.press(/숙이는 뜻을 알려 주자/), `${profileName}: 뜻을 알려 주기로 고른다`);
    s = await settle(t => at(t, 'bow_down').startsWith('bow_down:nod'));
    // The same person goes on by themselves.
    await listen();
    await shot('ch7-end', '이마를 부딪힌 여왕');
    await game.press('알겠다');
    s = await settle(t => at(t, 'bow_down') === 'bow_down:done' && t.questsKept === 1);
    check(at(s, 'bow_down') === 'bow_down:done' && s.questsKept === 1, `${profileName}: 끝나고 토템 곁에 꽃밭이 남는다 (${s.quests}, ${s.questsKept})`);
    await game.send('clear; clock 12; goto questkept');
    await game.wait(1500);
    await shot('ch7-flowers', '둥지 토템 곁의 꽃밭');

    // After the fourth ending: the queen's own words then, and the box on the captain's map.
    await game.send('skiptalk; journey 65 9=1,54=4; clock 12');
    await game.wait(800);
    await meetWith('queen', '세라핀');
    await listen();
    await shot('ch7-after', '네 번째 엔딩 뒤 여왕의 평소 말');
    await game.send('skiptalk; quest map_home tell');
    await settle(t => at(t, 'map_home').startsWith('map_home:tell'));
    await meetWith('captain', '레온');
    await listen();
    await pick('! 지도에 없는 이름');
    await listen();
    check(await game.press(/집이라고 적자/), `${profileName}: 지도에 집이라고 적기로 고른다`);
    await settle(t => at(t, 'map_home').startsWith('map_home:home'));
    // The same person goes on by themselves.
    await listen();
    await shot('ch7-map', '네 번째 엔딩의 지도: 지웠다');
    await game.press('알겠다');
    s = await settle(t => at(t, 'map_home') === 'map_home:done');
    check(at(s, 'map_home') === 'map_home:done', `${profileName}: 지도에 없는 이름이 끝난다 (${s.quests})`);
    await game.send('quest map_home none; quest bow_down none');
    await settle(t => t.questsKept === 0);

    // What an answer leaves, one quest at a time: a different thing, or nothing at all.
    for (const [quest, answer, kept, name, words] of [
      ['bow_down', 1, 0, '', ''],
      ['missing_bowl', 1, 0, '', ''],
      ['missing_bowl', 2, 1, 'bowl', '신전 제단 곁의 등불'],
      ['first_step', 2, 0, '', ''],
      ['first_step', 1, 1, 'steps', '부러진 기둥 곁의 등불']]) {
      await game.send(`skiptalk; clear; quest ${quest} done answer ${answer}`);
      s = await settle(t => at(t, quest) === `${quest}:done` && t.questsKept === kept);
      check(at(s, quest) === `${quest}:done` && s.questsKept === kept, `${profileName}: ${quest} 답 ${answer}: 남은 물건 ${s.questsKept}`);
      if (kept) {
        await game.send('clear; goto questkept');
        await game.wait(1500);
        await shot(`ch7-${name}`, words);
      }
      await game.send(`quest ${quest} none`);
      await settle(t => t.questsKept === 0);
    }
    await game.context.close();
  }
}

// The quests of what is left, once the story is over: the letters cut from the pillars and never thrown away; then the last
// line of Mina's book and the last order of the queen, whose words follow the ending chosen.
async function eighthQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 남은 것들의 실제 이야기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 65 9=1,54=1; clock 12');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';

    await meetWith('temple_keeper', '에일라');
    await listen();
    // Everything she asked for on the way was put off: more than fit under her talk, so the list has pages.
    const first = (await game.state()).talkErrands || '';
    await shot('ch8-pages', '에일라의 곁이야기가 여럿일 때: 첫 쪽');
    await game.press(/^다른 곁이야기/);
    const second = (await game.state()).talkErrands || '';
    await shot('ch8-pages-2', '에일라의 곁이야기가 여럿일 때: 다음 쪽');
    check(/다른 곁이야기 \(1\//.test(first) && /다른 곁이야기 \(2\//.test(second), `${profileName}: 많은 곁이야기를 넘겨 본다 (${first} → ${second})`);
    check(await pick('곁이야기: 버리라는 말은 없었다'), `${profileName}: 에일라의 곁이야기를 누른다`);
    await listen();
    await shot('ch8-asking', '버리라는 말은 없었다: 부탁의 마지막 줄');
    await game.press('알겠다');
    let s = await settle(t => at(t, 'cut_letters') === 'cut_letters:ask*');
    check(at(s, 'cut_letters') === 'cut_letters:ask*', `${profileName}: 받는다 (${s.quests})`);
    await game.send('clear; heal; clock 12; goto questspot on');
    await game.wait(1300);
    await shot('ch8-pillar', '부러진 기둥 곁의 반짝이는 자리');
    check(await game.press(/^살펴보기/), `${profileName}: 부러진 기둥 곁에서 [살펴보기]`);
    await listen();
    await shot('ch8-pillar-found', '기둥 속에서 찾은 것');
    (await game.press('닫기', undefined, { quiet: true })) || (await game.press('알겠다', undefined, { quiet: true }));
    s = await settle(t => at(t, 'cut_letters').startsWith('cut_letters:tell'));
    check(at(s, 'cut_letters').startsWith('cut_letters:tell'), `${profileName}: 기둥 다음은 에일라 (${s.quests})`);
    await meetWith('temple_keeper', '에일라');
    await listen();
    await pick('! 버리라는 말은 없었다');
    await listen();
    await shot('ch8-choices', '버리라는 말은 없었다: 고르기');
    check(await game.press(/도로 넣어 두자/), `${profileName}: 도로 넣어 두기로 고른다`);
    s = await settle(t => at(t, 'cut_letters').startsWith('cut_letters:keep'));
    // The same person goes on by themselves.
    await listen();
    await shot('ch8-end', '천에 한 줄을 보탠 에일라');
    await game.press('알겠다');
    s = await settle(t => at(t, 'cut_letters') === 'cut_letters:done' && t.questsKept === 1);
    check(at(s, 'cut_letters') === 'cut_letters:done' && s.questsKept === 1, `${profileName}: 끝나고 기둥 곁에 꽃밭이 남는다 (${s.quests}, ${s.questsKept})`);
    await game.send('clear; clock 12; goto questkept');
    await game.wait(1500);
    await shot('ch8-flowers', '부러진 기둥 곁의 꽃밭');
    await game.send('quest cut_letters none');
    await settle(t => t.questsKept === 0);

    // The same quest after two endings: whoever asks speaks of the ending that was chosen.
    for (const [quest, name, person, called, ending, reply, answer, words] of [
      ['last_line', '마지막 줄', 'mina', '미나', 1, /끝이라고 쓰자/, 'fin', '첫 번째 엔딩의 마지막 줄: 루에게 읽어 주었다'],
      ['last_line', '마지막 줄', 'mina', '미나', 3, /끝이라고 쓰자/, 'fin', '세 번째 엔딩의 마지막 줄: 문 앞에서 읽었다'],
      ['last_hunt', '마지막 토벌령', 'queen', '세라핀', 4, /찢어 버리자/, 'tear', '네 번째 엔딩의 토벌령: 조각을 쓸던 병사']]) {
      await game.send(`skiptalk; clear; journey 65 9=1,54=${ending}; clock 12; quest ${quest} tell`);
      await settle(t => at(t, quest).startsWith(`${quest}:tell`));
      await meetWith(person, called);
      await listen();
      await pick(`! ${name}`);
      await listen();
      await shot(`ch8-${quest}-${ending}-choices`, `${name}: 고르기 (엔딩 ${ending})`);
      check(await game.press(reply), `${profileName}: ${name}, 엔딩 ${ending}: 고른다`);
      await settle(t => at(t, quest).startsWith(`${quest}:${answer}`));
      // The same person goes on by themselves.
      await listen();
      await shot(`ch8-${quest}-${ending}`, words);
      await game.press('알겠다');
      s = await settle(t => at(t, quest) === `${quest}:done`);
      check(at(s, quest) === `${quest}:done`, `${profileName}: ${name}, 엔딩 ${ending}: 끝난다 (${s.quests})`);
      await meetWith(person, called);
      await listen();
      await shot(`ch8-${quest}-${ending}-after`, `${name}을 마친 뒤의 평소 말 (엔딩 ${ending})`);
      await game.send(`skiptalk; quest ${quest} none`);
      await settle(t => !at(t, quest) && t.questsKept === 0);
    }

    // What an answer leaves, one quest at a time: a different thing, or nothing at all.
    for (const [quest, answer, kept, name, words] of [
      ['cut_letters', 1, 0, '', ''],
      ['grandpa_light', 1, 1, 'well', '밤 항구 우물 곁의 등불'],
      ['grandpa_light', 2, 0, '', ''],
      ['clear_tea', 1, 1, 'tea', '둥지 큰 천막 곁의 의자'],
      ['last_line', 1, 0, '', ''],
      ['last_line', 2, 1, 'book', '새벽 마을 분수 곁의 상자']]) {
      await game.send(`skiptalk; clear; quest ${quest} done answer ${answer}`);
      s = await settle(t => at(t, quest) === `${quest}:done` && t.questsKept === kept);
      check(at(s, quest) === `${quest}:done` && s.questsKept === kept, `${profileName}: ${quest} 답 ${answer}: 남은 물건 ${s.questsKept}`);
      if (kept) {
        await game.send(`clear; clock ${name === 'well' ? 23 : 12}; goto questkept`);
        await game.wait(1500);
        await shot(`ch8-${name}`, words);
      }
      await game.send(`quest ${quest} none`);
      await settle(t => t.questsKept === 0);
    }
    await game.context.close();
  }
}

// The ending in which Kyle sleeps before the door: each of the quests with a word of his still to come goes on with whoever
// speaks for him, from a save already caught in it. Then an ending in which he is there, whose words are still his own.
async function kylelessQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 카일이 없는 엔딩 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 65 9=1,54=3; clock 12');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';

    // What Kyle was last to say (a thing to bring him, for the coat), who speaks for him, and what comes after.
    for (const [quest, stage, name, person, called, after, home] of [
      ['lost_signs', 'hut', '사라지는 이정표', 'lu', '루', 'tell', 1],
      ['night_steps', 'tell', '밤마다 도는 발소리', 'lu', '루', 'done', 2],
      ['short_coat', 'ask taken', '한 뼘 짧은 외투', 'lu', '루', 'done', 1],
      ['sword_by_mouth', 'tell', '말로만 가르치는 칼', 'captain', '레온', 'done', 2],
      ['three_cures', 'tell', '세 사람의 처방', 'lu', '루', 'done', 1],
      ['hot_porridge', 'hut', '콩 세 알', 'mina', '미나', 'done', 2],
      ['knock_below', 'signal', '쿵쿵이 아니라 똑똑', 'lu', '루', 'done', 1],
      ['snore_guard', 'hero', '코 고는 소리를 지키는 법', 'lu', '루', 'done', 2],
      ['empty_grave', 'tell', '빈 무덤에 넣을 것', 'captain', '레온', 'done', 1],
      ['queen_supper', 'seat', '이상 있는 저녁', 'queen', '세라핀', 'done', 2]]) {
      await game.send(`skiptalk; clear; journey 65 9=${home},54=3; clock 12; quest ${quest} ${stage}`);
      let s = await settle(t => at(t, quest));
      await game.wait(600);
      const goals = await game.allText();
      check(new RegExp(`${called}에게 말`).test(goals), `${profileName}: ${name}: 목표 목록이 ${called}에게 보낸다 (${at(s, quest)})`);
      await meetWith(person, called);
      await listen();
      check(await pick(`! ${name}`), `${profileName}: ${name}: ${called}의 말 끝에 나온다`);
      await listen();
      await shot(`kyleless-${quest}`, `${name}: 카일 대신 말하는 ${called}`);
      await game.press('알겠다');
      s = await settle(t => at(t, quest).startsWith(`${quest}:${after}`));
      check(at(s, quest).startsWith(`${quest}:${after}`), `${profileName}: ${name}: ${after === 'done' ? '끝난다' : '다음으로 간다'} (${s.quests})`);
      await game.send(`skiptalk; quest ${quest} none`);
      await settle(t => !at(t, quest));
    }

    // Where he is there, his words are his.
    await game.send('skiptalk; clear; journey 65 9=1,54=1; clock 12; quest night_steps tell');
    await settle(t => at(t, 'night_steps'));
    await meetWith('hero', '카일');
    await listen();
    check(await pick('! 밤마다 도는 발소리'), `${profileName}: 첫 번째 엔딩에서는 카일이 듣는다`);
    await listen();
    await shot('kyleless-not', '첫 번째 엔딩: 카일에게 그대로 고르는 말');
    check(await game.press(/루의 발자국이야/), `${profileName}: 카일에게 답한다`);
    await game.context.close();
  }
}

// Where an ending sends Lu (the nest, the city, the village): a quest of hers begun before it leads to where she lives now, in
// the goal list with the way outright and as hearsay, and on the map, and she is there to hear it. Where she stays, as before.
async function movedLuQuests(browser) {
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 곁이야기: 엔딩 뒤 옮겨 간 루 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 50 9=2; clock 12');
    await game.wait(800);
    const { settle, meetWith, listen, pick, shot } = questTalk(game, profileName);
    const at = (s, id) => (s.quests || '').split(',').find(q => q.startsWith(id + ':')) || '';
    for (const [name, journey, place, called] of [
      ['before', '50 9=2', '용사의 오두막', '루'],
      ['a', '65 9=2,54=1', '용사의 오두막', '루'],
      ['b', '65 9=2,54=2', '마족 둥지', '루시엔'],
      ['c-village', '65 9=2,54=3', '새벽 마을', '루'],
      ['c-city', '65 9=1,54=3', '왕도 루미나', '루'],
      ['d', '65 9=2,54=4', '왕도 루미나', '루']]) {
      await game.send(`skiptalk; clear; journey ${journey}; clock 12; goto place dawn_village; quest snore_guard tell`);
      await settle(t => at(t, 'snore_guard'));
      await game.wait(900);
      const goals = await game.allText();
      const line = goals.split(' | ').find(l => l.includes('곁이야기: 코 고는 소리를 지키는 법')) || '';
      check(line.includes(`${called}에게 말 걸기 · ${place}`), `${profileName}: ${name}: 목표 목록이 ${place}의 ${called}에게 보낸다 (${line})`);
      if (place !== '용사의 오두막') check(!/오두막의 루|오두막 루|오두막에서 루/.test(goals), `${profileName}: ${name}: 옛집의 루를 말하지 않는다`);
      await shot(`lu-${name}-goal`, `${name}: 목표 목록이 ${place}로 보낸다`);
      // The map opens about the player, and only what is in view has a mark: looked at where she lives, and at the hut she left.
      const marked = async (go, picture) => {
        await game.send(`clear; heal; ${go}`);
        await game.wait(1200);
        await game.press('지도');
        await game.wait(700);
        const names = (await game.find(/\(코 고는 소리를 지키는 법\)/, '지도 표시')).map(b => b.label);
        if (picture) await shot(picture, `${name}: 큰 지도의 표시`);
        await game.press('지도 닫기', undefined, { quiet: true });
        await game.wait(300);
        return names;
      };
      let marks = await marked('goto person lu', name === 'b' || name === 'd' ? `lu-${name}-map` : '');
      check(marks.length === 1 && marks[0].endsWith(`: ${place}`), `${profileName}: ${name}: 큰 지도의 표시가 ${place}에 있다 (${marks})`);
      if (place !== '용사의 오두막') {
        marks = await marked('goto place hero_hut', '');
        check(marks.length === 0, `${profileName}: ${name}: 옛집에는 표시가 없다 (${marks})`);
      }
      await meetWith('lu', called);
      await listen();
      check(await pick('! 코 고는 소리를 지키는 법'), `${profileName}: ${name}: 그 자리의 ${called}에게 전한다`);
      await listen();
      if (name === 'b' || name === 'c-village') await shot(`lu-${name}-talk`, `${name}: 옮겨 간 곳에서 듣는 말`);
      await game.send('skiptalk; quest snore_guard none');
      await settle(t => !at(t, 'snore_guard'));
    }
    await game.context.close();
  }
}

// The side quests (quests.csv, Docs/Story.md 곁이야기): taken in the talk, followed in the goal list, the journal and on the
// map, a spot looked at, an answer given, a thing brought, and read again once done. On the tests' own sheet
// (Client/Playtest.Quests.cs), read in the place of the shipped one on the title.
async function sidequests(browser) {
  const each = [firstQuests, secondQuests, thirdQuests, fourthQuests, fifthQuests, sixthQuests, seventhQuests, eighthQuests, kylelessQuests, movedLuQuests];
  for (const [i, quests] of each.entries()) if (!chapters || chapters.includes(i + 1)) await quests(browser);
  if (chapters && !chapters.includes(0)) return;
  for (const profileName of profile ? [profile] : ['pc', 'phone', 'phone-wide', 'pc-small']) {
    note(`\n## 곁이야기: 받기, 살펴보기, 고르기, 가져가기, 다시 읽기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    check((await game.send('quests test')).some(line => line.startsWith('ok quests')), `${profileName}: 시험용 곁이야기로 바꾼다`);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk; journey 23 taken');
    await game.wait(1000);
    const { settle, meetWith, listen, shot } = questTalk(game, profileName);

    // On offer: a "!" over the head, and the quests in a list under the talk.
    await game.send('clear; heal; goto person harbor_master');
    await game.wait(1500);
    await shot('marked', '곁이야기가 있는 마렌 머리 위의 "!"');
    await meetWith('harbor_master', '마렌');
    await listen();
    let s = await settle(t => t.talkErrands);
    check(/곁이야기: 젖은 종이/.test(s.talkErrands) && /곁이야기: 부두를 넘보는 무리/.test(s.talkErrands), `${profileName}: 말 끝에 곁이야기 둘 (${s.talkErrands})`);
    await shot('offers', '말 끝의 곁이야기 목록');
    check(await game.press('곁이야기: 젖은 종이'), `${profileName}: 곁이야기를 누른다`);
    s = await settle(t => t.questShown === 'ask');
    check(s.questShown === 'ask' && !s.quests, `${profileName}: 부탁하는 말이 나오고 아직 받지 않았다 ("${s.quests}")`);
    await listen();
    await shot('asking', '부탁하는 말의 마지막 줄');
    check(await game.press('알겠다'), `${profileName}: [알겠다]로 받는다`);
    s = await settle(t => t.quests);
    check(s.quests === 'test_paper:ask*', `${profileName}: 하나만 받는다 (${s.quests})`);
    await game.wait(900);
    const goals = await game.allText();
    check(/곁이야기: 젖은 종이/.test(goals), `${profileName}: 목표 목록에 나온다`);
    await shot('taken', '받은 뒤: 배너와 목표 목록');

    // The journal's card and who else has one, then where it is on the map.
    await bagTab(game, '일지');
    await game.wait(500);
    let text = await game.allText();
    check(/젖은 종이/.test(text) && /항구 바닥에 붙은 종이를 살펴본다/.test(text) && /어부 이다/.test(text), `${profileName}: [일지]에 쪽지와 곁이야기가 있는 사람`);
    await shot('journal', '[일지] 할 일: 곁이야기 쪽지');
    await closeBag(game);
    await game.press('지도');
    await game.wait(700);
    // The mark's own name: the goal list has the quest's too.
    check((await game.find(/\(젖은 종이\): 물안개 항구/, '지도 표시')).length > 0, `${profileName}: 큰 지도에 이름이 나온다`);
    await shot('map', '큰 지도의 곁이야기 자리');
    await game.press('지도 닫기', undefined, { quiet: true });
    await game.wait(300);

    // The spot: it glints, is looked at beside it, and what it says goes on to the next stage.
    await game.send('clear; heal; goto questspot');
    await game.wait(1600);
    await shot('spot', '몇 걸음 앞에서 반짝이는 자리');
    check((await game.find('살펴보기')).length === 0, `${profileName}: 떨어져서는 [살펴보기]가 없다`);
    await game.send('clear; goto questspot on');
    await game.wait(1200);
    check(await game.press(/^살펴보기/), `${profileName}: 곁에서 [살펴보기]`);
    s = await settle(t => t.questShown === 'look');
    check(s.questShown === 'look', `${profileName}: 찾은 것을 읽는다`);
    await game.wait(1500);
    await shot('look', '살펴본 것');
    await listen();
    await game.press('닫기', undefined, { quiet: true }) || await game.press('알겠다', undefined, { quiet: true });
    s = await settle(t => /test_paper:tell/.test(t.quests));
    check(s.quests === 'test_paper:tell', `${profileName}: 다음 단계로 간다 (${s.quests})`);

    // Back to tell: the question with an answer shut, and the answer's own words after it at once.
    await meetWith('harbor_master', '마렌');
    await listen();
    s = await settle(t => /! 젖은 종이/.test(t.talkErrands));
    check(/^! 젖은 종이/.test(s.talkErrands), `${profileName}: 전할 것이 맨 앞에 (${s.talkErrands})`);
    await shot('report', '전할 말이 있는 곁이야기');
    await game.press('! 젖은 종이');
    await listen();
    // The answers are buttons, which allText leaves out.
    const answers = (await game.find(/가족에게 전하자|덮어 두자|루에게 물어보자/)).map(b => b.label);
    check(answers.length === 3, `${profileName}: 고를 말 셋 (${answers.join(' | ')})`);
    await shot('choices', '곁이야기의 고르기');
    // One shut is drawn faint, and says why when pressed.
    await game.press(/루에게 물어보자/);
    await game.wait(1800);
    text = await game.allText();
    s = await game.state();
    check(/아직 멀리 있다/.test(text) && s.quests === 'test_paper:tell', `${profileName}: 잠긴 답은 까닭만 말한다 (${s.quests})`);
    await shot('shut', '잠긴 답을 누른 뒤의 까닭');
    check(await game.press(/가족에게 전하자/), `${profileName}: 답을 고른다`);
    s = await settle(t => t.questShown === 'given');
    check(s.questShown === 'given', `${profileName}: 그 답에 이어 말한다 (${s.questShown}, ${s.quests})`);
    await listen();
    await game.press('알겠다');
    s = await settle(t => /test_paper:done/.test(t.quests));
    check(/test_paper:done/.test(s.quests), `${profileName}: 끝난다 (${s.quests})`);
    await game.wait(600);
    await shot('done', '끝났을 때의 배너와 보상');

    // A thing brought to who asked for it.
    await meetWith('fisher_ida', '이다');
    await listen();
    await game.press('곁이야기: 말랑한 미끼');
    await listen();
    await game.press('알겠다');
    s = await settle(t => /test_bait:bring\*/.test(t.quests));
    check(/test_bait:bring\*/.test(s.quests), `${profileName}: 이다의 곁이야기를 받는다 (${s.quests})`);
    await game.send('give slime_gel 3');
    await game.wait(500);
    await meetWith('fisher_ida', '이다');
    await listen();
    check(await game.press('! 말랑한 미끼'), `${profileName}: 다 모으면 건넬 수 있다`);
    await listen();
    await shot('brought', '가져다준 뒤의 고마운 말');
    await game.press('알겠다');
    s = await settle(t => /test_bait:done/.test(t.quests));
    check(/test_bait:done/.test(s.quests), `${profileName}: 가져다주면 끝난다 (${s.quests})`);

    // One half way in its card, then the chapter's in the journal's story page, read again.
    await game.send('skiptalk; quest test_pack hunt taken 1');
    await game.wait(500);
    await bagTab(game, '일지');
    await game.wait(400);
    check(/정예 무리 쓰러뜨리기 1\/2/.test(await game.allText()), `${profileName}: 센 만큼 쪽지에 나온다`);
    await shot('counting', '[일지] 세는 곁이야기');
    await game.press('이야기');
    await game.wait(500);
    text = await game.allText();
    check(/곁이야기 2\/3/.test(text), `${profileName}: 장마다 끝낸 수`);
    check(await game.press('다시 읽기: 젖은 종이'), `${profileName}: 끝낸 곁이야기를 누른다`);
    await game.wait(600);
    text = await game.allText();
    check(/눈이 나보다 밝겠지/.test(text) && /가족에게 전하자/.test(text) && /내일 배편에/.test(text) && !/서랍에 넣어/.test(text) && /한 일: 항구 바닥에/.test(text), `${profileName}: 들은 말과 고른 답만 다시 읽는다`);
    await shot('reread', '곁이야기 다시 읽기');
    await game.press('돌아가기');
    await game.wait(500);
    await shot('chapter', '[일지] 이야기: 장의 곁이야기');
    await closeBag(game);
    await game.context.close();
  }
}

// The clues of every other boss (Docs/StoryReview.md 7절 3번): with its step taken the quest list names who to ask and not
// the way, and nothing over the sleeping boss or its things says it either (the pictures are for a look at that).
async function cluesall(browser) {
  note('\n## 보스를 불러내는 단서: 나머지 보스 (pc)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk');
  await game.wait(800);
  // [boss, its step, the two to ask, whether it is seen asleep (null: it fights at once), what must not be told yet]
  const all = [
    ['cave_warden', 2, ['촌장', '레온'], true, /밟/], ['crystal_queen', 6, ['가르', '우르'], true, /울리|깨면/],
    ['antlion', 16, ['브렌', '도르'], true, /받침에|올려/], ['mad_general', 20, ['우르', '레온'], true, /이기|부수/],
    ['tide_serpent', 34, ['이다', '마렌'], true, /켜면|켜라/], ['lava_titan', 29, ['우르', '도르'], true, /캐/],
    ['vein_eater', 35, ['브렌', '도르'], true, /부수/], ['shrine_samurai', 36, ['레온', '에일라'], true, /켜면|종을 치/],
    ['void_lord', 32, ['우르', '에일라'], true, /켜면/], ['black_knight', 37, ['레온', '카일'], true, /이기/],
    ['silk_mother', 39, ['에일라', '가르'], true, /찢|부수/], ['plague_marshal', 41, ['가르', '카일'], null, /가장 먼/],
    ['royal_colossus', 42, ['레온', '세라핀'], true, /끊/], ['gate_twins', 44, ['가르', '우르'], null, /가장 먼/],
    ['hero_kyle', 45, ['루', '미나'], true, /새벽 4시|부수/], ['old_demon_king', 47, ['루', '우르'], true, /만지/],
    ['void_devourer', 53, ['루', '에일라'], true, /켜면/], ['red_dragon', 59, ['에일라', '레온'], null, /가장 먼/],
    ['black_hydra', 61, ['이다', '마렌'], null, /가장 먼/], ['fallen_apostle', 63, ['마렌', '에일라'], true, /하나씩 켜/],
  ];
  for (const [id, step, people, seen, secret] of all) {
    await game.send(`heal; clear; skiptalk; journey ${step} taken`);
    await game.wait(900);
    let c = await game.ask(`clue ${id}`);
    check(c.given && !c.open && c.stage === 1, `${id}: ${step}단계를 받으면 단서 찾기가 시작된다 (단계 ${c.stage})`);
    check(/물어보자/.test(c.goals) && people.every(name => c.goals.includes(name)) && !secret.test(c.goals), `${id}: 할 일에 물어볼 사람, 방법은 없다 (${c.goals.slice(0, 260)})`);
    if (['cave_warden', 'gate_twins', 'fallen_apostle'].includes(id)) await game.shot(`cluesall-goal-${id}`, `${id}: 할 일`);
    if (!seen) continue;
    // Kyle's field is empty by day; his dummies stand there from four to seven.
    await game.send(`heal; clear; ${id === 'hero_kyle' ? 'clock 12; ' : ''}goto arena ${id}`);
    await game.wait(1300);
    c = await game.ask(`clue ${id}`);
    const s = await game.state();
    check(s.floodNumbers === 0 && !c.open, `${id}: 잠든 보스의 기물에 숫자 없음 (${s.floodNumbers})`);
    await game.shot(`cluesall-arena-${id}`, `${id}: 잠든 보스 위에 글이 없다`);
  }

  await game.context.close();
}

// Two of them asked through to the plain word: one of two steps, and one that fights at once.
async function cluesasked(browser) {
  note('\n## 보스를 불러내는 단서: 끝까지 묻기 (pc)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('still; guidance rumor; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots; bosses wake; skiptalk');
  await game.wait(800);

  const hear = async (person, label, words, picture) => {
    await game.send(`clear; heal; goto person ${person}`);
    await game.wait(1000);
    await game.press(new RegExp(`${label}.*말하기`));
    let heard = '';
    for (let page = 0; page < 14; page++) {
      await game.wait(300);
      heard += ` ${await game.allText()}`;
      if (!(await game.press('다음', undefined, { quiet: true }))) break;
    }
    if (picture) await game.shot(`cluesall-talk-${picture}`, `${label}의 말`);
    if (!(await game.press('알겠다', undefined, { quiet: true }))) await game.press('닫기', undefined, { quiet: true });
    await game.wait(500);
    check(words.test(heard), `${label}의 말 (${(heard.match(words) || ['없음'])[0]})`);
  };
  const thinks = async (id, minutes, stage, name, picture) => {
    let c = await game.ask(`clue ${id} minutes ${minutes}`);
    check(c.stage === stage - 1, `${id}: ${minutes}분은 아직 ${stage - 1}단계 (${c.stage})`);
    for (let i = 0; i < 20 && !c.think; i++) {
      await game.wait(250);
      c = await game.ask(`clue ${id}`);
    }
    check(c.stage === stage && c.think.includes(name), `${id}: 시간이 차면 혼잣말 (단계 ${c.stage}, "${c.think}")`);
    await game.shot(`cluesall-think-${picture}`, `${id}: 혼잣말 "${c.think}"`);
    await game.wait(6000);
  };

  // Two steps: the second's things are named only once the first is done.
  await game.send('heal; clear; skiptalk; journey 6 taken; clue crystal_queen forget');
  await game.wait(900);
  await hear('demon_watch', '가르', /무언가가 떨었다/, 'queen');
  await hear('demon_elder', '우르', /알이 무사한 동안/);
  await game.send('heal; clear; goto arena crystal_queen');
  await game.wait(1200);
  await thinks('crystal_queen', 9.98, 2, '가르', 'queen-2');
  await hear('demon_watch', '가르', /모두 함께 울면/);
  await game.send('heal; clear; goto arena crystal_queen');
  await game.wait(1200);
  await thinks('crystal_queen', 29.98, 3, '우르', 'queen-3');
  await hear('demon_elder', '우르', /알 셋이 드러난다/, 'queen-3');

  // One that fights at once: the time runs from the asking, wherever the player is.
  await game.send('heal; clear; skiptalk; journey 41 taken; clue plague_marshal forget');
  await game.wait(900);
  await hear('demon_watch', '가르', /숲 끝에서 놓쳤다/, 'marshal');
  await hear('hero', '카일', /제일 먼 구석/);
  await game.send('heal; clear; goto place dawn_village');
  await game.wait(1200);
  await thinks('plague_marshal', 14.98, 2, '가르', 'marshal-2');
  await hear('demon_watch', '가르', /끝까지 걸어라/);
  await game.send('heal; clear; goto place dawn_village');
  await game.wait(1200);
  await thinks('plague_marshal', 29.98, 3, '우르', 'marshal-3');
  await hear('demon_elder', '우르', /가장 먼 쪽의 버섯 숲 방/, 'marshal-3');
  await game.context.close();
}

async function arenas(browser) {
  note('\n## 아레나 컨셉 (PC)\n');
  const game = await open(browser, run, Profiles.pc, url);
  await game.startSolo();
  await game.wait(1200);
  await game.send('bosses hold');
  const narrowed = id => !process.env.ENTRANCES || process.env.ENTRANCES.split(',').includes(id);
  for (const [id, kind, name, stage] of ArenaList.filter(([id]) => narrowed(id))) {
    await game.send(`heal; clear; goto arena ${id}`);
    await game.wait(1500);
    const s = await game.state();
    // A4: six are met in their lairs (a door in the field arena; the playtest opens it and goes in).
    if (ArenaLairs.includes(id)) check(s.lair === id, `${name}: 보스 굴 안 (${s.lair})`);
    else check(s.arena === kind, `${name}: 아레나 종류 ${kind} (${s.arena})`);
    check((s.arenaDressing || 0) >= 20, `${name}: ${stage}으로 꾸며져 있다 (꾸밈 칸 ${s.arenaDressing})`);
    // A2·A4 (Docs/BossArenas.md): every boss fights on its form, in the field or in its lair.
    const form = ArenaForms[id] || 'Round';
    check(s.arenaForm === form, `${name}: 아레나 모양 ${form} (${s.arenaForm}, 넓이 ${s.arenaSpan})`);
    check(new RegExp(`${id}:\\d+/\\d+:p1:Dormant`).test(s.bosses || ''), `${name}: 붙잡아 두면 잠든 채 (${(s.bosses || '').split(' ').find(b => b.startsWith(id))})`);
    await game.shot(`arena-${id}`, `${name}의 아레나(${stage})`);
  }

  // A3 → BE3·BE4: every boss sleeps on a gimmick of its arena (arenas.csv trigger). Walked into, the queen sleeps on
  // with her bells; the void lord's lamps wait unlit; the antlion waits for its bait. goto boss wakes one as if done.
  note('\n## 깨우기 (PC)\n');
  await game.send('bosses wake; heal; clear; goto arena crystal_queen');
  await game.wait(1500);
  let w = await game.state();
  check(w.wakeRule === 'Gimmick' && /crystal_queen:\d+\/\d+:p1:Dormant/.test(w.bosses || ''), `수정 거미 여왕: 걸어 들어가도 잔다 (${w.wakeRule}, 걸음 ${w.gimmickStep}, ${w.gimmickThings}개)`);
  check((w.gimmickThings || 0) >= 3, `수정 거미 여왕: 기믹 물건이 서 있다 (${w.gimmickThings})`);
  await game.shot('wake-queen-gimmick', '수정 거미 여왕: 잠든 둘레의 기믹 물건과 목표 줄');
  await game.send('heal; clear; goto arena void_lord');
  await game.wait(1500);
  w = await game.state();
  check(w.wakeRule === 'Gimmick' && /void_lord:\d+\/\d+:p1:Dormant/.test(w.bosses || ''), `공허의 군주: 등불이 꺼진 채 잔다 (${w.wakeRule}, ${w.gimmickThings}개)`);
  await game.shot('wake-void-lamps', '공허의 군주: 꺼진 등불 셋');
  await game.send('heal; clear; goto boss void_lord');
  await game.wait(800);
  w = await game.state();
  check(!/void_lord:\d+\/\d+:p1:Dormant/.test(w.bosses || ''), `공허의 군주: goto boss로 깨움 (${(w.bosses || '').split(' ').find(b => b.startsWith('void_lord'))})`);
  await game.send('bosses hold; boss void_lord sleep; heal; clear; goto arena antlion');
  await game.wait(1500);
  w = await game.state();
  check(w.wakeRule === 'Gimmick', `개미귀신: 미끼 기믹 (${w.wakeRule})`);
  await game.send('boss antlion sleep');

  // A4: the titan's door in its field arena, pressed as a player would; in, the lair of lava.
  note('\n## 보스 굴 (PC)\n');
  // BE4: the door does not move for one who has not heard its story yet (clue, story step 29).
  await game.send('bosses hold; journey 1; heal; clear; goto lairdoor lava_titan');
  await game.wait(1200);
  await game.shot('lair-door-titan', '용암 거인의 굴 문(필드 아레나 가운데)');
  const shut = await game.press(/굴 들어가기/);
  await game.wait(1500);
  let lw = await game.state();
  check(shut && lw.lair !== 'lava_titan', `용암 거인: 이야기를 듣기 전에는 굴 문이 열리지 않음 (${lw.lair})`);
  await game.shot('lair-door-unheard', '굴 문이 꿈쩍하지 않는다는 알림');
  await game.send('journey 30 taken; heal; goto lairdoor lava_titan');
  await game.wait(1000);
  const went = await game.press(/굴 들어가기/);
  await game.wait(2500);
  lw = await game.state();
  check(went && lw.lair === 'lava_titan', `용암 거인: 굴 문 [들어가기]로 굴에 들어감 (${lw.lair})`);
  await game.shot('lair-in-titan', '용암 거인의 굴 안(들어온 자리)');
  await game.send('bosses wake');

  note('\n## 입장 연출 (PC)\n');
  await game.send('bosses wake');
  const stateOf = (s, id) => (((s || {}).bosses || '').match(new RegExp(`${id}:\\d+/\\d+:p\\d:(\\w+)`)) || [])[1];
  // ENTRANCES=boss,boss narrows the list (and the boss arenas looked at above).
  for (const [id, seconds, again, what] of OwnEntrances.filter(([id]) => narrowed(id))) {
    const name = ArenaList.find(a => a[0] === id)[2];
    // Health past any blow (heal <amount>): a level-1 player felled by a leftover mark would reset the boss (BE1).
    await game.send(`heal 100000; clear; bosses hold; goto boss ${id}`);
    await game.wait(1200);
    await game.shot(`enter-${id}-asleep`, `${name}: 깨기 전(잠든 자세)`);
    // Every other boss back to sleep: one that has fought already would take up its fight again when they all wake
    // and lay its own marks. Then let anything it laid before go (clear takes only monsters).
    await game.send(ArenaList.filter(a => a[0] !== id).map(a => `boss ${a[0]} sleep`).join('; '));
    await game.until(t => (t.hazards || 0) === 0 && (t.bossShots || 0) === 0, 9000);
    // The health above the most wears off, and a stray monster of the dungeon felled the player before the entrance.
    await game.send(`heal 100000; clear; bosses wake; boss ${id} enter`);
    const started = Date.now();
    const card = await game.until(t => has(t.entrance, name), 3000, game.texts);
    check(!!card, `${name}: 이름 카드에 이름과 별칭 (${card ? card.entrance : '없음'})`);
    check(card && card.entranceFits !== false, `${name}: 이름 카드의 글이 화면 너비 안에`);
    const entering = await game.state();
    check(stateOf(entering, id) === 'Enter', `${name}: 입장하는 동안 Enter 상태 (${stateOf(entering, id)}, 쓰러짐 ${!!entering.dead})`);
    // Anything laid while it is still entering would be its own: watch until it begins to fight.
    let worst = { marks: entering.enterMarks || 0 };
    for (const [share, label] of [[0.15, '처음'], [0.45, '중간'], [0.8, '절정']]) {
      await game.wait(Math.max(0, seconds * 1000 * share - (Date.now() - started)));
      await game.shot(`enter-${id}-${Math.round(share * 100)}`, `${name} 입장 ${label}: ${what}`);
    }
    const before = await game.state();
    if (stateOf(before, id) === 'Enter') worst = { marks: Math.max(worst.marks, before.enterMarks || 0) };
    check(worst.marks === 0, `${name}: 입장하는 동안 자기 공격이 없다 (입장 중 본 자기 장판·탄 ${worst.marks}, 모든 장판 ${before.hazards || 0})`);
    const fighting = await game.until(t => { const st = stateOf(t, id); return st && st !== 'Enter' && st !== 'Dormant'; }, 6000);
    const took = (Date.now() - started) / 1000;
    check(!!fighting && took > seconds - 0.8 && took < seconds + 1.5, `${name}: 입장은 약 ${seconds}초 (${took.toFixed(1)}초, 끝 상태 ${stateOf(fighting || await game.state(), id)})`);
    await game.shot(`enter-${id}-done`, `${name}: 입장이 끝나고 싸움 시작`);
    // Seen once: the short way, no card.
    await game.send(`heal 100000; clear; boss ${id} enter again`);
    const quick = Date.now();
    await game.wait(350);
    const short = await game.texts();
    check(!short.entrance, `${name}: 다시 볼 때는 이름 카드 없이 (${short.entrance || '없음'}, 배너 ${short.banner || '없음'})`);
    await game.shot(`enter-${id}-again`, `${name}: 다시 볼 때 짧은 입장`);
    const again2 = await game.until(t => { const st = stateOf(t, id); return st && st !== 'Enter' && st !== 'Dormant'; }, 4000);
    check(!!again2 && (Date.now() - quick) / 1000 < again + 1.2, `${name}: 짧은 입장은 약 ${again}초 (${((Date.now() - quick) / 1000).toFixed(1)}초)`);
    await game.send(`boss ${id} sleep; bosses hold`);
  }
  // A boss with the common entrance.
  await game.send('heal; clear; bosses wake; goto arena void_lord; boss void_lord enter');
  const common = await game.until(t => has(t.entrance, '공허의 군주'), 3000, game.texts);
  check(!!common && has(common.entrance, '제단이 부른 것'), `공허의 군주: 공통 연출의 이름 카드 (${common ? common.entrance : '없음'})`);
  await game.wait(900);
  await game.shot('enter-void_lord', '공허의 군주: 공통 입장 연출(카메라, 이름 카드, 소환의 고리)');
  await game.context.close();

  // The card on phones: the longest name, upright and sideways.
  for (const profile of ['phone', 'phone-wide', 'pc-small']) {
    note(`\n## 입장 이름 카드 ${profile}\n`);
    const small = await open(browser, run, Profiles[profile], url);
    if (small.touch) {
      await small.startThroughMenu();
      await small.until(s => s.playing, 25000);
      await small.wait(800);
    } else {
      await small.startSolo();
    }
    await small.wait(1200);
    for (const id of ['mad_general', 'black_knight']) {
      const name = ArenaList.find(a => a[0] === id)[2];
      await small.send(`heal 100000; clear; bosses wake; goto boss ${id}; boss ${id} enter`);
      const card = await small.until(t => has(t.entrance, name), 3000, small.texts);
      check(!!card && card.entranceFits === true, `${profile} ${name}: 이름 카드가 화면 너비 안에 (${card ? card.entrance : '없음'})`);
      await small.wait(700);
      await small.shot(`enter-card-${id}`, `${name}의 이름 카드`);
      await small.send(`boss ${id} sleep; bosses hold`);
      await small.wait(900);
    }
    await small.context.close();
  }
}

// ---------------------------------------------------------------- 보스 이름 카드와 체력 막대의 글 (2026-12-29)
// Every boss as it comes in, on a phone held upright and sideways and in a small PC window: the card with its name stands
// clear of the boss's bar, the HUD with the goals, the minimap column, the time and place lines, the banner, the words
// said under it and every button over the world; and the bar's name line breaks only between its parts ("1/3페이즈",
// "권장 Lv 27" whole). The awakened ones too, whose names are the longest. The three screens run side by side.
const CardBosses = [
  ['cave_warden'], ['crystal_queen'], ['lava_titan'], ['void_lord'], ['tide_serpent'], ['antlion'], ['mad_general'], ['crown_wraith'], ['vein_eater'],
  ['shrine_samurai'], ['black_knight'], ['silk_mother'], ['gate_twins'], ['void_devourer'], ['royal_colossus'], ['hero_kyle'], ['plague_marshal'],
  ['fallen_apostle'], ['old_demon_king'], ['red_dragon'], ['black_hydra'],
  ['void_devourer', 10], ['fallen_apostle', 10], ['red_dragon', 10], ['black_hydra', 10],
];
async function bosscard(browser) {
  // BOSSES=boss,boss narrows the list; --profile one screen.
  const bosses = CardBosses.filter(([id]) => !process.env.BOSSES || process.env.BOSSES.split(',').includes(id));
  const lines = {};
  await Promise.all(['phone', 'phone-wide', 'pc-small'].filter(p => !profile || p === profile).map(async screen => {
    const game = await open(browser, run, Profiles[screen], url);
    const said = lines[screen] = [];
    const say = (ok, text) => said.push([ok, `${screen} ${text}`]);
    try {
      await game.startSolo();
      await game.wait(1000);
      await game.send('probe on');
      const whole = (await game.buttons())[0].screen;
      for (const [id, step] of bosses) {
        await game.send(`heal 100000; clear; bosses wake; goto boss ${id}; ${step ? `boss ${id} awaken ${step}; ` : ''}boss ${id} enter`);
        // Its own card, not the last boss's still going out.
        const card = await game.until(t => (t.entrance || '').startsWith(`${id}|`), 5000, game.texts);
        if (!card) { say(false, `${id}: 이름 카드가 뜨지 않았다`); continue; }
        await game.wait(900);
        const u = (await game.state()).ui, at = u.entranceCard, name = (u.entranceName || '').split('|');
        await game.shot(`card-${screen}-${id}${step ? `-awake${step}` : ''}`, `${card.entrance}: 이름 카드와 체력 막대 (${screen})`);
        if (!at || !(at[2] > 0)) { say(false, `${id}: 카드 자리를 알 수 없다`); continue; }
        const column = [u.minimap[0], u.minimap[1], u.minimap[2], u.columnBottom - u.minimap[1]];
        const goals = [u.hud[0], u.hud[1], u.hud[2], Math.max(u.hud[1] + u.hud[3], u.leftBottom) - u.hud[1]];
        const near = [['체력 막대', u.bossBar], ['HUD·목표', goals], ['미니맵 줄', column], ['시각·장소 글', u.infoLines], ['배너', u.banner], ['보스의 말', u.words], ['획득 줄', u.acquired], ...(u.worldButtons || []).map(b => ['단추', b])];
        const under = near.filter(([, r]) => overlaps(at, r)).map(([what, r]) => `${what} ${r.map(Math.round)}`);
        const inside = at[0] >= -0.5 && at[1] >= 0 && at[0] + at[2] <= whole.width + 0.5 && at[1] + at[3] <= whole.height;
        say(under.length === 0 && inside && card.entranceFits === true, `${card.entrance}: 이름 카드가 아무것에도 가리지 않는다 (${at.map(Math.round)}, 글자 ${name[0]}, ${name[1]}${under.length ? `, 겹침 ${under.join(' / ')}` : ''})`);
        say(Number(name[0]) >= 24, `${id}: 카드의 이름이 크다 (${name[0]})`);
        const parts = (u.bossTitle || '').split('\n');
        const kept = u.bossTitleWhole && parts.some(l => /(^| · )\d\/\d페이즈( · |$)/.test(l)) && (!/권장/.test(u.bossTitle) || parts.some(l => /(^| · )권장 Lv \d+$/.test(l)));
        say(!!kept, `${id}: 막대의 글이 낱말 가운데서 나뉘지 않는다 (${parts.join(' / ')})`);
        await game.send(`boss ${id} sleep; bosses hold`);
        await game.wait(500);
      }
    } catch (e) {
      say(false, `중단: ${e.message.split('\n')[0]}`);
    }
    await game.context.close();
  }));
  for (const [screen, said] of Object.entries(lines)) {
    note(`\n## 보스 이름 카드와 막대의 글 (${screen})\n`);
    for (const [ok, text] of said) check(ok, text);
  }
}

// The weapon kinds with motions and a feel of their own (Docs/Weapons.md 묶음 B): id, name, HeroStyle, the time between
// basic attacks (0.5 s / speed).
const KindsOwn = [
  ['dagger', '단검', 'Dagger', 0.3125], ['greatsword', '대검', 'Greatsword', 0.833], ['spear', '창', 'Spear', 0.588],
  ['hammer', '망치', 'Hammer', 1.0], ['crossbow', '석궁', 'Crossbow', 1.111], ['boomerang', '부메랑', 'Boomerang', 0.833],
  ['wand', '완드', 'Wand', 0.286], ['orb', '수정구', 'Orb', 0.735],
];

// The hero's attacks by weapon (2026-11-19, HeroArt): with each weapon the attack is held at three sturdy slimes and
// pictures are taken through the combo's three steps, to the right and then up, down and left; then a skill sent
// forward and one all round, a drink, and the hero struck. On a PC and on a phone held upright.
async function hero(browser) {
  for (const profile of ['pc', 'phone']) {
    note(`\n## 주인공 무기별 모션 (${profile === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, Profiles[profile], url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    // Out of the starting village: its people stand on the hero, and monsters are kept out of places.
    await game.send('goto wild; heal');
    await game.wait(1200);
    await clearRoom(game, 4, 4);
    const weapons = [['copper_sword', '검'], ['copper_bow', '활'], ['copper_staff', '지팡이'], ['copper_pickaxe', '곡괭이'], ['none', '맨손']];
    // The kinds with motions of their own (Docs/Weapons.md 묶음 B), on the PC only: the phone's are for size and fit.
    if (profile === 'pc') weapons.push(...KindsOwn.map(([kind, name]) => [`iron_${kind}`, name]));
    // The void sword (2026-11-28, the owner: no cut and no swish in the test ground): every sword-feel weapon had lost both.
    if (profile === 'pc') weapons.push(['void_sword', '공허 검']);
    let first = true;
    for (const [weapon, name] of weapons) {
      // Back out to the wild each time: a first-level hero who fell to the slimes got up in the village, where
      // monsters are kept out (the phone's run, 2026-11-28).
      if (!first) {
        await game.send('goto wild; heal');
        await game.wait(900);
        await clearRoom(game, 4, 4);
      }
      first = false;
      const before = await game.state();
      await game.send(`heal; hero ${weapon} 1 0`);
      const struck = await game.until(s => s.hurtMonsters > 0, 4000);
      check(!!struck, `${profile} ${name}: 공격이 슬라임에 닿는다`);
      // Six pictures a little apart catch different frames of the three steps.
      // Healed between pictures: a first-level hero falls to three slimes before the weapons have gone round, and
      // gets up again in the village (2026-11-19).
      const own = weapon.startsWith('iron_');
      for (let i = 0; i < (own ? 4 : 6); i++) {
        await game.wait(own ? 230 : 170);
              await game.shot(`hero-${profile}-${weapon}-${i}`, `${name} 연타 ${i + 1}`);
      }
      // Every attack let go is heard, and a swing draws its arc (the weapon audit's web half, Docs/WeaponAudit.md).
      {
        const after = await game.state();
        const sounds = after.ownAttackSounds - before.ownAttackSounds, arcs = after.ownArcs - before.ownArcs;
        const swings = !/bow|staff|crossbow|boomerang|wand|orb/.test(weapon);
        check(sounds >= 2 && (!swings || arcs >= 2), `${profile} ${name}: 공격 소리 ${sounds}번${swings ? `, 베는 호 ${arcs}번` : ''}`);
      }
      if (own) {
        // Its own motion, done within its time between blows (weapon_kinds.csv speed: 0.5 s at 1).
        const kind = KindsOwn.find(([k]) => `iron_${k}` === weapon);
        const state = await game.state();
        check(state.heldStyle === kind[2] && state.strikeLength > 0 && state.strikeLength <= kind[3] * 1.05,
          `${profile} ${name}: 제 동작(${state.heldStyle}), 한 번 ${state.strikeLength}초 ≤ 공격 간격 ${kind[3]}초`);
      }
      // The same weapon the other three ways (only on the PC: the phone's pictures are for size and fit).
      if (profile === 'pc' && !own) {
        for (const [dx, dy, way] of [[0, 1, '위'], [-1, 0, '왼쪽'], [0, -1, '아래']]) {
          await game.send(`heal; hero ${weapon} ${dx} ${dy}`);
          await game.wait(450);
                  await game.shot(`hero-${profile}-${weapon}-${way}`, `${name} ${way}로`);
          await game.wait(230);
          await game.shot(`hero-${profile}-${weapon}-${way}-2`, `${name} ${way}로 (다음 장)`);
        }
      }
      await game.send('attack off; clear');
      await game.wait(500);
    }
    // Standing with nothing to do, then struck by a slime.
    await game.send('equip copper_sword; clear');
    await game.wait(900);
    await game.shot(`hero-${profile}-stand`, '검을 들고 서 있기');
    await game.send('spawn slime 1.2 0');
    await game.wait(2600);
    await game.shot(`hero-${profile}-hurt`, '슬라임에게 맞는 순간 무렵');
    await game.send('clear; heal');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 구르기 (월드 다시 짜기 4a, Docs/Combat.md 구르기)
// The dodge roll by its real key (PC: Z) and its real button (phone: a tap on "roll"): it moves the hero
// its distance, does not come again inside its cooldown, lets a blow through in its first moment and not after, and
// stops at a wall. The button's place on a phone held upright and sideways is photographed with four skills beside
// it, and checked against every other button drawn.
// Kinds of weapon and the second weapon (Docs/Weapons.md): the weapons' slot on the skill bar (drawn, on screen, on no
// other button), the swap by X or by the button, the spare in the bag's worn slots, and each new kind's basic attack
// landing on the slimes (PC only: the phone's pictures are for size and fit).
async function weapons(browser) {
  for (const name of ['pc', 'phone', 'phone-wide']) {
    const profile = Profiles[name];
    note(`\n## 무기 두 벌 (${name === 'pc' ? 'PC, X' : name === 'phone' ? '휴대폰 세로, 단추' : '휴대폰 가로, 단추'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
      await game.send('classes warrior,archer');
    } else {
      await game.startSolo('playtest', false, 'warrior,archer');
    }
    await game.wait(1000);
    await game.send('teach; goto wild; heal; equip iron_sword; spare iron_bow');
    await game.wait(1200);
    let s = await game.state();
    check(s.weapon === 'iron_sword' && s.spare === 'iron_bow', `${name}: 손에 철 검, 보조에 철 활 (${s.weapon}, ${s.spare})`);

    const buttons = (await game.buttons()).filter(b => b.shown);
    const button = buttons.find(b => b.label === 'swap');
    check(!!button, `${name}: 무기 칸(바꾸기 단추)이 그려진다`);
    if (button) {
      const [x, y, w, h] = button.rect;
      check(x >= 0 && y >= 0 && x + w <= button.screen.width + 0.5 && y + h <= button.screen.height + 0.5, `${name}: 무기 칸이 화면 안에 있다 (${x.toFixed(0)},${y.toFixed(0)} ${w}×${h})`);
      const over = buttons.filter(b => b !== button && b.rect[0] < x + w && x < b.rect[0] + b.rect[2] && b.rect[1] < y + h && y < b.rect[1] + b.rect[3]);
      check(over.length === 0, `${name}: 무기 칸이 다른 단추와 겹치지 않는다${over.length ? ` (겹침: ${over.map(b => b.label).join(', ')})` : ''}`);
    }
    await game.shot(`weapons-hud-${name}`, '스킬 줄의 무기 칸: 손에 철 검, 구석에 보조 철 활');

    // The swap: X on the PC, the button on a phone.
    if (game.touch) await game.press('swap');
    else await game.page.keyboard.press('KeyX');
    s = await game.until(t => t.weapon === 'iron_bow', 4000);
    check(!!s && s.spare === 'iron_sword' && s.weaponKind === 'bow', `${name}: 바꾸면 활을 들고 검이 보조로 (${s ? `${s.weapon}, ${s.spare}, ${s.weaponKind}` : '바뀌지 않음'})`);
    await game.wait(400);
    await game.shot(`weapons-swapped-${name}`, '바꾼 뒤: 손에 철 활, 구석에 철 검');

    // The bag: the spare in the worn slots.
    await game.send('bag on');
    await game.wait(900);
    await game.shot(`weapons-bag-${name}`, '가방의 착용 칸: 무기 아래 보조 무기');
    await game.send('bag off');
    await game.wait(500);

    if (name === 'pc') {
      await clearRoom(game, 4, 4);
      for (const [kind, label] of [['dagger', '단검'], ['greatsword', '대검'], ['spear', '창'], ['hammer', '망치'], ['crossbow', '석궁'], ['boomerang', '부메랑'], ['wand', '완드'], ['orb', '수정구']]) {
        await game.send(`heal; hero iron_${kind} 1 0`);
        const struck = await game.until(t => t.hurtMonsters > 0, 5000);
        const held = await game.state();
        check(!!struck && held.weaponKind === (kind === 'boomerang' ? 'throwing' : kind), `${name} ${label}: 기본 공격이 슬라임에 닿는다 (${held.weaponKind})`);
        await game.wait(300);
        await game.shot(`weapons-${kind}`, `${label}의 기본 공격 (제 동작, 제 탄)`);
        // Its own feel (WeaponFeel, Docs/Feel.md): the heavy ones shake on every blow and stop longer, the light ones
        // stop less; its own shot; an orb's bursts where it stops.
        await game.wait(900);
        const felt = await game.state();
        if (kind === 'greatsword' || kind === 'hammer')
          check(felt.blowShake >= 0.05 && felt.blowStop >= 0.06, `${name} ${label}: 무거운 타격 (흔들림 ${felt.blowShake}, 멈춤 ${felt.blowStop}초)`);
        if (kind === 'dagger' || kind === 'wand')
          check(felt.blowStop > 0 && felt.blowStop <= 0.046, `${name} ${label}: 가벼운 타격 (멈춤 ${felt.blowStop}초, 흔들림 ${felt.blowShake})`);
        const looks = { crossbow: 'Bolt', boomerang: 'Boomerang', wand: 'Spark', orb: 'Orb' };
        if (looks[kind]) check(felt.lastShotLook === looks[kind] && felt.kindShots > 0, `${name} ${label}: 제 탄 모양 (${felt.lastShotLook})`);
        if (kind === 'orb') check(felt.orbBursts > 0, `${name} ${label}: 멈춘 곳에서 터진다 (${felt.orbBursts}번)`);
        await game.send('attack off; clear');
        await game.wait(400);
      }
    }
    await game.context.close();
  }
}

// Each weapon kind's own art (Docs/Weapons.md 묶음 C): its slot above the weapons' slot on a phone (drawn, on screen,
// on no other button) and left of it on the PC bar; used by V and the right mouse button on the PC and by a tap on a
// phone; its cooldown starts and is each kind's own through a swap; and on the PC every kind's art against slimes in a
// row, with a picture of each (a greatsword's held with V down, then let go).
async function arts(browser) {
  for (const name of ['pc', 'phone', 'phone-wide']) {
    const profile = Profiles[name];
    note(`\n## 무기 기술 (${name === 'pc' ? 'PC, V·오른쪽 클릭' : name === 'phone' ? '휴대폰 세로, 단추' : '휴대폰 가로, 단추'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
      await game.send('classes warrior,archer');
    } else {
      await game.startSolo('playtest', false, 'warrior,archer');
    }
    await game.wait(1000);
    await game.send('teach; goto wild; heal; equip iron_sword; spare iron_dagger');
    await game.wait(1200);
    let s = await game.state();
    check(s.art === 'Parry', `${name}: 철 검의 기술은 되받아치기 (${s.art})`);

    const buttons = (await game.buttons()).filter(b => b.shown);
    const button = buttons.find(b => b.label === 'art');
    check(!!button, `${name}: 무기 기술 칸이 그려진다`);
    if (button) {
      const [x, y, w, h] = button.rect;
      check(x >= 0 && y >= 0 && x + w <= button.screen.width + 0.5 && y + h <= button.screen.height + 0.5, `${name}: 기술 칸이 화면 안에 있다 (${x.toFixed(0)},${y.toFixed(0)} ${w}×${h})`);
      const over = buttons.filter(b => b !== button && b.rect[0] < x + w && x < b.rect[0] + b.rect[2] && b.rect[1] < y + h && y < b.rect[1] + b.rect[3]);
      check(over.length === 0, `${name}: 기술 칸이 다른 단추와 겹치지 않는다${over.length ? ` (겹침: ${over.map(b => b.label).join(', ')})` : ''}`);
      const swap = buttons.find(b => b.label === 'swap');
      if (swap && game.touch) check(Math.abs(button.rect[0] + w / 2 - (swap.rect[0] + swap.rect[2] / 2)) < 2 && button.rect[1] + h <= swap.rect[1], `${name}: 기술 칸이 무기 칸 바로 위`);
    }
    await game.shot(`arts-hud-${name}`, '무기 칸 곁의 기술 칸 (되받아치기 아이콘)');

    // Used: V on the PC, a tap on a phone. The cooldown starts on the host and on the screen.
    if (game.touch) await game.press('art');
    else await game.page.keyboard.press('KeyV');
    s = await game.until(t => t.artTicks > 0, 3000);
    check(!!s && s.artClientSeconds > 0, `${name}: 쓰면 재사용 대기가 시작된다 (호스트 ${s ? s.artTicks : '-'}틱, 화면 ${s ? s.artClientSeconds.toFixed(1) : '-'}초)`);
    await game.wait(150);
    await game.shot(`arts-cooling-${name}`, '쓴 뒤 기술 칸에 대기 그늘');

    // Each kind its own: the dagger in hand is ready though the sword's is cooling.
    if (game.touch) await game.press('swap');
    else await game.page.keyboard.press('KeyX');
    s = await game.until(t => t.weaponKind === 'dagger', 3000);
    check(!!s && s.art === 'Vital' && s.artTicks === 0, `${name}: 단검으로 바꾸면 단검 기술은 준비됨 (${s ? `${s.art} ${s.artTicks}` : '바뀌지 않음'})`);

    if (name === 'pc') {
      // The right mouse button does it too (a sword again, its cooldown cleared).
      await game.send('equip iron_sword; art ready');
      await game.wait(400);
      const box = await game.canvas();
      await game.page.mouse.click(box.left + box.width * 0.6, box.top + box.height * 0.4, { button: 'right' });
      s = await game.until(t => t.artTicks > 0, 3000);
      check(!!s, `${name}: 오른쪽 클릭으로도 쓴다`);

      await clearRoom(game, 4, 4);
      // The slimes stand still: a first-level hero falls to them before the eleven have gone round, and a fall cuts an
      // art off (an orb's well died with its player on the first run, 2026-11-28).
      await game.send('monsters hold');
      const kinds = [['sword', '검'], ['dagger', '단검'], ['greatsword', '대검'], ['spear', '창'], ['hammer', '망치'], ['bow', '활'], ['crossbow', '석궁'], ['boomerang', '부메랑'], ['staff', '지팡이'], ['wand', '완드'], ['orb', '수정구']];
      for (const [kind, label] of kinds) {
        await game.send(`heal; art ready; hero iron_${kind} 1 0; attack off`);
        await game.wait(500);
        const before = (await game.state()).artsShown;
        // The art goes toward the mouse on a PC: to the right, where the slimes stand.
        const field = await game.canvas();
        await game.page.mouse.move(field.left + field.width * 0.75, field.top + field.height * 0.5);
        if (kind === 'greatsword') {
          await game.page.keyboard.down('KeyV');
          await game.wait(700);
          await game.shot(`arts-${kind}-charge`, `${label}: V를 누르고 모으는 중`);
          await game.page.keyboard.up('KeyV');
        } else {
          await game.page.keyboard.press('KeyV');
        }
        const used = await game.until(t => t.artTicks > 0 && t.artsShown > before, 3000);
        check(!!used, `${name} ${label}: 기술이 쓰이고 화면에 보인다 (${used ? used.lastArt : '안 쓰임'})`);
        // Pictured at its blow: a lasting one (an aim, a lift, a throw, a well) after its beginning.
        const lasting = { hammer: 400, crossbow: 550, boomerang: 500, wand: 300, orb: 800, sword: 100 };
        await game.wait(lasting[kind] ?? 60);
        await game.shot(`arts-${kind}`, `${label}의 기술`);
        if (kind !== 'sword') {
          const struck = await game.until(t => t.hurtMonsters > 0, 2500);
          check(!!struck, `${name} ${label}: 기술이 슬라임에 닿는다`);
        }
        await game.send('clear');
        await game.wait(300);
      }
    }
    await game.context.close();
  }
}

async function roll(browser) {
  for (const name of ['pc', 'phone', 'phone-wide']) {
    const profile = Profiles[name];
    note(`\n## 구르기 (${name === 'pc' ? 'PC, Z' : name === 'phone' ? '휴대폰 세로, 단추' : '휴대폰 가로, 단추'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
      await game.send('classes warrior,fire_mage');
    } else {
      await game.startSolo();
    }
    await game.wait(1000);
    // Four skills on the bar, out of the village, in a lane of floor with a wall eight tiles east; the wild's own monsters
    // stand still, so the only blows are the ones sent.
    await game.send('teach; goto wild; heal; monsters hold');
    await game.wait(1200);
    await game.send('scene roll; face 1 0');
    await game.wait(600);
    const press = async () => {
      if (game.touch) return game.press('roll');
      await game.page.keyboard.press('KeyZ');
      return true;
    };

    // The button: drawn, on the screen, and on no other button.
    const buttons = (await game.buttons()).filter(b => b.shown);
    const button = buttons.find(b => b.label === 'roll');
    check(!!button, `${name}: 구르기 단추(칸)가 그려진다`);
    if (button) {
      const [x, y, w, h] = button.rect;
      check(x >= 0 && y >= 0 && x + w <= button.screen.width + 0.5 && y + h <= button.screen.height + 0.5, `${name}: 구르기 단추가 화면 안에 있다 (${x.toFixed(0)},${y.toFixed(0)} ${w}×${h})`);
      const over = buttons.filter(b => b !== button && b.rect[0] < x + w && x < b.rect[0] + b.rect[2] && b.rect[1] < y + h && y < b.rect[1] + b.rect[3]);
      check(over.length === 0, `${name}: 구르기 단추가 다른 단추와 겹치지 않는다${over.length ? ` (겹침: ${over.map(b => b.label).join(', ')})` : ''}`);
      if (game.touch) check(Math.abs(w - 48) < 0.5 && Math.abs(h - 48) < 0.5, `${name}: 단추는 48점이다 (${w}×${h})`);
    }
    await game.shot('roll-button', '구르기 단추와 스킬 단추');

    // It moves the hero its distance (3.2 tiles), the way they face.
    const before = await game.state();
    check(await press(), `${name}: 구르기를 누른다`);
    await game.wait(150);
    await game.shot('roll-during', '구르는 중');
    await game.wait(700);
    const after = await game.state();
    const moved = after.x - before.x;
    check(after.rolls === before.rolls + 1, `${name}: 호스트가 구르기를 한 번 받았다 (${before.rolls} → ${after.rolls})`);
    check(moved > 2.9 && moved < 3.5 && Math.abs(after.y - before.y) < 0.2, `${name}: 바라보는 쪽으로 3.2칸쯤 간다 (${moved.toFixed(2)}칸)`);
    check(after.rollsShown > before.rollsShown, `${name}: 화면이 구르기 모션을 시작했다`);

    // Twice in a row, quicker than the cooldown: one roll.
    await game.wait(600);
    const twice = await game.state();
    if (game.touch) {
      // Two taps straight on each other where the button is: game.press looks the button up and waits for the game
      // to draw after each press, which on a slow machine takes longer than the cooldown itself.
      const at = (await game.find('roll')).find(b => b.shown && b.enabled);
      if (at) {
        await game.tapAt(at.cx, at.cy);
        await game.wait(150);
        await game.tapAt(at.cx, at.cy);
      }
    } else {
      await press();
      await press();
    }
    await game.wait(300);
    const once = await game.state();
    check(once.rolls === twice.rolls + 1, `${name}: 다시 쓰기 시간(0.9초) 안의 둘째 누름은 구르지 않는다 (${once.rolls - twice.rolls}번)`);

    // Into the wall: the hero stops against it. (About 6.4 tiles gone; the wall's face is 7.5 from where they began.)
    await game.wait(1100);
    await press();
    await game.wait(900);
    const walled = await game.state();
    const wall = Math.floor(before.x) + 8;
    check(walled.x < wall - 0.3 && walled.x > wall - 0.6, `${name}: 벽을 지나가지 않고 그 앞에 선다 (x ${walled.x.toFixed(2)}, 벽 ${wall})`);
    await game.shot('roll-wall', '벽 앞에서 멈춤');

    // The unhurt moment: a blow three host ticks into the roll goes through, and one twelve ticks in (the roll and
    // its unhurt ticks over) lands. The blow is armed first and the roll is the real key or tap.
    await game.send('face -1 0; heal');
    await game.wait(1200);
    const whole = await game.state();
    await game.send('rollhit 10 3');
    await press();
    await game.wait(700);
    const dodged = await game.state();
    check(dodged.rolls === whole.rolls + 1, `${name}: 구른다`);
    check(dodged.health === whole.health && dodged.dodges === whole.dodges + 1, `${name}: 구르기 0.1초 뒤의 타격은 지나간다 (생명력 ${whole.health} → ${dodged.health}, 흘린 타격 ${dodged.dodges - whole.dodges})`);
    check(dodged.dodgesShown > whole.dodgesShown, `${name}: 화면에 "회피"가 뜬다`);
    await game.shot('roll-dodged', '타격을 흘린 뒤');
    await game.wait(600);
    await game.send('rollhit 10 12');
    await press();
    await game.wait(900);
    const struck = await game.state();
    check(struck.rolls === dodged.rolls + 1 && struck.health < dodged.health && struck.dodges === dodged.dodges,
      `${name}: 무적이 끝난 뒤(0.4초)의 타격은 맞는다 (${dodged.health} → ${struck.health})`);

    // The view stops when the hero does (2026-12-28: it used to come along for half a second after): after a roll and
    // after every skill that moves its user. A jump of place is a glide of a tenth of a second, whatever the frames.
    const still = async (label, act) => {
      // On a slowed clock: a frame here takes about a tenth of a second, as long as the whole glide, and would read as
      // anything from none to two of them.
      await game.send('timescale 0.2; viewlate');
      const from = await game.state();
      await act();
      await game.wait(4000);
      const to = await game.state();
      await game.send('timescale 1');
      const gone = Math.hypot(to.x - from.x, to.y - from.y);
      check(gone > 0.8, `${name} ${label}: 몸이 옮겨 갔다 (${gone.toFixed(2)}칸)`);
      check(to.viewLate <= 0.15, `${name} ${label}: 몸이 멎으면 화면도 멎는다 (${to.viewLate.toFixed(3)}초 뒤까지 움직임)`);
    };
    await game.send('heal; clear; scene roll; face 1 0');
    await game.wait(1200);
    await still('구르기', press);
    for (const [owner, at, label, foe] of [['warrior', 3, '방패 돌진'], ['archer', 2, '질풍 걸음'], ['storm_caller', 2, '번개 도약'], ['rogue', 3, '그림자 걸음', true],
      ['samurai', 3, '물러나 베기'], ['samurai', 5, '질풍참'], ['monk', 3, '잔영 걸음'], ['monk', 5, '철산고']]) {
      // Learnt first and put in their slots after: an order leaves out what is not learnt yet, and slot 0 would then
      // hold the class's first skill.
      const order = [at, ...[0, 1, 2, 3].filter(k => k !== at)].slice(0, 4).join(',');
      await game.send(`classes ${owner}; teach 2; classes ${owner} ${order}; heal; mana 1000; scene roll; face 1 0${foe ? '; spawn slime 4 0' : ''}`);
      await game.wait(900);
      await still(label, () => game.send('skill 0'));
      if (foe) await game.send('clear');
    }
    await game.send('classes warrior,fire_mage; teach; heal; scene roll');
    await game.wait(600);

    // The look with each weapon (a tumble, a slide, a gliding step), on the PC.
    if (!game.touch) {
      // Back and forth along the lane, so each has room.
      for (const [weapon, look, way] of [['copper_sword', '구르기', 1], ['copper_bow', '미끄러지기', -1], ['copper_staff', '잔상 걸음', 1]]) {
        await game.send(`equip ${weapon}; face ${way} 0`);
        await game.wait(1100);
        await press();
        await game.wait(130);
        await game.shot(`roll-${weapon}`, `${look} (${weapon})`);
        await game.wait(120);
        await game.shot(`roll-${weapon}-2`, `${look} 끝 무렵`);
      }
    }
    await game.send('face off');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 방으로 된 지도 (Docs/WorldRework.md 1단계)
// The rooms of the generator's version 2 (2026-11-21): a new world is made of rooms, each role has rooms and a chunk,
// the player walks from the spawn into a room with real keys (a stick on the phone), every role room is come to on
// foot (by the game's own count of steps), the hidden and locked ones are shut, ice slides and quicksand slows.
// Pictures of a room of each role and of each biome, on a PC and a phone held upright.
const RoomVisits = [
  ['pack', 'any', '무리 방'], ['pack', 'ice', '얼음 동굴의 무리 방'], ['elite', 'any', '정예 야영지'], ['treasure', 'any', '보물 방'],
  ['rest', 'any', '야영지(모닥불)'], ['locked', 'any', '자물쇠 방'], ['hidden', 'any', '숨은 방(금 간 벽)'], ['shrine', 'any', '제단'],
  ['trap', 'any', '함정 방'], ['cart', 'any', '버려진 수레'], ['pond', 'any', '물웅덩이'], ['ore', 'any', '광맥 방'], ['gate', 'cave', '던전 입구 자리'],
  ['treasure', 'lava', '용암 지대의 보물 방'], ['pack', 'sand', '모래 동굴의 무리 방'], ['elite', 'abyss', '심연의 정예 야영지'],
];
const MapBiomes = ['cave', 'mushroom', 'ice', 'crystal', 'lava', 'abyss', 'lake', 'sand'];

async function map(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 방으로 된 지도 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
      await game.send('classes warrior,fire_mage');
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip iron_armor; heal; probe on');

    // A new world is one of rooms, and every role has rooms.
    const rooms = await game.ask('rooms');
    // A new world is version 3 since B1a (the props laid on version 2's rooms).
    check(rooms.generator >= 2, `${name}: 새 월드는 방으로 된 생성기다 (${rooms.generator}판)`);
    check(rooms.rooms >= 700, `${name}: 방이 700개 넘는다 (${rooms.rooms})`);
    const roles = rooms.roles || {};
    const missing = ['pack', 'plain', 'ore', 'rest', 'elite', 'treasure', 'shrine', 'hidden', 'locked', 'trap', 'cart', 'gate', 'pond'].filter(r => !(roles[r] > 0));
    check(missing.length === 0, `${name}: 역할마다 방이 있다 (${Object.entries(roles).map(([r, n]) => `${r} ${n}`).join(', ')})${missing.length ? ` 없음: ${missing.join(', ')}` : ''}`);
    check(rooms.chunks >= 300, `${name}: 조각을 끼운 방이 300개 넘는다 (${rooms.chunks})`);
    check(rooms.cracked > 0, `${name}: 금 간 벽으로 막힌 지름길이 있다 (${rooms.cracked})`);
    // The roads go along the rooms, and by-ways close rings of them (Docs/WorldRework.md 묶음 1c).
    check(rooms.roads >= 6 && rooms.roadRooms >= rooms.roads * 5, `${name}: 길이 방을 따라 간다 (길 ${rooms.roads}개, 지나는 방 ${rooms.roadRooms}개)`);
    check(rooms.byways >= 3 && rooms.bywayWalls >= 2, `${name}: 장소 사이 샛길이 고리를 만든다 (샛길 ${rooms.byways}개, 금 간 벽 ${rooms.bywayWalls}곳)`);
    await game.shot('map-spawn', '시작 지점');

    // Walking, with real keys or the stick, from the spawn toward the nearest pack room by the game's path finding:
    // the player gets nearer by twenty tiles or gets there.
    const near = await game.ask('room pack any 0');
    check(near.steps > 0, `${name}: 가장 가까운 무리 방까지 걸어서 ${near.steps}걸음`);
    const screen = await game.canvas();
    const stick = { x: screen.left + screen.width * 0.25, y: screen.top + screen.height * 0.55 };
    const cdp = game.touch ? await game.context.newCDPSession(game.page) : null;
    const walk = async (dx, dy, ms) => {
      if (game.touch) {
        await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: stick.x, y: stick.y }] });
        await game.wait(40);
        await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: stick.x + dx * 45, y: stick.y - dy * 45 }] });
        await game.wait(ms);
        await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
        return;
      }
      const keys = [dx > 0.3 ? 'd' : dx < -0.3 ? 'a' : null, dy > 0.3 ? 'w' : dy < -0.3 ? 's' : null].filter(Boolean);
      for (const key of keys) await game.page.keyboard.down(key);
      await game.wait(ms);
      for (const key of keys) await game.page.keyboard.up(key);
    };
    const from = await game.state();
    const far = s => Math.hypot(s.x - near.x - 0.5, s.y - near.y - 0.5);
    let arrived = false;
    const until = Date.now() + 70000;
    while (Date.now() < until && !arrived) {
      const intent = await game.ask(`nav at ${near.x} ${near.y}`);
      if (intent.do === 'arrived') arrived = true;
      else if (intent.do === 'move') {
        const length = Math.hypot(intent.x, intent.y) || 1;
        await walk(intent.x / length, intent.y / length, 260);
      } else if (intent.do === 'fight' || intent.do === 'dig') await game.send('clear');
      else await game.wait(300);
    }
    const walked = await game.state();
    check(arrived || far(from) - far(walked) >= 20,
      `${name}: 시작 지점에서 ${game.touch ? '스틱으로' : '키보드로'} 걸어 방으로 간다 (${far(from).toFixed(0)}칸 → ${far(walked).toFixed(0)}칸${arrived ? ', 도착' : ''})`);
    await game.shot('map-walked', '걸어서 닿은 곳');

    // The whole map.
    if (game.touch) await game.press('지도');
    else await game.page.keyboard.press('m');
    await game.wait(700);
    await game.shot('map-whole', '전체 지도');
    if (game.touch) await game.press('지도 닫기');
    else await game.page.keyboard.press('m');
    await game.wait(400);

    // Halfway along a road (it winds through rooms, not a line through the rock), and before a by-way's cracked wall.
    for (const [command, shot, label] of [['goto road 0 50', 'map-road', '길 가운데(방을 지나는 굽은 길)'], ['goto road 3 30', 'map-road2', '다른 길'],
      ['goto byway 0', 'map-byway', '샛길의 금 간 벽 앞']]) {
      const answer = (await game.send(command)).join(' ');
      await game.wait(1100);
      check(/^ok/.test(answer) && !(await game.state()).dead, `${name}: ${label}에 간다 (${answer})`);
      await game.shot(shot, label);
    }

    // A room of each role: walked to from the spawn (the game counts the steps), drawn from its chunk, and the hidden
    // and locked ones shut until their wall is dug.
    for (const [role, biome, label] of RoomVisits) {
      const room = await game.ask(`room ${role} ${biome}`);
      if (!room.role) {
        check(false, `${name}: ${label}: 그런 방이 없다`);
        continue;
      }
      check(room.steps >= 0, `${name}: ${label}(${room.biome}, 조각 ${room.chunk || '없음'})까지 시작 지점에서 걸어서 ${room.steps}걸음`);
      if (role !== 'ore' && role !== 'pack') check(!!room.chunk, `${name}: ${label}에 조각이 끼워져 있다 (${room.chunk})`);
      if (role === 'hidden' || role === 'locked') check(room.shut, `${name}: ${label}의 안쪽은 벽을 캐기 전에는 닿지 않는다`);
      await game.send(`goto room ${role} ${biome}`);
      await game.wait(1100);
      const at = await game.state();
      check(at.room.toLowerCase() === role && !at.dead, `${name}: ${label}에 선다 (${at.room}, ${at.roomChunk || '조각 없음'}, 바닥 ${at.underfoot})`);
      await game.shot(`map-room-${role}-${biome}`, `${label} (${room.biome}, ${room.chunk || '조각 없음'})`);
    }

    // Each biome's own terrain.
    for (const biome of MapBiomes) {
      const answer = (await game.send(`goto biome ${biome}`)).join(' ');
      await game.wait(1100);
      check(/^ok/.test(answer) && (await game.state()).biome.toLowerCase() === biome, `${name}: ${biome}에 간다`);
      await game.shot(`map-biome-${biome}`, `생물군계 ${biome}`);
    }

    // Ice slides (the stick let go, the player goes on) and stops; quicksand is waded through slower than floor.
    await game.send('goto wild; clear');
    await game.wait(900);
    await game.send('scene ice; face off');
    await game.wait(700);
    const onIce = (await game.state()).x;
    await walk(1, 0, 600);
    // A stick drag that did not take (the first touch after the room pictures now and then goes nowhere) is tried once
    // more, so the check is of the ice and not of that touch.
    if (Math.abs((await game.state()).x - onIce) < 0.2) {
      run.note(`- ${name}: 스틱 걸음이 먹지 않아 한 번 더`);
      await game.send('scene ice; face off');
      await game.wait(700);
      await walk(1, 0, 600);
    }
    // Polled for a while: on the phone the stick walks slower and the screen runs late, so the player may reach the
    // ice only after the stick is let go.
    let slide = 0;
    for (let i = 0; i < 30 && slide <= 0.5; i++) {
      const s = await game.state();
      if (s.underfoot === 'IceFloor') slide = Math.max(slide, s.slide);
      await game.wait(50);
    }
    await game.shot('map-ice', '얼음 바닥에서 미끄러지는 중');
    await game.wait(900);
    const still = await game.state();
    // The distance the game measured with nothing held (Playtest "coast") is the sure sign; the speed asked for can
    // come after a short slide is over on a late screen.
    const coast = (await game.state()).coast;
    check(slide > 0.5 || coast > 0.2, `${name}: 얼음 위에서는 손을 떼도 미끄러진다 (뗀 뒤 속도 ${slide.toFixed(1)}칸/초, 손 떼고 간 거리 ${coast.toFixed(2)}칸)`);
    check(still.slide < 0.05 && still.underfoot === 'IceFloor', `${name}: 곧 멈춘다 (속도 ${still.slide.toFixed(2)}, 바닥 ${still.underfoot})`);
    const pace = async scene => {
      await game.send('goto wild; clear');
      await game.wait(700);
      await game.send(`scene ${scene}`);
      await game.wait(700);
      const before = await game.state();
      await walk(1, 0, 1200);
      await game.wait(500);
      return (await game.state()).x - before.x;
    };
    const onFloor = await pace('roll');
    const onSand = await pace('quicksand');
    await game.shot('map-quicksand', '모래늪');
    check(onSand > 0.5 && onSand < onFloor * 0.8, `${name}: 모래늪에서는 느리게 걷는다 (같은 시간에 바닥 ${onFloor.toFixed(1)}칸, 모래늪 ${onSand.toFixed(1)}칸)`);
    await game.context.close();
  }
}

// Packs in their rooms (2026-11-22, Docs/WorldRework.md 묶음 2-1): a pack stands in each pack room visited (in that
// room or the maze round a small one, four or more), the monsters about stay inside the caps, and a pack notices the
// player together (those further than they see come too), each with a mark over its head. Field elites (묶음 2-2): an
// elite camp holds a leader or champions with a name tag that fits the screen, and a leader's big attack shows the
// warning sign.
const PackVisits = [['any', '가까운 무리 방'], ['mushroom', '버섯 숲의 무리 방'], ['ice', '얼음 동굴의 무리 방'], ['sand', '모래 동굴의 무리 방']];

async function packs(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 무리 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on');

    // The room before an arena's door holds no pack (Docs/WorldRework.md 2-1), so up to four of the nearest are tried.
    const visitPack = async biome => {
      let answer = '', seen = {};
      for (let n = 0; n < 4; n++) {
        answer = (await game.send(`goto room pack ${biome} ${n}`)).join(' ');
        await game.wait(1600);
        seen = await game.ask('packs');
        // The list holds the empty one of the room before an arena's door too (no kind, none standing).
        if (((seen.packs || [])[0] || {}).standing > 0) break;
      }
      return { answer, seen };
    };
    for (const [biome, label] of PackVisits) {
      const { answer, seen } = await visitPack(biome);
      const here = (seen.packs || [])[0];
      check(/^ok/.test(answer) && seen.rooms === true, `${name}: ${label}에 간다 (${answer})`);
      check(!!here && here.standing >= 4 && here.inRoom === here.standing,
        `${name}: ${label}에 무리가 방 안에 선다 (${here ? `${here.kind}, ${here.standing}마리, 방 안 ${here.inRoom}, ${here.biome}` : '없음'})`);
      check(seen.field <= seen.hostCap && seen.near <= seen.partyCap, `${name}: ${label}: 몬스터 수가 상한 안이다 (둘레 ${seen.near}/${seen.partyCap}, 전체 ${seen.field}/${seen.hostCap}, 떠돌이 ${seen.wanderers})`);
      await game.shot(`packs-room-${biome}`, `${label} (${here ? here.kind : '무리 없음'})`);
    }

    // Beside the nearest pack, most of it out of sight; let them go: they come together, each with a mark.
    await visitPack('any');
    await game.send('goto pack');
    await game.wait(500);
    const before = await game.ask('packs');
    await game.send('monsters go');
    await game.wait(700);
    await game.shot('packs-alert', '무리가 함께 알아차린 순간(머리 위 느낌표)');
    await game.wait(700);
    const after = await game.ask('packs');
    const pack = (after.packs || [])[0] || {};
    check(pack.alerted && pack.chasing >= pack.standing - 1 && pack.standing >= 3,
      `${name}: 무리가 함께 알아차린다 (${pack.chasing}/${pack.standing}마리가 쫓는다, 그 가운데 제 시야 밖 ${pack.unseen})`);
    check(after.alertsShown - (before.alertsShown || 0) >= Math.min(3, pack.standing || 3),
      `${name}: 머리 위에 느낌표가 뜬다 (${after.alertsShown - (before.alertsShown || 0)}개)`);
    await game.wait(1500);
    await game.shot('packs-fight', '무리와 싸우는 중');
    await game.send('clear');

    // An elite camp out in the world: its band stands, and its elite has its name over its head, inside the screen.
    // The nearest camps first; one by a road or an arena's door holds no band, so up to four are tried.
    let camp = {};
    for (let n = 0; n < 4 && !(camp.elites || []).length; n++) {
      await game.send(`monsters hold; heal; goto room elite any ${n}`);
      await game.wait(1600);
      camp = await game.ask('elites');
    }
    const first = (camp.elites || [])[0];
    check(camp.camps >= 1 && !!first, `${name}: 정예 야영지에 정예가 선다 (${first ? `${first.name}, ${first.affixes}, ${first.rank}, 무리 ${first.pack}` : '없음'})`);
    await game.send('goto elite');
    await game.wait(900);
    const tagged = await game.ask('elites');
    check(tagged.tagsShown >= 1 && tagged.tagWidest > 0 && tagged.tagWidest <= tagged.screenWidth,
      `${name}: 정예 머리 위에 이름표가 화면 안에 보인다 (이름표 ${tagged.tagsShown}개, 가장 넓은 ${Math.round(tagged.tagWidest)}/${Math.round(tagged.screenWidth)}점)`);
    await game.shot('packs-elite-camp', `정예 야영지의 이름표 (${first ? first.name : '없음'})`);

    // The elite scene: a leader with fire and guard (lines to its minions) and three champions; its big attack shows
    // the warning sign while it winds up a whole second.
    await game.send('clear; goto spawn');
    await game.wait(900);
    await game.send('goto wild; clear');
    await game.wait(900);
    await game.send('monsters hold; heal; scene elite');
    await game.wait(900);
    const scene = await game.ask('elites');
    const leader = (scene.elites || []).find(e => e.rank === 'Leader') || {};
    check(leader.name === '수호의 버섯 병정 대장' && leader.affixes === '불길 · 수호',
      `${name}: 우두머리의 이름 (${leader.name}, ${leader.affixes})`);
    check(scene.tagsShown >= 4, `${name}: 우두머리와 챔피언 셋의 이름표 (${scene.tagsShown}개)`);
    check(scene.guardLinks >= 1, `${name}: 수호 우두머리에서 부하로 이음줄 (${scene.guardLinks}개)`);
    await game.shot('packs-elite-tags', '정예 장면: 금빛 우두머리와 푸른 챔피언의 이름표, 수호의 이음줄');
    await game.send('mob myconid use spore_smash');
    let warned = false;
    for (let i = 0; i < 25 && !warned; i++) {
      await game.wait(60);
      warned = (await game.ask('elites')).warningSign === true;
    }
    check(warned, `${name}: 우두머리의 큰 공격에 경고 표지가 뜬다`);
    await game.shot('packs-elite-warning', '우두머리의 큰 공격(포자 강타) 예고와 경고 표지');
    await game.send('clear');
    await game.context.close();
  }
}

// The things to find in the rooms (2026-11-22, Docs/WorldRework.md 묶음 3a·3b): a picture of each kind, the signals seen
// from afar, a chest opened (its own button, then once only), a shrine's blessing, a camp's rest, a hidden room's crack
// broken by a sword, and a lock refusing an iron pickaxe. Sounds (the drum, the draught, the bell) are the person's.
async function pois(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 볼거리 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on');
    const night = (await game.send('clock 1 22')).join(' ');
    check(!/^error/.test(night), `${name}: 밤 10시로 (${night || 'ok'})`);
    const all = await game.ask('pois');
    check(all.count > 100 && all.camp > 10 && all.shrine > 10 && all.chest > 50 && all.cart > 5,
      `${name}: 볼거리가 놓였다 (모두 ${all.count}: 야영지 ${all.camp}, 제단 ${all.shrine}, 상자 ${all.chest}, 수레 ${all.cart})`);

    // From afar: a camp's smoke, a shrine's pillar of light, a chest's glint, twelve tiles off in the dark.
    for (const [kind, label] of [['camp', '야영지의 연기와 불빛'], ['shrine', '제단의 빛기둥'], ['treasure', '보물 상자의 반짝임']]) {
      const answer = (await game.send(`goto poi ${kind} 0 12`)).join(' ');
      await game.wait(1500);
      check(/^ok/.test(answer), `${name}: ${label}이 12칸 앞에 보이는 자리로 간다 (${answer})`);
      await game.shot(`pois-far-${kind}`, `12칸 밖에서 본 ${label}`);
    }

    // Each kind up close.
    for (const [kind, label] of [['camp', '야영지'], ['shrine', '제단'], ['treasure', '보물 상자'], ['cart', '버려진 수레'], ['locked', '자물쇠 방의 금고(창살 너머)']]) {
      const answer = (await game.send(kind === 'locked' ? 'goto lock' : `goto poi ${kind}`)).join(' ');
      await game.wait(1200);
      const here = await game.ask('pois');
      check(/^ok/.test(answer), `${name}: ${label} 곁으로 간다 (${answer}, 가까운 것 ${here.near && here.near[0] ? here.near[0].id : '없음'})`);
      await game.shot(`pois-${kind}`, label);
    }

    // A chest: its button over it opens it, once.
    await game.send('heal; goto poi treasure');
    await game.wait(1200);
    const before = await game.ask('pois');
    check(before.inReach !== '', `${name}: 상자가 손 닿는 곳에 있다 (${before.inReach})`);
    let opened = false;
    // Not the folded goal line's [일지 열기] (2026-11-23): the chest's own button over it.
    const button = (await game.buttons()).find(b => /열기/.test(b.label) && !/일지/.test(b.label));
    if (button) {
      await game.press(button.label);
      await game.wait(900);
      opened = (await game.ask('pois')).opened > before.opened;
    }
    check(!!button && opened, `${name}: 상자 위의 [열기] 단추로 연다 (${button ? button.label : '단추 없음'})`);
    await game.shot('pois-chest-open', '연 상자(뚜껑이 열린 그림과 이름)');
    const again = await game.ask('pois');
    check(again.clientOpened >= again.opened && again.inReach !== before.inReach, `${name}: 연 상자는 다시 열리지 않는다 (화면이 아는 연 것 ${again.clientOpened})`);

    // A shrine blesses once a day.
    await game.send('hurt 40; goto poi shrine');
    await game.wait(1200);
    let prayed = (await game.send('usepoi')).join(' ');
    // The screen can be a moment behind the host after a goto; one more try.
    if (!/^ok/.test(prayed)) { await game.wait(1200); prayed = (await game.send('usepoi')).join(' '); }
    await game.wait(900);
    const blessed = await game.ask('pois');
    check(/^ok/.test(prayed) && blessed.blessing !== '' && blessed.clientBlessing === blessed.blessing,
      `${name}: 제단이 축복한다 (${blessed.blessing}, ${Math.round(blessed.blessingSeconds)}초)`);
    await game.shot('pois-shrine-blessed', '제단의 축복(알림 줄과 상태 줄)');
    const twice = (await game.send('usepoi')).join(' ');
    check(/^error/.test(twice), `${name}: 같은 날 두 번은 안 된다 (${twice})`);

    // A camp: resting by the fire.
    await game.send('hurt 60; goto poi camp');
    await game.wait(4200);
    const rested = await game.ask('pois');
    check(rested.restedSeconds > 500 && rested.lastCamp >= 0, `${name}: 야영지에서 쉬었다 (잘 쉼 ${Math.round(rested.restedSeconds)}초, 마지막 야영지 ${rested.lastCamp})`);
    await game.shot('pois-camp-rested', '야영지에서 쉰 뒤(잘 쉼)');

    // A hidden room in the rock: dust from its crack, and a sword breaks it.
    const crack = (await game.send('goto crack')).join(' ');
    await game.wait(1400);
    await game.shot('pois-crack', '바위 속 숨은 방의 금 간 벽(먼지)');
    await game.send('attack on');
    await game.wait(2500);
    await game.send('attack off');
    await game.wait(500);
    await game.shot('pois-crack-broken', '깬 금 간 벽 너머의 숨은 방');
    check(/^ok/.test(crack), `${name}: 숨은 방의 금 간 벽 앞에 선다 (${crack})`);

    // A lock: an iron pickaxe is not enough.
    await game.send('equip iron_pickaxe');
    const lock = (await game.send('goto lock')).join(' ');
    check(/^ok/.test(lock), `${name}: 자물쇠 벽 앞에 선다 (${lock})`);
    await game.wait(1200);
    await game.send('attack on');
    // The reminder floats only a moment (and then rests 2.5 seconds), so it is watched for rather than read once.
    const refused = (await game.until(r => (r.floating || []).some(t => /더 좋은 곡괭이/.test(t)), 3000, () => game.ask('texts'))) || {};
    await game.send('attack off');
    await game.wait(300);
    check((refused.floating || []).some(t => /더 좋은 곡괭이/.test(t)), `${name}: 철 곡괭이로 자물쇠 벽을 치면 "더 좋은 곡괭이가 필요하다" (${(refused.floating || []).join(' / ') || '글 없음'})`);
    await game.shot('pois-lock-refused', '철 곡괭이로 흑요석 벽을 치면 "더 좋은 곡괭이"');

    // An elite camp's red flag, from afar.
    await game.send('equip obsidian_sword; goto room elite any');
    await game.wait(1200);
    await game.send('goto 0 -14');
    await game.wait(1200);
    await game.shot('pois-elite-flag', '정예 야영지의 붉은 깃발(멀리서)');
    await game.send('clock 1 9');
    await game.context.close();
  }
}

// Getting about (2026-11-22, Docs/WorldRework.md 묶음 3c): a minecart line's broken end (its button says what mends
// it), mended with five iron bars and ridden (the cart under the player, the rails going by), a waystone's blue flame
// and the waypoint list it opens, the wandering merchant's stall by a camp and its shop (a map scrap bought and read).
// The rattle of the cart and the feel of the ride are the person's.
async function travel(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 광차·길잡이 돌·떠돌이 상인 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on');
    const all = await game.ask('travel');
    check(all.lines.length >= 4 && all.stones >= 6 && all.wanderer,
      `${name}: 광차 줄 ${all.lines.length}, 길잡이 돌 ${all.stones}, 떠돌이 상인 ${all.wanderer ? '있음' : '없음'}(${all.wandererBiome})`);

    // A line's broken end: its button says what mends it, and cannot be pressed without it.
    const broken = (await game.send('goto station broken')).join(' ');
    await game.wait(1500);
    check(/^ok/.test(broken), `${name}: 끊긴 광차역 곁으로 간다 (${broken})`);
    const mendButton = (await game.buttons()).find(b => /선로 고치기/.test(b.label));
    check(!!mendButton && !mendButton.enabled, `${name}: 철 주괴 없이는 [선로 고치기]가 눌리지 않는다 (${mendButton ? mendButton.label : '단추 없음'})`);
    await game.shot('travel-station-broken', '끊긴 선로의 광차역(뜯긴 선로와 [선로 고치기 0/5])');
    await game.send('give iron_bar 5');
    await game.wait(900);
    const before = (await game.ask('travel')).lines.filter(l => l.fixed).length;
    check(await game.press(/선로 고치기/), `${name}: 철 주괴 5개로 [선로 고치기]를 누른다`);
    await game.wait(900);
    const mended = await game.ask('travel');
    check(mended.lines.filter(l => l.fixed).length === before + 1, `${name}: 선로가 고쳐졌다 (고친 줄 ${before} → ${mended.lines.filter(l => l.fixed).length})`);

    // Ridden: the cart under the player along the rails, then off at the other end.
    check(await game.press(/광차 타기/), `${name}: [광차 타기]를 누른다`);
    await game.wait(1500);
    const riding = await game.ask('travel');
    check(riding.riding && riding.clientRiding, `${name}: 광차를 탔다 (호스트 ${riding.riding}, 화면 ${riding.clientRiding})`);
    await game.shot('travel-riding', '광차를 타고 가는 중(선로와 광차)');
    await game.wait(2500);
    await game.shot('travel-riding-later', '광차를 타고 가는 중(2.5초 뒤)');
    const ridden = !!(await game.until(t => !t.riding, 25000, () => game.ask('travel')));
    const arrived = await game.ask('travel');
    check(ridden && Math.hypot(arrived.x - riding.x, arrived.y - riding.y) > 60, `${name}: 반대쪽 역에 내렸다 (${Math.round(Math.hypot(arrived.x - riding.x, arrived.y - riding.y))}칸 옮김)`);
    await game.shot('travel-arrived', '반대쪽 역에 내린 뒤');

    // A waystone: touched, it opens; its button opens the waypoint list with the stones.
    const stone = (await game.send('goto poi waystone')).join(' ');
    await game.wait(1500);
    const touched = await game.ask('travel');
    check(/^ok/.test(stone) && touched.stonesOpen >= 1 && touched.clientStonesOpen >= 1, `${name}: 길잡이 돌을 만지면 열린다 (${stone}, 열린 돌 ${touched.stonesOpen})`);
    await game.shot('travel-waystone', '길잡이 돌(푸른 불)');
    await game.send('stones all');
    await game.wait(600);
    check(await game.press('길잡이 돌'), `${name}: 돌 위의 [길잡이 돌] 단추로 목록을 연다`);
    await game.wait(600);
    await game.shot('travel-waypoints', '웨이포인트와 길잡이 돌 목록');
    // The list keeps clear of the minimap column and its touch buttons (2026-11-22: on a phone held upright they
    // covered its top rows and took their taps, StoryScreen.ListArea).
    const drawn = await game.buttons();
    const column = drawn.filter(b => b.label === '지도' || b.label === '가방' || b.label === '나가기');
    const rows = drawn.filter(b => b.shown && (/길잡이 돌/.test(b.label) && b.label !== '길잡이 돌' || /^(새벽 마을|왕도 루미나)/.test(b.label)));
    const covered = rows.filter(r => column.some(c => r.rect[0] < c.rect[0] + c.rect[2] && c.rect[0] < r.rect[0] + r.rect[2] && r.rect[1] < c.rect[1] + c.rect[3] && c.rect[1] < r.rect[1] + r.rect[3]));
    check(rows.length > 0 && covered.length === 0, `${name}: 목록의 줄이 미니맵·[가방]·[나가기]에 가리지 않는다 (줄 ${rows.length}, 가린 줄 ${covered.map(r => r.label).join(', ') || '없음'})`);
    const away = drawn.find(b => /의 길잡이 돌$/.test(b.label) && b.enabled);
    check(!!away && await game.press(away.label), `${name}: 다른 길잡이 돌로 간다 (${away ? away.label : '단추 없음'})`);
    await game.wait(1200);
    const went = await game.ask('travel');
    // Beside another stone, not only away (2026-11-22: the row's command lost its stone on the way and, when the cut
    // number was an open place, took the player there instead, which passed as tiles moved).
    check(Math.hypot(went.x - touched.x, went.y - touched.y) > 20 && went.stoneNear >= 0 && went.stoneNear !== touched.stoneNear,
      `${name}: 길잡이 돌로 옮겼다 (${Math.round(Math.hypot(went.x - touched.x, went.y - touched.y))}칸, 곁의 돌 ${touched.stoneNear} → ${went.stoneNear})`);

    // The wandering merchant by a camp, and their shop: potions, the map scrap and the camp's biome's seeds.
    const wanderer = (await game.send('goto wanderer')).join(' ');
    await game.wait(1500);
    check(/^ok/.test(wanderer), `${name}: 떠돌이 상인 곁으로 간다 (${wanderer})`);
    await game.shot('travel-wanderer', '야영지의 떠돌이 상인(색 천막)');
    await bagTab(game, '떠돌이 상인');
    await game.press('사기');
    await game.wait(500);
    check((await game.find('사기', /^지도 조각/)).length > 0, `${name}: 떠돌이 상인이 지도 조각을 판다 (팔 것 ${(await game.ask('travel')).wandererShop}줄)`);
    await game.shot('travel-wanderer-shop', '떠돌이 상인의 [사기]');
    await game.send('give coin 200');
    await game.wait(500);
    await game.press('사기', '지도 조각');
    await game.wait(600);
    const bought = ((await game.inventory()).consumables || {}).map_scrap || 0;
    check(bought === 1, `${name}: 금화로 지도 조각을 산다 (${bought})`);
    await closeBag(game);
    await game.send('drink map_scrap');
    await game.wait(800);
    const read = await game.ask('texts');
    check(/지도 조각/.test(read.banner || ''), `${name}: 지도 조각을 읽으면 알림이 뜬다 (${read.banner})`);
    await game.shot('travel-map-scrap', '지도 조각을 읽은 뒤(알림 줄)');
    await game.context.close();
  }
}

// Rumours instead of arrows, and slow rest (2026-11-22, Docs/WorldRework.md 묶음 4c): the menu's two choices, a
// village child's rumour (a line and a faint ring on the map), the story's goal line past the first chapter saying only
// which way and in which biome, the old arrows back with the choice, and rest that waits eight seconds and heals
// slowly. Whether hunting by rumour feels like exploring is the person's.
async function guide(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 소문 안내와 느린 회복 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    await game.send('probe on');
    await menuPage(game, '설정');
    let labels = (await game.buttons()).map(b => b.label);
    check(labels.includes('길 안내: 소문') && labels.includes('쉴 때 회복: 느림'), `${name}: [설정]에 [길 안내: 소문]·[쉴 때 회복: 느림]이 기본 (${labels.filter(l => /길 안내|쉴 때/.test(l)).join(', ')})`);
    await game.shot('guide-settings', '설정의 [길 안내]·[쉴 때 회복]');
    await game.press('길 안내: 소문');
    check((await game.find('길 안내: 화살표')).length === 1, `${name}: [길 안내: 소문]을 누르면 화살표`);
    await game.press('길 안내: 화살표');
    check((await game.find('길 안내: 소문')).length === 1, `${name}: 다시 누르면 소문`);
    await game.startThroughMenu();
    await game.until(s => s.playing, 25000);
    await game.wait(1500);
    await game.send('monsters hold; still; probe on');

    // A rumour from the village child: a line in the talk and a faint ring on the map.
    await game.send('goto person mina');
    await game.wait(900);
    check(await game.press(/미나와 말하기/), `${name}: 아이 곁에서 [피난민 아이 미나와 말하기]`);
    await game.wait(500);
    for (let i = 0; i < 4 && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(300);
    const told = await game.ask('rumors');
    const text = await game.allText();
    check(told.heard.length >= 1 && /소문: 지도에 옅은 원/.test(text), `${name}: 아이가 소문을 들려준다 (들은 소문 ${told.heard.map(h => h.kind).join(', ')})`);
    await game.shot('guide-rumor', '아이가 들려준 소문(방향과 생물군계)');
    await game.press('닫기', undefined, { quiet: true });
    await game.wait(300);

    // Past the first chapter the story's goal line says which way and in which biome, not how far.
    await game.send('journey 5 taken');
    await game.wait(1500);
    const rumored = await game.ask('rumors');
    check(!rumored.firstChapter && rumored.leadsKnown !== 'Known' && !/\d+칸/.test(rumored.story), `${name}: 첫 장 뒤에는 거리 없이 방향만 (${rumored.leadsKnown}: ${rumored.story})`);
    await game.shot('guide-tracker', '소문 안내의 목표 목록(방향과 생물군계)');
    if (game.touch) await game.press('지도');
    else await game.page.keyboard.press('m');
    await game.wait(700);
    await game.shot('guide-map', '지도의 옅은 원(소문)과 아레나의 원');
    if (game.touch) await game.press('지도 닫기', undefined, { quiet: true }) || await game.press('지도', undefined, { quiet: true });
    else await game.page.keyboard.press('m');
    await game.wait(400);

    // The old arrows, as the menu's choice brings them back.
    await game.send('guidance arrow');
    await game.wait(1200);
    const arrows = await game.ask('rumors');
    check(/\d+칸/.test(arrows.story), `${name}: [길 안내: 화살표]면 방향과 거리 (${arrows.story})`);
    await game.shot('guide-arrow', '화살표 안내의 목표 목록(방향과 거리)');
    await game.send('guidance rumor');

    // Rest waits eight seconds and heals 1.5% a second; quick rest as before.
    await game.send('quickrest off; heal; hurt 40');
    await game.wait(300);
    const hurt = (await game.ask('rumors')).health;
    await game.wait(6000);
    const waited = (await game.ask('rumors')).health;
    await game.wait(5000);
    const rested = await game.ask('rumors');
    check(!rested.quickRest && waited <= hurt + 1 && rested.health > waited, `${name}: 느린 회복은 8초 기다린 뒤 조금씩 (${hurt.toFixed(0)} → 6초 ${waited.toFixed(0)} → 11초 ${rested.health.toFixed(0)} / ${rested.maxHealth.toFixed(0)})`);
    await game.send('quickrest on; heal; hurt 40');
    await game.wait(300);
    const quickHurt = (await game.ask('rumors')).health;
    await game.wait(9000);
    const quick = await game.ask('rumors');
    check(quick.quickRest && quick.health - quickHurt > rested.health - waited, `${name}: 빠른 회복(예전)은 더 빨리 (${quickHurt.toFixed(0)} → 9초 ${quick.health.toFixed(0)})`);
    await game.send('quickrest off');
    await game.context.close();
  }
}

// The trap rooms and the pacing director (2026-11-22, Docs/WorldRework.md 묶음 4b): a trap chest's [열기] shuts the room
// with grates (on the host and on the screen, with the banner), two bands come one after the other, and winning lifts
// the grates and the chest gives a tier higher; an ambush's dust in a narrow way and the band out of the walls; a raid's
// howl and the band running in; the rest set and kept. The thud of the grates, the howl and the rhythm over a long play
// are the person's.
async function pace(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 함정 방과 완급 감독 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    // Past level 3: the director leaves a new character alone.
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on; xp 3000');
    const traps = await game.ask('traps');
    check(traps.chests >= 4, `${name}: 함정 상자가 놓였다 (${traps.chests})`);

    // The trap chest: its own button springs the trap.
    const went = (await game.send('goto poi trap')).join(' ');
    await game.wait(1500);
    const ready = await game.ask('traps');
    check(/^ok/.test(went) && ready.phase === 'Ready' && ready.clientCanUse, `${name}: 함정 상자 곁으로 간다 (${went}, ${ready.phase}, 화면 열 수 있음 ${ready.clientCanUse})`);
    await game.shot('pace-trap-before', '함정 방의 상자(바닥의 함정 판)');
    const button = (await game.buttons()).find(b => /열기/.test(b.label));
    check(!!button && await game.press(button.label), `${name}: 함정 상자의 [열기]를 누른다 (${button ? button.label : '단추 없음'})`);
    await game.wait(900);
    const shut = await game.ask('traps');
    check(shut.phase !== 'Ready' && shut.inside && shut.doors > 0 && shut.grates === shut.doors && shut.clientGrates === shut.doors,
      `${name}: 창살이 내려와 방이 닫혔다 (${shut.phase}, 문 ${shut.doors}, 호스트 ${shut.grates}, 화면 ${shut.clientGrates}, 갇힘 ${shut.inside})`);
    check(shut.bannersShown >= 1 && !shut.clientCanUse && !shut.opened, `${name}: 알림 줄이 뜨고 상자는 아직 닫혀 있다 (알림 ${shut.bannersShown}, ${shut.tile})`);
    await game.shot('pace-trap-shut', '창살이 내려온 함정 방과 알림 줄');
    const first = await game.until(t => t.phase === 'Fighting' && t.wave === 1, 5000, () => game.ask('traps'));
    check(!!first && first.band >= 3, `${name}: 첫 무리가 온다 (${first ? first.band : 0}마리)`);
    await game.wait(300);
    await game.shot('pace-trap-wave1', '함정 방의 첫 무리(1/2)');
    await game.send('clear');
    const second = await game.until(t => t.phase === 'Fighting' && t.wave === 2, 6000, () => game.ask('traps'));
    check(!!second && second.band >= 3, `${name}: 두 번째 무리가 온다 (${second ? second.band : 0}마리)`);
    await game.wait(300);
    await game.shot('pace-trap-wave2', '함정 방의 마지막 무리(2/2)');
    await game.send('clear');
    const won = await game.until(t => t.phase === 'Won', 5000, () => game.ask('traps'));
    check(!!won && won.opened && won.tile === 'OpenChest' && won.grates === 0 && won.clientGrates === 0 && won.items >= ready.items + 2,
      `${name}: 이기면 창살이 올라가고 상자가 한 단계 위로 준다 (${won ? `${won.tile}, 창살 ${won.grates}/${won.clientGrates}, 장비 ${ready.items} → ${won.items}` : '끝나지 않음'})`);
    await game.wait(400);
    await game.shot('pace-trap-won', '함정을 이긴 뒤(열린 상자와 올라간 창살)');

    // An ambush in a narrow way: dust off the walls, then the band before and behind.
    // Not every narrow way has room for the band before and behind (the world is new each run), so up to six are tried.
    let narrow = '', calm = {}, ambush = '';
    for (let n = 0; n < 6 && !/^ok/.test(ambush); n++) {
      narrow = (await game.send(`clear; heal; goto narrow ${n}`)).join(' ');
      await game.wait(1500);
      calm = await game.ask('director');
      ambush = (await game.send('director ambush')).join(' ');
    }
    check(/goto narrow at/.test(narrow), `${name}: 좁은 길로 간다 (${narrow})`);
    check(calm.acts && !calm.leftAlone, `${name}: 감독이 이 자리에서 일한다 (${calm.state}, 긴장도 ${Math.round(calm.tension)})`);
    await game.wait(350);
    const dusty = await game.ask('director');
    check(/^ok/.test(ambush) && dusty.dustShown - calm.dustShown >= 2, `${name}: 매복 전에 앞뒤 벽에서 먼지가 떨어진다 (${ambush}, 먼지 ${dusty.dustShown - calm.dustShown})`);
    await game.shot('pace-ambush-dust', '매복 1초 전: 벽에서 떨어지는 먼지');
    await game.wait(1200);
    const ambushed = await game.ask('director');
    check(ambushed.chasing >= 4 && ambushed.ambushes >= 0, `${name}: 벽에서 무리가 나와 쫓는다 (${ambushed.chasing}마리)`);
    await game.shot('pace-ambush', '좁은 길의 매복(앞뒤에서)');

    // A raid in a wide room: a far howl, and the band running in.
    // A raid needs room out of sight to come from, so up to five plain rooms are tried.
    let before = {}, raid = '';
    for (let n = 0; n < 5 && !/^ok/.test(raid); n++) {
      await game.send(`clear; heal; goto room plain any ${n}`);
      await game.wait(1500);
      before = await game.ask('director');
      raid = (await game.send('director raid')).join(' ');
    }
    await game.wait(500);
    const howled = await game.ask('director');
    check(/^ok/.test(raid) && howled.howlsHeard > before.howlsHeard, `${name}: 습격 전에 멀리서 울음소리 (${raid}, 들은 것 ${howled.howlsHeard - before.howlsHeard})`);
    await game.shot('pace-raid-howl', '습격: 멀리서 울음소리(글자)');
    await game.send('monsters go');
    // It comes from out of sight, so it is waited for (up to ten seconds) rather than read once.
    const raided = (await game.until(d => d.chasing >= 4 || d.near >= 4, 10000, () => game.ask('director'))) || await game.ask('director');
    await game.shot('pace-raid', '습격: 몰려오는 무리');
    check(raided.chasing >= 4 || raided.near >= 4, `${name}: 습격한 무리가 쫓아온다 (${raided.chasing}마리, 12칸 안 ${raided.near})`);
    await game.send('monsters hold; clear; heal');

    // The rest: set, it holds and sends nothing.
    await game.send('director rest');
    await game.wait(2000);
    const rest = await game.ask('director');
    check(rest.state === 'Rest' && rest.restLeft > 30 && rest.hunters === 0, `${name}: 쉬기 (${rest.state}, 남은 ${Math.round(rest.restLeft)}초, 보낸 것 ${rest.hunters})`);
    await game.context.close();
  }
}

// A raid reaching the player (B5c, Docs/BiomeRework.md 4-5 휴대폰 습격이 늦게 닿음), on a PC and a phone held upright:
// the howl, and while the band is out of sight (held) a red dot on the screen's edge toward it; let go, it runs in, the
// dot goes once it is on the screen, and its first reaches the player 4~6 seconds after the howl (the host's clock).
// Whether the dot reads at a glance on a real phone, and how the rush feels, are the person's.
async function raids(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 습격이 닿는 시간과 화면 가장자리의 점 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    // Held from the start (a scene's monsters must not move before the shot), past the director's level, tough.
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on; xp 3000');
    // A raid needs room out of sight to come from, so up to six plain rooms are tried.
    let before = {}, raid = '', went = '';
    for (let n = 0; n < 6 && !/^ok/.test(raid); n++) {
      went = (await game.send(`clear; heal; goto room plain any ${n}`)).join(' ');
      await game.wait(1500);
      before = await game.ask('director');
      raid = (await game.send('director raid')).join(' ');
    }
    check(/^ok/.test(raid), `${name}: 넓은 방에서 습격이 온다 (${went}, ${raid})`);
    // The howl and the dot are short to come: polled, not read once.
    const pointed = await game.until(d => d.howlsHeard > before.howlsHeard && (d.raidDotsShown > before.raidDotsShown || d.raidsOnScreen > before.raidsOnScreen),
      4000, () => game.ask('director')) || await game.ask('director');
    const dot = pointed.raidDotsShown > before.raidDotsShown;
    check(pointed.howlsHeard > before.howlsHeard, `${name}: 멀리서 울음소리 (들은 것 ${pointed.howlsHeard - before.howlsHeard})`);
    // A phone held upright sees few tiles across: a raid 18~26 tiles off is always off its screen.
    if (name === 'phone') check(dot && pointed.raidDots >= 1, `${name}: 보이지 않는 습격 쪽 화면 가장자리에 붉은 점 (지금 ${pointed.raidDots}, 가리킨 습격 ${pointed.raidDotsShown - before.raidDotsShown})`);
    else check(dot || pointed.raidsOnScreen > before.raidsOnScreen, `${name}: 화면 밖 습격은 가장자리의 붉은 점, 화면 안이면 점 없음 (점 ${pointed.raidDots}, 화면 안 ${pointed.raidsOnScreen - before.raidsOnScreen})`);
    await game.shot('raids-dot', '습격: 울음소리와 화면 가장자리의 붉은 점(무리는 아직 화면 밖)');
    const reachesBefore = pointed.raidReaches;
    await game.send('monsters go');
    // Running in: the dot goes once the band is on the screen, and the first reaches the player.
    const seen = await game.until(d => d.raidsOnScreen > before.raidsOnScreen, 9000, () => game.ask('director'));
    check(!!seen, `${name}: 무리가 화면에 들어오면 점이 사라진다 (${seen ? `점 ${seen.raidDots}, 달려오는 것 ${seen.raiding}` : '들어오지 않음'})`);
    if (seen) await game.shot('raids-coming', '습격: 화면에 들어온 무리(점은 사라짐)');
    const reached = await game.until(d => d.raidReaches > reachesBefore, 9000, () => game.ask('director'));
    await game.send('monsters hold');
    check(!!reached && reached.raidReach >= 3.5 && reached.raidReach <= 6.5,
      `${name}: 울음소리에서 첫 닿음까지 4~6초 (${reached ? `${reached.raidReach.toFixed(1)}초` : '닿지 않음'})`);
    await game.shot('raids-reached', '습격: 플레이어에게 닿은 무리');
    await game.send('clear; heal');
    await game.context.close();
  }
}

// A dungeon (Docs/WorldRework.md 5단계, 묶음 5a), on a PC and a phone held upright: the gate room's own button (with a real
// click or tap) and the bar filling, the dark and the dungeon's name, the screen laying the same pocket as the host,
// the dungeon alone on the full map, a fight in its first room, a fall and getting up at its entrance, out by
// [던전 나가기] and again by the door of its entrance room, and the empty dungeon going back to rock. 묶음 5b: a run through
// it (a pack room, the map's marks, the master, the end chest by its own button, the clear card, the goals' ways). How
// going in feels (the dark, the sound) and how a run plays are the person's.
async function dungeon(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 던전 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on');
    const first = await game.ask('dungeon');
    check(first.gates >= 6 && first.slots === 4 && first.rows === first.height + 160,
      `${name}: 던전 문 ${first.gates}개, 주머니 칸 ${first.slots}, 줄 ${first.height} + ${first.rows - first.height}`);

    // The gate: its button over it, pressed for real; the bar fills and the dungeon is laid on the screen meanwhile.
    const went = (await game.send('goto gate')).join(' ');
    await game.wait(1500);
    const atGate = await game.ask('dungeon');
    check(/^ok/.test(went) && atGate.gateNear >= 0 && atGate.clientGateNear === atGate.gateNear, `${name}: 던전 문 위에 선다 (${went}, 문 ${atGate.gateNear}, 화면 ${atGate.clientGateNear})`);
    await game.shot('dungeon-gate', '던전 문(도리이 둘 사이)과 [들어가기] 단추');
    const enter = (await game.buttons()).find(b => /^\S.* 들어가기( \(|$)/.test(b.label));
    check(!!enter && await game.press(enter.label), `${name}: [${enter ? enter.label : '들어가기 단추 없음'}]를 누른다`);
    const gathering = await game.ask('dungeon');
    check(gathering.charging || gathering.inPocket, `${name}: 들어가기를 모은다 (화면 ${Math.round(gathering.clientCharge * 100)}%)`);
    await game.shot('dungeon-entering', '들어가는 중(발밑 막대)');
    const inside = await game.until(d => d.inPocket && d.clientInPocket, 5000, () => game.ask('dungeon'));
    check(!!inside && inside.slot >= 0 && inside.clientSlot === inside.slot && inside.pocketSame && inside.atEntrance,
      `${name}: 던전 입구에 들어왔다 (칸 ${inside ? inside.slot : '-'}, 화면 ${inside ? inside.clientSlot : '-'}, 주머니가 호스트와 같다 ${inside ? inside.pocketSame : '-'})`);
    check(!!inside && inside.cards >= 1 && inside.cardShowing && inside.dungeons.length > 0 && inside.cardName === inside.dungeons[0].name && !!inside.run && /^Lv \d+~\d+ /.test(inside.run.cardLine),
      `${name}: 던전 이름이 크게 뜨고 들판과 같은 레벨 구간을 말한다 (${inside ? `${inside.cardName} · ${inside.run ? inside.run.cardLine : '-'}` : ''}, ${inside && inside.run ? inside.run.letters : '-'})`);
    await game.wait(300);
    await game.shot('dungeon-inside', '던전 입구 방(이름 띠, 횃불, 나가는 문)');

    // The full map: the dungeon alone.
    await game.press('지도');
    await game.wait(600);
    const mapped = await game.ask('dungeon');
    check(mapped.mapOpen, `${name}: 던전 안에서 지도를 연다`);
    await game.shot('dungeon-map', '던전 안의 전체 지도(그 던전만)');
    await game.press('지도 닫기');
    await game.wait(400);

    // A fight in its first room: a slime let go beside the player.
    await game.send('spawn slime 3 0; monsters go; attack on');
    await game.wait(2500);
    await game.shot('dungeon-fight', '던전 안의 한 방 싸움');
    await game.send('attack off; clear; monsters hold; heal');

    // A fall: up again at the entrance.
    await game.send('goto far');
    await game.wait(800);
    await game.send('dungeon die');
    const rose = await game.until(d => !d.dead && d.inPocket, 9000, () => game.ask('dungeon'));
    check(!!rose && rose.atEntrance, `${name}: 쓰러지면 던전 입구에서 다시 일어난다 (${rose ? `입구 ${rose.atEntrance}` : '일어나지 않음'})`);
    await game.shot('dungeon-rose', '쓰러진 뒤 던전 입구에서 일어남');

    // Out by [던전 나가기] (from anywhere, three seconds).
    const menu = (await game.buttons()).find(b => b.label === '던전 나가기');
    check(!!menu && await game.press('던전 나가기'), `${name}: [던전 나가기]를 누른다`);
    const out = await game.until(d => !d.inPocket && !d.clientInPocket, 6000, () => game.ask('dungeon'));
    check(!!out && out.nearestGateDistance < 1.5, `${name}: 던전 문 앞으로 나왔다 (${out ? `문까지 ${out.nearestGateDistance.toFixed(1)}칸` : '나오지 않음'})`);
    await game.wait(400);
    await game.shot('dungeon-out', '나온 뒤의 던전 문');

    // In again (the same dungeon while it stands), and out by the door of the entrance room.
    await game.press(/^\S.* 들어가기( \(|$)/);
    const again = await game.until(d => d.inPocket && d.clientInPocket, 5000, () => game.ask('dungeon'));
    check(!!again && again.slot === inside.slot && again.dungeons.length === 1 && again.dungeons[0].serial === 0,
      `${name}: 다시 들어가면 서 있는 같은 던전이다 (칸 ${again ? again.slot : '-'})`);
    await game.send('goto exit');
    await game.wait(900);
    const door = await game.ask('dungeon');
    check(door.exitNear, `${name}: 입구 방의 나가는 문 위에 선다`);
    await game.shot('dungeon-door', '나가는 문 위(문 위의 [던전 나가기])');
    const doorButton = (await game.buttons()).find(b => /던전 나가기/.test(b.label) && b.label !== '던전 나가기' || /던전 나가기/.test(b.label) && game.touch);
    check(!!doorButton && await game.press(doorButton.label), `${name}: 문 위의 [${doorButton ? doorButton.label : '단추 없음'}]를 누른다`);
    const left = await game.until(d => !d.inPocket, 5000, () => game.ask('dungeon'));
    check(!!left, `${name}: 문으로 나왔다`);

    // 묶음 5b: a run through it. In again; a pack room's pack standing (held), the map with the rooms' marks, each pack
    // room felled at once, the master in its room (its bar and name), down, the end chest's own button pressed for real,
    // the clear card, and the goals' ways from the gate rather than the pocket. The door out leaves the player before
    // the gate, not on it, so back onto the gate first for its button.
    await game.send('goto gate');
    await game.wait(1200);
    await game.press(/^\S.* 들어가기( \(|$)/);
    const back = await game.until(d => d.inPocket && d.clientInPocket && d.run, 5000, () => game.ask('dungeon'));
    check(!!back && back.run.id.length > 0 && /^E.*BX/.test(back.run.letters) && back.run.packs >= 3,
      `${name}: 던전의 방 (${back ? `${back.run.id}: ${back.run.letters}, 무리 방 ${back.run.packs}` : '없음'})`);
    check(!!back && (back.run.goalWay === '' || !/[0-9]{3,}칸/.test(back.run.goalWay) || /던전 문에서/.test(back.run.goalWay)),
      `${name}: 던전 안의 목표 길은 문 자리에서 잰다 (${back ? back.run.goalWay || '목표 줄 없음' : '-'})`);
    await game.send('goto droom C');
    await game.wait(1500);
    const pack = await game.ask('dungeon');
    check(pack.run && pack.run.room === 'C' && pack.run.enemiesHere >= 4 && pack.run.clientEnemiesHere >= 4,
      `${name}: 무리 방에 무리가 서 있다 (호스트 ${pack.run ? pack.run.enemiesHere : '-'}, 화면 ${pack.run ? pack.run.clientEnemiesHere : '-'})`);
    await game.shot('dungeon-pack', '던전의 무리 방(조각, 무리)');
    await game.press('지도');
    await game.wait(600);
    await game.shot('dungeon-run-map', '던전 안의 지도(남은 무리, 주인, 상자, 모닥불)');
    await game.press('지도 닫기');
    await game.wait(300);
    const letters = (back && back.run ? back.run.letters : '').split('');
    const seen = {};
    for (const letter of letters) {
      seen[letter] = (seen[letter] || 0) + 1;
      if (!'CKLM'.includes(letter)) continue;
      await game.send(`goto droom ${letter} ${seen[letter] - 1}`);
      await game.wait(700);
      await game.send('dungeon kill');
      await game.wait(500);
    }
    const felled = await game.ask('dungeon');
    check(felled.run && felled.run.cleared === felled.run.packs - 1 && (!/K/.test(felled.run.letters) || felled.run.keyTaken),
      `${name}: 주인 방 말고 다 비웠다 (${felled.run ? `${felled.run.cleared}/${felled.run.packs}, 열쇠 ${felled.run.keyTaken}` : '-'})`);
    await game.send('goto droom B; heal');
    await game.wait(1800);
    const boss = await game.ask('dungeon');
    check(boss.run && boss.run.room === 'B' && boss.run.master.length > 0 && boss.run.masterMax > 0 && (/대장/.test(boss.run.master) || /어미/.test(boss.run.master)),
      `${name}: 보스 방에 던전의 주인 (${boss.run ? `${boss.run.master}, 생명력 ${Math.round(boss.run.masterMax)}` : '-'})`);
    await game.shot('dungeon-boss', '보스 방(아레나 무늬, 주인의 이름표와 막대)');
    await game.send('dungeon kill');
    // Until its card says so too: on a phone the flag reached the screen a frame before the card did (2026-11-24).
    const down = await game.until(d => d.run && d.run.bossDown && (d.run.clientFlags & 16) !== 0 && /쓰러뜨렸다/.test(d.cardName), 6000, () => game.ask('dungeon'))
      || await game.ask('dungeon');
    check(!!down && !!down.run && down.run.bossDown && /쓰러뜨렸다/.test(down.cardName), `${name}: 주인이 쓰러지고 끝 방이 열린다 (${down ? down.cardName : '그대로'})`);
    await game.send('goto chest; heal');
    await game.wait(900);
    const atChest = await game.ask('dungeon');
    check(atChest.run && atChest.run.thing >= 0 && atChest.run.clientThing === atChest.run.thing, `${name}: 보상 상자 곁 (${atChest.run ? atChest.run.thing : '-'})`);
    await game.shot('dungeon-chest', '끝 방의 보상 상자와 [보상 상자 열기]');
    const chestButton = (await game.buttons()).find(b => /보상 상자 열기/.test(b.label));
    check(!!chestButton && await game.press(chestButton.label), `${name}: [${chestButton ? chestButton.label : '보상 상자 단추 없음'}]를 누른다`);
    const cleared = await game.until(d => d.run && d.run.clientState === 'Done' && d.run.clearsShown >= 1, 4000, () => game.ask('dungeon'));
    check(!!cleared && cleared.run.chestTile === 'OpenChest' && /완주/.test(cleared.cardName) && cleared.run.items > atChest.run.items,
      `${name}: 완주 (${cleared ? `${cleared.cardName} · ${cleared.run.cardLine}, 장비 ${atChest.run.items} → ${cleared.run.items}` : '끝나지 않음'})`);
    await game.wait(300);
    await game.shot('dungeon-clear', '완주 띠와 열린 상자');
    await game.send('goto exit 1');
    await game.wait(900);
    const endDoor = (await game.buttons()).find(b => /던전 나가기/.test(b.label) && b.label !== '던전 나가기' || /던전 나가기/.test(b.label) && game.touch);
    check(!!endDoor && await game.press(endDoor.label), `${name}: 끝 방의 문으로 나간다`);
    await game.until(d => !d.inPocket, 5000, () => game.ask('dungeon'));

    // Nobody in it: back to rock (now, rather than after a minute), on the screen too.
    const closed = (await game.send('dungeon close')).join(' ');
    await game.wait(800);
    const rock = await game.ask('dungeon');
    check(/ok dungeon close 1/.test(closed) && rock.dungeons.length === 0 && rock.pocketSame, `${name}: 빈 던전이 바위로 돌아간다 (${closed}, 화면도 같다 ${rock.pocketSame})`);
    await game.context.close();
  }
}

// ---------------------------------------------------------------- UI 개편 U0·U1 (Docs/UiRework.md)
// The new skin on the screens there are (bag, talk, waypoints, map, menus) on a PC, a phone held upright, a small phone
// held sideways and a phone whose pixel ratio is not whole (2.625), and the four overlap bugs of the 2026-11-22 audit:
// the "획득" lines over the bag and the goal list, the roll's description under the quick slots, two world buttons on
// one spot, and the goal list pushing the boss bar over the player on a phone held upright.
const overlaps = (a, b) => a && b && a[2] > 0 && b[2] > 0 && a[0] < b[0] + b[2] && b[0] < a[0] + a[2] && a[1] < b[1] + b[3] && b[1] < a[1] + a[3];

async function ui(browser) {
  const profiles = [
    Profiles.pc,
    Profiles.phone,
    Profiles['phone-wide-small'],
    { name: 'phone-frac', touch: true, context: { viewport: { width: 390, height: 844 }, deviceScaleFactor: 2.625, isMobile: true, hasTouch: true } },
  ];
  for (const profile of profiles) {
    const { width, height } = profile.context.viewport;
    note(`\n## UI 개편 ${profile.name} ${width}×${height}\n`);
    const game = await open(browser, run, profile, url);
    await game.shot('ui-menu', '시작 화면');
    await menuPage(game, '설정');
    await game.wait(300);
    const motion = (await game.buttons()).find(b => /^움직임: /.test(b.label));
    check(!!motion, `설정에 [움직임] (${motion ? motion.label : '없음'})`);
    const back = (await game.buttons()).find(b => b.label === '뒤로');
    check(!!back && back.rect[1] < 60 + (height - Math.min(520, height - 20)) / 2, `[뒤로]가 창 머리 띠 안에 (${back ? back.rect.map(Math.round).join(',') : '없음'})`);
    await game.shot('ui-settings', '설정(돌판 창, 머리 띠, [뒤로])');
    await game.toWorldList();
    await game.shot('ui-play', '월드 목록(주 동작 [혼자 하기])');
    await game.startSolo();
    await game.wait(1200);
    // A touch on the screen makes it a touch screen (sticks, the [가방] button, 40-point world buttons).
    if (game.touch) await game.page.touchscreen.tap(width / 2, height / 3);
    await game.wait(400);
    let s = await game.state();
    if (game.touch) check(s.touch, '터치 화면이 된다');
    check(s.ui && s.ui.dots === Math.max(1, Math.round(2 * s.ui.scale)), `틀의 픽셀은 기기 픽셀의 정수 배 (배율 ${s.ui && s.ui.scale}, 픽셀 ${s.ui && s.ui.dots})`);
    check(s.ui && s.ui.motion === 'normal', `움직임은 처음에 보통 (${s.ui && s.ui.motion})`);

    // U0 1: the "획득" lines never over the bag nor over the goal list.
    await game.send('drop item iron_sword; drop item iron_helmet; drop rune; drop potion healing_potion; drop material stone');
    await game.wait(1500);
    s = await game.state();
    check(s.ui.acquired[2] === 0 || s.ui.acquired[1] >= s.ui.leftBottom - 0.5, `획득 줄이 목표 목록 아래에서 멈춘다 (줄 위 ${Math.round(s.ui.acquired[1])}, 목록 아래 ${Math.round(s.ui.leftBottom)})`);
    await game.shot('ui-acquired', '획득 줄(목표 목록과 겹치지 않음)');
    await bagTab(game, '장비');
    await game.wait(400);
    s = await game.state();
    check(s.bag && !overlaps(s.ui.acquired, s.ui.bag), `가방이 열린 동안 획득 줄이 가방 위에 그려지지 않는다 (줄 ${s.ui.acquired.map(Math.round).join(',')}, 가방 ${s.ui.bag.map(Math.round).join(',')})`);
    const close = (await game.buttons()).find(b => b.label === '창 닫기');
    check(!!close && close.rect[0] + close.rect[2] > s.ui.bag[0] + s.ui.bag[2] - 60 && close.rect[1] < s.ui.bag[1] + 60, `가방 머리 오른쪽 위에 닫기 단추 (${close ? close.rect.map(Math.round).join(',') : '없음'})`);
    await game.shot('ui-bag', '가방(가죽 머리 띠, 금화, 아이콘 탭, 희귀도 칸)');
    await pick(game, /철 검/);
    await game.shot('ui-bag-picked', '고른 장비의 안쪽 칸, [장착] 금색·[버리기] 붉은 테');
    for (const [tab, caption] of [['스킬', '성장 머리(밤하늘)'], ['특성', '성장 머리(밤하늘)'], ['일지', '기록 머리(양피지)']]) {
      await bagTab(game, tab);
      await game.wait(300);
      await game.shot(`ui-bag-${tab}`, `가방 [${tab}]: ${caption}`);
    }
    check(await game.press('창 닫기'), '[창 닫기]를 누른다');
    await game.wait(400);
    check(!(await game.state()).bag, '닫기 단추로 창이 닫힌다');

    // U0 3: two world buttons on one spot (a machine before a person).
    // Still first: the person snaps home, then the player goes beside them (the other way round she had walked off).
    await game.send('still');
    await game.wait(600);
    await game.send('goto person mina');
    await game.wait(900);
    await game.send('build Drill 0 -1 3; face 0 -1');
    await game.wait(900);
    const world = await game.buttons();
    const off = world.find(b => /^(끄기|켜기)/.test(b.label));
    const talk = world.find(b => /와 말하기|과 말하기/.test(b.label));
    check(!!off && !!talk && !overlaps(off.rect, talk.rect), `기계 단추와 말하기 단추가 겹치지 않는다 (${off ? off.label : '-'} ${off ? off.rect.map(Math.round).join(',') : ''} / ${talk ? talk.label : '-'} ${talk ? talk.rect.map(Math.round).join(',') : ''})`);
    if (game.touch) check(!!talk && talk.rect[3] >= 40 - 0.5, `휴대폰의 월드 단추는 40점 (${talk ? Math.round(talk.rect[3]) : '-'})`);
    await game.shot('ui-world-buttons', '기계와 사람이 함께 있을 때의 월드 단추');

    // The talk: the speaker's band.
    check(await game.press(/미나와 말하기/), '[피난민 아이 미나와 말하기]');
    await game.wait(500);
    await game.shot('ui-talk', '대화(인물 색 머리 띠, 이름)');
    for (let i = 0; i < 6 && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(200);
    await game.press('닫기', undefined, { quiet: true });
    await game.send('clear');

    // The waypoint list: parchment head; a tap outside closes it.
    await game.send('goto place dawn_village');
    await game.wait(600);
    await game.send('goto 0 2');
    await game.wait(900);
    if (await game.press('웨이포인트', undefined, { quiet: true })) {
      await game.wait(500);
      const rows = (await game.buttons()).filter(b => b.label === '창 닫기');
      check(rows.length > 0, '웨이포인트 목록 머리에 닫기 단추');
      await game.shot('ui-waypoints', '웨이포인트 목록(양피지 머리 띠)');
      const box = await game.canvas();
      await game.tapAt(box.left + 6, box.top + box.height - 6);
      await game.wait(400);
      check(!(await game.buttons()).some(b => b.label === '가 본 곳으로 간다' || (b.row || '').startsWith('가 본 곳')) && !(await game.find('창 닫기')).length,
        '목록 바깥을 누르면 닫힌다');
    } else {
      note('- 웨이포인트 단추를 찾지 못해 목록 사진은 건너뛴다');
    }

    // The map: a full screen over the world darkened, its key whole.
    if (game.touch) await game.press('지도');
    else await game.page.keyboard.press('m');
    await game.wait(600);
    check((await game.state()).map, '지도가 열린다');
    await game.shot('ui-map', '전체 지도(어두운 세계 위, 양피지 머리 띠, 범례 전부)');
    await game.press('지도 닫기');
    await game.wait(400);

    // U0 2 (PC): the roll's description over the quick slots.
    if (!game.touch) {
      const roll = (await game.buttons()).find(b => b.label === 'roll');
      if (roll) {
        await game.page.mouse.move(roll.cx, roll.cy);
        await game.wait(400);
        await game.shot('ui-roll-card', '구르기 설명 카드(퀵슬롯 위에)');
        await game.page.mouse.move(10, 10);
      }
    }

    // U0 4: a boss fight. The goal list folds on a phone held upright; the boss bar stays clear of the player.
    await game.send('equip void_sword void_helmet void_armor void_boots; goto boss cave_warden');
    await game.wait(3000);
    s = await game.state();
    const bar = s.ui.bossBar, me = s.ui.player;
    check(bar[2] > 0, `보스 막대가 보인다 (${bar.map(Math.round).join(',')})`);
    check(bar[2] > 0 && bar[1] + bar[3] < me[1] - 20, `보스 막대가 플레이어 머리 위를 덮지 않는다 (막대 아래 ${Math.round(bar[1] + bar[3])}, 플레이어 ${Math.round(me[1])})`);
    if (height > width) check(s.ui.folded, '세로 휴대폰에서 목표 목록이 한 줄로 접힌다');
    await game.shot('ui-boss', '보스전(접힌 목표 목록과 보스 막대)');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 화면 나누기 (Docs/UiRework.md U2, 2026-11-22)
// The screen manager: the bag, skills, passives, character, journal and map each their own window, one at a time. On a
// PC their keys (Tab K P U J M) open them and close them again, Esc closes one, a tab of the group switches; G meets
// what is in reach (talks next to a person, opens the bag's crafting next to a workbench, switches a machine). On a
// phone held upright and a small one on its side, the [메뉴] hub under the minimap opens each as a full sheet, which its
// head's close button shuts.
async function screens(browser) {
  const names = ['가방', '스킬', '특성', '캐릭터', '일지', '지도'];
  const closeOf = name => (name === '지도' ? '지도 닫기' : '창 닫기');
  {
    note('\n## 화면 나누기 PC 1280×720 (U2)\n');
    const game = await open(browser, run, Profiles.pc, url);
    check(await game.startSolo(), '혼자 하기가 시작된다');
    await game.wait(1500);
    await game.send('xp 400');
    await game.wait(800);
    for (const name of names) {
      const key = ScreenKeys[name];
      await game.page.keyboard.press(key);
      const opened = await game.until(s => s.window === name, 3000);
      const s = opened || (await game.state());
      check(!!opened, `${key} 키로 [${name}]이 열린다 (${s.window || '없음'})`);
      check(s.map === (name === '지도') && s.bag === (name !== '지도'), `한 번에 하나: [${name}]만 (지도 ${s.map}, 가방 종류 ${s.bag})`);
      if (name !== '가방') check(s.ui.window[2] >= 700 && s.ui.window[3] >= 680, `[${name}]은 전체 화면 창 (${s.ui.window.map(Math.round).join(',')})`);
      const labels = (await game.buttons()).map(b => b.label);
      check(labels.includes(closeOf(name)), `[${name}] 머리에 [${closeOf(name)}]`);
      const group = Object.keys(ScreenGroups).filter(n => ScreenGroups[n] === ScreenGroups[name] && n !== '가방');
      if (name !== '가방') check(group.every(n => labels.includes(n)), `[${name}]에 묶음의 탭 (${group.join('·')})`);
      check(!labels.some(l => /^(skill|quick|potion)/.test(l)) || name === '가방', `[${name}] 아래의 스킬 칸·퀵슬롯은 그리지 않는다`);
      check((await game.allText()).includes(`(${key === 'Tab' ? 'Tab' : key.toUpperCase()})`), `PC에서 머리에 키 (${key})`);
      await game.shot(`screens-pc-${name}`, `[${name}] (${key})`);
      await game.page.keyboard.press(key);
      check(!!(await game.until(t => t.window === '', 3000)), `${key}를 다시 누르면 [${name}]이 닫힌다`);
    }
    // One at a time: a key of another screen switches; a tab of the group switches within it.
    await game.page.keyboard.press('k');
    await game.until(t => t.window === '스킬', 3000);
    await game.page.keyboard.press('Tab');
    check(!!(await game.until(t => t.window === '가방', 3000)), '[스킬]이 열린 채 Tab을 누르면 가방으로 바뀐다(하나만)');
    await game.page.keyboard.press('j');
    await game.until(t => t.window === '일지', 3000);
    check(await game.press('지도') && !!(await game.until(t => t.window === '지도' && t.map, 3000)), '[일지]의 [지도] 탭으로 지도');
    check(await game.press('일지') && !!(await game.until(t => t.window === '일지', 3000)), '지도의 [일지] 탭으로 일지');
    await game.shot('screens-pc-records-tabs', '기록 묶음의 탭');
    // The world takes no input under a full screen: holding D does not walk.
    await game.page.keyboard.press('k');
    await game.until(t => t.window === '스킬', 3000);
    await game.send('clear');
    const before = await game.state();
    await game.page.keyboard.down('d');
    await game.wait(700);
    await game.page.keyboard.up('d');
    const after = await game.state();
    check(Math.abs(after.x - before.x) < 0.05, `전체 화면이 열린 동안 걷지 않는다 (x ${before.x.toFixed(2)} → ${after.x.toFixed(2)})`);
    // Esc closes the screen and does not leave the game.
    await game.page.keyboard.press('Escape');
    const shut = await game.until(t => t.window === '', 3000);
    check(!!shut && shut.playing, 'Esc는 열린 화면을 닫고 게임은 그대로');

    // G next to a person talks; Esc then closes the talk, not the game.
    await game.send('still');
    await game.wait(600);
    await game.send('goto person mina');
    await game.wait(900);
    let s = await game.state();
    check(s.meet === 'Person', `사람 곁에서 G는 말하기 (${s.meet})`);
    const talk = (await game.buttons()).find(b => /와 말하기|과 말하기/.test(b.label));
    check(!!talk && /\(G\)$/.test(talk.label), `말하기 단추에 (G) (${talk ? talk.label : '없음'})`);
    await game.page.keyboard.press('g');
    check(!!(await game.until(t => t.talking, 3000)), 'G로 미나와 말한다');
    await game.shot('screens-pc-g-talk', 'G로 연 대화');
    await game.page.keyboard.press('Escape');
    const quiet = await game.until(t => !t.talking, 3000);
    check(!!quiet && quiet.playing, 'Esc는 대화를 닫고 게임은 그대로');

    // G next to a workbench opens its station window (U3); by an anvil the anvil's window; a machine ahead is switched first.
    // Open floor outside the places: "goto biome Cave" lands on the first village's waypoint, and an open
    // waypoint in reach (1.6 tiles) is met before a workbench.
    await game.send('goto wild');
    await game.wait(1200);
    await clearRoom(game, 3, 2);
    await game.send('build Workbench -1 0; face 1 0');
    await game.wait(700);
    s = await game.state();
    check(s.meet === 'Station', `작업대 곁에서 G는 작업대 열기 (${s.meet})`);
    const benchButton = (await game.buttons()).find(b => /^작업대 열기/.test(b.label));
    check(!!benchButton && /\(G\)$/.test(benchButton.label), `작업대 위에 [작업대 열기 (G)] (${benchButton ? benchButton.label : '없음'})`);
    await game.page.keyboard.press('g');
    const bench = await game.until(t => t.window === '작업대', 3000);
    check(!!bench, `G로 작업대 창이 열린다(U3) (${bench ? bench.window : '닫힘'})`);
    await game.shot('screens-pc-g-workbench', 'G로 연 작업대 창');
    await game.page.keyboard.press('Escape');
    await game.until(t => t.window === '', 3000);
    await game.send('build Anvil 0 1');
    await game.wait(600);
    s = await game.state();
    check(s.meet === 'Anvil', `모루 곁에서 G는 모루 창 (${s.meet})`);
    await game.page.keyboard.press('g');
    const anvil = await game.until(t => t.window === '모루', 3000);
    check(!!anvil, `G로 모루 창이 열린다(U3) (${anvil ? anvil.window : '닫힘'})`);
    await game.page.keyboard.press('Escape');
    await game.until(t => t.window === '', 3000);
    await game.send('build Drill 0 -1 3; face 0 -1');
    await game.wait(800);
    s = await game.state();
    check(s.meet === 'Machine', `기계를 마주 보면 G는 기계가 먼저 (${s.meet})`);
    const off = (await game.buttons()).find(b => /^끄기/.test(b.label));
    check(!!off && /\(G\)$/.test(off.label), `[끄기 (G)]가 그대로 (${off ? off.label : '없음'})`);
    await game.page.keyboard.press('g');
    await game.wait(600);
    check(((await game.look(0, -1)).machine || {}).enabled === false, 'G로 기계가 꺼진다');
    await game.context.close();
  }

  for (const profileName of ['phone-small', 'phone-wide-small']) {
    const profile = Profiles[profileName];
    const { width, height } = profile.context.viewport;
    note(`\n## 화면 나누기 ${profileName} ${width}×${height} (U2, [메뉴] 허브)\n`);
    const game = await open(browser, run, profile, url);
    check(await game.startThroughMenu(), '[게임 시작] → 캐릭터 → 월드 → [혼자 하기]를 탭한다');
    check(!!(await game.until(t => t.playing, 25000)), '탭으로 게임이 시작된다');
    await game.page.touchscreen.tap(width / 2, height / 3);
    await game.wait(800);
    await game.send('xp 400');
    await game.wait(800);
    const labels = (await game.buttons()).map(b => b.label);
    check(labels.includes('가방') && labels.includes('메뉴') && !labels.includes('나가기'), `미니맵 아래 [가방][메뉴] (${labels.filter(l => l === '가방' || l === '메뉴' || l === '나가기').join(', ')})`);
    check(await game.press('메뉴') && !!(await game.until(t => t.hub, 2000)), '[메뉴]를 탭하면 허브가 열린다');
    const hub = (await game.buttons()).filter(b => b.row === '메뉴' && b.shown);
    const hubNames = hub.map(b => b.label);
    check(names.every(n => hubNames.includes(n)) && hubNames.includes('나가기'), `허브에 가방·스킬·특성·캐릭터·일지·지도·나가기 (${hubNames.join(', ')})`);
    const small = hub.filter(b => b.rect[3] < 40 - 0.5 || b.rect[0] < 0 || b.rect[1] < 0 || b.rect[0] + b.rect[2] > width + 0.5 || b.rect[1] + b.rect[3] > height + 0.5);
    check(small.length === 0, `허브 단추는 40점 이상이고 화면 안 (${small.map(b => b.label).join(', ') || '모두'})`);
    await game.shot('screens-hub', '[메뉴] 허브');
    check(await game.press('메뉴') && !!(await game.until(t => !t.hub, 2000)), '[메뉴]를 다시 탭하면 허브가 닫힌다');
    for (const name of names) {
      await game.press('메뉴');
      await game.until(t => t.hub, 2000);
      await game.press(name, '메뉴');
      const opened = await game.until(t => t.window === name, 3000);
      const s = opened || (await game.state());
      check(!!opened && !s.hub, `허브의 [${name}]으로 화면이 열리고 허브는 닫힌다 (${s.window || '없음'})`);
      if (name !== '가방') {
        const w = s.ui.window;
        check(w[0] <= 5 && w[1] <= 5 && w[0] + w[2] >= width - 5 && w[1] + w[3] >= height - 5, `[${name}]은 화면 전체 시트 (${w.map(Math.round).join(',')})`);
      }
      const shown = (await game.buttons()).filter(b => b.shown);
      const outside = shown.filter(b => b.rect[0] < -0.5 || b.rect[0] + b.rect[2] > width + 0.5);
      check(outside.length === 0, `[${name}]의 단추가 옆으로 넘치지 않는다 (${outside.map(b => b.label).slice(0, 4).join(', ') || '모두 안'})`);
      await game.shot(`screens-${name}`, `허브로 연 [${name}]`);
      check(await game.press(closeOf(name)), `[${name}] 머리의 [${closeOf(name)}]를 탭한다`);
      check(!!(await game.until(t => t.window === '', 3000)), `[${name}]이 닫힌다`);
    }
    // Within a group, its tabs switch.
    await game.press('메뉴');
    await game.until(t => t.hub, 2000);
    await game.press('스킬', '메뉴');
    await game.until(t => t.window === '스킬', 3000);
    check(await game.press('특성') && !!(await game.until(t => t.window === '특성', 3000)), '[스킬] 화면의 [특성] 탭으로 특성');
    await game.shot('screens-passives-tab', '탭으로 바꾼 [특성](별하늘)');
    await game.press('창 닫기');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 만남 화면 (Docs/UiRework.md U3)
// The talk box (portrait, the speaker's band and hearts, the words, G·Space·Enter·a tap·[다음] going on, the answers),
// a stall keeper's talk and her shop (사기·팔기·선물·부탁), the chest, the workbench and the anvil windows; on a PC, a
// small phone held upright and a small phone held sideways. Photos of each.
const inScreen = (r, w, h) => r && r[2] > 0 && r[0] >= -0.5 && r[1] >= -0.5 && r[0] + r[2] <= w + 0.5 && r[1] + r[3] <= h + 0.5;
const overlapping = (a, b) => a && b && a[0] < b[0] + b[2] && b[0] < a[0] + a[2] && a[1] < b[1] + b[3] && b[1] < a[1] + a[3];

async function encounter(browser) {
  {
    note('\n## 만남 화면 PC 1280×720 (U3)\n');
    const game = await open(browser, run, Profiles.pc, url);
    check(await game.startSolo(), '혼자 하기가 시작된다');
    await game.wait(1500);
    await game.send('still');
    await game.wait(600);
    // The chief's talk: five lines, his portrait, his band.
    await game.send('goto person chief');
    await game.wait(900);
    let s = await game.state();
    check(s.meet === 'Person', `촌장 곁에서 G는 말하기 (${s.meet})`);
    await game.page.keyboard.press('g');
    s = (await game.until(t => t.talking, 3000)) || (await game.state());
    check(s.talking && /^chief:/.test(s.portrait), `G로 촌장과 말하고 대화 상자에 그의 초상 (${s.portrait || '없음'})`);
    check(!s.talkTyping, '시험에서는 대사가 바로 다 나온다(타자 효과는 시험과 "움직임: 줄이기"에서 끈다)');
    check(inScreen(s.ui.talk, 1280, 720), `대화 상자가 화면 안 (${(s.ui.talk || []).map(Math.round).join(',')})`);
    check(!(await game.buttons()).some(b => /^(skill|quick|potion)/.test(b.label)), '대화 동안 스킬 칸·퀵슬롯은 그리지 않는다');
    await game.shot('encounter-talk', '촌장과의 대화(초상·인물 색 띠·대사)');
    // Going on: Space, Enter, a click on the words, [다음].
    const lines = [s.talkLine];
    await game.page.keyboard.press('Space');
    await game.wait(400);
    lines.push((await game.state()).talkLine);
    await game.page.keyboard.press('Enter');
    await game.wait(400);
    lines.push((await game.state()).talkLine);
    // The face follows the line's mood (story.csv "[슬픔] ...", 2026-11-30): the third line, a home lost, is sad,
    // and the bracket is not shown.
    s = await game.state();
    check(s.portrait === 'chief:Sad', `"집을 잃었다" 줄에서 촌장은 슬픈 얼굴 (${s.portrait})`);
    check(!/\[(보통|기쁨|놀람|화남|슬픔|생각)\]/.test(await game.allText()), '표정 표시([슬픔])는 대사에 보이지 않는다');
    await game.shot('encounter-talk-sad', '촌장의 슬픈 얼굴(표정 표시대로)');
    await game.press('대화 넘기기');
    lines.push((await game.state()).talkLine);
    check(new Set(lines).size === 4, `Space·Enter·대사 누르기가 다음 줄로 넘긴다 (${lines.join(' → ')})`);
    for (let i = 0; i < 8 && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(200);
    await game.shot('encounter-talk-last', '마지막 줄의 [알겠다]');
    check(await game.press('알겠다'), '마지막 줄에서 [알겠다]');
    s = (await game.until(t => t.journeyTaken && !t.talking, 3000)) || (await game.state());
    check(s.journeyTaken && !s.talking, '[알겠다]로 단계를 받고 대화가 닫힌다');
    // A question: the queen at step 9 asks; her answers come under her words.
    await game.send('journey 9; goto person queen');
    await game.wait(1200);
    await game.press(/여왕 세라핀과 말하기/);
    for (let i = 0; i < 12 && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(200);
    s = await game.state();
    check(/^queen:/.test(s.portrait), `여왕의 초상 (${s.portrait})`);
    await game.shot('encounter-talk-choice', '여왕의 물음과 답(초상의 표정)');
    check(await game.press('아무것도 없었다고 한다'), '답을 고른다');
    await game.wait(800);
    for (let i = 0; i < 12 && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(200);
    await game.press('알겠다', undefined, { quiet: true });
    await game.press('닫기', undefined, { quiet: true });

    // A stall keeper: her button with (G), G talks, her choices, [거래] her shop.
    await game.send('goto near MerchantStall; give coin 300; give copper_ore 30; give star_melon 1');
    await game.wait(1200);
    s = await game.state();
    const keeper = s.shopkeeper;
    check(/^상인/.test(keeper), `노점 곁에 상인 (${keeper || '없음'})`);
    const button = (await game.buttons()).find(b => /(와|과) 말하기/.test(b.label) && b.label.startsWith(keeper));
    check(!!button, `상인 위에 [${keeper}와 말하기] (${button ? button.label : '없음'})`);
    if (s.meet === 'Merchant') {
      check(/\(G\)$/.test(button ? button.label : ''), '상인의 말하기 단추에 (G)');
      await game.page.keyboard.press('g');
    } else if (button) await game.press(button.label);
    s = (await game.until(t => t.talking, 3000)) || (await game.state());
    check(s.talking && /^merchant:/.test(s.portrait), `상인과 말하고 그의 초상 (${s.portrait || '없음'})`);
    const choices = (await game.buttons()).map(b => b.label);
    check(['거래', '부탁', '선물', '이야기', '닫기'].every(l => choices.includes(l)), `상인의 고를 것 [거래][부탁][선물][이야기][말 걸기][닫기] (${choices.filter(l => /거래|부탁|선물|이야기|말 걸기|닫기/.test(l)).join(', ')})`);
    await game.shot('encounter-merchant-talk', '상인과의 대화(하트, 고를 것)');
    check(await game.press('거래'), '[거래]를 누른다');
    s = (await game.until(t => t.window === '상점', 3000)) || (await game.state());
    check(s.window === '상점' && s.shopTab === '사기' && !s.talking, `[거래]로 상점 창의 [사기], 대화는 닫힌다 (${s.window}, ${s.shopTab})`);
    check(inScreen(s.ui.window, 1280, 720) && s.ui.window[0] + s.ui.window[2] <= 1280 - 130, `상점 창이 화면 안, 미니맵 칸 왼쪽 (${s.ui.window.map(Math.round).join(',')})`);
    check((await game.find('사기', /^회복 물약/)).length > 0, '[사기]에 회복 물약 카드');
    await game.shot('encounter-shop-buy', '상점 창 [사기](천막 머리, 초상, 카드, 가방 칸)');
    const potions = ((await game.inventory()).consumables || {}).healing_potion || 0;
    await game.press('사기', '회복 물약');
    check(!!(await game.until(i => ((i.consumables || {}).healing_potion || 0) === potions + 1, 3000, game.inventory)), '카드의 [사기]로 회복 물약을 산다');
    await game.press('팔기');
    const ore = count(await game.inventory(), 'copper_ore');
    await game.press('팔기', /^구리 광석 ×/);
    check(!!(await game.until(i => count(i, 'copper_ore') === ore - 1, 3000, game.inventory)), '[팔기]의 카드로 구리 광석 하나를 판다');
    await game.shot('encounter-shop-sell', '상점 창 [팔기]');
    await game.press('선물');
    await game.press('선물', '별 수박');
    await game.wait(600);
    check(((await game.inventory()).friends || {}).merchant > 0, '[선물]로 호감이 오른다');
    await game.press('부탁');
    await game.shot('encounter-shop-request', '상점 창 [부탁]');
    check(await game.press('창 닫기') && !!(await game.until(t => t.window === '', 3000)), '머리의 [창 닫기]로 상점이 닫힌다');

    // The chest, the workbench and the anvil out in the wild, each with its button over it.
    await game.send('goto wild');
    await game.wait(1200);
    await clearRoom(game, 3, 2);
    await game.send('build Chest -1 0; build Workbench 1 0; build Anvil 0 2; give stone 20; give copper_ore 12; give essence 60; give iron_bar 10');
    await game.wait(900);
    const over = (await game.buttons()).map(b => b.label);
    check(['상자 열기', '작업대 열기', '모루 열기'].every(w => over.some(l => l.startsWith(w))), `상자·작업대·모루 위에 여는 단추 (${over.filter(l => /열기/.test(l)).join(', ')})`);
    await game.shot('encounter-buttons', '상자·작업대·모루 위의 단추');
    check(await game.press(/^상자 열기/) && !!(await game.until(t => t.window === '상자', 3000)), '[상자 열기]로 상자 창');
    await game.press('넣기', /^돌 ×/);
    check(((await game.look(-1, 0)).chest || {}).stone > 0, '상자 창의 [넣기]로 돌이 상자에');
    await game.shot('encounter-chest', '상자 창(상자와 가방 두 판)');
    await game.press('꺼내기', /^돌 ×/);
    check(!((await game.look(-1, 0)).chest || {}).stone, '상자 창의 [꺼내기]로 다시 가방에');
    await game.page.keyboard.press('Escape');
    await game.until(t => t.window === '', 3000);
    check(await game.press(/^작업대 열기/) && !!(await game.until(t => t.window === '작업대', 3000)), '[작업대 열기]로 작업대 창');
    const swords = items(await game.inventory(), 'copper_sword');
    check(await game.press('만들기', /^구리 검/), '작업대 창의 구리 검 카드에서 [만들기]');
    await game.wait(800);
    await game.shot('encounter-station', '작업대 창(만드는 중 막대, 조합법 카드, 재료)');
    check(!!(await game.until(i => items(i, 'copper_sword') + (i.worn.Weapon === 'copper_sword' ? 1 : 0) > swords, 6000, game.inventory)), '작업대 창에서 구리 검이 만들어진다');
    await game.page.keyboard.press('Escape');
    await game.until(t => t.window === '', 3000);
    await game.send('drop item iron_sword rare');
    await game.wait(1500);
    check(await game.press(/^모루 열기/) && !!(await game.until(t => t.window === '모루', 3000)), '[모루 열기]로 모루 창');
    await pick(game, /철 검/);
    await game.shot('encounter-anvil', '모루 창(장비 칸과 다듬기 판)');
    check(await game.press(/^강화 \+1/), '모루 창에서 철 검의 [강화 +1]');
    check(!!(await game.until(i => i.items.some(x => x.base === 'iron_sword' && x.upgrade === 1), 3000, game.inventory)), '철 검이 +1');
    // Walking away shuts the window.
    await game.send('goto 6 0');
    check(!!(await game.until(t => t.window === '', 3000)), '모루 곁을 떠나면 모루 창이 닫힌다');
    await game.context.close();
  }

  for (const profileName of ['phone-small', 'phone-wide-small']) {
    const profile = Profiles[profileName];
    const { width, height } = profile.context.viewport;
    note(`\n## 만남 화면 ${profileName} ${width}×${height} (U3)\n`);
    const game = await open(browser, run, profile, url);
    check(await game.startThroughMenu(), '[게임 시작] → 캐릭터 → 월드 → [혼자 하기]를 탭한다');
    check(!!(await game.until(t => t.playing, 25000)), '탭으로 게임이 시작된다');
    await game.page.touchscreen.tap(width / 2, height / 3);
    await game.wait(800);
    await game.send('still');
    await game.wait(600);
    const column = (await game.buttons()).filter(b => b.label === '가방' || b.label === '메뉴' || b.label === '지도');
    await game.send('goto person chief');
    await game.wait(900);
    check(await game.press(/촌장 바르도와 말하기/), '[촌장 바르도와 말하기]를 탭한다');
    let s = (await game.until(t => t.talking, 3000)) || (await game.state());
    const talk = s.ui.talk;
    check(s.talking && /^chief:/.test(s.portrait), `대화 상자에 촌장의 초상 (${s.portrait || '없음'})`);
    check(inScreen(talk, width, height), `대화 상자가 화면 안 (${(talk || []).map(Math.round).join(',')})`);
    const drawn = await game.buttons();
    check(!drawn.some(b => /^(skill|quick|potion)/.test(b.label)), '대화 동안 퀵슬롯·스킬 칸을 그리지 않는다(대화 상자가 퀵슬롯을 덮지 않는다)');
    const hidden = column.filter(c => overlapping(talk, c.rect));
    check(hidden.length === 0, `대화 상자가 미니맵·[가방]·[메뉴]를 덮지 않는다 (${hidden.map(c => c.label).join(', ') || '없음'})`);
    const next = drawn.find(b => b.label === '다음');
    check(!!next && next.rect[3] >= 40 - 0.5, `[다음]이 손가락 크기 (${next ? Math.round(next.rect[3]) : '-'})`);
    await game.shot('encounter-talk', '대화 상자(초상, 띠, 대사)');
    const before = s.talkLine;
    await game.press('대화 넘기기');
    check((await game.state()).talkLine !== before, `대사를 탭하면 다음 줄 (${before} → ${(await game.state()).talkLine})`);
    await game.page.keyboard.press('Escape');
    await game.until(t => !t.talking, 2000);

    await game.send('goto near MerchantStall; give coin 300; give copper_ore 30');
    await game.wait(1200);
    s = await game.state();
    check(await game.press(new RegExp(`^${s.shopkeeper}(와|과) 말하기`)), `[${s.shopkeeper}와 말하기]를 탭한다`);
    s = (await game.until(t => t.talking, 3000)) || (await game.state());
    const small = (await game.buttons()).filter(b => /^(거래|부탁|선물|이야기|말 걸기|닫기)$/.test(b.label) && b.rect[3] < 40 - 0.5);
    check(s.talking && small.length === 0, `상인의 고를 것이 손가락 크기 (${small.map(b => b.label).join(', ') || '모두'})`);
    check(inScreen(s.ui.talk, width, height), '상인의 대화 상자가 화면 안');
    await game.shot('encounter-merchant-talk', '상인과의 대화');
    check(await game.press('거래') && !!(await game.until(t => t.window === '상점', 3000)), '[거래]로 상점 창');
    s = await game.state();
    const w = s.ui.window;
    check(w[0] <= 5 && w[1] <= 5 && w[0] + w[2] >= width - 5 && w[1] + w[3] >= height - 5, `휴대폰에서 상점은 화면 전체 시트 (${w.map(Math.round).join(',')})`);
    const labels = (await game.buttons()).map(b => b.label);
    check(!labels.includes('가방') && !labels.includes('메뉴'), '상점 시트 아래의 [가방]·[메뉴]는 그리지 않는다');
    const outside = (await game.buttons()).filter(b => b.shown && (b.rect[0] < -0.5 || b.rect[0] + b.rect[2] > width + 0.5));
    check(outside.length === 0, `상점의 단추가 옆으로 넘치지 않는다 (${outside.map(b => b.label).slice(0, 4).join(', ') || '모두 안'})`);
    await game.shot('encounter-shop', '상점 시트 [사기]');
    await game.press('팔기');
    const ore = count(await game.inventory(), 'copper_ore');
    await game.press('팔기', /^구리 광석 ×/);
    check(!!(await game.until(i => count(i, 'copper_ore') === ore - 1, 3000, game.inventory)), '탭으로 구리 광석 하나를 판다');
    await game.shot('encounter-shop-sell', '상점 시트 [팔기]');
    check(await game.press('창 닫기') && !!(await game.until(t => t.window === '', 3000)), '[창 닫기]로 상점이 닫힌다');

    await game.send('goto wild');
    await game.wait(1200);
    await clearRoom(game, 3, 2);
    await game.send('build Chest -1 0; build Workbench 1 0; give stone 20; give copper_ore 12');
    await game.wait(900);
    check(await game.press(/^작업대 열기/) && !!(await game.until(t => t.window === '작업대', 3000)), '[작업대 열기]를 탭해 작업대 시트');
    const make = (await game.find('만들기')).filter(b => b.shown);
    check(make.length > 0 && make.every(b => b.rect[3] >= 40 - 0.5), `작업대의 [만들기]가 손가락 크기 (${make.length}개)`);
    await game.shot('encounter-station', '작업대 시트');
    await game.press('창 닫기');
    await game.until(t => t.window === '', 3000);
    check(await game.press(/^상자 열기/) && !!(await game.until(t => t.window === '상자', 3000)), '[상자 열기]를 탭해 상자 시트');
    await game.press('넣기', /^돌 ×/);
    check(((await game.look(-1, 0)).chest || {}).stone > 0, '탭으로 상자에 돌을 넣는다');
    await game.shot('encounter-chest', '상자 시트');
    await game.press('창 닫기');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 성장 화면 (Docs/UiRework.md U4)
// The skills (the slot bar, cards or a phone's rows, the picked skill's panel or a phone's sheet, a crystal in and out,
// a slot picked and filled, [바꾸기], [되돌리기]), the passive tree (a star pressed then [배우기], a point from the
// drawer, the sky dragged and zoomed by the wheel or two fingers and [+]/[-], back to the middle, [모두 되돌리기]) and the
// character's sheet with a pet and a life skill's perk; on a PC, a small phone held upright and a small phone held
// sideways. Photos of each.
// The life skills (Docs/LifeSkills.md, 2026-12-02): nine rows on [생활] for everyone, each with its level, its bar, what
// its level gives and the passive next; [자세히] shows that skill's five passives (lit once open). Reaching level 20 by
// doing the work tells the passive in a banner. PC, a small phone upright and lying down.
async function lifeskills(browser) {
  for (const profileName of ['pc', 'phone-small', 'phone-wide-small']) {
    const profile = Profiles[profileName];
    const { width, height } = profile.context.viewport;
    note(`\n## 생활 스킬 ${profileName} ${width}×${height}\n`);
    const game = await open(browser, run, profile, url);
    check(await game.startSolo(), '혼자 하기가 시작된다');
    await game.wait(1500);
    const shot = (name, caption) => game.shot(`lifeskills-${profileName}-${name}`, `${profileName}: ${caption}`);
    // Mining at 40, cooking at 12, exploring at 100 (all five open); smithing just short of 20.
    await game.send('lifexp mining 7800; lifexp cooking 660; lifexp exploring 49500; lifexp smithing 1895; clear');
    let s = await game.until(t => t.lifeLevels === '1,1,40,12,19,1,1,100,1', 3000);
    check(!!s, `생활 레벨이 호스트에 (${(await game.state()).lifeLevels})`);
    check(!!s && Math.abs(s.lifeSpeed - 12.9) < 0.05, `탐험 100이 걸음을 빠르게 (${s && s.lifeSpeed}%)`);
    check(await openScreen(game, '생활'), '[생활] 화면이 열린다');
    await game.wait(500);
    const buttons = (await game.buttons()).filter(b => /^자세히 /.test(b.label));
    check(buttons.length === 9, `아홉 줄에 [자세히] (${buttons.map(b => b.label.slice(4)).join(',')})`);
    const outside = (await game.buttons()).filter(b => b.shown).filter(b => b.rect[0] < -0.5 || b.rect[0] + b.rect[2] > width + 0.5);
    check(outside.length === 0, `단추가 화면 너비 안 (${outside.map(b => b.label).slice(0, 4).join(', ') || '모두'})`);
    if (game.touch) {
      const small = buttons.filter(b => b.shown && b.rect[3] < 39.5);
      check(small.length === 0, `[자세히]가 손가락 크기 (${small.map(b => Math.round(b.rect[3])).join(',') || '모두'})`);
    }
    let text = await game.allText();
    check(text.includes('생활 스킬') && text.includes('인형술') && text.includes('기계'), '생활 스킬 아홉 가지가 보인다');
    check(/패시브 2\/5/.test(text), `채굴 40은 패시브 2/5`);
    await shot('list', '[생활]: 아홉 줄(레벨, 막대, 보너스, 다음 패시브)');
    check(await game.press('자세히 채굴'), '채굴의 [자세히]');
    await game.wait(500);
    text = await game.allText();
    check(text.includes('날쌘 곡괭이') && text.includes('광부') && text.includes('산을 옮기는 손'), '채굴 패시브 다섯이 보인다');
    check(/캐는 속도/.test(text), '지금 받는 효과가 보인다');
    await shot('mining', '채굴 40: 패시브 둘이 열려 밝고 셋은 흐리다');
    // Smithing crosses 20 by work: the level-up banner names the passive now open.
    await game.send('lifegain smithing 10');
    s = await game.until(t => /패시브/.test(t.banner || ''), 4000, game.texts);
    check(!!s && /대장장이 20/.test(s.banner) && /싼 강화/.test(s.banner), `20레벨 알림에 열린 패시브 (${s ? s.banner : '없음'})`);
    await shot('levelup', '대장장이 20레벨: 패시브 [싼 강화] 알림');
    await game.press('창 닫기');
    await game.context.close();
  }
}

async function growth(browser) {
  for (const profileName of ['pc', 'phone-small', 'phone-wide-small']) {
    const profile = Profiles[profileName];
    const { width, height } = profile.context.viewport;
    note(`\n## 성장 화면 ${profileName} ${width}×${height} (U4)\n`);
    const game = await open(browser, run, profile, url);
    check(await game.startSolo(), '혼자 하기가 시작된다');
    await game.wait(1500);
    if (game.touch) {
      await game.page.touchscreen.tap(width / 2, height / 3);
      await game.wait(800);
    }
    const narrow = game.touch && width < 600;
    const shot = (name, caption) => game.shot(`growth-${profileName}-${name}`, `${profileName}: ${caption}`);
    // Every shown button on the screen, and on a touch screen the growth screens' own a finger tall.
    const fits = async what => {
      const shown = (await game.buttons()).filter(b => b.shown);
      const out = shown.filter(b => b.rect[0] < -0.5 || b.rect[1] < -0.5 || b.rect[0] + b.rect[2] > width + 0.5 || b.rect[1] + b.rect[3] > height + 0.5);
      check(out.length === 0, `${what}: 단추가 화면 안 (${out.map(b => b.label).slice(0, 4).join(', ') || '모두'})`);
      if (!game.touch) return;
      const words = /^(배우기|올리기|최고|변형|빼기|고르기|미리보기|바꾸기|그만|칸에 넣기|목록으로|되돌리기|모두 되돌리기|지금 배울 수 있는 점|확대|축소|가운데로|이름 짓기|추천|자세히)|끼우기|: /;
      const small = shown.filter(b => words.test(b.label) && b.rect[3] < 39.5);
      check(small.length === 0, `${what}: 손가락 단추 40점 이상 (${small.map(b => `${b.label} ${Math.round(b.rect[3])}`).slice(0, 4).join(', ') || '모두'})`);
    };
    // A pet first, hatched from the bag (Docs/Animals.md), and what the screens need.
    await game.send('xp 9000; give support_area 1; give support_leech 1; give coin 500; give slime_egg 1; lifexp mining 1900; clear');
    await game.wait(1000);
    await bagTab(game, '재료·제작');
    check(await game.press('부화', '말랑한 알'), '말랑한 알의 [부화]');
    await closeBag(game);

    // ---- 스킬 ----
    check(await openScreen(game, '스킬'), '[스킬] 화면이 열린다');
    await game.wait(400);
    await shot('skills', '[스킬]: 칸 줄, 포인트, 클래스마다 스킬(카드 또는 줄)');
    await fits('[스킬]');
    check(await game.press('배우기', '막기 자세'), '[막기 자세]의 [배우기]');
    check(!!(await game.until(i => /block_stance:1/.test(i.ranks), 3000, game.inventory)), '막기 자세를 배운다');
    check(await game.press('올리기', '막기 자세'), '[막기 자세]의 [올리기]');
    check(!!(await game.until(i => /block_stance:2/.test(i.ranks), 3000, game.inventory)), '막기 자세가 2단계');
    if (narrow) await game.press('목록으로', undefined, { quiet: true });
    check(await game.press('방패 밀치기', /^방패 밀치기/), '방패 밀치기 카드(줄)를 누른다');
    let s = await game.until(t => t.growth.skill === 'shield_bash', 3000);
    check(!!s, `누른 스킬이 판에 나온다 (${(await game.state()).growth.skill})`);
    if (narrow) check(!!s && s.growth.sheet, '휴대폰 세로: 고른 스킬이 목록 위 시트로');
    await shot('skill-picked', '고른 스킬: 지금·다음 단계, [올리기]·[칸에 넣기], 변형 결정');
    if (narrow) check(await game.press('목록으로'), '[목록으로]로 목록에 돌아간다');
    // An ultimate's card picks it too (AllSkillsFor leaves ultimates out; the pick once fell back to a slot skill).
    check(await game.press('심판의 검', /^심판의 검/), '필살기 심판의 검 카드(줄)를 누른다');
    s = await game.until(t => t.growth.skill === 'judgement_sword', 3000);
    check(!!s, `누른 필살기가 판에 남는다 (${(await game.state()).growth.skill})`);
    await shot('skill-ultimate', '고른 필살기: 숫자와 [배우기]');
    if (narrow) await game.press('목록으로', undefined, { quiet: true });
    check(await game.press('변형', '방패 밀치기'), '방패 밀치기의 [변형]');
    check(await game.press(/^확산의 결정 끼우기/), '[확산의 결정 끼우기]');
    check(!!(await game.until(i => /shield_bash:support_area/.test(i.supports), 3000, game.inventory)), '확산의 결정이 방패 밀치기에 들어간다');
    await shot('skill-crystal', '방패 밀치기에 끼운 결정과 [빼기]');
    check(await game.press('빼기'), '[빼기]');
    check(!!(await game.until(i => !i.supports, 3000, game.inventory)), '결정이 가방으로 돌아온다');
    if (narrow) await game.press('목록으로', undefined, { quiet: true });
    // A slot's skill picked, [칸에 넣기], then the other slot: the two swap.
    let order = (await game.inventory()).skills;
    check(await game.press('스킬 칸 1'), '[스킬 칸 1]을 누른다');
    check(await game.press('칸에 넣기'), '[칸에 넣기]');
    check((await game.state()).growth.placing !== '', '넣을 칸을 기다린다');
    await shot('skill-placing', '넣을 칸을 누르기를 기다리는 칸 줄');
    check(await game.press('스킬 칸 2'), '[스킬 칸 2]를 누른다');
    const swapped = await game.until(i => i.skills !== order, 3000, game.inventory);
    check(!!swapped && swapped.skills.split(',')[1] === order.split(',')[0], `두 칸이 바뀐다 (${order} → ${swapped && swapped.skills})`);
    if (narrow) await game.press('목록으로', undefined, { quiet: true });
    // [바꾸기]: more learned than slots, a slot filled from the rest.
    await game.press('배우기', '도발');
    await game.press('배우기', '불꽃 부여');
    order = (await game.inventory()).skills;
    check(await game.press('바꾸기'), '칸 아래 [바꾸기]');
    check(await game.press(/^\d번 칸에: /), '[N번 칸에: …]로 칸에 없는 스킬을 넣는다');
    check(!!(await game.until(i => i.skills !== order, 3000, game.inventory)), `칸이 바뀐다 (${order} → ${(await game.inventory()).skills})`);
    const points = (await game.inventory()).skillPoints;
    check(await game.press(/^되돌리기 \(금화 \d+\)$/), '[되돌리기 (금화 N)]');
    check(!!(await game.until(i => i.skillPoints > points, 3000, game.inventory)), '되돌리면 포인트가 돌아온다');
    await shot('skills-reset', '되돌린 [스킬]');

    // ---- 특성 ----
    check(await openScreen(game, '특성'), '[특성] 화면이 열린다');
    await game.wait(400);
    await shot('tree', '별하늘 특성 트리: 배울 수 있는 점이 숨쉬고, 서랍이 열려 있다');
    // P1 (Docs/ClassW0.md): six branches from the start, 130 points; the stars in view are real buttons.
    const stars = (await game.buttons()).filter(b => b.row === '특성 트리');
    // A phone on its side has a low sky: at a finger's spacing (P1b) a dozen stars fit there.
    check(stars.length >= (height < 400 ? 12 : 20), `하늘에 별이 많다(트리 130점 가운데 보이는 것 ${stars.length})`);
    // P1b: radial branches; on a touch screen the stars open a finger (40 points) apart from one another.
    if (game.touch && stars.length > 1) {
      const centre = b => [b.rect[0] + b.rect[2] / 2, b.rect[1] + b.rect[3] / 2];
      let least = Infinity;
      for (let i = 0; i < stars.length; i++)
        for (let j = i + 1; j < stars.length; j++) {
          const [ax, ay] = centre(stars[i]), [bx, by] = centre(stars[j]);
          least = Math.min(least, Math.hypot(ax - bx, ay - by));
        }
      check(least >= 40, `별 사이가 손가락 하나(40점) 이상 (가장 가까운 둘 ${Math.round(least)})`);
    }
    await fits('[특성]');
    s = await game.state();
    check(s.growth.sky[2] > 200 && s.growth.sky[3] > 150, `하늘이 넓다 (${s.growth.sky.map(Math.round).join(',')})`);
    const drawer = () => game.buttons().then(all => all.filter(b => b.shown && b.row === '지금 배울 수 있는 점' && /: /.test(b.label)));
    let learnable = await drawer();
    check(learnable.length > 0, `"지금 배울 수 있는 점" 서랍에 점이 있다 (${learnable.length})`);
    // A star pressed in the sky (a real click or tap), then [배우기] on its card.
    const name = learnable.length > 0 ? learnable[0].label.split(':')[0] : '';
    check(await game.press(name, '특성 트리'), `하늘의 별 [${name}]을 누른다`);
    check((await game.state()).growth.passive === name, '누른 점이 카드에 나온다');
    await shot('tree-picked', `고른 점 ${name}의 카드`);
    check(await game.press('배우기'), '카드의 [배우기]');
    check(!!(await game.until(i => i.passives === 1, 3000, game.inventory)), '별을 눌러 배운다');
    // A point from the drawer.
    // Every learnable point in the drawer, shown or not: on a short landscape screen the drawer sits under the picked
    // point's card in the scrolled side pane, and a press scrolls to it.
    learnable = await game.buttons().then(all => all.filter(b => b.row === '지금 배울 수 있는 점' && /: /.test(b.label)));
    if (learnable.length > 0) await game.press(learnable[0].label, '지금 배울 수 있는 점');
    await game.wait(400);
    check(await game.press('배우기'), '서랍의 점을 누르고 [배우기]');
    check(!!(await game.until(i => i.passives === 2, 3000, game.inventory)), '서랍으로도 배운다');
    await shot('tree-learned', '두 점을 배운 트리(이어진 선이 금빛)');
    // Dragging the sky pans it; the wheel or two fingers and [+]/[-] zoom.
    s = await game.state();
    const box = await game.canvas();
    const sx = box.width / width, sy = box.height / height;
    const sky = s.growth.sky;
    const cx = box.left + (sky[0] + sky[2] / 2) * sx, cy = box.top + (sky[1] + sky[3] * 0.4) * sy;
    const pan = [s.growth.panX, s.growth.panY];
    if (game.touch) await game.drag(cx, cy, 60, 40, 200);
    else {
      await game.page.mouse.move(cx, cy);
      await game.page.mouse.down();
      await game.page.mouse.move(cx + 60, cy + 40, { steps: 8 });
      await game.page.mouse.up();
    }
    await game.wait(400);
    s = await game.state();
    check(Math.hypot(s.growth.panX - pan[0], s.growth.panY - pan[1]) > 20, `하늘을 끌면 옮겨진다 (${pan.map(Math.round)} → ${Math.round(s.growth.panX)},${Math.round(s.growth.panY)})`);
    let zoom = s.growth.zoom;
    if (game.touch) {
      // Two fingers apart (the DevTools protocol's touches).
      const cdp = await game.context.newCDPSession(game.page);
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: cx - 20, y: cy, id: 1 }, { x: cx + 20, y: cy, id: 2 }] });
      for (let i = 1; i <= 8; i++) {
        await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: cx - 20 - i * 8, y: cy, id: 1 }, { x: cx + 20 + i * 8, y: cy, id: 2 }] });
        await game.wait(60);
      }
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    } else {
      await game.page.mouse.move(cx, cy);
      await game.page.mouse.wheel(0, -300);
    }
    await game.wait(500);
    s = await game.state();
    check(s.growth.zoom > zoom + 1, `${game.touch ? '두 손가락을 벌리면' : '휠을 올리면'} 확대된다 (${Math.round(zoom)} → ${Math.round(s.growth.zoom)})`);
    await shot('tree-zoomed', '확대한 트리(점 아래 이름)');
    zoom = s.growth.zoom;
    // The numbers and the picked point told: a star under the strip once took the press (2026-12-02).
    check(await game.press('축소'), '[-] 축소');
    s = await game.state();
    check(s.growth.zoom < zoom, `[-]로 작아진다 (${Math.round(zoom)} → ${Math.round(s.growth.zoom)}, 고른 점 ${s.growth.passive || '없음'})`);
    zoom = s.growth.zoom;
    check(await game.press('확대'), '[+] 확대');
    s = await game.state();
    check(s.growth.zoom > zoom, `[+]로 커진다 (${Math.round(zoom)} → ${Math.round(s.growth.zoom)})`);
    check(await game.press('가운데로'), '[◇] 가운데로');
    await shot('tree-centred', '가운데로 돌아온 트리');
    check(await game.press('지금 배울 수 있는 점'), '서랍 머리를 누르면 접힌다');
    check(!(await game.state()).growth.drawer, '서랍이 접힌다');
    await shot('tree-drawer-shut', '서랍을 접은 트리');
    await game.press('지금 배울 수 있는 점');
    check(await game.press(/^모두 되돌리기 \(금화 \d+\)$/), '[모두 되돌리기 (금화 N)]');
    check(!!(await game.until(i => i.passives === 0, 3000, game.inventory)), '되돌리면 배운 점이 없다');

    // ---- 캐릭터 ----
    check(await openScreen(game, '캐릭터'), '[캐릭터] 화면이 열린다');
    await game.wait(400);
    await shot('character', '캐릭터: 큰 주인공 그림과 착용 칸, 레벨, 능력치 묶음, 펫');
    await fits('[캐릭터]');
    const text = await game.allText();
    check(/생명력 \d+/.test(text) && /초당 공격/.test(text) && !text.includes('생활 스킬'), '능력치 묶음이 보이고 생활은 [생활] 탭으로 빠졌다');
    check(await game.press('추천', '펫') && (await game.press('이름 짓기', '펫')), '펫의 [추천]과 [이름 짓기]');
    check(!!(await game.until(i => i.petName && i.petName !== '말랑이', 2000, game.inventory)), '펫에 이름이 붙는다');

    // ---- 생활 (2026-11-30: out of the character's sheet, a tab of its own) ----
    check(await game.press('생활'), '[생활] 탭을 누른다');
    check(!!(await game.until(t => t.window === '생활', 3000)), '[생활] 화면이 열린다');
    await game.wait(400);
    await shot('life', '생활: 생활 스킬 아홉 줄(레벨, 막대, 보너스, 다음 패시브)과 고른 스킬의 패시브');
    await fits('[생활]');
    const lifeText = await game.allText();
    check(lifeText.includes('생활 스킬') && !lifeText.includes('생활 클래스'), '생활 스킬이 보이고 생활 클래스는 없다');
    const details = (await game.buttons()).filter(b => /^자세히 /.test(b.label));
    check(details.length === 9, `생활 스킬 아홉 줄에 [자세히] (${details.length})`);
    check(await game.press('자세히 채굴'), '채굴의 [자세히]');
    await game.wait(400);
    const miningText = await game.allText();
    check(miningText.includes('날쌘 곡괭이') && miningText.includes('산을 옮기는 손'), '채굴의 패시브 다섯이 보인다');
    await shot('life-passives', '채굴을 고른 [생활]: 20레벨 패시브가 열려 밝다');
    await game.press('창 닫기');
    check(!!(await game.until(t => t.window === '', 3000)), '[창 닫기]로 닫힌다');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 기록: 일지와 지도 (U5)
// The records laid out anew (Docs/UiRework.md U5) on a PC, a small phone held upright and a small one on its side: the
// journal as a parchment book (J or the [메뉴] hub) on each of its sections, a goal's note, the story's chapters, a
// rumour's [지도에서 보기] opening the map on its ring, a bestiary entry's card, the deeds, [추적] on a request; then the
// map (M or the minimap) dragged, zoomed (wheel or two fingers, [+]/[-]/[◇]), a legend toggle, a mark's card and
// [여기로 길 안내] the goal list then follows.
async function records(browser) {
  for (const profileName of ['pc', 'phone-small', 'phone-wide-small']) {
    const profile = Profiles[profileName];
    const { width, height } = profile.context.viewport;
    note(`\n## 기록 화면 ${profileName} ${width}×${height} (U5)\n`);
    const game = await open(browser, run, profile, url);
    check(await game.startSolo(), '혼자 하기가 시작된다');
    await game.wait(1500);
    if (game.touch) {
      await game.page.touchscreen.tap(width / 2, height / 3);
      await game.wait(800);
    }
    const shot = (name, caption) => game.shot(`records-${profileName}-${name}`, `${profileName}: ${caption}`);
    const records = async () => (await game.state()).records || {};
    // Every shown button on the screen, and on a touch screen the records' own a finger tall.
    const fits = async what => {
      const shown = (await game.buttons()).filter(b => b.shown);
      const out = shown.filter(b => b.rect[0] < -0.5 || b.rect[1] < -0.5 || b.rect[0] + b.rect[2] > width + 0.5 || b.rect[1] + b.rect[3] > height + 0.5);
      check(out.length === 0, `${what}: 단추가 화면 안 (${out.map(b => b.label).slice(0, 4).join(', ') || '모두'})`);
      if (!game.touch) return;
      const words = /^(목표|이야기|소문|도감|업적|지도에서 보기|추적|추적 그만|마친 목표|여기로 길 안내|길 안내 그만|이동|확대|축소|가운데로)/;
      const small = shown.filter(b => (words.test(b.label) || b.row === '범례' || b.row === '도감 묶음') && b.rect[3] < 39.5);
      check(small.length === 0, `${what}: 손가락 단추 40점 이상 (${small.map(b => `${b.label} ${Math.round(b.rect[3])}`).slice(0, 4).join(', ') || '모두'})`);
    };
    await game.send('monsters hold; still; xp 2000; hearts merchant 1; give copper_ore 5');
    await game.wait(600);
    // A rumour from the village child (as the guide section hears one), for the journal's rumours and the map's ring.
    await game.send('goto person mina');
    await game.wait(900);
    if (await game.press(/미나와 말하기/, undefined, { quiet: true })) {
      for (let i = 0; i < 4 && (await game.press('다음', undefined, { quiet: true })); i++) await game.wait(300);
      await game.press('알겠다', undefined, { quiet: true });
      await game.press('닫기', undefined, { quiet: true });
    }
    const heard = await game.ask('rumors');
    note(`  - 들은 소문 ${(heard.heard || []).length}`);

    // ---- 일지 ----
    check(await openScreen(game, '일지'), '[일지]가 열린다');
    await game.wait(500);
    let r = await records();
    check(r.section === '목표', `일지는 목표 쪽으로 열린다 (${r.section})`);
    const index = (await game.buttons()).filter(b => b.row === '일지').map(b => b.label);
    check(['목표', '이야기', '소문', '도감', '업적'].every(n => index.includes(n)), `목차에 다섯 쪽 (${index.join(', ')})`);
    let text = await game.allText();
    check(/목표 안내 \d+\/\d+/.test(text) && /지금: /.test(text), '목표 쪽에 목표 안내의 쪽지(지금 목표, 진행)');
    await shot('journal-goals', '일지 목표: 목표 안내, 이야기 단계, 오늘의 부탁 쪽지');
    await fits('[일지] 목표');
    // [추적] on today's request: the goal list follows it.
    const follow = (await game.buttons()).find(b => b.label === '추적');
    if (follow) {
      await game.press('추적', follow.row);
      r = await records();
      check(/^(request|story|side):/.test(r.tracked), `[추적]을 누르면 목표 목록이 그것을 따른다 (${r.tracked})`);
      await shot('journal-tracked', '추적 중인 쪽지(붉은 테, [추적 그만])');
    } else note('  - [추적]할 쪽지가 없다(부탁이 없는 날)');
    check(await game.press('이야기', '일지'), '목차의 [이야기]');
    await game.wait(300);
    text = await game.allText();
    check((await records()).section === '이야기' && /큰 이야기/.test(text), '이야기 쪽: 큰 이야기와 장 제목');
    await shot('journal-story', '일지 이야기: 장마다 지나온 단계, 곁이야기, 사람들의 이야기(초상)');
    await fits('[일지] 이야기');
    check(await game.press('소문', '일지'), '목차의 [소문]');
    await game.wait(300);
    await shot('journal-rumors', '일지 소문: 들은 소문과 방향, [지도에서 보기]');
    if ((await game.find('지도에서 보기')).length > 0) {
      check(await game.press('지도에서 보기'), '소문의 [지도에서 보기]');
      const onMap = await game.until(t => t.window === '지도' && t.records && t.records.focus !== '', 3000);
      check(!!onMap, `[지도에서 보기]로 지도가 그 소문 쪽으로 열린다 (${onMap ? onMap.records.focus : '없음'})`);
      await shot('rumor-on-map', '소문의 옅은 원 쪽으로 열린 지도');
      await game.press('일지');
      await game.until(t => t.window === '일지', 3000);
      check((await records()).section === '소문', '지도의 [일지] 탭으로 보던 쪽에 돌아온다');
    } else note('  - 들은 소문이 없어 [지도에서 보기]를 건너뛴다');
    check(await game.press('도감', '일지'), '목차의 [도감]');
    await game.wait(300);
    await game.press('장비', '도감 묶음');
    await game.wait(300);
    const found = (await game.buttons()).filter(b => b.row === '도감' && b.label !== '모르는 것');
    check(found.length > 0, `도감에 찾은 것의 그림 칸 (${found.length}) · 모르는 것은 실루엣`);
    if (found.length > 0) {
      await game.press(found[0].label, '도감');
      r = await records();
      check(r.entry !== '', `그림 칸을 누르면 위에 그 카드 (${r.group} ${r.entry})`);
    }
    await shot('journal-bestiary', '일지 도감: 묶음 탭, 고른 것의 카드, 그림 칸과 실루엣');
    await fits('[일지] 도감');
    check(await game.press('업적', '일지'), '목차의 [업적]');
    await game.wait(300);
    check(/업적 \d+\/\d+/.test(await game.allText()), '업적 쪽: 업적 수와 진행 막대 쪽지');
    await shot('journal-deeds', '일지 업적: 진행 막대, 이룬 것에 붉은 밀랍 인장');
    await fits('[일지] 업적');

    // ---- 지도 ----
    await game.press('창 닫기');
    await game.until(t => t.window === '', 3000);
    if (game.touch) await game.press('지도');
    else await game.page.keyboard.press('m');
    let s = await game.until(t => t.window === '지도' && t.map, 3000);
    check(!!s, `${game.touch ? '미니맵을 누르면' : 'M으로'} 지도가 열린다`);
    r = await records();
    check(r.zoom > 0 && r.view[2] > 200 && r.view[3] > 150, `지도가 넓다 (${(r.view || []).map(Math.round).join(',')}, 확대 ${r.zoom && r.zoom.toFixed(2)})`);
    await shot('map', '지도: 양피지, 빗금 친 안 가 본 곳, 표시, 범례');
    await fits('[지도]');
    // Dragging pans it.
    const box = await game.canvas();
    const sx = box.width / width, sy = box.height / height;
    const view = r.view;
    const cx = box.left + (view[0] + view[2] * 0.5) * sx, cy = box.top + (view[1] + view[3] * 0.35) * sy;
    const middle = [r.cx, r.cy];
    if (game.touch) await game.drag(cx, cy, 70, 40, 200);
    else {
      await game.page.mouse.move(cx, cy);
      await game.page.mouse.down();
      await game.page.mouse.move(cx + 70, cy + 40, { steps: 8 });
      await game.page.mouse.up();
    }
    await game.wait(400);
    r = await records();
    check(Math.hypot(r.cx - middle[0], r.cy - middle[1]) > 3, `지도를 끌면 옮겨진다 (${middle.map(Math.round)} → ${Math.round(r.cx)},${Math.round(r.cy)})`);
    let zoom = r.zoom;
    if (game.touch) {
      const cdp = await game.context.newCDPSession(game.page);
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x: cx - 20, y: cy, id: 1 }, { x: cx + 20, y: cy, id: 2 }] });
      for (let i = 1; i <= 8; i++) {
        await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: cx - 20 - i * 8, y: cy, id: 1 }, { x: cx + 20 + i * 8, y: cy, id: 2 }] });
        await game.wait(60);
      }
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    } else {
      await game.page.mouse.move(cx, cy);
      await game.page.mouse.wheel(0, -300);
    }
    await game.wait(500);
    r = await records();
    check(r.zoom > zoom * 1.1, `${game.touch ? '두 손가락을 벌리면' : '휠을 올리면'} 확대된다 (${zoom.toFixed(2)} → ${r.zoom.toFixed(2)})`);
    zoom = r.zoom;
    check(await game.press('축소', '지도') && (await records()).zoom < zoom, '[-] 축소');
    zoom = (await records()).zoom;
    check(await game.press('확대', '지도') && (await records()).zoom > zoom, '[+] 확대');
    check(await game.press('가운데로', '지도'), '[◇] 가운데로');
    await shot('map-zoomed', '확대하고 가운데로 돌아온 지도');
    // A legend toggle hides its marks and shows them again.
    check(await game.press('장소', '범례'), '범례의 [장소]');
    check(/장소/.test((await records()).hidden), `[장소]를 끄면 장소 표시가 숨는다 (${(await records()).hidden})`);
    await shot('map-legend-off', '범례 [장소]를 끈 지도(줄 그은 단추)');
    await game.press('장소', '범례');
    check(!/장소/.test((await records()).hidden), '다시 누르면 보인다');
    // A mark pressed: its card, then [여기로 길 안내].
    const marks = (await game.buttons()).filter(b => b.row === '지도 표시' && b.shown && b.label !== '나');
    note(`  - 지도의 표시 ${marks.length}개: ${marks.slice(0, 6).map(b => b.label).join(', ')}`);
    if (marks.length > 0) {
      await game.press(marks[0].label, '지도 표시');
      r = await records();
      check(r.mark !== '', `표시를 누르면 카드가 나온다 (${r.mark})`);
      await shot('map-card', `표시의 카드 (${r.mark})`);
      if (await game.press('여기로 길 안내', undefined, { quiet: true })) {
        check((await records()).tracked === 'pin', '[여기로 길 안내]를 누르면 목표 목록이 그곳을 따른다');
        await game.press('지도 닫기');
        await game.wait(400);
        check(/길 안내: /.test(await game.allText()), '목표 목록에 "길 안내: …" 줄');
        await shot('map-guided', '길 안내를 따르는 목표 목록');
      }
    } else note('  - 누를 표시가 지도에 없다');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 가방과 HUD (Docs/UiRework.md U6·U7)
// The bag as a bag (the hero and the six worn slots, the kind chips and [정렬], one grid of everything with empty wells,
// the picked thing's card with its buttons first, how it compares, the quick slots it can go in); the door's buttons
// over it in the world; the HUD (buffs with their time, the low-health red at the edges, the level's banner kept off the
// [메뉴] hub, the goal list folded and unfolded, the journal from the folded line); and the fallen card over an open
// window with [집에서 일어나기] that gets the player up. On a PC, a small phone held upright and a small one on its side,
// with photos of each.
async function hud(browser) {
  for (const profileName of ['pc', 'phone-small', 'phone-wide-small']) {
    const profile = Profiles[profileName];
    const { width, height } = profile.context.viewport;
    note(`\n## 가방과 HUD ${profileName} ${width}×${height} (U6·U7)\n`);
    const game = await open(browser, run, profile, url);
    check(await game.startSolo(), '혼자 하기가 시작된다');
    await game.wait(1500);
    if (game.touch) {
      await game.page.touchscreen.tap(width / 2, height / 3);
      await game.wait(800);
    }
    const shot = (name, caption) => game.shot(`hud-${profileName}-${name}`, `${profileName}: ${caption}`);
    const inside = r => r && r[2] > 0 && r[0] >= -0.5 && r[1] >= -0.5 && r[0] + r[2] <= width + 0.5 && r[1] + r[3] <= height + 0.5;
    // Every shown button inside the screen, and on a touch screen those of the bag and the HUD a finger tall. With a
    // rect, only the buttons in it (the fallen card's own).
    const fits = async (what, within) => {
      const shown = (await game.buttons()).filter(b => b.shown && (!within || (b.rect[0] + b.rect[2] / 2 >= within[0] && b.rect[0] + b.rect[2] / 2 <= within[0] + within[2]
        && b.rect[1] + b.rect[3] / 2 >= within[1] && b.rect[1] + b.rect[3] / 2 <= within[1] + within[3])));
      const out = shown.filter(b => !inside(b.rect));
      check(out.length === 0, `${what}: 단추가 화면 안 (${out.map(b => b.label).slice(0, 4).join(', ') || '모두'})`);
      if (!game.touch) return;
      const words = /^(분류: |정렬$|장착$|버리기$|벗기$|퀵슬롯 \d$|놓기$|심기$|마시기$|먹기$|잠그기$|잠금 풀기$|그만$|집에서 일어나기$|입구에서 일어나기$|목표 접기$|목표 펴기$|일지 열기$|문 잠그기)/;
      const small = shown.filter(b => words.test(b.label) && b.rect[3] < 39.5);
      check(small.length === 0, `${what}: 손가락 단추 40점 이상 (${small.map(b => `${b.label} ${Math.round(b.rect[3])}`).slice(0, 4).join(', ') || '모두'})`);
    };
    await game.send('monsters hold; still');
    await clearRoom(game, 4, 3);
    await game.send('drop item iron_sword rare; give stone 12; give slime_gel 5; give copper_ore 4; give mushroom_spore 2; xp 400');
    await game.wait(1500);

    // ---- 가방 ----
    check(await openScreen(game, '가방'), '[가방]이 열린다');
    await game.wait(500);
    let s = await game.state();
    check(s.bagPage === '장비' && s.bagFilter === '전체', `가방은 [장비] 탭의 [전체]로 열린다 (${s.bagPage}, ${s.bagFilter})`);
    const chips = (await game.buttons()).filter(b => b.row === '분류' && b.shown).map(b => b.label);
    check(['전체', '장비', '재료', '먹을것', '놓을것'].every(n => chips.includes(`분류: ${n}`)), `분류 칩 다섯 (${chips.join(', ')})`);
    check((await game.find('정렬')).some(b => b.shown), '[정렬]이 칩 줄에 보인다');
    check((await game.find(/구리 검/, '착용')).length === 1, '착용 칸에 구리 검');
    const has = async name => (await game.find(name, '소지품')).length > 0;
    check(await has(/철 검/) && await has(/^돌 ×/) && await has(/^회복 물약 ×/), '[전체]의 한 격자에 장비·재료·물약');
    await shot('bag', '가방: 주인공과 착용 칸, 칩, 한 격자');
    await fits('가방 [전체]');
    for (const [chip, yes, no] of [['장비', /철 검/, /^돌 ×/], ['재료', /^슬라임 젤 ×/, /철 검/], ['먹을것', /^회복 물약 ×/, /^돌 ×/], ['놓을것', /^횃불 ×/, /^슬라임 젤 ×/]]) {
      check(await game.press(`분류: ${chip}`, '분류'), `[${chip}] 칩을 누른다`);
      await game.wait(300);
      s = await game.state();
      check(s.bagFilter === chip && await has(yes) && !(await has(no)), `[${chip}]만 격자에 (${s.bagFilter}: ${yes} 있고 ${no} 없음)`);
      if (chip === '재료') await shot('bag-materials', '가방 [재료] 칩');
    }
    await game.press('분류: 전체', '분류');
    // The picked sword's card: its buttons first, how it compares with the worn one, the quick slots.
    check(await pick(game, /철 검/), '철 검 칸을 고른다');
    s = await game.state();
    check(/철 검/.test(s.card), `카드에 철 검 (${s.card})`);
    const equip = (await game.find(/^(장착|Lv\d+)$/, '철 검'))[0];
    check(!!equip && equip.shown, `카드의 [장착]이 스크롤 없이 보인다 (${equip ? equip.label : '없음'})`);
    check((await game.find('버리기', '철 검')).some(b => b.shown), '카드에 [버리기](붉은 테)');
    check(/지금 낀 구리 검보다/.test(await game.allText()), '카드가 지금 낀 구리 검과 견준다');
    await shot('bag-card', '고른 철 검의 카드(단추 먼저, 비교, 퀵슬롯)');
    check(await game.press('퀵슬롯 3', '철 검'), '카드의 [퀵슬롯 3]을 누른다');
    await game.wait(300);
    check(/철 검/.test(((await game.state()).quick || '').split(',')[2] || ''), `철 검이 퀵슬롯 3에 (${(await game.state()).quick})`);
    await game.press('퀵슬롯 3', '철 검');
    await game.wait(300);
    check(((await game.state()).quick || '').split(',')[2] === '', `다시 누르면 퀵슬롯 3에서 내린다 (${(await game.state()).quick})`);
    if (equip && equip.label === '장착') {
      await game.press('장착', '철 검');
      check((await game.inventory()).worn.Weapon === 'iron_sword', '카드의 [장착]으로 철 검을 든다');
    }
    // A material's card keeps the quick actions: [놓기] on stone.
    await game.send('face 1 0');
    check(await pick(game, /^돌 ×/), '돌 칸을 고른다');
    check(await game.press('놓기', '돌 ×'), '돌 카드의 [놓기]');
    await game.wait(500);
    check((await game.look(1, 0)).tile === 'Wall', `카드의 [놓기]로 앞에 돌벽 (${(await game.look(1, 0)).tile})`);
    await game.send('build Floor 1 0');
    await fits('고른 돌의 카드');
    // [재료·제작]: hand-made recipes only, the stations' are in their window.
    await game.press('재료·제작');
    await game.wait(400);
    check((await game.find('만들기', /^작업대/)).length === 1 && (await game.find('만들기', /^구리 검/)).length === 0, '[재료·제작]에는 손 제작만(작업대 [만들기]는 있고 구리 검은 없다)');
    await shot('bag-crafting', '가방 [재료·제작]: 놓고 심는 줄과 손 제작');
    await closeBag(game);

    // ---- 문 ----
    await game.send('build Door 1 0; face 1 0');
    await game.wait(800);
    const lock = (await game.find(/^문 잠그기/))[0];
    check(!!lock && lock.shown, `문을 마주 보면 문 위에 [문 잠그기] (${lock ? lock.label : '없음'})`);
    if (!game.touch) check(!!lock && /\(G\)$/.test(lock.label), `PC에서는 "(G)"가 붙는다 (${lock && lock.label})`);
    await shot('door', '문 위의 [문 잠그기]');
    if (!game.touch) await game.page.keyboard.press('g');
    else await game.press(/^문 잠그기/);
    await game.wait(900);
    check((await game.look(1, 0)).tile === 'LockedDoor', `${game.touch ? '[문 잠그기]' : 'G'}로 문이 잠긴다 (${(await game.look(1, 0)).tile})`);
    check(await game.press(/^잠금 풀기/), '잠근 문 위의 [잠금 풀기]');
    await game.wait(900);
    check((await game.look(1, 0)).tile === 'Door', `[잠금 풀기]로 다시 문 (${(await game.look(1, 0)).tile})`);
    await game.send('build Floor 1 0; face off');

    // ---- 버프 ----
    // A bowl in the bag first: drinking takes it from there (World.UseConsumable).
    await game.send('potion mushroom_soup 1; drink mushroom_soup');
    await game.wait(800);
    s = await game.state();
    check(/버섯 수프/.test(s.buffs || ''), `먹은 것의 버프가 아이콘으로 (${s.buffs})`);
    check(inside(s.ui.buffs) && s.ui.buffs[1] >= s.ui.hud[1] && s.ui.buffs[1] + s.ui.buffs[3] <= s.ui.hud[1] + s.ui.hud[3] + 0.5, `버프 줄이 HUD 상자 안 (${s.ui.buffs.map(Math.round).join(',')})`);
    check(((await game.texts()).hud || []).some(l => /^버섯 수프 \d+:\d\d/.test(l)), 'HUD 글 줄에도 "버섯 수프 m:ss"');
    await shot('buffs', '버프 아이콘과 남은 시간');

    // ---- 낮은 생명력 ----
    s = await game.state();
    await game.send(`hurt ${Math.ceil(s.health - s.maxHealth * 0.15)}`);
    await game.wait(600);
    s = await game.state();
    check(s.ui.lowHealth > 0, `생명력이 낮으면 화면 가장자리가 붉다 (${s.ui.lowHealth.toFixed(2)}, 생명력 ${Math.round(s.health)}/${s.maxHealth})`);
    await shot('low-health', '생명력이 낮을 때 붉은 가장자리');
      await game.wait(600);
    check((await game.state()).ui.lowHealth === 0, '회복하면 붉은 가장자리가 사라진다');

    // ---- 배너와 메뉴 ----
    await game.send('xp 3000');
    if (game.touch) await game.press('메뉴');
    else await game.page.keyboard.press('Escape');
    await game.wait(300);
    s = await game.state();
    const banner = (await game.texts()).banner || '';
    check(s.hub, `${game.touch ? '[메뉴]' : 'Esc'}로 메뉴가 열린다`);
    check(/레벨/.test(banner) && s.ui.banner[2] > 0, `레벨업 배너가 떠 있다 ("${banner}")`);
    check(s.ui.banner[2] > 0 && !overlapping(s.ui.banner, s.ui.hub), `레벨업 배너가 메뉴 판에 가리지 않는다 (배너 ${s.ui.banner.map(Math.round).join(',')}, 메뉴 ${s.ui.hub.map(Math.round).join(',')})`);
    check(s.ui.banner[2] === 0 || inside(s.ui.banner), '배너가 화면 안');
    check((await game.find('설정', '메뉴')).length === 1 && (await game.find('나가기', '메뉴')).length === 1, '메뉴에 [설정]과 [나가기]');
    await shot('banner-hub', '레벨업 배너와 메뉴 판');
    check(await game.press('설정', '메뉴') && !!(await game.until(t => t.window === '설정', 2000)), '메뉴의 [설정]으로 게임 안 설정');
    check((await game.find(/^움직임: /)).length === 1, '게임 안 설정에 [움직임]');
    await shot('settings', '게임 안 설정');
    await game.page.keyboard.press('Escape');
    check(!!(await game.until(t => t.window === '' && t.playing, 2000)), 'Esc로 설정을 닫아도 게임은 그대로');

    // ---- 목표 목록 ----
    s = await game.state();
    if (height > width) {
      check(s.ui.folded, '세로 휴대폰에서 목표 목록은 한 줄');
      check(await game.press('일지 열기') && !!(await game.until(t => t.window === '일지', 2000)), '접힌 줄을 누르면 일지');
      check(((await game.state()).records || {}).section === '목표', '일지는 목표 쪽으로');
      await game.press('창 닫기');
      await game.until(t => t.window === '', 2000);
    } else {
      check(!s.ui.folded, '목표 목록이 펼쳐져 있다');
      check(await game.press('목표 접기'), '[목표 접기]를 누른다');
      s = await game.state();
      check(s.ui.folded && s.ui.foldedByHand, '목표 목록이 한 줄로 접힌다');
      check(((await game.texts()).hud || []).some(l => /^목표 \d+\/\d+/.test(l)), '접어도 HUD 글 줄에 목표가 남는다');
      await shot('tracker-folded', '손으로 접은 목표 줄');
      check(await game.press('목표 펴기') && !(await game.state()).ui.folded, '[목표 펴기]로 다시 펼친다');
    }
    await fits('HUD');

    // ---- 창을 연 채 쓰러짐 ----
    const screen = game.touch ? '가방' : '일지';
    check(await openScreen(game, screen), `[${screen}]을 연다`);
    await game.wait(400);
    await game.send('hurt 99999');
    const fellAt = Date.now();
    await game.wait(700);
    s = await game.state();
    check(s.dead && s.window === screen, `[${screen}]이 열린 채 쓰러진다`);
    const card = s.ui.death;
    check(inside(card) && overlapping(card, s.ui.window), `쓰러짐 카드가 창 위에 (${card.map(Math.round).join(',')})`);
    const rise = (await game.find(/^(집|입구)에서 일어나기$/)).find(b => b.shown && b.enabled);
    check(!!rise && rise.rect[0] >= card[0] && rise.rect[1] >= card[1] && rise.rect[0] + rise.rect[2] <= card[0] + card[2] + 0.5, `카드 안에 [집에서 일어나기] (${rise ? rise.label : '없음'})`);
    // Beside a side window (the bag) the HUD box is still there with its line; a full screen (the journal on a PC) has
    // no HUD under it (Docs/UiRework.md 4-5), so there the card's own words say it.
    if (screen === '가방') check(((await game.texts()).hud || []).some(l => /쓰러졌습니다/.test(l)), 'HUD 글 줄에 "쓰러졌습니다"가 남는다');
    else check(((await game.texts()).written || []).some(l => /잠시 후 .*일어난다/.test(l)), '전체 화면 위에서는 카드가 "잠시 후 … 일어난다"를 알린다');
    // The card's own button a finger tall; what is left of the window round the card is the window's (U6 measured it).
    await fits('쓰러짐 카드', card);
    // Under the card nothing is pressable (its press is the card's): the probe says so too.
    const under = (await game.buttons()).filter(b => b.shown && !/^(집|입구)에서 일어나기$/.test(b.label)
      && b.rect[0] + b.rect[2] / 2 > card[0] && b.rect[0] + b.rect[2] / 2 < card[0] + card[2] && b.rect[1] + b.rect[3] / 2 > card[1] && b.rect[1] + b.rect[3] / 2 < card[1] + card[3]);
    check(under.length === 0, `카드 밑의 단추는 누를 수 없다(보이는 단추로 치지 않는다) (${under.map(b => b.label).slice(0, 4).join(', ') || '없음'})`);
    await shot('death-window', `[${screen}] 위의 쓰러짐 카드`);
    check(!!rise && await game.press(rise.label), `[${rise ? rise.label : '집에서 일어나기'}]를 누른다`);
    const up = await game.until(t => !t.dead, 2500);
    check(!!up && Date.now() - fellAt < 4800, `누르면 바로 일어난다(혼자일 때 5초를 기다리지 않는다, ${((Date.now() - fellAt) / 1000).toFixed(1)}초)`);
    check(!!up && up.window === screen, `일어난 뒤 [${screen}]은 그대로 (${up && up.window})`);
    await game.context.close();
  }
}

// The standing layer (묶음 B0, Docs/BiomeRework.md 4-3·4-4), on a PC and a phone held upright: the pen of "scene depth"
// joined at its corners, T's and cross with a gate across its south run and one in its east run (the shapes read from
// the view), everything standing drawn from the atlas within the cap; behind the mushroom tree and the cottage their
// cap and roof fade, and with [설정] 물체 뒤 흐리게 turned off (the real button) the roof stays solid; just behind a
// fence run it is drawn over the player and just in front under; standing in the east gate opens it. Whether the fade
// is pleasant to the eye and the hand is the person's.
async function depth(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 서 있는 것의 깊이 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('probe on; depth fade on; monsters hold; goto wild; clear');
    await game.wait(800);
    await game.send('scene depth');
    await game.wait(1500);
    let d = await game.ask('depth');
    const at = (dx, dy) => (d.cells || []).find(c => c.dx === dx && c.dy === dy) || {};
    const shape = (dx, dy, kind, mask, what) => {
      const c = at(dx, dy);
      check(c.kind === kind && c.shape === mask, `${name}: ${what} (${dx},${dy}: ${c.kind || '없음'} ${c.shape})`);
    };
    shape(-6, 2, 'Joined', 6, '북서 모서리가 동·남으로 이어진다');
    shape(0, 2, 'Joined', 12, '북동 모서리가 남·서로 이어진다');
    shape(-3, 2, 'Joined', 14, '북쪽 줄의 T자');
    shape(-3, -1, 'Joined', 15, '가운데 십자');
    shape(-6, -1, 'Joined', 7, '서쪽 줄의 T자(북·동·남)');
    shape(-4, 2, 'Joined', 10, '가로 줄은 동·서');
    shape(-6, 1, 'Joined', 5, '세로 줄은 북·남');
    shape(-6, -4, 'Joined', 3, '남서 모서리가 문으로 이어진다');
    shape(-5, -4, 'Gate', 1, '남쪽 줄의 닫힌 가로 문');
    // The east gate is the tile the scene stands the player on, so it may already stand open (bit 2): only its run
    // (bit 1 clear, a north-south gate) is checked here; opening it by walking in is checked further down.
    { const c = at(0, 0); check(c.kind === 'Gate' && (c.shape & 1) === 0, `${name}: 동쪽 줄의 세로 문 (0,0: ${c.kind || '없음'} ${c.shape})`); }
    // The pen, the tree, the house and the lamp post are some thirty; what else stands round them varies with the world.
    check(d.props >= 30 && d.skipped === 0, `${name}: 서 있는 것을 다 그린다 (${d.props}개, 꾸밈 ${d.decor}, 뺀 것 ${d.skipped}, 그린 조각 ${d.renderers})`);
    check(d.atlasPages >= 1 && d.atlasPages <= 2 && d.atlasSprites > 10, `${name}: 그림은 아틀라스 몇 장에 모였다 (${d.atlasPages}장, 그림 ${d.atlasSprites})`);
    check(d.renderers <= (game.touch ? 250 : 400), `${name}: 상한 안 (${d.renderers})`);
    await game.shot('depth-pen', '이어진 울타리: 모서리·T자·십자·끝, 가로·세로 문');

    await game.send('depth at tree');
    await game.wait(600);
    d = await game.ask('depth');
    check(at(3, 2).alpha < 0.5 && d.faded >= 1, `${name}: 버섯 나무 뒤에 서면 갓이 흐려진다 (알파 ${at(3, 2).alpha}, 흐린 것 ${d.faded})`);
    await game.shot('depth-tree', '버섯 나무 뒤: 갓이 흐려진다');
    await game.send('depth at beside');
    await game.wait(600);
    d = await game.ask('depth');
    check(at(3, 2).alpha === 1, `${name}: 옆에 서면 갓은 그대로 (알파 ${at(3, 2).alpha})`);

    await game.send('depth at house');
    await game.wait(600);
    d = await game.ask('depth');
    check(at(2, -6).alpha < 0.5, `${name}: 집 뒤에 서면 지붕이 흐려진다 (알파 ${at(2, -6).alpha})`);
    await game.shot('depth-house', '집 뒤: 지붕이 흐려진다');
    // The setting by its real button: the game's menu, [설정], [물체 뒤 흐리게].
    if (game.touch) await game.press('메뉴');
    else await game.page.keyboard.press('Escape');
    await game.wait(300);
    check(await game.press('설정', '메뉴') && !!(await game.until(t => t.window === '설정', 2000)), `${name}: 메뉴의 [설정]`);
    const toggle = (await game.find(/^물체 뒤 흐리게: /))[0];
    check(!!toggle && /켜짐/.test(toggle.label), `${name}: [설정]에 [물체 뒤 흐리게: 켜짐] (${toggle ? toggle.label : '없음'})`);
    if (toggle) await game.press(toggle.label);
    await game.wait(300);
    const after = (await game.find(/^물체 뒤 흐리게: /))[0];
    check(!!after && /꺼짐/.test(after.label), `${name}: 누르면 꺼짐 (${after ? after.label : '없음'})`);
    await game.shot('depth-setting', '[설정]의 [물체 뒤 흐리게]');
    await game.page.keyboard.press('Escape');
    await game.until(t => t.window === '' && t.playing, 2000);
    await game.wait(400);
    d = await game.ask('depth');
    check(!d.fade && at(2, -6).alpha === 1 && d.faded === 0, `${name}: 끄면 집 뒤에서도 지붕이 그대로 (알파 ${at(2, -6).alpha})`);
    await game.shot('depth-house-off', '흐림을 끈 집 뒤');
    await game.send('depth fade on');

    await game.send('depth at behind');
    await game.wait(500);
    d = await game.ask('depth');
    check(d.selfOrder < at(-4, 2).order, `${name}: 울타리 바로 뒤에서는 울타리가 앞에 그려진다 (나 ${d.selfOrder}, 울타리 ${at(-4, 2).order})`);
    await game.shot('depth-behind', '울타리 바로 뒤: 다리가 가려진다');
    await game.send('depth at front');
    await game.wait(500);
    d = await game.ask('depth');
    check(d.selfOrder > at(-4, -4).order, `${name}: 울타리 바로 앞에서는 사람이 앞에 (나 ${d.selfOrder}, 울타리 ${at(-4, -4).order})`);
    await game.send('depth at gate');
    await game.wait(700);
    d = await game.ask('depth');
    shape(0, 0, 'Gate', 2, '세로 문 안에 서면 열린다');
    await game.shot('depth-gate', '세로 문 안: 문짝이 옆 칸 위로 열린다');
    await game.context.close();
  }
}

// The monsters' size classes (2026-11-24, Docs/BiomeRework.md B0b, Docs/Playtest.md sizes): a glow bat (S), a slime (M),
// a big slime (L) and a slime king (XL) side by side in a room, each standing where it fits, drawn at its own size
// (scale 1, its picture as wide as its class asks, a wider health bar for the big ones); in a narrow way an L or XL body
// is put only where it fits, never in rock; let go, they walk after the player and none stands in rock; and a swing
// lands on a big slime whose middle is out of a sword's reach but whose edge is in it. Pictures on the PC and the phone.
const SizeBands = { xs: [8, 12], s: [12, 18], m: [14, 20], l: [24, 32], xl: [40, 56] };

async function sizes(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 크기 등급 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip iron_sword; equip iron_armor; heal; probe on');

    // A room with room for all four east of its middle: up to six of the nearest pack rooms are tried.
    let seen = {}, room = '';
    for (let n = 0; n < 6; n++) {
      room = (await game.send(`clear; goto room pack any ${n}`)).join(' ');
      await game.wait(1200);
      await game.send('clear; scene sizes');
      await game.wait(900);
      seen = await game.ask('sizes');
      if ((seen.monsters || []).filter(m => ['glow_bat', 'slime', 'big_slime', 'slime_king'].includes(m.kind)).length >= 4) break;
    }
    const of = kind => (seen.monsters || []).find(m => m.kind === kind);
    for (const [kind, size, label] of [['glow_bat', 's', '빛 박쥐'], ['slime', 'm', '슬라임'], ['big_slime', 'l', '큰 슬라임'], ['slime_king', 'xl', '슬라임 왕']]) {
      const m = of(kind);
      check(!!m && m.size === size && m.fits && !m.inRock, `${name}: ${label}(${size.toUpperCase()})가 몸이 들어가는 자리에 선다 (${m ? `여유 ${m.room.toFixed(2)}/${m.need.toFixed(2)}, 바위 겹침 ${m.inRock}` : '없음'}, ${room})`);
      const [least, most] = SizeBands[size];
      check(!!m && m.drawn && m.scale === 1 && m.pixels >= least && m.pixels <= most,
        `${name}: ${label}의 그림이 늘리지 않은 제 크기다 (${m ? `${m.pixels}×${m.tall}px, 배율 ${m.scale}` : '없음'}, ${size.toUpperCase()} ${least}~${most}px)`);
    }
    const big = of('big_slime'), king = of('slime_king');
    check(!!big && !!king && king.bar > big.bar && big.bar >= 0.8, `${name}: 큰 몸일수록 체력 막대가 넓다 (L ${big && big.bar.toFixed(2)}, XL ${king && king.bar.toFixed(2)}칸)`);
    await game.send('mob big_slime hurt 0.3; mob slime_king hurt 0.3; mob slime hurt 0.3; mob glow_bat hurt 0.3');
    await game.wait(500);
    await game.shot('sizes-room', '방 안의 S·M·L·XL (빛 박쥐, 슬라임, 큰 슬라임, 슬라임 왕)과 체력 막대');

    // Let go: they come after the player; nobody stands in rock, the big ones keep to where they fit.
    const before = await game.ask('sizes');
    await game.send('monsters go');
    await game.wait(2500);
    const after = await game.ask('sizes');
    await game.shot('sizes-moving', '풀어 준 뒤 쫓아오는 큰 몸들');
    const moved = (after.monsters || []).filter(m => ['big_slime', 'slime_king'].includes(m.kind)).map(m => {
      const was = (before.monsters || []).find(b => b.id === m.id);
      return was ? Math.hypot(m.x - was.x, m.y - was.y) : 0;
    });
    check((after.monsters || []).every(m => !m.inRock), `${name}: 움직이는 동안 바위에 겹친 몸이 없다 (${(after.monsters || []).filter(m => m.inRock).map(m => m.kind).join(', ') || '없음'})`);
    check(moved.length >= 1 && moved.some(d => d > 0.5), `${name}: 큰 몸이 쫓아온다 (${moved.map(d => d.toFixed(1)).join(', ')}칸)`);

    // A narrow way: an L or XL is put only where it fits (back in a room near it, or nowhere).
    // The director leaves a character under its level alone (World.DirectorLevel), and goto narrow takes only the ways it works in.
    await game.send('monsters hold; clear; heal; xp 3000');
    let narrow = '';
    for (let n = 0; n < 4 && !/goto narrow at/.test(narrow); n++) narrow = (await game.send(`goto narrow ${n}`)).join(' ');
    await game.wait(1000);
    const here = await game.ask('sizes');
    const tries = [];
    for (const kind of ['slime', 'big_slime', 'slime_king']) tries.push((await game.send(`mob ${kind} spawn 0 0`)).join(' '));
    await game.wait(600);
    const narrowSeen = await game.ask('sizes');
    const bigs = (narrowSeen.monsters || []).filter(m => m.size === 'l' || m.size === 'xl');
    check(/goto narrow at/.test(narrow), `${name}: 좁은 길로 간다 (${narrow}, 여유 ${here.here})`);
    check(bigs.every(m => m.fits && !m.inRock), `${name}: 좁은 길에서 큰 몸은 들어가는 자리에만 선다 (${bigs.map(m => `${m.kind} 여유 ${m.room.toFixed(2)}`).join(', ') || '둘 다 자리 없음'}; ${tries.map(t => t.replace(/^ok mob /, '')).join(' / ')})`);
    await game.shot('sizes-narrow', '좁은 길: 슬라임은 길에, 큰 몸은 들어가는 곳에만(또는 없음)');

    // A swing at a big slime whose middle is past a sword's reach but whose edge is in it.
    await game.send('clear; heal');
    await game.send('goto room pack any 0');
    await game.wait(900);
    await game.send('clear; mob big_slime spawn 2.05 0');
    await game.wait(300);
    const target = ((await game.ask('sizes')).monsters || []).find(m => m.kind === 'big_slime');
    await game.send('attack on 1 0');
    await game.wait(700);
    await game.send('attack off');
    const struck = ((await game.ask('sizes')).monsters || []).find(m => m.kind === 'big_slime');
    check(!!target && !!struck && struck.health < struck.maxHealth,
      `${name}: 가장자리가 닿는 큰 슬라임을 벤다 (가운데까지 ${target ? target.distance.toFixed(2) : '?'}칸, 틈 ${target ? target.gap.toFixed(2) : '?'}칸, 생명력 ${struck ? Math.round(struck.health) : '?'}/${struck ? struck.maxHealth : '?'})`);
    await game.shot('sizes-edge', '가장자리를 베인 큰 슬라임');
    await game.send('clear');
    await game.context.close();
  }
}

// The first two biomes' monsters and rules (2026-11-24, Docs/BiomeRework.md B1b, Docs/Playtest.md b1mobs): the new kinds
// in a row in a room out in the world, each drawn at its size; a puffball that bursts into a spore cloud which fills a
// hurt myconid (green numbers) and hazes the screen of a player in it; rats that come to the edge of a torch's light and
// no nearer; rats out of the timbers of a dirt cave way after the dust. The spawn village sets monsters back outside its
// edge, so all of it is done in rooms out in the world, and the director leaves a character under level 5 alone (xp 3000).
// Pictures on the PC and the phone.
async function b1mobs(browser) {
  const kinds = [['cave_rat', 'xs', '동굴 쥐'], ['puffball', 's', '포자 주머니'], ['armored_beetle', 'm', '철갑 딱정벌레'], ['glow_shooter', 's', '빛 가시 버섯'],
    ['myconid_captain', 'm', '버섯 지휘관'], ['big_beetle', 'l', '큰 딱정벌레'], ['cap_giant', 'l', '갓 거인'], ['slime_mother', 'xl', '어미 슬라임'],
    ['mycelium_mother', 'xl', '균사 어미']];
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 첫 두 생물군계의 몬스터 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip iron_sword; equip iron_armor; heal; probe on; xp 3000');

    // The new kinds in a row: up to six of the nearest pack rooms are tried for one that holds them all.
    let seen = {}, room = '';
    for (let n = 0; n < 6; n++) {
      room = (await game.send(`clear; goto room pack any ${n}`)).join(' ');
      await game.wait(1200);
      await game.send('clear; scene b1monsters');
      await game.wait(900);
      seen = await game.ask('b1');
      if (kinds.every(([kind]) => (seen.monsters || []).some(m => m.kind === kind))) break;
    }
    for (const [kind, size, label] of kinds) {
      const m = (seen.monsters || []).find(x => x.kind === kind);
      const [least, most] = SizeBands[size];
      check(!!m && m.size === size && m.drawn && m.pixels >= least && m.pixels <= most,
        `${name}: ${label}(${size.toUpperCase()})가 제 크기로 그려진다 (${m ? `${m.pixels}px` : '없음'}, ${least}~${most}px, ${room})`);
    }
    await game.shot('b1mobs-lineup', '새 몬스터 줄: 쥐, 포자 주머니, 철갑 딱정벌레, 빛 가시 버섯, 버섯 지휘관, 큰 딱정벌레, 갓 거인, 어미 슬라임, 균사 어미');

    // A puffball bursts into a cloud; a hurt myconid in it fills, with green numbers; the player in it sees a haze.
    await game.send('clear; heal; goto room pack any 0');
    await game.wait(900);
    await game.send('clear; scene spores');
    await game.wait(1300);
    const burst = await game.ask('b1');
    const hurt = (burst.monsters || []).find(m => m.kind === 'myconid');
    check((burst.clouds || []).length >= 1, `${name}: 포자 주머니가 터져 구름이 남는다 (구름 ${(burst.clouds || []).length}, ${(burst.clouds || []).map(c => `반지름 ${c.radius.toFixed(1)}`).join(', ')})`);
    await game.shot('b1mobs-cloud', '포자 주머니가 터진 구름과 그 안의 버섯 병정');
    await game.wait(1500);
    const filled = await game.ask('b1');
    const later = (filled.monsters || []).find(m => m.kind === 'myconid');
    // The cloud may have thinned out by the second look on a slow phone: it was in it at the first.
    check(!!hurt && !!later && hurt.inCloud && later.health > hurt.health,
      `${name}: 구름 안의 몬스터가 찬다 (${hurt ? Math.round(hurt.health) : '?'} → ${later ? Math.round(later.health) : '?'}/${later ? later.maxHealth : '?'})`);
    check(filled.greenNumbers > burst.greenNumbers || filled.greenNumbers > 0, `${name}: 찬 만큼 초록 숫자가 뜬다 (${filled.greenNumbers})`);
    await game.shot('b1mobs-heal', '구름 안에서 차오르는 버섯 병정(초록 숫자)');
    // The puffball went off beside the player, so the player stands in its cloud too.
    check(burst.haze === true || filled.haze === true, `${name}: 구름 안의 플레이어 화면에 초록 안개 (${burst.haze}, ${filled.haze})`);
    await game.shot('b1mobs-haze', '포자 구름 안: 화면 가장자리의 초록 안개');

    // Rats and a torch: they stop at the edge of its light.
    await game.send('clear; heal; goto room pack any 1');
    await game.wait(900);
    await game.send('clear; heal; scene torch');
    await game.wait(4500);
    const lit = await game.ask('b1');
    const rats = (lit.monsters || []).filter(m => m.kind === 'cave_rat');
    const nearest = rats.length ? Math.min(...rats.map(m => m.distance)) : 0;
    check(rats.length >= 3 && rats.every(m => !m.lit) && rats.some(m => m.state !== 'Idle'),
      `${name}: 쥐가 횃불 빛 안으로 들어오지 않는다 (쥐 ${rats.length}, 빛 안 ${rats.filter(m => m.lit).length}, 가장 가까운 ${nearest.toFixed(1)}칸, 플레이어 빛 안 ${lit.playerLit})`);
    check(nearest > 4, `${name}: 쥐가 빛 가장자리에서 기다린다 (${nearest.toFixed(1)}칸)`);
    await game.shot('b1mobs-torch', '횃불 빛 가장자리에서 멈춘 쥐 떼');

    // The timber ambush: dust off a dirt cave way's side, then rats.
    await game.send('monsters hold; clear; heal');
    let way = '';
    for (let n = 0; n < 4 && !/goto timber at/.test(way); n++) way = (await game.send(`goto timber ${n}`)).join(' ');
    await game.wait(1000);
    const sprung = (await game.send('director timber')).join(' ');
    await game.wait(350);
    await game.shot('b1mobs-timber-dust', '갱목 매복: 통로 옆에서 먼지가 떨어진다');
    await game.wait(1100);
    const ambush = await game.ask('b1');
    const came = (ambush.monsters || []).filter(m => m.kind === 'cave_rat' && m.distance < 12);
    check(/ok director timber/.test(sprung) && came.length >= 3 && came.length <= 5,
      `${name}: 흙 동굴 통로에서 쥐 3~5마리가 튀어나온다 (${way}; ${sprung}; 쥐 ${came.length})`);
    await game.shot('b1mobs-timber', '갱목 매복으로 나온 쥐 떼');
    await game.send('clear');
    await game.context.close();
  }
}

// The biomes' looks (2026-11-24, Docs/BiomeRework.md 묶음 B1a, Docs/Playtest.md biomes), on a PC and a phone held upright:
// a room of the dirt cave and one of the mushroom forest, each with the biome's own set laid round the player ("scene
// biomes": one of each prop, a lit lamp or a giant cap, the places' tree). Read from the view: every prop of the biome
// stands and is drawn as a standing thing within the cap; the biome's light colour (none in the dirt cave, lime in the
// forest) and its own sound bed; motes and critters alive and within their caps; a swing at the unlit lamp lights it
// and the player then stands in its light; a
// swing at the spore sac bursts it into a cloud; walking through swaying decor rustles it. Whether the biomes feel
// their own, how the beds sound and how the rustle feels are the person's.
const BiomeSets = {
  cave: { name: '흙 동굴', id: 'Cave', room: 'cave', tint: '', ambience: 'DirtCave', kinds: ['Stalagmite', 'PitProp', 'TippedCart', 'OreSack', 'UnlitLamp', 'Boulder', 'CaveIn', 'LitLamp'], critters: ['Cricket', 'Mouse', 'LampMoth'] },
  mushroom: { name: '버섯 숲', id: 'Mushroom', room: 'mushroom', tint: '#A8F06A', ambience: 'Spores', kinds: ['PillarCap', 'ShelfStump', 'SporeSac', 'GlowCaps', 'FallenLog', 'GiantCap'], critters: ['Firefly', 'Snail', 'SporeMoth'] },
  // 묶음 B2a: the ice cave and the sand cave. hit: a prop a swing breaks (the word of "biomes at", its tile); behind: a
  // tall one whose top fades with the player behind it.
  ice: { name: '얼음 동굴', id: 'Ice', room: 'ice', tint: '#A8DCFF', ambience: 'Frost', kinds: ['IceSpike', 'FrozenBush', 'SnowDrift', 'IceCrystals', 'IcePillar', 'FrozenFall'], critters: ['SnowHare', 'IceMoth'],
    hit: ['crystal', 'IceCrystals', '얼음 결정 무리'], behind: ['pillar', 'IcePillar', '얼음 기둥'] },
  sand: { name: '모래 동굴', id: 'Sand', room: 'sand', tint: '#FFD28A', ambience: 'Dunes', kinds: ['CaveCactus', 'Skull', 'BrokenUrn', 'SandstonePillar', 'RibArch', 'BuriedColumn'], critters: ['Lizard', 'Scarab'],
    hit: ['urn', 'BrokenUrn', '깨진 항아리'], behind: ['ribs', 'RibArch', '화석 갈비뼈'] },
  // 묶음 B3a: the crystal cave and the underground lake (their props stand in worlds of version 6 on). The crystal cave's
  // light breathes between its tint and tintOther; the lake's set has a pool with the islet, reeds and lily pads.
  crystal: { name: '수정 동굴', id: 'Crystal', room: 'crystal', tint: '#FF8AD8', tintOther: '#8AF0FF', ambience: 'Chimes',
    kinds: ['CrystalCluster', 'CrystalSpire', 'ResonantCrystal', 'CrackedGeode', 'CrystalMass', 'LeaningCrystal'], critters: ['CrystalSnail', 'GlitterMoth'],
    hit: ['cluster', 'CrystalCluster', '결정 무리'], behind: ['leaning', 'LeaningCrystal', '기울어진 결정 기둥'] },
  lake: { name: '지하 호수', id: 'Lake', room: 'lake', tint: '#70E6D8', ambience: 'Lakeside', pool: true,
    kinds: ['MossRock', 'Coral', 'GiantClam', 'ShellHeap', 'Wreckage', 'MossIsle'], critters: ['Frog', 'MarshFly', 'FishShadow'],
    hit: ['clam', 'GiantClam', '대왕 조개'] },
  // 묶음 B4a: the lava zone and the void abyss (their props stand in worlds of version 7 on). flicker: the light is its
  // tint dimmed and brightened (every reading in the tint's own proportions; steady: it may hold one value for a while);
  // lavaPool: the set has a pool of lava with the rock in it and blisters of cooled lava at its edge; still: none of its
  // decor sways; reach: every light reaches this much of its radius.
  lava: { name: '용암 지대', id: 'Lava', room: 'lava', tint: '#FF7A30', flicker: [0xFF, 0x7A, 0x30], ambience: 'Forge', lavaPool: true, still: true,
    kinds: ['ObsidianSpike', 'FireBush', 'SlagHeap', 'CooledBoulder', 'BasaltColumns', 'LavaRock'], critters: ['FireNewt', 'EmberMoth'],
    hit: ['bush', 'FireBush', '불 피는 덤불'], behind: ['columns', 'BasaltColumns', '현무암 기둥 무리'] },
  abyss: { name: '공허의 심연', id: 'Abyss', room: 'abyss', tint: '#401D73', flicker: [0x6A, 0x30, 0xC0], steady: true, ambience: 'Abyss', reach: 0.7,
    kinds: ['VoidCrystal', 'TwistedVine', 'ObeliskShard', 'ChainPost', 'FloatingRock', 'ShatteredPillar'], critters: ['VoidJelly', 'ShadowMoth'],
    hit: ['vine', 'TwistedVine', '뒤틀린 덩굴'], behind: ['shattered', 'ShatteredPillar', '부서진 공허 기둥'] },
};

async function biomes(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 생물군계의 모습 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('probe on; monsters hold; heal');
    for (const key of ['cave', 'mushroom', 'ice', 'sand', 'crystal', 'lake', 'lava', 'abyss']) {
      const set = BiomeSets[key];
      // The room as the generator made it first (a new world is version 3: its own props stand in it), then the set.
      const went = (await game.send(`clear; goto room pack ${set.room} 1`)).join(' ');
      await game.wait(2500);
      let b = await game.ask('biomes');
      await game.shot(`biomes-${key}-room`, `${set.name}의 방 그대로(생성기 ${b.generator}판)`);
      await game.send('scene biomes');
      await game.wait(2500);
      b = await game.ask('biomes');
      check(b.biome === set.id, `${name}: ${set.name}의 방에 섰다 (${b.biome}, ${went})`);
      check(b.generator >= 3, `${name}: 새 월드는 생성기 3판이다 (${b.generator})`);
      const missing = set.kinds.filter(k => !(b.kinds || {})[k]);
      check(missing.length === 0, `${name}: ${set.name}의 소품이 모두 서 있다 (없는 것: ${missing.join(', ') || '없음'})`);
      const flat = (b.cells || []).filter(c => c.kind !== 'Prop');
      check((b.cells || []).length >= set.kinds.length && flat.length === 0, `${name}: 소품은 칸에 꽉 찬 타일이 아니라 서 있는 물체로 그려진다 (${(b.cells || []).length}개, 아닌 것 ${flat.length})`);
      check(b.props >= set.kinds.length && b.skipped === 0 && b.renderers <= (game.touch ? 250 : 400), `${name}: 서 있는 것을 상한 안에서 다 그린다 (소품 ${b.props}, 꾸밈 ${b.decor}, 조각 ${b.renderers}, 뺀 것 ${b.skipped})`);
      check((b.tint || '') === set.tint, `${name}: ${set.name}의 빛 색 (${b.tint || '없음'}, 기대 ${set.tint || '없음'})`);
      if (set.tintOther) {
        // 묶음 B3a: the crystal cave's light breathes between pink and sky, dimming as it turns: a few readings over
        // some seconds differ, and none is the violet between the two (red and blue both high, green low).
        const seenTints = new Set();
        for (let i = 0; i < 6; i++) {
          seenTints.add((await game.ask('biomes')).tintNow || '');
          await game.wait(900);
        }
        // A reading is the pink or the sky dimmed (its channels in their proportions); anything else is a mix of the two,
        // the lavender the decision keeps out. (The old test called pink itself violet: red and blue both high.)
        const violet = [...seenTints].filter(t => /^#[0-9A-F]{6}$/.test(t)).filter(t => {
          const r = parseInt(t.slice(1, 3), 16), g = parseInt(t.slice(3, 5), 16), bl = parseInt(t.slice(5, 7), 16);
          const pink = r > 0 && Math.abs(g / r - 0x8A / 0xFF) < 0.08 && Math.abs(bl / r - 0xD8 / 0xFF) < 0.08;
          const sky = bl > 0 && Math.abs(r / bl - 0x8A / 0xFF) < 0.08 && Math.abs(g / bl - 0xF0 / 0xFF) < 0.08;
          return !pink && !sky;
        });
        check(b.tintOther === set.tintOther && seenTints.size >= 3 && violet.length === 0,
          `${name}: ${set.name}의 빛이 분홍과 하늘 사이로 숨 쉰다 (다른 쪽 ${b.tintOther}, 읽은 색 ${[...seenTints].join(' ')}, 보라 ${violet.length})`);
      }
      if (set.flicker) {
        // 묶음 B4a: the lava zone's orange flickers and the abyss's violet ebbs: every reading over some seconds is the
        // biome's colour dimmed (each channel in the colour's own proportion to its strongest, never another hue), and
        // the lava zone's readings differ.
        const readings = new Set();
        for (let i = 0; i < 6; i++) {
          readings.add((await game.ask('biomes')).tintNow || '');
          await game.wait(900);
        }
        const top = Math.max(...set.flicker);
        const off = [...readings].filter(t => {
          if (!/^#[0-9A-F]{6}$/i.test(t)) return true;
          const c = [parseInt(t.slice(1, 3), 16), parseInt(t.slice(3, 5), 16), parseInt(t.slice(5, 7), 16)];
          const most = Math.max(...c);
          return most === 0 || c.some((v, i) => Math.abs(v / most - set.flicker[i] / top) > 0.08);
        });
        check(off.length === 0 && (set.steady || readings.size >= 3),
          `${name}: ${set.name}의 빛이 제 색 그대로 밝아졌다 어두워진다 (읽은 색 ${[...readings].join(' ')}, 다른 색 ${off.length})`);
      }
      if (set.lavaPool) {
        // The set's pool of lava, the rock standing in it, and the client's cover on its edge.
        check(b.lava >= 6 && b.bubbles + b.rafts >= 1, `${name}: 용암 가에 식은 용암 거품이 놓인다 (용암 ${b.lava}칸, 거품 ${b.bubbles}, 껍질 조각 ${b.rafts})`);
      }
      if (set.reach) check(Math.abs(b.lightReach - set.reach) < 0.01, `${name}: ${set.name}에서는 빛이 ${set.reach}배만 닿는다 (${b.lightReach})`);
      if (set.pool) {
        // 묶음 B3a: the set's pool, the islet standing in it, and the client's cover on its edge.
        check(b.pools >= 6 && b.reeds + b.pads >= 1, `${name}: 물가에 갈대·연잎이 놓인다 (물 ${b.pools}칸, 갈대 ${b.reeds}, 연잎 ${b.pads})`);
      }
      check(b.ambience === set.ambience, `${name}: ${set.name}의 환경음이 깔린다 (${b.ambience})`);
      check(b.trees >= 1, `${name}: 장소의 큰 나무 자리 (${b.trees})`);
      // Motes and critters come in over a few seconds; the caps are never passed.
      let seen = await game.ask('biomes');
      for (let tries = 0; tries < 18 && !(seen.motes > 0 && seen.critters > 0); tries++) {
        await game.wait(500);
        seen = await game.ask('biomes');
      }
      check(seen.motes > 0 && seen.motes <= seen.moteCap, `${name}: 입자가 떠다닌다, 상한 안 (${seen.motes}/${seen.moteCap})`);
      check(seen.critters > 0 && seen.critters <= seen.critterCap, `${name}: 작은 생물이 있다, 상한 안 (${seen.critters}/${seen.critterCap}: ${seen.critterKinds})`);
      // Near a border the next biome's kinds are about too (the phone's forest room touches the dirt cave): each critter
      // must stand where its own biome is, and the set's own kinds must be among them.
      const own = (seen.critterKinds || '').split(',').filter(k => set.critters.includes(k));
      check(own.length > 0 && seen.critterAstray === 0, `${name}: 생물마다 제 생물군계에 있다 (${seen.critterKinds || '없음'}, 다른 곳 ${seen.critterAstray})`);
      await game.shot(`biomes-${key}`, `${set.name}: 소품 한 벌, 꾸밈, 작은 생물, 빛`);

      if (key === 'cave') {
        // The unlit lamp: one swing lights it, and it lights where the player stands.
        const before = await game.ask('biomes');
        const at = (await game.send('biomes at lamp')).join(' ');
        await game.wait(500);
        await game.send('attack on 0 1');
        await game.wait(900);
        await game.send('attack off');
        await game.wait(600);
        const after = await game.ask('biomes');
        check(/ok biomes at lamp/.test(at) && after.lit === before.lit + 1 && after.unlit === before.unlit - 1,
          `${name}: 꺼진 등잔을 치면 불이 붙는다 (켜진 것 ${before.lit}→${after.lit}, 꺼진 것 ${before.unlit}→${after.unlit}; ${at})`);
        check(after.litHere === true, `${name}: 켠 등잔의 빛 안에 서 있다 (${after.litHere})`);
        await game.shot('biomes-cave-lamp', '불을 붙인 등잔');
      } else if (set.hit) {
        // 묶음 B2a: a swing breaks the biome's breakable prop, and a tall one's top fades with the player behind it.
        const [word, type, label] = set.hit;
        // No monster in the way of the swing (sand scarabs crowded the urn once, 2026-11-25).
        await game.send('monsters hold; clear');
        const before = await game.ask('biomes');
        const at = (await game.send(`biomes at ${word}`)).join(' ');
        await game.wait(500);
        await game.send('attack on 0 1');
        await game.wait(1500);
        await game.send('attack off');
        await game.wait(300);
        const after = await game.ask('biomes');
        check(new RegExp(`ok biomes at ${word}`).test(at) && ((after.kinds || {})[type] || 0) < ((before.kinds || {})[type] || 0),
          `${name}: ${label}을(를) 치면 부서진다 (${(before.kinds || {})[type] || 0}→${(after.kinds || {})[type] || 0}; ${at})`);
        await game.shot(`biomes-${key}-hit`, `${label}을(를) 친 뒤`);
        // The lake has no tall prop on the floor (its islet stands in the water).
        if (!set.behind) continue;
        const [tallWord, tallType, tallLabel] = set.behind;
        const went = (await game.send(`biomes at ${tallWord}`)).join(' ');
        await game.wait(700);
        const behind = await game.ask('biomes');
        // The one the player stands behind: of that kind within nine tiles, the most faded (another standing in view is
        // whole and came first in the list on the PC, 2026-11-24).
        const tall = (behind.cells || []).filter(c => c.type === tallType).sort((a, b) => a.alpha - b.alpha)[0] || {};
        check(/ok biomes at/.test(went) && tall.alpha < 0.9, `${name}: ${tallLabel} 뒤에 서면 위쪽이 흐려진다 (알파 ${tall.alpha}; ${went})`);
        await game.shot(`biomes-${key}-behind`, `${tallLabel} 뒤: 위쪽이 흐려진다`);
      } else {
        // The spore sac: a swing bursts it into the cloud that fills monsters.
        const before = await game.ask('biomes');
        const at = (await game.send('biomes at sac')).join(' ');
        await game.wait(500);
        await game.send('attack on 0 1');
        await game.wait(900);
        await game.send('attack off');
        await game.wait(300);
        const after = await game.ask('biomes');
        check(/ok biomes at sac/.test(at) && ((after.kinds || {}).SporeSac || 0) < ((before.kinds || {}).SporeSac || 0) && after.clouds >= 1,
          `${name}: 포자 주머니를 치면 터져 구름이 된다 (주머니 ${(before.kinds || {}).SporeSac || 0}→${(after.kinds || {}).SporeSac || 0}, 구름 ${after.clouds}; ${at})`);
        await game.shot('biomes-mushroom-sac', '터진 포자 주머니의 구름');
        // Behind the giant cap its cap fades.
        const cap = (after.cells || []).find(c => c.type === 'GiantCap');
        if (cap) {
          await game.send('biomes at cap');
          await game.wait(700);
          const behind = await game.ask('biomes');
          const now = (behind.cells || []).find(c => c.type === 'GiantCap') || {};
          check(now.alpha < 0.5, `${name}: 거대 갓 뒤에 서면 갓이 흐려진다 (알파 ${now.alpha})`);
          await game.shot('biomes-mushroom-cap', '거대 갓 뒤: 갓이 흐려진다');
        } else check(false, `${name}: 거대 갓이 없다`);
      }
      // Brushing through what sways (the lava zone's cover is ash, stone and crust: none of it sways).
      if (set.still) continue;
      const still = await game.ask('biomes');
      const grass = (await game.send('biomes at grass')).join(' ');
      await game.wait(300);
      await game.send('face off');
      // A step east through it: the key on the PC, the left stick on the phone.
      if (game.touch) {
        const box = await game.canvas();
        await game.drag(box.left + box.width * 0.2, box.top + box.height * 0.75, 60, 0, 700);
      } else {
        await game.page.keyboard.down('d');
        await game.wait(600);
        await game.page.keyboard.up('d');
      }
      await game.wait(200);
      const swayed = await game.ask('biomes');
      check(/ok biomes at grass/.test(grass) && swayed.rustled > still.rustled, `${name}: 스치면 흔들린다 (${still.rustled}→${swayed.rustled}; ${grass})`);
    }
    await game.send('clear');
    await game.context.close();
  }
}

// The places in each biome's look and the biomes' landmarks (2026-11-24, Docs/BiomeRework.md 묶음 B1c, Docs/Playtest.md
// places), on a PC and a phone held upright: in a room of the dirt cave and one of the mushroom forest, "scene places"
// lays a cottage, a cabin, a well, a lamp post, a signpost, a bench, a flowerbed and crates, and the biome's landmarks
// (the miner's hut with its fenced yard and a drift's frame under rock; a wide fairy ring and a small one). Read from
// the view: each redrawn thing is drawn in that biome's look as a standing thing, the landmarks stand, the cottage's
// roof fades with the player behind it, a ring's cap is walked through, and the player is taken to the nearest hut,
// frame and ring the generator itself laid. Whether the camp and the cap houses look their biomes' is the pictures'.
const PlaceSets = {
  cave: { name: '흙 동굴', id: 'Cave', room: 'cave', look: 1, marks: ['MinerHut', 'MineFrame'], real: [['hut', 'huts', '옛 광부 오두막'], ['frame', 'frames', '갱도 입구 틀']] },
  mushroom: { name: '버섯 숲', id: 'Mushroom', room: 'mushroom', look: 2, marks: ['RingCap'], real: [['ring', 'rings', '요정 고리']] },
  // 묶음 B2a (the landmarks are in worlds of version 5 on).
  ice: { name: '얼음 동굴', id: 'Ice', room: 'ice', look: 3, marks: ['FrozenBeast', 'IceColumn'], real: [['beast', 'beasts', '얼음 속 짐승'], ['ruin', 'ruins', '얼음 성 잔해']] },
  sand: { name: '모래 동굴', id: 'Sand', room: 'sand', look: 4, marks: ['TempleFront', 'GiantSkull'], real: [['temple', 'temples', '묻힌 신전 정면'], ['skull', 'skulls', '거대 화석 두개골']] },
  // 묶음 B3a (the landmarks are in worlds of version 6 on).
  crystal: { name: '수정 동굴', id: 'Crystal', room: 'crystal', look: 5, marks: ['GiantGeode', 'ArchPier', 'CrystalArch'], real: [['geode', 'geodes', '거대 정동'], ['arch', 'arches', '수정 아치']] },
  lake: { name: '지하 호수', id: 'Lake', room: 'lake', look: 6, marks: ['SunkenBoat', 'OldWheel'], real: [['boat', 'boats', '가라앉은 배'], ['wheel', 'wheels', '옛 물레방아']] },
  // 묶음 B4a (the landmarks are in worlds of version 7 on).
  lava: { name: '용암 지대', id: 'Lava', room: 'lava', look: 7, marks: ['FallenChimney', 'GiantAnvil'], real: [['chimney', 'chimneys', '쓰러진 대장간 굴뚝'], ['anvil', 'anvils', '거대 모루']] },
  abyss: { name: '공허의 심연', id: 'Abyss', room: 'abyss', look: 8, marks: ['BrokenGate', 'StarAltar'], real: [['gate', 'gates', '깨진 문'], ['altar', 'altars', '별 제단']] },
};
const PlaceLooks = ['Cottage', 'Cabin', 'Well', 'LampPost', 'Signpost', 'Bench', 'Flowerbed', 'Crates'];

async function places(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 장소의 생물군계 모습과 랜드마크 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('probe on; monsters hold; heal');
    for (const key of ['cave', 'mushroom', 'ice', 'sand', 'crystal', 'lake', 'lava', 'abyss']) {
      const set = PlaceSets[key];
      // A room whose whole scene stands in its biome: the laid things take the look of the biome under each, so a room by
      // another biome's edge (the phone's crystal room touched the sand cave) shows that one's on some.
      let went = '', p = null;
      for (let n = 1; n <= 4; n++) {
        went = (await game.send(`clear; goto room pack ${set.room} ${n}`)).join(' ');
        await game.wait(2000);
        await game.send('scene places');
        await game.wait(2500);
        p = await game.ask('places');
        const laid = (p.cells || []).filter(c => PlaceLooks.includes(c.type));
        if (laid.length >= PlaceLooks.length && laid.every(c => c.shape === set.look)) break;
      }
      check(p.biome === set.id, `${name}: ${set.name}의 방에 섰다 (${p.biome}, ${went})`);
      check(p.generator >= (key === 'lava' || key === 'abyss' ? 7 : key === 'crystal' || key === 'lake' ? 6 : key === 'ice' || key === 'sand' ? 5 : 4),
        `${name}: 새 월드는 생성기 7판이다(랜드마크는 4판부터, 얼음·모래의 것은 5판부터, 수정·호수의 것은 6판부터, 용암·심연의 것은 7판부터, ${p.generator})`);
      const cells = p.cells || [];
      const looks = cells.filter(c => PlaceLooks.includes(c.type));
      const missing = PlaceLooks.filter(t => !looks.some(c => c.type === t));
      check(missing.length === 0, `${name}: 장소의 건물·꾸밈 여덟이 서 있다 (없는 것: ${missing.join(', ') || '없음'})`);
      const wrong = looks.filter(c => c.shape !== set.look || c.kind !== 'Prop');
      check(looks.length >= PlaceLooks.length && wrong.length === 0,
        `${name}: 모두 ${set.name}의 그림으로, 서 있는 물체로 그려진다 (${looks.length}개, 아닌 것: ${wrong.map(c => `${c.type}:${c.shape}/${c.kind}`).join(', ') || '없음'})`);
      const marks = cells.filter(c => set.marks.includes(c.type));
      const absent = set.marks.filter(t => !marks.some(c => c.type === t));
      check(absent.length === 0 && marks.every(c => c.kind === 'Prop'), `${name}: ${set.name}의 랜드마크가 서 있다 (${marks.length}칸, 없는 것: ${absent.join(', ') || '없음'})`);
      check(p.skipped === 0 && p.renderers <= (game.touch ? 250 : 400), `${name}: 서 있는 것을 상한 안에서 다 그린다 (조각 ${p.renderers}, 뺀 것 ${p.skipped})`);
      await game.shot(`places-${key}`, `${set.name}: 장소의 건물·꾸밈과 랜드마크`);

      // Behind the cottage its roof fades.
      await game.send('places at behind');
      await game.wait(900);
      p = await game.ask('places');
      const cottage = (p.cells || []).find(c => c.type === 'Cottage');
      check(cottage && cottage.alpha < 0.9, `${name}: 집 뒤에 서면 지붕이 흐려진다 (${cottage ? cottage.alpha : '집 없음'})`);
      await game.shot(`places-${key}-behind`, `${set.name}: 집 뒤에 섰다`);

      if (key === 'mushroom') {
        // A ring's cap is walked through: the player stands on its tile.
        const at = (await game.send('places at cap')).join(' ');
        await game.wait(600);
        p = await game.ask('places');
        check(/ok places at cap/.test(at) && p.under === 'RingCap' && p.solidUnder === false, `${name}: 요정 고리의 버섯은 지나간다 (${p.under}, 막힘 ${p.solidUnder}; ${at})`);
        await game.shot('places-mushroom-cap', '요정 고리의 갓 위에 섰다');
      }

      if (key === 'crystal') {
        // 묶음 B3a: the arch's span stands over a tile that is walked: the player stands under it.
        const at = (await game.send('places at under')).join(' ');
        await game.wait(600);
        p = await game.ask('places');
        check(/ok places at under/.test(at) && p.under === 'CrystalArch' && p.solidUnder === false, `${name}: 수정 아치 아래로 지나간다 (${p.under}, 막힘 ${p.solidUnder}; ${at})`);
        await game.shot('places-crystal-under', '수정 아치 아래에 섰다');
      }

      // The ones the generator laid (worlds of version 4 on), when this world has any (they are rare).
      for (const [word, count, label] of set.real) {
        if (!(p[count] > 0)) {
          note(`- ${name}: 이 월드에는 ${label}이(가) 없다 (${p[count]})`);
          continue;
        }
        const at = (await game.send(`places at ${word}; clear`)).join(' ');
        await game.wait(2500);
        check(/ok places at/.test(at), `${name}: 생성기가 놓은 ${label}에 갔다 (월드에 ${p[count]}곳; ${at})`);
        await game.shot(`places-${key}-${word}`, `생성기가 놓은 ${label}`);
      }
    }
    await game.send('clear');
    await game.context.close();
  }
}

// The rest of B1 (2026-11-24, Docs/BiomeRework.md 묶음 B1c, Docs/Playtest.md b1c), on a PC and a phone held upright: a
// camp's trapdoor shut (its button says what opens it and cannot be pressed), the camp's band felled and the trapdoor open,
// its own button pressed for real and down into the cellar of its biome; the abandoned mine by the dirt cave's gate (its
// torches in the mine's amber), a pack room with its big body and the slime mother in person in the boss room; a lair's
// mid-boss under its own name; a big beetle's charge smashing a stalagmite. How the cellar, the mine and the lair feel to
// play, and whether the gate's light reads, are the person's.
async function b1c(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 지하실·갱도·굴·부수기 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on; xp 3000');
    const start = await game.ask('b1c');
    const mineGate = (start.gates || []).find(g => !g.cellar && g.dungeon === 'abandoned_mine');
    const denGate = (start.gates || []).find(g => !g.cellar && g.dungeon === 'spore_depths');
    check(!!mineGate && mineGate.master === 'slime_mother' && mineGate.light === '#FFB060' && !!denGate && denGate.master === 'mycelium_mother' && denGate.light === '#A8F06A',
      `${name}: 흙 동굴 문은 버려진 갱도(어미 슬라임), 버섯 숲 문은 포자 굴(균사 어미), 문 방의 불 색 (${mineGate ? mineGate.light : '-'}, ${denGate ? denGate.light : '-'})`);
    check(start.cellars >= 1, `${name}: 새 월드의 정예 야영지에 뚜껑 문이 있다 (${start.cellars})`);
    check((start.lairs || []).length >= 1, `${name}: 중간 보스의 굴이 있다 (${(start.lairs || []).map(l => `${l.biome} ${l.boss}`).join(', ')})`);

    // A camp's trapdoor, shut: its button says what opens it.
    await game.send('clear; scene cellar');
    await game.wait(1500);
    const shut = await game.ask('b1c');
    const locked = (await game.buttons()).find(b => /잠긴 뚜껑 문/.test(b.label));
    check(shut.cellarTile === 'Trapdoor' && shut.clientCellarTile === 'Trapdoor' && shut.clientGateNear === shut.cellar && !!locked,
      `${name}: 닫힌 뚜껑 문 곁, 단추는 [${locked ? locked.label : '없음'}] (호스트 ${shut.cellarTile}, 화면 ${shut.clientCellarTile})`);
    await game.shot('b1c-trapdoor', '정예 야영지의 닫힌 뚜껑 문과 잠긴 단추');
    // Its band falls: the trapdoor opens on the host and the screen.
    await game.send('monsters go');
    await game.wait(600);
    const fell = (await game.send('b1c fell')).join(' ');
    const opened = await game.until(b => b.cellarTile === 'OpenTrapdoor' && b.clientCellarTile === 'OpenTrapdoor', 4000, () => game.ask('b1c'));
    check(!!opened && opened.cellarOpen, `${name}: 야영지의 대장이 쓰러지면 뚜껑 문이 열린다 (${fell}; ${opened ? opened.clientCellarTile : '그대로'})`);
    await game.send('monsters hold; clear; heal');
    await game.wait(400);
    await game.shot('b1c-trapdoor-open', '열린 뚜껑 문과 [지하실 들어가기]');
    const down = (await game.buttons()).find(b => /지하실 들어가기/.test(b.label));
    check(!!down && await game.press(down.label), `${name}: [${down ? down.label : '지하실 단추 없음'}]를 누른다`);
    const cellar = await game.until(d => d.inPocket && d.clientInPocket && d.run, 6000, () => game.ask('dungeon'));
    check(!!cellar && cellar.run.id === 'cellar' && /지하실/.test(cellar.cardName),
      `${name}: 지하실에 내려왔다 (${cellar ? `${cellar.cardName}, ${cellar.run.letters}` : '들어가지 못함'})`);
    await game.wait(400);
    await game.shot('b1c-cellar', '지하실의 입구 방');
    await game.press('던전 나가기');
    await game.until(d => !d.inPocket && !d.clientInPocket, 6000, () => game.ask('dungeon'));

    // The abandoned mine: its gate's light, a pack room with a big body, the slime mother herself in the boss room.
    const toMine = (await game.send('clear; goto gate abandoned_mine')).join(' ');
    await game.wait(1500);
    check(/ok goto gate/.test(toMine), `${name}: 버려진 갱도의 문으로 (${toMine})`);
    await game.shot('b1c-mine-gate', '버려진 갱도의 문 방(호박색 불)');
    await game.press(/버려진 갱도 들어가기/);
    const mine = await game.until(d => d.inPocket && d.clientInPocket && d.run, 6000, () => game.ask('dungeon'));
    check(!!mine && mine.run.id === 'abandoned_mine' && /K/.test(mine.run.letters) && /M/.test(mine.run.letters),
      `${name}: 버려진 갱도에 들어왔다 (${mine ? `${mine.cardName}, ${mine.run.letters}` : '들어가지 못함'})`);
    await game.send('goto droom C');
    await game.wait(1500);
    const pack = await game.ask('dungeon');
    const kinds = await game.ask('b1');
    const big = (kinds.monsters || []).filter(m => m.size === 'l' && m.distance < 16);
    check(pack.run && pack.run.room === 'C' && pack.run.enemiesHere >= 5 && big.length >= 1,
      `${name}: 갱도의 무리 방에 무리와 큰 몸 하나 (${pack.run ? pack.run.enemiesHere : '-'}, 큰 몸 ${big.map(m => m.kind).join(', ') || '없음'})`);
    await game.shot('b1c-mine-pack', '갱도의 무리 방(갱목, 석순, 광차, 큰 몸)');
    await game.send('goto droom B; heal');
    await game.wait(1800);
    const master = await game.ask('dungeon');
    check(master.run && master.run.room === 'B' && /어미 슬라임/.test(master.run.master) && !/대장/.test(master.run.master),
      `${name}: 갱도의 주인은 어미 슬라임 그 자신 (${master.run ? `${master.run.master}, 생명력 ${Math.round(master.run.masterMax)}` : '-'})`);
    await game.shot('b1c-mine-master', '갱도의 주인 어미 슬라임과 막대');
    await game.press('던전 나가기');
    await game.until(d => !d.inPocket && !d.clientInPocket, 6000, () => game.ask('dungeon'));

    // A lair: the mid-boss under its own name in a wide room.
    await game.send('clear; heal; goto lair 0');
    await game.wait(2500);
    const lair = await game.ask('b1c');
    const awake = (lair.lairs || []).sort((a, b) => a.distance - b.distance)[0];
    check(!!awake && awake.awake && awake.name.length > 0 && !/대장/.test(awake.name),
      `${name}: 굴에 중간 보스가 제 이름으로 서 있다 (${awake ? `${awake.biome} ${awake.name || awake.boss}, ${Math.round(awake.distance)}칸` : '없음'})`);
    await game.shot('b1c-lair', '중간 보스의 굴');

    // A big beetle's charge smashes a stalagmite.
    await game.send('clear; heal; goto room pack cave 0');
    await game.wait(1200);
    const before = await game.ask('b1c');
    await game.send('clear; scene smash');
    await game.wait(300);
    const built = await game.ask('b1c');
    let after = built;
    for (let n = 0; n < 16 && after.smashable >= built.smashable; n++) {
      await game.wait(250);
      after = await game.ask('b1c');
    }
    check(built.smashable > before.smashable - 1 && after.smashable < built.smashable,
      `${name}: 큰 딱정벌레의 돌진이 석순을 부순다 (부술 수 있는 소품 ${built.smashable} → ${after.smashable})`);
    await game.shot('b1c-smash', '돌진으로 부서진 석순과 비틀거리는 큰 딱정벌레');
    await game.send('monsters hold; clear');
    await game.context.close();
  }
}

// The ice cave and the sand cave's monsters, rules and dungeons (2026-11-24, Docs/BiomeRework.md B2b, Docs/Playtest.md
// b2mobs), on a PC and a phone held upright: the new kinds in a row each drawn at its size; a frost wolf's charge sliding on
// over the ice into a wall and dazed; icicles' shadows and their fall; sand pouring onto the sand cave's buried; the two
// mid-bosses standing as statues; the frozen crypt and the buried temple with a big body in a pack room and their mid-boss
// in person for master; the new world's lairs of both. How the slide, the icicles and the waking feel are the person's.
async function b2mobs(browser) {
  const kinds = [['bomb_scarab', 's', '자폭 풍뎅이'], ['frost_lord', 's', '서리 정령 군주'], ['frost_wolf', 'm', '서리 늑대'], ['frost_beetle', 'm', '서리 딱정벌레'],
    ['sandstone_beetle', 'm', '사암 딱정벌레'], ['scorpion_queen', 'm', '전갈 여왕'], ['yeti', 'l', '눈 거인'], ['great_worm', 'l', '큰 모래 지렁이'],
    ['frost_mammoth', 'xl', '서리 매머드'], ['temple_guardian', 'xl', '신전 수호 석상']];
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 얼음 동굴·모래 동굴의 몬스터와 규칙, 던전 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on; xp 3000');
    const start = await game.ask('b2');
    const crypt = (start.gates || []).find(g => g.dungeon === 'frozen_crypt');
    const temple = (start.gates || []).find(g => g.dungeon === 'buried_temple');
    check(!!crypt && crypt.master === 'frost_mammoth' && crypt.light === '#A8DCFF' && !!temple && temple.master === 'temple_guardian' && temple.light === '#FFD28A',
      `${name}: 얼음 문은 얼어붙은 묘(서리 매머드), 모래 문은 묻힌 신전(신전 수호 석상), 문 방의 불 색 (${crypt ? crypt.light : '-'}, ${temple ? temple.light : '-'})`);
    const lairs = (await game.ask('b1c')).lairs || [];
    check(lairs.some(l => l.biome === 'Ice') || lairs.some(l => l.biome === 'Sand'),
      `${name}: 새 월드(5판)에 얼음·모래 중간 보스의 굴이 있다 (${lairs.map(l => `${l.biome} ${l.boss}`).join(', ')})`);

    // The new kinds in a row.
    let seen = {}, room = '';
    for (let n = 0; n < 6; n++) {
      room = (await game.send(`clear; goto room pack any ${n}`)).join(' ');
      await game.wait(1200);
      await game.send('clear; scene b2monsters');
      await game.wait(900);
      seen = await game.ask('b2');
      if (kinds.every(([kind]) => (seen.monsters || []).some(m => m.kind === kind))) break;
    }
    // The row reaches some twenty tiles east: its far end can be past what the host sends a client (ViewRange 22), so
    // a kind not drawn yet is looked at again from the row's middle (a phone held upright stood too far from the
    // temple guardian, 2026-11-24).
    const unseen = kinds.filter(([kind]) => !((seen.monsters || []).find(x => x.kind === kind) || {}).drawn);
    if (unseen.length > 0) {
      await game.send('goto 11 0');
      await game.wait(1200);
      const nearer = await game.ask('b2');
      for (const [kind] of unseen) {
        const again = (nearer.monsters || []).find(x => x.kind === kind);
        const i = (seen.monsters || []).findIndex(x => x.kind === kind);
        if (again && i >= 0) seen.monsters[i] = again;
      }
      await game.send('goto -11 0');
      await game.wait(600);
    }
    for (const [kind, size, label] of kinds) {
      const m = (seen.monsters || []).find(x => x.kind === kind);
      const [least, most] = SizeBands[size];
      check(!!m && m.size === size && m.drawn && m.pixels >= least && m.pixels <= most,
        `${name}: ${label}(${size.toUpperCase()})가 제 크기로 그려진다 (${m ? `${m.pixels}px` : '없음'}, ${least}~${most}px, ${room})`);
    }
    await game.shot('b2mobs-lineup', '새 몬스터 줄: 자폭 풍뎅이, 서리 정령 군주, 서리 늑대, 서리 딱정벌레, 사암 딱정벌레, 전갈 여왕, 눈 거인, 큰 모래 지렁이, 서리 매머드, 신전 수호 석상');

    // A wolf's charge slides on over the ice into the wall and dazes it.
    await game.send('clear; heal; goto biome ice');
    await game.wait(1000);
    await game.send('clear; heal; scene iceslide');
    // Asked from the first moment until it is dazed (1.5 seconds of it): a phone's slow picture once took so long that
    // the daze was over by the time it was asked (2026-11-24).
    const states = [];
    const slid = await game.until(b => {
      const w = (b.monsters || []).find(m => m.kind === 'frost_wolf');
      if (w && states[states.length - 1] !== w.state) states.push(w.state);
      return w && w.state === 'Stagger';
    }, 4000, () => game.ask('b2'));
    await game.shot('b2mobs-iceslide', '얼음 위에서 더 미끄러져 벽에 부딪힌 서리 늑대(별)');
    check(!!slid, `${name}: 늑대의 돌진이 얼음 위에서 미끄러져 벽에 부딪히고 비틀거린다 (${states.join(' → ') || '없음'})`);

    // Icicles: their shadows a second, then they fall.
    await game.send('clear; heal; scene icicles');
    await game.wait(350);
    const falling = await game.ask('b2');
    check((falling.icicles || []).length >= 2 && falling.iciclesShown >= 2, `${name}: 고드름 그늘이 바닥에 보인다 (${(falling.icicles || []).length}, 화면 ${falling.iciclesShown})`);
    await game.shot('b2mobs-icicles', '고드름 두 개의 천장 그늘(1초 예고)');
    await game.wait(900);
    const fell = await game.ask('b2');
    check(fell.iciclesFallen >= 2, `${name}: 고드름이 떨어졌다 (${fell.iciclesFallen})`);
    await game.shot('b2mobs-icicles-fall', '떨어져 깨진 고드름');

    // The sand cave's buried under falling sand.
    // In a sand cave room: "goto biome sand" stands at the sand cave's nearest edge to the spawn, and the scene's monsters
    // five and eight tiles east were on another biome's floor there (2026-11-24). The monsters held again after the
    // scene lets them loose, so both lie under the ground (the worm would come up to throw at the player).
    let sandRoom = '';
    for (let n = 0; n < 4; n++) {
      sandRoom = (await game.send(`clear; heal; goto room pack sand ${n}`)).join(' ');
      await game.wait(1000);
      if ((await game.ask('b2')).biome === 'Sand') break;
    }
    await game.send('clear; heal; scene sandfall; monsters hold');
    const sand = await game.until(b => (b.monsters || []).some(m => m.underSand) && b.sandFallsShown > 0, 4000, () => game.ask('b2')) || await game.ask('b2');
    const buried = (sand.monsters || []).filter(m => m.underSand);
    check(buried.length >= 1 && sand.sandFallsShown > 0,
      `${name}: 묻힌 것 위로 모래가 흘러내린다 (${buried.map(m => m.kind).join(', ') || '없음'}, 화면 ${sand.sandFallsShown}; 선 곳 ${sand.biome}, ${(sand.monsters || []).map(m => `${m.kind} ${m.buried ? '묻힘' : m.state}`).join(', ')}; ${sandRoom})`);
    await game.shot('b2mobs-sandfall', '모래가 흐르는 자리: 묻힌 전갈과 큰 모래 지렁이');

    // The mid-bosses dormant.
    // Up to six of the nearest pack rooms are tried for one with room for both big bodies seven tiles to either side
    // (a room with rock six tiles east had no place for the guardian, 2026-11-24).
    let still = {}, dormantRoom = '';
    for (let n = 0; n < 6; n++) {
      dormantRoom = (await game.send(`monsters hold; clear; heal; goto room pack any ${n}`)).join(' ');
      await game.wait(1000);
      await game.send('clear; heal; scene dormant');
      await game.wait(1200);
      still = await game.ask('b2');
      const kindsHere = (still.monsters || []).map(m => m.kind);
      if (kindsHere.includes('temple_guardian') && kindsHere.includes('frost_mammoth')) break;
    }
    const statues = (still.monsters || []).filter(m => m.dormant);
    check(statues.some(m => m.kind === 'temple_guardian') && statues.some(m => m.kind === 'frost_mammoth'),
      `${name}: 신전 수호 석상과 서리 매머드가 잠들어 서 있다 (${statues.map(m => m.kind).join(', ') || '없음'}; ${dormantRoom})`);
    await game.shot('b2mobs-dormant', '잠든 중간 보스: 돌이 된 수호 석상, 얼음에 갇힌 매머드');

    // The two dungeons: a pack room with a big body, the mid-boss in person.
    for (const [id, gateLabel, master, big] of [['frozen_crypt', '얼어붙은 묘', '서리 매머드', 'yeti'], ['buried_temple', '묻힌 신전', '신전 수호 석상', 'great_worm']]) {
      const to = (await game.send(`monsters hold; clear; heal; goto gate ${id}`)).join(' ');
      await game.wait(1500);
      check(/ok goto gate/.test(to), `${name}: ${gateLabel}의 문으로 (${to})`);
      await game.shot(`b2mobs-${id}-gate`, `${gateLabel}의 문 방`);
      await game.press(new RegExp(`${gateLabel} 들어가기`));
      const inside = await game.until(d => d.inPocket && d.clientInPocket && d.run, 6000, () => game.ask('dungeon'));
      check(!!inside && inside.run.id === id, `${name}: ${gateLabel}에 들어왔다 (${inside ? `${inside.cardName}, ${inside.run.letters}` : '들어가지 못함'})`);
      await game.send('goto droom C');
      await game.wait(1500);
      const pack = await game.ask('b2');
      const bigs = (pack.monsters || []).filter(m => m.size === 'l' && m.distance < 16);
      check(bigs.length >= 1, `${name}: ${gateLabel}의 무리 방에 큰 몸 (${bigs.map(m => m.kind).join(', ') || '없음'}; ${big}이 나올 수 있다)`);
      await game.shot(`b2mobs-${id}-pack`, `${gateLabel}의 무리 방`);
      await game.send('goto droom B; heal');
      await game.wait(1800);
      const boss = await game.ask('dungeon');
      check(boss.run && boss.run.room === 'B' && new RegExp(master).test(boss.run.master) && !/대장/.test(boss.run.master),
        `${name}: ${gateLabel}의 주인은 ${master} 그 자신 (${boss.run ? boss.run.master : '-'})`);
      await game.shot(`b2mobs-${id}-master`, `${gateLabel}의 주인 ${master}`);
      await game.press('던전 나가기');
      await game.until(d => !d.inPocket && !d.clientInPocket, 6000, () => game.ask('dungeon'));
    }
    await game.send('monsters hold; clear');
    await game.context.close();
  }
}

// The crystal cave and the underground lake's monsters, rules and dungeons (2026-11-25, Docs/BiomeRework.md B3b,
// Docs/Playtest.md b3mobs), on a PC and a phone held upright: the new kinds in a row each drawn at its size; a shot
// glancing off crystal spires; a crystal tortoise's shell turning a shot back; a prism wisp's shot breaking into three on
// the spires; mimics standing as crystals through their pack's alarm and waking when come to; a tentacle under the water
// (ripples) keeping to its edge in a lake room; a walk through the shallows (splashes, slower); the geode and the sunken
// aqueduct with a big body in a pack room and their mid-boss in person for master; the new world's lairs of both. How
// the glance, the shell and the mimics feel are the person's. Learnt from b2mobs: the scenes are set in the biome's pack
// rooms, the row is looked at again from its middle (the host sends 22 tiles), and short-lived states are asked for
// until they come (a phone's slow pictures).
async function b3mobs(browser) {
  const kinds = [['crystal_shooter', 's', '수정 가시 버섯'], ['prism_wisp', 's', '프리즘 정령'], ['tide_chief', 's', '물살 정령 무리장'], ['crystal_mimic', 'm', '결정 흉내쟁이'],
    ['tentacle', 'm', '촉수'], ['mud_slime', 'm', '진흙 슬라임'], ['crystal_tortoise', 'l', '수정 거북'], ['great_crab', 'l', '큰 게'],
    ['geode_golem', 'xl', '정동 골렘'], ['moss_turtle', 'xl', '이끼등 거북']];
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 수정 동굴·지하 호수의 몬스터와 규칙, 던전 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on; xp 3000');
    const start = await game.ask('b3');
    const geode = (start.gates || []).find(g => g.dungeon === 'geode_heart');
    const aqueduct = (start.gates || []).find(g => g.dungeon === 'sunken_aqueduct');
    check(!!geode && geode.master === 'geode_golem' && geode.light === '#FF8AD8' && !!aqueduct && aqueduct.master === 'moss_turtle' && aqueduct.light === '#70E6D8',
      `${name}: 수정 문은 정동 속(정동 골렘), 호수 문은 잠긴 수로(이끼등 거북), 문 방의 불 색 (${geode ? geode.light : '-'}, ${aqueduct ? aqueduct.light : '-'}; 생성기 ${start.generator}판)`);
    const lairs = (await game.ask('b1c')).lairs || [];
    check(lairs.some(l => l.biome === 'Crystal') || lairs.some(l => l.biome === 'Lake'),
      `${name}: 새 월드(6판)에 수정·호수 중간 보스의 굴이 있다 (${lairs.map(l => `${l.biome} ${l.boss}`).join(', ')})`);

    // The new kinds in a row, in a crystal pack room.
    let seen = {}, room = '';
    for (let n = 0; n < 6; n++) {
      room = (await game.send(`clear; goto room pack crystal ${n}`)).join(' ');
      await game.wait(1200);
      await game.send('clear; scene b3monsters');
      await game.wait(900);
      seen = await game.ask('b3');
      if (kinds.every(([kind]) => (seen.monsters || []).some(m => m.kind === kind))) break;
    }
    const unseen = kinds.filter(([kind]) => !((seen.monsters || []).find(x => x.kind === kind) || {}).drawn);
    if (unseen.length > 0) {
      await game.send('goto 11 0');
      await game.wait(1200);
      const nearer = await game.ask('b3');
      for (const [kind] of unseen) {
        const again = (nearer.monsters || []).find(x => x.kind === kind);
        const i = (seen.monsters || []).findIndex(x => x.kind === kind);
        if (again && i >= 0) seen.monsters[i] = again;
      }
      await game.send('goto -11 0');
      await game.wait(600);
    }
    for (const [kind, size, label] of kinds) {
      const m = (seen.monsters || []).find(x => x.kind === kind);
      const [least, most] = SizeBands[size];
      check(!!m && m.size === size && m.drawn && m.pixels >= least && m.pixels <= most,
        `${name}: ${label}(${size.toUpperCase()})가 제 크기로 그려진다 (${m ? `${m.pixels}px` : '없음'}, ${least}~${most}px, ${room})`);
    }
    await game.shot('b3mobs-lineup', '새 몬스터 줄: 수정 가시 버섯, 프리즘 정령, 물살 정령 무리장, 결정 흉내쟁이, 촉수, 진흙 슬라임, 수정 거북, 큰 게, 정동 골렘, 이끼등 거북');

    // A shot off crystal spires: a bow's shots east come back.
    await game.send('monsters hold; clear; heal; scene glance; equip copper_bow; attack on 1 0');
    const glanced = await game.until(b => b.shotsGlanced > 0 && b.glancesShown > 0, 5000, () => game.ask('b3'));
    await game.shot('b3mobs-glance', '수정 첨탑에서 튕겨 돌아오는 화살');
    await game.send('attack off');
    check(!!glanced, `${name}: 화살이 수정 첨탑에서 튕긴다 (호스트 ${glanced ? glanced.shotsGlanced : 0}, 화면 ${glanced ? glanced.glancesShown : 0})`);

    // A tortoise's shell turns a shot back.
    await game.send('clear; heal; scene reflect; attack on 1 0');
    const turned = await game.until(b => b.shotsReflected > 0 && b.reflectsShown > 0, 5000, () => game.ask('b3'));
    await game.shot('b3mobs-reflect', '수정 거북의 등껍질이 화살을 되돌린다');
    await game.send('attack off; heal');
    check(!!turned, `${name}: 수정 거북이 앞에서 온 화살을 되돌린다 (호스트 ${turned ? turned.shotsReflected : 0}, 화면 ${turned ? turned.reflectsShown : 0})`);

    // A prism's shot breaks into three on the spires.
    await game.send('equip obsidian_sword; clear; heal; scene prism');
    const broke = await game.until(b => b.refractsShown > 0, 4000, () => game.ask('b3'));
    await game.shot('b3mobs-prism', '첨탑에서 셋으로 갈라지는 프리즘 정령의 빛');
    check(!!broke, `${name}: 프리즘 정령의 빛이 첨탑에서 셋으로 갈라진다 (화면 ${broke ? broke.refractsShown : 0})`);

    // Mimics: crystals through their pack's alarm, awake when come to.
    await game.send('monsters hold; clear; heal; scene mimics');
    const alarmed = await game.until(b => (b.monsters || []).some(m => m.kind === 'crystal_bat' && m.state !== 'Idle'), 5000, () => game.ask('b3')) || await game.ask('b3');
    const hidden = (alarmed.monsters || []).filter(m => m.kind === 'crystal_mimic');
    check(hidden.length === 2 && hidden.every(m => m.dormant),
      `${name}: 박쥐가 알아챈 뒤에도 흉내쟁이는 결정으로 서 있다 (${hidden.map(m => `${m.state}${m.dormant ? ' 잠듦' : ''}`).join(', ') || '없음'})`);
    await game.shot('b3mobs-mimics', '결정 무리처럼 서 있는 흉내쟁이 둘과 덤비는 수정 박쥐');
    await game.send('heal; goto 6 0');
    const woke = await game.until(b => (b.monsters || []).filter(m => m.kind === 'crystal_mimic' && !m.dormant).length === 2, 4000, () => game.ask('b3'));
    await game.shot('b3mobs-mimics-awake', '다가가자 깨어난 흉내쟁이 둘(하나가 깨면 곁의 것도 울려 깬다)');
    check(!!woke, `${name}: 두 칸 안에 들면 흉내쟁이가 깨고 곁의 것도 깬다`);

    // A tentacle under the water, keeping to its edge, in a lake room.
    let lakeRoom = '';
    for (let n = 0; n < 4; n++) {
      lakeRoom = (await game.send(`monsters hold; clear; heal; goto room pack lake ${n}`)).join(' ');
      await game.wait(1000);
      if ((await game.ask('b3')).biome === 'Lake') break;
    }
    // The scene lets it loose four tiles off, and it comes up at the player again and again: held at once, it stays
    // under the water where it was laid, which is what this looks at (its strike is the person's to feel).
    await game.send('clear; heal; scene tentacles; monsters hold');
    // On a slow phone it may have come up at the player before the first look: it goes under again after its strike.
    const under = await game.until(b => (b.monsters || []).some(m => m.kind === 'tentacle' && m.underWater) && b.ripplesShown > 0, 12000, () => game.ask('b3'))
      || await game.ask('b3');
    const tentacle = (under.monsters || []).find(m => m.kind === 'tentacle');
    check(!!tentacle && tentacle.underWater && under.ripplesShown > 0,
      `${name}: 촉수가 물속에서 물결로 보인다 (${tentacle ? `${tentacle.state}${tentacle.buried ? ' 잠김' : ''}` : '없음'}, 화면 물결 ${under.ripplesShown}; ${lakeRoom})`);
    await game.shot('b3mobs-tentacle', '물속의 촉수(물결과 거품)');
    await game.wait(2500);
    const after = await game.ask('b3');
    const kept = (after.monsters || []).filter(m => m.kind === 'tentacle');
    check(kept.length > 0 && kept.every(m => m.byWater), `${name}: 촉수는 물가 한 칸 밖으로 나오지 않는다 (${kept.map(m => m.byWater ? '물가' : '밖').join(', ') || '없음'})`);
    await game.shot('b3mobs-tentacle-up', '솟아 휘두르는 촉수');

    // A walk through the shallows: slower, splashes at each step.
    await game.send('monsters hold; clear; heal; scene shallows; face off');
    const wet = await game.ask('b3');
    if (game.touch) {
      const box = await game.canvas();
      await game.drag(box.left + box.width * 0.2, box.top + box.height * 0.75, 60, 0, 1200);
    } else {
      await game.page.keyboard.down('d');
      await game.wait(1200);
      await game.page.keyboard.up('d');
    }
    const splashed = await game.until(b => b.splashesShown > 0, 3000, () => game.ask('b3')) || await game.ask('b3');
    check(wet.under === 'ShallowWater' && Math.abs(wet.groundSpeed - 0.7) < 0.01 && splashed.splashesShown > 0,
      `${name}: 얕은 물은 70% 빠르기로 걷고 걸음마다 물이 튄다 (밑 ${wet.under}, 빠르기 ${wet.groundSpeed}, 물보라 ${splashed.splashesShown})`);
    await game.shot('b3mobs-shallows', '얕은 물을 걷는 물보라');

    // The two dungeons: a pack room with a big body, the mid-boss in person.
    for (const [id, gateLabel, master, big] of [['geode_heart', '정동 속', '정동 골렘', 'crystal_tortoise'], ['sunken_aqueduct', '잠긴 수로', '이끼등 거북', 'great_crab']]) {
      const to = (await game.send(`monsters hold; clear; heal; goto gate ${id}`)).join(' ');
      await game.wait(1500);
      check(/ok goto gate/.test(to), `${name}: ${gateLabel}의 문으로 (${to})`);
      await game.shot(`b3mobs-${id}-gate`, `${gateLabel}의 문 방`);
      await game.press(new RegExp(`${gateLabel} 들어가기`));
      const inside = await game.until(d => d.inPocket && d.clientInPocket && d.run, 6000, () => game.ask('dungeon'));
      check(!!inside && inside.run.id === id, `${name}: ${gateLabel}에 들어왔다 (${inside ? `${inside.cardName}, ${inside.run.letters}` : '들어가지 못함'})`);
      await game.send('goto droom C');
      await game.wait(1500);
      const pack = await game.ask('b3');
      const bigs = (pack.monsters || []).filter(m => m.size === 'l' && m.distance < 16);
      check(bigs.length >= 1, `${name}: ${gateLabel}의 무리 방에 큰 몸 (${bigs.map(m => m.kind).join(', ') || '없음'}; ${big}이 나올 수 있다)`);
      await game.shot(`b3mobs-${id}-pack`, `${gateLabel}의 무리 방`);
      await game.send('goto droom B; heal');
      await game.wait(1800);
      const boss = await game.ask('dungeon');
      check(boss.run && boss.run.room === 'B' && new RegExp(master).test(boss.run.master) && !/대장/.test(boss.run.master),
        `${name}: ${gateLabel}의 주인은 ${master} 그 자신 (${boss.run ? boss.run.master : '-'})`);
      await game.shot(`b3mobs-${id}-master`, `${gateLabel}의 주인 ${master}`);
      await game.press('던전 나가기');
      await game.until(d => !d.inPocket && !d.clientInPocket, 6000, () => game.ask('dungeon'));
    }
    await game.send('monsters hold; clear');
    await game.context.close();
  }
}

// The lava fields and the void abyss's monsters, rules and dungeons (2026-11-25, Docs/BiomeRework.md B4b,
// Docs/Playtest.md b4mobs), on a PC and a phone held upright: the new kinds in a row each drawn at its size (the abyss
// stalker with its own body); a steam vent hissing under a red rim and bursting; cracked plates holding a walk across
// and giving way under one who stands, the fall and the plate's crack drawn; a splitter coming apart; the abyss's
// torches dimmed; the ember forge and the broken gate with a big body in a pack room and their mid-boss in person for
// master; the new world's lairs of both. Learnt from b3mobs: the scenes are set in the biome's pack rooms, the row is
// looked at again from its middle (the host sends 22 tiles), short-lived states are asked for until they come, and the
// monsters are held right after a scene. How a vent's hiss and a fall feel are the person's.
async function b4mobs(browser) {
  const kinds = [['void_mote', 'xs', '공허 티끌'], ['salamander', 'm', '불도롱뇽'], ['obsidian_beetle', 'm', '흑요석 딱정벌레'], ['forge_slime', 'm', '대장간 용암 슬라임'],
    ['abyss_stalker', 'm', '심연 추적자'], ['void_eye', 'm', '공허의 눈'], ['star_slime', 'm', '별빛 슬라임'], ['shadow_stalker', 'm', '그림자 추적자'],
    ['magma_hurler', 'l', '용암 투석꾼'], ['void_splitter', 'l', '분열체'], ['forge_keeper', 'xl', '잿불 대장장이'], ['gate_warden', 'xl', '공허의 문지기']];
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 용암 지대·공허의 심연의 몬스터와 규칙, 던전 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; equip obsidian_sword; equip obsidian_armor; heal; probe on; xp 6000');
    const start = await game.ask('b4');
    const forge = (start.gates || []).find(g => g.dungeon === 'ember_forge');
    const broken = (start.gates || []).find(g => g.dungeon === 'broken_gate');
    check(!!forge && forge.master === 'forge_keeper' && forge.light === '#FF7A30' && !!broken && broken.master === 'gate_warden' && broken.light === '#6A30C0',
      `${name}: 용암 문은 잿불 대장간(잿불 대장장이), 심연 문은 깨진 문 너머(공허의 문지기), 문 방의 불 색 (${forge ? forge.light : '-'}, ${broken ? broken.light : '-'}; 생성기 ${start.generator}판)`);
    const lairs = (await game.ask('b1c')).lairs || [];
    check(lairs.some(l => l.biome === 'Lava') || lairs.some(l => l.biome === 'Abyss'),
      `${name}: 새 월드(7판)에 용암·심연 중간 보스의 굴이 있다 (${lairs.map(l => `${l.biome} ${l.boss}`).join(', ')})`);

    // The new kinds in a row, in a lava pack room.
    let seen = {}, room = '';
    for (let n = 0; n < 6; n++) {
      room = (await game.send(`clear; goto room pack lava ${n}`)).join(' ');
      await game.wait(1200);
      await game.send('clear; scene b4monsters; monsters hold');
      await game.wait(900);
      seen = await game.ask('b4');
      if (kinds.every(([kind]) => (seen.monsters || []).some(m => m.kind === kind))) break;
    }
    const unseen = kinds.filter(([kind]) => !((seen.monsters || []).find(x => x.kind === kind) || {}).drawn);
    if (unseen.length > 0) {
      await game.send('goto 12 0');
      await game.wait(1200);
      const nearer = await game.ask('b4');
      for (const [kind] of unseen) {
        const again = (nearer.monsters || []).find(x => x.kind === kind);
        const i = (seen.monsters || []).findIndex(x => x.kind === kind);
        if (again && i >= 0) seen.monsters[i] = again;
      }
      await game.send('goto -12 0');
      await game.wait(600);
    }
    for (const [kind, size, label] of kinds) {
      const m = (seen.monsters || []).find(x => x.kind === kind);
      const [least, most] = SizeBands[size];
      check(!!m && m.size === size && m.drawn && m.pixels >= least && m.pixels <= most,
        `${name}: ${label}(${size.toUpperCase()})가 제 크기로 그려진다 (${m ? `${m.pixels}px` : '없음'}, ${least}~${most}px, ${room})`);
    }
    await game.shot('b4mobs-lineup', '새 몬스터 줄: 공허 티끌, 불도롱뇽, 흑요석 딱정벌레, 대장간 용암 슬라임, 심연 추적자(새 그림), 공허의 눈, 별빛 슬라임, 그림자 추적자, 용암 투석꾼, 분열체, 잿불 대장장이, 공허의 문지기');

    // A steam vent: its hiss under a red rim, then its burst.
    await game.send('monsters hold; clear; heal; scene vents');
    const hissing = await game.until(b => b.ventsShown > 0, 4000, () => game.ask('b4'));
    await game.shot('b4mobs-vent-hiss', '김 뿜는 틈: 1초 예고(붉은 테와 쉭 소리)');
    const burst = await game.until(b => b.ventsBurst > 0 && b.burstsShown > 0, 6000, () => game.ask('b4'));
    await game.shot('b4mobs-vent-burst', '김 뿜는 틈의 분출');
    const ventsNow = burst || await game.ask('b4');
    check(!!hissing && !!burst && burst.vents >= 3,
      `${name}: 김 뿜는 틈이 예고 뒤 분출한다 (틈 ${ventsNow.vents}, 호스트 분출 ${ventsNow.ventsBurst}, 화면 예고 ${hissing ? hissing.ventsShown : 0}·분출 ${ventsNow.burstsShown})`);

    // Cracked plates in an abyss room: a walk across holds, standing gives way.
    let abyssRoom = '';
    for (let n = 0; n < 4; n++) {
      abyssRoom = (await game.send(`monsters hold; clear; heal; goto room pack abyss ${n}`)).join(' ');
      await game.wait(1000);
      if ((await game.ask('b4')).biome === 'Abyss') break;
    }
    await game.send('clear; heal; scene platewalk; monsters hold; face off');
    if (game.touch) {
      const box = await game.canvas();
      await game.drag(box.left + box.width * 0.2, box.top + box.height * 0.75, 60, 0, 1400);
    } else {
      await game.page.keyboard.down('d');
      await game.wait(1400);
      await game.page.keyboard.up('d');
    }
    const walked = await game.ask('b4');
    check(walked.platesBroken === 0, `${name}: 금 간 판을 걸어 건너면 꺼지지 않는다 (꺼진 판 ${walked.platesBroken}; ${abyssRoom})`);
    await game.send('heal; scene plates; monsters hold');
    const cracking = await game.until(b => b.cracksShown > 0 && b.stood > 0.3, 3000, () => game.ask('b4'));
    await game.shot('b4mobs-plate-crack', '서 있는 금 간 판이 갈라진다(붉은 테가 좁아진다)');
    const fell = await game.until(b => b.plateFalls > 0 && b.fallsShown > 0, 4000, () => game.ask('b4'));
    await game.shot('b4mobs-plate-fall', '판이 꺼지고 가까운 단단한 땅으로 올라온다');
    check(!!cracking && !!fell && fell.holes > 0 && fell.under !== 'CrackedPlate' && fell.health < fell.maxHealth,
      `${name}: 1초 넘게 선 판은 꺼지고 떨어진다 (갈라짐 ${cracking ? cracking.cracksShown : 0}, 떨어짐 ${fell ? fell.plateFalls : 0}, 구멍 ${fell ? fell.holes : 0}, 밑 ${fell ? fell.under : '-'})`);
    check(start.abyssLightsDimmed >= 0 && (await game.ask('b4')).abyssLightsDimmed > 0, `${name}: 심연에서는 빛이 줄어든다`);

    // A splitter comes apart.
    await game.send('monsters hold; clear; heal; scene splitter; equip obsidian_sword; attack on 1 0');
    const split = await game.until(b => (b.monsters || []).some(m => m.kind === 'void_shard'), 5000, () => game.ask('b4'));
    await game.send('attack off; monsters hold');
    await game.shot('b4mobs-splitter', '분열체가 공허 조각 둘로 갈라진다');
    check(!!split, `${name}: 분열체가 공허 조각으로 갈라진다 (${split ? (split.monsters || []).map(m => m.kind).join(', ') : '없음'})`);

    // The two dungeons: a pack room with a big body, the mid-boss in person.
    for (const [id, gateLabel, master] of [['ember_forge', '잿불 대장간', '잿불 대장장이'], ['broken_gate', '깨진 문 너머', '공허의 문지기']]) {
      const to = (await game.send(`monsters hold; clear; heal; goto gate ${id}`)).join(' ');
      await game.wait(1500);
      check(/ok goto gate/.test(to), `${name}: ${gateLabel}의 문으로 (${to})`);
      await game.shot(`b4mobs-${id}-gate`, `${gateLabel}의 문 방`);
      await game.press(new RegExp(`${gateLabel} 들어가기`));
      const inside = await game.until(d => d.inPocket && d.clientInPocket && d.run, 6000, () => game.ask('dungeon'));
      check(!!inside && inside.run.id === id, `${name}: ${gateLabel}에 들어왔다 (${inside ? `${inside.cardName}, ${inside.run.letters}` : '들어가지 못함'})`);
      // The dungeon's own pack rooms have its rule; a shared piece may not, so look through the pack rooms.
      let pack = {}, bigs = [];
      for (let n = 0; n < 5; n++) {
        const went = (await game.send(`goto droom C ${n}`)).join(' ');
        if (!/^ok/.test(went)) break;
        await game.wait(1500);
        pack = await game.ask('b4');
        bigs = (pack.monsters || []).filter(m => m.size === 'l' && m.distance < 16);
        if (bigs.length >= 1 && (id === 'ember_forge' ? pack.vents > 0 : pack.plates > 0)) break;
      }
      check(bigs.length >= 1, `${name}: ${gateLabel}의 무리 방에 큰 몸 (${bigs.map(m => m.kind).join(', ') || '없음'})`);
      check(id === 'ember_forge' ? pack.vents > 0 : pack.plates > 0, `${name}: ${gateLabel}의 방에 ${id === 'ember_forge' ? '김 뿜는 틈' : '금 간 판'} (${id === 'ember_forge' ? pack.vents : pack.plates})`);
      await game.shot(`b4mobs-${id}-pack`, `${gateLabel}의 무리 방`);
      await game.send('goto droom B; heal');
      await game.wait(1800);
      const boss = await game.ask('dungeon');
      check(boss.run && boss.run.room === 'B' && new RegExp(master).test(boss.run.master) && !/대장 /.test(boss.run.master),
        `${name}: ${gateLabel}의 주인은 ${master} 그 자신 (${boss.run ? boss.run.master : '-'})`);
      await game.shot(`b4mobs-${id}-master`, `${gateLabel}의 주인 ${master}`);
      await game.press('던전 나가기');
      await game.until(d => !d.inPocket && !d.clientInPocket, 6000, () => game.ask('dungeon'));
    }
    await game.send('monsters hold; clear');
    await game.context.close();
  }
}

// Where the stars fell (2026-12-01, Docs/LevelCap60.md LC2, Docs/Playtest.md starfall), on a PC and a phone held upright:
// the stars fall (the banner once), a site in each of the abyss, the ice caves and the mushroom forest, stardust veins in
// the rock round it, and its packs the star monsters' (band 6) under an elite, each drawn. How the fall sounds is the
// person's.
async function starfall(browser) {
  const stars = ['star_wisp', 'comet_stalker', 'stardust_slime', 'meteor_golem'];
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 별이 떨어진 곳 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('equip stardust_sword; equip stardust_armor; heal; probe on; xp 60000');
    const before = await game.ask('starfall');
    check(!before.fallen && before.sites.length > 0, `${name}: 별이 떨어지기 전 (떨어짐 ${before.fallen}, 자리 ${before.sites.map(s => s.biome).join(', ')})`);
    await game.send('scene starfall');
    const fell = (await game.until(s => s.bannersShown > 0, 4000, () => game.ask('starfall'))) || await game.ask('starfall');
    check(fell.fallen && fell.bannersShown === 1, `${name}: 별이 떨어지고 알림이 한 번 뜬다 (${fell.bannersShown})`);
    await game.shot('starfall-banner', '별이 떨어졌다! 알림');
    for (let n = 0; n < fell.sites.length; n++) {
      // Held before going in: the sixth band's elites would otherwise have the player down before the picture.
      await game.send(`monsters hold; heal; clear; goto starfall ${n}`);
      const here = (await game.until(s => s.packs.length > 0 && s.monsters.length > 0 && s.monsters.every(m => m.drawn), 10000, () => game.ask('starfall'))) || await game.ask('starfall');
      const site = fell.sites[n];
      check(here.inSite && here.veins >= 4, `${name}: ${site.biome}의 별이 떨어진 곳에 스타더스트 광맥 (${here.veins}칸, 안 ${here.inSite})`);
      check(here.packs.length > 0 && here.packs.every(p => p.place === 'starfall') && here.packs.some(p => p.slot === 0 && p.elite !== 'None'),
        `${name}: ${site.biome}의 무리가 별 몬스터이고 정예가 이끈다 (${here.packs.map(p => `${p.id}/${p.elite}`).join(', ')})`);
      const near = here.monsters.filter(m => stars.includes(m.kind));
      check(near.length > 0 && near.every(m => m.band === 6 && m.drawn), `${name}: 별 몬스터는 6단계이고 그려진다 (${near.map(m => `${m.kind}${m.drawn ? '' : '(안 그려짐)'}`).join(', ')})`);
      await game.shot(`starfall-${site.biome.toLowerCase()}`, `${site.biome}의 별이 떨어진 곳: 광맥과 별 몬스터`);
    }
    await game.send('monsters hold; clear');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 시작화면·캐릭터와 월드 고르기·로딩·허브 (T3, Docs/TitleRework.md)
// The title drifting over the caves, its words with no box (and the keys moving through them on a PC), a character made
// with a look of its own and the dice, a world made with a seed, the loading screen (its picture, stage, bar and tip),
// the game, the hub in the same look with [나가기] asking first, and back on the list the character with its time and
// day, deleted only after a question. On a PC, a phone held upright and one held sideways.
async function title(browser) {
  for (const name of ['pc', 'phone', 'phone-wide']) {
    const profile = Profiles[name];
    const { width, height } = profile.context.viewport;
    note(`\n## 시작화면과 고르기 ${name} ${width}×${height}\n`);
    const game = await open(browser, run, profile, url);
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    let labels = (await game.buttons()).map(b => b.label);
    for (const word of ['게임 시작', '함께 하기', '저장 데이터', '설정', '의견 보내기']) check(labels.includes(word), `${name}: 시작 화면에 [${word}]`);
    const outside = (await game.buttons()).filter(b => !b.shown || b.rect[1] < 0 || b.rect[1] + b.rect[3] > b.screen.height + 0.5 || b.rect[0] < 0 || b.rect[0] + b.rect[2] > b.screen.width + 0.5);
    check(outside.length === 0, `${name}: 시작 화면의 글자 단추가 모두 화면 안에 (${outside.map(b => b.label).join(', ') || '모두'})`);
    if (game.touch) {
      const low = (await game.buttons()).filter(b => b.rect[3] < 43.5);
      check(low.length === 0, `${name}: 휴대폰에서 글자 단추 줄이 44pt 높이 (${low.map(b => `${b.label} ${Math.round(b.rect[3])}`).join(', ') || '모두'})`);
    }
    // The cave behind drifts: two pictures a moment apart differ, and its window has moved.
    await game.page.mouse.move(2, 2);
    const t0 = await game.title();
    const a = await game.page.screenshot();
    await game.wait(1600);
    const b = await game.page.screenshot();
    const t1 = await game.title();
    check(t0.motion === false || (!a.equals(b) && t1.pan !== t0.pan), `${name}: 뒤의 동굴이 흐른다 (창 ${Math.round(t0.pan)} → ${Math.round(t1.pan)}, 사진 ${a.equals(b) ? '같음' : '다름'})`);
    const release = fs.readFileSync(path.join(__dirname, '../../VERSION'), 'utf8').trim();
    check(t1.version === release, `${name}: 시작 화면의 버전이 VERSION과 같다 (${t1.version}, 파일 ${release})`);
    check(t1.backdrop === 1, `${name}: 처음 기기에서는 흙 동굴만 (생물군계 ${t1.backdrop})`);
    await game.shot('title', '시작 화면(흐르는 동굴, 로고, 글자 단추)');

    if (!game.touch) {
      // The keys: down and up move the lit word, Enter presses it; the mouse over a word lights it.
      const settings = (await game.find('설정'))[0];
      await game.page.mouse.move(settings.cx, settings.cy);
      await game.wait(500);
      await game.shot('title-hover', '[설정] 위의 마우스(금빛, 표지, 빛 띠)');
      await game.page.mouse.move(2, 2);
      for (const key of ['ArrowDown', 'ArrowDown', 'ArrowUp', 'ArrowUp', 'ArrowUp', 'ArrowDown']) await game.page.keyboard.press(key);
      await game.wait(300);
      await game.shot('title-keys', '화살표로 고른 단어');
      // The mouse left [설정] (3) lit and the arrows went round back to it (down past the last comes to the first):
      // up three to [게임 시작], then Enter.
      for (let i = 0; i < 3; i++) await game.page.keyboard.press('ArrowUp');
      await game.page.keyboard.press('Enter');
      const keyed = await game.until(r => r.title && r.title.page === 'characters', 3000);
      check(!!keyed, `${name}: 화살표와 Enter로 [게임 시작]을 누른다 (${(await game.title()).page})`);
    } else {
      check(await game.press('게임 시작'), `${name}: [게임 시작]을 탭한다`);
    }
    let t = await game.title();
    check(t.page === 'characters' && (t.characters || []).length === 0, `${name}: 처음에는 캐릭터 목록이 비어 있다 (${t.page}, ${(t.characters || []).length})`);
    await game.shot('title-characters-empty', '빈 캐릭터 목록과 [새 캐릭터]');

    // A new character: the dice, an arrow, a name typed (a PC) or the one offered (a phone).
    await game.press('새 캐릭터');
    t = await game.title();
    const plain = t.look;
    await game.press('주사위');
    const rolled = (await game.title()).look;
    check(rolled !== plain, `${name}: [주사위]가 외형을 바꾼다 (${plain} → ${rolled})`);
    await game.press('▶', '머리 모양');
    const look = (await game.title()).look;
    check(look !== rolled, `${name}: [머리 모양 ▶]이 머리 모양을 바꾼다 (${rolled} → ${look})`);
    // The gender row (2026-11-28, Docs/Gender.md): first among the look's rows, its arrow turns man and woman.
    const sex = (await game.title()).gender;
    await game.press('▶', '성별');
    const turned = await game.title();
    check(turned.gender !== sex && turned.look !== look, `${name}: [성별 ▶]이 성별을 바꾼다 (${sex} → ${turned.gender}, ${turned.look})`);
    const hero = `t3${name.replace('-', '')}`;
    if (!game.touch) await game.typeInto('이름 칸', hero);
    await game.wait(400);
    await game.shot('title-make', '새 캐릭터 만들기(돌며 걷는 미리보기, 외형 줄)');
    // Back now asks first: the character being made would be thrown away.
    await game.press('뒤로');
    check((await game.title()).ask === 'discard', `${name}: 만들던 캐릭터에서 [뒤로]는 "버린다"를 묻는다`);
    await game.press('계속 만들기');
    await game.press('만들기');
    t = (await game.until(r => r.title && r.title.page === 'worlds', 4000)) || {};
    const made = ((t.title || {}).newCharacter) || '';
    check(made.length > 0 && (game.touch || made === hero), `${name}: 캐릭터를 만들고 월드 목록으로 (${made})`);
    // A new world with a seed typed (a PC) or none (random).
    await game.press('새 월드');
    if (!game.touch) await game.typeInto('시드 칸', '12345');
    await game.shot('title-newworld', '새 월드 만들기(이름·주사위·시드·하루 길이)');
    await game.press('만들기');
    t = await game.title();
    check(t.page === 'worlds' && t.world && t.world === t.newWorld, `${name}: 새 월드가 골라진 채 월드 목록 (${t.world})`);
    // The seed as its row shows it: what was typed, or nine digits when left to chance (2026-11-26: eighteen).
    check(game.touch ? /^\d{9}$/.test(t.newWorldSeed || '') : t.newWorldSeed === '12345',
      `${name}: 새 월드의 시드가 ${game.touch ? '아홉 자리 무작위' : '적은 그대로'} (${t.newWorldSeed})`);
    await game.shot('title-worlds', '월드 목록(새 월드가 골라짐, [혼자 하기])');

    // The loading screen: caught as soon as [혼자 하기] is pressed.
    const start = (await game.find('혼자 하기'))[0];
    await game.tapAt(start.cx, start.cy);
    let loading = null;
    for (let i = 0; i < 40 && !loading; i++) {
      const r = await game.state();
      if (r.loading) loading = r;
      else if (r.playing) break;
      else await game.wait(100);
    }
    if (loading) {
      await game.shot('title-loading', '로딩(가 본 곳의 장면, 단계, 막대, 도움말)');
      check(loading.loadTip.length > 0 && loading.loadStage.length > 0, `${name}: 로딩에 도움말과 단계 ("${loading.loadTip}", ${loading.loadStage} ${Math.round(loading.loadFraction * 100)}%)`);
      check(loading.loadBiome === 'Cave' && loading.loadMonsters === '', `${name}: 새 캐릭터의 로딩 그림은 흙 동굴, 몬스터 없음 (${loading.loadBiome}, ${loading.loadMonsters || '없음'})`);
      await game.press('다음 도움말', null, { quiet: true });
      const next = await game.state();
      if (next.loading) check(next.loadTip !== loading.loadTip, `${name}: 누르면 다음 도움말 (${next.loadTip})`);
    } else {
      note(`- ${name}: 로딩이 너무 빨리 끝나 사진을 찍지 못했다`);
    }
    check(!!(await game.until(r => r.playing, 30000)), `${name}: 고른 월드로 들어간다`);
    await game.wait(1200);
    if (game.touch) await game.page.touchscreen.tap(width / 2, height / 3);
    await game.send('goto spawn');
    await game.wait(800);
    await game.shot('title-game', '만든 외형으로 들어온 게임');

    // The hub in the title's look; [나가기] asks first.
    if (game.touch) await game.press('메뉴');
    else await game.page.keyboard.press('Escape');
    await game.until(r => r.hub, 2000);
    await game.wait(400);
    await game.shot('title-hub', '허브(판과 글자 단추, 아이콘)');
    await game.press('나가기', '메뉴');
    check((await game.state()).leaveAsked, `${name}: [나가기]는 한 번 더 묻는다`);
    await game.shot('title-hub-ask', '허브의 [저장하고 나가기]·[남기]');
    await game.press('남기', '메뉴');
    let r = await game.state();
    check(!r.leaveAsked && r.playing, `${name}: [남기]면 게임에 남는다`);
    if (!r.hub) {
      if (game.touch) await game.press('메뉴');
      else await game.page.keyboard.press('Escape');
    }
    await game.press('나가기', '메뉴');
    await game.press('저장하고 나가기', '메뉴');
    check(!!(await game.until(x => !x.playing && x.title && x.title.page === 'main', 8000)), `${name}: [저장하고 나가기]로 시작 화면에`);

    // The list shows the character played, its time and the day, in its look.
    await game.press('게임 시작');
    t = await game.title();
    const row = (t.characters || []).find(x => x.startsWith(made + '|')) || '';
    check(/\|Lv \d+\|.+ · 오늘\|/.test(row) && row.endsWith('|' + turned.look), `${name}: 목록에 그 캐릭터(레벨·플레이 시간·오늘·만든 외형) (${row})`);
    await game.shot('title-characters', '캐릭터 목록(걷는 외형, 레벨·시간·마지막 날)');
    await game.press(made);
    t = await game.title();
    const worldRow = (t.worlds || [])[0] || '';
    check(/\|1\|.+ · 오늘(\|\w+)?$/.test(worldRow), `${name}: 월드 목록에 그 월드(1일째·시간·오늘) (${worldRow})`);
    await game.press('뒤로');

    // Deleting asks, names it, and only the answer that deletes does.
    await game.press('지우기', made);
    t = await game.title();
    check(t.ask === 'deletecharacter', `${name}: [지우기]는 먼저 묻는다`);
    check(/캐릭터를 지운다/.test(await game.allText()), `${name}: 물음이 캐릭터 이름과 되돌릴 수 없음을 말한다`);
    await game.shot('title-ask', '지우기 물음([지우기]·[남기기])');
    await game.press('남기기');
    t = await game.title();
    check(t.ask === '' && (t.characters || []).some(x => x.startsWith(made + '|')), `${name}: [남기기]면 남는다`);
    await game.press('지우기', made);
    await game.press('지우기', made);
    t = await game.title();
    check(!(t.characters || []).some(x => x.startsWith(made + '|')), `${name}: 물음의 [지우기]로 지운다 (${(t.characters || []).length}명 남음)`);

    if (name === 'pc') {
      // Less motion: the title stands still.
      await menuPage(game, '설정');
      await game.press('움직임: 보통');
      await menuPage(game, null);
      await game.page.mouse.move(2, 2);
      await game.wait(400);
      const c = await game.page.screenshot();
      await game.wait(1600);
      const d = await game.page.screenshot();
      check(c.equals(d), '움직임: 줄이기면 시작 화면이 멈춘 한 장면');
      await game.shot('title-still', '움직임 줄이기의 시작 화면');
      await menuPage(game, '설정');
      await game.press('움직임: 줄이기');
    }
    await game.context.close();
  }
}

// The test ground (Docs/TestGround.md, 2026-11-26): the world list's [시험장] row starts the picked character, a copy,
// in a world never saved; the panel ([시험판], T on a PC, [메뉴] on a phone) wears a band's set, sets a level, goes to a
// boss's arena and calls an elite; the hit log on the screen shows each hit with its share of the health. Nothing of
// it is saved: the new character is not in the list afterwards. PC and a phone held upright.
async function testground(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    const { width, height } = profile.context.viewport;
    note(`\n## 시험장 ${name} ${width}×${height}\n`);
    const game = await open(browser, run, profile, url);
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: `tg${name}`, newCharacter: true });
    const row = (await game.find('시험장'))[0];
    check(!!row && row.shown, `${name}: 월드 목록에 [시험장] 줄`);
    await game.press('시험장');
    let t = await game.title();
    check(t.world === 'testground', `${name}: [시험장]을 고르면 [시험장 들어가기] (${t.world})`);
    check((await game.find('시험장 들어가기')).length > 0, `${name}: 아래 단추가 [시험장 들어가기]`);
    await game.shot('testground-worlds', '월드 목록의 [시험장] 줄');
    await game.press('시험장 들어가기');
    const playing = await game.until(r => r.playing && r.testground, 45000);
    check(!!playing, `${name}: 시험장에 들어간다`);
    if (!playing) {
      await game.context.close();
      continue;
    }
    await game.wait(1500);
    if (game.touch) await game.page.touchscreen.tap(width / 2, height / 3);
    let tg = await game.ask('test');
    check(tg.on === true && tg.showHits === true, `${name}: 시험장 표시와 맞은 기록 (켜짐 ${tg.on})`);
    check((tg.overlayLines || []).length > 0 && tg.overlay && tg.overlay[2] > 0, `${name}: 화면에 맞은 기록 칸 (${(tg.overlayLines || []).join(' / ')})`);
    const text = await game.allText();
    check(has(text, '저장되지 않는다'), `${name}: 저장되지 않는다는 안내 줄`);

    // The panel: T on a PC, [메뉴] → [시험판] on a phone.
    const openPanel = async () => {
      if (game.touch) {
        await game.press('메뉴');
        await game.until(r => r.hub, 2000);
        await game.press('시험판', '메뉴');
      } else {
        await game.page.keyboard.press('t');
      }
      return !!(await game.until(r => r.window === '시험판', 3000));
    };
    check(await openPanel(), `${name}: 시험판이 열린다 (${game.touch ? '[메뉴] → [시험판]' : 'T'})`);
    await game.shot('testground-level', '시험판: 레벨');
    const fits = async what => {
      const shown = (await game.buttons()).filter(b => b.shown);
      const out = shown.filter(b => b.rect[0] < -0.5 || b.rect[1] < -0.5 || b.rect[0] + b.rect[2] > width + 0.5 || b.rect[1] + b.rect[3] > height + 0.5);
      check(out.length === 0, `${name} ${what}: 단추가 화면 안 (${out.map(b => b.label).slice(0, 4).join(', ') || '모두'})`);
      if (game.touch) {
        const low = shown.filter(b => b.rect[3] < 43.5 && b.label !== '창 닫기');
        check(low.length === 0, `${name} ${what}: 휴대폰 단추 44점 (${low.map(b => `${b.label} ${Math.round(b.rect[3])}`).slice(0, 4).join(', ') || '모두'})`);
      }
    };
    await fits('레벨');
    // A level with a defensive build.
    await game.press('Lv 10', '레벨');
    await game.press('방어 빌드', '레벨 포인트');
    tg = await game.ask('test');
    check(tg.level === 10, `${name}: [Lv 10] → [방어 빌드]로 레벨 10 (${tg.level}, "${tg.status}")`);
    // The iron set, rare.
    await game.press('장비', '시험판 쪽');
    await game.press('철', '단계');
    await game.press('희귀', '등급');
    await game.shot('testground-gear', '시험판: 장비(철·희귀를 고름)');
    await fits('장비');
    await game.press('철 세트 입기', '장비 입기');
    tg = await game.ask('test');
    const worn = (tg.worn || []).filter(w => w.startsWith('iron_') && w.includes('|Rare|'));
    check(worn.length === 6, `${name}: 철 세트 여섯 벌(희귀)을 입었다 (${(tg.worn || []).join(', ')})`);
    check(/^철 세트/.test(tg.status || ''), `${name}: 답이 시험판에 ("${tg.status}")`);
    const armor = tg.armor;
    // A hunting set and a boss set of the band, all their pieces at once (Docs/Gear.md).
    await game.press('서리 늑대', '세트');
    tg = await game.ask('test');
    const wolf = (tg.worn || []).filter(w => w.startsWith('frostwolf_'));
    check(wolf.length === 6 && /^서리 늑대 세트 6부위/.test(tg.status || ''), `${name}: [서리 늑대]로 사냥 세트 여섯 부위 (${wolf.length}, "${tg.status}")`);
    await game.shot('testground-gearsets', '시험판: 세트·정예 고유 단추');
    await game.press('동굴 수호자', '세트');
    tg = await game.ask('test');
    check((tg.worn || []).filter(w => /^warden_/.test(w)).length === 3, `${name}: [동굴 수호자]로 보스 세트 세 부위 (${(tg.worn || []).join(', ')})`);
    await game.press('철 세트 입기', '장비 입기');
    tg = await game.ask('test');
    // Never felled while watching the hits.
    await game.press('생존', '시험판 쪽');
    await game.press('죽지 않기: 끔', '생존');
    tg = await game.ask('test');
    check(tg.undying === true, `${name}: [죽지 않기] 켬`);
    await game.shot('testground-survive', '시험판: 생존');
    // To the first boss's arena; the panel shuts.
    await game.press('이동', '시험판 쪽');
    await game.shot('testground-travel', '시험판: 이동(보스·던전·들판)');
    await fits('이동');
    await game.press('동굴 수호자', '보스');
    const shut = await game.until(r => r.window === '', 3000);
    check(!!shut, `${name}: 보스로 가면 시험판이 닫힌다`);
    tg = await game.ask('test');
    check(/동굴 수호자/.test(tg.status || ''), `${name}: 동굴 수호자의 방으로 ("${tg.status}")`);
    await game.wait(1500);
    await game.shot('testground-arena', '동굴 수호자의 방 앞');
    // An elite called from the panel, which comes at the player.
    check(await openPanel(), `${name}: 시험판을 다시 연다`);
    await game.press('몬스터', '시험판 쪽');
    await game.press('흙 동굴', '생물군계');
    await game.press('우두머리', '몬스터 종류');
    await game.shot('testground-monsters', '시험판: 몬스터(흙 동굴·우두머리)');
    await fits('몬스터');
    const kinds = (await game.buttons()).filter(b => b.row === '몬스터' && b.shown);
    const kind = kinds.find(b => / M$/.test(b.label)) || kinds[0];
    check(!!kind, `${name}: 흙 동굴 몬스터 목록 (${kinds.length}종)`);
    if (kind) await game.press(kind.label, '몬스터');
    await game.until(r => r.window === '', 3000);
    tg = await game.ask('test');
    check(/우두머리/.test(tg.status || ''), `${name}: 우두머리를 불렀다 ("${tg.status}")`);
    // Wait for a hit (the elite, its two, or the boss).
    const hit = await game.until(x => (x.hits || []).length > 0, 25000, () => game.ask('test'));
    check(!!hit, `${name}: 맞았다`);
    if (hit) {
      const last = hit.hits[hit.hits.length - 1];
      check(last.amount > 0 && last.pct > 0 && /%/.test(last.line), `${name}: 맞은 기록 줄 "${last.line}" (원래 ${last.raw}, 방어 ${last.armor}/${last.bandArmor}, ${Math.round(last.through)}% 들어옴)`);
      check(Math.abs(last.armor - armor) < 1.5, `${name}: 기록의 방어가 입은 철 세트의 방어 (${last.armor} / ${armor})`);
      await game.wait(600);
      tg = await game.ask('test');
      check((tg.overlayLines || []).some(l => l.includes('%')), `${name}: 화면의 맞은 기록에 % (${(tg.overlayLines || []).slice(0, 2).join(' / ')})`);
    }
    await game.shot('testground-hits', '맞은 기록(누가·무엇·몇 %)');
    check(await openPanel(), `${name}: 시험판(맞은 기록 쪽)`);
    await game.press('맞은 기록', '시험판 쪽');
    await game.shot('testground-log', '시험판: 맞은 기록(방어 비와 목표)');
    await game.press('창 닫기');
    await game.until(r => r.window === '', 2000);

    // Out: [시험장 나가기], and the new character is in no list (nothing was saved).
    if (game.touch) await game.press('메뉴');
    else await game.page.keyboard.press('Escape');
    await game.until(r => r.hub, 2000);
    await game.press('나가기', '메뉴');
    check((await game.find('시험장 나가기', '메뉴')).length > 0, `${name}: 나가기는 [시험장 나가기]`);
    await game.shot('testground-leave', '나가기 물음(저장 안 됨)');
    await game.press('시험장 나가기', '메뉴');
    check(!!(await game.until(x => !x.playing && x.title && x.title.page === 'main', 8000)), `${name}: 시작 화면으로`);
    await game.press('게임 시작');
    t = await game.title();
    // A fresh browser: had the test ground saved the character, it would be in the list now.
    check((t.characters || []).length === 0, `${name}: 시험장에서 한 캐릭터는 저장되지 않았다 (목록 ${(t.characters || []).length}명)`);
    await game.context.close();
  }
}

// Hunting grounds and monsters by the roads (version 8, Docs/HuntingGrounds.md): a new world has two hunting grounds
// to a biome; standing at one, a crowd comes and keeps coming; the map shows it once seen.
async function hunt(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 사냥터 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('equip iron_sword; equip iron_armor; heal; xp 3000');
    let h = await game.ask('hunt');
    const biomes = new Set((h.grounds || []).map(g => g.biome));
    check(h.generator >= 8 && (h.grounds || []).length >= biomes.size && (h.grounds || []).length <= 2 * biomes.size && biomes.size >= 4,
      `${name}: 새 월드(${h.generator}판)에 생물군계마다 사냥터 한두 곳(알맞은 방이 있는 만큼) (${(h.grounds || []).length}곳, 생물군계 ${biomes.size})`);
    await game.send('goto hunt 0');
    h = await game.until(r => r.grounds && r.grounds[0] && r.grounds[0].living >= r.first, 8000, () => game.ask('hunt')) || await game.ask('hunt');
    const first = (h.grounds || [])[0] || {};
    check(h.inside && first.living >= h.first, `${name}: 사냥터에 서면 몬스터가 무리로 나온다 (${first.biome} 반지름 ${first.radius}, ${first.living}마리)`);
    await game.send('monsters hold');
    await game.shot(`hunt-ground-${name}`, '사냥터 안: 몬스터 무리');
    check(await openScreen(game, '지도'), `${name}: [지도]가 열린다`);
    await game.wait(600);
    const legend = (await game.buttons()).filter(b => b.row === '범례').map(b => b.label);
    check(legend.includes('사냥터'), `${name}: 지도 범례에 [사냥터] (${legend.join(', ')})`);
    const marks = (await game.buttons()).filter(b => b.row === '지도 표시' && b.label === '사냥터');
    check(marks.length > 0, `${name}: 지도에 본 사냥터의 표시 (${marks.length})`);
    if (marks.length > 0) await game.press('사냥터', '지도 표시');
    await game.wait(300);
    check(has(await game.allText(), '몬스터가 계속 나온다'), `${name}: 사냥터 카드의 설명`);
    await game.shot(`hunt-map-${name}`, '지도의 사냥터 표시와 카드');
    await game.context.close();
  }
}

// The harvest props (version 9, Docs/Harvest.md): a new world has them in place of the floor's forage; one swing picks
// a patch of mushrooms, it leaves its stubs (walked over), and it is back after a night's sleep.
async function harvest(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 수확 오브젝트 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1200);
    await game.send('monsters hold; heal');
    let h = await game.ask('harvest');
    check(h.generator >= 9 && h.grown > 300 && h.forage === 0, `${name}: 새 월드(${h.generator}판)에 수확 오브젝트 ${h.grown}개, 바닥 채집물 ${h.forage}개`);
    await game.send('goto harvest');
    await game.wait(900);
    h = await game.ask('harvest');
    check(/^(MushroomPatch|HerbBush|FrostGeode|MithrilRock|PepperBush|VoidPod|ClamBed|AmberRock)$/.test(h.ahead), `${name}: 앞에 수확 오브젝트 (${h.ahead})`);
    const kind = h.ahead;
    const before = Object.values(h.bag || {}).reduce((a, b) => a + b, 0);
    await game.shot(`harvest-before-${name}`, `수확 오브젝트 앞(${kind})`);
    for (let i = 0; i < 8 && /^(MushroomPatch|HerbBush|FrostGeode|MithrilRock|PepperBush|VoidPod|ClamBed|AmberRock)$/.test(h.ahead); i++) {
      await game.send('attack on');
      await game.wait(500);
      await game.send('attack off');
      h = await game.ask('harvest');
    }
    const after = Object.values(h.bag || {}).reduce((a, b) => a + b, 0);
    check(/(Picked|Broken|Empty)$/.test(h.ahead) && !h.solid && after > before, `${name}: 치면 남은 것(${h.ahead}, 밟고 지나감)과 가방에 ${after - before}개`);
    await game.shot(`harvest-after-${name}`, `딴 뒤(${h.ahead})`);
    await game.send(`clock ${h.day + 1} 8`);
    await game.wait(2500);
    h = await game.ask('harvest');
    check(h.ahead === kind, `${name}: 다음 날 아침이면 다시 자란다 (${h.ahead}, ${h.day}일)`);
    await game.send('face off');
    await game.context.close();
  }
}

// The levels a spot is for (Docs/ZoneLevels.md): by the place's name under the minimap, the banner of a new area (a
// hunting ground here) with a warning for a character short of it, and the map's zone labels.
async function zones(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 구역 레벨 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1500);
    await game.send('monsters hold; heal');
    let t = await game.texts();
    const line = (t.hud || []).find(l => /Lv \d+~\d+/.test(l)) || '';
    check(!!line, `${name}: 미니맵 아래 지명 옆에 레벨 구간 (${line})`);
    await game.send('goto hunt 1');
    const banner = await game.until(x => has(x.banner, 'Lv'), 9000, game.texts);
    check(!!banner && has(banner.banner, '사냥터 ·'), `${name}: 사냥터에 들어가면 "사냥터 · 생물군계 · Lv" 띠 (${banner ? banner.banner : '없음'})`);
    check(!!banner && /위험/.test(banner.banner), `${name}: 레벨 1 캐릭터에게는 위험 표시 (${banner ? banner.banner : ''})`);
    await game.shot(`zones-banner-${name}`, '사냥터 띠와 지명 옆 레벨(주황·빨강)');
    check(await openScreen(game, '지도'), `${name}: [지도]가 열린다`);
    await game.wait(600);
    const legend = (await game.buttons()).filter(b => b.row === '범례').map(b => b.label);
    check(legend.includes('구역'), `${name}: 지도 범례에 [구역] (${legend.join(', ')})`);
    await game.shot(`zones-map-${name}`, '지도의 구역 고리와 "n구역 · Lv a~b" 이름표');
    await game.context.close();
  }
}

// The grown towns (version 10, Docs/Towns.md; 11 laid out anew, Docs/TownLayout.md): the dawn village (radius 30) round the player at the start, its buildings
// and people; the royal city (radius 48), its palace and court.
async function towns(browser) {
  for (const name of ['pc', 'phone']) {
    const profile = Profiles[name];
    note(`\n## 마을·왕도 (${name === 'pc' ? 'PC' : '휴대폰 세로'})\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo();
    }
    await game.wait(1500);
    await game.send('monsters hold; heal; clock 9');
    await game.wait(1500);
    let t = await game.ask('town');
    const b = t.buildings || {};
    check(t.generator >= 10 && t.place === 'dawn_village' && t.radius === 30, `${name}: 새 월드(${t.generator}판)의 새벽 마을 반지름 ${t.radius}(시트 ${t.sheetRadius})`);
    check(b.Inn >= 1 && b.Smithy >= 1 && b.Shop >= 2 && b.Temple >= 1 && b.Stable >= 1 && b.Cottage >= 8,
      `${name}: 마을의 건물 (여관 ${b.Inn}, 대장간 ${b.Smithy}, 상점 ${b.Shop}, 신전 ${b.Temple}, 마구간 ${b.Stable}, 오두막 ${b.Cottage}, 노점 ${b.MarketStall})`);
    check(t.people > 0, `${name}: 화면에 마을 사람들 (${t.people}명)`);
    await game.shot(`towns-village-${name}`, '새벽 마을 광장: 시장·우물·마을 사람들');
    if (t.generator >= 11) check(t.marketX * t.marketX + t.marketY * t.marketY > 9, `${name}: 11판 마을 시장이 가운데에서 어긋남 (${t.marketX},${t.marketY})`);
    await game.send(t.generator >= 11 ? 'goto market dawn_village' : 'goto 0 12');
    await game.wait(1500);
    await game.shot(`towns-village-north-${name}`, t.generator >= 11 ? '새벽 마을 시장(가운데에서 어긋난 광장)·굽은 길' : '새벽 마을 북쪽: 여관·대장간');
    await game.send('goto place royal_city');
    await game.wait(2500);
    t = await game.ask('town');
    const c = t.buildings || {};
    check(t.place === 'royal_city' && t.radius === (t.generator >= 11 ? 55 : 48), `${name}: 왕도 반지름 ${t.radius}`);
    check(c.Palace === 1 && c.Barracks === 1 && c.Temple >= 2 && c.Inn >= 1 && c.Cottage >= 10,
      `${name}: 왕도의 건물 (왕궁 ${c.Palace}, 병영 ${c.Barracks}, 예배당 ${c.Temple}, 여관 ${c.Inn}, 상점 ${c.Shop}, 집 ${c.Cottage}, 노점 ${c.MarketStall})`);
    check(t.people > 0, `${name}: 왕도에 사람들 (${t.people}명)`);
    if (t.generator >= 11) {
      check(t.courtY > 15, `${name}: 11판 왕도 성이 북쪽 끝 (${t.courtX},${t.courtY})`);
      await game.send('goto court royal_city');
      await game.wait(2000);
    }
    await game.shot(`towns-city-court-${name}`, '왕도 안뜰: 양탄자·기둥·왕좌·왕궁·근위병');
    await game.send(t.generator >= 11 ? 'goto market royal_city' : 'goto 0 -32');
    await game.wait(2000);
    await game.shot(`towns-city-market-${name}`, '왕도 남쪽 시장 광장');
    if (t.generator >= 11) {
      // The mining town and the harbour, towns of radius 38 from version 11 (묶음 T4).
      for (const [id, label] of [['iron_valley', '철곡 광산촌: 갱도 입구·선로'], ['mist_harbor', '물안개 항구: 호수·잔교·배']]) {
        await game.send(`goto market ${id}`);
        await game.wait(2500);
        const m = await game.ask('town');
        const mb = m.buildings || {};
        check(m.place === id && m.radius === 38 && mb.Inn >= 1 && mb.Shop >= 2, `${name}: ${id} 반지름 ${m.radius}, 여관 ${mb.Inn}, 상점 ${mb.Shop}, 노점 ${mb.MarketStall}`);
        check(m.people > 0, `${name}: ${id}에 사람들 (${m.people}명)`);
        await game.shot(`towns-${id}-${name}`, label);
      }
    }
    await game.context.close();
  }
}

// The ultimate slot (Docs/ClassW0.md W0b, 2026-11-30): a knight (class id warrior) learns 심판의 검 and uses
// it by T on the PC and its big button over the skills on phones. The cut-in plays on this screen (in, hold, out), the
// long cooldown starts on the host and the button, and blows pass through for its guard.
async function ultimate(browser) {
  for (const name of ['pc', 'phone-small', 'phone-wide-small']) {
    const profile = Profiles[name];
    const { width, height } = profile.context.viewport;
    note(`\n## 필살기 칸 ${name} ${width}×${height} (W0b)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
      await game.send('classes warrior');
    } else {
      await game.startSolo('playtest', false, 'warrior');
    }
    await game.wait(1000);
    await game.send('xp 400000; goto wild; heal');
    await game.wait(800);
    let reply = await game.send('learn judgement_sword');
    check(/ok learn judgement_sword 1/.test(reply || ''), `${name}: 심판의 검을 배운다 (${reply})`);
    let s = await game.until(t => t.ultimate === 'judgement_sword', 3000);
    check(!!s, `${name}: 필살기 칸에 들어간다`);
    await game.wait(500);
    const buttons = (await game.buttons()).filter(b => b.shown);
    const button = buttons.find(b => b.label === '필살기');
    check(!!button, `${name}: 필살기 단추가 그려진다`);
    if (button) {
      const [x, y, w, h] = button.rect;
      check(x >= 0 && y >= 0 && x + w <= width + 0.5 && y + h <= height + 0.5, `${name}: 필살기 단추가 화면 안 (${x.toFixed(0)},${y.toFixed(0)} ${w}×${h})`);
      const over = buttons.filter(b => b !== button && b.rect[0] < x + w && x < b.rect[0] + b.rect[2] && b.rect[1] < y + h && y < b.rect[1] + b.rect[3]);
      check(over.length === 0, `${name}: 다른 단추와 겹치지 않는다${over.length ? ` (겹침: ${over.map(b => b.label).join(', ')})` : ''}`);
      if (game.touch) check(w >= 56, `${name}: 큰 단추 (${w}점)`);
    }
    await game.shot(`ultimate-ready-${name}`, '필살기 단추(준비되면 금빛 테두리)');

    await game.send('spawn slime 3 0; spawn slime -3 1');
    await game.wait(300);
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    // A phone's report may come after the one second it lasts: counted, and its name read while it is up.
    s = await game.until(t => t.cutIns >= 1, 2000);
    check(!!s, `${name}: 내 화면에 컷신이 나온다 (${s ? `${s.cutIns}번, ${s.cutIn || '끝남'}` : '없음'})`);
    if (s && s.cutIn) check(s.cutInName === '심판의 검', `${name}: 컷신에 필살기 이름 (${s.cutInName})`);
    await game.wait(200);
    await game.shot(`ultimate-cutin-${name}`, '컷신: 클래스 색 붓 띠와 이름, 확대');
    s = await game.state();
    check(s.ultimatesUsed === 1, `${name}: 호스트가 한 번 썼다 (${s.ultimatesUsed})`);
    check(s.ultimateTicks > 30 * 80, `${name}: 긴 재사용 대기 (${(s.ultimateTicks / 30).toFixed(0)}초)`);
    s = await game.until(t => t.cutIn === '', 2500);
    check(!!s && s.zoom === 1, `${name}: 컷신이 1초쯤에 끝나고 시야가 돌아온다`);
    await game.shot(`ultimate-cooling-${name}`, '쓴 뒤 필살기 단추의 대기 그늘과 남은 시간');
    if (game.touch) await game.press('필살기', undefined, { quiet: true });
    else await game.page.keyboard.press('KeyT');
    await game.wait(400);
    s = await game.state();
    check(s.ultimatesUsed === 1 && s.cutIns === 1, `${name}: 대기 중에는 다시 쓰지 못한다 (${s.ultimatesUsed}, 컷신 ${s.cutIns})`);

    // The class's own rule (W0c): the knight's resolve, gold dots under the mana (Docs/ClassW1/knight.md).
    await game.send('mechanic 6');
    s = await game.until(t => t.mechanicClient === 6, 3000);
    check(!!s && s.mechanic === 'resolve' && s.mechanicShown, `${name}: 생명력·마나 아래 장치 점 (${s ? `${s.mechanic} ${s.mechanicClient} ${s.mechanicShown}` : '안 옴'})`);
    await game.shot(`mechanic-${name}`, '마나 아래 기사의 결의 금빛 점 6/10');
    await game.context.close();
  }
}

// The pyromancer (W1, Docs/ClassW1/pyromancer.md, 2026-12-01): 지옥불 stacks burn and shows the stacks as dots under
// the mana, 점화 sets them off, 불타는 땅 burns where aimed, 유성우 (the ultimate) rains on a spread. PC by keys and the
// mouse, a small phone by its buttons (a skill button alone aims at the nearest foe).
async function pyromancer(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 화염술사 ${name} (W1)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'fire_mage');
    }
    await game.wait(1000);
    // Slots: 화염 고리, 지옥불, 점화, 불타는 땅.
    await game.send('classes fire_mage; xp 400000; teach; classes fire_mage 2,10,4,3; goto wild; heal; mana 1000');
    await game.wait(600);
    await game.send('scene pyro; monsters hold');
    await game.wait(600);
    // Mana refilled before each: the screen holds no more than the most there is, so several in a row would run dry.
    const press = async (slot, key) => {
      await game.send('mana 1000');
      await game.wait(200);
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(500);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    // 화염 고리 first, while the nearest slime is inside its 2.4: 지옥불 knocks them back out of it.
    await press(0, 'KeyQ');
    let s = await game.state();
    check(s.burnStacks >= 1, `${name}: 화염 고리가 층을 쌓는다 (${s.burnStacks})`);
    const ringStacks = s.burnStacks;
    await press(1, 'KeyE');
    s = await game.until(t => t.burnStacks > ringStacks && t.mechanicClient >= 1, 3000);
    check(!!s && s.mechanic === 'burn_stack', `${name}: 지옥불이 화상 층을 더한다 (${s ? `${s.burnStacks}층, 점 ${s.mechanicClient}` : '안 옴'})`);
    check(!!s && s.mechanicShown, `${name}: 마나 아래 화상 층 점`);
    await game.shot(`pyro-stacks-${name}`, '화염 고리와 지옥불 뒤: 슬라임 발밑 불꽃, 마나 아래 화상 층 점');
    await press(2, 'KeyR');
    s = await game.until(t => t.burnStacks === 0, 2000);
    check(!!s, `${name}: 점화가 층을 모두 터뜨린다`);
    await game.shot(`pyro-ignite-${name}`, '점화: 층 있던 슬라임마다 터짐');
    await press(3, 'KeyF');
    s = await game.until(t => t.zones === 1, 2000);
    check(!!s, `${name}: 불타는 땅이 깔린다`);
    await game.wait(1200);
    await game.shot(`pyro-zone-${name}`, '불타는 땅: 겨눈 곳에 0.5초마다 불꽃');

    let reply = await game.send('learn meteor_shower');
    check(/ok learn meteor_shower 1/.test(reply || ''), `${name}: 유성우를 배운다 (${reply})`);
    s = await game.until(t => t.ultimate === 'meteor_shower', 3000);
    await game.send('mana 1000');
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed === 1, 3000);
    check(!!s, `${name}: 유성우를 쓴다`);
    await game.wait(2500);
    await game.shot(`pyro-meteors-${name}`, '유성우: 겨눈 곳 둘레에 유성이 떨어진다');

    // The rest as the document has them (2026-12-01): 불기둥 rises late and hard, 연소 strikes the one aimed at, 화염
    // 방패 burns about the player, the flame under a monster grows with its stacks, 불사조 강림 flies out and back.
    // Slots: 지옥불, 불기둥, 연소, 화염 방패.
    await game.send('classes fire_mage 10,8,9,7; heal; mana 1000; scene pyro; monsters hold');
    await game.wait(800);
    await press(0, 'KeyQ');
    s = await game.until(t => t.burnStacksClient >= 3, 3000);
    check(!!s, `${name}: 화면이 몬스터의 화상 층을 안다 (${s ? s.burnStacksClient : '안 옴'})`);
    await game.shot(`pyro-flames-${name}`, '지옥불 뒤: 슬라임 발밑 불꽃이 층만큼 크다');
    await press(1, 'KeyE');
    s = await game.until(t => t.zones >= 1, 2000);
    check(!!s, `${name}: 불기둥이 세워진다`);
    await game.wait(500);
    await game.shot(`pyro-pillar-${name}`, '불기둥: 0.6초 뒤 솟아 크게 친다');
    await game.wait(2200);
    await press(2, 'KeyR');
    await press(3, 'KeyF');
    s = await game.until(t => t.zones >= 1, 2000);
    check(!!s, `${name}: 화염 방패가 둘레를 태운다`);
    await game.shot(`pyro-shield-${name}`, '화염 방패: 몸 둘레 불꽃 고리');

    await game.send('unlearn meteor_shower');
    reply = await game.send('learn phoenix_descent');
    check(/ok learn phoenix_descent 1/.test(reply || ''), `${name}: 불사조 강림을 배운다 (${reply})`);
    await game.until(t => t.ultimate === 'phoenix_descent', 3000);
    await game.send('mana 1000; hurt 40');
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.firebirds === 1, 3000);
    check(!!s, `${name}: 불새가 날아간다`);
    await game.wait(400);
    await game.shot(`pyro-phoenix-${name}`, '불사조 강림: 불새가 겨눈 쪽으로 날아갔다 돌아온다');
    s = await game.until(t => t.firebirds === 0, 4000);
    check(!!s, `${name}: 불새가 돌아온다`);
    await game.context.close();
  }
}

// The cryomancer (W1, Docs/ClassW1/cryomancer.md, 2026-12-01): 서리 고리 stacks frost and shows the stacks as dots
// under the mana, 동결 (its ㄱ 깊은 동결, two seconds) freezes those with stacks, 서리 폭발 shatters them, 얼음벽 stands
// ice in the way, 절대영도 (the ultimate) freezes all around. PC by keys and the mouse, a small phone by its buttons.
async function cryomancer(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 빙결술사 ${name} (W1)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'cryomancer');
    }
    await game.wait(1000);
    // Slots: 서리 고리, 동결, 서리 폭발, 얼음벽.
    await game.send('classes cryomancer; xp 400000; teach 5; fork deep_freeze 1; classes cryomancer 1,4,6,7; goto wild; heal; mana 1000');
    await game.wait(600);
    await game.send('scene cryo; monsters hold');
    await game.wait(600);
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    await press(0, 'KeyQ');
    let s = await game.until(t => t.frostStacks >= 1 && t.mechanicClient >= 1, 3000);
    check(!!s && s.mechanic === 'frost_stack', `${name}: 서리 고리가 냉기 층을 쌓는다 (${s ? `${s.frostStacks}층, 점 ${s.mechanicClient}` : '안 옴'})`);
    check(!!s && s.mechanicShown, `${name}: 마나 아래 냉기 층 점`);
    await game.shot(`cryo-frost-${name}`, '서리 고리 뒤: 슬라임이 하늘색으로 물들고, 마나 아래 냉기 층 점');
    await press(1, 'KeyE');
    s = await game.until(t => t.frozen >= 1, 1500);
    check(!!s, `${name}: 동결이 층 있는 슬라임을 얼린다 (${s ? s.frozen : '안 옴'})`);
    await game.shot(`cryo-freeze-${name}`, '동결: 언 슬라임(하늘색, 멈춤)');
    await press(2, 'KeyR');
    s = await game.until(t => t.shatters >= 1, 1500);
    check(!!s, `${name}: 서리 폭발이 언 슬라임을 깬다 (${s ? s.shatters : '안 옴'})`);
    await game.shot(`cryo-shatter-${name}`, '서리 폭발: 언 슬라임마다 터짐');
    await game.send('mana 1000');
    await press(3, 'KeyF');
    s = await game.until(t => t.ice >= 1, 2000);
    check(!!s, `${name}: 얼음벽이 선다 (${s ? s.ice : '안 옴'}칸)`);
    await game.wait(300);
    await game.shot(`cryo-wall-${name}`, '얼음벽: 앞에 벽 칸(슬라임이 선 칸은 비운다)');

    let reply = await game.send('learn absolute_zero');
    check(/ok learn absolute_zero 1/.test(reply || ''), `${name}: 절대영도를 배운다 (${reply})`);
    s = await game.until(t => t.ultimate === 'absolute_zero', 3000);
    await game.send('mana 1000');
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed === 1 && t.frozen >= 1, 3000);
    check(!!s, `${name}: 절대영도가 둘레를 얼린다 (${s ? s.frozen : '안 옴'})`);
    await game.wait(400);
    await game.shot(`cryo-zero-${name}`, '절대영도: 둘레 슬라임이 모두 언다');

    // 빙하 (the other ultimate): only one of the two is learned, so a reset, then 빙하 on fresh slimes in front.
    reply = await game.send('learn glacier');
    check(/refused/.test(reply || ''), `${name}: 절대영도를 배운 채로는 빙하를 못 배운다 (${reply})`);
    reply = await game.send('resetskills');
    check(/ok resetskills$/.test(reply || ''), `${name}: 스킬 초기화 (${reply})`);
    reply = await game.send('learn glacier');
    check(/ok learn glacier 1/.test(reply || ''), `${name}: 빙하를 배운다 (${reply})`);
    await game.send('scene cryo; monsters hold; mana 1000');
    s = await game.until(t => t.ultimate === 'glacier', 3000);
    check(!!s, `${name}: 필살기 칸이 빙하로 바뀐다`);
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    // The ring stands only on bare floor, so a narrow passage takes fewer tiles of it.
    s = await game.until(t => t.frozen >= 1 && t.ice >= 1, 2500);
    const seen = s || (await game.state());
    check(!!s, `${name}: 빙하가 앞 반원을 가두고 얼린다 (${seen.frozen}마리, 얼음 ${seen.ice}칸, 필살기 ${seen.ultimatesUsed}번)`);
    await game.wait(150);
    await game.shot(`cryo-glacier-${name}`, '빙하: 앞 반원에 얼음 호, 안의 슬라임이 언다');
    await game.context.close();
  }
}

// The ranger (W1, Docs/ClassW1/ranger.md, 2026-12-02): 사냥꾼의 표식 marks the slime nearest the aim five deep (a red
// reticle on it, red dots under the mana), 덫 sets a trap underfoot, 연발 사격 adds to the mark, 저격 자세 goes on and off;
// then the ultimate 화살 폭풍. PC by keys and the mouse, a small phone by its buttons.
async function ranger(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 레인저 ${name} (W1)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'archer');
    }
    await game.wait(1000);
    // Slots: 사냥꾼의 표식, 덫, 연발 사격, 저격 자세.
    await game.send('classes archer; xp 400000; teach 5; classes archer 1,4,0,9; goto wild; heal; mana 1000');
    await game.wait(600);
    await game.send('scene ranger; monsters hold');
    await game.wait(600);
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    await press(0, 'KeyQ');
    let s = await game.until(t => t.markStacks >= 5 && t.markedClient >= 1 && t.mechanicClient >= 5, 3000);
    const seen = s || (await game.state());
    check(!!s && s.mechanic === 'mark', `${name}: 사냥꾼의 표식이 다섯 겹 (${seen.markStacks}층, 화면 ${seen.markedClient}마리, 점 ${seen.mechanicClient})`);
    check(!!s && s.mechanicShown, `${name}: 마나 아래 표식 층 점`);
    await game.shot(`ranger-mark-${name}`, '사냥꾼의 표식: 슬라임 위 붉은 조준 고리, 마나 아래 붉은 점 다섯');
    await press(1, 'KeyE');
    s = await game.until(t => t.snares >= 1, 1500);
    check(!!s, `${name}: 덫이 발밑에 놓인다 (${s ? s.snares : '안 옴'})`);
    // Before it springs the trap is on screen too (a ground mark in the snapshot, 2026-12-02).
    s = await game.until(t => t.snaresClient >= 1, 1500);
    check(!!s, `${name}: 터지기 전의 덫이 화면에 보인다 (${s ? s.snaresClient : '안 옴'})`);
    await game.send('mana 1000');
    await press(2, 'KeyR');
    await game.wait(300);
    await game.shot(`ranger-volley-${name}`, '덫(발밑)과 연발 사격의 부채꼴 화살');
    await press(3, 'KeyF');
    s = await game.until(t => t.toggleOn, 1500);
    check(!!s, `${name}: 저격 자세가 켜진다`);
    await game.shot(`ranger-stance-${name}`, '저격 자세를 켠 모습(휴대폰 칸에 "켬")');
    await press(3, 'KeyF');
    s = await game.until(t => !t.toggleOn, 1500);
    check(!!s, `${name}: 다시 누르면 저격 자세가 꺼진다`);
    await game.shot(`ranger-stance-off-${name}`, '저격 자세를 끈 모습: 회색 "해제" 글자, 스킬 효과 없음');

    const reply = await game.send('learn arrow_storm');
    check(/ok learn arrow_storm 1/.test(reply || ''), `${name}: 화살 폭풍을 배운다 (${reply})`);
    s = await game.until(t => t.ultimate === 'arrow_storm', 3000);
    await game.send('mana 1000');
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed === 1, 3000);
    check(!!s, `${name}: 화살 폭풍을 쓴다 (${s ? s.ultimatesUsed : '안 옴'})`);
    await game.wait(400);
    await game.shot(`ranger-storm-${name}`, '화살 폭풍: 겨눈 곳에 넓은 화살 비');
    await game.context.close();
  }
}

// The priest (W1, Docs/ClassW1/priest.md, 2026-12-02): hurt, 치유 fills the player back and gathers faith (white dots
// under the mana), 보호막 puts a shield on, 치유의 샘 lays holy ground (a gold ring the client shows), 신앙의 오라 goes
// on and off; then the ultimate 천상의 은총. PC by keys and the mouse, a small phone by its buttons.
async function priest(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 프리스트 ${name} (W1)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'priest');
    }
    await game.wait(1000);
    // Slots: 치유, 보호막, 치유의 샘, 신앙의 오라.
    await game.send('classes priest; xp 400000; teach 5; classes priest 1,3,5,8; goto wild; mana 1000');
    await game.wait(600);
    await game.send('scene priest; monsters hold');
    await game.wait(600);
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    await game.send('heal 20');
    await game.wait(300);
    const hurt = await game.state();
    await press(0, 'KeyQ');
    let s = await game.until(t => t.healthShare > hurt.healthShare + 0.1 && t.mechanicClient >= 1, 3000);
    const seen = s || (await game.state());
    check(!!s && s.mechanic === 'faith', `${name}: 치유가 생명력을 채우고 신앙이 쌓인다 (${hurt.healthShare.toFixed(2)} → ${seen.healthShare.toFixed(2)}, 신앙 ${seen.mechanicClient})`);
    check(!!s && s.mechanicShown, `${name}: 마나 아래 신앙 점`);
    await game.shot(`priest-heal-${name}`, '치유: 내 몸에 빛, 마나 아래 흰 신앙 점');
    await press(1, 'KeyE');
    s = await game.until(t => t.holyShield > 0, 1500);
    check(!!s, `${name}: 보호막이 걸린다 (${s ? s.holyShield.toFixed(0) : '안 옴'})`);
    s = await game.until(t => (t.holyMarksClient & 1) !== 0, 1500);
    check(!!s, `${name}: 화면이 보호막 표시(금빛 방울)를 받는다`);
    await game.send('mana 1000');
    await press(2, 'KeyR');
    s = await game.until(t => t.holyFields >= 1 && t.springsClient >= 1, 1500);
    check(!!s, `${name}: 치유의 샘이 놓이고 화면에 보인다 (${s ? s.springsClient : '안 옴'})`);
    await game.wait(300);
    await game.shot(`priest-spring-${name}`, '보호막과 치유의 샘: 몸에 금빛 방울, 땅에 금빛 고리');
    await press(3, 'KeyF');
    s = await game.until(t => t.toggleOn, 1500);
    check(!!s, `${name}: 신앙의 오라가 켜진다`);
    await game.shot(`priest-aura-${name}`, '신앙의 오라를 켠 모습(칸에 "켬")');
    await press(3, 'KeyF');
    s = await game.until(t => !t.toggleOn, 1500);
    check(!!s, `${name}: 다시 누르면 오라가 꺼진다`);

    const reply = await game.send('learn heavens_grace');
    check(/ok learn heavens_grace 1/.test(reply || ''), `${name}: 천상의 은총을 배운다 (${reply})`);
    s = await game.until(t => t.ultimate === 'heavens_grace', 3000);
    await game.send('mana 1000');
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed === 1, 3000);
    check(!!s, `${name}: 천상의 은총을 쓴다 (${s ? s.ultimatesUsed : '안 옴'})`);
    await game.wait(600);
    await game.shot(`priest-grace-${name}`, '천상의 은총: 넓은 금빛 장판');
    await game.context.close();
  }
}

// The berserker (W1, Docs/ClassW1/berserker.md, 2026-12-02): 피의 베기 costs health and fills rage (a red bar under the
// mana), 도약 강타 jumps, 회오리 spins (the slot reads "켬" while on), 사슬 끌기 drags the far slime in; then the
// ultimate 피의 광란. PC by keys and the mouse, a small phone by its buttons.
async function berserker(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 버서커 ${name} (W1)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'berserker');
    }
    await game.wait(1000);
    // Slots: 피의 베기, 도약 강타, 회오리, 사슬 끌기.
    await game.send('classes berserker; xp 400000; teach 5; classes berserker 0,2,4,8; goto wild; heal');
    await game.wait(600);
    await game.send('scene berserker; monsters hold');
    await game.wait(600);
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    const fresh = await game.state();
    await press(0, 'KeyQ');
    let s = await game.until(t => t.mechanicClient >= 5, 3000);
    const seen = s || (await game.state());
    check(!!s && s.mechanic === 'rage', `${name}: 피의 베기가 생명력을 쓰고 분노가 찬다 (생명 ${fresh.healthShare.toFixed(2)} → ${seen.healthShare.toFixed(2)}, 분노 ${seen.mechanicClient})`);
    check(!!s && s.mechanicShown, `${name}: 마나 아래 붉은 분노 막대`);
    await game.shot(`berserker-slash-${name}`, '피의 베기: 앞을 크게 베고 마나 아래 붉은 분노');
    await press(2, 'KeyR');
    s = await game.until(t => t.whirling && t.buffsOn >= 1, 1500);
    check(!!s, `${name}: 회오리가 돈다(칸에 "켬")`);
    await game.wait(300);
    await game.shot(`berserker-whirl-${name}`, '회오리: 둘레를 돌며 베는 모습, 칸에 "켬"');
    await game.wait(2000);
    // Half the health gone, so the chain's blow sets 광폭화 off (its look, WorldView.ShowPassiveCue).
    const whole = await game.state();
    await game.send(`heal ${Math.round(whole.maxHealth * 0.5)}`);
    // A phone aims where it faces: hold the aim east, at the far slime, as the PC's mouse does.
    if (game.touch) await game.send('face 1 0');
    await game.wait(200);
    const before = await game.state();
    await press(3, 'KeyF');
    s = await game.until(t => t.mechanicClient > before.mechanicClient, 1500);
    check(!!s, `${name}: 사슬 끌기를 쓴다 (분노 ${before.mechanicClient} → ${s ? s.mechanicClient : '그대로'})`);
    s = await game.until(t => t.passiveCues > before.passiveCues, 1500);
    check(!!s, `${name}: 생명이 반일 때 광폭화가 보인다 (${before.passiveCues} → ${s ? s.passiveCues : '그대로'})`);
    if (game.touch) await game.send('face off');
    await game.wait(300);
    await game.shot(`berserker-chain-${name}`, '사슬 끌기: 먼 슬라임이 앞으로 끌려오고, 광폭화의 붉은 기운');
    await press(1, 'KeyE');
    await game.wait(500);
    await game.shot(`berserker-leap-${name}`, '도약 강타: 겨눈 곳에 내려찍기');

    const reply = await game.send('learn blood_frenzy');
    check(/ok learn blood_frenzy 1/.test(reply || ''), `${name}: 피의 광란을 배운다 (${reply})`);
    s = await game.until(t => t.ultimate === 'blood_frenzy', 3000);
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed === 1, 3000);
    check(!!s, `${name}: 피의 광란을 쓴다 (${s ? s.ultimatesUsed : '안 옴'})`);
    await game.wait(600);
    await game.shot(`berserker-frenzy-${name}`, '피의 광란: 붉은 기운');
    await game.context.close();
  }
}

// The knight (W1, Docs/ClassW1/knight.md, 2026-12-02; class id warrior, zone "knightclass" since "knight" is the black
// knight's): 방패 밀치기 pushes and fills resolve (gold dots under the mana), 막기 자세 raises the guard, 도발 draws the
// slimes, then they strike and the blocks fill resolve; a shield in the spare slot (180°·80%); 회전베기; 방패 던지기's
// shield in the air; then the ultimate 성벽 spends all the resolve on shields. PC by keys and the mouse, a small phone by its buttons.
async function knightclass(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 기사 ${name} (W1)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'warrior');
    }
    await game.wait(1000);
    // Slots: 방패 밀치기, 막기 자세, 도발, 회전베기.
    await game.send('classes warrior; xp 400000; teach 5; classes warrior 0,1,2,5; goto wild; heal; mana 1000');
    await game.wait(600);
    // Facing the slimes (east): a phone has no mouse to aim 방패 밀치기 with.
    await game.send('scene knight; monsters hold; face 1 0');
    await game.wait(600);
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    await press(0, 'KeyQ');
    let s = await game.until(t => t.mechanicClient >= 1, 3000);
    const seen = s || (await game.state());
    check(!!s && s.mechanic === 'resolve', `${name}: 방패 밀치기가 맞히고 결의가 찬다 (결의 ${seen.mechanicClient})`);
    check(!!s && s.mechanicShown, `${name}: 마나 아래 금빛 결의 점`);
    await game.shot(`knightclass-bash-${name}`, '방패 밀치기: 앞의 슬라임이 밀리고 마나 아래 금빛 결의 점');
    await press(2, 'KeyR');
    s = await game.until(t => t.tauntedByMe >= 3, 1500);
    check(!!s, `${name}: 도발이 둘레의 슬라임을 끈다 (${s ? s.tauntedByMe : (await game.state()).tauntedByMe})`);
    await game.shot(`knightclass-taunt-${name}`, '도발: 둘레 4칸의 슬라임이 나를 노린다');
    await game.send('spare copper_shield');
    s = await game.until(t => t.shieldHeld, 1500);
    check(!!s, `${name}: 보조 칸의 구리 방패를 든다`);
    const before = await game.state();
    await game.send('monsters go');
    await press(1, 'KeyE');
    s = await game.until(t => t.blocking, 1000);
    check(!!s, `${name}: 막기 자세를 세운다`);
    await game.shot(`knightclass-block-${name}`, '막기 자세: 방패를 앞세우고(방패 180°) 슬라임의 공격을 막는다');
    s = await game.until(t => t.mechanicClient > before.mechanicClient, 2500);
    check(!!s, `${name}: 맞고 막으며 결의가 오른다 (${before.mechanicClient} → ${s ? s.mechanicClient : '그대로'})`);
    await game.send('monsters hold; heal');
    await press(3, 'KeyF');
    await game.wait(250);
    await game.shot(`knightclass-spin-${name}`, '회전베기: 둘레를 벤다');
    // 방패 던지기 flies (2026-12-02): the host's shield is a projectile drawn turning, not a blow struck at once.
    await game.send('classes warrior 8,1,2,5; mana 1000; face 1 0');
    await game.wait(400);
    const shots = (await game.state()).kindShots;
    await press(0, 'KeyQ');
    s = await game.until(t => t.kindShots > shots && t.lastShotLook === 'Shield', 1500);
    check(!!s, `${name}: 방패 던지기의 방패가 날아간다 (${s ? s.lastShotLook : (await game.state()).lastShotLook})`);
    await game.wait(120);
    await game.shot(`knightclass-throw-${name}`, '방패 던지기: 방패가 돌며 날아가 슬라임 사이를 튕긴다');

    await game.send('mechanic 10');
    s = await game.until(t => t.mechanicClient === 10, 2000);
    await game.wait(200);
    await game.shot(`knightclass-full-${name}`, '결의 10: 금빛 점이 다 차고 둘레가 빛난다');
    const reply = await game.send('learn bulwark');
    check(/ok learn bulwark 1/.test(reply || ''), `${name}: 성벽을 배운다 (${reply})`);
    s = await game.until(t => t.ultimate === 'bulwark', 3000);
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed === 1, 3000);
    check(!!s, `${name}: 성벽을 쓴다 (${s ? s.ultimatesUsed : '안 옴'})`);
    s = await game.until(t => t.mechanicClient === 0, 2000);
    check(!!s, `${name}: 성벽이 결의를 모두 쓴다`);
    await game.wait(400);
    await game.shot(`knightclass-bulwark-${name}`, '성벽: 나와 둘레 동료에게 큰 보호막');
    await game.context.close();
  }
}

// The rogue (W2, Docs/ClassW2/rogue.md, 2026-12-02): 은신 hides (the body see-through violet on the screen, a violet
// bar under the mana) and the slimes let go do not notice; 급소 찌르기 from hiding strikes and the hiding ends; seen
// again, the slimes come; 연막탄 blinds them; then 은신 → 그림자 걸음 behind one → 암습, and the ultimate 그림자 처형.
// PC by keys and the mouse, a small phone by its buttons.
async function rogue(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 도적 ${name} (W2)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'rogue');
    }
    await game.wait(1000);
    // Slots: 급소 찌르기, 은신, 연막탄, 출혈.
    await game.send('classes rogue; xp 400000; teach 5; classes rogue 0,1,4,6; goto wild; heal; mana 1000');
    await game.wait(600);
    await game.send('scene rogue; monsters hold; face 1 0');
    await game.wait(600);
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    await press(1, 'KeyE');
    let s = await game.until(t => t.concealed && t.hiddenClient, 1500);
    const seen = s || (await game.state());
    check(!!s && s.mechanic === 'stealth', `${name}: 은신이 숨는다 (호스트 ${seen.concealed}, 화면 ${seen.hiddenClient}, 은신 ${seen.mechanicClient})`);
    check(!!s && s.mechanicShown, `${name}: 마나 아래 보라 은신 막대`);
    await game.send('monsters go');
    await game.wait(1000);
    s = await game.state();
    check(s.concealed && s.chasingMe === 0, `${name}: 숨은 동안 슬라임이 알아채지 못한다 (쫓는 수 ${s.chasingMe})`);
    await game.shot(`rogue-hidden-${name}`, '은신: 반투명 보라로 숨은 몸, 마나 아래 보라 막대, 슬라임은 제자리');
    await game.send('monsters hold');
    await press(0, 'KeyQ');
    s = await game.until(t => !t.concealed, 1000);
    check(!!s, `${name}: 숨은 채 급소 찌르기로 치면 은신이 풀린다`);
    await game.wait(100);
    await game.shot(`rogue-stab-${name}`, '급소 찌르기: 은신 첫 타(치명), 몸이 다시 또렷하다');
    await game.send('monsters go');
    s = await game.until(t => t.chasingMe >= 2, 3000);
    check(!!s, `${name}: 드러나면 슬라임이 알아챈다 (${s ? s.chasingMe : (await game.state()).chasingMe})`);
    // Only those in the smoke (3.5 tiles, the rogue's body and theirs) are blinded; one coming from further off is not.
    // monstersNear: "me<id> <id>:<state>:t<target>:<dist>:<health>[:small][:blind] ...".
    const parseNear = t => Object.fromEntries(String(t.monstersNear || '').split(' ').filter(x => /^\d+:/.test(x))
      .map(x => { const f = x.split(':'); return [f[0], { state: f[1], dist: +f[3], blind: f.includes('blind') }]; }));
    const smokeBefore = parseNear(await game.state());
    await press(2, 'KeyR');
    let missed = [];
    s = await game.until(t => {
      const after = parseNear(t);
      // Each one well inside before (3.85 tiles) is blind and idle now (or fell); no blind one goes for anyone.
      missed = Object.entries(smokeBefore).filter(([id, m]) => m.dist <= 3.85 && after[id] && !(after[id].blind && after[id].state === 'Idle'))
        .map(([id]) => `${id}:${after[id].state}`)
        .concat(Object.entries(after).filter(([, m]) => m.blind && m.state !== 'Idle').map(([id, m]) => `${id}:${m.state}:blind`));
      return Object.keys(smokeBefore).some(id => smokeBefore[id].dist <= 3.85) && missed.length === 0;
    }, 1000);
    { const after = await game.state(); note(`${name}: 연막탄 앞 [${Object.keys(smokeBefore).join(' ')}] 뒤 [${after.monstersNear}]`); }
    check(!!s, `${name}: 연막탄이 둘레 슬라임의 눈을 가린다 (놓친 것 ${missed.length ? missed.join(' ') : '없음'})`);
    { const t = await game.until(u => u.smokeShown >= 1, 1000) || await game.state();
      check(t.smokeShown >= 1, `${name}: 연막이 지속 시간 내내 구름으로 남는다 (${t.smokeShown})`); }
    await game.wait(150);
    await game.shot(`rogue-smoke-${name}`, '연막탄: 둘레 슬라임이 표적을 잃고, 연기 구름이 끝날 때까지 남는다');
    await game.send('monsters hold; heal');
    await press(3, 'KeyF');
    await game.wait(150);
    await game.shot(`rogue-rend-${name}`, '출혈: 앞을 베어 상처');

    // 은신 → 그림자 걸음 → 암습.
    await game.send('classes rogue 1,3,8,4; mana 1000; face 1 0');
    await game.wait(400);
    await press(0, 'KeyQ');
    await press(1, 'KeyE');
    s = await game.state();
    check(s.concealed, `${name}: 그림자 걸음 뒤에도 숨어 있다`);
    await game.shot(`rogue-step-${name}`, '그림자 걸음: 슬라임의 등 뒤로');
    // Turned back toward the slime it stepped behind (west of the player): the mouse on PC, the stick's facing on a phone.
    if (game.touch) await game.send('face -1 0');
    else await game.page.mouse.move(profile.context.viewport.width * 0.25, profile.context.viewport.height / 2);
    await game.wait(100);
    await press(2, 'KeyR');
    s = await game.until(t => !t.concealed, 1000);
    check(!!s, `${name}: 암습이 나간다(숨은 동안에만, 쓰면 풀린다)`);
    await game.wait(120);
    await game.shot(`rogue-assassinate-${name}`, '암습: 숨은 채 크게 찌른다');

    const reply = await game.send('learn shadow_execution');
    check(/ok learn shadow_execution 1/.test(reply || ''), `${name}: 그림자 처형을 배운다 (${reply})`);
    s = await game.until(t => t.ultimate === 'shadow_execution', 3000);
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed === 1, 3000);
    check(!!s, `${name}: 그림자 처형을 쓴다 (${s ? s.ultimatesUsed : '안 옴'})`);
    await game.wait(300);
    await game.shot(`rogue-execution-${name}`, '그림자 처형: 적에서 적으로 순간이동하며 벤다');
    await game.context.close();
  }
}

// The samurai (W2, Docs/ClassW2/samurai.md, 2026-12-02): waiting fills the sheath (cherry dots under the mana), 납도
// 자세 fills it fast, 발도 spends it all on the line ahead (sure to crit at five), 벚꽃 베기 and 삼단 발도, then the
// ultimates 일섬 and 천본앵. PC by keys and the mouse, a small phone by its buttons.
async function samuraiclass(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 사무라이 ${name} (W2)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'samurai');
    }
    await game.wait(1000);
    // Slots: 발도, 납도 자세, 벚꽃 베기, 삼단 발도.
    await game.send('classes samurai; xp 400000; teach 5; classes samurai 0,1,6,9; goto wild; heal; mana 1000');
    await game.wait(600);
    await game.send('scene samuraiclass; monsters hold; face 1 0');
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    let s = await game.until(t => t.iai >= 2, 4000);
    const seen = s || (await game.state());
    check(!!s && seen.mechanic === 'iai', `${name}: 가만히 있으면 납도가 찬다 (납도 ${seen.iai}, 장치 ${seen.mechanic})`);
    check(!!seen.mechanicShown, `${name}: 마나 아래 벚꽃 점`);
    await game.shot(`samurai-sheath-${name}`, '납도: 마나 아래 분홍 벚꽃 점이 찬다');
    await press(1, 'KeyE');
    s = await game.until(t => t.iai >= 5, 2000);
    check(!!s, `${name}: 납도 자세로 납도가 빨리 다 찬다 (${s ? s.iai : (await game.state()).iai})`);
    await game.shot(`samurai-stance-${name}`, '납도 자세: 다섯 점이 다 차 반짝인다');
    await press(0, 'KeyQ');
    s = await game.until(t => t.iai === 0, 1000);
    check(!!s, `${name}: 발도가 납도를 모두 쓴다`);
    await game.wait(80);
    await game.shot(`samurai-draw-${name}`, '발도: 앞 일직선을 한 번에 벤다(납도 5, 치명)');
    await press(2, 'KeyR');
    await game.wait(120);
    await game.shot(`samurai-blossom-${name}`, '벚꽃 베기: 둘레를 베고 출혈');
    await game.send('mana 1000');
    await press(3, 'KeyF');
    await game.wait(150);
    await game.shot(`samurai-triple-${name}`, '삼단 발도: 앞 일직선을 세 번');

    for (const ultimate of ['issen', 'senbonzakura']) {
      if (ultimate === 'senbonzakura') await game.send('unlearn issen');
      const reply = await game.send(`learn ${ultimate}`);
      check(new RegExp(`ok learn ${ultimate} 1`).test(reply || ''), `${name}: ${ultimate}를 배운다 (${reply})`);
      await game.until(t => t.ultimate === ultimate, 3000);
      const before = (await game.state()).ultimatesUsed || 0;
      await game.send('mana 1000');
      if (game.touch) await game.press('필살기');
      else await game.page.keyboard.press('KeyT');
      s = await game.until(t => (t.ultimatesUsed || 0) > before, 3000);
      check(!!s, `${name}: ${ultimate}를 쓴다`);
      await game.wait(ultimate === 'issen' ? 200 : 900);
      await game.shot(`samurai-${ultimate}-${name}`, ultimate === 'issen' ? '일섬: 앞 열 칸을 한 줄로' : '천본앵: 발밑 꽃잎이 0.25초마다 벤다');
      await game.wait(2500);
    }
    await game.context.close();
  }
}

// The necromancer (W2, Docs/ClassW2/necromancer.md, 2026-12-02): 생명 흡수 fells the weak slimes ahead, which leave
// corpses and souls (pale green dots under the mana); 해골 일으키기 raises a skeleton from a corpse, 저주 marks the
// tough slimes, 시체 폭발 bursts what corpses are left, then the ultimates 망자의 군단 and 영혼 수확. PC by keys and
// the mouse, a small phone by its buttons.
async function necromancer(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 네크로맨서 ${name} (W2)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'necromancer');
    }
    await game.wait(1000);
    // Slots: 생명 흡수, 해골 일으키기, 저주, 시체 폭발.
    await game.send('classes necromancer; xp 400000; teach 5; classes necromancer 7,2,4,5; goto wild; heal; mana 1000');
    await game.wait(600);
    await game.send('scene necromancer; monsters hold; face 1 0');
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    await game.wait(300);
    await press(0, 'KeyQ');
    let s = await game.until(t => t.souls >= 1 && t.corpses >= 1, 2000);
    const seen = s || (await game.state());
    check(!!s && seen.mechanic === 'souls', `${name}: 생명 흡수로 쓰러뜨린 슬라임이 시체와 영혼을 남긴다 (영혼 ${seen.souls}, 시체 ${seen.corpses}, 장치 ${seen.mechanic})`);
    check(!!seen.mechanicShown, `${name}: 마나 아래 영혼 점`);
    { const t = await game.until(u => u.corpsesShown >= 1 && u.soulsShown >= 1, 1500) || await game.state();
      check(t.corpsesShown >= 1, `${name}: 시체가 쓰러진 자리에 그려진다 (${t.corpsesShown})`);
      check(t.soulsShown >= 1, `${name}: 영혼이 강령술사에게 날아온다 (${t.soulsShown})`); }
    await game.shot(`necromancer-souls-${name}`, '생명 흡수: 앞 일직선을 꿰뚫고, 쓰러진 자리에 뼈 무더기, 영혼이 날아와 마나 아래 초록 점이 찬다');
    await press(1, 'KeyE');
    s = await game.until(t => t.myMinions >= 1, 1500);
    check(!!s, `${name}: 해골 일으키기로 해골이 선다 (소환수 ${s ? s.myMinions : (await game.state()).myMinions})`);
    await game.wait(300);
    await game.shot(`necromancer-skeleton-${name}`, '해골 일으키기: 시체 자리에 뼈빛 해골(제 몸)');
    await game.send('mana 1000');
    await press(2, 'KeyR');
    s = await game.until(t => t.cursed >= 1, 1500);
    check(!!s, `${name}: 저주가 겨눈 곳 둘레 적에 걸린다 (저주 ${s ? s.cursed : (await game.state()).cursed})`);
    await game.shot(`necromancer-curse-${name}`, '저주: 겨눈 곳 둘레 3칸');
    await game.send('mana 1000');
    const before = await game.state();
    await press(3, 'KeyF');
    s = await game.until(t => t.corpses < before.corpses || t.souls < before.souls, 1500);
    check(!!s, `${name}: 시체 폭발이 시체(없으면 영혼)를 쓴다 (시체 ${before.corpses}→${s ? s.corpses : '?'}, 영혼 ${before.souls}→${s ? s.souls : '?'})`);
    await game.wait(80);
    await game.shot(`necromancer-blast-${name}`, '시체 폭발: 시체 자리에서 터진다');

    for (const ultimate of ['army_of_dead', 'soul_harvest']) {
      if (ultimate === 'soul_harvest') await game.send('unlearn army_of_dead');
      const reply = await game.send(`learn ${ultimate}`);
      check(new RegExp(`ok learn ${ultimate} 1`).test(reply || ''), `${name}: ${ultimate}를 배운다 (${reply})`);
      await game.until(t => t.ultimate === ultimate, 3000);
      const used = (await game.state()).ultimatesUsed || 0;
      await game.send('mana 1000');
      if (game.touch) await game.press('필살기');
      else await game.page.keyboard.press('KeyT');
      s = await game.until(t => (t.ultimatesUsed || 0) > used, 3000);
      check(!!s, `${name}: ${ultimate}를 쓴다`);
      if (ultimate === 'army_of_dead') {
        s = await game.until(t => t.myMinions >= 4, 1500);
        check(!!s, `${name}: 망자의 군단이 해골을 넷 넘게 일으킨다 (${s ? s.myMinions : (await game.state()).myMinions})`);
      }
      await game.wait(ultimate === 'army_of_dead' ? 300 : 900);
      await game.shot(`necromancer-${ultimate}-${name}`, ultimate === 'army_of_dead' ? '망자의 군단: 해골 무리가 둘레에 선다' : '영혼 수확: 0.5초마다 둘레 6칸을 친다');
      await game.wait(2500);
    }
    await game.context.close();
  }
}

// The druid (W2, Docs/ClassW2/druid.md, 2026-12-02): 늑대 변신 swaps the slots for the wolf's (할퀴기 in the
// second), the same button turns back to a person; 곰 변신 then the bear's slots and 내려찍기; then the ultimates 고대
// 나무 정령 and 용의 각성, each a form a while. Until the beasts have bodies the person is tinted the form's colour
// (자리표시). PC by keys, a small phone by its buttons.
async function druid(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 드루이드 ${name} (W2)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'druid');
    }
    await game.wait(1000);
    // Slots: 늑대 변신, 곰 변신, 휘감는 뿌리, 가시 덩굴.
    await game.send('classes druid; xp 400000; teach 5; classes druid 1,2,6,0; goto wild; heal; mana 1000');
    await game.wait(600);
    await game.send('scene druid; monsters hold; face 1 0');
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.7, profile.context.viewport.height / 2);
    await game.wait(300);
    await press(0, 'KeyQ');
    let s = await game.until(t => t.form === 1 && t.formSeen === 1, 2000);
    const wolf = s || (await game.state());
    check(!!s && /^wolf_form,claw/.test(wolf.slotSkills || ''), `${name}: 늑대 변신이 칸을 늑대 칸으로 바꾼다 (형태 ${wolf.form}/${wolf.formSeen}, 칸 ${wolf.slotSkills})`);
    check(!!wolf.mechanicShown, `${name}: 마나 아래 형태 칸`);
    await press(1, 'KeyE');
    await game.wait(150);
    await game.shot(`druid-wolf-${name}`, '늑대 형태: 은빛 늑대 몸, 할퀴기, 칸이 늑대 칸, 마나 아래 형태 "늑대"');
    await game.wait(1400);
    await press(0, 'KeyQ');
    s = await game.until(t => t.form === 0 && /^wolf_form,bear_form/.test(t.slotSkills || ''), 2000);
    check(!!s, `${name}: 같은 단추로 사람으로 돌아오고 사람 칸이 돌아온다 (${s ? s.slotSkills : (await game.state()).slotSkills})`);
    await game.send('mana 1000');
    await press(1, 'KeyE');
    s = await game.until(t => t.form === 2 && t.formSeen === 2, 2000);
    check(!!s && /^bear_form,maul/.test(s.slotSkills || ''), `${name}: 곰 변신이 칸을 곰 칸으로 바꾼다 (${s ? s.slotSkills : (await game.state()).slotSkills})`);
    await press(1, 'KeyE');
    await game.wait(150);
    await game.shot(`druid-bear-${name}`, '곰 형태: 갈색 곰 몸, 내려찍기가 둘레를 기절시킨다');
    await game.wait(1400);
    await press(0, 'KeyQ');
    await game.until(t => t.form === 0, 2000);

    for (const [ultimate, form, look] of [['ancient_treant', 3, '고대 나무 정령: 나무 정령 몸, 둘레 동료를 채우고 적을 끈다'], ['dragon_awakening', 4, '용의 각성: 붉은 용 몸, 기본 공격이 3칸 불길']]) {
      if (ultimate === 'dragon_awakening') await game.send('unlearn ancient_treant');
      const reply = await game.send(`learn ${ultimate}`);
      check(new RegExp(`ok learn ${ultimate} 1`).test(reply || ''), `${name}: ${ultimate}를 배운다 (${reply})`);
      await game.until(t => t.ultimate === ultimate, 3000);
      await game.send('mana 1000');
      if (game.touch) await game.press('필살기');
      else await game.page.keyboard.press('KeyT');
      s = await game.until(t => t.form === form && t.formSeen === form, 3000);
      check(!!s, `${name}: ${ultimate}로 형태 ${form}이 된다 (${s ? s.form : (await game.state()).form})`);
      if (!game.touch) await game.page.mouse.click(profile.context.viewport.width * 0.7, profile.context.viewport.height / 2);
      await game.wait(400);
      await game.shot(`druid-${ultimate}-${name}`, look);
      await game.send('ultimate ready');
      await game.wait(300);
    }
    await game.context.close();
  }
}

// The monk (W2b, Docs/ClassW2/monk.md, 2026-12-02): the gauntlet's 질풍 연타 (V, five blows), 연환권 filling ki,
// the ki dots under the mana, 받아넘기기 then 붕권 spending ki, and the ultimates 백열권 and 무영보. Icons, effects and
// sounds are borrowed stand-ins until Fable's. PC by keys, a small phone by its buttons.
async function monk(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 무도가 ${name} (W2b)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'monk');
    }
    await game.wait(1000);
    // Slots: 연환권, 받아넘기기, 붕권, 기 폭발.
    await game.send('classes monk; xp 400000; teach 5; classes monk 0,4,7,10; goto wild; equip copper_gauntlet; heal; mana 1000');
    await game.wait(600);
    await game.send('scene monk; monsters hold; face 1 0');
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.7, profile.context.viewport.height / 2);
    await game.wait(300);
    let s = await game.state();
    check(s.art === 'Flurry', `${name}: 건틀릿의 기술은 질풍 연타 (${s.art})`);
    if (game.touch) await game.press('art');
    else await game.page.keyboard.press('KeyV');
    await game.wait(200);
    await game.shot(`monk-flurry-${name}`, '건틀릿 질풍 연타: 앞에 빠른 주먹 다섯 번(단검 동작 자리표시)');
    await game.wait(600);

    const before = (await game.state()).ki;
    await press(0, 'KeyQ');
    s = await game.until(t => t.ki > before, 2000);
    check(!!s, `${name}: 연환권이 맞히면 기가 찬다 (${before} → ${s ? s.ki : (await game.state()).ki})`);
    check(!!(s || (await game.state())).mechanicShown, `${name}: 마나 아래 기 점`);
    await game.send('mechanic 10');
    await game.wait(300);
    await game.shot(`monk-ki-${name}`, '기 10: 마나 아래 주황 점이 차고 5 이상은 밝다');
    await press(1, 'KeyE');
    await game.wait(100);
    await game.shot(`monk-redirect-${name}`, '받아넘기기 자세(분노 효과 자리표시)');
    await game.wait(700);
    s = await game.state();
    const kiBefore = s.ki;
    await press(2, 'KeyR');
    s = await game.until(t => t.ki < kiBefore, 2000);
    check(!!s, `${name}: 붕권이 기를 쓴다 (${kiBefore} → ${s ? s.ki : (await game.state()).ki})`);
    await game.wait(100);
    await game.shot(`monk-collapse-${name}`, '붕권: 앞 좁은 부채꼴 강타(분쇄 효과 자리표시)');

    for (const [ultimate, look] of [['hundred_fists', '백열권: 2초 동안 앞을 빠르게 친다(칼날 폭풍 효과 자리표시)'], ['shadowless_step', '무영보: 둘레를 치고 5초 회피(천둥 효과 자리표시)']]) {
      if (ultimate === 'shadowless_step') await game.send('unlearn hundred_fists');
      const reply = await game.send(`learn ${ultimate}`);
      check(new RegExp(`ok learn ${ultimate} 1`).test(reply || ''), `${name}: ${ultimate}를 배운다 (${reply})`);
      await game.until(t => t.ultimate === ultimate, 3000);
      await game.send('mana 1000');
      if (game.touch) await game.press('필살기');
      else await game.page.keyboard.press('KeyT');
      await game.wait(350);
      await game.shot(`monk-${ultimate}-${name}`, look);
      if (ultimate === 'shadowless_step') {
        await game.send('monsters go');
        const t = await game.until(u => u.dodgeGhostsShown >= 1, 4500) || await game.state();
        check(t.dodgeGhostsShown >= 1, `${name}: 무영보 중 피한 공격에 회피 잔상 (${t.dodgeGhostsShown})`);
        await game.shot(`monk-dodge-${name}`, '회피: 몸 뒤로 금빛 잔상 둘이 옆으로 비껴 흩어진다');
        await game.send('monsters hold; heal');
      }
      await game.send('ultimate ready');
      await game.wait(300);
    }
    await game.context.close();
  }
}

// The chronomancer (W2b, Docs/ClassW2/chronomancer.md, 2026-12-03): sand's amber bar under the mana, 감속장 slowing the
// slimes, 정지 holding them, 노화 striking one and slowing it long, 가속, and the ultimates 시간 정지 and 회귀. Icons,
// effects and sounds are borrowed stand-ins until Fable's. PC by keys, a small phone by its buttons.
async function chronoclass(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 시간술사 ${name} (W2b)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'chronomancer');
    }
    await game.wait(1000);
    // Slots: 감속장, 정지, 노화, 가속.
    await game.send('classes chronomancer; xp 400000; teach 5; classes chronomancer 3,5,8,1; goto wild; equip copper_orb; heal; mana 1000');
    await game.wait(600);
    await game.send('scene chrono; monsters hold; face 1 0; mechanic 100');
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.58, profile.context.viewport.height / 2);
    await game.wait(300);
    let s = await game.state();
    check(s.sand >= 0, `${name}: 시간술사의 모래 (${s.sand})`);
    check(!!s.mechanicShown, `${name}: 마나 아래 모래 막대`);
    await game.shot(`chrono-sand-${name}`, '모래: 마나 아래 호박빛 막대');

    await press(0, 'KeyQ');
    s = await game.until(t => t.timeFields > 0 && t.timeSlowed > 0, 2500);
    check(!!s, `${name}: 감속장이 몬스터를 느리게 한다 (${JSON.stringify(s ? { f: s.timeFields, n: s.timeSlowed } : null)})`);
    s = await game.until(t => t.standingShown >= 1, 2000) || await game.state();
    check(s.standingShown >= 1, `${name}: 감속장이 바닥 그림으로 남는다 (${s.standingShown})`);
    s = await game.until(t => t.timeSlowShown >= 1, 1500) || await game.state();
    check(s.timeSlowShown >= 1, `${name}: 느려진 몬스터 머리 위에 시계 (${s.timeSlowShown})`);
    await game.shot(`chrono-slow_field-${name}`, '감속장: 겨눈 곳 3칸에 느린 시계 바닥 그림, 느려진 슬라임 머리 위 작은 시계');
    await game.send('mechanic 100');
    await press(1, 'KeyE');
    await game.wait(100);
    await game.shot(`chrono-stasis-${name}`, '정지: 둘레 4칸 몬스터가 멈춘다(서리 고리 자리표시)');
    await game.send('mechanic 100');
    await press(2, 'KeyR');
    await game.wait(150);
    await game.shot(`chrono-aging-${name}`, '노화: 가장 가까운 하나를 치고 오래 느리게(영혼 폭발 자리표시)');
    await game.send('mechanic 100');
    const before = (await game.state()).sand;
    await press(3, 'KeyF');
    s = await game.state();
    check(s.sand < before, `${name}: 가속이 모래를 쓴다 (${before} → ${s.sand})`);
    await game.shot(`chrono-haste-${name}`, '가속: 겨눈 쪽 동료(없으면 나)의 대기 3초(축복 자리표시)');

    for (const [ultimate, look] of [['time_stop', '시간 정지: 둘레 12칸 몬스터가 5초 멈춘다(멈춘 시계 바닥 그림)'], ['regression', '회귀: 팀을 10초 전의 좋은 쪽으로(성스러운 샘 자리표시)']]) {
      if (ultimate === 'regression') await game.send('unlearn time_stop');
      const reply = await game.send(`learn ${ultimate}`);
      check(new RegExp(`ok learn ${ultimate} 1`).test(reply || ''), `${name}: ${ultimate}를 배운다 (${reply})`);
      await game.until(t => t.ultimate === ultimate, 3000);
      await game.send('mana 1000');
      if (game.touch) await game.press('필살기');
      else await game.page.keyboard.press('KeyT');
      await game.wait(350);
      if (ultimate === 'time_stop') {
        const t = await game.until(u => u.timeVeilShown, 1500) || await game.state();
        check(!!t.timeVeilShown, `${name}: 시간 정지 동안 화면 전체에 옅은 모래빛`);
      }
      await game.shot(`chrono-${ultimate}-${name}`, look);
      await game.send('ultimate ready');
      await game.wait(300);
    }
    // The second set (2026-12-03, the marks): 시간 도약, 잔상, 예지, 되감기.
    await game.send('classes chronomancer 6,4,7,2; heal; mana 1000; mechanic 100');
    await game.wait(500);
    s = await game.state();
    const trails = s.trailsShown;
    await press(0, 'KeyQ');
    s = await game.until(t => t.trailsShown > trails, 2000) || await game.state();
    check(s.trailsShown > trails, `${name}: 시간 도약이 지나온 길에 모래 자국 (${trails} → ${s.trailsShown})`);
    await game.shot(`chrono-time_leap-${name}`, '시간 도약: 출발점의 시계와 지나온 길의 모래 알갱이');
    await game.send('mechanic 100; mana 1000');
    await press(1, 'KeyE');
    s = await game.until(t => t.afterimagesShown >= 1, 2000) || await game.state();
    check(s.afterimagesShown >= 1, `${name}: 잔상이 몸 뒤에 남는다 (${s.afterimagesShown})`);
    await game.wait(300);
    await game.shot(`chrono-afterimage-${name}`, '잔상: 몸 모양의 모래빛 그림자가 뒤에 남는다');
    await game.send('mechanic 100; mana 1000');
    await press(2, 'KeyR');
    s = await game.until(t => t.foresightShown >= 1, 2000) || await game.state();
    check(s.foresightShown >= 1, `${name}: 예지가 머리 위 눈 표시로 보인다 (${s.foresightShown})`);
    await game.shot(`chrono-premonition-${name}`, '예지: 머리 위에 눈 표시');
    await game.context.close();
  }
}

// The bard (W2b, Docs/ClassW2/bard.md, 2026-12-03): the lute's 공명 (V), the beat's lilac dots under the mana, 전쟁의
// 노래 switched on (a song on, the beat counting up), 불협화음, 자장가 putting the slimes to sleep, 메아리 leaping, and
// the ultimates 대합창 and 진혼곡. Icons, effects and sounds are borrowed stand-ins until Fable's. PC by keys, a
// small phone by its buttons.
async function bardclass(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 음유시인 ${name} (W2b)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'bard');
    }
    await game.wait(1000);
    // Slots: 전쟁의 노래, 불협화음, 자장가, 메아리.
    await game.send('classes bard; xp 400000; teach 5; classes bard 1,3,4,7; goto wild; equip copper_lute; heal; mana 1000');
    await game.wait(600);
    await game.send('scene bard; monsters hold; face 1 0');
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.7, profile.context.viewport.height / 2);
    await game.wait(300);
    let s = await game.state();
    check(s.art === 'Resound', `${name}: 류트의 기술은 공명 (${s.art})`);
    if (game.touch) await game.press('art');
    else await game.page.keyboard.press('KeyV');
    await game.wait(200);
    await game.shot(`bard-resound-${name}`, '류트 공명: 둘레를 치고 노래를 잠깐 세게(신성 폭발 자리표시)');
    await game.wait(600);

    await press(0, 'KeyQ');
    s = await game.until(t => /war_song/.test(t.songs || ''), 2000);
    check(!!s, `${name}: 전쟁의 노래가 켜진다 (${(s || await game.state()).songs})`);
    check(!!(s || (await game.state())).mechanicShown, `${name}: 마나 아래 박자 점`);
    { const t = await game.until(u => u.notesShown >= 1, 1500) || await game.state();
      check(t.notesShown >= 1, `${name}: 노래가 켜진 동안 머리 위 음표 (${t.notesShown})`); }
    await game.send('mechanic 4');
    await game.wait(300);
    await game.shot(`bard-beat-${name}`, '박자 4: 마나 아래 연보라 점 넷, 노래 하나 켜짐');
    await press(1, 'KeyE');
    await game.wait(100);
    await game.shot(`bard-discord-${name}`, '불협화음: 둘레 4칸(영혼 폭발 자리표시)');
    await game.wait(500);
    await press(2, 'KeyR');
    s = await game.until(t => t.lulled > 0, 2000);
    check(!!s, `${name}: 자장가가 몬스터를 재운다 (${(s || await game.state()).lulled})`);
    { const t = await game.until(u => u.zzShown >= 1, 1500) || await game.state();
      check(t.zzShown >= 1, `${name}: 잠든 몬스터 위 Zz (${t.zzShown})`); }
    await game.shot(`bard-lullaby-${name}`, '자장가: 둘레 5칸이 잠든다(서리 고리 자리표시)');
    await game.wait(400);
    await press(3, 'KeyF');
    await game.wait(150);
    await game.shot(`bard-echo-${name}`, '메아리: 가까운 적에서 셋까지 튄다(정화 자리표시)');
    note(`${name}: 박자에 맞은 기술 번쩍임 ${(await game.state()).beatsShown}번 (박자는 운이라 확인하지 않는다)`);

    for (const [ultimate, look] of [['grand_chorus', '대합창: 팀 모두 10초 강화(수호천사 자리표시)'], ['requiem', '진혼곡: 1초마다 둘레 7칸을 친다(성스러운 샘 자리표시)']]) {
      if (ultimate === 'requiem') await game.send('unlearn grand_chorus');
      const reply = await game.send(`learn ${ultimate}`);
      check(new RegExp(`ok learn ${ultimate} 1`).test(reply || ''), `${name}: ${ultimate}를 배운다 (${reply})`);
      await game.until(t => t.ultimate === ultimate, 3000);
      await game.send('mana 1000');
      if (game.touch) await game.press('필살기');
      else await game.page.keyboard.press('KeyT');
      await game.wait(350);
      if (ultimate === 'requiem') check(!!(await game.until(t => t.requiem, 1500)), `${name}: 진혼곡이 이어진다`);
      await game.shot(`bard-${ultimate}-${name}`, look);
      await game.send('ultimate ready');
      await game.wait(300);
    }
    await game.context.close();
  }
}

// The warden (W2b, Docs/ClassW2/warden.md, 2026-12-02): durability filling under the mana, 방벽 세우기 raising a wall
// three ahead (a sky-blue bar), 보호의 인 a ring round the feet, then the crystal shooter let go: its thorns spark on
// the wall (a spore shooter's sacs are lobbed over it); slimes close ahead and 봉인진 a circle on them, 반사막, and the ultimates 성역 (gold) and
// 천라지망 (violet). The wards are stand-in shapes, the icons, effects and sounds borrowed until Fable's. PC by keys, a
// small phone by its buttons. (The zone is wardenclass: warden is the cave warden's.)
async function wardenclass(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 결계술사 ${name} (W2b)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'warden');
    }
    await game.wait(1000);
    // Slots: 방벽 세우기, 보호의 인, 봉인진, 반사막.
    await game.send('classes warden; xp 400000; teach 5; classes warden 2,1,5,4; goto wild; equip copper_staff; heal; mana 1000');
    await game.wait(600);
    await game.send('scene warden; monsters hold; face 1 0');
    const press = async (slot, key) => {
      if (game.touch || !key) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    // The wall goes where the mouse points (a key) or 3 tiles ahead (a button): short of the shooter, 5.5 tiles out.
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.6, profile.context.viewport.height / 2);
    let s = await game.until(t => t.ward >= 60, 8000) || await game.state();
    check(s.mechanic === 'ward', `${name}: 결계술사의 자원은 내구 (${s.mechanic})`);
    check(s.ward >= 60, `${name}: 내구가 시간에 따라 찬다 (${s.ward})`);
    check(!!s.mechanicShown, `${name}: 마나 아래 내구 막대`);
    await game.send('mechanic 100');
    await game.wait(200);

    await press(1, 'KeyE');
    s = await game.until(t => t.signsShown >= 1, 2000) || await game.state();
    check(s.signsShown >= 1, `${name}: 보호의 인이 발밑 고리로 보인다 (${s.signsShown})`);
    check(s.wardPipsShown >= 1, `${name}: 주인 발밑에 결계 수 점 (${s.wardPipsShown})`);
    check(s.wardSlotsShown >= 1, `${name}: 아직 세울 수 있는 결계 자리가 어두운 점으로 (${s.wardSlotsShown})`);
    // The wall last: it stands 8 s, so it is fresh when the shooter is let go.
    await press(0, 'KeyQ');
    s = await game.until(t => t.wallsShown >= 1, 2000) || await game.state();
    check(s.wards >= 1 && s.wardsSeen >= 1, `${name}: 방벽이 서고 스냅숏에 실린다 (호스트 ${s.wards}, 클라이언트 ${s.wardsSeen})`);
    check(s.wallsShown >= 1, `${name}: 방벽이 화면에 그려진다 (${s.wallsShown})`);
    check(s.ward < 100, `${name}: 방벽이 내구를 쓴다 (${s.ward})`);
    await game.shot(`warden-wall-${name}`, '방벽(하늘색 막대, 흰 심)과 보호의 인(발밑 고리). 수정 가시 버섯은 벽 너머');

    await game.send('monsters go');
    s = await game.until(t => t.wardStops >= 1, 7000) || await game.state();
    check(s.wardStops >= 1, `${name}: 수정 가시 버섯의 가시가 방벽에 막힌다 (${s.wardStops})`);
    await game.shot(`warden-block-${name}`, '풀린 수정 가시 버섯의 가시가 벽에 부딪혀 흰 불꽃');

    // The slimes for the seal, close ahead where it lands, held.
    await game.send('monsters hold; scene wardenmobs; heal; mechanic 100');
    await game.wait(300);
    await press(2, 'KeyR');
    s = await game.until(t => t.circlesShown >= 1, 2000) || await game.state();
    check(s.circlesShown >= 1, `${name}: 봉인진이 원으로 보인다 (${s.circlesShown})`);
    await game.wait(200);
    await game.shot(`warden-seal-${name}`, '봉인진: 벽 앞 슬라임 위 하늘색 원(빙결 고리 효과 자리표시), 슬라임 기절');

    await game.send('mechanic 100');
    await press(3, null);
    await game.wait(150);
    await game.shot(`warden-veil-${name}`, '반사막: 앞의 막(막기 자세 효과 자리표시)');

    for (const [ultimate, look] of [['sanctuary', '성역: 발밑 금빛 원(수호천사 효과 자리표시), 처음 3초 무적'], ['net_of_heaven', '천라지망: 넓은 보랏빛 원(절대영도 효과 자리표시), 안의 적이 느려진다']]) {
      if (ultimate === 'net_of_heaven') await game.send('unlearn sanctuary');
      const reply = await game.send(`learn ${ultimate}`);
      check(new RegExp(`ok learn ${ultimate} 1`).test(reply || ''), `${name}: ${ultimate}를 배운다 (${reply})`);
      await game.until(t => t.ultimate === ultimate, 3000);
      await game.send('mana 1000; mechanic 100');
      if (game.touch) await game.press('필살기');
      else await game.page.keyboard.press('KeyT');
      s = await game.until(t => t.circlesShown >= 1, 2000) || await game.state();
      await game.wait(250);
      await game.shot(`warden-${ultimate}-${name}`, look);
      await game.send('ultimate ready');
      await game.wait(300);
    }
    await game.context.close();
  }
}

// Boss control and the rules held until after R4 (W1, Docs/ClassW1/README.md R4 뒤 구현, 2026-12-02): 광기의 함성
// scares the slimes ahead (they run, a dark violet flicker), 절대영도 slows the cave warden (a cold blue tint, not
// frozen), and the beast's 울부짖음 draws the slimes to strike it (its health falls). PC by keys, a small phone by its
// buttons.
async function bosscontrol(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 보스 제어 ${name} (W1 R4 뒤)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'berserker');
    }
    await game.wait(1000);
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    // 함성 forked to 광기의 함성 in the first slot.
    await game.send('classes berserker; xp 400000; teach 5; fork berserk_cry 2; classes berserker 1,0,2,4; goto wild; heal; face 1 0');
    await game.wait(600);
    await game.send('scene bosscontrol; monsters hold');
    let s = await game.until(t => t.bossState && !['Dormant', 'Roar', 'Enter'].includes(t.bossState), 8000);
    check(!!s, `${name}: 동굴 수호자가 깨어 싸운다 (${s ? s.bossState : '안 깸'})`);
    await game.send('heal');
    await press(0, 'KeyQ');
    s = await game.until(t => t.feared >= 1, 1500);
    check(!!s, `${name}: 광기의 함성에 슬라임이 겁먹는다 (${s ? s.feared : '안 옴'}마리)`);
    const seen = await game.until(t => t.dauntedClient >= 1, 1000);
    check(!!seen, `${name}: 화면이 겁먹음을 안다 (${seen ? seen.dauntedClient : '안 옴'}, 짙은 보라로 깜박임)`);
    const shaking = await game.until(t => t.trembling >= 1, 1000);
    const marked = await game.until(t => t.dauntMarks >= 1, 1000);
    check(!!marked, `${name}: 겁먹은 슬라임 머리 위에 겁먹음 표시가 뜬다 (${marked ? marked.dauntMarks : '안 옴'})`);
    check(!!shaking, `${name}: 겁먹은 슬라임이 떤다 (${shaking ? shaking.trembling : '안 떪'})`);
    await game.wait(300);
    await game.shot(`bosscontrol-fear-${name}`, '광기의 함성: 슬라임이 보라로 깜박이며 달아나고, 보스는 그대로');

    // The berserker's ranks spent the points: reset first, so the cryomancer's ultimate has one to take.
    await game.send('resetskills; classes cryomancer; xp 400000; teach 5; heal; mana 1000');
    let reply = await game.send('learn absolute_zero');
    check(/ok learn absolute_zero 1/.test(reply || ''), `${name}: 절대영도를 배운다 (${reply})`);
    await game.until(t => t.ultimate === 'absolute_zero', 3000);
    await game.send('mana 1000');
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.bossesSlowed >= 1, 3000);
    check(!!s, `${name}: 절대영도가 보스를 느리게 한다(얼리지 않음) (${s ? s.bossesSlowed : '안 옴'})`);
    s = await game.until(t => t.dauntedClient >= 1, 1000);
    check(!!s, `${name}: 화면이 느려진 보스를 안다 (차가운 파랑)`);
    await game.wait(200);
    await game.shot(`bosscontrol-slow-${name}`, '절대영도 뒤: 보스가 파랗게 물들어 느리게 움직인다');

    // 마수 부르기 forked to 울부짖음: the beast howls as it comes, and the slimes by it go to strike it.
    await game.send('resetskills; classes summoner; xp 400000; teach 5; fork beast_call 2; classes summoner 3,0,1,5; heal; mana 1000');
    // kept: the warden's ground would put field slimes off it.
    await game.send('spawn slime 1.5 0 50000 kept; spawn slime 1.5 1 50000 kept; spawn slime 1.5 -1 50000 kept');
    await game.wait(300);
    await press(0, 'KeyQ');
    s = await game.until(t => t.struckMinions >= 1, 2000);
    check(!!s, `${name}: 마수에게 생명력이 있다 (${s ? s.struckMinions : '안 옴'})`);
    s = await game.until(t => t.minionHealth < 1, 6000);
    check(!!s, `${name}: 끌려간 슬라임이 마수를 친다 (생명 ${s ? s.minionHealth.toFixed(2) : '그대로'})`);
    s = await game.until(t => t.minionHealthClient < 1, 1500);
    check(!!s, `${name}: 화면이 마수의 생명 막대를 안다 (${s ? s.minionHealthClient.toFixed(2) : '안 옴'})`);
    s = await game.until(t => t.summonHurts >= 1, 1500);
    check(!!s, `${name}: 마수가 맞으면 맞는 소리가 난다 (${s ? s.summonHurts : '안 옴'}번)`);
    await game.shot(`bosscontrol-beast-${name}`, '울부짖음: 슬라임들이 마수에게 몰려 치고, 마수 위에 생명 막대');
    await game.context.close();
  }
}

// The electromancer (W1, Docs/ClassW1/electromancer.md, 2026-12-01): 연쇄 번개 jumps along the slimes, shocks them and
// gathers charge (yellow dots under the mana), 전류 사슬 binds (paralyses) the nearest, 과부하 bursts on the shocked,
// 피뢰침 stands and strikes; then the two ultimates, one at a time (뇌신 강림, then after a reset 천둥 폭풍).
// PC by keys and the mouse, a small phone by its buttons.
async function electromancer(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 전격술사 ${name} (W1)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'storm_caller');
    }
    await game.wait(1000);
    // Slots: 연쇄 번개, 전류 사슬, 과부하, 피뢰침.
    await game.send('classes storm_caller; xp 400000; teach 5; classes storm_caller 0,7,4,8; goto wild; heal; mana 1000');
    await game.wait(600);
    await game.send('scene electro; monsters hold; face 1 0');
    await game.wait(600);
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    await press(0, 'KeyQ');
    let s = await game.until(t => t.shocked >= 2 && t.mechanicClient >= 1, 3000);
    const seen = s || (await game.state());
    check(!!s && s.mechanic === 'charge', `${name}: 연쇄 번개가 튀며 감전시키고 전하를 모은다 (감전 ${seen.shocked}마리, 전하 ${seen.mechanicClient})`);
    check(!!seen.mechanicShown, `${name}: 마나 아래 전하 점(노랑)`);
    check(seen.shockedClient >= 1, `${name}: 화면이 감전을 안다 (${seen.shockedClient}마리, 슬라임 위 노란 불꽃)`);
    await game.shot(`electro-chain-${name}`, '연쇄 번개 뒤: 줄지은 슬라임이 감전되어 노란 불꽃이 튀고, 마나 아래 노란 전하 점');
    await game.send('mana 1000');
    await press(1, 'KeyE');
    s = await game.until(t => t.paralyzed >= 1, 1500);
    check(!!s, `${name}: 전류 사슬이 묶어 마비시킨다 (${s ? s.paralyzed : '안 옴'}마리)`);
    const held = await game.until(t => t.paralyzedClient >= 1, 1000);
    check(!!held, `${name}: 화면이 마비를 안다 (${held ? held.paralyzedClient : '안 옴'}마리, 노랗게 번쩍이고 불꽃이 큼)`);
    await game.shot(`electro-bind-${name}`, '전류 사슬: 가까운 슬라임들이 사슬에 묶여 멈추고 노랗게 번쩍임');
    await game.send('mana 1000');
    await press(2, 'KeyR');
    await game.wait(250);
    await game.shot(`electro-overload-${name}`, '과부하: 감전된 슬라임마다 번개가 터짐');
    await game.send('mana 1000');
    await press(3, 'KeyF');
    s = await game.until(t => t.storms >= 1, 2000);
    check(!!s, `${name}: 피뢰침이 선다 (${s ? s.storms : '안 옴'})`);
    await game.wait(1100);
    await game.shot(`electro-rod-${name}`, '피뢰침: 꽂힌 자리에서 둘레 슬라임에 벼락');

    let reply = await game.send('learn thunder_god');
    check(/ok learn thunder_god 1/.test(reply || ''), `${name}: 뇌신 강림을 배운다 (${reply})`);
    reply = await game.send('learn thunder_storm');
    check(/refused/.test(reply || ''), `${name}: 뇌신 강림을 배운 채로는 천둥 폭풍을 못 배운다 (${reply})`);
    s = await game.until(t => t.ultimate === 'thunder_god', 3000);
    await game.send('mana 1000');
    const before = (await game.state()).storms || 0;
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed === 1 && t.storms > before, 3000);
    check(!!s, `${name}: 뇌신 강림이 번개를 두른다 (폭풍 ${s ? s.storms : '안 옴'})`);
    await game.wait(600);
    await game.shot(`electro-god-${name}`, '뇌신 강림: 둘레에 번개, 둘레 슬라임에 튐');

    reply = await game.send('resetskills');
    check(/ok resetskills$/.test(reply || ''), `${name}: 스킬 초기화 (${reply})`);
    reply = await game.send('learn thunder_storm');
    check(/ok learn thunder_storm 1/.test(reply || ''), `${name}: 천둥 폭풍을 배운다 (${reply})`);
    await game.send('scene electro; monsters hold; face 1 0; mana 1000');
    s = await game.until(t => t.ultimate === 'thunder_storm', 3000);
    check(!!s, `${name}: 필살기 칸이 천둥 폭풍으로 바뀐다`);
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed >= 1 && t.storms >= 1, 2500);
    check(!!s, `${name}: 천둥 폭풍이 겨눈 곳에 벼락을 퍼붓는다 (${s ? s.storms : '안 옴'})`);
    await game.wait(700);
    await game.shot(`electro-storm-${name}`, '천둥 폭풍: 겨눈 곳 둘레에 벼락이 쏟아짐');
    await game.context.close();
  }
}

// The summoner (W1, Docs/ClassW1/summoner.md, 2026-12-01): summons move on their own (World.Summoning.cs): 정령,
// 마수 and 환수 called with slimes four to six tiles east go after them away from their owner, the three branches light
// 공명's three dots under the mana; the ultimate 환수왕 in the skill screen shows its panel when pressed, and is cast.
// PC by keys and the mouse, a small phone by its buttons.
async function summoner(browser) {
  for (const name of ['pc', 'phone-small']) {
    const profile = Profiles[name];
    note(`\n## 소환사 ${name} (W1)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'summoner');
    }
    await game.wait(1000);
    // Slots: 정령 부르기, 마수 부르기, 환수 부르기, 정령 폭발.
    await game.send('classes summoner; xp 400000; teach 5; classes summoner 0,3,6,5; goto wild; heal; mana 1000');
    await game.wait(600);
    await game.send('scene summoner; monsters hold');
    await game.wait(400);
    const press = async (slot, key) => {
      if (game.touch) await game.send(`skill ${slot}`);
      else await game.page.keyboard.press(key);
      await game.wait(300);
    };
    if (!game.touch) await game.page.mouse.move(profile.context.viewport.width * 0.75, profile.context.viewport.height / 2);
    await press(0, 'KeyQ');
    await game.send('mana 1000');
    await press(1, 'KeyE');
    await game.send('mana 1000');
    await press(2, 'KeyR');
    let s = await game.until(t => t.branches === 7 && t.mechanicClient === 7, 3000);
    check(!!s && s.mechanic === 'summon_branches', `${name}: 세 갈래를 부르면 공명이 셋 (${s ? `${s.minions}마리, 갈래 ${s.branches}` : '안 옴'})`);
    check(!!s && s.mechanicShown, `${name}: 마나 아래 공명 세 점`);
    s = await game.until(t => t.minionsAtEnemy >= 2 && t.minionFar >= 2.5, 6000);
    const seen = s || (await game.state());
    check(!!s, `${name}: 소환수가 주인에게서 떨어져 슬라임을 찾아간다 (적 곁 ${seen.minionsAtEnemy}마리, 가장 먼 ${(+seen.minionFar).toFixed(1)}칸)`);
    await game.shot(`summoner-hunt-${name}`, '소환수(정령 청록·마수 갈색·환수 보라)가 주인을 떠나 동쪽 슬라임에 붙어 싸운다, 마나 아래 세 점이 빛난다');

    // The ultimate in the skill screen: pressing it shows its panel (사람 결정: 필살기를 눌러도 정보가 나온다).
    let reply = await game.send('learn phantom_king');
    check(/ok learn phantom_king 1/.test(reply || ''), `${name}: 환수왕을 배운다 (${reply})`);
    await bagTab(game, '스킬');
    await game.wait(300);
    check(await game.press('환수왕'), `${name}: 스킬 창에서 [환수왕]을 누른다`);
    s = await game.until(t => t.growth.skill === 'phantom_king', 2000);
    check(!!s, `${name}: 누른 필살기가 판에 나온다 (${(await game.state()).growth.skill})`);
    await game.shot(`summoner-ultimate-info-${name}`, '스킬 창: 환수왕의 판(재사용 초, 필살기 칸 안내)');
    await closeBag(game);
    await game.send('bag off; mana 1000');
    await game.wait(300);
    s = await game.until(t => t.ultimate === 'phantom_king', 3000);
    if (game.touch) await game.press('필살기');
    else await game.page.keyboard.press('KeyT');
    s = await game.until(t => t.ultimatesUsed === 1, 3000);
    check(!!s, `${name}: 환수왕을 부른다`);
    await game.wait(500);
    await game.shot(`summoner-king-${name}`, '환수왕: 왕관 쓴 큰 보라 환수가 나와 슬라임을 친다');
    reply = await game.send('learn spirit_legion');
    check(/refused/.test(reply || ''), `${name}: 환수왕을 배운 채로는 정령 군세를 못 배운다 (${reply})`);
    await game.context.close();
  }
}

// Rank-5 forks (W1, Docs/ClassW1/README.md 갈림길, 2026-12-01): a pyromancer with every skill at rank 5 opens the skill
// screen, picks 화염구 and its ㄴ 큰 불덩이 by a real click or tap; the pick reaches the host and comes back, the other
// way shuts, and a reset (되돌리기) opens it again. PC, a phone upright and a phone on its side.
async function forks(browser) {
  for (const name of ['pc', 'phone', 'phone-wide']) {
    const profile = Profiles[name];
    note(`\n## 갈림길 ${name} (W1)\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'fire_mage');
    }
    await game.wait(1000);
    await game.send('classes fire_mage; xp 400000; teach 5; goto wild; heal');
    await game.wait(600);
    await game.send('screen 스킬');
    await game.wait(800);
    await game.press('화염구');
    await game.wait(800);
    // A phone on its side has a short detail pane: the fork buttons are past its bottom, where a player scrolls.
    for (let i = 0; i < 6 && !(await game.find('갈림 ㄴ')).some(b => b.shown); i++) {
      const box = await game.canvas();
      await game.page.mouse.move(box.left + box.width * 0.82, box.top + box.height * 0.7);
      await game.page.mouse.wheel(0, 200);
      await game.wait(300);
    }
    await game.shot(`forks-open-${name}`, '[스킬] 화염구 5단계: 갈림길 ㄱ 불씨 셋 / ㄴ 큰 불덩이, 고를 수 있다');
    await game.press('갈림 ㄴ');
    let s = await game.until(t => /fireball:2/.test(t.forks || '') && /fireball:2/.test(t.clientForks || ''), 3000);
    check(!!s, `${name}: 갈림 ㄴ을 누르면 호스트와 화면이 큰 불덩이를 안다 (${s ? s.forks : '안 옴'})`);
    await game.wait(500);
    await game.shot(`forks-picked-${name}`, '큰 불덩이 (고름), 두 단추가 잠기고 설명이 초록');
    // A picked fork locks both buttons; the other may not be drawn as a button at all. Try it only when it is.
    if ((await game.find('갈림 ㄱ')).length) await game.press('갈림 ㄱ');
    await game.wait(600);
    s = await game.state();
    check(/fireball:2/.test(s.forks || '') && !/fireball:1/.test(s.forks || ''), `${name}: 고른 뒤에는 다른 갈래로 바꿀 수 없다 (${s.forks})`);
    await game.send('give coin 100000');
    await game.wait(400);
    // On a phone the picked skill is a sheet over the list: back to the list, where [되돌리기] is.
    if ((await game.find('목록으로')).length) await game.press('목록으로');
    await game.wait(400);
    check(await game.press(/^되돌리기/), `${name}: [되돌리기]를 누른다`);
    s = await game.until(t => !/fireball/.test(t.forks || '') && !/fireball/.test(t.clientForks || ''), 3000);
    check(!!s, `${name}: 되돌리기가 갈림도 지운다 (${s ? `'${s.forks}'` : '안 옴'})`);
    await game.context.close();
  }
}

// Boss gates (Docs/LevelCurve.md XP2): at the warden's cap the experience bar shows the seal and the guide's box what
// lets it in; passing the gate lets it in at once. PC and a small phone.
async function gates(browser) {
  note('\n## 레벨 상한과 봉인 경험치 (XP2)\n');
  for (const profileName of ['pc', 'phone-small']) {
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('scene sealed');
    await game.wait(1500);
    let inv = await game.inventory();
    check(inv.levelCap === 6 && inv.nextGate === 'cave_warden', `${profileName}: 첫 관문은 동굴 수호자, 상한 Lv 6 (${inv.nextGate}, ${inv.levelCap})`);
    check(inv.sealed > 0 && inv.clientSealed === inv.sealed, `${profileName}: 상한에서 얻은 경험치가 봉인되고 화면도 안다 (${inv.sealed}, ${inv.clientSealed})`);
    check(inv.sealShown, `${profileName}: 화면이 상한에 닿은 것을 안다`);
    const t = await game.texts();
    const hud = (t.hud || []).join(' | ');
    check(/Lv 6 \(봉인 \d+%\)/.test(hud), `${profileName}: 경험치 막대 글이 봉인 % (${(hud.match(/Lv[^|]*/) || [''])[0]})`);
    check(/봉인됨: 동굴 수호자를 쓰러뜨리면 풀림/.test(hud), `${profileName}: 안내 칸에 풀리는 조건 (${(hud.match(/봉인됨[^|]*/) || [''])[0]})`);
    await game.shot(`gates-sealed-${profileName}`, '동굴 수호자 전 상한 Lv 6: 경험치 막대가 봉인 %, 안내 칸에 풀리는 조건');
    await game.send('scene unseal');
    await game.wait(1500);
    inv = await game.inventory();
    // The seal was three fifths of a level: let in, it fills Lv 6's bar that far (a full seal would make Lv 7).
    check(inv.level === 6 && inv.sealed === 0 && inv.clientSealed === 0, `${profileName}: 관문을 넘으면 봉인이 풀려 경험치로 들어온다 (Lv ${inv.level}, 봉인 ${inv.sealed})`);
    check(inv.levelCap === 15 && !inv.sealShown, `${profileName}: 다음 상한은 수정 여왕 Lv 15 (${inv.levelCap})`);
    await game.shot(`gates-unsealed-${profileName}`, '봉인이 풀린 뒤 Lv 6 막대 60%쯤');
  }
}

// ---------------------------------------------------------------- 가방 칸과 끌어 놓기 (2026-12-03)
// The bag's slots drawn ahead of time (Inventory.Layout) and things dragged between them, onto the worn slots, the quick
// slots and the discard strip: with the mouse on PC, and with a finger resting first on a phone (Docs/UiRework.md 가방 칸과
// 끌어 놓기).
async function bagdrag(browser) {
  for (const profileName of ['pc', 'phone']) {
    note(`\n## 가방 칸과 끌어 놓기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await clearRoom(game, 2, 2);
    await game.send('drop item copper_ring common; drop item copper_sword common; drop potion healing_potion');
    await game.wait(1500);
    let inv = await game.inventory();
    const slots = () => game.inventory().then(i => i.bagSlots.split(','));
    check((await slots()).length >= 40, `${profileName}: 가방이 칸 40개를 미리 둔다 (${(await slots()).length})`);
    await bagTab(game, '장비');
    await game.send('bag filter 전체');
    await game.wait(400);
    const cell = async (label, row) => (await game.find(label, row)).find(b => b.shown);
    await game.shot(`bagdrag-grid-${profileName}`, '가방: 빈 칸까지 그린 격자');

    // A ring into an empty slot further down: it moves there, the slot it left is empty.
    let ring = await cell(/^구리 반지/, '소지품');
    let from = (await slots()).indexOf('copper_ring');
    let empty = (await slots()).findIndex((id, i) => id === '' && i > from + 1);
    const emptyCell = await cell(`빈 칸 ${empty + 1}`);
    check(!!ring && !!emptyCell, `${profileName}: 구리 반지 칸과 빈 칸 ${empty + 1}이 보인다`);
    if (ring && emptyCell) {
      await game.dragTo(ring.cx, ring.cy, async () => emptyCell, {
        during: async () => {
          check((await game.state()).dragging === '구리 반지', `${profileName}: 끄는 동안 구리 반지가 손에 있다`);
          await game.shot(`bagdrag-moving-${profileName}`, '구리 반지를 빈 칸으로 끄는 중(받는 칸이 밝다, 위에 퀵슬롯·버리기 줄)');
        },
      });
      const after = await slots();
      check(after[empty] === 'copper_ring' && after[from] === '', `${profileName}: 끌어 놓으면 반지가 칸 ${empty + 1}로 옮겨진다 (${from + 1} → ${after.indexOf('copper_ring') + 1})`);
    }

    // Onto the worn ring slot: worn. Then back from the worn slot into an empty bag slot: taken off there.
    ring = await cell(/^구리 반지/, '소지품');
    const wornRing = await cell('빈 반지');
    if (ring && wornRing) {
      await game.dragTo(ring.cx, ring.cy, async () => wornRing);
      check((await game.inventory()).worn.Ring === 'copper_ring', `${profileName}: 반지 칸에 끌어 놓으면 낀다`);
    } else check(false, `${profileName}: 구리 반지와 빈 반지 칸이 보인다`);
    const worn = await cell(/^구리 반지/, '착용');
    empty = (await slots()).findIndex((id, i) => id === '' && i > 2);
    const back = await cell(`빈 칸 ${empty + 1}`);
    if (worn && back) {
      await game.dragTo(worn.cx, worn.cy, async () => back);
      inv = await game.inventory();
      check(!inv.worn.Ring && inv.bagSlots.split(',')[empty] === 'copper_ring', `${profileName}: 낀 반지를 가방 칸 ${empty + 1}에 끌어 놓으면 벗어 그 칸에 들어간다`);
    } else check(false, `${profileName}: 낀 반지와 빈 칸이 보인다`);

    // A potion onto the helmet slot is refused, with the reason.
    const potion = await cell(/^치유 물약|물약/, '소지품');
    const helmet = await cell('빈 투구');
    if (potion && helmet) {
      const before = await slots();
      await game.dragTo(potion.cx, potion.cy, async () => helmet);
      check((await game.allText()).includes('장비만 낄 수 있다'), `${profileName}: 물약을 투구 칸에 놓으면 "장비만 낄 수 있다"`);
      check((await slots()).join() === before.join(), `${profileName}: 거절되면 제자리`);
      await game.shot(`bagdrag-refused-${profileName}`, '물약을 투구 칸에 놓아 거절된 말');
    }

    // The potion into quick slot 3 (the strip that shows while dragging).
    const potion2 = await cell(/물약/, '소지품');
    if (potion2) {
      await game.dragTo(potion2.cx, potion2.cy, async () => cell('퀵슬롯 칸 3', '끌기'));
      const quick = (await game.state()).quick.split(',');
      check(/물약/.test(quick[2] || ''), `${profileName}: 끌기 줄의 퀵슬롯 칸 3에 놓으면 물약이 퀵슬롯 3에 (${quick.join('|')})`);
    }

    // The sword onto the red strip: thrown away.
    const swords = (await game.inventory()).items.filter(i => i.base === 'copper_sword').length;
    const sword = await cell(/^구리 검/, '소지품');
    if (sword) {
      await game.dragTo(sword.cx, sword.cy, async () => cell('버리기 칸', '끌기'));
      check((await game.inventory()).items.filter(i => i.base === 'copper_sword').length === swords - 1, `${profileName}: 버리기 줄에 놓으면 구리 검을 버린다`);
    }

    // A tap still picks (no drag under 6 points), and on a phone a quick swipe up the grid scrolls, not drags.
    check(await pick(game, /^구리 반지/), `${profileName}: 칸을 탭하면 여전히 고른다`);
    check((await game.state()).card !== '', `${profileName}: 고른 칸의 카드가 뜬다`);
    if (game.touch) {
      const before = await slots();
      const any = await cell(/^구리 반지/, '소지품');
      // Moved by hand, a frame of the game after each step as on a phone (without them the slow headless page sees the
      // swipe as one jump, which Ui reads as a tap where the finger lifted, the worn ring square here), and the hand
      // looked at halfway up.
      let halfway = '';
      if (any) {
        const cdp = await game.context.newCDPSession(game.page);
        const touch = (type, y) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x: any.cx, y }] });
        await touch('touchStart', any.cy);
        // A quick flick: 30 pixels a frame, the first at once (the headless frames are slow, so a finger moved less
        // per frame would rest longer than the hold between them and rightly drag).
        for (let i = 1; i <= 4; i++) {
          await touch('touchMove', any.cy - 30 * i);
          await game.frames(1);
          if (i === 2) halfway = (await game.state()).dragging;
        }
        await game.page.waitForTimeout(100);
        await touch('touchEnd');
        await game.page.waitForTimeout(400);
      }
      const after = await slots();
      const late = await game.state();
      const dragging = late.dragging;
      const mid = `왜 "${late.dragWhy}"; ${any ? `${Math.round(any.cx)},${Math.round(any.cy)}` : '칸 없음'}; 중간에 끄는 것 "${halfway}"; 끝에 "${dragging}"; 바뀐 칸 ${after.map((id, i) => id !== before[i] ? `${i}:${before[i]}→${id}` : '').filter(Boolean).join(' ')}`;
      check(after.join() === before.join() && dragging === '', `${profileName}: 손가락을 바로 위로 밀면 끌지 않고 목록이 움직인다 (${mid})`);
      await game.shot(`bagdrag-swipe-${profileName}`, '위로 민 뒤');
    }
    await game.shot(`bagdrag-end-${profileName}`, '끌어 놓기 시험 뒤의 가방');
    await game.context.close();
  }
}

// The eight skill slots (2026-12-03, Docs/Design.md 스킬 칸 여덟): two rows of four, one shown at a time. PC: holding
// left Shift shows row B with ↑ keys, the wheel flips the row; phone: the [A→B] button ("스킬 줄") above the skills flips
// it. The [스킬] window: eight slots in rows A and B, [자동 켜기] for a summon, the three sets (saved any time, loaded
// out of a fight only). A summon on auto calls itself once slimes come near.
async function skillrows(browser) {
  for (const name of ['pc', 'phone-small', 'phone-wide-small']) {
    const profile = Profiles[name];
    note(`\n## 스킬 칸 여덟 ${name}\n`);
    const game = await open(browser, run, profile, url);
    if (game.touch) {
      await game.startThroughMenu();
      await game.until(s => s.playing, 25000);
      await game.wait(800);
    } else {
      await game.startSolo('playtest', false, 'summoner');
    }
    await game.wait(1000);
    await game.send('classes summoner; xp 400000; teach 5; goto wild; heal; mana 1000');
    await game.wait(800);
    let inv = await game.inventory();
    check((inv.skills || '').split(',').length === 8, `${name}: 다 배운 소환사의 칸이 여덟 (${inv.skills})`);
    check(/^Q,E,R,F,↑Q,↑E,↑R,↑F$/.test(inv.skillKeys || ''), `${name}: 칸 글쇠 Q E R F / ↑Q ↑E ↑R ↑F (${inv.skillKeys})`);
    check(!inv.skillRowB, `${name}: 처음은 A줄`);
    await game.shot(`skillrows-a-${name}`, '스킬바: A줄 넷(정령 부르기부터), 옆이나 위에 [A→B] 단추');

    if (game.touch) {
      check(await game.press('스킬 줄'), `${name}: [A→B] 단추를 누른다`);
    } else {
      await game.page.mouse.move(profile.context.viewport.width * 0.6, profile.context.viewport.height * 0.4);
      await game.page.keyboard.down('ShiftLeft');
      await game.wait(300);
      inv = await game.inventory();
      check(!!inv.skillRowB, `${name}: Shift를 누르는 동안 B줄`);
      await game.shot(`skillrows-shift-${name}`, '스킬바: Shift를 누른 동안 B줄 넷, 글쇠가 ↑Q ↑E ↑R ↑F');
      await game.page.keyboard.up('ShiftLeft');
      await game.wait(200);
      inv = await game.inventory();
      check(!inv.skillRowB, `${name}: Shift를 떼면 A줄로`);
      await game.page.mouse.wheel(0, 120);
    }
    await game.wait(300);
    inv = await game.inventory();
    check(!!inv.skillRowB, `${name}: ${game.touch ? '[A→B]' : '휠'}로 B줄이 된다`);
    await game.shot(`skillrows-b-${name}`, '스킬바: B줄 넷(5~8번 칸), [B→A]');
    await game.send('skillrow a');

    // The [스킬] window: rows A and B, [자동 켜기] on 정령 부르기, the sets.
    await bagTab(game, '스킬');
    await game.wait(300);
    check(await game.press('스킬 칸 1'), `${name}: 스킬 창에서 1번 칸(정령 부르기)을 누른다`);
    await game.wait(300);
    check(await game.press('자동 켜기'), `${name}: [자동 켜기]를 누른다`);
    await game.wait(600);
    inv = await game.inventory();
    check(/spirits/.test(inv.autoSkills || '') && /spirits/.test(inv.clientAuto || ''), `${name}: 정령 부르기가 자동 (호스트 ${inv.autoSkills}, 화면 ${inv.clientAuto})`);
    // A narrow phone shows the picked skill in place of the list; the set rows sit under the list.
    const backToList = async () => {
      if ((await game.find('목록으로')).some(b => b.shown)) { await game.press('목록으로'); await game.wait(300); }
    };
    await backToList();
    check(await game.press('세트 저장 1'), `${name}: [세트 저장 1]을 누른다`);
    await game.wait(500);
    inv = await game.inventory();
    check(/^8,-,-$/.test(inv.clientSkillSets || ''), `${name}: 세트 1에 여덟 칸이 남는다 (${inv.clientSkillSets})`);
    await game.shot(`skillrows-window-${name}`, '스킬 창: 칸 줄 A·B 여덟(1번 칸에 "자동"), 불러오기/저장 세트 1~3, 고른 스킬 판의 [자동 끄기]');
    // Off again on the host, then the set brings it back.
    // Out of a fight: the wild's monsters gone and held, so the loaded set is allowed.
    await game.send('monsters hold; clear; autoskill spirits off');
    await game.wait(800);
    check(!(await game.inventory()).inCombat, `${name}: 둘레에 몬스터가 없어 싸우는 중이 아니다`);
    check(await game.press('세트 불러오기 1'), `${name}: 싸움 밖에서 [세트 불러오기 1]을 누른다`);
    await game.wait(500);
    inv = await game.inventory();
    check(/spirits/.test(inv.autoSkills || ''), `${name}: 세트를 불러오면 자동이 돌아온다 (${inv.autoSkills})`);
    await closeBag(game);

    // In a fight: the summon calls itself, and a set will not load.
    // Asked at once, while the slimes are still there (the spirits soon clear them, and the fight is over).
    await game.send('scene summoner; monsters hold; mana 1000');
    const reply = await game.send('skillset load 1');
    check(/error/.test(reply || ''), `${name}: 싸우는 중에는 세트를 불러올 수 없다 (${reply})`);
    let s = await game.until(t => t.minions >= 2, 5000);
    check(!!s, `${name}: 자동 정령 부르기가 싸움에서 저절로 나온다 (${(await game.state()).minions}마리)`);
    await game.shot(`skillrows-auto-${name}`, '싸움: 누르지 않았는데 정령 둘이 나와 슬라임과 싸운다, 1번 칸 구석에 "자동"');
    await game.context.close();
  }
}

// The shop by drag and drop (Docs/UiRework.md 상점 끌어 놓기): a card of hers onto the bag buys one, a bag cell onto her
// list sells one, the price at the pointer while dragged, refusals in the host's words; on a phone both panes show and a
// straight swipe up her list scrolls, not drags.
async function shopdrag(browser) {
  for (const profileName of ['pc', 'phone']) {
    note(`\n## 상점 끌어 놓기 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('goto near MerchantStall; give coin 30; give star_melon 2; give stone 5');
    await game.wait(800);
    check(await bagTab(game, '상인'), `${profileName}: 상점 창이 열린다`);
    if ((await game.state()).shopTab !== '사기') await game.press('사기', undefined, { quiet: true });
    await game.wait(400);
    const box = await game.canvas();
    const area = async label => (await game.find(label)).find(b => b.shown);
    const list = await area('상점 칸');
    const bag = await area('가방 칸');
    const inside = (b, p) => {
      const sx = box.width / b.screen.width;
      return Math.abs(p.cx - b.cx) <= (b.rect[2] * sx) / 2 && Math.abs(p.cy - b.cy) <= (b.rect[3] * sx) / 2;
    };
    check(!!list && !!bag, `${profileName}: 상점 목록과 가방이 함께 보인다`);
    if (!list || !bag) {
      await game.shot(`shopdrag-missing-${profileName}`, '상점 칸이나 가방 칸이 없다');
      await game.context.close();
      continue;
    }
    check(!inside(list, bag) && !inside(bag, list), `${profileName}: 두 칸이 겹치지 않는다`);
    // A card's left end (its icon), where a drag begins: its [사기] button's row, at the list's left.
    const cardAt = async row => {
      const button = (await game.find('사기', row)).find(b => b.shown);
      if (!button) return null;
      const sx = box.width / list.screen.width;
      return { cx: list.cx - (list.rect[2] * sx) / 2 + 26 * sx, cy: button.cy };
    };
    let inv = await game.inventory();
    const coins = () => game.inventory().then(i => count(i, 'coin'));
    const coins0 = count(inv, 'coin');

    // Buying: the first open card wholly in sight (on a phone the list is short) onto the bag.
    const open1 = (await game.buttons()).find(b => b.shown && b.enabled && b.label === '사기' && inside(list, b) && !/에 열린다/.test(b.row || ''));
    const card = open1 ? await cardAt(open1.row) : null;
    const name = open1 ? open1.row.split(' · ')[0].replace(' (오늘만)', '') : '';
    check(!!card, `${profileName}: 살 수 있는 카드가 목록에 보인다 (${name})`);
    if (card) {
      let during = {};
      await game.dragTo(card.cx, card.cy, async () => bag, {
        during: async () => {
          during = await game.state();
          await game.shot(`shopdrag-buying-${profileName}`, `${name}을(를) 가방으로 끄는 중(가방이 밝고 손가락 곁에 값)`);
        },
      });
      check(during.dragging === name, `${profileName}: 끄는 동안 ${name}이(가) 손에 있다 (${during.dragging})`);
      check(/^-\d/.test(during.dragPrice || ''), `${profileName}: 끄는 동안 값이 곁에 뜬다 (${during.dragPrice})`);
      inv = await game.inventory();
      const paid = coins0 - count(inv, 'coin');
      check(paid > 0 && `-${paid}` === during.dragPrice, `${profileName}: 가방에 놓으면 하나 산다 (금화 ${paid} 냄, 값 ${during.dragPrice})`);
    }

    // Refused: a row not open yet (hearts) is not bought, and says why; the coins left too few for a second potion.
    const locked = (await game.buttons()).find(b => b.shown && b.label === '사기' && /에 열린다/.test(b.row || '') && inside(list, b));
    if (!locked) note(`${profileName}: 잠긴 줄이 목록에 보이지 않아 끌어 보지 못했다(명령으로만 확인)`);
    else {
      const sx = box.width / list.screen.width;
      const before = await coins();
      await game.dragTo(list.cx - (list.rect[2] * sx) / 2 + 26 * sx, locked.cy, async () => bag);
      const text = await game.allText();
      check(/에 열린다/.test(text) && (await coins()) === before, `${profileName}: 잠긴 줄을 가방에 놓으면 거절되고 까닭을 말한다`);
      await game.shot(`shopdrag-refused-${profileName}`, '잠긴 줄을 가방에 놓아 거절된 말');
    }
    const poor = (await game.send('shop drop buy rift_shard')).join(' ');
    check(/refused .*열린다/.test(poor), `${profileName}: 호감이 모자란 줄은 명령으로도 거절 (${poor})`);

    // Selling: a star melon cell onto her list; stone she does not buy.
    const melon = (await game.find(/^별 수박 ×/)).find(b => b.shown && inside(bag, b));
    check(!!melon, `${profileName}: 가방 칸에 별 수박이 보인다`);
    if (melon) {
      const before = await game.inventory();
      let during = {};
      await game.dragTo(melon.cx, melon.cy, async () => list, {
        during: async () => {
          during = await game.state();
          await game.shot(`shopdrag-selling-${profileName}`, '별 수박을 상점 목록으로 끄는 중(목록이 밝고 받을 값)');
        },
      });
      const after = await game.inventory();
      check(/^\+\d/.test(during.dragPrice || ''), `${profileName}: 파는 동안 받을 값이 뜬다 (${during.dragPrice})`);
      check(count(after, 'star_melon') === count(before, 'star_melon') - 1 && `+${count(after, 'coin') - count(before, 'coin')}` === during.dragPrice,
        `${profileName}: 목록에 놓으면 하나 판다 (별 수박 ${count(before, 'star_melon')} → ${count(after, 'star_melon')}, 금화 ${count(after, 'coin') - count(before, 'coin')} 받음)`);
    }
    const stone = (await game.find(/^돌 ×/)).find(b => b.shown && inside(bag, b));
    if (stone) {
      const before = count(await game.inventory(), 'stone');
      await game.dragTo(stone.cx, stone.cy, async () => list);
      check(count(await game.inventory(), 'stone') === before && /사지 않는다/.test(await game.allText()), `${profileName}: 상인이 사지 않는 돌은 거절되고 까닭을 말한다`);
      await game.shot(`shopdrag-stone-${profileName}`, '돌을 목록에 놓아 거절된 말');
    } else check(false, `${profileName}: 가방 칸에 돌이 보인다`);

    // A tap still presses [사기]; on a phone a straight swipe up her list scrolls, not drags.
    if (game.touch) {
      const at = open1 ? await cardAt(open1.row) : null;
      if (at) {
        const before = await game.inventory();
        const cdp = await game.context.newCDPSession(game.page);
        const touch = (type, y) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x: at.cx, y }] });
        await touch('touchStart', at.cy);
        let halfway = '';
        for (let i = 1; i <= 4; i++) {
          await touch('touchMove', at.cy - 30 * i);
          await game.frames(1);
          if (i === 2) halfway = (await game.state()).dragging;
        }
        await game.page.waitForTimeout(100);
        await touch('touchEnd');
        await game.page.waitForTimeout(400);
        const after = await game.inventory();
        check(halfway === '' && count(after, 'coin') === count(before, 'coin'), `${profileName}: 목록을 바로 위로 밀면 끌지 않고 사지도 않는다 (중간 "${halfway}")`);
      }
    }
    await game.shot(`shopdrag-end-${profileName}`, '상점 끌어 놓기 시험 뒤');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 엔딩 넷 (EB7, 2026-12-22)
// How it ends (Docs/EndgameBosses.md EB7): the temple keeper asks what becomes the wedge, one answer shut with its reason
// where the queen would not allow it; each answer's scene over the whole screen with its picture and its own words, the
// closing words and [계속]; the story at 59 after; and the rift's memory by a waypoint, where the answer can be another.
async function endings(browser) {
  const Endings = [
    { step: 55, name: 'dawn', title: '새벽', scenes: ['gate', 'dawn'], given: '9=1,25=1', words: /혼자가 아니군/ },
    { step: 56, name: 'king', title: '문지기의 왕', scenes: ['gate', 'hut'], given: '9=2,25=1', words: /하나가 될게/ },
    { step: 57, name: 'blade', title: '용사의 마지막 칼', scenes: ['gate', 'castle'], given: '9=1,25=2', words: /이건 내 몫이야/ },
    { step: 58, name: 'iron', title: '철의 평화', scenes: ['gate', 'wall'], given: '9=2,25=2', words: /거신의 심장을 쐐기로/ },
  ];
  for (const profileName of profile ? [profile] : ['pc', 'phone', 'phone-wide']) {
    note(`\n## 엔딩 넷 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; heal; clear');
    const upTo = async (label, most = 20) => {
      for (let i = 0; i < most; i++) {
        if ((await game.buttons()).some(b => b.label === label || b.label.startsWith(label))) return true;
        if (!(await game.press('다음', undefined, { quiet: true }))) return false;
        await game.wait(200);
      }
      return false;
    };
    // The answers shut and open.
    await game.send('journey 54 9=2,25=2; goto person temple_keeper');
    await game.wait(1200);
    check(await game.press(/신전지기.*말하기/), `${profileName}: 신전지기 곁에서 [! …와 말하기]`);
    await game.wait(400);
    check(await upTo('루가 문 곁에 남는다'), `${profileName}: 마지막 줄에 답이 나온다`);
    const labels = (await game.buttons()).map(b => b.label);
    check(['왕의 마음을', '루가 문', '카일이 문', '거신의 심장을'].every(a => labels.some(l => l.startsWith(a))), `${profileName}: 답 넷이 단추로 (${labels.filter(l => /쐐기로|남는다/.test(l)).join(' / ')})`);
    await game.shot(`endings-ask-${profileName}`, '무엇이 쐐기가 되나: 답 넷, 여왕이 허락하지 않은 첫 답은 흐리게');
    await game.press(/왕의 마음을 쐐기로/, undefined, { quiet: true });
    await game.wait(500);
    let s = await game.state();
    check(s.journey === 54 && /허락하지 않았다/.test(await game.allText()), `${profileName}: 닫힌 답은 까닭만 보여 주고 고르지 않는다 (단계 ${s.journey})`);
    await game.shot(`endings-shut-${profileName}`, '닫힌 답을 누르면 까닭');

    for (const [i, ending] of Endings.entries()) {
      // The first by its button from the keeper's question, the rest by jumping to the same question.
      await game.send(`skiptalk; journey 54 ${ending.given}; goto person temple_keeper`);
      await game.wait(900);
      await game.press(/신전지기.*말하기/, undefined, { quiet: true });
      await game.wait(300);
      const answer = ['왕의 마음을 쐐기로', '루가 문 곁에 남는다', '카일이 문 곁에 남는다', '거신의 심장을 쐐기로'][i];
      check(await upTo(answer) && (await game.press(new RegExp(answer))), `${profileName}: [${answer}]`);
      s = await game.until(t => (t.ending || '').startsWith(`${ending.step}:`), 5000);
      check(!!s, `${profileName}: ${ending.title} 장면이 저절로 시작한다 (${s ? s.ending : '없음'})`);
      await game.wait(1300);
      const seen = [];
      let heard = '';
      for (let line = 0; line < 20; line++) {
        const now = (await game.state()).ending || '';
        const scene = now.split(':')[1] || '';
        if (scene === 'closing' || scene === '') break;
        if (!seen.includes(scene)) {
          seen.push(scene);
          await game.wait(900);
          await game.shot(`endings-${ending.name}-${scene}-${profileName}`, `${ending.title}: ${scene}`);
        }
        heard += ` ${await game.allText()}`;
        if (!(await game.press('다음', undefined, { quiet: true })) && !(await game.press('계속', undefined, { quiet: true }))) break;
        await game.wait(250);
      }
      check(seen.join() === ending.scenes.join(), `${profileName}: ${ending.title}의 그림이 차례로 (${seen.join(' → ')})`);
      check(ending.words.test(heard), `${profileName}: ${ending.title}의 대사가 나온다`);
      s = await game.state();
      check(s.ending === `${ending.step}:closing` && s.journey === ending.step, `${profileName}: 마무리 글이 뜨고 이야기는 아직 ${ending.step}단계 (${s.ending}, ${s.journey})`);
      await game.wait(5500);
      check((await game.allText()).includes(ending.title), `${profileName}: 마무리 글에 제목 "${ending.title}"`);
      await game.shot(`endings-${ending.name}-closing-${profileName}`, `${ending.title}: 마무리 글`);
      check(await game.press('계속'), `${profileName}: [계속]`);
      s = await game.until(t => !t.ending && t.journey === 59, 5000);
      check(!!s && (s.endingsSeen & (1 << i)) !== 0 && s.endingNow === i, `${profileName}: 이야기가 59단계로, 본 엔딩으로 남는다 (${s ? `${s.journey}, ${s.endingsSeen}, ${s.endingNow}` : '그대로'})`);
      await game.wait(700);
      check(!(await game.state()).ending, `${profileName}: 장면이 되풀이되지 않는다`);
    }

    // The memory by the royal city's waypoint: the last answer (D) turned into C.
    await game.send('goto place royal_city; goto 0 2');
    await game.wait(1500);
    check(await game.press('균열의 기억'), `${profileName}: 웨이포인트 곁에서 [균열의 기억]`);
    await game.wait(400);
    check(await upTo('루가 문 곁에 남는다'), `${profileName}: 기억이 답 넷을 다시 묻는다`);
    await game.shot(`endings-memory-${profileName}`, '균열의 기억: 본 엔딩은 (본 끝)');
    check(await game.press(/카일이 문 곁에 남는다/), `${profileName}: 다른 답 [카일이 문 곁에 남는다]`);
    s = await game.until(t => (t.ending || '').startsWith('57:') && t.endingNow === 2, 5000);
    check(!!s && s.journey === 59, `${profileName}: 그 장면을 다시 보고 세계는 그 뒤로 바뀐다 (${s ? `${s.ending}, ${s.endingNow}` : '없음'})`);
    await game.press('건너뛰기');
    await game.wait(400);
    s = await game.state();
    check(s.ending === '57:closing', `${profileName}: [건너뛰기]는 마무리 글로 (${s.ending})`);
    await game.press('계속', undefined, { quiet: true });
    await game.wait(300);
    await game.press('계속', undefined, { quiet: true });
    s = await game.until(t => !t.ending, 3000);
    check(!!s && s.journey === 59, `${profileName}: 게임으로 돌아온다`);
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 어긋난 이야기 고치기 (Docs/StoryReview.md 1.4절)
// The apostle's two steps after the lake (63, 64): his door shut until the keeper's word, opened by it, the six lamps,
// his fall, and the end; with the lines that now follow the answers given (32, 42, 46, 59; read on the PC alone).
async function apostlestory(browser) {
  const Given = '9=2,25=2,54=2'; // told the queen nothing, broke the crown, Lu stayed by the gate
  for (const profileName of profile ? [profile] : ['pc', 'phone']) {
    note(`\n## 남은 것들: 검은 날개의 사도 (${profileName})\n`);
    const game = await open(browser, run, Profiles[profileName], url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('still; heal; clear; xp 2000000; equip void_sword void_helmet void_armor void_boots');
    // Everything said at one step, page by page; picks the page to take a picture of by its words.
    const hear = async (person, label, picture) => {
      await game.send(`goto person ${person}`);
      await game.wait(1000);
      const spoke = await game.press(new RegExp(`${label}.*말하기`));
      let heard = '';
      for (let page = 0; page < 14; page++) {
        await game.wait(300);
        const text = await game.allText();
        heard += ` ${text}`;
        if (picture && picture.words.test(text)) {
          await game.shot(`${picture.name}-${profileName}`, picture.what);
          picture = null;
        }
        if (!(await game.press('다음', undefined, { quiet: true }))) break;
      }
      return { spoke, heard };
    };
    const lair = async () => {
      await game.send('heal; clear; goto lairdoor fallen_apostle');
      await game.wait(1200);
      const pressed = await game.press(/신전 안뜰 들어가기/);
      await game.wait(2000);
      return { pressed, lair: (await game.state()).lair };
    };

    if (profileName === 'pc') {
      for (const [step, person, label, yes, no, what] of [
        [32, 'hero', '카일', /군주는 봉인된 제단 너머에 있어/, /루가 그러는데/, '왕관을 부순 갈래의 32단계: 루에게 들었다고 하지 않는다'],
        [42, 'queen', '세라핀', /오두막의 아이가 마왕이었군/, null, '여왕에게 숨긴 갈래의 42단계: 여왕이 언제 알았는지'],
        [46, 'hero', '카일', /여왕도 거신 때문에 루를 알게 됐지/, /너한테만 지운 비밀/, '여왕에게 숨긴 갈래의 46단계: 카일도 여왕이 안다는 것을 안다'],
        [59, 'temple_keeper', '에일라', /네게도 알려 두마/, /삼촌/, '엔딩 B의 59단계: 루시엔이 플레이어에게 쓴 편지'],
      ]) {
        await game.send(`skiptalk; journey ${step} ${Given}`);
        const { spoke, heard } = await hear(person, label, { words: yes, name: `apostlestory-line-${step}`, what });
        check(spoke && yes.test(heard) && !(no && no.test(heard)), `${step}단계: ${what} (${(heard.match(yes) || ['없음'])[0]})`);
      }
    }

    // After the lake: the keeper has not spoken yet, and the door does not move.
    await game.send(`skiptalk; bosses hold; journey 63 ${Given}`);
    await game.wait(600);
    let door = await lair();
    check(door.pressed && door.lair !== 'fallen_apostle', `${profileName}: 에일라의 말을 듣기 전에는 사도의 문이 열리지 않는다 (${door.lair})`);
    await game.shot(`apostlestory-shut-${profileName}`, '말을 듣기 전: 문이 꿈쩍하지 않는다');
    const { spoke, heard } = await hear('temple_keeper', '에일라', { words: /내려올 길은 아직 어둡지/, name: 'apostlestory-talk', what: '63단계: 물어볼 사람만 알려 주는 말' });
    check(spoke && /지워진 신의 사도/.test(heard) && /문을 처음 연 자다/.test(heard), `${profileName}: 63단계 「검은 날개」, 엔딩 B에서는 루시엔의 편지도`);
    await game.press('알겠다');
    let s = (await game.until(t => t.journeyTaken && !t.talking, 4000)) || (await game.state());
    check(s.journey === 63 && s.journeyTaken, `${profileName}: [알겠다]로 63단계를 받는다 (${s.journey})`);
    await game.wait(700);
    await game.shot(`apostlestory-goal-${profileName}`, '받은 뒤 화면의 할 일');
    await bagTab(game, '일지');
    await game.wait(500);
    const book = await game.allText();
    check(/검은 날개/.test(book), `${profileName}: [일지]에 「검은 날개」`);
    check(/마렌/.test(book) && /에일라/.test(book) && !/석등 여섯을/.test(book) && !/하나씩 켜/.test(book), `${profileName}: [일지]의 카드는 물어볼 사람만 말하고 석등을 켜는 법은 말하지 않는다`);
    await game.shot(`apostlestory-journal-${profileName}`, '[일지]의 할 일');
    await closeBag(game);

    door = await lair();
    check(door.pressed && door.lair === 'fallen_apostle', `${profileName}: 말을 들은 뒤에는 문이 열린다 (${door.lair})`);
    const court = await game.ask('dungeon');
    check(!!court.run && /^권장 레벨 60 /.test(court.run.cardLine), `${profileName}: 안뜰의 카드는 사도의 레벨을 말한다 (${court.run ? court.run.cardLine : '-'})`);
    await game.send('bosses wake; heal');
    await game.shot(`apostlestory-court-${profileName}`, '무너진 안뜰');
    const him = t => (t.bosses || '').split(' ').find(b => b.startsWith('fallen_apostle')) || '';
    for (const n of [1, 2, 3, 4, 5, 6]) {
      await game.send(`heal; goto gimmick ${n}`);
      await game.wait(700);
      await game.press(/^켜기/);
      await game.until(t => (n === 6 ? him(t) && !/:Dormant/.test(him(t)) : t.gimmickLit === n), 5000, game.state);
    }
    s = await game.state();
    check(him(s) && !/:Dormant/.test(him(s)), `${profileName}: 석등 여섯을 차례로 켜면 내려온다 (${him(s)})`);
    await game.until(t => /:(Approach|Recover|Telegraph|Strike)/.test(him(t)), 12000, game.state);
    await game.shot(`apostlestory-woke-${profileName}`, '내려온 사도');
    await game.send('heal; boss fallen_apostle hurt 1');
    s = (await game.until(t => t.journey === 64, 15000, game.state)) || (await game.state());
    check(s.journey === 64, `${profileName}: 쓰러뜨리면 64단계로 (${s.journey})`);
    const last = await hear('temple_keeper', '에일라', { words: /남은 이름은 잠들었단다/, name: 'apostlestory-last', what: '64단계: 이야기의 마지막 말' });
    check(/이름은 끝내 듣지 못했구나/.test(last.heard) && /남은 이름은 잠들었단다/.test(last.heard), `${profileName}: 64단계 「지워진 이름」의 말`);
    await game.press('알겠다', undefined, { quiet: true });
    s = (await game.until(t => t.journey === 65, 4000)) || (await game.state());
    check(s.journey === 65, `${profileName}: 이야기 「남은 것들」이 끝난다 (${s.journey})`);
    await bagTab(game, '일지');
    await game.press('이야기');
    await game.wait(500);
    await game.shot(`apostlestory-end-${profileName}`, '[일지]의 끝난 이야기');
    await game.context.close();
  }
}

// ---------------------------------------------------------------- 화면 구석 단추 겹침 (사용자 요청, 2026-12-27)
// The buttons that stand in the corner under the minimap: [가방]·[메뉴] (touch), a dungeon's [던전 나가기], a rift's
// [준비]·[도전]·[놓기: …], the test ground's [시험판], and the skill buttons below them. On a phone held sideways
// [던전 나가기] stood under [가방]·[메뉴]. On every screen here no two of the buttons shown overlap, none runs off the
// screen and none covers the time and place lines, out in the world, in a dungeon, in a rift before and after [도전] and
// in the test ground (--profile takes one screen alone).
async function cornerbuttons(browser) {
  const names = ['phone-wide', 'phone-wide-small', 'phone', 'phone-small', 'pc-small', 'pc'];
  for (const name of names) {
    if (profile && profile !== name) continue;
    const screen = Profiles[name];
    const { width, height } = screen.context.viewport;
    note(`\n## 구석 단추 겹침 ${name} ${width}×${height}\n`);
    const apart = async (game, where, wanted) => {
      const ui = (await game.state()).ui || {};
      const near = (a, b) => a.every((v, i) => Math.abs(v - b[i]) < 1.5);
      // The skill bar's places are told of twice, as drawn and by number: each place once.
      const shown = [];
      for (const b of await game.buttons())
        if (b.shown && b.rect[2] > 0 && b.rect[3] > 0 && !shown.some(o => near(o.rect, b.rect))) shown.push(b);
      // A button over a thing in the world goes where the thing is on the screen: only the corner's own must be clear of it.
      const world = b => (ui.worldButtons || []).some(r => near(r, b.rect));
      const missing = wanted.filter(label => !shown.some(b => b.label === label));
      check(missing.length === 0, `${name} ${where}: 단추가 있다: ${wanted.join(', ')}${missing.length > 0 ? ` (없음: ${missing.join(', ')})` : ''}`);
      const clashes = [];
      for (let i = 0; i < shown.length; i++)
        for (let j = i + 1; j < shown.length; j++)
          if (overlapping(shown[i].rect, shown[j].rect) && (!(world(shown[i]) || world(shown[j])) || wanted.includes(shown[i].label) || wanted.includes(shown[j].label))) clashes.push(`${shown[i].label} [${shown[i].rect.map(Math.round)}] / ${shown[j].label} [${shown[j].rect.map(Math.round)}]`);
      const lines = ui.infoLines;
      for (const b of shown) if (!world(b) && overlaps(b.rect, lines)) clashes.push(`${b.label} [${b.rect.map(Math.round)}] / 시각·장소 줄 [${lines.map(Math.round)}]`);
      check(clashes.length === 0, `${name} ${where}: 단추 ${shown.length}개가 서로, 시각·장소 줄과 겹치지 않는다${clashes.length > 0 ? ` (${clashes.join('; ')})` : ''}`);
      const off = shown.filter(b => !inScreen(b.rect, b.screen.width, b.screen.height)).map(b => `${b.label} [${b.rect.map(Math.round)}]`);
      check(off.length === 0, `${name} ${where}: 단추가 모두 화면 안에${off.length > 0 ? ` (${off.join('; ')})` : ''}`);
    };

    let game = await open(browser, run, screen, url);
    await game.startSolo();
    await game.wait(1200);
    const column = game.touch ? ['가방', '메뉴'] : [];
    // Skills in every slot and an ultimate: the corner below at its fullest.
    await game.send('xp 21300; heal; monsters hold; clear; teach 1; probe on');
    await game.wait(600);
    await apart(game, '들판', column);
    await game.shot('corner-field', '들판의 구석 단추');

    await game.send('goto gate');
    await game.wait(1200);
    const enter = (await game.buttons()).find(b => /^\S.* 들어가기( \(|$)/.test(b.label));
    check(!!enter && await game.press(enter.label), `${name}: 던전에 들어간다 (${enter ? enter.label : '단추 없음'})`);
    await game.until(d => d.inPocket && d.clientInPocket, 6000, () => game.ask('dungeon'));
    await game.wait(4500);
    // Off the entrance room's door, whose own button says the same.
    await game.send('goto far; clear; monsters hold');
    await game.wait(800);
    await apart(game, '던전 안', [...column, '던전 나가기']);
    await game.shot('corner-dungeon', '던전 안의 [던전 나가기]');
    check(await game.press('던전 나가기'), `${name}: [던전 나가기]를 진짜로 누른다`);
    const leaving = await game.until(d => d.charging || !d.inPocket, 1500, () => game.ask('dungeon'));
    const bag = (await game.state()).window;
    check(!!leaving && !bag, `${name}: 눌린 것은 [던전 나가기]다 (열린 창 "${bag || ''}")`);
    const out = await game.until(d => !d.inPocket && !d.clientInPocket, 7000, () => game.ask('dungeon'));
    check(!!out, `${name}: 던전 밖으로 나왔다`);
    await game.context.close();

    game = await open(browser, run, screen, url);
    await game.startSolo();
    await game.wait(1200);
    await game.send('xp 21300; heal; teach 1; scene riftbuild; probe on');
    await game.wait(4500);
    await apart(game, '균열 준비', [...column, '던전 나가기', 'riftReady', 'riftChallenge', 'riftPlacestone', 'riftPlaceturret']);
    await game.shot('corner-rift', '균열 [준비]·[도전]·[놓기]');
    await game.send('face 0 1');
    check(await game.press('riftPlacestone'), `${name}: [놓기: 돌]을 누른다`);
    check(!!(await game.until(s => s.riftPlaced === 1, 3000)), `${name}: 돌이 놓였다`);
    check(await game.press('riftChallenge'), `${name}: [도전]을 누른다`);
    check(!!(await game.until(s => s.rift && !/Prep/.test(s.rift), 3000)), `${name}: 도전이 시작됐다`);
    await game.send('face off');
    await apart(game, '균열 도전 뒤', [...column, '던전 나가기', 'riftPlacestone']);
    await game.shot('corner-rift-on', '도전 뒤의 [놓기]');
    await game.context.close();

    game = await open(browser, run, screen, url);
    for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
    await game.toWorldList({ name: `cb${width}`, newCharacter: true });
    await game.press('시험장');
    await game.press('시험장 들어가기');
    check(!!(await game.until(r => r.playing && r.testground, 45000)), `${name}: 시험장에 들어간다`);
    await game.wait(1500);
    await game.send('probe on');
    // A new character first: no skill yet, the slots close in the corner. Then with a full row.
    await apart(game, '시험장', [...column, '시험판']);
    await game.shot('corner-testground', '시험장의 구석 단추');
    await game.send('xp 21300; heal; teach 1');
    await game.wait(600);
    await apart(game, '시험장, 스킬이 찬 뒤', [...column, '시험판']);
    await game.send('test dungeon abandoned_mine');
    check(!!(await game.until(d => d.inPocket && d.clientInPocket, 8000, () => game.ask('dungeon'))), `${name}: 시험장에서 던전에 들어간다`);
    await game.wait(4500);
    await game.send('goto far; clear; monsters hold');
    await game.wait(800);
    await apart(game, '시험장의 던전 안', [...column, '던전 나가기', '시험판']);
    await game.shot('corner-testground-dungeon', '시험장 던전 안의 [던전 나가기]와 [시험판]');
    await game.context.close();
  }
}

const Sections = { classfx, bossmotion, bosscard, alertroom, endings, apostlestory, fxink, menu, twins, dial, echo, swarm, devourer, hydra, dragon, apostle, shadow, gates, gimmick, clues, cluesall, cluesasked, talkbox, sidequests, bosscall, bosscontrol, title, ultimate, pyromancer, cryomancer, electromancer, knightclass, rogue, samuraiclass, necromancer, druid, monk, wardenclass, bardclass, chronoclass, ranger, priest, berserker, summoner, forks, testground, cornerbuttons, hunt, harvest, zones, towns, time, difficulty, basics, first, firstphone, hour, bag, bagdrag, shopdrag, combat, hero, roll, weapons, arts, bosses, patterns, tempo, finishers, finisherturns, finishersongs, reviewb, review2, review3, review4, ground, props, forces, order, mirror, leftover, veineater, samurai, knight, bosstalk, warden, antlion, serpent, titan, voidlord, wraith, queen, general, spider, bossplain, arenas, world, farm, life, npc, factory, defense, riftdef, riftbuild, riftmachines, gear, skills, skillfx, layers, monsterfx, hazards, bossfx, hits, shots, blast, mobwarn, map, packs, pois, travel, guide, pace, raids, depth, dungeon, base, save, story, deploysave, layout, touch, ui, screens, encounter, growth, lifeskills, records, hud, sizes, b1mobs, biomes, places, b1c, b2mobs, b3mobs, b4mobs, starfall, skillrows, hints };

(async () => {
  fs.mkdirSync(out, { recursive: true });
  for (const file of fs.readdirSync(out)) if (/\.(png|md|bundle)$/.test(file)) fs.unlinkSync(path.join(out, file));
  let deployed = '';
  if (wait) {
    const root = path.join(__dirname, '..', '..');
    const sha = wait === true
      ? execSync("git log -1 --format=%H -- . ':!*.md' ':!Docs' ':!DevTools'", { cwd: root }).toString().trim()
      : execSync(`git rev-parse ${wait}`, { cwd: root }).toString().trim();
    deployed = await waitForCommit(url, sha);
  } else {
    deployed = await deployedCommit(url);
  }
  note(`# 웹 플레이 전체 점검\n\n${new Date().toISOString()}, ${url}, 커밋 ${/^[0-9a-f]{40}$/.test(deployed) ? deployed.slice(0, 7) : '알 수 없음'}`);
  const browser = await chromium.launch({ args: LaunchArgs });
  try {
    for (const [name, section] of Object.entries(Sections)) {
      if (only && !only.includes(name)) continue;
      const started = Date.now();
      try {
        await section(browser);
      } catch (e) {
        run.errors.push(`${name}: ${e.message.split('\n')[0]}`);
        note(`- **중단**: ${name}: ${e.message.split('\n')[0]}`);
      }
      console.log(`[${name}] ${((Date.now() - started) / 1000).toFixed(0)}s`);
    }
  } finally {
    await browser.close();
  }
  note(`\n통과 ${run.passed}, 실패 ${run.failed}`);
  run.write();
  process.exit(run.errors.length === 0 ? 0 : 1);
})();
