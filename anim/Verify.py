"""Independent EBML/container, image-hash and timeline acceptance checks; stdlib only."""
import json, pathlib, struct, hashlib
root=pathlib.Path(__file__).resolve().parent/'out'
data=(root/'startup.webm').read_bytes()
def vint(at,identity=False):
    first=data[at]; width=1
    while not first & (1 << (8-width)): width+=1
    raw=int.from_bytes(data[at:at+width],'big')
    return (raw if identity else raw & ((1<<(7*width))-1)),width
def elements(start,end):
    at=start
    while at<end:
        ident,n=vint(at,True); length,m=vint(at+n)
        body=at+n+m; stop=body+length
        assert stop<=end, 'EBML length exceeds parent'
        yield ident,body,stop
        at=stop
    assert at==end
fields={}; blocks=[]; timestamps=[]
masters={0x1a45dfa3,0x18538067,0x1549a966,0x1654ae6b,0xae,0xe0,0x1f43b675}
def walk(start,end):
    for ident,a,b in elements(start,end):
        if ident==0xe7: timestamps.append(int.from_bytes(data[a:b],'big'))
        elif ident==0xa3:
            block=data[a:b]; assert block[0]==0x81 and block[1:3]==b'\0\0'
            blocks.append(block)
        elif ident in masters: walk(a,b)
        else: fields[ident]=data[a:b]
walk(0,len(data))
assert fields[0x86]==b'V_VP9'
assert int.from_bytes(fields[0xb0],'big')==1280 and int.from_bytes(fields[0xba],'big')==720
assert int.from_bytes(fields[0x2ad7b1],'big')==1000
assert struct.unpack('>d',fields[0x4489])[0]==3050000
assert int.from_bytes(fields[0x23e383],'big')==16666667
assert len(blocks)==183 and timestamps==[round(i*1e6/60)for i in range(183)]
manifest=json.loads((root/'manifest.json').read_text())
assert manifest['pts']==timestamps and manifest['duration']==3.05
hashes=manifest['frameHashes']; assert len(hashes)==183 and len(set(hashes))>120
assert len(set(hashes[96:114]))==1,'1.60-1.90 authored pixels move'
assert len(set(hashes[179:183]))==1,'last four authored frames are not identical full frames'
assert len({hashes[i]for i in [0,18,51,96,120,182]})==6
assert hashes[51]!=hashes[50] and hashes[52]!=hashes[53]
for i in range(179,183): assert manifest['rects'][i]==[0,0,1280,720]
for name in ['0.00','0.30','0.85','1.60','2.00','3.05']:
    assert (root/('frame-'+name+'.png')).read_bytes()[:8]==b'\x89PNG\r\n\x1a\n'
report={'codec':'VP9','size':[1280,720],'fps':60,'frames':183,'duration':3.05,
        'pts_exact':True,'unique_pixel_frames':len(set(hashes)),'freeze_pixels_identical':True,
        'final_four_full':True,'video_sha256':hashlib.sha256(data).hexdigest()}
(root/'verification.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print('PASS independent WebM verification:',json.dumps(report))
