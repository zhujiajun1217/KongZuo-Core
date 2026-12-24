import bpy, re, math, json
from pathlib import Path
from mathutils import Vector
ROOT=Path(r'D:\《空座》主策划文件放置\KongZuoCore art01'); OUT=ROOT/'Deliveries'/'BlenderProps_UIAligned'
bpy.ops.object.select_all(action='SELECT'); bpy.ops.object.delete(use_global=False)
scene=bpy.context.scene; root=bpy.data.collections.get('Collection'); root.name='UI 对齐道具库'
def collection(n): c=bpy.data.collections.new(n);scene.collection.children.link(c);return c
def move(o,c):
 for q in list(o.users_collection):q.objects.unlink(o)
 c.objects.link(o)
def mat(n,c,metal=0):
 m=bpy.data.materials.new(n);m.diffuse_color=(*c,1);m.use_nodes=True;m.node_tree.nodes.clear();p=m.node_tree.nodes.new('ShaderNodeBsdfPrincipled');o=m.node_tree.nodes.new('ShaderNodeOutputMaterial');m.node_tree.links.new(p.outputs['BSDF'],o.inputs['Surface']);p.inputs['Base Color'].default_value=(*c,1);p.inputs['Roughness'].default_value=.82;p.inputs['Metallic'].default_value=metal
 if n.startswith('纸张'):
  no=m.node_tree.nodes.new('ShaderNodeTexNoise');no.inputs['Scale'].default_value=62;no.inputs['Detail'].default_value=3
  bump=m.node_tree.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.11;bump.inputs['Distance'].default_value=.012;m.node_tree.links.new(no.outputs['Fac'],bump.inputs['Height']);m.node_tree.links.new(bump.outputs['Normal'],p.inputs['Normal'])
 return m
paper=mat('纸张 · 暖象牙色',(.78,.69,.52));burgundy=mat('封面 · 戏楼暗朱红',(.20,.035,.04));dark=mat('皮革与封边',(.1,.055,.038));brass=mat('旧黄铜',(.4,.24,.07),.7);ink=mat('物品提示字色',(.055,.045,.035))
def texmat(path,name):
 m=bpy.data.materials.new('UI原图贴图 · '+name);m.diffuse_color=(.8,.72,.58,1);m.use_nodes=True;m.node_tree.nodes.clear();p=m.node_tree.nodes.new('ShaderNodeBsdfPrincipled');o=m.node_tree.nodes.new('ShaderNodeOutputMaterial');m.node_tree.links.new(p.outputs['BSDF'],o.inputs['Surface']);p.inputs['Roughness'].default_value=.9;i=bpy.data.images.load(str(path),check_existing=True);i.pack();t=m.node_tree.nodes.new('ShaderNodeTexImage');t.image=i
 noise=m.node_tree.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=7;noise.inputs['Detail'].default_value=5;noise.inputs['Roughness'].default_value=.72
 ramp=m.node_tree.nodes.new('ShaderNodeValToRGB');ramp.color_ramp.elements[0].color=(.74,.62,.43,1);ramp.color_ramp.elements[1].color=(1,.94,.78,1);m.node_tree.links.new(noise.outputs['Fac'],ramp.inputs['Fac'])
 mix=m.node_tree.nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=.30;m.node_tree.links.new(t.outputs['Color'],mix.inputs[1]);m.node_tree.links.new(ramp.outputs['Color'],mix.inputs[2]);m.node_tree.links.new(mix.outputs['Color'],p.inputs['Base Color'])
 grain=m.node_tree.nodes.new('ShaderNodeTexNoise');grain.inputs['Scale'].default_value=68;grain.inputs['Detail'].default_value=3
 bump=m.node_tree.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.24;bump.inputs['Distance'].default_value=.016;m.node_tree.links.new(grain.outputs['Fac'],bump.inputs['Height']);m.node_tree.links.new(bump.outputs['Normal'],p.inputs['Normal']);return m
def box(n,loc,dims,ma,c,bev=.006):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=n;o.dimensions=dims;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);o.data.materials.append(ma);b=o.modifiers.new('圆润磨损边缘','BEVEL');b.width=bev;b.segments=2;o.modifiers.new('加权法线','WEIGHTED_NORMAL');move(o,c);return o
def slab(n,loc,w,h,front,back,c,uvf=(0,0,1,1),uvb=(0,0,1,1),t=.012):
 x,y,z=loc;v=[(x-w/2,y-h/2,z-t/2),(x+w/2,y-h/2,z-t/2),(x+w/2,y+h/2,z-t/2),(x-w/2,y+h/2,z-t/2),(x-w/2,y-h/2,z+t/2),(x+w/2,y-h/2,z+t/2),(x+w/2,y+h/2,z+t/2),(x-w/2,y+h/2,z+t/2)];f=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)];me=bpy.data.meshes.new(n+'网格');me.from_pydata(v,[],f);me.materials.append(texmat(front,n+'正面') if front else paper);me.materials.append(texmat(back,n+'背面') if back else paper);me.materials.append(paper)
 for i,p in enumerate(me.polygons):p.material_index=0 if i==1 else 1 if i==0 else 2
 uv=me.uv_layers.new(name='正反面印刷UV')
 for p in me.polygons:
  r=uvf if p.material_index==0 else uvb if p.material_index==1 else (0,0,1,1);coords=[(r[0],r[1]),(r[0]+r[2],r[1]),(r[0]+r[2],r[1]+r[3]),(r[0],r[1]+r[3])];
  for li,co in zip(p.loop_indices,coords):uv.data[li].uv=co
 o=bpy.data.objects.new(n,me);c.objects.link(o);b=o.modifiers.new('纸边微圆','BEVEL');b.width=.002;b.segments=2;o.modifiers.new('平滑法线','WEIGHTED_NORMAL');return o
def build(key,title,loc,front,back,c):
 uvf=(0,.5,1,.5) if key in ('hint','label','letter','voucher','xuNote') else (0,0,1,1);uvb=(0,0,1,.5) if key in ('hint','label','letter','voucher','xuNote') else (0,0,1,1)
 low=(key+' '+title).lower();x,y,z=loc
 if 'maintenance' in low or '维修钥匙' in title:
  bpy.ops.mesh.primitive_torus_add(major_radius=.036,minor_radius=.009,major_segments=32,minor_segments=10,location=(x-.08,y,z));o=bpy.context.object;o.name=title+'钥匙环';o.data.materials.append(brass);move(o,c);box(title+'钥匙杆',(x+.02,y,z),(.2,.018,.016),brass,c)
  for j,dx in enumerate((.07,.11,.15)):box(title+'齿'+str(j),(x+dx,y+(-.018 if j%2==0 else .018),z),(.018,.038,.016),brass,c);return
 w,h=.19,.25
 if any(s in low for s in ['ticket','voucher','凭证','票根']):w,h=.23,.115
 if any(s in low for s in ['register','登记']):w,h=.22,.17
 if any(s in low for s in ['seatrecord','座次']):w,h=.27,.105
 if 'photo' in low or '照片' in title or '合照' in title:
  box(title+'相纸',(x,y,z-.008),(.22,.15,.016),paper,c);slab(title+'印刷照片',(x,y,z+.004),.205,.14,front,back,c,uvf,uvb);return
 if 'life' in key.lower():
  box(title+'眉笔盒底',(x-.13,y,z),(.18,.055,.032),burgundy,c,.012);box(title+'眉笔盒盖',(x-.13,y,z+.021),(.18,.055,.008),dark,c,.005);box(title+'眉笔盒扣',(x-.13,y-.031,z+.018),(.018,.008,.01),brass,c,.002);slab(title+'账页',(x+.035,y+.015,z+.01),.115,.15,front,back,c);box(title+'地图杂志页芯',(x+.155,y-.008,z),(.12,.16,.035),paper,c,.008);slab(title+'地图杂志封面',(x+.155,y-.008,z+.02),.11,.15,OUT/'EditedTextures'/'LifeMap.png',None,c);return
 if any(s in low for s in ['program','ritual','节目','宣传册']):
  box(title+'页芯',(x,y,z-.012),(w*.97,h*.98,.03),paper,c,.01);slab(title+'封面',(x,y,z+.009),w,h,front,back,c,uvf,uvb,.025);box(title+'书脊',(x-w*.48,y,z+.01),(w*.04,h,.035),burgundy,c);return
 slab(title,loc,w,h,front,back,c,uvf,uvb)
 if any(s in low for s in ['letter','信','voucher','凭证','hint','便签','xunote','纸条']):box(title+'内页',(x,y,z-.014),(w*.94,h*.94,.01),paper,c,.003);box(title+'折角',(x+w*.43,y+h*.43,z+.01),(w*.11,h*.11,.008),paper,c,.002)
assets=ROOT/'Assets'/'KongZuo';gmap={}
for m in assets.rglob('*.meta'):
 try:s=m.read_text(encoding='utf-8')
 except:continue
 g=re.search(r'^guid: ([0-9a-f]{32})\s*$',s,re.M)
 if g:gmap[g.group(1)]=Path(str(m)[:-5])
items=[]
for folder in (assets/'GlobalInteraction'/'Items',assets/'Chapter02'/'Items'):
 for f in sorted(folder.glob('*.asset')):
  if f.stem=='MaintenanceKeyTemplate':continue
  s=f.read_text(encoding='utf-8',errors='ignore');q=re.search(r'^  title: (.*)$',s,re.M);raw=q.group(1).strip() if q else f.stem;title=json.loads(raw) if raw.startswith(chr(34)) else raw
  def res(k):
   z=re.search(r'^  '+k+r': .*?guid: ([0-9a-f]{32})',s,re.M);return gmap.get(z.group(1)) if z else None
  front=res('frontImage');back=res('backImage')
  if f.stem=='Register':front=OUT/'EditedTextures'/'Register_UI.png'
  if f.stem=='WorkRecord':front=OUT/'EditedTextures'/'WorkRecord_UI.png'
  if f.stem=='Ticket':front=OUT/'EditedTextures'/'Ticket_UI.png'
  fallback={'friend':('FriendPhoto.png','FriendPhotoBack.png'),'life':('LifeSheet.png',None),'portrait':('PortraitPhoto.jpg',None),'program':('ProgramFront.png','ProgramBack.png'),'route':('RouteCard.png',None)}
  if f.stem in fallback:
   a,b=fallback[f.stem];front=OUT/'EditedTextures'/a;back=OUT/'EditedTextures'/b if b else None
  items.append((f.stem,title,front,back))
for i,(key,title,front,back) in enumerate(items):
 c=collection(f'{i+1:02d} · {title}');x=(i%5)*.48;y=-(i//5)*.62;front=front if front and front.exists() else None;back=back if back and back.exists() else None;build(key,title,(x,y,.04),front,back,c)
 bpy.ops.object.text_add(location=(x,y-.205,.004));label=bpy.context.object;label.name='物品提示 · '+title;label.data.body=title;label.data.size=.032;label.data.align_x='CENTER';label.data.extrude=.00025;label.data.materials.append(ink);move(label,c)
box('展示底板',(1,-.93,-.06),(2.55,2.55,.06),mat('展示底板',(.15,.13,.12)),root,.025)
for loc,power,size in [((-.5,1.4,3),110,3),((2.8,-1,2.5),80,2.5)]:
 bpy.ops.object.light_add(type='AREA',location=loc);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.rotation_euler=(Vector((1,-.65,0))-o.location).to_track_quat('-Z','Y').to_euler();move(o,root)
bpy.ops.object.camera_add(location=(1,-.93,4));cam=bpy.context.object;cam.rotation_euler=(0,0,0);cam.data.type='ORTHO';cam.data.ortho_scale=3.55;scene.camera=cam;move(cam,root);scene.render.engine='CYCLES';scene.cycles.samples=24;scene.render.resolution_x=1400;scene.render.resolution_y=1000
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'UIAligned_PropLibrary.blend'));print('Created',len(items),'UI inventory props')

