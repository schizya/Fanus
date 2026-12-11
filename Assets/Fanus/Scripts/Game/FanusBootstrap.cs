using UnityEngine;

namespace Fanus.Game
{
    /// <summary>
    /// Starts the prototype in any scene when you press Play: builds the tank, the fish and the camera in code.
    /// Add a FanusNoAutoBoot component to a scene that should not start Fanus (menus, tests).
    /// </summary>
    public static class FanusBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<FanusGame>() != null) return;
            if (Object.FindAnyObjectByType<FanusNoAutoBoot>() != null) return;

            Application.targetFrameRate = 60;

            // Landscape only.
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;

            // The tank brings its own lights.
            foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                l.gameObject.SetActive(false);

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = 50f;
            cam.fieldOfView = 50f;

            var game = new GameObject("Fanus").AddComponent<FanusGame>();
            game.Setup(cam);
        }
    }

    /// <summary>Marker: scenes containing this component do not auto-start the Fanus prototype.</summary>
    public class FanusNoAutoBoot : MonoBehaviour
    {
    }
}
