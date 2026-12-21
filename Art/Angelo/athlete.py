"""Generate the editable Turfquake uniform kit and its lightweight Unity mesh data.

Run with Angelo --background --factory-startup --python-exit-code 1 --python Art/Angelo/athlete.py.
The local coordinates below are x right, y up, z forward (Unity yards).
The Angelo scene uses the normal Z-up convention. All joints are in rest pose.
"""
import bpy
import math
import struct
from math import cos, sin, pi
from mathutils import Vector
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets" / "Resources"
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "IMPERIAL"
GEAR = [
    ("Jersey","e93018"), ("Panel","101f44"), ("Flash","ffb318"), ("Ivory","fff3d5"),
    ("Undersuit","0f1425"), ("Skin","a45436"), ("Shell","f63817"), ("Visor","fda021"),
    ("Steel","516073"), ("Mask","121c33"), ("Tread","282845"), ("Chest","fff6df"),
    ("Patch","ffa211"), ("Leather","9c4015"), ("Glove","fa4120"), ("Socket","030811"),
    ("Pants","1b2950"), ("Tape","e0e5e5"), ("Lace","fff9e6"), ("ShellTrim","fff2df"),
    ("Name","fff1dd")
]
SHIRT,PANEL,FLASH,IVORY,BLACK,SKIN,SHELL,GLASS,STEEL,MASK,TREAD,NUMBER,PATCH,LEATHER,GLOVE,SOCKET,PANTS,TAPE,LACE,STRIPE,NAME=range(len(GEAR))
mats=[]
for name, color in GEAR:
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple((int(color[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    m.metallic=.58 if name in ("Shell","Steel","Visor","Mask") else .05
    m.roughness=.18 if m.metallic>.4 else .55
    shader=m.node_tree.nodes.get("Principled BSDF")
    if shader:
        shader.inputs["Base Color"].default_value=m.diffuse_color
        shader.inputs["Metallic"].default_value=m.metallic
        shader.inputs["Roughness"].default_value=m.roughness
    mats.append(m)

# Rigid sections overlap under cloth, straps and joint pads so every part
# can be animated without distorting the numbers, helmet or cage.
pivots=[("Hips",-1,(0,1.05,0)), ("Spine",0,(0,1.14,0)), ("Helmet",1,(0,1.97,0))]
for name, parent, x,y,z in [
        ("Shoulder",1,.529,1.795,0),("Elbow",3,.609,1.354,0),("Wrist",5,.606,.965,.058),
        ("Thigh",0,.203,1.042,0),("Knee",9,.209,.571,.024),("Ankle",11,.21,.138,-.008)]:
    for n,side in enumerate((-1,1)):
        pivots.append((name+(".L" if n==0 else ".R"),parent+(n if parent>=3 else 0),(side*x,y,z)))
pivots.append(("Football",-1,(0,0,0)))
objects=[]
def cv(v): return Vector((v[0],v[2],v[1]))
def triple(v): return (v[0],v[2],v[1])
for i,(name,parent,pivot) in enumerate(pivots):
    obj=bpy.data.objects.new(name,None)
    obj.empty_display_type='PLAIN_AXES'
    obj.empty_display_size=.08
    obj["joint"]=i
    scene.collection.objects.link(obj)
    if parent>=0:
        obj.parent=objects[parent]
        obj.location=cv(pivot)-cv(pivots[parent][2])
    else: obj.location=cv(pivot)
    objects.append(obj)

parts=[]
def geometry(label, bone, mat, verts, faces, uvs=None, smooth=True):
    anchor=cv(pivots[bone][2])
    mesh=bpy.data.meshes.new(label)
    mesh.from_pydata([cv(v)-anchor for v in verts],[],[tuple(reversed(f)) for f in faces])
    obj=bpy.data.objects.new(label,mesh)
    scene.collection.objects.link(obj)
    obj.parent=objects[bone]
    obj["materialKey"]=mat
    mesh.materials.append(mats[mat])
    layer=mesh.uv_layers.new(name='Kit')
    if uvs is not None:
        for loop in mesh.loops: layer.data[loop.index].uv=uvs[loop.vertex_index]
    if smooth: mesh.polygons.foreach_set("use_smooth",[True]*len(mesh.polygons))
    mesh.update()
    parts.append((obj,bone,mat))
    return obj

def strip(label,bone,mat,points,rows,cols,wrap=False,reverse=False,uv=None,smooth=True,caps=False):
    faces=[]
    for row in range(rows-1):
        for col in range(cols if wrap else cols-1):
            a=row*cols+col
            b=row*cols+(col+1)%cols
            face=[a,b,b+cols,a+cols]
            faces.append(face[::-1] if reverse else face)
    if caps:
        lo=list(range(cols))[::-1]
        hi=list(range((rows-1)*cols,rows*cols))
        faces.extend([lo,hi])
    return geometry(label,bone,mat,points,faces,uv,smooth)

def profile(label,bone,mat,sections,n=16,exp=1,flat=False):
    # y, horizontal radius, depth radius, x offset, forward offset
    pts=[]
    def power(f): return math.copysign(abs(f)**exp,f)
    for y,rx,rz,x,z in sections:
        for i in range(n):
            a=2*pi*i/n
            pts.append((x+rx*power(sin(a)),y,z+rz*power(cos(a))))
    return strip(label,bone,mat,pts,len(sections),n,True,smooth=not flat,caps=True)

def oval(label,bone,mat,center,radii,n=12,h=8,exp=1):
    x,y,z=center
    rx,ry,rz=radii
    sections=[]
    for j in range(h+1):
        a=(j/h-.5)*(pi-.07)
        c=cos(a)**exp
        sections.append((y+ry*math.copysign(abs(sin(a))**exp,a),rx*c,rz*c,x,z))
    return profile(label,bone,mat,sections,n,exp)

def pipe(label,bone,mat,locations,r,n=7):
    pts=[]
    prev=None
    for i,place in enumerate(locations):
        pos=Vector(place)
        vec=(Vector(locations[min(i+1,len(locations)-1)])-Vector(locations[max(i-1,0)])).normalized()
        if prev is None:
            axis=Vector((0,0,1)) if abs(vec.z)<.85 else Vector((1,0,0))
        else: axis=prev
        side=vec.cross(axis).normalized()
        prev=side.cross(vec).normalized()
        for j in range(n):
            a=2*pi*j/n
            pts.append(tuple(pos + (prev*cos(a)+side*sin(a))*r))
    return strip(label,bone,mat,pts,len(locations),n,True,caps=True)

def mid(label,bone,mat,rows,n=16,exp=1):
    return profile(label,bone,mat,[(y,rx,rz,0,z) for y,rx,rz,z in rows],n,exp)

def shell_band(label,mat,radii,t0,t1,phi0,phi1,n=12,h=4):
    pts=[]
    for j in range(h+1):
        a=phi0+(phi1-phi0)*j/h
        for i in range(n+1):
            t=t0+(t1-t0)*i/n
            pts.append((radii[0]*sin(t)*cos(a),2.26+radii[1]*sin(a),.012+radii[2]*cos(t)*cos(a)))
    return strip(label,2,mat,pts,h+1,n+1)

# Long tapered torso, pads, rib knit waist, belt and harness.
mid("Hip pads",0,PANTS,[(.872,.26,.192,-.026),(.955,.353,.224,-.023),(1.085,.36,.24,-.01),(1.16,.333,.215,0)],16,.82)
mid("Belt",0,BLACK,[(1.076,.352,.244,0),(1.09,.37,.245,0),(1.162,.364,.246,0),(1.174,.339,.241,0)],16,.76)
for xx in (-.225,0,.225):
    oval("Buckle",0,STEEL if xx==0 else IVORY,(xx,1.12,.249-abs(xx)*.255),(.07 if xx==0 else .018,.037,.012),8,4,.41)
mid("Compression",1,BLACK,[(1.07,.31,.207,0),(1.34,.35,.237,0),(1.54,.407,.243,0)])
mid("Jersey",1,SHIRT,[(1.149,.353,.238,0),(1.18,.383,.25,0),(1.275,.362,.235,0),(1.33,.386,.24,0),(1.368,.381,.249,0),(1.57,.45,.307,0),(1.765,.487,.324,0),(1.864,.486,.289,0),(1.935,.37,.231,0),(1.97,.212,.195,0)],24,.78)
for y,rx,rz in [(1.207,.385,.251),(1.316,.388,.245)]:
    mid("Fold",1,SHIRT,[(y-.02,rx-.013,rz-.006,0),(y,rx,rz,0),(y+.012,rx-.012,rz-.005,0)],16,.78)
oval("Neck",1,SKIN,(0,1.967,0),(.193,.193,.18))
mid("Collar",1,PANEL,[(1.899,.265,.27,0),(1.947,.239,.226,0),(1.989,.202,.203,0)],16)
for sign in (-1,1):
    pipe("V collar",1,PANEL,[(.19*sign,1.938,.147),(.118*sign,1.913,.237),(0,1.84,.307)],.03,8)
    pipe("Collar seam",1,IVORY,[(.197*sign,1.937,.157),(.125*sign,1.904,.244),(0,1.828,.315)],.009,6)
    pipe("Side seam",1,PANEL,[(sign*.355,1.191,.096),(sign*.369,1.4,.113),(sign*.421,1.59,.14),(sign*.42,1.755,.16)],.028)
    pipe("Piping",1,FLASH,[(sign*.338,1.255,.129),(sign*.351,1.4,.149),(sign*.421,1.59,.164)],.011)
    oval("Shoulder yoke",1,SHIRT,(sign*.401,1.819,-.02),(.237,.152,.273),12,6,.84)

# Conformal front/back numbers and nameplate, UVs point at the kit atlas.
for s in (1,-1):
    pts=[]; tex=[]
    bands=[(1.38,.257),(1.575,.316),(1.764,.334),(1.818,.318)]
    for y,z in bands:
        for i in range(11):
            u=i/10
            x=(u-.5)*.58
            pts.append((x*s,y,s*(z-abs(x)**2.65*1.02)))
            tex.append((u,(y-1.38)/.438))
    strip("Number",1,NUMBER,pts,len(bands),11,uv=tex)
pts=[]; tex=[]
for j,(y,z) in enumerate([(1.82,-.318),(1.906,-.265)]):
    for i in range(9):
        x=(.5-i/8)*.48
        pts.append((x,y,z+abs(x)**2.6*.92))
        tex.append((i/8,j))
strip("Call sign",1,NAME,pts,2,9,uv=tex)

# Recessed face opening, a chrome wraparound visor and a full three-bar cage.
oval("Liner",2,BLACK,(0,2.193,.014),(.302,.302,.311),18,10)
oval("Jaw",2,SKIN,(0,2.115,.132),(.216,.208,.196),14,8,.84)
oval("Mouth guard",2,BLACK,(0,2.063,.321),(.11,.052,.023),10,6,.75)
oval("Teeth",2,IVORY,(0,2.082,.341),(.083,.018,.006),8,4,.68)
shell_band("Helmet crown",SHELL,(.348,.374,.388),-pi,pi,.107,pi*.5,32,10)
shell_band("Helmet back",SHELL,(.348,.374,.388),1.022,2*pi-1.022,-.85,.122,24,7)
shell_band("Rim gasket",MASK,(.353,.374,.397),-1.2,1.2,.078,.116,22,1)
shell_band("Brow",SHELL,(.355,.38,.405),-1.07,1.07,.117,.23,24,2)
shell_band("Tinted lens",GLASS,(.304,.313,.384),-1.156,1.156,-.381,.058,22,5)
shell_band("Lower lens",MASK,(.306,.316,.388),-1.16,1.16,-.417,-.38,22,1)
for sign in (-1,1):
    shell_band("Ear flap",SHELL,(.353,.378,.375),sign*.866,sign*1.73,-.79,.12,8,5) if sign==1 else shell_band("Ear flap",SHELL,(.353,.378,.375),-1.73,-.866,-.79,.12,8,5)
    oval("Ear",2,SHELL,(sign*.291,2.074,.109),(.077,.153,.127),12,7,.76)
    oval("Vent rim",2,STEEL,(sign*.356,2.139,.107),(.013,.052,.052),10,6)
    oval("Vent",2,SOCKET,(sign*.366,2.14,.11),(.012,.035,.035),10,6)
    oval("Fastener",2,STEEL,(sign*.303,2.245,.218),(.026,.032,.035),10,5)
    pipe("Chin strap",2,IVORY,[(sign*.354,2.082,.117),(sign*.323,2.01,.221),(sign*.136,1.962,.329)],.023)
    pipe("Cage support",2,MASK,[(sign*.297,2.236,.225),(sign*.313,2.105,.288),(sign*.233,1.944,.378),(sign*.204,1.928,.413)],.018)
    pipe("Upright",2,MASK,[(sign*.11,2.104,.488),(sign*.112,1.989,.486),(sign*.097,1.923,.441)],.014)
    for a in (.092,.279):
        oval("Intake",2,SOCKET,(sign*.167,2.55,.032+a*.385),(.024,.009,.03),8,5)
    # Curved team badge, mirrored on the two sides of the helmet.
    pts=[]; tex=[]
    for j in range(6):
        pitch=-.165+j*.131
        for i in range(8):
            theta=sign*(pi/2) + (i/7-.5)*.82
            pts.append((.356*sin(theta)*cos(pitch),2.26+.383*sin(pitch),.012+.4*cos(theta)*cos(pitch)))
            tex.append((i/7 if sign>0 else 1-i/7,j/5))
    strip("Decal",2,PATCH,pts,6,8,uv=tex)
# Crown stripe follows the shell continuously over the top.
for xa,xb,mat in [(-.053,.053,STRIPE),(-.081,-.067,PANEL),(.067,.081,PANEL)]:
    pts=[]
    for j in range(33):
        a=.112+j*(pi+.58)/32
        for x in [xa,xb]:
            w=math.sqrt(1-(x/.363)**2)
            pts.append((x,2.26+.379*sin(a)*w,.012+(.408 if a<.25 else .393)*cos(a)*w))
    strip("Speed stripe",2,mat,pts,33,2)
oval("Brow plate",2,IVORY,(0,2.302,.414),(.111,.032,.016),12,5,.49)
for h,w,z in [(2.105,.312,.487),(1.999,.28,.485),(1.923,.222,.444)]:
    pts=[(w*sin(a*pi/24),h+.026*(1-cos(a*pi/24)),z-.182*(1-cos(a*pi/24))) for a in range(-12,13)]
    pipe("Facemask",2,MASK,pts,.0165 if h>2.1 else .014,8)
oval("Chin cup",2,IVORY,(0,1.958,.303),(.148,.055,.075),14,6,.78)

for i,s in enumerate((-1,1)):
    a,b,c=3+i,5+i,7+i
    def limb(name,bone,material,rows,n=12,exp=1):
        profile(name,bone,material,[(y,rx,rz,s*x,z) for y,rx,rz,x,z in rows],n,exp)
    oval("Pad",a,SHIRT,(s*.546,1.804,0),(.242,.181,.287),16,9,.73)
    limb("Sleeve",a,SHIRT,[(1.554,.195,.205,.594,0),(1.67,.219,.246,.577,0),(1.755,.24,.275,.55,0),(1.829,.197,.23,.547,0)],16,.92)
    for start,end,mat in [(1.548,1.574,PANEL),(1.587,1.626,IVORY),(1.638,1.66,FLASH)]:
        def reg(y):
            d=y-1.55
            return (y,.204+.21*d,.214+.37*d,.594-.16*d,0)
        limb("Arm band",a,mat,[reg(start),reg(end)],16,.91)
    oval("Biceps",a,SKIN,(s*.601,1.47,.023),(.17,.224,.18),14,8)
    oval("Triceps",a,SKIN,(s*.6,1.48,-.107),(.154,.201,.115),12,7)
    oval("Joint sleeve",b,BLACK,(s*.61,1.342,0),(.173,.083,.185),12,7)
    limb("Forearm",b,SKIN,[(.954,.09,.089,.606,.064),(1.05,.109,.113,.603,.058),(1.207,.155,.158,.612,.029),(1.273,.147,.143,.619,.024),(1.331,.13,.127,.611,.01)],14)
    limb("Wrist wrap",b,TAPE,[(.969,.111,.117,.605,.059),(1.056,.128,.138,.608,.053),(1.093,.136,.145,.61,.041)])
    limb("Glove cuff",b,PANEL,[(.932,.114,.116,.603,.067),(.997,.12,.122,.602,.057)])
    limb("Wrist piping",b,FLASH,[(.98,.121,.123,.602,.057),(.996,.121,.123,.602,.057)])
    oval("Fist",c,GLOVE,(s*.599,.876,.091),(.117,.135,.14),12,7,.73)
    oval("Grip",c,BLACK,(s*.536,.836,.091),(.081,.073,.117),10,6,.76)
    for digit in range(4):
        oval("Knuckle",c,GLOVE,(s*.604,.813,.18-digit*.059),(.098,.067,.036),8,5,.82)
    oval("Thumb",c,GLOVE,(s*.528,.886,.198),(.073,.095,.057),10,6)
    pipe("Glove seam",c,IVORY,[(s*.713,.898,.025),(s*.725,.877,.094),(s*.714,.85,.161)],.01,5)

    a,b,c=9+i,11+i,13+i
    limb("Thigh pad",a,PANTS,[(.574,.138,.143,.209,.025),(.704,.179,.185,.217,.033),(.821,.209,.218,.213,.007),(.93,.211,.23,.204,-.015),(1.028,.17,.182,.198,0)],14,.87)
    oval("Quad",a,PANTS,(s*.213,.781,.121),(.129,.19,.12),12,7,.79)
    for dy,col,r in [(0,SHIRT,.032),(-.048,IVORY,.013)]:
        pipe("Pants piping",a,col,[(s*.351,.57,.022+dy),(s*.397,.704,.016+dy),(s*.42,.849,dy),(s*.395,.97,-.025+dy)],r,7)
    oval("Knee sleeve",b,BLACK,(s*.209,.564,.019),(.144,.121,.152),12,6)
    oval("Knee guard",b,PANEL,(s*.209,.584,.121),(.123,.135,.083),12,6,.75)
    limb("Sock",b,IVORY,[(.148,.091,.099,.21,-.005),(.221,.095,.099,.218,-.018),(.374,.137,.155,.22,-.033),(.46,.132,.143,.213,-.019),(.526,.121,.111,.21,.013)],14)
    for bottom,top,col,rad in [(.18,.219,BLACK,.111),(.348,.434,SHIRT,.146),(.449,.489,PANEL,.155)]:
        limb("Sock stripe",b,col,[(bottom,rad,rad+.017,.217,-.026),(top,rad,rad+.017,.217,-.026)])
    oval("Cleat",c,BLACK,(s*.21,.128,.082),(.147,.116,.254),14,8,.66)
    oval("Heel",c,GLOVE,(s*.21,.121,-.086),(.138,.099,.107),12,6,.71)
    oval("Outsole",c,IVORY,(s*.21,.046,.088),(.152,.029,.26),14,5,.71)
    for j in (-1,1):
        for toe in (-.039,.226):
            oval("Stud",c,TREAD,(s*.21+j*.078,.02,toe),(.026,.022,.028),6,4,.58)
    for j in range(3):
        pipe("Shoelace",c,IVORY,[(s*.21-.065,.237-j*.009,.09+j*.04),(s*.21+.065,.237-j*.009,.09+j*.04)],.009,5)

# The game ball is a separate object, long axis along local Z.
sections=32
ball=[]
for j in range(23):
    a=(j/22-.5)*(pi-.025)
    r=.183*cos(a)**1.3
    for i in range(sections):
        t=i*2*pi/sections
        ball.append((r*cos(t),r*sin(t),.348*sin(a)))
strip("Pigskin",15,LEATHER,ball,23,sections,True,caps=True)
def radius(z): return .183*(1-(z/.348)**2)**.65
for t in [pi/2,pi,1.5*pi,0]:
    pipe("Seam",15,PANEL,[(cos(t)*radius(j*.02),sin(t)*radius(j*.02),j*.02) for j in range(-17,18)],.003,5)
for s in (-1,1):
    for k in range(2):
        z=s*(.209+.041*k)
        r=radius(z)+.003
        loc=[(r*cos(i*pi/16),r*sin(i*pi/16),z) for i in range(33)]
        if not k: first=loc
    strip("Ball stripes",15,LACE,first+loc,2,33,reverse=s<0)
pipe("Lace bed",15,LACE,[(0,radius(.025*j)+.001,.025*j) for j in range(-6,7)],.013,7)
for j in range(-4,5):
    z=j*.031
    pipe("Stitch",15,LACE,[(-.047,radius(z)-.006,z),(0,radius(z)+.008,z),(.047,radius(z)-.006,z)],.008,6)

# Lengthen the legs below the hip joint and bring in the waist.
def athletic(v,bone):
    x,y,z=v
    if bone==15: return v
    t=max(0,min(1,(y-.19)/.84)) if bone>=9 else 1
    waist=1-.108*max(0,1-abs(y-1.22)/.38) if bone in (0,1) else 1
    return (x*waist,y+.165*t,z*waist)
bpy.context.view_layer.update()
for obj,bone,key in parts:
    anchor=pivots[bone][2]
    adjusted=cv(athletic(anchor,bone))
    for v in obj.data.vertices:
        v.co = cv(athletic(triple(v.co+cv(anchor)),bone))-adjusted
    obj.data.update()
for bone,(name,parent,pivot) in enumerate(pivots):
    pos=athletic(pivot,bone)
    pivots[bone]=(name,parent,pos)
    objects[bone].location=cv(pos)-(cv(pivots[parent][2]) if parent>=0 else Vector())
# Export rest-space data from evaluated Angelo meshes, not the construction arrays.
# Material keys let the Unity shader re-skin the entire squad in one draw per player.
bpy.context.view_layer.update()
def export(path, football):
    verts,indices=[],[]
    for obj,bone,key in parts:
        if (bone==15) != football: continue
        mesh=obj.data
        mesh.calc_loop_triangles()
        matrix=obj.matrix_world
        nm=matrix.to_3x3().inverted().transposed()
        cache={}
        for tri in mesh.loop_triangles:
            for loop_id in reversed(tri.loops):
                loop=mesh.loops[loop_id]
                vert=mesh.vertices[loop.vertex_index]
                uv=tuple(mesh.uv_layers.active.data[loop_id].uv) if key in (NAME,NUMBER,PATCH) else (0.,0.)
                normal=vert.normal if mesh.polygons[tri.polygon_index].use_smooth else tri.normal
                idx=(loop.vertex_index,uv,tuple(normal))
                if idx not in cache:
                    cache[idx]=len(verts)
                    verts.append((*triple(matrix@vert.co), *triple((nm@normal).normalized()), *uv, key, 0 if football else bone))
                indices.append(cache[idx])
    joints=[("Ball",-1,(0,0,0))] if football else pivots[:-1]
    with (OUT/path).open("wb") as f:
        f.write(struct.pack("<4siii",b"TQ01",len(joints),len(verts),len(indices)))
        for _,parent,v in joints: f.write(struct.pack("<i3f",parent,*v))
        for row in verts: f.write(struct.pack("<8fBB",*row))
        f.write(struct.pack("<"+"H"*len(indices),*indices))
    print(f"{path}: {len(verts)} vertices, {len(indices)//3} triangles")
export("Athlete.bytes",False)
export("Spiral.bytes",True)
objects[15].location=cv((.97,1.25,.12))
bpy.context.view_layer.update()

def look(ob,at):
    ob.rotation_euler=(cv(at)-ob.location).to_track_quat('-Z','Y').to_euler()
for name,loc,color,power,size in [
        ("Softbox",(-4,5.5,4.3),(1,.91,.81),680,4.3),
        ("Sky",(3,4,2),(.58,.74,1),295,3),
        ("Stadium edge",(1.6,3.4,-2.4),(.42,.67,1),970,2.1)]:
    ld=bpy.data.lights.new(name,'AREA')
    ld.color=color;ld.energy=power;ld.shape='DISK';ld.size=size
    ob=bpy.data.objects.new(name,ld)
    scene.collection.objects.link(ob);ob.location=cv(loc);look(ob,(0,1.39,0))
camera=bpy.data.objects.new("Kit camera",bpy.data.cameras.new("Kit camera"))
scene.collection.objects.link(camera)
camera.location=cv((-2.32,1.73,5.11));look(camera,(0,1.33,0))
camera.data.lens=57
scene.camera=camera
scene.world=bpy.data.worlds.new("Ink")
scene.world.color=(.013,.026,.062)
scene.render.resolution_x=900;scene.render.resolution_y=1060
scene.render.resolution_percentage=100
scene.render.engine="CYCLES"
scene.cycles.samples=8
scene.cycles.use_denoising=True
scene.view_settings.view_transform='AgX'
# Keep the shared scene portable. The default Shading workspace starts its
# file browser in the author's home directory. Clear the whole path buffer.
scene.render.filepath="//renders/"
for screen in bpy.data.screens:
    for area in screen.areas:
        for space in area.spaces:
            if space.type=="FILE_BROWSER" and space.params:
                space.params.directory=b"/"*1023
                space.params.directory=b"//"
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/"Art"/"Angelo"/"Turfquake.blend"),compress=True)
