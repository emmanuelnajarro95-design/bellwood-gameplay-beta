using Microsoft.Maui.Controls;

namespace UEArchiveExplorerMobile;

public sealed class GlbPreviewPage : ContentPage
{
    private const string ViewerHtml = """
<!doctype html>
<html lang="es">
<head>
<meta name="viewport" content="width=device-width,initial-scale=1,maximum-scale=1,user-scalable=no">
<style>
html,body{margin:0;width:100%;height:100%;overflow:hidden;background:#101510;color:#e8f2e6;font-family:Arial,sans-serif}
#bar{position:absolute;top:0;left:0;right:0;padding:13px 14px;background:#192519ee;z-index:2;font-size:13px;font-weight:700;letter-spacing:.4px}
#view{width:100%;height:100%;display:block;touch-action:none}
#controls{position:absolute;right:12px;top:62px;z-index:3;display:flex;gap:8px}
#controls button{width:44px;height:44px;border:0;border-radius:12px;background:#78D95F;color:#0A1408;font-size:22px;font-weight:bold}
#hint{position:absolute;bottom:12px;left:12px;right:12px;background:#192519ee;padding:11px;border-radius:12px;font-size:12px;line-height:1.4}
#error{color:#ffb1a8}
</style>
</head>
<body>
<div id="bar">VISOR 3D · CARGANDO MODELO…</div>
<canvas id="view"></canvas>
<div id="controls"><button id="reset" title="Centrar">↺</button><button id="plus" title="Acercar">+</button><button id="minus" title="Alejar">−</button></div>
<div id="hint">Arrastra para girar el modelo. Usa + y − para acercar. El visor presenta la pose estática y no reproduce todavía esqueletos ni animaciones.</div>
<script>
(async function(){
 const hint=document.getElementById("hint");
 const fail=function(message){hint.innerHTML='<span id="error">'+String(message)+'</span>';};
 try{
  const bytes=Uint8Array.from(atob("__GLB_BASE64__"),function(c){return c.charCodeAt(0);});
  const dv=new DataView(bytes.buffer);
  if(bytes.length<20||dv.getUint32(0,true)!==0x46546c67)throw new Error("Archivo GLB inválido.");
  if(dv.getUint32(4,true)!==2)throw new Error("Esta versión del visor necesita GLB 2.0.");
  let offset=12,doc=null,bin=null;
  while(offset+8<=bytes.length){
   const size=dv.getUint32(offset,true),type=dv.getUint32(offset+4,true);offset+=8;
   if(offset+size>bytes.length)throw new Error("El archivo tiene un bloque incompleto.");
   if(type===0x4e4f534a)doc=JSON.parse(new TextDecoder().decode(bytes.slice(offset,offset+size)).replace(/\0+$/,"").trim());
   else if(type===0x004e4942)bin=bytes.slice(offset,offset+size);
   offset+=size;
  }
  if(!doc||!bin)throw new Error("No se encontró la geometría GLB.");
  const gl=document.getElementById("view").getContext("webgl2",{antialias:true,alpha:false,powerPreference:"high-performance"});
  if(!gl)throw new Error("El WebView del teléfono no ofrece WebGL 2.");
  const componentBytes={5120:1,5121:1,5122:2,5123:2,5125:4,5126:4};
  const componentCount={SCALAR:1,VEC2:2,VEC3:3,VEC4:4,MAT4:16};
  function componentRead(view,offset,type){
   switch(type){
    case 5120:return view.getInt8(offset);
    case 5121:return view.getUint8(offset);
    case 5122:return view.getInt16(offset,true);
    case 5123:return view.getUint16(offset,true);
    case 5125:return view.getUint32(offset,true);
    case 5126:return view.getFloat32(offset,true);
    default:throw new Error("Tipo numérico GLB no compatible: "+type);
   }
  }
  function readAccessor(index,expected,keepInteger){
   if(index===undefined||index===null)throw new Error("Falta un atributo requerido.");
   const a=doc.accessors&&doc.accessors[index];
   if(!a||a.sparse)throw new Error("Accessor GLB ausente o disperso; este modelo necesita conversión previa.");
   const view=doc.bufferViews&&doc.bufferViews[a.bufferView];
   if(!view)throw new Error("La geometría hace referencia a un bloque inexistente.");
   const size=componentBytes[a.componentType],count=componentCount[a.type];
   if(!size||!count||(expected&&count!==expected))throw new Error("Formato de atributo GLB no compatible.");
   const stride=view.byteStride||size*count;
   const start=(view.byteOffset||0)+(a.byteOffset||0);
   const end=start+Math.max(0,a.count-1)*stride+size*count;
   if(end>bin.length)throw new Error("Un atributo está fuera de los datos GLB.");
   const raw=keepInteger&&a.type==="SCALAR"&&!a.normalized;
   const out=raw
    ?(a.componentType===5125?new Uint32Array(a.count):a.componentType===5123?new Uint16Array(a.count):new Uint8Array(a.count))
    :new Float32Array(a.count*count);
   for(let i=0;i<a.count;i++)for(let j=0;j<count;j++){
    const value=componentRead(dv,start+i*stride+j*size,a.componentType);
    let v=value;
    if(a.normalized&&a.componentType!==5126){
     if(a.componentType===5120)v=Math.max(value/127,-1);
     else if(a.componentType===5122)v=Math.max(value/32767,-1);
     else if(a.componentType===5121)v=value/255;
     else if(a.componentType===5123)v=value/65535;
     else if(a.componentType===5125)v=value/4294967295;
    }
    if(raw)out[i]=v;else out[i*count+j]=v;
   }
   return {data:out,count:a.count,component:a.componentType,type:a.type};
  }
  function identity(){
   return [1,0,0,0,0,1,0,0,0,0,1,0,0,0,0,1];
  }
  function multiply(a,b){
   const o=new Array(16);
   for(let c=0;c<4;c++)for(let r=0;r<4;r++)
    o[c*4+r]=a[r]*b[c*4]+a[4+r]*b[c*4+1]+a[8+r]*b[c*4+2]+a[12+r]*b[c*4+3];
   return o;
  }
  function nodeMatrix(node){
   if(node.matrix&&node.matrix.length===16)return node.matrix.slice();
   const t=node.translation||[0,0,0],q=node.rotation||[0,0,0,1],s=node.scale||[1,1,1];
   let x=q[0],y=q[1],z=q[2],w=q[3];
   const ql=Math.hypot(x,y,z,w)||1;x/=ql;y/=ql;z/=ql;w/=ql;
   const xx=x*x,yy=y*y,zz=z*z,xy=x*y,xz=x*z,yz=y*z,wx=w*x,wy=w*y,wz=w*z;
   return [
    (1-2*(yy+zz))*s[0],(2*(xy+wz))*s[0],(2*(xz-wy))*s[0],0,
    (2*(xy-wz))*s[1],(1-2*(xx+zz))*s[1],(2*(yz+wx))*s[1],0,
    (2*(xz+wy))*s[2],(2*(yz-wx))*s[2],(1-2*(xx+yy))*s[2],0,
    t[0],t[1],t[2],1
   ];
  }
  function transformPosition(m,p){
   const x=p[0],y=p[1],z=p[2],w=m[3]*x+m[7]*y+m[11]*z+m[15];
   const d=w&&w!==1?w:1;
   return [(m[0]*x+m[4]*y+m[8]*z+m[12])/d,(m[1]*x+m[5]*y+m[9]*z+m[13])/d,(m[2]*x+m[6]*y+m[10]*z+m[14])/d];
  }
  function transformDirection(m,n){
   const x=m[0]*n[0]+m[4]*n[1]+m[8]*n[2],y=m[1]*n[0]+m[5]*n[1]+m[9]*n[2],z=m[2]*n[0]+m[6]*n[1]+m[10]*n[2];
   const l=Math.hypot(x,y,z)||1;return [x/l,y/l,z/l];
  }
  function normalFromGeometry(p,indices){
   const n=new Float32Array(p.length);
   for(let i=0;i+2<indices.length;i+=3){
    const ia=indices[i]*3,ib=indices[i+1]*3,ic=indices[i+2]*3;
    const ax=p[ib]-p[ia],ay=p[ib+1]-p[ia+1],az=p[ib+2]-p[ia+2];
    const bx=p[ic]-p[ia],by=p[ic+1]-p[ia+1],bz=p[ic+2]-p[ia+2];
    const nx=ay*bz-az*by,ny=az*bx-ax*bz,nz=ax*by-ay*bx;
    for(const k of [ia,ib,ic]){n[k]+=nx;n[k+1]+=ny;n[k+2]+=nz;}
   }
   for(let i=0;i<n.length;i+=3){const l=Math.hypot(n[i],n[i+1],n[i+2])||1;n[i]/=l;n[i+1]/=l;n[i+2]/=l;}
   return n;
  }
  const sceneIndex=doc.scene===undefined?0:doc.scene;
  const scene=(doc.scenes||[])[sceneIndex];
  const roots=scene&&scene.nodes?scene.nodes:[];
  const primitives=[];
  let boundsMin=[Infinity,Infinity,Infinity],boundsMax=[-Infinity,-Infinity,-Infinity];
  function includeMesh(meshIndex,world){
   const mesh=doc.meshes&&doc.meshes[meshIndex];if(!mesh)return;
   for(const prim of mesh.primitives||[]){
    if(prim.mode!==undefined&&prim.mode!==4)continue;
    if(!prim.attributes||prim.attributes.POSITION===undefined)continue;
    const sourcePos=readAccessor(prim.attributes.POSITION,3,false).data;
    const positions=new Float32Array(sourcePos.length);
    for(let i=0;i<sourcePos.length;i+=3){
     const p=transformPosition(world,[sourcePos[i],sourcePos[i+1],sourcePos[i+2]]);
     positions[i]=p[0];positions[i+1]=p[1];positions[i+2]=p[2];
     for(let k=0;k<3;k++){boundsMin[k]=Math.min(boundsMin[k],p[k]);boundsMax[k]=Math.max(boundsMax[k],p[k]);}
    }
    let indices;
    if(prim.indices!==undefined)indices=Array.from(readAccessor(prim.indices,1,true).data);
    else indices=Array.from({length:sourcePos.length/3},(_,i)=>i);
    const normalsSource=prim.attributes.NORMAL===undefined?null:readAccessor(prim.attributes.NORMAL,3,false).data;
    let normals;
    if(normalsSource){
     normals=new Float32Array(normalsSource.length);
     for(let i=0;i<normalsSource.length;i+=3){const n=transformDirection(world,[normalsSource[i],normalsSource[i+1],normalsSource[i+2]]);normals.set(n,i);}
    }else normals=normalFromGeometry(positions,indices);
    const uvSource=prim.attributes.TEXCOORD_0===undefined?null:readAccessor(prim.attributes.TEXCOORD_0,2,false).data;
    const uv=uvSource||new Float32Array((positions.length/3)*2);
    const material=(doc.materials||[])[prim.material]||{};
    const pbr=material.pbrMetallicRoughness||{};
    const factor=pbr.baseColorFactor||[0.72,0.78,0.72,1];
    const textureIndex=pbr.baseColorTexture?pbr.baseColorTexture.index:null;
    const textureSource=textureIndex===null?null:(doc.textures||[])[textureIndex];
    primitives.push({positions,normals,uv,indices,materialColor:factor,textureSource});
   }
  }
  function walk(nodeIndex,parent,depth){
   if(depth>80||primitives.length>1800)return;
   const node=(doc.nodes||[])[nodeIndex];if(!node)return;
   const world=multiply(parent,nodeMatrix(node));
   if(node.mesh!==undefined)includeMesh(node.mesh,world);
   for(const child of node.children||[])walk(child,world,depth+1);
  }
  if(roots.length)for(const root of roots)walk(root,identity(),0);
  else (doc.meshes||[]).forEach((m,i)=>includeMesh(i,identity()));
  if(!primitives.length||!Number.isFinite(boundsMin[0]))throw new Error("No se encontraron mallas estáticas triangulares compatibles.");
  const center=boundsMin.map((v,i)=>(v+boundsMax[i])*0.5);
  const radius=Math.max(0.001,Math.hypot(boundsMax[0]-boundsMin[0],boundsMax[1]-boundsMin[1],boundsMax[2]-boundsMin[2])*0.5);
  function shader(type,source){
   const s=gl.createShader(type);gl.shaderSource(s,source);gl.compileShader(s);
   if(!gl.getShaderParameter(s,gl.COMPILE_STATUS))throw new Error(gl.getShaderInfoLog(s)||"Error de shader.");
   return s;
  }
  const vs=shader(gl.VERTEX_SHADER,"#version 300 es\nin vec3 aPosition;in vec3 aNormal;in vec2 aUv;uniform float uX;uniform float uY;uniform float uDistance;uniform float uAspect;uniform float uFocal;uniform float uNear;uniform float uFar;uniform vec3 uCenter;out vec3 vNormal;out vec2 vUv;void main(){vec3 p=aPosition-uCenter;float cy=cos(uY),sy=sin(uY),cx=cos(uX),sx=sin(uX);p=vec3(cy*p.x+sy*p.z,p.y,-sy*p.x+cy*p.z);p=vec3(p.x,cx*p.y-sx*p.z,sx*p.y+cx*p.z);vec3 n=aNormal;n=vec3(cy*n.x+sy*n.z,n.y,-sy*n.x+cy*n.z);n=vec3(n.x,cx*n.y-sx*n.z,sx*n.y+cx*n.z);p.z-=uDistance;float z=((uFar+uNear)/(uNear-uFar))*p.z+(2.0*uFar*uNear/(uNear-uFar));gl_Position=vec4(p.x*uFocal/uAspect,p.y*uFocal,z,-p.z);vNormal=n;vUv=aUv;}");
  const fs=shader(gl.FRAGMENT_SHADER,"#version 300 es\nprecision highp float;in vec3 vNormal;in vec2 vUv;uniform vec4 uColor;uniform sampler2D uTexture;uniform int uHasTexture;out vec4 outColor;void main(){vec4 c=uColor;if(uHasTexture==1)c*=texture(uTexture,vUv);float l=0.30+0.70*max(dot(normalize(vNormal),normalize(vec3(-0.35,0.75,0.55))),0.0);outColor=vec4(c.rgb*l,c.a);}");
  const program=gl.createProgram();gl.attachShader(program,vs);gl.attachShader(program,fs);gl.linkProgram(program);
  if(!gl.getProgramParameter(program,gl.LINK_STATUS))throw new Error(gl.getProgramInfoLog(program)||"No se pudo iniciar el visor.");
  gl.useProgram(program);
  const loc={p:gl.getAttribLocation(program,"aPosition"),n:gl.getAttribLocation(program,"aNormal"),uv:gl.getAttribLocation(program,"aUv"),x:gl.getUniformLocation(program,"uX"),y:gl.getUniformLocation(program,"uY"),d:gl.getUniformLocation(program,"uDistance"),a:gl.getUniformLocation(program,"uAspect"),f:gl.getUniformLocation(program,"uFocal"),near:gl.getUniformLocation(program,"uNear"),far:gl.getUniformLocation(program,"uFar"),center:gl.getUniformLocation(program,"uCenter"),color:gl.getUniformLocation(program,"uColor"),tex:gl.getUniformLocation(program,"uTexture"),has:gl.getUniformLocation(program,"uHasTexture")};
  async function loadTexture(texture){
   if(!texture)return null;
   const image=doc.images&&doc.images[texture.source];if(!image)return null;
   let blob;
   if(image.bufferView!==undefined){
    const view=doc.bufferViews[image.bufferView];if(!view)return null;
    const start=view.byteOffset||0;blob=new Blob([bytes.slice(start,start+view.byteLength)],{type:image.mimeType||"image/png"});
   }else if(image.uri&&image.uri.startsWith("data:")){
    const split=image.uri.split(",");const mime=(split[0].match(/data:([^;]+)/)||[])[1]||"image/png";
    const binary=atob(split[1]);const arr=new Uint8Array(binary.length);for(let i=0;i<binary.length;i++)arr[i]=binary.charCodeAt(i);blob=new Blob([arr],{type:mime});
   }else return null;
   const url=URL.createObjectURL(blob),img=new Image();
   try{await new Promise((resolve,reject)=>{img.onload=resolve;img.onerror=()=>reject(new Error("No se pudo decodificar una textura."));img.src=url;});}
   finally{URL.revokeObjectURL(url);}
   const t=gl.createTexture();gl.bindTexture(gl.TEXTURE_2D,t);gl.pixelStorei(gl.UNPACK_FLIP_Y_WEBGL,false);gl.texImage2D(gl.TEXTURE_2D,0,gl.RGBA,gl.RGBA,gl.UNSIGNED_BYTE,img);
   const sampler=(doc.samplers||[])[texture.sampler]||{};
   const wrap={33071:gl.CLAMP_TO_EDGE,33648:gl.MIRRORED_REPEAT,10497:gl.REPEAT};
   const filter={9728:gl.NEAREST,9729:gl.LINEAR,9984:gl.NEAREST_MIPMAP_NEAREST,9985:gl.LINEAR_MIPMAP_NEAREST,9986:gl.NEAREST_MIPMAP_LINEAR,9987:gl.LINEAR_MIPMAP_LINEAR};
   gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_S,wrap[sampler.wrapS]||gl.REPEAT);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_WRAP_T,wrap[sampler.wrapT]||gl.REPEAT);
   const min=filter[sampler.minFilter]||gl.LINEAR_MIPMAP_LINEAR;gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MIN_FILTER,min);gl.texParameteri(gl.TEXTURE_2D,gl.TEXTURE_MAG_FILTER,filter[sampler.magFilter]||gl.LINEAR);
   if(min===gl.NEAREST_MIPMAP_NEAREST||min===gl.LINEAR_MIPMAP_NEAREST||min===gl.NEAREST_MIPMAP_LINEAR||min===gl.LINEAR_MIPMAP_LINEAR)gl.generateMipmap(gl.TEXTURE_2D);
   return t;
  }
  const textureCache=new Map();
  const gpu=[];
  for(const item of primitives){
   const makeBuffer=function(target,data){const b=gl.createBuffer();gl.bindBuffer(target,b);gl.bufferData(target,data,gl.STATIC_DRAW);return b;};
   const p=makeBuffer(gl.ARRAY_BUFFER,item.positions),n=makeBuffer(gl.ARRAY_BUFFER,item.normals),u=makeBuffer(gl.ARRAY_BUFFER,item.uv);
   const indexArray=new Uint32Array(item.indices);
   const ix=makeBuffer(gl.ELEMENT_ARRAY_BUFFER,indexArray);
   let texture=null;
   if(item.textureSource){
    const key=item.textureSource.source;
    if(textureCache.has(key))texture=textureCache.get(key);
    else{texture=await loadTexture(item.textureSource);textureCache.set(key,texture);}
   }
   gpu.push({p,n,u,ix,count:indexArray.length,color:item.materialColor,texture});
  }
  let rx=-0.18,ry=0.58,zoom=1,drag=false,lastX=0,lastY=0;
  const canvas=document.getElementById("view");
  function draw(){
   const w=Math.max(1,canvas.clientWidth),h=Math.max(1,canvas.clientHeight),dpr=Math.min(window.devicePixelRatio||1,1.6);
   const cw=Math.floor(w*dpr),ch=Math.floor(h*dpr);
   if(canvas.width!==cw||canvas.height!==ch){canvas.width=cw;canvas.height=ch;}
   gl.viewport(0,0,cw,ch);gl.clearColor(0.055,0.075,0.055,1);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);gl.enable(gl.DEPTH_TEST);gl.enable(gl.BLEND);gl.blendFunc(gl.SRC_ALPHA,gl.ONE_MINUS_SRC_ALPHA);gl.disable(gl.CULL_FACE);
   gl.useProgram(program);
   const focal=1/Math.tan(0.46),distance=radius*3.2/zoom,near=Math.max(0.001,radius*0.001),far=radius*30;
   gl.uniform1f(loc.x,rx);gl.uniform1f(loc.y,ry);gl.uniform1f(loc.d,distance);gl.uniform1f(loc.a,cw/ch);gl.uniform1f(loc.f,focal);gl.uniform1f(loc.near,near);gl.uniform1f(loc.far,far);gl.uniform3fv(loc.center,center);
   for(const item of gpu){
    gl.bindBuffer(gl.ARRAY_BUFFER,item.p);gl.enableVertexAttribArray(loc.p);gl.vertexAttribPointer(loc.p,3,gl.FLOAT,false,0,0);
    gl.bindBuffer(gl.ARRAY_BUFFER,item.n);gl.enableVertexAttribArray(loc.n);gl.vertexAttribPointer(loc.n,3,gl.FLOAT,false,0,0);
    gl.bindBuffer(gl.ARRAY_BUFFER,item.u);gl.enableVertexAttribArray(loc.uv);gl.vertexAttribPointer(loc.uv,2,gl.FLOAT,false,0,0);
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,item.ix);gl.uniform4fv(loc.color,item.color);gl.uniform1i(loc.has,item.texture?1:0);gl.activeTexture(gl.TEXTURE0);gl.bindTexture(gl.TEXTURE_2D,item.texture);gl.uniform1i(loc.tex,0);
    gl.drawElements(gl.TRIANGLES,item.count,gl.UNSIGNED_INT,0);
   }
   requestAnimationFrame(draw);
  }
  canvas.addEventListener("pointerdown",function(e){drag=true;lastX=e.clientX;lastY=e.clientY;canvas.setPointerCapture(e.pointerId);});
  canvas.addEventListener("pointerup",function(){drag=false;});canvas.addEventListener("pointercancel",function(){drag=false;});
  canvas.addEventListener("pointermove",function(e){if(!drag)return;ry+=(e.clientX-lastX)*0.009;rx+=(e.clientY-lastY)*0.009;rx=Math.max(-1.52,Math.min(1.52,rx));lastX=e.clientX;lastY=e.clientY;});
  canvas.addEventListener("wheel",function(e){zoom=Math.max(0.55,Math.min(4.5,zoom*(e.deltaY>0?0.9:1.1)));});
  document.getElementById("plus").addEventListener("click",function(){zoom=Math.min(4.5,zoom*1.18);});
  document.getElementById("minus").addEventListener("click",function(){zoom=Math.max(0.55,zoom/1.18);});
  document.getElementById("reset").addEventListener("click",function(){rx=-0.18;ry=0.58;zoom=1;});
  document.getElementById("bar").textContent="VISOR 3D · "+primitives.length+" secciones";
  hint.textContent="Arrastra para girar · + / − para zoom · colores y texturas GLB compatibles. Pose estática; sin reproducción de animaciones.";
  draw();
 }catch(e){fail(e&&e.message?e.message:String(e));}
})();
</script>
</body>
</html>
""";

    public GlbPreviewPage(string filePath)
    {
        Title = "Visor 3D";
        BackgroundColor = Color.FromArgb("#101510");

        if (!File.Exists(filePath))
            throw new FileNotFoundException("No se encontró el archivo GLB.", filePath);

        var fileInfo = new FileInfo(filePath);
        if (fileInfo.Length > 24L * 1024 * 1024)
            throw new InvalidOperationException("El modelo supera 24 MB. Exporta un LOD más ligero para evitar un consumo excesivo de memoria en el teléfono.");

        var bytes = File.ReadAllBytes(filePath);
        var html = ViewerHtml.Replace("__GLB_BASE64__", Convert.ToBase64String(bytes));

        Content = new Grid
        {
            Children =
            {
                new WebView { Source = new HtmlWebViewSource { Html = html } }
            }
        };
    }
}
