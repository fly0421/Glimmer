namespace Glimmer.Services;

internal static class RecordedRain
{
    internal static float[] Samples => RecordedAmbient.ForScene(AmbientScene.Rain)!;
    internal static void Preload() => RecordedAmbient.Preload(AmbientScene.Rain);
}
