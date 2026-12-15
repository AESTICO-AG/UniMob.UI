using System.Text;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UniMob.UI.Tests
{
    /// <summary>
    ///     Why <see cref="UniMobTextMeshProBehaviour" /> clears the no-parse flag after every layout pass.
    /// </summary>
    /// <remarks>
    ///     A text cut off by Ellipsis or Truncate inside <c>&lt;noparse&gt;</c> leaves TextMeshPro's
    ///     no-parse flag set on the component. The next parse inserts the text style's opening
    ///     definition before it clears that flag, so a <c>&lt;style&gt;</c> nested in that definition is
    ///     drawn as literal text. A pooled view reused for a styled label after showing a cut-off name
    ///     then shows the style tag in front of the label. These fixtures pin the fault on TMP's own component and
    ///     the repair on ours, so a TMP that fixes it fails the first and says the override can go.
    /// </remarks>
    public class NoParseAfterTruncationTests
    {
        private const string CutOffInsideNoParse =
            "<noparse>Wand aus Beton mit einem sehr langen Titel der nicht passt</noparse>";

        private const string Styled = "Price";

        private GameObject canvas = null!;
        private TMP_StyleSheet styleSheet = null!;

        [SetUp]
        public void CreateCanvas()
        {
            Assert.IsNotNull(
                TMP_Settings.defaultFontAsset,
                "these fixtures generate real text, so the project needs a default font asset"
            );

            this.canvas = new GameObject("noparse-probe-canvas", typeof(Canvas));

            // Outer nests Inner, as the app's weighted styles nest their size style: only a nested
            // <style> is skipped while the flag is set, the style's own tags are applied regardless.
            this.styleSheet = ScriptableObject.CreateInstance<TMP_StyleSheet>();
            JsonUtility.FromJsonOverwrite(
                "{\"m_StyleList\":["
                    + "{\"m_Name\":\"Inner\",\"m_OpeningDefinition\":\"<b>\",\"m_ClosingDefinition\":\"</b>\"},"
                    + "{\"m_Name\":\"Outer\",\"m_OpeningDefinition\":\"<style=Inner>\",\"m_ClosingDefinition\":\"</style>\"}"
                    + "]}",
                this.styleSheet
            );
            this.styleSheet.RefreshStyles();
        }

        [TearDown]
        public void DestroyCanvas()
        {
            Object.DestroyImmediate(this.canvas);
            Object.DestroyImmediate(this.styleSheet);
        }

        /// <summary>
        ///     The fault itself, on TextMeshPro's own component.
        /// </summary>
        [Test]
        public void TextMeshPro_DrawsANestedStyleTagAsTextAfterACutInsideNoParse()
        {
            var text = this.Host<TextMeshProUGUI>();

            CutOff(text);
            ShowStyled(text);

            Assert.AreEqual(
                "<style=Inner>" + Styled,
                Drawn(text),
                "TMP is expected to draw the nested style tag of the Outer style as literal text "
                    + "after a cut inside <noparse>. If this reads '"
                    + Styled
                    + "', TMP now clears its no-parse flag itself, and the GenerateTextMesh override in "
                    + "UniMobTextMeshProBehaviour is dead weight that should go"
            );
        }

        [Test]
        public void AStyledText_IsStyledAfterATextCutInsideNoParse()
        {
            var text = this.Host<UniMobTextMeshProBehaviour>();

            CutOff(text);
            ShowStyled(text);

            Assert.AreEqual(
                Styled,
                Drawn(text),
                "the Outer style's nested <style=Inner> was drawn as text: the previous text, cut off "
                    + "inside <noparse>, left the component ignoring markup in the style definition"
            );
            Assert.IsTrue(
                (text.textInfo.characterInfo[0].style & FontStyles.Bold) == FontStyles.Bold,
                $"'{Styled}' is drawn without the bold that Outer gets from Inner; its first character's "
                    + $"style is {text.textInfo.characterInfo[0].style}"
            );
        }

        [Test]
        public void AMeasurementAfterATextCutInsideNoParse_MatchesAFreshComponent()
        {
            var measurer = this.Host<UniMobTextMeshProBehaviour>();
            CutOff(measurer);
            measurer.textStyle = this.styleSheet.GetStyle("Outer");

            var fresh = this.Host<UniMobTextMeshProBehaviour>();
            fresh.textStyle = this.styleSheet.GetStyle("Outer");

            var expected = fresh.GetPreferredValues(Styled, 1000, 1000).x;
            var actual = measurer.GetPreferredValues(Styled, 1000, 1000).x;

            Assert.AreEqual(
                expected,
                actual,
                0.01f,
                $"'{Styled}' in the Outer style measures {actual} wide on a component that last showed "
                    + $"a text cut inside <noparse>, and {expected} on a fresh one: the measurement "
                    + "included the nested style tag as text"
            );
        }

        private T Host<T>()
            where T : TMP_Text
        {
            var host = new GameObject("noparse-probe", typeof(RectTransform));
            host.transform.SetParent(this.canvas.transform, false);
            host.GetComponent<RectTransform>().sizeDelta = new Vector2(400, 200);

            var text = host.AddComponent<T>();
            text.styleSheet = this.styleSheet;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            return text;
        }

        /// <summary>Shows a text too wide for its box, so that the cut falls inside the noparse.</summary>
        private static void CutOff(TMP_Text text)
        {
            text.text = CutOffInsideNoParse;
            text.ForceMeshUpdate();

            Assume.That(
                text.isTextTruncated,
                Is.True,
                $"the text must be cut off for the fault to arise; drawn as '{Drawn(text)}'"
            );
        }

        /// <summary>Reuses the component for a label in the Outer style, as a pooled view does.</summary>
        private void ShowStyled(TMP_Text text)
        {
            text.textStyle = this.styleSheet.GetStyle("Outer");
            text.text = Styled;
            text.ForceMeshUpdate();
        }

        /// <summary>The characters laid out, which for a cut text end in an ellipsis and an end of text.</summary>
        private static string Drawn(TMP_Text text)
        {
            var info = text.textInfo;
            var drawn = new StringBuilder();
            for (var i = 0; i < info.characterCount; i++)
            {
                drawn.Append(info.characterInfo[i].character);
            }

            return drawn.ToString();
        }
    }
}
