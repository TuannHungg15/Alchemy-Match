using UnityEngine;

namespace AlchemyMatch.Game
{
    /// <summary>
    /// Tự động khởi tạo toàn bộ hệ thống Alchemy Match 50 Level khi vào Scene.
    /// </summary>
    public static class AlchemyBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (AlchemyGameUI.Instance != null) return;

            // Tối ưu độ mượt khung hình & cảm ứng di động (Android / Desktop)
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 0;
            Input.simulateMouseWithTouches = true;
            Input.multiTouchEnabled = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Application.isMobilePlatform)
            {
                Screen.orientation = ScreenOrientation.Portrait;
                Screen.autorotateToPortrait = true;
                Screen.autorotateToPortraitUpsideDown = false;
                Screen.autorotateToLandscapeLeft = false;
                Screen.autorotateToLandscapeRight = false;
            }

            DisableLegacyPrototypeObjects();

            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = new Color(0.06f, 0.05f, 0.11f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            AlchemyTheme theme = Resources.Load<AlchemyTheme>("AlchemyTheme");
            ProceduralSprites.EnsureInitialized(theme);
            LevelDatabase.LoadLevels();

            Font dynFont = Resources.Load<Font>("AlchemyVN");
            if (dynFont == null)
            {
                try
                {
                    dynFont = Font.CreateDynamicFontFromOSFont(new string[] { "Segoe UI Semibold", "Segoe UI", "Roboto", "Noto Sans", "Arial" }, 32);
                }
                catch { dynFont = null; }
            }
            if (dynFont == null) dynFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject host = new GameObject("AlchemyMatchSystem");
            Object.DontDestroyOnLoad(host);

            SoundController sound = host.AddComponent<SoundController>();
            sound.Setup(theme);

            GameObject boardGo = new GameObject("AlchemyBoardView");
            boardGo.transform.SetParent(host.transform, false);
            BoardView board = boardGo.AddComponent<BoardView>();
            board.Initialize(dynFont);

            AlchemyGameUI ui = host.AddComponent<AlchemyGameUI>();
            ui.Initialize(board, dynFont);

            string[] cliArgs = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < cliArgs.Length - 1; i++)
            {
                if (cliArgs[i] == "-smokeTestPng")
                {
                    int lvId = 0;
                    for (int j = 0; j < cliArgs.Length - 1; j++)
                        if (cliArgs[j] == "-smokeTestLevel") int.TryParse(cliArgs[j + 1], out lvId);
                    ui.StartCoroutine(SmokeCaptureRoutine(ui, lvId, cliArgs[i + 1]));
                    break;
                }
            }

#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool("AM_EditorPlaytestActive", false))
            {
                UnityEditor.SessionState.SetBool("AM_EditorPlaytestActive", false);
                string packJson = UnityEditor.SessionState.GetString("AM_EditorPlaytestPackJson", "");
                if (!string.IsNullOrEmpty(packJson))
                {
                    LevelDatabase.LoadLevelsFromJson(packJson, "Level Designer (Playtest)");
                }
                int targetId = UnityEditor.SessionState.GetInt("AM_EditorPlaytestLevelId", 1);
                bool showIntro = UnityEditor.SessionState.GetBool("AM_EditorPlaytestShowIntro", false);
                ui.StartLevel(targetId, showIntro);
            }
#endif
        }

        static void DisableLegacyPrototypeObjects()
        {
            foreach (GameManager gm in Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                gm.gameObject.SetActive(false);
            foreach (GridManager gr in Object.FindObjectsByType<GridManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                gr.gameObject.SetActive(false);
            foreach (UIManager ui in Object.FindObjectsByType<UIManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                Canvas c = ui.GetComponentInParent<Canvas>();
                if (c != null) c.gameObject.SetActive(false);
                else ui.gameObject.SetActive(false);
            }
            foreach (AudioManager am in Object.FindObjectsByType<AudioManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                am.gameObject.SetActive(false);
        }

        static System.Collections.IEnumerator SmokeCaptureRoutine(AlchemyGameUI ui, int levelId, string outPng)
        {
            yield return null;
            if (levelId > 0)
            {
                ui.StartLevel(levelId, false);
            }
            yield return new WaitForSeconds(0.45f);
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (tex != null)
            {
                byte[] png = tex.EncodeToPNG();
                Object.Destroy(tex);
                string dir = System.IO.Path.GetDirectoryName(outPng);
                if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
                    System.IO.Directory.CreateDirectory(dir);
                System.IO.File.WriteAllBytes(outPng, png);
            }
            Application.Quit();
        }
    }
}
