using System.Collections;
using QRCoder;

namespace OpenFolder.Core.Networking;

public sealed class QrModuleMatrix
{
    private readonly BitArray[] rows;

    private QrModuleMatrix(BitArray[] rows)
    {
        this.rows = rows;
        Size = rows.Length;
    }

    public int Size { get; }

    public bool this[int row, int column] => rows[row][column];

    public static QrModuleMatrix FromAddress(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);
        if (!address.IsAbsoluteUri ||
            !string.Equals(
                address.Scheme,
                Uri.UriSchemeHttp,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "QR addresses must be absolute HTTP URIs.",
                nameof(address));
        }

        using var generator = new QRCodeGenerator();
        using QRCodeData data = generator.CreateQrCode(
            address.AbsoluteUri,
            QRCodeGenerator.ECCLevel.M);

        var rows = new BitArray[data.ModuleMatrix.Count];
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = new BitArray(data.ModuleMatrix[i]);
        }

        return new QrModuleMatrix(rows);
    }
}
