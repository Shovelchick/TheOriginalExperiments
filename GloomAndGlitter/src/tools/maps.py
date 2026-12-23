# Generates World/LevelMaps.cs from readable carve operations.
import sys
class G:
    def __init__(s,w,h): s.w,s.h=w,h; s.g=[['#']*w for _ in range(h)]
    def carve(s,x0,y0,x1,y1,c='.'):
        for y in range(y0,y1+1):
            for x in range(x0,x1+1): s.g[y][x]=c
    def put(s,x,y,c): s.g[y][x]=c
    def plat(s,y,x0,x1): s.carve(x0,y,x1,y,'=')
    def rows(s): return [''.join(r) for r in s.g]

L={}
# ---------------- Ashen Cathedral ----------------
g=G(72,17)
g.carve(1,2,70,14)          # nave
g.carve(0,12,5,14)          # west corridor
g.carve(1,2,5,11,'#')
g.carve(4,12,4,14,'v')      # veil gate to cemetery
g.carve(71,12,71,14)        # east exit
g.put(9,14,'P'); g.put(2,14,'W'); g.put(69,14,'E')
g.put(13,14,'S'); g.put(19,14,'V')
g.plat(12,24,28); g.plat(9,30,34); g.put(32,8,'K')
g.carve(46,10,53,10,'#')    # Sashay shelf (rise 5)
g.put(51,9,'1')
g.carve(62,12,68,14,'#'); g.carve(63,13,67,14); g.carve(62,13,62,14,'C'); g.put(65,14,'2')
for x in (8,22,38,58,66): g.put(x,9,'t')
g.put(38,14,'g'); g.put(27,5,'b'); g.put(58,14,'g'); g.put(42,6,'b')
L['cath1']=g
# Bell tower
g=G(40,36)
g.carve(5,2,36,33)
g.carve(0,31,4,33); g.put(1,33,'W')
for (y,x0,x1) in [(31,6,11),(28,13,18),(25,20,25),(22,27,32),(19,31,36),(16,22,27),(13,13,18),(10,5,9)]:
    g.plat(y,x0,x1)
g.carve(10,7,38,7,'#')              # arena shelf
g.carve(10,2,38,6)
g.carve(12,2,12,6,'X'); g.carve(38,2,38,6,'X')
g.carve(39,4,39,6); g.put(37,6,'E')
g.carve(37,16,37,18,'C'); g.carve(38,16,38,18); g.put(38,18,'K')
g.put(28,4,'B')
g.put(8,33,'K')
for (x,y) in [(10,28),(30,20),(22,12),(8,22),(20,4)]: g.put(x,y,'t')
for (x,y) in [(20,20),(28,14),(12,25)]: g.put(x,y,'b')
g.put(15,33,'g')
L['cath2']=g
# Reliquary
g=G(76,17)
g.carve(1,2,74,14); g.carve(0,12,0,14); g.put(1,14,'W')
g.carve(14,14,16,14,'^')
g.plat(12,22,25); g.plat(9,27,30)
g.plat(10,40,43); g.put(41,9,'K')
g.put(28,8,'K')
g.put(48,14,'S')
g.carve(52,2,52,14,'X'); g.put(66,14,'B')
for x in (6,20,34,46,58,70): g.put(x,8,'t')
g.put(10,14,'g'); g.put(20,4,'r'); g.put(33,14,'g'); g.put(37,5,'b'); g.put(44,14,'g')
L['cath3']=g
# ---------------- Weeping Catacombs ----------------
g=G(70,20)
g.carve(1,2,68,17)
g.carve(1,9,12,17,'#'); g.carve(13,12,20,17,'#'); g.carve(21,15,28,17,'#')
g.put(3,8,'1'); g.put(8,8,'S'); g.put(5,8,'V')
g.carve(46,13,50,17,'#'); g.put(48,12,'K')
g.carve(55,17,57,17,'^')
g.carve(69,15,69,17); g.put(67,17,'E')
g.put(35,17,'K')
for (x,y) in [(10,5),(24,9),(40,10),(60,10)]: g.put(x,y,'t')
g.put(32,17,'k'); g.put(40,2,'s'); g.put(52,2,'s'); g.put(27,6,'b'); g.put(62,17,'k'); g.put(17,11,'k')
L['cata1']=g
g=G(84,20)
g.carve(1,2,82,17); g.carve(0,15,0,17); g.put(1,17,'W')
g.carve(19,12,24,17,'#'); g.carve(19,15,19,17,'v'); g.carve(20,15,23,17); g.put(22,17,'K')
g.carve(30,17,32,17,'^')
g.carve(42,17,45,17,'^'); g.plat(14,43,44)
g.plat(13,34,37); g.put(36,12,'K')
g.put(55,17,'S')
g.carve(60,2,60,17,'X'); g.carve(81,2,81,17,'X'); g.put(72,17,'B')
g.carve(83,15,83,17); g.put(82,17,'E')
for (x,y) in [(8,10),(28,10),(48,10),(56,10),(70,8)]: g.put(x,y,'t')
g.put(12,17,'k'); g.put(26,2,'s'); g.put(38,17,'k'); g.put(50,2,'s'); g.put(47,6,'b'); g.put(16,7,'b')
L['cata2']=g
g=G(60,20)
g.carve(1,2,58,17); g.carve(0,15,0,17); g.put(1,17,'W')
g.put(8,17,'S'); g.put(16,17,'K')
g.carve(22,2,22,17,'X'); g.put(45,17,'B')
g.plat(13,28,33); g.plat(13,48,53)
for (x,y) in [(5,10),(18,10),(30,6),(52,6)]: g.put(x,y,'t')
g.put(12,17,'k')
L['cata3']=g
# ---------------- Thornwood Cemetery ----------------
g=G(80,20)
g.carve(1,2,78,14); g.carve(0,12,0,14); g.carve(79,12,79,14)
g.put(78,14,'E'); g.put(1,14,'W')
g.put(70,14,'S')
g.carve(50,2,50,11,'#'); g.carve(50,12,50,14,'v')
g.carve(26,16,34,18); g.carve(29,15,30,15,'C'); g.put(32,18,'K')
g.carve(10,9,16,14,'#'); g.put(13,8,'K')        # mausoleum roof, rise 6 needs Sashay
g.carve(58,14,60,14,'^'); g.carve(38,14,40,14,'^')
g.put(64,14,'K')
for (x,y) in [(74,9),(55,9),(44,9),(22,9),(4,9)]: g.put(x,y,'t')
g.put(66,4,'c'); g.put(45,14,'h'); g.put(35,5,'c'); g.put(20,14,'g'); g.put(6,14,'h'); g.put(25,4,'w')
L['cem1']=g
g=G(80,17)
g.carve(1,2,78,14); g.carve(0,12,0,14); g.carve(79,12,79,14)
g.put(78,14,'E'); g.put(1,14,'W')
g.put(55,14,'S')
g.carve(62,9,70,14,'#'); g.carve(62,12,62,14,'C'); g.carve(63,12,68,14); g.put(66,14,'K')
g.carve(20,2,20,14,'X'); g.carve(45,2,45,14,'X'); g.put(30,14,'B')
g.put(10,14,'K')
for (x,y) in [(74,9),(58,9),(40,8),(25,8),(6,9)]: g.put(x,y,'t')
g.put(72,14,'g'); g.put(52,4,'c'); g.put(14,14,'h'); g.put(8,5,'w')
L['cem2']=g
g=G(56,20)
g.carve(1,2,54,17); g.carve(55,15,55,17); g.put(54,17,'E')
g.put(48,17,'S'); g.put(42,17,'K')
g.carve(36,2,36,17,'X'); g.put(14,8,'B')
g.plat(13,6,11); g.plat(13,24,29); g.plat(9,15,20)
for (x,y) in [(3,6),(18,4),(33,6),(46,8)]: g.put(x,y,'t')
L['cem3']=g
# ---------------- Crimson Spire ----------------
g=G(84,22)
g.carve(1,2,82,19)
g.put(3,19,'1'); g.put(10,19,'S')
g.carve(21,2,21,16,'#'); g.carve(21,17,21,19,'v')
g.carve(36,15,60,19,'#')                  # raised walkway, rise 5 needs Sashay
g.carve(61,2,61,14,'#'); g.carve(61,12,61,14,'C'); g.carve(61,15,61,19,'#')
g.put(45,14,'K')
g.carve(83,17,83,19); g.put(82,19,'E')
for (x,y) in [(6,12),(16,12),(30,12),(42,8),(56,8),(70,12),(78,12)]: g.put(x,y,'t')
g.put(28,19,'n'); g.put(50,14,'i'); g.put(70,10,'w'); g.put(74,19,'n'); g.put(40,6,'b'); g.put(66,19,'i')
L['spire1']=g
g=G(70,17)
g.carve(1,2,68,14); g.carve(0,12,0,14); g.put(1,14,'W')
g.put(24,14,'S')
g.plat(11,8,12); g.plat(8,14,18)
g.carve(30,2,30,14,'X'); g.carve(60,2,60,14,'X'); g.put(50,14,'B')
g.carve(69,12,69,14); g.put(68,14,'E'); g.put(64,14,'K')
for (x,y) in [(5,8),(20,8),(36,8),(54,8),(65,8)]: g.put(x,y,'t')
g.put(14,14,'n'); g.put(10,4,'w'); g.put(20,14,'i')
L['spire2']=g
g=G(60,20)
g.carve(1,2,58,17); g.carve(0,15,0,17); g.put(1,17,'W')
g.put(6,17,'S')
g.carve(14,2,14,17,'X'); g.put(45,17,'B')
g.plat(13,20,25); g.plat(13,34,39); g.plat(13,48,53); g.plat(9,27,32); g.plat(9,41,46)
for (x,y) in [(4,8),(10,8),(22,5),(37,5),(52,5)]: g.put(x,y,'t')
L['spire3']=g

out=['// <auto-generated> by tools/maps.py style authoring; edit freely by hand. </auto-generated>',
     'namespace GloomAndGlitter.World;','','/// <summary>ASCII tile maps for every level. See <see cref="Level"/> for the legend.</summary>',
     'public static class LevelMaps','{']
for k,g in L.items():
    rs=g.rows()
    assert all(len(r)==g.w for r in rs)
    out.append(f'    public static readonly string[] {k[0].upper()+k[1:]} =')
    out.append('    [')
    for r in rs: out.append(f'        "{r}",')
    out.append('    ];')
    out.append('')
out[-1]='}'
open(sys.argv[1],'w').write('\n'.join(out)+'\n')
