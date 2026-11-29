using UnityEngine;
namespace PinPop {
 public static class PinPopHaptics {
#if UNITY_IOS && !UNITY_EDITOR
  [System.Runtime.InteropServices.DllImport("__Internal")]static extern void PinPopImpactHaptic(int strong);
#endif
  public static void Pulse(bool strong){
#if UNITY_IOS && !UNITY_EDITOR
   PinPopImpactHaptic(strong?1:0);
#elif UNITY_ANDROID && !UNITY_EDITOR
   Handheld.Vibrate();
#endif
  }
 }
}
