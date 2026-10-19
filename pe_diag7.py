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
    secs.append((name, vsz, vaddr, raw))
    print(f"Section {i}: {name:8s} VA={hex(vaddr)} VSZ={hex(vsz)} RAW={hex(raw)}")

def rva_to_raw(rva):
    for name, vsz, vaddr, raw in secs:
        if rva >= vaddr and rva < vaddr + vsz:
            return rva - vaddr + raw
    return None

dd_base = opt + 96
res_rva = struct.unpack_from('=I', d, dd_base + 2*8)[0]
res_sz = struct.unpack_from('=I', d, dd_base + 2*8 + 4)[0]
print(f"\nResource Dir: RVA={hex(res_rva)} Size={hex(res_sz)}")
res_raw = rva_to_raw(res_rva)
print(f"  -> Raw offset {hex(res_raw) if res_raw else 'N/A'}")

if res_raw:
    stack = [(res_raw, 0)]
    while stack:
        rbase, depth = stack.pop()
        num_named = struct.unpack_from('=H', d, rbase+12)[0]
        num_id = struct.unpack_from('=H', d, rbase+14)[0]
        total = num_named + num_id
        ind = "  " * depth
        print(f"{ind}ResourceDir at {hex(rbase)}: named={num_named} id={num_id} total={total}")
        ebase = rbase + 16
        for i in range(total):
            name_or_id = struct.unpack_from('=I', d, ebase + i*8)[0]
            value = struct.unpack_from('=I', d, ebase + i*8 + 4)[0]
            is_data = (value & 0x80000000) != 0
            child_rva = value & 0x7FFFFFFF
            child_raw = rva_to_raw(child_rva)
            if not is_data:
                print(f"{ind}  Entry {i}: ID/name={name_or_id} -> dir at RVA {hex(child_rva)} raw={hex(child_raw) if child_raw else 'N/A'}")
                if child_raw:
                    stack.append((child_raw, depth+1))
            else:
                print(f"{ind}  Entry {i}: ID/name={name_or_id} -> data at RVA {hex(child_rva)} raw={hex(child_raw) if child_raw else 'N/A'}")
                if child_raw:
                    data_rva = struct.unpack_from('=I', d, child_raw)[0]
                    data_sz = struct.unpack_from('=I', d, child_raw+4)[0]
                    data_raw = rva_to_raw(data_rva)
                    print(f"{ind}    DATA_ENTRY: RVA={hex(data_rva)} Size={hex(data_sz)} Raw={hex(data_raw) if data_raw else 'N/A'}")
                    if data_raw and data_sz > 0:
                        snippet = d[data_raw:data_raw+min(data_sz, 200)]
                        if b'<assembly' in snippet or b'<?xml' in snippet or b'supportedOS' in snippet:
                            sys.stdout.buffer.write(f"{ind}    [MANIFEST DETECTED] ".encode() + snippet[:100] + b"\n")
                        else:
                            sys.stdout.buffer.write(f"{ind}    Content: ".encode() + snippet[:80] + b"\n")
