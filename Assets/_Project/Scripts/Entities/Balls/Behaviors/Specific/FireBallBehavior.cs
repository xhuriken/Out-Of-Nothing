using System;

/// <summary>
/// The fire ball: any ball that stayed long enough next to a lit Sun (see SunMachine). It burns forever.
/// The player puts it on a machine like a green ball: the machine strikes one more time in each measure (see BeatMachine).
/// Its look is in FireLook.
/// </summary>
[Serializable]
public class FireBallBehavior : BallBehavior
{
    /// <summary>
    /// It never splits: only the Sun makes one.
    /// </summary>
    public override void OnDuplicate(BallEntity ball) { }
}
