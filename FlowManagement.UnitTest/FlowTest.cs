using FlowManagement;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Threading;

namespace FlowManagement.UnitTest
{
    [TestClass]
    public sealed class FlowTest
    {
        private sealed class SimpleFlow : FlowBase
        {
            public int ActionCount { get; set; } = 0;
            // 方便測試取得 FlowVar
            public FlowVar? Work1Var => GetFlowVar("Work1");

            public SimpleFlow(NameProvider provider) : base(provider) { }

            [FlowWork("Work1", 1)]
            protected void Work1(FlowVar value)
            {
                ActionCount++;
                switch (value[0]?.Status)
                {
                    case "0":
                        value.ChangeStep(value[0], "1", "開始");
                        break;
                    case "1":
                        value.Complete(value[0], "2", "完成");
                        break;
                }
            }

            // 取得 FlowVar 實例
            private FlowVar? GetFlowVar(string name)
            {
                var field = typeof(FlowBase).GetField("flowVars", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (field?.GetValue(this) is System.Collections.Concurrent.ConcurrentDictionary<string, FlowVar> dict)
                {
                    dict.TryGetValue(name, out var fv);
                    return fv;
                }
                return null;
            }
        }

        [TestMethod]
        public void AddAndGetFlowTest()
        {
            var thread = new FlowThread();
            var flow = new SimpleFlow("TestFlow");
            Assert.IsTrue(thread.AddFlow(flow));
            var getFlow = thread.GetFlow<SimpleFlow>("TestFlow");
            Assert.AreSame(flow, getFlow);
        }

        [TestMethod]
        public void RemoveFlowTest()
        {
            var thread = new FlowThread();
            var flow = new SimpleFlow("TestFlow");
            thread.AddFlow(flow);
            Assert.IsTrue(thread.RemoveFlow("TestFlow"));
            Assert.Throws<KeyNotFoundException>(() => thread.GetFlow<SimpleFlow>("TestFlow"));
        }

        [TestMethod]
        public void ResetFlowTest()
        {
            var thread = new FlowThread();
            var flow = new SimpleFlow("TestFlow");
            thread.AddFlow(flow);
            flow.ActionCount = 5;

            Assert.IsTrue(thread.ResetFlow("TestFlow"));
            // 取得 Work1 的 FlowVar
            var fv = flow.Work1Var;
            Assert.IsNotNull(fv);
            Assert.AreEqual(0, fv[0]?.Index); // 步驟索引仍為0
        }

        [TestMethod]
        public void StartAndStopFlowTest()
        {
            var thread = new FlowThread();
            var flow = new SimpleFlow("TestFlow");
            thread.AddFlow(flow);
            Assert.IsTrue(thread.StartFlow("TestFlow"));
            Assert.IsTrue(flow.IsRunning);
            Assert.IsTrue(thread.StopFlow("TestFlow"));
            Assert.IsFalse(flow.IsRunning);
        }

        [TestMethod]
        public void StartAllAndResetAllTest()
        {
            var thread = new FlowThread();
            var flow1 = new SimpleFlow("F1");
            var flow2 = new SimpleFlow("F2");
            thread.AddFlow(flow1);
            thread.AddFlow(flow2);
            thread.StartAll();
            Assert.IsTrue(flow1.IsRunning);
            Assert.IsTrue(flow2.IsRunning);
            thread.ResetAll();
            var fv1 = flow1.Work1Var;
            var fv2 = flow2.Work1Var;
            Assert.IsNotNull(fv1);
            Assert.IsNotNull(fv2);
            Assert.AreEqual(0, fv1[0]?.Index);
            Assert.AreEqual(0, fv2[0]?.Index);
        }

        [TestMethod]
        public void WorkActionTest()
        {
            var flow = new SimpleFlow("TestFlow");
            // 啟動作業
            Assert.IsTrue(flow.StartWork("Work1"));
            // 第一次執行，推進到狀態1
            flow.ScanRunWork();
            Assert.AreEqual(1, flow.ActionCount);
            Assert.IsFalse(flow.Work1Var?.IsComplete);
            // 第二次執行，完成作業
            flow.ScanRunWork();
            Assert.AreEqual(2, flow.ActionCount);
            Assert.IsTrue(flow.Work1Var?.IsComplete);
        }
    }
}
