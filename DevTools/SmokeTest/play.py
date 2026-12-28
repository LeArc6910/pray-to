#!/usr/bin/env python3
"""Starts a built game's run test (Client/SmokeTest.cs), waits for it and gathers what it left (Docs/Playtest.md, 실행 시험).

    play.py windows <pray-to.exe> <out>     on a Windows computer
    play.py android <test.apk> <out>        on the one device or emulator adb sees

In <out>: test/ (progress.txt, result.json, pictures/), player.log (the game's own, or the device's) and play.json (how
it ended). It ends the game itself when that stands still for --still minutes or runs past --most, and says so: a game
that froze is a result. Always exits 0 once it has a result to read; summarize.py is what judges.
"""
import argparse
import json
import pathlib
import re
import struct
import subprocess
import sys
import tempfile
import time

PACKAGE = "com.prayto.smoketest"
ON_DEVICE = f"/storage/emulated/0/Android/data/{PACKAGE}/files/smoketest"
EVERY = 5


# "sevl; wfe", the two instructions Unity's engine waits a moment with when two threads want the same lock.
SHORT_WAIT = struct.pack("<2I", 0xD50320BF, 0xD503205F)
NOTHING = struct.pack("<2I", 0xD503201F, 0xD503201F)


def without_short_waits(library):
    """The ARM64 library with its short waits doing nothing, and how many there were. Only its code is looked at."""
    made, count = bytearray(library), 0
    if library[:5] != b"\x7fELF\x02":
        raise RuntimeError("not a 64-bit ELF library")
    headers, = struct.unpack_from("<Q", library, 32)
    size, number = struct.unpack_from("<2H", library, 54)
    for i in range(number):
        kind, flags, start, _, _, length = struct.unpack_from("<2I4Q", library, headers + i * size)
        if kind != 1 or not flags & 1:
            continue
        at = library.find(SHORT_WAIT, start, start + length)
        while at >= 0:
            if at % 4 == 0:
                made[at:at + len(NOTHING)] = NOTHING
                count += 1
            at = library.find(SHORT_WAIT, at + 1, start + length)
    return bytes(made), count


class Windows:
    def __init__(self, game, out, minutes):
        self.out = out
        # No graphics card on the test computer: WARP is Direct3D drawn by the processor, so everything is really drawn.
        self.game = subprocess.Popen([
            str(game), "-smoketest", str(out / "test"), "-smoketest-minutes", str(minutes),
            "-logFile", str(out / "player.log"), "-force-driver-type-warp",
            "-screen-fullscreen", "0", "-screen-width", "960", "-screen-height", "540"])

    def running(self):
        return self.game.poll() is None

    def progress(self):
        path = self.out / "test" / "progress.txt"
        return path.read_bytes() if path.exists() else b""

    def stop(self):
        self.game.kill()
        self.game.wait(30)

    def gather(self):
        return self.game.poll()


class Android:
    def __init__(self, game, out, minutes):
        self.out = out
        # The test's length is the build's own (SmokeTest.StartIfAsked).
        self.adb("install", "-r", "-g", str(game), check=True, timeout=600)
        if self.adb("shell", "getprop", "ro.product.cpu.abi").strip() == "x86_64":
            self.suit_translation()
        self.adb("logcat", "-G", "16M")
        self.settle()
        self.restarts = 0
        self.begin()

    def settle(self):
        """Waits until the device is done starting. It says it has started well before that, and while it still changes
        its own settings it makes the app on screen anew, on which Unity ends the game."""
        self.adb("shell", "am", "wait-for-broadcast-idle", timeout=180)
        began, same, config = time.monotonic(), 0, None
        while same < 6 and time.monotonic() - began < 180:
            time.sleep(EVERY)
            now = self.adb("shell", "am", "get-config")
            same = same + 1 if now == config else 0
            config = now
        print(f"the device came to rest, {time.monotonic() - began:.0f} s", flush=True)

    def begin(self):
        self.adb("shell", "rm", "-rf", ON_DEVICE)
        self.adb("logcat", "-c")
        self.log = open(self.out / "player.log", "wb")
        self.logcat = subprocess.Popen(["adb", "logcat", "-v", "time"], stdout=self.log)
        self.adb("shell", "monkey", "-p", PACKAGE, "-c", "android.intent.category.LAUNCHER", "1", check=True)
        self.began = time.monotonic()
        self.answered = False

    def made_anew(self):
        """Whether the device ended the game by making its screen anew just after the start (settle)."""
        if self.restarts >= 2 or time.monotonic() - self.began > 180:
            return False
        said = (self.out / "player.log").read_bytes()
        return re.search(rb"finishDrawing of relaunch: Window\{[^}]*" + re.escape(PACKAGE.encode()), said) is not None

    def begin_again(self):
        self.restarts += 1
        print(f"the device made the game's screen anew and that ended it: started again ({self.restarts})", flush=True)
        self.end_log()
        (self.out / "player.log").rename(self.out / f"start-{self.restarts}.log")
        self.settle()
        self.begin()

    def suit_translation(self):
        """An x86 emulator runs the ARM game by translation, which does not know the instruction sevl: the game dies
        (SIGILL, "Undefined instruction 0xd50320bf") whenever two threads happen to meet at a lock, at the start or an
        hour in. The installed copy of the engine gets its short waits taken out; they only ever saved power. Needs adb
        root, which emulators give."""
        apk = re.search(r"package:(\S+/)base\.apk", self.adb("shell", "pm", "path", PACKAGE, check=True)).group(1)
        engine, passing = apk + "lib/arm64/libunity.so", "/data/local/tmp/libunity.so"
        with tempfile.TemporaryDirectory() as folder:
            here = pathlib.Path(folder) / "libunity.so"
            self.adb("pull", engine, str(here), check=True, timeout=300)
            made, count = without_short_waits(here.read_bytes())
            here.write_bytes(made)
            self.adb("push", str(here), passing, check=True, timeout=300)
        # Written into the file that is there, which keeps its owner and label.
        self.adb("shell", f"cat {passing} > {engine} && rm {passing}", check=True, timeout=300)
        if self.adb("shell", f"stat -c %s {engine}").strip() != str(len(made)):
            raise RuntimeError("the engine's file could not be written")
        print(f"took {count} short waits out of the engine for the emulator", flush=True)

    def answer_warning(self):
        """Unity asks before it starts on a device it does not know, as an emulator is: "Your device does not match the
        hardware requirements of this application", ABORT or CONTINUE. Taps CONTINUE."""
        screen = self.adb("exec-out", "uiautomator", "dump", "/dev/tty")
        for node in re.findall(r"<node [^>]*>", screen):
            at = re.search(r'bounds="\[(\d+),(\d+)\]\[(\d+),(\d+)\]"', node)
            if at and f'package="{PACKAGE}"' in node and re.search(r'text="continue"', node, re.I):
                left, top, right, bottom = map(int, at.groups())
                self.adb("shell", "input", "tap", str((left + right) // 2), str((top + bottom) // 2))
                print("answered the device warning with CONTINUE", flush=True)
                self.answered = True

    @staticmethod
    def adb(*words, check=False, timeout=60):
        try:
            done = subprocess.run(["adb", *words], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, timeout=timeout)
        except subprocess.TimeoutExpired:
            if check:
                raise
            return ""
        text = done.stdout.decode("utf-8", "replace")
        if check and done.returncode != 0:
            raise RuntimeError(f"adb {' '.join(words[:2])}: {text.strip()}")
        return text

    def running(self):
        # An answer that never came is not an app that is gone.
        found = self.adb("shell", f"pidof {PACKAGE} || echo none").strip()
        if found != "none" or time.monotonic() - self.began < 30:
            return True
        if not self.made_anew():
            return False
        self.begin_again()
        return True

    def progress(self):
        found = self.adb("shell", f"cat {ON_DEVICE}/progress.txt 2> /dev/null").encode()
        if not found and not self.answered:
            self.answer_warning()
        return found

    def stop(self):
        with open(self.out / "still.png", "wb") as picture:
            subprocess.run(["adb", "exec-out", "screencap", "-p"], stdout=picture, timeout=60, check=False)
        self.adb("shell", "am", "force-stop", PACKAGE)

    def gather(self):
        self.adb("pull", ON_DEVICE, str(self.out / "test"), timeout=300)
        time.sleep(2)
        self.end_log()
        return None

    def end_log(self):
        self.logcat.terminate()
        self.logcat.wait(30)
        self.log.close()


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("platform", choices=["windows", "android"])
    parser.add_argument("game", type=pathlib.Path)
    parser.add_argument("out", type=pathlib.Path)
    parser.add_argument("--minutes", type=float, default=40, help="how long the test may take for its steps (Windows; an Android build has its own)")
    parser.add_argument("--most", type=float, default=55, help="minutes until it is ended")
    parser.add_argument("--still", type=float, default=5, help="minutes without a new step until it is ended")
    asked = parser.parse_args()
    out = asked.out.resolve()
    out.mkdir(parents=True, exist_ok=True)
    game = asked.game.resolve(strict=True)

    run = (Windows if asked.platform == "windows" else Android)(game, out, asked.minutes)
    began = moved = time.monotonic()
    ending, seen = "ended", b""
    while run.running():
        time.sleep(EVERY)
        now, progress = time.monotonic(), run.progress()
        if progress != seen:
            fresh = progress[len(seen):] if progress.startswith(seen) else progress
            print(fresh.decode("utf-8", "replace"), end="", flush=True)
            seen, moved = progress, now
        if now - moved > asked.still * 60:
            ending = "still"
        elif now - began > asked.most * 60:
            ending = "long"
        if ending != "ended":
            run.stop()
            break
    code = run.gather()
    (out / "play.json").write_text(json.dumps({
        "platform": asked.platform, "ending": ending, "code": code, "seconds": round(time.monotonic() - began),
        "restarts": getattr(run, "restarts", 0)}))
    print(f"ending: {ending}, exit code {code}")


if __name__ == "__main__":
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8")
    main()
