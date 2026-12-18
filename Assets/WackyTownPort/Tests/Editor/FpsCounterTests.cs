using NUnit.Framework;
using UnityEngine;
using WackyTown.Game;

namespace WackyTown.Tests
{
    public sealed class FpsCounterTests
    {
        const string FpsPrefKey = "wt.scenic.fps";

        [Test]
        public void FpsCounterStaysVisibleAndUpdatesWhenMenusAreHidden()
        {
            bool hadPref = PlayerPrefs.HasKey(FpsPrefKey);
            int prevPref = PlayerPrefs.GetInt(FpsPrefKey, 0);
            MenuView menu = null;
            try
            {
                menu = new MenuView();
                ScenicGraphics.Save("fps", "On");
                Assert.IsTrue(ScenicGraphics.Counter, "FPS counter setting should enable ScenicGraphics.Counter.");

                // Simulate entering gameplay (Joyride, Race, or Stunt Park), which hides all menu screens.
                menu.ShowTitle();
                menu.HideAll();

                for (int i = 0; i < 30; i++)
                    menu.CountFrame(1f / 60f);

                Assert.IsTrue(menu.CounterVisible, "FPS counter must remain activeInHierarchy after MenuView.HideAll().");
                Assert.AreEqual("60 FPS", menu.CounterText);

                ScenicGraphics.Save("fps", "Off");
                menu.CountFrame(1f / 60f);
                Assert.IsFalse(menu.CounterVisible, "FPS counter must hide when turned off.");
            }
            finally
            {
                if (hadPref) PlayerPrefs.SetInt(FpsPrefKey, prevPref);
                else PlayerPrefs.DeleteKey(FpsPrefKey);
                ScenicGraphics.Apply();
                menu?.DestroyCanvases();
            }
        }
    }
}
