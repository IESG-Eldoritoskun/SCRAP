"""Prepare downloaded mechanical robots; run with Blender --background --python.
Original GLBs are read only. Rigid skin weights preserve individual metal parts.
"""
import bpy, os, math, json
from mathutils import Vector, Matrix

PROJECT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SOURCE = os.path.join(os.path.expanduser('~'), 'Downloads', 'modelos')
OUTPUT = os.path.join(PROJECT, 'Assets', 'World', 'ImportedModels')

def prepare(name):
    meshes = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in list(meshes):
        if 'floor' in o.name.lower():
            bpy.data.objects.remove(o, do_unlink=True)
            meshes.remove(o)
    bpy.context.view_layer.update()
    points = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    lo = Vector([min(p[i] for p in points) for i in range(3)])
    hi = Vector([max(p[i] for p in points) for i in range(3)])
    height = 3.5 if name == 'combat_robot' else 3.2
    scale = height / (hi.z-lo.z)
    center = Vector(((lo.x+hi.x)/2, (lo.y+hi.y)/2, lo.z))
    for o in meshes:
        world = o.matrix_world.copy()
        o.parent = None
        for v in o.data.vertices:
            v.co = (world @ v.co-center)*scale
        o.matrix_world = Matrix.Identity(4)
    # Root plus rigid mechanical chains, not organic automatic weights.
    data = bpy.data.armatures.new('HeavyRig')
    rig = bpy.data.objects.new('HeavyRig', data)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    def bone(n, head, tail, parent=None):
        b=data.edit_bones.new(n); b.head=Vector(head)*height; b.tail=Vector(tail)*height
        if parent: b.parent=data.edit_bones[parent]
    bone('Root',(0,0,0),(0,0,.12))
    bone('Pelvis',(0,0,.43),(0,0,.51),'Root')
    bone('Torso',(0,0,.51),(0,0,.76),'Pelvis')
    for side, sign in [('L',1),('R',-1)]:
        x=.2*sign
        bone('Thigh.'+side,(x,0,.43),(x,0,.235),'Pelvis')
        bone('Shin.'+side,(x,0,.235),(x,0,.065),'Thigh.'+side)
        bone('Foot.'+side,(x,0,.065),(x,-.12,.065),'Shin.'+side)
        bone('Arm.'+side,(.29*sign,0,.64),(.33*sign,-.08,.48),'Torso')
    bpy.ops.object.mode_set(mode='OBJECT')
    for o in meshes:
        # Connected islands are assigned as rigid pieces so armor never stretches.
        parent=list(range(len(o.data.vertices)))
        def find(i):
            while parent[i]!=i: parent[i]=parent[parent[i]]; i=parent[i]
            return i
        for e in o.data.edges:
            a,b=e.vertices; parent[find(a)]=find(b)
        islands={}
        for v in o.data.vertices: islands.setdefault(find(v.index),[]).append(v.index)
        groups={n:o.vertex_groups.new(name=n) for n in data.bones.keys()}
        for indices in islands.values():
            c=sum((o.data.vertices[i].co for i in indices),Vector())/len(indices)/height
            side='L' if c.x>=0 else 'R'
            if c.z<.43 and abs(c.x)>.08:
                n=('Foot.' if c.z<.085 else 'Shin.' if c.z<.235 else 'Thigh.')+side
            elif abs(c.x)>.265 and .34<c.z<.73: n='Arm.'+side
            else: n='Torso' if c.z>.49 else 'Pelvis'
            groups[n].add(indices,1,'REPLACE')
        o.parent=rig
        mod=o.modifiers.new('Rigid mechanical skin','ARMATURE');mod.object=rig
    bpy.ops.object.select_all(action='DESELECT')
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active=meshes[0]
    bpy.ops.object.join()
    mesh=bpy.context.object;mesh.name='HeavyBody_LOD0'
    lods=[mesh]
    for level, ratio in [(1,.45),(2,.18)]:
        clone=mesh.copy();clone.data=mesh.data.copy();bpy.context.scene.collection.objects.link(clone)
        clone.name='HeavyBody_LOD'+str(level)
        bpy.context.view_layer.objects.active=clone
        dec=clone.modifiers.new('Distance simplification','DECIMATE');dec.ratio=ratio
        bpy.ops.object.modifier_move_up(modifier=dec.name)
        bpy.ops.object.modifier_apply(modifier=dec.name)
        lods.append(clone)
    scene=bpy.context.scene;scene.render.fps=30
    rig.animation_data_create()
    for label, frames in [('Idle',60),('Walk',48),('Attack',36)]:
        rig.animation_data.action=None
        action=bpy.data.actions.new(label);action.use_fake_user=True;rig.animation_data.action=action
        for frame in range(1,frames+2,2):
            t=(frame-1)/frames;phase=t*math.tau
            for p in rig.pose.bones: p.rotation_mode='XYZ';p.rotation_euler=(0,0,0);p.location=(0,0,0)
            if label=='Idle': rig.pose.bones['Torso'].rotation_euler.x=math.sin(phase)*.012
            elif label=='Walk':
                # Deliberately restrained mechanical gait: short, weighty steps.
                for side,sign in [('L',1),('R',-1)]:
                    swing=math.sin(phase)*sign
                    rig.pose.bones['Thigh.'+side].rotation_euler.x=swing*.13
                    rig.pose.bones['Shin.'+side].rotation_euler.x=-max(0,-swing)*.19
                    rig.pose.bones['Foot.'+side].rotation_euler.x=-swing*.06
                    rig.pose.bones['Arm.'+side].rotation_euler.x=-swing*.035
                rig.pose.bones['Pelvis'].location.y=abs(math.sin(phase))*.012
                rig.pose.bones['Torso'].rotation_euler.y=math.sin(phase)*.012
            else:
                recoil=math.sin(min(1,max(0,(t-.5)*4))*math.pi)*.08
                rig.pose.bones['Torso'].rotation_euler.x=-recoil
                for side in ['L','R']:rig.pose.bones['Arm.'+side].rotation_euler.x=-recoil*1.5
            for p in rig.pose.bones:
                p.keyframe_insert('rotation_euler',frame=frame,group=p.name)
                p.keyframe_insert('location',frame=frame,group=p.name)
        # Ensure exact loop endpoints, independent of the sampling step.
        scene.frame_set(1)
        for p in rig.pose.bones:
            p.keyframe_insert('rotation_euler',frame=frames+1,group=p.name)
            p.keyframe_insert('location',frame=frames+1,group=p.name)
    rig.animation_data.action=bpy.data.actions.get('Idle')
    scene.frame_start=1;scene.frame_end=61;scene.frame_set(1)
    bpy.context.view_layer.update()
    for o in list(scene.objects):
        if o.type=='EMPTY':bpy.data.objects.remove(o,do_unlink=True)
    stats=[]
    for o in lods:
        o.data.calc_loop_triangles();stats.append({'mesh':o.name,'triangles':len(o.data.loop_triangles)})
    with open(os.path.join(OUTPUT,name,'Preparation.json'),'w') as f:
        json.dump({'height':height,'bones':len(data.bones),'lods':stats,'clips':['Idle','Walk','Attack']},f,indent=2)
    return rig

if __name__=='__main__':
    # Reuse the established URP texture extraction and channel conversion.
    conversion=os.path.join(os.path.dirname(os.path.abspath(__file__)),'TextureExport.py')
    text=open(conversion,encoding='utf8').read()
    text=text.replace("root=r'C:\\Users\\etant\\Documents\\SCRAP\\Assets\\World\\ImportedModels'", 'root=OUTPUT')
    text=text.replace("source=r'C:\\Users\\etant\\Downloads\\modelos'", 'source=SOURCE')
    text=text.replace("names=['mech_drone','utility_robot','space_maintenance_robot','flcl_core','ngi_000_-_wp_a_8989']","names=['combat_robot','robot_with_minigun']")
    text=text.replace("manifest=[]","rig=prepare(name)\n    manifest=[]")
    text=text.replace("bake_anim_use_all_actions=False","bake_anim_use_all_actions=True")
    text=text.replace("print('EXPORTED_MODEL'", "bpy.ops.wm.save_as_mainfile(filepath=os.path.join(PROJECT,'SourceArt','HeavyRobots',name+'_Prepared.blend'))\n    print('EXPORTED_MODEL'")
    exec(compile(text,conversion,'exec'))
