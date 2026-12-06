"""One owner-provided front image through the existing Pixal3D workflow."""
import shutil
from uuid import uuid4
from PIL import Image,ImageDraw
from asset_factory import ROOT,COMFY,graph,input_set,request,submit,read,write,exclusive,validate
WORK=ROOT/'.local/orc-pilot'
def main():
 im=Image.open(WORK/'orc.png').convert('RGB')
 d=ImageDraw.Draw(im)
 d.rectangle((574,35,615,154),fill=im.getpixel((594,32)))
 d.rectangle((574,243,615,615),fill=im.getpixel((594,32)))
 name='DS_ORC_PILOT_'+uuid4().hex+'.png';im.save(WORK/'input.png');im.save(COMFY/'input'/name)
 run=graph('pixal3d_chest_api.json')
 input_set(run,'122','image',name);prefix='DS_factory/ORC_PILOT/'+uuid4().hex
 input_set(run,'322','filename_prefix',prefix)
 nodes={}
 for kind in {v['class_type'] for v in run.values()}:nodes.update(request('/object_info/'+kind))
 validate(run,nodes)
 with exclusive():
  files=submit(run,prefix,1800,WORK/'job.json')
 src=next(f for f in files if f.suffix=='.glb');shutil.copyfile(src,WORK/'raw.glb')
 job=read(WORK/'job.json');events=dict(job['history']['status']['messages'])
 write(WORK/'generation.json',dict(workflow='pixal3d_chest_api.json',seconds=(events['execution_success']['timestamp']-events['execution_start']['timestamp'])/1000,bytes=(WORK/'raw.glb').stat().st_size,paid_pln=0,prompt_id=job['prompt_id']))
if __name__=='__main__':main()
