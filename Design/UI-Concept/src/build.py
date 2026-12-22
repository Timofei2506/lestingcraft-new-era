#!/usr/bin/env python3
"""Собирает самодостаточный index.html: шрифты, арт и иконки инлайнятся как data: URI.

    python3 build.py            # -> ../index.html (единый файл для просмотра)
"""
import base64, mimetypes, os, re, pathlib

ROOT = pathlib.Path(__file__).resolve().parent
SRC = ROOT
OUT = ROOT.parent / 'index.html'
ASSETS = ROOT.parent / 'assets'

mimetypes.add_type('font/woff2', '.woff2')


def data_uri(p: pathlib.Path) -> str:
    mime = mimetypes.guess_type(p.name)[0] or 'application/octet-stream'
    return 'data:%s;base64,%s' % (mime, base64.b64encode(p.read_bytes()).decode())


def main() -> None:
    assets = {}
    for p in sorted(ASSETS.rglob('*')):
        if p.is_file():
            rel = p.relative_to(ASSETS.parent).as_posix()   # assets/...
            assets[rel] = data_uri(p)

    html = (SRC / 'index.html').read_text(encoding='utf-8')
    css = (SRC / 'styles.css').read_text(encoding='utf-8')
    model = (SRC / 'model.js').read_text(encoding='utf-8')
    app = (SRC / 'app.js').read_text(encoding='utf-8')

    def inline(text):
        for rel in sorted(assets, key=len, reverse=True):
            text = text.replace(rel, assets[rel])
        return text

    css, model, app, html = map(inline, (css, model, app, html))

    html = html.replace('<link rel="stylesheet" href="styles.css">', '<style>\n' + css + '\n</style>')
    html = re.sub(r'<script src="model\.js"></script>\s*<script src="app\.js"></script>',
                  '<script>\n' + model + '\n</script>\n<script>\n' + app + '\n</script>', html)
    OUT.write_text(html, encoding='utf-8')
    print('OK ->', OUT, round(OUT.stat().st_size / 1024 / 1024, 2), 'MB')


if __name__ == '__main__':
    main()
