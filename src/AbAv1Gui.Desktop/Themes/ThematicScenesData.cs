// Copia de VineOrb.Core/Generated/WebData.Generated.cs (Vine Orb): escenas de transición de los temáticos.
namespace AbAv1Gui.Desktop.Themes;

public static class ThematicScenesData
{
    public static readonly IReadOnlyDictionary<string, SceneSpec> All = new Dictionary<string, SceneSpec>
    {
        ["phantom"] = new SceneSpec(560, new SceneLayer[]
        {
            new SceneLayer("para", "#0b0b0b", "rows", 3, -22, 0, 0.4, new double[] { 1.25, 0.82 }, new double[][] {  }, new double[] { 0, 0.72 }, 0.3, "seq", "out", new double[][] { new double[] { 0, -1.35, 0, 1, 1, 0, 1 }, new double[] { 0.42, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 1.35, 0, 1, 1, 0, 1 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("para", "accent", "rows", 3, -22, 0, 0.4, new double[] { 1.25, 0.5 }, new double[][] {  }, new double[] { 0.05, 0.8 }, 0.3, "rev", "out", new double[][] { new double[] { 0, 1.35, 0, 1, 1, 0, 1 }, new double[] { 0.42, 0, 0, 1, 1, 0, 1 }, new double[] { 1, -1.35, 0, 1, 1, 0, 1 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("star", "text", "center", 1, 0, 0, 0.4, new double[] { 0.5, 0.5 }, new double[][] {  }, new double[] { 0.25, 0.85 }, 0, "seq", "back", new double[][] { new double[] { 0, 0, 0, 0, 0, -120, 0 }, new double[] { 0.45, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1.8, 1.8, 30, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["p3r-blue-hour"] = new SceneSpec(760, new SceneLayer[]
        {
            new SceneLayer("rect", "accent", "rows", 7, 0, 0, 0.4, new double[] { 1, 0.7 }, new double[][] {  }, new double[] { 0, 0.85 }, 0.5, "rev", "io", new double[][] { new double[] { 0, 0, 1, 1, 1, 0, 0 }, new double[] { 0.45, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, -1, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.55, null, 2),
            new SceneLayer("para", "text", "rows", 4, 30, 0, 0.4, new double[] { 1.2, 0.05 }, new double[][] {  }, new double[] { 0.15, 1 }, 0.4, "seq", "io", new double[][] { new double[] { 0, -1, 0, 1, 1, 0, 0 }, new double[] { 0.3, -0.4, 0, 1, 1, 0, 1 }, new double[] { 1, 1, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.5, null, 2),
        }),
        ["p4r-signal-mist"] = new SceneSpec(520, new SceneLayer[]
        {
            new SceneLayer("rect", "text", "grid", 26, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 0.8 }, 0.6, "rand", "step", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.2, 0, 0, 1, 1, 0, 1 }, new double[] { 0.45, 0, 0, 1, 1, 0, 0.2 }, new double[] { 0.7, 0, 0, 1, 1, 0, 0.8 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.3, null, 2),
            new SceneLayer("rect", "accent", "full", 1, 0, 0, 0.4, new double[] { 1, 0.012 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "lin", new double[][] { new double[] { 0, 0, -0.5, 1, 1, 0, 0 }, new double[] { 0.1, 0, -0.45, 1, 1, 0, 1 }, new double[] { 0.9, 0, 0.45, 1, 3, 0, 1 }, new double[] { 1, 0, 0.5, 1, 3, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.9, null, 2),
        }),
        ["genshin-astral-atlas"] = new SceneSpec(900, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "full", 1, -28, 0, 0.4, new double[] { 0.5, 0.03 }, new double[][] {  }, new double[] { 0, 0.55 }, 0, "seq", "in", new double[][] { new double[] { 0, -0.9, 0, 0.2, 1, 0, 0 }, new double[] { 0.2, -0.6, 0, 1, 1, 0, 1 }, new double[] { 0.85, 0.35, 0, 1, 2, 0, 1 }, new double[] { 1, 0.45, 0, 0.1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.3, null, 2),
            new SceneLayer("rect", "spark", "full", 1, -28, 0, 0.4, new double[] { 0.45, 0.008 }, new double[][] {  }, new double[] { 0, 0.55 }, 0, "seq", "in", new double[][] { new double[] { 0, -0.9, 0, 0.2, 1, 0, 0 }, new double[] { 0.2, -0.6, 0, 1, 1, 0, 1 }, new double[] { 0.85, 0.35, 0, 1, 2, 0, 1 }, new double[] { 1, 0.45, 0, 0.1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("ellipse", "warm", "center", 4, 0, 0, 0.4, new double[] { 1.2, 1.2 }, new double[][] {  }, new double[] { 0.45, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0.1, 0.1, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1.4, 1.4, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.08, null, 2),
            new SceneLayer("star", "warm", "scatter", 16, 0, 0, 0.4, new double[] { 0.08, 0.08 }, new double[][] {  }, new double[] { 0.3, 1 }, 0.6, "dist", "back", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.35, 0, 0, 1, 1, 45, 1 }, new double[] { 1, 0, 0, 0, 0, 90, 0 } }, false, false, new double[] { 0, 0, 45, 0.6 }, 1, null, 2),
            new SceneLayer("star", "spark", "scatter", 10, 0, 0, 0.4, new double[] { 0.045, 0.045 }, new double[][] {  }, new double[] { 0.35, 1 }, 0.6, "rand", "back", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.35, 0, 0, 1, 1, 45, 1 }, new double[] { 1, 0, 0, 0, 0, 90, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, 9, 2),
        }),
        ["zelda-botw-wilds"] = new SceneSpec(760, new SceneLayer[]
        {
            new SceneLayer("tri", "accent", "grid", 14, 0, 0, 0.4, new double[] { 0.6, 0.6 }, new double[][] {  }, new double[] { 0, 0.95 }, 0.7, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0.3, 0.3, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 0.6, 0.6, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.6, null, 2),
            new SceneLayer("rect", "spark", "full", 1, 0, 0, 0.4, new double[] { 1, 0.005 }, new double[][] {  }, new double[] { 0, 0.75 }, 0, "seq", "io", new double[][] { new double[] { 0, 0, -0.5, 1, 1, 0, 0 }, new double[] { 0.08, 0, -0.46, 1, 1, 0, 1 }, new double[] { 0.92, 0, 0.46, 1, 1, 0, 1 }, new double[] { 1, 0, 0.5, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["zelda-totk-skyward"] = new SceneSpec(720, new SceneLayer[]
        {
            new SceneLayer("diamond", "accent", "center", 1, 0, 0, 0.4, new double[] { 0.5, 0.5 }, new double[][] {  }, new double[] { 0.2, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.5, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1.5, 1.5, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.25, null, 2),
            new SceneLayer("rect", "spark", "scatter", 6, 0, 0, 0.4, new double[] { 0.004, 0.5 }, new double[][] {  }, new double[] { 0.1, 0.9 }, 0.4, "rand", "out", new double[][] { new double[] { 0, 0, 0.3, 1, 0, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, -0.3, 1, 0, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.8, 3, 2),
            new SceneLayer("frame", "spark", "scatter", 9, 0, 0, 0.4, new double[] { 0.11, 0.11 }, new double[][] {  }, new double[] { 0, 0.85 }, 0.5, "rand", "back", new double[][] { new double[] { 0, 0, 0, 2, 2, -60, 0 }, new double[] { 0.35, 0, 0, 1, 1, 0, 1 }, new double[] { 0.75, 0, 0, 1, 1, 0, 0.9 }, new double[] { 1, 0, 0, 0.7, 0.7, 0, 0 } }, false, false, new double[] { 0, 0, 40, 0.4 }, 1, null, 2),
        }),
        ["jedi-fallen-order-frontier"] = new SceneSpec(680, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "rows", 18, 0, 0, 0.4, new double[] { 1, 0.1 }, new double[][] {  }, new double[] { 0, 0.9 }, 0.7, "mid", "out", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.85, null, 2),
            new SceneLayer("frame", "accent", "pts", 1, 0, 0, 0.4, new double[] { 0.6, 0.4 }, new double[][] { new double[] { 0.5, 0.5 } }, new double[] { 0.1, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0.2, 1, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 0.8, 0, 0, 1, 1, 0, 0.8 }, new double[] { 1, 0, 0, 1.05, 1.05, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2.5),
            new SceneLayer("diamond", "accent", "center", 1, 0, 0, 0.4, new double[] { 0.05, 0.08 }, new double[][] {  }, new double[] { 0.3, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.3, 0, 0, 1.4, 1.4, 180, 1 }, new double[] { 0.6, 0, 0, 1, 1, 360, 1 }, new double[] { 1, 0, 0, 1, 1, 360, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["jedi-survivor-wayfarer"] = new SceneSpec(760, new SceneLayer[]
        {
            new SceneLayer("rect", "accent", "full", 1, 0, 0, 0.4, new double[] { 1, 0.08 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 12, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.4, null, 2),
            new SceneLayer("rect", "spark", "full", 1, 0, 0, 0.4, new double[] { 1, 0.006 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 1 }, new double[] { 0.35, 0, 0, 1, 1, 0, 1 }, new double[] { 0.7, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("ellipse", "warm", "scatter", 14, 0, 0, 0.4, new double[] { 0.008, 0.008 }, new double[][] {  }, new double[] { 0.3, 1 }, 0.5, "rand", "out", new double[][] { new double[] { 0, 0, 0.05, 1, 1, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 1, -0.1, -0.06, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0.5 }, 1, null, 2),
        }),
        ["danganronpa-v3-verdict"] = new SceneSpec(520, new SceneLayer[]
        {
            new SceneLayer("ellipse", "spark", "pts", 1, 0, 0, 0.4, new double[] { 0.14, 0.035 }, new double[][] { new double[] { 0.5, 0.5 } }, new double[] { 0, 0.42 }, 0, "seq", "in", new double[][] { new double[] { 0, -0.65, 0, 1, 1, 0, 1 }, new double[] { 0.95, 0.1, 0, 1, 1, 0, 1 }, new double[] { 1, 0.1, 0, 2, 4, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("rect", "bg", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0.38, 0.7 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.1, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.5, null, 2),
            new SceneLayer("tri", "accent", "scatter", 18, 0, 0, 0.4, new double[] { 0.14, 0.14 }, new double[][] {  }, new double[] { 0.38, 1 }, 0.25, "dist", "out", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.08, 0, 0, 1, 1, 0, 1 }, new double[] { 0.4, 0.08, 0, 1, 1, 40, 1 }, new double[] { 1, 0.55, 0.1, 0.5, 0.5, 200, 0 } }, true, false, new double[] { 0, 0, 180, 0.5 }, 1, null, 2),
        }),
        ["cyberpunk-2077-neon-circuit"] = new SceneSpec(440, new SceneLayer[]
        {
            new SceneLayer("rect", "accent", "rows", 11, 0, 0, 0.4, new double[] { 1, 0.55 }, new double[][] {  }, new double[] { 0, 1 }, 0.5, "rand", "step", new double[][] { new double[] { 0, -0.25, 0, 1, 1, 0, 0 }, new double[] { 0.2, 0.18, 0, 1, 1, 0, 1 }, new double[] { 0.45, -0.08, 0, 1, 1, 0, 0.6 }, new double[] { 0.7, 0.04, 0, 1, 1, 0, 0.9 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0.25, 0, 0, 0 }, 0.7, null, 2),
            new SceneLayer("rect", "spark", "rows", 7, 0, 0, 0.4, new double[] { 0.6, 0.25 }, new double[][] {  }, new double[] { 0.05, 1 }, 0.5, "rand", "step", new double[][] { new double[] { 0, 0.3, 0, 1, 1, 0, 0 }, new double[] { 0.25, -0.1, 0, 1, 1, 0, 1 }, new double[] { 0.6, 0.05, 0, 1, 1, 0, 0.4 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0.4, 0, 0, 0 }, 0.6, 5, 2),
        }),
        ["minecraft-voxel-grove"] = new SceneSpec(560, new SceneLayer[]
        {
            new SceneLayer("rect", "accent", "grid", 9, 0, 0, 0.4, new double[] { 1.02, 1.02 }, new double[][] {  }, new double[] { 0, 1 }, 0.55, "rand", "step", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.02, 0, 0, 1, 1, 0, 1 }, new double[] { 0.98, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, 1, 2),
            new SceneLayer("rect", "bg", "grid", 9, 0, 0, 0.4, new double[] { 0.34, 0.34 }, new double[][] {  }, new double[] { 0, 1 }, 0.55, "rand", "step", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.02, 0, 0, 1, 1, 0, 1 }, new double[] { 0.98, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0.015, 0.015, 0, 0 }, 0.28, 1, 2),
        }),
        ["stardew-harvest"] = new SceneSpec(720, new SceneLayer[]
        {
            new SceneLayer("rect", "warm", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.35, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.22, null, 2),
            new SceneLayer("ellipse", "accent", "scatter", 18, 0, 0, 0.4, new double[] { 0.065, 0.032 }, new double[][] {  }, new double[] { 0, 1 }, 0.4, "rand", "io", new double[][] { new double[] { 0, -0.05, -0.6, 1, 1, 0, 0 }, new double[] { 0.2, 0.04, -0.4, 1, 1, 60, 1 }, new double[] { 0.5, -0.04, -0.05, 1, 1, 140, 1 }, new double[] { 0.8, 0.04, 0.25, 1, 1, 220, 1 }, new double[] { 1, 0, 0.45, 1, 1, 280, 0 } }, false, false, new double[] { 0.1, 0.3, 180, 0.4 }, 1, null, 2),
            new SceneLayer("ellipse", "warm", "scatter", 12, 0, 0, 0.4, new double[] { 0.055, 0.028 }, new double[][] {  }, new double[] { 0, 1 }, 0.4, "rand", "io", new double[][] { new double[] { 0, -0.05, -0.6, 1, 1, 0, 0 }, new double[] { 0.2, 0.04, -0.4, 1, 1, 60, 1 }, new double[] { 0.5, -0.04, -0.05, 1, 1, 140, 1 }, new double[] { 0.8, 0.04, 0.25, 1, 1, 220, 1 }, new double[] { 1, 0, 0.45, 1, 1, 280, 0 } }, false, false, new double[] { 0.1, 0.3, 180, 0.4 }, 1, 4, 2),
        }),
        ["outer-wilds-deep-sky"] = new SceneSpec(880, new SceneLayer[]
        {
            new SceneLayer("ellipse", "#05070c", "rows", 2, 0, 0, 0.4, new double[] { 1.7, 1.3 }, new double[][] {  }, new double[] { 0, 0.75 }, 0, "seq", "io", new double[][] { new double[] { 0, 0.6, 0, 1, 1, 0, 1 }, new double[] { 0.45, 0, 0, 1, 1, 0, 1 }, new double[] { 0.6, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0.6, 0, 1, 1, 0, 1 } }, true, false, new double[] { 0, 0, 0, 0 }, 0.96, null, 2),
            new SceneLayer("ring", "spark", "center", 1, 0, 0, 0.4, new double[] { 0.1, 0.1 }, new double[][] {  }, new double[] { 0.5, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.15, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 14, 14, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 3),
        }),
        ["papers-please-checkpoint"] = new SceneSpec(600, new SceneLayer[]
        {
            new SceneLayer("rect", "text", "rows", 8, 0, 0, 0.4, new double[] { 1, 0.9 }, new double[][] {  }, new double[] { 0, 1 }, 0.35, "seq", "io", new double[][] { new double[] { 0, 0, -0.15, 1, 0.1, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 0.7, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, -0.15, 1, 0.1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.78, null, 2),
            new SceneLayer("frame", "accent", "pts", 1, 0, 0, 0.4, new double[] { 0.42, 0.2 }, new double[][] { new double[] { 0.5, 0.5 } }, new double[] { 0.3, 0.85 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 1.8, 1.8, -10, 0 }, new double[] { 0.25, 0, 0, 1, 1, -8, 1 }, new double[] { 0.75, 0, 0, 1, 1, -8, 1 }, new double[] { 1, 0, 0, 1, 1, -8, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 6),
            new SceneLayer("rect", "accent", "pts", 1, 0, 0, 0.4, new double[] { 0.36, 0.04 }, new double[][] { new double[] { 0.5, 0.5 } }, new double[] { 0.3, 0.85 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 1.8, 1.8, -10, 0 }, new double[] { 0.25, 0, 0, 1, 1, -8, 1 }, new double[] { 0.75, 0, 0, 1, 1, -8, 1 }, new double[] { 1, 0, 0, 1, 1, -8, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["ff7-rebirth-aetherline"] = new SceneSpec(760, new SceneLayer[]
        {
            new SceneLayer("tri", "accent", "ring", 14, 0, 220, 0.75, new double[] { 0.22, 0.3 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "in", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.25, -0.05, 0, 1, 1, 0, 1 }, new double[] { 1, -0.75, 0, 0.1, 0.1, 180, 0 } }, true, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("ellipse", "spark", "center", 1, 0, 0, 0.4, new double[] { 0.25, 0.25 }, new double[][] {  }, new double[] { 0.45, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 3, 3, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["ghost-tsushima-inkwind"] = new SceneSpec(700, new SceneLayer[]
        {
            new SceneLayer("rect", "text", "scatter", 9, 0, 0, 0.4, new double[] { 0.4, 0.006 }, new double[][] {  }, new double[] { 0, 0.9 }, 0.4, "rand", "io", new double[][] { new double[] { 0, -0.7, 0, 0.2, 1, 0, 0 }, new double[] { 0.3, -0.2, 0, 1, 1, 0, 1 }, new double[] { 1, 0.75, 0, 0.4, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.6, 2, 2),
            new SceneLayer("ellipse", "accent", "scatter", 26, 0, 0, 0.4, new double[] { 0.06, 0.026 }, new double[][] {  }, new double[] { 0, 1 }, 0.35, "rand", "io", new double[][] { new double[] { 0, -0.65, 0.08, 1, 1, 0, 0 }, new double[] { 0.2, -0.4, 0, 1, 1, 120, 1 }, new double[] { 0.6, 0.15, -0.05, 1, 1, 300, 1 }, new double[] { 1, 0.7, -0.12, 1, 1, 480, 0 } }, false, false, new double[] { 0.2, 0.25, 180, 0.5 }, 1, null, 2),
        }),
        ["subnautica-pelagic"] = new SceneSpec(760, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.16, null, 2),
            new SceneLayer("ring", "spark", "scatter", 26, 0, 0, 0.4, new double[] { 0.035, 0.035 }, new double[][] {  }, new double[] { 0, 1 }, 0.5, "rand", "out", new double[][] { new double[] { 0, 0, 0.55, 0.5, 0.5, 0, 0 }, new double[] { 0.15, 0, 0.4, 1, 1, 0, 0.9 }, new double[] { 0.7, 0.02, -0.3, 1.05, 1.05, 0, 0.8 }, new double[] { 1, -0.02, -0.6, 1.1, 1.1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0.6 }, 1, null, 1.5),
            new SceneLayer("ellipse", "text", "scatter", 12, 0, 0, 0.4, new double[] { 0.01, 0.01 }, new double[][] {  }, new double[] { 0, 1 }, 0.5, "rand", "out", new double[][] { new double[] { 0, 0, 0.55, 0.5, 0.5, 0, 0 }, new double[] { 0.15, 0, 0.4, 1, 1, 0, 0.9 }, new double[] { 0.7, 0.02, -0.3, 1.05, 1.05, 0, 0.8 }, new double[] { 1, -0.02, -0.6, 1.1, 1.1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.4, 3, 2),
        }),
        ["seasonal-hearthlight"] = new SceneSpec(800, new SceneLayer[]
        {
            new SceneLayer("ellipse", "warm", "center", 4, 0, 0, 0.4, new double[] { 1.6, 1.6 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0.3, 0.3, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1.4, 1.4, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.07, null, 2),
            new SceneLayer("ellipse", "text", "scatter", 34, 0, 0, 0.4, new double[] { 0.014, 0.014 }, new double[][] {  }, new double[] { 0, 1 }, 0.45, "rand", "lin", new double[][] { new double[] { 0, 0, -0.55, 1, 1, 0, 0 }, new double[] { 0.15, 0.01, -0.42, 1, 1, 0, 1 }, new double[] { 0.5, -0.015, -0.05, 1, 1, 0, 1 }, new double[] { 1, 0.015, 0.45, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0.4, 0, 0.6 }, 1, null, 2),
            new SceneLayer("star", "spark", "scatter", 6, 0, 0, 0.4, new double[] { 0.03, 0.03 }, new double[][] {  }, new double[] { 0.2, 1 }, 0.5, "rand", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.5, 0, 0, 1, 1, 45, 1 }, new double[] { 1, 0, 0, 0, 0, 90, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, 6, 2),
        }),
        ["seasonal-lantern-hollow"] = new SceneSpec(900, new SceneLayer[]
        {
            new SceneLayer("ellipse", "warm", "center", 4, 0, 0, 0.4, new double[] { 0.9, 0.9 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, -0.12, 0, 0.4, 0.4, 0, 0 }, new double[] { 0.3, 0.08, 0, 1, 1, 0, 1 }, new double[] { 0.6, -0.05, 0, 1, 1, 0, 0.8 }, new double[] { 1, 0.03, 0, 1.2, 1.2, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.1, null, 2),
            new SceneLayer("tri", "accent", "scatter", 12, 0, 0, 0.4, new double[] { 0.11, 0.045 }, new double[][] {  }, new double[] { 0, 1 }, 0.4, "rand", "lin", new double[][] { new double[] { 0, -0.25, 0.3, 1, 1, 0, 0 }, new double[] { 0.15, -0.18, 0.2, 1, 0.25, 0, 1 }, new double[] { 0.3, -0.1, 0.1, 1, 1, 0, 1 }, new double[] { 0.45, -0.02, 0, 1, 0.25, 0, 1 }, new double[] { 0.6, 0.06, -0.1, 1, 1, 0, 1 }, new double[] { 0.75, 0.14, -0.2, 1, 0.25, 0, 1 }, new double[] { 1, 0.25, -0.35, 1, 1, 0, 0 } }, false, false, new double[] { 0.1, 0.1, 25, 0.4 }, 0.85, null, 2),
        }),
        ["nier-automata-monochrome-relay"] = new SceneSpec(520, new SceneLayer[]
        {
            new SceneLayer("rect", "text", "grid", 11, 0, 0, 0.4, new double[] { 0.94, 0.94 }, new double[][] {  }, new double[] { 0, 1 }, 0.55, "diag", "io", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 1 }, new double[] { 0.45, 0, 0, 1, 1, 0, 1 }, new double[] { 0.55, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 0, 0, 0, 1 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.92, null, 2),
        }),
        ["metroid-prime-visor-protocol"] = new SceneSpec(640, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "rows", 24, 0, 0, 0.4, new double[] { 1, 0.08 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.12, null, 2),
            new SceneLayer("ring", "accent", "center", 3, 0, 0, 0.4, new double[] { 0.6, 0.6 }, new double[][] {  }, new double[] { 0.2, 1 }, 0.4, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0.3, 0.3, 0, 0 }, new double[] { 0.3, 0, 0, 0.8, 0.8, 0, 0.9 }, new double[] { 1, 0, 0, 2.2, 2.2, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 1.5),
            new SceneLayer("frame", "spark", "center", 1, 0, 0, 0.4, new double[] { 0.45, 0.45 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 2.6, 2.6, 45, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 0.75, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 0.85, 0.85, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["control-threshold"] = new SceneSpec(560, new SceneLayer[]
        {
            new SceneLayer("rect", "bg", "cols", 5, 0, 0, 0.4, new double[] { 1.01, 1 }, new double[][] {  }, new double[] { 0, 1 }, 0.3, "mid", "expo", new double[][] { new double[] { 0, 0, -1.05, 1, 1, 0, 1 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 0.6, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 1.05, 1, 1, 0, 1 } }, false, true, new double[] { 0, 0, 0, 0 }, 1, 2, 2),
            new SceneLayer("rect", "accent", "cols", 5, 0, 0, 0.4, new double[] { 0.02, 1 }, new double[][] {  }, new double[] { 0, 1 }, 0.3, "mid", "expo", new double[][] { new double[] { 0, 0, -1.05, 1, 1, 0, 1 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 0.6, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 1.05, 1, 1, 0, 1 } }, false, true, new double[] { 0, 0, 0, 0 }, 1, 2, 2),
        }),
        ["death-stranding-strandline"] = new SceneSpec(700, new SceneLayer[]
        {
            new SceneLayer("rect", "bg", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.3, null, 2),
            new SceneLayer("rect", "spark", "cols", 13, 0, 0, 0.4, new double[] { 0.06, 1 }, new double[][] {  }, new double[] { 0, 1 }, 0.5, "rand", "io", new double[][] { new double[] { 0, 0, -1, 1, 1, 0, 1 }, new double[] { 0.45, 0, -0.05, 1, 1, 0, 1 }, new double[] { 1, 0, 1, 1, 1, 0, 0 } }, false, false, new double[] { 0.02, 0.25, 0, 0 }, 0.75, null, 2),
        }),
        ["hades-2-moonwell"] = new SceneSpec(820, new SceneLayer[]
        {
            new SceneLayer("ring", "spark", "center", 1, 0, 0, 0.4, new double[] { 0.84, 0.84 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "lin", new double[][] { new double[] { 0, 0, 0, 0.6, 0.6, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 0.8 }, new double[] { 1, 0, 0, 1.1, 1.1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 1.5),
            new SceneLayer("diamond", "spark", "ring", 8, 0, 90, 0.42, new double[] { 0.03, 0.06 }, new double[][] {  }, new double[] { 0, 1 }, 0.4, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 0.8, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 0, 0, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("ellipse", "accent", "center", 1, 0, 0, 0.4, new double[] { 0.3, 0.3 }, new double[][] {  }, new double[] { 0.1, 0.95 }, 0, "seq", "lin", new double[][] { new double[] { 0, 0, 0, 0.8, 0.8, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 0.9 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("ellipse", "bg", "center", 1, 0, 0, 0.4, new double[] { 0.3, 0.3 }, new double[][] {  }, new double[] { 0.1, 0.95 }, 0, "seq", "io", new double[][] { new double[] { 0, -0.12, 0, 1, 1, 0, 0 }, new double[] { 0.3, -0.06, 0, 1, 1, 0, 1 }, new double[] { 1, 0.1, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["silksong-scarlet-silk"] = new SceneSpec(600, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "scatter", 9, 0, 0, 0.4, new double[] { 1.6, 0.004 }, new double[][] {  }, new double[] { 0, 0.8 }, 0.5, "rand", "out", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 1 }, new double[] { 0.35, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 50, 0 }, 0.8, null, 2),
            new SceneLayer("para", "accent", "full", 1, -35, 0, 0.4, new double[] { 0.9, 0.03 }, new double[][] {  }, new double[] { 0.15, 0.75 }, 0, "seq", "io", new double[][] { new double[] { 0, -0.8, 0, 0.3, 1, 0, 0 }, new double[] { 0.2, -0.4, 0, 1, 1, 0, 1 }, new double[] { 0.6, 0.4, 0, 1, 1, 0, 1 }, new double[] { 1, 0.8, 0, 0.3, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["portal-2-test-chamber"] = new SceneSpec(620, new SceneLayer[]
        {
            new SceneLayer("ellipse", "accent", "pts", 1, 0, 0, 0.4, new double[] { 0.08, 0.5 }, new double[][] { new double[] { 0.15, 0.5 } }, new double[] { 0, 1 }, 0, "seq", "back", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 0 }, new double[] { 0.25, 0, 0, 1, 1, 0, 1 }, new double[] { 0.75, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 0, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.35, null, 2),
            new SceneLayer("ring", "accent", "pts", 1, 0, 0, 0.4, new double[] { 0.08, 0.5 }, new double[][] { new double[] { 0.15, 0.5 } }, new double[] { 0, 1 }, 0, "seq", "back", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 0 }, new double[] { 0.25, 0, 0, 1, 1, 0, 1 }, new double[] { 0.75, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 0, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 4),
            new SceneLayer("ellipse", "spark", "pts", 1, 0, 0, 0.4, new double[] { 0.08, 0.5 }, new double[][] { new double[] { 0.85, 0.5 } }, new double[] { 0, 1 }, 0, "seq", "back", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 0 }, new double[] { 0.25, 0, 0, 1, 1, 0, 1 }, new double[] { 0.75, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 0, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.35, null, 2),
            new SceneLayer("ring", "spark", "pts", 1, 0, 0, 0.4, new double[] { 0.08, 0.5 }, new double[][] { new double[] { 0.85, 0.5 } }, new double[] { 0, 1 }, 0, "seq", "back", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 0 }, new double[] { 0.25, 0, 0, 1, 1, 0, 1 }, new double[] { 0.75, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 0, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 4),
            new SceneLayer("rect", "text", "pts", 1, 0, 0, 0.4, new double[] { 0.05, 0.08 }, new double[][] { new double[] { 0.15, 0.5 } }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 0.7, 0.7, 0, 1, 1, 180, 1 }, new double[] { 0.72, 0.7, 0, 0, 0, 180, 0 }, new double[] { 1, 0.7, 0, 0, 0, 180, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["bioshock-bathysphere"] = new SceneSpec(760, new SceneLayer[]
        {
            new SceneLayer("rect", "warm", "ring", 16, 0, 25, 0.5, new double[] { 0.9, 0.012 }, new double[][] {  }, new double[] { 0, 1 }, 0.3, "seq", "out", new double[][] { new double[] { 0, -0.3, 0, 0, 1, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0.2, 0, 1, 1, 0, 0 } }, true, false, new double[] { 0, 0, 0, 0 }, 0.5, null, 2),
            new SceneLayer("diamond", "spark", "center", 2, 0, 0, 0.4, new double[] { 0.5, 0.7 }, new double[][] {  }, new double[] { 0, 1 }, 0.3, "rev", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.45, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1.3, 1.3, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.2, null, 2),
        }),
        ["fallout-wasteland-terminal"] = new SceneSpec(560, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 0.8 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0.01, 0.004, 0, 1 }, new double[] { 0.25, 0, 0, 1, 0.004, 0, 1 }, new double[] { 0.55, 0, 0, 1, 1, 0, 0.35 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("rect", "bg", "rows", 50, 0, 0, 0.4, new double[] { 1, 0.4 }, new double[][] {  }, new double[] { 0, 0.9 }, 0, "seq", "lin", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.25, null, 2),
        }),
        ["no-mans-sky-atlas-drift"] = new SceneSpec(760, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "ring", 32, 0, 0, 0.15, new double[] { 0.16, 0.005 }, new double[][] {  }, new double[] { 0, 1 }, 0.35, "rand", "in", new double[][] { new double[] { 0, 0, 0, 0.2, 1, 0, 0 }, new double[] { 0.3, 0.12, 0, 1, 1, 0, 1 }, new double[] { 1, 1, 0, 3, 1, 0, 0 } }, true, false, new double[] { 0, 0, 6, 0.5 }, 1, null, 2),
            new SceneLayer("ellipse", "accent", "center", 1, 0, 0, 0.4, new double[] { 0.2, 0.2 }, new double[][] {  }, new double[] { 0.2, 1 }, 0, "seq", "in", new double[][] { new double[] { 0, 0, 0, 0.2, 0.2, 0, 0 }, new double[] { 0.6, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 8, 8, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.5, null, 2),
        }),
        ["metaphor-refantazio-regalia-manuscript"] = new SceneSpec(680, new SceneLayer[]
        {
            new SceneLayer("rect", "warm", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 0.9 }, 0, "seq", "io", new double[][] { new double[] { 0, 0.5, 0, 0, 1, 0, 1 }, new double[] { 0.45, 0, 0, 1, 1, 0, 1 }, new double[] { 0.55, 0, 0, 1, 1, 0, 1 }, new double[] { 1, -0.5, 0, 0, 1, 0, 1 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.95, null, 2),
            new SceneLayer("rect", "bg", "rows", 9, 0, 0, 0.4, new double[] { 0.6, 0.06 }, new double[][] {  }, new double[] { 0, 0.9 }, 0, "seq", "io", new double[][] { new double[] { 0, 0.5, 0, 0, 1, 0, 1 }, new double[] { 0.45, 0, 0, 1, 1, 0, 1 }, new double[] { 0.55, 0, 0, 1, 1, 0, 1 }, new double[] { 1, -0.5, 0, 0, 1, 0, 1 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.45, null, 2),
        }),
        ["animal-crossing-island-ledger"] = new SceneSpec(680, new SceneLayer[]
        {
            new SceneLayer("ellipse", "accent", "grid", 8, 0, 0, 0.4, new double[] { 1.5, 1.5 }, new double[][] {  }, new double[] { 0, 1 }, 0.5, "diag", "back", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 1 }, new double[] { 0.45, 0, 0, 1, 1, 0, 1 }, new double[] { 0.55, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 0, 0, 0, 1 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["dishonored-dunwall-ledger"] = new SceneSpec(560, new SceneLayer[]
        {
            new SceneLayer("tri", "spark", "scatter", 18, 0, 0, 0.4, new double[] { 0.2, 0.08 }, new double[][] {  }, new double[] { 0, 0.8 }, 0.3, "dist", "in", new double[][] { new double[] { 0, 0.5, 0, 1, 1, 0, 0 }, new double[] { 0.4, 0.2, 0, 1, 1, 60, 1 }, new double[] { 1, 0, 0, 0.2, 0.2, 180, 0 } }, true, false, new double[] { 0, 0, 180, 0.5 }, 0.55, null, 2),
            new SceneLayer("rect", "spark", "pts", 1, 0, 0, 0.4, new double[] { 1, 0.01 }, new double[][] { new double[] { 0.5, 0.5 } }, new double[] { 0.45, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 1 }, new double[] { 0.3, 0, 0, 1, 3, 0, 1 }, new double[] { 1, 0, 0, 1, 0, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["clair-obscur-lumiere-nocturne"] = new SceneSpec(820, new SceneLayer[]
        {
            new SceneLayer("rect", "bg", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.35, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.25, null, 2),
            new SceneLayer("ellipse", "accent", "scatter", 26, 0, 0, 0.4, new double[] { 0.045, 0.07 }, new double[][] {  }, new double[] { 0, 1 }, 0.55, "rand", "out", new double[][] { new double[] { 0, 0, 0.15, 0.4, 0.4, 0, 0 }, new double[] { 0.2, 0, 0.05, 1, 1, 40, 1 }, new double[] { 1, 0.12, -0.55, 0.5, 0.5, 320, 0 } }, false, false, new double[] { 0, 0.2, 180, 0.5 }, 1, null, 2),
            new SceneLayer("ellipse", "warm", "scatter", 14, 0, 0, 0.4, new double[] { 0.04, 0.06 }, new double[][] {  }, new double[] { 0, 1 }, 0.55, "rand", "out", new double[][] { new double[] { 0, 0, 0.15, 0.4, 0.4, 0, 0 }, new double[] { 0.2, 0, 0.05, 1, 1, 40, 1 }, new double[] { 1, 0.12, -0.55, 0.5, 0.5, 320, 0 } }, false, false, new double[] { 0, 0.2, 180, 0.5 }, 1, 4, 2),
        }),
        ["splatoon-3-chromatic-splash"] = new SceneSpec(620, new SceneLayer[]
        {
            new SceneLayer("ellipse", "accent", "scatter", 7, 0, 0, 0.4, new double[] { 0.4, 0.36 }, new double[][] {  }, new double[] { 0, 0.9 }, 0.4, "rand", "back", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 1 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 0.75, 0, 0.01, 1, 1.05, 0, 1 }, new double[] { 1, 0, 0.04, 1, 1.25, 0, 0 } }, false, false, new double[] { 0, 0, 40, 0.5 }, 1, null, 2),
            new SceneLayer("ellipse", "spark", "scatter", 7, 0, 0, 0.4, new double[] { 0.4, 0.36 }, new double[][] {  }, new double[] { 0, 0.9 }, 0.4, "rand", "back", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 1 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 0.75, 0, 0.01, 1, 1.05, 0, 1 }, new double[] { 1, 0, 0.04, 1, 1.25, 0, 0 } }, false, false, new double[] { 0, 0, 40, 0.5 }, 1, 7, 2),
            new SceneLayer("ellipse", "accent", "scatter", 20, 0, 0, 0.4, new double[] { 0.04, 0.04 }, new double[][] {  }, new double[] { 0, 0.9 }, 0.4, "rand", "back", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 1 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 0.75, 0, 0.01, 1, 1.05, 0, 1 }, new double[] { 1, 0, 0.04, 1, 1.25, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, 11, 2),
        }),
        ["balatro-arcade-felt"] = new SceneSpec(640, new SceneLayer[]
        {
            new SceneLayer("rect", "text", "scatter", 7, 0, 0, 0.4, new double[] { 0.16, 0.23 }, new double[][] {  }, new double[] { 0, 1 }, 0.4, "seq", "back", new double[][] { new double[] { 0, 0.7, 0.7, 1, 1, 80, 0 }, new double[] { 0.35, 0, 0, 1, 1, 0, 1 }, new double[] { 0.7, 0, 0, 1, 1, 0, 1 }, new double[] { 1, -0.6, -0.8, 1, 1, -40, 0 } }, false, false, new double[] { 0, 0, 25, 0 }, 0.95, 3, 2),
            new SceneLayer("frame", "accent", "scatter", 7, 0, 0, 0.4, new double[] { 0.14, 0.2 }, new double[][] {  }, new double[] { 0, 1 }, 0.4, "seq", "back", new double[][] { new double[] { 0, 0.7, 0.7, 1, 1, 80, 0 }, new double[] { 0.35, 0, 0, 1, 1, 0, 1 }, new double[] { 0.7, 0, 0, 1, 1, 0, 1 }, new double[] { 1, -0.6, -0.8, 1, 1, -40, 0 } }, false, false, new double[] { 0, 0, 25, 0 }, 1, 3, 3),
        }),
        ["among-us-crew-console"] = new SceneSpec(640, new SceneLayer[]
        {
            new SceneLayer("rect", "text", "cols", 2, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0.5, 0, 1, 1, 0, 1 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 0.6, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0.5, 0, 1, 1, 0, 1 } }, true, false, new double[] { 0, 0, 0, 0 }, 0.5, null, 2),
            new SceneLayer("para", "warm", "cols", 2, 0, 0, 0.4, new double[] { 0.5, 0.06 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0.5, 0, 1, 1, 0, 1 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 0.6, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0.5, 0, 1, 1, 0, 1 } }, true, false, new double[] { 0, 0, 0, 0 }, 0.85, null, 2),
            new SceneLayer("rect", "spark", "pts", 1, 0, 0, 0.4, new double[] { 0.004, 1 }, new double[][] { new double[] { 0.5, 0.5 } }, new double[] { 0, 1 }, 0, "seq", "lin", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 0.6, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["rain-code-neon-dossier"] = new SceneSpec(680, new SceneLayer[]
        {
            new SceneLayer("rect", "accent", "scatter", 44, 12, 0, 0.4, new double[] { 0.004, 0.12 }, new double[][] {  }, new double[] { 0, 1 }, 0.5, "rand", "in", new double[][] { new double[] { 0, 0, -0.6, 1, 1, 0, 0 }, new double[] { 0.15, 0, -0.45, 1, 1, 0, 1 }, new double[] { 1, 0, 0.7, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0.3, 0, 0.4 }, 1, null, 2),
            new SceneLayer("rect", "spark", "scatter", 28, 12, 0, 0.4, new double[] { 0.004, 0.12 }, new double[][] {  }, new double[] { 0, 1 }, 0.5, "rand", "in", new double[][] { new double[] { 0, 0, -0.6, 1, 1, 0, 0 }, new double[] { 0.15, 0, -0.45, 1, 1, 0, 1 }, new double[] { 1, 0, 0.7, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0.3, 0, 0.4 }, 1, 5, 2),
            new SceneLayer("ring", "spark", "scatter", 6, 0, 0, 0.4, new double[] { 0.08, 0.025 }, new double[][] {  }, new double[] { 0.3, 1 }, 0.5, "rand", "out", new double[][] { new double[] { 0, 0, 0, 0.2, 0.2, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 2, 2, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, 9, 1.5),
        }),
        ["umineko-golden-paradox"] = new SceneSpec(860, new SceneLayer[]
        {
            new SceneLayer("ellipse", "warm", "center", 4, 0, 0, 0.4, new double[] { 0.9, 0.9 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0.2, 0.2, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 2, 2, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.1, null, 2),
            new SceneLayer("diamond", "warm", "scatter", 20, 0, 0, 0.4, new double[] { 0.06, 0.085 }, new double[][] {  }, new double[] { 0.1, 1 }, 0.4, "dist", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.15, 0.02, 0, 1, 1, 0, 1 }, new double[] { 0.3, 0.06, -0.02, 0.2, 1, 0, 1 }, new double[] { 0.45, 0.1, -0.04, 1, 1, 0, 1 }, new double[] { 0.6, 0.14, -0.06, 0.2, 1, 0, 1 }, new double[] { 0.75, 0.18, -0.08, 1, 1, 0, 1 }, new double[] { 1, 0.24, -0.1, 0.2, 1, 0, 0 } }, true, false, new double[] { 0.1, 0.1, 30, 0.4 }, 1, null, 2),
            new SceneLayer("star", "spark", "scatter", 8, 0, 0, 0.4, new double[] { 0.03, 0.03 }, new double[][] {  }, new double[] { 0.2, 1 }, 0.5, "rand", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.5, 0, 0, 1, 1, 45, 1 }, new double[] { 1, 0, 0, 0, 0, 90, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, 3, 2),
        }),
        ["higurashi-twilight-cicada"] = new SceneSpec(900, new SceneLayer[]
        {
            new SceneLayer("rect", "accent", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 0.7 }, 0, "seq", "step", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.15, 0, 0, 1, 1, 0, 1 }, new double[] { 0.3, 0, 0, 1, 1, 0, 0.1 }, new double[] { 0.45, 0, 0, 1, 1, 0, 0.8 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.45, null, 2),
            new SceneLayer("rect", "text", "cols", 9, 0, 0, 0.4, new double[] { 0.18, 1.2 }, new double[][] {  }, new double[] { 0.1, 1 }, 0.4, "rand", "io", new double[][] { new double[] { 0, 0, 0.6, 1, 1, 0, 0 }, new double[] { 0.4, 0, 0.1, 1, 1, 0, 0.8 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0.02, 0.1, 0, 0.4 }, 0.6, null, 2),
        }),
        ["red-dead-redemption-2-frontier-journal"] = new SceneSpec(700, new SceneLayer[]
        {
            new SceneLayer("rect", "warm", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.4, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.25, null, 2),
            new SceneLayer("rect", "#0a0a0a", "pts", 1, 0, 0, 0.4, new double[] { 1, 0.24 }, new double[][] { new double[] { 0.5, 0 }, new double[] { 0.5, 1 } }, new double[] { 0, 1 }, 0, "seq", "io", new double[][] { new double[] { 0, 0.15, 0, 1, 1, 0, 1 }, new double[] { 0.35, 0, 0, 1, 1, 0, 1 }, new double[] { 0.7, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0.15, 0, 1, 1, 0, 1 } }, true, false, new double[] { 0, 0, 0, 0 }, 0.96, null, 2),
            new SceneLayer("rect", "text", "scatter", 6, 0, 0, 0.4, new double[] { 0.25, 0.003 }, new double[][] {  }, new double[] { 0.15, 0.9 }, 0.5, "seq", "out", new double[][] { new double[] { 0, -0.1, 0, 0, 1, 0, 1 }, new double[] { 0.5, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 8, 0.3 }, 0.35, null, 2),
        }),
        ["stellar-blade-aether-edge"] = new SceneSpec(420, new SceneLayer[]
        {
            new SceneLayer("rect", "bg", "full", 1, 0, 0, 0.4, new double[] { 1, 1 }, new double[][] {  }, new double[] { 0.2, 0.7 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.2, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.3, null, 2),
            new SceneLayer("rect", "spark", "full", 1, -32, 0, 0.4, new double[] { 1, 0.004 }, new double[][] {  }, new double[] { 0, 1 }, 0, "seq", "expo", new double[][] { new double[] { 0, 0, 0, 0, 1, 0, 1 }, new double[] { 0.35, 0, 0, 1, 1, 0, 1 }, new double[] { 0.6, 0, 0, 1, 6, 0, 0.6 }, new double[] { 1, 0, 0, 1, 12, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
            new SceneLayer("diamond", "spark", "scatter", 12, 0, 0, 0.4, new double[] { 0.012, 0.04 }, new double[][] {  }, new double[] { 0.25, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.1, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0.25, 0, 0.3, 0.3, 0, 0 } }, true, false, new double[] { 0, 0, 60, 0.5 }, 1, null, 2),
        }),
        ["pragmata-lunar-handshake"] = new SceneSpec(600, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "grid", 12, 0, 0, 0.4, new double[] { 0.84, 0.84 }, new double[][] {  }, new double[] { 0, 1 }, 0.6, "rand", "step", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.15, 0, 0, 1, 1, 0, 1 }, new double[] { 0.7, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.22, null, 2),
            new SceneLayer("frame", "spark", "grid", 12, 0, 0, 0.4, new double[] { 0.84, 0.84 }, new double[][] {  }, new double[] { 0, 1 }, 0.6, "diag", "step", new double[][] { new double[] { 0, 0, 0, 1, 1, 0, 0 }, new double[] { 0.15, 0, 0, 1, 1, 0, 1 }, new double[] { 0.7, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 0.7, null, 1),
        }),
        ["zenless-zone-zero-new-eridu-tape"] = new SceneSpec(480, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "rows", 5, 0, 0, 0.4, new double[] { 1, 0.18 }, new double[][] {  }, new double[] { 0, 1 }, 0.3, "rand", "lin", new double[][] { new double[] { 0, 0, 0.3, 1, 1, 0, 0 }, new double[] { 0.2, 0, 0.1, 1, 1, 0, 1 }, new double[] { 0.8, 0, -0.15, 1, 1, 0, 1 }, new double[] { 1, 0, -0.3, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0.1, 0, 0 }, 0.55, 2, 2),
            new SceneLayer("rect", "accent", "rows", 5, 0, 0, 0.4, new double[] { 1, 0.18 }, new double[][] {  }, new double[] { 0, 1 }, 0.3, "rand", "lin", new double[][] { new double[] { 0, 0.012, 0.3, 1, 1, 0, 0 }, new double[] { 0.2, 0.012, 0.1, 1, 1, 0, 1 }, new double[] { 0.8, 0.012, -0.15, 1, 1, 0, 1 }, new double[] { 1, 0.012, -0.3, 1, 1, 0, 0 } }, false, false, new double[] { 0, 0.1, 0, 0 }, 0.55, 2, 2),
            new SceneLayer("para", "accent", "center", 1, 0, 0, 0.4, new double[] { 0.5, 0.12 }, new double[][] {  }, new double[] { 0.15, 1 }, 0, "seq", "back", new double[][] { new double[] { 0, 0, 0, 1.6, 1.6, -8, 0 }, new double[] { 0.3, 0, 0, 1, 1, -6, 1 }, new double[] { 0.8, 0, 0, 1, 1, -6, 1 }, new double[] { 1, 0, 0, 1, 1, -6, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
        ["honkai-star-rail-astral-passage"] = new SceneSpec(680, new SceneLayer[]
        {
            new SceneLayer("rect", "spark", "scatter", 30, 0, 0, 0.4, new double[] { 0.35, 0.006 }, new double[][] {  }, new double[] { 0, 1 }, 0.5, "rand", "io", new double[][] { new double[] { 0, 0.75, 0, 0.2, 1, 0, 0 }, new double[] { 0.3, 0.3, 0, 1, 1, 0, 1 }, new double[] { 1, -0.85, 0, 0.4, 1, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0.6 }, 1, null, 2),
            new SceneLayer("star", "warm", "scatter", 9, 0, 0, 0.4, new double[] { 0.035, 0.035 }, new double[][] {  }, new double[] { 0.3, 1 }, 0.5, "rand", "out", new double[][] { new double[] { 0, 0, 0, 0, 0, 0, 0 }, new double[] { 0.5, 0, 0, 1, 1, 45, 1 }, new double[] { 1, 0, 0, 0, 0, 90, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, 4, 2),
            new SceneLayer("ring", "accent", "center", 1, 0, 0, 0.4, new double[] { 0.3, 0.3 }, new double[][] {  }, new double[] { 0.5, 1 }, 0, "seq", "out", new double[][] { new double[] { 0, 0, 0, 0.2, 0.2, 0, 0 }, new double[] { 0.3, 0, 0, 1, 1, 0, 1 }, new double[] { 1, 0, 0, 2.5, 2.5, 0, 0 } }, false, false, new double[] { 0, 0, 0, 0 }, 1, null, 2),
        }),
    };
}

public sealed record SceneSpec(int Ms, SceneLayer[] Layers);
public sealed record SceneLayer(string Shape, string Color, string Layout, int N, double Angle, double Spin, double R, double[] Size, double[][] Pts,
    double[] At, double Stagger, string Order, string Ease, double[][] K, bool Radial, bool Alt, double[] Jit, double Alpha, int? Seed, double Sw);
