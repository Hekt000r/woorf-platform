using Woorf.Engine.DataModel;
using Woorf.Engine.Scheduling;
using Woorf.Engine.Scripting;

static class SoundPlaybackTests
{
    internal static int Run()
    {
        var failures = 0;
        foreach (var (name, test) in new (string, Action<Sound, LuauSession>)[]
        {
            ("sound playback loads the clip and advances its playhead", CheckPlayback),
            ("non-looping sound fires Ended once at natural completion", CheckEnded),
            ("stopping a sound does not fire Ended", CheckStop),
        })
        {
            var directory = Directory.CreateTempSubdirectory("woorf-sound-");
            try
            {
                Directory.CreateDirectory(Path.Combine(directory.FullName, "sounds"));
                WriteClip(Path.Combine(directory.FullName, "sounds", "tone.wav"));
                var game = new DataModel { DataDirectory = Path.Combine(directory.FullName, ".woorf", "data") };
                using var session = new LuauSession(game, new TestClock());
                var sound = (Sound)Instance.CreateRuntime("Sound");
                sound.Name = "Tone";
                sound.Parent = game.Workspace;
                sound.SoundId = "rbxasset://sounds/tone.wav";
                test(sound, session);
                Console.WriteLine($"PASS {name}");
            }
            catch (Exception error)
            {
                failures++;
                Console.Error.WriteLine($"FAIL {name}: {error.Message}");
            }
            finally { directory.Delete(true); }
        }
        return failures;
    }

    private static void CheckPlayback(Sound sound, LuauSession session)
    {
        Execute(session, "workspace.Tone.PlaybackSpeed = 2; workspace.Tone:Play()");
        session.Step(0);
        session.Step(0.25);
        Execute(session, "assert(workspace.Tone.TimeLength == 1 and workspace.Tone.TimePosition == 0.5, 'clip duration and playhead must reflect playback')");
    }

    private static void CheckEnded(Sound sound, LuauSession session)
    {
        var ended = 0;
        sound.Ended.Connect(_ => ended++);
        Execute(session, """
            local sound = workspace.Tone
            sound:Play()
            task.spawn(function()
                sound.Ended:Wait()
                sound:SetAttribute("Finished", true)
            end)
            """);
        var deadline = session.Step(0);
        session.Step(0.75);
        if (ended != 0 || !sound.Playing) throw new Exception("Sound ended before the clip finished.");
        session.Step(1);
        session.Step(2);
        if (ended != 1 || sound.Playing) throw new Exception("Expected one natural Ended event and Playing to clear.");
        Execute(session, "assert(workspace.Tone:GetAttribute('Finished') == true, 'Ended must resume a waiting script')");
        if (deadline < 0 || deadline > 1) throw new Exception("Playback must keep the scheduler alive until completion.");
    }

    private static void CheckStop(Sound sound, LuauSession session)
    {
        var ended = 0;
        sound.Ended.Connect(_ => ended++);
        sound.Play();
        session.Step(0);
        sound.Stop();
        session.Step(2);
        if (ended != 0 || sound.Playing) throw new Exception("Stop must cancel playback without firing Ended.");
    }

    private static void Execute(LuauSession session, string source)
    {
        if (session.Execute(source, "sound-playback.luau") != 0)
            throw new Exception("The Sound playback script failed.");
    }

    private static void WriteClip(string path)
    {
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write("RIFF"u8);
        writer.Write(8036);
        writer.Write("WAVEfmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(8000);
        writer.Write(8000);
        writer.Write((short)1);
        writer.Write((short)8);
        writer.Write("data"u8);
        writer.Write(8000);
        for (var i = 0; i < 8000; i++) writer.Write((byte)(i % 20 < 10 ? 160 : 96));
    }

    private sealed class TestClock : IRuntimeClock
    {
        public double ElapsedSeconds => 0;
        public void Sleep(TimeSpan duration) => throw new InvalidOperationException("This test drives the session explicitly.");
    }
}
