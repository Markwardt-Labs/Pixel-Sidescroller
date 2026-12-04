#:property TreatWarningsAsErrors=true

// Synthesizes every sound effect into Assets/Sounds/, so that the game's sounds are its own and can be retuned
// here. The output is the same on every run. File-based app - run from the repo root, e.g.
// `dotnet run --file Scripts/MakeSounds.cs`, then reimport.

int rate = 44100;
Random random = new(7);
string folder = Path.Combine("Assets", "Sounds");
Directory.CreateDirectory(folder);

float[] Silence(double seconds) => new float[(int)(seconds * rate)];

// A tone gliding from one pitch to another. Shapes: s sine, q square, t triangle, w saw.
float[] Tone(double seconds, double from, double to, char shape = 's', double attack = 0.004, double decay = 4, double vibrato = 0, double wobble = 0)
{
    float[] samples = Silence(seconds);
    double phase = 0;
    for (int i = 0; i < samples.Length; i++)
    {
        double time = (double)i / rate;
        double t = time / seconds;
        double pitch = from * Math.Pow(to / from, t) * (1 + (wobble * Math.Sin(2 * Math.PI * vibrato * time)));
        phase += pitch / rate;
        double turn = phase - Math.Floor(phase);
        double value = shape switch
        {
            'q' => turn < 0.5 ? 0.6 : -0.6,
            't' => (4 * Math.Abs(turn - 0.5)) - 1,
            'w' => (2 * turn) - 1,
            _ => Math.Sin(2 * Math.PI * turn),
        };
        samples[i] = (float)(value * Envelope(t, time, attack, decay));
    }

    return samples;
}

// Noise through a resonant filter whose centre glides. Modes: l low pass, b band pass, h high pass.
float[] Noise(double seconds, double from, double to, char mode = 'b', double q = 1.2, double attack = 0.004, double decay = 4, double swell = -1)
{
    float[] samples = Silence(seconds);
    double low = 0;
    double band = 0;
    for (int i = 0; i < samples.Length; i++)
    {
        double time = (double)i / rate;
        double t = time / seconds;
        double centre = from * Math.Pow(to / from, t);
        double f = 2 * Math.Sin(Math.PI * Math.Min(centre, rate / 6.0) / rate);
        double input = (random.NextDouble() * 2) - 1;
        low += f * band;
        double high = input - low - (band / q);
        band += f * high;
        double value = mode switch { 'l' => low, 'h' => high, _ => band };

        // A swell rises and falls around its peak, as a blade passing by does.
        double shape = swell < 0 ? Envelope(t, time, attack, decay) : Math.Pow(Math.Max(1 - (Math.Abs(t - swell) / (t < swell ? swell : 1 - swell)), 0), 2);
        samples[i] = (float)(value * shape);
    }

    return samples;
}

double Envelope(double t, double time, double attack, double decay)
    => Math.Min(time / attack, 1) * Math.Exp(-decay * t) * Math.Min((1 - t) * 12, 1);

float[] Mix(params (float[] Samples, double At, double Gain)[] parts)
{
    float[] mixed = Silence(parts.Max(part => part.At + ((double)part.Samples.Length / rate)));
    foreach ((float[] samples, double at, double gain) in parts)
    {
        int start = (int)(at * rate);
        for (int i = 0; i < samples.Length && start + i < mixed.Length; i++)
        {
            mixed[start + i] += (float)(samples[i] * gain);
        }
    }

    return mixed;
}

// Bells and chimes: a handful of partials that die away at their own pace.
float[] Chime(double seconds, double pitch, double decay = 5)
    => Mix(
        (Tone(seconds, pitch, pitch, 's', 0.002, decay), 0, 1),
        (Tone(seconds, pitch * 2.76, pitch * 2.76, 's', 0.002, decay * 2), 0, 0.35),
        (Tone(seconds, pitch * 5.4, pitch * 5.4, 's', 0.001, decay * 4), 0, 0.12));

float[] Metal(double seconds, double pitch, double decay)
    => Mix(
        (Tone(seconds, pitch, pitch * 0.99, 'q', 0.001, decay), 0, 0.35),
        (Tone(seconds, pitch * 1.51, pitch * 1.5, 's', 0.001, decay * 0.8), 0, 0.7),
        (Tone(seconds, pitch * 2.37, pitch * 2.36, 's', 0.001, decay * 1.3), 0, 0.5),
        (Noise(0.03, 6000, 3000, 'h'), 0, 0.7));

void Save(string name, float[] samples, double loudness)
{
    float peak = samples.Max(Math.Abs);
    float scale = peak > 0 ? (float)(loudness / peak) : 0;
    using BinaryWriter writer = new(File.Create(Path.Combine(folder, name + ".wav")));
    writer.Write("RIFF"u8);
    writer.Write(36 + (samples.Length * 2));
    writer.Write("WAVEfmt "u8);
    writer.Write(16);
    writer.Write((short)1);
    writer.Write((short)1);
    writer.Write(rate);
    writer.Write(rate * 2);
    writer.Write((short)2);
    writer.Write((short)16);
    writer.Write("data"u8);
    writer.Write(samples.Length * 2);
    foreach (float sample in samples)
    {
        writer.Write((short)Math.Round(sample * scale * short.MaxValue));
    }
}

// Fighting
Save("Swing", Noise(0.2, 700, 2600, 'b', 1.6, swell: 0.55), 0.42);
Save("HeavySwing", Mix((Noise(0.3, 300, 1700, 'b', 1.8, swell: 0.6), 0, 1), (Tone(0.22, 150, 70, 's', 0.03, 3), 0.05, 0.25)), 0.55);
Save("Hit", Mix((Noise(0.09, 2600, 500, 'l', 0.9, 0.001, 5), 0, 1), (Tone(0.11, 210, 70, 's', 0.001, 4), 0, 0.9)), 0.6);
Save("HeavyHit", Mix((Noise(0.2, 1800, 200, 'l', 1.1, 0.001, 4), 0, 1), (Tone(0.26, 130, 40, 's', 0.001, 3.5), 0, 1.2), (Noise(0.05, 5000, 2500, 'h'), 0, 0.35)), 0.8);
Save("Block", Mix((Metal(0.16, 620, 9), 0, 0.7), (Tone(0.08, 160, 90, 's', 0.001, 4), 0, 0.8)), 0.55);
Save("Parry", Mix((Metal(0.5, 1180, 6), 0, 1), (Chime(0.5, 2360, 7), 0.01, 0.4)), 0.6);
Save("Hurt", Mix((Tone(0.2, 380, 140, 'q', 0.002, 3), 0, 0.5), (Noise(0.1, 1200, 300, 'l', 1, 0.001, 5), 0, 0.9)), 0.55);
Save("Defeat", Mix((Tone(0.3, 330, 300, 't', 0.01, 2), 0, 1), (Tone(0.3, 262, 240, 't', 0.01, 2), 0.2, 1), (Tone(0.7, 196, 130, 't', 0.01, 2.5, 6, 0.012), 0.42, 1)), 0.55);
Save("EnemyDeath", Mix((Noise(0.32, 1400, 150, 'l', 1.4, 0.002, 4), 0, 1), (Tone(0.3, 240, 50, 'w', 0.002, 4), 0, 0.35)), 0.6);
Save("Bow", Mix((Tone(0.14, 190, 150, 't', 0.001, 6, 40, 0.05), 0, 1), (Noise(0.1, 1800, 4200, 'b', 2, swell: 0.3), 0.01, 0.5)), 0.5);
Save("ArrowHit", Mix((Noise(0.05, 3200, 900, 'l', 1.2, 0.001, 4), 0, 1), (Tone(0.09, 320, 180, 't', 0.001, 6), 0, 0.7)), 0.45);

// Magic and thrown things
Save("Fire", Mix((Noise(0.36, 400, 1500, 'l', 1.8, 0.03, 2.5), 0, 1), (Tone(0.3, 180, 420, 'w', 0.02, 3, 30, 0.08), 0, 0.2)), 0.5);
Save("Explosion", Mix((Noise(0.6, 1500, 90, 'l', 1.2, 0.002, 3.5), 0, 1), (Tone(0.45, 110, 32, 's', 0.002, 3), 0, 0.9), (Noise(0.12, 4000, 1000, 'b', 1, 0.001, 5), 0, 0.5)), 0.8);
Save("Frost", Mix((Chime(0.5, 1568, 5), 0, 0.5), (Chime(0.45, 2093, 5), 0.05, 0.45), (Chime(0.4, 2637, 5), 0.1, 0.4), (Noise(0.55, 6000, 2500, 'h', 1, 0.02, 3), 0, 0.2)), 0.5);
Save("Lightning", Mix((Noise(0.07, 7000, 5000, 'h', 1, 0.001, 2), 0, 1), (Noise(0.45, 2500, 120, 'l', 1.5, 0.001, 3), 0.03, 1.1), (Tone(0.3, 90, 45, 'q', 0.001, 3, 55, 0.3), 0.02, 0.4)), 0.8);
Save("Heal", Mix((Chime(0.4, 523.25, 4), 0, 0.8), (Chime(0.4, 659.25, 4), 0.09, 0.8), (Chime(0.4, 783.99, 4), 0.18, 0.8), (Chime(0.55, 1046.5, 4), 0.27, 0.7)), 0.45);
Save("Smoke", Noise(0.55, 900, 350, 'l', 0.8, 0.04, 3), 0.45);

// Moving about
Save("Jump", Mix((Tone(0.13, 240, 470, 't', 0.008, 3), 0, 0.6), (Noise(0.06, 900, 500, 'l', 0.8, 0.002, 4), 0, 0.5)), 0.28);
Save("Land", Mix((Noise(0.09, 700, 180, 'l', 0.9, 0.002, 4), 0, 1), (Tone(0.08, 110, 60, 's', 0.002, 4), 0, 0.6)), 0.38);
Save("Door", Mix((Tone(0.28, 105, 82, 'w', 0.05, 1.5, 23, 0.12), 0, 0.35), (Noise(0.1, 600, 140, 'l', 1.2, 0.002, 5), 0.26, 1.2), (Tone(0.12, 130, 70, 's', 0.002, 5), 0.26, 0.9)), 0.45);
Save("Whistle", Mix((Tone(0.16, 1500, 1850, 's', 0.02, 0.8, 7, 0.01), 0, 1), (Tone(0.32, 1850, 2350, 's', 0.02, 1.8, 8, 0.015), 0.19, 1)), 0.3);

// Making and gathering
Save("Gather", Mix((Noise(0.13, 2400, 3800, 'b', 1.4, swell: 0.4), 0, 0.8), (Chime(0.18, 880, 9), 0.07, 0.6), (Chime(0.2, 1318.5, 9), 0.13, 0.6)), 0.4);
Save("Craft", Mix((Metal(0.28, 760, 8), 0, 1), (Metal(0.28, 800, 8), 0.2, 0.85), (Metal(0.45, 900, 6), 0.4, 1)), 0.5);
Save("Brew", Mix((Tone(0.08, 260, 620, 's', 0.004, 3), 0, 1), (Tone(0.09, 340, 760, 's', 0.004, 3), 0.1, 0.9), (Tone(0.07, 300, 820, 's', 0.004, 3), 0.18, 0.8), (Tone(0.1, 380, 900, 's', 0.004, 3), 0.27, 1), (Noise(0.45, 1500, 900, 'b', 2, 0.05, 2), 0, 0.25)), 0.45);
Save("Drink", Mix((Tone(0.11, 420, 210, 's', 0.008, 3), 0, 1), (Tone(0.11, 450, 220, 's', 0.008, 3), 0.15, 0.9), (Tone(0.14, 480, 250, 's', 0.008, 3), 0.3, 0.9)), 0.4);

// The interface and errands
Save("MenuMove", Tone(0.045, 720, 760, 't', 0.002, 4), 0.22);
Save("MenuSelect", Mix((Tone(0.07, 620, 620, 't', 0.002, 3), 0, 1), (Tone(0.11, 930, 930, 't', 0.002, 4), 0.055, 1)), 0.28);
Save("Talk", Mix((Tone(0.05, 340, 300, 'q', 0.004, 3), 0, 0.5), (Tone(0.05, 340, 300, 's', 0.004, 3), 0, 1)), 0.22);
Save("QuestAccept", Mix((Chime(0.3, 587.33, 5), 0, 1), (Chime(0.5, 880, 4), 0.14, 1)), 0.45);
Save("QuestReady", Mix((Chime(0.25, 783.99, 6), 0, 1), (Chime(0.25, 987.77, 6), 0.1, 1), (Chime(0.45, 1174.66, 4), 0.2, 1)), 0.4);
Save("QuestComplete", Mix((Chime(0.3, 523.25, 4), 0, 1), (Chime(0.3, 659.25, 4), 0.11, 1), (Chime(0.3, 783.99, 4), 0.22, 1), (Chime(0.9, 1046.5, 3), 0.36, 1.1), (Chime(0.9, 659.25, 3), 0.36, 0.7), (Chime(0.9, 783.99, 3), 0.36, 0.7)), 0.55);

// The barrow
Save("Screech", Mix((Tone(0.22, 2600, 1700, 'q', 0.004, 3, 45, 0.14), 0, 0.5), (Noise(0.16, 5200, 3400, 'b', 3, swell: 0.3), 0, 0.6)), 0.3);
Save("Roar", Mix((Tone(0.95, 96, 58, 'w', 0.08, 1.8, 17, 0.13), 0, 0.7), (Tone(0.95, 143, 88, 'w', 0.1, 2, 21, 0.1), 0.02, 0.4), (Noise(0.9, 620, 240, 'l', 2.2, swell: 0.25), 0, 1)), 0.7);
Save("Slam", Mix((Tone(0.6, 92, 28, 's', 0.002, 3), 0, 1.2), (Noise(0.5, 900, 80, 'l', 1.3, 0.002, 3.5), 0, 1), (Noise(0.1, 3000, 900, 'b', 1, 0.001, 5), 0, 0.5), (Noise(0.45, 1400, 3200, 'b', 2.5, swell: 0.2), 0.08, 0.25)), 0.8);
Save("Victory", Mix((Chime(0.35, 392, 3), 0, 1), (Chime(0.35, 392, 3), 0.18, 1), (Chime(0.35, 392, 3), 0.36, 1), (Chime(0.6, 523.25, 3), 0.54, 1.1), (Tone(0.5, 130.8, 130.8, 't', 0.01, 1.5), 0.54, 0.8), (Chime(0.4, 466.16, 3), 0.98, 1), (Chime(0.75, 587.33, 2.5), 1.2, 1.1), (Chime(0.75, 783.99, 2.5), 1.2, 0.8), (Tone(0.75, 196, 196, 't', 0.01, 1.6), 1.2, 0.7)), 0.6);

// Slipping aside and finding things
Save("Dodge", Mix((Noise(0.22, 1900, 500, 'b', 1.8, swell: 0.3), 0, 1), (Noise(0.07, 600, 200, 'l', 0.9, 0.002, 5), 0.01, 0.5)), 0.34);
Save("Coin", Mix((Chime(0.08, 1975.5, 7), 0, 0.8), (Chime(0.24, 2637, 6), 0.055, 1)), 0.26);
Save("Chest", Mix((Tone(0.24, 150, 245, 'w', 0.03, 1.2, 31, 0.1), 0, 0.3), (Noise(0.07, 900, 250, 'l', 1.2, 0.002, 5), 0.23, 1), (Chime(0.3, 783.99, 5), 0.3, 0.7), (Chime(0.3, 1046.5, 5), 0.38, 0.7), (Chime(0.55, 1568, 4), 0.46, 0.7)), 0.45);

// Things that give way. These come last, so that the noise in the ones above stays as it was.
Save("Shatter", Mix((Noise(0.09, 2600, 1400, 'h', 0.9, 0.001, 5), 0, 1), (Noise(0.3, 1900, 700, 'b', 2.4, 0.002, 6), 0.01, 0.8), (Chime(0.12, 2093, 9), 0.03, 0.2), (Chime(0.14, 1567.98, 9), 0.09, 0.2), (Noise(0.06, 3400, 2200, 'b', 3, 0.001, 6), 0.14, 0.45)), 0.4);
Save("Spring", Mix((Tone(0.26, 150, 520, 's', 0.004, 2.5, 26, 0.08), 0, 1), (Tone(0.18, 300, 900, 't', 0.01, 4), 0.02, 0.35), (Noise(0.07, 500, 200, 'l', 1, 0.002, 5), 0, 0.5)), 0.42);
Save("Squelch", Mix((Noise(0.16, 900, 260, 'l', 2.2, 0.01, 3), 0, 1), (Tone(0.18, 210, 80, 's', 0.008, 3, 31, 0.12), 0, 0.8), (Tone(0.07, 380, 760, 's', 0.004, 4), 0.11, 0.4)), 0.5);

// Frostfell: a wolf calling the pack, and rotten ice giving way.
Save("Howl", Mix((Tone(0.35, 300, 620, 't', 0.06, 0.6, 6, 0.01), 0, 0.8), (Tone(0.85, 620, 560, 't', 0.02, 1.4, 6, 0.018), 0.34, 1), (Tone(0.85, 1244, 1124, 's', 0.05, 2, 6, 0.018), 0.34, 0.2), (Noise(1.1, 900, 650, 'b', 5, swell: 0.4), 0.05, 0.12)), 0.45);
Save("Crack", Mix((Noise(0.05, 6500, 3500, 'h', 1, 0.001, 4), 0, 1), (Metal(0.09, 2300, 12), 0.01, 0.3), (Noise(0.04, 4800, 3000, 'h', 1, 0.001, 4), 0.09, 0.7), (Noise(0.22, 2400, 500, 'b', 2.2, 0.002, 5), 0.13, 0.9), (Tone(0.16, 170, 80, 's', 0.001, 5), 0.13, 0.5)), 0.45);

// The pit's gong: a mallet's thud, and bronze that beats against itself as it rings.
Save("Gong", Mix((Tone(0.09, 190, 90, 's', 0.001, 4), 0, 0.9), (Noise(0.05, 900, 300, 'l', 1, 0.001, 5), 0, 0.7), (Tone(1.95, 98, 97, 's', 0.004, 2.2), 0, 0.9), (Tone(1.95, 101.5, 100.5, 's', 0.004, 2.4), 0, 0.7), (Tone(1.8, 197, 196, 's', 0.02, 2.8), 0, 0.5), (Tone(1.8, 263, 261, 's', 0.06, 2.8), 0, 0.45), (Tone(1.4, 411, 408, 's', 0.1, 3), 0, 0.25), (Tone(1.1, 587, 583, 's', 0.12, 3.5), 0, 0.14)), 0.6);

// The mire: a toad's rattling croak, and the slap of its tongue after it.
Save("Croak", Mix((Tone(0.24, 128, 96, 'q', 0.006, 2, 29, 0.28), 0, 0.5), (Tone(0.24, 256, 190, 'w', 0.01, 3, 29, 0.2), 0, 0.3), (Noise(0.1, 800, 2600, 'b', 2, swell: 0.7), 0.2, 0.8), (Noise(0.05, 2000, 500, 'l', 1.2, 0.001, 5), 0.29, 1)), 0.45);
// The Windspire's: a lever thrown home, a bell left to sound and a portcullis grinding in its grooves.
Save("Lever", Mix((Noise(0.05, 2400, 700, 'l', 1, 0.001, 5), 0, 0.8), (Tone(0.09, 190, 95, 'q', 0.001, 5), 0, 0.4), (Metal(0.18, 420, 9), 0.05, 0.6)), 0.45);
Save("Chime", Mix((Chime(1.9, 523.25, 2.4), 0, 1), (Chime(1.9, 261.63, 2), 0, 0.6), (Tone(1.9, 526, 526, 's', 0.01, 2.6), 0, 0.4), (Noise(0.03, 5000, 2500, 'h'), 0, 0.3)), 0.55);
Save("Gate", Mix((Noise(0.5, 380, 240, 'b', 2.5, 0.02, 1.5), 0, 0.7), (Metal(0.12, 150, 8), 0.02, 0.5), (Metal(0.1, 172, 9), 0.17, 0.4), (Metal(0.1, 160, 9), 0.31, 0.4), (Noise(0.08, 900, 200, 'l', 1, 0.001, 5), 0.45, 0.9)), 0.4);

// The arts: resolve filling, and all of it let go. A champion's horn calls under both.
Save("Roused", Mix((Chime(0.3, 659.25, 5), 0, 0.8), (Chime(0.35, 987.77, 4), 0.07, 0.9), (Chime(0.6, 1318.5, 3.5), 0.14, 1), (Noise(0.4, 7000, 5000, 'h', 1, 0.1, 3), 0.1, 0.1)), 0.42);
Save("Unleash", Mix((Noise(0.45, 500, 3600, 'b', 2.2, swell: 0.55), 0, 0.9), (Tone(0.4, 110, 330, 'w', 0.05, 2), 0, 0.3), (Chime(0.5, 783.99, 4), 0.16, 0.6), (Chime(0.5, 1174.66, 4), 0.2, 0.5), (Tone(0.3, 80, 40, 's', 0.002, 4), 0.2, 0.9)), 0.55);
Save("Champion", Mix((Tone(0.3, 146.8, 146.8, 'w', 0.04, 1.2, 5, 0.01), 0, 0.5), (Tone(0.3, 220, 220, 'w', 0.05, 1.4, 5, 0.01), 0, 0.3), (Tone(0.8, 196, 192, 'w', 0.03, 1.8, 6, 0.015), 0.3, 0.55), (Tone(0.8, 293.66, 288, 'w', 0.04, 2, 6, 0.015), 0.3, 0.35), (Noise(0.7, 700, 400, 'b', 3, swell: 0.3), 0.3, 0.2)), 0.5);

foreach (string path in Directory.GetFiles(folder, "*.wav").Order())
{
    Console.WriteLine($"{path} {(new FileInfo(path).Length - 44) / 2.0 / rate:0.00}s");
}
