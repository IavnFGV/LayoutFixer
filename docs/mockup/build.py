"""Puts the data and the font of busy-garden into one page: python -X utf8 build.py <folder of busy-garden>"""
import base64
import pathlib
import sys

here = pathlib.Path(__file__).parent
data = pathlib.Path(sys.argv[1]) / "data"
page = (here / "iris.src.html").read_text(encoding="utf8")
font = "data:font/ttf;base64," + base64.b64encode((data / "fonts/Onest.ttf").read_bytes()).decode()
for mark, text in {"/*FONT*/": font, "/*DATA*/": (data / "data.js").read_text(encoding="utf8"), "/*RAYS*/": (data / "rays.js").read_text(encoding="utf8")}.items():
    assert page.count(mark) == 1, mark
    page = page.replace(mark, text)
(here / "iris.html").write_text(page, encoding="utf8", newline="\n")
