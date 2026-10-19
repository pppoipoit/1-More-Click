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
    name = d[st+i*40:st+i*40+8].rstrip(b'\x00').decode('ascii', errors='replace')
    vsz = struct.unpack_from('=I', d, st+i*40+8)[0]
    vaddr = struct.unpack_from('=I', d, st+i*40+12)[0]
    raw = struct.unpack_from('=I', d, st+i*40+20)[0]
    rsize = struct.unpack_from('=I', d, st+i*40+16)[0]
    secs.append((name, vsz, vaddr, raw, rsize))
    print(f"Section {i}: {name:8s} VA={hex(vaddr)} VSZ={hex(vsz)} RAW={hex(raw)} RSize={hex(rsize)}")

def rva_to_raw(rva):
    for name, vsz, vaddr, raw, rsize in secs:
        if rva >= vaddr and rva < vaddr + vsz:
            return rva - vaddr + raw
    return None

dd_base = opt + 96
imp_rva = struct.unpack_from('=I', d, dd_base + 1*8)[0]
imp_sz = struct.unpack_from('=I', d, dd_base + 1*8 + 4)[0]
print(f"\nImportDescriptor: RVA={hex(imp_rva)} Size={hex(imp_sz)}")

imp_raw = rva_to_raw(imp_rva)
if imp_raw:
    print(f"  -> Raw offset {hex(imp_raw)}")
    i = 0
    while True:
        desc_rva = imp_raw + i * 20
        ilt_rva = struct.unpack_from('=I', d, desc_rva)[0]
        name_rva = struct.unpack_from('=I', d, desc_rva + 12)[0]
        thunk_rva = struct.unpack_from('=I', d, desc_rva + 16)[0]
        if name_rva == 0 and ilt_rva == 0:
            break
        name_raw = rva_to_raw(name_rva)
        if name_raw:
            raw_bytes = d[name_raw:name_raw+256]
            null_pos = raw_bytes.find(b'\x00')
            dll_name = raw_bytes[:null_pos].decode('ascii', errors='replace') if null_pos > 0 else raw_bytes[:20].hex()
        else:
            dll_name = '<invalid RVA>'
        sys.stdout.buffer.write(f"  DLL[{i}]: {dll_name}  (ILT={hex(ilt_rva)}, Thunk={hex(thunk_rva)})\n".encode('utf-8', errors='replace'))
        i += 1

entrypoint = struct.unpack_from('=I', d, opt+16)[0]
print(f"\nAddressOfEntryPoint VA = {hex(entrypoint)}")
ep_raw = rva_to_raw(entrypoint)
if ep_raw:
    print(f"  -> Raw offset {hex(ep_raw)}")
    stub = d[ep_raw:ep_raw+32]
    print(f"  First 16 bytes (hex): {stub[:16].hex()}")

print("\n=== DATA DIRECTORIES ===")
dd_names = ['Export','Import','Resource','Exception','Security','BaseReloc','Debug','Arch','GlobalPtr','TLS','LoadConfig','BoundImport','IAT','DelayImport','COM','.NET']
for idx in range(16):
    rva = struct.unpack_from('=I', d, dd_base + idx*8)[0]
    sz = struct.unpack_from('=I', d, dd_base + idx*8 + 4)[0]
    raw = rva_to_raw(rva)
    raw_str = hex(raw) if raw is not None else 'N/A (unmapped)'
    print(f"  [{idx:2d}] {dd_names[idx]:12s} RVA={hex(rva):10s} Size={hex(sz):8s} Raw={raw_str}")
