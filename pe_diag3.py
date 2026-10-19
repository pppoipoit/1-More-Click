import struct

exe = 'Portable/1MoreClick.exe'
d = open(exe, 'rb').read()

e = struct.unpack_from('=I', d, 0x3C)[0]
opt = e + 24

def w(off):
    return struct.unpack_from('=H', d, opt+off)[0]

def dw(off):
    return struct.unpack_from('=I', d, opt+off)[0]

print("=== OPTIONAL HEADER (PE32) DUMP ===")
print(f"Magic               = {hex(w(0))}")
print(f"LinkerVersion       = {w(2) & 0xFF}.{w(3) & 0xFF}")
print(f"SizeOfCode          = {hex(dw(4))}")
print(f"SizeOfInitData      = {hex(dw(8))}")
print(f"SizeOfUninitData    = {hex(dw(12))}")
print(f"AddressOfEntryPoint = {hex(dw(16))}")
print(f"BaseOfCode          = {hex(dw(20))}")
print(f"BaseOfData          = {hex(dw(24))}")
print(f"ImageBase           = {hex(dw(28))}")
print(f"SectionAlignment    = {hex(dw(32))}")
print(f"FileAlignment       = {hex(dw(36))}")
print(f"MajOperatingSystem  = {w(40)}")
print(f"MinOperatingSystem  = {w(42)}")
print(f"MajImageVersion     = {w(44)}  <-- CRITICAL")
print(f"MinImageVersion     = {w(46)}  <-- CRITICAL")
print(f"MajSubsystemVersion = {w(48)}")
print(f"MinSubsystemVersion = {w(50)}")
print(f"Win32VersionValue   = {hex(dw(52))}")
print(f"SizeOfImage         = {hex(dw(56))}")
print(f"SizeOfHeaders       = {hex(dw(60))}")
print(f"CheckSum            = {hex(dw(64))}")
print(f"Subsystem           = {w(68)} (2=GUI,3=Console)")
print(f"DllCharacteristics  = {hex(w(70))}")
print(f"SizeOfStackReserve  = {hex(dw(72))}")
print(f"SizeOfStackCommit   = {hex(dw(76))}")
print(f"SizeOfHeapReserve   = {hex(dw(80))}")
print(f"SizeOfHeapCommit    = {hex(dw(84))}")
print(f"LoaderFlags         = {hex(dw(88))}")

print("\n=== COM20 HEADER DUMP ===")
com_rva = dw(96 + 14*8)  # data dir 14 = COM
com_size = dw(96 + 14*8 + 4)
print(f"COM RVA = {hex(com_rva)}, COM Size = {hex(com_size)}")

# convert RVA to raw
st = e + 24 + w(-2)  # SizeOfOptionalHeader
num_sec = w(-2)  # placeholder, will fix
# Actually use NumberOfSections from COFF header
num_sec = struct.unpack_from('=H', d, e+6)[0]
opt_size = struct.unpack_from('=H', d, e+20)[0]
st = e + 24 + opt_size  # section table starts after optional header

com_raw = None
for i in range(num_sec):
    vsize = struct.unpack_from('=I', d, st+i*40+8)[0]
    vaddr = struct.unpack_from('=I', d, st+i*40+12)[0]
    raw_ptr = struct.unpack_from('=I', d, st+i*40+20)[0]
    rsize = struct.unpack_from('=I', d, st+i*40+16)[0]
    name = d[st+i*40:st+i*40+8].rstrip(b'\x00').decode('ascii', errors='replace')
    print(f"  Section {i}: {name:8s} VA={hex(vaddr)} VSize={hex(vsize)} RAW={hex(raw_ptr)} RSize={hex(rsize)}")
    if com_rva >= vaddr and com_rva < vaddr + vsize:
        com_raw = com_rva - vaddr + raw_ptr
        print(f"    -> COM raw offset = {hex(com_raw)}")

if com_raw:
    cb = struct.unpack_from('=I', d, com_raw)[0]
    maj_rt = struct.unpack_from('=H', d, com_raw+4)[0]
    min_rt = struct.unpack_from('=H', d, com_raw+6)[0]
    md_rva = struct.unpack_from('=I', d, com_raw+8)[0]
    md_size = struct.unpack_from('=I', d, com_raw+12)[0]
    flags = struct.unpack_from('=I', d, com_raw+16)[0]
    entry = struct.unpack_from('=I', d, com_raw+20)[0]
    print(f"  cb                = {hex(cb)}")
    print(f"  MajorRuntimeVer   = {maj_rt}")
    print(f"  MinorRuntimeVer   = {min_rt}")
    print(f"  MetaData RVA      = {hex(md_rva)}")
    print(f"  MetaData Size     = {hex(md_size)}")
    print(f"  Flags             = {hex(flags)}")
    print(f"    IL_ONLY   (0x1) = {hex(flags & 0x1)}")
    print(f"    NATIVE_EXE (0x2) = {hex(flags & 0x2)}")
    print(f"    STRONG_NAME    = {hex(flags & 0x8)}")
    print(f"  EntryPoint        = {hex(entry)}")

# Look for .NET metadata version string
print("\n=== MANIFEST + METADATA ===")
idx = d.find(b'v4.0.30319')
if idx >= 0:
    print(f"Found 'v4.0.30319' at offset {hex(idx)}")
    print(f"  Context: {d[max(0,idx-20):idx+30]}")

# Dump full manifest
p = d.find(b'<?xml')
if p >= 0:
    q = d.find(b'</assembly>', p)
    if q > p:
        manifest = d[p:q+11]
        print("\n--- FULL MANIFEST ---")
        print(manifest.decode('utf-8', errors='replace'))
