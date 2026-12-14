using System;
using System.Linq;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using Mirage;

namespace Veil {
[BepInPlugin("io.umbra.veil","Veil Systems","1.2.0")]
[BepInDependency("com.nikkorap.blueprinter")]
public sealed class Plugin:BaseUnityPlugin {
 internal const string Key="umbra_veil_09";
 internal static bool Ours(Aircraft a)=>a && a.definition && a.definition.jsonKey==Key;
 static BepInEx.Logging.ManualLogSource log;
 internal static WeaponInfo signal;
 bool checkedLoad;
 void Awake(){
  log=Logger;
  new Harmony("io.umbra.veil").PatchAll(typeof(Plugin).Assembly);
  log.LogInfo("Veil systems ready");
 }
 void Update(){
  if(checkedLoad || Encyclopedia.Lookup==null || !Encyclopedia.Lookup.TryGetValue(Key,out var item))return;
  var d=item as AircraftDefinition;
  if(!d || !d.unitPrefab || !d.aircraftParameters)return;
  checkedLoad=true;
  try {
   var p=d.aircraftParameters;
   var src=(AircraftDefinition)Encyclopedia.Lookup["UFO"];
   if(p.liveries==null||p.liveries.Count==0)p.liveries=src.aircraftParameters.liveries.ToList();
   d.WorkshopTag=Key;
   d.description="An uncrewed interceptor with repulsor lift and a forward sensor view. The capacitor gauge shows automatic pulse recharge as a percentage, then returns to kJ when ready.";

   var ac=d.unitPrefab.GetComponent<Aircraft>();
   // Set both the aircraft data and the live flight controller before spawning.
   p.aircraftGLimit=25f;
   var filter=ac.GetControlsFilter();if(filter){
    var wire=Traverse.Create(filter.GetFlyByWire());
    wire.Field("gLimitPositive").SetValue(25f);
    wire.Field("inputSmoothing").SetValue(new Vector3(.032f,.045f,.035f));
   }
   Inlays(d.unitPrefab);
   foreach(var cm in ac.GetComponentsInChildren<Countermeasure>(true))
    if(cm.displayName=="5G Transmitter")cm.displayName="Veil transmitter";
   var vx=p.loadouts[1].weapons[0].info;
   if(vx && vx.name.StartsWith("VeilSignal")){
    signal=vx;
    var req=vx.targetRequirements;req.maxRange=42000f;vx.targetRequirements=req;
    vx.maxSpeed=1180;vx.blastDamage=26;
    Debug.Log($"[Veil] {vx.name} range={vx.targetRequirements.maxRange} splash={vx.blastDamage}");
   }else Debug.LogWarning("[Veil] Unexpected weapon metadata, preserving original.");
   var slots=string.Join(",",p.loadouts[1].weapons.Select(x=>x?x.name:"MISSING"));
   var parts=ac.GetComponentsInChildren<AeroPart>(true);
   log.LogInfo($"Blueprinter aircraft {d.unitName} | {parts.Length} parts | {p.aircraftGLimit} g | {slots}");
   if(ac.definition!=d || !p.StatusDisplay || !p.HUDExtras || parts.Length!=35 || p.loadouts[1].weapons.Count!=1 || p.loadouts[1].weapons[0].ammo!=10 || slots.Contains("MISSING") || !d.IsAllowed(false))
    log.LogError("Veil prefab validation failed. Check Blueprinter versions.");
  }catch(Exception e){log.LogError(e);}
 }
 // The selection menu normally reads the shared projectile instead of the mount.
 [HarmonyPatch(typeof(AircraftSelectionMenu),"DisplayInfo")]
 static class LoadoutText {
  static void Postfix(WeaponInfo weaponInfo,TMPro.TMP_Text ___weaponHE){
   if(signal && weaponInfo==signal && ___weaponHE)___weaponHE.text="HE: "+UnitConverter.YieldReading(signal.blastDamage);
  }
 }
 // Show the pulse reserve on the existing gauge. Never mutate lift energy or
 // replace the native gauge, its subscriptions, or the HUD canvas.
 [HarmonyPatch(typeof(ChargeIndicator),"UpdateDisplay")]
 static class Capacitor {
  static void Postfix(PowerSupply ___powerSupply,UnityEngine.UI.Image ___chargeBar,TMPro.TextMeshProUGUI ___readout,
   float ___barLength,float ___barHeight,Gradient ___orangeToGreenGradient){
   var hud=SceneSingleton<CombatHUD>.i;
   if(!hud||!Ours(hud.aircraft)||!___powerSupply||hud.aircraft.GetPowerSupply()!=___powerSupply)return;
   var field=hud.aircraft.GetComponent<Field>();
   if(!field||field.Reserve>=1||!___chargeBar||!___readout)return;
   float f=field.Reserve;
   ___chargeBar.rectTransform.sizeDelta=new Vector2(f*___barLength,___barHeight);
   ___chargeBar.color=___readout.color=___orangeToGreenGradient.Evaluate(f);
   ___readout.text="CAPACITOR "+Mathf.FloorToInt(f*100)+"%";
  }
 }
 // Use the dedicated emitter shader variant for the UV inlays. The packed hull
 // shader can lose emission in game when all four material keywords are active.
 static void Inlays(GameObject root){
  var renderers=root.GetComponentsInChildren<MeshRenderer>(true);
  var template=renderers.First(x=>x.name=="CoronaSensor").sharedMaterial;
  var flux=root.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_EmissionMap");
  var glow=new Material(template){name="Veil inlays",renderQueue=3001};
  glow.SetTexture("_BaseMap",flux);glow.SetTexture("_EmissionMap",flux);
  glow.SetColor("_BaseColor",Color.black);glow.SetColor("_EmissionColor",new Color(1.4f,.16f,3.5f));
  glow.SetFloat("_Smoothness",0);glow.SetFloat("_Metallic",1);
  glow.SetFloat("_Surface",1);glow.SetFloat("_SrcBlend",1);glow.SetFloat("_DstBlend",1);
  glow.SetFloat("_SrcBlendAlpha",0);glow.SetFloat("_DstBlendAlpha",1);
  glow.SetFloat("_ZWrite",0);glow.SetOverrideTag("RenderType","Transparent");
  glow.SetShaderPassEnabled("ShadowCaster",false);
  Spectrum.BuildPlasma(glow);
  foreach(var r in renderers){
   var m=r.sharedMaterial;if(!m||!m.HasProperty("_EmissionMap")||m.GetTexture("_EmissionMap")!=flux)continue;
   m.DisableKeyword("_EMISSION");
   r.sharedMaterials=new[]{m,glow};
  }
 }
 [HarmonyPatch(typeof(Aircraft),"Awake")]
 static class Start {
  static void Postfix(Aircraft __instance){
   if(Ours(__instance)&&!__instance.GetComponent<Field>())__instance.gameObject.AddComponent<Field>();
  }
 }
 [HarmonyPatch(typeof(GLOC),"SimulateGLOC")]
 static class RemoteView {
  static void Prefix(GLOC __instance,ref float gForce){
   var pilot=__instance.GetComponent<Pilot>();if(pilot && Ours(pilot.aircraft))gForce=0;
  }
 }
 // A retired airframe may keep its playerRef until the wreck despawns.
 // Pilot.ApplyDamage would then clear the NEW aircraft's camera on impact.
 [HarmonyPatch(typeof(Pilot),"ApplyDamage")]
 static class Retired {
  static bool Prefix(Pilot __instance){
   var a=__instance.aircraft;
   if(!Ours(a))return true;
   var link=a.GetComponent<Field>();
   if(a.disabled || (link && link.Offline)){
    return false;
   }
   return true;
  }
 }
 [HarmonyPatch(typeof(Pilot),"TakeGForceDamage")]
 static class NoCrew {
  static bool Prefix(Pilot __instance)=>!Ours(__instance.aircraft);
 }
 [HarmonyPatch(typeof(Aircraft),"StartEjectionSequence")]
 static class Disconnect {
  static bool Prefix(Aircraft __instance){
   if(!Ours(__instance))return true;
   __instance.GetComponent<Field>()?.EndLink(false);
   if(__instance.IsServer && __instance.IsLanded())__instance.ReturnToInventory();
   else __instance.DisableUnit();
   return false;
  }
 }
 // A floating airframe does not normally meet the plane pilot's wheel-contact
 // threshold. Let the native pilot handle the entire approach and go-arounds.
 [HarmonyPatch(typeof(AIPilotLandingState),"StabilizedApproach")]
 static class RunwayRecovery {
  static bool Prefix(bool checkMode,Aircraft ___aircraft,Airbase ___airbase,Airbase.Runway.RunwayUsage ___runwayUsage){
   var a=___aircraft;
   if(checkMode||!Ours(a)||a.disabled||!a.IsServer||!a.LocalSim||a.Player||!a.gearDeployed||
      !___airbase||___airbase.AttachedAirbase||___airbase.CurrentHQ!=a.NetworkHQ||!a.NetworkHQ)return true;
   var r=___runwayUsage.Runway;
   if(r==null||a.radarAlt>=5||a.speed>110||!r.AircraftOnRunway(a))return true;
   var field=a.GetComponent<Field>();
   if(!field||field.Offline)return true;
   if(!field.recovering){
    if(Vector3.Dot(a.transform.forward,___runwayUsage.GetDirection())<.9f)return true;
    field.recovering=true;
    Debug.Log($"[Veil] AI runway braking speed={a.speed:F1} height={a.radarAlt:F2}");
   }
   var ci=a.GetInputs();ci.throttle=0;ci.pitch=0;ci.yaw=0;ci.roll=0;ci.brake=1;ci.customAxis1=0;
   var v=Vector3.ProjectOnPlane(a.rb.velocity,Vector3.up);
   var brake=Vector3.ClampMagnitude(-v*5,19);
   foreach(var part in a.partLookup)
    if(part&&part.rb&&!part.rb.isKinematic&&!part.IsDetached())part.rb.AddForce(brake,ForceMode.Acceleration);
   if(a.IsLanded()&&a.rb.velocity.magnitude<2.5f){
    r.DeregisterLanding(a);
    field.EndLink(false);
    a.ReturnToInventory();
    Debug.Log($"[Veil] AI recovery state={a.NetworkunitState} speed={a.speed:F2} height={a.radarAlt:F2}");
   }
   return false;
  }
 }
 // Only terminate on the authoritative simulation. Ignore ordinary gear contact,
 // incidental scrapes, detached plates and collisions with this same aircraft.
 [HarmonyPatch(typeof(AeroPart),"ApplyDamage")]
 static class Fatigue {
  static void Postfix(AeroPart __instance){
   var p=__instance;
   if(!(p.parentUnit is Aircraft a)||!Ours(a)||!a.LocalSim||p.hitPoints>80||p.IsDetached())return;
   float f=Mathf.Lerp(.065f,.80f,Mathf.InverseLerp(36,80,p.hitPoints));
   foreach(var j in p.GetComponents<FixedJoint>()){
    j.breakForce*=f;j.breakTorque*=f;
   }
  }
 }
 [HarmonyPatch(typeof(AeroPart),"OnCollisionEnter")]
 static class Impact {
  static void Postfix(AeroPart __instance,Collision collision){
   if(!(__instance.parentUnit is Aircraft a)||!Ours(a)||a.disabled||!a.IsServer||__instance.IsDetached())return;
   if(__instance.gameObject!=a.gameObject&&__instance!=a.cockpit)return;
   if(collision.collider.GetComponentInParent<UnitPart>()?.parentUnit==a)return;
   float speed=collision.relativeVelocity.magnitude;
   float normal=collision.contactCount>0?Mathf.Abs(Vector3.Dot(collision.GetContact(0).normal,collision.relativeVelocity)):0;
   if(normal>64f || speed>90f && collision.impulse.magnitude>430000f){
    Debug.Log($"[Veil] Fatal core impact normal={normal:F1} speed={speed:F1}");
    a.DisableUnit();
   }
  }
 }
 [HarmonyPatch(typeof(Aircraft),"UnitDisabled")]
 static class End {
  static void Prefix(Aircraft __instance,bool newState){
   if(newState && Ours(__instance))__instance.GetComponent<Field>()?.EndLink(true);
  }
 }
 [HarmonyPatch(typeof(Missile),"SetTarget")]
 static class Lock {
  static bool Prefix(Missile __instance,Unit target){
   if(!(target is Aircraft a)||!Ours(a))return true;
   var tag=__instance.GetComponent<PhaseState>();
   return !tag||!tag.Blocks(a);
  }
 }
 [HarmonyPatch(typeof(Missile),"FixedUpdate")]
 static class Phase {
  static void Prefix(Missile __instance,Unit ___target){
   var m=__instance;
   if(m.disabled||!m.rb)return;
   if(m.owner is Aircraft src && Ours(src) && m.timeSinceSpawn<.4f && !m.GetComponent<PhaseState>()){
    var profile=m.gameObject.AddComponent<PhaseState>();
    Spectrum.Dart(m);
    if(m.LocalSim&&m.IsServer)profile.Boost(m);
   }
   if(!m.LocalSim||!m.IsServer||!m.targetID.IsValid)return;
   if(!___target)UnitRegistry.TryGetUnit(m.targetID,out ___target);
   if(!(___target is Aircraft a)||!Ours(a)||a.disabled||!a.NetworkHQ||!m.NetworkHQ||a.NetworkHQ==m.NetworkHQ||m.owner==a||m.ownerID==a.persistentID)return;
   if(m.owner && m.owner.NetworkHQ==a.NetworkHQ)return;
   var f=a.GetComponent<Field>();if(f)f.TryPulse(m);
  }
  static void Postfix(Missile __instance){
   if(!__instance.LocalSim||!__instance.IsServer||!__instance.targetID.IsValid)return;
   var tag=__instance.GetComponent<PhaseState>();
   if(tag&&tag.BlocksCurrent(__instance))__instance.SetTarget(null);
  }
 }
}
public sealed class PhaseState:MonoBehaviour {
 Aircraft blocked;float until;
 public bool Blocks(Aircraft a)=>blocked==a && Time.time<until;
 public bool BlocksCurrent(Missile m)=>blocked && Blocks(blocked) && m.targetID==blocked.persistentID;
 internal void Scramble(Aircraft a){blocked=a;until=Time.time+4;}
 internal void Boost(Missile m){
  // Change this spawned game object only. Keep all shared UFO assets unchanged.
  var stages=AccessTools.Field(typeof(Missile),"motors").GetValue(m) as Array;
  if(stages==null)return;
  foreach(var stage in stages){
   var t=AccessTools.Field(stage.GetType(),"thrust");var b=AccessTools.Field(stage.GetType(),"burnTime");
   if((float)t.GetValue(stage)<=0)continue;
   t.SetValue(stage,(float)t.GetValue(stage)*2.8f);
   if((float)b.GetValue(stage)>1)b.SetValue(stage,(float)b.GetValue(stage)*3f);
  }
  var stats=Traverse.Create(m);
  stats.Field("gLimit").SetValue(105f);
  stats.Field("maxTurnRate").SetValue(210f);
  stats.Field("blastYield").SetValue(26f);
  if(Plugin.signal)stats.Field("info").SetValue(Plugin.signal);
  var seeker=m.GetComponentInChildren<OpticalSeeker>(true);
  if(seeker)Traverse.Create(seeker).Field("maxTargetSpeed").SetValue(850f);
  m.SetTorque(6f,210f);
  Debug.Log("[Veil] VX-D g="+stats.Field("gLimit").GetValue<float>()+" turn="+stats.Field("maxTurnRate").GetValue<float>()+" splash="+stats.Field("blastYield").GetValue<float>()+" seeker="+(seeker?Traverse.Create(seeker).Field("maxTargetSpeed").GetValue<float>():0));
  Debug.Log("[Veil] Local round profile "+m.name+" torque="+m.GetTorque()+" duration="+m.GetTotalBurnTime());
 }
}
public sealed class Field:MonoBehaviour {
 Aircraft plane;Sector[] zones;float next,flash,born;
 bool ended,released,ready,darkened,violent,disassembled;
 internal bool recovering;internal bool Offline=>ended;float offTime;Material lightMat;
 static readonly int Emission=Shader.PropertyToID("_EmissionColor"),Base=Shader.PropertyToID("_BaseColor");
 internal sealed class Sector {
  internal AeroPart part;internal MeshRenderer plate;internal MeshFilter mesh;
  internal Mesh normal,open;internal MeshRenderer[] inside,faces;internal Color tint;
  internal Vector3 center;internal float lastArc,offset;
  internal MaterialPropertyBlock props=new MaterialPropertyBlock();
  static readonly System.Collections.Generic.Dictionary<Mesh,Mesh> cut=new System.Collections.Generic.Dictionary<Mesh,Mesh>();
  internal Sector(AeroPart p,int index){
   part=p;plate=p.GetComponent<MeshRenderer>();mesh=p.GetComponent<MeshFilter>();normal=mesh.sharedMesh;
   center=normal.bounds.center;offset=index*.19f;
   tint=plate.sharedMaterial.GetColor(Base);
   var children=p.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.GetComponentInParent<AeroPart>()==p).ToArray();
   inside=children.Where(x=>x.name.StartsWith("Ribs_")||x.name.StartsWith("Cells_")||x.name.StartsWith("Flux_")).ToArray();
   faces=children.Where(r=>!inside.Contains(r)&&r!=plate&&r.sharedMaterial && (r.name.StartsWith("Jet")||r.name.StartsWith("Corona")||r.name.StartsWith("Vane")||r.name=="Foredeck"||r.name=="SensorBezel")).ToArray();
   foreach(var x in inside)x.forceRenderingOff=true;
   p.onApplyDamage+=Hit;p.onPartDetached+=Broken;
  }
  internal bool split;
  // Preserve the natural game joint solver. Reduce residual strength as the
  // shell is breached, without weakening an intact craft during high-g flight.
  internal void Cut(Field owner,float force){
   if(split||!part||part.gameObject==owner.gameObject||part.IsDetached()||!part.rb||part.rb==owner.plane.rb||part.Joints.Length==0)return;
   split=true;part.BreakAllJoints();
   Vector3 local=owner.transform.InverseTransformPoint(part.transform.TransformPoint(center));
   float left=local.x<0?-1f:1f;
   Vector3 direction=new Vector3(local.x*1.6f,local.y+Mathf.Sin(part.id*7.13f),local.z*.6f);
   if(direction.sqrMagnitude<.02f)direction=Vector3.up;
   part.rb.AddForce(owner.transform.TransformDirection(direction.normalized)*force,ForceMode.VelocityChange);
   part.rb.AddRelativeTorque(new Vector3(left,.7f,-left)*Mathf.Min(2.5f,force*.28f),ForceMode.VelocityChange);
  }
  void Hit(UnitPart.OnApplyDamage e){lastArc=0;}
  void Broken(UnitPart u){lastArc=0;}
  internal void Clear(){if(part){part.onApplyDamage-=Hit;part.onPartDetached-=Broken;}}
  void Tear(){
   if(!open&&!cut.TryGetValue(normal,out open)){
    var indices=normal.triangles;var kept=new System.Collections.Generic.List<int>();
    for(int j=0;j+5<indices.Length;j+=6){
     int face=(j/6)%20;
     if(face>=2&&face<=7||face>=12&&face<=17)continue;
     for(int i=0;i<6;i++)kept.Add(indices[j+i]);
    }
    open=UnityEngine.Object.Instantiate(normal);open.name=normal.name+" | fractured";open.triangles=kept.ToArray();cut[normal]=open;
   }
   mesh.sharedMesh=open;
  }
  internal void Paint(Field f,float age,float now,float power,bool blackout){
   if(!part||!plate)return;
   bool lost=part.IsDetached();
   float hp=part.hitPoints;
   // A blackout is electrical, not the disappearance of intact armor.
   bool critical=hp<24;
   bool ruptured=lost && hp<80;
   bool expose=hp<66 || ruptured;
   if(expose&&!critical&&mesh.sharedMesh==normal)Tear();
   if(!expose&&mesh.sharedMesh!=normal)mesh.sharedMesh=normal;
   plate.forceRenderingOff=critical;
   float wave=hp<93||f.ended?Mathf.PerlinNoise(offset+2,now*17):1;
   float instability=hp<32?(.08f+wave*wave*1.9f):hp<66?(wave>.46f?.58f:.025f):hp<93?(wave<.28f?.22f:.86f):1;
   float start=Mathf.SmoothStep(0,1,(age-.64f-offset*.13f)/.6f);
   float level=lost||blackout?0:power*instability;
   if(f.ended&&!blackout&&!lost)level=wave*wave*4;
   plate.GetPropertyBlock(props);props.SetColor(Base,Color.Lerp(new Color(.075f,.052f,.09f),tint,Mathf.Clamp01(hp*.01f)*(blackout||lost?.42f:1f)));
   props.SetColor(Emission,new Color(1.75f,.23f,5f)*level*start);plate.SetPropertyBlock(props);
   foreach(var x in faces)if(x){
    x.forceRenderingOff=critical;
    float window=x.name.StartsWith("Corona")?Mathf.Clamp01((age-1.6f)*3):start;
    x.GetPropertyBlock(props);props.SetColor(Emission,new Color(1.25f,.17f,3.8f)*level*window);x.SetPropertyBlock(props);
   }
   foreach(var x in inside)if(x){
    x.forceRenderingOff=!expose && age>2.3f;
    if(x.name.StartsWith("Flux_")){
     x.GetPropertyBlock(props);props.SetColor(Emission,new Color(1.3f,.08f,4.8f)*level*Mathf.Clamp01((age-offset*.11f)*3));x.SetPropertyBlock(props);
    }
   }
   if(expose&&!lost&&!blackout&&now>lastArc&&plate.enabled && f.lightMat && (!Camera.main||(Camera.main.transform.position-part.transform.position).sqrMagnitude<160000)){
    lastArc=now+(critical?.19f:.68f)+wave*.48f;
    var c=part.transform.TransformPoint(center);
    Effect.Arc(c,part.transform,f.lightMat,Mathf.Clamp(normal.bounds.extents.magnitude*.32f,.14f,.78f));
   }
  }
 }
 void Awake(){
  plane=GetComponent<Aircraft>();born=Time.time;
  var hull=GetComponentsInChildren<MeshCollider>(true);
  for(int i=0;i<hull.Length;i++)for(int j=0;j<i;j++)if(hull[i].enabled&&hull[j].enabled)Physics.IgnoreCollision(hull[i],hull[j]);
  var render=GetComponentsInChildren<Renderer>(true);
  foreach(var r in render)if(r is SkinnedMeshRenderer||r.name=="tacscreen"||r.name=="cockpit_int"||r.name=="canopy"||r.name=="canopy_int"||r.name=="EjectionSeat")r.forceRenderingOff=true;
  exhaust=GetComponentsInChildren<Renderer>(true).Where(r=>r.name.ToLowerInvariant().Contains("afterburner")).ToArray();
  flame=exhaust.FirstOrDefault(x=>x.name=="afterburner_flame");
  if(flame){
   plasma=Spectrum.Attach(flame.transform.parent,transform);
   if(plasma)flame.forceRenderingOff=true;
  }
  Debug.Log("[Veil] Plume "+string.Join(",",exhaust.Select(x=>x.name)));
  lightMat=render.First(x=>x.name=="CoronaSensor").sharedMaterial;
  zones=GetComponentsInChildren<AeroPart>(true).Select((p,i)=>new Sector(p,i)).ToArray();
  plane.onDisableUnit+=Off;
  foreach(var z in zones)z.Paint(this,0,born,0,false);
 }
 void Off(Unit u){if(plane.disabled)EndLink(true);}
 void OnDestroy(){
  if(plane)plane.onDisableUnit-=Off;
  if(zones!=null)foreach(var z in zones)z.Clear();
 }
 internal void EndLink(bool collapse){
  if(!ended){
   ended=true;violent=collapse;offTime=Time.time;
   if(collapse)Effect.Burst(transform.position,plane.rb?plane.rb.velocity:Vector3.zero,lightMat,true);
   else Effect.Sound(transform.position,2,.5f);
  }
  if(released)return;
  var player=plane.Player;
  if(!player||player.Aircraft!=plane)return;
  released=true;bool local=GameManager.IsLocalAircraft(plane);
  if(local){
   var cam=SceneSingleton<CameraStateManager>.i;
   if(cam && cam.followingUnit==plane)cam.SetFollowingUnit(null);
   var hud=SceneSingleton<CombatHUD>.i;if(hud&&hud.aircraft==plane)hud.RemoveAircraft();
   FlightHud.EnableCanvas(false);
   var display=AccessTools.Field(typeof(Aircraft),"statusDisplay").GetValue(plane) as Component;
   if(display)display.gameObject.SetActive(false);
  }
  player.RemoveAircraft(plane);
  if(local)player.ShowMap(.25f);
  Debug.Log("[Veil] Remote link released local="+local+" detached="+(player.Aircraft!=plane));
 }
 internal void TryPulse(Missile m){
  if(ended||!plane.rb)return;
  Vector3 away=m.rb.position-plane.rb.position;
  if(away.sqrMagnitude>330*330 || Vector3.Dot(m.rb.velocity-plane.rb.velocity,away)>=0)return;
  if(Time.time>=flash){
   if(Time.time<next)return;
   flash=Time.time+1.35f;next=Time.time+3.5f;
   Effect.Burst(transform.position,plane.rb.velocity,lightMat,false);
  }
  var tag=m.GetComponent<PhaseState>()??m.gameObject.AddComponent<PhaseState>();
  tag.Scramble(plane);m.SetTarget(null);
  Vector3 n=away.sqrMagnitude>.001f?away.normalized:plane.transform.right;
  Vector3 dir=(n+.52f*Vector3.ProjectOnPlane(plane.transform.right,n)).normalized;
  m.rb.velocity=plane.rb.velocity+dir*Mathf.Max(120,(m.rb.velocity-plane.rb.velocity).magnitude);
  m.rb.rotation=Quaternion.LookRotation(dir);
  Debug.Log("[Veil] Phase pulse "+m.name+" lock="+m.targetID);
 }
 void FixedUpdate(){
  if(!plane||zones==null||!plane.LocalSim||!plane.IsServer)return;
  if(!ended){
   foreach(var z in zones){
    if(!z.part||z.split||z.part.IsDetached()||z.part.hitPoints>38)continue;
    z.Cut(this,3.5f);
   }
   return;
  }
  if(disassembled||!plane.disabled)return;
  float dt=Time.time-offTime;
  if(dt<(violent?.48f:.12f))return;
  // Release the peripheral spars first. A total collapse also opens the keel.
  foreach(var z in zones){
   var p=z.part;if(!p||z.split||p.IsDetached())continue;
   string n=p.name;
   bool outer=n.StartsWith("Scythe")||n.StartsWith("Trailing")||n.StartsWith("fin_");
   bool module=n.Contains("_Cell");
   bool spine=n.StartsWith("Core_")||n=="cockpit_F"||n=="engine"||n.StartsWith("wing_")&&!module;
   if(!violent){
    if(outer||n=="engine_Cell0"||n=="Core_Cell0")z.Cut(this,4.2f);
   }else if(outer||dt>.65f&&module||dt>.76f&&spine){
    z.Cut(this,outer?9f:6f);
   }
  }
  if(dt>1.06f)disassembled=true;
 }
 Renderer plasma,flame;Renderer[] exhaust;MaterialPropertyBlock hue=new MaterialPropertyBlock();
 void LateUpdate(){
  if(plasma){
   float jetPower=!ended&&flame&&flame.enabled&&flame.gameObject.activeInHierarchy?Mathf.Clamp01(flame.sharedMaterial.GetFloat("_Brightness")/40f):0;
   plasma.enabled=jetPower>.01f;
   if(plasma.enabled){
    plasma.transform.localScale=new Vector3(1,1,(.95f+.07f*Mathf.PerlinNoise(Time.time*19,0))*jetPower);
    plasma.GetPropertyBlock(hue);hue.SetColor("_Color",new Color(1,1,1,jetPower));plasma.SetPropertyBlock(hue);
   }
  }
  if(!ended && exhaust!=null)foreach(var r in exhaust)if(r)Spectrum.Tint(r,hue,true);
  if(!plane||zones==null)return;
  if(!ended&&plane.IsServer&&!plane.disabled && (zones[0].part.hitPoints<=0 || !plane.cockpit || plane.cockpit.IsDetached() || plane.cockpit.hitPoints<=0)){
   Debug.Log("[Veil] Structural link lost");plane.DisableUnit();
  }
  if(plane.disabled&&!ended)EndLink(true);
  float now=Time.time,age=now-born;
  if(!ready&&age>.05f&&!ended && plane.NetworkHQ){
   ready=true;born=now;age=0;Effect.Sound(transform.position,0,.42f);
  }
  if(age>2.5f && !ended && now>=flash && (Time.frameCount%4)!=0)return;
  if(darkened && disassembled)return;
  if(ended&&now-offTime>.72f)darkened=true;
  float power=now<flash?2.8f+.7f*Mathf.Sin(now*31):now<next?.38f:.95f+.06f*Mathf.Sin(now*3.2f);
  foreach(var z in zones)z.Paint(this,age,now,power,ended&&now-offTime>.72f);
 }
 internal float Reserve=>ended?1f:Mathf.Clamp01(1f-(next-Time.time)/3.5f);
}
}

