 
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Collects pipeline log lines and supports export to a text file.
    /// </summary>
    public class Logger
    {
        private readonly List<string> _lines = new List<string>();
        private readonly object _lock = new object();

        public void Write(string message)
        {
            var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
            lock (_lock) _lines.Add(line);
        }

        public IReadOnlyList<string> Lines
        {
            get { lock (_lock) return new List<string>(_lines); }
        }

        public void Export(string path)
        {
            var sb = new StringBuilder();
            lock (_lock)
            {
                foreach (var l in _lines) sb.AppendLine(l);
            }
            File.WriteAllText(path, sb.ToString());
        }
    }
}
