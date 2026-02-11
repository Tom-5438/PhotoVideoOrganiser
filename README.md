# PhotoVideoOrganiser

PhotoVideoOrganiser is a small command-line utility that organizes photos and videos into a year/month folder structure and renames files to a timestamp format. It extracts capture dates from file metadata when available; optionally, it can fall back to the file modified date. Files without a usable date are moved to an `Unknown` folder, and duplicates are moved to a `Duplicates` folder.

## Features

- Organizes supported image and video files into `YYYY/MM` folders.
- Renames files to `IMG_ddMMyyyy_HHmmss` using the captured/taken date and time.
- Falls back to the file modified date when requested.
- Moves files without a date to an `Unknown` folder.
- Moves duplicate files to a `Duplicates` folder.
- Writes a run-specific log file to the `logs` folder in the destination directory.
- Supported file extensions: `.jpg`, `.jpeg`, `.nef`, `.CR2`, `.mov`, `.mp4`, `.crm`.

## Usage

The application accepts up to three command-line arguments:

1. `sourceDirectory` (required) — path to the folder that contains files to organize.
2. `destinationDirectory` (required) — path to the folder where organized files will be placed.
3. `useModifiedDate` (optional) — `true` or `false`. When `true`, the app will use the file modified date if no metadata capture date is found.

### Notes

- The program will create the destination subfolders as needed: `YYYY\MM`, and special folders `Unknown` and `Duplicates` inside the destination root.
- A log file for the run is written to `<destination>/logs/log-YYYYMMDD-HHMMSS.txt`.

## Examples

1. To Organize photos from `D:\Photos` into `D:\Photos\sorted`, using metadata dates when available and not falling back to modified date:


   C:\> PhotoVideoOrganiser.exe "D:\Photos" "D:\Photos\sorted"


2. Same but allow using file modified date if metadata is missing:


   C:\> PhotoVideoOrganiser.exe "D:\Photos" "D:\Photos\sorted" true


## Behaviour Summary

- Files with a valid capture date are moved to `<destination>\YYYY\MM` and renamed to `IMG_ddMMyyyy_HHmmss.ext`.
- If a file with the same name/content already exists, the new file is moved to `<destination>\Duplicates`.
- Files that cannot be processed (unsupported extensions or no date when not using modified date) are moved to `<destination>\Unknown`.

## Troubleshooting

- Ensure both source and destination paths exist and are accessible.
- Check the generated log file in the `<destination>/logs` folder for detailed per-file actions and any exceptions.
