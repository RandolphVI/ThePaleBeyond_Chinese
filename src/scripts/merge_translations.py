# mod_src/tools/merge_translations.py
import json, os

def merge(ink: dict, ui: dict) -> dict:
    """合并 ink + ui 为 texts；UI 冲突优先；跳过空值与 key==value。"""
    out = {}
    for src in (ink, ui):  # ui 后写 → 冲突时覆盖 ink
        for k, v in src.items():
            if not k or not v:
                continue
            if k == v:
                continue
            out[k] = v
    return out

def _load(path: str) -> dict:
    with open(path, "r", encoding="utf-8") as f:
        return json.load(f)

def main():
    base = os.path.join(
        os.path.dirname(__file__), "..", "..",
        "BepInEx", "plugins", "PaleBeyondChinese", "translations")
    ink = _load(os.path.join(base, "ink_strings_zhcn.json"))
    ui = _load(os.path.join(base, "ui_strings_zhcn.json"))
    texts = merge(ink, ui)
    doc = {"_meta": {"collect_untranslated": False, "version": "1.2"}, "texts": texts}
    out_path = os.path.join(
        os.path.dirname(__file__), "..", "..",
        "BepInEx", "plugins", "PaleBeyondChinese", "translations.json")
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump(doc, f, ensure_ascii=False, indent=0)
    print(f"Merged {len(texts)} entries -> {out_path}")

if __name__ == "__main__":
    main()
