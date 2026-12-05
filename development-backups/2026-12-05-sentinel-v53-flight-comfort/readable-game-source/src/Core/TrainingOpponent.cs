using System.Numerics;

namespace FracturedDominion.Core;

public sealed record TrainingOpponentSettings
{
    public float PatrolRadius { get; init; } = 18;
    public float AngularSpeed { get; init; } = .35f;
    public float WeaponRange { get; init; } = 220;
    public float Damage { get; init; } = 24;
    public float FireSeconds { get; init; } = 2;
    public void Validate()
    {
        if (!new[] { PatrolRadius, AngularSpeed, WeaponRange, Damage, FireSeconds }.All(x => float.IsFinite(x) && x > 0))
            throw new InvalidDataException("Invalid training opponent settings.");
    }
}

public sealed partial class Simulation
{
    private double trainingTime, trainingFireClock;
    private bool trainingEngaged, trainingCeasefire;
    public Vector3 TrainingTargetPosition { get; private set; }
    public long TrainingWeaponPulse { get; private set; }
    public Vector3 TrainingShotStart { get; private set; }
    public Vector3 TrainingShotEnd { get; private set; }
    public string TrainingOpponentStatus => TrainingTargetHealth <= 0 ? "DISABLED" : trainingCeasefire ? "CEASE FIRE · RESET" : trainingEngaged ? "RETURN FIRE" : "PATROLLING";

    private void ResetTrainingOpponent()
    {
        ClearTargetLock(); trainingEngaged = false; trainingCeasefire = false;
        trainingTime = trainingFireClock = 0;
        TrainingTargetHealth = TrainingTargetMaxHealth;
        TrainingTargetPosition = Content.Locations.First(x => x.Id == "drone").Position;
    }
    private void TickTrainingOpponent(double seconds)
    {
        if (!trainingEnabled || TrainingTargetHealth <= 0 || State.Docked || IsJumping || Ship.Hull <= 0 || trainingCeasefire)
        { trainingEngaged = false; trainingFireClock = 0; return; }
        var settings = Content.TrainingOpponent;
        var home = Content.Locations.First(x => x.Id == "drone").Position;
        // Bounded patrol with lateral and vertical changes, rather than chasing players into the belt.
        trainingTime += seconds;
        var angle = (float)(trainingTime * settings.AngularSpeed);
        TrainingTargetPosition = home + new Vector3(settings.PatrolRadius * (MathF.Cos(angle) - 1), settings.PatrolRadius * .35f * MathF.Sin(angle * 2), settings.PatrolRadius * MathF.Sin(angle));
        if (!trainingEngaged) return;
        if (Vector3.Distance(State.Position, TrainingTargetPosition) > settings.WeaponRange)
        { trainingFireClock = 0; return; }
        trainingFireClock += seconds;
        while (trainingFireClock + 1e-7 >= settings.FireSeconds)
        {
            trainingFireClock -= settings.FireSeconds;
            TrainingShotStart = TrainingTargetPosition; TrainingShotEnd = State.Position; TrainingWeaponPulse++;
            ApplyDamage(settings.Damage, nonLethal: true, source: TrainingTargetPosition);
            if (Ship.Hull <= 1)
            {
                trainingCeasefire = true; trainingEngaged = false; ClearTargetLock();
                Status = "Training complete: opponent ceased fire at minimum hull. Retreat for station repairs; Reset Target restarts.";
                break;
            }
        }
    }
}
