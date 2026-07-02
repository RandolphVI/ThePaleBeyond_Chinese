# mod_src/tools/test_merge_translations.py
from merge_translations import merge

def test_ui_wins_on_conflict():
    ink = {"Start": "开始A", "Quit": "退出"}
    ui = {"Start": "开始B"}
    out = merge(ink, ui)
    assert out["Start"] == "开始B"   # UI 优先
    assert out["Quit"] == "退出"     # Ink 独有保留

def test_skip_key_equals_value_and_empty():
    ink = {"OK": "OK", "Blank": "", "Good": "好"}
    out = merge(ink, {})
    assert "OK" not in out       # key==value 跳过
    assert "Blank" not in out    # 空值跳过
    assert out["Good"] == "好"
