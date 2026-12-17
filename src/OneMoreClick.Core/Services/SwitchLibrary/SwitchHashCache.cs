// SwitchHashCache.cs — D1 SHA256 full-file hash cache with composite key (path + size + mtime).
// Hash computation runs on a background thread; UI thread is never blocked > 200ms.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    /// <summary>
    /// Composite key for the hash cache: full path + file size + last write time.
    /// Invalidated automatically when size or mtime changes.
    /// </summary>
    public class HashCacheKey : IEquatable<HashCacheKey>
    {
        public string Path { get; private set; }
        public long Size { get; private set; }
        public DateTime Mtime { get; private set; }

        public HashCacheKey(string path, long size, DateTime mtime)
        {
            Path = path ?? string.Empty;
            Size = size;
            Mtime = mtime;
        }

        public bool Equals(HashCacheKey other)
        {
            if (other == null) return false;
            return string.Equals(Path, other.Path, StringComparison.OrdinalIgnoreCase)
                && Size == other.Size
                && Mtime == other.Mtime;
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int h = (Path != null ? Path.ToLowerInvariant().GetHashCode() : 0);
                h = h * 31 + Size.GetHashCode();
                h = h * 31 + Mtime.GetHashCode();
                return h;
            }
        }

        public override bool Equals(object obj) => Equals(obj as HashCacheKey);
    }

    /// <summary>
    /// Cached hash entry.
    /// </summary>
    public class HashCacheEntry
    {
        public string Hash { get; set; }
        public long Size { get; set; }
        public DateTime Mtime { get; set; }
    }

    /// <summary>
    /// SHA256 full-file hash cache. Computes hash on a background thread.
    /// Cache key is (path + size + mtime); changed files are re-hashed.
    /// </summary>
    public static class SwitchHashCache
    {
        private static readonly Dictionary<HashCacheKey, string> _cache = new Dictionary<HashCacheKey, string>();
        private static readonly object _lock = new object();

        /// <summary>
        /// Maximum milliseconds the caller should wait on the UI thread before
        /// yielding to the background task. Computation itself runs on ThreadPool.
        /// </summary>
        public const int MaxUiBlockMs = 200;

        /// <summary>
        /// Compute (or retrieve from cache) the SHA256 hash of the full file.
        /// Runs on a background thread; returns a Task the caller can await.
        /// </summary>
        public static async Task<string> GetHashAsync(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                return null;

            FileInfo info;
            try { info = new FileInfo(filePath); }
            catch { return null; }

            var key = new HashCacheKey(filePath, info.Length, info.LastWriteTimeUtc);

            // Fast path: cache hit
            lock (_lock)
            {
                if (_cache.TryGetValue(key, out string cached))
                    return cached;
            }

            // Cache miss: compute on background thread
            return await Task.Run(() => ComputeHash(filePath, key));
        }

        /// <summary>
        /// Synchronous compute (used by the background task). Reads the full file.
        /// </summary>
        private static string ComputeHash(string filePath, HashCacheKey key)
        {
            try
            {
                using (var fs = File.OpenRead(filePath))
                using (var sha = SHA256.Create())
                {
                    byte[] hashBytes = sha.ComputeHash(fs);
                    string hash = BitConverter.ToString(hashBytes).Replace("-", string.Empty).ToLowerInvariant();

                    lock (_lock)
                    {
                        _cache[key] = hash;
                    }
                    return hash;
                }
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Invalidate the cache entry for a file (call when file is known to have changed).
        /// </summary>
        public static void Invalidate(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return;
            lock (_lock)
            {
                var keysToRemove = new List<HashCacheKey>();
                foreach (var kv in _cache)
                {
                    if (string.Equals(kv.Key.Path, filePath, StringComparison.OrdinalIgnoreCase))
                        keysToRemove.Add(kv.Key);
                }
                foreach (var k in keysToRemove)
                    _cache.Remove(k);
            }
        }

        /// <summary>
        /// Clear all cached hashes.
        /// </summary>
        public static void Clear()
        {
            lock (_lock)
            {
                _cache.Clear();
            }
        }

        /// <summary>
        /// Get current cache size (for testing).
        /// </summary>
        public static int Count
        {
            get
            {
                lock (_lock) { return _cache.Count; }
            }
        }
    }
}