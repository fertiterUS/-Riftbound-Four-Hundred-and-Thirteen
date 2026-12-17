"""Render the Evan audio edition from the specifically credited CC0 recordings.
Requires numpy, scipy and FFmpeg. Output is a staging directory outside Unity.
Usage: python render.py <directory of ID.mp3 files> <new output directory> <ffmpeg.exe>
"""
import sys, math, io, json, wave, subprocess, re
from pathlib import Path
from functools import lru_cache
import numpy as np
from scipy import signal, ndimage
source,out,ff=Path(sys.argv[1]),Path(sys.argv[2]),sys.argv[3]
out.mkdir(parents=True,exist_ok=True)
log={}
used=[]
rate=48000

@lru_cache(maxsize=5)
def decode(id,rate,stereo):
    cmd=[ff,'-nostdin','-v','error','-i',str(source/(str(id)+'.mp3')),'-ac',str(2 if stereo else 1),'-ar',str(rate),'-f','f32le','pipe:1']
    b=subprocess.run(cmd,capture_output=True,check=True).stdout
    a=np.frombuffer(b,np.float32)
    return a.reshape(-1,2) if stereo else a

def sec(t):
    return int(round(t*rate))

def amp(db):
    return 10**(db/20)
def peak(x):
    return float(np.max(abs(x)))
def gain(x,level=0):
    return x*(amp(level)/max(peak(x),1.e-7))
def fade(x,up=.002,down=.025):
    y=x.copy()
    for n,view in [(min(len(y),sec(up)),y),(min(len(y),sec(down)),y[::-1])]:
        if n:
            f=np.sin(np.linspace(0,math.pi/2,n,dtype='f'))**2
            view[:n]*=f if y.ndim==1 else f[:,None]
    return y
def band(x,lo=65,hi=13500):
    for mode,hz in [('highpass',lo),('lowpass',hi)]:
        if 0<hz<rate*.48:
            x=signal.sosfilt(signal.butter(3,hz,mode,fs=rate,output='sos'),x,axis=0).astype('f')
    return x
def cut(id,t,d,speed=1.,lo=65,hi=13500,up=.002,down=.028,st=False):
    data=decode(id,rate,st)
    x=data[sec(t):sec(t+d)]
    if len(x)<max(40,sec(d-.05)):raise ValueError((id,t,d,len(data)/rate))
    used.append(dict(id=str(id),start=t,duration=round(len(x)/rate,5),speed=round(speed,6),hp=lo,lp=hi))
    if abs(speed-1)>.00001:
        n=int(round(speed*1000))
        x=signal.resample_poly(x,1000,n,axis=0)
    x=band(x,lo,hi)
    return fade(x,up,down)
def layer(master,item,t=0,level=0):
    start=sec(t)
    assert 0<=start<len(master)
    n=min(len(item),len(master)-start)
    x=gain(item,level)
    if n<len(item):x=fade(x[:n],0,.025)
    master[start:start+n]+=x
def write(id,x,level,details):
    state=wave.open(str(out/(id+'.wav')),'wb')
    state.setparams((x.ndim,2,rate,len(x),'NONE',''))
    state.writeframes(np.rint(np.clip(x,-.9999,.9999)*32767).astype('<i2').tobytes())
    state.close()
    log[id]={'duration':round(len(x)/rate,5),'rate':rate,'channels':x.ndim,'target':level,'details':details,'edits':used.copy()}
    print(id,len(x)/rate,round(20*np.log10(peak(x)),2),flush=True)
    used.clear()
def shot(id,size,db,layers,details='',reflections=.065):
    x=np.zeros(sec(size),np.float32)
    for t,level,part in layers:
        layer(x,part,t,level)
    dry=x.copy()
    for delay,amount in [(.017,.61),(.031,.93),(.047,-.64),(.069,.47),(.113,-.22)]:
        n=sec(delay)
        if n<len(x):
            x[n:]+=reflections*amount*dry[:-n]
    x=fade(np.tanh(gain(x)*1.25),.001,.021)
    if id=='sfx_lock_iron':
        # Also fade out the room reflections before the intentional silent beat.
        x[:sec(.626)]=fade(x[:sec(.626)],0,.079)
        x[sec(.626):sec(.79)]=0
    write(id,gain(x,db),db,details)
def foley():
    global rate
    rate=48000
    p=cut
    # The 1.50-second asset bypasses the old 1.32-second placeholder's delay pass.
    shot('sfx_lock_iron',1.5,-8,[
        (0,-1.8,p(386130,0,.189,.745,78,3070,.001,.076)),
        (.308,-2.7,p(321889,5.217,.183,.70,86,2790,.003,.076)),
        (.797,0,p(386130,0,.418,.66,72,5400,.001,.21)),
        (.812,-9,p(321889,18.166,.275,.835,114,6800,.002,.13))],
        '三次铁件实击，末击叠加短颤音，静段置于第二和第三击之间',.16)
    shot('sfx_gate_temp',2.04,-10,[
        (0,-4,p(410560,.039,1.20,.82,60,5750,.028,.11)),
        (1.288,0,p(167917,.492,.486,.66,46,2550,.06,.205)),
        (1.352,-5,p(410560,2.48,.366,.63,48,1110,.014,.24))],
        '链条收紧后落座',.15)
    shot('sfx_distant_impact',.93,-13,[
        (.01,0,p(857862,.706,.414,.684,43,1460,.016,.21)),
        (.366,-2.8,p(857862,11.493,.268,.636,45,1210,.012,.164))],
        '木梁落地两次，第二次弱约三分贝',.32)
    shot('sfx_lamp_light',.674,-16,[
        (0,-5,p(365037,.081,.082,.83,360,6200,.007,.06)),
        (.03,0,p(365037,.379,.657,1.042,210,10400,.028,.19))],'火苗擦过灯芯，略去火柴盒声')
    shot('sfx_run',1.16,-12,[(0,0,p(273117,7.742,1.071,.948,74,5770,.072,.12))],'靴底石上奔跑，早段压低',.13)
    shot('sfx_bell_short',1.14,-12,[(.079,0,p(648960,0,.737,.733,260,7200,.002,.19))],'钟体移低，给第一步留空',.15)
    shot('sfx_wax',.375,-14,[(.012,-3,p(759526,.903,.257,.88,102,7500,.015,.095)),(0,0,p(342546,4.049,.234,1.11,310,7400,.006,.075))],'碎裂和印面脱离的复合拟音')
    shot('sfx_paper',.552,-17,[(.039,0,p(550862,6.864,.512,1.015,230,8800,.043,.086))],'纸页平移，起音给同帧事件让位')
    shot('click',.089,-18,[(0,0,p(831981,2.806,.09,1.147,210,7250,.003,.027))],'指尖短触',.019)
    shot('page',.545,-16,[(.014,0,p(749880,.02,.577,1.1,217,11400,.026,.062))],'单页翻落')
    shot('sfx_cup',.327,-14,[(0,0,p(839346,1.124,.247,.89,115,6910,.004,.119))],'杯底接木')
    shot('sfx_wood_tags',.663,-13,[(0,0,p(245919,.035,.55,.88,148,7900,.005,.096))],'薄木片散落')
    shot('sfx_drawer',.937,-13,[(0,0,p(383157,.477,1.174,1.258,69,5520,.057,.116))],'抽屉短行程')
    shot('sfx_stamp',.377,-12,[(.003,0,p(362622,.02,.28,.775,62,3960,.004,.089))],'截下印章第一下接触')
    shot('sfx_chair',.873,-14,[(0,0,p(784217,1.391,.769,.906,102,4730,.066,.103))],'木椅脚短拖')
    shot('sfx_ledger',.779,-14,[(0,0,p(478743,.21,.497,.914,77,5280,.021,.108)),(.218,-5.2,p(478743,4.089,.498,.914,202,7350,.056,.148))],'书封与厚页两个动作')
    shot('sfx_wet_boot',1.22,-13,[(0,0,p(376809,29.676,1.176,.972,91,6430,.109,.147))],'雨靴踏过湿地')
    shot('sfx_key',.824,-14,[(0,0,p(574101,2.579,.609,.772,190,9670,.044,.128))],'旧钥匙近景')
    shot('sfx_key_far',.86,-20,[(0,0,p(574101,8.173,.653,.834,168,3750,.09,.15))],'另取同串钥匙，减少直达高频',.255)
    shot('sfx_glove',.607,-17,[(0,0,p(704770,.402,.523,.891,125,8010,.064,.106)),(.192,-9,p(567861,1.95,.266,.80,100,2690,.008,.073))],'皮革与木面')
    shot('sfx_helmet',.767,-13,[(0,0,p(634135,4.95,.454,.686,68,5530,.009,.249)),(.028,-5,p(567861,.381,.255,.741,59,2900,.002,.088))],'空腔钝放与木面',.13)
    shot('sfx_cloth',.721,-17,[(0,0,p(481075,17.979,.672,.956,125,6840,.07,.145))],'布料折擦')
    shot('sfx_string',.715,-15,[(0,0,p(137711,3.69,.638,.91,170,7700,.04,.103))],'束绳抽紧')
    shot('sfx_envelope',.756,-17,[(.081,0,p(468035,110.57,.654,.99,249,7540,.058,.113))],'纸页进入袋内，给印声留空间')
    shot('sfx_chair_steady',.458,-16,[(0,0,p(465687,3.07,.387,.915,92,4300,.028,.097)),(.038,-2,p(567861,3.6,.251,.85,93,3280,.005,.092))],'稳固短触，无拉椅长鸣')
    (out/'foley.json').write_text(json.dumps(log,ensure_ascii=False,indent=2),encoding='utf8')


def circle(dest,x,t):
    start=sec(t)%len(dest)
    n=min(len(dest)-start,len(x))
    dest[start:start+n]+=x[:n]
    if len(x)>n:dest[:len(x)-n]+=x[n:]
def spread(a,p):
    return a[:,None]*np.array([np.sqrt(1-p),np.sqrt(1+p)],dtype='f')
def norm(a,db):
    return a*(amp(db)/max(np.sqrt(np.mean(a*a)),1.e-7))
def bed(id,offset,length,lo,hi,join=5):
    a=cut(id,offset,length+join,1.,lo,hi,0.,0.,True)
    n=sec(join)
    f=np.linspace(0,np.pi/2,n,dtype='f')[:,None]
    a[:n]=a[:n]*np.sin(f)+a[-n:]*np.cos(f)
    return norm(a[:-n],-22)
def loudness(a):
    cmd=[ff,'-nostdin','-v','info','-f','f32le','-ar',str(rate),'-ac','2','-i','pipe:0','-af','loudnorm=print_format=json','-f','null','-']
    b=subprocess.run(cmd,input=a.astype('<f4').tobytes(),capture_output=True,check=True).stderr.decode(errors='replace')
    x=json.loads(b[b.rindex('{'):b.rindex('}')+1])
    return float(x['input_i']),float(x['input_tp'])
def master(id,a,db,note):
    i,tp=loudness(a)
    if tp-i+db>-5:
        a=np.tanh(gain(a,5))
        i,tp=loudness(a)
    a*=amp(min(db-i,-4-tp))
    write(id,a,db,note)
def ambiences():
    global rate
    rate=32000
    room=lambda t:bed(744447,t,80,61,5800)
    master('amb_room',room(2),-37,'木屋气息，五秒等功率交叠')
    master('amb_wind',bed(557380,7,92,61,3370),-34,'关窗听风，截去低频震动与高啸')
    master('amb_rain',np.tanh(bed(845591,137,128,86,6380,7)*3.2),-32,'檐雨，七秒衔接，刻意不加雷声')
    a=room(8)
    for i,(t,d) in enumerate([(5.7,-5),(6.56,-6),(15.3,-7),(31.4,-7),(32.92,-4),(44.9,-6),(53.2,-6),(54.34,-7),(71.9,-5)]):
        x=cut(540139,[.239,.928,1.514,2.094,2.651,3.20][i%6],.372,[.86,.756,.809,.776][i%4],148,1420,.006,.176)
        for dt,j in [(0,0),(.043,-8),(.125,-14),(.168,-17),(.226,-21)]:
            circle(a,spread(gain(x,d+j),.21 if j==0 else -.22),t+dt)
    master('amb_hammer_distant',a,-35,'木料远响，隔墙短反射，单击与双击相间')
    def murmurs(t,n,hi):
        a=bed(766658,t,n,182,hi,6)
        b=bed(766658,t+36,n,158,hi-124,5)
        return norm(a+.87*b[::-1,::-1],-22)
    a=murmurs(2,72,1490)
    for i,(t,s) in enumerate([(1,.92),(14,.82),(26,.979),(41,.85),(54,.91),(66,.956)]):
        x=cut(867051,2+i*.51,12.12,s,186,1220,2.84,3.62,True)
        circle(a,norm(x[::-1] if i%2 else x,-26),t)
    for i,t in enumerate([1,3.4,8.63,17.6,26.8,29.24,34,46.2,48.5,55,59.7,68]):
        x=cut(521590,.025+(i%3)*.565,2.19,[.875,.965,1.067,.803,.886][i%5],69,2180,.19,.53)
        circle(a,spread(gain(x,-12-(i*3)%7),(-1)**i*.34),t)
    master('amb_crowd',a,-30,'两层人群与稀疏靴步，去除清晰语音频段')
    for ident,offset,vol,db in [('amb_crowd_fade',9,-4.5,-34),('amb_room_after_crowd',1,-13,-36)]:
        a=room(offset)
        a+=murmurs(15-offset,80,872)*amp(vol)
        master(ident,a,db,'稳定循环的远处残声，保留房间底噪')
    decode.cache_clear()
    (out/'ambiences.json').write_text(json.dumps(log,ensure_ascii=False,indent=2),encoding='utf8')

def room_tail(a):
    # Circular early reflections and diffuse tails generated only from each recorded performance.
    y=a.copy()
    for dt,amount in [(.025,.15),(.046,-.095),(.069,.09),(.105,-.067)]:
        y+=amount*np.roll(a[:,::-1],sec(dt),axis=0)
    for c in range(2):
        rng=np.random.default_rng(387+29*c)
        h=np.zeros(sec(3.3),np.float32)
        t=rng.integers(sec(.052),len(h),size=8401)
        np.add.at(h,t,rng.standard_normal(len(t))*np.exp(-t/(rate*.549)))
        h/=np.linalg.norm(h)
        b=signal.oaconvolve(a[:,c]*.62+a[:,1-c]*.38,h)
        b[:len(h)-1]+=b[len(y):]
        y[:,c]+=.428*b[:len(y)]
    return y
def score():
    global rate
    rate=32000
    def hz(n):return 440*2**((n-69)/12)
    def add(x,t,db,pan):
        circle(a,spread(norm(x,db),pan),t)
    def harp(n,t,db,pan,dec=1.):
        k=0 if n<57 else (1 if n<64 else 2)
        st,fr,d=[(.0,293.9,2.86),(4.736,440.9,2.88),(9.614,587.7,2.74)][k]
        x=cut(365423,st,d,hz(n)/fr,65,5420,.014,.33)
        x*=np.exp(-np.arange(len(x))/(rate*dec*(1.46 if k==0 else 1.06))).astype('f')
        add(x,t,db,pan)
    def wheel(n,t,db,pan,k):
        src=[(84,6.8),(87.15,6.59),(88.6,6.15),(84.34,7.57)][k%4]
        x=cut(205624,*src,hz(n)/138.12,46,472 if n<44 else 785,1.59,2.11)
        add(x,t,db,pan)
    def cello(n,t,db,pan,k):
        st,d=[(1.14,4.52),(25.1,4.61),(2.11,3.62),(6.08,3.74)][k%4]
        x=cut(159109,st,d,hz(n)/130.94,42,1520,.87,1.37)
        add(x,t,db,pan)
    a=np.zeros((sec(96),2),'f')
    # D / A / E. First and fourth notes of a phrase answer the opening two.
    for i,(bass,mel) in enumerate([
        (38,[50,57,64,62]),(38,[53,57,60,57]),(36,[48,55,62,64]),
        (34,[50,53,57,55]),(38,[50,57,65,64]),(41,[53,60,62,57]),
        (36,[48,55,64,62]),(33,[45,52,57,55])]):
        t=12*i
        wheel(bass,t-.84,-23.1-i%3,-.12,i)
        wheel(bass+7,t+4.48,-27.4,.2,i+1)
        for j,offset in enumerate([.45,1.99,5.01,7.997 if i%2 else 6.54]):
            harp(mel[j],t+offset+(i%3)*.03,[-23,-25,-25,-27][j],[-.21,.13,.27,.04][j])
        if i in (1,4,5):harp(57,t+9.54,-30,-.16,.84)
    master('mus_routine',room_tail(a),-24,'值守。轮擦弦托住低声部，竖琴以 D、A 和高一层的回句记拍。')
    a=np.zeros((sec(84),2),'f')
    # Re-voice the same interval more slowly. Swarmandal sits behind the harp.
    for i,(n,notes) in enumerate([(50,[50,57,62]),(53,[53,60,57]),(48,[48,55,64]),(50,[50,57,65]),(55,[55,62,57]),(50,[50,57,52])]):
        t=14*i
        x=cut(415389,[.18,10.32,13.14,16.34,7.3,21.76][i],4.4,hz(n)/313.35,86,2160,.92,2.14)
        add(x,t-.68,-28-i%2,.24 if i%2 else -.25)
        for j,v in enumerate(notes):
            harp(v,t+[.67,3.92,8.15][j],[-22,-23,-26][j],[-.085,.135,.19][j],1.41)
        if i in (0,2,3,5):harp([57,0,60,62,0,57][i],t+10.87,-29,-.2)
    master('mus_home',room_tail(a),-26,'室内。延长两个拨弦音之间的空隙，另一侧以细弱弦鸣作答。')
    a=np.zeros((sec(80),2),'f')
    for i,(bass,st,d) in enumerate([(38,.25,3.66),(33,4.46,3.81),(36,8.37,3.3),(38,14.14,4.12),
                                      (41,19.5,3.26),(36,1.14,3.6),(34,9.7,3.01),(33,22.69,4.38)]):
        t=10*i
        cello(bass,t-.4,-22,-.102,i)
        cello(bass+7,t+4.33,-26,.21,i+1)
        x=cut(415394,st,d,hz(bass+12)/232.95,85,3790,.37,1.13)
        add(x,t+1.14+(i%3)*.65,-24-(i%3),.194 if i%2==0 else -.17)
    master('mus_arrival',room_tail(a),-25,'来客。以门外拨弦的短句应答低弓，回到悬置的五度。')
    a=np.zeros((sec(108),2),'f')
    for i,(bass,v1,v2) in enumerate([(38,45,50),(38,41,45),(36,43,50),(34,41,45),(38,45,53),
                                      (41,48,50),(36,43,48),(33,40,47),(38,45,52)]):
        t=12*i
        wheel(bass,t-1.65,-26,-.15,i)
        cello(bass,t-.28,-23,.067,i+1)
        cello(v1,t+3.79,-24,-.21,i+2)
        cello(v2,t+7.31,-25,.26,i+1)
        if i in (2,5,8):wheel(v1,t+6.7,-30,.19,i+2)
    master('mus_after',room_tail(a),-25,'余音。弓弦重述空五度，最后的 E 音接回下一轮的 D。')
    decode.cache_clear()

if __name__=='__main__':
    foley()
    ambiences()
    score()
    (out/'master.json').write_text(json.dumps(log,ensure_ascii=False,indent=2),encoding='utf8')
