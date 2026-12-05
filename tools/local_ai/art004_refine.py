"""Targeted alternate sketches after inspecting the first contact sheets."""
from art004_factory import generate,exclusive
from art004_cast import RESIDENTS,PARTY
METAL={'A':'Black hammered iron, brick red leather, two offset brass rivets, angular cut edges.',
       'B':'Dark blue-black steel with pale pewter stepped rims, worn sea-green linen and a small broken-square seal.',
       'C':'Aged verdigris brass, olive leather, plum linen, engraved split almond ornament.'}
RETRY={
 'A':{2:'Isometric close product study of a solid L-shaped masonry corner block made from TWO perpendicular wings meeting at 90 degrees. Both arms are solid continuous walls of thick red sandstone blocks with timber ties, no arches, holes or doorways.',
      3:'One monumental square bundled timber pier. Single central load-bearing column, heavy iron collar and broad red sandstone capital.',
      11:'An isolated square horizontal FLOOR TRAP TILE lying flat on the ground, shallow rusted iron hinged pressure grate with an exposed bronze counterweight. Top-down three-quarter view.'},
 'B':{1:'One isolated thick narrow structural wall panel of blue slate, blind recessed rectangular archive shelves with rolled ledgers. Whole top, bottom and side edges visible. Isometric product illustration.',
      4:'One freestanding walk-through pointed arch of dark slate blocks. Empty blue-grey background clearly visible through the central opening. Isolated architectural prop.',
      10:'A single flat hand-sized carved slate rectangular plaque on soft cloth. It bears an open square embossed stamp with three cuts, pewter edge. Macro prop sketch.',
      11:'One horizontal square floor mechanism lying flat, oblique overhead view. A black iron pressure grate over a luminous green glass plate with three cuts. Thin tile, no walls.',
      12:'One antique hand-operated stamping press, the size of a coffee pot, long articulated steel lever above a square seal die, a stack of wax discs. Small portable tool, three-quarter tabletop product study.',
      13:'One compact writing desk, four legs and slate tabletop, brass inkwell, open ledger and a small stool. Entire freestanding furniture alone in an empty studio.'},
 'C':{2:'An isolated solid L-shaped right-angle corner of TWO thick perpendicular honey limestone walls. Oblique view of the inside corner, carved channels and a tiny fern. No openings.',
      11:'One horizontal floor trap tile lying flat, amber pressure lens between two curving bronze water valves. Close top-down product view of a single low tile.',
      12:'One portable hand held brass rain gauge. Forked measuring rod with a small suspended glass vial. Isolated scientific instrument with no furniture or scenery.'}}
PIECES={
 0:'One EMPTY open-face helmet ONLY, like a museum object on a shelf. Hollow dome, cheeks and a visible dark neck opening; ends immediately below the jaw. Side three-quarter closeup.',
 1:'One single detached curved PAULDRON on a table, like a small asymmetrical domed shell with two straps hanging beneath its hollow underside. Three overlapping plates. No torso or mannequin.',
 5:'One thick leather BELT fastened in an oval loop lying on a tabletop. Large patterned metal buckle front and center, loose tail, stitching and punched holes. Closeup still life, no wearer.',
 6:'One pair of loose empty armored trousers laid out flat like a tailor catalog. Single waistband, two separate long leg openings, strapped knee plates. Only the garment.',
 8:'One cloak alone hanging by a metal brooch on a small wooden peg. Rear view, draped fabric silhouette, empty shoulder opening, no person, head, legs or mannequin.'}
ORCS=[
 'Mighty elder female ORC ruler. Huge olive-green broad orc face, low brow, two ivory tusks projecting from lower lip, heavy jaw and long pointed ears. Grey temple braids, rugged river engineer commander, russet sleeveless lamellar armor and rolled map. Thick muscular green arms and dark haired scalp. Full body adult woman, boots visible.',
 'Muscular green-skinned male ORC carpenter with broad heavy jaw, two large visible upward ivory tusks, wide flattened nose, dark hair. Large hands holding a wooden mallet, bare muscular arms, simple rust leather work apron. Full body.',
 'Muscular moss-green female ORC sentinel, prominent visible ivory tusks rising over lip, squared orc skull, black braids, thick powerful stance. Black lamellar armor and one tall timber shield at her side. Exposed green face.',
 'Elder green-skinned ORC hydromancer with pointed ears, heavy brow and clear ivory tusks. Grey braid, bare muscular green forearms, long graduated staff carrying a blue glass float. Burnt umber and red robes.',
 'Olive green female orc scout, two short ivory tusks, intelligent copper eyes and red folded cowl. Leather brigandine, single compact wooden crossbow. Mobile full-length stance.',
 'A massively built green-skinned female ORC shieldbearer, tusked orc jaw and short black topknot, one pale eyebrow scar. Square planted stance, thick forearms, a dark forged tall shield at her LEFT side and plain short mace in her right hand. Richly painted full body including feet.']
def corrections():
    RETRY['C'].update({
     0:'A single flat honey limestone floor tile, laying loose on plain beige paper, view from above at a slight angle. Almond relief water groove in its face. Entire tile alone.',
     1:'One solid standing wall segment. Monumental honey limestone masonry with two blind arched recesses and a slender long carved drainage groove. Both ends visible. Isolated freestanding modular prop, blank ground.',
     3:'One independent tapered fork-shaped carved limestone pillar. From square foot up to a split capital shaped like opening leaves. Solitary architectural specimen, cut out on blank parchment.',
     4:'One freestanding stone archway only, open space through the middle, honey limestone ogee arch gently branching into paired almond moldings. Isometric object illustration.',
     5:'One PAIR of closed olivewood gate leaves upright on a neutral studio floor, no supporting wall. Narrow metal braces with an almond motif, bronze hinges.',
     6:'One low freestanding block of six honey limestone steps with a water runnel on the left. Isometric view isolated on plain neutral ground.',
     7:'Treasure chest, one closed OLIVE WOOD SEED COFFER, brass rib reinforcements, curved lid and almond-shaped clasp, viewed three quarters. Single isolated portable box.',
     8:'One free-standing amber glass oil lantern cradled in forked bronze arms, resting on a low stone foot. Entire object in isolation.',
     9:'One plum linen hanging wall banner with a simple split seed motif. Entire isolated cloth and a short olivewood crossbar, front view.',
     10:'A single flat rectangular botanical stone relief plaque, carved stylized seed and two leaves, mellow honey limestone on plain neutral ground.',
     13:'A single miniature nursery workbench alone on plain ground; four olivewood legs, brass rim, two ceramic pots and a seed tray on the tabletop. Three-quarter furniture illustration.',
     14:'One closed glazed olive-green ceramic seed jar, tied linen cover and two carrying handles, a split brass almond seal. Entire vessel isolated.'})
    for fam,table in RETRY.items():
        for i,desc in table.items():yield f'OBJ-{fam}-{i:02}',fam,'object',desc+' '+METAL[fam],(624,560)
    for fam in 'ABC':
        for i,desc in PIECES.items():yield f'ARM-{fam}-{i:02}',fam,'gear',desc+' '+METAL[fam],(624,560)
        yield f'ARM-{fam}-02',fam,'gear','A single empty sleeveless BREASTPLATE. Isolated torso shell with empty neck and armholes, leather side closures, no pauldrons or belt. Collectible equipment still life. '+METAL[fam],(624,560)
        yield f'ARM-{fam}-04',fam,'gear','One detached hollow vambrace alone on pale cloth. Short open-ended forearm tube, leather lacing down its side, no fingers, glove or hand inside. '+METAL[fam],(624,560)
    for i,desc in enumerate(ORCS):
        yield f'CAST-A-{i:02}','A','character',desc,(640,864)
    yield 'ARM-C-03','C','gear','A single empty plum leather gauntlet with articulated fingers, hammered bronze knuckle plates and almond-shaped cuff closure. Isolated hand-shaped garment laid flat.',(624,560)
    yield 'ARM-C-07','C','gear','A matched pair of olive leather high boots, brass toe caps and plum side laces. Only footwear on neutral paper, no legs inside.',(624,560)
    from art004_cast import ARMS
    for i,(_,_,desc) in enumerate(ARMS['C']):
        yield f'WPN-C-{i:02}','C','gear',desc+'. Isolated single item on parchment. '+METAL['C'],(576,752)
    for f in 'BC':
        yield f'CAST-{f}-05',f,'character',ORCS[5]+' '+METAL[f],(640,864)
    for f in 'ABC':
        yield f'CAST-{f}-07',f,'character','A short powerfully built adult DWARF swordswoman with a very broad copper-colored face, stout barrel chest, short thick bowed legs, wide hands, heavy auburn braided hair. Single curved saber in one hand, full figure. '+METAL[f],(640,864)
    yield 'CAST-B-00','B','character','Sovereign undead female magistrate of a medieval afterlife archive. Imposing broad ceremonial pauldrons layered in black steel, chain of three bronze seal tablets across breast, tall square scepter hammer; pale revenant face with hollow cheeks and long silver braid, strong stern gaze. Sweeping teal court mantle on a full-length standing figure. No helmet.',(640,864)
    for i,(_,_,desc) in enumerate(RESIDENTS['C']):
        yield f'CAST-C-{i:02}','C','character',desc+' Standalone whole adult figure, plain parchment ground. '+METAL['C'],(640,864)
    yield 'WPN-A-00','A','gear','Single compact angular iron warhammer laid diagonally, solid transverse hammer head with a broad striking face fixed at right angles to a long wooden haft wrapped in leather, opposite end plain wood grip. Two offset bronze rivets.',(576,752)
    for f,subject in zip('ABC',['golden copper and petrol blue waterglass inlay etched with stepped calibration grooves','translucent pale green spectral glass with three rectangular grooves and a blue-black rim','luminous honey amber with two curving almond-shaped veins held by verdigris brass']):
        yield 'MAGIC-'+f,f,'swatch','Extreme closeup square material study completely filled by '+subject+'. Handpainted fantasy surface with visible mineral depth and subtle luminous edges.',(560,480)
def main():
    with exclusive():
        for n,(key,f,k,desc,size) in enumerate(corrections()):
            anchor='FIX-CAST-A-05' if key in ['CAST-B-05','CAST-C-05'] else None
            generate('FIX-'+key,f,k,desc,size,80601+n,anchor,.81 if anchor else .91,True)
if __name__=='__main__':main()
