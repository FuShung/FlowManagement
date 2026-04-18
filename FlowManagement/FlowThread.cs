using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using static FlowManagement.FlowBase;

namespace FlowManagement
{
    /// <summary>
    /// 流程步驟資訊委派
    /// </summary>
    /// <param name="thread">流程執行緒</param>
    /// <param name="item">流程步驟資訊</param>
    public delegate void FlowStepHandler(FlowThread thread, FlowStepInfo item);
    /// <summary>
    /// 流程執行狀態委派
    /// </summary>
    /// <param name="thread">流程執行緒</param>
    /// <param name="state">流程執行狀態</param>
    public delegate void FlowThreadStateHandler(FlowThread thread, FlowThreadState state);
    /// <summary>
    /// 流程執行緒
    /// </summary>
    public class FlowThread : IDisposable
    {
        #region - Fields -
        private readonly ConcurrentDictionary<string, FlowBase> flows = new ConcurrentDictionary<string, FlowBase>();
        private Thread? thread;
        private FlowThreadState state = FlowThreadState.Stopped;
        private readonly object stateLock = new object();
        internal readonly AutoResetEvent scanEvent = new AutoResetEvent(false);
        #endregion

        #region - IDisposable -
        /// <summary>
        /// 釋放流程執行緒資源
        /// </summary>
        public void Dispose()
        {
            this.Stop();
            if (this.thread != null && this.thread.IsAlive)
            {
                this.thread.Join(100);
                this.thread = null;
            }
            this.scanEvent.Dispose();
            GC.SuppressFinalize(this);
        }
        #endregion

        #region - Property -
        /// <summary>
        /// 取得或設定是否在流程錯誤時丟出例外
        /// </summary>
        public bool ThrowException { get; set; }
        /// <summary>
        /// 取得或設定執行緒優先權
        /// </summary>
        public ThreadPriority ThreadPriority { get; set; } = ThreadPriority.BelowNormal;
        /// <summary>
        /// 取得或設定掃描休息間隔時間
        /// <para>單位：毫秒</para>
        /// </summary>
        public TimeSpan Interval { get; set; } = TimeSpan.FromMilliseconds(1);
        /// <summary>
        /// 取得流程執行狀態
        /// </summary>
        public FlowThreadState State
        {
            get => this.state;
            private set
            {
                this.state = value;
                this.IsRunning = this.state == FlowThreadState.Running;
                this.ChangeStateEvent?.Invoke(this, this.state);
            }
        }
        /// <summary>
        /// 取得流程是否正在執行
        /// </summary>
        public bool IsRunning { get; private set; }
        #endregion

        #region - Events -
        /// <summary>
        /// 流程切換事件
        /// </summary>
        public event FlowStepHandler? ChangeStepEvent;
        /// <summary>
        /// 流程執行狀態改變事件
        /// </summary>
        public event FlowThreadStateHandler? ChangeStateEvent;
        internal void OnChangeStepEvent(FlowStepInfo item) => ChangeStepEvent?.Invoke(this, item);
        #endregion

        #region - Public Methods -

        #region - Thread -
        /// <summary>
        /// 開始流程執行緒
        /// </summary>
        /// <param name="startAllFlow">是否啟動所有流程</param>
        public void Start(bool startAllFlow = true)
        {
            lock (this.stateLock)
            {
                if (this.State != FlowThreadState.Stopped)
                {
                    return;
                }
                if (startAllFlow)
                {
                    this.StartAll();
                }
                this.State = FlowThreadState.Starting;
                this.thread = new Thread(this.ScanFlows)
                {
                    IsBackground = true,
                    Priority = this.ThreadPriority
                };
                this.thread.Start();
            }
        }
        /// <summary>
        /// 停止流程執行緒
        /// </summary>
        public void Stop()
        {
            lock (this.stateLock)
            {
                if (this.State != FlowThreadState.Running)
                {
                    return;
                }
                this.State = FlowThreadState.Stopping;
                this.scanEvent.Set(); // 喚醒執行緒結束
            }
        }
        #endregion

        #region - Flow -
        /// <summary>
        /// 列舉所有流程項目
        /// </summary>
        public IEnumerable<FlowBase> GetFlows() => flows.Values;
        /// <summary>
        /// 列舉指定類型的流程項目
        /// </summary>
        /// <typeparam name="TFlow">指定流程類型</typeparam>
        /// <returns>回傳指定類型的流程項目列表</returns>
        public IEnumerable<TFlow> GetFlows<TFlow>() where TFlow : FlowBase
        {
            foreach (var flow in flows.Values)
            {
                if (flow is TFlow typedFlow)
                {
                    yield return typedFlow;
                }
            }
        }
        /// <summary>
        /// 取得指定名稱的流程項目
        /// </summary>
        /// <typeparam name="TFlow">指定流程類型</typeparam>
        /// <param name="provider">提供流程名稱</param>
        /// <returns>回傳指定名稱的流程項目</returns>
        /// <exception cref="InvalidCastException">指定的流程項目無法轉換為指定類型</exception>
        /// <exception cref="KeyNotFoundException">未找到指定名稱的流程項目</exception>
        public TFlow GetFlow<TFlow>(NameProvider provider) where TFlow : FlowBase
        {
            if (this.flows.TryGetValue(provider.Name, out var flow))
            {
                if (flow is TFlow typedFlow)
                {
                    return typedFlow;
                }
                throw new InvalidCastException($"流程項目 '{provider.Name}' 無法轉換為類型 {typeof(TFlow).FullName}。");
            }

            throw new KeyNotFoundException($"未找到名稱為 '{provider.Name}' 的流程項目。");
        }
        /// <summary>
        /// 加入流程項目
        /// </summary>
        /// <param name="flow">流程項目</param>
        /// <returns>回傳是否成功加入流程項目</returns>
        public bool AddFlow(FlowBase flow)
        {
            if(flow.manger != null)
            {
                // 已經有管理者了
                return false;
            }
            if (this.flows.TryAdd(flow.Name, flow))
            {
                flow.manger = this;
                return true;
            }
            return false;
        }
        /// <summary>
        /// 設置流程項目
        /// </summary>
        /// <param name="flow">流程項目</param>
        public void SetFlow(FlowBase flow)
        {
            flow.manger = this;
            this.flows.AddOrUpdate(flow.Name, flow, (key, oldFlow) =>
            {
                oldFlow.manger = null;
                return flow;
            });
        }
        /// <summary>
        /// 移除流程項目
        /// </summary>
        /// <param name="provider">提供流程項目名稱</param>
        /// <returns>回傳是否成功移除流程項目</returns>
        public bool RemoveFlow(NameProvider provider)
        {
            var name = provider.Name;
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            return this.flows.TryRemove(name, out var process);
        }
        /// <summary>
        /// 移除所有流程項目
        /// </summary>
        public void RemoveAll() => this.flows.Clear();
        /// <summary>
        /// 重置流程項目
        /// </summary>
        /// <param name="provider">提供流程名稱</param>
        /// <returns>回傳是否重置成功</returns>
        public bool ResetFlow(NameProvider provider)
        {
            if (this.flows.TryGetValue(provider.Name, out var flow))
            {
                flow.ResetAllWorks();
                return true;
            }
            return false;
        }
        /// <summary>
        /// 啟動流程項目
        /// </summary>
        /// <param name="provider">提供流程名稱</param>
        /// <param name="reset">是否重置流程項目</param>
        /// <returns>回傳是否已啟動</returns>
        public bool StartFlow(NameProvider provider, bool reset = true)
        {
            if (this.flows.TryGetValue(provider.Name, out var flow))
            {
                if (reset)
                {
                    flow.ResetAllWorks();
                }
                flow.IsRunning = true;
                return true;
            }
            return false;
        }
        /// <summary>
        /// 繼續執行流程項目
        /// </summary>
        /// <param name="provider">提供流程名稱</param>
        /// <returns>回傳是否已啟動</returns>
        public bool ContinueFlow(NameProvider provider) => this.StartFlow(provider, false);
        /// <summary>
        /// 停止流程項目
        /// </summary>
        /// <param name="provider">提供流程名稱</param>
        /// <returns>回傳是否已停止</returns>
        public bool StopFlow(NameProvider provider)
        {
            if (this.flows.TryGetValue(provider.Name, out var flow))
            {
                flow.IsRunning = false;
                return true;
            }
            return false;
        }
        /// <summary>
        /// 重置所有流程項目
        /// </summary>
        public void ResetAll()
        {
            foreach (var pair in this.flows)
            {
                pair.Value.ResetAllWorks();
            }
        }
        /// <summary>
        /// 啟動所有流程項目
        /// </summary>
        /// <param name="reset">是否重置流程項目</param>
        public void StartAll(bool reset = true)
        {
            foreach (var pair in this.flows)
            {
                var flow = pair.Value;
                if (reset)
                {
                    flow.ResetAllWorks();
                }
                flow.IsRunning = true;
            }
        }
        /// <summary>
        /// 繼續執行所有流程項目
        /// </summary>
        public void ContinueAll() => this.StartAll(false);
        /// <summary>
        /// 判斷流程項目是否正在執行
        /// </summary>
        /// <param name="provider">提供流程名稱</param>
        /// <returns>回傳是否正在執行</returns>
        public bool IsFlowRunning(NameProvider provider)
        {
            if (this.flows.TryGetValue(provider.Name, out var flow))
            {
                return flow.IsRunning;
            }
            return false;
        }
        #endregion

        #region - Work -
        /// <summary>
        /// 重置作業
        /// </summary>
        /// <param name="provideFlow">提供流程名稱</param>
        /// <param name="provideWork">提供作業名稱</param>
        /// <returns>回傳是否重置成功</returns>
        public bool ResetWork(NameProvider provideFlow, NameProvider provideWork)
        {
            if (this.flows.TryGetValue(provideFlow, out var flow))
            {
                return flow.ResetWork(provideWork);
            }
            return false;
        }
        /// <summary>
        /// 啟動作業
        /// </summary>
        /// <param name="provideFlow">提供流程名稱</param>
        /// <param name="provideWork">提供作業名稱</param>
        /// <returns>回傳是否已啟動</returns>
        public bool StartWork(NameProvider provideFlow, NameProvider provideWork, bool reset = true)
        {
            if (this.flows.TryGetValue(provideFlow, out var flow))
            {
                return flow.StartWork(provideWork, reset);
            }
            return false;
        }
        /// <summary>
        /// 繼續作業
        /// </summary>
        /// <param name="provideFlow">提供流程名稱</param>
        /// <param name="provideWork">提供作業名稱</param>
        /// <returns>回傳是否已啟動</returns>
        public bool ContinueWork(NameProvider provideFlow, NameProvider provideWork) => this.StartWork(provideFlow, provideWork, false);
        /// <summary>
        /// 暫停作業
        /// </summary>
        /// <param name="provideFlow">提供流程名稱</param>
        /// <param name="provideWork">提供作業名稱</param>
        /// <returns>回傳是否暫停成功</returns>
        public bool PauseWork(NameProvider provideFlow, NameProvider provideWork)
        {
            if (this.flows.TryGetValue(provideFlow, out var flow))
            {
                return flow.PauseWork(provideWork);
            }
            return false;
        }
        /// <summary>
        /// 停止作業
        /// </summary>
        /// <param name="provideFlow">提供流程名稱</param>
        /// <param name="provideWork">提供作業名稱</param>
        /// <returns>回傳是否停止並重置成功</returns>
        public bool StopWork(NameProvider provideFlow, NameProvider provideWork)
        {
            if (this.flows.TryGetValue(provideFlow, out var flow))
            {
                return flow.StopWork(provideWork);
            }
            return false;
        }
        #endregion

        #endregion

        #region - Protected Methods -
        /// <summary>
        /// 掃描流程
        /// </summary>
        private void ScanFlows()
        {
            this.State = FlowThreadState.Running;
            while (this.IsRunning)
            {
                bool hasRunning = false;
                foreach (var pair in this.flows)
                {
                    var flow = pair.Value;
                    if (flow.IsRunning)
                    {
                        flow.ScanRunWork();
                        hasRunning = true;
                    }
                }
                // 若有流程在跑，則等間隔；否則等事件喚醒
                if (hasRunning)
                {
                    scanEvent.WaitOne(this.Interval);
                }
                else
                {
                    scanEvent.WaitOne();
                }
            }

            foreach (var pair in this.flows)
            {
                pair.Value.IsRunning = false;
            }

            this.State = FlowThreadState.Stopped;
        }
        
        #endregion
    }
}
