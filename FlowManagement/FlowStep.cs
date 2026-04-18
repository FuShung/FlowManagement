using System.Diagnostics;

namespace FlowManagement
{
    /// <summary>
    /// 步驟值
    /// </summary>
    public class FlowStep
    {
        #region - Fields -
        private readonly FlowVar? parent;
        private readonly string flow;
        private readonly int index;
        private readonly Stopwatch timer = new Stopwatch();
        #endregion

        #region - Constructor -
        /// <summary>
        /// 建立步驟值
        /// </summary>
        /// <param name="parent">流程值</param>
        /// <param name="index">步驟值索引</param>
        public FlowStep(FlowVar parent, int index) : this((NameProvider)parent, index) => this.parent = parent;
        /// <summary>
        /// 建立步驟值
        /// </summary> 
        /// <param name="provider">名稱提供者</param>
        /// <param name="index">步驟值索引</param>
        public FlowStep(NameProvider provider, int index)
        {
            this.flow = provider.Name;
            this.index = index;
            this.Status = "0";
            this.Description = string.Empty;
        }
        #endregion

        #region - Property -
        /// <summary>
        /// 取得流程值
        /// </summary>
        public FlowVar? Parent => this.parent;
        /// <summary>
        /// 取得流程名稱
        /// </summary>
        public string Flow => this.flow;
        /// <summary>
        /// 取得步驟索引
        /// </summary>
        public int Index => this.index;
        /// <summary>
        /// 取得當前步驟
        /// </summary>
        public string Status { get; internal set; }
        /// <summary>
        /// 取得當前步驟說明
        /// </summary>
        public string Description { get; internal set; }
        /// <summary>
        /// 取得計時時間
        /// </summary>
        public TimeSpan Elapsed => this.timer.Elapsed;
        /// <summary>
        /// 取得計時時間(毫秒)
        /// </summary>
        public long ElapsedMilliseconds => this.timer.ElapsedMilliseconds;
        #endregion

        #region - Methods -
        /// <summary>
        /// 重置步驟
        /// </summary>
        internal void Reset()
        {
            this.timer.Reset();
            this.Status = "0";
            this.Description = string.Empty;
        }
        /// <summary>
        /// 開始計時
        /// </summary>
        public void StartTimer() => this.timer.Start();
        /// <summary>
        /// 停止計時
        /// </summary>
        public void StopTimer() => this.timer.Stop();
        /// <summary>
        /// 重新開始計時
        /// </summary>
        public void RestartTimer() => this.timer.Restart();
        /// <summary>
        /// 重置計時器
        /// </summary>
        public void ResetTimer() => this.timer.Reset();
        #endregion
    }
}
