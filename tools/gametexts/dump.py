"""Dump the game's string tables, one JSON file per language: {"Table/Entry": "text"}.

  uv run --with UnityPy python -I tools/gametexts/dump.py ~/sfk-rig/game ~/sfk-rig/game-texts

The tables are Unity Localization assets in the game's addressable bundles. The shared bundle
holds each table's entry names; each language's bundle holds the texts by entry id.
"""
import json
import re
import sys
from pathlib import Path

import UnityPy


def main(game, out):
    bundles = Path(game) / "Super Fantasy Kingdom_Data" / "StreamingAssets" / "aa" / "StandaloneWindows64"
    out = Path(out)
    out.mkdir(parents=True, exist_ok=True)
    shared = bundles / "localization-assets-shared_assets_all.bundle"
    names = {}  # shared table path id -> (collection name, {entry id: key})
    env = UnityPy.load(str(shared))
    for obj in env.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        tree = obj.read_typetree()
        if "m_TableCollectionName" in tree and "m_Entries" in tree:
            names[obj.path_id] = (tree["m_TableCollectionName"], {e["m_Id"]: e["m_Key"] for e in tree["m_Entries"]})
    by_collection = {name: entries for name, entries in names.values()}
    for path in sorted(bundles.glob("localization-string-tables-*_assets_all.bundle")):
        code = re.findall(r"\(([a-z-]+)\)", path.name)[-1]
        texts = {}
        env = UnityPy.load(str(path))
        for obj in env.objects:
            if obj.type.name != "MonoBehaviour":
                continue
            tree = obj.read_typetree()
            if "m_TableData" not in tree:
                continue
            shared_ref = tree.get("m_SharedData", {}).get("m_PathID")
            collection, keys = names.get(shared_ref, (None, None))
            if collection is None:
                # The table's name is "<Collection>_<code>": find its collection by that.
                table_name = tree.get("m_Name", "")
                collection = table_name.rsplit("_", 1)[0]
                keys = by_collection.get(collection, {})
            for entry in tree["m_TableData"]:
                key = keys.get(entry["m_Id"], str(entry["m_Id"]))
                texts[f"{collection}/{key}"] = entry["m_Localized"]
        target = out / f"{code}.json"
        target.write_text(json.dumps(dict(sorted(texts.items())), ensure_ascii=False, indent=1), encoding="utf-8")
        print(f"{code}: {len(texts)} texts")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
