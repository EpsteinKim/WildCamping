"""Writes the seven journal pages and the empty last one as pictures of pencil on paper.
python make_pages.py <NanumPenScript-Regular.ttf> Assets/Art/Places   (needs pillow and numpy)"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

PAGES = ["""9월 3일. 맑다가 저녁에 흐림.

물가에 짐을 풀었다. 텐트 자리를 두 번 옮겼다. 처음 자리는 등에 돌이 배겼다.
저녁은 쌀밥과 멸치. 냄비 바닥을 조금 태웠다.
해가 진 뒤에도 북쪽 큰 벽은 한참 밝았다.

물수제비 여섯 번. 본 사람은 없다.""",
"""9월 5일. 아침 안개, 낮에는 맑음.

물가를 따라 북쪽으로 조금 걸으면 나무들이 물속에 서 있다. 전에는 저기까지 땅이었나 보다. 세어 보니 열일곱 그루.
물이 잔잔하면 나무가 두 배로 길어 보인다.
점심은 어제 남은 밥.

밑동 쪽에서 큰 것이 한 번 뒤척였다. 낚싯대를 두고 온 날이었다.""",
"""9월 8일. 바람 셈.

고개에 올라서니 호수가 한눈에 들어온다. 며칠을 걸은 물가가 손바닥만 하다.
여기 나무는 동쪽으로 누워 자란다. 나도 반나절 서 있었더니 모자가 그쪽으로 갔다.
돌담은 누가 쌓았는지 모르겠다. 낮은 데에 세 개 더 얹었다. 안에 앉으면 바람이 머리 위로만 지나간다.

라면. 물이 늦게 끓었다.""",
"""9월 12일. 구름 조금.

아래에서 볼 때 젖은 바위가 자꾸 반짝여서 올라와 봤다. 바위틈에 못이 있었다.
손을 넣고 스물까지 세려다가 열둘에 뺐다.
작은 물고기가 산다. 일어서면 없고, 앉아 있으면 다시 나온다.

비스킷 네 개와 찬물. 신발을 말리느라 오후를 다 썼다.""",
"""9월 15일. 종일 비.

빈집 같더니 정말 빈집이었다. 난로 하나, 침상 하나, 못에 걸린 밧줄.
장작을 조금 썼고, 비가 그친 사이에 쓴 만큼 다시 패 두었다.
등은 처마에 걸었다. 여기서 물가가 보이니 물가에서도 이게 보일 것이다.
콩 통조림. 깡통은 씻어서 선반에 올렸다.
비가 오기 전에 호수에 동그라미가 잔뜩 번졌다. 물고기가 먼저 안다.

지붕이 한 군데 샌다. 양동이에 물 떨어지는 소리를 듣다가 잤다.""",
"""9월 19일. 맑고 추움.

벽 밑에 와서 앉았다. 고개를 끝까지 젖혀도 위가 안 보인다.
바위에 손을 대 보면 해가 든 쪽은 따뜻하고, 한 뼘 옆 그늘은 얼음 같다.
가끔 위에서 잔돌이 떨어진다. 소리가 먼저 오고 돌은 나중에 온다.

주먹밥 두 개를 싸 와서 하나만 먹었다. 내일 날이 좋으면 가 본다.""",
"""9월 20일. 아래는 구름, 위는 맑음.

돌탑이 먼저 와 있었다. 납작한 돌을 하나 골라 얹었다.
남은 주먹밥을 먹었다. 얼어서 천천히 씹었다.
해가 뜨자 돌탑 그림자가 구름 위에 길게 누웠다. 호수는 그 밑 어디쯤일 것이다.

연필이 많이 짧아졌다. 한 장 남았는데 그냥 비워 둔다.""",
"",
# Not of the journal: the sheet in the tin on the island, where whoever rows over writes a line. Saved as island_note_d.jpg.
"""섬 깡통. 온 사람은 적고 갈 것.

5월 2일. 흐림. 감자 두 알 구움. 물새 둥지에 알 셋. 그쪽으로는 안 감.
6월 11일. 맑음. 피라미 다섯, 소금만. 벽이 물속에 거꾸로 섰다.
8월 20일. 소나기. 배를 뒤집어 놓고 그 밑에서 비를 피함. 젖은 건빵.
10월 7일. 첫 서리. 미역국. 까마귀가 소나무에서 끝까지 안 내려옴.

종이 남음. 연필은 깡통 바닥에.""",
# The sheet under a stone at the tarn behind the summit. Saved as tarn_note_d.jpg.
"""정상 너머 물. 온 사람은 적고 갈 것.

7월 3일. 맑음. 한낮에는 물도 고기도 잠잠. 해가 턱에 걸리자 돌 곁까지 나옴.
7월 4일. 깔따구가 낮게 날고 동그라미가 번지더니 비. 그 전이 제일 바빴음.
7월 5일. 비 그침. 또 동그라미. 밥을 태움.
8월 9일. 은빛 나는 놈 하나. 아래 호수에는 없는 것. 돌려보냄.

내려가서 말하지 않기로 함."""]

W, H, LEFT, TOP, LINE, SIZE = 1024, 1453, 118, 158, 76, 66
font, out = sys.argv[1], sys.argv[2]

def soft(rng, cells):  # smooth noise, 0..1
    a = Image.fromarray((rng.random((cells * H // W + 2, cells + 2)) * 255).astype(np.uint8)); return np.asarray(a.resize((W, H), Image.BICUBIC), np.float32) / 255

for k, text in enumerate(PAGES):
    rng = np.random.default_rng(100 + k)
    paper = np.ones((H, W, 3), np.float32) * np.array([.86, .82, .73])
    paper *= (1 + (soft(rng, 5) - .5) * .09 + (soft(rng, 40) - .5) * .05 + rng.normal(0, .012, (H, W)))[..., None]
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    edge = np.minimum(np.minimum(x, W - x), np.minimum(y, H - y)) / 60 + soft(rng, 14) * .8
    paper *= (1 - .22 * np.exp(-edge * 2))[..., None] * np.array([1, .985, .95]) ** np.exp(-edge)[..., None]
    for at, along in ((H * .5 + rng.normal(0, 8), y), (W * .5 + rng.normal(0, 6), x)):  # folded twice to fit a pocket
        d = along - at + (soft(rng, 6) - .5) * 5; paper *= (1 + .07 * np.exp(-(d - 2) ** 2 / 5) - .1 * np.exp(-(d + 1.5) ** 2 / 5) - .025 * np.exp(-np.abs(d) / 25))[..., None]
    for _ in range(rng.integers(1, 4)):  # drops of something
        cx, cy, r = rng.uniform(80, W - 80), rng.uniform(200, H - 80), rng.uniform(14, 60); d = np.hypot(x - cx, y - cy) / r + (soft(rng, 12) - .5) * .25
        paper *= (1 - np.array([.05, .08, .13]) * ((d < 1) * .5 + np.exp(-(d - 1) ** 2 / .006))[..., None])
    for n in range(int((H - TOP - 60) / LINE) + 1):
        d = y - (TOP + n * LINE + x * .002); paper *= 1 - np.array([.16, .1, .05]) * (np.exp(-d * d / 1.6) * (.6 + .4 * soft(rng, 60)))[..., None]

    ink = Image.new('L', (W, H), 0); face = lambda s: ImageFont.truetype(font, s); base = face(SIZE); row = 0; drift = 0
    for para in text.split('\n'):
        words = para.split(); lines, now = [], ''
        for w in words:
            if base.getlength(now + ' ' + w) > W - LEFT - 84 and now: lines.append(now); now = w
            else: now = (now + ' ' + w).strip()
        lines.append(now)
        for s in lines:
            px = LEFT + rng.normal(0, 5); tilt = rng.normal(0, .0035)
            for c in s:
                f = face(int(SIZE * rng.uniform(.95, 1.06))); drift = drift * .8 + rng.normal(0, .8)
                if c != ' ':
                    g = Image.new('L', (120, 120), 0); ImageDraw.Draw(g).text((24, 84), c, 255 - int(rng.uniform(0, 45)), font=f, anchor='ls'); g = g.rotate(rng.normal(0, 1.8), Image.BICUBIC, center=(50, 70))
                    ink.paste(255, (int(px) - 24, int(TOP + row * LINE - 8 + drift + (px - LEFT) * tilt) - 84), g)
                px += f.getlength(c) * rng.uniform(.97, 1.04) + (rng.uniform(0, 5) if c == ' ' else 0)
            row += 1
    assert TOP + (row - 1) * LINE < H - 40, f'page {k + 1} is too long: {row} lines'
    a = np.asarray(ink.filter(ImageFilter.GaussianBlur(.7)), np.float32) / 255
    # Pencil catches on the grain of the paper.
    a = (a * (.72 + .4 * np.clip(rng.normal(.5, .33, (H, W)), 0, 1)) * (.82 + .25 * soft(rng, 9)))[..., None]
    paper = paper * (1 - np.clip(a, 0, 1) * .86) + np.array([.16, .16, .18]) * np.clip(a, 0, 1) * .6
    Image.fromarray((np.clip(paper, 0, 1) * 255).astype(np.uint8)).save(f'{out}/{({8: "island_note", 9: "tarn_note"}).get(k, f"page_{k}")}_d.jpg', quality=90)
    print('page', k, row, 'lines')
