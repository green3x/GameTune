from PIL import Image, ImageDraw, ImageFilter
import os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SIZE = 1024
img = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
d = ImageDraw.Draw(img)
# rounded dark tile
d.rounded_rectangle([40, 40, SIZE-40, SIZE-40], radius=230, fill=(15, 22, 30, 255))
# subtle inner border
d.rounded_rectangle([40, 40, SIZE-40, SIZE-40], radius=230, outline=(47, 66, 50, 255), width=14)
# green accent panel
d.rounded_rectangle([120, 120, SIZE-120, SIZE-120], radius=170, fill=(139, 224, 78, 255))
# top highlight on accent for gradient feel
glow = Image.new("RGBA", (SIZE, SIZE), (0,0,0,0))
gd = ImageDraw.Draw(glow)
gd.ellipse([-260, -420, SIZE+260, 480], fill=(210, 255, 145, 120))
mask = Image.new("L", (SIZE, SIZE), 0)
ImageDraw.Draw(mask).rounded_rectangle([120, 120, SIZE-120, SIZE-120], radius=170, fill=255)
img.paste(Image.alpha_composite(img, glow), (0,0), mask)
d = ImageDraw.Draw(img)

# dark sliders glyph
ink = (12, 25, 8, 255)
xs, xe = 300, 724
ys = [372, 512, 652]
knobs = [560, 404, 500]
w = 34
for y, kx in zip(ys, knobs):
    d.rounded_rectangle([xs, y-w//2, xe, y+w//2], radius=w//2, fill=ink)
    r = 66
    d.ellipse([kx-r, y-r, kx+r, y+r], fill=ink)
    r2 = 24
    d.ellipse([kx-r2, y-r2, kx+r2, y+r2], fill=(139, 224, 78, 255))
    r3 = 10
    d.ellipse([kx-r3, y-r3, kx+r3, y+r3], fill=ink)

sizes = [256, 128, 64, 48, 32, 24, 16]
out = os.path.join(ROOT, "assets", "app.ico")
img.resize((256, 256), Image.LANCZOS).save(out, format="ICO", sizes=[(s, s) for s in sizes])
# also save PNG preview
img.resize((256, 256), Image.LANCZOS).save(os.path.join(ROOT, "assets", "app-preview.png"))
print("icon written", out)
