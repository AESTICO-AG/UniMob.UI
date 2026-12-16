using NUnit.Framework;
using UniMob.UI;
using UnityEngine;
using UnityEngine.UI;

namespace UniMob.UI.Tests
{
    public class UniMobDeviceStateTests
    {
        private const float PortraitMatch = 0.25f;
        private const float LandscapeMatch = 0f;
        private static readonly Vector2 ReferenceResolution = new Vector2(1920, 1080);

        private TestZone _zone = null!;
        private GameObject _canvas = null!;
        private CanvasScaler _scaler = null!;
        private FakeScreen _screen = null!;
        private UniMobDeviceState? _state;

        [SetUp]
        public void SetUp()
        {
            _zone = TestZone.Install();

            _canvas = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            _scaler = _canvas.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.referenceResolution = ReferenceResolution;
            _scaler.matchWidthOrHeight = PortraitMatch;

            _screen = new FakeScreen();
            _screen.Show(1080, 2424, new Rect(0, 0, 1080, 2424));
        }

        [TearDown]
        public void TearDown()
        {
            _state?.Dispose();
            _state = null;
            Object.DestroyImmediate(_canvas);
            _zone.Dispose();
        }

        [Test]
        public void TurnToLandscape_ConvertsThePaddingWithTheScaleTheCanvasSettlesOn()
        {
            var state = Mount();

            // The screen turns first, and the orientation watcher retunes the canvas a frame later.
            _screen.Show(2424, 1080, new Rect(144, 0, 2424 - 144, 1080));
            _zone.Pump();
            _scaler.matchWidthOrHeight = LandscapeMatch;
            _zone.Pump();

            var landscapeScale = 2424f / ReferenceResolution.x;
            Assert.AreEqual(
                landscapeScale,
                state.Scale,
                1e-4f,
                "Scale should follow the canvas once it matches width"
            );
            Assert.AreEqual(
                144f / landscapeScale,
                state.SafeArea.Left,
                1e-3f,
                $"Left padding should be the 144 px inset at scale {landscapeScale}, but it reads as "
                    + $"{144f / state.SafeArea.Left} (padding {state.SafeArea})"
            );
        }

        [Test]
        public void ScaleChangeAlone_ReconvertsThePadding()
        {
            _screen.Show(2424, 1080, new Rect(144, 0, 2424 - 144, 1080));
            var state = Mount();
            var paddingBefore = state.SafeArea.Left;

            _scaler.matchWidthOrHeight = LandscapeMatch;
            _zone.Pump();

            Assert.AreEqual(
                144f / state.Scale,
                state.SafeArea.Left,
                1e-3f,
                $"Padding should be reconverted with the new scale {state.Scale}; it was "
                    + $"{paddingBefore} before the canvas changed and is {state.SafeArea.Left} now"
            );
        }

        private UniMobDeviceState Mount()
        {
            var root = new GameObject("Root", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);

            var widget = new UniMobDeviceWidget(new FixedSizeBox { Size = Vector2.one }, root)
            {
                DeviceScreen = _screen,
            };
            _state = (UniMobDeviceState)TestHarness.Mount(widget);
            return _state;
        }

        private sealed class FakeScreen : IDeviceScreen
        {
            public int Width { get; private set; }
            public int Height { get; private set; }
            public float Dpi => 96f;
            public Rect SafeArea { get; private set; }

            public void Show(int width, int height, Rect safeArea)
            {
                Width = width;
                Height = height;
                SafeArea = safeArea;
            }
        }
    }
}
