public static class GameState
{
    public static int MiniGameResult { get; set; } // 1 for win, -1 for lose
    public static string WinStoryFileName { get; set; }
    public static string LoseStoryFileName { get; set; }

    static GameState()
    {
        MiniGameResult = 0;
        WinStoryFileName = null;
        LoseStoryFileName = null;
    }
}