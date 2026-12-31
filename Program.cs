using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;

namespace DesktopFolderTidierApp
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public sealed class MainForm : Form
    {
        // Safety: all file operations remain restricted to Desktop\test.
        private string selectedFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "test");

        private readonly string appDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DesktopFolderTidier");

        private string HistoryFilePath => Path.Combine(appDataFolder, "move-history.json");
        private string LogFilePath => Path.Combine(appDataFolder, "logs", "app-log.txt");
        private string SettingsFilePath => Path.Combine(appDataFolder, "settings.json");

        private readonly Dictionary<string, string> moveHistory =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private string duplicateHandling = "Rename duplicate files";
        private bool loggingEnabled = true;

        private readonly Color pageColor = Color.FromArgb(244, 247, 251);
        private readonly Color sidebarColor = Color.FromArgb(24, 35, 54);
        private readonly Color accentColor = Color.FromArgb(48, 110, 232);

        private readonly Label totalFilesLabel = new Label();
        private readonly Label statusLabel = new Label();
        private readonly Label folderPathLabel = new Label();
        private readonly ListView fileList = new ListView();

        private sealed class AppSettings
        {
            public string DuplicateHandling { get; set; } = "Rename duplicate files";
            public bool LoggingEnabled { get; set; } = true;
            public string SelectedFolder { get; set; } = "";
        }

        public MainForm()
        {
            Text = "Desktop Folder Tidier";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1000, 680);
            Size = new Size(1200, 780);
            BackColor = pageColor;
            Font = new Font("Segoe UI", 10F);
            AutoScaleMode = AutoScaleMode.Dpi;

            LoadSettings();
            LoadMoveHistory();
            BuildInterface();
            Log("Application started.");
        }

        private void BuildInterface()
        {
            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                BackColor = pageColor
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            Controls.Add(root);

            root.Controls.Add(BuildSidebar(), 0, 0);
            root.Controls.Add(BuildContent(), 1, 0);

            statusLabel.Text = "Ready";
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.Padding = new Padding(12, 0, 0, 0);
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.BackColor = Color.FromArgb(232, 237, 244);
            statusLabel.ForeColor = Color.FromArgb(70, 82, 100);
            root.Controls.Add(statusLabel, 0, 1);
            root.SetColumnSpan(statusLabel, 2);
        }

        private Panel BuildSidebar()
        {
            Panel sidebar = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = sidebarColor,
                Padding = new Padding(16, 26, 16, 18),
                Margin = Padding.Empty
            };

            Label logo = new Label
            {
                Text = "FOLDER TIDIER",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 15F, FontStyle.Bold),
                Location = new Point(4, 8),
                Size = new Size(195, 42)
            };
            sidebar.Controls.Add(logo);

            Panel navigationPanel = new Panel
            {
                Location = new Point(0, 62),
                Size = new Size(203, Math.Max(100, sidebar.ClientSize.Height - 62)),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoScroll = true,
                BackColor = sidebarColor
            };
            sidebar.Controls.Add(navigationPanel);

            string[] items =
            {
                "Dashboard", "Scan Files", "Preview Organization",
                "Organize Files", "Undo Organization", "Date-Based Sorting", "Search Files",
                "File Analysis", "Advanced Filtering", "Delete Files",
                "Empty Folder Detection", "Activity Logs", "Settings"
            };

            int y = 0;
            foreach (string item in items)
            {
                Button button = new Button
                {
                    Text = item,
                    Location = new Point(0, y),
                    Size = new Size(200, 43),
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.FromArgb(229, 235, 244),
                    BackColor = sidebarColor,
                    Font = new Font("Segoe UI", 9.5F),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding = new Padding(12, 0, 0, 0),
                    Cursor = Cursors.Hand
                };

                button.FlatAppearance.BorderSize = 0;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(42, 57, 81);

                switch (item)
                {
                    case "Dashboard":
                        button.BackColor = Color.FromArgb(42, 57, 81);
                        break;
                    case "Scan Files":
                        button.Click += (s, e) => ScanFiles();
                        break;
                    case "Preview Organization":
                        button.Click += (s, e) => PreviewOrganization();
                        break;
                    case "Organize Files":
                        button.Click += (s, e) => OrganizeFiles();
                        break;
                    case "Undo Organization":
                        button.Click += (s, e) => UndoOrganization();
                        break;
                    case "Date-Based Sorting":
                        button.Click += (s, e) => SortFilesByDate();
                        break;
                    case "Search Files":
                        button.Click += (s, e) => SearchFiles();
                        break;
                    case "File Analysis":
                        button.Click += (s, e) => AnalyzeFiles();
                        break;
                    case "Advanced Filtering":
                        button.Click += (s, e) => AdvancedFileFiltering();
                        break;
                    case "Delete Files":
                        button.Click += (s, e) => DeleteSelectedFiles();
                        break;
                    case "Empty Folder Detection":
                        button.Click += (s, e) => DetectEmptyFolders();
                        break;
                    case "Activity Logs":
                        button.Click += (s, e) => OpenLogFile();
                        break;
                    case "Settings":
                        button.Click += (s, e) => OpenSettings();
                        break;
                }

                navigationPanel.Controls.Add(button);
                y += 49;
            }

            return sidebar;
        }

        private Panel BuildContent()
        {
            Panel content = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = pageColor,
                Padding = new Padding(30),
                Margin = Padding.Empty
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                BackColor = pageColor,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 116F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 66F));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            content.Controls.Add(layout);

            Panel header = new Panel { Dock = DockStyle.Fill, BackColor = pageColor };
            Label heading = new Label
            {
                Text = "Dashboard",
                Font = new Font("Segoe UI", 25F, FontStyle.Bold),
                ForeColor = Color.FromArgb(28, 39, 58),
                Location = new Point(0, 0),
                AutoSize = true
            };
            Label subtitle = new Label
            {
                Text = "Manage and organize your files easily.",
                Font = new Font("Segoe UI", 10.5F),
                ForeColor = Color.FromArgb(112, 123, 140),
                Location = new Point(3, 45),
                AutoSize = true
            };
            header.Controls.Add(heading);
            header.Controls.Add(subtitle);
            folderPathLabel.Text = $"Target folder: {selectedFolder}";
            folderPathLabel.Font = new Font("Segoe UI", 9F);
            folderPathLabel.ForeColor = Color.FromArgb(90, 105, 125);
            folderPathLabel.Location = new Point(3, 70);
            folderPathLabel.AutoSize = true;

header.Controls.Add(folderPathLabel);
            layout.Controls.Add(header, 0, 0);

            Panel statsCard = new Panel
            {
                Dock = DockStyle.Left,
                Width = 285,
                BackColor = Color.White,
                Padding = new Padding(20),
                Margin = new Padding(0, 0, 0, 0)
            };
            Label statsTitle = new Label
            {
                Text = "FILES IN SELECTED FOLDER",
                Dock = DockStyle.Top,
                Height = 25,
                ForeColor = Color.FromArgb(112, 123, 140),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            totalFilesLabel.Text = "0";
            totalFilesLabel.Dock = DockStyle.Fill;
            totalFilesLabel.ForeColor = accentColor;
            totalFilesLabel.Font = new Font("Segoe UI", 27F, FontStyle.Bold);
            statsCard.Controls.Add(totalFilesLabel);
            statsCard.Controls.Add(statsTitle);
            layout.Controls.Add(statsCard, 0, 1);

            FlowLayoutPanel actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 13, 0, 5),
                BackColor = pageColor
            };

            Button scanButton = CreateButton("Scan Files", accentColor);
            scanButton.Click += (s, e) => ScanFiles();
            Button previewButton = CreateButton("Preview", Color.FromArgb(92, 105, 124));
            previewButton.Click += (s, e) => PreviewOrganization();
            Button organizeButton = CreateButton("Organize Files", Color.FromArgb(22, 163, 74));
            organizeButton.Click += (s, e) => OrganizeFiles();
            Button undoButton = CreateButton("Undo", Color.FromArgb(180, 83, 9));
            undoButton.Click += (s, e) => UndoOrganization();
            Button refreshButton = CreateButton("Refresh", Color.FromArgb(100, 116, 139));
            refreshButton.Click += (s, e) => ScanFiles();

            actions.Controls.Add(scanButton);
            actions.Controls.Add(previewButton);
            actions.Controls.Add(organizeButton);
            actions.Controls.Add(undoButton);
            actions.Controls.Add(refreshButton);

            layout.Controls.Add(actions, 0, 2);

            Label filesHeading = new Label
            {
                Text = "Files in selected folder",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(28, 39, 58),
                TextAlign = ContentAlignment.MiddleLeft
            };
            layout.Controls.Add(filesHeading, 0, 3);

            fileList.Dock = DockStyle.Fill;
            fileList.View = View.Details;
            fileList.FullRowSelect = true;
            fileList.MultiSelect = true;
            fileList.GridLines = true;
            fileList.HideSelection = false;
            fileList.BorderStyle = BorderStyle.FixedSingle;
            fileList.BackColor = Color.White;
            fileList.Font = new Font("Segoe UI", 9.5F);
            fileList.Columns.Add("File name", 380);
            fileList.Columns.Add("Extension", 120);
            fileList.Columns.Add("Size", 130);
            fileList.Columns.Add("Category", 160);
            layout.Controls.Add(fileList, 0, 4);

            return content;
        }

        private Button CreateButton(string text, Color color)
        {
            Button button = new Button
            {
                Text = text,
                Size = new Size(145, 40),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 10, 0)
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private void ScanFiles()
        {
            fileList.Items.Clear();

            if (!Directory.Exists(selectedFolder))
            {
                totalFilesLabel.Text = "0";
                statusLabel.Text = "Test folder not found.";
                MessageBox.Show($"The test folder was not found:\n{selectedFolder}",
                    "Folder Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Log($"Scan failed: test folder not found at '{selectedFolder}'.");
                return;
            }

            try
            {
                string[] files = Directory.GetFiles(
    selectedFolder,
    "*",
    System.IO.SearchOption.AllDirectories);
                foreach (string file in files)
                {
                    FileInfo info = new FileInfo(file);
                    ListViewItem item = new ListViewItem(info.Name);
                    item.SubItems.Add(string.IsNullOrEmpty(info.Extension) ? "(none)" : info.Extension);
                    item.SubItems.Add(FormatFileSize(info.Length));
                    item.SubItems.Add(GetCategory(info.Extension));
                    item.Tag = file;
                    fileList.Items.Add(item);
                }

                if (files.Length == 0)
                {
                    ListViewItem emptyItem = new ListViewItem( $"No files found in {selectedFolder}. Add files and click Refresh.");
                    emptyItem.ForeColor = Color.Gray;
                    fileList.Items.Add(emptyItem);
                }

                totalFilesLabel.Text = files.Length.ToString();
                statusLabel.Text = $"Scan completed. {files.Length} file(s) found.";
                Log($"Scan completed. {files.Length} file(s) found in '{selectedFolder}'.");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                statusLabel.Text = "Could not scan the test folder.";
                Log($"Scan error: {ex.Message}");
                MessageBox.Show(ex.Message, "Scan Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PreviewOrganization()
        {
            if (!Directory.Exists(selectedFolder))
            {
                MessageBox.Show("The Desktop\\test folder was not found.",
                    "Folder Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
string[] files = Directory.GetFiles(
    selectedFolder,
    "*",
    System.IO.SearchOption.AllDirectories);
            
            if (files.Length == 0)
            {
                MessageBox.Show("There are no files in Desktop\\test to organize.",
                    "Preview", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            StringBuilder preview = new StringBuilder();
            foreach (string file in files)
                preview.AppendLine($"{Path.GetFileName(file)}  ->  {GetCategory(Path.GetExtension(file))}");

            MessageBox.Show(preview.ToString(), "Organization Preview",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            Log($"Organization preview created for {files.Length} file(s).");
        }

        private void OrganizeFiles()
        {
            if (!Directory.Exists(selectedFolder))
            {
                MessageBox.Show("The Desktop\\test folder was not found.",
                    "Folder Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string[] files = Directory.GetFiles(
    selectedFolder,
    "*",
    System.IO.SearchOption.AllDirectories);
            if (files.Length == 0)
            {
                MessageBox.Show("There are no files to organize.",
                    "Nothing to Organize", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult confirmation = MessageBox.Show(
                $"Organize {files.Length} file(s) inside Desktop\\test?\n\n" +
                "Files will be moved into category folders. You can use Undo to restore them.",
                "Confirm Organization", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirmation != DialogResult.Yes)
            {
                Log("Organization cancelled by user.");
                return;
            }

            int moved = 0, skipped = 0, failed = 0;

            foreach (string file in files)
            {
                try
                {
                    if (!File.Exists(file))
                        continue;

                    string categoryFolder = Path.Combine(selectedFolder, GetCategory(Path.GetExtension(file)));
                    Directory.CreateDirectory(categoryFolder);

                    string fileName = Path.GetFileName(file);
                    string proposedDestination = Path.Combine(categoryFolder, fileName);

                    if (duplicateHandling == "Skip duplicate files" &&
                        (File.Exists(proposedDestination) || Directory.Exists(proposedDestination)))
                    {
                        skipped++;
                        Log($"Duplicate skipped: '{file}' (destination exists: '{proposedDestination}').");
                        continue;
                    }

                    string destination = GetUniqueFilePath(categoryFolder, fileName);
                    File.Move(file, destination);

                    moveHistory[destination] = file;
                    moved++;
                    Log($"File organized: '{file}' -> '{destination}'.");
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    failed++;
                    Log($"Organization failed for '{file}': {ex.Message}");
                }
            }

            SaveMoveHistory();
            ScanFiles();
            statusLabel.Text = $"Organization finished. Moved: {moved}; skipped: {skipped}; failed: {failed}.";

            MessageBox.Show(
                $"Organization completed.\n\nMoved: {moved}\nSkipped duplicates: {skipped}\nFailed: {failed}",
                "Organization Report", MessageBoxButtons.OK,
                failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void UndoOrganization()
        {
            string selectedRoot = Path.GetFullPath(selectedFolder)
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            KeyValuePair<string, string>[] relevantMoves = moveHistory
                .Where(entry =>
                    entry.Key.StartsWith(selectedRoot, StringComparison.OrdinalIgnoreCase) &&
                    entry.Value.StartsWith(selectedRoot, StringComparison.OrdinalIgnoreCase))
                .ToArray();

            if (relevantMoves.Length == 0)
            {
                MessageBox.Show("There are no recorded file moves to undo for the selected folder.",
                    "Undo Organization", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult confirmation = MessageBox.Show(
                $"Restore {relevantMoves.Length} recorded file(s) to their original locations?",
                "Confirm Undo", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirmation != DialogResult.Yes)
                return;

            int restored = 0, failed = 0;

            foreach (KeyValuePair<string, string> entry in relevantMoves)
            {
                string organizedPath = entry.Key;
                string originalPath = entry.Value;

                try
                {
                    if (!File.Exists(organizedPath))
                    {
                        failed++;
                        Log($"Undo skipped; file not found: '{organizedPath}'.");
                        continue;
                    }

                    string? originalDirectory = Path.GetDirectoryName(originalPath);
                    if (string.IsNullOrWhiteSpace(originalDirectory))
                    {
                        failed++;
                        continue;
                    }

                    Directory.CreateDirectory(originalDirectory);
                    string destination = File.Exists(originalPath)
                        ? GetUniqueFilePath(originalDirectory, Path.GetFileName(originalPath))
                        : originalPath;

                    File.Move(organizedPath, destination);
                    moveHistory.Remove(organizedPath);
                    restored++;
                    Log($"Undo restored: '{organizedPath}' -> '{destination}'.");
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    failed++;
                    Log($"Undo failed for '{organizedPath}': {ex.Message}");
                }
            }

            SaveMoveHistory();
            ScanFiles();
            statusLabel.Text = $"Undo finished. Restored: {restored}; failed: {failed}.";
            MessageBox.Show($"Undo completed.\n\nRestored: {restored}\nFailed: {failed}",
                "Undo Report", MessageBoxButtons.OK,
                failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private string[] GetAllFiles()
        {
            if (!Directory.Exists(selectedFolder))
                return Array.Empty<string>();

            try
            {
                return Directory.GetFiles(selectedFolder, "*", System.IO.SearchOption.AllDirectories);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Log($"Could not enumerate all test-folder files: {ex.Message}");
                MessageBox.Show(ex.Message, "Folder Scan Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return Array.Empty<string>();
            }
        }

        private void SortFilesByDate()
        {
            if (!Directory.Exists(selectedFolder))
            {
                MessageBox.Show("The Desktop\\test folder was not found.",
                    "Folder Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string[] files = Directory.GetFiles(
    selectedFolder,
    "*",
    System.IO.SearchOption.AllDirectories);
            if (files.Length == 0)
            {
                MessageBox.Show("There are no files in the root of Desktop\\test to sort.",
                    "Date-Based Sorting", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult confirmation = MessageBox.Show(
                $"Sort {files.Length} file(s) by their last modified date?\n\n" +
                "Files will be moved into DateOrganized\\Today, ThisWeek, ThisMonth or Older.\n" +
                "You can use Undo Organization to restore them.",
                "Confirm Date-Based Sorting", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirmation != DialogResult.Yes)
                return;

            int todayCount = 0, weekCount = 0, monthCount = 0, olderCount = 0, failed = 0;
            DateTime today = DateTime.Today;
            string dateRoot = Path.Combine(selectedFolder, "DateOrganized");

            foreach (string file in files)
            {
                try
                {
                    if (!File.Exists(file))
                        continue;

                    DateTime modifiedDate = File.GetLastWriteTime(file).Date;
                    string bucket;

                    if (modifiedDate == today) bucket = "Today";
                    else if (modifiedDate >= today.AddDays(-7)) bucket = "ThisWeek";
                    else if (modifiedDate >= today.AddDays(-30)) bucket = "ThisMonth";
                    else bucket = "Older";

                    string destinationFolder = Path.Combine(dateRoot, bucket);
                    Directory.CreateDirectory(destinationFolder);
                    string destination = GetUniqueFilePath(destinationFolder, Path.GetFileName(file));

                    File.Move(file, destination);
                    moveHistory[destination] = file;

                    if (bucket == "Today") todayCount++;
                    else if (bucket == "ThisWeek") weekCount++;
                    else if (bucket == "ThisMonth") monthCount++;
                    else olderCount++;

                    Log($"Date-sorted file: '{file}' -> '{destination}'.");
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    failed++;
                    Log($"Date sorting failed for '{file}': {ex.Message}");
                }
            }

            SaveMoveHistory();
            ScanFiles();

            int moved = todayCount + weekCount + monthCount + olderCount;
            statusLabel.Text = $"Date sorting completed. {moved} moved; {failed} failed.";
            MessageBox.Show(
                $"Date sorting completed.\n\nToday: {todayCount}\nThis week: {weekCount}\n" +
                $"This month: {monthCount}\nOlder: {olderCount}\nFailed: {failed}",
                "Date Sorting Report", MessageBoxButtons.OK,
                failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void DeleteSelectedFiles()
        {
            if (!Directory.Exists(selectedFolder))
            {
                MessageBox.Show("The Desktop\\test folder was not found.",
                    "Folder Missing", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (fileList.SelectedItems.Count == 0)
            {
                MessageBox.Show("First click Scan Files, then select one or more files from the list.",
                    "No Files Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string root = Path.GetFullPath(selectedFolder)
                .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            List<string> selectedPaths = new List<string>();
            foreach (ListViewItem item in fileList.SelectedItems)
            {
                // Tag stores the actual path, including when the list displays search results.
                string? taggedPath = item.Tag as string;
                string candidate = Path.GetFullPath(
                    string.IsNullOrWhiteSpace(taggedPath)
                        ? Path.Combine(selectedFolder, item.Text)
                        : taggedPath);

                // Restrict deletion to files directly in Desktop\test, not its subfolders.
                string? parent = Path.GetDirectoryName(candidate);
                if (parent != null &&
                    string.Equals(Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar),
                        Path.GetFullPath(selectedFolder).TrimEnd(Path.DirectorySeparatorChar),
                        StringComparison.OrdinalIgnoreCase) &&
                    candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase) &&
                    File.Exists(candidate))
                {
                    selectedPaths.Add(candidate);
                }
            }

            if (selectedPaths.Count == 0)
            {
                MessageBox.Show("Select files directly inside Desktop\\test. Search results from subfolders cannot be deleted here.",
                    "No Eligible Files", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirmation = MessageBox.Show(
                $"Move {selectedPaths.Count} selected file(s) to the Windows Recycle Bin?\n\n" +
                "You can restore them from the Recycle Bin if needed.",
                "Confirm Safe Deletion", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirmation != DialogResult.Yes)
            {
                Log("File deletion cancelled by user.");
                return;
            }

            int deleted = 0, failed = 0;
            foreach (string file in selectedPaths)
            {
                try
                {
                    if (!File.Exists(file))
                        continue;

                    FileSystem.DeleteFile(file, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                    deleted++;
                    Log($"File moved to Recycle Bin: '{file}'.");
                }
                catch (Exception ex) when (
                    ex is IOException || ex is UnauthorizedAccessException ||
                    ex is ArgumentException || ex is System.Security.SecurityException)
                {
                    failed++;
                    Log($"Safe deletion failed for '{file}': {ex.Message}");
                }
            }

            ScanFiles();
            statusLabel.Text = $"Safe deletion completed. Deleted: {deleted}; failed: {failed}.";
            MessageBox.Show($"Safe deletion completed.\n\nMoved to Recycle Bin: {deleted}\nFailed: {failed}",
                "Deletion Report", MessageBoxButtons.OK,
                failed == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void SearchFiles()
        {
            using (Form dialog = new Form())
            {
                dialog.Text = "Search Files";
                dialog.Size = new Size(430, 205);
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;

                Label typeLabel = new Label { Text = "Search by:", Location = new Point(18, 18), Size = new Size(100, 25) };
                ComboBox searchType = new ComboBox
                {
                    Location = new Point(125, 15), Size = new Size(260, 28),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                searchType.Items.AddRange(new object[] { "Filename", "Extension", "Category" });
                searchType.SelectedIndex = 0;

                Label keywordLabel = new Label { Text = "Keyword:", Location = new Point(18, 58), Size = new Size(100, 25) };
                TextBox keywordBox = new TextBox { Location = new Point(125, 55), Size = new Size(260, 28) };
                Button searchButton = new Button
                {
                    Text = "Search", Location = new Point(125, 105), Size = new Size(110, 35),
                    DialogResult = DialogResult.OK
                };
                Button cancelButton = new Button
                {
                    Text = "Cancel", Location = new Point(245, 105), Size = new Size(110, 35),
                    DialogResult = DialogResult.Cancel
                };

                dialog.Controls.AddRange(new Control[] { typeLabel, searchType, keywordLabel, keywordBox, searchButton, cancelButton });
                dialog.AcceptButton = searchButton;
                dialog.CancelButton = cancelButton;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                string keyword = keywordBox.Text.Trim();
                if (string.IsNullOrWhiteSpace(keyword))
                {
                    MessageBox.Show("Enter a search keyword.", "Search Files",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string mode = searchType.SelectedItem?.ToString() ?? "Filename";
                string[] files = GetAllFiles();
                IEnumerable<string> matches = files.Where(file =>
                {
                    string name = Path.GetFileName(file);
                    string extension = Path.GetExtension(file);
                    string category = GetCategory(extension);

                    if (mode == "Filename")
                        return name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;

                    if (mode == "Extension")
                    {
                        string requestedExtension = keyword.StartsWith(".") ? keyword : "." + keyword;
                        return extension.Equals(requestedExtension, StringComparison.OrdinalIgnoreCase);
                    }

                    return category.Equals(keyword, StringComparison.OrdinalIgnoreCase);
                });

                DisplayFiles(matches, $"Search: {mode} = {keyword}");
                Log($"Search performed. Type: {mode}; keyword: '{keyword}'.");
            }
        }

        private void AdvancedFileFiltering()
        {
            using (Form dialog = new Form())
            {
                dialog.Text = "Advanced File Filtering";
                dialog.Size = new Size(465, 260);
                dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
                dialog.StartPosition = FormStartPosition.CenterParent;
                dialog.MaximizeBox = false;
                dialog.MinimizeBox = false;

                Label filterLabel = new Label { Text = "Filter:", Location = new Point(18, 18), Size = new Size(95, 25) };
                ComboBox filterType = new ComboBox
                {
                    Location = new Point(120, 15), Size = new Size(305, 28),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                filterType.Items.AddRange(new object[]
                {
                    "Larger than (MB)", "Smaller than (MB)", "Between sizes (MB)",
                    "Modified after (dd-MM-yyyy)", "Modified before (dd-MM-yyyy)"
                });
                filterType.SelectedIndex = 0;

                Label firstLabel = new Label { Text = "Value:", Location = new Point(18, 62), Size = new Size(95, 25) };
                TextBox firstValue = new TextBox { Location = new Point(120, 59), Size = new Size(305, 27) };
                Label secondLabel = new Label { Text = "Second value:", Location = new Point(18, 101), Size = new Size(95, 25), Visible = false };
                TextBox secondValue = new TextBox { Location = new Point(120, 98), Size = new Size(305, 27), Visible = false };

                filterType.SelectedIndexChanged += (s, e) =>
                {
                    bool isRange = filterType.SelectedIndex == 2;
                    secondLabel.Visible = isRange;
                    secondValue.Visible = isRange;
                    firstLabel.Text = filterType.SelectedIndex >= 3
                        ? "Date:" : filterType.SelectedIndex == 2 ? "Minimum MB:" : "Value:";
                };

                Button applyButton = new Button
                {
                    Text = "Apply Filter", Location = new Point(120, 155), Size = new Size(130, 35),
                    DialogResult = DialogResult.OK
                };
                Button cancelButton = new Button
                {
                    Text = "Cancel", Location = new Point(260, 155), Size = new Size(110, 35),
                    DialogResult = DialogResult.Cancel
                };

                dialog.Controls.AddRange(new Control[] { filterLabel, filterType, firstLabel, firstValue, secondLabel, secondValue, applyButton, cancelButton });
                dialog.AcceptButton = applyButton;
                dialog.CancelButton = cancelButton;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                int selectedFilter = filterType.SelectedIndex;
                string firstText = firstValue.Text.Trim();
                string secondText = secondValue.Text.Trim();

                if (string.IsNullOrWhiteSpace(firstText))
                {
                    MessageBox.Show("Enter a filter value.", "Advanced Filtering",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string[] files = GetAllFiles();
                IEnumerable<string> matches;

                if (selectedFilter <= 2)
                {
                    if (!double.TryParse(firstText, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out double minMb) || minMb < 0)
                    {
                        MessageBox.Show("Enter a valid non-negative size in MB.",
                            "Invalid Size", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    double maxMb = 0;
                    if (selectedFilter == 2 &&
                        (!double.TryParse(secondText, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out maxMb) || maxMb < minMb))
                    {
                        MessageBox.Show("Enter a maximum size greater than or equal to the minimum.",
                            "Invalid Size Range", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    matches = files.Where(file =>
                    {
                        try
                        {
                            double sizeMb = new FileInfo(file).Length / (1024.0 * 1024.0);
                            if (selectedFilter == 0) return sizeMb > minMb;
                            if (selectedFilter == 1) return sizeMb < minMb;
                            return sizeMb >= minMb && sizeMb <= maxMb;
                        }
                        catch { return false; }
                    });
                }
                else
                {
                    if (!DateTime.TryParseExact(firstText, "dd-MM-yyyy",
                        System.Globalization.CultureInfo.InvariantCulture,
                        System.Globalization.DateTimeStyles.None, out DateTime date))
                    {
                        MessageBox.Show("Enter the date in dd-MM-yyyy format.",
                            "Invalid Date", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    matches = files.Where(file =>
                    {
                        try
                        {
                            DateTime modified = File.GetLastWriteTime(file).Date;
                            return selectedFilter == 3 ? modified > date.Date : modified < date.Date;
                        }
                        catch { return false; }
                    });
                }

                string filterDescription = filterType.SelectedItem?.ToString() ?? "Filter";
                DisplayFiles(matches, $"Filter: {filterDescription}");
                Log($"Advanced filter applied: {filterDescription}; value: '{firstText}'.");
            }
        }

        private void AnalyzeFiles()
        {
            string[] files = GetAllFiles();
            if (files.Length == 0)
            {
                MessageBox.Show("No files were found in Desktop\\test.",
                    "File Analysis", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var groups = files
                .Select(file =>
                {
                    try
                    {
                        FileInfo info = new FileInfo(file);
                        return new { Category = GetCategory(info.Extension), Size = info.Length, Valid = true };
                    }
                    catch
                    {
                        return new { Category = "Unreadable", Size = 0L, Valid = false };
                    }
                })
                .Where(item => item.Valid)
                .GroupBy(item => item.Category)
                .OrderByDescending(group => group.Sum(item => item.Size));

            StringBuilder report = new StringBuilder();
            report.AppendLine("FILE ANALYSIS");
            report.AppendLine("==============================");
            long totalBytes = 0;
            int totalCount = 0;

            foreach (var group in groups)
            {
                int count = group.Count();
                long bytes = group.Sum(item => item.Size);
                totalCount += count;
                totalBytes += bytes;
                report.AppendLine($"{group.Key,-15} {count,5} file(s)   {FormatFileSize(bytes)}");
            }

            report.AppendLine("------------------------------");
            report.AppendLine($"Total files: {totalCount}");
            report.AppendLine($"Total size:  {FormatFileSize(totalBytes)}");
            MessageBox.Show(report.ToString(), "File Analysis",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            statusLabel.Text = $"Analysis completed. {totalCount} file(s), {FormatFileSize(totalBytes)}.";
            Log($"File analysis completed. Files: {totalCount}; total bytes: {totalBytes}.");
        }

        private void DisplayFiles(IEnumerable<string> paths, string description)
        {
            fileList.Items.Clear();
            int count = 0;

            foreach (string file in paths)
            {
                try
                {
                    FileInfo info = new FileInfo(file);
                    ListViewItem item = new ListViewItem(info.Name);
                    item.SubItems.Add(string.IsNullOrEmpty(info.Extension) ? "(none)" : info.Extension);
                    item.SubItems.Add(FormatFileSize(info.Length));
                    item.SubItems.Add(GetCategory(info.Extension));
                    item.Tag = file;
                    fileList.Items.Add(item);
                    count++;
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    Log($"Could not display file '{file}': {ex.Message}");
                }
            }

            if (count == 0)
            {
                ListViewItem emptyItem = new ListViewItem("No matching files found.");
                emptyItem.ForeColor = Color.Gray;
                fileList.Items.Add(emptyItem);
            }

            totalFilesLabel.Text = count.ToString();
            statusLabel.Text = $"{description} — {count} matching file(s).";
        }

        private void DetectEmptyFolders()
        {
            if (!Directory.Exists(selectedFolder))
            {
                MessageBox.Show("Desktop\\test folder was not found.");
                return;
            }

            List<string> emptyFolders = new List<string>();
            FindEmptyFolders(selectedFolder, emptyFolders);

            if (emptyFolders.Count == 0)
            {
                MessageBox.Show("No empty folders were found.", "Empty Folder Detection",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                statusLabel.Text = "No empty folders found.";
                Log("Empty folder detection completed. No empty folders found.");
                return;
            }

            StringBuilder report = new StringBuilder();
            report.AppendLine("EMPTY FOLDERS FOUND");
            report.AppendLine("==============================");
            foreach (string folder in emptyFolders)
                report.AppendLine(folder);
            report.AppendLine("------------------------------");
            report.AppendLine($"Total empty folders: {emptyFolders.Count}");

            MessageBox.Show(report.ToString(), "Empty Folder Detection",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            statusLabel.Text = $"{emptyFolders.Count} empty folder(s) found.";
            Log($"Empty folder detection completed. Found: {emptyFolders.Count}.");
        }

        private void FindEmptyFolders(string folder, List<string> emptyFolders)
        {
            try
            {
                string[] subFolders = Directory.GetDirectories(folder);
                string[] files = Directory.GetFiles(folder);
                bool containsFilesInTree = files.Length > 0;

                foreach (string subFolder in subFolders)
                {
                    FindEmptyFolders(subFolder, emptyFolders);
                    try
                    {
                        if (Directory.GetFiles(subFolder, "*", System.IO.SearchOption.AllDirectories).Length > 0)
                            containsFilesInTree = true;
                    }
                    catch (UnauthorizedAccessException) { containsFilesInTree = true; }
                    catch (IOException) { containsFilesInTree = true; }
                }

                if (!containsFilesInTree)
                    emptyFolders.Add(folder);
            }
            catch (UnauthorizedAccessException ex)
            {
                Log($"Access denied while checking folder '{folder}': {ex.Message}");
            }
            catch (IOException ex)
            {
                Log($"Could not check folder '{folder}': {ex.Message}");
            }
        }

        private void OpenSettings()
        {
            using (Form settingsForm = new Form())
            {
                settingsForm.Text = "Desktop Folder Tidier - Settings";
                settingsForm.Size = new Size(520, 360);
                settingsForm.StartPosition = FormStartPosition.CenterParent;
                settingsForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                settingsForm.MaximizeBox = false;
                settingsForm.MinimizeBox = false;

                Label folderLabel = new Label
                {
                    Text = "Target folder:",
                    Location = new Point(20, 20),
                    AutoSize = true
                };

                TextBox folderTextBox = new TextBox
                {
                    Text = selectedFolder,
                    Location = new Point(20, 45),
                    Size = new Size(365, 25),
                    ReadOnly = true
                };

                Button browseButton = new Button
                {
                    Text = "Browse...",
                    Location = new Point(395, 43),
                    Size = new Size(85, 29)
                };

                browseButton.Click += (s, e) =>
                {
                    using (FolderBrowserDialog folderDialog = new FolderBrowserDialog())
                    {
                        folderDialog.Description = "Choose the folder Desktop Folder Tidier should manage.";
                        folderDialog.SelectedPath = Directory.Exists(folderTextBox.Text)
                            ? folderTextBox.Text
                            : Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

                        if (folderDialog.ShowDialog(settingsForm) == DialogResult.OK)
                            folderTextBox.Text = folderDialog.SelectedPath;
                    }
                };

                Label safetyNote = new Label
                {
                    Text = "Scan, organize, search, filter, analyse and delete will use this folder.",
                    Location = new Point(20, 76),
                    Size = new Size(460, 38),
                    ForeColor = Color.DimGray
                };

                Label duplicateLabel = new Label
                {
                    Text = "Duplicate file handling:",
                    Location = new Point(20, 125),
                    AutoSize = true
                };

                ComboBox duplicateComboBox = new ComboBox
                {
                    Location = new Point(20, 150),
                    Size = new Size(250, 27),
                    DropDownStyle = ComboBoxStyle.DropDownList
                };
                duplicateComboBox.Items.AddRange(new object[]
                {
                    "Rename duplicate files",
                    "Skip duplicate files"
                });
                duplicateComboBox.SelectedItem = duplicateHandling;

                CheckBox loggingCheckBox = new CheckBox
                {
                    Text = "Enable activity logging",
                    Location = new Point(20, 200),
                    AutoSize = true,
                    Checked = loggingEnabled
                };

                Button saveButton = new Button
                {
                    Text = "Save Settings",
                    Location = new Point(20, 250),
                    Size = new Size(130, 35)
                };
                Button cancelButton = new Button
                {
                    Text = "Cancel",
                    Location = new Point(165, 250),
                    Size = new Size(100, 35),
                    DialogResult = DialogResult.Cancel
                };

                saveButton.Click += (s, e) =>
                {
                    if (duplicateComboBox.SelectedItem == null)
                    {
                        MessageBox.Show("Choose a duplicate-handling option.");
                        return;
                    }

                    string chosenFolder = folderTextBox.Text.Trim();
                    if (string.IsNullOrWhiteSpace(chosenFolder) || !Directory.Exists(chosenFolder))
                    {
                        MessageBox.Show("Choose an existing folder.",
                            "Invalid Folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    selectedFolder = Path.GetFullPath(chosenFolder);
                    duplicateHandling = duplicateComboBox.SelectedItem.ToString() ?? "Rename duplicate files";
                    loggingEnabled = loggingCheckBox.Checked;

                    if (!SaveSettings())
                    {
                        MessageBox.Show("Settings could not be saved. Check folder permissions.",
                            "Settings Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    folderPathLabel.Text = $"Target folder: {selectedFolder}";
                    statusLabel.Text = "Settings saved. Selected folder updated.";
                    ScanFiles();
                    settingsForm.DialogResult = DialogResult.OK;
                    settingsForm.Close();
                };

                settingsForm.Controls.AddRange(new Control[]
                {
                    folderLabel, folderTextBox, browseButton, safetyNote, duplicateLabel,
                    duplicateComboBox, loggingCheckBox, saveButton, cancelButton
                });
                settingsForm.AcceptButton = saveButton;
                settingsForm.CancelButton = cancelButton;
                settingsForm.ShowDialog(this);
            }
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsFilePath))
                    return;

                AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(
                    File.ReadAllText(SettingsFilePath));

                if (settings == null)
                    return;

                if (settings.DuplicateHandling == "Rename duplicate files" ||
                    settings.DuplicateHandling == "Skip duplicate files")
                    duplicateHandling = settings.DuplicateHandling;

                loggingEnabled = settings.LoggingEnabled;

                if (!string.IsNullOrWhiteSpace(settings.SelectedFolder) &&
                    Directory.Exists(settings.SelectedFolder))
                    selectedFolder = Path.GetFullPath(settings.SelectedFolder);
            }
            catch
            {
                // If settings are missing or invalid, safe defaults remain active.
            }
        }

        private bool SaveSettings()
        {
            try
            {
                Directory.CreateDirectory(appDataFolder);
                AppSettings settings = new AppSettings
                {
                    DuplicateHandling = duplicateHandling,
                    LoggingEnabled = loggingEnabled,
                    SelectedFolder = selectedFolder
                };

                string json = JsonSerializer.Serialize(settings,
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsFilePath, json);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void OpenLogFile()
        {
            if (!loggingEnabled)
            {
                MessageBox.Show("Activity logging is disabled in Settings.",
                    "Activity Logs", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogFilePath)!);
                if (!File.Exists(LogFilePath))
                    File.WriteAllText(LogFilePath, "");

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = LogFilePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Could Not Open Log",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadMoveHistory()
        {
            try
            {
                if (!File.Exists(HistoryFilePath))
                    return;

                Dictionary<string, string>? saved =
                    JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(HistoryFilePath));

                if (saved == null)
                    return;

                foreach (KeyValuePair<string, string> item in saved)
                    moveHistory[item.Key] = item.Value;
            }
            catch (Exception ex)
            {
                Log($"Could not load movement history: {ex.Message}");
            }
        }

        private void SaveMoveHistory()
        {
            try
            {
                Directory.CreateDirectory(appDataFolder);
                string json = JsonSerializer.Serialize(moveHistory,
                    new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(HistoryFilePath, json);
            }
            catch (Exception ex)
            {
                Log($"Could not save movement history: {ex.Message}");
                MessageBox.Show(ex.Message, "History Save Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Log(string message)
        {
            if (!loggingEnabled)
                return;

            try
            {
                string? directory = Path.GetDirectoryName(LogFilePath);
                if (!string.IsNullOrWhiteSpace(directory))
                    Directory.CreateDirectory(directory);

                string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
                File.AppendAllText(LogFilePath, entry + Environment.NewLine);
            }
            catch
            {
                // Logging should never crash the main application.
            }
        }

        private static string GetUniqueFilePath(string folderPath, string fileName)
        {
            string destination = Path.Combine(folderPath, fileName);
            if (!File.Exists(destination) && !Directory.Exists(destination))
                return destination;

            string name = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            int counter = 1;

            do
            {
                destination = Path.Combine(folderPath, $"{name}_{counter}{extension}");
                counter++;
            }
            while (File.Exists(destination) || Directory.Exists(destination));

            return destination;
        }

        private static string FormatFileSize(long bytes)
        {
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double size = bytes;
            int unit = 0;

            while (size >= 1024 && unit < units.Length - 1)
            {
                size /= 1024;
                unit++;
            }

            return $"{size:F2} {units[unit]}";
        }

        private static string GetCategory(string extension)
        {
            extension = extension.ToLowerInvariant();

            if (new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".svg", ".ico", ".tiff" }.Contains(extension))
                return "Images";
            if (new[] { ".pdf", ".doc", ".docx", ".txt", ".rtf", ".odt", ".xls", ".xlsx", ".ppt", ".pptx", ".csv" }.Contains(extension))
                return "Documents";
            if (new[] { ".mp4", ".mkv", ".avi", ".mov", ".wmv", ".flv", ".webm", ".mpeg" }.Contains(extension))
                return "Videos";
            if (new[] { ".mp3", ".wav", ".flac", ".aac", ".ogg", ".wma", ".m4a" }.Contains(extension))
                return "Music";
            if (new[] { ".exe", ".msi", ".bat", ".cmd" }.Contains(extension))
                return "Applications";
            if (new[] { ".cs", ".java", ".py", ".cpp", ".c", ".html", ".css", ".js", ".php", ".sql", ".json", ".xml" }.Contains(extension))
                return "Code";
            if (new[] { ".zip", ".rar", ".7z", ".tar", ".gz" }.Contains(extension))
                return "Archives";
            if (new[] { ".ttf", ".otf", ".woff", ".woff2" }.Contains(extension))
                return "Fonts";

            return "Others";
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Log("Application closed.");
            base.OnFormClosed(e);
        }
    }
}


