#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using KongZuo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class KZExplorationHintTests
{
 const string Key="KZ.ExplorationHintTests";
 const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
 static StringBuilder log;
 static double next,deadline,pausedAt;
 static int phase;
 static KZGameSession session;
 static KZExplorationHints hints;
 static KZStoryDirector story;
 static float elapsed;
 static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);log.AppendLine("PASS "+label);File.WriteAllText("Logs/ExplorationHints-Tests.txt",log.ToString());}
 static AudioSource Effects => (AudioSource)typeof(KZAudioFeedback)
     .GetField("sfxSource",Private).GetValue(KZAudioFeedback.Current);

 static void CheckCourtyardAudio()
 {
  // Exercise the real controller against the closed door while the worksheet owns input.
  var player=UnityEngine.Object.FindFirstObjectByType<KZFirstPersonPlayer>();
  var start=player.transform.position;
  var facing=player.transform.rotation;
  var type=typeof(KZFirstPersonPlayer);
  var move=type.GetMethod("MoveWithFeedback",Private);
  var velocity=type.GetField("horizontalVelocity",Private);
  var contact=type.GetField("lastContact",Private);
  var stepIndex=typeof(KZAudioFeedback).GetField("nextStep",Private);
  var audio=KZAudioFeedback.Current;
  void Walk(int ticks) { for(int i=0;i<ticks;i++)move.Invoke(player,new object[]{.02f}); }
  try
  {
   Effects.Stop();
   type.GetField("verticalSpeed",Private).SetValue(player,-2f);
   Walk(4);
   Check(!Effects.isPlaying,"gravity alone is silent");
   velocity.SetValue(player,Vector3.forward*3.5f);
   Walk(10);
   Check((int)stepIndex.GetValue(audio)==1 && Effects.isPlaying,"courtyard movement plays a grounded footstep");
   Effects.Stop();
   for(int i=0;i<40 && float.IsNegativeInfinity((float)contact.GetValue(player));i++)Walk(1);
   Check(!float.IsNegativeInfinity((float)contact.GetValue(player)) && Effects.isPlaying,"closed door collision plays a sound");
   int before=(int)stepIndex.GetValue(audio);
   Effects.Stop();
   Walk(50);
   Check(!Effects.isPlaying && (int)stepIndex.GetValue(audio)==before,"pushing into the door repeats neither impacts nor steps");
  }
  finally {player.Teleport(start,facing);Effects.Stop();}
 }
 static void CheckSceneAudio()
 {
  var audio=KZAudioFeedback.Current;
  string scene=SceneManager.GetActiveScene().name;
  Check(audio && audio.gameObject.scene==SceneManager.GetActiveScene() &&
        UnityEngine.Object.FindObjectsByType<KZAudioFeedback>(FindObjectsSortMode.None).Length==1,
        scene+" has one local audio component");
  var clips=(Dictionary<KZSoundCue,AudioClip>)typeof(KZAudioFeedback).GetField("mainline",Private).GetValue(audio);
  foreach(KZSoundCue cue in Enum.GetValues(typeof(KZSoundCue)))
  {
   if(cue==KZSoundCue.Gong||cue==KZSoundCue.PuzzleSuccess||cue==KZSoundCue.PuzzleFailure)continue;
   Check(clips.TryGetValue(cue,out var clip)&&clip&&clip.samples>0,scene+" loaded "+cue);
  }
  foreach(var group in new[]{"woodSteps","stoneSteps"})
  {
   var steps=(AudioClip[])typeof(KZAudioFeedback).GetField(group,Private).GetValue(audio);
   Check(steps.Length==3&&steps.Distinct().Count()==3&&steps.All(x=>x&&x.samples>0),scene+" loaded "+group);
  }
 }
 static void Boundary(string scene,string id,float seconds,HashSet<string> flags,bool foyer=false)
 {
  var step=KZExplorationHintRules.Resolve(scene,flags.Contains,foyer);
  Check(step.Id==id&&step.Delay==seconds,"step "+id+" delay "+seconds+"s");
  var timer=new KZHintTimer();timer.Advance(step,seconds-.01f,true);
  Check(timer.Text=="",id+" hidden before threshold");
  timer.Advance(step,.02f,true);Check(timer.Text==step.Text,id+" appears at threshold");
  float before=timer.Elapsed;timer.Advance(step,100,false);Check(timer.Elapsed==before,id+" pauses outside free exploration");
 }
 static void Rules()
 {
  var f=new HashSet<string>();
  Check(string.IsNullOrEmpty(KZExplorationHintRules.Resolve(KZSceneNames.Prologue,f.Contains).Id),"no guidance before worksheet is read");
  f.Add(KZFlags.Worksheet);Boundary(KZSceneNames.Prologue,"p.phone",15,f);
  var t=new KZHintTimer();t.Advance(KZExplorationHintRules.Resolve(KZSceneNames.Prologue,f.Contains),10,true);
  f.Add(KZFlags.Door);t.Advance(KZExplorationHintRules.Resolve(KZSceneNames.Prologue,f.Contains),0,true);
  Check(t.Elapsed==10,"opening front door does not restart the unanswered phone timer");
  f.Add(KZFlags.Phone);Boundary(KZSceneNames.Prologue,"p.seat",90,f);
  t.Advance(KZExplorationHintRules.Resolve(KZSceneNames.Prologue,f.Contains),0,false);Check(t.Elapsed==0&&t.Text=="","new objective clears previous prompt and elapsed time");
  f.Add(KZFlags.Seat);Boundary(KZSceneNames.Prologue,"p.register",60,f);
  f.Add(KZFlags.Register);Boundary(KZSceneNames.Prologue,"p.foyer",30,f);
  Boundary(KZSceneNames.Prologue,"p.return",30,f,true);
  f.Add(KZFlags.AnomalyStarted);f.Add(KZFlags.AnomalyResolved);Boundary(KZSceneNames.Prologue,"p.program",20,f);
  f.Add(KZFlags.Program);Check(string.IsNullOrEmpty(KZExplorationHintRules.Resolve(KZSceneNames.Prologue,f.Contains).Id),"completed prologue produces no stale prompt");
  f.Clear();Boundary(KZSceneNames.ChapterOne,"c1.ritual",120,f);
  f.Add(KZFlags.Ritual);Boundary(KZSceneNames.ChapterOne,"c1.photo",20,f);
  f.Add(KZFlags.Photo);Boundary(KZSceneNames.ChapterOne,"c1.ticket",30,f);
  f.Add(KZFlags.Ticket);Boundary(KZSceneNames.ChapterOne,"c1.align",30,f);
  f.Add(KZFlags.PhotoAligned);Boundary(KZSceneNames.ChapterOne,"c1.record",30,f);
  f.Add(KZFlags.WorkRecord);Boundary(KZSceneNames.ChapterOne,"c1.relic",30,f);
  f.Add(KZFlags.RelicIdentified);Boundary(KZSceneNames.ChapterOne,"c1.echo",30,f);
  f.Add(KZFlags.EchoFinished);Boundary(KZSceneNames.ChapterOne,"c1.backstage",30,f);
  f.Clear();f.Add(KZFlags.Photo);f.Add(KZFlags.Ritual);
  Check(KZExplorationHintRules.Resolve(KZSceneNames.ChapterOne,f.Contains).Id=="c1.ticket","early-found photo is skipped without a blocking tutorial");
  f.Add(KZFlags.EchoFinished);f.Add(KZFlags.RelicIdentified);
  Boundary(KZSceneNames.ChapterTwo,"c2.key",90,f);
  f.Add(KZChapter02Flags.Key);Boundary(KZSceneNames.ChapterTwo,"c2.open",30,f);
  f.Add(KZChapter02Flags.Open);Boundary(KZSceneNames.ChapterTwo,"c2.portrait",90,f);
  f.Add(KZChapter02Flags.Identity);f.Add(KZChapter02Flags.Friend);Boundary(KZSceneNames.ChapterTwo,"c2.drawer",60,f);
  f.Add(KZChapter02Flags.Drawer);Boundary(KZSceneNames.ChapterTwo,"c2.note",20,f);
  f.Add(KZChapter02Flags.Side("hint",true));Boundary(KZSceneNames.ChapterTwo,"c2.latch",45,f);
  f.Add(KZChapter02Flags.Latch);Boundary(KZSceneNames.ChapterTwo,"c2.cache",20,f);
  f.Add(KZChapter02Flags.Cache);Boundary(KZSceneNames.ChapterTwo,"c2.program",20,f);
  f.Add(KZChapter02Flags.Program);Boundary(KZSceneNames.ChapterTwo,"c2.compartment",45,f);
  f.Add(KZChapter02Flags.Compartment);Boundary(KZSceneNames.ChapterTwo,"c2.voucher",30,f);
  f.Add(KZChapter02Flags.Voucher);Boundary(KZSceneNames.ChapterTwo,"c2.letter",30,f);
  f.Add(KZChapter02Flags.Letter);Boundary(KZSceneNames.ChapterTwo,"c2.thread",45,f);
  f.Add(KZChapter02Flags.Argument);Boundary(KZSceneNames.ChapterTwo,"c2.xu",90,f);
  f.Add(KZChapter02Flags.Xu);Boundary(KZSceneNames.ChapterTwo,"c2.label",60,f);
  f.Add(KZChapter02Flags.Linked);Boundary(KZSceneNames.ChapterTwo,"c2.east",60,f);
  f.Add(KZChapter02Flags.East);Boundary(KZSceneNames.ChapterTwo,"c2.lock",20,f);
  f.Add(KZChapter02Flags.Lock);Boundary(KZSceneNames.ChapterTwo,"c2.photo",30,f);
  f.Add(KZChapter02Flags.Photo);Boundary(KZSceneNames.ChapterTwo,"c2.finish",20,f);
  f.Add(KZChapter02Flags.Done);Check(string.IsNullOrEmpty(KZExplorationHintRules.Resolve(KZSceneNames.ChapterTwo,f.Contains).Id),"finished chapter stops hints");
 }
 [InitializeOnLoadMethod] static void Register(){EditorApplication.playModeStateChanged-=Changed;EditorApplication.playModeStateChanged+=Changed;}
 public static void DoorGuideCommandLine()
 {
  Directory.CreateDirectory("Logs");
  KZProgressGuard.Begin("door-guide");
  SessionState.SetBool(Key+".Door",true);
  SessionState.SetBool(Key,true);
  KZChapter02Debug.SetFreshProgress();
  EditorSceneManager.OpenScene(KZSceneNames.ProloguePath,OpenSceneMode.Single);
  EditorApplication.isPlaying=true;
 }
 public static void Run()
 {
  Directory.CreateDirectory("Logs");log=new StringBuilder();Rules();
  SessionState.SetString(Key+".Rules",log.ToString());
  KZProgressGuard.Begin("exploration-hints");
  SessionState.SetBool(Key,true);SessionState.SetBool(Key+".Pass",false);
  KZChapter02Debug.SetFreshProgress();
  EditorSceneManager.OpenScene(KZSceneNames.ProloguePath,OpenSceneMode.Single);
  EditorApplication.isPlaying=true;
 }
 static void Changed(PlayModeStateChange state)
 {
  if(!SessionState.GetBool(Key,false))return;
  if(state==PlayModeStateChange.EnteredPlayMode){log=new StringBuilder(SessionState.GetString(Key+".Rules",""));phase=0;next=EditorApplication.timeSinceStartup+2;deadline=next+65;EditorApplication.update+=Tick;}
  if(state==PlayModeStateChange.EnteredEditMode)
  {EditorApplication.update-=Tick;Time.timeScale=1;KZProgressGuard.End();SessionState.SetBool(Key,false);EditorApplication.Exit(SessionState.GetBool(Key+".Pass",false)?0:1);}
 }
 static void Close(){if(KZHud.HasReadingPage)typeof(KZHud).GetMethod("ClosePage",Private).Invoke(UnityEngine.Object.FindFirstObjectByType<KZHud>(),null);}
 static void Tick()
 {
  if(!EditorApplication.isPlaying)return;EditorApplication.QueuePlayerLoopUpdate();
  if(EditorApplication.timeSinceStartup<next)return;next=EditorApplication.timeSinceStartup+.12;
  try
  {
   if(SessionState.GetBool(Key+".Door",false))
   {
    var guide=KZExplorationHints.Current;
    var player=KZStoryDirector.Current.player;
    var game=KZGameSession.EnsureExists();
    var box=(BoxCollider)typeof(KZExplorationHints).GetField("audience",Private).GetValue(guide);
    var plane=box.transform.TransformPoint(box.center+Vector3.back*box.size.z*.5f);
    var controller=player.GetComponent<CharacterController>();
    void Move(float distance)
    {
     var pos=plane+box.transform.forward*distance;
     pos.y=player.transform.position.y;
     player.transform.position=pos;
     Physics.SyncTransforms();
    }
    bool Visible(string step)=>(bool)typeof(KZExplorationHints).GetMethod("ShowEntranceGuide",Private)
      .Invoke(guide,new object[]{step,player,game});
    game.RemoveFlag(KZFlags.AudienceVisited);
    Move(-2);Check(Visible("p.seat"),"outside: first entrance is marked");
    Move(-controller.bounds.extents.z*.5f);Check(!Visible("p.seat"),"first step inside: marker disappears even before trigger callback");
    KZStoryDirector.Current.AudienceEntered();
    Move(-2);Check(!Visible("p.seat"),"stepping back outside does not re-arm completed entrance guide");
    Check(Visible("p.return"),"later return objective has its own entrance marker");
    Move(.2f);Check(!Visible("p.return"),"return marker disappears at entrance too");
    SessionState.SetBool(Key+".Door",false);
    SessionState.SetBool(Key+".Pass",true);
    EditorApplication.update-=Tick;EditorApplication.isPlaying=false;return;
   }
   if(EditorApplication.timeSinceStartup>deadline)throw new TimeoutException("phase="+phase);
   switch(phase)
   {
    case 0:
     session=KZGameSession.EnsureExists();story=KZStoryDirector.Current;hints=KZExplorationHints.Current;
     CheckSceneAudio();
     Check(story&&hints&&KZAudioFeedback.Current,"scene loads hint scheduler and audio");
     Check(KZHud.HasReadingPage&&!session.HasFlag(KZFlags.Worksheet),"worksheet starts unread");
     Check(!KZAudioFeedback.Current.IsPhoneRinging,"phone silent before worksheet completion");
     CheckCourtyardAudio();
     Check(hints.Text=="","no automatic task on initial page");
     Close();phase=1;break;
    case 1:
     if(KZHud.IsModal)return;
     Check(session.HasFlag(KZFlags.Worksheet),"worksheet callback marks completion");
     Check(KZAudioFeedback.Current.IsPhoneRinging,"phone ringing starts after worksheet");
     Check(KZAudioFeedback.Current.GetComponentsInChildren<AudioSource>().Any(source=>source.loop&&source.isPlaying&&
       source.clip==Resources.Load<AudioClip>("KZMainlineSfx/Phone")),"phone uses the new ringtone");
     Check(hints.Timer.Step.Id=="p.phone"&&hints.Text=="","15-second phone guidance initially hidden");
     var door=story.frontDoor.GetComponent<KZInteractable>();
     story.Handle(door);
     Check(session.HasFlag(KZFlags.Door)&&Effects.isPlaying,"opening the front door starts a sound");
     Effects.Stop();story.Handle(door);
     Check(!Effects.isPlaying,"already-open door stays silent");
     var step=KZExplorationHintRules.Resolve(KZSceneNames.Prologue,session.HasFlag);
     hints.Timer.Advance(step,15,true);Check(!string.IsNullOrEmpty(hints.Text),"phone guidance revealed after eligible time");
     KZHud.ShowPage("计时检查","阅读时不应消耗探索提示时间。");phase=2;break;
    case 2:
     elapsed=hints.Timer.Elapsed;pausedAt=EditorApplication.timeSinceStartup;phase=3;break;
    case 3:
     if(EditorApplication.timeSinceStartup-pausedAt<.8)return;
     Check(hints.Timer.Elapsed==elapsed,"reading UI pauses actual runtime hint clock");
     Close();phase=4;break;
    case 4:
     if(KZHud.IsModal)return;
     var phone=UnityEngine.Object.FindObjectsByType<KZInteractable>(FindObjectsSortMode.None).First(x=>x.action==KZActionKind.Phone);
     story.Handle(phone);Check(!KZAudioFeedback.Current.IsPhoneRinging,"answering stops looped phone ringing");
     Check(Effects.isPlaying,"lifting receiver has a separate one-shot sound");
      Check(KZHud.IsModal&&!KZHud.HasReadingPage,"phone displays subtitles without opening a document");
      phase=5;break;
    case 5:
     if(KZHud.IsModal)return;
     Check(session.HasFlag(KZFlags.Phone),"phone completion uses original story callback");
     phase=6;break;
    case 6:
     Check(hints.Timer.Step.Id=="p.seat"&&hints.Text=="","call leads to fresh 90-second seat exploration");
     session.TryAddFlag(KZFlags.Seat);phase=7;break;
    case 7:
     Check(hints.Timer.Step.Id=="p.register"&&hints.Text=="","seat completion changes to hidden register step");
     session.TryAddFlag(KZFlags.RelicIdentified);session.TryAddFlag(KZFlags.EchoFinished);
     SceneManager.LoadScene(KZSceneNames.ChapterOne);phase=8;next+=2;break;
    case 8:
     hints=KZExplorationHints.Current;
     Check(hints&&hints.Timer.Step.Id=="c1.ritual"&&hints.Text=="","first chapter starts with 120-second free exploration");
     CheckSceneAudio();
     Check(!KZAudioFeedback.Current.IsPhoneRinging,"phone loop does not leak across scenes");
     Close();phase=9;break;
    case 9:
     if(KZHud.IsModal)return;
     session.TryAddFlag(KZFlags.Ritual);phase=10;break;
    case 10:
     Check(hints.Timer.Step.Id=="c1.photo"&&hints.Timer.Step.Delay==20&&hints.Text=="","brochure completion starts the 20-second photo step");
     session.TryAddFlag(KZFlags.Photo);session.TryAddFlag(KZChapter02Flags.Started);
     SceneManager.LoadScene(KZSceneNames.ChapterTwo);phase=11;next+=2;break;
    case 11:
     CheckSceneAudio();
     hints=KZExplorationHints.Current;Check(hints&&hints.Timer.Step.Id=="c2.key"&&hints.Text=="","second chapter uses the same delayed hint pipeline");
     Check(UnityEngine.Object.FindFirstObjectByType<KZChapter02Director>().hintLight==null||!UnityEngine.Object.FindFirstObjectByType<KZChapter02Director>().hintLight.enabled,"old automatic hint light remains off");
     SessionState.SetBool(Key+".Pass",true);EditorApplication.isPlaying=false;break;
   }
  }
  catch(Exception e){log.AppendLine("FAIL "+e);File.WriteAllText("Logs/ExplorationHints-Tests.txt",log.ToString());SessionState.SetBool(Key+".Pass",false);EditorApplication.isPlaying=false;}
 }
}
#endif
