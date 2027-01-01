namespace NewGamePlus.Power;

/// <summary>A skeleton's place in a room.</summary>
/// <param name="X">In tiles of 16 pixels of the plan.</param>
/// <param name="Color">One of <see cref="Skeleton"/>'s kinds.</param>
/// <param name="Turn">An archer's: 1 shoots down, -1 up.</param>
internal readonly record struct Stand(double X, double Y, int Color = Skeleton.Pale, int Turn = 0);

/// <summary>A room of the crypt and who waits in it.</summary>
/// <param name="Name">For what is kept of it.</param>
/// <param name="Area">Its floor.</param>
/// <param name="Skeletons">They stand there each time Link comes in.</param>
/// <param name="IsReplaced">One that a bomb or a hole has ended is back at its place after a while: the room's puzzle needs it.</param>
/// <param name="EmptyOnce">What was done here for good, after which nobody is in it any more; null: they always come.</param>
internal sealed record Chamber(string Name, Area Area, Stand[] Skeletons, bool IsReplaced = true, string EmptyOnce = null);
