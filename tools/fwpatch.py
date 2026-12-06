#!/usr/bin/env python3
"""fwpatch.py - Stadia firmware binary patch tool (XOR + zlib).

Generates a small differential patch between the original firmware and a
modified image, or applies such a patch to a locally obtained original image.
This lets a distribution ship only the patch (a few KB) instead of the full
1 MB firmware, which contains Google's copyrighted content.

Usage:
  python fwpatch.py generate <base.bin> <mod.bin> <out.fwpatch>
  python fwpatch.py apply <base.bin> <patch.fwpatch> <out.bin>
  python fwpatch.py verify <file> <expected-sha256>

Patch format:
  b"FWD1" + zlib.compress(base XOR mod, 9)
"""

import hashlib
import sys
import zlib

MAGIC = b"FWD1"
BLOCK = 1 << 20


def sha256_file(path):
    digest = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(BLOCK), b""):
            digest.update(chunk)
    return digest.hexdigest()


def cmd_generate(base_path, mod_path, out_path):
    with open(base_path, "rb") as f:
        base = f.read()
    with open(mod_path, "rb") as f:
        mod = f.read()
    if len(base) != len(mod):
        raise SystemExit("error: base and modified images differ in size")
    xor = bytes(x ^ y for x, y in zip(base, mod))
    payload = MAGIC + zlib.compress(xor, 9)
    with open(out_path, "wb") as f:
        f.write(payload)
    changed = sum(1 for v in xor if v)
    print("base   : %s  %s" % (len(base), sha256_file(base_path)))
    print("mod    : %s  %s" % (len(mod), sha256_file(mod_path)))
    print("patch  : %s bytes (%d changed bytes, %.2f%%)" % (
        len(payload), changed, 100.0 * changed / max(1, len(base))))
    print("output : %s" % out_path)
    print("apply  : python fwpatch.py apply <original %s> %s <output.bin>" % (
        "base", out_path))
    return 0


def cmd_apply(base_path, patch_path, out_path):
    with open(base_path, "rb") as f:
        base = f.read()
    with open(patch_path, "rb") as f:
        patch = f.read()
    if not patch.startswith(MAGIC):
        raise SystemExit("error: not a fwpatch file (bad magic)")
    xor = zlib.decompress(patch[len(MAGIC):])
    if len(xor) != len(base):
        raise SystemExit("error: patch does not match this base image (%d vs %d bytes)" % (
            len(xor), len(base)))
    mod = bytes(x ^ y for x, y in zip(base, xor))
    with open(out_path, "wb") as f:
        f.write(mod)
    print("output : %s  %s" % (out_path, hashlib.sha256(mod).hexdigest()))
    return 0


def cmd_verify(path, expected):
    actual = sha256_file(path)
    ok = actual.lower() == expected.lower()
    print("%s  %s" % (actual, path))
    print("expected: %s" % expected.lower())
    print("result  : %s" % ("OK" if ok else "MISMATCH"))
    return 0 if ok else 1


def main(argv):
    if len(argv) < 2:
        print(__doc__)
        return 2
    cmd = argv[1]
    if cmd == "generate" and len(argv) == 5:
        return cmd_generate(argv[2], argv[3], argv[4])
    if cmd == "apply" and len(argv) == 5:
        return cmd_apply(argv[2], argv[3], argv[4])
    if cmd == "verify" and len(argv) == 4:
        return cmd_verify(argv[2], argv[3])
    print(__doc__)
    return 2


if __name__ == "__main__":
    sys.exit(main(sys.argv))
