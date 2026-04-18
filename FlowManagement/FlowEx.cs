using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;

namespace FlowManagement
{
    public static class FlowEx
    {
        #region - Text -
        /// <summary>
        /// 取得紀錄字串
        /// </summary>
        /// <param name="flow">流程</param>
        /// <param name="step">步驟值</param>
        /// <param name="description">步驟說明</param>
        public static string GetLogText(this FlowBase flow, FlowStep step, string status, string description)
        {
            var sb = new StringBuilder();

            // 處理名稱前綴
            string displayName = flow?.Name ?? step?.Flow ?? "";
            if (!string.IsNullOrEmpty(displayName))
            {
                sb.Append($"[{displayName}]");
            }

            // 處理額外的 FlowVar 資訊
            if (step != null)
            {
                if (flow != null && !string.Equals(flow.Name, step.Flow))
                {
                    sb.Append($" Flow = {step.Flow}");
                }
                // 如果前面已經有內容，加個空格美化
                if (sb.Length > 0) sb.Append(" ");
                sb.Append($"Step{step.Index} = {step.Status}");
            }

            // 其他狀態

            if (!string.IsNullOrEmpty(status))
            {
                sb.Append($" Status = {status}");
            }

            if (!string.IsNullOrEmpty(description))
            {
                sb.Append($" Desc = {description}");
            }

            return sb.ToString().Trim();
        }
        /// <summary>
        /// 取得紀錄字串
        /// </summary>
        /// <param name="step">步驟值</param>
        /// <param name="description">步驟說明</param>
        public static string GetLogText(this FlowStep step, string status, string description) => GetLogText(null, step, status, description);
        #endregion

        /// <summary>
        /// 取得涵式的委派
        /// </summary>
        /// <typeparam name="TAction">委派型別 (例如 Func&lt;T1,T2,…,TR&gt; 或 Action&lt;T1,…&gt;)</typeparam>
        /// <param name="method">要綁定的 MethodInfo</param>
        /// <param name="instance">目標執行個體；若為靜態方法則傳入 null</param>
        /// <returns>回傳可直接呼叫的 TAction 委派</returns>
        public static TAction CreateDelegate<TAction>(this MethodInfo method, object instance)
            where TAction : Delegate
        {
            if (method == null)
            {
                throw new ArgumentNullException(nameof(method));
            }

            // 取得委派的 Invoke 方法，從而知道參數／回傳型別
            MethodInfo invoke = typeof(TAction).GetMethod("Invoke");

            if (invoke == null)
            {
                throw new ArgumentException("Invalid delegate type", nameof(TAction));
            }

            ParameterInfo[] delegateParams = invoke.GetParameters();
            ParameterExpression[] parameters = delegateParams.Select(p => Expression.Parameter(p.ParameterType, p.Name)).ToArray();

            // 處理呼叫前需要的參數轉型
            ParameterInfo[] methodParams = method.GetParameters();
            if (methodParams.Length != parameters.Length)
                throw new ArgumentException("Parameter count mismatch", nameof(method));

            Expression[] args = new Expression[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                Expression paramExpr = parameters[i];
                Type targetType = methodParams[i].ParameterType;
                args[i] = paramExpr.Type == targetType ? paramExpr : Expression.Convert(paramExpr, targetType);
            }

            // 處理 instance（對靜態方法 instance 為 null）
            Expression instanceExpr = null;
            if (!method.IsStatic)
            {
                if (instance == null)
                {
                    throw new ArgumentNullException(nameof(instance), "Instance required for non-static method");
                }
                // 將 instance 轉成 method.DeclaringType
                if (instance.GetType() == method.DeclaringType)
                {
                    instanceExpr = Expression.Constant(instance, method.DeclaringType);
                }
                else
                {
                    instanceExpr = Expression.Convert(Expression.Constant(instance), method.DeclaringType);
                }
            }

            // 建立呼叫表達式
            Expression call = Expression.Call(instanceExpr, method, args);

            // 回傳值的轉換
            Type delegateReturn = invoke.ReturnType;
            Expression body = call.Type == delegateReturn ? call : Expression.Convert(call, delegateReturn);

            // 編譯並回傳
            return Expression.Lambda<TAction>(body, parameters).Compile();
        }
    }
}
