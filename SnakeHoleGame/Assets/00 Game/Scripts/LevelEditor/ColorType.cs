namespace ArrowsPuzzle
{
    /// <summary>
    /// Color type enum for snake/hole colors
    /// Must match the order in GameData.ColorData list
    /// </summary>
    public enum ColorType
    {
        Red = 0,
        Green = 1,
        Blue = 2,
        Yellow = 3,
        Orange = 4,
        Purple = 5,
        Pink = 6,
        Cyan = 7,
        // Add more as needed
    }

    /// <summary>
    /// Direction enum for snake facing direction
    /// </summary>
    public enum SnakeDirection
    {
        Left = 0,
        Right = 1,
        Top = 2,
        Bottom = 3
    }
}

