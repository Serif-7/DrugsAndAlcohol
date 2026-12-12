"""Copy clips from an Ogre .skeleton animation library into this mod's own clip file, renamed.

    python tools/copy-clips.py <library.skeleton> <out.skeleton> <library clip>=<new name> [...]

The output starts with the library's skeleton (everything before its first ANIMATION chunk, byte for byte: tracks apply by bone
handle), then each picked ANIMATION chunk (0x4000) under its new name, its length fixed. Kenshi's BONE chunks (0x2000) store a length
that leaves out the bone's name, so they are stepped over by name plus length.
"""
import struct
import sys

HEADER, BONE, ANIMATION = 0x1000, 0x2000, 0x4000


def chunks(data):
    """Yield (id, start, end, name) for each top-level chunk after the file header."""
    pos = data.index(b'\n') + 1
    while pos < len(data):
        cid, length = struct.unpack_from('<HI', data, pos)
        name_end = data.find(b'\n', pos + 6)
        name = data[pos + 6:name_end].decode('utf-8', 'replace') if cid in (BONE, ANIMATION) else ''
        end = pos + length + (len(name.encode()) + 1 if cid == BONE else 0)
        yield cid, pos, end, name
        pos = end


def clips(data):
    """The library's clips by name: (start, end) of each ANIMATION chunk."""
    return {name: (start, end) for cid, start, end, name in chunks(data) if cid == ANIMATION}


def renamed(data, start, end, new_name):
    """The ANIMATION chunk at start..end under new_name, its stored length fixed."""
    old_name_end = data.index(b'\n', start + 6)
    body = data[old_name_end:end]  # '\n', clip length, tracks
    name = new_name.encode()
    return struct.pack('<HI', ANIMATION, 6 + len(name) + len(body)) + name + body


def main(library, out, picks):
    data = open(library, 'rb').read()
    found = clips(data)
    first = min(start for start, _ in found.values())
    parts = [data[:first]]
    for pick in picks:
        source, new_name = pick.split('=', 1)
        if source not in found: sys.exit(f'{library} has no clip {source}')
        parts.append(renamed(data, *found[source], new_name))
    open(out, 'wb').write(b''.join(parts))
    print(out, sum(map(len, parts)), 'bytes', len(picks), 'clips')


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2], sys.argv[3:])
