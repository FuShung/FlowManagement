using System;
using System.Collections.Generic;
using System.Text;

namespace FlowManagement
{
    /// <summary>
    /// 流程作業特性
    /// </summary>
    public class FlowWorkAttribute : Attribute
    {
        #region - Fields -
        private readonly string work;
        private readonly int stepCount;
        #endregion

        #region - Constructor -
        /// <summary>
        /// 建構流程作業特性
        /// </summary>
        /// <param name="work">作業名稱</param>
        /// <param name="stepCount">步驟分支數量</param>
        public FlowWorkAttribute(string work, int stepCount = 3)
        {
            this.work = work;
            this.stepCount = stepCount;
        }
        #endregion

        #region - Public Methods -
        /// <summary>
        /// 建立流程變數
        /// </summary>
        /// <param name="flow">流程物件</param>
        /// <param name="action">流程動作</param>
        /// <returns>回傳流程變數</returns>
        public FlowVar CreateFlowVar(FlowBase flow, Action<FlowVar>? action) => new FlowVar(flow, action, this.work, this.stepCount);
        #endregion
    }
}
