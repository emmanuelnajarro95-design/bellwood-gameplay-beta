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
#bar{position:absolute;top:0;left:0;right:0;padding:12px;background:#192519dd;z-index:2;font-size:13px}
#view{width:100%;height:100%;display:block;touch-action:none}
#hint{position:absolute;bottom:12px;left:12px;right:12px;background:#192519dd;padding:10px;border-radius:10px;font-size:12px}
#error{color:#ffb1a8}\n#zoom{position:absolute;right:12px;top:62px;z-index:3;display:flex;gap:8px}\n#zoom button{width:42px;height:42px;border:0;border-radius:10px;background:#78D95F;color:#0A1408;font-size:22px;font-weight:bold}
</style>
</head>
<body>
<div id="bar">VISOR 3D · GLB / geometría estática</div>
<canvas id="view"></canvas>
<div id="zoom"><button id="plus">+</button><button id="minus">−</button></div>\n<div id="hint">Arrastra para girar · usa + / − para acercar · este visor inicial muestra geometría estática, sin esqueletos ni animaciones.</div>
<script>
(() => {
 const b64 = "__GLB_BASE64__";
 const error = (msg) => { document.getElementById("hint").innerHTML = '<span id="error">'+msg+'</span>'; };
 try {
  const bytes = Uint8Array.from(atob(b64), c => c.charCodeAt(0));
  const dv = new DataView(bytes.buffer);
  if (dv.getUint32(0,true) !== 0x46546c67) throw new Error("El archivo no tiene cabecera GLB válida.");
  let offset = 12, doc = null, bin = null;
  while (offset + 8 <= bytes.length) {
   const size = dv.getUint32(offset,true), type = dv.getUint32(offset+4,true);
   offset += 8;
   if (offset + size > bytes.length) throw new Error("Chunk GLB incompleto.");
   if (type === 0x4e4f534a) doc = JSON.parse(new TextDecoder().decode(bytes.slice(offset,offset+size)).replace(/\0+$/,"").trim());
   if (type === 0x004e4942) bin = bytes.slice(offset,offset+size);
   offset += size;
  }
  if (!doc || !bin) throw new Error("El GLB no contiene JSON y geometría BIN.");
  const gl = document.getElementById("view").getContext("webgl2",{antialias:true,alpha:false});
  if (!gl) throw new Error("Este WebView no ofrece WebGL 2 en este dispositivo.");
  const shader = (type, source) => {
   const s=gl.createShader(type); gl.shaderSource(s,source); gl.compileShader(s);
   if(!gl.getShaderParameter(s,gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(s)||"Error de shader.");
   return s;
  };
  const vs = shader(gl.VERTEX_SHADER, `#version 300 es
   in vec3 aPosition;
   uniform float uX; uniform float uY; uniform float uScale; uniform vec3 uCenter;
   out float vLight;
   void main(){
    vec3 p=(aPosition-uCenter)*uScale;
    float cy=cos(uY), sy=sin(uY), cx=cos(uX), sx=sin(uX);
    p=vec3(cy*p.x+sy*p.z,p.y,-sy*p.x+cy*p.z);
    p=vec3(p.x,cx*p.y-sx*p.z,sx*p.y+cx*p.z);
    gl_Position=vec4(p.x*0.90,p.y*0.90,p.z*0.25,1.0);
    vLight=0.58+0.42*max(0.0,normalize(vec3(0.3,0.7,1.0)).z);
   }`);
  const fs = shader(gl.FRAGMENT_SHADER, `#version 300 es
   precision highp float; in float vLight; out vec4 outColor;
   void main(){ outColor=vec4(vec3(0.42,0.86,0.40)*vLight,1.0); }`);
  const program=gl.createProgram(); gl.attachShader(program,vs); gl.attachShader(program,fs); gl.linkProgram(program);
  if(!gl.getProgramParameter(program,gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(program)||"No se pudo crear el visor.");
  gl.useProgram(program);
  const loc={p:gl.getAttribLocation(program,"aPosition"),
   x:gl.getUniformLocation(program,"uX"),y:gl.getUniformLocation(program,"uY"),
   s:gl.getUniformLocation(program,"uScale"),c:gl.getUniformLocation(program,"uCenter")};
  const readAccessor=(index, expected) => {
   const a=doc.accessors[index], view=doc.bufferViews[a.bufferView];
   if(!a||!view) throw new Error("Accessor GLB inválido.");
   const comp={5121:1,5123:2,5125:4,5126:4}[a.componentType];
   const count={SCALAR:1,VEC2:2,VEC3:3,VEC4:4}[a.type];
   if(!comp||!count|| (expected && count!==expected)) throw new Error("Tipo de atributo GLB no compatible.");
   const stride=view.byteStride||comp*count;
   const start=(view.byteOffset||0)+(a.byteOffset||0);
   const out=new (a.componentType===5126?Float32Array:(a.componentType===5125?Uint32Array:(a.componentType===5123?Uint16Array:Uint8Array)))(a.count*count);
   for(let i=0;i<a.count;i++) for(let j=0;j<count;j++){
    const pos=start+i*stride+j*comp;
    out[i*count+j]=a.componentType===5126?dv.getFloat32(pos,true):
     (a.componentType===5125?dv.getUint32(pos,true):(a.componentType===5123?dv.getUint16(pos,true):dv.getUint8(pos)));
   }
   return {data:out,count:a.count,component:a.componentType};
  };
  const primitives=[];
  let min=[Infinity,Infinity,Infinity],max=[-Infinity,-Infinity,-Infinity];
  for(const mesh of (doc.meshes||[])) for(const prim of (mesh.primitives||[])){
   const pos=readAccessor(prim.attributes.POSITION,3);
   for(let i=0;i<pos.data.length;i+=3) for(let k=0;k<3;k++){min[k]=Math.min(min[k],pos.data[i+k]);max[k]=Math.max(max[k],pos.data[i+k]);}
   const normalIndex=prim.attributes.NORMAL;
   const normals=normalIndex===undefined?null:readAccessor(normalIndex,3);
   const inds=prim.indices===undefined?null:readAccessor(prim.indices,1);
   primitives.push({pos,inds,mode:prim.mode===undefined?4:prim.mode});
  }
  if(!primitives.length) throw new Error("No se encontró geometría de malla en el GLB.");
  const center=min.map((v,i)=>(v+max[i])*0.5);
  const span=Math.max(max[0]-min[0],max[1]-min[1],max[2]-min[2],0.001);
  const scale=1.65/span;
  const gpu=primitives.map(item=>{
   const p=gl.createBuffer(); gl.bindBuffer(gl.ARRAY_BUFFER,p); gl.bufferData(gl.ARRAY_BUFFER,item.pos.data,gl.STATIC_DRAW);
   let n=null;if(item.normals){n=gl.createBuffer();gl.bindBuffer(gl.ARRAY_BUFFER,n);gl.bufferData(gl.ARRAY_BUFFER,item.normals.data,gl.STATIC_DRAW);}
   let ix=null,itype=null,icount=0;
   if(item.inds){ix=gl.createBuffer();gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,ix);gl.bufferData(gl.ELEMENT_ARRAY_BUFFER,item.inds.data,gl.STATIC_DRAW);icount=item.inds.data.length;itype={5121:gl.UNSIGNED_BYTE,5123:gl.UNSIGNED_SHORT,5125:gl.UNSIGNED_INT}[item.inds.component];}
   return {p,ix,icount,itype,count:item.pos.count,mode:item.mode};
  });
  let rx=-0.20,ry=0.65,zoom=1,drag=false,lx=0,ly=0;
  const canvas=document.getElementById("view");
  function draw(){
   const w=canvas.clientWidth,h=canvas.clientHeight;
   if(canvas.width!==w*devicePixelRatio||canvas.height!==h*devicePixelRatio){canvas.width=w*devicePixelRatio;canvas.height=h*devicePixelRatio;}
   gl.viewport(0,0,canvas.width,canvas.height); gl.enable(gl.DEPTH_TEST); gl.clearColor(0.06,0.08,0.06,1); gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
   gl.useProgram(program);gl.uniform1f(loc.x,rx);gl.uniform1f(loc.y,ry);gl.uniform1f(loc.s,scale*zoom);gl.uniform3fv(loc.c,center);
   for(const item of gpu){
    gl.bindBuffer(gl.ARRAY_BUFFER,item.p);gl.enableVertexAttribArray(loc.p);gl.vertexAttribPointer(loc.p,3,gl.FLOAT,false,0,0);
    if(item.n){gl.bindBuffer(gl.ARRAY_BUFFER,item.n);gl.enableVertexAttribArray(loc.n);gl.vertexAttribPointer(loc.n,3,gl.FLOAT,false,0,0);}
    else{gl.disableVertexAttribArray(loc.n);gl.vertexAttrib3f(loc.n,0,0,1);}
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER,item.ix);
    if(item.ix)gl.drawElements(item.mode===4?gl.TRIANGLES:item.mode===1?gl.LINES:gl.TRIANGLES,item.icount,item.itype,0);
    else gl.drawArrays(item.mode===4?gl.TRIANGLES:item.mode===1?gl.LINES:gl.TRIANGLES,0,item.count);
   }
   requestAnimationFrame(draw);
  }
  canvas.addEventListener("pointerdown",e=>{drag=true;lx=e.clientX;ly=e.clientY;canvas.setPointerCapture(e.pointerId);});
  canvas.addEventListener("pointerup",()=>drag=false);canvas.addEventListener("pointercancel",()=>drag=false);
  canvas.addEventListener("pointermove",e=>{if(!drag)return;ry+=(e.clientX-lx)*0.01;rx+=(e.clientY-ly)*0.01;lx=e.clientX;ly=e.clientY;});
  canvas.addEventListener("wheel",e=>{zoom=Math.max(0.4,Math.min(3.5,zoom*(e.deltaY>0?0.9:1.1)));});
  document.getElementById("bar").textContent="VISOR 3D · "+primitives.length+" pieza(s) de geometría";
  draw();
 } catch(e){error(e.message||String(e));}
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
        if (fileInfo.Length > 48L * 1024 * 1024)
            throw new InvalidOperationException("El GLB supera 48 MB. Exporta un LOD más ligero para previsualizarlo en el teléfono.");

        var bytes = File.ReadAllBytes(filePath);
        var html = ViewerHtml.Replace("__GLB_BASE64__", Convert.ToBase64String(bytes));

        var webView = new WebView
        {
            Source = new HtmlWebViewSource { Html = html }
        };

        Content = new Grid
        {
            Children = { webView }
        };
    }
}
