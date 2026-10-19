import struct, sys

exe = 'Portable/1MoreClick.exe'
d = open(exe, 'rb').read()
e = struct.unpack_from('=I', d, 0x3C)[0]
opt = e + 24
ns = struct.unpack_from('=H', d, e+6)[0]
optsz = struct.unpack_from('=H', d, e+20)[0]
st = e + 24 + optsz

secs = []
for i in range(ns):
    vsz = struct.unpack_from('=I', d, st+i*40+8)[0]
    vaddr = struct.unpack_from('=I', d, st+i*40+12)[0]
    raw = struct.unpack_from('=I', d, st+i*40+20)[0]
    secs.append((vaddr, vsz, raw))

def rva_to_raw(rva):
    for va, sz, r in secs:
        if rva >= va and rva < va + sz:
            return rva - va + r
    return None

# Import directory
dd = opt + 96
imp_rva = struct.unpack_from('=I', d, dd + 8)[0]
imp_raw = rva_to_raw(imp_rva)
print(f"Import table at RVA {hex(imp_rva)} -> raw {hex(imp_raw)}")

i = 0
while True:
    base = imp_raw + i * 20
    ilt = struct.unpack_from('=I', d, base)[0]
    name_rva = struct.unpack_from('=I', d, base + 12)[0]
    iat = struct.unpack_from('=I', d, base + 16)[0]
    if name_rva == 0 and ilt == 0:
        break
    name_raw = rva_to_raw(name_rva)
    dll = d[name_raw:name_raw+256].split(b'\x00')[0].decode('ascii', errors='replace')
    print(f"\n  DLL: {dll} (ILT={hex(ilt)}, IAT={hex(iat)})")

    # Parse ILT for function names
    ilt_raw = rva_to_raw(ilt)
    j = 0
    while True:
        thunk_data = struct.unpack_from('=I', d, ilt_raw + j*4)[0]
        if thunk_data == 0:
            break
        if thunk_data & 0x80000000:
            # Ordinal import
            print(f"    [{j}] Ordinal import #{thunk_data & 0x7FFFFFFF}")
        else:
            # Name pointer
            name_ptr_raw = rva_to_raw(thunk_data)
            if name_ptr_raw:
                hint = struct.unpack_from('=H', d, name_ptr_raw)[0]
                func_bytes = d[name_ptr_raw+2:name_ptr_raw+256]
                func_name = func_bytes.split(b'\x00')[0].decode('ascii', errors='replace')
                print(f"    [{j}] Hint={hint} Name={func_name}")
        j += 1
    i += 1

# Check entry point stub
ep = struct.unpack_from('=I', d, opt+16)[0]
ep_raw = rva_to_raw(ep)
print(f"\nEntry point VA={hex(ep)} raw={hex(ep_raw)}")
print(f"  Stub bytes: {d[ep_raw:ep_raw+16].hex()}")
# FF 25 = JMP [DWORD] - standard .NET stub
if d[ep_raw] == 0xFF and d[ep_raw+1] == 0x25:
    print("  -> JMP [ptr] stub (standard .NET Framework _CorExeMain thunk)")

