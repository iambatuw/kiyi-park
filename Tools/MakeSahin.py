"""Generate the original parked Şahin model.

blender -b --python Tools/MakeSahin.py -- Assets/Kiyi/Resources/Sahin.fbx [preview.png]
"""

from pathlib import Path
import sys

import bpy

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent))
from MakeAnadol import bodywork, cabin, cylinder, export_car, finish, render_preview, solid


def make_car():
    paint = finish('Fildişi', (.79, .69, .48), .42)
    glass = finish('Füme cam', (.045, .075, .096), .69)
    rubber = finish('Koyu kauçuk', (.028, .032, .034), .14)
    steel = finish('Gümüş jant kapağı', (.55, .61, .64), .57, .5)
    ivory = finish('Far', (.85, .85, .71), .47)
    red = finish('Kırmızı lamba', (.64, .04, .026), .49)
    amber = finish('Turuncu lamba', (.94, .29, .018), .46)
    bodywork(paint, [(-2.09, .773, .88), (-2.01, .792, .906), (-1.25, .809, .914),
                     (-.62, .807, .935), (.25, .808, .925), (.79, .799, .891),
                     (1.25, .792, .845), (2.03, .778, .801), (2.09, .755, .779)])
    cabin(paint, glass, rubber,
          lower=[(-.715, -1.06, .90), (.715, -1.06, .90), (.71, .75, .91), (-.71, .75, .91)],
          upper=[(-.635, -.71, 1.39), (.635, -.71, 1.39), (.625, .40, 1.39), (-.625, .40, 1.39)],
          roof_height=1.439)
    solid('Şasi', (1.30, 2.56, .115), (0, 0, .264), rubber)
    for end in (-1, 1):
        solid('Siyah tampon', (1.63, .16, .16), (0, end*2.076, .411), rubber, .028)
        solid('Plaka', (.41, .021, .105), (0, end*2.161, .424), ivory, .006)
    solid('Ön ızgara', (1.44, .074, .16), (0, 2.069, .65), rubber, .012)
    solid('Arka panel', (1.40, .063, .18), (0, -2.078, .72), rubber, .012)
    for height in (.601, .631, .661, .691):
        solid('Izgara çizgisi', (.71, .017, .009), (0, 2.114, height), steel, .003)

    for side in (-1, 1):
        x = side*.566
        solid('Köşeli ön far', (.254, .034, .118), (x, 2.111, .655), ivory, .012)
        solid('Ön sinyal', (.088, .029, .105), (side*.733, 2.099, .653), amber, .008)
        solid('Arka stop', (.202, .025, .117), (x, -2.117, .731), red, .013)
        solid('Arka sinyal', (.079, .028, .117), (side*.708, -2.117, .731), amber, .01)
        solid('Kapı çıtası', (.033, 2.7, .041), (side*.792, -.076, .567), rubber, .011)
        solid('Orta direk', (.03, .063, .429), (side*.684, -.17, 1.146), rubber, .005)
        for z in (-.65, .27):
            solid('Kapı kolu', (.027, .134, .035), (side*.802, z, .784), rubber, .008)
        for z in (-.94, -.26, .61):
            solid('Kapı birleşimi', (.016, .013, .366), (side*.79, z, .631), rubber, .005)
        solid('Ayna', (.147, .095, .078), (side*.810, .585, .981), rubber, .015)
        for z in (-1.25, 1.25):
            cylinder('Lastik', (side*.707, z, .291), .291, .163, rubber, axle=True, vertices=32)
            cylinder('Jant kapağı', (side*.796, z, .291), .163, .023, steel, axle=True)
            cylinder('Jant göbeği', (side*.811, z, .291), .075, .012, rubber, axle=True)
    return [obj for obj in bpy.context.scene.objects if obj.type == 'MESH']


if __name__ == '__main__':
    output, *preview = map(Path, sys.argv[sys.argv.index('--') + 1:])
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete()
    car = make_car()
    if preview:
        render_preview(preview[0])
    export_car(car, output, 'Tofaş Şahin')
