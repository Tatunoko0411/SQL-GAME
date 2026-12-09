"""SQL クエストの背景・UIテクスチャを生成する。
使い方: python Tools/gen_art.py   (出力: Assets/Resources/Art/*.png)
"""
import math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Resources", "Art")
os.makedirs(OUT, exist_ok=True)
random.seed(7)


def save(img, name):
    img.save(os.path.join(OUT, name + ".png"))
    print("wrote", name)


# ---------------- 背景 ----------------
def background(W=1920, H=1080):
    y = np.linspace(0, 1, H)[:, None]
    x = np.linspace(0, 1, W)[None, :]
    top = np.array([8, 12, 32]); mid = np.array([18, 30, 72]); bot = np.array([10, 16, 40])
    t = np.clip(y / 0.62, 0, 1)
    col = (top * (1 - t) + mid * t)[..., None, :].repeat(1, axis=1) * np.ones((1, W, 1))
    below = y > 0.62
    tb = np.clip((y - 0.62) / 0.38, 0, 1)
    col = np.where(below[..., None], (mid * (1 - tb) + bot * tb)[:, None, :] * np.ones((1, W, 1)), col)
    # 地平線のグロー
    glow = np.exp(-((y - 0.62) ** 2) / 0.004) * (0.6 + 0.4 * np.exp(-((x - 0.5) ** 2) / 0.08))
    col = col + glow[..., None] * np.array([30, 140, 200])
    # 左上・右上のぼんやりした光
    for cx, cy, c, r in [(0.15, 0.2, (70, 40, 140), 0.05), (0.85, 0.15, (20, 90, 150), 0.06)]:
        d = (x - cx) ** 2 + ((y - cy) * H / W) ** 2
        col = col + np.exp(-d / r)[..., None] * np.array(c) * 0.6
    img = Image.fromarray(np.clip(col, 0, 255).astype(np.uint8), "RGB").convert("RGBA")

    over = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(over)
    # 星
    for _ in range(260):
        sx, sy = random.randrange(W), random.randrange(int(H * 0.58))
        a = random.randint(60, 220); s = random.choice([1, 1, 1, 2])
        d.ellipse([sx, sy, sx + s, sy + s], fill=(200, 230, 255, a))
    # 遠近グリッドの床
    hy = int(H * 0.62); vx = W / 2
    for i in range(-40, 41):
        x0 = vx + i * 120
        d.line([(vx + i * 6, hy), (x0 * 1.0 + (x0 - vx) * 3, H)], fill=(60, 200, 255, 70), width=2)
    for k in range(1, 26):
        yy = hy + (H - hy) * (k / 25) ** 2.2
        d.line([(0, yy), (W, yy)], fill=(60, 200, 255, int(30 + 70 * k / 25)), width=2)
    # 浮かぶデータの柱（テーブル風の箱）
    for _ in range(14):
        bx = random.randrange(40, W - 200); by = random.randrange(int(H * 0.15), int(H * 0.55))
        bw = random.randrange(90, 180); rows = random.randrange(3, 6); rh = 14
        a = random.randint(25, 60)
        d.rectangle([bx, by, bx + bw, by + rows * rh], outline=(120, 220, 255, a + 30), width=1)
        d.rectangle([bx, by, bx + bw, by + rh], fill=(80, 200, 255, a))
        for r in range(1, rows):
            d.line([(bx, by + r * rh), (bx + bw, by + r * rh)], fill=(120, 220, 255, a), width=1)
        cx = bx + bw // 3
        d.line([(cx, by), (cx, by + rows * rh)], fill=(120, 220, 255, a), width=1)
    # 流れる 0/1
    try:
        font = ImageFont.truetype("consola.ttf", 16)
    except OSError:
        font = ImageFont.load_default()
    for _ in range(40):
        fx = random.randrange(W); fy = random.randrange(int(H * 0.6))
        for j in range(random.randrange(4, 12)):
            d.text((fx, fy + j * 18), random.choice("01"), fill=(90, 255, 180, max(0, 90 - j * 8)), font=font)
    blur = over.filter(ImageFilter.GaussianBlur(3))
    img = Image.alpha_composite(img, blur)
    img = Image.alpha_composite(img, over)
    # ビネット
    vig = np.clip(1 - 0.55 * (((x - 0.5) * 1.6) ** 2 + ((y - 0.5) * 1.6) ** 2), 0.35, 1)
    arr = np.array(img).astype(float)
    arr[..., :3] *= vig[..., None]
    save(Image.fromarray(arr.clip(0, 255).astype(np.uint8)), "bg")


# ---------------- 9スライス用のパーツ ----------------
def rounded(size, radius, fill_top, fill_bot, border, bw=2, glow=None, ss=4):
    S = size * ss
    grad = Image.new("RGBA", (S, S))
    gd = ImageDraw.Draw(grad)
    for yy in range(S):
        t = yy / (S - 1)
        c = tuple(int(fill_top[i] * (1 - t) + fill_bot[i] * t) for i in range(4))
        gd.line([(0, yy), (S, yy)], fill=c)
    mask = Image.new("L", (S, S), 0)
    m = ImageDraw.Draw(mask)
    pad = (4 if glow else 0) * ss
    m.rounded_rectangle([pad, pad, S - 1 - pad, S - 1 - pad], radius * ss, fill=255)
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    img.paste(grad, (0, 0), mask)
    d = ImageDraw.Draw(img)
    if border:
        d.rounded_rectangle([pad, pad, S - 1 - pad, S - 1 - pad], radius * ss, outline=border, width=bw * ss)
    # 上辺のハイライト
    d.line([(pad + radius * ss, pad + bw * ss + ss), (S - pad - radius * ss, pad + bw * ss + ss)], fill=(255, 255, 255, 40), width=ss)
    img = img.resize((size, size), Image.LANCZOS)
    if glow:
        g = Image.new("RGBA", (size, size), (0, 0, 0, 0))
        ImageDraw.Draw(g).rounded_rectangle([4, 4, size - 5, size - 5], radius, outline=glow, width=3)
        g = g.filter(ImageFilter.GaussianBlur(2.5))
        img = Image.alpha_composite(g, img)
    return img


def ui():
    cyan = (90, 210, 255, 255)
    save(rounded(64, 14, (16, 24, 52, 225), (10, 16, 36, 235), (70, 170, 230, 200), glow=(60, 190, 255, 160)), "panel")
    save(rounded(64, 10, (6, 10, 22, 240), (8, 12, 26, 240), (50, 90, 140, 200)), "code")
    save(rounded(48, 10, (44, 92, 160, 255), (24, 52, 104, 255), (110, 200, 255, 230)), "btn")
    save(rounded(48, 10, (64, 130, 210, 255), (34, 76, 140, 255), (170, 235, 255, 255)), "btn_hover")
    save(rounded(48, 10, (18, 40, 84, 255), (30, 66, 124, 255), (110, 200, 255, 255)), "btn_active")
    save(rounded(48, 10, (30, 170, 150, 255), (16, 110, 100, 255), (140, 255, 220, 255)), "btn_on")
    save(rounded(48, 10, (40, 160, 90, 255), (20, 105, 60, 255), (150, 255, 180, 255)), "btn_run")
    save(rounded(48, 8, (4, 18, 14, 255), (8, 26, 20, 255), (60, 200, 130, 220)), "field")
    save(rounded(48, 8, (6, 30, 22, 255), (10, 40, 30, 255), (120, 255, 180, 255)), "field_focus")
    save(rounded(32, 4, (22, 32, 60, 220), (18, 26, 50, 220), (50, 80, 120, 160), bw=1), "cell")
    save(rounded(32, 4, (36, 80, 140, 240), (24, 56, 104, 240), (90, 180, 240, 220), bw=1), "head")



# ---------------- ブロックゲーム用 ----------------
def robot(size=128, ss=4):
    S = size * ss; img = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    u = S / 128
    d.ellipse([18*u, 22*u, 110*u, 114*u], fill=(0, 0, 0, 70))                       # 影
    d.rounded_rectangle([20*u, 18*u, 108*u, 106*u], 26*u, fill=(235, 240, 250), outline=(60, 90, 140), width=int(4*u))
    d.rounded_rectangle([32*u, 30*u, 96*u, 72*u], 14*u, fill=(30, 40, 70))          # 顔パネル
    for ex in (48, 80):
        d.ellipse([(ex-8)*u, 42*u, (ex+8)*u, 58*u], fill=(90, 230, 255))
    d.polygon([(64*u, 4*u), (50*u, 20*u), (78*u, 20*u)], fill=(255, 190, 60))       # 進行方向の矢印（上）
    d.rounded_rectangle([40*u, 82*u, 88*u, 94*u], 6*u, fill=(255, 120, 90))
    d.ellipse([10*u, 52*u, 24*u, 76*u], fill=(90, 120, 170)); d.ellipse([104*u, 52*u, 118*u, 76*u], fill=(90, 120, 170))
    img = img.resize((size, size), Image.LANCZOS)
    for i in range(4):
        save(img.rotate(-90 * i, resample=Image.BICUBIC), f"robot_{i}")


def star_goal(size=128):
    S = size * 4; img = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    cx = cy = S / 2; pts = []
    for k in range(10):
        r = S * (0.44 if k % 2 == 0 else 0.19); a = -math.pi / 2 + k * math.pi / 5
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    d.polygon(pts, fill=(255, 215, 60), outline=(255, 150, 30))
    img = img.resize((size, size), Image.LANCZOS)
    g = img.filter(ImageFilter.GaussianBlur(6))
    save(Image.alpha_composite(g, img), "goal")


def tiles():
    f = Image.new("RGBA", (64, 64), (26, 40, 70, 255)); d = ImageDraw.Draw(f)
    d.rectangle([0, 0, 63, 63], outline=(60, 110, 170, 255)); d.rectangle([2, 2, 61, 61], outline=(36, 56, 92, 255))
    save(f, "floor")
    w = Image.new("RGBA", (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(w)
    d.rounded_rectangle([1, 1, 62, 62], 8, fill=(70, 60, 110, 255), outline=(150, 130, 220, 255), width=2)
    d.line([(6, 22), (58, 22)], fill=(110, 95, 170, 255), width=2); d.line([(6, 42), (58, 42)], fill=(110, 95, 170, 255), width=2)
    d.line([(32, 4), (32, 22)], fill=(110, 95, 170, 255), width=2); d.line([(18, 22), (18, 42)], fill=(110, 95, 170, 255), width=2)
    d.line([(46, 22), (46, 42)], fill=(110, 95, 170, 255), width=2); d.line([(32, 42), (32, 60)], fill=(110, 95, 170, 255), width=2)
    save(w, "wall")
    save(rounded(48, 10, (255, 255, 255, 255), (215, 215, 215, 255), (255, 255, 255, 255), bw=2), "block")


def icons():
    S = 1024; img = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for i, yy in enumerate((620, 440, 260)):                                          # データベースの円柱
        d.rectangle([232, yy, 792, yy + 180], fill=(40, 120, 200))
        d.ellipse([232, yy + 110, 792, yy + 250], fill=(40, 120, 200))
        d.ellipse([232, yy - 70, 792, yy + 70], fill=(110, 210, 255), outline=(200, 245, 255), width=10)
    d.ellipse([232, 190, 792, 330], fill=(140, 225, 255), outline=(220, 250, 255), width=10)
    save(img.resize((256, 256), Image.LANCZOS), "icon_sql")
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    def blk(x, y, w, c):
        d.rounded_rectangle([x, y, x + w, y + 150], 30, fill=c, outline=(255, 255, 255), width=8)
        d.rounded_rectangle([x + 70, y - 22, x + 170, y + 22], 14, fill=c)
    blk(160, 190, 620, (255, 200, 40)); blk(220, 380, 600, (255, 150, 40)); blk(300, 570, 520, (80, 140, 255)); blk(220, 760, 600, (255, 150, 40))
    save(img.resize((256, 256), Image.LANCZOS), "icon_blocks")


# 背景・ロボット・ゴール・壁・床・メニューのアイコンは ChatGPT で作った画像を使っている。
# 上書きしないように、ここで作るのは UI の枠（パネル・ボタンなど）とブロックの形だけにする。
ui()
save(rounded(48, 10, (255, 255, 255, 255), (215, 215, 215, 255), (255, 255, 255, 255), bw=2), "block")
