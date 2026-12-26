import numpy as np

def soften(s, rate=24000):
    # Keep the vowels and breath detail, soften brittle upper harmonics locally.
    s=np.asarray(s,dtype=np.float32)
    hop=240
    n=960
    pad=n+(-len(s))%hop
    x=np.pad(s,(n,pad))
    win=np.sqrt(np.hanning(n+1)[:-1]).astype('f')
    spec=np.fft.rfft(np.lib.stride_tricks.sliding_window_view(x,n)[::hop]*win)
    f=np.fft.rfftfreq(n,1/rate)
    power=abs(spec)**2
    energy=power.sum(1)+1e-9
    ess=power[:,(f>=5400)&(f<10500)].sum(1)/energy
    smooth=lambda a:np.convolve(a,[.08,.2,.44,.2,.08],'same')
    excess=np.clip((smooth(ess)-.08)/.48,0.,1.)
    db=.85*np.exp(-((f-620)/650)**2)-1.15*np.exp(-((f-3750)/1000)**2)
    db-=3.5/(1+np.exp(-(f-7000)/650))
    db-=12*np.clip((f-9250)/2200,0,1)**2
    dyn=excess[:,None]*3.4*np.exp(-((f-8150)/2700)**2)
    gain=10**((db-dyn)/20)*np.minimum(1,f/85)**2
    frames=np.fft.irfft(spec*gain)*win*.5
    y=np.zeros(len(x),'f')
    for k in range(4):
        block=frames[k::4].ravel()
        y[k*hop:k*hop+len(block)]+=block
    y=y[n:n+len(s)]
    # Gain-match by speech level. No hard clipping.
    level=np.sqrt(np.mean(y*y))
    boost=min(2.0,.084/max(.0001,level),.92/max(.0001,np.max(abs(y))))
    y*=boost
    fade=min(len(y)//2,240)
    if fade:
        y[:fade]*=np.linspace(0,1,fade)
        y[-fade:]*=np.linspace(1,0,fade)
    return y
