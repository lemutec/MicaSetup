using System.IO;

namespace MicaSetup.Helper;

public static class FileWritableHelper
{
    public static bool CheckWritable(string fileName) => CheckWritable(fileName, FileShare.ReadWrite);

    internal static bool CheckWritable(string fileName, FileShare share)
    {
        if (!File.Exists(fileName))
        {
            return true;
        }

        try
        {
            using FileStream fileStream = new(fileName, FileMode.Open, FileAccess.Write, share);
            return fileStream.CanWrite;
        }
        catch
        {
            return false;
        }
    }
}
