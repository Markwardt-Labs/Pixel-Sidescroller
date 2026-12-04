#:property TreatWarningsAsErrors=true

// Synthesizes the music of each place into Assets/Music/, each a loop written out as notes below. The output is the
// same on every run. File-based app - run from the repo root, e.g. `dotnet run --file Scripts/MakeMusic.cs`, then
// reimport.

using System.Globalization;

int rate = 22050;
Random random = new(11);
string folder = Path.Combine("Assets", "Music");
Directory.CreateDirectory(folder);

float[] loop = [];
double beat = 1;

void Begin(double tempo, double beats)
{
    beat = 60 / tempo;
    loop = new float[(int)Math.Round(beats * beat * rate)];
}

// What rings on past the end comes round to the start, so that the loop has no seam.
void Add(int at, float sample) => loop[((at % loop.Length) + loop.Length) % loop.Length] += sample;

double Pitch(string note)
{
    int semitone = "C D EF G A B".IndexOf(note[0]);
    int accidental = note.Length > 2 ? (note[1] == '#' ? 1 : -1) : 0;
    int octave = int.Parse(note[^1..], CultureInfo.InvariantCulture);
    return 440 * Math.Pow(2, (semitone + accidental - 9 + ((octave - 4) * 12)) / 12.0);
}

double Triangle(double turn) => (4 * Math.Abs(turn - Math.Floor(turn) - 0.5)) - 1;

double Sine(double turn) => Math.Sin(2 * Math.PI * turn);

double Saw(double turn) => (2 * (turn - Math.Floor(turn))) - 1;

// A voice sounds for its length and then rings out over its release.
void Voice(double at, double length, double gain, double attack, double release, double fade, Func<double, double> wave)
{
    int start = (int)(at * beat * rate);
    double held = length * beat;
    int samples = (int)((held + release) * rate);
    for (int i = 0; i < samples; i++)
    {
        double time = (double)i / rate;
        double envelope = Math.Min(time / attack, 1) * Math.Exp(-fade * time) * (time < held ? 1 : Math.Max(1 - ((time - held) / release), 0));
        Add(start + i, (float)(wave(time) * envelope * gain));
    }
}

void Pluck(double at, string note, double gain)
{
    double pitch = Pitch(note);
    Voice(at, 0.5, gain, 0.004, 0.5, 4.5, time => (Triangle(pitch * time) * 0.8) + (Sine(pitch * 2 * time) * 0.25 * Math.Exp(-8 * time)) + (Sine(pitch * 3 * time) * 0.12 * Math.Exp(-14 * time)));
}

void Flute(double at, double length, string note, double gain)
{
    double pitch = Pitch(note);
    Voice(at, length * 0.94, gain, 0.05, 0.12, 0.35, time =>
    {
        double phase = (pitch * time) + (Math.Min(time * 2, 1) * 0.0045 * pitch / 5.2 * Math.Sin(2 * Math.PI * 5.2 * time));
        return Sine(phase) + (Sine(phase * 2) * 0.18) + (Sine(phase * 3) * 0.06);
    });
}

void Bass(double at, double length, string note, double gain)
{
    double pitch = Pitch(note);
    Voice(at, length * 0.9, gain, 0.008, 0.08, 1.6, time => (Triangle(pitch * time) * 0.7) + (Sine(pitch * time) * 0.5));
}

void Pad(double at, double length, string note, double gain)
{
    double pitch = Pitch(note);
    Voice(at, length, gain, 0.9, 1.2, 0, time => (Sine(pitch * time) + Sine(pitch * 1.004 * time) + (Sine(pitch * 2.002 * time) * 0.3) + (Sine(pitch * 2.995 * time) * 0.12)) * 0.4 * (1 + (0.12 * Sine(0.23 * time))));
}

void Bell(double at, string note, double gain)
{
    double pitch = Pitch(note);

    // Each strike comes back twice, fainter, as off a far wall.
    for (int echo = 0; echo < 3; echo++)
    {
        Voice(at + (echo * 0.75), 0.2, gain * Math.Pow(0.42, echo), 0.003, 2.2, 2.2, time => Sine(pitch * time) + (Sine(pitch * 2.76 * time) * 0.25 * Math.Exp(-4 * time)) + (Sine(pitch * 5.4 * time) * 0.08 * Math.Exp(-9 * time)));
    }
}

void Brass(double at, double length, string note, double gain)
{
    double pitch = Pitch(note);
    int start = (int)(at * beat * rate);
    double held = length * beat * 0.9;
    double low = 0;
    for (int i = 0; i < (int)((held + 0.08) * rate); i++)
    {
        double time = (double)i / rate;
        double envelope = Math.Min(time / 0.025, 1) * (time < held ? 1 : Math.Max(1 - ((time - held) / 0.08), 0)) * (0.75 + (0.25 * Math.Exp(-6 * time)));

        // A filter that opens with the note and closes a little after.
        double open = 0.12 + (0.28 * Math.Exp(-3 * time));
        low += open * (((Saw(pitch * time) + Saw(pitch * 1.006 * time)) * 0.5) - low);
        Add(start + i, (float)(low * envelope * gain));
    }
}

void Drum(double at, double from, double to, double seconds, double tone, double noise, double bright, double gain)
{
    int start = (int)(at * beat * rate);
    double phase = 0;
    double low = 0;
    for (int i = 0; i < (int)(seconds * rate); i++)
    {
        double t = i / (seconds * rate);
        phase += from * Math.Pow(to / from, t) / rate;
        double raw = (random.NextDouble() * 2) - 1;
        low += bright * (raw - low);
        double hiss = bright > 0.7 ? raw - low : low;
        double envelope = Math.Min(i / 40.0, 1) * Math.Exp(-5 * t) * Math.Min((1 - t) * 8, 1);
        Add(start + i, (float)(((Sine(phase) * tone) + (hiss * noise)) * envelope * gain));
    }
}

void Kick(double at, double gain) => Drum(at, 130, 45, 0.22, 1, 0.1, 0.2, gain);

void Snare(double at, double gain) => Drum(at, 210, 150, 0.16, 0.35, 1.1, 0.55, gain);

void Hat(double at, double gain) => Drum(at, 4000, 4000, 0.05, 0, 1, 0.8, gain);

void Tom(double at, double gain) => Drum(at, 160, 90, 0.2, 1, 0.2, 0.3, gain);

// A line of melody: notes and their lengths in beats, "-" for a rest.
void Melody(double at, string line, Action<double, double, string> play)
{
    foreach (string[] part in line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(token => token.Split(':')))
    {
        double length = double.Parse(part[1], CultureInfo.InvariantCulture);
        if (part[0] != "-")
        {
            play(at, length, part[0]);
        }

        at += length;
    }
}

void Save(string name, double loudness)
{
    float peak = loop.Max(Math.Abs);
    float scale = (float)(loudness / peak);
    using BinaryWriter writer = new(File.Create(Path.Combine(folder, name + ".wav")));
    writer.Write("RIFF"u8);
    writer.Write(36 + (loop.Length * 2) + 68);
    writer.Write("WAVEfmt "u8);
    writer.Write(16);
    writer.Write((short)1);
    writer.Write((short)1);
    writer.Write(rate);
    writer.Write(rate * 2);
    writer.Write((short)2);
    writer.Write((short)16);
    writer.Write("data"u8);
    writer.Write(loop.Length * 2);
    foreach (float sample in loop)
    {
        writer.Write((short)Math.Round(sample * scale * short.MaxValue));
    }

    // A sampler chunk naming the whole file as its loop, which the importer picks up.
    writer.Write("smpl"u8);
    writer.Write(60);
    foreach (int field in new[] { 0, 0, 1000000000 / rate, 60, 0, 0, 0, 1, 0, 0, 0, 0, loop.Length - 1, 0, 0 })
    {
        writer.Write(field);
    }

    Console.WriteLine($"{name} {(double)loop.Length / rate:0.0}s");
}

// The village: a bright lute and flute in C.
Begin(92, 32);
string[][] village =
[
    ["C3", "G3", "C4", "E4"], ["G2", "D3", "G3", "B3"], ["A2", "E3", "A3", "C4"], ["F2", "C3", "F3", "A3"],
    ["C3", "G3", "C4", "E4"], ["G2", "D3", "G3", "B3"], ["F2", "C3", "F3", "A3"], ["C3", "G3", "C4", "E4"],
];
int[] up = [0, 1, 2, 3, 2, 3, 2, 1];
for (int bar = 0; bar < 8; bar++)
{
    for (int step = 0; step < 8; step++)
    {
        Pluck((bar * 4) + (step * 0.5), village[bar][up[step]], step == 0 ? 0.3 : 0.2);
        if (step % 2 == 1)
        {
            Hat((bar * 4) + (step * 0.5), 0.05);
        }
    }

    Bass(bar * 4, 2, village[bar][0], 0.28);
    Bass((bar * 4) + 2, 2, village[bar][1], 0.2);
}

Melody(0, "E5:1.5 G5:0.5 E5:1 D5:1 D5:1.5 B4:0.5 D5:2 C5:1 E5:1 A5:1.5 G5:0.5 F5:1 E5:1 D5:2 E5:1.5 G5:0.5 C6:1 B5:1 A5:0.5 G5:0.5 D5:1 G5:2 A5:1 F5:1 G5:1 D5:1 C5:3 -:1", (at, length, note) => Flute(at, length, note, 0.2));
Save("Village", 0.55);

// Indoors: an easy waltz in F.
Begin(104, 24);
string[][] waltz =
[
    ["F2", "A3", "C4"], ["C3", "G3", "C4"], ["D3", "A3", "D4"], ["A#2", "A#3", "D4"],
    ["F2", "A3", "C4"], ["C3", "G3", "E4"], ["A#2", "A#3", "D4"], ["F2", "A3", "C4"],
];
for (int bar = 0; bar < 8; bar++)
{
    Bass(bar * 3, 1, waltz[bar][0], 0.34);
    foreach (int step in new[] { 1, 2 })
    {
        Pluck((bar * 3) + step, waltz[bar][1], 0.17);
        Pluck((bar * 3) + step + 0.03, waltz[bar][2], 0.17);
    }
}

Melody(0, "A4:1 C5:1 F5:1 E5:2 C5:1 D5:1 F5:1 A5:1 G5:2 F5:1 A5:1 G5:1 F5:1 E5:1 G5:1 C5:1 D5:1.5 F5:0.5 E5:1 F5:3", (at, length, note) => Flute(at, length, note, 0.19));
Save("Indoors", 0.5);

// The cave: a low drone and bells far off.
Begin(66, 24);
Pad(0, 12, "D2", 0.3);
Pad(0, 12, "A2", 0.18);
Pad(12, 6, "A#1", 0.3);
Pad(12, 6, "F2", 0.16);
Pad(18, 6, "C2", 0.3);
Pad(18, 6, "G2", 0.16);
foreach ((double at, string note) in new[] { (1.0, "D5"), (3.5, "A5"), (6.0, "F5"), (9.0, "E5"), (10.5, "C5"), (13.0, "D5"), (15.0, "A#4"), (17.0, "F5"), (19.0, "E5"), (21.5, "G4") })
{
    Bell(at, note, 0.16);
}

Save("Cave", 0.45);

// The Wilds: a walking bass and drums under a wary tune in E minor.
Begin(108, 32);
string[][] wild =
[
    ["E2", "B2"], ["E2", "B2"], ["C2", "G2"], ["D2", "A2"],
    ["E2", "B2"], ["E2", "B2"], ["A1", "E2"], ["B1", "F#2"],
];
for (int bar = 0; bar < 8; bar++)
{
    for (int step = 0; step < 8; step++)
    {
        Bass((bar * 4) + (step * 0.5), 0.5, wild[bar][step is 3 or 6 ? 1 : 0], step % 4 == 0 ? 0.3 : 0.2);
        Hat((bar * 4) + (step * 0.5), step % 2 == 0 ? 0.045 : 0.08);
    }

    Kick(bar * 4, 0.4);
    Kick((bar * 4) + 2, 0.32);
    Tom((bar * 4) + 2.75, 0.2);
    Tom((bar * 4) + 3.5, bar % 2 == 1 ? 0.26 : 0);
}

Melody(0, "E4:2 G4:1 A4:1 B4:3 -:1 C5:2 B4:1 G4:1 A4:3 F#4:1 E4:2 G4:1 B4:1 E5:3 D5:1 C5:2 A4:2 B4:3 -:1", (at, length, note) => Flute(at, length, note, 0.21));
Save("Wilds", 0.55);

// The barrow: choirs that never settle, a slow heartbeat and a few cold bells.
Begin(56, 24);
foreach ((double at, string[] chord) in new[] { (0.0, new[] { "C2", "G2", "D#3" }), (6.0, ["G#1", "D#3", "C3"]), (12.0, ["C2", "G2", "D#3"]), (18.0, ["G1", "D3", "B2"]) })
{
    foreach (string note in chord)
    {
        Pad(at, 6, note, 0.24);
    }
}

for (int bar = 0; bar < 6; bar++)
{
    Kick(bar * 4, 0.34);
    Kick((bar * 4) + 0.4, 0.22);
}

foreach ((double at, string note) in new[] { (2.0, "G4"), (3.0, "G#4"), (4.0, "G4"), (8.0, "D#4"), (10.0, "C5"), (14.0, "G4"), (15.0, "G#4"), (16.0, "F4"), (20.0, "D4"), (22.0, "B3") })
{
    Bell(at, note, 0.14);
}

Save("Barrow", 0.5);

// The boss: everything at once, fast, in D minor.
Begin(144, 64);
string[][] fight =
[
    ["D2", "D4", "F4", "A4"], ["D2", "D4", "F4", "A4"], ["A#1", "D4", "F4", "A#4"], ["C2", "E4", "G4", "C5"],
    ["D2", "D4", "F4", "A4"], ["D2", "D4", "F4", "A4"], ["G1", "D4", "G4", "A#4"], ["A1", "C#4", "E4", "A4"],
];
for (int bar = 0; bar < 16; bar++)
{
    string[] chord = fight[bar % 8];
    for (int step = 0; step < 8; step++)
    {
        Bass((bar * 4) + (step * 0.5), 0.45, chord[0], step % 2 == 0 ? 0.34 : 0.24);
        Hat((bar * 4) + (step * 0.5), 0.07);
    }

    Kick(bar * 4, 0.5);
    Kick((bar * 4) + 1.5, 0.3);
    Kick((bar * 4) + 2, 0.45);
    Snare((bar * 4) + 1, 0.3);
    Snare((bar * 4) + 3, 0.32);
    if (bar % 8 == 7)
    {
        Tom((bar * 4) + 3.25, 0.3);
        Tom((bar * 4) + 3.5, 0.34);
        Tom((bar * 4) + 3.75, 0.38);
    }

    foreach (string note in chord.Skip(1))
    {
        Brass(bar * 4, 0.5, note, 0.09);
        Brass((bar * 4) + 1.5, 0.5, note, 0.07);
    }
}

// The tune holds back for the first time round.
Melody(32, "D5:1.5 F5:0.5 E5:1 D5:1 A5:3 -:1 A#5:1.5 A5:0.5 G5:1 F5:1 E5:3 -:1 D5:1.5 F5:0.5 G5:1 A5:1 D6:3 C6:1 A#5:1 A5:1 G5:1 A#5:1 A5:4", (at, length, note) => Brass(at, length, note, 0.2));
Save("Boss", 0.6);

// A wind that rises and falls over the loop: noise held low, in whole gusts so that the loop has no seam.
void Wind(double gain, int gusts)
{
    double low = 0;
    double lower = 0;
    for (int i = 0; i < loop.Length; i++)
    {
        double gust = 0.55 + (0.45 * Math.Sin(2 * Math.PI * gusts * i / loop.Length));
        double raw = (random.NextDouble() * 2) - 1;
        low += (0.05 + (0.09 * gust)) * (raw - low);
        lower += 0.02 * (low - lower);
        Add(i, (float)((low - lower) * gain * gust));
    }
}

// Frostfell: wind, thin held chords, glassy bells and a lonely tune in B minor.
Begin(72, 32);
foreach ((double at, string[] chord) in new[] { (0.0, new[] { "B2", "F#3", "D4" }), (8.0, ["G2", "D3", "B3"]), (16.0, ["E2", "B2", "G3"]), (24.0, ["F#2", "C#3", "A#3"]) })
{
    foreach (string note in chord)
    {
        Pad(at, 8, note, 0.15);
    }
}

for (int bar = 0; bar < 8; bar++)
{
    string[] glass = new[] { new[] { "B4", "F#5" }, ["G4", "D5"], ["E4", "B4"], ["F#4", "C#5"] }[bar / 2];
    Pluck(bar * 4, glass[0], 0.12);
    Pluck((bar * 4) + 1.5, glass[1], 0.09);
    Bell((bar * 4) + 2.5, glass[bar % 2], 0.045);
}

Melody(0, "F#5:3 E5:1 D5:2 B4:2 -:1 D5:1 G5:2 F#5:3 -:1 E5:2 G5:1 B5:1 A5:2 G5:2 F#5:3 C#5:1 A#4:2 -:2", (at, length, note) => Flute(at, length, note, 0.14));
Wind(0.9, 3);
Save("Frost", 0.5);

// The pit: drums and low brass in D, driven hard, with a call that answers itself.
Begin(126, 32);
string[][] ring = [["D2", "D3", "F3", "A3"], ["D2", "D3", "F3", "A3"], ["C2", "C3", "E3", "G3"], ["D2", "D3", "F3", "A3"], ["A#1", "A#2", "D3", "F3"], ["C2", "C3", "E3", "G3"], ["D2", "D3", "F3", "A3"], ["A1", "A2", "C#3", "E3"]];
for (int bar = 0; bar < 8; bar++)
{
    string[] chord = ring[bar];
    for (int step = 0; step < 8; step++)
    {
        Bass((bar * 4) + (step * 0.5), 0.5, chord[step is 3 or 7 ? 1 : 0], step % 4 == 0 ? 0.24 : 0.15);
    }

    Kick(bar * 4, 0.5);
    Kick((bar * 4) + 0.75, 0.25);
    Kick((bar * 4) + 2, 0.45);
    Tom((bar * 4) + 1, 0.3);
    Tom((bar * 4) + 1.5, 0.2);
    Tom((bar * 4) + 3, 0.34);
    Tom((bar * 4) + 3.5, 0.26);
    Snare((bar * 4) + 3.75, 0.2);
    for (int step = 0; step < 8; step++)
    {
        Hat((bar * 4) + (step * 0.5), step % 2 == 0 ? 0.07 : 0.045);
    }

    if (bar % 2 == 0)
    {
        foreach (string note in chord.Skip(1))
        {
            Brass(bar * 4, 0.75, note, 0.08);
        }
    }
}

Melody(0, "D4:0.5 D4:0.5 F4:1 A4:2 -:4 C4:0.5 C4:0.5 E4:1 G4:2 -:1 F4:0.5 E4:0.5 D4:2 A#3:0.5 D4:0.5 F4:1 A#4:2 C5:1.5 A#4:0.5 G4:2 A4:1.5 F4:0.5 D4:2 E4:1 C#4:1 A3:2", (at, length, note) => Brass(at, length, note, 0.17));
Save("Pit", 0.55);

// The mire: a slow, low walk in E with a reedy tune that bends, frogs answering one another and bubbles coming up.
Begin(66, 32);
foreach ((double at, string[] chord) in new[] { (0.0, new[] { "E2", "B2", "G3" }), (8.0, ["C2", "G2", "E3"]), (16.0, ["A2", "E3", "C4"]), (24.0, ["B1", "F#2", "D#3"]) })
{
    foreach (string note in chord)
    {
        Pad(at, 8, note, 0.13);
    }
}

for (int bar = 0; bar < 8; bar++)
{
    string root = new[] { "E2", "C2", "A2", "B1" }[bar / 2];
    Bass(bar * 4, 1.5, root, 0.22);
    Bass((bar * 4) + 2.5, 1, root, 0.13);
    Pluck((bar * 4) + 1.5, new[] { "B3", "G3", "E3", "F#3" }[bar / 2], 0.1);

    // A frog on this bank, and another that answers it from further off.
    double call = (bar * 4) + (bar % 2 == 0 ? 3 : 1);
    foreach ((double after, double pitch, double gain) in new[] { (0.0, 190.0, 0.07), (0.18, 180.0, 0.055), (0.7, 142.0, 0.035) })
    {
        Voice(call + after, 0.12, gain, 0.008, 0.05, 6, time => Sine(pitch * time) * (Sine(31 * time) > 0 ? 1 : 0.15));
    }

    // Bubbles: little notes that rise as they burst.
    foreach (double at in new[] { 0.75, 2.2 })
    {
        double low = 300 + (random.NextDouble() * 200);
        Voice((bar * 4) + at + (random.NextDouble() * 0.4), 0.08, 0.035, 0.004, 0.04, 8, time => Sine((low * time) + (2200 * time * time)));
    }
}

Melody(0, "E4:2 G4:1 F#4:1 E4:3 -:1 C4:2 E4:1 G4:1 F#4:3 -:1 A4:2 G4:1 E4:1 C4:2 D4:2 B3:3 D#4:1 F#4:2 -:2", (at, length, note) =>
{
    double pitch = Pitch(note);
    Voice(at, length * 0.92, 0.12, 0.09, 0.18, 0.4, time =>
    {
        // It slides up into each note, and wavers there.
        double phase = (pitch * time) - (pitch * 0.003 * Math.Exp(-9 * time)) + (Math.Min(time, 1) * 0.006 * pitch / 4.6 * Math.Sin(2 * Math.PI * 4.6 * time));
        return Sine(phase) + (Sine(phase * 3) * 0.22) + (Sine(phase * 5) * 0.07);
    });
});
Save("Fen", 0.5);

// The Windspire: a climbing figure in A that turns like clockwork, with the great bell answering at each corner.
Begin(96, 32);
foreach ((double at, string[] chord) in new[] { (0.0, new[] { "A2", "E3", "C4" }), (8.0, ["F2", "C3", "A3"]), (16.0, ["D2", "A2", "F3"]), (24.0, ["E2", "B2", "G#3"]) })
{
    foreach (string note in chord)
    {
        Pad(at, 8, note, 0.1);
    }

    // The works: each chord's notes taken up in turn.
    string[] rising = [chord[0], chord[1], chord[2], chord[1]];
    for (int step = 0; step < 16; step++)
    {
        Pluck(at + (step * 0.5), rising[step % 4][..^1] + (rising[step % 4][^1] - '0' + 1), step % 4 == 0 ? 0.13 : 0.08);
    }
}

for (int bar = 0; bar < 8; bar++)
{
    string root = new[] { "A2", "F2", "D2", "E2" }[bar / 2];
    Bass(bar * 4, 1.5, root, 0.2);
    Bass((bar * 4) + 2, 1, root, 0.12);

    // A tick on every beat, harder and softer by turns.
    for (int tick = 0; tick < 4; tick++)
    {
        Hat((bar * 4) + tick, tick % 2 == 0 ? 0.05 : 0.025);
    }
}

foreach ((double at, string note) in new[] { (0.0, "A3"), (8.0, "F3"), (16.0, "D4"), (24.0, "E3"), (28.0, "B3") })
{
    Bell(at, note, 0.12);
}

Melody(0, "A4:1.5 B4:0.5 C5:1 E5:1 D5:2 C5:1 B4:1 C5:1.5 A4:0.5 F4:2 A4:2 -:2 F4:1 A4:1 D5:1.5 E5:0.5 F5:2 E5:1 D5:1 E5:1.5 B4:0.5 G#4:2 B4:3 -:1", (at, length, note) => Flute(at, length, note, 0.13));
Save("Spire", 0.5);

// The Ashlands: a slow tread in D with the flat second above it, a hammer that rings on the third beat, the ground
// grumbling under it and cinders crackling.
Begin(72, 32);
foreach ((double at, string[] chord) in new[] { (0.0, new[] { "D2", "A2", "F3" }), (8.0, ["D#2", "A#2", "G3"]), (16.0, ["C2", "G2", "D#3"]), (24.0, ["D2", "A2", "F#3"]) })
{
    foreach (string note in chord)
    {
        Pad(at, 8, note, 0.12);
    }
}

for (int bar = 0; bar < 8; bar++)
{
    string root = new[] { "D2", "D#2", "C2", "D2" }[bar / 2];
    Bass(bar * 4, 1, root, 0.26);
    Bass((bar * 4) + 1.5, 0.5, root, 0.16);
    Bass((bar * 4) + 2, 1.5, root, 0.2);
    Kick(bar * 4, 0.34);
    Kick((bar * 4) + 1.5, 0.18);
    Bell((bar * 4) + 2, "D6", 0.022);
    Tom((bar * 4) + 2, 0.22);
    if (bar % 4 == 3)
    {
        Tom((bar * 4) + 3, 0.16);
        Tom((bar * 4) + 3.5, 0.2);
    }

    for (int crackle = 0; crackle < 7; crackle++)
    {
        Drum((bar * 4) + (random.NextDouble() * 4), 4000, 4000, 0.012 + (random.NextDouble() * 0.02), 0, 1, 0.85, 0.03);
    }
}

Melody(0, "D4:2 D#4:1 F4:1 A4:3 -:1 A#4:2 A4:1 G4:1 D#4:3 -:1 G4:2 F4:1 D#4:1 C4:2 D4:1 D#4:1 F#4:2 A4:1 D#4:1 D4:3 -:1", (at, length, note) => Brass(at, length, note, 0.11));
Save("Ash", 0.52);

// The Old Workings: slow water dripping, a pick somewhere far off and a low tune that keeps going down.
random = new(31);
Begin(72, 32);
for (int bar = 0; bar < 8; bar++)
{
    string root = new[] { "A1", "G1", "F1", "E1" }[bar / 2];
    Pad(bar * 4, 4, new[] { "A2", "G2", "F2", "E2" }[bar / 2], 0.13);
    Pad(bar * 4, 4, new[] { "E3", "D3", "C3", "B2" }[bar / 2], 0.07);
    Bass(bar * 4, 2.5, root, 0.2);
    Tom((bar * 4) + 2, 0.12);
    Tom((bar * 4) + 2.75, 0.06);
    Bell((bar * 4) + 0.5 + (random.NextDouble() * 3), new[] { "E6", "A6", "C6", "B5" }[bar % 4], 0.02);
    if (bar % 2 == 1)
    {
        Drum((bar * 4) + 3, 5200, 3800, 0.03, 0, 1, 0.5, 0.05);
        Drum((bar * 4) + 3.5, 5200, 3800, 0.018, 0, 1, 0.5, 0.05);
    }
}

Melody(0, "E4:2 -:1 C4:1 A3:3 -:1 D4:2 -:1 B3:1 G3:3 -:1 C4:2 -:1 A3:1 F3:3 -:1 B3:2 A3:1 G#3:1 E3:3 -:1", (at, length, note) => Flute(at, length, note, 0.12));
Save("Workings", 0.5);
