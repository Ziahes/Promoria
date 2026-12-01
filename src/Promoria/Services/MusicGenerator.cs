using System.Diagnostics;
using System.Globalization;

namespace Promoria.Services;

/// <summary>Styles of the music Promoria composes.</summary>
public static class MusicStyles
{
    public const string Chill = "chill";
    public const string Energy = "energy";
    public const string Tech = "tech";
    public const string Epic = "epic";
}

/// <summary>
/// Composes an original backing track for a video, made to measure: the tempo is chosen so every scene change lands
/// on a beat, each scene starts a new section (quiet hook, full middle, a peak before the end) and the track ends on
/// a final chord. Everything is synthesized here, so there is nothing to license.
/// The result is 16-bit stereo PCM at 48 kHz, exactly as long as the video.
/// </summary>
public static class MusicGenerator
{
    public const int SampleRate = 48000;
    public const int Channels = 2;

    private static readonly object CacheLock = new();
    private static (string Key, byte[] Pcm)? _last;

    public static byte[] Compose(IReadOnlyList<double> sceneSeconds, string style, int seed)
    {
        var key = $"{style}|{seed}|" + string.Join(",", sceneSeconds.Select(s => s.ToString("0.###", CultureInfo.InvariantCulture)));
        lock (CacheLock)
        {
            if (_last is { } last && last.Key == key)
                return last.Pcm;
        }

        var pcm = new Composer(sceneSeconds, style, seed).Render();
        lock (CacheLock)
            _last = (key, pcm);
        return pcm;
    }

    private static (string Key, byte[] Pcm)? _lastFile;

    /// <summary>
    /// The user's own music file as a track of exactly <paramref name="seconds"/>, in the same format as composed
    /// music: repeated if it is shorter, faded out at the end, and brought to the same loudness.
    /// </summary>
    public static byte[] LoadFile(string path, double seconds)
    {
        var key = $"{path}|{File.GetLastWriteTimeUtc(path).Ticks}|{seconds.ToString("0.###", CultureInfo.InvariantCulture)}";
        lock (CacheLock)
        {
            if (_lastFile is { } last && last.Key == key)
                return last.Pcm;
        }

        var decoded = Decode(path);
        var frames = (int)(seconds * SampleRate);
        var source = decoded.Length / 4;
        var pcm = new byte[frames * 4];
        if (source > 0)
        {
            for (var i = 0; i < frames; i++)
                Buffer.BlockCopy(decoded, i % source * 4, pcm, i * 4, 4);
        }

        // Level it like the composed music, so the volume control means the same for both.
        double sum = 0;
        for (var i = 0; i + 1 < pcm.Length; i += 2)
        {
            double v = BitConverter.ToInt16(pcm, i) / 32768.0;
            sum += v * v;
        }

        var rms = Math.Sqrt(sum / Math.Max(1, pcm.Length / 2));
        var gain = rms > 0.001 ? Math.Min(3, 0.16 / rms) : 1;
        var fadeOut = (int)(1.5 * SampleRate);
        for (var i = 0; i < frames; i++)
        {
            var fade = Math.Min(1, (frames - i) / (double)fadeOut);
            for (var c = 0; c < 2; c++)
            {
                var offset = i * 4 + c * 2;
                var value = (int)Math.Clamp(BitConverter.ToInt16(pcm, offset) * gain * fade, short.MinValue, short.MaxValue);
                pcm[offset] = (byte)value;
                pcm[offset + 1] = (byte)(value >> 8);
            }
        }

        lock (CacheLock)
            _lastFile = (key, pcm);
        return pcm;
    }

    /// <summary>Any audio file FFmpeg can read, as 16-bit stereo at 48 kHz.</summary>
    private static byte[] Decode(string path)
    {
        var start = new ProcessStartInfo(VideoExporter.FindFfmpeg())
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in new[] { "-hide_banner", "-v", "error", "-nostdin", "-i", path, "-vn", "-f", "s16le", "-ac", "2", "-ar", $"{SampleRate}", "-" })
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException("FFmpeg did not start");
        process.StandardError.ReadToEndAsync();
        using var output = new MemoryStream();
        process.StandardOutput.BaseStream.CopyTo(output);
        process.WaitForExit();
        return output.ToArray();
    }

    public static void WriteWav(string path, byte[] pcm)
    {
        using var writer = new BinaryWriter(File.Create(path));
        writer.Write("RIFF"u8);
        writer.Write(36 + pcm.Length);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)Channels);
        writer.Write(SampleRate);
        writer.Write(SampleRate * Channels * 2);
        writer.Write((short)(Channels * 2));
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(pcm.Length);
        writer.Write(pcm);
    }

    /// <summary>Music volume while the voice speaks, in longer pauses, and once the voice has finished.</summary>
    private const double UnderVoice = 0.14;
    private const double BetweenSentences = 0.2;
    private const double AfterVoice = 0.45;

    /// <summary>
    /// Lowers the music only while the voice (16-bit mono at 24 kHz) speaks: it dips just before each sentence and
    /// comes back up after it, so the music still carries the gaps and the ending.
    /// </summary>
    public static byte[] DuckUnderVoice(byte[] music, byte[] voice)
    {
        const int voiceRate = 24000;
        const int block = voiceRate / 100; // 10 ms
        var voiceSamples = voice.Length / 2;
        var blocks = (voiceSamples + block - 1) / block;

        // Blocks where the voice is talking, widened before (dip early) and after, so the pauses between
        // sentences do not make the music jump up and down.
        var talking = new bool[blocks + 1];
        for (var b = 0; b < blocks; b++)
        {
            var peak = 0;
            for (var i = b * block; i < Math.Min(voiceSamples, (b + 1) * block); i++)
                peak = Math.Max(peak, Math.Abs((int)BitConverter.ToInt16(voice, i * 2)));
            if (peak < 650)
                continue;
            for (var k = Math.Max(0, b - 30); k <= Math.Min(blocks, b + 130); k++)
                talking[k] = true;
        }

        // Smooth gain per block: down in 0.5 s, back up in 1.5 s.
        var gains = new double[blocks + 1];
        var gain = UnderVoice;
        // Once the voice has said its last sentence, the music rises to full for the ending.
        var lastTalking = Array.LastIndexOf(talking, true);
        for (var b = 0; b <= blocks; b++)
        {
            var target = talking[b] ? UnderVoice : b > lastTalking ? AfterVoice : BetweenSentences;
            var step = target < gain ? (BetweenSentences - UnderVoice) / 50 : (AfterVoice - UnderVoice) / 150;
            gain = target < gain ? Math.Max(target, gain - step) : Math.Min(target, gain + step);
            gains[b] = gain;
        }

        var frames = music.Length / 4;
        var output = new byte[music.Length];
        for (var i = 0; i < frames; i++)
        {
            var position = i / (double)SampleRate * 100;
            var b = Math.Min((int)position, blocks);
            var next = Math.Min(b + 1, blocks);
            var g = gains[b] + (gains[next] - gains[b]) * (position - (int)position);
            if ((int)position > blocks)
                g = gains[blocks];
            for (var c = 0; c < 2; c++)
            {
                var value = (int)(BitConverter.ToInt16(music, i * 4 + c * 2) * g);
                output[i * 4 + c * 2] = (byte)value;
                output[i * 4 + c * 2 + 1] = (byte)(value >> 8);
            }
        }

        return output;
    }

    /// <summary>Returns a copy of 16-bit PCM at another volume (1 = unchanged).</summary>
    public static byte[] ApplyGain(byte[] pcm, double gain)
    {
        if (Math.Abs(gain - 1) < 0.001)
            return pcm;
        var output = new byte[pcm.Length];
        for (var i = 0; i + 1 < pcm.Length; i += 2)
        {
            var value = (int)Math.Clamp(BitConverter.ToInt16(pcm, i) * gain, short.MinValue, short.MaxValue);
            output[i] = (byte)value;
            output[i + 1] = (byte)(value >> 8);
        }

        return output;
    }

    /// <summary>
    /// Mixes the music with a voice track (16-bit mono at 24 kHz) for the preview, the way the export does,
    /// each at the volume the user chose.
    /// </summary>
    public static byte[] MixWithVoice(byte[] music, byte[] voice, double musicGain, double voiceGain)
    {
        // The dip follows the original voice, so it does not change with the voice volume.
        music = ApplyGain(DuckUnderVoice(music, voice), musicGain);
        var frames = music.Length / 4;
        var voiceSamples = voice.Length / 2;
        var output = new byte[frames * 4];
        for (var i = 0; i < frames; i++)
        {
            // 48 kHz from 24 kHz: every second sample sits halfway between two voice samples.
            var position = i / 2.0;
            var index = (int)position;
            double v = 0;
            if (index < voiceSamples)
            {
                var a = BitConverter.ToInt16(voice, index * 2);
                var b = index + 1 < voiceSamples ? BitConverter.ToInt16(voice, index * 2 + 2) : a;
                v = a + (b - a) * (position - index);
            }

            for (var c = 0; c < 2; c++)
            {
                var m = BitConverter.ToInt16(music, i * 4 + c * 2);
                var mixed = (int)Math.Clamp(m + v * voiceGain, short.MinValue, short.MaxValue);
                output[i * 4 + c * 2] = (byte)mixed;
                output[i * 4 + c * 2 + 1] = (byte)(mixed >> 8);
            }
        }

        return output;
    }

    private enum Level { Intro, Main, Peak }

    private sealed record Section(int StartBeat, int EndBeat, Level Level);

    private sealed class Composer
    {
        private const double Tau = Math.PI * 2;

        private readonly IReadOnlyList<double> _scenes;
        private readonly string _style;
        private readonly Random _rng;
        private readonly double _total;
        private readonly int _length;

        // Music is ducked by the kick (side-chain); drums are not. Send feeds the reverb, echo the delay.
        private readonly float[] _musL, _musR, _drmL, _drmR, _sendL, _sendR, _echoL, _echoR;
        private readonly List<double> _kicks = [];

        private double _beat;
        private int[][] _chords = [];
        private int[] _chordRoots = [];
        private int[] _arp = [];
        private int _tonic;
        private bool _minor;
        private uint _noise = 0x9E3779B9;

        public Composer(IReadOnlyList<double> scenes, string style, int seed)
        {
            _scenes = scenes.Count > 0 ? scenes : [1.0];
            _style = style;
            _rng = new Random(seed);
            _total = Math.Max(0.5, _scenes.Sum());
            _length = (int)(_total * SampleRate);
            _musL = new float[_length];
            _musR = new float[_length];
            _drmL = new float[_length];
            _drmR = new float[_length];
            _sendL = new float[_length];
            _sendR = new float[_length];
            _echoL = new float[_length];
            _echoR = new float[_length];
        }

        public byte[] Render()
        {
            FitTempo();
            ChooseHarmony();

            var sections = BuildSections(out var finale);
            var chord = -1;
            for (var s = 0; s < sections.Count; s++)
            {
                var section = sections[s];
                if (s > 0)
                    SectionStart(section.StartBeat * _beat, section.Level);

                for (var b = section.StartBeat; b < section.EndBeat; b++)
                {
                    var local = b - section.StartBeat;
                    var beatInBar = local % 4;
                    if (beatInBar == 0)
                    {
                        chord++;
                        var barBeats = Math.Min(4, section.EndBeat - b);
                        Bar(b * _beat, barBeats * _beat, chord % _chords.Length, section.Level);
                    }

                    var beatsLeft = section.EndBeat - b;
                    for (var step = 0; step < 4; step++)
                        Step(b, beatInBar * 4 + step, chord % _chords.Length, section.Level, beatsLeft - step / 4.0);
                }

                Riser(section.EndBeat * _beat, section.EndBeat == finale);
            }

            Finale(finale * _beat);
            return Mixdown();
        }

        // ── Form ───────────────────────────────────────────────────────────

        /// <summary>Picks the tempo that puts the scene changes closest to beats, near a tempo this seed likes.</summary>
        private void FitTempo()
        {
            var (min, max) = _style switch
            {
                MusicStyles.Chill => (78.0, 90.0),
                MusicStyles.Tech => (102.0, 116.0),
                MusicStyles.Epic => (84.0, 96.0),
                _ => (118.0, 128.0),
            };
            var target = min + _rng.NextDouble() * (max - min);

            var bounds = new List<double>();
            var time = 0.0;
            for (var i = 0; i < _scenes.Count - 1; i++)
            {
                time += _scenes[i];
                bounds.Add(time);
            }

            var best = target;
            var bestScore = double.MaxValue;
            for (var bpm = min; bpm <= max; bpm += 0.05)
            {
                var beat = 60 / bpm;
                var error = bounds.Sum(b => Math.Pow(b - Math.Round(b / beat) * beat, 2));
                var score = error + 0.00002 * Math.Pow(bpm - target, 2);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = bpm;
                }
            }

            _beat = 60 / best;
        }

        /// <summary>One section per scene, starting on the beat nearest the scene change.</summary>
        private List<Section> BuildSections(out int finale)
        {
            var starts = new List<int> { 0 };
            var time = 0.0;
            for (var i = 0; i < _scenes.Count - 1; i++)
            {
                time += _scenes[i];
                var beat = (int)Math.Round(time / _beat);
                if (beat > starts[^1])
                    starts.Add(beat);
            }

            // The last chord hits early enough to ring out before the video ends.
            finale = (int)Math.Floor((_total - Math.Max(1.6, 2.5 * _beat)) / _beat);
            finale = Math.Max(finale, starts[^1]);
            while (starts.Count > 1 && starts[^1] >= finale)
                starts.RemoveAt(starts.Count - 1);
            if (finale <= 0)
                finale = Math.Max(1, (int)(_total / _beat) - 1);

            var count = starts.Count;
            var sections = new List<Section>();
            for (var i = 0; i < count; i++)
            {
                var end = i + 1 < count ? starts[i + 1] : finale;
                var level = count == 1 ? Level.Main
                    : i == 0 ? Level.Intro
                    : i == count - 2 && count >= 4 ? Level.Peak
                    : Level.Main;
                if (end > starts[i])
                    sections.Add(new Section(starts[i], end, level));
            }

            return sections;
        }

        private void ChooseHarmony()
        {
            _minor = _style switch
            {
                MusicStyles.Chill => false,
                MusicStyles.Tech => _rng.Next(2) == 0,
                _ => true,
            };
            _tonic = new[] { 45, 46, 47, 48, 50, 52, 53 }[_rng.Next(7)];

            int[][] progressions = _style == MusicStyles.Chill
                ? [[3, 2, 1, 0], [1, 4, 0, 5], [0, 5, 1, 4], [3, 4, 2, 5]]
                : _minor
                    ? [[0, 5, 2, 6], [0, 6, 5, 6], [5, 6, 0, 0], [0, 3, 5, 4]]
                    : [[0, 4, 5, 3], [5, 3, 0, 4], [0, 5, 3, 4], [3, 4, 2, 5]];
            var degrees = progressions[_rng.Next(progressions.Length)];
            var sevenths = _style == MusicStyles.Chill;

            _chords = degrees.Select(d => Voicing(d, sevenths)).ToArray();
            _chordRoots = degrees.Select(d => Fold(_tonic + Scale(d), 33, 45)).ToArray();

            int[][] patterns =
            [
                [0, 2, 4, 2, 1, 3, 5, 3],
                [0, 1, 2, 3, 4, 3, 2, 1],
                [0, 2, 3, 5, 3, 2, 4, 1],
                [5, 3, 2, 0, 4, 2, 1, 3],
            ];
            _arp = patterns[_rng.Next(patterns.Length)];
        }

        private int Scale(int degree)
        {
            int[] steps = _minor ? [0, 2, 3, 5, 7, 8, 10] : [0, 2, 4, 5, 7, 9, 11];
            return steps[degree % 7] + 12 * (degree / 7);
        }

        /// <summary>Chord tones folded into one octave around middle C, so chords move smoothly.</summary>
        private int[] Voicing(int degree, bool seventh)
        {
            var tones = new List<int> { Scale(degree), Scale(degree + 2), Scale(degree + 4) };
            if (seventh)
                tones.Add(Scale(degree + 6));
            return tones.Select(t => Fold(_tonic + t, 55, 67)).OrderBy(n => n).ToArray();
        }

        private static int Fold(int note, int low, int high)
        {
            while (note < low)
                note += 12;
            while (note >= high)
                note -= 12;
            return note;
        }

        // ── Arrangement ────────────────────────────────────────────────────

        /// <summary>Held parts that last a bar: pads, keys and the epic bass.</summary>
        private void Bar(double t, double length, int chord, Level level)
        {
            var notes = _chords[chord];
            switch (_style)
            {
                case MusicStyles.Chill:
                    if (level == Level.Intro)
                        Keys(t, length, notes, 0.16);
                    break;
                case MusicStyles.Epic:
                    Pad(t, length, notes.Concat([notes[0] - 12]).ToArray(), level == Level.Intro ? 0.05 : 0.075, level == Level.Peak ? 3200 : 2200);
                    Bass(t, length * 0.98, _chordRoots[chord], level == Level.Intro ? 0.18 : 0.3, 220);
                    break;
                case MusicStyles.Tech:
                    Pad(t, length, notes, level == Level.Intro ? 0.035 : 0.045, level == Level.Intro ? 1200 : 2000);
                    break;
                default:
                    Pad(t, length, notes, level == Level.Intro ? 0.04 : 0.055, level switch { Level.Intro => 900, Level.Peak => 3400, _ => 2400 });
                    break;
            }
        }

        /// <summary>Everything that plays on the sixteenth-note grid.</summary>
        private void Step(int beat, int step, int chord, Level level, double beatsLeft)
        {
            var t = (beat + (step % 4) / 4.0) * _beat;
            var notes = _chords[chord];
            var root = _chordRoots[chord];
            var full = level != Level.Intro;
            var inBeat = step % 4;

            switch (_style)
            {
                case MusicStyles.Chill:
                {
                    // Lazy swing: the offbeat eighths come late.
                    if (inBeat == 2)
                        t += _beat * 0.08;
                    if (full)
                    {
                        if (step is 0 or 10 || (step == 7 && _arp[0] % 2 == 0))
                            Kick(t, 0.75, 0.9, sidechain: true);
                        if (step is 4 or 12)
                            Snare(t, 0.32, soft: true);
                        if (inBeat is 0 or 2)
                            Hat(t, inBeat == 0 ? 0.09 : 0.06, open: false, pan: 0.25);
                        if (step == 0)
                            Keys(t, 1.5 * _beat, notes, 0.13);
                        if (step == 10)
                            Keys(t, 1.4 * _beat, notes, 0.1);
                        if (step is 0 or 10)
                            Bass(t, 1.3 * _beat, root, 0.42, 380);
                    }

                    if (level == Level.Peak && inBeat is 0 or 2 && _rng.NextDouble() < 0.4)
                        Bell(t, Melody(), 0.09);
                    break;
                }

                case MusicStyles.Tech:
                {
                    if (full)
                    {
                        if (inBeat == 0)
                            Kick(t, 0.8, 1.0, sidechain: true);
                        if (step is 4 or 12)
                            Snare(t, 0.22, soft: true);
                        if (step is 0 or 6 or 8 or 14)
                            Bass(t, (step is 6 or 14 ? 0.45 : 0.95) * _beat, root, 0.36, 600);
                    }

                    var hatGain = new[] { 0.07, 0.03, 0.05, 0.03 }[inBeat] * (full ? 1 : 0.7);
                    if (full || inBeat % 2 == 0)
                        Hat(t, hatGain, open: false, pan: 0.3);
                    Pluck(t, ArpNote(notes, step) + 12, full ? 0.11 : 0.08, step % 2 == 0 ? -0.35 : 0.35, level == Level.Peak ? 1.0 : 0.7, 7);
                    break;
                }

                case MusicStyles.Epic:
                {
                    if (full)
                    {
                        if (step is 0 or 10)
                            Boom(t, step == 0 ? 0.9 : 0.6);
                        if (step == 8)
                            Snare(t, 0.45, soft: false);
                        if (level == Level.Peak && step >= 12)
                            Tom(t, 0.35 + 0.08 * (step - 12), 1 - 0.1 * (step - 12));
                    }
                    else if (step == 0)
                    {
                        Boom(t, 0.4);
                    }

                    if (full || inBeat % 2 == 0)
                    {
                        var note = (step % 4) switch { 0 => root + 12, 1 => root + 19, 2 => root + 24, _ => root + 19 };
                        Pluck(t, note, full ? 0.1 : 0.07, inBeat % 2 == 0 ? -0.25 : 0.25, 0.45, 14);
                    }

                    break;
                }

                default:
                {
                    // A short gap in the drums just before a new section makes the drop hit harder.
                    var gap = beatsLeft <= 0.5;
                    if (full && !gap)
                    {
                        if (inBeat == 0)
                            Kick(t, 0.95, 1.0, sidechain: true);
                        if (step is 4 or 12)
                            Clap(t, 0.42);
                        if (inBeat == 2)
                            Hat(t, 0.11, open: true, pan: 0.15);
                        if (level == Level.Peak && inBeat != 2)
                            Hat(t, inBeat == 0 ? 0.05 : 0.035, open: false, pan: -0.3);
                        if (inBeat is 2 or 3 && (inBeat == 2 || level == Level.Peak))
                            Bass(t, 0.22 * _beat, root, 0.4, 900);
                    }
                    else if (!full && inBeat == 2)
                    {
                        Hat(t, 0.06, open: false, pan: 0.2);
                    }

                    if (full || inBeat % 2 == 0)
                        Pluck(t, ArpNote(notes, step) + 12, full ? 0.1 : 0.085, step % 2 == 0 ? -0.4 : 0.4, level == Level.Peak ? 1.0 : 0.75, 8);
                    break;
                }
            }
        }

        private int ArpNote(int[] notes, int step)
        {
            var index = _arp[step % _arp.Length] % (notes.Length * 2);
            return notes[index % notes.Length] + 12 * (index / notes.Length);
        }

        private int _melody = 2;

        private int Melody()
        {
            int[] pentatonic = [0, 2, 4, 7, 9];
            _melody = Math.Clamp(_melody + _rng.Next(-2, 3), 0, 9);
            return Fold(_tonic, 69, 81) + pentatonic[_melody % 5] + 12 * (_melody / 5) - 12;
        }

        /// <summary>The scene changes: a cymbal and a hit right on the beat.</summary>
        private void SectionStart(double t, Level level)
        {
            switch (_style)
            {
                case MusicStyles.Chill:
                    Crash(t, 0.08);
                    break;
                case MusicStyles.Epic:
                    Boom(t, 1.0);
                    Crash(t, 0.22);
                    break;
                default:
                    Crash(t, level == Level.Peak ? 0.2 : 0.16);
                    if (_style == MusicStyles.Tech)
                        Kick(t, 0.8, 1.0, sidechain: true);
                    break;
            }
        }

        /// <summary>A rising swell that leads into the next section.</summary>
        private void Riser(double end, bool intoFinale)
        {
            var gain = _style switch { MusicStyles.Chill => 0.025, MusicStyles.Tech => 0.05, _ => 0.07 };
            if (intoFinale)
                gain *= 1.2;
            var length = Math.Min(_style == MusicStyles.Epic ? 4 * _beat : 2 * _beat, 2.2);
            Sweep(end - length, length, gain);
        }

        /// <summary>The last chord, held until the video ends.</summary>
        private void Finale(double t)
        {
            var rest = Math.Max(0.4, _total - t);
            var tonic = Voicing(0, _style == MusicStyles.Chill);
            var root = Fold(_tonic, 33, 45);

            Crash(t, _style == MusicStyles.Chill ? 0.08 : 0.2);
            if (_style == MusicStyles.Epic)
                Boom(t, 1.0);
            else
                Kick(t, 0.9, 1.0, sidechain: false);

            if (_style == MusicStyles.Chill)
            {
                Keys(t, rest, tonic, 0.17);
            }
            else
            {
                Pad(t, rest - 0.3, tonic.Concat([tonic[0] - 12]).ToArray(), 0.07, 2600);
                foreach (var (note, i) in tonic.Select((n, i) => (n, i)))
                    Pluck(t + i * 0.03, note + 12, 0.09, i % 2 == 0 ? -0.3 : 0.3, 0.9, 2.5);
            }

            Bass(t, rest - 0.1, root, 0.3, 300);
        }

        // ── Instruments ────────────────────────────────────────────────────

        private void Kick(double t, double gain, double tone, bool sidechain)
        {
            if (sidechain)
                _kicks.Add(t);
            var start = Index(t);
            var length = (int)(0.45 * SampleRate);
            var phase = 0.0;
            for (var i = 0; i < length; i++)
            {
                var x = i / (double)SampleRate;
                phase += (44 * tone + 115 * Math.Exp(-x * 30)) / SampleRate;
                var amp = Math.Exp(-x * 7.5) * Math.Min(1, x / 0.0015);
                var v = Math.Sin(Tau * phase) * amp + Noise() * Math.Exp(-x * 300) * 0.18;
                Put(_drmL, _drmR, start + i, v * gain, 0);
            }
        }

        private void Snare(double t, double gain, bool soft)
        {
            var start = Index(t);
            var length = (int)(0.35 * SampleRate);
            var hp = new Filter(soft ? 1200 : 900, 0.7);
            var send = soft ? 0.35 : 0.6;
            for (var i = 0; i < length; i++)
            {
                var x = i / (double)SampleRate;
                var noise = hp.High(Noise()) * Math.Exp(-x * (soft ? 24 : 14));
                var body = Math.Sin(Tau * 185 * x) * Math.Exp(-x * 28) * 0.6;
                var v = (noise + body) * gain;
                Put(_drmL, _drmR, start + i, v, 0);
                Put(_sendL, _sendR, start + i, v * send, 0);
            }
        }

        private void Clap(double t, double gain)
        {
            var start = Index(t);
            var length = (int)(0.3 * SampleRate);
            var bp = new Filter(1400, 1.4);
            for (var i = 0; i < length; i++)
            {
                var x = i / (double)SampleRate;
                var env = 0.0;
                for (var k = 0; k < 3; k++)
                {
                    var dx = x - k * 0.009;
                    if (dx >= 0)
                        env = Math.Max(env, Math.Exp(-dx * 170));
                }

                if (x > 0.02)
                    env = Math.Max(env, Math.Exp(-(x - 0.02) * 17) * 0.55);
                var v = bp.Band(Noise()) * env * gain * 2.2;
                Put(_drmL, _drmR, start + i, v, 0);
                Put(_sendL, _sendR, start + i, v * 0.45, 0);
            }
        }

        private void Hat(double t, double gain, bool open, double pan)
        {
            var start = Index(t);
            var decay = open ? 11.0 : 55.0;
            var length = (int)((open ? 0.4 : 0.1) * SampleRate);
            var hp = new Filter(7500, 0.8);
            for (var i = 0; i < length; i++)
            {
                var x = i / (double)SampleRate;
                Put(_drmL, _drmR, start + i, hp.High(Noise()) * Math.Exp(-x * decay) * gain, pan);
            }
        }

        private void Crash(double t, double gain)
        {
            var start = Index(t);
            var length = (int)(2.2 * SampleRate);
            var left = new Filter(5000, 0.7);
            var right = new Filter(5000, 0.7);
            for (var i = 0; i < length && start + i < _length; i++)
            {
                var x = i / (double)SampleRate;
                var env = Math.Exp(-x * 2.3) * Math.Min(1, x / 0.002) * gain;
                var l = left.High(Noise()) * env;
                var r = right.High(Noise()) * env;
                _drmL[start + i] += (float)l;
                _drmR[start + i] += (float)r;
                _sendL[start + i] += (float)(l * 0.3);
                _sendR[start + i] += (float)(r * 0.3);
            }
        }

        private void Boom(double t, double gain)
        {
            var start = Index(t);
            var length = (int)(1.6 * SampleRate);
            var lp = new Filter(220, 0.7);
            var phase = 0.0;
            for (var i = 0; i < length; i++)
            {
                var x = i / (double)SampleRate;
                phase += (36 + 60 * Math.Exp(-x * 14)) / SampleRate;
                var amp = Math.Exp(-x * 2.6) * Math.Min(1, x / 0.002);
                var v = (Math.Sin(Tau * phase) * amp + lp.Low(Noise()) * Math.Exp(-x * 9) * 1.2) * gain;
                Put(_drmL, _drmR, start + i, v, 0);
                Put(_sendL, _sendR, start + i, v * 0.25, 0);
            }
        }

        private void Tom(double t, double gain, double pan)
        {
            var start = Index(t);
            var length = (int)(0.5 * SampleRate);
            var phase = 0.0;
            for (var i = 0; i < length; i++)
            {
                var x = i / (double)SampleRate;
                phase += (95 + 50 * Math.Exp(-x * 20)) / SampleRate;
                var v = (Math.Sin(Tau * phase) + Noise() * Math.Exp(-x * 40) * 0.3) * Math.Exp(-x * 9) * gain;
                Put(_drmL, _drmR, start + i, v, pan * 0.4);
                Put(_sendL, _sendR, start + i, v * 0.4, 0);
            }
        }

        private void Sweep(double t, double length, double gain)
        {
            var start = Index(t);
            var samples = (int)(length * SampleRate);
            var left = new Filter(400, 2);
            var right = new Filter(400, 2);
            for (var i = 0; i < samples && start + i < _length; i++)
            {
                if (start + i < 0)
                    continue;
                var p = i / (double)samples;
                var cutoff = 300 * Math.Pow(25, p);
                left.Tune(cutoff, 2);
                right.Tune(cutoff, 2);
                var env = p * p * gain * 2.5;
                var l = left.Band(Noise()) * env;
                var r = right.Band(Noise()) * env;
                _drmL[start + i] += (float)l;
                _drmR[start + i] += (float)r;
                _sendL[start + i] += (float)(l * 0.5);
                _sendR[start + i] += (float)(r * 0.5);
            }
        }

        private void Bass(double t, double length, int note, double gain, double cutoff)
        {
            var start = Index(t);
            var samples = (int)(length * SampleRate);
            var frequency = Hz(note);
            var filter = new Filter(cutoff, 0.9);
            var phase = 0.0;
            for (var i = 0; i < samples; i++)
            {
                var x = i / (double)SampleRate;
                var dt = frequency / SampleRate;
                phase = (phase + dt) % 1;
                filter.Tune(cutoff * (0.45 + 0.55 * Math.Exp(-x * 9)), 0.9);
                var saw = filter.Low(Saw(phase, dt));
                var sub = Math.Sin(Tau * phase);
                var env = Math.Min(1, x / 0.004) * Math.Clamp((length - x) / 0.03, 0, 1);
                Put(_musL, _musR, start + i, (saw * 0.75 + sub * 0.6) * env * gain, 0);
            }
        }

        private void Pluck(double t, int note, double gain, double pan, double bright, double decay)
        {
            var start = Index(t);
            var samples = (int)(Math.Log(1000) / decay * SampleRate);
            var frequency = Hz(note);
            var filter = new Filter(1000, 1.3);
            double a = 0, b = 0.37;
            for (var i = 0; i < samples; i++)
            {
                var x = i / (double)SampleRate;
                var da = frequency * 1.0035 / SampleRate;
                var db = frequency * 0.9965 / SampleRate;
                a = (a + da) % 1;
                b = (b + db) % 1;
                filter.Tune(250 + bright * 5200 * Math.Exp(-x * 10), 1.3);
                var v = filter.Low(Saw(a, da) + Saw(b, db)) * 0.5;
                v *= Math.Exp(-x * decay) * Math.Min(1, x / 0.002) * gain;
                Put(_musL, _musR, start + i, v, pan);
                Put(_sendL, _sendR, start + i, v * 0.3, pan);
                Put(_echoL, _echoR, start + i, v * 0.35, pan);
            }
        }

        private void Pad(double t, double length, int[] notes, double gain, double cutoff)
        {
            var start = Index(t);
            var release = 0.5;
            var samples = (int)((length + release) * SampleRate);
            var attack = Math.Min(0.25, length / 3);
            double[] detune = [0.9948, 1.0, 1.0052];
            double[] pans = [-0.7, 0, 0.7];
            foreach (var note in notes)
            {
                for (var v = 0; v < 3; v++)
                {
                    var filter = new Filter(cutoff, 0.6);
                    var dt = Hz(note) * detune[v] / SampleRate;
                    var phase = _rng.NextDouble();
                    for (var i = 0; i < samples; i++)
                    {
                        var x = i / (double)SampleRate;
                        phase = (phase + dt) % 1;
                        var env = Math.Min(1, x / attack) * (x < length ? 1 : Math.Max(0, 1 - (x - length) / release));
                        var s = filter.Low(Saw(phase, dt)) * env * gain;
                        Put(_musL, _musR, start + i, s, pans[v]);
                        Put(_sendL, _sendR, start + i, s * 0.5, pans[v]);
                    }
                }
            }
        }

        /// <summary>A soft electric piano for the chill style.</summary>
        private void Keys(double t, double length, int[] notes, double gain)
        {
            var start = Index(t);
            var release = 0.25;
            var samples = (int)((length + release) * SampleRate);
            for (var n = 0; n < notes.Length; n++)
            {
                var f = Hz(notes[n]);
                var pan = (n - (notes.Length - 1) / 2.0) * 0.25;
                var delay = n * 0.012;
                for (var i = 0; i < samples; i++)
                {
                    var x = i / (double)SampleRate - delay;
                    if (x < 0)
                        continue;
                    var tone = Math.Sin(Tau * f * x) * Math.Exp(-x * 1.1)
                               + 0.22 * Math.Sin(Tau * 2 * f * x) * Math.Exp(-x * 3)
                               + 0.08 * Math.Sin(Tau * 4.01 * f * x) * Math.Exp(-x * 9);
                    var env = Math.Min(1, x / 0.004) * (x < length ? 1 : Math.Max(0, 1 - (x - length) / release));
                    var tremolo = 1 + 0.12 * Math.Sin(Tau * 4.2 * x);
                    var s = tone * env * tremolo * gain;
                    Put(_musL, _musR, start + i, s, pan);
                    Put(_sendL, _sendR, start + i, s * 0.3, pan);
                }
            }
        }

        private void Bell(double t, int note, double gain)
        {
            var start = Index(t);
            var samples = (int)(1.6 * SampleRate);
            var f = Hz(note);
            for (var i = 0; i < samples; i++)
            {
                var x = i / (double)SampleRate;
                var v = (Math.Sin(Tau * f * x) + 0.3 * Math.Sin(Tau * 2.76 * f * x) * Math.Exp(-x * 6))
                        * Math.Exp(-x * 2.8) * Math.Min(1, x / 0.003) * gain;
                Put(_musL, _musR, start + i, v, 0.2);
                Put(_sendL, _sendR, start + i, v * 0.4, 0.2);
                Put(_echoL, _echoR, start + i, v * 0.3, 0.2);
            }
        }

        /// <summary>Vinyl crackle and hiss under the chill style.</summary>
        private void Crackle()
        {
            var hiss = new Filter(3000, 0.7);
            for (var i = 0; i < _length; i++)
            {
                var v = hiss.Low(Noise()) * 0.006;
                if (_rng.NextDouble() < 7.0 / SampleRate)
                    v += (Noise() > 0 ? 1 : -1) * (0.02 + 0.04 * _rng.NextDouble());
                _drmL[i] += (float)v;
                _drmR[i] += (float)v;
            }
        }

        // ── Mixing ─────────────────────────────────────────────────────────

        private byte[] Mixdown()
        {
            if (_style == MusicStyles.Chill)
                Crackle();

            Echo();
            Reverb();

            // Side-chain: the music dips under every kick, the pumping feel of dance music.
            var depth = _style switch { MusicStyles.Energy => 0.6, MusicStyles.Tech => 0.35, MusicStyles.Chill => 0.15, _ => 0.0 };
            var duck = new float[_length];
            Array.Fill(duck, 1f);
            if (depth > 0)
            {
                foreach (var kick in _kicks)
                {
                    var start = Index(kick);
                    for (var i = 0; i < (int)(0.4 * SampleRate) && start + i < _length; i++)
                    {
                        var x = i / (double)SampleRate;
                        var d = depth * (x < 0.005 ? x / 0.005 : Math.Exp(-(x - 0.005) / 0.11));
                        duck[start + i] = Math.Min(duck[start + i], (float)(1 - d));
                    }
                }
            }

            var left = new double[_length];
            var right = new double[_length];
            var lofi = _style == MusicStyles.Chill ? new[] { new Filter(6500, 0.7), new Filter(6500, 0.7) } : null;
            double dcL = 0, dcR = 0, prevL = 0, prevR = 0;
            double sum = 0;
            for (var i = 0; i < _length; i++)
            {
                double l = _musL[i] * duck[i] + _drmL[i];
                double r = _musR[i] * duck[i] + _drmR[i];
                if (lofi is not null)
                {
                    l = lofi[0].Low(l);
                    r = lofi[1].Low(r);
                }

                // Remove any DC offset.
                dcL = l - prevL + 0.9995 * dcL;
                prevL = l;
                dcR = r - prevR + 0.9995 * dcR;
                prevR = r;
                left[i] = dcL;
                right[i] = dcR;
                sum += dcL * dcL + dcR * dcR;
            }

            // Level everything to the same loudness, then round off the peaks.
            var rms = Math.Sqrt(sum / Math.Max(1, 2 * _length));
            var gain = rms > 0 ? 0.17 / rms : 1;
            var fadeIn = (int)(0.01 * SampleRate);
            var fadeOut = (int)(0.25 * SampleRate);
            var pcm = new byte[_length * 4];
            for (var i = 0; i < _length; i++)
            {
                var fade = Math.Min(1, Math.Min(i / (double)fadeIn, (_length - i) / (double)fadeOut));
                WriteSample(pcm, i * 4, Math.Tanh(left[i] * gain) * 0.95 * fade);
                WriteSample(pcm, i * 4 + 2, Math.Tanh(right[i] * gain) * 0.95 * fade);
            }

            return pcm;
        }

        private static void WriteSample(byte[] pcm, int offset, double value)
        {
            var s = (short)Math.Clamp((int)(value * 32767), short.MinValue, short.MaxValue);
            pcm[offset] = (byte)s;
            pcm[offset + 1] = (byte)(s >> 8);
        }

        /// <summary>A dotted-eighth ping-pong echo for plucks and bells.</summary>
        private void Echo()
        {
            var delay = (int)(0.75 * _beat * SampleRate);
            var bufferL = new double[delay];
            var bufferR = new double[delay];
            var damp = new[] { new Filter(3500, 0.7), new Filter(3500, 0.7) };
            for (var i = 0; i < _length; i++)
            {
                var k = i % delay;
                var outL = bufferL[k];
                var outR = bufferR[k];
                bufferL[k] = _echoL[i] + damp[0].Low(outR) * 0.38;
                bufferR[k] = _echoR[i] + damp[1].Low(outL) * 0.38;
                _musL[i] += (float)(outL * 0.5);
                _musR[i] += (float)(outR * 0.5);
            }
        }

        /// <summary>A small Freeverb: eight combs and four all-passes per side.</summary>
        private void Reverb()
        {
            int[] combs = [1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617];
            int[] allpasses = [556, 441, 341, 225];
            var scale = SampleRate / 44100.0;
            var wet = _style == MusicStyles.Epic ? 0.9 : 0.6;
            var feedback = _style == MusicStyles.Epic ? 0.86 : 0.82;

            for (var side = 0; side < 2; side++)
            {
                var input = side == 0 ? _sendL : _sendR;
                var output = side == 0 ? _musL : _musR;
                var spread = side * 23;
                var combBuffers = combs.Select(c => new double[(int)((c + spread) * scale)]).ToArray();
                var combStore = new double[combs.Length];
                var combIndex = new int[combs.Length];
                var apBuffers = allpasses.Select(a => new double[(int)((a + spread) * scale)]).ToArray();
                var apIndex = new int[allpasses.Length];

                for (var i = 0; i < _length; i++)
                {
                    var x = input[i] * 0.015;
                    var sum = 0.0;
                    for (var c = 0; c < combBuffers.Length; c++)
                    {
                        var buffer = combBuffers[c];
                        var y = buffer[combIndex[c]];
                        combStore[c] = y * 0.75 + combStore[c] * 0.25;
                        buffer[combIndex[c]] = x + combStore[c] * feedback;
                        combIndex[c] = (combIndex[c] + 1) % buffer.Length;
                        sum += y;
                    }

                    for (var a = 0; a < apBuffers.Length; a++)
                    {
                        var buffer = apBuffers[a];
                        var stored = buffer[apIndex[a]];
                        buffer[apIndex[a]] = sum + stored * 0.5;
                        sum = stored - sum;
                        apIndex[a] = (apIndex[a] + 1) % buffer.Length;
                    }

                    output[i] += (float)(sum * wet);
                }
            }
        }

        // ── Helpers ────────────────────────────────────────────────────────

        private static double Hz(int note) => 440 * Math.Pow(2, (note - 69) / 12.0);

        /// <summary>A band-limited saw (PolyBLEP), so high notes do not sound harsh.</summary>
        private static double Saw(double phase, double dt)
        {
            var v = 2 * phase - 1;
            if (phase < dt)
            {
                var p = phase / dt;
                v -= p + p - p * p - 1;
            }
            else if (phase > 1 - dt)
            {
                var p = (phase - 1) / dt;
                v -= p * p + p + p + 1;
            }

            return v;
        }

        private double Noise()
        {
            _noise ^= _noise << 13;
            _noise ^= _noise >> 17;
            _noise ^= _noise << 5;
            return _noise / (double)uint.MaxValue * 2 - 1;
        }

        private static int Index(double t) => (int)Math.Round(t * SampleRate);

        private void Put(float[] left, float[] right, int index, double value, double pan)
        {
            if (index < 0 || index >= _length)
                return;
            left[index] += (float)(value * (1 - Math.Max(0, pan)));
            right[index] += (float)(value * (1 + Math.Min(0, pan)));
        }

        /// <summary>A state-variable filter (TPT form) with low, band and high outputs.</summary>
        private sealed class Filter
        {
            private double _a1, _a2, _a3, _k, _ic1, _ic2;

            public Filter(double cutoff, double q) => Tune(cutoff, q);

            public void Tune(double cutoff, double q)
            {
                var g = Math.Tan(Math.PI * Math.Min(cutoff, SampleRate * 0.45) / SampleRate);
                _k = 1 / q;
                _a1 = 1 / (1 + g * (g + _k));
                _a2 = g * _a1;
                _a3 = g * _a2;
            }

            private (double Low, double Band, double High) Run(double x)
            {
                var v3 = x - _ic2;
                var v1 = _a1 * _ic1 + _a2 * v3;
                var v2 = _ic2 + _a2 * _ic1 + _a3 * v3;
                _ic1 = 2 * v1 - _ic1;
                _ic2 = 2 * v2 - _ic2;
                return (v2, v1, x - _k * v1 - v2);
            }

            public double Low(double x) => Run(x).Low;

            public double Band(double x) => Run(x).Band;

            public double High(double x) => Run(x).High;
        }
    }
}
