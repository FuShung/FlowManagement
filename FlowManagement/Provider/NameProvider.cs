using System;
using System.Collections.Generic;
using System.Text;

namespace FlowManagement
{
    /// <summary>
    /// 名稱提供者
    /// </summary>
    public readonly struct NameProvider
    {
        public static implicit operator NameProvider(FlowBase flow) => new NameProvider(flow.Name);
        public static implicit operator NameProvider(FlowVar flowVar) => new NameProvider(flowVar.Name);
        public static implicit operator NameProvider(string s) => new NameProvider(s);
        public static implicit operator NameProvider(Enum e) => new NameProvider(e);
        public static implicit operator string(NameProvider provider) => provider.Name;
        public readonly string Name;
        public NameProvider(string name) => this.Name = name;
        public NameProvider(Enum name) => this.Name = name.ToString();
    }
}
