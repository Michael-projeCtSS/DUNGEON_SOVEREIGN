"""Local repaint passes within one dungeon canvas. Keep doorway/corridor pixels connected."""
import random
from PIL import Image,ImageDraw,ImageFilter,ImageOps
from art005_dungeon import PLAN, WAYS
from art005_factory import WORK,ROOT,PROMPTS,exclusive,photo,render

def iso(x,y,z=0):return (round(792+(x-y)*23),round(501+(x+y)*13-z*24))
def cover(rect,upper=0):
    x,y,w,h=rect
    return [iso(x,y,upper),iso(x+w,y,upper*.49),iso(x+w,y+h),iso(x,y+h,upper*.49)]
PROMPT=[
 'High isometric overhead view of an open ENTRY WATCH POST inside an ochre basalt hydraulic fortress. Deep vaulted rear portal and an open broad approach to the right, a small guard bench, one banner, iron supply crates, two tiny orc soldiers. Dry warm flagstones, chunky high carved masonry and a separate ochre planning floor. All objects seen from above.',
 'High isometric overhead view of a square orc FORGE ROOM cut into volcanic rock, two large roaring amber crucibles, one suspended chain and a small anvil. Striped red basalt piers, dark teal metal, cutaway front wall. Furnace glow rakes across a clear ochre stone floor, a doorway in the lower right.',
 'High isometric overhead view of one OPEN MUSTER HALL in an underground ochre red stone fortress. Mostly empty walkable flagstone floor in the shape of an irregular octagon. Four heavy structural piers on the edges, two RED hanging banners along rear wall and just three tiny painted figures to show scale. Broad doorways face east, west and north, dark shadow grouped along wall base.',
 'High isometric overhead view of the TURBINE SANCTUM in an underground heroic fantasy fortress. A huge upright mechanical bronze impeller glows warm amber on its axis at the back wall. A blackened aqueduct feeds it from the side. The boss stands beside it, the ochre bronze flagstone combat floor is broad, clear and dry, red stone with massive terraced cornices. Visible doorway leading in at the front left.',
 'High isometric overhead view of an orc QUARTERMASTERS MAP ROOM with a broad green cloth MAP TABLE and a glowing parchment map on it, two tiny seated officers, racks of rolled plans, crates along the wall. Dry ochre flagstones, arched niche in warm basalt. One doorway from the left. A management space within a mighty hydraulic fortress.']
def finish():
    source=photo(WORK/'DUNGEON-R3.png')
    size=source.size
    result=ImageOps.colorize(Image.radial_gradient('L').resize(size),'#443647','#191f30')
    rng=random.Random(5197)
    d=ImageDraw.Draw(result)
    # Low-contrast fracture planes in the surrounding mountain keep the plan in context.
    for i in range(2200):
        x=rng.randint(-48,1570);y=rng.randint(-48,1060);w=rng.randrange(9,65)
        pts=[(x-w,y+3),(x,y-w*.5),(x+w*1.6,y-w*.25),(x+w,y+w*.42)]
        d.polygon(pts,fill=rng.choice(['#2c2d3e','#35303d','#36313f','#312c3b','#322e3d']))
        d.line(pts[:3],fill='#403a47',width=2)
    for r in PLAN+WAYS:
        m=Image.new('L',size)
        ImageDraw.Draw(m).polygon(cover(r,2),fill=255)
        m=m.filter(ImageFilter.MaxFilter(13)).filter(ImageFilter.GaussianBlur(2))
        result.paste(source,(0,0),m)
    for i,r in enumerate(PLAN):
        shape=cover(r,2.1)
        mask=Image.new('L',size)
        ImageDraw.Draw(mask).polygon(shape,fill=255)
        bounds=mask.getbbox()
        # The guide combines the actual floor plan with spatially local painted architecture.
        g=ImageOps.fit(source.crop(bounds),(736,512))
        detail=photo(WORK/'DUNGEON-R2.png') if i in (0,1,3) else photo(ROOT/'.local/art004/takes/PAINT-ROOM-A.png')
        guide=Image.blend(g,ImageOps.fit(detail,g.size),.50)
        PROMPTS['DUNGEON']=PROMPT[i]+' Painted as a miniature segment of a larger continuous dungeon, three-quarter orthographic environment, lavishly brush-painted stone and metal, tiny props, room seen in its entirety, no lettering or labels.'
        tag='-ZONE'+str(i+1)
        render('DUNGEON',guide,620530+i,.935,['DUNGEON-R3: granica strefy '+str(i+1),'DUNGEON-R2' if i in (0,1,3) else 'ART-004: Warownia Czerwonego Jazu'],revision=tag)
        paint=photo(WORK/('DUNGEON'+tag+'.png'))
        # Omit print-like edge marks. Limit the repaint to the room perimeter.
        pw,ph=paint.size
        paint=paint.crop((int(.035*pw),int(.045*ph),int(.965*pw),int(.93*ph)))
        target=(bounds[2]-bounds[0],bounds[3]-bounds[1])
        paint=ImageOps.fit(paint,target)
        inner=mask.filter(ImageFilter.MinFilter(13)).filter(ImageFilter.GaussianBlur(3)).crop(bounds)
        result.paste(paint,bounds[:2],inner)
    # Final unifying img2img pass across joins; the individual room boundaries stay in place.
    PROMPTS['DUNGEON']='A single connected underground complex, strategic cutaway isometric overview with five intricately illustrated rooms lit in hot bronze, molten orange and teal accents. An entrance checkpoint, a smithy with twin furnaces, an open central mustering hall, a great turbine sanctum, a map room. Narrow walkable doorways connect their ochre stone floors across the dark violet rock. Keep the same five-chamber layout. Hand-painted heroic fantasy. Small workers mark the scale, vaulted perimeter arches cast cool shadows.'
    render('DUNGEON',result,620537,.39,['DUNGEON-R3: granice stref i korytarze']+['DUNGEON-ZONE'+str(i+1) for i in range(5)],revision='-FINAL')
if __name__=='__main__':
    with exclusive():finish()
