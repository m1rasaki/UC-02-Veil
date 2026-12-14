#if PROBE
using UnityEngine;
using NuclearOption.Networking;
using NuclearOption.SavedMission;
using System.Linq;
using System;
using HarmonyLib;
using Object=UnityEngine.Object;
namespace Veil {
[BepInEx.BepInPlugin("io.umbra.veil.offlinetest","Veil offline test","1.2.0")]
[BepInEx.BepInDependency("io.umbra.veil")]
public sealed class Lab:BepInEx.BaseUnityPlugin {
 void Awake(){Application.runInBackground=true;new Harmony("io.umbra.veil.offlinetest").PatchAll(typeof(Lab).Assembly);}
 void Update(){
  if(!Probe.def && Encyclopedia.Lookup!=null && Encyclopedia.Lookup.TryGetValue("umbra_veil_09",out var d))Probe.def=d as AircraftDefinition;
  Probe.Tick();
 }
}
internal static class Probe {
 internal static AircraftDefinition def;
 static Aircraft bot;static float aiNext,retryAt,aiEnd;static int retries;static Vector3 aiOrigin;
 static Aircraft wreck;static bool stale;static bool fired,shot,damage;static int cycle;static Missile friendly,standard,variant;static bool pair,camShot,hud;static bool stress;
 static int phase;
 static void Inspect(bool damaged=false,bool dart=false,bool top=false){
  var hull=a.partLookup.SelectMany(p=>p.GetComponentsInChildren<MeshRenderer>(true)).Distinct().ToArray();
  Debug.Log("CHECK canopy visible="+hull.Count(r=>r.name.StartsWith("canopy")&&r.enabled&&!r.forceRenderingOff)+" foredeck="+hull.Any(r=>r.name=="Foredeck")+" displays="+!!Object.FindObjectOfType<FlightHud>()+" combat="+!!Object.FindObjectOfType<CombatHUD>());
  Debug.Log("CHECK null components="+a.GetComponentsInChildren<Component>(true).Count(x=>!x)+" missing meshes="+hull.Count(x=>!x.GetComponent<MeshFilter>()?.sharedMesh)+" missing mats="+hull.Count(x=>!x.sharedMaterial)+" hud="+!!def.aircraftParameters.HUDExtras+" status="+!!def.aircraftParameters.StatusDisplay);
  var m=a.GetComponent<MeshRenderer>().sharedMaterial;
  Debug.Log("CHECK emission "+m.IsKeywordEnabled("_EMISSION")+" "+m.GetColor("_EmissionColor")+" shader="+m.shader.name);
  Debug.Log("CHECK PBR "+string.Join(",",new[]{"_BaseMap","_MetallicGlossMap","_BumpMap","_OcclusionMap","_EmissionMap"}.Select(x=>m.GetTexture(x)?.name)));
  var go=new GameObject("Surface review");var cam=go.AddComponent<Camera>();cam.enabled=false;
  var rt=RenderTexture.GetTemporary(1440,1080,24);var prev=RenderTexture.active;
  var tex=new Texture2D(1440,1080,TextureFormat.RGB24,false);
  var old=hull.Select(x=>x.enabled).ToArray();
  try{
   a.SetCockpitRenderers(false);
   cam.targetTexture=rt;cam.fieldOfView=42;cam.nearClipPlane=.2f;cam.farClipPlane=50000;
   cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.17f,.20f,.25f);
   cam.transform.position=a.transform.TransformPoint(new Vector3(10,11,14));cam.transform.LookAt(a.transform.position,a.transform.up);
   foreach(string view in top?new[]{"Overhead"}:dart?new[]{"Dart"}:damaged?new[]{"Damage","Plume","OverheadDamage"}:new[]{"Inspection","Rear","Remote"}){
    if(view.StartsWith("Overhead")){
     var center=a.transform.TransformPoint(new Vector3(0,0,-2.4f));
     cam.transform.position=center+a.transform.up*28;
     cam.transform.LookAt(center,a.transform.forward);
     var wake=hull.FirstOrDefault(r=>r.name=="Ion wake");
     var jet=hull.First(r=>r.name=="afterburner_flame");
     Debug.Log("CHECK overhead "+view+" throttle="+a.GetInputs().throttle+" wake="+(wake&&wake.enabled&&!wake.forceRenderingOff)+" brightness="+jet.sharedMaterial.GetFloat("_Brightness")+" speed="+a.rb.velocity.magnitude);
    }
    if(view=="Plume"){
     cam.transform.position=a.transform.TransformPoint(new Vector3(11,3,-18));cam.transform.LookAt(a.transform.TransformPoint(new Vector3(0,0,-5)),a.transform.up);
     foreach(var r in hull.Where(r=>r.name.Contains("afterburner"))){
      var block=new MaterialPropertyBlock();r.GetPropertyBlock(block);
      Debug.Log("CHECK jet "+r.name+" on="+r.enabled+" tint="+block.GetColor("_Tint")+" material="+r.sharedMaterial.name+" emission="+block.GetColor("_EmissionColor"));
     }
    }
    if(view=="Dart"){
     cam.transform.position=variant.transform.TransformPoint(new Vector3(5,1,-6));cam.transform.LookAt(variant.transform.position,variant.transform.up);
    }
    if(view=="Rear"){
     cam.transform.position=a.transform.TransformPoint(new Vector3(0,2,-17));cam.transform.LookAt(a.transform.position,a.transform.up);
    }
    if(view=="Remote"){
     a.SetCockpitRenderers(true);
     Debug.Log("CHECK first-person visible="+string.Join(",",hull.Where(r=>r.enabled&&!r.forceRenderingOff).Select(r=>r.name)));
     var eye=a.cockpitViewPoint;Debug.Log("CHECK eye "+eye.name+" loc="+a.transform.InverseTransformPoint(eye.position));
     cam.transform.SetPositionAndRotation(eye?eye.position:a.cockpit.transform.position,a.transform.rotation);
     cam.fieldOfView=65;
    }
    cam.Render();RenderTexture.active=rt;
   tex.ReadPixels(new Rect(0,0,1440,1080),0,0);tex.Apply();
   System.IO.File.WriteAllBytes(view+".png",tex.EncodeToPNG());
   }
  }finally{
   for(int i=0;i<hull.Length;i++)hull[i].enabled=old[i];
   cam.targetTexture=null;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);Object.Destroy(go);
  }
 }
 static float next=10;
 static Aircraft a;
 static float start;
 static float peak;static int calls;static Missile test;static bool sent;
 static bool pulseShot;static bool above;static bool dartShot;static float capture;
 public static void Tick(){
  if(capture>0&&Time.time>=capture){
   capture=0;
   var plume=GameObject.Find("Veil purple burst");
   if(plume){
    var go=new GameObject("Burst review");var cam=go.AddComponent<Camera>();cam.enabled=false;
    var rt=RenderTexture.GetTemporary(1200,800,24);var prev=RenderTexture.active;
    var tex=new Texture2D(1200,800,TextureFormat.RGB24,false);
    cam.targetTexture=rt;cam.transform.position=plume.transform.position+new Vector3(20,15,-85);cam.transform.LookAt(plume.transform.position);
    cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.17f,.2f,.25f);
    cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1200,800),0,0);tex.Apply();
    System.IO.File.WriteAllBytes("Core.png",tex.EncodeToPNG());
    RenderTexture.active=prev;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);Object.Destroy(go);
   }
  }
  if(Time.realtimeSinceStartup>190){Application.Quit();return;}
  if(phase==2&&cycle==0&&a&&Time.time-start>3.5f&&!hud){hud=true;Debug.Log("CHECK live feed initialized");}
    if(test&&cycle==0&&retries<3&&Time.time>=retryAt){
     retries++;retryAt=Time.time+.29f;
     test.SetTarget(a);
     Debug.Log("CHECK lock retry "+test.targetID+" friendly="+(friendly?friendly.targetID.ToString():"gone"));
    }
  if(bot&&Time.time>aiNext){
   aiNext=Time.time+3;
   var ci=bot.GetInputs();
   Debug.Log($"CHECK AI player={!!bot.Player} disabled={bot.disabled} autopilot={bot.autopilot?.GetType().Name} pilot={bot.pilots[0].currentState?.GetType().Name} state={bot.pilots[0].GetCurrentState()} speed={bot.speed:F1} altitude={bot.radarAlt:F0} pitch={ci.pitch:F2} roll={ci.roll:F2} throttle={ci.throttle:F2} ammo={bot.weaponStations.Sum(w=>w.Ammo)}");
  }
  if(def==null||Time.realtimeSinceStartup<next)return;
  try{
   if(phase==0){
    phase=1;
    var keys=MissionGroup.Default.GetMissions().Concat(MissionGroup.BuiltIn.GetMissions()).ToList();
    Debug.Log("CHECK Missions "+string.Join(",",keys.Select(k=>k.Name)));
    var key=keys.FirstOrDefault(k=>k.Name.ToLower().Contains("free flight")||k.Name.ToLower().Contains("freeflight"));
    if(!key.IsValid())key=keys.First();
    if(!key.TryLoad(out var mission,out var error))throw new Exception(error);
    Debug.Log("CHECK starting "+key.Name);
    MissionManager.SetMission(mission,false);
    NetworkManagerNuclearOption.i.StartHost(new HostOptions(SocketType.Offline, GameState.SinglePlayer, mission.MapKey));
    next=Time.realtimeSinceStartup+10;
    return;
   }
   if(phase==1){
    var sp=Object.FindObjectOfType<Spawner>();
    var hq=Object.FindObjectOfType<FactionHQ>();
    if(!sp||!hq||!sp.IsServer||!Datum.origin){next=Time.realtimeSinceStartup+1;return;}
    phase=2;
    Debug.Log("CHECK Hangars "+Object.FindObjectsOfType<Hangar>().Count(h=>h.GetAvailableAircraft()?.Contains(def)==true));
    GameManager.GetLocalPlayer<NuclearOption.Networking.Player>(out var player); if(player.HQ)hq=player.HQ;
    var point=Object.FindObjectsOfType<Hangar>().First(h=>h.GetAvailableAircraft()?.Contains(def)==true).transform.position+Vector3.up*(cycle>=3?190:3800);
    if(cycle==4)point+=new Vector3(860,0,0);
    a=sp.SpawnAircraft(player,def.unitPrefab,def.aircraftParameters.loadouts[1],1,new LiveryKey(0),point.ToGlobalPosition(),cycle>=3?Quaternion.Euler(72,0,0):Quaternion.identity,cycle>=3?new Vector3(0,-210,66):Vector3.forward*340,null,hq,"VEIL_TEST"+cycle,1,1);
    if(cycle==0){
     aiOrigin=point+new Vector3(1900,600,1700);
     bot=sp.SpawnAircraft(null,def.unitPrefab,def.aircraftParameters.loadouts[1],1,new LiveryKey(0),aiOrigin.ToGlobalPosition(),Quaternion.identity,Vector3.forward*275,null,hq,"VEIL_AI",.8f,.7f);
     aiNext=Time.time+1;
     var filter=a.GetControlsFilter();
     Debug.Log("CHECK limits definition="+def.aircraftParameters.aircraftGLimit+" controller="+Traverse.Create(filter.GetFlyByWire()).Field("gLimitPositive").GetValue<float>());
    }
    start=Time.time;next=Time.realtimeSinceStartup+.12f;
    Debug.Log("CHECK spawn "+a+" parts "+a.partLookup.Count+" server="+a.IsServer);
    return;
   }
   if(phase==2){
    if(cycle>=3){
     if(!a||a.disabled||Time.time-start>7){
      Debug.Log("CHECK crash age="+(Time.time-start)+" gone="+(!a)+" disabled="+(a&&a.disabled)+" player="+GameManager.IsLocalAircraft(a));
      phase=4;next=Time.realtimeSinceStartup+2;
     }return;
    }
    if(!a){Debug.Log("CHECK aircraft lost");phase=3;return;}
    peak=Mathf.Max(peak,a.gForce);
    bool pulseView=sent&&!pulseShot&&Time.time-start>11.25f;
    if(cycle==0 && Time.time-start>2.65f && (!camShot||pulseView)){
     if(pulseView)pulseShot=true;
     var info=def.aircraftParameters.loadouts[1].weapons[0].info;
     var stock=(AircraftDefinition)Encyclopedia.Lookup["UFO"];
     Debug.Log("CHECK icon "+def.mapIcon?.name+" unique="+(def.mapIcon&&def.mapIcon!=stock.mapIcon&&def.mapIcon==def.friendlyIcon&&def.mapIcon==def.hostileIcon));
     Debug.Log("CHECK descriptions "+def.unitName+" / "+def.description+" / "+info.weaponName+" / "+info.description);
     camShot=true;var cm=SceneSingleton<CameraStateManager>.i;
     if(cm.currentState!=cm.cockpitState)cm.SwitchState(cm.cockpitState);
     var camera=cm.mainCamera;
     var canvas=Traverse.Create(SceneSingleton<FlightHud>.i).Field("canvas").GetValue<Canvas>().rootCanvas;
     Debug.Log("CHECK telemetry="+!!GameObject.Find("Veil telemetry"));Debug.Log("CHECK native HUD active="+canvas.isActiveAndEnabled+" mode="+canvas.renderMode+" camera="+canvas.worldCamera);
     var oldMode=canvas.renderMode;var oldCam=canvas.worldCamera;var oldDist=canvas.planeDistance;
     var saved=camera.targetTexture;var prev=RenderTexture.active;
     var rt=RenderTexture.GetTemporary(1720,720,24);var tex=new Texture2D(1720,720,TextureFormat.RGB24,false);
     try{
      camera.targetTexture=rt;
      canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1.8f;
      Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
      tex.ReadPixels(new Rect(0,0,1720,720),0,0);tex.Apply();System.IO.File.WriteAllBytes(pulseView?"PulseHUD.png":"NativeHUD.png",tex.EncodeToPNG());
     }catch(Exception ex){Debug.Log("CHECK render "+ex);}
     finally{canvas.worldCamera=oldCam;canvas.renderMode=oldMode;canvas.planeDistance=oldDist;camera.targetTexture=saved;RenderTexture.active=prev;RenderTexture.ReleaseTemporary(rt);Object.Destroy(tex);}
    }
    if(!above&&cycle==0&&Time.time-start>7){above=true;Inspect(false,false,true);}
    if(cycle==0 && Time.time-start>3 && Time.time-start<9){
     var cm=SceneSingleton<CameraStateManager>.i;
     Debug.Log("CHECK view "+(cm.currentState==cm.cockpitState)+" at "+a.transform.InverseTransformPoint(cm.mainCamera.transform.position));
    }
    if(cycle==2){
     if(!stale&&wreck&&Time.time-start>1){
      stale=true;wreck.pilots[0].ApplyDamage(0,100000,0,0);
      Debug.Log("CHECK old wreck hit. New camera retained="+(SceneSingleton<CameraStateManager>.i.followingUnit==a));
     }
     if(!pair){
      pair=true;
      var sp=Object.FindObjectOfType<Spawner>();var md=Encyclopedia.i.missiles.First(x=>x.name.ToLower().Contains("missile_ufo"));
      var owner=UnitRegistry.allUnits.First(x=>x && !(x is Aircraft) && x.NetworkHQ && x.NetworkHQ==a.NetworkHQ);
      var startPoint=a.rb.position+Vector3.up*140;
      standard=sp.SpawnMissile(md,startPoint+Vector3.left*65,Quaternion.identity,Vector3.forward*310,null,owner);
      variant=sp.SpawnMissile(md,startPoint+Vector3.right*65,Quaternion.identity,Vector3.forward*310,null,a);
     }
     if(variant&&!dartShot&&variant.timeSinceSpawn>1){dartShot=true;Inspect(false,true);}
     if(standard && variant)Debug.Log($"CHECK compare speed {standard.rb.velocity.magnitude:F1}/{variant.rb.velocity.magnitude:F1} torque {standard.GetTorque()}/{variant.GetTorque()} time {standard.GetTotalBurnTime()}/{variant.GetTotalBurnTime()}");
    }
    if(cycle>0){
     Debug.Log("CHECK linked cycle="+cycle+" local="+GameManager.IsLocalAircraft(a)+" follow="+(SceneSingleton<CameraStateManager>.i.followingUnit==a)+" camera="+SceneSingleton<CameraStateManager>.i.currentState.GetType().Name+" parts="+a.partLookup.Count);
     if(Time.time-start>(cycle==1?3:10)){
      if(cycle==1){wreck=a;a.StartEjectionSequence();}else a.DisableUnit();
      phase=4;next=Time.realtimeSinceStartup+2;return;
     }
     next=Time.realtimeSinceStartup+.75f;return;
    }
    if(!shot && Time.time-start>1){shot=true;try{Inspect();}catch(Exception e){Debug.Log("CHECK camera "+e);}}
    if(!fired && Time.time-start>11.5f){
     fired=true;Debug.Log("CHECK Launch");
     a.weaponStations[0].LaunchMount(a,null,(a.transform.position+a.transform.forward*3000).ToGlobalPosition());
    }
    if(!damage && Time.time-start>13){
     damage=true;var tip=a.partLookup.First(x=>x.name=="Scythewing_L");tip.ApplyDamage(10,0,0,0);
     foreach(var p in a.partLookup)if(p.name=="wing_R"||p.name=="fin_R"||p.name.StartsWith("wing_R_Cell"))p.ApplyDamage(54,0,0,0);
     Debug.Log("CHECK exposed shot pending");
    }
    if(!sent && Time.time-start>10){
     sent=true;
     var md=Encyclopedia.i.missiles.FirstOrDefault(x=>x.name.ToLower().Contains("missile_ufo"));
     if(md){ var owner=UnitRegistry.allUnits.First(x=>x && x!=a && x.NetworkHQ && x.NetworkHQ!=a.NetworkHQ);
      test=Object.FindObjectOfType<Spawner>().SpawnMissile(md,a.rb.position+Vector3.forward*175,Quaternion.LookRotation(Vector3.back),Vector3.back*410,a,owner);
      friendly=Object.FindObjectOfType<Spawner>().SpawnMissile(md,a.rb.position-Vector3.right*320,Quaternion.LookRotation(Vector3.right),Vector3.right*270,a,a);
      retryAt=Time.time+.2f;Debug.Log("CHECK missile "+test+" target "+test.targetID);}
    }
    if(sent){
     foreach(var c in Resources.FindObjectsOfTypeAll<ChargeIndicator>()){
      if(Traverse.Create(c).Field("powerSupply").GetValue<PowerSupply>()!=a.GetPowerSupply())continue;
      var view=Traverse.Create(c);
      var label=view.Field("readout").GetValue<TMPro.TextMeshProUGUI>();
      var bar=view.Field("chargeBar").GetValue<UnityEngine.UI.Image>();
      Debug.Log($"CHECK capacitor visible={c.isActiveAndEnabled} text={label.text} fraction={bar.rectTransform.sizeDelta.x/view.Field("barLength").GetValue<float>():F2} actual={a.GetPowerSupply().GetCharge():F2}");
     }
    }
    if(test)Debug.Log("CHECK post "+test.targetID+" dist="+Vector3.Distance(test.rb.position,a.rb.position));
    Debug.Log("CHECK control "+calls+" local="+GameManager.IsLocalAircraft(a)+" pitch="+a.GetInputs().pitch+" torque="+Traverse.Create(a.GetComponent<MagicTorqueController>()).Field("powerRatio").GetValue<float>()+" omega="+a.CockpitRB().angularVelocity+" pos="+a.transform.position+" hp="+string.Join(",",a.partLookup.Select(x=>x.hitPoints.ToString("F0"))));
    Debug.Log("CHECK weapons "+string.Join(",",a.weaponStations.Select(x=>x.Weapons.Count+"/"+x.FullAmmo)));
    Debug.Log($"CHECK t={Time.time-start:F2} v={a.rb.velocity.magnitude:F1} g={a.gForce:F2} peak={peak:F2} disabled={a.disabled} stations={a.weaponStations.Count} ammo={a.weaponStations.Sum(w=>w.Ammo)} sim={a.LocalSim} scale={Time.timeScale}");
    next=Time.realtimeSinceStartup+1;
    if(damage && !stress && Time.time-start>14){
     stress=true;Inspect(true);
     Debug.Log("CHECK exposed frames="+a.partLookup.SelectMany(p=>p.GetComponentsInChildren<MeshRenderer>(true)).Distinct().Count(r=>r.name.StartsWith("Ribs_")&&!r.forceRenderingOff));
     var tip=a.partLookup.First(x=>x.name=="Scythewing_L");tip.ApplyDamage(57,0,0,0);
    }
    if(Time.time-start>16){
     Debug.Log("CHECK detached="+a.partLookup.Count(p=>p.IsDetached()));
     capture=Time.time+.99f;a.DisableUnit();phase=4;next=Time.realtimeSinceStartup+2;
    }
   }else if(phase==4){
    if(a){
     var pieces=a.partLookup.Where(p=>p&&p.rb).ToArray();
     int far=pieces.Count(p=>Vector3.Distance(p.rb.position,a.rb.position)>8);
     int coated=pieces.Count(p=>p.GetComponent<MeshRenderer>()&&!p.GetComponent<MeshRenderer>().forceRenderingOff);
     Debug.Log($"CHECK wreck cycle={cycle} detached={pieces.Count(p=>p.IsDetached())} far={far} armored={coated} joints={pieces.Sum(p=>p.GetComponents<FixedJoint>().Length)}");
    }
    Debug.Log("CHECK released "+cycle+" following="+(SceneSingleton<CameraStateManager>.i.followingUnit==a)+" player="+GameManager.IsLocalAircraft(a)+" fx="+Object.FindObjectsOfType<MonoBehaviour>().Count(x=>x&&x.GetType().FullName=="Veil.Effect"));
    cycle++;phase=cycle<5?1:3;next=Time.realtimeSinceStartup+1;
   }else if(cycle==5&&bot&&!bot.disabled){
    if(aiEnd==0){aiEnd=Time.time+90;Time.timeScale=3;}
    if(Time.time>=aiEnd){Time.timeScale=1;Application.Quit();}
   }else Application.Quit();
  }catch(Exception e){Debug.LogError("CHECK "+e);phase=3;}
 }
 [HarmonyPatch(typeof(CameraStateManager),"SetFollowingUnit")]
 class FollowTrace{
  static void Prefix(Unit unit){if(unit==null)Debug.Log("CHECK follow clear "+Time.time+" "+Environment.StackTrace);}
 }
 [HarmonyPatch(typeof(MountedMissile),"Fire")]
 class Live {
  static void Prefix(Unit owner){if(owner==a)Debug.Log("CHECK missile fired "+Time.time+" "+Environment.StackTrace);}
 }
 [HarmonyPatch(typeof(AeroPart),"OnCollisionEnter")]
 class Collide {
  static void Prefix(AeroPart __instance,Collision collision){if(__instance.parentUnit==a && a)Debug.Log("CHECK collision "+__instance.name+" "+collision.gameObject.name+" "+collision.impulse.magnitude);}
 }
 [HarmonyPatch(typeof(ControlsFilter),"Filter")]
 class Turn {
  static void Prefix(Aircraft ___aircraft,ControlInputs inputs,ref Vector3 rawInputs,ref bool flightAssist){
   if(!a || ___aircraft!=a)return;
   calls++;inputs.pitch=Time.time-start>=2 && Time.time-start<9?-1:0;inputs.throttle=1;inputs.roll=inputs.yaw=0;rawInputs=new Vector3(inputs.pitch,0,0);flightAssist=true;
  }
 }
}
}
#endif

