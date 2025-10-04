using NUnit.Framework;
using TD_RTS.Core;
using System;

namespace TD_RTS.Tests.Editor
{
    public class EventBusTests
    {
        [SetUp]
        public void SetUp()
        {
            // 清理事件总线（确保干净的订阅表）
            EventBus.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
        }

        [Test]
        public void SubscribeAndPublish_InvokeHandler()
        {
            bool called = false;
            EventBus.Subscribe<int>(x => { if (x == 123) called = true; });

            EventBus.Publish(123);

            Assert.IsTrue(called, "Event handler should have been invoked with published value");
        }

        [Test]
        public void Unsubscribe_HandlerNotCalled()
        {
            bool called = false;
            Action<int> handler = (x) => { called = true; };
            EventBus.Subscribe(handler);
            EventBus.Unsubscribe(handler);
            EventBus.Publish(1);
            Assert.IsFalse(called);
        }
    }
}
