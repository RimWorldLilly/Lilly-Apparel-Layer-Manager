using Lilly.ApparelLayerManager.Runtime;
using Lilly.ApparelLayerManager.Settings;
using Lilly.ApparelLayerManager.UI;
using Verse;
using UnityEngine;

namespace Lilly.ApparelLayerManager
{
    public sealed class ApparelLayerManagerMod : Mod
    {
        public static ApparelLayerManagerMod Instance { get; private set; }
        public ApparelLayerManagerSettings Settings { get; }

        public ApparelLayerManagerMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<ApparelLayerManagerSettings>();
            Settings.EnsureDefaults();

            LongEventHandler.QueueLongEvent(
                () =>
                {
                    try
                    {
                        Settings.EnsureDefaults();
                        int changed = ApparelLayerOrderController.ApplyStoredSettings(Settings);
                        if (changed > 0)
                            Log.Message("[Lilly Apparel Layer Manager] Loaded " + changed + " apparel layer order override(s).");
                    }
                    catch (System.Exception ex)
                    {
                        Log.Error("[Lilly Apparel Layer Manager] Failed to apply saved settings:\n" + ex);
                    }
                },
                "Lilly Apparel Layer Manager - Apply saved layer order",
                false,
                ex => Log.Error("[Lilly Apparel Layer Manager] Startup apply failed:\n" + ex),
                false,
                false);
        }

        public override string SettingsCategory()
        {
            return "LillyApparelLayerManager.SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            base.DoSettingsWindowContents(inRect);
            const float buttonHeight = 34f;
            Rect openRect = new Rect(inRect.x, inRect.y, inRect.width, buttonHeight);
            if (Widgets.ButtonText(openRect, "LillyApparelLayerManager.OpenManager".Translate()))
                Find.WindowStack.Add(new ApparelLayerManagerWindow(this));
            Rect patternsRect = new Rect(inRect.x, openRect.yMax + 6f, inRect.width, buttonHeight);
            if (Widgets.ButtonText(patternsRect, "LillyApparelLayerManager.EditHeadPatterns".Translate()))
                Find.WindowStack.Add(new HeadLayerPatternsWindow(this));

            Rect descriptionRect = new Rect(inRect.x, patternsRect.yMax + 8f, inRect.width, 54f);
            Widgets.Label(descriptionRect, "LillyApparelLayerManager.SettingsDescription".Translate());
        }
    }
}