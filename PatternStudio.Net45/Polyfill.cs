// .NET Framework 4.5 兼容补丁（仅 net45 项目引用本文件，net8 主项目不受影响）。
// 原源码依赖 SDK 的 ImplicitUsings，net45 不支持，这里用 global using 补齐。
global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Text;
global using System.Windows.Forms;

#if NET45
namespace System
{
    // ---- net45 无 System.ValueTuple：手写 2/3 元元组，支持具名元素与解构 ----
    public struct ValueTuple<T1, T2>
    {
        public T1 Item1;
        public T2 Item2;
        public ValueTuple(T1 item1, T2 item2) { Item1 = item1; Item2 = item2; }
        public void Deconstruct(out T1 item1, out T2 item2) { item1 = Item1; item2 = Item2; }
        public override bool Equals(object obj) =>
            obj is ValueTuple<T1, T2> o &&
            EqualityComparer<T1>.Default.Equals(Item1, o.Item1) &&
            EqualityComparer<T2>.Default.Equals(Item2, o.Item2);
        public override int GetHashCode() =>
            (Item1 == null ? 0 : Item1.GetHashCode()) * 31 + (Item2 == null ? 0 : Item2.GetHashCode());
    }

    public struct ValueTuple<T1, T2, T3>
    {
        public T1 Item1;
        public T2 Item2;
        public T3 Item3;
        public ValueTuple(T1 item1, T2 item2, T3 item3) { Item1 = item1; Item2 = item2; Item3 = item3; }
        public void Deconstruct(out T1 item1, out T2 item2, out T3 item3)
        { item1 = Item1; item2 = Item2; item3 = Item3; }
        public override bool Equals(object obj) =>
            obj is ValueTuple<T1, T2, T3> o &&
            EqualityComparer<T1>.Default.Equals(Item1, o.Item1) &&
            EqualityComparer<T2>.Default.Equals(Item2, o.Item2) &&
            EqualityComparer<T3>.Default.Equals(Item3, o.Item3);
        public override int GetHashCode() =>
            ((Item1 == null ? 0 : Item1.GetHashCode()) * 31 + (Item2 == null ? 0 : Item2.GetHashCode())) * 31 +
            (Item3 == null ? 0 : Item3.GetHashCode());
    }

}

namespace System.Runtime.CompilerServices
{
    // 编译器为具名元组元素生成 TupleElementNamesAttribute（必须在 CompilerServices 命名空间）
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Parameter | AttributeTargets.Property |
                    AttributeTargets.Method | AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.ReturnValue,
                    AllowMultiple = false)]
    public sealed class TupleElementNamesAttribute : Attribute
    {
        public TupleElementNamesAttribute(string[] names) { TransformNames = names; }
        public IList<string> TransformNames { get; private set; }
    }
}
#endif
