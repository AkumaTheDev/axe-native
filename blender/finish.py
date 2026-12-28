# Render with clean-up: Cycles -> albedo/normal guides -> Intel OIDN (separate program) -> picture.
import bpy,os,subprocess,tempfile,numpy as np
def render(out):
    S=bpy.context.scene;V=S.view_layers[0];V.cycles.denoising_store_passes=True;T=tempfile.mkdtemp()
    S.use_nodes=True;t=S.node_tree;t.nodes.clear();rl=t.nodes.new('CompositorNodeRLayers');fo=t.nodes.new('CompositorNodeOutputFile');fo.base_path=T;fo.format.file_format='OPEN_EXR';fo.format.color_depth='32';fo.file_slots.clear()
    for k,n in(('hdr','Image'),('alb','Denoising Albedo'),('nrm','Denoising Normal')): fo.file_slots.new(k);t.links.new(rl.outputs[n],fo.inputs[k])
    t.links.new(rl.outputs['Image'],t.nodes.new('CompositorNodeComposite').inputs[0]);S.cycles.use_denoising=False;S.render.filepath=T+'/raw.png';bpy.ops.render.render(write_still=True)
    def px(k):
        f=[x for x in os.listdir(T) if x.startswith(k)][0];i=bpy.data.images.load(T+'/'+f);i.colorspace_settings.name='Non-Color';w,h=i.size;a=np.empty(w*h*4,'f4');i.pixels.foreach_get(a);return a.reshape(h,w,4)[:,:,:3],w,h
    for k in('hdr','alb','nrm'):
        a,w,h=px(k);open(f'{T}/{k}.pfm','wb').write(b'PF\n%d %d\n-1.0\n'%(w,h)+a.astype('<f4').tobytes())
    env={k:v for k,v in os.environ.items() if not k.startswith(('PYTHON','LD_'))};r=subprocess.run(['/usr/bin/python3','-I',os.path.join(os.path.dirname(os.path.abspath(__file__)),'denoise.py'),T],env=env,capture_output=True,text=True)
    if r.returncode: print('OIDN FAIL',r.stderr[-600:])
    b=open(T+'/out.pfm','rb').read();a=np.frombuffer(b[-w*h*12:],'<f4').reshape(h,w,3)
    i=bpy.data.images.new('final',w,h,float_buffer=True,alpha=False);i.colorspace_settings.name='Linear Rec.709';i.pixels.foreach_set(np.dstack([a,np.ones((h,w),'f4')]).astype('f4').ravel());S.render.image_settings.file_format='PNG';i.save_render(out,scene=S);print('FINISHED',out,w,h)
