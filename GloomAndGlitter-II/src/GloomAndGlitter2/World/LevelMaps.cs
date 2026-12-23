namespace GloomAndGlitter2.World;

/// <summary>
/// Tile maps for every room, carved out of solid stone with a few readable operations.
/// See <see cref="Level"/> for the legend.
/// </summary>
public static class LevelMaps
{
    private sealed class Room
    {
        private readonly char[][] _g;
        public Room(int w, int h) => _g = Enumerable.Range(0, h).Select(_ => new string('#', w).ToCharArray()).ToArray();

        public Room Carve(int x0, int y0, int x1, int y1, char c = '.')
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) _g[y][x] = c;
            return this;
        }

        public Room Put(char c, int x, int y) { _g[y][x] = c; return this; }

        public Room Plat(int y, int x0, int x1) => Carve(x0, y, x1, y, '=');

        public Room Torches(int y, params int[] xs)
        {
            foreach (var x in xs) _g[y][x] = 't';
            return this;
        }

        public string[] Rows() => _g.Select(r => new string(r)).ToArray();
    }

    // ------------------------------------------------------------------ Greige Manor

    public static readonly string[] Manor1 = new Room(72, 20)
        .Carve(1, 2, 70, 14)
        .Carve(5, 2, 5, 11, '#').Carve(5, 12, 5, 14, 'v').Put('1', 2, 14)          // veil door: needs Strut Dash
        .Put('P', 9, 14).Put('S', 14, 14).Put('V', 20, 14)
        .Plat(12, 25, 29).Plat(9, 31, 35).Put('K', 33, 8)
        .Carve(28, 16, 40, 18).Carve(31, 15, 34, 15, 'F').Put('3', 38, 18)          // cracked dance floor: needs Death Drop
        .Carve(56, 12, 62, 14, '#').Carve(57, 13, 61, 14).Carve(56, 13, 56, 14, 'C').Put('2', 59, 14) // needs Glitter Bomb
        .Put('m', 42, 14).Put('g', 52, 14).Put('o', 46, 5).Put('b', 24, 5)
        .Carve(71, 12, 71, 14).Put('E', 69, 14)
        .Torches(9, 8, 22, 40, 52, 66)
        .Rows();

    public static readonly string[] Manor2 = new Room(70, 17)
        .Carve(1, 2, 68, 14).Carve(0, 12, 0, 14).Put('W', 1, 14)
        .Carve(30, 2, 30, 14, 'X').Carve(60, 2, 60, 14, 'X').Put('B', 50, 14)
        .Carve(69, 12, 69, 14).Put('E', 68, 14)
        .Plat(11, 8, 12).Plat(8, 15, 19).Put('K', 17, 7)
        .Put('m', 22, 14).Put('o', 12, 4).Put('p', 26, 6).Put('S', 4, 14)
        .Torches(8, 5, 25, 36, 54, 65)
        .Rows();

    public static readonly string[] Manor3 = new Room(40, 36)
        .Carve(5, 2, 36, 33)
        .Carve(0, 31, 4, 33).Put('W', 1, 33)
        .Plat(31, 6, 11).Plat(28, 13, 18).Plat(25, 20, 25).Plat(22, 27, 32).Plat(19, 31, 36)
        .Plat(16, 22, 27).Plat(13, 13, 18).Plat(10, 5, 9)
        .Carve(10, 7, 38, 7, '#').Carve(10, 2, 38, 6)
        .Carve(39, 4, 39, 6).Put('E', 38, 6)
        .Carve(37, 16, 37, 18, 'C').Carve(38, 16, 38, 18).Put('K', 38, 18)
        .Put('K', 8, 33).Put('m', 15, 33).Put('o', 20, 20).Put('b', 28, 14).Put('b', 12, 25).Put('p', 24, 4)
        .Put('t', 10, 28).Put('t', 30, 20).Put('t', 22, 12).Put('t', 8, 22).Put('t', 20, 4)
        .Rows();

    public static readonly string[] Manor4 = new Room(76, 17)
        .Carve(1, 2, 74, 14).Carve(0, 12, 0, 14).Put('W', 1, 14)
        .Carve(14, 14, 16, 14, '^')
        .Plat(12, 22, 25).Plat(9, 27, 30).Put('K', 28, 8)
        .Plat(10, 40, 43).Put('K', 41, 9)
        .Put('S', 48, 14)
        .Carve(52, 2, 52, 14, 'X').Put('B', 66, 14)
        .Put('g', 10, 14).Put('p', 20, 4).Put('m', 33, 14).Put('o', 37, 5).Put('k', 44, 14)
        .Torches(8, 6, 20, 34, 46, 58, 70)
        .Rows();

    // ------------------------------------------------------------------ Neon Necropolis

    public static readonly string[] Neon1 = new Room(70, 20)
        .Carve(1, 2, 68, 17)
        .Carve(1, 9, 12, 17, '#').Carve(13, 12, 20, 17, '#').Carve(21, 15, 28, 17, '#')
        .Put('1', 3, 8).Put('S', 8, 8).Put('V', 5, 8)
        .Carve(46, 13, 50, 17, '#').Put('K', 48, 12)
        .Carve(55, 17, 57, 17, '^')
        .Carve(69, 15, 69, 17).Put('E', 67, 17)
        .Put('K', 35, 17)
        .Put('k', 32, 17).Put('s', 40, 2).Put('s', 52, 2).Put('o', 27, 6).Put('n', 62, 17).Put('p', 38, 7)
        .Torches(10, 24, 40, 60).Put('t', 10, 5)
        .Rows();

    public static readonly string[] Neon2 = new Room(84, 20)
        .Carve(1, 2, 82, 17).Carve(0, 15, 0, 17).Put('W', 1, 17)
        .Carve(19, 12, 24, 17, '#').Carve(19, 15, 19, 17, 'v').Carve(20, 15, 23, 17).Put('K', 22, 17)
        .Carve(30, 17, 32, 17, '^')
        .Carve(42, 17, 45, 17, '^').Plat(14, 43, 44)
        .Plat(13, 34, 37).Put('K', 36, 12)
        .Put('S', 55, 17)
        .Carve(60, 2, 60, 17, 'X').Carve(81, 2, 81, 17, 'X').Put('B', 72, 17)
        .Carve(83, 15, 83, 17).Put('E', 82, 17)
        .Put('k', 12, 17).Put('s', 26, 2).Put('m', 38, 17).Put('p', 50, 6).Put('i', 47, 7).Put('b', 16, 7)
        .Torches(10, 8, 28, 48, 56).Put('t', 70, 8)
        .Rows();

    public static readonly string[] Neon3 = new Room(64, 24)
        .Carve(1, 2, 62, 21)
        .Carve(0, 19, 0, 21).Put('W', 1, 21)
        .Carve(18, 21, 27, 21, '^').Plat(18, 20, 22).Plat(18, 25, 27)
        .Plat(15, 30, 33).Plat(12, 24, 28).Plat(9, 16, 20).Put('K', 17, 8)
        .Carve(42, 2, 42, 18, '#').Carve(42, 19, 42, 21, 'v')
        .Carve(52, 17, 56, 21, '#').Put('K', 54, 16)
        .Carve(63, 19, 63, 21).Put('E', 62, 21)
        .Put('k', 10, 21).Put('p', 24, 6).Put('i', 36, 10).Put('n', 46, 21).Put('w', 50, 8).Put('o', 32, 6)
        .Torches(14, 6, 38, 48, 60)
        .Rows();

    public static readonly string[] Neon4 = new Room(60, 20)
        .Carve(1, 2, 58, 17).Carve(0, 15, 0, 17).Put('W', 1, 17)
        .Put('S', 8, 17).Put('K', 16, 17)
        .Carve(22, 2, 22, 17, 'X').Put('B', 45, 17)
        .Plat(13, 28, 33).Plat(13, 48, 53)
        .Put('k', 12, 17)
        .Torches(10, 5, 18).Put('t', 30, 6).Put('t', 52, 6)
        .Rows();

    // ------------------------------------------------------------------ Drowned Discotheque

    public static readonly string[] Disco1 = new Room(80, 20)
        .Carve(1, 2, 78, 17)
        .Put('2', 4, 17).Put('S', 10, 17).Put('V', 15, 17)
        .Carve(40, 2, 40, 14, '#').Carve(40, 15, 40, 17, 'C')
        .Plat(14, 22, 26).Plat(11, 29, 33).Put('K', 31, 10)
        .Carve(50, 17, 53, 17, '^').Carve(62, 17, 65, 17, '^').Plat(14, 56, 59).Put('K', 57, 13)
        .Carve(79, 15, 79, 17).Put('E', 78, 17)
        .Put('h', 34, 17).Put('w', 26, 6).Put('p', 46, 8).Put('m', 70, 17).Put('i', 60, 6)
        .Torches(10, 8, 20, 36, 46, 68, 76)
        .Rows();

    public static readonly string[] Disco2 = new Room(80, 17)
        .Carve(1, 2, 78, 14).Carve(0, 12, 0, 14).Carve(79, 12, 79, 14)
        .Put('E', 78, 14).Put('W', 1, 14)
        .Put('S', 55, 14)
        .Carve(62, 9, 70, 14, '#').Carve(62, 12, 62, 14, 'C').Carve(63, 12, 68, 14).Put('K', 66, 14)
        .Carve(20, 2, 20, 14, 'X').Carve(45, 2, 45, 14, 'X').Put('B', 36, 14)
        .Put('K', 10, 14)
        .Put('g', 72, 14).Put('o', 52, 4).Put('h', 14, 14).Put('w', 8, 5)
        .Torches(9, 74, 58, 6).Torches(8, 40, 25)
        .Rows();

    public static readonly string[] Disco3 = new Room(60, 20)
        .Carve(1, 2, 58, 17).Carve(0, 15, 0, 17).Put('W', 1, 17)
        .Put('S', 7, 17).Put('K', 15, 17)
        .Carve(22, 2, 22, 17, 'X').Put('B', 44, 17)
        .Plat(13, 27, 32).Plat(13, 48, 53).Plat(9, 37, 42)
        .Put('w', 12, 8)
        .Torches(10, 4, 18).Put('t', 30, 6).Put('t', 52, 6)
        .Rows();

    // ------------------------------------------------------------------ Moonlit Ballroom

    public static readonly string[] Ball1 = new Room(70, 22)
        .Carve(1, 2, 68, 16)
        .Put('3', 4, 16).Put('S', 9, 16)
        .Carve(20, 18, 28, 20).Carve(22, 17, 25, 17, 'F').Put('K', 27, 20)          // prize under the floor
        .Carve(34, 16, 38, 16, '^').Plat(13, 35, 37)
        .Plat(13, 44, 48).Plat(10, 50, 54).Put('K', 52, 9)
        .Carve(69, 14, 69, 16).Put('E', 68, 16)
        .Put('n', 30, 16).Put('p', 40, 8).Put('m', 60, 16).Put('o', 56, 5)
        .Torches(10, 6, 18, 32, 46, 62)
        .Rows();

    public static readonly string[] Ball2 = new Room(70, 17)
        .Carve(1, 2, 68, 14).Carve(0, 12, 0, 14).Put('W', 1, 14)
        .Put('S', 24, 14)
        .Plat(11, 8, 12).Plat(8, 14, 18)
        .Carve(30, 2, 30, 14, 'X').Carve(60, 2, 60, 14, 'X').Put('B', 50, 14)
        .Carve(69, 12, 69, 14).Put('E', 68, 14).Put('K', 64, 14)
        .Put('n', 14, 14).Put('w', 10, 4).Put('i', 20, 6)
        .Torches(8, 5, 20, 36, 54, 65)
        .Rows();

    public static readonly string[] Ball3 = new Room(76, 17)
        .Carve(1, 2, 74, 14).Carve(0, 12, 0, 14).Put('W', 1, 14)
        .Put('S', 20, 14)
        .Carve(30, 2, 30, 14, 'X').Carve(64, 2, 64, 14, 'X').Put('B', 52, 14)
        .Plat(11, 38, 42).Plat(11, 54, 58)
        .Carve(75, 12, 75, 14).Put('E', 74, 14).Put('K', 70, 14)
        .Put('n', 12, 14).Put('p', 24, 6)
        .Torches(8, 6, 16, 26, 36, 48, 60, 70)
        .Rows();

    // ------------------------------------------------------------------ Colorless Citadel

    public static readonly string[] Cit1 = new Room(84, 22)
        .Carve(1, 2, 82, 19).Carve(0, 17, 0, 19).Put('W', 1, 19)
        .Put('S', 10, 19)
        .Carve(21, 2, 21, 16, '#').Carve(21, 17, 21, 19, 'v')
        .Carve(36, 15, 60, 19, '#')
        .Carve(61, 2, 61, 14, '#').Carve(61, 12, 61, 14, 'C').Carve(61, 15, 61, 19, '#')
        .Put('K', 45, 14)
        .Carve(70, 20, 73, 20, 'F').Carve(70, 21, 73, 21).Put('K', 73, 21)
        .Carve(83, 17, 83, 19).Put('E', 82, 19)
        .Put('n', 28, 19).Put('i', 50, 8).Put('w', 70, 10).Put('n', 78, 19).Put('m', 40, 14).Put('p', 66, 8)
        .Torches(12, 6, 16, 30, 70, 78).Torches(8, 42, 56)
        .Rows();

    public static readonly string[] Cit2 = new Room(70, 17)
        .Carve(1, 2, 68, 14).Carve(0, 12, 0, 14).Put('W', 1, 14)
        .Put('S', 24, 14)
        .Plat(11, 8, 12).Plat(8, 14, 18).Put('K', 16, 7)
        .Carve(30, 2, 30, 14, 'X').Carve(60, 2, 60, 14, 'X').Put('B', 50, 14)
        .Carve(69, 12, 69, 14).Put('E', 68, 14)
        .Put('n', 14, 14).Put('m', 20, 14).Put('o', 10, 4).Put('p', 26, 4)
        .Torches(8, 5, 20, 36, 54, 65)
        .Rows();

    public static readonly string[] Cit3 = new Room(60, 20)
        .Carve(1, 2, 58, 17).Carve(0, 15, 0, 17).Put('W', 1, 17)
        .Put('S', 6, 17)
        .Carve(14, 2, 14, 17, 'X').Put('B', 45, 17)
        .Plat(13, 20, 25).Plat(13, 34, 39).Plat(13, 48, 53).Plat(9, 27, 32).Plat(9, 41, 46)
        .Torches(8, 4, 10).Torches(5, 22, 37, 52)
        .Rows();
}
