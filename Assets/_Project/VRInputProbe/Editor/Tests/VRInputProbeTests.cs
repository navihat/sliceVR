using System;
using System.Globalization;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace SliceVR.VRInputProbe.Tests
{
    public class VRInputProbeTests
    {
        [TestCase(KeyCode.Joystick1Button0, KeyCode.JoystickButton0)]
        [TestCase(KeyCode.Joystick3Button5, KeyCode.JoystickButton5)]
        [TestCase(KeyCode.Joystick8Button19, KeyCode.JoystickButton19)]
        [TestCase(KeyCode.JoystickButton19, KeyCode.JoystickButton19)]
        [TestCase(KeyCode.Return, KeyCode.Return)]
        [TestCase(KeyCode.Escape, KeyCode.Escape)]
        [TestCase(KeyCode.Mouse0, KeyCode.Mouse0)]
        public void NormalizeJoystickKeyCode(KeyCode input, KeyCode expected)
        {
            Assert.That(ProbeClassifiers.NormalizeJoystickKeyCode(input), Is.EqualTo(expected));
        }

        [TestCase(0f, 0, false, false, false, "None")]
        [TestCase(250f, 1, false, false, false, "Held_Continuous")]
        [TestCase(900f, 2, false, false, false, "Held_Continuous")]
        [TestCase(80f, 1, false, false, false, "Pulse_Only")]
        [TestCase(249f, 2, false, false, false, "Pulse_Only")]
        [TestCase(500f, 3, false, false, false, "Pulse_Only")]
        [TestCase(500f, 0, true, true, true, "Volume_Intercepted")]
        [TestCase(500f, 1, false, true, true, "Mouse_Cursor_Move")]
        [TestCase(500f, 1, false, true, false, "Back_Escape")]
        public void ClassifyHoldBehavior(float ms, int count, bool volume, bool back, bool mouse, string expected)
        {
            Assert.That(ProbeClassifiers.ClassifyHoldBehavior(ms, count, volume, back, mouse), Is.EqualTo(expected));
        }

        [TestCase(true, true, false, "Analog")]
        [TestCase(false, true, false, "Digital_0_1")]
        [TestCase(false, true, true, "Arrow_DPad")]
        [TestCase(false, false, true, "Arrow_DPad")]
        [TestCase(false, false, false, "None")]
        public void ClassifyAxisType(bool analog, bool peak, bool arrow, string expected)
        {
            Assert.That(ProbeClassifiers.ClassifyAxisType(analog, peak, arrow), Is.EqualTo(expected));
        }

        [Test]
        public void TouchDelayAndUiAreExcludedFromMouseCapture()
        {
            Assert.IsTrue(ProbeClassifiers.SuppressMouse(0, false, false, 0));
            Assert.IsTrue(ProbeClassifiers.SuppressMouse(0.149f, false, false, 0));
            Assert.IsFalse(ProbeClassifiers.SuppressMouse(0.15f, false, false, 0));
            Assert.IsTrue(ProbeClassifiers.SuppressMouse(1f, true, false, 0));
            Assert.IsTrue(ProbeClassifiers.SuppressMouse(1f, false, true, 0));
            Assert.IsTrue(ProbeClassifiers.SuppressMouse(1f, false, false, 1));
            Assert.IsFalse(ProbeClassifiers.IsMouseMoveNoTouch(0.2f, 13f));
            Assert.IsFalse(ProbeClassifiers.IsMouseMoveNoTouch(0.21f, 12f));
            Assert.IsTrue(ProbeClassifiers.IsMouseMoveNoTouch(0.21f, 13f));
        }

        [Test]
        public void ICadeAlphabetExcludesUnrelatedKeys()
        {
            foreach (char letter in "WEXZAQDCYTHRUFJNIMKPOGLV")
                Assert.IsTrue(ProbeClassifiers.IsICadeKey((KeyCode)char.ToLowerInvariant(letter)));
            Assert.IsFalse(ProbeClassifiers.IsICadeKey(KeyCode.B));
            Assert.IsFalse(ProbeClassifiers.IsICadeKey(KeyCode.S));
            Assert.IsFalse(ProbeClassifiers.IsICadeKey(KeyCode.Return));
        }

        [TestCase("../A:*? B-1_é", "A_B-1_")]
        [TestCase("12345678901234567890123456789", "123456789012345678901234")]
        [TestCase(null, "Unknown")]
        public void SafeTokens(string input, string expected)
        {
            Assert.AreEqual(expected, ProbeClassifiers.SanitizeFileToken(input));
        }

        [TestCase(0.060f, true)]
        [TestCase(0.061f, false)]
        public void DualKeyUsesDistinctNormalizedKeys(float seconds, bool dual)
        {
            var draft = new SlotMeasurement(PhysicalSlotId.Trigger_Top, 0);
            draft.LegacyDown(KeyCode.JoystickButton0, 0);
            draft.LegacyDown(KeyCode.Joystick2Button0, 0);
            draft.NewButtonDown("/Gamepad/buttonSouth", 1, KeyCode.None, 0);
            Assert.IsFalse(draft.Row.dualKeyDetected);
            Assert.AreEqual(1, draft.Row.pressEventCount);
            draft.LegacyDown(KeyCode.Return, seconds);
            draft.Hold(0, 1.42f);
            var row = draft.Finish(SlotStatus.Captured);
            Assert.AreEqual(dual, row.dualKeyDetected);
            Assert.AreEqual(1420, row.maxHoldDurationMs);
            Assert.AreEqual("Held_Continuous", row.holdBehavior);
            Assert.AreEqual(2, row.pressEventCount);
            CollectionAssert.Contains(row.rawLegacyKeyCodes, "Joystick2Button0");
            CollectionAssert.AreEqual(new[] { "JoystickButton0", "Return" }, row.normalizedKeyCodes);
        }

        [TestCase(0.05f, "None")]
        [TestCase(-0.051f, "Analog")]
        [TestCase(0.949f, "Analog")]
        [TestCase(-0.95f, "Digital_0_1")]
        public void AxisThresholds(float value, string expected)
        {
            var draft = new SlotMeasurement(PhysicalSlotId.Joystick_Up, 0);
            draft.Axis(1, value);
            Assert.AreEqual(expected, draft.Finish(SlotStatus.Captured).axisType);
        }

        [Test]
        public void SignedPeaksAndRepeatedPulsesAreRetained()
        {
            var draft = new SlotMeasurement(PhysicalSlotId.Joystick_Left, 1);
            draft.Axis(0, -1);
            draft.Axis(0, 0.5f);
            draft.Axis(7, -0.7f);
            for (int i = 0; i < 3; i++) draft.LegacyDown(KeyCode.W, 1 + i * 0.2f);
            draft.Hold(0, 2);
            draft.Hold(1, 1.08f);
            var row = draft.Finish(SlotStatus.Captured);
            Assert.AreEqual("Analog", row.axisType);
            Assert.AreEqual(-1, row.axisPeakH);
            Assert.AreEqual("Axis8=-0.70", row.extraAxisPeaks);
            Assert.AreEqual(3, row.pressEventCount);
            Assert.AreEqual(80, row.maxHoldDurationMs);
            Assert.AreEqual("Pulse_Only", row.holdBehavior);
            Assert.IsTrue(row.icadeSuspected);
            Assert.IsFalse(row.dualKeyDetected);
        }

        [Test]
        public void NewOnlySignalAndNetZeroVolumeAreRecognized()
        {
            var draft = new SlotMeasurement(PhysicalSlotId.Btn_B, 0);
            draft.NewButtonDown("/Keyboard/escape", 1, KeyCode.Escape, 0);
            draft.NewControl("/Keyboard/escape", 1);
            var row = draft.Finish(SlotStatus.Captured);
            Assert.AreEqual("Back_Escape", row.holdBehavior);
            Assert.AreEqual(1, row.newInputControls.Count);
            Assert.AreEqual(1, row.pressEventCount);
            draft.Volume(1);
            draft.Volume(-1);
            row = draft.Finish(SlotStatus.OSIntercepted);
            Assert.AreEqual(0, row.volumeDelta);
            Assert.AreEqual("Volume_Intercepted", row.holdBehavior);
            Assert.AreEqual("OSIntercepted", row.status);
        }

        [Test]
        public void NewOnlyDualKeyAndPeakAreVisibleWhileMeasuring()
        {
            var draft = new SlotMeasurement(PhysicalSlotId.Trigger_Bottom, 1);
            draft.NewButtonDown("/Gamepad/buttonSouth", 1, KeyCode.None, 1);
            draft.NewButtonDown("/Keyboard/enter", 1, KeyCode.Return, 1.05f);
            draft.NewControl("/Gamepad/leftStick/x", 0.35f);
            draft.NewControl("/Gamepad/leftStick/x", -0.75f);
            draft.NewControl("/Gamepad/leftStick/x", 0.45f);
            Assert.IsTrue(draft.Row.dualKeyDetected);
            Assert.AreEqual(2, draft.Row.pressEventCount);
            Assert.AreEqual(3, draft.Row.newInputControls.Count);
            Assert.AreEqual("/Gamepad/leftStick/x (-0.75)", draft.Row.newInputControls[2]);
        }

        [Test]
        public void RecorderFreezesRowsAdvancesRetestsAndWrapsLog()
        {
            var go = new GameObject();
            try
            {
                var recorder = go.AddComponent<InputProbeRecorder>();
                recorder.ResetSession();
                recorder.BeginSlot(4);
                recorder.Draft.LegacyDown(KeyCode.Return, 1);
                recorder.FinishSlot(SlotStatus.Captured);
                Assert.AreEqual(5, recorder.Selected);
                recorder.BeginSlot(4);
                Assert.IsEmpty(recorder.Draft.Row.rawLegacyKeyCodes);
                Assert.AreEqual("Captured", recorder.Report.slots[4].status);
                recorder.FinishSlot(SlotStatus.NoSignal);
                Assert.AreEqual("No_Signal", recorder.Report.slots[4].holdBehavior);
                Assert.Throws<InvalidOperationException>(() => recorder.SaveCurrentSession(out _, out _));
                recorder.ClearLog();
                for (int i = 0; i < 110; i++) recorder.Log("New", "DeviceAdded", i.ToString());
                Assert.AreEqual(100, recorder.EventCount);
                Assert.AreEqual("109", recorder.RecentEvent(0).detail);
                Assert.AreEqual("10", recorder.RecentEvent(99).detail);
                recorder.ResetSession();
                Assert.AreEqual(0, recorder.EventCount);
                Assert.IsTrue(Array.TrueForAll(recorder.Report.slots, s => s.status == "NotTested"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static ProbeSessionReport Example()
        {
            var report = new ProbeSessionReport
            {
                sessionId = "test", platform = "Android", deviceModel = "Pixel, \"XL\"",
                osVersion = "Android 13", unityVersion = "6000.6.4f1", activeInputHandling = "Both",
                timestampIso = "2026-12-16T18:05:30+07:00", modeTag = nameof(ModeTag.Mode_C_Vertical),
                legacyJoystickNames = new[] { "VR-PARK" }, newInputDevices = new[] { "Y1 (HID)" },
                rawEvents = new[] { new RawEvent { elapsedSec = 1.25f, source = "New", eventType = "KeyDown", detail = "A" } }
            };
            var row = report.slots[4];
            row.status = "Captured";
            row.rawLegacyKeyCodes.Add("Joystick2Button0");
            row.normalizedKeyCodes.Add("JoystickButton0");
            row.newInputControls.Add("/Y1|pad/buttonSouth (1.00)");
            row.holdBehavior = "Held_Continuous";
            row.maxHoldDurationMs = 1420;
            row.pressEventCount = 1;
            row.axisPeakH = -0.75f;
            row.notes = "đo, \"lại\"";
            return report;
        }

        [Test]
        public void JsonRoundTripPreservesAllMetadataRowsAndEvents()
        {
            var original = Example();
            string json = ProbeReportFormatter.ToJson(original);
            var restored = JsonUtility.FromJson<ProbeSessionReport>(json);
            Assert.AreEqual(10, restored.slots.Length);
            Assert.AreEqual("Trigger_Top", restored.slots[4].slotId);
            Assert.AreEqual("Pixel, \"XL\"", restored.deviceModel);
            Assert.AreEqual("KeyDown", restored.rawEvents[0].eventType);
            Assert.AreEqual(1.25f, restored.rawEvents[0].elapsedSec);
            Assert.AreEqual(json, ProbeReportFormatter.ToJson(restored));
        }

        [Test]
        public void CsvEscapesTextAndKeepsDecimalsInvariant()
        {
            CultureInfo previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
                var report = Example();
                string csv = ProbeReportFormatter.ToCsv(report);
                string[] lines = csv.Split(new[] { "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
                Assert.AreEqual(11, lines.Length);
                Assert.AreEqual(22, lines[0].Split(',').Length);
                StringAssert.StartsWith("SessionId,Platform,DeviceModel,ModeTag,SlotId,Status,", lines[0]);
                StringAssert.Contains("\"Pixel, \"\"XL\"\"\"", lines[5]);
                StringAssert.Contains(",-0.75,0,", lines[5]);
                StringAssert.EndsWith("\"đo, \"\"lại\"\"\"", lines[5]);
                report.slots[1].notes = "a\r\nb";
                StringAssert.Contains("\"a\r\nb\"", ProbeReportFormatter.ToCsv(report));
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }

        [Test]
        public void MarkdownIncludesHeaderTenOrderedSlotsAndEscapedPipes()
        {
            string markdown = ProbeReportFormatter.ToMarkdownSummary(Example());
            foreach (string field in new[] { "Pixel", "Android 13", "Mode_C_Vertical", "Both", "VR-PARK", "Y1\\|pad", "1/10" })
                StringAssert.Contains(field, markdown);
            string[] rows = Array.FindAll(markdown.Split('\n'), line => line.StartsWith("| "));
            Assert.AreEqual(11, rows.Length);
            for (int i = 0; i < 10; i++)
                StringAssert.StartsWith($"| {(PhysicalSlotId)i} |", rows[i + 1]);
        }

        [Test]
        public void StorageWritesUniquePairsListsNewestFirstAndDeletesOnlySelectedPair()
        {
            string root = Path.Combine(Application.temporaryCachePath, "Probe-" + Guid.NewGuid().ToString("N"));
            try
            {
                var storage = new ProbeFileStorage(root);
                var report = Example();
                storage.SaveSessionFiles(report, out string first, out string firstCsv);
                string firstId = report.sessionId;
                report.note = "Phiên thứ hai";
                storage.SaveSessionFiles(report, out string second, out string secondCsv);
                Assert.AreNotEqual(first, second);
                Assert.AreNotEqual(firstCsv, secondCsv);
                Assert.AreEqual(firstId, storage.LoadSession(first).sessionId);
                Assert.AreEqual("", storage.LoadSession(first).note);
                Assert.AreEqual(report.note, storage.LoadSession(second).note);
                Assert.AreEqual(report.sessionId, Path.GetFileNameWithoutExtension(second));
                Assert.AreEqual(ProbeReportFormatter.ToCsv(report), File.ReadAllText(secondCsv));
                CollectionAssert.AreEqual(new[] { second, first }, storage.ListSavedJsonFiles());
                Assert.Throws<ArgumentException>(() => storage.DeleteSession(Path.Combine(root, "..", "outside.json")));
                storage.DeleteSession(first);
                Assert.IsFalse(File.Exists(first) || File.Exists(firstCsv));
                Assert.IsTrue(File.Exists(second) && File.Exists(secondCsv));
                storage.DeleteSession(second);
                Assert.IsEmpty(Directory.GetFiles(root));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }
    }
}
