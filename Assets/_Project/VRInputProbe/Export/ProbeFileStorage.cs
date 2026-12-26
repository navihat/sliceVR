using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace SliceVR.VRInputProbe
{
    public sealed class ProbeFileStorage
    {
        public static string LogsDirectory => Path.Combine(Application.persistentDataPath, "VRInputLogs");
        private readonly string _directory;

        public ProbeFileStorage(string directory = null)
        {
            _directory = Path.GetFullPath(directory ?? LogsDirectory);
        }

        public void SaveSessionFiles(ProbeSessionReport report, out string jsonPath, out string csvPath)
        {
            if (!Enum.TryParse(report.modeTag, out ModeTag mode) || mode.ToString() != report.modeTag ||
                !Enum.IsDefined(typeof(ModeTag), mode))
                throw new InvalidOperationException("Chọn chế độ tay cầm trước khi lưu.");

            Directory.CreateDirectory(_directory);
            var now = DateTimeOffset.Now;
            string stamp = now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string name = $"{stamp}_{ProbeClassifiers.SanitizeFileToken(report.deviceModel)}_{mode}";
            string previousId = report.sessionId;
            string previousTime = report.timestampIso;

            // Reserve the CSV exclusively. Publish JSON last so History only sees complete pairs.
            for (int suffix = 0; ; suffix++)
            {
                string id = suffix == 0 ? name : $"{name}_{suffix:D3}";
                jsonPath = Path.Combine(_directory, id + ".json");
                csvPath = Path.Combine(_directory, id + ".csv");
                if (File.Exists(jsonPath) || File.Exists(csvPath)) continue;

                string pending = jsonPath + ".tmp";
                FileStream csv;
                try
                {
                    csv = File.Open(csvPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                }
                catch (IOException) when (File.Exists(csvPath))
                {
                    continue;
                }

                try
                {
                    report.sessionId = id;
                    report.timestampIso = now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
                    using (csv)
                    using (var writer = new StreamWriter(csv, new UTF8Encoding(true)))
                        writer.Write(ProbeReportFormatter.ToCsv(report));

                    File.WriteAllText(pending, ProbeReportFormatter.ToJson(report));
                    File.Move(pending, jsonPath);
                    return;
                }
                catch
                {
                    report.sessionId = previousId;
                    report.timestampIso = previousTime;
                    File.Delete(csvPath);
                    File.Delete(pending);
                    throw;
                }
            }
        }

        public string[] ListSavedJsonFiles()
        {
            if (!Directory.Exists(_directory)) return Array.Empty<string>();
            var files = new DirectoryInfo(_directory).GetFiles("*.json");
            Array.Sort(files, (a, b) =>
            {
                int byTime = b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
                return byTime != 0 ? byTime : string.CompareOrdinal(b.Name, a.Name);
            });
            return Array.ConvertAll(files, file => file.FullName);
        }

        private string SessionPath(string path)
        {
            string full = Path.GetFullPath(path);
            if (Path.GetDirectoryName(full) != _directory || Path.GetExtension(full) != ".json")
                throw new ArgumentException("Đường dẫn phiên đo không hợp lệ.");
            return full;
        }

        public ProbeSessionReport LoadSession(string path)
        {
            var report = JsonUtility.FromJson<ProbeSessionReport>(File.ReadAllText(SessionPath(path)));
            if (report == null || report.schemaVersion != 1 || report.slots?.Length != 10 ||
                report.legacyJoystickNames == null || report.newInputDevices == null)
                throw new InvalidDataException("Phiên đo bị hỏng hoặc khác phiên bản.");
            for (int i = 0; i < report.slots.Length; i++)
            {
                SlotCaptureRecord slot = report.slots[i];
                if (slot?.slotId != ((PhysicalSlotId)i).ToString() || slot.rawLegacyKeyCodes == null ||
                    slot.normalizedKeyCodes == null || slot.newInputControls == null)
                    throw new InvalidDataException("Phiên đo bị thiếu dữ liệu nút.");
            }
            return report;
        }

        public void DeleteSession(string path)
        {
            string json = SessionPath(path);
            File.Delete(Path.ChangeExtension(json, ".csv"));
            File.Delete(json);
        }
    }
}
