using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Blueprinter;
using Object=UnityEngine.Object;

public static class VeilBuild {
 const string root="Assets/Blueprinter/Mods/Veil/";
 const string game="Assets/Blueprinter/_donotship/";
 const string key="umbra_veil_09";
 static GameObject craft;
 static Material skin, graphite, pearl, optic, light;
 static List<Renderer> exterior=new List<Renderer>();
 static T Save<T>(T o,string n) where T:Object {
  o.name=n; AssetDatabase.CreateAsset(o,root+n+(o is Material?".mat":".asset")); return o;
 }
 static void Set(Object o,string k,object v){
  var so=new SerializedObject(o);var p=so.FindProperty(k);
  if(p==null)throw new Exception("Missing "+k);
  if(v is string s)p.stringValue=s;
  else if(v is int i)p.intValue=i;
  else if(v is float f)p.floatValue=f;
  else if(v is Vector3 pos)p.vector3Value=pos;
  else if(v is bool b)p.boolValue=b;
  else p.objectReferenceValue=(Object)v;
  so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(o);
 }
 static Material Coat(string name,Color c,float metal,float smooth,Texture t=null,bool emit=false){
  var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
  m.SetColor("_BaseColor",c);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
  if(t)m.SetTexture("_BaseMap",t);
  if(emit){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",new Color(2.1f,.22f,5.4f));m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;}
  return Save(m,name);
 }
 static Texture2D Map(string key,bool linear){
  var t=new Texture2D(2,2,TextureFormat.RGBA32,true,linear);
  if(!t.LoadImage(File.ReadAllBytes("VeilMaps/"+key+".png")))throw new IOException(key);
  t.wrapMode=TextureWrapMode.Clamp;t.anisoLevel=8;t.filterMode=FilterMode.Trilinear;
  if(key=="Relief"){
   var pix=t.GetPixels32();
   for(int i=0;i<pix.Length;i++){pix[i].a=pix[i].r;pix[i].r=255;}
   t.SetPixels32(pix);
  }
  t.Apply();t.Compress(true);return Save(t,key);
 }
 static void Finish(){
  var tex=Map("Alloy",false);var relief=Map("Relief",true);var finish=Map("Finish",true);var flux=Map("Flux",false);
  skin=Coat("Ceramic",new Color(.88f,.89f,.93f),.76f,1,tex);
  graphite=Coat("Ablator",new Color(.41f,.40f,.44f),.66f,.88f,tex);
  pearl=Coat("Vanadium",new Color(1.13f,1.13f,1.19f),.87f,1,tex);
  optic=Coat("Lens",new Color(.10f,.23f,.25f),.69f,.91f);
  light=Coat("Corona",new Color(.67f,.32f,.95f),.24f,.84f,null,true);
  foreach(var m in new[]{skin,graphite,pearl}){
   m.SetTexture("_BumpMap",relief);m.SetFloat("_BumpScale",.72f);
   m.SetTexture("_MetallicGlossMap",finish);m.SetTexture("_OcclusionMap",finish);
   m.SetTexture("_EmissionMap",flux);m.SetColor("_EmissionColor",new Color(2.8f,.3f,6.2f));
   foreach(var k in new[]{"_NORMALMAP","_METALLICSPECGLOSSMAP","_OCCLUSIONMAP","_EMISSION"})m.EnableKeyword(k);
   m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
   EditorUtility.SetDirty(m);
  }
 }
 // Bevel each chine, then split edges for crisp planar highlights.
 static Mesh Facet(Transform parent,string name,float[] s,float side){
  var corners=new[]{new Vector2(1,.05f),new Vector2(.61f,.78f),new Vector2(.24f,1),new Vector2(-.24f,1),new Vector2(-.61f,.78f),new Vector2(-1,.05f),new Vector2(-.58f,-.78f),new Vector2(-.28f,-1),new Vector2(.28f,-1),new Vector2(.58f,-.78f)};
  if(name.StartsWith("Jet")||name.StartsWith("Corona")||name.StartsWith("Vane"))
   corners=new[]{new Vector2(1,0),new Vector2(.77f,1),new Vector2(-.77f,1),new Vector2(-1,0),new Vector2(-.77f,-1),new Vector2(.77f,-1)};
  var ring=new List<Vector2>();
  for(int i=0;i<corners.Length;i++){
   var b=corners[i];var a=corners[(i+corners.Length-1)%corners.Length];var c=corners[(i+1)%corners.Length];
   ring.Add(Vector2.Lerp(b,a,.037f));ring.Add(Vector2.Lerp(b,c,.037f));
  }
  int count=ring.Count,rows=s.Length/5;
  var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
  void Point(int k,Vector2 p){
   k*=5;var w=new Vector3(side*s[k+1]+p.x*s[k+3],s[k+2]+p.y*s[k+4],s[k]);
   v.Add(parent.InverseTransformPoint(craft.transform.TransformPoint(w)));
   uv.Add(new Vector2(.5f+w.x*140/1536,.5f+w.z*140/2048));
  }
  for(int j=0;j<rows-1;j++)for(int i=0;i<count;i++){
   int k=v.Count;var a=ring[i];var b=ring[(i+1)%count];
   Point(j,a);Point(j,b);Point(j+1,b);Point(j+1,a);
   tri.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
  }
  int cap=v.Count;
  for(int j=0;j<2;j++){
   int k=v.Count;Point(j*(rows-1),Vector2.zero);
   for(int i=0;i<count;i++)Point(j*(rows-1),ring[i]);
   for(int i=0;i<count;i++){
    int a=k+1+i,b=k+1+(i+1)%count;
    tri.AddRange(j==0?new[]{k,b,a}:new[]{k,a,b});
   }
  }
  var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();
  var ns=mesh.normals;
  for(int k=0;k<cap;k+=4){
   var n=Vector3.Cross(v[k+2]-v[k],v[k+3]-v[k+1]).normalized;
   for(int a=0;a<4;a++)ns[k+a]=n;
  }
  mesh.normals=ns;mesh.RecalculateTangents();mesh.RecalculateBounds();return Save(mesh,name);
 }
 static Mesh Loft(Transform parent,string name,float[] s,int count=40,float side=1){
  var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
  if(count>8)return Facet(parent,name,s,side);
  int rows=s.Length/5;
  for(int j=0;j<rows;j++){
   int k=j*5;
   for(int i=0;i<count;i++){
    float t=2*Mathf.PI*i/count, x=Mathf.Cos(t),y=Mathf.Sin(t);
    float blade=Mathf.Sign(y)*Mathf.Pow(Mathf.Abs(y),1.36f);
    var pt=new Vector3(side*s[k+1]+s[k+3]*x,s[k+2]+s[k+4]*blade,s[k]);
    v.Add(parent.InverseTransformPoint(craft.transform.TransformPoint(pt)));
    uv.Add(new Vector2(.5f+pt.x*140/1536,.5f+pt.z*140/2048));
    if(j==0)continue;
    int p=(j-1)*count+i,q=(j-1)*count+(i+1)%count;
    tri.AddRange(new[]{p,q,p+count,q,q+count,p+count});
   }
  }
  int last=(rows-1)*count;
  // Split caps from the sides, avoiding fan bias in the skin normals.
  int end=v.Count;
  for(int k=0;k<2;k++)for(int i=0;i<count;i++){v.Add(v[k*last+i]);uv.Add(uv[k*last+i]);}
  for(int i=1;i<count-1;i++)tri.AddRange(new[]{end,end+i+1,end+i,end+count,end+count+i,end+count+i+1});
  var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);
  mesh.RecalculateNormals();
  mesh.RecalculateTangents();mesh.RecalculateBounds();
  return Save(mesh,name);
 }
 static void Panel(Transform parent,string name,Material mat,float[] s,float side=1){
  var obj=new GameObject(name);obj.layer=parent.gameObject.layer;obj.transform.SetParent(parent,false);
  obj.AddComponent<MeshFilter>().sharedMesh=Loft(obj.transform,name,s,24,side);
  var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=mat;exterior.Add(r);
 }

 static MonoBehaviour Shell(Transform t)=>t.GetComponents<MonoBehaviour>().First(c=>c&&c.GetType().Name=="AeroPart");
 static float Read(Component c,string key)=>new SerializedObject(c).FindProperty(key).floatValue;
 static float[] Slice(float[] shape,float lo,float hi){
  var r=new List<float>();
  void Edge(float z){
   int a=0;while(a+10<shape.Length&&shape[a+5]<z)a+=5;
   float f=Mathf.InverseLerp(shape[a],shape[a+5],z);
   r.Add(z);for(int k=1;k<5;k++)r.Add(Mathf.Lerp(shape[a+k],shape[a+5+k],f));
  }
  Edge(lo);for(int a=0;a<shape.Length;a+=5)if(shape[a]>lo+.0001f&&shape[a]<hi-.0001f)r.AddRange(shape.Skip(a).Take(5));
  Edge(hi);return r.ToArray();
 }
 // Split the actual skin and convex collision envelope, conserving total mass and lift.
 static float[] Divide(Transform parent,string id,Material mat,float[] s,float side){
  float[] limits;int main=1;
  if(id=="Core")limits=new[]{-2.9f};
  else if(id=="engine")limits=new[]{-4.97f};
  else if(id=="cockpit_F"){limits=new[]{4.1f,5.63f};main=0;}
  else if(id.StartsWith("wing"))limits=new[]{-2.7f,.84f,3.21f};
  else if(id.StartsWith("fin"))limits=new[]{-4.19f,.63f};
  else if(id.StartsWith("intake"))limits=new[]{-2.68f,1.46f};
  else if(id.StartsWith("Trailing"))limits=new[]{-5.21f};
  else limits=new[]{-2.11f};
  var cuts=new List<float>{s[0]};cuts.AddRange(limits);cuts.Add(s[s.Length-5]);
  var donor=Shell(parent);float mass=Read(donor,"mass"),area=Read(donor,"wingArea");
  float ratio=.32f/(cuts.Count-2);Set(donor,"mass",mass*.68f);Set(donor,"wingArea",area*.68f);
  for(int k=0;k<cuts.Count-1;k++){
   if(k==main)continue;
   string name=id+"_Cell"+k;
   var seg=Slice(s,cuts[k],cuts[k+1]);
   Panel(parent,name,mat,seg,side);
   var child=parent.Find(name);var model=child.GetComponent<MeshFilter>().sharedMesh;
   var ctr=model.bounds.center;child.localPosition=ctr;
   model.vertices=model.vertices.Select(v=>v-ctr).ToArray();model.RecalculateBounds();EditorUtility.SetDirty(model);
   var part=child.gameObject.AddComponent(donor.GetType());
   var src=craft.GetComponentsInChildren<MonoBehaviour>(true).First(x=>x&&x.name=="wing_R"&&x.GetType().Name=="AeroPart");
   EditorUtility.CopySerialized(src,part);
   Set(part,"mass",mass*ratio);Set(part,"wingArea",area*ratio);Set(part,"dragArea",0f);
   Set(part,"centerOfLift",Vector3.zero);Set(part,"structuralThreshold",23f);
   Set(part,"armorProperties.pierceTolerance",14f);Set(part,"armorProperties.blastTolerance",29f);
   Set(part,"joints.Array.data[0].connectedPart",donor);
   Set(part,"joints.Array.data[0].breakForce",Mathf.Max(350000,mass*ratio*1080));
   Set(part,"joints.Array.data[0].breakTorque",Mathf.Max(350000,mass*ratio*1000));
   var col=child.gameObject.AddComponent<MeshCollider>();col.sharedMesh=Loft(child,name+"Bounds",seg,8,side);col.convex=true;
   Structure(child,name,seg,side);
  }
  return Slice(s,cuts[main],cuts[main+1]);
 }

 static void Segment(Transform t,string n,Material mat,float[] shape,float side,float area){
  var donor=t.GetComponents<MonoBehaviour>().First(c=>c&&c.GetType().Name=="AeroPart");
  Panel(t,n,mat,shape,side);
  var child=t.Find(n);
  var center=child.GetComponent<MeshFilter>().sharedMesh.bounds.center;
  child.localPosition=center;
  var model=child.GetComponent<MeshFilter>().sharedMesh;model.vertices=model.vertices.Select(v=>v-center).ToArray();model.RecalculateBounds();EditorUtility.SetDirty(model);
  var part=child.gameObject.AddComponent(donor.GetType());
  EditorUtility.CopySerialized(donor,part);
  Set(part,"centerOfLift",Vector3.zero);Set(part,"mass",800f);Set(part,"wingArea",area);Set(part,"dragArea",0f);
  Set(part,"structuralThreshold",32f);Set(part,"armorProperties.pierceTolerance",10f);
  Set(part,"armorProperties.blastTolerance",22f);
  Set(part,"joints.Array.data[0].connectedPart",donor);
  Set(part,"joints.Array.data[0].breakForce",500000f);
  Set(part,"joints.Array.data[0].breakTorque",460000f);
  shape=Divide(child,n,mat,shape,side);
  child.GetComponent<MeshFilter>().sharedMesh=Loft(child,n+"Plate",shape,24,side);
  Structure(child,n,shape,side);var collider=child.gameObject.AddComponent<MeshCollider>();
  collider.sharedMesh=Loft(child,n+"Bounds",shape,8,side);collider.convex=true;
 }
 // One batched mesh per structure/material per detachable part.
 sealed class Lattice {
  readonly Transform parent;
  readonly List<Vector3> v=new List<Vector3>();
  readonly List<Vector2> uv=new List<Vector2>();
  readonly List<int> tri=new List<int>();
  public Lattice(Transform t){parent=t;}
  void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
   int i=v.Count;
   foreach(var x in new[]{a,b,c,d}){
    v.Add(parent.InverseTransformPoint(craft.transform.TransformPoint(x)));
    uv.Add(new Vector2(.5f+x.x*.09f,.5f+x.z*.067f));
   }
   tri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
  }
  public void Bar(Vector3 p,Vector3 q,float w,float h=0){
   var z=(q-p).normalized;if(z.sqrMagnitude<.1f)return;
   var u=Vector3.Cross(Mathf.Abs(z.y)>.95f?Vector3.right:Vector3.up,z).normalized*w;
   var b=Vector3.Cross(z,u.normalized)*(h>0?h:w);
   var e=new[]{u+b,-u+b,-u-b,u-b};
   for(int j=0;j<4;j++){var a=e[j];var c=e[(j+1)%4];Quad(p+a,p+c,q+c,q+a);}
   Quad(p+e[3],p+e[2],p+e[1],p+e[0]);Quad(q+e[0],q+e[1],q+e[2],q+e[3]);
  }
  public void Store(string n,Material m){
   if(v.Count==0)return;
   var mesh=new Mesh();mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
   var o=new GameObject(n);o.layer=parent.gameObject.layer;o.transform.SetParent(parent,false);
   o.AddComponent<MeshFilter>().sharedMesh=Save(mesh,n);var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=m;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   exterior.Add(r);
  }
 }
 static Material rail,bank;
 static void Structure(Transform t,string id,float[] s,float sign){
  var frame=new Lattice(t);var boxes=new Lattice(t);var grid=new Lattice(t);
  var rows=new List<Vector4>();var zs=new List<float>();
  int last=s.Length/5-1;
  for(int j=0;j<last;j++){
   int k=j*5;int n=Mathf.Max(2,Mathf.CeilToInt((s[k+5]-s[k])/.46f));
   for(int i=0;i<n;i++){
    float f=i/(float)n;float A(int a)=>Mathf.Lerp(s[k+a],s[k+a+5],f);
    rows.Add(new Vector4(sign*A(1),A(2),A(3),A(4)));zs.Add(A(0));
   }
  }
  rows.Add(new Vector4(sign*s[last*5+1],s[last*5+2],s[last*5+3],s[last*5+4]));zs.Add(s[last*5]);
  Vector3 P(int j,float x,float y){
   var a=rows[j];return new Vector3(a.x+x*a.z,a.y+y*a.w,zs[j]);
  }
  var outline=new[]{new Vector2(-.86f,0),new Vector2(-.52f,.59f),new Vector2(0,.85f),new Vector2(.52f,.59f),new Vector2(.86f,0),new Vector2(.5f,-.57f),new Vector2(0,-.79f),new Vector2(-.5f,-.57f)};
  Vector3 Ring(int j,int i)=>P(j,outline[i%8].x,outline[i%8].y);
  for(int j=1;j<rows.Count;j++){
   float w=Mathf.Clamp(Mathf.Min(rows[j].z,rows[j].w)*.067f,.005f,.031f);
   for(int i=0;i<8;i++){
    frame.Bar(Ring(j,i),Ring(j,i+1),w);
    if(j<2)continue;
    frame.Bar(Ring(j-1,i),Ring(j,i),w*.68f);
    if((i+j)%2==0)frame.Bar(Ring(j-1,i),Ring(j,i+1),w*.49f);
   }
   if(j<2)continue;
   foreach(float side in new[]{-1f,1f}){
    float off=side*.34f;
    var a=P(j-1,off,.23f);var b=P(j,off,.23f);
    float width=Mathf.Min(rows[j-1].z,rows[j].z)*.146f;
    boxes.Bar(Vector3.Lerp(a,b,.05f),Vector3.Lerp(a,b,.95f),width,w*2.4f);
    grid.Bar(P(j-1,off,.43f),P(j,off,.43f),w*.6f);
    grid.Bar(P(j-1,off,-.4f),P(j,off,-.4f),w*.54f);
    if(j%2==0)grid.Bar(P(j,off,.43f),P(j,side*.67f,.29f),w*.45f);
    for(int k=1;k<4;k++){
     var center=Vector3.Lerp(a,b,k*.22f)+Vector3.up*w*2.45f;
     frame.Bar(center-Vector3.right*width*.74f,center+Vector3.right*width*.74f,w*.32f);
    }
   }
   frame.Bar(P(j,-.78f,0),P(j,.78f,0),w*.68f);
   if(id=="engine"||id=="Core"){
    for(int i=0;i<8;i++){
     Vector3 Q(int k)=>P(j,.28f*Mathf.Cos(k*Mathf.PI/4),.54f*Mathf.Sin(k*Mathf.PI/4));
     (j%3==0?grid:boxes).Bar(Q(i),Q(i+1),w*1.55f);
    }
    grid.Bar(P(j-1,0,0),P(j,0,0),id=="Core"?.102f:.061f);
   }
  }
  if(id=="Core"){
   for(int k=0;k<3;k++)for(int i=0;i<10;i++){
    Vector3 Arc(int n){float a=n*Mathf.PI*.2f;return Quaternion.Euler(0,0,k*60)*new Vector3(.74f*Mathf.Cos(a),0,.74f*Mathf.Sin(a));}
    frame.Bar(Arc(i),Arc(i+1),.037f);grid.Bar(Arc(i)*.87f,Arc(i+1)*.87f,.019f);
   }
   for(int i=0;i<6;i++){var a=Quaternion.Euler(0,i*60,0)*Vector3.right*.38f;grid.Bar(a,Vector3.up*.57f,.045f);grid.Bar(a,Vector3.down*.57f,.045f);}
  }
  frame.Store("Ribs_"+id,rail);boxes.Store("Cells_"+id,bank);grid.Store("Flux_"+id,light);
 }

 static void Form(){
  Finish();
  rail=Coat("Tantalum",new Color(.42f,.43f,.53f),.74f,.46f);
  bank=Coat("Basalt",new Color(.16f,.13f,.22f),.52f,.49f);
  foreach(var r in craft.GetComponentsInChildren<Renderer>(true)){
   if(r is SkinnedMeshRenderer || r.name=="EjectionSeat"||r.name=="canopy"||r.name=="canopy_int"||r.name=="cockpit_int"||r.name=="tacscreen"){r.forceRenderingOff=true;r.enabled=false;}
   if(!(r is MeshRenderer) || !r.sharedMaterial || !r.sharedMaterial.name.StartsWith("UFO_skin"))continue;
   string n=r.transform==craft.transform?"Core":r.name;
   float a=n.EndsWith("_L")?-1:1;
   float[] s;Material mat=skin;
   if(n=="Core")s=new float[]{-5.45f,0,0,.48f,.42f,-4,0,0,1.34f,.7f,-2,0,0,1.87f,.92f,0,0,0,2.04f,1.04f,1.8f,0,0,1.76f,1.02f,3,0,0,1.31f,.81f};
   else if(n=="cockpit_F")s=new float[]{2.6f,0,0,1.44f,.89f,3.6f,0,0,1.23f,.79f,5,0,-.05f,.92f,.54f,6.6f,0,-.19f,.45f,.25f,7.1f,0,-.2f,.05f,.055f};
   else if(n=="engine"){mat=graphite;s=new float[]{-5.97f,0,0,.67f,.48f,-5.3f,0,.03f,.91f,.64f,-3,0,.21f,1.15f,.69f,-1,0,.35f,.7f,.63f};}
   else if(n.StartsWith("wing"))s=new float[]{-4.18f,1.91f,.04f,1.35f,.45f,-3.21f,2.37f,.02f,1.99f,.24f,-2.75f,2.39f,.02f,1.96f,.31f,-1.3f,2.39f,.05f,1.82f,.52f,.6f,2.01f,.08f,1.53f,.58f,2.3f,1.59f,.04f,1.28f,.48f,4.6f,1.12f,-.04f,.65f,.26f,6.22f,.52f,-.14f,.09f,.06f};
   else if(n.StartsWith("intake")){mat=graphite;s=new float[]{-5.3f,2.08f,-.18f,.27f,.075f,-4,2.08f,-.21f,.64f,.37f,-1,2.16f,-.25f,.86f,.47f,1,2.2f,-.23f,.76f,.51f,3,2.01f,-.22f,.54f,.34f,4.2f,1.76f,-.16f,.06f,.06f};}
   else if(n.StartsWith("fin")){mat=pearl;s=new float[]{-7,2.39f,.49f,.04f,.035f,-5.45f,2.29f,.37f,.35f,.21f,-3.2f,2.23f,.35f,.64f,.36f,-.5f,2.32f,.35f,.69f,.36f,2,2.15f,.29f,.45f,.31f,3.75f,1.79f,.13f,.04f,.06f};}
   else throw new Exception(n);
   var t=r.transform;
   s=Divide(t,n,mat,s,a);
   r.GetComponent<MeshFilter>().sharedMesh=Loft(t,n+"Plate",s,48,a);r.sharedMaterials=new[]{mat};
   Structure(t,n,s,a);var col=r.GetComponent<MeshCollider>();if(col)col.sharedMesh=Loft(t,n+"Bounds",s,8,a);
   exterior.Add(r);
   if(n.StartsWith("fin")){
    for(int j=0;j<6;j++){
     float z=-4.6f+j*.34f,y=.63f+j*.027f;
     Panel(t,"Vane"+n+j,graphite,new float[]{z,2.27f,y,.32f,.048f,z+.15f,2.27f,y+.016f,.25f,.054f},a);
    }
   }
   if(n.StartsWith("wing")){
    Segment(t,"Scythe"+n,pearl,new float[]{-4.3f,4.71f,.22f,.025f,.035f,-3.11f,4.48f,.09f,.31f,.14f,-2.4f,4.31f,.09f,.32f,.17f,-.2f,3.53f,.18f,.12f,.1f,1.2f,3,.16f,.02f,.04f},a,1.4f);
    Segment(t,"Trailing"+n,graphite,new float[]{-6.48f,2.18f,.12f,.32f,.045f,-5.7f,2.12f,.06f,.68f,.22f,-4.18f,1.91f,.04f,1.35f,.45f,-3.93f,1.91f,.04f,1.36f,.38f},a,1.6f);
   }
   if(n=="cockpit_F"){
    // A flush metal fairing and narrow recessed sensor replace the crew bubble.
    Panel(t,"Foredeck",skin,new float[]{1.55f,0,.91f,.06f,.09f,2.46f,0,.88f,.48f,.12f,3.42f,0,.739f,.67f,.12f,4.18f,0,.60f,.58f,.137f,5.03f,0,.397f,.43f,.13f,5.94f,0,.141f,.27f,.10f,6.29f,0,.084f,.045f,.036f});
    Panel(t,"SensorBezel",graphite,new float[]{5.37f,0,.39f,.034f,.053f,5.72f,0,.305f,.206f,.058f,5.89f,0,.249f,.20f,.047f,6.16f,0,.161f,.045f,.037f});
    Panel(t,"CoronaSensor",light,new float[]{5.66f,0,.359f,.022f,.012f,5.73f,0,.354f,.123f,.013f,5.79f,0,.333f,.081f,.012f,5.88f,0,.305f,.016f,.01f});
   }
   if(n=="engine"){
    Panel(t,"JetMantle",graphite,new float[]{-6.30f,0,0,.97f,.355f,-5.86f,0,0,1.14f,.51f,-4.46f,0,.09f,1.28f,.72f,-3.75f,0,.12f,1.03f,.61f});
    Panel(t,"JetThroat",optic,new float[]{-6.33f,0,0,.91f,.255f,-6.27f,0,0,.96f,.28f});
    Panel(t,"CoronaHeart",light,new float[]{-6.345f,0,0,.81f,.083f,-6.33f,0,0,.84f,.09f});
    foreach(float sign in new[]{-1f,1f}){
     string id=sign<0?"L":"R";
     Panel(t,"JetLip"+id,pearl,new float[]{-6.64f,0,sign*.234f,.72f,.027f,-6.29f,0,sign*.299f,.935f,.065f,-5.85f,0,sign*.435f,1.1f,.084f,-5.16f,0,sign*.55f,.84f,.045f});
     Panel(t,"JetCheek"+id,graphite,new float[]{-6.56f,1.04f,.015f,.044f,.085f,-6.05f,1.01f,0,.24f,.34f,-4.9f,1.2f,.07f,.34f,.43f,-3.5f,1.38f,.14f,.10f,.14f},sign);
     Panel(t,"CoronaPort"+id,light,new float[]{-6.51f,1.005f,.01f,.025f,.057f,-6.26f,.88f,0,.048f,.111f},sign);
     Panel(t,"JetDivider"+id,graphite,new float[]{-6.41f,.515f,0,.037f,.175f,-6.325f,.53f,0,.058f,.21f},sign);
    }
   }
  }
 }
 // A monochrome nose-up silhouette. Keep the gaps wide enough for the small map marker.
 static Sprite Emblem(){
  const int n=128;
  var tex=new Texture2D(n,n,TextureFormat.RGBA32,false);
  var pixels=new Color32[n*n];
  var profile=new float[]{0,3, 18,118, 31,148, 43,162, 62,202, 66,244, 93,201, 77,196, 76,152, 52,88, 24,41};
  bool Half(float x,float y){
   bool inside=false;
   for(int i=0,j=profile.Length-2;i<profile.Length;j=i,i+=2){
    float a=profile[i+1],b=profile[j+1];
    if((a>y)!=(b>y)&&x<profile[i]+(profile[j]-profile[i])*(y-a)/(b-a))inside=!inside;
   }
   bool keel=y>=3&&y<236&&x<Mathf.Min((y-3)*.31f,32f,17f+(236-y)*.22f);
   bool channel=y>68&&y<217&&Mathf.Abs(x-(y-62)*.29f)<5;
   return (inside||keel)&&!channel;
  }
  for(int y=0;y<n;y++)for(int x=0;x<n;x++){
   int count=0;
   for(int u=0;u<4;u++)for(int v=0;v<4;v++)
    if(Half(Mathf.Abs(2*x+.5f*u+.25f-128),256-2*y-.5f*v-.25f))count++;
   pixels[y*n+x]=new Color32(255,255,255,(byte)(count*255/16));
  }
  tex.SetPixels32(pixels);tex.Apply();
  string file=root+"VeilMark.png";File.WriteAllBytes(file,tex.EncodeToPNG());Object.DestroyImmediate(tex);
  AssetDatabase.ImportAsset(file,ImportAssetOptions.ForceSynchronousImport);
  var imp=(TextureImporter)AssetImporter.GetAtPath(file);
  imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Single;
  imp.alphaIsTransparency=true;imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Clamp;
  imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
  var mark=AssetDatabase.LoadAssetAtPath<Sprite>(file);
  if(!mark)throw new Exception("Veil icon import failed");
  return mark;
 }
 static void Bays(Object parameters){
  var mount=Save(Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(game+"MonoBehaviour/missile_ufo_internal_PLACEHOLDER.asset")),"VeilDual");
  var info=Save(Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(game+"MonoBehaviour/info_missile_ufo_PLACEHOLDER.asset")),"VeilSignal");
  Set(info,"weaponName","Veil dual-purpose");Set(info,"shortName","VX-D");
  Set(info,"description","Dual-purpose guided missile for air and surface targets. The Veil carries ten rounds in each of two internal bays.");
  Set(info,"targetRequirements.maxRange",42000f);Set(info,"maxSpeed",1180f);Set(info,"blastDamage",26f);Set(mount,"info",info);
  var rack=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(game+"GameObject/missile_ufo_internalx19_PLACEHOLDER.prefab"));
  rack.name="VeilBay";
  var rounds=rack.GetComponentsInChildren<MonoBehaviour>(true).Where(x=>x && x.GetType().Name=="MountedMissile").ToArray();
  if(rounds.Length!=19)throw new Exception("Unexpected bay count "+rounds.Length);
  foreach(var round in rounds.Take(10))Set(round,"info",info);
  foreach(var launcher in rounds.Skip(10))Object.DestroyImmediate(launcher.gameObject);
  var bay=PrefabUtility.SaveAsPrefabAsset(rack,root+"VeilBay.prefab");Object.DestroyImmediate(rack);
  Set(mount,"prefab",bay);Set(mount,"jsonKey","umbra_veil_dual");Set(mount,"mountName","Veil dual-purpose x10");Set(mount,"ammo",10);Set(mount,"isEventContent",false);
  var wm=craft.GetComponentsInChildren<MonoBehaviour>(true).First(x=>x && x.GetType().Name=="WeaponManager");
  var wh=new SerializedObject(wm);var sets=wh.FindProperty("hardpointSets");
  if(sets.arraySize!=4)throw new Exception("Unexpected hardpoint count");
  sets.MoveArrayElement(3,0);sets.arraySize=1;
  var set=sets.GetArrayElementAtIndex(0);
  if(set.FindPropertyRelative("hardpoints").arraySize!=2)throw new Exception("Expected two internal stations");
  set.FindPropertyRelative("name").stringValue="Dual-purpose bays";
  var choices=set.FindPropertyRelative("weaponOptions");choices.arraySize=2;
  choices.GetArrayElementAtIndex(0).objectReferenceValue=null;
  choices.GetArrayElementAtIndex(1).objectReferenceValue=mount;
  wh.ApplyModifiedPropertiesWithoutUndo();
  var so=new SerializedObject(parameters);var loads=so.FindProperty("loadouts");
  for(int i=0;i<loads.arraySize;i++){
   var list=loads.GetArrayElementAtIndex(i).FindPropertyRelative("weapons");list.arraySize=1;
   list.GetArrayElementAtIndex(0).objectReferenceValue=i==0?null:mount;
  }
  so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(parameters);
  Debug.Log("VEIL two internal bays with ten native rounds each");
 }
 public static void Run(){
  exterior.Clear();
  if(AssetDatabase.IsValidFolder(root.TrimEnd('/')))throw new Exception("Use an empty Veil mod folder");
  AssetDatabase.CreateFolder("Assets/Blueprinter/Mods","Veil");
  var d=Save(Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(game+"MonoBehaviour/UFO_PLACEHOLDER.asset")),"VeilDefinition");
  var p=Save(Object.Instantiate(AssetDatabase.LoadMainAssetAtPath(game+"MonoBehaviour/UFOParameters_PLACEHOLDER.asset")),"VeilSystems");
  Set(d,"jsonKey",key); Set(d,"unitName","VX-9 Veil");Set(d,"bogeyName","Veil");Set(d,"code","VX-9");
  Set(d,"description","An uncrewed interceptor with repulsor lift and a forward sensor view. Its automatic defensive pulse draws from the capacitor. A full charge means the pulse is ready.");
  var mark=Emblem();Set(d,"mapIcon",mark);Set(d,"friendlyIcon",mark);Set(d,"hostileIcon",mark);
  Set(d,"manpower",0f);Set(d,"width",9.6f);Set(d,"length",14.1f);
  Set(d,"disabled",false);Set(d,"isEventContent",false);Set(d,"aircraftParameters",p);
  Set(p,"aircraftName","VX-9 Veil");Set(p,"rankRequired",0);Set(p,"aircraftGLimit",20f);
  var ps=new SerializedObject(p);ps.FindProperty("liveries").ClearArray();ps.ApplyModifiedPropertiesWithoutUndo();
  craft=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(game+"GameObject/UFO_PLACEHOLDER.prefab"));
  craft.name="Veil";
  var ac=craft.GetComponents<MonoBehaviour>().First(x=>x&&x.GetType().Name=="Aircraft");
  Bays(p);Set(ac,"definition",d);foreach(var c in craft.GetComponentsInChildren<MonoBehaviour>(true)){if(!c)continue;var so2=new SerializedObject(c);
   if(so2.FindProperty("flyByWire.gLimitPositive")!=null){
    Set(c,"flyByWire.gLimitPositive",20f);Set(c,"flyByWire.maxPitchAngularVel",1.08f);
    Set(c,"flyByWire.cornerSpeed",245f);
   }
   if(c.GetType().Name=="MagicTorqueController"){
    Set(c,"gain",new Vector3(2200000,850000,-1500000));
    Set(c,"slipDamping",new Vector3(200000,132000,200000));
    Set(c,"slipDampingForceLimit",new Vector3(3000000,8300000,500000));
    Set(c,"powerConsumption",.00023f);
   }
   if(c.GetType().Name=="AeroPart"){
    string n=c.name;bool wing=n.StartsWith("wing"),fin=n.StartsWith("fin");
    float tol=wing?20:fin?12:n.StartsWith("intake")?14:n=="engine"?17:n=="Veil"?27:18;
    Set(c,"armorProperties.pierceTolerance",tol);Set(c,"armorProperties.blastTolerance",tol*2);
    Set(c,"structuralThreshold",fin?28f:wing?14f:n.StartsWith("intake")?21f:6f);
    if(wing){Set(c,"wingArea",13f);Set(c,"mass",13400f);}
   }
  } Form();
  if(craft.GetComponentsInChildren<MonoBehaviour>(true).Count(c=>c&&c.GetType().Name=="AeroPart")!=35)throw new Exception("AeroPart count mismatch");
  foreach(var x in craft.GetComponentsInChildren<MeshRenderer>(true)){
   var tr=x.transform;
   if(x.name.StartsWith("Jet")||x.name=="CoronaHeart"||x.name.StartsWith("CoronaPort"))tr.SetParent(tr.parent.Find("engine_Cell0"),true);
   if(x.name=="CoronaSensor"||x.name=="SensorBezel")tr.SetParent(tr.parent.Find("cockpit_F_Cell2"),true);
   if(x.name.StartsWith("Vane")&&int.Parse(x.name.Substring(x.name.Length-1))<=1)tr.SetParent(tr.parent.Find(tr.parent.name+"_Cell0"),true);
  }
  var sensor=new GameObject("VeilRemoteEye").transform;
  sensor.SetParent(craft.transform.Find("cockpit_F"),false);
  if(!sensor.parent)throw new Exception("Missing nose");
  sensor.position=craft.transform.TransformPoint(new Vector3(0,.22f,7.58f));sensor.rotation=craft.transform.rotation;
  Set(ac,"cockpitViewPoint",sensor);
  foreach(var r in craft.GetComponentsInChildren<MeshRenderer>(true)){
   if(new[]{"cockpit_int","canopy","canopy_int","EjectionSeat"}.Contains(r.name)){
    Object.DestroyImmediate(r.GetComponent<MeshFilter>());Object.DestroyImmediate(r);
   }
  }
  var so=new SerializedObject(ac);var ext=so.FindProperty("exteriorRenderers");
  ext.arraySize=exterior.Count;for(int i=0;i<exterior.Count;i++)ext.GetArrayElementAtIndex(i).objectReferenceValue=exterior[i];
  so.ApplyModifiedPropertiesWithoutUndo();
  var prefab=PrefabUtility.SaveAsPrefabAsset(craft,root+"Veil.prefab");
  Object.DestroyImmediate(craft);Set(d,"unitPrefab",prefab);
  var op=ScriptableObject.CreateInstance<OpAddAircraftToHangars>();op.aircraftJsonKey=key;
  foreach(string unit in new[]{"hangar_med","shelter1","revetment1"}){
   var go=AssetDatabase.LoadAssetAtPath<GameObject>(game+"GameObject/"+unit+"_PLACEHOLDER.prefab");
   var names=go.GetComponentsInChildren<MonoBehaviour>(true).Where(x=>x&&x.GetType().Name=="Hangar").Select(x=>x.name.Replace("_PLACEHOLDER","")).Distinct().ToList();
   Debug.Log("VEIL hangars "+unit+" "+string.Join(",",names));
   if(names.Count>0)op.hangars.Add(new OpAddAircraftToHangars.HangarTarget{hangarUnitJsonKey=unit,hangarNames=names});
  }
  Save(op,"Airfields");AssetDatabase.SaveAssets();AssetDatabase.Refresh();
  var dest=Path.GetFullPath("VeilExport");Directory.CreateDirectory(dest);
  ModBuilder.Build("Veil","Veil","1.2.0",dest);
  Debug.Log("VEIL BUILT "+Directory.GetFiles(dest,"*.nobp").Length);
 }
}
