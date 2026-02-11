using MetadataExtractor;
using MetadataExtractor.Formats.Exif;
using MetadataExtractor.Formats.FileSystem;
using MetadataExtractor.Formats.QuickTime;
using Serilog;
using System.Security.Cryptography;

namespace PhotoVideoOrganiser.Utilities;

public class UtilityFunctions
{
    /// <summary>
    /// Read date time from the files metadata "Date Taken" (Picture) or "Media Created" (Video)
    /// Flag useModifiedDate if date is not found from above then use this value "Date Modified"
    /// </summary>
    /// <param name="path">Path to file</param>
    /// <param name="useModifiedDate">Wether to use the "Date Modified" value from the file</param>
    /// <returns>The date time found in the file metadata</returns>
    public static DateTime? GetMetadataDate(string path, bool useModifiedDate)
    {
        DateTime dateTime = default;
        bool? gotDate = false;
        IEnumerable<MetadataExtractor.Directory>? directories = null;

        try
        {
            try
            {
                directories = ImageMetadataReader.ReadMetadata(path);
            }
            catch (Exception)
            {
                Console.WriteLine(Path.GetExtension(path));
                // Liblary cannot auto detect the file type using the hex headder, so use file extension instead. (So far only observed this for mov)
                if (Path.GetExtension(path).Equals(".mov", StringComparison.OrdinalIgnoreCase))
                    directories = QuickTimeMetadataReader.ReadMetadata(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));
                else
                    throw;
            }

            /*
            // Displays the tags of a file. Leaving here for deciding which tag to use for new files
            foreach (var directory in directories)
                foreach (var tag in directory.Tags)
                    Console.WriteLine($"{directory.Name} - {tag.Name} = {tag.Description}");
            */

            // Parse the DateTime from the exif metadata first, if not then use QuickTime metadata
            if (directories != null)
            {
                gotDate = directories.OfType<ExifSubIfdDirectory>()
                    .FirstOrDefault(i => !string.IsNullOrEmpty(i.GetDescription(ExifDirectoryBase.TagDateTimeOriginal)))
                    ?.TryGetDateTime(ExifDirectoryBase.TagDateTimeOriginal, out dateTime);

                if (gotDate != true)
                {
                    gotDate = directories.OfType<QuickTimeMovieHeaderDirectory>()
                        .FirstOrDefault(i => !string.IsNullOrEmpty(i.GetDescription(QuickTimeMovieHeaderDirectory.TagCreated)))
                        ?.TryGetDateTime(QuickTimeMovieHeaderDirectory.TagCreated, out dateTime);
                }

                if (gotDate != true && useModifiedDate) // Fallback on the file modified date is the user requests so
                {
                    gotDate = directories.OfType<FileMetadataDirectory>().FirstOrDefault()?.TryGetDateTime(FileMetadataDirectory.TagFileModifiedDate, out dateTime);
                }
            }

            //Console.WriteLine($"Date = {dateTime} - File = {new FileInfo(path).Name}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($@"Error for file: {new FileInfo(path).Name} - {ex.Message}");
            Log.Error($@"Error for file: {new FileInfo(path).Name} - {ex.Message}");
        }

        return gotDate == true ? dateTime : null;
    }

    /// <summary>
    /// Moves file to the specified folder
    /// </summary>
    /// <param name="file">The file to move</param>
    /// <param name="newFileName">Renames the file to this</param>
    /// <param name="destinationPath">The destination directory</param>
    /// <param name="outFolder">Which folder to put the file into</param>
    public static void MoveFile(FileInfo file, string newFileName, string destinationPath, OutputFolder outFolder)
    {
        if (outFolder.Equals(OutputFolder.Unknown) || outFolder.Equals(OutputFolder.Duplicates))
            destinationPath = Path.Combine(destinationPath, outFolder.ToString());

        if (!System.IO.Directory.Exists(destinationPath))
            System.IO.Directory.CreateDirectory(destinationPath);

        string newFilePath = Path.Combine(destinationPath, newFileName);

        // Check if the source and destination are the same.
        // e.g. If the user sets the source to the unknown folder from a previous run and the destination folder remained the same
        if (!file.FullName.Equals(newFilePath, StringComparison.OrdinalIgnoreCase))
        {
            int counter = 1;
            while (File.Exists(newFilePath))
            {
                newFilePath = Path.Combine(
                    destinationPath,
                    $"{Path.GetFileNameWithoutExtension(newFileName)}_{counter}{file.Extension}");

                counter++;
            }

            File.Move(file.FullName, newFilePath);
        }
    }

    /// <summary>
    /// Get the hash of a file
    /// </summary>
    /// <param name="path">The file path</param>
    /// <returns>The hash</returns>
    public static byte[] GetFileHash(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        using var stream = File.OpenRead(path);
        using var sha256 = SHA256.Create();
        return sha256.ComputeHash(stream);
    }
}

