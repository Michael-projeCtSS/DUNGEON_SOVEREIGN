"""Finish two flat illustrations with a silhouette matte and an extended staff shaft."""
from PIL import Image,ImageDraw,ImageFilter,ImageOps
from art004_factory import TAKES,image,write,digest
def save(out,key,parent,note):
    dest=TAKES/(key+'.png');out.save(dest)
    write(dest.with_suffix('.json'),dict(cell=key,kind='finishing',refs=[parent],method=note,size=list(out.size),source_sha256=digest(dest)))
def archer():
    key='CAST-C-04';im=image(TAKES/(key+'.png'));mask=Image.new('L',(288,400));d=ImageDraw.Draw(mask)
    pts=[(91,70),(100,63),(111,64),(117,57),(132,53),(147,57),(159,64),(161,72),(155,77),(158,83),(153,88),(156,91),(149,101),(146,108),(139,110),(145,122),(151,129),(157,142),(151,155),(151,181),(144,199),(153,215),(161,247),(167,264),(153,274),(147,283),(145,313),(151,326),(151,343),(161,357),(168,361),(168,370),(162,374),(138,373),(132,367),(130,347),(125,334),(124,316),(124,289),(113,288),(108,307),(106,325),(102,341),(104,365),(96,371),(72,375),(67,370),(70,362),(80,353),(83,333),(77,330),(81,317),(88,310),(89,290),(69,291),(64,281),(64,256),(54,270),(47,269),(49,261),(64,239),(74,216),(71,200),(61,190),(60,179),(65,166),(73,151),(69,146),(77,132),(91,122),(104,117),(106,99),(99,89),(96,87),(92,80)]
    d.polygon(pts,fill=255)
    d.line([(41,48),(42,71),(47,102),(58,135),(74,168),(91,199),(107,217),(127,232),(153,242),(179,248),(199,254)],fill=255,width=6)
    d.line([(43,57),(92,131),(146,209),(199,253)],fill=255,width=1)
    mask=mask.resize(im.size,Image.Resampling.LANCZOS).filter(ImageFilter.GaussianBlur(.7))
    out=Image.new('RGB',im.size,'#d7cdbb');out.paste(im,(0,0),mask)
    save(out,'CUT-'+key,key,'Izolacja figury z rzeczywistego szkicu na neutralnym tle. Obrys ręczny, zachowany rysunek łuku.')
def staff():
    key='FIX-WPN-C-00';im=image(TAKES/(key+'.png'))
    w,h=im.size;extra=530
    out=Image.new('RGB',(w,h+extra))
    out.paste(im)
    last=im.crop((0,h-2,w,h-1))
    left,right=int(w*.23),int(w*.82)
    a,b=last.getpixel((left,0)),last.getpixel((right,0))
    for x in range(left,right):
        blend=(x-left)/(right-left)
        last.putpixel((x,0),tuple(round(v*(1-blend)+z*blend) for v,z in zip(a,b)))
    last=last.resize((w,extra))
    out.paste(last,(0,h))
    # Sample the original shaft at the lower edge and finish the heel in aged brass.
    center=round(w*.505);d=ImageDraw.Draw(out)
    d.polygon([(center-11,h-1),(center+10,h-1),(center+6,h+extra-60),(center-6,h+extra-60)],fill='#433926')
    d.line((center-6,h,center-4,h+extra-64),fill='#9d8353',width=3)
    d.line((center+6,h,center+4,h+extra-64),fill='#2b3629',width=3)
    d.rounded_rectangle((center-9,h+extra-96,center+9,h+extra-48),radius=6,fill='#867047',outline='#443e2b',width=3)
    d.line((center-6,h+extra-88,center+6,h+extra-88),fill='#d5b97e',width=3)
    pic=ImageOps.contain(out,(552,726),Image.Resampling.LANCZOS)
    sheet=Image.new('RGB',(576,752),'#e1d3bb');sheet.paste(pic,((576-pic.width)//2,(752-pic.height)//2))
    save(sheet,'LONG-WPN-C-00',key,'Malarskie przedłużenie drzewca i dolne okucie, aby pokazać pełną długość kostura.')
if __name__=='__main__':archer();staff()
