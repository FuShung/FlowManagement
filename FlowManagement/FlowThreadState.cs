using System;
using System.Collections.Generic;
using System.Text;

namespace FlowManagement
{
    /// <summary>
    /// 流程執行緒狀態
    /// </summary>
    public enum FlowThreadState
    {
        /// <summary>
        /// 開始中
        /// </summary>
        Starting,
        /// <summary>
        /// 執行中
        /// </summary>
        Running,
        /// <summary>
        /// 停止中
        /// </summary>
        Stopping,
        /// <summary>
        /// 已停止
        /// </summary>
        Stopped
    }
}
