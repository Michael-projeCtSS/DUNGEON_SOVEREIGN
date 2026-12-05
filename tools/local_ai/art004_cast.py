"""Candidate people and equipment. Labels describe the design brief, not game data."""
RACES=[
 ('OR','Ork','Masywny tułów · szeroka żuchwa','a tall broad-chested olive-skinned female orc with two short lower tusks, flattened nose, strong cheekbones, a single braided black topknot, one pale eyebrow scar'),
 ('CZ','Człowiek','Smukły tułów · długie kończyny','a slender weathered adult brown-skinned human man, long narrow nose, short thick dark curly hair, pronounced laugh lines'),
 ('KR','Krasnoludka','Krótka goleń · szeroki bark','a short stout adult copper-skinned dwarf woman, heavy brow, broad nose, short powerful legs, braided auburn hair, strong hands'),
 ('ZM','Zmarły','Wąskie barki · zapadnięte policzki','a tall gaunt ash-grey returned adult man, sunken cheekbones, silver cropped hair, intact face, dark eyes and pale mineral seams on skin')]
RESIDENTS={
'A':[
('Wodza śluzy','Orczyca · dowódczyni','Orc woman captain in her fifties, barrel-chested, chipped left tusk and white temple braids, surveying the river gate with a blunt iron command baton and a map roll. Asymmetric timber-lamellar pauldrons and oxblood sash.'),
('Cieśla grobli','Ork · wartownik','Young adult stocky male orc sluice carpenter in a sleeveless work coat with one heavy river mallet hung low. Intelligent attentive face and dark short curls.'),
('Żelazna straż','Orczyca · elita','Tall mature orc woman with a square nose wearing black iron chest lamellae, thick leather gloves and a wide rectangular wooden shield with double rivets.'),
('Mierniczy nurtu','Ork · zaklinacz','Lean elderly orc surveyor, long swept gray hair, layered rust cloth, a long marked water-level staff with a single turquoise glass float.'),
('Łowczyni zalewów','Orczyca · strzelec','Lean olive orc woman scout with a heavy brow, small ivory tusks, compact crossbow and red hood folded back. Leather river boots.')],
'B':[
('Sędzia Bezsennej Izby','Zmarła · władczyni','A commanding tall undead woman magistrate, pale intact long face and sunken dark eyes, close-cropped white hair. Square black mantle over overlapping thin steel plates, a chain of rectangular seal tablets, one long ivory seal hammer. No crown, no skulls.'),
('Posłaniec rejestru','Zmarły · strażnik','Thin undead adult clerk-guard, dusty narrow face with stitched cheek, short dark coat and a plain ashwood stave, three sealed ledgers on belt.'),
('Egzekutorka pieczęci','Zmarła · elita','Heavy undead woman sentinel with a flat-topped steel helmet, layered dark armor, a tall shallow rectangular shield bearing a simple cut seal.'),
('Czytacz śladów','Zmarły · nekromanta','Elderly ash-grey revenant with hollow expressive eyes, teal ritual vestments and a rectangular slate focus tablet, a wisp of green mist above an open hand.'),
('Latarnik wałów','Zmarły · strzelec','Long-limbed undead man with an intact narrow face, deep blue hood pushed back, short slate recurve bow and a belt lantern.')],
'C':[
('Kustoszka pierwszego deszczu','Krasnoludka · władczyni','A broad sturdy elderly dwarf woman keeper, copper skin, stern warm eyes, two silver braids and a plum mantle. Tall forked brass rain gauge as ceremonial staff, layered scale tunic with almond clasps, bare face.'),
('Opiekun nasion','Człowiek · wartownik','Brown-skinned human keeper, young adult man with gentle face, green work apron, short harvesting billhook at belt, rolled seed pouch.'),
('Straż teras','Ork · elita','Broad olive orc veteran with worn tusks and short grey hair, segmented pale shell-like brass armor and an almond-shaped shield on left arm.'),
('Tkaczka rosy','Człowiek · maga','Dark-skinned human woman water scholar, fine plum stole and forked rain staff with amber lens in a brass cradle, serene face.'),
('Strażniczka sklepienia','Krasnoludka · strzelec','Short stout copper-skinned dwarf woman with a braided bun, moss padded tunic and short angular olivewood bow held away from torso.')]}
PARTY=[
 ('Brana','Orczyca · tank','Olive-skinned female orc with short lower tusks and a black topknot. Defensive broad planted stance, blunt mace and a large tall rectangular shield, exposed distinctive face.'),
 ('Oren','Człowiek · healer','Lean brown-skinned middle-aged human man, curly cropped dark hair and gentle alert face. Layered healer vestments and a walking staff topped with two small glass ampoules.'),
 ('Tessa','Krasnoludka · DPS wręcz','Short broad copper-skinned dwarf woman with auburn braids, close-fitted jack and a single short curved saber, wind-up duelist stance.'),
 ('Ivar','Zmarły · DPS dystans','Tall narrow lean ash-gray revenant male with cropped silver hair and a living focused gaze. Side-on archer stance with a single long bow.'),
 ('Rena','Człowiek · DPS magii','Tall adult human woman with black bobbed hair and amber skin. A wide mantle, layered robe, palm-sized prism focus and a violet spark above one hand.')]
OBJECTS=[
 ('Posadzka','one low flat square of worn paving seen from above at a slight angle'),
 ('Ściana','one tall solid wall bay, both side seams visible'),
 ('Narożnik','one freestanding L-shaped right-angle corner of two intersecting walls, open on one side'),
 ('Filar','one tall freestanding load-bearing square pier with broad base and corbel'),
 ('Wejście','one walk-through monumental portal with empty open passage and thick jambs'),
 ('Wrota','one closed pair of tall heavy gate leaves, hinges, large center seam and latch'),
 ('Schody','one flight of five broad stone steps, seen in three-quarter view'),
 ('Skrzynia','one practical closed storage coffer with hinged lid, reinforced corners and lock'),
 ('Światło','one freestanding lantern on a robust pedestal'),
 ('Sztandar','one hanging cloth standard and crossbar, front view, geometric insignia without lettering'),
 ('Dekoracja','one relief plaque used to mark the local civic office'),
 ('Pułapka','one floor inset mechanical fantasy trap, visually clear armed state and shallow rim'),
 ('Narzędzie','one specialized professional tool'),
 ('Stanowisko','one small practical workstation'),
 ('Zapas','one distinctive storage vessel')]
CULTURE={
 'A':['sandstone laid in broad staggered ledges','rammed ochre block with thick oak tie-beams','keyed iron timber anchors','bundled cedar, black iron collar','deep stepped gorge lintel','black iron strips on cedar','orange sandstone with black timber edges','honey leather over square cedar','warm open iron cage fire','oxblood dyed hide with two offset bronze rivets','carved stepped flood gauge','tilting sluice grate and counterweight','brass hydraulic plumb line hanging on a reel','winch drum on a carpenter bench','resin-sealed water barrel'],
 'B':['blue slate interrupted by narrow green water channels','tall archive recess in basalt','square clipped funerary masonry','tiered narrow dark stone with pewter cap','tall rectangular corbeled recess','steel-clad leaves cast with three straight cuts','blue slate with pewter coping','rectangular archival chest, three wax seals','green spectral lamp within cut steel casing','dusty teal linen, broken square seal','inscribed tally tablet with no glyph text','inset glowing green oath seal under a hinged steel grate','square seal press with a hand lever','slate copy desk with two rolled briefs','tall ceramic funerary ledger urn'],
 'C':['golden limestone, slender irrigation groove','arched tiered wall around a root niche','interlocked honey stone laced by moss','forked flowering buttress in limestone','almond arch over a split water course','olivewood shutters with brass ribs','limestone steps with a side gutter','brass-bound olivewood seed chest','amber seedglass lantern on a fork','plum linen and split almond embroidery','carved botanical survey plaque','footplate inlaid with amber irrigation valves','hand-held bronze forked rain gauge','nursery table with potting trays','glazed seed jar with a woven shoulder strap']}
SLOTS=[
 ('Head','Hełm','one detached open-face helmet'),('Shoulders','Naramienniki','a matched pair of detached curved shoulder guards'),('Chest','Napierśnik','one empty sleeveless cuirass without a mannequin'),('Hands','Rękawice','one pair of empty armored gloves'),('Wrists','Karwasze','a pair of empty forearm bracers'),('Waist','Pas','one broad belt with a single clasp'),('Legs','Nogawice','one pair of armored trousers without boots'),('Feet','Buty','a pair of sturdy boots'),('Back','Peleryna','one detached cloak shown from behind with clasp, no wearer')]
ARMS={
 'A':[('Młot rzeczny','Main Hand','a single heavy square-headed engineers war hammer, short practical grip'),('Tarcza przeprawy','Off Hand','one broad cedar shield with offset iron bands and rivets'),('Łuk straży','Main Hand','one curved laminated cedar war bow, entire bow and bowstring visible'),('Pion wodny','Off Hand','one bronze magical plumb bob focus on leather wrist loop'),('Pierścień śluzy','Biżuteria','one thick bronze signet ring with a stepped notch')],
 'B':[('Młot pieczętny','Main Hand','one tall seal hammer, rectangular steel head, wrapped hilt'),('Tarcza przysięgi','Off Hand','one layered dark steel pavise shield with a clipped square silhouette'),('Łuk grobli','Main Hand','one long ashwood recurve bow with pewter tip caps and a bowstring'),('Tablica świadków','Off Hand','one portable rectangular spectral green slate tablet in iron cradle'),('Amulet rejestru','Biżuteria','one small dark square amulet with a wax seal and chain')],
 'C':[('Kostur deszczu','Main Hand','one long forked brass staff holding a single amber lens'),('Puklerz nasion','Off Hand','one almond-shaped shield of lacquered olivewood and bronze'),('Łuk tarasowy','Main Hand','one elegant olivewood bow, bronze tip fittings and one bowstring'),('Soczewka rosy','Off Hand','one translucent amber germinating crystal set in a brass ring'),('Talizman zbiorów','Biżuteria','one plum cord necklace supporting a split almond seed pod pendant')]}
