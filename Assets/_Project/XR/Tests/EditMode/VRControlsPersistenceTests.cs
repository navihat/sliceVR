using NUnit.Framework;
using UnityEngine;

namespace SliceVR.XR.Tests
{
    public class VRControlsPersistenceTests
    {
        private string _backup;
        private const string Key = "VRControls_Editor_Profile_v1";

        [SetUp]
        public void Backup()
        {
            _backup = PlayerPrefs.HasKey(Key) ? PlayerPrefs.GetString(Key) : null;
            PlayerPrefs.DeleteKey(Key);
        }

        [TearDown]
        public void Restore()
        {
            if (_backup == null) PlayerPrefs.DeleteKey(Key);
            else PlayerPrefs.SetString(Key, _backup);
            PlayerPrefs.Save();
        }

        [Test]
        public void PreservesRecenterAndBindingKeyAcrossVersionOneRoundTrip()
        {
            PlayerPrefs.SetString(Key, "{\"schemaVersion\":1,\"tabControlName\":\"button5\"," +
                "\"selectControlName\":\"trigger\",\"extraBindings\":[\"button7\"]}");
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var profile));
            Assert.AreEqual("button7", profile.GetBinding(VRControlActionId.Recenter));
            VRControlsPersistence.Save(profile);
            StringAssert.Contains("\"extraBindings\":[\"button7\"]", PlayerPrefs.GetString(Key));
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var saved));
            Assert.AreEqual("button7", saved.GetBinding(VRControlActionId.Recenter));
        }

        [Test]
        public void OldProfilePreservesBindingsAndAcceptsNewRecenterAfterReload()
        {
            PlayerPrefs.SetString(Key, "{\"schemaVersion\":1,\"tabControlName\":\"button2\"," +
                "\"selectControlName\":\"trigger\",\"extraBindings\":[],\"deadzone\":0.21}");
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var draft));
            Assert.IsEmpty(draft.GetBinding(VRControlActionId.Recenter));
            draft.AssignBindingWithAutoSwap(VRControlActionId.Recenter, "trigger");
            Assert.AreEqual("trigger", draft.selectControlName);
            draft.AssignBindingWithAutoSwap(VRControlActionId.Recenter, "button4");
            VRControlsPersistence.Save(draft);
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var saved));
            Assert.AreEqual("button4", saved.GetBinding(VRControlActionId.Recenter));
            Assert.AreEqual("button2", saved.tabControlName);
            Assert.AreEqual("trigger", saved.selectControlName);
            Assert.AreEqual(.21f, saved.deadzone);
        }

        [Test]
        public void SaveLoadAndClearEverySetting()
        {
            var profile = new VRControlsProfile
            {
                tabControlName = "button2", selectControlName = "button4",
                swapXY = false, invertH = true, invertV = false, deadzone = 0.29f,
                rotationMode = RotationMode.SnapTurn, rotationSpeed = 126, smoothAcceleration = 9,
                snapAngleDegrees = 45, snapRepeatSeconds = 0.9f, pulseBridgeSeconds = 0.47f
            };
            VRControlsPersistence.Save(profile);
            Assert.IsTrue(PlayerPrefs.HasKey(Key));
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var loaded));
            Assert.AreEqual(JsonUtility.ToJson(profile), JsonUtility.ToJson(loaded));
            VRControlsPersistence.Clear();
            Assert.IsFalse(VRControlsPersistence.HasSavedProfile());
            Assert.IsFalse(VRControlsPersistence.TryLoad(out _));
        }

        [TestCase("not-json")]
        [TestCase("{")]
        [TestCase("{}")]
        [TestCase("{\"schemaVersion\":9,\"tabControlName\":\"button5\",\"selectControlName\":\"trigger\"}")]
        [TestCase("{\"schemaVersion\":1,\"tabControlName\":\"trigger\",\"selectControlName\":\"trigger\"}")]
        public void CorruptOrIncompatibleProfileIsDiscarded(string json)
        {
            PlayerPrefs.SetString(Key, json);
            Assert.IsFalse(VRControlsPersistence.TryLoad(out _));
            Assert.IsFalse(PlayerPrefs.HasKey(Key));
        }

        [Test]
        public void MissingOptionalFieldsUseDefaultsAndUnsafeValuesAreClamped()
        {
            PlayerPrefs.SetString(Key, "{\"schemaVersion\":1,\"tabControlName\":\"a\",\"selectControlName\":\"b\"," +
                "\"rotationSpeed\":300,\"deadzone\":0,\"smoothAcceleration\":1,\"pulseBridgeSeconds\":2}");
            Assert.IsTrue(VRControlsPersistence.TryLoad(out var loaded));
            Assert.AreEqual(240, loaded.rotationSpeed);
            Assert.AreEqual(0.05f, loaded.deadzone);
            Assert.AreEqual(2, loaded.smoothAcceleration);
            Assert.AreEqual(0.60f, loaded.pulseBridgeSeconds);
            Assert.AreEqual(30, loaded.snapAngleDegrees);
            Assert.AreEqual(0.45f, loaded.snapRepeatSeconds);
        }
    }
}
