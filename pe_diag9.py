import struct

exe = 'Portable/1MoreClick.exe'
d = open(exe, 'rb').read()
e = struct.unpack_from('=I', d, 0x3C)[0]
opt = e + 24
dc = struct.unpack_from('=H', d, opt+70)[0]
print(f"DllCharacteristics = {hex(dc)} = {bin(dc)}")
bits = {
    0x0020: "PREFER_X86_ARM64 or unknown",
    0x0040: "32BIT_REQUIRE_512KB_VA or unknown",
    0x0100: "NX_COMPAT",
    0x0200: "NO_ISOLATION",
    0x0400: "NO_SEH",
    0x0800: "DYNAMIC_BASE (ASLR)",
    0x1000: "unknown",
    0x2000: "unknown",
    0x4000: "GUARD_CF",
    0x8000: "TERMINAL_SERVER",
}
for bit, name in sorted(bits.items()):
    if dc & bit:
        print(f"  {hex(bit)}: SET ({name})")

# Also check global.json for SDK version pinning
import os
if os.path.exists('global.json'):
    print("\nglobal.json content:")
    print(open('global.json').read())
else:
    print("\nNo global.json found")
