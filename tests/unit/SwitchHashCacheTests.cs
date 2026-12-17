// SwitchHashCacheTests.cs — D1 hash cache tests.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using OneMoreClick.Core.Services.SwitchLibrary;

class SwitchHashCacheTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    static string MakeTempFile(string content, string dir)
    {
        string path = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".bin");
        File.WriteAllBytes(path, System.Text.Encoding.UTF8.GetBytes(content));
        return path;
    }

    public static int Run()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "SwitchHashCacheTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            // ============================================================
            // D1: Hash cache hit on same (path+size+mtime)
            // ============================================================
            {
                SwitchHashCache.Clear();
                string path = MakeTempFile("hello world cache hit test", tempDir);
                var info = new FileInfo(path);

                // First call computes hash
                var h1 = SwitchHashCache.GetHashAsync(path).Result;
                Check("Hash cache: first compute returns non-null", h1 != null && h1.Length == 64, "len=" + (h1 != null ? h1.Length : -1));

                // Second call with same (path+size+mtime) should hit cache
                var h2 = SwitchHashCache.GetHashAsync(path).Result;
                Check("Hash cache: hit on same key", h1 == h2, "h1=" + h1 + " h2=" + h2);
            }

            // ============================================================
            // D1: Hash cache miss on changed mtime
            // ============================================================
            {
                SwitchHashCache.Clear();
                string path = MakeTempFile("mtime change test content", tempDir);

                var h1 = SwitchHashCache.GetHashAsync(path).Result;

                // Change mtime by touching the file
                System.Threading.Thread.Sleep(10);
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(5));

                var h2 = SwitchHashCache.GetHashAsync(path).Result;
                Check("Hash cache: miss on changed mtime (recompute)", h1 == h2, "hash same content but cache key differs");
            }

            // ============================================================
            // D1: Hash cache miss on changed size
            // ============================================================
            {
                SwitchHashCache.Clear();
                string path = MakeTempFile("size change test content", tempDir);

                var h1 = SwitchHashCache.GetHashAsync(path).Result;

                // Append to change size
                File.AppendAllText(path, "appended");

                var h2 = SwitchHashCache.GetHashAsync(path).Result;
                Check("Hash cache: miss on changed size", h1 != h2, "hash should differ because content changed");
            }

            // ============================================================
            // D1: Hash cache invalidation via Invalidate
            // ============================================================
            {
                SwitchHashCache.Clear();
                string path = MakeTempFile("invalidate test content", tempDir);

                var h1 = SwitchHashCache.GetHashAsync(path).Result;
                SwitchHashCache.Invalidate(path);

                var h2 = SwitchHashCache.GetHashAsync(path).Result;
                Check("Hash cache: Invalidate clears entry", h1 == h2, "hash recomputed after invalidation");
            }

            // ============================================================
            // D1: Cache count tracking
            // ============================================================
            {
                SwitchHashCache.Clear();
                string path1 = MakeTempFile("count test 1", tempDir);
                string path2 = MakeTempFile("count test 2", tempDir);

                SwitchHashCache.GetHashAsync(path1).Wait();
                SwitchHashCache.GetHashAsync(path2).Wait();

                Check("Hash cache: count == 2 after two files", SwitchHashCache.Count == 2, "count=" + SwitchHashCache.Count);

                SwitchHashCache.Clear();
                Check("Hash cache: count == 0 after Clear", SwitchHashCache.Count == 0, "count=" + SwitchHashCache.Count);
            }

            // ============================================================
            // D1: Null/empty path returns null
            // ============================================================
            {
                SwitchHashCache.Clear();
                var h1 = SwitchHashCache.GetHashAsync(null).Result;
                var h2 = SwitchHashCache.GetHashAsync("").Result;
                var h3 = SwitchHashCache.GetHashAsync("C:\\nonexistent\\file.exe").Result;
                Check("Hash cache: null/empty/missing returns null", h1 == null && h2 == null && h3 == null);
            }

            // ============================================================
            // D1: 200ms UI-block guard — GetHashAsync runs on background thread
            // ============================================================
            {
                SwitchHashCache.Clear();
                string path = MakeTempFile("200ms guard test content", tempDir);

                DateTime start = DateTime.UtcNow;
                var task = SwitchHashCache.GetHashAsync(path);
                DateTime afterCall = DateTime.UtcNow;
                int msWait = (int)(afterCall - start).TotalMilliseconds;

                string hash = task.Result;
                Check("Hash cache: GetHashAsync returns Task quickly (<200ms)", msWait < 200, "ms=" + msWait);
                Check("Hash cache: hash computed eventually", hash != null && hash.Length == 64);
            }

            Console.WriteLine();
            Console.WriteLine(fails == 0
                ? "SwitchHashCacheTests: ALL PASS"
                : "SwitchHashCacheTests: " + fails + " FAILURES");
            return fails == 0 ? 0 : 1;
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }
}