using NUnit.Framework;

namespace SliceVR.UI.Tests
{
    public class DiscoveryChallengeTests
    {
        [Test]
        public void DefaultState_DoesNotAutoCompleteFirstChallenge()
        {
            var state = new ControlPanelState(null);
            var tracker = new DiscoveryChallengeTracker();

            Assert.That(tracker.Challenges.Count, Is.EqualTo(5));
            Assert.That(tracker.CurrentIndex, Is.EqualTo(0));
            Assert.That(tracker.Evaluate(state), Is.False);
            Assert.That(tracker.CompletedCount, Is.EqualTo(0));
            Assert.That(tracker.IsCurrentCompleted, Is.False);
        }

        [Test]
        public void SaddleCrossChallenge_CompletesOnceWhenCuttingZZero()
        {
            var state = new ControlPanelState(null);
            var tracker = new DiscoveryChallengeTracker();

            state.SelectFunction(0); // Yên ngựa
            state.SelectAxis(SliceAxisType.Z);
            Assert.That(state.SliceValue, Is.EqualTo(0f).Within(1e-4f));

            Assert.That(tracker.Evaluate(state), Is.True);
            Assert.That(tracker.IsCurrentCompleted, Is.True);
            Assert.That(tracker.CompletedCount, Is.EqualTo(1));

            // Đánh giá lặp lại không tăng đếm lần hai
            Assert.That(tracker.Evaluate(state), Is.False);
            Assert.That(tracker.CompletedCount, Is.EqualTo(1));
        }

        [Test]
        public void ParaboloidChallenges_DetectPointAndEmptySlices()
        {
            var state = new ControlPanelState(null);
            var tracker = new DiscoveryChallengeTracker();

            // Challenge 2: điểm cực tiểu duy nhất (Paraboloid, z = 0)
            tracker.Next();
            Assert.That(tracker.CurrentIndex, Is.EqualTo(1));
            state.SelectFunction(1); // Paraboloid
            state.SelectAxis(SliceAxisType.Z);
            Assert.That(tracker.Evaluate(state), Is.True);

            // Challenge 3: thiết diện rỗng (Paraboloid, z < 0)
            tracker.Next();
            Assert.That(tracker.CurrentIndex, Is.EqualTo(2));
            Assert.That(tracker.Evaluate(state), Is.False);
            state.StepSliceValue(-1, 0.25f);
            Assert.That(tracker.Evaluate(state), Is.True);
            Assert.That(tracker.CompletedCount, Is.EqualTo(2));
        }

        [Test]
        public void ConeVShapeChallenge_AcceptsVerticalCutOnXOrY()
        {
            var state = new ControlPanelState(null);
            var tracker = new DiscoveryChallengeTracker();
            tracker.Next();
            tracker.Next();
            tracker.Next();
            Assert.That(tracker.CurrentIndex, Is.EqualTo(3));

            state.SelectFunction(3); // Mặt nón
            state.SelectAxis(SliceAxisType.Z);
            Assert.That(tracker.Evaluate(state), Is.False);

            state.SelectAxis(SliceAxisType.Y);
            Assert.That(tracker.Evaluate(state), Is.True);
        }

        [Test]
        public void ParameterPChallenge_CompletesWhenNegativeAndWrapsNavigation()
        {
            var state = new ControlPanelState(null);
            var tracker = new DiscoveryChallengeTracker();

            // Lùi từ 0 sẽ xoay vòng về thử thách cuối (index 4)
            tracker.Previous();
            Assert.That(tracker.CurrentIndex, Is.EqualTo(4));

            state.SelectFunction(4); // Họ tham số p
            Assert.That(tracker.Evaluate(state), Is.False);

            for (var i = 0; i < 4; i++)
            {
                state.StepParameterP(-1, 0.5f);
            }

            Assert.That(state.ParameterP, Is.LessThanOrEqualTo(-0.5f));
            Assert.That(tracker.Evaluate(state), Is.True);

            // Tiến từ 4 xoay vòng về 0
            tracker.Next();
            Assert.That(tracker.CurrentIndex, Is.EqualTo(0));
        }
    }
}
