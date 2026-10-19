using System;

namespace OneMoreClick.Models
{
    public class CompositeKey
    {
        public string SubKeyName { get; set; }
        public string ValueName { get; set; }
        public string ValueType { get; set; }
        public object CfgValue { get; set; }
        public object DefaultValue { get; set; }
    }
}