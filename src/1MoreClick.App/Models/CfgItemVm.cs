using System;
using System.ComponentModel;
using System.Linq;
using OneMoreClick.Core;

namespace OneMoreClick.Models
{
    public class CfgItemVm : INotifyPropertyChanged
    {
        public string   Id           { get; set; }
        public string   Category     { get; set; }
        public string   Label        { get; set; }
        public string   Hive         { get; set; }
        public string   Key          { get; set; }
        public string   ValueName    { get; set; }
        public string   ValueType    { get; set; }
        public object   CfgValue     { get; set; }
        public object   DefaultValue { get; set; }
        public string[] SupportedOS  { get; set; }
        public bool     IsCmdType    { get; set; }
        public string   Command      { get; set; }
        public string   ReverseCmd   { get; set; }
        public bool     InvertToggleValue { get; set; }

        private bool _isOn;
        public bool IsOn
        {
            get => _isOn;
            set { _isOn = value; OnPropertyChanged(nameof(IsOn)); }
        }

        private bool _isCompatible = true;
        public bool IsCompatible
        {
            get => _isCompatible;
            set { _isCompatible = value; OnPropertyChanged(nameof(IsCompatible)); }
        }

        public string ShortKeyPath =>
            IsCmdType ? "(command)" : $@"{Hive}\...\{ValueName}";

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public static CfgItemVm[] All() => RegistryCatalog.All.Select(entry => new CfgItemVm
        {
            Id = entry.Id,
            Category = entry.Category,
            Label = entry.Label,
            Hive = entry.Hive,
            Key = entry.Key,
            ValueName = entry.ValueName,
            ValueType = entry.ValueType,
            CfgValue = entry.CfgValue,
            DefaultValue = entry.DefaultValue,
            SupportedOS = entry.SupportedOS,
            InvertToggleValue = entry.InvertToggleValue
        }).ToArray();
    }
}