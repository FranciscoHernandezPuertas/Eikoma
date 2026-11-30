using Avalonia.Media;

namespace AbAv1Gui.Desktop.Services;

/// <summary>
/// Definición de un tema — port literal de css/temas.css (paridad total de colores
/// con la web). Cada tema aplica: fondo, tarjeta, texto, primario, primario-variante,
/// hover y borde, además de si es oscuro (para el variante base de Avalonia/SukiUI).
/// </summary>
public sealed record VineTheme(
    string Key,
    string Label,
    string Group,
    string Icon,
    bool IsDark,
    string Background,
    string CardBackground,
    string Text,
    string Primary,
    string PrimaryVariant,
    string Hover,
    string Border);

/// <summary>Catálogo de temas (misma lista, orden, etiquetas e iconos que js/themeManager.js).</summary>
public static class VineThemes
{
    public const string SystemKey = "system";
    /// <summary>Tema con decoración propia (ThemeService.ApplyPhantomDecor); misma clave que web y Android.</summary>
    public const string PhantomKey = "phantom";
    /// <summary>Blue Hour (Temáticos): decoración en ThemeService.ApplyPhantomDecor; misma clave que web y Android.</summary>
    public const string BlueHourKey = "p3r-blue-hour";
    /// <summary>Signal Mist (Temáticos): decoración en ThemeService.ApplyPhantomDecor; misma clave que web y Android.</summary>
    public const string SignalMistKey = "p4r-signal-mist";
    /// <summary>Astral Atlas (Temáticos, claro): decoración en ThemeService; misma clave que web y Android.</summary>
    public const string AstralAtlasKey = "genshin-astral-atlas";
    /// <summary>Wilds (Temáticos, claro): decoración en ThemeService; misma clave que web y Android.</summary>
    public const string WildsKey = "zelda-botw-wilds";
    /// <summary>Skyward (Temáticos, oscuro): decoración en ThemeService; misma clave que web y Android.</summary>
    public const string SkywardKey = "zelda-totk-skyward";
    /// <summary>Frontier, Wayfarer y Verdict (Temáticos, oscuros): decoración en ThemeService; mismas claves que web y Android.</summary>
    public const string FrontierKey = "jedi-fallen-order-frontier";
    public const string WayfarerKey = "jedi-survivor-wayfarer";
    public const string VerdictKey = "danganronpa-v3-verdict";
    /// <summary>Neon Circuit y Deep Sky (oscuros), Voxel Grove y Harvest (claros): mismas claves que web y Android.</summary>
    public const string NeonCircuitKey = "cyberpunk-2077-neon-circuit";
    public const string VoxelGroveKey = "minecraft-voxel-grove";
    public const string HarvestKey = "stardew-harvest";
    public const string DeepSkyKey = "outer-wilds-deep-sky";
    /// <summary>Checkpoint e Inkwind (claros), Aetherline y Pelagic (oscuros): mismas claves que web y Android.</summary>
    public const string CheckpointKey = "papers-please-checkpoint";
    public const string AetherlineKey = "ff7-rebirth-aetherline";
    public const string InkwindKey = "ghost-tsushima-inkwind";
    public const string PelagicKey = "subnautica-pelagic";
    /// <summary>Estacionales Hearthlight (Navidad) y Lantern Hollow (Halloween), oscuros: grupo Estacionales con la gramática de los Temáticos.</summary>
    public const string HearthlightKey = "seasonal-hearthlight";
    public const string LanternHollowKey = "seasonal-lantern-hollow";
    /// <summary>Monochrome Relay y Threshold (claros), Visor Protocol, Strandline y Moonwell (oscuros): mismas claves que web y Android.</summary>
    public const string MonochromeRelayKey = "nier-automata-monochrome-relay";
    public const string VisorProtocolKey = "metroid-prime-visor-protocol";
    public const string ThresholdKey = "control-threshold";
    public const string StrandlineKey = "death-stranding-strandline";
    public const string MoonwellKey = "hades-2-moonwell";
    /** Test Chamber y Atlas Drift (claros), Scarlet Silk, Bathysphere y Wasteland Terminal (oscuros): mismas claves que web y Android. */
    public const string ScarletSilkKey = "silksong-scarlet-silk";
    public const string TestChamberKey = "portal-2-test-chamber";
    public const string BathysphereKey = "bioshock-bathysphere";
    public const string WastelandTerminalKey = "fallout-wasteland-terminal";
    public const string AtlasDriftKey = "no-mans-sky-atlas-drift";
    /** Regalia Manuscript e Island Ledger (claros), Dunwall Ledger, Lumière Nocturne y Chromatic Splash (oscuros): mismas claves que web y Android. */
    public const string RegaliaManuscriptKey = "metaphor-refantazio-regalia-manuscript";
    public const string IslandLedgerKey = "animal-crossing-island-ledger";
    public const string DunwallLedgerKey = "dishonored-dunwall-ledger";
    public const string LumiereNocturneKey = "clair-obscur-lumiere-nocturne";
    public const string ChromaticSplashKey = "splatoon-3-chromatic-splash";
    /** Arcade Felt, Crew Console, Neon Dossier y Golden Paradox (oscuros), Twilight Cicada y Frontier Journal (claros): mismas claves que web y Android. */
    public const string ArcadeFeltKey = "balatro-arcade-felt";
    public const string CrewConsoleKey = "among-us-crew-console";
    public const string NeonDossierKey = "rain-code-neon-dossier";
    public const string GoldenParadoxKey = "umineko-golden-paradox";
    public const string TwilightCicadaKey = "higurashi-twilight-cicada";
    public const string FrontierJournalKey = "red-dead-redemption-2-frontier-journal";
    /** Aether Edge, New Eridu Tape y Astral Passage (oscuros) y Lunar Handshake (claro): mismas claves que web y Android. */
    public const string AetherEdgeKey = "stellar-blade-aether-edge";
    public const string LunarHandshakeKey = "pragmata-lunar-handshake";
    public const string NewEriduTapeKey = "zenless-zone-zero-new-eridu-tape";
    public const string AstralPassageKey = "honkai-star-rail-astral-passage";

    /// <summary>Temas del grupo Temáticos: comparten la intensidad Sutil/Expresivo.</summary>
    public static bool IsThematic(string? key) =>
        key is PhantomKey or BlueHourKey or SignalMistKey or AstralAtlasKey or WildsKey or SkywardKey
            or FrontierKey or WayfarerKey or VerdictKey
            or NeonCircuitKey or VoxelGroveKey or HarvestKey or DeepSkyKey
            or CheckpointKey or AetherlineKey or InkwindKey or PelagicKey
            or HearthlightKey or LanternHollowKey
            or MonochromeRelayKey or VisorProtocolKey or ThresholdKey or StrandlineKey or MoonwellKey
            or ScarletSilkKey or TestChamberKey or BathysphereKey or WastelandTerminalKey or AtlasDriftKey
            or RegaliaManuscriptKey or IslandLedgerKey or DunwallLedgerKey or LumiereNocturneKey or ChromaticSplashKey
            or ArcadeFeltKey or CrewConsoleKey or NeonDossierKey or GoldenParadoxKey or TwilightCicadaKey or FrontierJournalKey
            or AetherEdgeKey or LunarHandshakeKey or NewEriduTapeKey or AstralPassageKey;

    /// <summary>
    /// Color de los temas de la web: `#RRGGBB` o `#RRGGBBAA` (estilo CSS, alfa al
    /// final). Avalonia lee 8 dígitos como `#AARRGGBB`, así que aquí se reordena:
    /// sin esto `#ffffff19` (blanco al 10 %) salía como amarillo opaco.
    /// </summary>
    public static Color ParseColor(string hex)
    {
        var text = hex.Trim().TrimStart('#');
        if (text.Length == 8)
        {
            var r = Convert.ToByte(text[..2], 16);
            var g = Convert.ToByte(text[2..4], 16);
            var b = Convert.ToByte(text[4..6], 16);
            var a = Convert.ToByte(text[6..8], 16);
            return Color.FromArgb(a, r, g, b);
        }
        return Color.Parse(hex);
    }

    public static readonly VineTheme[] All =
    {
        // Base
        new("light", "Claro", "Base", "☀️", false, "#f5f5f5", "#ffffff", "#333333", "#0f764a", "#17a065", "#0f764a19", "#00000019"),
        new("dark", "Oscuro", "Base", "🌙", true, "#121212", "#1e1e1e", "#ffffff", "#34c77b", "#5fdc9a", "#34c77b19", "#ffffff19"),
        new("gray", "Discord", "Base", "🌤️", true, "#36393f", "#40444b", "#dcddde", "#7289da", "#8aa6e1", "#7289da26", "#ffffff26"),
        new("black", "AMOLED", "Base", "🌑", true, "#000000", "#111111", "#ffffff", "#34c77b", "#7be3ab", "#34c77b26", "#ffffff26"),
        // Naturales
        new("sakura", "Sakura", "Naturales", "🌸", false, "#fff5f5", "#ffebee", "#d81b60", "#ff4081", "#f50057", "#ff408119", "#d81b6019"),
        new("momiji", "Momiji", "Naturales", "🍁", false, "#ffebee", "#ffcdd2", "#c62828", "#ef5350", "#e53935", "#ef535019", "#c6282819"),
        new("matsu", "Matsu", "Naturales", "🌲", false, "#e8f5e9", "#c8e6c9", "#2e7d32", "#4caf50", "#43a047", "#4caf5019", "#2e7d3219"),
        new("umi", "Umi", "Naturales", "🌊", false, "#e3f2fd", "#bbdefb", "#1976d2", "#2196f3", "#1e88e5", "#2196f319", "#1976d219"),
        // Tradicionales
        new("fuji", "Fuji", "Tradicionales", "⛰️", false, "#eceff1", "#cfd8dc", "#455a64", "#607d8b", "#546e7a", "#607d8b19", "#455a6419"),
        new("zen", "Zen", "Tradicionales", "🪨", false, "#fafafa", "#f5f5f5", "#424242", "#757575", "#616161", "#75757519", "#42424219"),
        new("dojo", "Dojo", "Tradicionales", "🥋", false, "#f0e6d2", "#e8dcc0", "#3d3226", "#a0522d", "#8b4513", "#a0522d19", "#3d322619"),
        new("chashitsu", "Chashitsu", "Tradicionales", "🍵", false, "#f3e5f5", "#e1bee7", "#7b1fa2", "#9c27b0", "#8e24aa", "#9c27b019", "#7b1fa219"),
        // Estacionales
        new("haru", "Haru", "Estacionales", "🌱", false, "#f1f8e9", "#dcedc8", "#558b2f", "#8bc34a", "#7cb342", "#8bc34a19", "#558b2f19"),
        new("natsumatusi", "Natsu", "Estacionales", "🎋", false, "#fffde7", "#fff9c4", "#f9a825", "#ffd600", "#ffc400", "#ffd60019", "#f9a82519"),
        new("aki", "Aki", "Estacionales", "🍂", false, "#fff3e0", "#ffe0b2", "#ef6c00", "#ff9800", "#f57c00", "#ff980019", "#ef6c0019"),
        new("fuyu", "Fuyu", "Estacionales", "❄️", false, "#e8eaf6", "#c5cae9", "#303f9f", "#3f51b5", "#3949ab", "#3f51b519", "#303f9f19"),
        new(HearthlightKey, "Hearthlight", "Estacionales", "🕯️", true, "#13231d", "#1d3429", "#f1e9d8", "#dcbd7e", "#e0868e", "#dcbd7e1a", "#dcbd7e3d"),
        new(LanternHollowKey, "Lantern Hollow", "Estacionales", "🏮", true, "#18151f", "#272133", "#eee5d5", "#e6a84c", "#d9925f", "#e6a84c1a", "#b8afbf38"),
        // Urbanos
        new("tokyoNight", "Tokyo Night", "Urbanos", "🌃", true, "#1a1b26", "#24283b", "#a9b1d6", "#7aa2f7", "#7dcfff", "#7aa2f719", "#a9b1d619"),
        new("akihabara", "Akihabara", "Urbanos", "🎮", true, "#2b2b2b", "#333333", "#00ff00", "#ff00ff", "#00ffff", "#ff00ff19", "#00ff0019"),
        new("shinjuku", "Shinjuku", "Urbanos", "🌆", true, "#000000", "#1a1a1a", "#ffffff", "#ff0066", "#ff3385", "#ff006619", "#ffffff19"),
        new("harajuku", "Harajuku", "Urbanos", "🎨", false, "#fce4ec", "#f8bbd0", "#c2185b", "#ec407a", "#e91e63", "#ec407a19", "#c2185b19"),
        // Artísticos
        new("ukiyoe", "Ukiyo-e", "Artísticos", "🗾", false, "#d7ccc8", "#bcaaa4", "#4e342e", "#795548", "#6d4c41", "#79554819", "#4e342e19"),
        new("suminagashi", "Suminagashi", "Artísticos", "🌊", false, "#eceff1", "#cfd8dc", "#263238", "#607d8b", "#546e7a", "#607d8b19", "#26323819"),
        new("origami", "Origami", "Artísticos", "📄", false, "#f5f5f5", "#e0e0e0", "#424242", "#9e9e9e", "#757575", "#9e9e9e19", "#42424219"),
        new("kintsugi", "Kintsugi", "Artísticos", "⚱️", true, "#3e2723", "#4e342e", "#d7ccc8", "#ffd700", "#daa520", "#ffd70019", "#d7ccc819"),
        // Temáticos (inspirados en obras concretas)
        new(PhantomKey, "Phantom", "Temáticos", "🎭", true, "#0e0e12", "#1c1b22", "#f4f1ec", "#ff3347", "#ff6b78", "#ff334724", "#f4f1ec24"),
        new(BlueHourKey, "Blue Hour", "Temáticos", "🫧", true, "#0f1a2e", "#1a2b47", "#eaf4fa", "#55c8e8", "#8fddf2", "#55c8e81f", "#a9bdcc2e"),
        new(SignalMistKey, "Signal Mist", "Temáticos", "📺", true, "#17191a", "#262b29", "#f1e7cc", "#d6a936", "#e6c46a", "#d6a9361f", "#a7b0a333"),
        new(AstralAtlasKey, "Astral Atlas", "Temáticos", "✨", false, "#f4f0e5", "#fbf8f1", "#29343a", "#2f6f8c", "#6fabc5", "#2f6f8c14", "#b99a5557"),
        new(WildsKey, "Wilds", "Temáticos", "🧭", false, "#f2f1e7", "#faf9f3", "#303a37", "#4c6a45", "#78966a", "#4c6a4514", "#5f829447"),
        new(SkywardKey, "Skyward", "Temáticos", "🪐", true, "#11262c", "#1c3437", "#e8e4d5", "#4fbf9c", "#82c9a7", "#4fbf9c1f", "#c8a96a3d"),
        new(FrontierKey, "Frontier", "Temáticos", "🛰️", true, "#171d22", "#222c33", "#e5e9e7", "#e08a4a", "#d9b56e", "#e08a4a1f", "#8fb0c438"),
        new(WayfarerKey, "Wayfarer", "Temáticos", "🏕️", true, "#121e2b", "#1d2b3a", "#e7e4d9", "#c8a878", "#b98f5e", "#c8a8781f", "#b98f5e42"),
        new(VerdictKey, "Verdict", "Temáticos", "⚖️", true, "#111316", "#202426", "#f2f1e9", "#b7d92b", "#e0c64a", "#b7d92b1f", "#f2f1e933"),
        new(NeonCircuitKey, "Neon Circuit", "Temáticos", "🔌", true, "#0b0f12", "#171f24", "#e6ecec", "#f0d52b", "#52c7cf", "#f0d52b1a", "#52c7cf3d"),
        new(VoxelGroveKey, "Voxel Grove", "Temáticos", "🧱", false, "#f0ebdd", "#faf7ee", "#29312c", "#486f3e", "#719a4d", "#486f3e1a", "#29312c3d"),
        new(HarvestKey, "Harvest", "Temáticos", "🌾", false, "#f3e8d0", "#fbf4e2", "#3f372f", "#8a5426", "#496b49", "#8a54261a", "#8a54264d"),
        new(DeepSkyKey, "Deep Sky", "Temáticos", "🔭", true, "#0f1722", "#1a2433", "#e7e1d1", "#e59a54", "#d6b46b", "#e59a541c", "#e7e1d129"),
        new(CheckpointKey, "Checkpoint", "Temáticos", "🛂", false, "#e4dfcd", "#f1eddd", "#292d2b", "#983a32", "#4f5d4f", "#983a3217", "#292d2b4d"),
        new(AetherlineKey, "Aetherline", "Temáticos", "💠", true, "#0e182b", "#182a41", "#e7f0f2", "#62c4d8", "#6fc3a3", "#62c4d81a", "#62c4d838"),
        new(InkwindKey, "Inkwind", "Temáticos", "🖌️", false, "#efe8d8", "#f8f3e7", "#222521", "#a63a2c", "#59624e", "#22252112", "#22252133"),
        new(PelagicKey, "Pelagic", "Temáticos", "🤿", true, "#071b28", "#103044", "#f0f8fa", "#f5a05b", "#68d6e5", "#68d6e51a", "#68d6e542"),
        new(MonochromeRelayKey, "Monochrome Relay", "Temáticos", "📼", false, "#d9d6c6", "#e8e5d7", "#2f322d", "#45453c", "#5f6357", "#45453c14", "#2f322d47"),
        new(VisorProtocolKey, "Visor Protocol", "Temáticos", "🛸", true, "#071923", "#0e2a36", "#e0f5f2", "#63cfcb", "#e5a052", "#63cfcb1a", "#63cfcb47"),
        new(ThresholdKey, "Threshold", "Temáticos", "🚪", false, "#f2f0eb", "#fcfcfa", "#1d1d1d", "#b8232c", "#5f5f5a", "#1d1d1d0f", "#1d1d1d38"),
        new(StrandlineKey, "Strandline", "Temáticos", "📦", true, "#081722", "#0f2637", "#e3f1f6", "#59c5e0", "#e2aa6a", "#59c5e01a", "#59c5e03d"),
        new(MoonwellKey, "Moonwell", "Temáticos", "🌙", true, "#101c1b", "#172a28", "#f1eadb", "#d1b273", "#a1d3b3", "#d1b2731a", "#d1b27342"),
        new(ScarletSilkKey, "Scarlet Silk", "Temáticos", "🧵", true, "#171923", "#251c27", "#ece2d4", "#de6b80", "#bd9a78", "#de6b801a", "#de6b803d"),
        new(TestChamberKey, "Test Chamber", "Temáticos", "🧪", false, "#f3f4f2", "#ffffff", "#222c32", "#a8530c", "#1d6c92", "#a8530c14", "#222c3233"),
        new(BathysphereKey, "Bathysphere", "Temáticos", "⚓", true, "#0e2628", "#153437", "#f1e8d6", "#d6a96a", "#7cc1b6", "#d6a96a1a", "#d6a96a47"),
        new(WastelandTerminalKey, "Wasteland Terminal", "Temáticos", "📟", true, "#091a15", "#0f241d", "#d2f2d3", "#79db91", "#e0b36b", "#79db9117", "#79db9142"),
        new(AtlasDriftKey, "Atlas Drift", "Temáticos", "🪐", false, "#f1f1ec", "#fcfcfa", "#24334a", "#b23f41", "#22747b", "#b23f4112", "#24334a2e"),
        new(RegaliaManuscriptKey, "Regalia Manuscript", "Temáticos", "📜", false, "#eee8d8", "#f9f5ea", "#1f2a4c", "#2f5e8c", "#7d5e22", "#2f5e8c14", "#1f2a4c38"),
        new(IslandLedgerKey, "Island Ledger", "Temáticos", "🏝️", false, "#fff7e7", "#fffdf6", "#2f4f4f", "#2a7466", "#a4521b", "#75beb029", "#2f4f4f29"),
        new(DunwallLedgerKey, "Dunwall Ledger", "Temáticos", "🗝️", true, "#1c2223", "#292725", "#e6dcc8", "#cd8c62", "#a7aea2", "#cd8c621a", "#d9c5a238"),
        new(LumiereNocturneKey, "Lumière Nocturne", "Temáticos", "🎨", true, "#151b22", "#221f27", "#ede3cf", "#cda872", "#9ea8c1", "#cda87217", "#cda87238"),
        new(ChromaticSplashKey, "Chromatic Splash", "Temáticos", "🎯", true, "#161521", "#1e1b2a", "#f5f5ef", "#e7e459", "#cc8ef5", "#e7e45914", "#f5f5ef29"),
        new(ArcadeFeltKey, "Arcade Felt", "Temáticos", "🃏", true, "#10302b", "#1b3f38", "#ece6d2", "#e2c47b", "#c48ad3", "#e2c47b17", "#ece6d229"),
        new(CrewConsoleKey, "Crew Console", "Temáticos", "🛰️", true, "#13212f", "#1f3346", "#e6eef0", "#74c9d0", "#f4dd8d", "#74c9d017", "#e6eef029"),
        new(NeonDossierKey, "Neon Dossier", "Temáticos", "🔎", true, "#14142a", "#201d36", "#ebe7f5", "#5cc0d4", "#c58ad6", "#5cc0d417", "#ebe7f529"),
        new(GoldenParadoxKey, "Golden Paradox", "Temáticos", "🦋", true, "#16131a", "#241c25", "#f0e6d5", "#d8ae63", "#d56b79", "#d8ae6317", "#f0e6d529"),
        new(TwilightCicadaKey, "Twilight Cicada", "Temáticos", "🌾", false, "#f2e9d5", "#fbf6ea", "#263a31", "#2f5a45", "#8c4a52", "#2f5a4514", "#263a3133"),
        new(FrontierJournalKey, "Frontier Journal", "Temáticos", "📓", false, "#efe3ca", "#fbf4e4", "#2b2520", "#94452f", "#555c46", "#94452f14", "#2b252033"),
        new(AetherEdgeKey, "Aether Edge", "Temáticos", "💠", true, "#111923", "#1f2835", "#e6e8f0", "#b9a6e8", "#6bc3c9", "#b9a6e817", "#e6e8f029"),
        new(LunarHandshakeKey, "Lunar Handshake", "Temáticos", "🌙", false, "#e8edf0", "#f8fafb", "#1e2c3c", "#1a6f96", "#9a5a10", "#1a6f9614", "#1e2c3c33"),
        new(NewEriduTapeKey, "New Eridu Tape", "Temáticos", "📼", true, "#17191c", "#26282e", "#f3f1e9", "#f2d94e", "#9fda7e", "#f2d94e17", "#f3f1e929"),
        new(AstralPassageKey, "Astral Passage", "Temáticos", "🎫", true, "#11172d", "#1d2643", "#f2ebd9", "#8ab5d7", "#d3b77f", "#8ab5d717", "#f2ebd929"),
    };

    /// <summary>
    /// Modo alternativo de cada Temático (paridad con css/temas.css, data-thematic-mode).
    /// Mismo Key: la gramática del tema se conserva y solo cambian la paleta y las tintas.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, VineTheme> Alternates = new Dictionary<string, VineTheme>
    {
        [PhantomKey] = new(PhantomKey, "Phantom", "Temáticos", "🎭", false, "#f4f1ec", "#ffffff", "#0e0e12", "#c8102e", "#e0303f", "#c8102e1a", "#0e0e1224"),
        [BlueHourKey] = new(BlueHourKey, "Blue Hour", "Temáticos", "🫧", false, "#e4eff6", "#f6fafc", "#0b1626", "#0b6a89", "#2a8fb0", "#0b6a891a", "#0b6a8938"),
        [SignalMistKey] = new(SignalMistKey, "Signal Mist", "Temáticos", "📺", false, "#ebe5d4", "#f8f3e6", "#1d211f", "#7a580c", "#9a7418", "#7a580c1a", "#4f41343d"),
        [AstralAtlasKey] = new(AstralAtlasKey, "Astral Atlas", "Temáticos", "✨", true, "#131a23", "#1c2632", "#ece4d0", "#7fc0dc", "#a8d6ea", "#7fc0dc1f", "#c9ad6a4d"),
        [WildsKey] = new(WildsKey, "Wilds", "Temáticos", "🧭", true, "#1a2221", "#252f2d", "#ece8da", "#a9c79a", "#c3dbb6", "#a9c79a1f", "#a9c79a38"),
        [SkywardKey] = new(SkywardKey, "Skyward", "Temáticos", "🪐", false, "#e6eee8", "#f6faf6", "#10232a", "#1d735c", "#2f9a7c", "#1d735c1a", "#8a6a2c4d"),
        [FrontierKey] = new(FrontierKey, "Frontier", "Temáticos", "🛰️", false, "#e6e9e7", "#f6f7f5", "#171d22", "#9a4a12", "#b8651f", "#9a4a121a", "#3f617842"),
        [WayfarerKey] = new(WayfarerKey, "Wayfarer", "Temáticos", "🏕️", false, "#ece7db", "#f9f6ee", "#121e2b", "#75511f", "#8a6234", "#75511f1a", "#8a623447"),
        [VerdictKey] = new(VerdictKey, "Verdict", "Temáticos", "⚖️", false, "#f2f1e9", "#ffffff", "#111316", "#4a6400", "#7a6500", "#4a64001a", "#11131638"),
        [NeonCircuitKey] = new(NeonCircuitKey, "Neon Circuit", "Temáticos", "🔌", false, "#e8ebea", "#f7f8f7", "#0b0f12", "#6a5a00", "#0f6e77", "#6a5a001a", "#0f6e7747"),
        [VoxelGroveKey] = new(VoxelGroveKey, "Voxel Grove", "Temáticos", "🧱", true, "#1c221e", "#28302a", "#ece8da", "#8fc46a", "#b4d98f", "#8fc46a1f", "#ece8da33"),
        [HarvestKey] = new(HarvestKey, "Harvest", "Temáticos", "🌾", true, "#241d18", "#31271f", "#f3e8d0", "#e0a868", "#9cc487", "#e0a8681f", "#e0a86847"),
        [DeepSkyKey] = new(DeepSkyKey, "Deep Sky", "Temáticos", "🔭", false, "#ece6d6", "#f8f4e8", "#111c29", "#96490f", "#7a5a12", "#96490f1a", "#111c2933"),
        [CheckpointKey] = new(CheckpointKey, "Checkpoint", "Temáticos", "🛂", true, "#1d201e", "#292d2b", "#e4dfcd", "#e58d83", "#a9b5a3", "#e58d831c", "#e4dfcd3d"),
        [AetherlineKey] = new(AetherlineKey, "Aetherline", "Temáticos", "💠", false, "#e6eef1", "#f6fafb", "#101c32", "#0d6578", "#1c6b52", "#0d657817", "#0d65783d"),
        [InkwindKey] = new(InkwindKey, "Inkwind", "Temáticos", "🖌️", true, "#1a1c19", "#252822", "#efe8d8", "#e67d70", "#a9b596", "#efe8d814", "#efe8d82e"),
        [PelagicKey] = new(PelagicKey, "Pelagic", "Temáticos", "🤿", false, "#dcecf0", "#f2f9fb", "#06283a", "#964706", "#0a6475", "#0a647517", "#0a647547"),
        [MonochromeRelayKey] = new(MonochromeRelayKey, "Monochrome Relay", "Temáticos", "📼", true, "#1c1d1a", "#272824", "#dedac8", "#d8d3bd", "#a6a995", "#d8d3bd14", "#dedac838"),
        [VisorProtocolKey] = new(VisorProtocolKey, "Visor Protocol", "Temáticos", "🛸", false, "#dbe8ea", "#f1f7f7", "#0a2430", "#0b6567", "#9a5413", "#0b656717", "#0a24303d"),
        [ThresholdKey] = new(ThresholdKey, "Threshold", "Temáticos", "🚪", true, "#131313", "#1d1d1d", "#eceae5", "#f0545c", "#a8a8a2", "#eceae50f", "#eceae533"),
        [StrandlineKey] = new(StrandlineKey, "Strandline", "Temáticos", "📦", false, "#e2ecf0", "#f5f9fb", "#0b2232", "#0a6680", "#8f5a17", "#0a668014", "#0b223238"),
        [MoonwellKey] = new(MoonwellKey, "Moonwell", "Temáticos", "🌙", false, "#e8e5da", "#f7f4ec", "#1a2624", "#7a5a1c", "#2f6b4b", "#7a5a1c17", "#1a262438"),
        [ScarletSilkKey] = new(ScarletSilkKey, "Scarlet Silk", "Temáticos", "🧵", false, "#f1ebe3", "#fbf7f1", "#271b24", "#9b2c43", "#7c5a35", "#9b2c4314", "#271b2438"),
        [TestChamberKey] = new(TestChamberKey, "Test Chamber", "Temáticos", "🧪", true, "#182025", "#212a30", "#e9eeee", "#f0a254", "#5cb7e2", "#f0a2541a", "#e9eeee2e"),
        [BathysphereKey] = new(BathysphereKey, "Bathysphere", "Temáticos", "⚓", false, "#ebe5d5", "#f8f4e9", "#10292a", "#7a5418", "#1d6a60", "#7a541817", "#10292a38"),
        [WastelandTerminalKey] = new(WastelandTerminalKey, "Wasteland Terminal", "Temáticos", "📟", false, "#e7e9dc", "#f5f6ee", "#13261c", "#1e6a37", "#875a0f", "#1e6a3714", "#13261c3d"),
        [AtlasDriftKey] = new(AtlasDriftKey, "Atlas Drift", "Temáticos", "🪐", true, "#0e1829", "#17243a", "#e6edf5", "#f07d7c", "#6ccad0", "#f07d7c1a", "#e6edf52e"),
        [RegaliaManuscriptKey] = new(RegaliaManuscriptKey, "Regalia Manuscript", "Temáticos", "📜", true, "#141a2c", "#1d2540", "#ece4d2", "#8fb4e0", "#d4b072", "#8fb4e01a", "#ece4d233"),
        [IslandLedgerKey] = new(IslandLedgerKey, "Island Ledger", "Temáticos", "🏝️", true, "#1f2e2c", "#283a37", "#f6ecd8", "#8ed3c5", "#f0b27a", "#8ed3c51f", "#f6ecd829"),
        [DunwallLedgerKey] = new(DunwallLedgerKey, "Dunwall Ledger", "Temáticos", "🗝️", false, "#ebe3d2", "#f7f1e4", "#241f1b", "#8a4826", "#4f574c", "#8a482614", "#241f1b3d"),
        [LumiereNocturneKey] = new(LumiereNocturneKey, "Lumière Nocturne", "Temáticos", "🎨", false, "#efe8da", "#faf6ee", "#1d1f26", "#7a581c", "#4a5470", "#7a581c14", "#1d1f2633"),
        [ChromaticSplashKey] = new(ChromaticSplashKey, "Chromatic Splash", "Temáticos", "🎯", false, "#f7f6f0", "#ffffff", "#1a1726", "#6e2aa3", "#127365", "#6e2aa314", "#1a17262e"),
        [ArcadeFeltKey] = new(ArcadeFeltKey, "Arcade Felt", "Temáticos", "🃏", false, "#ece7d6", "#faf7ee", "#1d2b27", "#1f6b55", "#7b3f8c", "#1f6b5514", "#1d2b2733"),
        [CrewConsoleKey] = new(CrewConsoleKey, "Crew Console", "Temáticos", "🛰️", false, "#e9eef1", "#ffffff", "#14222f", "#0c6670", "#8a5d00", "#0c667014", "#14222f33"),
        [NeonDossierKey] = new(NeonDossierKey, "Neon Dossier", "Temáticos", "🔎", false, "#eceaf3", "#fbfaff", "#1c1830", "#0d6577", "#6b2f86", "#0d657714", "#1c183033"),
        [GoldenParadoxKey] = new(GoldenParadoxKey, "Golden Paradox", "Temáticos", "🦋", false, "#f3ecdf", "#fcf8ef", "#2e1a2a", "#7a5413", "#8e2a3b", "#7a541314", "#2e1a2a33"),
        [TwilightCicadaKey] = new(TwilightCicadaKey, "Twilight Cicada", "Temáticos", "🌾", true, "#131c18", "#1c2822", "#f1ead8", "#8fc6a5", "#d98a92", "#8fc6a517", "#f1ead829"),
        [FrontierJournalKey] = new(FrontierJournalKey, "Frontier Journal", "Temáticos", "📓", true, "#1e1814", "#2a221c", "#f1e6d0", "#e08f73", "#a9b08f", "#e08f7317", "#f1e6d029"),
        [AetherEdgeKey] = new(AetherEdgeKey, "Aether Edge", "Temáticos", "💠", false, "#e3e6ea", "#f4f5f7", "#1c222b", "#5b3f9e", "#0d6a70", "#5b3f9e14", "#1c222b33"),
        [LunarHandshakeKey] = new(LunarHandshakeKey, "Lunar Handshake", "Temáticos", "🌙", true, "#121a22", "#1b2631", "#e6edf2", "#6cc0e6", "#e5a25b", "#6cc0e617", "#e6edf229"),
        [NewEriduTapeKey] = new(NewEriduTapeKey, "New Eridu Tape", "Temáticos", "📼", false, "#f3f1e9", "#ffffff", "#17191c", "#6e5600", "#2f6b1d", "#6e560014", "#17191c33"),
        [AstralPassageKey] = new(AstralPassageKey, "Astral Passage", "Temáticos", "🎫", false, "#f2ecdf", "#fbf8f0", "#1a2140", "#2b5a8c", "#7d5e22", "#2b5a8c14", "#1a214033"),
        [HearthlightKey] = new(HearthlightKey, "Hearthlight", "Estacionales", "🕯️", false, "#f2ebdb", "#fbf7ee", "#18291f", "#8e2f3b", "#22604a", "#8e2f3b14", "#18291f38"),
        [LanternHollowKey] = new(LanternHollowKey, "Lantern Hollow", "Estacionales", "🏮", false, "#eee6d8", "#fbf6ec", "#241c2c", "#8a4a10", "#8c4628", "#8a4a1014", "#241c2c38"),
    };

    /// <summary>¿Es la paleta del modo alternativo (no la original) de un Temático?</summary>
    public static bool IsAlternate(VineTheme theme) =>
        Alternates.TryGetValue(theme.Key, out var alt) && ReferenceEquals(alt, theme);

    /// <summary>
    /// Aplica el modo de los Temáticos ("native" | "light" | "dark"); el resto de temas no cambia.
    /// </summary>
    public static VineTheme WithMode(VineTheme theme, string? mode)
    {
        if (!Alternates.TryGetValue(theme.Key, out var alt)) return theme;
        var native = Get(theme.Key);
        var wantDark = mode switch { "light" => false, "dark" => true, _ => native.IsDark };
        return wantDark == native.IsDark ? native : alt;
    }

    public static VineTheme Get(string? key)
    {
        if (string.IsNullOrEmpty(key) || key == SystemKey) return All[1]; // 'dark' como resolución de 'system' por defecto
        return All.FirstOrDefault(t => t.Key == key) ?? All[1];
    }

    public static bool IsKnown(string? key) => !string.IsNullOrEmpty(key) && (key == SystemKey || All.Any(t => t.Key == key));

    /// <summary>Resuelve 'system' según el tema del sistema operativo.</summary>
    public static VineTheme Resolve(string? preference, bool systemPrefersDark) =>
        string.IsNullOrEmpty(preference) || preference == SystemKey
            ? (systemPrefersDark ? All[1] : All[0])
            : Get(preference);
}
