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
import subprocess
import sys
import time

PACKAGE = "com.prayto.smoketest"
ON_DEVICE = f"/storage/emulated/0/Android/data/{PACKAGE}/files/smoketest"
ACTIVITY = "com.unity3d.player.UnityPlayerGameActivity"
EVERY = 5


class Windows:
    def __init__(self, game, out, minutes, words):
        self.out = out
        # No graphics card on the test computer: WARP is Direct3D drawn by the processor, so everything is really drawn.
        self.game = subprocess.Popen([
            str(game), "-smoketest", str(out / "test"), "-smoketest-minutes", str(minutes),
            "-logFile", str(out / "player.log"), "-force-driver-type-warp",
            "-screen-fullscreen", "0", "-screen-width", "960", "-screen-height", "540", *words.split()])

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
    def __init__(self, game, out, minutes, words):
        self.out = out
        # The test's length is the build's own (SmokeTest.StartIfAsked).
        self.adb("install", "-r", "-g", str(game), check=True, timeout=600)
        self.adb("shell", "rm", "-rf", ON_DEVICE)
        self.adb("logcat", "-G", "16M")
        self.adb("logcat", "-c")
        self.log = open(out / "player.log", "wb")
        self.logcat = subprocess.Popen(["adb", "logcat", "-v", "time"], stdout=self.log)
        # Unity reads its command line from the start's "unity" extra.
        self.adb("shell", f"am start -W -n {PACKAGE}/{ACTIVITY}" + (f" -e unity '{words}'" if words else ""), check=True)
        self.began = time.monotonic()
        self.answered = False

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
        return found != "none" or time.monotonic() - self.began < 30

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
        self.logcat.terminate()
        self.logcat.wait(30)
        self.log.close()
        return None


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("platform", choices=["windows", "android"])
    parser.add_argument("game", type=pathlib.Path)
    parser.add_argument("out", type=pathlib.Path)
    parser.add_argument("--minutes", type=float, default=40, help="how long the test may take for its steps")
    parser.add_argument("--most", type=float, default=55, help="minutes until it is ended")
    parser.add_argument("--still", type=float, default=5, help="minutes without a new step until it is ended")
    parser.add_argument("--unity", default="", help="more words for the game's command line, as in --unity=-force-vulkan")
    asked = parser.parse_args()
    out = asked.out.resolve()
    out.mkdir(parents=True, exist_ok=True)
    game = asked.game.resolve(strict=True)

    began = moved = time.monotonic()
    run = (Windows if asked.platform == "windows" else Android)(game, out, asked.minutes, asked.unity)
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
        "platform": asked.platform, "ending": ending, "code": code, "seconds": round(time.monotonic() - began)}))
    print(f"ending: {ending}, exit code {code}")


if __name__ == "__main__":
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8")
    main()
