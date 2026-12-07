using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace ApexPost.Testing;

// A database file reported by sys.master_files: type 0 is data, 1 is log.
internal sealed record SqlTestDatabaseFile(byte Type, string Path);

// Where the disposable SQL test databases go. With no variables set, the suite
// needs no setup: on the development machine (DevelopmentRoot exists) it uses the
// default instance and DefaultDataDirectory; on any other machine it uses LocalDB,
// which ships with Visual Studio, and that instance's own default data folder.
// The variables override either default. Anything invalid stops the run: it never
// falls back to another location, and validation messages name the variable, not
// the supplied value. Connections are built only for master or an ApexPost_Test_*
// database on a local instance, always with Windows authentication, so no setting
// can reach ApexPostDb.
internal sealed partial class SqlTestSettings
{
	public const string ServerVariable = "APEXPOST_TEST_SQL_SERVER";
	public const string DataDirectoryVariable = "APEXPOST_TEST_DATA_DIRECTORY";
	public const string OtherMachineVariable = "APEXPOST_TEST_OTHER_MACHINE";
	public const string DefaultServer = ".";
	public const string OtherMachineServer = @"(localdb)\MSSQLLocalDB";
	public const string DefaultDataDirectory = @"E:\SqlData\ApexPost\Tests";
	public const string NamePrefix = "ApexPost_Test_";

	// CreateSql passes each file path through QUOTENAME, which returns NULL above
	// 128 characters. The longest path is the folder, a backslash, the 46-character
	// generated name and _log.ldf.
	public const int MaximumDirectoryLength = QuotenameLimit - 1 - DatabaseNameLength - 8;

	private const int QuotenameLimit = 128;
	private const int DatabaseNameLength = 46;

	// While this exists, the default is the only approved folder. Its absence
	// proves nothing, because a drive can be offline, so another folder also
	// needs OtherMachineVariable set to true. Code cannot identify a machine, so
	// that variable is a deliberate statement by whoever sets it.
	private const string DevelopmentRoot = @"E:\SqlData\ApexPost";

	public string Server { get; }
	public string DataDirectory { get; }

	// True when DataDirectory is the instance's own default data folder. SQL Server
	// created that folder and can write to it, so the fixture does not create it.
	public bool UsesInstanceDataFolder { get; }

	private SqlTestSettings(string server, string dataDirectory, bool usesInstanceDataFolder)
	{
		Server = server;
		DataDirectory = dataDirectory;
		UsesInstanceDataFolder = usesInstanceDataFolder;
	}

	public string ServerConnectionString => Build("master");

	public static SqlTestSettings FromEnvironment() =>
		FromEnvironment(
			Environment.GetEnvironmentVariable, Directory.Exists, ReadInstanceDataFolder);

	public static SqlTestSettings FromEnvironment(
		Func<string, string?> readVariable,
		Func<string, bool> directoryExists,
		Func<string, string> readInstanceDataFolder) =>
		Resolve(
			readVariable(ServerVariable),
			readVariable(DataDirectoryVariable),
			string.Equals(
				readVariable(OtherMachineVariable), "true", StringComparison.OrdinalIgnoreCase),
			directoryExists(DevelopmentRoot),
			readInstanceDataFolder);

	// readInstanceDataFolder is called only when another machine sets no folder.
	// It receives the validated server and returns that instance's default data path.
	public static SqlTestSettings Resolve(
		string? server,
		string? dataDirectory,
		bool otherMachineConfirmed,
		bool developmentFolderExists,
		Func<string, string> readInstanceDataFolder)
	{
		var resolvedServer = server ??
			(developmentFolderExists ? DefaultServer : OtherMachineServer);
		if (!LocalServerPattern().IsMatch(resolvedServer))
			throw new InvalidOperationException(
				$"{ServerVariable} must name a local instance: ., (local) or localhost, each with an optional \\instance, or (localdb)\\name.");

		if (dataDirectory is not null)
			return new SqlTestSettings(
				resolvedServer,
				ValidatedDirectory(dataDirectory, otherMachineConfirmed, developmentFolderExists),
				usesInstanceDataFolder: false);

		if (developmentFolderExists)
			return new SqlTestSettings(
				resolvedServer, DefaultDataDirectory, usesInstanceDataFolder: false);

		return new SqlTestSettings(
			resolvedServer,
			ValidatedInstanceFolder(readInstanceDataFolder(resolvedServer)),
			usesInstanceDataFolder: true);
	}

	public static bool IsTestDatabaseName(string name) =>
		TestDatabasePattern().IsMatch(name);

	public string DatabaseConnectionString(string name)
	{
		if (!IsTestDatabaseName(name))
			throw new InvalidOperationException(
				"Refusing to connect to a database that is not an ApexPost_Test_* database.");

		return Build(name);
	}

	public string DataFilePath(string name) => $@"{DataDirectory}\{name}.mdf";

	public string LogFilePath(string name) => $@"{DataDirectory}\{name}_log.ldf";

	// Exactly the two files the fixture asked for, so a database that SQL Server
	// or EF Core placed anywhere else never passes.
	public bool AreExpectedFiles(string name, IReadOnlyCollection<SqlTestDatabaseFile> files) =>
		files.Count == 2 &&
		files.Any(file => file.Type == 0 && SamePath(file.Path, DataFilePath(name))) &&
		files.Any(file => file.Type == 1 && SamePath(file.Path, LogFilePath(name)));

	private static bool SamePath(string left, string right) =>
		string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

	private static string ValidatedDirectory(
		string value,
		bool otherMachineConfirmed,
		bool developmentFolderExists)
	{
		var directory = WithoutTrailingBackslash(value);
		if (!IsUsableFolder(directory))
			throw new InvalidOperationException(
				$"{DataDirectoryVariable} must be an absolute local folder below a drive root, of at most {MaximumDirectoryLength} characters, without quotes or semicolons, and with no part ending in a dot or space.");

		if (SamePath(directory, DefaultDataDirectory))
			return directory;

		if (developmentFolderExists)
			throw new InvalidOperationException(
				$"{DataDirectoryVariable} cannot move the test databases on the development machine, where {DefaultDataDirectory} is the only approved folder.");

		if (!otherMachineConfirmed)
			throw new InvalidOperationException(
				$"{DataDirectoryVariable} needs {OtherMachineVariable} set to true, to confirm this is not the development machine.");

		return directory;
	}

	// The instance reports its folder with a trailing backslash. The folder must
	// pass the same checks as a configured one, or the run stops and names the
	// variables that can replace it.
	private static string ValidatedInstanceFolder(string value)
	{
		var directory = WithoutTrailingBackslash(value);
		if (!IsUsableFolder(directory))
			throw new InvalidOperationException(
				$"The SQL Server instance's default data folder cannot hold the test databases. Set {DataDirectoryVariable} and {OtherMachineVariable}.");

		return directory;
	}

	private static string WithoutTrailingBackslash(string value) =>
		value.EndsWith('\\') ? value[..^1] : value;

	private static bool IsUsableFolder(string directory) =>
		directory.Length <= MaximumDirectoryLength &&
		DirectoryPattern().IsMatch(directory) &&
		!directory.Split('\\').Any(segment => segment.EndsWith('.') || segment.EndsWith(' '));

	// Reads master only. A missing instance stops the run with the two ways to fix it.
	private static string ReadInstanceDataFolder(string server)
	{
		try
		{
			using var connection = new SqlConnection(
				new SqlTestSettings(server, string.Empty, usesInstanceDataFolder: true)
					.ServerConnectionString);
			connection.Open();
			using var command = connection.CreateCommand();
			command.CommandText =
				"SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS nvarchar(260));";
			return command.ExecuteScalar() as string ?? string.Empty;
		}
		catch (SqlException exception)
		{
			throw new InvalidOperationException(
				$"No local SQL Server instance answered. Install SQL Server Express LocalDB (included with Visual Studio) or set {ServerVariable} to a local instance.",
				exception);
		}
	}

	private string Build(string database) =>
		new SqlConnectionStringBuilder
		{
			DataSource = Server,
			InitialCatalog = database,
			IntegratedSecurity = true,
			Encrypt = SqlConnectionEncryptOption.Mandatory,
			TrustServerCertificate = true
		}.ConnectionString;

	// A closed list of local forms. Host names, IP addresses, ports and protocol
	// prefixes such as tcp: all fail, so a test can never reach another machine.
	[GeneratedRegex(
		@"\A(?:(?:\.|\(local\)|localhost)(?:\\[A-Za-z_][A-Za-z0-9_$#]{0,15})?|\(localdb\)\\[A-Za-z0-9_-]{1,128})\z",
		RegexOptions.IgnoreCase)]
	private static partial Regex LocalServerPattern();

	[GeneratedRegex(@"\AApexPost_Test_[A-Za-z0-9_]+\z")]
	private static partial Regex TestDatabasePattern();

	[GeneratedRegex(@"\A[A-Za-z]:(\\[^\\/:*?""<>|';\x00-\x1F]+)+\z")]
	private static partial Regex DirectoryPattern();
}
