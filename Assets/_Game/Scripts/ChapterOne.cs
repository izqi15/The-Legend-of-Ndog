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
    public const int IceLast=10, StormLast=15, FinalLast=20;
    public bool Abyss => Number>StormLast && Number<=FinalLast;
    public bool Malgrath => Number==FinalLast;
    public bool RuinsLayout => Storm || Abyss;
    public const string ThirdRoom="Storm Spire";
    public bool Storm => Number>=11 && Number<=StormLast;
    public bool Voltazar => Number==StormLast;
    public bool Triple => Number==13 || Number==14 || Number==18 || Number==19;
    public bool HasEgg => Number==6 || Number==11;
    public int Turn => (Number==13 || Number==19) ? 1 : (Number==14 || Number==18) ? -1 : 0;
    public Point Spire => new Point(Turn*32,NextRoom.Z+4);
    public int ExitDirection => Triple ? Turn : Direction;
    public int SealCount => Triple ? 3 : Number==11 ? 1 : 0;
    public bool OpensWith(int index,NdogDragon element)
    {
        if(index<0 || index>=SealCount) return false;
        if(Number==11) return element==NdogDragon.Voltra;
        return element==(index==0 ? NdogDragon.Ignis : index==1 ? NdogDragon.Glacius : NdogDragon.Voltra);
    }
    public bool Frozen => Number>=6 && Number<=IceLast;
    public bool Cryomor => Number==IceLast;
    public bool HasLake => Number==6 || Number==8 || Number==9;
    public bool NeedsTorch => Number==8 || Number==9;
    public int Shore => NextRoom.Z-3;
    public bool ReadyForTorch(bool frozen) => NeedsTorch && (Number==8 || frozen);
    public bool ReadyForIce(bool lit) => HasLake && (Number!=8 || lit);
    public bool ElementsComplete(bool frozen,bool lit) =>
        (!HasLake || frozen) && (!NeedsTorch || lit);
    public static int CampLimit(int cleared) => Math.Min(FinalLast,cleared+1);
    public static int FromCamp(int cleared,int request,bool pending)
    {
        if(cleared<1 || cleared>FinalLast || request<1 || request>CampLimit(cleared)) return 0;
        // Pending treasure is optional, including in older version 3 saves.
        return request;
    }
    public int ChapterNumber => (Number-1)/5+1;
    public string ChapterLabel => "CHAPTER "+ChapterNumber+"   /   "+
        (Abyss ? "THE FINAL ABYSS" : Storm ? "THE STORMBOUND RUINS" :
        Frozen ? "THE FROZEN DEPTHS" : "THE AWAKENING OF FIRE");
    public string RootName => Abyss ? "Chapter 4 - The Final Abyss" : Storm ? "Chapter 3 - The Stormbound Ruins" : Frozen ? "Chapter 2 - The Frozen Depths" : "Chapter 1 - Fire Dungeon";
    public bool IsBoss => Number == Last || Cryomor || Voltazar || Malgrath;
    public int HalfWidth => IsBoss ? 15 : 10;
    public int CenterZ => IsBoss ? 10 : 6;
    public int Direction => Math.Sign(NextRoom.X);
    public int BridgeHalfWidth => Number == 4 || Number==9 || Number==14 || Number==19 ? 2 : 3;
    public int RoomDistance => Math.Abs(NextRoom.X) + NextRoom.Z - 6;
    public string Heading => ExitDirection == 0 ? "utara" : ExitDirection > 0 ? "timur" : "barat";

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
            case 6: return new ChapterOne(6,"Telur di Bawah Es",new Point(0,36),new Point(0,44),
                new[] {
                    new Guard(Foe.Goblin,1,-4,9),new Guard(Foe.Goblin,1,4,10),
                    new Guard(Foe.CaveBat,1,-2,14),new Guard(Foe.CaveBat,1,5,14)
                });
            case 7: return new ChapterOne(7,"Lorong Gema",new Point(34,6),new Point(42,6),
                new[] {
                    new Guard(Foe.Orc,1,-5,9),new Guard(Foe.CaveBat,1,1,12),
                    new Guard(Foe.CaveBat,1,6,9),new Guard(Foe.Orc,2,29,5),
                    new Guard(Foe.Orc,2,37,10),new Guard(Foe.CaveBat,2,34,0),
                    new Guard(Foe.CaveBat,2,39,3)
                });
            case 8: return new ChapterOne(8,"Bara di Balik Salju",new Point(0,34),new Point(0,42),
                new[] {
                    new Guard(Foe.Goblin,1,-6,7),new Guard(Foe.Goblin,1,6,7),
                    new Guard(Foe.Orc,1,0,10),new Guard(Foe.Orc,1,-5,13),
                    new Guard(Foe.Goblin,1,5,13)
                });
            case 9: return new ChapterOne(9,"Ambang Takhta Beku",new Point(0,40),new Point(0,48),
                new[] {
                    new Guard(Foe.Goblin,1,-7,6),new Guard(Foe.Goblin,1,7,6),
                    new Guard(Foe.CaveBat,1,-4,10),new Guard(Foe.CaveBat,1,4,10),
                    new Guard(Foe.Orc,1,0,10),new Guard(Foe.Orc,1,-6,14),
                    new Guard(Foe.Orc,1,6,14)
                });
            case 10: return new ChapterOne(10,"Cryomor",new Point(0,0),new Point(0,22),
                Array.Empty<Guard>());
            case 11: return new ChapterOne(11,"Telur di Menara Badai",new Point(0,34),new Point(0,42),
                new[] {
                    new Guard(Foe.Goblin,1,-5,9), new Guard(Foe.Goblin,1,5,9),
                    new Guard(Foe.Goblin,1,0,12), new Guard(Foe.CaveBat,1,-6,14),
                    new Guard(Foe.CaveBat,1,6,14)
                });
            case 12: return new ChapterOne(12,"Galeri Guntur",new Point(-34,6),new Point(-42,6),
                new[] {
                    new Guard(Foe.Orc,1,0,9), new Guard(Foe.Orc,1,6,12),
                    new Guard(Foe.CaveBat,1,-6,8), new Guard(Foe.CaveBat,1,-2,14),
                    new Guard(Foe.Orc,2,-29,6), new Guard(Foe.Orc,2,-37,2),
                    new Guard(Foe.CaveBat,2,-33,11), new Guard(Foe.CaveBat,2,-39,10)
                });
            case 13: return new ChapterOne(13,"Tiga Segel Timur",new Point(0,32),new Point(40,36),
                new[] {
                    new Guard(Foe.Goblin,1,-6,8), new Guard(Foe.Goblin,1,6,8),
                    new Guard(Foe.Orc,1,0,9), new Guard(Foe.Orc,1,-5,13),
                    new Guard(Foe.Goblin,1,0,14), new Guard(Foe.Orc,1,5,13)
                });
            case 14: return new ChapterOne(14,"Benteng Penangkal Petir",new Point(0,38),new Point(-40,42),
                new[] {
                    new Guard(Foe.Goblin,1,-7,6),new Guard(Foe.Goblin,1,7,6),
                    new Guard(Foe.Orc,1,0,9),new Guard(Foe.CaveBat,1,-5,10),
                    new Guard(Foe.CaveBat,1,5,10),new Guard(Foe.Orc,1,-6,14),
                    new Guard(Foe.Orc,1,6,14),new Guard(Foe.CaveBat,1,0,14)
                });
            case 15: return new ChapterOne(15,"Voltazar",new Point(0,0),new Point(0,22),
                Array.Empty<Guard>());
            case 16: return new ChapterOne(16,"Ambang Kelam",new Point(36,6),new Point(44,6),
                new[] {
                    new Guard(Foe.Goblin,1,-5,8),
                    new Guard(Foe.Orc,1,0,10),
                    new Guard(Foe.CaveBat,1,5,8),
                    new Guard(Foe.Goblin,1,-6,13),
                    new Guard(Foe.CaveBat,2,31,8),
                    new Guard(Foe.Orc,2,36,10),
                    new Guard(Foe.Orc,2,41,8),
                    new Guard(Foe.Goblin,2,30,13),
                    new Guard(Foe.CaveBat,2,41,13)
                });
            case 17: return new ChapterOne(17,"Koridor Tanpa Fajar",new Point(0,36),new Point(0,44),
                new[] {
                    new Guard(Foe.Goblin,1,-5,8),
                    new Guard(Foe.CaveBat,1,0,10),
                    new Guard(Foe.CaveBat,1,5,8),
                    new Guard(Foe.Orc,1,-6,13),
                    new Guard(Foe.Goblin,1,5,13),
                    new Guard(Foe.Orc,2,-5,38),
                    new Guard(Foe.Orc,2,0,40),
                    new Guard(Foe.CaveBat,2,5,38),
                    new Guard(Foe.Orc,2,-6,43),
                    new Guard(Foe.CaveBat,2,5,43),
                    new Guard(Foe.Goblin,2,0,44)
                });
            case 18: return new ChapterOne(18,"Tiga Bara Terakhir",new Point(0,35),new Point(-40,39),
                new[] {
                    new Guard(Foe.Orc,1,-5,8),
                    new Guard(Foe.CaveBat,1,0,10),
                    new Guard(Foe.CaveBat,1,5,8),
                    new Guard(Foe.Orc,1,-6,13),
                    new Guard(Foe.Orc,1,5,13),
                    new Guard(Foe.CaveBat,1,0,14),
                    new Guard(Foe.Orc,1,-3,11),
                    new Guard(Foe.CaveBat,1,3,11)
                });
            case 19: return new ChapterOne(19,"Segel Kehampaan",new Point(0,40),new Point(40,44),
                new[] {
                    new Guard(Foe.Goblin,1,-5,8),
                    new Guard(Foe.Orc,1,0,10),
                    new Guard(Foe.CaveBat,1,5,8),
                    new Guard(Foe.Orc,1,-6,13),
                    new Guard(Foe.CaveBat,1,5,13),
                    new Guard(Foe.Goblin,1,0,14),
                    new Guard(Foe.Orc,1,-3,11),
                    new Guard(Foe.CaveBat,1,3,11),
                    new Guard(Foe.Goblin,1,-7,5),
                    new Guard(Foe.Orc,1,7,5)
                });
            case 20: return new ChapterOne(20,"Malgrath",new Point(0,0),new Point(0,22),
                Array.Empty<Guard>());
            default: throw new ArgumentOutOfRangeException(nameof(stage));
        }
    }
}
