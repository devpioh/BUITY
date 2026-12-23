using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Buity.Core.Tests
{
    public class ManualTickerTests
    {
        private sealed class Recorder : ITickable
        {
            public List<float> Calls { get; } = new List<float>();

            public void Tick(float deltaSeconds) => Calls.Add(deltaSeconds);
        }

        private sealed class FailingTarget : ITickable
        {
            public readonly Exception Failure = new InvalidOperationException();

            public void Tick(float deltaSeconds) => throw Failure;
        }

        [TestCase(0.125f)]
        [TestCase(0f)]
        public void DeliversOnce(float seconds)
        {
            var target = new Recorder();
            ManualTicker.Tick(target, seconds);
            Assert.That(target.Calls, Is.EqualTo(new[] { seconds }));
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void RejectsInvalidTimeBeforeDelivery(float seconds)
        {
            var target = new Recorder();
            var error = Assert.Throws<ArgumentOutOfRangeException>(
                () => ManualTicker.Tick(target, seconds));
            Assert.That(error!.ParamName, Is.EqualTo("deltaSeconds"));
            Assert.That(target.Calls, Is.Empty);
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void ChecksTargetFirst(float seconds)
        {
            var error = Assert.Throws<ArgumentNullException>(
                () => ManualTicker.Tick(null!, seconds));
            Assert.That(error!.ParamName, Is.EqualTo("target"));
        }

        [Test]
        public void PreservesOrderAndDeltas()
        {
            var target = new Recorder();
            ManualTicker.Tick(target, 0.3f);
            ManualTicker.Tick(target, 0.1f);
            Assert.That(target.Calls, Is.EqualTo(new[] { 0.3f, 0.1f }));
        }

        [Test]
        public void PropagatesOriginalException()
        {
            var target = new FailingTarget();
            var error = Assert.Throws<InvalidOperationException>(
                () => ManualTicker.Tick(target, 1f));
            Assert.That(error, Is.SameAs(target.Failure));
        }

        [Test]
        public void UpdatesOnlySelectedTarget()
        {
            var first = new Recorder();
            var second = new Recorder();
            ManualTicker.Tick(first, 1f);
            ManualTicker.Tick(second, 2f);
            Assert.That(first.Calls, Is.EqualTo(new[] { 1f }));
            Assert.That(second.Calls, Is.EqualTo(new[] { 2f }));
        }
    }
}
