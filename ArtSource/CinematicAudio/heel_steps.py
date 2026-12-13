"""Generate two isolated boot strikes, retaining original files. Pass the private key file as argv[1]."""
from generate_elevenlabs import request, export
from pathlib import Path
import json, re, sys
root=Path(__file__).resolve().parent
key,=set(re.findall(r'(?<![\w-])sk_[A-Za-z0-9]{28,}(?![\w-])',Path(sys.argv[1]).read_text()))
def counter():
    try:return json.loads(request(key,'/v1/user/subscription')[0])['character_count']
    except Exception:return None
receipt={'before':counter(),'results':[]}
for side,quality in [('Left','A crisp heel strike followed immediately by a muted toe tap'),('Right','Slightly softer heel click and a subtle leather scuff')]:
    prompt=f'One single isolated footfall, black leather heeled ankle boot on hard vinyl floor inside an empty metal metro train. {quality}. Close dry foley with very short hollow resonance. Starts immediately. One step only, silence after, no other sounds.'
    result=export(key,root,'Heel'+side,'/v1/sound-generation?output_format=mp3_44100_96',dict(text=prompt,duration_seconds=.65,prompt_influence=.5,loop=False))
    receipt['results'].append(result)
    if result['status'].startswith('HTTP'):break
receipt['after']=counter()
(root/'heel-receipt.json').write_text(json.dumps(receipt,indent=2)+'\n')
print(receipt)
