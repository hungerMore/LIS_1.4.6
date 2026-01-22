using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.ProcessControl.Communication
{
    public interface ICommValue<T>
    {
        public T Value { get; set; }

        public T OldValue { get; set; }
    }

    /// <summary>
    /// 抽象通讯数据类,定义数据的基本字段,所有数据类型应继承自此类
    /// </summary>
    public abstract class CommData
    {
        public int ID { get; set; }
        public string Address { get; set; }
        public int Length { get; set; }

        public CommData(int id, string address)
        {
            ID = id;
            Address = address;
        }

        //public override bool Equals(object? obj)
        //{
        //    CommData? p = obj as CommData;
        //    return p != null && p.Address == Address && p.Length == Length;
        //}

        public CommData DeepClone()
        {
            return DeepCopyByReflect(this);
        }

        public static T DeepCopyByReflect<T>(T obj)
        {
            if (obj is string || obj.GetType().IsValueType) return obj;
            object retval = Activator.CreateInstance(obj.GetType());
            PropertyInfo[] fields = obj.GetType().GetProperties();
            foreach (PropertyInfo property in fields)
            {
                try { property.SetValue(retval, DeepCopyByReflect(property.GetValue(obj))); }
                catch { }
            }
            return (T)retval;
        }

        public override int GetHashCode()
        {
            return 0;
        }
    }

    public class CommBool : CommData, ICommValue<bool>
    {
        public bool Value { get; set; }

        public bool OldValue { get; set; }

        public CommBool() : this(0, string.Empty) { }

        public CommBool(int id, string address) : this(id, address, false) { }

        public CommBool(int id, string address, bool val) : this(id, address, val, false) { }

        public CommBool(int id, string address, bool val, bool oldVal) : base(id, address)
        {
            Length = 1;
            Value = val;
            OldValue = oldVal;
        }
    }

    public class CommInt : CommData, ICommValue<int>
    {
        public int Value { get; set; }

        public int OldValue { get; set; }

        public CommInt() : this(0, string.Empty) { }

        public CommInt(int id, string address) : this(id, address, 0) { }

        public CommInt(int id, string address, int val) : this(id, address, val, 0) { }

        public CommInt(int id, string address, int val, int oldVal) : base(id, address)
        {
            Length = 1;
            Value = val;
            OldValue = oldVal;
        }
    }


    public class CommFloat : CommData, ICommValue<float>
    {
        public float Value { get; set; }
        public float OldValue { get; set; }

        public CommFloat() : this(0, string.Empty) { }

        public CommFloat(int id, string address) : this(id, address, 0.0f) { }

        public CommFloat(int id, string address, float val) : this(id, address, val, 0.0f) { }

        public CommFloat(int id, string address, float val, float oldVal) : base(id, address)
        {
            Length = 4;
            Value = val;
            OldValue = oldVal;
        }
    }

    public class CommDouble : CommData, ICommValue<double>
    {
        public double Value { get; set; }
        public double OldValue { get; set; }

        public CommDouble() : this(0, string.Empty) { }

        public CommDouble(int id, string address) : this(id, address, 0.0) { }

        public CommDouble(int id, string address, double val) : this(id, address, val, 0.0) { }

        public CommDouble(int id, string address, double val, double oldVal) : base(id, address)
        {
            Length = 8;
            Value = val;
            OldValue = oldVal;
        }
    }

    public class CommString : CommData, ICommValue<string>
    {
        public string Value { get; set; }

        public string OldValue { get; set; }

        public CommString() : this(0, string.Empty) { }

        public CommString(int id, string address) : this(id, address, 0) { }

        public CommString(int id, string address, int length) : this(id, address, length, "") { }

        public CommString(int id, string address, int length, string val) : this(id, address, length, val, "") { }

        public CommString(int id, string address, int length, string val, string oldVal) : base(id, address)
        {
            Length = length;
            Value = val;
            OldValue = oldVal;
        }
    }

}
