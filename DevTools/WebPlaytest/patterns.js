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
// 'stay' nothing, 'plan' a walk clear of every mark, turning hand and shot there is (steer; `near` how far from the boss
// they like to be, or `isle` to keep to the isle they are on). `before` an attack used first, `mash` a fight out of its
// belly by striking once swallowed. No `id` is the boss left to itself, `setup` what is sent first. `react` that moment, `wind` the warning's seconds, `seconds` how long the GIF is, `say` its line.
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
      { id: 'thrust', name: '곧은 찌르기', from: 1, wind: 0.7, seconds: 3.0, move: 'plan', near: [3, 9], say: '한 번 찌르고, 구른 쪽 앞을 막고, 양옆과 등 뒤를 찌른다. 늘 구르던 쪽을 바꾼다' },
      { id: 'cuts', name: '두 번 베기', from: 1, wind: 0.7, seconds: 3.0, move: 'plan', near: [2, 9], say: '짧은 한 칼 뒤에 옆으로 굴러 구른 길을 벤다. 마지막은 등 뒤까지 돈다' },
      { id: 'noto', name: '받아 베기', from: 1, wind: 0.9, seconds: 3.0, move: 'plan', near: [2, 9], say: '때리지 않는다. 굴러든 앞, 늘 구르던 쪽, 그다음 그의 둘레를 벤다. 멀어진다' },
      { id: 'noto', file: 'noto_hit', name: '되받아 베기', from: 1, wind: 0.9, seconds: 3.6, move: 'plan', near: [2, 9], strike: 0.5, say: '고리가 있을 때 때리면 옆으로 굴러 되받아친다. 두 줄 사이로' },
      { id: 'read', name: '읽고 베기', from: 1, wind: 0.8, seconds: 2.8, move: 'plan', near: [2, 9], roll: true, say: '늘 구르던 자리와 그 양옆을 막는다. 구르지 않고 걸어서 비킨다' },
      { id: 'echo_general', name: '메아리: 불화살', from: 2, wind: 1.3, seconds: 4.0, move: 'plan', near: [2, 9], say: '띠 사이에 섰다가 거합의 앞과 뒤를 비킨다' },
      { id: 'echo_samurai', name: '메아리: 거합', from: 2, wind: 0.9, seconds: 3.3, move: 'plan', near: [2, 9], say: '앞, 뒤, 망치, 버릇 쪽이 이어진다' },
      { id: 'echo_knight', name: '메아리: 망치', from: 2, wind: 1.5, seconds: 4.0, move: 'plan', near: [1, 9], say: '망치 뒤 고리는 안으로, 갈라지는 줄은 그 사이로' },
      { id: 'echo_titan', name: '메아리: 균열', from: 2, wind: 1.6, seconds: 4.6, move: 'plan', near: [2, 9], say: '십자가 돌아온다. 띠와 버릇 쪽까지 본다' },
      { id: 'echo_void', name: '메아리: 되감기', from: 2, wind: 1.2, seconds: 3.6, move: 'plan', near: [2, 9], before: 'thrust', say: '구른 길이 벤 자국으로 되살아난다. 비켜 선다' },
      { id: 'flash', name: '필살기: 용사의 일섬', from: 2, wind: 2.0, seconds: 8.4, move: 'plan', near: [2, 12], react: 0.5, say: '첫 칼은 허수아비 뒤. 그다음은 홀을 반씩 벤다. 허수아비들이 나무칼로 가리키는 쪽, 늘 구르던 쪽이 마지막 칼이 가는 곳이니 그 반대로 간다' },
      { id: 'shade_thrust', file: 'shade', name: '검은 잔상 찌르기', from: 3, wind: 0.7, seconds: 3.8, move: 'plan', near: [2, 9], say: '잔상이 직각으로 엇갈려 찌른다. 격자의 빈칸에 선다' },
      { id: 'shade_cut', name: '검은 잔상 베기', from: 3, wind: 0.7, seconds: 3.4, move: 'plan', near: [2, 9], say: '카일이 앞을, 잔상이 옆에서 벤다. 비낀 줄 사이에 섰다가 버릇 쪽을 비킨다' },
      { id: 'last_day', name: '필살기: 마지막 날', from: 3, wind: 1.2, seconds: 10.6, move: 'plan', near: [1, 9], say: '일곱 칼의 사이가 점점 짧아진다. 그가 굴러 선 자리의 옆이 비어 있다. 성의 그림자가 마당을 다 덮으면 끝난다' },
    ],
  },
  royal_colossus: {
    enter: async game => {
      const id = 'royal_colossus';
      for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
      await game.toWorldList({ name: 'patterns', newCharacter: true });
      await game.press('시험장');
      await game.press('시험장 들어가기');
      await game.until(r => r.playing && r.testground, 45000);
      await game.wait(1200);
      await game.send('test undying on; test hits hide');
      await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
      await game.wait(2000);
      for (const n of [1, 2, 3]) {
        await game.send(`heal; goto gimmick ${n}`);
        await game.wait(700);
        await game.press(/^끊기/);
        await game.until(t => t.gimmickThings === 3 - n || t.gimmickLit === n || !/royal_colossus:[^ ]*:Dormant/.test(t.bosses || ''), 5000, game.state);
      }
      await game.until(t => /royal_colossus:[^ ]*:(Approach|Recover|Telegraph|Strike)/.test(t.bosses || ''), 15000, game.state);
    },
    phase: { 2: 0.35, 3: 0.26 },
    attacks: [
      { file: 'hands', name: '늘 도는 시침과 분침', from: 1, seconds: 7.0, move: 'plan', near: [4, 7], say: '바늘과 같은 쪽으로 걷다가 틈으로 빠진다' },
      { file: 'ring', name: '도는 바깥 고리', from: 1, seconds: 4.0, move: 'stay', setup: 'goto ring', say: '고리 위에 서면 저절로 실려 간다' },
      { id: 'hour_bell', name: '정각의 종', from: 1, wind: 1.2, seconds: 5.8, move: 'plan', near: [3, 9], say: '고리에 적힌 숫자 순서를 읽고, 먼저 울린 고리로 옮긴다' },
      { id: 'arm_slam', name: '내려찍기', from: 1, wind: 0.95, seconds: 6.0, move: 'plan', near: [4, 9], say: '주먹을 비킨 뒤, 번호대로 떨어지는 금 사이를 따라 돈다' },
      { id: 'cog_shot', name: '톱니 쏘기', from: 1, wind: 1.0, seconds: 7.2, move: 'plan', near: [5, 9], say: '바깥과 안쪽 톱니가 반대로 구른다. 사이 길을 따라 걷는다' },
      { id: 'wind_back', name: '거꾸로 감기', from: 2, wind: 1.0, seconds: 5.1, move: 'plan', near: [4, 9], say: '바로 앞 공격이 거꾸로 되풀이된다. 마지막 자리부터 비킨다' },
      { file: 'held', name: '바늘 멈추기', from: 2, seconds: 4.0, move: 'stay', setup: 'goto holdplate 1', say: '파란 숫자 판을 밟고 있으면 바늘 하나가 멈춘다' },
      { id: 'noon_bell', name: '필살기: 정오의 종', from: 2, wind: 2.6, seconds: 10.5, move: 'plan', near: [5, 10], say: '종마다 한 숫자만 빈다. 빈 숫자를 따라 한 칸씩 걷고, 정오 직전의 바늘은 비켜선다' },
      { file: 'second_hand', name: '초침', from: 3, seconds: 7.0, move: 'plan', near: [3.5, 6], say: '바늘이 셋이 된다. 빠른 초침은 멈출 수 없다' },
      { id: 'time_stop', name: '필살기: 시간 정지', from: 3, wind: 2.6, seconds: 11.2, move: 'plan', near: [4, 10], say: '멎은 톱니의 번호를 읽고, 작은 번호가 떨어진 자리로 옮긴다. 두 번째부터 번호가 섞인다. 바늘은 멎지 않는다' },
    ],
  },
  plague_marshal: {
    enter: async game => {
      const id = 'plague_marshal';
      for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
      await game.toWorldList({ name: 'patterns', newCharacter: true });
      await game.press('시험장');
      await game.press('시험장 들어가기');
      await game.until(r => r.playing && r.testground, 45000);
      await game.wait(1200);
      await game.send('test undying on; test hits hide');
      await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto boss ${id}`);
      await game.until(t => /plague_marshal:[^ ]*:(Approach|Recover|Telegraph|Strike)/.test(t.bosses || ''), 15000, game.state);
    },
    phase: { 2: 0.35, 3: 0.26 },
    attacks: [
      { id: 'spear_thrust', name: '창 찌르기', from: 1, wind: 0.9, seconds: 4.0, move: 'plan', near: [2.5, 6], say: '창끝 옆으로 비키고, 갈라지는 두 줄 사이로 되돌아온다' },
      { id: 'rat_charge', name: '쥐 떼 돌격', from: 1, wind: 0.9, seconds: 4.5, move: 'plan', near: [3, 7], say: '왼쪽과 오른쪽 줄이 번갈아 온다. 방금 지나간 줄로 옮긴다' },
      { id: 'call_rats', name: '쥐 부르기', from: 1, wind: 1.0, seconds: 3.7, move: 'plan', near: [3, 7], say: '더미가 솟는 자리에서 비키고, 더미를 부숴 썩은 바닥을 낫게 한다' },
      { id: 'spore_breath', name: '포자 숨', from: 1, wind: 0.9, seconds: 4.2, move: 'plan', near: [3, 8], say: '부채꼴 옆으로 나갔다가 등 뒤와 더미가 터지기 전에 옮긴다' },
      { id: 'swarm', name: '쥐 떼로 흩어지기', from: 2, wind: 1.0, seconds: 6.9, move: 'plan', near: [3, 8], say: '쥐 떼를 하나씩 부순다. 끝에 모이는 큰 원은 피한다' },
      { id: 'plague_banner', name: '필살기: 역병의 깃발', from: 2, wind: 1.6, seconds: 8.5, move: 'plan', near: [3, 9], say: '깃발 하나를 부순다. 방 전체가 만개할 때 그 자리만 깨끗하다' },
      { id: 'rat_flood', name: '필살기: 역병의 물결', from: 3, wind: 1.6, seconds: 14.0, move: 'green', react: 0.5, say: '빛나는 갓 곁에서 넘긴다. 붉게 시드는 갓은 갉아 먹히니 다른 갓으로 옮긴다' },
    ],
  },
  old_demon_king: {
    enter: async game => {
      const id = 'old_demon_king';
      for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
      await game.toWorldList({ name: 'patterns', newCharacter: true });
      await game.press('시험장');
      await game.press('시험장 들어가기');
      await game.until(r => r.playing && r.testground, 45000);
      await game.wait(1200);
      await game.send('test undying on; test hits hide');
      await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto boss ${id}`);
      await game.until(t => /old_demon_king:[^ ]*:(Approach|Recover|Telegraph|Strike)/.test(t.bosses || ''), 15000, game.state);
    },
    phase: { 2: 0.35, 3: 0.26 },
    attacks: [
      { id: 'black_fire', name: '검은 불', from: 1, wind: 0.9, seconds: 2.6, move: 'out', say: '원 밖으로 나가고, 남은 불을 밟지 않는다' },
      { id: 'gesture', name: '왕의 손짓', from: 1, wind: 0.9, seconds: 4.2, move: 'plan', near: [3, 9], say: '내 발자국 왼쪽이 먼저, 오른쪽이 나중. 안 걸은 쪽으로 간다' },
      { id: 'spear', name: '왕의 창', from: 1, wind: 0.9, seconds: 4.4, move: 'plan', near: [3, 9], say: '그림자가 선 발자국마다 내가 걸은 쪽으로 창이 솟는다. 돌아서 비워 둔 곳에 선다' },
      { id: 'spiral', name: '불의 나선', from: 1, wind: 0.9, seconds: 4.8, move: 'plan', near: [3, 9], say: '내가 돌던 쪽으로 돈다. 같은 쪽으로 돌다가 되감길 때 나온다' },
      { id: 'my_shade', name: '나의 그림자', from: 2, wind: 1.2, seconds: 5.0, move: 'plan', near: [3, 9], say: '멈추지 않고 걷는다. 그림자는 내가 지나온 길로 온다' },
      { id: 'mirror_crown', name: '필살기: 거울 왕관', from: 2, wind: 1.5, seconds: 10.6, move: 'plan', near: [3, 9], say: '왕관과 그 거울상이 쫓아오고, 홀이 반씩 차례로 깨진다. 먼저 붉어진 반쪽이 깨지는 순간 그쪽으로 구르고, 이어 터지는 내 길과 건너편을 비껴 선다' },
      { id: 'lou_face', name: '루의 모습', from: 3, wind: 2.6, seconds: 4.2, move: 'stay', say: '아이일 때는 때리지 않는다. 때리면 왕이 회복한다' },
      { id: 'past_steps', name: '지난 걸음', from: 3, wind: 1.5, seconds: 4.5, move: 'plan', near: [3, 9], say: '내가 지나온 길을 기억해 피한다' },
      { id: 'dawn', name: '필살기: 마지막 새벽', from: 3, wind: 1.6, seconds: 11.0, move: 'green', react: 0.4, say: '밤이 세 번. 둘째 밤은 등불 빛의 가장자리에, 셋째 밤은 빛 밖에서 기다렸다가 그림자가 탄 뒤 굴러 들어간다. 마지막 밤 뒤에도 멈추지 않는다' },
    ],
  },
  void_devourer: {
    enter: async game => {
      const id = 'void_devourer';
      for (let i = 0; i < 20 && !(await game.find('게임 시작')).length; i++) await game.wait(300);
      await game.toWorldList({ name: 'patterns', newCharacter: true });
      await game.press('시험장');
      await game.press('시험장 들어가기');
      await game.until(r => r.playing && r.testground, 45000);
      await game.wait(1200);
      await game.send('test undying on; test hits hide');
      await game.send(`xp 2000000; equip void_sword void_helmet void_armor void_boots; journey 60 taken; bosses wake; heal; clear; goto arena ${id}`);
      await game.wait(2000);
      for (const n of [1, 2, 3, 4, 5]) {
        await game.send(`heal; goto gimmick ${n}`);
        await game.wait(700);
        await game.press(/^켜기/);
        await game.until(t => t.gimmickLit === n || !/void_devourer:[^ ]*:Dormant/.test(t.bosses || ''), 5000, game.state);
      }
      await game.until(t => /void_devourer:[^ ]*:(Approach|Recover|Telegraph|Strike)/.test(t.bosses || ''), 15000, game.state);
    },
    phase: { 2: 0.32, 3: 0.26 },
    attacks: [
      { id: 'star_passage', name: '별을 지나', from: 1, wind: 0.75, seconds: 5.0, move: 'plan', isle: true, setup: 'goto isle 0', say: '우는 쪽을 보고 몸통과 두 지느러미 줄 사이로 들어섰다가, 오로라가 번지기 전에 더 비킨다' },
      { id: 'star_scatter', name: '별 흩뿌리기', from: 1, wind: 0.9, seconds: 3.6, move: 'plan', isle: true, setup: 'goto isle 0', say: '분수공에서 뿜은 별이 비처럼 다가온다. 먼저 떨어진 자리로 옮기고, 큰 별이 식은 발판에 선다' },
      { id: 'tail_lash', name: '꼬리 치기', from: 1, wind: 0.8, seconds: 5.0, move: 'plan', isle: true, setup: 'goto isle 0', say: '섬 밖에서 넘어온 꼬리가 섬을 쓸고 간다. 쓸리는 쪽으로 구르고, 내려치는 줄 옆으로 비킨다' },
      { id: 'swallow', name: '들이마시고 삼키기', from: 1, wind: 1.0, seconds: 4.2, move: 'plan', isle: true, setup: 'goto isle 0', say: '빨려 드는 줄 사이를 지나 턱 옆으로 구른다. 삼킨 자리는 구멍이 된다' },
      { id: 'swallow', file: 'belly', name: '삼켜졌을 때', from: 1, wind: 1.0, seconds: 5.5, move: 'stay', mash: true, setup: 'goto whale', say: '뱃속에서 공격을 연타하면 뱉어 낸다. 동료는 목을 때려 준다' },
      { id: 'star_ring', name: '별자리', from: 2, wind: 0.9, seconds: 6.6, move: 'plan', isle: true, setup: 'goto isle 0', say: '별이 켜진 차례대로 꺼진다. 먼저 꺼진 선 쪽으로 넘어가고, 마지막 별은 구멍이 된다' },
      { id: 'isle_crash', name: '섬 덮치기', mark: '큰 원', from: 2, wind: 1.8, seconds: 4.8, move: 'plan', isle: true, setup: 'goto isle 1', say: '뒤따라 떨어지는 섬 조각을 피한다. 조각이 내려앉은 자리에 섰다가, 가라앉기 전에 나온다' },
      { id: 'star_breath', name: '필살기: 별의 숨', from: 2, wind: 1.3, seconds: 12.5, move: 'plan', isle: true, setup: 'goto isle 0', say: '도는 숨의 꼬리를 따라 돈다. 별이 꺼진 쪽은 구멍이 되니 그 앞에서 건너고, 끝에는 한가운데를 비운다' },
      { id: 'world_swallow', name: '필살기: 세계를 삼키는 자', from: 3, wind: 1.8, seconds: 9.2, move: 'plan', isle: true, setup: 'goto isle 0', say: '턱 사이로 들어갔다가, 목구멍이 삼키기 전에 방금 다문 자리로 구른다. 세 번 다물 때마다 틈이 좁아진다' },
    ],
  },
};

// What the state's `oncoming` says: marks and turning lines round the player, and shots.
function readFloor(text) {
  const marks = [], shots = [];
  for (const word of (text || '').split(' ').filter(Boolean)) {
    const [shape, ...n] = word.split(':');
    const v = n.map(Number);
    if (shape === 'Shot') shots.push({ x: v[0], y: v[1], vx: v[2], vy: v[3], radius: v[4] });
    else marks.push({ shape, x: v[0], y: v[1], way: v[2], size: v[3], width: v[4], left: v[5], rate: v[6] });
  }
  return { marks, shots };
}

// Whether a spot (from where the player is now) is struck t seconds on.
function struckAt(floor, x, y, t) {
  const me = 0.5;
  for (const s of floor.shots) if (Math.hypot(x - s.x - s.vx * t, y - s.y - s.vy * t) < s.radius + me) return true;
  for (const m of floor.marks) {
    const dx = x - m.x, dy = y - m.y, far = Math.hypot(dx, dy);
    if (m.shape === 'Sweep') {
      if (t < m.left) continue;
      const a = (m.way + m.rate * (t - Math.max(0, m.left))) * Math.PI / 180;
      const along = dx * Math.cos(a) + dy * Math.sin(a), across = Math.abs(dx * Math.sin(a) - dy * Math.cos(a));
      if (along > -me && along < m.size + me && across < m.width / 2 + me) return true;
      continue;
    }
    if (t < m.left - 0.06 || t > m.left + 0.12) continue;
    if (m.shape === 'Line') {
      const a = m.way * Math.PI / 180, along = dx * Math.cos(a) + dy * Math.sin(a), across = Math.abs(dx * Math.sin(a) - dy * Math.cos(a));
      if (along > -me && along < m.size + me && across < m.width / 2 + me) return true;
    }
    if (m.shape === 'Circle' && far < m.size + me) return true;
    if (m.shape === 'Ring' && far < m.size + me && far > m.width - me) return true;
    if (m.shape === 'Cone' && far < m.size + me) {
      const off = Math.abs(((Math.atan2(dy, dx) * 180 / Math.PI - m.way) % 360 + 540) % 360 - 180);
      if (off < m.width / 2 + 8) return true;
    }
  }
  return false;
}

// The way to walk: of sixteen, each for a while and then standing, the one struck least and latest over what is seen
// coming, not through the boss or the wall, and near where they like to be; or, on an isle, not over its edge.
function steer(floor, boss, near, last, isle) {
  const Speed = 5, Step = 0.06, Look = 2.4;
  let best = [0, 0], least = Infinity;
  const ways = [[0, 0]];
  for (let k = 0; k < 8; k++) ways.push([Math.cos(k * Math.PI / 4), Math.sin(k * Math.PI / 4)]);
  for (const way of ways) for (const length of way[0] || way[1] ? [0.25, 0.6, 1, 1.5] : [0]) for (const then of [0, 1]) {
    let cost = length * 0.15 + (way[0] === last[0] && way[1] === last[1] ? 0 : 0.12), x = 0, y = 0;
    for (let t = 0; t < Look; t += Step) {
      if (t < length) { x += way[0] * Speed * Step; y += way[1] * Speed * Step; }
      // Then standing, or on round the boss with its hands.
      else if (then) {
        const bx = x - boss[0], by = y - boss[1], r = Math.hypot(bx, by) || 1;
        x += by / r * 3.2 * Step; y -= bx / r * 3.2 * Step;
      }
      const r = Math.hypot(x - boss[0], y - boss[1]);
      if (isle ? Math.hypot(x - isle[0], y - isle[1]) > isle[2] - 0.7 : r < 2.3 || r > 11.8) cost += isle ? 3 : 0.8;
      if (struckAt(floor, x, y, t)) cost += 6 / (1 + t);
    }
    const r = Math.hypot(x - boss[0], y - boss[1]);
    if (near) cost += Math.max(0, near[0] - r, r - near[1]) * 0.5;
    if (cost < least) { least = cost; best = way; }
  }
  return best;
}

// Noon's bell: beside the slice that bursts first, in the neighbour that bursts later, then over into it.
function noonWay(floor, boss, plan) {
  const cones = floor.marks.filter(m => m.shape === 'Cone').sort((a, b) => a.left - b.left);
  const turn = (a, b) => ((a - b) % 360 + 540) % 360 - 180;
  if (plan.first === undefined && cones.length > 1) {
    plan.first = cones[0].way;
    const beside = cones.filter(c => Math.abs(Math.abs(turn(c.way, plan.first)) - cones[0].width) < 5).sort((a, b) => b.left - a.left)[0];
    plan.wait = plan.first + Math.sign(turn(beside.way, plan.first)) * (cones[0].width / 2 + 12);
    plan.all = cones.length;
  }
  if (plan.first === undefined) return [0, 0];
  const a = (cones.length < plan.all ? plan.first : plan.wait) * Math.PI / 180;
  const x = boss[0] + Math.cos(a) * 4.5, y = boss[1] + Math.sin(a) * 4.5;
  return Math.hypot(x, y) < 0.35 ? [0, 0] : [x, y];
}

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
  // Nor while it still has the player swallowed from a blow of its own between two clips: "heal; clear" does not let them out.
  const quiet = () => game.until(t => !t.warningSign && !t.hazards && !(t.whale && t.whale.held) && new RegExp(`${boss}:[^ ]*:Approach`).test(t.bosses || ''), 20000, game.state);
  await game.send(`heal; clear; goto boss ${boss}`);
  await game.wait(900);
  await quiet();
  if (a.setup) {
    await game.send(`heal; ${a.setup}`);
    await game.wait(350);
  }
  if (a.before) {
    await game.send(`heal; boss ${boss} use ${a.before}`);
    await game.wait(1100);
  }
  await game.send(`heal; timescale ${scale}`);
  const full = (await game.state()).health;
  const start = Date.now();
  const now = () => (Date.now() - start) / 1000 * scale;
  const frames = [];
  let mashing = false;
  let used = -1, rolled = false, struck = false, safeSeen = false, inDanger = 0, mostDanger = 0, hits = 0, last = [0, 0], fan = null;
  const noon = {};
  while (now() < a.seconds + 0.2) {
    if (a.roll && !rolled && now() > 0.05) {
      rolled = true;
      await keys(game.page, 1, 0);
      await game.send('roll');
    }
    if (used < 0 && now() > (a.roll ? 0.3 : 0.12)) {
      await keys(game.page, 0, 0);
      if (a.id) await game.send(`boss ${boss} use ${a.id}`);
      used = now();
    }
    const s = await game.state();
    if (s.health < full) {
      if (used >= 0) hits++;
      await game.send('heal');
    }
    const since = used < 0 ? -1 : now() - used;
    if (a.strike && !struck && since > a.strike) {
      struck = true;
      await game.send(`boss ${boss} strike`);
    }
    if (a.mash && mashing !== !!s.whale.held && since > a.wind) {
      mashing = !!s.whale.held;
      await game.send(`attack ${mashing ? 'on' : 'off'}`);
    }
    const green = pair(s.safeAt);
    const sheltered = a.move === 'green' && green && Math.hypot(green[0], green[1]) < 0.7;
    if (sheltered) safeSeen = true;
    // The game's own answer; green ground is safe whatever stroke is drawn over it.
    const danger = s.danger !== undefined && s.danger !== null && !sheltered;
    if (since >= (a.react || 0.3)) {
      if (a.move === 'green' && green) await keys(game.page, sheltered ? 0 : green[0], sheltered ? 0 : green[1]);
      else if (a.move === 'noon') await keys(game.page, ...noonWay(readFloor(s.oncoming), pair(s.bossAt), noon));
      else if (a.move === 'out' && danger) await keys(game.page, ...pair(s.danger));
      else if (a.move !== 'plan') await keys(game.page, 0, 0);
    }
    if (a.move === 'plan' && s.bossAt) {
      // Its hands are always watched; its blow only a moment after it is shown.
      const floor = readFloor(s.oncoming), at = pair(s.bossAt);
      if (since < (a.react || 0.3)) floor.marks = floor.marks.filter(m => m.shape === 'Sweep');
      else if (a.fan && since < a.wind) {
        if (fan === null) fan = Math.atan2(-at[1], -at[0]) * 180 / Math.PI;
        floor.marks.push({ shape: 'Cone', x: at[0], y: at[1], way: fan, size: 14, width: a.fan, left: a.wind - since, rate: 0 });
      }
      last = steer(floor, at, a.near, last, a.isle ? pair(s.whale.isle) : null);
      await keys(game.page, ...last);
    }
    if (danger && since > a.wind) mostDanger = Math.max(mostDanger, ++inDanger);
    else inDanger = 0;
    const landed = since > a.wind + (a.strike ? -1 : 0) && (!a.strike || struck);
    const stage = since < 0 || !a.wind ? ['', '#fff'] : landed ? ['터짐', '#ff8a4d'] : [`${a.mark ? `${a.mark} ` : ''}경고 ${Math.max(0, a.wind - since).toFixed(1)}초`, '#ffd75a'];
    await overlay(game.page, { me: s.me, view: s.viewScale || 1, danger, name: a.name, stage: stage[0], stageColor: stage[1], say: a.say });
    const at = now();
    const shot = path.join(dir, `${String(frames.length).padStart(4, '0')}.jpg`);
    await game.page.screenshot({ path: shot, type: 'jpeg', quality: 88, clip: View });
    frames.push({ file: shot, at });
  }
  await keys(game.page, 0, 0);
  await game.send('timescale 1; attack off; heal');
  await overlay(game.page, null);
  makeGif(frames, path.join(out, file));
  fs.rmSync(dir, { recursive: true, force: true });
  const size = (fs.statSync(path.join(out, file)).size / 1048576).toFixed(2);
  console.log(`${file}: ${frames.length} pictures, ${size} MB${a.move === 'green' ? `, sheltered ${safeSeen}` : ''}, pictures in danger after the warning ${mostDanger}, struck ${hits}`);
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
