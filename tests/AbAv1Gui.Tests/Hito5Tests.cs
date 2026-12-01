using AbAv1Gui.Core.Automation;
using AbAv1Gui.Core.History;
using AbAv1Gui.Core.Persistence;
using AbAv1Gui.Core.Queue;
using AbAv1Gui.Core.Runner;
using AbAv1Gui.Core.Settings;
using AbAv1Gui.Core.Tools;
using AbAv1Gui.Desktop.Services;
using AbAv1Gui.Desktop.ViewModels;

namespace AbAv1Gui.Tests;

/// <summary>Hito 5: horario, uso del PC, perfiles por carpeta, carpetas vigiladas, Estimar e historial.</summary>
public class Hito5Tests
{
    private static TimeOnly T(int h, int m = 0) => new(h, m);

    [Theory]
    [InlineData(1, 0, 8, 0, 3, true)]
    [InlineData(1, 0, 8, 0, 8, false)] // el fin no se incluye
    [InlineData(23, 0, 7, 0, 23, true)] // cruza la medianoche
    [InlineData(23, 0, 7, 0, 2, true)]
    [InlineData(23, 0, 7, 0, 12, false)]
    [InlineData(5, 0, 5, 0, 12, true)] // inicio = fin: todo el día
    public void TimeWindow_Contains(int sh, int sm, int eh, int em, int now, bool expected) =>
        Assert.Equal(expected, TimeWindow.Contains(T(now), T(sh, sm), T(eh, em)));

    [Fact]
    public void TimeWindow_NextStart_TodayOrTomorrow()
    {
        var now = new DateTime(2026, 12, 1, 10, 0, 0);
        Assert.Equal(new DateTime(2026, 12, 1, 23, 0, 0), TimeWindow.NextStart(now, T(23)));
        Assert.Equal(new DateTime(2026, 12, 2, 1, 0, 0), TimeWindow.NextStart(now, T(1)));
        Assert.Equal(new DateTime(2026, 12, 2, 10, 0, 0), TimeWindow.NextStart(now, T(10))); // justo ahora: la próxima
    }

    [Theory]
    [InlineData("1:30", true)]
    [InlineData("01:30", true)]
    [InlineData("25:00", false)]
    [InlineData("abc", false)]
    [InlineData(null, false)]
    public void TimeWindow_Parse(string? text, bool ok) => Assert.Equal(ok, TimeWindow.Parse(text) is not null);

    [Fact]
    public void ActivityGate_PausesAtOnce_ResumesOnlyAfterIdleMinutes()
    {
        var gate = new ActivityGate();
        var resume = TimeSpan.FromMinutes(5);
        Assert.False(gate.Update(TimeSpan.FromHours(1), resume));
        Assert.True(gate.Update(TimeSpan.FromSeconds(2), resume)); // tocó el ratón
        Assert.True(gate.Update(TimeSpan.FromMinutes(2), resume)); // aún no han pasado 5 min
        Assert.False(gate.Update(TimeSpan.FromMinutes(5), resume));
        Assert.True(gate.Update(TimeSpan.FromSeconds(1), resume));
        Assert.False(gate.Update(null, resume)); // el SO no sabe decirlo: nunca bloquea
    }

    [Theory]
    [InlineData(true, false, false, false, true, true, AutoAction.Start)]
    [InlineData(true, false, false, false, true, false, AutoAction.None)] // sin motivo para arrancar (el usuario la paró)
    [InlineData(true, false, false, false, false, true, AutoAction.None)] // nada pendiente
    [InlineData(false, true, false, false, true, false, AutoAction.Pause)]
    [InlineData(false, true, true, false, true, false, AutoAction.None)] // ya en pausa (del usuario)
    [InlineData(true, true, true, true, true, false, AutoAction.Resume)]
    [InlineData(true, true, true, false, true, false, AutoAction.None)] // pausa del usuario: no se toca
    public void AutoPilot_Decide(bool allowed, bool running, bool paused, bool byUs, bool pending, bool startNow, AutoAction expected) =>
        Assert.Equal(expected, AutoPilot.Decide(allowed, running, paused, byUs, pending, startNow));

    [Fact]
    public void ProfileRules_MostSpecificFolderWins_AndSiblingPrefixDoesNotMatch()
    {
        var root = Path.Combine(Path.GetTempPath(), "eikoma-profiles");
        var anime = new EncodeProfile(MinVmaf: 93);
        var movies = new EncodeProfile(MinVmaf: 96);
        var special = new EncodeProfile(MinVmaf: 90);
        var s = new AppSettings
        {
            FolderProfiles =
            [
                new FolderProfile(Path.Combine(root, "Anime"), anime),
                new FolderProfile(Path.Combine(root, "Anime", "Special"), special),
                new FolderProfile(Path.Combine(root, "Movies") + Path.DirectorySeparatorChar, movies),
            ],
        };
        Assert.Same(anime, ProfileRules.For(Path.Combine(root, "Anime", "Show", "e1.mkv"), s));
        Assert.Same(special, ProfileRules.For(Path.Combine(root, "Anime", "Special", "e1.mkv"), s));
        Assert.Same(movies, ProfileRules.For(Path.Combine(root, "Movies", "m.mkv"), s));
        Assert.Same(s.Profile, ProfileRules.For(Path.Combine(root, "Anime2", "e1.mkv"), s));
    }

    [Fact]
    public void FolderWatch_NeedsSameSizeTwice_OldDate_AndNoWriter()
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var old = now.AddHours(-1);
        var times = new Dictionary<string, DateTime> { ["old"] = old, ["seen"] = old, ["copying"] = now.AddSeconds(-30), ["stalled"] = old, ["locked"] = old };
        var sizes = new Dictionary<string, long> { ["old"] = 5, ["seen"] = 5, ["copying"] = 5, ["stalled"] = 5, ["locked"] = 5 };
        var last = new Dictionary<string, long>();
        var seen = new HashSet<string> { "seen" };
        IReadOnlyList<string> Poll() => FolderWatch.NewFiles(times.Keys, seen, p => times[p], p => sizes[p], p => p != "locked", last, now);

        Assert.Empty(Poll()); // primer sondeo: aún no hay tamaño anterior
        sizes["stalled"] = 9; // un torrent parado sigue creciendo de vez en cuando
        Assert.Equal(["old"], Poll());
        Assert.Equal(["old", "stalled"], Poll().Order());
    }

    [Fact]
    public void ProfileRules_DriveRootFolder()
    {
        var root = Path.GetPathRoot(Path.GetTempPath())!;
        var anime = new EncodeProfile(MinVmaf: 93);
        var s = new AppSettings { FolderProfiles = [new FolderProfile(root, anime)] };
        Assert.Same(anime, ProfileRules.For(Path.Combine(root, "Anime", "e1.mkv"), s));
    }

    [Fact]
    public void DesktopExec_EscapesPerSpec_AndRejectsNewlines()
    {
        Assert.Equal(@"""/a b/c\\$x%%""", Autostart.DesktopExec("/a b/c$x%"));
        Assert.Throws<IOException>(() => Autostart.DesktopExec("/a\nExec=evil"));
    }

    [Fact]
    public void FolderWatcher_BaselineThenOnlyNewSettledFiles()
    {
        var dir = Directory.CreateTempSubdirectory("eikoma-watch-").FullName;
        var existing = Path.Combine(dir, "Ep 1.mkv");
        File.WriteAllBytes(existing, [1]);
        var settings = new AppSettings { WatchedFolders = [dir] };
        var watcher = new FolderWatcher(settings, new AtomicJsonStore<HashSet<string>>(Path.Combine(dir, "seen", "seen.json")));
        watcher.Baseline(dir);

        var fresh = Path.Combine(dir, "Ep 2.mkv");
        File.WriteAllBytes(fresh, [1]);
        Assert.Empty(watcher.Poll(DateTime.UtcNow)); // recién copiado
        Assert.Equal([fresh], watcher.Poll(DateTime.UtcNow.AddMinutes(5))); // mismo tamaño que en el sondeo anterior
        Assert.Empty(watcher.Poll(DateTime.UtcNow.AddMinutes(15))); // ya visto
    }

    [Theory]
    [InlineData("Show", "Season 2", "Show")]
    [InlineData("Show", "Temporada 1", "Show")]
    [InlineData("Show", "S03", "Show")]
    [InlineData("Show", "Specials", "Show")]
    [InlineData("Library", "Movie (2020)", "Movie (2020)")]
    public void HistoryStats_SeriesOf(string parent, string folder, string expected) =>
        Assert.Equal(expected, HistoryStats.SeriesOf(Path.Combine(Path.GetTempPath(), parent, folder, "e1.mkv")));

    [Fact]
    public void HistoryStats_BySeries_SumsAndOrdersBySaved()
    {
        var d = DateTimeOffset.Now;
        var totals = HistoryStats.BySeries(
        [
            new HistoryEntry(d, "a1", "A", 100, 40),
            new HistoryEntry(d, "a2", "a", 100, 60),
            new HistoryEntry(d, "b1", "B", 1000, 100),
            new HistoryEntry(d, "c1", "C", 100, 150), // salió más grande: no resta
        ]);
        Assert.Equal(["B", "A", "C"], totals.Select(t => t.Series));
        Assert.Equal(new SeriesTotal("A", 2, 200, 100), totals[1]);
        Assert.Equal(0, totals[2].SavedBytes);
    }

    [Fact]
    public void Parser_ReadsPredictedEncodeSeconds()
    {
        var done = Assert.IsType<SearchDone>(AbAv1Parser.ParseStdout(
            "{\"crf\":30,\"predicted_encode_percent\":40,\"predicted_encode_seconds\":3600.5,\"predicted_encode_size\":1,\"type\":\"crf-search-done\",\"vmaf\":95}"));
        Assert.Equal(3600.5, done.PredictedSeconds);
    }

    [Fact]
    public void CommandBuilder_Frame_SeeksBeforeInput()
    {
        var args = CommandBuilder.Frame("in.mkv", 12.5, "out.png");
        Assert.True(args.ToList().IndexOf("-ss") < args.ToList().IndexOf("-i"));
        Assert.Equal(["-frames:v", "1", "out.png"], args.TakeLast(3));
    }

    [Fact]
    public async Task Runner_EstimateOnly_FindsCrfAndLeavesPending_ThenEncodeSkipsSearch()
    {
        var dir = Path.Combine(Path.GetTempPath(), "eikoma-estimate");
        var source = Path.Combine(dir, "Ep 1.mkv");
        var files = new FakeFiles();
        files.Files[source] = 100 * 1024 * 1024;
        var tools = new FakeTools(files);
        var queue = new EncodeQueue();
        var settings = new AppSettings();
        queue.Add(source, dir, settings.Profile, files.Files[source]);
        var runner = new QueueRunner(queue, () => settings, tools, files, () => { });

        await runner.RunAsync(CancellationToken.None, estimateOnly: true);
        var item = queue.Items[0];
        Assert.Equal(ItemState.Pending, item.State);
        Assert.NotNull(item.FoundCrf);
        Assert.NotNull(item.PredictedPercent);
        Assert.DoesNotContain(tools.Calls, c => c.Args[0] == "encode");

        await runner.RunAsync(CancellationToken.None, estimateOnly: true); // ya estimado: no se repite
        Assert.Single(tools.CallsOf("crf-search"));

        await runner.RunAsync(CancellationToken.None);
        Assert.Equal(ItemState.Done, item.State);
        Assert.Single(tools.CallsOf("crf-search"));
    }

    [Fact]
    public void Settings_Normalize_FixesTimesAndKeepsTimeMode()
    {
        var s = new AppSettings { ScheduleStart = "99:99", NightStart = "x", ThemeMode = "time", IdleMinutes = 0 };
        s.Normalize();
        Assert.Equal("01:00", s.ScheduleStart);
        Assert.Equal("20:00", s.NightStart);
        Assert.Equal("time", s.ThemeMode);
        Assert.Equal(1, s.IdleMinutes);
    }


    [Fact]
    public async Task Automation_StartsWhenWindowOpens_PausesWhenItCloses_UserPauseIsKept()
    {
        var files = new FakeFiles();
        var queue = new EncodeQueue();
        var source = Path.Combine(Path.GetTempPath(), "eikoma-auto", "e1.mkv");
        files.Files[source] = 10;
        queue.Add(source, Path.GetDirectoryName(source)!, new EncodeProfile(), 10);
        var settings = new AppSettings { ScheduleEnabled = true, ScheduleStart = "01:00", ScheduleEnd = "08:00" };
        var hold = new TaskCompletionSource();
        var tools = new FakeTools(files) { DuringEncode = _ => hold.Task };
        var vm = new QueueViewModel(queue, () => settings, tools, files, () => { }, _ => { }, _ => Task.CompletedTask, a => a());
        var now = new DateTime(2026, 12, 1, 0, 59, 0);
        var auto = new AutomationService(settings, vm, () => null, () => now);

        auto.Tick();
        Assert.False(vm.IsRunning);
        now = now.AddMinutes(2); // 01:01: se abre la franja
        auto.Tick();
        Assert.True(vm.IsRunning);
        await WaitUntil(() => vm.CurrentStatus == Localizer.Instance["state.Encoding"]);

        now = now.AddHours(7); // 08:01: se cierra
        auto.Tick();
        Assert.True(vm.IsHardPaused);
        Assert.True(vm.PausedByAutomation);

        now = now.AddHours(17); // 01:01 del día siguiente
        auto.Tick();
        Assert.False(vm.IsHardPaused);

        vm.TogglePauseCommand.Execute(null); // pausa del usuario dentro de la franja
        auto.Tick();
        Assert.True(vm.IsHardPaused);
        Assert.False(vm.PausedByAutomation);

        now = now.AddHours(8); // fuera de la franja con la pausa del usuario: nada cambia
        auto.Tick();
        vm.TogglePauseCommand.Execute(null); // el usuario reanuda fuera de horario: manda hasta que acabe la ejecución
        auto.Tick();
        Assert.False(vm.IsHardPaused);
        Assert.True(vm.UserOverride);

        vm.Stop();
        hold.SetResult();
        await WaitUntil(() => !vm.IsRunning);
        Assert.True(vm.StoppedByUser);
        auto.RequestStart(); // llegan vídeos vigilados tras "Detener": no se rearranca
        auto.Tick();
        Assert.False(vm.IsRunning);
        KeepAwake.Set(false);
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++) await Task.Delay(10);
        Assert.True(condition());
    }
}
