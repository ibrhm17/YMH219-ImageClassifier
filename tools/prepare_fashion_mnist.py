"""Create the included training set, test set and PNG samples from Fashion-MNIST."""

import argparse
import base64
import gzip
import hashlib
import random
import struct
import urllib.request
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SOURCE = (
    "https://raw.githubusercontent.com/zalandoresearch/fashion-mnist/"
    "b2617bb6d3ffa2e429640350f613e3291e10b141/data/fashion/"
)
HASHES = {
    "train-images-idx3-ubyte.gz": "3aede38d61863908ad78613f6a32ed271626dd12800ba2636569512369268a84",
    "train-labels-idx1-ubyte.gz": "a04f17134ac03560a47e3764e11b92fc97de4d1bfaf8ba1a3aa29af54cc90845",
    "t10k-images-idx3-ubyte.gz": "346e55b948d973a97e58d2351dde16a484bd415d4595297633bb08f03db6a073",
    "t10k-labels-idx1-ubyte.gz": "67da17c76eaffca5446c3361aaab5c3cd6d1c2608764d35dfb1850b086bf8dd5",
}
CLASSES = {
    1: ("Pantolon", "pantolon.png"),
    7: ("Spor ayakkabı", "spor-ayakkabi.png"),
    8: ("Çanta", "canta.png"),
}
SIDE = 28
PIXEL_COUNT = SIDE * SIDE


def read_source(cache, name):
    path = cache / name
    if path.exists():
        compressed = path.read_bytes()
    else:
        with urllib.request.urlopen(SOURCE + name, timeout=60) as response:
            compressed = response.read()

    if hashlib.sha256(compressed).hexdigest() != HASHES[name]:
        raise ValueError(f"Fashion-MNIST dosyasının SHA-256 değeri eşleşmedi: {path}")
    if not path.exists():
        path.write_bytes(compressed)
    return gzip.decompress(compressed)


def read_subset(cache, split, count_per_class):
    image_data = read_source(cache, f"{split}-images-idx3-ubyte.gz")
    label_data = read_source(cache, f"{split}-labels-idx1-ubyte.gz")
    image_magic, image_count, height, width = struct.unpack_from(">4I", image_data)
    label_magic, label_count = struct.unpack_from(">2I", label_data)
    if (image_magic, label_magic, height, width) != (2051, 2049, SIDE, SIDE):
        raise ValueError("Fashion-MNIST IDX başlığı geçersiz.")
    if image_count != label_count or len(label_data) != 8 + label_count:
        raise ValueError("Fashion-MNIST etiket sayısı geçersiz.")
    if len(image_data) != 16 + image_count * PIXEL_COUNT:
        raise ValueError("Fashion-MNIST görsel sayısı geçersiz.")

    rng = random.Random(219)
    examples = []
    for label, (name, _) in CLASSES.items():
        indices = [index for index, value in enumerate(label_data[8:]) if value == label]
        for index in rng.sample(indices, count_per_class):
            start = 16 + index * PIXEL_COUNT
            examples.append((name, image_data[start : start + PIXEL_COUNT]))
    rng.shuffle(examples)
    return examples


def write_dataset(path, examples):
    with path.open("wb") as target, gzip.GzipFile(fileobj=target, mode="wb", mtime=0) as output:
        for name, pixels in examples:
            output.write(name.encode("utf-8") + b"\t" + base64.b64encode(pixels) + b"\n")


def write_sample(path, pixels):
    def chunk(kind, content):
        checksum = zlib.crc32(kind + content)
        return struct.pack(">I", len(content)) + kind + content + struct.pack(">I", checksum)

    scanlines = b"".join(b"\0" + pixels[start : start + SIDE] for start in range(0, PIXEL_COUNT, SIDE))
    header = struct.pack(">IIBBBBB", SIDE, SIDE, 8, 0, 0, 0, 0)
    png = b"\x89PNG\r\n\x1a\n"
    png += chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(scanlines)) + chunk(b"IEND", b"")
    path.write_bytes(png)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--cache", type=Path, default=ROOT / ".fashion-mnist-cache")
    args = parser.parse_args()
    args.cache.mkdir(parents=True, exist_ok=True)
    (ROOT / "data").mkdir(exist_ok=True)
    (ROOT / "samples").mkdir(exist_ok=True)

    training = read_subset(args.cache, "train", 900)
    testing = read_subset(args.cache, "t10k", 300)
    write_dataset(ROOT / "data" / "train.tsv.gz", training)
    write_dataset(ROOT / "data" / "test.tsv.gz", testing)
    for name, filename in CLASSES.values():
        pixels = next(pixels for label, pixels in testing if label == name)
        write_sample(ROOT / "samples" / filename, pixels)

    print(f"{len(training)} eğitim, {len(testing)} test görseli ve üç PNG örneği oluşturuldu.")


if __name__ == "__main__":
    main()
