# Render with clean-up: Cycles -> albedo/normal guides -> Intel OIDN (separate program) -> picture.
import bpy,os,subprocess,tempfile,shutil,numpy as np
HERE=os.path.dirname(os.path.abspath(__file__))
def pfm(p,a): open(p,'wb').write(b'PF\n%d %d\n-1.0\n'%(a.shape[1],a.shape[0])+a.astype('<f4').tobytes())
def clean(T,a):
    h,w=a.shape[:2];pfm(T+'/hdr.pfm',a);env={k:v for k,v in os.environ.items() if not k.startswith(('PYTHON','LD_'))}
    r=subprocess.run(['/usr/bin/python3','-I',HERE+'/denoise.py',T],env=env,capture_output=True,text=True)
    if r.returncode: raise RuntimeError('OIDN '+r.stderr[-400:])
    return np.frombuffer(open(T+'/out.pfm','rb').read()[-w*h*12:],'<f4').reshape(h,w,3)
def render(out,plate=None,save=None):
    S=bpy.context.scene;S.view_layers[0].cycles.denoising_store_passes=True;T=tempfile.mkdtemp()
    S.use_nodes=True;t=S.node_tree;t.nodes.clear();rl=t.nodes.new('CompositorNodeRLayers');fo=t.nodes.new('CompositorNodeOutputFile');fo.base_path=T;fo.format.file_format='OPEN_EXR';fo.format.color_mode='RGBA';fo.format.color_depth='32';fo.file_slots.clear()
    for k,n in(('hdr','Image'),('alb','Denoising Albedo'),('nrm','Denoising Normal')): fo.file_slots.new(k);t.links.new(rl.outputs[n],fo.inputs[k])
    t.links.new(rl.outputs['Image'],t.nodes.new('CompositorNodeComposite').inputs[0]);S.cycles.use_denoising=False;S.render.filepath=T+'/raw.png';bpy.ops.render.render(write_still=False)
    def px(k):
        i=bpy.data.images.load(T+'/'+next(x for x in os.listdir(T) if x.startswith(k)));i.colorspace_settings.name='Non-Color';i.alpha_mode='CHANNEL_PACKED';w,h=i.size;a=np.empty(w*h*4,'f4');i.pixels.foreach_get(a);bpy.data.images.remove(i);return a.reshape(h,w,4)
    c=px('hdr');pfm(T+'/alb.pfm',px('alb')[:,:,:3]);pfm(T+'/nrm.pfm',px('nrm')[:,:,:3]);a=clean(T,c[:,:,:3])
    if plate: al=np.clip(clean(T,np.repeat(c[:,:,3:4],3,2)),0,1);a=a+np.load(plate)*(1-al)
    if save: np.save(save,a)
    h,w=a.shape[:2];i=bpy.data.images.new('final',w,h,float_buffer=True,alpha=False);i.colorspace_settings.name='Linear Rec.709';i.pixels.foreach_set(np.dstack([a,np.ones((h,w),'f4')]).astype('f4').ravel());S.render.image_settings.file_format='PNG';i.save_render(out,scene=S);bpy.data.images.remove(i);shutil.rmtree(T);print('FINISHED',out,w,h)
