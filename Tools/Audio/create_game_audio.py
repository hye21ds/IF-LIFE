from pathlib import Path
import numpy as np
import wave, uuid, json
ROOT=Path(__file__).resolve().parents[2]/'Assets/Resources/Audio'
ROOT.mkdir(exist_ok=True)
SR=44100
rng=np.random.default_rng(20261210)
def write(name,a):
    a=np.asarray(a); a=np.column_stack([a,a]) if a.ndim==1 else a
    # Soft limiting leaves ample headroom for the Unity/Vorbis decoder.
    a=np.tanh(a)*.65
    with wave.open(str(ROOT/(name+'.wav')),'wb') as w:
        w.setnchannels(2);w.setsampwidth(2);w.setframerate(SR);w.writeframes((a*32767).astype('<i2').tobytes())
def tone(note,dur,kind='bell'):
    t=np.arange(int(SR*dur))/SR;f=440*2**((note-69)/12)
    if kind=='bass': a=np.sin(2*np.pi*f*t)+.18*np.sin(4*np.pi*f*t);env=(1-np.exp(-t*110))*np.exp(-t*4)
    elif kind=='pluck':a=sum(np.sin(2*np.pi*f*k*t)*np.exp(-t*k*2.8)/k**1.7 for k in range(1,7));env=(1-np.exp(-t*500))*np.exp(-t*3.8)
    else:a=np.sin(2*np.pi*f*t)+.27*np.sin(2*np.pi*f*2*t)*np.exp(-t*4)+.10*np.sin(2*np.pi*f*3*t)*np.exp(-t*8);env=(1-np.exp(-t*350))*np.exp(-t*3)
    env*=np.minimum(1,np.maximum(0,(dur-t)/.035));return a*env
def add(a,s,start,gain,pan=0):
    pos=int(start*SR);ii=(np.arange(len(s))+pos)%len(a);a[ii,0]+=s*gain*np.sqrt((1-pan)/2);a[ii,1]+=s*gain*np.sqrt((1+pan)/2)
def music(name,bpm,shift):
    beat=60/bpm;length=16*4*beat;a=np.zeros((round(length*SR),2),dtype=np.float64)
    chords=[(48,[60,64,67,71]),(45,[57,60,64,67]),(53,[57,60,65,69]),(55,[59,62,65,69])]
    phrases=[[76,79,81,79,76,74,72],[72,76,79,76,74,72,69],[77,81,79,77,76,72,74],[74,79,77,74,71,74,72]]
    for bar in range(16):
        root,chord=chords[bar%4];t0=bar*4*beat
        for b in [0,2]:add(a,tone(root+shift,beat*.95,'bass'),t0+b*beat,.13,0)
        for k in range(8):add(a,tone(chord[k%4]+shift,beat*.9,'pluck'),t0+k*.5*beat,.055,-.25 if k%2 else .25)
        for j,offset in enumerate([0,.75,1.5,2,2.5,3,3.5]):
            if bar%4==3 and j>4:continue
            add(a,tone(phrases[bar%4][j]+shift,beat*.95),t0+offset*beat,.095 if bar<8 else .075,.12)
        for b in [1,3]:
            t=np.arange(int(.07*SR))/SR;tap=(rng.normal(0,1,len(t))*.12+np.sin(2*np.pi*160*t)*.25)*np.exp(-t*70)
            add(a,tap,t0+b*beat,.13,-.15)
    # Wrapped short ambience preserves the loop seam, without a repeated fade-in/out.
    a+=np.roll(a,int(.18*SR),axis=0)*.13+np.roll(a,int(.31*SR),axis=0)*.07
    write(name,a*.78)
music('cozy-menu',94,0);music('cozy-board',100,2)
def noise(dur):return rng.normal(0,1,int(dur*SR))
def impact(dur=.16,f=230):
    t=np.arange(int(dur*SR))/SR
    return (noise(dur)*np.exp(-t*95)*.55+np.sin(2*np.pi*f*t)*np.exp(-t*55)*.5+np.sin(2*np.pi*f*2.7*t)*np.exp(-t*85)*.2)*(1-np.exp(-t*2500))
write('dice-impact',impact())
a=np.zeros((int(.65*SR),2))
for i,t in enumerate([0,.055,.12,.18,.26,.33,.42,.51]):add(a,impact(.10,270+i*13),t,.40,-.35 if i%2 else .35)
write('dice-shake',a)
write('pawn-step',impact(.10,520)*.6)
t=np.arange(int(.30*SR))/SR;n=noise(.30);n=np.convolve(n,np.ones(5)/5,mode='same');env=np.sin(np.pi*t/.30)**2
write('card-draw',n*env*.34)
write('card-use',np.pad(tone(79,.4), (0,int(.10*SR)))*.25+np.pad(tone(84,.4),(int(.10*SR),0))*.22)
write('ui-click',tone(84,.08,'pluck')*.28)
for name,notes in [('dice-result',[76,79]),('stage-up',[72,76,79,84]),('ending',[72,76,79,84,88]),('negative',[67,63])]:
    a=np.zeros((int(1.5*SR),2))
    for i,n in enumerate(notes):add(a,tone(n,.8),i*.13,.22,.1 if i%2 else -.1)
    write(name,a)
for p in ROOT.glob('*.wav'):
    if p.with_suffix('.wav.meta').exists():continue
    # Explicit AudioImporter avoids invalid default import metadata.
    p.with_suffix('.wav.meta').write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'''\nAudioImporter:
  externalObjects: {}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.7
    conversionMode: 0
    preloadAudioData: 1
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0
  userData:
  assetBundleName:
  assetBundleVariant:
''',encoding='utf-8')
print('Created original cozy loops and 10 effects:',len(list(ROOT.glob('*.wav'))))
