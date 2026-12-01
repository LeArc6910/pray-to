"""현황판(Docs/Dashboard.md)의 문서 칸 데이터를 만든다.

docIndex/list 하나(문서 목록)와 docBodies/p0, p1 …(본문 묶음)을 JSON 파일로 쓴다.
총괄 세션이 ArtifactData batch로 그대로 올린다. 사용법은 Docs/Dashboard.md.
"""
import glob, json, os, re, sys

REPO = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
GH = "https://github.com/LeArc6910/pray-to/blob/main/"
PACK_LIMIT = 180 * 1024   # 문서 하나 최대 256KiB보다 넉넉히 작게
BODY_LIMIT = 100 * 1024   # 이보다 큰 문서는 본문 없이 GitHub 링크만

def main(out, artifacts_json=None):
    os.makedirs(f"{out}/docBodies", exist_ok=True)
    meta = {}
    for line in open(f"{REPO}/Docs/INDEX.md", encoding="utf8"):
        m = re.match(r"\|\s*([^|]+?)\s*\|\s*([^|]*?)\s*\|\s*([^|]*?)\s*\|", line)
        if m: meta[m.group(1)] = (m.group(2), m.group(3))
    items, packs, cur, size = [], [], {}, 0
    files = sorted(p for p in glob.glob(f"{REPO}/Docs/*.md") + glob.glob(f"{REPO}/Docs/*/*.md")
                   if "/Archive/" not in p)
    for p in files:
        rel = os.path.relpath(p, REPO)
        base, sub = os.path.basename(p), os.path.basename(os.path.dirname(p))
        purpose, status = meta.get(base if sub == "Docs" else sub, ("", ""))
        slug = re.sub(r"[^A-Za-z0-9_-]", "-", rel[5:-3])
        n = os.path.getsize(p)
        item = {"id": slug, "title": base[:-3] if sub == "Docs" else f"{sub}/{base[:-3]}",
                "path": rel, "status": status, "purpose": purpose, "sizeKB": round(n / 1024),
                "group": "콘셉트" if "Concept" in base else ("진행" if status == "진행" else "참고"),
                "url": GH + rel, "kind": "doc",
                "order": 0 if base in ("Coordinator.md", "NextTasks.md", "INDEX.md") else 500}
        if n <= BODY_LIMIT:
            body = open(p, encoding="utf8").read()
            b = len(json.dumps(body, ensure_ascii=False).encode())
            if cur and size + b > PACK_LIMIT:
                packs.append(cur); cur, size = {}, 0
            cur[slug] = body; size += b
            item["pack"] = f"p{len(packs)}"
        items.append(item)
    if cur: packs.append(cur)
    if artifacts_json:  # [{"title","url","session"}] 세션이 만든 페이지
        for a in json.load(open(artifacts_json, encoding="utf8")):
            items.append({"id": "art-" + a["url"].rsplit("/", 1)[1], "title": a["title"], "path": "세션 페이지",
                          "purpose": a.get("session", "") + " 세션이 만든 페이지", "group": "세션 페이지",
                          "url": a["url"], "kind": "artifact", "session": a.get("session", ""), "order": 500})
    json.dump({"items": items}, open(f"{out}/docIndex-list.json", "w", encoding="utf8"), ensure_ascii=False)
    for i, pk in enumerate(packs):
        json.dump({"bodies": pk}, open(f"{out}/docBodies/p{i}.json", "w", encoding="utf8"), ensure_ascii=False)
    print(f"문서 {len(items)}개, 본문 묶음 {len(packs)}개 -> {out}")

if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
