import bpy, os, json, struct, re
import numpy as np
root=r'C:\Users\etant\Documents\SCRAP\Assets\World\ImportedModels'
source=r'C:\Users\etant\Downloads\modelos'
names=['mech_drone','utility_robot','space_maintenance_robot','flcl_core','ngi_000_-_wp_a_8989']
os.makedirs(root,exist_ok=True)
for name in names:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    path=os.path.join(source,name+'.glb')
    with open(path,'rb') as f:
        f.read(12);length,kind=struct.unpack('<II',f.read(8));gltf=json.loads(f.read(length).decode('utf8'))
    bpy.ops.import_scene.gltf(filepath=path)
    bpy.context.scene.frame_set(1);bpy.context.view_layer.update()
    out=os.path.join(root,name);texdir=os.path.join(out,'Textures');os.makedirs(texdir,exist_ok=True)
    def clean(s):return re.sub(r'[^a-zA-Z0-9_-]','_',s)
    def upstream(socket,seen=None):
        if seen is None:seen=set()
        for link in socket.links:
            node=link.from_node
            if node in seen:continue
            seen.add(node)
            if node.type=='TEX_IMAGE' and node.image:return node.image
            for input in node.inputs:
                image=upstream(input,seen)
                if image:return image
        return None
    saved={}
    def save_image(image,suffix):
        if not image:return None
        key=image.name+suffix
        if key in saved:return saved[key]
        # FBX uses original glTF textures; copy them explicitly for URP materials.
        file=clean(image.name)+'_'+suffix+'.png'
        if max(image.size)>2048:
            factor=2048/max(image.size);image.scale(max(1,round(image.size[0]*factor)),max(1,round(image.size[1]*factor)))
        image.filepath_raw=os.path.join(texdir,file);image.file_format='PNG';image.save()
        saved[key]='Textures/'+file
        return saved[key]
    manifest=[]
    for mat in bpy.data.materials:
        if not mat.use_nodes:continue
        node=next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None)
        if not node:continue
        raw=next((m for m in gltf.get('materials',[]) if m.get('name')==mat.name),{})
        pbr=raw.get('pbrMetallicRoughness',{})
        record=dict(name=mat.name,color=pbr.get('baseColorFactor',[1,1,1,1]),metallic=pbr.get('metallicFactor',1),roughness=pbr.get('roughnessFactor',1),emission=raw.get('emissiveFactor',[0,0,0]),alpha=raw.get('alphaMode','OPAQUE'),doubleSided=raw.get('doubleSided',False))
        base=upstream(node.inputs['Base Color']);normal=upstream(node.inputs['Normal'])
        record['baseMap']=save_image(base,'Base')
        record['normalMap']=save_image(normal,'Normal')
        emsocket=node.inputs.get('Emission Color') or node.inputs.get('Emission')
        record['emissionMap']=save_image(upstream(emsocket),'Emission') if emsocket else None
        metal=upstream(node.inputs['Metallic']);rough=upstream(node.inputs['Roughness'])
        if metal or rough:
            image=metal or rough
            if max(image.size)>2048:
                scale=2048/max(image.size);image.scale(round(image.size[0]*scale),round(image.size[1]*scale))
            width,height=image.size
            data=np.array(image.pixels[:],dtype=np.float32).reshape((-1,4))
            packed=np.ones_like(data);packed[:,:3]=0
            packed[:,0]=(data[:,2] if metal else 1)*record['metallic']
            packed[:,3]=1-(data[:,1] if rough else 1)*record['roughness']
            image2=bpy.data.images.new(clean(mat.name)+'_MetallicSmoothness',width,height,alpha=True)
            image2.colorspace_settings.name='Non-Color';image2.pixels.foreach_set(packed.ravel())
            image2.filepath_raw=os.path.join(texdir,clean(mat.name)+'_MetallicSmoothness.png');image2.file_format='PNG';image2.save()
            record['metallicMap']='Textures/'+clean(mat.name)+'_MetallicSmoothness.png'
        else:record['metallicMap']=None
        manifest.append(record)
    bpy.ops.object.select_all(action='DESELECT')
    objects=[o for o in bpy.context.scene.objects if o.type in {'MESH','ARMATURE','EMPTY'}]
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=next(o for o in objects if o.type=='MESH')
    bpy.ops.export_scene.fbx(filepath=os.path.join(out,name+'.fbx'),use_selection=True,object_types={'MESH','ARMATURE','EMPTY'},axis_forward='-Z',axis_up='Y',add_leaf_bones=False,bake_anim=bool(bpy.data.actions),bake_anim_use_nla_strips=True,bake_anim_use_all_actions=False,bake_anim_simplify_factor=0,path_mode='STRIP')
    with open(os.path.join(out,'Materials.json'),'w',encoding='utf8') as f:json.dump(dict(source=gltf['asset'],materials=manifest),f,indent=2)
    print('EXPORTED_MODEL',name,'materials',len(manifest),'actions',len(bpy.data.actions),flush=True)
print('CONVERSION_COMPLETE',flush=True)
