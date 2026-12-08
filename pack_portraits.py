"""Give the approved v0.28 portrait textures explicit game resource mappings."""
from argparse import ArgumentParser
from hashlib import md5, sha256
from io import BytesIO
from pathlib import Path
from struct import pack, unpack, unpack_from
from zipfile import ZipFile

CURRENT_PACK_SHA256 = "f4abe71ba3d3ca0b99d7eea75448dfed5154f022ad52e08f92c078332ce92916"
PRIOR_PACK_SHA256 = "1c9642349976571a6913a323858f29f0910ab0cbda54992cafb1384401d8addd"


def prior_portraits(data):
    reader = BytesIO(data)
    base, directory = unpack_from("<QQ", data, 24)
    reader.seek(directory)
    files = {}
    count, = unpack("<I", reader.read(4))
    for _ in range(count):
        width, = unpack("<I", reader.read(4))
        name = reader.read(width).rstrip(b"\0").decode()
        offset, size = unpack("<QQ", reader.read(16))
        checksum = reader.read(16)
        flags, = unpack("<I", reader.read(4))
        content = data[base + offset:base + offset + size]
        assert flags == 0 and md5(content).digest() == checksum
        files[name] = content
    return files


def build_pack(files):
    base = 128
    data = bytearray()
    directory = bytearray(pack("<I", len(files)))
    for path, content in sorted(files.items()):
        name = path.encode("utf-8")
        name += bytes(-len(name) % 4)
        directory += pack("<I", len(name)) + name + pack("<QQ", len(data), len(content))
        directory += md5(content).digest() + pack("<I", 0)
        data += content
        data += bytes(-len(data) % 32)
    header = pack("<4sIIIIIQQ", b"GDPC", 3, 4, 5, 1, 2, base, base + len(data))
    return header.ljust(base, b"\0") + data + directory


def upgrade_pack(data):
    old = prior_portraits(data)
    files = {"HeadOnlySkin.cs": old["HeadOnlySkin.cs"]}
    for name in ("char_select_fool", "char_select_fool_locked"):
        source = f"images/packed/character_select/{name}.png"
        target = f".godot/imported/naifrog_{name}.ctex"
        original, = (key for key in old if key.startswith(f".godot/imported/{name}.png-"))
        files[target] = old[original]
        files[source + ".import"] = (
            '[remap]\n\nimporter="texture"\ntype="CompressedTexture2D"\n'
            f'path="res://{target}"\n\n[deps]\n\n'
            f'source_file="res://{source}"\ndest_files=["res://{target}"]\n'
        ).encode("utf-8")
    return build_pack(files)


def main():
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("release_zip", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()

    with ZipFile(args.release_zip) as archive:
        data = archive.read("fool_yellow_archer/fool_yellow_archer.pck")
    if sha256(data).hexdigest() == PRIOR_PACK_SHA256:
        data = upgrade_pack(data)
    if sha256(data).hexdigest() != CURRENT_PACK_SHA256:
        parser.error("Expected the original v0.28.0 or v0.29.0 install ZIP.")

    args.output.parent.mkdir(parents=True, exist_ok=True)
    if not args.output.exists() or args.output.read_bytes() != data:
        args.output.write_bytes(data)
    print(f"{CURRENT_PACK_SHA256}  {args.output}")


if __name__ == "__main__":
    main()
