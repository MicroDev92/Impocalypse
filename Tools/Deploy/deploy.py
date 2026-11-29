"""Deploys the latest WebGL build to Vercel.

    python -I Tools/Deploy/deploy.py          preview deployment (private test URL)
    python -I Tools/Deploy/deploy.py --prod   production (the public URL you share)

Copies Build/Impocalypse-WebBuild into Build/vercel-site next to vercel.json,
then runs the Vercel CLI there. Build/ is git-ignored, so the site folder (and the
.vercel link the CLI keeps inside it) never reaches the repo. The first run links
the folder to the "impocalypse" project, creating it if needed.

Make the WebGL build in Unity first; this script only ships what is there.
"""
import os
import shutil
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
BUILD = os.path.join(ROOT, "Build", "Impocalypse-WebBuild")
SITE = os.path.join(ROOT, "Build", "vercel-site")
PROJECT = "impocalypse"


def run(*args):
    print("> vercel", " ".join(args))
    # shell=True so Windows finds vercel.cmd / the native vercel.exe on PATH.
    subprocess.run(" ".join(["vercel", *args]), cwd=SITE, shell=True, check=True)


def main():
    if not os.path.isfile(os.path.join(BUILD, "index.html")):
        sys.exit(f"No WebGL build at {BUILD} - build it in Unity first.")

    os.makedirs(SITE, exist_ok=True)
    # Replace everything except the CLI's project link.
    for name in os.listdir(SITE):
        if name == ".vercel":
            continue
        path = os.path.join(SITE, name)
        shutil.rmtree(path) if os.path.isdir(path) else os.remove(path)
    shutil.copytree(BUILD, SITE, dirs_exist_ok=True)
    shutil.copy2(os.path.join(HERE, "vercel.json"), SITE)

    if not os.path.isdir(os.path.join(SITE, ".vercel")):
        run("link", "--yes", "--project", PROJECT)

    run("deploy", "--yes", *(["--prod"] if "--prod" in sys.argv else []))


if __name__ == "__main__":
    main()
