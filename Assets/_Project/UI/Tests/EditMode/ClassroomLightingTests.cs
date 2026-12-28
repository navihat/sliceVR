using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public class ClassroomLightingTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private ClassroomLightingController _controller;
        private Light _sunLight;
        private Light _windowBounceLight;
        private Light _ceilingFrontLight;
        private Light _ceilingBackLight;
        private Light _tableFocusLight;
        private Transform _curtainPivot;

        [SetUp]
        public void SetUp()
        {
            var root = CreateGameObject("LightingTestRoot");
            _controller = root.AddComponent<ClassroomLightingController>();

            _sunLight = CreateGameObject("SunLight").AddComponent<Light>();
            _windowBounceLight = CreateGameObject("WindowBounce").AddComponent<Light>();
            _ceilingFrontLight = CreateGameObject("CeilingFrontRowLight").AddComponent<Light>();
            _ceilingBackLight = CreateGameObject("CeilingBackRowLight").AddComponent<Light>();
            _tableFocusLight = CreateGameObject("TableFocus").AddComponent<Light>();
            _curtainPivot = CreateGameObject("CurtainDrapePivot").transform;

            _controller.Configure(
                null,
                null,
                _sunLight,
                _windowBounceLight,
                new[] { _ceilingFrontLight, _ceilingBackLight },
                new[] { 3.4f, 2.8f },
                _tableFocusLight,
                null,
                null,
                new[] { _curtainPivot });

            _controller.SetLightingState(ceilingLightsOn: true, curtainsClosed: false, immediate: true);
        }

        [TearDown]
        public void TearDown()
        {
            for (var i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    Object.DestroyImmediate(_createdObjects[i]);
                }
            }

            _createdObjects.Clear();
        }

        [Test]
        public void DefaultState_StartsWithLightsOnAndCurtainsOpen()
        {
            Assert.That(_controller.AreCeilingLightsOn, Is.True);
            Assert.That(_controller.AreCurtainsClosed, Is.False);
            Assert.That(_ceilingFrontLight.enabled, Is.True);
            Assert.That(_ceilingBackLight.enabled, Is.True);
        }

        [Test]
        public void ToggleCeilingLights_UpdatesStateAndDisablesBothCeilingLights()
        {
            Assert.That(_ceilingFrontLight.intensity, Is.EqualTo(3.4f).Within(1e-3f));
            Assert.That(_ceilingBackLight.intensity, Is.EqualTo(2.8f).Within(1e-3f));

            _controller.ToggleCeilingLights();
            _controller.SetLightingState(_controller.AreCeilingLightsOn, _controller.AreCurtainsClosed, immediate: true);
            Assert.That(_controller.AreCeilingLightsOn, Is.False);
            Assert.That(_ceilingFrontLight.intensity, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(_ceilingBackLight.intensity, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(_ceilingFrontLight.enabled, Is.False);
            Assert.That(_ceilingBackLight.enabled, Is.False);

            _controller.ToggleCeilingLights();
            _controller.SetLightingState(_controller.AreCeilingLightsOn, _controller.AreCurtainsClosed, immediate: true);
            Assert.That(_controller.AreCeilingLightsOn, Is.True);
            Assert.That(_ceilingFrontLight.intensity, Is.EqualTo(3.4f).Within(1e-3f));
            Assert.That(_ceilingBackLight.intensity, Is.EqualTo(2.8f).Within(1e-3f));
            Assert.That(_ceilingFrontLight.enabled, Is.True);
            Assert.That(_ceilingBackLight.enabled, Is.True);
        }

        [Test]
        public void ToggleCurtains_LowersCurtainScaleAndDimsDaylight()
        {
            Assert.That(_curtainPivot.localScale.y, Is.EqualTo(1.0f).Within(1e-3f));
            Assert.That(_sunLight.intensity, Is.EqualTo(0.85f).Within(1e-3f));
            Assert.That(_windowBounceLight.intensity, Is.EqualTo(1.80f).Within(1e-3f));

            _controller.ToggleCurtains();
            _controller.SetLightingState(_controller.AreCeilingLightsOn, _controller.AreCurtainsClosed, immediate: true);
            Assert.That(_controller.AreCurtainsClosed, Is.True);
            Assert.That(_curtainPivot.localScale.y, Is.EqualTo(3.20f).Within(1e-3f));
            Assert.That(_sunLight.intensity, Is.EqualTo(0.06f).Within(1e-3f));
            Assert.That(_windowBounceLight.intensity, Is.EqualTo(0.10f).Within(1e-3f));
        }

        [Test]
        public void LightsOffAndCurtainsClosed_ActivatesTableFocusLight()
        {
            _controller.ToggleCeilingLights();
            _controller.ToggleCurtains();
            _controller.SetLightingState(_controller.AreCeilingLightsOn, _controller.AreCurtainsClosed, immediate: true);

            Assert.That(_controller.AreCeilingLightsOn, Is.False);
            Assert.That(_controller.AreCurtainsClosed, Is.True);
            Assert.That(_ceilingFrontLight.enabled, Is.False);
            Assert.That(_ceilingBackLight.enabled, Is.False);
            Assert.That(_tableFocusLight.intensity, Is.EqualTo(1.45f).Within(1e-3f));
            Assert.That(_tableFocusLight.enabled, Is.True);

            _controller.ToggleCeilingLights();
            _controller.ToggleCurtains();
            _controller.SetLightingState(_controller.AreCeilingLightsOn, _controller.AreCurtainsClosed, immediate: true);

            Assert.That(_controller.AreCeilingLightsOn, Is.True);
            Assert.That(_controller.AreCurtainsClosed, Is.False);
            Assert.That(_ceilingFrontLight.enabled, Is.True);
            Assert.That(_ceilingBackLight.enabled, Is.True);
            Assert.That(_tableFocusLight.intensity, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(_tableFocusLight.enabled, Is.False);
        }

        private GameObject CreateGameObject(string name)
        {
            var go = new GameObject(name);
            _createdObjects.Add(go);
            return go;
        }
    }
}
