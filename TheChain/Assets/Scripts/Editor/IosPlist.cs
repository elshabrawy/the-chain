#if UNITY_IOS
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace TheChain.EditorTools
{
    // "Save Image" in the share sheet writes to Photos: iOS needs a reason string for that, or the app closes.
    public static class IosPlist
    {
        [PostProcessBuild(100)]
        public static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var plistPath = System.IO.Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(plistPath);
            plist.root.SetString("NSPhotoLibraryAddUsageDescription", "Save your result picture from The Chain to Photos.");
            plist.WriteToFile(plistPath);
        }
    }
}
#endif
