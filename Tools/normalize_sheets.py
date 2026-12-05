"""
스프라이트 시트 정리 도구 (흰 배경 4열×3줄 시트 → 게임용 투명 시트).

  python3 Tools/normalize_sheets.py 원본.png 캐릭터id [원본2.png id2 ...]

- 원본: 4열 × 3줄 격자 (1줄 대기 / 2줄 공격 / 3줄 스킬), 칸은 정사각형이면 크기 무관
- 결과: Assets/_Project/Art/Characters/{id}_sheet.png (칸 256×256, 1024×768, 투명 배경)
- 캐릭터마다 대기 동작 키를 같은 크기로 맞추고, 발끝을 칸 아래쪽 같은 위치에 고정
필요: pip install pillow numpy scipy
"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage

COLS, ROWS, CELL = 4, 3, 256
TARGET_H = 200      # 대기 자세 캐릭터 키 (px, 256 칸 기준)
BASELINE = 246      # 발끝 y (칸 위에서부터)
OUT_DIR = os.path.join(os.path.dirname(__file__), "..", "Assets", "_Project", "Art", "Characters")


def cut_background(cell):
    """테두리와 이어진 흰 영역을 투명하게. 옷의 흰 부분(내부)은 유지, 가장자리·빛 효과는 반투명."""
    rgb = cell.astype(np.float32)
    d = 255.0 - rgb.min(axis=2)                       # 흰색에서 얼마나 먼가
    near = d < 18
    lab, _ = ndimage.label(near)
    edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))
    bg = np.isin(lab, edge[edge != 0])

    alpha = np.where(bg, np.clip((d - 6) / 30.0, 0, 1) * 0.6, 1.0)
    # 배경과 맞닿은 1px 경계는 부드럽게
    rim = (~bg) & ndimage.binary_dilation(bg)
    alpha = np.where(rim, np.clip(d / 45.0, 0.35, 1.0), alpha)

    # 흰 배경에 섞인 색을 원래 색으로 복원 (un-premultiply)
    a = np.maximum(alpha, 1e-3)[..., None]
    col = 255.0 - (255.0 - rgb) / a
    col = np.clip(col, 0, 255)
    out = np.dstack([col, alpha * 255.0]).astype(np.uint8)
    return out, ~bg


def process(src, char_id):
    im = np.array(Image.open(src).convert("RGB"))
    h, w = im.shape[:2]
    cw, ch = w // COLS, h // ROWS
    cells, masks = [], []
    for r in range(ROWS):
        for c in range(COLS):
            rgba, m = cut_background(im[r * ch:(r + 1) * ch, c * cw:(c + 1) * cw])
            cells.append(rgba); masks.append(m)

    # 기준: 1줄(대기) 프레임들의 키·발끝·발 중심 (중앙값)
    heights, bottoms, centers = [], [], []
    for m in masks[:COLS]:
        ys, xs = np.nonzero(m)
        top, bot = ys.min(), ys.max()
        heights.append(bot - top); bottoms.append(bot)
        centers.append(xs[ys > bot - 25].mean())
    scale = TARGET_H / float(np.median(heights))
    foot_y, foot_x = float(np.median(bottoms)), float(np.median(centers))

    sheet = Image.new("RGBA", (CELL * COLS, CELL * ROWS), (0, 0, 0, 0))
    for i, rgba in enumerate(cells):
        img = Image.fromarray(rgba, "RGBA").convert("RGBa")
        sw, sh = max(1, round(cw * scale)), max(1, round(ch * scale))
        img = img.resize((sw, sh), Image.LANCZOS).convert("RGBA")
        ox = round(CELL / 2 - foot_x * scale)
        oy = round(BASELINE - foot_y * scale)
        cell = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
        cell.alpha_composite(img, (max(ox, 0), max(oy, 0)), (max(-ox, 0), max(-oy, 0)))
        sheet.alpha_composite(cell, ((i % COLS) * CELL, (i // COLS) * CELL))

    os.makedirs(OUT_DIR, exist_ok=True)
    dst = os.path.join(OUT_DIR, f"{char_id}_sheet.png")
    sheet.save(dst, optimize=True)
    print(f"{char_id}: scale {scale:.3f} → {os.path.normpath(dst)}")


if __name__ == "__main__":
    args = sys.argv[1:]
    if len(args) < 2 or len(args) % 2:
        print(__doc__); sys.exit(1)
    for i in range(0, len(args), 2):
        process(args[i], args[i + 1])
