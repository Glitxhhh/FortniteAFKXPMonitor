#!/usr/bin/env python3
"""
Pulls the current Fortnite app icon from its Google Play listing into
Assets/Icon.png, but only when the picture actually changed (pixel compare,
so Google re-encoding the same image never causes a commit).

Usage: python scripts/fetch-play-icon.py [--dry-run]
Writes `changed=true|false` to $GITHUB_OUTPUT when running in Actions.
Requires Pillow: pip install pillow
"""
import io
import os
import re
import sys
import urllib.request
from pathlib import Path
from urllib.parse import urlparse

from PIL import Image

PAGE = "https://play.google.com/store/apps/details?id=com.epicgames.fortnite&hl=en&gl=US"
CDN_HOST = "play-lh.googleusercontent.com"
UA = {"User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/124 Safari/537.36"}


def get(url: str) -> bytes:
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=30) as r:
        return r.read()


def find_icon_base(html: str) -> str:
    # og:image is the app icon; fall back to the <img alt="Icon image"> tag.
    patterns = [
        r'property="og:image"\s+content="([^"]+)"',
        r'<img[^>]*src="([^"]+)"[^>]*alt="Icon image"',
    ]
    for p in patterns:
        m = re.search(p, html)
        if m and urlparse(m.group(1)).hostname == CDN_HOST:
            # drop any size/format suffix (=s0-br30, =w240-h480, ...) and ask for a 512px PNG
            return re.sub(r"=[^=/]*$", "", m.group(1))
    raise SystemExit("Could not find the app icon on the Play Store page")


def set_output(changed: bool) -> None:
    out = os.environ.get("GITHUB_OUTPUT")
    if out:
        with open(out, "a", encoding="utf-8") as f:
            f.write(f"changed={'true' if changed else 'false'}\n")


def main() -> int:
    dry = "--dry-run" in sys.argv
    dest = Path(__file__).resolve().parent.parent / "Assets" / "Icon.png"

    base = find_icon_base(get(PAGE).decode("utf-8", "replace"))
    url = f"{base}=s512"
    print(f"Icon URL: {url}")

    new = Image.open(io.BytesIO(get(url)))
    new.load()
    new = new.convert("RGBA")

    # Refuse anything that doesn't look like a real icon (error page, tiny placeholder, blank).
    if new.width != new.height or new.width < 256:
        raise SystemExit(f"Unexpected icon size {new.size}; keeping the current icon")
    if new.getchannel("A").getextrema()[1] == 0 or len(new.convert("RGB").resize((16, 16)).getcolors(256)) < 8:
        raise SystemExit("Downloaded icon looks blank; keeping the current icon")

    if dest.exists():
        old = Image.open(dest).convert("RGBA")
        # compare raw bytes: ImageChops.difference().getbbox() only looks at alpha, so opaque icons always "matched"
        if old.size == new.size and old.tobytes() == new.tobytes():
            print("Icon has not changed.")
            set_output(False)
            return 0

    print(f"Icon changed ({new.width}x{new.height}).")
    if not dry:
        new.save(dest, optimize=True)
    set_output(True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
