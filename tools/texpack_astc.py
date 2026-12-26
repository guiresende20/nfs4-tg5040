#!/usr/bin/env python3
"""Converte um texture pack de NFS4 (PNG/DDS + pack.ini) para KTX1 ASTC LDR (4x4, 6x6 ou 8x8) com mipmaps,
pronto para o PowerVR GE8300 do TrimUI Smart Pro (GL_KHR_texture_compression_astc_ldr).

Requisitos no PC:
  - astcenc no PATH (https://github.com/ARM-software/astc-encoder)
  - Pillow (pip install pillow) para gerar a cadeia de mipmaps

Uso:
  python tools/texpack_astc.py <pasta_pack_origem> <pasta_pack_destino> [--block 6x6] [--quality medium] [--max-size 1024]
"""
import argparse
import os
import shutil
import struct
import subprocess
import sys
import tempfile

ASTC_GL_FMT = {
    "4x4": (4, 4, 0x93B0),
    "6x6": (6, 6, 0x93B4),
    "8x8": (8, 8, 0x93B7),
}


def write_ktx1(dst_path: str, gl_internal_fmt: int, w: int, h: int, levels: list[bytes]) -> None:
    magic = b"\xabKTX 11\xbb\r\n\x1a\n"
    header = struct.pack(
        "<13I",
        0x04030201,       # endianness
        0,                # glType (compressed)
        1,                # glTypeSize
        0,                # glFormat (compressed)
        gl_internal_fmt,  # glInternalFormat
        0x1908,           # glBaseInternalFormat = GL_RGBA
        w,
        h,
        0,                # pixelDepth (2D)
        0,                # numberOfArrayElements
        1,                # numberOfFaces
        len(levels),      # numberOfMipmapLevels
        0,                # bytesOfKeyValueData
    )
    os.makedirs(os.path.dirname(dst_path), exist_ok=True)
    with open(dst_path, "wb") as f:
        f.write(magic)
        f.write(header)
        for data in levels:
            f.write(struct.pack("<I", len(data)))
            f.write(data)
            pad = (4 - (len(data) % 4)) % 4
            if pad:
                f.write(b"\x00" * pad)


def encode_astc_ktx(src_png: str, dst_ktx: str, astcenc: str, block: str, quality: str, max_size: int) -> None:
    from PIL import Image

    bx, by, gl_fmt = ASTC_GL_FMT[block]
    im = Image.open(src_png).convert("RGBA")
    w, h = im.size
    while w > max_size or h > max_size:
        w = max(1, w // 2)
        h = max(1, h // 2)
        im = im.resize((w, h), Image.Resampling.LANCZOS)

    levels: list[bytes] = []
    lw, lh = w, h
    cur = im
    with tempfile.TemporaryDirectory() as tmp:
        lv = 0
        while True:
            png_lv = os.path.join(tmp, f"lv{lv}.png")
            astc_lv = os.path.join(tmp, f"lv{lv}.astc")
            cur.save(png_lv)
            cmd = [astcenc, "-cl", png_lv, astc_lv, block, f"-{quality}", "-silent"]
            subprocess.run(cmd, check=True)
            raw = open(astc_lv, "rb").read()
            if len(raw) < 16 or struct.unpack_from("<I", raw, 0)[0] != 0x5CA1AB13:
                raise RuntimeError(f"astcenc gerou arquivo invalido para {src_png}")
            levels.append(raw[16:])
            if lw == 1 and lh == 1:
                break
            lw = max(1, lw // 2)
            lh = max(1, lh // 2)
            cur = cur.resize((lw, lh), Image.Resampling.LANCZOS)
            lv += 1

    write_ktx1(dst_ktx, gl_fmt, w, h, levels)


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("src", help="Pasta do texture pack de origem (contendo pack.ini)")
    ap.add_argument("dst", help="Pasta de destino para o pack ASTC")
    ap.add_argument("--block", choices=sorted(ASTC_GL_FMT), default="6x6", help="Tamanho do bloco ASTC (padrao: 6x6)")
    ap.add_argument("--quality", choices=("fastest", "fast", "medium", "thorough"), default="medium")
    ap.add_argument("--max-size", type=int, default=1024, help="Dimensao maxima em pixels (padrao: 1024)")
    ap.add_argument("--astcenc", default=shutil.which("astcenc") or "astcenc", help="Caminho do executavel astcenc")
    args = ap.parse_args()

    ini_src = os.path.join(args.src, "pack.ini")
    if not os.path.isfile(ini_src):
        sys.exit(f"ERRO: pack.ini nao encontrado em {args.src}")
    if shutil.which(args.astcenc) is None and not os.path.isfile(args.astcenc):
        sys.exit("ERRO: astcenc nao encontrado no PATH (instale o ARM astc-encoder ou passe --astcenc)")

    os.makedirs(args.dst, exist_ok=True)
    out_lines: list[str] = []
    converted = copied = 0
    for raw_line in open(ini_src, "r", encoding="utf-8", errors="replace"):
        stripped = raw_line.strip()
        if stripped.lower().startswith("file") and "=" in stripped:
            k, v = raw_line.split("=", 1)
            rel = v.split(";")[0].strip()
            src_file = os.path.join(args.src, rel.replace("/", os.sep))
            ext = os.path.splitext(rel)[1].lower()
            # texturas pintadas de carros precisam ficar em PNG (tp_paint altera os pixels na CPU)
            is_paint = "paint" in rel.lower()
            if os.path.isfile(src_file) and ext in (".png", ".dds") and not is_paint:
                rel_ktx = os.path.splitext(rel)[0] + ".ktx"
                dst_ktx = os.path.join(args.dst, rel_ktx.replace("/", os.sep))
                encode_astc_ktx(src_file, dst_ktx, args.astcenc, args.block, args.quality, args.max_size)
                out_lines.append(f"{k}= {rel_ktx}\n")
                converted += 1
                continue
            elif os.path.isfile(src_file):
                dst_file = os.path.join(args.dst, rel.replace("/", os.sep))
                os.makedirs(os.path.dirname(dst_file), exist_ok=True)
                shutil.copy2(src_file, dst_file)
                copied += 1
        out_lines.append(raw_line)

    with open(os.path.join(args.dst, "pack.ini"), "w", encoding="utf-8", newline="\n") as f:
        f.writelines(out_lines)
    print(f"Concluido: {converted} texturas convertidas para ASTC {args.block} (.ktx), {copied} copiadas -> {args.dst}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
