"""The checks the public repo's release workflow runs before it zips anything (.github/release_checks.py there, copied
from .build/release_checks.py by the release skill). The same file runs before anything goes public: in every 2.0+ build
(build_pkgs.sh, on the commit built), on the working tree before /release's gate, and on the public clone before /release
pushes it. A check that only failed in the workflow would leave a published release and tag without zips.

usage: python3 -I release_checks.py --free <dir> --downloader <dir> --tag <tag> --repo <owner/name> [--skip-versions]
  --free        the free package: Mochie/ in the public repo, Package~ in the dev repo
  --downloader  the Mochie Pro downloader: ProDownloader/ in the public repo, .build/pro-downloader/package in the dev repo
  --tag         the release's tag (v2.0 for 2.0.0)
  --skip-versions  only the patron guard and the package names (beta builds, whose versions and links are the beta's)

Fails on:
- the tag doesn't match the free package's version (a tag can drop a trailing .0: v2.0 for 2.0.0), or its changelogUrl
  isn't this release's page
- the downloader isn't com.mochie.pro at the free package's version, needing com.mochie.shaders >= it, so updating Mochie
  Pro in VCC updates the free package too
- rights-reserved text in any text file of either folder (binary files are skipped: Header_Font.ttf's built-in copyright
  has the phrase)
- anything in the downloader but its scripts, asmdefs, manifest and their metas
- a patron-only file or folder name in the free package. Names only, never code, and only names no free file shares (the
  free Depth Light.prefab shares Blindness's). When FREE_EXCLUDE in build_pkgs.sh gains a name, add it here too
"""
import argparse, fnmatch, json, os, sys

PATRON_NAMES = [
    # 1.x names of the Pro shaders and their includes
    "*uber x*", "*particles x*", "*sfx x*", "sfxx*", "usx*", "particlexfeatures*", "particleoutline*", "*tess*",
    # patron-only shaders and the Screen FX Pro textures
    "*taken*", "*corruption*", "*splat*", "dots.png*", "glitch (8x8)*", "rain (8x8)*", "screentear*",
    # the Blindness/Blackout and X-Ray packages
    "*blindness*", "*blackout*", "vision sphere*", "*x-ray*", "*xray*", "*from mesh frame*", "border.psd*",
    # 2.0 Pro names
    "* pro.*", "* pro *", "*profeatures*", "*progeom*", "*propasses*", "*pro.cginc*", "*prohooks*", "*prostructs*", "*promaps*",
    "underwaterparticles*", "*godrays*", "*god rays*", "*meniscus*", "*promigration*", "*fft*",
    "waterdecal*", "water decal*", "waterocean*", "watershore.*", "watershorewaves*", "watershorebaker*", "*shore waves*",
    "*foam trail*", "waterfoamtrail*", "waterparticles*", "waterwireframe*",
    # Skybox Pro's presets and textures
    "pro presets*", "mackerel sky*", "aurora.*", "altocumulus*", "planets.*", "sunny morning*",
    # the Swimming System
    "*swimming*", "*water sound*", "dunk head*", "head resurface*",
]
# Patron names, except the free old-install cleanup's list of old Patrons GUIDs
PATRON_WORD, PATRON_WORD_OK = "*patron*", "oldpatronsfiles.txt*"
DOWNLOADER_FILES = (".cs", ".asmdef", ".meta")
HEADER = b"all rights reserved"

ap = argparse.ArgumentParser()
ap.add_argument("--free", required=True); ap.add_argument("--downloader", required=True)
ap.add_argument("--tag", required=True); ap.add_argument("--repo", required=True)
ap.add_argument("--skip-versions", action="store_true")
a = ap.parse_args()

errors = []

def manifest(folder, what):
    try:
        with open(os.path.join(folder, "package.json"), encoding="utf-8") as fh:
            return json.load(fh)
    except (OSError, ValueError) as e:
        errors.append(f"can't read {what}'s package.json: {e}")
        return {}

def walk(top):
    """Every file and folder under top, as (path relative to top, name, is a file)"""
    for d, dirs, files in os.walk(top):
        dirs.sort()
        for n in dirs + sorted(files):
            yield os.path.relpath(os.path.join(d, n), top).replace(os.sep, "/"), n, n in files

for folder in (a.free, a.downloader):
    if not os.path.isdir(folder):
        sys.exit(f"ERROR: no folder {folder}")
free, pro = manifest(a.free, "the free package"), manifest(a.downloader, "the downloader")
if free and free.get("name") != "com.mochie.shaders":
    errors.append(f"the free package's package.json is {free.get('name')}, not com.mochie.shaders")
if pro and pro.get("name") != "com.mochie.pro":
    errors.append(f"the downloader's package.json is {pro.get('name')}, not com.mochie.pro")

if not a.skip_versions and free and pro:
    version, tag = free.get("version", ""), a.tag[1:] if a.tag.startswith("v") else a.tag
    if tag != version and tag + ".0" != version:
        errors.append(f"tag {a.tag} doesn't match the free package's version {version}")
    want = f"https://github.com/{a.repo}/releases/tag/{a.tag}"
    if free.get("changelogUrl") != want:
        errors.append(f"changelogUrl is {free.get('changelogUrl')}, should be {want}")
    if pro.get("version") != version:
        errors.append(f"the downloader is version {pro.get('version')}, should be {version} like the free package")
    dep = (pro.get("vpmDependencies") or {}).get("com.mochie.shaders")
    if dep != ">=" + version:
        errors.append(f"the downloader needs com.mochie.shaders {dep}, should be >={version}")

# Rights-reserved text in either folder. A file counts as binary when its first 32 KB has a NUL byte, like grep -I
for folder in (a.free, a.downloader):
    for rel, name, is_file in walk(folder):
        if not is_file: continue
        with open(os.path.join(folder, rel), "rb") as fh:
            data = fh.read()
        if b"\0" not in data[:32768] and HEADER in data.lower():
            errors.append(f"rights-reserved text in {os.path.basename(os.path.normpath(folder))}/{rel}")

for rel, name, is_file in walk(a.downloader):
    if is_file and name != "package.json" and not name.endswith(DOWNLOADER_FILES):
        errors.append(f"the downloader holds {rel}, which isn't one of its scripts, asmdefs, manifest or metas")

for rel, name, is_file in walk(a.free):
    n = name.lower()
    if any(fnmatch.fnmatchcase(n, p) for p in PATRON_NAMES) or (fnmatch.fnmatchcase(n, PATRON_WORD) and not fnmatch.fnmatchcase(n, PATRON_WORD_OK)):
        errors.append(f"patron-only name in the free package: {rel}")

if errors:
    actions = os.environ.get("GITHUB_ACTIONS") == "true"
    for e in errors:
        print(("::error::" if actions else "ERROR: ") + e, file=sys.stdout if actions else sys.stderr)
    sys.exit(1)
print(f"Release checks passed for {a.tag}" + (" (patron guard and package names only)" if a.skip_versions else "")
      + f": {sum(1 for _ in walk(a.free))} free entries, {sum(1 for _ in walk(a.downloader))} downloader entries")
