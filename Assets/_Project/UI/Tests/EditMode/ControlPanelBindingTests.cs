using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public sealed class ControlPanelBindingTests
    {
        private ControlPanelController _panel;
        private SlicePlot2DPanel _plot;
        private GazeButton _axis;

        [SetUp]
        public void CreatePanel()
        {
            _panel = new GameObject("Control panel").AddComponent<ControlPanelController>();
            _plot = new GameObject("Plot").AddComponent<SlicePlot2DPanel>();
            _plot.transform.SetParent(_panel.transform);
            _axis = new GameObject("Axis Y").AddComponent<GazeButton>();
            _axis.transform.SetParent(_panel.transform);
            var settings = new SerializedObject(_panel);
            settings.FindProperty("_slicePlotPanel").objectReferenceValue = _plot;
            settings.FindProperty("_axisYButton").objectReferenceValue = _axis;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void DestroyPanel() => Object.DestroyImmediate(_panel.gameObject);

        private void StartPanel(bool allowMock)
        {
            var settings = new SerializedObject(_panel);
            settings.FindProperty("_allowMockBackend").boolValue = allowMock;
            settings.ApplyModifiedPropertiesWithoutUndo();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(ControlPanelController).GetMethod("Awake", flags).Invoke(_panel, null);
            typeof(ControlPanelController).GetMethod("Start", flags).Invoke(_panel, null);
        }

        [Test]
        public void MissingBackendBlocksGraphInputAndHidesSamplePlot()
        {
            StartPanel(false);
            Assert.IsFalse(_plot.gameObject.activeSelf);
            Assert.IsFalse(_axis.IsInteractable);
            _axis.OnGazeSelect();
            _panel.CycleAxis();
            _panel.OnSliceStepped(1);
            Assert.AreEqual(SliceAxisType.X, _panel.State.SliceAxis);
            Assert.AreEqual(0f, _panel.State.SliceValue);
        }

        [Test]
        public void LateBindingUnlocksGazeAndSynchronizesTheSelectedAxis()
        {
            StartPanel(false);
            var backend = new MockLabBackend();
            _panel.BindBackend(backend);
            Assert.IsTrue(_plot.gameObject.activeSelf);
            Assert.IsTrue(_axis.IsInteractable);
            _axis.OnGazeSelect();
            _panel.OnSliceStepped(1);
            var data = backend.GetCurrentSlicePlot();
            Assert.AreEqual(SliceAxisType.Y, data.Axis);
            Assert.AreEqual(.25f, data.SliceValue);
        }

        [Test]
        public void StandaloneUiStillAllowsSampleData()
        {
            StartPanel(true);
            _axis.OnGazeSelect();
            Assert.AreEqual(SliceAxisType.Y, _panel.State.SliceAxis);
            Assert.IsTrue(_plot.gameObject.activeSelf);
        }

        [Test]
        public void SettingsPanel_TogglesBetweenMainControlsAndSettings()
        {
            var mainView = new GameObject("MainControlsView");
            mainView.transform.SetParent(_panel.transform);
            var settingsView = new GameObject("SettingsPanel");
            settingsView.transform.SetParent(_panel.transform);

            var settings = new SerializedObject(_panel);
            settings.FindProperty("_mainControlsView").objectReferenceValue = mainView;
            settings.FindProperty("_settingsPanelRoot").objectReferenceValue = settingsView;
            settings.ApplyModifiedPropertiesWithoutUndo();

            StartPanel(true);
            Assert.IsFalse(_panel.IsSettingsOpen);
            Assert.IsTrue(mainView.activeSelf);
            Assert.IsFalse(settingsView.activeSelf);

            _panel.ToggleSettingsPanel();
            Assert.IsTrue(_panel.IsSettingsOpen);
            Assert.IsTrue(mainView.activeSelf);
            Assert.IsTrue(settingsView.activeSelf);

            _panel.SetSettingsOpen(false);
            Assert.IsFalse(_panel.IsSettingsOpen);
            Assert.IsTrue(mainView.activeSelf);
            Assert.IsFalse(settingsView.activeSelf);
        }
    }
}
