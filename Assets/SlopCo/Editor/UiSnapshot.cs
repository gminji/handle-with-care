using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlopCo.EditorTools
{
    /// <summary>
    /// Renders one screen-space-overlay canvas of the open scene to a PNG in edit mode, for checking
    /// layout without entering Play mode. Objects named in <c>activate</c> are switched on only for the
    /// capture, and every change is undone afterwards, so the scene is not modified.
    /// </summary>
    public static class UiSnapshot
    {
        public static string Capture(string canvasName, string outPath, string[] activate = null, int width = 1920, int height = 1080)
        {
            GameObject root = null;
            foreach (GameObject go in SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name == canvasName) root = go;
            if (root == null) return "no canvas " + canvasName;

            var restoreActive = new List<(GameObject go, bool was)>();
            bool rootWas = root.activeSelf;
            root.SetActive(true);
            if (activate != null)
            {
                foreach (string path in activate)
                {
                    Transform t = root.transform.Find(path);
                    if (t == null) continue;
                    for (Transform cur = t; cur != null && cur != root.transform; cur = cur.parent)
                    {
                        restoreActive.Add((cur.gameObject, cur.gameObject.activeSelf));
                        cur.gameObject.SetActive(true);
                    }
                }
            }

            var canvas = root.GetComponent<Canvas>();
            RenderMode mode = canvas.renderMode;
            Camera prevCam = canvas.worldCamera;
            float prevPlane = canvas.planeDistance;

            var camGo = new GameObject("UiSnapshotCamera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.18f, 0.2f, 0.24f, 1f);
            cam.cullingMask = 1 << root.layer;
            cam.orthographic = true;
            var rt = new RenderTexture(width, height, 24);
            cam.targetTexture = rt;

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            Canvas.ForceUpdateCanvases();
            foreach (var icon in root.GetComponentsInChildren<SlopCo.UI.TextIcon>(true)) icon.Layout();
            Canvas.ForceUpdateCanvases();
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());

            canvas.renderMode = mode;
            canvas.worldCamera = prevCam;
            canvas.planeDistance = prevPlane;
            for (int i = restoreActive.Count - 1; i >= 0; i--) restoreActive[i].go.SetActive(restoreActive[i].was);
            root.SetActive(rootWas);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(camGo);
            rt.Release();
            Object.DestroyImmediate(rt);
            return outPath;
        }
    }
}
