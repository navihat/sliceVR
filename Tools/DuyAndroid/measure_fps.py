"""Measure presented Main or Room frames from the Android SurfaceFlinger ring buffer."""
import argparse
import csv
import shlex
import subprocess
import time
from pathlib import Path

from analyze_tracking import intervals


def capture(adb, serial, seconds, room=False):
    def shell(command):
        return subprocess.check_output([adb, "-s", serial, "shell", command], timeout=8,
                                       encoding="utf-8", errors="replace").splitlines()

    pkg = "vn.slicevr.duy.room" if room else "vn.slicevr.main.xrtest"
    layers = [name for name in shell("dumpsys SurfaceFlinger --list")
              if pkg in name and "SurfaceView" in name and "BLAST" in name]
    if len(layers) != 1:
        raise RuntimeError(f"Cần {pkg} hiển thị với một SurfaceView BLAST, tìm thấy {len(layers)}.")
    cmd = "dumpsys SurfaceFlinger --latency " + shlex.quote(layers[0])
    frames = {}
    deadline = time.monotonic() + seconds + 8
    while time.monotonic() < deadline:
        values = shell(cmd)
        if not values or not values[0].isdigit():
            raise RuntimeError("Không đọc được chu kỳ màn hình.")
        period = int(values[0])
        batch = {int(row.split()[1]) for row in values[1:] if len(row.split()) == 3}
        batch = {t for t in batch if 0 < t < 2**63-1}
        if batch:
            if not frames:
                batch = {max(batch)}
            elif min(batch) > max(frames):
                raise RuntimeError("Mất đoạn giữa hai lần đọc SurfaceFlinger.")
            last = max(frames, default=0)
            for t in batch:
                if t > last:
                    frames[t] = period
            if max(frames) - min(frames) >= seconds*10**9:
                end = max(frames)
                return [(t, frames[t]) for t in sorted(frames) if t >= end - seconds*10**9]
        time.sleep(.45)
    raise RuntimeError("Không đủ thời lượng, kiểm tra trạng thái màn hình.")


def summarize(samples, seconds, windows):
    end = samples[-1][0]
    for window in range(windows):
        start = end - (windows-window)*seconds*10**9
        rows = [(t, period) for t, period in samples if start < t <= start+seconds*10**9]
        info = intervals([(t-start)*1e-9 for t, _ in rows])
        late = sum(b-a > 1.5*p for (a, p), (b, _) in zip(rows, rows[1:]))
        print(f"{window+1}: {len(rows)/seconds:.2f} FPS, {len(rows)} frames, "
              f"median={info['median_ms']:.2f} P95={info['p95_ms']:.2f} "
              f"P99={info['p99_ms']:.2f} max={info['max_ms']:.2f} ms, "
              f"late={late}, display={sorted({round(1e9/p, 2) for _, p in rows})} Hz")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    parser.add_argument("--serial", required=True)
    parser.add_argument("--room", action="store_true")
    parser.add_argument("--adb", default="adb")
    parser.add_argument("--seconds", type=int, default=30)
    parser.add_argument("--windows", type=int, default=3)
    args = parser.parse_args()
    if args.seconds <= 0 or args.windows <= 0 or args.output.exists():
        parser.error("Cần thời lượng dương và tệp đầu ra mới.")
    data = capture(args.adb, args.serial, args.seconds*args.windows, args.room)
    with args.output.open("x", newline="", encoding="utf-8") as handle:
        writer = csv.writer(handle)
        writer.writerow(("present_ns", "period_ns"))
        writer.writerows(data)
    summarize(data, args.seconds, args.windows)
