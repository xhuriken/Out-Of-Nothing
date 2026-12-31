/// <summary>
/// The small scenes of the journal. The numbers are in the assets: a new one goes at the end.
/// </summary>
public enum DemoKind
{
    None = 0,
    Machine = 1, // The balls come in the machine, it works, the result leaves
    Click = 2, // The hand clicks a ball until the ones that leave split from it, or until it vanishes if there is none
    Swing = 3,
    Fall = 4,
    Circle = 5,
    Rocket = 6,
    Jump = 7, // A purple ball takes its neighbours with it
    Hunt = 8, // A black ball eats the balls that come
    Eat = 9, // The black hole eats the balls that come, and throws back the ones that leave
    Buy = 10,
    Overload = 11,
    Filter = 12, // A bumper only pushes the kind of ball that leaves, or all of them
    Hit = 13, // A ball falls on a piston
    Energy = 14, // A generator feeds the item through a yellow ball
    Switch = 15, // The same, and the hand turns the generator off, then on
    Upgrade = 16, // The hand puts a ball on the ring of a machine, or gives its color to a bumper
    Pinball = 17,
    Beacon = 18,
    Beam = 19,
    Mirror = 20,
    Ignite = 21, // A laser lights a cold Sun
    Cook = 22, // A ball stays near the Sun until it burns, or falls in it if nothing leaves
    Select = 23,
    Carry = 24, // The hand moves all the selected balls
    Pen = 25
}
