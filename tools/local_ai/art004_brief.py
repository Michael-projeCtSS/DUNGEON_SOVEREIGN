"""Original art direction and cell specifications for the 2D review plates."""
STYLE='Painted heroic fantasy art for a high-end PC MMORPG. Hand-painted gouache, confident massed shape design, beveled edges catching selective warm light, rich shadow hues and deliberately grouped detail. Practical construction, no writing, logos, trademark emblems or photorealism.'
FAMILIES={
 'A':'The orcish guild of the Red Weir are skilled river engineers. Russet sandstone, squared dark cedar, hammered black iron, oxblood sailcloth and honey leather. Paired offset bronze rivets across a stepped notch are their sign. Strong weighted asymmetry.',
 'B':'The Drowned Chancery, an undead order of oath archivists. Slate-blue funerary stone, blackened laminated steel, pale pewter, faded teal linen, sea-green spectral lampglass. Their sign is an open rectangular seal with three short cuts. Tall tiered vaults and solemn horizontal bands.',
 'C':'The ancient Terrace of the Rainkeepers, built by gardeners to collect mountain rain. Pale honey limestone, dark olive wood, verdigris brass, plum woven linen, translucent amber seedglass. Split almond-shaped channels conduct water; broad branching curves. Fern green shadows and golden sun.'}
ROOMS={
 'A':'An inhabited subterranean fortified spillway and mustering hall, a long irregular L-shaped hall carved into a terracotta canyon. Entry through timber-lintel passage lower left. Dry muster floor crosses diagonal through middle, open lanes. Off-axis raised rectangular command gallery at far end, visibly occupied by one armored orc commander. Flanking winch and waterwheel pit, ration alcove and carpenters benches confined to side walls. Heavy overhanging beams, wide carved stair and basalt footings, short scale figures. Torchlit amber foreground, cool daylight from water tunnel.',
 'B':'Interior of a monumental underground mortuary records hall. A dogleg stair passage enters lower left and crosses a low bridge to a broad dry nave. Sunken narrow green water channels behind parapets. Deep filing niches and side rooms of sealed ledgers, a side aisle for processions and a rectangular high bench at back right for a single undead magistrate. No central round plinth. Cool spectral aqua lights rhythmically mark the route, isolated warm wax at the writing desk. Large anchor pilasters, walls cut open to see the floor.',
 'C':'An immense partly roofed underground garden fortress inside a limestone ravine. An aqueduct passage enters from lower left, leads to a long open almond-shaped terraced cistern courtyard, dry flagstones for combat. Off-axis watch gallery above nursery steps, a single stout humanoid caretaker lord with a staff. Side channels for irrigation, seed vault niches, shaded fern beds and a short stair built into natural escarpment. Vaulted openings continue to the next chamber. Warm sun cuts across cool mossy stone. Connected to rock on all sides.'}
from art004_cast import ARMS, CULTURE, OBJECTS, PARTY, RACES, RESIDENTS, SLOTS

def studies():
    for f in FAMILIES:
        seed=75000+1000*list(FAMILIES).index(f)
        for i,(label,subject) in enumerate(OBJECTS):
            yield (f'OBJ-{f}-{i:02}',f,'object',subject+', '+CULTURE[f][i]+'. Single isolated environmental module.',(624,560),seed+i)
        for i,(name,role,desc) in enumerate(RESIDENTS[f]+PARTY):
            yield (f'CAST-{f}-{i:02}',f,'character',desc+' Culturally tailored detachable gear; entirely visible boots.',(576,800),seed+30+i,
                   f'CAST-A-{i:02}' if f!='A' and i>=5 else None,.79 if f!='A' and i>=5 else .91)
        for i,(slot,label,subject) in enumerate(SLOTS):
            yield (f'ARM-{f}-{i:02}',f,'gear',subject+'. Matching functional adventuring armor set, front three-quarter product drawing, visible fastening straps; empty interior, no body.',(592,560),seed+60+i)
        for i,(label,slot,subject) in enumerate(ARMS[f]):
            yield (f'WPN-{f}-{i:02}',f,'gear',subject+'. Isolated item, no hands or characters, entire item including both tips well inside frame.',(576,752),seed+80+i)
    for i,(_,name,_,desc) in enumerate(RACES):
        yield (f'RACE-{i}', 'A','race',desc+'. Plain sleeveless neutral linen undershirt, knee-length breeches, bare forearms, unarmed, no armor. Front view relaxed neutral A-pose, full anatomy from head to bare feet.',(576,800),79000+i)
