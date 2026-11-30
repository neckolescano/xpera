using Microsoft.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;

namespace Xpera.infrastructure.data
{
    // The connection rules: which server and database to open, and how passwords are hashed.
    // The queries themselves are in the DbContexts (MasterCrmDbContext, TenantCrmDbContext); EF Core always
    // sends values as parameters, so a typed apostrophe or a trick like "'; DROP TABLE" is harmless.
    public static class Db
    {
        // Without a settings file, every database lives in LocalDB on this PC (it comes with Visual Studio).
        // XPERA_LOCAL_SERVER can point a test copy of the app at another LocalDB instance, like (localdb)\XperaTest.
        public static readonly string LocalServer = Environment.GetEnvironmentVariable("XPERA_LOCAL_SERVER") ?? @"(localdb)\MSSQLLocalDB";
        public const string MasterDatabase = "Xpera_Master";

        // The online databases (MonsterASP) are listed in this file on the PC, never in the code,
        // because each line holds a password. One line per database: Xpera_Master = <connection string>.
        // It sits in the user's folder (C:\Users\<name>\.xpera), outside AppData, so any program can find it.
        public static readonly string SettingsFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".xpera", "databases.txt");

        private static Dictionary<string, string> _online;

        // Which server each store database lives on, from CompanyDatabases.ServerName in the Master.
        // A database not listed here is on LocalServer.
        private static readonly Dictionary<string, string> _servers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static void SetServer(string database, string server)
        {
            if (!string.IsNullOrWhiteSpace(server)) _servers[database] = server;
        }

        // A database whose password was wrong is not tried again until the app restarts.
        // MonsterASP blocks a PC after repeated failed logins, so one wrong try must stay one.
        private static readonly Dictionary<string, SqlException> _wrongLogin = new Dictionary<string, SqlException>();

        public static SqlConnection Open(string database)
        {
            if (_wrongLogin.TryGetValue(database, out SqlException earlier)) throw earlier;

            SqlConnection sql = new SqlConnection(ConnectionString(database));
            try
            {
                sql.Open();
            }
            catch (SqlException ex) when (ex.Number == 18456)   // 18456 = login failed
            {
                _wrongLogin[database] = ex;
                sql.Dispose();
                throw;
            }
            return sql;
        }

        // Online if the settings file has a line for this database, otherwise the server from the Master
        // (LocalDB on this PC). XPERA_LOCAL_SERVER still wins over LocalDB, for testing.
        public static string ConnectionString(string database)
        {
            if (_online == null) _online = LoadSettings();
            if (_online.TryGetValue(database, out string online))
            {
                SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder(online) { ConnectTimeout = 20 };
                return builder.ConnectionString;
            }
            string server = _servers.TryGetValue(database, out string listed) && !listed.StartsWith("(localdb)", StringComparison.OrdinalIgnoreCase)
                ? listed : LocalServer;
            return "Server=" + server + ";Database=" + database +
                ";Integrated Security=true;TrustServerCertificate=true;Connect Timeout=15";
        }

        // Skips comments, empty lines, and lines whose password is still ********.
        private static Dictionary<string, string> LoadSettings()
        {
            Dictionary<string, string> online = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(SettingsFile)) return online;
            foreach (string line in File.ReadAllLines(SettingsFile))
            {
                int equals = line.IndexOf('=');
                if (line.TrimStart().StartsWith("#") || equals < 0) continue;
                string name = line.Substring(0, equals).Trim();
                string connection = line.Substring(equals + 1).Trim();
                if (connection == "" || connection.Contains("********")) continue;
                online[name] = connection;
            }
            return online;
        }

        // ---------- passwords ----------
        // New passwords: PBKDF2 (SHA-256, 100,000 rounds) with a random 16-byte salt, stored as salt + hash (48 bytes).
        // The salt makes two equal passwords look different, and the 100,000 rounds make guessing slow for an attacker.
        // Older accounts (and the sample SQL scripts) have the simple SHA-256 of "username:password" (32 bytes);
        // they still sign in, and the first good sign-in replaces it with the new kind (StoreDb.SignIn).
        private const int SaltSize = 16, HashSize = 32, Rounds = 100_000;

        public static byte[] HashPassword(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Rounds, HashAlgorithmName.SHA256, HashSize);
            return salt.Concat(hash).ToArray();
        }

        // True when the password matches the stored hash (either kind).
        public static bool CheckPassword(byte[] stored, string username, string password)
        {
            if (stored == null) return false;
            if (stored.Length == SaltSize + HashSize)
            {
                byte[] salt = stored.Take(SaltSize).ToArray();
                byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Rounds, HashAlgorithmName.SHA256, HashSize);
                return CryptographicOperations.FixedTimeEquals(hash, stored.Skip(SaltSize).ToArray());
            }
            return CryptographicOperations.FixedTimeEquals(OldHash(username, password), stored);
        }

        // True for an account still on the old hash, so sign-in can upgrade it.
        public static bool IsOldHash(byte[] stored) => stored != null && stored.Length != SaltSize + HashSize;

        // The old hash the sample SQL scripts make: SHA-256 of "username:password".
        public static byte[] OldHash(string username, string password)
        {
            return SHA256.HashData(Encoding.Unicode.GetBytes(username.Trim().ToLower() + ":" + password));
        }
    }
}
