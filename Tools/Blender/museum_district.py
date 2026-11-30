import random

rng = random.Random(214)
p = PALETTE
p.update({
    "limestone": material("limestone", (0.86, 0.79, 0.64), 0.66),
    "bronze": material("bronze", (0.43, 0.27, 0.13), 0.32, 0.62),
    "teal": material("enamel", (0.08, 0.34, 0.35), 0.32),
    "asphalt": material("asphalt", (0.21, 0.23, 0.26)),
    "window": material("city-glass", (0.27, 0.44, 0.52), 0.24, 0.3),
    "brick": material("brick", (0.57, 0.32, 0.24)),
    "uniform": material("workwear", (0.13, 0.42, 0.45)),
    "skin": material("skin", (0.72, 0.48, 0.34)),
    "hair": material("salt-and-pepper", (0.34, 0.32, 0.28)),
})


def words(name, text, pos, size, color="brass", angle=0):
    font = bpy.data.curves.new(name, "FONT")
    font.body = text
    font.align_x = "CENTER"
    font.align_y = "CENTER"
    font.size = size
    font.extrude = 0.006
    font.materials.append(p[color])
    obj = bpy.data.objects.new(name, font)
    group("Museum").objects.link(obj)
    obj.parent = holder("Props")
    obj.location = pos
    obj.rotation_euler = (math.pi / 2, 0, math.radians(angle))
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.convert(target="MESH")
    obj.select_set(False)


ground = Shape()
ground.span((-57, -49, -0.55), (98, 77, -0.21), p["asphalt"])
ground.span((-22, -12, -0.21), (65, 55, -0.07), p["plaza"])
for low, high in [((-57,-49,-0.22),(-56.6,77,1.2)), ((97.6,-49,-0.22),(98,77,1.2)),
                  ((-57,-49,-0.22),(98,-48.6,1.2)), ((-57,76.6,-0.22),(98,77,1.2))]:
    ground.span(low, high, p["limestone"])
ground.build("City ground and boundary", parent=holder("Shell"))

lot = Shape()
for y in (-37, -22):
    for x in range(-14, 63, 3):
        if 18 <= x <= 27:
            continue
        lot.box((x, y, -0.202), (0.12, 5.7, 0.012), p["white"])
        lot.box((x + 1.44, y - 2.8, -0.204), (2.96, 0.11, 0.012), p["white"])
for y in range(-34, -11, 2):
    lot.box((22.4, y, -0.20), (3.4, 0.48, 0.016), p["limestone"])
for x in range(-44, 90, 6):
    lot.box((x, -44, -0.20), (2.8, 0.12, 0.014), p["brass"])
lot.build("Visitor parking and crosswalk", parent=holder("Shell"))

front = Shape()
for x in (3, 7.6, 12.2, 16.8, 28, 32.6, 37.2, 41.8):
    for z, r, height, top in [(0,0.62,0.22,0.62),(0.22,0.55,0.22,0.41),(0.44,0.40,4.25,0.34),
                              (4.69,0.36,0.16,0.49),(4.85,0.5,0.22,0.55)]:
        front.cylinder((x,-2.4,z), r, height, p["limestone"], 24, top)
    for i in range(14):
        a = i * math.tau / 14
        front.cylinder((x + 0.36 * math.cos(a), -2.4 + 0.36 * math.sin(a), 0.49),
                       0.034, 4.1, p["sandstone"], 8, 0.022)
for z, h, width, depth, color in [(5.05,0.23,44,3.6,"limestone"), (5.28,0.78,43.6,3.35,"teal"),
                                   (6.06,0.24,44.3,3.68,"limestone")]:
    front.box((22.4,-1.5,z+h/2), (width,depth,h), p[color])
front.polygon([(10,-3.28,6.29),(34.8,-3.28,6.29),(22.4,-3.28,9.0),
               (10,-0.1,6.29),(34.8,-0.1,6.29),(22.4,-0.1,9)],
              [(0,1,2),(3,5,4),(0,3,4,1),(1,4,5,2),(2,5,3,0)],p["limestone"])
for x in (4,10,16,29,35,41):
    front.box((x,-0.18,2.25),(3.4,0.11,2.6),p["bronze"])
    front.box((x,-0.26,2.25),(3.16,0.08,2.38),p["window"])
    for dx in (-0.78,0,0.78):
        front.box((x+dx,-0.32,2.25),(0.055,0.07,2.4),p["brass"])
    front.box((x,-0.32,2.42),(3.2,0.07,0.06),p["brass"])
for x in (13.4,31.4):
    front.box((x,-3.35,3.48),(1.32,0.065,3.22),p["teal"])
    for i in range(5):
        front.box((x,-3.39,2.12+i*0.13),(1.12-i*0.17,0.018,0.04),p["brass"])
front.build("Columned portico and pediment", parent=holder("Shell"))
words("Facade letters","M E R I D I A N    M U S E U M",(22.4,-3.21,5.67),0.67,"limestone")
words("Founding date","M C M X X I V",(22.4,-3.30,6.93),0.38,"bronze")
for x in (13.4,31.4):
    words("Banner crest","M",(x,-3.41,3.8),0.78,"limestone")

def street_tree(s):
    s.cylinder((0,0,0),1.0,0.38,p["limestone"],20)
    s.cylinder((0,0,0.38),0.16,2.4,p["wood"],12,0.10)
    for dx,dy,dz,r in [(0,0,3.3,1.22),(-0.65,0.06,2.85,0.86),(0.59,-0.1,3.0,0.94),(0.1,0.38,3.86,0.73)]:
        s.ball((dx,dy,dz),r,p["leaf" if dx < 0.2 else "green"],12,7)

def lamp_post(s):
    s.cylinder((0,0,0),0.24,0.22,p["darksteel"],12)
    s.cylinder((0,0,0.2),0.09,4.5,p["teal"],12,0.06)
    s.box((0,0,4.76),(0.66,0.55,0.22),p["lamp"])
    s.box((0,0,4.94),(0.8,0.65,0.14),p["bronze"])

for i,x in enumerate((-15,-5,6,37,48,60)):
    place("Plane tree %02d"%i,street_tree,(x,-7,-0.025))
    place("Parking lantern %02d"%i,lamp_post,(x,-12.7,-0.2))

def vehicle(s, van=False, paint="teal"):
    length = 5.6 if van else 4.0
    s.box((0,0,0.77),(1.96,length,0.79),p[paint],taper=(0.95,0.97))
    if van:
        s.box((0,-0.46,2.14),(1.91,4.45,0.13),p[paint])
        s.box((0,0.40,1.62),(1.82,0.13,1.07),p["darksteel"])
        for side in (-1,1):
            s.box((side*0.91,-0.48,1.61),(0.105,4.4,1.08),p[paint])
            s.box((side*0.97,-0.42,1.62),(0.018,3.36,0.13),p["brass"])
            s.box((side*0.97,-0.42,1.40),(0.018,3.36,0.06),p["limestone"])
    s.box((0,length*0.20,1.38),(1.84,length*0.40,0.82),p["window"],taper=(0.86,0.75))
    s.box((0,length*0.19,1.81),(1.65,length*0.32,0.10),p[paint])
    for side in (-1,1):
        for end in (-1,1):
            x = side * 0.98
            y = end * length * 0.31
            s.cylinder((x-0.11,y,0.41),0.39,0.22,p["black"],20,axis="X")
            s.cylinder((x+(0.125 if side==1 else -0.14),y,0.41),0.20,0.02,p["steel"],16,axis="X")
        s.box((side*0.67,length/2,0.86),(0.42,0.07,0.20),p["lamp"])
        s.box((side*0.79,-length/2,0.86),(0.24,0.07,0.27),p["red"])
        if van:
            s.box((side*0.91,-3.00,1.55),(0.1,0.66,0.91),p["teal"])
            s.box((side*0.915,-3.00,1.70),(0.115,0.49,0.39),p["window"])
    s.box((0,-length/2-0.04,0.56),(1.89,0.14,0.12),p["darksteel"])
    s.box((0,length/2+0.04,0.74),(0.79,0.1,0.23),p["darksteel"])

van_model=place("Getaway Van",lambda s:vehicle(s,True),(15,-19,-0.20),180)
def shipping_case(s):
    s.box((0,0,0.16),(0.67,0.84,0.32),p["wood"])
    for x in (-0.24,0.24):
        s.box((x,0,0.17),(0.065,0.85,0.33),p["bronze"])
    s.box((0,-0.425,0.17),(0.18,0.018,0.10),p["card"])

for i,(x,y,z) in enumerate(((-0.42,-2.05,1.18),(0.42,-2.05,1.18),(-0.42,-2.05,1.52),
                             (0.42,-2.05,1.52),(0,-1.10,1.18))):
    crate=place("Van cargo "+str(i+1),shipping_case,(x,y,z))
    crate.parent=van_model
for i,(x,y) in enumerate([(-9.5,-22),(-0.5,-22),(8.5,-22),(38.5,-22),(56.5,-22),(-6.5,-37),(5.5,-37),(32.5,-37),(47.5,-37)]):
    place("Parked car %02d"%i,lambda s,k=i:vehicle(s,False,("brick","blue","steel","teal")[k%4]),(x,y,-0.2),180*(i%2))

for i,(x,y) in enumerate([(x,66) for x in range(-45,90,13)]+[(x,-58) for x in range(-45,90,15)]+[(-46,y) for y in range(-29,61,14)]+[(87,y) for y in range(-30,61,16)]):
    s=Shape()
    w,d,h=rng.uniform(7,12),rng.uniform(6,10),rng.randrange(4,11)*2.7
    finish=p[("brick","concrete","limestone","stone")[i%4]]
    s.box((0,0,h/2),(w,d,h),finish)
    for floor in range(1,int(h/2.7)+1):
        z=floor*2.7-1.3
        for side in (-1,1):
            for col in range(4):
                xx=w*((col+0.5)/4-0.5)
                s.box((xx,side*(d/2+0.05),z),(1.23,0.12,1.6),p["window" if (col+floor+i)%6 else "sandstone"])
            for col in range(3):
                yy=d*((col+0.5)/3-0.5)
                s.box((side*(w/2+0.05),yy,z),(0.12,1.2,1.5),p["window"])
        if floor%3==0:
            s.box((0,0,z+1.14),(w+0.23,d+0.23,0.16),p["limestone"])
    s.box((0,0,h+0.10),(w+0.4,d+0.4,0.22),p["darksteel"])
    s.box((0.5,0,h+0.85),(w*0.42,d*0.48,1.52),finish)
    obj=s.build("City block %02d"%i,parent=holder("Shell"))
    obj.location=(x,y,-0.2)

def orrery(s):
    pedestal(s,2.6,2.6,0.54,"limestone")
    s.cylinder((0,0,0.54),0.32,0.76,p["bronze"],24,0.18)
    s.ball((0,0,1.85),0.39,p["gold"],24,14)
    for ring in range(3):
        tilt = Matrix.Rotation(0.36+ring*0.67,4,"X") @ Matrix.Rotation(ring*0.92,4,"Y")
        for i in range(48):
            a,b = i*math.tau/48,(i+1)*math.tau/48
            def point(t,r,z):
                v=tilt @ Vector((math.cos(t)*r,math.sin(t)*r,z))
                return (v.x,v.y,v.z+1.85)
            s.polygon([point(t,1.12+ring*0.13,z) for t,z in [(a,-0.035),(b,-0.035),(b,0.035),(a,0.035)]],
                      [(0,1,2,3),(3,2,1,0)],p["brass"])
        s.ball(point(0.8+ring,1.12+ring*0.13,0),0.13,p[("blue","ruby","gem")[ring]],16,8)

place("Meridian Orrery",orrery,(22.5,35))
for x in (13,32):
    for y in (30.5,36,43.5):
        place("Court Seat",bench,(x,y),90)
for x in (10.1,34.9):
    for y in (23,34,45):
        place("Court Palm",plant,(x,y))
for i,(x,y) in enumerate([(-7,26),(-7,35),(-7,42),(3.5,32),(3.5,38)]):
    place("Print room island %d"%i,(statue,sarcophagus,vase,bench,bench)[i],(x,y))
def art_print(s,index):
    style=index%3
    back=("paintingB","teal","paintingA")[style]
    s.box((0,0.03,1.85),(1.96,0.12,1.36),p["bronze"])
    s.box((0,-0.043,1.85),(1.85,0.03,1.26),p["brass"])
    s.box((0,-0.064,1.85),(1.78,0.025,1.19),p["limestone"])
    s.box((0,-0.080,1.85),(1.60,0.018,1.04),p[back])
    depth=-0.095
    def paper(points,color):
        nonlocal depth
        depth-=0.002
        verts=[(x,depth,1.85+z) for x,z in points]
        s.polygon(verts,[tuple(range(len(verts)))],p[color])
    def disc(x,z,r,color):
        paper([(x+r*math.cos(i*math.tau/32),z+r*math.sin(i*math.tau/32)) for i in range(32)],color)
    def strip(a,b,width,color):
        dx,dz=b[0]-a[0],b[1]-a[1]
        norm=math.hypot(dx,dz)
        u,v=-dz*width/norm,dx*width/norm
        paper([(a[0]-u,a[1]-v),(b[0]-u,b[1]-v),(b[0]+u,b[1]+v),(a[0]+u,a[1]+v)],color)
    if style==1:
        disc(-0.33,0.23,0.17,"brass")
        paper([(-0.8,-0.10),(-0.65,0.06),(-0.46,-0.02),(-0.18,0.13),(0.10,-0.04),
               (0.39,0.14),(0.8,-0.08),(0.8,-0.51),(-0.8,-0.51)],"paintingA")
        for k in range(16):
            x=-0.74+(k*0.37)%1.26
            z=-0.41+(k%4)*0.068
            strip((x,z),(x+0.12+(k%3)*0.05,z),0.006,"sandstone")
        for x,z,sz in [(-0.25,-0.19,0.9),(0.37,-0.01,0.53)]:
            paper([(x-0.22*sz,z),(x+0.24*sz,z),(x+0.12*sz,z-0.07*sz),(x-0.13*sz,z-0.07*sz)],"bronze")
            strip((x,z),(x,z+0.40*sz),0.008,"darksteel")
            paper([(x-0.02*sz,z+0.37*sz),(x-0.18*sz,z+0.045*sz),(x-0.02*sz,z+0.045*sz)],"limestone")
            paper([(x+0.02*sz,z+0.3*sz),(x+0.17*sz,z+0.05*sz),(x+0.02*sz,z+0.05*sz)],"terracotta")
    elif style==2 and index!=8:
        disc(0.46,0.25,0.13,"limestone")
        for x,z,w,color in [(-0.37,0.32,0.42,"teal"),(0.13,0.43,0.51,"stone"),
                              (0.52,0.25,0.27,"darksteel")]:
            paper([(x-w,-0.20),(x,z),(x+w,-0.20)],color)
            paper([(x-w*0.30,z-(z+0.2)*0.30),(x,z),(x+w*0.31,z-(z+0.2)*0.31),(x+0.016,z-0.09)],"marble")
        paper([(-0.8,-0.12),(-0.50,-0.24),(-0.29,-0.16),(0.10,-0.29),(0.8,-0.13),(0.8,-0.51),(-0.8,-0.51)],"teal")
        for k in range(18):
            x=-0.75+0.085*k
            h=0.07+(k*7%13)*0.01
            paper([(x-0.033,-0.40),(x,-0.40+h),(x+0.033,-0.40)],"darksteel")
    else:
        disc(-0.28,0.24,0.155,"brass")
        for k in range(21):
            x=-0.75+(k*0.271)%1.47
            z=0.13+(k*0.073)%0.34
            disc(x,z,0.008+(k%3)*0.002,"limestone")
        for k in range(11):
            x=-0.79+k*0.144
            z=-0.24+((k*13+index)%7)*0.045
            paper([(x,-0.38),(x,z),(x+0.115,z),(x+0.115,-0.38)],"darksteel")
            for j in range(3):
                strip((x+0.026+j*0.029,z-0.057),(x+0.026+j*0.029,z-0.033),0.005,"gold")
        strip((-0.8,-0.22),(0.8,-0.22),0.018,"bronze")
        for x in (-0.48,0.47):
            strip((x,-0.42),(x,0.14),0.019,"darksteel")
            for j in range(1,6):
                strip((x,0.12),(x+j*0.058,-0.21),0.004,"limestone")
                strip((x,0.12),(x-j*0.058,-0.21),0.004,"limestone")

for i,x in enumerate((-8,-2.5,3.2,13,19,26,32,40,46,52)):
    place("North print %02d"%i,lambda s,k=i:art_print(s,k),(x,46.77))
for i,x in enumerate((-8,-2.5,3.2,13,19,26,32,40,46,52)):
    names=("CITY LIGHTS","HARBOR AT DUSK","ALPINE LAKE","MIDNIGHT SPAN","SOUTH WIND","MERIDIAN PEAKS",
           "RIVER WALK","TWIN SAILS","THE NIGHT CROSSING","EAST BANK")
    words("Catalog "+str(i),names[i],(x,46.66,1.00),0.105,"limestone")
for i,(x,y) in enumerate(((40,24),(47,24),(53,32),(40,34),(52,40),(41,41))):
    place("Navigation collection %d"%i,(telescope,mammoth_tusks,orrery,wall_case,shelf,checkpoint_desk)[i],(x,y))
for i,x in enumerate((40,45,52)):
    place("Restoration stool %d"%i,chair,(x,44))
    place("Restoration bench %d"%i,gun_table,(x,45))
for x,name in ((-2,"PRINT ROOM"),(22.5,"MERIDIAN COURT"),(46,"CONSERVATION")):
    words("Wing title "+name,name,(x,46.55,3.12),0.47,"bronze")
words("Navigation title","NAVIGATION",(46.3,35.84,3.08),0.53,"bronze")
for x,y,title in ((21.0,7.81,"FOSSIL HALL"),(29.3,10.81,"HISTORY"),(42.1,15.83,"SECURITY")):
    words("Room title "+title,title,(x,y,3.27),0.33,"bronze")
for name,x,y in (("Moon Dial",48.2,31.3),("Amber Figurine",2.6,26.8)):
    place(name+" stand",lambda s:pedestal(s,0.88,0.85,1.03,"limestone"),(x,y))
    def treasure(s, dial=name=="Moon Dial"):
        if dial:
            s.cylinder((0,0,0),0.25,0.09,p["bronze"],32)
            s.ball((0,0,0.24),0.19,p["gem"],20,12)
            for i in range(12):
                a=i*math.tau/12
                s.ball((math.cos(a)*0.21,math.sin(a)*0.21,0.095),0.023,p["gold"],8,5)
        else:
            s.cylinder((0,0,0),0.20,0.075,p["bronze"],20)
            s.ball((0,0,0.23),0.19,p["brass"],16,9,(0.7,0.72,1.15))
            s.ball((0,-0.03,0.47),0.12,p["gold"],16,9)
            for side in (-1,1):
                s.cylinder((side*0.075,0,0.53),0.06,0.1,p["gold"],8,0.008)
    place(name,treasure,(x,y,1.05))

for name,points in {
    "Court Officer":[(29,27),(29,42),(16,42),(16,27)],
    "Collection Officer":[(5.8,25.2),(5.8,42.5),(-4.8,42.5),(-4.8,28.2)],
}.items():
    marker("Spawn_"+name,*points[0])
    for i,(x,y) in enumerate(points):
        marker("Route_%s_%02d"%(name,i),x,y)
signs=Shape()
for x,y,title,subtitle in ((18.4,7.77,"COLLECTIONS  /  NORTH","Fossil Hall     -     Meridian Court"),
                           (23.45,21.00,"NORTH WING","Print Room  /  Court  /  Navigation"),
                           (34.0,21.00,"NORTH WING","Navigation Gallery  /  Conservation")):
    signs.box((x,y,3.48),(3.36,0.09,0.62),p["teal"])
    words("Direction "+title,title,(x,y-0.065,3.58),0.21,"limestone")
    words("Direction detail "+subtitle,subtitle,(x,y-0.067,3.33),0.097,"limestone")
for x in (-12.20,57.20):
    side=-1 if x<0 else 1
    for y in (23.5,32.5,38.5,43.5):
        signs.box((x,y,2.20),(0.12,3.2,2.20),p["bronze"])
        signs.box((x+side*0.082,y,2.20),(0.065,3.00,1.98),p["window"])
        for dy in (-0.75,0,0.75):
            signs.box((x+side*0.13,y+dy,2.20),(0.05,0.06,2.02),p["limestone"])
        signs.box((x+side*0.12,y,1.12),(0.28,3.56,0.13),p["limestone"])
    signs.box((x,34.1,4.20),(0.46,26.3,0.28),p["limestone"])
for x in (-10,-4,2,8,14,20,26,32,38,44,50,55):
    signs.box((x,47.20,2.29),(2.65,0.14,2.36),p["bronze"])
    signs.box((x,47.30,2.29),(2.48,0.08,2.16),p["window"])
    signs.box((x,47.37,2.29),(0.08,0.06,2.21),p["limestone"])
signs.build("Gallery signs and annex windows",parent=holder("Props"))

def inlay(shape,points,color):
    count=len(points)
    bottom=[(x,y,z-0.012) for x,y,z in points]
    faces=[tuple(range(count)),tuple(reversed(range(count,count*2)))]
    for i in range(count):
        j=(i+1)%count
        faces.append((i,j,j+count,i+count))
    shape.polygon(points+bottom,faces,p[color])

detail=Shape()
for x0,x1,y0,y1 in ((-12,9,21.2,47),(9,36,21.2,47),(36,57,21.2,47)):
    for side in (x0+0.29,x1-0.29):
        detail.box((side,(y0+y1)/2,0.026),(0.085,y1-y0-0.40,0.009),p["bronze"])
    for y in (y0+0.30,y1-0.30):
        detail.box(((x0+x1)/2,y,0.026),(x1-x0-0.48,0.085,0.009),p["bronze"])
for i in range(64):
    a,b=i*math.tau/64,(i+1)*math.tau/64
    for radius,width,finish in ((4.7,0.15,"bronze"),(4.42,0.08,"teal"),(1.97,0.09,"bronze")):
        verts=[(22.5+math.cos(t)*r,35+math.sin(t)*r,0.035) for t,r in ((a,radius-width),(a,radius),(b,radius),(b,radius-width))]
        inlay(detail,verts,finish)
    if i%8==0:
        for sign,color in ((-1,"bronze"),(1,"sandstone")):
            verts=[(22.5+math.cos(t)*r,35+math.sin(t)*r,0.037) for t,r in ((a,2),(a+sign*0.11,2.7),(a,4.32))]
            inlay(detail,verts,color)
for x in (-11.4,-5.3,0.35,6.9,10.8,16.1,29.0,34.6,37.7,43.1,49.1,55.4):
    detail.box((x,46.77,2.0),(0.22,0.16,3.89),p["limestone"])
    for z,w in ((0.28,0.40),(1.14,0.32),(3.84,0.48)):
        detail.box((x,46.73,z),(w,0.25,0.15),p["sandstone"])
for z,h,d,col in ((0.15,0.11,0.09,"bronze"),(1.12,0.06,0.10,"brass"),(3.82,0.12,0.18,"limestone"),(4.02,0.10,0.27,"sandstone")):
    detail.box((22.5,46.84,z),(68.8,d,h),p[col])
for y in (22.1,30.7,38.3,46.1):
    detail.box((22.5,y,4.07),(68.6,0.17,0.16),p["sandstone"])
for x in (9.5,15,22.5,30,35.5):
    detail.box((x,34.2,4.08),(0.15,25.1,0.15),p["limestone"])
detail.box((22.5,-0.18,4.73),(44.9,0.45,0.76),p["limestone"])
detail.box((22.5,-0.47,4.51),(45.2,0.28,0.15),p["sandstone"])
for x in range(1,45,2):
    detail.box((x,-0.5,4.77),(0.39,0.30,0.4),p["bronze"])
detail.build("Cornices and court mosaic",parent=holder("Props"))

for i,(x,y,style) in enumerate(((-10,33,0),(-10,39,1),(12,34,2),(33,31,0),(55,25,1),(55,34,2))):
    def cabinet(s,k=style):
        case(s,1.55,0.76,0.85,0.78)
        for j in range(3):
            xx=(j-1)*0.38
            s.cylinder((xx,0,0.88),0.14,0.06,p["limestone"],16)
            if k==0:
                s.ball((xx,0,1.14),0.17,p[("ruby","gem","brass")[j]],8,5,(0.65,0.75,1.2))
            elif k==1:
                s.ball((xx,0,1.15),0.17,p["bone"],12,8,(0.85,0.55,1.1))
                s.cylinder((xx,0,0.92),0.035,0.20,p["bronze"],8)
            else:
                s.cylinder((xx,0,0.94),0.12,0.24,p["terracotta"],16,0.08)
                s.cylinder((xx,0,1.18),0.08,0.065,p["brass"],16,0.10)
    place("Study cabinet %02d"%i,cabinet,(x,y),90 if x<0 else -90)
marker("Parking Start",22.4,-19,-0.16)
marker("Police Arrival A",-30,-44,-0.16)
marker("Police Arrival B",75,-44,-0.16)
marker("North Wing Restricted",9,21.2)
marker("North Wing Far Corner",57,47)

janitor = bpy.data.objects.new("Janitor", None)
group("Museum").objects.link(janitor)
janitor.parent = holder("Props")
janitor.location = (22.4,-16.7,-0.20)

def joint(name,parent,position,draw):
    shape = Shape()
    draw(shape)
    obj = shape.build("Janitor "+name,parent=parent)
    obj.location = position
    return obj

def coveralls(s):
    s.ball((0,0,0.21),0.33,p["uniform"],18,11,(0.88,0.62,1.16))
    s.box((0,-0.02,-0.015),(0.46,0.32,0.10),p["darksteel"])
    s.box((0,-0.183,-0.016),(0.115,0.034,0.076),p["brass"])
    s.box((0.12,-0.167,0.26),(0.13,0.035,0.116),p["teal"])
    s.box((0.12,-0.193,0.286),(0.096,0.014,0.033),p["card"])
    for z in (0.14,0.24,0.34):
        s.ball((0,-0.208,z),0.014,p["brass"],8,5)
    s.cylinder((0,0,0.41),0.105,0.13,p["skin"],16)

def face(s):
    s.ball((0,0,0.115),0.215,p["skin"],24,16,(0.93,0.86,1.13))
    for side in (-1,1):
        s.ball((side*0.187,0,0.11),0.05,p["skin"],12,8,(0.66,0.8,1.22))
        s.ball((side*0.078,-0.159,0.15),0.05,p["hair"],14,8,(1.13,0.38,0.59))
        s.ball((side*0.078,-0.175,0.142),0.032,p["white"],12,8,(1.05,0.42,0.63))
        s.ball((side*0.076,-0.188,0.141),0.017,p["black"],12,8)
        s.box((side*0.075,-0.177,0.194),(0.094,0.024,0.016),p["hair"])
    s.ball((0,-0.185,0.102),0.046,p["skin"],14,8,(0.81,1.02,1.14))
    for side in (-1,1):
        s.ball((side*0.035,-0.172,0.055),0.045,p["hair"],12,6,(1.05,0.56,0.47))
    s.ball((0,-0.151,0.021),0.033,p["bronze"],12,6,(1.28,0.65,0.34))
    s.ball((0,0.005,0.255),0.216,p["teal"],24,12,(0.96,0.90,0.54))
    s.ball((0,-0.155,0.235),0.17,p["uniform"],18,8,(1.1,0.74,0.15))
    s.box((0,-0.168,0.283),(0.084,0.026,0.041),p["brass"])

torso=joint("Chest",janitor,(0,0,0.93),coveralls)
head=joint("Head",torso,(0,0,0.49),face)
for side in (-1,1):
    def leg(s):
        s.cylinder((0,0,-0.38),0.098,0.40,p["fabric"],14,0.128)
    thigh=joint("Thigh "+str(side),janitor,(side*0.132,0,0.93),leg)
    def shin(s):
        s.cylinder((0,0,-0.38),0.08,0.39,p["fabric"],14,0.099)
        s.ball((0,-0.051,-0.43),0.13,p["darksteel"],16,9,(0.79,1.42,0.69))
    joint("Shin "+str(side),thigh,(0,0,-0.39),shin)
    def sleeve(s):
        s.ball((0,0,-0.11),0.13,p["uniform"],14,8,(0.88,0.89,1.56))
    upper=joint("Sleeve "+str(side),torso,(side*0.26,0,0.32),sleeve)
    def lower(s):
        s.cylinder((0,0,-0.21),0.066,0.22,p["uniform"],14,0.09)
        s.ball((0,-0.008,-0.276),0.076,p["skin"],14,8,(0.8,0.72,1.2))
    wrist=joint("Hand "+str(side),upper,(0,0,-0.26),lower)
    upper.rotation_euler.x=-0.13 if side==1 else -0.28
    wrist.rotation_euler.x=-0.28 if side==1 else -0.56

place("Janitor cart",shelf,(24.1,-16.4,-0.2))
place("Courier duffel",duffel_stack,(20.8,-16.55,-0.18))
words("Van badge","MERIDIAN   ART   TRANSPORT",(15,-16.18,0.80),0.13,"limestone",180)
badge=bpy.data.objects["Van badge"]
bpy.context.view_layer.update()
badge_world=badge.matrix_world.copy()
badge.parent=van_model
badge.matrix_world=badge_world

bpy.context.view_layer.update()
portrait_camera=bpy.data.cameras.new("Portrait")
portrait=bpy.data.objects.new("Portrait",portrait_camera)
scene.collection.objects.link(portrait)
focus=head.matrix_world @ Vector((0,0,0.11))
portrait.location=focus+Vector((-0.16,-1.6,0.025))
portrait.rotation_euler=(focus-portrait.location).to_track_quat("-Z","Y").to_euler()
portrait_camera.type="ORTHO"
portrait_camera.ortho_scale=0.77
scene.camera=portrait
scene.render.engine="CYCLES"
scene.cycles.device="CPU"
scene.cycles.samples=48
scene.cycles.use_denoising=True
lamps=[]
for offset,energy,size in [((-1.3,-2,2.2),160,2.6),((1.4,-1.3,0.5),78,1.7),((0.4,1,1.4),180,1.6)]:
    bulb=bpy.data.lights.new("Portrait lamp","AREA")
    lamp=bpy.data.objects.new("Portrait lamp",bulb)
    scene.collection.objects.link(lamp)
    lamp.location=focus+Vector(offset)
    lamp.rotation_euler=(focus-lamp.location).to_track_quat("-Z","Y").to_euler()
    bulb.energy=energy
    bulb.shape="DISK"
    bulb.size=size
    lamps.append(lamp)
scene.display.shading.light="STUDIO"
scene.display.shading.color_type="MATERIAL"
scene.display.shading.show_shadows=True
scene.display.shading.show_cavity=True
scene.display.shading.cavity_type="WORLD"
scene.render.resolution_x=232
scene.render.resolution_y=232
scene.render.resolution_percentage=100
scene.render.film_transparent=True
scene.render.image_settings.file_format="PNG"
scene.render.image_settings.color_mode="RGBA"
scene.render.filepath=os.path.join(os.path.dirname(EXPORT),"Janitor.png")
portrait_parts = set(janitor.children_recursive) | {janitor}
for obj in group("Museum").all_objects:
    obj.hide_render = obj not in portrait_parts
bpy.ops.render.render(write_still=True)
for obj in group("Museum").all_objects:
    obj.hide_render=False
for lamp in lamps:
    bpy.data.objects.remove(lamp,do_unlink=True)
bpy.data.objects.remove(portrait,do_unlink=True)
