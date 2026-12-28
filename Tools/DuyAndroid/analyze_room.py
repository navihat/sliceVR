"""Analyze a Room trace. Time arguments refer to the Unity session clock."""
import argparse
import csv
import json
import math
import sys
from pathlib import Path
from statistics import median


def complete_lines(stream):
    # RoomTrace luôn kết thúc mẫu bằng xuống dòng. Khi kéo tệp đang ghi,
    # byte cuối có thể nằm giữa một tọa độ, kể cả cột cuối.
    for line in stream:
        if line.endswith(("\n", "\r")):
            yield line
        else:
            print("Bỏ qua dòng cuối chưa ghi xong.", file=sys.stderr)


def point(row, prefix=""):
    return tuple(float(row[prefix + axis]) for axis in "xyz")


def box_cm(row):
    # Đến 0.2.6 mọi lượt đều đặt hộp ở 1,90 m.
    value = float(row.get("box_cm", 190))
    if not 80 <= value <= 190:
        raise ValueError("Khoảng cách đặt hộp không hợp lệ.")
    return value


def viewed_side(row):
    x, y, z = point(row)
    z -= box_cm(row) / 100
    fx, fy, fz = point(row, "f")
    if math.hypot(x, z) < .5 or (-x*fx + (.08-y)*fy - z*fz) <= .8*math.hypot(x, .08-y, z):
        return None
    if abs(x) > abs(z):
        return "right" if x > 0 else "left"
    return "back" if z > 0 else "front"


def analyze(rows, axis=None, marks=None):
    if (not rows or any(not math.isfinite(float(r["time"])) for r in rows)
            or any(float(b["time"]) <= float(a["time"]) for a, b in zip(rows, rows[1:]))):
        raise ValueError("Cần thời gian tăng nghiêm ngặt.")
    live = [r for r in rows if r["state"] == "Live" and r["valid"] == "1"]
    if len(live) < 2:
        raise ValueError("Chưa đủ mẫu Live.")
    begin = rows.index(live[0])
    run = rows[begin:]
    n_loss = 0
    loss = 0.
    recovery = []
    lost_at = None
    for a, b in zip(run, run[1:]):
        if a["state"] != "Live" or a["valid"] != "1":
            if lost_at is None:
                n_loss += 1
                lost_at = float(a["time"])
            loss += float(b["time"]) - float(a["time"])
            if b["state"] == "Live" and b["valid"] == "1":
                recovery.append(float(b["time"]) - lost_at)
                lost_at = None
    tail_lost = run[-1]["state"] != "Live" or run[-1]["valid"] != "1"
    if tail_lost and lost_at is None:
        n_loss += 1
    elapsed = float(run[-1]["time"]) - float(run[0]["time"])
    frames = [int(r["frame_ns"]) for r in live]
    camera_dt = [(b-a)*1e-9 for a, b in zip(frames, frames[1:]) if b > a]
    report = dict(seconds=elapsed, losses=n_loss, lost_percent=100*loss/elapsed,
                  recovered_s=recovery, still_lost=tail_lost,
                  camera_median_hz=1/median(camera_dt) if camera_dt else None)
    placements = {box_cm(row) for row in live}
    report["placements_cm"] = sorted(placements)
    # Tiến độ xem trong khoảng được chọn vẫn có nghĩa qua gián đoạn. Không nối góc.
    sides = {viewed_side(row) for row in live} - {None}
    report["viewed_sides"] = sorted(sides)
    if len(placements) != 1:
        report["invalid_geometry"] = "Đã đổi khoảng cách đặt hộp. Tách lượt theo box_cm trước khi tính góc."
        return report
    center_z = next(iter(placements)) / 100
    if n_loss or len({r["epoch"] for r in live}) != 1:
        report["invalid_geometry"] = "Mất mốc hoặc đổi gốc. Tách lượt trước khi đánh giá."
        return report
    if not camera_dt or any(b < a for a, b in zip(frames, frames[1:])) or min(frames) <= 0:
        raise ValueError("Thời gian camera không hợp lệ.")
    if any(float(b["time"])-float(a["time"]) > .3 for a, b in zip(live, live[1:])):
        report["invalid_geometry"] = "Đứt mẫu quá 300 ms."
        return report
    last_camera_update = float(live[0]["time"])
    for i, row in enumerate(live):
        now = float(row["time"])
        if (i and frames[i] - frames[i-1] > 300000000) or now - last_camera_update > .30001:
            report["invalid_geometry"] = "Camera thiếu khung mới quá 300 ms."
            return report
        if i and frames[i] != frames[i-1]:
            last_camera_update = now
        q = point(row, "q") + (float(row["qw"]),)
        if not (.95 <= math.hypot(*q)**2 <= 1.05 and .99 <= math.hypot(*point(row, "f")) <= 1.01):
            raise ValueError("Hướng camera hoặc trục nhìn không hợp lệ.")
    for prefix in ("raw_", ""):
        positions = [point(r, prefix) for r in live]
        if not all(math.isfinite(v) for p in positions for v in p):
            raise ValueError("Tọa độ không hữu hạn.")
        report[prefix + "fde_cm"] = 100*math.dist(positions[0], positions[-1])
        report[prefix + "max_excursion_cm"] = 100*max(math.dist(positions[0], p) for p in positions)
        report[prefix + "span_cm"] = {name: 100*(max(values)-min(values))
                                      for name, values in zip("xyz", zip(*positions))}
        if axis:
            if (not marks or len(marks) != 5 or not all(math.isfinite(t) for t in marks)
                    or any(b <= a for a, b in zip(marks, marks[1:]))):
                raise ValueError("R2 cần 5 mốc thời gian tăng dần.")
            indices = [min(range(len(live)), key=lambda i: abs(float(live[i]["time"])-t)) for t in marks]
            if len(set(indices)) < 5 or any(abs(float(live[i]["time"])-t) > .1 for i, t in zip(indices, marks)):
                raise ValueError("Mốc nằm ngoài lượt.")
            errors = []
            for i, target in zip(indices, (0, .3, .6, .3, 0)):
                diff = [x-y for x, y in zip(positions[i], positions[indices[0]])]
                along = diff.pop("xyz".index(axis))
                errors.append(dict(error_cm=100*math.hypot(along-target, *diff),
                                   cross_cm=100*math.hypot(*diff), ratio=along/target if target else None))
            report[prefix + "marks"] = errors
    bearings = []
    min_radius = math.inf
    rear = False
    facing = 0
    for row, (x, y, z) in zip(live, positions):
        radius = math.hypot(x, z-center_z)
        min_radius = min(min_radius, radius)
        bearings.append(math.atan2(x, center_z-z))
        fx, fy, fz = point(row, "f")
        distance = math.hypot(radius, .08-y)
        if (-x*fx+(.08-y)*fy+(center_z-z)*fz) > .8*distance:
            facing += 1
        if z > center_z and abs(x) < .5*radius and (-x*fx+(center_z-z)*fz) > .8*radius:
            rear = True
    steps = [math.remainder(b-a, math.tau) for a, b in zip(bearings, bearings[1:])]
    degrees = math.degrees(sum(steps))
    first, last = (point(r, "q") + (float(r["qw"]),) for r in (live[0], live[-1]))
    dot = sum(a*b for a, b in zip(first, last))/(math.hypot(*first)*math.hypot(*last))
    report.update(return_angle_deg=math.degrees(2*math.acos(min(1., abs(dot)))),
                  facing_box_percent=100*facing/len(live),
                  winding_deg=degrees, min_radius_m=min_radius, viewed_rear=rear,
                  orbit=abs(degrees) >= 350 and rear and min_radius >= .5
                  and len(sides) == 4 and max(map(abs, steps)) < math.pi/4)
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("csv", type=Path)
    parser.add_argument("--start", type=float, default=0.)
    parser.add_argument("--end", type=float, default=math.inf)
    parser.add_argument("--axis", choices="xyz")
    parser.add_argument("--marks", type=float, nargs=5)
    args = parser.parse_args()
    try:
        with args.csv.open(encoding="utf-8-sig", newline="") as stream:
            selected = [r for r in csv.DictReader(complete_lines(stream))
                        if args.start <= float(r["time"]) <= args.end]
        result = analyze(selected, args.axis, args.marks)
    except ValueError as error:
        parser.error(str(error))
    print(json.dumps(result, indent=2, ensure_ascii=False))
