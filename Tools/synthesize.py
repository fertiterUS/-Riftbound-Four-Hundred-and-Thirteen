"""Render deterministic PCM source material. No input samples required."""
import wave
from pathlib import Path
import numpy as np

OUT = Path(__file__).resolve().parent / 'Audio'
OUT.mkdir(parents=True, exist_ok=True)
S = 24000
tau = np.pi * 2
rng = np.random.default_rng(136001)


def timeline(seconds):
    return np.arange(round(S * seconds)) / S


def wavelet(t, hz):
    return np.sin(t * (tau * hz) + tau * rng.random())


def normalize(x):
    return x / np.sqrt(np.mean(x*x))


def band(n, center, ratio):
    freq = np.fft.rfftfreq(n, 1 / S)
    shape = np.exp(-.5 * (np.log(np.maximum(freq, .01) / center) / ratio)**2)
    return normalize(np.fft.irfft(np.fft.rfft(rng.normal(size=n)) * shape, n=n))


def envelope(t, attack=.005, release=.005):
    return np.sin(np.minimum(1, t / attack) * np.pi / 2)**2 * np.sin(
        np.minimum(1, (t[-1] - t) / release) * np.pi / 2)**2


def stereo(seconds):
    return np.zeros((2, round(S * seconds)))


def place(buf, seconds, samples, pan=0):
    n = buf.shape[1]
    idx = np.arange(len(samples)) + round(S * seconds)
    stereo_gain = np.sqrt([1-pan, 1+pan])
    buf[:, idx % n] += stereo_gain[:, None] * samples


def room(buf, decay, amount):
    # Circular convolution carries the tail across a music loop's downbeat.
    t = timeline(decay)
    for side in range(2):
        impulse = band(len(t), 790, 1.08) * np.exp(-7 * t / decay) * envelope(t, .035, .5)
        impulse = impulse / np.linalg.norm(impulse)
        for bounce in [.038, .081, .127, .197, .286]:
            impulse[int(S * bounce * rng.uniform(.95, 1.05))] += .34 * (1-bounce)
        wet = np.fft.irfft(np.fft.rfft(buf[side]) * np.fft.rfft(impulse, buf.shape[1]))
        buf[side] += normalize(wet) * np.std(buf[side]) * amount


def frequency(note):
    return 440 * 2**((note - 69) / 12)


def bowed(buf, start, note, duration, amount, pan, wide=.18):
    t = timeline(duration)
    env = envelope(t, min(duration * .39, 1.6), min(duration * .4, 2))
    for pair in [-1, 1]:
        hz = frequency(note) * (1 + .0015 * pair)
        # Chamber strings with small independent bow swells and slow vibrato.
        phase = tau * hz * t + .14 * wavelet(t, .33) + .042 * wavelet(t, rng.uniform(4.5, 5.4))
        sig = np.zeros_like(t)
        for h, gain in enumerate([1, .55, .33, .21, .14, .1, .06, .045, .034, .025, .014, .01], 1):
            motion = (1 + .15 * wavelet(t, .33) + .07 * wavelet(t, .71))
            sig += gain * motion * np.sin(h * phase + tau * rng.random())
        sig += .035 * band(len(t), 1040, .65)
        place(buf, start + pair * .07, sig * amount * env * .5, pan + pair * wide)


def pluck(buf, start, note, amount, pan, glass=False, duration=5):
    t = timeline(duration)
    hz = frequency(note)
    sig = np.zeros_like(t)
    for spread in [-1, 1]:
        for n, gain in enumerate([1, .43, .33, .21, .115, .075, .05, .035], 1):
            partial = (1, 2.002, 2.99, 4.09, 5.51, 6.64, 7.08, 8.03)[n-1] if glass else n * (1 + .00018*n*n)
            f = hz * partial * (1 + .00075*spread)
            sig += .5 * gain * wavelet(t, f) * np.exp(-t * (.74+.18*n*n))
    sig += .1 * band(len(t), 1350, .65) * np.exp(-45*t)
    sig *= envelope(t, .008, min(1, duration * .4))
    place(buf, start, amount * sig, pan)


def compose(second):
    # Eight long bars. The same falling figure returns in a different register.
    bar = 5 if second else 4.5
    buf = stereo(8 * bar)
    if second:
        notes = [(38,45,53,57), (34,41,50,57), (36,43,51,55), (33,40,48,55),
                 (31,38,46,53), (34,41,50,55), (33,40,50,58), (33,40,49,55)]
        phrase = [[(0,74),(.35,70),(.51,69)], [(.25,65),(.81,62)],
                  [(.08,63),(.51,67),(.76,74)], [(.31,72),(.48,67)],
                  [(.04,58),(.25,62),(.67,65)], [(.16,69),(.63,70)],
                  [(.04,64),(.49,62),(.79,58)], [(.22,61),(.53,64),(.89,69)]]
    else:
        notes = [(38,45,50,57), (34,41,50,53), (31,38,46,53), (33,40,48,55),
                 (38,45,53,60), (36,43,52,55), (34,41,50,57), (33,40,50,52)]
        phrase = [[(.05,62),(.37,69),(.56,65)], [(.09,64),(.42,62)],
                  [(.12,58),(.51,62),(.7,65)], [(.21,64),(.72,60)],
                  [(.07,62),(.22,65),(.43,69),(.77,72)], [(.31,67),(.54,64)],
                  [(.04,65),(.42,62),(.73,58)], [(.29,57),(.87,64)]]
    for i, chord in enumerate(notes):
        start = i * bar
        for k, note in enumerate(chord):
            bowed(buf, start - .95 + .17 * k, note, bar + 1.65,
                  [.32, .17, .18, .108][k], [.02, -.41, .32, -.1][k])
        pluck(buf, start, chord[0] + 12, .49, -.17)
        for j, (beat, note) in enumerate(phrase[i]):
            pluck(buf, start + beat * bar, note, .66 if j==0 else .46, .24 - j * .15, second)
            if j == 0 and i % 2 == 0:
                pluck(buf, start + beat * bar + .063, note+12, .15, -.38, True)
        if second and i in (2,4,6):
            bowed(buf, start-.3, chord[-1]+12, bar+2.55, .098, .31)
    room(buf, 4.65, .51)
    return buf


def breeze():
    buf = stereo(18)
    t = timeline(18)
    swell = .88 + .25*wavelet(t, 3/18) + .2*wavelet(t, 5/18)
    body = band(len(t), 142, .62) * swell
    for side in range(2):
        buf[side] = (.8*body + .34*band(len(t), 238, .68) +
                     .27*band(len(t), 395, .15) * (1 + wavelet(t, 2/18)) +
                     .087*band(len(t), 1830, .61) * (1 + .65*wavelet(t, 5/18))) * swell
    return buf


def tick():
    buf = stereo(.23)
    t = timeline(.18)
    tone = (.65*wavelet(t, 625)+wavelet(t, 1320)+.21*wavelet(t, 2580)) * np.exp(-77*t)
    grain = (band(len(t), 2450, .55) + .45*band(len(t),380,.46)) * np.exp(-123*t)
    place(buf, 0, (tone + grain) * envelope(t))
    place(buf, .034, (tone + .55 * grain) * envelope(t) * .24)
    return buf


def discovered():
    buf = stereo(2.35)
    for time, note, gain, pan in [(0,62,.76,-.24), (.116,69,.82,.03), (.28,77,.53,.24)]:
        pluck(buf, time, note, gain, pan, True, 1.54)
    room(buf, 1.41, .42)
    return buf * envelope(timeline(2.35), .005, .52)


def paper():
    buf = stereo(.68)
    for time, f, dur, gain, pan in [(0,1540,.19,.69,-.2),(.087,2650,.27,.74,-.1),(.13,570,.34,.88,.03),
                                    (.24,980,.29,.6,.13),(.376,1820,.15,.7,.27),(.40,380,.19,.83,.19)]:
        t = timeline(dur)
        flutter = np.maximum(.05, 1 + .36*wavelet(t, 27) + .37*wavelet(t, 44) + .22*wavelet(t, 116))
        attack = .015 if time>.35 else dur*.44
        place(buf, time, band(len(t), f, .51) * flutter * envelope(t,attack,dur-attack) * gain, pan)
    return buf


def write(name, buf, target):
    buf -= np.mean(buf, axis=1, keepdims=True)
    buf *= min(.63/np.max(np.abs(buf)), target/np.std(buf))
    quantized = np.rint(buf * 32767).astype('<i2')
    with wave.open(str(OUT / (name + '.wav')), 'wb') as stream:
        stream.setparams((2, 2, S, buf.shape[1], 'NONE', ''))
        stream.writeframes(quantized.T.copy().tobytes())
    seam = np.max(np.abs(buf[:,-1]-buf[:,0]))
    peak = np.max(np.abs(buf))
    jump = np.percentile(np.abs(np.diff(buf)),99.9)
    print(f"{name}  {buf.shape[1]/S:.2f}s   RMS {20*np.log10(np.std(buf)):.2f}dBFS"
          f"   peak {peak:.3f}   boundary step {seam:.5f}  vs. p99.9 {jump:.5f}", flush=True)
    assert peak<=.64 and np.std(buf)>.008 and seam<=jump


if __name__ == '__main__':
    write('music', compose(False), .102)
    write('echo', compose(True), .102)
    write('wind', breeze(), .035)
    write('click', tick(), .045)
    write('clue', discovered(), .102)
    write('page', paper(), .058)
