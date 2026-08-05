using System.Windows;
using System.Windows.Media;
using OpenFolder.Core.Networking;

namespace OpenFolder.App.Presentation;

public static class QrCodeImageFactory
{
    private const double ModuleSize = 8;

    public static ImageSource Create(QrModuleMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);

        double side = matrix.Size * ModuleSize;
        var darkModules = new GeometryGroup();
        for (int row = 0; row < matrix.Size; row++)
        {
            for (int column = 0; column < matrix.Size; column++)
            {
                if (matrix[row, column])
                {
                    darkModules.Children.Add(new RectangleGeometry(
                        new Rect(
                            column * ModuleSize,
                            row * ModuleSize,
                            ModuleSize,
                            ModuleSize)));
                }
            }
        }

        var drawing = new DrawingGroup();
        drawing.Children.Add(new GeometryDrawing(
            Brushes.White,
            pen: null,
            new RectangleGeometry(new Rect(0, 0, side, side))));
        drawing.Children.Add(new GeometryDrawing(
            Brushes.Black,
            pen: null,
            darkModules));

        var image = new DrawingImage(drawing);
        image.Freeze();
        return image;
    }
}
