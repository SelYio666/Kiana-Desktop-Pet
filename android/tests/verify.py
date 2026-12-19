"""Validate the release without a device. Requires Pillow."""
from io import BytesIO
from pathlib import Path
import sys
from zipfile import ZipFile
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
MOVES = 'yawn stretch stomp twirl cry peek music pillow wave hair sit fly'.split()
BASE = 'idle pat sleep lift heart cat'.split()
FORMS = ['q', 'full', 'desk']


def check(apk, lite):
    with ZipFile(apk) as z:
        assert z.testzip() is None
        names = set(z.namelist())
        assert all(chr(92) not in f for f in names)
        assert ('assets/wardrobe.png' in names) != lite
        assert 'assets/walk.png' in names
        required = {'q-mini'}
        for form in FORMS:
            required.update((form + '-base', form + '-wave'))
            for sheet in ('reactions', 'guess', 'daily'):
                required.update(f'{form}-{sheet}-{i}' for i in range(8))
        for stem in required:
            assert f'assets/{stem}.static.webp' in names, stem
        if not lite:
            assert z.read('assets/wardrobe.png') == (ROOT / 'wardrobe.png').read_bytes()
        count = frames = 0
        for form in FORMS:
            for pose in BASE + MOVES:
                stem = form + '-' + pose
                name = 'assets/' + stem + '.webp'
                if pose in MOVES:
                    assert 'assets/' + stem + '.preview.webp' in names
                    if lite:
                        assert name not in names
                        continue
                    assert z.read(name) == (ROOT / 'extra' / (stem + '.webp')).read_bytes()
                with Image.open(BytesIO(z.read(name))) as im:
                    assert im.n_frames >= 4 and im.mode == 'RGBA', name
                    length = 0
                    for i in range(im.n_frames):
                        im.seek(i)
                        im.load()
                        length += im.info['duration']
                        if i in (0, im.n_frames // 2, im.n_frames - 1):
                            lo, hi = im.getextrema()[3]
                            assert lo < 10 and hi > 200, name
                    if pose in MOVES:
                        assert 4000 <= length <= 5000, (name, length)
                    frames += im.n_frames
                    count += 1
        print(Path(apk).name, count, 'animations,', frames, 'frames decoded')


if __name__ == '__main__':
    check(sys.argv[1], '--lite' in sys.argv)
