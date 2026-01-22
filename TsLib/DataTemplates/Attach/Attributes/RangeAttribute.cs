using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib.DataTemplates.Attach.Attributes
{
    public class RangeAttribute : Attribute
    {
        public int Min { get; set; }

        public int Max { get; set; }

        public RangeAttribute(int min, int max)
        {
            Min = min;

            Max = max;
        }
    }
}
