"""Light the dry nave using the river opening as the main cool light source."""
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageOps
from art004_factory import TAKES, digest, image, write

def grade_nave():
    source = TAKES / 'FINAL-ROOM-B.png'
    floor = image(source)
    flooded = image(TAKES / 'PAINT-ROOM-B.png')
    mask = ImageChops.difference(flooded, floor).convert('L').point(lambda v: min(255, v * 20))
    mask = mask.filter(ImageFilter.MedianFilter(3)).filter(ImageFilter.GaussianBlur(2))
    stone = ImageOps.colorize(ImageOps.grayscale(floor), black='#071526', mid='#344e60', white='#9db9c4', midpoint=110)
    beam = Image.new('L', floor.size)
    w, h = floor.size
    points = [(.48,.47),(.58,.42),(.76,.98),(.70,1),(.48,.66)]
    ImageDraw.Draw(beam).polygon([(round(x*w),round(y*h)) for x,y in points], fill=80)
    beam = beam.filter(ImageFilter.GaussianBlur(w*.035))
    lit = Image.composite(ImageOps.colorize(ImageOps.grayscale(floor),'#1e3447','#c7dce0'), stone, beam)
    key = 'LIT-ROOM-B'
    target = TAKES / (key+'.png')
    Image.composite(lit, floor, mask).save(target)
    write(target.with_suffix('.json'), dict(cell=key,kind='finishing',refs=['FINAL-ROOM-B','PAINT-ROOM-B'],method='Chłodna gradacja suchej posadzki i snop światła od otworu kanału.',size=list(floor.size),source_sha256=digest(target)))

if __name__ == '__main__':
    grade_nave()
