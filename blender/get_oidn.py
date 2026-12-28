# get_oidn.py <empty dir> <conda file>: unpack one conda-forge arm64 build of Open Image Denoise there
import sys,os,zipfile,io,subprocess,urllib.request as u
os.makedirs(sys.argv[1],exist_ok=True);os.chdir(sys.argv[1])
z=zipfile.ZipFile(io.BytesIO(u.urlopen('https://conda.anaconda.org/conda-forge/linux-aarch64/'+sys.argv[2],timeout=100).read()))
open('p.tar.zst','wb').write(z.read([n for n in z.namelist() if n.startswith('pkg-')][0]));subprocess.run(['bsdtar','-xf','p.tar.zst'],check=True);os.remove('p.tar.zst')
