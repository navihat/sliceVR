using System;
using System.IO;
using UnityEngine;

namespace SliceVR.VRInputProbe
{
    [RequireComponent(typeof(InputProbeRecorder))]
    public sealed class VRInputProbeScreen : MonoBehaviour
    {
        private static readonly string[] Modes = { "@+C", "@+B", "@+A", "@+D", "iOS", "Khác" };
        private static readonly string[] Labels =
        {
            "Joystick — Đẩy LÊN", "Joystick — Đẩy XUỐNG", "Joystick — Đẩy TRÁI", "Joystick — Đẩy PHẢI",
            "Cò trên mặt trước", "Cò dưới mặt trước", "Nút A", "Nút B", "Nút C", "Nút D"
        };
        private static readonly Color Ink = new Color32(232, 241, 252, 255);
        private static readonly Color Muted = new Color32(168, 188, 210, 255);
        private static readonly Color Panel = new Color32(22, 35, 53, 255);
        private static readonly Color Button = new Color32(40, 60, 84, 255);
        private static readonly Color Focus = new Color32(26, 94, 145, 255);
        private static readonly Color Green = new Color32(17, 119, 84, 255);
        private static readonly Color Alert = new Color32(158, 56, 65, 255);
        private static readonly Color Cyan = new Color32(100, 219, 255, 255);
        private static readonly Rect Monitor = new Rect(576, 135, 684, 193);

        private InputProbeRecorder _recorder;
        private ProbeSessionReport Report => _recorder.Report;
        private ProbeFileStorage _storage;
        private GUIStyle _text;
        private string _notice = "Chọn chế độ và chạm một dòng. Giữ nút thật 1–2 giây rồi chốt.";
        private bool _history;
        private string[] _files = Array.Empty<string>();
        private string[] _descriptions = Array.Empty<string>();
        private int _selectedFile = -1;
        private string _preview = "";
        private bool _confirmReset;
        private bool _confirmDelete;
        private float _previewOffset;
        private int _firstFile;
        private int _logOffset;
        private Vector2 _press;
        private Vector2 _pointer;
        private bool _tracking;
        private bool _tap;
        private bool _dragged;
        private float _dragY;

        private void Awake()
        {
            _recorder = GetComponent<InputProbeRecorder>();
            _storage = new ProbeFileStorage();
            RefreshHistory();
        }

        private static Matrix4x4 Layout()
        {
            Rect safe = Screen.safeArea;
            float scale = Mathf.Min(safe.width / 1280f, safe.height / 720f);
            Vector3 origin = new Vector3(safe.center.x - 640 * scale, Screen.height - safe.center.y - 360 * scale);
            return Matrix4x4.TRS(origin, Quaternion.identity, new Vector3(scale, scale, 1));
        }

        private static Vector2 ToPanel(Vector2 point)
        {
            return Layout().inverse.MultiplyPoint3x4(new Vector3(point.x, Screen.height - point.y));
        }

        internal static bool InMouseTestArea(Vector2 point) => Monitor.Contains(ToPanel(point));

        // Read clicks once per frame, including when Legacy IMGUI input is disabled.
        private void LateUpdate()
        {
            var input = _recorder.Pointer;
            _pointer = ToPanel(input.position);
            if (input.down)
            {
                _press = _pointer;
                _tracking = true;
                _dragged = false;
                _dragY = _press.y;
            }
            if (input.scroll != 0) Scroll(_pointer, input.scroll > 0 ? -1 : 1);
            if (!_tracking) return;
            if ((_pointer - _press).sqrMagnitude > 144) _dragged = true;
            if (_dragged && Mathf.Abs(_pointer.y - _dragY) > 22)
            {
                Scroll(_press, _pointer.y < _dragY ? 1 : -1);
                _dragY = _pointer.y;
            }
            if (input.up && !_dragged) _tap = true;
            if (input.up || !input.pressed) _tracking = false;
        }

        private void Scroll(Vector2 position, int direction)
        {
            if (!_history && position.x > 570 && position.y > 330)
                _logOffset += direction * 3;
            if (_history && position.x < 560)
                _firstFile += direction;
            if (_history && position.x >= 560)
                _previewOffset += direction * 48;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || _recorder.Report == null) return;
            if (_text == null)
            {
                _text = new GUIStyle(GUI.skin.label)
                {
                    padding = new RectOffset(), clipping = TextClipping.Clip, richText = false, wordWrap = false
                };
            }
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Layout();
            try
            {
                DrawHeader();
                if (_history) DrawHistory();
                else DrawCapture();
                Text(new Rect(20, 694, 1240, 25), _notice, 17, Cyan);
            }
            catch (InvalidOperationException error)
            {
                _notice = error.Message;
            }
            catch (Exception error)
            {
                _notice = $"Không thực hiện được thao tác. Kiểm tra bộ nhớ và quyền truy cập ({error.GetType().Name}).";
                Debug.LogException(error);
            }
            finally
            {
                GUI.matrix = previous;
                _tap = false;
            }
        }

        private static void Fill(Rect rect, Color color)
        {
            Color original = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = original;
        }

        private void Text(Rect rect, string message, int size, Color color, bool center = false, bool bold = false)
        {
            _text.fontSize = size;
            _text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            _text.normal.textColor = color;
            _text.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            GUI.Label(rect, message, _text);
        }

        private bool Hit(Rect rect, string title, Color color, int size = 18)
        {
            Fill(rect, _tracking && rect.Contains(_pointer) ? Focus : color);
            if (title.Length > 0) Text(rect, title, size, Ink, true, true);
            if (!_tap || !rect.Contains(_press) || !rect.Contains(_pointer)) return false;
            _tap = false;
            return true;
        }

        private void DrawHeader()
        {
            Text(new Rect(20, 5, 217, 33), "VR PARK  /  Y1", 25, Cyan, false, true);
            Text(new Rect(237, 5, 1023, 33),
                $"{Report.platform}    ·    {Report.deviceModel}    ·    Input  {Report.activeInputHandling}", 20, Ink);
            Text(new Rect(20, 38, 542, 27), "Legacy    " + string.Join(", ", Report.legacyJoystickNames), 17, Muted);
            Text(new Rect(576, 38, 684, 27), "New    " + string.Join(", ", Report.newInputDevices), 17, Muted);

            for (int i = 0; i < Modes.Length; i++)
            {
                string mode = ((ModeTag)i).ToString();
                if (Hit(new Rect(20 + i * 91, 74, 85, 48), Modes[i], Report.modeTag == mode ? Focus : Button, 21))
                {
                    Report.modeTag = mode;
                    _notice = "Chế độ phiên hiện tại · " + mode;
                }
            }
            if (Hit(new Rect(576, 74, 318, 48), "[1]  ĐO & GHI 10 NÚT", _history ? Panel : Focus))
                _history = false;
            if (Hit(new Rect(902, 74, 358, 48), $"[2]  LỊCH SỬ ĐÃ LƯU ({_files.Length})", _history ? Focus : Panel))
            {
                _history = true;
                _confirmReset = false;
                RefreshHistory();
                _notice = "Chọn một phiên để xem bảng Markdown.";
            }
        }

        private void DrawCapture()
        {
            for (int i = 0; i < Labels.Length; i++)
            {
                bool selected = _recorder.Selected == i;
                bool active = selected && _recorder.Draft != null;
                SlotCaptureRecord row = active ? _recorder.Draft.Row : Report.slots[i];
                float y = 135 + i * 40;
                if (Hit(new Rect(20, y, 540, 37), "", selected ? Focus : Panel))
                {
                    _recorder.BeginSlot(i);
                    _confirmReset = false;
                    _notice = $"Đang đo {Labels[i]} · Giữ 1–2 giây, nhả nút rồi chốt dòng.";
                }

                Color dot = Muted;
                if (active) dot = new Color32(255, 208, 86, 255);
                else if (row.status == "Captured") dot = new Color32(80, 231, 166, 255);
                else if (row.status != "NotTested") dot = new Color32(255, 112, 121, 255);
                Text(new Rect(32, y, 24, 37), "●", 19, dot);
                Text(new Rect(58, y, 243, 37), Labels[i], 18, Ink);
                Text(new Rect(305, y, 250, 37), Summary(row, active), 16, active ? dot : Ink);
            }

            bool measuring = _recorder.Draft != null;
            if (Hit(new Rect(20, 542, 319, 45), measuring ? "CHỐT DÒNG" : "BẮT ĐẦU ĐO DÒNG NÀY", Green))
            {
                if (measuring) Finish(SlotStatus.Captured);
                else _recorder.BeginSlot(_recorder.Selected);
            }
            if (Hit(new Rect(346, 542, 214, 45), "ĐO LẠI DÒNG", Button))
                _recorder.BeginSlot(_recorder.Selected);
            if (Hit(new Rect(20, 593, 265, 44), "KHÔNG NHẬN", Button)) Finish(SlotStatus.NoSignal);
            if (Hit(new Rect(292, 593, 268, 44), "OS CHẶN", Button)) Finish(SlotStatus.OSIntercepted);

            DrawLive();
            DrawLog();
            if (Hit(new Rect(20, 646, 375, 46), "LƯU PHIÊN (.JSON + .CSV)", Green))
            {
                _recorder.SaveCurrentSession(out string json, out _);
                RefreshHistory();
                _notice = "Đã lưu · VRInputLogs/" + Path.GetFileNameWithoutExtension(json) + " (.json + .csv)";
            }
            if (Hit(new Rect(403, 646, 423, 46), "COPY BẢNG MARKDOWN (CLIPBOARD)", Focus))
            {
                if (measuring) _notice = "Chốt dòng đang đo trước khi sao chép.";
                else Copy(ProbeReportFormatter.ToMarkdownSummary(Report));
            }
            if (Hit(new Rect(834, 646, 426, 46), _confirmReset ? "XÁC NHẬN ĐẶT LẠI" : "PHIÊN MỚI (RESET 10 DÒNG)",
                    _confirmReset ? Alert : Button))
            {
                if (_confirmReset)
                {
                    _recorder.ResetSession();
                    _logOffset = 0;
                    _notice = "Đã mở phiên mới. Chọn chế độ tay cầm.";
                }
                else _notice = "Nhấn lại để xóa dữ liệu phiên hiện tại.";
                _confirmReset = !_confirmReset;
            }
        }

        private static string Summary(SlotCaptureRecord row, bool active)
        {
            if (row.status == "NoSignal") return "Không nhận";
            if (row.status == "OSIntercepted") return "OS chặn";
            if (row.rawLegacyKeyCodes.Count > 0) return string.Join(" + ", row.rawLegacyKeyCodes);
            if (row.newInputControls.Count > 0) return row.newInputControls[0];
            if (row.volumeDelta != 0) return $"Âm lượng {row.volumeDelta:+0;-0}";
            if (row.mouseMoveNoTouch) return "Di chuột";
            if (row.axisPeakH != 0 || row.axisPeakV != 0) return $"H {row.axisPeakH:F2}   V {row.axisPeakV:F2}";
            if (row.extraAxisPeaks.Length > 0) return row.extraAxisPeaks;
            return active ? "Đang đo…" : row.status == "Captured" ? "Đã chốt" : "—";
        }

        private void Finish(SlotStatus status)
        {
            if (_recorder.Draft == null) _recorder.BeginSlot(_recorder.Selected);
            _recorder.FinishSlot(status);
            _notice = $"Đã ghi · {status}. Dòng kế tiếp · {Labels[_recorder.Selected]}";
            _confirmReset = false;
        }

        private void DrawLive()
        {
            Fill(Monitor, Panel);
            var legacy = _recorder.Legacy;
            var v = legacy.Values;
            Text(new Rect(592, 141, 430, 30), "TÍN HIỆU TRỰC TIẾP", 19, Cyan, false, true);
            Text(new Rect(1024, 141, 220, 30), $"Giữ    {_recorder.HoldMs} ms", 20, Ink, false, true);
            LiveLine(0, "Legacy ↓", legacy.LastDown + "     Đang giữ    " + string.Join(", ", legacy.Holding));
            LiveLine(1, "H / V", $"{v[0]:F2}    /    {v[1]:F2}          Mũi tên    {(legacy.ArrowHeld ? "Có" : "—")}");
            LiveLine(2, "Trục 3–8", $"{v[2]:F2}    {v[3]:F2}    {v[4]:F2}    {v[5]:F2}    {v[6]:F2}    {v[7]:F2}");
            LiveLine(3, "New", string.Join(", ", _recorder.NewInput.Active));
            string moving = Time.unscaledTime - _recorder.LastMouseMove < 0.5f ? "Có" : "—";
            LiveLine(4, "Âm lượng", $"{_recorder.LastVolumeDelta:+0;-0;0}            Chuột không chạm    {moving}");
            var draft = _recorder.Draft?.Row;
            LiveLine(5, "Dòng đo", draft == null ? "Chạm một dòng để đo" :
                $"{draft.pressEventCount} lần nhấn   ·   Dài nhất {draft.maxHoldDurationMs} ms" +
                (draft.dualKeyDetected ? "   ·   Mã kép" : "") + (draft.icadeSuspected ? "   ·   iCade?" : ""));
        }

        private void LiveLine(int line, string name, string value)
        {
            float y = 172 + line * 25;
            Text(new Rect(592, y, 122, 25), name, 17, Muted);
            Text(new Rect(715, y, 532, 25), value, 17, Ink);
        }

        private void DrawLog()
        {
            Fill(new Rect(576, 337, 684, 300), Panel);
            Text(new Rect(592, 341, 320, 36), $"NHẬT KÝ    {_recorder.EventCount}/100", 18, Cyan, false, true);
            if (Hit(new Rect(916, 341, 82, 36), "Mới", Button, 16)) _logOffset = 0;
            if (Hit(new Rect(1004, 341, 54, 36), "▲", Button)) _logOffset -= 12;
            if (Hit(new Rect(1064, 341, 54, 36), "▼", Button)) _logOffset += 12;
            if (Hit(new Rect(1124, 341, 124, 36), "Xóa log", Button, 16)) _recorder.ClearLog();
            _logOffset = Mathf.Clamp(_logOffset, 0, Mathf.Max(0, _recorder.EventCount - 12));
            for (int i = 0; i < 12 && i + _logOffset < _recorder.EventCount; i++)
            {
                var entry = _recorder.RecentEvent(i + _logOffset);
                float y = 380 + i * 21;
                Text(new Rect(592, y, 81, 21), $"{entry.elapsedSec:F3}", 15, Muted);
                Text(new Rect(673, y, 578, 21), $"{entry.source}   {entry.eventType}   {entry.detail}", 16, Ink);
            }
        }

        private void RefreshHistory()
        {
            _selectedFile = -1;
            _firstFile = 0;
            _preview = "";
            _confirmDelete = false;
            try
            {
                _files = _storage.ListSavedJsonFiles();
                _descriptions = new string[_files.Length];
            }
            catch (Exception)
            {
                _notice = "Không đọc được thư mục VRInputLogs.";
            }
        }

        private string Describe(int index)
        {
            if (_descriptions[index] != null) return _descriptions[index];
            try
            {
                var report = _storage.LoadSession(_files[index]);
                int count = Array.FindAll(report.slots, s => s.status != "NotTested").Length;
                return _descriptions[index] = $"{report.modeTag}     ·     {count}/10 dòng đã ghi";
            }
            catch (Exception)
            {
                return _descriptions[index] = "Không đọc được phiên này.";
            }
        }

        private void DrawHistory()
        {
            if (_files.Length == 0) Text(new Rect(20, 155, 540, 44), "Chưa có phiên đã lưu.", 20, Muted);
            _firstFile = Mathf.Clamp(_firstFile, 0, Mathf.Max(0, _files.Length - 7));
            for (int i = _firstFile; i < Math.Min(_files.Length, _firstFile + 7); i++)
            {
                float y = 135 + (i - _firstFile) * 71;
                if (Hit(new Rect(20, y, 540, 66), "", i == _selectedFile ? Focus : Panel))
                {
                    _selectedFile = i;
                    _previewOffset = 0;
                    _confirmDelete = false;
                    _preview = "";
                    try { _preview = ProbeReportFormatter.ToMarkdownSummary(_storage.LoadSession(_files[i])); }
                    catch (Exception) { _notice = "Không mở được phiên đã chọn."; }
                }
                Text(new Rect(32, y + 3, 515, 30), Path.GetFileName(_files[i]), 15, Ink);
                Text(new Rect(32, y + 31, 515, 30), Describe(i), 17, Muted);
            }
            if (Hit(new Rect(20, 646, 265, 46), "▲  Mới hơn", Button)) _firstFile -= 7;
            if (Hit(new Rect(292, 646, 268, 46), "▼  Cũ hơn", Button)) _firstFile += 7;

            Fill(new Rect(576, 135, 684, 497), Panel);
            var view = new Rect(591, 145, 654, 477);
            var style = new GUIStyle(_text)
            {
                wordWrap = true, fontSize = 17, alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal
            };
            style.normal.textColor = Ink;
            float height = style.CalcHeight(new GUIContent(_preview), view.width);
            _previewOffset = Mathf.Clamp(_previewOffset, 0, Mathf.Max(0, height - view.height));
            GUI.BeginGroup(view);
            GUI.Label(new Rect(0, -_previewOffset, view.width, height), _preview, style);
            GUI.EndGroup();
            if (Hit(new Rect(576, 646, 82, 46), "▲", Button)) _previewOffset -= 170;
            if (Hit(new Rect(665, 646, 82, 46), "▼", Button)) _previewOffset += 170;
            if (_selectedFile < 0) return;
            if (Hit(new Rect(754, 646, 282, 46), "COPY CLIPBOARD", Focus) && _preview.Length > 0) Copy(_preview);
            if (Hit(new Rect(1043, 646, 217, 46), _confirmDelete ? "XÁC NHẬN XÓA" : "XÓA PHIÊN", Alert))
            {
                if (_confirmDelete)
                {
                    _storage.DeleteSession(_files[_selectedFile]);
                    RefreshHistory();
                    _notice = "Đã xóa cả JSON và CSV.";
                }
                else
                {
                    _confirmDelete = true;
                    _notice = "Nhấn lại để xóa phiên đã chọn.";
                }
            }
        }

        private void Copy(string markdown)
        {
            GUIUtility.systemCopyBuffer = markdown;
            _notice = "Đã sao chép bảng Markdown vào clipboard.";
        }
    }
}
