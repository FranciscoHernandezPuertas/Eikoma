// Port de ThemeService.ApplyPhantomDecor y sus ayudantes de Vine Orb (VineOrb.Desktop/Services/ThemeService.cs).
// Copia literal salvo las entradas: alto contraste, OLED y esquinas cuadradas fijos a false; recursos al
// diccionario recibido; las clases de ventana se devuelven en vez de ponerse aquí. No editar los valores:
// la paridad con Vine Orb es el requisito.
using System.Globalization;
using AbAv1Gui.Desktop.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AbAv1Gui.Desktop.Themes;

public sealed record DecorInputs(SolidColorBrush Card, IBrush Border, IBrush Soft, Color Primary, string BaseFont,
    string Style, string FontScope);

public static class ThemeDecor
{
    public const string PhantomExpressiveClass = "phantom-expressive";
    public const string PhantomClass = "phantom";
    public const string BlueHourClass = "blue-hour";
    public const string SignalMistClass = "signal-mist";
    public const string AstralAtlasClass = "astral-atlas";
    public const string WildsClass = "wilds";
    public const string SkywardClass = "skyward";
    public const string FrontierClass = "frontier";
    public const string WayfarerClass = "wayfarer";
    public const string VerdictClass = "verdict";
    public const string NeonCircuitClass = "neon-circuit";
    public const string VoxelGroveClass = "voxel-grove";
    public const string HarvestClass = "harvest";
    public const string DeepSkyClass = "deep-sky";
    public const string CheckpointClass = "checkpoint";
    public const string AetherlineClass = "aetherline";
    public const string InkwindClass = "inkwind";
    public const string PelagicClass = "pelagic";
    public const string HearthlightClass = "hearthlight";
    public const string LanternHollowClass = "lantern-hollow";
    public const string MonochromeRelayClass = "monochrome-relay";
    public const string VisorProtocolClass = "visor-protocol";
    public const string ThresholdClass = "threshold";
    public const string StrandlineClass = "strandline";
    public const string MoonwellClass = "moonwell";
    public const string ScarletSilkClass = "scarlet-silk";
    public const string TestChamberClass = "test-chamber";
    public const string BathysphereClass = "bathysphere";
    public const string WastelandTerminalClass = "wasteland-terminal";
    public const string AtlasDriftClass = "atlas-drift";
    public const string RegaliaManuscriptClass = "regalia-manuscript";
    public const string IslandLedgerClass = "island-ledger";
    public const string DunwallLedgerClass = "dunwall-ledger";
    public const string LumiereNocturneClass = "lumiere-nocturne";
    public const string ChromaticSplashClass = "chromatic-splash";
    public const string ArcadeFeltClass = "arcade-felt";
    public const string CrewConsoleClass = "crew-console";
    public const string NeonDossierClass = "neon-dossier";
    public const string GoldenParadoxClass = "golden-paradox";
    public const string TwilightCicadaClass = "twilight-cicada";
    public const string FrontierJournalClass = "frontier-journal";
    public const string AetherEdgeClass = "aether-edge";
    public const string LunarHandshakeClass = "lunar-handshake";
    public const string NewEriduTapeClass = "new-eridu-tape";
    public const string AstralPassageClass = "astral-passage";
    public const string ThematicExpressiveClass = "thematic-expressive";
    private static readonly Color PhantomInk = Color.Parse("#0E0E12");
    private static readonly Color PhantomPaper = Color.Parse("#F4F1EC");
    private static readonly Color AtlasGold = Color.Parse("#B99A55");
    private static readonly Color AtlasSky = Color.Parse("#6FABC5");
    private static readonly Color WildsSlate = Color.Parse("#5F8294");
    private static readonly Color WildsMeadow = Color.Parse("#78966A");
    private static readonly Color SkyGold = Color.Parse("#C8A96A");
    private static readonly Color SkyEnergy = Color.Parse("#82C9A7");

    public static readonly string[] WindowClasses = [PhantomClass, PhantomExpressiveClass, BlueHourClass, SignalMistClass, AstralAtlasClass, WildsClass, SkywardClass, FrontierClass, WayfarerClass, VerdictClass, NeonCircuitClass, VoxelGroveClass, HarvestClass, DeepSkyClass, CheckpointClass, AetherlineClass, InkwindClass, PelagicClass, HearthlightClass, LanternHollowClass, MonochromeRelayClass, VisorProtocolClass, ThresholdClass, StrandlineClass, MoonwellClass, ScarletSilkClass, TestChamberClass, BathysphereClass, WastelandTerminalClass, AtlasDriftClass, RegaliaManuscriptClass, IslandLedgerClass, DunwallLedgerClass, LumiereNocturneClass, ChromaticSplashClass, ArcadeFeltClass, CrewConsoleClass, NeonDossierClass, GoldenParadoxClass, TwilightCicadaClass, FrontierJournalClass, AetherEdgeClass, LunarHandshakeClass, NewEriduTapeClass, AstralPassageClass, ThematicExpressiveClass];

    public static string? ThematicFontId(string key) => key switch
    {
        VineThemes.AstralAtlasKey => "cinzel",
        VineThemes.WildsKey => "marcellus-sc",
        VineThemes.SkywardKey => "philosopher",
        VineThemes.FrontierKey => "rajdhani",
        VineThemes.WayfarerKey => "exo-2",
        VineThemes.VerdictKey => "bebas-neue",
        VineThemes.NeonCircuitKey => "chakra-petch",
        VineThemes.VoxelGroveKey => "tiny5",
        VineThemes.HarvestKey => "fredoka",
        VineThemes.DeepSkyKey => "jost",
        VineThemes.CheckpointKey => "ibm-plex-mono",
        VineThemes.AetherlineKey => "urbanist",
        VineThemes.InkwindKey => "kaisei-decol",
        VineThemes.PelagicKey => "barlow",
        VineThemes.HearthlightKey => "cormorant-garamond",
        VineThemes.LanternHollowKey => "fraunces",
        VineThemes.MonochromeRelayKey => "work-sans",
        VineThemes.VisorProtocolKey => "oxanium",
        VineThemes.ThresholdKey => "inter",
        VineThemes.StrandlineKey => "sora",
        VineThemes.MoonwellKey => "cormorant-garamond",
        VineThemes.ScarletSilkKey => "crimson-pro",
        VineThemes.TestChamberKey => "source-sans-3",
        VineThemes.BathysphereKey => "bodoni-moda",
        VineThemes.WastelandTerminalKey => "ibm-plex-mono",
        VineThemes.AtlasDriftKey => "outfit",
        VineThemes.RegaliaManuscriptKey => "playfair-display",
        VineThemes.IslandLedgerKey => "nunito",
        VineThemes.DunwallLedgerKey => "libre-baskerville",
        VineThemes.LumiereNocturneKey => "lora",
        VineThemes.ChromaticSplashKey => "baloo-2",
        VineThemes.ArcadeFeltKey => "silkscreen",
        VineThemes.CrewConsoleKey => "m-plus-rounded-1c",
        VineThemes.NeonDossierKey => "rajdhani",
        VineThemes.GoldenParadoxKey => "prata",
        VineThemes.TwilightCicadaKey => "zen-maru-gothic",
        VineThemes.FrontierJournalKey => "merriweather",
        VineThemes.AetherEdgeKey => "space-grotesk",
        VineThemes.LunarHandshakeKey => "quantico",
        VineThemes.NewEriduTapeKey => "bungee",
        VineThemes.AstralPassageKey => "source-serif-4",
        _ => null,
    };

    /// <summary>Escribe los recursos de decoración del tema y devuelve qué clases de ventana deben estar puestas.</summary>
    public static IReadOnlyDictionary<string, bool> Apply(IResourceDictionary resources, VineTheme theme, DecorInputs input)
    {
        var (card, border, soft, primary, font) = (input.Card, input.Border, input.Soft, input.Primary, input.BaseFont);
        // AB-AV1 GUI no tiene alto contraste, esquinas cuadradas ni modo OLED: entradas fijas.
        bool highContrast = false, square = false, oled = false;
        var style = input.Style;
        var anyExpressive = style == "expressive";
        // Modo alternativo de un Temático: misma gramática con las tintas invertidas.
        var alt = VineThemes.IsAlternate(theme);
        var phantom = theme.Key == VineThemes.PhantomKey && !highContrast;
        var expressive = phantom && anyExpressive;
        // Blue Hour y Signal Mist: su gramática completa (cursivas, placas, vidrio, niebla) es la
        // Expresiva; en Sutil quedan la paleta y los titulares de su familia, como Phantom Sutil.
        var blueHourTheme = theme.Key == VineThemes.BlueHourKey && !highContrast;
        var signalMistTheme = theme.Key == VineThemes.SignalMistKey && !highContrast;
        var blueHour = blueHourTheme && anyExpressive;
        var signalMist = signalMistTheme && anyExpressive;
        // Astral Atlas, Wilds y Skyward (css/temas.css). Sin decoración con alto contraste.
        var astral = theme.Key == VineThemes.AstralAtlasKey && !highContrast;
        var wilds = theme.Key == VineThemes.WildsKey && !highContrast;
        var skyward = theme.Key == VineThemes.SkywardKey && !highContrast;
        // Frontier, Wayfarer y Verdict: armazón común con el segundo acento y el tono cálido de cada
        // tema (paridad con --tx-spark / --tx-warm de css/temas.css).
        var frontier = theme.Key == VineThemes.FrontierKey && !highContrast;
        var wayfarer = theme.Key == VineThemes.WayfarerKey && !highContrast;
        var verdict = theme.Key == VineThemes.VerdictKey && !highContrast;
        // Neon Circuit, Voxel Grove, Harvest y Deep Sky: mismo armazón (alt = modo contrario al original).
        var neon = theme.Key == VineThemes.NeonCircuitKey && !highContrast;
        var voxel = theme.Key == VineThemes.VoxelGroveKey && !highContrast;
        var harvest = theme.Key == VineThemes.HarvestKey && !highContrast;
        var deepSky = theme.Key == VineThemes.DeepSkyKey && !highContrast;
        // Checkpoint, Aetherline, Inkwind y Pelagic: mismo armazón.
        var checkpoint = theme.Key == VineThemes.CheckpointKey && !highContrast;
        var aether = theme.Key == VineThemes.AetherlineKey && !highContrast;
        var inkwind = theme.Key == VineThemes.InkwindKey && !highContrast;
        var pelagic = theme.Key == VineThemes.PelagicKey && !highContrast;
        // Estacionales Hearthlight y Lantern Hollow: mismo armazón (escarcha/arándano y petróleo/cobre).
        var hearth = theme.Key == VineThemes.HearthlightKey && !highContrast;
        var lantern = theme.Key == VineThemes.LanternHollowKey && !highContrast;
        var lhMauve = Color.Parse(alt ? "#6B5A78" : "#B8AFBF");
        // Monochrome Relay, Visor Protocol, Threshold, Strandline y Moonwell: mismo armazón.
        var relay = theme.Key == VineThemes.MonochromeRelayKey && !highContrast;
        var visor = theme.Key == VineThemes.VisorProtocolKey && !highContrast;
        var threshold = theme.Key == VineThemes.ThresholdKey && !highContrast;
        var strand = theme.Key == VineThemes.StrandlineKey && !highContrast;
        var moonwell = theme.Key == VineThemes.MoonwellKey && !highContrast;
        // Scarlet Silk, Test Chamber, Bathysphere, Wasteland Terminal y Atlas Drift: mismo armazón.
        var silk = theme.Key == VineThemes.ScarletSilkKey && !highContrast;
        var chamber = theme.Key == VineThemes.TestChamberKey && !highContrast;
        var bathy = theme.Key == VineThemes.BathysphereKey && !highContrast;
        var waste = theme.Key == VineThemes.WastelandTerminalKey && !highContrast;
        var drift = theme.Key == VineThemes.AtlasDriftKey && !highContrast;
        // Regalia Manuscript, Island Ledger, Dunwall Ledger, Lumière Nocturne y Chromatic Splash: mismo armazón.
        var regalia = theme.Key == VineThemes.RegaliaManuscriptKey && !highContrast;
        var island = theme.Key == VineThemes.IslandLedgerKey && !highContrast;
        var dunwall = theme.Key == VineThemes.DunwallLedgerKey && !highContrast;
        var lumiere = theme.Key == VineThemes.LumiereNocturneKey && !highContrast;
        var chroma = theme.Key == VineThemes.ChromaticSplashKey && !highContrast;
        // Arcade Felt, Crew Console, Neon Dossier, Golden Paradox, Twilight Cicada y Frontier Journal: mismo armazón.
        var felt = theme.Key == VineThemes.ArcadeFeltKey && !highContrast;
        var crew = theme.Key == VineThemes.CrewConsoleKey && !highContrast;
        var dossier = theme.Key == VineThemes.NeonDossierKey && !highContrast;
        var paradox = theme.Key == VineThemes.GoldenParadoxKey && !highContrast;
        var cicada = theme.Key == VineThemes.TwilightCicadaKey && !highContrast;
        var journal = theme.Key == VineThemes.FrontierJournalKey && !highContrast;
        // Aether Edge, Lunar Handshake, New Eridu Tape y Astral Passage: mismo armazón.
        var aedge = theme.Key == VineThemes.AetherEdgeKey && !highContrast;
        var lunar = theme.Key == VineThemes.LunarHandshakeKey && !highContrast;
        var tape = theme.Key == VineThemes.NewEriduTapeKey && !highContrast;
        var passage = theme.Key == VineThemes.AstralPassageKey && !highContrast;
        var txSpark = Color.Parse(aedge ? (alt ? "#0D6A70" : "#6BC3C9") : lunar ? (alt ? "#E5A25B" : "#9A5A10") : tape ? (alt ? "#2F6B1D" : "#9FDA7E") : passage ? (alt ? "#7D5E22" : "#D3B77F")
            : felt ? (alt ? "#7B3F8C" : "#C48AD3") : crew ? (alt ? "#8A5D00" : "#F4DD8D") : dossier ? (alt ? "#6B2F86" : "#C58AD6")
            : paradox ? (alt ? "#8E2A3B" : "#D56B79") : cicada ? (alt ? "#D98A92" : "#8C4A52") : journal ? (alt ? "#A9B08F" : "#555C46") : regalia ? (alt ? "#D4B072" : "#7D5E22") : island ? (alt ? "#F0B27A" : "#A4521B") : dunwall ? (alt ? "#4F574C" : "#A7AEA2")
            : lumiere ? (alt ? "#4A5470" : "#9EA8C1") : chroma ? (alt ? "#127365" : "#CC8EF5") : silk ? (alt ? "#4F3A49" : "#E6D9C9") : chamber ? (alt ? "#5CB7E2" : "#1D6C92") : bathy ? (alt ? "#1D6A60" : "#7CC1B6")
            : waste ? (alt ? "#875A0F" : "#E0B36B") : drift ? (alt ? "#6CCAD0" : "#22747B") : relay ? (alt ? "#E09A66" : "#9A4F22") : visor ? (alt ? "#0A5868" : "#A8EFE9") : threshold ? (alt ? "#ECEAE5" : "#1D1D1D")
            : strand ? (alt ? "#0A4E64" : "#B5EBF7") : moonwell ? (alt ? "#2F6B4B" : "#A1D3B3") : hearth ? (alt ? "#22604A" : "#A9C6C3") : lantern ? (alt ? "#2F6457" : "#8FB3A5") : checkpoint ? (alt ? "#A9B5A3" : "#4F5D4F") : aether ? (alt ? "#1C6B52" : "#6FC3A3")
            : inkwind ? (alt ? "#A9B596" : "#59624E") : pelagic ? (alt ? "#0A6475" : "#68D6E5") : neon ? (alt ? "#0F6E77" : "#52C7CF") : voxel ? (alt ? "#78B9D4" : "#2F6F8C")
            : harvest ? (alt ? "#9CC487" : "#3F6B45") : deepSky ? (alt ? "#3F6B52" : "#82A88F") : frontier ? (alt ? "#3F6178" : "#8FB0C4") : wayfarer ? (alt ? "#136F82" : "#6DC6D7") : alt ? "#B0206A" : "#E85AA0");
        var txWarm = Color.Parse(aedge ? (alt ? "#8A5232" : "#C68B67") : lunar ? (alt ? "#8FA9B8" : "#4A6574") : tape ? (alt ? "#A8382C" : "#E8857A") : passage ? (alt ? "#5A4C7A" : "#A495CF")
            : felt ? (alt ? "#7A5A12" : "#6FB2E6") : crew ? (alt ? "#5B45A8" : "#B9A6F2") : dossier ? (alt ? "#6A5F78" : "#A598AF")
            : paradox ? (alt ? "#6E5866" : "#9C8290") : cicada ? (alt ? "#C9A46E" : "#7F5D2F") : journal ? (alt ? "#C49A6C" : "#75563A") : regalia ? (alt ? "#B9A6B0" : "#5F4C56") : island ? (alt ? "#B9C9C4" : "#55696D") : dunwall ? (alt ? "#6B5A3F" : "#D9C5A2")
            : lumiere ? (alt ? "#5D5048" : "#C9B8A0") : chroma ? (alt ? "#5F5A10" : "#54C6B4") : silk ? (alt ? "#7C5A35" : "#BD9A78") : chamber ? (alt ? "#9AABB3" : "#5A6B74") : bathy ? (alt ? "#4D5F58" : "#B9C7BF")
            : waste ? (alt ? "#4C6857" : "#5F9A77") : drift ? (alt ? "#93A2B2" : "#5F6E7C") : relay ? (alt ? "#C98A5C" : "#A95C2C") : visor ? (alt ? "#9A5413" : "#E5A052") : threshold ? (alt ? "#9B9B95" : "#6E6E69")
            : strand ? (alt ? "#8F5A17" : "#E2AA6A") : moonwell ? (alt ? "#5F5185" : "#A99BD0") : hearth ? (alt ? "#80621E" : "#E0868E") : lantern ? (alt ? "#8C4628" : "#D9925F") : checkpoint ? (alt ? "#C2BD9C" : "#66644C") : aether ? (alt ? "#735C1C" : "#C7B17A")
            : inkwind ? (alt ? "#CDB07C" : "#775D2C") : pelagic ? (alt ? "#1B6A5E" : "#9DE5D8") : neon ? (alt ? "#A02F68" : "#E675AD") : voxel ? (alt ? "#C9A274" : "#7A5632")
            : harvest ? (alt ? "#E59A78" : "#A8502F") : deepSky ? (alt ? "#7A5A12" : "#D6B46B") : frontier ? (alt ? "#7A5A12" : "#D9B56E") : wayfarer ? (alt ? "#8A6234" : "#B98F5E") : alt ? "#7A6500" : "#E0C64A");
        var txText = VineThemes.ParseColor(theme.Text);
        var txBase = VineThemes.ParseColor(theme.Background);
        // La intensidad Expresiva la comparten todos los temas Temáticos (animaciones de menú).
        var thematicExpressive = VineThemes.IsThematic(theme.Key) && !highContrast && anyExpressive;
        // Expresivo de Astral Atlas, Wilds y Skyward: titulares con su fuente (se descarga la primera vez).
        var displayFontId = thematicExpressive ? ThematicFontId(theme.Key) : null;
        if (displayFontId is not null) _ = WebFonts.EnsureLoadedAsync(displayFontId);
        var displayFont = displayFontId is not null && WebFonts.IsLoaded(displayFontId) ? ToAvaloniaFamily(displayFontId) : null;
        // Propagación de fuente (solo Expresivo): Ninguno = la del usuario también en titulares;
        // Completo = la del tema en toda la app (Bahnschrift en Phantom, Blue Hour y Signal Mist).
        var fontScope = thematicExpressive ? input.FontScope : "minimal";
        var themeFont = displayFont ?? (thematicExpressive && (phantom || blueHourTheme || signalMistTheme) ? "Bahnschrift" : null);

        // Esquina carmesí: degradado de corte duro en el fondo; no altera la caja ni el hit testing.
        // Blue Hour: brillo frío que cae desde el borde superior de la tarjeta.
        resources["VineCardSurfaceBrush"] = phantom ? CornerCut(primary, card.Color, expressive ? 22 : 10)
            : blueHour ? GlassCard(primary, card.Color)
            : signalMist ? VerticalFade(Mix(card.Color, Colors.White, 0.03), card.Color, 0.5)
            : astral ? VerticalFade(Mix(card.Color, AtlasSky, 0.07), card.Color, 0.38)
            : skyward ? VerticalFade(Mix(card.Color, SkyEnergy, 0.05), card.Color, 0.4)
            : frontier ? VerticalFade(Mix(card.Color, txSpark, 0.06), card.Color, 0.42)
            : wayfarer ? VerticalFade(Mix(card.Color, txWarm, 0.07), card.Color, 0.45)
            // Neon Circuit: chaflán amarillo en la esquina; Harvest y Deep Sky: velo que cae desde arriba.
            : neon ? CornerCut(primary, card.Color, thematicExpressive ? 14 : 9)
            : harvest ? VerticalFade(Mix(card.Color, txSpark, 0.05), card.Color, 0.4)
            : deepSky ? VerticalFade(Mix(card.Color, txText, 0.035), card.Color, 0.4)
            // Aetherline: lustre de cristal; Pelagic: vidrio de cabina. Checkpoint e Inkwind: papel liso.
            : aether ? VerticalFade(Mix(card.Color, primary, 0.08), card.Color, 0.42)
            : pelagic ? VerticalFade(Mix(card.Color, txSpark, 0.09), card.Color, 0.38)
            // Hearthlight: velo de luz de vela; Lantern Hollow: luz de farol tenue.
            : hearth ? VerticalFade(Mix(card.Color, primary, 0.06), card.Color, 0.42)
            : lantern ? VerticalFade(Mix(card.Color, primary, 0.05), card.Color, 0.4)
            // Monochrome Relay: esquina cortada en tinta; Visor Protocol: chaflán cian. Threshold: papel mate liso.
            : relay ? CornerCut(txText, card.Color, 7)
            : visor ? CornerCut(primary, card.Color, thematicExpressive ? 12 : 8)
            : strand ? VerticalFade(Mix(card.Color, primary, 0.05), card.Color, 0.4)
            : moonwell ? VerticalFade(Mix(card.Color, txSpark, 0.05), card.Color, 0.42)
            // Scarlet Silk: velo carmesí; Bathysphere: cristal esmeralda; Wasteland Terminal: fósforo. Test Chamber y Atlas Drift: blanco limpio.
            : silk ? VerticalFade(Mix(card.Color, primary, 0.05), card.Color, 0.4)
            : bathy ? VerticalFade(Mix(card.Color, txSpark, 0.06), card.Color, 0.42)
            : waste ? VerticalFade(Mix(card.Color, primary, 0.04), card.Color, 0.4)
            // Dunwall Ledger: papel ennegrecido; Lumière Nocturne: luz de oro desde arriba. El resto, papel liso.
            : dunwall ? VerticalFade(Mix(card.Color, txWarm, 0.03), card.Color, 0.4)
            : lumiere ? VerticalFade(Mix(card.Color, primary, 0.05), card.Color, 0.45)
            // Arcade Felt: luz de mesa sobre el fieltro; Frontier Journal: hoja de cuaderno tostada arriba.
            : felt ? VerticalFade(Mix(card.Color, primary, 0.03), card.Color, 0.4)
            : journal ? VerticalFade(Mix(card.Color, txWarm, 0.04), card.Color, 0.4)
            // Aether Edge: metal satinado con brillo arriba; Astral Passage: luz de latón muy tenue.
            : aedge ? VerticalFade(Mix(card.Color, Colors.White, alt ? 0.5 : 0.04), card.Color, 0.5)
            : passage ? VerticalFade(Mix(card.Color, txSpark, 0.04), card.Color, 0.4) : card;
        resources["VineCardBorderBrush"] = expressive
            ? new SolidColorBrush(Color.FromArgb(0x8C, primary.R, primary.G, primary.B))
            : blueHour && border is ISolidColorBrush b
                ? VerticalFade(Color.FromArgb(0x99, primary.R, primary.G, primary.B), b.Color, 0.35)
            : signalMist ? new SolidColorBrush(Color.Parse("#3DA7B0A3"))
            : astral ? new SolidColorBrush(A(AtlasGold, 0x73))
            : wilds ? new SolidColorBrush(A(WildsSlate, 0x57))
            : skyward ? new SolidColorBrush(A(SkyGold, 0x5C))
            : frontier ? new SolidColorBrush(A(txSpark, 0x57))
            : wayfarer ? new SolidColorBrush(A(txWarm, 0x66))
            : verdict ? new SolidColorBrush(A(txText, 0x61))
            : neon ? new SolidColorBrush(A(txSpark, 0x5C))
            : voxel ? new SolidColorBrush(A(txText, 0x4D))
            : harvest ? new SolidColorBrush(A(primary, 0x8C))
            : deepSky ? new SolidColorBrush(A(txText, 0x38))
            : checkpoint ? new SolidColorBrush(A(txText, 0x57))
            : aether ? new SolidColorBrush(A(primary, 0x47))
            : inkwind ? new SolidColorBrush(A(txText, 0x29))
            : pelagic ? new SolidColorBrush(A(txSpark, 0x52))
            : hearth ? new SolidColorBrush(A(primary, 0x4D))
            : lantern ? new SolidColorBrush(A(lhMauve, 0x47))
            : relay ? new SolidColorBrush(A(txText, 0x4D))
            : threshold ? new SolidColorBrush(A(txText, 0x3D))
            : visor || strand || moonwell ? new SolidColorBrush(A(primary, visor ? (byte)0x5C : (byte)0x4D))
            : silk || waste ? new SolidColorBrush(A(primary, silk ? (byte)0x4D : (byte)0x57))
            : bathy ? new SolidColorBrush(A(primary, 0x66))
            : chamber || drift ? new SolidColorBrush(A(txText, chamber ? (byte)0x30 : (byte)0x2E))
            : regalia || lumiere ? new SolidColorBrush(A(primary, 0x4D))
            : island ? new SolidColorBrush(A(txText, 0x1F))
            : dunwall ? new SolidColorBrush(A(txWarm, 0x47))
            : chroma ? new SolidColorBrush(A(primary, 0xB3))
            : felt || paradox ? new SolidColorBrush(A(primary, felt ? (byte)0x57 : (byte)0x42))
            : crew || dossier || cicada || journal ? new SolidColorBrush(A(txText, crew ? (byte)0x38 : journal ? (byte)0x3D : (byte)0x33))
            : aedge || tape ? new SolidColorBrush(A(txText, tape ? (byte)0x3D : (byte)0x33))
            : lunar ? new SolidColorBrush(A(txWarm, 0x52)) : passage ? new SolidColorBrush(A(txSpark, 0x4D)) : border;
        resources["VineNavActiveBrush"] = expressive && soft is ISolidColorBrush s ? SlantedBand(s.Color)
            : blueHour ? new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.FromArgb(0x4D, primary.R, primary.G, primary.B), 0),
                    new GradientStop(Color.FromArgb(0x0D, primary.R, primary.G, primary.B), 1),
                },
            }
            : signalMist ? VerticalFade(Color.Parse("#E2B84A"), primary, 1)
            : astral ? HorizontalFade(A(AtlasSky, 0x42), A(AtlasSky, 0x0F))
            : wilds ? new SolidColorBrush(A(WildsMeadow, 0x29))
            : skyward ? HorizontalFade(A(primary, 0x47), A(primary, 0x0A))
            : frontier || wayfarer ? HorizontalFade(A(primary, 0x3D), A(primary, 0x0A))
            // Verdict: placa lima maciza; icono y etiqueta pasan a tinta (App.axaml).
            : verdict ? new SolidColorBrush(primary)
            : neon || deepSky ? HorizontalFade(A(primary, 0x38), A(primary, 0x08))
            : voxel ? new SolidColorBrush(A(primary, 0x2E))
            : harvest ? new SolidColorBrush(A(txSpark, 0x29))
            : checkpoint ? new SolidColorBrush(A(primary, 0x21))
            : aether ? HorizontalFade(A(primary, 0x33), A(txSpark, 0x0A))
            // Inkwind: bloque de tinta macizo; icono y etiqueta pasan a papel (App.axaml).
            : inkwind ? new SolidColorBrush(txText)
            : pelagic ? new SolidColorBrush(A(txSpark, 0x26))
            : hearth || lantern ? HorizontalFade(A(primary, 0x33), A(primary, 0x08))
            // Monochrome Relay: bloque de tinta macizo (icono y etiqueta en papel, App.axaml). Threshold: gris de muro.
            : relay ? new SolidColorBrush(primary)
            : threshold ? new SolidColorBrush(Mix(card.Color, txText, 0.08))
            : visor ? HorizontalFade(A(primary, 0x38), A(primary, 0x0A))
            : strand ? new SolidColorBrush(A(primary, 0x24))
            : moonwell ? HorizontalFade(A(txSpark, 0x29), A(primary, 0x0A))
            : silk ? HorizontalFade(A(txSpark, 0x1F), A(primary, 0x08))
            : bathy ? HorizontalFade(A(primary, 0x33), A(primary, 0x0A))
            : chamber || waste || drift ? new SolidColorBrush(A(primary, chamber ? (byte)0x1F : waste ? (byte)0x26 : (byte)0x1A))
            // Island Ledger: pestaña pastel de verde isla (el texto conserva su color oscuro).
            : island ? new SolidColorBrush(A(Color.Parse("#75BEB0"), alt ? (byte)0x40 : (byte)0x66))
            : regalia || chroma ? new SolidColorBrush(A(primary, regalia ? (byte)0x1F : (byte)0x29))
            : dunwall || lumiere ? HorizontalFade(A(primary, dunwall ? (byte)0x29 : (byte)0x24), A(primary, 0x00))
            // Neon Dossier: rectángulo violeta; Golden Paradox: marcador de página que se desvanece; el resto, tinte del acento.
            : dossier ? new SolidColorBrush(A(txSpark, 0x38))
            : paradox ? HorizontalFade(A(primary, 0x29), A(primary, 0x00))
            : felt || crew || cicada || journal ? new SolidColorBrush(A(primary, felt ? (byte)0x24 : crew ? (byte)0x26 : (byte)0x1F))
            // Aether Edge y Astral Passage: barrido que se apaga; Lunar Handshake y New Eridu Tape: bloque liso.
            : aedge || passage ? HorizontalFade(A(primary, aedge ? (byte)0x33 : (byte)0x2E), A(primary, aedge ? (byte)0x0F : (byte)0x0A))
            : lunar || tape ? new SolidColorBrush(A(primary, lunar ? (byte)0x1F : (byte)0x2E)) : soft;
        // Titulares condensados (Bahnschrift viene con Windows); fuera de Windows cae a la fuente elegida.
        resources["VineHeadingFontFamily"] = new FontFamily(fontScope == "none" ? font
            : displayFont is not null ? displayFont + ", " + font
            : checkpoint ? "Cascadia Mono, Consolas, " + font : inkwind ? "Yu Mincho, Georgia, " + font
            : hearth ? "Constantia, Georgia, " + font : lantern || moonwell ? "Palatino Linotype, Book Antiqua, Georgia, " + font
            : threshold || chamber ? "Segoe UI Variable Display, " + font
            : silk ? "Constantia, Palatino Linotype, Georgia, " + font : bathy ? "Didot, Bodoni MT, Book Antiqua, Georgia, " + font
            : waste ? "Cascadia Mono, Consolas, " + font : drift ? "Century Gothic, " + font
            : regalia ? "Book Antiqua, Palatino Linotype, Georgia, " + font : dunwall ? "Baskerville Old Face, Book Antiqua, Georgia, " + font
            : lumiere ? "Palatino Linotype, Book Antiqua, Georgia, " + font : chroma ? "Segoe UI Black, " + font
            : crew ? "Arial Rounded MT Bold, " + font : dossier ? "Bahnschrift SemiCondensed, Bahnschrift, " + font
            : paradox ? "Constantia, Palatino Linotype, Georgia, " + font : cicada ? "Candara, " + font : journal ? "Rockwell, Bookman Old Style, Georgia, " + font
            : aedge ? "Segoe UI Variable Display, " + font : tape ? "Segoe UI Black, " + font : passage ? "Cambria, Georgia, " + font
            : phantom || blueHourTheme || signalMistTheme || skyward || frontier || wayfarer || verdict || neon || voxel || pelagic || visor || strand || felt || lunar ? "Bahnschrift, " + font : font);
        var bodyFont = new FontFamily(fontScope == "full" && themeFont is not null ? themeFont + ", " + font : font);
        resources["VineFontFamily"] = bodyFont;
        resources["DefaultFontFamily"] = bodyFont;
        resources["VineHeadingFontStretch"] = phantom || (verdict && displayFont is null) ? FontStretch.Condensed
            : blueHourTheme ? FontStretch.SemiCondensed : FontStretch.Normal;
        resources["VineHeadingFontWeight"] = phantom ? (expressive ? FontWeight.Black : FontWeight.Bold)
            // Bebas Neue (Verdict) solo trae el peso normal: sin negrita sintética.
            : (verdict || voxel) && displayFont is not null ? FontWeight.Normal
            // Aetherline: titulares finos y con aire, como en css/temas.css.
            : aether ? (displayFont is not null ? FontWeight.SemiBold : FontWeight.Medium)
            // Monochrome Relay: versalitas finas y espaciadas.
            : relay ? FontWeight.Medium
            : threshold ? FontWeight.Bold
            // Lumière Nocturne: serif fina con espacio negativo; Regalia, Island, Dunwall y Chromatic: titulares firmes.
            : lumiere ? FontWeight.Medium
            : regalia || island || dunwall || chroma ? FontWeight.Bold
            // Silkscreen (Arcade Felt) y Prata (Golden Paradox) solo traen el peso normal: sin negrita sintética.
            : (felt || paradox) && displayFont is not null ? FontWeight.Normal
            : felt || crew || dossier || cicada || journal ? FontWeight.Bold : paradox ? FontWeight.SemiBold
            // Bungee (New Eridu Tape) solo trae el peso normal.
            : tape ? (displayFont is not null ? FontWeight.Normal : FontWeight.Black) : aedge || lunar || passage ? FontWeight.SemiBold
            : signalMistTheme || verdict || checkpoint || inkwind || (displayFont is not null && !wilds) ? FontWeight.Bold : FontWeight.SemiBold;
        resources["VineHeadingLetterSpacing"] = expressive ? 0.6 : blueHour ? 0.3 : signalMist ? 0.6
            : astral ? 0.3 : wilds ? 0.4 : skyward ? 0.6 : frontier ? 0.9 : wayfarer ? 0.3 : verdict ? 0.7
            : neon ? 0.9 : voxel ? 0.3 : harvest ? 0.2 : deepSky ? 0.7
            : checkpoint ? 0.6 : aether ? 0.8 : inkwind ? 0.3 : pelagic ? 0.6 : hearth ? 0.3 : lantern ? 0.2
            : relay ? 1.2 : visor ? 0.8 : strand ? 0.5 : moonwell ? 0.3
            : silk ? 0.3 : chamber ? 0.1 : bathy ? 0.5 : waste ? 0.4 : drift ? 0.2
            : regalia ? 0.1 : island ? 0.05 : dunwall ? 0.2 : lumiere ? 0.3 : chroma ? 0.1
            : felt ? 0.2 : crew ? 0.1 : dossier ? 0.5 : paradox ? 0.2 : cicada ? 0.1 : journal ? 0.1
            : aedge ? 0.8 : lunar ? 0.4 : tape ? 0.2 : passage ? 0.3 : 0.0;

        // Gramática de Astral Atlas, Wilds y Skyward (estilos de App.axaml y capas de MainWindow).
        // Las capas de fondo son decoración: en OLED sus pinceles son transparentes.
        IBrush Decor(Color c) => new SolidColorBrush(oled ? Colors.Transparent : c);
        resources["VineAtlasInkBrush"] = new SolidColorBrush(VineThemes.ParseColor(theme.Text));
        resources["VineAtlasGoldBrush"] = new SolidColorBrush(AtlasGold);
        resources["VineAtlasGoldTextBrush"] = new SolidColorBrush(Color.Parse(alt ? "#D6BC7C" : "#7D6430"));
        resources["VineAtlasGoldLineBrush"] = new SolidColorBrush(A(AtlasGold, 0x73));
        resources["VineAtlasStoneBrush"] = new SolidColorBrush(Color.Parse(alt ? "#283442" : "#E8E3D6"));
        resources["VineAtlasParchmentBrush"] = new SolidColorBrush(Color.Parse(alt ? "#222D3A" : "#FFFDF8"));
        resources["VineAtlasRuleBrush"] = HorizontalFade(A(AtlasGold, 0xB3), A(AtlasGold, 0x14));
        resources["VineAtlasLineBrush"] = Decor(A(AtlasGold, 0x6B));
        resources["VineAtlasStarBrush"] = Decor(AtlasSky);
        resources["VineWildsSlateBrush"] = new SolidColorBrush(WildsSlate);
        resources["VineWildsSlateTextBrush"] = new SolidColorBrush(Color.Parse(alt ? "#8FB3C4" : "#46606E"));
        resources["VineWildsAmberBrush"] = new SolidColorBrush(Color.Parse(alt ? "#D9A64E" : "#B9852F"));
        resources["VineWildsSandBrush"] = new SolidColorBrush(Color.Parse(alt ? "#2B3634" : "#ECE7D7"));
        resources["VineWildsLineBrush"] = new SolidColorBrush(A(WildsSlate, 0x57));
        resources["VineWildsPanelBrush"] = new SolidColorBrush(Color.Parse("#F02B3634"));
        resources["VineWildsPanelTextBrush"] = new SolidColorBrush(Color.Parse("#F2F1E7"));
        resources["VineWildsPanelEdgeBrush"] = new SolidColorBrush(Color.Parse("#33F2F1E7"));
        resources["VineWildsContourBrush"] = Decor(Color.Parse("#2E8D7458"));
        resources["VineWildsNodeBrush"] = Decor(Color.Parse("#995F8294"));
        resources["VineSkywardGoldBrush"] = new SolidColorBrush(alt ? Color.Parse("#8A6A2C") : SkyGold);
        resources["VineSkywardEnergyBrush"] = new SolidColorBrush(alt ? Color.Parse("#2F9A7C") : SkyEnergy);
        resources["VineSkywardStoneBrush"] = new SolidColorBrush(Color.Parse(alt ? "#D9DFE8E2" : "#D924383B"));
        resources["VineSkywardLineBrush"] = Decor(A(SkyGold, 0x5C));
        resources["VineSkywardIslandBrush"] = Decor(A(SkyEnergy, 0x0F));
        resources["VineSkywardPopupBrush"] = new SolidColorBrush(Color.Parse(alt ? "#EEF4EF" : "#172D32"));
        // Circuito: tramo de energía al principio y filo dorado que se apaga.
        resources["VineSkywardCircuitBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(primary, 0), new GradientStop(primary, 0.08),
                new GradientStop(A(SkyGold, 0x80), 0.08), new GradientStop(A(SkyGold, 0x0A), 1),
            },
        };

        // Gramática común de Frontier, Wayfarer y Verdict (estilos :is(Window).frontier/.wayfarer/.verdict).
        resources["VineTxSparkBrush"] = new SolidColorBrush(txSpark);
        // Escena de transición del tema (MainWindow.PlayScene): solo Expresivo y nunca en OLED.
        resources["VineThematicSceneKey"] = thematicExpressive && !oled ? theme.Key : "";
        resources["VineTxWarmBrush"] = new SolidColorBrush(txWarm);
        resources["VineTxLineBrush"] = relay || threshold ? new SolidColorBrush(A(txText, relay ? (byte)0x4D : (byte)0x3D))
            : visor || strand || moonwell || silk || bathy || waste ? new SolidColorBrush(A(primary, 0x57))
            : chamber || drift || regalia || island ? new SolidColorBrush(A(txText, 0x30))
            : dunwall ? new SolidColorBrush(A(txWarm, 0x47))
            : lumiere || chroma ? new SolidColorBrush(A(primary, 0x57))
            : felt || crew || dossier || cicada || journal ? new SolidColorBrush(A(txText, crew ? (byte)0x38 : journal ? (byte)0x3D : (byte)0x33))
            : paradox ? new SolidColorBrush(A(primary, 0x42))
            : aedge || tape ? new SolidColorBrush(A(txText, tape ? (byte)0x3D : (byte)0x33))
            : lunar ? new SolidColorBrush(A(txWarm, 0x52)) : passage ? new SolidColorBrush(A(txSpark, 0x47)) : hearth ? new SolidColorBrush(A(primary, 0x4D)) : lantern ? new SolidColorBrush(A(lhMauve, 0x47)) : new SolidColorBrush(A(
            verdict || voxel || deepSky || checkpoint || inkwind ? txText : frontier || neon || pelagic ? txSpark : harvest || aether ? primary : txWarm,
            deepSky ? (byte)0x38 : voxel || aether ? (byte)0x4D : checkpoint || pelagic ? (byte)0x57 : (byte)0x66));
        resources["VineTxPlateBrush"] = new SolidColorBrush(Mix(card.Color, txText, 0.06));
        resources["VineTxPopupBrush"] = new SolidColorBrush(Color.Parse(
            hearth ? (alt ? "#FFFFFF" : "#10201A") : lantern ? (alt ? "#FFFFFF" : "#15121B")
            : relay ? (alt ? "#22231F" : "#F3F1E6") : visor ? (alt ? "#F7FBFB" : "#0B2330") : threshold ? (alt ? "#191919" : "#FFFFFF")
            : strand ? (alt ? "#FAFCFD" : "#0C2131") : moonwell ? (alt ? "#FBF9F3" : "#142422")
            : silk ? (alt ? "#FFFDF9" : "#1E1922") : chamber ? (alt ? "#1D252A" : "#FFFFFF") : bathy ? (alt ? "#FCFAF4" : "#112D30")
            : waste ? (alt ? "#FAFBF5" : "#0C1F19") : drift ? (alt ? "#121E32" : "#FFFFFF")
            : regalia ? (alt ? "#192038" : "#FFFCF4") : island ? (alt ? "#243532" : "#FFFFFF") : dunwall ? (alt ? "#FBF7EE" : "#252321")
            : lumiere ? (alt ? "#FDFAF4" : "#1D1B22") : chroma ? (alt ? "#FFFFFF" : "#1B1926")
            : felt ? (alt ? "#FAF7EE" : "#173832") : crew ? (alt ? "#FFFFFF" : "#1A2C3D") : dossier ? (alt ? "#FBFAFF" : "#2A1F45")
            : paradox ? (alt ? "#FCF8EF" : "#1E171F") : cicada ? (alt ? "#18231E" : "#FBF6EA") : journal ? (alt ? "#251E19" : "#FBF4E4")
            : aedge ? (alt ? "#F4F5F7" : "#1A222E") : lunar ? (alt ? "#18222C" : "#FFFFFF") : tape ? (alt ? "#FFFFFF" : "#202226") : passage ? (alt ? "#FBF8F0" : "#182039")
            : checkpoint ? (alt ? "#232725" : "#F7F4E8") : aether ? (alt ? "#FFFFFF" : "#13233A") : inkwind ? (alt ? "#20231E" : "#FDF9EF")
            : pelagic ? (alt ? "#FFFFFF" : "#0C2636") : neon ? (alt ? "#FFFFFF" : "#11171B") : voxel ? (alt ? "#222A24" : "#FFFDF6") : harvest ? (alt ? "#2A221B" : "#FFFAF0")
            : deepSky ? (alt ? "#FFFDF6" : "#0B1119") : frontier ? (alt ? "#FFFFFF" : "#1C242A") : wayfarer ? (alt ? "#FFFDF7" : "#172431") : alt ? "#FFFFFF" : "#191C1E"));
        // Capas de fondo: trazos del segundo acento y detalle cálido (franja lima en Verdict).
        // Monochrome Relay y Threshold trazan en tinta; Visor Protocol y Strandline en el cian del acento.
        resources["VineTxDecorBrush"] = Decor(A(relay || threshold ? txText : visor || strand || waste ? primary : txSpark,
            frontier ? (byte)0x3D : relay || threshold ? (byte)0x24 : (byte)0x2E));
        resources["VineTxDecorWarmBrush"] = Decor(A(wayfarer || relay || visor || strand ? txWarm : primary, verdict ? (byte)0x14 : inkwind ? (byte)0x4D : (byte)0x8C));
        // Filo de las barras: testigo del acento al principio y filete que se apaga (remate magenta en Verdict).
        var txRule = frontier || neon || pelagic || visor || strand || moonwell || silk || bathy || chamber || drift || regalia || island || lumiere || chroma || felt || crew || dossier || cicada || aedge || lunar || tape || passage ? txSpark : inkwind || relay || threshold ? txText : txWarm;
        resources["VineTxRuleBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(primary, 0), new GradientStop(primary, verdict ? 0.94 : 0.07),
                new GradientStop(verdict ? txSpark : A(txRule, 0x99), verdict ? 0.94 : 0.07),
                new GradientStop(verdict ? txSpark : A(txRule, 0x14), 1),
            },
        };

        // Canto inferior del botón primario (base gruesa de Voxel Grove, repisa de Harvest) y rellenos de las capas de fondo.
        resources["VineTxEdgeBrush"] = new SolidColorBrush(Mix(primary, Colors.Black, 0.4));
        // Campo hundido (--tx-well): más oscuro que el fondo en modo oscuro, casi blanco en claro.
        resources["VineTxWellBrush"] = new SolidColorBrush(txBase.R + txBase.G + txBase.B < 384
            ? Mix(txBase, Colors.Black, 0.25) : Mix(card.Color, Colors.White, 0.6));
        resources["VineTxProgressBrush"] = HorizontalFade(pelagic || moonwell || bathy || chamber || drift || island || lumiere || chroma || dossier || aedge || tape ? txSpark : inkwind || threshold ? txText : primary,
            voxel ? VineThemes.ParseColor(theme.PrimaryVariant) : inkwind || threshold || moonwell || bathy || chamber || drift || island || lumiere || chroma || dossier || aedge || tape ? primary
            : regalia ? txSpark : txWarm);
        // Lantern Hollow: luna y estrellas en hueso (el texto), no en cobre.
        resources["VineTxDecorSoftBrush"] = Decor(A(lantern ? txText : txWarm, lantern ? (byte)0x29 : (byte)0x38));
        // Inkwind rellena su horizonte con tinta (el color del texto), no con el segundo acento.
        // Lantern Hollow: colinas de papel recortado, rama y murciélago en malva de niebla.
        // Monochrome Relay: bloques de módulo en tinta; Threshold: planos de hormigón.
        resources["VineTxDecorFillBrush"] = Decor(A(voxel ? VineThemes.ParseColor(theme.PrimaryVariant) : inkwind || relay || threshold ? txText : lantern ? lhMauve : txSpark,
            inkwind || relay ? (byte)0x1F : threshold ? (byte)0x14 : (byte)0x33));

        // Marco interior del Expresivo de Astral Atlas / Wilds / Skyward (App.axaml, Border.card):
        // segundo filo inset a 3-5 px del borde, como el doble marco de css/temas.css.
        var frame = astral ? A(AtlasGold, 0x52) : wilds ? A(VineThemes.ParseColor("#D9A64E"), 0x66)
            : wayfarer ? A(txWarm, 0x4D)
            : A(alt ? Color.Parse("#2F9A7C") : SkyEnergy, 0x47);
        var cardFill = card.Color;
        resources["VineThematicFrameShadow"] = oled || !thematicExpressive ? default(BoxShadows)
            : new BoxShadows(new BoxShadow { IsInset = true, Spread = wilds ? 0 : (astral ? 3 : 4), Color = cardFill },
                new[] { new BoxShadow { IsInset = true, Spread = wilds ? 0 : (astral ? 4 : 5), Color = frame },
                        new BoxShadow { IsInset = wilds, OffsetX = wilds ? 3 : 0, Color = wilds ? frame : Colors.Transparent } });

        // Frontier: testigo naranja arriba y escuadra de acero abajo a la derecha. Verdict: sombra dura lima.
        if (thematicExpressive && !oled && (frontier || verdict))
            resources["VineThematicFrameShadow"] = frontier
                ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 2, Color = primary },
                    new[] { new BoxShadow { IsInset = true, OffsetX = -1, OffsetY = -1, Color = A(txSpark, 0x8C) } })
                : new BoxShadows(new BoxShadow { OffsetX = 6, OffsetY = 6, Color = Mix(txBase, primary, 0.55) });

        // Neon Circuit: testigo amarillo arriba y filo cian abajo a la derecha. Deep Sky: regla de telemetría abajo.
        if (thematicExpressive && !oled && (neon || deepSky))
            resources["VineThematicFrameShadow"] = neon
                ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 2, Color = primary },
                    new[] { new BoxShadow { IsInset = true, OffsetX = -1, OffsetY = -1, Color = A(txSpark, 0x8C) } })
                : new BoxShadows(new BoxShadow { IsInset = true, OffsetY = -2, Color = A(txSpark, 0x73) });
        // Voxel Grove: bisel de bloque (canto claro arriba-izquierda, oscuro abajo-derecha) y sombra dura.
        // Harvest: doble marco de madera con repisa. Van también en Sutil, como en css/temas.css.
        var txCardShadow = voxel
            ? new BoxShadows(new BoxShadow { IsInset = true, OffsetX = 2, OffsetY = 2, Color = A(Colors.White, alt ? (byte)0x1A : (byte)0xB3) },
                new[] { new BoxShadow { IsInset = true, OffsetX = -2, OffsetY = -2, Color = A(Colors.Black, alt ? (byte)0x6B : (byte)0x2E) },
                        new BoxShadow { OffsetX = 4, OffsetY = 4, Color = oled ? Colors.Transparent : A(Colors.Black, alt ? (byte)0x6B : (byte)0x29) } })
            : harvest
            ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 3, Color = cardFill },
                new[] { new BoxShadow { IsInset = true, Spread = 4, Color = A(primary, 0x61) },
                        new BoxShadow { OffsetY = 3, Color = oled ? Colors.Transparent : A(primary, 0x33) } })
            // Checkpoint: repisa de papel apilado. Inkwind: filete grueso de tinta arriba.
            : checkpoint
            ? new BoxShadows(new BoxShadow { OffsetY = 1, Color = A(txText, 0x47) },
                new[] { new BoxShadow { OffsetX = 3, OffsetY = 4, Color = oled ? Colors.Transparent : A(Colors.Black, alt ? (byte)0x47 : (byte)0x12) } })
            : inkwind ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 3, Color = txText })
            // Aetherline: corriente fina arriba (y filete de oro abajo en Expresivo). Pelagic: canto interior de vidrio.
            : aether
            ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(primary, 0x8C) },
                new[] { new BoxShadow { IsInset = true, OffsetY = -1, Color = thematicExpressive ? A(txWarm, 0x73) : Colors.Transparent } })
            : pelagic
            ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 1, Color = A(Colors.White, alt ? (byte)0xB3 : (byte)0x0D) },
                new[] { new BoxShadow { IsInset = true, OffsetY = thematicExpressive ? 2 : 1, Color = A(txSpark, 0x42) } })
            // Hearthlight: cinta de arándano arriba; en Expresivo, marco de felicitación (doble filete de oro).
            : hearth
            ? (thematicExpressive
                ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 4, Color = cardFill },
                    new[] { new BoxShadow { IsInset = true, Spread = 5, Color = A(primary, 0x4D) },
                            new BoxShadow { IsInset = true, OffsetY = 2, Color = A(txWarm, 0xB3) } })
                : new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 2, Color = A(txWarm, 0x99) }))
            // Lantern Hollow: canto malva arriba; en Expresivo, franja de papel recortado abajo.
            : lantern
            ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(lhMauve, 0x38) },
                new[] { new BoxShadow { IsInset = true, OffsetY = thematicExpressive ? -3 : 0, Color = thematicExpressive ? A(lhMauve, 0x38) : Colors.Transparent } })
            // Monochrome Relay: marco doble de 1 px. Threshold: filete rojo arriba.
            : relay
            ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 3, Color = cardFill },
                new[] { new BoxShadow { IsInset = true, Spread = 4, Color = A(txText, 0x21) } })
            : threshold ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 3, Color = primary })
            // Visor Protocol: filo cian arriba y, en Expresivo, línea ámbar de confirmación abajo.
            : visor
            ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(primary, 0x47) },
                new[] { new BoxShadow { IsInset = true, OffsetY = thematicExpressive ? -2 : 0, Color = thematicExpressive ? A(txWarm, 0x8C) : Colors.Transparent } })
            // Strandline: canto de instrumento arriba y, en Expresivo, ruta ámbar a la izquierda.
            : strand
            ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(primary, 0x33) },
                new[] { new BoxShadow { IsInset = true, OffsetX = thematicExpressive ? 2 : 0, Color = thematicExpressive ? A(txWarm, 0x8C) : Colors.Transparent } })
            // Moonwell: filete de bronce arriba; en Expresivo, doble marco grabado.
            : moonwell
            ? (thematicExpressive
                ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 4, Color = cardFill },
                    new[] { new BoxShadow { IsInset = true, Spread = 5, Color = A(primary, 0x4D) } })
                : new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(primary, 0x59) }))
            // Scarlet Silk: filo marfil arriba; en Expresivo, doble marco carmesí.
            : silk
            ? (thematicExpressive
                ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 4, Color = cardFill },
                    new[] { new BoxShadow { IsInset = true, Spread = 5, Color = A(primary, 0x40) } })
                : new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(txSpark, 0x14) }))
            // Test Chamber: bisel de panel (canto claro arriba-izquierda, junta abajo-derecha).
            : chamber
            ? new BoxShadows(new BoxShadow { IsInset = true, OffsetX = 1, OffsetY = 1, Color = A(Colors.White, alt ? (byte)0x0D : (byte)0xFF) },
                new[] { new BoxShadow { IsInset = true, OffsetX = -1, OffsetY = -1, Color = A(txText, 0x1A) },
                        new BoxShadow { OffsetY = 1, Color = oled ? Colors.Transparent : A(Colors.Black, alt ? (byte)0x47 : (byte)0x14) } })
            // Bathysphere: marco déco de doble línea de latón.
            : bathy
            ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 3, Color = cardFill },
                new[] { new BoxShadow { IsInset = true, Spread = 4, Color = A(primary, 0x38) } })
            // Wasteland Terminal: pantalla con filo de fósforo; en Expresivo, línea de estado abajo.
            : waste
            ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 1, Color = A(primary, 0x14) },
                new[] { new BoxShadow { IsInset = true, OffsetY = thematicExpressive ? -2 : 0, Color = thematicExpressive ? A(primary, 0x40) : Colors.Transparent } })
            // Atlas Drift: banda superior estrecha de azul cielo.
            : drift ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 3, Color = txSpark })
            // Regalia Manuscript: marco de manuscrito con filete interior de oro viejo.
            : regalia
            ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 3, Color = cardFill },
                new[] { new BoxShadow { IsInset = true, Spread = 4, Color = A(Color.Parse("#C49D5B"), 0x61) } })
            // Island Ledger: papel mate con sombra muy suave.
            : island
            ? new BoxShadows(new BoxShadow { OffsetY = 2, Color = oled ? Colors.Transparent : A(txText, 0x0D) },
                new[] { new BoxShadow { OffsetY = 6, Blur = 18, Color = oled ? Colors.Transparent : A(Colors.Black, alt ? (byte)0x4D : (byte)0x12) } })
            // Dunwall Ledger: línea de tinta cobre de perfil a la izquierda.
            : dunwall ? new BoxShadows(new BoxShadow { IsInset = true, OffsetX = 2, Color = A(primary, 0x8C) })
            // Lumière Nocturne: filo de luz arriba; en Expresivo, marco interior de oro ennegrecido.
            : lumiere
            ? (thematicExpressive
                ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 4, Color = cardFill },
                    new[] { new BoxShadow { IsInset = true, Spread = 5, Color = A(primary, 0x29) } })
                : new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(txText, 0x0D) }))
            // Chromatic Splash: borde vivo doble (sin cambiar la caja).
            : chroma ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 1, Color = A(primary, 0xB3) })
            // Arcade Felt: marco doble de naipe; en Expresivo, sombra dura debajo.
            : felt
            ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 3, Color = cardFill },
                thematicExpressive && !oled
                    ? new[] { new BoxShadow { IsInset = true, Spread = 4, Color = A(primary, 0x38) }, new BoxShadow { OffsetY = 4, Color = A(Colors.Black, alt ? (byte)0x1F : (byte)0x52) } }
                    : new[] { new BoxShadow { IsInset = true, Spread = 4, Color = A(primary, 0x38) } })
            // Crew Console: ribete fino; en Expresivo, franja de color de panel arriba.
            : crew ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = thematicExpressive ? 3 : 0, Spread = thematicExpressive ? 0 : 1, Color = thematicExpressive ? A(primary, 0xB3) : A(txText, 0x1F) })
            // Neon Dossier: filete violeta de expediente arriba; Twilight Cicada: filo verde de libreta.
            : dossier || cicada ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 2, Color = dossier ? A(txSpark, 0x73) : A(primary, 0x38) })
            // Golden Paradox: página con filete dorado interior.
            : paradox ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 3, Color = cardFill }, new[] { new BoxShadow { IsInset = true, Spread = 4, Color = A(primary, 0x24) } })
            // Frontier Journal: canto de cuero muy fino.
            : journal ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 1, Color = A(txWarm, 0x1A) })
            // Aether Edge: brillo satinado en el canto superior.
            : aedge ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(Colors.White, alt ? (byte)0xB3 : (byte)0x14) })
            // Lunar Handshake: borde gris de ingeniería; en Expresivo, banda cian de estado arriba.
            : lunar ? (thematicExpressive
                ? new BoxShadows(new BoxShadow { IsInset = true, Spread = 1, Color = A(txWarm, 0x29) }, new[] { new BoxShadow { IsInset = true, OffsetY = 2, Color = A(primary, 0x8C) } })
                : new BoxShadows(new BoxShadow { IsInset = true, Spread = 1, Color = A(txWarm, 0x29) }))
            // New Eridu Tape: en Expresivo, sombra dura corta desplazada (serigrafía); en Sutil, contorno fino.
            : tape ? (thematicExpressive && !oled
                ? new BoxShadows(new BoxShadow { OffsetX = 4, OffsetY = 4, Color = A(Colors.Black, alt ? (byte)0xD9 : (byte)0x8C) })
                : new BoxShadows(new BoxShadow { IsInset = true, Spread = 1, Color = A(txText, 0x1F) }))
            // Astral Passage: filete de latón arriba, como una tarjeta de ruta.
            : passage ? new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 2, Color = A(txSpark, 0x66) })
            : default(BoxShadows);
        resources["VineTxCardShadow"] = txCardShadow;
        if (thematicExpressive && (voxel || harvest || checkpoint || aether || inkwind || pelagic || hearth || lantern || relay || visor || threshold || strand || moonwell || silk || chamber || bathy || waste || drift || regalia || island || dunwall || lumiere || chroma || felt || crew || dossier || paradox || cicada || journal || aedge || lunar || tape || passage)) resources["VineThematicFrameShadow"] = txCardShadow;

        // Gramática de Signal Mist (estilos :is(Window).signal-mist de App.axaml).
        var smInk = Color.Parse(alt ? "#FFFAF0" : "#141613");
        var smCream = Color.Parse(alt ? "#262B29" : "#F1E7CC");
        var smSage = Color.Parse(alt ? "#4F5A4B" : "#A7B0A3");
        var smWood = Color.Parse("#6B5946");
        var smWoodDark = Color.Parse("#4F4134");
        resources["VineSignalInkBrush"] = new SolidColorBrush(smInk);
        resources["VineSignalCreamBrush"] = new SolidColorBrush(smCream);
        resources["VineSignalSageBrush"] = new SolidColorBrush(smSage);
        resources["VineSignalWoodBrush"] = new SolidColorBrush(smWood);
        resources["VineSignalFieldBrush"] = new SolidColorBrush(Color.Parse(alt ? "#FFFAF0" : "#141615"));
        resources["VineSignalEdgeBrush"] = new SolidColorBrush(Color.FromArgb(0x80, primary.R, primary.G, primary.B));
        resources["VineSignalSageEdgeBrush"] = new SolidColorBrush(Color.FromArgb(0x4D, smSage.R, smSage.G, smSage.B));
        resources["VineSignalHoverBrush"] = new SolidColorBrush(Color.FromArgb(0x1F, smSage.R, smSage.G, smSage.B));
        // Placa de rótulo: tira de madera oscura delante del mostaza.
        resources["VineSignalPlateBrush"] = Notched(smWoodDark, primary, 0.035);
        resources["VineSignalLitBrush"] = VerticalFade(VineThemes.ParseColor(theme.PrimaryVariant), primary, 1);
        resources["VineSignalKeyBrush"] = alt ? VerticalFade(Color.Parse("#FFFAF0"), Color.Parse("#EFE6CF"), 1) : VerticalFade(Color.Parse("#2F3532"), Color.Parse("#222725"), 1);
        // Regla de sintonizador: marcas de 1 px cada 8 px (degradado repetido, sin bitmaps).
        resources["VineSignalTicksBrush"] = new LinearGradientBrush
        {
            SpreadMethod = GradientSpreadMethod.Repeat,
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(8, 0, RelativeUnit.Absolute),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(0x99, primary.R, primary.G, primary.B), 0), new GradientStop(Color.FromArgb(0x99, primary.R, primary.G, primary.B), 0.125),
                new GradientStop(Colors.Transparent, 0.125), new GradientStop(Colors.Transparent, 1),
            },
        };
        resources["VineSignalStripesBrush"] = new LinearGradientBrush
        {
            SpreadMethod = GradientSpreadMethod.Repeat,
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(8, 0, RelativeUnit.Absolute),
            GradientStops = { new GradientStop(primary, 0), new GradientStop(primary, 0.75), new GradientStop(Color.Parse("#B88D22"), 0.75), new GradientStop(Color.Parse("#B88D22"), 1) },
        };
        // Capa de MainWindow: líneas de barrido (tesela 1×3) y bancos de niebla salvia. Transparentes en OLED.
        resources["VineSignalScanBrush"] = new LinearGradientBrush
        {
            SpreadMethod = GradientSpreadMethod.Repeat,
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(0, 3, RelativeUnit.Absolute),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(oled ? (byte)0 : (byte)0x24, 0, 0, 0), 0), new GradientStop(Color.FromArgb(oled ? (byte)0 : (byte)0x24, 0, 0, 0), 0.34),
                new GradientStop(Colors.Transparent, 0.34), new GradientStop(Colors.Transparent, 1),
            },
        };
        Color Fog(byte a) => Color.FromArgb(oled ? (byte)0 : a, smSage.R, smSage.G, smSage.B);
        resources["VineSignalFogBrush"] = new SolidColorBrush(Fog(0x1A));
        resources["VineSignalFogLightBrush"] = new SolidColorBrush(Fog(0x10));
        resources["VineSignalFogFloorBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Fog(0), 0.55), new GradientStop(Fog(0x1A), 1) },
        };
        resources["VineSignalCardShadow"] = oled ? default(BoxShadows)
            : new BoxShadows(new BoxShadow { IsInset = true, Blur = 40, Color = Color.FromArgb(0x73, 0, 0, 0) },
                new[] { new BoxShadow { OffsetY = 10, Blur = 30, Color = Color.FromArgb(0x73, 0, 0, 0) } });
        resources["VineSignalCardShadowHover"] = oled ? default(BoxShadows)
            : new BoxShadows(new BoxShadow { IsInset = true, Blur = 40, Color = Color.FromArgb(0x59, 0, 0, 0) },
                new[] { new BoxShadow { Spread = 1, Color = Color.FromArgb(0x99, primary.R, primary.G, primary.B) }, new BoxShadow { Blur = 18, Color = Color.FromArgb(0x38, primary.R, primary.G, primary.B) } });
        resources["VineSignalTooltipShadow"] = new BoxShadows(new BoxShadow { OffsetY = 14, Blur = 34, Color = Color.FromArgb(0x80, 0, 0, 0) });


        // Capa de fondo de Blue Hour (MainWindow): luz desde la superficie, arcos y banda de agua.
        // En OLED los pinceles quedan transparentes: nada iluminado de forma estática.
        Color Glow(byte a) => Color.FromArgb(oled ? (byte)0 : a, primary.R, primary.G, primary.B);
        resources["VineBlueHourGlowBrush"] = VerticalFade(Glow(0x33), Glow(0), 0.45);
        resources["VineBlueHourLineBrush"] = new SolidColorBrush(Glow(0x47));
        resources["VineBlueHourBandBrush"] = new SolidColorBrush(Glow(0x10));
        resources["VineBlueHourBubbleBrush"] = new SolidColorBrush(Color.FromArgb(oled ? (byte)0 : (byte)0x38, 0xEA, 0xF4, 0xFA));
        // Gramática de Blue Hour (estilos :is(Window).blue-hour de App.axaml).
        Color A(Color c, byte a) => Color.FromArgb(a, c.R, c.G, c.B);
        var ice = Color.Parse(alt ? "#0B1626" : "#EAF4FA");
        var ink = Color.Parse(alt ? "#F6FAFC" : "#0B1626");
        var pink = Color.Parse(alt ? "#C2386A" : "#FF6F9C");
        var bhBase = VineThemes.ParseColor(theme.Background);
        resources["VineBlueHourIceBrush"] = new SolidColorBrush(ice);
        resources["VineBlueHourInkBrush"] = new SolidColorBrush(ink);
        resources["VineBlueHourPinkBrush"] = new SolidColorBrush(pink);
        resources["VineBlueHourCyan1Brush"] = new SolidColorBrush(primary);
        resources["VineBlueHourCyan2Brush"] = new SolidColorBrush(Mix(primary, ice, 0.30));
        resources["VineBlueHourCyan3Brush"] = new SolidColorBrush(Mix(primary, ice, 0.55));
        resources["VineBlueHourGlassBrush"] = new SolidColorBrush(Color.FromArgb(0x8C, bhBase.R, bhBase.G, bhBase.B));
        resources["VineBlueHourFieldBrush"] = new SolidColorBrush(A(ink, 0xB3));
        resources["VineBlueHourPopupBrush"] = new SolidColorBrush(Color.FromArgb(0xF0, bhBase.R, bhBase.G, bhBase.B));
        resources["VineBlueHourEdgeBrush"] = new SolidColorBrush(A(primary, 0x73));
        resources["VineBlueHourHoverBrush"] = new SolidColorBrush(A(primary, 0x1F));
        resources["VineBlueHourIcePlateBrush"] = Notched(pink, ice, 0.05);
        resources["VineBlueHourCyanPlateBrush"] = Notched(pink, primary, 0.05);
        // Placa del ítem activo: extremos inclinados transparentes, cuña rosa y hielo.
        resources["VineBlueHourNavPlateBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0.35, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(A(pink, 0), 0.04), new GradientStop(pink, 0.04), new GradientStop(pink, 0.11),
                new GradientStop(ice, 0.11), new GradientStop(ice, 0.96), new GradientStop(A(ice, 0), 0.96),
            },
        };
        resources["VineBlueHourTriToneBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops = { new GradientStop(primary, 0), new GradientStop(Mix(primary, ice, 0.30), 0.5), new GradientStop(Mix(primary, ice, 0.55), 1) },
        };
        // Estela bajo el título: línea de luz de 2 px en el borde inferior.
        resources["VineBlueHourUnderlineBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Colors.Transparent, 0.92), new GradientStop(primary, 0.92), new GradientStop(primary, 1) },
        };
        resources["VineBlueHourCardShadow"] = oled ? default(BoxShadows)
            : new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(primary, 0x57) },
                new[] { new BoxShadow { OffsetY = 8, Blur = 28, Color = Color.FromArgb(0x73, 3, 8, 18) } });
        resources["VineBlueHourCardShadowHover"] = oled ? default(BoxShadows)
            : new BoxShadows(new BoxShadow { IsInset = true, OffsetY = 1, Color = A(primary, 0x57) },
                new[] { new BoxShadow { Blur = 28, Spread = 1, Color = A(primary, 0x40) }, new BoxShadow { OffsetY = 10, Blur = 30, Color = Color.FromArgb(0x80, 3, 8, 18) } });
        resources["VineBlueHourGlow"] = oled ? null : new DropShadowEffect { OffsetX = 0, OffsetY = 0, BlurRadius = 16, Color = primary, Opacity = 0.55 };
        resources["VineBlueHourGlowSoft"] = oled ? null : new DropShadowEffect { OffsetX = 0, OffsetY = 0, BlurRadius = 12, Color = primary, Opacity = 0.4 };

        // Separador de luz (barras superior e inferior): se apaga hacia los extremos.
        resources["VineBlueHourRuleBrush"] = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.FromArgb(0, primary.R, primary.G, primary.B), 0),
                new GradientStop(Color.FromArgb(0x99, primary.R, primary.G, primary.B), 0.3),
                new GradientStop(Color.FromArgb(0, primary.R, primary.G, primary.B), 1),
            },
        };

        // Expresivo: toda la interfaz pasa a esquinas vivas y los estilos
        // Window.phantom-expressive de App.axaml (placas, sombras duras, capa de
        // rayos) leen estos recursos. Fuera de Expresivo no se usan.
        ApplyRadii(resources, square || expressive);
        var pInk = alt ? PhantomPaper : PhantomInk;
        var pPaper = alt ? PhantomInk : PhantomPaper;
        resources["VinePhantomInkBrush"] = new SolidColorBrush(pInk);
        resources["VinePhantomPaperBrush"] = new SolidColorBrush(pPaper);
        resources["VinePhantomPlateBrush"] = SlantedBand(primary);
        resources["VinePhantomPaperPlateBrush"] = SlantedBand(pPaper);
        resources["VinePhantomInkPlateBrush"] = SlantedBand(pInk);
        resources["VinePhantomFieldBrush"] = new SolidColorBrush(Color.FromArgb(0xE0, pInk.R, pInk.G, pInk.B));
        // Sombras duras (sin desenfoque) de css/temas.css; en OLED fuera las superficies iluminadas.
        resources["VinePhantomShadow"] = oled ? default(BoxShadows)
            : new BoxShadows(new BoxShadow { IsInset = true, OffsetX = 4, Color = primary },
                new[] { new BoxShadow { OffsetX = 5, OffsetY = 5, Color = primary } });
        resources["VinePhantomShadowLift"] = oled ? default(BoxShadows)
            : new BoxShadows(new BoxShadow { IsInset = true, OffsetX = 4, Color = primary },
                new[] { new BoxShadow { OffsetX = 8, OffsetY = 8, Color = primary } });
        resources["VinePhantomDropAccent"] = HardDrop(primary, 3, oled);
        resources["VinePhantomDropAccentHover"] = HardDrop(primary, 4, oled);
        resources["VinePhantomDropPaper"] = HardDrop(pPaper, 3, oled);
        resources["VinePhantomDropPaperHover"] = HardDrop(pPaper, 4, oled);
        // Fondo: Sutil solo deja la banda carmesí al 6 %; Expresivo añade rayos, filo y semitono.
        Color Alpha(Color c, byte a) => Color.FromArgb(expressive ? a : (byte)0, c.R, c.G, c.B);
        resources["VinePhantomRayBrush"] = new SolidColorBrush(Alpha(primary, 0x1A));
        resources["VinePhantomSlabBrush"] = new SolidColorBrush(Color.FromArgb(expressive ? (byte)0x3D : (byte)0x0F, primary.R, primary.G, primary.B));
        resources["VinePhantomInkLineBrush"] = new SolidColorBrush(Alpha(pInk, 0xFF));
        resources["VinePhantomStripeBrush"] = new SolidColorBrush(Alpha(pPaper, 0x17));
        resources["VinePhantomDotsBrush"] = HalftoneDots(Color.FromArgb(0x33, primary.R, primary.G, primary.B));
        // Barras de progreso: franjas diagonales carmesí.
        var deep = Color.Parse("#B8172A");
        resources["VinePhantomStripesBrush"] = new LinearGradientBrush
        {
            SpreadMethod = GradientSpreadMethod.Repeat,
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(11.3, 11.3, RelativeUnit.Absolute),
            GradientStops = { new GradientStop(primary, 0), new GradientStop(primary, 0.5), new GradientStop(deep, 0.5), new GradientStop(deep, 1) },
        };
        // Raíl de navegación rayado: degradado repetido de corte duro (sin teselas ni bitmaps).
        var stripe = Color.FromArgb(0x24, primary.R, primary.G, primary.B);
        resources["VinePhantomNavBrush"] = new LinearGradientBrush
        {
            SpreadMethod = GradientSpreadMethod.Repeat,
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Absolute),
            EndPoint = new RelativePoint(16, 16, RelativeUnit.Absolute),
            GradientStops = { new GradientStop(card.Color, 0), new GradientStop(card.Color, 0.78), new GradientStop(stripe, 0.78), new GradientStop(stripe, 1) },
        };


        return new Dictionary<string, bool>
        {
            [PhantomClass] = phantom,
            [PhantomExpressiveClass] = expressive,
            [BlueHourClass] = blueHour,
            [SignalMistClass] = signalMist,
            [AstralAtlasClass] = astral,
            [WildsClass] = wilds,
            [SkywardClass] = skyward,
            [FrontierClass] = frontier,
            [WayfarerClass] = wayfarer,
            [VerdictClass] = verdict,
            [NeonCircuitClass] = neon,
            [VoxelGroveClass] = voxel,
            [HarvestClass] = harvest,
            [DeepSkyClass] = deepSky,
            [CheckpointClass] = checkpoint,
            [AetherlineClass] = aether,
            [InkwindClass] = inkwind,
            [PelagicClass] = pelagic,
            [HearthlightClass] = hearth,
            [LanternHollowClass] = lantern,
            [MonochromeRelayClass] = relay,
            [VisorProtocolClass] = visor,
            [ThresholdClass] = threshold,
            [StrandlineClass] = strand,
            [MoonwellClass] = moonwell,
            [ScarletSilkClass] = silk,
            [TestChamberClass] = chamber,
            [BathysphereClass] = bathy,
            [WastelandTerminalClass] = waste,
            [AtlasDriftClass] = drift,
            [RegaliaManuscriptClass] = regalia,
            [IslandLedgerClass] = island,
            [DunwallLedgerClass] = dunwall,
            [LumiereNocturneClass] = lumiere,
            [ChromaticSplashClass] = chroma,
            [ArcadeFeltClass] = felt,
            [CrewConsoleClass] = crew,
            [NeonDossierClass] = dossier,
            [GoldenParadoxClass] = paradox,
            [TwilightCicadaClass] = cicada,
            [FrontierJournalClass] = journal,
            [AetherEdgeClass] = aedge,
            [LunarHandshakeClass] = lunar,
            [NewEriduTapeClass] = tape,
            [AstralPassageClass] = passage,
            [ThematicExpressiveClass] = thematicExpressive,
        };
    }


    private static void ApplyRadii(Avalonia.Controls.IResourceDictionary resources, bool square)
    {
        CornerRadius Radius(double value) => new(square ? 0 : value);
        resources["VineBorderRadius"] = square ? 0.0 : 8.0;
        resources["VineRadiusIndicator"] = Radius(2);
        resources["VineRadiusXs"] = Radius(4);
        resources["VineRadiusSm"] = Radius(6);
        resources["VineRadiusMd"] = Radius(8);
        resources["VineRadiusLg"] = Radius(12);
        resources["VineRadiusDock"] = Radius(14);
        resources["VineRadiusXl"] = Radius(16);
        resources["VineRadiusTop"] = square ? new CornerRadius(0) : new CornerRadius(8, 8, 0, 0);
        // Claves propias de SukiUI: botones, cuadros de texto, combos, etc.
        resources["SmallCornerRadius"] = Radius(8);
        resources["MediumCornerRadius"] = Radius(15);
    }

    private static LinearGradientBrush CornerCut(Color accent, Color card, double leg) => new()
    {
        // Gradiente a 45° entre (0,0) y (2·leg, 2·leg): el corte cae en x + y = leg.
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Absolute),
        EndPoint = new RelativePoint(leg * 2, leg * 2, RelativeUnit.Absolute),
        GradientStops = { new GradientStop(accent, 0), new GradientStop(accent, 0.5), new GradientStop(card, 0.5), new GradientStop(card, 1) },
    };

    private static LinearGradientBrush HorizontalFade(Color left, Color right) => new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
        GradientStops = { new GradientStop(left, 0), new GradientStop(right, 1) },
    };

    private static LinearGradientBrush VerticalFade(Color top, Color bottom, double stop) => new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops = { new GradientStop(top, 0), new GradientStop(bottom, stop), new GradientStop(bottom, 1) },
    };

    private static LinearGradientBrush GlassCard(Color accent, Color card)
    {
        var top = Mix(card, accent, 0.07);
        var sheen = Mix(card, Colors.White, 0.045);
        var shard = Color.FromArgb(0x99, accent.R, accent.G, accent.B);
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(shard, 0), new GradientStop(shard, 0.03), new GradientStop(top, 0.03),
                new GradientStop(card, 0.4), new GradientStop(card, 0.52), new GradientStop(sheen, 0.52),
                new GradientStop(sheen, 0.58), new GradientStop(card, 0.58), new GradientStop(card, 1),
            },
        };
    }

    private static LinearGradientBrush Notched(Color notch, Color fill, double width) => new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
        EndPoint = new RelativePoint(1, 0.25, RelativeUnit.Relative),
        GradientStops = { new GradientStop(notch, 0), new GradientStop(notch, width), new GradientStop(fill, width), new GradientStop(fill, 1) },
    };

    private static Color Mix(Color a, Color b, double t) => Color.FromRgb(
        (byte)Math.Round(a.R + (b.R - a.R) * t), (byte)Math.Round(a.G + (b.G - a.G) * t), (byte)Math.Round(a.B + (b.B - a.B) * t));

    private static DropShadowEffect? HardDrop(Color color, double offset, bool oled) =>
        oled ? null : new DropShadowEffect { OffsetX = offset, OffsetY = offset, BlurRadius = 0, Color = color, Opacity = 1 };

    private static DrawingBrush HalftoneDots(Color dot) => new()
    {
        TileMode = TileMode.Tile,
        Stretch = Stretch.None,
        SourceRect = new RelativeRect(0, 0, 15, 15, RelativeUnit.Absolute),
        DestinationRect = new RelativeRect(0, 0, 15, 15, RelativeUnit.Absolute),
        Drawing = new DrawingGroup
        {
            Children =
            {
                // Rectángulo transparente: fija el tamaño de la tesela (si no, sería el del punto).
                new GeometryDrawing { Brush = Brushes.Transparent, Geometry = new RectangleGeometry(new Rect(0, 0, 15, 15)) },
                new GeometryDrawing { Brush = new SolidColorBrush(dot), Geometry = new EllipseGeometry(new Rect(6, 6, 3, 3)) },
            },
        },
    };

    private static LinearGradientBrush SlantedBand(Color fill)
    {
        var clear = Color.FromArgb(0, fill.R, fill.G, fill.B);
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0.45, RelativeUnit.Relative),
            GradientStops = { new GradientStop(clear, 0.07), new GradientStop(fill, 0.07), new GradientStop(fill, 0.93), new GradientStop(clear, 0.93) },
        };
    }

    private static double RelativeLuminance(Color c)
    {
        static double Lin(byte v) { var s = v / 255.0; return s <= 0.04045 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4); }
        return 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);
    }

    public static string ToAvaloniaFamily(string? fontId)
    {
        var spec = FontCatalogService.GetInfo(fontId);
        var families = spec.Stack.Split(',')
            .Select(part => part.Trim().Trim('"', '\''))
            .Where(part => part.Length > 0)
            .Where(part => part is not ("system-ui" or "sans-serif" or "serif" or "monospace"
                or "cursive" or "fantasy" or "ui-sans-serif" or "ui-serif" or "ui-monospace"
                or "-apple-system" or "BlinkMacSystemFont" or "emoji" or "math" or "fangsong"))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(4)
            .ToList();
        if (families.Count == 0) families.Add(FontCatalogService.GetLabel(FontCatalogService.DefaultId));
        // Descargada (WebFonts) va delante; el resto de la pila sigue de respaldo para glifos que no tenga.
        if (WebFonts.FamilyFor(spec) is { } web) families.Insert(0, web);
        return string.Join(", ", families);
    }
}
