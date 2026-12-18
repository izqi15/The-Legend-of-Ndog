using System;

// All positions are world-space X/Z metres relative to the GameManager.
// Rendering, combat, navigation and checkpoints share this definition.
public enum Foe { Goblin, Orc, CaveBat }

public sealed class ChapterOne
{
    public const int Last = 5;
    public const string FirstRoom = "Entrance Hall", SecondRoom = "Inner Sanctum", Arena = "Crucible";

    public readonly struct Point
    {
        public readonly int X, Z;
        public Point(int x, int z) { X = x; Z = z; }
    }

    public readonly struct Guard
    {
        public readonly Foe Kind;
        public readonly int Room;
        public readonly Point At;
        public Guard(Foe kind, int room, int x, int z)
        {
            Kind = kind; Room = room; At = new Point(x,z);
        }
    }

    public int Number { get; }
    public string Name { get; }
    public Point NextRoom { get; }
    public Point Exit { get; }
    public Guard[] Guards { get; }
    public Point[] Altars { get; }
    public bool IsBoss => Number == Last;
    public int HalfWidth => IsBoss ? 15 : 10;
    public int CenterZ => IsBoss ? 10 : 6;
    public int Direction => Math.Sign(NextRoom.X);
    public int BridgeHalfWidth => Number == 4 ? 2 : 3;
    public int RoomDistance => Math.Abs(NextRoom.X) + NextRoom.Z - 6;
    public string Heading => Direction == 0 ? "utara" : Direction > 0 ? "timur" : "barat";

    private ChapterOne(int number, string name, Point second, Point exit, Guard[] guards, params Point[] altars)
    {
        Number = number; Name = name; NextRoom = second; Exit = exit;
        Guards = guards; Altars = altars;
    }

    public bool CanExit(int remaining, int lit, bool bossDead)
    {
        return remaining == 0 && lit == Altars.Length && (!IsBoss || bossDead);
    }

    public static int Resolve(int completed, int replay)
    {
        if (completed < 0 || completed > Last) throw new ArgumentOutOfRangeException(nameof(completed));
        if (replay > 0 && replay <= completed) return replay;
        return completed == Last ? 0 : completed + 1; // 0 is Ember Camp.
    }

    public static ChapterOne For(int stage)
    {
        switch (stage)
        {
            case 1: return new ChapterOne(1, "Telur di Antara Bara", new Point(0,28), new Point(0,35),
                // The closest patrol is outside detection range while the player learns the controls.
                new[] {
                    new Guard(Foe.Goblin,1,0,9),
                    new Guard(Foe.Goblin,1,-6,13), new Guard(Foe.Goblin,1,6,13)
                },
                new Point(0,26));
            case 2: return new ChapterOne(2, "Lorong Basalt", new Point(28,6), new Point(35,6),
                new[] {
                    new Guard(Foe.Goblin,1,0,9), new Guard(Foe.CaveBat,1,6,10),
                    new Guard(Foe.Goblin,2,24,3), new Guard(Foe.Goblin,2,30,0),
                    new Guard(Foe.CaveBat,2,29,11)
                });
            case 3: return new ChapterOne(3, "Dua Obor", new Point(-26,6), new Point(-33,6),
                new[] {
                    new Guard(Foe.Goblin,1,0,9), new Guard(Foe.Goblin,1,6,10),
                    new Guard(Foe.Goblin,1,-6,7), new Guard(Foe.Orc,1,-3,13),
                    new Guard(Foe.Goblin,2,-20,3), new Guard(Foe.Goblin,2,-21,10),
                    new Guard(Foe.Goblin,2,-29,1), new Guard(Foe.Orc,2,-28,7)
                }, new Point(-25,1), new Point(-25,11));
            case 4: return new ChapterOne(4, "Ambang Kawah", new Point(0,36), new Point(0,43),
                new[] {
                    new Guard(Foe.Goblin,1,-6,7), new Guard(Foe.Goblin,1,6,7),
                    new Guard(Foe.CaveBat,1,0,10), new Guard(Foe.CaveBat,1,-6,12),
                    new Guard(Foe.Orc,1,-2,14), new Guard(Foe.Orc,1,4,13),
                    new Guard(Foe.Goblin,2,-4,30), new Guard(Foe.Goblin,2,4,30),
                    new Guard(Foe.CaveBat,2,-7,34), new Guard(Foe.CaveBat,2,7,34),
                    new Guard(Foe.Orc,2,-3,37), new Guard(Foe.Orc,2,3,37)
                },
                new Point(-6,38), new Point(0,34), new Point(6,38));
            case 5: return new ChapterOne(5, "Ignaroth", new Point(0,0), new Point(0,22),
                Array.Empty<Guard>());
            default: throw new ArgumentOutOfRangeException(nameof(stage));
        }
    }
}
