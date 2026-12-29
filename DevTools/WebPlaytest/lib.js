// The pieces the web playtests share (playtest.js, sweep.js): a run's notes and checks, a browser page with the game
// loaded, the game's playtest remote control (Client/Playtest.cs), and pressing the game's own buttons with real
// clicks and taps where the game says they are drawn (Ui.LastDrawn, the "buttons" command).
'use strict';
const fs = require('fs');
const path = require('path');

// The notes, checks and errors of one run, written to report.md at the end.
function createRun(out) {
  const run = { out, report: [], errors: [], expected: new Set(), passed: 0, failed: 0 };
  run.note = line => {
    run.report.push(line);
    console.log(line);
  };
  run.check = (ok, what) => {
    run.note(`- ${ok ? '통과' : '**실패**'}: ${what}`);
    if (ok) run.passed++;
    else {
      run.failed++;
      run.errors.push(`check failed: ${what}`);
    }
    return ok;
  };
  run.write = () => {
    if (run.expected.size > 0) {
      run.note(`\n## 예상된 에러\n`);
      for (const line of run.expected) run.note(`- ${line}`);
    }
    run.note(`\n## 에러\n`);
    if (run.errors.length === 0) run.note('- 없음');
    for (const error of [...new Set(run.errors)]) run.note(`- ${error}`);
    fs.writeFileSync(path.join(out, 'report.md'), run.report.join('\n') + '\n');
  };
  return run;
}

const Profiles = {
  pc: { name: 'pc', context: { viewport: { width: 1280, height: 720 } } },
  'pc-small': { name: 'pc-small', context: { viewport: { width: 800, height: 600 } } },
  phone: { name: 'phone', touch: true, context: { viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true } },
  'phone-small': { name: 'phone-small', touch: true, context: { viewport: { width: 375, height: 812 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true } },
  'phone-wide': { name: 'phone-wide', touch: true, context: { viewport: { width: 844, height: 390 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true } },
  'phone-wide-small': { name: 'phone-wide-small', touch: true, context: { viewport: { width: 740, height: 360 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true } },
};

// One browser page with the game loaded and its console collected. `context` reuses a browser context (its saves).
async function open(browser, run, profile, url, context) {
  context = context || (await browser.newContext({ ...profile.context, acceptDownloads: true }));
  const page = await context.newPage();
  // A recorded song plays in an audio element of the browser's own, never put in the page, and Unity tells no place in it
  // (timeSamples stays 0 on the web): kept as they are played, for songPlace.
  await page.addInitScript(() => {
    const play = HTMLMediaElement.prototype.play, sounding = (window.soundingElements = new Set());
    HTMLMediaElement.prototype.play = function () {
      sounding.add(this);
      return play.call(this);
    };
  });
  const game = { run, profile, context, page, logs: [], touch: !!profile.touch };
  page.on('console', m => {
    const text = m.text();
    if (text.includes('memorysetup')) return;
    game.logs.push(text);
    if (m.type() === 'error' || /Exception|NullReference|IndexOutOfRange|KeyNotFound|ArgumentOutOfRange/.test(text)) {
      // Online play before the project is linked to Unity's cloud (LOCAL_TASKS.md, 온라인 협동) is expected to fail.
      if (/UnityProjectNotLinkedException/.test(text)) run.expected.add('온라인 방: 프로젝트가 Unity 클라우드에 연결되지 않음(LOCAL_TASKS.md 온라인 협동)');
      else run.errors.push(`${profile.name}: ${text.split('\n').map(line => line.trim()).filter(Boolean).slice(0, 6).join(' / ')} (보낸 명령: ${(game.sent || '').slice(0, 200)})`);
    }
  });
  page.on('pageerror', e => run.errors.push(`${profile.name}: page error ${e.message}`));
  await page.goto(url + '?' + Date.now(), { waitUntil: 'load', timeout: 180000 });
  await page.waitForFunction(() => !!window.unityInstance, null, { timeout: 240000 });
  await page.waitForTimeout(2000);
  Object.assign(game, helpers(game));
  await game.send('probe on');
  await game.wait(300);
  return game;
}

function helpers(game) {
  const { page, run, profile } = game;
  const h = {};
  h.wait = ms => page.waitForTimeout(ms);

  // Sends playtest commands and returns the [playtest] lines they answered with.
  // Each command answers with one line, so the wait ends as soon as all have.
  // The [playtest] answers logged since the mark. An answer too long for one console line comes in pieces:
  // "[playtest]+" lines join onto the one before.
  const answeredSince = mark => {
    const joined = [];
    // A web build's Debug.Log ends each line with a newline, which would land inside the joined JSON.
    for (const l of game.logs.slice(mark)) {
      const text = l.replace(/\r?\n$/, '');
      if (text.startsWith('[playtest] ')) joined.push(text.slice(11));
      else if (text.startsWith('[playtest]+') && joined.length > 0) joined[joined.length - 1] += text.slice(11);
    }
    return joined;
  };

  h.send = async (commands, marked = null) => {
    const mark = game.logs.length;
    if (marked) marked.mark = mark;
    game.sent = commands;
    const expected = commands.split(';').filter(c => c.trim()).length;
    await page.evaluate(text => window.unityInstance.SendMessage('Game', 'Playtest', text), commands);
    const answered = () => answeredSince(mark);
    const deadline = Date.now() + 3000;
    while (answered().length < expected && Date.now() < deadline) await page.waitForTimeout(15);
    // The pieces of a long answer come as separate console events: wait until no more come.
    for (let count = -1; count !== game.logs.length && Date.now() < deadline; ) {
      count = game.logs.length;
      await page.waitForTimeout(40);
    }
    const lines = answered();
    for (const line of lines) if (line.startsWith('error')) run.errors.push(`${profile.name}: playtest ${line}`);
    return lines;
  };

  // A command answering with JSON after its name.
  h.ask = async command => {
    const word = command.split(' ')[0];
    const marked = {};
    let lines = await h.send(command, marked);
    let line = lines.reverse().find(l => l.startsWith(word + ' '));
    if (!line) return {};
    let text = line.slice(word.length + 1);
    // The pieces of a long answer are logged at once but come here as separate console events, which a busy machine
    // can space out past send's wait: the answer read so far would end mid-entry and lose the rest (the settings
    // page's [움직임] was missing that way in the sweep of 2026-11-25). Wait for the rest while it does not parse.
    for (const deadline = Date.now() + 4000; Date.now() < deadline; ) {
      try {
        return JSON.parse(text);
      } catch (e) {
        await page.waitForTimeout(60);
        line = answeredSince(marked.mark).reverse().find(l => l.startsWith(word + ' '));
        text = line ? line.slice(word.length + 1) : text;
      }
    }
    try {
      return JSON.parse(text);
    } catch (e) {
      // A build that sends a long answer in one line has it cut off: keep the whole entries before the cut.
      const cut = text.lastIndexOf('},{');
      if (cut > 0) {
        try {
          return JSON.parse(text.slice(0, cut + 1) + ']}');
        } catch (e2) {
          // fall through
        }
      }
      run.errors.push(`${profile.name}: bad JSON from ${command}: ${text.slice(0, 200)}`);
      return {};
    }
  };
  h.state = () => h.ask('report');
  // Seconds into the recorded song of that length now playing (null: none is).
  h.songPlace = length => page.evaluate(length => {
    const on = [...window.soundingElements].filter(e => !e.paused && !e.ended && Math.abs(e.duration - length) < 0.1);
    return on.length === 0 ? null : on[0].currentTime;
  }, length);
  h.texts = () => h.ask('texts');
  h.inventory = () => h.ask('inventory');
  h.look = (dx, dy) => h.ask(`look ${dx} ${dy}`);

  // Every line the screen shows, for looking a word up.
  h.allText = async () => {
    const t = await h.texts();
    return [...(t.hud || []), ...(t.acquired || []), ...(t.floating || []), t.banner || '', t.status || '', ...(t.written || [])].join(' | ');
  };

  h.canvas = () =>
    page.evaluate(() => {
      const r = document.querySelector('canvas').getBoundingClientRect();
      return { left: r.left, top: r.top, width: r.width, height: r.height };
    });

  h.buttons = async () => {
    const answer = await h.ask('buttons');
    const box = await h.canvas();
    const sx = box.width / (answer.width || box.width);
    const sy = box.height / (answer.height || box.height);
    return (answer.buttons || []).map(b => ({
      ...b,
      cx: box.left + (b.rect[0] + b.rect[2] / 2) * sx,
      cy: box.top + (b.rect[1] + b.rect[3] / 2) * sy,
      screen: { width: answer.width, height: answer.height },
    }));
  };

  function matches(b, label, row) {
    const labelOk = label instanceof RegExp ? label.test(b.label) : b.label === label;
    const rowOk = !row || (row instanceof RegExp ? row.test(b.row || '') : (b.row || '').includes(row));
    return labelOk && rowOk;
  }

  h.find = async (label, row) => (await h.buttons()).filter(b => matches(b, label, row));

  // A real press where the button is drawn: a click on PC, a tap on a touch screen. A button scrolled out of its
  // list is first scrolled to with the mouse wheel (the game's own wheel step). False when there is none to press.
  // With look, only scrolled to and left unpressed, disabled or not (for a picture of what is around it).
  h.press = async (label, row, { quiet, look } = {}) => {
    // The bag scrolls about a row (30 points) a wheel step, so a row far down a long list takes many steps.
    let missing = 0;
    let scrolled = false;
    for (let attempt = 0; attempt < 80; attempt++) {
      const all = await h.find(label, row);
      // Not drawn yet (a page just opened, a tab just changed): look again for a few seconds.
      if (all.length === 0 && missing++ < 8) {
        await page.waitForTimeout(400);
        continue;
      }
      const shown = all.find(b => b.shown && (b.enabled || look));
      if (shown && look) return true;
      if (shown && scrolled) {
        // Just scrolled to: pressed only once it stands still where it was drawn (a wheel step the game had not taken
        // yet would move it from under the pointer, and the press would land on the row next to it).
        await h.frames();
        const again = (await h.find(label, row)).find(b => b.shown && b.enabled);
        if (!again || Math.abs(again.cy - shown.cy) > 1 || Math.abs(again.cx - shown.cx) > 1) continue;
      }
      if (shown) {
        await h.tapAt(shown.cx, shown.cy);
        // The game takes the press in its next frame and draws what it opened in the one after: wait for those
        // frames (a busy machine draws slowly), then as long as before.
        await h.frames();
        await page.waitForTimeout(450);
        return true;
      }
      const hidden = all.find(b => !b.shown);
      if (!hidden) break;
      // Scroll toward it with the wheel over its own list (Ui.Drawn.Pane), else over the middle of the screen in its
      // column: below the middle, down. A phone on its side (740x360) has the skill's detail list in the lower half
      // only, and a wheel at the screen's middle missed it (the [확산의 결정 끼우기] failure, 2026-12-02).
      const box = await h.canvas();
      const pane = hidden.pane && hidden.pane[2] > 0 && hidden.pane[3] > 0 ? hidden.pane : null;
      const sx = box.width / (hidden.screen.width || box.width), sy = box.height / (hidden.screen.height || box.height);
      const middle = pane ? box.top + (pane[1] + pane[3] / 2) * sy : box.top + box.height / 2;
      const x = pane ? box.left + Math.min(Math.max(hidden.cx, (pane[0] + 2) * sx + box.left), (pane[0] + pane[2] - 2) * sx + box.left) : hidden.cx;
      await page.mouse.move(x, middle);
      // Far off, several steps at once, half the way at most (a phone's skill list has the class buttons 4000 pixels
      // down, past what 80 single steps reach: the knightclass failure, 2026-12-29).
      const steps = Math.max(1, Math.min(10, Math.floor(Math.abs(hidden.cy - middle) / 120)));
      for (let step = 0; step < steps; step++) {
        await page.mouse.wheel(0, hidden.cy > middle ? 200 : -200);
        if (step < steps - 1) await h.frames(2);
      }
      scrolled = true;
      await h.frames();
      await page.waitForTimeout(150);
    }
    if (!quiet) run.errors.push(`${profile.name}: no button "${label}"${row ? ` in row "${row}"` : ''} to press`);
    return false;
  };

  // A few of the browser's frames: the game runs one frame in each, so input given before has been taken and drawn.
  h.frames = (count = 3) =>
    page.evaluate(
      n =>
        new Promise(done => {
          const step = left => (left <= 0 ? done() : requestAnimationFrame(() => step(left - 1)));
          step(n);
        }),
      count,
    );

  h.tapAt = async (x, y) => {
    if (game.touch) {
      await page.touchscreen.tap(x, y);
    } else {
      await page.mouse.move(x, y);
      await page.mouse.down();
      await page.waitForTimeout(60);
      await page.mouse.up();
    }
  };

  h.shot = async (name, caption) => {
    const file = path.join(run.out, `${profile.name}-${name}.png`);
    await page.screenshot({ path: file });
    run.note(`- 사진 ${caption}: \`${path.basename(file)}\``);
  };

  // Waits until the test passes on the game's report (polled), up to the time given.
  h.until = async (test, ms = 8000, ask = h.state) => {
    const deadline = Date.now() + ms;
    let last = {};
    while (Date.now() < deadline) {
      last = await ask();
      if (test(last)) return last;
      await page.waitForTimeout(400);
    }
    return null;
  };

  // A new character has no class (picked in the game's skills page, 2026-11-09); the checks that are not about
  // picking start it with a warrior and a fire mage, as the menu used to. Null leaves it with none.
  h.startSolo = async (name = 'playtest', keep = false, classes = 'warrior,fire_mage') => {
    await h.send(`solo ${name}${keep ? ' keep' : ''}`);
    const playing = !!(await h.until(s => s.playing, 25000));
    if (playing && !keep && classes) {
      await h.send(`classes ${classes}`);
      await page.waitForTimeout(400);
    }
    return playing;
  };

  // Typing into one of the game's fields (known to the probe by its name, TitleDraw.Field): a real tap on it, what was
  // in it rubbed out, then the keys.
  h.typeInto = async (field, text) => {
    const f = (await h.find(field))[0];
    if (!f) {
      run.errors.push(`${profile.name}: no field "${field}" to type into`);
      return false;
    }
    await h.tapAt(f.cx, f.cy);
    // In a web build on a PC the field hands the keys to a text box of the page in the game's next frame (WebText.cs).
    await h.frames();
    await page.waitForTimeout(200);
    await page.keyboard.press('End');
    for (let i = 0; i < 26; i++) await page.keyboard.press('Backspace');
    await page.keyboard.type(text, { delay: 30 });
    await page.waitForTimeout(200);
    return true;
  };

  // The title's report (Docs/TitleRework.md, T3): page, flow, character and world picked, the lists' rows.
  h.title = async () => (await h.state()).title || {};

  // From any page of the title back to its first screen ([뒤로] until [게임 시작] shows).
  h.toTitle = async () => {
    for (let i = 0; i < 6 && (await h.find('게임 시작')).length === 0; i++) {
      if (!(await h.press('뒤로', null, { quiet: true }))) await page.waitForTimeout(400);
    }
  };

  // Through the title as a person goes (T3): [게임 시작] → the character of that name in the list, or a new one made
  // ([새 캐릭터], the name typed on a PC; a phone keeps the name offered) → the world of that name, the one picked, the
  // first in the list, or a new one ([새 월드] → [만들기]). Stops on the world list, [혼자 하기] not pressed yet.
  // Returns the title's report there.
  h.toWorldList = async ({ name = null, world = null, newCharacter = false, newWorld = false } = {}) => {
    await h.toTitle();
    await h.press('게임 시작');
    let t = (await h.until(r => r.title && r.title.page === 'characters', 5000)) || {};
    const characters = ((t.title || {}).characters || []).map(r => r.split('|')[0]).filter(n => n);
    const pick = name ? (characters.includes(name) ? name : null) : characters[0];
    if (pick && !newCharacter) await h.press(pick);
    else {
      await h.press('새 캐릭터');
      await h.until(r => r.title && r.title.page === 'makecharacter', 5000);
      if (name && !game.touch) await h.typeInto('이름 칸', name);
      await h.press('만들기');
    }
    t = (await h.until(r => r.title && r.title.page === 'worlds', 5000)) || {};
    const title = t.title || {};
    const worlds = (title.worlds || []).map(r => r.split('|')[0]).filter(n => n);
    if (!newWorld && world && worlds.includes(world)) {
      if (title.world !== world) await h.press(world);
    } else if (!newWorld && !world && (title.world || worlds.length > 0)) {
      if (!title.world) await h.press(worlds[0]);
    } else {
      await h.press('새 월드');
      await h.until(r => r.title && r.title.page === 'makeworld', 5000);
      if (world && !game.touch) await h.typeInto('월드 이름 칸', world);
      await h.press('만들기');
      await h.until(r => r.title && r.title.page === 'worlds', 5000);
    }
    return h.title();
  };

  // The same, then [혼자 하기] pressed for real; true once playing. One helper for every check that starts through the
  // menu (the start used to be [게임 시작] → [혼자 하기] with the names in two fields).
  h.startThroughMenu = async (options = {}) => {
    await h.toWorldList(options);
    await h.press('혼자 하기');
    return !!(await h.until(r => r.playing, 30000));
  };

  // A thing dragged from (x, y) to where target() says once the drag is going (the bag's drag strip shows only then):
  // the mouse held and moved on PC; on a touch screen a finger resting rest ms first (a finger moved up or down at once
  // scrolls the list instead, Docs/UiRework.md 가방 칸과 끌어 놓기). during(), if given, runs mid-drag over the target
  // (a picture, the report). Gives what target() gave, or null with no target.
  h.dragTo = async (x, y, target, { rest = 400, during } = {}) => {
    const cdp = game.touch ? await game.context.newCDPSession(page) : null;
    const move = async (mx, my) => {
      if (cdp) await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: mx, y: my }] });
      else await page.mouse.move(mx, my);
      await page.waitForTimeout(40);
    };
    if (cdp) await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y }] });
    else {
      await page.mouse.move(x, y);
      await page.mouse.down();
    }
    await h.frames();
    await page.waitForTimeout(game.touch ? rest : 60);
    // A first step sideways past the start distance, then the target looked up while held.
    await move(x + 6, y + 2);
    await move(x + 14, y + 4);
    await h.frames();
    const to = await target();
    if (to) {
      for (let i = 1; i <= 8; i++) await move(x + 14 + ((to.cx - x - 14) * i) / 8, y + 4 + ((to.cy - y - 4) * i) / 8);
      await h.frames();
      if (during) await during();
    }
    if (cdp) await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    else await page.mouse.up();
    await h.frames();
    await page.waitForTimeout(400);
    return to || null;
  };

  // A finger on the screen at (x, y) moved by (dx, dy) over a second, through the DevTools protocol.
  h.drag = async (x, y, dx, dy, hold = 800) => {
    const cdp = await game.context.newCDPSession(page);
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y }] });
    for (let i = 1; i <= 10; i++) {
      await cdp.send('Input.dispatchTouchEvent', { type: 'touchMove', touchPoints: [{ x: x + (dx * i) / 10, y: y + (dy * i) / 10 }] });
      await page.waitForTimeout(80);
    }
    await page.waitForTimeout(hold);
    await cdp.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
    await page.waitForTimeout(200);
  };

  return h;
}

// Waits (up to 45 minutes) until the page says it is the given commit (version.txt).
function contains(later, sha) {
  const { execSync } = require('child_process');
  const cwd = require('path').join(__dirname, '..', '..');
  // A later deploy by another session is a commit this clone has not fetched yet (2026-11-29: the wait went on for
  // ever): fetched first, then asked.
  try {
    execSync(`git cat-file -e ${later}^{commit}`, { cwd, stdio: 'ignore' });
  } catch (e) {
    try {
      execSync('git fetch -q origin main', { cwd, stdio: 'ignore', timeout: 60000 });
    } catch (f) {
      // Offline: asked as it is.
    }
  }
  try {
    execSync(`git merge-base --is-ancestor ${sha} ${later}`, { cwd, stdio: 'ignore' });
    return true;
  } catch (e) {
    return false;
  }
}

async function waitForCommit(url, sha) {
  const deadline = Date.now() + 45 * 60 * 1000;
  for (;;) {
    let deployed = '';
    try {
      deployed = (await (await fetch(url + 'version.txt?' + Date.now())).text()).trim();
    } catch (e) {
      deployed = '';
    }
    if (deployed === sha) return deployed;
    // A later deploy carries it too (a push of docs or tools after it deploys again): the page's commit has it as an
    // ancestor in this clone.
    if (/^[0-9a-f]{40}$/.test(deployed) && contains(deployed, sha)) return deployed;
    if (Date.now() > deadline) throw new Error(`the page is still ${deployed || 'unknown'}, not ${sha}`);
    console.log(`waiting for ${sha.slice(0, 7)} (the page is ${deployed.slice(0, 7) || 'unknown'})`);
    await new Promise(r => setTimeout(r, 30000));
  }
}

async function deployedCommit(url) {
  try {
    return (await (await fetch(url + 'version.txt?' + Date.now())).text()).trim();
  } catch (e) {
    return '';
  }
}

const LaunchArgs = ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'];

module.exports = { createRun, Profiles, open, waitForCommit, deployedCommit, LaunchArgs };
