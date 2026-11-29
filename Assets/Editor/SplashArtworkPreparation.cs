using System.IO;
using UnityEditor;
using UnityEngine;
public static class SplashArtworkPreparation {
 [InitializeOnLoadMethod]static void Install(){EditorApplication.delayCall+=()=>{if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Assets/Resources/StartupReference/opening-end.png"))Prepare();};}
 public static void Prepare(){
  foreach(string path in new[]{"Assets/Resources/StartupReference/opening-start.png","Assets/Resources/StartupReference/opening-end.png","Assets/Resources/StartupReference/transition-ball.png","Assets/Resources/StartupReference/logo-p.png","Assets/Resources/StartupReference/logo-npop.png","Assets/Resources/StartupReference/pin.png","Assets/Resources/StartupReference/subtitle-en.png","Assets/Resources/StartupReference/transition-table.png"}){
   AssetDatabase.ImportAsset(path);var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)continue;
   if(importer.textureType==TextureImporterType.Sprite&&!importer.mipmapEnabled&&importer.textureCompression==TextureImporterCompression.Uncompressed&&importer.maxTextureSize==2048)continue;
   importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  }
  SplashScenePreviewSetup.Bake();
 }
}
