using System;
using System.Collections.Generic;
using System.Text;

namespace FlowManagement
{
    /// <summary>
    /// 流程步驟資訊
    /// </summary>
    /// <param name="flow">流程</param>
    /// <param name="flowVar">流程變數</param>
    /// <param name="step">步驟</param>
    /// <param name="status">狀態</param>
    /// <param name="description">描述</param>
    /// <param name="record">是否紀錄</param>
    public readonly struct FlowStepInfo(FlowBase? flow, FlowVar? flowVar, FlowStep? step, string status, string description, bool record)
    {
        public readonly FlowBase? Flow = flow;
        public readonly FlowVar? FlowVar = flowVar;
        public readonly FlowStep? Step = step;
        public readonly string Status = status;
        public readonly string Description = description;
        public readonly bool Record = record;
    }
}
