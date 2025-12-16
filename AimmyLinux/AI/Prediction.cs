using System.Drawing;

namespace AimmyLinux.AI;

public class Prediction
{
    public float Confidence { get; set; }
    public float CenterX { get; set; }
    public float CenterY { get; set; }
    public RectangleF Rectangle { get; set; }
    public RectangleF TranslatedRectangle { get; set; }

    public bool IsIntersectingCenter(float imageSize = 640f)
    {
        float centerX = imageSize / 2.0f;
        float centerY = imageSize / 2.0f;

        return Rectangle.Left <= centerX && Rectangle.Right >= centerX &&
               Rectangle.Top <= centerY && Rectangle.Bottom >= centerY;
    }
}
