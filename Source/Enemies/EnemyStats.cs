namespace Markwardt.PixelSidescroller;

/// <summary>What one sort of enemy is capable of.</summary>
/// <param name="Health">Health when unhurt.</param>
/// <param name="Damage">Damage of an attack.</param>
/// <param name="Speed">Walking speed in pixels per second.</param>
/// <param name="Range">How close it attacks from, in pixels.</param>
/// <param name="WindUp">Seconds an attack is telegraphed for.</param>
/// <param name="Recover">Seconds after an attack before moving again.</param>
/// <param name="Sight">How far it can see ahead, in pixels.</param>
/// <param name="Ranged">Whether it attacks with arrows.</param>
/// <param name="Sturdy">Whether light blows fail to make it flinch.</param>
/// <param name="Flies">Whether it hovers above the ground and attacks by swooping.</param>
/// <param name="Hangs">Whether it waits overhead on a thread and drops on whoever passes beneath.</param>
/// <param name="Boss">Whether it is a boss: hard to stop, enraged at half health and named across the screen.</param>
/// <param name="Pounces">Whether it attacks by leaping along the ground at its prey.</param>
/// <param name="ColdBorn">Whether it is a creature of the cold: frost barely touches it and fire sears it.</param>
/// <param name="FireBorn">Whether it is a creature of fire: it never catches, and frost and water hurt it more.</param>
internal readonly record struct EnemyStats(float Health, float Damage, float Speed, float Range, double WindUp, double Recover, float Sight, bool Ranged = false, bool Sturdy = false, bool Flies = false, bool Hangs = false, bool Boss = false, bool Pounces = false, bool ColdBorn = false, bool FireBorn = false);
