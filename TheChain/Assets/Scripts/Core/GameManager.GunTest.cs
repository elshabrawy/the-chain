using System.IO;
using UnityEngine;

namespace TheChain
{
    // Pictures of every gun, on show and in the hand (desktop builds): TheChain.exe -gun-test <dir>
    public partial class GameManager
    {
        System.Collections.IEnumerator GunTest(string dir)
        {
            Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(0.5f);
            view = View.Explore; fade = 0; sway.enabled = false;
            backdrop.gameObject.SetActive(false);
            var stage = new GameObject("Stage").transform;
            Build.Prim(PrimitiveType.Cube, stage, new Vector3(0, -0.1f, 0), new Vector3(12, 0.2f, 12), Look.Stone(new Color(0.45f, 0.42f, 0.4f), 3));
            Build.Prim(PrimitiveType.Cube, stage, new Vector3(0, 2, 3), new Vector3(12, 4, 0.3f), Look.Stone(new Color(0.62f, 0.58f, 0.52f), 2));
            Look.Torch(stage, new Vector3(-2, 2.3f, 2.7f)); Look.Torch(stage, new Vector3(2, 2.3f, 2.7f));
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.position = new Vector3(0.6f, 2.3f, -2.6f); lamp.range = 7; lamp.intensity = 1.3f; lamp.color = new Color(1f, 0.82f, 0.6f);
            cam.nearClipPlane = 0.05f;
            System.Collections.IEnumerator Snap(string name)
            {
                yield return null;
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"), ShotScale);
                yield return null; yield return null;
            }
            for (int i = 0; i < Gun.All.Length; i++)
            {
                var g = Gun.All[i];
                var sw = System.Diagnostics.Stopwatch.StartNew();
                Gun.Prepare(i);
                Debug.Log("[TEST] " + (sw.ElapsedMilliseconds < 4000 ? "PASS " : "FAIL ") + g.name + " made in " + sw.ElapsedMilliseconds + " ms");
                var show = Gun.Create(stage, i, false).transform;
                show.position = new Vector3(0, 1.3f, 0); show.eulerAngles = new Vector3(0, 90, 0);
                bool good = true;
                foreach (var mf in show.GetComponentsInChildren<MeshFilter>())
                    foreach (var v in mf.sharedMesh.vertices) if (float.IsNaN(v.sqrMagnitude) || v.sqrMagnitude > 2) good = false;
                Debug.Log("[TEST] " + (good ? "PASS " : "FAIL ") + g.name + " is whole");
                float back = g.fore != null && i != 5 ? -0.35f : -0.1f, mid = (g.muzzle.z + back) / 2, len = g.muzzle.z - back;
                cam.fieldOfView = 40; cam.transform.position = new Vector3(mid, 1.36f, -len * 0.95f - 0.05f); cam.transform.LookAt(new Vector3(mid, 1.3f, 0));
                yield return Snap(i + "_1_side");
                cam.transform.position = new Vector3(0.12f, 1.45f, -0.32f); cam.transform.LookAt(new Vector3(0.02f, 1.32f, 0));
                yield return Snap(i + "_2_close");
                Destroy(show.gameObject);
                var hold = new GameObject("Hold").transform; hold.SetParent(cam.transform, false);
                var held = Gun.Create(hold, i, true);
                cam.fieldOfView = 62; cam.transform.position = new Vector3(0, 1.6f, -2.5f); cam.transform.eulerAngles = new Vector3(14, 0, 0);
                var aim = new Vector3(0, 1.4f, 2.5f);
                held.Hold(aim, 99, 1, 0, 0, 0); yield return Snap(i + "_3_held");
                held.Fired(); held.Hold(aim, 0.02f, 1, 0, 0, 0); held.Flash(); held.Hold(aim, 0.03f, 1, 0, 0, 0);
                yield return Snap(i + "_4_fire"); yield return new WaitForSeconds(0.15f);
                held.Hold(aim, g.wait * 0.55f, 1, 0, 0, 0); yield return Snap(i + "_5_load");
                Destroy(hold.gameObject);
            }
            Gun.CreateBox(stage, new Vector3(0, 1.3f, 0)).transform.eulerAngles = new Vector3(0, 25, 0);
            cam.fieldOfView = 40; cam.transform.position = new Vector3(0, 1.62f, -0.45f); cam.transform.LookAt(new Vector3(0, 1.34f, 0));
            yield return Snap("6_box");
            Debug.Log("[TEST] done");
            Application.Quit();
        }
    }
}
