# Desktop Folder Tidier

A Windows Forms desktop application built with C# and .NET to scan, organize, search, analyze, and manage files.

## Features

- **Folder Selection:** Choose the folder you want to manage.
- **File Scanning:** Scan files in the selected folder and its subfolders.
- **Preview Organization:** Preview how files will be categorized.
- **File Organization:** Automatically organize files into category folders.
- **Duplicate Handling:** Rename or skip duplicate files.
- **Undo Organization:** Restore files to their original locations.
- **Date-Based Sorting:** Sort files into folders based on their dates.
- **File Search:** Search for files by name.
- **File Analysis:** View file statistics and sizes.
- **Advanced Filtering:** Filter files using size and date criteria.
- **Safe Deletion:** Send selected files to the Windows Recycle Bin.
- **Empty Folder Detection:** Identify empty folders.
- **Activity Logs:** Review application activity.
- **Settings:** Configure application preferences.

## Technologies Used

- C#
- .NET
- Windows Forms
- System.IO
- JSON

## Requirements

- Windows 10 or Windows 11 (64-bit)
- .NET SDK for building from source

## Running the Project

Clone the repository:

```bash
git clone https://github.com/Kunal34321/Desktop-Folder-Tidier-Smart-File-Organizer.git
```

Navigate into the project directory:

```bash
cd DesktopFolderTidierApp
```

Run the application:

```bash
dotnet run
```

## Building a Standalone Application

```bash
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The published application will be available in the `bin/Release` publish directory.

## Safety

- Test file operations using sample folders first.
- Review files before deleting them.
- Keep backups of important data.

## Version

**v1.0.0**

## Author

Developed as a C# Windows Forms project.