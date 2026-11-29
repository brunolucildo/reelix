# Draft of the spec 0026 symbol, traced on the model crop (540 x 570 units). Port to
# mobile/scripts/generate-brand-assets.mjs once the preview is approved.
import sys
# Coordinates traced on the model crop (540 x 570).
BOWL = ("M30 160C30 96 74 44 138 42L418 92C478 102 512 150 508 204"
        "C505 244 482 268 448 288L190 410L176 362L372 250L176 128V152H30Z")
STEM = "M30 150H176V460A73 73 0 0 1 30 460Z"
HOLES = "".join(f"M80 {y}h44a8 8 0 0 1 8 8v44a8 8 0 0 1-8 8h-44a8 8 0 0 1-8-8v-44a8 8 0 0 1 8-8Z" for y in (165, 270, 375))
LEG = "M170 370L286 300L494 426A52 52 0 0 1 432 512L170 406Z"
FOLD = "M286 300L346 336L395 313L330 276Z"
CREASE = "M30 152H176V128L30 160Z"

def svg(color=None, w=420, view="18 30 512 500"):
    if color:
        f = dict(bowl=color, stem=color, leg=color, fold='none', hi='none', crease='none')
        defs = ''
    else:
        f = dict(bowl='url(#bowl)', stem='url(#stem)', leg='url(#leg)', fold='url(#fold)', hi='url(#hi)', crease='url(#crease)')
        defs = ('<defs>'
          '<linearGradient id="bowl" gradientUnits="userSpaceOnUse" x1="60" y1="40" x2="480" y2="300"><stop offset="0" stop-color="#FF3B30"/><stop offset=".6" stop-color="#FF3B30"/><stop offset="1" stop-color="#D3241B"/></linearGradient>'
          '<linearGradient id="stem" gradientUnits="userSpaceOnUse" x1="30" y1="140" x2="172" y2="530"><stop offset="0" stop-color="#E9271E"/><stop offset=".5" stop-color="#FF3B30"/><stop offset="1" stop-color="#D3241B"/></linearGradient>'
          '<linearGradient id="leg" gradientUnits="userSpaceOnUse" x1="200" y1="380" x2="500" y2="480"><stop offset="0" stop-color="#E5281F"/><stop offset=".45" stop-color="#F0302A"/><stop offset="1" stop-color="#FF4136"/></linearGradient>'
          '<linearGradient id="fold" gradientUnits="userSpaceOnUse" x1="316" y1="318" x2="334" y2="289"><stop offset="0" stop-color="#5E0A08" stop-opacity=".45"/><stop offset="1" stop-color="#5E0A08" stop-opacity="0"/></linearGradient>'
          '<linearGradient id="crease" gradientUnits="userSpaceOnUse" x1="0" y1="152" x2="0" y2="164"><stop offset="0" stop-color="#5E0A08" stop-opacity=".22"/><stop offset="1" stop-color="#5E0A08" stop-opacity="0"/></linearGradient>'
          '<linearGradient id="hi" gradientUnits="userSpaceOnUse" x1="138" y1="42" x2="138" y2="120"><stop offset="0" stop-color="#FFFFFF" stop-opacity=".18"/><stop offset="1" stop-color="#FFFFFF" stop-opacity="0"/></linearGradient>'
          '</defs>')
    body = (defs +
        f'<path d="{STEM}{HOLES}" fill="{f["stem"]}" fill-rule="evenodd"/>'
        f'<path d="{BOWL}" fill="{f["bowl"]}"/>'
        f'<path d="{BOWL}" fill="{f["hi"]}"/>'
        f'<path d="M30 152H176V164H30Z" fill="{f["crease"]}"/>'
        f'<path d="{LEG}" fill="{f["leg"]}"/>'
        f'<path d="{FOLD}" fill="{f["fold"]}"/>')
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{w}" viewBox="{view}">{body}</svg>'

if __name__ == '__main__':
    open(sys.argv[1], 'w').write(f"""<html><body style="margin:0;background:#0F0F10;display:flex;gap:24px;padding:24px;align-items:center">
<div style="position:relative;width:420px;height:443px"><img src="model-r.png" style="width:420px;position:absolute"></div>{svg()}{svg('#FFFFFF')}</body></html>""")
