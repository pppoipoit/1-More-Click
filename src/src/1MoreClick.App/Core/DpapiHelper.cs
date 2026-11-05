using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Windows DPAPI helper — encrypts/decrypts data using the current
    /// user's credentials. Blobs created here are valid ONLY on this
    /// machine for this user (which is exactly what we need for cross-machine compatibility).
    /// </summary>
    public static class DpapiHelper
    {
        // CryptProtectData flags
        private const int CRYPTPROTECT_UI_FORBIDDEN = 0x1;
        private const int CRYPTPROTECT_LOCAL_MACHINE = 0x4;

        [StructLayout(LayoutKind.Sequential)]
        private struct DATA_BLOB
        {
            public int cbData;
            public IntPtr pbData;
        }

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptProtectData(
            ref DATA_BLOB pDataIn,
            string szDataDescr,
            IntPtr pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            ref DATA_BLOB pDataOut);

        [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CryptUnprotectData(
            ref DATA_BLOB pDataIn,
            string szDataDescr,
            IntPtr pOptionalEntropy,
            IntPtr pvReserved,
            IntPtr pPromptStruct,
            int dwFlags,
            ref DATA_BLOB pDataOut);

        /// <summary>
        /// Encrypt plaintext bytes using DPAPI (current user scope).
        /// Returns the encrypted blob (includes DPAPI header).
        /// </summary>
        public static byte[] Protect(byte[] plaintext)
        {
            var inBlob = new DATA_BLOB();
            var outBlob = new DATA_BLOB();
            IntPtr pData = Marshal.AllocHGlobal(plaintext.Length);
            try
            {
                Marshal.Copy(plaintext, 0, pData, plaintext.Length);
                inBlob.cbData = plaintext.Length;
                inBlob.pbData = pData;

                if (!CryptProtectData(ref inBlob, null, IntPtr.Zero,
                    IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN,
                    ref outBlob))
                {
                    throw new CryptographicException(
                        "CryptProtectData failed: " + Marshal.GetLastWin32Error());
                }

                byte[] result = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, result, 0, outBlob.cbData);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(pData);
                if (outBlob.pbData != IntPtr.Zero)
                    Marshal.FreeHGlobal(outBlob.pbData);
            }
        }

        /// <summary>
        /// Decrypt a DPAPI blob. Returns null if decryption fails
        /// (e.g., blob from a different machine/user).
        /// </summary>
        public static byte[] Unprotect(byte[] encrypted)
        {
            var inBlob = new DATA_BLOB();
            var outBlob = new DATA_BLOB();
            IntPtr pData = Marshal.AllocHGlobal(encrypted.Length);
            try
            {
                Marshal.Copy(encrypted, 0, pData, encrypted.Length);
                inBlob.cbData = encrypted.Length;
                inBlob.pbData = pData;

                if (!CryptUnprotectData(ref inBlob, null, IntPtr.Zero,
                    IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN,
                    ref outBlob))
                {
                    return null; // Cannot decrypt (different machine/user)
                }

                byte[] result = new byte[outBlob.cbData];
                Marshal.Copy(outBlob.pbData, result, 0, outBlob.cbData);
                return result;
            }
            finally
            {
                Marshal.FreeHGlobal(pData);
                if (outBlob.pbData != IntPtr.Zero)
                    Marshal.FreeHGlobal(outBlob.pbData);
            }
        }

        /// <summary>
        /// Creates the plaintext for an "unchecked" CheckSetting blob.
        /// Same structure as CheckedBlob but with checked flag = 0 (unchecked).
        /// Structure (36 bytes):
        ///   Offset 0x00-0x0F: "#ACBlob\0" in UTF-16LE (16 bytes)
        ///   Offset 0x10-0x17: padding zeros (8 bytes)
        ///   Offset 0x18-0x1B: checked flag (00 00 00 00 = unchecked, 01 00 00 00 = checked)
        ///   Offset 0x1C-0x1F: padding zeros (4 bytes)
        ///   Offset 0x20-0x23: footer/checksum (E0 E0 7F 06)
        /// </summary>
        public static byte[] CreateUncheckedPlaintext()
        {
            // CheckedBlob structure with checked flag = 0 (UNCHECKED)
            byte[] plaintext = new byte[] {
                0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00,  // "#ACB" UTF-16LE
                0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00,  // "lob\0" UTF-16LE
                0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00,  // padding
                0x00,0x00,0x00,0x00,                        // checked flag = 0 (UNCHECKED)
                0x00,0x00,0x00,0x00,                        // padding
                0xE0,0xE0,0x7F,0x06                         // footer
            };
            return plaintext;
        }

        /// <summary>
        /// Creates the plaintext for a "checked" CheckSetting blob.
        /// Structure (36 bytes) with checked flag = 1.
        /// </summary>
        public static byte[] CreateCheckedPlaintext()
        {
            byte[] plaintext = new byte[] {
                0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00,  // "#ACB" UTF-16LE
                0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00,  // "lob\0" UTF-16LE
                0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00,  // padding
                0x01,0x00,0x00,0x00,                        // checked flag = 1 (CHECKED)
                0x00,0x00,0x00,0x00,                        // padding
                0xE0,0xE0,0x7F,0x06                         // footer
            };
            return plaintext;
        }

        /// <summary>
        /// Determines if a blob represents a "checked" (ON) state.
        /// </summary>
        /// <param name="blob">The blob to check.</param>
        /// <returns>True if checked (ON), false if unchecked (OFF), true if unknown/absent (safe default = ON).</returns>
        public static bool IsCheckedState(byte[] blob)
        {
            if (blob == null || blob.Length == 0)
                return true; // absent = factory = checked (ON)

            // 36-byte plaintext starting with #ACBlob = checked
            if (blob.Length == 36 &&
                blob[0] == 0x23 && blob[2] == 0x41 && blob[4] == 0x43)
            {
                // Check the checked flag at offset 0x18
                return blob.Length > 0x1B && blob[0x18] == 0x01;
            }

            // DPAPI blob (starts with 01 00 00 00 D0 8C 9D DF) = unchecked
            if (blob.Length > 24 &&
                blob[0] == 0x01 && blob[1] == 0x00 &&
                blob[4] == 0xD0 && blob[5] == 0x8C)
            {
                return false; // DPAPI blob = unchecked
            }

            // Unknown format = assume checked (safe default)
            return true;
        }
    }
}