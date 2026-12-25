using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BookCurlSample
{
    /// <summary>Self-contained sample controller. Attach to an empty GameObject and enter Play mode.</summary>
    [DisallowMultipleComponent]
    public sealed class BookCurlController : MonoBehaviour
    {
        [Header("Book geometry")]
        [SerializeField, Min(0.25f)] private float pageWidth = 2f;
        [SerializeField, Range(0.8f, 1.6f)] private float pageHeightRatio = 1.28f;
        [SerializeField, Range(8, 70)] private int columns = 36;
        [SerializeField, Range(8, 70)] private int rows = 44;
        [Header("Sample behavior")]
        [SerializeField, Min(0)] private int initialSpread = 1;
        [SerializeField, Range(0.15f, 1.5f)] private float turnDuration = 0.68f;
        [SerializeField, Range(-0.3f, 0.4f)] private float commitThreshold = 0.12f;
        [SerializeField, Range(0f, 65f)] private float viewingAngle = 30f;
        [SerializeField] private bool showMesh = false;
        [SerializeField] private bool showCornerHandle = true;
        [Header("Optional: replace sample pages (even number, in reading order)")]
        [SerializeField] private Texture2D[] customPages;

        private enum Motion { Idle, Dragging, Settling }
        private Motion motion;
        private BookPageMesh leftPage, rightPage, turningPage;
        private Texture2D[] pages;
        private Camera bookCamera;
        private Shader paperShader;
        private readonly List<Material> ownedMaterials = new List<Material>();
        private readonly List<Texture2D> ownedGuiTextures = new List<Texture2D>();
        private int spread, side = 1, pointerId = int.MinValue;
        private float cornerV, targetU = 1f, targetV, settleU, settleV, settleElapsed, startU, startV;
        private bool settleCommit;
        private Vector3 dragStart;
        private int lastWidth = -1, lastHeight = -1;
        private float lastAngle = -1f;
        private GUIStyle buttonStyle, indicatorStyle, labelStyle, hintStyle, toggleStyle;
        private Texture2D handleTexture, buttonNormal, buttonHover, buttonPressed;
        private const float PanelLogicalHeight = 126f;
        private const int MousePointer = -1;
        private float TopHeight => pageWidth * 0.028f;
        private float UnderHeight => TopHeight - pageWidth * 0.0045f;
        private int SpreadCount => pages == null ? 0 : pages.Length / 2;
        private int PreferredSide => spread < SpreadCount - 1 ? 1 : -1;
        private bool CanNext => spread < SpreadCount - 1;
        private bool CanPrevious => spread > 0;
        private float UiScale => Mathf.Clamp(Mathf.Min(Screen.width / 900f, Screen.height / 520f), 0.5f, 1.6f);
        private float PanelPixels => PanelLogicalHeight * UiScale;
        public int CurrentLeftPage => spread * 2 + 1;
        public int CurrentRightPage => spread * 2 + 2;
        public bool IsTurning => motion != Motion.Idle;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            // IMGUI needs touch-to-mouse simulation for its controls; mesh input itself prioritizes real touches.
            Input.simulateMouseWithTouches = true;
            pageWidth = Mathf.Max(0.25f, pageWidth);
            pageHeightRatio = Mathf.Clamp(pageHeightRatio, 0.8f, 1.6f);
            columns = Mathf.Clamp(columns, 8, 70); rows = Mathf.Clamp(rows, 8, 70);
            paperShader = Resources.Load<Shader>("BookCurlPaper");
            if (paperShader == null) paperShader = Shader.Find("BookCurlSample/Paper");
            if (paperShader == null)
            {
                Debug.LogError("BookCurlPaper.shader was not found. Restore Assets/Resources/BookCurlPaper.shader.");
                enabled = false; return;
            }
            LoadPages();
            spread = Mathf.Clamp(initialSpread, 0, SpreadCount - 1);
            cornerV = pageHeightRatio; targetV = cornerV;
            CreateCamera();
            CreateBookBody();
            // Flat leaves need only two triangles; the turning leaf has a dense real mesh.
            leftPage = new BookPageMesh("Left visible leaf", transform, paperShader, 1, 1, pageWidth, pageHeightRatio);
            rightPage = new BookPageMesh("Right visible leaf", transform, paperShader, 1, 1, pageWidth, pageHeightRatio);
            turningPage = new BookPageMesh("Deformable turning leaf", transform, paperShader, columns, rows, pageWidth, pageHeightRatio);
            ShowRestingSpread();
            UpdateCamera(true);
        }

        private void LoadPages()
        {
            if (customPages != null && customPages.Length >= 2)
            {
                int n = customPages.Length - customPages.Length % 2;
                if (n != customPages.Length) Debug.LogWarning("The final unmatched custom page was omitted. Supply an even number of pages.");
                pages = new Texture2D[n];
                for (int i = 0; i < n; i++) pages[i] = customPages[i] != null ? customPages[i] : Texture2D.whiteTexture;
                return;
            }
            pages = new Texture2D[12];
            for (int i = 0; i < pages.Length; i++)
            {
                var t = Resources.Load<Texture2D>("Pages/Page" + (i + 1).ToString("D2"));
                if (t == null) Debug.LogWarning("Missing sample page texture " + (i + 1) + ".");
                pages[i] = t != null ? t : Texture2D.whiteTexture;
            }
        }

        private void CreateCamera()
        {
            var go = new GameObject("Book viewing camera"); go.transform.SetParent(transform, false);
            bookCamera = go.AddComponent<Camera>();
            bookCamera.orthographic = true; bookCamera.orthographicSize = pageWidth;
            bookCamera.clearFlags = CameraClearFlags.SolidColor;
            bookCamera.backgroundColor = new Color(0.24f, 0.215f, 0.185f, 1f);
            bookCamera.nearClipPlane = 0.03f; bookCamera.farClipPlane = 100f;
            bookCamera.depth = 0;
            bookCamera.allowHDR = false; bookCamera.allowMSAA = true;
            go.tag = "MainCamera";
        }

        private Material SolidMaterial(string name, Color color, float shade = 0.2f)
        {
            var m = new Material(paperShader) { name = name };
            m.mainTexture = Texture2D.whiteTexture;
            m.SetColor("_Tint", color); m.SetFloat("_ShowGrid", 0); m.SetFloat("_ShadeStrength", shade);
            ownedMaterials.Add(m); return m;
        }

        private void Box(string name, Vector3 center, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(transform, false);
            go.transform.localPosition = center; go.transform.localScale = size;
            var collider = go.GetComponent<Collider>(); if (collider != null) Destroy(collider);
            var renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }

        private void CreateBookBody()
        {
            float w = pageWidth, height = pageHeightRatio * w;
            var cover = SolidMaterial("Brown book cover", new Color(0.28f, 0.16f, 0.095f));
            var coverEdge = SolidMaterial("Cover edge", new Color(0.48f, 0.31f, 0.17f));
            var edgeA = SolidMaterial("Paper edge A", new Color(0.81f, 0.73f, 0.60f));
            var edgeB = SolidMaterial("Paper edge B", new Color(0.93f, 0.85f, 0.70f));
            var binding = SolidMaterial("Binding crease", new Color(0.48f, 0.36f, 0.23f));
            for (int s = -1; s <= 1; s += 2)
            {
                Box("Cover " + s, new Vector3(s * w * 0.51f, -w * 0.034f, 0), new Vector3(w * 1.075f, w * 0.034f, height + w * 0.09f), cover);
                Box("Cover rim " + s, new Vector3(s * w * 0.505f, -w * 0.012f, 0), new Vector3(w * 1.045f, w * 0.009f, height + w * 0.056f), coverEdge);
                for (int i = 0; i < 5; i++)
                    Box("Page block " + s + " layer " + i, new Vector3(s * w * 0.5f, w * (0.000f + i * 0.0048f), 0), new Vector3(w * 1.002f, w * 0.0046f, height + w * 0.003f), i % 2 == 0 ? edgeA : edgeB);
            }
            // Very thin binding line on top of the stationary joint; it has no role in deformation.
            Box("Bound spine", new Vector3(0, TopHeight - w * 0.0006f, 0), new Vector3(w * 0.004f, w * 0.0012f, height), binding);
        }

        private void ShowRestingSpread()
        {
            motion = Motion.Idle; pointerId = int.MinValue;
            side = PreferredSide; cornerV = pageHeightRatio; targetU = 1f; targetV = cornerV;
            turningPage.Object.SetActive(false);
            leftPage.SetTextures(pages[spread * 2], null);
            rightPage.SetTextures(pages[spread * 2 + 1], null);
            leftPage.ApplyFlat(-1, TopHeight); rightPage.ApplyFlat(1, TopHeight);
            ApplyGridVisibility();
        }

        private void ApplyGridVisibility()
        {
            bool idle = motion == Motion.Idle;
            leftPage.SetGrid(showMesh && idle && CanPrevious && PreferredSide < 0, columns, rows);
            rightPage.SetGrid(showMesh && idle && CanNext && PreferredSide > 0, columns, rows);
            turningPage.SetGrid(showMesh && !idle, columns, rows);
        }

        public void SetMeshVisible(bool value)
        {
            showMesh = value; if (leftPage != null) ApplyGridVisibility();
        }

        public void SetViewingAngle(float degrees)
        {
            viewingAngle = Mathf.Clamp(degrees, 0, 65); if (bookCamera != null) UpdateCamera(true);
        }

        private bool BeginTurn(int turnSide, float vCorner)
        {
            if (motion != Motion.Idle || (turnSide > 0 ? !CanNext : !CanPrevious)) return false;
            side = turnSide; cornerV = vCorner <= pageHeightRatio * 0.5f ? 0f : pageHeightRatio;
            targetU = 1f; targetV = cornerV;
            motion = Motion.Dragging;
            int leftIndex = spread * 2, rightIndex = leftIndex + 1;
            if (side > 0)
            {
                // Current right recto becomes the next left verso; the next right leaf is revealed below.
                rightPage.SetTextures(pages[rightIndex + 2], null);
                rightPage.ApplyFlat(1, UnderHeight);
                turningPage.SetTextures(pages[rightIndex], pages[rightIndex + 1]);
            }
            else
            {
                leftPage.SetTextures(pages[leftIndex - 2], null);
                leftPage.ApplyFlat(-1, UnderHeight);
                turningPage.SetTextures(pages[leftIndex], pages[leftIndex - 1]);
            }
            turningPage.ApplyFlat(side, TopHeight);
            turningPage.Object.SetActive(true);
            ApplyGridVisibility();
            return true;
        }

        private CurlGeometry.Parameters CurrentCurl()
        {
            return CurlGeometry.Calculate(pageHeightRatio, cornerV, targetU, targetV);
        }

        private void UpdateCurlMesh()
        {
            turningPage.Apply(side, TopHeight, CurrentCurl());
        }

        public void TurnNext()
        {
            if (BeginTurn(1, pageHeightRatio)) StartSettlement(true);
        }
        public void TurnPrevious()
        {
            if (BeginTurn(-1, pageHeightRatio)) StartSettlement(true);
        }

        private void StartSettlement(bool commit)
        {
            if (motion != Motion.Dragging) return;
            if (!commit && targetU >= 0.9999f) { ShowRestingSpread(); return; }
            settleCommit = commit; startU = targetU; startV = targetV;
            settleU = commit ? -1f : 1f; settleV = cornerV;
            settleElapsed = 0f; pointerId = int.MinValue; motion = Motion.Settling;
        }

        private void AdvanceSettlement()
        {
            settleElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(settleElapsed / Mathf.Max(0.05f, turnDuration));
            if (t >= 1f)
            {
                // Commit and swap the display atomically: no fully flipped sheet with stale page labels.
                if (settleCommit) spread = Mathf.Clamp(spread + side, 0, SpreadCount - 1);
                ShowRestingSpread(); return;
            }
            float e = t * t * (3f - 2f * t);
            targetU = Mathf.Lerp(startU, settleU, e); targetV = Mathf.Lerp(startV, settleV, e);
            UpdateCurlMesh();
        }

        private void UpdateCamera(bool force = false)
        {
            if (bookCamera == null || Screen.width < 1 || Screen.height < 1) return;
            if (!force && lastWidth == Screen.width && lastHeight == Screen.height && Mathf.Approximately(lastAngle, viewingAngle)) return;
            lastWidth = Screen.width; lastHeight = Screen.height; lastAngle = viewingAngle;
            float bottom = Mathf.Clamp(PanelPixels / Screen.height, 0f, 0.45f);
            bookCamera.rect = new Rect(0f, bottom, 1f, 1f - bottom);
            float aspect = Screen.width / Mathf.Max(1f, Screen.height * (1f - bottom));
            bookCamera.orthographicSize = Mathf.Max(pageWidth * 1.17f / aspect, pageWidth * (pageHeightRatio * 0.5f + 0.17f));
            float a = viewingAngle * Mathf.Deg2Rad;
            Vector3 center = transform.TransformPoint(new Vector3(0f, TopHeight, 0f));
            Vector3 offset = transform.TransformDirection(new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a))) * pageWidth * 4f;
            bookCamera.transform.position = center + offset;
            bookCamera.transform.rotation = Quaternion.LookRotation(-offset, transform.TransformDirection(Vector3.forward));
        }

        private bool PointerOnPlane(Vector2 screen, out Vector3 local)
        {
            local = Vector3.zero;
            Ray ray = bookCamera.ScreenPointToRay(screen);
            var plane = new Plane(transform.up, transform.TransformPoint(new Vector3(0f, TopHeight, 0f)));
            if (!plane.Raycast(ray, out float enter)) return false;
            local = transform.InverseTransformPoint(ray.GetPoint(enter)); return true;
        }

        private void BeginPointer(int id, Vector2 pos)
        {
            if (motion != Motion.Idle || pos.y <= PanelPixels || !PointerOnPlane(pos, out Vector3 hit)) return;
            float x = hit.x / pageWidth, v = pageHeightRatio * 0.5f - hit.z / pageWidth;
            int s = x >= 0f ? 1 : -1;
            if (Mathf.Abs(x) < 0.45f || Mathf.Abs(x) > 1.23f || v < -0.22f || v > pageHeightRatio + 0.22f) return;
            if (!BeginTurn(s, v)) return;
            dragStart = hit; pointerId = id;
        }

        private void MovePointer(int id, Vector2 pos)
        {
            if (motion != Motion.Dragging || id != pointerId || !PointerOnPlane(pos, out Vector3 hit)) return;
            float newU = Mathf.Clamp(1f + side * (hit.x - dragStart.x) / pageWidth, -1f, 1f);
            // Clamp even if the pointer is moved below or above the physical paper.
            float newV = Mathf.Clamp(cornerV - (hit.z - dragStart.z) / pageWidth, 0f, pageHeightRatio);
            if (Mathf.Abs(newU - targetU) < 0.00001f && Mathf.Abs(newV - targetV) < 0.00001f) return;
            targetU = newU; targetV = newV; UpdateCurlMesh();
        }

        private void EndPointer(int id, bool canceled)
        {
            if (motion != Motion.Dragging || id != pointerId) return;
            StartSettlement(!canceled && targetU < commitThreshold);
        }

        private void Update()
        {
            if (bookCamera == null) return;
            UpdateCamera();
            if (motion == Motion.Settling) { AdvanceSettlement(); return; }
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    switch (touch.phase)
                    {
                        case TouchPhase.Began: BeginPointer(touch.fingerId, touch.position); break;
                        case TouchPhase.Moved: MovePointer(touch.fingerId, touch.position); break;
                        case TouchPhase.Ended: MovePointer(touch.fingerId, touch.position); EndPointer(touch.fingerId, false); break;
                        case TouchPhase.Canceled: EndPointer(touch.fingerId, true); break;
                    }
                }
                return;
            }
            if (Input.GetMouseButtonDown(0)) BeginPointer(MousePointer, Input.mousePosition);
            if (Input.GetMouseButton(0)) MovePointer(MousePointer, Input.mousePosition);
            if (Input.GetMouseButtonUp(0)) { MovePointer(MousePointer, Input.mousePosition); EndPointer(MousePointer, false); }
            if (motion == Motion.Idle)
            {
                if (Input.GetKeyDown(KeyCode.RightArrow)) TurnNext();
                else if (Input.GetKeyDown(KeyCode.LeftArrow)) TurnPrevious();
            }
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && motion == Motion.Dragging) StartSettlement(false);
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused && motion == Motion.Dragging) StartSettlement(false);
        }

        private Texture2D SolidTexture(Color color)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, color); t.Apply(); ownedGuiTextures.Add(t); return t;
        }

        private void SetupGui()
        {
            if (buttonStyle != null) return;
            buttonNormal = SolidTexture(new Color(0.27f, 0.25f, 0.22f));
            buttonHover = SolidTexture(new Color(0.36f, 0.33f, 0.28f));
            buttonPressed = SolidTexture(new Color(0.46f, 0.39f, 0.30f));
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 17, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, padding = new RectOffset(9, 9, 5, 5) };
            buttonStyle.normal.background = buttonNormal; buttonStyle.hover.background = buttonHover;
            buttonStyle.active.background = buttonPressed; buttonStyle.focused.background = buttonHover;
            buttonStyle.normal.textColor = Color.white; buttonStyle.hover.textColor = Color.white; buttonStyle.active.textColor = Color.white; buttonStyle.focused.textColor = Color.white;
            indicatorStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 15, fontStyle = FontStyle.Normal };
            indicatorStyle.normal.textColor = new Color(0.98f, 0.95f, 0.89f);
            labelStyle = new GUIStyle(indicatorStyle) { alignment = TextAnchor.MiddleLeft, fontSize = 14 };
            hintStyle = new GUIStyle(indicatorStyle) { fontSize = 13 };
            hintStyle.normal.textColor = new Color(0.87f, 0.80f, 0.70f);
            toggleStyle = new GUIStyle(GUI.skin.toggle) { fontSize = 14 }; toggleStyle.normal.textColor = Color.white; toggleStyle.onNormal.textColor = Color.white;
            handleTexture = new Texture2D(48, 48, TextureFormat.RGBA32, false);
            var pixels = new Color[48 * 48];
            for (int y = 0; y < 48; y++) for (int x = 0; x < 48; x++)
            {
                float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(24, 24));
                float alpha = Mathf.Clamp01(23f - r);
                pixels[y * 48 + x] = r > 18.6f ? new Color(0.48f, 0.31f, 0.18f, alpha) : new Color(0.89f, 0.70f, 0.42f, alpha);
            }
            handleTexture.SetPixels(pixels); handleTexture.Apply(); ownedGuiTextures.Add(handleTexture);
        }

        private void FillRect(Rect rect, Color color)
        {
            Color old = GUI.color; GUI.color = color; GUI.DrawTexture(rect, Texture2D.whiteTexture); GUI.color = old;
        }

        private void DrawHandle(float scale, float guiHeight)
        {
            if (!showCornerHandle || motion == Motion.Settling || bookCamera == null) return;
            int s = motion == Motion.Idle ? PreferredSide : side;
            if (motion == Motion.Idle && (s > 0 ? !CanNext : !CanPrevious)) return;
            var vertex = motion == Motion.Idle ? new CurlGeometry.Vertex(1, pageHeightRatio, 0) : CurlGeometry.Deform(1, cornerV, CurrentCurl());
            Vector3 world = transform.TransformPoint(BookPageMesh.ToWorld(s, vertex, pageWidth, pageHeightRatio, TopHeight));
            Vector3 pos = bookCamera.WorldToScreenPoint(world);
            if (pos.z <= 0 || pos.y < PanelPixels) return;
            float radius = 8f;
            GUI.DrawTexture(new Rect(pos.x / scale - radius, guiHeight - pos.y / scale - radius, radius * 2, radius * 2), handleTexture, ScaleMode.StretchToFill, true);
        }

        private void OnGUI()
        {
            if (bookCamera == null) return;
            SetupGui();
            Matrix4x4 oldMatrix = GUI.matrix; Color oldColor = GUI.color;
            bool oldEnabled = GUI.enabled;
            float scale = UiScale, width = Screen.width / scale, height = Screen.height / scale;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            float y = height - PanelLogicalHeight;
            DrawHandle(scale, height);
            GUI.Label(new Rect(8, y - 30, width - 16, 26), "Drag an outer corner toward the opposite page", hintStyle);
            FillRect(new Rect(0, y, width, PanelLogicalHeight), new Color(0.16f, 0.15f, 0.13f));
            float pad = 20f, buttonW = Mathf.Min(154f, width * 0.26f), buttonH = 46f;
            bool idle = motion == Motion.Idle;
            GUI.enabled = idle && CanPrevious;
            if (GUI.Button(new Rect(pad, y + 7, buttonW, buttonH), "< Previous", buttonStyle)) TurnPrevious();
            GUI.enabled = idle && CanNext;
            if (GUI.Button(new Rect(width - pad - buttonW, y + 7, buttonW, buttonH), "Next >", buttonStyle)) TurnNext();
            GUI.enabled = oldEnabled;
            GUI.Label(new Rect(buttonW + pad + 6, y + 7, width - 2 * (buttonW + pad + 6), buttonH), "Pages " + CurrentLeftPage + " – " + CurrentRightPage, indicatorStyle);
            FillRect(new Rect(pad, y + 62, width - 2 * pad, 1), new Color(0.34f, 0.31f, 0.27f));
            float toggleW = width < 610 ? 107f : 126f, sliderX = pad + 112f;
            float sliderW = Mathf.Max(50f, width - sliderX - toggleW - 69f);
            GUI.Label(new Rect(pad, y + 72, 112, 38), "Viewing angle", labelStyle);
            GUI.enabled = idle;
            float newAngle = GUI.HorizontalSlider(new Rect(sliderX, y + 86, sliderW, 22), viewingAngle, 0f, 65f);
            if (!Mathf.Approximately(newAngle, viewingAngle)) SetViewingAngle(newAngle);
            GUI.enabled = oldEnabled;
            GUI.Label(new Rect(sliderX + sliderW + 10, y + 72, 42, 38), Mathf.RoundToInt(viewingAngle) + "°", labelStyle);
            bool newMesh = GUI.Toggle(new Rect(width - pad - toggleW, y + 73, toggleW, 36), showMesh, "Show mesh", toggleStyle);
            if (newMesh != showMesh) SetMeshVisible(newMesh);
            GUI.enabled = oldEnabled; GUI.color = oldColor; GUI.matrix = oldMatrix;
        }

        private void OnDestroy()
        {
            // Runtime resources are owned by this sample instance; imported page textures are not destroyed.
            if (leftPage != null) leftPage.Dispose();
            if (rightPage != null) rightPage.Dispose();
            if (turningPage != null) turningPage.Dispose();
            foreach (var material in ownedMaterials) if (material != null) Destroy(material);
            foreach (var texture in ownedGuiTextures) if (texture != null) Destroy(texture);
        }
    }
}
