"""Run local depth inference. The source paintings are only read."""
import hashlib
from pathlib import Path
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from PIL import Image
import onnxruntime as ort

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'src/Godot/EternalWars.Godot.Assets/textures/ui/creatures'
CACHE = ROOT / '.shots/guard-depth'
WEIGHTS = ROOT / '.shots/depth.onnx'
SHA256 = 'afb6a5c28f3b6bf1618c6e43f02073ef9dfdc70e937502d51603e57b0a1df10c'


def cached(path):
    return CACHE / (hashlib.sha256(path.read_bytes()).hexdigest()+'.npy')


def main():
    if hashlib.sha256(WEIGHTS.read_bytes()).hexdigest()!=SHA256:
        raise ValueError('Check depth.onnx against the pinned model')
    CACHE.mkdir(exist_ok=True,parents=True)
    opt=ort.SessionOptions()
    opt.intra_op_num_threads=3
    engine=ort.InferenceSession(str(WEIGHTS),opt,providers=['CPUExecutionProvider'])

    def estimate(path):
        dest=cached(path)
        if dest.exists():
            return
        rgba=np.asarray(Image.open(path).convert('RGBA'),dtype=np.float32)/255
        data=rgba[:,:,:3]*rgba[:,:,3:]+.18*(1-rgba[:,:,3:])
        data=(np.pad(data,((3,3),(3,3),(0,0)),constant_values=.18)-[.485,.456,.406])/[.229,.224,.225]
        tensor=data.transpose(2,0,1)[None].astype('float32')
        prediction=engine.run(None,{engine.get_inputs()[0].name:tensor})[0].squeeze()
        depth=prediction[3:-3,3:-3]
        assert depth.shape==(512,512) and np.isfinite(depth).all()
        temp=dest.with_suffix('.tmp.npy')
        np.save(temp,depth)
        temp.replace(dest)

    with ThreadPoolExecutor(max_workers=3) as pool:
        for i,_ in enumerate(pool.map(estimate, sorted(ART.glob('icon_creature_*.png')))):
            if (i+1)%20==0 or i==188:
                print(i+1,flush=True)


if __name__=='__main__':
    main()
