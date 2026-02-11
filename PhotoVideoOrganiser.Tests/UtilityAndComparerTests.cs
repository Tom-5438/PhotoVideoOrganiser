using System.Reflection;
using System.Security.Cryptography;
using Xunit;
using Xunit.Sdk;
using PhotoVideoOrganiser.Utilities;
using Microsoft.VisualStudio.TestPlatform.TestHost;

namespace PhotoVideoOrganiser.Tests.UnitTests;

public class UtilityAndComparerTests
{
    private string TempDir = Path.Combine(Path.GetTempPath(), "PhotoVideoOrganiser.Tests");
    private string PhotoOnePath => GetTestDataPath("Photo_1.JPG");
    private string PhotoOneDuplicatePath => GetTestDataPath("Photo_1_Duplicate.JPG");
    private string PhotoTwoPath => GetTestDataPath("Photo_2.JPG");
    private string PhotoThreeNoExifPath => GetTestDataPath("Photo_3_NoExif.JPG");
    private string GetTestDataPath(string fileName)
    {
        return Path.Combine(AppContext.BaseDirectory, "Data", fileName);
    }

    public UtilityAndComparerTests()
    {
        // Ensure temp directory is clean before each test
        if (Directory.Exists(TempDir))
            Directory.Delete(TempDir, recursive: true);

        Directory.CreateDirectory(TempDir);
    }

    [Fact]
    public void MoveFile_ToUnknownAndDuplicatesFolder()
    {
        try
        {
            File.Copy(PhotoOnePath, Path.Combine(TempDir, "Photo_1.JPG"));

            var srcFile = Path.Combine(TempDir, "Photo_1.JPG");
            var fileInfo = new FileInfo(srcFile);

            UtilityFunctions.MoveFile(fileInfo, fileInfo.Name, TempDir, OutputFolder.Unknown);

            var expectedPath = Path.Combine(TempDir, "Unknown", fileInfo.Name);
            Assert.True(File.Exists(expectedPath), $"Expected file at {expectedPath}");
            Assert.False(File.Exists(srcFile), "Source file should have been moved to Unknown.");

            UtilityFunctions.MoveFile(new FileInfo(expectedPath), fileInfo.Name, TempDir, OutputFolder.Duplicates);

            expectedPath = Path.Combine(TempDir, "Duplicates", fileInfo.Name);
            Assert.True(File.Exists(expectedPath), $"Expected file at {expectedPath}");
            Assert.False(File.Exists(srcFile), "Source file should have been moved to Duplicates.");

        }
        finally
        {
            Directory.Delete(TempDir, recursive: true);
        }
    }

    [Fact]
    public void MoveFile_Renames_WhenDestinationFileExists()
    {
        var srcDir = Path.Combine(TempDir, "src");
        var destDir = Path.Combine(TempDir, "dest");
        Directory.CreateDirectory(srcDir);
        Directory.CreateDirectory(destDir);

        try
        {
            File.Copy(PhotoOnePath, Path.Combine(srcDir, "IMG_20260101_135022.JPG"));

            // Create existing file at destination with same name to force renaming
            File.Copy(PhotoOnePath, Path.Combine(destDir, "IMG_20260101_135022.JPG"));

            // Also create a file that would collide with _1 to ensure counter increments correctly
            File.Copy(PhotoOnePath, Path.Combine(destDir, "IMG_20260101_135022_1.JPG"));

            // Move file from src to dest, expecting it to be renamed to avoid collision
            var fileInfo = new FileInfo(Path.Combine(srcDir, "IMG_20260101_135022.JPG"));
            UtilityFunctions.MoveFile(fileInfo, fileInfo.Name, destDir, OutputFolder.Destination);

            // Expect moved file to be dup_2.jpg because dup.jpg and dup_1.jpg existed
            var expected = Path.Combine(destDir, "IMG_20260101_135022_2.JPG");
            Assert.True(File.Exists(expected), $"Expected moved file with name: {expected}");
            Assert.False(File.Exists(fileInfo.FullName), "Source file should have been moved.");
        }
        finally
        {
            Directory.Delete(TempDir, recursive: true);
        }
    }

    [Fact]
    public void GetMetadataDate_Exif_ReturnsDate()
    {
        try
        {
            var result = UtilityFunctions.GetMetadataDate(PhotoOnePath, false);
            Assert.True(result is not null, "Date not found in metadata");
        }
        finally
        {
            Directory.Delete(TempDir, recursive: true);
        }
    }

    [Fact]
    public void GetMetadataDate_NoExif_ReturnsNull()
    {
        try
        {
            var result = UtilityFunctions.GetMetadataDate(PhotoThreeNoExifPath, false);
            Assert.True(result is null, "Date was found in metadata");
        }
        finally
        {
            Directory.Delete(TempDir, recursive: true);
        }
    }

    [Fact]
    public void ByteArrayComparer_BehavesAsExpected()
    {
        HashSet<byte[]> set = new HashSet<byte[]>(new ByteArrayComparer());

        byte[] a = UtilityFunctions.GetFileHash(PhotoOnePath);
        byte[] b = UtilityFunctions.GetFileHash(PhotoOneDuplicatePath);
        byte[] c = UtilityFunctions.GetFileHash(PhotoTwoPath);
        
        set.Add(a);
        Assert.False(set.Add(b), "Duplicate check failed for Photo_1_Duplicate");
        Assert.True(set.Add(c), "Duplicate check failed for Photo_2");
    }

    [Fact]
    public void Main_BehavesAsExpected()
    {
        var photosDir = Path.Combine(TempDir, "photos");
        var destDir = Path.Combine(TempDir, "sorted");
        Directory.CreateDirectory(photosDir);
        Directory.CreateDirectory(destDir);

        try
        {
            var photoOneCopyPath = Path.Combine(photosDir, "Photo_1.JPG");
            var photoOneDuplicateCopyPath = Path.Combine(photosDir, "Photo_1_Duplicate.JPG");
            var photoTwoCopyPath = Path.Combine(photosDir, "Photo_2.JPG");

            File.Copy(PhotoOnePath, photoOneCopyPath);
            File.Copy(PhotoOneDuplicatePath, photoOneDuplicateCopyPath);
            File.Copy(PhotoTwoPath, photoTwoCopyPath);

            var result = PhotoVideoOrganiser.Program.Main(new string[] { photosDir, destDir });
            Assert.True(result.Equals(ExitCodes.Success), "Program failed to process files");

            var photoOneExpected = Path.Combine(destDir, "2026", "02", "IMG_09022026_180815.JPG");
            var photoTwoExpected = Path.Combine(destDir, "2026", "02", "IMG_09022026_180815_1.JPG");
            var photoOneDuplicateExpected = Path.Combine(destDir, "Duplicates", "Photo_1_Duplicate.JPG");

            Assert.True(File.Exists(photoOneExpected), $"Expected moved file with name: {photoOneExpected}");
            Assert.False(File.Exists(photoOneCopyPath), "Source file should have been moved.");

            Assert.True(File.Exists(photoTwoExpected), $"Expected moved file with name: {photoTwoExpected}");
            Assert.False(File.Exists(photoOneDuplicateCopyPath), "Source file should have been moved.");

            Assert.True(File.Exists(photoOneDuplicateExpected), $"Expected moved file with name: {photoOneDuplicateExpected}");
            Assert.False(File.Exists(photoTwoCopyPath), "Source file should have been moved.");
        }
        finally
        {
            Directory.Delete(TempDir, recursive: true);
        }
    }
}