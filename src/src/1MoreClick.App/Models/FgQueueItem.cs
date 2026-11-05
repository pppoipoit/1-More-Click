using System.ComponentModel;
using System.Windows.Media;

namespace OneMoreClick.Models
{
    public enum FgStatus { Pending, Running, Done, Error }

    public class FgQueueItem : INotifyPropertyChanged
    {
        public string FullPath { get; }
        public string FileName { get; }
        public string Args { get; }
        public string DisplayName => string.IsNullOrWhiteSpace(Args)
            ? FileName
            : $"{FileName} {Args}";

        public FgQueueItem(string fullPath, string args = "")
        {
            FullPath = fullPath;
            FileName = System.IO.Path.GetFileName(fullPath);
            Args = args ?? string.Empty;
            _status = FgStatus.Pending;
        }

        private FgStatus _status;
        public FgStatus Status
        {
            get => _status;
            set
            {
                _status = value;
                OnPropertyChanged(nameof(Status));
                OnPropertyChanged(nameof(StatusText));
                OnPropertyChanged(nameof(StatusColor));
                OnPropertyChanged(nameof(StatusFg));
            }
        }

        public string StatusText => Status switch
        {
            FgStatus.Pending => "PENDING",
            FgStatus.Running => "RUNNING",
            FgStatus.Done    => "DONE",
            FgStatus.Error   => "ERROR",
            _ => ""
        };

        public Brush StatusColor => Status switch
        {
            FgStatus.Running => new SolidColorBrush(Color.FromRgb(0x0D, 0x94, 0x88)),
            FgStatus.Done    => new SolidColorBrush(Color.FromRgb(0x16, 0xA3, 0x4A)),
            FgStatus.Error   => new SolidColorBrush(Color.FromRgb(0xDC, 0x26, 0x26)),
            _                => new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1)),
        };

        public Brush StatusFg => Status == FgStatus.Pending
            ? new SolidColorBrush(Color.FromRgb(0x64, 0x74, 0x8B))
            : Brushes.White;

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}