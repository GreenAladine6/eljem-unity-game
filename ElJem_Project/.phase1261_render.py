from pathlib import Path

import bpy

root=Path(bpy.data.filepath).parent
scene=bpy.data.scenes['PRESENT_DAY_INSPECTION']
name='Present day | Architecture'
for ft,width,height,label in ((1,1440,920,'Exterior'),(40,715,465,'Front'),(80,715,465,'Side'),
                              (120,715,465,'Interior'),(160,1760,845,'Comparison')):
    layer_name='Comparison | Both states' if ft==160 else name
    bpy.context.window.view_layer=scene.view_layers[layer_name]
    for layer in scene.view_layers:
        layer.use=layer.name==layer_name
    scene.frame_set(ft)
    scene.render.resolution_x=width
    scene.render.resolution_y=height
    scene.render.filepath=str(root/f'.phase1261_render_{label}.png')
    bpy.ops.render.render(write_still=True,scene=scene.name)
