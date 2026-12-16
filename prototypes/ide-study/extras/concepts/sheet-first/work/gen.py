# Builds mockup.html and mockup-2.html from the real console output of the MyRpg engine.
# Run: python -I gen.py <work folder> <out folder>
import html
import re
import sys

work, out = sys.argv[1], sys.argv[2]


def read(path):
    with open(path, encoding="utf-8") as f:
        return f.read()


def parse_sheet(text):
    """The console's sheet: values in order, and features with their layer and lines."""
    values, features = [], []
    section = None
    current = None
    for line in text.splitlines():
        if line and not line.startswith(" "):
            section = line.strip()
            continue
        if section == "Values" and line.strip():
            name, value = line.split()
            values.append((name, value))
        elif section == "Features" and line.strip():
            if line.startswith("    "):
                current["lines"].append(line.strip())
            else:
                m = re.match(r"  (.+) \((.+)\)$", line)
                current = {"name": m.group(1), "layer": m.group(2), "lines": []}
                features.append(current)
    return values, features


e = html.escape

CSS = r"""
:root{
  --bg:#f2f1ed; --panel:#ffffff; --panel2:#faf9f6; --line:#e4e1d9; --line2:#efede7;
  --ink:#1d1c19; --ink2:#45423b; --muted:#77736a; --faint:#a39f95;
  --accent:#2c58cf; --accent-ink:#1f45ad; --accent-soft:#eaf0fd; --accent-line:#c6d4f5;
  --amber:#9a5a00; --amber-soft:#fdf4e3; --amber-line:#efd6a6;
  --green:#1f7547; --green-soft:#e5f3eb; --green-line:#bfe0cc;
  --red:#b23a2e; --red-soft:#fbedeb; --red-line:#f0cbc6;
  --violet:#6a45c0; --teal:#0d7468; --slate:#5d6676;
  --mono:"Cascadia Mono","Cascadia Code",Consolas,monospace;
  --ui:"Segoe UI Variable Text","Segoe UI Variable","Segoe UI",system-ui,sans-serif;
}
*{box-sizing:border-box;margin:0;padding:0}
html,body{width:1440px;height:900px;overflow:hidden;background:var(--bg);
  font:13px/1.45 var(--ui);color:var(--ink);-webkit-font-smoothing:antialiased}
code,.mono{font-family:var(--mono);font-size:11.5px}
a{color:inherit;text-decoration:none}
button{font:inherit}
.app{display:grid;grid-template-rows:48px 1fr 26px;height:900px}

/* top bar */
.top{background:#1a1917;color:#e9e7e1;display:flex;align-items:center;gap:14px;padding:0 14px 0 12px;
  border-bottom:1px solid #000}
.brand{display:flex;align-items:center;gap:9px;font-weight:600;font-size:14px;letter-spacing:.1px;color:#fff;
  padding-right:14px;border-right:1px solid #33312d;height:28px}
.brand small{font-weight:500;color:#8d8a82;font-size:11px;margin-left:2px}
.crumbs{display:flex;align-items:center;gap:7px;color:#a8a59c;font-size:13px}
.crumbs b{color:#fff;font-weight:600}
.crumbs .sep{color:#5c5a54}
.crumbs .pill{background:#3b2f12;color:#f3c66b;border:1px solid #6b5320;border-radius:20px;padding:1px 9px;font-size:11.5px;font-weight:600}
.search{margin-left:auto;display:flex;align-items:center;gap:8px;width:330px;height:30px;border-radius:7px;
  background:#262522;border:1px solid #3a3834;color:#8f8c84;padding:0 10px;font-size:12.5px}
.search kbd{margin-left:auto;font:11px var(--ui);color:#a9a69d;border:1px solid #47453f;border-radius:4px;padding:0 5px;background:#2e2d2a}
.rstat{display:flex;align-items:center;gap:7px;font-size:12px;color:#b9b6ad;white-space:nowrap}
.dot{width:8px;height:8px;border-radius:50%;background:#3ccf7d;box-shadow:0 0 0 3px rgba(60,207,125,.15)}
.btn{height:30px;border-radius:7px;padding:0 13px;display:inline-flex;align-items:center;gap:7px;font-size:12.5px;font-weight:600;
  border:1px solid var(--line);background:#fff;color:var(--ink);cursor:default;white-space:nowrap}
.btn.primary{background:var(--accent);border-color:var(--accent);color:#fff}
.btn.dark{background:#2a2926;border-color:#45433e;color:#eceae4}
.btn.ghost{background:transparent;border-color:transparent;color:var(--ink2)}
.btn.sm{height:26px;padding:0 10px;font-size:12px;border-radius:6px}

/* main layout */
.main{display:grid;min-height:0}
.col{min-height:0;overflow:hidden;background:var(--panel)}
.col.left{background:var(--panel2);border-right:1px solid var(--line)}
.col.right{border-left:1px solid var(--line);background:var(--panel)}
.col.center{background:var(--bg)}
.sect{padding:12px 14px 6px}
.sect h4{font-size:10.5px;letter-spacing:.9px;text-transform:uppercase;color:var(--muted);font-weight:650;
  display:flex;align-items:center;gap:6px;margin-bottom:8px}
.sect h4 .cnt{font-weight:600;color:var(--faint);letter-spacing:.3px}
.sect h4 .act{margin-left:auto;text-transform:none;letter-spacing:0;font-weight:600;color:var(--accent);font-size:11.5px}

/* party */
.who{display:flex;gap:10px;align-items:flex-start;padding:8px 9px;border-radius:8px;margin:0 -4px 3px;border:1px solid transparent}
.who.on{background:#fff;border-color:var(--line);box-shadow:0 1px 2px rgba(30,25,15,.05)}
.av{width:28px;height:28px;border-radius:7px;display:grid;place-items:center;font-weight:700;font-size:12px;color:#fff;flex:none}
.who .nm{font-weight:600;font-size:13px;display:flex;align-items:center;gap:6px}
.who .ly{font-size:11.5px;color:var(--muted);line-height:1.35;margin-top:1px}
.tag{font-size:10.5px;font-weight:650;border-radius:10px;padding:0 7px;line-height:17px;white-space:nowrap}
.tag.amber{background:var(--amber-soft);color:var(--amber);border:1px solid var(--amber-line)}
.tag.green{background:var(--green-soft);color:var(--green);border:1px solid var(--green-line)}
.tag.red{background:var(--red-soft);color:var(--red);border:1px solid var(--red-line)}
.tag.blue{background:var(--accent-soft);color:var(--accent-ink);border:1px solid var(--accent-line)}
.tag.grey{background:#f0eee9;color:var(--muted);border:1px solid var(--line)}

/* stack */
.stack{font-size:12.5px}
.st{display:flex;align-items:center;gap:7px;height:22px;padding:0 6px;border-radius:5px;margin:0 -6px;color:var(--ink2);white-space:nowrap}
.st .g{width:13px;text-align:center;font-size:11px;flex:none}
.st.l1{padding-left:22px}.st.l2{padding-left:38px}
.st .sn{overflow:hidden;text-overflow:ellipsis}
.st .sk{margin-left:auto;font-family:var(--mono);font-size:10.5px;color:var(--faint)}
.st.lv0{color:var(--ink);font-weight:600}
.st.lit{background:var(--accent-soft);color:var(--accent-ink)}
.st.lit .sk{color:var(--accent);font-weight:600}
.g.add{color:var(--ink)} .g.pick{color:var(--violet)} .g.bring{color:var(--teal)} .g.part{color:var(--slate)} .g.typed{color:var(--amber)}
.legend{display:flex;flex-wrap:wrap;gap:4px 12px;font-size:11px;color:var(--muted);padding:8px 14px 12px;border-top:1px solid var(--line2);margin-top:6px}
.legend span b{font-weight:700;margin-right:3px}

/* center */
.head{padding:16px 22px 0;background:var(--panel);border-bottom:1px solid var(--line)}
.head .row1{display:flex;align-items:flex-start;gap:12px}
.head h1{font-size:21px;font-weight:650;letter-spacing:-.2px}
.head .meta{color:var(--muted);font-size:12px;margin-top:2px}
.head .meta code{color:var(--ink2);font-size:11.5px}
.chips{display:flex;gap:6px;margin-top:9px}
.chip{white-space:nowrap;display:inline-flex;align-items:center;gap:6px;font-size:11.5px;font-weight:600;border-radius:6px;padding:2px 8px;border:1px solid var(--line);color:var(--ink2);background:#fff}
.chip.amber{color:var(--amber);background:var(--amber-soft);border-color:var(--amber-line)}
.chip.green{color:var(--green);background:var(--green-soft);border-color:var(--green-line)}
.head .acts{margin-left:auto;display:flex;gap:8px}
.tabs{display:flex;gap:2px;margin-top:12px}
.tab{padding:8px 12px 9px;font-size:12.5px;font-weight:600;color:var(--muted);border-bottom:2px solid transparent;display:flex;gap:6px;align-items:center}
.tab.on{color:var(--ink);border-bottom-color:var(--ink)}
.tab .c{font-weight:600;color:var(--faint);font-size:11.5px}
.body{padding:14px 22px}
.banner{display:flex;align-items:center;gap:10px;background:var(--amber-soft);border:1px solid var(--amber-line);color:#6b4100;
  border-radius:8px;padding:8px 12px;font-size:12.5px}
.banner b{font-weight:650}
.banner .btn{margin-left:auto;border-color:var(--amber-line);color:var(--amber)}
.bar{display:flex;align-items:center;gap:10px;margin:14px 0 8px}
.bar h3{font-size:13px;font-weight:650}
.bar h3 .c{color:var(--faint);font-weight:600;margin-left:4px}
.filter{height:28px;width:210px;border:1px solid var(--line);border-radius:6px;background:#fff;color:var(--faint);font-size:12px;display:flex;align-items:center;padding:0 9px;gap:7px}
.seg{display:flex;border:1px solid var(--line);border-radius:6px;overflow:hidden;background:#fff;margin-left:auto}
.seg span{font-size:11.5px;font-weight:600;color:var(--muted);padding:4px 10px;border-right:1px solid var(--line)}
.seg span:last-child{border-right:0}
.seg span.on{background:var(--ink);color:#fff}
.grid{display:grid;grid-template-columns:repeat(3,1fr);background:#fff;border:1px solid var(--line);border-radius:8px;overflow:hidden;position:relative}
.cell{display:flex;align-items:center;height:21px;padding:0 10px;border-bottom:1px solid var(--line2);border-right:1px solid var(--line2);font-size:12.5px}
.cell:nth-child(3n){border-right:0}
.cell .vn{color:var(--ink2);overflow:hidden;text-overflow:ellipsis;white-space:nowrap}
.cell .vv{margin-left:auto;font-family:var(--mono);font-size:12px;font-variant-numeric:tabular-nums;color:var(--ink);font-weight:600}
.cell.rel{background:#f3f6fe}
.cell.rel .vn{color:var(--accent-ink)}
.cell.sel{background:var(--accent);}
.cell.sel .vn,.cell.sel .vv{color:#fff}
.cell.zero .vv{color:var(--faint);font-weight:500}
.fade{position:absolute;left:0;right:0;bottom:0;height:46px;background:linear-gradient(rgba(255,255,255,0),#fff 85%);pointer-events:none}
.scrollbar{position:absolute;right:2px;top:6px;width:5px;height:110px;border-radius:3px;background:#d8d5cd}
.feats{display:grid;grid-template-columns:1fr 1fr;gap:8px}
.feat{background:#fff;border:1px solid var(--line);border-radius:8px;padding:8px 11px;font-size:12px;color:var(--ink2);line-height:1.4}
.feat .fn{font-weight:650;color:var(--ink);font-size:12.5px;display:flex;gap:6px;align-items:center}
.feat .fl{color:var(--faint);font-weight:500;font-size:11.5px}
.feat.lit{border-color:var(--accent-line);box-shadow:inset 3px 0 0 var(--accent)}

/* inspector */
.ihead{display:flex;align-items:center;gap:2px;padding:0 10px;border-bottom:1px solid var(--line);height:40px;background:var(--panel2)}
.ihead .tab{padding:11px 10px 10px}
.ihead .x{margin-left:auto;color:var(--faint);font-size:15px;padding:0 6px}
.ititle{padding:12px 18px 10px;display:flex;align-items:flex-end;gap:12px}
.ititle .big{font-size:24px;font-weight:650;letter-spacing:-.3px;line-height:1}
.ititle .big b{color:var(--accent)}
.ititle .sub{color:var(--muted);font-size:12px;margin-left:auto;display:flex;gap:6px}
.isub{padding:0 18px 10px;color:var(--muted);font-size:12px}
.trace{margin:0 14px;border:1px solid var(--line);border-radius:9px;padding:8px 4px 6px;background:#fff}
.tr{display:grid;grid-template-columns:16px 84px 1fr auto;align-items:center;column-gap:6px;padding:3px 10px 3px 6px;font-size:12.5px;border-radius:6px}
.tr .ic{font-size:12px;text-align:center;font-weight:700}
.op{font-family:var(--mono);font-size:11px;font-weight:600;padding:1px 0;color:var(--ink2);white-space:nowrap}
.op b{font-size:12.5px;color:var(--ink);margin-left:3px}
.tr .src{font-weight:600;color:var(--ink);white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.tr .src i{font-style:normal;color:var(--muted);font-weight:500}
.tr .loc{font-family:var(--mono);font-size:10.5px;color:var(--accent);white-space:nowrap}
.tr .f{grid-column:3 / 5;font-family:var(--mono);font-size:11px;color:var(--muted);margin-top:0;white-space:nowrap;overflow:hidden;text-overflow:ellipsis}
.tr.off{color:var(--muted)}
.tr.off .src,.tr.off .op b{color:var(--muted);text-decoration:line-through;text-decoration-color:rgba(178,58,46,.45)}
.tr.off .ic{color:var(--red)}
.tr.win .ic{color:var(--green)}
.tr.sel{background:var(--accent-soft)}
.kid{margin-left:26px;border-left:2px solid var(--line2);padding-left:6px;margin-top:2px;margin-bottom:4px}
.vhead{display:flex;align-items:center;gap:8px;padding:4px 10px 3px 8px;font-size:12px;color:var(--ink2)}
.vhead b{font-family:var(--mono);font-size:12px}
.vhead .rule{font-size:11px;color:var(--muted);margin-left:auto;font-style:italic}
.why{grid-column:3 / 5;font-size:11.5px;color:var(--red);margin-top:2px;line-height:1.4}
.why code{font-size:11px;background:var(--red-soft);color:var(--red);padding:0 4px;border-radius:3px}
.why.ok{color:var(--green)}
.why.ok code{background:var(--green-soft);color:var(--green)}
.badge{font-size:10px;font-weight:700;letter-spacing:.3px;text-transform:uppercase;border-radius:4px;padding:1px 5px;margin-left:6px;vertical-align:1px}
.badge.win{background:var(--green-soft);color:var(--green)}
.badge.off{background:var(--red-soft);color:var(--red)}
.badge.new{background:var(--green);color:#fff}
.sum{display:flex;align-items:center;gap:8px;border-top:1px dashed var(--line);margin:6px 8px 0;padding:7px 4px 1px;font-size:12px;color:var(--muted)}
.sum b{color:var(--ink);font-family:var(--mono);font-size:12.5px}
.note{margin:8px 18px 0;font-size:11.5px;color:var(--muted);display:flex;gap:7px;line-height:1.4}
.isect{margin:10px 14px 0;border-top:1px solid var(--line2);padding-top:9px}
.isect h4{font-size:10.5px;letter-spacing:.9px;text-transform:uppercase;color:var(--muted);font-weight:650;display:flex;align-items:center;gap:8px;margin:0 4px 7px}
.isect h4 .act{margin-left:auto;text-transform:none;letter-spacing:0;color:var(--accent);font-size:11.5px;font-weight:600}
.givers{font-size:12px;color:var(--ink2);margin:0 4px;line-height:1.55}
.givers .chip{font-size:11px;padding:0 6px;margin:0 3px 3px 0;font-weight:600}
.chip.on{border-color:var(--green-line);color:var(--green);background:var(--green-soft)}
.chip.no{border-color:var(--red-line);color:var(--red);background:var(--red-soft)}
.chip.dim{color:var(--muted);background:var(--panel2)}

/* code */
.peek{margin:0 0;border:1px solid var(--line);border-radius:9px;overflow:hidden;background:#fff}
.peek .ph{display:flex;align-items:center;gap:8px;padding:7px 10px;background:var(--panel2);border-bottom:1px solid var(--line);font-size:12px}
.peek .ph code{color:var(--ink2)}
.peek .ph .tag{margin-left:auto}
.code{font-family:var(--mono);font-size:11.5px;line-height:19px;padding:6px 0;white-space:pre;overflow:hidden;position:relative}
.ln{display:flex}
.ln .no{width:34px;text-align:right;padding-right:10px;color:#b7b3a8;flex:none;user-select:none}
.ln .tx{flex:1;overflow:hidden;padding-right:8px}
.ln.hl{background:#fff8e6}
.ln.hl .no{color:var(--amber)}
.ln.hlg{background:#eef8f2}
.ln.hlg .no{color:var(--green)}
.ln.cur{background:#f2f5fd}
.lens{display:flex;font-family:var(--ui);font-size:11px;line-height:17px;color:var(--muted)}
.lens .no{width:34px;flex:none}
.lens .tx{padding-left:0}
.lens .tx b{color:var(--ink2);font-weight:600}
.lens.green .tx{color:var(--green)} .lens.red .tx{color:var(--red)}
.k{color:#7a3e9d}.s{color:#1d5fa8}.n{color:#a2560f}.c{color:#8f8b80;font-style:italic}.p{color:#8f8b80}.v{color:#0f6d62}.fx{color:#2c58cf}
.pf{display:flex;align-items:center;gap:6px;padding:8px 10px;border-top:1px solid var(--line);background:var(--panel2);font-size:11.5px;color:var(--muted);flex-wrap:wrap}
.pf .btn{height:25px;font-size:11.5px;padding:0 9px}

/* status bar */
.sbar{display:flex;align-items:center;gap:16px;padding:0 12px;background:#1a1917;color:#9a978e;font-size:11.5px;border-top:1px solid #000}
.sbar b{color:#d9d6ce;font-weight:600}
.sbar .ok{color:#5fd497}
.sbar .r{margin-left:auto;display:flex;gap:16px}
"""

LOGO = """<svg width="22" height="22" viewBox="0 0 22 22" aria-hidden="true">
<path d="M11 2 20 6.5 11 11 2 6.5Z" fill="#7aa2ff"/>
<path d="M2 10.5 11 15 20 10.5" fill="none" stroke="#a9c1ff" stroke-width="1.7" stroke-linejoin="round"/>
<path d="M2 14.5 11 19 20 14.5" fill="none" stroke="#d3e0ff" stroke-width="1.7" stroke-linejoin="round"/></svg>"""


def page(title, cols, body):
    return f"""<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8">
<title>{e(title)}</title>
<style>{CSS}
.main{{grid-template-columns:{cols}}}
</style></head>
<body>{body}</body></html>
"""


def topbar(crumbs, right):
    return f"""<header class="top">
  <div class="brand">{LOGO}MyRpg Studio<small>preview</small></div>
  <nav class="crumbs">{crumbs}</nav>
  <div class="search"><svg width="13" height="13" viewBox="0 0 16 16"><circle cx="7" cy="7" r="5" fill="none" stroke="#8f8c84" stroke-width="1.8"/><path d="M11 11l4 4" stroke="#8f8c84" stroke-width="1.8"/></svg>Go to a value, a layer, a group, a file<kbd>Ctrl K</kbd></div>
  {right}
</header>"""


PARTY = [
    ("Borin Flintbeard", "B", "#8a5a2b", "Fighter 1–4 · Dwarf · Chain Mail", '<span class="tag amber">1 open</span>'),
    ("Sister Maren", "M", "#3f6f8f", "Cleric 1–2 · Dwarf · Chain Mail · Shield · Mace", ""),
    ("Pip Underbough", "P", "#4d7a3a", "Rogue 1–3 · Halfling · Leather Armor · Rapier", ""),
]


def party(selected, extra=None):
    out = []
    for name, ini, color, layers, tag in PARTY:
        t = (extra or {}).get(name, tag)
        out.append(f"""<div class="who{' on' if name == selected else ''}"><div class="av" style="background:{color}">{ini}</div>
  <div><div class="nm">{e(name)} {t}</div><div class="ly">{e(layers)}</div></div></div>""")
    return "\n".join(out)


# ---------------------------------------------------------------- mockup 1
borin_text = read(f"{work}/party/borin.before.txt")
values, features = parse_sheet(borin_text)
assert len(values) == 101, len(values)
assert len(features) == 18, len(features)

related = {"ArmorBase", "WearingArmor", "DexterityMod"}
cells = []
for name, value in values:
    cls = "cell"
    if name == "AC":
        cls += " sel"
    elif name in related:
        cls += " rel"
    elif value == "0":
        cls += " zero"
    cells.append(f'<div class="{cls}"><span class="vn">{e(name)}</span><span class="vv">{e(value.replace("-", "−"))}</span></div>')

feat_cards = []
for f in features[:8]:
    lit = " lit" if f["name"] == "Defense" else ""
    tag = ' <span class="tag blue">AC</span>' if lit else ""
    feat_cards.append(f"""<div class="feat{lit}"><div class="fn">{e(f['name'])} <span class="fl">{e(f['layer'])}</span>{tag}</div>{e(' '.join(f['lines']))}</div>""")

STACK = [
    # (level, glyph class, glyph, name, key, lit)
    (0, "add", "●", "Base", "AC add 16", True),
    (1, "bring", "↳", "Weapon Attacks", "", False),
    (1, "pick", "◆", "Fighter as first class", "", False),
    (0, "typed", "✎", "Player", "6 typed in", False),
    (0, "add", "●", "Fighter 1", "", False),
    (1, "bring", "↳", "Simple Weapon Proficiency", "", False),
    (1, "bring", "↳", "Martial Weapon Proficiency", "", False),
    (1, "pick", "◆", "Defense Fighting Style", "AC add 1", True),
    (0, "add", "●", "Fighter 2", "", False),
    (0, "add", "●", "Fighter 3", "", False),
    (1, "pick", "◆", "Champion", "", False),
    (2, "part", "⋯", "Champion with Fighter 3", "", False),
    (0, "add", "●", "Fighter 4", "", False),
    (1, "pick", "◆", "Strength +1", "×2", False),
    (0, "add", "●", "Dwarf", "", False),
    (1, "bring", "↳", "4 weapon proficiencies", "fold", False),
    (1, "pick", "◆", "Hill Dwarf", "", False),
    (0, "add", "●", "Chain Mail", "ArmorBase ≥16", True),
]
stack_rows = []
for lvl, gc, g, name, key, lit in STACK:
    cls = f"st l{lvl}" + (" lv0" if lvl == 0 else "") + (" lit" if lit else "")
    stack_rows.append(f'<div class="{cls}"><span class="g {gc}">{g}</span><span class="sn">{e(name)}</span><span class="sk">{e(key)}</span></div>')

left1 = f"""<aside class="col left">
  <div class="sect"><h4>Party <span class="cnt">friday-table/party</span><span class="act">+ New</span></h4>
  {party("Borin Flintbeard")}
  </div>
  <div class="sect" style="padding-top:8px"><h4>Layers on Borin <span class="cnt">22</span><span class="act">What each gives</span></h4>
  <div class="stack">{''.join(stack_rows)}</div></div>
  <div class="legend"><span><b class="g add">●</b>added</span><span><b class="g pick" style="color:var(--violet)">◆</b>picked</span><span><b style="color:var(--teal)">↳</b>brought</span><span><b style="color:var(--slate)">⋯</b>part</span><span><b style="color:var(--amber)">✎</b>typed in</span></div>
</aside>"""

center1 = f"""<main class="col center">
  <div class="head">
    <div class="row1">
      <div><h1>Borin Flintbeard</h1>
        <div class="meta"><code>friday-table/party/borin.yml</code> · 6 layers added by the player, 22 in all</div>
        <div class="chips"><span class="chip amber">◐ 1 choice open</span><span class="chip green">✓ No check fails</span><span class="chip">↻ Settled in 5 passes</span><span class="chip">101 values · 135 steps</span></div>
      </div>
      <div class="acts"><span class="btn sm">What if…<span style="color:var(--faint)">▾</span></span></div>
    </div>
    <div class="tabs"><span class="tab on">Sheet</span><span class="tab">Layers <span class="c">22</span></span><span class="tab">Choices <span class="c">6</span></span><span class="tab">Checks <span class="c">0 fail</span></span><span class="tab">History</span></div>
  </div>
  <div class="body">
    <div class="banner"><span style="font-size:15px">◐</span><span><b>Still to choose</b> · Skills, for Fighter as first class: pick 2 of 8</span><span class="btn sm">Compare the 8 options</span></div>
    <div class="bar"><h3>Values<span class="c">101</span></h3><div class="filter"><svg width="12" height="12" viewBox="0 0 16 16"><circle cx="7" cy="7" r="5" fill="none" stroke="#a39f95" stroke-width="1.8"/><path d="M11 11l4 4" stroke="#a39f95" stroke-width="1.8"/></svg>Filter values</div>
      <div class="seg"><span>All</span><span class="on">In the trace of AC · 4</span><span>Changed</span></div></div>
    <div class="grid" style="height:337px">{''.join(cells[:51])}<div class="fade"></div><div class="scrollbar"></div></div>
    <div class="bar" style="margin-top:14px"><h3>Features<span class="c">18</span></h3><span style="margin-left:auto;font-size:12px;color:var(--muted)">as the console lists them, with the layer that gave each</span></div>
    <div class="feats">{''.join(feat_cards)}</div>
  </div>
</main>"""

def ln(no, tx, cls=""):
    return f'<div class="ln {cls}"><span class="no">{no}</span><span class="tx">{tx}</span></div>'

def lens(tx, cls=""):
    return f'<div class="lens {cls}"><span class="no"></span><span class="tx">{tx}</span></div>'

peek_lines = "".join([
    ln(79, '<span class="k">name</span><span class="p">:</span> <span class="s">Chain Mail</span>'),
    ln(80, '<span class="k">groups</span><span class="p">:</span> <span class="s">Armor</span>'),
    ln(81, '<span class="k">sheet</span><span class="p">:</span>'),
    ln(82, '  <span class="v">WearingArmor</span><span class="p">: {</span> <span class="k">at_least</span><span class="p">:</span> <span class="n">1</span> <span class="p">}</span>'),
    ln(83, '  <span class="v">WearingHeavyArmor</span><span class="p">: {</span> <span class="k">at_least</span><span class="p">:</span> <span class="n">1</span> <span class="p">}</span>'),
    lens('<b>wins</b> on Borin: 16, over Base\'s 11, which did not apply', "green"),
    ln(84, '  <span class="v">ArmorBase</span><span class="p">: {</span> <span class="k">at_least</span><span class="p">:</span> <span class="n">16</span> <span class="p">}</span>', "hlg"),
    lens('did not apply on Borin: Strength 18 &lt; 13 <b>no</b> · SlowedByHeavyArmor 0 == 1 <b>no</b> (Dwarf)', "red"),
    ln(85, '  <span class="v">Speed</span><span class="p">: {</span> <span class="k">add</span><span class="p">:</span> <span class="n">-10</span><span class="p">,</span> <span class="k">if</span><span class="p">:</span> <span class="fx">Strength &lt; 13 and SlowedByHeavyArmor == 1</span> <span class="p">}</span>'),
    ln(86, '<span class="k">features</span><span class="p">:</span>'),
])

right1 = f"""<aside class="col right">
  <div class="ihead"><span class="tab on">Why</span><span class="tab">Read by</span><span class="tab">Watch</span><span class="x">⇱</span></div>
  <div class="ititle"><div class="big">AC <b>17</b></div><span style="color:var(--muted);font-size:12px;padding-bottom:2px">2 steps · 1 rule did not apply</span><div class="sub"><span class="btn sm">Copy as test</span><span class="btn sm">Pin</span></div></div>
  <div class="trace">
    <div class="tr"><span class="ic" style="color:var(--ink)">+</span><span class="op">add<b>16</b></span><span class="src">Base</span><span class="loc">base.yml:54</span><span class="f">AC: ArmorBase</span></div>
    <div class="kid">
      <div class="vhead">ArmorBase <b>16</b><span class="rule">at least: the best that applies wins</span></div>
      <div class="tr win sel"><span class="ic">✓</span><span class="op">at least<b>16</b></span><span class="src">Chain Mail <span class="badge win">wins</span></span><span class="loc">equipment/armor.yml:84</span><span class="f">ArmorBase: {{ at_least: 16 }}</span></div>
      <div class="tr off"><span class="ic">✕</span><span class="op">at least<b>11</b></span><span class="src">Base <span class="badge off">did not apply</span></span><span class="loc">base.yml:53</span><span class="f">10 + DexterityMod, if: WearingArmor == 0</span>
        <span class="why">The if is false: <code>WearingArmor == 0</code> → WearingArmor is 1, from Chain Mail.</span></div>
    </div>
    <div class="tr"><span class="ic" style="color:var(--ink)">+</span><span class="op">add<b>1</b></span><span class="src"><i>Fighter 1:</i> Defense Fighting Style</span><span class="loc">fighting-styles.yml:13</span><span class="f">AC: {{ add: 1, if: WearingArmor == 1 }}</span>
      <span class="why ok">The if holds: <code>WearingArmor == 1</code> → 1 == 1.</span></div>
    <div class="sum">16 + 1 <span style="margin-left:auto">AC</span> <b>17</b></div>
  </div>
  <div class="isect"><h4>In the rules<span class="act">Open ArmorBase on the map →</span></h4>
    <div class="givers"><div style="margin-bottom:5px"><b>16 layers give ArmorBase.</b> On Borin: <span class="chip on">✓ Chain Mail</span><span class="chip no">✕ Base</span></div>
      <span style="color:var(--muted);margin-right:4px">Not on Borin:</span><span class="chip dim">Monk 1</span><span class="chip dim">Barbarian 1</span><span class="chip dim">Draconic Bloodline with Sorcerer 1</span><span class="chip dim">11 more armors</span>
      <div style="margin-top:3px;color:var(--muted)"><b style="color:var(--ink2)">AC</b> is given by Base, Defense Fighting Style, and Shield, which Borin does not hold.</div>
    </div>
  </div>
  <div class="isect" style="padding-top:10px">
    <div class="peek">
      <div class="ph"><code>rules/dnd5e/equipment/armor.yml</code> <span style="color:var(--muted)">· Chain Mail</span><span class="tag grey">the author's file</span></div>
      <div class="code">{peek_lines}</div>
      <div class="pf"><span class="btn sm">New layer like Chain Mail</span><span class="btn sm">Edit, as a patch of the table</span><span class="btn sm ghost">Open in VS Code ↗</span></div>
    </div>
  </div>
</aside>"""

status1 = """<footer class="sbar"><span><span class="ok">●</span> <b>rules/dnd5e</b> 45 files · <b>friday-table/homebrew</b> 0 files</span><span>544 layers · 56 groups · 223 values</span><span class="ok">0 mistakes</span>
<span class="r"><span>read in 31 ms · sheet in 1.4 ms</span><span>engine 6bcab97</span></span></footer>"""

top1 = topbar('<span>friday-table</span><span class="sep">›</span><b>Borin Flintbeard</b>',
              '<span class="rstat"><span class="dot"></span>Rules read · 0 mistakes</span><span class="btn primary">Try a change</span>')

html1 = page("MyRpg Studio — Borin Flintbeard", "248px 1fr 500px",
             f'<div class="app">{top1}<div class="main">{left1}{center1}{right1}</div>{status1}</div>')
with open(f"{out}/mockup.html", "w", encoding="utf-8", newline="\n") as f:
    f.write(html1)

# ---------------------------------------------------------------- mockup 2
after_text = read(f"{work}/party-after/borin.after.txt")
v_before = dict(values)
v_after = dict(parse_sheet(after_text)[0])
changed = [(n, v_before[n], v_after[n]) for n, _ in values if v_before[n] != v_after.get(n)]
assert [c[0] for c in changed] == ["MeleeAttack", "FinesseAttack", "MonkWeaponAttack"], changed

edit_lines = "".join([
    ln(1, '<span class="c"># Homebrew of the Friday table.</span>'),
    ln(2, '<span class="c"># An item is a layer the character has while it is worn.</span>'),
    ln(3, '<span class="k">name</span><span class="p">:</span> <span class="s">Gauntlets of the Brawler</span>'),
    ln(4, '<span class="k">about</span><span class="p">:</span>'),
    ln(5, '  <span class="v">Rarity</span><span class="p">:</span> Uncommon'),
    ln(6, '  <span class="v">Attunement</span><span class="p">:</span> No'),
    ln(7, '<span class="k">sheet</span><span class="p">:</span>'),
    lens('<b>MeleeAttack</b> · starts in Weapon Attacks · read by 2 values and 20 lines of text'),
    ln(8, '  <span class="v" style="background:#e3ebfd;border-radius:3px;outline:1px solid #c6d4f5">MeleeAttack</span><span class="p">: {</span> <span class="k">add</span><span class="p">:</span> <span class="n">1</span> <span class="p">}</span><span style="border-left:2px solid var(--accent);margin-left:1px"></span>', "cur"),
    ln(9, '<span class="k">features</span><span class="p">:</span>'),
    lens('words only: no rule reads this text. The +1 is line 8.'),
    ln(10, '  <span class="v">Gauntlets of the Brawler</span><span class="p">:</span> +1 to hit with melee weapons.'),
    ln(11, ''),
])

hover = """<div style="position:absolute;left:14px;top:262px;width:404px;background:#fff;border:1px solid var(--line);border-radius:9px;box-shadow:0 10px 30px rgba(30,25,15,.16),0 2px 6px rgba(30,25,15,.08);font-family:var(--ui);white-space:normal;font-size:12px;color:var(--ink2);z-index:5">
  <div style="position:absolute;top:-7px;left:40px;width:12px;height:12px;background:#fff;border-left:1px solid var(--line);border-top:1px solid var(--line);transform:rotate(45deg)"></div><div style="padding:9px 12px 7px;border-bottom:1px solid var(--line2);display:flex;gap:8px;align-items:center"><span style="font-size:10.5px;color:var(--faint);font-weight:600">HOVER</span><b style="font-family:var(--mono);font-size:12.5px;color:var(--ink)">MeleeAttack</b><span class="tag grey">a value</span><span style="margin-left:auto;color:var(--muted);font-size:11.5px">on Borin: 4 → <b style="color:var(--green)">5</b></span></div>
  <div style="padding:8px 12px;line-height:1.55">
    <div style="display:grid;grid-template-columns:62px 1fr;gap:2px 8px">
      <span style="color:var(--muted)">Starts in</span><span><b>Weapon Attacks</b> <code style="color:var(--muted)">StrengthMod</code> <span style="color:var(--accent);font-family:var(--mono);font-size:10.5px">weapons.yml:24</span></span>
      <span style="color:var(--muted)">Read by</span><span><b>FinesseAttack</b> <code style="color:var(--muted)">if(StrengthMod &gt;= DexterityMod, MeleeAttack, DexterityMod)</code></span>
      <span></span><span><b>MonkWeaponAttack</b> <code style="color:var(--muted)">if(MonkWeaponDie &gt; 0, FinesseAttack, MeleeAttack)</code></span>
      <span></span><span><b>20 lines of text</b>: Unarmed Strike, Battleaxe, Greatclub, Longsword, Warhammer…</span>
    </div>
    <div style="margin-top:6px;padding-top:6px;border-top:1px dashed var(--line);color:var(--muted)">Through those two it reaches 16 more lines, like <b>Rapier</b> and <b>Mace</b>, but only when their <code>if</code> takes the MeleeAttack branch: on some characters, not on others.</div>
  </div></div>"""

left2 = f"""<aside class="col" style="background:#fff;border-right:1px solid var(--line);display:flex;flex-direction:column">
  <div style="display:flex;align-items:flex-end;gap:2px;background:var(--panel2);border-bottom:1px solid var(--line);height:38px;padding:0 8px">
    <span style="background:#fff;border:1px solid var(--line);border-bottom-color:#fff;border-radius:7px 7px 0 0;padding:7px 12px;font-size:12.5px;font-weight:600;margin-bottom:-1px;display:flex;gap:7px;align-items:center">items.yml <span style="color:var(--green);font-size:15px;line-height:0">●</span><span class="tag green">new</span></span>
    <span style="padding:7px 10px;font-size:12.5px;color:var(--faint)">+</span></div>
  <div style="padding:7px 12px;font-size:11.5px;color:var(--muted);border-bottom:1px solid var(--line2)"><code>friday-table/homebrew/items.yml</code> · not saved · loaded on top of <code>rules/dnd5e</code></div>
  <div class="code" style="padding-top:8px;flex:none;overflow:visible">{edit_lines}{hover}</div>
  <div style="margin-top:auto;border-top:1px solid var(--line)">
    <div class="sect" style="padding-bottom:10px"><h4>Try it on <span class="cnt">a copy of each, their files do not change</span></h4>
      <div style="display:flex;flex-direction:column;gap:5px;font-size:12.5px">
        <label style="display:flex;gap:8px;align-items:center"><span class="cb">✓</span>Borin Flintbeard <span style="color:var(--faint);margin-left:auto;font-size:11.5px">shown</span></label>
        <label style="display:flex;gap:8px;align-items:center"><span class="cb">✓</span>Sister Maren</label>
        <label style="display:flex;gap:8px;align-items:center"><span class="cb">✓</span>Pip Underbough</label>
      </div></div>
    <div style="display:flex;align-items:center;gap:8px;padding:8px 14px;border-top:1px solid var(--line2);background:var(--panel2);font-size:12px">
      <span class="tag green">0 mistakes</span><span style="color:var(--muted)">read again 31 ms after the last key</span></div>
  </div>
</aside>"""

def drow(name, b, a, why):
    return f"""<tr><td class="dn">{e(name)}</td><td class="dba"><s>{b.replace('-', '−')}</s> → <b>{a.replace('-', '−')}</b></td><td class="dw">{why}</td></tr>"""

center2 = f"""<main class="col center" style="overflow:hidden">
  <div class="head" style="padding-bottom:12px">
    <div class="row1"><div><div style="font-size:11px;color:var(--muted);font-weight:650;letter-spacing:.7px">BEFORE AND AFTER</div>
      <h1 style="margin-top:2px">Borin Flintbeard</h1>
      <div class="meta">with <b style="color:var(--ink2)">Gauntlets of the Brawler</b>, tried on a copy of <code>borin.yml</code></div></div>
      <div class="acts"><span class="seg" style="margin:0"><span class="on">What changed</span><span>Whole sheet</span></span></div></div>
    <div class="chips"><span class="chip" style="color:var(--accent-ink);background:var(--accent-soft);border-color:var(--accent-line)">3 values</span><span class="chip" style="color:var(--accent-ink);background:var(--accent-soft);border-color:var(--accent-line)">1 line of text</span><span class="chip green">+ 1 feature</span><span class="chip">98 values the same</span><span class="chip green">✓ No check fails</span></div>
  </div>
  <div class="body" style="padding-top:12px">
    <div class="bar" style="margin-top:0"><h3>Values that change</h3></div>
    <table class="dt">
      <tr><th>Value</th><th>Before, after</th><th>Why, from the steps</th></tr>
      {drow('MeleeAttack', '4', '5', '<span class="badge new" style="margin-left:0">new step</span> from Gauntlets of the Brawler')}
      {drow('FinesseAttack', '4', '5', 'reads MeleeAttack, as <code>StrengthMod 4 &gt;= DexterityMod 1</code>')}
      {drow('MonkWeaponAttack', '4', '5', 'reads MeleeAttack, as <code>MonkWeaponDie &gt; 0</code> is false')}
    </table>
    <div class="bar"><h3>Text that changes</h3></div>
    <div class="feat" style="padding:9px 12px">
      <div class="fn">Unarmed Strike <span class="fl">Weapon Attacks</span></div>
      <div class="dl del"><span class="pm">−</span><span><s>+6</s> to hit, 5 bludgeoning damage.</span></div>
      <div class="dl add"><span class="pm">+</span><span><b>+7</b> to hit, 5 bludgeoning damage.</span></div>
    </div>
    <div class="feat" style="padding:9px 12px;margin-top:8px;border-color:var(--green-line);box-shadow:inset 3px 0 0 var(--green)">
      <div class="fn">Gauntlets of the Brawler <span class="fl">Gauntlets of the Brawler</span><span class="badge new" style="margin-left:auto">added</span></div>
      <div style="display:grid;grid-template-columns:78px 1fr;font-size:12px;margin-top:3px"><span style="color:var(--muted)">Rarity</span><span>Uncommon</span><span style="color:var(--muted)">Attunement</span><span>No</span></div>
      <div style="margin-top:3px">+1 to hit with melee weapons.</div>
    </div>
    <div class="bar"><h3>MeleeAttack, step by step</h3><span style="margin-left:auto;font-size:12px;color:var(--muted)">each step with its line</span></div>
    <div class="trace" style="margin:0">
      <div class="tr"><span class="ic" style="color:var(--ink)">+</span><span class="op">add<b>4</b></span><span class="src"><i>Base:</i> Weapon Attacks</span><span class="loc">equipment/weapons.yml:24</span><span class="f">MeleeAttack: StrengthMod</span></div>
      <div class="tr" style="background:var(--green-soft)"><span class="ic" style="color:var(--green)">+</span><span class="op">add<b>1</b></span><span class="src">Gauntlets of the Brawler <span class="badge new">new</span></span><span class="loc">homebrew/items.yml:8</span><span class="f">MeleeAttack: {{ add: 1 }}</span></div>
      <div class="sum">4 + 1 <span style="margin-left:auto">MeleeAttack</span> <b>5</b></div>
    </div>
  </div>
</main>"""

def pcard(name, ini, color, summary, rows, extra="", warn=False):
    border = "border-color:var(--amber-line);box-shadow:inset 3px 0 0 #d99a2b" if warn else ""
    return f"""<div class="pc" style="{border}"><div class="pch"><div class="av" style="background:{color};width:24px;height:24px;font-size:11px">{ini}</div><b>{e(name)}</b><span style="margin-left:auto">{summary}</span></div>
  <div class="pcb">{rows}{extra}</div></div>"""

def vline(name, b, a):
    return f'<div class="pv"><span>{name}</span><span class="mono"><s>{b}</s> → <b>{a}</b></span></div>'

def tline(name, b, a, rest):
    return f'<div class="pt"><span class="ptn">{name}</span><span><s>{b}</s> <b>{a}</b> {rest}</span></div>'

right2 = f"""<aside class="col right" style="background:var(--panel2)">
  <div class="sect" style="padding:14px 16px 4px"><h4>On the party <span class="cnt">3 tried · 3 changed</span></h4></div>
  <div style="padding:0 14px;display:flex;flex-direction:column;gap:9px">
  {pcard('Borin Flintbeard', 'B', '#8a5a2b', '<span class="tag blue">shown</span>', vline('MeleeAttack · FinesseAttack · MonkWeaponAttack', '4', '5') + tline('Unarmed Strike', '+6', '+7', 'to hit'))}
  {pcard('Sister Maren', 'M', '#3f6f8f', '<span class="tag grey">3 values · 2 lines</span>', vline('MeleeAttack · FinesseAttack · MonkWeaponAttack', '2', '3') + tline('Unarmed Strike', '+4', '+5', 'to hit, 3 bludgeoning') + tline('Mace', '+4', '+5', 'to hit, 1d6+2 bludgeoning'))}
  {pcard('Pip Underbough', 'P', '#4d7a3a', '<span class="tag amber">2 values · 1 line</span>',
         vline('MeleeAttack · MonkWeaponAttack', '−1', '0') + tline('Unarmed Strike', '+1', '+2', 'to hit, 0 bludgeoning'),
         '''<div class="same"><div style="display:flex;gap:7px;align-items:center"><span style="color:#c27c0e;font-size:14px">▲</span><b>Rapier</b><span>+5 to hit, 1d8+3 piercing</span><span class="tag grey" style="margin-left:auto">the same</span></div>
         <div style="margin-top:6px">The rapier reads <b>FinesseAttack</b>, which did not read MeleeAttack on Pip:</div>
         <div class="fx2"><div style="margin-bottom:3px;font-family:var(--ui);font-size:11.5px;color:var(--muted)"><span class="fxk" style="font-family:var(--mono);font-size:11px">FinesseAttack</span>, worked out on Pip, part by part:</div>
           <table class="ev"><tr><td>if</td><td>StrengthMod &gt;= DexterityMod</td><td>−1 &gt;= 3</td><td class="no">no</td></tr>
           <tr><td>then</td><td>MeleeAttack</td><td>not read</td><td></td></tr>
           <tr class="tk"><td>else</td><td>DexterityMod</td><td>3</td><td class="ok">taken</td></tr></table></div>
         <div style="margin-top:6px;color:var(--ink2)">The text says <i>melee weapons</i>. On Pip the +1 reaches the melee weapons that use Strength. Which one you meant is yours to say: the engine cannot read the text.</div></div>''', warn=True)}
  </div>
  <div class="note" style="margin:12px 18px 0"><span>ⓘ</span><span>Every layer this change touches is on someone in the party. A character it does not reach is listed as <i>no change</i>; a change that reaches nobody says so here, and offers a <b>stand-in</b>: a throwaway character built around the changed layer.</span></div>
</aside>"""

css2 = """
.dt{width:100%;border-collapse:separate;border-spacing:0;background:#fff;border:1px solid var(--line);border-radius:8px;overflow:hidden;font-size:12.5px}
.dt th{text-align:left;font-size:10.5px;letter-spacing:.7px;text-transform:uppercase;color:var(--muted);font-weight:650;padding:7px 10px;background:var(--panel2);border-bottom:1px solid var(--line)}
.dt th.r{text-align:right}
.dt td{padding:6px 10px;border-bottom:1px solid var(--line2);vertical-align:middle}
.dt tr:last-child td{border-bottom:0}
.dn{font-weight:600;width:136px}
.dba{font-family:var(--mono);white-space:nowrap;width:84px}.dba s{color:var(--red)}.dba b{color:var(--green)}
.da{color:var(--faint);width:18px;text-align:center}
.dv{font-family:var(--mono);font-weight:700;color:var(--green);width:44px}
.dw{color:var(--ink2);font-size:12px}
.dw code{font-size:11px;color:var(--muted)}
.dl{display:flex;gap:8px;font-family:var(--mono);font-size:12px;padding:3px 8px;border-radius:4px;margin-top:4px}
.dl .pm{width:10px;font-weight:700}
.dl.del{background:var(--red-soft);color:#7d2a22}
.dl.del s{text-decoration-color:var(--red)}
.dl.add{background:var(--green-soft);color:#14532d}
.cb{width:16px;height:16px;border-radius:4px;background:var(--accent);color:#fff;font-size:11px;display:grid;place-items:center;font-weight:700}
.pc{background:#fff;border:1px solid var(--line);border-radius:9px;overflow:hidden}
.pch{display:flex;align-items:center;gap:8px;padding:8px 11px;border-bottom:1px solid var(--line2);font-size:13px}
.pcb{padding:7px 11px 9px;font-size:12px;color:var(--ink2)}
.pv{display:flex;justify-content:space-between;gap:8px;padding:2px 0}
.pv .mono{font-size:11.5px}
.pv s,.pt s{color:var(--red);text-decoration-color:rgba(178,58,46,.6)}
.pv b,.pt b{color:var(--green)}
.pt{display:flex;gap:8px;padding:2px 0}
.ptn{font-weight:600;color:var(--ink);min-width:98px}
.same{margin-top:8px;padding:8px 10px;background:var(--amber-soft);border:1px solid var(--amber-line);border-radius:7px;color:#5f3d06;line-height:1.45}
.fx2{margin-top:6px;font-family:var(--mono);font-size:10.5px;background:#fff;border:1px solid var(--amber-line);border-radius:5px;padding:6px 8px;color:var(--ink2);line-height:1.6}
.fxk{color:var(--accent-ink);font-weight:600}
.ev{border-collapse:collapse;width:100%;font-size:10.5px}
.ev td{padding:1px 6px 1px 0;color:var(--ink2);white-space:nowrap}
.ev td:first-child{color:var(--muted);width:34px}
.ev td.no{color:var(--red);font-weight:700}.ev td.ok{color:var(--green);font-weight:700}
.ev tr.tk td{color:var(--ink);font-weight:600}
.fx2 u{text-decoration:underline;text-decoration-color:var(--red);text-underline-offset:2px}
"""

draft = """<div style="grid-column:1 / -1;display:flex;align-items:center;gap:12px;padding:0 14px;height:44px;background:#eef2fd;border-bottom:1px solid var(--accent-line);font-size:12.5px;color:#1e3a8a">
  <span style="width:9px;height:9px;border-radius:50%;background:var(--accent);box-shadow:0 0 0 4px rgba(44,88,207,.15)"></span>
  <span><b>Trying a change.</b> Nothing is saved yet: one new file, <code>homebrew/items.yml</code>, read on top of the rulebook and tried on 3 characters.</span>
  <span style="margin-left:auto;display:flex;gap:8px"><span class="btn sm">Discard</span><span class="btn sm">Save the file</span><span class="btn sm primary">Save, and give it to Borin</span></span></div>"""

top2 = topbar('<span>friday-table</span><span class="sep">›</span><b>Borin Flintbeard</b><span class="sep">›</span><span class="pill">Trying a change</span>',
              '<span class="rstat"><span class="dot"></span>Rules read · 0 mistakes</span>')
status2 = """<footer class="sbar"><span><span class="ok">●</span> <b>rules/dnd5e</b> 45 files · <b>friday-table/homebrew</b> 1 file, not saved</span><span>545 layers · 56 groups · 223 values</span><span class="ok">0 mistakes</span>
<span class="r"><span>read in 31 ms · 3 sheets in 5 ms</span><span>engine 6bcab97</span></span></footer>"""

body2 = f"""<div class="app" style="grid-template-rows:48px 1fr 26px">{top2}
<div style="display:grid;grid-template-rows:44px 1fr;min-height:0">{draft}
<div class="main" style="grid-template-columns:432px 1fr 424px;min-height:0">{left2}{center2}{right2}</div></div>{status2}</div>"""

html2 = page("MyRpg Studio — Trying a change", "468px 1fr 440px", body2).replace("</style>", css2 + "</style>", 1)
with open(f"{out}/mockup-2.html", "w", encoding="utf-8", newline="\n") as f:
    f.write(html2)
print("ok", len(values), len(features), changed)
