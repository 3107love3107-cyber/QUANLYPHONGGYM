"""
Vá cờ CET_COMPAT trong PE Debug Directory của csc.exe / VBCSCompiler.exe.
Dùng cho máy Windows 10 chưa có bản vá CET (lỗi "Your Windows doesn't fully support CET")
khi build bằng .NET SDK 10. Script chỉ tác động lên bản sao Roslyn trong .toolchain/roslyn.
"""
import os
import shutil
import struct
import sys


def rva_to_offset(rva, sections):
    for va, vsize, raw_ptr, raw_size in sections:
        if va <= rva < va + max(vsize, raw_size):
            return raw_ptr + (rva - va)
    raise ValueError(f"RVA {rva:#x} không thuộc section nào")


def patch(path):
    data = bytearray(open(path, "rb").read())
    if data[:2] != b"MZ":
        raise ValueError("Không phải file PE")
    pe = struct.unpack_from("<I", data, 0x3C)[0]
    if data[pe:pe + 4] != b"PE\0\0":
        raise ValueError("Không phải file PE")
    num_sections = struct.unpack_from("<H", data, pe + 6)[0]
    opt_size = struct.unpack_from("<H", data, pe + 20)[0]
    opt = pe + 24
    magic = struct.unpack_from("<H", data, opt)[0]
    dd_off = opt + (112 if magic == 0x20B else 96)
    dbg_rva, dbg_size = struct.unpack_from("<II", data, dd_off + 6 * 8)
    if dbg_rva == 0 or dbg_size == 0:
        return 0

    sec_off = opt + opt_size
    sections = []
    for i in range(num_sections):
        s = sec_off + i * 40
        vsize, va, raw_size, raw_ptr = struct.unpack_from("<IIII", data, s + 8)
        sections.append((va, vsize, raw_ptr, raw_size))

    off = rva_to_offset(dbg_rva, sections)
    patched = 0
    for i in range(dbg_size // 28):
        e = off + i * 28
        typ, size, addr, ptr = struct.unpack_from("<IIII", data, e + 12)
        if typ == 20 and ptr and size:  # IMAGE_DEBUG_TYPE_EX_DLLCHARACTERISTICS
            data[ptr:ptr + size] = b"\x00" * size
            patched += 1
    if patched:
        with open(path, "wb") as f:
            f.write(data)
    return patched


def main():
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    sdk = sys.argv[1] if len(sys.argv) > 1 else "10.0.401"
    src = os.path.join(os.environ.get("ProgramFiles", r"C:\Program Files"), "dotnet", "sdk", sdk, "Roslyn", "bincore")
    dst = os.path.join(root, ".toolchain", "roslyn")
    if not os.path.isdir(src):
        print("Không tìm thấy Roslyn:", src)
        sys.exit(1)
    if not os.path.isdir(dst):
        print("Đang sao chép Roslyn vào .toolchain/roslyn ...")
        shutil.copytree(src, dst)
    for name in ("csc.exe", "VBCSCompiler.exe"):
        p = os.path.join(dst, name)
        if os.path.exists(p):
            n = patch(p)
            print(f"{name}: đã vá {n} mục CET_COMPAT")
    print("Hoàn tất. Build lại bằng: dotnet build GymPro.sln")


if __name__ == "__main__":
    main()
