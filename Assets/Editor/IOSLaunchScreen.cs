using System.IO;
using System.Globalization;
using PinPop;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
using UnityEngine;

public static class IOSLaunchScreen {
 const string LaunchName="PinPopFestivalOpening";
 const string FramePath="Assets/Editor/PinPopStartupFrame.png";
 [PostProcessBuild(90)] public static void Apply(BuildTarget target,string output){if(target!=BuildTarget.iOS)return;
  string catalog=Path.Combine(output,"Unity-iPhone/Images.xcassets");
  byte[] frame=File.ReadAllBytes(FramePath);
  AddImage(catalog,LaunchName,frame);
  const string name=LaunchName+".storyboard";File.WriteAllText(Path.Combine(output,name),Storyboard(frame));
  var project=new PBXProject();string pbx=PBXProject.GetPBXProjectPath(output);project.ReadFromFile(pbx);
  string obsolete=project.FindFileGuidByProjectPath("PinPopLaunch.storyboard");if(!string.IsNullOrEmpty(obsolete))project.RemoveFile(obsolete);
  string prior=project.FindFileGuidByProjectPath("PinPopStartup.storyboard");if(!string.IsNullOrEmpty(prior))project.RemoveFile(prior);
  string guid=project.FindFileGuidByProjectPath(name);if(string.IsNullOrEmpty(guid)){guid=project.AddFile(name,name,PBXSourceTree.Source);project.AddFileToBuild(project.GetUnityMainTargetGuid(),guid);}project.WriteToFile(pbx);
  var plist=new PlistDocument();string info=Path.Combine(output,"Info.plist");plist.ReadFromFile(info);
  foreach(string suffix in new[]{"","~ipad","~iphone","~ipod"})plist.root.SetString("UILaunchStoryboardName"+suffix,LaunchName);
  plist.WriteToFile(info);
 }
 public static void ValidateReference(){string xml=Storyboard(File.ReadAllBytes(FramePath));var document=new System.Xml.XmlDocument();document.LoadXml(xml);if(document.SelectNodes("//imageView[@image='"+LaunchName+"' and @contentMode='scaleToFill']").Count!=1||document.SelectNodes("//constraints/constraint").Count!=4)throw new System.Exception("The iOS launch frame must match the Unity startup layout");File.WriteAllText("/tmp/pinpop-reference-launch.storyboard",xml);}
 public static void ValidateExport(string output,PlistElementDict info){
  foreach(string suffix in new[]{"","~ipad","~iphone","~ipod"})
   if(!info.values.TryGetValue("UILaunchStoryboardName"+suffix,out var name)||name.AsString()!=LaunchName)
    throw new System.InvalidOperationException("The iOS startup storyboard is missing from the exported app settings.");
  if(!File.Exists(Path.Combine(output,LaunchName+".storyboard")))
   throw new System.InvalidOperationException("The iOS startup storyboard was not generated.");
 }
 static void AddImage(string root,string name,byte[] bytes){string path=Path.Combine(root,name+".imageset");Directory.CreateDirectory(path);File.WriteAllBytes(Path.Combine(path,name+".png"),bytes);File.WriteAllText(Path.Combine(path,"Contents.json"),"{\"images\":[{\"filename\":\""+name+".png\",\"idiom\":\"universal\"}],\"info\":{\"author\":\"xcode\",\"version\":1}}");}
 static string Storyboard(byte[] frame){
  int width=ReadPngDimension(frame,16);
  int height=ReadPngDimension(frame,20);
  return @"<?xml version=""1.0"" encoding=""UTF-8""?>
<document type=""com.apple.InterfaceBuilder3.CocoaTouch.Storyboard.XIB"" version=""3.0"" toolsVersion=""23727"" targetRuntime=""iOS.CocoaTouch"" propertyAccessControl=""none"" useAutolayout=""YES"" launchScreen=""YES"" useTraitCollections=""YES"" useSafeAreas=""YES"" colorMatched=""YES"" initialViewController=""launch-vc"">
<device id=""retina6_1"" orientation=""portrait"" appearance=""light""/><dependencies><plugIn identifier=""com.apple.InterfaceBuilder.IBCocoaTouchPlugin"" version=""23721""/></dependencies>
<scenes><scene sceneID=""launch-scene""><objects><viewController id=""launch-vc"" sceneMemberID=""viewController""><view key=""view"" contentMode=""scaleToFill"" id=""launch-view""><rect key=""frame"" x=""0"" y=""0"" width=""390"" height=""844""/><autoresizingMask key=""autoresizingMask"" widthSizable=""YES"" heightSizable=""YES""/><subviews>
"+Picture("launch-art",LaunchName,"scaleToFill")+@"
</subviews><viewLayoutGuide key=""safeArea"" id=""launch-safe""/>"+Background()+@"<constraints>
"+Fill("launch-art")+@"
</constraints></view></viewController><placeholder placeholderIdentifier=""IBFirstResponder"" id=""launch-responder"" sceneMemberID=""firstResponder""/></objects></scene></scenes><resources><image name="""+LaunchName+@""" width="""+width+@""" height="""+height+@"""/></resources></document>";}
 static int ReadPngDimension(byte[] png,int offset)=>(png[offset]<<24)|(png[offset+1]<<16)|(png[offset+2]<<8)|png[offset+3];
 static string Number(float value)=>value.ToString("0.########",CultureInfo.InvariantCulture);
 static string Background(){
  var tint=Art.Hex(PinPopSplash.LaunchBackgroundHex);
  return "<color key=\"backgroundColor\" red=\""+Number(tint.r)+"\" green=\""+Number(tint.g)+"\" blue=\""+Number(tint.b)+"\" alpha=\"1\" colorSpace=\"custom\" customColorSpace=\"sRGB\"/>";
 }
 static string Picture(string id,string image,string mode)=>"<imageView clipsSubviews=\"YES\" userInteractionEnabled=\"NO\" contentMode=\""+mode+"\" image=\""+image+"\" translatesAutoresizingMaskIntoConstraints=\"NO\" id=\""+id+"\"><rect key=\"frame\" x=\"0\" y=\"0\" width=\"390\" height=\"844\"/></imageView>";
 static string Fill(string id)=>"<constraint firstItem=\""+id+"\" firstAttribute=\"top\" secondItem=\"launch-view\" secondAttribute=\"top\" id=\""+id+"-top\"/><constraint firstItem=\""+id+"\" firstAttribute=\"bottom\" secondItem=\"launch-view\" secondAttribute=\"bottom\" id=\""+id+"-bottom\"/><constraint firstItem=\""+id+"\" firstAttribute=\"leading\" secondItem=\"launch-view\" secondAttribute=\"leading\" id=\""+id+"-left\"/><constraint firstItem=\""+id+"\" firstAttribute=\"trailing\" secondItem=\"launch-view\" secondAttribute=\"trailing\" id=\""+id+"-right\"/>";
}
