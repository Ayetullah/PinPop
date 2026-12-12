using System.Collections.Generic;
using UnityEngine;
namespace PinPop {
 public static class PinPopLayouts {
  public struct Pin {public Vector3 Position;public int Color;}
  public static int ColorCount(int level)=>Mathf.Min(PinPopPalette.Count,3+Mathf.Max(0,level)/2);
  public static int ColorOffset(int level)=>level<12?0:(level/2)%PinPopPalette.Count;
  public static int QueueColor(int level,int index)=>(index+ColorOffset(level))%ColorCount(level);
  internal static int FullTargetCount(int level)=>level==0?12:level==1?18:ColorCount(level)*6;
  public static int TargetCount(int level){
   var catalog=LevelLayoutCatalog.Current;
   return FullTargetCount(level)-(catalog.UsesOpenLanes(level)||catalog.UsesStaggeredLanes(level)?12:0);
  }
  public static List<Pin> Build(int level){
   level=Mathf.Max(0,level);var result=new List<Pin>();int colors=ColorCount(level),frontCount=0;
   var catalog=LevelLayoutCatalog.Current;
   bool openLanes=catalog.UsesOpenLanes(level),staggeredLanes=catalog.UsesStaggeredLanes(level);
   for(int group=0;group<colors;group++){
    int count=level==0?(group==0?6:3):staggeredLanes&&group<4?3:6;
    for(int i=0;i<count;i++){
     int row=staggeredLanes&&group<4?i:i/2,col=i%2;float x,z;int color=group;
     // Open a central route through each band by removing whole three-pin lanes.
     if(openLanes&&col==1&&(group%4==1||group%4==2))continue;
     if(level<2){x=(group-1)*2.45f+(col-.5f)*.68f+(row%2)*.12f;if(count==3&&i==2)x=(group-1)*2.45f;z=-.2f+row*.88f+(level==1?group*.28f:0);}
     else {int band=group/4,columns=Mathf.Min(4,colors-band*4);float center=(group%4-(columns-1)*.5f)*1.96f;x=center+(col-.5f)*.68f+(row%2)*.10f;z=(colors<=4?-.2f:band==0?-1.8f:1.3f)+row*.84f;
      if(openLanes)x=center+(col-.5f)*.86f;
      if(level%2==1&&(openLanes?col==1:i>=3))color=(group+1)%colors;
     }
     if(level>=20){int stage=(level-20)/5,pattern=(level-20)%catalog.patterns.Length;float center=(group%4-1.5f)*1.92f,gap=openLanes?.86f:.66f+stage*.025f;int band=group/4;x=center+(col-.5f)*gap;z=(band==0?-2.15f:1.15f)+row*(.78f+stage*.035f);
      catalog.patterns[pattern].Apply(row,col,group,band,center,gap,ref x,ref z);
      if(staggeredLanes){
       // Rear triples sit in an open gap or continue the same color as the front lane.
       int lane=group%4*2+(band==0?0:col);
       x=(lane-3.5f)*.92f;
       color=band==1&&col==0?group-4:group;
      }
     }
     color=(color+ColorOffset(level))%colors;result.Add(new Pin{Position=new Vector3(x,.02f,z),Color=color});
    }
    if(group==3)frontCount=result.Count;
   }
   // Fit both three-row bands into the marked deck while keeping a full pin clearance between them.
   if(colors>4){float frontMax=float.MinValue,backMin=float.MaxValue;for(int i=0;i<result.Count;i++){if(i<frontCount)frontMax=Mathf.Max(frontMax,result[i].Position.z);else backMin=Mathf.Min(backMin,result[i].Position.z);}float shift=frontMax+.86f-backMin;for(int i=frontCount;i<result.Count;i++){var pin=result[i];pin.Position.z+=shift;result[i]=pin;}}
   float min=float.MaxValue,max=float.MinValue;foreach(var pin in result){min=Mathf.Min(min,pin.Position.z);max=Mathf.Max(max,pin.Position.z);}
   float scale=Mathf.Min(1,(BowlingLane.PinDeckBack-BowlingLane.PinDeckFront)/Mathf.Max(.001f,max-min));
   for(int i=0;i<result.Count;i++){var pin=result[i];pin.Position.z=BowlingLane.PinDeckFront+(pin.Position.z-min)*scale;result[i]=pin;}
   return result;
  }
 }
}
