using System.Drawing.Imaging;
using System.IO;
using System.Drawing;
using OpenTK.Windowing.Common.Input;

namespace NewOpenGLProject;

public static class IconMaker
{
    public static WindowIcon MakeIcon(string imgPath = "icon.png")
    {
        using var bmp = new Bitmap(imgPath);

        var data = new byte[bmp.Width * bmp.Height * 4];
        var i = 0;
        for (int y = 0; y < bmp.Height; y++)
        {
            for (int x = 0; x < bmp.Width; x++)
            {
                var color = bmp.GetPixel(x, y);
                data[i++] = color.R;
                data[i++] = color.G;
                data[i++] = color.B;
                data[i++] = color.A;
            }
        }

        var otkImage = new OpenTK.Windowing.Common.Input.Image(bmp.Width, bmp.Height, data);

        return new WindowIcon(otkImage);
    }
}