using System;
using UnityEngine;
namespace Veil {
 // Entirely visual. No physics colliders, damage, camera ownership or network objects.
 public sealed class Effect:MonoBehaviour {
  static readonly AudioClip[] clips=new AudioClip[4];
  static AudioClip Noise(int kind){
   if(clips[kind])return clips[kind];
   const int hz=24000;
   int n=(int)(hz*new[]{1.95f,.62f,.39f,1.48f}[kind]);
   var clip=AudioClip.Create("Veil transient "+kind,n,1,hz,false);
   var rnd=new System.Random(982+kind);var buf=new float[n];
   float low=0,deep=0;
   for(int j=0;j<n;j++){
    float t=(float)j/n,s=(float)rnd.NextDouble()*2-1;
    float k=kind==3?.01f+.21f*Mathf.Abs(t-.51f):.06f+t*.23f;
    low+=k*(s-low);deep+=.026f*(s-deep);
    float v=kind==3?(t<.5f?t*t*4:Mathf.Exp(-9*(t-.5f)))*(low*1.6f+deep*3):
     kind==0?(.34f*low+.4f*(s-low)*(Mathf.Exp(-100*Mathf.Abs(t-.15f))+Mathf.Exp(-110*Mathf.Abs(t-.56f))+Mathf.Exp(-160*Mathf.Abs(t-.89f))))*Mathf.Sin(t*Mathf.PI):
     (low*1.33f+.19f*s)*Mathf.Exp(-5*t);
    buf[j]=Mathf.Clamp(v,-.93f,.93f)*Mathf.Clamp01(j/90f)*Mathf.Clamp01((n-j)/200f);
   }
   clip.SetData(buf,0);clips[kind]=clip;return clip;
  }
  internal static void Sound(Vector3 pos,int kind,float gain){
   var o=new GameObject("Veil audio");o.transform.position=pos;
   if(Datum.origin)o.transform.SetParent(Datum.origin,true);
   var s=o.AddComponent<AudioSource>();s.clip=Noise(kind);s.spatialBlend=1;s.minDistance=16;s.maxDistance=340;s.dopplerLevel=0;s.volume=gain;s.Play();Destroy(o,s.clip.length+.1f);
  }
  static Material lineMat;
  static LineRenderer Trace(Transform node,Material src,int n,float width){
   if(!lineMat){lineMat=new Material(src);lineMat.SetColor("_EmissionColor",new Color(2,.2f,6));}
   var line=node.gameObject.AddComponent<LineRenderer>();line.useWorldSpace=false;
   line.positionCount=n;line.widthMultiplier=width;line.sharedMaterial=lineMat;
   line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;line.receiveShadows=false;
   return line;
  }
  internal static void Arc(Vector3 c,Transform parent,Material src,float size){
   var o=new GameObject("Veil discharge");o.transform.SetParent(parent,false);o.transform.position=c;
   var lr=Trace(o.transform,src,8,.018f);
   Vector3 v=UnityEngine.Random.onUnitSphere*size;
   for(int i=0;i<8;i++)lr.SetPosition(i,Vector3.Lerp(-v,v,i/7f)+UnityEngine.Random.insideUnitSphere*size*.24f);
   var ps=o.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=false;main.maxParticles=7;main.startLifetime=.2f;main.startSpeed=1.6f;main.startSize=.033f;
   var emit=ps.emission;emit.enabled=false;
   ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=lineMat;ps.Play();ps.Emit(7);
   Destroy(o,.22f);
  }
  bool vented;
  float age;bool implosion;Vector3 velocity;LineRenderer ring;ParticleSystem sparks;Light flare;
  ParticleSystem.Particle[] particles;
  Vector3[] rays;
  internal static void Burst(Vector3 p,Vector3 vel,Material src,bool end){
   if(!src)return;
   var o=new GameObject(end?"Veil collapse":"Veil phase field");o.transform.position=p;
   if(Datum.origin)o.transform.SetParent(Datum.origin,true);
   var fx=o.AddComponent<Effect>();fx.implosion=end;fx.velocity=vel;fx.ring=Trace(o.transform,src,49,.04f);
   fx.flare=o.AddComponent<Light>();fx.flare.type=LightType.Point;fx.flare.range=14;fx.flare.color=new Color(.63f,.09f,1);fx.flare.shadows=LightShadows.None;
   fx.sparks=o.AddComponent<ParticleSystem>();var ps=fx.sparks;ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
   var main=ps.main;main.loop=false;main.maxParticles=120;main.simulationSpace=ParticleSystemSimulationSpace.Local;
   var em=ps.emission;em.enabled=false;ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=lineMat;
   int n=end?106:50;fx.particles=new ParticleSystem.Particle[n];fx.rays=new Vector3[n];
   for(int i=0;i<n;i++){
    fx.rays[i]=UnityEngine.Random.onUnitSphere*UnityEngine.Random.Range(2f,8f);
    fx.particles[i].startColor=Color.white;fx.particles[i].startLifetime=2;fx.particles[i].remainingLifetime=2;
   }
   ps.Play();Sound(p,end?3:1,.66f);Destroy(o,end?1.6f:1.1f);
   Debug.Log(end?"[Veil] Collapse started":"[Veil] Field active");
  }
  void Update(){
   age+=Time.deltaTime;transform.position+=velocity*Time.deltaTime;
   if(implosion&&!vented&&age>.68f){vented=true;Spectrum.Cookoff(transform.position);}
   float t=age/(implosion?1.45f:.96f),r=implosion?Mathf.Abs(1-t*2):t;
   float pulse=implosion?Mathf.Exp(-24*Mathf.Abs(t-.5f)):Mathf.Exp(-4*t);
   flare.intensity=6*pulse+(implosion&&t<.5f?UnityEngine.Random.value*2:0);
   ring.widthMultiplier=(.025f+pulse*.13f)*Mathf.Clamp01(1-t);
   for(int i=0;i<49;i++){float a=i*Mathf.PI/24;ring.SetPosition(i,new Vector3(Mathf.Cos(a),.03f*Mathf.Sin(5*a+t*38),Mathf.Sin(a))*(.15f+8*r));}
   for(int i=0;i<rays.Length;i++){
    particles[i].position=rays[i]*(implosion&&t>.5f?r*.35f:r);
    particles[i].startSize=(.065f+pulse*.24f)*Mathf.Clamp01((1-t)*2);
   }
   sparks.SetParticles(particles,particles.Length);
  }
 }
}
namespace Veil {
 internal static class Spectrum {
  static readonly Color hue=new Color(.4f,.046f,1,1);
  static GameObject template;
  static Mesh plume;static Material plasma;
  internal static void BuildPlasma(Material src){
   var map=new Texture2D(256,128,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp,name="Veil exhaust falloff"};
   var colors=new Color[256*128];
   for(int y=0;y<128;y++)for(int x=0;x<256;x++){
    float t=x/255f,v=y/63.5f-1,u=v/(1-.57f*t);
    float focus=Mathf.Exp(-6*u*u);
    float hot=Mathf.Exp(-37*u*u);
    float wave=.5f+.5f*Mathf.Cos(32*t+3*Mathf.Abs(u));
    float a=(.6f*focus+.85f*hot*wave)*Mathf.Pow(1-t,2)*Mathf.Clamp01((1-Mathf.Abs(v))*10);
    colors[y*256+x]=new Color(.53f+.45f*hot*wave,.11f+.52f*hot*wave,1,Mathf.Clamp01(a));
   }
   map.SetPixels(colors);map.Apply(true,true);
   var shader=Shader.Find("UI/Default");
   if(!shader)return;
   plasma=new Material(shader){name="Veil plasma",renderQueue=3010};
   plasma.SetTexture("_MainTex",map);plasma.SetColor("_Color",Color.white);
   Debug.Log("[Veil] Ion wake "+shader.name);
   var vtx=new System.Collections.Generic.List<Vector3>();
   var uv=new System.Collections.Generic.List<Vector2>();var tri=new System.Collections.Generic.List<int>();
   foreach(float side in new[]{-1f,1f}){
    var offset=new Vector3(.42f*side,0,0);
    for(int i=0;i<4;i++){
     float angle=Mathf.PI*i/4;
     var d=new Vector3(.46f*Mathf.Cos(angle),.31f*Mathf.Sin(angle),0);
     var tip=offset*.85f+Vector3.back*5.25f;
     int n=vtx.Count;
     vtx.AddRange(new[]{offset-d,offset+d,tip+d*.4f,tip-d*.4f});
     uv.AddRange(new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right});
     tri.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
    }
   }
   plume=new Mesh{name="Split ion wake"};plume.SetVertices(vtx);plume.colors=System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Repeat(Color.white,vtx.Count));plume.SetUVs(0,uv);plume.SetTriangles(tri,0);plume.RecalculateNormals();plume.RecalculateTangents();
  }
  internal static Renderer Attach(Transform parent,Transform aircraft){
   if(!plasma||!plume)return null;
   var obj=new GameObject("Ion wake");obj.transform.SetParent(parent,false);
   obj.transform.SetPositionAndRotation(aircraft.TransformPoint(new Vector3(0,0,-6.36f)),aircraft.rotation);
   obj.AddComponent<MeshFilter>().sharedMesh=plume;
   var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=plasma;r.receiveShadows=false;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.enabled=false;return r;
  }
  public static void Tint(Renderer r,MaterialPropertyBlock b,bool jet=false){
   var m=r.sharedMaterial;if(!m)return;
   r.GetPropertyBlock(b);
   if(m.HasProperty("_Tint"))b.SetColor("_Tint",jet?hue*720:hue);
   if(m.HasProperty("_TintAmount"))b.SetFloat("_TintAmount",1);
   if(m.HasProperty("_BaseColor"))b.SetColor("_BaseColor",hue);
   if(m.HasProperty("_Color"))b.SetColor("_Color",hue);
   if(m.HasProperty("_EmissionColor"))b.SetColor("_EmissionColor",hue*(jet?m.GetColor("_EmissionColor").maxColorComponent:3.5f));
   r.SetPropertyBlock(b);
  }
  static void Violet(GameObject obj){
   var b=new MaterialPropertyBlock();
   foreach(var r in obj.GetComponentsInChildren<Renderer>(true))Tint(r,b);
   foreach(var l in obj.GetComponentsInChildren<Light>(true))l.color=hue;
   foreach(var ps in obj.GetComponentsInChildren<ParticleSystem>(true)){
    var main=ps.main;main.startColor=new Color(.76f,.36f,1);
    var life=ps.colorOverLifetime;
    if(life.enabled){
     var g=new Gradient();
     g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(.64f,.2f,1),.62f)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(.8f,.4f),new GradientAlphaKey(0,1)});
     life.color=g;
    }
   }
  }
  public static void Dart(Missile m){
   Violet(m.gameObject);
   Debug.Log("[Veil] Dart particles="+m.GetComponentsInChildren<ParticleSystem>(true).Length);
  }
  public static void Cookoff(Vector3 pos){
   if(!template)foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>())
    if(!go.scene.IsValid()&&go.name=="AmmoCookoff10TContainer"){template=go;break;}
   if(!template){Debug.LogWarning("[Veil] No MSV effect");return;}
   var root=new GameObject("Veil purple burst");
   root.SetActive(false);root.transform.position=pos;
   if(Datum.origin)root.transform.SetParent(Datum.origin,true);
   var copy=UnityEngine.Object.Instantiate(template,root.transform,false);
   copy.transform.localPosition=Vector3.zero;
   foreach(var c in copy.GetComponentsInChildren<MonoBehaviour>(true))if(c)UnityEngine.Object.DestroyImmediate(c);
   foreach(var c in copy.GetComponentsInChildren<Component>(true))
    if(c&&!(c is Transform||c is ParticleSystem||c is ParticleSystemRenderer||c is Light))UnityEngine.Object.DestroyImmediate(c);
   Violet(copy);copy.SetActive(true);
   var systems=copy.GetComponentsInChildren<ParticleSystem>(true);
   foreach(var ps in systems){var main=ps.main;main.loop=false;}
   root.SetActive(true);
   foreach(var ps in systems)if(ps.gameObject.activeInHierarchy&&!ps.isPlaying&&!ps.subEmitters.enabled)ps.Play(false);
   UnityEngine.Object.Destroy(root,6f);
   Debug.Log("[Veil] MSV "+template.name+" particles="+systems.Length+" scripts="+copy.GetComponentsInChildren<MonoBehaviour>(true).Length);
  }
 }
}
