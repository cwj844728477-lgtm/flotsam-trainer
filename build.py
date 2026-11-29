"""Build the plugin against an installed Windows Mono copy of Flotsam."""
import argparse
from pathlib import Path
import subprocess


def main():
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("game_dir", type=Path, help="Folder containing Flotsam.exe")
    args.add_argument("csc", type=Path, help="Path to Roslyn tasks/net472/csc.exe")
    opt = args.parse_args()
    root = Path(__file__).resolve().parent
    game, compiler = opt.game_dir.resolve(), opt.csc.resolve()
    managed = game / "Flotsam_Data" / "Managed"
    core = game / "BepInEx" / "core"
    refs = [managed / (name + ".dll") for name in (
        "mscorlib", "System", "System.Core", "netstandard", "Assembly-CSharp",
        "UnityEngine", "UnityEngine.CoreModule", "UnityEngine.IMGUIModule",
        "UnityEngine.InputLegacyModule", "UnityEngine.TextRenderingModule",
    )] + [core / (name + ".dll") for name in (
        "BepInEx.Core", "BepInEx.Unity.Mono", "0Harmony",
    )]
    for path in [compiler, *refs]:
        if not path.is_file():
            args.error(f"Missing file: {path}")
    output = root / "dist" / "BepInEx" / "plugins" / "HermesFlotsamTrainer.dll"
    output.parent.mkdir(parents=True, exist_ok=True)
    sources = [root / "src" / name for name in ("Plugin.cs", "Patches.cs")]
    subprocess.run([str(compiler), "-nologo", "-noconfig", "-nostdlib+",
                    "-target:library", "-langversion:latest", "-optimize+",
                    f"-out:{output}", *(f"-r:{path}" for path in refs),
                    *(str(path) for path in sources)], cwd=root, check=True)
    print(output)


if __name__ == "__main__":
    main()
