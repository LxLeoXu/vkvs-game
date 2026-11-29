"""Original stylised sci-fi fleet for Project Breakwater.
Generated from simple, editable polygon primitives. No third-party game artwork is used.
Each asset uses metres (Unity: X right, Y up, Z forward)."""
from __future__ import annotations
from dataclasses import dataclass
import math
import os
from pathlib import Path
import json
import csv
import numpy as np

PALETTE = {
 'DeepNavy':'152B3B','Navy':'273F54','Slate':'536F7C','Steel':'8AA4AD',
 'LightSteel':'B6CDD0','White':'DDE8E3','Deck':'637A79','DarkDeck':'3B535D',
 'Glass':'1BA5A5','DarkGlass':'1B566B','Yellow':'E8B955','Orange':'CD714C',
 'Red':'BA655B','Shadow':'26343D',
 'NeonCyan':'25DDF0','NeonViolet':'8A77ED','NeonAmber':'FFD06D','ReactorWhite':'C6FAFF',
}
GLOW = {'NeonCyan','NeonViolet','NeonAmber','ReactorWhite'}

@dataclass
class Part:
    name: str
    material: str
    vertices: list
    faces: list

class Ship:
    def __init__(self, name): self.name=name;self.parts=[];self._n=0
    def add(self,name,material,vertices,faces):
        vertices = [tuple(float(x) for x in p) for p in vertices]
        faces=[tuple(int(k) for k in f) for f in faces]
        assert material in PALETTE
        self.parts.append(Part(name,material,vertices,faces))
    def label(self,label): self._n+=1;return f'{label}_{self._n:03d}'
    def prism(self, name, coords, low, high, mat, scale_top=1.0, shift_top=(0,0)):
        # coords (x,z), clockwise looking down; top polygon triangles
        coords=np.array(coords,dtype=float)
        centroid=coords.mean(axis=0)
        coords_top=centroid+(coords-centroid)*scale_top+np.array(shift_top)
        n=len(coords)
        v=[(x,low,z) for x,z in coords]+[(x,high,z) for x,z in coords_top]
        f=[]
        for i in range(1,n-1):
            f.append((0,i+1,i))
            f.append((n,n+i,n+i+1))
        for i in range(n):
            j=(i+1)%n
            f.append((i,j,n+j)); f.append((i,n+j,n+i))
        self.add(name,mat,v,f)
    def box(self,name,cx,cy,cz,wx,hy,lz,mat):
        x0,x1=cx-wx/2,cx+wx/2;z0,z1=cz-lz/2,cz+lz/2
        self.prism(name,[(x0,z0),(x0,z1),(x1,z1),(x1,z0)],cy-hy/2,cy+hy/2,mat)
    def wedge(self,name,cx,cz,w0,w1,l0,l1,y0,y1,mat, shiftx=0, shiftz=0):
        lo=[(cx-w0/2,cz-l0/2),(cx-w0/2,cz+l0/2),(cx+w0/2,cz+l0/2),(cx+w0/2,cz-l0/2)]
        up=[(cx+shiftx-w1/2,cz+shiftz-l1/2),(cx+shiftx-w1/2,cz+shiftz+l1/2),(cx+shiftx+w1/2,cz+shiftz+l1/2),(cx+shiftx+w1/2,cz+shiftz-l1/2)]
        v=[(x,y0,z) for x,z in lo]+[(x,y1,z) for x,z in up]
        faces=[(0,2,1),(0,3,2),(4,5,6),(4,6,7)]
        for i in range(4):
            j=(i+1)%4;faces.extend([(i,j,4+j),(i,4+j,4+i)])
        self.add(name,mat,v,faces)
    def rod(self,name,p0,p1,radius,material,sides=8, radius2=None):
        p0=np.asarray(p0,dtype=float);p1=np.asarray(p1,dtype=float)
        axis=p1-p0
        if np.linalg.norm(axis)<1e-7:return
        axis/=np.linalg.norm(axis)
        tmp=np.array((0,1,0) if abs(axis[1])<.8 else (1,0,0),dtype=float)
        u=np.cross(axis,tmp);u/=np.linalg.norm(u)
        v=np.cross(axis,u)
        r1=radius if radius2 is None else radius2
        verts=[tuple(p0+radius*(math.cos(a)*u+math.sin(a)*v)) for a in [2*math.pi*i/sides for i in range(sides)]]
        verts += [tuple(p1+r1*(math.cos(a)*u+math.sin(a)*v)) for a in [2*math.pi*i/sides for i in range(sides)]]
        faces=[]
        for i in range(1,sides-1):
            faces.extend([(0,i+1,i),(sides,sides+i,sides+i+1)])
        for i in range(sides):
            j=(i+1)%sides; faces.extend([(i,j,sides+j),(i,sides+j,sides+i)])
        self.add(name,material,verts,faces)
    def fin(self,name,x,poly_yz,thickness,material):
        verts=[(x-thickness/2,y,z) for y,z in poly_yz]+[(x+thickness/2,y,z) for y,z in poly_yz]
        n=len(poly_yz)
        faces=[]
        for i in range(1,n-1):faces.extend([(0,i+1,i),(n,n+i,n+i+1)])
        for i in range(n):
            j=(i+1)%n;faces.extend([(i,j,n+j),(i,n+j,n+i)])
        self.add(name,material,verts,faces)
    def turret(self,cx,cz,y0,scale=1,style='rail',accent='NeonCyan', facing=1):
        # Stylised fantasy turret silhouette, deliberately non-functional.
        s=scale
        self.rod(self.label('Turret_rotation_mount'),(cx,y0,cz),(cx,y0+.42*s,cz),1.65*s,'Steel',10)
        self.wedge(self.label('Turret_armor'),cx,cz,3.45*s,2.35*s,3.6*s,3.0*s,y0+.25*s,y0+1.55*s,'Slate')
        self.wedge(self.label('Turret_dome'),cx,cz,2.25*s,1.4*s,2.85*s,2.05*s,y0+1.48*s,y0+2.05*s,'LightSteel')
        self.box(self.label('Turret_glow_core'),cx,y0+1.65*s,cz+.8*facing*s,.52*s,.20*s,.85*s,accent)
        if style=='rail':
            for sign in [-1,1]:
                xp=cx+sign*.72*s
                self.rod(self.label('Turret_sci_fi_emitter'),(xp,y0+1.02*s,cz+1.1*facing*s),(xp,y0+1.02*s,cz+4.0*facing*s),.27*s,'DeepNavy',8)
                self.rod(self.label('Turret_emitter_tip'),(xp,y0+1.02*s,cz+3.2*facing*s),(xp,y0+1.02*s,cz+3.95*facing*s),.3*s,accent,8)
        else:
            self.wedge(self.label('Turret_ion_crest'),cx,cz+2.0*facing*s,1.35*s,.55*s,3.0*s,2.0*s,y0+.75*s,y0+1.32*s,'DarkGlass')
            self.box(self.label('Turret_ion_strip'),cx,y0+1.35*s,cz+2.7*facing*s,.40*s,.13*s,1.8*s,accent)
    def radar(self,cx,cz,y0,scale=1,accent='NeonCyan'):
        self.rod(self.label('Sensor_tower'),(cx,y0,cz),(cx,y0+2.4*scale,cz),.20*scale,'Steel',8)
        self.rod(self.label('Sensor_beacon'),(cx,y0+2.3*scale,cz),(cx,y0+2.85*scale,cz),.32*scale,accent,8)
        self.box(self.label('Sensor_transverse'),cx,y0+1.95*scale,cz,2.2*scale,.16*scale,.23*scale,'LightSteel')
        for x in (-1,1):
            self.rod(self.label('Sensor_side_dish'),(cx+x*.85*scale,y0+1.94*scale,cz),(cx+x*1.25*scale,y0+2.22*scale,cz),.10*scale,'DarkGlass',6)
    def thruster(self,x,z,y0,r,accent='NeonCyan'):
        self.rod(self.label('Engine_module'),(x,y0,z+1.0),(x,y0,z-1.0),r,'DeepNavy',12)
        self.rod(self.label('Engine_housing'),(x,y0,z-.85),(x,y0,z-1.55),r*.87,'Steel',12)
        self.rod(self.label('Engine_glow'),(x,y0,z-1.58),(x,y0,z-1.75),r*.60,accent,12)
        self.rod(self.label('Engine_core'),(x,y0,z-1.76),(x,y0,z-1.82),r*.28,'ReactorWhite',12)
    def rail(self, points, accent='NeonCyan',r=.11):
        for a,b in zip(points[:-1],points[1:]):
            self.rod(self.label('Hull_neon_trim'),a,b,r,accent,6)
    def armor_vents(self,z0,z1,x_range,count,y,mat='Steel'):
        for x in x_range:
            for i,z in enumerate(np.linspace(z0,z1,count)):
                self.box(self.label('Armor_vent'),x,y,z,.24,.13,.56,mat)
    def save_obj(self,location, optimize_for_mobile=True):
        lines=['# ORIGINAL 3D model – sci-fi Project Breakwater','mtllib BW_Palette.mtl',f'# Game model: {self.name}; 1 unit = 1 meter; +Z = bow']
        index=1
        # Material-based batching makes each ship ~10-13 meshes instead of 60-90.
        groups={}
        if optimize_for_mobile:
            for p in self.parts: groups.setdefault(p.material,[]).append(p)
        else:
            for p in self.parts: groups[p.name+'__'+p.material]=[p]
        for group,parts in groups.items():
            material=parts[0].material
            lines += [f'o {("Surface_"+group if optimize_for_mobile else group)}__{material}',f'usemtl {material}']
            vertices=[]; faces=[]
            for p in parts:
                local_offset=len(vertices)
                vertices.extend(p.vertices)
                faces.extend(tuple(local_offset+k for k in f) for f in p.faces)
            for x,y,z in vertices:lines.append(f'v {x:.5f} {y:.5f} {z:.5f}')
            for f in faces:lines.append('f '+' '.join(str(index+i) for i in f))
            index+=len(vertices)
        location.write_text('\n'.join(lines)+'\n',encoding='utf8')
    def metadata(self):
        pts=np.array([v for p in self.parts for v in p.vertices]);
        return dict(name=self.name,objects=len(self.parts),vertices=len(pts),triangles=sum(len(p.faces) for p in self.parts),
          dimensions=[round(float(x),2) for x in np.ptp(pts,axis=0)],
          bounds=[[round(float(x),2) for x in np.min(pts,axis=0)],[round(float(x),2) for x in np.max(pts,axis=0)]])

def hull(s, length=60, beam=14, top=.6, low=-3.0, accent='NeonCyan', shape='angular'):
    L=length/2; W=beam/2
    outline=[(-.52*W,-.96*L),(-.82*W,-.84*L),(-1.0*W,-.45*L),(-.98*W,.30*L),(-.75*W,.72*L),(-.37*W,.94*L),(0,1.04*L),(.37*W,.94*L),(.75*W,.72*L),(.98*W,.30*L),(W,-.45*L),(.82*W,-.84*L),(.52*W,-.96*L)]
    s.prism(s.label('Angular_keel'),outline,low,top,'DeepNavy',.96)
    s.prism(s.label('Upper_armored_hull'),[(x*.985,z*.995) for x,z in outline],-.38,top+.28,'Navy',.955)
    s.prism(s.label('Flight_deck'),[(x*.91,z*.975) for x,z in outline],top+.12,top+.38,'DarkDeck',.995)
    # Parallel bright side trims, more visible from strategy camera
    for k in (-1,1):
        s.rail([(k*W*.76,top+.49,-L*.72),(k*W*.91,top+.49,-L*.35),(k*W*.90,top+.49,L*.25),(k*W*.66,top+.49,L*.69)],accent,.105)
    # Stern lighting and bow reticle
    for x in (-2.2,0,2.2):s.box(s.label('Aft_deck_signal'),x,top+.43,-L*.84,.34,.09,.70,'NeonAmber')
    s.rail([(-.35,top+.52,L*.78),(0,top+.52,L*.98),(.35,top+.52,L*.78)],accent,.10)
    return top+.38

def make_obsidian():
    s=Ship('BW_Ship_Obsidian_Battleship');deck=hull(s,66,15.8,.63,-3.7,'NeonCyan');
    # Long armored bow with three forward energy turrets and rear defensive turret
    s.wedge(s.label('Bow_spear_armor'),0,20,4.6,1.4,14,12,deck,deck+1.3,'Slate',0,1)
    s.box(s.label('Bow_galactic_chevron'),0,deck+1.33,23,1.1,.12,5.3,'NeonCyan')
    for z,scale in [(11.9,.95),(2.3,1.05),(-23,.87)]:s.turret(0,z,deck,scale,'rail','NeonCyan',1 if z>0 else -1)
    s.wedge(s.label('Citadel_foundation'),0,-9.5,10.5,7.2,18.8,15.5,deck,deck+2.0,'Slate')
    s.wedge(s.label('Citadel_bridge'),0,-10.2,6.7,4.0,10.0,7.0,deck+2,deck+5.5,'Steel',0,1.0)
    s.wedge(s.label('Citadel_bridge_cap'),0,-9.2,4.2,2.7,5.3,4.2,deck+5.5,deck+6.6,'LightSteel')
    s.box(s.label('Panoramic_bridge_window'),0,deck+5.3,-5.5,3.2,.52,.22,'NeonCyan')
    for sign in [-1,1]:
        s.fin(s.label('Armor_reactor_fin'),sign*5.9,[(deck-.1,-16.7),(deck+4.4,-12.8),(deck+5.5,-10.6),(deck+.5,-4.4)],.62,'Steel')
        s.rail([(sign*5.85,deck+4.4,-12.8),(sign*5.85,deck+5.5,-10.6),(sign*5.85,deck+.7,-4.8)],'NeonCyan',.15)
        s.box(s.label('Side_defense_panel'),sign*6.6,deck+.55,-1.9,.65,.24,8.6,'DarkGlass')
        s.box(s.label('Side_armor_accent'),sign*6.6,deck+.68,-1.9,.23,.09,7.3,'NeonAmber')
        s.thruster(sign*3.5,-28,0,1.35,'NeonCyan')
    s.radar(0,-12.6,deck+6.6,1.45,'NeonCyan')
    s.armor_vents(-20,-13,[-3.0,3.0],6,deck+.47)
    return s

def make_aurora():
    s=Ship('BW_Ship_Aurora_Battleship');deck=hull(s,60,16,.7,-3.6,'NeonViolet')
    # Shorter, wider sci-fi battleship dominated by twin power-reactor outriggers.
    s.wedge(s.label('Spiked_bow'),0,21,4.7,1.0,13.4,12.6,deck,deck+1.6,'Steel')
    for sign in [-1,1]:
        s.wedge(s.label('Split_bow_pod'),sign*3.1,22,2.2,1.0,14.5,12.3,deck+.22,deck+1.65,'Navy',-sign*.15,1)
        s.box(s.label('Split_bow_flux_lights'),sign*3.0,deck+1.68,23, .45,.16,4.0,'NeonViolet')
    s.turret(0,11,deck,1.16,'ion','NeonViolet',1)
    s.turret(0,-17,deck,.98,'rail','NeonViolet',-1)
    s.wedge(s.label('Raised_midship_bastion'),0,-5,10.5,8.5,18.5,15,deck,deck+2.2,'Slate')
    s.wedge(s.label('Hex_bridge'),0,-4,6.8,4.1,9.5,7.8,deck+2.2,deck+5.8,'DeepNavy',0,1)
    s.box(s.label('Bridge_visor'),0,deck+4.6,-.2,4.7,.56,.25,'NeonViolet')
    s.rod(s.label('Exotic_reactor_spine'),(0,deck+5.8,-4),(0,deck+8.0,-4),1.2,'LightSteel',10)
    s.rod(s.label('Exotic_reactor_spire'),(0,deck+8,-4),(0,deck+9.4,-4),.42,'NeonViolet',10,.1)
    for sign in [-1,1]:
        # Large fantasy outrigger reactor drums and fins, not conventional ship machinery.
        x=sign*7.3
        s.rod(s.label('Reactor_long_pod'),(x,1.4,-10),(x,1.4,2),1.65,'DeepNavy',12)
        for z in [-8,-3,1]:
            s.rod(s.label('Reactor_armor_ring'),(x,1.4,z-.18),(x,1.4,z+.18),1.92,'Steel',12)
            s.rod(s.label('Reactor_energy_ring'),(x,1.4,z-.2),(x,1.4,z+.20),1.95,'NeonViolet',12)
        s.rod(s.label('Reactor_aft_glow'),(x,1.4,-10.4),(x,1.4,-10.8),1.3,'ReactorWhite',12)
        s.fin(s.label('Reactor_stabilizer'),sign*6.1,[(deck,-11),(deck+4.1,-8),(deck+6,-5.5),(deck+.7,2)],.8,'Slate')
        s.rail([(sign*6.15,deck+4,-8),(sign*6.15,deck+6,-5.5),(sign*6.15,deck+.7,2)],'NeonViolet',.15)
        s.thruster(sign*3.3,-25,0.2,1.3,'NeonViolet')
    s.radar(0,-10,deck+5.6,.9,'NeonViolet')
    s.armor_vents(3,15,[-4.8,4.8],7,deck+.45)
    return s

def make_neonwake():
    s=Ship('BW_Ship_Neonwake_Cruiser');deck=hull(s,45,10.5,.48,-2.8,'NeonCyan')
    s.wedge(s.label('Stealth_bow'),0,16,4.5,.6,11,10,deck,deck+1.2,'Steel',0,1)
    s.rail([(-1.8,deck+1.23,17),(0,deck+1.23,20.5),(1.8,deck+1.23,17)],'NeonCyan',.15)
    s.turret(0,8.7,deck,.79,'ion','NeonCyan',1)
    s.wedge(s.label('Stealth_helm'),0,-4.6,6.8,3.1,14.4,9.2,deck,deck+2.3,'Slate',0,1)
    s.wedge(s.label('Slanted_stealth_bridge'),0,-3.3,3.6,1.9,6.3,4.2,deck+2.3,deck+4.8,'DeepNavy',0,1)
    s.box(s.label('Visor_window'),0,deck+3.8,-.1,2.3,.38,.30,'NeonCyan')
    for sign in [-1,1]:
        s.fin(s.label('Swept_spectral_fin'),sign*4.25,[(deck,-14),(deck+4,-11),(deck+3,-4),(deck+1,-1)],.5,'LightSteel')
        s.rail([(sign*4.25,deck+4,-11),(sign*4.25,deck+3,-4)],'NeonCyan',.12)
        s.box(s.label('Modular_sensor_array'),sign*3.5,deck+.2,7.1,1.1,.2,3.9,'DarkGlass')
        for z in [5.9,7.3,8.7]:s.box(s.label('Sensor_glow_slat'),sign*3.5,deck+.35,z,.62,.12,.45,'NeonCyan')
        s.thruster(sign*2.4,-20,.1,.97,'NeonCyan')
    s.radar(0,-7,deck+4.8,.9,'NeonCyan')
    s.armor_vents(-15,-10,[-1.8,1.8],4,deck+.38)
    return s

def make_eclipse():
    s=Ship('BW_Ship_Eclipse_Cruiser');deck=hull(s,49,12.4,.52,-3.1,'NeonAmber')
    s.wedge(s.label('Armored_arrow_bow'),0,19,5.6,1.1,12.4,11,deck,deck+1.5,'Navy',0,1)
    for sign in [-1,1]:
        s.rail([(sign*2.0,deck+1.53,17.3),(sign*.68,deck+1.53,23.2)],'NeonAmber',.12)
    # Twin independent 'wing' superstructures make a recognizable cruiser silhouette.
    s.wedge(s.label('Angular_citadel'),0,-4,8.2,5.8,14.0,10.6,deck,deck+2.3,'Slate')
    s.wedge(s.label('Forward_command_bridge'),0,1.6,4.2,2.7,7,5,deck+2.3,deck+5.1,'Steel',0,.65)
    s.box(s.label('Forward_visor'),0,deck+4.05,5.4,3,.36,.22,'NeonAmber')
    s.turret(0,11.5,deck,.75,'rail','NeonAmber',1)
    for sign in [-1,1]:
        s.fin(s.label('Winglike_vertical_sail'),sign*4.7,[(deck,-17),(deck+3.0,-14),(deck+6.0,-8),(deck+6.3,-5),(deck+.65,-6)],.55,'DeepNavy')
        s.rail([(sign*4.7,deck+3,-14),(sign*4.7,deck+6.0,-8),(sign*4.7,deck+6.3,-5)],'NeonAmber',.16)
        s.box(s.label('Sunset_wing_plate'),sign*4.5,deck+.30,-17,1.25,.18,8,'Steel')
        for z in [-17,-15,-13]:s.box(s.label('Wing_plate_light'),sign*4.5,deck+.43,z,.76,.12,.48,'NeonAmber')
        s.thruster(sign*2.8,-21,.1,1.05,'NeonAmber')
        s.box(s.label('Side_Cruiser_Pod'),sign*4.0,deck+.45,11.5,1.5,.55,8.0,'DarkGlass')
    # Dorsal sculpted sensor mast and geometric glow panels.
    s.radar(0,-5.5,deck+2.3,1.15,'NeonAmber')
    for z in [-14,-11,-8]:s.box(s.label('Aft_spine_light'),0,deck+.48,z,.50,.11,1.4,'NeonAmber')
    return s

BUILDERS=[make_obsidian,make_aurora,make_neonwake,make_eclipse]

if __name__=='__main__':
    out=Path(os.environ.get('BW_OUTPUT','/mnt/data/breakwater_scifi_work/generated'))
    out.mkdir(parents=True,exist_ok=True)
    results=[]
    for factory in BUILDERS:
        ship=factory()
        ship.save_obj(out/(ship.name+'.obj'))
        metadata=ship.metadata()
        results.append(metadata)
        print(metadata)
    (out/'metadata.json').write_text(json.dumps(results,indent=2),encoding='utf8')
