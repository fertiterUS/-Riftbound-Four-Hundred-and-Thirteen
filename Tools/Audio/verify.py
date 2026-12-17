"""Verify the WAV masters and the actual concurrent cues. Run with Python, numpy, scipy, FFmpeg."""
from pathlib import Path
import hashlib, json, math, subprocess, sys, wave
import numpy as np
from scipy.signal import resample_poly
root=Path(__file__).resolve().parents[2]
doc=root/'Design/AudioV061'
ff=sys.argv[1] if len(sys.argv)>1 else 'ffmpeg'
def read(p):
    return json.loads(p.read_text(encoding='utf-8-sig'))
def db(a):
    return round(20*math.log10(max(1e-10,float(a))),2)
def peak(a):
    return np.max(np.abs(a))
def tp(a):
    return db(peak(resample_poly(a,4,1,axis=0)))
def load(p):
    with wave.open(str(p),'rb') as w:
        assert w.getsampwidth()==2
        r,n=w.getframerate(),w.getnchannels()
        a=np.frombuffer(w.readframes(w.getnframes()),'<i2').reshape(-1,n).astype('f')/32768
        return a,r,n
def meter(p):
    proc=subprocess.run([ff,'-nostdin','-v','info','-i',str(p),'-af','loudnorm=print_format=json',
                         '-f','null','-'],capture_output=True,check=True)
    msg=proc.stderr.decode(errors='replace')
    m=json.loads(msg[msg.rindex('{'):msg.rindex('}')+1])
    return float(m['input_i']),float(m['input_tp'])
masters=read(doc/'masters.json')
sources=read(doc/'sources.json')
cases=read(doc/'cases.json')
assert len(masters)==36 and len(sources)==40
for s in sources:
    assert s['license']=='CC0 1.0'
    assert set(s['uses'])=={k for k,v in masters.items() if s['id'] in v['sources']}
assert set(s['id'] for s in sources)=={i for v in masters.values() for i in v['sources']}
report={'masters':{},'mix':{}}
cache={}
for k,v in masters.items():
    p=root/v['file']
    assert hashlib.sha256(p.read_bytes()).hexdigest()==v['sha256']!=v['previous']
    a,r,n=load(p)
    assert (r,n)==(v['rate'],v['channels']) and abs(len(a)/r-v['duration'])<1/r
    item=dict(seconds=v['duration'],peak_dBFS=db(peak(a)))
    if n==2:
        i,pk=meter(p)
        item.update(LUFS=i,dBTP=pk)
        assert abs(i-v['target'])<=.35 and pk<-3.5,(k,i,pk)
        step=peak(a[-1]-a[0])
        nearby=max(peak(np.diff(a[-r:],axis=0)),peak(np.diff(a[:r],axis=0)))
        item.update(wrapStep_dBFS=db(step),maxNearbyStep_dBFS=db(nearby))
        assert step<=nearby and step<.015,(k,step)
    else:
        item['dBTP']=tp(a)
        assert item['dBTP']<-5 and abs(item['peak_dBFS']-v['target'])<.1
        assert peak(a[[0,-1]])==0
    if k=='sfx_lock_iron':
        values=[round(float(peak(a[round(r*t):round(r*(t+d))])),6) for t,d in [(0,.09),(.31,.09),(.80,.09),(.63,.14)]]
        assert min(values[:3])>.04 and values[-1]<.001 and len(a)==r*1.50
        item['knock_windows']=values
    report['masters'][k]=item
    if n==1 or k.startswith('amb_'):
        cache[k]=resample_poly(a[:r*6],48000//math.gcd(r,48000),r//math.gcd(r,48000),axis=0)
for name,case in cases.items():
    pair=[]
    for mode in (1,0):
        mix=np.zeros((6*48000,2),'f')
        for key,ms in zip(case['clips'],case['ms']):
            i=ms*48
            clip=cache[key][:len(mix)-i]
            mix[i:i+len(clip)]+=clip*(1 if mode else (.52 if key.startswith('amb_') else .64))
        pair.append(tp(mix))
    assert pair[0]<-1,(name,pair)
    report['mix'][name]=dict(full_dBTP=pair[0],default_dBTP=pair[1])
(doc/'levels.json').write_text(json.dumps(report,ensure_ascii=False,indent=2)+'\n',encoding='utf8',newline='\n')
print('PASS: 36 masters, 40 source links, 11 loop boundaries, knock windows and',len(cases),'mixes')
print(report['mix'])
