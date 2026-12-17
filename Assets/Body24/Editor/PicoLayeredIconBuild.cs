using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.XR.Management;

namespace Body24.Editor
{
    /// <summary>Persists CLI-generated PICO launcher resources across Unity's regenerated Gradle exports.</summary>
    public sealed class PicoLayeredIconBuild : IPostGenerateGradleAndroidProject
    {
        public const string ResourcesPath="Assets/Body24/Pico/LauncherIconResources";
        public int callbackOrder=>10000;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var xr=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if(!xr || !xr.Manager || !xr.Manager.activeLoaders.Any(loader=>loader && loader.GetType().Name=="PXR_Loader"))return;
            string launcher=Path.Combine(Directory.GetParent(path).FullName,"launcher","src","main");
            string manifest=Path.Combine(launcher,"AndroidManifest.xml");
            if(!File.Exists(manifest))throw new BuildFailedException("PICO layered icon: Unity launcher manifest was not generated.");
            for(int i=0;i<3;i++)foreach(string kind in new[]{"layer","sdf"})
                if(!File.Exists(Path.Combine(ResourcesPath,"drawable","icon_3d_"+kind+"_"+i+".png")))
                    throw new BuildFailedException("PICO layered icon: missing CLI-generated layer or SDF resource.");
            foreach(string source in Directory.GetFiles(ResourcesPath,"*",SearchOption.AllDirectories))
            {
                if(source.EndsWith(".meta",StringComparison.OrdinalIgnoreCase))continue;
                string relative=source.Substring(ResourcesPath.Length).TrimStart(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
                string destination=Path.Combine(launcher,"res",relative);Directory.CreateDirectory(Path.GetDirectoryName(destination));File.Copy(source,destination,true);
            }
            var document=XDocument.Load(manifest);XNamespace android="http://schemas.android.com/apk/res/android";
            var application=document.Root.Element("application");
            if(application==null)throw new BuildFailedException("PICO layered icon: missing application element.");
            application.SetAttributeValue(android+"icon","@mipmap/ic_spatial_launcher");
            application.SetAttributeValue(android+"roundIcon","@mipmap/ic_spatial_launcher");
            Metadata(application,android,"icon.3d.list","@array/icon_3d_list");
            Metadata(application,android,"icon.sdf.list","@array/icon_sdf_list");
            document.Save(manifest);
        }
        static void Metadata(XElement application,XNamespace android,string name,string resource)
        {
            var entries=application.Elements("meta-data").Where(node=>(string)node.Attribute(android+"name")==name).ToArray();
            var item=entries.FirstOrDefault();if(item==null){item=new XElement("meta-data");application.Add(item);}
            foreach(var duplicate in entries.Skip(1))duplicate.Remove();
            item.SetAttributeValue(android+"name",name);item.SetAttributeValue(android+"resource",resource);item.Attribute(android+"value")?.Remove();
        }
    }
}
