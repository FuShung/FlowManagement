using System;
using System.Collections.Generic;
using System.Text;

namespace FlowManagement
{
    /// <summary>
    /// 流程執行例外
    /// </summary>
    public class FlowExecuteException : Exception
    {
        #region - Fields -
        private readonly string execute;
        private readonly FlowBase flow;
        #endregion

        #region - Constructor -
        /// <summary>
        /// 建構流程執行例外
        /// </summary>
        /// <param name="provider">提供執行名稱</param>
        /// <param name="exception">例外錯誤</param>
        /// <param name="message">錯誤訊息</param>
        public FlowExecuteException(FlowBase flow, NameProvider provider, Exception? exception = null, string? message = "") : base(message, exception)
        {
            this.flow = flow;
            this.execute = provider;
        }
        #endregion

        #region - Property -
        /// <summary>
        /// 取得執行名稱
        /// </summary>
        public string Execute => this.execute; 
        /// <summary>
        /// 取得錯誤流程
        /// </summary>
        public FlowBase Flow => this.flow;
        #endregion
    }
}
