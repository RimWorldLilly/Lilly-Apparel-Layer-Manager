using System.Reflection;
using HarmonyLib;
using Verse;

namespace Lilly.ApparelLayerManager.Runtime
{
    [StaticConstructorOnStartup]
    internal static class ApparelLayerManagerHarmony
    {
        static ApparelLayerManagerHarmony()
        {
            new Harmony("Lilly.ApparelLayerManager").PatchAll(Assembly.GetExecutingAssembly());
        }
    }
}
