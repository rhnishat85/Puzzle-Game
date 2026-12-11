// All levels are drawn as text maps. Edit these or add your own!
//
//  #  stone wall            .  floor               (space) nothing
//  R  rock (blocks player and crates)
//  P  player start          G  exit arch (finish)  C  coin
//  B  crate (pushable)      _  floor switch        D  iron gate (opens when EVERY switch has a crate)
//  K  key                   L  wooden locked door (uses one key)
//  H  guard moving left/right      V  guard moving up/down
//  h  fast guard left/right        v  fast guard up/down
//  S  spike trap (goes up and down on a timer)
//  O  portal (portals are linked in pairs, in reading order: 1st with 2nd, 3rd with 4th...)

public class LevelInfo
{
    public readonly string name;
    public readonly string hint;
    public readonly string[] map;

    public LevelInfo(string name, string hint, params string[] map)
    {
        this.name = name;
        this.hint = hint;
        this.map = map;
    }
}

public static class LevelData
{
    public static readonly LevelInfo[] Levels =
    {
        new LevelInfo(
            "First Push",
            "Push the crate onto the red switch to open the iron gate.",
            "###########",
            "#P....#..R#",
            "#..B..D.G.#",
            "#.....#...#",
            "#R.._.#.C.#",
            "###########"),

        new LevelInfo(
            "Rocky Road",
            "Two switches, two crates. Rocks can't be moved, so plan your pushes!",
            "#############",
            "#P...R.....C#",
            "#..B....R...#",
            "#.R...R..B..#",
            "#..._...R...#",
            "#.R......_..#",
            "###########D#",
            "         #.G#",
            "         ####"),

        new LevelInfo(
            "Mind the Guards",
            "Grab the key to open the wooden door. Don't touch the red guards!",
            "#############",
            "#P..#.....C.#",
            "#...#.H.....#",
            "#.K.L.......#",
            "#...#.....V.#",
            "#...#.H...G.#",
            "#############"),

        new LevelInfo(
            "Spike Wall",
            "Every switch needs a crate. Then time your run past the spikes!",
            "##############",
            "#P....#..S...#",
            "#.B...#..S...#",
            "#...B.D..S...#",
            "#._..._#.S.C.#",
            "#......#.S.G.#",
            "##############"),

        new LevelInfo(
            "Portal Jump",
            "Step into the glowing portal to warp. Get the key, then solve the crate puzzle.",
            "###############",
            "#P...#O......K#",
            "#..C.#..H.....#",
            "#..O.#........#",
            "######L########",
            "#.......#.....#",
            "#.B...#.D..G..#",
            "#.._..#.#..C..#",
            "###############"),

        new LevelInfo(
            "The Final Gate",
            "Use everything you have learned. Two crates, a guard and a wall of spikes. Good luck!",
            "#################",
            "#P.#.......S.#..#",
            "#..#.B.....S.#..#",
            "#K.L....V..S.D.G#",
            "#..#...B...S.#..#",
            "#C.#._.....S_#..#",
            "#################"),
    };
}
