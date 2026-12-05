"""
SD 전신 이미지 정리 도구 (흰 배경 한 장 → 게임용 투명 SD).

  python3 Tools/normalize_sd.py 원본.png 캐릭터id [원본2.png id2 ...]

- 결과: Assets/_Project/Art/Characters/{id}_sd.png (256×256, 투명 배경)
- 모션 시트와 같은 기준: 캐릭터 키 200px, 발끝 y=246, 발 중심을 가로 가운데로
  (머리카락·무기 때문에 너무 넓으면 폭 250px에 맞춰 조금 작게)
필요: pip install pillow numpy scipy
"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage

sys.path.insert(0, os.path.dirname(__file__))
from normalize_sheets import cut_background, OUT_DIR, TARGET_H, BASELINE, CELL

MAX_W = 250


def process(src, char_id):
    im = Image.open(src)
    if im.mode in ("RGBA", "LA", "P"):          # 이미 투명 배경이면 흰 배경에 얹어서 같은 방식으로 처리
        im = im.convert("RGBA")
        bg = Image.new("RGBA", im.size, (255, 255, 255, 255))
        bg.alpha_composite(im)
        im = bg
    rgba, mask = cut_background(np.array(im.convert("RGB")))
    # 작은 얼룩(워터마크·먼지) 제거: 가장 큰 덩어리 + 그 근처만 남김
    lab, n = ndimage.label(mask)
    if n > 1:
        sizes = ndimage.sum(mask, lab, range(1, n + 1))
        keep = np.isin(lab, 1 + np.nonzero(sizes >= sizes.max() * 0.002)[0])
        mask &= keep
        rgba[~keep, 3] = 0
    ys, xs = np.nonzero(mask)
    top, bot, left, right = ys.min(), ys.max(), xs.min(), xs.max()
    scale = min(TARGET_H / float(bot - top), MAX_W / float(right - left))
    foot_x = xs[ys > bot - 40].mean()

    img = Image.fromarray(rgba, "RGBA").convert("RGBa")
    h, w = rgba.shape[:2]
    img = img.resize((max(1, round(w * scale)), max(1, round(h * scale))), Image.LANCZOS).convert("RGBA")
    # 발 중심을 가운데로 하되 몸통이 칸 밖으로 나가지 않게
    ox = CELL / 2 - foot_x * scale
    ox = min(max(ox, 3 - left * scale), CELL - 3 - right * scale)
    ox, oy = round(ox), round(BASELINE - bot * scale)
    out = Image.new("RGBA", (CELL, CELL), (0, 0, 0, 0))
    out.alpha_composite(img, (max(ox, 0), max(oy, 0)), (max(-ox, 0), max(-oy, 0)))
    os.makedirs(OUT_DIR, exist_ok=True)
    dst = os.path.join(OUT_DIR, f"{char_id}_sd.png")
    out.save(dst, optimize=True)
    print(f"{char_id}: scale {scale:.3f} → {os.path.normpath(dst)}")


if __name__ == "__main__":
    args = sys.argv[1:]
    if len(args) < 2 or len(args) % 2:
        print(__doc__); sys.exit(1)
    for i in range(0, len(args), 2):
        process(args[i], args[i + 1])
