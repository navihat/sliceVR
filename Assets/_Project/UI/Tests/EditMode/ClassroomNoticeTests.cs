using NUnit.Framework;
using UnityEngine;

namespace SliceVR.UI.Tests
{
    public sealed class ClassroomNoticeTests
    {
        private GameObject _firstGo;
        private GameObject _secondGo;
        private GameObject _firstPopup;
        private GameObject _secondPopup;

        [SetUp]
        public void SetUp()
        {
            ClassroomAudioController.SetPopupVoiceActive(false);
            _firstGo = new GameObject("NoticeBoard");
            _firstPopup = new GameObject("NoticePopup");
            _firstPopup.transform.SetParent(_firstGo.transform, false);
            _firstPopup.SetActive(false);

            _secondGo = new GameObject("ProjectBook");
            _secondPopup = new GameObject("BookPopup");
            _secondPopup.transform.SetParent(_secondGo.transform, false);
            _secondPopup.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            ClassroomAudioController.SetPopupVoiceActive(false);
            if (_firstGo != null) Object.DestroyImmediate(_firstGo);
            if (_secondGo != null) Object.DestroyImmediate(_secondGo);
        }

        [Test]
        public void SilentPopup_OpensWithoutActivatingPopupVoiceDucking()
        {
            var book = _secondGo.AddComponent<ClassroomNoticeInteractable>();
            var collider = _secondGo.AddComponent<BoxCollider>();
            book.Configure(collider, null, null, _secondPopup, null, null, null, 902);

            book.OpenPopup();

            Assert.IsTrue(book.IsPopupOpen);
            Assert.IsTrue(ClassroomNoticeInteractable.IsAnyPopupOpen);
            Assert.IsFalse(ClassroomAudioController.IsPopupVoiceActive);
            Assert.AreEqual(902, book.TabOrder);

            book.ClosePopup();

            Assert.IsFalse(book.IsPopupOpen);
            Assert.IsFalse(ClassroomNoticeInteractable.IsAnyPopupOpen);
        }

        [Test]
        public void OpeningSecondPopup_ClosesFirstPopupAutomatically()
        {
            var first = _firstGo.AddComponent<ClassroomNoticeInteractable>();
            first.Configure(_firstGo.AddComponent<BoxCollider>(), null, null, _firstPopup, null, null, null, 900);

            var second = _secondGo.AddComponent<ClassroomNoticeInteractable>();
            second.Configure(_secondGo.AddComponent<BoxCollider>(), null, null, _secondPopup, null, null, null, 902);

            first.OpenPopup();
            Assert.IsTrue(first.IsPopupOpen);
            Assert.IsFalse(second.IsPopupOpen);

            second.OpenPopup();
            Assert.IsFalse(first.IsPopupOpen);
            Assert.IsTrue(second.IsPopupOpen);
            Assert.IsTrue(ClassroomNoticeInteractable.IsAnyPopupOpen);

            second.ClosePopup();
            Assert.IsFalse(ClassroomNoticeInteractable.IsAnyPopupOpen);
        }
    }
}
