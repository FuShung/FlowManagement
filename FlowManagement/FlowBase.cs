using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace FlowManagement
{
    /// <summary>
    /// 執行異常委派
    /// </summary>
    /// <param name="flow">流程物件</param>
    /// <param name="exception">例外錯誤</param>
    public delegate void ExecuteErrorHandler(FlowBase flow, FlowExecuteException exception);
    /// <summary>
    /// 基底流程物件
    /// </summary>
    public class FlowBase
    {
        #region - Info -
        /// <summary>
        /// 作業資訊
        /// </summary>
        public readonly struct WorkInfo
        {
            /// <summary>
            /// 建構作業資訊
            /// </summary>
            /// <param name="work">作業名稱</param>
            /// <param name="time">作業執行時間</param>
            public WorkInfo(string work, DateTime time)
            {
                this.Work = work;
                this.RunTime = time;
            }
            /// <summary>
            /// 建構作業資訊
            /// </summary>
            /// <param name="work">作業名稱</param>
            public WorkInfo(string work) : this(work, DateTime.Now) { }
            /// <summary>
            /// 取得作業名稱
            /// </summary>
            public readonly string Work;
            /// <summary>
            /// 取得作業執行時間
            /// </summary>
            public readonly DateTime RunTime;
        }

        #endregion

        #region - Private Fields -
        private const string DEFAULT_WORK_NAME = "Work";
        private readonly string name;
        internal FlowThread? manger;
        private bool isRunning;
        private readonly ConcurrentDictionary<string, FlowVar> flowVars = new ConcurrentDictionary<string, FlowVar>();
        private readonly ConcurrentDictionary<string, WorkInfo> runWorks = new ConcurrentDictionary<string, WorkInfo>();
        private readonly ConcurrentDictionary<string, bool> errorRecords = new ConcurrentDictionary<string, bool>();
        #endregion

        #region - Constructor -
        /// <summary>
        /// 建構流程物件
        /// </summary>
        /// <param name="name">流程名稱</param>
        protected FlowBase(NameProvider provider)
        {
            this.name = provider.Name;
            if (string.IsNullOrEmpty(this.name))
            {
                this.name = this.GetType().Name;
            }
            this.InitWorks();
        }
        #endregion

        #region - Alarm Reset -
        /// <summary>
        /// 取得是否發生錯誤
        /// </summary>
        public virtual bool IsError => this.errorRecords.Values.Any(record => record);
        /// <summary>
        /// 清除錯誤
        /// </summary>
        public virtual void ResetError() => this.errorRecords.Clear();
        #endregion

        #region - Property -
        /// <summary>
        /// 取得流程名稱
        /// </summary>
        public string Name => this.name;
        /// <summary>
        /// 取得是否正在執行
        /// </summary>
        public bool IsRunning
        {
            get => this.isRunning;
            set
            {
                this.isRunning = value;
                if (this.isRunning)
                {
                    // 喚醒執行緒
                    this.manger?.scanEvent.Set();
                }
            }
        }
        /// <summary>
        /// 取得管理流程的執行續
        /// </summary>
        public FlowThread? Manger => this.manger;
        #endregion

        #region - Public Methods -

        #region - FlowVar -
        /// <summary>
        /// 新增流程作業
        /// </summary>
        /// <param name="action">流程動作</param>
        /// <param name="provider">提供作業名稱</param>
        /// <param name="stepCount">步驟分支數</param>
        public void Add(Action<FlowVar> action, NameProvider provider, int stepCount = 3) => this.Set(action, this.CreateWorkName(provider), stepCount);
        /// <summary>
        /// 設置流程作業
        /// </summary>
        /// <param name="action">流程動作</param>
        /// <param name="name">作業名稱</param>
        /// <param name="stepCount">步驟分支數</param>
        public void Set(Action<FlowVar> action, string name, int stepCount = 3)
        {
            if(string.IsNullOrEmpty(name))
            {
                name = this.CreateWorkName(name);
            }
            var flowWork = new FlowVar(this, action, name, stepCount);
            this.flowVars.AddOrUpdate(name, flowWork, (key, oldValue) => flowWork);
        }
        /// <summary>
        /// 移除流程作業
        /// </summary>
        /// <param name="provider">提供作業名稱</param>
        /// <returns>回傳是否移除成功</returns>
        public bool Remove(NameProvider provider) => this.flowVars.TryRemove(provider, out _);
        /// <summary>
        /// 清除所有作業
        /// </summary>
        public void ClearWorks() => this.flowVars.Clear();
        #endregion

        #region - Work -
        /// <summary>
        /// 掃描執行作業
        /// </summary>
        public virtual void ScanRunWork() => this.TryExecute(() =>
        {
            var removes = new List<string>();
            var keys = this.runWorks.Keys.ToArray();
            foreach (var key in keys)
            {
                var workInfo = this.runWorks[key];
                if (this.flowVars.TryGetValue(key, out var flowVar))
                {
                    this.TryExecute(() => flowVar.Action(), $"{key}_Action", $"流程作業 {key} 執行錯誤");
                    if (flowVar.IsComplete)
                    {
                        removes.Add(key);
                    }
                }
                else
                {
                    removes.Add(key);
                }
            }

            foreach (var remove in removes)
            {
                this.runWorks.TryRemove(remove, out _);
            }
        }, "FlowBase_ScanRunWork", "流程掃描錯誤");
        /// <summary>
        /// 重置作業
        /// </summary>
        /// <param name="provider">提供作業名稱</param>
        /// <returns>回傳是否重置成功</returns>
        public bool ResetWork(NameProvider provider)
        {
            var work = provider.Name;
            if (this.flowVars.TryGetValue(work, out var flowVar))
            {
                flowVar.Reset();
                return true;
            }
            return false;
        }
        /// <summary>
        /// 啟動作業
        /// </summary>
        /// <param name="provider">提供作業名稱</param>
        /// <param name="reset">是否重置作業</param>
        /// <returns>回傳是否已啟動</returns>
        public bool StartWork(NameProvider provider, bool reset = true)
        {
            var work = provider.Name;
            if (!this.flowVars.ContainsKey(work))
            {
                // 作業不存在
                return false;
            }

            if (!this.IsRunning)
            {
                this.IsRunning = true;
            }

            if (this.runWorks.ContainsKey(work))
            {
                // 作業正在執行
                return true;
            }

            if(this.flowVars.TryGetValue(work, out var flowVar))
            {
                if (reset)
                {
                    flowVar.Reset();
                }
                else if (flowVar.IsComplete)
                {
                    // 作業已完成且不重置，無法啟動
                    return false;
                }
            }
           
            return this.runWorks.TryAdd(work, new WorkInfo(work));
        }
        /// <summary>
        /// 繼續作業
        /// </summary>
        /// <param name="provider">提供作業名稱</param>
        /// <returns>回傳是否已啟動</returns>
        public bool ContinueWork(NameProvider provider) => this.StartWork(provider, false);
        /// <summary>
        /// 暫停作業
        /// </summary>
        /// <param name="provider">提供作業名稱</param>
        /// <returns>回傳是否暫停成功</returns>
        public bool PauseWork(NameProvider provider) => this.runWorks.TryRemove(provider, out _);
        /// <summary>
        /// 停止作業
        /// </summary>
        /// <param name="provider">提供作業名稱</param>
        /// <returns>回傳是否停止並重置成功</returns>
        public bool StopWork(NameProvider provider)
        {
            var work = provider.Name;
            this.runWorks.TryRemove(work, out _);

            if (this.flowVars.TryGetValue(work, out var flowVar))
            {
                flowVar.Reset();
                return true;
            }

            return false;
        }
        /// <summary>
        /// 重置所有作業
        /// </summary>
        public void ResetAllWorks()
        {
            this.runWorks.Clear();
            foreach (var flowVar in this.flowVars.Values)
            {
                flowVar.Reset();
            }
        }
        #endregion

        #endregion

        #region - Protected Methods -
        /// <summary>
        /// 嘗試執行指定動作，若發生異常則紀錄
        /// </summary>
        /// <param name="work">作業</param>
        /// <param name="provider">提供執行名稱</param>
        /// <param name="message">異常訊息</param>
        protected void TryExecute(Action work, NameProvider provider, string message = "")
        {
            var execute = provider.Name;
            if (this.IsErrorRecord(execute))
            {
                return;
            }

            try
            {
                work();
            }
            catch (Exception ex) when (ex is not FlowExecuteException)
            {
                this.RecordError(execute, ex, message);
            }
        }
        /// <summary>
        /// 檢查異常是否已被紀錄
        /// </summary>
        /// <param name="provider">提供執行名稱</param>
        /// <returns>回傳是否已被紀錄</returns>
        protected bool IsErrorRecord(NameProvider provider)
        {
            var execute = provider.Name;
            if (this.errorRecords.ContainsKey(execute))
            {
                return this.errorRecords[execute];
            }
            return false;
        }
        /// <summary>
        /// 紀錄異常
        /// </summary>
        /// <param name="provider">提供執行名稱</param>
        /// <param name="exception">例外錯誤</param>
        /// <param name="message">錯誤訊息</param>
        protected void RecordError(NameProvider provider, Exception exception, string message = "")
        {
            var execute = provider.Name;
            if (!this.errorRecords.ContainsKey(execute) || !this.errorRecords[execute])
            {
                if (string.IsNullOrEmpty(message))
                {
                    message = "發生異常";
                }

                this.errorRecords[execute] = true;
            }

            if (this.Manger?.ThrowException ?? false)
            {
                throw new FlowExecuteException(this, provider, exception, message);
            }
        }
        #endregion

        #region - Private Methods -
        /// <summary>
        /// 初始化流程作業
        /// </summary>
        private void InitWorks()
        {
            var methods = this.GetType().GetMethods(BindingFlags.Instance | BindingFlags.InvokeMethod | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.CreateInstance);
            foreach (var method in methods)
            {
                var flowWorkAttr = method.GetCustomAttribute<FlowWorkAttribute>();
                if (flowWorkAttr != null)
                {
                    var action = method.CreateDelegate<Action<FlowVar>>(this);
                    var flowWork = flowWorkAttr.CreateFlowVar(this, action);
                    this.flowVars.TryAdd(flowWork.Name, flowWork);
                }
            }
        }
        /// <summary>
        /// 建立作業名稱
        /// </summary>
        /// <param name="baseName">作業名稱基底</param>
        /// <returns>回傳作業名稱</returns>
        private string CreateWorkName(string baseName = DEFAULT_WORK_NAME)
        {
            if(string.IsNullOrEmpty(baseName)) 
            {
                baseName = DEFAULT_WORK_NAME;
            }
            var name = baseName;
            var index = 0;
            while (this.flowVars.ContainsKey(baseName))
            {
                index++;
                name = $"{baseName}_{index}";
            }
            return name;
        }
        #endregion
    }
}
