using UnityEngine;
using UnityEngine.UI;

namespace UniMob.UI
{
    public class UniMobDeviceWidget : StatefulWidget
    {
        public UniMobDeviceWidget(Widget child, GameObject root)
        {
            Child = child;
            Root = root;
        }

        public Widget Child { get; }
        public GameObject Root { get; }

        /// <summary>The screen the state measures. Unity's own unless a test replaces it.</summary>
        internal IDeviceScreen DeviceScreen { get; init; } = UnityDeviceScreen.Instance;

        public override State CreateState() => new UniMobDeviceState();
    }

    public class UniMobDeviceState : HocState<UniMobDeviceWidget>
    {
        private RectInt _lastFullArea;
        private RectInt _lastSafeArea;
        private CanvasScaler? _canvasScaler;

        [Atom]
        public RectPadding SafeArea { get; private set; }

        [Atom]
        public float Scale { get; private set; }

        public override Widget Build(BuildContext context)
        {
            return Widget.Child;
        }

        public override void InitState()
        {
            base.InitState();

            Scale = GetScale();
            RefreshSafeArea();

            Zone.Current.AddTicker(Tick);
        }

        public override void Dispose()
        {
            Zone.Current.RemoveTicker(Tick);

            base.Dispose();
        }

        // The delta is unused: this ticker polls Screen, which changes on its own schedule.
        private void Tick(float deltaTime)
        {
            var scale = GetScale();
            var scaleChanged = Scale != scale;
            if (scaleChanged)
            {
                Scale = scale;
            }

            // The padding is converted with the scale, and the scale can settle frames after the screen
            // turned (a script that retunes the CanvasScaler may run after this ticker).
            if (
                scaleChanged
                || !GetFullArea().Equals(_lastFullArea)
                || !GetSafeArea().Equals(_lastSafeArea)
            )
            {
                RefreshSafeArea();
            }
        }

        /// <summary>
        /// Converts a screen point to a widget-relative point.
        /// Origin of both coordinates is at the bottom left corner of the screen/canvas.
        /// </summary>
        /// <remarks>The conversion takes into account the safe area and the current scale of the
        /// canvas.</remarks>
        /// <param name="screenPoint">The point in screen coordinates to be converted.</param>
        /// <returns>A <see cref="Vector2"/> representing the equivalent point in widget-relative coordinates.</returns>
        public Vector2 ScreenPointToWidgetPoint(Vector2 screenPoint)
        {
            var safeArea = GetSafeArea();
            var adjustedForSafeArea = new Vector2(
                screenPoint.x - safeArea.xMin,
                screenPoint.y - safeArea.yMin
            );
            return adjustedForSafeArea / Scale;
        }

        public void RefreshSafeArea()
        {
            var invScale = 1f / Scale;

            _lastFullArea = GetFullArea();
            _lastSafeArea = GetSafeArea();

            var left = (_lastSafeArea.xMin - _lastFullArea.xMin) * invScale;
            var right = (_lastFullArea.xMax - _lastSafeArea.xMax) * invScale;
            var bottom = (_lastSafeArea.yMin - _lastFullArea.yMin) * invScale;
            var top = (_lastFullArea.yMax - _lastSafeArea.yMax) * invScale;

            SafeArea = RectPadding.FromLTRB(left, top, right, bottom);
        }

        private float GetScale()
        {
            if (_canvasScaler == null)
            {
                _canvasScaler = Widget.Root.GetComponentInParent<CanvasScaler>();
            }

            if (_canvasScaler == null)
            {
                return 1f;
            }

            var deviceScreen = Widget.DeviceScreen;
            var screen = new Vector2(deviceScreen.Width, deviceScreen.Height);
            var reference = _canvasScaler.referenceResolution;
            var referenceDpi = _canvasScaler.fallbackScreenDPI;
            var dpiScale = referenceDpi / deviceScreen.Dpi;

            var scale = _canvasScaler.screenMatchMode switch
            {
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight => Mathf.Pow(
                    2f,
                    Mathf.Lerp(
                        Mathf.Log(screen.x / reference.x, 2f),
                        Mathf.Log(screen.y / reference.y, 2f),
                        _canvasScaler.matchWidthOrHeight
                    )
                ),
                CanvasScaler.ScreenMatchMode.Expand => dpiScale
                    * Mathf.Min(screen.x / reference.x, screen.y / reference.y),
                CanvasScaler.ScreenMatchMode.Shrink => dpiScale
                    * Mathf.Max(screen.x / reference.x, screen.y / reference.y),
                _ => dpiScale * 1f,
            };
            return scale;
        }

        private RectInt GetFullArea()
        {
            var deviceScreen = Widget.DeviceScreen;
            return new RectInt(0, 0, deviceScreen.Width, deviceScreen.Height);
        }

        private RectInt GetSafeArea()
        {
            var area = Widget.DeviceScreen.SafeArea;
            return new RectInt((int)area.x, (int)area.y, (int)area.width, (int)area.height);
        }

        public static UniMobDeviceState? Of(BuildContext context)
        {
            return context.AncestorStateOfType<UniMobDeviceState>();
        }
    }

    /// <summary>The screen measurements <see cref="UniMobDeviceState"/> reads every frame.</summary>
    internal interface IDeviceScreen
    {
        int Width { get; }
        int Height { get; }
        float Dpi { get; }
        Rect SafeArea { get; }
    }

    internal sealed class UnityDeviceScreen : IDeviceScreen
    {
        public static readonly UnityDeviceScreen Instance = new UnityDeviceScreen();

        private UnityDeviceScreen() { }

        public int Width => Screen.width;
        public int Height => Screen.height;
        public float Dpi => Screen.dpi;
        public Rect SafeArea => Screen.safeArea;
    }
}
