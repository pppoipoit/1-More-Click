import struct, sys

exe = 'Portable/1MoreClick.exe'
d = open(exe, 'rb').read()

# DOS header
e_lfanew = struct.unpack_from('=I', d, 0x3C)[0]
print(f"e_lfanew = {hex(e_lfanew)}")

# PE header (DOS + e_lfanew -> PE signature + COFF header)
pe = e_lfanew
sig = struct.unpack_from('=I', d, pe)[0]
machine = struct.unpack_from('=H', d, pe+4)[0]
num_sec = struct.unpack_from('=H', d, pe+6)[0]
opt_size = struct.unpack_from('=H', d, pe+20)[0]
magic = struct.unpack_from('=H', d, pe+24)[0]
dll_chars = struct.unpack_from('=H', d, pe+94)[0]
num_rva = struct.unpack_from('=H', d, pe+116)[0]

print(f"Machine = {hex(machine)} (x86=0x14c, x64=0x8664)")
print(f"NumberOfSections = {num_sec}")
print(f"Magic = {hex(magic)} (PE32=0x10b, PE32+=0x20b)")
print(f"SizeOfOptionalHeader = {opt_size}")
print(f"NumberOfRvaAndSizes = {num_rva}")
print(f"DllCharacteristics = {hex(dll_chars)}")
print(f"  CF(0x4000) = {hex(dll_chars & 0x4000)}")
print(f"  DB(0x0100) = {hex(dll_chars & 0x0100)}")
print(f"  NX(0x0400) = {hex(dll_chars & 0x0400)}")

# OS / Subsystem versions (PE32 layout, optional header starts at pe+24)
maj_os = struct.unpack_from('=H', d, pe+24+60)[0]
min_os = struct.unpack_from('=H', d, pe+24+62)[0]
maj_sub = struct.unpack_from('=H', d, pe+24+68)[0]
min_sub = struct.unpack_from('=H', d, pe+24+70)[0]
subsys = struct.unpack_from('=H', d, pe+24+68+8)[0]
print(f"MajorOperatingSystemVersion = {maj_os}")
print(f"MinorOperatingSystemVersion = {min_os}")
print(f"MajorSubsystemVersion = {maj_sub}")
print(f"MinorSubsystemVersion = {min_sub}")
print(f"Subsystem = {subsys} (2=GUI, 3=Console)")

# Checksum (PE32 optional header, pe+24 + 64 bytes = pe+88)
checksum = struct.unpack_from('=I', d, pe+88)[0]
print(f"CheckSum = {hex(checksum)} (0 = unset)")

# COM/.NET descriptor (data directory index 14, each entry 8 bytes: RVA, SIZE)
dd_base = pe + 24 + opt_size - num_rva * 8  # data dirs start before the 0xE0 fields end
# Actually for PE32: optional header is 224 bytes (0xE0), data dirs start at offset 96 from opthdr start
opt = pe + 24
dd_start = opt + 96
com_rva = struct.unpack_from('=I', d, dd_start + 14*8)[0]
com_size = struct.unpack_from('=I', d, dd_start + 14*8 + 4)[0]
print(f"COM RVA = {hex(com_rva)}, COM Size = {hex(com_size)}")

# Section table: starts right after optional header = pe + 24 + opt_size
st = pe + 24 + opt_size
com_raw = None
for i in range(num_sec):
    name = d[st+i*40 : st+i*40+8].rstrip(b'\x00').decode('ascii', errors='replace')
    vsize = struct.unpack_from('=I', d, st+i*40+8)[0]
    vaddr = struct.unpack_from('=I', d, st+i*40+12)[0]
    raw_ptr = struct.unpack_from('=I', d, st+i*40+20)[0]
    raw_sz = struct.unpack_from('=I', d, st+i*40+24)[0]
    print(f"Section {i}: name={name} VA={hex(vaddr)} VSize={hex(vsize)} RAW={hex(raw_ptr)} RSize={hex(raw_sz)}")
    if com_rva >= vaddr and com_rva < vaddr + vsize:
        com_raw = com_rva - vaddr + raw_ptr
        print(f"  -> COM descriptor at raw offset {hex(com_raw)}")

# Parse COM header (IMAGE_COR20_HEADER, 72 bytes)
if com_raw:
    cb = struct.unpack_from('=I', d, com_raw)[0]
    maj = struct.unpack_from('=H', d, com_raw+4)[0]
    minr = struct.unpack_from('=H', d, com_raw+6)[0]
    ver_rva = struct.unpack_from('=I', d, com_raw+8)[0]
    ver_size = struct.unpack_from('=I', d, com_raw+12)[0]
    print(f"Cor20Header cb = {hex(cb)}")
    print(f"MajorRuntimeVersion = {maj}")
    print(f"MinorRuntimeVersion = {minr}")
    print(f"MetaData RVA = {hex(ver_rva)}, Size = {hex(ver_size)}")
    # metadata version string: at ver_rva (if in .text) -> convert to raw
    if com_raw:
        for i in range(num_sec):
            vsize = struct.unpack_from('=I', d, st+i*40+8)[0]
            vaddr = struct.unpack_from('=I', d, st+i*40+12)[0]
            raw_ptr = struct.unpack_from('=I', d, st+i*40+20)[0]
            if ver_rva >= vaddr and ver_rva < vaddr + vsize:
                md_raw = ver_rva - vaddr + raw_ptr
                # IMAGE_META_DATA: sig(4), verlen(4), reserved(4), ver(2), flags(2)... wait
                # Actually meta data header: Signature(4), MajorVersion(2), MinorVersion(2), Reserved(4), Length(4), VersionString
                sig2 = struct.unpack_from('=I', d, md_raw)[0]
                ver_len = struct.unpack_from('=I', d, md_raw+4)[0]
                ver_str_len = struct.unpack_from('=I', d, md_raw+8)[0]
                ver_str = d[md_raw+12 : md_raw+12+ver_str_len].rstrip(b'\x00').decode('ascii', errors='replace')
                print(f"MetaData Signature = {hex(sig2)} (expect 0x424A5342 'BSJB')")
                print(f"MetaData MajorVersion = {struct.unpack_from('=H', d, md_raw+2)[0]}")
                print(f"MetaData MinorVersion = {struct.unpack_from('=H', d, md_raw+4-2+0)[0]}")
                print(f"MetaData VersionStringLength = {ver_str_len}")
                print(f"MetaData VersionString = '{ver_str}'")
                break

# Manifest supportedOS GUIDs
p = d.find(b'supportedOS')
if p > 0:
    chunk = d[p-300 : p+800]
    sys.stdout.buffer.write(b"\n--- MANIFEST SUPPORTED_OS SECTION ---\n")
    sys.stdout.buffer.write(chunk + b"\n")
