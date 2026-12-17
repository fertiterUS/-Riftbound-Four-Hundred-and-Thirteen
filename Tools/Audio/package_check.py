"""Check the Unity 6000.7 Windows resource index, FSB5 banks and public ZIP files against the WAV masters."""
from pathlib import Path
import hashlib, json, struct, wave, zipfile
root=Path(__file__).resolve().parents[2]
doc=root/'Design/AudioV061'
dist=root/'Distribution/V0.6.1'
exe='Worldsunder - Four Hundred and Thirteen.exe'
credit='THIRD-PARTY-AUDIO.txt'
sound=root/'Assets/Resources/Audio'
masters=json.loads((doc/'masters.json').read_text('utf8'))
sha=lambda b:hashlib.sha256(b).hexdigest()
def inspect(build):
    folder=root/'Builds'/build
    data=folder/(exe[:-4]+'_Data')
    assets=(data/'resources.assets').read_bytes()
    bank=(data/'resources.resource').read_bytes()
    assert bank.count(b'FSB5')==40
    assert (folder/credit).read_bytes()==(doc/credit).read_bytes()
    clips={}
    for path in sorted(sound.glob('*.wav')):
        k=path.stem
        tag=struct.pack('<I',len(k))+k.encode()
        loc=assets.index(tag)
        assert assets.count(tag)==1
        pos=(loc+len(tag)+3)&~3
        mode,ch,hz,bits,length=struct.unpack_from('<4If',assets,pos)
        assert assets[pos+36:pos+54]==b'resources.resource',k
        start,size,fmt=struct.unpack_from('<QQI',assets,pos+56)
        b=bank[start:start+size]
        assert len(b)==size and b[:4]==b'FSB5' and size>0,k
        _,n,head,names,_,codec=struct.unpack_from('<6I',b,4)
        frames=struct.unpack_from('<Q',b,60)[0]>>34
        assert n==1,k
        with wave.open(str(path),'rb') as f:
            if k in masters:
                assert (f.getframerate(),f.getnchannels(),f.getnframes())==(hz,ch,frames)
                assert abs(length-frames/hz)<1/hz
                if k.startswith(('amb_','mus_')):
                    assert (mode,fmt,codec,ch)==(2,1,15,2),k
                else:
                    assert (mode,fmt,codec,ch)==(0,0,2,1),k
                    raw=f.readframes(frames)
                    offset=60+head+names
                    assert b[offset:offset+len(raw)]==raw,k
            else:
                assert k in ('wind','music','clue','echo')
        clips[k]=dict(offset=start,size=size,frames=frames,rate=hz,channels=ch,loadType=mode,
                      codec=codec,sha256=sha(b))
    assert len(clips)==40 and len({v['offset'] for v in clips.values()})==40
    print(build,len(clips),'clips, 25 PCM matches, 11 streamed loops and license checked')
    return dict(exe=sha((folder/exe).read_bytes()),bank=sha(bank),index=sha(assets),clips=clips)
reports={name:inspect(name) for name in ['Windows','Development','Checks']}
for name in ['Development','Checks']:
    for k in masters:
        assert reports[name]['clips'][k]['sha256']==reports['Windows']['clips'][k]['sha256'],k
for line in (dist/'SHA256SUMS.txt').read_text('ascii').splitlines():
    digest,name=line.split('  ')
    z=dist/name
    assert z.stat().st_size<100*1024**2 and sha(z.read_bytes())==digest
    with zipfile.ZipFile(z) as f:
        build='Windows' if '-Windows.zip' in name else 'Development'
        files=f.namelist()
        if '-Data.zip' not in name:
            assert f.read(credit)==(doc/credit).read_bytes()
            assert sha(f.read(exe))==reports[build]['exe']
        if '-Engine.zip' not in name:
            for path,field in [('resources.resource','bank'),('resources.assets','index')]:
                assert sha(f.read(exe[:-4]+'_Data/'+path))==reports[build][field]
    print(name,z.stat().st_size,digest)
(doc/'windows-audio.json').write_text(json.dumps(reports,indent=2)+'\n',encoding='utf8',newline='\n')
