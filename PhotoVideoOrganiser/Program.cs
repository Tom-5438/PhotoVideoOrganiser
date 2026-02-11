using Serilog;
using PhotoVideoOrganiser.Utilities;

namespace PhotoVideoOrganiser
{
    public class Program
    {
        /// <summary>
        /// Application that organises photos and videos into a year and month folder structure, files are also renamed to a day month year _ hour minute second format
        /// </summary>
        /// <param name="args">args[0] folder where the photos and videos are, args[1] destination directory, args[2] wether to use the file modified date if no other date is found</param>
        public static int Main(string[] args)
        {
            Console.WriteLine("Start Organize");
            bool _useModifiedDate = false;
            string _sourceDirectory = "";
            string _destinationDirectory = "";
            bool _isLoggerInitialized = false;

            /*
            #if DEBUG
            string[] test = { @"D:\Photos\", @"D:\Photos\sorted" };
            args = test;
            #endif
            */

            try
            {
                // Validate user input
                if (args.Length < 1)
                    Console.WriteLine("Provide source and destionation paths");
                else
                {
                    if (args.Length >= 1 && string.IsNullOrEmpty(args[0]))
                    {
                        Console.WriteLine("Provide a path to the source folder");
                        return ExitCodes.InvalidArguments;
                    }

                    if (!System.IO.Directory.Exists(args[0]))
                    {
                        Console.WriteLine("Source folder dose not exist");
                        return ExitCodes.InvalidArguments;
                    }

                    if (args.Length >= 2 && string.IsNullOrEmpty(args[1]))
                    {
                        Console.WriteLine("Provide a path to the destionation folder");
                        return ExitCodes.InvalidArguments;
                    }

                    if (!System.IO.Directory.Exists(args[1]))
                    {
                        Console.WriteLine("Destination folder dose not exist");
                        return ExitCodes.InvalidArguments;
                    }

                    if (args.Length >= 3 && !string.IsNullOrEmpty(args[2]) && !bool.TryParse(args[2], out _useModifiedDate))
                    {
                        Console.WriteLine("""
                            Failed to parse the 3rd input, must be either "true" or "false"
                            """);
                        return ExitCodes.InvalidArguments;
                    }

                    _sourceDirectory = Path.GetFullPath(args[0]);
                    _destinationDirectory = Path.GetFullPath(args[1]);

                    if(_sourceDirectory.Equals(_destinationDirectory, StringComparison.OrdinalIgnoreCase))
                    {
                        Console.WriteLine("Source and destination directories sould be seperate folders");
                        return ExitCodes.InvalidArguments;
                    }
                }

                // All file extensions that this program can process
                var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".jpg", ".jpeg", ".nef", ".CR2", ".mov", ".mp4", ".crm"
                };

                // Get files to process ignoring the destination directory unless it's the unknown or duplicates folders
                var files = System.IO.Directory.EnumerateFiles(_sourceDirectory, "*", SearchOption.AllDirectories)
                    .Where(f => allowed.Contains(Path.GetExtension(f))
                        && (!new FileInfo(f).FullName!.StartsWith(_destinationDirectory, StringComparison.OrdinalIgnoreCase)
                            || new FileInfo(f).DirectoryName!.Equals(Path.Combine(_destinationDirectory, OutputFolder.Unknown.ToString()), StringComparison.OrdinalIgnoreCase)
                            || new FileInfo(f).DirectoryName!.Equals(Path.Combine(_destinationDirectory, OutputFolder.Duplicates.ToString()), StringComparison.OrdinalIgnoreCase)));
                
                if (files.Any())
                {
                    // Logging for where each file went
                    // New log file is generated for each run
                    Log.Logger = new LoggerConfiguration()
                        .MinimumLevel.Information()
                        .WriteTo.File(
                            path: Path.Combine(_destinationDirectory,"logs",$"log-{DateTime.Now:yyyyMMdd-HHmmss}.txt"),
                            rollingInterval: RollingInterval.Infinite,
                            shared: false
                        )
                        .CreateLogger();

                    _isLoggerInitialized = true;
                    Log.Information("Start Organize");
                }
                else {
                    Console.WriteLine("No files found to organize");
                    return ExitCodes.NoFilesFound;
                }

                HashSet<byte[]> fileHash = new HashSet<byte[]>(new ByteArrayComparer()); // Stores duplicate file hashes
                HashSet<string> fileNameHash = new HashSet<string>(); // Stores file names that have been hashed to avoid hashing the same file multiple times if there are multiple duplicates of the same file
                foreach (var fileStr in files)
                {
                    var file = new FileInfo(fileStr);
                    DateTime? takenDate = UtilityFunctions.GetMetadataDate(file.FullName, _useModifiedDate);
                    
                    if (takenDate == null)
                    {
                        // If date not found, put in unknown folder
                        UtilityFunctions.MoveFile(file, file.Name, _destinationDirectory, OutputFolder.Unknown);

                        Console.WriteLine($"No date found for: {file.Name} moved to unknown folder");
                        Log.Information($"No date found for: {file.Name} moved to unknown folder");
                    }
                    else
                    {
                        string outputPath = Path.Combine(_destinationDirectory, takenDate.Value.ToString("yyyy"), takenDate.Value.ToString("MM"));
                        if (!System.IO.Directory.Exists(outputPath))
                            System.IO.Directory.CreateDirectory(outputPath);

                        string fileName = $@"IMG_{takenDate.Value.ToString("ddMMyyyy_HHmmss")}{file.Extension}";
                        string fullFileName = Path.Combine(outputPath, fileName);

                        if (File.Exists(fullFileName))
                        {
                            //check if the file has already been hashed, if not hash it and add it to the hashset
                            if(!fileNameHash.Contains(fileName))
                            {
                                fileHash.Add(UtilityFunctions.GetFileHash(fullFileName));
                                fileNameHash.Add(fileName);
                            }

                            if(!fileHash.Add(UtilityFunctions.GetFileHash(file.FullName)))
                            {
                                UtilityFunctions.MoveFile(file, file.Name, _destinationDirectory, OutputFolder.Duplicates);

                                Console.WriteLine($@"File already exists in destination folder, new file: {file.FullName}, existing file: {fullFileName}. Moved to duplicates folder.");
                                Log.Information($@"File already exists in destination folder, new file: {file.FullName}, existing file: {fullFileName}. Moved to duplicates folder.");
                                continue;
                            }
                        }

                        UtilityFunctions.MoveFile(file, fileName, outputPath, OutputFolder.Destination);

                        Console.WriteLine($@"Moved file {file.FullName} to {fullFileName}");
                        Log.Information($@"Moved file {file.FullName} to {fullFileName}");

                    }
                }

                // Get remaining files and put them in unknown i.e. file extensions that cannot be processed yet
                // ignore the destination folder if it is a sub-directory of the source folder
                files = System.IO.Directory.EnumerateFiles(_sourceDirectory, "*", SearchOption.AllDirectories)
                    .Where(f => !f.StartsWith(_destinationDirectory, StringComparison.OrdinalIgnoreCase));

                foreach (var fileStr in files)
                {
                    var file = new FileInfo(fileStr);
                    UtilityFunctions.MoveFile(file, file.Name, _destinationDirectory, OutputFolder.Unknown);

                    Console.WriteLine($"Moved file to unknown folder: {file.Name}");
                    Log.Information($"Moved file to unknown folder: {file.Name}");
                }
            }
            catch(Exception ex) {
                Console.WriteLine($"Error occoured: {ex.Message}, check most recent log file for more information");
                Log.Error(ex.ToString());
            }

            if(_isLoggerInitialized)
            {
                Log.Information("End Organize");
                Log.CloseAndFlush();
            }

            Console.WriteLine("End Organize");

            return ExitCodes.Success;
        }
    }
}
