using System.ComponentModel;
using System.Diagnostics;

namespace FlowManagement
{
    /// <summary>
    /// 流程切換事件委派
    /// </summary>
    /// <param name="flow">流程值</param>
    /// <param name="step">步驟值</param>
    /// <param name="description">切換說明</param>
    /// <param name="record">是否紀錄</param>
    public delegate void ChangeStepHandler(FlowVar flow, FlowStep? step, string description, bool record);
    /// <summary>
    /// 流程值
    /// </summary>
    public class FlowVar
    {
        #region - Fields -
        private readonly FlowBase? flow;
        private readonly FlowStep[] steps;
        private readonly string name;
        private readonly Action<FlowVar>? action;
        #endregion

        #region - Constructor -
        /// <summary>
        /// 建構流程值
        /// </summary>
        /// <param name="flow">流程物件</param>
        /// <param name="action">設置流程動作</param>
        /// <param name="name">流程值名稱</param>
        /// <param name="stepCount">步驟數</param>
        public FlowVar(FlowBase? flow, Action<FlowVar>? action, string name, int stepCount = 3)
        {
            this.flow = flow;
            this.action = action;
            this.name = name;

            this.steps = new FlowStep[stepCount];
            for (var i = 0; i < this.steps.Length; i++)
            {
                this.steps[i] = new FlowStep(this, i);
            }
        }
        #endregion

        #region - Property -
        /// <summary>
        /// 取得流程名稱
        /// </summary>
        public string Name => this.name;
        /// <summary>
        /// 取得指定步驟
        /// </summary>
        /// <param name="index">步驟索引值</param>
        /// <returns></returns>
        public FlowStep? this[int index] => this.steps == null || this.steps.Length == 0 || index < 0 || index >= this.steps.Length ? null : this.steps[index];
        /// <summary>
        /// 判斷流程是否完成
        /// </summary>
        public bool IsComplete { get; private set;  }
        #endregion

        #region - Events -
        /// <summary>
        /// 流程切換事件
        /// </summary>
        public event ChangeStepHandler? ChangeStepEvent;
        /// <summary>
        /// 紀錄訊息
        /// </summary>
        /// <param name="step">步驟值</param>
        /// <param name="description">步驟說明</param>
        /// <param name="record">是否紀錄</param>
        public void OnChangeStep(FlowStep? step, string status, string description, bool record = true)
        {
            this.ChangeStepEvent?.Invoke(this, step, description, record);
            this.flow?.Manager?.OnChangeStepEvent(new FlowStepInfo(this.flow, this, step, status, description, record));
        }
        /// <summary>
        /// 紀錄訊息
        /// </summary>
        /// <param name="step">步驟值</param>
        /// <param name="description">步驟說明</param>
        /// <param name="record">是否紀錄</param>
        public void OnChangeStep(FlowStep? step, string description = "", bool record = true) => this.OnChangeStep(step, string.Empty, description, record);
        /// <summary>
        /// 紀錄訊息
        /// </summary>
        /// <param name="status">切換步驟</param>
        /// <param name="description">步驟說明</param>
        /// <param name="record">是否紀錄</param>
        public void OnChangeStep(string status, string description = "", bool record = true) => this.OnChangeStep(null, status, description, record);
        #endregion

        #region - Methods -

        #region - Reset -
        /// <summary>
        /// 重置步驟與旗標
        /// </summary>
        public virtual void Reset()
        {
            foreach (var step in this.steps)
            {
                step.Reset();
            }
            this.IsComplete = false;
        }
        #endregion

        #region - Step -
        /// <summary>
        /// 執行流程動作
        /// </summary>
        public void Action() => this.action?.Invoke(this);
        /// <summary>
        /// 重置指定流程值
        /// </summary>
        /// <param name="step">指定步驟索引</param>
        public void Reset(int step) => this[step]?.Reset();
        /// <summary>
        /// 開始計時
        /// </summary>
        /// <param name="step">指定步驟索引</param>
        public void StartTimer(int step) => this[step]?.StartTimer();
        /// <summary>
        /// 停止計時
        /// </summary>
        /// <param name="step">指定步驟索引</param>
        public void StopTimer(int step) => this[step]?.StopTimer();
        /// <summary>
        /// 重新開始計時
        /// </summary>
        /// <param name="step">指定步驟索引</param>
        public void RestartTimer(int step) => this[step]?.RestartTimer();
        /// <summary>
        /// 重置計時器
        /// </summary>
        /// <param name="step">指定步驟索引</param>
        public void ResetTimer(int step) => this[step]?.ResetTimer();
        #endregion

        #region - Change Step -
        /// <summary>
        /// 完成流程
        /// </summary>
        /// <param name="description">步驟說明</param>
        /// <param name="record">是否紀錄</param>
        public void Complete(string description = "", bool record = true) => this.Complete(null, "0", description, record);
        /// <summary>
        /// 完成流程
        /// </summary>
        /// <param name="step">步驟值</param>
        /// <param name="status">切換步驟</param>
        /// <param name="description">步驟說明</param>
        /// <param name="record">是否紀錄</param>
        public void Complete(FlowStep? step, string status, string description = "", bool record = true)
        {
            this.ChangeStep(step, status, description, record);
            this.IsComplete = true;
        }
        /// <summary>
        /// 切換步驟
        /// </summary>
        /// <param name="step">步驟值</param>
        /// <param name="status">切換步驟</param>
        /// <param name="description">步驟說明</param>
        /// <param name="buildLog">是否紀錄</param>
        public void ChangeStep(FlowStep? step, string status, string description = "", bool buildLog = true)
        {
            if (step != null)
            {
                step.Status = status;
                step.Description = description;
            }

            this.OnChangeStep(step, status, description, buildLog);
        }
        /// <summary>
        /// 切換步驟
        /// </summary>
        /// <param name="index">步驟索引</param>
        /// <param name="status">切換步驟</param>
        /// <param name="description">步驟說明</param>
        /// <param name="buildLog">是否紀錄</param>
        public void ChangeStep(int index, string status, string description = "", bool buildLog = true) => this.ChangeStep(this[index], status, description, buildLog);
        /// <summary>
        /// 切換步驟
        /// <para>步驟索引：0</para>
        /// </summary>
        /// <param name="status">切換步驟</param>
        /// <param name="description">步驟說明</param>
        /// <param name="buildLog">是否紀錄</param>
        public void ChangeStep0(string status, string description = "", bool buildLog = true) => this.ChangeStep(0, status, description, buildLog);
        /// <summary>
        /// 切換步驟
        /// <para>步驟索引：1</para>
        /// </summary>
        /// <param name="status">切換步驟</param>
        /// <param name="description">步驟說明</param>
        /// <param name="buildLog">是否紀錄</param>
        public void ChangeStep1(string status, string description = "", bool buildLog = true) => this.ChangeStep(1, status, description, buildLog);
        /// <summary>
        /// 切換步驟
        /// <para>步驟索引：2</para>
        /// </summary>
        /// <param name="status">切換步驟</param>
        /// <param name="description">步驟說明</param>
        /// <param name="buildLog">是否紀錄</param>
        public void ChangeStep2(string status, string description = "", bool buildLog = true) => this.ChangeStep(2, status, description, buildLog);
        #endregion

        #endregion
    }
}
