using System.Runtime.InteropServices;
using UnityEngine;

namespace TheChain
{
    // Opens the phone's share sheet with a picture and a line of text.
    public static class Share
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void _ChainShare(string path, string text);
#endif

        public static void Image(byte[] png, string text, string title)
        {
            string path = System.IO.Path.Combine(Application.temporaryCachePath, "the_chain_share.png");
            System.IO.File.WriteAllBytes(path, png);
#if UNITY_IOS && !UNITY_EDITOR
            _ChainShare(path, text);
#elif UNITY_ANDROID && !UNITY_EDITOR
            Android(png, text, title);
#else
            // desktop: keep the picture next to the save data
            string keep = System.IO.Path.Combine(Application.persistentDataPath, "share_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
            System.IO.File.Copy(path, keep, true);
            Debug.Log("[SHARE] " + keep + " | " + text);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static void Android(byte[] png, string text, string title)
        {
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var act = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                {
                    AndroidJavaObject uri = null;
                    int sdk = new AndroidJavaClass("android.os.Build$VERSION").GetStatic<int>("SDK_INT");
                    if (sdk >= 29)
                    {
                        // Put the picture in Pictures/The Chain so any app can read it (no permission needed on Android 10+).
                        var resolver = act.Call<AndroidJavaObject>("getContentResolver");
                        var values = new AndroidJavaObject("android.content.ContentValues");
                        values.Call("put", "_display_name", "the_chain_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
                        values.Call("put", "mime_type", "image/png");
                        values.Call("put", "relative_path", "Pictures/The Chain");
                        var images = new AndroidJavaClass("android.provider.MediaStore$Images$Media").GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
                        uri = resolver.Call<AndroidJavaObject>("insert", images, values);
                        if (uri != null)
                        {
                            var bytes = new sbyte[png.Length];
                            System.Buffer.BlockCopy(png, 0, bytes, 0, png.Length);
                            using (var os = resolver.Call<AndroidJavaObject>("openOutputStream", uri)) { os.Call("write", bytes); os.Call("close"); }
                        }
                    }
                    if (uri != null)
                    {
                        intent.Call<AndroidJavaObject>("setType", "image/png");
                        intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri);
                        intent.Call<AndroidJavaObject>("addFlags", 1); // FLAG_GRANT_READ_URI_PERMISSION
                    }
                    else intent.Call<AndroidJavaObject>("setType", "text/plain");
                    intent.Call<AndroidJavaObject>("putExtra", "android.intent.extra.TEXT", text);
                    using (var chooser = new AndroidJavaClass("android.content.Intent").CallStatic<AndroidJavaObject>("createChooser", intent, title))
                        act.Call("startActivity", chooser);
                }
            }
            catch (System.Exception e) { Debug.LogWarning("Share failed: " + e.Message); }
        }
#endif
    }
}
