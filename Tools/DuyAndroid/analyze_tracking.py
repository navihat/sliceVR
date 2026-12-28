"""Read-only analysis of SliceVR trial folders. Python 3.9+, standard library."""
import argparse
import csv
import json
import math
import statistics as stats
import sys
from pathlib import Path


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as handle:
        yield from csv.DictReader(handle)


def check(condition, why):
    if not condition:
        raise ValueError(why)


def percentile(values, fraction):
    return sorted(values)[math.ceil(len(values) * fraction) - 1]


def diff(series):
    return [b - a for a, b in zip(series, series[1:])]


def unwrap(degrees):
    result = [degrees[0]]
    for angle in degrees[1:]:
        result.append(result[-1] + math.remainder(angle - result[-1], 360.0))
    return result


def regress(t, values):
    center = stats.fmean(t)
    mean = stats.fmean(values)
    x = [v - center for v in t]
    slope = math.fsum(a * (b - mean) for a, b in zip(x, values)) / math.fsum(a*a for a in x)
    return slope, [b - mean - slope*a for a, b in zip(x, values)]


def intervals(t):
    check(len(t) >= 2, "thiếu mẫu")
    dt = diff(t)
    check(min(dt) > 0, "mốc thời gian trùng hoặc giảm")
    return {
        "hz": (len(t) - 1) / (t[-1] - t[0]),
        "median_ms": stats.median(dt)*1000,
        "p95_ms": percentile(dt, .95)*1000,
        "p99_ms": percentile(dt, .99)*1000,
        "max_ms": max(dt)*1000,
    }


def jitter(t, data, name):
    points = [tuple(r[name + "_" + axis] for axis in "xyz") for r in data]
    check(all(abs(math.hypot(*p) - 1) < .001 for p in points), "hướng không hợp lệ")
    yaw = unwrap([math.degrees(math.atan2(x, z)) for x, y, z in points])
    elevation = [math.degrees(math.atan2(y, math.hypot(x, z))) for x, y, z in points]
    # Small-angle residual in the tangent plane around the fixation direction.
    scale = math.cos(math.radians(stats.fmean(elevation)))
    check(scale > .1, "hướng quá gần cực")
    yaw_res = regress(t, yaw)[1]
    el_res = regress(t, elevation)[1]
    residual = [math.hypot(x*scale, y) for x, y in zip(yaw_res, el_res)]
    return {
        "rms_deg": math.sqrt(stats.fmean(x*x for x in residual)),
        "p95_deg": percentile(residual, .95),
        "sd_diff_yaw_deg": stats.pstdev(diff(yaw)),
        "sd_diff_elevation_deg": stats.pstdev(diff(elevation)),
    }


def metrics(data, mode):
    check(all(math.isfinite(v) for r in data for v in r.values()), "mẫu không hữu hạn")
    check(all(r["sensor"] == 1 for r in data), "mất cảm biến")
    check(len({(r["stereo"], r["filter_on"]) for r in data}) == 1, "đổi cấu hình giữa lượt")
    t = [r["t_s"] for r in data]
    result = {"frames": intervals(t), "n": len(t), "seconds": t[-1] - t[0]}
    if mode == "Drift":
        yaw = unwrap([r["yaw_deg"] for r in data])
        slope, residual = regress(t, yaw)
        result.update(endpoint_deg_min=60*(yaw[-1]-yaw[0])/result["seconds"],
                      slope_deg_min=60*slope, max_from_start_deg=max(abs(y-yaw[0]) for y in yaw),
                      peak_residual_deg=max(map(abs, residual)))
    elif mode in ("StationaryJitter", "Jitter"):
        for key in ("raw", "filtered"):
            result[key] = jitter(t, data, key)
        raw = result["raw"]["rms_deg"]
        result["reduction_pct"] = 100*(1-result["filtered"]["rms_deg"]/raw) if raw > 1e-12 else None
    else:
        check(mode == "Timing", "loại phép đo lạ")
    return result


def native(path, events, metadata, duration):
    sync = [float(r["detail"]) for r in events if r["event"] == "android_minus_unity_s"]
    check(len(sync) >= 2, "thiếu đồng bộ đồng hồ")
    times = {11: [], 15: [], 16: []}
    for r in rows(path):
        kind = int(r["type"])
        ts = int(r["timestamp_ns"])
        # Compare only sensors and frames inside the same recording interval.
        rel = ts * 1e-9 - sync[0] - metadata["unityStart"]
        if 0 <= rel <= duration:
            times.setdefault(kind, []).append(ts)
    streams = {}
    for kind, label in ((11, "rotation_vector"), (15, "game_rotation_vector"), (16, "gyro_uncalibrated")):
        values = times[kind]
        stream = streams[label] = {"n": len(values)}
        if len(values) > 1:
            stream.update(intervals([(ts-values[0])*1e-9 for ts in values]))
            stream["coverage"] = (values[-1]-values[0])*1e-9/duration
        else:
            stream["status"] = "thiếu dữ liệu"
    return dict(streams=streams, clock_change_ms=(sync[-1]-sync[0])*1000)


def analyze(summary):
    info, = rows(summary)
    stem = str(summary)[:-len(".summary.csv")]
    mode = info["trial"]
    events_path = Path(stem + ".events.csv")
    meta_path = Path(stem + ".session.json")
    sensor_path = Path(stem + ".sensors.csv")
    events = list(rows(events_path)) if events_path.exists() else []
    for e in events:
        check(e["event"] not in {"recenter", "lost", "native_error"}, e["event"])
    check(info["complete"] == "1", "chưa hoàn tất")
    data = [{k: float(v) for k, v in row.items()} for row in rows(Path(stem + ".csv"))]
    check(len(data) == int(info["samples"]) == int(info["sensor_samples"]), "số mẫu không khớp")
    result = metrics(data, mode)
    check(abs(result["seconds"] - float(info["seconds"])) < .001, "sai thời lượng")
    check(result["seconds"] >= {"Drift": 120, "Timing": 10}.get(mode, 30), "lượt quá ngắn")
    result.update(mode=mode, file=Path(stem).name)
    if events or meta_path.exists() or sensor_path.exists():
        meta = json.loads(meta_path.read_text(encoding="utf-8-sig"))
        check(meta["mode"] == mode, "sai loại phiên")
        check(any(e["event"] == "end" and e["detail"] == "finished" for e in events), "thiếu kết thúc")
        result["session"] = meta
        if sensor_path.exists():
            result.update(native(sensor_path, events, meta, result["seconds"]))
        else:
            check(not any(e["event"] == "sources" for e in events), "thiếu tệp sensor")
    else:
        result["warning"] = "CSV cũ, cần kiểm tra Recenter trong log ngoài"
    return result


def report(folder):
    accepted, rejected = [], []
    for summary in sorted(folder.rglob("*.summary.csv")):
        try:
            check("excluded" not in summary.parts, "đã loại ở lần kiểm tra trước")
            accepted.append(analyze(summary))
        except (OSError, KeyError, ValueError, TypeError, IndexError, csv.Error, ArithmeticError) as err:
            rejected.append({"file": summary.name, "reason": str(err)})
    return {"accepted": accepted, "excluded": rejected}


def table(result):
    print("Lượt | Mẫu | Hz Rig | P95/P99 ms | Đầu-cuối / hồi quy / lệch max (°/phút, °/phút, °) hoặc RMS/P95 gốc và lọc sau khử xu hướng (°)")
    for r in result["accepted"]:
        f = r["frames"]
        details = ""
        if "slope_deg_min" in r:
            details = f"{r['endpoint_deg_min']:+.6f} / {r['slope_deg_min']:+.6f} / {r['max_from_start_deg']:.6f}"
        if "raw" in r:
            details = " / ".join(f"{r[k][m]:.6f}" for m in ("rms_deg", "p95_deg") for k in ("raw", "filtered"))
            if r["reduction_pct"] is not None:
                details += f"  giảm {r['reduction_pct']:.2f}%"
        print(f"{r['file']} | {r['n']} | {f['hz']:.3f} | {f['p95_ms']:.3f}/{f['p99_ms']:.3f} | {details}")
        for name, stream in r.get("streams", {}).items():
            print(f"  {name}: {stream.get('hz',0):.2f} Hz, n={stream['n']}, coverage={stream.get('coverage',0):.2%}")
        if "warning" in r:
            print(" ", r["warning"])
    for r in result["excluded"]:
        print("Loại", r["file"], r["reason"])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--json", action="store_true")
    args = parser.parse_args()
    result = report(args.folder)
    if args.json:
        print(json.dumps(result, ensure_ascii=False, indent=2, allow_nan=False))
    else:
        table(result)
    sys.exit(0 if result["accepted"] else 1)
