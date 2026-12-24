"""Build the x64 runtime from a *verified local* Windows release. Python 3.9+, GNU strip."""
import argparse
import hashlib
import io
from pathlib import Path
import struct
import subprocess
import tarfile
import tempfile
from urllib.request import urlopen
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

RELEASE = 'reims-vgpu-2026-12-22.6f5b0c8-windows-x86_64'
SHA256 = '97acb3bb49e17a51a483af4284364641e787863e3dfd049dc823bae6da77c2a3'
PROGRAMS = {'bin/reims-ctl.exe', 'bin/reims-util.exe', 'qemu/bin/qemu-img.exe',
            'qemu/bin/qemu-system-x86_64.exe', 'qemu/bin/reims-vgpu-compile.exe'}

# OpenCore and OcBinaryData match the precise inputs reims-util expects.
ASSETS = {
    RELEASE+'.zip': (SHA256, 'https://github.com/steelbrain/reims-vgpu/releases/download/2026-12-22.6f5b0c8/'+RELEASE+'.zip'),
    'OpenCore-1.0.8-RELEASE.zip': (
        '2011e8b7216ecb2645d97ea710df965947edd406846e92050b9bc4190be6d27b',
        'https://github.com/acidanthera/OpenCorePkg/releases/download/1.0.8/OpenCore-1.0.8-RELEASE.zip'),
    'OcBinaryData-32500d5e3313f11cad00351ba1c6f9a4aa6cb0f7.zip': (
        '1ced15b42352a3a6c1b76ca95951f337fa79899acfb4ed80f329191716623741',
        'https://github.com/acidanthera/OcBinaryData/archive/32500d5e3313f11cad00351ba1c6f9a4aa6cb0f7.zip'),
    'ovmf.deb': ('78e0d54df11fc77406cb7a0bc9a39e5bca6d1cbe06556b91d9a73491c52decdf',
                 'https://deb.debian.org/debian/pool/main/e/edk2/ovmf_2025.02-8+deb13u1_all.deb')
}


def fetch(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for name, (digest, url) in ASSETS.items():
        target = folder/name
        if target.exists():
            continue
        with urlopen(url, timeout=120) as response, tempfile.TemporaryDirectory(dir=folder) as tmp:
            h = hashlib.sha256()
            f = Path(tmp)/name
            with f.open('wb') as out:
                for chunk in iter(lambda: response.read(1024*1024), b''):
                    out.write(chunk)
                    h.update(chunk)
            if h.hexdigest() != digest:
                raise ValueError(name + ': wrong SHA-256')
            f.replace(target)


def boot_files(assets):
    for name, (digest, _) in ASSETS.items():
        if name == RELEASE+'.zip':
            continue
        data = (assets/name).read_bytes()
        if hashlib.sha256(data).hexdigest() != digest:
            raise ValueError(name + ': wrong SHA-256')
        if name.endswith('.zip'):
            yield 'cache/reims-util/'+name, data
            continue
        # Read only the three known files from the verified Debian ar archive.
        pos = 8
        while pos < len(data):
            size = int(data[pos+48:pos+58])
            if data[pos:pos+16].rstrip() == b'data.tar.xz':
                with tarfile.open(fileobj=io.BytesIO(data[pos+60:pos+60+size]), mode='r:xz') as tar:
                    for key in ('CODE', 'VARS'):
                        yield 'boot/OVMF_'+key+'.fd', tar.extractfile(
                            './usr/share/OVMF/OVMF_'+key+'_4M.fd').read()
                    yield 'boot/OVMF-License.txt', tar.extractfile('./usr/share/doc/ovmf/copyright').read()
                break
            pos += 60 + size + size % 2
        else:
            raise ValueError('OVMF firmware missing')


def mapped_sections(data):
    """Check x64 PE entry point, image base, data directories and every non-debug section."""
    pe = struct.unpack_from('<I', data, 60)[0]
    magic, arch, count = struct.unpack_from('<IHH', data, pe)
    opt = pe + 24
    if (magic, arch, data[opt:opt+2]) != (0x4550, 0x8664, b'\x0b\x02'):
        raise ValueError('expected PE32+ x64')
    dirs = data[opt+112:opt+240]
    if any(dirs[32:40]):
        raise ValueError('refusing to strip a signed image')
    result = [data[opt+16:opt+40], data[opt+68:opt+72], dirs]
    table = opt + struct.unpack_from('<H', data, pe + 20)[0]
    for i in range(count):
        name, size, addr, raw, start, flags = struct.unpack_from(
            '<8sIIII12xI', data, table + 40*i)
        if name.startswith(b'/'):  # long COFF names in this release are DWARF sections
            if not flags & 0x02000000:
                raise ValueError('unexpected non-discardable section')
            continue
        digest = hashlib.sha256(data[start:start+min(size, raw)]).digest()
        result.append((name, addr, size, flags, digest))
    return result


def keep(name):
    if name.lower().endswith('.exe'):
        return name in PROGRAMS
    if name.startswith(('guest/prebuilt-arm64e/', 'qemu/share/edk2-aarch64-',
                        'qemu/share/edk2-loongarch64-', 'qemu/share/edk2-riscv64-')):
        return False
    return True


def pack(assets, dest, strip):
    src = assets/(RELEASE+'.zip')
    dest.mkdir(exist_ok=True, parents=True)
    manifest = {}
    with src.open('rb') as stream, tempfile.TemporaryDirectory() as tmp:
        digest = hashlib.sha256()
        for chunk in iter(lambda: stream.read(1024*1024), b''):
            digest.update(chunk)
        if digest.hexdigest() != SHA256:
            raise ValueError('wrong release SHA-256')
        with ZipFile(stream) as upstream, ZipFile(dest/'runtime.zip', 'w') as output:
            for info in sorted(upstream.infolist(), key=lambda i: i.filename):
                if info.is_dir():
                    continue
                prefix, name = info.filename.split('/', 1)
                if prefix != RELEASE or not name or '..' in name.split('/') or '\\' in name:
                    raise ValueError(info.filename)
                if not keep(name):
                    continue
                data = upstream.read(info)
                if name in PROGRAMS:
                    before = mapped_sections(data)
                    binary = Path(tmp)/'input.exe'
                    binary.write_bytes(data)
                    subprocess.run([strip, '--strip-all', str(binary)], check=True)
                    data = binary.read_bytes()
                    if mapped_sections(data) != before:
                        raise ValueError('loadable image changed: '+name)
                manifest[name] = hashlib.sha256(data).hexdigest()
                output.writestr(ZipInfo(name), data, compress_type=ZIP_DEFLATED, compresslevel=6)
            for name, data in boot_files(assets):
                manifest[name] = hashlib.sha256(data).hexdigest()
                output.writestr(ZipInfo(name), data, compress_type=ZIP_DEFLATED, compresslevel=6)
        required = PROGRAMS | {'LICENSE','THIRD-PARTY.txt','VERSION','third-party/qemu/COPYING'}
        if not required.issubset(manifest):
            raise ValueError('missing required components')
    lines = ''.join(digest+'  '+path+'\n' for path, digest in manifest.items())
    (dest/'runtime.sha256').write_bytes(lines.encode('utf-8'))
    print(len(manifest), 'components;', (dest/'runtime.zip').stat().st_size, 'bytes')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets', type=Path, default=Path('build/assets'))
    parser.add_argument('--fetch', action='store_true', help='download missing, pinned build inputs')
    parser.add_argument('--output', type=Path, default=Path('build'))
    parser.add_argument('--strip', default='strip')
    args = parser.parse_args()
    if args.fetch:
        fetch(args.assets)
    pack(args.assets, args.output, args.strip)
