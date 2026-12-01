using Promoria.Models;

namespace Promoria.Services;

/// <summary>
/// Shares a total length between the scenes: each one gets at least the time to read its text and for the camera
/// to visit its focus areas, and the rest is shared out, more for screenshots than for text-only scenes.
/// </summary>
public static class DurationPlanner
{
    private const double WordsPerSecond = 3.5;
    private const double MaxScene = 30;

    /// <summary>
    /// Sets the scenes' durations to add up to <paramref name="seconds"/> (in half seconds). Returns the length
    /// they need at least: if that is more than asked, every scene is left at its minimum instead.
    /// </summary>
    public static double Fit(IReadOnlyList<Scene> scenes, double seconds)
    {
        if (scenes.Count == 0)
            return 0;

        var minimums = scenes.Select(Minimum).ToArray();
        var needed = minimums.Sum();
        if (needed >= seconds)
        {
            for (var i = 0; i < scenes.Count; i++)
                scenes[i].Duration = (decimal)minimums[i];
            return needed;
        }

        // Share the time by weight; scenes that would get less than their minimum keep it, and the others share
        // what is left, until nobody is below their minimum.
        var weights = scenes.Select(Weight).ToArray();
        var durations = new double[scenes.Count];
        var fixedScenes = new bool[scenes.Count];
        while (true)
        {
            var free = seconds - Enumerable.Range(0, scenes.Count).Where(i => fixedScenes[i]).Sum(i => minimums[i]);
            var weight = Enumerable.Range(0, scenes.Count).Where(i => !fixedScenes[i]).Sum(i => weights[i]);
            var changed = false;
            for (var i = 0; i < scenes.Count; i++)
            {
                if (fixedScenes[i])
                {
                    durations[i] = minimums[i];
                    continue;
                }

                durations[i] = Math.Min(MaxScene, free * weights[i] / weight);
                if (durations[i] < minimums[i])
                {
                    fixedScenes[i] = true;
                    changed = true;
                }
            }

            if (!changed)
                break;
        }

        // Half seconds, never below the minimum; the rounding difference goes to the longest scene.
        var rounded = durations.Select((d, i) => Math.Max(minimums[i], Math.Round(d * 2) / 2)).ToArray();
        var longest = Array.IndexOf(rounded, rounded.Max());
        rounded[longest] = Math.Clamp(rounded[longest] + seconds - rounded.Sum(), minimums[longest], MaxScene);

        for (var i = 0; i < scenes.Count; i++)
            scenes[i].Duration = (decimal)rounded[i];
        return needed;
    }

    /// <summary>Time to read the text, for the camera to visit the focus areas, and to take in the picture.</summary>
    private static double Minimum(Scene scene)
    {
        var words = scene.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        var reading = words == 0 ? 0 : words / WordsPerSecond + 0.8;
        var areas = scene.FocusAreas.Count;
        var camera = areas switch { 0 => 0, 1 => 2.5, _ => 2.5 + 1.8 * (areas - 1) };
        var look = scene.ImagePath is null ? 1.5 : 2;
        return Math.Ceiling(Math.Max(Math.Max(reading, camera), look) * 2) / 2;
    }

    private static double Weight(Scene scene) =>
        scene.IsOutro ? 0.9
        : scene.ImagePath is null ? 0.7
        : 1 + 0.3 * Math.Max(0, scene.FocusAreas.Count - 1);
}
