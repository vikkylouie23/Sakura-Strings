# SPDX-License-Identifier: GPL-3.0-only
"""Render two original practice studies. Run with Python 3 + numpy from anywhere."""
from pathlib import Path
import wave
import numpy as np

RATE = 24000
BASE = Path(__file__).resolve().parents[1] / "Assets"
ART, RES = BASE / "Art", BASE / "Resources"
rng = np.random.default_rng(154)
tau = np.pi * 2

def hz(m):
    return 440 * 2**((m-69)/12)

def save(path, signal):
    assert abs(signal).max() < 1.0, path
    with wave.open(str(path), 'wb') as out:
        out.setparams((1, 2, RATE, 0, 'NONE', ''))
        out.writeframes(np.round(signal*32767).astype('<i2').tobytes())

def add(buf, at, length, note, gain, timbre):
    start = round(at*RATE)
    t = np.arange(min(len(buf)-start, round(length*RATE)))/RATE
    if not t.size:
        return
    phase = tau * hz(note) * t
    env = np.minimum(1,t/.002)*np.minimum(1,(t[-1]-t)/.012)
    if timbre == "lead":
        x = (np.sin(phase)+.34*np.sin(phase*2)+.22*np.sin(phase*3))*np.exp(-t*3.6)
    elif timbre == "pad":
        x = (.5*np.sin(phase)+.5*np.sin(phase*1.003)+.12*np.sin(phase*2))*np.minimum(1,t/.14)*np.minimum(1,(t[-1]-t)/.25)
    elif timbre == "kick":
        x = np.sin(tau*(49*t+2*(1-np.exp(-48*t))))*np.exp(-t*15)
    elif timbre == "hat":
        x = np.diff(rng.uniform(-1,1,t.size+1))*np.exp(-t*68)
    else:
        x = (np.sin(phase)+.45*np.sin(phase*2.005)+.25*np.sin(phase*4))*np.exp(-t*9)
    buf[start:start+len(t)] += gain*env*x

def render(free):
    beat = 60/(137 if free else 154)
    bars = 14 if free else 16
    backing,lead,silk,petal = np.zeros((4, round(bars*4*beat*RATE)))
    score=[]
    def target(at,note,duration,graded=True):
        add(lead,at,duration,note,.24,"lead")
        if graded:
            string = 1 if note>=74 else 2 if note>=69 else 3 if note>=65 else 4
            fret = note - [0,64,59,55,50][string]
            score.append(f"{string} {fret} {note} {at:.6f} {at:.6f} {duration:.5f}")
    riffs = [
        [62,69,74,72,69,65,67,69,74,77,76,72],
        [70,65,62,65,70,74,77,74,70,69,65,62],
        [67,72,79,76,74,72,67,64,67,72,74,76],
        [69,64,69,72,76,72,67,64,60,64,67,69]]
    chords = [(38,53,57,62),(34,53,58,62),(36,52,55,60),(33,52,57,60)]
    for bar in range(bars):
        start = bar*4*beat
        index = (bar-1)%4
        bass,*chord = chords[index]
        for i in range(8):
            t=start+i*beat/2
            add(backing,t,.12,0,.044 if i%2 else .027,'hat')
            if i in (0,4,5):
                add(backing,t,.24,0,.21,"kick")
            if i in (2,6):
                add(backing,t,.11,0,.105,"hat")
                add(backing,t,.09,50,.075,"pluck")
            if bar:
                add(backing,t,beat*.41,bass+(12 if i in (3,6) else 0),.14,'pluck')
                add(petal,t,.32,chord[[0,1,2,0,1,2,1,0][i]]+12,.115,"pluck")
        if not bar:
            continue
        for n in chord:
            add(silk,start,beat*4,n,.065,"pad")
            add(backing,start,beat*4,n-12,.038,"pad")
        if not free:
            for k,(offset,n) in enumerate(zip([0,2,3,4,6,7,8,10,11,12,14,15],riffs[index])):
                if bar==bars-1 and k>=6:
                    if k==6: target(start+beat*2,74,beat*1.75)
                    break
                target(start+offset*beat/4,n,beat*(.40 if k%3==0 else .195))
        else:
            for k,offset in enumerate([0,1.5,2,3]):
                t=start+offset*beat
                if t<16.30 or t>19.68:
                    target(t,riffs[index][k*2],min(beat*(1.26 if k==0 else .44),16.36-t if t<16.3 else .6))
    if free:
        for i,n in enumerate([69,72,74,77,74,72,69,67,69,72,76,77]):
            target(16.46+i*.237,n,.184,False)
        target(19.488825,79,.17)
        score.sort(key=lambda line:float(line.split()[4]))
    else:
        entries=[]
        for i in range(34):
            at=float(score[i].split()[4])
            entries.append(f"{i}\t{at}\t2\t0\t{i+1}")
        (RES/'Audition.txt').write_text('\n'.join(entries)+'\n')
        save(RES/'Petal.wav',petal)
        save(RES/'Silk.wav',silk)
    times = [float(row.split()[4]) for row in score]
    assert all(b-a > .08 for a,b in zip(times,times[1:])), "Overlapping or unsorted events"
    prefix = 'Ai' if free else ''
    root = RES if free else ART
    (root/(prefix+'Riff.txt')).write_text('\n'.join(score)+'\n')
    for name,pcm in [('Lead',lead),('Replay',backing+lead),('Track',backing)]:
        save(root/(prefix+name+'.wav'),pcm)

if __name__=='__main__':
    render(False)
    render(True)
    for cue,notes in [('Click',[86]), ('Clear',[74,81,86,89])]:
        buf=np.zeros(RATE)
        for i,n in enumerate(notes): add(buf,i*.06,.6,n,.23,'pluck')
        save(ART/(cue+'.wav'),buf)
