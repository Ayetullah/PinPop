using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using PinPop;
public static class HomeMotionEditorReview {
 public static void Run(){
  GameObject host=null,button=null;int checks=0;
  Action<bool,string> check=(value,message)=>{if(!value)throw new InvalidOperationException(message);checks++;};
  try{
   host=new GameObject("Home motion editor verification");var game=host.AddComponent<PinPopGame>();var motion=host.AddComponent<FestivalHomeMotion>();button=new GameObject("PLAY",typeof(RectTransform));var rect=button.GetComponent<RectTransform>();motion.Configure(game,null,rect);
   var update=typeof(FestivalHomeMotion).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);var disable=typeof(FestivalHomeMotion).GetMethod("OnDisable",BindingFlags.Instance|BindingFlags.NonPublic);
   check(rect.GetComponent<CanvasGroup>()!=null,"Configure must bind Play group before Update");
   for(int cycle=0;cycle<6;cycle++){
    var stale=rect.GetComponent<CanvasGroup>();UnityEngine.Object.DestroyImmediate(stale);
    check(stale==null&&!object.ReferenceEquals(stale,null),"Exercise Unity destroyed-object semantics inside Editor");
    update.Invoke(motion,null);
    check(rect.GetComponents<CanvasGroup>().Length==1,"Editor must recover exactly one group");
    check(!float.IsNaN(rect.GetComponent<CanvasGroup>().alpha),"Recovered group accepts animation writes");
   }
   UnityEngine.Object.DestroyImmediate(rect.GetComponent<CanvasGroup>());disable.Invoke(motion,null);checks++;
   UnityEngine.Object.DestroyImmediate(button);button=null;update.Invoke(motion,null);checks++;
   File.WriteAllText("/tmp/pinpop-home-recovery-editor.json","{\"complete\":true,\"passed\":"+checks+",\"failed\":0}");Debug.Log("HOME MOTION EDITOR VERIFICATION PASSED: "+checks);
  }finally{if(button)UnityEngine.Object.DestroyImmediate(button);if(host)UnityEngine.Object.DestroyImmediate(host);}
 }
}
